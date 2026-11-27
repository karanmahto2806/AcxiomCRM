using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class ActivitiesController : BaseMvcController
{
    private readonly IActivityService _activityService;

    public ActivitiesController(IActivityService activityService)
    {
        _activityService = activityService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? activityType, DateTime? date, string? status, string? assignedTo, int page = 1)
    {
        var model = await _activityService.SearchAsync(activityType, date, status, assignedTo, page);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = await _activityService.PrepareCreateFormAsync();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ActivityFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _activityService.PopulateOptionsAsync(model);
            return View(model);
        }

        var (success, _, errors) = await _activityService.CreateAsync(model);
        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            await _activityService.PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Activity logged successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (form, forbidden) = await _activityService.GetForEditAsync(id);
        if (forbidden) return Forbid();
        if (form == null) return NotFound();

        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ActivityFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _activityService.PopulateOptionsAsync(model);
            return View(model);
        }

        var (success, notFound, forbidden, errors) = await _activityService.UpdateAsync(model);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            await _activityService.PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Activity updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, notFound, forbidden, message) = await _activityService.DeleteAsync(id);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
