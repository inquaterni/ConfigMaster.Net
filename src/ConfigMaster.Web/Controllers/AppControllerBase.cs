using ConfigMaster.Core.Common;
using Microsoft.AspNetCore.Mvc;

namespace ConfigMaster.Web.Controllers;

public abstract class AppControllerBase : Controller
{
    /// <summary>
    /// Maps a service failure to an HTTP result. Validation and conflict errors
    /// are added to ModelState and the supplied invalid view is returned.
    /// </summary>
    protected IActionResult HandleServiceFailure(
        ServiceResultBase result,
        Func<IActionResult> invalidView)
    {
        return result.ErrorType switch
        {
            ServiceError.NotFound => NotFound(),
            ServiceError.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            _ => AddErrorsAndReturn(result, invalidView)
        };
    }

    private IActionResult AddErrorsAndReturn(
        ServiceResultBase result,
        Func<IActionResult> invalidView)
    {
        if (!string.IsNullOrWhiteSpace(result.Error))
        {
            ModelState.AddModelError(string.Empty, result.Error);
        }

        return invalidView();
    }
}
