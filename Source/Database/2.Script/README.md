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

Schema rule: an object common to all services is created in `dbo`, any other object in the schema named after its owning service (`Source/Database/README.md`, rule 4).
