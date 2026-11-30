# EthelPMS — Category B Complete Implementation Plan (For Claude Code CLI)

> **Target Repository:** `solomonbekele1789-beep/EthelPMS` (.NET 10 Modular Monolith + Angular 22 / Nx 23.3 + Supabase PostgreSQL 16)  
> **Prerequisite State:** Category A (all 15 Essential modules: `CashBank`, `Governance`, `HR`, `FundAccounting` AP/AR & Statutory Statements, `Administration`, plus existing core modules) is implemented.  
> **Goal:** Implement **100% of remaining Category B (Common) modules** and critical Ethiopia cross-cutting capabilities from *Integrated NGO Digital Management Platform — System Scope & Market Reference (§8.2 & §9)* without violating `CLAUDE.md` architectural rules.

---

## 1. Non-Negotiable Architecture & Coding Rules (Read `CLAUDE.md` First)

Before creating or editing any file, Claude Code must enforce every rule in `CLAUDE.md`:

1. **4-Layer Clean Architecture per Module (`src/Modules/<Module>/`)**:
   - `NGO.PMS.<Module>.Domain` → references **`NGO.PMS.SharedKernel` ONLY**.
   - `NGO.PMS.<Module>.Application` → references `Domain` + `NGO.PMS.Contracts` + MediatR/FluentValidation/AutoMapper.
   - `NGO.PMS.<Module>.Infrastructure` → references `Application` + EF Core + Npgsql. DbContext extends `MultiTenantDbContext`, sets `modelBuilder.HasDefaultSchema("<schema>")`, and includes `DbSet<OutboxMessage>`.
   - `NGO.PMS.<Module>.API` → references `Infrastructure` + `Application`. Exposes `Add<Module>Module(this IServiceCollection, IConfiguration)` with all 4 interceptors (`AuditableEntityInterceptor`, `SoftDeleteInterceptor`, `TenantConnectionInterceptor`, `DomainEventDispatchInterceptor`).
   - `src/Host/NGO.PMS.API` → references `Module.API` **ONLY** (never `Infrastructure` directly).
2. **Module Isolation & Fitness Tests**:
   - Zero direct project references between modules. Cross-module integration uses `NGO.PMS.Contracts` + MediatR/Outbox events.
   - Always run `dotnet test tests/NGO.PMS.Architecture.Tests/NGO.PMS.Architecture.Tests.csproj` after adding any module.
3. **Host Wiring (`Program.cs`)**:
   - Register `builder.Services.Add<Module>Module(builder.Configuration);`
   - Add `DROP SCHEMA IF EXISTS <schema> CASCADE;` in `--reset-db`.
   - Add `await CreateModuleTables<I<Module>DbContext>(sp, startupLogger);` (using the per-schema `information_schema.tables` check).
4. **Financial Precision & Security**:
   - Use `decimal` with `.HasPrecision(18, 2)` (or `NodaMoney` where appropriate) — never `float`/`double`.
   - Decorate every controller endpoint with `[Authorize]` and `[RequirePermission("<module>.<resource>.<action>")]`.
5. **Frontend (`client/`)**:
   - Each new module gets an Nx library under `client/libs/modules/<kebab-name>/` with `project.json`, `tsconfig.lib.json`, `src/index.ts`, `models/`, `services/`, `pages/`, and `routes.ts`.
   - Wire path alias in `client/tsconfig.base.json`, lazy route in `client/apps/web/src/app/app.routes.ts` with `moduleGuard('<kebab-name>')`, sidebar item in `main-layout.component.ts`, and i18n keys in `en.json` and `am.json`.
   - Verify frontend builds with: `cd client && npx nx build web --excludeTaskDependencies`.

---

## 2. Category B Coverage Baseline (22 Modules)

