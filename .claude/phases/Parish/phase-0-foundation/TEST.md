# Phase 0 - test plan and results

## 1. Scope and environment

Items 0.1 to 0.9 of `Doc/Migration/ParishPortal/MAPPING.md`. Run on 2026-11-11 against the development database `optionccom_parish`, the Parish API (port 5084, `http` profile for the direct run, `https` profile behind the gateway) and the gateway (port 5080). The browser click-through was **not** run (the owner does it; cases UI-1 to UI-7 are `Not Run`).

| Item | Value |
|---|---|
| Database scripts | 053, 054, 055 |
| Commands | `dotnet build CatholicConnect.slnx --no-incremental`, `dotnet test CatholicConnect.slnx --no-build`, `dotnet format CatholicConnect.slnx --verify-no-changes --severity info --no-restore`, `npm run check` (in the six apps), `Source/Tests/E2E/Parish/phase-0-foundation/e2e-phase0.ps1` |
| Secrets | none in this file; the script reads the database login from the Parish API user-secrets and generates its own passwords |

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| `CatholicConnect.Parish.Application.Tests` | `dotnet test` | **29 passed**, 0 failed |
| `CatholicConnect.Parish.API.Tests` | `dotnet test` | **32 passed**, 0 failed (includes the Swagger documentation check of every controller and action) |
| Whole solution | `dotnet build CatholicConnect.slnx --no-incremental` | **0 errors, 0 warnings** |
| Whole solution | `dotnet test CatholicConnect.slnx --no-build` | every project passed: Unified 600 (with the new `ParishId` claim assertions), Core 230, Gateway 85, Diocese API 126, Diocese Application 137, ParishAcutis API 715, ParishAcutis Application 299, Parish API 32, Parish Application 29, DPCommon 2, EDCommon 2, Event API 1, EventAcutis API 1, Donor API 1 |
| Whole solution | `dotnet format --verify-no-changes --severity info` | findings only in files this phase did not touch (`ParishAcutis/.../DioceseRepository.cs` IDE0001, `Core.Tests/PagedQueryDTOValidatorTests.cs` IDE0002, two xUnit2032 infos in `BaseControllerTests.cs`): reported in `PHASES.md` |
| `parish` app | `npm run check` | typecheck, ESLint (0 warnings), **47 tests in 13 files**, production build: pass (after `npm install`, the font packages were missing locally) |
| `diocese`, `parish-acutis`, `event-acutis`, `event`, `donor` | `npm run check` | pass: 90 / 42 / 42 / 42 / 42 tests; the four shared files of the parish-name change are byte-identical in the six apps, except `AppLayout.tsx`, which `event`, `event-acutis` and `donor` keep in their un-branded version (the recorded deviation) with the same one-line change |

