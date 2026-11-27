using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers.Api;

[Route("api/followups")]
public class FollowUpsApiController(CrmService<FollowUp, FollowUpInput> service) : CrmApiController<FollowUp, FollowUpInput>(service) { }
