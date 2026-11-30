# EthelPMS — Phase 1 Audit Report: Backend Core, Host & Database Infrastructure

**Date:** 2026-11-29  
**Scope:** `src/Host/NGO.PMS.API`, `src/Shared/NGO.PMS.SharedKernel`, `src/Shared/NGO.PMS.Contracts`, `DbUp/Scripts` (34 SQL scripts), `DbUp/SeedData` (29 SQL scripts), `Directory.Build.props`, `docker-compose.yml`  
**Phase 1 Readiness Verdict:** **Not Production-Safe** (7 P0 Blockers, 7 P1 High-Severity Flaws, 10 P2/Dead-Code Issues)

---

## Executive Summary

EthelPMS has a disciplined compile-time Clean Architecture structure (25 modules, 0 cross-module `.csproj` leaks, parameterized SQL across the Host, and a consistent `GlobalExceptionHandler`). However, deep static inspection of the Host, SharedKernel, Contracts, and DbUp layers reveals critical runtime defects that break multi-tenant isolation, silently corrupt malformed `Guid` inputs into a hardcoded currency ID, block 57 controller endpoints with guaranteed HTTP `403 Forbidden` responses for real users, leak password hashes into `audit.audit_logs`, and leave Production with zero database migrations.

| Severity | Count | Key Themes |
| :--- | :---: | :--- |
| **P0 · Blocker** | 7 | Global `Guid` corruption, fail-open tenant query filter, bypassed/`USING (true)` RLS, 57 missing permission seeds, 58% unmapped routes in `ModuleAccessMiddleware`, password hash leaks in audit logs, zero EF Core migrations + missing `cashbank` schema |
| **P1 · High** | 7 | Fail-open cached tenant resolution, broken `inbox_messages` PK, unlocked/tenant-less `OutboxRelayJob`, unenforced CSRF + 6-hour JWT, proxy-blind rate limiting, lazy assembly scanning order, `SoftDeleteInterceptor` omitting `DeletedBy` |
| **P2 · Medium / Dead Code** | 10 | 56/57 unused integration events, double Serilog sinks, unused DB roles, ignored tenancy config, `ValueObject` XOR hash bug, hardcoded `NULL` Amharic region names, plaintext password logging in seeder, `NU1902/NU1903` suppression |

---

## 1. P0 Production Blockers

### 1.1 Global `FlexibleGuidJsonConverter` Silently Corrupts Invalid GUIDs into ETB Currency ID
- **Files:** `src/Shared/NGO.PMS.SharedKernel/Api/FlexibleGuidJsonConverter.cs:9-56`, `src/Host/NGO.PMS.API/Program.cs:63-64`
- **Problem:** `FlexibleGuidJsonConverter` is registered **globally** in `AddJsonOptions` for every `Guid` property in the entire API. Whenever any request sends an empty string, `Guid.Empty`, or any invalid string for *any* `Guid` field (`ProjectId`, `UserId`, `AccountId`, `VendorId`, `OrganizationId`, `GrantId`), it silently returns `DefaultCurrencyId` (`11111111-1111-1111-1111-111111111111`) instead of returning HTTP `400 Bad Request`. Similarly, `NullableGuidJsonConverter` converts arbitrary garbage strings into `null`.
- **Fix:** Remove both converters from global `JsonSerializerOptions`. Apply a dedicated `CurrencyCodeOrIdConverter` (or accept a `string CurrencyCode`) strictly on currency fields so invalid GUIDs fail model binding with HTTP 400.

### 1.2 Fail-Open Global Tenant Query Filter in `MultiTenantDbContext`
- **File:** `src/Shared/NGO.PMS.SharedKernel/Persistence/MultiTenantDbContext.cs:57-61`
- **Problem:**
  ```csharp
  var tenantCondition = Expression.OrElse(
      Expression.Equal(currentOrgExpr, emptyGuid),
      Expression.Equal(tenantProp, currentOrgExpr));
  ```
  Whenever `CurrentOrganizationId == Guid.Empty` (unauthenticated requests, Hangfire background jobs, missing/malformed `org_id` claim, or SuperAdmin calls without a tenant), the filter evaluates to `true` and returns **every tenant's data**.
