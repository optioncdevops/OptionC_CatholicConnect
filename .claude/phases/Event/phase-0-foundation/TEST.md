# Phase 0 - Event Foundation - test plan and results

## 1. Scope and environment

Items E-B.146, E-A.5, E-B.151 to E-B.155 of `Doc/Migration/Event/MAPPING.md`. Run on 2026-11-13 against the **local scratch database** `CcEventScratch` (LocalDB, scripts 001 to 079 applied), not against `optionccom_parish` (not reachable from the session). The browser click-through was **not** run (the owner does it; cases UI-1 to UI-4 are `Not Run`).

| Item | Value |
|---|---|
| Database scripts | 077, 078, 079 (applied twice to the scratch database, exit 0 both times) |
| Commands | `dotnet build CatholicConnect.slnx --no-incremental`, `dotnet test CatholicConnect.slnx`, `npm run check` (in `event`), `Source/Tests/E2E/Event/phase-0-foundation/e2e-phase0.ps1` |
| Gateway run | gateway started with `ASPNETCORE_ENVIRONMENT=Staging` (plain http upstreams) and the Event API on its `http` profile; the Development gateway settings proxy to `https://localhost:5085`, so the API must then run on its `https` profile |
| Secrets | none in this file; the script reads the database through `E2E_SQL_SERVER` / `E2E_SQL_DATABASE` and generates its own passwords |

### 1.1 Re-run on the legacy database `optionccom_ed` (2026-11-16)

Owner decision 2026-11-16: the Event service uses the legacy Event/Donor database `optionccom_ed` (`appsettings.Development.json`). That database has the legacy `dbo.UserDetails` (`UserId`, `OrgId`, `IsEMSAccess`, `EMSRoleId`), `dbo.Organizations` and `dbo.Ref_EventManagerDetails` and none of scripts 001 to 103, so scripts 077 to 079 were **not** applied there; `104_Event_Authentication_LegacyED.sql` re-writes the three procedures of 079 over the legacy tables with the same parameters and result columns, so no C# changed.

| Item | Value |
|---|---|
| Database script | 104, applied twice to `optionccom_ed` (exit 0 both times) |
| API | the Event API already running from Visual Studio (`https` profile, `https://localhost:5085`), started before the connection string changed; it picked up `optionccom_ed` through the settings reload (the sign-in of a fictional organiser created in `optionccom_ed` succeeded) |
| Script | `Source/Tests/E2E/Event/phase-0-foundation/e2e-phase0-ed.ps1` (reads the connection string of `appsettings.Development.json`; fictional organisations and accounts, removed in `finally`) |
| Result | **17 / 17 Pass**, run twice: unknown e-mail and wrong password both 401 "Invalid Email Or Password."; organiser 200 with the organisation id in `parishId`, role 2 Event Manager, 27 pages and 6 headers, no password in the answer, claims `ParishId` / `RoleId` / `UserId`; `GetSession` 200 with and 401 without a token; account without EMS access 401; organiser of an expired licence 403 "Your Account Is Disabled. Contact Your Administrator."; organiser through `Ref_EventManagerDetails` 200; switch to role 2 200, to role 1 403; change password 422 then 200, old password 401 and new 200; `usp_ModuleRight_GetAccess` 1 / 0 / 0 / 0 (own organisation, other organisation, other role, section header); cleanup 0 rows left |
| Not run | `dotnet build` / `dotnet test`: Visual Studio held the Event API's `bin` files (MSB3027); no C# file changed in this re-run. The browser click-through (UI-1 to UI-4) |
| Found | every one of the 99 organisations with `IsEMSAccess = 1` had a licence that ended between 2024-10 and 2025-04, so every real organiser was refused as disabled. Fixed the same day with the owner's approval: `DMSEndDate` = 2027-11-16 for those 99 rows (old values in `licence-dates-before-2026-11-16.csv` next to this file); 99 organisers now qualify; the e2e script passed 17 / 17 again. The 99 rows also have `IsDMSAccess = 1`, so Donor sign-in for them is active again too |

## 2. Automated tests

| Project | Result |
|---|---|
| `CatholicConnect.Event.API.Tests` | **32 passed**, 0 failed |
| `CatholicConnect.Event.Application.Tests` | **29 passed**, 0 failed |
| Whole solution build | **0 errors, 0 warnings** |
| Whole solution test | every project passes |
| `event` app `npm run check` | typecheck, ESLint (0 warnings), **66 tests in 18 files**, production build: pass |

## 3. Cases

### API (`e2e-phase0.ps1`, 36 cases)

| Run | Base URL | Result |
|---|---|---|
| Direct | `http://localhost:5085` | **36 / 36 pass** |
| Through the gateway | `http://localhost:5080/event` | **36 / 36 pass** |

Covered: E0-01 to E0-14 sign-in, session, token claims, menu (no password in any answer, one answer for unknown e-mail and wrong password, disabled and locked accounts refused, member role with an empty menu); E0-16 to E0-25 role switch and change password; E0-26 stored password is not clear text; E0-27 to E0-33 access rule (default right, Read Only, no default, role not held, other parish, parish row that denies, parish row that grants); E0-34 to E0-36 the menu and the access follow the database at once (disabled account, deleted parish); E0-37 cleanup.

Skipped: **E0-15** (a diocese account without a parish) - the scratch database has no such account. Run it where one exists.

### Database

| Id | Req | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 077 to 079 apply | exit 0 | exit 0 | Pass (scratch) |
| DB-2 | Yes | Scripts are re-runnable | exit 0, counts unchanged | 33 features (27 pages, 6 headers), 135 rights, 3 procedures, 1 column | Pass (scratch) |
| DB-3 | Yes | Scripts apply to `optionccom_parish` | exit 0 | database not reachable from the session | Not Run |
| DB-4 | No | Plan check at volume | - | no list procedure in phase 0; first list procedure (phase 1) carries it | Not Run |

### UI (owner click-through)

| Id | Req | Case | Expected | Status |
|---|---|---|---|---|
| UI-1 | Yes | Sign in on the `event` app (port 5185) with a parish staff account | menu shows 6 sections and 27 pages | Not Run |
| UI-2 | Yes | Open any menu page | "Coming Soon" page titled from the menu entry | Not Run |
| UI-3 | Yes | Switch role (account with two roles) | menu follows the new role | Not Run |
| UI-4 | Yes | Wrong password, then sign out | one error message; session cleared | Not Run |

## 4. Open before the phase closes

1. Apply scripts 077 to 079 to `optionccom_parish` and re-run `e2e-phase0.ps1` there (including E0-15).
2. Owner click-through UI-1 to UI-4.
