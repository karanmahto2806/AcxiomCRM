using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class FollowUpsController : BaseMvcController
{
    private readonly IFollowUpService _followUpService;

    public FollowUpsController(IFollowUpService followUpService)
    {
        _followUpService = followUpService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateTime? date, string? status, string? assignedTo, string? relatedSearch, string? scheduleView, int page = 1)
    {
        var model = await _followUpService.SearchAsync(date, status, assignedTo, relatedSearch, scheduleView, page);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = await _followUpService.PrepareCreateFormAsync();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(FollowUpFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _followUpService.PopulateOptionsAsync(model);
            return View(model);
        }

        var (success, _, errors) = await _followUpService.CreateAsync(model);
        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            await _followUpService.PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Follow-up scheduled successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (form, forbidden) = await _followUpService.GetForEditAsync(id);
        if (forbidden) return Forbid();
        if (form == null) return NotFound();

        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(FollowUpFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _followUpService.PopulateOptionsAsync(model);
            return View(model);
        }

        var (success, notFound, forbidden, errors) = await _followUpService.UpdateAsync(model);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            await _followUpService.PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Follow-up updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id)
    {
        var (success, notFound, forbidden, message) = await _followUpService.CompleteAsync(id);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, notFound, forbidden, message) = await _followUpService.DeleteAsync(id);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
