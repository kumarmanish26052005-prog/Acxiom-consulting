# Requirements traceability

The supplied PDF contains a general specification (sections 1-16) followed by a mandatory assignment section (17). This project implements the mandatory stack and combines the requirements of both sections. References below refer to the supplied assignment, not a separate external checklist.

| PDF section | Requirement | Implementation (under src/AcxiomCRM unless stated) | Verification |
|---|---|---|---|
| 2, 4.1, 12 | Application shell, Bootstrap navigation, header, footer, role menus | Views/Shared/_Layout.cshtml; wwwroot/css/site.css | MVC render tests; browser review |
| 4.2, 17.2, 17.9 | Login, registration, logout and protected dashboard | AccountController; AuthService; Program.cs | Anonymous protection, registration, logout tests |
| 6, 17.4 | ASP.NET Core Identity; no custom password table | ApplicationUser; IdentityDbContext; AddIdentity | Identity hash verification test |
| 6.2, 17.9 | Password policy and controlled password changes/reset | Identity options; Account/Users controllers | Weak-password and reset tests |
| 6.3, 10.1 | Configurable lockout and authentication throttling | Identity lockout options; ASP.NET rate limiter | Five-failure lockout/unlock; rate-limit tests |
| 7, 17.10 | Admin, Manager, SalesExecutive authorization | AccessScope; Authorize; fallback policy | Sales/manager foreign-record and report tests |
| 4.3, 17.11 | Eight required dashboard KPIs, date periods and role scope | DashboardService; Views/Dashboard/Index | Dashboard card/API tests; browser |
| 17.12 | Chart.js lead status, pipeline and monthly sales | DashboardService; wwwroot/js/site.js | Three chart markup tests; visual review |
| 4.4, 17.3 | Customer fields and CRUD/details/history | Customer; CustomerInput; CustomersController | Customer API/MVC CRUD tests |
| 17.5 | Mandatory customer name/email/phone and unique email/phone | Input annotations; normalized service; unique indexes | Crafted invalid input; duplicate tests |
| 4.5, 17.6 | Lead fields, source, status, priority, expected value and owner | Lead; LeadInput; CrmService | Lead workflow and conversion tests |
| 4.5, 8, 17.2 | Qualified lead-to-customer/opportunity conversion | LeadConversionService; Leads/Convert view | Atomic success, repeat rejection, rollback tests |
| 4.8, 17.7 | Opportunity amount, probability, date, customer and stages | OpportunityInput; CrmService; DB constraints | Zero/negative amount, 101/-1 probability, past date, FK tests |
| 4.8, 11 | Weighted pipeline calculation and outcomes | DashboardService; ReportService; DTO projection | Opportunity workflow; dashboard/report tests |
| 4.6, 17.7 | Follow-up scheduling, dates, types, completion, rescheduling | FollowUpInput; CrmService; catalog transitions | Past-date and completion/activity tests |
| 4.6, 17.2 | Pending/upcoming/overdue reminders | FollowUps filters; dashboard pending list; header link | API filters; browser display |
| 17.2, 17.3 | Activity Management: call, meeting, email and task | Activity; ActivityInput; ActivitiesController | Activity create/update/archive test |
| 4.7, 17.2 | Users, exactly one role, teams, activation, reset and unlock | UsersController; Identity role services | Admin role/deactivation/reset/self-protection tests |
| 5.1, 17.8 | Required/email/phone/length/date/numeric client validation | Razor tag helpers; unobtrusive validation; site.js | Browser invalid customer submission; asset tests |
| 5.2, 17.8 | Server validation and foreign-key/owner checks | DataAnnotations; CrmService; AccessScope | Tampered payload and foreign-record tests |
| 17.9 | Anti-forgery on state-changing MVC and API requests | Global AutoValidateAntiForgeryToken; explicit MVC attributes | Missing-token login/create tests |
| 17.9 | EF Core parameterized queries; no user-input SQL concatenation | DbContext LINQ and SaveChanges | Source review; API integration exercises |
| 4.9, 17.16 | Security/business audit, actor/time/IP/before/after | AuditService; ApplicationDbContext | CRUD, password, role, login and secret-exclusion tests |
| 4.9 | Append-oriented audit with filtered admin UI | ProtectAuditLog migration; AuditController | EF and raw SQL audit-update rejection tests |
| 10, 17.14 | Mandatory customer, lead and opportunity APIs | Controllers/Api; DTO input/output projection | Authorized REST and response-code tests |
| 4.10, 10.1 | API models, errors, status codes and documentation | ProblemDetails; API.md; openapi.json | HTTP status assertions; schema validation |
| 4.11, 11 | All eight reports, scope, sorting, paging and export | ReportService; Reports MVC/API | Report authorization/export tests; browser |
| 12, 17.13 | Required search/filter fields; list sorting/pagination | CrmService.Filter; Crm/Index; shared pager | Search/filter/page tests |
| 17.3 | All six mandatory business tables and fields | Models; column mapping; InitialCreate; schema.sql | Migrations executed against SQLite |
| 17.17 | Structured Controllers/Models/Data/Services/ViewModels/Views | Solution directory organization | Build and source review |
| 14, 15 | Production HTTPS, safe cookies, external secrets, deployment settings | Program.cs; Dockerfile; compose.yaml; DEPLOYMENT.md | Source/configuration review; deployment not executed |
| 13, 17.19 | Final acceptance scenarios 1-14 | AcceptanceTests; USER-GUIDE.md | 73 passing integration cases plus browser checks |

## Explicit interpretation of configurable requirements

- Database: SQLite via EF Core. The assignment does not mandate SQL Server.
- Phone: E.164-style `+` and 8-15 digits. The PDF gives Indian mobile as an example, not a fixed mandatory rule.
- Public registration: enabled for the Development demonstration; always SalesExecutive with no role-selection field. Production defaults to disabled.
- Manager scope: same Team as the manager; no unrestricted user-security or audit-log administration.
- Activity module: included because the mandatory module tree requires it even though the earlier module table omits a dedicated Activity module.
- Deletion: implemented as soft archive, with dependency checks and retained audit history. This satisfies the permitted delete/deactivate behavior.
- Export: CSV is implemented for every report. PDF/Excel report exports are not promised by the assignment.
- Reminders: upcoming/overdue in-app views and header access. No external email/SMS service is implied.
- Roles: fixed Admin/Manager/SalesExecutive permission model. Admin assigns exactly one primary role and manages teams/account state.
- Active opportunity rules: amount must be positive for all opportunities; active expected close dates cannot be in the past. Won/Lost probability is normalized.
- New follow-ups: Planned and today-or-later. Seed-only historical examples demonstrate overdue handling; regular clients cannot create them.
- API authentication: Identity cookies plus CSRF, with no second bearer-token store. The CSRF token exchange is isolated to its dedicated endpoint.
- Deployment: ready-to-configure HTTPS/container files are included; no external publication or production hosting is claimed.

## Where to inspect first

Program.cs → ApplicationDbContext → AccessScope → CrmService → LeadConversionService → Account/Users controllers → ReportService → AcceptanceTests. This sequence shows the security boundaries and business behavior before the UI.
