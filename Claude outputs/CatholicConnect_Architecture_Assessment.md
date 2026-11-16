# Catholic Connect: Architecture, Security, Performance and Claude Knowledge-Base Assessment

**Project:** `D:\Project\OptionC_CatholicConnect` · **Date:** 16 Nov 2026 · **Scope:** read-only review. No file in your project was changed.

---

## 0. How this assessment was done (and what could not be verified)

**What I read.** I read the file listings of every folder (build output skipped). I read these files in full: `CLAUDE.md`, the root and backend `.gitignore`, `Directory.Build.props`, the shared backend code (`CommonServiceExtension`, `CommonAppExtension`, `JWTSetting`, `CorsExtension`, `GlobalExceptionHandlerMiddleware`, `LoggingContextMiddleware`, `SerilogExtension`, `FluentValidationFilter`, `DapperHandler`, `HashEncryption`), the Gateway `Program.cs` and its appsettings, the Diocese and Parish `Program.cs` / `ServiceExtension.cs`, the Diocese appsettings, the Database `README.md`, scripts `042`, `005`, `086` and `103`, the parish frontend core (`package.json`, `.env.*`, `httpClient.ts`, `sessionStore.ts`, `queryClient.ts`, `RichTextView.tsx`, `richText.ts`, `index.html`, `public/web.config`), all 4 skills, the Platform, Diocese, Parish and ParishAcutis architecture notes, the Event, EventAcutis and Donor backend notes, and `.claude/phases/Parish/PHASES.md`.

**Not Verified** (marked this way in the text below):

| Item | Why |
|---|---|
| Controller bodies, `[Authorize]` / `[AllowAnonymous]` attributes, `FeatureAccessFilter`, `JwtTokenGenerator` code | These files sit 8 folders deep. The file bridge only reaches 7 levels, so I could not open them. I relied on the architecture notes for them. |
| Which files git actually tracks, history, branches | `.git` was not read. |
| CI/CD outside the repository (Azure DevOps, a build server) | Nothing is in the repo. It may exist elsewhere. |
| Production hosting (IIS sites, firewall, TLS termination) | No deployment files beyond `web.config` and the publish settings. |
| Real data volumes, current response times, SQL execution plans | No runtime access. |
| The other five frontend apps in detail | I reviewed `parish` as the reference app. The notes say the shared files must stay identical. |

---

## A. Existing Architecture Overview

### A.1 What is available

| Area | Current implementation |
|---|---|
| Backend | .NET 10, `CatholicConnect.slnx`. One YARP **Gateway** (:5080). Six services (ParishAcutis :5081, EventAcutis :5082, Diocese :5083, Parish :5084, Event :5085, Donor :5086), each split into **API / Application / Infrastructure**. Shared projects: `Core` (hosting, auth, Swagger, middleware), `Persistence` (Dapper handler), `Unified` (constants, ResultArgs, helpers, mail, files, Excel), `DPCommon` (Diocese + Parish shared logic) and `EDCommon`. |
| Maturity by service | **Parish** (phases 0–13, ~141 API files) and **Diocese** (~88 API files, 29 controllers) are largely built. **ParishAcutis** is built (phases 0–9). **Event** has its foundation (Authentication). **EventAcutis** and **Donor** are skeletons. |
| Data access | Dapper through `IDapperHandler`, stored procedures first. Each service has three constant files (`QueryText.cs`, `StoredProcedure.cs`, `Params.cs`). **No Entity Framework.** That is a deliberate decision, so the EF part of your brief does not apply. |
| Database | SQL Server, a single business DB (`optionccom_parish` / `CatholicConnect`) with a schema per service (`dbo` for shared objects). About 150 numbered, re-runnable scripts in `Source/Database/2.Script`, one-time scripts in `1.GoLiveScript`, and a separate audit-log DB filled by Serilog. |
| API conventions | Route `api/v1/{Controller}/{Action}`. `ResultArgs` envelope with explicit `StatusCode` / `StatusMessage` from message catalogs. FluentValidation runs as a global action filter. Paged lists use `PagedQueryDTO` → `PagedResult<T>`. |
| Auth | Symmetric JWT (HS256) issued by the Diocese, Parish and ParishAcutis services (and Event per its note), validated by every service. Server-side per-action permissions come from `FeatureAccessFilter`, a global MVC filter (code Not Verified). `UserContextData` is rebuilt from the token claims. |
| Logging / errors | Serilog writes to the console, a daily file (30 days) and SQL tables (`_audit_log`, `_error_logs`, `_warning_logs`, `_debug_logs`). `GlobalExceptionHandlerMiddleware` returns a safe 500 with a TraceId. |
| Frontend | Six independent apps (Vite 8, React 19, TypeScript 6, Tailwind 4, TanStack Query/Table, RHF + zod, zustand, axios, Vitest), one per API. The shared code under `src/app` is copied byte-for-byte into all six (rule F-15). IIS `web.config` handles the SPA fallback and caching. |
| Testing | About 430 xUnit test files (API controller and validator tests, Application service tests, shared tests). PowerShell end-to-end scripts and `db-test-*.sql` scripts sit inside `.claude/phases/*`. 100,000-row plan checks are recorded in the phase logs. |
| Build quality gates | `TreatWarningsAsErrors`, `AnalysisLevel=latest`, `EnforceCodeStyleInBuild` and a 19 KB `.editorconfig`. Frontend `npm run check` runs tsc, ESLint with `--max-warnings 0`, Vitest and the build. |
| Environments | Development / Pilot / Staging / Live appsettings. Placeholders `<set-from-environment>` for secrets. User-secrets IDs exist on the API projects. |
| CI/CD | **None found in the repository** (no `.github`, no `azure-pipelines.yml`, no Dockerfile). Deployment looks like manual IIS publish (`IsTransformWebConfigDisabled`). |
| Claude knowledge | A single root `CLAUDE.md` with a routing table. 4 skills in `.claude/skills`. 21 architecture notes in `.claude/architecture/{Platform,Service}/{backend,database,frontend}/SKILL.md`. Migration phase files in `.claude/phases`. People-facing docs in `Doc/`. |

### A.2 Standards already followed

Layering is consistent everywhere (Controller with a one-line return → Service as the only try/catch → Repository → stored procedure). Every member has XML comments. There are no inline SQL names, no magic numbers, at most 3 parameters per method, and typed settings. `ActionId` values come from `DefaultNumber` and stay in sequence. DTO inheritance and Title Case messages are used throughout. Tests ship in the same change. Lists are paged, sorted and searched in SQL with whitelisted sort columns. Scripts are re-runnable and objects are named per schema. Frontend: page → hook → service → `httpClient`, shared loaders, server-side lists, no message text built in the UI.

