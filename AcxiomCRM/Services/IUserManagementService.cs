using AcxiomCRM.ViewModels;

namespace AcxiomCRM.Services;

public interface IUserManagementService
{
    Task<PagedResultViewModel<UserListItemViewModel>> GetUsersAsync(string? search, int page, int pageSize = 10);
    Task<EditUserViewModel?> GetUserForEditAsync(string id);
    Task<ResetUserPasswordViewModel?> GetUserForPasswordResetAsync(string id);
    Task<(bool Success, IEnumerable<string> Errors)> CreateUserAsync(CreateUserViewModel model);
    Task<(bool Success, IEnumerable<string> Errors)> UpdateUserAsync(EditUserViewModel model, string currentAdminId);
    Task<(bool Success, string Message)> ToggleActiveAsync(string id, string currentAdminId);
    Task<(bool Success, string Message)> UnlockUserAsync(string id);
    Task<(bool Success, IEnumerable<string> Errors)> ResetPasswordAsync(ResetUserPasswordViewModel model);
}