### Already Fully Implemented (13 Modules — Do NOT Rebuild)
1. **Donor Management** (`Donors`) — `Donor`, `DonorContact`, `DonorCommunication`
2. **Grant Management** (`Donors`) — `Grant`, `GrantCondition`, `GrantReport`
3. **Project Management** (`Projects`) — `Project`, `Outcome`, `Output`, `Activity`, `Indicator`, `IndicatorTarget`, `ProjectPhase`, `ProjectRevision`
4. **Workplan Management** (`Planning`) — `DipItem`, `DipMilestone`, `PlanActivity`, `PlanEntry`, `PlanningConfiguration`
5. **MEAL Management** (`MEAL`) — `MealPlan`, `MealIndicator`, `IndicatorMeasurement`, `Evaluation`, `EvaluationFinding`, `GesiAssessment`, `LessonLearned`
6. **Beneficiary Management** (`Participants`) — `Participant`, `HouseholdMember`, `ParticipantEnrollment`, `ParticipantService`, Graduation entities
7. **Partnership Management** (`Partnerships`) — `SubGrantee`, `Disbursement`, `PartnerCompliance`, `PartnerReport`
8. **Project Financial Management** (`FundAccounting`) — `Budget`, `BudgetLine`, `BudgetRevision`, `FundCode`
9. **Grant Financial Management** (`FundAccounting` + `Donors`) — `FundRestriction`, `GrantReport`
10. **Communication Management** (`Chat` + `Notifications`) — `ChatRoom`, `ChatMessage`, `Notification`, `NotificationTemplate`
11. **Risk Management** (`Risk`) — `Risk`, `RiskAssessment`, `RiskCategory`, `RiskMitigation`
12. **Complaints & Feedback Management** (`Feedback`) — `FeedbackCategory`, `FeedbackItem`, `FeedbackResponse`
13. **Training Management** (`Training`) — `TrainingProgram`, `TrainingSession`, `Trainer`, `TrainingParticipant`, `TrainingMaterial`, `TrainingEvaluation`

### Missing or Partial (9 Modules — Covered in Phases B1–B7 Below)
| Ref # | Category B Module | Current State | Target Phase |
|---|---|---|---|
| 13 | **Travel & Mission Management** | Missing | **Phase B1** (New module `NGO.PMS.Travel`) |
| 14 | **Attendance & Leave Management** | Partial (Leave done in Step 3 `HR`; Timesheets/Attendance missing) | **Phase B2** (Extend `NGO.PMS.HR`) |
| 15 | **Payroll Management** | Excluded in `DECISIONS_LOG.md` | **Phase B2 Export** (Payroll Cost-Allocation CSV/Excel export, no full tax engine) |
| 9 | **Field Operations Management** (+ §9 Offline Field Access) | Partial | **Phase B3** (New module `NGO.PMS.FieldOps` + Angular PWA offline queue) |
| 4 & 22 | **Programme Management** & **Strategic Planning** | Partial | **Phase B4** (Extend `NGO.PMS.Projects` & `NGO.PMS.Planning`) |
| 12 | **Inventory & Warehouse Management** | Partial (`Assets.StockItem` basic only) | **Phase B5** (Extend `NGO.PMS.Assets`) |
| 16 & 18 | **Contract Management** & **Meeting/Event Management** | Partial | **Phase B6** (Extend `NGO.PMS.Documents` + `NGO.PMS.Governance`) |
| §9 | **Afaan Oromo i18n, SMS Gateway & Accounting Exports** | Partial | **Phase B7** (Cross-cutting `client/` + `Notifications` + `ImportExport`) |

---

## 3. Detailed Phase-by-Phase Implementation Blueprint

### Phase B1 — Travel & Mission Management (`NGO.PMS.Travel.*` + `client/libs/modules/travel`)
**Schema:** `travel` | **Route:** `/travel` | **Permissions:** `travel.requests.*`, `travel.perdiem.*`, `travel.settlements.*`, `travel.reports.*`

