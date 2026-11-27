using AcxiomCRM.Data;
using AcxiomCRM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

// AuditLog is append-only: only Index (read/filter) is exposed to Admin.
[Authorize(Policy = Policies.AdminOnly)]
public class AuditLogsController : BaseMvcController
{
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? userId, string? module, string? actionName, DateTime? fromDate, DateTime? toDate, int page = 1)
    {
        var model = await _auditService.SearchAsync(userId, module, actionName, fromDate, toDate, page);
        return View(model);
    }
}
