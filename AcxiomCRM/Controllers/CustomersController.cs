using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class CustomersController : BaseMvcController
{
    private readonly ICustomerService _customerService;
    private readonly ICurrentUserService _currentUser;

    public CustomersController(ICustomerService customerService, ICurrentUserService currentUser)
    {
        _customerService = customerService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? name, string? email, string? phone, string? company, int page = 1)
    {
        var model = await _customerService.SearchAsync(name, email, phone, company, page);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var (details, forbidden) = await _customerService.GetDetailsAsync(id);
        if (forbidden) return Forbid();
        if (details == null) return NotFound();

        return View(details);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new CustomerFormViewModel
        {
            OwnerId = _currentUser.UserId,
            OwnerOptions = _currentUser.CanViewTeamRecords
                ? await _customerService.GetOwnerOptionsAsync()
                : new()
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.OwnerOptions = _currentUser.CanViewTeamRecords
                ? await _customerService.GetOwnerOptionsAsync()
                : new();
            return View(model);
        }

        var (success, customerId, errors) = await _customerService.CreateAsync(model);
        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            model.OwnerOptions = _currentUser.CanViewTeamRecords
                ? await _customerService.GetOwnerOptionsAsync()
                : new();
            return View(model);
        }

        TempData["SuccessMessage"] = "Customer created successfully.";
        return RedirectToAction(nameof(Details), new { id = customerId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (form, forbidden) = await _customerService.GetForEditAsync(id);
        if (forbidden) return Forbid();
        if (form == null) return NotFound();

        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.OwnerOptions = _currentUser.CanViewTeamRecords
                ? await _customerService.GetOwnerOptionsAsync()
                : new();
            return View(model);
        }

        var (success, notFound, forbidden, errors) = await _customerService.UpdateAsync(model);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        if (!success)
        {
            foreach (var err in errors) ModelState.AddModelError(string.Empty, err);
            model.OwnerOptions = _currentUser.CanViewTeamRecords
                ? await _customerService.GetOwnerOptionsAsync()
                : new();
            return View(model);
        }

        TempData["SuccessMessage"] = "Customer updated successfully.";
        return RedirectToAction(nameof(Details), new { id = model.CustomerId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, notFound, forbidden, message) = await _customerService.DeleteAsync(id);
        if (forbidden) return Forbid();
        if (notFound) return NotFound();

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
