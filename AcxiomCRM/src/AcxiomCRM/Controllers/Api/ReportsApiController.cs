using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers.Api;

[ApiController, Route("api/reports")]
public class ReportsApiController(ReportService reports, DashboardService dashboard) : ControllerBase
{
    [HttpGet("{report}")] public async Task<IActionResult> Get(string report, [FromQuery] ListQuery query) { var data = await reports.Build(report, query); return Ok(new { data.Title, data.Columns, data.Data }); }
    [HttpGet("dashboard/summary")] public async Task<IActionResult> Dashboard([FromQuery] ListQuery query) { var d = await dashboard.Get(query); return Ok(new { d.Metrics, d.LeadStatus, d.Pipeline, d.MonthlySales, d.WeightedPipeline, d.Overdue, d.Scope }); }
}
