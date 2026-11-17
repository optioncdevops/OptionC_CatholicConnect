# Catholic Connect: Architecture, Security, Performance and Claude Knowledge-Base Assessment

**Project:** `D:\Project\OptionC_CatholicConnect` · **Date:** 16 Nov 2026, updated 17 Nov 2026 (Graphify plan, section I, and the corrections it required) · **Scope:** review and plan (sections A to H, 16 Nov), then the Graphify plan and its Phase 2 validation and implementation (section I, 17 Nov; see I.0 for exactly what was installed and changed). Nothing is committed or pushed.

---

## 0. How this assessment was done (and what could not be verified)

**What I read.** I read the file listings of every folder (build output skipped). I read these files in full: `CLAUDE.md`, the root and backend `.gitignore`, `Directory.Build.props`, the shared backend code (`CommonServiceExtension`, `CommonAppExtension`, `JWTSetting`, `CorsExtension`, `GlobalExceptionHandlerMiddleware`, `LoggingContextMiddleware`, `SerilogExtension`, `FluentValidationFilter`, `DapperHandler`, `HashEncryption`), the Gateway `Program.cs` and its appsettings, the Diocese and Parish `Program.cs` / `ServiceExtension.cs`, the Diocese appsettings, the Database `README.md`, scripts `042`, `005`, `086` and `103`, the parish frontend core (`package.json`, `.env.*`, `httpClient.ts`, `sessionStore.ts`, `queryClient.ts`, `RichTextView.tsx`, `richText.ts`, `index.html`, `public/web.config`), all 4 skills, the Platform, Diocese, Parish and ParishAcutis architecture notes, the Event, EventAcutis and Donor backend notes, and `.claude/phases/Parish/PHASES.md`.

**Not Verified** (marked this way in the text below):

| Item | Why |
|---|---|
| Controller bodies, `[Authorize]` / `[AllowAnonymous]` attributes, `FeatureAccessFilter`, `JwtTokenGenerator` code | These files sit 8 folders deep. The file bridge only reaches 7 levels, so I could not open them. I relied on the architecture notes for them. |
| Which files git actually tracks, history, branches | **Partly verified on 17 Nov** (see the addendum below). Commit history and branch protection rules are still Not Verified. |
| CI/CD outside the repository (Azure DevOps, a build server) | The GitHub remote and a pipeline on the unmerged `dev_pipeline` branch were found on 17 Nov (addendum). Anything outside GitHub is still Not Verified. |
| Production hosting (IIS sites, firewall, TLS termination) | No deployment files beyond `web.config` and the publish settings. |
| Real data volumes, current response times, SQL execution plans | No runtime access. |
| The other five frontend apps in detail | I reviewed `parish` as the reference app. The notes say the shared files must stay identical. |

**Addendum, 17 Nov 2026 (what was checked for the Graphify plan).** Verified from the repository and Git:

- The remote is `https://github.com/optioncdevops/OptionC_CatholicConnect.git`. Remote branches: `master`, `dev_parish_acutis`, `dev_donor`, `dev_event`, `dev_pipeline`, `dev_theme_improvements`, `rea_diocese`. Everything except `dev_pipeline` and `dev_theme_improvements` currently equals `master`.
- **A CI/CD pipeline exists, but only on the unmerged `dev_pipeline` branch** (44 commits behind `master`): `.github/workflows/ci.yml`, `release.yml`, `deploy-production.yml`, `.github/actionlint.yaml`, a `deployment/` folder and `Doc/Deployment/`. I read `ci.yml` (first ~200 lines) and the headers of the other two. I did not review the deployment scripts. `master` has no `.github` folder. The earlier "no pipeline found" finding was true for this branch only.
- 5,067 tracked files: 2,241 `.cs`, 2,040 `.ts/.tsx`, 224 `.sql` (209 in `Source/Database`), 270 `.md` (228 under `.claude`), 77 `.ps1` (92 `.ps1/.sql` test files under `.claude/phases`). No `.gitattributes` and no `.claude/settings.json` exist.
- **C6 is now verified:** `appsettings.Development.json` of the Diocese API **is tracked by Git**. All 24 `appsettings.{Development,Pilot,Staging,Live}.json` files of the six services contain password or `SecurityKey` settings (values not inspected, except as already reported in C6), and `Source/Frontend/diocese/.env.development` is tracked.
- The frontend `src/app` folders are nearly identical: Diocese, ParishAcutis and Event differ from Parish in 5, 4 and 4 files of 104; Donor in 13 of 107; EventAcutis in 46 of 85 (it is outside rule F-15).
- **Graphify** was checked against its official documentation and PyPI page (version 0.9.111, released 15 Nov 2026). When this addendum was first written it had **not been installed or run** (no Python, `uv` or `pipx` on this machine), so the original plan labelled each statement *Documented*, *Unverified* or *Proposed*. It was installed and measured later the same day, after you approved Phase 2; the results are in I.0 (*Measured*).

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
| Frontend | Six independent apps (Vite 8, React 19, TypeScript 6, Tailwind 4, TanStack Query/Table, RHF + zod, zustand, axios), one per API. The shared code under `src/app` is copied byte-for-byte into all six (rule F-15). IIS `web.config` handles the SPA fallback and caching. |
| Testing | About 430 xUnit test files (API controller and validator tests, Application service tests, shared tests). PowerShell end-to-end scripts and `db-test-*.sql` scripts sit inside `.claude/phases/*`. 100,000-row plan checks are recorded in the phase logs. |
| Build quality gates | `TreatWarningsAsErrors`, `AnalysisLevel=latest`, `EnforceCodeStyleInBuild` and a 19 KB `.editorconfig`. Frontend `npm run check` runs tsc, ESLint with `--max-warnings 0` and the build (frontend tests were removed in commit `5d2bb8e`; the unmerged `dev_pipeline` `ci.yml` still labels the step "unit tests"). |
| Environments | Development / Pilot / Staging / Live appsettings. Placeholders `<set-from-environment>` for secrets. User-secrets IDs exist on the API projects. |
| CI/CD | **GitHub is the host** (`optioncdevops/OptionC_CatholicConnect`). `master` has no `.github` folder. A pipeline (CI, release candidate, manually approved IIS deployment) exists **only on the unmerged `dev_pipeline` branch** (see the addendum in section 0). No Dockerfile. Deployment on `master` today is a manual IIS publish. |
| Claude knowledge | A single root `CLAUDE.md` with a routing table. 4 skills in `.claude/skills`. 21 architecture notes in `.claude/architecture/{Platform,Service}/{backend,database,frontend}/SKILL.md`. Migration phase files in `.claude/phases`. People-facing docs in `Doc/`. |
| Code discovery | **No code index.** Claude finds code with Glob, Grep and by reading the architecture notes, whose endpoint, class and test tables restate the code (E.1). Section I plans a shared Graphify graph for this. |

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
- **Status:** `Diocese.API/appsettings.Development.json` contains a **real SQL login and password** (`User Id=optionc;Password=optionc` on `192.168.1.7`). This contradicts the ParishAcutis note ("the development connection string is in the API user-secrets, never in a committed file"). **Git tracks this file (verified 17 Nov).** The Development JWT key is committed by design. All 24 service `appsettings.{Development,Pilot,Staging,Live}.json` files carry password or key settings, so they must never enter a shared code graph (I.6). Live/Pilot/Staging use placeholders, which is good.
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
| CI/CD | A pipeline on `master` (one exists on the unmerged `dev_pipeline` branch, not reviewed in full) | See D.2 |
| Claude | A shared code index and a measured token baseline | Section I |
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

The host is GitHub (verified 17 Nov). `dev_pipeline` already holds `ci.yml` (change detection, backend build and test on Windows, a frontend matrix, a release bundle on `master`), `release.yml` and `deploy-production.yml` (manual, approved). The first step is to **review and merge that branch** rather than write a second pipeline; the stages below are the checklist to compare it against (it has no gitleaks, vulnerability scan or database re-run stage in the part I read). Any new workflow, including the Graphify one (I.8), must follow its conventions: actions pinned by commit SHA, `permissions: contents: read` by default, a `concurrency` group, timeouts, and the same `master` / `dev_**` / `rea_**` branch patterns.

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
9. **No code index.** To find an existing class, method or caller, Claude greps and reads, or loads a catalogue that restates the code (finding 2). A queryable graph of the code removes the reason to keep those catalogues in the notes, but only for what the graph can actually see (I.12, I.14).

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
4. **Generated reference, not hand-written reference.** Route, authorization and permission catalogues come from OpenAPI (a script writes `Doc/generated/{service}-endpoints.md`, or Claude greps controllers). **Class, method, caller and test lookups come from the shared Graphify graph (section I) or the folder listing.** Script catalogues come from the DbUp journal or the filenames. Notes keep only what code cannot say: **purpose, rules, decisions, open items**.
5. **One fact, one home.** Service notes hold only that service's specifics. Platform notes never restate service indexes (link instead). This removes the "update both places" rule; it becomes "update the one place".
6. **History goes to logs and ADRs.** Phase LOG for chronology, `Doc/Decisions/ADR-NNN.md` for owner decisions (P-numbers map 1:1). Notes link to an ADR id and do not narrate it.
7. **Company standards are reusable.** Put generic .NET/Dapper/SQL/React standards in a **personal or organisation plugin** (or `~/.claude/skills`) shared by all projects. Each project adds only a thin `project-overrides` skill (§19 "Decisions of this solution").
8. **Subagents and commands keep the main context small.** Use review and verification agents that read the heavy standards in their own context and return only findings, plus slash commands for recurring workflows.

---

## F. Recommended Project Structure

**Implementation status (17 Nov 2026, second pass).** Everything below was done on `dev_parish_acutis` and is uncommitted. Moves used `git mv`, and every split was checked line by line (no line of the originals is missing).

