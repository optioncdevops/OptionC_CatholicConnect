# Phase 0 - test plan and results

## 1. Scope and environment

Items 0.1 to 0.10 of `Doc/Migration/ParishAcutis/MAPPING.md`. Run on 2026-11-09 against the development database `optionccom_parish`, the ParishAcutis API (port 5081, `http` profile for the direct run, `https` profile behind the gateway) and the gateway (port 5080). The browser click-through was **not** run (the owner does it; cases UI-1 to UI-8 are `Not Run`).

| Item | Value |
|---|---|
| Database scripts | 019, 020, 021, go-live 002 |
| Commands | `dotnet build CatholicConnect.slnx --no-incremental`, `dotnet test CatholicConnect.slnx --no-build`, `npm run check` (in `Source/Frontend/parish-acutis`), `Source/Tests/E2E/ParishAcutis/phase-0-foundation/e2e-phase0.ps1` |
| Secrets | none in this file; the script reads the administrator e-mail and password and the database login from environment variables |

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| `CatholicConnect.ParishAcutis.Application.Tests` | `dotnet test` | **29 passed**, 0 failed |
| `CatholicConnect.ParishAcutis.API.Tests` | `dotnet test` | **47 passed**, 0 failed (includes the Swagger documentation check of every controller and action) |
| Whole solution | `dotnet build CatholicConnect.slnx --no-incremental` | **0 errors, 0 warnings** |
| Whole solution | `dotnet test CatholicConnect.slnx --no-build` | every project passed: Unified 600, Core 226, Gateway 85, Diocese API 125, Diocese Application 132, ParishAcutis API 47, ParishAcutis Application 29, DPCommon 2, EDCommon 2, Parish API 1, Event API 1, EventAcutis API 1, Donor API 1 (the Diocese counts are unchanged, so the new shared-table scripts did not break the Diocese service) |
| `parish-acutis` app | `npm run check` | typecheck, ESLint (0 warnings), **41 tests in 12 files**, production build: all pass |

