# C. Ministries (old Diocese Portal) - legacy inventory

Scope: `D:\Project\CHMS_SRC\Frontend\optionc-diocese\src\pages\ministries\**` followed into redux, the .NET API (`D:\Project\CHMS_SRC\Backend\OptionC_CHMS`) and the stored procedures (the legacy procedure definitions (read from `optionccom_chms`), plus a few definitions/row counts read live, read-only, from the old database with a read-only query tool; query files in the legacy procedure definitions).

Paths below are relative to `optionc-diocese\src` (FE) or `OptionC_CHMS` (BE) unless absolute.

---

## 0. Cross-cutting facts (apply to every page in this section)

### 0.1 How the pages are reached (menu)
Menus come from `UserAuthentication/FetchDioceseRoleBaseMenus` -> `[Diocese].[FetchRoleBaseMenus]`, which joins `Diocese.ModuleFeatures` to `Diocese.ModuleRights` (per role, per diocese, `AccessRight IN (1,2)`). Live data in the old DB (`tools\cmin\q6.json`):

| FeatureId | Menu | RoutingUrl | ModuleRights rows |
|---|---|---|---|
| 18 | Ministries (header) | - | yes |
| 19 | Council | `council` | yes |
| 20 | Commissions | `commissions` | yes |
| 21 | Associations | `groups-association` | yes |
| 22 | Communities | `communities` | yes |
| 39 | Groups | `minitries-groups` | **none** -> never returned by the menu proc |
| 41 | Programs | `view-program-details` | yes |
| 12 | Institutes (under "Parish Profile") | `institute` | yes |
| 40 | Diocese Calendar | `diocese-google-calendar` | **none** -> never returned by the menu proc |

So `minitries-groups` and `diocese-google-calendar` exist as routes and menu features but no role currently has a `ModuleRights` row for them; they are reachable only by typing the URL (or, for Groups, via the "Back"/"Cancel" buttons of pages opened with `?from=LTE=`).

### 0.2 Permission model
* UI: `hooks/useMenuDetails.js` returns `UserAccessRight = UserRights.UserRightsAccessData.resultData.accessRight || 0`. It is loaded by `layout/partials/sidebar/Navmenu.jsx:83-91`, which on every location change calls `UserRights/GetAccessRights?roleID&featureId&dioceseId`, where `featureId` is found by matching the **whole path** (`location.pathname` minus the leading `/`) against a menu `link`/`childlink`. Consequences:
  * On list pages whose path equals a menu link (`council`, `commissions`, `groups-association`, `communities`, `institute`, `view-program-details`) the real right is used. Pages only test `UserAccessRight === 2` (read-only) to disable Add/Edit/Delete; 1 = full; 0 = treated as full.
  * On add/edit/detail routes (`add-council-members/...`, `edit-commission/...`, `add-parish-activities/...`, `add-mom-details/...`, etc.) no menu item matches, `featureId` is `undefined`, so the right is not the menu's: read-only users get enabled buttons through deep links. The embedded Activities tab checks `=== 2` only; the embedded MOM tab and all member modals have **no** access check at all.
* Server: **none** of the controllers in scope has `[Authorize]` (`DioceseMinistriesController`, `DioceseCouncilManagementController`, `MinutesOfMeetingController`, `ParishMinistriesController`, `InstitutionController`, `SettingsController` never had it; on `ActivitiesController.cs:18`, `DioceseGroupsandAssociationController.cs:15`, `GroupsandAssociationController.cs:22` it is **commented out**). `Program.cs` adds no fallback policy. NB: `endpoint_index.md` marks Activities/DioceseGroupsandAssociation/GroupsAndAssociation as "Authorize: yes" - that is wrong, the attribute is commented. The axios interceptor sends `Bearer <token>` (`configs/AxiosInstance.jsx:10-20`) but nothing validates it here.
* Scope ids: `DioceseId`, `UserId` (CreatedBy), `ParishId` are always sent **by the client** (redux `state.login` or `GetUserList` = AES-decrypted `localStorage.dioUserDetail`, key in the bundle, `constant/Common.js:29-37`). No procedure derives the diocese from the token; most by-id actions (get/delete by id) do not check the diocese at all.

### 0.3 Shared UI mechanics
* Grids use `components/common/dataTable/CommonDataTable.jsx` (material-react-table): **all paging, sorting and the global "contains" search are client-side**, page size 25 (`:575`); full list is fetched once. Export toolbar (unless `disableExport`): Excel (exceljs), PDF (jsPDF/autotable, with logo, "Printed by" footer) and Print (writes columns/data to `localStorage` and opens `/datatable-pdf-print`).
* "Encrypted" ids in URLs are only `btoa(id)` (`components/common/IdProtectionUtils.jsx`).
* `?from=` query: `encryptId(-1)` (`LTE=`) means "opened from the Groups page"; Save/Cancel then return to `/minitries-groups`. `MA==` = `btoa(0)`.
* Messages are hard-coded in the redux thunks/pages (e.g. "Saved successfully", "Deleted successfully"); the API's `StatusMessage` is ignored except in Programs (500 case).
* Member lists (Council, Commission, Community, Association) are edited **only in redux** (client-side add/edit/delete with negative temporary ids) and sent on Save as **parallel comma-separated strings** (`MemberIds`, `RoleIds`, `DateofJoining`/`StartDate`, `DateofEnding`/`EndDate`, `StatusIds`). The procedures **delete all member rows and re-insert them** (`System_PopString` loop). Client-side duplicate rule: same member + same role -> `-97` "Member already assigned to this role" (e.g. `redux/ministries/commissions/reducer/CommissionersReducer.jsx:14-26,43-65`).
* Hard-coded ministry role ids (table `dbo.Roles`, `TypeId=3`, global or `DioId=@DioceseId`): 15 Director, 16 President, 17 Vice President, 18 Coordinator, 19 Secretary, 20 Asst.Secretary, 21 Tresurer, 22 Member. Lists compute "Director" (`AdminName`) from RoleId 15 and a "Coordinator" column from **RoleId 5 (= Vicar General, TypeId 1)** - wrong id, column not displayed.
* Status values: ministry `1 Active, 2 Inactive` (else "COMPLETED"); member `1 Active, 2 Inactive, 3 Exit` (setting a Date of Exit forces status 3 and vice-versa); activity `1 Planned, 2 Pending, 3 Inprogress, 4 Completed, 5 Postponed, 6 Cancelled` (else "Yet To Start"); program `1 Pending, 2 Inprogress, 3 Completed`.
* A ministry with status Inactive (2) makes its member/activity/MOM buttons disabled in the UI (`ministryStatus`), nothing on the server.

### 0.4 Diocese-level vs parish-level rows (the key migration question)
Live row profile (`tools\cmin\q3.json`): "diocese" = `ISNULL(ParishId,0)=0`, "dio" = `DioceseId>0`.

