# Phase 13 - summary

## Result

Phase 13 (the dashboard, the reports, the mailing labels, the custom reports, print and export) is built in six steps, A to F. It is tested against the development database, directly and through the gateway.

State: `Testing`. The owner's browser check (`TEST.md` UI-1 to UI-4) is open. Decisions P73 to P75 are the owner's (2026-11-14), and P76 to P78 are defaults the owner confirmed on 2026-11-15.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 6 | `105_Parish_Dashboard.sql` (A), `106_Parish_MemberReports.sql` (B), `107_Parish_FamilyMinistryReports.sql` (C), `108_Parish_SacramentReports.sql` (D), `109_Parish_MailingLabels.sql` (E), `110_Parish_CustomReports.sql` (F) |
| Tables | 3 | `Parish.CustomReportColumn` (the catalogue, 145 seeded columns: Member 50, Staff 27, Family 22, Religious Men 23, Religious Women 23), `Parish.CustomReport`, `Parish.CustomReportColumnRef` |
| Table types | 1 | `Parish.CustomReportColumnType` |
| Views | 4 | `Parish.vw_CustomReportMember`, `vw_CustomReportStaff`, `vw_CustomReportFamily`, `vw_CustomReportReligious` |
| Columns and indexes on existing tables | 1 column, 4 indexes | `Parish.Member.BirthMonthDay` with `IX_Member_BirthMonthDay` and `IX_Member_CreatedAt` (B); `IX_Family_Statistics`, `IX_FamilyTransfer_FromParish` (C); `Parish.CodeCounter` kind 10 (F) |
| Procedures | 10 | `usp_Report_Header`, `usp_Dashboard_Get` (A); `usp_Report_Member` 1-4, `usp_Report_Directory` 1-2 (B); `usp_Report_FamilyStatistics` 1-2, `usp_Report_Ministry` 1-3 (C); `usp_Report_Sacrament` 1-5 (D); `usp_Report_MailingLabel` (E); `usp_CustomReport_Manage` 1-6, `usp_CustomReport_Run` (F, the owner-approved dynamic SQL of P73) |
| Endpoints | 55 in 7 controllers | Dashboard 2, MemberReport 12, DirectoryReport 4, ParishReport 11, SacramentReport 15, MailingLabel 1, CustomReport 10 |
| Unit tests | +161 API, +227 Application | Parish 4,403 + 2,167; solution 9,088 (2026-11-16) |
| E2E | 67 cases in 6 scripts | dashboard 8, members 13, family and ministry 13, sacraments 13, labels 9, custom reports 11 |
| Frontend | 3 modules, 3 shared components | <ul><li>`modules/dashboard` rebuilt.</li><li>`modules/reports`: 15 report pages, Mailing Labels, `/report-print`, the family drill-down.</li><li>`modules/custom-reports`: the list, the builder, the viewer, `/custom-report-print`.</li><li>`PrintableTable` (B), `LabelSheet` (E) and the shared converters `monthName`, `shiftIsoDate`, `monthStartIsoDate`, `monthEndIsoDate`, `shortenText`, `readJsonBlob`, in all six apps.</li><li>`PENDING_PATHS` down to 2 (`alerts`, `institutes`).</li></ul> |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors and 0 warnings after every step.
- `dotnet test CatholicConnect.slnx --no-build`: every project passes, 9,088 tests.
- Scripts 105 to 110 were each applied twice to the development database. `check_105` to `check_110` pass, all rolled back; the volume checks are in the script headers.
- The six e2e scripts pass directly and through the gateway against the development database on 2026-11-16 (`TEST.md` section 3).
- `npm run check` passes in `parish` (113 tests) and, after the shared `LabelSheet`, in the five other apps.

## Differences from the plan

