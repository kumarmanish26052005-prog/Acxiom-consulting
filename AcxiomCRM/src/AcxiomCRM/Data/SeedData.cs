using AcxiomCRM.Models;
using AcxiomCRM.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace AcxiomCRM.Data;

public static class SeedData
{
    public static async Task Initialize(IServiceProvider services, IConfiguration config, IHostEnvironment env)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>(); var users = services.GetRequiredService<UserManager<ApplicationUser>>(); var db = services.GetRequiredService<ApplicationDbContext>(); var clock = services.GetRequiredService<BusinessClock>();
        foreach (var role in Models.Roles.All) if (!await roles.RoleExistsAsync(role)) AuthService.Check(await roles.CreateAsync(new IdentityRole(role)));
        var demo = config.GetValue<bool>("Seed:Demo");
        if (demo && !(env.IsDevelopment() || env.IsEnvironment("Testing"))) throw new InvalidOperationException("Demo data may only be enabled in Development or Testing.");
        async Task<ApplicationUser> User(string email, string name, string role, string team, string password)
        {
            var found = await users.FindByEmailAsync(email); if (found != null) return found;
            var u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name, Team = team, LockoutEnabled = true };
            AuthService.Check(await users.CreateAsync(u, password)); AuthService.Check(await users.AddToRoleAsync(u, role)); return u;
        }
        if (!demo) { var email = config["Seed:AdminEmail"]; var pass = config["Seed:AdminPassword"]; if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(pass)) await User(email, "Administrator", Models.Roles.Admin, "Administration", pass); return; }
        if (await db.Users.AnyAsync()) return;
        var password = config["Seed:DemoPassword"];
        if (string.IsNullOrEmpty(password)) throw new InvalidOperationException("Set Seed__DemoPassword with a strong password or run scripts/start.sh. Demo passwords are never stored in source code.");
        await using var transaction = await db.Database.BeginTransactionAsync();
        await User("admin@acxiomcrm.local", "Alex Morgan", Models.Roles.Admin, "Administration", password);
        await User("manager@acxiomcrm.local", "Jordan Lee", Models.Roles.Manager, "North", password);
        await User("south.manager@acxiomcrm.local", "Taylor Shah", Models.Roles.Manager, "South", password);
        var sales = await User("sales@acxiomcrm.local", "Sam Rivera", Models.Roles.Sales, "North", password);
        var north = await User("north.sales@acxiomcrm.local", "Casey Patel", Models.Roles.Sales, "North", password);
        var south = await User("south.sales@acxiomcrm.local", "Morgan Chen", Models.Roles.Sales, "South", password);
        var owners = new[] { sales, north, south }; var companies = new[] { "Northstar Labs", "Meridian Studio", "Atlas Logistics", "Evergreen Foods", "Nimbus Systems", "Bluebird Retail", "Vertex Health", "Harbor Works", "Cedar & Co", "Orbit Learning", "Summit Energy", "Riverbend Hotels" };
        var customers = new List<Customer>();
        for (var i = 0; i < 12; i++) { var c = new Customer { Name = new[] { "Avery", "Riley", "Quinn", "Parker", "Jamie", "Drew", "Reese", "Blair", "Skyler", "Robin", "Kendall", "Sage" }[i] + " Williams", Code = $"CUS-{i + 1:0000}", CompanyName = companies[i], Email = $"contact{i + 1}@example.com", Phone = $"+91980000{i + 1:0000}", City = "New Delhi", State = "Delhi", Address = $"{i + 1} Business Avenue", OwnerId = owners[i % 3].Id, Status = "Active", Notes = "Synthetic demonstration customer. Replace with your own project data.", CreatedDate = clock.Today.AddDays(-60 + i * 3) }; customers.Add(c); db.Customers.Add(c); }
        for (var i = 0; i < 24; i++) db.Leads.Add(new Lead { Name = $"Prospect {i + 1:00}", Code = $"LEA-{i + 1:0000}", Email = $"prospect{i + 1}@example.com", Phone = $"+91970000{i + 1:0000}", CompanyName = companies[i % 12], OwnerId = owners[i % 3].Id, Source = new[] { "Website", "Referral", "Event", "Outbound" }[i % 4], Status = new[] { "New", "Contacted", "Qualified", "New", "Lost", "Unqualified" }[i % 6], Priority = new[] { "High", "Medium", "Low" }[i % 3], ExpectedValue = 25000 + i * 8500, Notes = "Synthetic lead for demonstrating the sales workflow.", CreatedDate = clock.Today.AddDays(-40 + i) });
        for (var i = 0; i < 18; i++) { var stage = CrmCatalog.Stages[i % 5]; var customer = customers[i % 12]; db.Opportunities.Add(new Opportunity { Name = companies[i % 12] + " · " + new[] { "Annual platform license", "Sales enablement", "Enterprise rollout" }[i % 3], Code = $"OPP-{i + 1:0000}", CustomerId = customer.Id, OwnerId = customer.OwnerId, Stage = stage, Status = stage is "Won" or "Lost" ? stage : "Open", Amount = 45000 + i * 17500, Probability = stage == "Won" ? 100 : stage == "Lost" ? 0 : new[] { 20, 45, 75 }[i % 3], ExpectedCloseDate = clock.Today.AddDays(7 + i * 3), ClosedDate = stage is "Won" or "Lost" ? clock.Today.AddMonths(-(i % 6)) : null, Source = "Referral", CreatedDate = clock.Today.AddMonths(-5).AddDays(i * 5), Notes = "Discuss scope, decision-makers, and implementation timeline." }); }
        for (var i = 0; i < 10; i++) { var customer = customers[i]; db.FollowUps.Add(new FollowUp { Name = new[] { "Review proposal with buyer", "Schedule discovery call", "Share implementation plan", "Confirm next steps", "Check contract feedback" }[i % 5], Code = $"FOL-{i + 1:0000}", CustomerId = customer.Id, OwnerId = customer.OwnerId, FollowUpDate = clock.Today.AddDays(i - 2), FollowUpType = new[] { "Call", "Meeting", "Email", "Task" }[i % 4], Status = i == 8 ? "Completed" : "Planned", CompletedDate = i == 8 ? DateTime.UtcNow : null, Notes = "Demonstration follow-up. Overdue examples are seeded historical records." }); db.Activities.Add(new Activity { Name = "Discovery conversation · " + companies[i], Code = $"ACT-{i + 1:0000}", CustomerId = customer.Id, OwnerId = customer.OwnerId, ActivityDate = clock.Today.AddDays(-i), ActivityType = new[] { "Call", "Meeting", "Email", "Task" }[i % 4], Status = "Completed", Notes = "Captured requirements, budget, and buying timeline." }); }
        await db.SaveChangesAsync(); await transaction.CommitAsync();
    }
}