| Entity | Tables (parent / children) | Diocese row written by | Parish row written by | How a diocese row is recognised | Diocese list filter actually used | Rows (diocese / parish) |
|---|---|---|---|---|---|---|
| Association | `Parish.AssociateGroup` / `Parish.AssociateGroupMember` | `[Diocese].[ManageGroupAssociationDetails]` inserts `ParishId=0, DioceseId=@DioceseId` | `[Parish].[ManageGroupDetails]` inserts `ParishId=@ParishId`, **no DioceseId** (NULL) | `ParishId=0 AND DioceseId>0` | `AG.DioceseId=@DioceseId` only (no `ParishId=0` test) - correct only because parish rows have NULL DioceseId | 14 / 22 |
| Commission | `dbo.Commission` / `dbo.Commissioners` | `[dbo].[ManageCommission]` inserts `ParishId=0, DioceseId=@DioceseId` | `[Parish].[ManageCommission]` inserts `ParishId=@ParishId, DioceseId=0` | `ParishId=0 AND DioceseId>0` | `DioceseId=@DioceseId` only | 18 / 6 |
| Community | `dbo.Communities` / `dbo.CommunityMembers` | `[dbo].[ManageCommunities]` inserts `ParishId=0` | `[Parish].[ManageCommunities]` inserts `DioceseId=0` | same | `DioceseId=@DioceseId` only | 15 / 14 |
| Council | `Parish.CouncilDetails` / `Parish.CouncilMemberDetails` | `[Parish].[ManageCouncilDetails]` (the **parish** proc, shared) with `@ParishId=0` | same proc with `@ParishId>0` | `ParishId=0` (and `DioceseId`) | `CD.DioceseId=@DioceseId AND CD.ParishId=0` (explicit, `[Diocese].[GetDioceseCouncilDetails]`) | 20 / 16 (**2 parish rows carry a DioceseId** because ActionId 3 does `SET DioceseId=@DioceseId`) |
| Program | `dbo.ProgramDetails` | `[dbo].[ManageProgramDetails]` (shared) with `@ParishId=0` | same proc with `@ParishId>0` | `ParishId=0 AND DioceseId>0` | "if `@ParishId>0` filter ParishId" + "if `@DioceseId>0` filter DioceseId" | 16 / 10 |
| Activity | `dbo.Activties` (sic) (+`dbo.ActivityOrganizedBYXREF` only for parish "church activities" `ActivityFor=-1`) | `[dbo].[SaveActivties]` (shared) with `ParishId=0, DioceseId` | same proc with `ParishId>0` | `ParishId=0`; owner ministry by `ActivityFor` (1 association, 2 council, 3 commission, 4 community, 6 program; 5 BEC, 7 institute, 8 institution, -1 church activities are parish-only) + the matching FK column (`GroupId`, `CouncilId`, `CommissionId`, `CommunityId`, `ProgramId`) | `(ParishId=@ParishId OR DioceseId=@DioceseId)` + ministry FK | 16 of 66 |
| Minutes of meeting | `Diocese.MOMDetails` / `Diocese.MOMActionItems` / `Diocese.MOMAttachments` | `[Diocese].[ManageDioceseMOMDetails]` | `[Parish].[ManageParishMOMDetails]` -> `Parish.MOMDetails` (+ parish children) | **separate tables**; the API picks the proc from the client flag `IsFromDiocese` | `DioceseId=@DioceseId` + one of `AssociationId/CouncilId/CommissionId/CommunityId` | 24 / 14 |
| Institute (master) | `Diocese.InstituteNames` | `[Diocese].[SaveInstituteName]` | n/a (parishes add `Parish.InstituteDetails` rows that point to it via `DioceseInstituteId`) | diocese-only table | `DioceseId=@DioceseId` | - |
| Association process | `dbo.AssociationProcessTrackingXref` | `[dbo].[SaveAssociationProcess]` with `ParishId=0, DioceseId` (template rows `GroupId=-1`) | same with `ParishId>0` | `ParishId=0 AND DioceseId>0` | CASE on `@ParishId>0` else `@DioceseId>0` | table is **empty** in the old DB |

Ministry ids are not unique across types: activity/MOM rows reference a ministry by "type + id"; Groups page uses `categoryId` 1 Association, 2 Council, 3 Commission, 4 Community. All parent tables use **soft delete** (`IsDeleted=1`); member tables are hard-deleted/re-inserted on every save.

---

## 1. Activities (embedded tab) - `activities/index.jsx` (`ViewActivities`)

