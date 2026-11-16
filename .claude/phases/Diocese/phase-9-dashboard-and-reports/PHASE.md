# Phase 9 - Dashboard and general reports

State: Testing (built and API-tested 2026-11-16; the owner's click-through and a run through the gateway are open; decisions D19 in IMPLEMENTATION-BRIEF.md; the sacramental reports stay in phase 10) | Depends on: phases 3 to 8 (the dashboard counts and the reports read their tables) | Legacy pages: Dashboard, Parish Details (directory) PDF, Institute Report PDF, Pastor Transfer report, Custom Reports (list, builder, viewer), print and export | New objects (planned): 1 to 2 scripts, 1 to 2 tables, ~16 endpoints, ~8 routes

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 1.1 | Dashboard `/dashboard` (counts, birthdays, jubilees, news, events) -> `Dashboard/DashboardDetails` | `[Diocese].[GetDashboardDetails]` | `/` -> `Dashboard/GetDashboard`; `Diocese.usp_Dashboard_Get` | 1 | Tested |
| 1.4 | Bishop's Message / News / Upcoming Events / Wishes views (stubs or store only) | - | dashboard cards (with 1.1) | 1 | Tested |
| 6.2 | Pastor Transfer report `/priesttransfer` (no menu) -> `Report/GetPriestTransferReport` | `[Diocese].[GetPriestTransferReportDetails]` | `/reports/pastor-transfer` -> `Report/GetPastorTransfers` | 44 (33 in legacy) | Tested |
| 6.3 | Directory (Parish Details) `/directory` PDF -> `RDLCReport/GetDirectoryReport` | `[Diocese].[GetDirectoryReportDetails]` | `/reports/directory` -> `Report/GetDirectory` | 32 | Tested |
| 6.4 | Institute Report `/institute-report` PDF -> `RDLCReport/GetInstituteReport` | `[Diocese].[GetInstituteReportDetails]` | `/reports/institutes` -> `Report/GetInstitutes` | 37 | Tested |
| 6.5 | Custom Reports `/Custom-Report`, `custom-report-details`, `view-Custom-Report-byId/:ReportId/:TypeId` -> `CustomReports/*` (4 actions) | `[Parish].[CustomReportDetailsById]`, `[SaveCustomReportDetails]`, dynamic SQL over `dbo.CustomReportColumns` | `/reports/custom` -> `CustomReport/*`; `Diocese.CustomReport` + a column whitelist | 42 | Tested |
| 6.6 | Print / export (`/datatable-pdf-print`, Excel, PDF) | none (localStorage hand-off) | shared `DataTable` CSV export; print view; Excel through BSoft.XlsxForge where a report needs it | each list | Tested |

## 2. Design

- **Dashboard.** One read procedure returning the counts the legacy showed (the list is in `Inventory/A_profile_dashboard.md`; counts of families and members only when the Parish tables exist), birthdays and jubilees of the diocese's clergy (the legacy had hard-coded events, only "Silver Jubilee" and a 29 February crash: fix all three), the latest bishop's message and announcements. Today's Gospel and Saint of the Day stay Blocked (D4).
- **Reports.** Read-only, paged where a grid, scoped to the diocese by the token. The PDF reports (directory, institutes) are served through the API, never saved in a public folder; the PDF engine (server library or browser print) is question Q9 shared with the minutes of meeting in phase 6; recommendation: browser print views first, server PDF only if the owner asks.
- **Custom Reports.** The legacy builds dynamic SQL from `CustomReportColumns`; the new builder stores a report as a list of columns chosen from a server-side whitelist per report type, runs a parameterised procedure, and a read by id is limited to the caller's diocese (the legacy allowed any id).
- **Export.** CSV export exists in the shared `DataTable`; Excel export and print follow the shared helper (decision D11).

## 3. Optimisations

The legacy dashboard ran one wide procedure with unbounded scans; the new one uses counts on indexed columns and the plan is checked on 100,000 rows.

## 4. Work breakdown

- [x] Database scripts 101 to 108, applied twice to the shared development database; plan checks at 100,000 rows (they found three defects, fixed by scripts 104 to 108)
- [x] Backend: Dashboard (1 endpoint), Report (9), CustomReport (7); tests (Diocese API 1,608, Application 1,077); build 0 / 0
- [x] Frontend: `modules/dashboard`, `modules/reports`; `npm run check`
- [x] `e2e-phase9.ps1` (64 of 64), `TEST.md`, coverage check, `SUMMARY.md`
- [x] Notes in both places, `MAPPING.md`, `Doc/`

## 5. Definition of done

Gates 1 to 8 for items 1.1, 1.4, 6.2 to 6.6; 1.2 and 1.3 stay Blocked (D4). Open for Closed: the run through the gateway and the owner's click-through (every browser case is `Not Run`).
