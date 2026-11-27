using System.ComponentModel.DataAnnotations;
namespace AcxiomCRM.Models;

public class Lead : ICrmRecord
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
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(16)] public string Phone { get; set; } = "";
    [MaxLength(150)] public string CompanyName { get; set; } = "";
    [MaxLength(60)] public string Source { get; set; } = "";
    [MaxLength(20)] public string Priority { get; set; } = "Medium";
    public decimal ExpectedValue { get; set; }
    public string? ConvertedCustomerId { get; set; }
    public Customer? ConvertedCustomer { get; set; }
    public DateTime? ConvertedDate { get; set; }
}
