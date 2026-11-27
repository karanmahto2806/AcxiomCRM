namespace AcxiomCRM.Services;

public interface ICurrentUserService
{
    string? UserId { get; }
    string? UserName { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    bool IsManager { get; }
    bool IsSalesExecutive { get; }

    // Admin and Manager can view team-wide CRM records; SalesExecutive only sees own/assigned records
    bool CanViewTeamRecords { get; }

    // Checks whether the current user is allowed to access a record owned/assigned to a specific user
    bool CanAccessRecord(string? assignedToUserId, string? createdByUserId = null);
}
