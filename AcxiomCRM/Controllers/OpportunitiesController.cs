using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class OpportunitiesController : BaseMvcController
{
    private readonly IOpportunityService _opportunityService;

    public OpportunitiesController(IOpportunityService opportunityService)
    {
        _opportunityService = opportunityService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? name, int? customerId, string? stage, string? status, int page = 1)
    {
        var model = await _opportunityService.SearchAsync(name, customerId, stage, status, page);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var (details, forbidden) = await _opportunityService.GetDetailsAsync(id);
        if (forbidden) return Forbid();
        if (details == null) return NotFound();

        return View(details);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = await _opportunityService.PrepareCreateFormAsync();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(OpportunityFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _opportunityService.PopulateOptionsAsync(model);
            return View(model);
        }

        var (success, opportunityId, errors) = await _opportunityService.CreateAsync(model);
        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            await _opportunityService.PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Opportunity created successfully.";
        return RedirectToAction(nameof(Details), new { id = opportunityId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (form, forbidden) = await _opportunityService.GetForEditAsync(id);
        if (forbidden) return Forbid();
        if (form == null) return NotFound();

        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(OpportunityFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _opportunityService.PopulateOptionsAsync(model);
            return View(model);
        }

        var (success, notFound, forbidden, errors) = await _opportunityService.UpdateAsync(model);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            await _opportunityService.PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Opportunity updated successfully.";
        return RedirectToAction(nameof(Details), new { id = model.OpportunityId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, notFound, forbidden, message) = await _opportunityService.DeleteAsync(id);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
