# Phase 10 - Event Dashboard and Calendar

State: In Progress (2026-11-17) | Depends on: 2 to 9 | Scope: event dashboard and event calendar | Items: 7 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Built so far: the dashboard (script 116, `Dashboard/GetDashboard`, page `dashboard`) and the calendar (script 119 applied to `optionccom_ed` 2026-11-17, `Dashboard/GetCalendar`, page `events-calendar`). Decisions in force (defaults, owner not yet asked): the organisation is always the token's; the calendar window is at most 62 days and is cut on the UTC columns; a multi-day event shows on every day; an event opens its view page; no event-type filter in the page; the checklist widget of `dashboard.js` (E-B.157) is built as the "Tasks To Do" widget (ten most urgent pending tasks, Complete button; filter and sort dropped; script 120, e2e E10-71 to E10-76), together with the speakers, sponsors and donations cards. Work and evidence: `LOG.md`.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-A.1 | Event dashboard (`event-dashboard`, Event/Index, API get-event-data via RestSharp, 8 result tables). | Build | Analyzed | Event dashboard |
| E-A.6 | Events calendar (`calendar-events`, prototype, no data). | Build | Analyzed | Calendar (prototype in legacy, built with data) |
| E-B.140 | MVC EMS home dashboard view `Event/Index.cshtml` (route `event-dashboard`, data from `get-event-data`). | Build | Analyzed |  |
| E-B.141 | MVC Events Calendar `/calendar-events` + `calendars-data.js`. | Build | Analyzed |  |
| E-B.143 | API `get-event-dashboard-data` `[EMS].[GetDashboardEventsData_V1]` 1. | Build | Analyzed |  |
| E-B.144 | API `get-event-data` same 2 (returns DataSet). | Build | Analyzed |  |
| E-B.157 | Script `dashboard.js` (checklist widget filter/sort/complete, only calendar and old dashboard). | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase10.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