---

## B. What Is Already Good (keep these)

| # | Implementation | Why it is worth keeping |
|---|---|---|
| B1 | **Strict, uniform layering and the three-file data layer** | New code is predictable and easy to review, and it suits AI-assisted work well because Claude can mirror one feature for the next. |
| B2 | **Stored procedures with typed parameters, and dynamic SQL limited to one exception** (custom reports use `QUOTENAME` + `sp_executesql`) | This is strong protection against SQL injection (OWASP A03 / API8) with a single, documented, reviewed exception. |
| B3 | **Zero-warning build with analyzers set to `latest`**, plus the frontend `check` script | This catches a whole class of defects before review and is the right foundation for CI. |
| B4 | **Global FluentValidation filter + server-side `FeatureAccessFilter` + `UserContextData` from claims; audit columns never taken from the client** | This addresses Broken Object/Function Level Authorization (API1/API5) and mass assignment (API3) by design. The filter code itself is Not Verified. |
| B5 | **JWT validation hardening**: the host refuses to start if the key is shorter than 32 chars, `ClockSkew = 0`, issuer and audience are validated | This prevents the classic weak-key and lenient-expiry mistakes. |
| B6 | **Safe global exception handling** (no exception detail sent, TraceId returned and logged) | This avoids information disclosure (A05). |
| B7 | **Performance by design**: server paging with `OFFSET/FETCH` and the count in the same call, a CASE-whitelist sort with a tie-breaker, SARGable predicates, filtered indexes created with the tables, plans checked at 100k rows | This is the single most important thing for production throughput, and it is already a rule. |
| B8 | **Re-runnable, numbered scripts; never edit an applied script; schema per service** | This is safe to re-apply and clear about ownership. |
| B9 | **Crypto primitives in `HashEncryption`**: PBKDF2-SHA256 with 600k iterations, `FixedTimeEquals`, AES-GCM, CSPRNG tokens | These are correct, modern implementations (see C1 for why the password one is no longer used). |
| B10 | **Server-side HTML sanitising** (`HtmlSanitizer`, allow-list) before rich text is saved | This is the correct primary XSS control. |
| B11 | **Rate limiting on the anonymous public registration** (20 calls/min per IP) | Protects the one public write surface. |
| B12 | **File handler confined to `Doc_BasePath`** with traversal rejection; 10 MB request limit at the gateway | Prevents path traversal and resource exhaustion through uploads. |
| B13 | **Frontend HTTP client**: timeout, retry only on safe methods, error mapping, 401 → sign-out, correlation id sent; Query client does not retry 4xx | This is a solid, defensive client. |
| B14 | **Migration discipline**: PHASE / LOG / TEST / SUMMARY per phase, MAPPING and inventory per legacy module, owner decisions numbered (P-numbers) | It gives you an excellent audit trail of why things are the way they are. |
| B15 | **The Claude knowledge base already avoids verbatim duplication** | Only about 1% of text repeats across the 21 notes and 4 skills (measured). `CLAUDE.md` routes by task. The structure is sound; the problem is **size and granularity** (section E). |

---

## C. What Needs Improvement

Each item states the issue, why it matters, and the recommended fix. Effort is a rough estimate.

### C1. Passwords are stored reversibly *(Critical, security)*
- **Status:** By owner decision (2026-11-10), passwords are encrypted with AES-256 in SQL Server (`042_dbo_PasswordEncryption.sql`). Anyone with `CONTROL` on `PasswordCertificate` (db_owner, sysadmin, the app login) can read every password with `dbo.fn_PasswordDecrypt`. The PBKDF2 hash was removed (`049`). Plain-text passwords also travel to the database as procedure parameters.
- **Why it matters:** This falls under OWASP A02 (Cryptographic Failures) and A07 (Identification and Authentication Failures). A single DB compromise, a leaked backup together with the master-key password, or a malicious DBA exposes every user's password. Many users reuse passwords elsewhere, so the impact goes beyond your system. It also creates a data-protection liability (passwords count as personal data).
- **Recommendation:** Go back to a one-way hash. `HashEncryption.HashPassword/VerifyPassword` already exists and is correct. Replace the business need ("administrators must be able to read a password") with **admin-initiated reset**: generate a temporary password or a one-time link, force a change at next sign-in, and audit-log the reset. Migration: on each user's next successful sign-in, hash the decrypted password and null the encrypted column. After N days, force-reset the remaining accounts and drop the key and certificate.
- **If the owner keeps the decision:** record it as a formal risk acceptance. Give the app login only `EXECUTE` (never `fn_PasswordDecrypt` access), put the master-key password in a vault, and audit every call to `fn_PasswordDecrypt` with SQL Server Audit.

### C2. Sign-in has no lockout or throttling *(Critical, security)*
- **Status:** Listed as an open item in `phases/Parish/PHASES.md` and `Event/backend` ("Sign-in has no lockout or rate limit"). The rate limiter exists only on Parish public registration.
- **Why:** Credential stuffing and brute force (A07, API2 Broken Authentication). The DB-side password comparison also makes each attempt costly for the database.
- **Recommendation:** Reuse `AddPublicRateLimit` as a `SignIn` policy on every sign-in, forgot-password and reset endpoint (for example 5/min per IP plus 10/15 min per account). Add per-account lockout: `FailedSignInCount` and `LockedUntil` on `dbo.UserDetails` with progressive back-off, a neutral error message, and an audit-log entry for each failure.

### C3. Token lifetime, storage and revocation *(Critical, security)*
- **Status:** `AccessTokenMinutes` defaults to **1440 (24 h)**. There is **no refresh token** (no match anywhere in code or docs) and **no revocation**. The frontend keeps the token in zustand `persist` → **`localStorage`** (`cc-session`). Rich text is rendered with `dangerouslySetInnerHTML`.
- **Why:** A stolen token (through XSS, a shared PC or a browser extension) stays valid for a day. Disabling a user, changing a role or resetting a password does not end their existing sessions.
- **Recommendation (pragmatic, no new infrastructure):**
  1. Access token **15–30 min**. Add a **refresh token** that is random (`HashEncryption.CreateToken`), stored **hashed** in a `dbo.RefreshToken` table (UserId, TokenHash, ExpiresAt, RevokedAt, ReplacedBy), **rotated** on every use with reuse detection, and lasting 8–12 h of sliding idle time.
  2. Deliver the refresh token as an **`HttpOnly; Secure; SameSite=Strict` cookie** scoped to `/{service}/api/v1/Authentication`. Keep the access token **in memory only** (drop zustand `persist` for the token; persist only the user profile and menu). Because the cookie is used only on the refresh endpoint, add an anti-CSRF check there (`SameSite=Strict` plus an `Origin` check, or a double-submit header).
  3. Add a **`SecurityStamp` / token-version claim** checked in `UserContextData` or the `FeatureAccessFilter` (cached for about 1 min). Bump it on password change, role change or deactivation so existing tokens are revoked immediately.
  4. Sign-out revokes the refresh token server-side.

