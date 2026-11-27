using AcxiomCRM.Data;
using AcxiomCRM.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
namespace AcxiomCRM.Services;

public class AuditService(ApplicationDbContext db, IHttpContextAccessor http)
{
    // Callers pass only safe business metadata, never credentials or Identity entities.
    public async Task Write(string action, string module, string recordId = "", object? before = null, object? after = null, string result = "Success", string? userId = null)
    {
        var actorName = userId == null ? null : await db.Users.Where(x => x.Id == userId).Select(x => x.Email).FirstOrDefaultAsync();
        db.AuditLogs.Add(new AuditLog { Action = action, EntityName = module, RecordId = recordId, OldValue = before == null ? null : JsonSerializer.Serialize(before), NewValue = after == null ? null : JsonSerializer.Serialize(after), Result = result, UserId = userId ?? http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), UserName = actorName ?? http.HttpContext?.User.Identity?.Name ?? "Anonymous", IpAddress = http.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "" });
        await db.SaveChangesAsync();
    }
}
