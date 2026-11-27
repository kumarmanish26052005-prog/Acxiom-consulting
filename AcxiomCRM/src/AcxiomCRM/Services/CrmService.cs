using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
namespace AcxiomCRM.Services;

public class CrmService<T, TInput>(ApplicationDbContext db, AccessScope scope, BusinessClock clock, IServiceProvider provider) where T : class, ICrmRecord, new() where TInput : RecordInput, new()
{
    public IQueryable<T> Query() => scope.Apply(db.Set<T>()).Include(x => x.Owner);
    public async Task<T> Find(string id) => await Query().FirstOrDefaultAsync(x => x.Id == id) ?? throw new DomainException("The record was not found or is outside your access scope.", 404);
    public IQueryable<T> Filter(ListQuery q)
    {
        QueryRules.Validate(q);
        IQueryable<T> data = Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var s = q.Q.Trim().ToLower();
            if (typeof(T) == typeof(Customer) || typeof(T) == typeof(Lead)) data = data.Where(x => x.Name.ToLower().Contains(s) || EF.Property<string>(x, "Email").ToLower().Contains(s) || EF.Property<string>(x, "Phone").Contains(s) || EF.Property<string>(x, "CompanyName").ToLower().Contains(s));
            else if (typeof(T) == typeof(Opportunity)) data = data.Where(x => x.Name.ToLower().Contains(s) || EF.Property<Customer>(x, "Customer").Name.ToLower().Contains(s));
            else data = data.Where(x => x.Name.ToLower().Contains(s) || (EF.Property<Customer?>(x, "Customer") != null && EF.Property<Customer>(x, "Customer").Name.ToLower().Contains(s)) || (EF.Property<Lead?>(x, "Lead") != null && EF.Property<Lead>(x, "Lead").Name.ToLower().Contains(s)));
        }
        if (!string.IsNullOrEmpty(q.Status)) data = data.Where(x => x.Status == q.Status);
        if (!string.IsNullOrEmpty(q.Owner)) data = data.Where(x => x.OwnerId == q.Owner);
        if (typeof(T) == typeof(Opportunity) && !string.IsNullOrEmpty(q.Stage)) data = data.Where(x => EF.Property<string>(x, "Stage") == q.Stage);
        if ((typeof(T) == typeof(Activity) || typeof(T) == typeof(FollowUp)) && !string.IsNullOrEmpty(q.Type)) data = data.Where(x => EF.Property<string>(x, typeof(T) == typeof(Activity) ? "ActivityType" : "FollowUpType") == q.Type);
        string date = typeof(T) == typeof(FollowUp) ? "FollowUpDate" : typeof(T) == typeof(Activity) ? "ActivityDate" : "CreatedDate";
        if (q.From.HasValue) data = data.Where(x => EF.Property<DateTime>(x, date) >= q.From.Value.Date);
        if (q.To.HasValue) { var end = q.To.Value.Date.AddDays(1); data = data.Where(x => EF.Property<DateTime>(x, date) < end); }
        if (q.Overdue && typeof(T) == typeof(FollowUp)) data = data.Where(x => x.Status == "Planned" && EF.Property<DateTime>(x, "FollowUpDate") < clock.Today);
        var descending = q.Dir != "asc";
        data = q.Sort switch
        {
            "name" => descending ? data.OrderByDescending(x => x.Name) : data.OrderBy(x => x.Name),
            "status" => descending ? data.OrderByDescending(x => x.Status) : data.OrderBy(x => x.Status),
            "date" => descending ? data.OrderByDescending(x => EF.Property<DateTime>(x, date)) : data.OrderBy(x => EF.Property<DateTime>(x, date)),
            _ => descending ? data.OrderByDescending(x => x.CreatedDate) : data.OrderBy(x => x.CreatedDate)
        };
        return ((IOrderedQueryable<T>)data).ThenBy(x => x.Id);
    }
    public async Task<PageResult<T>> List(ListQuery q)
    {
        q.PageSize = Math.Clamp(q.PageSize, 1, 100); q.Page = Math.Max(1, q.Page);
        var data = Filter(q); var total = await data.CountAsync(); q.Page = Math.Min(q.Page, Math.Max(1, (int)Math.Ceiling(total / (double)q.PageSize)));
        return new(await data.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(), total, q.Page, q.PageSize);
    }
    public TInput Input(T entity)
    {
        var input = new TInput(); foreach (var p in typeof(TInput).GetProperties()) { var source = typeof(T).GetProperty(p.Name); if (source != null) p.SetValue(input, source.GetValue(entity)); }
        return input;
    }
    public Dictionary<string, object?> Dto(T e)
    {
        // Whitelisted request properties + explicitly public metadata. Never serialize EF/Identity navigation objects.
        var dto = typeof(TInput).GetProperties().ToDictionary(p => p.Name, p => p.GetValue(Input(e)));
        dto["Id"] = e.Id; dto["Code"] = e.Code; dto["Status"] = e.Status; dto["OwnerName"] = e.Owner?.FullName; dto["CreatedDate"] = e.CreatedDate; dto["ModifiedDate"] = e.ModifiedDate;
        if (e is Lead lead) { dto["ConvertedCustomerId"] = lead.ConvertedCustomerId; dto["ConvertedDate"] = lead.ConvertedDate; }
        if (e is Opportunity opp) { dto["WeightedAmount"] = decimal.Round(opp.Amount * opp.Probability / 100m, 2); dto["ClosedDate"] = opp.ClosedDate; }
        if (e is FollowUp follow) { dto["CompletedDate"] = follow.CompletedDate; dto["IsOverdue"] = follow.Status == "Planned" && follow.FollowUpDate < clock.Today; }
        return dto;
    }
    public async Task<T> Save(TInput input, string? id = null)
    {
        foreach (var p in typeof(TInput).GetProperties().Where(p => p.PropertyType == typeof(string)))
        {
            if (p.GetValue(input) is string value) p.SetValue(input, value.Trim());
            else if (p.Name is not ("Version" or "LeadId" or "CustomerId" or "OpportunityId")) p.SetValue(input, "");
        }
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input, provider, null), errors, true)) throw new DomainException(errors[0].ErrorMessage ?? "Invalid input.", 400, errors[0].MemberNames.FirstOrDefault() ?? "");
        if (string.IsNullOrWhiteSpace(input.Name)) throw new DomainException("Name is required.", 400, "Name");
        await scope.ValidateOwner(input.OwnerId);
        var row = id == null ? new T() : await Find(id);
        if (id != null && (string.IsNullOrEmpty(input.Version) || row.Version != input.Version)) throw new DomainException("This record changed after you opened it. Reload and try again.", 409);
        if (id != null && row.OwnerId != input.OwnerId && await HasDependents(row)) throw new DomainException("This record has linked CRM records. Keep its current owner or remove/relink its dependent records before reassignment.", 409, "OwnerId");
        if (input is CustomerInput customer)
        {
            customer.Email = customer.Email.ToLowerInvariant();
            if (await db.Customers.IgnoreQueryFilters().AnyAsync(x => x.Id != row.Id && (x.Email == customer.Email || x.Phone == customer.Phone))) throw new DomainException("A customer with this email or phone already exists, including archived customers.", 409, "Email");
        }
        if (input is LeadInput lead)
        {
            lead.Email = lead.Email.ToLowerInvariant();
            if (id == null && lead.Status != "New") throw new DomainException("New leads must start in New status.", 400, "Status");
            if (id != null) { if (row.Status == "Converted") throw new DomainException("Converted leads are read-only. Edit the linked customer or opportunity.", 409); CrmCatalog.Transition(CrmCatalog.LeadTransitions, row.Status, lead.Status, "Status"); }
            if (decimal.Round(lead.ExpectedValue, 2) != lead.ExpectedValue) throw new DomainException("Expected value must have at most two decimal places.", 400, "ExpectedValue");
        }
        if (input is OpportunityInput opp)
        {
            await scope.ValidateRelated<Customer>(opp.CustomerId, input.OwnerId); await scope.ValidateRelated<Lead>(opp.LeadId, input.OwnerId);
            if (id == null && opp.Stage != "Qualification") throw new DomainException("New opportunities must start in Qualification.", 400, "Stage");
            if (id != null) CrmCatalog.Transition(CrmCatalog.OpportunityTransitions, ((Opportunity)(object)row).Stage, opp.Stage, "Stage");
        }
        if (input is RelatedInput related)
        {
            if (new[] { related.CustomerId, related.LeadId, related.OpportunityId }.Count(x => !string.IsNullOrWhiteSpace(x)) != 1) throw new DomainException("Select exactly one related customer, lead, or opportunity.", 400, "CustomerId");
            related.CustomerId = string.IsNullOrEmpty(related.CustomerId) ? null : related.CustomerId; related.LeadId = string.IsNullOrEmpty(related.LeadId) ? null : related.LeadId; related.OpportunityId = string.IsNullOrEmpty(related.OpportunityId) ? null : related.OpportunityId;
            await scope.ValidateRelated<Customer>(related.CustomerId, input.OwnerId); await scope.ValidateRelated<Lead>(related.LeadId, input.OwnerId); await scope.ValidateRelated<Opportunity>(related.OpportunityId, input.OwnerId);
        }
        if (input is FollowUpInput follow)
        {
            if (id == null && (follow.FollowUpDate?.Date < clock.Today || follow.Status != "Planned")) throw new DomainException("New follow-ups must be Planned and dated today or later.", 400, "FollowUpDate");
            if (id != null && row.Status != follow.Status)
            {
                var allowed = row.Status switch { "Planned" => new[] { "Completed", "Missed", "Cancelled" }, "Missed" => new[] { "Planned", "Cancelled" }, _ => Array.Empty<string>() };
                if (!allowed.Contains(follow.Status)) throw new DomainException("This follow-up status transition is not allowed.", 409, "Status");
            }
        }
        var previousStatus = row.Status;
        foreach (var p in typeof(TInput).GetProperties().Where(p => p.Name != "Version"))
        {
            var target = typeof(T).GetProperty(p.Name); if (target != null) target.SetValue(row, p.GetValue(input));
        }
        if (row is Opportunity opportunity)
        {
            opportunity.Status = opportunity.Stage is "Won" or "Lost" ? opportunity.Stage : "Open";
            opportunity.Probability = opportunity.Stage == "Won" ? 100 : opportunity.Stage == "Lost" ? 0 : opportunity.Probability;
            if (opportunity.Status != "Open" && opportunity.ClosedDate == null) opportunity.ClosedDate = DateTime.UtcNow;
        }
        if (row is FollowUp f && f.Status == "Completed" && previousStatus != "Completed")
        {
            f.CompletedDate = DateTime.UtcNow;
            db.Activities.Add(new Activity { Name = f.Name, Code = "ACT-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), OwnerId = f.OwnerId, Status = "Completed", ActivityType = f.FollowUpType, ActivityDate = clock.Today, CustomerId = f.CustomerId, LeadId = f.LeadId, OpportunityId = f.OpportunityId, Notes = "Completed follow-up: " + f.Notes });
        }
        if (id == null) { row.Code = typeof(T).Name[..3].ToUpperInvariant() + "-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(); db.Set<T>().Add(row); }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("Another user changed this record. Reload and try again.", 409); }
        catch (DbUpdateException) { throw new DomainException("The record conflicts with existing data or a related record. Review the fields and try again.", 409); }
        return row;
    }
    async Task<bool> HasDependents(T row)
    {
        if (row is Customer) return await db.Opportunities.AnyAsync(x => x.CustomerId == row.Id) || await db.FollowUps.AnyAsync(x => x.CustomerId == row.Id) || await db.Activities.AnyAsync(x => x.CustomerId == row.Id) || await db.Leads.AnyAsync(x => x.ConvertedCustomerId == row.Id);
        if (row is Lead) return await db.Opportunities.AnyAsync(x => x.LeadId == row.Id) || await db.FollowUps.AnyAsync(x => x.LeadId == row.Id) || await db.Activities.AnyAsync(x => x.LeadId == row.Id);
        if (row is Opportunity) return await db.FollowUps.AnyAsync(x => x.OpportunityId == row.Id) || await db.Activities.AnyAsync(x => x.OpportunityId == row.Id);
        return false;
    }
    public async Task Delete(string id, string? version)
    {
        var row = await Find(id);
        if (string.IsNullOrEmpty(version) || row.Version != version) throw new DomainException("This record changed. Reload before deleting.", 409);
        if (row is Lead && row.Status == "Converted") throw new DomainException("Converted leads are retained as conversion history.", 409);
        if (await HasDependents(row)) throw new DomainException("This record has linked CRM records. Archive or relink them first.", 409);
        row.IsDeleted = true;
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { throw new DomainException("Another user changed this record. Reload and try again.", 409); }
    }
}
