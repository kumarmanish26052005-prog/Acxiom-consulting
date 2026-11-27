# Architecture and data design

## Layered design

```mermaid
flowchart TD
  Browser[Bootstrap + Razor forms + Chart.js] --> MVC[MVC controllers]
  Client[API client + Identity cookie + CSRF header] --> API[API controllers]
  MVC --> DTO[Annotated input models / public DTO projection]
  API --> DTO
  DTO --> Services[CRM, conversion, reporting and authentication services]
  Services --> Scope[AccessScope: role, team and ownership]
  Scope --> EF[ApplicationDbContext / EF Core queries]
  EF --> DB[(SQLite: CRM + ASP.NET Core Identity tables)]
  EF --> Audit[Atomic audit snapshots + append-only database triggers]
  Identity[ASP.NET Core Identity] --> Services
  Security[Authorization, anti-forgery, rate limits, secure cookies] --> MVC
  Security --> API
```

`Controllers` coordinate HTTP requests. They do not perform unparameterized SQL. `ViewModels` are input contracts and presentation models; explicit DataAnnotations define required fields, lengths, email, phone and numeric ranges. MVC implicit-required inference is disabled so genuinely optional text fields remain optional. `Services` implement business logic. `Data` owns persistence and migrations. `Models` are domain/persistence entities. `Views` contain Razor templates. Shared generic controllers/services keep MVC and API behavior aligned without exposing entity navigation graphs.

EF Core DbContext is the unit of work and data-access abstraction. A redundant repository wrapper is intentionally not introduced. Generic service methods operate on five distinct mapped entity types implementing `ICrmRecord`; they do not use one catch-all CRM table. The service maps only properties declared on its input DTO and emits only allowed response fields.

## Trust boundaries

1. Anonymous requests can reach login/register and static assets. CRM MVC pages, CRUD APIs, reports and account controls require authentication via the fallback policy.
2. Login uses `UserManager` and `SignInManager`; password hashing, policy, roles, lockout and token generation remain framework managed.
3. `AccessScope.Apply` restricts every CRM resource query. Admin sees all, Manager sees users with the same Team, SalesExecutive sees its own OwnerId.
4. Input OwnerId must identify an active SalesExecutive in the caller's allowed scope. Related IDs must exist, be accessible, and belong to the same selected owner.
5. State-changing MVC and cookie-authenticated API requests require anti-forgery validation. Public login/register POSTs are also protected.
6. Identity security stamps are checked on every authenticated request. Deactivation, role changes and password changes invalidate old sessions.
7. Audit data has no modification endpoint and is protected in DbContext and by SQLite triggers.

## Entity relationship diagram

```mermaid
erDiagram
  AspNetUsers ||--o{ AspNetUserRoles : has
  AspNetRoles ||--o{ AspNetUserRoles : defines
  AspNetUsers ||--o{ Customer : owns
  AspNetUsers ||--o{ Lead : owns
  AspNetUsers ||--o{ Opportunity : owns
  AspNetUsers ||--o{ FollowUp : assigned
  AspNetUsers ||--o{ Activity : assigned
  Customer ||--o{ Opportunity : has
  Lead o|--o{ Opportunity : originates
  Customer o|--o{ Lead : conversion_target
  Customer o|--o{ FollowUp : relates
  Lead o|--o{ FollowUp : relates
  Opportunity o|--o{ FollowUp : relates
  Customer o|--o{ Activity : relates
  Lead o|--o{ Activity : relates
  Opportunity o|--o{ Activity : relates
```

For FollowUp and Activity, exactly **one** of CustomerId, LeadId and OpportunityId is non-null. This is enforced by the service and a database check constraint. AuditLog stores actor identity and immutable snapshots rather than a cascading user foreign key, preserving history independently of account lifecycle.

## Data dictionary

| Table | Required assignment fields and implementation mapping |
|---|---|
| Customer | CustomerId, CustomerCode, CustomerName, Email, Phone, CompanyName, Address, City, State, Status, CreatedDate, CreatedBy; plus AssignedTo, Notes, ModifiedDate, IsDeleted and Version |
| Lead | LeadId, LeadCode, LeadName, Email, Phone, CompanyName, Source, Status, ExpectedValue, CreatedDate, AssignedTo; plus Priority, Notes, ConvertedCustomerId, ConvertedDate and common metadata |
| Opportunity | OpportunityId, OpportunityName, CustomerId, LeadId, Amount, Stage, Probability, ExpectedCloseDate, Status, CreatedDate, AssignedTo; plus Source, Notes, ClosedDate and common metadata |
| FollowUp | FollowUpId, CustomerId, LeadId, FollowUpDate, FollowUpType, Remarks, Status, AssignedTo; plus OpportunityId, Subject, CompletedDate and common metadata |
| Activity | ActivityId, ActivityType, Subject, Description, ActivityDate, CustomerId, LeadId, AssignedTo, Status; plus OpportunityId and common metadata |
| AuditLogs | AuditLogId, UserId, Action, EntityName, RecordId, OldValue, NewValue, CreatedDate, IpAddress; plus UserName and Result |
| AspNetUsers | Framework Identity fields plus FullName, Team, IsActive and CreatedDate |
| AspNetRoles / AspNetUserRoles | Framework roles and membership tables; application paths maintain exactly one primary role |

