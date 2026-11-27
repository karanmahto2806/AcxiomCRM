using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcxiomCRM.Models;

public class Lead
{
    public int LeadId { get; set; }

    [Required]
    [StringLength(30)]
    public string LeadCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lead Name is required.")]
    [StringLength(120)]
    public string LeadName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150)]
    public string? Email { get; set; }

    [RegularExpression(CrmConstants.PhoneRegex, ErrorMessage = CrmConstants.PhoneErrorMessage)]
    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(150)]
    public string? CompanyName { get; set; }

    [Required(ErrorMessage = "Lead Source is required.")]
    [StringLength(50)]
    public string Source { get; set; } = "Website";

    [Required(ErrorMessage = "Lead Status is required.")]
    [StringLength(30)]
    public string Status { get; set; } = CrmConstants.LeadStatuses.New;

    [StringLength(20)]
    public string Priority { get; set; } = "Medium";

    [Range(0, 999999999999, ErrorMessage = "Expected Value cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ExpectedValue { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [StringLength(450)]
    public string? AssignedTo { get; set; }
    public ApplicationUser? AssignedUser { get; set; }

    public int? ConvertedCustomerId { get; set; }
    public Customer? ConvertedCustomer { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();
    public ICollection<ActivityRecord> Activities { get; set; } = new List<ActivityRecord>();
}
