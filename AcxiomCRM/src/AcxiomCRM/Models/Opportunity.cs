using System.ComponentModel.DataAnnotations;
namespace AcxiomCRM.Models;

public class Opportunity : ICrmRecord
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
    public string CustomerId { get; set; } = "";
    public Customer? Customer { get; set; }
    public string? LeadId { get; set; }
    public Lead? Lead { get; set; }
    [MaxLength(20)] public string Stage { get; set; } = "Qualification";
    public decimal Amount { get; set; }
    public int Probability { get; set; }
    public DateTime ExpectedCloseDate { get; set; } = DateTime.Today;
    public DateTime? ClosedDate { get; set; }
    [MaxLength(60)] public string Source { get; set; } = "";
}
