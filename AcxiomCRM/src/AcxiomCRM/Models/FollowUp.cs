using System.ComponentModel.DataAnnotations;
namespace AcxiomCRM.Models;

public class FollowUp : ICrmRecord
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Required, MaxLength(24)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [Required] public string OwnerId { get; set; } = "";
    public ApplicationUser? Owner { get; set; }
    [Required, MaxLength(30)] public string Status { get; set; } = "";
    [MaxLength(4000)] public string Notes { get; set; } = "";
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "";
    public bool IsDeleted { get; set; }
    [ConcurrencyCheck, MaxLength(32)] public string Version { get; set; } = Guid.NewGuid().ToString("N");
    public string? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string? LeadId { get; set; }
    public Lead? Lead { get; set; }
    public string? OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }
    public DateTime FollowUpDate { get; set; } = DateTime.Today;
    [MaxLength(20)] public string FollowUpType { get; set; } = "Call";
    public DateTime? CompletedDate { get; set; }
}
