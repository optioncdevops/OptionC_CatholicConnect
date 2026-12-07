# Institution Service - Database

> **Scope:** The SQL Server side of the Institution microservice - its schema (Institution), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for Institution; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `CatholicConnect` through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework); the development database is `optionccom_parish` (the same database as Diocese, Parish and Congregation; connection through the environment variable `ConnectionStrings__ConnString`) |
| Schema | `Institution` (created by `Source/Database/2.Script/621_Institution_JobRole.sql`, Institutions IN0, 2026-11-27, before the service existed; `001_dbo_Schemas.sql` does not create it) |
| Common objects | an object used by two or more services stays in `dbo` (rule 0.25): the register (`dbo.Institution`, `dbo.InstitutionStaff` and the rest of IN0, read and written by Diocese, Parish and Congregation through DPCommon), `dbo.UserDetails` (the account, with the flag `HasInstitutionPortalAccess`); the portal objects of this service are in `Institution`. `Institution.usp_Invitation_Manage` is in `Institution` but is run by DPCommon on behalf of the Diocese, Parish and Congregation APIs (the invitation, revoke and replace of the Admin, decision D9) |
| Script names | `{NNN}_Institution_{Topic}.sql` (and `{NNN}_dbo_{Topic}.sql` for a common object) in `Source/Database/2.Script/` (one flat number sequence for the whole database; never edit an applied script). IN2: 717 to 725 (renumbered from 709 to 717 on 2026-12-02, when `origin/dev` took 627 to 634); IN3: 726 to 732; IN4 (owner and Acutis side, not this schema): 733 to 735, 736 to 738; IN5: 739 to 749 (2026-12-04). Gaps 673 to 676, 680, 681, 693 to 695: closed by renumbering just before the merge to `dev`; next free 693 until then |

## 2. Objects of this service

**In `objects.md` next to this file: the `Institution` schema objects of IN0, IN2, IN3 and IN5 and the `dbo` objects this service reads or changes, with the script of each.**

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` | empty; every statement is a procedure |
| `StoredProcedure.cs` | `AuthenticationManage` (`Institution.usp_Authentication_Manage`, 721), `PasswordResetManage` (722), `ProfileManage` (723), `ModuleRightManage` (720); IN3 `InstitutionProfileManage` (726), `JobRoleManage` (727), `InstitutionDocumentManage` (728), `StaffManage` (729), `StaffAccessManage` (730), `StaffImportManage` (731), `DashboardGet` (732); IN5 `SafeEnvironmentManage` (743), `StaffCredentialManage` (744), `StaffRecognitionManage` (745), `StaffExitManage` (746), `ComplianceRenewalManage` (747), `ComplianceReminderManage` (748). `Institution.usp_Invitation_Manage` (724) is DPCommon's `StoredProcedure`, not this service's |
| `Params.cs` | `Params.Common` (`ActionId`, paging, `UserId`, `InstitutionId` and the parameters two controllers share) and one class per controller: `Authentication` (`Email`, `Password`, `CurrentPassword`, `NewPassword`, `TokenHash`, `ExpiryMinutes`, `MaxRequests`, `WindowMinutes`), `Profile` (`FirstName`, `LastName`), `Menu` (`InstitutionUserId`, `PortalRole`, `FeatureId`), IN3 `Institution`, `JobRole`, `InstitutionDocument`, `Staff`, `StaffAccess`, `StaffImport`, IN5 `SafeEnvironment`, `StaffCredential`, `StaffRecognition`, `ComplianceRenewal`, `ComplianceReminder` (the JSON lists `@InstitutionIds` and `@Items` of 748), `StaffExit` |
| `Constants/` | `AuthenticationLimits.cs` (e-mail 255, password 8 to 40 with the four character classes, names 100, the CFR launch code 200 and entity type 20), `PasswordResetLimits.cs` (32-byte token, 30 minutes, 3 per 15 minutes, token text 256, hash 64), `InstitutionPortalRole.cs` (0 None, 1 Admin, 2 Staff); IN3 `InstitutionProfileLimits.cs`, `JobRoleLimits.cs`, `InstitutionDocumentLimits.cs`, `StaffLimits.cs`; IN5 `StaffTrackingLimits.cs` (copy folder `StaffTracking`, 5 MB, field lengths, sort keys, windows 1 / 30 / 60 / 90, milestones 5 / 10 / 25, and the enums of background check result, credential kind, item kind and the outcomes) |

A repository never writes SQL text, a procedure name or a parameter name inline. IN2 has no paged list (the institutions of one account are a handful, the menu at most 10 rows); the lists of IN3 and IN5 are paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out; IN5: `GetStaffCredentials`, `GetStaffRecognitions`, `GetComplianceRenewals`).

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable: `Institution_audit_log`, `Institution_error_logs`, `Institution_warning_logs`, `Institution_debug_logs`. They are never read by the application.

## 5. Open items

- **Scripts 717 to 725 are written, NOT applied** (no database in the session); run in number order after IN1 (698 to 716, 716 last). 725 is `dbo.usp_Institution_Manage` v3 and replaces 698, so it runs after 718 (the table it writes). Check script `Source/Tests/Database/Institution/phase-2-portal-foundation/db-test-717-725-portal.sql` (rolled back, not run). No plan check yet.
- **IN3 (726 to 732) and IN5 (739 to 749) are written, NOT applied** (2026-12-02 to 04); run in number order after 725, with the IN4 scripts 733 to 735 and 736 to 738 in between. Check scripts `phase-3-portal-screens/db-test-726-732-screens.sql` and `phase-5-staff-tracking/db-test-739-749-tracking.sql` (not run). Plan checks of 747, 748 (across institutions) and 749 to run on realistic volume. The script gaps (673 to 676, 680, 681, 693 to 695) are closed by renumbering just before the merge to `dev`.
- **IN5 rule reading:** `dbo.InstitutionSafeEnvironment` and `dbo.fn_InstitutionSafeEnvironmentStatus` are in `dbo` because the owner services read the status (IN11, decision T1: README 5.5 had named `Institution.SafeEnvironmentRecord`); everything only the portal reads is in `Institution`. `Institution.usp_ComplianceReminder_Manage` (748) copies the right rule of 720 action 1 for its recipients: keep the two equal.
- Pilot, Staging and Live have not received the IN0 to IN5 scripts.
- The rule reading of IN0 (`../Platform/database.md` section 6 item 14) applies again: `Institution.usp_Invitation_Manage` is created in this service's schema but run by DPCommon for the owner portals; the owner should confirm it with the IN0 reading.

## 6. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/schema-index.md` (counts and script name of this schema) and, for a new rule, `../Platform/database.md` sections 3 and 6, plus the script index in `Source/Database/2.Script/README.md`.
