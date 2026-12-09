namespace ConfigMaster.UITests.Configuration;

/// <summary>
/// Central place for every value that can be overridden from the command line
/// or environment. CLI arguments are parsed with McMaster.Extensions.CommandLineUtils.
/// </summary>
public static class TestEnvironment
{
    public static string? ExternalBaseUrl => Read("SE_BASE_URL");

    public static int StartupTimeoutSeconds =>
        int.TryParse(Read("SE_STARTUP_TIMEOUT"), out var seconds) ? seconds : 120;

    internal static string? Read(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

public sealed record BrowserSettings(string Browser, string BrowserPath, string DriverPath);

/// <summary>
/// Parses <c>--browser</c>, <c>--browser-path</c> and <c>--geckodriver</c> with a real
/// command-line parser. Values can also come from <c>SE_BROWSER</c>,
/// <c>SE_BROWSER_PATH</c>, <c>SE_GECKODRIVER</c> or a single <c>SE_ARGS</c> string.
/// </summary>
public static class BrowserConfig
{
    // Default path on my machine; override with --browser-path.
    private const string DefaultZenBinary = "/opt/zen-browser-bin/zen-bin";

    private static readonly Lazy<BrowserSettings> Parsed = new(Parse, isThreadSafe: true);

    public static BrowserSettings Current => Parsed.Value;

    private static BrowserSettings Parse()
    {
        var app = new McMaster.Extensions.CommandLineUtils.CommandLineApplication
        {
            Name = "ConfigMaster.UITests",
            Description = "ConfigMaster Selenium UI tests",
            UnrecognizedArgumentHandling =
                McMaster.Extensions.CommandLineUtils.UnrecognizedArgumentHandling.CollectAndContinue
        };

        var browserOption = app.Option(
            "--browser <NAME>",
            "Browser to use: zen (default), firefox or chrome.",
            McMaster.Extensions.CommandLineUtils.CommandOptionType.SingleValue);

        var browserPathOption = app.Option(
            "--browser-path <PATH>",
            "Path to the browser executable.",
            McMaster.Extensions.CommandLineUtils.CommandOptionType.SingleValue);

        var driverPathOption = app.Option(
            "--geckodriver <PATH>",
            "Path to the geckodriver executable (Firefox/Zen only).",
            McMaster.Extensions.CommandLineUtils.CommandOptionType.SingleValue);

        // The test host appends its own arguments, so only forward the options
        // this suite actually owns. McMaster still performs the real parsing.
        var arguments = CollectOwnArguments(Environment.GetCommandLineArgs().Skip(1));

        // Test runners do not always forward custom arguments to the test assembly.
        // SE_ARGS is the reliable escape hatch; the CLI parser handles it normally.
        var extraArguments = TestEnvironment.Read("SE_ARGS");
        if (extraArguments is not null)
        {
            arguments.AddRange(extraArguments.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        app.Parse([.. arguments]);

        var browser = FirstNonEmpty(
            browserOption.Value(),
            TestEnvironment.Read("SE_BROWSER"),
            "zen")!.ToLowerInvariant();

        var browserPath = FirstNonEmpty(
            browserPathOption.Value(),
            TestEnvironment.Read("SE_BROWSER_PATH"),
            browser == "zen" ? DefaultZenBinary : string.Empty) ?? string.Empty;

        var driverPath = FirstNonEmpty(
            driverPathOption.Value(),
            TestEnvironment.Read("SE_GECKODRIVER"),
            string.Empty) ?? string.Empty;

        return new BrowserSettings(browser, browserPath, driverPath);
    }

    private static List<string> CollectOwnArguments(IEnumerable<string> arguments)
    {
        var known = new[]
        {
            "--browser",
            "--browser-path",
            "--geckodriver"
        };

        var result = new List<string>();
        var source = arguments.ToArray();

        for (var index = 0; index < source.Length; index++)
        {
            var argument = source[index];
            var isKnown = known.Any(option =>
                argument.Equals(option, StringComparison.OrdinalIgnoreCase)
                || argument.StartsWith(option + "=", StringComparison.OrdinalIgnoreCase));

            if (!isKnown)
            {
                continue;
            }

            result.Add(argument);

            if (argument.Contains('=') || index + 1 >= source.Length)
            {
                continue;
            }

            var next = source[index + 1];
            if (next.StartsWith('-')) continue;
            result.Add(next);
            index++;
        }

        return result;
    }

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
}
