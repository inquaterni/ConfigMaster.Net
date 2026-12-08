using System.Diagnostics;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Services;
using ConfigMaster.Web.Models;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Web.Controllers;

public sealed class HomeController(IDashboardService dashboard, IOptions<AppSettings> settings)
    : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var summary = await dashboard.GetSummaryAsync(cancellationToken);

        return View(new HomeIndexViewModel
        {
            Summary = summary,
            Service = settings.Value.Service
        });
    }

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    [HttpGet]
    [ActionName("StatusCode")]
    public IActionResult HttpStatusCode(int code)
    {
        Response.StatusCode = code;
        return View("StatusCode", code);
    }
}
