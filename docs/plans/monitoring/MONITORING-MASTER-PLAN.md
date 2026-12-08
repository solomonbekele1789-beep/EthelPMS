# EthelPMS — Centralized Observability, System Health & Incident Management
## Master Implementation Plan & Progress Tracker

**Version:** 1.0
**Date:** December 8, 2026
**Module:** Monitoring
**Scope:** New module — SuperAdmin platform only
**Storage:** PostgreSQL (`monitoring` schema, Option A)
**Instrumentation:** OpenTelemetry SDK → custom PostgreSQL exporter (migration-ready)

> **How to use this plan:**
> Work through stages in order. Tick `[x]` when each item is fully done.
> Reference backend detail in `backend/monitoring/MONITORING-BACKEND.md`
> Reference frontend detail in `frontend/monitoring/MONITORING-FRONTEND.md`
> Do not begin a stage until the previous stage's checklist is complete.

---

## Stage Progress Overview

| Stage | Title | Backend | Frontend | Status |
|-------|-------|---------|----------|--------|
| 1 | Module scaffold + DB schema | [ ] | — | Not started |
| 2 | OTel instrumentation + ingestion pipeline | [ ] | — | Not started |
| 3 | Incident correlation engine | [ ] | — | Not started |
| 4 | Health check infrastructure | [ ] | — | Not started |
| 5 | Incident domain + application layer | [ ] | — | Not started |
| 6 | Monitoring API (controllers + permissions) | [ ] | — | Not started |
| 7 | Notifications integration | [ ] | — | Not started |
| 8 | Frontend — Angular module scaffold | — | [ ] | Not started |
| 9 | Frontend — System Health Overview page | — | [ ] | Not started |
| 10 | Frontend — Tenant Health Overview page | — | [ ] | Not started |
| 11 | Frontend — Incident List page | — | [ ] | Not started |
| 12 | Frontend — Incident Detail page | — | [ ] | Not started |
| 13 | Frontend — Platform/Multi-Tenant view | — | [ ] | Not started |
| 14 | Proactive threshold monitoring | [ ] | [ ] | Not started |
| 15 | Testing scenarios | [ ] | [ ] | Not started |

---

## Stage 1 — Module Scaffold + Database Schema

### 1.1 Project structure

- [ ] Create `src/Modules/Monitoring/` directory
- [ ] Create `NGO.PMS.Monitoring.Domain` class library project
- [ ] Create `NGO.PMS.Monitoring.Application` class library project
- [ ] Create `NGO.PMS.Monitoring.Infrastructure` class library project
- [ ] Create `NGO.PMS.Monitoring.API` class library project
- [ ] Add all four projects to `EthelPMS.slnx`
- [ ] Add `Directory.Build.props` MSBuild imports to each project (inherits version variables)
- [ ] Wire dependency references:
  - Domain → SharedKernel
  - Application → Domain + Contracts
  - Infrastructure → Application
  - API → Infrastructure + Application
- [ ] Add `Monitoring.API` to Host's `Program.cs` module registration

### 1.2 Domain entities

- [ ] `SystemEvent.cs` — raw captured telemetry entry
  - `Id`, `TenantId?`, `Fingerprint`, `EventCategory`, `Severity`, `Scope`
  - `TraceId`, `SpanId`, `CorrelationId`
  - `Module`, `Endpoint`, `HttpStatusCode?`
  - `ExceptionType`, `ErrorCode`, `ErrorMessage`, `StackTrace`
  - `IsProcessed`, `OccurredAt`
- [ ] `Incident.cs` — grouped, lifecycle-managed incident
  - `Id`, `IncidentNumber` (human-readable: INC-0001)
  - `Title`, `Scope`, `Severity`, `Status`, `Category`
  - `AffectedModule`, `AffectedEndpoint`
  - `PrimaryErrorCode`, `PrimaryExceptionType`
  - `ErrorDescription`, `SuspectedRootCause`
  - `EmergencyRecommendation`, `PermanentRecommendation`
  - `FirstOccurrenceAt`, `LastOccurrenceAt`, `ResolvedAt?`
  - `OccurrenceCount`, `AffectedTenantCount`
  - `AssignedTo?`, `AcknowledgedAt?`
  - `Fingerprint`
  - `OrganizationId?` (NULL = platform/multi-tenant incident)
  - Domain methods: `Acknowledge()`, `Assign(userId)`, `Investigate()`, `Resolve()`, `Reopen()`
- [ ] `IncidentOccurrence.cs` — link between SystemEvent and Incident
  - `Id`, `IncidentId`, `SystemEventId`, `TenantId?`, `OccurredAt`
- [ ] `IncidentNote.cs` — investigation notes
  - `Id`, `IncidentId`, `Content`, `CreatedBy`, `CreatedAt`
- [ ] `HealthCheckResult.cs` — periodic infrastructure snapshot
  - `Id`, `CheckName`, `CheckType`, `Status`, `Description`, `DurationMs`, `CheckedAt`, `PreviousStatus`
- [ ] `AlertThreshold.cs` — configurable thresholds for proactive monitoring
  - `Id`, `MetricName`, `WarningThreshold`, `CriticalThreshold`
  - `EvaluationWindowMinutes`, `ConsecutiveBreachesForIncident`, `IsEnabled`

### 1.3 Enumerations

