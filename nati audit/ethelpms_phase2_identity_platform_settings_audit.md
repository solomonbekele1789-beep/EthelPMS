# EthelPMS — Phase 2 Audit Report: Identity, PlatformAdmin & Settings

**Date:** 2026-11-29  
**Scope:** `src/Modules/Identity` (138 files, 6 controllers), `src/Modules/PlatformAdmin` (78 files, 4 controllers), `src/Modules/Settings` (54 files, 4 controllers)  
**Phase 2 Readiness Verdict:** **Critical Privilege Escalation & Broken Provisioning** (7 P0 Blockers, 7 P1 High-Severity Flaws, 6 P2/Dead-Code Issues)

---

## Executive Summary

Phase 2 uncovered two **full platform takeover vulnerabilities**: any tenant's Organization Admin can self-escalate to `SuperAdmin` by creating a role literally named `"SuperAdmin"`, and every provisioned tenant admin is automatically granted `settings.system.manage`, allowing them to overwrite global platform-wide `SystemSettings`. In addition, tenant provisioning generates an admin password-setup token and immediately discards it without sending an email, `EmailService` reads the wrong configuration keys (`FromEmail` vs `SenderEmail`), and `PlatformAdmin`'s Tenant Access Keys feature has no authentication handler anywhere in the backend.

| Module | Controllers | Commands / Validators | Tests (`[Fact]`) | Verdict | Top Blocker |
| :--- | :---: | :---: | :---: | :--- | :--- |
| **Identity** | 6 | 20 / 17 | 19 | **Blocker** | Tenant admin can create a `"SuperAdmin"` role; cookie/JSON token leak; `EmailService` config mismatch + HTML injection |
| **PlatformAdmin** | 4 | 11 / 6 | 8 | **Blocker** | Provisioning discards admin setup token (never emailed); Access Keys never authenticated + IDOR on revoke; no cache invalidation on suspend/toggle |
| **Settings** | 4 | 7 / 6 | 14 | **Blocker** | Global `SystemSetting` editable by any tenant admin; all 4 controllers bypass `ModuleAccessMiddleware`; `CancellationToken` dropped everywhere |

---

## 1. P0 Production Blockers

### 1.1 Full `SuperAdmin` Privilege Escalation via Role Creation (`Identity`)
- **Files:** `Identity.Application/Roles/Commands/CreateRole/CreateRoleCommandHandler.cs:20-34`, `Identity.Application/Roles/Commands/UpdateRole/UpdateRoleCommandHandler.cs:14-29`, `SharedKernel/Authorization/PermissionAuthorizationHandler.cs:29`
- **Problem:** `PermissionAuthorizationHandler` and the `"SuperAdmin"` policy grant full platform-wide access to any user carrying `"roles": "SuperAdmin"`. Neither `CreateRoleCommandHandler` nor `UpdateRoleCommandHandler` blocks the reserved role name `"SuperAdmin"` (or blocks attaching `platform.*` permission IDs). Any tenant Organization Admin can call `POST /api/v1/roles` with `"name": "SuperAdmin"`, assign it to themselves via `POST /api/v1/users/{id}/roles`, re-login, and take over the entire SaaS platform (`/api/v1/platform/*`, `/hangfire`, and all other tenants).
- **Fix:** Reject reserved system role names (`SuperAdmin`, `PlatformAdmin`) case-insensitively in `CreateRoleCommandHandler`, `UpdateRoleCommandHandler`, and `Role.Create()`; forbid non-SuperAdmins from attaching any permission with `code.StartsWith("platform.")`; validate all `PermissionIds` exist in `UpdateRoleCommandHandler` (currently skipped) and enforce unique role names on update.

