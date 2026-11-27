using System.ComponentModel.DataAnnotations;

namespace AcxiomCRM.Models;

// Named ActivityRecord in C# to avoid conflict with System.Diagnostics.Activity, mapped to "Activities" table.
public class ActivityRecord
{
    public int ActivityId { get; set; }

    [Required(ErrorMessage = "Activity Type is required.")]
    [StringLength(30)]
    public string ActivityType { get; set; } = "Call";

    [Required(ErrorMessage = "Subject is required.")]
    [StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Activity Date is required.")]
    [DataType(DataType.DateTime)]
    public DateTime ActivityDate { get; set; } = DateTime.Now;

    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int? LeadId { get; set; }
    public Lead? Lead { get; set; }

    public int? OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }

    [StringLength(450)]
    public string? AssignedTo { get; set; }
    public ApplicationUser? AssignedUser { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = CrmConstants.ActivityStatuses.Planned;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
