using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace AcxiomCRM.Controllers;

public abstract class CrudController<T, TInput>(CrmService<T, TInput> service, ApplicationDbContext db, AccessScope scope, BusinessClock clock) : Controller where T : class, ICrmRecord, new() where TInput : RecordInput, new()
{
    protected string Kind => typeof(T).Name;
    protected CrmService<T, TInput> Service => service;
    protected BusinessClock Clock => clock;
    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        var list = await service.List(query);
        return View("~/Views/Crm/Index.cshtml", new ListPage { Kind = Kind, Title = CrmCatalog.Label(Kind), Data = new(list.Items.Cast<ICrmRecord>().ToList(), list.Total, list.Page, list.PageSize), Query = query, Statuses = CrmCatalog.Statuses(Kind), Owners = await Owners(), Today = clock.Today });
    }
    public async Task<IActionResult> Details(string id)
    {
        var row = await service.Find(id);
        return View("~/Views/Crm/Details.cshtml", new DetailPage { Kind = Kind, Record = row, Fields = service.Dto(row), History = await db.AuditLogs.AsNoTracking().Where(x => x.EntityName == Kind && x.RecordId == id).OrderByDescending(x => x.CreatedDate).Take(50).ToListAsync(), FollowUps = await scope.Apply(db.FollowUps).Where(x => x.CustomerId == id || x.LeadId == id || x.OpportunityId == id).OrderBy(x => x.FollowUpDate).Take(20).ToListAsync(), Activities = await scope.Apply(db.Activities).Where(x => x.CustomerId == id || x.LeadId == id || x.OpportunityId == id).OrderByDescending(x => x.ActivityDate).Take(20).ToListAsync() });
    }
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var input = new TInput { OwnerId = scope.IsAdmin || scope.IsManager ? "" : scope.UserId };
        if (input is OpportunityInput o) o.ExpectedCloseDate = clock.Today.AddDays(30);
        if (input is FollowUpInput f) f.FollowUpDate = clock.Today;
        if (input is ActivityInput a) a.ActivityDate = clock.Today;
        return View("~/Views/Crm/Edit.cshtml", await Form(input));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Input")] TInput input)
    {
        if (ModelState.IsValid) try { var row = await service.Save(input); TempData["Success"] = $"{Kind} created successfully."; return RedirectToAction(nameof(Details), new { id = row.Id }); } catch (DomainException e) { ModelState.AddModelError(string.IsNullOrEmpty(e.Field) ? "" : "Input." + e.Field, e.Message); }
        return View("~/Views/Crm/Edit.cshtml", await Form(input));
    }
    [HttpGet] public async Task<IActionResult> Edit(string id) => View("~/Views/Crm/Edit.cshtml", await Form(service.Input(await service.Find(id)), id));
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind(Prefix = "Input")] TInput input)
    {
        await service.Find(id);
        if (ModelState.IsValid) try { await service.Save(input, id); TempData["Success"] = $"{Kind} updated successfully."; return RedirectToAction(nameof(Details), new { id }); } catch (DomainException e) { ModelState.AddModelError(string.IsNullOrEmpty(e.Field) ? "" : "Input." + e.Field, e.Message); }
        return View("~/Views/Crm/Edit.cshtml", await Form(input, id));
    }
    [HttpGet] public async Task<IActionResult> Delete(string id) => View("~/Views/Crm/Delete.cshtml", new DetailPage { Kind = Kind, Record = await service.Find(id) });
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id, string version)
    {
        try { await service.Delete(id, version); TempData["Success"] = $"{Kind} archived successfully."; return RedirectToAction(nameof(Index)); }
        catch (DomainException e) { ModelState.AddModelError("", e.Message); return View("~/Views/Crm/Delete.cshtml", new DetailPage { Kind = Kind, Record = await service.Find(id) }); }
    }
    async Task<List<SelectListItem>> Owners() => await scope.AssignableUsers().OrderBy(x => x.FullName).Select(x => new SelectListItem(x.FullName + " · " + x.Team, x.Id)).ToListAsync();
    async Task<EditPage> Form(TInput input, string? id = null) => new()
    {
        Kind = Kind,
        Id = id,
        Input = input,
        Owners = await Owners(),
        Today = clock.Today,
        Customers = await scope.Apply(db.Customers).OrderBy(x => x.Name).Select(x => new SelectListItem(x.Name + " · " + x.Code, x.Id)).ToListAsync(),
        Leads = await scope.Apply(db.Leads).OrderBy(x => x.Name).Select(x => new SelectListItem(x.Name + " · " + x.Code, x.Id)).ToListAsync(),
        Opportunities = await scope.Apply(db.Opportunities).OrderBy(x => x.Name).Select(x => new SelectListItem(x.Name + " · " + x.Code, x.Id)).ToListAsync()
    };
}