- [ ] `IncidentSeverity.cs` — `Critical | High | Medium | Low | Informational`
- [ ] `IncidentScope.cs` — `TenantSpecific | MultiTenant | Platform`
- [ ] `IncidentStatus.cs` — `New | Acknowledged | Investigating | InProgress | Resolved | Reopened`
- [ ] `SystemEventCategory.cs` — `Exception | HttpError | DbError | AuthFailure | JobFailure | SlowQuery | HealthDegradation | ThresholdBreach`
- [ ] `HealthCheckType.cs` — `Database | Api | Worker | Infrastructure | External`
- [ ] `HealthStatus.cs` — `Healthy | Degraded | Unhealthy | Unknown`

### 1.4 DbUp migration

- [ ] `0044_monitoring_schema.sql`
  - `CREATE SCHEMA IF NOT EXISTS monitoring`
  - `monitoring.system_events` table with all columns + indexes on `(fingerprint, is_processed, occurred_at)`
  - `monitoring.incidents` table + sequence for `incident_number` + indexes on `(fingerprint, status, severity)`
  - `monitoring.incident_occurrences` table + FK to both tables
  - `monitoring.incident_notes` table + FK to incidents
  - `monitoring.health_check_results` table + index on `(check_name, checked_at DESC)`
  - `monitoring.alert_thresholds` table
  - Seed default alert thresholds (DB connections: warn 70%, critical 90%; memory: warn 75%, critical 90%; disk: warn 80%, critical 95%)
- [ ] Grant DML on `monitoring` schema to `ethelpms_app` role (add to migration 0043 or as separate step)

### 1.5 EF Core configuration

- [ ] `MonitoringDbContext.cs` with `HasDefaultSchema("monitoring")`
  - **No RLS** — this context is used exclusively by SuperAdmin, not filtered by TenantId
- [ ] `SystemEventConfiguration.cs`
- [ ] `IncidentConfiguration.cs` — includes sequence for `IncidentNumber`
- [ ] `IncidentOccurrenceConfiguration.cs`
- [ ] `IncidentNoteConfiguration.cs`
- [ ] `HealthCheckResultConfiguration.cs`
- [ ] `AlertThresholdConfiguration.cs`

**Stage 1 exit criteria:** `dotnet build EthelPMS.slnx` passes, migration 0044 applies cleanly.

---

## Stage 2 — OpenTelemetry Instrumentation + Ingestion Pipeline

### 2.1 NuGet packages (add to `Directory.Build.props`)

- [ ] `OpenTelemetry.Extensions.Hosting` — SDK hosting integration
- [ ] `OpenTelemetry.Instrumentation.AspNetCore` — HTTP request spans
- [ ] `OpenTelemetry.Instrumentation.EntityFrameworkCore` — EF Core query spans
- [ ] `OpenTelemetry.Instrumentation.Http` — outbound HttpClient spans
- [ ] `OpenTelemetry.Extensions.Logging` — ILogger → OTel bridge (enriches existing log calls with TraceId/SpanId)

### 2.2 OTel SDK configuration in `Program.cs`

- [ ] `AddOpenTelemetry()` with:
  - `WithTracing(builder => ...)` — ASP.NET Core + EF Core + HttpClient sources
  - `WithMetrics(builder => ...)` — ASP.NET Core + runtime metrics
  - `WithLogging(builder => ...)` — ILogger bridge
- [ ] Add `MonitoringActivityProcessor` as custom `ActivityProcessor`
- [ ] Add `MonitoringLogExporter` as custom `BaseExporter<LogRecord>`

### 2.3 Ingestion channel (non-blocking write path)

- [ ] `IEventIngestionChannel.cs` interface with `TryWrite(SystemEventDto dto)`
- [ ] `EventIngestionChannel.cs` — `System.Threading.Channels.Channel<SystemEventDto>` (bounded capacity: 10,000; drop oldest on overflow)
- [ ] `SystemEventIngestionService.cs` (IHostedService)
  - Drains channel in a loop
  - Batch-inserts (up to 50 events) to `monitoring.system_events` via `MonitoringDbContext`
  - On shutdown: flushes remaining items with 5s timeout
- [ ] Register both as singletons in DI

### 2.4 OTel custom processors

- [ ] `MonitoringActivityProcessor.cs` (inherits `BaseActivityProcessor`)
  - In `OnEnd(Activity activity)`: tail-based sampling
    - **Capture** if `activity.Status == ActivityStatusCode.Error`
    - **Capture** if `activity.Duration > ConfiguredSlowSpanThreshold` (default: 2s)
    - **Capture** if HTTP status ≥ 400 (read from `activity.GetTagItem("http.status_code")`)
    - **Skip** `OperationCanceledException` / `TaskCanceledException` tagged activities
    - **Skip** successful, fast spans
  - Maps `Activity` → `SystemEventDto` with TenantId from `ITenantInfo`
  - Calls `IEventIngestionChannel.TryWrite(dto)`
- [ ] `MonitoringLogExporter.cs` (inherits `BaseExporter<LogRecord>`)
  - Captures only `LogLevel.Warning` and above
  - Skips structured log messages from monitoring internals (avoid feedback loop)
  - Maps `LogRecord` → `SystemEventDto`
  - Calls `IEventIngestionChannel.TryWrite(dto)`

### 2.5 GlobalExceptionHandler integration

- [ ] In `GlobalExceptionHandler.TryHandleAsync`, after mapping exception to status code:
  - Skip `OperationCanceledException`
  - Write a `SystemEventDto` to `IEventIngestionChannel` for all other exceptions
  - Include: TenantId, TraceId from `Activity.Current`, exception type, stack trace, endpoint from `httpContext.Request`

