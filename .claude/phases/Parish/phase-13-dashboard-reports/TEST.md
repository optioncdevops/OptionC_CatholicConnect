# Phase 13 - test plan and results

## 1. Scope and environment

- Items 13.1 to 13.17 of `PHASE.md`: the dashboard and the report foundation (step A), the member reports and the member directory (B), the family statistics and the ministry reports (C), the sacramental reports (D), the mailing labels (E), the custom reports (F), and the print and export of every report (13.16).
- Database `optionccom_parish` on the development server; the connection string comes from the Parish API user-secrets (`ConnectionStrings:ConnString`) and is never written to a file. Scripts 105 to 110 were each applied twice with `sqlcmd -C -I -b`.
  - The development server did not answer on 2026-11-15. Scripts 106 and 107 and their e2e scripts were first checked on a local scratch copy of the schema: scripts 001 to 107 applied to a new database on the local SQL Server 2022, which was dropped afterwards.
  - The server answered again on 2026-11-16. Every script and every e2e script of the phase was then run against the development database.
- The Parish API ran on 5084 (`http` profile for direct runs, `https` profile behind the gateway) and the gateway on 5080 (`/parish`). Every API and gateway process was stopped after the runs.
- On 2026-11-16 a session of another machine held an open transaction with exclusive locks on `dbo.Diocese`, `dbo.UserDetails` and other tables for about 20 minutes. The first step E run waited on it and was stopped before it inserted anything. That session was left alone, and the run was repeated once its locks were released.
- Frontend:
  - The `parish` app.
  - The six apps for the shared `PrintableTable` (step B), `monthName` (C) and `LabelSheet` (E).
  - `npm run check` was always run from an upper-case `D:\` working directory and never in parallel with a .NET build.

## 2. Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings after every step (2026-11-14 to 2026-11-16) |
| `dotnet test CatholicConnect.slnx --no-build` | Every project passes. Parish API 4,403, Parish Application 2,167. The phase added 161 API and 227 Application tests to the 4,242 / 1,940 of the end of phase 12. See `SUMMARY.md` for the solution total |
| `npm run check` in `parish` | tsc, ESLint with zero warnings, Vitest 113 tests, build: pass (2026-11-16, after step F) |
| `npm run check` in `parish-acutis`, `diocese`, `event-acutis`, `event`, `donor` | Pass after the shared `LabelSheet` (step E): 80, 128, 80, 80, 80 tests |

New test classes:
- API:
  - `Controllers/{Dashboard,Report}/*ControllerTests.cs` for the Dashboard, MemberReport, DirectoryReport, ParishReport, SacramentReport, MailingLabel and CustomReport controllers, with their fakes.
  - `Validators/Report/ReportValidatorTests.cs`.
  - `Security/{Dashboard,Report}AccessTests.cs`.
- Application:
  - `Services/{Dashboard,Report}/*ServiceTests.cs`, with `Services/ReportFakes.cs`.
  - `Constants/ReportTextsTests.cs`.
- Shared:
  - `ExcelListWriterTests` and the `ConversionHelper.FormatMonthName` tests (Unified).
  - `PrintableTable.test.tsx` and `LabelSheet.test.tsx` (six apps).
  - The tests of the shared date and value converters.

## 3. Cases

### Database

Each row check runs from a scratchpad check file inside a rolled-back transaction, and nothing was left after any of them.

| Id | Required | Script | Case | Result | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | 105 | `check_105`: the letterhead and the dashboard figures for 100,000 families and members (2,041 / 925 reads, 62 ms) | as expected | Pass |
| DB-2 | Yes | 106 | `check_106`: birthdays across the new year, the registered members, the parish member filters, the notes, the six directory types, the family drill-down; volume on 20,000 families, 100,000 members and 100,000 notes. First on the scratch copy, then applied twice to the development database on 2026-11-16 | as expected | Pass |
| DB-3 | Yes | 107 | `check_107` (R1 to R12, V1 to V8): a year of new, inactive, deleted and transferred families for every family, the main parish and the mission; the ministries and their members; the directors' `STRING_AGG` widened to `nvarchar(max)` after the volume check | as expected | Pass |
| DB-4 | Yes | 108 | `check_108` (R1 to R8): the five registers, the range, the sort and search, the deleted entries and the other parish left out, an unknown action. Volume on 100,000 baptisms and marriages: at most 909 ms | as expected | Pass |
| DB-5 | Yes | 109 | `check_109` (R1 to R7): the six targets, the five formats, the mailing or physical address, the state name, a country abroad, the head of the family, one label per family, `@MaxRows`. Volume on 20,000 families and 40,000 members: at most 536 ms | as expected | Pass |
| DB-6 | Yes | 110 | `check_110` (R1 to R8): the catalogue counts and every catalogue column present in its view; save, name rule, columns of another type, update, list, delete; the runs of every type; the whitelist (another type's or unknown ids give nothing); another parish. Volume on 20,000 members with all 50 columns: page 1 535 ms, 20,000 rows 3.9 s | as expected | Pass |
| DB-7 | Yes | 105 to 110 | Static checks: no `SELECT *`, cursor or `NOLOCK`; every object in `Parish`; every multi-table write in a transaction. The only dynamic SQL is `Parish.usp_CustomReport_Run`, the owner-approved exception P73: names come from the catalogue joined to `sys.columns` and are quoted with `QUOTENAME`, and the values are `sp_executesql` parameters | as designed | Pass |

### API

Every script ran against the development database on 2026-11-16, directly on 5084 and through the gateway on 5080.

| Script | Cases | Covers | Direct | Gateway |
|---|---|---|---|---|
| `e2e-phase13-dashboard.ps1` | 8 | The rights, the letterhead, every figure from live rows of the parish only, the sections by role, the connect cards and announcements by audience, the banners, cleanup | 8 / 8 | 8 / 8 |
| `e2e-phase13-members.ps1` | 13 | The right of each report, birthdays across the new year, registered members, the parish member filters, notes, the six directory types, the family drill-down, print, export, the 2,000-row print limit, validation, the parish scope, cleanup | 13 / 13 | 13 / 13 |
| `e2e-phase13-family-ministry.ps1` | 13 | The rights, the options, the family statistics per church, the ministry options and members (the legacy cross-parish leak closed), the parish ministries, print, export, the limits, the parish scope, cleanup | 13 / 13 | 13 / 13 |
| `e2e-phase13-sacraments.ps1` | 13 | The right of each report (a register right is not a report right), the five reports with their columns, sort, search and paging, the range of the funeral on the date of death, validation, print, the five exports, the print limit with the export of the same rows, the parish scope, cleanup | 13 / 13 | 13 / 13 |
| `e2e-phase13-labels.ps1` | 9 | The rights, the families with the address (mailing abroad, state name), formats 2, 4 and 5, the members and one label per family, staff, clergy and religious people, validation, the 3,000-label limit, the parish scope, cleanup | 9 / 9 | 9 / 9 |
| `e2e-phase13-custom-reports.ps1` | 11 | The rights (Read Only cannot save), the catalogue, the preview, the save with the code and its refusals, read, list and run, the update and the family and religious types, print and export, the parish scope and the whitelist, delete with the code never reused, cleanup | 11 / 11 | 11 / 11 |

### Browser (owner)

| Id | Required | Case | Status |
|---|---|---|---|
| UI-1 | Yes | Dashboard: the figures, sections and banners of an administrator and of a restricted role | Not Run (owner) |
| UI-2 | Yes | Every report page of steps B to D: filters, paging, sort, search, Print (the print page) and Export To Excel (the file opens) | Not Run (owner) |
| UI-3 | Yes | Mailing Labels: each target and format; the sheets printed at 100 % on Avery 5160 (the labels fall inside the label borders) | Not Run (owner) |
| UI-4 | Yes | Custom Reports: create a report of each type, reorder the columns, Refresh Data, save, view, print, export, edit, delete | Not Run (owner) |

The owner moves the items to Verified after these checks. Until then the phase stays in `Testing`.

## 4. Coverage check (legacy against new)

| Legacy | New | Case |
|---|---|---|
| `ParishDashboard/ParishDashboardDetails`, `Parish/GetParishProfile` | `Dashboard/GetDashboard`, `GetDashboardBanner` | e2e dashboard |
| `GeneralReport/GetBirthdayReport`, `MemberStatisticsReport`, `MemberNotesReport`, `CustomReportParishMember`, the six directory calls, the family drill-down | `MemberReport/*` (12), `DirectoryReport/*` (4) | e2e members |
| `GeneralReport/GetFamilyStatistics*`, `GetTagReport*`, `GetCustomReportParishMinistries` | `ParishReport/*` (11) | e2e family-ministry |
| `Report/GetBaptismReport`, `GeneralReport/EucharistReport`, `ConfirmationReport`, `Matrimony/GetMatrimonyDetailsAsync` (report use), `AnointingoftheSick/GetBereavementAndFuneralAsync` (report use) | `SacramentReport/*` (15) | e2e sacraments |
| `GeneralReport/GetMailingLabelDropDownData`, `GetMailingLabel` (RDLC PDF in `wwwroot`) | `MailingLabel/GetMailingLabels` and the `LabelSheet` print page | e2e labels |
| `CustomReports/GetCustomReportsDetailsById`, `GetCustomReportsRefreshData`, `SaveCustomReportDetails`, `DeleteCustomReportDetails` | `CustomReport/*` (10) | e2e custom-reports |
| `GeneralReport/GetMassCardRequestReport` | none: dropped (P51) | - |
| Today's Gospel, Saint of the Day | none: deferred integrations (P9) | - |
| `table-print` (rows from `localStorage` on a public route), the client-side grid exports | `/report-print` and `/custom-report-print` (the rows from the API), a server `Export` action per report (P74) | every e2e script |

Every legacy page and endpoint of the phase has a final state in `MAPPING.md` (Tested, Deferred or Dropped).

## 5. Defects found while testing

- **Script 107:** the directors' `STRING_AGG` overflowed `nvarchar(4000)` in the volume check. Widened to `nvarchar(max)`.
- **Ministry list (script 100):** the same latent limit exists there. It is logged as open and not changed.
- **`check_108`:** an expected `THROW` inside the rolled-back check transaction (XACT_ABORT) doomed it. The case was moved after the rollback.
- **Script 109:** the check inserted a family without a zip code, which the column refuses. This was a test data error, fixed in the check.
- **Step D service tests:** 25 theory cases called the method names without "Report". This was a test error, fixed.
- **Script 110:** the run gave rows without a stable key, which the tables need (F-4). The run now answers `RowKey`, the view's id, first; the script was re-applied twice and re-checked.
- **Custom report list:** a bare `PagedQueryDTO` was not validated, so the list took a `CustomReportListQueryDTO` with its own validator.
- **`e2e-phase13-custom-reports.ps1`:** a diagnostic query used an ambiguous `Code` column. The script's cleanup still ran; fixed with `r.Code`.

## 6. Result

All Required database and API cases pass against the development database, directly and through the gateway (67 e2e cases in 6 scripts). The browser cases UI-1 to UI-4 are the owner's.
