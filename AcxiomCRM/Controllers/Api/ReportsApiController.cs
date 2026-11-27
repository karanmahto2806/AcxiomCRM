using AcxiomCRM.Data;
using AcxiomCRM.DTOs;
using AcxiomCRM.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = Policies.ManagerOrAdmin)]
public class ReportsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("pipeline")]
    [ProducesResponseType(typeof(List<PipelineStageReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPipelineReport()
    {
        var opportunities = await _db.Opportunities
            .AsNoTracking()
            .Select(o => new { o.Stage, o.Amount, o.Probability })
            .ToListAsync();

        var report = CrmConstants.OpportunityStages.All
            .Select(stage =>
            {
                var matching = opportunities.Where(o => o.Stage == stage).ToList();
                return new PipelineStageReportDto
                {
                    Stage = stage,
                    OpportunityCount = matching.Count,
                    TotalAmount = matching.Sum(x => x.Amount),
                    WeightedAmount = matching.Sum(x => Math.Round(x.Amount * x.Probability / 100m, 2))
                };
            })
            .ToList();

        return Ok(report);
    }
}
