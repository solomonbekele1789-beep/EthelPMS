# EthelPMS — System Integrity & Module Integration Report
**Date**: 2026-11-27  
**Author**: Automated review (Claude agent)  
**Scope**: Full system — 30 modules × 4 layers, 56 integration events, 30+ Angular module libraries

---

## Executive Summary

The EthelPMS system is architecturally well-structured. The domain model is clean, the Clean Architecture dependency direction is correct, the multi-tenancy approach is consistent, and FluentValidation coverage is good. However, **the entire cross-module event integration layer is non-functional**: integration events are defined in Contracts but are never published, so no cross-module business process workflows (e.g. project approval triggering budget activation, task assignment triggering notifications) can operate.

---

## GREEN — Working Correctly

| Area | Status | Evidence |
|---|---|---|
| Module schema isolation | ✅ | All 30 DbContexts use `HasDefaultSchema(schema)` |
| Migration history isolation | ✅ | All 30 modules configure `MigrationsHistoryTable("__EFMigrationsHistory", "schema")` |
| IDbContext abstractions | ✅ | All 30 modules have proper IDbContext abstractions in Application layer |
| Permission format consistency | ✅ | All controllers use `{module}.{resource}.{action}` (e.g. `projects.projects.approve`) |
| FluentValidation coverage | ✅ | 100+ validators — all Create/Update commands have validators |
| Domain events | ✅ | Domain entities raise `AddDomainEvent()` correctly; `DomainEventDispatchInterceptor` dispatches after SaveChanges |
| MediatR pipeline | ✅ | Logging → Validation → Retry → Performance → Handler is correctly ordered |
| Anti-pattern: throw new Exception | ✅ | Zero instances found across all modules |
| Anti-pattern: float/double for money | ✅ | Only `decimal` used for financial values; one `double` is in pagination math (safe) |
| Anti-pattern: business logic in controllers | ✅ | All controllers dispatch to MediatR only |
| Frontend route wiring | ✅ | All 28 module routes in `app.routes.ts` have matching exports in respective libs |
| DI interceptors | ✅ | All module DbContexts register Auditable, SoftDelete, TenantConnection, DomainEventDispatch interceptors |
| Outbox infrastructure | ✅ | OutboxRelayJob, OutboxCleanupJob, OutboxMessage model, OutboxWriter all present |

---

## RED — Critical Issues (P0)

### ISSUE 1: Cross-module integration events are never published
**Impact**: All cross-module business process workflows are completely broken. No module can react to events in another module.

**Root cause chain**:
1. Domain entities correctly raise domain events (e.g. `project.AddDomainEvent(new ProjectCreatedEvent(...))`).
2. `DomainEventDispatchInterceptor` dispatches them via MediatR after SaveChanges.
3. **But there are ZERO `INotificationHandler<IDomainEvent>` implementations** — domain events are published but nobody listens.
4. The 56 integration events in `NGO.PMS.Contracts` exist as class definitions but are never instantiated, never written to the outbox, and never consumed.
5. `OutboxRelayJob` correctly polls all DbContexts and would dispatch messages — but it never finds any messages because none are ever written.

**Files affected**:
- All module Application project `Commands/*CommandHandler.cs` files that change significant state
- Specifically: `CreateProjectCommandHandler`, `ApproveProjectCommandHandler`, `CreateTaskCommandHandler`, `AssignTaskCommandHandler`, `CreateRiskCommandHandler`, etc.

**Fix required**:
- Add `OutboxWriter<TDbContext>` registration in each module's `ModuleExtensions.cs`
- Update command handlers for critical state changes to write integration events to the outbox BEFORE `SaveChangesAsync` (atomic transaction)
- OR add `INotificationHandler<DomainEvent>` implementations that convert domain events to integration events and write them to a secondary outbox write

**Pattern** (for every significant command handler):
```csharp
// In CreateProjectCommandHandler:
_db.Projects.Add(project);
await _outbox.WriteAsync(new ProjectCreatedIntegrationEvent
{
    EventId = Guid.NewGuid(),
    OccurredOn = DateTimeOffset.UtcNow,
    OrganizationId = _currentUser.OrganizationId,
    ProjectId = project.Id,
    Code = project.Code,
    Name = project.Name
}, ct);
await _db.SaveChangesAsync(ct); // Commits both atomically
```

---

### ISSUE 2: IOutboxWriter not registered in 29/30 modules
**Impact**: Any code that injects `IOutboxWriter` (once added per Issue 1 fix) will throw a DI exception at runtime for all modules except Identity.

**Evidence**: `grep -r "IOutboxWriter" ModuleExtensions.cs` → only found in `IdentityModuleExtensions.cs`.

**Fix required**: Add `services.AddScoped<OutboxWriter<TDbContext>>()` to each module's `ModuleExtensions.cs`. Use the **concrete typed class**, not `IOutboxWriter`, to avoid DI override collisions:
```csharp
// In ProjectsModuleExtensions.cs:
services.AddScoped<OutboxWriter<ProjectsDbContext>>();
```
Handlers then inject `OutboxWriter<ProjectsDbContext>` directly (not `IOutboxWriter`), which is unique per module and avoids last-registration-wins collision.

**Modules requiring fix** (all except Identity): Projects, Tasks, Risk, Planning, Reporting, MEAL, Participants, Procurement, FundAccounting, CashBank, Assets, Training, Travel, FieldOps, Governance, HR, Administration, Donors, Chat, Notifications, Documents, Feedback, Dashboards, Settings, KnowledgeMgmt, Partnerships, SystemReports, ImportExport, PlatformAdmin.

---

## ORANGE — High Priority Issues (P1)

