using AcxiomCRM.Data;
using AcxiomCRM.DTOs;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Controllers.Api;

[ApiController]
[Route("api/leads")]
[Authorize(Policy = Policies.CrmAccess)]
public class LeadsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILeadService _leadService;
    private readonly ICurrentUserService _currentUser;

    public LeadsApiController(ApplicationDbContext db, ILeadService leadService, ICurrentUserService currentUser)
    {
        _db = db;
        _leadService = leadService;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<LeadDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
    {
        var query = _db.Leads.AsNoTracking();
        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(l => l.AssignedTo == userId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(l => l.Status == status);
        }

        var items = await query
            .OrderByDescending(l => l.CreatedDate)
            .Select(l => new LeadDto
            {
                LeadId = l.LeadId,
                LeadCode = l.LeadCode,
                LeadName = l.LeadName,
                Email = l.Email,
                Phone = l.Phone,
                CompanyName = l.CompanyName,
                Source = l.Source,
                Status = l.Status,
                Priority = l.Priority,
                ExpectedValue = l.ExpectedValue,
                AssignedTo = l.AssignedTo,
                CreatedDate = l.CreatedDate
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] LeadCreateDto dto)
    {
        var form = new LeadFormViewModel
        {
            LeadName = dto.LeadName,
            Email = dto.Email,
            Phone = dto.Phone,
            CompanyName = dto.CompanyName,
            Source = dto.Source,
            Status = dto.Status,
            Priority = dto.Priority,
            ExpectedValue = dto.ExpectedValue,
            Notes = dto.Notes,
            AssignedTo = dto.AssignedTo
        };

        var (success, leadId, errors) = await _leadService.CreateAsync(form);
        if (!success)
        {
            return BadRequest(new ApiErrorResponse
            {
                Status = 400,
                Message = errors.FirstOrDefault() ?? "Validation failed.",
                Errors = errors
            });
        }

        return Created($"/api/leads/{leadId}", new { leadId });
    }
}