### 2.6 MediatR monitoring behavior

- [ ] `MonitoringBehavior<TRequest, TResponse>.cs` (implements `IPipelineBehavior<,>`)
  - Wraps handler execution in try/catch
  - On exception: extract module name from request type's namespace, write to channel
  - On slow handler (> 3s): write slow-query-equivalent event
  - **Never rethrow** — monitoring must not interfere with normal exception propagation
- [ ] Register behavior in `Program.cs` AFTER `ValidationBehavior` (order matters)

### 2.7 Tenant context propagation

- [ ] `MonitoringEnrichmentMiddleware.cs`
  - On each request: set OTel `Activity.Current?.SetTag("tenant.id", tenantId)` and `Baggage.SetBaggage("tenant.id", tenantId)`
  - Register in pipeline before MediatR dispatch

**Stage 2 exit criteria:** Triggering a 500 error creates a row in `monitoring.system_events`. Successful fast requests do not.

---

## Stage 3 — Incident Correlation Engine

### 3.1 Fingerprinting

- [ ] `ErrorFingerprinter.cs`
  - Input: `(exceptionType, module, endpoint, httpStatusCode?)`
  - Output: SHA-256 hash (truncated to 16 hex chars)
  - Fingerprint stored on `SystemEvent` and `Incident`
  - Same exception type + module + endpoint → same fingerprint regardless of tenant

### 3.2 Scope classifier

- [ ] `ScopeClassifier.cs`
  - Counts distinct `TenantId` values in unprocessed events for a fingerprint within last 10 minutes
  - 1 tenant → `TenantSpecific`
  - 2–N tenants where N < 50% of active tenants → `MultiTenant`
  - ≥ 50% of active tenants OR `TenantId` is NULL → `Platform`
  - Reads active tenant count from `platform.tenants` (cross-schema read, SuperAdmin context)

### 3.3 Severity classifier

- [ ] `SeverityClassifier.cs`
  - Rules table (exception type → severity):
    - `OutOfMemoryException`, `StackOverflowException` → Critical
    - `DbUpdateException` with connection errors → High
    - HTTP 500 on financial endpoints → High
    - HTTP 500 all others → Medium
    - HTTP 400/422 → Low
    - Slow span only → Informational
  - Rules are extensible via `Dictionary<string, IncidentSeverity>`

### 3.4 Recommendation engine

- [ ] `RecommendationEngine.cs`
  - Maps `(exceptionType, module, eventCategory)` to `(emergencyFix, permanentFix)` text
  - Examples:
    - `DbUpdateConcurrencyException` → Emergency: "Reload and retry the operation" / Permanent: "Review optimistic concurrency configuration"
    - DB connection failure → Emergency: "Check connection pool limits and restart connection pool" / Permanent: "Audit connection lifecycle in DbContext"
    - `AuthorizationException` → Emergency: "Verify user permissions and role assignments" / Permanent: "Review RBAC permission grant logic"
    - Slow query → Emergency: "Check for missing indexes or parameter sniffing" / Permanent: "Add query plan analysis to review process"
  - Falls back to generic recommendations when no specific rule matches

### 3.5 Correlation job

- [ ] `CorrelateEventsJob.cs` (Hangfire recurring job, every 60 seconds)
  - Load unprocessed `system_events` in batches of 500
  - Group by fingerprint
  - For each fingerprint group:
    - Determine scope via `ScopeClassifier`
    - Look up existing open incident with same fingerprint
    - If exists: increment `OccurrenceCount`, update `LastOccurrenceAt`, update `AffectedTenantCount`, add `IncidentOccurrence` rows
    - If not exists: create new `Incident` with severity from `SeverityClassifier`, recommendations from `RecommendationEngine`
    - If resolved incident matches fingerprint: Reopen it
  - Mark all processed `system_events` as `IsProcessed = true`
  - Register as Hangfire `RecurringJob` in `MonitoringInfrastructureExtensions`
- [ ] `IncidentCorrelationResult.cs` — value object returned by correlation logic (testable unit)

**Stage 3 exit criteria:** Two concurrent exceptions with the same fingerprint produce one incident with `OccurrenceCount = 2`, not two separate incidents.

---

## Stage 4 — Health Check Infrastructure

### 4.1 ASP.NET Core health checks

- [ ] `AddHealthChecks()` in `Program.cs` with:
  - `AddNpgsql(connectionString)` — database availability
  - `AddHangfire(options => ...)` — background job processor health
  - `AddCheck<DiskSpaceHealthCheck>("disk_space")`
  - `AddCheck<MemoryHealthCheck>("memory")`
- [ ] `DiskSpaceHealthCheck.cs` — checks drive free space against configurable threshold
- [ ] `MemoryHealthCheck.cs` — checks GC memory pressure
- [ ] Expose `/health` endpoint (health check middleware, excluded from auth)
- [ ] Expose `/health/ready` and `/health/live` endpoints separately

### 4.2 Health check poller job

- [ ] `HealthCheckPollerJob.cs` (Hangfire recurring, every 60 seconds)
  - Calls `IHealthCheckService.CheckHealthAsync()`
  - For each `HealthReportEntry`:
    - Write `HealthCheckResult` to DB
    - If status degraded from previous → write `SystemEventDto` to ingestion channel with category `HealthDegradation`
    - If status recovered → update latest result, do not trigger event
  - Stores `PreviousStatus` by comparing with last stored result for that `CheckName`
