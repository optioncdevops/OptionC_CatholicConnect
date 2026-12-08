# Phase 7 - test plan and results

## 1. Scope and environment

- Items 7.1, 7.2, 7.4, 7.6 to 7.10 of `PHASE.md` (councils, associations, communities, base communities, programs, activities (with the calendar until 2026-12-08, when the owner removed it; every activity is on the Parish Calendar), minutes of meeting, the Groups page); 7.3 (commissions) and 7.5 (the association process tracking) are dropped (P39, P40).
- Database `optionccom_parish` on the development server; the connection string from the Parish API user-secrets (`ConnectionStrings:ConnString`), never written to a file. Scripts 083 to 087, each applied twice with `sqlcmd -C -I -b`.
- Parish API on 5084 (`http` profile for direct runs, `https` profile behind the gateway), gateway on 5080 (`/parish`). Every API and gateway process was stopped after the runs (no listener left on 5084, 5080, 7084).
- The meeting attachments are written to `Meetings/Attachments` under `ApplicationFilePath:Doc_BasePath`; the folder was empty after every run.
- Frontend: the `parish` app for the modules; all six apps for the shared change of step D (`toInputDateTime` in `dateFormat.ts` with `dateFormat.test.ts`); `npm run check` from an upper-case `D:\` working directory.

## 2. Automated tests

| Command | Result (2026-11-13) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (after each step) |
| `dotnet test CatholicConnect.slnx --no-build` | every project passes; 6,068 tests (Parish API 2,530, Parish Application 1,059; the phase added 748 API and 162 Application tests to the 1,782 / 897 of phase 6: step A +167 / +30, B +116 / +45, C +197 / +23, D +202 / +49, E +66 / +15) |
| `npm run check` in `parish` (after step E) | tsc, ESLint with zero warnings, Vitest 21 files / 84 tests, build: pass |
| `npm run check` in `parish-acutis`, `diocese`, `event-acutis`, `event`, `donor` (step D shared change) | pass in each; `parish-acutis` failed once with vitest worker start-up timeouts while the .NET build ran in parallel (its tests passing), and passed when run alone (16 files, 51 tests); `dateFormat.ts` and `dateFormat.test.ts` byte-identical in the six apps |

New test classes: `Controllers/Ministry/*`, `Controllers/{BaseCommunity,ParishProgram}/*`, `Controllers/Activity/*`, `Controllers/Meeting/*`, `Controllers/MyMinistry/*` with their fakes; `Validators/{Ministry,BaseCommunity,ParishProgram,Activity,Meeting,MyMinistry}/*`; `Security/{Ministry,BaseCommunity,Activity,Meeting,MyMinistry}AccessTests` (every action of every controller against the real `FeatureAccessFilter`: Read Only reads, writes refused, another feature refused, no user 401); `Services/{Ministry,BaseCommunity,ParishProgram,Activity,Meeting,MyMinistry}/*ServiceTests` (every refusal map, the files of the meeting attachments); `dateFormat.test.ts` in the six apps.

## 3. Cases

### Database (row checks in the scratchpad check files, each inside a rolled-back transaction; nothing left after each)

| Id | Required | Script | Case | Result | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | 083 | `check_083.sql`: the ActionIds of `Parish.usp_Ministry_Manage` and `Parish.usp_MinistryMember_Manage` with their refusals | all PASS after two faults of the check script itself (LOG: a reserved alias, the pastor fixture) | Pass |
| DB-2 | Yes | 084 | `check_084.sql`: the ActionIds of `Parish.usp_BaseCommunity_Manage` and `Parish.usp_ParishProgram_Manage`, and version 2 of the family and transfer procedures | 7 groups PASS after three faults of the check script itself (LOG) | Pass |
| DB-3 | Yes | 085 | `check_085.sql`: the ActionIds of `Parish.usp_Activity_Manage` with their refusals and the calendar (ActionId 7, the calendar, removed by script 853 on 2026-12-08) | 6 groups PASS after one fault of the check script itself (LOG: datetime literals without seconds) | Pass |
| DB-4 | Yes | 086 | `check_086.sql`: M1 insert (-99, -2 an Exit member responsible, -4, another kind 0, another parish 0), M2 update replacing the action items, M3 attachments (the sixth -3, remove returning the file name), M4 the reads, M5 the inactive council (-7 on update, attach, delete) | all PASS | Pass |
| DB-5 | Yes | 087 | `check_087.sql`: Y1 the cards (an inactive membership and a deleted ministry left out, the pastor's two, nobody's none, another parish none), Y2 to Y5 the detail, the pages and the meeting only for a member, Y6 the attachment file only through the right ministry and meeting, Y7 an unknown action 50001 | all PASS | Pass |
| DB-6 | Yes | 083 to 087 | volume checks on 100,000 rolled-back rows, figures in each script header: councils page 1 3 + 90 + 590 reads; base communities page 1 3 + 38 + 502, members of a community of 20,000 465 + 257 + 150; activities page 1 3 + 50 + 708, one calendar month 20; meetings page 1 3 + 40 + 30 + 577 (after re-keying `IX_Meeting_List`, which first sorted the whole ministry: 1,081); the Groups cards 709 + 503, its pages 3 + 20 + 709 and 3 + 503 | as stated | Pass |
| DB-7 | Yes | 083 to 087 | static checks: no `SELECT *`, cursor, `NOLOCK` or dynamic SQL; every object in `Parish`; every multi-table write in a transaction | none found | Pass |

### API (each script run direct on 5084 and through the gateway on 5080)

| Script | Cases | Covers | Direct | Gateway |
|---|---|---|---|---|
| `e2e-phase7-ministries.ps1` | 9 | rights by kind, the ministries, options and person search, members, lists, the inactive rule, deletes, cleanup | 9 / 9 | 9 / 9 |
| `e2e-phase7-basecommunity-programs.ps1` | 8 | the communities, the president among the heads, the families and server-paged members, the delete refused while a family belongs to it, the presidency cleared, the programs, cleanup | 8 / 8 | 8 / 8 |
| `phase-3-people/e2e-phase3.ps1` (regression of the re-created family procedures) | 41 | the families and members of phase 3 | 41 / 41 | not run |
| `e2e-phase7-activities.ps1` | 8 (9 until 2026-12-08: E7C-07, the calendar by range, kind and parish, was removed with `GetActivityCalendar` and the delete case E7C-08 became E7C-07) | rights by the parent page, church activities and their rules, a council's, a base community's and a program's activities, the inactive parent read only, deletes, cleanup | 9 / 9; 8 / 8 on 2026-12-08 against the new build (one earlier cold-start run failed E7C-04 once, not reproduced in three further runs) | 9 / 9 (not re-run after 2026-12-08) |
| `e2e-phase7-meetings.ps1` | 9 | rights by the ministry page, the meeting rules, update with action items and the reads, PDF attachments (type by signature, 3 MB, five per meeting, download, parish scope), removal, the inactive ministry read only, deletes, cleanup through the API | 9 / 9 (after a fault of the script's own setup, LOG) | 9 / 9 |
| `e2e-phase7-my-ministries.ps1` | 8 | rights (Groups Read Only for role 10, no Council right), the cards by membership, the detail, the paged activities and meetings, a meeting and its attachment only for a member, cleanup | 8 / 8 (after a fault of the script's own setup, LOG) | 8 / 8 |

### Browser (owner)

| Id | Required | Case | Status |
|---|---|---|---|
| UI-1 | Yes | Councils, Associations, Communities: list, add, edit, delete, the members card with the person search, the inactive ministry read only | Not Run |
| UI-2 | Yes | Base Community: list, form, families card, members card (paged), the president select; the family form's Base Community select | Not Run |
| UI-3 | Yes | Programs: list, add, edit, delete | Not Run |
| UI-4 | Yes | Activities: Church Activities (the calendar of this page was removed on 2026-12-08, owner request; the activities show on the Parish Calendar); the Activities item of each ministry, base community and program list; the form with Headed By | Not Run |
| UI-5 | Yes | Meetings: the Meetings item of the council, association and community lists, add with action items and PDF files, edit, download and delete an attachment, print, delete; an inactive ministry read only | Not Run |
| UI-6 | Yes | Groups (signed in as a parishioner who is a member): the cards, View, the detail grids, a meeting and its attachment; Edit shown only with the write right | Not Run |

## 4. Coverage check (legacy against the new cases)

| Legacy | New | Case |
|---|---|---|
| `council`, `add-council-members`, `CouncilManagement/*` | `Council/*`, `/councils` | E7A, UI-1 |
| `groups-association`, `GroupsAndAssociation/*` (without the process tracking) | `Association/*`, `/associations` | E7A, UI-1 |
| `communities`, `ParishMinistries/*Community*` | `Community/*`, `/communities` | E7A, UI-1 |
| Commissions, association process tracking | dropped (P39, P40) | - |
| `basic-ecclesial-community`, `BasicEcclesialCommunity/*` | `BaseCommunity/*`, `/base-communities`, the family form select | E7B, E3 regression, UI-2 |
| `parish-programs`, `ParishPrograms/*` | `ParishProgram/*`, `/programs` | E7B, UI-3 |
| `parish-activities` (calendar and grid), `add-parish-activities`, `Activities/*` | `Activity/*` and the five parent controllers, `/activities`, `/parent-activities`, `/add-activity`, `/edit-activity` | E7C, UI-4 |
| `mom-details`, `add-mom-details`, `view-mom-details`, `MinutesOfMeeting/*` (with `PrintReport`) | `{Council,Association,Community}Meeting/*`, `/ministry-meetings`, `/add-meeting`, `/edit-meeting`, `/print-meeting` | E7D, UI-5 |
| `minitries-groups`, `View-Ministries-Group-Details`, `DioceseMinistries/GetParishMemberMinistrieDetails`, `GetMinistriesDetails` | `MyMinistry/*`, `/ministry-groups`, `/ministry-group`, `/ministry-group-meeting` | E7E, UI-6 |
| The 18 unused worship and ministry endpoints of Inventory D section 3 | dropped (not called by the parish app) | - |

## 5. Defects found

- Script 084 first draft: `IX_Family_BaseCommunityId` filtered on `BaseCommunityId IS NOT NULL` could not serve the correlated family counts (150 reads per row); re-created filtered on `IsDeleted = 0`.
- Script 086 first draft: `IX_Meeting_List` lacked the `Id DESC` tie-breaker of the ORDER BY, so page 1 sorted the whole ministry (1,081 reads); re-keyed (3 reads).
- `MeetingBaseDTOValidator`: the `.When` of the end rule also silenced "End Date And Time Is Required." when the start was missing too (found by the test agent); fixed with `ApplyConditionTo.CurrentValidator`.
- The check and e2e scripts had faults of their own (reserved aliases, datetime literals, a gender value, a missing organiser row), each logged and fixed; none was a fault of the code under test.

## 6. Result

Every Required automated, database and API case passes. The browser cases UI-1 to UI-6 are the owner's (Not Run). Phase 7 is in `Testing`.
