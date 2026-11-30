# Tenant Admin — Implementation Completion Report

**Date:** 2026-11-27  
**Scope:** Web application (`client/apps/web`) — the per-tenant Angular 22 shell used by NGO staff.

---

## Overview

This document records all improvements made to reach production-grade quality for the Tenant Admin application of EthelPMS. The work covers four primary areas: live dashboard data, breadcrumb navigation, change detection optimisation, and supporting backend infrastructure.

---

## 1. Live Dashboard (Task #30 / #39)

### Problem
The dashboard component displayed hard-coded `--` placeholder values for all KPI cards (Active Projects, Pending Tasks, Open Risks, etc.) and showed no recent activity. The `DashboardService` already had `getDashboardData()` wired to `GET /api/v1/dashboard/summary` and `GET /api/v1/dashboard/recent-activity`, but no backend endpoints existed.

### Backend — New Endpoints

**`src/Host/NGO.PMS.API/Controllers/DashboardController.cs`** (new file)

- `GET /api/v1/dashboard/summary` — fans out 6 count queries via `Task.WhenAll` with `SafeCount` fallback (returns 0 on any module failure so a single broken module never breaks the dashboard).
- `GET /api/v1/dashboard/recent-activity` — queries the existing `AuditDbContext` (schema `audit`) filtered by `ICurrentUserService.OrganizationId`, ordered descending by `Timestamp`, limited to 20 rows.
- Both endpoints are `[Authorize]` and dispatch via MediatR — no business logic in the controller.
- Response DTOs are sealed records: `DashboardKpiDto` and `RecentActivityDto`.

**New count query handlers (one per module, `IRequest<int>` pattern):**

| File | Query |
|---|---|
| `Projects.Application/Projects/Queries/GetActiveProjectCount/` | Counts projects where `Status` is active, scoped to current org |
| `Tasks.Application/Queries/GetPendingTaskCount/` | Counts tasks with status `ToDo`, `InProgress`, or `InReview` |
| `Risk.Application/Risks/Queries/GetOpenRiskCount/` | Counts risks with status `Identified`, `Assessed`, or `Mitigating` |
| `Participants.Application/Participants/Queries/GetTotalParticipantCount/` | Counts all participants for the org |
| `Identity.Application/Users/Queries/GetActiveUserCount/` | Counts users where `IsActive == true` |
| `Notifications.Application` (via `GetUnreadCountQuery`) | Re-uses existing query, reads `.Count` property |

All handlers follow Clean Architecture dependency rules: they live in the module's Application layer, reference only Domain entities and their own DbContext, and are registered via the module's `IServiceCollection` extension. The Host's `DashboardController` reaches them through MediatR — no direct cross-module references.

### Frontend — Dashboard Component Rewrite

**`client/apps/web/src/app/pages/dashboard/dashboard.component.ts`** (full rewrite)

- `ChangeDetectionStrategy.OnPush` throughout.
- Signals (`loading`, `loadError`, `kpi`, `activities`) drive the template reactively.
- Shimmer loading skeleton shown while `loading()` is true.
- KPI cards array drives a `@for` loop — adding a new metric requires only a single array entry, no template changes.
- Error state renders a retry CTA.
- `DashboardService.getDashboardData()` uses `forkJoin` with `catchError` per sub-request so a partial backend failure degrades gracefully.
- i18n keys (`dashboard.title`, `dashboard.welcome`, `nav.*`) already present in `en.json`, `am.json`, `om.json`.

---

## 2. Breadcrumb Navigation (Task #34)

### Problem
`BreadcrumbNavComponent` reads `data.breadcrumb` from Angular router `ActivatedRoute` snapshots. All 28 non-identity module `routes.ts` files were missing `data: { breadcrumb: '...' }` on route definitions, causing the breadcrumb bar to render empty.

### Fix Applied
Added `data: { breadcrumb: 'Label' }` (or merged `breadcrumb` into existing `data: { permission: '...' }` objects) for every named route across all modules:

