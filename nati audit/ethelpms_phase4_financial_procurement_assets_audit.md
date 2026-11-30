# EthelPMS — Phase 4 Audit Report: Financial, Procurement & Asset Control (`FundAccounting`, `CashBank`, `Procurement`, `Assets`, `Donors`, `Partnerships`)

**Date:** 2026-11-29  
**Scope:** `FundAccounting` (77 files), `CashBank` (21 files), `Procurement` (130 files), `Assets` (85 files), `Donors` (64 files), `Partnerships` (88 files) — **465 files, 29 controllers, 83 commands, 47 entities**  
**Phase 4 Readiness Verdict:** **Fails NGO Financial & Internal-Control Standards** (6 P0 Blockers, 6 P1 High-Severity Flaws, 5 P2 Issues)

---

## Executive Summary

Encouragingly, all 47 entities across the six financial modules include `OrganizationId`, use `decimal` (zero `float`/`double`), and `JournalEntry.Post()` enforces `TotalDebit == TotalCredit`. However, for an NGO grant-accounting and procurement system subject to donor audits (USAID / EU / UN / IPSAS), Phase 4 has **six production-blocking financial-control failures**: zero Maker-Checker / Segregation of Duties (`CreatedBy != ApproverId`), zero optimistic concurrency (`xmin`) on bank balances and stock quantities, completely siloed ledgers with zero cross-module financial integration, no closed fiscal-period lock on journal posting, unvalidated sub-grantee disbursements without grant-cap checks, and a `CashBank` module that crashes on fresh DBs and returns HTTP 500 on 404s.

| Module | Controllers | Commands / Validators | Unmapped 500 Entities | Tests (`[Fact]`) | Top Blocker / Flaw |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **FundAccounting** | 4 | 13 / 4 (31%) | 5 / 9 | 15 | No fiscal-period lock; no budget-ceiling check; no SoD; no `FORCE RLS`; `chart-of-accounts` & `fund-codes` bypass module gating |
| **CashBank** | 4 | 10 / 1 (10%) | 4 / 5 + `KeyNotFoundException` | 4 | Missing DB schema, RLS script, and all 14 permission seeds; concurrent balance lost-update race; `KeyNotFoundException` -> HTTP 500; disconnected from GL |
| **Procurement** | 8 | 23 / 6 (26%) | 12 / 15 | 17 | Zero Segregation of Duties on PR/PO/Payment approvals; no GL/CashBank/Budget encumbrance wiring; no `FORCE RLS`; 6 of 8 routes bypass module gating |
| **Assets** | 5 | 13 / 4 (31%) | 8 / 8 | 13 | `RegisterAssetCommandHandler` `CountAsync() + 1` race condition; no `xmin` on `StockItem.QuantityOnHand`; no `FORCE RLS`; 4 of 5 routes bypass module gating |
| **Donors** | 3 | 9 / 2 (22%) | 6 / 6 | 16 | Zero grant-cap enforcement across modules; `donors.grants.update` missing from SeedData (403); `donor-communications` bypasses module gating |
| **Partnerships** | 5 | 15 / 9 (60%) | 4 / 4 | 16 | `CreateDisbursement` never verifies `SubGranteeId`/`GrantId` existence or grant ceiling; 4 permissions missing from SeedData; no `FORCE RLS`; 4 of 5 routes bypass module gating |

---

## 1. P0 Production Blockers

### 1.1 Zero Segregation of Duties (Maker-Checker) Across All 6 Financial Modules
- **Files:** `ApproveCashTransactionCommandHandler`, `PostJournalEntryCommandHandler`, `ApproveDisbursementCommandHandler`, all Procurement PR/PO/Payment approval handlers, Asset disposal approval handlers
- **Problem:** Across all 83 financial commands, there are **0 checks** verifying that the approver/poster (`_currentUser.UserId`) is not the same user who created or submitted the record (`entity.CreatedBy`). A single user with create + approve permissions can fabricate, approve, and post a payment, journal entry, cash voucher, asset disposal, or sub-grantee disbursement without a second pair of eyes.
- **Fix:** Enforce `if (entity.CreatedBy == _currentUser.UserId.ToString()) throw new BusinessRuleException("Creator cannot approve their own financial transaction.");` on all financial approval/posting workflows, backed by configurable `ApprovalConfig` thresholds.

### 1.2 Lost-Update Race Conditions on Bank Balances, Stock & Budgets (Zero Optimistic Concurrency)
- **Files:** `CashBank.Application/Commands/Transactions/CashTransactionCommands.cs:105-140`, `Assets.Domain/Entities/StockItem.cs:56-62`, `FundAccountingDbContext.cs`
- **Problem:** `PostCashTransactionCommandHandler` and `VoidCashTransactionCommandHandler` load `BankAccount`, call `account.ApplyBalanceDelta(...)`, and call `SaveChangesAsync()` with **no optimistic concurrency token (`xmin`)** and **no row-level lock (`FOR UPDATE`)**. Two concurrent posts on the same bank account silently overwrite each other's balance update. The same lost-update race affects `StockItem.UpdateQuantity()` in `Assets` and budget updates in `FundAccounting`.
- **Fix:** Map PostgreSQL system column `xmin` as a concurrency token (`builder.Property<uint>("xmin").IsRowVersion();`) on `BankAccount`, `PettyCashFund`, `StockItem`, `Budget`, `BudgetLine`, and `JournalEntry`, and wrap multi-entity postings in explicit transactions with retry/409 Conflict handling.

