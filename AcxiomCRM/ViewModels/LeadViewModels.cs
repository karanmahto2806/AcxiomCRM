using System.ComponentModel.DataAnnotations;
using AcxiomCRM.Models;
using AcxiomCRM.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AcxiomCRM.ViewModels;

public class LeadListItemViewModel
{
    public int LeadId { get; set; }
    public string LeadCode { get; set; } = string.Empty;
    public string LeadName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? CompanyName { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public string AssignedUserName { get; set; } = "Unassigned";
    public DateTime CreatedDate { get; set; }
}

public class LeadSearchViewModel
{
    public string? Name { get; set; }
    public string? Company { get; set; }
    public string? Status { get; set; }
    public string? AssignedTo { get; set; }
    public List<SelectListItem> UserOptions { get; set; } = new();
    public PagedResultViewModel<LeadListItemViewModel> Results { get; set; } = new();
}

public class LeadFormViewModel
{
    public int LeadId { get; set; }
    public string? LeadCode { get; set; }

    [Required(ErrorMessage = "Lead Name is required.")]
    [StringLength(120, ErrorMessage = "Lead Name cannot exceed 120 characters.")]
    [Display(Name = "Lead Name")]
    public string LeadName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150)]
    public string? Email { get; set; }

    [RegularExpression(CrmConstants.PhoneRegex, ErrorMessage = CrmConstants.PhoneErrorMessage)]
    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(150)]
    [Display(Name = "Company Name")]
    public string? CompanyName { get; set; }

    [Required(ErrorMessage = "Lead Source is required.")]
    public string Source { get; set; } = "Website";

    [Required(ErrorMessage = "Lead Status is required.")]
    public string Status { get; set; } = CrmConstants.LeadStatuses.New;

    [Required]
    public string Priority { get; set; } = "Medium";

    [Range(0, 999999999999, ErrorMessage = "Expected Value must be 0 or greater.")]
    [Display(Name = "Expected Value")]
    public decimal ExpectedValue { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Display(Name = "Assigned To")]
    public string? AssignedTo { get; set; }

    public List<SelectListItem> UserOptions { get; set; } = new();
    public List<string> AllowedStatuses { get; set; } = new();
}

public class LeadDetailsViewModel
{
    public int LeadId { get; set; }
    public string LeadCode { get; set; } = string.Empty;
    public string LeadName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? CompanyName { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public string? Notes { get; set; }
    public string AssignedUserName { get; set; } = "Unassigned";
    public int? ConvertedCustomerId { get; set; }
    public DateTime CreatedDate { get; set; }

    public bool CanConvert => Status == CrmConstants.LeadStatuses.Qualified && !ConvertedCustomerId.HasValue;
}

public class ConvertLeadViewModel
{
    public int LeadId { get; set; }
    public string LeadCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Customer Name is required.")]
    [StringLength(120)]
    [Display(Name = "Customer Name")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required for conversion.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone is required for conversion.")]
    [RegularExpression(CrmConstants.PhoneRegex, ErrorMessage = CrmConstants.PhoneErrorMessage)]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Company Name")]
    public string? CompanyName { get; set; }

    [Display(Name = "Also create an Opportunity")]
    public bool CreateOpportunity { get; set; } = true;

    [StringLength(150)]
    [Display(Name = "Opportunity Name")]
    public string? OpportunityName { get; set; }

    [Range(0.01, 999999999999, ErrorMessage = "Opportunity Amount must be greater than 0.")]
    [Display(Name = "Opportunity Amount")]
    public decimal OpportunityAmount { get; set; } = 1000m;

    [DataType(DataType.Date)]
    [NotInPastDate(AllowWhenClosed = false, ErrorMessage = "Expected Close Date cannot be in the past.")]
    [Display(Name = "Expected Close Date")]
    public DateTime ExpectedCloseDate { get; set; } = DateTime.Today.AddDays(30);
}
