using ConfigMaster.Infrastructure.Data;
using ConfigMaster.UITests.Infrastructure;
using ConfigMaster.UITests.Pages;

namespace ConfigMaster.UITests.Tests;

[Collection(UiCollection.Name)]
public sealed class FeatureFlagUiTests : SeleniumTestBase
{
    public FeatureFlagUiTests(AppServerFixture server) : base(server)
    {
    }

    [Fact]
    public void CreateFeatureFlag_ValidData_AppearsInDetailsAndList()
    {
        // Arrange
        var project = CreateProject();
        var key = UniqueFlagKey();

        // Act
        var form = new FeatureFlagFormPage(Driver, BaseUrl).OpenCreate(project.Id);
        form
            .SelectProject(project.Id)
            .Fill(key, "Created by Selenium")
            .SetEnabled(true)
            .Save();
        var details = new FeatureFlagDetailsPage(Driver, BaseUrl).WaitForLoaded();

        // Assert
        Assert.Equal(key, details.Key);
        Assert.Equal("Enabled", details.Status);

        var list = new FeatureFlagsListPage(Driver, BaseUrl).Open().Search(key);
        Assert.True(list.HasFlag(key));
    }

    [Fact]
    public void CreateFeatureFlag_InvalidKey_ShowsValidationError()
    {
        // Arrange
        var form = new FeatureFlagFormPage(Driver, BaseUrl).OpenCreate(SeedData.WebAppId);

        // Act
        form
            .SelectProject(SeedData.WebAppId)
            .Fill("Bad Key", "Invalid key")
            .SetEnabled(true)
            .Save();

        // Assert
        form.WaitForKeyError(
            "Key must start with a lowercase Latin letter and contain only lowercase letters, digits, dots, hyphens or underscores.");
        Assert.Contains("/FeatureFlags/Create", Driver.Url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CreateFeatureFlag_DuplicateKey_ShowsServerValidationMessage()
    {
        // Arrange
        var project = CreateProject();
        var existing = CreateFeatureFlag(project.Id);

        var form = new FeatureFlagFormPage(Driver, BaseUrl).OpenCreate(project.Id);

        // Act
        form
            .SelectProject(project.Id)
            .Fill(existing.Key, "Duplicate")
            .SetEnabled(true)
            .Save();

        // Assert
        form.WaitForValidationSummary("A flag with this key already exists in this project.");
    }

    [Fact]
    public void ToggleFeatureFlag_EnabledFlag_BecomesDisabled()
    {
        // Arrange
        var project = CreateProject();
        var flag = CreateFeatureFlag(project.Id, enabled: true);
        var list = new FeatureFlagsListPage(Driver, BaseUrl).Open().Search(flag.Key);
        Assert.Equal("Enabled", list.StatusOf(flag.Id));

        // Act
        list.Toggle(flag.Id);

        // Assert
        list.WaitForStatus(flag.Id, "Disabled");
        Assert.Equal("Disabled", list.StatusOf(flag.Id));
    }

    [Fact]
    public void EditFeatureFlag_NewDescription_IsShownOnDetailsPage()
    {
        // Arrange
        var project = CreateProject();
        var flag = CreateFeatureFlag(project.Id);

        // Act
        var form = new FeatureFlagFormPage(Driver, BaseUrl).OpenEdit(flag.Id);
        form.Fill(flag.Key, "Updated by Selenium").Save();
        var details = new FeatureFlagDetailsPage(Driver, BaseUrl).WaitForLoaded();

        // Assert
        Assert.Equal(flag.Key, details.Key);
        Assert.Equal("Updated by Selenium", details.Description);
    }

    [Fact]
    public void DeleteFeatureFlag_ExistingFlag_IsRemovedFromList()
    {
        // Arrange
        var project = CreateProject();
        var flag = CreateFeatureFlag(project.Id);
        var deletePage = new FeatureFlagDeletePage(Driver, BaseUrl).Open(flag.Id);
        Assert.Equal(flag.Key, deletePage.Key);

        // Act
        deletePage.Confirm();

        // Assert
        var list = new FeatureFlagsListPage(Driver, BaseUrl).Open().Search(flag.Key);
        Assert.False(list.HasFlag(flag.Key));
    }

    [Fact]
    public void FilterFeatureFlags_ByProject_ShowsOnlyThatProjectsFlags()
    {
        // Arrange
        var list = new FeatureFlagsListPage(Driver, BaseUrl).Open();

        // Act
        list.FilterByProject(SeedData.WebAppId);

        // Assert
        Assert.True(list.HasFlag("dark_mode"));
        Assert.True(list.HasFlag("beta_search"));
        Assert.False(list.HasFlag("push_notifications"));
    }
}
