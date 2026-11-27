using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class CustomerService : ICustomerService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public CustomerService(ApplicationDbContext db, ICurrentUserService currentUser, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<CustomerSearchViewModel> SearchAsync(
        string? name, string? email, string? phone, string? company, int page, int pageSize = 10)
    {
        if (page < 1) page = 1;

        var query = _db.Customers
            .Include(c => c.Owner)
            .AsNoTracking();

        // Scope filter: SalesExecutive only sees own/assigned customers
        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(c => c.OwnerId == userId || c.CreatedBy == userId);
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            var term = name.Trim();
            query = query.Where(c => c.CustomerName.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(email))
        {
            var term = email.Trim();
            query = query.Where(c => c.Email.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(phone))
        {
            var term = phone.Trim();
            query = query.Where(c => c.Phone.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(company))
        {
            var term = company.Trim();
            query = query.Where(c => c.CompanyName != null && c.CompanyName.Contains(term));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.CreatedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CustomerListItemViewModel
            {
                CustomerId = c.CustomerId,
                CustomerCode = c.CustomerCode,
                CustomerName = c.CustomerName,
                Email = c.Email,
                Phone = c.Phone,
                CompanyName = c.CompanyName,
                Status = c.Status,
                OwnerName = c.Owner != null ? c.Owner.FullName : "Unassigned",
                CreatedDate = c.CreatedDate
            })
            .ToListAsync();

        return new CustomerSearchViewModel
        {
            Name = name,
            Email = email,
            Phone = phone,
            Company = company,
            Results = new PagedResultViewModel<CustomerListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<(CustomerDetailsViewModel? Details, bool Forbidden)> GetDetailsAsync(int id)
    {
        var customer = await _db.Customers
            .Include(c => c.Owner)
            .Include(c => c.Opportunities)
            .Include(c => c.FollowUps)
            .Include(c => c.Activities)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == id);

        if (customer == null) return (null, false);

        if (!_currentUser.CanAccessRecord(customer.OwnerId, customer.CreatedBy))
        {
            return (null, true);
        }

        var vm = new CustomerDetailsViewModel
        {
            CustomerId = customer.CustomerId,
            CustomerCode = customer.CustomerCode,
            CustomerName = customer.CustomerName,
            Email = customer.Email,
            Phone = customer.Phone,
            CompanyName = customer.CompanyName,
            Address = customer.Address,
            City = customer.City,
            State = customer.State,
            Status = customer.Status,
            Notes = customer.Notes,
            OwnerName = customer.Owner?.FullName ?? "Unassigned",
            CreatedDate = customer.CreatedDate,
            ModifiedDate = customer.ModifiedDate,
            Opportunities = customer.Opportunities.OrderByDescending(o => o.CreatedDate).ToList(),
            FollowUps = customer.FollowUps.OrderByDescending(f => f.FollowUpDate).ToList(),
            Activities = customer.Activities.OrderByDescending(a => a.ActivityDate).ToList()
        };

        return (vm, false);
    }

    public async Task<(CustomerFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id);
        if (customer == null) return (null, false);

        if (!_currentUser.CanAccessRecord(customer.OwnerId, customer.CreatedBy))
        {
            return (null, true);
        }

        var vm = new CustomerFormViewModel
        {
            CustomerId = customer.CustomerId,
            CustomerCode = customer.CustomerCode,
            CustomerName = customer.CustomerName,
            Email = customer.Email,
            Phone = customer.Phone,
            CompanyName = customer.CompanyName,
            Address = customer.Address,
            City = customer.City,
            State = customer.State,
            Status = customer.Status,
            Notes = customer.Notes,
            OwnerId = customer.OwnerId,
            OwnerOptions = await GetOwnerOptionsAsync()
        };

        return (vm, false);
    }

    public async Task<List<SelectListItem>> GetOwnerOptionsAsync()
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

    public async Task<(bool Success, int CustomerId, List<string> Errors)> CreateAsync(CustomerFormViewModel model)
    {
        var errors = await ValidateDuplicatesAsync(model, excludeCustomerId: null);
        if (errors.Count > 0)
        {
            return (false, 0, errors);
        }

        var ownerId = _currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.OwnerId)
            ? model.OwnerId
            : _currentUser.UserId;

        var customer = new Customer
        {
            CustomerCode = await GenerateCustomerCodeAsync(),
            CustomerName = model.CustomerName.Trim(),
            Email = model.Email.Trim().ToLowerInvariant(),
            Phone = model.Phone.Trim(),
            CompanyName = model.CompanyName?.Trim(),
            Address = model.Address?.Trim(),
            City = model.City?.Trim(),
            State = model.State?.Trim(),
            Status = CrmConstants.CustomerStatuses.All.Contains(model.Status)
                ? model.Status
                : CrmConstants.CustomerStatuses.Active,
            Notes = model.Notes?.Trim(),
            OwnerId = ownerId,
            CreatedBy = _currentUser.UserId,
            CreatedDate = DateTime.UtcNow
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Customers", "Create", "Customer", customer.CustomerId.ToString(), null,
            new { customer.CustomerCode, customer.CustomerName, customer.Email, customer.Status });
        return (true, customer.CustomerId, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(CustomerFormViewModel model)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.CustomerId == model.CustomerId);
        if (customer == null)
        {
            return (false, true, false, new List<string> { "Customer not found." });
        }

        if (!_currentUser.CanAccessRecord(customer.OwnerId, customer.CreatedBy))
        {
            return (false, false, true, new List<string> { "Access denied." });
        }

        var errors = await ValidateDuplicatesAsync(model, excludeCustomerId: model.CustomerId);
        if (errors.Count > 0)
        {
            return (false, false, false, errors);
        }

        var oldSnapshot = new { customer.CustomerName, customer.Email, customer.Phone, customer.Status, customer.OwnerId };

        customer.CustomerName = model.CustomerName.Trim();
        customer.Email = model.Email.Trim().ToLowerInvariant();
        customer.Phone = model.Phone.Trim();
        customer.CompanyName = model.CompanyName?.Trim();
        customer.Address = model.Address?.Trim();
        customer.City = model.City?.Trim();
        customer.State = model.State?.Trim();
        customer.Status = CrmConstants.CustomerStatuses.All.Contains(model.Status)
            ? model.Status
            : customer.Status;
        customer.Notes = model.Notes?.Trim();
        customer.ModifiedDate = DateTime.UtcNow;

        if (_currentUser.CanViewTeamRecords && !string.IsNullOrWhiteSpace(model.OwnerId))
        {
            customer.OwnerId = model.OwnerId;
        }

        await _db.SaveChangesAsync();
        var newSnapshot = new { customer.CustomerName, customer.Email, customer.Phone, customer.Status, customer.OwnerId };
        await _audit.LogAsync("Customers", "Update", "Customer", customer.CustomerId.ToString(), oldSnapshot, newSnapshot);
        return (true, false, false, errors);
    }

    public async Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.CustomerId == id);
        if (customer == null)
        {
            return (false, true, false, "Customer not found.");
        }

        if (!_currentUser.CanAccessRecord(customer.OwnerId, customer.CreatedBy))
        {
            return (false, false, true, "Access denied.");
        }

        var hasOpportunities = await _db.Opportunities.AnyAsync(o => o.CustomerId == id);
        if (hasOpportunities)
        {
            var oldStatus = customer.Status;
            customer.Status = CrmConstants.CustomerStatuses.Inactive;
            customer.ModifiedDate = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await _audit.LogAsync("Customers", "Delete", "Customer", id.ToString(),
                new { Status = oldStatus }, new { Status = customer.Status },
                "Success", "Deactivated customer with linked opportunities.");
            return (true, false, false, "Customer has linked opportunities and was deactivated instead of permanently deleted.");
        }

        var deletedSnapshot = new { customer.CustomerCode, customer.CustomerName, customer.Email };
        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Customers", "Delete", "Customer", id.ToString(), deletedSnapshot, null);
        return (true, false, false, "Customer deleted successfully.");
    }

    private async Task<List<string>> ValidateDuplicatesAsync(CustomerFormViewModel model, int? excludeCustomerId)
    {
        var errors = new List<string>();
        var email = model.Email.Trim().ToLowerInvariant();
        var phone = model.Phone.Trim();
        var name = model.CustomerName.Trim();
        var company = model.CompanyName?.Trim();

        var emailExists = await _db.Customers.AnyAsync(c =>
            c.Email == email && (!excludeCustomerId.HasValue || c.CustomerId != excludeCustomerId.Value));
        if (emailExists)
        {
            errors.Add("A customer with this Email already exists.");
        }

        var phoneExists = await _db.Customers.AnyAsync(c =>
            c.Phone == phone && (!excludeCustomerId.HasValue || c.CustomerId != excludeCustomerId.Value));
        if (phoneExists)
        {
            errors.Add("A customer with this Phone number already exists.");
        }

        if (!string.IsNullOrWhiteSpace(company))
        {
            var duplicateBusiness = await _db.Customers.AnyAsync(c =>
                c.CustomerName == name &&
                c.CompanyName == company &&
                (!excludeCustomerId.HasValue || c.CustomerId != excludeCustomerId.Value));

            if (duplicateBusiness)
            {
                errors.Add("Duplicate customer: a record with the same Customer Name and Company already exists.");
            }
        }

        return errors;
    }

    private async Task<string> GenerateCustomerCodeAsync()
    {
        var nextNumber = (await _db.Customers.MaxAsync(c => (int?)c.CustomerId) ?? 0) + 1;
        return $"CUST-{nextNumber:D4}";
    }
}
