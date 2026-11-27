using AcxiomCRM.Data;
using AcxiomCRM.DTOs;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Controllers.Api;

[ApiController]
[Route("api/opportunities")]
[Authorize(Policy = Policies.CrmAccess)]
public class OpportunitiesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IOpportunityService _opportunityService;
    private readonly ICurrentUserService _currentUser;

    public OpportunitiesApiController(
        ApplicationDbContext db,
        IOpportunityService opportunityService,
        ICurrentUserService currentUser)
    {
        _db = db;
        _opportunityService = opportunityService;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<OpportunityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? stage)
    {
        var query = _db.Opportunities
            .Include(o => o.Customer)
            .AsNoTracking();

        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(o => o.AssignedTo == userId);
        }

        if (!string.IsNullOrWhiteSpace(stage))
        {
            query = query.Where(o => o.Stage == stage);
        }

        var rows = await query.OrderByDescending(o => o.CreatedDate).ToListAsync();
        var items = rows.Select(o => new OpportunityDto
        {
            OpportunityId = o.OpportunityId,
            OpportunityName = o.OpportunityName,
            CustomerId = o.CustomerId,
            CustomerName = o.Customer?.CustomerName ?? "-",
            Amount = o.Amount,
            Stage = o.Stage,
            Probability = o.Probability,
            WeightedAmount = o.WeightedAmount,
            ExpectedCloseDate = o.ExpectedCloseDate,
            Status = o.Status,
            AssignedTo = o.AssignedTo,
            CreatedDate = o.CreatedDate
        }).ToList();

        return Ok(items);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] OpportunityCreateDto dto)
    {
        var form = new OpportunityFormViewModel
        {
            OpportunityName = dto.OpportunityName,
            CustomerId = dto.CustomerId,
            LeadId = dto.LeadId,
            Amount = dto.Amount,
            Stage = dto.Stage,
            Probability = dto.Probability,
            ExpectedCloseDate = dto.ExpectedCloseDate,
            Source = dto.Source,
            Notes = dto.Notes,
            AssignedTo = dto.AssignedTo
        };

        var (success, opportunityId, errors) = await _opportunityService.CreateAsync(form);
        if (!success)
        {
            return BadRequest(new ApiErrorResponse
            {
                Status = 400,
                Message = errors.FirstOrDefault() ?? "Validation failed.",
                Errors = errors
            });
        }

        return Created($"/api/opportunities/{opportunityId}", new { opportunityId });
    }
}
