using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class LeadService : ILeadService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    // Configured Lead Status workflow transitions (Sec 4.5)
    private static readonly Dictionary<string, string[]> AllowedTransitions = new()
    {
        [CrmConstants.LeadStatuses.New] = new[] { CrmConstants.LeadStatuses.New, CrmConstants.LeadStatuses.Contacted, CrmConstants.LeadStatuses.Qualified, CrmConstants.LeadStatuses.Unqualified, CrmConstants.LeadStatuses.Lost },
        [CrmConstants.LeadStatuses.Contacted] = new[] { CrmConstants.LeadStatuses.Contacted, CrmConstants.LeadStatuses.Qualified, CrmConstants.LeadStatuses.Unqualified, CrmConstants.LeadStatuses.Lost },
        [CrmConstants.LeadStatuses.Qualified] = new[] { CrmConstants.LeadStatuses.Qualified, CrmConstants.LeadStatuses.Unqualified, CrmConstants.LeadStatuses.Lost },
        [CrmConstants.LeadStatuses.Unqualified] = new[] { CrmConstants.LeadStatuses.Unqualified, CrmConstants.LeadStatuses.Contacted, CrmConstants.LeadStatuses.Lost },
        [CrmConstants.LeadStatuses.Lost] = new[] { CrmConstants.LeadStatuses.Lost, CrmConstants.LeadStatuses.Contacted },
        [CrmConstants.LeadStatuses.Converted] = new[] { CrmConstants.LeadStatuses.Converted }
    };

    public LeadService(ApplicationDbContext db, ICurrentUserService currentUser, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public List<string> GetAllowedNextStatuses(string? currentStatus)
    {
        if (string.IsNullOrWhiteSpace(currentStatus))
        {
            return new List<string> { CrmConstants.LeadStatuses.New, CrmConstants.LeadStatuses.Contacted, CrmConstants.LeadStatuses.Qualified };
        }

        return AllowedTransitions.TryGetValue(currentStatus, out var allowed)
            ? allowed.ToList()
            : new List<string> { currentStatus };
    }

    public async Task<LeadSearchViewModel> SearchAsync(
        string? name, string? company, string? status, string? assignedTo, int page, int pageSize = 10)
    {
        if (page < 1) page = 1;

        var query = _db.Leads
            .Include(l => l.AssignedUser)
            .AsNoTracking();

        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(l => l.AssignedTo == userId);
        }
        else if (!string.IsNullOrWhiteSpace(assignedTo))
        {
            query = query.Where(l => l.AssignedTo == assignedTo);
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            var term = name.Trim();
            query = query.Where(l => l.LeadName.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(company))
        {
            var term = company.Trim();
            query = query.Where(l => l.CompanyName != null && l.CompanyName.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(l => l.Status == status);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(l => l.CreatedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new LeadListItemViewModel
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
                AssignedUserName = l.AssignedUser != null ? l.AssignedUser.FullName : "Unassigned",
                CreatedDate = l.CreatedDate
            })
            .ToListAsync();

        return new LeadSearchViewModel
        {
            Name = name,
            Company = company,
            Status = status,
            AssignedTo = assignedTo,
            UserOptions = _currentUser.CanViewTeamRecords ? await GetAssignableUsersAsync() : new(),
            Results = new PagedResultViewModel<LeadListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<(LeadDetailsViewModel? Details, bool Forbidden)> GetDetailsAsync(int id)
    {
        var lead = await _db.Leads
            .Include(l => l.AssignedUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.LeadId == id);

        if (lead == null) return (null, false);
        if (!_currentUser.CanAccessRecord(lead.AssignedTo)) return (null, true);

        return (new LeadDetailsViewModel
        {
            LeadId = lead.LeadId,
            LeadCode = lead.LeadCode,
            LeadName = lead.LeadName,
            Email = lead.Email,
            Phone = lead.Phone,
            CompanyName = lead.CompanyName,
            Source = lead.Source,
            Status = lead.Status,
            Priority = lead.Priority,
            ExpectedValue = lead.ExpectedValue,
            Notes = lead.Notes,
            AssignedUserName = lead.AssignedUser?.FullName ?? "Unassigned",
            ConvertedCustomerId = lead.ConvertedCustomerId,
            CreatedDate = lead.CreatedDate
        }, false);
    }

    public async Task<(LeadFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id)
    {
        var lead = await _db.Leads.AsNoTracking().FirstOrDefaultAsync(l => l.LeadId == id);
        if (lead == null) return (null, false);
        if (!_currentUser.CanAccessRecord(lead.AssignedTo)) return (null, true);

        return (new LeadFormViewModel
        {
            LeadId = lead.LeadId,
            LeadCode = lead.LeadCode,
            LeadName = lead.LeadName,
            Email = lead.Email,
            Phone = lead.Phone,
            CompanyName = lead.CompanyName,
            Source = lead.Source,
            Status = lead.Status,
            Priority = lead.Priority,
            ExpectedValue = lead.ExpectedValue,
            Notes = lead.Notes,
            AssignedTo = lead.AssignedTo,
            UserOptions = await GetAssignableUsersAsync(),
            AllowedStatuses = GetAllowedNextStatuses(lead.Status)
        }, false);
    }

    public async Task<(ConvertLeadViewModel? Model, bool Forbidden, string? Error)> GetForConvertAsync(int id)
    {
        var lead = await _db.Leads.AsNoTracking().FirstOrDefaultAsync(l => l.LeadId == id);
        if (lead == null) return (null, false, "Lead not found.");
        if (!_currentUser.CanAccessRecord(lead.AssignedTo)) return (null, true, null);

        if (lead.Status != CrmConstants.LeadStatuses.Qualified || lead.ConvertedCustomerId.HasValue)
        {
            return (null, false, "Only Qualified leads that have not been converted can be converted.");
        }

        return (new ConvertLeadViewModel
        {
            LeadId = lead.LeadId,
            LeadCode = lead.LeadCode,
            CustomerName = lead.LeadName,
            Email = lead.Email ?? string.Empty,
            Phone = lead.Phone ?? string.Empty,
            CompanyName = lead.CompanyName,
            CreateOpportunity = true,
            OpportunityName = string.IsNullOrWhiteSpace(lead.CompanyName)
                ? $"{lead.LeadName} Deal"
                : $"{lead.CompanyName} - {lead.LeadName}",
            OpportunityAmount = lead.ExpectedValue > 0 ? lead.ExpectedValue : 1000m,
            ExpectedCloseDate = DateTime.Today.AddDays(30)
        }, false, null);
    }

    public async Task<List<SelectListItem>> GetAssignableUsersAsync()
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FullName} ({u.Email})"
            })
            .ToListAsync();
    }

    public async Task<(bool Success, int LeadId, List<string> Errors)> CreateAsync(LeadFormViewModel model)
    {
        var errors = new List<string>();

        if (!CrmConstants.LeadStatuses.All.Contains(model.Status) || model.Status == CrmConstants.LeadStatuses.Converted)
        {
            errors.Add("Invalid initial lead status selected.");
        }

        if (model.ExpectedValue < 0)
        {
            errors.Add("Expected Value cannot be negative.");
        }

        if (errors.Count > 0) return (false, 0, errors);

        var assignedTo = _currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo)
            ? model.AssignedTo
            : _currentUser.UserId;

        var lead = new Lead
        {
            LeadCode = await GenerateLeadCodeAsync(),
            LeadName = model.LeadName.Trim(),
            Email = model.Email?.Trim().ToLowerInvariant(),
            Phone = model.Phone?.Trim(),
            CompanyName = model.CompanyName?.Trim(),
            Source = model.Source,
            Status = model.Status,
            Priority = model.Priority,
            ExpectedValue = model.ExpectedValue,
            Notes = model.Notes?.Trim(),
            AssignedTo = assignedTo,
            CreatedDate = DateTime.UtcNow
        };

        _db.Leads.Add(lead);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Leads", "Create", "Lead", lead.LeadId.ToString(), null,
            new { lead.LeadCode, lead.LeadName, lead.Status, lead.ExpectedValue });
        return (true, lead.LeadId, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(LeadFormViewModel model)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.LeadId == model.LeadId);
        if (lead == null) return (false, true, false, new List<string> { "Lead not found." });
        if (!_currentUser.CanAccessRecord(lead.AssignedTo)) return (false, false, true, new List<string> { "Access denied." });

        var errors = new List<string>();
        var allowed = GetAllowedNextStatuses(lead.Status);
        if (!allowed.Contains(model.Status))
        {
            errors.Add($"Invalid status transition from '{lead.Status}' to '{model.Status}'.");
        }

        if (model.ExpectedValue < 0)
        {
            errors.Add("Expected Value cannot be negative.");
        }

        if (errors.Count > 0) return (false, false, false, errors);

        var oldSnapshot = new { lead.LeadName, lead.Status, lead.ExpectedValue, lead.AssignedTo };

        lead.LeadName = model.LeadName.Trim();
        lead.Email = model.Email?.Trim().ToLowerInvariant();
        lead.Phone = model.Phone?.Trim();
        lead.CompanyName = model.CompanyName?.Trim();
        lead.Source = model.Source;
        lead.Status = model.Status;
        lead.Priority = model.Priority;
        lead.ExpectedValue = model.ExpectedValue;
        lead.Notes = model.Notes?.Trim();

        if (_currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.AssignedTo))
        {
            lead.AssignedTo = model.AssignedTo;
        }

        await _db.SaveChangesAsync();
        var newSnapshot = new { lead.LeadName, lead.Status, lead.ExpectedValue, lead.AssignedTo };
        await _audit.LogAsync("Leads", "Update", "Lead", lead.LeadId.ToString(), oldSnapshot, newSnapshot);
        return (true, false, false, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, int CustomerId, List<string> Errors)> ConvertAsync(ConvertLeadViewModel model)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.LeadId == model.LeadId);
        if (lead == null) return (false, true, false, 0, new List<string> { "Lead not found." });
        if (!_currentUser.CanAccessRecord(lead.AssignedTo)) return (false, false, true, 0, new List<string> { "Access denied." });

        var errors = new List<string>();
        if (lead.Status != CrmConstants.LeadStatuses.Qualified || lead.ConvertedCustomerId.HasValue)
        {
            errors.Add("Only Qualified leads that have not been converted can be converted.");
        }

        var email = model.Email.Trim().ToLowerInvariant();
        var phone = model.Phone.Trim();
        if (await _db.Customers.AnyAsync(c => c.Email == email))
        {
            errors.Add("A customer with this Email already exists.");
        }
        if (await _db.Customers.AnyAsync(c => c.Phone == phone))
        {
            errors.Add("A customer with this Phone already exists.");
        }

        if (model.CreateOpportunity)
        {
            if (string.IsNullOrWhiteSpace(model.OpportunityName))
                errors.Add("Opportunity Name is required.");
            if (model.OpportunityAmount <= 0)
                errors.Add("Opportunity Amount must be greater than 0.");
            if (model.ExpectedCloseDate.Date < DateTime.Today)
                errors.Add("Expected Close Date cannot be in the past.");
        }

        if (errors.Count > 0) return (false, false, false, 0, errors);

        await using var tx = await _db.Database.BeginTransactionAsync();

        var nextCustNumber = (await _db.Customers.MaxAsync(c => (int?)c.CustomerId) ?? 0) + 1;
        var customer = new Customer
        {
            CustomerCode = $"CUST-{nextCustNumber:D4}",
            CustomerName = model.CustomerName.Trim(),
            Email = email,
            Phone = phone,
            CompanyName = model.CompanyName?.Trim(),
            Status = CrmConstants.CustomerStatuses.Active,
            OwnerId = lead.AssignedTo ?? _currentUser.UserId,
            CreatedBy = _currentUser.UserId,
            CreatedDate = DateTime.UtcNow
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        if (model.CreateOpportunity)
        {
            var opportunity = new Opportunity
            {
                OpportunityName = model.OpportunityName!.Trim(),
                CustomerId = customer.CustomerId,
                LeadId = lead.LeadId,
                Amount = model.OpportunityAmount,
                Stage = CrmConstants.OpportunityStages.Qualification,
                Probability = 25,
                ExpectedCloseDate = model.ExpectedCloseDate.Date,
                Status = CrmConstants.OpportunityStatuses.Open,
                Source = lead.Source,
                AssignedTo = lead.AssignedTo ?? _currentUser.UserId,
                CreatedDate = DateTime.UtcNow
            };
            _db.Opportunities.Add(opportunity);
        }

        lead.Status = CrmConstants.LeadStatuses.Converted;
        lead.ConvertedCustomerId = customer.CustomerId;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        await _audit.LogAsync("Leads", "LeadConversion", "Lead", lead.LeadId.ToString(),
            new { Status = CrmConstants.LeadStatuses.Qualified },
            new { Status = lead.Status, ConvertedCustomerId = customer.CustomerId, CreatedOpportunity = model.CreateOpportunity });

        return (true, false, false, customer.CustomerId, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.LeadId == id);
        if (lead == null) return (false, true, false, "Lead not found.");
        if (!_currentUser.CanAccessRecord(lead.AssignedTo)) return (false, false, true, "Access denied.");

        if (lead.Status == CrmConstants.LeadStatuses.Converted)
        {
            return (false, false, false, "Converted leads cannot be deleted.");
        }

        var oldSnapshot = new { lead.LeadCode, lead.LeadName, lead.Status };
        _db.Leads.Remove(lead);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Leads", "Delete", "Lead", id.ToString(), oldSnapshot, null);
        return (true, false, false, "Lead deleted successfully.");
    }

    private async Task<string> GenerateLeadCodeAsync()
    {
        var nextNumber = (await _db.Leads.MaxAsync(l => (int?)l.LeadId) ?? 0) + 1;
        return $"LEAD-{nextNumber:D4}";
    }
}
