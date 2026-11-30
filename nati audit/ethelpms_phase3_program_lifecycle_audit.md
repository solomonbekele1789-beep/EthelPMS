# EthelPMS — Phase 3 Audit Report: Core NGO Program Lifecycle (`Projects`, `Planning`, `MEAL`, `Participants`, `Reporting`)

**Date:** 2026-11-29  
**Scope:** `Projects` (133 files), `Planning` (67 files), `MEAL` (87 files), `Participants` (84 files), `Reporting` (76 files) — **447 files, 19 controllers, 73 commands, 40 entities**  
**Phase 3 Readiness Verdict:** **Systemic Runtime 500s, Disconnected Lifecycle & Beneficiary Privacy Gaps** (6 P0 Blockers, 6 P1 High-Severity Flaws, 5 P2/Nonsense Issues)

---

## Executive Summary

All five core NGO program-lifecycle modules share clean folder organization and consistent `decimal` precision in EF configurations, but they suffer from **five systemic cross-cutting defects**: every domain entity throws unmapped `InvalidOperationException` / `ArgumentException` (turning normal business-rule rejections into HTTP `500 Internal Server Error`), **19 of 19 controllers drop `CancellationToken`**, **0 of 73 handlers publish or consume any integration event** (completely severing the Projects → Planning → MEAL → Participants → Reporting lifecycle), beneficiary PII (`IdNumber`, `Phone`, `DateOfBirth`, `VulnerabilityScore`) is copied unredacted into `audit.audit_logs`, and **68.5% of write commands lack FluentValidation validators**.

| Module | Controllers | Commands / Validators | Entities (No `OrgId`) | Tests (`[Fact]`) | Top Blocker / Gap |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **Projects** | 7 | 24 / 15 (63%) | 13 (5 missing `OrgId`) | 27 | 5 child tables have `USING (true)` RLS + no `OrgId`; unmapped domain exceptions (500s); `projects.interventionareas.delete` missing from seeds |
| **Planning** | 3 | 10 / 2 (20%) | 6 (0) | 23 | 80% of commands lack validation; 0 integration events published on plan approval; 0 `CancellationToken` |
| **MEAL** | 4 | 15 / 2 (13%) | 7 (0) | 29 | Duplicates `Projects.Indicator` as disconnected `MealIndicator`; 87% of commands lack validation; no `FORCE RLS`; `gesi-assessments` & `lessons-learned` bypass module gating |
| **Participants** | 3 | 13 / 2 (15%) | 7 (0) | 26 | Beneficiary PII (`IdNumber`, `Phone`, `DOB`, `VulnerabilityScore`) leaked into `audit_logs`; `CountAsync() + 1` code-gen race condition; zero duplicate-beneficiary checks; no `FORCE RLS` |
| **Reporting** | 2 | 11 / 2 (18%) | 7 (1 missing `OrgId`) | 29 | `ReportExportService` is a hardcoded text stub; `BurnRate` duplicates `BudgetUtilizationRate` formula; read-only permission allows posting comments; no `FORCE RLS` |

---

## 1. P0 Production Blockers

### 1.1 Systemic HTTP 500 Crashes From Unmapped Domain Exceptions (All 5 Modules)
- **Files:** 35+ entities across `Projects.Domain`, `Planning.Domain`, `MEAL.Domain`, `Participants.Domain`, `Reporting.Domain` vs `Host/Middleware/GlobalExceptionHandler.cs`
- **Problem:** `GlobalExceptionHandler` maps only custom SharedKernel exceptions (`ValidationException`, `NotFoundException`, `ConflictException`, `BusinessRuleException`, `ForbiddenException`, `AccountLockedException`, `UnauthorizedAccessException`). Every other exception falls through to **HTTP `500 INTERNAL_ERROR`** (`"An unexpected error occurred."`). Yet all five Phase 3 domains throw raw `InvalidOperationException` (for invalid status transitions on `Project`, `PlanEntry`, `MealPlan`, `Evaluation`, `Participant`, `ParticipantEnrollment`, `GraduationDecision`, `Report`) and `ArgumentException` (for invalid scores, dates, or required fields).
- **Impact:** Normal user actions—such as invalid state transitions or out-of-range graduation scores—return HTTP 500, hide the actionable error message from the Angular UI, and pollute error logs with false-positive `LogError` alerts.
- **Fix:** Replace `InvalidOperationException` and `ArgumentException` in domain methods with `BusinessRuleException` (422) and `ValidationException` (400), or explicitly map domain exceptions in `GlobalExceptionHandler`.

### 1.2 Beneficiary PII Exposed in Plaintext Inside `audit.audit_logs` (`Participants` + `MEAL`)
- **Files:** `Participants.Domain/Entities/Participant.cs`, `HouseholdMember.cs`, `MEAL.Domain/Entities/GesiAssessment.cs`, `Host/Audit/AuditConfiguration.cs`
- **Problem:** `Participant` stores high-sensitivity humanitarian PII—`IdNumber` (National ID), `Phone`, `Email`, `DateOfBirth`, `Gender`, `Address`, `VulnerabilityScore`, `PhotoUrl`—and inherits `AuditableEntity`. Because `AuditSaveChangesInterceptor` serializes all properties raw into `audit.audit_logs` (which has no RLS and no field-level encryption), every beneficiary registration and edit copies sensitive PII into the audit table.
- **Fix:** Add an `[AuditRedact]` / `[PersonalData]` attribute respected by `AuditSaveChangesInterceptor` to mask PII columns (`IdNumber`, `Phone`, `Address`, `DateOfBirth`, `VulnerabilityScore`), and enforce strict RLS/access controls on `audit.audit_logs`.

