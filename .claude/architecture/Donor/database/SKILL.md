---
name: donor-database-architecture
description: The SQL Server side of the Donor microservice - its schema (Donor), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Donor; update it in the same change.
---

# Donor Service - Database

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database/SKILL.md` and `Source/Database/README.md`; the service code is `backend/SKILL.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | **`optionccom_ed`** on the development server (owner decision 2026-11-14), through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework). Donor has nothing to do with `optionccom_parish` and reads nothing from it; the committed name `CatholicConnect` stays a placeholder and the real value comes from user secrets or the environment |
| Legacy database | `optionccom_catholicsoft` (the EcoSystem / EDV database of the legacy DonorManagement area), read only |
| Schema | `Donor`. Script `001_dbo_Schemas.sql` created it in `optionccom_parish` on 2026-11-09; it still has to be created in `optionccom_ed` (no object of this schema exists yet) |
| Common objects | an object shared by all services is created in `dbo`, never in `Donor` |
| Script names | `{NNN}_{Donor}_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script) |

## 2. Objects of this service

| Kind | Objects |
|---|---|
| Tables | none yet |
| Stored procedures | none yet (`Donor.usp_{Feature}_Manage`, one per feature, selected by `@ActionId`; or `Donor.usp_{Feature}_{Purpose}`) |
| Functions, views | none yet |
| Seed rows | none yet |

Add a row per object when its script is written: name, script file, columns or `ActionId` values, indexes, and the repository that calls it. The `ActionId` value is always a `DefaultNumber` member (1, 2, 3, ... with no gap and no reuse).

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.Donor.Infrastructure.QueryText`) | empty; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | empty; schema-qualified procedure names |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`) and an empty `Params.Donor` |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `Donor_audit_log`, `Donor_error_logs`, `Donor_warning_logs`, `Donor_debug_logs`. They are never read by the application.

## 5. Open items

- The domain objects of this service (what it carries, who owns it) are to be supplied by the owner before any table is designed.
- Which objects are common to all services (and so go in `dbo`) is still to be decided.
- Own database `optionccom_ed`, unrelated to `optionccom_parish` (owner 2026-11-14): every object Donor needs, its `dbo` objects included, is created there. Donor is a separate system with its own users and organisations; its only link is users shared with Event (owner 2026-11-14). The script folder and numbering for `optionccom_ed` are open (`.claude/phases/Donor/PHASES.md`, open item 6).

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../../Platform/database/SKILL.md` section 2.0 (counts and script name of this schema) and, for a new rule, sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md`.
