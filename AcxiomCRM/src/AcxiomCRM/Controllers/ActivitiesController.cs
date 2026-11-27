using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers;

public class ActivitiesController(CrmService<Activity, ActivityInput> service, ApplicationDbContext db, AccessScope scope, BusinessClock clock) : CrudController<Activity, ActivityInput>(service, db, scope, clock) { }
