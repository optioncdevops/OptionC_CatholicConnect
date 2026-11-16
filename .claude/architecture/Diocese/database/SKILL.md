---
name: diocese-database-architecture
description: The SQL Server side of the Diocese microservice - its schema (Diocese), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Diocese; update it in the same change.
---

# Diocese Service - Database

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database/SKILL.md` and `Source/Database/README.md`; the service code is `backend/SKILL.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `CatholicConnect` through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework); the development database is `optionccom_parish` (connection in the API user-secrets) |
| Schema | `Diocese` (created by `Source/Database/2.Script/001_dbo_Schemas.sql`; scripts 001 to 011 applied to the development database on 2026-11-09) |
| Common objects | an object shared by all services is created in `dbo`, never in `Diocese` |
| Script names | `{NNN}_{Diocese}_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script) |

## 2. Objects of this service

Decision D2 of `Doc/Migration/DiocesePortal/README.md`: master data every service needs is in `dbo`, what only the Diocese portal uses is in `Diocese`. Procedures used only by this service are in `Diocese` even when they read `dbo` tables. Keys are `int IDENTITY` (reference lists keep the legacy ids); audit columns `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt` (`datetime2`, UTC), `IsDeleted` soft delete.

| Kind | Object | Script | Notes |
|---|---|---|---|
| Table (dbo) | `dbo.Diocese` (shared columns added by the ParishAcutis phase 3, scripts `028`, `031`) | `028_dbo_Diocese_AdminUser.sql`, `031_dbo_Diocese_ListIndexes.sql` | new column `AdminUserId` (the portal administrator account created by the Acutis administrators, FK to `dbo.UserDetails`; **not** `AdministratorId`, the administrator person chosen on Diocese Details); unique `UX_Diocese_Name` (name among dioceses that are not deleted): the Diocese Details update (`usp_Diocese_UpdateProfile`) checks the name since script `035` (a duplicate answers -4, HTTP 409 in this service); list indexes `IX_Diocese_List*`. ParishAcutis also writes `Diocese.DioceseSetting` and `Diocese.ModuleRight` when it creates a diocese (default matrix `ParishAcutis.DioceseDefaultRight`) |
| Table (dbo) | `dbo.Country`, `dbo.State` | `002_dbo_Reference.sql` | reference lists seeded from the legacy database (232 countries, 69 states, legacy ids); script `026` adds the audit columns `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt` (NULL for the seeded rows) and the unique `UX_State_CountryId_Name`; the Acutis Data Acquisition screen adds, renames and deletes rows (delete refused while anything refers to them) |
| Table (dbo) | `dbo.Diocese` | `003_dbo_Diocese.sql` | one row per diocese; `UX_Diocese_Code` (filtered), FKs to state, country and (005) the bishop, secretary, vicar general, administrator accounts |
| Table (dbo) | `dbo.Role` | `004_dbo_Role.sql` | seeded with the active legacy roles and their ids (1 Admin, 4 Bishop, 5 Vicar General, 6 Pastor, 7 Staff, 8 Religious Men, 9 Religious Women, 10 Member, 11 Associate Pastor, 12 Assistant Pastor, 15 to 22 ministry positions, 35 Seminarian); `RoleType` 0 every portal, 1 diocese, 2 parish (check constraint extended by `026_dbo_SupportData_Schema.sql`, used by the Acutis Data Acquisition screen), 3 ministry position, 4 Acutis (`019`); `DioceseId` for a diocese's own roles; unique role names per type among the global roles (`UX_Role_RoleType_Name`, script `026`) |
| Table (dbo) | `dbo.UserDetails`, `dbo.UserRole` | `005_dbo_UserDetails.sql` | sign-in accounts of every portal; `UX_UserDetails_Email` (filtered, covering the sign-in look-up); `PasswordEncrypted` = the password encrypted in SQL Server (script `042`), NOT NULL since script `050` (accounts without a password got the default password `DefaultUserPassword`); named `dbo.UserAccount` until 2026-11-11 (renamed by the first batches of `005`); `PasswordEncrypted` is the column right after `Email`; `PasswordHash` removed on 2026-11-11 (script `005` no longer creates it, script `050` rebuilt the older table without it); no trigger (the legacy EDV / SSO sync is deferred) |
| Table (dbo) | `dbo.Vicariate` | `006_dbo_Vicariate.sql` | `UX_Vicariate_DioceseId_Code` / `_Name` / `_Email` (filtered on `IsDeleted = 0`, covering the list), `IX_Vicariate_DioceseId_EstablishedOn`, `IX_Vicariate_VicarId` |
| Table | `Diocese.DioceseSetting` | `007_Diocese_Setting.sql` | `IsAutoCode` (true = the server generates codes; the legacy `IsManual` meant the opposite) and the code prefixes, Google Calendar, logo and signature file names; the screen comes in phase 2 |
| Table | `Diocese.CodeCounter` | `007_Diocese_Setting.sql` | last number per diocese and `CodeKind` (1 vicariate, 2 parish, 3 mission parish, 4 staff), so a generated code is never reused |
| Table | `Diocese.ModuleFeature`, `Diocese.ModuleRight` | `008_Diocese_ModuleFeature.sql` | the menu (43 features, legacy ids, routes of the new app, lucide icon names) and the rights per diocese, role and feature (`AccessRight` 1 Read/Write, 2 Read Only, 0 Deny); `UX_ModuleRight_DioceseId_RoleId_FeatureId` |
| Procedure | `Diocese.usp_Authentication_GetUser` | `009_Diocese_Authentication.sql` | account by `@Email` or `@UserId`, held roles, menu of `@RoleId` (if held, else the primary role): three result sets |
| Procedure | `Diocese.usp_ModuleRight_GetAccess` | `009_Diocese_Authentication.sql` | access of `@UserId` / `@RoleId` to `@FeatureId` in `@DioceseId`; the account is re-read (active, unlocked, in the diocese, holds the role), else 0 |
| Procedure | `Diocese.usp_Authentication_ChangePassword` | `009_Diocese_Authentication.sql` (version 2 `043`) | version 2: changes the password only when `@CurrentPassword` is right and encrypts `@NewPassword` (RowsAffected 0 = wrong current password) |
| Procedure (shared, dbo) | `dbo.usp_LoginTransfer_Manage` ActionId 3 | `076_dbo_LoginTransfer.sql` (phase 9 of the Acutis migration) | consumes the one-time "Sign In As" transfer of an Acutis administrator for portal 2 (single use, 2 minutes); called by `ConsumeLoginTransferAsync`; the table `dbo.LoginTransfer` keeps the audit trail |
| Procedure | `Diocese.usp_Diocese_GetProfile`, `_GetOptions`, `_UpdateProfile` | `010_Diocese_DioceseProfile.sql` | purpose procedures (a profile is read and updated only); update result 1 / 0 not found / -2 invalid person / -3 state not in country / -4 another diocese has this name (version 2, script `035_Diocese_DioceseProfile_NameConflict.sql`: the check runs inside the transaction under a range lock and error 2601 / 2627 of `UX_Diocese_Name` maps to the same code; applied to a local copy only, not yet to the development server) |
| Procedure | `Diocese.usp_Vicariate_Manage` | `011_Diocese_Vicariate.sql` | ActionId 1 insert, 2 update, 3 delete, 4 get by id, 5 list (page then total count; one branch per sort column so the index order is used; plan checked on 100,000 rows), 6 form lists; results -99 code, -98 name, -97 e-mail exists, -3 code required, -2 invalid vicar, 0 not found |
| Column (dbo) | `dbo.UserDetails.HasDiocesePortalAccess`, `dbo.UserDetails.Gender` | `012_dbo_UserDetails_PortalAccess.sql` | only accounts with `HasDiocesePortalAccess = 1` sign in to this portal (the legacy `IsFromDiocese`); a parish administrator has 0. `Gender` 0 Male, 1 Female |
| Table (dbo) | `dbo.Parish`, `dbo.ParishClergy` | `013_dbo_Parish.sql`, `018_dbo_Parish_FilteredIndexes.sql` | parishes and mission parishes in one table (a row with `MainParishId` is a mission parish); `AdminUserId` = the parish administrator's login; clergy = associate (11) and assistant (12) pastors; `dbo.UserDetails.ParishId` FK. Filtered indexes include their filter columns (`IsDeleted`, `MainParishId`) so the list and count use them (checked on 100,000 rows: 3 calls 1,349 ms -> 203 ms) |
| Procedure | `Diocese.usp_Authentication_GetUser`, `Diocese.usp_ModuleRight_GetAccess` (version 2) | `014_Diocese_Authentication_PortalAccess.sql` | the same, limited to accounts with Diocese portal access |
| Procedure | `Diocese.usp_Vicariate_Manage` (version 2) | `015_Diocese_Vicariate_InUse.sql` | action 3 answers -4 while a parish or mission parish uses the vicariate |
| Procedure | `Diocese.usp_Parish_Manage` | `016_Diocese_Parish.sql` (version 2 `039_Diocese_Parish_StateOptional.sql`: the get by id joins the state with a `LEFT JOIN`, because `dbo.Parish.StateId` is nullable since script 037 and the Acutis portal saves parishes of countries without states without a state; the save still asks for a state) | ActionId 1 insert (parish, administrator login with Diocese portal access 0, clergy from JSON, pastor's account moved to the parish; one transaction), 2 update (the password kept when NULL; version 3 `044_Diocese_Parish_PasswordEncrypted.sql` takes `@AdminPassword` as typed and encrypts it in SQL), 3 delete (soft; -4 while it has mission parishes; version 4 `068_Diocese_Parish_FamilyGuard.sql`: -9 while live `Parish.Family` rows belong to the parish; the administrator login soft-deleted, the accounts released), 4 get by id (four result sets), 5 list (one branch per sort column), 6 form lists; results -99 code, -97 e-mail, -96 login e-mail exists, -7 administrator password required, -6 state not in country, -5 invalid vicariate, -3 code required, -2 invalid clergy, 0 not found |
| Procedure | `Diocese.usp_MissionParish_Manage` | `017_Diocese_MissionParish.sql` (version 2 `068_Diocese_Parish_FamilyGuard.sql`: the delete answers -9 while live `Parish.Family` rows point at the mission parish) | ActionId 1 to 6 as above for rows with `MainParishId`; -5 = the parish is not of the diocese |
| Procedure | `Diocese.usp_Authentication_GetUser` (version 3) | `043_Diocese_Authentication_PasswordEncrypted.sql` | takes `@Password` and returns `PasswordMatches` (checked with `dbo.fn_PasswordMatches`), never the password |
| Objects (dbo) | `PasswordKey`, `PasswordCertificate`, `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt`, `dbo.UserDetails.PasswordEncrypted` | `042_dbo_PasswordEncryption.sql`, `049_dbo_UserDetails_NoPasswordHash.sql`, `050_dbo_UserDetails_PasswordRequired.sql` | passwords are encrypted, checked and read in SQL Server (`Source/Database/README.md` rules 9 to 11) |
| Table (dbo) | `dbo.Designation`, `dbo.FormationStage`, `dbo.EducationLevel`, `dbo.EducationProgram` | `071_dbo_ReligiousLookups.sql` | the lookups of the religious forms of both portals with the legacy ids (DPCommon, objects in `dbo` by the owner's decision of 2026-11-12): designations 1 to 7 and 13 (`IsForReligious` 0 for 1 Bishop, 2 Vicariate, 13 Program), 14 formation stages (`IsForWomen` for 8 to 14), 5 education levels, 21 programs of levels 4 and 5 |
| Table (dbo) | `dbo.ReligiousPerson`, `dbo.ReligiousPersonSacrament`, `dbo.ReligiousPersonEducation`, `dbo.ReligiousPersonFormation`, types `dbo.ReligiousEducationType`, `dbo.ReligiousFormationType` | `072_dbo_ReligiousPerson.sql` | the religious men (role 8), religious women (9) and seminarians (35) of a diocese, shared by the Diocese and Parish portals: `RoleId`, `DioceseId`, `ParishId` (a main parish; required for 8 and 9), `MissionParishId`, `UserId` only with sign-in, the profile, contact, physical and mailing address with fax, notes, server-chosen `PhotoFileName`, soft delete, audit; `UX_ReligiousPerson_Email` and `UX_ReligiousPerson_UserId` among the live rows, `IX_ReligiousPerson_Diocese` / `IX_ReligiousPerson_Parish` for the lists |
| Procedure (dbo) | `dbo.usp_ReligiousPerson_Manage` | `072_dbo_ReligiousPerson.sql` | `@DioceseId` = the scope, `@ParishId` NULL for the Diocese portal (else the Parish portal's parish), `@PersonType` 8 / 9 / 35, `@TargetParishId` the parish chosen in the Diocese portal: ActionId 1 insert and 2 update (the grids replaced, the sign-in row created or synced with the password encrypted in SQL; -1 type, -2 parish not a main parish of the diocese, -3 parish required, -4 mission parish, -5 designation, -6 / -7 state not in the country, -8 / -9 state required, -10 country, -11 grid row, -12 sign-in data, -13 blood group required, -97 contact e-mail used, -98 sign-in e-mail used), 3 delete with the account (`PreviousPhotoFileName`), 4 get (four result sets), 5 list (sort name / designation / parishName / email), 6 options (ten result sets), 7 photo name, 8 set photo, 9 remove photo |
| Go-live | `1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql` | | creates the first diocese and its administrator (sqlcmd variables; the password from the environment variable `AdminPassword`, encrypted by `dbo.usp_Password_Encrypt`) with Read/Write on every feature |

Development data (not in any script): diocese 1 "Development Diocese", the administrator `admin@dev.catholicconnect.local` (created with the go-live script) and the pastor account `pastor@dev.catholicconnect.local` (no password) used to test vicariates.

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` | empty; every statement is a procedure |
| `StoredProcedure.cs` | `AuthenticationGetUser`, `AuthenticationChangePassword`, `ModuleRightGetAccess`, `DioceseGetProfile`, `DioceseGetOptions`, `DioceseUpdateProfile`, `VicariateManage`, `ParishManage`, `MissionParishManage` |
| `Params.cs` | `Params.Common` (`ActionId`, paging, `DioceseId`, `UpdatedBy`, `Name`, `Email`, `Mobile`, `StartedOn`, `EstablishedOn`, `Notes`), `Params.Authentication`, `Params.Diocese`, `Params.Vicariate`, `Params.Parish`, `Params.MissionParish` (`Params.Common` also holds the address and contact names both parish procedures share) |
| `Constants/DioceseLimits.cs` | the field limits (equal to the column sizes) used for the validators and the `size:` of string parameters |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `Diocese_audit_log`, `Diocese_error_logs`, `Diocese_warning_logs`, `Diocese_debug_logs`. They are never read by the application.

## 5. Open items

- The tables of the later phases (settings screen, imports, members, ministries, administration, reports) are designed with each phase; the checklist is `Doc/Migration/DiocesePortal/MAPPING.md`.
- Pilot, Staging and Live have not received the scripts yet.

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../../Platform/database/SKILL.md` section 2.0 (counts and script name of this schema) and, for a new rule, sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md`.