1. **Domain Layer (`NGO.PMS.Travel.Domain`)**:
   - **Enums (`Enums/TravelEnums.cs`)**:
     - `TravelType`: `DomesticField = 1, DomesticRegional = 2, International = 3`
     - `TravelRequestStatus`: `Draft = 1, Submitted = 2, Approved = 3, AdvanceIssued = 4, Completed = 5, Settled = 6, Rejected = 7, Cancelled = 8`
     - `TransportMode`: `OrganizationVehicle = 1, DomesticFlight = 2, InternationalFlight = 3, PublicTransport = 4, Rental = 5`
     - `SettlementStatus`: `Draft = 1, Submitted = 2, Approved = 3, ReimbursedOrRefunded = 4`
   - **Entities**:
     - `PerDiemRate`: `Code`, `LocationName` (e.g., Addis Ababa, Hawassa, Mekelle, Gambella, International Tier), `TravelType`, `DailyLodgingRate`, `DailyMealRate`, `DailyIncidentalRate`, `TotalDailyRate` (computed), `CurrencyCode` (`ETB`/`USD`), `EffectiveFrom`, `EffectiveTo`, `IsActive`, `OrganizationId`.
     - `TravelRequest`: `RequestNumber`, `EmployeeId`, `UserId`, `ProjectId?`, `FundCodeId?`, `TravelType`, `TransportMode`, `Origin`, `Destination`, `DepartureDate`, `ReturnDate`, `TotalDays`, `Purpose`, `EstimatedPerDiem`, `EstimatedTransportCost`, `TotalEstimatedCost`, `RequestedAdvanceAmount`, `CurrencyCode`, `Status`, `ApprovedBy?`, `ApprovedAt?`, `OrganizationId`. Methods: `Submit()`, `Approve(approverId)`, `Reject()`, `MarkAdvanceIssued()`, `Complete()`.
     - `TravelAdvance`: `AdvanceNumber`, `TravelRequestId`, `EmployeeId`, `AmountIssued`, `CurrencyCode`, `IssuedDate`, `CashTransactionId?` (optional link to `CashBank`), `IsSettled`, `OrganizationId`.
     - `ExpenseSettlement`: `SettlementNumber`, `TravelRequestId`, `TravelAdvanceId?`, `ActualPerDiem`, `ActualTransport`, `ActualLodging`, `OtherExpenses`, `TotalActualExpense`, `AdvanceDeducted`, `NetPayableToEmployee`, `NetRefundableByEmployee`, `Status`, `ApprovedBy?`, `OrganizationId`. Collection: `List<SettlementLineItem>` (`ExpenseDate`, `Category`, `Description`, `Amount`, `ReceiptDocumentId?`).
     - `MissionReport`: `TravelRequestId`, `SubmittedByUserId`, `SubmittedAt`, `ExecutiveSummary`, `KeyActivitiesCompleted`, `ChallengesAndRisks`, `FollowUpActions`, `AttachmentDocumentId?`, `OrganizationId`.
2. **Application & API (`NGO.PMS.Travel.Application` / `.API`)**:
   - `ITravelDbContext` + CQRS commands/validators/queries for Per Diem Rates, Travel Requests (submit/approve/reject/issue advance), Expense Settlements (with auto-calculation of net payable/refundable), and Mission Reports.
   - Endpoints:
     - `GET/POST /api/v1/travel/per-diem-rates`
     - `GET/POST /api/v1/travel/requests`, `POST /api/v1/travel/requests/{id}/{submit|approve|reject|issue-advance}`
     - `GET/POST /api/v1/travel/settlements`, `POST /api/v1/travel/settlements/{id}/approve`
     - `GET/POST /api/v1/travel/mission-reports`
     - `GET /api/v1/travel/summary`
3. **Frontend (`client/libs/modules/travel`)**:
   - `TravelShellComponent` with KPI strip (Pending Requests, Active Missions, Unsettled Advances, Pending Settlements) + 4 tabs: **Travel Requests**, **Per Diem Rates**, **Expense Settlements**, **Mission Reports**.
4. **Tests**: `tests/NGO.PMS.Travel.Tests` covering per diem calculation, advance vs. actual settlement math, and status transitions.

---

### Phase B2 — Staff Timesheets, Attendance & Payroll Export (Extend `NGO.PMS.HR.*`)
**Schema:** `hr` (existing) | **Route:** `/hr/timesheets` & `/hr/attendance` | **Permissions:** `hr.timesheets.*`, `hr.attendance.*`

