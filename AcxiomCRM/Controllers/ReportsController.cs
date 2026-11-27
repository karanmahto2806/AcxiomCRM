using AcxiomCRM.Services;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class ReportsController : BaseMvcController
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string reportType = "customer",
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? status = null,
        string? ownerId = null,
        string sortOrder = "desc",
        int page = 1)
    {
        var (model, forbidden) = await _reportService.GenerateAsync(
            reportType, fromDate, toDate, status, ownerId, sortOrder, page);

        if (forbidden) return Forbid();
        if (model == null) return NotFound();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Export(
        string reportType = "customer",
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? status = null,
        string? ownerId = null,
        string sortOrder = "desc")
    {
        var (csvBytes, fileName, forbidden) = await _reportService.ExportCsvAsync(
            reportType, fromDate, toDate, status, ownerId, sortOrder);

        if (forbidden) return Forbid();
        if (csvBytes == null) return NotFound();

        return File(csvBytes, "text/csv", fileName);
    }
}
