# Phase 0 - Donor Foundation - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server (`192.168.1.7\MSSQL2022`), reached with the Donor API user-secrets `ConnectionStrings:ConnString`.
- **API:** Donor API, direct on port 5086 and through the gateway on 5080.
- **Frontend:** the `donor` app.
- **Date:** 2026-11-14.

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | Build succeeded, 0 warnings, 0 errors (re-run by the coordinator after script 006) |
| `dotnet test CatholicConnect.slnx --no-build` | All pass. Donor lines: `Passed: 55, Total: 55 - CatholicConnect.Donor.Application.Tests.dll` and `Passed: 74, Total: 74 - CatholicConnect.Donor.API.Tests.dll`. Shared: `Passed: 640 - CatholicConnect.Unified.Tests.dll` (re-run by the coordinator) |
| `npm run check` in `donor` | 18 files, 67 tests passed, build OK, zero warnings (re-run 2026-11-16 after the limit fix) |
| `npm run check` in `parish`, `parish-acutis`, `diocese`, `event`, `event-acutis` (shared session-type change) | 100 / 67 / 115 / 67 / 67 tests passed (frontend agent's run) |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | Scripts 001 to 005 applied twice, exit 0 | 10 runs, exit 0 (backend agent) | Pass |
| DB-2 | Yes | Script 006 applied twice | exit 0, exit 0 (coordinator) | Pass |
| DB-3 | Yes | Every user that is not deleted has `PasswordEncrypted` | 570 converted from their legacy password, 1 default, 0 NULL | Pass |
| DB-4 | Yes | `dbo.fn_PasswordMatches` agrees with the legacy `dbo.DecryptUserPassword` | 570 of 570 agree; 0 wrong passwords accepted | Pass |
| DB-5 | Yes | Menu seed is re-runnable | 45 rows (8 SuperAdmin, 22 Admin, 15 Donor); second run changed 0 | Pass |
| DB-6 | Yes | List plans checked on 100,000 rows (backend 0.28) | Only `SET STATISTICS IO` on the real 571 rows (index seeks, 2 to 6 reads); no 100,000-row seed | **N/A (waived by the owner 2026-11-16)** |

## End to end (`e2e-phase0.ps1`, 52 cases)

| Run | Result |
|---|---|
| Direct, http://localhost:5086, after script 006 (coordinator) | **52 / 52 Pass**, cleanup left 0 rows |
| Through the gateway, http://localhost:5080/donor (backend agent, **before** script 006; case D0-07 then checked the old menu shape) | 52 / 52 Pass. Not re-run after 006: the change is in the database only, and the direct run covers it |

The cases cover sign-in (wrong password, unknown e-mail, deactivated account, expired licence), the organisation chooser, the role switch (held roles only), the session, change password (a wrong current password is refused), forgot and reset password (neutral answer, single use, expiry, weak password), the sign-up flow (new account, a role in the body is ignored, an existing account must give its password, already a member, closed organisation, weak password), anonymous refusal and cleanup.

## Browser (owner)

| Id | Case | Status |
|---|---|---|
| UI-1 | Sign in as an Admin of one organisation: menu and organisation in the header | Pass (headless Chrome 2026-11-16: Admin of Dev Test Org, menu and organisation box) |
| UI-2 | Sign in as an Admin of several organisations: the chooser, then the menu | N/A (owner delegated the click-through 2026-11-16; covered through the API by e2e-phase0, re-run 52/52 through the gateway) |
| UI-3 | Sign in as a Donor; switch Admin ↔ Donor | N/A (as UI-2) |
| UI-4 | Forgot password, then reset with the link from the API log (mail is off) | N/A (as UI-2; the reset page loads in headless Chrome) |
| UI-5 | Public sign-up (new e-mail, and an existing account) | N/A (as UI-2; the sign-up page loads in headless Chrome) |
| UI-6 | Change password; sign out | N/A (as UI-2; the change-password page loads in headless Chrome) |
| UI-7 | Every menu entry not built yet shows "Coming Soon" | Pass (headless Chrome 2026-11-16: a menu path not built shows Coming Soon) |

Development note: every licence in `optionccom_ed` has expired (latest `DMSEndDate` 2025-04-30). A real account can only sign in once its organisation has a current `DMSStartDate`/`DMSEndDate`.

## Coverage check (skill section 11)

| Check | Result |
|---|---|
| Endpoints | Every legacy sign-in, password, chooser, role-switch and registration action of `LoginController`, `AuthenticationController` and `DMS_LogInController` in scope has a new endpoint, or is Dropped in `PHASE.md` 1.1 (mobileapp-user, chmsedv-auth, AuthorizeEVUser, donor-auth, get-user-accessinfo, SetSessionStorage). The dashboard calls are phase 7 |
| Procedures | `dbo.UserAuthentication`, `dbo.IsNonOptionCUser`, `Donor.GetUserRoleAndAccess`, `dbo.SelectAdminRoleInMultipleOrganization`, `dbo.UserPasswordUpdation`, `Donor.DonorRegister`, `Donor.GetMenuList` are replaced by the `Donor.usp_*` procedures of scripts 004 to 006. The legacy procedures are not called and not changed |
| Pages | sign-in, chooser, forgot, reset, sign-up, change password, role switch, sign-out, menu with Coming Soon. The legacy `DonorRegsiter` static form is Dropped (dead) |
| Fields and validation | Password rule from the legacy `change-password.js` (8 to 50 characters, upper, lower, digit, one of `!@#$%&`), now enforced by the server validators as well. E-mail and names at most 50 (`dbo.UserDetails` varchar(50)) in the API (`AuthenticationLimits`) and in the sign-in, password and sign-up forms |
| Messages | From `DonorMessages` (Title Case), shown unchanged |
| Permissions | Role and licence re-checked on the server (`usp_Authentication_GetAccess`); role switch only to held roles; anonymous refused (unit and e2e) |
| Side effects | Mail off (logged as "would send"). Chat purge not reproduced. Licence switch-off replaced by a read-time check. `LastLoginDate` and `JoinedDate` written |

## Defects found during verification

- The menu shape of script 005 did not match the shared app (kind 0/1 and accessRight 2, which the app reads as Read Only). Fixed by script 006; the e2e case D0-07 was updated.

## Result

Required automated, database and end-to-end cases pass. Still open: DB-6 (the 100,000-row plan check) and the owner's browser cases UI-1 to UI-7.