- [ ] `SystemHealthAggregator.cs`
  - Reads latest `HealthCheckResult` per check name
  - Computes `OverallPlatformStatus` (worst of all checks)
  - Returns `SystemHealthSummaryDto`

**Stage 4 exit criteria:** Health check results accumulate in DB every 60s. Pulling the DB plug triggers a `HealthDegradation` event within 2 minutes.

---

## Stage 5 — Incident Domain + Application Layer

### 5.1 Commands + handlers + validators

- [ ] `AcknowledgeIncidentCommand` + `AcknowledgeIncidentCommandHandler` + validator (NotEmpty IncidentId)
- [ ] `AssignIncidentCommand` + `AssignIncidentCommandHandler` + validator (NotEmpty IncidentId, AssignedTo)
- [ ] `StartInvestigationCommand` + `StartInvestigationCommandHandler`
- [ ] `ResolveIncidentCommand` + `ResolveIncidentCommandHandler` + validator (optional ResolutionNote)
- [ ] `ReopenIncidentCommand` + `ReopenIncidentCommandHandler` + validator
- [ ] `AddIncidentNoteCommand` + `AddIncidentNoteCommandHandler` + validator (NotEmpty Content, MaxLength 2000)
- [ ] `UpdateAlertThresholdCommand` + handler + validator (GreaterThan 0 for threshold values)

### 5.2 Queries + handlers

- [ ] `GetIncidentsQuery` (paginated + filtered) + handler
  - Filters: `scope?`, `severity?`, `status?`, `module?`, `tenantId?`, `fromDate?`, `toDate?`, `searchTerm?`
  - Returns `PagedResult<IncidentSummaryDto>`
- [ ] `GetIncidentDetailQuery` + handler → `IncidentDetailDto` (includes occurrences + notes)
- [ ] `GetSystemHealthSummaryQuery` + handler → `SystemHealthSummaryDto`
- [ ] `GetTenantHealthQuery` (all tenants + their active incident counts) + handler → `List<TenantHealthDto>`
- [ ] `GetPlatformHealthDashboardQuery` + handler → `PlatformHealthDashboardDto` (aggregates everything)
- [ ] `GetAlertThresholdsQuery` + handler → `List<AlertThresholdDto>`

### 5.3 DTOs

- [ ] `SystemEventDto.cs` (ingestion-side DTO, not API-facing)
- [ ] `IncidentSummaryDto.cs` — list row
- [ ] `IncidentDetailDto.cs` — full detail including occurrences, notes, recommendations
- [ ] `IncidentOccurrenceDto.cs`
- [ ] `IncidentNoteDto.cs`
- [ ] `SystemHealthSummaryDto.cs` — per-component status + overall status
- [ ] `TenantHealthDto.cs` — tenant id/name + status + active incident count
- [ ] `PlatformHealthDashboardDto.cs` — aggregated view combining health + incidents
- [ ] `AlertThresholdDto.cs`

**Stage 5 exit criteria:** Unit tests for `ScopeClassifier`, `SeverityClassifier`, `RecommendationEngine`, and `Incident` domain methods pass.

---

## Stage 6 — Monitoring API

### 6.1 Permission constants

- [ ] `MonitoringPermissions.cs`
  - `monitoring.incidents.view`
  - `monitoring.incidents.manage` (ack, assign, resolve, notes)
  - `monitoring.health.view`
  - `monitoring.thresholds.manage`
- [ ] Add permissions to SuperAdmin role seed data

### 6.2 Controllers

- [ ] `IncidentsController.cs` — base route `/api/monitoring/incidents`
  - `GET /` — `GetIncidentsQuery` (paginated + filtered) — requires `monitoring.incidents.view`
  - `GET /{id}` — `GetIncidentDetailQuery` — requires `monitoring.incidents.view`
  - `POST /{id}/acknowledge` — `AcknowledgeIncidentCommand` — requires `monitoring.incidents.manage`
  - `POST /{id}/assign` — `AssignIncidentCommand` — requires `monitoring.incidents.manage`
  - `POST /{id}/investigate` — `StartInvestigationCommand` — requires `monitoring.incidents.manage`
  - `POST /{id}/resolve` — `ResolveIncidentCommand` — requires `monitoring.incidents.manage`
  - `POST /{id}/reopen` — `ReopenIncidentCommand` — requires `monitoring.incidents.manage`
  - `POST /{id}/notes` — `AddIncidentNoteCommand` — requires `monitoring.incidents.manage`
- [ ] `SystemHealthController.cs` — base route `/api/monitoring/health`
  - `GET /summary` — `GetSystemHealthSummaryQuery` — requires `monitoring.health.view`
  - `GET /tenants` — `GetTenantHealthQuery` — requires `monitoring.health.view`
  - `GET /dashboard` — `GetPlatformHealthDashboardQuery` — requires `monitoring.health.view`
- [ ] `AlertThresholdsController.cs` — base route `/api/monitoring/thresholds`
  - `GET /` — `GetAlertThresholdsQuery`
  - `PUT /{id}` — `UpdateAlertThresholdCommand`
- [ ] All controllers: use `HttpContext.RequestAborted` in every `_sender.Send()` call

### 6.3 Host registration

- [ ] Add `MonitoringModule.Register(services, configuration)` extension method
- [ ] Call from `Program.cs`
- [ ] Add `MonitoringDbContext` to EF Core registration
- [ ] Register Hangfire recurring jobs (`CorrelateEventsJob`, `HealthCheckPollerJob`)

**Stage 6 exit criteria:** All endpoints return correct responses in Swagger. Build: 0 errors, 0 warnings.

---

