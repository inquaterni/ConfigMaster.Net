using ConfigMaster.Infrastructure.Data;
using ConfigMaster.UITests.Infrastructure;
using ConfigMaster.UITests.Pages;

namespace ConfigMaster.UITests.Tests;

[Collection(UiCollection.Name)]
public sealed class ConfigEntryUiTests : SeleniumTestBase
{
    public ConfigEntryUiTests(AppServerFixture server) : base(server)
    {
    }

    [Fact]
    public void CreateConfigEntry_ValidData_AppearsInDetailsAndList()
    {
        // Arrange
        var project = CreateProject();
        var key = UniqueConfigKey();

        // Act
        var form = new ConfigEntryFormPage(Driver, BaseUrl).OpenCreate(project.Id);
        form
            .SelectProject(project.Id)
            .Fill(key, "128")
            .Save();
        var details = new ConfigEntryDetailsPage(Driver, BaseUrl).WaitForLoaded();

        // Assert
        Assert.Equal(key, details.Key);
        Assert.Equal("128", details.Value);

        var list = new ConfigEntriesListPage(Driver, BaseUrl).Open().Search(key);
        Assert.True(list.HasEntry(key));
    }

    [Fact]
    public void CreateConfigEntry_EmptyValue_ShowsValidationError()
    {
        // Arrange
        var form = new ConfigEntryFormPage(Driver, BaseUrl).OpenCreate(SeedData.WebAppId);

        // Act
        form
            .SelectProject(SeedData.WebAppId)
            .Fill(UniqueConfigKey(), string.Empty)
            .Save();

        // Assert
        form.WaitForValueError("Enter a configuration value.");
        Assert.Contains("/ConfigEntries/Create", Driver.Url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EditConfigEntry_NewValue_IsShownOnDetailsPage()
    {
        // Arrange
        var project = CreateProject();
        var entry = CreateConfigEntry(project.Id, value: "42");

        // Act
        var form = new ConfigEntryFormPage(Driver, BaseUrl).OpenEdit(entry.Id);
        form.Fill(entry.Key, "2048").Save();
        var details = new ConfigEntryDetailsPage(Driver, BaseUrl).WaitForLoaded();

        // Assert
        Assert.Equal(entry.Key, details.Key);
        Assert.Equal("2048", details.Value);
    }

    [Fact]
    public void DeleteConfigEntry_ExistingEntry_IsRemovedFromList()
    {
        // Arrange
        var project = CreateProject();
        var entry = CreateConfigEntry(project.Id);
        var deletePage = new ConfigEntryDeletePage(Driver, BaseUrl).Open(entry.Id);
        Assert.Equal(entry.Key, deletePage.Key);

        // Act
        deletePage.Confirm();

        // Assert
        var list = new ConfigEntriesListPage(Driver, BaseUrl).Open().Search(entry.Key);
        Assert.False(list.HasEntry(entry.Key));
    }

    [Fact]
    public void SearchConfigEntries_ByKey_FiltersTheList()
    {
        // Arrange
        var list = new ConfigEntriesListPage(Driver, BaseUrl).Open();

        // Act
        list.Search("api_rate_limit");

        // Assert
        Assert.True(list.HasEntry("api_rate_limit"));
        Assert.False(list.HasEntry("max_upload_size_mb"));
    }
}
