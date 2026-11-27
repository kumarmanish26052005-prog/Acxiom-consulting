# Security and validation design

## Validation is layered

Razor emits DataAnnotations as unobtrusive client rules. jQuery Validation shows inline messages before submission. Additional client rules cover dynamic active-opportunity/follow-up dates, two-decimal currency precision and exactly-one related parent. Native field types and limits complement the unobtrusive rules. Optional text inputs remain optional, and explicitly Required attributes define the actual required fields.

The server binds only input DTOs, checks ModelState, and repeats validation inside CrmService. It trims input, normalizes emails, validates references, checks the allowed status transition, confirms owner access, and rejects duplicates before persistence. SQLite adds unique indexes, foreign keys, check constraints and concurrency comparisons. Bypassing JavaScript or sending crafted JSON cannot bypass server rules.

## Field policy

| Field | Server / client rule |
|---|---|
| Name | Required, 2-120 characters after service normalization |
| User full name | Required, maximum 100 characters |
| Customer/lead email | Required, valid email, maximum 254 characters |
| Phone | Required, `+` plus 8-15 digits, nonzero first digit, maximum 16 characters |
| Company | Optional, maximum 150 characters |
| Address | Optional, maximum 500 characters |
| City/state | Optional, maximum 80 characters |
| Notes/description/remarks | Optional, maximum 4,000 characters |
| Lead expected value | 0-1,000,000,000,000, maximum two decimals |
| Opportunity amount | 0.01-1,000,000,000,000, maximum two decimals |
| Probability | Integer 0-100; Won/Lost normalized to 100/0 |
| Expected close | Required; today or later for active stages |
| New/planned follow-up date | Required; today or later |
| Status/source/type/role | Configured allow-list; arbitrary values rejected |
| Related record | Valid in-scope foreign key, same owner; exactly one parent for follow-up/activity |
| Version | Current value required on update/archive |

## Authentication and session controls

ASP.NET Core Identity owns all password hashing, policy, reset-token generation, role membership and failed-attempt counters. The application never hashes passwords itself and never creates a parallel password table. A generic failure message covers invalid, inactive and locked accounts. Login failures and successes are audited without credentials.

Default lockout is five failures for fifteen minutes, with controlled Admin unlock. Authentication-sensitive routes share a fixed-window per-IP limiter of twenty attempts per minute. Account activation and security stamps are validated on every authenticated request. Cookies are HttpOnly and SameSite=Strict, and Secure is required in Production. HTTPS redirection and HSTS are enabled in Production.

## Authorization and request protection

The fallback authorization policy protects CRM endpoints. Role attributes restrict Users and Audit. Every service query applies AccessScope before loading data, including charts and reports. Sales cannot expand scope by supplying another owner ID. Manager scope is limited to the same Team. Related records are checked on writes, which prevents assigning a private customer to a foreign salesperson's opportunity.

All unsafe MVC verbs pass anti-forgery validation, including login/register. Cookie-authenticated API writes also require the X-CSRF-TOKEN header. No state change is performed through GET. EF Core translates predicates to parameterized SQL. Raw SQL is limited to fixed, reviewed migrations and test assertions.

Razor encodes record content. The Content Security Policy allows only same-origin scripts and form actions; there are no user-supplied script fragments or unsafe HTML renderings. The only Html.Raw in the dashboard renders JSON serialized with the default safe encoder. CSV cells that begin with formula markers are neutralized before export.

## Audit protection and accountability

Business changes produce before/after scalar snapshots in the same SaveChanges transaction. User security events explicitly serialize safe account metadata instead of Identity objects. Audit records include actor ID/name, UTC time, action, module, record ID, result and available remote IP. Audit UI/API report access is Admin-only. Authorized CRM users may view the history of a record they can currently access.

Application-level modification/deletion of audit records throws. Database triggers also reject UPDATE and DELETE, verified by integration tests. This is append-only application/database enforcement, not cryptographic tamper evidence against an administrator with full filesystem/database control. Backups, key protection and deployment access control remain operational responsibilities.

## Error and secret handling

Invalid models receive field-level errors; business conflicts receive clear messages and appropriate status codes. Unexpected errors return a generic message/trace ID. Password hashes, tokens and security stamps are excluded from response DTOs and audit snapshots. Passwords are supplied through local input/environment/secret storage, not committed configuration. Seed secrets are only used to initialize missing users and never reset existing accounts.

## Verified versus deployment-dependent

Authentication, hashing, lockout, role boundaries, anti-forgery, server validation, workflow rules, audit protection and API results were exercised locally. Production TLS, certificate access, key-ring encryption, remote backups, CI and Docker startup require the deployment environment and are documented rather than represented as locally executed.