What the unit tests cover: sign-in (unknown e-mail, wrong password, disabled, locked, success with the roles and the menu, the token issued for the account's role with the parish), session (user, roles, menu; refused when missing, disabled, locked, or without a user), role switch (held role, role not held, no user, failure), access check (Read/Write allows writes, Read Only allows reads only, Deny and no right refuse, no user, repository failure), change password (wrong current, success, no user, failure), controller one-line delegation with the right HTTP verb and status, validators (every rule and message), token generator (claims including `ParishId`, issuer, audience, expiry, missing key), access filter (verb to read or write, refusal, action attribute wins over the controller one).

## 3. Cases

`Required` = must pass before the phase closes. Results are from this session.

### Database

| Id | Req | Case | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 053 to 055 apply | `sqlcmd -C -I -b -i` each script | exit 0 | exit 0, all three | Pass |
| DB-2 | Yes | Scripts are re-runnable | apply the three scripts a second time | exit 0, no duplicate rows | exit 0; 106 features, 72 active pages, 445 default rights (89 per role for 1, 6, 7, 11, 12; 3 Read Only for 11 and 12), 3 procedures, counts unchanged | Pass |
| DB-3 | Yes | Rights procedure: default row, Read Only, no default, role not held, other parish, parish row that denies, parish row that grants | `e2e-phase0.ps1` E0-27 to E0-33 (`EXEC Parish.usp_ModuleRight_GetAccess`) | 1, 2, 0, 0, 0, 0, 2 | as expected | Pass |
| DB-4 | No | Plan check at 100,000 rows | - | - | not run: phase 0 has no list procedure; the sign-in look-up is one seek on `UX_UserDetails_Email` (the same shape the Diocese phase 0 checked), the menu is at most the 110 feature rows with two seeks per row on `UX_ModuleRight_ParishId_RoleId_FeatureId`; the first list procedure of phase 1 carries the volume check | Not Run |
| DB-5 | Yes | Diocese and ParishAcutis procedures unaffected | their tests | pass | Diocese 126 + 137, ParishAcutis 715 + 299 pass; a parish-only account is not found by the Diocese sign-in (`HasDiocesePortalAccess = 0`) | Pass (unit) |

### API (`e2e-phase0.ps1`, 37 cases, run twice: direct on 5084 and through the gateway on 5080, both 37 / 37)

| Id | Req | Case | Expected | Actual (both runs) | Status |
|---|---|---|---|---|---|
| E0-01 | Yes | GetSession without a token | 401 | 401 | Pass |
| E0-02 | Yes | Sign-in, unknown e-mail | 401 "Invalid Email Or Password." | as expected | Pass |
| E0-03 | Yes | Sign-in, wrong password: the same answer | 401, same message | identical | Pass |
| E0-04 | Yes | Sign-in, invalid body | 400 with field errors | 400, 2 errors | Pass |
| E0-05 | Yes | Sign-in, the parish administrator (no portal flag, `AdminUserId`) | 200, token, the parish, role 1, menu with `/families` | 200 "Signed In Successfully.", 72 pages | Pass |
| E0-06 | Yes | No password in the answer | none | none | Pass |
| E0-07 | Yes | Menu leaves out inactive features (extended 2026-11-14: the modules dropped by P51 / P65, script 096; since 2026-11-17 these rows are deleted, script 120) | no `/accounts`, `/priests`, `/giving`, none of `/mass-requests`, `/buildings-rooms`, `/assets`, `/facility-requests`, `/maintenance`, `/budget`, `/mass-request-report`, no Facility Management group | as expected (re-run 2026-11-14: 37 / 37; re-run 2026-11-17 after script 120: 37 / 37) | Pass |
| E0-08 | Yes | Token claims | ParishId, DioceseId, RoleId 1 | as expected | Pass |
| E0-09 | Yes | GetSession with the token | 200, same parish | as expected | Pass |
| E0-10 | Yes | Sign-in, staff with the portal flag and a second role | 200, role 7, two roles | as expected | Pass |
| E0-11 | Yes | Sign-in, account without the portal flag | 401, same message | as expected | Pass |
| E0-12 | Yes | Disabled account, right password | 403 "Your Account Is Disabled. Contact Your Administrator." | as expected | Pass |
| E0-13 | Yes | Locked account, right password | 403 "Your Account Is Locked. Contact Your Administrator." | as expected | Pass |
| E0-14 | Yes | Member role (no default right, P5) | 200, no page in the menu | 200, 0 pages | Pass |
| E0-15 | Yes | A diocese account (no parish) | 401, same message | as expected | Pass |
| E0-16 | Yes | Switch to a held role (12) | 200, role 12, new token with RoleId 12, Programs Read Only | as expected, "Role Changed Successfully." | Pass |
| E0-17 | Yes | Switch to a role not held (1) | 403 "You Do Not Hold This Role." | as expected | Pass |
| E0-18 | Yes | Switch role, invalid body | 400 | 400 | Pass |
| E0-19 | Yes | Switch role without a token | 401 | 401 | Pass |
| E0-20 | Yes | Change password, wrong current password | 422 "The Current Password Is Incorrect." | as expected | Pass |
| E0-21 | Yes | Weak new password | 400 | 400 | Pass |
| E0-22 | Yes | Confirmation differs | 400 | 400 | Pass |
| E0-23 | Yes | Change password without a token | 401 | 401 | Pass |
| E0-24 | Yes | Change password | 200 "Password Changed Successfully." | as expected | Pass |
| E0-25 | Yes | Old password refused, new accepted | 401 then 200 | as expected | Pass |
| E0-26 | Yes | The stored password is not the clear text | 0 | 0 | Pass |
| E0-27 to E0-33 | Yes | Rights procedure (see DB-3) | 1, 2, 0, 0, 0, 0, 2 | as expected | Pass |
| E0-34 | Yes | The menu follows a parish row at once (no caching) | no `/families`, still `/members` | as expected | Pass |
| E0-35 | Yes | A disabled account with a still valid token | access 0, GetSession 401 | as expected | Pass |
| E0-36 | Yes | A deleted parish | sign-in 401, session 401 | as expected | Pass |
| E0-37 | Yes | Cleanup | 0 rows left | 0 | Pass |

### Frontend (for the owner; the pages were not clicked through by an agent)

| Id | Req | Case | Steps | Expected | Status |
|---|---|---|---|---|---|
| UI-1 | Yes | Sign-in page against the API | gateway on 5080, Parish API on 5084 (`https` profile), `npm run dev` in `Source/Frontend/parish`; sign in with a parish administrator | the dashboard opens; the Organization box shows the parish name; the sidebar shows the Parish menu with its sections and groups | Not Run |
| UI-2 | Yes | Wrong password | sign in with a wrong password | the API message "Invalid Email Or Password." on the form, no sign-out | Not Run |
| UI-3 | Yes | Locked / disabled account | sign in with such an account | the API's 403 message shown | Not Run |
| UI-4 | Yes | Menu entries | click any menu entry | a "Coming Soon" page titled with the menu entry; the browser URL is the seeded route | Not Run |
| UI-5 | Yes | Role switch | an account with two roles: pick the other role in the account menu | the sidebar changes to the other role's menu (Programs, Budget, Forums Read Only for 11 / 12 are still listed) and stays after a reload | Not Run |
| UI-6 | Yes | Sign out and the guard | Sign Out, then open `/families` by URL | redirected to `/login`, back to the page after signing in | Not Run |
| UI-7 | No | A member account (no default right) | sign in with a member account | only the dashboard; no menu entry | Not Run |

## 4. Coverage check (skill section 11)

1. **Endpoints.** The legacy sign-in and session endpoints (`UserAuthentication/AuthenticateAsync`, `GetRoleBaseMenu`, `UserRights/GetAccessRights`, `Profile/ChangeUserPasswordById` ActionId 0) have rows 0.1 to 0.5; `CHMSAutoLogin`, `SendResetEmail`, `CheckMailLink`, the hand-overs and `ErrorLog` have Deferred or Dropped rows (0.10 to 0.16). The administration, dashboard and profile endpoints of Inventory A belong to phases 1 and 13 (rows 1.1 to 1.4, 13.1).
2. **Procedures.** `[Parish].[UserAuthentication]`, `[dbo].[FetchRoleBaseMenus]`, `[Parish].[FetchAccessRights]`, `[Parish].[UpdatePassword]` -> the three new procedures; `[Parish].[CheckValidUserEmail]`, `[GetUserMailContent]` -> Deferred (0.10).
3. **Pages and routes.** `/` (sign-in), `*` (no access), `change-password`, `admin-landing-page`, `auto-login`, `chms`, `signout` have rows; every menu route of `0_menu.md` is a seeded `RoutePath` with a "Coming Soon" page or an inactive feature (P8, P9).
4. **Fields and validations.** Sign-in: e-mail required, valid, at most 255; password required, at most 40 (the legacy form: 100 / 40, no server rule). Change password: current required, new 8 to 40 with the legacy pattern (lower, upper, digit, special), confirmation equal. Role switch: role id above 0.
5. **Grids and filters.** None in phase 0.
6. **Messages.** "Invalid Email Or Password.", "Signed In Successfully.", "Your Account Is Locked. Contact Your Administrator.", "Your Account Is Disabled. Contact Your Administrator.", "You Do Not Hold This Role.", "Role Changed Successfully.", "The Current Password Is Incorrect.", "Password Changed Successfully." and the validator texts (`ParishMessages`); the legacy "Password Changed Successfully" and the status-text toasts are covered; the legacy's distinct unknown-e-mail text is dropped on purpose (enumeration).
7. **Permissions.** Read/Write, Read Only and Deny are checked by the filter tests and by the procedure cases E0-27 to E0-35; the first guarded controller (phase 1) runs them end to end.
8. **Side effects.** No mail, no file, no trigger in phase 0; the legacy `UserDetails` triggers (EDV / SSO) are not reproduced (D4).
9. **Quality.** Build 0 / 0, tests pass, no private method in the service projects, XML comments on every member, no `inheritdoc`, Title Case messages, `npm run check` in the six apps.
10. **Docs.** `MAPPING.md` section 0, `PHASES.md`, this folder, the Parish and Platform notes (backend, database, frontend), `Doc/Backend/README.md`, `Source/Database/2.Script/README.md`.

## 5. Defects found

- First e2e run answered 500 on every sign-in: the API had been started with `--no-build` before the `UserSecretsId` was added, so the committed `localhost` connection string was used. Fixed by rebuilding; the note in `backend.md` section 5 records the symptom.
- Script 053 first added an index that `013` / `033` already provide; removed before applying.

## 6. Result

Database, API (direct and through the gateway) and frontend checks pass. The phase stays `Testing` until the owner runs UI-1 to UI-6.