1. **Domain Extensions (`NGO.PMS.HR.Domain`)**:
   - **Enums**: `TimesheetStatus` (`Draft = 1, Submitted = 2, Approved = 3, Rejected = 4`), `AttendanceStatus` (`Present = 1, Remote = 2, OnLeave = 3, Absent = 4, Holiday = 5`).
   - **Entities**:
     - `Timesheet`: `EmployeeId`, `PeriodYear`, `PeriodMonth`, `PeriodStart`, `PeriodEnd`, `TotalHoursWorked`, `Status`, `SubmittedAt?`, `ApprovedBy?`, `ApprovedAt?`, `RejectionReason?`, `OrganizationId`. Collection: `List<TimesheetEntry>` (`WorkDate`, `ProjectId?`, `FundCodeId?`, `ActivityId?`, `Hours`, `IsLeaveHours`, `Notes`). Domain invariant: total effort percentage per project/fund must be derivable (`Hours / TotalHoursWorked * 100`) for donor cost allocation.
     - `AttendanceRecord`: `EmployeeId`, `WorkDate`, `CheckInTime?`, `CheckOutTime?`, `WorkedHours`, `OvertimeHours`, `Status`, `OfficeId?`, `Notes?`, `OrganizationId`.
     - `PublicHoliday`: `Name` (support Ethiopian holidays like Enkutatash, Meskel, Timket, Adwa), `HolidayDate`, `IsRecurring`, `OrganizationId`.
2. **Application & API Extensions**:
   - Commands: `CreateOrUpdateTimesheetCommand`, `SubmitTimesheetCommand`, `ApproveTimesheetCommand`, `RejectTimesheetCommand`, `RecordAttendanceCommand`, `CreatePublicHolidayCommand`.
   - Queries: `ListTimesheetsQuery`, `GetGrantEffortAllocationReportQuery(year, month)` (returns employee salary cost split by `ProjectId` & `FundCodeId` using active `EmploymentContract.GrossSalary * effort%`), `ExportPayrollAllocationCsvQuery(year, month)` (bridges excluded Payroll module to external Ethiopian payroll tools).
   - Endpoints under `api/v1/hr/timesheets`, `api/v1/hr/attendance`, `api/v1/hr/holidays`, and `api/v1/hr/payroll-allocation-export`.
3. **Frontend (`client/libs/modules/hr`)**:
   - Add **Timesheets & Effort Allocation**, **Attendance Log**, and **Payroll Cost-Allocation Export** tabs to `HrShellComponent`.
4. **Tests**: Add tests in `tests/NGO.PMS.HR.Tests` verifying timesheet effort % distribution across multiple donor grants and payroll allocation math.

---

### Phase B3 — Field Operations & Offline Field Sync (`NGO.PMS.FieldOps.*` + `client/libs/modules/field-ops` + PWA)
**Schema:** `fieldops` | **Route:** `/field-ops` | **Permissions:** `fieldops.visits.*`, `fieldops.reports.*`, `fieldops.sync.*`

1. **Backend (`NGO.PMS.FieldOps.*`)**:
   - **Entities**:
     - `FieldVisit`: `VisitNumber`, `ProjectId`, `InterventionAreaId?`, `OfficeId?`, `LeadUserId`, `PlannedDate`, `ActualDate?`, `CommunityOrSiteName`, `Purpose`, `Status` (`Planned = 1, InProgress = 2, Completed = 3, Cancelled = 4`), `Latitude?`, `Longitude?`, `OrganizationId`.
     - `FieldVisitChecklistItem`: `FieldVisitId`, `Category`, `Question`, `ResponseValue`, `IsCompliant`, `Remarks?`, `OrganizationId`.
     - `FieldReport`: `FieldVisitId?`, `ProjectId`, `ReportedByUserId`, `ReportDate`, `BeneficiariesReached`, `ActivitiesObserved`, `Challenges`, `ImmediateActions`, `PhotoDocumentIdsJson?`, `Status` (`Draft = 1, Submitted = 2, Reviewed = 3`), `ReviewedBy?`, `OrganizationId`.
     - `OfflineSyncBatch`: `BatchId` (client-generated UUID for idempotency), `DeviceId`, `UserId`, `EntityType` (`Participant`, `MealMeasurement`, `FieldReport`), `PayloadJson`, `ClientCreatedAt`, `SyncedAt`, `SyncStatus` (`Pending = 1, Applied = 2, Conflict = 3, Failed = 4`), `ConflictDetails?`, `OrganizationId`.
   - **API**:
     - `GET/POST /api/v1/field-ops/visits`, `POST /api/v1/field-ops/visits/{id}/complete`
     - `GET/POST /api/v1/field-ops/reports`, `POST /api/v1/field-ops/reports/{id}/review`
     - `POST /api/v1/field-ops/offline-sync/push` (idempotent batch ingestion using `BatchId` deduplication) & `GET /api/v1/field-ops/offline-sync/history`
