namespace AcxiomCRM.Services;

public class BusinessClock(IConfiguration config, TimeProvider time)
{
    public DateTime Today => TimeZoneInfo.ConvertTime(time.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(config["Crm:TimeZone"] ?? "UTC")).Date;
    public string Currency => config["Crm:Currency"] ?? "INR";
}