1. **Route/title**: no title of its own; rendered as the "Activities" tab (`momTabs[1]`, `constant/menuItems.js:638`) inside Edit Association/Council/Commission/Community and the only tab of Edit Program. The tab appears only in edit mode (`decryptXId > 0`). A route `view-activities/:groupId` (`AppRouting.jsx:266`) also renders it, but the component reads props, not route params, so that route renders an empty, broken list; the only link to it is commented out (`AddGroupandAssociation.jsx:371-381`) -> orphan route.
2. **UI**: button **Add Activity** (disabled if `UserAccessRight===2` or ministry Inactive). Grid columns: actions (Edit, Delete - disabled when read-only or ministry Inactive; View), Title, Activity Date, Start Time (formatted `hh:mm a`), Headed By (`organizedByName`), Status (`activityStatusName`). Client paging/search/sort; Excel/PDF/Print export named "Activities". Delete asks "Are you sure to delete this record?". View opens the `ActivityDetails` modal from the already-loaded row (no API call). Leftover `debugger;` at `index.jsx:102`.
3. **API**:
   * `GET Activities/GetActivitiesAsync?ActivitiesId=0&DioceseId&ActivityType&MinistryId` -> `resultData.activitiesList` for the grid (re-fetched after delete).
   * `DELETE Activities/DeleteActvitiesAsync?ActivitiesId&ParishId&DioceseId` (ParishId = logged user's parishId, normally 0/empty for diocese users).
4. **Backend**: `CHMS.API\Areas\Parish\ChurchProfile\Activities\ActivitiesController.cs` -> `ActivitiesService` -> `ActivitiesRepository.GetActivtiesDetailsAsync` (`ActionId=1`, `PageActionId`, `DioceseId`, `ActivitiesId`, `ActivityType`, `MinistryId`, `ParishId`) -> `[dbo].[GetActivties]`: when `ActivitiesId=0 AND ActivityType=-1` returns parish church activities; otherwise `dbo.Activties` with `IsDeleted=0 AND (ParishId=@ParishId OR DioceseId=@DioceseId)` and the ministry FK for the type; joins `Parish.CouncilDetails`, `Parish.AssociateGroup`, `dbo.Communities`, `Parish.BasicEcclesialCommunity`, `Parish.InstituteDetails`, `Diocese.InstituteNames`, `Parish.InstitutionDetails` for names; `OrganizedByName` is built with `',' + OrganizedBy + ',' LIKE '%,' + UserId + ',%'` against `dbo.UserDetails` (CSV of user ids, non-SARGable scan). Delete -> `[dbo].[DeleteActivties]`: `UPDATE Activties SET IsDeleted=1 WHERE (ParishId=@ParishId OR DioceseId=@DioceseId) AND ActivityId=@ActivitiesId`, always returns 200.
5. **Permissions**: UI `UserAccessRight===2` (but on the host edit routes the right resolves to 0, see 0.2); no server check.
6. **Defects/risks**: with `ParishId=0` the delete predicate matches any diocese-level activity of **any** diocese (only the id is effectively checked); no paging on server; `view-activities` orphan route; stale `organizedByName` CSV-LIKE join.

### 1a. `activities/ActivityDetails.jsx` (modal "Activity Details")
Read-only view of the grid row: title - group name + category chip (coloured by `category`), date ("dddd, MMMM D, YYYY") and time, Scope/Objective (HTML via `dangerouslySetInnerHTML`), Participants Men/Women/Children, Sponsored By, Organized By, Expenses (`$0,0.00`), Results Achieved (HTML). Close button. No API. XSS risk: stored rich text rendered unsanitised.

## 2. Add/Edit Activity - `activities/AddActivities.jsx`

1. **Route**: `add-parish-activities/:activityType/:ministryId/:activitiesId?from=..&esDate=..` (all base64). Title "Add Activity"/"Edit Activity", panel "Activity Details". Reached only from the Activities tab (Add/Edit). After save or Cancel it navigates back to the owning edit page with `?activeTab=1` (type 1 `/edit-group-association`, 2 `/add-council-members`, 3 `/edit-commission`, 4 `/edit-communities`, 6 `/add-program-details`).
2. **UI fields** (Formik/Yup, `AddActivities.jsx:101-152`):
   * Title - textbox, **required**, max 50 (Yup) / maxLength 50; `LettersOnly` regex `/^[a-zA-Z\s]*$/` bound to `onKeyUp` (ineffective - preventDefault on keyup does not block typing).
   * Date - date picker, **required**, `minDate` = ministry establishment date from `esDate` (string "undefined" when opened from Programs, which does not pass it).
   * Start Time - time picker bound to the same `ActivityDate` field (time part of the date); marked mandatory, Yup only requires it when the date is empty.
   * Status - dropdown, static options 1..6 (Planned..Cancelled), default 1.
   * Scope/Objective - rich text editor (uploads disabled).
   * Only for programs (`activityType==6`): Ministry Type (static: 1 Groups and Associations, 3 Commission, 4 Community, 2 Council) and Ministry (from `GET Activities/GetMinistryByMinistryType?MinistryTypeId&DioceseId`). The Yup rules for them use `.when("decryptedActivityType")`, a field that does not exist, so they are **never validated**.
   * Headed By - multi-select (**required**), options `ActivtiesSupportData.objOrganizedBy` (members of the ministry, see API), value = comma-separated user ids.
   * Sponsored By - textbox, maxLength 50.
   * Participants Men/Women/Children - textboxes, `NumbersOnly` keypress `/[0-9]/`, maxLength 4.
   * Expenses - textbox, keeps only `[0-9.]`, maxLength 9, formatted `$0,0.00` on blur.
   * Results Achieved - rich text, **edit mode only**.
   * Buttons Save / Cancel.
3. **API**:
   * `GET Activities/GetActivitiesAsync` (ActivitiesId, ParishId 0, DioceseId, ActivityType, MinistryId) -> `resultData.activities` to fill the form (called twice on load).
   * `GET Activities/GetActvitiesSupportDataAsync` (same params; re-called with `ActivityType=ddlMinistryType, MinistryId=ddlMinistry` when a program's ministry is chosen) -> `objOrganizedBy` (Headed By options).
   * `GET Activities/GetMinistryByMinistryType?MinistryTypeId&DioceseId` -> Ministry dropdown.
   * `POST Activities/SaveActvitiesAsync` JSON: `ParishId:0, DioceseId, UserId, ActivitiesId, GroupId/CouncilId/CommissionId/CommunityId/ProgramId` (the one matching the type; for programs also the selected ministry's FK), `ActivityFor`, `Title`, `ActivityStartTime: new Date(date).toString()` (JS date string), `ActivityDate: MM/DD/YYYY`, `Objective`, `activityStatus`, `ministryTypeId`, `ministryId`, `OrganizedBy` (CSV), `SponsoredBy`, counts, `Expenses: numeral(...).format("0,0.00")`, `ResultsAchieved`, `OrganizedByType`. Toasts: 200 "Saved successfully", -99 "Title already exists", 500 "Unable to save".
4. **Backend**: `ActivitiesRepository.SaveActvitiesAsync` (`ConversionHelper.ToDateTime(ActivityStartTime)`, `Expenses` as Decimal) -> `[dbo].[SaveActivties]`:
   * Duplicate check (insert and update): same `Title` + same `ActivityDate` + same ministry FK for `@ActivityFor`, scoped `(ParishId=@ParishId OR DioceseId=@DioceseId)`, `IsDeleted=0` -> returns **-99** (the UI calls it "Title already exists").
   * Update: `WHERE IsDeleted=0 AND ParishId=@ParishId AND ActivityId=@ActivitiesId` (no DioceseId check; ParishId=0 matches any diocese row), overwrites all columns incl. `DioceseId`.
   * Insert into `dbo.Activties`; for `ActivityFor=-1` only (parish) parses `COM/GRP/COU<id>` tokens into `dbo.ActivityOrganizedBYXREF` with a cursor.
   * `GetActivtiesSupportData`: `@ActivityType` 1/2/3/4 -> active, non-deleted users that are members of that association/council/commission/community (`Parish.AssociateGroupMember`, `Parish.CouncilMemberDetails`, `dbo.Commissioners`, `dbo.CommunityMembers`) with a CASE on parish/diocese; 6 with `@MinistryTypeId` 1-4 -> list of ministries of that type for the diocese (`DioceseId=@DioceseId` only - council list also returns the 2 parish councils that carry a DioceseId).
5. **Permissions**: none on this page (UserAccessRight not read); no server check.
6. **Defects/risks**: (a) `Expenses` sent as "1,234.00" (with a thousands separator) into a `decimal?` - ASP.NET Core's System.Text.Json allows numbers in strings but not the comma, so amounts >= 1,000 most likely fail model binding (400) - unverified at runtime; (b) Yup rules for program ministry never fire; (c) LettersOnly on keyup has no effect; (d) start time stored as a JS `Date.toString()` text and later parsed with `SUBSTRING(ActivityStartTime,5,20)` (`Diocese.FetchMemberMinistriesDetails`); (e) update/delete not scoped to the caller's diocese; (f) `OrganizedBy` stored as CSV of user ids.

---

## 3. Commissions list - `commissions/ViewCommission.jsx`

1. **Route** `commissions` (menu Ministries > Commissions). Card title "Commissions Details".
2. **UI**: **Add Commission** (link to `/add-commission`, disabled when read-only). Grid: actions (Edit -> `/edit-commission/{btoa(id)}`; Delete - disabled when read-only or `isReferred===1`, i.e. the commission has at least one active member), Name, Establishment Date, Director (`adminName`, RoleId 15 members, comma list), Members (count of Status=1 members), Status. Client paging/search/sort; Excel/PDF/Print "Commissions Details".
3. **API**: `GET DioceseMinistries/GetCommissionList?DioceseId` (re-fetched after delete); `DELETE DioceseMinistries/DeleteCommissionAsync?GroupId` (toasts "Deleted successfully"/"Delete Failed").
4. **Backend**: `CHMS.API\Areas\Diocese\Ministries\DioceseMinistriesController.cs` -> `DioceseMinistriesService` -> `DioceseMinistriesRepository.GetCommissionList` (`ActionId 2`, `GroupId`/`DioceseId` typed **DbType.Int16**) -> `[dbo].[ManageCommission]` ActionId 2: `dbo.Commission` `IsDeleted=0 AND DioceseId=@DioceseId`, aggregates from `dbo.Commissioners`, `dbo.UserDetails`, `dbo.Prefixes`; `IsReferred` = any member with Status 1. Delete: ActionId 4 `UPDATE dbo.Commission SET IsDeleted=1 WHERE CommissionId=@GroupId` - no diocese check, no server-side "referred" check, members untouched; always 200.
5. **Permissions**: UI `UserAccessRight===2`; no `[Authorize]`.
6. **Defects**: `DioceseId` passed as Int16 (overflow above 32,767); delete-guard only in UI; no server paging.

## 4. Add/Edit Commission - `commissions/AddCommisions.jsx` (+ modal `AddCommissioners.jsx`)

1. **Routes** `add-commission`, `edit-commission/:groupid` (imported as `@/pages/ministries/Commissions/AddCommisions` with a capital C - only works on a case-insensitive file system). Title "Add Commission"/"Edit Commission". Reached from the list or from Groups (Edit).
2. **UI**:
   * Name - textbox, **required**, Yup max 50 but input maxLength 100 (DB `CommissionName varchar(100)`).
   * Establishment Date - date, **required**, max today, default today.
   * Status - dropdown Active(1)/Inactive(2), **required**.
   * Vision, Mission, Description - textareas, maxLength 500.
   * Tabs: Members (always), Activities and Minutes of Meeting (edit mode only, `momTabs`), `?activeTab=` selects the tab.
   * Members tab: **Add Member** (disabled when Inactive); grid with Edit/Delete (client-side), Member (photo `{api}/Attachments/profile/{file}` + name + role), Date of Joining, Date of Exit, Status; Excel/PDF/Print "Commission Members".
   * Member modal "Add Member"/"Edit Member": Member (dropdown, **required**, `Supportdata.users`), Role (dropdown, **required**, `Supportdata.roles`), Date of Joining (**required**, min = establishment date, max today), Date of Exit (min = joining, max today), Status (Active/Inactive/Exit, **required**, linked to exit date).
   * Save / Cancel (Cancel and post-save go to `/commissions` or `/minitries-groups` if `from=-1`).
3. **API**:
   * `GET DioceseMinistries/GetMemberAndRoles?DioceseId` -> `{users, roles}` for the modal.
   * `GET DioceseMinistries/GetCommissionersAndCommissionAsync?GroupId` -> `{groupDetails, membersDetails}` (members pushed into the client list).
   * `POST DioceseMinistries/SaveCommission` JSON `{UserId, GroupName, AssociationStatus, DioceseId, Description, Vision, Mission, EstablishedDate MM/DD/YYYY, MemberIds, RoleIds, DateofJoining, DateofEnding, StatusIds (CSV), GroupId}`. 200 "Saved successfully", 203 "Commission Name already exists", else "Unable to save".
4. **Backend**: `[dbo].[ManageCommission]`:
   * ActionId 1 (insert, GroupId=0): duplicate if same `CommissionName` in same `DioceseId` and not deleted -> 203; inserts `dbo.Commission (DioceseId, ParishId=0, IsActive=0, CommissionStatus, EstablishedDate, Vision, Mission, CreatedBy)` and loops the CSV into `dbo.Commissioners (CommissionId, UserId, RoleId, DateofJoining, DateofEnding (NULL if ''), Status)`.
   * ActionId 3 (update): duplicate check excluding itself -> 203; `DELETE dbo.Commissioners WHERE CommissionId` then update parent (overwrites `CreatedBy` with the editor) and re-insert members. If the id does not exist nothing is returned (ExecuteScalar -> 0 -> "Unable to save").
   * ActionId 6 (support data): users of the diocese with `IsActive=1, IsDeleted=0, IsLockedout=0, IsDisableAccount=0, IsFromDiocese=1, CHMSRoleId IN (4,6,8,9,11,12)` (Bishop, Pastor, Religious Men/Women, Associate/Assistant Pastor) + roles `SELECT RoleId AS Id, RoleName AS value, * FROM dbo.Roles WHERE TypeId=3 AND (dioid=@DioceseId OR dioid=0)` (**SELECT \***).
   * ActionId 7 (edit): parent row (no IsDeleted/diocese check) + members joined to `dbo.Roles`, `dbo.UserDetails`, `dbo.Prefixes`.
   * Repository passes `GroupId` as **Int16**.
5. **Permissions**: none on the page (route has no menu match); server none.
6. **Defects**: `new date()` (lowercase) in the modal's initial value when `esMindate==""` -> ReferenceError (`AddCommissioners.jsx:64`); name length mismatch 50/100; member re-insert loses history; Int16 ids; edit not scoped to diocese; `CreatedBy` overwritten on update.

---

## 5. Communities list / Add-Edit - `communities/ViewCommunities.jsx`, `AddCommunities.jsx`, `AddCommunityMembers.jsx`

Functionally a copy of Commissions (diffed line by line).
1. **Routes** `communities` (menu Ministries > Communities, title "Communities Details"), `add-communities`, `edit-communities/:groupid` (title "Add Community"/"Edit Community"); member modal "Add Member"/"Edit Community Member".
2. **UI**: identical fields/columns/validation to section 3-4 (button "Add Community", export names "Communities Details"/"Community Members", Activities tab `activityType=4`, MOM tab `momType=4`).
3. **API**: `GET DioceseMinistries/GetCommunityList?DioceseId`, `DELETE DioceseMinistries/DeleteCommunityAsync?GroupId`, `GET DioceseMinistries/GetMemberAndRoles?DioceseId` (**the Commission support-data endpoint**, i.e. `[dbo].[ManageCommission]` ActionId 6), `GET DioceseMinistries/GetMemberAndCommunityAsync?GroupId`, `POST DioceseMinistries/SaveCommunity` (same payload; 203 "Community Name already exists").
4. **Backend**: `[dbo].[ManageCommunities]` - same ActionIds 1/2/3/4/5/7 on `dbo.Communities` / `dbo.CommunityMembers` (insert `ParishId=0`, duplicate name per DioceseId -> 203, update = delete + re-insert members, delete = soft). Its own ActionId 6 (users `CHMSRoleId!=10` + `dbo.ManagementRoles`) is **not used** by the UI; ActionId 7 member list filters `CHMSRoleId != 10` and joins `dbo.Roles`. Same Int16 parameters.
5. **Permissions**: as Commissions.
6. **Defects**: as Commissions (incl. `new date()` in `AddCommunityMembers.jsx`).

---

## 6. Associations list / Add-Edit - `groupandassociation/ViewGroupandAssociation.jsx`, `AddGroupandAssociation.jsx`, `AddGroupMember.jsx`, `AssociationSetting.jsx`, `ViewAssociationprocess.jsx`

1. **Routes** `groups-association` (menu Ministries > Associations, title "Associations Details"), `add-group-association` (declared twice, `AppRouting.jsx:249-257`), `edit-group-association/:groupid` (title "Add Association"/"Edit Association").
2. **UI**:
   * List: as Commissions (button "Add Association", export "Associations Details").
   * Form: Name (**required**, max 50, maxLength 50), Establishment Date (**required**, max today), Status (Active/Inactive, **required**), Vision/Mission/Description (maxLength 500). Tabs Members / Activities (`activityType=1`) / Minutes of Meeting (`momType=1`).
   * Header icons: **Setting** (cog) opens "Association Settings" modal with two radio groups *Allow Priest and Nun* and *Allow Staff* where **Yes = 0, No = 1**; saving it re-calls the support-data endpoint and keeps the flags for the save payload. **Active Process** (edit mode) opens a read-only modal with the association's active process title/description (HTML, unsanitised) from `groupDetails.associationProcessTitle/Description`.
   * Member modal "Add Member"/"Edit Association Member": same fields as Commission members.
3. **API**: `GET DioceseGroupsandAssociation/GetAssociateGroupList?DioceseId`, `DELETE DioceseGroupsandAssociation/DeleteGroupAsync?GroupId`, `POST DioceseGroupsandAssociation/GetMemberAndRoles` body `{DioceseId, AllowPriestNun, AllowStaff}` -> `{users, roles}`, `GET DioceseGroupsandAssociation/GetMemberAndGroupAsync?GroupId`, `POST DioceseGroupsandAssociation/SaveGroup` (payload as Commission + `AllowPriestNun`, `AllowStaff`); 203 -> "Association Name already exists!".
4. **Backend**: `CHMS.API\Areas\Diocese\DioceseGroupandAssociation\DioceseGroupsandAssociationController.cs` -> `DioceseGroupsAndAssociationService` -> `DioceseGroupsAndAssociationRepository` -> `[Diocese].[ManageGroupAssociationDetails]` on **`Parish.AssociateGroup` / `Parish.AssociateGroupMember`**:
   * ActionId 1: duplicate `GroupName` per `DioceseId` -> 203; insert `ParishId=0, IsActive=0, AllowPriestNun, AllowStaff, ...`; members CSV loop.
   * ActionId 2: list by `DioceseId` (no `ParishId=0`); `MemberCount` (Status 1), Director (RoleId 15), `IsReferred`.
   * ActionId 3: update + delete/re-insert members (also updates Allow flags).
   * ActionId 4: soft delete parent only.
   * ActionId 6: users of the diocese `IsFromDiocese=1 AND CHMSRoleId IN (1,4,6,7,8,9,10,11,12)`; the `@AllowPriestNun/@AllowStaff` filter is **commented out**, so the Settings modal has no effect on the list; roles `dbo.Roles TypeId=3`.
   * ActionId 7: group row + active process (top 1 `dbo.AssociationProcessTrackingXref WHERE GroupId=@GroupId AND IsActiveProcess=1`, else the template `GroupId=-1`) + members (`CHMSRoleId != 10`).
   * The **Council** add page also uses this ActionId 6 (`AddCouncilDetails.jsx:33,145`).
5. **Permissions**: list UI `UserAccessRight===2`; nothing else.
6. **Defects**: Settings flags stored but ignored by the member query; inverted Yes=0/No=1 semantics; Int16 parameters; delete/edit not diocese-scoped; HTML from process description rendered unsanitised; duplicate route declaration.

## 7. Association Process Tracking - `groupandassociation/AssociationProcessTracking.jsx` (+ `AddAssociationProcess.jsx`, `ViewAssociationprocess.jsx`)

1. **Route** `association-tracking/:AssociationId` (raw id, not base64), title "Association Process Tracking". **No menu, button or link navigates to it** (only the route) -> orphan page.
2. **UI**: **Add Association Process** button; one card per process with Edit / Delete (only when not active) menu, description (HTML), button Active/"In Active" (client-side: marks one process active, the rest 0), **View More** (modal). Modal "Add Association Process": Title (**required**, Yup max 50, input maxLength 150), Description (rich text, **required**). Save / Cancel (back = `navigate(-1)`). All add/edit/delete/activate are client-side until Save.
3. **API**: `GET GroupsAndAssociation/GetAssociationprocessTracking?DioceseId&GroupId` ; `POST GroupsAndAssociation/SaveGroupProcess` `{DioceseId, UserId, AssociationId, AssociationProcessTrackingIds, AssociationProcessTitles, AssociationProcessDescriptions, AssociationIsActiveProcess}` - all **comma-joined**; 200 "Saved successfully" (+ navigate back), 203 "Process Name already exists!".
4. **Backend**: parish controller `CHMS.API\Areas\Parish\ChurchProfile\GroupandAssociation\GroupsandAssociationController.cs` -> `GroupsAndAssociationRepository` (`:166-212`) -> `[dbo].[GetAssociationprocessTracking]` (rows of `dbo.AssociationProcessTrackingXref` joined to `Parish.AssociateGroup`, scope CASE ParishId>0 else DioceseId; if none, the `GroupId=-1` template with id 0) and `[dbo].[SaveAssociationProcess]` (marks rows not in the id list `IsDelete=1`; ids <= 0 inserted with `ParishId=0`, `DioceseId`; others updated). Never returns 203.
5. **Permissions**: none.
6. **Defects**: `AddAssociationProcess.jsx` uses `<Textbox>` without importing it -> ReferenceError when the modal opens; HTML descriptions/titles joined with "," and split with `System_PopString ','` -> any comma in a description corrupts every following field; orphan route; table empty in the old DB.

---

## 8. Council list - `councilDetails/ViewCouncilDetails.jsx`

1. **Route** `council` (menu Ministries > Council), title "Council Details".
2. **UI**: **Add Council** (link `/add-council-members`), grid actions Edit (`/add-council-members/{btoa}`), Delete (disabled if read-only or `isReferred===1`), columns Name, Establishment Date, Director, Members, Status. Export "Council Details". Toasts on delete: 200 "Deleted successfully", 203 "Record referred" (never returned by the server), 500 "Delete failed".
3. **API**: `GET DioceseCouncilManagement/GetDioceseCouncilDetails?DioceseId`; `DELETE DioceseCouncilManagement/DeleteDioceseCouncilDetails?id`.
4. **Backend**: `CHMS.API\Areas\Diocese\DioceseCouncilManagement\DioceseCouncilManagementController.cs` (each action has its own try/catch) -> `CouncilManagementService.GetCouncilDetails(Flag:1, DioceseId)` -> `CouncilManagementRepository.GetCouncilDetails` -> `[Diocese].[GetDioceseCouncilDetails]`: `Parish.CouncilDetails WHERE IsDeleted=0 AND DioceseId=@DioceseId AND ParishId=0`, member count (Status 1), Director (RoleId 15), `IsReferred`. Delete -> `CouncilManagementService.DeleteDioceseCouncilDetails` -> **`repository.DeleteCouncilDetails`** (not the similarly named `DeleteDioceseCouncilDetails`) -> `[Parish].[ManageCouncilDetails]` ActionId 4: `UPDATE Parish.CouncilDetails SET IsDeleted=1 WHERE CouncilId` (no diocese check; members kept). The service reports Success whenever the result object is non-null.
5. **Permissions**: UI `UserAccessRight===2`; no `[Authorize]`.
6. **Defects**: delete always "success"; 203 path dead; delete not diocese-scoped.

## 9. Add/Edit Council - `councilDetails/AddCouncilDetails.jsx` (+ `AddMemberDetails.jsx`)

1. **Routes** `add-council-members`, `add-council-members/:councilid`; title "Add Council"/"Edit Council".
2. **UI**: Name (**required**, Yup max 50, input maxLength 100), Establishment Date (**required**, max today), Status (Active/Inactive, **required**), Vision/Mission/Description (500). Tabs Members / Activities (`activityType=2`) / Minutes of Meeting (`momType=2`). Member modal same as Commission (title "Add Member"/"Edit Member"; toast also on client delete). Export "Council Members".
3. **API**:
   * `POST DioceseGroupsandAssociation/GetMemberAndRoles` `{DioceseId, AllowPriestNun:1, AllowStaff:1}` (association support data, see 6).
   * `GET DioceseCouncilManagement/GetDioceseCouncilDetailsById?id` -> `{councilDetails, councilMembersDetails, mOMDetails}`.
   * `POST DioceseCouncilManagement/SaveDioceseCouncilDetails` `{UserId, name, status, Dioceseid, description, vision, mission, EstablishedDate, MemberIds, RoleIds, StartDate, EndDate, StatusIds, councilId}`; 200 "Saved successfully", 203 "Council Name already exists", 500 "Save failed".
4. **Backend**: controller -> `CouncilManagementService.SaveCouncilDetails(dto, Flag 1)` -> **`repository.SaveCouncilAndMemberDetails`** for both flags (`CouncilManagementService.cs:80-87`) -> `[Parish].[ManageCouncilDetails]` (the **parish** procedure) ActionId 1 (CouncilId=0) / 3, `@ParishId = 0` (not sent), `@DioceseId`:
   * Insert: duplicate check `Name=@Name AND IsDeleted=0 AND ParishId=@ParishId` -> with ParishId=0 the check spans **all dioceses' diocese-level councils** (DioceseId is not in the predicate) -> 203. Inserts `Parish.CouncilDetails (ParishId 0, DioceseId, Name, ..., AllowPriestNun/AllowStaff/AllowMember = 1, CouncilStatus, Vision, Mission)`; members into `Parish.CouncilMemberDetails (CouncilId, UserId, RoleId, StartDate, EndDate, Status)` (dates popped into DATETIME variables; '' becomes 1900-01-01 -> NULL by the CASE).
   * Update: same duplicate rule; `DELETE Parish.CouncilMemberDetails` + re-insert; sets `AllowPriestNun/AllowStaff/AllowMember = @param` (not sent -> **reset to 0**), `DioceseId=@DioceseId`, overwrites `CreatedBy`.
   * Get by id: ActionId 7 - parent (no IsDeleted/diocese filter), members (joined `dbo.Roles`, `dbo.UserDetails`, `dbo.Prefixes`, `EndDate='19000101'` shown as ''), and `Parish.MOMDetails` rows of that council (the diocese UI ignores them; diocese MOMs live in `Diocese.MOMDetails`).
   * **`[Parish].[SaveCouncilMembers]`**: referenced by `StroredProc.SaveCouncilMembers` and called in `CouncilManagementRepository.SaveCouncilDetails` (`:116`), but that repository method is **never called** (the only caller is commented out in `CouncilManagementService.cs:82`). The procedure does **not exist** in the old database (confirmed, `tools\cmin\q1.json`). Dead code, not a runtime failure of this page. Likewise `[Diocese].[ManageCouncilDetails]` (old `Diocese.CouncilMemberDetails` model) is reached only by `GetDefaultDioceseDetailsById` / `DeleteDioceseCouncilDetails` repo paths, and `[Diocese].[GetMemberByDioceseId]` by `GetMemberByDioceseIdAction`; their redux thunks exist (`redux/members/CouncilDetails/action/councilAction.js:24-42,120-140`) but **no page dispatches them**.
5. **Permissions**: none (route has no menu match).
6. **Defects**: cross-diocese duplicate-name check; Allow* flags reset on edit; diocese and parish councils share one table/procedure (only `ParishId=0` distinguishes); `new date()` in `AddMemberDetails.jsx:65`; imports `@/redux/members/councilDetails/...` (lower-case "c") while the folder is `CouncilDetails` - case-sensitive builds would fail; Yup 50 vs maxLength 100.

---

## 10. Minutes of Meeting tab - `minutesOfMeeting/index.jsx`

1. **Route**: rendered as the "Minutes of Meeting" tab (edit mode) of Association (momType 1), Council (2), Commission (3), Community (4). A route `mom-details` (`AppRouting.jsx:340`) renders it without props (momType/ministryId undefined -> broken list, Add URL with `null`) and nothing links to it -> orphan.
2. **UI**: **Add Minutes Of Meeting** (disabled when ministry Inactive); grid actions Edit, Delete (disabled when Inactive), View; single column Meeting Name; export disabled; client paging/search. Columns are memoised with `[]` so `ministryStatus` is captured at first render (buttons may stay enabled for Inactive ministries). No `UserAccessRight` check.
3. **API**: `GET MinutesOfMeeting/GetMinutesOfMeetingList?MinistryType&MinistryId&dioceseId&isFromDiocese=true`; `DELETE MinutesOfMeeting/DeleteMinutesOfMeeting` with a **JSON body** `{meetingId, dioceseId, isFromDiocese:true}`; toast "Deleted successfully".
4. **Backend**: `CHMS.API\Areas\Parish\Ministries\MinutesOfMeetingController.cs` -> `MinutesOfMeetingService` -> `MinutesOfMeetingRepository` chooses `[Diocese].[ManageDioceseMOMDetails]` when the client sends `IsFromDiocese=true`, else `[Parish].[ManageParishMOMDetails]`. List = ActionId 2 by `@MinistryType` (1 AssociationId, 2 CouncilId, 3 CommissionId, 4 CommunityId) + `DioceseId=@DioceseId` from `Diocese.MOMDetails`. Delete = ActionId 4: soft-deletes `Diocese.MOMDetails` (`ID` and `DioceseId` match), `Diocese.MOMActionItems`, `Diocese.MOMAttachments`; returns nothing when not found (-> "Failed"). Physical files are not deleted.
5. **Permissions**: none (UI or server).
6. **Defects**: orphan route; stale disabled state; diocese vs parish table selection controlled by a client flag.

## 11. Add/Edit Minutes Of Meeting - `minutesOfMeeting/AddMeeting.jsx`

1. **Route** `add-mom-details/:momType/:ministryId/:momId?from&esDate`; title "Add Minutes Of Meeting"/"Edit Minutes Of Meeting". Back/after save (1 s delay) -> owning edit page `?activeTab=2`.
2. **UI fields**:
   * Meeting Name - textbox, **required**, maxLength 100 (DB `MomName varchar(250)`, proc param 200).
   * Venue - textbox, maxLength 100.
   * Attendees - textbox, **required**, `NumbersOnly`, maxLength 4 (a number of participants, stored in `Participants varchar(250)`).
   * Start Date and Time - date-time picker, **required**, min = ministry establishment date, max now.
   * End Date and Time - **required**, must be > start ("End date and time must be greater than Start date and time"), max now.
   * Agenda, Proceedings (rich text).
   * Action Items table (dynamic rows): Action Items (text, maxLength 100), Responsible Person (dropdown = members of the ministry from `GetActvitiesSupportDataAsync` with `ActivityType=momType`), Deadline (date, min = start). **Add** row only when the last row is complete ("Please fill the all fields"); Delete row for rows > 0.
   * Remarks (rich text).
   * Attachments: **Upload Files** (hidden `<input type=file multiple accept=application/pdf>`); client rules: PDF only (by MIME), max 5 files, each < 3,000,000 bytes, duplicate names skipped; remove (x) per file (existing ones go to `deletedFiles`).
   * Save (disabled while submitting) / Cancel.
3. **API**:
   * `GET Activities/GetActvitiesSupportDataAsync` (responsible-person list).
   * `GET MinutesOfMeeting/GetMinutesOfMeetingById?MinistryType&MinistryId&MeetingId&dioceseId&isFromDiocese=true` -> `{objMeeting, objActionItems, objAttachments}`.
   * `POST MinutesOfMeeting/SaveMinutesOfMeeting` **multipart/form-data** (`[FromForm] MinutesOfMeetingDTO`): `MeetingId, AssociationId|CouncilId|CommissionId|CommunityId, MomName, venue, participants, startDate/endDate (YYYY-MM-DDTHH:mm:ss), Agenda, MinutesOfMeeting, Remarks, AttachmentDetails, ActionItems ("item|personId|MM/DD/YYYY" joined by "$"), attachmentFiles (files), dioceseId, isFromDiocese, deletedFiles (CSV of attachment ids), attachmentFileNames (CSV of stored names to delete)`. 200 "Saved successfully", -99 "Already exists", 500 "Unable to save".
4. **Backend** (`MinutesOfMeetingRepository.SaveMinutesOfMeeting`):
   * Files saved to **`{WebRootPath}//Attachments//MomAttachments`** (public static folder, `app.UseStaticFiles()`), name `{original}_{MM_dd_yyyy_hh_mm_ss}{ext}`; **no server-side extension, MIME or size check**; original names and stored names joined with "$"; the absolute folder path is stored in the DB (`UniqueFilePath`).
   * Every name in the client-supplied `AttachmentFileNames` is deleted with `File.Delete(Path.Combine(filePath, name))` **before** the DB call - no validation (path traversal: `..\..\` can delete any file the app pool can write).
   * `[Diocese].[ManageDioceseMOMDetails]` ActionId 1: duplicate = same `MomName` + same ministry + same `DioceseId` (excluding itself on update) -> -99; insert/update `Diocese.MOMDetails` (update also forces `Isdeleted=0` and `DioceseId=@DioceseId`, no ownership check); action items: when `@ActionItems != '||'` the old ones are hard-deleted and each `$` chunk is split with `PARSENAME(REPLACE(x,'|','.'),n)` into `Diocese.MOMActionItems (MomId, ActionItem, ResponsiblePerson, Deadline)`; `@DeletedFiles` -> `DELETE FROM Diocese.MOMAttachments WHERE ID IN (StringSplit(@deletedFiles))` (**not limited to this MomId**, parameter is **VARCHAR(20)**); new attachments into `Diocese.MOMAttachments (MomId, MomFilename, UniqueFilename, UniqueFilePath)`.
   * Get by id (ActionId 2 with MeetingId): meeting (the `DioceseId` filter is commented out), action items **INNER JOIN** `UserDetails ON UserId = CAST(ResponsiblePerson AS BIGINT)`, attachments.
5. **Permissions**: none.
6. **Defects**: (a) path traversal / arbitrary file delete; (b) attachments in web root, publicly downloadable without auth; (c) `@DeletedFiles VARCHAR(20)` truncates longer id lists - the truncated last id can hard-delete an **unrelated** attachment row, and the delete is not scoped to the meeting; (d) PARSENAME: an action item containing "." (or parts > 128 chars) becomes NULL/garbled; rows with no responsible person disappear on read (inner join); empty extra rows are stored as junk; (e) in edit mode `files` holds server objects (no `.type`), so adding a new file drops the existing ones from the UI list without marking them deleted, and existing objects are posted as "[object Object]" form fields; (f) get/update by id not diocese-scoped; (g) `Attendees` numeric only but column is text.

## 12. View Minutes Of Meeting - `minutesOfMeeting/ViewMeeting.jsx`

1. **Route** `view-mom-details/:momType/:ministryId/:momId?from=`; title "View Minutes Of Meeting". From the MOM tab (View) or from the Groups detail page (`from=groups`, Back = history back).
2. **UI**: Meeting Name, Venue, Attendees, Date (`MM/DD/YYYY @ hh:mm A To ...`), Agenda, Proceedings (HTML, unsanitised), Action Items table (#, Action Items, Responsible Person, Deadline; no paging), Remarks (HTML), Attachments as links `{api}/Attachments/MomAttachments/{attachmentName}` (new tab). **Export To PDF** icon. Back.
3. **API**: `GET MinutesOfMeeting/GetMinutesOfMeetingById?dioceseId&isFromDiocese=true&MeetingId`; `GET MinutesOfMeeting/PrintReport?MeetingId&IsFromDiocese=true` (blob, downloaded as "Minutes Of Meeting.pdf").
4. **Backend**: `PrintReport` (controller, `MinutesOfMeetingController.cs`) reads the meeting through the repository, builds an RDLC report `{WebRootPath}\RDLCReports\MinutesOfMeeting.rdlc` (AspNetCore.Reporting) with parameters and a `Dt_ActionItems` table, returns `application/pdf`; 500 on error. No diocese check (any `MeetingId`).
5. **Permissions**: none.
6. **Defects**: unscoped by-id read and PDF export (IDOR); XSS via HTML fields; leftover `console.log`.

---

## 13. Groups (my ministries) - `groups/MinistriesGroups.jsx`

1. **Route** `minitries-groups` (sic), title "Groups". Menu feature 39 exists but has **no ModuleRights rows** -> not in any menu (see 0.1); reached by URL or via Back/Cancel of pages opened from here.
2. **UI**: card grid (no table) of the ministries **the signed-in user is an active member of**: category badge (Commission / Council / Association / Communities), status badge, title (35 chars + tooltip), description (200 chars), Members count, Activities count; buttons **View** (-> `View-Ministries-Group-Details/{btoa(groupId)}/{btoa(categoryId)}`) and **Edit** (only when `chmsRoleId===1`, i.e. the user holds role 15 Director / 16 President / 17 Vice President in that group; disabled when not Active) -> the corresponding edit page with `?from=LTE=`. "No group data is available." when empty.
3. **API**: `GET DioceseMinistries/GetMemberMinistrieDetails?UserId&dioceseId&parishId=0`.
4. **Backend**: `DioceseMinistriesRepository.GetMemberMinistrieDetails` passes only `@UserId` to **`[Member].[FetchCouncilMembers]`**: derives `@DioceseId` from `dbo.UserDetails` of that user, UNION of `dbo.Commission`, `Parish.CouncilDetails` (`ParishId=0`), `Parish.AssociateGroup`, `dbo.Communities` where the user is an active member (Status 1) and the parent is not deleted; counts members and `dbo.Activties`; `CHMSRoleId` = 1 when the member's RoleId in (15,16,17).
5. **Permissions**: Edit button by in-group role (client-side); server trusts the `UserId` query value (anyone can list anyone's groups).
6. **Defects**: `dioceseId` expression has an operator-precedence bug (`DioceseId || GetUserList?.dioceseID > 0 ? ... : 0`, `MinistriesGroups.jsx:27-28`) - harmless because the proc ignores it; unreachable via menu.

## 14. Group details - `groups/ViewMinistriesGroupDetails.jsx`

1. **Route** `View-Ministries-Group-Details/:groupId/:catId` (only from Groups -> View). Header = group name, Establishment Date, status pill.
2. **UI**: Vision, Mission, Description; grids (export disabled, client paging) Group Members (Member+photo+role, Date of Joining, Date of Exit, Status), Group Activities (Title, Activity Date, Start Time, Organized By, Sponsored By, Expenses), Minutes of Meeting (View -> `view-mom-details/...?from=groups`, Meeting Name, Start Date, End Date). Back -> `/minitries-groups`.
3. **API**: `GET DioceseMinistries/GetMinistriesDetails?categoryId&dioceseId&groupId`.
4. **Backend**: `DioceseMinistriesRepository.GetMinistriesDetails` (all three params as **Int16**) -> `[Diocese].[FetchMemberMinistriesDetails]`: by `@CategoryId` reads the parent row + members from the matching table pair; activities from `dbo.Activties` by FK (diocese filter commented out); MOMs from `Parish.MOMDetails` when `@DioceseId=0`, else `Diocese.MOMDetails`.
5. **Permissions**: none.
6. **Defects**: no ownership check (any group id readable); Int16 parameters.

---

## 15. Institute Details - `instituteDetails/ViewInstituteDetails.jsx` (+ modal `AddInstituteDetails.jsx`)

1. **Route** `institute` (menu "Institutes", under the Parish Profile header), title "Institute Details".
2. **UI**: **Add Institute** (modal). Grid: actions Edit (modal, loads by id), Delete (disabled if read-only or `isReferred===1`); columns Institute Id (`instituteCode`), Institute Name, Manage By (Religious Men/Religious Women), Status (Active/"In Active"). Export "Institute Details". Modal "Add Institute"/"Edit Institute": Institute Id (code) - **required**, maxLength 15; Institute Name - **required**, maxLength 250, `LettersandSpecialOnly` keypress (letters, space and punctuation; digits blocked); Manage By - dropdown 1 Religious Men / 2 Religious Women, **required**; Status - 1 Active / 0 Inactive, **required**. Toasts: 200 "Saved successfully", -99 "Institute already exist" (name), 203 "Institute Id already exist" (code), delete 200 "Deleted successfully".
3. **API**: `GET Institution/GetDioceseInstitutes?dioceseId`; `GET Institution/GetDioceseInstituteById?InstituteId&DioceseId`; `POST Institution/SaveDioceseInstituteAsync` `{InstituteId, InstituteCode, InstituteName, IsActive, inCharge, DioceseId, CreatedBy}`; `DELETE Institution/DeleteDioceseInstituteAsync?dioceseId&instituteId`. (`InstituteAction.js` also contains parish-level thunks - `GetInstituteAsync`, `SaveInstituteAsync`, `SaveCouncilMemberAsync`, `GetInstituteByIdAsync`, `DeleteInstituteAsync` - that **no page in this app dispatches**.)
4. **Backend**: `CHMS.API\Areas\Parish\ChurchProfile\Institution\InstitutionController.cs` -> `InstitutionService` -> `InstitutionRepository` (`:38-110`):
   * `[Diocese].[GetInstituteNames]` (`@InstituteId` 0 = all): `Diocese.InstituteNames` `IsDeleted=0 AND DioceseId=@DioceseId`; `IsReferred` = a non-deleted `Parish.InstituteDetails` row with `DioceseInstituteId = InstituteId` (parishes attach their institute details to this master). By-id uses `QuerySingleAsync` (throws when not found).
   * `[Diocese].[SaveInstituteName]`: update when the id exists **for that diocese**, else insert; code unique per diocese -> **203**, name unique per diocese -> **-99**; sets `ManageBy=@Incharge`, overwrites `CreatedBy` on update.
   * `[Diocese].[DeleteInstituteName]`: if the id belongs to the diocese -> soft delete (`IsDeleted=1`) else 404 (-> "Failed"); **no referential check** on the server.
5. **Permissions**: UI `UserAccessRight===2`; server none.
6. **Defects**: delete guard only in UI (parish institute rows may be orphaned); name keypress blocks digits; `isEditMode = false` assignment to a prop (no effect).

## 16. Programs - `programDetails/ViewProgramDetails.jsx`, `AddProgramDetails.jsx`

1. **Routes** `view-program-details` (menu Ministries > Programs, title "Program Details"), `add-program-details`, `add-program-details/:programId` (title "Add Program"/"Edit Program").
2. **UI**:
   * List: **Add Program**; grid actions Edit, Delete (both disabled when read-only or `isReferred===1` - the proc never returns `IsReferred`, so never disabled by that), columns Name, Establishment Date, Vision, Mission, Status. Export "Program Details". Toast "Deleted successfully".
   * Form: Name (**required**, Yup max 50, input maxLength 100), Establishment Date (**required**, max today), Status (1 Pending / 2 Inprogress / 3 Completed, **required**), Vision/Mission/Description (maxLength 500). Edit mode shows one tab **Activities** (`activityType=6`, no establishment date passed). Save/Cancel (-> list or `/minitries-groups` when `from=-1`). Toasts 200 "Saved successfully", 500 = API `statusMessage`, -99 "Program Name already exists".
3. **API**: `GET ParishMinistries/GetProgramDetailsAsync?ParishId=0&RoleId&UserId&DioceseId` (list) and `?ParishId=0&RoleId&UserId&ProgramId` (by id, **no DioceseId**); `POST ParishMinistries/SaveProgramDetailsAsync` `{UserId, name, status, parishId:0, dioceseId, description, vision, mission, EstablishedDate, programId}`; `DELETE ParishMinistries/DeleteProgramDetailsAsync?ProgramId`.
4. **Backend**: parish controller `CHMS.API\Areas\Parish\Ministries\ParishMinistriesController.cs:158-205` -> `ParishMinistriesService` -> `ParishMinistriesRepository` (`:265-340`) -> `[dbo].[ManageProgramDetails]`:
   * ActionId 1: `dbo.ProgramDetails` `IsDeleted=0`, `ParishId` filter only when > 0, `DioceseId` filter only when > 0, `ProgramId` filter when > 0 -> the by-id call (no diocese) can read any program.
   * ActionId 2: duplicate name within the same parish/diocese scope -> -99; update by `ProgramId` only (no ownership check); insert `(DioceseId, ParishId=0, ..., IsActive=1, IsDeleted=0, CreatedBy=@UserId)`.
   * ActionId 3: soft delete by `ProgramId` (the `ParishId` condition is commented out); always 200.
5. **Permissions**: list UI `UserAccessRight===2`; server none.
6. **Defects**: unscoped by-id read/update/delete; `isReferred` never supplied (programs with activities can be deleted); Yup 50 vs maxLength 100; program Activities tab passes no `ministryEstablishmentDate` (URL `esDate=undefined`).

## 17. Diocese Calendar - `dioceseCalendar/index.jsx`

1. **Route** `diocese-google-calendar`; no card title. Menu feature 40 exists but has **no ModuleRights rows** -> not shown in any menu.
2. **UI**: an `<Iframe>` (react-iframe, 100% x 750px) of `settingsDetails.googleCalendarURL`; "No data available" when empty. No actions.
3. **API**: `GET Settings/GetSettingsbyIdAsync?DioceseId`.
4. **Backend**: `CHMS.API\Areas\Diocese\DioceseSettings\SettingsController.cs` -> `[Diocese].[GetDioceseSettingDetails]` (reads `Diocese.DioceseSetting` incl. `GoogleCalendarId`, `GoogleCalendarURL`, and `Diocese.BannerImages`). The URL is maintained on the General Settings page (outside this scope).
5. **Permissions**: none (no UserAccessRight use, no `[Authorize]`).
6. **Defects**: the guard `DioceseId > 0 || GetUserList?.dioceseID > 0 ? GetUserList?.dioceseID : 0 > 0` (`index.jsx:12-16`) has a precedence bug (works by accident); arbitrary URL from settings is framed without validation; unreachable via menu.

---

## 18. Cross-page defects summary (highest impact first)

1. **No server-side authentication/authorization** on any endpoint in scope; all scope ids (DioceseId, UserId, ParishId, IsFromDiocese) come from the client; most by-id reads/updates/deletes (activities, commissions, communities, associations, councils, MOMs + PDF, programs, group details) are not checked against the caller's diocese (IDOR).
2. **MOM attachment handling**: arbitrary file deletion via client-supplied `AttachmentFileNames` (path traversal), no server file-type/size validation, files in the public web root (`wwwroot\Attachments\MomAttachments`), absolute path stored in DB, `@DeletedFiles VARCHAR(20)` truncation can hard-delete unrelated attachment rows.
3. Diocese and parish data share tables (`Parish.AssociateGroup`, `Parish.CouncilDetails`, `dbo.Commission`, `dbo.Communities`, `dbo.ProgramDetails`, `dbo.Activties`, `dbo.AssociationProcessTrackingXref`) and in one case the same procedure (`[Parish].[ManageCouncilDetails]`, `[dbo].[ManageProgramDetails]`, `[dbo].[SaveActivties]`); the diocese/parish split relies on `ParishId=0` and, for most lists, only on parish rows having a NULL/0 `DioceseId` (not enforced). Council duplicate-name check is effectively global across dioceses.
4. `[Parish].[SaveCouncilMembers]` is referenced (`StroredProc.cs:62`, `CouncilManagementRepository.cs:116`) but does not exist in the DB; the calling method is dead code, the real save uses `[Parish].[ManageCouncilDetails]`. Other dead endpoints/procs in this area: `GetDefaultDioceseDetailsById`, `GetMemberByDioceseIdAction` (`[Diocese].[ManageCouncilDetails]`, `[Diocese].[GetMemberByDioceseId]`), `[dbo].[ManageCommunities]` ActionId 6, `MinutesOfMeeting` ActionId 3 (`SELECT *`).
5. CSV/delimiter protocols instead of typed lists: member lists (`System_PopString ','`), process descriptions joined by "," (breaks on commas), MOM action items via `PARSENAME` (breaks on "."), `OrganizedBy` CSV matched with `LIKE`.
6. Member lists are deleted and re-inserted on every save (no history, ids change); duplicate member+role prevented only in the browser.
7. Dapper parameters typed `DbType.Int16` for `GroupId`/`DioceseId`/`CategoryId` in `DioceseMinistriesRepository` and `DioceseGroupsAndAssociationRepository` (overflow above 32,767).
8. All lists are fetched whole and paged/sorted/searched in the browser.
9. Frontend bugs: `new date()` in three member modals; missing `Textbox` import in `AddAssociationProcess.jsx`; Yup rules on a non-existent field (program ministry); `LettersOnly` on `onKeyUp`; formatted `Expenses` "1,234.00" posted to a decimal (likely 400); Yup max 50 vs input maxLength 100 on names; case-mismatched import paths (`Commissions/`, `councilDetails/`, `MultiselectDropDown`, `texteditor`); stale memoised columns in the MOM tab; HTML fields rendered with `dangerouslySetInnerHTML` (stored XSS).
10. Orphan or unreachable routes: `view-activities/:groupId`, `mom-details`, `association-tracking/:AssociationId` (no links), `minitries-groups` and `diocese-google-calendar` (menu features without any ModuleRights rows).
11. Hard-coded role ids (15 Director, 16/17 for edit rights) and a wrong one (5 = Vicar General used as "Coordinator"); `SELECT RoleId, RoleName, *` in `[dbo].[ManageCommission]` ActionId 6.

---

## 19. Summary table

| Page | Endpoints | Procedures | Tables written | Tables read |
|---|---|---|---|---|
| Activities tab (`activities/index`) + ActivityDetails modal | GET Activities/GetActivitiesAsync; DELETE Activities/DeleteActvitiesAsync | dbo.GetActivties; dbo.DeleteActivties | dbo.Activties (soft delete) | dbo.Activties, dbo.UserDetails, Parish.CouncilDetails, Parish.AssociateGroup, dbo.Communities, Parish.BasicEcclesialCommunity, Parish.InstituteDetails, Diocese.InstituteNames, Parish.InstitutionDetails |
| Add/Edit Activity | GET Activities/GetActivitiesAsync; GET Activities/GetActvitiesSupportDataAsync; GET Activities/GetMinistryByMinistryType; POST Activities/SaveActvitiesAsync | dbo.GetActivties; dbo.GetActivtiesSupportData; dbo.SaveActivties | dbo.Activties (dbo.ActivityOrganizedBYXREF only for parish type -1) | dbo.Activties, Parish.AssociateGroupMember, Parish.CouncilMemberDetails, dbo.Commissioners, dbo.CommunityMembers, dbo.UserDetails, Parish.AssociateGroup, Parish.CouncilDetails, dbo.Commission, dbo.Communities |
| Commissions list | GET DioceseMinistries/GetCommissionList; DELETE DioceseMinistries/DeleteCommissionAsync | dbo.ManageCommission (2, 4) | dbo.Commission (soft delete) | dbo.Commission, dbo.Commissioners, dbo.UserDetails, dbo.Prefixes |
| Add/Edit Commission + member modal | GET DioceseMinistries/GetMemberAndRoles; GET DioceseMinistries/GetCommissionersAndCommissionAsync; POST DioceseMinistries/SaveCommission | dbo.ManageCommission (1, 3, 6, 7) | dbo.Commission, dbo.Commissioners (delete + insert) | dbo.Commission, dbo.Commissioners, dbo.UserDetails, dbo.Prefixes, dbo.Roles |
| Communities list | GET DioceseMinistries/GetCommunityList; DELETE DioceseMinistries/DeleteCommunityAsync | dbo.ManageCommunities (2, 4) | dbo.Communities (soft delete) | dbo.Communities, dbo.CommunityMembers, dbo.UserDetails, dbo.Prefixes |
| Add/Edit Community + member modal | GET DioceseMinistries/GetMemberAndRoles; GET DioceseMinistries/GetMemberAndCommunityAsync; POST DioceseMinistries/SaveCommunity | dbo.ManageCommission (6); dbo.ManageCommunities (1, 3, 7) | dbo.Communities, dbo.CommunityMembers (delete + insert) | dbo.Communities, dbo.CommunityMembers, dbo.UserDetails, dbo.Prefixes, dbo.Roles |
| Associations list | GET DioceseGroupsandAssociation/GetAssociateGroupList; DELETE DioceseGroupsandAssociation/DeleteGroupAsync | Diocese.ManageGroupAssociationDetails (2, 4) | Parish.AssociateGroup (soft delete) | Parish.AssociateGroup, Parish.AssociateGroupMember, dbo.UserDetails, dbo.Prefixes |
| Add/Edit Association + member, settings, process-view modals | POST DioceseGroupsandAssociation/GetMemberAndRoles; GET DioceseGroupsandAssociation/GetMemberAndGroupAsync; POST DioceseGroupsandAssociation/SaveGroup | Diocese.ManageGroupAssociationDetails (1, 3, 6, 7) | Parish.AssociateGroup, Parish.AssociateGroupMember (delete + insert) | Parish.AssociateGroup, Parish.AssociateGroupMember, dbo.AssociationProcessTrackingXref, dbo.UserDetails, dbo.Prefixes, dbo.Roles |
| Association Process Tracking (orphan) + add modal | GET GroupsAndAssociation/GetAssociationprocessTracking; POST GroupsAndAssociation/SaveGroupProcess | dbo.GetAssociationprocessTracking; dbo.SaveAssociationProcess | dbo.AssociationProcessTrackingXref | dbo.AssociationProcessTrackingXref, Parish.AssociateGroup |
| Council list | GET DioceseCouncilManagement/GetDioceseCouncilDetails; DELETE DioceseCouncilManagement/DeleteDioceseCouncilDetails | Diocese.GetDioceseCouncilDetails; Parish.ManageCouncilDetails (4) | Parish.CouncilDetails (soft delete) | Parish.CouncilDetails, Parish.CouncilMemberDetails, dbo.UserDetails, dbo.Prefixes |
| Add/Edit Council + member modal | POST DioceseGroupsandAssociation/GetMemberAndRoles; GET DioceseCouncilManagement/GetDioceseCouncilDetailsById; POST DioceseCouncilManagement/SaveDioceseCouncilDetails | Diocese.ManageGroupAssociationDetails (6); Parish.ManageCouncilDetails (1, 3, 7); (Parish.SaveCouncilMembers referenced, dead, missing) | Parish.CouncilDetails, Parish.CouncilMemberDetails (delete + insert) | Parish.CouncilDetails, Parish.CouncilMemberDetails, Parish.MOMDetails, dbo.UserDetails, dbo.Roles, dbo.Prefixes |
| Minutes of Meeting tab | GET MinutesOfMeeting/GetMinutesOfMeetingList; DELETE MinutesOfMeeting/DeleteMinutesOfMeeting | Diocese.ManageDioceseMOMDetails (2, 4) | Diocese.MOMDetails, Diocese.MOMActionItems, Diocese.MOMAttachments (soft delete) | Diocese.MOMDetails, Parish.AssociateGroup, Parish.CouncilDetails, dbo.Commission, dbo.Communities |
| Add/Edit Minutes of Meeting | GET Activities/GetActvitiesSupportDataAsync; GET MinutesOfMeeting/GetMinutesOfMeetingById; POST MinutesOfMeeting/SaveMinutesOfMeeting (multipart) | dbo.GetActivtiesSupportData; Diocese.ManageDioceseMOMDetails (1, 2) | Diocese.MOMDetails, Diocese.MOMActionItems (delete + insert), Diocese.MOMAttachments (insert, hard delete); files in wwwroot\Attachments\MomAttachments | Diocese.MOMDetails, Diocese.MOMActionItems, Diocese.MOMAttachments, dbo.UserDetails, member tables |
| View Minutes of Meeting | GET MinutesOfMeeting/GetMinutesOfMeetingById; GET MinutesOfMeeting/PrintReport | Diocese.ManageDioceseMOMDetails (2) | - | Diocese.MOMDetails, Diocese.MOMActionItems, Diocese.MOMAttachments, dbo.UserDetails (+ RDLC file) |
| Groups | GET DioceseMinistries/GetMemberMinistrieDetails | Member.FetchCouncilMembers | - | dbo.UserDetails, dbo.Commission, dbo.Commissioners, Parish.CouncilDetails, Parish.CouncilMemberDetails, Parish.AssociateGroup, Parish.AssociateGroupMember, dbo.Communities, dbo.CommunityMembers, dbo.Activties |
| Group details | GET DioceseMinistries/GetMinistriesDetails | Diocese.FetchMemberMinistriesDetails | - | same parent/member tables, dbo.Activties, dbo.UserDetails, Diocese.MOMDetails, Parish.MOMDetails |
| Institute Details + modal | GET Institution/GetDioceseInstitutes; GET Institution/GetDioceseInstituteById; POST Institution/SaveDioceseInstituteAsync; DELETE Institution/DeleteDioceseInstituteAsync | Diocese.GetInstituteNames; Diocese.SaveInstituteName; Diocese.DeleteInstituteName | Diocese.InstituteNames (soft delete) | Diocese.InstituteNames, Parish.InstituteDetails |
| Program Details list | GET ParishMinistries/GetProgramDetailsAsync; DELETE ParishMinistries/DeleteProgramDetailsAsync | dbo.ManageProgramDetails (1, 3) | dbo.ProgramDetails (soft delete) | dbo.ProgramDetails |
| Add/Edit Program | GET ParishMinistries/GetProgramDetailsAsync; POST ParishMinistries/SaveProgramDetailsAsync (+ Activities tab) | dbo.ManageProgramDetails (1, 2) | dbo.ProgramDetails | dbo.ProgramDetails |
| Diocese Calendar | GET Settings/GetSettingsbyIdAsync | Diocese.GetDioceseSettingDetails | - | Diocese.DioceseSetting, Diocese.BannerImages |
