using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace AcxiomCRM.Controllers;

public class ReportsController(ReportService reports, AccessScope scope) : Controller
{
    public async Task<IActionResult> Index(string report = "pipeline", [FromQuery] ListQuery? query = null) { var page = await reports.Build(report, query ?? new()); page.Owners = await scope.AssignableUsers().Select(x => new SelectListItem(x.FullName, x.Id)).ToListAsync(); return View(page); }
    public async Task<IActionResult> Export(string report = "pipeline", [FromQuery] ListQuery? query = null) => File(ReportService.Csv(await reports.Build(report, query ?? new(), true)), "text/csv; charset=utf-8", $"acxiomcrm-{report}-{DateTime.UtcNow:yyyyMMdd}.csv");
}
