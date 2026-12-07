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
| `StoredProcedure.cs` | `AuthenticationManage`, `PasswordResetManage`, `PortalManage`, `HouseManage`, `MemberManage`, `FormationManage`, `AssignmentManage`, `AbsenceManage`, `ParishManage`, `ModuleRightManage` (all `Congregation.usp_*`), `CongregationUserManage` (`dbo.usp_CongregationUser_Manage`); `WorkManage` removed in Institutions IN1. The report procedure is DPCommon's `StoredProcedure.CongregationReportGet`; the institution register procedures are DPCommon's `StoredProcedure.InstitutionManage` / `InstitutionParishManage` |
| `Params.cs` | `Params.Common` (`ActionId`, paging, the scope `CongregationId`, `ProvinceId`, `HouseId`, `PortalRole`, `PresenceId`, `MemberId`, the shared field, password and token names, `FeatureId`, `RoleId`) and one class per controller whose procedure takes its own parameters: `House`, `Member`, `Formation`, `Assignment` (since Institutions IN1 `InstitutionId` and `InstitutionJobRoleId` instead of `WorkId` and `ParishInstitutionId`), `Absence`, `Parish`, `User` (`Params.Work` removed in IN1) |
| `Constants/` | `CongregationPortalLimits.cs` (the portal limits, for example the 7-day invite; keeps its name because DPCommon has `CongregationLimits`), `AuthenticationLimits.cs`, `PasswordResetLimits.cs` |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call). The bodies of 443 to 453 are the live definitions of the `dbo` procedures of RC6 to RC8 (plan checks of RC6 and RC7 apply unchanged).

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable: `Congregation_audit_log`, `Congregation_error_logs`, `Congregation_warning_logs`, `Congregation_debug_logs`. They are never read by the application.

## 5. Open items

- **Seminaries (2026-11-30, Seminary Portal owner side; inventory row in `objects.md`):** `627_Congregation_ModuleFeature_Seminaries.sql` (menu row 15, default right Provincial Read/Write only; owner approved) is **applied** to the development database (2026-12-01, with the Seminary scripts 612 to 635, run twice, clean); the page calls `Seminary.usp_OwnerSeminary_Manage` of script 625 (`../Seminary/database.md`), not a procedure of this schema.
- **Script `454_dbo_CongregationPortal_Drop.sql` is written, not applied** (RC10, 2026-11-23): it drops the 10 old `dbo` procedures (`usp_CongregationAuthentication_Manage`, `usp_CongregationPasswordReset_Manage`, `usp_CongregationPortal_Manage`, `usp_CongregationPortal{House,Member,Formation,Assignment,Absence,Work,Parish}_Manage`) and `dbo.fn_CongregationPortalScope`. The agent's environment refused the DROP on the shared database (permission); the owner applies it twice after review. Until then the `dbo` copies are dead code that nothing calls, and `db-test-440-congregation-schema.sql` answers 24 / 26.
- Pilot, Staging and Live have not received scripts 440 to 454.
- **Institutions IN1 (2026-12-01): scripts 698 to 716 are written, NOT applied** (no database in the session; run in number order after 619 to 626, 716 last; `Source/Database/2.Script/README.md`). For this service: 700 renames menu row 8 Works to Institutions (`/institutions`, rights kept, after 441), 704 `Congregation.usp_Assignment_Manage` v3 (kind 2 = Institution, kind 3 refused, action 8 job roles), 716 drops `Congregation.usp_Work_Manage` with the old work tables. The congregation-side `dbo` procedures re-created by IN1 (703, 705, 712 to 715) are in `objects.md`. DB tests (not run): `Source/Tests/Database/Institution/phase-1-switch-over/db-test-698-699-scope.sql`, `db-test-701-705-assignments.sql`, `db-test-706-715-procedures.sql`.
- **Institutions IN4 / IN5 (2026-12-02 to 04):** no script of this schema; the two report controllers call the `dbo` procedures `dbo.usp_InstitutionReport_Get` (733) and `dbo.usp_InstitutionCompliance_Get` (749) through DPCommon with the congregation caller (`CongregationId`, `ProvinceId`, `HouseId` of the token), both **written, NOT applied**; no menu script (feature 8 Institutions, Provincial only). Inventory: `../Diocese/objects.md`.
- Inherited from RC6 (`../Diocese/database.md`): the dashboard in-formation count (`Congregation.usp_Portal_Manage` 1) costs about 5 reads per Active member not perpetually professed (2.2 s for one congregation of 100,000 members); the optional INCLUDE index on `dbo.ReligiousPersonFormation` would cut it.

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/schema-index.md` (counts and script name of this schema) and, for a new rule, `../Platform/database.md` sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md`.

- Search on every shown column (2026-11-25, owner request, written, NOT applied; no secret is available to the author): scripts `540_dbo_Congregation_SearchAllColumns.sql` (`dbo.usp_Congregation_Manage` v4, ActionIds 5 and 6), `541_dbo_CongregationProvince_SearchAllColumns.sql` (`usp_CongregationProvince_Manage` v3, ActionId 5), `542_dbo_CongregationRequest_SearchAllColumns.sql` (`usp_CongregationRequest_Manage` v5, ActionId 5), `543_dbo_CongregationUser_SearchAllColumns.sql` (`usp_CongregationUser_Manage` v2, ActionId 5), `544_Congregation_PortalHouse_SearchAllColumns.sql` (`Congregation.usp_Portal_Manage` v4 ActionIds 2 and 4, `usp_House_Manage` v2 ActionId 5), `545_Congregation_WorkParish_SearchAllColumns.sql` (`usp_Work_Manage` v2 ActionIds 5 and 6, `usp_Parish_Manage` v2 ActionId 1), `546_Congregation_Member_SearchAllColumns.sql` (`usp_Member_Manage` v2, ActionId 5), `547_Congregation_Formation_SearchAllColumns.sql` (`usp_Formation_Manage` v2, ActionId 5), `548_Congregation_Assignment_SearchAllColumns.sql` (`usp_Assignment_Manage` v2, ActionId 6) and `549_Congregation_Absence_SearchAllColumns.sql` (`usp_Absence_Manage` v2, ActionId 6). Each grid matches every column it shows (names, joined diocese/province/house/country names, kind and status texts, Yes/No, dates as MM/DD/YYYY, counts), anywhere in the text and in any case; the typed text is trimmed and its % _ [ are escaped; the page and the count use the same predicate (same approach as script 168). Not changed: the dbo procedures called by the Diocese portal (`usp_CongregationPresence/House/Member/Assignment/Work/Parish/Approval/ParishView/Report`), which belong to the Diocese grids. Largest lists to check on realistic volume: Members (`546`), Assignments (`548`). Check: `Source/Tests/Database/ReligiousCongregation/search-all-columns/db-test-540-549-search-all-columns.sql` (read only).
- No Diaconate in the portal formation (2026-11-27, owner, written, NOT applied): `618_Congregation_Formation_NoDiaconate.sql` (`usp_Formation_Manage` v3, after 547). Action 3 leaves out `dbo.FormationStage` 17 Diaconate; action 4 answers -6 for stage 17 on a new row or a row changed to it (a row already holding 17 stays editable). Reason: the congregation keeps religious-life formation, ordination belongs to the Seminary module (same go-live day). `dbo.FormationStage` row 17 is not changed: the shared list still serves the Religious Men, Seminarians and Pastors pages until the religious / priestly stage split is agreed with the Seminary module (open item). The Diocese congregation Formation tab filter (`dbo.usp_CongregationFormation_Manage` 3) is unchanged.
