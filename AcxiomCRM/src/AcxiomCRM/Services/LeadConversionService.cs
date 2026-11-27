using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace AcxiomCRM.Services;

public class LeadConversionService(ApplicationDbContext db, AccessScope scope, BusinessClock clock, AuditService audit)
{
    public async Task<(string CustomerId, string? OpportunityId)> Convert(string id, ConvertLeadInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var lead = await scope.Apply(db.Leads).FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("Lead not found.", 404);
        if (lead.Status != "Qualified") throw new DomainException("Only qualified leads can be converted.", 409);
        if (lead.Version != input.Version) throw new DomainException("The lead changed. Reload before converting.", 409);
        await scope.ValidateOwner(lead.OwnerId);
        if (await db.Customers.IgnoreQueryFilters().AnyAsync(x => x.Email == lead.Email || x.Phone == lead.Phone)) throw new DomainException("A customer with the lead's email or phone already exists. Resolve the duplicate before conversion.", 409);
        if (input.CreateOpportunity && (input.Amount <= 0 || input.Amount > 1000000000000m || decimal.Round(input.Amount, 2) != input.Amount || input.ExpectedCloseDate == null || input.ExpectedCloseDate.Value.Date < clock.Today)) throw new DomainException("Enter a positive amount with at most two decimal places and an expected close date of today or later.");
        var customer = new Customer { Name = lead.Name, Code = "CUS-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), Email = lead.Email, Phone = lead.Phone, CompanyName = lead.CompanyName, Status = "Active", OwnerId = lead.OwnerId, Notes = lead.Notes };
        db.Customers.Add(customer);
        Opportunity? opp = null;
        if (input.CreateOpportunity) { opp = new Opportunity { Name = lead.Name + " - opportunity", Code = "OPP-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), CustomerId = customer.Id, LeadId = lead.Id, OwnerId = lead.OwnerId, Amount = input.Amount, Probability = 10, Stage = "Qualification", Status = "Open", ExpectedCloseDate = input.ExpectedCloseDate!.Value.Date, Source = lead.Source, Notes = lead.Notes }; if (opp.Name.Length > 120) opp.Name = opp.Name[..120]; db.Opportunities.Add(opp); }
        lead.Status = "Converted"; lead.ConvertedCustomerId = customer.Id; lead.ConvertedDate = DateTime.UtcNow;
        try { await audit.Write("Convert", "Lead", id, after: new { customerId = customer.Id, opportunityId = opp?.Id }); await transaction.CommitAsync(); }
        catch (DbUpdateException) { throw new DomainException("The lead was already converted or the customer conflicts with existing data. Reload and review.", 409); }
        return (customer.Id, opp?.Id);
    }
}
