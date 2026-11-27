# Setup, deployment and operations

## Local setup

Install .NET 10 SDK on Windows, macOS or Linux. No Node.js, SQL Server, Redis, paid API or cloud account is needed. The launch scripts prompt for a password without echoing it, set Development mode and run the web project. They enable polling file watching because some sandboxed macOS environments block native filesystem watchers. Application data is stored in `src/AcxiomCRM/App_Data/acxiomcrm.db` and Identity Data Protection keys in `App_Data/keys`.

The first successful launch applies both committed migrations: InitialCreate and ProtectAuditLog. Demo data includes six users, twelve customers, twenty-four leads, eighteen opportunities, ten follow-ups and ten activities. Two seeded overdue follow-ups are historical demonstration data; normal new follow-ups cannot bypass the date rule. Seed data is disabled in production and cannot be enabled there.

## Configuration reference

| Setting / environment variable | Default / purpose |
|---|---|
| ConnectionStrings__DefaultConnection | SQLite data-source path; use an absolute path in production |
| Crm__TimeZone | Asia/Kolkata; business-day rules and displayed date |
| Crm__Currency | INR; monetary display label |
| Crm__AllowRegistration | false in base configuration, true in Development |
| Security__PasswordLength | 10; minimum password length |
| Security__MaxFailedAttempts | 5 |
| Security__LockoutMinutes | 15 |
| Security__CookieMinutes | 60 |
| Seed__Demo | false in base configuration, true in Development |
| Seed__DemoPassword | Initial demo password; required only for empty Development/Testing database |
| Seed__AdminEmail / Seed__AdminPassword | Optional first production Admin bootstrap credentials |
| Database__AutoMigrate | false in base configuration, true in Development |
| AllowedHosts | localhost;127.0.0.1 by default; set production hostnames |
| ASPNETCORE_ENVIRONMENT | Production for deployment |

Passwords are passed through environment variables or a deployment secret facility, never committed to appsettings. Stronger Identity password settings are configurable server-side; the included UI describes the default ten-character minimum. Keep the help text in sync if raising it.

## Migrations and database paths

Use an absolute path to avoid creating different databases from different working directories:

```bash
# From the solution root; use an absolute deployment path in practice.
dotnet tool restore
mkdir -p src/AcxiomCRM/App_Data
export ConnectionStrings__DefaultConnection="Data Source=$PWD/src/AcxiomCRM/App_Data/acxiomcrm.db;Foreign Keys=True"
dotnet ef database update --project src/AcxiomCRM
```

Create new schema changes with `dotnet ef migrations add NAME --project src/AcxiomCRM`. Review generated SQL and back up data first. The audit trigger migration is a database object outside EF's modeled entity shape; preserve/recreate its triggers if a later SQLite migration rebuilds AuditLogs. Do not use EnsureCreated in place of migrations.

## Production publishing

```bash
dotnet publish src/AcxiomCRM -c Release -o publish
```

Run from the publish directory with a production SQLite path, production AllowedHosts and HTTPS configured. Apply migrations before serving requests, or deliberately enable Database__AutoMigrate for a single first deployment and turn it off afterward. Set initial Admin credentials through your deployment secret facility, start once to bootstrap, then remove those seed secrets. Keep public registration disabled unless the deployment explicitly wants it.

Production enables HSTS, HTTPS redirection and Secure/HttpOnly/SameSite=Strict cookies. Configure Kestrel with a trusted TLS certificate, or terminate TLS at a correctly configured trusted reverse proxy. The supplied container configuration uses **direct Kestrel TLS**; it does not blindly trust arbitrary forwarded headers. If adding a proxy, configure explicit trusted proxy addresses and ForwardedHeaders middleware before HTTPS/authentication.

## Docker option

`Dockerfile` builds the ASP.NET Core application and runs it as the non-root `app` user. `compose.yaml` mounts a persistent data volume and a read-only certificate directory. Configure these variables using your deployment environment/secret mechanism:

- TLS_CERT_DIRECTORY: absolute directory containing `tls.pfx`, readable by the container user.
- TLS_CERT_PASSWORD: certificate password.
- CRM_ALLOWED_HOSTS: actual hostname, optionally semicolon-separated.
- CRM_ADMIN_EMAIL and CRM_ADMIN_PASSWORD: first-run administrator bootstrap only.
- AUTO_MIGRATE=true for the first single-instance deployment, then false.

Run `docker compose up --build -d`, open your configured HTTPS host on port 8443, verify the Admin login, then remove bootstrap secrets. The volume retains the database and key ring. Docker and a production TLS environment were not available for execution during this project's local verification; configuration is provided for the user to deploy and validate.

## Backup and restore

Back up both the database and the Data Protection key ring. For a simple offline backup, stop the application gracefully, copy the database (including WAL/SHM if still present) and keys directory into access-restricted storage, then restart. For online backups, use SQLite's backup API or an approved database backup tool; do not copy a changing database file alone. Test restoration in an isolated environment before relying on backups.

The key ring contains sensitive cryptographic material. Restrict filesystem/volume access to the application identity and deployment operator. Configure deployment-specific key encryption (certificate, OS protection or managed key service) when required. Do not commit or ship key-ring XML files. Password hashes and personal CRM data also require protected backups.

## Monitoring and scale

Request exceptions are logged with a trace identifier and users receive a generic error. Sensitive EF parameter logging and request-body logging are not enabled. Authentication and business events are in the audit log. Track recurring authentication failures, application exceptions, storage capacity and backup freshness.

SQLite and the in-memory authentication rate limiter are appropriate for a single-instance demonstration/small deployment. Reporting currently materializes authorized result sets before grouping/export. For larger workloads, use SQL Server/PostgreSQL, database-side aggregates, export row limits/background jobs, shared rate limiting and explicit team identifiers rather than editable text names. These limitations are documented rather than presented as verified enterprise scaling.

## Troubleshooting

- SDK not found: install .NET 10 SDK or set DOTNET_BIN to its executable.
- Startup stalls in a restricted macOS environment: set DOTNET_USE_POLLING_FILE_WATCHER=1; the supplied scripts already do this.
- Password rejected: include upper/lowercase, a digit, a symbol, and at least ten characters.
- Seed password changed but login still fails: existing accounts are preserved. Use an Admin reset.
- No users in owner list: assign an active user the SalesExecutive role and the correct Team.
- Related-record error: choose a record owned by the selected salesperson.
- CSRF 400: retain the cookie and fetch a fresh request token after login.
- 409 conflict: resolve duplicate contact, follow the allowed status sequence, or reload the latest version.
- Database missing: check working directory, absolute connection string and applied migrations.
- Locked account: wait for lockout expiry or use Admin → Users → Unlock.