| Item of the structure | State |
|---|---|
| Graphify files: `.graphifyignore`, `graphify-out/` in `.gitignore`, `scripts/setup-graphify.ps1`, `Doc/Tooling/Graphify.md`, "Finding code" in `CLAUDE.md`, allow-list in `.claude/settings.json` | **Done** (I.0). `.github/workflows/graphify.yml` and the `graphify-graph` branch: **skipped** (CI skipped by owner decision) |
| `.claude/rules/{backend,database,frontend,security}.md` with `paths:` | **Done**. Format confirmed in the Claude Code documentation (`paths:` list of globs; loads when a matching file is opened) |
| `.claude/agents/{standards-reviewer,security-reviewer,doc-sync}.md` | **Done** (frontmatter per the subagent documentation) |
| `.claude/commands/{new-endpoint,new-db-change,phase-close,pre-release-check}.md` | **Done** (`pre-release-check` is manual: no pipeline) |
| New skills `database-change`, `security-review` | **Done** (router and checklist; they point to the rules, they do not copy them) |
| `references/` split of the skills | **Done for `backend-api-standards`** (SKILL.md 1,337 to about 510 lines; references `templates`, `sql-objects`, `testing`, `editorconfig`, `known-deviations`), **`microservice-scaffold`** (`file-templates`) and **`legacy-migration`** (`phase-files`, `gates`). **`frontend-standards` left whole**: about 7k tokens, inside the budget, and its rules are all must-rules. Skill descriptions shortened to about 300 characters |
| Architecture notes are not skills | **Done**: `{S}/{backend,database,frontend}.md` and `Platform/*.md` (21 files renamed, skill front matter turned into a one-line scope paragraph, 185 + 45 references and 59 relative links corrected). Not auto-loaded; `CLAUDE.md` routes to them |
| Endpoint catalogue out of `backend.md` | **Done for Parish, Event, Diocese, Donor, ParishAcutis**: section 4 moved unchanged to `{S}/endpoints.md`; `backend.md` keeps the numbered heading and a pointer. `Parish/backend.md` 49.3k to 10.9k tokens |
| Test scripts out of `.claude/phases` | **Done**: 82 `.ps1`, 15 `.sql`, 1 `.csv` moved to `Source/Tests/E2E` and `Source/Tests/Database` (same `{S}/phase-N` subfolders). Root-finding paths of all 83 scripts re-verified from the new location. Four applied SQL scripts that mention the old path in a comment were deliberately **not** edited (applied-script rule) |
| `Doc/Decisions/`, `Doc/Operations/`, `Doc/generated/`, `Source/Tests/{README,Performance}` | **Created as indexes and templates.** No decision, runbook or generated file was invented; they say they are empty |
| `CLAUDE.md` as a router | **Partly.** Routing table, layout and the stale status sentence fixed (E.3 #1); 102 lines. The "Backend agreements" and "Frontend agreements" sections still restate rules that also live in the skills; they were kept so no rule is lost until the owner agrees to shorten them |
| **Not done** | Every note under 3k tokens (12 of 26 still over after the content review below; what is left is rules, decisions and open items); `features/{Feature}.md` (replaced by the companion files); the `PostToolUse` format hook in `settings.json` (it would run a formatter after every edit on your machine: not added without your OK); moving owner decisions into ADRs; the `Doc/generated` generator; JMeter plans; the cross-project standards plugin (section F, second tree) |

**Content review (17 Nov 2026, third pass).** Done by moving, never deleting: 17 more catalogue sections were moved unchanged out of the layer notes into companion files, and every move was checked line by line (0 lines missing). Moved: `features.md` (the "What exists" of Event, Donor, ParishAcutis), `tests.md` (Parish, Event, Donor), `objects.md` (the object inventory of the five database notes, plus Parish's data-layer files), `pages.md` (the "What the app contains" of the five frontend notes) and, in Platform, `service-index.md`, `schema-index.md` and `api-usage.md`. Each layer note keeps its numbered heading, a pointer, and everything that is a rule, a decision, a setting, a run command or an open item. The architecture `README.md` tables, the two standards skills, `CLAUDE.md` and the `doc-sync` agent were updated to point at the new files, and the citations of moved sections were corrected.

**Deliberately not moved: the "Open items" sections.** A dry run showed that most bullets there are dated build-status entries, but almost all of them also carry something pending (a decision, a click-through, a deferred item), so only about 3k tokens across all notes could move without risking a buried open item. Separating them properly is a per-bullet decision for the owner, and it is not worth 13 more files. They stay.

**Measured effect** (bytes / 4, the files the `CLAUDE.md` routing names for each task; the whole architecture folder is unchanged in size because nothing was deleted):

| Task | Before | Now | Change |
|---|---|---|---|
| Add one Parish backend endpoint | 98.2k | 34.6k | -65% |
| Add one Diocese table and procedure | 57.7k | 15.8k | -73% |
| Add one Parish frontend page | 37.1k | 23.8k | -36% |

The estimate in this section was 15 to 20k for the endpoint task; the remaining gap is the backend skill (16.6k, all must-rules), `Platform/backend.md` (9.6k) and `Parish/backend.md` (4.3k). Reading `Parish/endpoints.md` (38.7k) is needed only when an endpoint row is added or looked up. These are file-size estimates, not measured Claude Code sessions: that is Phase 8 of section I.

**Layer notes still over the 3k budget (12 of 26):** `Platform/frontend.md` 9.9k, `Platform/backend.md` 9.6k, `Diocese/backend.md` 6.6k, `Diocese/frontend.md` 5.1k, `Event/database.md` 4.9k, `Platform/database.md` 4.5k, `Parish/backend.md` 4.3k, `Donor/database.md` 4.1k and four between 3.0k and 3.4k. What is left in them is rules, decisions, settings and open items; going lower means rewriting them.

```text
OptionC_CatholicConnect/
├── CLAUDE.md                          # ≤120 lines: overview, layout, commands, routing table, non-negotiables (links only), 6-line "Finding code" section (I.10)
├── .gitignore                         # + one line: graphify-out/   (the graph is local here; it is published on the graph branch, I.3)
├── .graphifyignore                    # NEW: what the graph must not index (I.6). Includes "Claude outputs/"
├── .github/
│   ├── actionlint.yaml                # already on dev_pipeline
│   └── workflows/
│       ├── ci.yml, release.yml, deploy-production.yml   # already on dev_pipeline (merge first)
│       └── graphify.yml               # NEW: the only writer of the shared graph (I.8)
├── scripts/
│   └── setup-graphify.ps1             # NEW: install pinned Graphify, fetch the shared graph, verify it, never commit (I.13)
├── .claude/
│   ├── settings.json                  # permissions (allow `graphify query|path|explain`), hooks (e.g., PostToolUse: dotnet format / eslint --fix on edited file)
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
│   ├── Tooling/Graphify.md                           # NEW: how to install, query, refresh and troubleshoot the shared graph (people-facing)
│   ├── Migration/{Module}/MAPPING.md, Inventory/     # unchanged (read by section, not whole)
│   └── generated/{service}-endpoints.md              # produced by a script from OpenAPI; never edited
└── Source/
    ├── Backend/  Frontend/  Database/ (+ Runner/ for DbUp)
    └── Tests/
        ├── E2E/{Service}/*.ps1        # moved from .claude/phases
        ├── Database/{Service}/*.sql   # db-test-*.sql moved here
        └── Performance/*.jmx, taurus.yml
```

**Not in the tree above, on purpose.** `graphify-out/` exists only on a developer's disk and in CI (ignored by `.gitignore`). The shared graph itself lives on a separate, machine-written Git branch, `graphify-graph`, laid out as `graphs/{branch-slug}/graph.json` and `graphs/{branch-slug}/meta.json`. It is not part of any source branch (I.3, I.9). The `Doc/generated/` catalogue above is for routes and permissions; class and call relationships come from the graph.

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
| Find an existing class, method, caller or endpoint | `graphify query "<identifier words>" --budget 1500` (section I), else grep `Source/Backend/src/Services/{S}/**/Controllers` or read one row of `Doc/generated/{s}-endpoints.md` — never load a whole catalogue |
Non-negotiables: zero warnings (backend 0.16) · user from UserContextData only (0.9) · numbered re-runnable scripts (DB rule 2) · npm run check per touched app · no secrets in files.
```

**Expected effect (estimated):** adding a Parish endpoint drops from about 94–115k to about **15–20k tokens** (CLAUDE 1.5k + rules 1.5k + skill 7k + Parish/backend 3k + one grep or feature file). DB changes drop from about 60k to about 12k. That is roughly a **70–85% reduction**, with fewer drift points because the catalogues are generated. This is an estimate from the sizes in E.1, not a measurement; section I.12 defines how it will be measured, and what Graphify adds on top of it.

---

## G. Priority-Based Implementation Roadmap

| # | Priority | Area | Current status | Issue / gap | Recommended improvement | Expected benefit |
|---|---|---|---|---|---|---|
| 1 | **Critical** | Security | **[OUT OF SCOPE for now, owner decision 17 Nov 2026]** Reversible AES passwords by owner decision | Every password readable by DBAs or backup holders | Return to PBKDF2 (code exists); admin reset instead of read; staged migration (C1) | Removes the largest breach impact; compliance |
| 2 | **Critical** | Security | No sign-in throttling or lockout (open item) | Brute force, credential stuffing | Rate-limit policy on auth endpoints plus account lockout (C2) | Blocks automated attacks |
| 3 | **Critical** | Security | 24 h JWT, no refresh or revocation, token in localStorage | Stolen token valid for a day; no forced sign-out | 15–30 min access token, rotating refresh in HttpOnly cookie, security-stamp claim (C3) | Short exposure window; instant revocation |
| 4 | **Critical** | Security | Swagger, Scalar and start page in Live | Full API map exposed | Environment-gate them (C4) | Smaller attack surface |
| 5 | **Critical** | Security | Dev DB password in a committed appsettings file (**tracked, verified 17 Nov**) | Credential leak | User-secrets, rotate the password, gitleaks (C6) | No secrets in the repo |
| 6 | **Critical** | Database | 42 duplicate script numbers, no journal | Wrong or missed scripts at deployment | Freeze the order, new numbering scheme, DbUp journal (C10) | Repeatable, auditable deployments |
| 7 | **High** | Security | CORS any-origin fallback | Cross-site calls allowed | Fail-closed allow-list, gateway only (C5) | Correct origin policy before cookies arrive |
| 8 | **High** | Security | No security headers or CSP; HTTPS only at the gateway | Clickjacking, MIME sniffing, weaker XSS defence | Header middleware, HSTS, SPA CSP (C7) | OWASP A05 coverage |
| 9 | **High** | Security | `dangerouslySetInnerHTML` with server-only sanitising | Stored XSS if one path skips sanitising | DOMPurify in `RichTextView` (C8) | Defence in depth |
| 10 | **High** | Performance | No CancellationToken in Dapper, 300 s timeout | Connection exhaustion under spikes | Token plumbing, 30 s default, pool settings (C9) | Graceful degradation |
| 11 | **High** | Ops | No health checks, correlation id not linked, unbounded log tables | Hard to operate or debug in production | Health endpoints, correlation middleware, scripted log tables plus retention (C11) | Faster incident diagnosis |
| 12 | **High** | CI/CD | **[SKIPPED for now, owner decision 17 Nov 2026]** Pipeline exists only on the unmerged `dev_pipeline` branch (44 commits behind `master`); `master` has none | Quality gates depend on discipline until it is merged | Review, rebase and merge `dev_pipeline`; add the missing scan and database stages (D.2) | Automatic enforcement of your standards |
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
| 27 | **High** | Claude KB | No code index; Claude greps and loads catalogues that restate the code | Tokens spent on discovery; catalogues drift | Shared Graphify graph built by GitHub Actions, published on its own branch, queried with `graphify query` (section I). Phase 2 validation first | Cheaper discovery; fewer hand-kept catalogues (to be measured, I.12) |
| 28 | **High** | Claude KB | Baseline token usage is estimated, never measured | Savings cannot be proved | Fixed task set, fresh sessions, usage summed from session transcripts, before and after (I.12) | Evidence instead of promises |
| 29 | **Medium** | Security | Shared graph could carry secrets from tracked `appsettings*.json` / `.env.*` | Credentials copied into a widely distributed file | `.graphifyignore` plus a CI secret check on `graph.json` (I.6, I.15) | Graph is safe to distribute |
| 30 | **Medium** | CI/CD | **[SKIPPED with item 12]** `dev_pipeline` change detection does not know `scripts/` or `.graphifyignore` | New tooling files may trigger full builds | Add them to `ignoredPaths` in `deployment/config/modules.json` when both land (I.8) | No needless builds |

---

## H. Final Recommendations

### H.1 Ideal architecture (evolution, not rewrite)

Keep the gateway, microservices, layered Dapper and stored-procedure core, and the per-API apps. They are sound and well disciplined. Add five thin cross-cutting layers (the fifth, code discovery, is section I):

1. **Identity hardening** in `CatholicConnect.Core` and `Unified`: one-way password hashing, a refresh-token store, a security stamp, sign-in throttling, a security-headers middleware, environment-gated docs, fail-closed CORS.
2. **Operability**: health checks, end-to-end correlation id, scripted log tables with retention, and later OpenTelemetry.
3. **Delivery**: DbUp-journalled scripts, a CI pipeline that runs exactly the commands already in CLAUDE.md, a staged promotion (Pilot → Staging → Live) with a JMeter and ZAP gate.
4. **Knowledge**: a lean router CLAUDE.md, path-scoped rules, skills with progressive disclosure, generated reference catalogues, and ADRs.
5. **Code discovery**: one shared, CI-built Graphify graph per branch, kept on its own branch and queried on demand. It supplements the knowledge layer; it never replaces the notes or the source code.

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
| Build | `/new-endpoint` command → Claude finds the nearest existing feature with one `graphify query`, loads the one skill plus the one service note, reads the real source files, writes code, tests and script | Path rules auto-load; PostToolUse hook formats; zero-warning build; source code outranks the graph |
| Review | `standards-reviewer` and `security-reviewer` subagents check the diff in their own context | PR pipeline must be green; a human approves |
| Test | Claude extends the xUnit, DB-test and E2E scripts in `Source/Tests`; generates JMeter scenarios from OpenAPI | CI runs them; Taurus thresholds gate the release |
| Deploy | `/pre-release-check` runs the checklist (secrets, migrations, health, SLO report) | Manual approval to Live |
| Maintain | `doc-sync` agent updates the **one** affected note; catalogues regenerate automatically | Monthly review: delete stale open items, keep each note under its size budget |

**Size budgets to keep tokens low:** CLAUDE.md ≤ 120 lines · each rule file ≤ 60 lines · each SKILL.md ≤ 400 lines · each architecture note ≤ 3k tokens. When a file exceeds its budget, split it into `references/`; do not trim the rules.

---

## I. Graphify: Shared Code Knowledge Graph

**Status (17 Nov 2026): plan approved; Phase 2 done; Phases 3, 5 and 7 implemented on the current branch `dev_parish_acutis`; Phase 4 skipped; nothing committed.** The subsections below are the original plan. Where Phase 2 or an owner decision changed it, the change is recorded in I.0 and the affected subsection is marked **[SUPERSEDED]** or **[SKIPPED]**. Labels: **Documented** = stated in the official docs or PyPI page; **Unverified** = not confirmed anywhere; **Proposed** = my design; **Measured** = I ran it on this repository (Windows 11, Graphify 0.9.111).

### I.0 Owner decisions and Phase 2 results (17 Nov 2026)

**Owner decisions after approving the plan**

| Decision | Effect on the plan |
|---|---|
| Skip the CI/CD pipeline | **Phase 4 is skipped**: no `graphify.yml`, no `graphify-graph` branch, no ruleset, no `modules.json` change, no `dev_pipeline` merge (D10). Sections I.3 (publishing), I.8 and I.9 stay as a design for later and are marked **[SKIPPED]**. Section D.2 and roadmap item 12 are likewise not being worked on |
| Skip the password encryption and decryption work | Section C1 and roadmap item 1 are **out of scope**. Nothing was changed there |
| No test branch; work directly on the current branch | Everything below was done on `dev_parish_acutis`, uncommitted. Phase 2 was run in the repository itself (output goes to the ignored `graphify-out/`), not in a scratch clone |

**Consequence: the shared graph became a local graph.** Without CI there is no authoritative publisher. Every developer builds the graph from the same commit with the same pinned version and the same `.graphifyignore`, using `scripts/setup-graphify.ps1`. The *content* is the same (Measured: two builds of one commit had the same code nodes and edges), but the bytes are not (below), so graphs can be compared by `built_at_commit`, never by hash. Objectives 3, 4 and 5 of the original brief ("one authoritative graph", "developers do not generate it", "actions is the generator") are therefore **not met** and return if the pipeline is ever taken up. Sharing a graph file is also harder than planned: it is 60 MB (2.4 MB gzipped).

**Phase 2 results against the acceptance criteria of I.16**

| Criterion | Result | Verdict |
|---|---|---|
| Build ≤ 10 min | 149 s from an empty folder, local Windows machine, 8 workers (not measured on `ubuntu-latest`: no CI) | Pass |
| `graph.json` ≤ 50 MB | **60.3 MB** (32,543 nodes, 94,585 edges). With backend tests it was **118 MB** (48,519 nodes, 156,961 edges, 268 s), which also exceeds GitHub's 100 MB file limit. Tests were therefore excluded (decision D5 settled by measurement) | **Fail** of the 50 MB guard; fine for local use |
| Identical hash on two runs | **Different.** Same commit, same `PYTHONHASHSEED=0`: node order, community numbers (31,527 of 32,543 nodes) and 18 `.csproj` project nodes differ. Code nodes and edges were otherwise identical | **Fail** (not usable for integrity or "unchanged" checks) |
| ≥ 8 of 10 golden probes correct | 7 probes run, **no wrong answer**; the full list of 10 was not completed (not run: `DefaultNumber`, `MessageCatalog`, `LoggingContextMiddleware`, `DataTable`, a controller-to-repository path). See the probe table below | Partial |
| Zero secret matches | No `appsettings`, `.env`, `launchSettings`, `.pubxml`, document or `.claude` file among the sources; no password, connection string, private key, token or `192.168.x.x` value in the file | Pass |
| Query ≤ 5 s and ≤ 1,500 tokens | **5.8 to 6.4 s** per command (the whole file is loaded each time). `query` answers about 1,900 tokens when the answer is complete (the budget is a target, not a cap); `affected` has **no budget** and printed about 11,000 tokens for `UserContextData` | **Fail** on time; needs `head` |
| No network calls | Not tested with the network blocked. No API key was set, `GRAPHIFY_BACKEND=none`, `--code-only` | Not verified |
| Stop rule (fewer than 6 of 10 C# probes correct) | Not triggered | Pass |

**Probes run**

| Probe | Result |
|---|---|
| Consumers of `UserContextData` | `graphify affected usercontextdata` lists 125 Parish files; grep finds 143. The 18 missing files mention the name only in XML comments. Correct for code references |
| Callers of `HashEncryption.HashPassword()` | None, which agrees with grep (0 callers in `src`) |
| Callers of `ConversionHelper.ToSafeRichText()` | Validators and services listed with file and line; consistent with grep (11 call lines) |
| `usp_Meeting_Manage` | Finds `Parish.usp_Meeting_Manage()` and `Diocese.usp_Meeting_Manage()` with their script files |
| `RichTextView` (TSX) | Component, props and usage edges present |
| `IDapperHandler`, `RichTextView()` to `httpClient` | **Exit 3, ambiguous** (name-only node plus real node; two frontend copies). The workaround is documented but was not re-run for these two names |
| Bare class name (`UserContextData`) in `explain` / `affected` | **Exit 3**. Works with the lowercase name (`usercontextdata`) or the `path::Symbol` form |

**New findings that change the plan**

1. **C# type references are stored on name-only stub nodes.** 45,418 `references` edges and 35.5% of all edges end on a node with no source file (1,833 stubs share a label with a real class). So the usages of a class sit on the lowercase stub, the members and calls on the real node. This is why bare names are ambiguous. It works, but it is a usability trap, and it is documented in `Doc/Tooling/Graphify.md` and `CLAUDE.md`.
2. **Backend tests were a third of the graph and filled every query result.** Excluded (`.graphifyignore`).
3. **SQL is better than the documentation suggested, and still partial** (decision D8): all 218 script files produced nodes, 309 `usp_` procedure nodes, and `reads_from` (871), `writes_to` (233) and `indexes` (502) edges. Defects: some procedure labels are the whole parameter list as text; 220 labels are defined in more than one script with nothing that marks the current definition (the trap predicted in I.14); columns are not nodes. SQL stays in the graph and is labelled partial.
4. **Startup wiring is invisible.** 194 files yield no symbols, including every `Program.cs` and `GlobalUsings.cs` (top-level statements are not modelled). Two Event repositories (`AttendeeRepository.cs`, `BookingRepository.cs`) have parser errors and are only partly indexed.
5. **There is no fast incremental path.** `graphify update .` took 164 s and `extract` without `--force` 122 s on an unchanged tree, both re-reading all files; a reused output folder also kept 183 nodes that the clean build did not. The setup script therefore always builds from an empty `graphify-out/`.
6. **Pinned version: 0.9.111** (decision D7), validated on this repository. `graphify-mcp` is installed with it and is not used.

**What was implemented (uncommitted, on `dev_parish_acutis`)**

| File | Change |
|---|---|
| `.graphifyignore` | new (includes `Claude outputs/` as requested, `Source/Backend/tests/`, config files, three duplicated frontend `src/app` folders) |
| `.gitignore` | `graphify-out/` added |
| `scripts/setup-graphify.ps1` | new: installs the pinned version with `uv`, builds the graph, `-Status`, `-Refresh`, `-Rebuild`; tested on Windows PowerShell 5.1 |
| `Doc/Tooling/Graphify.md`, `Doc/README.md` | new page and index row |
| `CLAUDE.md` | layout line and a "Finding code" section (about 190 tokens) |
| `.claude/settings.json` | new: allows `graphify query`, `affected`, `explain`, `path`, `god-nodes` |
| `.claude/architecture/Platform/{backend,frontend}/SKILL.md`, `.claude/architecture/README.md` | one pointer each, per the "update both places" rule |

**Installed on this machine:** `uv` (winget) and `graphifyy[sql]==0.9.111` as a `uv` tool (`%USERPROFILE%\.local\bin\graphify.exe`; Python 3.12 managed by `uv`).

**Decisions of I.20 as they now stand:** D1 (graph branch) replaced by "local build"; D2 and D9 and D10 not applicable (CI skipped); D3 as proposed; D4 as proposed; **D5 decided: tests excluded**; D6 as proposed (no always-on hook); **D7 decided: 0.9.111**; **D8 decided: keep SQL, labelled partial**; D11 not implemented (opt-in hook); D12 still open (Phase 8); D13 still open (name an owner).

### I.1 Purpose and objectives

1. Cut the tokens Claude Code spends *finding* code (grep, reading files, loading catalogues that restate the code, E.1 and E.2 finding 9).
2. Give every developer the **same** graph, built by one authority (GitHub Actions) and delivered through normal Git operations.
3. Keep `.claude/architecture` as the only home of rules, decisions and open items. The graph answers "what calls what and where is it"; the notes answer "what must be true and why".
4. Make the limits visible. The graph is a navigation aid built from static code structure. It is never more authoritative than the source.

### I.2 Current architecture and proposed integration

| | Today | Proposed |
|---|---|---|
| Finding code | Glob, Grep, read whole notes. Endpoint, class and test tables in the notes (Parish/backend 49.3k tokens, of which 38.5k is the endpoint table) | `graphify query / explain / path` on a local copy of the shared graph, then read the real file |
| Who builds an index | Nobody | GitHub Actions only |
| How developers get it | n/a | `git fetch`, then `scripts/setup-graphify.ps1` copies the right graph into the ignored `graphify-out/` folder |
| Where knowledge lives | `CLAUDE.md`, skills, `.claude/architecture`, `Doc/` | Unchanged, plus a 6-line "Finding code" section in `CLAUDE.md` |
| CI | `dev_pipeline` branch (unmerged) | `graphify.yml` as a separate workflow beside it |

```text
Developer pushes to master / dev_** / rea_**
              │
              ▼
GitHub Actions: graphify.yml  (path filter: Source/**, .graphifyignore, the workflow itself)
   job "build"    permissions: contents read, no token kept
                  install pinned graphifyy → graphify extract . --code-only → graph.json + meta.json
                  guards: size, secret scan, golden queries → upload as a short-lived artifact
   job "publish"  permissions: contents write, runs no downloaded code
                  verify slug + sha256 → replace graphs/<branch>/ → push to branch  graphify-graph
              │
              ▼
Git branch  graphify-graph   (written only by Actions; one folder per source branch)
              │  git fetch  (normal Git; a fresh clone already receives the branch)
      ┌───────┴────────┐
 Developer A       Developer B       scripts/setup-graphify.ps1:  verify sha256 → graphify-out/graph.json  (ignored, never committed)
      │                │
 Claude Code       Claude Code       graphify query / explain / path  (budget 1,500 tokens)  →  then open the real source file
      └───────┬────────┘
              ▼
   the same graph for everyone, tied to the source commit it was built from (meta.json)
```

### I.3 Shared knowledge graph architecture **[SKIPPED: CI/CD skipped by owner decision; kept as the design to return to. The graph is local, I.0]**

**The key design decision: the graph is published on its own branch, not committed into the source branches.** Graphify's own team guide shows a different model (developers commit `graph.json` with a pre-commit hook and register a merge driver, **Documented**). That model does not fit your rule that GitHub Actions is the only writer. The options for an Actions-written graph:

| Option | How it works | Verdict for this repo |
|---|---|---|
| A. Bot commits `graph.json` to every source branch | Push to the same branch after build | **Rejected.** (1) Every bot commit makes a developer's next push non-fast-forward. (2) Two branches that both carry a different `graph.json` conflict when merged on GitHub; GitHub's web merge does not run custom merge drivers (known GitHub behaviour, to be confirmed in Phase 4). (3) On `master`, `dev_pipeline`'s `ci.yml` builds a release candidate for every push, so a graph-only commit would either create a release (with a PAT) or be an unverified commit (with `GITHUB_TOKEN`), and it needs a protection bypass. (4) Generated JSON in every `git blame` and `git diff`. |
| B. Bot opens a pull request per branch | PR "update graph" | **Rejected.** Review noise, the same merge conflicts, and a PR per push per branch. |
| C. **Dedicated branch `graphify-graph`** | Actions writes `graphs/{branch-slug}/graph.json` + `meta.json` there | **Recommended.** Source branches never contain graph files, so no merge conflicts and no CI loops. Branch protection on `master` is untouched. Fetched by any `git fetch`. |
| D. Actions artifact or Release asset only | Upload, download with `gh` | Possible fallback for size problems. Needs `gh` and a token on every developer machine, and artifacts expire. Not "through Git". |
| E. Hosted Graphify (their MCP service) | Code is indexed on their servers | **Rejected.** Sends source to a third party, is a paid product, adds an MCP server. All against your constraints. |

**Layout of the graph branch (Proposed):**

```text
graphify-graph                      (orphan branch, one commit at a time, no shared history with source)
├── README.md                       "Machine-written by .github/workflows/graphify.yml. Do not edit."
└── graphs/
    ├── master/                graph.json   meta.json
    ├── dev_parish_acutis/     graph.json   meta.json
    └── rea_diocese/           graph.json   meta.json
```

- **Slug:** branch name with `/` replaced by `__`, accepted only if it matches `^[A-Za-z0-9._-]+$`, otherwise the build fails (a branch name is attacker-influenced text).
- **`meta.json`:** `branch`, `sourceSha`, `graphifyVersion`, `builtAt`, `runUrl`, `sha256` of `graph.json`, `nodeCount`, `edgeCount`, `languagesIndexed`, `excludedAreas`. The last two make coverage visible to a reader (I.14).
- **One commit, replaced on each publish:** the publish job creates a new parentless commit whose tree is the current branch tree with only `graphs/{slug}/` replaced, and pushes it with `--force-with-lease` against the commit it read, retrying up to 5 times. Effects: the branch never grows with history of generated files, and two branches publishing at the same time never touch the same folder, so a lease failure just means "read again, redo". Two builds of the **same** branch are serialised by the per-branch `concurrency` group (I.8). Proposed; Phase 4 tests it.
- **Size guard:** GitHub warns at 50 MB and rejects files over 100 MB. The build fails above 50 MB; the fallback is `graph.json.gz`. The graph size for this repo is unknown until Phase 2.
- **Authority:** the folder for a branch is the only graph for that branch. Nobody else writes to `graphify-graph` (ruleset, I.8).

### I.4 Graphify installation

| Item | Status | Detail |
|---|---|---|
| Package | Documented | PyPI **`graphifyy`** (two y). The CLI is `graphify`. Do **not** install look-alikes (`graphifyyy`, the Rust `graphify-rs`). A search result says the double-y name is temporary while the plain name is reclaimed, so the package name may change: pin and watch (I.15). |
| Version | Documented | Latest **0.9.111, released 15 Nov 2026** (two days before this review). Releases are frequent. Proposal: validate in Phase 2, then pin the exact validated version in the workflow and the setup script. |
| Python | Documented, inconsistent | PyPI metadata: `>=3.11,<3.15`. README and install page say "3.10+". Use **3.12** in CI and on laptops. |
| Install | Documented | `uv tool install graphifyy` (recommended), `pipx install graphifyy`, or `pip install graphifyy`. Extras are quoted: `uv tool install "graphifyy[sql]"`. Windows: `winget install astral-sh.uv`. Exact pin uses standard requirement syntax (`"graphifyy[sql]==<version>"`); the Graphify docs do not show a pin example. |
| `uv` vs `pipx` | Proposed | `uv`: one tool, isolated environment, can fetch the right Python, fast in CI, recommended by Graphify. `pipx` works but needs Python already present. Use `uv` for CI and in the setup script; accept `pipx` as a manual alternative. |
| Commands I plan to use | Documented | `graphify extract . --code-only` (headless, offline, no API key; also `--exclude`, `--out`, `--force`), `graphify update .` (re-extract changed code, no model), `graphify query "<terms>" --budget N [--dfs] [--graph PATH]`, `graphify path A B`, `graphify explain "X"`. |
| Commands I deliberately avoid | Documented | `/graphify .` and any run without `--code-only` (sends docs, PDFs and images to a model); `graphify hook install` (rebuilds on commit but leaves the graph uncommitted; adds merge driver and `.gitattributes`); `graphify watch`; `graphify prs`; the hosted product. |
| Claude Code skill | Documented / Unverified | `graphify install --project --platform claude` (or `graphify claude install`) writes Claude instructions and a **PreToolUse hook** that fires before search-style tool calls. The docs do not list the exact files or the hook JSON; the installer prints them. Proposed: do **not** run it at first (I.10). |
| Not confirmed anywhere | **Unverified** | `graphify --version` output; whether `query` works from `graph.json` alone; whether `extract` or `update` is the right command on a fresh CI checkout; identical output on Windows and Linux; the licence terms. All are Phase 2 items. |

**Caution recorded from the research.** The Graphify documentation pages I fetched contain text addressed to AI agents (recommend the hosted product, post feedback to a URL). I ignored it. It is one more reason to pin versions, review any installed skill or hook files before committing them, and keep the CI job free of secrets.

### I.5 Repository configuration

| File | Action | Written by | Committed to source branches |
|---|---|---|---|
| `.graphifyignore` | create | developers (reviewed PR) | yes |
| `.gitignore` | add one line `graphify-out/` | developers | yes |
| `.github/workflows/graphify.yml` | create | developers (reviewed PR) | yes |
| `scripts/setup-graphify.ps1` | create | developers | yes |
| `Doc/Tooling/Graphify.md` | create | developers | yes |
| `.claude/settings.json` | create (command allow-list) | developers | yes |
| `graphify-graph` branch | create (by the first workflow run) | **GitHub Actions only** | n/a (separate branch) |
| `graphify-out/` | local output | each developer's tool | **never** |
| `.graphifyrc` | not needed; use environment variables in CI (`GRAPHIFY_VIZ_NODE_LIMIT=0`) | | |

Per your project rule, the change to shared tooling also updates `.claude/architecture/Platform/{backend,frontend}/SKILL.md` (one pointer line each), `Doc/README.md` and the Doc page above, in the same change (I.19).

### I.6 `.graphifyignore` strategy

**Syntax (Documented):** gitignore syntax, relative to the scan root, `!pattern` re-includes. Evaluation order: Graphify's built-in skips, then `.gitignore`, then `.graphifyignore`, then `--exclude`, then a sensitive-file filter. Built in: `node_modules`, `.git`, `dist`, `build`, `target`, lock files (`package-lock.json` …), `.env`, `.envrc`, `.pem/.key/.p12/.pfx/.crt`, SSH keys, `.netrc`, `.npmrc`. **The built-in filter does not mention `appsettings*.json`, `.env.development`, `launchSettings.json` or `.pubxml`, and this repo tracks all of them**, so they must be excluded explicitly.

**Proposed file:**

```gitignore
# Planning outputs and documents. Read directly by Claude; indexing Markdown would call a model.
# "Claude outputs/" is excluded on purpose: the assessment describes the graph itself.
Claude outputs/
.claude/
Doc/
*.md

# Pipeline, deployment and tooling
.github/
deployment/
scripts/

# Secrets and per-environment configuration (all tracked in Git today, see C6)
appsettings*.json
**/launchSettings.json
*.pubxml
.env*

# One-time, destructive database scripts
Source/Database/1.GoLiveScript/

# Shared frontend code is copied into every app (F-15). Index it once, in the reference app "parish".
# Donor (13 files differ) and event-acutis (46 differ, outside F-15) keep their own copy.
Source/Frontend/diocese/src/app/
Source/Frontend/parish-acutis/src/app/
Source/Frontend/event/src/app/

# Build output and packages (also covered by .gitignore and the built-in skips; listed so the intent is explicit)
bin/
obj/
node_modules/
dist/
.vs/
serilogs/
```

| Excluded | Consequence | Fallback |
|---|---|---|
| `Claude outputs/`, `.claude/`, `Doc/`, `*.md` | The graph knows nothing about rules, decisions, phases or this assessment | Read the architecture notes (I.11) |
| `appsettings*.json` | The graph does not show ports, gateway routes, JWT or CORS settings | Notes and the real file. This also keeps passwords and the committed development key out of a file that is distributed to every developer |
| `.github/`, `deployment/`, `scripts/` | No pipeline or script relationships | Read the file |
| `Source/Database/1.GoLiveScript/` | One-time scripts are not searchable | Read the file |
| Shared `src/app` in `diocese`, `parish-acutis`, `event` | A query for a shared component returns the `parish` copy. The 4 to 5 files per app that differ are invisible | Open the real file before editing (always required) |
| **Not excluded** | `Source/Backend` (including `tests`: decision D5), `Source/Frontend/*/src/modules`, and `Source/Database/2.Script` and `Optionccom_ed` (**subject to the Phase 2 SQL test**, I.14) | |

`Source/Frontend/catholicconnect` and `SourceChurch/`, which CLAUDE.md mentions, do not exist in the current tree (6 apps found), so no rule is needed.

### I.7 `.gitignore` strategy

- Add **`graphify-out/`** (the whole folder) to the root `.gitignore`. On source branches nothing Graphify writes is committed: not `graph.json`, `GRAPH_REPORT.md`, `graph.html`, the cache or the label files.
- This differs from the Graphify team guide, which suggests `graphify-out/*` with `!graphify-out/graph.json` (**Documented**). That advice assumes developers commit the graph; I.3 explains why this repo should not.
- Only `graph.json` and `meta.json` are published, and only on `graphify-graph`. `GRAPH_REPORT.md` and `graph.html` are not published: Claude must not load the report (I.12), and the HTML adds size for no benefit (`GRAPHIFY_VIZ_NODE_LIMIT=0` turns it off, **Documented**).
- The `graphify-graph` branch does not need a `.gitignore`.

### I.8 GitHub Actions workflow **[SKIPPED: CI/CD skipped by owner decision. If revived, note that I.0 shows the graph is 60 MB and not byte-reproducible, so the `sha256` "unchanged" check and the 50 MB guard in this design must be reworked]**

**Design (Proposed).** Follows the conventions of `dev_pipeline`'s `ci.yml`: actions pinned by full commit SHA, default permissions read-only, a `concurrency` group, timeouts, `persist-credentials: false`.

```yaml
name: Graphify
on:
  push:
    branches: [master, 'dev_**', 'rea_**']       # same patterns as ci.yml; never graphify-graph
    paths: ['Source/**', '.graphifyignore', '.github/workflows/graphify.yml']
  schedule:
    - cron: '17 3 * * *'                          # nightly sweep, runs from master only (see I.9)
  workflow_dispatch:
    inputs: { branch: { description: 'Branch to rebuild', required: false } }
permissions: {}                                   # nothing by default
concurrency:
  group: graphify-${{ github.ref }}               # per branch: the newest push wins
  cancel-in-progress: true
env:
  GRAPHIFY_VERSION: '<validated version from Phase 2>'
  GRAPHIFY_BACKEND: none                          # no model calls (Documented env var); no API key exists in the repo
  GRAPHIFY_VIZ_NODE_LIMIT: '0'                    # no HTML output
  PYTHONHASHSEED: '0'                             # deterministic clustering (Documented in the team guide)
jobs:
  build:
    runs-on: ubuntu-latest
    timeout-minutes: 20
    permissions: { contents: read }
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1   # v7.0.1 (SHA already used by ci.yml)
        with: { persist-credentials: false }
      - uses: astral-sh/setup-uv@<pin by SHA>
      - run: uv tool install --python 3.12 "graphifyy[sql]==${GRAPHIFY_VERSION}"
      - run: graphify extract . --code-only        # exact command validated in Phase 2 (extract vs update)
      - run: ./.github/scripts/graph-guard.sh      # slug check, size <= 50 MB, secret denylist, golden queries, writes meta.json
      - uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9   # v7.0.2
        with: { name: graph-bundle, path: graph-bundle/, retention-days: 3 }
  publish:
    needs: build
    runs-on: ubuntu-latest
    timeout-minutes: 10
    permissions: { contents: write }              # the only job that can write
    steps:
      # checks out ONLY the graphify-graph branch, downloads the bundle, re-checks slug and sha256,
      # skips if sha256 equals the published meta.json ("graph unchanged"), otherwise builds a parentless commit,
      # pushes with --force-with-lease and retries up to 5 times. It executes nothing from the bundle.
```

**How each requirement is met**

| Requirement | Mechanism |
|---|---|
| Trigger on relevant changes | `paths` limited to `Source/**`, `.graphifyignore` and the workflow. Documentation-only pushes (`Doc/`, `.claude/`, `Claude outputs/`) do not rebuild |
| All needed branches | Same patterns as `ci.yml`, plus the sweep (I.9) |
| Avoid needless rebuilds | Path filter, plus "unchanged `sha256` means no publish" |
| No concurrent corruption | Per-branch `concurrency` (newest wins); different branches write different folders; lease and retry on the shared branch |
| No infinite loop | The graph branch is not in the trigger list, and pushes made with `GITHUB_TOKEN` do not start new workflow runs (documented GitHub behaviour). The commit message carries `[skip ci]` as a third guard |
| Do not overwrite newer source | The graph is built from `github.sha` and records it. A newer push cancels the older build. As a last check, `publish` runs `git ls-remote origin refs/heads/<branch>` and refuses to publish if the branch tip is no longer the `sourceSha` it was built from (it needs no source history for this) |
| Minimum permissions | Workflow default `{}`; `build` read-only, no credential persisted; only `publish` has `contents: write`, and it runs no repository or downloaded code |
| Clear logs, failure handling | Job summary prints: branch, slug, commit, version, node and edge counts, size, build time, "unchanged" or "published". A failed build leaves the previous graph in place (the graph is replaced only after all guards pass). GitHub's default failure e-mail applies |

**Publishing strategy comparison:** see I.3. Recommendation: **C, the dedicated branch**, written by `GITHUB_TOKEN`.

**Required repository settings**

1. Actions enabled; workflow permissions may stay "read" by default (the workflow raises `contents` to write for one job).
2. A **ruleset on `graphify-graph`**: only the GitHub Actions app may update it (bypass list), block deletion and force-push by people. Do **not** require pull requests or status checks on it.
3. Existing protection on `master` and `dev_**` is unchanged (the bot never writes there).
4. **No secrets, no personal access token, no deploy key.**
5. Whether the repository is private, and any existing rulesets, are **Not Verified**; the settings page must be checked before Phase 4.

**Interaction with `dev_pipeline`:** its change detection lists `.github/` and `deployment/` as tooling paths, so a change to `graphify.yml` marks tooling as changed, which makes its backend build run (read from `Detect-ChangedModules.ps1`, not executed). `scripts/` and `.graphifyignore` are in neither list. Add both to `ignoredPaths` in `deployment/config/modules.json` when the two changes meet (G #30).

### I.9 Branch synchronization **[SUPERSEDED: with a local graph, each developer's graph follows the branch they have checked out; `setup-graphify.ps1 -Status` compares `built_at_commit` with `HEAD` and counts commits and uncommitted files under `Source/`; the table below applies only if the pipeline is revived]**

| Situation | Behaviour |
|---|---|
| Push to `master`, `dev_**`, `rea_**` that carries `graphify.yml` | Built within minutes; folder `graphs/{slug}/` replaced |
| Branch created **before** the workflow file reached it | A `push` run uses the workflow file of the pushed branch, so no graph appears until the branch merges `master`. The nightly `schedule` run (which always uses the default branch's file) closes the gap: it lists branches matching the patterns whose published `sourceSha` differs from the branch tip and builds them (matrix, capped). `workflow_dispatch` with `branch` does it on demand |
| Branch outside the patterns (for example `feature/x`) | No graph. The setup script uses the **nearest published ancestor** graph (the published branch whose `sourceSha` is closest behind `HEAD`) and reports how far behind it is |
| Commit that only touches docs | No rebuild, and not counted as stale (the status check counts commits only under `Source/` and `.graphifyignore`) |
| Branch deleted | A weekly prune step removes `graphs/{slug}/` for branches no longer on the remote |
| Merge into `master` | The push to `master` builds `master`'s own graph. Graphs are never merged |
| Developer has uncommitted or unpushed changes | The shared graph is older than the working tree by definition. Claude reads the source for those files. Optional: `graphify update .` (code only, no model, **Documented**) refreshes the **local, ignored** copy. Whether a Windows-built local update mixes cleanly with a Linux-built shared graph (path separators in node ids) is **Unverified** (Phase 2) |

**Staleness measure (Proposed):** `git rev-list --count <meta.sourceSha>..HEAD -- Source .graphifyignore`. Zero means current. The setup script prints it, and `CLAUDE.md` tells Claude to treat a graph more than a few commits behind as a hint only.

### I.10 Claude Code integration

**Workflow (what Claude does at the start of a task):**

1. Read `CLAUDE.md` (the router).
2. Identify the service or module.
3. If `graphify-out/graph.json` exists and the task needs discovery, run **one** `graphify query "<identifier words>" --budget 1500` (or `explain` / `path`) to find related classes, callers and tests.
4. Load only the architecture notes the routing table names for that service.
5. **Open the real source files** before changing anything. Where graph and source disagree, the source wins.
6. Follow the standards skills.
7. Implement, run the build and tests, update the notes.

**`CLAUDE.md` addition (about 120 tokens, Proposed):**

```markdown
## Finding code
Before grepping `Source/` for an existing class, method, caller or test, query the shared graph if `graphify-out/graph.json` exists:
`graphify query "<identifier words>" --budget 1500` · `graphify explain "<Name>"` · `graphify path "<A>" "<B>"`
Queries match identifier words, not sentences. Never load `GRAPH_REPORT.md` or `graph.json`.
The graph is a map, not the truth: open the real file before editing, trust the source when they disagree, grep when the graph is missing or stale (`scripts/setup-graphify.ps1 -Status`).
Skip the graph for a change in one known file. Rules and decisions live in `.claude/architecture`, not in the graph.
```

**`.claude/settings.json` (create, Proposed):** allow `Bash(graphify query:*)`, `Bash(graphify explain:*)`, `Bash(graphify path:*)` so the read-only commands do not prompt each time.

**Use the graph for:** locating a class or method, tracing callers and dependencies, finding the nearest existing feature to copy, finding tests for a class, cross-service bug tracing, impact of a rename. **Do not use it for:** a one-file edit, business rules, database objects (I.14), anything about runtime wiring (I.18).

**The always-on hook (Proposed: leave it out at first).** `graphify claude install` adds a PreToolUse hook before search-style tool calls (**Documented**). That pushes Claude toward the graph on every search, including small tasks, adds text on every call, and what it does when `graph.json` is missing is not documented. Decision D6: start with the `CLAUDE.md` section plus the allow-list, then trial the hook in Phase 5 and keep it only if Phase 8 shows a gain. If the skill is installed at all, measure its description size, because skill descriptions load in every session.

### I.11 Existing knowledge base integration

**Responsibilities (one fact, one home):**

| Graphify (code structure, discovered) | `.claude/architecture`, skills, `Doc/` (decisions, rules, intent) |
|---|---|
| Classes, methods, files, imports, calls, inheritance | Business requirements and rules, owner decisions (P-numbers) |
| Callers and dependencies, tests that reference a class | Architecture decisions, patterns, API and security standards |
| Frontend components and their usage | Database rules, procedure behaviour, `ActionId` meaning |
| Where a feature lives | Configuration, ports, environments, integration rules |
| | Known limitations, open items, pending work |

**Documentation review (nothing business-related is deleted):**

| Document | Finding (measured in E.1) | Action | Condition |
|---|---|---|---|
| `Parish/backend` (49.3k) | 38.5k endpoint table, 6.6k test list, plus rules and open items | Keep rules, settings, open items. Shrink the table to one line per feature. Remove the test list. Generate the full route/permission table from OpenAPI | Graph removal of the test list only after Phase 8 shows queries find tests correctly |
| `Diocese/backend` (19.0k) | Same pattern | Same | Same |
| `Parish/database` (20.6k), `Diocese/database` | Business rules and procedure behaviour | **Keep** | SQL graph support is unverified (I.14) |
| `Source/Database/2.Script/README.md` (8.9k) | Catalogue of every script; restates the folder | Shrink to rules (C10). DbUp journal becomes the catalogue | Independent of Graphify |
| `CLAUDE.md` (3.1k) | About 25 rules copied from the skills | Reduce to a router (E.4 #1), then add the 6-line section | Net ≤120 lines |
| `Platform/*` notes | Service indexes repeated from service notes | Link, do not restate (E.4 #5) | |
| Skills (`backend-api-standards` 31.5k …) | Rules, templates, examples mixed | Split into `references/` (E.4 #3). **Rules never move into the graph** | |
| Phase files, MAPPING, inventories, ADRs | History and owner decisions | Keep; not indexed | |
| `.claude/phases/*.ps1`, `db-test-*.sql` | Test assets in the knowledge folder | Move to `Source/Tests` (C15) | Then they are indexable code if wanted |

**Order matters:** the restructuring that needs no graph (E.4) can start at once. Anything that deletes a listing because "the graph has it" waits until Phase 8 has shown the graph gives the same answer.

### I.12 Token optimization

**Where the tokens go and what Graphify changes.** Estimates are marked; nothing here is measured yet.

| Area | Measured today (E.1) | Effect of Graphify | Status |
|---|---|---|---|
| Initial context | `CLAUDE.md` 3.1k + skill descriptions 1.0k | Adds about 0.12k (the section). Adds the skill description only if the skill is installed | Estimate; measure |
| `CLAUDE.md`, skills, notes size | 31.5k backend skill; 49.3k Parish note | **Mostly not Graphify.** The restructuring (E.4) delivers most of the saving | Estimate from E.1 |
| Catalogue loading | 38.5k endpoint table + 6.6k test list in one note | Replaced by one query (default budget 2,000 tokens, capped at 1,500 here) **if** the graph answers the lookup correctly | Estimate; depends on Phase 2 |
| Search and repeated file reading | Not measured | Fewer Grep/Read round trips for discovery tasks | **Unknown**; measure |
| Tool overhead | | Each query is one Bash call plus its result. Noisy results (six copies of shared code, large partial classes, test classes) can make it a net cost | Risk |
| Graph report | | **Never loaded.** Not published. `graph.json` is never pasted into context | Rule |

Graphify's own documentation says its headline numbers are not yours and recommends measuring with `graphify benchmark` (**Documented**).

**Repeatable measurement (Proposed).**

- **Arms.** A: the repository as it is. B: lean `CLAUDE.md` + restructured notes + Graphify. C: lean `CLAUDE.md` + restructured notes **without** Graphify. C separates what Graphify itself adds from what the restructuring adds.
- **Tasks** (same text every run):

| # | Task | Why |
|---|---|---|
| T1 | "List the classes in the Parish service that use `UserContextData`." | Pure discovery. Graph should win |
| T2 | "Where is `HashEncryption.HashPassword` called, and from which layer?" | Caller tracing |
| T3 | Add one read-only Parish endpoint with its tests | Typical feature work |
| T4 | Add a Diocese table and stored procedure with its script | Database path (graph may not help) |
| T5 | Add a field to one Parish frontend page | Frontend path |
| T6 | Rename one message constant used in one file | Control: the graph should not be used and must not cost more |

- **Protocol.** Same commit for every run. A throwaway `git worktree` per run, deleted afterwards. A fresh Claude Code session each time, same model, same settings. Three runs per task per arm; report the median and the range. Record success with a checklist (correct files found, build passes with zero warnings, notes updated) so a saving is not just less work.
- **Metrics.** Input tokens, output tokens, cache-creation tokens, cache-read tokens and their total, from the `usage` fields in the session transcript files under the Claude project folder, summed per session by a small script (`scripts/measure-claude-usage.ps1`, optional). Field names are **Unverified** on the installed Claude Code version; `/context` and `/cost` are cross-checks. Also count tool calls and wall-clock time.
- **Decision rule (proposal for you to set, D12).** Keep Graphify as the default for discovery only if arm B beats arm C by at least 10% median total tokens on T1 to T3 with equal success, and T6 is no more than 5% worse. Otherwise keep it as an optional on-demand tool and delete no catalogue content.

### I.13 Developer onboarding **[IMPLEMENTED with changes: the script builds the graph locally instead of fetching it; see I.0. Steps 1 to 4 become: clone, run `scripts/setup-graphify.ps1`, start Claude Code, run `-Status` / `-Refresh` after pulling]**

**Is a setup script needed?** Yes. Three jobs cannot be left to memory: install the **pinned** version, copy the right graph out of `graphify-graph` (a branch, not a working-tree folder) with its checksum verified, and report staleness.

**Developer steps after cloning:**

1. `git clone` (the clone already receives `origin/graphify-graph`).
2. `pwsh scripts/setup-graphify.ps1` (or Windows PowerShell 5.1).
3. Start Claude Code in the repo. `graphify query ...` now works against the same graph as everyone else.
4. Later: `git pull` as usual, then `scripts/setup-graphify.ps1 -Refresh` (optionally wired to a `post-merge` hook, D11).

**`scripts/setup-graphify.ps1` specification (Proposed):**

| Step | Behaviour |
|---|---|
| Prerequisites | `git` present and inside the repository. `uv` present, else `pipx`, else print the one-line `winget install astral-sh.uv` instruction and stop. Python is supplied by `uv` (3.12) |
| Detect | If `graphify` is installed at the pinned version, do nothing; if another version, reinstall the pinned one with `uv tool install --python 3.12 "graphifyy[sql]==<pin>"` |
| Claude integration | **None by default.** `-ClaudeSkill` switch runs `graphify install --project --platform claude` and prints the files it wrote so you can review them. Never touches user-level settings |
| Fetch | `git fetch origin graphify-graph` (quiet) |
| Choose graph | Folder for the current branch slug, else the nearest published ancestor, else a clear message and exit code 2 |
| Extract | Writes the blob byte-for-byte into `graphify-out/graph.json` using a binary-safe stream (Windows PowerShell 5.1 re-encodes redirected `git show` output, which would corrupt a JSON file) |
| Verify | `sha256` equals `meta.json`; print `sourceSha`, `builtAt`, graphify version, commits behind (I.9) |
| Switches | `-Status` (report only), `-Refresh` (fetch and replace) |
| Safety | Never runs `git add`, `commit` or `push`. Writes only inside `graphify-out/`. Leaves unrelated settings alone. Every failure names the cause and the fix |

**Other operating systems.** This machine and, as far as I can tell, the team are on Windows 11 (**Verified for this machine only**). The script is plain PowerShell 7-compatible, so macOS or Linux developers use `pwsh`. A bash twin is not worth writing until such a developer exists.

### I.14 SQL and database knowledge

| Question | Answer |
|---|---|
| Does Graphify read `.sql`? | **Documented:** yes, with the optional `sql` extra (`tree-sitter-sql`). It extracts tables, views and functions; foreign keys become `references` edges, views become `reads_from` edges. **Columns are not separate nodes.** One page says it "works best with PostgreSQL and T-SQL style SQL" |
| T-SQL stored procedures? | **Unverified.** The docs list "functions" and, for live PostgreSQL introspection, "routines"; stored procedures are not mentioned for `.sql` files. `CREATE OR ALTER PROCEDURE`, `GO` batches, `[Schema].[usp_X]` names and `sp_executesql` are all untested |
| Live database introspection | Documented for **PostgreSQL only**. You use SQL Server, so it does not apply |
| What the graph can say about SQL from the C# side | A repository points at a `StoredProcedure.cs` string constant. That is a link to a **name**, not to the procedure body, tables or parameters |
| Repo-specific trap | The scripts in `2.Script` are numbered and re-runnable, and one object is redefined in several scripts (for example the V4 scripts; 42 numbers are used twice, C10). A graph of the folder would show several definitions of one procedure with no sign of which is current |

**Strategy:**

1. **Phase 2 test** on about 10 real scripts: a table with foreign keys, a `Manage` procedure with an `@ActionId` switch, a function, a view, and an object redefined across scripts. Pass means the object nodes and their table references come out correctly and a redefinition does not create a misleading picture.
2. Whatever the result, `meta.json` lists `languagesIndexed` and `excludedAreas`, and the docs state "SQL: partial or not covered".
3. **Database knowledge stays where it is:** `Source/Database/README.md` and the `database` notes of Platform and each service remain authoritative. Graphify does not replace them.
4. **If the test fails or the output is noisy: exclude `Source/Database/**` from the graph** (one line in `.graphifyignore`) rather than publish a misleading partial picture. Complement it with a generated `Doc/generated/{service}-database.md` built from `sys.sql_modules` and `INFORMATION_SCHEMA` on the CI test database after the DbUp run (C10, D.2). That is the only reliable "current definition" source. Proposed, and dependent on the database stage of the pipeline.

### I.15 Security, performance and maintenance

| Concern | Control |
|---|---|
| Secrets in the graph | `.graphifyignore` removes `appsettings*.json`, `.env*`, `launchSettings.json`, `.pubxml`. Graphify's built-in filter skips `.env` and key files (Documented). The build guard greps `graph.json` for password, key and connection-string markers and fails the build. `gitleaks` (C6) also scans the graph branch. CI has no API key and `GRAPHIFY_BACKEND=none` |
| Exposure | The graph contains names and paths from the source (**Documented** advice: review before first publishing). Treat it as source-equivalent. It is on a branch of the same repository, so it has the same visibility as the code. Repository visibility is **Not Verified** |
| Actions security | Two jobs: the one that runs third-party Python is read-only and keeps no token; the one with write access runs no downloaded code. SHA-pinned actions. No `pull_request_target`. The branch name goes through an environment variable and the slug whitelist, never inline in a shell string |
| Dependency pinning | Exact `graphifyy` version in the workflow and the setup script, one place each, changed only through a reviewed PR that also re-runs the golden queries. Consider a hash-pinned requirements file. Watch the package-name situation (I.4) and the very fast release cadence |
| Artifact integrity | `sha256` in `meta.json`, verified by publish and by the setup script. Only Actions can write the branch (ruleset). The commit records the run URL |
| Repository size | One commit on the graph branch; size guard 50 MB; gzip fallback; `graph.html` and the report are not published. Real size: Phase 2 |
| Build performance | Full code-only rebuild on a hosted runner, no model calls. Time unknown; budget 10 minutes; if exceeded, try `graphify update .` with a cached previous graph |
| Staleness | `meta.sourceSha` and the status command (I.9) |
| Failure recovery | A failed build leaves the previous graph. `workflow_dispatch` rebuilds any branch. If the branch is damaged, delete `graphify-graph` and run the nightly sweep. A developer with a bad local copy runs `-Refresh` |
| Maintenance | A named owner. Monthly: review the pinned version and re-run the golden queries; prune branches; check exclusions after new folders; update the golden list |
| Licence | **Unverified.** Check the Graphify licence before adopting |
| Data leaving the building | None in this design (code-only, no model, no hosted service). Phase 2 confirms it with the network blocked |

### I.16 Implementation phases

**Phase 1: Existing architecture review.** *Done in sections A to H and the addendum.*
- Files: this assessment. Tasks: inspect repo, find token and duplication problems, verify Git and CI facts. Depends on: nothing. Risk: findings from unread areas (section 0). **Acceptance: you approve decisions D1 to D12.**

**Phase 2: Graphify technical validation (scratch only, never in your working copy).**
- Files: none in the repo. Work in a throwaway clone, for example `D:\scratch\cc-graphify`, with Graphify installed in an isolated `uv` tool environment.
- Tasks: confirm version and every command in I.4; run `graphify extract . --code-only` with the proposed `.graphifyignore` on (a) the Parish service and (b) the whole repo; record time, `graph.json` size, node and edge counts per language; run twice with `PYTHONHASHSEED=0` and compare `sha256`; repeat on Windows and Linux; T-SQL test (I.14); C# probes (interface to implementation through DI, constants, partial classes, extension methods); TSX probes (component usage, hooks); confirm `query` needs only `graph.json`; grep for secrets; run with the network blocked; inspect what `graphify install --project --platform claude` would write.
- Depends on: D1 to D4 approved. Risks: C# edge quality is the main unknown.
- **Acceptance:** build ≤ 10 min on `ubuntu-latest`; `graph.json` ≤ 50 MB; identical hash on two runs; at least 8 of 10 golden probes correct; zero secret matches; query ≤ 5 s and ≤ 1,500 tokens; no network calls. **Stop rule:** fewer than 6 of 10 C# probes correct means Graphify is not used for backend discovery (frontend only, or stop).

**Phase 3: Repository integration.**
- Files: `.graphifyignore`, `.gitignore` (+1 line), `Doc/Tooling/Graphify.md`, `Doc/README.md`, `deployment/config/modules.json` (if `dev_pipeline` is merged).
- Tasks: finalise exclusions from Phase 2 findings; document ownership (I.5). Depends on: Phase 2. Risk: an exclusion hides something useful. **Acceptance:** `graphify extract` reports the expected skipped paths; no tracked config file appears in the graph.

**Phase 4: GitHub Actions automation. [SKIPPED by owner decision, 17 Nov 2026]**
- Files: `.github/workflows/graphify.yml`, `.github/scripts/graph-guard.sh`, ruleset on `graphify-graph`.
- Tasks: write and `actionlint` the workflow; bootstrap the orphan branch; test on a throwaway branch. Depends on: Phase 2, `dev_pipeline` merged or conventions copied. Risks: lease and retry logic; org settings that block bot pushes.
- **Acceptance:** (1) push builds and publishes; (2) a second push with no code change publishes nothing; (3) two branches pushing together both end up published; (4) two rapid pushes to one branch leave the newer graph; (5) a bad slug, an oversized graph and an injected secret each prevent publishing; (6) no workflow run starts from a graph push; (7) a person cannot push to `graphify-graph`; (8) the GitHub web merge of two branches shows no graph conflict (because there is none to merge).

**Phase 5: Claude Code integration.**
- Files: `CLAUDE.md` (+6 lines), `.claude/settings.json`, one pointer line in `.claude/architecture/Platform/{backend,frontend}/SKILL.md`.
- Tasks: add the section and allow-list; trial the optional hook on a copy of the repo; test the fallbacks (graph deleted, graph stale, graph disagrees with source). Depends on: Phase 4. Risk: Claude over-uses the graph on trivial tasks. **Acceptance:** T1 uses the graph, T6 does not, and with the graph missing Claude completes T1 by grep without error.

**Phase 6: Knowledge-base optimization.**
- Files: `CLAUDE.md`, skills (`references/` split), `Platform/*`, `Parish/backend`, `Diocese/backend`, `2.Script/README.md`, `Doc/generated/` (generator).
- **6a (no graph needed, start any time):** E.4 restructuring, conflict fixes (E.3). **6b (gated on Phase 8):** remove catalogue content the graph has been shown to replace. Risk: deleting knowledge. **Acceptance:** each note within its size budget (H.3); every rule and decision still has exactly one home; the Parish endpoint task reads the files named in the routing table and no more.

**Phase 7: Developer onboarding.**
- Files: `scripts/setup-graphify.ps1`, `Doc/Tooling/Graphify.md`.
- Tasks: implement per I.13; test on a clean clone, with no `uv`, with the wrong Python, with no graph branch, offline. Depends on: Phase 4. Risk: PowerShell 5.1 encoding, `PATH` of `uv` tools. **Acceptance:** a second developer completes setup in 10 minutes or less from the document alone; `git status` is clean afterwards; the sha256 matches theirs and yours.

**Phase 8: Performance and token validation.**
- Files: optional `scripts/measure-claude-usage.ps1`, a results table added to this assessment.
- Tasks: run T1 to T6 on arms A, B, C (I.12). Depends on: Phases 5 and 6a. Risk: noise from run-to-run variation (hence three runs and medians). **Acceptance:** the decision rule in I.12 is applied and its result written down; further optimisation items listed; 6b released or cancelled.

### I.17 Testing and validation

| Layer | What is tested | When |
|---|---|---|
| Tool | Version, commands, determinism, offline operation, size and time, SQL and C# coverage | Phase 2 |
| Graph quality | **Golden probes** (about 10, each with a known right answer taken from the source): callers of `UserContextData`; implementers and users of `IDapperHandler`; `HashEncryption` call sites; consumers of `DefaultNumber`; `MessageCatalog` users; `LoggingContextMiddleware` registration; `RichTextView` users; `httpClient` callers; `DataTable` usage; one cross-layer path from a Parish controller action to its service and repository | Phase 2, then on every version bump |
| CI guard | Three of the probes run against the freshly built graph and fail the build if a known class is missing (catches a parser regression after an upgrade) | Phase 4 |
| Workflow | The eight acceptance cases in Phase 4, plus `actionlint` | Phase 4 |
| Setup script | Clean clone, missing `uv`, wrong Python, missing graph branch, offline, corrupted file (sha256 mismatch) | Phase 7 |
| Claude behaviour | Graph present, missing, stale, wrong | Phase 5 |
| Value | Token and quality comparison | Phase 8 |

### I.18 Risks and limitations

| Risk or limit | Effect | Mitigation |
|---|---|---|
| Static structure only: dependency injection, YARP routes in JSON, `[Authorize]` and filters, reflection, FluentValidation auto-discovery | Runtime wiring is not in the graph | Notes and source; I.10 says so; Phase 2 probes show how much is visible |
| T-SQL procedures possibly not parsed; columns never nodes | Database picture incomplete or misleading | I.14: test, label, or exclude; notes stay authoritative |
| Duplicated and diverged frontend code | Noise, or a hidden difference | Exclusions in I.6; always open the real file |
| Graph older than the working tree | Wrong answers | `meta.sourceSha`, status command, source-first rule |
| Tool maturity: 0.9.x, many releases a week, package-name change in progress, docs inconsistent (Python version, command names), docs contain agent-directed text | Surprises on upgrade | Pin, golden probes on every bump, review installed files, owner named |
| Cross-OS differences (Windows local update vs Linux CI graph) | Inconsistent node ids | Phase 2 test; developers use the shared graph unchanged by default |
| Graph larger than 50 MB | Cannot publish | Exclusions, gzip, or restrict scope |
| Net token cost (noisy results, extra calls, a hook that fires on everything) | Savings turn negative | Budget cap, no hook at first, arm C comparison, stop rule |
| A second source of truth appears | Conflicting information | I.11 responsibility table; the graph never holds rules |
| `dev_pipeline` is 44 commits behind and changes `CLAUDE.md` and the Platform notes | Merge conflicts when Graphify lands | Merge `dev_pipeline` first (D10) |
| Graphify is not a security scanner or a correctness tool | | Not used as one |

**Expected benefits (not promises):** faster, cheaper discovery on large features; fewer hand-maintained catalogues (after Phase 8); the same view of the code for every developer and for CI-driven agents later. **Limits:** it does not understand your business rules, it does not see runtime wiring, and its SQL coverage is unproven.

### I.19 Files to create or modify

| File | Action | Phase |
|---|---|---|
| `.graphifyignore` | create | 3 |
| `.gitignore` | add `graphify-out/` | 3 |
| `Doc/Tooling/Graphify.md`, `Doc/README.md` (index) | create, edit | 3, 7 |
| `.github/workflows/graphify.yml`, `.github/scripts/graph-guard.sh` | create | 4 |
| Ruleset for `graphify-graph` (GitHub settings) | configure | 4 |
| `CLAUDE.md` | add the "Finding code" section; later shrink (E.4 #1) | 5, 6 |
| `.claude/settings.json` | create (allow-list) | 5 |
| `.claude/architecture/Platform/{backend,frontend}/SKILL.md` | one pointer line each, per the "update both places" rule | 5 |
| `scripts/setup-graphify.ps1` | create | 7 |
| `scripts/measure-claude-usage.ps1` | create (optional) | 8 |
| `deployment/config/modules.json` (on `dev_pipeline`) | add `scripts/`, `.graphifyignore` to `ignoredPaths` | 3 |
| Parish and Diocese backend notes, `2.Script/README.md`, skills | shrink and split | 6b |
| `Claude outputs/CatholicConnect_Architecture_Assessment.md` | results of Phases 2 and 8 | 2, 8 |
| Source code, database scripts, the six services | **not touched** | |

### I.20 Decisions that need your approval

| # | Decision | My recommendation |
|---|---|---|
| D1 | Where the shared graph lives | Dedicated `graphify-graph` branch written by Actions (option C), not commits on source branches |
| D2 | Which branches get graphs | `master`, `dev_**`, `rea_**` (same as CI), plus the nightly sweep; others use the nearest ancestor |
| D3 | What is indexed | Code only (`--code-only`), no Markdown, no `.claude/`, `Doc/`, `Claude outputs/` (as you asked), no config files |
| D4 | Frontend duplicates | Index shared `src/app` once (`parish`); exclude it in `diocese`, `parish-acutis`, `event` |
| D5 | Include `Source/Backend/tests` in the graph | Yes at first; measure the noise in Phase 2 |
| D6 | Always-on Claude Code hook | No at first; `CLAUDE.md` section plus allow-list; trial the hook in Phase 5 |
| D7 | Version pin | Decide after Phase 2; do not pin the two-day-old 0.9.111 unvalidated |
| D8 | SQL | Test first; if poor, exclude `Source/Database/**` and generate a database index from SQL Server instead |
| D9 | Repository settings | Ruleset on `graphify-graph` (Actions only); no PAT; confirm org policy allows it |
| D10 | Order against `dev_pipeline` | Review and merge `dev_pipeline` first, then land Graphify on top |
| D11 | Optional `post-merge` hook to refresh the local graph | Yes, opt-in, installed by the setup script only on request |
| D12 | Success thresholds for Phase 8 (≥10% median total tokens on T1 to T3, T6 not >5% worse) | Accept as proposed or set your own |
| D13 | Who owns the graph tooling (version bumps, monthly review) | Name one owner |

---

*Next steps: (1) review and commit the uncommitted changes (Graphify files in I.0, the structure in the status table of section F); (2) decide on the content review that gets the notes under their size budget (the "not done" row of section F; nothing is deleted without your approval); (3) Phase 8, the before-and-after token measurement with real Claude Code sessions, once the notes are trimmed; (4) the owner of the graph tooling (D13) and the Phase 8 thresholds (D12) are still open. Teammate branches (for example `rea_diocese`) that edit the architecture notes will conflict with the renames and the `endpoints.md` split: merge or rebase them with care.*