2. **Frontend (`client/libs/modules/field-ops` + Angular PWA)**:
   - Configure `@angular/pwa` (`ngsw-config.json`) in `client/apps/web/` for app-shell and API GET caching.
   - Build `OfflineQueueService` in `@ethelpms/shared/core` backed by IndexedDB (`idb` or native `indexedDB` wrapper) that intercepts failed offline POSTs for Field Reports, Participant Enrollment, and MEAL Indicator Measurements, stores them with a client UUID, shows an online/offline status badge in `MainLayoutComponent`, and flushes via `/api/v1/field-ops/offline-sync/push` when connectivity returns.
   - Build `FieldOpsShellComponent` with **Field Visits**, **Field Reports**, and **Offline Sync Queue** tabs.

---

### Phase B4 — Programme Portfolio & Strategic Planning (Extend `NGO.PMS.Projects.*` & `NGO.PMS.Planning.*`)
**Schemas:** `projects`, `planning` | **Permissions:** `projects.programmes.*`, `planning.strategic.*`

1. **Projects Extension (`NGO.PMS.Projects.*`)**:
   - Add `Programme` entity: `Code`, `Name`, `Description`, `Sector` (Health, WASH, Education, Agriculture, Protection, Livelihoods), `StartDate`, `EndDate`, `TotalBudgetTarget`, `CurrencyCode`, `ProgrammeManagerId?`, `Status` (`Active = 1, Closed = 2`), `OrganizationId`.
   - Add nullable `ProgrammeId` (`Guid?`) to `Project` entity + EF configuration.
   - Add `GetProgrammePortfolioDashboardQuery(programmeId)` aggregating child project counts, total budgets, and indicator achievement percentages across all projects in the programme.
   - Controller: `ProgrammesController` (`GET/POST /api/v1/programmes`, `GET /api/v1/programmes/{id}/portfolio-summary`).
2. **Planning Extension (`NGO.PMS.Planning.*`)**:
   - Add `StrategicPlan` (`Title`, `StartYear`, `EndYear`, `Vision`, `Mission`, `Status`, `OrganizationId`) and `StrategicObjective` (`StrategicPlanId`, `Code`, `Title`, `Description`, `TargetKpi`, `BaselineValue`, `TargetValue`, `CurrentValue`, `ProgrammeId?`, `OrganizationId`).
   - Controller: `StrategicPlansController` (`GET/POST /api/v1/planning/strategic-plans`, `POST /api/v1/planning/strategic-plans/{id}/objectives`).
3. **Frontend**:
   - Add **Programmes** list & portfolio roll-up page in `client/libs/modules/projects`.
   - Add **Strategic Plans** view in `client/libs/modules/planning`.

---

### Phase B5 — Inventory & Multi-Warehouse Management (Extend `NGO.PMS.Assets.*`)
**Schema:** `assets` | **Permissions:** `assets.warehouses.*`, `assets.stock.*`

1. **Domain Extensions (`NGO.PMS.Assets.Domain`)**:
   - `Warehouse`: `Code`, `Name`, `LocationAddress`, `OfficeId?`, `ManagerUserId?`, `IsActive`, `OrganizationId`.
   - `StockBatch`: `StockItemId`, `WarehouseId`, `BatchNumber`, `ExpiryDate?`, `QuantityAvailable`, `UnitCost`, `CurrencyCode`, `ReceivedDate`, `OrganizationId`.
   - `StockRequisition`: `RequisitionNumber`, `WarehouseId`, `RequestedByUserId`, `ProjectId?`, `Status` (`Submitted = 1, Approved = 2, Issued = 3, Rejected = 4`), `OrganizationId` + `StockRequisitionLine` (`StockItemId`, `RequestedQty`, `IssuedQty`).
   - `StockTransfer`: `TransferNumber`, `FromWarehouseId`, `ToWarehouseId`, `StockItemId`, `BatchNumber?`, `Quantity`, `TransferDate`, `Status` (`InTransit = 1, Received = 2`), `OrganizationId`.
