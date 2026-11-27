using Microsoft.AspNetCore.Mvc.Rendering;

namespace AcxiomCRM.ViewModels;

public class ReportPageViewModel
{
    public string ReportType { get; set; } = "customer";
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Status { get; set; }
    public string? OwnerId { get; set; }
    public string SortOrder { get; set; } = "desc";

    public bool CanViewUserActivity { get; set; }
    public bool CanViewAuditReport { get; set; }

    public List<SelectListItem> OwnerOptions { get; set; } = new();
    public List<string> Columns { get; set; } = new();
    public PagedResultViewModel<List<string>> Table { get; set; } = new();
}