### 1.3 Completely Siloed Financial Ledgers (0 Cross-Module Integration)
- **Files:** All 112 handlers across `FundAccounting`, `CashBank`, `Procurement`, `Assets`, `Donors`, and `Partnerships`
- **Problem:** **Zero** handlers publish or consume any of the 11 financial integration events in `NGO.PMS.Contracts` (`JournalEntryPosted`, `BudgetApproved`, `BudgetExceeded`, `PurchaseOrderApproved`, `PurchaseOrderIssued`, `ContractSigned`, `PaymentApproved`, `AssetRegistered`, `AssetDisposed`, `GrantActivated`, `DisbursementCreated`).
  - Posting a `CashTransaction` in `CashBank` creates **no `JournalEntry`** in `FundAccounting`.
  - Approving a `PaymentRequest` or `PurchaseOrder` in `Procurement` creates **no budget encumbrance**, **no `CashTransaction`**, and **no GL entry**.
  - Creating/approving a `Disbursement` in `Partnerships` (`CreateDisbursementCommandHandler.cs:16-30`) never verifies that `SubGranteeId` exists in `Partnerships`, never verifies `GrantId` exists in `Donors`, and never checks whether cumulative disbursements exceed the grant or sub-grant ceiling.
- **Fix:** Wire `IOutboxWriter<TDbContext>` into financial state transitions (starting with `PaymentApproved` → `CashBank`/`FundAccounting`, `CashTransactionPosted` → `JournalEntry`, `DisbursementApproved` → `FundAccounting`) and add `SubGranteeId` existence + ceiling validation inside `CreateDisbursementCommandHandler`.

### 1.4 No Closed Fiscal-Period Lock or Budget Enforcement in `FundAccounting`
- **File:** `FundAccounting.Application/Commands/JournalEntries/PostJournalEntry/PostJournalEntryCommandHandler.cs:25-39`
- **Problem:** `PostJournalEntryCommandHandler` calls `entry.Post()` and saves immediately. There is **no `FiscalPeriod` entity or period-close lock** preventing backdated journal entries into closed/audited fiscal years, and no check against `Budget` / `FundRestriction` rules before posting expenses.
- **Fix:** Introduce a `FiscalPeriod` entity (`Open` / `SoftClosed` / `Closed`) and reject posting or reversing journal entries dated inside a closed period; validate restricted `FundCode` rules on posting.

### 1.5 `CashBank` Module Is Non-Functional on Fresh DBs & Turns 404s Into HTTP 500s
- **Files:** `DbUp/Scripts/0001_create_schemas.sql`, `CashBank.Application/Commands/Transactions/CashTransactionCommands.cs:49,88,108,111,130`
- **Problem:**
  1. `cashbank` schema is missing from `0001_create_schemas.sql`, has **no RLS script**, has **0 of 14 permissions seeded** (403 for all non-SuperAdmins), and `api/v1/cash-bank/*` is unmapped in `ModuleAccessMiddleware`.
  2. All four handlers in `CashTransactionCommands.cs` throw `KeyNotFoundException` instead of `NotFoundException`, which `GlobalExceptionHandler` does not map—returning **HTTP 500** instead of HTTP 404.
  3. Only 1 of 10 CashBank commands (`CreateCashTransactionCommand`) has a FluentValidation validator.
- **Fix:** Add `cashbank` schema, RLS script (with `FORCE ROW LEVEL SECURITY`), and `1030_seed_cashbank_permissions.sql`; replace all `KeyNotFoundException` throws with `NotFoundException`; add validators for the remaining 9 commands.

### 1.6 Systemic HTTP 500s From Unmapped Domain Exceptions (39 of 47 Entities)
- **Files:** 39 domain entities across all 6 Phase 4 modules
- **Problem:** Domain methods throw raw `InvalidOperationException` and `ArgumentException` (e.g., negative purchase cost, invalid disposal state, invalid journal status), which fall through `GlobalExceptionHandler` to HTTP `500 INTERNAL_ERROR`.
- **Fix:** Replace with `BusinessRuleException` (422) / `ValidationException` (400) or map them in `GlobalExceptionHandler`.

---

## 2. P1 High-Severity Flaws

