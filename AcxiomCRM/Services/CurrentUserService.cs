using System.Security.Claims;
using AcxiomCRM.Data;

namespace AcxiomCRM.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? UserName => User?.Identity?.Name;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public bool IsAdmin => User?.IsInRole(RoleNames.Admin) == true;

    public bool IsManager => User?.IsInRole(RoleNames.Manager) == true;

    public bool IsSalesExecutive => User?.IsInRole(RoleNames.SalesExecutive) == true;

    public bool CanViewTeamRecords => IsAdmin || IsManager;

    public bool CanAccessRecord(string? assignedToUserId, string? createdByUserId = null)
    {
        if (!IsAuthenticated || string.IsNullOrEmpty(UserId))
        {
            return false;
        }

        if (CanViewTeamRecords)
        {
            return true;
        }

        return string.Equals(assignedToUserId, UserId, StringComparison.Ordinal)
            || (!string.IsNullOrEmpty(createdByUserId) && string.Equals(createdByUserId, UserId, StringComparison.Ordinal));
    }
}
