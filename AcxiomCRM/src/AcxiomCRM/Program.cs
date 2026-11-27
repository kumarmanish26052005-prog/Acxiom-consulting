using System.Text.Json;
using System.Threading.RateLimiting;
using AcxiomCRM.Data;
using AcxiomCRM.Models;
using AcxiomCRM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
var builder = WebApplication.CreateBuilder(args);
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
builder.Services.AddHttpContextAccessor(); builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.User.RequireUniqueEmail = true; o.Password.RequiredLength = builder.Configuration.GetValue("Security:PasswordLength", 10);
    o.Password.RequireDigit = true; o.Password.RequireLowercase = true; o.Password.RequireUppercase = true; o.Password.RequireNonAlphanumeric = true;
    o.Lockout.AllowedForNewUsers = true; o.Lockout.MaxFailedAccessAttempts = builder.Configuration.GetValue("Security:MaxFailedAttempts", 5); o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(builder.Configuration.GetValue("Security:LockoutMinutes", 15));
}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "AcxiomCRM.Session"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing") ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.LoginPath = "/Account/Login"; o.AccessDeniedPath = "/Account/AccessDenied"; o.ExpireTimeSpan = TimeSpan.FromMinutes(builder.Configuration.GetValue("Security:CookieMinutes", 60)); o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = context => { if (context.Request.Path.StartsWithSegments("/api")) { context.Response.StatusCode = 401; return Task.CompletedTask; } context.Response.Redirect(context.RedirectUri); return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = context => { if (context.Request.Path.StartsWithSegments("/api")) { context.Response.StatusCode = 403; return Task.CompletedTask; } context.Response.Redirect(context.RedirectUri); return Task.CompletedTask; };
    o.Events.OnValidatePrincipal = async context => { await SecurityStampValidator.ValidatePrincipalAsync(context); if (context.Principal?.Identity?.IsAuthenticated == true) { var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>(); var user = await users.GetUserAsync(context.Principal); if (user == null || !user.IsActive) { context.RejectPrincipal(); await context.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>().SignOutAsync(); } } };
});
builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddAntiforgery(o => { o.HeaderName = "X-CSRF-TOKEN"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Strict; o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing") ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always; });
builder.Services.AddControllersWithViews(o => { o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true; o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); o.Filters.Add<QueryValidationFilter>(); }).AddJsonOptions(o => { o.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase; });
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys"))).SetApplicationName("AcxiomCRM");
builder.Services.AddRateLimiter(o => { o.RejectionStatusCode = 429; o.AddPolicy("authentication", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })); });
builder.Services.AddScoped<AccessScope>(); builder.Services.AddScoped<BusinessClock>(); builder.Services.AddScoped<AuditService>(); builder.Services.AddScoped<AuthService>(); builder.Services.AddScoped(typeof(CrmService<,>)); builder.Services.AddScoped<LeadConversionService>(); builder.Services.AddScoped<DashboardService>(); builder.Services.AddScoped<ReportService>();
var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff"; context.Response.Headers["X-Frame-Options"] = "DENY"; context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    context.Response.Headers["Cache-Control"] = "no-store";
    try { await next(); }
    catch (DomainException e) { context.Response.StatusCode = e.Status; if (context.Request.Path.StartsWithSegments("/api")) await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = e.Status, Title = e.Message, Extensions = { ["field"] = e.Field } }); else { context.Response.ContentType = "text/html"; await context.Response.WriteAsync("<!doctype html><html lang='en'><meta name='viewport' content='width=device-width'><link rel='stylesheet' href='/css/site.css'><main class='error-page'><h1>We couldn't complete that request</h1><p>" + System.Net.WebUtility.HtmlEncode(e.Message) + "</p><a href='/Dashboard'>Return to dashboard</a></main></html>"); } }
    catch (Exception e) { app.Logger.LogError(e, "Unhandled request error {TraceId}", context.TraceIdentifier); context.Response.StatusCode = 500; if (context.Request.Path.StartsWithSegments("/api")) await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = 500, Title = "An unexpected error occurred. Please try again.", Extensions = { ["traceId"] = context.TraceIdentifier } }); else await context.Response.WriteAsync("An unexpected error occurred. Please try again or contact your administrator. Reference: " + context.TraceIdentifier); }
});
if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing")) { app.UseHsts(); app.UseHttpsRedirection(); }
app.UseStaticFiles();
app.UseStatusCodePages(async c => { if (c.HttpContext.Request.Path.StartsWithSegments("/api")) await c.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails { Status = c.HttpContext.Response.StatusCode, Title = c.HttpContext.Response.StatusCode switch { 400 => "The request is invalid or its anti-forgery token is missing or expired.", 401 => "Authentication is required.", 403 => "You do not have permission to perform this action.", 404 => "Resource not found.", 429 => "Too many requests. Try again later.", _ => "The request could not be completed." } }); });
app.UseRouting(); app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Dashboard}/{action=Index}/{id?}"); app.MapControllers();
await using (var startup = app.Services.CreateAsyncScope())
{
    var db = startup.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (app.Configuration.GetValue<bool>("Database:AutoMigrate")) await db.Database.MigrateAsync();
    await SeedData.Initialize(startup.ServiceProvider, app.Configuration, app.Environment);
}
app.Run();
public partial class Program { }
