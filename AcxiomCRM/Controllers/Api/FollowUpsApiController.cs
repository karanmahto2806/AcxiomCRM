using AcxiomCRM.Data;
using AcxiomCRM.DTOs;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Controllers.Api;

[ApiController]
[Route("api/followups")]
[Authorize(Policy = Policies.CrmAccess)]
public class FollowUpsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IFollowUpService _followUpService;
    private readonly ICurrentUserService _currentUser;

    public FollowUpsApiController(
        ApplicationDbContext db,
        IFollowUpService followUpService,
        ICurrentUserService currentUser)
    {
        _db = db;
        _followUpService = followUpService;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<FollowUpDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
    {
        var query = _db.FollowUps.AsNoTracking();
        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(f => f.AssignedTo == userId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(f => f.Status == status);
        }

        var items = await query
            .OrderBy(f => f.FollowUpDate)
            .Select(f => new FollowUpDto
            {
                FollowUpId = f.FollowUpId,
                Subject = f.Subject,
                FollowUpType = f.FollowUpType,
                FollowUpDate = f.FollowUpDate,
                Status = f.Status,
                CustomerId = f.CustomerId,
                LeadId = f.LeadId,
                OpportunityId = f.OpportunityId,
                AssignedTo = f.AssignedTo,
                Remarks = f.Remarks
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] FollowUpCreateDto dto)
    {
        var form = new FollowUpFormViewModel
        {
            Subject = dto.Subject,
            FollowUpDate = dto.FollowUpDate,
            FollowUpType = dto.FollowUpType,
            Status = dto.Status,
            CustomerId = dto.CustomerId,
            LeadId = dto.LeadId,
            OpportunityId = dto.OpportunityId,
            AssignedTo = dto.AssignedTo,
            Remarks = dto.Remarks
        };

        var (success, followUpId, errors) = await _followUpService.CreateAsync(form);
        if (!success)
        {
            return BadRequest(new ApiErrorResponse
            {
                Status = 400,
                Message = errors.FirstOrDefault() ?? "Validation failed.",
                Errors = errors
            });
        }

        return Created($"/api/followups/{followUpId}", new { followUpId });
    }
}