## Stage 7 — Notifications Integration

### 7.1 Domain events

- [ ] `IncidentCreatedDomainEvent.cs` — raised when new incident is created by correlation job
- [ ] `CriticalIncidentDetectedDomainEvent.cs` — raised when severity is Critical or Platform-wide
- [ ] `IncidentResolvedDomainEvent.cs` — raised when incident resolved

### 7.2 Notification handlers

- [ ] `IncidentCreatedNotificationHandler.cs` — sends in-app notification to SuperAdmin users via Notifications module outbox
- [ ] `CriticalIncidentNotificationHandler.cs` — sends high-priority in-app notification
- [ ] `IncidentResolvedNotificationHandler.cs` — sends resolution notification

### 7.3 Notification templates

- [ ] Add monitoring notification templates to Notifications module seed data:
  - `monitoring.incident.created` — "New {severity} incident: {title}"
  - `monitoring.incident.critical` — "CRITICAL: {title} — {affectedTenantCount} tenant(s) affected"
  - `monitoring.incident.resolved` — "Incident {incidentNumber} resolved"

### 7.4 Deduplication

- [ ] Notifications for the same open incident are suppressed if one was sent within the last 15 minutes (check in `IncidentCreatedNotificationHandler` before dispatching)

**Stage 7 exit criteria:** Creating an incident generates an in-app notification for SuperAdmin. Second occurrence within 15 min does not generate a duplicate notification.

---

## Stage 8 — Frontend: Angular Module Scaffold

### 8.1 Nx library

- [ ] Generate `libs/monitoring/data-access/` Nx library
- [ ] Generate `libs/monitoring/ui/` Nx library
- [ ] Add both to `tsconfig.base.json` path aliases

### 8.2 Data models (`libs/monitoring/data-access/models/`)

- [ ] `incident.model.ts` — `IncidentSummary`, `IncidentDetail`, `IncidentOccurrence`, `IncidentNote`
- [ ] `health.model.ts` — `SystemHealthSummary`, `TenantHealth`, `HealthCheckResult`, `PlatformHealthDashboard`
- [ ] `alert-threshold.model.ts`
- [ ] Enums: `IncidentSeverity`, `IncidentScope`, `IncidentStatus`, `HealthStatus`

### 8.3 API service

- [ ] `MonitoringApiService` (`libs/monitoring/data-access/services/monitoring-api.service.ts`)
  - `getIncidents(filters, page, pageSize): Observable<PagedResult<IncidentSummary>>`
  - `getIncidentDetail(id): Observable<IncidentDetail>`
  - `acknowledgeIncident(id): Observable<void>`
  - `assignIncident(id, assignedTo): Observable<void>`
  - `resolveIncident(id, note?): Observable<void>`
  - `reopenIncident(id): Observable<void>`
  - `addNote(id, content): Observable<void>`
  - `getHealthSummary(): Observable<SystemHealthSummary>`
  - `getTenantHealth(): Observable<TenantHealth[]>`
  - `getPlatformDashboard(): Observable<PlatformHealthDashboard>`
  - `getAlertThresholds(): Observable<AlertThreshold[]>`
  - `updateAlertThreshold(id, dto): Observable<void>`

### 8.4 State (Angular Signals)

- [ ] `MonitoringStore` (`libs/monitoring/data-access/store/monitoring.store.ts`)
  - Signals: `incidents`, `selectedIncident`, `healthSummary`, `tenantHealth`, `loading`, `error`
  - Computed: `criticalCount`, `unresolvedCount`, `platformStatus`
  - Methods: `loadIncidents(filters)`, `loadHealthSummary()`, `loadTenantHealth()`, `acknowledgeIncident(id)`

### 8.5 Platform-console routing

- [ ] Add `/system-health` route group to `platform-console` `app.routes.ts`
- [ ] Add "System Health" nav item to `platform-console` sidebar with health status indicator dot
- [ ] Child routes:
  - `/system-health` → `SystemHealthOverviewComponent` (default)
  - `/system-health/tenants` → `TenantHealthOverviewComponent`
  - `/system-health/incidents` → `IncidentListComponent`
  - `/system-health/incidents/:id` → `IncidentDetailComponent`
  - `/system-health/platform` → `PlatformIncidentsComponent`
  - `/system-health/settings/thresholds` → `ThresholdConfigComponent`

**Stage 8 exit criteria:** Routes resolve, services inject without error, store compiles.

---

## Stage 9 — Frontend: System Health Overview Page

**Route:** `/system-health`

### 9.1 Components

- [ ] `SystemHealthOverviewComponent` — page shell with auto-refresh (every 30s via RxJS `interval`)
- [ ] `PlatformStatusBannerComponent`
  - Full-width banner: green (Healthy) / amber (Degraded) / red (Unhealthy / Down)
  - Shows overall status text + last updated timestamp
- [ ] `HealthStatusCardComponent` (reusable)
  - Props: `title`, `status`, `metric`, `subtitle`, `lastChecked`
  - Status dot: green/amber/red
  - Used for: API, Database, Workers, Disk, Memory

### 9.2 Page layout

- [ ] Platform status banner (top, full-width)
- [ ] Stats row: Active Critical Incidents | Active Warnings | Affected Tenants | Unacknowledged
- [ ] Health cards grid (2×3):
  - Backend API | Database | Background Workers
  - Disk Space | Memory | External Dependencies
- [ ] Recent incidents widget (last 5, link to full list)
- [ ] Active warnings widget (last 5 Warning-level incidents)

