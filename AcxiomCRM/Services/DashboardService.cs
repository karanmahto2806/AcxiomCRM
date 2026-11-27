using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DashboardService(ApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<DashboardViewModel> GetDashboardAsync(string range, DateTime? fromDate, DateTime? toDate)
    {
        var (startUtc, endUtc) = ResolveDateWindow(range, fromDate, toDate);
        var userId = _currentUser.UserId;
        var canViewTeam = _currentUser.CanViewTeamRecords;

        var customersQuery = _db.Customers.AsNoTracking()
            .Where(c => canViewTeam || c.OwnerId == userId || c.CreatedBy == userId);

        var leadsQuery = _db.Leads.AsNoTracking()
            .Where(l => canViewTeam || l.AssignedTo == userId);

        var oppsQuery = _db.Opportunities.AsNoTracking()
            .Where(o => canViewTeam || o.AssignedTo == userId);

        if (startUtc.HasValue)
        {
            customersQuery = customersQuery.Where(c => c.CreatedDate >= startUtc.Value);
            leadsQuery = leadsQuery.Where(l => l.CreatedDate >= startUtc.Value);
            oppsQuery = oppsQuery.Where(o => o.CreatedDate >= startUtc.Value);
        }
        if (endUtc.HasValue)
        {
            customersQuery = customersQuery.Where(c => c.CreatedDate < endUtc.Value);
            leadsQuery = leadsQuery.Where(l => l.CreatedDate < endUtc.Value);
            oppsQuery = oppsQuery.Where(o => o.CreatedDate < endUtc.Value);
        }

        var leads = await leadsQuery.Select(l => new { l.Status }).ToListAsync();
        var opps = await oppsQuery.Select(o => new { o.Status, o.Stage, o.Amount, o.CreatedDate }).ToListAsync();

        var leadStatusesForChart = new[]
        {
            CrmConstants.LeadStatuses.New,
            CrmConstants.LeadStatuses.Contacted,
            CrmConstants.LeadStatuses.Qualified,
            CrmConstants.LeadStatuses.Lost,
            CrmConstants.LeadStatuses.Converted
        };

        // Monthly sales (Won opportunities grouped across last 6 months)
        var sixMonthsAgo = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var wonOpps = await _db.Opportunities.AsNoTracking()
            .Where(o => (canViewTeam || o.AssignedTo == userId)
                        && o.Status == CrmConstants.OpportunityStatuses.Won
                        && o.CreatedDate >= sixMonthsAgo.ToUniversalTime())
            .Select(o => new { o.Amount, o.CreatedDate })
            .ToListAsync();

        var monthLabels = new List<string>();
        var monthTotals = new List<decimal>();
        for (int i = 0; i < 6; i++)
        {
            var m = sixMonthsAgo.AddMonths(i);
            monthLabels.Add(m.ToString("MMM yyyy"));
            monthTotals.Add(wonOpps
                .Where(o => o.CreatedDate.Year == m.Year && o.CreatedDate.Month == m.Month)
                .Sum(o => o.Amount));
        }

        var roleLabel = _currentUser.IsAdmin
            ? "Admin — Full Access"
            : _currentUser.IsManager
                ? "Manager — Team Scope"
                : "Sales Executive — Assigned Scope";

        return new DashboardViewModel
        {
            UserDisplayName = _currentUser.UserName ?? "User",
            RoleScopeLabel = roleLabel,
            DateRange = range,
            FromDate = fromDate,
            ToDate = toDate,
            TotalCustomers = await customersQuery.CountAsync(),
            TotalLeads = leads.Count,
            OpenLeads = leads.Count(l => !CrmConstants.LeadStatuses.Closed.Contains(l.Status)),
            TotalOpportunities = opps.Count,
            OpenOpportunities = opps.Count(o => o.Status == CrmConstants.OpportunityStatuses.Open),
            WonOpportunities = opps.Count(o => o.Status == CrmConstants.OpportunityStatuses.Won),
            LostOpportunities = opps.Count(o => o.Status == CrmConstants.OpportunityStatuses.Lost),
            TotalPipelineValue = opps
                .Where(o => o.Status == CrmConstants.OpportunityStatuses.Open)
                .Sum(o => o.Amount),
            LeadStatusLabels = leadStatusesForChart.ToList(),
            LeadStatusCounts = leadStatusesForChart.Select(s => leads.Count(l => l.Status == s)).ToList(),
            PipelineStageLabels = CrmConstants.OpportunityStages.All.ToList(),
            PipelineStageAmounts = CrmConstants.OpportunityStages.All
                .Select(st => opps.Where(o => o.Stage == st).Sum(o => o.Amount))
                .ToList(),
            MonthlySalesLabels = monthLabels,
            MonthlySalesTotals = monthTotals
        };
    }

    private static (DateTime? StartUtc, DateTime? EndUtc) ResolveDateWindow(string range, DateTime? fromDate, DateTime? toDate)
    {
        var today = DateTime.Today;
        return range switch
        {
            "today" => (today.ToUniversalTime(), today.AddDays(1).ToUniversalTime()),
            "week" => (today.AddDays(-6).ToUniversalTime(), today.AddDays(1).ToUniversalTime()),
            "month" => (new DateTime(today.Year, today.Month, 1).ToUniversalTime(), today.AddDays(1).ToUniversalTime()),
            "custom" => (
                fromDate?.Date.ToUniversalTime(),
                toDate?.Date.AddDays(1).ToUniversalTime()
            ),
            _ => (null, null)
        };
    }
}
