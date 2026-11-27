using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class FollowUpService : IFollowUpService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public FollowUpService(ApplicationDbContext db, ICurrentUserService currentUser, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<FollowUpSearchViewModel> SearchAsync(
        DateTime? date, string? status, string? assignedTo, string? relatedSearch, string? scheduleView, int page, int pageSize = 10)
    {
        if (page < 1) page = 1;

        var query = _db.FollowUps
            .Include(f => f.Customer)
            .Include(f => f.Lead)
            .Include(f => f.Opportunity)
            .Include(f => f.AssignedUser)
            .AsNoTracking();

        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(f => f.AssignedTo == userId);
        }
        else if (!string.IsNullOrWhiteSpace(assignedTo))
        {
            query = query.Where(f => f.AssignedTo == assignedTo);
        }

        if (date.HasValue)
        {
            var targetDate = date.Value.Date;
            query = query.Where(f => f.FollowUpDate.Date == targetDate);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(f => f.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(relatedSearch))
        {
            var term = relatedSearch.Trim();
            query = query.Where(f =>
                (f.Customer != null && f.Customer.CustomerName.Contains(term)) ||
                (f.Lead != null && f.Lead.LeadName.Contains(term)) ||
                (f.Opportunity != null && f.Opportunity.OpportunityName.Contains(term)) ||
                f.Subject.Contains(term));
        }

        var today = DateTime.Today;
        if (scheduleView == "upcoming")
        {
            query = query.Where(f => f.Status == CrmConstants.FollowUpStatuses.Planned && f.FollowUpDate.Date >= today);
        }
        else if (scheduleView == "overdue")
        {
            query = query.Where(f => f.Status == CrmConstants.FollowUpStatuses.Planned && f.FollowUpDate.Date < today);
        }

        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderBy(f => f.FollowUpDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rows.Select(f => new FollowUpListItemViewModel
        {
            FollowUpId = f.FollowUpId,
            Subject = f.Subject,
            FollowUpType = f.FollowUpType,
            FollowUpDate = f.FollowUpDate,
            Status = f.Status,
            RelatedName = f.Customer != null ? $"Customer: {f.Customer.CustomerName}"
                        : f.Lead != null ? $"Lead: {f.Lead.LeadName}"
                        : f.Opportunity != null ? $"Opportunity: {f.Opportunity.OpportunityName}"
                        : "-",
            AssignedUserName = f.AssignedUser?.FullName ?? "Unassigned"
        }).ToList();

        return new FollowUpSearchViewModel
        {
            Date = date,
            Status = status,
            AssignedTo = assignedTo,
            RelatedSearch = relatedSearch,
            ScheduleView = scheduleView,
            UserOptions = _currentUser.CanViewTeamRecords ? await GetUserOptionsAsync() : new(),
            Results = new PagedResultViewModel<FollowUpListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<FollowUpFormViewModel> PrepareCreateFormAsync()
    {
        var vm = new FollowUpFormViewModel
        {
            FollowUpDate = DateTime.Today,
            AssignedTo = _currentUser.UserId
        };
        await PopulateOptionsAsync(vm);
        return vm;
    }

    public async Task<(FollowUpFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id)
    {
        var fu = await _db.FollowUps.AsNoTracking().FirstOrDefaultAsync(f => f.FollowUpId == id);
        if (fu == null) return (null, false);
        if (!_currentUser.CanAccessRecord(fu.AssignedTo)) return (null, true);

        var vm = new FollowUpFormViewModel
        {
            FollowUpId = fu.FollowUpId,
            Subject = fu.Subject,
            FollowUpDate = fu.FollowUpDate,
            FollowUpType = fu.FollowUpType,
            Status = fu.Status,
            CustomerId = fu.CustomerId,
            LeadId = fu.LeadId,
            OpportunityId = fu.OpportunityId,
            AssignedTo = fu.AssignedTo,
            Remarks = fu.Remarks
        };
        await PopulateOptionsAsync(vm);
        return (vm, false);
    }

    public async Task PopulateOptionsAsync(FollowUpFormViewModel model)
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

    public async Task<(bool Success, int FollowUpId, List<string> Errors)> CreateAsync(FollowUpFormViewModel model)
    {
        var errors = await ValidateFollowUpAsync(model, isNew: true);
        if (errors.Count > 0) return (false, 0, errors);

        var assignedTo = _currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo)
            ? model.AssignedTo
            : _currentUser.UserId;

        var entity = new FollowUp
        {
            Subject = model.Subject.Trim(),
            FollowUpDate = model.FollowUpDate.Date,
            FollowUpType = model.FollowUpType,
            Status = model.Status,
            CustomerId = model.CustomerId,
            LeadId = model.LeadId,
            OpportunityId = model.OpportunityId,
            AssignedTo = assignedTo,
            Remarks = model.Remarks?.Trim(),
            CreatedDate = DateTime.UtcNow
        };

        _db.FollowUps.Add(entity);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("FollowUps", "Create", "FollowUp", entity.FollowUpId.ToString(), null,
            new { entity.Subject, entity.FollowUpDate, entity.Status });
        return (true, entity.FollowUpId, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(FollowUpFormViewModel model)
    {
        var entity = await _db.FollowUps.FirstOrDefaultAsync(f => f.FollowUpId == model.FollowUpId);
        if (entity == null) return (false, true, false, new List<string> { "Follow-up not found." });
        if (!_currentUser.CanAccessRecord(entity.AssignedTo)) return (false, false, true, new List<string> { "Access denied." });

        var errors = await ValidateFollowUpAsync(model, isNew: false);
        if (errors.Count > 0) return (false, false, false, errors);

        var oldSnapshot = new { entity.Subject, entity.FollowUpDate, entity.Status };

        entity.Subject = model.Subject.Trim();
        entity.FollowUpDate = model.FollowUpDate.Date;
        entity.FollowUpType = model.FollowUpType;
        entity.Status = model.Status;
        entity.CustomerId = model.CustomerId;
        entity.LeadId = model.LeadId;
        entity.OpportunityId = model.OpportunityId;
        entity.Remarks = model.Remarks?.Trim();

        if (_currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo))
        {
            entity.AssignedTo = model.AssignedTo;
        }

        await _db.SaveChangesAsync();
        await _audit.LogAsync("FollowUps", "Update", "FollowUp", entity.FollowUpId.ToString(), oldSnapshot,
            new { entity.Subject, entity.FollowUpDate, entity.Status });
        return (true, false, false, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, string Message)> CompleteAsync(int id)
    {
        var entity = await _db.FollowUps.FirstOrDefaultAsync(f => f.FollowUpId == id);
        if (entity == null) return (false, true, false, "Follow-up not found.");
        if (!_currentUser.CanAccessRecord(entity.AssignedTo)) return (false, false, true, "Access denied.");

        var oldStatus = entity.Status;
        entity.Status = CrmConstants.FollowUpStatuses.Completed;
        await _db.SaveChangesAsync();
        await _audit.LogAsync("FollowUps", "Update", "FollowUp", id.ToString(),
            new { Status = oldStatus }, new { Status = entity.Status }, "Success", "Follow-up completed.");
        return (true, false, false, "Follow-up marked as Completed.");
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id)
    {
        var entity = await _db.FollowUps.FirstOrDefaultAsync(f => f.FollowUpId == id);
        if (entity == null) return (false, true, false, "Follow-up not found.");
        if (!_currentUser.CanAccessRecord(entity.AssignedTo)) return (false, false, true, "Access denied.");

        var oldSnapshot = new { entity.Subject, entity.FollowUpDate, entity.Status };
        _db.FollowUps.Remove(entity);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("FollowUps", "Delete", "FollowUp", id.ToString(), oldSnapshot, null);
        return (true, false, false, "Follow-up deleted successfully.");
    }

    private async Task<List<string>> ValidateFollowUpAsync(FollowUpFormViewModel model, bool isNew)
    {
        var errors = new List<string>();

        if (!CrmConstants.FollowUpStatuses.All.Contains(model.Status))
            errors.Add("Invalid follow-up status.");

        if (!CrmConstants.FollowUpTypes.All.Contains(model.FollowUpType))
            errors.Add("Invalid follow-up type.");

        // Mandatory business rule (Sec 4.6, 5.3, 17.7, 17.19 #8)
        if ((isNew || model.Status == CrmConstants.FollowUpStatuses.Planned) && model.FollowUpDate.Date < DateTime.Today)
        {
            errors.Add("Follow-up date cannot be earlier than today.");
        }

        if (!model.CustomerId.HasValue && !model.LeadId.HasValue && !model.OpportunityId.HasValue)
        {
            errors.Add("Please link this follow-up to a Customer, Lead, or Opportunity.");
        }

        if (model.CustomerId.HasValue && !await _db.Customers.AnyAsync(c => c.CustomerId == model.CustomerId.Value))
            errors.Add("Selected Customer does not exist.");

        if (model.LeadId.HasValue && !await _db.Leads.AnyAsync(l => l.LeadId == model.LeadId.Value))
            errors.Add("Selected Lead does not exist.");

        if (model.OpportunityId.HasValue && !await _db.Opportunities.AnyAsync(o => o.OpportunityId == model.OpportunityId.Value))
            errors.Add("Selected Opportunity does not exist.");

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
