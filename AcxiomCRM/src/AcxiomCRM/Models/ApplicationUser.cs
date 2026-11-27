using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
namespace AcxiomCRM.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)] public string FullName { get; set; } = "";
    [MaxLength(50)] public string Team { get; set; } = "Unassigned";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
public static class Roles
{
    public const string Admin = "Admin", Manager = "Manager", Sales = "SalesExecutive";
    public static readonly string[] All = [Admin, Manager, Sales];
}