- **Fix:** Make the global query filter **fail-closed** (`e.OrganizationId == CurrentOrganizationId`). Use explicit `.IgnoreQueryFilters()` strictly inside audited system flows (login lookup, `DevelopmentDataSeeder`, and SuperAdmin cross-tenant queries).

### 1.3 PostgreSQL Row-Level Security (RLS) Is Bypassed or Wide Open
- **Files:** `src/Host/NGO.PMS.API/DbUp/Scripts/0002_create_database_roles.sql`, `0008–0031_*_rls_policies.sql`
- **Problem:**
  1. **Missing `FORCE ROW LEVEL SECURITY`:** Only **8 of 24** RLS scripts apply `FORCE ROW LEVEL SECURITY` (`0011–0019` and `0025–0030` omit it). Because the app connects as the database owner/superuser (`postgres` on Supabase, `ethelpms_admin` in Docker), PostgreSQL completely bypasses RLS on all non-forced tables.
  2. **`USING (true)` policies disable isolation:** All **6/6** `training` tables (`0017`), **5/12** `projects` tables (`0009`), **2/4** `risk` tables (`0019`), and `identity.user_roles` (`0031`) use `USING (true)`.
  3. **Fail-open identity policies:** `0031_identity_rls_policies_auth_fix.sql` allows full table reads on `identity.users` and `identity.roles` whenever `app.current_org_id` is empty.
  4. **Zero `WITH CHECK` clauses:** None of the 24 RLS scripts define explicit `WITH CHECK` clauses.
- **Fix:** Connect the runtime application using a dedicated non-superuser, non-owner PostgreSQL role (`NOBYPASSRLS`), add `FORCE ROW LEVEL SECURITY` and explicit `USING` + `WITH CHECK` predicates to every tenant table (including `cashbank`), replace `USING (true)` on child tables with `EXISTS` joins to their tenant-scoped parent (or denormalized `organization_id`), and isolate login lookups via a narrowly scoped `SECURITY DEFINER` function.

### 1.4 57 Controller `[RequirePermission]` Codes Are Missing From `DbUp/SeedData/`
- **Files:** `src/Host/NGO.PMS.API/DbUp/SeedData/1004–1028_*.sql` vs 92 Controllers across `src/Modules/*`
- **Problem:** Controllers enforce **246 distinct permission codes**, while seed scripts insert **298 distinct codes**. **57 required codes are completely missing from SeedData**, guaranteeing HTTP `403 Forbidden` for every non-SuperAdmin user (even Organization Admins). Meanwhile, **109 seeded codes are never checked** anywhere due to naming drift (e.g., seed has `documents.files.*` while `DocumentsController` checks `documents.documents.*`; seed has `dashboards.widgets.manage` while `DashboardWidgetsController` checks `dashboards.widgets.create/read/update/delete`).
- **Fix:** Reconcile all 57 missing codes (see Appendix B), create `1030_seed_cashbank_permissions.sql`, remove or align the 109 orphaned seeded codes, and add an automated test in `NGO.PMS.Architecture.Tests` asserting that every `[RequirePermission]` string exists in `DbUp/SeedData/`.

