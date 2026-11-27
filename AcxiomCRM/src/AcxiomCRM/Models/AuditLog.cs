using System.ComponentModel.DataAnnotations;
namespace AcxiomCRM.Models;

public class AuditLog
{
    public long AuditLogId { get; set; }
    public string? UserId { get; set; }
    [MaxLength(254)] public string UserName { get; set; } = "System";
    [MaxLength(50)] public string Action { get; set; } = "";
    [MaxLength(50)] public string EntityName { get; set; } = "";
    [MaxLength(100)] public string RecordId { get; set; } = "";
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    [MaxLength(64)] public string IpAddress { get; set; } = "";
    [MaxLength(20)] public string Result { get; set; } = "Success";
}
