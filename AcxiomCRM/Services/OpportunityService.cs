using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class OpportunityService : IOpportunityService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public OpportunityService(ApplicationDbContext db, ICurrentUserService currentUser, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<OpportunitySearchViewModel> SearchAsync(
        string? name, int? customerId, string? stage, string? status, int page, int pageSize = 10)
    {
        if (page < 1) page = 1;

        var baseQuery = _db.Opportunities
            .Include(o => o.Customer)
            .Include(o => o.AssignedUser)
            .AsNoTracking();

        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            baseQuery = baseQuery.Where(o => o.AssignedTo == userId);
        }

        // Compute pipeline stage summary within authorized scope
        var allScoped = await baseQuery
            .Select(o => new { o.Stage, o.Amount, o.Probability })
            .ToListAsync();

        var summary = CrmConstants.OpportunityStages.All
            .Select(st =>
            {
                var matching = allScoped.Where(x => x.Stage == st).ToList();
                return new PipelineStageSummaryViewModel
                {
                    Stage = st,
                    Count = matching.Count,
                    TotalAmount = matching.Sum(x => x.Amount),
                    WeightedAmount = matching.Sum(x => Math.Round(x.Amount * x.Probability / 100m, 2))
                };
            })
            .ToList();

        var query = baseQuery;

        if (!string.IsNullOrWhiteSpace(name))
        {
            var term = name.Trim();
            query = query.Where(o => o.OpportunityName.Contains(term));
        }
        if (customerId.HasValue)
        {
            query = query.Where(o => o.CustomerId == customerId.Value);
        }
        if (!string.IsNullOrWhiteSpace(stage))
        {
            query = query.Where(o => o.Stage == stage);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(o => o.CreatedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rows.Select(o => new OpportunityListItemViewModel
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
            OwnerName = o.AssignedUser?.FullName ?? "Unassigned"
        }).ToList();

        return new OpportunitySearchViewModel
        {
            Name = name,
            CustomerId = customerId,
            Stage = stage,
            Status = status,
            CustomerOptions = await GetCustomerOptionsAsync(),
            PipelineSummary = summary,
            Results = new PagedResultViewModel<OpportunityListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<OpportunityFormViewModel> PrepareCreateFormAsync()
    {
        var vm = new OpportunityFormViewModel
        {
            ExpectedCloseDate = DateTime.Today.AddDays(30),
            AssignedTo = _currentUser.UserId
        };
        await PopulateOptionsAsync(vm);
        return vm;
    }

    public async Task<(OpportunityDetailsViewModel? Details, bool Forbidden)> GetDetailsAsync(int id)
    {
        var opp = await _db.Opportunities
            .Include(o => o.Customer)
            .Include(o => o.Lead)
            .Include(o => o.AssignedUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OpportunityId == id);

        if (opp == null) return (null, false);
        if (!_currentUser.CanAccessRecord(opp.AssignedTo)) return (null, true);

        return (new OpportunityDetailsViewModel
        {
            OpportunityId = opp.OpportunityId,
            OpportunityName = opp.OpportunityName,
            CustomerId = opp.CustomerId,
            CustomerName = opp.Customer?.CustomerName ?? "-",
            LeadName = opp.Lead?.LeadName,
            Amount = opp.Amount,
            Stage = opp.Stage,
            Probability = opp.Probability,
            WeightedAmount = opp.WeightedAmount,
            ExpectedCloseDate = opp.ExpectedCloseDate,
            Status = opp.Status,
            Source = opp.Source,
            Notes = opp.Notes,
            OwnerName = opp.AssignedUser?.FullName ?? "Unassigned",
            CreatedDate = opp.CreatedDate
        }, false);
    }

    public async Task<(OpportunityFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id)
    {
        var opp = await _db.Opportunities.AsNoTracking().FirstOrDefaultAsync(o => o.OpportunityId == id);
        if (opp == null) return (null, false);
        if (!_currentUser.CanAccessRecord(opp.AssignedTo)) return (null, true);

        var vm = new OpportunityFormViewModel
        {
            OpportunityId = opp.OpportunityId,
            OpportunityName = opp.OpportunityName,
            CustomerId = opp.CustomerId,
            LeadId = opp.LeadId,
            Amount = opp.Amount,
            Stage = opp.Stage,
            Probability = opp.Probability,
            ExpectedCloseDate = opp.ExpectedCloseDate,
            Status = opp.Status,
            Source = opp.Source,
            Notes = opp.Notes,
            AssignedTo = opp.AssignedTo
        };
        await PopulateOptionsAsync(vm);
        return (vm, false);
    }

    public async Task PopulateOptionsAsync(OpportunityFormViewModel model)
    {
        var userId = _currentUser.UserId;
        var canViewTeam = _currentUser.CanViewTeamRecords;

        model.CustomerOptions = await GetCustomerOptionsAsync();

        model.LeadOptions = await _db.Leads
            .AsNoTracking()
            .Where(l => canViewTeam || l.AssignedTo == userId)
            .OrderBy(l => l.LeadName)
            .Select(l => new SelectListItem { Value = l.LeadId.ToString(), Text = $"{l.LeadName} ({l.LeadCode})" })
            .ToListAsync();

        model.UserOptions = canViewTeam
            ? await _db.Users
                .AsNoTracking()
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .Select(u => new SelectListItem { Value = u.Id, Text = $"{u.FullName} ({u.Email})" })
                .ToListAsync()
            : new();
    }

    public async Task<(bool Success, int OpportunityId, List<string> Errors)> CreateAsync(OpportunityFormViewModel model)
    {
        SyncStatusAndProbabilityWithStage(model);
        var errors = await ValidateOpportunityAsync(model);
        if (errors.Count > 0) return (false, 0, errors);

        var assignedTo = _currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo)
            ? model.AssignedTo
            : _currentUser.UserId;

        var entity = new Opportunity
        {
            OpportunityName = model.OpportunityName.Trim(),
            CustomerId = model.CustomerId,
            LeadId = model.LeadId,
            Amount = model.Amount,
            Stage = model.Stage,
            Probability = model.Probability,
            ExpectedCloseDate = model.ExpectedCloseDate.Date,
            Status = model.Status,
            Source = model.Source?.Trim(),
            Notes = model.Notes?.Trim(),
            AssignedTo = assignedTo,
            CreatedDate = DateTime.UtcNow
        };

        _db.Opportunities.Add(entity);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Opportunities", "Create", "Opportunity", entity.OpportunityId.ToString(), null,
            new { entity.OpportunityName, entity.Amount, entity.Stage, entity.Status });
        return (true, entity.OpportunityId, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(OpportunityFormViewModel model)
    {
        var entity = await _db.Opportunities.FirstOrDefaultAsync(o => o.OpportunityId == model.OpportunityId);
        if (entity == null) return (false, true, false, new List<string> { "Opportunity not found." });
        if (!_currentUser.CanAccessRecord(entity.AssignedTo)) return (false, false, true, new List<string> { "Access denied." });

        SyncStatusAndProbabilityWithStage(model);
        var errors = await ValidateOpportunityAsync(model);
        if (errors.Count > 0) return (false, false, false, errors);

        var oldSnapshot = new { entity.OpportunityName, entity.Amount, entity.Stage, entity.Probability, entity.Status };

        entity.OpportunityName = model.OpportunityName.Trim();
        entity.CustomerId = model.CustomerId;
        entity.LeadId = model.LeadId;
        entity.Amount = model.Amount;
        entity.Stage = model.Stage;
        entity.Probability = model.Probability;
        entity.ExpectedCloseDate = model.ExpectedCloseDate.Date;
        entity.Status = model.Status;
        entity.Source = model.Source?.Trim();
        entity.Notes = model.Notes?.Trim();

        if (_currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo))
        {
            entity.AssignedTo = model.AssignedTo;
        }

        await _db.SaveChangesAsync();
        await _audit.LogAsync("Opportunities", "Update", "Opportunity", entity.OpportunityId.ToString(), oldSnapshot,
            new { entity.OpportunityName, entity.Amount, entity.Stage, entity.Probability, entity.Status });
        return (true, false, false, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id)
    {
        var entity = await _db.Opportunities.FirstOrDefaultAsync(o => o.OpportunityId == id);
        if (entity == null) return (false, true, false, "Opportunity not found.");
        if (!_currentUser.CanAccessRecord(entity.AssignedTo)) return (false, false, true, "Access denied.");

        var oldSnapshot = new { entity.OpportunityName, entity.Amount, entity.Stage, entity.Status };
        _db.Opportunities.Remove(entity);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Opportunities", "Delete", "Opportunity", id.ToString(), oldSnapshot, null);
        return (true, false, false, "Opportunity deleted successfully.");
    }

    private static void SyncStatusAndProbabilityWithStage(OpportunityFormViewModel model)
    {
        if (model.Stage == CrmConstants.OpportunityStages.Won)
        {
            model.Status = CrmConstants.OpportunityStatuses.Won;
            model.Probability = 100;
        }
        else if (model.Stage == CrmConstants.OpportunityStages.Lost)
        {
            model.Status = CrmConstants.OpportunityStatuses.Lost;
            model.Probability = 0;
        }
        else
        {
            model.Status = CrmConstants.OpportunityStatuses.Open;
        }
    }

    private async Task<List<string>> ValidateOpportunityAsync(OpportunityFormViewModel model)
    {
        var errors = new List<string>();

        if (!CrmConstants.OpportunityStages.All.Contains(model.Stage))
            errors.Add("Invalid pipeline stage selected.");

        // Mandatory business rules (Sec 4.8, 5.3, 5.4, 17.7, 17.19 #5-7)
        if (model.Amount <= 0)
            errors.Add("Opportunity Amount must be greater than 0.");

        if (model.Probability < 0 || model.Probability > 100)
            errors.Add("Probability must be between 0 and 100.");

        if (model.Status == CrmConstants.OpportunityStatuses.Open && model.ExpectedCloseDate.Date < DateTime.Today)
            errors.Add("Expected Close Date cannot be in the past.");

        var customerExists = await _db.Customers.AnyAsync(c => c.CustomerId == model.CustomerId);
        if (!customerExists)
            errors.Add("Selected Customer does not exist.");

        if (model.LeadId.HasValue && !await _db.Leads.AnyAsync(l => l.LeadId == model.LeadId.Value))
            errors.Add("Selected Lead does not exist.");

        return errors;
    }

    private async Task<List<SelectListItem>> GetCustomerOptionsAsync()
    {
        var userId = _currentUser.UserId;
        var canViewTeam = _currentUser.CanViewTeamRecords;

        return await _db.Customers
            .AsNoTracking()
            .Where(c => canViewTeam || c.OwnerId == userId || c.CreatedBy == userId)
            .OrderBy(c => c.CustomerName)
            .Select(c => new SelectListItem { Value = c.CustomerId.ToString(), Text = $"{c.CustomerName} ({c.CustomerCode})" })
            .ToListAsync();
    }
}