### 1.5 53 of 92 Controllers (58%) Bypass `ModuleAccessMiddleware`
- **File:** `src/Host/NGO.PMS.API/Middleware/ModuleAccessMiddleware.cs:11-55`
- **Problem:** `ModuleAccessMiddleware` checks only the 3rd URL segment (`/api/v1/{segment}`) against a hardcoded `RouteToModule` dictionary. **53 controllers** use unmapped segments (`cash-bank`, `asset-categories`, `asset-disposals`, `asset-maintenance`, `stock-items`, `chat-messages`, `saved-filters`, `document-folders`, `donor-communications`, `feedback-categories`, `chart-of-accounts`, `fund-codes`, `data-sync`, `export-jobs`, `import-jobs`, `import-templates`, `gesi-assessments`, `lessons-learned`, `notification-preferences`, `notification-templates`, `graduation-tracking`, `disbursements`, `partner-compliance`, `partner-reports`, `sub-grantees`, `goods-receipts`, `supplier-invoices`, `payment-requests`, `procurement-plans`, `rfqs`, `suppliers`, `outputs`, `outcomes`, `report-templates`, `risk-categories`, `alert-thresholds`, `approval-configs`, `org-settings`, `system-settings`, `generated-reports`, `report-schedules`, `system-report-templates`, `task-boards`, `task-lists`, `trainers`, `training-materials`, `training-programs`, `training-sessions`). Additionally, `KbArticlesController` and `KbCategoriesController` use `api/kb/*` (missing `/v1/`), bypassing the `path.StartsWith("/api/v1/")` guard entirely.
- **Fix:** Replace the fragile URL dictionary with a declarative `[RequireModule("...")]` attribute (or assembly-to-module mapping read from `context.GetEndpoint()?.Metadata`) enforced by `ModuleAccessMiddleware`, and add an architecture test verifying every non-exempt controller declares a module. Standardize `api/kb/*` to `api/v1/kb/*`.

### 1.6 Password Hashes Leaked Into `audit.audit_logs` + Thread/State Bugs in `AuditSaveChangesInterceptor`
- **File:** `src/Host/NGO.PMS.API/Audit/AuditConfiguration.cs:17-137`
- **Problem:**
  1. `User` inherits `AuditableEntity` and exposes `PasswordHash`. `AuditSaveChangesInterceptor` serializes all added/modified properties into `audit.audit_logs.old_values` and `new_values` with **zero redaction**, leaking password hashes into audit records.
  2. `_auditEntries` is a mutable instance field on a Scoped interceptor shared across all 25 DbContexts in a request—nested `SaveChangesAsync` calls overwrite `_auditEntries`.
  3. `SaveChangesFailedAsync` is never overridden—if a save fails, stale `_auditEntries` remain in memory and get flushed on the next successful save.
  4. Writes `CorrelationId = httpContext?.TraceIdentifier` instead of `httpContext?.Items["CorrelationId"]` set by `CorrelationIdMiddleware`.
- **Fix:** Redact sensitive property names (`PasswordHash`, `SecurityStamp`, `TokenHash`, `Secret`, `Pin`) via a denylist or `[AuditIgnore]` attribute; key pending entries by `DbContext` instance (or `ConditionalWeakTable`) and clear them in `SaveChangesFailedAsync`; read `httpContext?.Items["CorrelationId"]?.ToString()`.

### 1.7 Zero EF Core Migrations + Missing `cashbank` Schema
- **Files:** `src/Host/NGO.PMS.API/Program.cs:216-302`, `src/Host/NGO.PMS.API/DbUp/Scripts/0001_create_schemas.sql`
- **Problem:**
  1. **0 EF Core migrations** exist. Schema creation runs exclusively inside `if (app.Environment.IsDevelopment())` via `IRelationalDatabaseCreator.CreateTablesAsync()`. Production/Staging deployments have no migration mechanism.
  2. Even in Development, `HasTablesAsync()` skips table creation if a module already has at least one table, so newly added entities or columns are silently ignored.
  3. `0001_create_schemas.sql` omits `CREATE SCHEMA IF NOT EXISTS cashbank;`, causing `CreateModuleTables<ICashBankDbContext>()` to fail on a fresh database (which is then swallowed by the broad `catch` in `Program.cs:297`).
- **Fix:** Add `CREATE SCHEMA IF NOT EXISTS cashbank;` to `0001_create_schemas.sql`, generate proper EF Core migrations (or versioned DbUp DDL scripts) for all 25 modules + Audit, and run migrations via a dedicated deployment step or controlled startup runner across all environments.

---

## 2. P1 High-Severity Flaws

