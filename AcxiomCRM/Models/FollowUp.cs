using System.ComponentModel.DataAnnotations;

namespace AcxiomCRM.Models;

public class FollowUp
{
    public int FollowUpId { get; set; }

    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int? LeadId { get; set; }
    public Lead? Lead { get; set; }

    public int? OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }

    [Required(ErrorMessage = "Subject is required.")]
    [StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Follow-Up Date is required.")]
    [DataType(DataType.Date)]
    public DateTime FollowUpDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Follow-Up Type is required.")]
    [StringLength(30)]
    public string FollowUpType { get; set; } = "Call";

    [StringLength(1000)]
    public string? Remarks { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = CrmConstants.FollowUpStatuses.Planned;

    [StringLength(450)]
    public string? AssignedTo { get; set; }
    public ApplicationUser? AssignedUser { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
