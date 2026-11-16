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
| What is already in it | `optionccom_ed` (server `192.168.1.7\MSSQL2022`, created 2026-11-06) is a **full copy of the legacy `optionccom_catholicsoft`**, data included (checked 2026-11-14: same objects and row counts). Schemas `Donor` (36 tables, 129 procedures, 1,891 rows), `dbo` (28 tables, 39 procedures: `UserDetails`, `Organizations`, `Roles`, `Countries`, `States_Full`, `LoginTransfer`, ...), `EMS`, `Event`, `Volunteer`, `Survey`, `ACH`, `Access` |
| Schema | `Donor` already exists (legacy). New Donor objects go in `Donor`; Donor's own users, organisations and roles are Donor's, not common, so a **new** table for them goes in `Donor` too (the ParishAcutis precedent, script 051) |
| Scripts | **`Source/Database/Optionccom_ed/`** (owner decision 2026-11-14), its own number sequence from `001`, `{NNN}_{Schema}_{Topic}.sql`, script index in that folder's `README.md`. Never `Source/Database/2.Script` (that is `optionccom_parish`); never edit an applied script |

### 1.1 Legacy objects already in the database (owner decision 2026-11-14)

1. **Reuse an existing table.** When the table a feature needs already exists in `optionccom_ed` (for example `Donor.Feedback`, `Donor.Donations`, `Donor.Commitments`, `Donor.EventDetails`, `dbo.UserDetails`, `dbo.Organizations`), use that table: do not create a second table for the same data. Its legacy name stays even where it breaks the naming rule (plural, `Ref_` prefix, `dbo` for a Donor-only table); record it in section 2 as "legacy table, reused".
2. **Change a reused table only by a guarded script** (`IF COL_LENGTH(...) IS NULL ALTER TABLE ... ADD`), never by dropping or rebuilding it, so its rows stay. A column the new code no longer needs is left in place, not dropped. Keys, constraints and indexes the new procedures need (rule 0.28) are added the same way.
3. **New tables** only where no existing table holds the data; they follow rule 0.25 (`Donor.{Feature}`, singular, `PK_` / `FK_` / `UX_` / `IX_` / `DF_`). Check the name against `sys.objects` first so it does not clash with a legacy object.
4. **Procedures are always new:** `Donor.usp_{Feature}_Manage` with `@ActionId` (rule 0.25). The legacy procedures are not called by the new code and are not changed; they are the source of the rules to re-specify (read their bodies with `OBJECT_DEFINITION`).
5. **Data stays.** The legacy rows in reused tables are kept (this replaces EV13, "legacy data is not copied", for Donor). A new rule (password encryption, a `NOT NULL` column, a unique index) must handle the existing rows: a script that adds it first checks or converts them.
6. **Other schemas are left alone:** `Volunteer` (ignored by owner decision), `EMS`, `Event`, `Survey`, `ACH`, `Access` are not changed and not dropped. A Donor feature that needs a table in one of them (for example `Survey.*` for surveys, `ACH.*` for payments) reuses it under rule 1 and names it in its phase design.
7. **Never write to `optionccom_catholicsoft`.** The development login is `db_owner` there as well; only read from it.

## 2. Objects of this service

