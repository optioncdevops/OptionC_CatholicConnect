# Phase 6 - Liturgy Calendar

State: Testing (backend, database and frontend built; the frontend passes `npm run check` but is not run against the live API or clicked through) | Depends on: phase 1 (can move earlier) | MAPPING items: 6.1 to 6.5 | Pages: Calendar view, grid, reading popup, add / edit reading, delete

This file is the plan. Details of the legacy behaviour are in `Doc/Migration/ParishAcutis/Inventory/`; the decisions are in `Doc/Migration/ParishAcutis/README.md` section 3 (defaults taken, not confirmed by the owner). Before starting: re-read the skill (`.claude/skills/legacy-migration/SKILL.md`), confirm with the owner any decision this phase says is open, and take the next free script number (**022** at the time of writing).

## 1. Scope (items)

| Item | Old page / feature | New API / outcome |
|---|---|---|
| 6.1 | Calendar and grid `/liturgy-calendar` | `LiturgyReading/GetReadings` (paged), `GetCalendar?from=&to=` |
| 6.2 | Reading popup with an Edit button | `LiturgyReading/GetReading` |
| 6.3 | Add / edit reading | `LiturgyReading/SaveReading`, `UpdateReading` |
| 6.4 | Delete reading | `LiturgyReading/DeleteReading` |
| 6.5 | Calendar range call | part of 6.1 |

## 2. Design

- **Table.** `ParishAcutis.LiturgyReading` (LiturgyId int identity PK; LiturgyDate `date` NOT NULL; LiturgyTitle nvarchar(500); FirstReading, Alleluia, Gospel nvarchar(max) NOT NULL; Psalms, SecondReading, DayOfSpecial, Notes nvarchar(max) NULL; IsDeleted; audit columns); filtered unique index `UX_LiturgyReading_LiturgyDate (LiturgyDate) WHERE IsDeleted = 0` (also the calendar range index). Start empty (0 legacy rows).
- **Procedure.** `ParishAcutis.usp_LiturgyReading_Manage` (1 insert, 2 update, 3 delete, 4 get by id, 5 paged list, 6 calendar window of id, date, title); dates typed `date`, no `FORMAT()`; typed failure for a duplicate date, also on update.
- **Backend.** `LiturgyReadingController` with `[FeatureAccess(ParishAcutisFeature.LiturgyCalendar)]`; mandatory Date, Title, First Reading, Alleluia, Gospel (D-C2; Alleluia optionality is an owner question for Lent); text length limit decided in the validator.
- **Frontend.** `modules/liturgy-calendar`: FullCalendar month grid (day-grid and interaction plugins only) loading by the visible range, server-bound grid, popup with an Edit button, form (any date, free-text title, line breaks kept); remove `liturgy-calendar` from `PENDING_PATHS`.

## 3. Optimisations

The legacy list sends every reading with all its long text, unpaged and twice; the calendar now loads only id, date and title for the visible month and the detail loads on click. The `FORMAT()` calls, the `varchar` dates and the heap table go.

## 4. Work breakdown

- [ ] Re-check the legacy inventory and `MAPPING.md` rows for the items; log any difference
- [ ] Owner answers to the open decisions recorded in `LOG.md`
- [x] Database: scripts 040 and 041 applied; plans checked on 100,000 rows
- [x] Backend: constants, DTOs / results, repository, service, validators, controller with `[Authorize]` and `[FeatureAccess]`, DI, Swagger text, 108 tests
- [x] Frontend (2026-11-12): `modules/liturgy-calendar` (types, validator, service, hooks, utils, list and form pages, three partials, routes, barrel), `modules/placeholder` removed (its only path was this one), `npm run check` passes in all six apps (the shared `Fact` and `calendarDates` changed); no mock branch (F-9)
- [x] End-to-end script `e2e-phase6.ps1`: 54 / 54 direct and through the gateway (agent-reported; to be re-run by the next session)
- [ ] Self-review (skill section 11) recorded in `TEST.md` "Coverage check"
- [x] Architecture notes (ParishAcutis and Platform backend / database), script README, MAPPING, PHASES
- [x] `SUMMARY.md` written (status stub, updated 2026-11-12; the phase is not Closed)

## 5. Definition of done

Skill section 6, gates 1 to 8, for items 6.1 to 6.5.

## 6. Status when the work stopped (2026-11-10)

Backend and database are done and tested. **Not started:** the frontend module `liturgy-calendar` (calendar view with the shared `MonthCalendar`, server-bound grid, reading popup with Edit, add / edit form, delete; routes `/liturgy-calendar`, `/add-liturgy-calendar`, `/edit-liturgy-calendar` with the id in `location.state`), its tests are none (owner instruction), the phase `SUMMARY.md`, the owner's browser click-through, and the owner's confirmation of decisions D-C1, D-C2 and D-C8. Build the frontend to `.claude/skills/frontend-standards/SKILL.md` (F-1 to F-27) with `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md`, from `phase-6-liturgy-calendar/API-CONTRACT.md`.

## 7. Frontend built (2026-11-12)

The frontend of this phase is built in `Source/Frontend/parish-acutis/src/modules/liturgy-calendar` (layout of rule F-1): `LiturgyReadingListPage` (the "Choose View" switch, Add Reading, the delete confirmation), `LiturgyReadingFormPage` (add and edit), and the partials `LiturgyCalendarView` (shared `MonthCalendar` loaded by the visible weeks), `LiturgyReadingGrid` (server-bound `DataTable`, From / To dates) and `LiturgyReadingModal` (the reading popup). Choices that differ from the plan above:

- The month grid is the shared `MonthCalendar`, not FullCalendar (the plan was written before the shared component existed; no calendar package is added).
- A refused save (409 duplicate date) is shown in `<Form error>` as the frontend standards require (F-11), not only as a toast.
- The grid row menu also has View (opens the popup), so a Read Only role has an action on a row.
- Shared code changed in all six apps: `Fact` got `multiline` (line breaks of a reading) and `calendarDates.ts` got `currentMonth` (+ a test).
- Still open: a run of the pages against the live API and the owner's browser click-through (`TEST.md` UI-1 to UI-3), phase 7 Import Reading.
