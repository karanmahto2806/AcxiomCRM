using AcxiomCRM.Services;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class DashboardController : BaseMvcController
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string range = "all", DateTime? fromDate = null, DateTime? toDate = null)
    {
        var model = await _dashboardService.GetDashboardAsync(range, fromDate, toDate);
        return View(model);
    }
}