| # | Flaw | Location | Detail & Fix |
| :--- | :--- | :--- | :--- |
| **2.1** | **Fail-open cached tenant resolution** | `Host/Middleware/TenantResolutionMiddleware.cs:77-87` | On DB failure or missing tenant row, returns a synthetic `IsActive = true` tenant and caches it in `IMemoryCache` for 2 minutes. **Fix:** Fail closed (HTTP 403/503) in non-dev environments and never cache transient DB errors. |
| **2.2** | **Broken `outbox.inbox_messages` Primary Key** | `DbUp/Scripts/0006_create_outbox_schema.sql:6` vs `MultiTenantDbContext.cs:32` | SQL defines `id uuid PRIMARY KEY` (single column) while EF Core configures a composite key `(Id, ConsumerName)`. Multi-consumer fan-out of the same event crashes with PostgreSQL `23505`. **Fix:** Change SQL PK to `PRIMARY KEY (id, consumer_name)`. |
| **2.3** | **Unlocked & tenant-less `OutboxRelayJob`** | `Host/Jobs/OutboxRelayJob.cs:40-90` | Polls every 10s with no `FOR UPDATE SKIP LOCKED` (duplicate delivery across Hangfire workers) and never sets `ITenantContextAccessor` / `OrganizationId` before `mediator.Publish(@event)`. **Fix:** Lock rows atomically and hydrate tenant scope from `message.OrganizationId`. |
| **2.4** | **Unenforced Antiforgery + 6-hour JWT + weak key check** | `Host/Program.cs:153-204`, `appsettings.json` | Registers `AddAntiforgery()` and accepts `__Host-access-token` cookies, yet never calls `UseAntiforgery()`. `AccessTokenExpirationMinutes` is `360` (6 hours), `JwtSettings:SecretKey` has no length/placeholder guard, and `PermissionAuthorizationHandler` never checks mid-session permission revocations while the JWT claim is present. **Fix:** Reduce access token TTL to 15–30 min, validate secret length (>= 32 bytes) at startup, enforce CSRF on cookie-authenticated mutations, and validate `perm_hash` against a short-TTL cache. |
| **2.5** | **Proxy-blind IP rate limiting & missing transport security** | `Host/Program.cs:119-151, 307-360` | Rate limiter partitions on `RemoteIpAddress` without `UseForwardedHeaders()` (all users behind a reverse proxy share one 100 req/min limit). `UseHttpsRedirection()`, `UseHsts()`, and security headers are absent, and `MapGet("/", () => Results.Redirect("/swagger"))` returns 404 in Production. |
| **2.6** | **Lazy `AppDomain` assembly scanning before module registration** | `Host/Program.cs:88-108` | MediatR, FluentValidation, and AutoMapper scan `AppDomain.CurrentDomain.GetAssemblies()` *before* `Add*Module(...)` calls load module assemblies. **Fix:** Register explicit module assemblies inside each `Add*Module()` or pass explicit marker types after loading. |
| **2.7** | **`SoftDeleteInterceptor` never sets `DeletedBy`** | `SharedKernel/Persistence/SoftDeleteInterceptor.cs:11-26` | Sets `IsDeleted = true` and `DeletedAt = DateTimeOffset.UtcNow`, but never injects `ICurrentUserService` to populate `DeletedBy`. |

---

## 3. P2 Medium Flaws, Nonsense & Dead Code

