using System.ComponentModel.DataAnnotations;
using AcxiomCRM.Models;
using AcxiomCRM.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AcxiomCRM.ViewModels;

public class OpportunityListItemViewModel
{
    public int OpportunityId { get; set; }
    public string OpportunityName { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Stage { get; set; } = string.Empty;
    public int Probability { get; set; }
    public decimal WeightedAmount { get; set; }
    public DateTime ExpectedCloseDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string OwnerName { get; set; } = "Unassigned";
}

public class PipelineStageSummaryViewModel
{
    public string Stage { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal WeightedAmount { get; set; }
}

public class OpportunitySearchViewModel
{
    public string? Name { get; set; }
    public int? CustomerId { get; set; }
    public string? Stage { get; set; }
    public string? Status { get; set; }

    public List<SelectListItem> CustomerOptions { get; set; } = new();
    public List<PipelineStageSummaryViewModel> PipelineSummary { get; set; } = new();
    public PagedResultViewModel<OpportunityListItemViewModel> Results { get; set; } = new();
}

public class OpportunityFormViewModel
{
    public int OpportunityId { get; set; }

    [Required(ErrorMessage = "Opportunity Name is required.")]
    [StringLength(150)]
    [Display(Name = "Opportunity Name")]
    public string OpportunityName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Customer is required.")]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [Display(Name = "Source Lead")]
    public int? LeadId { get; set; }

    [Required(ErrorMessage = "Opportunity Amount is required.")]
    [Range(0.01, 999999999999, ErrorMessage = "Opportunity Amount must be greater than 0.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Stage is required.")]
    public string Stage { get; set; } = CrmConstants.OpportunityStages.Qualification;

    [Required(ErrorMessage = "Probability is required.")]
    [Range(0, 100, ErrorMessage = "Probability must be between 0 and 100.")]
    public int Probability { get; set; } = 25;

    [Required(ErrorMessage = "Expected Close Date is required.")]
    [DataType(DataType.Date)]
    [NotInPastDate(ErrorMessage = "Expected Close Date cannot be in the past.")]
    [Display(Name = "Expected Close Date")]
    public DateTime ExpectedCloseDate { get; set; } = DateTime.Today.AddDays(30);

    [Required]
    public string Status { get; set; } = CrmConstants.OpportunityStatuses.Open;

    [StringLength(50)]
    public string? Source { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Display(Name = "Owner")]
    public string? AssignedTo { get; set; }

    public List<SelectListItem> CustomerOptions { get; set; } = new();
    public List<SelectListItem> LeadOptions { get; set; } = new();
    public List<SelectListItem> UserOptions { get; set; } = new();
}

public class OpportunityDetailsViewModel
{
    public int OpportunityId { get; set; }
    public string OpportunityName { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? LeadName { get; set; }
    public decimal Amount { get; set; }
    public string Stage { get; set; } = string.Empty;
    public int Probability { get; set; }
    public decimal WeightedAmount { get; set; }
    public DateTime ExpectedCloseDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Source { get; set; }
    public string? Notes { get; set; }
    public string OwnerName { get; set; } = "Unassigned";
    public DateTime CreatedDate { get; set; }
}
