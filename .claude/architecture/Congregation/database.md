# Congregation Service - Database

> **Scope:** The SQL Server side of the Congregation microservice - its schema (Congregation), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Congregation; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `CatholicConnect` through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework); the development database is `optionccom_parish` (the same database as Diocese and Parish; connection through the environment variable `ConnectionStrings__ConnString`) |
| Schema | `Congregation` (created by `Source/Database/2.Script/440_Congregation_Schema.sql`, RC10, 2026-11-23) |
| Common objects | an object used by two or more services stays in `dbo` (rule 0.25): the congregation tables (including `dbo.CongregationUser`, `dbo.CongregationPasswordReset`), `dbo.usp_CongregationUser_Manage` (ParishAcutis onboarding + Congregation `User`), `dbo.usp_CongregationReport_Get` (Diocese `CongregationReport` + Congregation `Report`); the procedures and the function used only by this service are in `Congregation` |
| Script names | `{NNN}_Congregation_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script). RC10: 440 to 454 |

## 2. Objects of this service

**In `objects.md` next to this file: the `Congregation` schema objects and the `dbo` objects this service calls, with the script of each.**

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` | empty; every statement is a procedure |
| `StoredProcedure.cs` | `AuthenticationManage`, `PasswordResetManage`, `PortalManage`, `HouseManage`, `MemberManage`, `FormationManage`, `AssignmentManage`, `AbsenceManage`, `WorkManage`, `ParishManage`, `ModuleRightManage` (all `Congregation.usp_*`), `CongregationUserManage` (`dbo.usp_CongregationUser_Manage`). The report procedure is DPCommon's `StoredProcedure.CongregationReportGet` |
| `Params.cs` | `Params.Common` (`ActionId`, paging, the scope `CongregationId`, `ProvinceId`, `HouseId`, `PortalRole`, `PresenceId`, `MemberId`, the shared field, password and token names, `FeatureId`, `RoleId`) and one class per controller whose procedure takes its own parameters: `House`, `Member`, `Formation`, `Assignment`, `Absence`, `Work`, `Parish`, `User` |
| `Constants/` | `CongregationPortalLimits.cs` (the portal limits, for example the 7-day invite; keeps its name because DPCommon has `CongregationLimits`), `AuthenticationLimits.cs`, `PasswordResetLimits.cs` |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call). The bodies of 443 to 453 are the live definitions of the `dbo` procedures of RC6 to RC8 (plan checks of RC6 and RC7 apply unchanged).

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable: `Congregation_audit_log`, `Congregation_error_logs`, `Congregation_warning_logs`, `Congregation_debug_logs`. They are never read by the application.

## 5. Open items

- **Script `454_dbo_CongregationPortal_Drop.sql` is written, not applied** (RC10, 2026-11-23): it drops the 10 old `dbo` procedures (`usp_CongregationAuthentication_Manage`, `usp_CongregationPasswordReset_Manage`, `usp_CongregationPortal_Manage`, `usp_CongregationPortal{House,Member,Formation,Assignment,Absence,Work,Parish}_Manage`) and `dbo.fn_CongregationPortalScope`. The agent's environment refused the DROP on the shared database (permission); the owner applies it twice after review. Until then the `dbo` copies are dead code that nothing calls, and `db-test-440-congregation-schema.sql` answers 24 / 26.
- Pilot, Staging and Live have not received scripts 440 to 454.
- Inherited from RC6 (`../Diocese/database.md`): the dashboard in-formation count (`Congregation.usp_Portal_Manage` 1) costs about 5 reads per Active member not perpetually professed (2.2 s for one congregation of 100,000 members); the optional INCLUDE index on `dbo.ReligiousPersonFormation` would cut it.

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/schema-index.md` (counts and script name of this schema) and, for a new rule, `../Platform/database.md` sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md`.
