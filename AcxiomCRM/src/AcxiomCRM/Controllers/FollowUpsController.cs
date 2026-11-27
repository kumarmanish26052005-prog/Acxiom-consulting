using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers;

public class FollowUpsController(CrmService<FollowUp, FollowUpInput> service, ApplicationDbContext db, AccessScope scope, BusinessClock clock) : CrudController<FollowUp, FollowUpInput>(service, db, scope, clock) { }
