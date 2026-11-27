using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Index", "Dashboard");
    [AllowAnonymous] public IActionResult Error() { Response.StatusCode = 500; return View("~/Views/Shared/Error.cshtml", new AcxiomCRM.Models.ErrorViewModel { RequestId = HttpContext.TraceIdentifier }); }
    public IActionResult Api() => View();
}
