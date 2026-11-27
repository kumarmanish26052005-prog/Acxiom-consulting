using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers;

public class DashboardController(DashboardService dashboard) : Controller
{
    public async Task<IActionResult> Index([FromQuery] ListQuery query) => View(await dashboard.Get(query));
}