1. **98% Dead Integration Event Pipeline (`src/Shared/NGO.PMS.Contracts`):** 57 integration events defined, 1 published, **0 consumed** (`IdempotentEventHandler<T>` has 0 concrete subclasses). Only `Identity` registers `IOutboxWriter`; registering `IOutboxWriter` in additional modules would cause a last-registration-wins DI collision. Meanwhile, `OutboxRelayJob` polls all 25 DbContexts every 10 seconds for nothing.
2. **Double Serilog Sinks (`Host/Program.cs:51-55` + `appsettings.json`):** Reads Console + `logs/log-.txt` from config, then chains `.WriteTo.Console().WriteTo.File("logs/ethelpms-.log")`, writing every log entry twice to Console and to two separate log files.
3. **Unused Database Roles (`DbUp/Scripts/0002_create_database_roles.sql`):** Creates `ethelpms_reference_reader` and `ethelpms_audit_writer` for immutable audit logs, yet no connection string uses either role.
4. **Ignored Multi-Tenancy Config & Abstractions:** `TenantClaimStrategy.cs`, `appsettings.json`'s `MultiTenancy:ClaimType`, and `EthelTenantInfo.ConnectionString` are never used at runtime.
5. **Misleading `LoggingBehavior` (`SharedKernel/Behaviors/LoggingBehavior.cs`):** XML doc claims *"logs every MediatR request with timing"*, but it has no `Stopwatch` or elapsed time logging.
6. **Hardcoded `NULL` Amharic Region Names (`Host/Services/ReferenceDataService.cs:51`):** `SELECT code AS Code, name AS Name, NULL::text AS NameAm FROM reference.regions` returns `null` for every Ethiopian region's Amharic name.
7. **Broken `ValueObject.GetHashCode()` (`SharedKernel/Domain/ValueObject.cs:21-26`):** Uses XOR (`.Aggregate((x, y) => x ^ y)`), which collides identical pairs to `0` and throws `InvalidOperationException` on empty components. Replace with `HashCode`.
8. **Seeder Wrong Product Domain & Credential Logging (`Host/DevelopmentDataSeeder.cs:13,115`):** Seeds `admin@ethelams.com` (wrong product name) and logs the plaintext password (`Admin@123`) into Serilog files.
9. **Duplicate Health Checks (`Host/Program.cs:79-81`):** Registers both `DatabaseHealthCheck` and `AddNpgSql` against the same connection string.
10. **Suppressed NuGet Security Warnings & Unused Resilience Package (`Directory.Build.props:9`, `NGO.PMS.API.csproj:16`):** Suppresses `NU1902` and `NU1903` (moderate/high NuGet vulnerability alerts) globally; references `Polly 8.8.0` with no active resilience pipelines.

---

## Appendix A: RLS Policy Audit Matrix (`DbUp/Scripts/0008–0031`)

| Script | `ENABLE RLS` | `FORCE RLS` | Policies | `WITH CHECK` | `USING (true)` | Fail-Open (`IS NULL OR`) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `0008_identity_rls_policies.sql` | 4 | 4 | 4 | 0 | 1 | 0 |
| `0009_projects_rls_policies.sql` | 12 | 12 | 12 | 0 | **5** | 0 |
| `0010_planning_rls_policies.sql` | 6 | 6 | 6 | 0 | 0 | 0 |
| `0011_reporting_rls_policies.sql` | 7 | **0** | 7 | 0 | 0 | 0 |
| `0012_meal_rls_policies.sql` | 7 | **0** | 7 | 0 | 0 | 0 |
| `0013_participants_rls_policies.sql` | 7 | **0** | 7 | 0 | 0 | 0 |
| `0014_procurement_rls_policies.sql` | 15 | **0** | 15 | 0 | 0 | 0 |
| `0015_fundacct_rls_policies.sql` | 9 | **0** | 9 | 0 | 0 | 0 |
| `0016_assets_rls_policies.sql` | 8 | **0** | 8 | 0 | 0 | 0 |
| `0017_training_rls_policies.sql` | 6 | **0** | 6 | 0 | **6** | 0 |
| `0018_tasks_rls_policies.sql` | 6 | **0** | 6 | 0 | 0 | 0 |
| `0019_risk_rls_policies.sql` | 4 | **0** | 4 | 0 | **2** | 0 |
| `0020_donors_rls_policies.sql` | 6 | 6 | 6 | 0 | 0 | 0 |
| `0021_chat_rls_policies.sql` | 3 | 3 | 3 | 0 | 0 | 0 |
| `0022_notifications_rls_policies.sql` | 3 | 3 | 3 | 0 | 0 | 0 |
| `0023_documents_rls_policies.sql` | 4 | 4 | 4 | 0 | 0 | 0 |
| `0024_feedback_rls_policies.sql` | 3 | 3 | 3 | 0 | 0 | 0 |
| `0025_dashboards_rls_policies.sql` | 3 | **0** | 3 | 0 | 0 | 0 |
| `0026_settings_rls_policies.sql` | 3 | **0** | 3 | 0 | 0 | 0 |
| `0027_knowledge_rls_policies.sql` | 3 | **0** | 3 | 0 | 0 | 0 |
| `0028_partnerships_rls_policies.sql` | 4 | **0** | 4 | 0 | 0 | 0 |
| `0029_reports_rls_policies.sql` | 3 | **0** | 3 | 0 | 0 | 0 |
| `0030_importexport_rls_policies.sql` | 4 | **0** | 4 | 0 | 0 | 0 |
| `0031_identity_rls_policies_auth_fix.sql` | 0 | 0 | 4 | 0 | **1** | **3** |
| **CashBank (MISSING SCRIPT)** | **0** | **0** | **0** | **0** | — | — |

