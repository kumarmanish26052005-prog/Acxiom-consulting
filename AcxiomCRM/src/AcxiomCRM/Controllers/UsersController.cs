using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AcxiomCRM.Controllers;

[Authorize(Roles = AcxiomCRM.Models.Roles.Admin)]
public class UsersController(ApplicationDbContext db, UserManager<ApplicationUser> users, AuditService audit, AccessScope scope) : Controller
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var data = db.Users.AsNoTracking(); if (!string.IsNullOrEmpty(q)) data = data.Where(x => x.FullName.Contains(q) || x.Email!.Contains(q) || x.Team.Contains(q));
        var total = await data.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / 10d))); var rows = new List<UserRow>();
        foreach (var u in await data.OrderBy(x => x.FullName).Skip((page - 1) * 10).Take(10).ToListAsync()) rows.Add(new(u.Id, u.FullName, u.Email ?? "", string.Join(", ", await users.GetRolesAsync(u)), u.Team, u.IsActive, await users.IsLockedOutAsync(u), u.AccessFailedCount));
        ViewBag.Query = new ListQuery { Q = q, Page = page }; return View(new PageResult<UserRow>(rows, total, page, 10));
    }
    public IActionResult Roles() => View();
    [HttpGet] public IActionResult Create() => View("Edit", new UserInput());
    [HttpGet] public async Task<IActionResult> Edit(string id) { var u = await Get(id); ViewBag.Id = id; return View(new UserInput { FullName = u.FullName, Email = u.Email!, Role = (await users.GetRolesAsync(u)).Single(), Team = u.Team, IsActive = u.IsActive, ConcurrencyStamp = u.ConcurrencyStamp }); }
    [HttpPost, ValidateAntiForgeryToken] public Task<IActionResult> Create(UserInput input) => Save(null, input);
    [HttpPost, ValidateAntiForgeryToken] public Task<IActionResult> Edit(string id, UserInput input) => Save(id, input);
    async Task<IActionResult> Save(string? id, UserInput input)
    {
        ViewBag.Id = id; if (!ModelState.IsValid) return View("Edit", input);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            var u = id == null ? new ApplicationUser() : await Get(id); var before = id == null ? null : new { u.FullName, u.Email, u.Team, u.IsActive, Role = (await users.GetRolesAsync(u)).SingleOrDefault() };
            if (id != null && u.ConcurrencyStamp != input.ConcurrencyStamp) throw new DomainException("This account changed. Reload the page before saving.", 409);
            if (id == scope.UserId && (!input.IsActive || input.Role != Models.Roles.Admin)) throw new DomainException("You cannot deactivate or demote your own administrator account.");
            if (id != null && await users.IsInRoleAsync(u, Models.Roles.Admin) && (!input.IsActive || input.Role != Models.Roles.Admin))
            {
                var admins = await users.GetUsersInRoleAsync(Models.Roles.Admin); if (admins.Count(x => x.IsActive) <= 1) throw new DomainException("At least one active administrator must remain.");
            }
            u.FullName = input.FullName.Trim(); u.Email = input.Email.Trim().ToLowerInvariant(); u.UserName = u.Email; u.Team = input.Team.Trim(); u.IsActive = input.IsActive;
            if (string.IsNullOrWhiteSpace(u.FullName) || string.IsNullOrWhiteSpace(u.Team)) throw new DomainException("Full name and team are required.");
            if (id == null) { if (string.IsNullOrEmpty(input.Password)) throw new DomainException("A password is required for a new user."); AuthService.Check(await users.CreateAsync(u, input.Password)); AuthService.Check(await users.AddToRoleAsync(u, input.Role)); }
            else
            {
                AuthService.Check(await users.UpdateAsync(u)); var existing = await users.GetRolesAsync(u);
                if (!existing.SequenceEqual(new[] { input.Role })) { AuthService.Check(await users.RemoveFromRolesAsync(u, existing)); AuthService.Check(await users.AddToRoleAsync(u, input.Role)); await audit.Write("RoleChange", "User", u.Id, before: new { Roles = existing }, after: new { input.Role }); }
                AuthService.Check(await users.UpdateSecurityStampAsync(u));
            }
            await audit.Write(id == null ? "Create" : "Update", "User", u.Id, before, new { u.FullName, u.Email, u.Team, u.IsActive, Role = input.Role }); await transaction.CommitAsync();
            TempData["Success"] = "User saved. Account and role changes apply to subsequent requests."; return RedirectToAction(nameof(Index));
        }
        catch (DomainException e) { ModelState.AddModelError("", e.Message); return View("Edit", input); }
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Unlock(string id) { var u = await Get(id); AuthService.Check(await users.SetLockoutEndDateAsync(u, null)); AuthService.Check(await users.ResetAccessFailedCountAsync(u)); await audit.Write("Unlock", "User", id); TempData["Success"] = "Account unlocked."; return RedirectToAction(nameof(Index)); }
    [HttpGet] public async Task<IActionResult> ResetPassword(string id) { var u = await Get(id); ViewBag.Target = new UserRow(u.Id, u.FullName, u.Email ?? "", "", u.Team, u.IsActive, false, 0); return View(new ChangePasswordInput()); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id, [Bind("NewPassword,ConfirmPassword")] ChangePasswordInput input)
    {
        ModelState.Remove(nameof(input.CurrentPassword)); var u = await Get(id); ViewBag.Target = new UserRow(u.Id, u.FullName, u.Email ?? "", "", u.Team, u.IsActive, false, 0);
        if (ModelState.IsValid) try { var token = await users.GeneratePasswordResetTokenAsync(u); AuthService.Check(await users.ResetPasswordAsync(u, token, input.NewPassword)); await audit.Write("PasswordReset", "User", id); TempData["Success"] = "Password reset. Existing sessions will be rejected."; return RedirectToAction(nameof(Index)); } catch (DomainException e) { ModelState.AddModelError("", e.Message); }
        return View(input);
    }
    async Task<ApplicationUser> Get(string id) => await users.FindByIdAsync(id) ?? throw new DomainException("User not found.", 404);
}