### 1.3 Beneficiary Code Race Condition & Zero Duplicate-Enrollment Guard (`Participants`)
- **File:** `Participants.Application/Participants/Commands/RegisterParticipant/RegisterParticipantCommandHandler.cs:19-28`
- **Problem:**
  ```csharp
  var sequenceNumber = await _db.Participants.CountAsync(ct) + 1;
  var code = $"ETHEL-P-{sequenceNumber:D6}";
  ```
  1. **Concurrency race:** Simultaneous field registrations compute identical `ETHEL-P-XXXXXX` codes.
  2. **Soft-delete collision:** `CountAsync()` excludes soft-deleted rows, so deleting one participant causes the next registration to reuse an existing `ParticipantCode`.
  3. **No duplicate-beneficiary prevention:** Never checks whether a beneficiary with the same `IdNumber`, `Phone`, or `(FirstName, LastName, DateOfBirth)` already exists in the organization—leaving NGO aid distribution vulnerable to duplicate enrollment.
- **Fix:** Generate `ParticipantCode` from a PostgreSQL `SEQUENCE` (or per-tenant atomic counter table), add a unique index on `(OrganizationId, ParticipantCode)`, and enforce duplicate-beneficiary checks on `IdNumber` / `(FullName, DateOfBirth)` with an explicit override workflow.

### 1.4 Five `Projects` Child Tables Lack Both EF Core Tenant Filters and RLS Isolation
- **Files:** `Projects.Domain/Entities/{IndicatorTarget,ProjectInterventionArea,ProjectPhase,ProjectRevision,ProjectTeamMember}.cs`, `DbUp/Scripts/0009_projects_rls_policies.sql`
- **Problem:** None of these 5 entities have an `OrganizationId` property (so `MultiTenantDbContext` applies no global query filter), **and** `0009_projects_rls_policies.sql` sets `USING (true)` on all 5 tables. Similarly, `ReportTemplateSection` in `Reporting` lacks `OrganizationId`, and `0011_reporting`, `0012_meal`, and `0013_participants` all omit `FORCE ROW LEVEL SECURITY`.
- **Fix:** Add `OrganizationId` (or `EXISTS` parent-join RLS policies with `FORCE ROW LEVEL SECURITY` + `WITH CHECK`) to all child tables in `Projects` and `Reporting`, and add `FORCE ROW LEVEL SECURITY` to `0011`, `0012`, and `0013`.

### 1.5 Completely Disconnected Program Lifecycle (`0` Outbox / Integration Events)
- **Files:** All 107 handlers across `Projects`, `Planning`, `MEAL`, `Participants`, and `Reporting`
- **Problem:** **Zero** handlers publish or consume any of the 11 lifecycle integration events declared in `NGO.PMS.Contracts` (`ProjectCreated`, `ProjectApproved`, `ProjectClosed`, `BudgetAllocated`, `ProjectMemberAdded`, `AnnualPlanApproved`, `QuarterlyPlanApproved`, `IndicatorValueRecorded`, `EvaluationCompleted`, `ParticipantEnrolled`, `ParticipantGraduated`, `ReportSubmitted`, `ReportApproved`). Worse, `Projects` defines `Indicator` + `IndicatorTarget` while `MEAL` independently defines `MealIndicator` + `IndicatorMeasurement` with zero synchronization—splitting logframe targets from M&E actuals.
- **Fix:** Establish a single source of truth for Indicators (or synchronize via outbox integration events) and wire `IOutboxWriter<TDbContext>` into key lifecycle transitions (`ProjectApproved`, `AnnualPlanApproved`, `IndicatorValueRecorded`, `ParticipantGraduated`, `ReportApproved`).

### 1.6 Stubbed Reporting Exports & Unreachable Export Service (`Reporting`)
- **Files:** `Reporting.Infrastructure/Services/ReportExportService.cs:14-30`, `Reporting.API/Controllers/ReportsController.cs`
- **Problem:** `ReportExportService` returns literal UTF-8 strings (`"PDF Report Placeholder — Report ID: ..."`) for PDF, Excel, and Word exports—and `ReportsController` does not even expose export endpoints wired to it.
- **Fix:** Implement real export generation (QuestPDF, ClosedXML, Open XML SDK) and expose `[HttpGet("{id:guid}/export")]` with format validation and streaming responses.

---

## 2. P1 High-Severity Flaws