**Stage 9 exit criteria:** Page renders with live data, refreshes automatically, navigable from sidebar.

---

## Stage 10 — Frontend: Tenant Health Overview Page

**Route:** `/system-health/tenants`

### 10.1 Components

- [ ] `TenantHealthOverviewComponent` — page with filter chips + tenant grid
- [ ] `TenantHealthCardComponent`
  - Tenant name + plan badge
  - Status indicator (Healthy / Warning / Incident / Critical)
  - Active incident count badge
  - Last activity timestamp
  - Clickable → navigates to `/system-health/incidents?tenantId=X`

### 10.2 Page features

- [ ] Filter chips: All | Healthy | Warning | Incident | Critical
- [ ] Sort: by status (worst first) | by incident count | alphabetical
- [ ] Empty state when all tenants healthy
- [ ] Tenant count summary in page header

**Stage 10 exit criteria:** All tenants displayed. Clicking a tenant opens filtered incident list correctly.

---

## Stage 11 — Frontend: Incident List Page

**Route:** `/system-health/incidents`

### 11.1 Components

- [ ] `IncidentListComponent` — full page with filter panel + table
- [ ] `IncidentScopeBadgeComponent` — colored badge: Tenant-Specific (blue) | Multi-Tenant (amber) | Platform-Wide (red)
- [ ] `IncidentSeverityBadgeComponent` — colored badge: Critical (red) | High (orange) | Medium (yellow) | Low (blue) | Informational (grey)
- [ ] `IncidentStatusBadgeComponent` — New | Acknowledged | Investigating | In Progress | Resolved | Reopened

### 11.2 Filter panel

- [ ] Scope dropdown (All / Tenant-Specific / Multi-Tenant / Platform-Wide)
- [ ] Severity multi-select chips
- [ ] Status multi-select chips
- [ ] Module dropdown (populated from distinct modules in incidents)
- [ ] Tenant autocomplete (populated from tenant list)
- [ ] Date range picker (From / To)
- [ ] Free text search (searches title + error description)
- [ ] Clear all filters button
- [ ] Active filter count badge

### 11.3 Table

- [ ] Columns: Incident # | Title | Scope | Severity | Status | Module | Tenants | First Seen | Last Seen | Occurrences
- [ ] Server-side pagination (page size: 20, 50, 100)
- [ ] Server-side sort on all columns
- [ ] Row click → incident detail
- [ ] Quick actions column: Acknowledge (if New) | Resolve (if In Progress)

### 11.4 Stats bar

- [ ] Total incidents | Critical | Unacknowledged | Resolved today
- [ ] Updates when filters applied

**Stage 11 exit criteria:** Filters work correctly. Pagination works. Clicking a row opens detail. Quick acknowledge updates row status immediately (optimistic UI).

---

## Stage 12 — Frontend: Incident Detail Page

**Route:** `/system-health/incidents/:id`

### 12.1 Header section

- [ ] Incident number (INC-0001), title
- [ ] Scope badge, Severity badge, Status badge
- [ ] First seen / last seen / total occurrences

### 12.2 Action bar (context-sensitive button visibility)

- [ ] Acknowledge (visible if status = New)
- [ ] Assign (visible if status ≠ Resolved)
- [ ] Mark Investigating (visible if Acknowledged)
- [ ] Resolve (visible if Investigating or InProgress)
- [ ] Reopen (visible if Resolved)
- [ ] Assigned-to chip (shows assignee name, clickable to reassign)

### 12.3 Tabs

- [ ] **Overview tab**
  - Error description
  - Suspected root cause (displayed as "Suspected" if not confirmed)
  - Affected module + endpoint
  - Affected tenants list (chips, clickable)
  - Error codes + HTTP status
- [ ] **Timeline tab**
  - `IncidentTimelineComponent` — visual list of occurrences ordered by time
  - Each occurrence: timestamp, tenant name, error code, trace ID
  - Pagination if > 20 occurrences
- [ ] **Diagnostics tab**
  - Stack trace (monospace, collapsible, redacted in non-dev roles)
  - Correlation ID / Trace ID (copy button)
  - Full error message
- [ ] **Recommendations tab**
  - `RecommendationCardComponent` — Emergency fix card (amber header)
  - `RecommendationCardComponent` — Permanent fix card (blue header)
  - Each card: title, description, risk notes
- [ ] **Notes tab**
  - Notes list: author, timestamp, content (markdown-rendered)
  - Add note form: textarea + submit button
  - Notes sorted newest first

### 12.4 Dialogs

- [ ] `AssignIncidentDialogComponent` — user autocomplete + optional note field
- [ ] `ResolveIncidentDialogComponent` — optional resolution note + confirmation

**Stage 12 exit criteria:** All tabs render correctly. All action buttons work. Notes save and appear immediately. Dialogs open and close correctly.

---

## Stage 13 — Frontend: Platform / Multi-Tenant View

**Route:** `/system-health/platform`

### 13.1 Components

- [ ] `PlatformIncidentsComponent` — page for platform-wide and multi-tenant incident grouping
- [ ] `SharedServiceStatusComponent`
  - Service cards: Database | Authentication | Background Workers | File Storage | External APIs
  - Each card: status, affected tenant count, link to related incidents
- [ ] `MultiTenantIncidentGroupComponent`
  - Shows incidents grouped by shared service / fingerprint
  - Expandable list of affected tenants per group
  - Total affected tenants count

### 13.2 Page layout

