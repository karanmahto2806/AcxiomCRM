using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Services;

public class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditService _audit;

    public UserManagementService(UserManager<ApplicationUser> userManager, IAuditService audit)
    {
        _userManager = userManager;
        _audit = audit;
    }

    public async Task<PagedResultViewModel<UserListItemViewModel>> GetUsersAsync(string? search, int page, int pageSize = 10)
    {
        var query = _userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)));
        }

        var totalCount = await query.CountAsync();
        var pageUsers = await query
            .OrderByDescending(u => u.CreatedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = new List<UserListItemViewModel>();
        var now = DateTimeOffset.UtcNow;

        foreach (var user in pageUsers)
        {
            var roles = await _userManager.GetRolesAsync(user);
            items.Add(new UserListItemViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = roles.FirstOrDefault() ?? RoleNames.SalesExecutive,
                IsActive = user.IsActive,
                IsLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > now,
                CreatedDate = user.CreatedDate
            });
        }

        return new PagedResultViewModel<UserListItemViewModel>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<EditUserViewModel?> GetUserForEditAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);
        return new EditUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = roles.FirstOrDefault() ?? RoleNames.SalesExecutive,
            IsActive = user.IsActive
        };
    }

    public async Task<ResetUserPasswordViewModel?> GetUserForPasswordResetAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return null;

        return new ResetUserPasswordViewModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty
        };
    }

    public async Task<(bool Success, IEnumerable<string> Errors)> CreateUserAsync(CreateUserViewModel model)
    {
        if (!RoleNames.All.Contains(model.Role))
        {
            return (false, new[] { "Invalid role selected." });
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            IsActive = model.IsActive,
            EmailConfirmed = true,
            CreatedDate = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            return (false, result.Errors.Select(e => e.Description));
        }

        await _userManager.AddToRoleAsync(user, model.Role);
        await _audit.LogAsync("UserManagement", "Create", "User", user.Id, null,
            new { user.Email, user.FullName, model.Role, user.IsActive });
        return (true, Array.Empty<string>());
    }

    public async Task<(bool Success, IEnumerable<string> Errors)> UpdateUserAsync(EditUserViewModel model, string currentAdminId)
    {
        if (!RoleNames.All.Contains(model.Role))
        {
            return (false, new[] { "Invalid role selected." });
        }

        var user = await _userManager.FindByIdAsync(model.Id);
        if (user == null)
        {
            return (false, new[] { "User not found." });
        }

        // Prevent current Admin from deactivating or demoting themselves
        if (user.Id == currentAdminId)
        {
            if (!model.IsActive)
            {
                return (false, new[] { "You cannot deactivate your own Admin account." });
            }
            if (model.Role != RoleNames.Admin)
            {
                return (false, new[] { "You cannot remove your own Admin role." });
            }
        }

        var oldRoles = await _userManager.GetRolesAsync(user);
        var oldSnapshot = new { user.FullName, user.Email, user.IsActive, Role = oldRoles.FirstOrDefault() };

        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim();
        user.UserName = model.Email.Trim();
        user.IsActive = model.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return (false, updateResult.Errors.Select(e => e.Description));
        }

        // Replace existing role so user keeps exactly one primary role
        if (oldRoles.Any())
        {
            await _userManager.RemoveFromRolesAsync(user, oldRoles);
        }
        await _userManager.AddToRoleAsync(user, model.Role);

        var newSnapshot = new { user.FullName, user.Email, user.IsActive, Role = model.Role };
        var actionName = oldSnapshot.Role != model.Role ? "RoleChange" : "Update";
        await _audit.LogAsync("UserManagement", actionName, "User", user.Id, oldSnapshot, newSnapshot);

        return (true, Array.Empty<string>());
    }

    public async Task<(bool Success, string Message)> ToggleActiveAsync(string id, string currentAdminId)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return (false, "User not found.");

        if (user.Id == currentAdminId)
        {
            return (false, "You cannot deactivate your own account.");
        }

        var wasActive = user.IsActive;
        user.IsActive = !user.IsActive;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return (false, "Failed to update user status.");
        }

        await _audit.LogAsync("UserManagement", "Security", "User", user.Id,
            new { IsActive = wasActive }, new { IsActive = user.IsActive },
            "Success", user.IsActive ? "User activated." : "User deactivated.");

        return (true, user.IsActive ? "User activated." : "User deactivated.");
    }

    public async Task<(bool Success, string Message)> UnlockUserAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return (false, "User not found.");

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _audit.LogAsync("UserManagement", "Security", "User", user.Id, null, null,
            "Success", $"Admin unlocked user account ({user.Email}).");
        return (true, "User account unlocked.");
    }

    public async Task<(bool Success, IEnumerable<string> Errors)> ResetPasswordAsync(ResetUserPasswordViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user == null)
        {
            return (false, new[] { "User not found." });
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
        if (!result.Succeeded)
        {
            return (false, result.Errors.Select(e => e.Description));
        }

        await _audit.LogAsync("UserManagement", "Security", "User", user.Id, null, null,
            "Success", $"Admin reset password for {user.Email}.");

        return (true, Array.Empty<string>());
    }
}
