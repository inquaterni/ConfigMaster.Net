using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Repositories;
using ConfigMaster.Core.Services;
using ConfigMaster.Tests.TestHelpers;
using Moq;

namespace ConfigMaster.Tests.Services;

public sealed class ProjectServiceTests
{
    private readonly Mock<IProjectRepository> _projects = new();
    private readonly TimeProvider _timeProvider = TestData.CreateTimeProvider();

    private ProjectService CreateService(Action<AppSettings>? configure = null) =>
        new(_projects.Object, TestData.CreateOptions(configure), _timeProvider);

    [Fact]
    public async Task CreateAsync_ValidInput_ReturnsSuccessAndPersistsProject()
    {
        // Arrange
        var service = CreateService();
        _projects
            .Setup(repository => repository.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.CreateAsync(new ProjectInput("  Web App  ", "  Main app  "));

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal("Web App", result.Value!.Name);
        Assert.Equal("Main app", result.Value.Description);
        Assert.Equal(TestData.UtcNow, result.Value.CreatedAt);
        _projects.Verify(
            repository => repository.AddAsync(
                It.Is<Project>(project => project.Name == "Web App" && project.Description == "Main app"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_EmptyName_ReturnsValidationError(string name)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(new ProjectInput(name, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Enter a project name.", result.Error);
        _projects.Verify(
            repository => repository.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_NameExceedsMaxLength_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(new ProjectInput(new string('a', 101), "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Project name cannot exceed 100 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_DescriptionRequiredBySettings_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService(settings => settings.Api.RequireProjectDescription = true);

        // Act
        var result = await service.CreateAsync(new ProjectInput("Web App", "   "));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Project description is required by the current settings.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_ProjectNotFound_ReturnsNotFound()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        _projects
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Project?)null);

        // Act
        var result = await service.UpdateAsync(id, new ProjectInput("Web App", "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.NotFound, result.ErrorType);
        Assert.Equal("Project not found.", result.Error);
        _projects.Verify(
            repository => repository.UpdateAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ValidInput_ReturnsUpdatedProject()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        var existing = TestData.CreateProject("Old name", "Old description", id);

        _projects
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _projects
            .Setup(repository => repository.UpdateAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await service.UpdateAsync(id, new ProjectInput("  New name  ", "  New description  "));

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal("New name", result.Value!.Name);
        Assert.Equal("New description", result.Value.Description);
        _projects.Verify(
            repository => repository.UpdateAsync(
                It.Is<Project>(project => project.Id == id && project.Name == "New name"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletionDisabled_ReturnsForbidden()
    {
        // Arrange
        var service = CreateService(settings => settings.Api.AllowProjectDeletion = false);

        // Act
        var result = await service.DeleteAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Forbidden, result.ErrorType);
        Assert.Equal("Project deletion is disabled in settings.", result.Error);
        _projects.Verify(
            repository => repository.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_NameAtMaxLength_ReturnsSuccess()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ProjectInput(new string('a', 100), "Description"));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(100, result.Value!.Name.Length);
    }

    [Fact]
    public async Task CreateAsync_DescriptionExceedsMaxLength_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ProjectInput("Web App", new string('d', 1001)));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Project description cannot exceed 1000 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_DescriptionAtMaxLength_ReturnsSuccess()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ProjectInput("Web App", new string('d', 1000)));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(1000, result.Value!.Description.Length);
    }

    [Fact]
    public async Task DeleteAsync_ExistingProject_DeletesProject()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        _projects
            .Setup(repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await service.DeleteAsync(id);

        // Assert
        Assert.True(result.Succeeded);
        _projects.Verify(
            repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ProjectNotFound_ReturnsNotFound()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        _projects
            .Setup(repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await service.DeleteAsync(id);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.NotFound, result.ErrorType);
        Assert.Equal("Project not found.", result.Error);
    }

    [Fact]
    public async Task GetPagedAsync_ZeroPageSize_UsesDefaultPageSize()
    {
        // Arrange
        var service = CreateService();
        _projects
            .Setup(repository => repository.GetPagedAsync(
                1, 2, string.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Project>([], 1, 2, 0));

        // Act
        await service.GetPagedAsync(1, 0, null);

        // Assert
        _projects.Verify(
            repository => repository.GetPagedAsync(1, 2, string.Empty, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetPagedAsync_PageSizeAboveMax_ClampsToMaxPageSize()
    {
        // Arrange
        var service = CreateService();
        _projects
            .Setup(repository => repository.GetPagedAsync(
                1, 50, string.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Project>([], 1, 50, 0));

        // Act
        await service.GetPagedAsync(1, 51, null);

        // Assert
        _projects.Verify(
            repository => repository.GetPagedAsync(1, 50, string.Empty, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetPagedAsync_PageSizeAtMax_KeepsValue()
    {
        // Arrange
        var service = CreateService();
        _projects
            .Setup(repository => repository.GetPagedAsync(
                1, 50, string.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Project>([], 1, 50, 0));

        // Act
        await service.GetPagedAsync(1, 50, null);

        // Assert
        _projects.Verify(
            repository => repository.GetPagedAsync(1, 50, string.Empty, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetPagedAsync_PageBelowOne_UsesFirstPage()
    {
        // Arrange
        var service = CreateService();
        _projects
            .Setup(repository => repository.GetPagedAsync(
                1, 2, string.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Project>([], 1, 2, 0));

        // Act
        await service.GetPagedAsync(0, 0, null);

        // Assert
        _projects.Verify(
            repository => repository.GetPagedAsync(1, 2, string.Empty, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
