# Phase RC9 - tests

All results 2026-11-20, worktree `wt-rc9`, development database `optionccom_parish`.

## 1. Cases

| Id | Case | How | Result |
|---|---|---|---|
| T1 | Scripts 420 to 423 apply twice without error; 422 changes 1 row, then 0 | sqlcmd -C -I -b, twice each | Pass |
| T2 | Every ActionId of `dbo.usp_CongregationReport_Get` for the Diocese and portal scopes, filters, search, sort, paging, scope errors (50002), unknown ActionId (50001); Dashboard v5 counts; menu row 37 and its rights | `db-test-420-congregation-report.ps1` (one rolled-back transaction) | Pass, 50 / 50 (after v2 too), 0 rows left |
| T3 | Plan at 100,000 members in one diocese (100 congregations), 20,000 open absences, 20,000 open temporary assignments, 1,000 houses, 500 works | `db-plan-420-congregation-report.sql` (rolled back) | Pass after v2 (section 2) |
| T4 | Build | `dotnet build CatholicConnect.slnx --no-incremental` | Pass, 0 warnings, 0 errors |
| T5 | Unit tests (controllers, validators, services, parameter builder, security) | `dotnet test CatholicConnect.slnx` | Pass, 17,196 (17,127 before: 69 new) |
| T6 | `diocese` app | `npm ci`, `npm run check` | Pass (the "chunks larger than 700 kB" line is the existing Vite notice) |
| T7 | Congregation Report end to end on feature 37: summary, type filter, away / overdue / abroad, assignments ending, houses, works, validation 400, no right 403, no token / Congregation token 401, the Institute Report endpoint still 200 | `e2e-rc9.ps1` T0 to T13 (Diocese API :5083) | Pass |
| T8 | Dashboard `congregations` and `religiousAwayNow`; menu 37 | `e2e-rc9.ps1` T14, T15 | Pass |
| T9 | Portal reports: Provincial of a province, of another province, Local Superior, type refused 400, staff token / no token 401, deactivated account 401 | `e2e-rc9.ps1` P1 to P8 | Pass |
| T10 | Regression | `e2e-rc4.ps1` against :5083 | Pass, 29 / 29 |
| T11 | Owner click-through of the Congregation Report and the Dashboard cards | owner | Open (owner review) |

`e2e-rc9.ps1`: 24 / 24, 0 rows left.

## 2. Plan check (db-plan-420, 100,000 members, logical reads and elapsed time with the compile)

| Call | v1 (420) | v2 (423) |
|---|---|---|
| R1 summary, page 1 of 10 by congregation | CongregationAbsence 100,000 seeks / 319,157 reads; 1.15 s | grouped reads: Worktable 40,704, member 1,528, absence 205 (filtered index); 0.69 s |
| R2 summary, page of 100 by members | 319,157 + 202,388 worktable; | 0.90 s (in formation for 100 page rows: formation 15,000, sacrament 10,100 reads) |
| R3 away members, 20,000 rows, page 1 | ReligiousPerson 61,259, scope table 40,000 in the sort; 0.88 s | scope reads gone; 0.90 s (the names of the 20,000 rows are needed for the default sort by member) |
| R4 away overdue + abroad + search | 0.43 s | 0.41 s |
| R5 assignments ending 30 days (range seek of the filtered `IX_CongregationAssignment_TemporaryOpen`, 1,428 reads) | 0.37 s | 0.37 s |
| R6 assignments ending 365 days, 20,000 rows, sort by member | 1.0 s | 0.94 s |
| R7 houses (1,000), page 1 | 0.16 s | 0.16 s |
| R8 works (500), page 1 | 0.13 s | 0.10 s |
| P1 to P3 portal (one presence of 1,000 members; Local Superior) | 0.13 to 0.25 s | 0.13 to 0.28 s |
| D1 dashboard v5 (new counts: presence 4, member 225, absence 205 reads) | 0.64 s (the existing parts: unchanged) | - |

20 % of a 100,000-member diocese away at once is far above any real diocese; at realistic volume the lists are a few hundred rows.