- **Steps B and C:** built on 2026-11-15 while the development server did not answer. They were checked on a local scratch copy of the schema, then applied and tested on the development database on 2026-11-16.
- **Step D:** the plan expected no script.
  - The phase 5 register lists do not answer the parents, the place or the register book reference, so `Parish.usp_Report_Sacrament` (script 108) reads the five registers.
  - Steps E and F moved to scripts 109 and 110.
  - The sacramental report actions have their own names (`Get{Register}Report`), so the register grids keep theirs.
- **Step C:** Family Statistics also got a Print action, so every report prints (P74).
- **Mailing labels (P75):**
  - The six targets are the families, the members, the staff, the clergy, the religious men and the religious women. The legacy offered the parish's roles, and its `@TargetUsers` was never used.
  - The family formats are offered only for families and members.
  - At most 3,000 labels (100 sheets) are printed at once.
- **Custom reports:**
  - The run answers each row's id (`RowKey`), so the tables have a stable key.
  - The list takes its own query DTO, so its paging is validated.
  - The types keep the legacy ids (1, 2, 3, 6, 7). The diocese types 4 and 5 are not the parish's.
- **E2E delay:** the first step E e2e run waited on an open transaction of another machine on the shared development database. It was stopped before it inserted anything and repeated after the locks were released.

## Legacy defects fixed / not reproduced

- **Access:**
  - Every report controller of the legacy was anonymous and took the parish (and for the Baptism report, the diocese) from the browser. Every action now needs its own report right, a register right does not open a report, and the parish is the token's.
  - The legacy Tags page listed every parish's association members. The mass request, tag and family procedures returned other parishes' rows.
- **Mailing labels:**
  - The legacy wrote a PDF of the parish's addresses to the public `wwwroot` under a guessable name and never deleted it. The labels are now laid out and printed in the browser, and nothing is stored.
  - The legacy printed one family label per member, joined "To the Smith" and "Family" without a space, and printed the state id instead of its name. These are fixed.
- **Custom reports:**
  - The catalogue name was concatenated into dynamic SQL, the chosen columns were kept as a CSV, and the code number was reused after a delete. The reports were saved without a transaction.
  - A fixed query joined every register for every member, which duplicated a member with two entries.
  - Now the columns are whitelisted, the values are parameters, there is one row per person, the latest marriage is used, the code comes from a counter, and the save runs in one transaction.
- **Family statistics:** the year never reached the procedure, and every year's transfers were added into each month. Both are fixed.
- **Sacramental reports:**
  - The Eucharist and Confirmation reports filtered on the member's current parish, and the confirmation join could list an entry twice. They now use the parish where the entry was recorded.
  - The Matrimony and Burial reports showed one page of the register with no range.
- **Member reports:** "All genders" filtered to Male, and the marital status "all" matched nobody. Dates were sorted as text.

## Not done / deferred

- 13.2 Today's Gospel and 13.3 Saint of the Day: integrations, deferred (P9).
- 13.8 the Mass Requests report: dropped with the Mass Requests (P51).
- 13.4 `parish-activities-view`: dropped (no live link).
- A choice of label sizes: one Avery 5160 layout, as in the legacy (Inventory F R5).
- The diocese portal's custom report types (4 Pastor, 5 diocese Staff) belong to the diocese migration.

## Open items

- **The owner's browser check (`TEST.md` UI-1 to UI-4).** The labels must be printed at 100 % ("Actual Size") to fit Avery 5160.
- **The `STRING_AGG` limit in the ministry list of script 100 (`usp_Ministry_Manage` 5).** It is latent, because a ministry has one or two directors.
- **The theme drift of `event-acutis`, `event` and `donor`.** It predates this phase; their `base.css` received the same print rule as an edit.

## Next phase

Phase 13 was the last planned phase of the Parish Portal migration; phases 10 and 11 were dropped (P51). What remains:
- The owner's browser checks of phases 0 to 13.
- The alerts of phase 9, once the provider is chosen (P55).
- The `institutes` menu entry, still a placeholder (the institutes are deferred, P23).
