---
name: security-review
description: Security checklist (OWASP Top 10 and API Top 10) tailored to Catholic Connect. Use to review a diff or a feature that touches authentication, authorization, input, files, SQL, configuration, secrets, logging or rich text, or before a release.
---

# Security review (Catholic Connect)

Review the **diff**, not the whole system. For each item answer pass, fail or not applicable, with the file and line. Report only findings; do not rewrite the code.

## 1. Authentication and sessions (API2, A07)

- Sign-in, forgot-password and reset endpoints are rate limited (the existing policy is `AddPublicRateLimit` in `Parish.API/Security/PublicRateLimit.cs`) and give one neutral message for "no such user" and "wrong password".
- A password is never logged, returned, or placed in a URL, an exception message or a cache key. Password handling follows `Source/Database/README.md` rules 9 to 11 (in SQL Server, never in C#).
- The JWT key comes from user secrets or the environment, is at least 32 characters, issuer and audience are validated, `ClockSkew` is zero. No secret in a committed `appsettings*.json`, `.env*` or script.

## 2. Authorization (API1, API3, API5, A01)

- Every controller or action that is not meant to be public carries `[Authorize]`; a public action is deliberate and listed in the service note.
- Feature and role checks use the service's `[FeatureAccess(...)]` (server-side). A hidden button in the frontend is not a control.
- Scope comes from `UserContextData` (parish, diocese, user), **never from the request**. A request that names an id of another parish or diocese is refused (test it).
- Audit columns (`CreatedBy`, `UpdatedBy`, ...) are stamped from `UserContextData`, never from a DTO (mass assignment).

## 3. Input and data (A03, API8)

- Every input DTO has a FluentValidation validator with named limits; the validator is authoritative.
- SQL only through stored procedures with typed parameters. Dynamic SQL is allowed in one reviewed place (custom reports, `QUOTENAME` + `sp_executesql`); a new one is a finding. `SortBy` is never concatenated.
- Rich text is sanitised on the server before it is saved (`ConversionHelper.ToSafeRichText`, allow-list). Any new save path that skips it is a finding. Rendering uses `RichTextView`.
- Files: read, write and download only under `ApplicationFilePath:Doc_BasePath`, server-chosen names, extension and size checked, path traversal refused. Never the gateway `wwwroot`.

## 4. Errors, logging, exposure (A05, A09, API9)

- A failure answers through `ResultArgs` with a catalog message and no exception text; the global handler returns a TraceId, not a stack.
- Logs hold identifiers, not personal data, passwords, tokens or full request bodies.
- Swagger, Scalar and the start page are for Development (and Staging behind a gate); CORS has an explicit origin list outside Development; no stray debug endpoint.

## 5. Frontend (A03, A08)

- No token or personal data in logs, URLs or `console`; the token handling stays in `sessionStore` and `httpClient`.
- No `dangerouslySetInnerHTML` outside `RichTextView`; no `eval`, no inline script.
- No secret in a `.env.*` file (public values only).

## 6. Supply chain (A06, A08)

Run and attach the result when dependencies change: `dotnet list package --vulnerable --include-transitive` (from `Source/Backend`), `npm audit --omit=dev` (in each touched app). No new package without a reason.

## Known open items

These are known and open (recorded in the architecture assessment of 2026-11-17, since removed from the repository): reversible AES password storage (an owner decision of 2026-11-10), no sign-in lockout or throttling (except Event, Job Portal and, since 2026-12-16, Parish: per e-mail address), a 24-hour access token with no refresh token or revocation (stored in `localStorage`; Event and, since 2026-12-16, Parish refuse a signed-out token in their own API only), Swagger and Scalar mapped in every environment, CORS falling back to any origin when `Cors:AllowOrigin` is empty, a committed development SQL login with its password in `Diocese.API/appsettings.Development.json` and `Parish.API/appsettings.Development.json` (the Parish copy added to this list on 2026-11-23; `.claude/architecture/Platform/backend.md` section 7 item 2), and missing HTTP security headers and CSP. Do not report them again as new findings of a diff; report only if the diff makes one worse.
