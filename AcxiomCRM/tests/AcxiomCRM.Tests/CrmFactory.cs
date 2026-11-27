using AcxiomCRM.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System.Net;
namespace AcxiomCRM.Tests;

public class CrmFactory : WebApplicationFactory<Program>
{
    public const string Password = "OnlyForTests!938";
    readonly string database = Path.Combine(Path.GetTempPath(), "acxiom-tests-" + Guid.NewGuid().ToString("N") + ".db");
    static int clientSequence;
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["Seed:Demo"] = "true", ["Seed:DemoPassword"] = Password, ["Database:AutoMigrate"] = "true", ["Crm:AllowRegistration"] = "true", ["AllowedHosts"] = "*", ["Logging:LogLevel:Default"] = "Error" }));
        builder.ConfigureTestServices(s => { s.RemoveAll<DbContextOptions<ApplicationDbContext>>(); s.AddDbContext<ApplicationDbContext>(o => o.UseSqlite("Data Source=" + database + ";Foreign Keys=True")); s.AddSingleton<IStartupFilter, TestClientAddress>(); });
    }
    public HttpClient NewClient() { var c = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); c.DefaultRequestHeaders.Add("X-Test-Client", IPAddress.Parse("10.1." + (Interlocked.Increment(ref clientSequence) / 250) + "." + (clientSequence % 250 + 1)).ToString()); return c; }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) { foreach (var suffix in new[] { "", "-shm", "-wal" }) try { File.Delete(database + suffix); } catch (IOException) { } } }
    // Give each test client a distinct connection address without changing production rate-limit rules.
    class TestClientAddress : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app => { app.Use(async (context, go) => { if (IPAddress.TryParse(context.Request.Headers["X-Test-Client"], out var ip)) context.Connection.RemoteIpAddress = ip; await go(); }); next(app); };
    }
}