### 1.2 Cross-Tenant Global `SystemSettings` Overwrite (`Settings` + `PlatformAdmin`)
- **Files:** `Settings.API/Controllers/SystemSettingsController.cs:18-25`, `Settings.Domain/Entities/SystemSetting.cs`, `PlatformAdmin.Infrastructure/Services/TenantProvisioningService.cs:101`
- **Problem:** `SystemSetting` has no `OrganizationId` (it is global across all tenants). However, `SystemSettingsController` guards endpoints with `[RequirePermission("settings.system.manage")]`—and `TenantProvisioningService` assigns `WHERE p.code NOT LIKE 'platform.%'` to every tenant's Organization Admin. Every tenant admin can therefore read and mutate global platform settings for all organizations.
- **Fix:** Restrict `SystemSettingsController` with `[Authorize(Policy = "SuperAdmin")]` (or rename the permission to `platform.settings.manage`), and ensure `DevelopmentDataSeeder` and `TenantProvisioningService` never grant platform-global permissions to tenant roles.

### 1.3 Tenant Provisioning Discards Admin Setup Token — New Tenants Cannot Log In (`PlatformAdmin`)
- **File:** `PlatformAdmin.Infrastructure/Services/TenantProvisioningService.cs:134-149`
- **Problem:** Step 4 (`CreateAdminUser`) generates a 64-byte `setupToken`, inserts its SHA-256 hash into `identity.password_reset_tokens` (24-hour expiry), and **never emails `setupToken` to `tenant.AdminEmail` or returns it**. The new admin user has `password_hash = ''`, no setup email is sent, and `TenantProvisionedIntegrationEvent` has 0 consumers—leaving every newly provisioned tenant locked out.
- **Fix:** Dispatch the password-setup email (via `IEmailService` or an outbox-backed consumer in `Identity`) after the provisioning transaction commits, and publish `TenantProvisionedIntegrationEvent` via `IOutboxWriter` instead of direct in-memory `IPublisher`.

### 1.4 Broken Cookie Security, Token Leak & Unenforced CSRF (`Identity`)
- **File:** `Identity.API/Controllers/AuthController.cs:37-50, 114-145`
- **Problem:**
  1. **Defeats `HttpOnly` cookies:** `Login` sets `HttpOnly` cookies for web clients *and* returns raw `accessToken` and `refreshToken` in the JSON body—exposing tokens to XSS.
  2. **RFC 6265bis `__Host-` prefix violation:** `RefreshTokenCookie = "__Host-refresh-token"` sets `Path = "/api/v1/auth"`. Browsers reject any `__Host-` cookie whose `Path` is not `"/"` (or where `Secure = false` on HTTP).
  3. **CSRF theater:** `SetAuthCookies` writes `XSRF-TOKEN` via `IAntiforgery`, but `UseAntiforgery()` / `[ValidateAntiForgeryToken]` is never enforced on any mutating endpoint.
- **Fix:** Use `Path = "/"` on `__Host-refresh-token` (or drop the `__Host-` prefix), stop returning raw tokens in JSON responses for cookie-authenticated web clients, enforce antiforgery validation on state-changing endpoints when cookie auth is used, and reduce `AccessTokenExpirationMinutes` from `360` (6 hours) to `15–30` minutes.

### 1.5 `EmailService` Config Key Mismatch & HTML Injection (`Identity`)
- **File:** `Identity.Infrastructure/Services/EmailService.cs:25, 39, 55, 71-86` vs `Host/appsettings.json:37-44`
- **Problem:**
  1. `appsettings.json` defines `EmailSettings:SenderEmail` and `EmailSettings:SenderName`, but `EmailService` reads `EmailSettings:FromEmail` and `EmailSettings:FromName`—silently ignoring configured sender values.
  2. `firstName` and `organizationName` are interpolated directly into HTML email bodies without `WebUtility.HtmlEncode(...)`, enabling HTML/phishing injection in invitation and password-reset emails.
  3. Ignores `EmailSettings:UseSsl` and hardcodes `SecureSocketOptions.StartTls`.
- **Fix:** Align config keys (bind a strongly typed `EmailSettings` options class with validation), HTML-encode all interpolated user/org strings, and honor `UseSsl`.

