using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Services;
using ConfigMaster.Tests.TestHelpers;
using ConfigMaster.Web.Controllers;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ConfigMaster.Tests.Controllers;

public sealed class FeatureFlagsControllerTests
{
    private readonly Mock<IFeatureFlagService> _flags = new();
    private readonly Mock<IProjectService> _projects = new();

    private FeatureFlagsController CreateController() =>
        ControllerTestHelper.Initialize(
            new FeatureFlagsController(_flags.Object, _projects.Object, TestData.CreateOptions()));

    [Fact]
    public async Task Index_ReturnsViewWithPagedFlagsAndProjects()
    {
        // Arrange
        var controller = CreateController();
        var page = PagedResult<FeatureFlag>.Empty(1, 2);
        var projects = new List<Project> { TestData.CreateProject() };

        _flags
            .Setup(service => service.GetPagedAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Guid?>(), It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(page);
        _projects
            .Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(projects);

        // Act
        var result = await controller.Index();

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<FeatureFlagIndexViewModel>(view.Model);
        Assert.Same(page, model.Page);
        Assert.Single(model.AvailableProjects);
    }

    [Fact]
    public async Task Create_NoProjects_RedirectsToProjectCreation()
    {
        // Arrange
        var controller = CreateController();

        _projects
            .Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Project>());

        // Act
        var result = await controller.Create();

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Create", redirect.ActionName);
        Assert.Equal("Projects", redirect.ControllerName);
        Assert.Equal(
            "Create a project first - feature flags belong to projects.",
            controller.TempData["ErrorMessage"]);
    }

    [Fact]
    public async Task Details_FlagNotFound_ReturnsNotFoundResult()
    {
        // Arrange
        var controller = CreateController();
        var id = Guid.NewGuid();

        _flags
            .Setup(service => service.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await controller.Details(id);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Toggle_FlagNotFound_ReturnsNotFoundResult()
    {
        // Arrange
        var controller = CreateController();
        var id = Guid.NewGuid();

        _flags
            .Setup(service => service.SetEnabledAsync(id, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<FeatureFlag>.Failure(
                ServiceError.NotFound, "Feature flag not found."));

        // Act
        var result = await controller.Toggle(id, false);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Toggle_ExistingFlagWithReturnUrl_RedirectsToReturnUrl()
    {
        // Arrange
        var controller = CreateController();
        ControllerTestHelper.WithLocalUrl(controller);
        var id = Guid.NewGuid();

        _flags
            .Setup(service => service.SetEnabledAsync(id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<FeatureFlag>.Success(
                TestData.CreateFlag(Guid.NewGuid(), "dark_mode", true, id)));

        // Act
        var result = await controller.Toggle(id, true, "/FeatureFlags");

        // Assert
        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/FeatureFlags", redirect.Url);
        Assert.Equal("Feature flag enabled.", controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task Edit_IdMismatch_ReturnsBadRequest()
    {
        // Arrange
        var controller = CreateController();
        var model = new FeatureFlagEditViewModel { Id = Guid.NewGuid(), Key = "dark_mode" };

        // Act
        var result = await controller.Edit(Guid.NewGuid(), model);

        // Assert
        Assert.IsType<BadRequestResult>(result);
        _flags.Verify(
            service => service.UpdateAsync(
                It.IsAny<Guid>(), It.IsAny<ConfigMaster.Core.Contracts.FeatureFlagUpdateInput>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
