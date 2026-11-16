# Phase 8 - test plan and results

## 1. Scope and environment

- Items 8.1, 8.2, 8.3 to 8.9 and 8.11 of `PHASE.md` (mass schedule, liturgy calendar, the worship planner: services, templates, settings, schedule items, teams and roles, rehearsals; song library; daily readings). 8.10 (mass requests) is Dropped by the owner (P51), 8.12 (18 unused endpoints) Dropped.
- Database `optionccom_parish` on the development server; the connection string from the Parish API user-secrets (`ConnectionStrings:ConnString`), never written to a file. Scripts 088 to 091, each applied twice with `sqlcmd -C -I -b`.
- Parish API on 5084 (`http` profile for direct runs, `https` profile behind the gateway), gateway on 5080 (`/parish`). Every API and gateway process was stopped after the runs (no listener left on 5084, 5080, 7084).
- Frontend: the `parish` app for the modules; all six apps for the shared change of step B (`toInputTime` / `toApiTime` in `dateFormat.ts` with tests in `dateFormat.test.ts`); `npm run check` from an upper-case `D:\` working directory, never in parallel with a .NET build.

## 2. Automated tests

| Command | Result (2026-11-13) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (after each step) |
| `dotnet test CatholicConnect.slnx --no-build` | every project passes; 7,267 tests (Parish API 3,293, Parish Application 1,495; the phase added 763 API and 436 Application tests to the 2,530 / 1,059 of phase 7: step A +133 / +64, steps B and C +135 / +72, step D +495 / +300) |
| `npm run check` in `parish` (after step D) | tsc, ESLint with zero warnings, Vitest 21 files / 86 tests, build: pass |
| `npm run check` in `parish-acutis`, `event-acutis`, `event`, `donor` (16 files / 53 tests each) and `diocese` (21 / 101), step B shared change | pass in each; the shared `dateFormat` files byte-identical in the six apps |

New test classes: `Controllers/{DailyReading,Song}/*`, `Controllers/{MassSchedule,LiturgyCalendar}/*`, `Controllers/WorshipPlanner/*` with their fakes; `Validators/{WorshipContent,MassSchedule,WorshipPlanner}/*`; `Security/{WorshipContent,MassSchedule,WorshipPlanner}AccessTests.cs` (the worship planner one runs the real `FeatureAccessFilter` on all 40 endpoints); `Services/{DailyReading,Song,MassSchedule,LiturgyCalendar,WorshipPlanner}/*ServiceTests.cs` with their fakes.

## 3. Cases

### Database (row checks in the scratchpad check files, each inside a rolled-back transaction; nothing left after each)

| Id | Required | Script | Case | Result | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | 088 | `check_088.sql`: the ActionIds of `usp_DailyReading_Manage` and `usp_Song_Manage` with their refusals (the title per parish, a category of another parish) | all PASS | Pass |
| DB-2 | Yes | 089 | `check_089.sql`: P1 the places (duplicates, another parish), S1 to S5 the schedules (the daily, weekly, monthly, feast and special rules, the days of a type, the date, a place of another parish, a language, the mission parish and another parish as the church, update and delete, the churches with their counts) | all PASS | Pass |
| DB-3 | Yes | 090 | `check_090.sql`: only the live readings in the range | PASS | Pass |
| DB-4 | Yes | 091 | `check_091.sql`: W1 the settings save twice and read; W2 the services (-99 the title, -98 the date and start, another parish 0, the template flag and `TemplatedAt`); W3 the roles per parish; W4 the teams (scope, -5 a user of another parish, -6 a role of another parish, the update refused in the wrong scope); W5 the items (-99 the order, -5 a team of another scope, -7 a song of another parish, another parish 0); W6 the rehearsals and the in-use guards of an item, team, role and song (-4 each); W7 the clone (1 team, 2 members, 2 items Active, 1 song, the rehearsal moved 28 days and Not Started; -98; remove the template twice); W8 the deletes and the role freed only after its last live team | all PASS after one fix of the role in-use check (it counted teams of deleted services) | Pass |
| DB-5 | Yes | 088 to 091 | volume checks on 100,000 rolled-back rows, figures in each script header: songs page 1 3 + 30 + 551 reads (1,202 before the link left the indexes); readings page 1 3 + 30 + 577; the mass churches of 1,000 mission parishes 31 + 398, one church 3 + 346 + 202; a 42-day liturgy range 142; worship services page 1 3 + 30 + 250, templates 109 + 30 + 109 | within the budget | Pass |
| DB-6 | Yes | 088 to 091 | static checks: no `SELECT *`, cursor, `NOLOCK` or dynamic SQL; every object in `Parish` except the shared `dbo.Language`; no object created in another service's schema (a 090 draft index on the Acutis table was removed); every multi-table write in a transaction | none found | Pass |

### API (each script run direct on 5084 and through the gateway on 5080)

| Script | Cases | Covers | Direct | Gateway |
|---|---|---|---|---|
| `e2e-phase8-readings-songs.ps1` | 6 | rights, the readings and the title rule per parish, the songs with the inline category, the link rule, deletes, cleanup | 6 / 6 | 6 / 6 |
| `e2e-phase8-mass-liturgy.ps1` | 8 | rights, the places, the schedule types with their days, dates, places and duplicates, the mission parish and another parish as the church, the reads and an update, the deletes with a place in use, the liturgy calendar range and its 62-day limit, cleanup | 8 / 8 | 8 / 8 |
| `e2e-phase8-worship-planner.ps1` | 10 | rights by feature (92, 89, 60), the default times and the roles, the services with the title and start rules and the template flag, the parish and service teams with their members and scope, the items with songs and the rehearsals, the in-use guards of an item, team, role and song, the copy of a template, the deletes, cleanup | 10 / 10 | 10 / 10 |

### Browser (owner)

| Id | Required | Case | Status |
|---|---|---|---|
| UI-1 | Yes | Daily Readings and Song Library: list, filter, add, edit, delete; the inline Add Category | Not Run |
| UI-2 | Yes | Mass Schedule: the churches, View, Edit with the places card, add a weekly and a feast schedule with times, edit, delete | Not Run |
| UI-3 | Yes | Liturgy Calendar: month change, a reading opens its texts | Not Run |
| UI-4 | Yes | Worship Services: add with Apply Default Times, the Teams And Roles tab (a team with members), Schedules (an item with songs), Rehearsals; Use As A Template; Copy; delete | Not Run |
| UI-5 | Yes | Templates (Use For Worship, Edit, Remove), Settings And Preferences, Teams And Roles (the parish teams and the roles) | Not Run |

## 4. Coverage check (legacy against the new cases)

| Legacy | New | Case |
|---|---|---|
| `DailyReading/*` (4) | `DailyReading/*` (5) | E8A, DB-1 |
| `SongLibrary/*` (5) | `Song/*` (7) | E8A, DB-1, E8D-07 (the song in use) |
| `MassSchedule/*` (10, anonymous) | `MassSchedule/*` (10, feature 57) | E8B-01 to E8B-06, DB-2 |
| `LiturgyCalendar/GetLiturgyCalendarDetailsForCalendarView` | `LiturgyCalendar/GetLiturgyCalendar` | E8C-07, DB-3 |
| `WorkshipService/GetWorkshipServiceAsync`, `SaveWorkshipServiceAsync` (save and clone), `DeleteWorkshipServiceAsync` | `WorshipService/*` (7) | E8D-04, E8D-08, E8D-09, DB-4 W2, W7 |
| `WorkshipService/GetWorshipTemplatesByParishId`, `DeleteTemplateDetails` | `WorshipTemplate/*` (2) | E8D-04, E8D-08 |
| `WorkshipService/GetWorshipSettingsByParishId`, `SaveWorshipSettings` | `WorshipSetting/*` (2), `WorshipService/GetWorshipServiceOptions` | E8D-03, DB-4 W1 |
| `WorkshipServiceItem/*` (4) | `WorshipServiceItem/*` (6) | E8D-06, E8D-07, DB-4 W5 |
| `TeamsAndRoles/*` (11 called; `GetTeamsandRolesDetailsByIdAsync` not called by the app) | `WorshipTeam/*`, `WorshipServiceTeam/*` (7 each), `WorshipRole/*` (3) | E8D-03, E8D-05, E8D-07, E8D-09, DB-4 W3, W4 |
| `Rehearsal/*` (4) | `Rehearsal/*` (6) | E8D-06, E8D-09, DB-4 W6 |
| `MassRequest/*` (7) | not migrated (P51) | - |

Every legacy page of the phase has a `MAPPING.md` row with a final state (Tested or Dropped).

## 5. Defects found

- 088: the song list read 1,202 pages because the 1,000-character link was in both song indexes; fixed in the script before the volume check passed.
- 090: a draft index on `ParishAcutis.LiturgyReading` (another schema; the table already had `UX_LiturgyReading_LiturgyDate`); removed.
- 091: the role in-use check counted teams of deleted services; fixed before `check_091` passed.
- No defect found by the step D unit tests or the e2e runs.

## 6. Result

Every Required automated, database and API case passes. The owner's browser cases UI-1 to UI-5 are Not Run, so the phase is in `Testing`, not `Closed`.