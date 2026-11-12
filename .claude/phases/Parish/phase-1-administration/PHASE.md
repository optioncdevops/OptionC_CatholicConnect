# Phase 1 - Administration

State: Testing | Depends on: phase 0 (sign-in, `Parish.ModuleFeature`, `Parish.ModuleRight`, the `FeatureAccessFilter`) | Legacy pages: User Rights, Data Acquisition, General Settings, My Profile (`Doc/Migration/ParishPortal/Inventory/A_auth_shell_dashboard_admin.md` sections 1.6 and 3) | New objects (planned): 4 to 6 scripts, 2 tables (`Parish.ParishSetting`, `Parish.BannerImage`) plus the support lists, 1 column (`dbo.Role.ParishId`), 4 procedures, about 16 endpoints, 4 pages

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| 1.1 | User Rights `user-rights` -> `UserRights/GetRoleAndModuleAsync`, `GetUserRightsAsync`, `SaveUserRightsAsync` | `[Parish].[ManageUserRights]` | `/user-rights` -> `UserRight/GetRightRoles`, `GetRights`, `SaveRights`; `Parish.usp_UserRight_Manage` | Tested (API direct and through the gateway; frontend built, `npm run check` passes; click-through open) |
| 1.2 | General Settings `general-settings` -> `ParishSetting/GetParishSettingsbyIdAsync`, `SaveParishSettingsAsync` | `[Parish].[GetParishSettingDetails]`, `[SaveParishSettingDetails]`, `dbo.ParishDetails`, `Parish.BannerImages`, `Parish.DashboardSettings` | `/general-settings` -> `ParishSetting/GetSetting`, `SaveSetting`, `GetBanner`, `SaveBanner`, `DeleteBanner`; `Parish.usp_ParishSetting_Manage`, `Parish.ParishSetting`, `Parish.BannerImage` | Tested (API direct and through the gateway; frontend built, `npm run check` passes in the six apps; click-through open) |
| 1.3 | Data Acquisition `data-acquisition` -> `DioceseDataAcquisition/GetSupportData`, `GetSupportDataById`, `SaveandUpdateSupportData`, `DeleteSupportData` | `[Parish].[GetSupportData]`, `[GetSupportDataById]`, `[SaveandUpdateSupportData]`, `[DeleteSupportData]` (dynamic SQL) | `/data-acquisition` -> `SupportData/GetSupportData`, `GetSupportDataById`, `GetStudyLevelOptions`, `SaveSupportData`, `UpdateSupportData`, `DeleteSupportData`; `Parish.usp_SupportData_Manage` over the seven lists | Tested (API direct and through the gateway; frontend built, `npm run check` passes; click-through open) |
| 1.4 | My profile `user-profile` -> `Profile/GetUserProfile`, `UpdateUserProfile`, `UpdateUserImage` (+ the Change Password card) | `[dbo].[GetUserProfile]`, `[dbo].[UpdateUserProfile]` | `/profile` -> `Profile/GetProfile`, `GetProfileOptions`, `GetPhoto`, `UploadPhoto`, `UpdateContact`, `RemovePhoto` (+ `Authentication/ChangePassword`); `Parish.usp_Profile_Manage`, `Parish.UserProfile` | Tested (API direct and through the gateway; frontend built, `npm run check` passes; click-through open) |

Dropped: the `user-role` page (duplicate of Data Acquisition > User Role, defective), the `change-password` route (one place in My Profile), the constant Donation / Event / Award figures of the profile, the five dashboard switches of `Parish.DashboardSettings` (they control nothing).

## 2. Design

