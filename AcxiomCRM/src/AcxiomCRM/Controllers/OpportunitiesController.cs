using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers;

public class OpportunitiesController(CrmService<Opportunity, OpportunityInput> service, ApplicationDbContext db, AccessScope scope, BusinessClock clock) : CrudController<Opportunity, OpportunityInput>(service, db, scope, clock) { }
