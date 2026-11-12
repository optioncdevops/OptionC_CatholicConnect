# D. Ministries and Worship & Scheduling (Parish Portal)

Read-only legacy inventory for the migration. Scope: `pages/ministries/**`, `pages/activities/**`, `pages/worshipSchedule/**` of the old parish app, with their Redux files and backend controllers.

Abbreviations:
- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-parish\src`
- **BE** = `D:\Project\CHMS_SRC\Backend\OptionC_CHMS`
- **DB** = legacy database `optionccom_chms` (procedure texts read with `OBJECT_DEFINITION`, tables with the catalog views, read-only)
- **CTRL** = `BE\CHMS.API\Areas`, **REPO** = `BE\CHMS.Repository\Repository`

> Layout: section 0 cross-cutting facts; Part I Ministries (1.1 to 1.9); Part II Worship & Scheduling (2.1 to 2.8); 3 endpoint index; 4 database object index; 5 shared dependencies; 6 proposed mapping rows; 7 risks and questions; 8 not determined. Counts: 48 live routes (plus 3 commented commission routes), 112 controller actions examined (94 called by live pages, 18 not), 50 procedures, 42 tables.

---

## 0. Cross-cutting facts of the area

### 0.1 The ministry data model: several table pairs, not one table with a type

Each ministry kind has its own header table and its own member table. There is no common "ministry" table; the kind is a number passed by the pages (`activityType` / `momType` / `CategoryId` / `ActivityFor`).

| Kind (UI name) | Type no. | Header table (rows) | Member table (rows) | Name-unique rule | Status column |
|---|---|---|---|---|---|
| Association ("Groups and Associations") | 1 | `Parish.AssociateGroup` (36) | `Parish.AssociateGroupMember` (81) | `GroupName` per `ParishId`, not deleted | `AssociationStatus` 1 Active, 2 Inactive |
| Council | 2 | `Parish.CouncilDetails` (36) | `Parish.CouncilMemberDetails` (65) | `Name` per `ParishId`, not deleted | `CouncilStatus` 1 / 2 |
| Commission (menu deleted) | 3 | `dbo.Commission` (24, shared with the diocese portal: `ParishId` / `DioceseId`) | `dbo.Commissioners` (30) | `CommissionName` per parish | `CommissionStatus` |
| Community | 4 | `dbo.Communities` (29, shared with the diocese portal) | `dbo.CommunityMembers` (38) | `CommunityName` per parish | `CommunityStatus` 1 / 2 |
| Base Community (BEC) | 5 | `Parish.BasicEcclesialCommunity` (15) | none: membership is `Parish.Families.BECId` (and `dbo.UserDetails.BEC`) | `CommunityName` per parish | `ActiveStatus` 1 / 2 |
| Program | 6 | `dbo.ProgramDetails` (25) | none | `Name` per parish | `Status` 1 Pending, 2 Inprogress, 3 Completed |
| Institute / Institution | 7 / 8 | `Parish.InstituteDetails`, `Parish.InstitutionDetails` (area B) | area B | - | - |
| Church activity (no ministry) | -1 | - | - | - | - |

- The four member tables have the same shape: `(MemberId, {Parent}Id, UserId, RoleId, DateofJoining, DateofEnding, Status, InsertedOn, UpdatedOn, IsDeleted)`; council uses `StartDate` / `EndDate`. Member `Status`: 1 Active, 2 Inactive, 3 Exit.
- **Every save deletes all member rows of the ministry and re-inserts them** from five comma-separated lists (`MemberIds`, `RoleIds`, joining dates, exit dates, statuses) consumed in a `WHILE` loop with `dbo.System_PopString`. Member ids therefore change on every save; nothing is transactional (`Parish.ManageCouncilDetails`, `Parish.ManageGroupDetails`, `Parish.ManageCommunities`, `Parish.ManageCommission`).
- No table of the area has a foreign key, a secondary index or a trigger (section 4).

### 0.2 Office-bearer roles: `dbo.Roles` with `TypeId = 3`, not `dbo.ManagementRoles`

- The role drop-down of every member dialog comes from `SELECT RoleId, RoleName FROM dbo.Roles WHERE TypeId = 3 AND (ParishId = @ParishId OR ISNULL(ParishId,0) = 0)` (`Parish.ManageGroupDetails` action 6). Rows: 15 Director, 16 President, 17 Vice President, 18 Coordinator, 19 Secretary, 20 Asst.Secretary, 21 Tresurer (spelling as stored), 22 Member. All have `ParishId = 0` (global).
- `dbo.ManagementRoles` (9 rows: 1 Director ... 8 Member, 9 "Coordinator's Role" with `DioceseId = 8`) is an older copy of the same list. In this area it is read only by `Parish.ManageCouncilDetails` action 6, and no repository method calls that action. **`dbo.ManagementRoles` is not used by the ministry pages.** It is still referenced by procedures of other areas (`Parish.GetInstituteDetailsById`, `Parish.GetInstitutionDetailsById`, `Parish.GetInstiuteSupportData`, `Parish.GetTagReportData`, `dbo.GetParishProfile`, from `sys.sql_expression_dependencies`), so its fate is decided with area B.
- Hard-coded ids in SQL: list grids show "Director" = members with `RoleId = 15` and (associations, communities) "Coordinator" = `RoleId = 18`. `Parish.ManageCouncilDetails` action 2 still uses `RoleId = 1` (the `ManagementRoles` id) but that action is not called.
- The same `dbo.Roles` table holds the login roles (1 Admin, 6 Pastor, 7 Staff, 10 Member ...); `TypeId` separates them.

### 0.3 Candidate members

`GroupsAndAssociation/GetMemberAndRoles` (POST) is the member lookup of council, association, BEC and (through a copy) community dialogs. `Parish.ManageGroupDetails` action 6 returns `dbo.UserDetails` rows with `IsActive = 1`, not deleted, `ParishId = @ParishId` and **`CHMSRoleId IN (6, 10)`** (pastor and parishioners) with the profile image file name. The `AllowPriestNun` / `AllowStaff` / `AllowMember` flags are sent by the pages and stored on the header rows, but **the procedure ignores them**. The community copy (`Parish.ManageCommunities` action 6) returns every active user of the parish.

### 0.4 Activities and minutes of meeting hang on any ministry kind

- `dbo.Activties` (table name misspelled) has one nullable id column per kind: `GroupId`, `CouncilId`, `CommissionId`, `CommunityId`, `BECId`, `ProgramId`, `InstituteId`, `InstitutionId`, plus `ActivityFor` (the type number, -1 = church activity). Church activities (-1) store their organisers in `dbo.ActivityOrganizedBYXREF` (21 rows) parsed from tokens `COU{id}`, `GRP{id}`, `COM{id}`; ministry activities store a comma-separated list of user ids in `Activties.OrganizedBy`.
- `Parish.MOMDetails` (14 rows) has `CouncilId`, `AssociationId`, `CommissionId`, `CommunityId` only: minutes exist for types 1 to 4, not for BEC or programs. Children: `Parish.MOMActionItems` (11), `Parish.MOMAttachments` (1).
- The routes carry the kind and the parent id encrypted: `add-parish-activities/:activityType/:ministryId/:activitiesId`, `add-mom-details/:momType/:ministryId/:momId`.

### 0.5 Scope, identity and permissions

- **Ids in the URL** are "encrypted" by `useEncryption` (client-side, reversible; `MA==` in menu URLs is base64 of `0`). It is obfuscation, not protection.
- **Parish scope and the acting user always come from the browser**: `ParishId` and `UserId` are read from the `login` Redux slice or from `GetUserList` (decrypted `localStorage`, `FE\constant\Common.jsx`) and sent as query or body fields. No endpoint of the area reads them from the token.
- **Server authorization per controller:**

  | Controller | Attribute | Effect |
  |---|---|---|
  | `CouncilManagementController`, `BasicEcclesialCommunityController`, `MinutesOfMeetingController`, `ParishMinistriesController`, `DailyReadingController`, `TeamsAndRolesController`, `DioceseMinistriesController` | none found by the search for `[Authorize` / `[AllowAnonymous]` in the files | anonymous (the API has no fallback policy, inventory A); the search covered every controller file of the area and returned only the lines listed in the next rows |
  | `ActivitiesController` (`:18`), `GroupsandAssociationController` (`:22`), `LiturgyCalendarController` (`:26`), `WorkshipServiceController` (`:19`) | `[Authorize]` **commented out** | anonymous |
  | `MassScheduleController` (`:24`, `:88`) | `[AllowAnonymous]` | anonymous, including save and delete |
  | `MassRequestController` (`:19`), `RehearsalController` (`:18`), `SongLibraryController` (`:21`), `WorkshipServiceItemController` (`:18`) | `[Authorize(JwtBearer)]` | token required; still no role or parish check |

- **Rights in the pages.** List pages read `UserAccessRight` from `useMenuDetails()` (`FE\hooks\useMenuDetails.js`): value 2 (read only) disables Add / Edit / Delete; any other value gives full access. Add / edit pages do not check the right, so a read-only user can open the URL and save. Only the `dashboard` route is wrapped by `PrivateRoutes` with a menu name (`FE\appRoutes\AppRouting\AppRouting.jsx:300`); the others need only a token in `localStorage`.
- **Single-record reads and deletes take a bare id** (`GetCouncilDetailsById?id`, `DeleteCouncilDetails?id`, `DeleteGroupAsync?GroupId`, `DeleteCommunityAsync?GroupId`, `DeleteBasicEcclesialCommunity`, `DeleteProgramDetailsAsync`): no parish filter in the procedure, so any id of any parish can be read or soft-deleted (IDOR), anonymously on the unprotected controllers.
- **Menu visibility.** The sidebar procedures (`Parish.UserAuthentication`, `dbo.FetchRoleBaseMenus`) filter on `isDelete` and on `Parish.ModuleRights`, **not** on `ShowinUserRight` (checked with `sys.sql_modules`: neither text contains the column). `ShowinUserRight = 0` (features 59, 89, 92, 93) only means the feature is not listed on the User Rights page, so an administrator cannot grant or deny it; the entry still shows in the sidebar when a `ModuleRights` row exists (rights rows per `0_menu.md`: 89, 92, 93 have Read/Write for all eight roles; 59 only for Member). Feature 41 (Commissions) has `isDelete = 1` and is never shown.

### 0.6 Shared UI behaviour and messages

- Grids are `CommonDataTable` / `Table` (MaterialReactTable): the whole list is fetched in one call; search, sort, filter and paging are client-side; toolbar Export to Excel / PDF / Print with the `excelname` given per page. No server paging anywhere in the area.
- Standard texts: required = "This field is required"; delete confirmation = "Are you sure to delete this record?"; success = "Saved successfully" / "Deleted successfully"; duplicate = "{X} Name already exists". They are built in the UI from the status code (200 success, 203 or -99 duplicate), not taken from the API.
- Controllers catch every exception and return HTTP 200 with an empty result; repositories log with `ErrorLog().WriteLog` and continue.
- All procedures of the area run `SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED`; none opens a transaction although many write several tables (the `CATCH` blocks test `@@TRANCOUNT` but no `BEGIN TRANSACTION` exists).

### 0.7 External calls and side effects of the area

- **No Google Calendar or other external HTTP call exists in the area** (search for `googleapis`, `gapi`, `google`, `http` in the three page folders and their Redux files: only the SVG namespace matched). Both calendars are the local FullCalendar component (`FE\pages\activities\CalendarView.jsx:6`, `FE\pages\worshipSchedule\liturgy_calender\calender\index.jsx:2`).
- Cross-database read: the liturgy calendar procedure reads `optionccom.Content.SaintOfDay` (2.2).
- Files: minutes-of-meeting PDF attachments under `wwwroot/Attachments/MomAttachments`; the liturgy reading Excel import under `wwwroot` (an Acutis function, not called by the parish app). The song library has **no** files (a link and lyrics text, 2.6).
- PDF: `MinutesOfMeeting/PrintReport` renders `wwwroot\RDLCReports\MinutesOfMeeting.rdlc` (RDLC `LocalReport`).
- Mail: none from the ministries pages. One in worship: the mass request approval / rejection mail (2.7), sent when the request is approved or rejected on the Administration page.

---

# Part I. Ministries

Menu group 39 "Ministries" (a heading). Sidebar entries: 40 Council, 42 Associations, 43 Communities, 102 Groups, 44 Base Community, 106 Programs, 98 Activities. 41 Commissions is deleted.

## 1.1 Council

| | |
|---|---|
| Routes | `council` -> `pages/ministries/councilDetails/ViewCouncilDetails.jsx`; `add-council-members` and `add-council-members/:councilid` -> `AddcouncilDetails.jsx` (member dialog `AddMemberDetails.jsx`) |
| Menu | FeatureID 40 "Council" |
| Access | token only; read-only right (2) disables Add / Edit / Delete on the list (`ViewCouncilDetails.jsx:96,154`) |

**List.** Columns: actions (Edit, Delete), Name, Establishment Date, Director (members with role 15, "Prefix Last, First", comma-joined), Members (count of active members), Status (Active / Inactive). Add button "Add Council" navigates to `/add-council-members`. Delete asks "Are you sure to delete this record?" and calls `CouncilManagement/DeleteCouncilDetails`.

**Form fields** (`AddcouncilDetails.jsx:280-327`):

| Field | Control | Required | Limit | Notes |
|---|---|---|---|---|
| Name (`txtCouncilName`) | text | yes | Yup max 50 "Maximum 50 characters are allowed"; input `maxLength` 100; column `varchar(100)` | duplicate -> 203 "Council Name already exists" |
| Establishment Date | date | yes | | default today; sent `MM/DD/YYYY` |
| Status | select 1 Active / 2 Inactive | yes | | default Active. When the saved status is Inactive, Add / Edit / Delete of members, activities and minutes are disabled (`CouncilStatus`, `:94`) |
| Vision, Mission, Description | textarea | no | 500 each | |

**Tabs below the form:** Members, Activities (`ViewActivities activityType={2}`), Minutes of Meeting (`ViewMinutesOfMeeting momType={2}`). Activities and minutes need a saved council (the id is -1 / empty in add mode).

**Member dialog** (`AddMemberDetails.jsx:60-104`): Member (select, required, from `GetMemberAndRoles`), Role (select, required), Date of Joining (required, default = establishment date or today), Date of Exit (optional), Status (1 Active, 2 Inactive, 3 Exit; required). Rules: setting an exit date forces status Exit; choosing Exit without a date sets the date to today; choosing another status clears the exit date (`:133-160`). Duplicate member + role in the local list -> "Member already assigned to this role" (reducer code -97). Members are kept in Redux and only written when the form is saved. Member grid: Member (photo from `{api}/Attachments/profile/{file}`, name, role), Date of Joining, Date of Exit, Status; export name not set here.

**Save payload** (`CouncilManagement/SaveCouncilDetails`, POST JSON): `UserId, name, status, parishId, description, vision, mission, EstablishedDate, councilId, MemberIds, RoleIds, StartDate, EndDate, StatusIds` (five comma lists). Result: 200 -> toast "Saved successfully" and back to `/council` (or `/minitries-groups` when opened with `?from=` -1); 203 -> "Council Name already exists"; -99 -> the API message.

**API and backend chain**

| Call | Chain | Notes |
|---|---|---|
| `CouncilManagement/GetCouncilDetails?ParishId` GET | `CouncilManagementController:34` -> service `GetCouncilDetails(0, ParishId)` -> `CouncilManagementRepository:33` -> `Parish.GetCouncilDetails` | list; filter `IsDeleted = 0 AND ParishId = @ParishId AND DioceseId = 0`; correlated subqueries per row, `FOR XML PATH` name list |
| `CouncilManagement/GetCouncilDetailsById?id` GET | `:71` -> repo `:239` -> `Parish.ManageCouncilDetails` action 7 | 3 result sets: header, members (role name from `dbo.Roles`), minutes of the council. No parish filter |
| `CouncilManagement/SaveCouncilDetails` POST | `:56` -> service `:75` -> repo `SaveCouncilAndMemberDetails:392` -> `Parish.ManageCouncilDetails` action 1 (insert) or 3 (update) | see defects C-1, C-2 |
| `CouncilManagement/DeleteCouncilDetails?id` DELETE | `:101` -> repo `:292` -> `Parish.ManageCouncilDetails` action 4 | soft delete (`IsDeleted = 1`), members kept, always 200 |
| `GroupsAndAssociation/GetMemberAndRoles` POST `{ParishId, AllowPriestNun:1, AllowStaff:0, AllowMember:1}` | `GroupsandAssociationController:84` -> repo `:108` -> `Parish.ManageGroupDetails` action 6 | member and role lookups (0.2, 0.3) |
| `CouncilManagement/GetMemberByParishIdAction?ParishId&UserParishId` GET | `:116` -> repo `:368` -> `Parish.ManageCouncilDetails` action 5 with `@MissionParishId` | dead: fired only when a `ddlParish` field has a value, and the form has no such field (`AddMemberDetails.jsx:107-116`); the procedure has no `@MissionParishId` parameter, so the call would fail and return an empty list |

**Defects**
- C-1 Update path does not send `AllowPriestNun/AllowStaff/AllowMember` (`REPO\CouncilManagementRepository.cs:392-424`), and the procedure writes the parameters' defaults: the three flags are reset to 0 on every edit. Insert hard-codes 1, 1, 1.
- C-2 Update sets `CreatedBy = @CreatedBy` (the creator is overwritten by the editor); there is no `UpdatedBy`.
- C-3 Name length: Yup 50, input 100, column 100.
- C-4 `CouncilManagement/GetDefaultParishDetailsById` (`REPO:125`) calls the procedure with **action 4 = delete** (with `@CouncilId` 0, so nothing is deleted) and expects two lookup lists; the thunk exists (`councilAction.js:67`) but no page dispatches it. Dead and wrong.
- C-5 Delete does not check activities or minutes; the `IsReferred` flag returned by the list is not used to block it.
- C-6 `CouncilManagementController` also exposes `GetMOMDetails`, `SaveMOMDetails`, `GetMOMDetailsById`, `DeleteMOMDetails`, `GetMinistryDetailsById` (older minutes API on `Parish.ManageParishMOMDetails`); the parish app calls none of them (it uses `MinutesOfMeeting/*`).

## 1.2 Associations ("Groups and Associations") and the association process tracking

| | |
|---|---|
| Routes | `groups-association` -> `groupandassociation/ViewGroupandAssociation.jsx`; `add-group-association`, `edit-group-association/:groupid` -> `AddGroupandAssociation.jsx` (dialogs `AddGroupMember.jsx`, `AssociationSetting.jsx`, `ViewAssociationprocess.jsx`); `association-tracking/:AssociationId` -> `AssociationProcessTracking.jsx` (dialog `AddAssociationProcess.jsx`) |
| Menu | FeatureID 42 "Associations" |

**List.** Columns: actions, Name, Establishment Date, Director (role 15), Member (active count), Status. Same buttons and delete flow as council (`GroupsAndAssociation/DeleteGroupAsync?GroupId`).

**Form.** Same fields and rules as council (Name required, Yup max 50, input 100; Establishment Date; Status Active / Inactive; Vision, Mission, Description 500), same member dialog, tabs Members (export "Association Members List"), Activities (`activityType={1}`), Minutes of Meeting (`momType={1}`). Page title "Add Association" / "Edit Association". Payload of `GroupsAndAssociation/SaveGroup` (POST): group fields + the five member lists + `AllowPriestNun, AllowStaff, AllowMember`.

**API and backend chain** (`GroupsandAssociationController` -> `GroupsAndAssociationService` -> `GroupsAndAssociationRepository` -> `Parish.ManageGroupDetails`):

| Call | Action | Notes |
|---|---|---|
| `GroupsAndAssociation/GetAssociateGroupList?ParishId` GET | 2 | list with Director (15) and Coordinator (18) name lists, `MemberCount`, `IsReferred` |
| `GroupsAndAssociation/SaveGroup` POST | 1 insert / 3 update (chosen from `GroupId`) | 200 / 203 duplicate name in the parish |
| `GroupsAndAssociation/DeleteGroupAsync?GroupId` DELETE | 4 | soft delete, no parish filter |
| `GroupsAndAssociation/GetMemberAndRoles` POST | 6 | lookups; second result set is `SELECT RoleId AS Id, RoleName AS value, * FROM dbo.Roles` |
| `GroupsAndAssociation/GetMemberAndGroupAsync?GroupId` GET | 7 | header (+ the active process title and description) and members |

**Association process tracking (hidden workflow, dormant).**
- Model: `dbo.AssociationProcessTrackingXref (AssociationProcessTrackingId, AssociationProcessTitle varchar(300), AssociationProcessDescription varchar(max) HTML, AssociationProcessYear, ParishId, DioceseId, GroupId, IsActiveProcess, IsDelete, CreatedBy, ...)`. **0 rows** in the legacy database. Rows with `GroupId = -1` are meant to be the default template shown when a group has no process.
- It is not a step / status workflow: a group has a list of free-text "processes" (title + rich-text description), exactly one of them marked active (`IsActiveProcess`); the active one is returned with the group (`ManageGroupDetails` action 7) for display.
- Page `AssociationProcessTracking.jsx`: cards, one per process, with menu Edit / Delete (Delete only when not active), a way to mark one as active (`updateProcessActive`), "Add Association Process" dialog (Title required, Yup max 50, input max 150; Description rich text required). All edits stay in Redux; Save sends four comma-joined lists to `GroupsAndAssociation/SaveGroupProcess` (`AssociationProcessTrackingIds, Titles, Descriptions, IsActiveProcess`), then navigates back.
- Backend: `GetAssociationprocessTracking` -> `dbo.GetAssociationprocessTracking`; `SaveGroupProcess` -> `dbo.SaveAssociationProcess` (marks rows not in the id list deleted, then insert or update in a `WHILE` loop); `DeleteGroupProcessAsync` -> `dbo.DeleteAssociationProcess` (not called by the parish app: delete is local, then saved).
- **Reachability: none.** No page navigates to `association-tracking/...` (search for `association-tracking`: only the route). In `AddGroupandAssociation.jsx` the header button that opened the settings dialog is commented out (`:402-413`), and nothing sets `isOpen.ProcessView`, so `AssociationSetting` (Allow Priest/Nun, Allow Staff, Allow Member radios) and `ViewAssociationProcess` never open. The feature can only be reached by typing the URL.
- Defects: titles and HTML descriptions are joined with commas, so any comma in a description breaks the split (`AssociationProcessTracking.jsx` submit; `dbo.SaveAssociationProcess`); the description is rendered with `dangerouslySetInnerHTML` (`ViewAssociationprocess.jsx:33`, stored XSS).

**Defects (associations)**
- A-1 `AllowPriestNun / AllowStaff / AllowMember` are stored but never applied to the member lookup (0.3).
- A-2 `SELECT *` in the role lookup returns every `dbo.Roles` column to the browser.
- A-3 Same delete-and-reinsert member handling, no transaction (0.1).

## 1.3 Communities

| | |
|---|---|
| Routes | `communities` -> `communities/ViewCommunities.jsx`; `add-communities`, `edit-communities/:groupid` -> `AddCommunities.jsx` (dialog `AddCommunityMembers.jsx`) |
| Menu | FeatureID 43 "Communities" |

A copy of the association pages (the two form files differ only in names). List columns: actions, Name, Establishment Date, Director, Member, Status; export "Communities Details". Form: Name, Establishment Date, Status, Vision, Mission, Description; tabs Members, Activities (`activityType={4}`), Minutes of Meeting (`momType={4}`).

| Call | Procedure action | Notes |
|---|---|---|
| `ParishMinistries/GetCommunityList?ParishId` GET | `Parish.ManageCommunities` 2 | list |
| `ParishMinistries/SaveCommunity` POST | 1 / 3 | writes `dbo.Communities` (`DioceseId = 0`, `IsActive = 0`) and `dbo.CommunityMembers`; 200 / 203 |
| `ParishMinistries/DeleteCommunityAsync?GroupId` DELETE | 4 | soft delete |
| `ParishMinistries/GetMemberAndRoles?ParishId` GET | 6 | every active user of the parish; roles `dbo.Roles TypeId = 3 AND (dioid = @ParishId OR ParishId = 0)` (compares a diocese column with a parish id) |
| `ParishMinistries/GetMemberAndCommunityAsync?GroupId` GET | 7 | header and members |

Chain: `ParishMinistriesController` -> `ParishMinistriesService` -> `ParishMinistriesRepository` (DTO types reused from the diocese: `DioceseGroupsAndAssociationDTO`, `DioceseAssociateGroupList`).

## 1.4 Commissions (dead)

- Files `commissions/ViewCommission.jsx`, `AddCommisions.jsx`, `AddCommissioners.jsx` and `redux/ministries/commissions/**` are imported by `AppRouting.jsx:80-81`, but the three routes are commented out (`AppRouting.jsx:580-582`) and feature 41 has `isDelete = 1`. **Confirmed dead in the parish app.**
- Leftovers that still point to it: `MinistriesGroups.jsx` navigates to `/edit-commission/...` for category 3 (falls to the `*` route), the Activities "Ministry Type" list offers "Commission", `Parish.FetchMemberMinistriesDetails` unions commissions, and `ParishMinistries/{SaveCommission, GetCommissionList, DeleteCommissionAsync, GetCommissionersAndCommissionAsync}` (`Parish.ManageCommission`) remain callable.
- `dbo.Commission` holds 24 rows and `dbo.Commissioners` 30 (parish and diocese rows together; the split was not counted).

## 1.5 Base Community (BEC)

| | |
|---|---|
| Routes | `basic-ecclesial-community` -> `basicEcclesialCommunity/BasicEcclesialCommunity.jsx`; `add-basic-ecclesial-community[/:basicEcclesialCommunityId]` -> `AddBasicEcclesialCommunity.jsx` |
| Menu | FeatureID 44 "Base Community" |

**List** ("Base Community Details"): actions, Community Name, Area Covered, President Name, Date Established; export "Base Community Details".

**Form:** Community Name (required, Yup max 50, input 100; duplicate -> -99 "Community Name already exists"), Area Covered (required, input 250, column parameter `varchar(200)`), President Name (text with a hidden `PresidentId`; lookup = family heads of this BEC from `GetBasicEcclesialCommunitySupportData`), Date Established (required), Status (Active / Inactive, required), Description (500 in the input, `varchar(250)` parameter). Below (edit mode): grid of families ("Base Community Families List": Family Name, Head of Family, Family Members), grid of members ("Base Community Members List": Family Name, Member Name, Gender, Marital Status) and the Activities tab (`activityType={5}`). No minutes of meeting.

| Call | Chain / procedure | Notes |
|---|---|---|
| `BasicEcclesialCommunity/GetBasicEcclesialCommunity?ParishId` GET | `Parish.BasicEcclesialCommunityDetails` action 1 | list with `IsReferred` (families, users or activities exist) |
| `BasicEcclesialCommunity/GetBasicEcclesialCommunityById?BasicEcclesialCommunityId&ParishId` GET | action 3 | header, families of the BEC, members of those families |
| `BasicEcclesialCommunity/SaveBasicEcclesialCommunity` POST | `Parish.SaveBasicEcclesialCommunityDetails` | insert or update; -99 when the name exists in the parish |
| `BasicEcclesialCommunity/DeleteBasicEcclesialCommunity?BasicEcclesialCommunityId` DELETE | action 2 | soft delete + `ActiveStatus = 2`; **203 when a user has `UserDetails.BEC` = this id** (the only delete in the area with a usage rule); families (`Families.BECId`) are not checked |
| `BasicEcclesialCommunity/GetBasicEcclesialCommunitySupportData?ParishId&BECId` GET | `Parish.BasicEcclesialCommunitySupportData` | active family heads of the BEC |

Membership is not edited here: a family is put in a BEC on the family form (area C, `Parish.Families.BECId`).

Defects: length mismatches above; `dbo.CommunityType` (0 rows) is joined for a type name that can never exist; the list joins `dbo.Activties` and so repeats a BEC once per activity unless grouped (to be confirmed with the full text when the procedure is redesigned).

## 1.6 Groups (the signed-in user's ministries)

| | |
|---|---|
| Routes | `minitries-groups` -> `groups/MinistriesGroups.jsx`; `View-Ministries-Group-Details/:groupId/:catId` -> `ViewMinistriesGroupDetails.jsx` |
| Menu | FeatureID 102 "Groups" |

**Purpose.** Cards of the ministries in which the signed-in user is an active member (councils, commissions, associations, communities of his parish), each with status, member count and activity count. A card opens the read-only detail (three grids: members "Group_Members", activities "Group_Activities", minutes "Minutes_Of_Meeting" with a View link to `view-mom-details/...?from=groups`). The card's edit icon opens the edit form of the kind with `?from=-1` so that Save / Cancel return here. Category numbers on this page: 1 association, 2 council, 3 commission (broken link, 1.4), 4 community.

| Call | Chain / procedure | Notes |
|---|---|---|
| `DioceseMinistries/GetParishMemberMinistrieDetails?UserId&parishId&dioceseId=0` GET | `DioceseMinistriesController:187` -> `DioceseMinistriesRepository:309` -> `Parish.FetchMemberMinistriesDetails(@userId)` | four `UNION` branches; the parish is looked up from the user id, the `parishId` argument is unused |
| `DioceseMinistries/GetMinistriesDetails?categoryId&groupId&dioceseId=0` GET | `:176` -> repo `:283` -> `Diocese.FetchMemberMinistriesDetails(@GroupId, @DioceseId, @CategoryId)` | header, members, activities, parish minutes and diocese minutes of one ministry; no membership or parish check |

These are the only `DioceseMinistries` actions the parish app calls. Defects: any `UserId` / `groupId` can be passed (anonymous controller); who may edit a ministry from the card is not restricted to its office bearers (the edit icon rule in the card markup was not analysed further: **not determined**, the card body beyond `MinistriesGroups.jsx:95` was not read).

## 1.7 Programs

| | |
|---|---|
| Routes | `view-program-details` -> `programDetails/ViewProgramDetails.jsx`; `add-program-details[/:programId]` -> `AddProgramDetails.jsx` |
| Menu | FeatureID 106 "Programs" (legacy rights: Read Only for Associate and Assistant Pastor) |

**List** ("Program Details"): actions, Name, Establishment Date, Vision, Mission, Status; export "Program Details". **Form:** Name (required, Yup max 50, input 100; duplicate -> -99 "Program Name already exists"), Establishment Date (required), Status (1 Pending, 2 Inprogress, 3 Completed; required), Vision, Mission, Description (500). Below: Activities tab with `activityType={6}`; an activity of a program must also choose a Ministry Type and a Ministry (1.8). No members, no minutes.

| Call | Procedure `dbo.ManageProgramDetails` | Notes |
|---|---|---|
| `ParishMinistries/GetProgramDetailsAsync` GET (`ParishId`, optional `ProgramId`) | action 1 | list or one row |
| `ParishMinistries/SaveProgramDetailsAsync` POST | action 2 | insert / update, duplicate name per parish |
| `ParishMinistries/DeleteProgramDetailsAsync` DELETE | action 3 | soft delete by id only (the parish filter is commented out) |
| (not exposed) `GetProgramDetailsSupportDataAsync` | action 4 | repository method `ParishMinistriesRepository:343`, no controller action |

`dbo.ProgramDetails` is shared with the diocese (`DioceseId`, `ParishId`). `dbo.Program` (28 rows) is a different table (study programs of priests, Diocese inventory B).

## 1.8 Activities (church activities and ministry activities)

| | |
|---|---|
| Routes | `parish-activities` -> `pages/activities/index.jsx` (`CalendarView.jsx`, `ActivityDetails.jsx`); `add-parish-activities/:activityType/:ministryId/:activitiesId` -> `AddActivities.jsx`. The same list component is embedded as a tab in council, association, community, BEC and program forms |
| Menu | FeatureID 98 "Activities" |
| Related | `parish-activities-view` (dashboard widget page, area A) reads the same data |

**Standalone page (`activityType = -1`).** Toggle Calendar / Grid (`?view=`; calendar by default). Calendar = FullCalendar with a category filter (All, Church activities, Group association, Council, Community, Base Community, Institute, Institution); it shows the activities of **all** kinds of the parish (`Activities/GetActivitiesCalendarAsync`), clicking one opens `ActivityDetails`. Grid = church activities only. Members (role 10) do not get the Add button (`index.jsx:80,279`).

**Grid columns:** actions (Edit, Delete, View), Title, Activity Date, Start Time, Headed By, Status; export "Activities List". Edit / Delete are disabled when the parent ministry is Inactive (`ministryStatus`) or the right is read-only.

**Form fields** (`AddActivities.jsx`):

| Field | Control | Required | Limit / rule |
|---|---|---|---|
| Title | text | yes | letters only (`LettersOnly` key filter), max 50; column parameter `varchar(100)` |
| Date + Start Time | date-time picker | yes | not before the ministry's establishment date (`esDate` query value); sent as `ActivityDate` `MM/DD/YYYY` and `ActivityStartTime` (en-US date-time string) |
| Status | select | no | 1 Planned, 2 Pending, 3 Inprogress, 4 Completed, 5 Postponed, 6 Cancelled; none = "Yet To Start" |
| Scope/Objective | textarea | no | `nvarchar(2000)` |
| Ministry Type, Ministry | selects | yes when type 6 (program) | types: 5 Base Community, 1 Groups and Associations, 3 Commission, 4 Community, 2 Council, 7 Institute, 8 Institution; Ministry list from `Activities/GetMinistryByMinistryType` |
| Headed By (`OrganizedBy`) | multi-select | yes | type -1: active councils, communities and associations of the parish (tokens `COU/COM/GRP` + id); other types: the active members of that ministry (BEC: members of its families) |
| Sponsored By | text | no | 50 |
| Participants Men / Women / Children | numeric | no | 4 digits each |
| Expenses | amount | no | 9 characters, `decimal(16,2)` |
| Results Achieved | textarea | no | `nvarchar(2000)` |

Messages: save success / "Unable to save" and the duplicate text come from the thunk (`ActivitesAction.js:94-104`; exact duplicate wording: not determined, section 8); delete "Deleted successfully" / "Delete failed".

| Call | Chain / procedure | Notes |
|---|---|---|
| `Activities/GetActivitiesAsync` GET (`ActivitiesId, ParishId, DioceseId=0, ActivityType, MinistryId`) | `ActivitiesController:46` -> `ActivitiesRepository:23` -> `dbo.GetActivties` | list of one ministry, church list (-1) or one row |
| `Activities/GetActivitiesCalendarAsync?ParishId` GET | `:63` -> repo `:59` -> `dbo.GetActivitiesForCalendarView` | two result sets: ministry activities and church activities |
| `Activities/SaveActvitiesAsync` POST | `:105` -> repo `:99` -> `dbo.SaveActivties` | 200, or -99 when the same title exists for the same ministry on the same date; cursor over the organiser tokens for type -1 |
| `Activities/DeleteActvitiesAsync` DELETE | `:84` -> `dbo.DeleteActivties` | soft delete where `ParishId = @ParishId OR DioceseId = @DioceseId` and the id |
| `Activities/GetActvitiesSupportDataAsync` GET | `:126` -> `dbo.GetActivtiesSupportData` | "Headed By" lookup per type |
| `Activities/GetMinistryByMinistryType?MinistryTypeId&ParishId` GET | `:141` -> repo `:174` -> same procedure with `@ActivityType = 6` | ministry list of a type for program activities |

**Defects**
- AC-1 `dbo.GetActivties` church list joins communities on the wrong column: `LEFT JOIN dbo.Communities c ON a.CouncilId = c.CommunityId`.
- AC-2 `OrganizedBy` is a comma list of user ids resolved with `',' + a.OrganizedBy + ',' LIKE '%,' + CAST(u.UserId ...) + ',%'` over the whole user table (non-SARGable, per row).
- AC-3 Delete with `DioceseId = 0` from the parish: `(ParishId = @ParishId OR DioceseId = @DioceseId)` matches every parish activity whose `DioceseId` is 0, so the parish filter does not protect other parishes' rows.
- AC-4 Duplicate check for an update excludes the row itself but for type -1 compares only title + date across all church activities of the parish or the diocese.
- AC-5 Institute / institution member lookups join on `imd.InstituteID = imd.InstituteID` (always true) instead of the header table key.
- AC-6 `ActivityStartTime` is stored as text (`varchar(100)`) and re-parsed with `CONVERT(SMALLDATETIME, ...)` on every read.

## 1.9 Minutes of Meeting

| | |
|---|---|
| Routes | `mom-details` -> `minutesOfMeeting/index.jsx` (also embedded as a tab with `momType` 1, 2, 4); `add-mom-details/:momType/:ministryId/:momId` -> `AddMeeting.jsx`; `view-mom-details/:momType/:ministryId/:momId` -> `ViewMeeting.jsx` |
| Menu | none. The bare `mom-details` route is not linked from any page or menu (it renders the list without a ministry) |

**List:** actions (Edit, Delete, View), Meeting Name (further columns not determined, section 8). Delete -> "Deleted successfully".

**Form fields** (`AddMeeting.jsx:172-232`):

| Field | Control | Required | Limit / rule |
|---|---|---|---|
| Meeting Name | text | yes | 100; unique per ministry (-99 "Already exists") |
| Venue | text | no | 100 |
| Attendees | number | yes | 4 digits; stored in `Participants varchar(250)` |
| Start Date and Time, End Date and Time | date-time | yes | end >= start: "End date and time must be greater than Start date and time" |
| Agenda, Proceedings, Remarks | rich text / textarea | no | `varchar(max)` |
| Action items (rows) | Action Item (100), Responsible Person (member select), Deadline (date) | row complete or "Please fill the all fields" | sent as `item|userId|MM/DD/YYYY` joined with `$` |
| Attachments | file input, PDF only | no | at most 5 files, each under 3 MB ("Please upload only PDF files", "You can upload a maximum of 5 PDF files", "The following files are greater than 3MB: ...") |

"Recent Meetings Held" shows the previous meetings of the ministry. Save toast "Saved successfully" / "Already exists" / "Unable to save".

**View page:** read-only details, action item grid (Action Items, Responsible Person, Deadline), attachment links, button "Export To PDF" (`MinutesOfMeeting/PrintReport?MeetingId`, RDLC -> PDF stream).

| Call | Chain / procedure | Notes |
|---|---|---|
| `MinutesOfMeeting/GetMinutesOfMeetingList` GET (`ParishId, MinistryType, MinistryId`) | `MinutesOfMeetingController:39` -> repo `:38` -> `Parish.ManageParishMOMDetails` action 2 | list per ministry kind |
| `MinutesOfMeeting/GetMinutesOfMeetingById` GET | `:46` -> repo `:58` -> action 2 with `@MeetingId` | header, action items (responsible person joined by `CAST(ResponsiblePerson AS BIGINT)`), attachments; no parish filter |
| `MinutesOfMeeting/SaveMinutesOfMeeting` POST multipart | `:53` -> repo `:87` -> action 1 | files written to `wwwroot/Attachments/MomAttachments/{name}_{MM_dd_yyyy_hh_mm_ss}{ext}`; action items and attachments re-inserted in `WHILE` loops |
| `MinutesOfMeeting/DeleteMinutesOfMeeting` DELETE (body) | `:60` -> repo `:181` -> action 4 | soft delete of the three tables when `ParishId` matches |
| `MinutesOfMeeting/PrintReport?MeetingId&IsFromDiocese` GET | `:67` (controller uses the repository directly) | PDF |

`IsFromDiocese` switches every call to `Diocese.ManageDioceseMOMDetails` (diocese portal, out of scope).

**Defects and security**
- M-1 The server does not check file type, size or count; the stored name keeps the client file name (`Path.GetFileNameWithoutExtension(FileName)`), and files sit in the public `wwwroot` folder, readable by URL without a token (`REPO\MinutesOfMeetingRepository.cs:94,118-140`).
- M-2 `AttachmentFileNames` (client-supplied, comma-separated) is used to **delete files**: `File.Delete(Path.Combine(filePath, name))` with no validation (`:150-163`): path traversal delete on an anonymous endpoint.
- M-3 `@DeletedFiles varchar(20)` truncates a longer id list; the deleted rows are hard-deleted while everything else is soft-deleted.
- M-4 The whole controller is anonymous, including `PrintReport` (any `MeetingId`).
- M-5 The physical folder path is stored in every `MOMAttachments.UniqueFilePath` row.

---

# Part II. Worship & Scheduling

Menu group 56 "Worship & Scheduling" (heading). Sidebar entries: 57 Mass Schedule, 58 Liturgy Calendar, 59 Planning and Setup (children 89 Settings/Preferences, 93 Templates), 92 Worship Services (same route as 59), 60 Teams and Roles, 61 Song Library, 62 Mass Requests, 63 Daily Reading. For 59, 89, 92, 93 see 0.5 (not grantable on the User Rights page, shown when a rights row exists).

## 2.1 Mass Schedule

| | |
|---|---|
| Routes | `mass-schedule` -> `massSchedule/views/ViewMassScheduleDetails.jsx`; `view-mass-schedule/:parishId` -> `massSchedule/partials/ViewMassSchedule.jsx`; `add-mass-schedule-details/:parishId` -> `massSchedule/views/AddMassScheduleDetails.jsx` (partials `AddMassSchedule.jsx`, `AddMassTime.jsx`, `AddScheduleLocation.jsx`) |
| Menu | FeatureID 57 "Mass Schedule" |
| Access | token only; read-only right hides "Add Schedule" on the first grid |

**Model.**
- `Parish.MassScheduleDetails (MassScheduleId, MassCategoryId, Massdays, Description, Date, DioceseId, ParishId, IsActive, Isdeleted, DeletedBy, Deletedon, ...)`: 9 rows. One row = one schedule of one category for one parish or sub-station.
- Category (`Parish.MassType`, 5 rows): 1 Daily Services, 2 Weekly Services, 3 Monthly Services, 4 Feast Celebration, 5 Special Services.
- Recurrence is only the category plus days: `Parish.MassDaysXrefId (MassScheduleId, DayId)` (13 rows) against `Parish.MassDays` (10 rows: 1 to 7 Monday to Sunday with `IsWeeklyServices = 1`; 8 First Tuesday, 9 First Friday, 10 First Saturday for monthly). Categories 4 and 5 carry one calendar `Date` and a description. There is no start / end validity period and no exception dates.
- Times: `Parish.MassTimeDetailsXrefId (MassTimeId, MassScheduleId, Language int, Description, Place, Time varchar(150), ...)` (13 rows): each schedule has one or more times, each with a place, a language and a note.
- Languages: `dbo.Language` (shared lookup). Places: `Parish.MassSchedulePlaceDetails (PlaceId, PlaceName varchar(255), ParishId, DioceseId, IsDeleted, IsActive, IsDefault)` (14 rows), maintained on the same page.
- **Sub-stations:** the first grid lists the parish and its sub-stations ("Parish/Mission Parish"): `Parish.FetchMassScheduleDetails` selects `dbo.ParishDetails` rows where the row is the parish itself (`IsSubstation = 0 AND ParishId = @ParishId`) or a sub-station of it (`MainParishId = @ParishId`), with the count of schedules. Each row is then managed with its own `ParishId` in the URL: a sub-station's schedule is simply a schedule whose `ParishId` is the sub-station's id.

**Page 1 (`mass-schedule`).** Grid: actions (Add Schedule, View), Parish/Mission Parish Name, Parish/Mission Parish Location, No of Schedules; export "Mass Schedule".

**Page 2 (`view-mass-schedule/:parishId`).** Read-only display in three blocks (Daily Services, Weekly Services grouped by day, Monthly Services grouped by day; plus feast and special lists) with time, place and "Language:".

**Page 3 (`add-mass-schedule-details/:parishId`).** Two grids and two dialogs.
- Schedule grid: actions (Edit, Delete), Type, Day/Date, Place, Time, Language, Description; export "Mass Schedule". Location grid: actions, Place; export "Schedule Location".
- Schedule dialog (`AddMassSchedule.jsx:80-140`): Type (required, select of the 5 categories); Days (multi-select of weekdays, required when Type = 2); Day (select of the monthly days, required when Type = 3); Date (required when Type = 4 or 5); Description (max 150, required when Type = 4 or 5 per the `when` rule at `:97`). At least one time row is required: "Add at least one Mass schedule time."
- Time dialog (`AddMassTime.jsx:49-76`): Place (required, from the location list), Time (required), Language (required), Note (max 150). Rows are kept in Redux; "Saved successfully" is shown for the local add.
- Location dialog (`AddScheduleLocation.jsx`): Place (required, max 50; column 255). 200 "Saved successfully", -99 "Place Name already exists", 500 "Save failed".
- Save result: 200 "Saved successfully"; -99 "Mass Type already exists"; else "Save Failed". Delete: "Deleted successfully" / "Unable to delete".

| Call | Chain / procedure | Notes |
|---|---|---|
| `MassSchedule/MassScheduleDetailsResultsAsyns?parishId` GET | `MassScheduleController:232` (C# method `GetMassScheduleAsync`, action name from `CHMSActionName`) -> repo `:240` -> `Parish.FetchMassScheduleDetails` | parish + sub-stations with counts |
| `MassSchedule/GetMassScheduleDetailsAsync?ParishId` GET | `:46` -> repo `:26` -> `Parish.GetMassScheduleDetailsResult` | several result sets (daily, weekly, monthly, feast, special lists and the grid list) |
| `MassSchedule/GetMassScheduleDetailsbyIdAsync?MassScheduleId&ParishId` GET | `:66` -> repo `:57` -> `Parish.GetMassScheduleDetails` | header, time rows, list |
| `MassSchedule/GetMassScheduleSupportDataAsync?ParishId` GET | `:109` -> repo `:86` -> `Parish.GetMassScheduleSupportData` | 6 lookups: `dbo.CommunityforPriests` (0 rows, unused), types, weekly days, monthly days, places, languages |
| `MassSchedule/SaveMassScheduleAsync` POST | `:89` -> repo `:116` -> `Parish.SaveMassScheduleDetails` | body: `MassScheduleId, MassCategoryId, Massdays, Date, Description, DioceseId, ParishId` + comma lists `MassTimeId, MassPlace, MassTime, MassLanguage, MassDescription`; deletes and re-inserts day and time rows in `WHILE` loops |
| `MassSchedule/DeleteMassScheduleAsync?MassScheduleId&LoginUserId` DELETE | `:129` -> repo `:146` -> `Parish.DeleteMassScheduleDetails` | soft delete with `DeletedBy`; hard-deletes the day rows; no parish filter |
| `MassSchedule/GetMassSchedulePlaceDetailsAsync?ParishId` GET | `:151` -> `Parish.MassSchedulePlaceSupportData` action 4 | with `IsReferred` |
| `MassSchedule/GetMassSchedulePlaceDetailsbyIdAsync?PlaceId&ParishId` GET | `:171` -> action 3 | |
| `MassSchedule/SaveMassSchedulePlaceAsync` POST | `:195` -> action 1 | 200 / -99 duplicate name in the parish |
| `MassSchedule/DeleteMassSchedulePlaceAsync?placeId` DELETE | `:216` -> action 2 | soft delete by id (`Int16` parameter) |

**Rules in SQL (duplicate = -99):** one Daily Services schedule per parish; for weekly / monthly no other schedule of the parish may use any of the chosen days; for feast / special no other schedule on the same date.

**Defects and security**
- MS-1 The whole controller is `[AllowAnonymous]` (`MassScheduleController.cs:24`): anyone can save or delete a schedule or a place of any parish.
- MS-2 Weekly and monthly duplicate check compares `DayId` across both categories (`@MassCategoryId IN (2,3) AND MX.DayId IN (...)`); day ids do not overlap today, so it works by accident of the lookup data.
- MS-3 The time is sent as `new Date(...).toString()` (browser locale text with time zone) and stored in `Time varchar(150)`; note texts are comma-joined, so a comma in a note shifts every later value.
- MS-4 The place delete does not check `IsReferred`; `MassTimeDetailsXrefId.Place` is `varchar(max)` holding a place id.
- MS-5 `GetMassScheduleDetails` joins `dbo.CommunityforPriests` on the language id (leftover) and filters `MTD.Language > 0`.

## 2.2 Liturgy Calendar

| | |
|---|---|
| Route | `liturgy-calender` -> `liturgy_calender/calender/index.jsx` (modal `EditEventModal.jsx`) |
| Menu | FeatureID 58 "Liturgy Calendar" |
| Dead files | `liturgy_calender/ViewLiturgyIndex.jsx` and `views/ViewLiturgyCalender.jsx` (no route, no importer) |

**What the parish page does: display only.**
- One call on load: `LiturgyCalendar/GetLiturgyCalendarDetailsForCalendarView` (POST, body `{liturgyId: 0, parishId: 0, fromDate: "", toDate: ""}`, all ignored) -> `LiturgyCalendarController:76` -> `LitugyCalendarRepository:63` -> `dbo.ManageLiturgyCalendarDetailsForCalendarView` (no parameters).
- The procedure returns two unions: (1) every non-deleted row of **`dbo.LiturgyCalendarDetails`** (the global reading table maintained in the Acutis portal: date, title, first reading, psalms, second reading, alleluia, gospel, notes) as calendar "Reading"; (2) every row of **`optionccom.Content.SaintOfDay`** (another database) projected to the current year as calendar "SOD", with image path, lived, summary, details, caption.
- FullCalendar shows the entries; a click opens a read-only modal (`EditEventModal.jsx`, only a Close button). Sidebar filter: All / Reading / Saint.
- **The parish writes nothing.** No parish page dispatches `saveLiturgyCalendarDetails`, `deleteLiturgyCalendarDetails`, `getLiturgyCalendarDetailsById` or `GetLiturgyCalendarDetails` (search of `pages` and `components`: no hit). The thunk `GetLiturgyCalendarDetails` even posts to a misspelled URL (`LiturgyCalendar/GetLitugyCalendarDetails`, `LiturgyCalendarAction.js:34`), which no action answers.
- There is no parish-specific liturgy data in use: `Parish.LiturgyCalendarDetails (CalendarId, CalendarDate, ParishId, Title, Obligation, BibleVerses)` and `acutis.LiturgyCalendarDetails` both have 0 rows, and `dbo.LiturgyCalendarDetails` also has **0 rows** in the legacy copy, so the legacy page currently shows no reading.

**Relation to the new system.** `ParishAcutis.LiturgyReading` (scripts `040_ParishAcutis_LiturgyReading.sql`, `041_ParishAcutis_LiturgyReading_Manage.sql`) replaces `dbo.LiturgyCalendarDetails` and its two procedures. The parish page therefore only needs a read of the Acutis-owned readings (a list by date range); it adds no table of its own. The Saint of the Day part reads another database and belongs with the dashboard "Saint of the Day" content (area A / deferred integration).

**Other actions of `LiturgyCalendarController` (not called by the parish app; they are the Acutis maintenance API):** `GetLiturgyCalendarDetails` (POST, action 4), `SaveLiturgyCalendarDetails` (POST, action 1: update by id, or insert when no row has the date, else 203), `DeleteLiturgyCalendarDetails` (DELETE, action 3), `GetLiturgyCalendarDetailsById` (GET, action 2), `GetReadingTemplateAsync` (GET, returns the Excel template from `wwwroot`), `ImportReadingDataAsync` (POST file: saves the upload under `wwwroot`, reads it with the ACE OLEDB provider and bulk-copies into `dbo.DataImport_Reading`; `LiturgyCalendarController.cs:179-297`).

**Defects**
- L-1 Saints never show: the procedure labels them `Calendar = 'SOD'` while the page filter keeps only `"Reading"` and `"Saint of the day"` (`calender/index.jsx` categories and filter), so every saint row is filtered out.
- L-2 The controller is anonymous (`[Authorize]` commented, `:26`), including save, delete and the Excel import (file written to the web root, user id from the query string).
- L-3 Cross-database reads with three-part names hard-coded in the procedure (`optionccom_chms.dbo...`, `optionccom.Content.SaintOfDay`); no date range, the whole table is returned.
- L-4 `LitugyCalendarRepository:142` contains a stray `SaveWorkshipServiceDetailsAsync` copy (calls `Parish.ManageWorkshipService` action 2); whether a service calls it was not determined.

## 2.3 Worship service planner: services, templates, settings, schedule items

The planner is one aggregate around `Parish.WorkshipService` (11 rows): service -> teams and roles (2.4) -> schedule items ("elements", this section) -> rehearsals (2.5), with the song library (2.6) feeding the items. The four sub-pages of a service share the tab strip `WorkshipMenu.jsx` (Worship Service, Teams and Roles, Schedules, Rehearsal), each tab a route with the encrypted service id.

### 2.3.1 Worship Services (`planning-setup`, `add-service`)

| | |
|---|---|
| Routes | `planning-setup` -> `Service/ViewService.jsx`; `add-service`, `add-service/:serviceId/:templateId` -> `Service/AddService.jsx` |
| Menu | 59 "Planning and Setup" and 92 "Worship Services" (both `planning-setup`, `ShowinUserRight = 0`) |

**List** ("Worship Services"): actions (Edit, Delete, Clone), Service Title, Date of Service, Service Start Time, Service End Time, Place; export "Workship Services" (spelling as in the code). Clone opens `add-service/{id}/MQ==` (template id 1 = clone flag).

**Form** ("Service Details"): Service Title (required, max 50; column 100), Date of Service (required), Service Start Time (required), Service End Time (required), Place (required, max 50), Use As a Template (Yes = 1 / No = 2 radio, only in edit mode of a real service), Worship Schedule (`ServiceMemo`, rich text). Messages: 200 "Saved successfully" then back to `/planning-setup`; "Service Title already exist"; "Record already exists" (which code gives which text: -98 title, -99 date, 203 clone failure, mapping in `AddService.jsx:139-153`, exact pairing to be confirmed at design).

| Call | Chain / procedure `Parish.ManageWorkshipService` | Notes |
|---|---|---|
| `WorkshipService/GetWorkshipServiceAsync` GET (`ParishId`, optional `ServiceId`) | `WorkshipServiceController:46` -> repo `:28` -> action 1 | list or one row |
| `WorkshipService/SaveWorkshipServiceAsync` POST | `:88` -> repo `:76` -> action 2 (save) or **4 when `TemplateId > 0`** (clone) | insert: -99 when any service has the same date, -98 when any has the same title (**neither check filters by parish or deleted**); update: -98 on duplicate title; `IsTemplate = 1` inserts a `Parish.WorshipTemplateDetails` row named after the service, `IsTemplate = 0` soft-deletes it |
| `WorkshipService/DeleteWorkshipServiceAsync` DELETE (`ServiceId, ParishId`) | `:67` -> action 3 | soft delete by id; items, teams, rehearsals stay |

**Clone / use template (action 4):** inserts a new service from the posted fields, then copies the source service's items, rehearsals (date reset to today), teams and team members to the new service id; 203 when the source is missing. No transaction around the five inserts.

### 2.3.2 Templates (`worship-templates`)

| | |
|---|---|
| Route | `worship-templates` -> `Templates/templateDetails.jsx` |
| Menu | 93 "Templates" (child of 59, `ShowinUserRight = 0`) |

Grid "Worship Service Templates": actions (Edit, Delete, Use For Worship), Template Name, Created At; export "Worship Service Templates". A template is only a pointer to a service (`Parish.WorshipTemplateDetails.ServiceId`, 1 row). "Use For Worship" (disabled for role 10 Member) and Edit both open `add-service/{serviceId}/{templateId}`, which saves through the clone action. Delete -> "Deleted successfully".

| Call | Procedure `Parish.ManageWorshipTemplateDetails` |
|---|---|
| `WorkshipService/GetWorshipTemplatesByParishId` GET (`ParishId, TemplateId`) | action 1 (joins the service) |
| `WorkshipService/DeleteTemplateDetails?id` DELETE | action 3 (soft delete by id) |

Defect: `templateDetails.jsx:39` has a handler that navigates to `/add-request-form/{id}` (a facility-form route, copy-paste leftover).

### 2.3.3 Settings/Preferences (`worship-settings`)

| | |
|---|---|
| Route | `worship-settings` -> `PlanningAndSetup/Settings.jsx` |
| Menu | 89 "Settings/Preferences" (child of 59, `ShowinUserRight = 0`) |

One row per parish in `Parish.WorshipSettings` (1 row): twelve default times in three panels (Week Days, Sunday, Special/Festival Days), each with Default Mass Start Time, Default Mass End Time, Default Mass Rehearsal Start Time, Default Mass Rehearsal End Time. No field is required (validation rules of `Settings.jsx:47-60` not read in detail). Save toast "Saved successfully"; -99 / 203 show the API message.

| Call | Procedure `Parish.ManageWorshipSettings` |
|---|---|
| `WorkshipService/GetWorshipSettingsByParishId?id` GET | action 2 |
| `WorkshipService/SaveWorshipSettings` POST | action 1 (update when the parish has a row, else insert) |

**Nothing reads these defaults:** `Parish.ManageWorshipSettings` is the only object in the database that references `Parish.WorshipSettings` (`sys.sql_expression_dependencies`), and `AddService.jsx` does not load them. The page stores values that have no effect.

### 2.3.4 Schedules / elements (`element/:serviceId`)

| | |
|---|---|
| Routes | `element/:serviceId`, `element/:serviceId/:templateId` -> `Elements/ViewElement.jsx` (dialog `AddServiceItems.jsx`) |
| Menu | none (tab "Schedules" of a service) |

Grid "Schedules": actions (Edit, Delete), Title, Duration, Order No/Serial No, Team, Led By, Status; export "Schedules". Dialog fields: Title (required, letters only, max 100), Duration (required, free text max 100; column `varchar(50)`), Order No/Serial No (required, digits, max 3), Team (required, teams of this service), Choose Song (optional multi-select from the song library, stored as a comma list in `SongId varchar(max)`), Led By (required, free text max 100), Status (required: Active, InProgress, Completed, Cancelled). 200 "Saved successfully"; -99 "Already exists" (another item of the service has the same order number).

| Call | Procedure `Parish.ManageWorkshipServiceItems` |
|---|---|
| `WorkshipServiceItem/GetWorkshipServiceItemAsync` GET (`ServiceId, ParishId`, optional `ServiceItemId`) | action 1 |
| `WorkshipServiceItem/SaveWorkshipServiceItemAsync` POST | action 2 |
| `WorkshipServiceItem/DeleteWorkshipServiceItemAsync` DELETE | action 3 (soft delete by id) |
| `WorkshipServiceItem/GetWorkshipServiceItemSupportDataAsync` GET | action 4: teams of the service, songs of the parish |

Controller `[Authorize]` (token), no parish check.

## 2.4 Teams and Roles

| | |
|---|---|
| Routes | `team-and-roles/:serviceId` -> `teamandroles/ViewTeamandRoles.jsx`; `add-team-and-roles`, `add-team-and-roles/:teamsandRolesId`, `add-team-and-roles-service/:serviceId/:teamsandRolesId` -> `teamandroles/AddTeamandRoles.jsx` (tabs `views/ViewTeams.jsx` + dialog `AddTeams.jsx`, `views/ViewRoles.jsx` + dialog `AddRoles.jsx`) |
| Menu | FeatureID 60 "Teams and Roles" with URL `team-and-roles/MA==` (service id 0 = parish-level teams); also the "Teams and Roles" tab of a service |

**Model.** `Parish.TeamsandRoles (TeamsandRolesId, TeamName, ParishId, DioId, ServiceId, Description, IsDelete)` (9 rows): a team belongs to the parish (`ServiceId` 0) or to one service. `Parish.TeamsandRolesMemberDetsils (TeamandRolesMemberId, UserId, RolesId, TeamsandRolesId, ActiveStatus, Category, IsDelete)` (19 rows; table name misspelled): member, worship role, status, and `Category` = the login-role filter used when the member was picked. `Parish.RolesandTeams (RolesId, Description, ParishId, DioId, ServiceId, IsDelete)` (13 rows): the worship roles (free text, per parish, optionally per service). These roles are unrelated to `dbo.Roles`.

**List** ("Teams and Roles"): actions (Edit, Delete), Team Name, Active Member Count, Inactive Member Count; export "Teams and Roles". Buttons "Add Team" (to `add-team-and-roles` or `add-team-and-roles-service/{serviceId}/MA==`).

**Team form** (`ViewTeams.jsx`): Team Name (required, max 100), Description (max 500), member grid (Name, Role, Status; actions Edit, Delete). Member dialog (`AddTeams.jsx`): User Role (filter: All or a login role of `dbo.Roles`), Name (required; active users of the parish, filtered by `CHMSRoleId` when a role is chosen), Role (required; worship roles), Status (required; Active / Inactive). Save: 200 "Saved successfully"; -99 "Team Name already exists" (unique per service, or among parish-level teams).

**Roles tab** (`ViewRoles.jsx`): grid with one column "Role" and actions; export "Worship Roles" / "Teams Roles". Dialog: Role (required, max 50). 200 "Saved successfully"; -99 "Role already exists".

| Call | Chain / procedure | Notes |
|---|---|---|
| `TeamsAndRoles/GetTeamsandRolesDetailsAsync?ParishId&ServiceId` GET | `TeamsAndRolesController:167` -> `Parish.GetTeamsandRolesDetails` action 1 | team list with active / inactive counts |
| `TeamsAndRoles/DeleteTeamsandRolesDetailsAsync?TeamsandRolesId` DELETE | `:209` -> same, action 2 | delete a team |
| `TeamsAndRoles/GetTeamsDetailsAsync?ParishId&TeamsandRolesId` GET | `:43` -> `Parish.GetTeamsandRolesMembersDetails` action 1 | team header and members |
| `TeamsAndRoles/GetTeamsDetailsByIdAsync?ParishId&TeamandRolesMemberId` GET | `:65` -> action 3 | one member |
| `TeamsAndRoles/DeleteTeamsDetailsAsync?TeamandRolesMemberId` DELETE | `:77` -> action 2 | delete a member |
| `TeamsAndRoles/SaveTeamsDetailsAsync` POST | `:89` -> `Parish.SaveTeamsandRolesDetails` | team + comma lists `UserId, RolesId, Category, ActiveStatus`; members deleted and re-inserted in a `WHILE` loop |
| `TeamsAndRoles/GetRolesDetailsAsync?ParishId&ServiceId` GET | `:105` -> `Parish.GetRolesDetails` action 1 | roles with a usage flag |
| `TeamsAndRoles/GetRolesDetailsByIdAsync` GET, `DeleteRolesDetailsAsync` DELETE | `:127`, `:139` -> actions 3, 2 | |
| `TeamsAndRoles/SaveRolesDetailsAsync` POST | `:151` -> `Parish.SaveRolesDetails` | -99 when the description exists |
| `TeamsAndRoles/GetTeamsandRolesSupportData?ParishId` GET | `:224` -> `Parish.GetTeamsandRolesSupportData` action 1 | login roles (+ "All"), worship roles, users of the parish |
| `TeamsAndRoles/GetTeamsandRolesSupportDataFilter?parishId&roleId` GET | `:244` -> action 2 | users filtered by login role |
| `TeamsAndRoles/GetTeamsandRolesDetailsByIdAsync` GET | `:188` | **not called by the parish app** |

**Defects**
- T-1 `Parish.SaveRolesDetails` checks the role name against **all parishes** (`WHERE Description = @Description AND Isdelete = 0`, no `ParishId`): a role name used by one parish cannot be created by another.
- T-2 The fourth branch of `Parish.SaveTeamsandRolesDetails` tests `TeamsandRolesId = @Id AND TeamsandRolesId <> @Id` (always false), so the "not found" answer 203 can never be produced.
- T-3 Controller anonymous; deletes take a bare id.
- T-4 `ISNULL(bit, '') = 0` comparisons and `MiddleName` concatenated without null handling in the user lookup.

## 2.5 Rehearsal

| | |
|---|---|
| Route | `view-rehersal/:serviceId` -> `Rehersal/ViewRehersal.jsx` (dialog `AddRehersal.jsx`) |
| Menu | none (tab "Rehearsal" of a service) |
| Dead files | `Location/viewLocationDetails.jsx` (a copy of the rehearsal list, no route or importer; it imports a non-existent `./AddRehersal`) and `Location/addLocationDetails.jsx` (empty file) |

Grid "Rehearsals": actions (Edit, Delete), Title, Rehearsal Date, Schedule, Status, Description; export "Rehearsals". Dialog: Title (required, letters only, max 100), Rehearsal Date (required), Schedule (required: a schedule item of the service), Status (required: Not Started, InProgress, Completed, Cancelled), Description (max 500).

| Call | Procedure `Parish.ManageRehearsal` |
|---|---|
| `Rehearsal/GetRehearsalAsync` GET (`ServiceId, ParishId`, optional `RehearsalId`) | action 1 |
| `Rehearsal/SaveRehearsalAsync` POST | action 2 (insert or update; no duplicate rule) |
| `Rehearsal/DeleteRehearsalAsync` DELETE | action 3 (soft delete by id) |
| `Rehearsal/GetRehearsalSupportDataAsync` GET (`ServiceId, ParishId`) | action 4 (schedule items of the service) |

Controller `[Authorize]`. The default rehearsal times of 2.3.3 are not used here.

## 2.6 Song Library

| | |
|---|---|
| Routes | `song-library` -> `SongLibrary/ViewSongLibrary.jsx`; `add-song-library[/:songId]` -> `AddSongLibrary.jsx` |
| Menu | FeatureID 61 "Song Library" |

**There are no song files.** A song is a title, a category, a link (URL text) and lyrics text: `Parish.SongLibrary (SongId, SongTitle nvarchar(400), Songlyrics nvarchar(max), SongLink varchar(1000), CategoryId, UserId, ParishId, ...)` (12 rows); categories in `Parish.SongCategory` (11 rows, per parish). No upload control exists on the page and no file code in the controller.

Grid "Song Library": actions (Edit, Delete), Category, Song Name, Song Link; export "Song Library". Form "Song Details": Category (required; select with an inline "add category" dialog, Category required), Song Name (required, max 50), Song Link (required, URL rule at `AddSongLibrary.jsx:68`, pattern not read), Lyrics (text). Duplicate song title in the parish -> -99; duplicate category -> -99 (message texts in the page: to be confirmed at design).

| Call | Procedure |
|---|---|
| `SongLibrary/GetSongLibraryDetailsAsync?ParishId&SongId` GET | `Parish.GetSongLibraryDetails` (one row, or the list with a usage flag computed by `SplitString` over every service item's `SongId` list) |
| `SongLibrary/SaveSongLibraryDetailsAsync` POST | `Parish.SaveSongLibraryDetails` |
| `SongLibrary/DeleteSongLibraryDetailsAsync?SongId&ParishId` DELETE | `Parish.DeleteSongLibraryDetails` (soft delete by id; usage not checked) |
| `SongLibrary/SaveSongCategoryDetailAsync` POST | `Parish.SaveSongCategoryDetails` action 1 |
| `SongLibrary/GetSongCategoryDetailAsync?ParishId` GET | same, action 2 |

Controller `[Authorize]`.

## 2.7 Mass Requests

| | |
|---|---|
| Routes | `mass-requests` -> `massRequest/index.jsx` `MassRequestHome`: `ViewMassRequest.jsx` for primary role 1 (Admin) or 6 (Pastor), else `UserViewRequest.jsx`; `add-mass-request[/:massRequestId]` -> `AddMassRequestHome`: `AddMassRequest.jsx` (admin / pastor) or `AddUserMassRequest.jsx` (everyone else) |
| Menu | FeatureID 62 "Mass Requests"; report `mass-request` (75) belongs to the reports area |
| Role rule | chosen in the browser from `primaryRoleID` (`massRequest/index.jsx:8-24`) |

**Workflow and statuses.** `Parish.MassRequest.ApprovalStatusId`: 1 Requested, 2 Approved, 3 Rejected.
1. A request is created here, by staff for a family / member / visitor, or by a member for himself (`RequestBy`: 1 Family, 2 Visitor, 3 Member, names from `Parish.GetMassRequestDetails`).
2. Edit and Delete are possible only while the status is Requested (`approvalStatusId != 1` disables both, `ViewMassRequest.jsx:90`).
3. **Approval and rejection are not on these pages.** They are done on the Administration "New Registrations" page (`pages/Administration/newRegisteration/partials/MassRequestDetails.jsx`, `MassRequestPaymentDialog.jsx`, `ManageReasonForRejectionDialog.jsx`, area A) through `MassRequest/SaveMassRequestApprovalStatusAsync`.
4. **Payment:** approving records an amount, not a payment transaction: `RequestPaymentAmount decimal(18,2)` and `PaidDate = GETDATE()` are written with the approval (`Parish.SaveMassRequestDetails` action 2). No gateway, no receipt, no ledger entry. Rejection stores `Reason` and returns code 410.
5. **Mail:** after approval or rejection `MassRequestService` (`BE\CHMS.Service\Services\MassRequestService.cs:185-240`) loads a mail template (`EnumCommand.MailCode.MassRequestApprove` / reject) with `CommonRepository.GetMailContentAsync`, fills parish, name, intention, dates, amount or reason, and sends it to the request's e-mail with `SMPTService.SendMail` in a fire-and-forget `async void`.

**Staff list** ("Mass Request"): actions (Edit, Delete), User Type, Family Name, Member Name, Dedicated To, Intention, Email, Mobile Number, First Choice Date, Second Choice Date, Approval Status, Date of Response; export "Mass Request". **Member list:** Dedicated To, Intention, First Choice Date, Second Choice Date, Approval Status, Date of Response; export "MassRequest"; only the member's own rows (`UserId` filter).

**Staff form** ("Mass Details", `AddMassRequest.jsx`):

| Field | Required | Rule |
|---|---|---|
| Request By | radio Family (1) / Member / Visitor (2) | default 1 |
| Filter by (Family, Member Name, Member Code) + value (max 75), Family Name, Parish/Mission Parish, Requested By (member) | member required when Request By = 1 | family / member search of area C; the parish list = the parish and its sub-stations |
| First Name, Last Name | required for a visitor | max 50 each; pre-filled from the member (`GetUserDetailMassRequestAsync`) |
| Dedicated To | no | max 100 (parameter `varchar(200)`) |
| Intention | yes | max 100 |
| Email | yes | "Please enter valid email address", max 100 |
| Mobile Number | yes | "Please enter minimum of 10 digits" |
| First Choice Date | yes | |
| Second Choice Date | no | compared with the first date (rule at `:147-157`, message not read) |
| Additional Information | no | max 300 in the input, `varchar(255)` parameter |

**Member form:** Dedicated To, Intention (required), First Choice Date (required), Second Choice Date, Additional Information; `RequestBy = 3`, the member's own user id. "Please fill in the required fields" toast.

| Call | Chain / procedure | Notes |
|---|---|---|
| `MassRequest/GetMassRequestDetailsAsync` GET (`ActionId, MassRequestId, ParishId`, optional `UserId`, status, date range) | `MassRequestController:43` -> `Parish.GetMassRequestDetails` | list filter `(PD.ParishId = @ParishId OR PD.MainParishId = @ParishId)`: sub-station requests are included |
| `MassRequest/GetMassRequestDetailByIdAsync` GET | `:176` -> same procedure | one row |
| `MassRequest/SaveMassRequestDetailsAsync` POST | `:86` -> `Parish.SaveMassRequestDetails` action 1 | -99 when the same `UserId` already has a request with the same first-choice date (UI: "Member name already exists"); -98 unreachable |
| `MassRequest/CheckReadingMemberExist?UserId&MassRequestId&ParishId` GET | `:99` -> same procedure action 3 | -99 when the user has **any** other request |
| `MassRequest/DeleteMassRequestDetailsAsync` DELETE | `:65` -> `Parish.DeleteMassRequestDetails` | soft delete by id; the status is not checked on the server |
| `MassRequest/GetUserDetailMassRequestAsync?UserId` GET | `:123` -> `Parish.GetMassRequestUserDetails` | name, e-mail (login e-mail, else member e-mail), phone |
| `MassRequest/GetMassRequestSupportDataAsync` GET | `:143` -> `Parish.GetMassRequestSupportData` | `SELECT *` of `Parish.MassIntentionSupportData` (0 rows) and the parish + sub-station list |
| `MassRequest/SaveMassRequestApprovalStatusAsync` POST | `:163` -> action 2 | called from area A only |

Controller `[Authorize]` (token). **Defects:** MR-1 the admin / member split and the "only while Requested" rule exist only in the browser; MR-2 visitors all have `UserId = 0`, so two visitors cannot request the same first-choice date (the duplicate check matches `UserId = 0`); MR-3 `PaidDate` is set on approval and on rejection even when nothing was paid; MR-4 the mail is sent on a detached `async void` (failures only logged, and logged with the full mail body and address).

## 2.8 Daily Reading

| | |
|---|---|
| Routes | `daily-reading` -> `daily_reading/ViewDailyReadingDetails.jsx`; `add-daily-reading[/:ReadingId]` -> `AddDailyReadingDetails.jsx` |
| Menu | FeatureID 63 "Daily Reading" |

Parish-written content, independent of the liturgy calendar: `Parish.DailyReadingDetails (ReadingId, ParishId, ReadingTitle, DateofReading, BookName, Reference, ReadingContent, BibleVerses varchar(50), IsDeleted, IsActive)` (13 rows).

Grid "Daily Reading": actions (Edit, Delete), Reading Title, Reading Date, Book Name, Bible Verse, Content; export "Daily Reading". Form "Basic Information": Title (required, max 50), Date of Reading (required), Book Name (required, max 50), Bible Verse (required, max 15), Reference (max 50), Content (required, rich text). 200 "Saved successfully"; 409 "Reading Title already exist"; delete "Deleted successfully".

| Call | Procedure `Parish.ManageDailyReadingDetails` |
|---|---|
| `Dailyreading/GetReadingDetailsAsync?ParishId` GET | action 4 (active, not deleted, of the parish) |
| `Dailyreading/GetReadingDetailByIdAsync?ReadingId` GET | action 3 |
| `DailyReading/SaveReadingDetailsAsync` POST | action 1 |
| `Dailyreading/DeleteReadingDetailByIdAsync?ReadingId` DELETE | action 2 |

**Defects:** DR-1 the title must be unique across **all parishes** (no `ParishId` in the duplicate check); DR-2 controller anonymous, by-id read and delete without a parish filter; DR-3 no rule of one reading per date; the dashboard widget that shows the reading (area A) decides which one is displayed.

---

## 3. Endpoint index

Literals were extracted from the Redux action files of the area (`redux/ministries/**`, `redux/basicEcclesialCommunity/**`, `redux/worshipSchedule/**`, `redux/chruchProfile/CouncilDetails/**`, `redux/chruchProfile/groupandassociation/**`); the page folders contain no direct `axiosInstance` call. A search of the whole app for the sixteen controller names found no caller outside these files. Auth: **anon** = no `[Authorize]` (none, commented out, or `[AllowAnonymous]`); **token** = `[Authorize(JwtBearer)]` on the class. Totals: 110 actions in the fifteen parish controllers + 2 of `DioceseMinistriesController`; 94 are called by live parish pages, 18 are not.

| Controller/Action | Verb | Auth | Called from (FE redux file) | Procedure(s) |
|---|---|---|---|---|
| `Activities/GetActivitiesAsync` | GET | anon | `chruchProfile/groupandassociation/action/ActivitesAction.js` | `dbo.GetActivties` |
| `Activities/GetActivitiesCalendarAsync` | GET | anon | same | `dbo.GetActivitiesForCalendarView` |
| `Activities/DeleteActvitiesAsync` | DELETE | anon | same | `dbo.DeleteActivties` |
| `Activities/SaveActvitiesAsync` | POST | anon | same | `dbo.SaveActivties` |
| `Activities/GetActvitiesSupportDataAsync` | GET | anon | same | `dbo.GetActivtiesSupportData` |
| `Activities/GetMinistryByMinistryType` | GET | anon | same | `dbo.GetActivtiesSupportData` |
| `BasicEcclesialCommunity/GetBasicEcclesialCommunity` | GET | anon | `basicEcclesialCommunity/action/BasicEcclesialCommunityAction.js` | `Parish.BasicEcclesialCommunityDetails` (1) |
| `BasicEcclesialCommunity/GetBasicEcclesialCommunityById` | GET | anon | same | same (3) |
| `BasicEcclesialCommunity/DeleteBasicEcclesialCommunity` | DELETE | anon | same | same (2) |
| `BasicEcclesialCommunity/SaveBasicEcclesialCommunity` | POST | anon | same | `Parish.SaveBasicEcclesialCommunityDetails` |
| `BasicEcclesialCommunity/GetBasicEcclesialCommunitySupportData` | GET | anon | same | `Parish.BasicEcclesialCommunitySupportData` |
| `CouncilManagement/GetCouncilDetails` | GET | anon | `chruchProfile/CouncilDetails/action/councilAction.js` | `Parish.GetCouncilDetails` |
| `CouncilManagement/SaveCouncilDetails` | POST | anon | same | `Parish.ManageCouncilDetails` (1 / 3) |
| `CouncilManagement/GetCouncilDetailsById` | GET | anon | same | `Parish.ManageCouncilDetails` (7) |
| `CouncilManagement/DeleteCouncilDetails` | DELETE | anon | same | `Parish.ManageCouncilDetails` (4) |
| `CouncilManagement/GetMemberByParishIdAction` | GET | anon | same (thunk dispatched only under a condition that never holds) | `Parish.ManageCouncilDetails` (5, wrong parameter) |
| `CouncilManagement/GetDefaultParishDetailsById` | GET | anon | not called by the parish app (thunk defined, never dispatched) | `Parish.ManageCouncilDetails` (4) |
| `CouncilManagement/GetMOMDetails` | GET | anon | not called by the parish app | `Parish.ManageParishMOMDetails` (2) |
| `CouncilManagement/SaveMOMDetails` | POST | anon | not called by the parish app | `Parish.ManageParishMOMDetails` (1) |
| `CouncilManagement/GetMOMDetailsById` | GET | anon | not called by the parish app | `Parish.ManageParishMOMDetails` (3) |
| `CouncilManagement/DeleteMOMDetails` | DELETE | anon | not called by the parish app | `Parish.ManageParishMOMDetails` (4) |
| `CouncilManagement/GetMinistryDetailsById` | GET | anon | not called by the parish app | `Parish.ManageParishMOMDetails` (5) |
| `GroupsAndAssociation/SaveGroup` | POST | anon | `chruchProfile/groupandassociation/action/GroupandAssociationAction.js` | `Parish.ManageGroupDetails` (1 / 3) |
| `GroupsAndAssociation/GetAssociateGroupList` | GET | anon | same | same (2) |
| `GroupsAndAssociation/DeleteGroupAsync` | DELETE | anon | same | same (4) |
| `GroupsAndAssociation/GetMemberAndRoles` | POST | anon | same (used by council, association, BEC pages) | same (6) |
| `GroupsAndAssociation/GetMemberAndGroupAsync` | GET | anon | same | same (7) |
| `GroupsAndAssociation/GetAssociationprocessTracking` | GET | anon | `.../AssociationProcessTrackingAction.js` (page unreachable) | `dbo.GetAssociationprocessTracking` |
| `GroupsAndAssociation/SaveGroupProcess` | POST | anon | same (page unreachable) | `dbo.SaveAssociationProcess` |
| `GroupsAndAssociation/DeleteGroupProcessAsync` | DELETE | anon | not called by the parish app | `dbo.DeleteAssociationProcess` |
| `MinutesOfMeeting/GetMinutesOfMeetingList` | GET | anon | `ministries/minutesOfMeeting/action/MinutesOfMeetingAction.js` | `Parish.ManageParishMOMDetails` (2) |
| `MinutesOfMeeting/GetMinutesOfMeetingById` | GET | anon | same | same (2) |
| `MinutesOfMeeting/SaveMinutesOfMeeting` | POST multipart | anon | same | same (1) + files |
| `MinutesOfMeeting/DeleteMinutesOfMeeting` | DELETE | anon | same | same (4) |
| `MinutesOfMeeting/PrintReport` | GET | anon | same | same (2) + RDLC PDF |
| `ParishMinistries/SaveCommunity` | POST | anon | `ministries/communities/action/CommunitiesAction.jsx` | `Parish.ManageCommunities` (1 / 3) |
| `ParishMinistries/GetCommunityList` | GET | anon | same | same (2) |
| `ParishMinistries/DeleteCommunityAsync` | DELETE | anon | same | same (4) |
| `ParishMinistries/GetMemberAndCommunityAsync` | GET | anon | same | same (7) |
| `ParishMinistries/GetMemberAndRoles` | GET | anon | same (and the dead commission file) | `Parish.ManageCommission` (6) |
| `ParishMinistries/SaveCommission` | POST | anon | not called by a live page (`ministries/commissions/action/CommissionAction.jsx`, routes commented out) | `Parish.ManageCommission` (1 / 3) |
| `ParishMinistries/GetCommissionList` | GET | anon | not called by a live page | same (2) |
| `ParishMinistries/DeleteCommissionAsync` | DELETE | anon | not called by a live page | same (4) |
| `ParishMinistries/GetCommissionersAndCommissionAsync` | GET | anon | not called by a live page | same (7) |
| `ParishMinistries/GetProgramDetailsAsync` | GET | anon | `ministries/program/action/programAction.js` | `dbo.ManageProgramDetails` (1) |
| `ParishMinistries/SaveProgramDetailsAsync` | POST | anon | same | same (2) |
| `ParishMinistries/DeleteProgramDetailsAsync` | DELETE | anon | same | same (3) |
| `DioceseMinistries/GetParishMemberMinistrieDetails` | GET | anon | `ministries/groups/action/MinistriesGroupsAction.js` | `Parish.FetchMemberMinistriesDetails` |
| `DioceseMinistries/GetMinistriesDetails` | GET | anon | same | `Diocese.FetchMemberMinistriesDetails` |
| `DailyReading/GetReadingDetailsAsync` | GET | anon | `worshipSchedule/action/DailyReadingAction.js` | `Parish.ManageDailyReadingDetails` (4) |
| `DailyReading/SaveReadingDetailsAsync` | POST | anon | same | same (1) |
| `DailyReading/GetReadingDetailByIdAsync` | GET | anon | same | same (3) |
| `DailyReading/DeleteReadingDetailByIdAsync` | DELETE | anon | same | same (2) |
| `LiturgyCalendar/GetLiturgyCalendarDetailsForCalendarView` | POST | anon | `worshipSchedule/action/LiturgyCalendarAction.js` | `dbo.ManageLiturgyCalendarDetailsForCalendarView` |
| `LiturgyCalendar/GetLiturgyCalendarDetails` | POST | anon | not called (the thunk posts to the misspelled `GetLitugyCalendarDetails` and is never dispatched) | `dbo.ManageLiturgyCalendarDetails` (4) |
| `LiturgyCalendar/SaveLiturgyCalendarDetails` | POST | anon | not called by the parish app (thunk defined) | same (1) |
| `LiturgyCalendar/DeleteLiturgyCalendarDetails` | DELETE | anon | not called by the parish app (thunk defined) | same (3) |
| `LiturgyCalendar/GetLiturgyCalendarDetailsById` | GET | anon | not called by the parish app (thunk defined) | same (2) |
| `LiturgyCalendar/GetReadingTemplateAsync` | GET | anon | not called by the parish app | Excel template file |
| `LiturgyCalendar/ImportReadingDataAsync` | POST file | anon | not called by the parish app | bulk copy into `dbo.DataImport_Reading` |
| `MassRequest/GetMassRequestDetailsAsync` | GET | token | `worshipSchedule/action/MassRequestAction.jsx` | `Parish.GetMassRequestDetails` |
| `MassRequest/GetMassRequestDetailByIdAsync` | GET | token | same | same |
| `MassRequest/DeleteMassRequestDetailsAsync` | DELETE | token | same | `Parish.DeleteMassRequestDetails` |
| `MassRequest/SaveMassRequestDetailsAsync` | POST | token | same | `Parish.SaveMassRequestDetails` (1) |
| `MassRequest/CheckReadingMemberExist` | GET | token | same | same (3) |
| `MassRequest/GetUserDetailMassRequestAsync` | GET | token | same (two thunks) | `Parish.GetMassRequestUserDetails` |
| `MassRequest/GetMassRequestSupportDataAsync` | GET | token | same | `Parish.GetMassRequestSupportData` |
| `MassRequest/SaveMassRequestApprovalStatusAsync` | POST | token | same; dispatched only from area A (`pages/Administration/newRegisteration/partials/*`) | `Parish.SaveMassRequestDetails` (2) + mail |
| `MassSchedule/MassScheduleDetailsResultsAsyns` | GET | anon | `worshipSchedule/action/MassScheduleAction.js` | `Parish.FetchMassScheduleDetails` |
| `MassSchedule/GetMassScheduleDetailsAsync` | GET | anon | same | `Parish.GetMassScheduleDetailsResult` |
| `MassSchedule/GetMassScheduleDetailsbyIdAsync` | GET | anon | same | `Parish.GetMassScheduleDetails` |
| `MassSchedule/GetMassScheduleSupportDataAsync` | GET | anon | same | `Parish.GetMassScheduleSupportData` |
| `MassSchedule/SaveMassScheduleAsync` | POST | anon | same | `Parish.SaveMassScheduleDetails` |
| `MassSchedule/DeleteMassScheduleAsync` | DELETE | anon | same | `Parish.DeleteMassScheduleDetails` |
| `MassSchedule/GetMassSchedulePlaceDetailsAsync` | GET | anon | same | `Parish.MassSchedulePlaceSupportData` (4) |
| `MassSchedule/GetMassSchedulePlaceDetailsbyIdAsync` | GET | anon | same | same (3) |
| `MassSchedule/SaveMassSchedulePlaceAsync` | POST | anon | same | same (1) |
| `MassSchedule/DeleteMassSchedulePlaceAsync` | DELETE | anon | same | same (2) |
| `Rehearsal/GetRehearsalAsync` | GET | token | `worshipSchedule/action/RehersalAction.js` | `Parish.ManageRehearsal` (1) |
| `Rehearsal/SaveRehearsalAsync` | POST | token | same | same (2) |
| `Rehearsal/DeleteRehearsalAsync` | DELETE | token | same | same (3) |
| `Rehearsal/GetRehearsalSupportDataAsync` | GET | token | same | same (4) |
| `SongLibrary/GetSongLibraryDetailsAsync` | GET | token | `worshipSchedule/action/SongLibraryAction.jsx` | `Parish.GetSongLibraryDetails` |
| `SongLibrary/SaveSongLibraryDetailsAsync` | POST | token | same | `Parish.SaveSongLibraryDetails` |
| `SongLibrary/DeleteSongLibraryDetailsAsync` | DELETE | token | same | `Parish.DeleteSongLibraryDetails` |
| `SongLibrary/SaveSongCategoryDetailAsync` | POST | token | same | `Parish.SaveSongCategoryDetails` (1) |
| `SongLibrary/GetSongCategoryDetailAsync` | GET | token | same | same (2) |
| `TeamsAndRoles/GetTeamsandRolesDetailsAsync` | GET | anon | `worshipSchedule/action/TeamandRolesAction.jsx` | `Parish.GetTeamsandRolesDetails` (1) |
| `TeamsAndRoles/DeleteTeamsandRolesDetailsAsync` | DELETE | anon | same | same (2) |
| `TeamsAndRoles/GetTeamsandRolesDetailsByIdAsync` | GET | anon | not called by the parish app | `Parish.GetTeamsandRolesMembersDetails` (3) |
| `TeamsAndRoles/GetTeamsDetailsAsync` | GET | anon | same file | `Parish.GetTeamsandRolesMembersDetails` (1) |
| `TeamsAndRoles/GetTeamsDetailsByIdAsync` | GET | anon | same | same (3) |
| `TeamsAndRoles/DeleteTeamsDetailsAsync` | DELETE | anon | same | same (2) |
| `TeamsAndRoles/SaveTeamsDetailsAsync` | POST | anon | same | `Parish.SaveTeamsandRolesDetails` |
| `TeamsAndRoles/GetRolesDetailsAsync` | GET | anon | same | `Parish.GetRolesDetails` (1) |
| `TeamsAndRoles/GetRolesDetailsByIdAsync` | GET | anon | same | same (3) |
| `TeamsAndRoles/DeleteRolesDetailsAsync` | DELETE | anon | same | same (2) |
| `TeamsAndRoles/SaveRolesDetailsAsync` | POST | anon | same | `Parish.SaveRolesDetails` |
| `TeamsAndRoles/GetTeamsandRolesSupportData` | GET | anon | same | `Parish.GetTeamsandRolesSupportData` (1) |
| `TeamsAndRoles/GetTeamsandRolesSupportDataFilter` | GET | anon | same | same (2) |
| `WorkshipService/GetWorkshipServiceAsync` | GET | anon | `worshipSchedule/action/WorkshipServiceAction.js`, `WorshipTemplateAction.js` | `Parish.ManageWorkshipService` (1) |
| `WorkshipService/SaveWorkshipServiceAsync` | POST | anon | `WorkshipServiceAction.js` | same (2 or 4) |
| `WorkshipService/DeleteWorkshipServiceAsync` | DELETE | anon | same | same (3) |
| `WorkshipService/SaveWorshipSettings` | POST | anon | `worshipSettingsAction.js` (duplicate thunk in `WorshipTemplateAction.js`) | `Parish.ManageWorshipSettings` (1) |
| `WorkshipService/GetWorshipSettingsByParishId` | GET | anon | `worshipSettingsAction.js` | same (2) |
| `WorkshipService/GetWorshipTemplatesByParishId` | GET | anon | `WorshipTemplateAction.js` | `Parish.ManageWorshipTemplateDetails` (1) |
| `WorkshipService/DeleteTemplateDetails` | DELETE | anon | same | same (3) |
| `WorkshipServiceItem/GetWorkshipServiceItemAsync` | GET | token | `worshipSchedule/action/WorkshipElementsAction.js` | `Parish.ManageWorkshipServiceItems` (1) |
| `WorkshipServiceItem/SaveWorkshipServiceItemAsync` | POST | token | same | same (2) |
| `WorkshipServiceItem/DeleteWorkshipServiceItemAsync` | DELETE | token | same | same (3) |
| `WorkshipServiceItem/GetWorkshipServiceItemSupportDataAsync` | GET | token | same | same (4) |

The other ten actions of `DioceseMinistriesController` (commission and community of the diocese, `GetMemberMinistrieDetails`) are not called by the parish app and belong to the Diocese inventory.

**Dead front-end files of the area:** `pages/ministries/commissions/*` (3 files) and `redux/ministries/commissions/**`; `pages/worshipSchedule/Location/viewLocationDetails.jsx` and `addLocationDetails.jsx`; `pages/worshipSchedule/liturgy_calender/ViewLiturgyIndex.jsx` and `views/ViewLiturgyCalender.jsx`; `pages/ministries/groupandassociation/AssociationSetting.jsx` and `ViewAssociationprocess.jsx` are imported but can never open; `AssociationProcessTracking.jsx` + `AddAssociationProcess.jsx` are routed but unreachable.

## 4. Database object index

No table of the area has a foreign key, a non-primary index or a trigger (checked in `sys.foreign_keys`, `sys.indexes`, `sys.triggers`). "PK" = a primary key exists; "heap" = no key at all. The new database `optionccom_parish` has no equivalent of any ministry or worship object except `ParishAcutis.LiturgyReading` / `ParishAcutis.usp_LiturgyReading_Manage`, and the shared `dbo.Parish`, `dbo.UserDetails`, `dbo.Role`.

### Tables

| Object | Used for | Rows | Keys | Classification |
|---|---|---|---|---|
| `Parish.CouncilDetails` | council header | 36 | PK | Merge: one *`Parish.Ministry`* header with a type column (council, association, community) |
| `Parish.CouncilMemberDetails` | council members | 65 | PK | Merge: one *`Parish.MinistryMember`* |
| `Parish.AssociateGroup` | association header | 36 | PK | Merge (as above) |
| `Parish.AssociateGroupMember` | association members | 81 | PK | Merge |
| `dbo.Communities` | community header (parish and diocese rows) | 29 | PK | Merge (parish rows only; the diocese keeps its own) |
| `dbo.CommunityMembers` | community members | 38 | PK | Merge |
| `dbo.Commission` | commission header | 24 | PK | Not Required for the parish (menu deleted, routes off); owner to confirm |
| `dbo.Commissioners` | commission members | 30 | PK | Not Required for the parish |
| `Parish.BasicEcclesialCommunity` | BEC | 15 | PK | Migrate as *`Parish.BaseCommunity`* (referenced by families, area C) |
| `dbo.CommunityType` | BEC type lookup | 0 | PK | Remove (empty, never written) |
| `dbo.ProgramDetails` | programs | 25 | heap | Migrate as *`Parish.Program`* with a key |
| `dbo.Activties` | activities of every ministry kind and church activities | 66 | PK | Optimize: *`Parish.Activity`* with one `MinistryType` + `MinistryId` pair (or FK to the merged ministry table) instead of eight id columns; time as `time` |
| `dbo.ActivityOrganizedBYXREF` | organisers of church activities | 21 | PK | Replace: *`Parish.ActivityOrganizer`* child table also for the user list now kept as a comma string |
| `Parish.MOMDetails` | minutes of meeting | 14 | PK | Migrate as *`Parish.Meeting`* (one ministry reference) |
| `Parish.MOMActionItems` | action items | 11 | PK | Migrate (responsible person as an `int` FK, deadline as `date`) |
| `Parish.MOMAttachments` | attachments | 1 | PK | Migrate (no physical path column; files outside the web root) |
| `dbo.AssociationProcessTrackingXref` | association process texts | 0 | PK | Not Required (feature unreachable, no data); owner to confirm |
| `dbo.ManagementRoles` | old office-bearer list | 9 | PK | Not Required for this area (the ministry pages use `dbo.Roles` type 3); still read by institute procedures of area B |
| `dbo.Roles` (`TypeId = 3`, ids 15 to 22) | office-bearer roles | 8 of the table | (area A) | Reuse `dbo.Role` if it carries a type, else a seeded *`Parish.MinistryRole`* lookup with the legacy ids |
| `Parish.MassScheduleDetails` | mass schedule header | 9 | PK | Migrate as *`Parish.MassSchedule`* |
| `Parish.MassDaysXrefId` | days of a schedule | 13 | PK | Migrate as *`Parish.MassScheduleDay`* |
| `Parish.MassTimeDetailsXrefId` | times of a schedule (place, language, note) | 13 | PK | Migrate as *`Parish.MassScheduleTime`* (`time` column, `int` place FK) |
| `Parish.MassType` | 5 categories | 5 | PK | Migrate (seed with legacy ids) |
| `Parish.MassDays` | 7 weekdays + 3 monthly days | 10 | PK | Migrate (seed with legacy ids) |
| `Parish.MassSchedulePlaceDetails` | places | 14 | PK | Migrate as *`Parish.MassPlace`* |
| `dbo.Language` | mass languages | not counted (shared lookup) | (area A / C) | Reuse the shared language lookup when it exists in `dbo` |
| `dbo.CommunityforPriests` | leftover lookup in the mass schedule support data | 0 | PK | Remove |
| `dbo.LiturgyCalendarDetails` | global readings | 0 | heap | Reuse: `ParishAcutis.LiturgyReading` (scripts 040, 041) |
| `Parish.LiturgyCalendarDetails`, `acutis.LiturgyCalendarDetails` | unused variants (procedures `Parish.ManageLiturgyCalendarDetails`, `Parish.SaveLiturgyCalendarDetails` exist, no C# constant points to them) | 0, 0 | PK | Remove |
| `dbo.DataImport_Reading` | staging of the reading Excel import | 0 | heap | Not Required here (ParishAcutis owns the import) |
| `optionccom.Content.SaintOfDay` (other database) | saints on the liturgy calendar | not counted | - | Defer (cross-database content feed) |
| `Parish.WorkshipService` | worship service | 11 | PK | Migrate as *`Parish.WorshipService`* |
| `Parish.WorkshipServiceItems` | schedule items | 6 | PK | Migrate as *`Parish.WorshipServiceItem`* + a song child table instead of the comma list |
| `Parish.WorshipTemplateDetails` | template pointer to a service | 1 | PK | Optimize: an `IsTemplate` flag on the service is enough |
| `Parish.WorshipSettings` | default times per parish | 1 | PK | Migrate only if the owner wants the defaults applied (nothing reads them today) |
| `Parish.Rehearsal` | rehearsals of a service | 6 | PK | Migrate |
| `Parish.TeamsandRoles` | teams (parish-level or per service) | 9 | PK | Migrate as *`Parish.WorshipTeam`* |
| `Parish.TeamsandRolesMemberDetsils` | team members | 19 | PK | Migrate as *`Parish.WorshipTeamMember`* |
| `Parish.RolesandTeams` | worship roles | 13 | PK | Migrate as *`Parish.WorshipRole`* (unique per parish) |
| `Parish.SongLibrary` | songs (title, link, lyrics) | 12 | heap | Migrate as *`Parish.Song`* |
| `Parish.SongCategory` | song categories | 11 | heap | Migrate as *`Parish.SongCategory`* |
| `Parish.MassRequest` | mass requests with approval and amount | 23 | heap | Migrate as *`Parish.MassRequest`* |
| `Parish.MassIntentionSupportData` | intention lookup | 0 | PK | Remove (empty; the page uses free text) |
| `Parish.DailyReadingDetails` | parish daily readings | 13 | PK | Migrate as *`Parish.DailyReading`* |

Tables of other areas read here: `dbo.UserDetails`, `dbo.Prefixes`, `dbo.ParishDetails`, `Parish.Families`, `Parish.FamilyUsers`, `Parish.InstituteDetails`, `Parish.InstitutionDetails`, `Parish.InstituteMemberDetails`, `Parish.InstitutionMemberDetails`, `Diocese.InstituteNames`, `Diocese.MOMDetails`.

### Procedures and functions

All are `READ UNCOMMITTED`, without transactions; list procedures have no paging.

| Object | Used for | Classification |
|---|---|---|
| `Parish.GetCouncilDetails` | council list | Merge into *`Parish.usp_Ministry_Manage`* (paged list) |
| `Parish.ManageCouncilDetails` (actions 1 to 7) | council save / get / delete; actions 2, 5, 6 unused | Merge |
| `Parish.ManageGroupDetails` (1 to 7) | association CRUD, member and role lookups | Merge; lookups to *`Parish.usp_Ministry_GetOptions`* |
| `Parish.ManageCommunities` (1 to 7) | community CRUD | Merge |
| `Parish.ManageCommission` (1 to 7) | commission CRUD; action 6 is the community member lookup | Remove (keep only the lookup, merged) |
| `dbo.GetAssociationprocessTracking`, `dbo.SaveAssociationProcess`, `dbo.DeleteAssociationProcess` | association process texts | Not Required |
| `Parish.BasicEcclesialCommunityDetails` (1 to 3), `Parish.SaveBasicEcclesialCommunityDetails`, `Parish.BasicEcclesialCommunitySupportData` | BEC | Merge into *`Parish.usp_BaseCommunity_Manage`* |
| `dbo.ManageProgramDetails` (1 to 4) | programs | Replace by *`Parish.usp_Program_Manage`* |
| `dbo.GetActivties`, `dbo.SaveActivties`, `dbo.DeleteActivties`, `dbo.GetActivtiesSupportData`, `dbo.GetActivitiesForCalendarView` | activities (cursor, `LIKE` over a comma list) | Replace by *`Parish.usp_Activity_Manage`* + *`Parish.usp_Activity_GetCalendar`* |
| `Parish.ManageParishMOMDetails` (1 to 5) | minutes of meeting (`WHILE` loops, `SELECT *`) | Replace by *`Parish.usp_Meeting_Manage`* |
| `Parish.FetchMemberMinistriesDetails` | the user's ministries (4 unions) | Optimize: one query on the merged tables |
| `Diocese.FetchMemberMinistriesDetails` | one ministry with members, activities, minutes | Replace (parish version on the merged tables) |
| `Parish.FetchMassScheduleDetails`, `Parish.GetMassScheduleDetailsResult`, `Parish.GetMassScheduleDetails`, `Parish.GetMassScheduleSupportData`, `Parish.SaveMassScheduleDetails`, `Parish.DeleteMassScheduleDetails` | mass schedule | Merge into *`Parish.usp_MassSchedule_Manage`* (table-valued input for days and times) |
| `Parish.MassSchedulePlaceSupportData` (1 to 4) | places | Replace by *`Parish.usp_MassPlace_Manage`* |
| `dbo.ManageLiturgyCalendarDetailsForCalendarView` | calendar feed | Reuse: `ParishAcutis.usp_LiturgyReading_Manage` (a read action by date range for the parish) |
| `dbo.ManageLiturgyCalendarDetails` | reading maintenance | Reuse (ParishAcutis) |
| `Parish.ManageWorkshipService` (1 to 4) | services, clone, template flag | Replace by *`Parish.usp_WorshipService_Manage`* (clone in a transaction) |
| `Parish.ManageWorkshipServiceItems` (1 to 4) | schedule items | Replace by *`Parish.usp_WorshipServiceItem_Manage`* |
| `Parish.ManageWorshipTemplateDetails` (1 to 3) | templates | Merge into the service procedure |
| `Parish.ManageWorshipSettings` (1, 2) | default times | Migrate only if kept |
| `Parish.ManageRehearsal` (1 to 4) | rehearsals | Replace by *`Parish.usp_Rehearsal_Manage`* |
| `Parish.GetTeamsandRolesDetails`, `Parish.GetTeamsandRolesMembersDetails`, `Parish.SaveTeamsandRolesDetails`, `Parish.GetTeamsandRolesSupportData` | teams and members | Merge into *`Parish.usp_WorshipTeam_Manage`* |
| `Parish.GetRolesDetails`, `Parish.SaveRolesDetails` | worship roles | Merge into *`Parish.usp_WorshipRole_Manage`* |
| `Parish.GetSongLibraryDetails`, `Parish.SaveSongLibraryDetails`, `Parish.DeleteSongLibraryDetails`, `Parish.SaveSongCategoryDetails` | songs and categories | Merge into *`Parish.usp_Song_Manage`*, *`Parish.usp_SongCategory_Manage`* |
| `Parish.GetMassRequestDetails`, `Parish.SaveMassRequestDetails` (1 to 3), `Parish.DeleteMassRequestDetails`, `Parish.GetMassRequestUserDetails`, `Parish.GetMassRequestSupportData` | mass requests and approval | Merge into *`Parish.usp_MassRequest_Manage`* |
| `Parish.ManageDailyReadingDetails` (1 to 5; 5 unused) | daily reading | Replace by *`Parish.usp_DailyReading_Manage`* |
| `dbo.System_PopString`, `dbo.SplitString`, `dbo.StringSplit` | comma-list helpers | Remove (table-valued parameters) |
| `[Parish].[GetCouncilDetailsById]`, `[Parish].[SaveCouncilMembers]` | named in `StroredProc.cs:62,64` | Remove: **the objects do not exist in the database** (`OBJECT_DEFINITION` returned nothing) |

## 5. Shared dependencies

- **Auth and identity (area A):** token, `GetUserList`, role id (`primaryRoleID` 1 Admin, 6 Pastor, 10 Member decide the mass-request view and hide "Add Activity" and "Use For Worship"), `Parish.ModuleRights` through `useMenuDetails`.
- **People (areas B and C):** `dbo.UserDetails` (member pickers, organisers, responsible persons, team members; profile image files under `Attachments/profile`), `dbo.Prefixes`, `Parish.Families` / `Parish.FamilyUsers` (BEC membership, mass request family search), institutes and institutions as activity owners (types 7, 8).
- **Parish and sub-stations (area B):** `dbo.ParishDetails` (`IsSubstation`, `MainParishId`) for the mass schedule list and the mass request parish list.
- **Lookups:** `dbo.Roles` (type 3 office bearers; login roles as the team member filter), `dbo.Language`.
- **Files:** public `wwwroot/Attachments/MomAttachments` (minutes), `wwwroot/RDLCReports/MinutesOfMeeting.rdlc`; no other upload in the area.
- **Mail:** the mass request approval / rejection mail (template from `CommonRepository.GetMailContentAsync`, `SMPTService.SendMail`); triggered from area A's page. To be deferred with the mail provider.
- **Administration "New Registrations" (area A)** owns the approve / reject / amount dialogs of mass requests and calls this area's endpoint.
- **Dashboard (area A):** the activity widget (`parish-activities-view`), the mass timing and daily reading widgets read this area's tables (their procedures are in inventory A).
- **Reports (area F):** "Mass Requests" report (`Parish.GetMassRequestDetailsReport`), "Parish Ministries" custom report (feature 97).
- **ParishAcutis service:** liturgy readings (`ParishAcutis.LiturgyReading`).
- **Other databases:** `optionccom.Content.SaintOfDay` (liturgy calendar union). No Google or other external HTTP call.
- **Diocese portal:** shares `dbo.Communities`, `dbo.Commission`, `dbo.ProgramDetails`, `dbo.Activties`, `dbo.AssociationProcessTrackingXref` by a `DioceseId` column, and `DioceseMinistriesController`.

## 6. Proposed mapping rows

| # | Old page (route) | Old API | Old DB | New page (route) | New API | New DB | Permission | Functional | Build | Test | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| x.n | Council list and form `council`, `add-council-members[/:councilid]` | `CouncilManagement/{GetCouncilDetails, GetCouncilDetailsById, SaveCouncilDetails, DeleteCouncilDetails}`, `GroupsAndAssociation/GetMemberAndRoles` | `Parish.GetCouncilDetails`, `Parish.ManageCouncilDetails` | *Councils `/ministries/councils`, `/ministries/councils/edit`* | *`Ministry/{GetList, GetById, Save, Delete, GetOptions}` with a type* | *`Parish.usp_Ministry_Manage`, `Parish.Ministry`, `Parish.MinistryMember`* | 40 Council | Analyzed | - | - | Members saved as a set in one transaction; fix C-1, C-2; scope from the token |
| x.n | Associations `groups-association`, `add-group-association`, `edit-group-association/:groupid` | `GroupsAndAssociation/{GetAssociateGroupList, GetMemberAndGroupAsync, SaveGroup, DeleteGroupAsync, GetMemberAndRoles}` | `Parish.ManageGroupDetails` | *Associations `/ministries/associations`* | *`Ministry/*` (type association)* | *same merged objects* | 42 Associations | Analyzed | - | - | Allow flags stored but unused: drop or apply (owner) |
| x.n | Association process tracking `association-tracking/:AssociationId` | `GroupsAndAssociation/{GetAssociationprocessTracking, SaveGroupProcess, DeleteGroupProcessAsync}` | `dbo.GetAssociationprocessTracking`, `dbo.SaveAssociationProcess`, `dbo.DeleteAssociationProcess` | - | - | - | - | Analyzed | - | - | Proposed Dropped: unreachable page, 0 rows |
| x.n | Communities `communities`, `add-communities`, `edit-communities/:groupid` | `ParishMinistries/{GetCommunityList, GetMemberAndCommunityAsync, SaveCommunity, DeleteCommunityAsync, GetMemberAndRoles}` | `Parish.ManageCommunities`, `Parish.ManageCommission` (6) | *Communities `/ministries/communities`* | *`Ministry/*` (type community)* | *same merged objects* | 43 Communities | Analyzed | - | - | |
| x.n | Commissions (routes commented out) | `ParishMinistries/{SaveCommission, GetCommissionList, DeleteCommissionAsync, GetCommissionersAndCommissionAsync}` | `Parish.ManageCommission` | - | - | - | 41 (deleted) | Analyzed | - | - | Proposed Dropped: menu deleted, routes off |
| x.n | Base Community `basic-ecclesial-community`, `add-basic-ecclesial-community[/:id]` | `BasicEcclesialCommunity/*` (5) | `Parish.BasicEcclesialCommunityDetails`, `Parish.SaveBasicEcclesialCommunityDetails`, `Parish.BasicEcclesialCommunitySupportData` | *Base Communities `/ministries/base-communities`* | *`BaseCommunity/{GetList, GetById, Save, Delete}`* | *`Parish.usp_BaseCommunity_Manage`, `Parish.BaseCommunity`* | 44 Base Community | Analyzed | - | - | Delete blocked when members or families use it |
| x.n | Groups `minitries-groups`, `View-Ministries-Group-Details/:groupId/:catId` | `DioceseMinistries/{GetParishMemberMinistrieDetails, GetMinistriesDetails}` | `Parish.FetchMemberMinistriesDetails`, `Diocese.FetchMemberMinistriesDetails` | *My Ministries `/ministries/mine`* | *`Ministry/{GetMine, GetDetails}`* | *`Parish.usp_Ministry_GetMine`* | 102 Groups | Analyzed | - | - | User from the token; membership check on the detail |
| x.n | Programs `view-program-details`, `add-program-details[/:programId]` | `ParishMinistries/{GetProgramDetailsAsync, SaveProgramDetailsAsync, DeleteProgramDetailsAsync}` | `dbo.ManageProgramDetails` | *Programs `/ministries/programs`* | *`Program/{GetList, GetById, Save, Delete}`* | *`Parish.usp_Program_Manage`, `Parish.Program`* | 106 Programs | Analyzed | - | - | |
| x.n | Activities `parish-activities` (calendar + grid), `add-parish-activities/:activityType/:ministryId/:activitiesId`, tab in each ministry | `Activities/*` (6) | `dbo.GetActivties`, `dbo.SaveActivties`, `dbo.DeleteActivties`, `dbo.GetActivtiesSupportData`, `dbo.GetActivitiesForCalendarView` | *Activities `/ministries/activities`, tab in each ministry form* | *`Activity/{GetList, GetCalendar, GetById, Save, Delete, GetOptions}`* | *`Parish.usp_Activity_Manage`, `Parish.Activity`, `Parish.ActivityOrganizer`* | 98 Activities | Analyzed | - | - | Server-paged grid, calendar by month; fix AC-1 to AC-6 |
| x.n | Minutes of Meeting `mom-details`, `add-mom-details/...`, `view-mom-details/...` (tab in council, association, community) | `MinutesOfMeeting/*` (5) | `Parish.ManageParishMOMDetails`, `Parish.MOMDetails`, `MOMActionItems`, `MOMAttachments` | *Meetings tab in each ministry form* | *`Meeting/{GetList, GetById, Save, Delete, Print}`* | *`Parish.usp_Meeting_Manage`, `Parish.Meeting`, `Parish.MeetingActionItem`, `Parish.MeetingAttachment`* | of the parent ministry | Analyzed | - | - | Files under `Doc_BasePath`, type / size checked on the server; fix M-1 to M-5; PDF export with the standard library |
| x.n | Mass Schedule `mass-schedule`, `view-mass-schedule/:parishId`, `add-mass-schedule-details/:parishId` (schedules, times, places) | `MassSchedule/*` (10) | `Parish.FetchMassScheduleDetails`, `Parish.GetMassScheduleDetailsResult`, `Parish.GetMassScheduleDetails`, `Parish.GetMassScheduleSupportData`, `Parish.SaveMassScheduleDetails`, `Parish.DeleteMassScheduleDetails`, `Parish.MassSchedulePlaceSupportData` | *Mass Schedule `/worship/mass-schedule`* | *`MassSchedule/{GetParishes, GetList, GetById, Save, Delete, GetOptions}`, `MassPlace/{GetList, Save, Delete}`* | *`Parish.usp_MassSchedule_Manage`, `Parish.usp_MassPlace_Manage`, `Parish.MassSchedule`, `MassScheduleDay`, `MassScheduleTime`, `MassPlace`, `MassType`, `MassDay`* | 57 Mass Schedule | Analyzed | - | - | Controller was anonymous: authorize; sub-stations only of the signed-in parish |
| x.n | Liturgy Calendar `liturgy-calender` (read only) | `LiturgyCalendar/GetLiturgyCalendarDetailsForCalendarView` | `dbo.ManageLiturgyCalendarDetailsForCalendarView` (`dbo.LiturgyCalendarDetails`, `optionccom.Content.SaintOfDay`) | *Liturgy Calendar `/worship/liturgy-calendar`* | *`LiturgyCalendar/GetCalendar` (month range)* | Reuse `ParishAcutis.LiturgyReading` (read action) | 58 Liturgy Calendar | Analyzed | - | - | Display only, no parish table; saints = Deferred (other database) |
| x.n | Worship Services `planning-setup`, `add-service[/:serviceId/:templateId]` (clone, use as template) | `WorkshipService/{GetWorkshipServiceAsync, SaveWorkshipServiceAsync, DeleteWorkshipServiceAsync}` | `Parish.ManageWorkshipService` | *Worship Services `/worship/services`* | *`WorshipService/{GetList, GetById, Save, Delete, Clone}`* | *`Parish.usp_WorshipService_Manage`, `Parish.WorshipService`* | 59 / 92 | Analyzed | - | - | Duplicate checks per parish; clone in one transaction |
| x.n | Templates `worship-templates` | `WorkshipService/{GetWorshipTemplatesByParishId, DeleteTemplateDetails}` | `Parish.ManageWorshipTemplateDetails` | *Templates `/worship/templates`* | *`WorshipService/GetTemplates`* | *template flag on `Parish.WorshipService`* | 93 Templates | Analyzed | - | - | |
| x.n | Settings/Preferences `worship-settings` | `WorkshipService/{GetWorshipSettingsByParishId, SaveWorshipSettings}` | `Parish.ManageWorshipSettings` | *Worship Settings `/worship/settings`* | *`WorshipSetting/{Get, Save}`* | *`Parish.usp_WorshipSetting_Manage`, `Parish.WorshipSetting`* | 89 Settings/Preferences | Analyzed | - | - | Values are not used anywhere today: owner decision |
| x.n | Schedules `element/:serviceId[/:templateId]` | `WorkshipServiceItem/*` (4) | `Parish.ManageWorkshipServiceItems` | *Schedules tab of a service* | *`WorshipServiceItem/{GetList, Save, Delete, GetOptions}`* | *`Parish.usp_WorshipServiceItem_Manage`, `Parish.WorshipServiceItem`, `Parish.WorshipServiceItemSong`* | of the service | Analyzed | - | - | |
| x.n | Teams and Roles `team-and-roles/:serviceId`, `add-team-and-roles[...]`, `add-team-and-roles-service/...` | `TeamsAndRoles/*` (12 called) | `Parish.GetTeamsandRolesDetails`, `Parish.GetTeamsandRolesMembersDetails`, `Parish.SaveTeamsandRolesDetails`, `Parish.GetRolesDetails`, `Parish.SaveRolesDetails`, `Parish.GetTeamsandRolesSupportData` | *Teams and Roles `/worship/teams`, tab of a service* | *`WorshipTeam/{GetList, GetById, Save, Delete, GetOptions}`, `WorshipRole/{GetList, Save, Delete}`* | *`Parish.usp_WorshipTeam_Manage`, `Parish.usp_WorshipRole_Manage`, `Parish.WorshipTeam`, `WorshipTeamMember`, `WorshipRole`* | 60 Teams and Roles | Analyzed | - | - | Fix T-1 (role unique per parish) |
| x.n | Rehearsal `view-rehersal/:serviceId` | `Rehearsal/*` (4) | `Parish.ManageRehearsal` | *Rehearsals tab of a service* | *`Rehearsal/{GetList, Save, Delete, GetOptions}`* | *`Parish.usp_Rehearsal_Manage`, `Parish.Rehearsal`* | of the service | Analyzed | - | - | |
| x.n | Song Library `song-library`, `add-song-library[/:songId]` | `SongLibrary/*` (5) | `Parish.GetSongLibraryDetails`, `Parish.SaveSongLibraryDetails`, `Parish.DeleteSongLibraryDetails`, `Parish.SaveSongCategoryDetails` | *Song Library `/worship/songs`* | *`Song/{GetList, GetById, Save, Delete}`, `SongCategory/{GetList, Save}`* | *`Parish.usp_Song_Manage`, `Parish.usp_SongCategory_Manage`, `Parish.Song`, `Parish.SongCategory`* | 61 Song Library | Analyzed | - | - | Link and lyrics only, no file |
| x.n | Mass Requests `mass-requests`, `add-mass-request[/:massRequestId]` (staff view and member view) | `MassRequest/{GetMassRequestDetailsAsync, GetMassRequestDetailByIdAsync, SaveMassRequestDetailsAsync, DeleteMassRequestDetailsAsync, CheckReadingMemberExist, GetUserDetailMassRequestAsync, GetMassRequestSupportDataAsync}` | `Parish.GetMassRequestDetails`, `Parish.SaveMassRequestDetails`, `Parish.DeleteMassRequestDetails`, `Parish.GetMassRequestUserDetails`, `Parish.GetMassRequestSupportData` | *Mass Requests `/worship/mass-requests`* | *`MassRequest/{GetList, GetById, Save, Delete, GetOptions}`* | *`Parish.usp_MassRequest_Manage`, `Parish.MassRequest`* | 62 Mass Requests | Analyzed | - | - | Role view and "only while Requested" enforced on the server; own rows for a member |
| x.n | Mass request approval / rejection with amount and mail (dialogs on New Registrations, area A) | `MassRequest/SaveMassRequestApprovalStatusAsync` | `Parish.SaveMassRequestDetails` (2) | *approve / reject actions (page of area A)* | *`MassRequest/{Approve, Reject}`* | *`Parish.usp_MassRequest_Manage` (approve, reject actions)* | 62 + the approval right of area A | Analyzed | - | - | Mail = Deferred; amount is a recorded figure, no payment |
| x.n | Daily Reading `daily-reading`, `add-daily-reading[/:ReadingId]` | `DailyReading/*` (4) | `Parish.ManageDailyReadingDetails` | *Daily Reading `/worship/daily-reading`* | *`DailyReading/{GetList, GetById, Save, Delete}`* | *`Parish.usp_DailyReading_Manage`, `Parish.DailyReading`* | 63 Daily Reading | Analyzed | - | - | Title unique per parish (fix DR-1) |

## 7. Risks and questions for the owner

1. **Merge the ministry kinds?** Council, association and community are three identical table pairs and three copies of the same pages. Recommendation: one `Parish.Ministry` + `Parish.MinistryMember` with a type, three menu entries on one page component. BEC and Program stay separate (different fields, no member list). This changes the design of activities and meetings (one ministry reference instead of eight / four id columns).
2. **Commissions and the association process tracking** are switched off in the parish portal (deleted menu, commented routes; unreachable page with 0 rows). Recommendation: drop both for the parish. Confirm, because `dbo.Commission` still holds rows that may be parish rows.
3. **Allow Priest/Nun, Allow Staff, Allow Member** settings are stored but have no effect (the member picker always offers pastors and members). Drop the flags, or make the picker obey them?
4. **Worship Settings/Preferences** (default mass and rehearsal times) are saved but never read. Keep the page and apply the defaults to new services and rehearsals, or drop it? The four features 59, 89, 92, 93 are also not grantable on the User Rights page today: should the new rights page list them?
5. **Mass request "payment":** the legacy only records an amount and a date at approval, and sets `PaidDate` even on rejection. Is a real offering / receipt (accounting area) wanted, or only the recorded amount? The approval mail is an integration to defer.
6. **Liturgy Calendar:** the parish page is a display of the Acutis readings (empty in the legacy copy) plus saints from another database, and the saint part never shows because of a filter bug. Confirm: parish reads `ParishAcutis.LiturgyReading` only, saints deferred. Daily Reading stays a separate parish-written list.
7. **Who may edit a ministry, a meeting or a service?** The legacy has no rule beyond the menu right (any signed-in user with the URL can edit, most controllers are anonymous). The new design needs a decision: menu right only, or also office bearers of the ministry (the "Groups" page lets a member open the edit form of his ministry).
8. **Mass schedule of sub-stations:** legacy lets the main parish edit each sub-station's schedule by passing its parish id in the URL. Keep (scope = own parish and its sub-stations, checked on the server)?

## 8. Not determined

- The exact text shown for the activity duplicate (-99) and for the song / category duplicates (thunk and page lines not read).
- The edit-icon rule on the "Groups" cards (`MinistriesGroups.jsx` after line 95) and the remaining columns of the minutes list.
- Second-choice-date rule text of the mass request forms; validation rules of the worship settings form; the URL pattern of the song link.
- Split of `dbo.Commission`, `dbo.Communities`, `dbo.ProgramDetails`, `dbo.Activties` rows between parish and diocese (only totals were counted).
- Whether a child menu (89, 93) is displayed when its parent (59) has no rights row for the role (depends on the menu XML builder, inventory A).
- Whether any service method calls the stray `LitugyCalendarRepository.SaveWorkshipServiceDetailsAsync`.
- `Parish.GetMassScheduleDetailsResult` (238 lines) was not read line by line: its result-set order is taken from the page's property names.
