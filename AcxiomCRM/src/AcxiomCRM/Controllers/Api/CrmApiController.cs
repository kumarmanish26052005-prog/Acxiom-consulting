using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers.Api;

[ApiController, Authorize]
public abstract class CrmApiController<T, TInput>(CrmService<T, TInput> service) : ControllerBase where T : class, ICrmRecord, new() where TInput : RecordInput, new()
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] ListQuery query) { var page = await service.List(query); return Ok(new { items = page.Items.Select(service.Dto), page.Total, page.Page, page.PageSize, page.Pages }); }
    [HttpGet("{id}")] public async Task<IActionResult> Get(string id) => Ok(service.Dto(await service.Find(id)));
    [HttpPost] public async Task<IActionResult> Create(TInput input) { var row = await service.Save(input); return CreatedAtAction(nameof(Get), new { id = row.Id }, service.Dto(row)); }
    [HttpPut("{id}")] public async Task<IActionResult> Update(string id, TInput input) => Ok(service.Dto(await service.Save(input, id)));
    [HttpDelete("{id}")] public async Task<IActionResult> Delete(string id, [FromQuery] string? version) { await service.Delete(id, version); return NoContent(); }
}
