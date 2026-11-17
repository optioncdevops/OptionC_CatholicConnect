# Phase 1 - test plan and results

## 1. Scope and environment

Items 1.1 to 1.4 of `Doc/Migration/ParishPortal/MAPPING.md` (User Rights, General Settings, Data Acquisition, My Profile). Run on 2026-11-11 against the development database `optionccom_parish`, the Parish API (port 5084, `http` profile for the direct run, `https` profile behind the gateway) and the gateway (port 5080). The browser click-through was **not** run (the owner does it; cases UI-1 to UI-12 are `Not Run`).

| Item | Value |
|---|---|
| Database scripts | 056, 057, 058, 059, 060 |
| Commands | `dotnet build CatholicConnect.slnx --no-incremental`, `dotnet test CatholicConnect.slnx --no-build`, `npm run check` (in the six apps), `Source/Tests/E2E/Parish/phase-1-administration/e2e-phase1.ps1` (direct and `-BaseUrl http://localhost:5080/parish`) |
| Secrets | none in this file; the script reads the database login from the Parish API user-secrets and generates its own passwords; the file folders come from `appsettings.Development.json` (`ApplicationFilePath:Doc_BasePath`) |

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| `CatholicConnect.Parish.Application.Tests` | `dotnet test` | **151 passed**, 0 failed (29 of phase 0 + 122 of this phase) |
| `CatholicConnect.Parish.API.Tests` | `dotnet test` | **286 passed**, 0 failed (32 of phase 0 + 254 of this phase; includes the Swagger documentation check of every controller and action) |
| Whole solution | `dotnet build CatholicConnect.slnx --no-incremental` | **0 errors, 0 warnings** |
| Whole solution | `dotnet test CatholicConnect.slnx --no-build` | every project passed: Unified 600, Core 230, Gateway 85, Diocese API 126, Diocese Application 137, ParishAcutis API 715, ParishAcutis Application 299, Parish API 286, Parish Application 151, DPCommon 2, EDCommon 2, Event API 1, EventAcutis API 1, Donor API 1 |
| `parish` app | `npm run check` | typecheck, ESLint (0 warnings), **68 tests in 17 files**, production build: pass |
| `diocese`, `parish-acutis`, `event-acutis`, `event`, `donor` | `npm run check` | pass: 90 / 42 / 42 / 42 / 42 tests; the shared `ui/ImagePreview.tsx` is byte-identical in the six apps and exported from each `ui/index.ts` |

What the unit tests cover, per feature: controller (verbs, `[Authorize]` and the feature attribute, one-line delegation, status to HTTP, no parish / user / audit value in any request DTO, the file answer of a banner or photo, `[FromForm]` on the uploads), access (the real `FeatureAccessFilter` against every action: Deny 403, Read Only reads only, Read/Write all, no user 401; the profile runs for every signed-in role and has no anonymous action), validators (every rule and message; an image by signature and extension; the address rules by country), service (every procedure outcome with its exact status code and message, the unauthenticated refusal, the exception path, the files stored under server names and removed after a refusal, a replacement or a delete, a failed cleanup that does not change the answer).

## 3. Cases

`Required` = must pass before the phase closes. Results are from this session.

### Database

| Id | Req | Case | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 056 to 060 apply | `sqlcmd -C -I -b -i` each script | exit 0 | exit 0, all five | Pass |
| DB-2 | Yes | Scripts are re-runnable | apply each script a second time | exit 0, no duplicate object or row | exit 0; the objects unchanged | Pass |
| DB-3 | Yes | Row-level checks of every ActionId | `e2e-phase1.ps1` (the API runs every ActionId of the four procedures: success, not found, duplicate, invalid, in use, limit) | as the cases below | as the cases below | Pass |
| DB-4 | Yes | Plan check of the list procedure on 100,000 rows | in a transaction: two temporary parishes, 100,000 `Parish.Occupation` rows (50,000 each), `SET STATISTICS IO ON`, `usp_SupportData_Manage` ActionId 5 (search `Occupation 9`, page 3 of 10; then page 2,500 of 20), `ROLLBACK` | an index seek on `UX_Occupation_ParishId_Name`, few logical reads | searched page: scan count 1, **3 logical reads**, total 5,555; deep page: **38 logical reads**; 0 rows left after the rollback | Pass |
| DB-5 | Yes | No `SELECT *`, cursor, `NOLOCK`, dynamic SQL; objects in the `Parish` schema or the shared `dbo` column | search of scripts 056 to 060 | none | none; `dbo.Role.ParishId` is a shared column (risk 2) | Pass |
| DB-6 | Yes | Diocese and ParishAcutis procedures unaffected | their tests | pass | Diocese 126 + 137, ParishAcutis 715 + 299 pass | Pass (unit) |

