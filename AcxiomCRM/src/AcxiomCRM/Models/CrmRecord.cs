namespace AcxiomCRM.Models;

public interface ICrmRecord
{
    string Id { get; set; }
    string Code { get; set; }
    string Name { get; set; }
    string OwnerId { get; set; }
    ApplicationUser? Owner { get; set; }
    string Status { get; set; }
    string Notes { get; set; }
    DateTime CreatedDate { get; set; }
    DateTime ModifiedDate { get; set; }
    string CreatedBy { get; set; }
    bool IsDeleted { get; set; }
    string Version { get; set; }
}
