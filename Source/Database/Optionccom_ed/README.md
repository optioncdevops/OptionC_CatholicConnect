# Donor scripts (database `optionccom_ed`)

Re-runnable T-SQL scripts for the **Donor** service, applied in number order to **`optionccom_ed`** only. This folder has its own number sequence starting at `001`; it is separate from `../2.Script`, whose scripts belong to `optionccom_parish` and are never run here.

`optionccom_ed` already holds a full copy of the legacy EcoSystem database (`optionccom_catholicsoft`), data included. The rules for that are in `.claude/architecture/Donor/database/SKILL.md` section 1.1. In short:
- an existing table is reused, never recreated, dropped or rebuilt
- a reused table changes only through guarded `ALTER` statements, and its rows stay
- new tables and every procedure follow rule 0.25 (`Donor.{Feature}`, `Donor.usp_{Feature}_Manage` with `@ActionId`)
- the `Volunteer`, `EMS`, `Event`, `Survey`, `ACH` and `Access` schemas are left alone
- nothing is ever run against `optionccom_catholicsoft`

The general script rules of `../README.md` apply here too:
- file name `{NNN}_{Schema}_{Topic}.sql`
- every script can be run more than once
- an applied script is never edited
- `@ActionId` values come from `DefaultNumber`, in order
- lists are paged in SQL
- no secrets and no personal data in a script

Apply with `sqlcmd -C -I -b -d optionccom_ed -i {script}`, with the password in `SQLCMDPASSWORD` and never in a file. Apply each script twice to prove it can be re-run.

| Script | Creates or changes | Applied |
|---|---|---|
| `001_dbo_PasswordEncryption.sql` | database master key (password from `DbMasterKeyPassword`), `PasswordCertificate`, AES-256 `PasswordKey`, `dbo.UserDetails.PasswordEncrypted` (guarded ADD), `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt` (passwords up to 50 characters) | 2026-11-14, twice |
| `002_dbo_UserDetails_PasswordConvert.sql` | fills `PasswordEncrypted` (own legacy password through `dbo.DecryptUserPassword`, else `DefaultUserPassword`), `IX_UserDetails_Email` | 2026-11-14, twice (570 converted, 1 default) |
| `003_Donor_Menu.sql` | `UX_Menu_List_RoleId_Menu_Id`, 45 rows of `Donor.Menu_List` (MERGE on RoleId, Menu_Id) | 2026-11-14, twice |
| `004_Access_PasswordReset.sql` | `Access.PasswordResetRequests` `TokenHash`, `ExpiresAt`, `UsedAt` and two indexes, `IX_Ref_DonorDetails_DonorId`, `Donor.usp_PasswordReset_Manage` (ActionId 1 to 3) | 2026-11-14, twice |
| `005_Donor_Authentication.sql` | `Donor.fn_UserMembership`, `Donor.usp_Authentication_GetUser`, `Donor.usp_Authentication_GetAccess`, `Donor.usp_Authentication_ChangePassword`, `Donor.usp_Registration_Manage` (ActionId 1 to 3) | 2026-11-14, twice |

| `006_Donor_Authentication_MenuShape.sql` | `Donor.usp_Authentication_GetUser` version 2: menu kind 1 top / 2 child, accessRight 1 (the shared app's meaning) | 2026-11-14, twice |

Scripts `001` and `002` need the environment variables `DbMasterKeyPassword` and `DefaultUserPassword`; their values are in the Donor API user-secrets (`Database:DbMasterKeyPassword`, `Database:DefaultUserPassword`). Next free number: `007`.
