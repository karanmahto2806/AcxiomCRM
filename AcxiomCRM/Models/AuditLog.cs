using System.ComponentModel.DataAnnotations;

namespace AcxiomCRM.Models;

public class AuditLog
{
    public int AuditLogId { get; set; }

    [StringLength(450)]
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required]
    [StringLength(50)]
    public string Module { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string EntityName { get; set; } = string.Empty;

    [StringLength(64)]
    public string? RecordId { get; set; }

    public string? OldValue { get; set; }
    public string? NewValue { get; set; }

    [Required]
    [StringLength(30)]
    public string Result { get; set; } = "Success";

    [StringLength(500)]
    public string? Details { get; set; }

    [StringLength(64)]
    public string? IpAddress { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
