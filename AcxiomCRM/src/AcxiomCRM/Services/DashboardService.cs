using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace AcxiomCRM.Services;

public class DashboardService(ApplicationDbContext db, AccessScope scope, BusinessClock clock)
{
    public void Dates(ListQuery q)
    {
        if (q.Period == "today") { q.From = clock.Today; q.To = clock.Today; }
        if (q.Period == "week") { q.From = clock.Today.AddDays(-((7 + (int)clock.Today.DayOfWeek - 1) % 7)); q.To = q.From.Value.AddDays(6); }
        if (q.Period == "month") { q.From = new(clock.Today.Year, clock.Today.Month, 1); q.To = q.From.Value.AddMonths(1).AddDays(-1); }
        QueryRules.Validate(q);
    }
    public async Task<DashboardPage> Get(ListQuery q)
    {
        Dates(q);
        IQueryable<T> Filter<T>(IQueryable<T> data) where T : class, ICrmRecord
        {
            data = scope.Apply(data); if (q.From.HasValue) data = data.Where(x => x.CreatedDate >= q.From.Value.Date);
            if (q.To.HasValue) { var end = q.To.Value.Date.AddDays(1); data = data.Where(x => x.CreatedDate < end); }
            return data.AsNoTracking();
        }
        var customers = await Filter(db.Customers).CountAsync(); var leads = await Filter(db.Leads).ToListAsync(); var opps = await Filter(db.Opportunities).Include(x => x.Owner).ToListAsync();
        var followQuery = scope.Apply(db.FollowUps).AsNoTracking().Where(x => x.Status == "Planned");
        var pipeline = opps.Where(x => x.Status == "Open").ToList();
        var months = Enumerable.Range(0, 6).Select(i => new DateTime(clock.Today.Year, clock.Today.Month, 1).AddMonths(i - 5)).ToArray();
        var model = new DashboardPage
        {
            Query = q,
            Today = clock.Today,
            Scope = scope.IsAdmin ? "Organization overview" : scope.IsManager ? "Your team at a glance" : "Your sales workspace",
            Metrics = [new("Total customers", customers.ToString(), "Relationships in scope"), new("Total leads", leads.Count.ToString(), "All lead stages"), new("Open leads", leads.Count(x => x.Status is not ("Lost" or "Converted" or "Unqualified")).ToString(), "Ready for the next step"), new("Total opportunities", opps.Count.ToString(), "Across your pipeline"), new("Open opportunities", pipeline.Count.ToString(), "Active deals"), new("Won opportunities", opps.Count(x => x.Status == "Won").ToString(), "Successfully closed"), new("Lost opportunities", opps.Count(x => x.Status == "Lost").ToString(), "Closed without a sale"), new("Total pipeline", pipeline.Sum(x => x.Amount).ToString("N0"), clock.Currency + " · Open opportunities")],
            WeightedPipeline = pipeline.Sum(x => x.Amount * x.Probability / 100m),
            LeadStatus = new(CrmCatalog.Statuses("Lead"), CrmCatalog.Statuses("Lead").Select(s => (decimal)leads.Count(x => x.Status == s)).ToArray()),
            Pipeline = new(CrmCatalog.Stages, CrmCatalog.Stages.Select(s => opps.Where(x => x.Stage == s).Sum(x => x.Amount)).ToArray()),
            MonthlySales = new(months.Select(d => d.ToString("MMM yyyy")).ToArray(), months.Select(d => opps.Where(x => x.Status == "Won" && x.ClosedDate >= d && x.ClosedDate < d.AddMonths(1)).Sum(x => x.Amount)).ToArray()),
            Upcoming = await followQuery.Include(x => x.Owner).OrderBy(x => x.FollowUpDate).Take(5).ToListAsync(),
            Overdue = await followQuery.CountAsync(x => x.FollowUpDate < clock.Today),
            TopOpportunities = pipeline.OrderByDescending(x => x.Amount).Take(5).ToList(),
            RecentActivities = await scope.Apply(db.Activities).AsNoTracking().OrderByDescending(x => x.ActivityDate).Take(5).ToListAsync()
        };
        if (scope.IsAdmin) { model.ActiveUsers = await db.Users.CountAsync(x => x.IsActive); model.FailedLogins = await db.AuditLogs.CountAsync(x => x.EntityName == "Authentication" && x.Result == "Failure" && x.CreatedDate >= clock.Today); }
        return model;
    }
}