### C4. Swagger, Scalar and the start page are exposed in every environment *(Critical, before Live)*
- **Status:** `UseCommonAppSetup` and `MapApiHomeSetup` map `/swagger`, `/scalar` and `/` unconditionally. The gateway does the same.
- **Why:** It gives attackers a full map of the API (API9 Improper Inventory Management) and shows the environment name.
- **Recommendation:** Wrap them in a setting such as `if (app.Environment.IsDevelopment() || config.GetValue<bool>("ApiDocs:Enabled"))`, false for Live, optionally true for Staging behind auth or an IP allow-list.

### C5. CORS falls back to "any origin" *(High)*
- **Status:** `CorsExtension` uses `AllowAnyOrigin()` when the `Cors:AllowOrigin` setting is empty. The service notes state "No `Cors` section (any origin, no credentials)", and that is true for the Live files too.
- **Why:** Bearer tokens make this less dangerous than with cookies, but it becomes dangerous once you add the refresh cookie (C3). It also allows any site to call your APIs from a user's browser.
- **Recommendation:** Fail closed. Outside Development, an empty list should mean **no** origins (or the host refuses to start). Set an explicit list for each environment (the six SPA origins). CORS is needed only on the **gateway** if browsers never call the services directly.

### C6. Secrets and configuration hygiene *(High)*
- **Status:** `Diocese.API/appsettings.Development.json` contains a **real SQL login and password** (`User Id=optionc;Password=optionc` on `192.168.1.7`). This contradicts the ParishAcutis note ("the development connection string is in the API user-secrets, never in a committed file"). Whether git tracks this file is Not Verified. The Development JWT key is committed by design. Live/Pilot/Staging use placeholders, which is good.
- **Recommendation:** Move the dev connection strings to user-secrets in every service, rotate that SQL password, and give each app its own least-privilege SQL login (EXECUTE on schemas, no `db_owner`). Add **gitleaks** as a pre-commit and CI step. For Live, use environment variables or a vault (Azure Key Vault or Windows DPAPI-protected IIS environment variables).

### C7. Missing HTTP security headers and HTTPS enforcement on the services *(High)*
- **Status:** No HSTS, `X-Content-Type-Options`, `X-Frame-Options` / CSP `frame-ancestors`, `Referrer-Policy` or `Permissions-Policy` on the APIs or in the SPA `web.config`. `UseHttpsRedirection` is set only on the gateway. The services run plain HTTP on localhost in Live (acceptable only if ports 5081–5086 are firewalled to the gateway; Not Verified).
- **Recommendation:** Add a small shared header middleware in `Core` (APIs: `nosniff`, `DENY`, `no-referrer`, `Cache-Control: no-store` for authenticated JSON). Add `UseHsts()` on the gateway outside Development. Add to the SPA `web.config`: `Content-Security-Policy` (start with `default-src 'self'; connect-src 'self' https://api.<domain>; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'`; Jodit may need adjustments), `X-Content-Type-Options`, `Referrer-Policy` and HSTS.

### C8. Frontend renders server HTML with no client-side sanitiser *(High)*
- **Status:** `RichTextView` uses `dangerouslySetInnerHTML` and trusts the server sanitising (P67).
- **Why:** If one save path skips `ToSafeRichText` (an import, a legacy migration, a direct SQL fix), the result is stored XSS, and the token in `localStorage` (C3) would then be stolen.
- **Recommendation:** Add **DOMPurify** in `RichTextView` as defence in depth (about 20 KB), with the same allow-list as the server. Keep the server sanitiser as the primary control.

### C9. Data access: no cancellation, 300 s command timeout, and a new connection per call *(High, performance)*
- **Status:** `IDapperHandler` methods accept no `CancellationToken` (standard 0.15 says to forward one, but the handler cannot). `CommandTimeoutSeconds = 300`. Each call opens its own pooled connection, so multi-step writes rely on stored procedures for atomicity. That is fine, and it is the established pattern.
- **Why:** Under load or during a spike, abandoned requests keep running SQL for up to 5 minutes and hold pool connections (the default pool is 100). This is the most common way these APIs fall over during stress tests.
- **Recommendation:** Add an optional `CancellationToken` to `IDapperHandler` (through `CommandDefinition`) and pass `HttpContext.RequestAborted` down. Lower the default timeout to **30 s**, with a named longer timeout only for reports and imports. Set `Max Pool Size` and `Application Name` per service in the connection strings so you can see which service is using connections.

### C10. Script numbering collisions and no applied-scripts journal *(High, database)*
- **Status:** Rule 1 says "one flat number sequence", yet **42 numbers are used twice** (`067` to `108`: for example `070_Parish_Staff.sql` and `070_ParishAcutis_Parish_V4.sql`). This came from parallel work on the Parish and Diocese/ParishAcutis branches. Nothing records which scripts have run on which database. `2.Script/README.md` (35 KB) is maintained by hand as the catalogue.
- **Why:** The apply order becomes ambiguous (alphabetical order puts `Diocese` before `Parish`), and an environment can silently miss a script. On release day this risk is real.
- **Recommendation:** Do not renumber applied scripts. Freeze the existing pairs and document their order once. From now on, use a collision-free scheme: either reserve number ranges per stream, or switch to a timestamp prefix (`2026111601_Parish_X.sql`). Adopt **DbUp** (a small .NET console in `Source/Database/Runner`) or `sqlpackage`, so a `SchemaVersions` journal records what ran where. It works with your re-runnable scripts unchanged. The hand-written README catalogue can then shrink to the rules.

### C11. Observability: correlation, health and metrics *(High)*
- **Status:** The frontend sends `X-Correlation-Id` and reads it back from the response. The backend uses `TraceIdentifier`, so the two ids are never linked (no middleware reads or echoes the header). There are no health checks. Serilog SQL sinks use `AutoCreateSqlTable = true`, which needs DDL rights for the app login, and the tables grow without limit (Platform/database open item 4). Startup calls `CanConnect` synchronously with a 3 s timeout.
- **Recommendation:** In `LoggingContextMiddleware`, accept or generate `X-Correlation-Id`, push it to the LogContext, echo it on the response, and forward it through YARP. Add `AddHealthChecks().AddSqlServer()`, with `/health/live` and `/health/ready` per service and aggregated at the gateway (for IIS and load-balancer probes and for JMeter monitoring). Create the log tables by script and turn off auto-create. Add a retention job (for example 90 days for errors and 1 year for audit). Optional: OpenTelemetry metrics and traces to Seq or Grafana (see section D).

