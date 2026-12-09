using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Services;
using ConfigMaster.Tests.TestHelpers;
using ConfigMaster.Web.Controllers;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ConfigMaster.Tests.Controllers;

public sealed class HomeControllerTests
{
    private readonly Mock<IDashboardService> _dashboard = new();

    [Fact]
    public async Task Index_ReturnsViewWithDashboardSummaryAndServiceInfo()
    {
        // Arrange
        var summary = new DashboardSummary(
            ProjectCount: 2,
            FeatureFlagCount: 3,
            EnabledFeatureFlagCount: 2,
            ConfigEntryCount: 4,
            RecentProjects: new List<Project> { TestData.CreateProject() });

        _dashboard
            .Setup(service => service.GetSummaryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);

        var controller = ControllerTestHelper.Initialize(
            new HomeController(_dashboard.Object, TestData.CreateOptions()));

        // Act
        var result = await controller.Index();

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<HomeIndexViewModel>(view.Model);
        Assert.Same(summary, model.Summary);
        Assert.Equal("ConfigMaster", model.Service.Name);
    }
}
