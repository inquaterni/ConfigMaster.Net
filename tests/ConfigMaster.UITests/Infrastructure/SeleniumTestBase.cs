using ConfigMaster.UITests.Configuration;
using ConfigMaster.UITests.Pages;
using OpenQA.Selenium;

namespace ConfigMaster.UITests.Infrastructure;

public abstract class SeleniumTestBase : IAsyncLifetime
{
    private readonly List<Guid> _createdProjectIds = new();

    protected SeleniumTestBase(AppServerFixture server)
    {
        Server = server;
        Driver = BrowserFactory.Create();
        Driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
        Driver.Manage().Window.Size = new System.Drawing.Size(1440, 1000);
    }

    private AppServerFixture Server { get; }

    protected IWebDriver Driver { get; }

    protected string BaseUrl => Server.BaseUrl;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        try
        {
            if (Server.CanResetDatabase)
            {
                await Server.ResetDatabaseAsync();
            }
            else
            {
                RemoveCreatedProjectsThroughUi();
            }
        }
        finally
        {
            try
            {
                Driver.Quit();
            }
            catch
            {
                // The browser may already be gone after a failed test.
            }

            Driver.Dispose();
        }
    }

    protected static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}";

    protected static string UniqueFlagKey() => $"flag_{Guid.NewGuid():N}";

    protected static string UniqueConfigKey() => $"cfg_{Guid.NewGuid():N}";

    protected TestProject CreateProject(
        string? name = null,
        string description = "Created by a UI test")
    {
        var form = new ProjectFormPage(Driver, BaseUrl).OpenCreate();
        form.Fill(name ?? UniqueName("Project"), description).Save();

        var details = new ProjectDetailsPage(Driver, BaseUrl).WaitForLoaded();
        var project = new TestProject(details.Id, details.Name);
        _createdProjectIds.Add(project.Id);

        return project;
    }

    protected TestFeatureFlag CreateFeatureFlag(
        Guid projectId,
        string? key = null,
        bool enabled = true)
    {
        var form = new FeatureFlagFormPage(Driver, BaseUrl).OpenCreate(projectId);
        form
            .SelectProject(projectId)
            .Fill(key ?? UniqueFlagKey(), "Created by a UI test")
            .SetEnabled(enabled)
            .Save();

        var details = new FeatureFlagDetailsPage(Driver, BaseUrl).WaitForLoaded();
        return new TestFeatureFlag(details.Id, details.Key);
    }

    protected TestConfigEntry CreateConfigEntry(
        Guid projectId,
        string? key = null,
        string value = "42")
    {
        var form = new ConfigEntryFormPage(Driver, BaseUrl).OpenCreate(projectId);
        form
            .SelectProject(projectId)
            .Fill(key ?? UniqueConfigKey(), value)
            .Save();

        var details = new ConfigEntryDetailsPage(Driver, BaseUrl).WaitForLoaded();
        return new TestConfigEntry(details.Id, details.Key, details.Value);
    }

    private void RemoveCreatedProjectsThroughUi()
    {
        foreach (var id in _createdProjectIds)
        {
            try
            {
                var page = new ProjectDeletePage(Driver, BaseUrl).Open(id);
                if (!page.IsNotFound)
                {
                    page.Confirm();
                }
            }
            catch
            {
                // Fallback cleanup must never mask the original test failure.
            }
        }
    }
}