### C12. Shared frontend code copied six times *(Medium, maintainability)*
- **Status:** `src/app` and the design system are copied into six apps and must stay byte-identical (F-15). The brand roll-out already made three apps diverge ("deviation from F-15").
- **Why:** Every shared fix becomes six edits and six `npm run check` runs. Drift is checked by hand. For Claude, a shared change costs six times the tokens and risks missing an app.
- **Recommendation (keeps six independently deployable apps):** Use **npm workspaces** with one internal package `@cc/app-shell` (shared `src/app` and the design system) consumed by each app. The minimum alternative is a `scripts/sync-shared.ps1` plus a CI job that fails on drift. Decide this explicitly; it is a reversible, medium-size change.

### C13. Oversized shared files *(Medium)*
- **Status:** `Unified/ApiActionName.cs` is **116 KB** and `AppLogger.cs` is **54 KB**, each holding every service's members.
- **Why:** Every service recompiles on any change, merge conflicts are frequent, and Claude has to read large files.
- **Recommendation:** Split them with `partial` classes per service (`ApiActionName.Parish.cs`, …), or move service-specific action names into each service's API project. Only shared names stay in `Unified`.

### C14. Code-style enforcement gaps *(Medium)*
- **Status:** `.editorconfig` sets `SA1600=error`, but **StyleCop.Analyzers is not referenced**, so the `SA*` rules do nothing (the skill admits this). `CS1591` is off. As a result, the "XML comment on every member" rule (0.8) is enforced only by people and Claude.
- **Recommendation:** Either reference `StyleCop.Analyzers` in `Directory.Build.props` (and accept a one-time clean-up), or delete the inert `SA*` lines so the config stops promising something it does not enforce. Note: CLAUDE.md says "never add `<NoWarn>`", yet `Directory.Build.props` has `NoWarn 1591`. The skill documents this as the single exception; add that sentence to CLAUDE.md too (see E.3).

### C15. Test assets live inside Claude's knowledge folder *(Medium)*
- **Status:** `.claude/phases/**` holds about 55 PowerShell end-to-end scripts (up to 95 KB each) and `db-test-*.sql` files. There are no repository or integration tests in the .NET solution.
- **Why:** They are real regression assets, but they are not wired into any automated run, and they sit where Claude explores for knowledge. That wastes tokens when Claude browses phases.
- **Recommendation:** Move them to `Source/Tests/E2E/{Service}/` and `Source/Tests/Database/{Service}/`, keeping phase files linking to them, and run them in CI against a disposable test database (section D). Add a thin `Infrastructure.Tests` layer per service using **Testcontainers for SQL Server** or a CI test DB, so stored-procedure contracts are tested automatically.

### C16. Stale and conflicting documentation *(Medium, affects Claude's accuracy)*
See E.3 for the full conflict list. The most damaging: CLAUDE.md says "Diocese is being built, the other five services are still empty skeletons", while Parish and ParishAcutis are built. The Platform/backend note says "today no service has an endpoint, no [Authorize], no token issuing" and "Browser SPA (Source/Frontend, not started)". Claude reads these first and can reason from false premises.

### C17. Minor
- `Encoding.ASCII.GetBytes(SecurityKey)`: use UTF8, or better, store the key as Base64 and decode it. Low risk.
- The skills still use "entity configuration" wording (an EF term). Rename it to "limits class".
- The `Source/Frontend/catholicconnect` and `SourceChurch/` folders are mentioned in CLAUDE.md as "leave alone". Archive or remove them if they are dead.
- Remove the `.csproj.user` files from disk if git tracks them (they are ignored by `*.user`; tracking is Not Verified).

---

## D. What Is Missing

| Category | Missing item | Notes |
|---|---|---|
| Security | Refresh tokens, revocation, sign-in lockout and rate limit, security headers, CSP, environment-gated API docs, fail-closed CORS | C2–C7 |
| Security | Dependency and secret scanning | `dotnet list package --vulnerable --include-transitive`, `npm audit --omit=dev`, Dependabot or Renovate, gitleaks |
| Security | Security event monitoring | Log failed sign-ins, lockouts, 403s, password resets and permission changes as structured security events. Alert on spikes. |
| Security | DAST | OWASP ZAP baseline scan against Staging before each release |
| Database | Migration runner and journal; least-privilege SQL logins per service; log retention; backup and restore drill (including the master key if C1 stays) | C6, C10, C11 |
| Performance | Load-test suite, agreed SLOs, response caching for reference data | Section D.1 below. `IMemoryCache` is allowed by rule 0.28 item 9, but whether it is used is Not Verified. |
| Ops | Health checks, correlation id end to end, metrics and dashboards | C11 |
| CI/CD | Any pipeline at all | See D.2 |
| Release | Versioning and tagging, changelog, rollback runbook, environment promotion (Development → Pilot → Staging → Live) | Not found in the repo |
| Docs | ADRs (Architecture Decision Records) | Owner decisions (P-numbers) are scattered through notes and logs. Collect them in `Doc/Decisions/`. |

### D.1 Performance and load testing (Apache JMeter)

**Assessment of the current design:** It is fundamentally capable. The design is stateless, so APIs scale horizontally. SQL paging, whitelisted sorting and indexes are already rules, and plans are checked at 100k rows. The likely bottlenecks under load are: the **300 s command timeout with no cancellation** (C9), the **default 100-connection pool per service**, **synchronous Serilog SQL sinks** writing four tables on the request path (the MSSqlServer sink batches, but measure it), **DB-side password decryption on every sign-in** (C1), **reports and custom-report dynamic SQL**, and **Excel exports and imports** done in-request (no background queue).

**Workload model.** The figures below are assumptions; replace them with real numbers from the owner.

| Parameter | Assumed value |
|---|---|
| Dioceses / parishes per deployment | 5 / 500 |
| Named users | ~5,000 (staff, clergy, members) |
| Peak concurrent active users | **300** (Sunday or after-Mass; registration drives) |
| Think time | 5–15 s between requests |
| Mix | 70% reads (lists, details), 15% searches, 10% writes, 3% sign-in, 2% reports and exports |
| Peak throughput target | ≈ 300 users ÷ ~8 s ≈ **40 req/s sustained, 100 req/s burst** |

**Acceptance criteria (proposed SLOs, measured at the gateway):**

