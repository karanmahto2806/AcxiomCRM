using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class LeadsController : BaseMvcController
{
    private readonly ILeadService _leadService;
    private readonly ICurrentUserService _currentUser;

    public LeadsController(ILeadService leadService, ICurrentUserService currentUser)
    {
        _leadService = leadService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? name, string? company, string? status, string? assignedTo, int page = 1)
    {
        var model = await _leadService.SearchAsync(name, company, status, assignedTo, page);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var (details, forbidden) = await _leadService.GetDetailsAsync(id);
        if (forbidden) return Forbid();
        if (details == null) return NotFound();

        return View(details);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new LeadFormViewModel
        {
            AssignedTo = _currentUser.UserId,
            UserOptions = _currentUser.CanViewTeamRecords ? await _leadService.GetAssignableUsersAsync() : new(),
            AllowedStatuses = _leadService.GetAllowedNextStatuses(null)
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(LeadFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.UserOptions = _currentUser.CanViewTeamRecords ? await _leadService.GetAssignableUsersAsync() : new();
            model.AllowedStatuses = _leadService.GetAllowedNextStatuses(null);
            return View(model);
        }

        var (success, leadId, errors) = await _leadService.CreateAsync(model);
        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            model.UserOptions = _currentUser.CanViewTeamRecords ? await _leadService.GetAssignableUsersAsync() : new();
            model.AllowedStatuses = _leadService.GetAllowedNextStatuses(null);
            return View(model);
        }

        TempData["SuccessMessage"] = "Lead created successfully.";
        return RedirectToAction(nameof(Details), new { id = leadId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (form, forbidden) = await _leadService.GetForEditAsync(id);
        if (forbidden) return Forbid();
        if (form == null) return NotFound();

        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(LeadFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var existing = await _leadService.GetForEditAsync(model.LeadId);
            model.UserOptions = _currentUser.CanViewTeamRecords ? await _leadService.GetAssignableUsersAsync() : new();
            model.AllowedStatuses = existing.Form?.AllowedStatuses ?? _leadService.GetAllowedNextStatuses(model.Status);
            return View(model);
        }

        var (success, notFound, forbidden, errors) = await _leadService.UpdateAsync(model);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            var existing = await _leadService.GetForEditAsync(model.LeadId);
            model.UserOptions = _currentUser.CanViewTeamRecords ? await _leadService.GetAssignableUsersAsync() : new();
            model.AllowedStatuses = existing.Form?.AllowedStatuses ?? _leadService.GetAllowedNextStatuses(model.Status);
            return View(model);
        }

        TempData["SuccessMessage"] = "Lead updated successfully.";
        return RedirectToAction(nameof(Details), new { id = model.LeadId });
    }

    [HttpGet]
    public async Task<IActionResult> Convert(int id)
    {
        var (model, forbidden, error) = await _leadService.GetForConvertAsync(id);
        if (forbidden) return Forbid();
        if (model == null)
        {
            TempData["ErrorMessage"] = error ?? "Lead cannot be converted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Convert(ConvertLeadViewModel model)
    {
        if (!model.CreateOpportunity)
        {
            ModelState.Remove(nameof(model.OpportunityAmount));
            ModelState.Remove(nameof(model.OpportunityName));
            ModelState.Remove(nameof(model.ExpectedCloseDate));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (success, notFound, forbidden, customerId, errors) = await _leadService.ConvertAsync(model);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            return View(model);
        }

        TempData["SuccessMessage"] = "Lead converted to Customer successfully!";
        return RedirectToAction("Details", "Customers", new { id = customerId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, notFound, forbidden, message) = await _leadService.DeleteAsync(id);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
