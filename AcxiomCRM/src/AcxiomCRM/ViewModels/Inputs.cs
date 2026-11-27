using System.ComponentModel.DataAnnotations;
using AcxiomCRM.Services;
namespace AcxiomCRM.ViewModels;

public abstract class RecordInput
{
    [Required, StringLength(120, MinimumLength = 2), Display(Name = "Name")] public string Name { get; set; } = "";
    [Required, Display(Name = "Assigned sales executive")] public string OwnerId { get; set; } = "";
    [StringLength(4000), Display(Name = "Notes")] public string Notes { get; set; } = "";
    public string? Version { get; set; }
}
public class CustomerInput : RecordInput
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, RegularExpression(@"^\+[1-9]\d{7,14}$", ErrorMessage = "Enter a valid phone number, including + and country code (8-15 digits)."), StringLength(16)] public string Phone { get; set; } = "";
    [StringLength(150), Display(Name = "Company")] public string CompanyName { get; set; } = "";
    [StringLength(500)] public string Address { get; set; } = "";
    [StringLength(80)] public string City { get; set; } = "";
    [StringLength(80)] public string State { get; set; } = "";
    [Required, RegularExpression("^(Active|Inactive)$")] public string Status { get; set; } = "Active";
}
public class LeadInput : RecordInput
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, RegularExpression(@"^\+[1-9]\d{7,14}$", ErrorMessage = "Enter a valid phone number, including + and country code (8-15 digits)."), StringLength(16)] public string Phone { get; set; } = "";
    [StringLength(150), Display(Name = "Company")] public string CompanyName { get; set; } = "";
    [Required, RegularExpression("^(Website|Referral|Event|Outbound|Partner|Other)$")] public string Source { get; set; } = "Website";
    [Required, RegularExpression("^(New|Contacted|Qualified|Unqualified|Converted|Lost)$")] public string Status { get; set; } = "New";
    [Required, RegularExpression("^(Low|Medium|High)$")] public string Priority { get; set; } = "Medium";
    [Range(typeof(decimal), "0", "1000000000000"), Display(Name = "Expected value")] public decimal ExpectedValue { get; set; }
}
public class OpportunityInput : RecordInput, IValidatableObject
{
    [Required, Display(Name = "Customer")] public string CustomerId { get; set; } = "";
    [Display(Name = "Source lead (optional)")] public string? LeadId { get; set; }
    [Required, RegularExpression("^(Qualification|Proposal|Negotiation|Won|Lost)$")] public string Stage { get; set; } = "Qualification";
    [Range(typeof(decimal), "0.01", "1000000000000", ErrorMessage = "Opportunity Amount must be greater than 0 and no more than 1,000,000,000,000.")] public decimal Amount { get; set; }
    [Range(0, 100, ErrorMessage = "Probability must be between 0 and 100.")] public int Probability { get; set; } = 10;
    [Required, DataType(DataType.Date), Display(Name = "Expected close date")] public DateTime? ExpectedCloseDate { get; set; }
    [StringLength(60)] public string Source { get; set; } = "";
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var clock = (BusinessClock)context.GetService(typeof(BusinessClock))!;
        if (Stage is not ("Won" or "Lost") && ExpectedCloseDate?.Date < clock.Today) yield return new("Expected Close Date cannot be in the past.", [nameof(ExpectedCloseDate)]);
        if (decimal.Round(Amount, 2) != Amount) yield return new("Amount must have at most two decimal places.", [nameof(Amount)]);
    }
}
public abstract class RelatedInput : RecordInput
{
    [Display(Name = "Related customer")] public string? CustomerId { get; set; }
    [Display(Name = "Related lead")] public string? LeadId { get; set; }
    [Display(Name = "Related opportunity")] public string? OpportunityId { get; set; }
}
public class FollowUpInput : RelatedInput, IValidatableObject
{
    [Required, DataType(DataType.Date), Display(Name = "Follow-up date")] public DateTime? FollowUpDate { get; set; }
    [Required, RegularExpression("^(Call|Meeting|Email|Task)$"), Display(Name = "Follow-up type")] public string FollowUpType { get; set; } = "Call";
    [Required, RegularExpression("^(Planned|Completed|Missed|Cancelled)$")] public string Status { get; set; } = "Planned";
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var clock = (BusinessClock)context.GetService(typeof(BusinessClock))!;
        if (Status == "Planned" && FollowUpDate?.Date < clock.Today) yield return new("Follow-up date cannot be earlier than today.", [nameof(FollowUpDate)]);
    }
}
public class ActivityInput : RelatedInput
{
    [Required, DataType(DataType.Date), Display(Name = "Activity date")] public DateTime? ActivityDate { get; set; }
    [Required, RegularExpression("^(Call|Meeting|Email|Task)$"), Display(Name = "Activity type")] public string ActivityType { get; set; } = "Call";
    [Required, RegularExpression("^(Planned|Completed|Cancelled)$")] public string Status { get; set; } = "Completed";
}
public class ConvertLeadInput
{
    [Required] public string Version { get; set; } = "";
    public bool CreateOpportunity { get; set; } = true;
    [Range(typeof(decimal), "0.01", "1000000000000")] public decimal Amount { get; set; } = 1000;
    [DataType(DataType.Date)] public DateTime? ExpectedCloseDate { get; set; }
}
public class LoginInput
{
    [Required, StringLength(254), Display(Name = "Username or email")] public string UserName { get; set; } = "";
    [Required, DataType(DataType.Password), StringLength(128)] public string Password { get; set; } = "";
    [Display(Name = "Remember me")] public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public class RegisterInput
{
    [Required, StringLength(100, MinimumLength = 2), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 10), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Compare(nameof(Password)), DataType(DataType.Password), Display(Name = "Confirm password")] public string ConfirmPassword { get; set; } = "";
}
public class UserInput
{
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, RegularExpression("^(Admin|Manager|SalesExecutive)$")] public string Role { get; set; } = "SalesExecutive";
    [Required, StringLength(50)] public string Team { get; set; } = "Unassigned";
    [Display(Name = "Active account")] public bool IsActive { get; set; } = true;
    [DataType(DataType.Password), StringLength(128)] public string? Password { get; set; }
    public string? ConcurrencyStamp { get; set; }
}
public class ChangePasswordInput
{
    [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 10), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [Compare(nameof(NewPassword)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