| Endpoint class | p95 | p99 | Error rate |
|---|---|---|---|
| Lookups and reference data | ≤ 200 ms | ≤ 400 ms | < 0.1% |
| Paged lists, detail, search | ≤ 500 ms | ≤ 1 s | < 0.5% |
| Create / update / delete | ≤ 800 ms | ≤ 1.5 s | < 0.5% |
| Sign-in | ≤ 1 s | ≤ 2 s | < 0.5% (excluding 401s) |
| Dashboards and reports | ≤ 2 s | ≤ 4 s | < 1% |
| Export / import (≤ 5k rows) | ≤ 10 s | ≤ 20 s | < 1% |

Resource limits during load: API CPU < 70% average, SQL Server CPU < 70%, no sustained growth in pool waits (`Max Pool Size` never reached), no memory growth over the endurance run (Gen2 heap flat), no SQL deadlocks, `PAGEIOLATCH` / `LCK_*` waits not dominant.

**Test types and pass criteria:**

| Test | Profile | Duration | Pass when |
|---|---|---|---|
| **Baseline** | 1–5 users | 10 min | Sets the p50 and p95 per endpoint; also run before and after every major release |
| **Load** | Ramp to 300 users over 10 min, hold | 30–60 min | All SLOs above met; error < 0.5% |
| **Stress** | Step +100 users every 5 min until failure | Until SLO break | Breaking point ≥ **2× peak (600 users)**; the system degrades gracefully (fast 503 or 429, not timeouts) and recovers within 2 min of load dropping |
| **Spike** | 50 → 600 users in 30 s, hold 5 min, back to 50 | 20 min | No 5xx cascade; p95 back to SLO within 2 min; no stuck connections |
| **Endurance (soak)** | 60–70% of peak (~200 users) | 4–8 h | No memory leak, stable p95 (drift < 10%), log tables and disk within budget |
| **Concurrency** | 50 users doing the **same** write (same family or member) | 10 min | No duplicates; 409s where rules say so; no deadlocks. Your PS scripts already test double submits, so this extends them. |

**JMeter implementation:**
- Keep one test plan per service in `Source/Tests/Performance/{Service}.jmx`, with shared fragments: `Login.jmx` (extract the token with a JSON Extractor, refresh it on expiry) and CSV data sets for users and ids.
- Use Thread Groups per persona (Diocese admin, Parish staff, Member), a Throughput Shaping Timer (plugin) for the profiles, and Uniform Random think time.
- Use **Duration and Response Assertions** set to the SLOs.
- Run in non-GUI mode: `jmeter -n -t Parish.jmx -l results.jtl -e -o report/ -Jusers=300 -Jrampup=600`. Use the **HTML dashboard** for reports. Use the **Backend Listener → InfluxDB + Grafana** for live charts.
- In CI, wrap the run with **Taurus** (`bzt`) so pass or fail thresholds (`p95>500ms for 60s, stop as failed`) gate a release (D.2).
- Test against a **production-sized Staging database** (anonymised volume: 100k members, 500 parishes); otherwise the results are meaningless.
- **Server-side metrics to watch during runs:** Windows perf counters (CPU, memory, `.NET` GC, thread pool queue length, ASP.NET requests queued), SQL Server (batch req/s, wait stats, PLE, deadlocks, top queries from Query Store), connection pool counters, gateway latency compared with service latency.

### D.2 CI/CD pipeline (recommended minimum)

The git host is Not Verified. The same stages work in GitHub Actions or Azure DevOps.

```text
PR pipeline (every pull request, must pass to merge)
  1. backend:  dotnet restore → dotnet build --no-incremental (warnings = errors) → dotnet format --verify-no-changes → dotnet test (+ coverage report)
  2. frontend: for each of 6 apps (matrix): npm ci → npm run check ; shared-code drift check (until C12)
  3. security: gitleaks ; dotnet list package --vulnerable ; npm audit --omit=dev --audit-level=high
  4. database: spin up SQL Server (container) → run DbUp over 2.Script twice (re-runnable check) → run db-test-*.sql
Main / release pipeline
  5. publish artifacts (dotnet publish per service + gateway; vite build per app, per environment)
  6. deploy to Pilot/Staging (web deploy / IIS) → DbUp against Staging → smoke tests (health + E2E PS subset)
  7. performance gate (Taurus/JMeter load profile) and OWASP ZAP baseline on Staging
  8. manual approval → Live → tag release vX.Y.Z → changelog
```

Branching: trunk-based development with short-lived `feature/*` branches, PRs to `main`, release tags, `hotfix/*` from the tag. Protect `main` (PR plus green pipeline plus one review).

---

## E. Token and Context Optimization (Claude skills, rules and knowledge base)

### E.1 Measured current state

Approximate tokens, measured at about 4 characters per token.

| File | Tokens | Loaded when |
|---|---|---|
| `CLAUDE.md` | ~3.1k | **Every session** |
| 4 skill descriptions | ~1.0k | **Every session** (descriptions are long; backend-api-standards alone is about 1,500 chars) |
| `skills/backend-api-standards` | **31.5k** | Any backend change |
| `skills/microservice-scaffold` | 11.2k | New or renamed service |
| `skills/frontend-standards` | 6.6k | Any frontend change |
| `skills/legacy-migration` | 6.2k | Migration work |
| `architecture/Platform/{backend,database,frontend}` | 9.6k / 7.3k / 8.7k | Layer work |
| `architecture/Parish/backend` | **49.3k**, of which **38.5k is the endpoint table** and 6.6k the test list | Any Parish backend work |
| `architecture/Parish/database` | 20.6k | Parish DB work |
| `architecture/Diocese/backend` | 19.0k | Diocese backend work |
| `Doc/Migration/ParishPortal/MAPPING.md` + Inventory | 28k + 7 × 20–35k | Migration phases |
| `Source/Database/2.Script/README.md` | 8.9k | DB work (catalogue of every script) |
| **Whole `.claude` folder** | **~240k** | — |

**Typical task cost under the current CLAUDE.md routing:**

| Task | Required reads | Context used before writing code |
|---|---|---|
| Add one Parish endpoint | CLAUDE + backend-api-standards + Platform/backend + Parish/backend (+ Parish/database for the procedure) | **≈ 94k–115k tokens** |
| Add one Diocese table and procedure | CLAUDE + DB README + Platform/database + Diocese/database + backend-api-standards | ≈ 60k |
| Add one Parish frontend page | CLAUDE + frontend-standards + Platform/frontend + Parish/frontend | ≈ 30k |
| Close a Parish migration phase | legacy-migration + PHASES + PHASE/LOG/TEST + MAPPING + inventory | ≈ 80k–150k |

