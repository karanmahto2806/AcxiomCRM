using AcxiomCRM.ViewModels;

namespace AcxiomCRM.Services;

public interface IAuditService
{
    Task LogAsync(
        string module,
        string action,
        string entityName,
        string? recordId = null,
        object? oldValue = null,
        object? newValue = null,
        string result = "Success",
        string? details = null,
        string? explicitUserId = null);

    Task<AuditLogSearchViewModel> SearchAsync(
        string? userId,
        string? module,
        string? action,
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize = 20);
}
