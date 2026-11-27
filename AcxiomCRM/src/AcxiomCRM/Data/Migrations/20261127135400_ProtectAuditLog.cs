using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace AcxiomCRM.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261127135400_ProtectAuditLog")]
public class ProtectAuditLog : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("CREATE TRIGGER AuditLog_NoUpdate BEFORE UPDATE ON AuditLogs BEGIN SELECT RAISE(ABORT, 'Audit records are append-only.'); END;");
        migrationBuilder.Sql("CREATE TRIGGER AuditLog_NoDelete BEFORE DELETE ON AuditLogs BEGIN SELECT RAISE(ABORT, 'Audit records are append-only.'); END;");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS AuditLog_NoUpdate;"); migrationBuilder.Sql("DROP TRIGGER IF EXISTS AuditLog_NoDelete;");
    }
}
