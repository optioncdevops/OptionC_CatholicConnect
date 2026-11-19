# Diocese Service - Database

> **Scope:** The SQL Server side of the Diocese microservice - its schema (Diocese), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Diocese; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `CatholicConnect` through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework); the development database is `optionccom_parish` (connection in the API user-secrets) |
| Schema | `Diocese` (created by `Source/Database/2.Script/001_dbo_Schemas.sql`; scripts 001 to 011 applied to the development database on 2026-11-09) |
| Common objects | an object shared by all services is created in `dbo`, never in `Diocese` |
| Script names | `{NNN}_{Diocese}_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script) |

## 2. Objects of this service

**Moved to `objects.md` next to this file (same text, 2026-11-17, so that this note stays short): the inventory of tables, columns, procedures, table types, seed rows and data-layer constants, with the script of each. Open it when you add or change a database object or call a procedure; a change of that kind is made there.**

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` | empty; every statement is a procedure |
| `StoredProcedure.cs` | `AuthenticationGetUser`, `AuthenticationChangePassword`, `ModuleRightGetAccess`, `DioceseGetProfile`, `DioceseGetOptions`, `DioceseUpdateProfile`, `VicariateManage`, `ParishManage`, `MissionParishManage` |
| `Params.cs` | `Params.Common` (`ActionId`, paging, `DioceseId`, `UpdatedBy`, `Name`, `Email`, `Mobile`, `StartedOn`, `EstablishedOn`, `Notes`), `Params.Authentication`, `Params.Diocese`, `Params.Vicariate`, `Params.Parish`, `Params.MissionParish` (`Params.Common` also holds the address and contact names both parish procedures share) |
| Phase 8 additions | `StoredProcedure.AnnouncementManage`, `BishopMessageManage`; `Params.Announcement` (`Content`, `DateFrom`, `DateTo`, `Audiences`, `FromDate`, `ToDate`), `Params.BishopMessage` (`Message`) and `Params.Common.CallerId`; `Constants/AnnouncementLimits.cs`, `Constants/BishopMessageLimits.cs` (since 2026-11-17: `MessageMaxLength` 20000 and `UnboundedTextSize` -1, script 120; the repository passes size -1 for the nvarchar(max) `@Message`) |
| Phase 9 additions | `StoredProcedure.DashboardGet`, `ReportManage`, `CustomReportManage`, `CustomReportRun`; `Params.Dashboard` (`AnnouncementIds`), `Params.Report` (`InstituteId`), `Params.CustomReport` (`TypeId`, `Columns`), `Params.Common.FromDate` and `ToDate` (moved from `Params.Announcement`: two controllers use them); `Constants/CustomReportLimits.cs` (name 100, description 500, at most 40 columns, the `CustomReportType` enum), `Constants/DashboardLimits.cs` |
| `Constants/DioceseLimits.cs` | the field limits (equal to the column sizes) used for the validators and the `size:` of string parameters |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `Diocese_audit_log`, `Diocese_error_logs`, `Diocese_warning_logs`, `Diocese_debug_logs`. They are never read by the application.

## 5. Open items

- The tables of the later phases (settings screen, imports, members, ministries, administration, reports) are designed with each phase; the checklist is `Doc/Migration/DiocesePortal/MAPPING.md`.
- Pilot, Staging and Live have not received the scripts yet.
- The members of a ministry body are diocese accounts only; `dbo.ReligiousPerson` (branch `origin/rea_diocese`) is not in this branch's scripts, so a `ReligiousPersonId` column and the person-type rule wait for the merge.
- Phase 6 (2026-11-14) plan check at 100,000 rows (`Source/Tests/Database/Diocese/phase-6-ministry-activity/db-plan-090-activity.sql`): the first run of the activity list at page 5,000 cost 156,421 reads because of a redundant `DioceseId` predicate in the list and count paths; without it 1,073 reads (21 ms). A DioceseId predicate on a child table that is already reached through an owner key of the same diocese is a scan risk: leave it out of the paged path. `db-test-090-activity.sql` (347 cases, 8 throw cases) tests every action and code in rolled-back transactions.
- The delete of a ministry body with live activities or minutes of meeting is refused since script 093 (phase 5 left it open); a program with live activities is refused by `usp_Program_Manage` action 3 (-4).
- Phase 7 (2026-11-16) plan check at 100,000 rows (`Source/Tests/Database/Diocese/phase-7-administration/db-plan-094-administration.sql`, rolled back): see `TEST.md` of that phase for the reads. Script 095 adds `UX_Role_DioceseId_Name`. The four global lists of Data Acquisition are read only; making them editable per diocese needs a `DioceseId` column and a change to every picker (open question for the owner).

- Phase 9 (2026-11-16) plan check at 100,000 rows (`Source/Tests/Database/Diocese/phase-9-dashboard-and-reports/db-plan-101-103.sql`, one diocese holding 100,000 pastors, 100,000 staff, 100,000 religious people, 20,000 parishes, 100,000 postings and 100,000 custom reports, rolled back) found three defects, each fixed in a new script: the dashboard birthdays read the whole 31-day window and probed `Diocese.Staff` per row (844 ms; 104 to 106), the transfer list joined three tables for every posting before the sort (588 to 2,167 ms; 104), the custom report list sorted by the persisted computed `Code` read and sorted the whole index (262 ms; 107 and 108). Lessons: a table variable that drives a seek needs `OPTION (RECOMPILE)` and sometimes `FORCE ORDER, LOOP JOIN`; an `ORDER BY` on a persisted computed column must not be wrapped in a `CASE` or followed by a second key when the column is already unique; a page of postings belongs to a diocese through its pastor's account, not through a join of the parish. Remaining volume costs, stated in `TEST.md`: the custom report run for Pastor and Staff is two reads of the 100,000 accounts of one diocese (390 to 593 ms).
- Rich text (2026-11-17): script `120_Diocese_BishopMessage_RichText.sql` widens `Diocese.BishopMessage.Message` to nvarchar(max) and re-creates `Diocese.usp_BishopMessage_Manage` with `@Message nvarchar(max)` (same body, ActionIds 1 and 2, result 1). The `History` columns (`dbo.Diocese`, `dbo.Parish` for parishes and mission parishes) and the `@History` parameters of `Diocese.usp_Diocese_Manage`, `usp_Parish_Manage` and `usp_MissionParish_Manage` were already nvarchar(max), and the repositories pass `SqlSize.Max`, so sanitised HTML is not cut. The dashboard procedures read `Message` as it is. Not yet applied to the shared development database from this change (checked by reading the scripts only); run it twice with `sqlcmd -C -I -b`.
- Open (phase 9): the institute of a religious man or woman has no column on `dbo.ReligiousPerson` (the legacy `DioInstituteId`), so the institute members and member counts cover pastors only; the members of an institution are counted, not listed.

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/database.md` section 2.0 (counts and script name of this schema) and, for a new rule, sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md`.
