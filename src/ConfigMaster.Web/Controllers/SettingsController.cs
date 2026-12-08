using ConfigMaster.Core.Options;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Web.Controllers;

public sealed class SettingsController(IOptions<AppSettings> settings) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View(new SettingsViewModel
        {
            Settings = settings.Value
        });
    }
}