### API (`e2e-phase1.ps1`, 85 cases, run twice: direct on 5084 and through the gateway on 5080, both 85 / 85)

Setup: a fictional parish, a parish role, an administrator, a staff member (role 7) and a member (role 10) with random passwords; everything is removed in the `finally` block (rows and the banner and photo files). Parity: each expected value is the legacy rule from Inventory A unless the "Legacy" column says what changed.

| Id | Req | Case | Expected | Actual (both runs) | Legacy | Status |
|---|---|---|---|---|---|---|
| E1-00 | Yes | Setup: the three accounts sign in | 200, 200, 200 | as expected | - | Pass |
| E1-01 | Yes | GetRightRoles without a token | 401 | 401 | anonymous controller | Pass |
| E1-02 | Yes | GetRightRoles as a member (no right on User Rights) | 403 "You Do Not Have Permission To Perform This Action." | as expected | no check | Pass |
| E1-03 | Yes | GetRightRoles as the parish administrator | 200, global roles and the parish role, no diocese role | 10 roles, Bishop absent | Pastor (6) and 35 were hidden (question 3) | Pass |
| E1-04 | Yes | GetRights, invalid role id | 400 | 400 | - | Pass |
| E1-05 | Yes | GetRights, a role the parish cannot edit (Bishop) | 422 "The Selected Role Is Not Available In This Parish." | as expected | any role id accepted | Pass |
| E1-06 | Yes | GetRights of Staff: the tree with the default rights | 200, Families Read/Write from the default, People not grantable, headers present | families 1 / default, people not grantable, 6 headers | a missing row showed as Read/Write | Pass |
| E1-07 | Yes | GetRights of the new parish role: no default, every page Deny | 200, Families 0 | as expected | rights copied from role 1 (1 for features 1 to 7) | Pass |
| E1-08 | Yes | SaveRights as a member | 403 | 403 | no check | Pass |
| E1-09 | Yes | SaveRights with no right | 400 | 400 | - | Pass |
| E1-10 | Yes | SaveRights with a feature twice | 400 | 400 | - | Pass |
| E1-11 | Yes | SaveRights on a group (People) | 422 "One Or More Features Are Not Valid For The Parish Menu." | as expected | - | Pass |
| E1-12 | Yes | SaveRights for a role the parish cannot edit | 422 | 422 | - | Pass |
| E1-13 | Yes | The administrator lowers his own role on User Rights | 409 "You Cannot Remove Your Own Access To User Rights." | as expected | allowed (lock-out) | Pass |
| E1-14 | Yes | Staff with the right lowers the Admin role on User Rights | 409 "The Admin Role Must Keep Read/Write Access To User Rights." | as expected | allowed | Pass |
| E1-15 | Yes | SaveRights for Staff: Families Read Only, Members Deny, Baptism unchanged | 200 "Updated Successfully.", 2 changed | as expected | update only of existing rows | Pass |
| E1-16 | Yes | Only the rights that differ from the default got a parish row | 2 rows | 2 | about 600 rows per parish | Pass |
| E1-17 | Yes | GetRights after the save: parish rows win over the default | Families 2 parish, Members 0 parish, Baptism 1 default | as expected | - | Pass |
| E1-18 | Yes | The staff menu follows the saved rights | Families Read Only in the menu, no /members | as expected | - | Pass |
| E1-19 | Yes | The same right saved again | 200, 0 changed | as expected | - | Pass |
| E1-20 | Yes | A parish role gets its first right | 200, 1 changed, Families Read/Write parish | as expected | the insert branch was commented out | Pass |
| E1-21 | Yes | The default rows were not changed by the parish saves | 0 | 0 | - | Pass |
| E1-30 | Yes | GetSupportData without a token | 401 | 401 | `[Authorize]` | Pass |
| E1-31 | Yes | GetSupportData as a member | 403 | 403 | no page check | Pass |
| E1-32 | Yes | GetSupportData with an unknown node | 400 | 400 | - | Pass |
| E1-33 | Yes | Staff with Read Only on Data Acquisition: may read, may not write | 200, 403 | as expected | no check | Pass |
| E1-34 | Yes | User Role list: the global roles are system rows and the parish role is not | Admin system + in use, parish role not system, 10 rows | as expected | a custom role was never "referred" | Pass |
| E1-35 | Yes | Study level options of a new parish | 200, none | as expected | the study levels of every parish | Pass |
| E1-36 | Yes | Add a study level without a name | 400 | 400 | - | Pass |
| E1-37 | Yes | Add a role with a 51-character name | 400 | 400 | 25 in the browser only | Pass |
| E1-38 | Yes | Add a study level | 201 "Saved Successfully.", new id | as expected | - | Pass |
| E1-39 | Yes | Add the same study level again (case-insensitive) | 409 "A Record With This Name Already Exists In This List." | as expected | -99 "{node} already exists" | Pass |
| E1-40 | Yes | Add a program without a study level | 400 | 400 | - | Pass |
| E1-41 | Yes | Add a program with a study level that is not of the parish | 422 "The Selected Study Level Is Not Valid." | as expected | accepted | Pass |
| E1-42 | Yes | Add a program | 201 | 201 | - | Pass |
| E1-43 | Yes | Add a parish role named like a global role | 409 | 409 | - | Pass |
| E1-44 | Yes | Add a parish role: it appears in User Rights | 201, role listed | as expected | - | Pass |
| E1-45 | Yes | Add a song category, an occupation, a post category and a post tag | 201 each | ok | - | Pass |
| E1-46 | Yes | Get a program by id: name and study level | 200, Grade 1 / the study level name | as expected | - | Pass |
| E1-47 | Yes | Get a study level that is not of the parish | 404 "No Record Found." | as expected | - | Pass |
| E1-48 | Yes | Program list filtered by study level, searched and sorted by study level | 200, 1 row Grade 1 | as expected | client-side filter | Pass |
| E1-49 | Yes | Study level list: the level with a program is in use | inUse true | as expected | - | Pass |
| E1-50 | Yes | Rename a global role | 403 "A System Role Is Read Only And Cannot Be Renamed Or Deleted." | as expected | disabled in the browser only | Pass |
| E1-51 | Yes | Rename a study level that is not of the parish | 404 | 404 | - | Pass |
| E1-52 | Yes | Rename a study level | 200 "Updated Successfully.", new name stored | as expected | - | Pass |
| E1-53 | Yes | Move a program to a study level that is not of the parish | 422 | 422 | - | Pass |
| E1-54 | Yes | Delete a global role | 403 | 403 | - | Pass |
| E1-55 | Yes | Delete a parish role that has a right | 409 "This Role Is In Use And Cannot Be Deleted." | as expected | rights hard-deleted with the role | Pass |
| E1-56 | Yes | Delete a study level that has a program | 409 "This Record Is In Use And Cannot Be Deleted." | as expected | - | Pass |
| E1-57 | Yes | Delete the program, then the study level | 200 "Deleted Successfully.", 200 | as expected | - | Pass |
| E1-58 | Yes | Delete the same study level again | 404 | 404 | - | Pass |
| E1-59 | Yes | Delete the new parish role: soft deleted | 200, IsDeleted 1 | as expected | - | Pass |
| E1-60 | Yes | GetSetting without a token | 401 | 401 | anonymous controller | Pass |
| E1-61 | Yes | GetSetting as a member | 403 | 403 | no check | Pass |
| E1-62 | Yes | GetSetting of a new parish: automatic ids, no prefix, no banner | 200, automatic, null prefixes, 0 banners, parish name | as expected | - | Pass |
| E1-63 | Yes | SaveSetting: automatic ids without the prefixes | 400 | 400 | required in the browser only | Pass |
| E1-64 | Yes | SaveSetting: a 16-character id prefix | 400 | 400 | - | Pass |
| E1-65 | Yes | SaveSetting: every prefix and the registration link on | 200 "Updated Successfully.", stored, `dbo.Parish` flag 1 | as expected | - | Pass |
| E1-66 | Yes | SaveSetting: manual ids clear the prefixes and switch the link off | 200, manual, null prefixes, link off | as expected | prefixes kept | Pass |
| E1-67 | Yes | Staff with Read Only on General Settings: may read, may not save | 200, 403 | as expected | Save disabled in the browser only | Pass |
| E1-68 | Yes | SaveBanner without a file | 400 | 400 | - | Pass |
| E1-69 | Yes | SaveBanner with a text file named .png | 400 | 400 | no server check | Pass |
| E1-70 | Yes | SaveBanner as staff with Read Only | 403 | 403 | - | Pass |
| E1-71 | Yes | SaveBanner with a PNG: listed with its uploaded name, stored under the service folder | 201 "Saved Successfully.", 1 banner, 1 more file | as expected | public `wwwroot` | Pass |
| E1-72 | Yes | GetBanner: the image itself with its media type | 200 image/png, same bytes | as expected | a public URL | Pass |
| E1-73 | Yes | GetBanner of another parish | 404 | 404 | - | Pass |
| E1-74 | Yes | Nine more banners then an eleventh | 201 x 9, then 409 "The Parish Already Has The Maximum Of 10 Banner Images.", 10 listed | as expected | no limit | Pass |
| E1-75 | Yes | DeleteBanner as staff with Read Only | 403 | 403 | - | Pass |
| E1-76 | Yes | DeleteBanner: the row and the file go | 200 "Deleted Successfully.", then 404, 1 file fewer | as expected | files never removed | Pass |
| E1-77 | Yes | DeleteBanner of the same banner again | 404 | 404 | - | Pass |
| E1-80 | Yes | GetProfile without a token | 401 | 401 | - | Pass |
| E1-81 | Yes | GetProfile as a member (no menu right needed) | 200, name, e-mail, role Member, no photo, the parish | as expected | any user id readable | Pass |
| E1-82 | Yes | GetProfileOptions: the countries with HasStates and the states | 200, 232 countries, United States has states | as expected | two lookups | Pass |
| E1-83 | Yes | UpdateContact with the required fields empty | 400 | 400 | browser only | Pass |
| E1-84 | Yes | UpdateContact: United States without a state | 422 "State Is Required For The Selected Country." | as expected | accepted | Pass |
| E1-85 | Yes | UpdateContact: a state of another country | 422 "The Selected State Does Not Belong To The Country." | as expected | accepted | Pass |
| E1-86 | Yes | UpdateContact: mailing address with the physical the same | 200 "Updated Successfully.", stored, physical copied, state name | as expected | - | Pass |
| E1-87 | Yes | UpdateContact: a different physical address in another country | 200, physical stored with its state name | as expected | - | Pass |
| E1-88 | Yes | UploadPhoto with a text file named .png | 400 | 400 | no server check | Pass |
| E1-89 | Yes | UploadPhoto with a PNG: stored under the service folder | 200 "Updated Successfully.", hasPhoto, 1 more file | as expected | public `wwwroot`, client name | Pass |
| E1-90 | Yes | GetPhoto: the image itself | 200 image/png, same bytes | as expected | - | Pass |
| E1-91 | Yes | UploadPhoto again: the previous file is replaced | 200, image/jpeg, same file count | as expected | old files kept | Pass |
| E1-92 | Yes | RemovePhoto: the row and the file go | 200 "Deleted Successfully.", then 404, no photo, 1 file fewer | as expected | no removal | Pass |
| E1-93 | Yes | RemovePhoto without a photo | 404 | 404 | - | Pass |
| E1-99 | Yes | Cleanup | 0 rows left; the banner and photo folders empty | 0; both folders empty | - | Pass |

