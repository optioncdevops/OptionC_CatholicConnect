# Job Portal Service - Database

> **Scope:** The SQL Server side of the Job Portal microservice - its schema (JobPortal), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Job Portal; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework): `optionccom_parish` in Development; `CatholicConnect` placeholder in Pilot, Staging and Live |
| Schema | `JobPortal` (created by `Source/Database/2.Script/672_JobPortal_Schema.sql`, re-runnable; **not applied to any database yet**; no object of this schema yet) |
| Common objects | an object shared by all services is created in `dbo`, never in `JobPortal` |
| Script names | `{NNN}_JobPortal_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script) |

## 2. Objects of this service

| Kind | Objects |
|---|---|
| Tables | none yet |
| Stored procedures | none yet (`JobPortal.usp_{Feature}_Manage`, one per feature, selected by `@ActionId`; or `JobPortal.usp_{Feature}_{Purpose}`) |
| Functions, views | none yet |
| Seed rows | none yet |

Add a row per object when its script is written: name, script file, columns or `ActionId` values, indexes, and the repository that calls it. The `ActionId` value is always a `DefaultNumber` member (1, 2, 3, ... with no gap and no reuse).

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.JobPortal.Infrastructure.QueryText`) | empty; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | empty; schema-qualified procedure names |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`) and an empty `Params.JobPortal` |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (Development: `audits`): `JobPortal_audit_log`, `JobPortal_error_logs`, `JobPortal_warning_logs`, `JobPortal_debug_logs`. They are never read by the application.

## 5. Open items

- Script `672_JobPortal_Schema.sql` is written and not applied: apply it to the development database before the first JobPortal object is created.
- The planned tables (2026-12-03, none created yet) are in `Doc/Migration/JobPortal/README.md` section 4: `Account`, `PosterRole`, `EmploymentType`, `Job`, `JobAudience` (the visibility rule, `fn_VisibleJob`), `Application`, `ApplicationHistory`, `ApplicationMessage`, `ApplicationFile`, all in schema `JobPortal`; phases `.claude/phases/JobPortal/PHASES.md`, scripts from `674`. Nothing is planned in `dbo`; `optionccom_ed` is read only (organizations and their users).

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/schema-index.md` (counts and script name of this schema) and, for a new rule, `../Platform/database.md` sections 3 and 6, plus the script index in `Source/Database/2.Script/README.md`.