C# common property `Id` maps to each required entity-specific primary-key column. `Name` maps to CustomerName, LeadName, OpportunityName or Subject. `OwnerId` maps to AssignedTo. Customer ownership is an additional assignment field. `Notes` maps to Remarks for FollowUp and Description for Activity. IDs are GUID strings; codes are human-readable prefixed identifiers. Audit IDs are increasing integer keys.

## Relationships, constraints and indexes

- Foreign keys reference Identity users, customers, leads and opportunities, with restricted physical deletes.
- Customer Email uses case-insensitive comparison and a unique index; Phone has a separate unique index. Uniqueness includes archived records.
- Common unique Code indexes and composite OwnerId/IsDeleted indexes support lookup and authorization queries.
- CreatedDate, opportunity Stage/ExpectedCloseDate, follow-up Status/FollowUpDate and audit EntityName/CreatedDate are indexed.
- Database checks require positive opportunity amount, probability 0-100, nonnegative lead expected value and exactly one related parent for follow-ups/activities.
- String lengths are validated by DTOs and services because SQLite does not itself enforce all VARCHAR-length annotations.
- Soft-delete query filters hide archived CRM records. Explicit IgnoreQueryFilters is limited to duplicate checks and seed/admin data operations.

## Transactions and audit

A CRM create/update/archive changes the business entity and its audit row in the same EF Core SaveChanges transaction. The interceptor-like DbContext override records scalar properties, not Identity entities. Added GUID IDs are known before save, so the audit RecordId is available in the same write.

Lead conversion explicitly opens a transaction, rechecks scope, status and version, rejects duplicate contacts, creates a Customer, optionally creates an Opportunity, marks the Lead Converted, records links and time, adds a conversion audit event, and commits all changes. Any conflict leaves the original qualified lead unchanged. User creation/role changes use an explicit transaction around Identity operations and safe audit metadata.

## Concurrency and archival

Every CRM row carries an application-generated Version concurrency token. An editor or API client must submit the latest token for PUT or delete. The service checks the submitted value and EF Core verifies it during the write. Stale modifications return 409. This approach works with SQLite, which does not provide a native rowversion type.

Parent records with active dependencies cannot be archived. Reassigning a parent with dependent records is also blocked to preserve related-record ownership. Relink/archive leaf records first where appropriate. Converted leads are retained as read-only conversion history. There is no public restore or hard-delete operation.

## Workflow state machines

```mermaid
stateDiagram-v2
  [*] --> New
  New --> Contacted
  Contacted --> Qualified
  Qualified --> Converted: Convert transaction
  Qualified --> Contacted
  New --> Lost
  Contacted --> Lost
  Qualified --> Lost
  New --> Unqualified
  Contacted --> Unqualified
  Qualified --> Unqualified
  Unqualified --> New
  Lost --> New
```

Opportunity stages progress Qualification → Proposal → Negotiation → Won. Proposal can return to Qualification; Negotiation can return to Proposal. Any open stage may become Lost. Won/Lost stages are terminal. Closed opportunities derive Status from Stage and normalize probability to 100/0. Closing sets ClosedDate.

Follow-ups begin Planned, then become Completed, Missed or Cancelled. Missed can be rescheduled to Planned or cancelled. Completed/Cancelled are terminal. Completing a follow-up creates a Completed Activity with matching related record and owner. New follow-ups cannot be historical, and rescheduling to Planned cannot use a past date.

## Configuration choices

Business dates use the configured timezone through `BusinessClock`; audit timestamps are UTC. Date filters are inclusive and validated. Dashboard creation-date filters define the selected record cohort; monthly sales then use ClosedDate within that cohort. Pending/overdue cards remain actionable across all in-scope pending records, a distinction explained on the dashboard.

The application serves Bootstrap, jQuery, unobtrusive validation and Chart.js locally. No third-party browser request is needed to render the CRM. The default Content Security Policy permits only same-origin scripts, same-origin form submissions and same-origin connections.