---

## Appendix B: Key Missing Controller Permissions (57 Total Missing From SeedData)

- **CashBank (14 missing — entire module):** `cashbank.accounts.{create,read,update}`, `cashbank.pettycash.{create,read,update}`, `cashbank.reconciliations.{create,read,update}`, `cashbank.transactions.{approve,create,post,read,void}`
- **Dashboards (4 missing — naming drift vs `dashboards.widgets.manage`):** `dashboards.widgets.{create,delete,read,update}`
- **Documents (3 missing — naming drift vs `documents.files.*`):** `documents.documents.{create,read,update}`
- **ImportExport (5 missing):** `importexport.import.update`, `importexport.sync.{create,delete,read,update}`
- **Notifications (4 missing):** `notifications.notifications.{read,update}`, `notifications.preferences.{read,update}`
- **Partnerships (4 missing):** `partnerships.compliance.update`, `partnerships.dashboard.read`, `partnerships.disbursements.update`, `partnerships.reports.update`
- **Chat (2 missing):** `chat.messages.{react,read}`
- **Donors / Projects / Reports:** `donors.grants.update`, `projects.interventionareas.delete`, `reports.generated.create`, `reports.schedules.delete` (+ remaining mismatches across other controllers)

---

## Phase 1 Remediation Checklist

- [ ] Remove global `FlexibleGuidJsonConverter` / `NullableGuidJsonConverter` from `Program.cs`
- [ ] Make `MultiTenantDbContext` global query filter fail-closed (`e.OrganizationId == CurrentOrganizationId`)
- [ ] Add `FORCE ROW LEVEL SECURITY` + `WITH CHECK` to all RLS scripts, eliminate `USING (true)` policies, and use a non-superuser app DB role
- [ ] Add `CREATE SCHEMA IF NOT EXISTS cashbank;`, CashBank RLS script, and `cashbank.*` permission seeds
- [ ] Reconcile all 57 missing `[RequirePermission]` codes against `DbUp/SeedData/`
- [ ] Replace `ModuleAccessMiddleware.RouteToModule` dictionary with declarative `[RequireModule]` metadata covering all 92 controllers
- [ ] Redact `PasswordHash`/secrets in `AuditSaveChangesInterceptor`, remove shared `_auditEntries` state, handle `SaveChangesFailedAsync`, and use `X-Correlation-Id`
- [ ] Establish EF Core migrations for Staging/Production across all 25 modules + Audit
- [ ] Fix `outbox.inbox_messages` PK to `(id, consumer_name)` and add row locking + tenant scope to `OutboxRelayJob`
- [ ] Add `UseForwardedHeaders()`, `UseHttpsRedirection()`, `UseHsts()`, `UseAntiforgery()`, JWT secret validation, and remove duplicate Serilog sinks & `NU1902/NU1903` suppressions
