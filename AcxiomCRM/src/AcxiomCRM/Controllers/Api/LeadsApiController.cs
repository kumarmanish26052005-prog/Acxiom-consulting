using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers.Api;

[Route("api/leads")]
public class LeadsApiController(CrmService<Lead, LeadInput> service) : CrmApiController<Lead, LeadInput>(service) { [HttpPost("{id}/convert")] public async Task<IActionResult> Convert(string id, ConvertLeadInput input, [FromServices] LeadConversionService conversion) { var result = await conversion.Convert(id, input); return Ok(new { result.CustomerId, result.OpportunityId }); } }