2. **API & Frontend**:
   - Endpoints under `api/v1/assets/warehouses`, `api/v1/assets/stock-batches` (with expiring-soon filter), `api/v1/assets/requisitions`, and `api/v1/assets/transfers`.
   - Add **Warehouses**, **Batch & Expiry Tracking**, and **Stock Requisitions/Transfers** tabs in `client/libs/modules/assets`.

---

### Phase B6 — Contract Lifecycle Registry & General Meetings (Extend `Documents` & `Governance`)
1. **Unified Contract Registry (`NGO.PMS.Documents.*`)**:
   - Add `ContractRecord` entity (`ContractNumber`, `Title`, `ContractCategory`: `Donor = 1, Supplier = 2, Partner = 3, Employment = 4, Lease = 5`, `CounterpartyName`, `ReferenceEntityId?`, `StartDate`, `EndDate`, `RenewalNoticeDays`, `ContractValue`, `CurrencyCode`, `AutoRenew`, `Status`, `DocumentId?`, `OrganizationId`) + `GetExpiringContractsQuery(daysAhead = 30)`.
   - Expose `/api/v1/documents/contracts` + **Contracts & Renewals** tab in `client/libs/modules/documents`.
2. **General Meetings & Workshops (`NGO.PMS.Governance.*`)**:
   - Extend `MeetingType` in `Governance` with `StaffMeeting = 5`, `PartnerCoordination = 6`, `DonorReview = 7`, `StakeholderWorkshop = 8`, and add `ActionItem` child entity (`GovernanceMeetingId`, `Title`, `AssignedToUserId?`, `DueDate`, `IsCompleted`) so all non-board operational meetings share the same minutes & action-item tracker.

---

### Phase B7 — Ethiopian Localization (`om.json`), SMS Notifications & Accounting Exports
1. **Afaan Oromo Localization**:
   - Add `client/apps/web/src/assets/i18n/om.json` mirroring every key in `en.json` and update the language switcher in `shared/ui` / `MainLayoutComponent` to support `en`, `am`, and `om`.
2. **Ethiopian SMS Gateway Abstraction (`NGO.PMS.Notifications.*`)**:
   - Define `ISmsSender` interface in `Notifications.Application` with a configurable `HttpSmsSender` (supporting Ethio Telecom / AfroMessage / GeezeSMS REST webhooks via `appsettings.json`, plus a `NullSmsSender` fallback in Development).
3. **Accounting Export Templates (`NGO.PMS.ImportExport.*`)**:
   - Add `ExportJournalEntriesToQuickBooksCsvQuery` and `ExportJournalEntriesToPeachtreeCsvQuery` in `ImportExport` (reading posted journal entries via `NGO.PMS.Contracts` or `IFundAccountingReadService` contract) and add download buttons in `client/libs/modules/import-export`.

---

## 4. Execution Order & Verification Checklist for Claude Code

Execute phases sequentially (**B1 → B2 → B3 → B4 → B5 → B6 → B7**). After **every phase**, run:

```bash
# 1. Backend build & unit + architecture tests
dotnet build EthelPMS.slnx
dotnet test tests/NGO.PMS.Architecture.Tests/NGO.PMS.Architecture.Tests.csproj
dotnet test EthelPMS.slnx

# 2. Frontend build
cd client && npx nx build web --excludeTaskDependencies && cd ..

# 3. API startup & schema check (creates new module schemas/tables automatically)
dotnet run --project src/Host/NGO.PMS.API/NGO.PMS.API.csproj
```

### Final Acceptance Criteria (Category B Complete)
- [ ] All 22 Category B modules in the reference document have verified backend entities, API endpoints, and Angular UI routes.
- [ ] `NGO.PMS.Architecture.Tests` passes with zero layer or cross-module dependency violations.
- [ ] `dotnet test EthelPMS.slnx` passes across all existing + new test projects (`Travel`, `FieldOps`, plus extended `HR`, `Projects`, `Planning`, `Assets`, `Documents`, `Governance`, `ImportExport`).
- [ ] Offline PWA queue (`OfflineQueueService`) persists and replays field submissions after reconnect.
- [ ] All new routes are guarded by `moduleGuard` + `permissionGuard` and localized in `en.json`, `am.json`, and `om.json`.
