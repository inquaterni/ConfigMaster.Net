using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Services;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Web.Controllers;

public sealed class FeatureFlagsController(
    IFeatureFlagService flags,
    IProjectService projects,
    IOptions<AppSettings> options)
    : AppControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(
        int page = 1,
        int pageSize = 0,
        Guid? projectId = null,
        string? q = null,
        CancellationToken cancellationToken = default)
    {
        var result = await flags.GetPagedAsync(page, pageSize, projectId, q, cancellationToken);
        var projects1 = await projects.GetAllAsync(cancellationToken);

        return View(new FeatureFlagIndexViewModel
        {
            Page = result,
            Search = q,
            ProjectId = projectId,
            AvailableProjects = projects1
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken = default)
    {
        var flag = await flags.GetByIdAsync(id, cancellationToken);
        return flag is null ? NotFound() : View(flag);
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        Guid? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var projects1 = await projects.GetAllAsync(cancellationToken);
        if (projects1.Count == 0)
        {
            TempData["ErrorMessage"] = "Create a project first - feature flags belong to projects.";
            return RedirectToAction("Create", "Projects");
        }

        return View(new FeatureFlagCreateViewModel
        {
            ProjectId = projectId,
            Enabled = options.Value.FeatureFlags.DefaultEnabled,
            AvailableProjects = projects1,
            MaxPerProject = options.Value.FeatureFlags.MaxPerProject
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        FeatureFlagCreateViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProjectsAsync(model, cancellationToken);
            return View(model);
        }

        var result = await flags.CreateAsync(
            new FeatureFlagCreateInput(
                model.ProjectId!.Value,
                model.Key,
                model.Enabled,
                model.Description),
            cancellationToken);

        if (!result.Succeeded)
        {
            await PopulateProjectsAsync(model, cancellationToken);
            return HandleServiceFailure(result, () => View(model));
        }

        TempData["SuccessMessage"] = "Feature flag created.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken = default)
    {
        var flag = await flags.GetByIdAsync(id, cancellationToken);
        if (flag is null)
        {
            return NotFound();
        }

        return View(new FeatureFlagEditViewModel
        {
            Id = flag.Id,
            ProjectName = flag.Project?.Name ?? "-",
            Key = flag.Key,
            Enabled = flag.Enabled,
            Description = flag.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        FeatureFlagEditViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (model.Id != id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await flags.UpdateAsync(
            id,
            new FeatureFlagUpdateInput(model.Key, model.Enabled, model.Description),
            cancellationToken);

        if (!result.Succeeded)
        {
            return HandleServiceFailure(result, () => View(model));
        }

        TempData["SuccessMessage"] = "Changes saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(
        Guid id,
        bool enabled,
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        var result = await flags.SetEnabledAsync(id, enabled, cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = enabled
                ? "Feature flag enabled."
                : "Feature flag disabled.";
        }
        else if (result.ErrorType == ServiceError.NotFound)
        {
            return NotFound();
        }
        else
        {
            TempData["ErrorMessage"] = result.Error;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        var flag = await flags.GetByIdAsync(id, cancellationToken);
        return flag is null ? NotFound() : View(flag);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await flags.DeleteAsync(id, cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Feature flag deleted.";
            return RedirectToAction(nameof(Index));
        }

        if (result.ErrorType == ServiceError.NotFound)
        {
            return NotFound();
        }

        TempData["ErrorMessage"] = result.Error;
        return RedirectToAction(nameof(Delete), new { id });
    }

    private async Task PopulateProjectsAsync(
        FeatureFlagCreateViewModel model,
        CancellationToken cancellationToken)
    {
        model.AvailableProjects = await projects.GetAllAsync(cancellationToken);
        model.MaxPerProject = options.Value.FeatureFlags.MaxPerProject;
    }
}
