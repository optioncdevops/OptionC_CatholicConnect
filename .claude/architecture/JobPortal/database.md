# Job Portal Service - Database

> **Scope:** The SQL Server side of the Job Portal microservice - its schema (JobPortal), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Job Portal; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework): `optionccom_parish` in Development; `CatholicConnect` placeholder in Pilot, Staging and Live |
| Schema | `JobPortal` (created by `Source/Database/2.Script/672_JobPortal_Schema.sql`, re-runnable; applied twice to the development database `optionccom_parish` on 2026-12-03, not to Pilot, Staging or Live) |
| Second database | `ConnectionStrings:EdConnString` (`IEdDapperHandler`): `optionccom_ed`, **read only** (since JP0): `QueryText.OrganizationUsersByEmail` reads `dbo.UserDetails` and `dbo.Organizations` there at sign-in. Nothing is created or written in `optionccom_ed` |
| Common objects | an object shared by all services is created in `dbo`, never in `JobPortal` |
| Script names | `{NNN}_JobPortal_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script) |

## 2. Objects of this service

| Kind | Objects |
|---|---|
| Tables | `JobPortal.Account` (script `674`, phase JP0): one row per source account that signed in through CFR: `Email`, `SourceKind` (1 `dbo.UserDetails`, 2 `Parish.Member` with no sign-in row, 3 an organization user of `optionccom_ed`), `SourceId`, names, `SourceRoleId`, `PortalRole` (1 Job Seeker, 2 Diocese Poster, 3 Parish Poster, 4 Organization Poster), `DioceseId` / `VicariateId` / `ParishId` (foreign keys to `dbo.Diocese`, `dbo.Vicariate`, `dbo.Parish`), `OrganizationId` / `OrganizationName` (no foreign key: another database), `IsAdult`, `IsActive`, `LastSignInAt`, `CreatedAt`, `UpdatedAt`; no password; indexes `UX_Account_SourceKind_SourceId`, `IX_Account_Email` (INCLUDE `IsActive`), filtered `IX_Account_DioceseId`, `IX_Account_VicariateId`, `IX_Account_ParishId`. `JobPortal.PosterRole` (`674`): `SourceKind`, `UnitKind` (1 diocese, 2 parish, 3 organization), `RoleId`, `UX_PosterRole_SourceKind_UnitKind_RoleId` |
| Stored procedures | `JobPortal.usp_Account_Manage` (`674`, re-created by `675`, `AuthenticationRepository`): 1 sign-in sync of every account of `@Email` (`@OrganizationUsers` JSON from `optionccom_ed`; one transaction; sources gone are set inactive; stamps `LastSignInAt` on the first account, the session start), 2 get one current account, 3 the current accounts sharing the e-mail of `@Id`; every result has `SessionStartedAt` (the last launch of the e-mail). 674's ActionId 4 (record the sign-in) was removed by 675 (development only); the ActionId meanings are a recorded deviation (`known-deviations.md`) |
| Functions, views | `JobPortal.fn_AccountCurrent()` (`675`, inline table-valued): the active accounts whose source still qualifies (source 1: the `dbo.UserDetails` row is active, unlocked, not deleted, with the same e-mail, role and parish; source 2: the parishioner still has no sign-in row, is active, not archived, in the same parish, with the e-mail as own or as head of an active family; source 3: not joinable, checked at each launch), with the place names and `SessionStartedAt`; used by ActionIds 1 to 3 |
| Seed rows | `JobPortal.PosterRole` (`674`): the JP-Q1 proposal, on hold for the owner: diocese Admin (1), parish Admin (1) and Pastor (6), organization Admin (Donor `DMSRoleId` 2) |

Add a row per object when its script is written: name, script file, columns or `ActionId` values, indexes, and the repository that calls it. The `ActionId` value is always a `DefaultNumber` member (1, 2, 3, ... with no gap and no reuse).

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.JobPortal.Infrastructure.QueryText`) | `OrganizationUsersByEmail` (run on `optionccom_ed` through `IEdDapperHandler`; the e-mail is passed as varchar(255) because the column is varchar(50) and a shorter parameter would truncate into a false match) |
| `StoredProcedure.cs` | `AccountManage` = `JobPortal.usp_Account_Manage` |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`), an empty `Params.JobPortal`, `Params.Authentication` (`Id`, `Email`, `OrganizationUsers`) |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (Development: `audits`): `JobPortal_audit_log`, `JobPortal_error_logs`, `JobPortal_warning_logs`, `JobPortal_debug_logs`. They are never read by the application.

## 5. Open items

- Scripts `672`, `674` and `675` are applied to the development database only; apply them to Pilot, Staging and Live with the release.
- `EdConnString` in Pilot, Staging and Live should use a login with read rights only on `dbo.UserDetails` and `dbo.Organizations` of `optionccom_ed` (JP0 security review): the code only reads, but nothing in the database enforces it.
- `Parish.Member` has no index on `Email`, so the parishioner lookup of the sign-in reads that table; an index `IX_Member_Email` belongs to the Parish schema and is asked of the Parish owner (rule 0.25: JobPortal creates nothing in another schema).
- The 100,000-row plan check is not waived for this service; `674` and `675` have no list (every action reads by a key or by e-mail), so the first plan check is the job list of JP1.
- The planned tables of the later phases are in `Doc/Migration/JobPortal/README.md` section 4: about 30 tables in schema `JobPortal` (accounts and poster roles, employers, jobs with screening questions and `JobAudience` for the visibility rule `fn_VisibleJob`, the seeker profile and résumé library, saved jobs, applications with answers, history, files, messages and interviews, notices, job alerts, invitations); phases `.claude/phases/JobPortal/PHASES.md`, scripts from `674`. Nothing is planned in `dbo`; `optionccom_ed` is read only (organizations and their users).

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/schema-index.md` (counts and script name of this schema) and, for a new rule, `../Platform/database.md` sections 3 and 6, plus the script index in `Source/Database/2.Script/README.md`.
