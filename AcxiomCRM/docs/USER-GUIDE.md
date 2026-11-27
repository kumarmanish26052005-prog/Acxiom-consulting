# User guide and evaluator walkthrough

## First demonstration

Launch with `scripts/start.sh` or `scripts/start.ps1` and choose your own demo password. Demo records are created only in Development/Testing on an empty database. Use the accounts in the README to demonstrate all three roles. Public registration creates a new SalesExecutive in Unassigned team with no preexisting assigned records.

## Daily workflow

1. Review Overview: all eight KPI cards, opportunity pipeline, lead status and monthly won sales.
2. Use the pending-follow-up link in the header or the dashboard list to identify overdue and upcoming work.
3. Create a lead with valid contact details and assign an active SalesExecutive.
4. Edit its status from New to Contacted and then Qualified. Reopening Lost/Unqualified goes through New.
5. Open the qualified lead's Details page and select Convert. Create a customer with an optional opportunity.
6. Progress the opportunity through Qualification, Proposal, Negotiation and Won, or close an open deal Lost.
7. Schedule a follow-up for exactly one customer, lead or opportunity, assigned to the same owner. New/planned dates cannot be earlier than today.
8. Complete the follow-up through Edit; a completed activity is created automatically. Reschedule missed follow-ups by choosing Planned and a new valid date.
9. Record other calls, meetings, emails and tasks in Activities.
10. Use Reports to inspect results and export matching authorized rows to CSV.

## Customer management

Names, emails and phones are required; company/address/city/state/notes are optional. Email is normalized to lowercase and must be unique, as must the phone. Enter phone numbers as `+` plus country code and digits only. The application keeps uniqueness across archived customers so an old relationship cannot be accidentally recreated as a duplicate. Search covers name, email, phone and company. Details include audit history and authorized related follow-ups/activities.

Edit uses an optimistic-concurrency version token. If another user has already saved changes, reload before trying again. Archive opens a confirmation screen and keeps the audit history. A parent with linked CRM records cannot be archived until those records are relinked or archived. Converted leads remain read-only. Ownership changes on parents with active dependent records are blocked to preserve consistent scope.

## Roles

SalesExecutive sees assigned customers, leads, opportunities, follow-ups and activities. Managers see sales records belonging to users whose Team exactly matches their Team. Admin sees all records and manages people. Admin → Users & roles provides create/edit, team assignment, primary role, active status, lockout status, unlock and password-reset actions. The signed-in Admin cannot demote or deactivate their own account. Role/password/active-status changes invalidate existing sessions on subsequent requests.

The Roles page describes the fixed application permission matrix. It does not create arbitrary custom roles. Manager user-security administration and raw audit-log viewing are disabled, which is permitted by the assignment's configurable manager-access language.

## Reports

Customer, Lead, Follow-up and Opportunity reports list their required fields. Pipeline groups open deals by stage and owner and calculates weighted amounts. Sales & Conversion reports total/converted leads, conversion rate, won/lost deals, win rate and won revenue. User Activity summarizes audit actions by user/module/action and is limited to Admin/Manager. Audit Report is Admin-only. Filters, first-column sorting, paging and CSV export are provided. Export uses the full filtered result rather than only the visible page.

## The 14 final acceptance scenarios

| PDF scenario | Demonstration | Expected outcome |
|---|---|---|
| 1. Anonymous protection | Use a private browser window and open `/Customers` and `/api/customers` | MVC redirects to login; API returns 401 |
| 2. Register/login | Register a valid user or sign in with a demo account | Dashboard appears; new registrations have SalesExecutive role |
| 3. Client validation | Open Create Customer; enter invalid email and phone; submit | Inline messages appear; no record is saved |
| 4. Server validation | Send malformed JSON to POST `/api/customers` with valid cookies/CSRF | 400; database unchanged |
| 5. Amount <= 0 | Create opportunity with zero/negative amount | Rejected |
| 6. Probability > 100 | Enter 101 in UI or crafted API request | Rejected |
| 7. Past close date | Set an active opportunity's expected close to yesterday | Rejected |
| 8. Past follow-up date | Create a planned follow-up for yesterday | Rejected |
| 9. Sales scope | Log in as sales and try a south-sales record ID | Foreign record returns 404; reports omit it |
| 10. Manager scope | Log in as manager | North-team pipeline/reports visible; South records absent |
| 11. Admin scope | Log in as admin | Users, roles, audit and all CRM records available |
| 12. Audit CRUD | Create, edit and archive an unlinked customer | Create/Update/Delete audit rows with snapshots |
| 13. REST response | GET `/api/customers` with authenticated cookie | Authorized paged DTO JSON |
| 14. Charts/KPIs | Open Overview and change period | Eight cards and three Chart.js charts reflect authorized data |

## Helpful evaluation evidence

Run `dotnet test AcxiomCRM.sln -c Release`. The suite uses a real SQLite provider, committed migrations, framework Identity password hashing, cookies and anti-forgery. It covers additional failure paths including duplicate conversion rollback, stale edits, CSV formula injection, audit update blocking, logout, role revocation, administrator resets, server form binding and client asset availability.

Read `TEST-REPORT.md` for the exact recorded result and browser checks. Read `REQUIREMENTS.md` for file-level traceability and deliberate scope choices.
