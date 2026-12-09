using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using ConfigMaster.Infrastructure.Data;
using ConfigMaster.UITests.Configuration;
using Microsoft.Data.Sqlite;

namespace ConfigMaster.UITests.Infrastructure;

/// <summary>
/// Starts the real application on a free loopback port with a dedicated SQLite
/// database, and resets that database to the seed state after every test.
/// If <c>SE_BASE_URL</c> is set, an already running instance is used instead.
/// </summary>
public sealed class AppServerFixture : IAsyncLifetime
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(3)
    };

    private readonly StringBuilder _output = new();
    private readonly Lock _outputLock = new();
    private Process? _process;
    private string? _databasePath;

    public string BaseUrl { get; private set; } = string.Empty;

    public bool CanResetDatabase => _databasePath is not null;

    public async Task InitializeAsync()
    {
        var externalUrl = TestEnvironment.ExternalBaseUrl;
        if (externalUrl is not null)
        {
            BaseUrl = externalUrl.TrimEnd('/');
            await WaitUntilReadyAsync();
            return;
        }

        BaseUrl = $"http://127.0.0.1:{GetFreePort()}";
        _databasePath = Path.Combine(
            Path.GetTempPath(),
            "configmaster-uitests",
            $"configmaster-{Guid.NewGuid():N}.db");

        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);

        _process = StartApplication();
        await WaitUntilReadyAsync();
    }

    public async Task DisposeAsync()
    {
        if (_process is not null)
        {
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                    await _process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
                }
            }
            catch
            {
                // Best effort shutdown; the process is disposable either way.
            }

            _process.Dispose();
        }

        DeleteDatabaseFiles();
    }

    public async Task ResetDatabaseAsync()
    {
        if (_databasePath is null)
        {
            return;
        }

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                await ResetDatabaseOnceAsync();
                return;
            }
            catch (SqliteException) when (attempt < 5)
            {
                await Task.Delay(200 * attempt);
            }
        }
    }

    private async Task ResetDatabaseOnceAsync()
    {
        await using var connection = new SqliteConnection(
            $"Data Source={_databasePath};Pooling=False");
        await connection.OpenAsync();

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        // Children first, then parents. Seed rows are never touched, so the
        // application always starts from the same deterministic demo data.
        await DeleteNonSeedRowsAsync(
            connection,
            transaction,
            "FeatureFlags",
            SeedData.FeatureFlags.Select(flag => flag.Id).ToArray());
        await DeleteNonSeedRowsAsync(
            connection,
            transaction,
            "ConfigEntries",
            SeedData.ConfigEntries.Select(entry => entry.Id).ToArray());
        await DeleteNonSeedRowsAsync(
            connection,
            transaction,
            "Projects",
            SeedData.Projects.Select(project => project.Id).ToArray());

        await AssertSeededRowCountAsync(
            connection,
            transaction,
            "Projects",
            SeedData.Projects.Length);
        await AssertSeededRowCountAsync(
            connection,
            transaction,
            "FeatureFlags",
            SeedData.FeatureFlags.Length);
        await AssertSeededRowCountAsync(
            connection,
            transaction,
            "ConfigEntries",
            SeedData.ConfigEntries.Length);

        await transaction.CommitAsync();
    }

    private static async Task AssertSeededRowCountAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string table,
        int expected)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT COUNT(*) FROM \"{table}\"";

        var actual = Convert.ToInt32(await command.ExecuteScalarAsync());
        if (actual != expected)
        {
            throw new InvalidOperationException(
                $"Database reset failed: expected {expected} rows in {table}, found {actual}.");
        }
    }

    private static async Task DeleteNonSeedRowsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string table,
        Guid[] keep)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;

        if (keep.Length == 0)
        {
            command.CommandText = $"DELETE FROM \"{table}\"";
        }
        else
        {
            var parameters = new List<string>();

            foreach (var id in keep)
            {
                var name = $"@keep{parameters.Count}";
                parameters.Add(name);
                command.Parameters.AddWithValue(name, id.ToString("D").ToLowerInvariant());
            }

            command.CommandText =
                $"DELETE FROM \"{table}\" WHERE lower(\"Id\") NOT IN ({string.Join(", ", parameters)})";
        }

        await command.ExecuteNonQueryAsync();
    }

    private Process StartApplication()
    {
        var repositoryRoot = FindRepositoryRoot();
        var startInfo = new ProcessStartInfo(ResolveDotnetHost())
        {
            WorkingDirectory = repositoryRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(Path.Combine("src", "ConfigMaster.Web"));
        startInfo.ArgumentList.Add("--no-launch-profile");

        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["ASPNETCORE_URLS"] = BaseUrl;
        startInfo.Environment["ConnectionStrings__DefaultConnection"] =
            $"Data Source={_databasePath}";
        startInfo.Environment["Logging__LogLevel__Default"] = "Warning";
        startInfo.Environment["Logging__LogLevel__Microsoft.AspNetCore"] = "Warning";

        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, args) => AppendOutput(args.Data);
        process.ErrorDataReceived += (_, args) => AppendOutput(args.Data);

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        return process;
    }

    private async Task WaitUntilReadyAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(TestEnvironment.StartupTimeoutSeconds);
        Exception? lastError = null;

        while (DateTime.UtcNow < deadline)
        {
            if (_process is { HasExited: true })
            {
                throw new InvalidOperationException(
                    $"The application exited before it became ready.{Environment.NewLine}{OutputTail()}");
            }

            try
            {
                using var response = await Client.GetAsync(BaseUrl + "/");
                if ((int)response.StatusCode < 500)
                {
                    return;
                }
            }
            catch (Exception exception)
            {
                lastError = exception;
            }

            await Task.Delay(300);
        }

        throw new InvalidOperationException(
            $"The application did not become ready at {BaseUrl} within " +
            $"{TestEnvironment.StartupTimeoutSeconds} seconds. Last error: {lastError}" +
            $"{Environment.NewLine}{OutputTail()}");
    }

    private void AppendOutput(string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (_outputLock)
        {
            _output.AppendLine(line);
        }
    }

    private string OutputTail()
    {
        lock (_outputLock)
        {
            var text = _output.ToString();
            return text.Length <= 4000 ? text : text[^4000..];
        }
    }

    private void DeleteDatabaseFiles()
    {
        if (_databasePath is null)
        {
            return;
        }

        foreach (var path in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm" })
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Temporary files may be deleted by the OS if still locked.
            }
        }
    }

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ConfigMaster.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "Could not locate ConfigMaster.sln above the test output directory.");
    }

    private static string ResolveDotnetHost()
    {
        var hostPath = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
        if (!string.IsNullOrWhiteSpace(hostPath) && File.Exists(hostPath))
        {
            return hostPath;
        }

        var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (!string.IsNullOrWhiteSpace(dotnetRoot))
        {
            var candidate = Path.Combine(
                dotnetRoot,
                OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        var homeCandidate = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".dotnet",
            OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        return File.Exists(homeCandidate) ? homeCandidate : "dotnet";
    }
}
