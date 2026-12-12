using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Repositories;
using ConfigMaster.Core.Services;
using ConfigMaster.Tests.TestHelpers;
using Moq;

namespace ConfigMaster.Tests.Services;

public sealed class FeatureFlagServiceTests
{
    private readonly Mock<IFeatureFlagRepository> _flags = new();
    private readonly Mock<IProjectRepository> _projects = new();
    private readonly TimeProvider _timeProvider = TestData.CreateTimeProvider();

    private FeatureFlagService CreateService(Action<AppSettings>? configure = null) =>
        new(_flags.Object, _projects.Object, TestData.CreateOptions(configure), _timeProvider);

    [Fact]
    public async Task CreateAsync_ValidInput_ReturnsSuccessAndPersistsFlag()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();

        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _flags
            .Setup(repository => repository.CountByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "dark_mode", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);
        _flags
            .Setup(repository => repository.AddAsync(It.IsAny<FeatureFlag>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(projectId, "  dark_mode  ", true, "  Dark theme  "));

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal(projectId, result.Value!.ProjectId);
        Assert.Equal("dark_mode", result.Value.Key);
        Assert.Equal("Dark theme", result.Value.Description);
        Assert.True(result.Value.Enabled);
        Assert.Equal(TestData.UtcNow, result.Value.CreatedAt);
        _flags.Verify(
            repository => repository.AddAsync(
                It.Is<FeatureFlag>(flag => flag.Key == "dark_mode" && flag.ProjectId == projectId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_EmptyKey_ReturnsValidationError(string key)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(Guid.NewGuid(), key, true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Enter a flag key.", result.Error);
        _flags.Verify(
            repository => repository.AddAsync(It.IsAny<FeatureFlag>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("A1")]
    [InlineData("1abc")]
    [InlineData("bad key")]
    public async Task CreateAsync_InvalidKeyFormat_ReturnsValidationError(string key)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(Guid.NewGuid(), key, true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal(
            "Key must start with a lowercase Latin letter and contain only lowercase letters, digits, dots, hyphens or underscores.",
            result.Error);
    }

    [Fact]
    public async Task CreateAsync_ProjectDoesNotExist_ReturnsValidationError()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();

        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(projectId, "dark_mode", true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("The selected project does not exist.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_MaxFlagsReached_ReturnsValidationError()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();

        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _flags
            .Setup(repository => repository.CountByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(projectId, "dark_mode", true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("The maximum number of flags per project is 5.", result.Error);
        _flags.Verify(
            repository => repository.AddAsync(It.IsAny<FeatureFlag>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DuplicateKey_ReturnsConflict()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();
        var existing = TestData.CreateFlag(projectId, "dark_mode");

        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _flags
            .Setup(repository => repository.CountByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "dark_mode", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(projectId, "dark_mode", true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Conflict, result.ErrorType);
        Assert.Equal("A flag with this key already exists in this project.", result.Error);
        _flags.Verify(
            repository => repository.AddAsync(It.IsAny<FeatureFlag>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_FlagNotFound_ReturnsNotFound()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();

        _flags
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await service.UpdateAsync(
            id, new FeatureFlagUpdateInput("dark_mode", true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.NotFound, result.ErrorType);
        Assert.Equal("Feature flag not found.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateKey_ReturnsConflict()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var flag = TestData.CreateFlag(projectId, "dark_mode", true, id);
        var other = TestData.CreateFlag(projectId, "beta_search", true, Guid.NewGuid());

        _flags
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(flag);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "beta_search", It.IsAny<CancellationToken>()))
            .ReturnsAsync(other);

        // Act
        var result = await service.UpdateAsync(
            id, new FeatureFlagUpdateInput("beta_search", true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Conflict, result.ErrorType);
        Assert.Equal("A flag with this key already exists in this project.", result.Error);
        _flags.Verify(
            repository => repository.UpdateAsync(It.IsAny<FeatureFlag>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ValidInput_UpdatesFlag()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var flag = TestData.CreateFlag(projectId, "dark_mode", true, id);

        _flags
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(flag);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "dark_mode", It.IsAny<CancellationToken>()))
            .ReturnsAsync(flag);
        _flags
            .Setup(repository => repository.UpdateAsync(It.IsAny<FeatureFlag>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await service.UpdateAsync(
            id, new FeatureFlagUpdateInput("  dark_mode  ", false, "  Updated  "));

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal("dark_mode", result.Value!.Key);
        Assert.False(result.Value.Enabled);
        Assert.Equal("Updated", result.Value.Description);
        _flags.Verify(
            repository => repository.UpdateAsync(
                It.Is<FeatureFlag>(updated => updated.Id == id && !updated.Enabled),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SetEnabledAsync_FlagNotFound_ReturnsNotFound()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();

        _flags
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await service.SetEnabledAsync(id, false);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.NotFound, result.ErrorType);
        Assert.Equal("Feature flag not found.", result.Error);
    }

    [Fact]
    public async Task SetEnabledAsync_ExistingFlag_UpdatesState()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        var flag = TestData.CreateFlag(Guid.NewGuid(), "dark_mode", true, id);

        _flags
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(flag);
        _flags
            .Setup(repository => repository.UpdateAsync(It.IsAny<FeatureFlag>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await service.SetEnabledAsync(id, false);

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.False(result.Value!.Enabled);
        Assert.Equal(id, result.Value.Id);
    }

    [Fact]
    public async Task DeleteAsync_DeletionDisabled_ReturnsForbidden()
    {
        // Arrange
        var service = CreateService(settings => settings.Api.AllowFlagDeletion = false);

        // Act
        var result = await service.DeleteAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Forbidden, result.ErrorType);
        Assert.Equal("Feature flag deletion is disabled in settings.", result.Error);
        _flags.Verify(
            repository => repository.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_KeyTooShort_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(Guid.NewGuid(), "a", true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Key must be between 2 and 64 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_KeyAtMinLength_ReturnsSuccess()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();
        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _flags
            .Setup(repository => repository.CountByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "ab", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(projectId, "ab", true, "Description"));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal("ab", result.Value!.Key);
    }

    [Fact]
    public async Task CreateAsync_KeyTooLong_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(
                Guid.NewGuid(), "a" + new string('b', 64), true, "Description"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Key must be between 2 and 64 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_KeyAtMaxLength_ReturnsSuccess()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();
        var key = "a" + new string('b', 63);
        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _flags
            .Setup(repository => repository.CountByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, key, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(projectId, key, true, "Description"));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(key, result.Value!.Key);
    }

    [Fact]
    public async Task CreateAsync_DescriptionExceedsMaxLength_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(
                Guid.NewGuid(), "dark_mode", true, new string('d', 501)));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Flag description cannot exceed 500 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_DescriptionAtMaxLength_ReturnsSuccess()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();
        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _flags
            .Setup(repository => repository.CountByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "dark_mode", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(
                projectId, "dark_mode", true, new string('d', 500)));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(500, result.Value!.Description.Length);
    }

    [Fact]
    public async Task CreateAsync_BelowMaxFlags_ReturnsSuccess()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();
        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _flags
            .Setup(repository => repository.CountByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(4);
        _flags
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "dark_mode", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await service.CreateAsync(
            new FeatureFlagCreateInput(projectId, "dark_mode", true, "Description"));

        // Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task DeleteAsync_ExistingFlag_DeletesFlag()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        _flags
            .Setup(repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await service.DeleteAsync(id);

        // Assert
        Assert.True(result.Succeeded);
        _flags.Verify(
            repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_FlagNotFound_ReturnsNotFound()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        _flags
            .Setup(repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await service.DeleteAsync(id);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.NotFound, result.ErrorType);
        Assert.Equal("Feature flag not found.", result.Error);
    }
}