| # | Flaw | Location | Detail & Fix |
| :--- | :--- | :--- | :--- |
| **2.1** | **Zero `CancellationToken` across all 19 controllers (108 endpoints)** | All 19 `*Controller.cs` in Phase 3 | Every action omits `CancellationToken ct` and calls `_sender.Send(...)` without it. Aborted client requests keep PostgreSQL queries running and exhaust connection pools. |
| **2.2** | **68.5% of write commands lack FluentValidation validators** | `Planning` (2/10), `MEAL` (2/15), `Participants` (2/13), `Reporting` (2/11), `Projects` (15/24) | 50 of 73 commands bypass `ValidationBehavior` completely, pushing validation into domain constructors (which then throw unmapped `ArgumentException` -> HTTP 500). |
| **2.3** | **Wrong `BurnRate` formula & ledger-disconnected financial summary** | `Reporting.Application/Reports/Queries/GetFinancialSummary/GetFinancialSummaryQueryHandler.cs:35-44` | `BurnRate` uses the exact same formula as `BudgetUtilizationRate` (`totalActual / totalPlanned * 100`) instead of time-based burn velocity, and aggregates self-reported numbers typed on narrative reports instead of `FundAccounting` actuals. |
| **2.4** | **Read-only users can mutate reports via comments** | `Reporting.API/Controllers/ReportsController.cs:111-116` | `[HttpPost("{id:guid}/comments")]` requires only `[RequirePermission("reporting.reports.read")]`, allowing read-only viewers to post comments. Should require a write/comment permission. |
| **2.5** | **6 Phase 3 routes bypass `ModuleAccessMiddleware` + missing permission seed** | `Host/Middleware/ModuleAccessMiddleware.cs`, `InterventionAreasController.cs` | Routes `outputs`, `outcomes`, `gesi-assessments`, `lessons-learned`, `graduation-tracking`, and `report-templates` bypass tenant module gating. `projects.interventionareas.delete` is missing from `DbUp/SeedData/` (403 for all non-SuperAdmins). |
| **2.6** | **Unbounded `pageSize` on list queries** | Multiple controllers (`ReportsController.List`, etc.) | List endpoints pass caller-supplied `pageSize` directly to queries without validating or capping it in controllers/handlers (unless using `PaginatedQuery` base). Verify every list query caps `pageSize <= 100`. |

---

## 3. P2 Medium Flaws, Nonsense & Architectural Smells

1. **Silent cross-schema coupling via `ProjectUserView` (`Projects.Domain/Entities/ProjectUserView.cs`):** Maps a read-only EF entity directly onto `identity.users`. While this avoids a `.csproj` reference (passing ArchUnit), any column rename in `Identity` will break `Projects` at runtime.
2. **Duplicated Indicator Domain (`Projects.Indicator` vs `MEAL.MealIndicator`):** Two separate indicator models with overlapping fields (`Baseline`, `Target`, `UnitOfMeasurement`) create data entry duplication and reporting drift for NGO M&E teams.
3. **Missing `AsNoTracking()` on read-heavy reporting queries (`GetFinancialSummaryQueryHandler.cs:23`):** Loads full tracked `Report` entities into EF Core's change tracker just to sum three decimal columns instead of projecting with `.AsNoTracking().Select(...)` or SQL `SUM()` aggregation.
4. **No optimistic concurrency (`xmin`) on collaborative entities:** `Project`, `PlanEntry`, `MealPlan`, `Participant`, and `Report` have no concurrency tokens, allowing concurrent edits to overwrite sections, budgets, or approval statuses silently.
5. **Test depth:** While Phase 3 has 134 `[Fact]`/`[Theory]` tests across the 5 modules, none test multi-tenant isolation on child tables, concurrent `RegisterParticipant` code generation, or HTTP status-code mapping of domain rule failures.

---

## Phase 3 Remediation Checklist

- [ ] Replace raw `InvalidOperationException` / `ArgumentException` in all Phase 3 domain entities with `BusinessRuleException` / `ValidationException` (or map them in `GlobalExceptionHandler`)
- [ ] Add `CancellationToken ct` to all 108 controller actions across all 19 Phase 3 controllers
- [ ] Redact `Participant` and `HouseholdMember` PII (`IdNumber`, `Phone`, `Address`, `DateOfBirth`, `VulnerabilityScore`) in `AuditSaveChangesInterceptor`
- [ ] Replace `CountAsync() + 1` in `RegisterParticipantCommandHandler` with a PostgreSQL sequence and add duplicate-beneficiary detection
- [ ] Add `OrganizationId` (or parent-join RLS) + `FORCE ROW LEVEL SECURITY` to the 5 `Projects` child tables, `ReportTemplateSection`, and scripts `0011`, `0012`, `0013`
- [ ] Add FluentValidation validators for the 50 unvalidated commands across `Planning`, `MEAL`, `Participants`, `Reporting`, and `Projects`
- [ ] Fix `GetFinancialSummaryQueryHandler` (`BurnRate` time-based calculation, `.AsNoTracking()` SQL aggregation) and restrict `ReportsController.AddComment` to a write/comment permission
- [ ] Implement real PDF/Excel/Word export in `ReportExportService` and expose the export endpoint on `ReportsController`
- [ ] Reconcile `Projects.Indicator` vs `MEAL.MealIndicator` and wire core lifecycle integration events through `IOutboxWriter`
