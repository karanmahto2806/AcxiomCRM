using System.Security.Claims;
using System.Text.Json;
using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditService(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(
        string module,
        string action,
        string entityName,
        string? recordId = null,
        object? oldValue = null,
        object? newValue = null,
        string result = "Success",
        string? details = null,
        string? explicitUserId = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var userId = explicitUserId ?? httpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        var ipAddress = httpContext?.Connection?.RemoteIpAddress?.ToString();

        var entry = new AuditLog
        {
            UserId = userId,
            Module = module,
            Action = action,
            EntityName = entityName,
            RecordId = recordId,
            OldValue = SerializeSafe(oldValue),
            NewValue = SerializeSafe(newValue),
            Result = result,
            Details = details,
            IpAddress = ipAddress,
            CreatedDate = DateTime.UtcNow
        };

        _db.AuditLogs.Add(entry);
        await _db.SaveChangesAsync();
    }

    public async Task<AuditLogSearchViewModel> SearchAsync(
        string? userId,
        string? module,
        string? action,
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize = 20)
    {
        if (page < 1) page = 1;

        var query = _db.AuditLogs
            .Include(a => a.User)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(userId))
            query = query.Where(a => a.UserId == userId);

        if (!string.IsNullOrWhiteSpace(module))
            query = query.Where(a => a.Module == module);

        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action == action);

        if (fromDate.HasValue)
        {
            var startUtc = fromDate.Value.Date.ToUniversalTime();
            query = query.Where(a => a.CreatedDate >= startUtc);
        }

        if (toDate.HasValue)
        {
            var endUtc = toDate.Value.Date.AddDays(1).ToUniversalTime();
            query = query.Where(a => a.CreatedDate < endUtc);
        }

        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(a => a.CreatedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rows.Select(a => new AuditLogListItemViewModel
        {
            AuditLogId = a.AuditLogId,
            UserDisplay = a.User != null ? $"{a.User.FullName} ({a.User.Email})" : "Anonymous / System",
            Module = a.Module,
            Action = a.Action,
            EntityName = a.EntityName,
            RecordId = a.RecordId,
            OldValue = a.OldValue,
            NewValue = a.NewValue,
            Result = a.Result,
            Details = a.Details,
            IpAddress = a.IpAddress,
            CreatedDate = a.CreatedDate
        }).ToList();

        var userOptions = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem { Value = u.Id, Text = $"{u.FullName} ({u.Email})" })
            .ToListAsync();

        var moduleOptions = await _db.AuditLogs
            .AsNoTracking()
            .Select(a => a.Module)
            .Distinct()
            .OrderBy(m => m)
            .ToListAsync();

        var actionOptions = await _db.AuditLogs
            .AsNoTracking()
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(act => act)
            .ToListAsync();

        return new AuditLogSearchViewModel
        {
            UserId = userId,
            Module = module,
            Action = action,
            FromDate = fromDate,
            ToDate = toDate,
            UserOptions = userOptions,
            ModuleOptions = moduleOptions,
            ActionOptions = actionOptions,
            Results = new PagedResultViewModel<AuditLogListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    private static string? SerializeSafe(object? value)
    {
        if (value == null) return null;
        if (value is string str) return str;
        return JsonSerializer.Serialize(value);
    }
}
