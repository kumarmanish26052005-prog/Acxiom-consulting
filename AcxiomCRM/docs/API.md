# REST API guide

## Authentication model

The API uses the same ASP.NET Core Identity application cookie as MVC. It does not implement JWT bearer authentication. This deliberately avoids a second password or token store. Every protected endpoint enforces the same roles, record ownership and team boundaries as the UI.

1. `GET /api/auth/csrf` returns an anti-forgery requestToken and sets the paired anti-forgery cookie.
2. Send `POST /api/auth/login` with that cookie, `X-CSRF-TOKEN`, and a JSON body containing `userName`, `password` and optional `rememberMe`.
3. Retain the HttpOnly `AcxiomCRM.Session` cookie.
4. Request a **new** CSRF token after authentication because it is bound to the signed-in identity.
5. Send the current token and cookies with every POST, PUT and DELETE.
6. `POST /api/auth/logout` invalidates the session. Clear stored cookies in the client afterward.

The CSRF endpoint is an intentional, purpose-specific token exchange. CRM resource DTOs never expose passwords, password hashes, Identity security stamps or authentication tokens. Do not log login bodies, cookies, CSRF tokens or reset credentials.

## Example using a browser client

After signing in through the UI, developer code can request a token and then make a same-origin request:

```javascript
const csrf = await fetch('/api/auth/csrf').then(r => r.json());
const response = await fetch('/api/customers', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf.requestToken },
  body: JSON.stringify({
    name: 'Sample Customer',
    email: 'sample.customer@example.org',
    phone: '+919876543210',
    companyName: 'Sample Organization',
    status: 'Active',
    ownerId: 'REPLACE_WITH_AN_AUTHORIZED_SALES_EXECUTIVE_ID',
    notes: 'Discussed the initial requirements.'
  })
});
const result = await response.json();
```

`ownerId` is the `id` from `/api/auth/me` when logged in as a SalesExecutive. Admin/Manager callers select an authorized active sales executive in the UI or use a known permitted owner ID. An administrator's own ID is not a sales owner.

## Resource endpoints

| Resource | List/create | Read/update/archive |
|---|---|---|
| Customers | GET, POST `/api/customers` | GET, PUT, DELETE `/api/customers/{id}` |
| Leads | GET, POST `/api/leads` | GET, PUT, DELETE `/api/leads/{id}` |
| Opportunities | GET, POST `/api/opportunities` | GET, PUT, DELETE `/api/opportunities/{id}` |
| Follow-ups | GET, POST `/api/followups` | GET, PUT, DELETE `/api/followups/{id}` |
| Activities | GET, POST `/api/activities` | GET, PUT, DELETE `/api/activities/{id}` |

Additional endpoints: POST `/api/leads/{id}/convert`; GET `/api/reports/{report}`; GET `/api/reports/dashboard/summary`; GET `/api/auth/me`; POST `/api/auth/logout`. The complete schema is `docs/openapi.json`, also served at `/api/openapi.json`. API guide UI: `/Home/Api`.

## Request and response conventions

JSON uses camelCase. Lists return `{items, total, page, pageSize, pages}`. The default page size is 10 and maximum is 100. Dates are ISO dates and audit/metadata timestamps are UTC. Decimal monetary inputs allow at most two fractional digits. Unknown input properties are ignored rather than mapped to entities, so clients cannot set IsDeleted, CreatedBy or security properties.

A GET DTO contains `id`, `code`, `version`, `ownerName`, `createdDate` and `modifiedDate` plus its public resource fields. Opportunity responses add weightedAmount and closedDate. Lead responses add conversion links/date. Follow-up responses add completedDate and isOverdue. EF navigation objects are excluded.

PUT is a complete update of the resource's editable fields. Supply the current `version` from GET. DELETE requires `?version=CURRENT_VERSION`. A stale or missing version returns 409. GET by an inaccessible ID returns 404, which avoids revealing another salesperson's record.

## Filters

| Parameter | Meaning |
|---|---|
| q | Customer name/email/phone/company; lead name/email/phone/company; opportunity name/customer; activity/follow-up subject/related customer or lead |
| status | Exact configured status |
| owner | Assigned sales executive ID within existing scope |
| stage | Opportunity stage |
| type | Follow-up/activity type; audit module for reports |
| from, to | Inclusive date range; creation date except scheduled follow-up/activity dates |
| overdue | Planned follow-ups before the configured business date |
| sort | created, name, status, date |
| dir | asc or desc |
| page, pageSize | Paged results; invalid page values are bounded |

Filters are combined with authorization, never substituted for it. Audit report status means action, type means entity/module and owner means acting UserId. Report sorting supports default ordering or first-column ordering through `sort=name`. Conversion/pipeline reports aggregate only the selected authorized records.

## Payload examples

A new lead:

```json
{"name":"New prospect","email":"prospect@example.org","phone":"+919800001234","companyName":"Example Co","source":"Website","status":"New","priority":"High","expectedValue":250000,"ownerId":"SALES_USER_ID","notes":"Arrange a discovery meeting."}
```

A new opportunity:

```json
{"name":"Annual license","customerId":"CUSTOMER_ID","ownerId":"SALES_USER_ID","stage":"Qualification","amount":250000,"probability":30,"expectedCloseDate":"2030-01-31","source":"Referral","notes":"Example future date; choose an appropriate current date."}
```

A new follow-up:

```json
{"name":"Review proposal","customerId":"CUSTOMER_ID","ownerId":"SALES_USER_ID","followUpDate":"2030-01-15","followUpType":"Call","status":"Planned","notes":"Select exactly one related record and a valid future date."}
```

Qualified lead conversion:

```json
{"version":"CURRENT_VERSION","createOpportunity":true,"amount":250000,"expectedCloseDate":"2030-01-31"}
```

New leads must start New and new opportunities Qualification. Converted cannot be set directly through PUT. Move leads through Contacted and Qualified, then call the conversion endpoint. Follow-up completion uses a normal PUT with status Completed and creates an Activity automatically.

## Errors

| Status | Meaning |
|---|---|
| 200 | Successful read/update/login/report |
| 201 | Resource created; Location identifies the GET route |
| 204 | Successful archive/logout |
| 400 | Invalid payload, range, date, related record or CSRF token |
| 401 | Missing/invalid authentication or unsuccessful login |
| 403 | Role or owner-assignment permission failure |
| 404 | Record not found or outside the caller's scope |
| 409 | Duplicate, invalid workflow transition or stale version |
| 429 | More than 20 authentication-sensitive attempts per IP in one minute |

Model-validation errors use ValidationProblemDetails with an `errors` dictionary. Business errors use ProblemDetails with `title`, `status` and optional `field`. Internal exceptions are replaced with a generic message and trace ID. For example:

```json
{"title":"Probability must be between 0 and 100.","status":400,"field":"Probability"}
```

## Reports and exports

`report` can be customers, leads, followups, opportunities, pipeline, conversion, activity or audit. Audit is Admin-only. User activity is Admin or same-team Manager. Other reports respect normal CRM scope. Report APIs return columns and paged row arrays. Monetary report cells are invariant decimal strings. CSV download is the authenticated MVC endpoint `/Reports/Export?report=pipeline`; it applies the same filters and scope and neutralizes spreadsheet formula prefixes.
