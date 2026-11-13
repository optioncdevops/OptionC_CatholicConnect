# Phase 8 - Worship and scheduling

State: In Progress (started 2026-11-13) | Depends on: phase 0 (rights), phase 2 (mission parishes), phase 3 (families, members), phase 6 (`Parish.Notification`, the Registrations page), phase 1 (`Parish.SongCategory`) | Legacy pages: `mass-schedule`, `view-mass-schedule`, `add-mass-schedule-details`, `liturgy-calender`, `planning-setup`, `add-service`, `worship-templates`, `worship-settings`, `element`, `team-and-roles`, `add-team-and-roles*`, `view-rehersal`, `song-library`, `add-song-library`, `mass-requests`, `add-mass-request`, `daily-reading`, `add-daily-reading` | New objects: about 16 tables, 10 procedures, 80 endpoints, 8 modules (planned)

This file is the plan. The legacy behaviour is in `Doc/Migration/ParishPortal/Inventory/D_ministries_worship.md` part II; the defaults P46 to P50 are recorded in `Doc/Migration/ParishPortal/README.md` (questions 30 to 34). Owner instruction 2026-11-13: keep going without blocking; questions are collected for the owner.

## 1. Scope (items)

| Item | Legacy | New | Step | State |
|---|---|---|---|---|
| 8.11 | Daily Reading `daily-reading`, `add-daily-reading` (`DailyReading/*`) | `/daily-readings`, `/add-daily-reading`, `/edit-daily-reading` -> `DailyReading/*` | A | Analyzed |
| 8.9 | Song Library `song-library`, `add-song-library` (`SongLibrary/*`) | `/song-library`, `/add-song`, `/edit-song` -> `Song/*` (categories from `Parish.SongCategory`) | A | Analyzed |
| 8.1 | Mass Schedule (`MassSchedule/*`, anonymous) | `/mass-schedule`, `/view-mass-schedule`, `/edit-mass-schedule` -> `MassSchedule/*`, `MassPlace/*` | B | Analyzed |
| 8.2 | Liturgy Calendar `liturgy-calender` (read only) | `/liturgy-calendar` -> `LiturgyCalendar/GetCalendar` | C | Analyzed |
| 8.3 | Worship Services `planning-setup`, `add-service` (clone, use as template) | `/worship-services`, `/add-worship-service`, `/edit-worship-service` -> `WorshipService/*` | D | Analyzed |
| 8.4 | Templates `worship-templates` | `/worship-templates` -> `WorshipService/GetTemplates` | D | Analyzed |
| 8.5 | Settings `worship-settings` | `/worship-settings` -> `WorshipSetting/*` | D | Analyzed |
| 8.6 | Schedule items `element/:serviceId` | the Schedule tab of a service -> `WorshipServiceItem/*` | D | Analyzed |
| 8.7 | Teams and Roles | `/teams-roles` and the Teams tab of a service -> `WorshipTeam/*`, `WorshipRole/*` | D | Analyzed |
| 8.8 | Rehearsal `view-rehersal/:serviceId` | the Rehearsals tab of a service -> `Rehearsal/*` | D | Analyzed |
| 8.10 | Mass Requests (and the approval dialogs of New Registrations, item 6.3) | `/mass-requests`, `/add-mass-request`, `/edit-mass-request`; the Mass Requests tab of `/registrations` -> `MassRequest/*`, `MassRequestDecision/*` | E | Analyzed |
| 8.12 | 18 unused worship and ministry endpoints | - | - | Dropped |

## 2. Design

### Step A - daily readings and songs (script 088)
`Parish.DailyReading` (title unique per parish among the live rows, DR-1 fixed; the date, book, verse, reference, content) and `Parish.Song` (title unique per parish, category from the Data Acquisition `Parish.SongCategory`, link (http or https), lyrics); `usp_DailyReading_Manage` and `usp_Song_Manage` (1 insert, 2 update, 3 delete, 4 get, 5 paged list, 6 options for songs). A song used by a worship schedule item cannot be deleted (checked once step D exists). Controllers `DailyReadingController` (63) and `SongController` (61).

### Step B - mass schedule (script 089)
`dbo.Language` (shared lookup, the 8 legacy ids), `Parish.MassType` (5) and `Parish.MassDay` (10) seeded with their legacy ids; `Parish.MassPlace` (name unique per parish), `Parish.MassSchedule` (the parish or one of its mission parishes, the type, the date and the description of a feast or special service), `Parish.MassScheduleDay`, `Parish.MassScheduleTime` (`time` column, place and language keys, a note); the days and times as table types, replaced in one transaction; the legacy duplicate rules (one daily schedule; no day shared by two weekly or monthly schedules; one feast or special schedule per date) per type (MS-2 fixed); the scope is the signed-in parish and its mission parishes (P47; the legacy took any parish id from the URL, MS-1). `MassScheduleController` and `MassPlaceController` (57).

### Step C - liturgy calendar (script 090)
`Parish.usp_LiturgyCalendar_Get`: the readings of `ParishAcutis.LiturgyReading` between two dates (at most 62 days), read only (P46: the Acutis portal owns them; the saints of the legacy feed come from another database and are deferred). `LiturgyCalendarController` (58); the page uses the shared `MonthCalendar`.

### Step D - the worship planner (script 091)
`Parish.WorshipService` (title unique per parish, date, start and end times, place, the schedule memo, `IsTemplate`; P50: a template is a flagged service, "use for worship" clones it), `Parish.WorshipSetting` (one row per parish, the twelve default times; P48: they prefill a new service and a new rehearsal), `Parish.WorshipRole` (unique per parish, T-1 fixed), `Parish.WorshipTeam` (a parish-level team or a team of one service, name unique in its scope) and `Parish.WorshipTeamMember` (a user of the parish, a worship role, active or not), `Parish.WorshipServiceItem` (order number unique in the service, duration, team of the service, led by, status) and `Parish.WorshipServiceItemSong`, `Parish.Rehearsal` (a schedule item of the service, date, status, description). The clone copies the items, songs, teams and members and rehearsals in one transaction. Controllers on features 92 (services and their tabs), 93 (templates), 89 (settings), 60 (teams and roles).

### Step E - mass requests (script 092)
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

- [ ] Step A: script 088, backend, tests, e2e, frontend, notes
- [ ] Step B: script 089, backend, tests, e2e, frontend, notes
- [ ] Step C: script 090, backend, tests, e2e, frontend, notes
- [ ] Step D: script 091, backend, tests, e2e, frontend, notes
- [ ] Step E: script 092, backend, tests, e2e, frontend, notes
- [ ] `TEST.md`, `SUMMARY.md`

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/SKILL.md` section 6: every item with a final MAPPING state; scripts applied twice with plan checks on 100,000 rows; build 0 / 0 and every test passing with tests for each new controller, action, service and validator; `npm run check` in every app touched; the e2e cases passing direct and through the gateway; `TEST.md`, `SUMMARY.md`, `LOG.md`, `PHASES.md`, `MAPPING.md`, the notes in both places and `Doc/` updated; no secret in any file.
