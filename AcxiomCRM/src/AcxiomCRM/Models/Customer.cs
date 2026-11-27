using System.ComponentModel.DataAnnotations;
namespace AcxiomCRM.Models;

public class Customer : ICrmRecord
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
    [Required, MaxLength(254)] public string Email { get; set; } = "";
    [Required, MaxLength(16)] public string Phone { get; set; } = "";
    [MaxLength(150)] public string CompanyName { get; set; } = "";
    [MaxLength(500)] public string Address { get; set; } = "";
    [MaxLength(80)] public string City { get; set; } = "";
    [MaxLength(80)] public string State { get; set; } = "";
}