What the unit tests cover (so a reader can judge the gap): sign-in (unknown e-mail, wrong password, account without hash, disabled, locked, success with one role and the menu, token issued for the account's role), session (user, one role, menu; refused when missing, disabled, locked, or without a user), access check (Read/Write allows writes, Read Only allows reads only, Deny and no right refuse, no user, repository failure), change password (wrong current, success stores a hash, rows 0, no user, failure), controller one-line delegation with the right HTTP verb and status, validators (every rule and message), token generator (claims, no diocese claim, issuer, audience, expiry, missing key), access filter.

## 3. Cases

`Required` = must pass before the phase closes. Results are from this session.

### Database

| Id | Req | Case | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 019 to 021 apply | `sqlcmd -C -I -b -i` each script | exit 0 | exit 0, all three | Pass |
| DB-2 | Yes | Scripts are re-runnable | apply the three scripts a second time | exit 0, no duplicate rows | exit 0; 5 roles of type 4, 9 features, 7 rights, 3 procedures (counts unchanged) | Pass |
| DB-3 | Yes | Authentication procedures use index seeks at volume | seed 100,000 Acutis-flag and other accounts in a transaction, `SET STATISTICS PROFILE ON`, run `usp_Authentication_GetUser` by e-mail and by id, roll back | seeks, no scan of `dbo.UserAccount` | by e-mail: Index Seek on `UX_UserAccount_Email` then a key look-up (6 logical reads on UserAccount, 2 on Role); by id: Clustered Index Seek; menu: scan of the 9-row `ModuleFeature` plus a seek on `UX_AcutisModuleRight_RoleId_FeatureId`; access check: seek on the rights and a seek on `UserAccount`. On the 9-row table before seeding the optimiser chose a scan of `UserAccount` for the e-mail look-up, which is the cost-based choice for a tiny table. Rolled back: 3 accounts remain | Pass |
| DB-4 | No | Sign-in at 100,000 accounts | seed and roll back | seek, one round trip | not run (the list procedures of phase 1 carry this check; sign-in is one e-mail seek) | Not Run |
| DB-5 | Yes | Diocese procedures unaffected | Diocese tests and `Diocese.usp_Authentication_GetUser` | Diocese tests pass | 125 + 132 Diocese tests pass; the Acutis account (no diocese) is not found by the Diocese procedure because it inner joins `dbo.Diocese` | Pass (unit) |

### API (`e2e-phase0.ps1`, 27 cases, run twice: direct on 5081 and through the gateway on 5080)

| Id | Req | Case | Expected | Actual (both runs) | Status |
|---|---|---|---|---|---|
| API-1 | Yes | Sign-in with a correct password | 200, token, "Signed In Successfully." | as expected | Pass |
| API-2 | Yes | Answer holds user, one role, menu of the Acutis Admin role | role 36, 1 role, 9 menu entries (7 pages + 2 headers) | as expected | Pass |
| API-3 | Yes | No password or hash in the answer | none | none | Pass |
| API-4 | Yes | Wrong password | 401 "Invalid Email Or Password." | as expected | Pass |
| API-5 | Yes | Unknown e-mail identical to wrong password | same status and message | identical | Pass |
| API-6 | Yes | Empty body | 400 | 400 | Pass |
| API-7 | Yes | Invalid e-mail address | 400 | 400 | Pass |
| API-8 | Yes | Role without rights | 200, menu of headers only, no page | 0 pages | Pass |
| API-9 | Yes | Disabled account, correct password | 403 | 403, "Your Account Is Disabled. Contact Your Administrator." | Pass |
| API-10 | Yes | Locked account, correct password | 403 | 403 | Pass |
| API-11 | Yes | Deleted account | 401, same message | as expected | Pass |
| API-12 | Yes | Account without the Acutis flag | 401 | 401 | Pass |
| API-13 | Yes | Disabled account, WRONG password | 401 (not revealed) | 401 | Pass |
| API-14 | Yes | GetSession without a token | 401 | 401 | Pass |
| API-15 | Yes | GetSession with a bad token | 401 | 401 | Pass |
| API-16 | Yes | GetSession with the token | 200, same user and menu | as expected | Pass |
| API-17 | Yes | ChangePassword without a token | 401 | 401 | Pass |
| API-18 | Yes | Confirmation differs | 400 | 400 | Pass |
| API-19 | Yes | Weak new password | 400 | 400 | Pass |
| API-20 | Yes | Wrong current password | 422, "The Current Password Is Incorrect." | as expected | Pass |
| API-21 | Yes | Old password still works after a refused change | 200 | 200 | Pass |
| API-22 | Yes | Correct change | 200, "Password Changed Successfully." | as expected | Pass |
| API-23 | Yes | After the change: old refused, new works | 401 and 200 | 401 and 200 | Pass |
| API-24 | Yes | Original password restored | 200 | 200 | Pass |
| API-25 | Yes | Token has UserId and RoleId, no DioceseId | claims as stated | as expected | Pass |
| API-26 | Yes | Token has no password or hash | none | none | Pass |
| API-27 | No | Swagger document list | 200 | 200 | Pass |
| API-28 | Yes | The access filter refuses a user without the right on a guarded action | 403 on a controller marked `FeatureAccess`; Read Only reads but cannot write; Read/Write can | **Closed in phase 1** with the first guarded controller (`UserController`), `e2e-phase1.ps1` cases API-3.1 to 3.9 (2026-11-09, 73 / 73 PASS, also through the gateway): no token 401; a role without the User Details right 403 on every action; Read Only 200 on the reads and 403 on SaveUser / UpdateUser / DeleteUser (nothing changed in the database); Read/Write 200 and creates and deletes; plus the unit tests `UserAccessTests` (the real filter and service against the real controller attributes) | Pass |
| API-29 | No | Lockout after repeated failures | refused after N failures | not implemented (the legacy has none); open item | Not Run |

### Gateway and browser

| Id | Req | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| GW-1 | Yes | Sign-in through the gateway | same answers as direct | 27 / 27 through `http://localhost:5080/parish-acutis/api/v1`; the **first attempt gave 502** because the API was running on the `http` profile while the gateway's development upstream is `https://localhost:5081`; the API must run with `--launch-profile https` behind the gateway | Pass (after the profile fix) |
| GW-2 | No | CORS preflight from the app origin | allowed | 204 with `Access-Control-Allow-Origin: *` | Pass |
| UI-1 | Yes | Sign in on `http://localhost:5181` with `VITE_DATA_SOURCE=api` | signed in, sidebar shows Dashboard, Administration, Diocese, Parish, User Details, Settings, User Rights, Data Acquisition, Liturgy Calendar | not run (needs a browser) | Not Run |
| UI-2 | Yes | Wrong password | the API message in the form, no sign-out | not run | Not Run |
| UI-3 | Yes | Click each of the six pending pages | "Coming Soon" page titled with the menu entry | not run | Not Run |
| UI-4 | Yes | Reload the page | stays signed in (persisted session) | not run | Not Run |
| UI-5 | Yes | Sign out | back to the sign-in page | not run | Not Run |
| UI-6 | No | Dark mode and a phone-width window | layout works | not run | Not Run |
| UI-7 | Yes | Sign in as a role with no rights | empty sidebar except headers, no error | not run | Not Run |
| UI-8 | Yes | Titles and labels in Title Case | "Sign In", "Welcome Back" | not run | Not Run |

## 4. Coverage check (skill section 11)

| Check | Result |
|---|---|
| 1 Endpoints | Legacy E1 (sign-in), E4 (change password) map to `SignIn`, `ChangePassword`; E2 and E3 (reset mail and link) are Deferred to phase 7; E14 (sign-in-as) is Deferred (D-A7). The session call has no legacy equivalent (the legacy kept the session in localStorage). Every call of group A for this phase has a row or a reason |
| 2 Procedures | `[Acutis].[UserAuthentication]` -> `usp_Authentication_GetUser`; `[acutis].[UpdatePassword]` -> `usp_Authentication_ChangePassword` (change branch only; the anonymous branch is dropped); `[acutis].[CheckValidUserEmail]` and `[acutis].[GetAcutisUserMailContent]` Deferred with the reset flow; the users and rights procedures belong to phases 1 and 5 |
| 3 Pages and routes | login, dashboard, no-access mapped; `/user-profile` moves to phase 1; `/add-user-details`, `/user-details`, `/user-rights` are placeholders until their phases |
| 4 Fields and validations | Sign-in: e-mail required, valid, max 255; password required, max 40 (the legacy login input stopped at 40). Change password: current required; new 8 to 40 characters with upper, lower, digit and a special character; confirmation equal. The legacy create-user regex accepted only `@$!%*?&` while its message said otherwise (A F-1.5); the new rule accepts any non-alphanumeric character. The frontend zod schema of the shared sign-in page mirrors the e-mail and password-length rules |
| 5 Grids and filters | none in this phase |
| 6 Messages | legacy "Username is invalid" / "Password is invalid" replaced by one message; every new text is in `ParishAcutisMessages` in Title Case |
| 7 Permissions | the access filter and the rights tables exist; end-to-end proof of the filter done in phase 1 (API-28 Pass) |
| 8 Side effects | legacy sign-in wrote nothing; the new one writes nothing either (no last-login column: the legacy never wrote it) |
| 9 Quality | build 0 / 0; XML comments on every member; no private methods in the service projects; no `inheritdoc`; CRLF line endings; no suppression |
| 10 Docs | see SUMMARY.md |

## 5. Defects found in this phase

| # | Defect | Found by | State |
|---|---|---|---|
| T-1 | Script 019 failed when applied without `sqlcmd -I` (QUOTED_IDENTIFIER) | first apply | Fixed by running with `-I`; the flag is now written in the scripts README and in the migration README |
| T-2 | New files were written with LF line endings and broke the strict build (IDE0055) | first build | Fixed (CRLF) |
| T-3 | Gateway answered 502 for the ParishAcutis route | gateway check | Not a defect of the code: the gateway upstream is `https://localhost:5081`; `CLAUDE.md` tells to run the services with the `http` profile, which only works for direct calls. Recorded as an open item for the owner (the gateway upstream and the documented profile disagree) |
| T-4 | While writing this file the header of script 021 claimed a plan check that had not been run yet | self-review | Fixed by running the check (DB-3); the header is now true |

## 6. Result

Required cases: all Pass (API-28 closed by phase 1) except the browser cases UI-1 to UI-5, UI-7, UI-8 (owner). Phase 0 therefore stays in state **Testing**, not Closed.

## 7. Re-run of `e2e-phase0.ps1` on the current model (2026-11-12)

The script of the first run was stale after the owner decisions of scripts 050 (passwords stored reversibly encrypted as `PasswordEncrypted`, no hash) and 051 (Acutis users and roles in `ParishAcutis.UserDetails` and `ParishAcutis.Role`, roles 1 to 5, no portal flag). It was brought to the current model (stale expectations only, no product defect): temporary accounts in `ParishAcutis.UserDetails` with `dbo.usp_Password_Encrypt`; a temporary Acutis Admin (role 1) replaces the real administrator, so no password of the system is needed; API-2 and API-25 expect role 1 (was 36); API-12 now proves that an account that exists only in `dbo.UserDetails` (a Diocese or Parish portal account) cannot sign in to the Acutis portal (the flag `HasAcutisPortalAccess` is gone); API-3 and API-26 look for `passwordEncrypted` instead of the PBKDF2 prefix.

| Item | Result |
|---|---|
| Script | `e2e-phase0.ps1`, direct on `http://localhost:5081/api/v1`, development database `optionccom_parish` |
| Date | 2026-11-12 |
| Result | **27 cases, 27 passed, 0 failed** (same ids and intent as before; the count equals SUMMARY.md) |
| Cleanup | no leftover row of the run (accounts ending `@e2e.catholicconnect.local` in `ParishAcutis.UserDetails` and `dbo.UserDetails`: 0) |
| Defects | none (section 5 unchanged) |
