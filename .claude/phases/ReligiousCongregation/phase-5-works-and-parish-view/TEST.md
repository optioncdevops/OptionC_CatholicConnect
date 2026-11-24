# Phase RC5 - tests

## Scope and environment

Database `optionccom_parish` (development), the Diocese API (localhost:5083) and the Parish API (localhost:5084), each with its own Development settings, run from the worktree `D:\Nelson\Official\wt-rc5`; apps `diocese` and `parish`. Test data is fictional, created and removed by the scripts. Run on 2026-11-20. The sqlcmd variables were set in the environment of each run only (nothing written, nothing printed).

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors | Pass |
| `dotnet test CatholicConnect.slnx` | 16,804 passed | 16,965 passed, 0 failed (DPCommon 423 -> 466, Diocese API 2,527 -> 2,620, Parish API 4,410 -> 4,435; others unchanged) | Pass |
| `db-test-330-work-parish-view.sql` | - | 48 / 48 assertions, the two unknown-ActionId cases, 22 printed lists and profiles as expected; run twice (the second after script 336, same rows); 0 rows left | Pass |
| `db-plan-330-work-parish-view.sql` (10 dioceses, 1,000 presences, 100,000 works, 210,000 assignments, 10,000 houses, 5,000 parish links, 1,000 institutions) | - | see T14 | Pass |
| `e2e-rc5.ps1` (Diocese 5083 + Parish 5084) | - | 21 / 21, 0 rows left | Pass |
| `e2e-rc4.ps1`, `e2e-rc1.ps1`, `e2e-rc2.ps1`, `e2e-rc3.ps1` (regression) | 29, 44, 26, 15 | 29 / 29, 44 / 44, 26 / 26, 15 / 15 (three expectations updated: rc4 T2c kind 2 now 422 "The Selected Place Is Not Valid For This Congregation." for an unknown work; rc1 T4b and rc2 T4b the presence-in-use text now names works) | Pass |
| `npm run check` in `diocese` and `parish` | - | tsc, ESLint 0 warnings, build (Vite chunk-size notice only) | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 330 to 336 applied twice; 11 work types; the foreign key trusted; feature 113 and its rights (same rows as 100) | no error | exit 0 on every run | Pass | LOG; db L1 to L4 |
| T2 | Yes | Work | Insert (located in a parish; as a parish institution: the parish set from the institution); duplicate name -99; parish / institution of another diocese -5; institution of another parish -5; type -6; dates -7; presence of the other type or diocese 0 | as designed | as expected | Pass | db W1 to W14; e2e T1b, T1c, T1f |
| T3 | Yes | Work | Update (other type 0, other diocese 0, duplicate -99), get (names, institution, head), list (filters, sort, other type / diocese empty), options (types, works of every congregation of the diocese) | as designed | as expected | Pass | db U1 to U4, G1 to G3, WL1, WL2, WO1; e2e T1a, T1d, T1e |
| T4 | Yes | Work | Delete refused -4 / 409 with a current kind 2 assignment, allowed with ended ones; history still names the work | as designed | as expected | Pass | db D1 to D7; e2e T2e |
| T5 | Yes | Assignment | Kind 2: accepted for a work of another congregation of the diocese (any type); another diocese / unknown work / a column of another kind -5; a house role -6; get and list names; update; target options of kind 2 | as designed | as expected | Pass | db K1 to K9, AO1, AL1; e2e T2a to T2d |
| T6 | Yes | Presence | Delete refused with a work only (-4 / 409, the works text), allowed after the work is deleted; `WorkCount` | as designed | as expected | Pass | db P1 to P4; e2e T3a, T3b |
| T7 | Yes | Parish view | Congregations of a parish: link (open only; Serves In), house, work; counts here; type filter, search, sort; another diocese empty | as designed | as expected | Pass | db V1 to V4; e2e T4a, T4b |
| T8 | Yes | Parish view | Religious serving: kind 4 to the parish, kind 3 to its institutions, kind 2 to works in the parish; ended and other-diocese rows not shown; status Current / Ending Soon / Overdue; sort, search, type | as designed | as expected | Pass | db V5 to V7; e2e T4c, T4e |
| T9 | Yes | Parish view | Profile of a related congregation with its houses and works in the parish; not related or other diocese: no row / 404 | as designed | as expected | Pass | db V8 to V10; e2e T4d |
| T10 | Yes | Security | Diocese: anonymous 401, no right on 72 403, Read Only reads and cannot write; MVC discovery, real filter and AuthenticationService over the 20 derived controllers. Parish: anonymous 401, no right on 113 403, Read Only 200; real filter checks feature 113 | as designed | as expected | Pass | e2e T5a, T5b; `CongregationAccessTests`, `ParishCongregationAccessTests` |
| T11 | Yes | Frontend | `npm run check` in `diocese` and `parish` | pass | pass | Pass | command |
| T12 | Yes | Unit | Every new service outcome, validator rule, controller action, registration; the removed kind 2 refusal | covered | DPCommon +43, Diocese API +93, Parish API +25 | Pass | test projects |
| T13 | Yes | Regression | e2e RC1 to RC4 | pass | pass | Pass | runs |
| T14 | Yes | Performance | Work list, get, options, guards; kind 2 options and insert; assignment list with the place sort; Parish view 1 to 3 at volume | seeks | see the table below | Pass | db-plan |
| T15 | Yes | Docs | Notes in both places, script README, module README | updated | updated | Pass | diff |
| T16 | No | Browser | Owner click-through: Works tab on both menus (dialog, filters, delete refusal), Congregation Work in the assignment dialog, Profile Works count; the Parish page (both tabs, View dialog) with Admin, Read Only and no right | as designed | - | Not Run | owner |

