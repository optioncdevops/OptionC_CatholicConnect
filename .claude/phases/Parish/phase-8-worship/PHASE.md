# Phase 8 - Worship and scheduling

State: Testing (started 2026-11-13; built and tested 2026-11-13, the owner's browser check open) | Depends on: phase 0 (rights), phase 2 (mission parishes), phase 3 (families, members), phase 6 (`Parish.Notification`, the Registrations page), phase 1 (`Parish.SongCategory`) | Legacy pages: `mass-schedule`, `view-mass-schedule`, `add-mass-schedule-details`, `liturgy-calender`, `planning-setup`, `add-service`, `worship-templates`, `worship-settings`, `element`, `team-and-roles`, `add-team-and-roles*`, `view-rehersal`, `song-library`, `add-song-library`, `mass-requests`, `add-mass-request`, `daily-reading`, `add-daily-reading` | New objects: about 16 tables, 10 procedures, 80 endpoints, 8 modules (planned)

This file is the plan. The legacy behaviour is in `Doc/Migration/ParishPortal/Inventory/D_ministries_worship.md` part II; the defaults P46 to P48 and P50 are recorded (P49 withdrawn: the owner dropped Mass Requests, P51) in `Doc/Migration/ParishPortal/README.md` (questions 30 to 34). Owner instruction 2026-11-13: keep going without blocking; questions are collected for the owner.

## 1. Scope (items)

| Item | Legacy | New | Step | State |
|---|---|---|---|---|
| 8.11 | Daily Reading `daily-reading`, `add-daily-reading` (`DailyReading/*`) | `/daily-readings`, `/add-daily-reading`, `/edit-daily-reading` -> `DailyReading/*` | A | Tested |
| 8.9 | Song Library `song-library`, `add-song-library` (`SongLibrary/*`) | `/song-library`, `/add-song`, `/edit-song` -> `Song/*` (categories from `Parish.SongCategory`) | A | Tested |
| 8.1 | Mass Schedule (`MassSchedule/*`, anonymous) | `/mass-schedule`, `/view-mass-schedule`, `/edit-mass-schedule`, `/add-mass-schedule-entry`, `/edit-mass-schedule-entry` -> `MassSchedule/*` (the places in the same controller) | B | Tested |
| 8.2 | Liturgy Calendar `liturgy-calender` (read only) | `/liturgy-calendar` -> `LiturgyCalendar/GetLiturgyCalendar` | C | Tested |
| 8.3 | Worship Services `planning-setup`, `add-service` (clone, use as template) | `/worship-services`, `/add-worship-service`, `/edit-worship-service` -> `WorshipService/*` | D | Tested |
| 8.4 | Templates `worship-templates` | `/worship-templates` -> `WorshipService/GetTemplates` | D | Tested |
| 8.5 | Settings `worship-settings` | `/worship-settings` -> `WorshipSetting/*` | D | Tested |
| 8.6 | Schedule items `element/:serviceId` | the Schedule tab of a service -> `WorshipServiceItem/*` | D | Tested |
| 8.7 | Teams and Roles | `/teams-roles` and the Teams tab of a service -> `WorshipTeam/*`, `WorshipRole/*` | D | Tested |
| 8.8 | Rehearsal `view-rehersal/:serviceId` | the Rehearsals tab of a service -> `Rehearsal/*` | D | Tested |
| 8.10 | Mass Requests (and the approval dialogs of New Registrations, item 6.3) | not migrated | - | Dropped (owner decision 2026-11-13, P51) |
| 8.12 | 18 unused worship and ministry endpoints | - | - | Dropped |

## 2. Design

### Step A - daily readings and songs (script 088)
`Parish.DailyReading` (title unique per parish among the live rows, DR-1 fixed; the date, book, verse, reference, content) and `Parish.Song` (title unique per parish, category from the Data Acquisition `Parish.SongCategory`, link (http or https), lyrics); `usp_DailyReading_Manage` and `usp_Song_Manage` (1 insert, 2 update, 3 delete, 4 get, 5 paged list, 6 options for songs). A song used by a worship schedule item cannot be deleted (checked once step D exists). Controllers `DailyReadingController` (63) and `SongController` (61).

### Step B - mass schedule (script 089)
`dbo.Language` (shared lookup, the 8 legacy ids), `Parish.MassType` (5) and `Parish.MassDay` (10) seeded with their legacy ids; `Parish.MassPlace` (name unique per parish), `Parish.MassSchedule` (the parish or one of its mission parishes, the type, the date and the description of a feast or special service), `Parish.MassScheduleDay`, `Parish.MassScheduleTime` (`time` column, place and language keys, a note); the days and times as table types, replaced in one transaction; the legacy duplicate rules (one daily schedule; no day shared by two weekly or monthly schedules; one feast or special schedule per date) per type (MS-2 fixed); the scope is the signed-in parish and its mission parishes (P47; the legacy took any parish id from the URL, MS-1). `MassScheduleController` (57; built with the places in the same controller, `SaveMassPlace` and `DeleteMassPlace`, rather than a separate `MassPlaceController`).

### Step C - liturgy calendar (script 090)
`Parish.usp_LiturgyCalendar_Get`: the readings of `ParishAcutis.LiturgyReading` between two dates (at most 62 days), read only (P46: the Acutis portal owns them; the saints of the legacy feed come from another database and are deferred). `LiturgyCalendarController` (58); the page uses the shared `MonthCalendar`.

### Step D - the worship planner (script 091)
Built as designed, with two defaults recorded on the way: P52 (a title unique per parish and no two services of a parish at the same date and start; the legacy date rule across every parish is not reproduced) and P53 (the copy moves the rehearsal dates with the service date and resets the statuses). The teams use two controllers on one base (`WorshipTeam`, feature 60, the parish teams; `WorshipServiceTeam`, feature 92, the teams of a service). 
`Parish.WorshipService` (title unique per parish, date, start and end times, place, the schedule memo, `IsTemplate`; P50: a template is a flagged service, "use for worship" clones it), `Parish.WorshipSetting` (one row per parish, the twelve default times; P48: they prefill a new service and a new rehearsal), `Parish.WorshipRole` (unique per parish, T-1 fixed), `Parish.WorshipTeam` (a parish-level team or a team of one service, name unique in its scope) and `Parish.WorshipTeamMember` (a user of the parish, a worship role, active or not), `Parish.WorshipServiceItem` (order number unique in the service, duration, team of the service, led by, status) and `Parish.WorshipServiceItemSong`, `Parish.Rehearsal` (a schedule item of the service, date, status, description). The clone copies the items, songs, teams and members and rehearsals in one transaction. Controllers on features 92 (services and their tabs), 93 (templates), 89 (settings), 60 (teams and roles).

### Step E - mass requests: dropped
Owner decision 2026-11-13 (P51): Mass Requests are not needed, nor the Mass Request tab of New Registrations (6.3). The design below is kept for the record only.

`Parish.MassRequest` (requested by a family member, a member for himself, or a visitor; the parish or a mission parish; dedicated to, intention, e-mail, mobile, first and second choice dates, additional information; status 1 Requested / 2 Approved / 3 Rejected; the amount and the paid date set only on an approval (MR-3); the reason of a rejection; the decider and the time). P49: a role with Read/Write on Mass Requests (62) sees and manages every request of the parish and its mission parishes; a Read Only role (a parishioner) sees and makes only its own; edit and delete only while Requested, on the server (MR-1); the decision with the amount is on the Mass Requests tab of `/registrations` (feature 3, item 6.3); the requester is notified in the app (mail deferred, MR-4).

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Anonymous controllers (mass schedule, daily reading, liturgy, teams and roles) | the menu right on every action, the parish from the token |
| Duplicate checks across all parishes (daily reading title, worship role, service title and date) | per parish |
| Comma lists re-inserted in `WHILE` loops (mass days and times, team members, item songs) | table-valued parameters, one transaction |
| Time stored as browser locale text (MS-3) | `time` columns |
| Clone without a transaction | one transaction |
| Unpaged lists | server paging, search and sort |

## 4. Work breakdown

- [x] Step A: script 088, backend, tests, e2e, frontend, notes (2026-11-13: 088 applied twice, plan checked (the song indexes narrowed); 12 endpoints over two controllers; +133 API and +64 Application tests; e2e 6 / 6 direct and through the gateway; `modules/daily-readings`, `modules/songs`; MAPPING 8.9, 8.11 Tested)
- [x] Step B: script 089, backend, tests, e2e, frontend, notes (2026-11-13: 089 applied twice, `check_089` passed, plan checked; `MassScheduleController` 10 actions (the places in the same controller, not a separate `MassPlace` one); tests with step C +135 API and +72 Application; e2e E8B-01 to E8B-06 and E8B-99 direct and through the gateway; `modules/mass-schedule` with five routes; the shared `toInputTime` / `toApiTime` in all six apps)
- [x] Step C: script 090, backend, tests, e2e, frontend, notes (2026-11-13: 090 applied, plan 142 reads; `LiturgyCalendarController` 1 action, at most 62 days; e2e E8C-07 both ways; `modules/liturgy-calendar` over the shared `MonthCalendar`)
- [x] Step D: script 091, backend, tests, e2e, frontend, notes (2026-11-13: 091 applied twice, `check_091` W1 to W8 PASS, plan checked; 7 controllers, 33 action names, 40 endpoints; +495 API and +300 Application tests; e2e 10 / 10 direct and through the gateway; `modules/worship-planner`; MAPPING 8.3 to 8.8 Tested; defaults P52, P53)
- [-] Step E: dropped (owner decision 2026-11-13, P51)
- [x] `TEST.md`, `SUMMARY.md` (2026-11-13)

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/SKILL.md` section 6: every item with a final MAPPING state; scripts applied twice with plan checks on 100,000 rows; build 0 / 0 and every test passing with tests for each new controller, action, service and validator; `npm run check` in every app touched; the e2e cases passing direct and through the gateway; `TEST.md`, `SUMMARY.md`, `LOG.md`, `PHASES.md`, `MAPPING.md`, the notes in both places and `Doc/` updated; no secret in any file.