| Kind | Objects |
|---|---|
| Tables | none created. **Legacy tables, reused** (phase 0): `dbo.UserDetails` (accounts; guarded `PasswordEncrypted varbinary(512) NULL`, filled for all 571 rows by `002`, the legacy `Password` column left in place; `IX_UserDetails_Email` non-unique with `OrgId, FirstName, LastName, IsDeleted, PasswordEncrypted` in INCLUDE), `dbo.Organizations` (licence: `IsDMSAccess`, `DMSStartDate`, `DMSEndDate`; read only), `Donor.Ref_DonorDetails` (memberships; `IX_Ref_DonorDetails_DonorId` (`DonorId, OrgId`) INCLUDE (`DMSRoleId, IsDMSAccess, IsDeleted`)), `Donor.Menu_List` (the per-role menu; `UX_Menu_List_RoleId_Menu_Id`), `Access.PasswordResetRequests` (reset tokens; guarded `TokenHash char(64)`, `ExpiresAt`, `UsedAt`, `UX_PasswordResetRequests_TokenHash` filtered on NOT NULL, `IX_PasswordResetRequests_UserID_Inserted`). `Donor.Org_Menu_List` is not used |
| Stored procedures | `Donor.usp_Authentication_GetUser` (`005`; four result sets: account, roles held, organisations to choose, menu; writes `LastLoginDate` and the first `JoinedDate` on a successful sign-in; `AuthenticationRepository`), `Donor.usp_Authentication_GetAccess` (`005`; `HasAccess` for the user, organisation and role of the token; `AuthenticationRepository.HasAccessAsync`, called by `DonorRoleAccessFilter`), `Donor.usp_Authentication_ChangePassword` (`005`), `Donor.usp_Registration_Manage` (`005`; ActionId 1 organisations open for sign-up, 2 check an e-mail, 3 sign up; `RegistrationRepository`), `Donor.usp_PasswordReset_Manage` (`004`; ActionId 1 create a token, 2 read a token, 3 reset; `PasswordResetRepository`); in `dbo` of `optionccom_ed`: `dbo.usp_Password_Encrypt` (`001`, nvarchar(50)) |
| Functions, views | `Donor.fn_UserMembership(@UserId, @Today)` (`005`, inline: the memberships with `IsActive` = flag on and licence active), `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt` (`001`); the database master key, `PasswordCertificate` and the AES-256 `PasswordKey` (`001`) |
| Seed rows | `Donor.Menu_List`: 45 rows (`003`; 8 SuperAdmin, 22 Admin, 15 Donor, from the legacy `_LayoutMenu.cshtml`) |

Add a row per object when its script is written: name, script file, columns or `ActionId` values, indexes, and the repository that calls it. The `ActionId` value is always a `DefaultNumber` member (1, 2, 3, ... with no gap and no reuse).

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.Donor.Infrastructure.QueryText`) | empty; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | `AuthenticationGetUser`, `AuthenticationGetAccess`, `AuthenticationChangePassword`, `PasswordResetManage`, `RegistrationManage` |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`, `Email`, `Password`, `OrgId`), `Params.Authentication` (`UserId`, `RoleId`, `CurrentPassword`, `NewPassword`, `TokenHash`, `ExpiryMinutes`, `MaxRequests`, `WindowMinutes`), `Params.Registration` (`FirstName`, `LastName`) and an empty `Params.Donor` |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `Donor_audit_log`, `Donor_error_logs`, `Donor_warning_logs`, `Donor_debug_logs`. They are never read by the application.

## 5. Open items

- Own database `optionccom_ed`, unrelated to `optionccom_parish` (owner 2026-11-14). Donor is a separate system with its own users, organisations, events and surveys; it is not linked to Event or to the parish system.
- **Settled (phase 0, 2026-11-14):** the password encryption exists in `optionccom_ed` (`001`; passwords up to 50 characters, the legacy limit) and every `dbo.UserDetails` row has `PasswordEncrypted` (`002`: 570 rows kept their own legacy password, decrypted with the legacy `dbo.DecryptUserPassword`; 1 row without one got the default password; checked: `dbo.fn_PasswordMatches` agrees with the legacy password for all 570). The database master key and the default password are in the Donor API user-secrets (`Database:DbMasterKeyPassword`, `Database:DefaultUserPassword`) until the owner moves them to the vault. The legacy functions and the `Password` column are left in place.
- The legacy trigger `dbo.EDV_SSOUserInsert` (AFTER UPDATE on `dbo.UserDetails`) writes to the SSO and other legacy databases when `Email`, `FirstName`, `LastName`, `Password`, `OrgId` or `IsDeleted` change. No phase 0 procedure updates those columns (they write `PasswordEncrypted`, `LastLoginDate`, `JoinedDate`, `ModifiedDate`, `CreatedBy`); a later phase that edits a profile or deletes an account must decide what to do with the trigger.
- One e-mail is on two active accounts: the sign-in takes the account whose password matches (then the lowest id), the reset and the sign-up the lowest id. A unique e-mail index waits for the owner to resolve the duplicate.
- 300 legacy passwords are shorter than 8 characters; they still sign in (the strength rule applies only when a password is set).

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../../Platform/database/SKILL.md` section 2.0 (counts and script name of this schema) and, for a new rule, sections 3 and 5, plus the script index in `Source/Database/Optionccom_ed/README.md`.
