using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Services;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Web.Controllers;

public sealed class ConfigEntriesController(
    IConfigEntryService entries,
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
        var result = await entries.GetPagedAsync(page, pageSize, projectId, q, cancellationToken);
        var projects1 = await projects.GetAllAsync(cancellationToken);

        return View(new ConfigEntryIndexViewModel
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
        var entry = await entries.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : View(entry);
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        Guid? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var projects1 = await projects.GetAllAsync(cancellationToken);
        if (projects1.Count == 0)
        {
            TempData["ErrorMessage"] = "Create a project first - configuration entries belong to projects.";
            return RedirectToAction("Create", "Projects");
        }

        return View(new ConfigEntryCreateViewModel
        {
            ProjectId = projectId,
            AvailableProjects = projects1,
            MaxValueLength = options.Value.ConfigEntries.MaxValueLength
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ConfigEntryCreateViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProjectsAsync(model, cancellationToken);
            return View(model);
        }

        var result = await entries.CreateAsync(
            new ConfigEntryCreateInput(
                model.ProjectId!.Value,
                model.Key,
                model.Value),
            cancellationToken);

        if (!result.Succeeded)
        {
            await PopulateProjectsAsync(model, cancellationToken);
            return HandleServiceFailure(result, () => View(model));
        }

        TempData["SuccessMessage"] = "Configuration entry created.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken = default)
    {
        var entry = await entries.GetByIdAsync(id, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }

        return View(new ConfigEntryEditViewModel
        {
            Id = entry.Id,
            ProjectName = entry.Project?.Name ?? "-",
            Key = entry.Key,
            Value = entry.Value,
            MaxValueLength = options.Value.ConfigEntries.MaxValueLength
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        ConfigEntryEditViewModel model,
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

        var result = await entries.UpdateAsync(
            id,
            new ConfigEntryUpdateInput(model.Key, model.Value),
            cancellationToken);

        if (!result.Succeeded)
        {
            return HandleServiceFailure(result, () => View(model));
        }

        TempData["SuccessMessage"] = "Changes saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        var entry = await entries.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : View(entry);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await entries.DeleteAsync(id, cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Configuration entry deleted.";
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
        ConfigEntryCreateViewModel model,
        CancellationToken cancellationToken)
    {
        model.AvailableProjects = await projects.GetAllAsync(cancellationToken);
        model.MaxValueLength = options.Value.ConfigEntries.MaxValueLength;
    }
}
