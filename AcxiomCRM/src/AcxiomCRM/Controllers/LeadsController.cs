using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers;

public class LeadsController(CrmService<Lead, LeadInput> service, ApplicationDbContext db, AccessScope scope, BusinessClock clock) : CrudController<Lead, LeadInput>(service, db, scope, clock)
{
    [HttpGet] public async Task<IActionResult> Convert(string id) { var lead = await Service.Find(id); ViewBag.Lead = lead; return View(new ConvertLeadInput { Version = lead.Version, Amount = lead.ExpectedValue > 0 ? lead.ExpectedValue : 1000, ExpectedCloseDate = Clock.Today.AddDays(30) }); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Convert(string id, ConvertLeadInput input, [FromServices] LeadConversionService conversion)
    {
        if (ModelState.IsValid) try { var result = await conversion.Convert(id, input); TempData["Success"] = "Lead converted. The customer and selected opportunity are ready."; return RedirectToAction("Details", "Customers", new { id = result.CustomerId }); } catch (DomainException e) { ModelState.AddModelError("", e.Message); }
        ViewBag.Lead = await Service.Find(id); return View(input);
    }
}
