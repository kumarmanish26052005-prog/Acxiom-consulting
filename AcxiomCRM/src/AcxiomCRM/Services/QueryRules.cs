using AcxiomCRM.ViewModels;
namespace AcxiomCRM.Services;

public static class QueryRules
{
    public static void Validate(ListQuery q)
    {
        if (q.From > q.To) throw new DomainException("Start date must be before or equal to end date.");
        if (q.From?.Year > 9998 || q.To?.Year > 9998) throw new DomainException("Select a date before year 9999.");
        if (q.Q?.Length > 200 || q.Owner?.Length > 100 || q.Status?.Length > 50 || q.Type?.Length > 50 || q.Stage?.Length > 50) throw new DomainException("A filter exceeds its maximum allowed length.");
    }
}
