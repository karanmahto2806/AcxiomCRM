namespace AcxiomCRM.ViewModels;

public class DashboardViewModel
{
    public string UserDisplayName { get; set; } = string.Empty;
    public string RoleScopeLabel { get; set; } = string.Empty;
    public string DateRange { get; set; } = "all";
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    // 8 Mandatory KPI Cards (Section 17.11)
    public int TotalCustomers { get; set; }
    public int TotalLeads { get; set; }
    public int OpenLeads { get; set; }
    public int TotalOpportunities { get; set; }
    public int OpenOpportunities { get; set; }
    public int WonOpportunities { get; set; }
    public int LostOpportunities { get; set; }
    public decimal TotalPipelineValue { get; set; }

    // Chart.js datasets (Section 17.12)
    public List<string> LeadStatusLabels { get; set; } = new();
    public List<int> LeadStatusCounts { get; set; } = new();

    public List<string> PipelineStageLabels { get; set; } = new();
    public List<decimal> PipelineStageAmounts { get; set; } = new();

    public List<string> MonthlySalesLabels { get; set; } = new();
    public List<decimal> MonthlySalesTotals { get; set; } = new();
}
