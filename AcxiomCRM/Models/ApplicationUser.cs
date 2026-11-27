using Microsoft.AspNetCore.Identity;

namespace AcxiomCRM.Models;

// Extends ASP.NET Core IdentityUser with basic CRM profile fields.
// Passwords, hashes, lockout, and roles remain managed by ASP.NET Core Identity.
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
