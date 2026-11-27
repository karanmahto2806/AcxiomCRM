using System.Text;
using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ReportService(ApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<(ReportPageViewModel? Model, bool Forbidden)> GenerateAsync(
        string reportType,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        string? ownerId,
        string sortOrder,
        int page,
        int pageSize = 15)
    {
        if (page < 1) page = 1;
        reportType = string.IsNullOrWhiteSpace(reportType) ? "customer" : reportType.ToLowerInvariant();

        if (!IsAuthorizedForReport(reportType))
        {
            return (null, true);
        }

        var (columns, allRows) = await BuildRowsAsync(reportType, fromDate, toDate, status, ownerId, sortOrder);

        var pagedItems = allRows
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var ownerOptions = _currentUser.CanViewTeamRecords
            ? await _db.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .Select(u => new SelectListItem { Value = u.Id, Text = $"{u.FullName} ({u.Email})" })
                .ToListAsync()
            : new();

        return (new ReportPageViewModel
        {
            ReportType = reportType,
            FromDate = fromDate,
            ToDate = toDate,
            Status = status,
            OwnerId = ownerId,
            SortOrder = sortOrder,
            CanViewUserActivity = _currentUser.CanViewTeamRecords,
            CanViewAuditReport = _currentUser.IsAdmin,
            OwnerOptions = ownerOptions,
            Columns = columns,
            Table = new PagedResultViewModel<List<string>>
            {
                Items = pagedItems,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = allRows.Count
            }
        }, false);
    }

    public async Task<(byte[]? CsvBytes, string FileName, bool Forbidden)> ExportCsvAsync(
        string reportType,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        string? ownerId,
        string sortOrder)
    {
        reportType = string.IsNullOrWhiteSpace(reportType) ? "customer" : reportType.ToLowerInvariant();
        if (!IsAuthorizedForReport(reportType))
        {
            return (null, string.Empty, true);
        }

        var (columns, rows) = await BuildRowsAsync(reportType, fromDate, toDate, status, ownerId, sortOrder);
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", columns.Select(EscapeCsv)));
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", row.Select(EscapeCsv)));
        }

        return (Encoding.UTF8.GetBytes(sb.ToString()), $"acxiom-{reportType}-report.csv", false);
    }

    private bool IsAuthorizedForReport(string reportType)
    {
        return reportType switch
        {
            "audit" => _currentUser.IsAdmin,
            "useractivity" => _currentUser.CanViewTeamRecords,
            _ => _currentUser.IsAuthenticated
        };
    }

    private async Task<(List<string> Columns, List<List<string>> Rows)> BuildRowsAsync(
        string reportType,
        DateTime? fromDate,
        DateTime? toDate,
        string? status,
        string? ownerId,
        string sortOrder)
    {
        var userId = _currentUser.UserId;
        var canViewTeam = _currentUser.CanViewTeamRecords;
        var asc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        switch (reportType)
        {
            case "customer":
            {
                var q = _db.Customers.Include(c => c.Owner).AsNoTracking()
                    .Where(c => canViewTeam || c.OwnerId == userId || c.CreatedBy == userId);

                if (fromDate.HasValue) q = q.Where(c => c.CreatedDate >= fromDate.Value.Date.ToUniversalTime());
                if (toDate.HasValue) q = q.Where(c => c.CreatedDate < toDate.Value.Date.AddDays(1).ToUniversalTime());
                if (!string.IsNullOrWhiteSpace(status)) q = q.Where(c => c.Status == status);
                if (canViewTeam && !string.IsNullOrWhiteSpace(ownerId)) q = q.Where(c => c.OwnerId == ownerId);

                q = asc ? q.OrderBy(c => c.CreatedDate) : q.OrderByDescending(c => c.CreatedDate);
                var data = await q.ToListAsync();

                return (
                    new List<string> { "Code", "Customer Name", "Email", "Status", "Owner", "Created Date" },
                    data.Select(c => new List<string>
                    {
                        c.CustomerCode, c.CustomerName, c.Email, c.Status,
                        c.Owner?.FullName ?? "Unassigned", c.CreatedDate.ToString("yyyy-MM-dd")
                    }).ToList()
                );
            }

            case "lead":
            {
                var q = _db.Leads.Include(l => l.AssignedUser).AsNoTracking()
                    .Where(l => canViewTeam || l.AssignedTo == userId);

                if (fromDate.HasValue) q = q.Where(l => l.CreatedDate >= fromDate.Value.Date.ToUniversalTime());
                if (toDate.HasValue) q = q.Where(l => l.CreatedDate < toDate.Value.Date.AddDays(1).ToUniversalTime());
                if (!string.IsNullOrWhiteSpace(status)) q = q.Where(l => l.Status == status);
                if (canViewTeam && !string.IsNullOrWhiteSpace(ownerId)) q = q.Where(l => l.AssignedTo == ownerId);

                q = asc ? q.OrderBy(l => l.CreatedDate) : q.OrderByDescending(l => l.CreatedDate);
                var data = await q.ToListAsync();

                return (
                    new List<string> { "Code", "Lead Name", "Source", "Status", "Owner", "Converted?" },
                    data.Select(l => new List<string>
                    {
                        l.LeadCode, l.LeadName, l.Source, l.Status,
                        l.AssignedUser?.FullName ?? "Unassigned",
                        l.ConvertedCustomerId.HasValue ? $"Yes (#{l.ConvertedCustomerId})" : "No"
                    }).ToList()
                );
            }

            case "followup":
            {
                var q = _db.FollowUps.Include(f => f.AssignedUser).AsNoTracking()
                    .Where(f => canViewTeam || f.AssignedTo == userId);

                if (fromDate.HasValue) q = q.Where(f => f.FollowUpDate >= fromDate.Value.Date);
                if (toDate.HasValue) q = q.Where(f => f.FollowUpDate <= toDate.Value.Date);
                if (!string.IsNullOrWhiteSpace(status)) q = q.Where(f => f.Status == status);
                if (canViewTeam && !string.IsNullOrWhiteSpace(ownerId)) q = q.Where(f => f.AssignedTo == ownerId);

                q = asc ? q.OrderBy(f => f.FollowUpDate) : q.OrderByDescending(f => f.FollowUpDate);
                var data = await q.ToListAsync();

                return (
                    new List<string> { "Date", "Subject", "Type", "Status", "Owner", "Overdue?" },
                    data.Select(f => new List<string>
                    {
                        f.FollowUpDate.ToString("yyyy-MM-dd"), f.Subject, f.FollowUpType, f.Status,
                        f.AssignedUser?.FullName ?? "Unassigned",
                        (f.Status == CrmConstants.FollowUpStatuses.Planned && f.FollowUpDate.Date < DateTime.Today) ? "Yes" : "No"
                    }).ToList()
                );
            }

            case "opportunity":
            {
                var q = _db.Opportunities.Include(o => o.Customer).Include(o => o.AssignedUser).AsNoTracking()
                    .Where(o => canViewTeam || o.AssignedTo == userId);

                if (fromDate.HasValue) q = q.Where(o => o.ExpectedCloseDate >= fromDate.Value.Date);
                if (toDate.HasValue) q = q.Where(o => o.ExpectedCloseDate <= toDate.Value.Date);
                if (!string.IsNullOrWhiteSpace(status)) q = q.Where(o => o.Status == status);
                if (canViewTeam && !string.IsNullOrWhiteSpace(ownerId)) q = q.Where(o => o.AssignedTo == ownerId);

                q = asc ? q.OrderBy(o => o.ExpectedCloseDate) : q.OrderByDescending(o => o.ExpectedCloseDate);
                var data = await q.ToListAsync();

                return (
                    new List<string> { "Opportunity", "Customer", "Stage", "Amount", "Probability", "Expected Close", "Status" },
                    data.Select(o => new List<string>
                    {
                        o.OpportunityName, o.Customer?.CustomerName ?? "-", o.Stage,
                        o.Amount.ToString("N2"), $"{o.Probability}%",
                        o.ExpectedCloseDate.ToString("yyyy-MM-dd"), o.Status
                    }).ToList()
                );
            }

            case "pipeline":
            {
                var q = _db.Opportunities.Include(o => o.AssignedUser).AsNoTracking()
                    .Where(o => canViewTeam || o.AssignedTo == userId);

                if (canViewTeam && !string.IsNullOrWhiteSpace(ownerId)) q = q.Where(o => o.AssignedTo == ownerId);
                var data = await q.ToListAsync();

                var grouped = data
                    .GroupBy(o => new { o.Stage, Owner = o.AssignedUser?.FullName ?? "Unassigned" })
                    .Select(g => new
                    {
                        g.Key.Stage,
                        g.Key.Owner,
                        Count = g.Count(),
                        Total = g.Sum(x => x.Amount),
                        Weighted = g.Sum(x => x.WeightedAmount)
                    });

                grouped = asc ? grouped.OrderBy(x => x.Total) : grouped.OrderByDescending(x => x.Total);

                return (
                    new List<string> { "Stage", "Owner", "Deals", "Total Amount", "Weighted Pipeline" },
                    grouped.Select(x => new List<string>
                    {
                        x.Stage, x.Owner, x.Count.ToString(), x.Total.ToString("N2"), x.Weighted.ToString("N2")
                    }).ToList()
                );
            }

            case "conversion":
            {
                var leads = await _db.Leads.Include(l => l.AssignedUser).AsNoTracking()
                    .Where(l => canViewTeam || l.AssignedTo == userId)
                    .ToListAsync();

                var opps = await _db.Opportunities.Include(o => o.AssignedUser).AsNoTracking()
                    .Where(o => canViewTeam || o.AssignedTo == userId)
                    .ToListAsync();

                var totalLeads = leads.Count;
                var convertedLeads = leads.Count(l => l.Status == CrmConstants.LeadStatuses.Converted);
                var convRate = totalLeads > 0 ? Math.Round(convertedLeads * 100.0 / totalLeads, 1) : 0;
                var totalOpps = opps.Count;
                var wonOpps = opps.Count(o => o.Status == CrmConstants.OpportunityStatuses.Won);
                var wonAmount = opps.Where(o => o.Status == CrmConstants.OpportunityStatuses.Won).Sum(o => o.Amount);

                return (
                    new List<string> { "Total Leads", "Converted Leads", "Not Converted", "Lead Conversion %", "Total Opportunities", "Won Opportunities", "Won Revenue" },
                    new List<List<string>>
                    {
                        new()
                        {
                            totalLeads.ToString(),
                            convertedLeads.ToString(),
                            (totalLeads - convertedLeads).ToString(),
                            $"{convRate}%",
                            totalOpps.ToString(),
                            wonOpps.ToString(),
                            wonAmount.ToString("N2")
                        }
                    }
                );
            }

            case "useractivity":
            {
                var users = await _db.Users.AsNoTracking().ToListAsync();
                var actCounts = await _db.Activities.AsNoTracking()
                    .GroupBy(a => a.AssignedTo)
                    .Select(g => new { UserId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.UserId ?? string.Empty, x => x.Count);

                var auditCounts = await _db.AuditLogs.AsNoTracking()
                    .GroupBy(a => a.UserId)
                    .Select(g => new { UserId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.UserId ?? string.Empty, x => x.Count);

                var rows = users.Select(u => new
                {
                    u.FullName,
                    Email = u.Email ?? string.Empty,
                    Activities = actCounts.GetValueOrDefault(u.Id, 0),
                    AuditActions = auditCounts.GetValueOrDefault(u.Id, 0)
                });

                rows = asc ? rows.OrderBy(r => r.AuditActions) : rows.OrderByDescending(r => r.AuditActions);

                return (
                    new List<string> { "User", "Email", "CRM Activities", "Audit Actions" },
                    rows.Select(r => new List<string>
                    {
                        r.FullName, r.Email, r.Activities.ToString(), r.AuditActions.ToString()
                    }).ToList()
                );
            }

            case "audit":
            {
                var q = _db.AuditLogs.Include(a => a.User).AsNoTracking();
                if (fromDate.HasValue) q = q.Where(a => a.CreatedDate >= fromDate.Value.Date.ToUniversalTime());
                if (toDate.HasValue) q = q.Where(a => a.CreatedDate < toDate.Value.Date.AddDays(1).ToUniversalTime());
                if (!string.IsNullOrWhiteSpace(ownerId)) q = q.Where(a => a.UserId == ownerId);

                q = asc ? q.OrderBy(a => a.CreatedDate) : q.OrderByDescending(a => a.CreatedDate);
                var data = await q.Take(500).ToListAsync();

                return (
                    new List<string> { "Timestamp (UTC)", "User", "Module", "Action", "Entity", "Result" },
                    data.Select(a => new List<string>
                    {
                        a.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss"),
                        a.User?.Email ?? "System",
                        a.Module, a.Action, a.EntityName, a.Result
                    }).ToList()
                );
            }

            default:
                return (new List<string>(), new List<List<string>>());
        }
    }

    private static string EscapeCsv(string? value)
    {
        value ??= string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