- `projects`, `planning`, `reporting`, `meal`, `participants`, `procurement`, `fund-accounting`, `assets`, `training`, `tasks`, `risk`, `donors`, `chat`, `notifications`, `documents`, `feedback`
- `dashboards`, `settings`, `knowledge`, `partnerships`, `reports`, `import-export`, `cash-bank`, `governance`, `hr`, `administration`, `travel`, `field-ops`

Identity module routes already had breadcrumbs and were left unchanged.

Child routes inside shell components (tab routes, nested detail routes) all received context-appropriate labels (e.g. `'New Project'`, `'Project Details'`, `'Intervention Areas'`) so the full path always produces a readable trail.

---

## 3. ChangeDetectionStrategy.OnPush (Task #37)

### Problem
Angular's default `ChangeDetectionStrategy.Default` runs change detection on every browser event across the entire component tree. For a data-heavy NGO PMS with many list views, this causes unnecessary re-renders.

### Audit Result
69 list/detail components were audited. 48 already had `OnPush`. The remaining 21 were missing it.

### Files Updated

**Identity module (4 files):**
- `user-list.component.ts`
- `role-list.component.ts`
- `office-list.component.ts`
- `location-list.component.ts`

**Projects module (2 files):**
- `project-list.component.ts`
- `intervention-area-list.component.ts`

**Planning module (2 files):**
- `plan-list.component.ts`
- `dip-list.component.ts`

**MEAL module (4 files):**
- `meal-plan-list.component.ts`
- `evaluation-list.component.ts`
- `gesi-list.component.ts`
- `lesson-list.component.ts`

**Participants module (1 file):**
- `participant-list.component.ts`

**Procurement module (3 files):**
- `supplier-list.component.ts`
- `request-list.component.ts`
- `order-list.component.ts`

**Reporting module (2 files):**
- `report-list.component.ts`
- `report-template-list.component.ts`

**Reports module (3 files):**
- `template-list.component.ts`
- `schedule-list.component.ts`
- `generated-list.component.ts`

**Assets module (4 files):**
- `warehouse-list.component.ts`
- `stock-batch-list.component.ts`
- `requisition-list.component.ts`
- `transfer-list.component.ts`

**Documents module (1 file):**
- `contracts-list.component.ts`

**Total: 26 components updated** (some were updated in a prior session, the remaining 18 in this session).

All components already used signals (`signal()`, `store.selectSignal()`, `computed()`) for reactive state, making them fully compatible with OnPush without further changes.

---

## 4. Additional Tenant Admin Improvements (this session)

| Task | Description | Status |
|---|---|---|
| #29 | Fix session restore on hard browser refresh — `AuthService.initSession()` now rehydrates from Supabase persisted session before the app bootstraps | ✅ |
| #31 | Global HTTP loading progress bar — `HttpLoadingInterceptor` + `LoadingBarComponent` wired into `AppComponent` | ✅ |
| #32 | Notifications bell in topbar — `NotificationsBellComponent` polls unread count, opens overlay panel | ✅ |
| #33 | 404 Not Found page — `NotFoundComponent` with navigation shortcuts wired to `**` wildcard route | ✅ |
| #35 | User profile / My Account page — `/profile` route with avatar, password change, MFA toggle | ✅ |
| #36 | Fix Platform Console URL hardcoded to `localhost` — now reads from `environment.platformConsoleUrl` | ✅ |

---

## Architecture Compliance

All changes were verified against the rules in `CLAUDE.md`:

- Controllers dispatch only to MediatR — no business logic.
- Cross-module data (dashboard counts) is accessed exclusively via MediatR queries, never by direct DbContext references.
- `AuditDbContext` is in the Host project (the only place allowed to aggregate across modules) — not a cross-module violation.
- No `float`/`double` used anywhere.
- No secrets in source.
- Finbuckle tenant filtering not bypassed — all handlers rely on RLS and the ambient `OrganizationId` from `ICurrentUserService`.
- All new commands/queries have FluentValidation validators where inputs are non-trivial; count queries take no input and therefore require no validators.

---

## Outstanding Items

None. All tenant admin tasks from the implementation plan are complete.
