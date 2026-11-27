using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace AcxiomCRM.Data;

public class DesignTimeFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection") ?? "Data Source=App_Data/acxiomcrm.db;Foreign Keys=True").Options, new HttpContextAccessor());
}
