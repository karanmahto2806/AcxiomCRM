using AcxiomCRM.DTOs;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AcxiomCRM.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAuditService _audit;

    public AuthApiController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IAuditService audit)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _audit = audit;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [ProducesResponseType(typeof(ApiAuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] ApiLoginRequestDto request)
    {
        var input = request.EmailOrUsername.Trim();
        var user = await _userManager.FindByEmailAsync(input)
                   ?? await _userManager.FindByNameAsync(input);

        if (user == null)
        {
            await _audit.LogAsync("API.Auth", "FailedLogin", "User", null, null, null, "Failed",
                $"API login failed for '{input}'.");
            return Unauthorized(new ApiErrorResponse { Status = 401, Message = "Invalid credentials." });
        }

        if (!user.IsActive)
        {
            await _audit.LogAsync("API.Auth", "FailedLogin", "User", user.Id, null, null, "Denied",
                $"Inactive user attempted API login ({user.Email}).", user.Id);
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse { Status = 403, Message = "Account is deactivated." });
        }

        var result = await _signInManager.PasswordSignInAsync(
            user, request.Password, request.RememberMe, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            await _audit.LogAsync("API.Auth", "Lockout", "User", user.Id, null, null, "Failed",
                $"API login triggered lockout ({user.Email}).", user.Id);
            return StatusCode(StatusCodes.Status423Locked,
                new ApiErrorResponse { Status = 423, Message = "Account is locked due to failed login attempts." });
        }

        if (!result.Succeeded)
        {
            await _audit.LogAsync("API.Auth", "FailedLogin", "User", user.Id, null, null, "Failed",
                $"Invalid password via API ({user.Email}).", user.Id);
            return Unauthorized(new ApiErrorResponse { Status = 401, Message = "Invalid credentials." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        await _audit.LogAsync("API.Auth", "Login", "User", user.Id, null, null, "Success",
            $"API login succeeded ({user.Email}).", user.Id);

        return Ok(new ApiAuthResponseDto
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Role = roles.FirstOrDefault() ?? string.Empty
        });
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        var userId = _userManager.GetUserId(User);
        await _signInManager.SignOutAsync();
        await _audit.LogAsync("API.Auth", "Logout", "User", userId, null, null, "Success", "API logout.", userId);
        return Ok(new { message = "Logged out successfully." });
    }
}
