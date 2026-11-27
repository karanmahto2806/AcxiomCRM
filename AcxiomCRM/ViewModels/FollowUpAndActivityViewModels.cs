using System.ComponentModel.DataAnnotations;
using AcxiomCRM.Models;
using AcxiomCRM.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AcxiomCRM.ViewModels;

public class FollowUpListItemViewModel
{
    public int FollowUpId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string FollowUpType { get; set; } = string.Empty;
    public DateTime FollowUpDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RelatedName { get; set; } = "-";
    public string AssignedUserName { get; set; } = "Unassigned";
    public bool IsOverdue => Status == CrmConstants.FollowUpStatuses.Planned && FollowUpDate.Date < DateTime.Today;
}

public class FollowUpSearchViewModel
{
    public DateTime? Date { get; set; }
    public string? Status { get; set; }
    public string? AssignedTo { get; set; }
    public string? RelatedSearch { get; set; }
    public string? ScheduleView { get; set; } // all, upcoming, overdue
    public List<SelectListItem> UserOptions { get; set; } = new();
    public PagedResultViewModel<FollowUpListItemViewModel> Results { get; set; } = new();
}

public class FollowUpFormViewModel
{
    public int FollowUpId { get; set; }

    [Required(ErrorMessage = "Subject is required.")]
    [StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Follow-Up Date is required.")]
    [DataType(DataType.Date)]
    [NotInPastDate(ErrorMessage = "Follow-up date cannot be earlier than today.")]
    [Display(Name = "Follow-Up Date")]
    public DateTime FollowUpDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Follow-Up Type is required.")]
    [Display(Name = "Follow-Up Type")]
    public string FollowUpType { get; set; } = "Call";

    [Required]
    public string Status { get; set; } = CrmConstants.FollowUpStatuses.Planned;

    [Display(Name = "Customer")]
    public int? CustomerId { get; set; }

    [Display(Name = "Lead")]
    public int? LeadId { get; set; }

    [Display(Name = "Opportunity")]
    public int? OpportunityId { get; set; }

    [Display(Name = "Assigned To")]
    public string? AssignedTo { get; set; }

    [StringLength(1000)]
    public string? Remarks { get; set; }

    public List<SelectListItem> CustomerOptions { get; set; } = new();
    public List<SelectListItem> LeadOptions { get; set; } = new();
    public List<SelectListItem> OpportunityOptions { get; set; } = new();
    public List<SelectListItem> UserOptions { get; set; } = new();
}

public class ActivityListItemViewModel
{
    public int ActivityId { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTime ActivityDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RelatedName { get; set; } = "-";
    public string AssignedUserName { get; set; } = "Unassigned";
}

public class ActivitySearchViewModel
{
    public string? ActivityType { get; set; }
    public DateTime? Date { get; set; }
    public string? Status { get; set; }
    public string? AssignedTo { get; set; }
    public List<SelectListItem> UserOptions { get; set; } = new();
    public PagedResultViewModel<ActivityListItemViewModel> Results { get; set; } = new();
}

public class ActivityFormViewModel
{
    public int ActivityId { get; set; }

    [Required(ErrorMessage = "Activity Type is required.")]
    [Display(Name = "Activity Type")]
    public string ActivityType { get; set; } = "Call";

    [Required(ErrorMessage = "Subject is required.")]
    [StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Activity Date is required.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Activity Date")]
    public DateTime ActivityDate { get; set; } = DateTime.Now;

    [Required]
    public string Status { get; set; } = CrmConstants.ActivityStatuses.Planned;

    [Display(Name = "Customer")]
    public int? CustomerId { get; set; }

    [Display(Name = "Lead")]
    public int? LeadId { get; set; }

    [Display(Name = "Opportunity")]
    public int? OpportunityId { get; set; }

    [Display(Name = "Assigned To")]
    public string? AssignedTo { get; set; }

    public List<SelectListItem> CustomerOptions { get; set; } = new();
    public List<SelectListItem> LeadOptions { get; set; } = new();
    public List<SelectListItem> OpportunityOptions { get; set; } = new();
    public List<SelectListItem> UserOptions { get; set; } = new();
}
