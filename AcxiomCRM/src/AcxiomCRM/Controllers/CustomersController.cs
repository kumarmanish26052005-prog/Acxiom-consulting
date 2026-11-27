using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers;

public class CustomersController(CrmService<Customer, CustomerInput> service, ApplicationDbContext db, AccessScope scope, BusinessClock clock) : CrudController<Customer, CustomerInput>(service, db, scope, clock) { }