**1.1 User Rights (built 2026-11-11)**
- `dbo.Role.ParishId` (script `056_dbo_Role_ParishId.sql`): a parish role (RoleType 2) belongs to one parish, the way a diocese role carries `DioceseId`; `UX_Role_ParishId_Name`, `IX_Role_ParishId`. Decision taken for README risk 2 (default: the shared `dbo.Role` keeps the parish roles).
- `Parish.UserRightType` and `Parish.usp_UserRight_Manage` (script `057_Parish_UserRight.sql`): ActionId 1 roles of the parish (global roles of type 0 plus the parish's type-2 roles; the legacy hid Pastor and 35: not reproduced, README question 3), 2 the tree with the effective access (parish row, else default row, else Deny; `IsParishRight` says which), 3 save in one transaction (role locked, features must be active pages, access 0 to 2, the own-role guard -5 through every role the user holds, the Admin floor -6; existing parish rows updated, a parish row inserted only where the value differs from the default).
- Backend: `UserRightController` (`[FeatureAccess(ParishFeature.UserRights)]`: `GetRightRoles`, `GetRights`, `SaveRights`), `UserRightService`, `UserRightRepository`, DTOs `UserRightScopeDTO`, `UserRightItemDTO`, `UserRightDTO` (no parish, no user in any request), results, `UserRightLimits`, validators, messages, Swagger text, `ApiActionName.Parish` (3 more), `Params.Common.CreatedBy` / `RoleId` and `Params.UserRight.Rights`.
- Frontend: `parish` app `modules/user-rights` (Role select, the grid with Category / Main Menu / Sub-Menu / Source / Access, the group-to-children cascade, the locked rows, Cancel and Save; `/user-rights` removed from `PENDING_PATHS`).

**1.3 Data Acquisition (built 2026-11-11)**
- Script `058_Parish_SupportData.sql`: six lookup tables per parish (`Parish.SongCategory`, `StudyLevel`, `Program` with `StudyLevelId`, `Occupation`, `PostCategory`, `PostTag`; `Name nvarchar(100)`, `UX_{Table}_ParishId_Name`, audit columns) and `Parish.usp_SupportData_Manage` (ActionId 1 insert, 2 update, 3 delete, 4 get by id, 5 paged list, 6 study level options; `@SupportDataId` 1 to 7 picks the list; node 2 User Role reads the global roles read only and writes the parish's own `dbo.Role` rows of type 2). The legacy `dbo.StudyLevel`, `dbo.Program`, `dbo.Occupation`, `dbo.BlogsAndForums*Details` were global tables filtered by parish; the new ones are parish tables in the service schema (Inventory A 3.4).
- Backend: `SupportDataController` (`[FeatureAccess(ParishFeature.DataAcquisition)]`, 6 actions), `SupportDataService` (status mapping: 201 / 200, 404, 403 global role, 409 name exists or in use, 422 study level), `SupportDataRepository` (ActionIds 1 to 6; `SupportDataEditResult` as its own row type for the Dapper command cache), DTOs `SupportDataNodeDTO`, `SupportDataKeyDTO`, `SupportDataDTO`, `SupportDataUpdateDTO`, `SupportDataQueryDTO` (no parish in any request), results, `SupportDataNode` and `SupportDataLimits` (role 50, other names 100), validators (the name limit by node, the study level required for a program), messages, Swagger text, `ApiActionName.Parish` (6 more), `Params.Common.Id` / `Name` and `Params.SupportData`.
- Frontend: `parish` app `modules/data-acquisition` from the ParishAcutis module with the seven nodes, the study level in place of the country, and the legacy tree's menu rule (Song Category only with Song Library in the menu, the Blogs & Forums nodes only with Blogs or Forums); `/data-acquisition` removed from `PENDING_PATHS`.

**1.2 General Settings (built 2026-11-11)**
- Script `059_Parish_ParishSetting.sql`: `Parish.ParishSetting` (one row per parish: `IsAutomaticCode`, the three profile prefixes nvarchar(15) and the six register prefixes nvarchar(5); the legacy `dbo.ParishDetails` columns were `VARCHAR(50)` / `nvarchar(100)` and `IsManual` was true for "Automated Format"), `Parish.BannerImage` (server-chosen `StoredFileName`, `OriginalFileName`, `SortOrder`, at most 10) and `Parish.usp_ParishSetting_Manage` (ActionId 1 get, 2 save in one transaction with `dbo.Parish.IsMemberRegistrationEnabled`, 3 add banner, 4 delete banner returning the file name, 5 banner file names). The per-user `Parish.DashboardSettings` switches of the legacy page controlled nothing and are dropped; the registration link text is composed by the public registration of phase 6.
- Backend: `ParishSettingController` (`[FeatureAccess(ParishFeature.GeneralSettings)]`, 5 actions; `GetBanner` answers the file through `ApiFileResultArgs`, `SaveBanner` reads a multipart form), `ParishSettingService` with `IFileHandlerService` (a banner is stored under `Parishes/Banners/{guid}{ext}` before its row, the file of a refused upload or a deleted banner is removed, a failed cleanup is a warning), `ParishSettingRepository` (ActionIds 1 to 5), DTOs `ParishSettingDTO` and `BannerDTO` (no parish in any request), results, `ParishSettingLimits` (15 / 5 characters, 10 banners, 2 MB, the PNG and JPEG signatures), `ParishFilePaths`, validators (every prefix required for automatic ids; a banner checked by signature and extension), messages, Swagger text, `ApiActionName.Parish` (5 more), `Params.ParishSetting`.
- Frontend: `parish` app `modules/general-settings` (the settings form with the radio, the prefix fields shown for automatic ids, the Registration Link switch; the Banner Images card with the stored banners as tiles, delete with a confirmation and a multi-file upload sent one file per request); the shared `ui/ImagePreview.tsx` added to the six apps (F-15); `/general-settings` removed from `PENDING_PATHS`.

**1.4 My Profile (built 2026-11-11)**
- Script `060_Parish_UserProfile.sql`: `Parish.UserProfile` (one row per parish user: mobile, mailing address, `IsPhysicalSameAsMailing`, physical address, server-chosen `PhotoFileName`; the legacy columns lived on `dbo.UserDetails`, which the new schema keeps for the account only) and `Parish.usp_Profile_Manage` (ActionId 1 get, 2 save contact with the country and state checks and the mailing address copied when the physical is the same, 3 set photo returning the previous file, 4 photo file name, 5 country and state options, 6 remove photo).
- Backend: `ProfileController` (`[Authorize]` without a feature: every signed-in user owns a profile; 6 actions; `GetPhoto` answers the file, `UploadPhoto` reads a form), `ProfileService` with `IFileHandlerService` (a photo stored under `Users/Photos/{guid}{ext}` before its row, the previous file removed after the save, the new file removed after a failure), `ProfileRepository` (ActionIds 1 to 6), DTOs `ContactDTO` and `ProfilePhotoDTO` (no user in any request), results, `ProfileLimits`, validators (mobile with 10 digits, the mailing rules always, the physical rules when it differs, the United States zip format for country 1), messages, Swagger text, `ApiActionName.Parish` (6 more), `Params.Profile`.
- Frontend: `parish` app `modules/profile` (Account Information with the photo, Contact Details card and dialog, Change Password card) and the "My Profile" button on the dashboard (the shared account menu has no Profile entry, as in the ParishAcutis app).
- Dropped: the constant Donation / Event / Award figures; the duplicate `change-password` page (the card does the job). Deferred: the date of birth (member record, phase 3); the photo in the shared header avatar (shared code).

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Rights saved from two position-matched comma strings in a `WHILE` loop, update only (the insert was commented out) | a table-valued parameter, insert or update in one transaction |
| A missing row shown as Read/Write on the page while the menu treated it as no access | one effective value (parish row, default row, Deny) used by the page, the menu and the server check |
| The parish id sent by the browser; the controllers anonymous | the parish and the user from the token; `[Authorize]` and the feature right on every action |
| Data Acquisition procedures built by string concatenation and `EXEC(@Sql)`; the whole list to the browser, filtered there | one procedure with typed parameters per list; paged, searched and sorted in SQL |
| Delete by id without the parish; a role deleted while users hold it; a custom role always "not referred" | the parish on every read and write; a role, a study level or any referenced row answers "in use"; the `InUse` flag computed from the real references |
| The Program list carried the study levels of every parish | the study levels of the parish only (`GetStudyLevelOptions`) |
| A duplicate name compared trimmed but stored untrimmed | the name trimmed on the client and compared case-insensitively per parish by a unique index |
| Settings controller anonymous; `@ParishId VARCHAR(max)`; banners deleted and re-inserted from three position-matched strings; files in the public `wwwroot` under the client's file name; no transaction | the parish from the token and the feature right on every action; typed parameters; one banner per request with its own row; files under the service folder under a server-chosen name, served through the API with the token; the save in one transaction |
| `IsManual` stored the opposite of its name; five per-user dashboard switches re-sent blindly | `IsAutomaticCode`; the switches dropped |
| `Profile/GetUserProfile?UserId=` read any user with a token; `UpdateUserImage` kept the client file name in the public `wwwroot` and checked neither type nor size; a state was accepted for any country | the token's user only; the photo under the service folder with a server-chosen name, PNG or JPEG by signature, at most 1 MB, the previous file removed; the state must belong to the country and is required where the country has states |

## 4. Work breakdown

- [x] 1.1 Database: scripts 056, 057 applied twice
- [x] 1.1 Backend, tests (Parish API 79, Application 48 after the feature), build 0 / 0
- [x] 1.1 End to end: `e2e-phase1.ps1` 23 / 23 direct; through the gateway: see `LOG.md`
- [x] 1.1 Frontend: `modules/user-rights`, `npm run check`
- [x] 1.2 Database: script 059 applied twice
- [x] 1.2 Backend, tests (Parish API 230, Application 115 after the feature), build 0 / 0
- [x] 1.2 End to end: `e2e-phase1.ps1` 71 / 71 direct and 71 / 71 through the gateway
- [x] 1.2 Frontend: `modules/general-settings`, shared `ImagePreview` in the six apps, `npm run check` in all six (parish 61 tests)
- [x] 1.3 Database: script 058 applied twice
- [x] 1.3 Backend, tests (Parish API 167, Application 87 after the feature), build 0 / 0
- [x] 1.3 End to end: `e2e-phase1.ps1` 53 / 53 direct and 53 / 53 through the gateway
- [x] 1.3 Frontend: `modules/data-acquisition`, `npm run check` (51 tests)
- [x] 1.4 Database: script 060 applied twice
- [x] 1.4 Backend, tests (Parish API 286, Application 151 after the feature), build 0 / 0
- [x] 1.4 End to end: `e2e-phase1.ps1` 85 / 85 direct and 85 / 85 through the gateway
- [x] 1.4 Frontend: `modules/profile`, the dashboard button, `npm run check` (68 tests)
- [x] Notes in both places, `MAPPING.md`, `TEST.md`, `SUMMARY.md`
- [ ] The owner's click-through (`TEST.md` UI cases) and the confirmation of decisions P1 to P11

## 5. Definition of done

The gates of skill section 6 for the four items; the owner's click-through of the four pages stays `Not Run` until the owner runs it.
