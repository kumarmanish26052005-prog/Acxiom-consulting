using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers.Api;

[Route("api/activities")]
public class ActivitiesApiController(CrmService<Activity, ActivityInput> service) : CrmApiController<Activity, ActivityInput>(service) { }
