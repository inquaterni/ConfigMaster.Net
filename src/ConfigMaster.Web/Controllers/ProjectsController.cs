using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Services;
using ConfigMaster.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ConfigMaster.Web.Controllers;

public sealed class ProjectsController(IProjectService projects) : AppControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(
        int page = 1,
        int pageSize = 0,
        string? q = null,
        CancellationToken cancellationToken = default)
    {
        var result = await projects.GetPagedAsync(page, pageSize, q, cancellationToken);

        return View(new ProjectIndexViewModel
        {
            Page = result,
            Search = q
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await projects.GetWithDetailsAsync(id, cancellationToken);
        return project is null ? NotFound() : View(project);
    }

    [HttpGet]
    public IActionResult Create() => View(new ProjectFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ProjectFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await projects.CreateAsync(
            new ProjectInput(model.Name, model.Description),
            cancellationToken);

        if (!result.Succeeded)
        {
            return HandleServiceFailure(result, () => View(model));
        }

        TempData["SuccessMessage"] = "Project created.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await projects.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        return View(new ProjectFormViewModel
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        ProjectFormViewModel model,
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

        var result = await projects.UpdateAsync(
            id,
            new ProjectInput(model.Name, model.Description),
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
        var project = await projects.GetByIdAsync(id, cancellationToken);
        return project is null ? NotFound() : View(project);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await projects.DeleteAsync(id, cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Project deleted.";
            return RedirectToAction(nameof(Index));
        }

        if (result.ErrorType == ServiceError.NotFound)
        {
            return NotFound();
        }

        TempData["ErrorMessage"] = result.Error;
        return RedirectToAction(nameof(Delete), new { id });
    }
}
