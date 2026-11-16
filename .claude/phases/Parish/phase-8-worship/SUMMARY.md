# Phase 8 - summary

## Result

Phase 8 (worship and scheduling: daily readings, song library, mass schedule, liturgy calendar, the worship planner) is built and tested against the development database, direct and through the gateway, in four steps (A to D). Mass Requests (step E, item 8.10 and the Mass Request tab of New Registrations, 6.3) were dropped by the owner (P51). State: `Testing` (the owner's browser check is open).

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 4 | `088_Parish_DailyReadingSong.sql`, `089_Parish_MassSchedule.sql`, `090_Parish_LiturgyCalendar.sql`, `091_Parish_WorshipPlanner.sql` |
| Tables | 17 | `Parish.DailyReading`, `Parish.Song` (A); `dbo.Language`, `Parish.MassType`, `Parish.MassDay`, `Parish.MassPlace`, `Parish.MassSchedule`, `Parish.MassScheduleDay`, `Parish.MassScheduleTime` (B); `Parish.WorshipSetting`, `Parish.WorshipService`, `Parish.WorshipRole`, `Parish.WorshipTeam`, `Parish.WorshipTeamMember`, `Parish.WorshipServiceItem`, `Parish.WorshipServiceItemSong`, `Parish.Rehearsal` (D) |
| Table types | 4 | `Parish.MassScheduleDayType`, `Parish.MassScheduleTimeType`, `Parish.WorshipTeamMemberType`, `Parish.WorshipItemSongType` |
| Procedures | 11 new, 1 redefined | `usp_DailyReading_Manage` (1 to 5), `usp_Song_Manage` (1 to 7; redefined in 091 so a song in use cannot be deleted), `usp_MassSchedule_Manage` (1 to 7), `usp_MassPlace_Manage` (1 to 5), `usp_LiturgyCalendar_Get`, `usp_WorshipSetting_Manage` (1 to 2), `usp_WorshipService_Manage` (1 to 7), `usp_WorshipServiceItem_Manage` (1 to 6), `usp_Rehearsal_Manage` (1 to 6), `usp_WorshipTeam_Manage` (1 to 7), `usp_WorshipRole_Manage` (1 to 5) |
| Endpoints | 63 | DailyReading 5, Song 7 (A); MassSchedule 10 (B); LiturgyCalendar 1 (C); WorshipService 7, WorshipTemplate 2, WorshipSetting 2, WorshipServiceItem 6, Rehearsal 6, WorshipTeam 7, WorshipServiceTeam 7, WorshipRole 3 (D); 56 action names |
| Unit tests | +763 API, +436 Application | Parish 3,293 + 1,495; solution 7,267 |
| E2E | 24 cases in 3 scripts | readings and songs 6, mass schedule and liturgy 8, worship planner 10 |
| Frontend | 5 modules, 1 shared change | `modules/daily-readings`, `modules/songs`, `modules/mass-schedule`, `modules/liturgy-calendar`, `modules/worship-planner`; `toInputTime` / `toApiTime` in the six apps; `PENDING_PATHS` from 41 to 33 |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings after every step.
- `dotnet test CatholicConnect.slnx --no-build`: every project passes, 7,267 tests.
- Scripts 088 to 091 applied twice each; `check_088` to `check_091` all PASS (rolled back); the volume checks in the script headers.
- The three e2e scripts pass direct and through the gateway (`TEST.md` section 3).
- `npm run check`: `parish` (21 files, 86 tests) after step D; the six apps after the shared change of step B; zero lint warnings.

## Differences from the plan

- Step E (mass requests) dropped by the owner (P51); the plan's "8 modules, 80 endpoints" became 5 modules and 63 endpoints.
- The mass schedule places are actions of `MassScheduleController` (`SaveMassPlace`, `DeleteMassPlace`), not a separate `MassPlaceController`.
- The worship planner is one frontend module (`modules/worship-planner`), because the team pages serve both the parish teams and the teams of a service (F-1); the teams use two controllers on one base, one per menu right (60 and 92).
- New defaults P52 (service duplicates per parish) and P53 (the copy moves the rehearsals and resets the statuses). P48 is applied as two buttons (Apply Default Times, Apply Special Day Times) rather than an automatic fill, so a typed time is never overwritten.
- The rehearsals gained start and end times so the rehearsal defaults of P48 have somewhere to go.

## Legacy defects fixed / not reproduced

- Anonymous controllers (mass schedule, daily reading, liturgy, teams and roles) and any parish id from the URL (MS-1): every action needs the menu right, the parish and the user are the token's.
- Duplicate checks across every parish (the daily reading title DR-1, the worship role T-1, the service title and date): per parish.
- Comma lists re-inserted in `WHILE` loops (mass days and times, team members, item songs): table-valued parameters, one transaction.
- Times stored as browser locale text (MS-3): `time` columns.
- The clone without a transaction: one transaction.
- The worship settings that nothing read: they now prefill the service and rehearsal times (P48).
- "Letters only" item and rehearsal titles ("Psalm 23" refused): any text up to 100 characters.
- A place, item, team, role or song deleted while in use: refused with 409.
- The templates page handler that navigated to a facility route: not reproduced.

## Not done / deferred

- Mass Requests and the approval dialogs on New Registrations (P51).
- The saints of the day on the liturgy calendar (another database, P46).

## Open items

- README questions 30 to 37 (defaults P46 to P48, P50, P52, P53; question 35 on hiding the menu entries of the dropped modules).
- The owner's browser click-through (`TEST.md` UI-1 to UI-5).

## Next phase

Phase 9 (communication: connect cards, alerts, newsletters, announcements, pastor's message, blogs, forums), from Inventory E and `MAPPING.md` section 9.