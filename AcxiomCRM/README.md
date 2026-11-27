# AcxiomCRM

A complete, role-based CRM built for the **AcxiomCRM Complete Project Assignment**. The application follows the mandatory ASP.NET Core requirements in sections 17.4, 17.9, 17.12, and 17.19 of the supplied PDF.

## Start here

1. Install the **.NET 10 SDK**: https://dotnet.microsoft.com/download/dotnet/10.0
2. Extract this project and open a terminal in the `AcxiomCRM` folder.
3. Run one of these launchers:

```bash
# macOS / Linux
bash scripts/start.sh
```

```powershell
# Windows PowerShell
.\scripts\start.ps1
```

4. Choose a strong demo password when prompted. The application applies its EF Core migrations and creates synthetic demonstration data on the first successful run.
5. Open **http://localhost:5180** and sign in using one of the accounts below and the password you chose.

| Account | Primary role | Scope |
|---|---|---|
| admin@acxiomcrm.local | Admin | All records, users, audit, reports |
| manager@acxiomcrm.local | Manager | North sales team |
| south.manager@acxiomcrm.local | Manager | South sales team |
| sales@acxiomcrm.local | SalesExecutive | Sam Rivera's records |
| north.sales@acxiomcrm.local | SalesExecutive | Casey Patel's records |
| south.sales@acxiomcrm.local | SalesExecutive | Morgan Chen's records |

The first-run password must have **10 or more characters, uppercase, lowercase, a number, and a symbol**. Existing users and passwords are preserved when the app restarts; changing the seed environment variable does not reset an account. Use Admin → Users → Reset password for an existing user. The project does not contain hard-coded application account passwords. The fixed credential in the automated tests applies only to their disposable test database.

If using an IDE, open `AcxiomCRM.sln`, choose the web project, and set `Seed__DemoPassword` as a local environment variable for its first run. The application uses port 5180 in `launchSettings.json`.

## What is included

- ASP.NET Core MVC and strongly typed Razor forms, organized Controllers / Models / Data / Services / ViewModels / Views.
- ASP.NET Core Identity registration, login, logout, password changes, admin resets, account lockout, deactivation and session revocation.
- Admin, Manager, and SalesExecutive roles with server-side ownership and team filtering.
- Customers, leads, opportunities, follow-ups and activities: create, list, details, edit, soft-delete, search, filters, sorting and pagination.
- Atomic qualified-lead conversion into a customer and optional opportunity.
- Explicit lead, opportunity and follow-up status workflows, optimistic concurrency and related-record authorization.
- All eight mandatory dashboard cards, three locally served Chart.js charts, pending/overdue follow-ups and role-specific administration statistics.
- Customer, lead, follow-up, opportunity, pipeline, sales/conversion, user-activity and audit reports with CSV export.
- Audit snapshots, authentication events, password/role/security events, database triggers preventing audit updates/deletes, and scoped record history.
- Full REST resources for customers, leads, opportunities, follow-ups and activities; authentication, lead conversion, reports and dashboard endpoints.
- OpenAPI 3.0 specification, EF Core migrations, SQL schema, synthetic seed data, Docker configuration and CI workflow.
- 73 integration test cases against ASP.NET Core TestServer and a real temporary SQLite database.

## Technology and configured project rules

| Area | Implementation |
|---|---|
| Runtime | .NET 10; verified with SDK 10.0.404 |
| Web / authentication | ASP.NET Core MVC + Identity 10.0.15 |
| Data | Entity Framework Core SQLite 10.0.15, migrations and relational constraints |
| UI | Bootstrap, jQuery Validation, Razor unobtrusive validation; assets served locally |
| Charts | Chart.js 4.5.1 |
| Currency / calendar | INR and Asia/Kolkata, configurable in `appsettings.json` |
| Phone format | E.164-style: `+` followed by 8-15 digits, first digit nonzero |
| Amount limits | Opportunity 0.01-1,000,000,000,000; lead expected value 0-1,000,000,000,000; maximum two decimal places |
| Security defaults | 10-character complex passwords; 5 failures → 15-minute lockout; 60-minute sliding cookie |
| Roles | Exactly one primary role; public registration always creates SalesExecutive in Unassigned team |
| Archive policy | Soft-delete, retained audit history, no hard delete through the application |

The first architecture section of the assignment is technology-independent. Its later mandatory section explicitly requires ASP.NET Core Identity and EF Core, so this implementation uses those technologies. SQLite is a documented project database choice; SQL Server was not mandated.

## Documentation

- [Project report](docs/PROJECT-REPORT.pdf): detailed functional and technical project narrative.
- [Requirement matrix](docs/REQUIREMENTS.md): PDF sections mapped to implementation and verification.
- [Architecture and ER diagram](docs/ARCHITECTURE.md): layer responsibilities, trust boundaries, schema and key workflows.
- [API guide](docs/API.md) and [OpenAPI JSON](docs/openapi.json): authentication, request examples, models and responses.
- [User and evaluator guide](docs/USER-GUIDE.md): role-based walkthrough and all fourteen final acceptance scenarios.
- [Deployment guide](docs/DEPLOYMENT.md): environment settings, HTTPS, migrations, containers, backup and operational limits.
- [Test report](docs/TEST-REPORT.md): exact automated result, browser checks and checks not performed.
- [Database schema](docs/schema.sql): SQL generated from the committed EF Core migrations.

## Developer commands

Run commands from the solution folder:

```bash
dotnet restore AcxiomCRM.sln
dotnet build AcxiomCRM.sln -c Release
dotnet test AcxiomCRM.sln -c Release
# On macOS, if native file watching stalls in a restricted environment:
DOTNET_USE_POLLING_FILE_WATCHER=1 dotnet test AcxiomCRM.sln -c Release

dotnet tool restore
# Run after creating src/AcxiomCRM/App_Data if it does not exist:
dotnet ef database update --project src/AcxiomCRM --connection "Data Source=src/AcxiomCRM/App_Data/acxiomcrm.db;Foreign Keys=True"
dotnet publish src/AcxiomCRM -c Release -o publish
```

`dotnet ef database update` resolves the default database path against the command's current working directory. Set `ConnectionStrings__DefaultConnection` to an absolute SQLite path when running EF tools outside the web project's folder, or run the EF command from that folder with `--project .`. The launcher uses the web project's content root automatically.

## Files and data

Source code is in `src/AcxiomCRM/`. Tests are in `tests/AcxiomCRM.Tests/`. Normal local runtime data is generated in the web project's `App_Data/` and is intentionally excluded from the distributable archive. Demo data is synthetic. Tests create and clean up their own temporary database. No database, key-ring files, API credentials or build cache is required in the source archive.

## Scope boundaries

This is an implemented, locally verified coursework application with deployment configuration. It has not been deployed to an external host. Docker execution, a real TLS certificate deployment and CI execution require the corresponding environment and were not performed here. Follow-up reminders are in-app pending/overdue views; no external email/SMS delivery service is configured. CSV is the implemented report export format. The role permission matrix is fixed in code, while users, teams, roles, account activation, resets and unlocks are managed through the Admin UI.

For large deployments, move to a server database, introduce database-side reporting aggregation and bounded exports, protect the persistent key ring with deployment-specific encryption, and review multi-instance rate limiting. These are operational extensions, not hidden dependencies of the local assignment demonstration.
