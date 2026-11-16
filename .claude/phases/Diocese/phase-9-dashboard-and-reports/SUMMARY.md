# Phase 9 - summary (written 2026-11-16, phase in `Testing`)

## Result

Items 1.1 and 1.4 (Dashboard) and 6.2 to 6.5 (Pastor Transfer, Directory, Institute and Custom reports) are built and tested through the API against the shared development database (64 of 64 end-to-end cases); 6.6 (print and export) is the shared CSV export and the browser print view. The diocese app has the `dashboard` and `reports` modules and passes `npm run check`. The owner's click-through and a run through the gateway are open, so the phase is `Testing`, not `Closed`. Items 1.2 and 1.3 stay Blocked (D4).

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 8 | 101 to 108 (dashboard, reports, custom reports with the column catalogue, and the plan-check fixes 104 to 108); each applied twice to the shared development database; next free number 109 |
| Endpoints | 17 | Dashboard 1, Report 9, CustomReport 7 |
| Backend tests | 202 new | Diocese API 1,608 and Application 1,077 in all (re-run by the orchestrator: all pass, build 0 warnings, 0 errors) |
| Database tests | 23 asserted | `db-test-101-103.sql` (plus 21 printed cases) |
| End to end | 64 cases | `e2e-phase9.ps1`, a temporary fictional diocese, the 21 table counts return to the baseline (agent report) |
| Frontend | 2 modules | `dashboard`, `reports`; `npm run check` exit 0 (19 files, 70 tests) |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors (orchestrator).
- `dotnet test CatholicConnect.slnx --no-build`: every project passes (orchestrator).
- `npm run check` in `Source/Frontend/diocese`: exit 0 (orchestrator).
- Scripts twice, plan checks at 100,000 rows, `e2e-phase9.ps1` 64 of 64: backend agent report, evidence in `TEST.md`; not re-run by the orchestrator.

## Differences from the plan

- `CustomReport.Code` is a persisted computed column of `nvarchar(40)` (the brief said 30); the column catalogue has an extra `ValueKind` column.
- Person data on the dashboard is gated in SQL from `Diocese.ModuleRight` for the token's role; the dashboard announcements reuse the announcement list and drop those that start in the future.
- The Directory has four tabs and the Institute report three; the Institute filter of the Members tab reads the first 100 institutes by name (a diocese with more would see a truncated filter list).

## Legacy defects fixed / not reproduced

Anonymous report controllers and the diocese id taken from the browser; PDF reports saved in the public folder under predictable names; the Pastor Transfer report that never listed current postings and compared dates as strings; the "Silver Jubilee" only and the hard-coded events of the dashboard, and the 29 February crash; custom reports readable, updated and deleted by any report id with the diocese overwritten from the client; the dynamic SQL and the whole result set sent to the browser; the report code built from a count (race-prone); the report data kept in the browser's localStorage for printing.

## Not done / deferred

- A run through the gateway and the owner's browser click-through (`TEST.md` UI-1 to UI-7, all `Not Run`).
- A re-run of the end-to-end script by the orchestrator.
- Excel and server PDF export (Q9: browser print view and CSV first).
- "Upcoming Events" (Blocked with the Diocese Calendar), Today's Gospel and Saint of the Day (D4).
- The Pastor and Staff report runs take 390 to 593 ms in the extreme case of 100,000 people in one diocese; not tuned further.

## Open items

- **Scripts 101 and 103 need `dbo.ReligiousPerson`**, which is script 072 of the teammate branch `origin/rea_diocese` and is not in this branch: on a database built from this branch alone they stop with an error. The same gap is why Diocese items 3.3 to 3.5 are not built here. Decision for the owner at the merge of the two branches.
- No new home for: the institute of a religious man or woman (no column on `dbo.ReligiousPerson`), the members of an institution (counted only), the parish base communities, the directory parish logo, the wish photo and message. The legacy 183-column custom report catalogue was not compared column by column.
- `Parish.CustomReport*` tables exist on the shared database but in no script of this repository (as phase 8 found for the announcement tables).
- `appsettings.Development.json` still carries a committed connection secret (already reported).
- The CRLF script of the backend agent added a final newline to the Params.cs and StoredProcedure.cs of Donor, Event and EventAcutis (content unchanged).

## Next phase

Phase 10 Sacramental reports is **Blocked** (needs the Parish registers, Parish phase 5, Not Started). The Diocese phases that can still move are the owner's click-through of phases 5 to 9 and the merge of items 3.3 to 3.5 from `origin/rea_diocese`.
