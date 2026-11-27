using AcxiomCRM.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace AcxiomCRM.ViewModels;

public class ListQuery
{
    public string? Q { get; set; }
    public string? Status { get; set; }
    public string? Stage { get; set; }
    public string? Owner { get; set; }
    public string? Type { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? Period { get; set; }
    public bool Overdue { get; set; }
    public string Sort { get; set; } = "created"; public string Dir { get; set; } = "desc";
    public int Page { get; set; } = 1; public int PageSize { get; set; } = 10;
}
public record PageResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize) { public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize)); }
public class ListPage
{
    public string Kind { get; set; } = ""; public string Title { get; set; } = "";
    public required PageResult<ICrmRecord> Data { get; set; }
    public required ListQuery Query { get; set; }
    public List<SelectListItem> Owners { get; set; } = [];
    public string[] Statuses { get; set; } = [];
    public DateTime Today { get; set; }
}
public class EditPage
{
    public string Kind { get; set; } = ""; public string? Id { get; set; }
    public required RecordInput Input { get; set; }
    public List<SelectListItem> Owners { get; set; } = [];
    public List<SelectListItem> Customers { get; set; } = [];
    public List<SelectListItem> Leads { get; set; } = [];
    public List<SelectListItem> Opportunities { get; set; } = [];
    public DateTime Today { get; set; }
}
public class DetailPage
{
    public string Kind { get; set; } = "";
    public required ICrmRecord Record { get; set; }
    public Dictionary<string, object?> Fields { get; set; } = [];
    public List<AuditLog> History { get; set; } = [];
    public List<FollowUp> FollowUps { get; set; } = [];
    public List<Activity> Activities { get; set; } = [];
}
public record Metric(string Label, string Value, string Hint);
public record ChartSeries(string[] Labels, decimal[] Values);
public class DashboardPage
{
    public List<Metric> Metrics { get; set; } = [];
    public required ChartSeries LeadStatus { get; set; }
    public required ChartSeries Pipeline { get; set; }
    public required ChartSeries MonthlySales { get; set; }
    public List<FollowUp> Upcoming { get; set; } = [];
    public List<Opportunity> TopOpportunities { get; set; } = [];
    public List<Activity> RecentActivities { get; set; } = [];
    public ListQuery Query { get; set; } = new();
    public decimal WeightedPipeline { get; set; }
    public int Overdue { get; set; }
    public string Scope { get; set; } = "";
    public DateTime Today { get; set; }
    public int? ActiveUsers { get; set; }
    public int? FailedLogins { get; set; }
}
public record UserRow(string Id, string FullName, string Email, string Role, string Team, bool IsActive, bool IsLockedOut, int FailedAttempts);
public class ReportPage
{
    public string Report { get; set; } = "pipeline";
    public string Title { get; set; } = "";
    public string[] Columns { get; set; } = [];
    public required PageResult<string[]> Data { get; set; }
    public required ListQuery Query { get; set; }
    public List<SelectListItem> Owners { get; set; } = [];
}
