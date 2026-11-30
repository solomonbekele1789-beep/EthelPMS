# EthelPMS — Phase 5 Audit Report: Operations, Collaboration & Knowledge (`Tasks`, `Risk`, `Training`, `Documents`, `Chat`, `Notifications`, `Feedback`, `KnowledgeMgmt`)

**Date:** 2026-11-29  
**Scope:** `Tasks` (66 files), `Risk` (50 files), `Training` (63 files), `Documents` (50 files), `Chat` (44 files), `Notifications` (47 files), `Feedback` (50 files), `KnowledgeMgmt` (52 files) — **422 files, 20 controllers, 66 commands, 32 entities**  
**Phase 5 Readiness Verdict:** **Complete Multi-Tenant Failure in `Training`, Stubbed Comms/Files & Systemic Validation Gaps** (6 P0 Blockers, 6 P1 High-Severity Flaws, 5 P2 Issues)

---

## Executive Summary

Phase 5 uncovered the single worst multi-tenant isolation bug in the entire module layer: **all 6 entities in `Training` completely omit `OrganizationId` and all 6 tables in `0017_training_rls_policies.sql` use `USING (true)`**, allowing every tenant to read and mutate every other tenant's training data. Alongside that, `Documents` exposes no real multipart file upload or download endpoint (while `LocalFileStorageService` has a path-traversal vulnerability), `Chat` and `Notifications` have zero real-time delivery (no SignalR hubs, `LogNotificationSender` is a logger-only stub), `Feedback`'s anonymous submission creates orphaned `Guid.Empty` records with a `CountAsync()` race condition, and **0 of 20 controllers propagate `CancellationToken`**.

| Module | Schema | Controllers | Commands / Validators | Entities (No `OrgId`) | Top Blocker / Flaw |
| :--- | :--- | :---: | :---: | :---: | :--- |
| **Tasks** | `tasks` | 3 | 12 / 2 (17%) | 6 (0) | 83% commands unvalidated; no `FORCE RLS`; `task-boards` & `task-lists` bypass module gating |
| **Risk** | `risk` | 2 | 7 / 2 (29%) | 4 (2 missing `OrgId`) | `RiskAssessment` & `RiskMitigation` have `USING (true)` RLS + no `OrgId`; `0019` calls `current_setting('app.current_org_id')::uuid` without `NULLIF`/`missing_ok` (SQL crash); no `FORCE RLS` |
| **Training** | `training` | 4 | 9 / 3 (33%) | **6 (ALL 6 missing `OrgId`)** | **Zero multi-tenancy at both EF Core and PostgreSQL RLS (`USING (true)` on 6/6 tables)**; all 4 routes bypass module gating; 6/6 entities throw unmapped 500s |
| **Documents** | `content` | 2 | 7 / 2 (29%) | 4 (0) | Path traversal + `bin/` storage in `LocalFileStorageService`; no multipart `IFormFile` upload or download endpoint; `documents.documents.*` missing from SeedData (403) |
| **Chat** | `collab` | 2 | 7 / 2 (29%) | 3 (0) | Zero SignalR/WebSocket hubs (REST-only); `chat.messages.{read,react}` missing from SeedData (403); `chat-messages` bypasses module gating |
| **Notifications** | `collab` | 3 | 6 / 2 (33%) | 3 (0) | `LogNotificationSender` only writes to `ILogger` (never delivers email/push/SignalR); 0 modules emit events into it; 4 permissions missing from SeedData (403) |
| **Feedback** | `content` | 2 | 8 / 2 (25%) | 3 (0) | `[AllowAnonymous]` `Submit` saves under `OrganizationId = Guid.Empty` + `CountAsync() + 1` race; whistleblower/confidential PII copied to `audit_logs` |
| **KnowledgeMgmt** | `dashboards` | 2 | 10 / 2 (20%) | 3 (0) | Non-versioned routes `api/kb/*` omit `/v1/` (bypassing `ModuleAccessMiddleware`); dumps tables into `dashboards` schema; no `FORCE RLS`; 3/3 entities throw unmapped 500s |

---

## 1. P0 Production Blockers

### 1.1 Complete Multi-Tenant Isolation Failure Across Entire `Training` Module
- **Files:** All 6 entities in `Training.Domain/Entities/{Trainer,TrainingEvaluation,TrainingMaterial,TrainingParticipant,TrainingProgram,TrainingSession}.cs`, `DbUp/Scripts/0017_training_rls_policies.sql`
- **Problem:** None of the 6 `Training` entities have an `OrganizationId` property (so `MultiTenantDbContext` applies **zero EF Core global tenant filter**), **and** `0017_training_rls_policies.sql` sets `USING (true)` on all 6 tables with the false comment *"protected via parent project RLS"* (and omits `FORCE ROW LEVEL SECURITY`). Because `Training` controllers query `TrainingDbContext` directly without joining `projects.projects`, any tenant can read, edit, and delete all other tenants' trainers, programs, sessions, materials, participants, and evaluations.
- **Fix:** Add `Guid OrganizationId { get; set; }` to all 6 `Training` entities, update EF configurations and DB columns, and replace `0017_training_rls_policies.sql` with `FORCE ROW LEVEL SECURITY` + `organization_id = public.current_tenant_id()` + `WITH CHECK`.

