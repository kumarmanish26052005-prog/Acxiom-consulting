using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace AcxiomCRM.Controllers;

public class AccountController(AuthService auth, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, AuditService audit, IConfiguration config) : Controller
{
    [AllowAnonymous, HttpGet] public IActionResult Login(string? returnUrl = null) => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Dashboard") : View(new LoginInput { ReturnUrl = returnUrl });
    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("authentication")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (ModelState.IsValid) try { await auth.Login(input); return !string.IsNullOrEmpty(input.ReturnUrl) && Url.IsLocalUrl(input.ReturnUrl) ? LocalRedirect(input.ReturnUrl) : RedirectToAction("Index", "Dashboard"); } catch (DomainException e) { ModelState.AddModelError("", e.Message); }
        return View(input);
    }
    [AllowAnonymous, HttpGet] public IActionResult Register() => config.GetValue<bool>("Crm:AllowRegistration") ? View(new RegisterInput()) : StatusCode(403);
    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("authentication")]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (ModelState.IsValid) try { await auth.Register(input); return RedirectToAction("Index", "Dashboard"); } catch (DomainException e) { ModelState.AddModelError("", e.Message); }
        return View(input);
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Logout() { await auth.Logout(); return RedirectToAction(nameof(Login)); }
    [HttpGet] public IActionResult ChangePassword() => View(new ChangePasswordInput());
    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("authentication")]
    public async Task<IActionResult> ChangePassword(ChangePasswordInput input)
    {
        if (ModelState.IsValid) try { var user = await users.GetUserAsync(User) ?? throw new DomainException("User not found.", 404); AuthService.Check(await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword)); await audit.Write("PasswordChange", "User", user.Id); await signIn.RefreshSignInAsync(user); TempData["Success"] = "Password changed. Other sessions have been revoked."; return RedirectToAction("Index", "Dashboard"); } catch (DomainException e) { ModelState.AddModelError("", e.Message); }
        return View(input);
    }
    [AllowAnonymous, HttpGet] public IActionResult AccessDenied() { Response.StatusCode = 403; return View(); }
}