### T14 plan check (`db-plan-330-work-parish-view.sql`)

| Call | Logical reads | Plan |
|---|---|---|
| Q1 work list of a presence (100 works) | Work 4 + 30 (page), Assignment 50 (head, 10 seeks), Parish 30, type 20 | seeks |
| Q2 the same, type filter, sort parish | as Q1 | seeks |
| Q3 work get | Work 3, Assignment 5, PK seeks | seeks |
| Q4 work options, search | Presence 2 (diocese seek), Work 353 (100 seeks on `UX_CongregationWork_PresenceId_Name`), Congregation 300 | seeks; grows with the presences of the diocese |
| Q5 assignment target options kind 2 | as Q4 | seeks |
| Q6 work delete refusal | Assignment 5 (`IX_CongregationAssignment_WorkId`) | seek |
| Q7 assignment list v3, place sort (210 rows) | Assignment 999 + 630, ReligiousPerson 652, Work 300 and Parish 300 (per-row name seeks) | seeks |
| Q8 assignment insert kind 2 | Work 3, Presence 3, Assignment 16 | seeks |
| Q9 Parish view 1 (v1, script 334) | Assignment 894, Member 276, the related set 2 + 2 + 2; name step: `dbo.CongregationPresence` clustered scan 11 | one scan of every presence of the system |
| Q10 Parish view 2 (v1) | serving set as Q9; name step: `Parish.Institution` clustered scan 35, `dbo.Congregation` scan 5, presence index scan 4 | scans of the whole tables |
| Q9 / Q10 / Q11 with v2 (script 336) | the same seeks; names by PK seeks (Congregation 300, Presence 300, Parish 300, Work 300, Institution 30) | seeks only, 185 to 317 ms |
| Q12 Parish view 3 | 2 to 7 per table | seeks |
| Q13 presence delete v5 | House 3 (the first guard answers) | seek |

## Coverage check

Every endpoint of PHASE.md 2.3 has e2e cases and controller tests (both types for the Diocese routes); every procedure action has database cases; the changed actions of the presence and assignment procedures have database and e2e cases.

Self-review (`legacy-migration/references/gates.md` section 11):
1. Endpoints: 12 Diocese routes (6 x 2) and 3 Parish routes = PHASE.md 2.3; RC11 held (MVC discovery over 20 derived controllers).
2. Procedures: `DefaultNumber` in C#, unknown ActionId throws; no applied script edited (the plan-check fix is the new script 336; the presence and assignment changes are new versions 332 and 333 built from the live definitions).
3. Pages and routes: Works in `DETAIL_TABS` (between Away & Abroad and Parishes, the design order); `parish` route `/religious-congregations` from menu feature 113.
4. Fields and validations: FluentValidation for the work form (name, type, identifiers, dates, website, lengths) and the queries (presence, type, search); the zod schema mirrors them.
5. Grids: every list paged, sorted and searched in SQL; the parish, institution and work selects search on the server (20 rows).
6. Messages: 10 new Title Case messages and 9 log texts in the DPCommon catalogs; one message removed (kind 2 refusal), one changed (presence in use names works); the frontend shows the API message unchanged.
7. Permissions: features 71 / 72 per derived controller; Parish feature 113 (read only actions); Deny, Read Only, no user tested at unit level and end to end.
8. Side effects: none beyond the guards (work delete, presence delete).
9. Quality: build 0 warnings; XML comments on every member, no `inheritdoc`; controller actions one return line; try/catch only in the services; names in `Params` / `StoredProcedure`; no inline SQL; `BaseController` untouched; no shared `src/app` file of the six-app set changed (the `parish` router is app-specific).
10. Docs: notes in both places (Diocese, Parish, Platform), `2.Script/README.md`, the module README. No secret in a changed file.

## Defects found

- Script 334 (Parish view v1) scanned `Parish.Institution`, `dbo.Congregation` and `dbo.CongregationPresence` in its name steps at volume: fixed by script 336 (v2).
- db-test: a first run stopped on its own case G3 (the "no row" answer of a get has one column; captured into the 25-column table); fixed in the test.
- e2e: the first Diocese API start failed because the Parish API build held a DPCommon file (two `dotnet run` builds at once); restarted with `--no-build`.

## Result

Pass: T1 to T15 (every Required case). T16 (owner click-through) is Not Run and is the only open case.
