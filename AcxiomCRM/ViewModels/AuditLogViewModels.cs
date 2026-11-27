using Microsoft.AspNetCore.Mvc.Rendering;

namespace AcxiomCRM.ViewModels;

public class AuditLogListItemViewModel
{
    public int AuditLogId { get; set; }
    public string UserDisplay { get; set; } = "System / Anonymous";
    public string Module { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? RecordId { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class AuditLogSearchViewModel
{
    public string? UserId { get; set; }
    public string? Module { get; set; }
    public string? Action { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public List<SelectListItem> UserOptions { get; set; } = new();
    public List<string> ModuleOptions { get; set; } = new();
    public List<string> ActionOptions { get; set; } = new();
    public PagedResultViewModel<AuditLogListItemViewModel> Results { get; set; } = new();
}
