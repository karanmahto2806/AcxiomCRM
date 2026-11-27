using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class ActivityService : IActivityService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public ActivityService(ApplicationDbContext db, ICurrentUserService currentUser, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<ActivitySearchViewModel> SearchAsync(
        string? activityType, DateTime? date, string? status, string? assignedTo, int page, int pageSize = 10)
    {
        if (page < 1) page = 1;

        var query = _db.Activities
            .Include(a => a.Customer)
            .Include(a => a.Lead)
            .Include(a => a.Opportunity)
            .Include(a => a.AssignedUser)
            .AsNoTracking();

        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(a => a.AssignedTo == userId);
        }
        else if (!string.IsNullOrWhiteSpace(assignedTo))
        {
            query = query.Where(a => a.AssignedTo == assignedTo);
        }

        if (!string.IsNullOrWhiteSpace(activityType))
            query = query.Where(a => a.ActivityType == activityType);

        if (date.HasValue)
        {
            var d = date.Value.Date;
            query = query.Where(a => a.ActivityDate.Date == d);
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(a => a.Status == status);

        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(a => a.ActivityDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rows.Select(a => new ActivityListItemViewModel
        {
            ActivityId = a.ActivityId,
            ActivityType = a.ActivityType,
            Subject = a.Subject,
            ActivityDate = a.ActivityDate,
            Status = a.Status,
            RelatedName = a.Customer != null ? $"Customer: {a.Customer.CustomerName}"
                        : a.Lead != null ? $"Lead: {a.Lead.LeadName}"
                        : a.Opportunity != null ? $"Opportunity: {a.Opportunity.OpportunityName}"
                        : "-",
            AssignedUserName = a.AssignedUser?.FullName ?? "Unassigned"
        }).ToList();

        return new ActivitySearchViewModel
        {
            ActivityType = activityType,
            Date = date,
            Status = status,
            AssignedTo = assignedTo,
            UserOptions = _currentUser.CanViewTeamRecords ? await GetUserOptionsAsync() : new(),
            Results = new PagedResultViewModel<ActivityListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ActivityFormViewModel> PrepareCreateFormAsync()
    {
        var vm = new ActivityFormViewModel
        {
            ActivityDate = DateTime.Now,
            AssignedTo = _currentUser.UserId
        };
        await PopulateOptionsAsync(vm);
        return vm;
    }

    public async Task<(ActivityFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id)
    {
        var act = await _db.Activities.AsNoTracking().FirstOrDefaultAsync(a => a.ActivityId == id);
        if (act == null) return (null, false);
        if (!_currentUser.CanAccessRecord(act.AssignedTo)) return (null, true);

        var vm = new ActivityFormViewModel
        {
            ActivityId = act.ActivityId,
            ActivityType = act.ActivityType,
            Subject = act.Subject,
            Description = act.Description,
            ActivityDate = act.ActivityDate,
            Status = act.Status,
            CustomerId = act.CustomerId,
            LeadId = act.LeadId,
            OpportunityId = act.OpportunityId,
            AssignedTo = act.AssignedTo
        };
        await PopulateOptionsAsync(vm);
        return (vm, false);
    }

    public async Task PopulateOptionsAsync(ActivityFormViewModel model)
    {
        var userId = _currentUser.UserId;
        var canViewTeam = _currentUser.CanViewTeamRecords;

        model.CustomerOptions = await _db.Customers
            .AsNoTracking()
            .Where(c => canViewTeam || c.OwnerId == userId || c.CreatedBy == userId)
            .OrderBy(c => c.CustomerName)
            .Select(c => new SelectListItem { Value = c.CustomerId.ToString(), Text = $"{c.CustomerName} ({c.CustomerCode})" })
            .ToListAsync();

        model.LeadOptions = await _db.Leads
            .AsNoTracking()
            .Where(l => canViewTeam || l.AssignedTo == userId)
            .OrderBy(l => l.LeadName)
            .Select(l => new SelectListItem { Value = l.LeadId.ToString(), Text = $"{l.LeadName} ({l.LeadCode})" })
            .ToListAsync();

        model.OpportunityOptions = await _db.Opportunities
            .AsNoTracking()
            .Where(o => canViewTeam || o.AssignedTo == userId)
            .OrderBy(o => o.OpportunityName)
            .Select(o => new SelectListItem { Value = o.OpportunityId.ToString(), Text = o.OpportunityName })
            .ToListAsync();

        model.UserOptions = canViewTeam ? await GetUserOptionsAsync() : new();
    }

    public async Task<(bool Success, int ActivityId, List<string> Errors)> CreateAsync(ActivityFormViewModel model)
    {
        var errors = ValidateActivity(model);
        if (errors.Count > 0) return (false, 0, errors);

        var assignedTo = _currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo)
            ? model.AssignedTo
            : _currentUser.UserId;

        var entity = new ActivityRecord
        {
            ActivityType = model.ActivityType,
            Subject = model.Subject.Trim(),
            Description = model.Description?.Trim(),
            ActivityDate = model.ActivityDate,
            Status = model.Status,
            CustomerId = model.CustomerId,
            LeadId = model.LeadId,
            OpportunityId = model.OpportunityId,
            AssignedTo = assignedTo,
            CreatedDate = DateTime.UtcNow
        };

        _db.Activities.Add(entity);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Activities", "Create", "Activity", entity.ActivityId.ToString(), null,
            new { entity.ActivityType, entity.Subject, entity.Status });
        return (true, entity.ActivityId, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(ActivityFormViewModel model)
    {
        var entity = await _db.Activities.FirstOrDefaultAsync(a => a.ActivityId == model.ActivityId);
        if (entity == null) return (false, true, false, new List<string> { "Activity not found." });
        if (!_currentUser.CanAccessRecord(entity.AssignedTo)) return (false, false, true, new List<string> { "Access denied." });

        var errors = ValidateActivity(model);
        if (errors.Count > 0) return (false, false, false, errors);

        var oldSnapshot = new { entity.ActivityType, entity.Subject, entity.Status };

        entity.ActivityType = model.ActivityType;
        entity.Subject = model.Subject.Trim();
        entity.Description = model.Description?.Trim();
        entity.ActivityDate = model.ActivityDate;
        entity.Status = model.Status;
        entity.CustomerId = model.CustomerId;
        entity.LeadId = model.LeadId;
        entity.OpportunityId = model.OpportunityId;

        if (_currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo))
        {
            entity.AssignedTo = model.AssignedTo;
        }

        await _db.SaveChangesAsync();
        await _audit.LogAsync("Activities", "Update", "Activity", entity.ActivityId.ToString(), oldSnapshot,
            new { entity.ActivityType, entity.Subject, entity.Status });
        return (true, false, false, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id)
    {
        var entity = await _db.Activities.FirstOrDefaultAsync(a => a.ActivityId == id);
        if (entity == null) return (false, true, false, "Activity not found.");
        if (!_currentUser.CanAccessRecord(entity.AssignedTo)) return (false, false, true, "Access denied.");

        var oldSnapshot = new { entity.ActivityType, entity.Subject, entity.Status };
        _db.Activities.Remove(entity);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Activities", "Delete", "Activity", id.ToString(), oldSnapshot, null);
        return (true, false, false, "Activity deleted successfully.");
    }

    private static List<string> ValidateActivity(ActivityFormViewModel model)
    {
        var errors = new List<string>();
        if (!CrmConstants.ActivityTypes.All.Contains(model.ActivityType))
            errors.Add("Invalid activity type.");
        if (!CrmConstants.ActivityStatuses.All.Contains(model.Status))
            errors.Add("Invalid activity status.");
        return errors;
    }

    private async Task<List<SelectListItem>> GetUserOptionsAsync()
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem { Value = u.Id, Text = $"{u.FullName} ({u.Email})" })
            .ToListAsync();
    }
}
