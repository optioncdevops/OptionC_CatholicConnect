# Numbered scripts

Re-runnable T-SQL scripts, applied in number order.

| Script | Creates | Applied |
|---|---|---|
| `001_dbo_Schemas.sql` | Schemas `ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event`, `Donor` (objects common to all services stay in `dbo`) | Development 2026-11-09 |
| `002_dbo_Reference.sql` | `dbo.Country`, `dbo.State` with the legacy reference rows (legacy ids kept) | Development 2026-11-09 |
| `003_dbo_Diocese.sql` | `dbo.Diocese` | Development 2026-11-09 |
| `004_dbo_Role.sql` | `dbo.Role` with the system roles (legacy ids) and 35 Seminarian | Development 2026-11-09 |
| `005_dbo_UserAccount.sql` | `dbo.UserAccount`, `dbo.UserRole`; the foreign keys of `dbo.Diocese` to the accounts | Development 2026-11-09 |
| `006_dbo_Vicariate.sql` | `dbo.Vicariate` | Development 2026-11-09 |
| `007_Diocese_Setting.sql` | `Diocese.DioceseSetting`, `Diocese.CodeCounter` | Development 2026-11-09 |
| `008_Diocese_ModuleFeature.sql` | `Diocese.ModuleFeature` (the menu, seeded) and `Diocese.ModuleRight` | Development 2026-11-09 |
| `009_Diocese_Authentication.sql` | `Diocese.usp_Authentication_GetUser`, `Diocese.usp_ModuleRight_GetAccess`, `Diocese.usp_Authentication_ChangePassword` | Development 2026-11-09 |
| `010_Diocese_DioceseProfile.sql` | `Diocese.usp_Diocese_GetProfile`, `Diocese.usp_Diocese_GetOptions`, `Diocese.usp_Diocese_UpdateProfile` | Development 2026-11-09 |
| `011_Diocese_Vicariate.sql` | `Diocese.usp_Vicariate_Manage` (ActionId 1 to 6) | Development 2026-11-09 |
| `012_dbo_UserAccount_PortalAccess.sql` | `dbo.UserAccount.HasDiocesePortalAccess`, `dbo.UserAccount.Gender` | Development 2026-11-09 |
| `013_dbo_Parish.sql` | `dbo.Parish` (parishes and mission parishes), `dbo.ParishClergy`, `FK_UserAccount_Parish` | Development 2026-11-09 |
| `014_Diocese_Authentication_PortalAccess.sql` | `Diocese.usp_Authentication_GetUser`, `Diocese.usp_ModuleRight_GetAccess` (Diocese portal accounts only) | Development 2026-11-09 |
| `015_Diocese_Vicariate_InUse.sql` | `Diocese.usp_Vicariate_Manage` version 2 (delete refused while in use) | Development 2026-11-09 |
| `016_Diocese_Parish.sql` | `Diocese.usp_Parish_Manage` (ActionId 1 to 6) | Development 2026-11-09 |
| `017_Diocese_MissionParish.sql` | `Diocese.usp_MissionParish_Manage` (ActionId 1 to 6) | Development 2026-11-09 |
| `018_dbo_Parish_FilteredIndexes.sql` | `dbo.Parish` filtered indexes rebuilt with their filter columns | Development 2026-11-09 |
| `019_dbo_Role_Acutis.sql` | `dbo.Role` role type 4 (Acutis) and roles 36 to 40; `dbo.UserAccount.HasAcutisPortalAccess` | Development 2026-11-09 |
| `020_ParishAcutis_ModuleFeature.sql` | `ParishAcutis.ModuleFeature` (the Acutis menu, 9 rows) and `ParishAcutis.ModuleRight` (role x feature, 0/1/2) | Development 2026-11-09 |
| `021_ParishAcutis_Authentication.sql` | `ParishAcutis.usp_Authentication_GetUser`, `ParishAcutis.usp_ModuleRight_GetAccess`, `ParishAcutis.usp_Authentication_ChangePassword` | Development 2026-11-09 |
| `022_ParishAcutis_UserProfile.sql` | `ParishAcutis.UserProfile` (contact, address, photo of an Acutis user); filtered list indexes `IX_UserAccount_AcutisName`, `_AcutisFirstName`, `_AcutisEmail` on `dbo.UserAccount` | Development 2026-11-09 |
| `023_ParishAcutis_User.sql` | `ParishAcutis.usp_User_Manage` (ActionId 1 to 7) | Development 2026-11-09 |
| `024_ParishAcutis_Lookup.sql` | `ParishAcutis.usp_Lookup_Manage` (ActionId 1, 2) | Development 2026-11-09 |
| `025_ParishAcutis_UserStatusIndex.sql` | `IX_UserAccount_AcutisStatus` (narrow filtered index for the list count and the status sort) | Development 2026-11-09 |
| `026_dbo_SupportData_Schema.sql` | `dbo.Role` role type 2 (parish) in `CK_Role_RoleType`; audit columns on `dbo.Country` and `dbo.State`; `UX_Role_RoleType_Name`, `UX_State_CountryId_Name`, `IX_Role_Name`, `IX_State_Name` | Development 2026-11-09 |
| `027_ParishAcutis_SupportData.sql` | `ParishAcutis.usp_SupportData_Manage` (ActionId 1 to 6: Data Acquisition over roles, countries and states) | Development 2026-11-09 |
| `028_dbo_Diocese_AdminUser.sql` | `dbo.Diocese.AdminUserId` (FK, index, backfill), `UX_Diocese_Name`, the list indexes `IX_Diocese_List*`, `IX_UserAccount_DioceseUsers` | Development 2026-11-09 |
| `029_ParishAcutis_DioceseDefaultRight.sql` | `ParishAcutis.DioceseDefaultRight` (the default rights of a new diocese, 340 seeded rows) | Development 2026-11-09 |
| `030_ParishAcutis_Diocese.sql` | `ParishAcutis.usp_Diocese_Manage` (ActionId 1 to 8: cross-diocese administration) | Development 2026-11-09 |
| `031_dbo_Diocese_ListIndexes.sql` | the four covering list indexes of `dbo.Diocese` (`IX_Diocese_ListName`, `_ListCode`, `_ListStartedOn`, `_ListEstablishedOn`) | Development 2026-11-09 |
| `032_ParishAcutis_Diocese_V2.sql` | `ParishAcutis.usp_Diocese_Manage` version 2 (`InUse` by three forced seeks) | Development 2026-11-09 |
| `033_dbo_Parish_AcutisAdmin.sql` | `dbo.Parish.IsMemberRegistrationEnabled`, the four narrow list indexes `IX_Parish_AcutisList*` on the main parishes, `IX_UserAccount_ParishUsers` | Development 2026-11-10 (also built on a local copy first) |
| `034_ParishAcutis_Parish.sql` | `ParishAcutis.usp_Parish_Manage` (ActionId 1 to 8: cross-diocese administration of the parishes) | Development 2026-11-10 (also built on a local copy first) |
| `035_Diocese_DioceseProfile_NameConflict.sql` | `Diocese.usp_Diocese_UpdateProfile` version 2 (duplicate diocese name answers -4) | Development 2026-11-10 (also built on a local copy first) |
| `036_ParishAcutis_UserRight.sql` | table type `ParishAcutis.UserRightType` and `ParishAcutis.usp_UserRight_Manage` (ActionId 1 roles of a portal, 2 the feature tree with the effective access of a role, 3 save the rights from a table-valued parameter in one transaction, 4 dioceses page) | Development 2026-11-10 |
| `037_dbo_Parish_StateOptional.sql` | `dbo.Parish.StateId` becomes nullable (the state is required only when the country has states) | Development 2026-11-10 |
| `038_ParishAcutis_Parish_V2.sql` | `ParishAcutis.usp_Parish_Manage` version 2 (no state accepted for a country without states, -12 when a country with states gets none, -6 for a state of another country) | Development 2026-11-10 |
| `039_Diocese_Parish_StateOptional.sql` | `Diocese.usp_Parish_Manage` version 2 (the parish read joins `dbo.State` with a `LEFT JOIN`) | Development 2026-11-10 |
| `040_ParishAcutis_LiturgyReading.sql` | `ParishAcutis.LiturgyReading` (one reading per date: filtered unique index `UX_LiturgyReading_LiturgyDate`, list index `IX_LiturgyReading_ListTitle`) | Development 2026-11-10 |
| `041_ParishAcutis_LiturgyReading_Manage.sql` | `ParishAcutis.usp_LiturgyReading_Manage` (ActionId 1 to 6: insert, update, delete, get by id, paged list, calendar window) | Development 2026-11-10 |
| `042_dbo_PasswordEncryption.sql` | password encryption in SQL Server: database master key (sqlcmd variable `DbMasterKeyPassword`, from an environment variable), `PasswordCertificate`, AES-256 `PasswordKey`, column `dbo.UserAccount.PasswordEncrypted`, `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt` | Development 2026-11-10 |
| `043_Diocese_Authentication_PasswordEncrypted.sql` | `Diocese.usp_Authentication_GetUser` version 3 (`@Password`, returns `PasswordMatches`, never the password) and `Diocese.usp_Authentication_ChangePassword` version 2 (checks `@CurrentPassword`, encrypts `@NewPassword`) | Development 2026-11-10 |
| `044_Diocese_Parish_PasswordEncrypted.sql` | `Diocese.usp_Parish_Manage` version 3 (`@AdminPassword` encrypted in SQL) | Development 2026-11-10 |
| `045_ParishAcutis_Authentication_PasswordEncrypted.sql` | `ParishAcutis.usp_Authentication_GetUser` version 2 and `ParishAcutis.usp_Authentication_ChangePassword` version 2 (as script 043) | Development 2026-11-10 |
| `046_ParishAcutis_User_PasswordEncrypted.sql` | `ParishAcutis.usp_User_Manage` version 2 (`@Password` encrypted in SQL) | Development 2026-11-10 |
| `047_ParishAcutis_Diocese_PasswordEncrypted.sql` | `ParishAcutis.usp_Diocese_Manage` version 3 (`@Password` encrypted in SQL) | Development 2026-11-10 |
| `048_ParishAcutis_Parish_PasswordEncrypted.sql` | `ParishAcutis.usp_Parish_Manage` version 3 (`@Password` encrypted in SQL) | Development 2026-11-10 |
| `049_dbo_UserAccount_NoPasswordHash.sql` | every PBKDF2 hash removed from `dbo.UserAccount.PasswordHash` and `CK_UserAccount_PasswordHash_Empty` added (the column stays, always NULL, so the older scripts still re-run) | Development 2026-11-10 |

Schema rule: an object common to all services is created in `dbo`, any other object in the schema named after its owning service (`Source/Database/README.md`, rule 4).
