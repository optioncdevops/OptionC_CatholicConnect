# Phase 0 - summary (status at 2026-11-09)

**State: Testing.** Built and proven end to end on the API and the database; **not Closed**: the access filter has no guarded controller to prove it on yet, and nobody has clicked through the app in a browser.

## Result

The Acutis portal can sign in. An Acutis administrator account (a row of `dbo.UserAccount` with the Acutis flag, no diocese) signs in through `POST /parish-acutis/api/v1/Authentication/SignIn`, receives a JWT (shared key, claims UserId, UserName, Email, FirstName, LastName, RoleId) and the menu of its role (9 entries for the Acutis Admin role), can read its session and change its own password. Every refusal that could reveal an account answers with one message. The `parish-acutis` app signs in against the API (`appConfig.authApi`), shows the menu from the API, and each page not built yet shows "Coming Soon" with its menu title.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 3 + 1 go-live | `019_dbo_Role_Acutis.sql`, `020_ParishAcutis_ModuleFeature.sql`, `021_ParishAcutis_Authentication.sql`, `1.GoLiveScript/002_ParishAcutis_FirstAdministrator.sql` |
| Tables | 2 new, 1 column added | `ParishAcutis.ModuleFeature` (9 rows), `ParishAcutis.ModuleRight` (7 rows); `dbo.UserAccount.HasAcutisPortalAccess` |
| Seed rows | 5 roles | `dbo.Role` 36 to 40 (role type 4, constraint extended) |
| Procedures | 3 | `usp_Authentication_GetUser`, `usp_ModuleRight_GetAccess`, `usp_Authentication_ChangePassword` |
| Endpoints | 3 | `Authentication/SignIn`, `GetSession`, `ChangePassword` |
| Backend tests | 76 new | Application 29, API 47 (the Swagger-docs test included) |
| End-to-end cases | 27 | all pass, direct and through the gateway |
| Frontend | 4 files changed | `app.config.ts`, `nav.ts`, `placeholder/routes.tsx`, `ComingSoonPage.tsx`; `npm run check` passes (41 tests) |

## Commands and results (2026-11-09)

| Command | Result |
|---|---|
| `sqlcmd -C -I -b -i 019/020/021` (twice) | exit 0 both times; first attempt without `-I` failed (T-1 in TEST.md) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx --no-build` | all projects pass (1,252 tests in total; Diocese counts unchanged) |
| `npm run check` in `Source/Frontend/parish-acutis` | pass: 41 tests, build ok |
| `e2e-phase0.ps1` | 27 / 27 PASS direct (5081) and through the gateway (5080) |
| plan check on 100,000 rolled-back accounts | e-mail look-up is an index seek, id look-up a clustered seek (TEST.md DB-3) |

## Differences from the plan

- The database is shared with the Diocese service; instead of a separate Acutis user table the Acutis users are rows of `dbo.UserAccount` with a flag (decision D-A1, a default taken).
- The legacy role ids 1 to 5 were not reused (they collide with Bishop and others); new ids 36 to 40 with role type 4 (D-A2).
- The role switch of the shared app is not used (an Acutis account has one role); the API therefore returns a one-item role list so the shared frontend code needs no change.
- Unit tests were written by a helper agent from the Diocese tests and then verified by the full solution run; their content was not re-read line by line by the author of the production code.

## Legacy defects fixed / not reproduced

Anonymous API (all actions now need a token except sign-in); reversible and returned passwords; the anonymous change of any user's password (E4 `ActionId` 1); different sign-in messages for unknown user, wrong password and inactive account; JWT with role "0", no user id and a key the API never validated; the encrypted token sent as bearer; session objects frozen at load in localStorage; sign-out removing the wrong keys; the roles with no menu rights silently signing in to an empty menu (they now get headers only and the User Rights page of phase 5 grants rights); dashboard "Go to homepage" link to a non-existent route.

## Not done / deferred

- Browser click-through (cases UI-1 to UI-8 are `Not Run`; the owner runs them).
- The end-to-end proof of the access filter (API-28): closed in phase 1 (`UserController`, `e2e-phase1.ps1` API-3.1 to 3.9, Pass).
- Lockout / rate limit on sign-in (API-29): not implemented; the legacy had none.
- Forgot / reset password, the sign-in-as hand-off, EDV and SSO integrations: Deferred (phase 7).
- The audit log tables: the audit database is unreachable with the committed default; the API starts with a warning and logs to console and file.

## Open items

1. Owner confirmation of the defaults D-A1 to D-C5 (`Doc/Migration/ParishAcutis/README.md` section 3).
2. Sign-in lockout policy.
3. The gateway upstream (`https://localhost:5081`) and the `http` launch profile in `CLAUDE.md` disagree (T-3).
4. The development administrator `acutis.admin@dev.catholicconnect.local` (account 9) exists in the development database with a password chosen for the test and not written in any file: set a password of your own (`New-PasswordHash.ps1` + `UPDATE dbo.UserAccount SET PasswordHash`) or delete the row.

## Next phase

Phase 1, user administration and profile: the first guarded controller (`UserController` with `[FeatureAccess(ParishAcutisFeature.UserDetails)]`), which also closes API-28.