### 1.2 `Documents` Path Traversal, Ephemeral Storage, Missing File Endpoints & 403 Permission Drift
- **Files:** `Documents.Infrastructure/Services/LocalFileStorageService.cs`, `Documents.API/Controllers/DocumentsController.cs`
- **Problem:**
  1. `LocalFileStorageService` concatenates raw `fileName` / `storageUrl` with `Path.Combine` without `Path.GetFileName()` or canonical root checks (path traversal) and stores files inside `AppContext.BaseDirectory/storage/documents` (wiped on redeploy).
  2. `DocumentsController` has no `IFormFile` multipart upload action (only JSON metadata `UploadDocumentCommand`) and no `GET /api/v1/documents/{id}/download` endpoint.
  3. Controller requires `documents.documents.{create,read,update}`, whereas `1021_seed_documents_permissions.sql` seeds `documents.files.*` — causing 403 Forbidden for all non-SuperAdmins.
- **Fix:** Replace `LocalFileStorageService` with tenant-prefixed cloud object storage (Supabase Storage / S3 / Azure Blob) with strict MIME/size validation; add streaming upload/download endpoints; reconcile `documents.*` permission codes.

### 1.3 Zero Real-Time Infrastructure in `Chat` & Stubbed `Notifications`
- **Files:** `Chat.API/Controllers/ChatMessagesController.cs`, `Notifications.Infrastructure/Services/LogNotificationSender.cs`
- **Problem:**
  1. Zero SignalR hubs exist anywhere in `Chat`, `Notifications`, or `Host`—chat is strictly REST polling.
  2. `LogNotificationSender` only logs to `ILogger` and never dispatches in-app push, SignalR, SMS, or email notifications.
  3. Zero modules publish integration events consumed by `Notifications`, so automated alerts (approvals, risk escalations, overdue tasks, feedback SLAs) never fire.
  4. `chat.messages.{read,react}`, `notifications.notifications.{read,update}`, and `notifications.preferences.{read,update}` are missing from `DbUp/SeedData/` (403 for all non-SuperAdmins).
- **Fix:** Wire SignalR hubs (authenticated via JWT query/cookie with tenant-scoped groups), implement real email/push/in-app `INotificationSender` channels, wire outbox consumers, and seed the 6 missing permission codes.

### 1.4 Broken Anonymous `Feedback` Submission, Reference-Number Race & Whistleblower Privacy Leak
- **Files:** `Feedback.API/Controllers/FeedbackController.cs:48-54`, `Feedback.Application/Commands/SubmitFeedback/SubmitFeedbackCommandHandler.cs:37-43`
- **Problem:**
  1. `[AllowAnonymous] Submit` executes with `_currentUser.OrganizationId == Guid.Empty`, saving anonymous community feedback with `OrganizationId = Guid.Empty` (orphaned from every NGO tenant) and counting across all tenants.
  2. Reference number `$"ETHEL-F-{(count + 1):D6}"` uses `CountAsync()`, causing concurrent duplicate reference numbers and soft-delete collisions.
  3. Confidential/whistleblower `FeedbackItem` fields (`SubmitterName`, `SubmitterContact`, `Description`) are copied raw into `audit.audit_logs`.
- **Fix:** Require an explicit tenant slug/public intake token on anonymous feedback submission (resolving `OrganizationId` server-side), generate reference numbers via a PostgreSQL `SEQUENCE`, and redact confidential feedback fields in `AuditSaveChangesInterceptor`.

### 1.5 `Risk` Child-Table Isolation Leak & SQL-Crashing RLS Expression
- **Files:** `Risk.Domain/Entities/{RiskAssessment,RiskMitigation}.cs`, `DbUp/Scripts/0019_risk_rls_policies.sql:9-20`
- **Problem:** `RiskAssessment` and `RiskMitigation` omit `OrganizationId` and use `USING (true)` RLS. Meanwhile, `risk.risks` and `risk.risk_categories` use `current_setting('app.current_org_id')::uuid` *without* `, true` (`missing_ok`) or `NULLIF(..., '')` — crashing with a PostgreSQL SQL exception whenever `app.current_org_id` is unset or empty. `0019` also omits `FORCE ROW LEVEL SECURITY`.
- **Fix:** Add `OrganizationId` to `RiskAssessment` and `RiskMitigation`, switch `0019` to `public.current_tenant_id()`, and add `FORCE ROW LEVEL SECURITY` + `WITH CHECK`.