### 1.6 `CurrentUserService.OrganizationId` Ignores `"org_id"` Claim (`Identity`)
- **File:** `Identity.Infrastructure/Services/CurrentUserService.cs:16-17`
- **Problem:** `CurrentUserService.OrganizationId` reads only `"tenant_id"`, whereas `TenantResolutionMiddleware` accepts `"tenant_id"` or `"org_id"` and `appsettings.json` configures `"MultiTenancy:ClaimType": "org_id"`. Any token carrying `"org_id"` without `"tenant_id"` resolves `OrganizationId = Guid.Empty`, triggering `MultiTenantDbContext`'s fail-open filter.
- **Fix:** Check `"tenant_id"` with fallback to `"org_id"` (or read the configured claim type consistently across both services).

### 1.7 `CreateUserCommandHandler` Global Email Collision + Email Sent Before Commit (`Identity`)
- **File:** `Identity.Application/Users/Commands/CreateUser/CreateUserCommandHandler.cs:29-85`
- **Problem:**
  1. Uniqueness is checked per organization (`u.Email == ... && u.OrganizationId == _currentUser.OrganizationId`), yet `LoginCommandHandler.cs:22` and `ForgotPasswordCommandHandler.cs:21` look up users globally by `u.Email` alone—duplicate emails across two organizations break login nondeterministically.
  2. `setupToken` omits `Purpose = "password_setup"`.
  3. `SendPasswordSetupEmailAsync()` is called *before* `_db.Users.Add(user); await _db.SaveChangesAsync()`—if DB persistence fails, a broken invite email is still sent.
- **Fix:** Enforce global email uniqueness (or require tenant slug/context on login), explicitly set `Purpose = "password_setup"`, and send emails only *after* `SaveChangesAsync()` succeeds.

---

## 2. P1 High-Severity Flaws

| # | Flaw | Location | Detail & Fix |
| :--- | :--- | :--- | :--- |
| **2.1** | **Access Keys have no authentication handler + IDOR on Revoke** | `PlatformAdmin.API/Controllers/AccessKeysController.cs:35`, `RevokeAccessKeyCommandHandler.cs` | `AccessKeysController.Revoke(tenantId, keyId)` drops `tenantId` completely (allowing cross-tenant revocation by `keyId`). Worse, **zero code in `Host`, `SharedKernel`, or `Identity` ever validates API access keys**—the entire feature is inert. |
| **2.2** | **No cache invalidation or token revocation on tenant suspend / module toggle** | `SuspendTenantCommandHandler.cs`, `ToggleModuleCommandHandler.cs` | Neither handler invalidates `IMemoryCache` key `tenant:info:{tenantId}` (cached for 2 minutes in `TenantResolutionMiddleware`), and `SuspendTenantCommandHandler` never revokes the tenant's active refresh tokens. |
| **2.3** | **Synchronous blocking DB query inside `JwtTokenService` + hardcoded TTLs** | `JwtTokenService.cs:37`, `LoginCommandHandler.cs:62,72`, `RefreshTokenCommandHandler.cs:48,58` | `GenerateAccessToken` executes a synchronous `_db.Organizations...FirstOrDefault()` even though callers already loaded `org`. Both login and refresh handlers hardcode `ExpiresIn: 21600` and `AddDays(7)` instead of reading `JwtSettings`. |
| **2.4** | **Uncached DB hit on every RBAC check in `PermissionService`** | `Identity.Infrastructure/Services/PermissionService.cs:36-50` | Opens a brand-new `NpgsqlConnection` on every `HasPermissionAsync` call with zero caching. When a user has >20 permissions (`perm_hash` mode), every API request triggers an extra DB round-trip. |
| **2.5** | **Cross-schema raw SQL without transaction in `TenantProvisioningService`** | `PlatformAdmin.Infrastructure/Services/TenantProvisioningService.cs:54-145` | Directly inserts into `identity.*` tables via raw Dapper SQL across 5 separate connections with no enclosing transaction—partial failures leave orphaned organizations, roles, and users. |
| **2.6** | **Unhandled domain exceptions return HTTP 500 in `SystemSetting`** | `Settings.Domain/Entities/SystemSetting.cs:40,56` | Throws `InvalidOperationException` (read-only setting) and `ArgumentException` (invalid type), neither of which `GlobalExceptionHandler` maps—causing HTTP 500 instead of 400/422. Also `SettingDataType.Json => true` performs zero JSON validation. |
| **2.7** | **Missing `CancellationToken` & `ModuleAccessMiddleware` bypass in `Settings`** | All 4 controllers in `Settings.API/Controllers/*.cs` | None of the 4 controllers accept or forward `CancellationToken` to MediatR, and all 4 routes (`alert-thresholds`, `approval-configs`, `org-settings`, `system-settings`) are unmapped in `ModuleAccessMiddleware`. |