### Frontend (for the owner; the pages were not clicked through by an agent)

| Id | Req | Case | Steps | Expected | Status |
|---|---|---|---|---|---|
| UI-1 | Yes | User Rights page | sign in as a parish administrator, open Administration > User Rights | the Role select with the global and parish roles; the grid with Category, Main Menu, Sub-Menu, Source, Access; headers show Access / Denied, pages Read/Write / Read Only / Denied | Not Run |
| UI-2 | Yes | User Rights cascade and save | change a main-menu row, then Save | its children follow; the toast "User Rights" / "Updated Successfully."; the Source column shows Parish for the changed rows | Not Run |
| UI-3 | Yes | User Rights guards | lower your own role on User Rights, or the Admin role below Read/Write | the API's 409 message in the alert; nothing saved | Not Run |
| UI-4 | Yes | Data Acquisition tabs | open Administration > Data Acquisition | the tabs the role may see (Song Category and Blogs & Forums only with those menu entries), the User Role tab lists the global roles with the System badge and no Edit / Delete | Not Run |
| UI-5 | Yes | Data Acquisition add / edit / delete | add a study level, a program with it, rename, delete the level | the dialogs, the toasts with the API messages, the level cannot be deleted while the program exists (409 message) | Not Run |
| UI-6 | Yes | Data Acquisition as Read Only | a role with Read Only on the feature | no Add button, no row actions | Not Run |
| UI-7 | Yes | General Settings form | open Administration > General Settings | the Prefix Settings radio; Automated Format shows the nine prefix fields; Enter Manually hides them; the Registration Link switch; Cancel restores, Save shows "General Settings" / "Updated Successfully." | Not Run |
| UI-8 | Yes | General Settings banners | upload two PNG files, then delete one | the tiles show the images with their names; the eleventh upload shows the API's 409; the delete asks for a confirmation and shows "Deleted Successfully." | Not Run |
| UI-9 | Yes | General Settings as Read Only | a role with Read Only on the feature | the values without Save, upload or delete | Not Run |
| UI-10 | Yes | My Profile | Dashboard > My Profile | the photo (initials until one is uploaded), name, e-mail, role, parish; Contact Details with "Edit Contact Details"; the Change Password card | Not Run |
| UI-11 | Yes | Contact Details dialog | Edit Contact Details, choose United States, no state, Save; then a state | the State select appears for a country with states and is required; the zip format of the United States is checked; "My Profile" / "Updated Successfully."; the card shows the new address | Not Run |
| UI-12 | Yes | Photo | upload a JPEG, then Remove Photo | the avatar shows the photo; the remove asks for a confirmation and the initials come back | Not Run |

