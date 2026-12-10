using ConfigMaster.UITests.Infrastructure;
using ConfigMaster.UITests.Pages;

namespace ConfigMaster.UITests.Tests;

[Collection(UiCollection.Name)]
public sealed class ProjectUiTests : SeleniumTestBase
{
    public ProjectUiTests(AppServerFixture server) : base(server)
    {
    }

    [Fact]
    public void CreateProject_ValidData_AppearsInDetailsAndList()
    {
        // Arrange
        var name = UniqueName("QA Project");

        // Act
        var form = new ProjectFormPage(Driver, BaseUrl).OpenCreate();
        form.Fill(name, "Created by Selenium").Save();
        var details = new ProjectDetailsPage(Driver, BaseUrl).WaitForLoaded();

        // Assert
        Assert.Equal(name, details.Name);
        Assert.Equal("Created by Selenium", details.Description);

        var list = new ProjectsListPage(Driver, BaseUrl).Open().Search(name);
        Assert.True(list.HasProject(name));
    }

    [Fact]
    public void CreateProject_EmptyName_ShowsValidationError()
    {
        // Arrange
        var form = new ProjectFormPage(Driver, BaseUrl).OpenCreate();

        // Act
        form.Fill(string.Empty, "Description without a name").Save();

        // Assert
        form.WaitForNameError("Enter a project name.");
        Assert.Contains("/Projects/Create", Driver.Url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EditProject_NewName_IsShownOnDetailsPage()
    {
        // Arrange
        var project = CreateProject();
        var updatedName = UniqueName("Renamed Project");

        // Act
        var form = new ProjectFormPage(Driver, BaseUrl).OpenEdit(project.Id);
        form.Fill(updatedName, "Updated by Selenium").Save();
        var details = new ProjectDetailsPage(Driver, BaseUrl).WaitForLoaded();

        // Assert
        Assert.Equal(updatedName, details.Name);
        Assert.Equal("Updated by Selenium", details.Description);
    }

    [Fact]
    public void DeleteProject_ExistingProject_IsRemovedFromList()
    {
        // Arrange
        var project = CreateProject();
        var deletePage = new ProjectDeletePage(Driver, BaseUrl).Open(project.Id);
        Assert.Equal(project.Name, deletePage.Name);

        // Act
        deletePage.Confirm();

        // Assert
        var list = new ProjectsListPage(Driver, BaseUrl).Open().Search(project.Name);
        Assert.False(list.HasProject(project.Name));
        Assert.True(list.IsEmptyStateVisible);
    }

    [Fact]
    public void SearchProjects_UnknownQuery_ShowsEmptyState()
    {
        // Arrange
        var project = CreateProject(UniqueName("Searchable Project"));
        var list = new ProjectsListPage(Driver, BaseUrl).Open();

        // Act
        list.Search("no-such-project-9f4c1");

        // Assert
        Assert.False(list.HasProject(project.Name));
        Assert.True(list.IsEmptyStateVisible);
    }

    [Fact]
    public void SearchProjects_ExistingName_FindsProject()
    {
        // Arrange
        var project = CreateProject(UniqueName("Findable Project"));
        var list = new ProjectsListPage(Driver, BaseUrl).Open();

        // Act
        list.Search(project.Name);

        // Assert
        Assert.True(list.HasProject(project.Name));
        Assert.False(list.IsEmptyStateVisible);
    }

    [Fact]
    public void OpenMissingProject_ShowsNotFoundPage()
    {
        // Arrange
        var missingId = Guid.NewGuid();

        // Act
        var page = new StatusPage(Driver, BaseUrl)
            .Open($"/Projects/Details/{missingId}");

        // Assert
        Assert.Equal("404", page.Code);
        Assert.Equal("Page not found", page.Title);
    }
}
