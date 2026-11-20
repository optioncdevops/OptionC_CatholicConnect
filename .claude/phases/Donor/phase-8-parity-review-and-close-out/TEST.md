# Phase 8 - Donor Parity Review and Close-out - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server, through the Donor API user-secrets `ConnectionStrings:ConnString`. The password is only in `SQLCMDPASSWORD` for each run, never printed or stored.
- **APIs (coordinator, 2026-11-19):** builds to scratch folders (`verify8` before the security fixes, `verify8c` after): the Donor API on `https://localhost:5086` behind the gateway `http://localhost:5080`; extra instances of the same build on `http://localhost:5197` (`PaymentGateway__Stub__Outcome=Rejected`), `5198` (`PaymentGateway__Stub__Ready=false`) and `5199` (`RateLimit__CredentialPermitLimit=3`). All stopped afterwards.
- **Signing keys used by `e2e-phase8.ps1`:** the committed Development defaults of the Parish and Donor APIs, read into memory only (CLAUDE.md: the Development JWT key is a generated development default).
- **Date:** 2026-11-19.

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (final code after the review fixes, `verify8d`) | 0 warnings, 0 errors |
| `dotnet test`: Donor API tests | 1088 passed (1056 at the start of phase 8: +6 audience tests, +26 rate-limit tests including the 429 answer) |
| `dotnet test`: Donor Application tests | 582 passed |
| `npm run check` (`donor`) | not re-run: no frontend file changed in phase 8 (exit 0 at the phase 7 close) |

## Security (D-B.38 and the phase 8 review)

| # | Legacy defect | Result | Evidence |
|---|---|---|---|
| 1 | Open ErrorLog file read / delete | Fixed | no log endpoint, no static files served, `serilogs/` not tracked |
| 2 | SetSessionStorage / session forgery, static token bypass, browser password check | Fixed (after the phase 8 audience fix) | signed JWT, role and licence re-read from the database on every guarded call (D0 cases); S8-01 to S8-03 |
| 3 | Unauthenticated payment callbacks | Fixed while the provider is stubbed | `[PaymentSignature]` HMAC, forward-only idempotent status (G3-13 to G3-16); MattMoney Deferred |
| 4 | IDOR on every id | Fixed (after the phase 8 audience fix) | scope from the token, ownership checked in the procedures (D1, D2, G3, E4, E5, E6 refusal cases); S8-02 |
| 5 | SQL injection (survey title check, built SQL) | Fixed | no dynamic SQL in any script, typed parameters (E5-12) |
| 6 | Stored XSS | Fixed | React text rendering, no Donor page uses `RichTextView` |
| 7 | Secrets in static files | Fixed | only placeholders committed; `.env*` hold only the API URL |
| 8 | State change by GET | Fixed | every change is POST / PUT / DELETE |
| New | Another service's token accepted (shared issuer, audience and Development key): `SwitchRole` turned it into a Donor token up to SuperAdmin | **Fixed in phase 8**: Donor audience `CatholicConnect.Donor` | before: S8-02 all 200 (`LOG.md` 17:05); after: S8-02 all 401, S8-03 |
| New | No rate limit on the anonymous credential actions | **Fixed in phase 8**: `PublicRateLimit` (Event pattern) | `PublicRateLimitTests`; S8-04 401/401/401/429 |

## End to end (`Source/Tests/E2E/Donor/phase-8-parity-review-and-close-out/e2e-phase8.ps1`, 6 cases)

| Id | Case | Status |
|---|---|---|
| S8-00 | Setup: a fictional organisation, a Donor and a SuperAdmin; the Donor signs in | Pass |
| S8-01 | A Donor token carries `aud` `CatholicConnect.Donor` and opens the session | Pass |
| S8-02 | Tokens signed with the Parish key, shared issuer and audience, naming this Donor and SuperAdmin: GetSession, SwitchRole (Donor, SuperAdmin), Donor and Super Admin dashboards all 401 | Pass |
| S8-03 | Donor key with the shared audience 401; Donor key with the Donor audience 200 (control) | Pass |
| S8-04 | Rate limit (instance at 3 credential calls per minute): the fourth sign-in and the next e-mail check answer 429 | Pass |
| S8-99 | Cleanup: 0 rows left; legacy rows unchanged | Pass |

Runs: before the fixes (`verify8` build) exit 1 as expected (S8-01 to S8-03 Fail: the weakness proven); after the fixes 6 / 6 through the gateway and directly.

## Regression (every script, final build, 2026-11-19)

| Script | Through the gateway | Direct |
|---|---|---|
| `e2e-phase0.ps1` | 52 / 52 | 52 / 52 |
| `e2e-phase1.ps1` | 91 / 91 | 91 / 91 |
| `e2e-phase2.ps1` | 77 / 77 | 77 / 77 |
| `e2e-phase3.ps1` (with the stub instances) | 37 / 37 | 37 / 37 |
| `e2e-phase4.ps1` | 28 / 28 | 28 / 28 |
| `e2e-phase5.ps1` | 34 / 34 | 34 / 34 |
| `e2e-phase6.ps1` | 18 / 19 (E6-15 Not Run) | 18 / 19 (E6-15 Not Run) |
| `e2e-phase7.ps1` | 18 / 18 | 18 / 18 |
| `e2e-phase8.ps1` | 6 / 6 | 6 / 6 |

E6-15 (an export above 10,000 rows answers 422) cannot run on the development data (no organisation has 10,000 report rows; the 100,000-row seed is waived by the owner); it is covered by the service tests. The phase 3 cases that were Not Run at its close (G3-12, G3-27, G3-45, G3-47) passed with the stub instances.

## Coverage check (skill section 11, whole Donor area)

| # | Check | Result |
|---|---|---|
| 1 | Endpoints | 143 legacy API route constants and every action of the 10 `DMS_*` controllers matched (`Inventory/J_phase8_parity_recheck.md` table A): covered, dropped / deferred with a reason, or out of scope; 3 dead constants recorded as Dropped (D-B.39) |
| 2 | Procedures | every legacy procedure reached from those endpoints mapped in the phase rechecks C to I; D-A.42 / D-A.43 Tested |
| 3 | Pages and routes | 95 MVC routes and 39 menu entries matched (tables B and C); 4 static or missing pages Dropped (D-B.39), `non-org-success` merged into D-A.17; every seeded menu path has a route (`/general-settings` is marked deleted by `008`) |
| 4 to 8 | Fields, grids, messages, permissions, side effects | checked per phase (each phase's `TEST.md` coverage check); messages D-A.47 Tested; mail off D-B.32 Tested; files D-B.33 Tested |
| 9 | Quality | build 0 / 0, tests pass, security review (this file), standards review of the phase 8 code (`SUMMARY.md`) |
| 10 | Docs | `MAPPING.md` (88 rows final: 77 Tested, 9 Dropped, 2 Deferred), notes in both places and `Doc/` (`SUMMARY.md`) |

## Owner click-through

`CLICK-THROUGH.md` lists the 66 `Tested` items of the build phases (with the phase 7 manual cases), Not Run until the owner runs it; only the owner moves a row to `Verified`.
