using AcxiomCRM.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
namespace AcxiomCRM.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IHttpContextAccessor accessor) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        Configure<Customer>(b, "Customer", "CustomerName"); Configure<Lead>(b, "Lead", "LeadName");
        Configure<Opportunity>(b, "Opportunity", "OpportunityName"); Configure<FollowUp>(b, "FollowUp", "Subject"); Configure<Activity>(b, "Activity", "Subject");
        b.Entity<Customer>().HasIndex(x => x.Email).IsUnique(); b.Entity<Customer>().HasIndex(x => x.Phone).IsUnique();
        b.Entity<Customer>().Property(x => x.Email).UseCollation("NOCASE");
        b.Entity<Opportunity>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Opportunity>().HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Lead>().HasOne(x => x.ConvertedCustomer).WithMany().HasForeignKey(x => x.ConvertedCustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Opportunity>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Lead>().Property(x => x.ExpectedValue).HasPrecision(18, 2);
        b.Entity<Opportunity>().HasIndex(x => new { x.Stage, x.ExpectedCloseDate });
        b.Entity<FollowUp>().HasIndex(x => new { x.Status, x.FollowUpDate });
        b.Entity<FollowUp>().Property(x => x.Notes).HasColumnName("Remarks");
        b.Entity<Activity>().Property(x => x.Notes).HasColumnName("Description");
        b.Entity<AuditLog>().HasIndex(x => new { x.EntityName, x.CreatedDate }); b.Entity<AuditLog>().HasIndex(x => x.UserId);
        b.Entity<Opportunity>().ToTable(t => t.HasCheckConstraint("CK_Opportunity_AmountProbability", "Amount > 0 AND Probability >= 0 AND Probability <= 100"));
        b.Entity<Lead>().ToTable(t => t.HasCheckConstraint("CK_Lead_Value", "ExpectedValue >= 0"));
        b.Entity<FollowUp>().ToTable(t => t.HasCheckConstraint("CK_FollowUp_Relation", "(CustomerId IS NOT NULL) + (LeadId IS NOT NULL) + (OpportunityId IS NOT NULL) = 1"));
        b.Entity<Activity>().ToTable(t => t.HasCheckConstraint("CK_Activity_Relation", "(CustomerId IS NOT NULL) + (LeadId IS NOT NULL) + (OpportunityId IS NOT NULL) = 1"));
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()).Where(f => f.DeclaringEntityType.ClrType == typeof(FollowUp) || f.DeclaringEntityType.ClrType == typeof(Activity))) fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
    static void Configure<T>(ModelBuilder b, string table, string name) where T : class, ICrmRecord
    {
        var e = b.Entity<T>(); e.ToTable(table); e.HasKey(x => x.Id); e.Property(x => x.Id).HasColumnName(table + "Id");
        e.Property(x => x.Name).HasColumnName(name); e.Property(x => x.Code).HasColumnName(table + "Code"); e.Property(x => x.OwnerId).HasColumnName("AssignedTo");
        e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.Code).IsUnique(); e.HasIndex(x => new { x.OwnerId, x.IsDeleted }); e.HasIndex(x => x.CreatedDate);
        e.HasQueryFilter(x => !x.IsDeleted);
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        PrepareAudit(); return base.SaveChangesAsync(cancellationToken);
    }
    public override int SaveChanges() { PrepareAudit(); return base.SaveChanges(); }
    void PrepareAudit()
    {
        ChangeTracker.DetectChanges();
        if (ChangeTracker.Entries<AuditLog>().Any(e => e.State is EntityState.Modified or EntityState.Deleted)) throw new InvalidOperationException("Audit records are append-only.");
        var actor = accessor.HttpContext?.User;
        foreach (var e in ChangeTracker.Entries().Where(e => e.Entity is ICrmRecord && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList())
        {
            var row = (ICrmRecord)e.Entity; var added = e.State == EntityState.Added;
            var old = added ? null : e.Properties.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
            row.ModifiedDate = DateTime.UtcNow; row.Version = Guid.NewGuid().ToString("N");
            if (added) { row.CreatedBy = actor?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system"; }
            var action = added ? "Create" : row.IsDeleted ? "Delete" : "Update";
            if (!added && !row.IsDeleted && e.Property("Status").IsModified) action = "StatusChange";
            if (row is FollowUp && !added && e.Property("FollowUpDate").IsModified) action = "Reschedule";
            AuditLogs.Add(new AuditLog { UserId = actor?.FindFirstValue(ClaimTypes.NameIdentifier), UserName = actor?.Identity?.Name ?? "System", EntityName = e.Entity.GetType().Name, Action = action, RecordId = row.Id, OldValue = old == null ? null : JsonSerializer.Serialize(old), NewValue = JsonSerializer.Serialize(e.Properties.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue)), IpAddress = accessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "" });
        }
    }
}
