# Phase 6 - summary (status at 2026-11-10, work stopped by the owner)

**State: Testing (backend and database built and tested; frontend not started).** Not Closed.

## Result so far

The liturgy readings are served by the API: paged grid (title prefix search, sort by date or title, optional date range, long texts cut), calendar window (id, date, title, at most 62 days), get, add, update and delete of a reading, one reading per date (409 also on update and under a concurrent double submit), any date from 1900 to 2100, a free-text title, texts up to 20,000 characters with line breaks and non-ASCII text kept, Read Only reads and Read/Write changes, audit columns from the signed-in user.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 2 | `040_ParishAcutis_LiturgyReading.sql`, `041_ParishAcutis_LiturgyReading_Manage.sql` (applied to the development database; 0 rows, as the legacy had 0) |
| Table / procedure | 1 / 1 | `ParishAcutis.LiturgyReading`, `usp_LiturgyReading_Manage` (ActionId 1 to 6) |
| Endpoints | 6 | `LiturgyReading/GetReadings, GetCalendar, GetReading, SaveReading, UpdateReading, DeleteReading` |
| Backend tests | 108 new | ParishAcutis API 715 and Application 299 pass (coordinator run, 0 failed); the solution builds with 0 errors and 0 warnings (coordinator) |
| End-to-end | 54 cases | 54 / 54 direct and through the gateway (agent-reported in TEST.md; not re-run by the coordinator) |

## Not done

- The frontend (`modules/liturgy-calendar`), the owner's browser click-through, and a re-run of `e2e-phase6.ps1` by the next session.
- The Excel import, the template and the saint of the day belong to phase 7.

## Defects found and fixed in the phase

An optional text of only spaces and a new line was stored as text; the default sort by date sorted 100,000 rows (see `LOG.md`).

## Open items

1. Owner confirmation of decisions D-C1 (table in the ParishAcutis schema), D-C2 (one reading per date) and D-C8 (Alleluia mandatory, which Lent may not want).
2. Shared code: a body that does not parse is answered by `FluentValidationExtension` with a message that differs from the validator texts (TEST.md section 5, defect 4).
