# Phase 3 — Cross-Module Workflow Integrity Report

**Date:** 2026-11-28  
**Scope:** Integration event wiring, outbox coverage, and frontend/backend URL alignment.

---

## TASK 1: Procurement → FundAccounting (PO approval → budget commitment)

### Findings
- `PurchaseOrderApprovedIntegrationEvent` existed but was missing `BudgetLineId`, `ApprovedAt`, and `TenantId` fields.
- `PurchaseOrder` domain entity had no `Approve()` method and no `Approved` status — the workflow stopped at `Issued`.
- `ApprovePurchaseOrderCommand` / handler / controller endpoint did not exist.
- FundAccounting had no consumer for `PurchaseOrderApprovedIntegrationEvent`.

### Fixes Applied
| File | Change |
|---|---|
| `Procurement.Domain/Enums/PurchaseOrderStatus.cs` | Added `Approved = 7` state |
| `Procurement.Domain/Entities/PurchaseOrder.cs` | Added `ProjectId?`, `BudgetLineId?`, `CurrencyCode`, `ApprovedAt`, `ApprovedBy`; added `Approve()` method that fires `PurchaseOrderApprovedEvent` |
| `Procurement.Domain/Events/PurchaseOrderApprovedEvent.cs` | **Created** new domain event |
| `Contracts/IntegrationEvents/Procurement/PurchaseOrderApprovedIntegrationEvent.cs` | Added `BudgetLineId`, `ApprovedAt`, `TenantId` fields |
| `Procurement.Application/Commands/PurchaseOrders/ApprovePurchaseOrder/ApprovePurchaseOrderCommand.cs` | **Created** |
| `Procurement.Application/Commands/PurchaseOrders/ApprovePurchaseOrder/ApprovePurchaseOrderCommandHandler.cs` | **Created** — publishes to outbox atomically |
| `Procurement.API/Controllers/PurchaseOrdersController.cs` | Added `POST {id}/approve` endpoint with `procurement.orders.approve` permission |
| `FundAccounting.Application/IntegrationEventHandlers/PurchaseOrderApprovedEventHandler.cs` | **Created** — creates `PayableBill` as the budget commitment |

**Note:** A new EF Core migration is required for the `PurchaseOrder` table changes (`ProjectId`, `BudgetLineId`, `CurrencyCode`, `ApprovedAt`, `ApprovedBy`).

---

## TASK 2: Project Approval → Budget Creation (Projects → FundAccounting)

### Findings
- `ProjectApprovedIntegrationEvent` exists and is correctly published from `ProjectApprovedEventHandler` in Projects.Application. ✓
- FundAccounting had **no** integration event handler consuming `ProjectApprovedIntegrationEvent`.

### Fixes Applied
| File | Change |
|---|---|
| `FundAccounting.Application/IntegrationEventHandlers/ProjectApprovedEventHandler.cs` | **Created** — creates a draft `Budget` for the approved project. Idempotent (skips if budget exists). |

---

## TASK 3: Task Assignment → In-App Notification

### Findings
- `TaskItem.AssignTo()` updated the entity fields but raised no domain event.
- No `TaskAssignedEvent` domain event existed.
- No `TaskAssignedIntegrationEvent` existed in `NGO.PMS.Contracts`.
- No outbox publisher in Tasks.Application for task assignments.
- Notifications module had no handler for task-assignment events.

### Fixes Applied
| File | Change |
|---|---|
| `Tasks.Domain/Events/TaskAssignedEvent.cs` | **Created** domain event |
| `Tasks.Domain/Entities/TaskItem.cs` | `AssignTo()` now calls `AddDomainEvent(new TaskAssignedEvent(...))` |
| `Contracts/IntegrationEvents/Tasks/TaskAssignedIntegrationEvent.cs` | **Created** integration event contract |
| `Tasks.Application/EventHandlers/TaskAssignedEventHandler.cs` | **Created** — writes to outbox |
| `Notifications.Application/IntegrationEventHandlers/TaskAssignedNotificationHandler.cs` | **Created** — creates in-app notification for assignee |

---

## TASK 4: User Creation → Welcome Notification

### Findings
- `User.Create()` fires `UserCreatedEvent`. ✓
- `UserCreatedEventHandler` in Identity.Application publishes `UserCreatedIntegrationEvent` to the outbox. ✓
- Notifications module had **no** handler consuming `UserCreatedIntegrationEvent`.

### Fixes Applied
| File | Change |
|---|---|
| `Notifications.Application/IntegrationEventHandlers/UserCreatedNotificationHandler.cs` | **Created** — creates a welcome in-app notification for the new user |

---

## TASK 5: Frontend–Backend URL Alignment (8 modules spot-check)

All 8 module pairs were verified. HTTP verbs and paths are aligned:

