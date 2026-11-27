using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAuditService _audit;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IAuditService audit)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _audit = audit;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var input = model.EmailOrUsername.Trim();
        var user = await _userManager.FindByEmailAsync(input)
                   ?? await _userManager.FindByNameAsync(input);

        if (user == null)
        {
            await _audit.LogAsync("Authentication", "FailedLogin", "User", null, null, null, "Failed",
                $"Unknown login attempt for '{input}'.");
            ModelState.AddModelError(string.Empty, "Invalid username/email or password.");
            return View(model);
        }

        if (!user.IsActive)
        {
            await _audit.LogAsync("Authentication", "FailedLogin", "User", user.Id, null, null, "Denied",
                $"Inactive user attempted login ({user.Email}).", user.Id);
            ModelState.AddModelError(string.Empty, "Your account is deactivated. Please contact an administrator.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await _audit.LogAsync("Authentication", "Login", "User", user.Id, null, null, "Success",
                $"User logged in ({user.Email}).", user.Id);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }
            return RedirectToAction("Index", "Dashboard");
        }

        if (result.IsLockedOut)
        {
            await _audit.LogAsync("Authentication", "Lockout", "User", user.Id, null, null, "Failed",
                $"Account locked out after repeated failed attempts ({user.Email}).", user.Id);
            ModelState.AddModelError(string.Empty,
                "Account is temporarily locked due to multiple failed login attempts. Please try again later.");
            return View(model);
        }

        await _audit.LogAsync("Authentication", "FailedLogin", "User", user.Id, null, null, "Failed",
            $"Invalid password attempt for '{user.Email}'.", user.Id);
        ModelState.AddModelError(string.Empty, "Invalid username/email or password.");
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, RoleNames.SalesExecutive);
        await _signInManager.SignInAsync(user, isPersistent: false);

        await _audit.LogAsync("Authentication", "Register", "User", user.Id, null,
            new { user.Email, Role = RoleNames.SalesExecutive }, "Success", "New user self-registered.", user.Id);

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = _userManager.GetUserId(User);
        var email = User.Identity?.Name;
        await _signInManager.SignOutAsync();

        await _audit.LogAsync("Authentication", "Logout", "User", userId, null, null, "Success",
            $"User logged out ({email}).", userId);

        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
