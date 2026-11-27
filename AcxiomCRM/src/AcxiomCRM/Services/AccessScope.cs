using AcxiomCRM.Data;
using AcxiomCRM.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace AcxiomCRM.Services;

public class AccessScope(ApplicationDbContext db, IHttpContextAccessor accessor)
{
    public ClaimsPrincipal User => accessor.HttpContext?.User ?? new ClaimsPrincipal();
    public string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    public bool IsAdmin => User.IsInRole(Roles.Admin);
    public bool IsManager => User.IsInRole(Roles.Manager);
    public IQueryable<T> Apply<T>(IQueryable<T> query) where T : class, ICrmRecord
    {
        if (IsAdmin) return query;
        if (IsManager) return query.Where(x => x.Owner != null && db.Users.Where(u => u.Id == UserId).Select(u => u.Team).Contains(x.Owner.Team));
        return query.Where(x => x.OwnerId == UserId);
    }
    public IQueryable<ApplicationUser> AssignableUsers()
    {
        var sales = db.Users.Where(u => u.IsActive && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Sales)));
        if (IsAdmin) return sales;
        if (IsManager) return sales.Where(u => db.Users.Where(me => me.Id == UserId).Select(me => me.Team).Contains(u.Team));
        return sales.Where(u => u.Id == UserId);
    }
    public async Task ValidateOwner(string ownerId)
    {
        if (!await AssignableUsers().AnyAsync(u => u.Id == ownerId)) throw new DomainException("Select an active sales executive in your authorized scope.", 403, "OwnerId");
    }
    public async Task ValidateRelated<T>(string? id, string ownerId) where T : class, ICrmRecord
    {
        if (string.IsNullOrEmpty(id)) return;
        if (!await Apply(db.Set<T>()).AnyAsync(x => x.Id == id && x.OwnerId == ownerId)) throw new DomainException("The related record must be accessible and assigned to the same sales executive.", 400, typeof(T).Name + "Id");
    }
}
