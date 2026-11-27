using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers.Api;

[Route("api/opportunities")]
public class OpportunitiesApiController(CrmService<Opportunity, OpportunityInput> service) : CrmApiController<Opportunity, OpportunityInput>(service) { }
