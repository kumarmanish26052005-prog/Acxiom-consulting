using AcxiomCRM.Models;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace AcxiomCRM.Controllers.Api;

[Route("api/customers")]
public class CustomersApiController(CrmService<Customer, CustomerInput> service) : CrmApiController<Customer, CustomerInput>(service) { }
