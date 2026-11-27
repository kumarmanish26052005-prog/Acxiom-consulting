using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AcxiomCRM.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AuditController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        var q = query; AcxiomCRM.Services.QueryRules.Validate(q); var data = db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(q.Q)) data = data.Where(x => x.UserName.Contains(q.Q) || x.RecordId.Contains(q.Q));
        if (!string.IsNullOrEmpty(q.Owner)) data = data.Where(x => x.UserId == q.Owner);
        if (!string.IsNullOrEmpty(q.Status)) data = data.Where(x => x.Action == q.Status);
        if (!string.IsNullOrEmpty(q.Type)) data = data.Where(x => x.EntityName == q.Type);
        if (q.From.HasValue) data = data.Where(x => x.CreatedDate >= q.From.Value.Date);
        if (q.To.HasValue) { var end = q.To.Value.Date.AddDays(1); data = data.Where(x => x.CreatedDate < end); }
        q.PageSize = Math.Clamp(q.PageSize, 1, 100); var total = await data.CountAsync(); q.Page = Math.Clamp(q.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)q.PageSize)));
        ViewBag.Query = q; ViewBag.Users = await db.Users.OrderBy(x => x.FullName).Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(x.FullName, x.Id)).ToListAsync();
        return View(new PageResult<AuditLog>(await data.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.AuditLogId).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(), total, q.Page, q.PageSize));
    }
    public async Task<IActionResult> Details(long id) => View(await db.AuditLogs.AsNoTracking().FirstOrDefaultAsync(x => x.AuditLogId == id) ?? throw new Services.DomainException("Audit event not found.", 404));
}