| Module | Frontend path | Backend route | Status |
|---|---|---|---|
| Projects | `/projects`, `/projects/{id}/approve` (POST) | `api/v1/projects` (POST approve) | ✓ |
| Tasks | `/tasks`, `/tasks/{id}/assign` (POST) | `api/v1/tasks` (POST assign) | ✓ |
| FundAccounting | `/budgets/{id}/submit` (PUT), `/budgets/{id}/approve` (PUT) | `[HttpPut("{id:guid}/submit")]`, `[HttpPut("{id:guid}/approve")]` | ✓ |
| Procurement | `/purchase-orders/{id}/issue` (PUT) | `[HttpPut("{id:guid}/issue")]` | ✓ |
| Risk | `/risks/{id}/reassess` (PUT), `/risks/{id}/resolve` (PUT) | `[HttpPut("{id:guid}/reassess")]`, `[HttpPut("{id:guid}/resolve")]` | ✓ |
| Donors | `/donors`, `/donors/{id}/contacts` (POST) | `api/v1/donors` | ✓ |
| MEAL | `/meal-plans/{id}/submit` (POST), `/meal-plans/{id}/approve` (POST) | `[HttpPost("{id:guid}/submit")]`, `[HttpPost("{id:guid}/approve")]` | ✓ |
| Notifications | `/notifications/{id}/read` (PUT), `/notifications/read-all` (PUT) | `[HttpPut("{id:guid}/read")]`, `[HttpPut("read-all")]` | ✓ |

**No URL fixes required.**

---

## TASK 6: Integration Event Contracts — Notification Consumer Coverage

The Notifications module currently has handlers for:
- `ReportSharedIntegrationEvent` (existing)
- `TaskAssignedIntegrationEvent` (added this phase)
- `UserCreatedIntegrationEvent` (added this phase)

Integration events with **no consumer in Notifications** (report-only; not all require notification):

| Namespace | Event |
|---|---|
| Assets | `AssetDisposedIntegrationEvent`, `AssetRegisteredIntegrationEvent` |
| Chat | `ChatRoomCreatedIntegrationEvent`, `MessageSentIntegrationEvent` |
| Dashboards | `DashboardCreatedIntegrationEvent`, `DashboardSharedIntegrationEvent` |
| Documents | `DocumentUploadedIntegrationEvent`, `DocumentVersionCreatedIntegrationEvent` |
| Donors | `ComplianceStatusChangedIntegrationEvent`, `GrantActivatedIntegrationEvent` |
| Feedback | `FeedbackEscalatedIntegrationEvent`, `FeedbackSubmittedIntegrationEvent` |
| FundAccounting | `BudgetApprovedIntegrationEvent`, `BudgetExceededIntegrationEvent`, `JournalEntryPostedIntegrationEvent` |
| Identity | `OrganizationUpdatedIntegrationEvent`, `RoleChangedIntegrationEvent`, `UserDeactivatedIntegrationEvent` |
| ImportExport | `ExportJobCompletedIntegrationEvent`, `ImportJobCompletedIntegrationEvent` |
| KnowledgeMgmt | `KbArticleCreatedIntegrationEvent`, `KbArticlePublishedIntegrationEvent` |
| MEAL | `EvaluationCompletedIntegrationEvent`, `IndicatorValueRecordedIntegrationEvent` |
| Participants | `ParticipantEnrolledIntegrationEvent`, `ParticipantGraduatedIntegrationEvent` |
| Partnerships | `DisbursementCreatedIntegrationEvent`, `SubGranteeRegisteredIntegrationEvent` |
| Planning | `AnnualPlanApprovedIntegrationEvent`, `QuarterlyPlanApprovedIntegrationEvent` |
| PlatformAdmin | `ModuleToggledIntegrationEvent`, `TenantProvisionedIntegrationEvent`, `TenantSuspendedIntegrationEvent` |
| Procurement | `ContractSignedIntegrationEvent`, `PaymentApprovedIntegrationEvent`, `PurchaseOrderApprovedIntegrationEvent`, `PurchaseOrderIssuedIntegrationEvent` |
| Projects | `BudgetAllocatedIntegrationEvent`, `ProjectApprovedIntegrationEvent`, `ProjectClosedIntegrationEvent`, `ProjectCreatedIntegrationEvent`, `ProjectMemberAddedIntegrationEvent` |
| Reporting | `ReportApprovedIntegrationEvent`, `ReportSubmittedIntegrationEvent` |
| Risk | `RiskEscalatedIntegrationEvent`, `RiskIdentifiedIntegrationEvent` |
| Settings | `ApprovalConfigChangedIntegrationEvent`, `OrgSettingChangedIntegrationEvent` |
| SystemReports | `ReportGeneratedIntegrationEvent`, `ReportScheduleCreatedIntegrationEvent` |
| Tasks | `TaskApprovalIntegrationEvent`, `TaskCompletedIntegrationEvent` |
| Training | `TrainingAttendanceRecordedIntegrationEvent`, `TrainingSessionCompletedIntegrationEvent` |

