using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Repositories;
using ConfigMaster.Core.Services;
using ConfigMaster.Tests.TestHelpers;
using Moq;

namespace ConfigMaster.Tests.Services;

public sealed class ConfigEntryServiceTests
{
    private readonly Mock<IConfigEntryRepository> _entries = new();
    private readonly Mock<IProjectRepository> _projects = new();
    private readonly TimeProvider _timeProvider = TestData.CreateTimeProvider();

    private ConfigEntryService CreateService(Action<AppSettings>? configure = null) =>
        new(_entries.Object, _projects.Object, TestData.CreateOptions(configure), _timeProvider);

    [Fact]
    public async Task CreateAsync_ValidInput_ReturnsSuccessAndPersistsEntry()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();

        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _entries
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "max_upload_size_mb", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConfigEntry?)null);
        _entries
            .Setup(repository => repository.AddAsync(It.IsAny<ConfigEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(projectId, "  max_upload_size_mb  ", "  50  "));

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal(projectId, result.Value!.ProjectId);
        Assert.Equal("max_upload_size_mb", result.Value.Key);
        Assert.Equal("50", result.Value.Value);
        Assert.Equal(TestData.UtcNow, result.Value.CreatedAt);
        _entries.Verify(
            repository => repository.AddAsync(
                It.Is<ConfigEntry>(entry => entry.Key == "max_upload_size_mb" && entry.Value == "50"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_EmptyValue_ReturnsValidationError(string value)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(Guid.NewGuid(), "api_rate_limit", value));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Enter a configuration value.", result.Error);
        _entries.Verify(
            repository => repository.AddAsync(It.IsAny<ConfigEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ValueExceedsMaxLength_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(Guid.NewGuid(), "api_rate_limit", new string('9', 129)));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Value cannot exceed 128 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_DuplicateKey_ReturnsConflict()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();
        var existing = TestData.CreateConfigEntry(projectId, "api_rate_limit", "1000");

        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _entries
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "api_rate_limit", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(projectId, "api_rate_limit", "500"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Conflict, result.ErrorType);
        Assert.Equal("A configuration entry with this key already exists in this project.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_EntryNotFound_ReturnsNotFound()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();

        _entries
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConfigEntry?)null);

        // Act
        var result = await service.UpdateAsync(
            id, new ConfigEntryUpdateInput("api_rate_limit", "1000"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.NotFound, result.ErrorType);
        Assert.Equal("Configuration entry not found.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateKey_ReturnsConflict()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var entry = TestData.CreateConfigEntry(projectId, "api_rate_limit", "1000", id);
        var other = TestData.CreateConfigEntry(projectId, "max_upload_size_mb", "50", Guid.NewGuid());

        _entries
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _entries
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "max_upload_size_mb", It.IsAny<CancellationToken>()))
            .ReturnsAsync(other);

        // Act
        var result = await service.UpdateAsync(
            id, new ConfigEntryUpdateInput("max_upload_size_mb", "50"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Conflict, result.ErrorType);
        Assert.Equal("A configuration entry with this key already exists in this project.", result.Error);
    }

    [Fact]
    public async Task DeleteAsync_DeletionDisabled_ReturnsForbidden()
    {
        // Arrange
        var service = CreateService(settings => settings.Api.AllowConfigDeletion = false);

        // Act
        var result = await service.DeleteAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Forbidden, result.ErrorType);
        Assert.Equal("Configuration entry deletion is disabled in settings.", result.Error);
        _entries.Verify(
            repository => repository.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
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
            new ConfigEntryCreateInput(Guid.NewGuid(), key, "1000"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Enter a configuration key.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_KeyTooShort_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(Guid.NewGuid(), "a", "1000"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("Key must be between 2 and 64 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_KeyTooLong_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(Guid.NewGuid(), "a" + new string('b', 64), "1000"));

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
        _entries
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "ab", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConfigEntry?)null);

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(projectId, "ab", "1000"));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal("ab", result.Value!.Key);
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
        _entries
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, key, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConfigEntry?)null);

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(projectId, key, "1000"));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(key, result.Value!.Key);
    }

    [Fact]
    public async Task CreateAsync_InvalidKeyFormat_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(Guid.NewGuid(), "1api_rate", "1000"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal(
            "Key must start with a lowercase Latin letter and contain only lowercase letters, digits, dots, hyphens or underscores.",
            result.Error);
    }

    [Fact]
    public async Task CreateAsync_ValueAtMaxLength_ReturnsSuccess()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var service = CreateService();
        _projects
            .Setup(repository => repository.ExistsAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _entries
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "api_rate_limit", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConfigEntry?)null);

        // Act
        var result = await service.CreateAsync(
            new ConfigEntryCreateInput(projectId, "api_rate_limit", new string('9', 128)));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(128, result.Value!.Value.Length);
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
            new ConfigEntryCreateInput(projectId, "api_rate_limit", "1000"));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.Validation, result.ErrorType);
        Assert.Equal("The selected project does not exist.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_ValidInput_UpdatesEntry()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var entry = TestData.CreateConfigEntry(projectId, "api_rate_limit", "1000", id);
        _entries
            .Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _entries
            .Setup(repository => repository.GetByProjectAndKeyAsync(
                projectId, "api_rate_limit", It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _entries
            .Setup(repository => repository.UpdateAsync(It.IsAny<ConfigEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await service.UpdateAsync(
            id, new ConfigEntryUpdateInput("  api_rate_limit  ", "  2000  "));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal("2000", result.Value!.Value);
        _entries.Verify(
            repository => repository.UpdateAsync(
                It.Is<ConfigEntry>(updated => updated.Id == id && updated.Value == "2000"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ExistingEntry_DeletesEntry()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        _entries
            .Setup(repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await service.DeleteAsync(id);

        // Assert
        Assert.True(result.Succeeded);
        _entries.Verify(
            repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_EntryNotFound_ReturnsNotFound()
    {
        // Arrange
        var service = CreateService();
        var id = Guid.NewGuid();
        _entries
            .Setup(repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await service.DeleteAsync(id);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ServiceError.NotFound, result.ErrorType);
        Assert.Equal("Configuration entry not found.", result.Error);
    }
}
