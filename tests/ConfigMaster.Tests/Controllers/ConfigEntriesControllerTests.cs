using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Services;
using ConfigMaster.Tests.TestHelpers;
using ConfigMaster.Web.Controllers;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ConfigMaster.Tests.Controllers;

public sealed class ConfigEntriesControllerTests
{
    private readonly Mock<IConfigEntryService> _entries = new();
    private readonly Mock<IProjectService> _projects = new();

    private ConfigEntriesController CreateController() =>
        ControllerTestHelper.Initialize(
            new ConfigEntriesController(_entries.Object, _projects.Object, TestData.CreateOptions()));

    [Fact]
    public async Task Details_EntryNotFound_ReturnsNotFoundResult()
    {
        // Arrange
        var controller = CreateController();
        var id = Guid.NewGuid();

        _entries
            .Setup(service => service.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConfigEntry?)null);

        // Act
        var result = await controller.Details(id);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_InvalidModelState_PopulatesProjectsAndReturnsView()
    {
        // Arrange
        var controller = CreateController();
        controller.ModelState.AddModelError(nameof(ConfigEntryCreateViewModel.Key), "Enter a configuration key.");
        var projects = new List<Project> { TestData.CreateProject() };
        var model = new ConfigEntryCreateViewModel
        {
            ProjectId = projects[0].Id,
            Key = string.Empty,
            Value = "50"
        };

        _projects
            .Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(projects);

        // Act
        var result = await controller.Create(model);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(model, view.Model);
        Assert.Single(model.AvailableProjects);
        Assert.Equal(128, model.MaxValueLength);
        _entries.Verify(
            service => service.CreateAsync(
                It.IsAny<ConfigEntryCreateInput>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_ValidModel_RedirectsToDetails()
    {
        // Arrange
        var controller = CreateController();
        var entry = TestData.CreateConfigEntry(Guid.NewGuid(), "api_rate_limit", "1000");
        var model = new ConfigEntryCreateViewModel
        {
            ProjectId = entry.ProjectId,
            Key = "api_rate_limit",
            Value = "1000"
        };

        _entries
            .Setup(service => service.CreateAsync(It.IsAny<ConfigEntryCreateInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<ConfigEntry>.Success(entry));

        // Act
        var result = await controller.Create(model);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ConfigEntriesController.Details), redirect.ActionName);
        Assert.Equal(entry.Id, redirect.RouteValues!["id"]);
        Assert.Equal("Configuration entry created.", controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task DeleteConfirmed_DeletionDisabled_StoresErrorAndRedirectsToDelete()
    {
        // Arrange
        var controller = CreateController();
        var id = Guid.NewGuid();

        _entries
            .Setup(service => service.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult.Failure(
                ServiceError.Forbidden,
                "Configuration entry deletion is disabled in settings."));

        // Act
        var result = await controller.DeleteConfirmed(id);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ConfigEntriesController.Delete), redirect.ActionName);
        Assert.Equal(id, redirect.RouteValues!["id"]);
        Assert.Equal(
            "Configuration entry deletion is disabled in settings.",
            controller.TempData["ErrorMessage"]);
    }
}