### ISSUE 3: OutboxMessage missing EF configuration in 23/30 modules
**Impact**: EF Core migrations will create `OutboxMessages` tables without a primary key declaration, without a partial index on `processed_at IS NULL`, and without `MaxLength` constraints. This will cause poor query performance on the outbox relay job and potential data corruption.

**Evidence**: Only Identity has `OutboxMessageConfiguration.cs` with PK, indexes, and MaxLength. 7 modules have `ToTable("x_outbox_messages")` override but no other config. 22 modules have bare `DbSet<OutboxMessage>` with no configuration at all.

**Modules with correct ToTable but missing PK/index config**:
Chat, Dashboards, Documents, Feedback, KnowledgeMgmt, Notifications, Settings

**Modules with zero OutboxMessage configuration**:
Administration, Assets, CashBank, Donors, FundAccounting, Governance, HR, ImportExport, MEAL, Participants, Partnerships, Planning, PlatformAdmin, Procurement, Reporting, Risk, SystemReports, Tasks, Training, Travel, FieldOps, Projects

**Fix required**:
1. Move `OutboxMessageConfiguration` to `NGO.PMS.SharedKernel.Persistence.Configurations`
2. Apply `modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration())` in every module DbContext's `OnModelCreating`

---

### ISSUE 4: No integration event consumers in any module
**Impact**: Even once integration events are published to the outbox (Issue 1 fix), they will be dispatched by `OutboxRelayJob` via `mediator.Publish(@event)` but no module has `INotificationHandler<SomeIntegrationEvent>` implementations, so events would be silently dropped.

**Key workflows requiring consumers**:
| Publisher | Event | Consumer module | Expected action |
|---|---|---|---|
| Projects | `ProjectCreatedIntegrationEvent` | Notifications | Notify org admins of new project |
| Projects | `ProjectApprovedIntegrationEvent` | Planning | Activate project planning |
| Projects | `ProjectApprovedIntegrationEvent` | FundAccounting | Enable budget creation |
| Tasks | `TaskCreatedIntegrationEvent` | Notifications | Notify assigned user |
| Tasks | `TaskAssignedIntegrationEvent` | Notifications | Notify new assignee |
| Risk | `RiskCreatedIntegrationEvent` | Notifications | Notify risk manager |
| Procurement | `PurchaseOrderApprovedIntegrationEvent` | FundAccounting | Update budget commitments |
| Donors | `GrantCreatedIntegrationEvent` | FundAccounting | Create fund code |

**Fix required**: Add `INotificationHandler<TIntegrationEvent>` implementations in consuming modules.

---

## YELLOW — Medium Issues (P2)

### ISSUE 5: Domain events have no internal consumers either
**Impact**: `DomainEventDispatchInterceptor` publishes domain events (e.g. `ProjectCreatedEvent`, `ProjectApprovedEvent`) via MediatR, but zero `INotificationHandler<IDomainEvent>` implementations exist. The events are silently discarded.

**Note**: For cross-module events the proper pattern is outbox (Issue 1). For intra-module side effects (e.g. logging, audit enrichment), `INotificationHandler<DomainEvent>` is the right pattern.

---

### ISSUE 6: Inconsistent OutboxMessage table naming in modules that DO configure it
**Impact**: Minor — table names are inconsistent across modules. 7 modules use `x_outbox_messages` naming; Identity uses `outbox_messages`; 22 modules would get EF default `OutboxMessages`. Since each is in a separate schema, there is no collision, but the inconsistency will confuse the shared `OutboxMessageConfiguration`.

**Fix**: The shared `OutboxMessageConfiguration` should NOT set the table name (let each module's schema provide isolation). Modules that have hardcoded `ToTable("x_outbox_messages")` should be updated to remove this override.

---

## Prioritized Remediation Plan

| Priority | Task | Effort | Impact |
|---|---|---|---|
| P0.1 | Create `SharedKernel/Persistence/Configurations/OutboxMessageConfiguration.cs` | 1 file | Foundation for migrations |
| P0.2 | Apply `OutboxMessageConfiguration` in all 30 module DbContexts | 30 edits | Fix migration schema |
| P0.3 | Register `OutboxWriter<TDbContext>` in all 29 missing module extensions | 29 edits | Enable DI for outbox |
| P0.4 | Add outbox write to critical command handlers (Projects, Tasks, Risk, Procurement) | ~12 edits | Enable event publishing |
| P1.1 | Add `INotificationHandler<TEvent>` consumers in Notifications module for key events | ~8 files | Enable cross-module reactions |
| P1.2 | Add `INotificationHandler<TEvent>` consumers in Planning/FundAccounting for project events | ~4 files | Business process workflows |
| P2.1 | Add intra-module domain event handlers where needed | Varies | Internal side effects |

---

## Statistics

| Metric | Count | Total | % |
|---|---|---|---|
| Modules with HasDefaultSchema | 30 | 30 | 100% |
| Modules with IDbContext abstraction | 30 | 30 | 100% |
| Modules with OutboxMessage DbSet | 30 | 30 | 100% |
| Modules with OutboxMessage EF config | 1 | 30 | 3% |
| Modules with IOutboxWriter registered | 1 | 30 | 3% |
| Modules with any outbox usage in handlers | 0 | 30 | 0% |
| Integration event consumers (INotificationHandler) | 0 | 56 | 0% |
| Commands with validators | ~100 | ~100 | ~100% |
| Migrations created | 0 | 30 | 0% (dev stage) |
| Frontend routes with correct module export | 28 | 28 | 100% |
| Anti-patterns found | 0 | — | — |

---

*Report generated by automated system integrity review. Fixes are being implemented in a follow-up pass.*