- [ ] Platform-wide incidents section (highlighted at top, red background cards)
- [ ] Shared service health grid
- [ ] Multi-tenant incidents grouped by service
- [ ] Affected tenant total counter in page header

**Stage 13 exit criteria:** Platform-wide incidents appear at top. Multi-tenant incidents grouped correctly. Affected tenants expandable list works.

---

## Stage 14 — Proactive Threshold Monitoring

### 14.1 Backend

- [ ] `ThresholdEvaluatorJob.cs` (Hangfire recurring, every 5 minutes)
  - Evaluates current metrics against `monitoring.alert_thresholds`
  - Metrics to check:
    - DB connection pool utilization % (from EF Core `DbConnection` pool stats if available, or health check)
    - Average API response time (from last 5-min `system_events` span durations)
    - Memory consumption % (from `MemoryHealthCheck` data)
    - Disk space utilization % (from `DiskSpaceHealthCheck` data)
    - Unprocessed job queue depth (from Hangfire statistics)
  - On threshold breach:
    - Write `ThresholdBreach` `SystemEventDto` to ingestion channel with severity Warning
    - Track consecutive breach count in `monitoring.alert_thresholds.consecutive_breaches_current`
    - If `consecutive_breaches_current >= ConsecutiveBreachesForIncident` → promote to Incident (Critical or High)
  - On metric recovery: reset `consecutive_breaches_current`
- [ ] Add `consecutive_breaches_current` column to `alert_thresholds` table (migration 0045)

### 14.2 Frontend — Threshold Configuration

**Route:** `/system-health/settings/thresholds`

- [ ] `ThresholdConfigComponent`
  - Table of all configurable thresholds
  - Inline edit: warning %, critical %, evaluation window, consecutive breaches
  - Toggle: enable/disable per threshold
  - Save button per row
  - Reset to defaults button

**Stage 14 exit criteria:** Lowering memory threshold to 1% triggers a Warning incident within 10 minutes. Restoring threshold stops further escalation.

---

## Stage 15 — Testing Scenarios

### 15.1 Scenario 1 — Single tenant failure

- [ ] Test: Call an endpoint that throws an `InvalidOperationException` with a specific tenant JWT
- [ ] Verify: `system_events` row created with correct `tenant_id`
- [ ] Verify: After correlation job runs, Incident created with `scope = TenantSpecific`
- [ ] Verify: Other tenants have no new incidents
- [ ] Verify: SuperAdmin receives in-app notification

### 15.2 Scenario 2 — Multi-tenant failure

- [ ] Test: Simulate same `fingerprint` exception from two different tenants within 60s
- [ ] Verify: Single incident created with `scope = MultiTenant`, `affected_tenant_count = 2`
- [ ] Verify: `incident_occurrences` has two rows pointing to same incident
- [ ] Verify: Notification sent once (not twice)

### 15.3 Scenario 3 — Platform-wide failure

- [ ] Test: Simulate health check returning `Unhealthy` for Database
- [ ] Verify: `HealthDegradation` event created
- [ ] Verify: Incident created with `scope = Platform`, severity = Critical
- [ ] Verify: Critical incident notification sent to SuperAdmin

### 15.4 Scenario 4 — Proactive threshold warning

- [ ] Test: Lower disk space threshold to trigger a breach
- [ ] Verify: `ThresholdBreach` system event created
- [ ] Verify: After `ConsecutiveBreachesForIncident` evaluations, Incident promoted
- [ ] Verify: Warning-level incident appears in dashboard

### 15.5 Scenario 5 — Recovery and reopen

- [ ] Test: Resolve an incident via API
- [ ] Verify: Status changes to Resolved, `resolved_at` populated
- [ ] Verify: Same fingerprint exception fires again → incident Reopened (not new incident created)
- [ ] Verify: `occurrence_count` increments on reopen

### 15.6 Security and isolation tests

- [ ] Verify: Non-SuperAdmin user cannot access `/api/monitoring/*` (403 returned)
- [ ] Verify: Stack traces are not exposed to non-dev roles in API response
- [ ] Verify: `monitoring` schema has no RLS tenant filter (SuperAdmin sees all)
- [ ] Verify: Monitoring ingestion channel failure does not affect normal request responses

### 15.7 Performance test

- [ ] Verify: 100 concurrent requests with exceptions → no measurable latency increase from monitoring overhead
- [ ] Verify: Ingestion channel drops excess events gracefully (bounded channel) rather than blocking

**Stage 15 exit criteria:** All 7 scenario groups pass. Build: 0 errors, 0 warnings.

---

## Cross-Cutting Decisions (read before starting)

| Decision | Choice | Reason |
|----------|--------|--------|
| Storage | PostgreSQL `monitoring` schema | Option A — no new infra |
| Instrumentation | OpenTelemetry SDK | Future-migration-ready; free instrumentation of ASP.NET Core + EF Core |
| OTel export target now | Custom `ActivityProcessor` → PostgreSQL via channel | No OTLP endpoint yet |
| OTel export target later | Add `AddOtlpExporter()` in `Program.cs` | Zero application code change |
| Sampling strategy | Tail-based: capture errors + slow spans only | Low write volume |
| Correlation granularity | `hash(exceptionType + module + endpoint)` per 10-min window | Groups same root cause |
| Scope threshold | ≥ 50% active tenants → Platform | Tunable via config |
| Retention | `system_events`: 30 days. `incidents`: indefinite | Balance storage vs. history |
| RLS on monitoring schema | No RLS — SuperAdmin context only | Monitoring is cross-tenant by design |
| Notifications | Route through existing Notifications module outbox | Reuse existing delivery mechanism |
| Background jobs | Hangfire (already in stack) | No new scheduler needed |
| Channel overflow | Drop oldest (bounded, 10,000 items) | Monitoring must never block requests |

