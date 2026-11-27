namespace AcxiomCRM.Services;

public static class CrmCatalog
{
    public static string Plural(string kind) => kind switch { "Opportunity" => "Opportunities", "Activity" => "Activities", "FollowUp" => "FollowUps", _ => kind + "s" };
    public static string Label(string kind) => kind switch { "Opportunity" => "Opportunities", "Activity" => "Activities", "FollowUp" => "Follow-ups", _ => kind + "s" };
    public static string[] Statuses(string kind) => kind switch
    {
        "Customer" => ["Active", "Inactive"],
        "Lead" => ["New", "Contacted", "Qualified", "Unqualified", "Converted", "Lost"],
        "Opportunity" => ["Open", "Won", "Lost"],
        "FollowUp" => ["Planned", "Completed", "Missed", "Cancelled"],
        "Activity" => ["Planned", "Completed", "Cancelled"],
        _ => []
    };
    public static readonly string[] Stages = ["Qualification", "Proposal", "Negotiation", "Won", "Lost"];
    public static readonly Dictionary<string, string[]> LeadTransitions = new() { ["New"] = ["Contacted", "Lost", "Unqualified"], ["Contacted"] = ["Qualified", "Lost", "Unqualified"], ["Qualified"] = ["Contacted", "Lost", "Unqualified"], ["Unqualified"] = ["New"], ["Lost"] = ["New"], ["Converted"] = [] };
    public static readonly Dictionary<string, string[]> OpportunityTransitions = new() { ["Qualification"] = ["Proposal", "Lost"], ["Proposal"] = ["Qualification", "Negotiation", "Lost"], ["Negotiation"] = ["Proposal", "Won", "Lost"], ["Won"] = [], ["Lost"] = [] };
    public static void Transition(Dictionary<string, string[]> rules, string before, string after, string field)
    {
        if (before != after && (!rules.TryGetValue(before, out var next) || !next.Contains(after))) throw new DomainException($"Cannot change {field.ToLowerInvariant()} from {before} to {after}. Follow the configured workflow.", 409, field);
    }
}