| # | Flaw | Location | Detail & Fix |
| :--- | :--- | :--- | :--- |
| **2.1** | **Zero `CancellationToken` across all 29 controllers** | All 29 `*Controller.cs` in Phase 4 | None of the 29 controllers accept or pass `CancellationToken` to `_sender.Send(...)`. |
| **2.2** | **`RegisterAssetCommandHandler` `CountAsync() + 1` race condition** | `Assets.Application/.../RegisterAssetCommandHandler.cs` | Generates asset codes from `CountAsync() + 1`—vulnerable to concurrent duplicates and soft-delete code collisions. Replace with a PostgreSQL `SEQUENCE`. |
| **2.3** | **Missing `FORCE ROW LEVEL SECURITY` on 4 of 5 existing financial RLS scripts** | `0014_procurement`, `0015_fundacct`, `0016_assets`, `0028_partnerships` | Only `0020_donors` enforces `FORCE ROW LEVEL SECURITY`; table owners/superusers bypass RLS on Procurement, FundAccounting, Assets, and Partnerships. |
| **2.4** | **18 financial controllers bypass `ModuleAccessMiddleware`** | `Host/Middleware/ModuleAccessMiddleware.cs` | `cash-bank/*`, `chart-of-accounts`, `fund-codes`, `asset-categories`, `asset-disposals`, `asset-maintenance`, `stock-items`, `donor-communications`, `disbursements`, `partner-compliance`, `partner-reports`, `sub-grantees`, `goods-receipts`, `supplier-invoices`, `payment-requests`, `procurement-plans`, `rfqs`, and `suppliers` all bypass module subscription checks. |
| **2.5** | **19 financial permissions missing from `DbUp/SeedData/`** | `CashBank` (14), `Donors` (1), `Partnerships` (4) | `donors.grants.update`, `partnerships.compliance.update`, `partnerships.dashboard.read`, `partnerships.disbursements.update`, `partnerships.reports.update`, and all 14 `cashbank.*` permissions return 403 for non-SuperAdmins. |
| **2.6** | **Low validation coverage (26 validators for 83 commands — 31%)** | `FundAccounting` (4/13), `CashBank` (1/10), `Procurement` (6/23), `Assets` (4/13), `Donors` (2/9), `Partnerships` (9/15) | 57 financial write commands bypass `ValidationBehavior` and rely on domain exceptions (which currently return HTTP 500). |

---

## 3. P2 Medium Flaws & Improvement Needs

1. **No 3-Way Match Enforcement in `Procurement`:** `PurchaseOrder`, `GoodsReceivedNote`, `SupplierInvoice`, and `PaymentRequest` exist as separate entities, but invoice/payment approval does not automatically verify `InvoiceQty <= ReceivedQty <= OrderedQty` and `InvoiceAmount <= POAmount`.
2. **Inconsistent `CashBank` File Organization:** Unlike the other 24 modules (one folder/file per command and validator), `CashBank` bundles multiple commands, handlers, and one validator inside single files (`CashTransactionCommands.cs`, `PettyCashCommands.cs`, `ReconciliationCommands.cs`), making validator discovery and maintenance inconsistent.
3. **No Sufficient-Funds / Overdraft Guard in `CashBank`:** `PostCashTransactionCommandHandler` calls `account.ApplyBalanceDelta(...)` without checking whether a disbursement drives a non-overdraft bank account or `PettyCashFund` negative.
4. **No Automated Depreciation Batch Job (`Assets`):** `Asset` tracks `AnnualDepreciation` and `AccumulatedDepreciation`, but there is no Hangfire recurring job to post monthly/annual depreciation or emit GL depreciation entries.
5. **Minimal `CashBank` Tests:** Only **4 `[Fact]` tests** cover the entire `CashBank` module (vs 13–17 in peer modules), and none test concurrent balance posting, void reversals, or reconciliation balancing.

---

## Phase 4 Remediation Checklist

- [ ] Add Maker-Checker Segregation of Duties (`CreatedBy != _currentUser.UserId`) to all financial approval/posting handlers across all 6 modules
- [ ] Configure PostgreSQL `xmin` optimistic concurrency on `BankAccount`, `PettyCashFund`, `StockItem`, `Budget`, `BudgetLine`, and `JournalEntry`
- [ ] Add `FiscalPeriod` lock checks to `PostJournalEntryCommandHandler` and `SubGranteeId`/grant-ceiling checks to `CreateDisbursementCommandHandler`
- [ ] Fix `CashBank` infrastructure: add `cashbank` schema (`0001`), RLS script (`FORCE`), `1030_seed_cashbank_permissions.sql`, replace `KeyNotFoundException` with `NotFoundException`, and add missing validators
- [ ] Wire financial outbox integration events (`PaymentApproved` → `CashBank`/`FundAccounting`, `CashTransactionPosted` → `JournalEntry`, `DisbursementApproved` → `FundAccounting`)
- [ ] Add `FORCE ROW LEVEL SECURITY` to `0014`, `0015`, `0016`, `0028` and seed the 5 missing `Donors`/`Partnerships` permissions
- [ ] Replace `CountAsync() + 1` in `RegisterAssetCommandHandler` with a PostgreSQL sequence, propagate `CancellationToken` across all 29 controllers, and map domain exceptions to 400/422