---

## Files Created / Modified Summary

### New files (Backend)
```
src/Modules/Monitoring/
  NGO.PMS.Monitoring.Domain/
    Entities/SystemEvent.cs
    Entities/Incident.cs
    Entities/IncidentOccurrence.cs
    Entities/IncidentNote.cs
    Entities/HealthCheckResult.cs
    Entities/AlertThreshold.cs
    Enums/IncidentSeverity.cs
    Enums/IncidentScope.cs
    Enums/IncidentStatus.cs
    Enums/SystemEventCategory.cs
    Enums/HealthCheckType.cs
    Enums/HealthStatus.cs
  NGO.PMS.Monitoring.Application/
    Commands/AcknowledgeIncident/...
    Commands/AssignIncident/...
    Commands/StartInvestigation/...
    Commands/ResolveIncident/...
    Commands/ReopenIncident/...
    Commands/AddIncidentNote/...
    Commands/UpdateAlertThreshold/...
    Queries/GetIncidents/...
    Queries/GetIncidentDetail/...
    Queries/GetSystemHealthSummary/...
    Queries/GetTenantHealth/...
    Queries/GetPlatformHealthDashboard/...
    Queries/GetAlertThresholds/...
    DTOs/IncidentSummaryDto.cs
    DTOs/IncidentDetailDto.cs
    DTOs/SystemHealthSummaryDto.cs
    DTOs/TenantHealthDto.cs
    DTOs/PlatformHealthDashboardDto.cs
    DTOs/AlertThresholdDto.cs
    Services/IEventIngestionChannel.cs
    Services/ErrorFingerprinter.cs
    Services/ScopeClassifier.cs
    Services/SeverityClassifier.cs
    Services/RecommendationEngine.cs
    Services/SystemHealthAggregator.cs
    Jobs/CorrelateEventsJob.cs
    Jobs/HealthCheckPollerJob.cs
    Jobs/ThresholdEvaluatorJob.cs
  NGO.PMS.Monitoring.Infrastructure/
    Channels/EventIngestionChannel.cs
    Channels/SystemEventIngestionService.cs
    OTel/MonitoringActivityProcessor.cs
    OTel/MonitoringLogExporter.cs
    Persistence/MonitoringDbContext.cs
    Persistence/Configurations/SystemEventConfiguration.cs
    Persistence/Configurations/IncidentConfiguration.cs
    Persistence/Configurations/IncidentOccurrenceConfiguration.cs
    Persistence/Configurations/IncidentNoteConfiguration.cs
    Persistence/Configurations/HealthCheckResultConfiguration.cs
    Persistence/Configurations/AlertThresholdConfiguration.cs
    HealthChecks/DiskSpaceHealthCheck.cs
    HealthChecks/MemoryHealthCheck.cs
    Extensions/MonitoringInfrastructureExtensions.cs
  NGO.PMS.Monitoring.API/
    Controllers/IncidentsController.cs
    Controllers/SystemHealthController.cs
    Controllers/AlertThresholdsController.cs
    Permissions/MonitoringPermissions.cs
src/Host/NGO.PMS.API/DbUp/Scripts/0044_monitoring_schema.sql
src/Host/NGO.PMS.API/DbUp/Scripts/0045_alert_threshold_breach_counter.sql
```

### Modified files (Backend)
```
src/Host/NGO.PMS.API/Program.cs                          — OTel + Monitoring module registration
src/Host/NGO.PMS.API/Middleware/GlobalExceptionHandler.cs — emit to ingestion channel
Directory.Build.props                                     — OTel NuGet package versions
```

### New files (Frontend)
```
libs/monitoring/data-access/models/incident.model.ts
libs/monitoring/data-access/models/health.model.ts
libs/monitoring/data-access/models/alert-threshold.model.ts
libs/monitoring/data-access/services/monitoring-api.service.ts
libs/monitoring/data-access/store/monitoring.store.ts
libs/monitoring/ui/components/platform-status-banner/...
libs/monitoring/ui/components/health-status-card/...
libs/monitoring/ui/components/incident-scope-badge/...
libs/monitoring/ui/components/incident-severity-badge/...
libs/monitoring/ui/components/incident-status-badge/...
libs/monitoring/ui/components/incident-timeline/...
libs/monitoring/ui/components/recommendation-card/...
libs/monitoring/ui/components/add-note-form/...
libs/monitoring/ui/components/tenant-health-card/...
libs/monitoring/ui/components/shared-service-status/...
apps/platform-console/src/app/pages/system-health/overview/...
apps/platform-console/src/app/pages/system-health/tenant-health/...
apps/platform-console/src/app/pages/system-health/incident-list/...
apps/platform-console/src/app/pages/system-health/incident-detail/...
apps/platform-console/src/app/pages/system-health/platform-incidents/...
apps/platform-console/src/app/pages/system-health/threshold-config/...
apps/platform-console/src/app/pages/system-health/dialogs/assign-incident-dialog/...
apps/platform-console/src/app/pages/system-health/dialogs/resolve-incident-dialog/...
```

### Modified files (Frontend)
```
apps/platform-console/src/app/app.routes.ts         — /system-health routes
apps/platform-console/src/app/layout/sidebar/...    — System Health nav item
tsconfig.base.json                                   — libs/monitoring path aliases
```
