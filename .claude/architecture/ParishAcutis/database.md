# Parish Acutis Service - Database

> **Scope:** The SQL Server side of the Parish Acutis microservice - its schema (ParishAcutis), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Parish Acutis; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `optionccom_parish` on the development server (the committed placeholder name is `CatholicConnect`) through `ConnectionStrings:ConnString`, held in the API user-secrets (`IDapperHandler`, stored procedures only, no Entity Framework) |
| Schema | `ParishAcutis` (created by `Source/Database/2.Script/001_dbo_Schemas.sql`; applied to the development database on 2026-11-09; 4 tables, 9 procedures and 1 table type since scripts 020 to 038) |
| Common objects | an object shared by all services is created in `dbo`, never in `ParishAcutis` |
| Script names | `{NNN}_{ParishAcutis}_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script) |

## 2. Objects of this service

**Moved to `objects.md` next to this file (same text, 2026-11-17, so that this note stays short): the inventory of tables, columns, procedures, table types, seed rows and data-layer constants, with the script of each. Open it when you add or change a database object or call a procedure; a change of that kind is made there.**

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.ParishAcutis.Infrastructure.QueryText`) | empty; (still empty after phase 10) ; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | `AuthenticationGetUser`, `AuthenticationChangePassword`, `ModuleRightGetAccess`, `UserManage`, `LookupManage`, `SupportDataManage`, `DioceseManage`, `ParishManage`, `UserRightManage` (schema-qualified) and the table type name `UserRightType` |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`, `Email`, `UpdatedBy`, `CreatedBy`, `Id`, `RoleId`, `Password`, `CountryId`, `Name`, `City`, `StateId`, `ZipCode`, and since phase 4 the ones the diocese and parish procedures share: `Code`, `StartedOn`, `EstablishedOn`, `AddressLine1`, `AddressLine2`, `Mobile`, `Website`, `LogoFileName`, `RemoveLogo`, `AdminEmail`, `AdminFirstName`, `AdminLastName`, `AdminGender`), `DioceseId` (since phase 5: the parish and the user rights procedures share it), `Params.UserRight` (`PortalId`, `Rights`), `Params.Authentication` (`UserId`, `FeatureId`), `Params.User` (names, phones, address lines, `IsActive`, `PhotoFileName`, `RemovePhoto`), `Params.SupportData` (`SupportDataId`), `Params.Diocese` (`Motto`, `Phone`, `Fax`, `IsClosed`, and since script 152 `LegacyDioceseId`, `LegacyUserId`), `Params.Parish` (`DioceseId`, `Patron`, `Landline`, `IsMemberRegistrationEnabled`, `PastorId`, `AssociatePastorIds`, `AssistantPastorIds`) and an empty `Params.ParishAcutis` |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `ParishAcutis_audit_log`, `ParishAcutis_error_logs`, `ParishAcutis_warning_logs`, `ParishAcutis_debug_logs`. They are never read by the application.

## 5. Open items

- The domain of this service is the legacy Acutis portal; the tables of the next phases (user profile, liturgy readings, rights procedures, the cross-diocese procedures) are designed in `.claude/phases/ParishAcutis/phase-*/PHASE.md`. The decisions are defaults taken, not confirmed by the owner (`Doc/Migration/ParishAcutis/README.md` section 3).
- Scripts are applied with `sqlcmd -C -I -b` (the `-I` flag is needed for the filtered indexes); the next free script number is the highest file in `Source/Database/2.Script` + 1 (**153** on 2026-11-19, after Diocese script 152; re-check the other branches before taking one; the sequence is shared by the Diocese, ParishAcutis, Parish and Event work, and 067 to 079 are each used twice, see the script README); the latest ParishAcutis scripts are 067 to 072 and 075; script `152_dbo_Diocese_LegacyLink.sql` (Diocese phase 11, owner decision O15) re-creates `ParishAcutis.usp_Diocese_Manage` as version 4 (`objects.md`). Scripts 036 to 039 were applied to the development database on 2026-11-10, twice each. `dbo.Parish.StateId` is nullable since script 037 (a parish of a country without states has no state); the Diocese procedure `Diocese.usp_Parish_Manage` (script 039) therefore reads the state with a `LEFT JOIN`.

Phase 10 (2026-11-23): `StoredProcedure.CfrSyncManage`, `Params.CfrSync` and script `158_ParishAcutis_CfrSync.sql` (`CfrSyncAudit`, `vw_CfrSyncSource`, `vw_CfrSyncLatest`, `usp_CfrSync_Manage` ActionId 1 to 5, menu feature 10) were added; applied twice to the scratch copy `optionccom_parish_local` only. The next free script number is **159** (re-check `origin/dev`, which holds up to `157_dbo_LegacySyncQueue.sql`). Details: `objects.md`.

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/database.md` section 2.0 (counts and script name of this schema) and, for a new rule, sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md`.
