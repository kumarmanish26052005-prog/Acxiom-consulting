# Verification report

## Recorded outcome

On **27 November 2026**, the Release integration suite completed with **73 passed, 0 failed, 0 skipped**. The test runner reported approximately six seconds for the tests, excluding build/restore. The solution compiled successfully with zero compiler warnings/errors in the verified build. `dotnet publish -c Release` produced a runnable publish directory, which was also used for the final browser check.

Environment: macOS ARM64, .NET SDK 10.0.404, ASP.NET Core/EF Core 10.0.15, SQLite, and xUnit with Microsoft.AspNetCore.Mvc.Testing. Tests use the actual MVC/API pipeline, Identity hashing/cookies, anti-forgery, committed migrations and a temporary relational database. They do not replace authentication with a fake principal or database with EF's nonrelational in-memory provider. Distinct test-client connection IPs isolate the real rate-limit policy between cases.

## Automated coverage

| Category | Verified behavior |
|---|---|
| Anonymous access | Six protected API resources return 401; MVC pages redirect to login |
| Authentication | Login succeeds; logout rejects subsequent API access; registration cannot choose Admin |
| Passwords | Identity stores a hash, verifies the test password, and rejects weak registration passwords |
| Lockout and throttling | Five failures lock an account; Admin unlock works; the 21st per-IP authentication request is throttled |
| CSRF | Missing anti-forgery token blocks public login and authenticated mutation |
| Customer rules | Email/phone/name/status/length validation, normalized email uniqueness, phone uniqueness |
| MVC forms | Prefixed form binding, invalid-field messages, empty optional fields and successful save |
| Authorization | Foreign sales records cannot be read/modified/assigned/exported; Manager cannot see another team |
| Administration | Create user, role change, session revocation, deactivation, controlled password reset, self-demotion prevention |
| Opportunity rules | Zero/negative amount, out-of-range probability, past close date, invalid related record and illegal stage transition |
| Lead workflow | New → Contacted → Qualified conversion; repeated conversion rejection; duplicate conversion rollback; numeric range |
| Follow-up workflow | Past date rejected, multiple parents rejected, completion creates an activity |
| Activity module | Create/update/archive |
| Concurrency and history | Stale update rejected; archive removes active result; audit captures create/update/delete |
| Audit protection | DbContext and database trigger block updates; snapshots exclude credentials and Identity secrets |
| Reports | All eight reports respond; scope enforced; CSV formula prefix neutralization |
| Queries | Search, filters, sorting, page sizes, date parsing and invalid ranges |
| Dashboard/UI | Eight KPI definitions, three chart containers, all principal MVC pages/forms render |
| Browser assets | jQuery unobtrusive validation, Chart.js and application JS return 200 |

The case-by-case machine-readable record is `test-results.json`. Reproduce with `dotnet test AcxiomCRM.sln -c Release`; use `scripts/test.sh` on macOS/Linux.

## Additional validation

The OpenAPI document parsed successfully and all local schema references resolved: **17 paths and 13 schemas**. The SQL generated from EF migrations executed against an empty SQLite database and created **15 tables (including Identity/migration/internal tables) and 2 audit-protection triggers**. Source and bundled dependencies were reviewed for accidental inclusion of application passwords, databases, key rings and temporary build files before packaging.

Browser inspection covered sign-in, the dashboard's chart rendering, customer list/form navigation, invalid email/phone feedback and a successful customer workflow. The browser review caught and corrected the unobtrusive script path and the framework's implicit-required behavior for optional strings. The latter is now protected by an integration regression test. The published dashboard was checked at 1440, 768 and 390 CSS-pixel widths: eight metric cards and three sized chart canvases were present, document width matched viewport width at each size, and mobile navigation expanded correctly.

## Verification limits

This record does not claim live production deployment, Docker execution, external TLS/certificate verification, GitHub Actions execution, SMTP/SMS delivery, formal penetration testing, load testing or a full accessibility audit. Production settings and deployment instructions are included, but those checks require the user's actual hosting environment. Static assets are bundled locally, so browser rendering does not depend on a CDN.
