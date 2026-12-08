using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace ConfigMaster.Tests.TestHelpers;

internal static class ControllerTestHelper
{
    public static T Initialize<T>(T controller) where T : Controller
    {
        var httpContext = new DefaultHttpContext();

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
        controller.TempData = new TempDataDictionary(
            httpContext,
            Mock.Of<ITempDataProvider>());

        return controller;
    }

    public static T WithLocalUrl<T>(T controller, bool isLocal = true) where T : Controller
    {
        var urlHelper = new Mock<IUrlHelper>();
        urlHelper
            .Setup(helper => helper.IsLocalUrl(It.IsAny<string>()))
            .Returns(isLocal);

        controller.Url = urlHelper.Object;
        return controller;
    }
}