Then the "update both places" rule makes Claude **re-read and edit** two of the largest files at the end of every change.

### E.2 Diagnosis

1. **Granularity, not duplication, is the cost driver.** Notes are monolithic and must be loaded whole. 80% of `Parish/backend` is a reference catalogue (endpoints and tests) that Claude needs one row of at a time.
2. **Reference data duplicates the code.** Endpoint tables, test lists and script catalogues restate what the code, the OpenAPI document and the folder listing already say. They drift (C16) and every change must update them by hand. This is a "single source of truth" violation, with the code as the source.
3. **History mixed with current rules.** Dates, "Development 2026-11-12", "since rework R4 / P62", "fixed 2026-11-10" belong in phase LOGs or ADRs, not in the notes Claude reads on every task.
4. **Rules restated in CLAUDE.md.** The "Backend agreements" and "Frontend agreements" sections repeat about 25 rules from the skills (0.8, 0.25–0.28, F-11 to F-15…). They are always loaded, and they create conflict risk (for example NoWarn).
5. **Skills don't use progressive disclosure.** `backend-api-standards` mixes always-needed rules (~8k) with templates and worked examples (~15k, needed only for a new feature from scratch), decisions (§19) and known deviations (§20).
6. **Architecture notes pretend to be skills.** They are named `SKILL.md` with skill front-matter ("Use this skill whenever…") but live outside `.claude/skills`, so they are never auto-discovered. They are loaded only because CLAUDE.md says so. The naming confuses both people and Claude.
7. **Nothing is reusable across projects.** Your .NET, Dapper and React standards are company-wide in nature, but they are written with Catholic Connect specifics mixed in, so the legacy CHMS project or the next project cannot reuse them.
8. **Non-knowledge assets in the knowledge folder.** About 2.5–3 MB of `.ps1` and `.sql` test scripts sit in `.claude/phases`.

### E.3 Conflicts found between instructions and the code

| # | Conflict | Where | Resolution |
|---|---|---|---|
| 1 | "Diocese is being built, the other five are empty skeletons" vs Parish and ParishAcutis built | `CLAUDE.md` line 3; `Doc/Backend/README.md` ("other three services are empty skeletons") | Update to the real status. Better: remove status from CLAUDE.md entirely and point to `phases/*/PHASES.md`. |
| 2 | "today no service has an endpoint, no [Authorize], no token issuing" and "Browser SPA (Source/Frontend, not started)" | `architecture/Platform/backend/SKILL.md` front-matter description and §0 | Rewrite §0 |
| 3 | "never add `<NoWarn>`" vs `NoWarn 1591` in `Directory.Build.props` | `CLAUDE.md` working agreements vs backend skill 0.16 | State the single exception in one place (the skill) and link to it |
| 4 | `SA1600 = error` vs StyleCop not referenced | `.editorconfig` vs build | C14 |
| 5 | "dev connection string in user-secrets, never committed" vs the password in `Diocese.API/appsettings.Development.json` | `ParishAcutis/backend` note vs code | C6 |
| 6 | "One flat number sequence" vs 42 duplicated numbers | `Source/Database/README.md` rule 1 vs `2.Script` | C10 |
| 7 | `HashEncryption.HashPassword` documented as available helper vs "never hash in C#" | `microservice-scaffold` / `Doc/Backend` vs DB README rule 9 | Resolve with C1 |
| 8 | Frontend F-15 "byte-identical" vs the brand applied to 3 apps only | `Platform/frontend` | Track as an explicit open item or fix with C12 |
| 9 | Phases README "today ParishAcutis" vs 5 services with phases | `architecture/README.md` layout block | Update |
| 10 | "entity configuration" wording in a no-EF solution | backend skill 0.17 and §5 | Reword |

### E.4 Optimised structure: principles

1. **CLAUDE.md is a router, not a rulebook.** ≤ 120 lines (~1.5k tokens): what the system is, the layout, the commands, the "load X before doing Y" table, and a handful of one-line non-negotiables that each link to their rule. No rule text that also lives in a skill.
2. **Path-scoped rules** for always-on but area-specific constraints: `.claude/rules/*.md` with `paths:` front-matter (for example `Source/Backend/**/*.cs`), so they load only when Claude touches matching files. Check that your Claude Code version supports `.claude/rules`. If it does not, keep them as files that CLAUDE.md links to.
3. **Skills use progressive disclosure:** `SKILL.md` ≤ ~400 lines (rules plus checklist, ~5–8k tokens), with `references/*.md` read only when needed (templates, examples, edge cases). Keep descriptions short (≤ 300 chars) and trigger-oriented.
4. **Generated reference, not hand-written reference.** Endpoint catalogues come from OpenAPI (a script writes `docs/generated/{service}-endpoints.md`, or Claude simply opens Swagger JSON or greps controllers). Test lists come from the folder listing. Script catalogues come from the DbUp journal or the filenames. Notes keep only what code cannot say: **purpose, rules, decisions, open items**.
5. **One fact, one home.** Service notes hold only that service's specifics. Platform notes never restate service indexes (link instead). This removes the "update both places" rule; it becomes "update the one place".
6. **History goes to logs and ADRs.** Phase LOG for chronology, `Doc/Decisions/ADR-NNN.md` for owner decisions (P-numbers map 1:1). Notes link to an ADR id and do not narrate it.
7. **Company standards are reusable.** Put generic .NET/Dapper/SQL/React standards in a **personal or organisation plugin** (or `~/.claude/skills`) shared by all projects. Each project adds only a thin `project-overrides` skill (§19 "Decisions of this solution").
8. **Subagents and commands keep the main context small.** Use review and verification agents that read the heavy standards in their own context and return only findings, plus slash commands for recurring workflows.

---

## F. Recommended Project Structure