---

## 3. P2 Medium Flaws, Nonsense & Dead Code

1. **`SettingsDbContext` writes into the `dashboards` schema (`SettingsDbContext.cs:25`):** `modelBuilder.HasDefaultSchema("dashboards");` mixes Settings tables (`org_settings`, `system_settings`, `approval_configs`, `alert_thresholds`) into the `dashboards` schema instead of a dedicated `settings` schema, breaking module data isolation.
2. **Account-enumeration via distinct login errors (`LoginCommandHandler.cs:26-29`):** Deactivated and locked-out accounts return `403 Forbidden` / `423 Locked` *before* verifying the password, allowing unauthenticated attackers to enumerate valid accounts and their status.
3. **N+1 permission validation in `CreateRoleCommandHandler.cs:26-30`:** Executes one `AnyAsync()` DB query per `PermissionId` inside a `foreach` loop instead of a single `Where(p => request.PermissionIds.Contains(p.Id)).CountAsync()` check.
4. **`TenantUsageReader` silently swallows all DB errors (`TenantUsageReader.cs:40-50`):** Returns `0` users, `0` projects, and `0` bytes on SQL errors—masking schema mismatches (e.g., `content.documents`) and making quota enforcement unreliable.
5. **Double `SaveChangesAsync()` in `LoginCommandHandler` & `RefreshTokenCommandHandler`:** Calls `StoreRefreshTokenAsync` (which calls `SaveChangesAsync`) and then immediately calls `_db.SaveChangesAsync()` again.
6. **Weak test coverage for critical security paths:** `Identity.Tests` has 19 `[Fact]`s, `PlatformAdmin.Tests` has 8, and `Settings.Tests` has 14—none test cross-tenant isolation, `SuperAdmin` role-name escalation, refresh-token reuse revocation, or `SystemSetting` access control.

---

## Phase 2 Remediation Checklist

- [ ] Block reserved role names (`SuperAdmin`) and `platform.*` permissions in `CreateRoleCommandHandler` / `UpdateRoleCommandHandler`
- [ ] Lock `SystemSettingsController` behind `[Authorize(Policy = "SuperAdmin")]` and exclude platform-wide permissions from tenant admin seeding
- [ ] Send the password-setup email in `TenantProvisioningService` (or via an outbox consumer) and wrap provisioning steps in a transaction or compensating saga
- [ ] Fix `AuthController` cookies (`Path = "/"` on `__Host-refresh-token`, stop returning raw tokens in JSON for web cookie logins, enforce CSRF, cut JWT TTL to 15–30 min)
- [ ] Fix `EmailService` config keys (`SenderEmail`/`SenderName`), HTML-encode email template variables, and honor `UseSsl`
- [ ] Align `CurrentUserService.OrganizationId` to read `"tenant_id"` / `"org_id"` consistently and pass `orgName` into `GenerateAccessToken` (removing the sync DB call)
- [ ] Fix `CreateUserCommandHandler` (set `Purpose = "password_setup"`, send email *after* `SaveChangesAsync`, resolve global vs per-org email uniqueness)
- [ ] Either implement an API Key authentication handler for `TenantAccessKey` (and fix the `Revoke` IDOR by scoping on `tenantId`) or remove the dead Access Keys feature
- [ ] Invalidate `tenant:info:{tenantId}` cache on `SuspendTenant` and `ToggleModule`, and revoke active refresh tokens on tenant suspension
- [ ] Fix `SystemSetting` exception types (`BusinessRuleException` / `ValidationException`), validate JSON values with `JsonDocument.Parse`, forward `CancellationToken` in all 4 `Settings` controllers, and move `SettingsDbContext` out of the `dashboards` schema
