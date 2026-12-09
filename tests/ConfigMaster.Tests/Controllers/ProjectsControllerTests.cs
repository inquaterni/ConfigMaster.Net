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

public sealed class ProjectsControllerTests
{
    private readonly Mock<IProjectService> _projects = new();

    private ProjectsController CreateController() =>
        ControllerTestHelper.Initialize(new ProjectsController(_projects.Object));

    [Fact]
    public async Task Details_ProjectNotFound_ReturnsNotFoundResult()
    {
        // Arrange
        var controller = CreateController();
        var id = Guid.NewGuid();

        _projects
            .Setup(service => service.GetWithDetailsAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Project?)null);

        // Act
        var result = await controller.Details(id);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_ValidModel_RedirectsToDetails()
    {
        // Arrange
        var controller = CreateController();
        var project = TestData.CreateProject(id: Guid.NewGuid());
        var model = new ProjectFormViewModel { Name = "Web App", Description = "Main app" };

        _projects
            .Setup(service => service.CreateAsync(It.IsAny<ProjectInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<Project>.Success(project));

        // Act
        var result = await controller.Create(model);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ProjectsController.Details), redirect.ActionName);
        Assert.Equal(project.Id, redirect.RouteValues!["id"]);
        Assert.Equal("Project created.", controller.TempData["SuccessMessage"]);
        _projects.Verify(
            service => service.CreateAsync(
                It.Is<ProjectInput>(input => input.Name == "Web App"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_ServiceValidationFailure_ReturnsViewWithModelError()
    {
        // Arrange
        var controller = CreateController();
        var model = new ProjectFormViewModel { Name = "Web App", Description = "Main app" };

        _projects
            .Setup(service => service.CreateAsync(It.IsAny<ProjectInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<Project>.Failure(ServiceError.Validation, "Enter a project name."));

        // Act
        var result = await controller.Create(model);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(model, view.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(
            controller.ModelState[string.Empty]!.Errors,
            error => error.ErrorMessage == "Enter a project name.");
    }

    [Fact]
    public async Task Create_InvalidModelState_DoesNotCallService()
    {
        // Arrange
        var controller = CreateController();
        controller.ModelState.AddModelError(nameof(ProjectFormViewModel.Name), "Enter a project name.");
        var model = new ProjectFormViewModel { Name = string.Empty };

        // Act
        var result = await controller.Create(model);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(model, view.Model);
        _projects.Verify(
            service => service.CreateAsync(It.IsAny<ProjectInput>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Edit_IdMismatch_ReturnsBadRequest()
    {
        // Arrange
        var controller = CreateController();
        var model = new ProjectFormViewModel { Id = Guid.NewGuid(), Name = "Web App" };

        // Act
        var result = await controller.Edit(Guid.NewGuid(), model);

        // Assert
        Assert.IsType<BadRequestResult>(result);
        _projects.Verify(
            service => service.UpdateAsync(
                It.IsAny<Guid>(), It.IsAny<ProjectInput>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Delete_ProjectNotFound_ReturnsNotFoundResult()
    {
        // Arrange
        var controller = CreateController();
        var id = Guid.NewGuid();

        _projects
            .Setup(service => service.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Project?)null);

        // Act
        var result = await controller.Delete(id);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DeleteConfirmed_ProjectNotFound_ReturnsNotFoundResult()
    {
        // Arrange
        var controller = CreateController();
        var id = Guid.NewGuid();

        _projects
            .Setup(service => service.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult.Failure(ServiceError.NotFound, "Project not found."));

        // Act
        var result = await controller.DeleteConfirmed(id);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
