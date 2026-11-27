using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace AcxiomCRM.Controllers.Api;

[ApiController, Route("api/auth")]
public class AuthApiController(AuthService auth, UserManager<ApplicationUser> users, IAntiforgery antiforgery) : ControllerBase
{
    [AllowAnonymous, HttpGet("csrf")] public IActionResult Csrf() => Ok(new { requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken, headerName = "X-CSRF-TOKEN" });
    [AllowAnonymous, HttpPost("login"), EnableRateLimiting("authentication")]
    public async Task<IActionResult> Login(LoginInput input) { var user = await auth.Login(input); return Ok(new { user.Id, user.FullName, user.Email, roles = await users.GetRolesAsync(user) }); }
    [HttpPost("logout")] public async Task<IActionResult> Logout() { await auth.Logout(); return NoContent(); }
    [HttpGet("me")] public async Task<IActionResult> Me() { var u = await users.GetUserAsync(User); return Ok(new { u!.Id, u.FullName, u.Email, u.Team, roles = await users.GetRolesAsync(u) }); }
}
