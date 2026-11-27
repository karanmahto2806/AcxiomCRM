using AcxiomCRM.ViewModels;

namespace AcxiomCRM.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync(string range, DateTime? fromDate, DateTime? toDate);
}
