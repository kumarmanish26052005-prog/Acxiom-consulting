using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
namespace AcxiomCRM.Services;

public class ReportService(ApplicationDbContext db, AccessScope scope, DashboardService dashboard, BusinessClock clock,
 CrmService<Customer, CustomerInput> customers, CrmService<Lead, LeadInput> leads, CrmService<Opportunity, OpportunityInput> opportunities, CrmService<FollowUp, FollowUpInput> follows)
{
    public static readonly Dictionary<string, string> Reports = new() { ["customers"] = "Customer report", ["leads"] = "Lead report", ["followups"] = "Follow-up report", ["opportunities"] = "Opportunity report", ["pipeline"] = "Sales pipeline", ["conversion"] = "Sales & conversion", ["activity"] = "User activity", ["audit"] = "Audit report" };
    public async Task<ReportPage> Build(string report, ListQuery q, bool export = false)
    {
        if (!Reports.ContainsKey(report)) throw new DomainException("Report not found.", 404);
        if (report == "audit" && !scope.IsAdmin) throw new DomainException("Only administrators can view audit reports.", 403);
        if (report == "activity" && !scope.IsAdmin && !scope.IsManager) throw new DomainException("User activity reports require a manager or administrator.", 403);
        dashboard.Dates(q); string[] columns = []; List<string[]> rows = [];
        string Money(decimal n) => n.ToString("0.00", CultureInfo.InvariantCulture);
        if (report == "customers")
        {
            columns = ["Code", "Customer", "Company", "Email", "Phone", "Status", "Owner", "Created"];
            rows = (await customers.Filter(q).ToListAsync()).Select(x => new[] { x.Code, x.Name, x.CompanyName, x.Email, x.Phone, x.Status, x.Owner?.FullName ?? "", x.CreatedDate.ToString("yyyy-MM-dd") }).ToList();
        }
        if (report == "leads")
        {
            columns = ["Code", "Lead", "Source", "Status", "Priority", "Expected value", "Owner", "Converted on", "Customer ID"];
            rows = (await leads.Filter(q).ToListAsync()).Select(x => new[] { x.Code, x.Name, x.Source, x.Status, x.Priority, Money(x.ExpectedValue), x.Owner?.FullName ?? "", x.ConvertedDate?.ToString("yyyy-MM-dd") ?? "", x.ConvertedCustomerId ?? "" }).ToList();
        }
        if (report == "followups")
        {
            columns = ["Subject", "Date", "Type", "Status", "Overdue", "Owner"];
            rows = (await follows.Filter(q).ToListAsync()).Select(x => new[] { x.Name, x.FollowUpDate.ToString("yyyy-MM-dd"), x.FollowUpType, x.Status, x.Status == "Planned" && x.FollowUpDate.Date < clock.Today ? "Yes" : "No", x.Owner?.FullName ?? "" }).ToList();
        }
        if (report == "opportunities")
        {
            columns = ["Opportunity", "Stage", "Status", "Amount", "Probability %", "Weighted amount", "Expected close", "Owner"];
            rows = (await opportunities.Filter(q).ToListAsync()).Select(x => new[] { x.Name, x.Stage, x.Status, Money(x.Amount), x.Probability.ToString(), Money(x.Amount * x.Probability / 100m), x.ExpectedCloseDate.ToString("yyyy-MM-dd"), x.Owner?.FullName ?? "" }).ToList();
        }
        if (report == "pipeline")
        {
            columns = ["Stage", "Owner", "Deals", "Amount", "Weighted amount"];
            rows = (await opportunities.Filter(q).Where(x => x.Status == "Open").ToListAsync()).GroupBy(x => new { x.Stage, x.OwnerId, Owner = x.Owner!.FullName }).Select(g => new[] { g.Key.Stage, g.Key.Owner, g.Count().ToString(), Money(g.Sum(x => x.Amount)), Money(g.Sum(x => x.Amount * x.Probability / 100m)) }).ToList();
        }
        if (report == "conversion")
        {
            columns = ["Metric", "Value"];
            var l = await leads.Filter(q).ToListAsync(); var o = await opportunities.Filter(q).ToListAsync(); var converted = l.Count(x => x.Status == "Converted"); var won = o.Count(x => x.Status == "Won"); var lost = o.Count(x => x.Status == "Lost");
            rows = [["Total leads", l.Count.ToString()], ["Converted leads", converted.ToString()], ["Unconverted leads", (l.Count - converted).ToString()], ["Lead conversion rate", (l.Count == 0 ? 0 : converted * 100m / l.Count).ToString("0.00") + "%"], ["Won opportunities", won.ToString()], ["Lost opportunities", lost.ToString()], ["Win rate (closed deals)", (won + lost == 0 ? 0 : won * 100m / (won + lost)).ToString("0.00") + "%"], ["Won revenue", Money(o.Where(x => x.Status == "Won").Sum(x => x.Amount))]];
        }
        if (report is "activity" or "audit")
        {
            var a = db.AuditLogs.AsNoTracking().AsQueryable();
            if (!scope.IsAdmin) a = a.Where(x => db.Users.Any(u => u.Id == x.UserId && db.Users.Where(me => me.Id == scope.UserId).Select(me => me.Team).Contains(u.Team)));
            if (q.From.HasValue) a = a.Where(x => x.CreatedDate >= q.From.Value.Date); if (q.To.HasValue) { var end = q.To.Value.Date.AddDays(1); a = a.Where(x => x.CreatedDate < end); }
            if (!string.IsNullOrEmpty(q.Owner)) a = a.Where(x => x.UserId == q.Owner);
            if (!string.IsNullOrEmpty(q.Type)) a = a.Where(x => x.EntityName == q.Type);
            if (!string.IsNullOrEmpty(q.Status)) a = a.Where(x => x.Action == q.Status);
            if (!string.IsNullOrEmpty(q.Q)) a = a.Where(x => x.UserName.Contains(q.Q) || x.RecordId.Contains(q.Q));
            var audit = await a.OrderByDescending(x => x.CreatedDate).ToListAsync();
            if (report == "audit")
            {
                columns = ["Time (UTC)", "User", "Module", "Action", "Record", "Result", "IP address"];
                rows = audit.Select(x => new[] { x.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss"), x.UserName, x.EntityName, x.Action, x.RecordId, x.Result, x.IpAddress }).ToList();
            }
            else { columns = ["User", "Module", "Action", "Count"]; rows = audit.GroupBy(x => new { x.UserId, x.UserName, x.EntityName, x.Action }).Select(g => new[] { g.Key.UserName, g.Key.EntityName, g.Key.Action, g.Count().ToString() }).ToList(); }
        }
        if (q.Sort == "name") rows = q.Dir == "desc" ? rows.OrderByDescending(x => x[0]).ToList() : rows.OrderBy(x => x[0]).ToList();
        var total = rows.Count; q.PageSize = Math.Clamp(q.PageSize, 1, 100); q.Page = Math.Clamp(q.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)q.PageSize)));
        return new ReportPage { Report = report, Title = Reports[report], Columns = columns, Query = q, Data = new(export ? rows : rows.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList(), total, q.Page, q.PageSize) };
    }
    public static byte[] Csv(ReportPage page)
    {
        string Cell(string s) { if (s.Length > 0 && "=+-@\t\r".Contains(s[0])) s = "'" + s; return "\"" + s.Replace("\"", "\"\"") + "\""; }
        var output = new StringBuilder(); output.AppendLine(string.Join(",", page.Columns.Select(Cell))); foreach (var row in page.Data.Items) output.AppendLine(string.Join(",", row.Select(Cell)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(output.ToString())).ToArray();
    }
}
