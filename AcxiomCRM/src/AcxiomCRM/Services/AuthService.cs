using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Identity;
namespace AcxiomCRM.Services;

public class AuthService(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, ApplicationDbContext db, AuditService audit, IConfiguration config)
{
    public async Task<ApplicationUser> Login(LoginInput input)
    {
        var user = await users.FindByNameAsync(input.UserName.Trim()) ?? await users.FindByEmailAsync(input.UserName.Trim());
        if (user == null || !user.IsActive) { await audit.Write("FailedLogin", "Authentication", result: "Failure", userId: user?.Id); throw new DomainException("Invalid credentials, inactive account, or account temporarily locked.", 401); }
        var result = await signIn.PasswordSignInAsync(user, input.Password, input.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded) { await audit.Write(result.IsLockedOut ? "Lockout" : "FailedLogin", "Authentication", user.Id, result: "Failure", userId: user.Id); throw new DomainException("Invalid credentials, inactive account, or account temporarily locked.", 401); }
        await audit.Write("Login", "Authentication", user.Id, userId: user.Id); return user;
    }
    public async Task Register(RegisterInput input)
    {
        if (!config.GetValue<bool>("Crm:AllowRegistration")) throw new DomainException("Registration is disabled. Contact an administrator.", 403);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = new ApplicationUser { UserName = input.Email.Trim().ToLowerInvariant(), Email = input.Email.Trim().ToLowerInvariant(), FullName = input.FullName.Trim(), Team = "Unassigned" };
        Check(await users.CreateAsync(user, input.Password)); Check(await users.AddToRoleAsync(user, Roles.Sales));
        await audit.Write("Register", "User", user.Id, after: new { user.FullName, user.Email, Role = Roles.Sales }, userId: user.Id); await transaction.CommitAsync();
        await signIn.SignInAsync(user, false);
    }
    public async Task Logout() { await audit.Write("Logout", "Authentication"); await signIn.SignOutAsync(); }
    public static void Check(IdentityResult result) { if (!result.Succeeded) throw new DomainException(string.Join(" ", result.Errors.Select(x => x.Description))); }
}