### 1.6 Non-Versioned `KnowledgeMgmt` Routes Bypassing Middleware & Schema Leakage
- **Files:** `KnowledgeMgmt.API/Controllers/{KbArticlesController,KbCategoriesController}.cs`, `KnowledgeMgmtDbContext.cs`
- **Problem:** Both controllers use `[Route("api/kb/...")]` instead of `api/v1/knowledge/...`, bypassing `ModuleAccessMiddleware`'s `path.StartsWith("/api/v1/")` check completely. `KnowledgeMgmtDbContext` also writes its tables into the `dashboards` schema instead of its own `knowledge` schema, and `0027_knowledge_rls_policies.sql` omits `FORCE ROW LEVEL SECURITY`.
- **Fix:** Move routes to `api/v1/knowledge/articles` and `api/v1/knowledge/categories` (or attach `[RequireModule("knowledge")]`), move tables into a dedicated `knowledge` schema, and add `FORCE ROW LEVEL SECURITY`.

---

## 2. P1 High-Severity Flaws

| # | Flaw | Location | Detail & Fix |
| :--- | :--- | :--- | :--- |
| **2.1** | **Zero `CancellationToken` across all 20 controllers** | All 20 `*Controller.cs` in Phase 5 | Every endpoint drops `CancellationToken` when calling `_sender.Send(...)`. |
| **2.2** | **74.2% of write commands lack FluentValidation (17 validators / 66 commands)** | All 8 Phase 5 modules (`Tasks` 2/12, `KnowledgeMgmt` 2/10, `Feedback` 2/8, etc.) | 49 write commands skip `ValidationBehavior` and rely on domain exceptions. |
| **2.3** | **16 of 32 entities throw unmapped exceptions (HTTP 500s)** | All Phase 5 modules except `Notifications` | `InvalidOperationException` / `ArgumentException` fall through `GlobalExceptionHandler` to HTTP 500. |
| **2.4** | **14 of 20 controllers bypass `ModuleAccessMiddleware`** | `Host/Middleware/ModuleAccessMiddleware.cs` | `task-boards`, `task-lists`, `risk-categories`, `trainers`, `training-materials`, `training-programs`, `training-sessions`, `document-folders`, `chat-messages`, `notification-preferences`, `notification-templates`, `feedback-categories`, `api/kb/articles`, `api/kb/categories`. |
| **2.5** | **Missing `FORCE ROW LEVEL SECURITY` on 4 of 8 schemas** | `0017_training`, `0018_tasks`, `0019_risk`, `0027_knowledge` | Superuser/table-owner connections bypass RLS on half of Phase 5 schemas. |
| **2.6** | **Zero cross-module Outbox/Integration Events** | All 98 handlers in Phase 5 | `TaskCompleted`, `TaskApproval`, `RiskEscalated`, `DocumentUploaded`, `FeedbackEscalated`, `TrainingSessionCompleted`, `KbArticlePublished`, `MessageSent` are never published or consumed. |

---

## 3. P2 Medium Flaws & Improvement Needs

1. **Schema Conflation Across Modules:** `Chat` and `Notifications` share `collab`; `Documents` and `Feedback` share `content`; `KnowledgeMgmt` and `Settings` dump tables into `dashboards`. While intentional for `collab`/`content`, placing `KnowledgeMgmt` and `Settings` inside `dashboards` hurts schema clarity and migration ownership.
2. **Missing Pagination Caps on `KbArticlesController.List`:** `GetArticlesQuery` returns matching articles without `page`/`pageSize` parameters—an unbounded result set on large knowledge bases.
3. **No Chat Room Membership Check Verified at Middleware/Policy Level:** Verify `SendMessage`, `EditMessage`, `DeleteMessage`, and `ListMessages` enforce that `_currentUser.UserId` is an active `ChatParticipant` of the target `ChatRoom` (and that only the sender or room admin can edit/delete messages).
4. **No Escalation Background Jobs (`Risk`, `Feedback`, `Tasks`):** SLA breach detection for `Feedback` (`SlaResponseDays`/`SlaResolutionDays`), overdue `TaskItem` alerts, and `Risk` review reminders have no Hangfire recurring jobs.
5. **No Optimistic Concurrency (`xmin`):** Concurrent edits to `TaskItem` board positions, `KbArticle` drafts, or `Document` versions can silently overwrite each other.

---

## Phase 5 Remediation Checklist

- [ ] Add `OrganizationId` to all 6 `Training` entities and `RiskAssessment`/`RiskMitigation`, and fix `0017_training` and `0019_risk` RLS policies (`FORCE ROW LEVEL SECURITY`, `public.current_tenant_id()`, `WITH CHECK`)
- [ ] Replace `LocalFileStorageService` with cloud object storage, add multipart upload & download endpoints to `DocumentsController`, and align `documents.*` permissions
- [ ] Add SignalR hubs for `Chat` & `Notifications`, replace `LogNotificationSender` with real delivery channels, and seed the 6 missing `chat.*` / `notifications.*` permissions
- [ ] Fix anonymous `FeedbackController.Submit` (require tenant slug/intake token, use PostgreSQL `SEQUENCE` for reference numbers, redact confidential fields in audit logs)
- [ ] Standardize `KnowledgeMgmt` routes to `/api/v1/knowledge/*` (or `[RequireModule]`), move it out of `dashboards` schema, and add pagination to `GetArticlesQuery`
- [ ] Propagate `CancellationToken` across all 20 controllers, add validators for the 49 unvalidated commands, and map domain exceptions to 400/422