```text
OptionC_CatholicConnect/
├── CLAUDE.md                          # ≤120 lines: overview, layout, commands, routing table, non-negotiables (links only)
├── .claude/
│   ├── settings.json                  # permissions, hooks (e.g., PostToolUse: dotnet format / eslint --fix on edited file)
│   ├── rules/                         # path-scoped, auto-loaded only for matching files (verify support in your version)
│   │   ├── backend.md                 #   paths: Source/Backend/**/*.cs      (~1.5k: the 15 must-rules as one-liners → skill refs)
│   │   ├── database.md                #   paths: Source/Database/**/*.sql    (~1k: naming, re-runnable, ActionId, no secrets)
│   │   ├── frontend.md                #   paths: Source/Frontend/**/*.{ts,tsx} (~1k)
│   │   └── security.md                #   paths: **/Authentication/**, **/Security/** (~0.8k)
│   ├── skills/
│   │   ├── backend-api-standards/
│   │   │   ├── SKILL.md               # ~6–8k: rules 0.x condensed + checklist §3 + "must not" §16
│   │   │   └── references/
│   │   │       ├── templates.md       # §5–§15 code templates (read only for a new feature)
│   │   │       ├── sql-objects.md     # §0.25 + §0.28 detail
│   │   │       ├── testing.md         # §0.23 + §17
│   │   │       ├── editorconfig.md    # §0.16 rule list
│   │   │       └── known-deviations.md# §20
│   │   ├── frontend-standards/        # SKILL.md + references/components.md, forms.md
│   │   ├── database-change/           # NEW: replaces the 3-file DB reading list; SKILL.md + references/
│   │   ├── microservice-scaffold/     # SKILL.md + references/file-templates.md
│   │   ├── legacy-migration/          # SKILL.md + references/phase-files.md, gates.md
│   │   └── security-review/           # NEW: OWASP/API Top-10 checklist tailored to this stack
│   ├── agents/                        # subagents: run in their own context, return findings only
│   │   ├── standards-reviewer.md      #   checks a diff against backend/frontend skills
│   │   ├── security-reviewer.md       #   checks a diff against security-review skill
│   │   └── doc-sync.md                #   updates the one affected service note after a change
│   ├── commands/                      # slash commands for recurring workflows
│   │   ├── new-endpoint.md            #   /new-endpoint <Service> <Feature> <Action>
│   │   ├── new-db-change.md
│   │   ├── phase-close.md
│   │   └── pre-release-check.md
│   ├── architecture/                  # rename files to README.md (they are reference docs, not skills)
│   │   ├── README.md                  #   index + "one fact, one home" rule
│   │   ├── Platform/{backend,database,frontend}.md   # ≤3k each: how it works, shared rules, open items
│   │   └── {Service}/
│   │       ├── backend.md             # ≤3k: identity, features list (1 line each), settings, open items
│   │       ├── database.md            # ≤3k: tables/procs by feature (names only), decisions
│   │       ├── frontend.md            # ≤2k
│   │       └── features/{Feature}.md  # optional, only for features with non-obvious rules
│   └── phases/                        # plans + PHASE/LOG/SUMMARY/TEST markdown only (no .ps1/.sql)
├── Doc/
│   ├── README.md
│   ├── Decisions/ADR-001-reversible-passwords.md …   # owner decisions (P-numbers) live here once
│   ├── Backend/  Frontend/  Database/  Operations/ (runbooks, deployment, rollback)
│   ├── Migration/{Module}/MAPPING.md, Inventory/     # unchanged (read by section, not whole)
│   └── generated/{service}-endpoints.md              # produced by a script from OpenAPI; never edited
└── Source/
    ├── Backend/  Frontend/  Database/ (+ Runner/ for DbUp)
    └── Tests/
        ├── E2E/{Service}/*.ps1        # moved from .claude/phases
        ├── Database/{Service}/*.sql   # db-test-*.sql moved here
        └── Performance/*.jmx, taurus.yml
```

**Cross-project reuse (single source of truth for shared standards):**

```text
~/.claude/  (or an organisation plugin "boscosoft-standards")
├── skills/
│   ├── dotnet-layered-api/       # Controller→Service→Repository, ResultArgs, FluentValidation, XML docs, analyzers
│   ├── dapper-sqlserver/         # SP-first, Params/StoredProcedure/QueryText, paging/sorting rules, script rules
│   ├── react-vite-standards/     # feature modules, TanStack Query, forms, loaders
│   └── secure-api-baseline/      # JWT/refresh, headers, CORS, rate limit, secrets, OWASP checklists
└── CLAUDE.md                     # personal preferences only
Project .claude/skills/project-decisions/SKILL.md   # only Catholic Connect specifics (§19, naming, ports, schemas)
```

**Example: the slimmed CLAUDE.md routing section**

```markdown
## Before you change anything
| Task | Load |
|---|---|
| Backend endpoint/service/repository/DTO/validator/test | skill `backend-api-standards` (+ `references/templates.md` only for a brand-new feature) and `.claude/architecture/{S}/backend.md` |
| Table / procedure / script | skill `database-change` and `.claude/architecture/{S}/database.md` |
| Frontend page/component | skill `frontend-standards` and `.claude/architecture/{S}/frontend.md` |
| Find an existing endpoint | grep `Source/Backend/src/Services/{S}/**/Controllers` or `Doc/generated/{s}-endpoints.md` — never load a whole catalogue |
Non-negotiables: zero warnings (backend 0.16) · user from UserContextData only (0.9) · numbered re-runnable scripts (DB rule 2) · npm run check per touched app · no secrets in files.
```

**Expected effect (estimated):** adding a Parish endpoint drops from about 94–115k to about **15–20k tokens** (CLAUDE 1.5k + rules 1.5k + skill 7k + Parish/backend 3k + one grep or feature file). DB changes drop from about 60k to about 12k. That is roughly a **70–85% reduction**, with fewer drift points because the catalogues are generated.

---

## G. Priority-Based Implementation Roadmap