**Recommendation:** Prioritise notification handlers for high-impact events: `BudgetExceededIntegrationEvent`, `RiskEscalatedIntegrationEvent`, `FeedbackEscalatedIntegrationEvent`, `ProjectApprovedIntegrationEvent` (notify team), `ProjectClosedIntegrationEvent`.

---

## TASK 7: OutboxRelayJob Coverage

The `OutboxRelayJob` uses assembly reflection to discover all classes extending `MultiTenantDbContext` at runtime and processes each one's outbox table automatically. No manual per-module registration is required.

**Status:** All module DbContexts are covered. No fix needed.

---

## Summary of Files Changed / Created

| Path | Action |
|---|---|
| `src/Modules/Procurement/NGO.PMS.Procurement.Domain/Enums/PurchaseOrderStatus.cs` | Modified |
| `src/Modules/Procurement/NGO.PMS.Procurement.Domain/Entities/PurchaseOrder.cs` | Modified |
| `src/Modules/Procurement/NGO.PMS.Procurement.Domain/Events/PurchaseOrderApprovedEvent.cs` | Created |
| `src/Shared/NGO.PMS.Contracts/IntegrationEvents/Procurement/PurchaseOrderApprovedIntegrationEvent.cs` | Modified |
| `src/Modules/Procurement/NGO.PMS.Procurement.Application/Commands/PurchaseOrders/ApprovePurchaseOrder/ApprovePurchaseOrderCommand.cs` | Created |
| `src/Modules/Procurement/NGO.PMS.Procurement.Application/Commands/PurchaseOrders/ApprovePurchaseOrder/ApprovePurchaseOrderCommandHandler.cs` | Created |
| `src/Modules/Procurement/NGO.PMS.Procurement.API/Controllers/PurchaseOrdersController.cs` | Modified |
| `src/Modules/FundAccounting/NGO.PMS.FundAccounting.Application/IntegrationEventHandlers/PurchaseOrderApprovedEventHandler.cs` | Created |
| `src/Modules/FundAccounting/NGO.PMS.FundAccounting.Application/IntegrationEventHandlers/ProjectApprovedEventHandler.cs` | Created |
| `src/Modules/Tasks/NGO.PMS.Tasks.Domain/Events/TaskAssignedEvent.cs` | Created |
| `src/Modules/Tasks/NGO.PMS.Tasks.Domain/Entities/TaskItem.cs` | Modified |
| `src/Shared/NGO.PMS.Contracts/IntegrationEvents/Tasks/TaskAssignedIntegrationEvent.cs` | Created |
| `src/Modules/Tasks/NGO.PMS.Tasks.Application/EventHandlers/TaskAssignedEventHandler.cs` | Created |
| `src/Modules/Notifications/NGO.PMS.Notifications.Application/IntegrationEventHandlers/TaskAssignedNotificationHandler.cs` | Created |
| `src/Modules/Notifications/NGO.PMS.Notifications.Application/IntegrationEventHandlers/UserCreatedNotificationHandler.cs` | Created |

---

## ADDENDUM (Phase 3 continued): High-Priority Notification Handlers + Event Enrichment

### Additional Work After Initial Subagent Run

Three high-priority notification events identified in TASK 6 were fully wired:

**Event enrichment** (to carry recipient info through to Notifications module):
- `BudgetExceededIntegrationEvent` — added `ProjectManagerId?`, `OrganizationId?`, `BudgetLineName?`
- `RiskEscalatedIntegrationEvent` — added `RiskTitle`, `ProjectId?`, `RiskOwnerId?`, `OrganizationId?`
- `PurchaseOrderApprovedIntegrationEvent` — added `OrganizationId`

**Event handler enrichment** (populated new fields at publish time):
- `BudgetOverrunDetectedEventHandler` — now includes `BudgetLineName` and `OrganizationId`
- `RiskEscalatedEventHandler` — now queries the Risk entity to populate `RiskTitle`, `ProjectId`, `RiskOwnerId`, `OrganizationId`

**New notification handlers** (Notifications.Application):
| File | Handler |
|---|---|
| `IntegrationEventHandlers/BudgetExceededNotificationHandler.cs` | Notifies project manager when budget is exceeded (high priority) |
| `IntegrationEventHandlers/RiskEscalatedNotificationHandler.cs` | Notifies risk owner when risk score increases (high priority) |
| `IntegrationEventHandlers/ProjectApprovedNotificationHandler.cs` | Notifies approver with confirmation + budget creation note |

**PurchaseOrder entity config** — `PurchaseOrderConfiguration.cs` updated to map new columns (`ProjectId`, `BudgetLineId`, `CurrencyCode`, `ApprovedAt`, `ApprovedBy`).

**Pending:** An EF Core migration is needed for the new `PurchaseOrder` table columns: `ProjectId`, `BudgetLineId`, `CurrencyCode`, `ApprovedAt`, `ApprovedBy`. Run `dotnet ef migrations add AddPurchaseOrderApprovalFields` from the Procurement.Infrastructure project when the database is being updated.
