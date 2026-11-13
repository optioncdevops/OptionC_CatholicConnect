---
name: event-database-architecture
description: The SQL Server side of the Event microservice - its schema (Event), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Event; update it in the same change.
---

# Event Service - Database

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database/SKILL.md` and `Source/Database/README.md`; the service code is `backend/SKILL.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `CatholicConnect` through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework) |
| Schema | `Event` (created by `Source/Database/2.Script/001_dbo_Schemas.sql`; applied to the development database on 2026-11-09; the first objects are scripts 078 and 079) |
| Common objects | an object shared by all services is created in `dbo`, never in `Event` |
| Script names | `{NNN}_{Event}_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script) |

## 2. Objects of this service

| Kind | Objects |
|---|---|
| Tables | `Event.ModuleFeature` (the menu: 28 rows, ids 1 to 22 = `EventFeature`, 31 to 36 = section headers), `Event.ModuleRight` (the access of a role to a feature; `ParishId` NULL = the default of the role, a parish row wins; 110 default rows for the roles 1, 6, 7, 11, 12); column `dbo.UserDetails.HasEventPortalAccess` (script 077) |
| Stored procedures | `Event.usp_Authentication_GetUser` (account, held roles and menu in three result sets; the password is compared in SQL Server), `Event.usp_ModuleRight_GetAccess` (0 Deny, 1 Read/Write, 2 Read Only, re-reads the account), `Event.usp_Authentication_ChangePassword` (checks the current password, encrypts the new one); all in script 079. Later features: `Event.usp_{Feature}_Manage` selected by `@ActionId`, or `Event.usp_{Feature}_{Purpose}` |
| Functions, views | none yet |
| Seed rows | none yet |

Add a row per object when its script is written: name, script file, columns or `ActionId` values, indexes, and the repository that calls it. The `ActionId` value is always a `DefaultNumber` member (1, 2, 3, ... with no gap and no reuse).

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.Event.Infrastructure.QueryText`) | empty; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | `AuthenticationGetUser`, `AuthenticationChangePassword`, `ModuleRightGetAccess` |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`, `ParishId`, `RoleId`, `UpdatedBy`, `Email`), `Params.Authentication` (`UserId`, `FeatureId`, `Password`, `CurrentPassword`, `NewPassword`) and an empty `Params.Event` |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `Event_audit_log`, `Event_error_logs`, `Event_warning_logs`, `Event_debug_logs`. They are never read by the application.

## 5. Open items

- The domain tables come with the phases of `.claude/phases/Event/PHASES.md` (phase 1 support data, phase 2 `dbo.Event` shared with Donor, decision EV4 of `Doc/Migration/Event/README.md`).
- Scripts 077 to 079 were applied twice to a local scratch database (`CcEventScratch`, LocalDB) on 2026-11-13; the development database `optionccom_parish` was not reachable from the session and still needs them.

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../../Platform/database/SKILL.md` section 2.0 (counts and script name of this schema) and, for a new rule, sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md`.
