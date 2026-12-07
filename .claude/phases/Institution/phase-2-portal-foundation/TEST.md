# Phase IN2 - test plan and results

## Scope and environment

The Institution service and portal foundation (items of `PHASE.md`): the ninth service `Institution` (port 5089, gateway `/institution`), scripts 715 to 723, the Admin invitation, revoke and replace from the owner portals (DPCommon), and the `institution` app (port 5189). No database is reachable from the build session: every database, API and browser case is **Not Run** until the owner applies 619 to 723 in number order and runs the scripts named here.

## Automated tests (commands, counts)

| Command | Result (2026-12-02) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (artifacts in the scratch folder) | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` | Institution API 71, Institution Application 55, DPCommon 1055, Unified 875, Diocese API 3128, Parish API 5815 (one run showed 1 failure under parallel load; passed 5815 / 5815 on a rerun with no change), Congregation API 181 / Application 110, every other project passed. Failing: Gateway.Tests 16 (`GatewaySettingsFilesTests`: the test cannot find `src/Gateway` from the scratch artifacts folder: the 12 already failing on dev plus the 4 cases of the new `EveryEnvironment_RoutesInstitutionToPort5089`; the four gateway files were checked by hand: nine services, `institution` on 5089) and Core.Tests 4 (`MapApiHomeSetup_OutsideDevelopmentAndStaging_MapsNothing`, already failing on dev) |
| `npm run check` in `diocese`, `parish`, `congregation`, `institution` | typecheck, ESLint (0 warnings), build: pass |
| Shared files of `institution` against `parish` (F-15) | 208 compared, 0 differ |
| Host started without a database (Development) | `/swagger/docs.json` = `["Institution"]`, 11 endpoints listed; anonymous `GET Menu/GetMenu` 401 |
| Security review (security-reviewer agent) | 2 fail (medium), 5 check: fixed 1, 2 (sign-in needs a live link, flag cleared; revoke / replace Admin), 4 (equal sign-in work), 5 (10-minute choice token); 3 (forgot-password timing) and 6 (X-Forwarded-For rate-limit key: a deployment check) reported; 7 (service note) done with the notes |
| `Source/Tests/Database/Institution/phase-2-portal-foundation/db-test-715-723-portal.sql` | Not Run (scripts not applied) |

## Cases

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| D1 | Yes | Database | Scripts 715 to 723 apply twice, in order, after 714 | `sqlcmd -C -I -b -i` each, twice | no error, no duplicate seed rows | | Not Run | |
| D2 | Yes | Database | Accounts, links, menu, rights, sign-in, tokens, profile, invitation, revoke, replace, logins off on close / delete | `db-test-715-723-portal.sql` | every line PASS (49 checks), nothing left (rolled back) | | Not Run | |
| A1 | Yes | API | Create an institution with an Admin (Diocese portal): account + InstitutionUser + set-password token; an existing account gets access, no second account (IN19) | e2e (to write) / Swagger | as stated | | Not Run | |
| A2 | Yes | API | Set Password with the token, then Sign In: one institution goes straight in; two institutions answer the choice token (10 minutes) and SelectInstitution | e2e / Swagger | as stated | | Not Run | |
| A3 | Yes | API | Choice token refused on every call but GetInstitutions / SelectInstitution (401 "Choose Your Institution First."); another institution's id 403 | e2e | as stated | | Not Run | |
| A4 | Yes | API | Staff role sees My Profile and Change Password only (menu); Admin sees all | e2e | as stated | | Not Run | |
| A5 | Yes | API | Close the institution: its logins stop at once (401), reopen does not switch them back (IN21) | e2e | as stated | | Not Run | |
| A6 | Yes | API | Revoke and replace the Admin from the Diocese, Parish and Congregation portals | e2e | 200; old login refused; new invitation | | Not Run | |
| A7 | Yes | API | CFR launch with entityType institution and entityId | needs the CFR side (IN13, other developer) | | | Blocked | |
| S1 | Yes | Security | Anonymous 401, rate limit 429 on the four public actions, no password / token in any answer or log | unit tests; review | pass | pass (unit) | Pass (unit) | test runs above |
| M1 | Yes | Browser | `institution` app: Sign In, Choose Your Institution, Set Password link, Forgot Password, My Profile, Change Password, menu by role, header shows the institution name, no switcher | owner | as `PHASE.md` | | Not Run | |