## 4. Coverage check (skill section 11)

1. **Endpoints.** Inventory A sections 1.6, 3.1, 3.2, 3.3, 3.4: `UserRights/GetRoleAndModuleAsync`, `GetUserRightsAsync`, `SaveUserRightsAsync` -> `UserRight/*` (1.1); `UserRole/*` -> Dropped (0.15, duplicate); `ParishSetting/GetParishSettingsbyIdAsync`, `SaveParishSettingsAsync` -> `ParishSetting/*` (1.2; `SaveParishLogoAsync` belongs to the parish profile, 2.3); `DioceseDataAcquisition/GetSupportData`, `GetSupportDataById`, `SaveandUpdateSupportData`, `DeleteSupportData` -> `SupportData/*` (1.3); the unused `SupportData/*` controller -> Dropped (3.6); `Profile/GetUserProfile`, `UpdateUserProfile`, `UpdateUserImage` -> `Profile/*` (1.4); `Profile/ChangeUserPasswordById` -> `Authentication/ChangePassword` (0.5). Every row of `MAPPING.md` section 1 is `Tested`.
2. **Procedures.** `[Parish].[ManageUserRights]` -> `usp_UserRight_Manage`; `[dbo].[FetchUserRoles]`, `[SaveUserRole]`, `[DeleteUserRole]` -> Dropped with the page (the node of Data Acquisition replaces them); `[Parish].[GetParishSettingDetails]`, `[SaveParishSettingDetails]` -> `usp_ParishSetting_Manage` (the `Parish.DashboardSettings` part dropped, the logo part to 2.3); `[Parish].[GetSupportData]`, `[GetSupportDataById]`, `[SaveandUpdateSupportData]`, `[DeleteSupportData]` -> `usp_SupportData_Manage`; `[dbo].[GetUserProfile]`, `[UpdateUserProfile]` -> `usp_Profile_Manage`; `[Parish].[UpdatePassword]` -> phase 0. No reachable legacy procedure of these pages is without a row.
3. **Pages and routes.** `user-rights`, `general-settings`, `data-acquisition` are routes of the `parish` app and removed from `PENDING_PATHS` (68 left); `user-profile` -> `/profile`; `user-role` and `change-password` -> Dropped with reasons (0.15, 1.6).
4. **Fields and validations.** User Rights: role required, feature active page, access 0 to 2, no duplicate feature (legacy: none on the server). General Settings: the nine prefixes required with automatic ids, 15 / 5 characters (legacy: 15 / 5 in the browser, `VARCHAR(max)` on the server); the registration switch; banners PNG or JPEG by signature, 2 MB, at most 10 (legacy: 100 x 50 pixels in the browser only, no size or type check, no limit; the pixel rule is not reproduced, open item). Data Acquisition: name required, 100 characters, a role 50 (legacy: 100 and 25 in the browser; no server rule), the study level required for a program and of the parish. My Profile: mobile required with 10 digits (legacy mask `(999) 999-9999`), address line 1 and city required, lines 150 and city 50 (legacy 100 / 50 in the browser), country required, the state required where the country has states and of the country (legacy: both selects required, no pair check), zip required with the United States format for country 1 (legacy: a pattern for every country, 9 characters), the physical address required when it differs (legacy: the same); the photo PNG or JPEG by signature, 1 MB (legacy: 1,024 KB and the extension in the browser only).
5. **Grids and filters.** User Rights: the grid with the Category, Main Menu, Sub-Module (now Sub-Menu) and Accessibility (now Access) columns plus the new Source column; the Main Menu filter of the legacy is replaced by the whole tree with the group cascade (the filter only narrowed the view). Data Acquisition: the name column plus System and In Use badges, server paging, search and sort (legacy: client-side table with an export named after the node; the export is in phase 13 with the other exports, open item of `README.md` question 12). General Settings and My Profile have no grid.
6. **Messages.** "Saved successfully", "Unable to save", "{node} already exists", "Deleted successfully", "Unable to delete", "Are you sure to delete this record?", "Updated Successfully", "Update Failed", "Image size is too large...", "Please choose only .jpg, .jpeg, .png file formats", "Password Changed Successfully", "Incorrect Current password", "No data available" -> the `ErrorMessages` standard texts, the `ParishMessages` constants (section 2 of this phase's `LOG.md` names them per feature) and the `ConfirmDialog` texts; the save-failed toasts become the 4xx messages of the API.
7. **Permissions.** Feature 16 (User Rights), 65 (General Settings), 66 (Data Acquisition) are guarded by `[FeatureAccess]`: Deny, Read Only and Read/Write tested by the access tests and by E1-02, 08, 31, 33, 61, 67, 70, 75; the legacy pages checked `UserAccessRight === 2` in the browser only (Save disabled) or nothing at all. My Profile needs a signed-in user only, as the legacy profile menu entry; it acts on the token's user (E1-81).
8. **Side effects.** Files: banners and photos under the service folder with server-chosen names, removed with their rows (E1-76, E1-91, E1-92); no mail, no trigger; the legacy `Parish.DashboardSettings` upsert dropped; the registration link text deferred to phase 6.
9. **Quality.** Build 0 / 0, every test passes, no private method in the service projects, XML comments on every member, no `inheritdoc`, Title Case messages, `npm run check` in the six apps, the shared `ImagePreview` byte-identical; no `Password=`, `Pwd=` or bearer token in a new file (the one hit of the search is the phase 0 log line that describes the secret-free script).
10. **Docs.** `MAPPING.md` section 1, `PHASES.md`, this folder (`PHASE.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`, `e2e-phase1.ps1`), the Parish and Platform notes (backend, database, frontend), `Doc/Backend/README.md`, `Source/Database/2.Script/README.md`.

## 5. Defects found

- `npm run check` (parish): `Select` has no `autoFocus` prop (1.1), a `SUPPORT_NODES[1]` typed as possibly undefined (1.3), an unused import (1.2): fixed.
- The gateway run of 1.3 first failed because the API was on the `http` profile while the gateway forwards to `https://localhost:5084`; the E1-48 case threw on an empty page instead of recording a Fail: both fixed (the profile rule is in the backend note, section 1).
- The first General Settings e2e run threw on a duplicate hashtable key (`$prefixes + @{ ... }`): the case clones the table.
- A scripted rewrite of the three `GlobalUsings.cs` files of 1.4 duplicated a line (CS0105): rewritten by hand.
- The first profile access test expected the filter to answer 401 for a controller without a feature; the filter runs the action and `[Authorize]` / the service refuse: the test asserts that.

## 6. Result

Database (five scripts twice, the plan check), API (85 cases direct and through the gateway) and frontend checks (six apps) pass. The phase stays `Testing` until the owner runs UI-1 to UI-12.