| # | Priority | Area | Current status | Issue / gap | Recommended improvement | Expected benefit |
|---|---|---|---|---|---|---|
| 1 | **Critical** | Security | Reversible AES passwords by owner decision | Every password readable by DBAs or backup holders | Return to PBKDF2 (code exists); admin reset instead of read; staged migration (C1) | Removes the largest breach impact; compliance |
| 2 | **Critical** | Security | No sign-in throttling or lockout (open item) | Brute force, credential stuffing | Rate-limit policy on auth endpoints plus account lockout (C2) | Blocks automated attacks |
| 3 | **Critical** | Security | 24 h JWT, no refresh or revocation, token in localStorage | Stolen token valid for a day; no forced sign-out | 15–30 min access token, rotating refresh in HttpOnly cookie, security-stamp claim (C3) | Short exposure window; instant revocation |
| 4 | **Critical** | Security | Swagger, Scalar and start page in Live | Full API map exposed | Environment-gate them (C4) | Smaller attack surface |
| 5 | **Critical** | Security | Dev DB password in a committed appsettings file (tracking Not Verified) | Credential leak | User-secrets, rotate the password, gitleaks (C6) | No secrets in the repo |
| 6 | **Critical** | Database | 42 duplicate script numbers, no journal | Wrong or missed scripts at deployment | Freeze the order, new numbering scheme, DbUp journal (C10) | Repeatable, auditable deployments |
| 7 | **High** | Security | CORS any-origin fallback | Cross-site calls allowed | Fail-closed allow-list, gateway only (C5) | Correct origin policy before cookies arrive |
| 8 | **High** | Security | No security headers or CSP; HTTPS only at the gateway | Clickjacking, MIME sniffing, weaker XSS defence | Header middleware, HSTS, SPA CSP (C7) | OWASP A05 coverage |
| 9 | **High** | Security | `dangerouslySetInnerHTML` with server-only sanitising | Stored XSS if one path skips sanitising | DOMPurify in `RichTextView` (C8) | Defence in depth |
| 10 | **High** | Performance | No CancellationToken in Dapper, 300 s timeout | Connection exhaustion under spikes | Token plumbing, 30 s default, pool settings (C9) | Graceful degradation |
| 11 | **High** | Ops | No health checks, correlation id not linked, unbounded log tables | Hard to operate or debug in production | Health endpoints, correlation middleware, scripted log tables plus retention (C11) | Faster incident diagnosis |
| 12 | **High** | CI/CD | No pipeline in the repo | Quality gates depend on discipline | PR pipeline (build, test, check, scan, DB re-run) (D.2) | Automatic enforcement of your standards |
| 13 | **High** | Performance | No load tests or SLOs | Unknown capacity | JMeter suite, workload model, SLOs, Taurus gate (D.1) | Evidence for go-live |
| 14 | **High** | Claude KB | CLAUDE.md and notes contain false status statements | Claude reasons from wrong premises | Fix conflicts 1–10 (E.3) | Accurate AI output |
| 15 | **Medium** | Claude KB | Monolithic notes, 94–115k tokens per endpoint task | Cost, slower sessions, context pressure | Split skills (references/), shrink notes, generated catalogues, path rules (E.4/F) | ~70–85% fewer tokens per task |
| 16 | **Medium** | Claude KB | "Update both places" rule | Double edits, drift | One fact, one home; Platform links only | Less maintenance |
| 17 | **Medium** | Testing | E2E and DB tests in `.claude/phases`, no repository tests | Not automated; noisy for Claude | Move to `Source/Tests`, run in CI; Testcontainers repo tests (C15) | Automated regression coverage of SQL |
| 18 | **Medium** | Frontend | Shared code copied ×6; drift exists | Six-fold change cost | npm workspaces `@cc/app-shell`, or a drift check (C12) | One change, six apps |
| 19 | **Medium** | Backend | 116 KB `ApiActionName.cs`, 54 KB `AppLogger.cs` | Merge conflicts, rebuild-all | Partial classes per service (C13) | Faster builds, fewer conflicts |
| 20 | **Medium** | Quality | SA rules inert, CS1591 off | XML-doc rule not enforced | Reference StyleCop or remove the lines (C14) | Config matches reality |
| 21 | **Medium** | Docs | Decisions scattered (P-numbers) | Hard to find the rationale | `Doc/Decisions/ADR-*` | Single home for decisions |
| 22 | **Optional** | Reuse | Standards are project-specific | Not reusable for the CHMS or next project | Organisation plugin or user skills plus project-decisions skill (E.4 #7) | Same standards everywhere |
| 23 | **Optional** | Observability | File and SQL logs only | No metrics or traces | OpenTelemetry → Seq / Grafana | Dashboards and alerting |
| 24 | **Optional** | Security | — | No DAST | OWASP ZAP baseline on Staging | Catches config issues |
| 25 | **Optional** | API testing | PS scripts | Not shareable with QA | Bruno or Postman collections from OpenAPI | Easier manual and QA testing |
| 26 | **Optional** | Claude | — | Heavy reviews in the main context | Subagents (`standards-reviewer`, `security-reviewer`) and slash commands | Lean main context, consistent reviews |

---

## H. Final Recommendations

### H.1 Ideal architecture (evolution, not rewrite)

Keep the gateway, microservices, layered Dapper and stored-procedure core, and the per-API apps. They are sound and well disciplined. Add four thin cross-cutting layers:

1. **Identity hardening** in `CatholicConnect.Core` and `Unified`: one-way password hashing, a refresh-token store, a security stamp, sign-in throttling, a security-headers middleware, environment-gated docs, fail-closed CORS.
2. **Operability**: health checks, end-to-end correlation id, scripted log tables with retention, and later OpenTelemetry.
3. **Delivery**: DbUp-journalled scripts, a CI pipeline that runs exactly the commands already in CLAUDE.md, a staged promotion (Pilot → Staging → Live) with a JMeter and ZAP gate.
4. **Knowledge**: a lean router CLAUDE.md, path-scoped rules, skills with progressive disclosure, generated reference catalogues, and ADRs.

### H.2 First five things to do

1. **Decide C1 (passwords) with the owner.** This is the only item that needs a business decision. The rest are technical.
2. **Security quick wins (about 1–2 days):** gate Swagger, fail-closed CORS, add the rate-limit policy on sign-in, add security headers, add DOMPurify, move dev secrets to user-secrets.
3. **Fix the script numbering and add DbUp** before the next environment deployment.
4. **Fix the 10 documentation conflicts** (E.3), then restructure `backend-api-standards` and `Parish/backend` first. These two give about 80% of the token savings.
5. **Add the PR pipeline** (build, test, `npm run check` × 6, vulnerability scan) so the standards are enforced by machines, not memory.

Then add refresh tokens and revocation (C3), observability (C11) and the JMeter suite (D.1) before go-live.

### H.3 Keeping standards across the lifecycle with Claude

| Phase | How Claude is used | Guard-rail |
|---|---|---|
| Plan | Claude drafts PHASE.md / ADR from MAPPING and inventory **sections** (not whole files) | Owner approves the ADR; the P-number goes into an ADR |
| Build | `/new-endpoint` command → Claude loads the one skill plus the one service note, writes code, tests and script | Path rules auto-load; PostToolUse hook formats; zero-warning build |
| Review | `standards-reviewer` and `security-reviewer` subagents check the diff in their own context | PR pipeline must be green; a human approves |
| Test | Claude extends the xUnit, DB-test and E2E scripts in `Source/Tests`; generates JMeter scenarios from OpenAPI | CI runs them; Taurus thresholds gate the release |
| Deploy | `/pre-release-check` runs the checklist (secrets, migrations, health, SLO report) | Manual approval to Live |
| Maintain | `doc-sync` agent updates the **one** affected note; catalogues regenerate automatically | Monthly review: delete stale open items, keep each note under its size budget |

**Size budgets to keep tokens low:** CLAUDE.md ≤ 120 lines · each rule file ≤ 60 lines · each SKILL.md ≤ 400 lines · each architecture note ≤ 3k tokens. When a file exceeds its budget, split it into `references/`; do not trim the rules.

---

*Next step: once you approve (fully or by item numbers from section G), I will implement in that order. Nothing has been modified.*
