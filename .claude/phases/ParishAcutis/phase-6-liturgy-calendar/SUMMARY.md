# Phase 6 - summary (status at 2026-11-12)

**State: Testing (backend, database and frontend built; the frontend is not run against the live API and not clicked through).** Not Closed.

## Result so far

The liturgy readings are served by the API: paged grid (title prefix search, sort by date or title, optional date range, long texts cut), calendar window (id, date, title, at most 62 days), get, add, update and delete of a reading, one reading per date (409 also on update and under a concurrent double submit), any date from 1900 to 2100, a free-text title, texts up to 20,000 characters with line breaks and non-ASCII text kept, Read Only reads and Read/Write changes, audit columns from the signed-in user.

The `parish-acutis` app has the screens (2026-11-12): `/liturgy-calendar` with a "Choose View" switch (Calendar, the default, on the shared `MonthCalendar` loaded by the visible weeks; Grid, a server-bound `DataTable` with title search, date and title sort, From and To dates), the reading popup (all texts with their line breaks, no block for an unset optional text, Edit and Delete for Read/Write), `/add-liturgy-calendar` (also from a free calendar day, with that date) and `/edit-liturgy-calendar` (id in `location.state`), and a delete confirmation. Read Only roles get no Add, Edit or Delete.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 2 | `040_ParishAcutis_LiturgyReading.sql`, `041_ParishAcutis_LiturgyReading_Manage.sql` (applied to the development database; 0 rows, as the legacy had 0) |
| Table / procedure | 1 / 1 | `ParishAcutis.LiturgyReading`, `usp_LiturgyReading_Manage` (ActionId 1 to 6) |
| Endpoints | 6 | `LiturgyReading/GetReadings, GetCalendar, GetReading, SaveReading, UpdateReading, DeleteReading` |
| Backend tests | 108 new | ParishAcutis API 715 and Application 299 pass (run 2026-11-10); the solution built with 0 errors and 0 warnings then. Not re-run on 2026-11-12 (no backend change) |
| End-to-end | 54 cases | 54 / 54 direct and through the gateway (agent-reported in TEST.md; not re-run) |
| Frontend module | 1 | `modules/liturgy-calendar`: 2 pages, 3 partials, 1 service (6 calls), 1 hooks file (3 queries, 3 mutations), validator, utils, types, routes, barrel; no test and no mock file (F-7, F-9) |
| Shared code changed | 3 files x 6 apps | `Fact` (`multiline`), `calendarDates.ts` (`currentMonth`), `calendarDates.test.ts` (new); identical in the six apps |
| Frontend checks | 6 apps | `npm run check` passes in `parish-acutis` (44 tests), `event-acutis`, `event`, `donor` (44 each), `diocese` (92) and `parish` (77), 0 warnings |

## Differences from the plan

- The month grid is the shared `MonthCalendar`, not FullCalendar.
- `modules/placeholder` is deleted: `liturgy-calendar` was its last path.
- A 409 on save is shown in `<Form error>` (rule F-11), not only as a toast; the grid row menu also has View.
- The legacy `?view=` query parameter that opened the Grid is not carried.

## Not done

- A run of the pages against the live API and the owner's browser click-through (`TEST.md` UI-1 to UI-3), and a re-run of `e2e-phase6.ps1`.
- The Excel import, the template and the saint of the day belong to phase 7 (the Import Reading button is not shown).

## Defects found and fixed in the phase

An optional text of only spaces and a new line was stored as text; the default sort by date sorted 100,000 rows (see `LOG.md`). Environment, not code: three apps lacked two declared font packages in `node_modules` (installed; no package file changed).

## Open items

1. Owner confirmation of decisions D-C1 (table in the ParishAcutis schema), D-C2 (one reading per date) and D-C8 (Alleluia mandatory, which Lent may not want).
2. Shared code: a body that does not parse is answered by `FluentValidationExtension` with a message that differs from the validator texts (TEST.md section 5, defect 4).
3. The pages need the owner's click-through and one run against the API behind the gateway (https profile).
