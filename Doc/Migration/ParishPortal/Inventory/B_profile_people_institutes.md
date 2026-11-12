# B. Church profile, people and institutes (Parish Portal)

Read-only legacy inventory for the migration. Every statement comes from a file read or a query run; items that could not be settled are marked "not determined" or "to be confirmed" and are repeated in section 6.3.

Abbreviations:
- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-parish\src`
- **BE** = `D:\Project\CHMS_SRC\Backend\OptionC_CHMS`
- **DB** = legacy database `optionccom_chms` (read-only queries)

---

## 0. Cross-cutting facts of the area

### 0.1 Shared tables and role ids

- **People are rows of `dbo.UserDetails`** (713 rows), shared with the Diocese portal. Role links are in `dbo.UserRoleXref` (685 rows). Parishioners belong to families through `Parish.Families` (196 rows) and `Parish.Familyusers` (522 rows). Family moves are logged in `dbo.FamilyHistory` (199 rows). Notes are in `dbo.UserNotesDetails` (408 rows). Member sacrament summary is in `dbo.MemberSacramentsDetails` (603 rows).
- **Parishes and mission parishes (substations) are rows of `dbo.ParishDetails`** (67 rows), shared with the Diocese portal.
- **The staff pages do not use the `StaffDetails` controller.** They use `UserProfile/*` (`BE\CHMS.API\Areas\UserManagement\UserProfileController.cs`), except one literal `/StaffDetails/GetUserImportedData` in `FE\redux\parishioners\action\ImportFamilyAction.js:64`.
- **Religious sisters, brothers and seminarians of the parish app use the Diocese `Priest/*` API family** (`FE\redux\institutes\action\PriestAction.js`), the same endpoints and procedures already described in `Doc\Migration\DiocesePortal\Inventory\B_members.md`. `PriestController` is `[AllowAnonymous]` on the class (`BE\CHMS.API\Areas\Diocese\DioceseMember\PriestController.cs:17`).
- **The bulk editor uses `BulkUpdate/*`** (`BE\CHMS.API\Areas\Parish\Administration\BulkUpdateController.cs`), procedures `Parish.BulkUpdate` and `Parish.BulkUpdateSupportData`.
- **Family and member import writes with `SqlBulkCopy` into `dbo.TempImportFamilyDetails` and `dbo.TempImportMembersDetails`** (not the `DataImport` schema), see 1.F.5. The `DataImport` schema tables (`DataImport.FamilyGroup`, `DataImport.Members`, `DataImport.ExistingFamily`) belong to the second, older import (`ImportNewMembers/*`).

- **Roles** (`dbo.Roles`, 21 rows): 1 Admin, 4 Bishop, 6 Pastor, 7 Staff, 8 Religious Men, 9 Religious Women, 10 Member, 11 Associate Pastor, 12 Assistant Pastor, 15 to 23 office-bearer roles. Users by `CHMSRoleId` in DB: 1 = 57, 4 = 4, 6 = 36, 7 = 32, 8 = 29, 9 = 26, 10 = 522, 11 = 3, 12 = 4; no user has role 35 (the "seminarian" type the pages send) and `dbo.Roles` has no row 35.
- **`UserDetails.IsDeleted` has three values:** 0 live, 1 deleted, 2 archived (2 users are archived in DB). `Parish.Families.IsDeleted` and `Parish.FamilyUsers.IsDeleted` are `int` too.
- **Code generation flag:** `dbo.ParishDetails.ISMANUAL` (1 = generated, 0 = typed) with the prefixes `FamilyCardCodeFormat`, `MemberCodeFormat`, `StaffCodeFormat` of the parish row; mission parish codes use `Diocese.DioceseSetting.ISMANUAL` + `SubParishPrefix`. All generated numbers are "count + 1".

### 0.2 Scope, rights and auth

- **Parish, user and role ids come from the browser** on every call (`state.login.userdata.objUserDetail` or the decrypted local storage `GetUserList`, `FE\constant\Common.jsx`). No controller of the area reads a claim. Single-record endpoints take a bare id (`FamilyID`, `UserId`, `InstituteId`, `ParishId`): any record of any parish can be read, changed or deleted by id.
- **Auth per controller:** JWT required: `FamiliesAndMember`, `UserProfile`, `StaffDetails`. Anonymous (`[AllowAnonymous]` or no attribute at all): `SubStation`, `ParishVicariate`, `Institution`, `BulkUpdate`, `Parish`, `Priest`, `Settings`, `ParishSetting`, `ImportNewMembers`, `UserManagement`, `Common`, `Registration`.
- **Rights:** `useMenuDetails()` gives `UserAccessRight` for the feature of the current route (`Parish.ModuleRights`: 1 Read/Write, 2 Read Only, 0 Deny). List pages disable or hide Add / Edit / Delete / Import / Archive when it is 2; no form page checks it and no endpoint checks it.
- **Routes** are children of `PrivateRoutes menu="layout"` (`AppRouting.jsx:292`): a signed-in session is all a route needs; ids in URLs are encrypted with the client-side helper `useEncryption`.

### 0.3 Side effects

- **Triggers on `dbo.UserDetails`** (`EDVUserInsert`, `EDVUserUpdate`, `SSOUserInsert` enabled; `SSOUserUpdate` disabled in this copy): every insert or update of a member, staff or religious person can write to the EDV / SSO databases (described in `Doc\Migration\DiocesePortal\Inventory\B_members.md` 0.2). They assume one row per statement.
- **Alert-system tables:** member and staff saves call `dbo.UpdateUserEmail` and `dbo.UpdateUserPhones` (`dbo.UserEmails`, `dbo.UserPhones`).
- **Files** (all under the public web root, no type or size check, never deleted): member and staff photos `Attachments/Profile`, mission parish image `Attachments/ParishProfile`, parish logo `Parish/{id}/Profile`, uploaded import workbooks `Attachment/Parish/Import/ImportTemplates` and `ImportTemplatePath.ParishStaffImportFilesPath`.
- **Excel:** GemBox.Spreadsheet (licence key from `GemBoxSettings.LicenseKey`) for templates; the uploads are read with the OLE DB provider `Microsoft.ACE.OLEDB.12.0` and `SqlBulkCopy`.
- **Mail:** no e-mail is sent by any flow of this area (no mail call in the controllers and procedures read; the service classes were not read line by line).
- **Passwords:** stored with `dbo.EncryptUserPassword` (reversible); `Parish.GetMemberDetailsbyId` and `Parish.GetParishFamilyDetailsbyId` return them decrypted; the import staging tables and grids hold them in plain text.
- **Errors:** most controller actions catch every exception, log it and return HTTP 200 with an empty `ResultArgs`.

### 0.4 Shared UI behaviour

Every list uses `CommonDataTable` (MaterialReactTable): the whole list is fetched in one call, then searched, sorted, filtered and paged in the browser, with Excel / PDF export and print in the toolbar (same component as the Diocese app, see `B_members.md` 0.4). No list of this area is paged on the server; `Parish.FilterByUserType` (member picker of the institute pages) is the only procedure with `OFFSET` paging.

---

## 1. Pages and workflows

### 1.0 Routes of the area (`FE\appRoutes\AppRouting\AppRouting.jsx`)

All routes below are children of the layout route wrapped in `PrivateRoutes menu="layout"` (`AppRouting.jsx:292`). FeatureIDs are given per page in the sections below (5 Families, 6 Members, 7 Staff, 31 Diocese, 32 Vicariate, 33 Parish, 34 Mission Parishes, 36 Religious Men, 37 Religious Women, 38 Institute, 86 Archive Users, 100 Institutions, 101 Our Pastors, 105 Seminarian; the add / edit / import / history / bulk-edit routes have no feature row of their own).

| Route | Component | Line |
|---|---|---|
| `diocese-details` | `pages/churchProfile/dioceseProfile/viewdioceseprofile.jsx` | 553 |
| `vicariate-details` | `pages/churchProfile/vicariateDetails/views/ViewVicariateProfile.jsx` | 473 |
| `parish-details` | `pages/churchProfile/parishDetails/views/ParishProfile.jsx` | 459 |
| `parish-profile` | `pages/churchProfile/parishDetails/views/ViewParishProfile.jsx` | 460 |
| `edit-parish-profile/:parishId/:dioceseId` | `.../parishDetails/views/EditParishProfile.jsx` | 462 |
| `view-substation-profile`, `sub-parish-details` | `.../substationDetails/views/ViewSubStationProfile.jsx` | 437, 446 |
| `add-substation-profile`, `add-sub-station`, `sub-station/:parishid`, `sub-station/:parishid/:MainParishId/:dioceseId/:isfromparish` | `.../substationDetails/views/AddSubStationProfile.jsx` | 441, 449, 451, 455 |
| `view-our-pastors` | `pages/churchProfile/ourpastors/OurPastors.jsx` | 748 |
| `families` | `pages/parishioners/families/views/ViewFamilies.jsx` | 348 |
| `families-bulk-edit` | `.../families/views/BulkEdit/BulkEditor.jsx` (+ `FamilyDetailsPopup.jsx`) | 349 |
| `import-family-members` | `.../families/views/FamilyMembersImport.jsx` | 351 |
| `add-family-details`, `add-family-details/:familyId` | `.../families/views/AddFamilyDetails.jsx` (+ `ViewFamilyMembers`, `ViewReduxFamilyMembers`, `partials/FamilyTransfer`) | 354, 356 |
| `family-history-details/:familyId` | `.../families/partials/ViewFamilyHistory.jsx` | 360 |
| `add-family-members`, `add-family-members/:memberId` | `.../families/views/AddFamilyMembers.jsx` | 364, 366 |
| `members` | `.../members/views/ViewMemberDetails.jsx` | 370 |
| `archive-users` | `.../members/views/ViewArchiveUsers.jsx` | 377 |
| `add-member-details/:isFrom`, `add-member-details/:userId/:familyId/:isFrom` | `.../members/views/AddMemberDetails.jsx` | 379, 383 |
| `staff` | `pages/parishioners/StaffProfile/ViewStaffProfile.jsx` | 475 |
| `add-staff`, `add-staff/:userid` | `.../StaffProfile/AddStaffProfile.jsx` (+ `partials/NotesModal`) | 482, 483 |
| `import-staff` | `.../StaffProfile/ImportStaff.jsx` | 484 |
| `religious-sisters` | `pages/Institutes/religiousSisters/ViewSisters.jsx` | 486 |
| `religious-brothers` | `pages/Institutes/religiousBrothers/ViewBrothers.jsx` | 487 |
| `add-religious-sister`, `edit-religious-sister/:UserId` | `.../religiousSisters/AddSisters.jsx` | 488, 495 |
| `add-religious-brothers`, `edit-religious-brothers/:UserId` | `.../religiousBrothers/AddBrothers.jsx` | 489, 491 |
| `view-semenarian-details` | `pages/Institutes/semenarians/ViewSemenarians.jsx` | 498 |
| `add-semenarian-details`, `edit-semenarian-details/:UserId` | `.../semenarians/AddSemenarians.jsx` | 499, 501 |
| `institutions` | `pages/Institutes/institutionDetails/ViewInstitutionDetails.jsx` | 540 |
| `add-institutions`, `add-institutions/:editInstitutionId` | `.../institutionDetails/AddInstitutionDetails.jsx` (+ `AddInstitutionMember`) | 541, 542 |
| `institute` | `pages/Institutes/instituteDetails/ViewInstituteDetails.jsx` | 545 |
| `add-institute`, `add-institutes/:editInstituteId` | `.../instituteDetails/AddInstituteDetails.jsx` (+ `AddInstituteMember`) | 546, 548 |

Other findings on routes and files:
- **"Ordained Priests" (`priests`, feature 35):** no route with path `priests` exists in `AppRouting.jsx` (search for `priests` in the router returned no route). Routes `pastor-details` and `religious-sisters-details` (lines 534 to 538) are report pages (`pages/Report/PastorDetails`, `pages/Report/ReligiousSisters`, imports at lines 197 and 205) and belong to the reports area.
- **Dead or misplaced files in the area's folders:**
  - `pages/Institutes/forms/History.jsx`: imported by no file (search for `forms/History` returned nothing). Dead.
  - `redux/member/action/MemberAction.js` (`/UserManagement/GetMembersDetails`, `ImportNewMembers/LoadTemplate`, `ImportNewMembers/ImportTemplateData`): no page imports `redux/member/` (search returned nothing outside the store). Dead; so the whole `ImportNewMembers` controller is not called by the parish app.
  - `redux/parishioners/action/settingsAction.js` (`Settings/GetSettingsbyIdAsync`, `Settings/SaveSettingsAsync`): no page imports it. The import pages use `redux/importsettings/action/ImportSettingsAction.js` for the same two endpoints.
  - `redux/chruchProfile/CouncilDetails/**` and `redux/chruchProfile/groupandassociation/**`: used only by `pages/ministries/**`, `pages/activities/**` and `pages/accountAndPayroll/Budget`; not part of this area.
  - `pages/churchProfile/vicariateDetails/views/ViewVicariateProfile.jsx:7` imports `@/redux/chruchProfile/VicariateDetails/action/VicariateDetailsAction` while the folder and file on disk are `vicariateDetails/action/vicariateDetailsAction.js` (case differs: works on Windows, breaks on a case-sensitive file system).

### 1.C Church profile pages

Common to all pages of this group:
- **Parish scope comes from the browser.** Each page computes `parishId` as `state.login.userdata.objUserDetail.parishId`, else `GetUserList.parishId` (decrypted local storage, `FE\constant\Common.jsx`), else 0, and sends it as a query parameter (for example `OurPastors.jsx:41-50`, `ViewSubStationProfile.jsx:35-46`). No endpoint of the group reads the token.
- **No endpoint of the group requires a token.** `ParishVicariateController` and `SubStationController` carry no `[Authorize]` (class headers at `ParishVicariateController.cs:10-14`, `SubStationController.cs:30-34`); `ParishController` is `[AllowAnonymous]` (`ParishController.cs:26`).
- **Rights:** list pages read `UserAccessRight` from `useMenuDetails()`; value 2 (read only) hides or disables Add / Edit / Delete; the form pages do not check it.
- Menu: 30 "Parish Profile" (header, no route), 31 Diocese, 32 Vicariate, 33 Parish, 34 Mission Parishes, 101 Our Pastors (`Parish.ModuleFeatures`, all `ParentId 0`, `isDelete 0`).

#### 1.C.1 Diocese details (read only)

- Route `diocese-details`, `viewdioceseprofile.jsx`, feature 31 "Diocese". Title "Diocese Details".
- Purpose: shows the diocese of the signed-in parish. Cards: counters (line 133 onwards), "Basic Info", "Address", "Contact", "Bishop Profile", "Bishop Message", "History" (lines 191-527). No form, no grid, no action.
- API: `GET ParishVicariate/GetDioceseDetailsByParishId?parishId=` -> `ParishVicariateRepository.GetDioceseDetailsByParishId` (`ParishVicariateRepository.cs:77-90`) -> `[Parish].[GetDioceseDetailsInChurchProfile] @ParishId`.
- Procedure: result 1 = one diocese row (name, code, established and started dates, address, state and country names, phone, mobile, e-mail, URL, fax, `Notes AS History`, logo file, bishop name / e-mail / DOB / phone / photo from `dbo.UserDetails` on `Diocese.BishopId`, counters `MemberCount`, `CouncilCount`, `GroupandAssociationCount`, `ParishCount`, `MissionParishCount`, `FamiliesCount`, `VicariateCount`, `BishopMessage` from `Diocese.BishopMessages`); result 2 = `Diocese.BannerImages` of the diocese. Tables read: `dbo.ParishDetails`, `dbo.Diocese`, `dbo.States_Full`, `dbo.Countries`, `dbo.UserDetails`, `dbo.UserRoleXref`, `Parish.CouncilDetails`, `Parish.AssociateGroup`, `Parish.Families`, `Diocese.Vicariate`, `Diocese.BishopMessages`, `Diocese.BannerImages`. Uses a temp table.
- Defects (procedure text):
  - `MemberCount` uses `LEFT JOIN #ParishDetails`, so it counts the role-10 users of **every diocese**, not this one.
  - `CouncilCount` and `GroupandAssociationCount` filter `ISNULL(IsActive,0)=0`, that is the inactive rows.
  - `FamiliesCount` filters on the outer alias `DP.DioceseID` and unqualified `IsActive` / `IsDeleted`.
  - `BishopName` is `FirstName + ' ' + LastName + MiddleName` with no separator before the middle name.
  - `BishopMessage` sub-query fails when a diocese has two messages (scalar sub-query, no `TOP 1`).
  - `FE\redux\chruchProfile\parishDetails\action\ParishAction.jsx:137, 156`: the `catch` blocks reference an undefined variable `errorGetDioceseDetailsByParishId`, so a failed call throws a ReferenceError instead of rejecting with the server message.

#### 1.C.2 Vicariate details (read only)

- Route `vicariate-details`, `ViewVicariateProfile.jsx`, feature 32 "Vicariate". Title "Vicariate Details"; cards "Basic Info" and "Contact" (lines 205, 292).
- API: `GET ParishVicariate/GetParishVicariateById?ParishId=&VicariateId=` (vicariate id from `objUserDetail.vicariateID` or `GetUserList.vicariateID`, lines 19-33) -> `[Parish].[GetvicariatesProfile] @ParishId, @VicariateId` (`QuerySingleAsync`, `ParishVicariateRepository.cs:40`).
- Procedure: one row of `Diocese.Vicariate` joined to `dbo.Diocese`, `dbo.Countries`, `dbo.States_Full`, `dbo.UserDetails` (vicar head) and `dbo.ParishDetails`; counters `ParishCount` (parishes of the vicariate), `MemberCount` (role-10 users of **the calling parish** joined to `Parish.FamilyUsers`), `InstitutionCount`, `familyCount`. `READ UNCOMMITTED`.
- Defects: `QuerySingleAsync` throws when the parish has no vicariate (0 rows), the controller swallows it; `ISNULL(Isdeleted,'')=0` compares a bit with an empty string; `Vicar_Forance` is always an empty string.

#### 1.C.3 Parish details (dashboard-like profile) and its edit form

- Routes `parish-details` (`ParishProfile.jsx`, feature 33 "Parish") and `parish-profile` (`ViewParishProfile.jsx`, no menu feature; a simpler read-only card page titled "Parish Details" with "Basic Info", "Address", "Contact" and an edit button, lines 33-50, 277-453). `edit-parish-profile/:parishId/:dioceseId` -> `EditParishProfile.jsx` (ids in the URL; decrypted in the page).
- `ParishProfile.jsx` shows: parish header with logo and an edit button (hidden when `UserAccessRight === 2`, line 419), statistic tiles filtered by `UserAccessRightforDashboard[accessKey] !== 0` (lines 149-160: mission parishes, families, members, councils, groups, communities, institutes, institutions), cards "Parish Pastor" (530), "History" (589), "Groups and Associations" (615, accordion with office bearers), "Council" (726), "Institutes" (838), "Institutions" (907), and a "Mission Parish Details" grid (1034; columns Mission Parish Name, Mission Parish Id, Patron, City, lines 116-130).
- API calls:
  - `GET Parish/GetParishProfile?ParishId=` (the page sends only `ParishId`; the action also takes `UserId` and `RoleId`, which arrive as 0) -> `ParishRepository.GetParishProfileAsync` (`ParishRepository.cs:86-99`) -> `[dbo].[GetParishProfileById] @ParishId, @UserId, @Roleid` read through `FetchDatabyClass` (XML shaped result). Note: the constant `GetParishProfile` (`[dbo].[GetParishProfile]`, an older one-parameter procedure) is only referenced in commented-out code (`ParishRepository.cs:54-67`).
  - `GET SubStation/GetSubstationDetails?MainParishId=` -> `[Parish].[GetSubStationDetails] @MainParishId` (list branch).
  - `GET ParishVicariate/GetParishProfileById?parishId=` (`ViewParishProfile.jsx`) -> `[Diocese].[GetParishDetails] @ActionId = 5` (`ParishVicariateRepository.cs:57-61`, `QuerySingleAsync`).
- `dbo.GetParishProfileById`: one nested XML document: parish row with counters from scalar function `dbo.GetparishCountDirectories(@ParishId, n)` (n = 10 mission parishes, 1 families, 2 members, 6 councils, 5 groups, 11 communities, 8 institutes, 7 institutions), groups with office bearers (`Parish.AssociateGroupMember.RoleId IN (15,16,17,18,19,20,21,23)`), active councils with office bearers, institutes (`Parish.InstituteDetails` + `Diocese.InstituteNames`), institutions, `Parish.BannerImages`, upcoming `dbo.Activties`, pastor history (`Diocese.PriestHistoryDetailsXref` where `CurrentOrgId = @ParishId`, role 1 Parish Pastor, 2 Associate Pastor, 3 Administrative Pastor, with assignments), and announcements (`Diocese.Announcements` + `dbo.AnnouncementsXref`, filtered by `@Roleid IN (1) OR PostTo IN (-1,-3,@RoleId)`). Many `FOR XML` sub-queries, `SELECT DISTINCT *`, scalar function per counter. With `RoleId = 0` from this page the announcement filter only matches `PostTo IN (-1,-3)`.
- **Edit form** (`EditParishProfile.jsx`), sections "Basic Information" and "Contact Details":

  | Field (name) | Control | Required | Rule / source |
  |---|---|---|---|
  | Upload Parish Logo (`profileImage`) | file | no | saved by the controller |
  | Name (`txtparishname`) | text | yes | |
  | Patron (`txtparishPatron`) | text | yes | |
  | Diocese (`ddldiocese`) | select | yes | `objDioceselist` of support data |
  | Vicariate Name (`ddlvicariate`) | select | no (rule commented out, line 214) | `objVicariatelist` |
  | Establishment Date (`dpestablishdate`) | date | yes | sent as `MM/DD/YYYY` |
  | Parish Pastor (`ddlparishpastor`) | select | yes | `objPastorslist` |
  | Assistant Pastors (`mltassociatepastors`) | multi select | no | sent as `associatePastors` |
  | Associate Pastors (`ddlparishadministrtor`) | select | no | sent as `administrativePastorId` (label and field disagree, lines 523-544) |
  | Address Line 1 (`txtaddress1`) | text | yes | |
  | Address Line 2 (`txtaddress2`) | text | no | |
  | City (`txtcity`) | text | yes | |
  | State (`ddlstate`) | select | yes | `objStatelist` |
  | Zip Code (`txtzipcode`) | text | yes | `/^\d{5}(-\d{4})?$/`, "Zip code must be 5 digits. Please enter 5 digits or in the format of zip+4." |
  | Country (`ddlcountry`) | select | yes | `objCountrylist` |
  | Mobile Number (`txtmobile`) | masked text | yes | at least 10 digits, "Please enter minimum  10 digits" |
  | Phone (Landline) (`txtphone`) | masked text | no | at least 10 digits when filled |
  | Email (`txtemail`) | text | yes | "Please enter valid email address" |
  | Website (`txtwebsite`) | text | no | URL, "Please enter valid URL.(http://www.example.com/index.html)" |
  | History (`ckparishhistory`) | rich text | no | |
  | Landmark (`txtlandmark`) | text | no | |

  Required message everywhere: "This field is required". The parish code is not editable (rule commented out, line 209; the procedure does not update `ParishCode`). The page also shows a read-only "Mission Parish Details" grid (Mission Parish Name, Mission Parish Code, Mission Parish Patron, City, Diocese Name, lines 341-377).
- Load: `GET Parish/GetParishDetailbyId?parishId=` -> `[Diocese].[GetParishDetails] @ActionId = 2` (3 result sets: parish, mission parishes, user accounts; `ParishRepository.cs:235-253`) and `GET Parish/GetParsihSupportData?dioceseId=&parishId=` -> `[Diocese].[GetParishSupportDetails] @ActionId = 1` (8 result sets read by position: dioceses, vicariates, pastors, states, countries, parishes, state of the parish, country of the parish; `ParishRepository.cs:292-316`). Both are described in `Doc\Migration\DiocesePortal\Inventory\A_profile_dashboard.md` (the Diocese inventory records that `GetParishDetailbyId` returns the decrypted parish administrator password).
- Save: `POST Parish/SaveParishDetails` (multipart, `isfromparish: true`, `userId` from the browser; lines 249-302). Controller `ParishController.cs:122-171`: saves through `[Diocese].[SaveParishDetails]`, then stores the logo under web root `Parish/{parishId}/Profile` (deleting the old files) and calls `_Acutis.UpdateParishImage`.
- `Diocese.SaveParishDetails` with `@IsFromParish = 1` (procedure lines 63-110): duplicate parish code -> -99, duplicate parish e-mail -> -97 (both across all dioceses); updates the `dbo.ParishDetails` row (all profile, address, family-card `FC*` and registration flags; **not** `ParishCode`, **not** `MemberRegistration`), updates `dbo.Organizations` for the parish, sets `UserDetails.ParishId` of the chosen pastor, deletes and re-inserts `Parish.AssociatePastorsXrefId`, `Parish.AdministrativePastorsXrefId`, `Parish.DeaconsXrefId` from the comma lists (`dbo.SplitString`). The parish branch does not touch the administrator login (that is the diocese branch). No transaction.
- Messages (`EditParishProfile.jsx:383-394`): "Saved successfully" then navigate to `/parish-details`; "Email already exists"; "Failed to save".
- Defects:
  - The page sends `fc*`, `sacramentsDetails`, registration flags, `enableZone`, `enableLanguageCommunity` from local state the form does not show (lines 276-292), so a save from this page can overwrite parish settings maintained elsewhere.
  - `DioceseId` is editable and sent by the client: a parish user can move the parish to another diocese.
  - `ParishRepository.SaveParishDetailsAsync` returns `Int16` (recorded in the Diocese inventory): parish ids above 32767 fail.
  - Anonymous endpoint, ids from the URL: any caller can overwrite any parish.

#### 1.C.4 Mission parishes (substations): list and form

- Routes `sub-parish-details` and `view-substation-profile` -> `ViewSubStationProfile.jsx`, feature 34 "Mission Parishes". Title "Mission Parish Details".
- Grid (`CommonDataTable`, client side): Id (`parishCode`), Name, Patron, Establishment Date, Mobile Number; row actions Edit and Delete (rendered disabled when `UserAccessRight === 2`, lines 81-94); Add button hidden for read only (line 142).
- Delete: confirm "Are you sure to delete this record?" -> `DELETE SubStation/DeleteSubstationDetails?ParishId=` -> `[Parish].[DeleteSubStationDetails]`: when an active, not deleted substation with that id exists, sets `Isdeleted = 1, IsActive = 0, Deletedon = GETDATE()` and returns 200, else 500. `DeletedBy` is not written; no check for families, members or users attached to the mission parish. Toast "Deleted successfully".
- Form routes `add-substation-profile`, `add-sub-station`, `sub-station/:parishid`, `sub-station/:parishid/:MainParishId/:dioceseId/:isfromparish` -> `AddSubStationProfile.jsx`:

  | Field (name) | Control | Required | Rule |
  |---|---|---|---|
  | Upload Image (`profileImage`) | file | no | |
  | Id (`txtParishCode`) | text | yes | sent as `parishCode` |
  | Name (`txtSubstationname`) | text | yes | |
  | Patron (`txtPatron`) | text | yes | |
  | Start Date (`txtStartedtDate`) | date | yes | `MM/DD/YYYY` |
  | Establishment Date (`txtEstablishmentDate`) | date | yes | `MM/DD/YYYY` |
  | Address Line 1 | text | yes | |
  | Address Line 2 | text | no | |
  | City | text | yes | |
  | State | select | yes | defaults to the state of the main parish (`objParishlistState`, lines 118-121) |
  | Zip Code | text | yes | `/^\d{5}(-\d{4})?$/` |
  | Country | select | yes | defaults to the country of the main parish |
  | Mobile Number | masked text | yes | at least 10 digits, "Please enter  minimum of 10 digits" |
  | Phone (Landline) | masked text | no | at least 10 digits when filled |
  | Email | text | yes | "Please enter  valid email address." |
  | Website | text | no | URL |
  | Note (`ckNote`), History (`history`) | rich text | no | |

- Load: `GET Parish/GetParsihSupportData?DioceseId=&ParishId=` and, on edit, `GET SubStation/GetSubstationDetailsById?ParishId=` -> `[Parish].[GetSubStationDetailsByParishId]` (returns the state and country ids **of the main parish**, not of the substation, in `RAState` / `RACountry`).
- Save: `POST SubStation/SaveSubstationDetails` (multipart; `mainParishId` = `GetUserList.parishId`, line 213). Controller `SubStationController.cs:80-124`: stores the image under web root `Attachments/ParishProfile/{name}_{MM_dd_yyyy_hh_mm_ss}{ext}` (no type or size check), then `[Parish].[SaveSubStationDetails]`.
- `Parish.SaveSubStationDetails`: derives `@DioceseId` from the main parish. Insert: when `Diocese.DioceseSetting.ISMANUAL = 1` the code is generated as `SubParishPrefix + (count of substations of the diocese + 1)`, else the typed code is used; rejects a code that exists among **deleted** rows (-97; the test uses `Isdeleted = 1`, so a live duplicate code is accepted) and an e-mail used by any parish row (-99); inserts into `dbo.ParishDetails` with `IsSubstation = 1, IsActive = 1`. Update: code duplicate among live substations of the diocese (-97), e-mail duplicate (-99); the code itself is never updated. `@VicariateId` and `@ParishPastorId` have no default and are not sent by the form: the repository passes the DTO defaults. No transaction (single statement).
- Messages: 200 "Saved successfully" then navigate to `/sub-parish-details`; -99 and 203 show the server `statusMessage` as a warning (lines 124-133); -97 shows nothing in the page.
- Defects: the generated code counts deleted rows too and can collide; the flag is named `ISMANUAL` but 1 means automatic numbering (comment in the procedure: "1 Manual prefix, 0 Automatic prefix" while the code generates when it is 1); `History` parameter is `VARCHAR(225)` for a rich-text field; the extra route parameters `:MainParishId/:dioceseId/:isfromparish` are not read for the save.

#### 1.C.5 Our pastors (pastor history)

- Route `view-our-pastors`, `OurPastors.jsx`, feature 101 "Our Pastors". Title "Our Pastors".
- Filter form: Pastor Category (`SelectedValue`, default -1 = all; options to be read from the page, role 1 Parish Pastor, 2 Associate Pastor, 3 Administrative Pastor in the procedure), From Year (default: 6 years ago), To Year (default: this year); rules "This field is required", "From year cannot be in the future", "To year cannot be in the future" (lines 64-82). Result: cards with photo, name, e-mail, phone, years and status; "No data to display" when empty.
- API: `GET Parish/GetPriestHistoryDetails?parishId=&fromYear=&toYear=&categoryId=` -> `ParishRepository.GetPriestHistoryDetails` (`:529-546`) -> `[Parish].[PastorHistory] @ParishId, @CategoryId, @DateFrom, @DateTo`.
- Procedure: `Diocese.PriestHistoryDetailsXref` joined to `dbo.UserDetails` where `CurrentOrgId = @ParishId`, role filter, and `YEAR(DateFrom)` or `YEAR(DateTo)` between the two years (non-SARGable, year passed as varchar); status 'Active' when `DateTo IS NULL`; sorted by status then year descending. A pastor still in office whose start year is before the range is not returned. `IsDeleted` of the history row is not filtered here (it is in `dbo.GetParishProfileById`).

### 1.C.6 "Ordained Priests" (feature 35, `priests`)

Menu row 35 exists (`RoutingUrl = 'priests'`, not deleted, shown in user rights) but the router has no `priests` route: the menu entry leads to the catch-all `NoAccess` page (`AppRouting.jsx:386`, `path="*"`). The only priest page of the parish app is the report `pastor-details` (`pages/Report/PastorDetails`, reports area). No add / edit priest page exists in the parish app: priests are maintained in the Diocese portal.

### 1.F Families and members

Menu: 4 "People" (header), 5 Families (`families`), 6 Members (`members`), 86 Archive Users (`archive-users`). Controller `FamiliesAndMemberController` requires a JWT (line 29) but reads nothing from it: `ParishId`, `UserId`, `LoginUserId` come from the browser on every call.

#### 1.F.0 Data model (DB, read-only queries)

- **`Parish.Families`** (196 rows; clustered PK on `FamilyID`; no foreign key, no other index): `FamilyID int identity, FamilyName varchar(100), ParishId, RegistrationDate date, RegisterNumber, [Folio Number], FamilyCardNumber varchar(20), ResidentType, SubParishId, UAEPresenceSinceMonth, UAEPresenceSinceYear, Rite, IssuedOn, CommunityId, AddressLine1/2, City, State int, Zip, Country int` (mailing address), `PhysicalAddressLine1/2, PhysicalCity, PhysicalState, PhysicalZip, PhysicalCountry, IsPhysicalAddressSame bit, IsActive bit, Reason, ExitDate, Note, Phone varchar(20), EMAIL varchar(100), Familyhead int` (UserId of the head), `IsDeleted int, InactiveDate, Deleted_Date, Istransfered, BECId` (base ecclesial community). The procedures of this area write only: name, parish, both addresses, registration date, head, e-mail, phone, card number, sub parish, active flag, BEC, inactive / deleted dates. `RegisterNumber`, `Folio Number`, `ResidentType`, `UAEPresence*`, `Rite`, `IssuedOn`, `CommunityId`, `Reason`, `ExitDate`, `Note` are not written by any procedure read here.
- **`Parish.FamilyUsers`** (522 rows; **heap, no key, no index**): `FamilyID, UserID, FamilyRelationshipTypeID tinyint, IsDeleted int, Signinaccess int`. One row per member (a member belongs to one family: the save procedure updates the row `WHERE UserId = @UserId`).
- **`Parish.FamilyRelationshipTypes`** (10 rows): 1 Father, 2 Mother, 3 GrandFather, 4 GrandMother, 5 LegalGuardian, 6 StepFather, 7 StepMother, 8 Son, 9 Unknown, 10 Daughter.
- **`dbo.UserDetails`** (713 rows; clustered PK; no foreign key; triggers `EDVUserInsert`, `EDVUserUpdate`, `SSOUserInsert` enabled, `SSOUserUpdate` disabled): a member is a row with `CHMSRoleId = 10` (522 rows, 63 with `IsDeleted <> 0`), `UserRoles = '10'` (CSV), one `dbo.UserRoleXref` row per role, `MemberCode` and `MemberCardNumber` (both receive the same generated value), `Email` (login user name), `MemberEmail` (contact), `Password varbinary` (`dbo.EncryptUserPassword`), `PortalAccess`, `IsActive`, `IsDeleted` (0 live, 1 deleted, **2 archived**), profile columns (`Prefix, FirstName, MiddleName, LastName, DOB, Gender, IsHispanic, Ethnicity, MaritalStatus, Mobile, BloodGroupId, StudyLevelId, ProgramId, OccupationId, AnnualIncome, BEC, RelationshipId, UniqueFileName` photo, both addresses, `Notes, NotesDate, NotesTitle`, `SubParishId`).
- **`dbo.FamilyHistory`** (199 rows; clustered PK): one open row per family (`DateTo IS NULL`) created with the family; on transfer the open row is closed with a snapshot of every `Parish.Families` column and `PastorFeedback`, and a new open row is inserted.
- **`dbo.UserNotesDetails`** (408 rows; **heap**): `NotesId identity, UserId, NotesDate, NotesTitle varchar(150), Notes varchar(max), IsDeleted, RoleId, CreatedBy, UpdatedBy, CreatedOn, UpdatedOn`.
- **`dbo.MemberSacramentsDetails`** (603 rows; clustered PK): free-text sacrament summary of a member (baptism, eucharist, confirmation, marriage, death), one row per user; separate from the sacrament registers (`dbo.BaptismDetails`, `Parish.HolyEucharistDetails`, `Parish.ConfirmationDetails`) of another area.
- **No "tags" table.** The endpoints `GetParishMemberTags` / `GetParishMemberTagsbyId` (procedures `Parish.GetParishMemberTags`, `Parish.GetMemberetailsbyTags`) are called by no file of the parish app (app-wide search). `Parish.GetParishMemberTags` returns three lookups (groups, states, institutions) and `Parish.GetMemberetailsbyTags` lists members of a parish filtered by group or by the family's physical state: a "tag" here is only a filter value. Dead for this app.
- **Photos and files:** only the member photo (`ProfileImage`), saved to web root `Attachments/Profile/{name}_{MM_dd_yyyy_hh_mm_ss}{ext}` with no type or size check (`FamiliesAndMemberController.cs:182-206`); the file name goes to `UserDetails.UniqueFileName`. No other attachment exists on a family or member.

**Family and member codes** (`Parish.SaveFamilyandMemberDetails`, `Parish.SaveParishMemberDetails`, `Parish.DataImport_FamilyAndMemberCompleteGenericImport`):
- The switch is `dbo.ParishDetails.ISMANUAL` of the parish (not the diocese setting). **1 = generated, 0 = typed**, despite the name (comment in the procedure: "1= automatic, 0= mannual"). The UI reads the same flag from `ParishSetting/GetParishSettingsbyIdAsync` (`isManual`) and makes the code field required only when it is false and the record is new (`AddFamilyDetails.jsx:85, 199-202`; `AddMemberDetails.jsx:306-309`).
- Generated family code = `ParishDetails.FamilyCardCodeFormat` + (count of live, active families of the parish + 1). Generated member code = `ParishDetails.MemberCodeFormat` + (count of live, active **users of any role** of the parish + 1).
- The number is a count, not a sequence: deleting or deactivating a record makes the next code repeat an existing one; two saves at the same time get the same code; no unique constraint exists.
- Typed codes: a family code is rejected (-96) when a live, active family of the parish has it; a member code is rejected (-98) when a live, active user has it in `MemberCode` or `MemberCardNumber` (across all parishes).

#### 1.F.1 Families list

- Route `families`, `ViewFamilies.jsx`, feature 5. Title "Families".
- Grid (`CommonDataTable`, client side; whole list in one call): Family Id, Family Name, Home Phone, Head of Family, Family Members (count), Registered Date, Status (Active / Inactive). Row actions Edit, Delete, History; with `UserAccessRight === 2` Edit and Delete are disabled and History stays (lines 147-180). Toolbar: Add (`/add-family-details`), Import (`/import-family-members`), bulk edit (`/families-bulk-edit`), disabled for read only (lines 232-258). When the signed-in user's primary role is 10 (`isMember`, lines 34-36) the toolbar buttons are not rendered at all (line 230).
- `GET FamiliesAndMember/GetFamiliesAndMemberAsync?ParishId=&userId=` -> `[Parish].[GetParishFamilyDetails] @UserID, @ParishId`: families of the parish with `IsDeleted = 0`; when the caller's `CHMSRoleId` is 10 only the families the caller belongs to; `DISTINCT`, ordered by `FamilyCardNumber` (string order); `IsReferred` = family has at least one `FamilyUsers` row; member count excludes deleted users only (archived members, `IsDeleted = 2`, are counted). The role is looked up from the `userId` sent by the browser.
- Delete: confirm "Are you sure to delete this record?" -> `DELETE FamiliesAndMember/DeleteFamiliesDetails?FamilyID=` -> `[Parish].[DeleteFamilyDetails]`: sets the family `IsDeleted = 1, IsActive = 0, Deleted_Date`, all its `FamilyUsers` rows `IsDeleted = 1` and **all its members** `UserDetails.IsDeleted = 1, IsActive = 0` (their logins stop working). No parish check, no transaction, no check for sacrament or ministry records. Returns 200, or 500 when the id does not exist. Toast "Deleted successfully".

#### 1.F.2 Add / edit family

- Routes `add-family-details`, `add-family-details/:familyId` (encrypted id), `AddFamilyDetails.jsx`. Sections "Basic Information", "Address" (physical), mailing address with a "Same as physical address" check box, and a members grid (`ViewReduxFamilyMembers` for a new family: members kept in the Redux slice `familymember`; `ViewFamilyMembers` for an existing family: Member Name, Date Of Birth, Relationship, Mobile Number, row Edit / Delete).

  | Field | Control | Required | Rule / source |
  |---|---|---|---|
  | Family Id (`FamilyCardNumber`) | text | only when codes are typed and the family is new | |
  | Family Name | text | yes | DB `varchar(100)` |
  | Home Phone | masked text | yes | at least 10 digits, "Please enter minimum  10 digits" |
  | E-Mail (`EmailFamily`) | text | yes | "Please enter valid email address." |
  | Head of the family (`FamilyHead`) | select of the members | yes on edit only | on insert the first member of the list becomes the head |
  | Mission Parish | select | no | result set 6 of the support data |
  | Base Community | select | no | `Parish.BasicEcclesialCommunity` of the parish |
  | Status | radio Active / Inactive | | |
  | Physical: Address Line 1, City, State, Zip Code, Country | text / select | yes | zip `/^\d{5}(-\d{4})?$/` |
  | Physical: Address Line 2 | text | no | |
  | Mailing: Address Line 1, City, State, Zip Code, Country | text / select | yes unless "Same as physical address" | |

- A new family must have at least one member: "Please add at least one member to the family" (lines 484-512). "Add member" navigates to `/add-family-members` (line 464), which collects one member into the Redux slice (page `AddFamilyMembers.jsx`: same member fields as 1.F.4; it checks the login e-mail and member id with `GET FamiliesAndMember/CheckMailExists` and loads lookups with `GetFamilyandMemberSupportDataAsync` and `Registration/GetRegistrationData`). The family and all its members are then sent in one request.
- Load: `GET FamiliesAndMember/GetFamiliesAndMemberAsyncById?familyId=` -> `[Parish].[GetParishFamilyDetailsbyId]` (family row + members; the member result sets include **`dbo.DecryptUserPassword(UD.password) AS Password`**, procedure lines 34 and 77), `GET FamiliesAndMember/GetFamilyandMemberSupportDataAsync?ParishId=` -> `[Parish].[GetFamilySupportData]` (10 result sets read by position: blood groups, relationship types, families of the parish, ethnicities, prefixes via `dbo.GetUserPrefix`, mission parishes, **all active parishes of all dioceses**, families again, base communities, roles 7 and 10), `Common/GetCountryDetails`, `Common/GetStateDetailsById`, `ParishSetting/GetParishSettingsbyIdAsync`.
- Save: `POST FamiliesAndMember/SaveFamilyDetails` (JSON). **Every member field is sent as one string per column, the values of all members joined with the character U+25C6 (black diamond)** (`AddFamilyDetails.jsx:290-430`), and the procedure pops one value per member in a `WHILE` loop with `dbo.system_PopString` (about 50 calls per member). A value that contains the separator, or an empty value in the middle, shifts every later column.
- `Parish.SaveFamilyandMemberDetails`:
  - Insert: family e-mail must not exist on a live, active family of **any parish** (-99); typed card number must be free in the parish (-96); inserts the family (`RegistrationDate = GETDATE()`), sets the card number, copies the physical address into the mailing columns when "same" is checked (defect: `AddressLine2 = @PhysicalAddress1`), opens the `dbo.FamilyHistory` row, then per member: inserts `dbo.UserDetails` (`CHMSRoleId 10`, `UserRoles '10'`, `OrgId 1`, `MasterUserId 1`, `CreatedBy 1` hard-coded, `Password = dbo.EncryptUserPassword(...)`, family addresses), `dbo.UserRoleXref (10)`, `dbo.UpdateUserEmail`, `dbo.UpdateUserPhones`, `dbo.MemberSacramentsDetails`, `Parish.FamilyUsers`; the first member becomes `Familyhead`; finally sets `IsActive` of all members from the family status. Returns 200.
  - Update: e-mail must not exist on another family, deleted ones included (-99); updates the family columns (card number included, no duplicate check on update), `InactiveDate`, sets **`IsActive` of every member** to the family status and **overwrites the physical and mailing address of every member** with the family's. Members are not touched otherwise.
  - Defects: no transaction around the multi-table loop (a failure in member 3 leaves the family and two members saved); `PortalAccess` is not set for members created here (only `FamilyUsers.Signinaccess`), so "sign in access" chosen in the family flow is stored in a different column than the member form uses; no duplicate check on the member login e-mail in this procedure (the UI pre-checks with `CheckMailExists`); `MailingCity = @PhysicalStateId` when "same" is checked on insert; `@UserId VARCHAR(50)` is reused as the new member id; local variables declared `VARCHAR` without length (`@Prefixs VARCHAR=0`, `@Genders`, `@Relationships`, ...) keep one character, so a prefix id or relationship id of two digits (relationship 10 "Daughter") is truncated to its first digit.
- Messages: 200 "Saved successfully" -> `/families`; -99 "Email already exists"; -96 "Family Id already exists" (lines 670-677).
- **Family transfer** (`partials/FamilyTransfer.jsx`, dialog "Transfer Family" on the edit page): Diocese (required), Parish (required), Mission Parish, Pastor Feedback (required count: three `required` rules, lines 56-58). Lookups: `GET FamiliesAndMember/GetFamilyDioceseSupportDataAsync` (`[Parish].[GetFamilySwitchSupportData]`: every open diocese), `GetFamilyParishSupportDataAsync?DioceseId=` (active parishes of the diocese), `GetFamilySubParishSupportDataAsync?ParishId=`. Save `POST FamiliesAndMember/SaveFamilyHistory` -> `[Parish].[SaveParishFamilyHistory]`: closes the open history row (snapshot + feedback + `DateTo`), sets `Families.ParishId / SubParishId` and `UserDetails.ParishId / SubParishId` of every member to the target, inserts a new open history row. **A parish user can move a family and its user accounts into any parish of any diocese without the target's consent**; the family card number and member codes keep the old parish's prefix; no transaction; `PastorFeedback` parameter is `VARCHAR(255)` while the column is `varchar(max)`.
- **Family history** (`family-history-details/:familyId`, `ViewFamilyHistory.jsx`, titles "View Family History" / "Family History"): grid Family Name, Diocese Name, Parish Name, Date From, Date To, Pastor Feedback. `GET FamiliesAndMember/GetFamilyHistoryDetails` -> `[Parish].[ViewFamilyHistory] @FamilyId, @FamilyHistoryId`: closed rows only (`DateTo IS NOT NULL`).

#### 1.F.3 Members list and archive

- Route `members`, `ViewMemberDetails.jsx`, feature 6. Title "Members". Grid: Family Name, Family Id, Member Id, Member Name, Mobile Number, Registered Date, Status. Row actions Edit, Delete, Archive (disabled for read only, lines 204-223). Toolbar Add (`/add-member-details/{isFrom}`); the Import button's link is commented out (line 258).
- `GET FamiliesAndMember/GetMemberAsync?ParishId=&UserId=` -> `[parish].[GetMemberDetails]`: users of the parish with `CHMSRoleId = 10` and `IsDeleted = 0`; a caller with role 10 sees only the members of the caller's own family; per row eight correlated `EXISTS` flags (eucharist, baptism, confirmation, council, community, commission, group membership). Defect: the baptism flag is hard-coded `bd.UserId = 813` instead of the row's user.
- Delete: `DELETE FamiliesAndMember/DeleteMemberDetails?UserId=` -> `[Parish].[DeleteMemberDetails]`: 500 when the user is not live and active; -99 when the user is the head of a live, active family; else `UserDetails.IsDeleted = 1, IsActive = 0` and `FamilyUsers.IsDeleted = 1`. Messages: "Deleted successfully", "Member is referred" (-99), "Unable to delete". An inactive member cannot be deleted (returns 500).
- **Archive:** confirm "Are you sure you want to archive?" -> `POST FamiliesAndMember/ArchiveMemberDetails {UserId, Isdeleted: 2}` -> `[Parish].[ArchiveUserDetails] @ActionId = 0`: `UPDATE dbo.UserDetails SET IsDeleted = @Isdeleted WHERE UserId = @UserId`, nothing else. Toast "Archived successfully". The same call is used by the staff list (`ViewStaffProfile.jsx:19`).
- **Archive users** (`archive-users`, `ViewArchiveUsers.jsx`, feature 86, title "Archive Users"): grid Family Id, Family Name, First Name, Last Name, Role, DOB, Mobile Number; row action Unarchive (confirm "Are you sure you want to unarchive?", sends `Isdeleted: 0`; toast "Unarchived successfully"). List: `GET FamiliesAndMember/GetArchiveMembersAsync?ParishId=` -> same procedure, `@ActionId = 1`: users of the parish with `IsDeleted = 2`, any role, joined to family and role.
- Findings on archive:
  - "Archived" is a third value of `IsDeleted`; every procedure that tests `IsDeleted = 0` hides the user, every one that tests `IsDeleted <> 1` or `ISNULL(IsDeleted,0) = 0` behaves differently; `IsActive`, `PortalAccess` and `FamilyUsers` are not changed, so sign-in behaviour of an archived user depends on how the sign-in procedure tests `IsDeleted` (another area).
  - **The client chooses the value**: any integer is written into `IsDeleted` for any `UserId` (no parish check, no role check). The endpoint can delete (1), restore (0) or archive any user of any parish or diocese, including a deleted one.
  - The head of a family can be archived (no check), leaving the family without a visible head.
  - The `UPDATE` fires the `SSOUserInsert` and `EDVUserUpdate` triggers (cross-database sync, see Diocese inventory B 0.2).

#### 1.F.4 Add / edit member

- Routes `add-member-details/:isFrom` and `add-member-details/:userId/:familyId/:isFrom` (all encrypted), `AddMemberDetails.jsx`. `isFrom` decides where the page returns after a save: the family edit page or `/members` (lines 853-859).
- Sections and fields:

  | Section | Field | Control | Required | Rule / source |
  |---|---|---|---|---|
  | Family Details | Family Name | select of families of the parish | (rule commented out, line 304) | fills Family Id and Head of Family (`GetMemberSupportDataAsync?FamilyId=`) |
  | Member Details | Upload Image | file | no | |
  | | Member Id (`MemberCode`) | text | only when codes are typed and the member is new | |
  | | Prefix | select | no (rule commented out) | `dbo.Prefixes` |
  | | First Name, Last Name | text | yes | DB parameter `VARCHAR(50)` |
  | | Middle Name | text | no | |
  | | Date of Birth | date | yes | |
  | | Gender | radio Male / Female | yes | |
  | | Hispanic | radio Yes / No | no | |
  | | Ethnicity | select | yes | `dbo.Ethnicity` |
  | | Relationship | select | yes | `Parish.FamilyRelationshipTypes` |
  | | Roles (`mltRoles`) | multi select | yes | roles 7 Staff and 10 Member (result set 10 of the support data) |
  | | Primary Role | select | no (rule commented out; value not sent, line 523) | |
  | | BEC | select | no | |
  | | Email (`MemberEmail`) | text | no | contact e-mail |
  | | Mobile Number | masked text | yes | |
  | | Blood Group | select | yes | `dbo.BloodGroups` |
  | | Marital Status, Study Level, Program, Occupation, Annual Income | select / text | no | |
  | | Status | radio Active / Inactive | | |
  | Access/Security | Allow Signin Access ? | radio Yes / No | | "Invalid selection" |
  | | User Name | text | when sign-in access is Yes | must be an e-mail, "Enter valid email address." |
  | | Password, Confirm Password | password | when sign-in access is Yes and the member is new | min 8, one lower, one upper, one digit, one special (`@$!%*?&`); "Minimum number of characters is 8"; "Passwords must match" |
  | Address | physical and mailing blocks as on the family form | | | |
  | Baptism | Date of Baptism, Name of God Father (50), Name of God Mother (50), Name of the Parish (150), Name of the Pastor (50), Name of the Place (150) | | no | max lengths from the page |
  | Holy Eucharist | Date of Eucharist, Parish (150), Pastor (50), Place (150) | | no | |
  | Confirmation | Date of Confirmation, Parish (150), Pastor (50), Place (150), Sponsor Name (150) | | no | |
  | Matrimony | Date of Marriage, Husband Name (150), Wife Name (150), Parish (150), Pastor (50), Place (150), Witness 1 (30), Witness 2 (30) | | no | |
  | Anointing of the Sick/Last Rites | Date, Name of the Place (100), Name of the Parish (100), Name of the Pastor (50), Place of Burial (150), Buried with the Rites of (150) | | no | |
  | Notes | Date, Title (100), Description; grid "Member Notes Report" | | no | |

- Load: `GET FamiliesAndMember/GetMemberAsyncById?userId=` -> `[Parish].[GetMemberDetailsbyId]` (**returns the decrypted password**, procedure line 28), `GetFamilyandMemberSupportDataAsync`, `GetMemberSupportDataAsync`, `Common/*` lookups, `Registration/GetRegistrationData`, `ParishSetting/GetParishSettingsbyIdAsync`, notes via `GetUserNotesDetails`.
- Save: `POST FamiliesAndMember/SaveMemberDetails` (multipart) -> photo saved by the controller -> `[Parish].[SaveParishMemberDetails]` (about 90 parameters). Two near-identical branches, selected by `@Signinaccess`:
  - Both: -90 when the family is inactive ("Family is Inactive").
  - **With sign-in access, new:** login e-mail not used by a live user (-99), contact e-mail not used (-99), code free (-98); inserts `dbo.UserDetails` with `CHMSRoleId = 10` (always, whatever roles were chosen), `UserRoles` = the chosen CSV, `PortalAccess`, encrypted password, code; one `dbo.UserRoleXref` row per chosen role; a `dbo.UserNotesDetails` row (even when no note was typed); `dbo.UpdateUserEmail` / `dbo.UpdateUserPhones`; `dbo.MemberSacramentsDetails`; `Parish.FamilyUsers`. Returns 200.
  - **With sign-in access, edit:** same three duplicate checks excluding the user; updates the row (**`Password = dbo.EncryptUserPassword(@Password)` unconditionally**: the edit form is pre-filled with the decrypted password, so an empty password field overwrites it), rewrites `UserRoleXref`, inserts or updates the note, moves the `FamilyUsers` row to the chosen family, upserts the sacrament summary, updates `Parish.HolyEucharistDetails.FamilyId / FamilyName` when a eucharist date is given, and **when the member is set inactive marks his membership rows inactive** (`StatusId` / `Status = 2`) in the first table found among `Parish.InstituteMemberDetails`, `Parish.InstitutionMemberDetails`, `Parish.CouncilMemberDetails`, `Parish.AssociateGroupMember`, `dbo.CommunityMembers` (an `ELSE IF` chain: only one of the five).
  - **Without sign-in access, new:** rejects the same first / middle / last name inside the family (-97; with a NULL middle name the test never matches), login e-mail used by any row (-99; an empty e-mail matches other members without e-mail), code (-98); same inserts; **returns the new UserId instead of 200**, so the page's `StatusCode === 200` test fails and the user sees no success toast unless the id happens to equal 200.
  - **Without sign-in access, edit:** the name check contains `@UserId <> @UserId` (always false, so never rejects); contact e-mail check (-99); same updates.
  - A staff role (7) chosen in "Roles" only adds a `UserRoleXref` row; the primary role stays 10.
- Messages (lines 853-875): 200 "Saved successfully"; -90 "Family is Inactive"; -99 and 203 "Email already exists"; -97 "FamilyId already exists" (the procedure uses -97 for a duplicate name); -98 "Member Id already exists".
- `GET FamiliesAndMember/CheckMailExists?Email=&MemberId=` -> `[Parish].[CheckMailExists]`: -98 when a live, active user has the member id; -99 when a live user has the e-mail; else 200 (the procedure ends with `SELECT @StatusCode` of an undeclared variable outside the listed logic; to be confirmed).
- **How a member becomes a portal user:** "Allow Signin Access ?" = Yes with a user name (e-mail) and a password typed by the staff user; stored as `UserDetails.Email`, `Password` (reversible), `PortalAccess = 1`, role 10. No e-mail is sent, no activation, no first-login password change. The import does the same from the Excel columns "Sign in Access?", "User Name*", "Password*". The self-registration flow (`Registration/*`) is another area.
- **Notes:** `partials/NotesModal.jsx` (Date, Notes; required) and the notes block of the member and staff forms. `POST FamiliesAndMember/SaveUserNotesDetails`, `GET .../GetUserNotesDetails`, `DELETE .../DeleteUserNotesDetails?id=` -> `[Parish].[ManageUserNotesDetails]` (ActionId 1 list / get, 2 insert or update with a duplicate test on date + text -> 203, 3 soft delete). `@Notes` is `VARCHAR(500)` while the column is `varchar(max)`; `NotesTitle` is not handled by this procedure (only by the member save); no parish check.

#### 1.F.6 Bulk editor

- Route `families-bulk-edit`, `BulkEdit/BulkEditor.jsx` (+ `Form.jsx`, `FamilyDetailsPopup.jsx`). Title "Families Bulk Edit". Left: searchable list of the families of the parish with check boxes and "Select All"; a click on a family opens a read-only popup "Family Details" ("Basic Information", "Address") loaded with `GetFamiliesAndMemberAsyncById`. Right: "Update the following field to the selected values": a field selector, then one of: Home Phone, Mission Parish, Base Community, Status (Active / Inactive, with the hint "If you choose the status as inactive, the selected families will be unable to access the system when you change the status."), City, State, Zip Code, Country, or option 3 "Same as Physical Address".
- Rules: "Please fill any one field to update the family details."; changing the selector with unsaved values asks "Are you sure to change the field? All the unsaved data will be lost."; success "Updated successfully.".
- API: `GET BulkUpdate/BulkUpdateSupportDataAsync?parishId=` -> `[Parish].[BulkUpdateSupportData]` (5 result sets: families, base communities, mission parishes, countries, states); `POST BulkUpdate/BulkUpdateAsync` `{familyIds (CSV), updateFields, parishId, + the filled fields | sameAsPhysicalAddress}` -> `[Parish].[BulkUpdate]`.
- `Parish.BulkUpdate`: one `UPDATE Parish.Families ... WHERE FamilyID IN (split of the CSV) AND ParishId = @ParishId`, each column kept when its parameter is NULL; status 2 = inactive; when inactive also `UserDetails.PortalAccess = 0` for every member of the families (without the parish filter). Returns 200.
- Defects:
  - The mailing columns are written as `CASE WHEN @IsPhysicalAddress IS NOT NULL THEN Physical... END` with no `ELSE`: **every bulk update that is not "Same as Physical Address" sets `AddressLine1, AddressLine2, City, State, Country, Zip` of the selected families to NULL** (to be confirmed against the DTO default of `SameAsPhysicalAddress`; when the DTO property is a non-nullable `bool` the parameter is never NULL and every bulk update copies the physical address over the mailing address instead).
  - Setting families active again does not restore `PortalAccess`; setting inactive does not set `UserDetails.IsActive` (the single-family save does).
  - `BulkUpdateController` has no `[Authorize]` (class header lines 11-15): the endpoint is anonymous.

#### 1.F.5b Import of families and members: wizard page, validation and final migrate

- Route `import-family-members`, `FamilyMembersImport.jsx`, title "Import Families & Members". Steps are driven by `dbo.ImportSettings.ImportCurrentStep` for `TypeId = 2` and the parish (`GET UserProfile/GetImportStepAsync?ParishId=&typeId=2` -> `dbo.FetchImportStep`): 0 / 1 upload, 2 errors to correct, 3 ready to confirm. Upload accepts `.xlsx` ("Upload User Excel File"). The page shows four grids: families with errors and valid families (Id, Family Name, Home Phone, E-Mail, Mission Parish, Address Line 1, Address Line 2, City, State, Zip Code, Country, + Error Description), members with errors and valid members (Id, Family Name, Is Head of the Family, First Name, Middle Name, Last Name, Date of Birth, Gender, Ethnicity, Relationship, Mobile, Blood Group, User Name, + Error Description). It also loads `Settings/GetSettingsbyIdAsync?DioceseId=` (diocese import settings). Success toast "Saved successfully".
- **Validation** `Parish.Delete_UnwantedDataForFamilyAndMembers @ParishId` (18.5k characters, about 40 `UPDATE` statements, dynamic SQL):
  1. deletes fully empty rows of both staging tables with `sp_executesql` over the column list (**no `ParishId` filter: rows of other parishes' running imports are deleted too**);
  2. `Parish.Import_Member_EmailDuplicateValidation` and `Parish.Import_Family_EmailDuplicateValidation`: "Email already exists</br>" when the user name (members) or e-mail (families) is repeated in the file or exists on a live, active `dbo.UserDetails` / `Parish.Families` row of any parish;
  3. code handling by `ParishDetails.ISMANUAL`: typed codes must be present and unique ("Id already exists</br>"), else generated;
  4. required members columns: Family Name, Is Head of the Family, First Name, Last Name, Date of Birth, Gender (`'0'` or `'1'`), Ethnicity, Relationship, User Name, Password, Mobile, Blood Group; mobile must be 10 characters without spaces;
  5. required family columns: Family Name, Home Phone, E-Mail, Address Line 1, City, State, Zip Code, Country; zip must be 5 characters; home phone 10 characters; a family must have at least one member row and one member with `IsHeadOfFamily = 'yes'` ("Please add at least one member to the family.</br>").
  Each failed rule sets `HasError = 1` and appends an HTML fragment to `ErrorDescription`. User name and password are required for every member, whatever "Sign in Access?" says.
- `POST FamiliesAndMember/GetImportedData` and the upload both return `Parish.Import_GetFamilyAndMemberDetails` (two result sets: staged families, staged members **with the plain-text password column**), which also moves `ImportSettings.ImportCurrentStep` (1, 2 with errors, 3 without).
- `GET FamiliesAndMember/FinalImportFamilyAndMembers?ParishId=` -> service `FinalImportFamilyAndMembers` (uses `Parish.CheckFamilyAndMemberImportedData`: error flags of both staging tables, then the staged data; exact C# flow to be confirmed).
- **Final migrate** `POST FamiliesAndMember/FamilyAndMembersFinalConfirmationAsync?ParishId=` -> `[Parish].[DataImport_FamilyAndMemberCompleteGenericImport]`: a cursor over `dbo.TempImportFamilyDetails` with a nested cursor over the members of the same family name. Per family: resolves state and country by name, inserts `Parish.Families`, sets the card number (typed or generated), opens the `dbo.FamilyHistory` row. Per member: resolves blood group, ethnicity, relationship and prefix by name, inserts `dbo.UserDetails` (role 10, encrypted password), `dbo.UserRoleXref (10)`, sets `MemberCode`, inserts `Parish.FamilyUsers`, sets `Familyhead` for the "Yes" row. Then deletes both staging tables, resets the import step to 0, returns 200.
- Defects of the final migrate (procedure text):
  - **Neither cursor nor the final `DELETE` filters on `ParishId`**: the family cursor reads `FROM dbo.TempImportFamilyDetails` (all parishes), the member cursor `WHERE FamilyName = @FamilyName` (members of a same-named family of another parish's file are attached too), and the staging tables are emptied for everyone. Two parishes importing at the same time corrupt each other.
  - Rows with `HasError = 1` are not excluded in the procedure (it relies on the page not offering "confirm" while errors exist).
  - No transaction; nested cursors; a lookup by name that finds nothing stores NULL (state, country, ethnicity, relationship).
  - `MemberSacramentsDetails`, `UpdateUserEmail` / `UpdateUserPhones` are not written for imported members (the manual save writes them).
  - Mission parish (`SubParish` text) handling and `PortalAccess` from "Sign in Access?": to be confirmed in the last pass.
- **Old second import (dead):** `ImportNewMembers/*` (`[AllowAnonymous]`), staging in the `DataImport` schema (`DataImport.FamilyGroup`, `DataImport.Members`, `DataImport.ExistingFamily`, all 0 rows; procedures `DataImport.Member_InitializeGenericImport`, `InitialDelete_UnwantedData`, `new_getGenericImportPage`, `CheckFamilyImportData`, `CompleteMemberGenericImport`, `DeleteInvalidFamilyName`, `ValidateEmailUsernameDuplication`, `Parish.import_addNewUsersFromFile`, `Parish.GetFamilies`). Its only caller, `redux/member/action/MemberAction.js`, is imported by no page. Classification: Not Required.

#### 1.F.5 Import of families and members: upload step (read: `BE\CHMS.API\Areas\Parish\FamiliesAndMember\FamiliesAndMemberController.cs:427-737`)

- **Template** `GET FamiliesAndMember/GetImportTemplateAsync?parishId=`: loads the workbook at `ImportTemplatePath.FamilyandMembersImportTemplate` under the web root with GemBox (`GemBoxSettings.LicenseKey`), calls `GetFamilyTemplateAsync(ParishId)` (procedure `[parish].[GetFamily]`) and, when the first cell of the first row is not "False", hides column A ("Id*") of sheets `Family` and `Members` (lines 454-462). Fills sheet `SupportData` from `Parish.Import_GetSupportData` (7 result sets): column 1 StateName, 2 Country, 3 Name (mission parish), 4 RelationshipType, 6 Ethnicity, 8 Prefix, 9 BloodGroup (lines 467-473). Returns file `ImportFamilyAndMember{ParishId}.xlsx`. On an exception returns HTTP 500 (line 483).
- **Upload** `POST FamiliesAndMember/ImportFamilyAndMembers` (multipart `file`, `parishId`):
  1. saves the file under web root `Attachment/Parish/Import/ImportTemplates/{guid}{ext}` (lines 562-584); the file is never deleted and the extension is not checked;
  2. opens it with OLE DB provider `Microsoft.ACE.OLEDB.12.0` (line 588), which must be installed on the server;
  3. `Parish.Import_DeleteExistRecords(@ParishId)` clears earlier staging rows (line 539);
  4. sheet `Family` -> `SqlBulkCopy` -> `dbo.TempImportFamilyDetails`. Column map: `Id*` FamilyCardNumber, `Family Name*`, `Home Phone*`, `E-Mail*`, `Mission Parish` SubParish, `Address Line 1*`, `Address Line 2`, `City*`, `State*`, `Zip Code*`, `Country*`, ParishId (lines 607-619);
  5. sheet `Members` -> `dbo.TempImportMembersDetails`, only when the header row of the second sheet matches the expected names for the first 17 columns (`Id*`, `Family Name*`, `Is Head of the Family?*`, `Prefix`, `First Name*`, `Middle Name`, `Last Name*`, `Date of Birth*`, `Gender`, `Hispanic`, `Ethnicity*`, `Relationship*`, `Mobile*`, `Blood Group *`, `Marital Status`, `Sign in Access?`, `User Name*`; `Password*` is mapped but its header is not checked: the loop stops at index 16, lines 632-647);
  6. `Parish.Delete_UnwantedDataForFamilyAndMembers(@ParishId)` validates and removes bad rows (line 542);
  7. returns `Parish.Import_GetFamilyAndMemberDetails` (flag 1).
  Without a file the action only returns the staged data (flag 0, line 550).
- **Defects (upload):**
  - A wrong `Members` header sets a local `resultArg` that is never returned; the method still returns `true` (lines 677-683), so the user gets no error and the family rows are staged without members.
  - Every exception is swallowed and an empty `ResultArgs` is returned with HTTP 200 (lines 553-559).
  - The plain-text password of every imported member sits in `dbo.TempImportMembersDetails.Password` and in the uploaded file kept on disk in the public web root.
  - `ExcelToDataReader` builds the OLE DB command by string formatting (`ParishId` is a long, sheet name is a constant: no injection, but the pattern is noted; line 699).
- **Review step, final data and confirm** (`GetImportedData`, `FinalImportFamilyAndMembers`, `FamilyAndMembersFinalConfirmationAsync`; the C# method name of the last one is `BaptismFinalConfirmation`, line 727): see 1.F.5b. The page imports only the thunks `DownloadImportFamilyTemplate`, `UploadFamilyExcelData`, `GetFinalData` and `FamilyAndMemberFinalConfirmation` (`FamilyMembersImport.jsx:31-36`); the thunks for `FamiliesAndMember/GetImportedData` and `StaffDetails/GetUserImportedData` in `ImportFamilyAction.js` are not imported by it.

### 1.S Staff and staff import

Menu: 7 "Staff" (`staff`, child of 4 People). API family `UserProfile/*` (`BE\CHMS.API\Areas\UserManagement\UserProfileController.cs`, JWT on the class, line 29) -> `UserProfileService` -> `UserProfileRepository`. The Diocese `StaffDetails/*` endpoints are not used by these pages.

#### 1.S.1 Staff list

- Route `staff`, `ViewStaffProfile.jsx`. Title "Staff Details". Grid (client side): Id (staff code), First Name, Last Name, Mobile Number, Email, Primary Role, Created Date, Status. Row actions Edit, Delete, Archive (disabled when `UserAccessRight === 2`, lines 137-155); toolbar Add and Import (read-only check at line 209).
- `POST UserProfile/GetUserProfileAsync {UserTypeId: 7, ParishId}` -> `[Parish].[GetUserProfileDetails] @UserTypeId, @ParishId`. For type 7: users of the parish with `IsDeleted = 0`, role in (1 Admin, 7 Staff) with `Roles.TypeId IN (2,0)`, `IsAdmin = 0` (the parish administrator created by the diocese is hidden), `IsFromDiocese = 0`; seven correlated sub-queries per row flag sacrament and ministry references; ordered by created date descending. For any other type: all users of that role **of every parish** (no parish filter; roles 4, 5, 6, 8, 9 excluded).
- Delete: confirm "Are you sure to delete this record?" -> `DELETE UserProfile/DeleteUserProfileAsync?UserId=` -> `[Parish].[DeleteUserProfileDetails]`: `UPDATE dbo.UserDetails SET Isdeleted = 1 WHERE UserId = @UserId` and nothing else (no parish check, no role check, `IsActive` unchanged, no self-delete protection, references not checked although the list computes them).
- Archive: same call as members (`FamiliesAndMember/ArchiveMemberDetails {UserId, Isdeleted: 2}`), toast "Archived successfully". Archived staff appear in "Archive Users" (1.F.3).

#### 1.S.2 Add / edit staff

- Routes `add-staff`, `add-staff/:userid`, `AddStaffProfile.jsx`.

  | Section | Field | Control | Required | Rule / source |
  |---|---|---|---|---|
  | Basic Information | Upload Image | file | no | web root `Attachments/Profile` (`UserProfileController.cs:109-125`) |
  | | Id (staff code, `StaffId`) | text | only when codes are typed and the staff is new (lines 201-204) | generated when `ParishDetails.ISMANUAL = 1` |
  | | Prefix | select | no | |
  | | First Name, Last Name | text | yes | DB `VARCHAR(50)` |
  | | Middle Name | text | no | |
  | | Gender | radio | yes | |
  | | Date of Birth | date | yes | |
  | | Blood Group | select | yes | |
  | | Mission Parish | select | no | `Common/GetMissionParishByparishId` |
  | | Roles (`mltRoles`) | multi select | yes | roles list of `GetUserProfileDetailsById` |
  | | Primary Role | select | yes | becomes `CHMSRoleId` |
  | | Mobile Number | masked text | yes | at least 10 digits, "Please enter minimum of 10 digits" |
  | | Email (`MemberEmail`) | text | no | "Please enter valid email address" |
  | Contact Details | Address Line 1, City, State, Zip Code, Country | | yes | zip `/^\d{5}(-\d{4})?$/` |
  | | Address Line 2 | | no | |
  | | "Same as Physical Address" + mailing block | | mailing required unless checked | |
  | Access / Security | User Name (`Email`) | text | yes | e-mail format |
  | | Password, Confirm Password | password | yes for a new staff; optional on edit (empty keeps the password) | min 8, one lower, one upper, one digit, one special (`@$!%*?&`); "Passwords must match" |
  | | Locked Out of Account | radio Yes / No | | `IsLockedout` |
  | | Disable Account | radio Yes (0) / No (1) | | default No (1); the value is stored in `IsActive` |
  | Staff Notes | grid Date, Notes with Edit / Delete; `NotesModal` | | | 1.F.4 notes endpoints; "Notes already exist" (203) |

- Load: `GET UserProfile/GetUserProfileByIdAsync?userId=&ParishId=` -> `[Parish].[GetUserProfileDetailsById]` (user row, blood groups, roles; no decrypted password in the procedure text), `Common/GetCountryDetails`, `Common/GetStateDetailsById`, `Common/GetMissionParishByparishId`, `ParishSetting/GetParishSettingsbyIdAsync`, `FamiliesAndMember/GetUserNotesDetails`.
- Save: `POST UserProfile/SaveUserProfileAsync` (multipart) -> `[Parish].[SaveUserProfileDetails]`:
  - Update: login e-mail used by another live user -> -99; updates the row (`CHMSRoleId = @RoleId`, `IsActive = @IsDisabled`, `PortalAccess = 1` always, `MasterUserId = 0`, password only when a non-empty one is sent), rewrites `dbo.UserRoleXref` from the CSV.
  - Insert: e-mail used by a live user -> -99; staff code already used in the parish (deleted rows included) -> -98; inserts (`PortalAccess = 1`, `CreatedBy = 0`, `JoinedDate = GETDATE()`), role rows, then sets `StaffCode` = `ParishDetails.StaffCodeFormat` + (count of live, active users of the parish + 1) when `ISMANUAL = 1`, else the typed code.
  - Both: `dbo.UpdateUserEmail`, `dbo.UpdateUserPhones` (alert-system tables). Returns 200.
  - Defects: the staff code is not updated on edit and not sent to the duplicate test on edit; **the client chooses `RoleId` and `UserRoles`**, so a staff user who can open this page can give any user id (including his own, `@UserId` from the form) role 1 Admin, or any other role id; `ParishId` and `OrgId` come from the client (a user can be moved to another parish); `@Email VARCHAR(50)` truncates longer login e-mails (column is wider); no transaction; `@DOJ` is accepted and ignored.
- Messages: 200 -> navigate `/staff` (line 519-520); notes: "Saved successfully", "Notes already exist", "Deleted successfully". No literal text for -99 / -98 was found in `StaffProfileReducer.jsx` (search for `message`, `-99`, `-98` returned nothing): the page shows the server `statusMessage`; its wording is not determined.

#### 1.S.3 Import staff

- Route `import-staff`, `ImportStaff.jsx`. Title "Import Staff", an "Instruction" panel, "Upload Staff Excel File" (`.xlsx`). Step from `dbo.ImportSettings` with `TypeId = 1` (`UserProfile/GetImportStepAsync`). Defect: the page calls `GetSettingsDetails(GetUserList?.parishId)` (line 95), which sends a **parish id as `DioceseId`** to `Settings/GetSettingsbyIdAsync`.
- Grids: rows with errors (Id, First Name, Last Name, Gender, Mobile Number, Address Line 1, Address Line 2, City, State, Zip Code, Country, User Name, **Password**, Error Description) and final rows (same + Role). The plain-text password of every staged user is shown in the grid.
- Chain (`UserProfileController.cs:180-407`):
  1. `GET UserProfile/GetStaffTemplateAsync?ParishId=`: workbook `ImportTemplatePath.ParishStaffTemplate` (GemBox), column A of sheet `Staff` hidden when `[parish].[GetFamily]` returns a row (codes generated); HTTP 500 on error.
  2. `POST UserProfile/ImportStaffDataAsync` (file, `ParishId`): saves the file under `ImportTemplatePath.ParishStaffImportFilesPath` as `{ParishId}_{guid}{ext}` (never deleted), checks the header row of the first sheet against the expected names, `Parish.DataImport_UserInitializeGenericImport` (clears the staging rows of the parish), OLE DB `Microsoft.ACE.OLEDB` reader -> `SqlBulkCopy` into **`Parish.DataImport_User`** (columns: ParishId, `Id *` StaffCode, `First Name *`, `Last Name *`, `Gender *`, `Mobile Number *` PhoneNumber, `Address Line 1 *`, `Address Line 2`, `City *`, `State *`, `Zip Code *`, `Country *`, `User Name *` Email, `Password *`), then `Parish.DataImport_UserInitialDelete_UnwantedData` (validation), then returns the staged data.
  3. Validation messages written to the staging row: "Id is required", "First Name is required", "Last Name is required", "Gender is required", "Mobile Number is required", "Invalid Mobile Number", "Address Line 1 is required", "City is required", "State is required", "Zipcode is required", "Invalid ZIP code format", "Country is required", "User Name is required", "User Name is already exist" (`Parish.DataImport_User_ValidateEmailDuplication`), "Password is required" (each followed by `</br>`).
  4. `GET UserProfile/GetStaffImportedData` -> `[Parish].[DataImport_Usernew_getGenericImportPage]`; `GET UserProfile/GetStaffFinalDataAsync` -> `[Parish].[DataImport_UserFinalData]`; both return XML (`ExecuteScalar<string>` pattern of the Diocese import).
  5. Confirm (`AlertDialog`, line 303) -> `POST UserProfile/StaffFinalConfirmationAsync?ParishId=` -> `[Parish].[DataImport_UserCompleteGenericImport]`: builds an XML of the staged rows of the parish, `EXEC Parish.DataImport_UserFinalDataMigrate @ParishId, @XmlUsers` (resolves state and country by name, **role fixed to 7 Staff**, `INSERT ... SELECT` into `dbo.UserDetails` with `dbo.EncryptUserPassword`, inside a transaction), deletes the staging rows of the parish, resets the step, returns 200. Status 200 -> navigate `/staff`; 204 handled separately (line 121).
- Defects: after the set-based insert the staff code is assigned with `WHERE UserId = @UserId` and `(SELECT StaffCode FROM #UserInput)`: only one row gets a generated code, and with typed codes the scalar sub-query fails when the file has more than one row; **no `dbo.UserRoleXref` row is written for imported staff** (the procedure text contains no reference to the table), while the manual save writes one per role; the `INSERT ... SELECT` fires the single-row `EDVUserInsert` trigger once (Diocese inventory B 0.2).

### 1.I Institutes

Menu: 36 "Religious Men" (`religious-brothers`, child of 4 People), 37 "Religious Women" (`religious-sisters`, child of 4), 105 "Seminarian" (`view-semenarian-details`), 38 "Institute" (`institute`), 100 "Institutions" (`institutions`), 35 "Ordained Priests" (no route, 1.C.6).

#### 1.I.1 Religious women, religious men, seminarians

- Lists: `ViewSisters.jsx` ("Religious Women Details", `userType: 9`), `ViewBrothers.jsx` ("Religious Men Details", `userType: 8`), `ViewSemenarians.jsx` ("Seminarian Details" / grid title "Semenarian Details", `userType: 35`). Grid: First Name, Last Name, Email, Mobile Number ("Mobile" for seminarians); row Edit / Delete and Add, disabled or hidden when `UserAccessRight === 2`. Delete confirm "Are you sure to delete this record?"; toasts "Deleted successfully", "Record referred", "Delete failed".
- Forms: `AddSisters.jsx` (1862 lines), `AddBrothers.jsx` (1469), `AddSemenarians.jsx` (1318), with the shared partials `forms/AddEducation.jsx`, `forms/Formation.jsx`, `forms/Sacraments.jsx` (`forms/History.jsx` is dead). Field groups of the sisters form (titles read from the page): Basic Information (Prefix, First Name, Middle Name, Last Name, DOB, Blood Group, Community, Designation, Institute, Institution, Consecrators, Mobile Number, Email), Contact Details (physical and mailing address, each with Fax), Access/Security (Allow Login Access, User Name, Password, Confirm Password, Locked Out of Account, Disable Account), education and formation grids (Edit / Delete rows), and sacrament blocks: Baptism, Holy Eucharist (with Date of Reconciliation), Confirmation, Holy Orders (Date of Ordination, Name of the Parish, Name of the Bishop, Name of the Place, Witness 1, Witness 2), Anointing of the Sick/Last Rites. Messages: "Saved successfully", "Email already exists", "Save failed". The brothers and seminarian forms have the same structure; their field-by-field differences and the validation rules of the three forms were not compared line by line (not determined).
- API: the Diocese **`Priest/*` family**, all `[AllowAnonymous]`: `GET Priest/GetPriestDetailsAsync` (list with the parish id, and by id), `GET Priest/GetPriestSupportDataAsync`, `GET Priest/GetProgramDataAsync`, `GET Priest/GetSubParishDataAsync`, `GET Parish/GetParsihSupportData`, `POST Priest/SavePriestAsync` (multipart, `IsFromDiocese: 0`, `Usertype` 8 / 9 / 35), `DELETE Priest/DeletePriestProfile`. The chain and the procedures (`Diocese.GetPriestProfile`, `Diocese.GetPriestSupportData`, `Diocese.SavePriestDetails`, `Diocese.DeletePriestProfile`, ...) are described in `Doc\Migration\DiocesePortal\Inventory\B_members.md` section 1; the parish app differs only by sending its `ParishId` and `IsFromDiocese = 0`. `Diocese.GetPriestProfile` returns the decrypted password (recorded there).
- Findings: seminarians are saved with `CHMSRoleId = 35`, a role id that does not exist in `dbo.Roles` (0 such users in DB); the parish app can create and delete religious people, who are diocese-level records, through anonymous endpoints; "Promote" and "Transfer" of the Diocese app are not offered here.

#### 1.I.2 Institutes (religious institutes present in the parish)

- Routes `institute` (`ViewInstituteDetails.jsx`, feature 38, "Institute Details"), `add-institute`, `add-institutes/:editInstituteId` (`AddInstituteDetails.jsx` + `AddInstituteMember.jsx`).
- Tables: `Parish.InstituteDetails` (14 rows; **heap, no key**): `InstituteId, EractedDate varchar(50), EstablishmentDate varchar(50)` (dates stored as text), address, `State int, Country int`, `Mobile, Landline, Email, Website, AdditionalNotes, ParishId, DioceseInstituteId` (-> `Diocese.InstituteNames`, 21 rows, the diocese master with `ManageBy`), `Vision, Mission, Motto`, `IsDeleted`. `Parish.InstituteMemberDetails` (14 rows; heap): `InstituteID, RoleId` (-> `dbo.ManagementRoles`: 1 Director, 2 President, 3 Vice President, 4 Coordinator, 5 Secretary, 6 Asst.Secretary, 7 Tresurer, 8 Member, 9 Coordinator's Role), `ChmsRoleId` (member type), `MemberId` (-> `dbo.UserDetails`), `DateFrom, DateTo, StatusId, IsDeleted`.
- List grid: Institute Id, Institute Name, Manage By, Start Date, Establishment Date, City, Mobile Number; Edit / Delete (read-only check). `GET Institution/GetInstituteAsync?ParishId=&UserType=` -> `[Parish].[GetInstituteDetails]` (institutes of the parish joined to the diocese name; `IsReferred` = an institution uses it; optional filter on `ManageBy`). Delete -> `DELETE Institution/DeleteInstituteAsync?InstituteId=&InstituteMemberId=` -> `[Parish].[DeleteInstituteDetails]` (ActionId 1 soft-deletes the institute, 2 a member row; the referred flag is not checked on the server; members are not deleted with the institute). Toast "Deleted successfully".
- Form "Basic Information": Institute Name (select of the diocese institute names, required), Motto, Start Date (`eractedDate`, required), Establishment Date (rule at line 125), Vision, Mission; "Contact Details": Address Line 1 (required), Address Line 2, City (required), State (required), Zip Code (rule at line 134), Country (required), Mobile Number (rule at line 141), Phone (Landline), Email (rule at line 149), Website (URL), Additional Notes. Members grid "Institute Members": Member, Role, Date From, Date To, Status, with Edit / Delete.
- Save: `POST Institution/SaveInstituteAsync` -> `[Parish].[SaveInstituteDetails]`: e-mail must be unique among the live institutes of the parish (-97); insert or update; returns `StatusCode` and the id. Messages: "Saved successfully" -> `/institute`; "Email already exist"; "Unable to save". No duplicate check on the institute name: the same diocese institute can be added to a parish twice.
- Member dialog (`AddInstituteMember.jsx`): Member Type (`chmsRoleId`: roles 6 Pastor, 8, 9, 10 from the support data), Member (search picker), Role (management role), Date From, Date To, Status; all required except Date To. Picker: `POST Institution/FilterUserType {userType, searchText, pageNumber, pageSize, parishId, dioceseId}` -> `[Parish].[FilterByUserType]` (active users of the type; pastors by diocese, others by parish; `CONCAT(FirstName, LastName) LIKE '%text%'`; `OFFSET` paging ordered by id). Save: `POST Institution/SaveCouncilMemberAsync` -> `[Parish].[SaveCouncilMemberDetails]` with `@IsFromInstitute = 1`. Message "Member already assigned to this role" (-99).
- Lookups: `GET Institution/GetSupportDtaAsync?ParishId=&IsFromInstitution=` -> `[Parish].[GetInstiuteSupportData]` (active institute names of the diocese, management roles, roles 6 / 8 / 9 / 10, and for institutions the institutes of the parish). The constant `Institute.GetSupportData` is declared twice in `StroredProc.cs` (`[Diocese].[GetSupportData]` and `[Parish].[GetInstiuteSupportData]`, in two nested classes); the parish one is taken here from the procedure parameters matching the endpoint.

#### 1.I.3 Institutions (schools, hospitals and similar bodies of the parish)

- Routes `institutions` (`ViewInstitutionDetails.jsx`, feature 100, "Institutions Details"), `add-institutions`, `add-institutions/:editInstitutionId` (`AddInstitutionDetails.jsx` + `AddInstitutionMember.jsx`).
- Tables: `Parish.InstitutionDetails` (17 rows; clustered PK): `InstitutionId, InstitutionCode nvarchar(100), InstitutionName nvarchar(200), EractedDate datetime, EstablishmentDate datetime`, address and contact columns, `ParishId, InstituteId` (-> `Parish.InstituteDetails`), `isManagedByParish bit`, `Vision, Mission, Motto, IsDeleted`. `Parish.InstitutionMemberDetails` (21 rows; heap), same shape as the institute members.
- List grid: Institution Id, Institution Name, Managed By, Institute Name, Establishment Date, Mobile Number, City; Edit / Delete. `GET Institution/GetInstitutionAsync?ParishId=` -> `[Parish].[GetInstitutionDetails]`. Delete -> `DELETE Institution/DeleteInstitutionAsync` -> `[Parish].[DeleteInstitutionDetails]` (same two actions).
- Form: Institution Id (required, typed; no generation), Institution Name (required), "Is Managed by Parish" (check box), Institute Name (required when not managed by the parish, rule lines 130-132), Motto, Start Date (required), Establishment Date, Vision, Mission; contact block as for institutes; "Institution Members" grid.
- Save: `POST Institution/SaveInstitutionAsync` -> `[Parish].[SaveInstitutionDetails]`: e-mail unique in the parish (-97), code unique in the parish (-99). Messages: "Saved successfully" -> `/institutions`; "Institution Id already exists"; "Email already exist".
- Members: same dialog and procedure with `@IsFromInstitute = 0`.
- Defects (institutes and institutions):
  - `Parish.SaveCouncilMemberDetails` on **update** tests "same institute + role + member exists" without excluding the row being edited, so changing only the dates or the status of a member returns -99 "Member already assigned to this role"; the test also counts soft-deleted rows, so a removed member cannot be added again in the same role.
  - The procedure is named "CouncilMember" and the endpoint `SaveCouncilMemberAsync`, although it writes institute and institution members only.
  - `InstitutionController` has no `[Authorize]` (class header lines 12-15): all fifteen actions are anonymous, and deletes take bare ids with no parish check.
  - Institute dates are stored as `varchar(50)`; the four member tables and `Parish.InstituteDetails` are heaps without a key.
  - The four `Institution/*DioceseInstitute*` actions (diocese master of institute names) are in this parish controller but called by no file of the parish app.
  - Setting a member inactive on the member form flips `StatusId` in at most one of the membership tables (1.F.4).

---

## 2. Endpoint index

Auth column: "JWT" = `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]` on the class; "Anonymous" = `[AllowAnonymous]` on the class; "none" = no auth attribute on the class or the action (class headers read; the Diocese inventory records that `Program.cs` has no fallback policy, so no attribute means anonymous).

### 2.1 `FamiliesAndMember` (`BE\CHMS.API\Areas\Parish\FamiliesAndMember\FamiliesAndMemberController.cs`, JWT, line 29)

| Controller/Action | Verb | Called from (FE) | Procedure(s) |
|---|---|---|---|
| `FamiliesAndMember/GetFamiliesAndMemberAsync` (ParishId, userId) | GET | `redux/parishioners/action/ParishionerAction.js:31` | `[Parish].[GetParishFamilyDetails]` |
| `FamiliesAndMember/SaveFamilyDetails` (body `FamilyAndMembersDTO`) | POST | `ParishionerAction.js:10` | `[Parish].[SaveFamilyandMemberDetails]` |
| `FamiliesAndMember/GetFamilyandMemberSupportDataAsync` (ParishId) | GET | `ParishionerAction.js:53` | `[Parish].[GetFamilySupportData]` |
| `FamiliesAndMember/GetFamiliesAndMemberAsyncById` (FamilyID) | GET | `ParishionerAction.js:96` | `[Parish].[GetParishFamilyDetailsbyId]` |
| `FamiliesAndMember/DeleteFamiliesDetails` (FamilyID) | DELETE | `ParishionerAction.js:75` | `[Parish].[DeleteFamilyDetails]` |
| `FamiliesAndMember/GetMemberAsync` (ParishId, UserId) | GET | `ParishionerAction.js:118` | `[parish].[GetMemberDetails]` |
| `FamiliesAndMember/GetMemberAsyncById` (UserId) | GET | `ParishionerAction.js:204` | `[Parish].[GetMemberDetailsbyId]` |
| `FamiliesAndMember/SaveMemberDetails` (multipart `MembersDTO`) | POST | `ParishionerAction.js:138` | photo saved to web root `Attachments/Profile` (controller lines 182-206), then `[Parish].[SaveParishMemberDetails]` |
| `FamiliesAndMember/DeleteMemberDetails` (UserId) | DELETE | `ParishionerAction.js:183` | `[Parish].[DeleteMemberDetails]` |
| `FamiliesAndMember/GetMemberSupportDataAsync` (FamilyId) | GET | `ParishionerAction.js:161` | `[Parish].[GetMemberSupportData]` |
| `FamiliesAndMember/SaveFamilyHistory` (body) | POST | `ParishionerAction.js:315` | `[Parish].[SaveParishFamilyHistory]` |
| `FamiliesAndMember/GetFamilyDioceseSupportDataAsync` | GET | `ParishionerAction.js:250` | `[Parish].[GetFamilySwitchSupportData]` |
| `FamiliesAndMember/GetFamilyParishSupportDataAsync` (DioceseId) | GET | `ParishionerAction.js:271` | `[Parish].[GetFamilyParishSupportData]` |
| `FamiliesAndMember/GetFamilySubParishSupportDataAsync` (ParishId) | GET | `ParishionerAction.js:293` | `[Parish].[GetFamilySubParishSupportData]` |
| `FamiliesAndMember/GetMemberSacramentsAsyncById` (UserId) | GET | not called by the parish app (app-wide search) | `[Parish].[GetMemberSacramentsDetails]` |
| `FamiliesAndMember/ArchiveMemberDetails` (body `ArchiveUser`) | POST | `ParishionerAction.js:338` | `[Parish].[ArchiveUserDetails]` |
| `FamiliesAndMember/GetArchiveMembersAsync` (ParishId) | GET | `ParishionerAction.js:360` | `[Parish].[ArchiveUserDetails]` `@ActionId = 1` (`FamiliesAndMemberRepository.cs:338`) |
| `FamiliesAndMember/GetParishMemberTags` | GET | not called by the parish app (app-wide search) | `[Parish].[GetParishMemberTags]` |
| `FamiliesAndMember/GetParishMemberTagsbyId` (ParishId, GroupId, StateId) | GET | not called by the parish app (app-wide search) | `[Parish].[GetMemberetailsbyTags]` |
| `FamiliesAndMember/CheckMailExists` (Email, MemberId) | GET | `ParishionerAction.js:227` | `[Parish].[CheckMailExists]` |
| `FamiliesAndMember/GetImportTemplateAsync` (ParishId) | GET | `redux/parishioners/action/ImportFamilyAction.js:12` | `[parish].[GetFamily]`, `[Parish].[Import_GetSupportData]` |
| `FamiliesAndMember/ImportFamilyAndMembers` (multipart) | POST | `ImportFamilyAction.js:41` | `[Parish].[Import_DeleteExistRecords]`, bulk copy, `[Parish].[Delete_UnwantedDataForFamilyAndMembers]`, `[Parish].[Import_GetFamilyAndMemberDetails]` |
| `FamiliesAndMember/GetImportedData` (ParishId) | POST | `ImportFamilyAction.js:83` (thunk not imported by the import page) | `[Parish].[Import_GetFamilyAndMemberDetails]` |
| `FamiliesAndMember/FinalImportFamilyAndMembers` (ParishId) | GET | `ImportFamilyAction.js:103` | `[Parish].[CheckFamilyAndMemberImportedData]` / `[Parish].[Import_GetFamilyAndMemberDetails]` (to be confirmed) |
| `FamiliesAndMember/FamilyAndMembersFinalConfirmationAsync` (ParishId) | POST | `ImportFamilyAction.js:122` | `[Parish].[DataImport_FamilyAndMemberCompleteGenericImport]` |
| `FamiliesAndMember/GetFamilyHistoryDetails` (query) | GET | `ParishionerAction.js:384` | `[Parish].[ViewFamilyHistory]` |
| `FamiliesAndMember/GetUserNotesDetails` (query `UserNotes`) | GET | `ParishionerAction.js:427, 448, 469` | `[Parish].[ManageUserNotesDetails]` |
| `FamiliesAndMember/SaveUserNotesDetails` (body `UserNotes`) | POST | `ParishionerAction.js:406` | `[Parish].[ManageUserNotesDetails]` |
| `FamiliesAndMember/DeleteUserNotesDetails` (id) | DELETE | `ParishionerAction.js:491` | `[Parish].[ManageUserNotesDetails]` |

### 2.2 `ImportNewMembers` (`BE\CHMS.API\Areas\Parish\Members\ImportNewMembersController.cs`, Anonymous, line 27)

| Controller/Action | Verb | Called from | Procedure(s) |
|---|---|---|---|
| `ImportNewMembers/LoadTemplate` | GET | only `redux/member/action/MemberAction.js:30` (dead: no page imports it) | `[Parish].[GetFamilies]` (from the repository constants; controller body not read) |
| `ImportNewMembers/ImportTemplateData` | POST | only `MemberAction.js:55` (dead) | `[DataImport].[Member_InitializeGenericImport]`, `[DataImport].[InitialDelete_UnwantedData]`, `[DataImport].[new_getGenericImportPage]`, `[DataImport].[CheckFamilyImportData]` (from the repository constants; controller body not read) |
| `ImportNewMembers/CompleteImport` (ParishId) | POST | not called by the parish app | `[DataImport].[CompleteMemberGenericImport]` |

### 2.3 `SubStation` (`BE\CHMS.API\Areas\Parish\ParishProfileDetails\SubStationController.cs`, no auth attribute on the class: anonymous)

| Controller/Action | Verb | Called from | Procedure(s) |
|---|---|---|---|
| `SubStation/GetSubstationDetails` (MainParishId) | GET | `redux/chruchProfile/substationDetails/action/SubStationAction.js:8` | `[Parish].[GetSubStationDetails]` |
| `SubStation/GetSubstationDetailsbyDioceseId` (DioceseId, MainParishId) | GET | not called by the parish app (app-wide search) | `[Diocese].[GetSubStationDetailsByDioceseId]` |
| `SubStation/SaveSubstationDetails` (multipart) | POST | `SubStationAction.js:60` | `[Parish].[SaveSubStationDetails]` |
| `SubStation/DeleteSubstationDetails` (ParishId) | DELETE | `SubStationAction.js:83` | `[Parish].[DeleteSubStationDetails]` |
| `SubStation/GetSubstationDetailsById` (ParishId) | GET | `SubStationAction.js:25` | `[Parish].[GetSubStationDetailsByParishId]` |
| `SubStation/GetParishDetailsbyParishId` (ParishId) | GET | not called by the parish app (app-wide search) | `[Parish].[GetParishDetailbyParishId]` |

### 2.4 `ParishVicariate` (`BE\CHMS.API\Areas\Parish\ParishProfileDetails\ParishVicariateController.cs`, no auth attribute on the class: anonymous)

| Controller/Action | Verb | Called from | Procedure(s) |
|---|---|---|---|
| `ParishVicariate/GetParishVicariateById` (ParishId, VicariateId) | GET | `redux/chruchProfile/vicariateDetails/action/vicariateDetailsAction.js:10` | `[Parish].[GetvicariatesProfile]` |
| `ParishVicariate/GetParishProfileById` (ParishId) | GET | `redux/chruchProfile/parishDetails/action/ParishAction.jsx:11` | `[Diocese].[GetParishDetails]` `@ActionId = 5` (`ParishVicariateRepository.cs:57-61`) |
| `ParishVicariate/GetDioceseDetailsByParishId` (ParishId) | GET | `ParishAction.jsx:133` | `[Parish].[GetDioceseDetailsInChurchProfile]` |

### 2.5 `Institution` (`BE\CHMS.API\Areas\Parish\ChurchProfile\Institution\InstitutionController.cs`, no auth attribute on the class: anonymous)

| Controller/Action | Verb | Called from | Procedure(s) |
|---|---|---|---|
| `Institution/GetDioceseInstitutes` (DioceseId) | GET | not called by the parish app (app-wide search) | `[Diocese].[GetInstituteNames]` |
| `Institution/GetDioceseInstituteById` (DioceseId, InstituteId) | GET | not called by the parish app (app-wide search) | `[Diocese].[GetInstituteNames]` |
| `Institution/SaveDioceseInstituteAsync` | POST | not called by the parish app (app-wide search) | `[Diocese].[SaveInstituteName]` |
| `Institution/DeleteDioceseInstituteAsync` | DELETE | not called by the parish app (app-wide search) | `[Diocese].[DeleteInstituteName]` |
| `Institution/GetInstituteAsync` (ParishId, UserType) | GET | `redux/institutes/action/InstituteAction.js:8` | `[Parish].[GetInstituteDetails]` |
| `Institution/GetInstituteByIdAsync` (InstituteId, InstituteMemberId, ParishId) | GET | `InstituteAction.js:70` | `[Parish].[GetInstituteDetailsById]` |
| `Institution/SaveInstituteAsync` (body) | POST | `InstituteAction.js:28` | `[Parish].[SaveInstituteDetails]` |
| `Institution/DeleteInstituteAsync` (InstituteId, InstituteMemberId) | DELETE | `InstituteAction.js:94` | `[Parish].[DeleteInstituteDetails]` |
| `Institution/GetInstitutionAsync` (ParishId) | GET | `redux/institutes/action/InstitutionAction.js:9` | `[Parish].[GetInstitutionDetails]` |
| `Institution/GetInstitutionByIdAsync` (InstitutionId, InstitutionMemberId) | GET | `InstitutionAction.js:77` | `[Parish].[GetInstitutionDetailsById]` |
| `Institution/SaveInstitutionAsync` (body) | POST | `InstitutionAction.js:32` | `[Parish].[SaveInstitutionDetails]` |
| `Institution/SaveCouncilMemberAsync` (body) | POST | `InstituteAction.js:48`, `InstitutionAction.js:52` | `[Parish].[SaveCouncilMemberDetails]` |
| `Institution/DeleteInstitutionAsync` (InstitutionId, InstitutionMemberId) | DELETE | `InstitutionAction.js:104` | `[Parish].[DeleteInstitutionDetails]` |
| `Institution/GetSupportDtaAsync` (ParishId, IsFromInstitution) | GET | `InstituteAction.js:118` | `[Parish].[GetInstiuteSupportData]` (constant declared twice, see 1.I.2) |
| `Institution/FilterUserType` (body `FilterDTO`) | POST | `InstituteAction.js:138` | `[Parish].[FilterByUserType]` |

### 2.6 Diocese-area and other controllers the area's pages call

| Controller/Action | Verb | Auth | Called from | Procedure(s) |
|---|---|---|---|---|
| `Parish/GetParishProfile` (ParishId, UserId, RoleId) | GET | Anonymous (`ParishController.cs:26`) | `ParishAction.jsx:33` | `[dbo].[GetParishProfileById]` (`ParishRepository.cs:86-99`) |
| `Parish/SaveParishDetails` (multipart) | POST | Anonymous | `ParishAction.jsx:55` | `[Diocese].[SaveParishDetails]` |
| `Parish/GetParsihSupportData` (DioceseID, ParishId, isNewParish) | GET | Anonymous | `ParishAction.jsx:75`, `SubStationAction.js:43`, `PriestAction.js:77` | `[Diocese].[GetParishSupportDetails]` |
| `Parish/GetDioceseDetailsbyId` (DioceseID) | GET | Anonymous | `ParishAction.jsx:94` (thunk `GetDefaultDetailsById`; no page of this area imports it) | `[Diocese].[GetParishSupportDetails]` ActionId 2 (`ParishRepository.cs:328-339`) |
| `Parish/GetParishDetailbyId` (ParishId) | GET | Anonymous | `ParishAction.jsx:113` | `[Diocese].[GetParishDetails]` `@ActionId = 2` (`ParishRepository.cs:235-253`) |
| `Parish/GetPriestHistoryDetails` (query) | GET | Anonymous | `ParishAction.jsx:155` | `[Parish].[PastorHistory]` |
| `Priest/GetPriestDetailsAsync` | GET | Anonymous (`PriestController.cs:17`) | `redux/institutes/action/PriestAction.js:13, 93` | `[Diocese].[GetPriestProfile]` |
| `Priest/GetProgramDataAsync` | GET | Anonymous | `PriestAction.js:28` | `[Diocese].[GetProgram]` |
| `Priest/GetSubParishDataAsync` | GET | Anonymous | `PriestAction.js:45` | `[Diocese].[GetSubParish]` |
| `Priest/GetPriestSupportDataAsync` | GET | Anonymous | `PriestAction.js:61` | `[Diocese].[GetPriestSupportData]` |
| `Priest/SavePriestAsync` (multipart) | POST | Anonymous | `PriestAction.js:123` | `[Diocese].[SavePriestDetails]` |
| `Priest/DeletePriestProfile` | DELETE | Anonymous | `PriestAction.js:144` | `[Diocese].[DeletePriestProfile]` |
| (`Vicariate/SupportData` at `PriestAction.js:74` is a thunk type name, not an endpoint; the call behind it is `Parish/GetParsihSupportData`) | - | - | - | - |
| `StaffDetails/GetUserImportedData` (DioceseId) | GET | JWT (`StaffDetailsController.cs:28`) | `ImportFamilyAction.js:64` (thunk `GetUserImportedData`; not imported by `FamilyMembersImport.jsx`) | `[Diocese].[DataImport_Usernew_getGenericImportPage]` (to be confirmed) |
| `Settings/GetSettingsbyIdAsync` (DioceseId) | GET | Anonymous (`SettingsController.cs:21`) | `redux/importsettings/action/ImportSettingsAction.js:10` | `[Diocese].[GetDioceseSettingDetails]` |
| `Settings/SaveSettingsAsync` (multipart) | POST | Anonymous | `ImportSettingsAction.js:27` | `[Diocese].[SaveDioceseSettingDetails]` |
| `UserProfile/GetUserProfileAsync` (body) | POST | JWT (`UserProfileController.cs:29`) | `redux/userManagement/staffProfile/action/StaffProfileAction.jsx:10` | `[Parish].[GetUserProfileDetails]` |
| `UserProfile/DeleteUserProfileAsync` (userId) | DELETE | JWT | `StaffProfileAction.jsx:30` | `[Parish].[DeleteUserProfileDetails]` |
| `UserProfile/GetUserProfileByIdAsync` (userId, ParishId) | GET | JWT | `StaffProfileAction.jsx:58` | `[Parish].[GetUserProfileDetailsById]` |
| `UserProfile/SaveUserProfileAsync` (multipart) | POST | JWT | `StaffProfileAction.jsx:80` | `[Parish].[SaveUserProfileDetails]` |
| `UserProfile/GetStaffTemplateAsync` (ParishId) | GET | JWT | `StaffProfileAction.jsx:117` | `[parish].[GetFamily]` (code flag); workbook from the web root |
| `UserProfile/ImportStaffDataAsync` (file, ParishId) | POST | JWT | `StaffProfileAction.jsx:149` | `[Parish].[DataImport_UserInitializeGenericImport]`, `[Parish].[DataImport_UserInitialDelete_UnwantedData]`, `[Parish].[DataImport_Usernew_getGenericImportPage]` |
| `UserProfile/GetStaffImportedData` (ParishId) | GET | JWT | `StaffProfileAction.jsx:175` | `[Parish].[DataImport_Usernew_getGenericImportPage]` |
| `UserProfile/GetStaffFinalDataAsync` (ParishId) | GET | JWT | `StaffProfileAction.jsx:197` | `[Parish].[DataImport_UserFinalData]` |
| `UserProfile/StaffFinalConfirmationAsync` (ParishId) | POST | JWT | `StaffProfileAction.jsx:218` | `[Parish].[DataImport_UserCompleteGenericImport]` |
| `UserProfile/GetImportStepAsync` (query) | GET | JWT | `ImportSettingsAction.js:47` | `[dbo].[FetchImportStep]` |
| `UserProfile/SaveReligiousPeopleAsync` | POST | JWT | not called by the parish app (app-wide search) | `[Parish].[SaveReligiousPeople]` (**the procedure does not exist in the database**) |
| `BulkUpdate/BulkUpdateSupportDataAsync` (ParishId) | GET | none (anonymous) | `redux/Administration/bulkUpdate/action/BulkUpdateAction.js:9` | `[Parish].[BulkUpdateSupportData]` |
| `BulkUpdate/BulkUpdateAsync` (body `FamiliesDTO`) | POST | none (anonymous) | `BulkUpdateAction.js:30` | `[Parish].[BulkUpdate]` |
| `ParishSetting/GetParishSettingsbyIdAsync` | GET | Anonymous (`ParishSettingController`, `[AllowAnonymous]`) | `redux/Administration/ParishSettings/action/settingsAction.js:10` | `[Parish].[GetParishSettingDetails]` |
| `Common/GetStateDetailsById`, `Common/GetCountryDetails`, `Common/GetMissionParishByparishId`, `Common/GetCommunitiesById` | GET | none (`CommonController` has no auth attribute) | `redux/common/supportData/action/CommonSupportDataAction.jsx:9, 48, 68, 89` | not analysed here (shared lookups, another area) |
| `Registration/GetRegistrationData` | GET | none (`RegistrationController` has no auth attribute) | `redux/auth/action/OnlineRegistrationAction.js:9` (used by `AddFamilyMembers`, `AddMemberDetails`) | not analysed here (online registration area) |
| `UserManagement/GetMembersDetails` | GET | none (anonymous) | only dead `MemberAction.js:10` | `[parish].[GetMemberDetails]` |

Diocese-area actions the parish app does not call (from the literal search of this area's files): `Parish/GetParishDetails`, `Parish/GetParishDetailsbyDioceseId`, `Parish/DeleteParishDetailbyId`, the six `Parish/*Import*` and template actions, `Priest/PromoteReligiousbrotherASpastorbyId`, `Priest/GetPriestListAsync`, `Priest/TransferPriestAsync`, every `StaffDetails/*` except `GetUserImportedData`, every `Vicariates/*` action, every `Diocese/*` action, `NonOrdainedMember/GetReligiousBrothersAsync`, `Settings/SaveDioceseLogoAsync`, `Settings/SaveDigitalSignatureAsync`. An app-wide search of `FE` for each of these names returned no file (the only `UserManagement/` hits are the dead `redux/member/action/MemberAction.js` and `redux/sample/action/SampleAction.jsx`).

---

## 3. Database object index

Sources: `sys.sql_expression_dependencies` of the procedures of section 2, `sys.partitions` (rows), `sys.indexes`, `sys.foreign_keys`, `sys.triggers` of DB, and the object list of the new database `optionccom_parish` (tables `dbo.Country, dbo.Diocese, dbo.Parish, dbo.ParishClergy, dbo.Role, dbo.State, dbo.UserDetails, dbo.UserRole, dbo.Vicariate, Diocese.CodeCounter, Diocese.DioceseSetting, Diocese.ModuleFeature, Diocese.ModuleRight`; procedures `Diocese.usp_Parish_Manage, Diocese.usp_MissionParish_Manage, Diocese.usp_Vicariate_Manage, Diocese.usp_Diocese_GetProfile, Diocese.usp_Diocese_UpdateProfile, Diocese.usp_Diocese_GetOptions, dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches, dbo.fn_PasswordDecrypt` and the authentication ones). No foreign key exists on any legacy table of this area (query on `sys.foreign_keys` returned no row).

### 3.1 Tables

| Object | Rows | Used for | Keys / indexes | Classification |
|---|---|---|---|---|
| `dbo.UserDetails` | 713 | every person (members role 10, staff 7 / 1, religious 8 / 9, priests) | clustered PK; 4 triggers | **Reuse** `dbo.UserDetails` of the new database (Id, DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, Gender, audit) for the login identity; **Migrate** the member profile columns (codes, DOB, prefix, ethnicity, blood group, contact e-mail, addresses, photo, sign-in flag) into a new `Parish.Member` row keyed to it |
| `dbo.UserRoleXref` | 685 | user x role | clustered PK | **Reuse** `dbo.UserRole` |
| `dbo.Roles` | 21 | roles | not queried | **Reuse** `dbo.Role` (check that 7, 8, 9, 10 are seeded; no role 35) |
| `dbo.ParishDetails` | 67 (23 mission parishes) | parishes and mission parishes; code formats and `ISMANUAL` | clustered PK | **Reuse** `dbo.Parish` (has `MainParishId`); the `FC*` flags, code formats and registration flags are parish settings of another area |
| `dbo.Diocese` | 12 | diocese profile | not queried | **Reuse** `dbo.Diocese` |
| `Diocese.Vicariate` | 15 | vicariate profile | not queried | **Reuse** `dbo.Vicariate` |
| `Diocese.DioceseSetting` | 12 | prefixes, `ISMANUAL` | not queried | **Reuse** `Diocese.DioceseSetting` / `Diocese.CodeCounter` |
| `dbo.Countries`, `dbo.States_Full` | 233, 69 | lookups | not queried | **Reuse** `dbo.Country`, `dbo.State` |
| `dbo.Prefixes`, `dbo.BloodGroups`, `dbo.Ethnicity` | 23, 8, 27 | lookups of the member and staff forms | not queried | **Migrate** as shared lookups in `dbo` (re-seed with the legacy ids) |
| `Parish.FamilyRelationshipTypes` | 10 | relationship to the head | not queried | **Migrate** (`Parish.RelationshipType`, seed 1 to 10) |
| `Parish.Families` | 196 | family / household | clustered PK only | **Migrate** + **Optimize** (`Parish.Family`: drop the never-written columns, unique `(ParishId, Code)`, FK to parish, head, mission parish) |
| `Parish.FamilyUsers` | 522 | family x member, relationship | **heap, no key** | **Merge** into the member row (one family per member: `FamilyId`, `RelationshipTypeId`) |
| `dbo.FamilyHistory` | 199 | family transfer history with a snapshot | clustered PK | **Migrate** + **Optimize** (`Parish.FamilyTransfer`: from / to parish, dates, feedback; drop the 37 snapshot columns) |
| `dbo.UserNotesDetails` | 408 | notes on a member or staff | **heap** | **Migrate** (`Parish.MemberNote` with a key) |
| `dbo.MemberSacramentsDetails` | 603 | free-text sacrament summary per member | clustered PK | **Migrate** or **Merge** with the sacrament registers: owner decision (section 6) |
| `Parish.InstituteDetails`, `Parish.InstituteMemberDetails` | 14, 14 | institutes of a parish and their office bearers | heaps | **Migrate** + **Optimize** (keys, real dates) |
| `Parish.InstitutionDetails`, `Parish.InstitutionMemberDetails` | 17, 21 | institutions of a parish and their office bearers | PK / heap | **Migrate**; the two member tables can **Merge** into one |
| `Diocese.InstituteNames` | 21 | diocese master of institute names | not queried | **Migrate** with the Diocese service (ministries phase) or Reuse when it exists by then |
| `dbo.ManagementRoles` | 9 | office-bearer roles | not queried | **Migrate** as a lookup (shared with councils and groups) |
| `Parish.AssociatePastorsXrefId`, `Parish.AdministrativePastorsXrefId`, `Parish.DeaconsXrefId` | 5, 6, 0 | clergy of a parish | not queried | **Reuse** `dbo.ParishClergy` |
| `Diocese.PriestHistoryDetailsXref`, `Diocese.PriestHistoryAssignmentXrefId`, `dbo.Assignments` | 45, 0, 0 | pastor history ("Our Pastors") | not queried | **Migrate** with the priest module of the Diocese service; the parish page only reads |
| `Diocese.EducationDetails`, `Diocese.PriestFormationDetailsXrefId`, `Diocese.PriestHolyOrderDetailsXrefId`, `dbo.Program`, `dbo.StudyLevel`, `dbo.FormationStage`, `dbo.UserPosition`, `dbo.Ministers` | 4, 5, 0, 28, 15, 14, 7, 0 | religious / seminarian profile | not queried | belong to the Diocese members phase (Diocese inventory B); **Reuse** what that phase creates |
| `Parish.BannerImages`, `Diocese.BannerImages`, `Diocese.BishopMessages`, `Diocese.Announcements`, `dbo.AnnouncementsXref`, `dbo.Activties` | 35, 7, 3, 39, 58, 66 | read by the profile procedures | not queried | other areas' tables (read only here) |
| `dbo.BaptismDetails`, `Parish.HolyEucharistDetails`, `Parish.ConfirmationDetails` | 48, 28, 9 | "referred" flags of the lists; eucharist family link | not queried | sacraments area |
| `dbo.Communities`, `dbo.CommunityMembers`, `Parish.BasicEcclesialCommunity`, `dbo.Commission`, `dbo.Commissioners`, `Parish.AssociateGroup`, `Parish.AssociateGroupMember`, `Parish.CouncilDetails`, `Parish.CouncilMemberDetails` | 29, 38, 15, 24, 30, 36, 81, 36, 65 | counters, "referred" flags, member deactivation, BEC lookup | not queried | ministries area |
| `dbo.ImportSettings` | 150 | import wizard step per parish and type (1 staff, 2 families) | not queried | **Replace** (step kept in the import batch row) |
| `dbo.TempImportFamilyDetails`, `dbo.TempImportMembersDetails` | 0, 0 | staging of the family and member import (all `varchar`, `HasError`, `ErrorDescription`) | not queried | **Replace** (`Parish.FamilyImport*` staging keyed by a batch id and the parish) |
| `Parish.DataImport_User` | 0 | staging of the staff import | not queried | **Replace** (same staging design) |
| `Diocese.DataImport_User` | 0 | diocese staff import staging (endpoint `StaffDetails/GetUserImportedData`, not used by a page here) | not queried | Not Required for this area |
| `DataImport.FamilyGroup`, `DataImport.Members`, `DataImport.ExistingFamily` | 0, 0, 0 | old `ImportNewMembers` import | not queried | **Not Required** (dead) |
| `dbo.Organizations` | 26 | EDV organisation row updated by the parish save | not queried | **Not Required** (deferred integration) |
| `Parish.ModuleRights`, `Parish.DashboardSettings` | 18664, 17 | referenced by `Diocese.SaveParishDetails` / profile procedures | not queried | other areas (rights, dashboard) |
| `dbo.UserEmails`, `dbo.UserPhones` | not queried | alert-system contact rows written by `dbo.UpdateUserEmail` / `dbo.UpdateUserPhones` | not queried | alerts area; **Not Required** until alerts are migrated |

### 3.2 Procedures

All exist in DB unless stated. P = called by a page of this area; D = dead for the parish app.

| Object | Used for | Classification |
|---|---|---|
| `Parish.GetDioceseDetailsInChurchProfile` (P) | diocese card for a parish user | **Reuse** `Diocese.usp_Diocese_GetProfile` or **Replace** by a read-only `Parish.usp_ChurchProfile_Get` action; counters fixed |
| `Parish.GetvicariatesProfile` (P) | vicariate card | **Replace** (read action over `dbo.Vicariate`; `Diocese.usp_Vicariate_Manage` get-by-id is the equivalent) |
| `dbo.GetParishProfileById` (P) | parish profile dashboard (nested XML) | **Replace** + **Optimize** (plain result sets, no XML, no scalar function per counter) |
| `dbo.GetParishProfile` (D) | older one-parameter version | **Remove** |
| `Diocese.GetParishDetails` ActionId 2 and 5 (P), `Diocese.GetParishSupportDetails` (P), `Diocese.SaveParishDetails` `@IsFromParish = 1` (P) | parish edit by the parish | **Reuse** `Diocese.usp_Parish_Manage` for the shared table; add a parish-scoped update action (`Parish.usp_ParishProfile_Manage`) limited to the profile columns |
| `Parish.GetSubStationDetails`, `Parish.GetSubStationDetailsByParishId`, `Parish.SaveSubStationDetails`, `Parish.DeleteSubStationDetails` (P) | mission parishes | **Reuse** `Diocese.usp_MissionParish_Manage` (check that it accepts the parish scope) else **Merge** into one `Parish.usp_MissionParish_Manage` |
| `Diocese.GetSubStationDetailsByDioceseId`, `Parish.GetParishDetailbyParishId` (D) | not called | **Not Required** |
| `Parish.PastorHistory` (P) | "Our Pastors" | **Replace** (SARGable date range) once the priest history exists in the new database |
| `Parish.GetParishFamilyDetails`, `Parish.GetParishFamilyDetailsbyId`, `Parish.SaveFamilyandMemberDetails`, `Parish.DeleteFamilyDetails`, `Parish.GetFamilySupportData`, `Parish.GetMemberSupportData` (P) | families | **Merge** into `Parish.usp_Family_Manage` (table-valued member input instead of the separator strings and the loop) + `Parish.usp_Family_GetOptions` |
| `Parish.SaveParishFamilyHistory`, `Parish.ViewFamilyHistory`, `Parish.GetFamilySwitchSupportData`, `Parish.GetFamilyParishSupportData`, `Parish.GetFamilySubParishSupportData` (P) | family transfer and history | **Merge** into `Parish.usp_FamilyTransfer_Manage` (transaction; rule for cross-parish moves: section 6) |
| `Parish.GetMemberDetails`, `Parish.GetMemberDetailsbyId`, `Parish.SaveParishMemberDetails`, `Parish.DeleteMemberDetails`, `Parish.CheckMailExists` (P) | members | **Merge** into `Parish.usp_Member_Manage` (one branch instead of two; no password in any result) |
| `Parish.ArchiveUserDetails` (P) | archive, unarchive, archived list | **Replace** (explicit archive / restore actions with a parish check; an `IsArchived` flag instead of `IsDeleted = 2`) |
| `Parish.ManageUserNotesDetails` (P) | notes | **Migrate** (`Parish.usp_MemberNote_Manage`) |
| `Parish.GetMemberSacramentsDetails`, `Parish.GetParishMemberTags`, `Parish.GetMemberetailsbyTags` (D) | not called | **Not Required** |
| `Parish.BulkUpdate`, `Parish.BulkUpdateSupportData` (P) | bulk editor | **Replace** (`Parish.usp_Family_BulkUpdate`, table-valued ids, mailing address bug not reproduced) |
| `Parish.GetFamily`, `Parish.Import_GetSupportData`, `Parish.Import_DeleteExistRecords`, `Parish.Delete_UnwantedDataForFamilyAndMembers`, `Parish.Import_Member_EmailDuplicateValidation`, `Parish.Import_Family_EmailDuplicateValidation`, `Parish.Import_GetFamilyAndMemberDetails`, `Parish.CheckFamilyAndMemberImportedData`, `Parish.DataImport_FamilyAndMemberCompleteGenericImport` (P) | family and member import | **Replace** (`Parish.usp_FamilyImport_Validate` / `_Get` / `_Commit`: set-based, batch-scoped, one transaction; Excel through BSoft.XlsxForge) |
| `Parish.GetUserProfileDetails`, `Parish.GetUserProfileDetailsById`, `Parish.SaveUserProfileDetails`, `Parish.DeleteUserProfileDetails` (P) | staff | **Merge** into `Parish.usp_Staff_Manage` |
| `Parish.DataImport_UserInitializeGenericImport`, `Parish.DataImport_UserInitialDelete_UnwantedData`, `Parish.DataImport_User_ValidateEmailDuplication`, `Parish.DataImport_Usernew_getGenericImportPage`, `Parish.DataImport_UserFinalData`, `Parish.DataImport_UserCompleteGenericImport`, `Parish.DataImport_UserFinalDataMigrate`, `Parish.DataImport_CheckUserImportData`, `dbo.FetchImportStep` (P) | staff import | **Replace** (`Parish.usp_StaffImport_*`, same design as the family import) |
| `Parish.SaveReligiousPeople` | constant only | **missing in DB**; endpoint `UserProfile/SaveReligiousPeopleAsync` cannot work: **Remove** |
| `Parish.GetInstituteDetails`, `Parish.GetInstituteDetailsById`, `Parish.SaveInstituteDetails`, `Parish.DeleteInstituteDetails` (P) | institutes | **Merge** into `Parish.usp_Institute_Manage` |
| `Parish.GetInstitutionDetails`, `Parish.GetInstitutionDetailsById`, `Parish.SaveInstitutionDetails`, `Parish.DeleteInstitutionDetails` (P) | institutions | **Merge** into `Parish.usp_Institution_Manage` |
| `Parish.SaveCouncilMemberDetails`, `Parish.FilterByUserType`, `Parish.GetInstiuteSupportData` (P) | institute / institution members, member picker, lookups | **Replace** (`Parish.usp_InstituteMember_Manage`, picker paged with prefix search) |
| `Diocese.GetInstituteNames`, `Diocese.SaveInstituteName`, `Diocese.DeleteInstituteName`, `Diocese.GetSupportData` (D) | diocese institute master through the parish controller | **Not Required** here (Diocese service) |
| `Diocese.GetPriestProfile`, `Diocese.GetPriestSupportData`, `Diocese.GetProgram`, `Diocese.GetSubParish`, `Diocese.SavePriestDetails`, `Diocese.DeletePriestProfile`, `Diocese.PastorHistoryUpdate` (P) | religious women / men / seminarians | **Reuse** what the Diocese members phase builds (Diocese inventory B); the parish app needs parish-scoped actions |
| `Diocese.GetDioceseSettingDetails`, `Diocese.SaveDioceseSettingDetails` (P, import pages) | diocese settings read by the import pages | **Reuse** the Diocese settings procedure; the save is not needed from these pages |
| `Parish.GetParishSettingDetails` (P) | `isManual` flag for the code fields | parish settings area |
| `DataImport.CheckFamilyImportData`, `DataImport.CompleteMemberGenericImport`, `DataImport.InitialDelete_UnwantedData`, `DataImport.Member_InitializeGenericImport`, `DataImport.new_getGenericImportPage`, `DataImport.DeleteInvalidFamilyName`, `DataImport.ValidateEmailUsernameDuplication`, `Parish.import_addNewUsersFromFile`, `Parish.GetFamilies` (D) | old `ImportNewMembers` import | **Not Required** |
| `dbo.GetUserPrefix`, `dbo.system_PopString`, `dbo.UpdateUserEmail`, `dbo.UpdateUserPhones` | helpers | `GetUserPrefix`: Merge into the options procedure; `system_PopString`: **Remove**; the two alert helpers: Not Required until alerts are migrated |

### 3.3 Functions and triggers

| Object | Type | Used for | Classification |
|---|---|---|---|
| `dbo.EncryptUserPassword`, `dbo.DecryptUserPassword` | scalar | reversible password | **Reuse** `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt` (owner decision 2026-11-10); no password in list or edit results |
| `dbo.SplitString`, `dbo.SP_StringSplit` | table-valued | CSV parameters | **Remove** (table types) |
| `dbo.GetparishCountDirectories` | scalar | counters of the parish profile | **Remove** (set-based counts) |
| `dbo.fnFormatPhoneNumber`, `dbo.FORMATDATETIME`, `dbo.GetAbbreviation`, `dbo.GetExperience`, `dbo.IsUserPresident`, `dbo.RemoveNonNumericCharacters` | scalar | formatting in the profile, priest and import procedures | **Remove** (formatting in the API or UI) |
| `EDVUserInsert`, `EDVUserUpdate`, `SSOUserInsert`, `SSOUserUpdate` (disabled) | triggers on `dbo.UserDetails` | cross-database sync | **Not Required** (deferred integration, not reproduced) |

---

## 4. Shared dependencies

- **Authentication and current user:** the new pages need the signed-in user, parish, diocese and role from the token (`UserContextData`), replacing every `ParishId` / `UserId` / `LoginUserId` / `RoleId` parameter.
- **Menu and rights:** `Parish.ModuleFeatures` / `Parish.ModuleRights` (features 4 to 7, 30 to 38, 86, 100, 101, 105) and `UserRights` endpoints (administration area).
- **Shared master tables (Diocese portal):** `dbo.UserDetails`, `dbo.UserRoleXref`, `dbo.Roles`, `dbo.ParishDetails`, `dbo.Diocese`, `Diocese.Vicariate`, `Diocese.DioceseSetting`, `Diocese.InstituteNames`, priest history and clergy cross-reference tables. The parish app writes to all of them except `dbo.Diocese` and `Diocese.Vicariate`.
- **Diocese-area endpoints used:** `Parish/*` (6 actions), `Priest/*` (6 actions), `Settings/GetSettingsbyIdAsync` and `SaveSettingsAsync` (import settings thunks), `StaffDetails/GetUserImportedData` (thunk only).
- **Lookups:** `Common/GetCountryDetails`, `Common/GetStateDetailsById`, `Common/GetMissionParishByparishId`, `Common/GetCommunitiesById`; `dbo.Prefixes`, `dbo.BloodGroups`, `dbo.Ethnicity`, `dbo.StudyLevel`, `dbo.Program`, occupations (from `Registration/GetRegistrationData`), `dbo.ManagementRoles`, `Parish.BasicEcclesialCommunity`.
- **Parish settings** (`ParishSetting/GetParishSettingsbyIdAsync`): `isManual` and the three code formats decide whether the Id fields are typed.
- **Online registration** (`Registration/*`): the member forms reuse its lookup endpoint; self-registered families land in the same tables.
- **Files:** a per-service document folder (`ApplicationFilePath:Doc_BasePath`) for photos, logos and uploaded workbooks; nothing under a public web root.
- **Excel:** templates and uploads through BSoft.XlsxForge (project rule), replacing GemBox and the ACE OLE DB provider.
- **Other areas' tables read here:** sacrament registers (`dbo.BaptismDetails`, `Parish.HolyEucharistDetails`, `Parish.ConfirmationDetails`), ministries (councils, groups, communities, commissions, BEC), announcements, activities, banner images, bishop messages.
- **Other areas that depend on this one:** every module that picks a member or a family (sacraments, ministries, donations, reports, certificates) reads `Parish.Families`, `Parish.FamilyUsers` and role-10 `dbo.UserDetails` rows.
- **Integrations (deferred):** EDV / SSO triggers on `dbo.UserDetails`, `dbo.Organizations` update, alert-system e-mail and phone rows.

---

## 5. Proposed mapping rows

Format of `Doc\Migration\DiocesePortal\MAPPING.md`. New names in *italics* are proposals. "Permission" is the legacy FeatureID.

| # | Old page (route) | Old API | Old DB | New page (route) | New API | New DB | Permission | Functional | Build | Test | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| x.1 | Diocese details `diocese-details` (read only) | `ParishVicariate/GetDioceseDetailsByParishId` | `[Parish].[GetDioceseDetailsInChurchProfile]` | *Diocese Details `/church-profile/diocese`* | *`ChurchProfile/GetDiocese`* | *`Parish.usp_ChurchProfile_Get`* (1) over `dbo.Diocese` | 31 Diocese | Analyzed | - | - | Counters fixed (member, council, group counts are wrong in the legacy) |
| x.2 | Vicariate details `vicariate-details` (read only) | `ParishVicariate/GetParishVicariateById` | `[Parish].[GetvicariatesProfile]` | *Vicariate Details `/church-profile/vicariate`* | *`ChurchProfile/GetVicariate`* | *`Parish.usp_ChurchProfile_Get`* (2) over `dbo.Vicariate` | 32 Vicariate | Analyzed | - | - | Empty state when the parish has no vicariate |
| x.3 | Parish details `parish-details`, `parish-profile` | `Parish/GetParishProfile`, `ParishVicariate/GetParishProfileById`, `SubStation/GetSubstationDetails` | `[dbo].[GetParishProfileById]`, `[Diocese].[GetParishDetails]` (5), `[Parish].[GetSubStationDetails]` | *Parish Details `/church-profile/parish`* | *`ParishProfile/GetProfile`* | *`Parish.usp_ParishProfile_Get`* over `dbo.Parish`, `dbo.ParishClergy` | 33 Parish | Analyzed | - | - | The two legacy pages merge; ministry and institute blocks appear as their modules are migrated |
| x.4 | Edit parish profile `edit-parish-profile/:parishId/:dioceseId` | `Parish/GetParishDetailbyId`, `Parish/GetParsihSupportData`, `Parish/SaveParishDetails` | `[Diocese].[GetParishDetails]` (2), `[Diocese].[GetParishSupportDetails]`, `[Diocese].[SaveParishDetails]` (`@IsFromParish = 1`) | *Edit Parish Profile `/church-profile/parish/edit`* | *`ParishProfile/GetById`*, *`ParishProfile/GetOptions`*, *`ParishProfile/Update`* | *`Parish.usp_ParishProfile_Manage`* over `dbo.Parish`, `dbo.ParishClergy` | 33 | Analyzed | - | - | Parish from the token; diocese and code not editable; settings flags not sent; no admin password in the result |
| x.5 | Mission parishes `sub-parish-details`, `view-substation-profile` | `SubStation/GetSubstationDetails`, `SubStation/DeleteSubstationDetails` | `[Parish].[GetSubStationDetails]`, `[Parish].[DeleteSubStationDetails]` | *Mission Parishes `/church-profile/mission-parishes`* | *`MissionParish/GetList`*, *`MissionParish/Delete`* | `Diocese.usp_MissionParish_Manage` (reuse) or *`Parish.usp_MissionParish_Manage`* over `dbo.Parish` | 34 Mission Parishes | Analyzed | - | - | Server paging; delete blocked when families or users are attached |
| x.6 | Add / edit mission parish `add-substation-profile`, `add-sub-station`, `sub-station/...` | `SubStation/GetSubstationDetailsById`, `Parish/GetParsihSupportData`, `SubStation/SaveSubstationDetails` | `[Parish].[GetSubStationDetailsByParishId]`, `[Diocese].[GetParishSupportDetails]`, `[Parish].[SaveSubStationDetails]` | *Mission Parish Details `/church-profile/mission-parishes/details`* | *`MissionParish/GetById`*, *`MissionParish/Save`* | same procedure | 34 | Analyzed | - | - | Code from `Diocese.CodeCounter`; duplicate code among live rows; five legacy routes become one |
| x.7 | Our pastors `view-our-pastors` | `Parish/GetPriestHistoryDetails` | `[Parish].[PastorHistory]` | *Our Pastors `/church-profile/our-pastors`* | *`ParishProfile/GetPastorHistory`* | *`Parish.usp_PastorHistory_Get`* | 101 Our Pastors | Analyzed | - | - | Depends on the priest history of the Diocese members phase |
| x.8 | Ordained priests (menu 35, `priests`, no route) | - | - | - | - | - | 35 Ordained Priests | Analyzed | - | - | Menu row without a page: drop the menu row or map it to the pastor report (owner question) |
| x.9 | Families list `families` | `FamiliesAndMember/GetFamiliesAndMemberAsync`, `DeleteFamiliesDetails` | `[Parish].[GetParishFamilyDetails]`, `[Parish].[DeleteFamilyDetails]` | *Families `/people/families`* | *`Family/GetList`*, *`Family/Delete`* | *`Parish.usp_Family_Manage`* (3, 5) | 5 Families | Analyzed | - | - | Server paging; member role sees own family from the token |
| x.10 | Add / edit family `add-family-details[/:familyId]`, `add-family-members[/:memberId]` | `GetFamiliesAndMemberAsyncById`, `GetFamilyandMemberSupportDataAsync`, `SaveFamilyDetails`, `CheckMailExists` | `[Parish].[GetParishFamilyDetailsbyId]`, `[Parish].[GetFamilySupportData]`, `[Parish].[SaveFamilyandMemberDetails]`, `[Parish].[CheckMailExists]` | *Family Details `/people/families/details`* | *`Family/GetById`*, *`Family/GetOptions`*, *`Family/Save`* | *`Parish.usp_Family_Manage`* (1, 2, 4), *`Parish.usp_Family_GetOptions`* | 5 | Analyzed | - | - | Members as a table-valued input in one transaction; codes from a counter; member addresses not overwritten silently |
| x.11 | Family transfer (dialog on the family form) | `GetFamilyDioceseSupportDataAsync`, `GetFamilyParishSupportDataAsync`, `GetFamilySubParishSupportDataAsync`, `SaveFamilyHistory` | `[Parish].[GetFamilySwitchSupportData]`, `[Parish].[GetFamilyParishSupportData]`, `[Parish].[GetFamilySubParishSupportData]`, `[Parish].[SaveParishFamilyHistory]` | *Transfer Family (dialog)* | *`FamilyTransfer/GetOptions`*, *`FamilyTransfer/Save`* | *`Parish.usp_FamilyTransfer_Manage`* | 5 | Analyzed | - | - | Cross-parish and cross-diocese move: owner decision (section 6) |
| x.12 | Family history `family-history-details/:familyId` | `GetFamilyHistoryDetails` | `[Parish].[ViewFamilyHistory]` | *Family History `/people/families/history`* | *`FamilyTransfer/GetList`* | *`Parish.usp_FamilyTransfer_Manage`* (5) | 5 | Analyzed | - | - | |
| x.13 | Families bulk edit `families-bulk-edit` | `BulkUpdate/BulkUpdateSupportDataAsync`, `BulkUpdate/BulkUpdateAsync`, `GetFamiliesAndMemberAsyncById` | `[Parish].[BulkUpdateSupportData]`, `[Parish].[BulkUpdate]` | *Families Bulk Edit `/people/families/bulk-edit`* | *`Family/GetBulkOptions`*, *`Family/BulkUpdate`* | *`Parish.usp_Family_BulkUpdate`* | 5 | Analyzed | - | - | Mailing-address wipe not reproduced; status change handles member access both ways |
| x.14 | Import families and members `import-family-members` | `GetImportTemplateAsync`, `ImportFamilyAndMembers`, `GetImportedData`, `FinalImportFamilyAndMembers`, `FamilyAndMembersFinalConfirmationAsync`, `UserProfile/GetImportStepAsync`, `Settings/GetSettingsbyIdAsync` | `[parish].[GetFamily]`, `[Parish].[Import_GetSupportData]`, `[Parish].[Import_DeleteExistRecords]`, `[Parish].[Delete_UnwantedDataForFamilyAndMembers]`, `[Parish].[Import_GetFamilyAndMemberDetails]`, `[Parish].[CheckFamilyAndMemberImportedData]`, `[Parish].[DataImport_FamilyAndMemberCompleteGenericImport]`, `[dbo].[FetchImportStep]` | *Import Families `/people/families/import`* | *`FamilyImport/GetTemplate`*, *`FamilyImport/Upload`*, *`FamilyImport/GetStaged`*, *`FamilyImport/Confirm`* | *`Parish.usp_FamilyImport_Validate`*, *`_Get`*, *`_Commit`*; staging *`Parish.FamilyImportBatch`*, *`Parish.FamilyImportFamily`*, *`Parish.FamilyImportMember`* | 5 | Analyzed | - | - | Batch-scoped staging; one transaction; passwords not shown; BSoft.XlsxForge |
| x.15 | Members list `members` | `GetMemberAsync`, `DeleteMemberDetails`, `ArchiveMemberDetails` | `[parish].[GetMemberDetails]`, `[Parish].[DeleteMemberDetails]`, `[Parish].[ArchiveUserDetails]` (0) | *Members `/people/members`* | *`Member/GetList`*, *`Member/Delete`*, *`Member/Archive`* | *`Parish.usp_Member_Manage`* (3, 5, 6) | 6 Members | Analyzed | - | - | Server paging; archive is its own action with a parish check |
| x.16 | Add / edit member `add-member-details/...` | `GetMemberAsyncById`, `GetMemberSupportDataAsync`, `GetFamilyandMemberSupportDataAsync`, `SaveMemberDetails`, `CheckMailExists`, `Registration/GetRegistrationData` | `[Parish].[GetMemberDetailsbyId]`, `[Parish].[GetMemberSupportData]`, `[Parish].[GetFamilySupportData]`, `[Parish].[SaveParishMemberDetails]`, `[Parish].[CheckMailExists]` | *Member Details `/people/members/details`* | *`Member/GetById`*, *`Member/GetOptions`*, *`Member/Save`* | *`Parish.usp_Member_Manage`* (1, 2, 4), *`Parish.usp_Member_GetOptions`*; `dbo.UserDetails`, `dbo.UserRole`, `dbo.usp_Password_Encrypt` | 6 | Analyzed | - | - | One save branch; password never returned and kept when left empty; photo in the service document folder |
| x.17 | Member and staff notes (dialog) | `GetUserNotesDetails`, `SaveUserNotesDetails`, `DeleteUserNotesDetails` | `[Parish].[ManageUserNotesDetails]` | *Notes (dialog)* | *`MemberNote/GetList`*, *`MemberNote/Save`*, *`MemberNote/Delete`* | *`Parish.usp_MemberNote_Manage`* | 6 / 7 | Analyzed | - | - | Title column kept; length of the note aligned with the column |
| x.18 | Archive users `archive-users` | `GetArchiveMembersAsync`, `ArchiveMemberDetails` | `[Parish].[ArchiveUserDetails]` (1, 0) | *Archived Users `/people/archived`* | *`Member/GetArchivedList`*, *`Member/Restore`* | *`Parish.usp_Member_Manage`* (7, 8) | 86 Archive Users | Analyzed | - | - | Client no longer chooses the `IsDeleted` value |
| x.19 | Staff list `staff` | `UserProfile/GetUserProfileAsync`, `UserProfile/DeleteUserProfileAsync`, `FamiliesAndMember/ArchiveMemberDetails` | `[Parish].[GetUserProfileDetails]`, `[Parish].[DeleteUserProfileDetails]`, `[Parish].[ArchiveUserDetails]` | *Staff `/people/staff`* | *`Staff/GetList`*, *`Staff/Delete`*, *`Staff/Archive`* | *`Parish.usp_Staff_Manage`* (3, 5, 6) | 7 Staff | Analyzed | - | - | Delete limited to the parish, not self |
| x.20 | Add / edit staff `add-staff[/:userid]` | `UserProfile/GetUserProfileByIdAsync`, `UserProfile/SaveUserProfileAsync` | `[Parish].[GetUserProfileDetailsById]`, `[Parish].[SaveUserProfileDetails]` | *Staff Details `/people/staff/details`* | *`Staff/GetById`*, *`Staff/GetOptions`*, *`Staff/Save`* | *`Parish.usp_Staff_Manage`* (1, 2, 4); `dbo.UserDetails`, `dbo.UserRole` | 7 | Analyzed | - | - | Role list restricted on the server (no self-promotion to Admin); parish from the token |
| x.21 | Import staff `import-staff` | `UserProfile/GetStaffTemplateAsync`, `ImportStaffDataAsync`, `GetStaffImportedData`, `GetStaffFinalDataAsync`, `StaffFinalConfirmationAsync`, `GetImportStepAsync` | `[Parish].[DataImport_User*]` (7 procedures), `[dbo].[FetchImportStep]`; staging `Parish.DataImport_User` | *Import Staff `/people/staff/import`* | *`StaffImport/GetTemplate`*, *`StaffImport/Upload`*, *`StaffImport/GetStaged`*, *`StaffImport/Confirm`* | *`Parish.usp_StaffImport_Validate`*, *`_Get`*, *`_Commit`* | 7 | Analyzed | - | - | Codes for every row; role rows written; passwords not shown |
| x.22 | Religious women `religious-sisters`, `add-religious-sister`, `edit-religious-sister/:UserId` | `Priest/GetPriestDetailsAsync`, `GetPriestSupportDataAsync`, `GetProgramDataAsync`, `GetSubParishDataAsync`, `SavePriestAsync`, `DeletePriestProfile`, `Parish/GetParsihSupportData` | `[Diocese].[GetPriestProfile]`, `[Diocese].[GetPriestSupportData]`, `[Diocese].[GetProgram]`, `[Diocese].[GetSubParish]`, `[Diocese].[SavePriestDetails]`, `[Diocese].[DeletePriestProfile]` | *Religious Women `/people/religious-women`* | *`ReligiousMember/GetList`*, *`GetById`*, *`GetOptions`*, *`Save`*, *`Delete`* | procedures of the Diocese members phase, parish-scoped | 37 Religious Women | Analyzed | - | - | Whether a parish may create diocese-level people: owner decision |
| x.23 | Religious men `religious-brothers`, `add-religious-brothers`, `edit-religious-brothers/:UserId` | same family, `Usertype 8` | same | *Religious Men `/people/religious-men`* | same controller, type 8 | same | 36 Religious Men | Analyzed | - | - | |
| x.24 | Seminarians `view-semenarian-details`, `add-semenarian-details`, `edit-semenarian-details/:UserId` | same family, `Usertype 35` | same | *Seminarians `/people/seminarians`* | same controller, seminarian type | same | 105 Seminarian | Analyzed | - | - | Role 35 does not exist in `dbo.Roles`; a real role is needed |
| x.25 | Institutes `institute`, `add-institute`, `add-institutes/:id` | `Institution/GetInstituteAsync`, `GetInstituteByIdAsync`, `SaveInstituteAsync`, `DeleteInstituteAsync`, `GetSupportDtaAsync` | `[Parish].[GetInstituteDetails]`, `[Parish].[GetInstituteDetailsById]`, `[Parish].[SaveInstituteDetails]`, `[Parish].[DeleteInstituteDetails]`, `[Parish].[GetInstiuteSupportData]` | *Institutes `/institutes`*, *Institute Details `/institutes/details`* | *`Institute/GetList`*, *`GetById`*, *`GetOptions`*, *`Save`*, *`Delete`* | *`Parish.usp_Institute_Manage`* | 38 Institute | Analyzed | - | - | Delete blocked when an institution refers to it |
| x.26 | Institutions `institutions`, `add-institutions[/:id]` | `Institution/GetInstitutionAsync`, `GetInstitutionByIdAsync`, `SaveInstitutionAsync`, `DeleteInstitutionAsync`, `GetSupportDtaAsync` | `[Parish].[GetInstitutionDetails]`, `[Parish].[GetInstitutionDetailsById]`, `[Parish].[SaveInstitutionDetails]`, `[Parish].[DeleteInstitutionDetails]` | *Institutions `/institutions-list`*, *Institution Details* | *`Institution/GetList`*, *`GetById`*, *`GetOptions`*, *`Save`*, *`Delete`* | *`Parish.usp_Institution_Manage`* | 100 Institutions | Analyzed | - | - | |
| x.27 | Institute / institution members (dialog) and member picker | `Institution/SaveCouncilMemberAsync`, `Institution/FilterUserType`, `DeleteInstituteAsync` / `DeleteInstitutionAsync` (member) | `[Parish].[SaveCouncilMemberDetails]`, `[Parish].[FilterByUserType]` | *Members (dialog)* | *`InstituteMember/Save`*, *`InstituteMember/Delete`*, *`Member/Search`* | *`Parish.usp_InstituteMember_Manage`*, *`Parish.usp_Member_Search`* | 38 / 100 | Analyzed | - | - | Edit of dates and status works; removed member can be re-added |
| x.28 | Old member import (`ImportNewMembers/*`, `redux/member`) | `ImportNewMembers/LoadTemplate`, `ImportTemplateData`, `CompleteImport`, `UserManagement/GetMembersDetails` | `[DataImport].*`, `[Parish].[GetFamilies]`, `[Parish].[import_addNewUsersFromFile]` | - | - | - | - | Analyzed | - | - | Dead code (no page imports the thunks): drop |
| x.29 | Unused endpoints of the area | `FamiliesAndMember/GetMemberSacramentsAsyncById`, `GetParishMemberTags`, `GetParishMemberTagsbyId`, `SubStation/GetSubstationDetailsbyDioceseId`, `SubStation/GetParishDetailsbyParishId`, `Institution/*DioceseInstitute*` (4), `UserProfile/SaveReligiousPeopleAsync`, `Parish/GetDioceseDetailsbyId` | `[Parish].[GetMemberSacramentsDetails]`, `[Parish].[GetParishMemberTags]`, `[Parish].[GetMemberetailsbyTags]`, `[Diocese].[GetSubStationDetailsByDioceseId]`, `[Parish].[GetParishDetailbyParishId]`, `[Diocese].[*InstituteName*]`, `[Parish].[SaveReligiousPeople]` (missing) | - | - | - | - | Analyzed | - | - | Not called by the parish app: drop |

---

## 6. Risks and questions for the owner

### 6.1 Questions (a choice that changes the design)

1. **One person table or two.** Members, staff and religious people are `dbo.UserDetails` rows shared with the Diocese portal, and the new `dbo.UserDetails` holds only the login identity. Proposal: keep the login identity in `dbo.UserDetails` and put the parishioner profile in `Parish.Member` (a member without sign-in access then needs no login row). Does the owner agree that a member without portal access is not a user?
2. **Family transfer across parishes and dioceses.** The legacy lets a parish move a family, with its user accounts, into any parish of any diocese at once. Keep it immediate, or make it a request the receiving parish accepts? What happens to the family and member codes (they keep the old parish's prefix today)?
3. **Archive.** Archive is only `IsDeleted = 2`: the user disappears from lists but nothing else changes. Should an archived member lose sign-in, stay in the family, and be restorable by any staff user?
4. **Deleting a family** deletes all its members' accounts. Keep, or block while members exist?
5. **Free-text sacrament summary on the member** (`dbo.MemberSacramentsDetails`) duplicates the sacrament registers. Keep it as a separate "sacraments received elsewhere" record, or drop it in favour of the registers?
6. **Religious women, men and seminarians from the parish portal.** They are diocese-level people saved through the Diocese API. May a parish create, edit and delete them, or only view those assigned to it? Seminarians need a real role (35 does not exist).
7. **Menu 35 "Ordained Priests"** has no page. Drop the menu row, or show a read-only list of the parish's priests?
8. **Passwords typed by staff for members** (form and Excel import, no e-mail, no forced change). Keep staff-set passwords (consistent with the 2026-11-10 decision that administrators read passwords), or send an invitation? The import currently requires a user name and password for every member, even without sign-in access.
9. **Role choice on the member and staff forms.** A member can be given role 7 Staff from the member form, and the staff form lets the client send any role id. Which roles may a parish administrator assign?
10. **Bulk editor and "Same as Physical Address".** The legacy update empties or overwrites the mailing address of the selected families on every bulk change. The new version will not do that; confirm that no user relies on it.

### 6.2 Risks

- **Scope and auth:** every id comes from the browser and eleven of the controllers used are anonymous; the new service must take the parish from the token and check it on every record (`IDOR` on family, member, staff, institute, mission parish ids).
- **Shared tables:** `dbo.Parish`, `dbo.UserDetails`, `dbo.UserRole` are owned by the Diocese service scripts; the Parish service needs columns the new tables do not have (member code, contact e-mail, photo, sign-in flag, mission parish of a user, code formats). Adding them must be coordinated in `dbo` scripts.
- **Code generation** by "count + 1" produces duplicates; a counter per parish and type (as `Diocese.CodeCounter`) changes the numbers users see after a delete.
- **Import volume and concurrency:** the legacy staging is shared by all parishes and the commit is a nested cursor without a transaction; the new design needs batch-scoped staging and a set-based commit, with the plan checked on realistic volume.
- **Dependents:** sacraments, ministries, donations and reports read families and members; the people module has to exist before those phases, and its keys must be stable.
- **Triggers and integrations** (EDV, SSO, alerts) are not reproduced; anything that relied on a member appearing in those systems stops until the integration is rebuilt.

### 6.3 Not determined

- Validation rules and field-by-field differences of `AddBrothers.jsx`, `AddSemenarians.jsx` and the partials `AddEducation`, `Formation`, `Sacraments` (structure read from titles only; the API family is documented in the Diocese inventory).
- The C# service layer (`FamiliesAndMemberService`, `UserProfileService`, `InstitutionService`, `SubStationService`) was read only through the controllers and repositories: status-message texts assigned there, and the exact flow of `FinalImportFamilyAndMembers`, are not determined.
- `Parish.SaveCouncilMemberDetails`: whether the institute update branch returns a status row (the outline shows one only in the institution branch).
- Bulk editor: whether `SameAsPhysicalAddress` reaches the procedure as NULL or false (decides if mailing columns are emptied or overwritten); `FamiliesDTO` was not read.
- Family import: handling of the "Mission Parish" text and of "Sign in Access?" in the final migrate.
- Wording of the staff save messages for -99 / -98 (not in the page or the reducer).
- Pastor category options of "Our Pastors" as rendered (procedure values 1, 2, 3 and -1 are known).
- Index and key details of the lookup and other areas' tables marked "not queried".
