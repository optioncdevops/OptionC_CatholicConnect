# B. Administration area: inventory (legacy OptionCSIS Diocese Portal)

Read-only discovery of `OptionC.DiocesePortal/Areas/Administration` (ASP.NET Core 2.2 MVC), done 2026-11-18.
Sources: the 8 controllers, their repositories in `Areas/Administration/Data`, models, views, the page JavaScript they load
(`wwwroot/js/DioceseProfile`, `js/Training`, `js/EventAttendance`, `js/Page-js`, `plugins/jquery_validation/*.js`,
`js/CommonAppFunctions.js`), `Models/DioceseURLRouting.cs`, `Models/UserServices.cs`, `Models/CommonConstants.cs`,
`Views/Shared/_LayoutMenu.cshtml`, `Startup.cs`, `OptionCSIS.DBEngine/SQLServerHandler.cs`, and every procedure and
function definition in `optionccom` (read with the read-only helper). Row counts only; no row values.

## Conventions used in the tables

- **Verb**: no action in this area has `[HttpGet]`/`[HttpPost]` or `[ValidateAntiForgeryToken]`, so every action
  answers any verb. The verb shown is the one the UI uses (`GET*` = link or `window.location`, `POST*` = form or AJAX).
- **Route**: an attribute route from `DioceseURLRouting.Administration` where one exists; otherwise the conventional
  area route `/{area}/{controller}/{action}/{id?}` (`Startup.cs`).
- **Permission**: "server" = what the action itself checks; "UI" = what hides the link or button. There is no
  `[Authorize]`, no global filter and no session-presence check in this area (see "Defects and security notes").
- **DioceseID** always comes from the session (`SessionField.DioceseId`), never from the request, unless stated.
  Training actions fall back to diocese **177** when the session value is missing (`?? "177"`).
- **Data access**: `objHandler.FetchDatabyClass<T>` (FOR XML page procedures deserialised into a model),
  `FetchData` and `ExecuteCommand` (`OptionCSIS.DBEngine`). The handler passes every `DataValue` entry as a parameter;
  an unknown parameter makes SQL Server reject the call ("too many arguments").
- **Messages**: toastr text from `OptionCSIS.Framework.MessageCatalog` (`Messages.save_success`/`SaveSuccess` =
  "Saved Successfully.", `save_fail` = "Unable to Save..!", `delete_success` = "Deleted Successfully.",
  `delete_fail` = "Unable to Delete..!", `Exists` = "Exists Already."), passed through `TempData` and written into the
  next page with `@Html.Raw`.
- **Menu (live `_LayoutMenu.cshtml`, Administration drop-down)**: Diocese Profile (always shown); Personnel and User
  Permissions (session key `5001`); School Groups (`5006`); Training (`5013`) and, inside it, PD Certification Periods
  only when DioceseId is 176 or 177; File Library (always shown); Scholarships (out of scope). A second menu that used
  the module rights (`liDioceseProfile`, `liTraining`, ...) is commented out, so module rights have no effect on the menu.
  Staff Directory and User Rights are not in the menu (URL only).
- Procedure R/W notation: `R` read, `W` write (I insert, U update, D delete).

## 1. CertificationPeriods (PD Certification Periods)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| Certification period list | `/pd-certification-periods?OrganizationID=&PeriodLength=` | CertificationPeriods/CertificationPeriodsList | GET* | School filter (all schools of the diocese that share data and are OptionC customers) and a grid of active staff/admins with their current certification range (start year to end year) | server: none. UI: menu shows it only under Training (5013) and only for diocese 176/177 | dbo.Organization (view on Organization_BASE), dbo.UsersSimple (view on Users_BASE, OrganizationIntegrations), PD.DioceseSettings, PD.UserCertificationPeriods | - | `Diocese.administration_getUserCertificationPeriodsPage`, `Diocese.administration_getUserCertificationPeriodsDataPage` | Users listed: Permission IN (4,9), login not disabled, school of the diocese, OptionCCustomer = 1, ShareDataWithDiocese = 1, demo schools excluded except diocese 177. Default period = diocese year start (DioceseSettings.YearStartMonth/Day) of the current year (minus 1 year if still in the future) to one day before next year's start. Start year options: previous period start year (or current year - 10) .. current default start year; end year options: current year + 1 .. current year + 10 | Client-side DataTables export (colvis, copy, CSV, Excel, PDF, print; custom formatter prints "start to end") |
| Save one user's period | `/update-certificate-periods-list?StartYear=&EndYear=&CertificationPageID=&CertificationPageUserID=&OrgID=` | CertificationPeriods/UpdateCertificationPeriodsList | GET* (`window.location.replace`) | Inserts (ID = 0) or updates the user's certification period, then redirects back to the list with the same school filter | server: none | PD.DioceseSettings, dbo.UsersSimple, dbo.Organization | PD.UserCertificationPeriods (I/U) | `Diocese.administration_insertupdateUserCertificationPeriod` | StartDate = DioceseSettings month/day + StartYear; EndDate = StartDate + (EndYear - StartYear) years - 1 day. Raises "User is not in the Diocese" when the user's school is not in the session diocese. No server check that EndYear > StartYear, no overlap check (unique index UserID+StartDate+EndDate only), update does not check that the period ID belongs to the user | Toastr "Saved Successfully." / "Unable to Save..!" titled "Certification Periods" |

- The page loads `~/pd-certification-periods .js` (space in the path): a 404; the page works from inline script.
- `PD.DioceseSettings` has 6 rows (2 of them for dioceses 176/177). For a diocese without a settings row the
  start month/day are NULL, so dates become NULL and the insert fails.
- `PD.UserCertificationPeriods` holds 7 rows: lightly used.

## 2. DioceseProfile

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| View diocese profile | `/diocese-profile` | DioceseProfile/DioceseProfile | GET* | Shows name, website, street, city, state, zip, phone, fax of the session diocese | server: none. UI: inputs disabled unless session `5002` (Admin_UpdateDioceseProfile) = 1; Save button only with 5002 | dbo.Diocese | - | `Diocese.administration_getDioceseProfilePage` (also returns TimeZoneID, ObserveDST, not shown) | - | - |
| Update diocese profile | `/Administration/DioceseProfile/UpdateDioseseDetails` (AJAX from `js/DioceseProfile/diocese-profile.js`) | DioceseProfile/UpdateDioseseDetails | POST* (serialised form, `async:false`) | Updates the diocese row | server: none (UI hides Save without 5002) | - | dbo.Diocese (U: DioName, DioAddress, DioCity, DioState, DioZip, DioPhone, DioFax, DioURL) | `Diocese.administration_updateDioceseProfile` | Client (`js/DioceseProfile/profile.js`, prove plugin): name, street, city, zip required; zip 5 or 10 characters (`^[A-Za-z0-9._%+-]{5}$` or `{10}`, auto-formatted 12345-6789); phone and fax at least 14 masked characters "(000) 000-0000"; website pattern `x.yy`. Max lengths: name 50, website 50 (DB 100), street 50, city 50, zip 10. State from a fixed 52-entry list (50 states + PR + VI). Server: phone and fax stripped to letters/digits (`[^0-9a-zA-Z]`); no server validation | Client toastr "Your profile data has been saved." / "Unable to save!" titled "Diocese Profile"; server sets `TempData` "Saved Successfully." even on failure |

- Defect: the AJAX call uses `dataType: 'html'`, the action returns `Json(bool)`; the string `"false"` is truthy,
  so the success toast is shown even when the update failed.
- `dbo.Diocese` is referenced by 211 other procedures (174 outside the Diocese/DioceseNew schemas): it is the shared
  diocese master of the whole school system.

## 3. FileLibrary

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| File list | `/file-library-list` | FileLibrary/FileLibraryList | GET* | Lists the diocese's library files (title, description, target schools, target audience, added, start, end, available) with edit, delete, access-log and open links | server: session `5030` (`UserRightConstants.Scholarship_General`) must be "1", else redirect `Dashboard/NoAccess`. UI: menu always shows it | dbo.FileUploads | - | `Diocese.administration_getFileUploadListPage` | Target schools: OrganizationTypeID NULL = All Schools, 1 = Catholic Schools, 2 = Religious Ed Schools. Target audience: AvailableToGroup 2 = Staff & Administrators, 4 = Staff, 9 = Administrators | The view checks `File.Exists(Doc_BasePath/Attachment/FileLibrary/Diocese/{DioceseId}/{FilePath})` per row; link opens `DocBaseURL/Attachment/FileLibrary/Diocese/{DioceseId}/{FilePath}` (static URL, no access check) or `Dashboard/FileNotFound` |
| File access log | `/Administration/FileLibrary/FileUploadAccess/{id}` | FileLibrary/FileUploadAccess | GET* (new tab) | Who opened the file: first name, last name, school, first and last access | server: none | dbo.FileUploads, dbo.FileLibraryAccessLogs, dbo.UsersSimple, dbo.Organization | - | `Diocese.administration_getFileUploadAccessedPage` | File must belong to the session diocese | Client export (copy, CSV, Excel, PDF, print) |
| New / edit file form | `/new-file-upload?fileUploadID=` | FileLibrary/NewFileUpload | GET* | Empty form (new) or the file's details; file input only for a new file | server: none | dbo.FileUploads | - | `Diocese.administration_getFileUploadDetailsPage` | Option lists: Schools (1 All, 2 Catholic, 3 Religious Ed), Targets (2, 9, 4) | - |
| Save file | `/Administration/FileLibrary/SaveFileUpLoad` (multipart form) | FileLibrary/SaveFileUpLoad | POST* | New: writes every posted file to disk and inserts a row with the last file's name and size. Edit: updates metadata only (file cannot be replaced) | server: none | - | dbo.FileUploads (I or U) | `Diocese.administration_insertFileUpload`, `Diocese.administration_updateFileUpload` | Client (`plugins/jquery_validation/FileLibrary.js`): file, title, start date, end date required; title and description max 50 (DB: title 50, description 2000, path 100); end date picker cannot be before start date. Server: none (no type, size or extension check; no date order check). Insert constants: OrgID -1, FileUploadCategoryID 1516, IsPublic 0, IsCalendarFile 0. SchoolID 1 -> OrganizationTypeID NULL, 2 -> 1, other -> 2 | **File written to disk** at `Doc_BasePath\Attachment\FileLibrary\Diocese\{DioceseId}\{original file name}` (folder created; an existing file with the same name is silently overwritten). Toastr "Your file data has been saved." / "Unable to Save..!" titled "File Library" |
| Delete file | `/Administration/FileLibrary/DeleteFile?fileID=` | FileLibrary/DeleteFile | GET* (link + JS confirm) | Hard-deletes the row | server: none | - | dbo.FileUploads (D) | `Diocese.administration_deleteFileUpload` | Confirm dialog only. Physical file is not deleted | Toastr "Deleted Successfully." / "Unable to Delete..!" |
| Iframe viewer | `/Administration/FileLibrary/IFrameViewer?URL=` | FileLibrary/IFrameViewer | GET* | Layout-less page with an iframe whose src = request host + `URL` | server: none | - | - | - | No caller found in views or scripts (dead) | - |
| SaveFile (accidental action) | `/Administration/FileLibrary/SaveFile?DioceseId=` | FileLibrary/SaveFile | POST* | Public helper method, therefore an MVC action: saves an uploaded file under a folder built from the **request** `DioceseId` | server: none | - | - (disk) | - | No validation | **Arbitrary file write on the server disk** (see security notes) |

- Defect (SQL): `administration_updateFileUpload` and `administration_deleteFileUpload` filter `WHERE DioceseID = DioceseID`
  (column compared with itself): any `FileUploads` row of any diocese **or school** can be changed or deleted by ID.
- Defect (SQL): `administration_getFileUploadDetailsPage` computes TargetAudience 4/9 from `OrganizationTypeID` instead of
  `AvailableToGroup` (display only; the dropdown uses the correct column).
- `FilePath` stores only the original file name (`files.Split('$')[0]`), not the full path; `fileSize` is a controller field.
- `Uploadfiles(this)` is called by the file input but is not defined anywhere (JS error, harmless).
- The list is gated by permission 5030 (Scholarship), not 5024 (Admin_ManageFiles). 5030 is only offered on the
  permissions page for dioceses 24 and 177, so in practice the list opens only there, while add, edit and delete are open.
- `dbo.FileUploads` holds 11,948 rows, 106 of them diocese files (6 dioceses); the rest are school files. 44 procedures outside
  the Diocese schemas use the table (school file library). `dbo.FileLibraryAccessLogs` (4,496,899 rows) is written by the
  school side when staff open a file; the portal only reads it.

## 4. PersonnelList (Personnel and User Permissions: diocesan users)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| Personnel list | `/diocese-users` | PersonnelList/PersonnelList | GET* | Diocesan users (not deleted): prefix, first, last, suffix, username (blank when no login), login enabled; edit, delete, permissions links | server: none. UI: menu needs `5001` (Admin_ManagePermissions) | Diocese.Users, Access.SiteLogins (SiteID 1), Access.Logins | - | `Diocese.administration_getDiocesanUserListPage` | LoginEnabled = not IsLoginDisabled and a site-1 login exists. Permissions icon only when login enabled | Client export (copy, CSV, Excel, PDF, print) |
| Add / edit user form | `/add-user?UserID=` | PersonnelList/PersonnelListAdd | GET* | New form (Create Logon checked by default) or user details | server: none | Diocese.Users, Access.SiteLogins, Access.Logins | - | `Diocese.administration_getUserDetailsInfoPage` | Password field is filled with the sentinel `nottherealpassword` when a login exists | - |
| Save user | `/add-user-exists` (form post) | PersonnelList/DioceseUsersSave | POST* | Duplicate check, then insert or update the user; creates a site-1 login when logon is enabled and none exists | server: none | Diocese.Users, Access.SiteLogins | Diocese.Users (I/U), Access.Logins (I), Access.SiteLogins (I) | `DioceseNew.Diocese_checkDuplicate`, `Diocese.administration_insertUser`, `Diocese.administration_updateUser`; function `dbo.EncryptUserPassword` | Client (`plugins/jquery_validation/personnellist.js`): username required (letters, digits, `.` `-` `'`, no space, max 30), password and confirm required, min 6, max 30, must match; first and last name required (max 50); email pattern; phones at least 14 masked characters; zip 5 or 10. Gender radio (M default / F). Server: duplicate check intended (same diocese, same username, not deleted) -> warning "Exists Already." titled "User Name" and the form is re-shown; phone stripped (value not used). Insert: empty username -> NEWID; password encrypted with `dbo.EncryptUserPassword` (EncryptByPassPhrase, reversible); IsLoginDisabled = not LogonEnabled. Update: username and password only changed when logon enabled, password only when not the sentinel; DisabledDate set when disabling; LastUserUpdate = now. Unique index (DioID, UserName) is the real duplicate guard | Toastr "Saved Successfully." / "Unable to Save..!" titled "User Details" |
| Delete user | `/Administration/PersonnelList/DeleteUser?userId=` | PersonnelList/DeleteUser | GET* (link + confirm) | Soft delete | server: none | - | Diocese.Users (U: IsDeleted = 1, UserName = NEWID, LastUserUpdate) | `Diocese.administration_deleteUser` | Scoped to the session diocese. Login rows, group memberships, permissions and school-group memberships are left in place | Toastr "Deleted Successfully." (failure message never shown: nested `if` bug) |

- Defect: `DioceseUsersSave` passes `UserID` to `DioceseNew.Diocese_checkDuplicate`, which only declares `@DioID` and
  `@UserName`; SQL Server rejects the call, `FetchData` swallows the error and the scalar reads 0, so the duplicate
  check never fires. A duplicate username then fails on `UX_DioID_UserName` and the user sees the generic "Unable to Save..!".
  (Even if it ran, it does not exclude the edited user, so saving an unchanged username would be flagged.)
- The `Password` input is posted under the name `Password` (not `User.Password`), so the bound value comes from the
  Confirm Password field (`User.Password`).
- `Diocese.Users` (6,926 rows) is referenced by 69 other procedures (33 outside the Diocese schemas). `Access.Logins` /
  `Access.SiteLogins` are the shared login tables (18 / 27 other procedures).

## 5. SchoolGroup

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| School group list | `/school-group-list` | SchoolGroup/SchoolGroupList | GET* | Group name and number of schools; edit and delete links | server: none. UI: menu needs `5006` (Admin_ManageSchoolGroups) | Diocese.SchoolGroups, Diocese.SchoolGroupSchools | - | `Diocese.administration_getSchoolGroupListPage` | - | Default DataTables partial |
| Add / edit group form | `/school-group-add?id=` | SchoolGroup/SchoolGroupAdd | GET* | Name, multi-select of members (diocesan users with an enabled site-1 login) and schools (diocese schools, "name (city)") | server: none | Diocese.SchoolGroups, Diocese.SchoolGroupSchools, Diocese.SchoolGroupMembers, Diocese.Users, Access.SiteLogins, dbo.Organization | - | `Diocese.administration_getSchoolGroupDetailsPage`; function `Diocese.getSchools(@DioceseID, -1, 0, NULL)` | Schools: IsDioceseSchool = 1, demo schools and "Available School" excluded except diocese 177 | - |
| Fetch group details (accidental action) | `/Administration/SchoolGroup/FetchSchoolGroupDetails?SchoolgroupID=` | SchoolGroup/FetchSchoolGroupDetails | GET* | Public helper, so also an action: returns the same page model serialised | server: none | as above | - | as above | - | - |
| Insert group | `/school-group-insert` (AJAX `js/Page-js/new-group.js`) | SchoolGroup/InsertSchoolGroup | POST* (`async:false`) | Creates the group with its schools and members | server: none | dbo.Organization, Access.SiteLogins, Diocese.Users | Diocese.SchoolGroups (I), Diocese.SchoolGroupSchools (I), Diocese.SchoolGroupMembers (I) | `Diocese.administration_insertSchoolGroup`; function `dbo.StringSplit` | Client (`plugins/jquery_validation/NewGroup.js`): name required (max 50), at least one school. Server (SQL): only numeric IDs; schools must belong to the diocese; members must be site-1 logins of diocesan users; one transaction. Unique index (DioceseID, Name) | Client toastr "Your school group has been added." or, on any failure, "School group exist already." (title "School Group"); success panel with "Add Another School Group" |
| Update group | `/school-group-update` (AJAX) | SchoolGroup/UpdateSchoolGroup | POST* | Renames, then replaces all schools and members | server: none | as insert | Diocese.SchoolGroups (U), Diocese.SchoolGroupSchools (D/I), Diocese.SchoolGroupMembers (D/I) | `Diocese.administration_updateSchoolGroup`; `dbo.StringSplit` | Raises "School group not found" when the group is not in the diocese; same filters as insert | Toastr "Your school group has been updated." / "School group exist already." |
| Delete group | `/school-group-delete?id=` | SchoolGroup/DeleteSchoolGroup | GET* (link + confirm) | Deletes schools, members, then the group | server: none | - | Diocese.SchoolGroupSchools (D), Diocese.SchoolGroupMembers (D), Diocese.SchoolGroups (D) | `Diocese.administration_deleteSchoolGroup` | Scoped to the session diocese; one transaction | Toastr "Deleted Successfully." / "Unable to Delete..!" titled "School Group" |

- Business meaning: a diocesan user who is a member of any school group sees only the schools of his groups
  (`Diocese.getSchools`, used by many other Diocese procedures); a user in no group sees all diocese schools. School groups
  are therefore a data-scope (row-level) rule for the whole portal.
- The view references `~/js/Page-js/group.js`, which does not exist (404). The insert action reads `Request.Form`, its
  `id` parameter is unused.

## 6. StaffDirectory (OptionC internal staff, `dbo.I_Logins`)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| Staff directory list | `/Administration/StaffDirectory/OptionCStaffDirectory` (attribute route commented out) | StaffDirectory/OptionCStaffDirectory | GET* | Lists **all** `dbo.I_Logins` rows (OptionC staff of the Viper admin system): name, email, phones, AIM, MSN, Yahoo, ICQ | server: none; not in the menu | dbo.I_Logins | - | inline SQL in `StaffDirectoryRepository.GetStaffDirectoryList` (`SELECT ... FROM dbo.I_Logins`, no IsDeleted filter) | Phones formatted `(###) ###-####` | Sets session `AdministrationMenuActivePage` |
| Add / edit staff form | `/Administration/StaffDirectory/OptionCStaffDirectoryAdd/{id}` | StaffDirectory/OptionCStaffDirectoryAdd | GET* | New: loads user roles for a dropdown. Edit: loads the I_Logins row including its password column into the model | server: none | dbo.I_Logins, dbo.I_UserTypes, NewViper.UserRoles | - | `NewViper.StaffDirectory_CRUD` (@ActionId 3), `NewViper.UserRoles_CRUD` (@ActionId 0) | Edit page throws (NullReference): `UserRoles` is not loaded on edit but the view iterates it | Sets a success toast on load ("Saved Successfully.") |
| Save staff | `/Administration/StaffDirectory/OptionCStaffDirectorySave?Id=` | StaffDirectory/OptionCStaffDirectorySave | POST* | ActionId 1: update I_Logins by ID, or insert when ID = 0 and the email is unused | server: none | dbo.I_Logins, NewViper.ModuleFeatures | dbo.I_Logins (I/U), NewViper.ModuleRights (I on insert) | `NewViper.StaffDirectory_CRUD` (@ActionId 1) | Client: first, last, email marked required (HTML only, `type=email`); phones `type=number`. SQL: insert refused (return -99, ignored by the controller) when the email exists and is not deleted. Update overwrites RoleName, AccessLevel, Schools, Support, Documentation, Bugs, Reports, DTSRequest, Disabled, RoleId, IsTrainer, address fields with defaults ('' / 0 / NULL) because the portal does not send them. Insert stores the password as entered (plain text) and grants module rights (features 1, 54 and the `liExportOptions` features). Role dropdown has no `name`, so RoleId is never posted | Redirect to list; no message |
| Delete staff | `/Administration/StaffDirectory/OptionCStaffDirectoryDelete/{id}` | StaffDirectory/OptionCStaffDirectoryDelete | GET* (link + confirm) | Soft delete (IsDeleted = 1) | server: none | - | dbo.I_Logins (U) | `NewViper.StaffDirectory_CRUD` (@ActionId 2) | - | Toastr "Deleted Successfully." |

- `StaffDirectorylist.cshtml` (DataSet model) has no action: orphan view.
- This controller manages the OptionC staff accounts of another system (80 rows; 88 other procedures, 82 outside the
  Diocese schemas). It has no diocese scope at all. Recommend not migrating it (see open questions).

## 7. Training (diocesan PD training events)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| Event list | `/training-event-list?MonthsBack=` | Training/TrainingList | GET* | Diocese events (not deleted, OrganizationID NULL): subject, first session, registration start/end, number of sessions, capacity, registrations | server: none. UI: menu needs `5013` (Admin_ManageTrainingEvents) | PD.Events, PD.EventSessions, PD.Registrations, dbo.StateList (view on States_Full) | - | `Diocese.administration_getTrainingEventListPage` | Filter: All (-1) or 1..6 months back = events whose last session starts on or after today minus N months. Registration count = status 0 (Registered) or 2 (Waitlisted). Events without sessions are not listed (inner join) | Default DataTables partial |
| Add event form | `/Add-training-event` | Training/AddTrainingList | GET* | Empty form with category, time-of-day lists | server: none | PD.DioceseCategories, PD.DioceseSubCategories, PD.DioceseTimes, PD.Events, PD.Registrations, PD.EventSessions, PD.Attendance, dbo.StateList | - | `Diocese.administration_getTrainingEventDetailsPage` (@EventID -1) | Categories: diocese's, available, not deleted | - |
| Sub-category lookup | `/Administration/Training/GetSubCategory` (AJAX) | Training/GetSubCategory | POST* (`async:false`) | Sub-categories of a category | server: none | PD.DioceseSubCategories | - | `Diocese.administration_getTrainingEventSubCategoryPage` | Available, not deleted, same diocese | - |
| Insert event | `/Administration/Training/SaveTrainingEvent` (AJAX, both forms serialised) | Training/SaveTrainingEvent | POST* | Inserts the event and its sessions (sessions sent as XML) | server: none | dbo.StateList | PD.Events (I), PD.EventSessions (I) | `Diocese.administration_insertTrainingEvent` | Client (`js/Training/training_validation.js`, `EventSessions.js`): title (max 90), registration start and end, content (CKEditor), category, sub-category, time type, capacity (digits, max 4), city (max 40), state required; per session start, end, credit hours, instructor (max 90), location (max 90) required; max 5 sessions (sheepIt). Server: a session is kept only when Instructor is not empty; at most 10 sessions read; empty description saved as "Test"; TimeOfDayID omitted when 0; state abbreviation mapped to StateID; one transaction. No server check of required fields, dates order or capacity. Note: the client only waits for the sessions form validation (`dfd && dfd1.done`) | Client toastr "Saved Successfully." / "Unable to save..!" titled "Training Details"; returns 99 / -99 |
| Edit event form | `/Administration/Training/TrainingDetails?EventID=` | Training/TrainingDetails | GET* | Event, sessions, counts; buttons View Registrations, Print Sign In Sheet (per session), Record Attendance (per session) | server: none | as Add form | - | `Diocese.administration_getTrainingEventDetailsPage` | Event must be diocese-level and not deleted, else "The event you requested does not exist!" | **Print Sign In Sheet** opens `http://reportv2.allnewoptionc.com/DioAttendanceSignReport.aspx?DioceseID={session diocese}&classID={sessionID}` (external report server, plain HTTP) |
| Update event | `/Administration/Training/UpdateTrainingEvent` (AJAX) | Training/UpdateTrainingEvent | POST* | Updates the event; deletes removed sessions, updates existing, inserts new; propagates changes to staff PD records | server: none | dbo.StateList, PD.Attendance | PD.Events (U), PD.EventSessions (D/U/I), SMS.ProfessionalDevelopmentEvents_BASE (U) | `Diocese.administration_updateTrainingEvent` (then EXEC `administration_getTrainingEventDetailsPage`) | Same client rules; content required. Server SQL: only diocese-level events of the session diocese; a session not in the posted list is deleted **unless it has attendance** (silently kept); existing staff PD records of the posted sessions get Activity = title, category, sub-category, hours, location, city, state, instructor, start date (TimeOfDayID assignment is a no-op) | Toastr "Event has been updated Successfully." / "Unable to Update..!"; returns 1 / 2 |
| Delete event | `/Administration/Training/DeleteTraining?EventID=` | Training/DeleteTraining | GET* (link + confirm) | Soft delete | server: none | - | PD.Events (U: IsDeleted, UpdatedDateTime) | `Diocese.administration_deleteTrainingEvent` | Diocese-level events only. Registrations, attendance and PD records stay | Toastr "Deleted Successfully." / "Unable to Delete..!" titled "Training Details" |
| Registrations page | `/Event-Registration?ID=` | Training/EventRegistrations | GET* | Registrants (name, teaches, email, phone, school, status), email list, staff picker, school picker | server: none | PD.Events, PD.Registrations, PD.RegistrationStatuses, dbo.Users (view on Users_BASE + SMS.Families/FamilyUsers), dbo.Organization, PD.EventSessions, PD.Attendance, dbo.UsersSimple, dbo.Terms, dbo.Classes, dbo.Courses, dbo.GradeLevels | - | `Diocese.administration_getTrainingEventRegistrationPage`; functions `dbo.StaffCoursesTaught`, `Diocese.getSchools(@DioceseID,-1,0,1)`; `DioceseNew.general_getStaffLookupPage` | Registrants only from diocese schools (IsDioceseSchool = 1). School picker: Catholic schools (type 1) with OptionCProfessionalDevelopment or OptionCSMS. Staff picker: all active staff/admins (Permission 4, 9) of diocese customer schools, loaded in full (search parameter not used) | "Show Email List" builds a `;`-separated list for copy |
| Approve / unregister one user | `/Administration/Training/UpdateTrainingEventRegistrations?TrainingEvent=&user=&remove=` | Training/UpdateTrainingEventRegistrations | GET* (link; confirm on unregister) | remove=false: set status to Registered (0) ("Add to event" shown when status != 0). remove=true: delete the registration | server: none | PD.EventSessions, PD.Attendance, PD.Events | PD.Registrations (U/D) | `Diocese.administration_updateTrainingEventRegistration` | Unregister refused when the user attended any session: "Registration cannot be removed if the user has attended a session." (link only shown when attendance = 0) | Toastr "The user has been removed from the event." / "The user has  been added to the event." / error variants, title "Event Registration" |
| Add selected staff | `/Administration/Training/AddUsersToEvent` (AJAX FormData `users`, `eventID`) | Training/AddUsersToEvent | POST* | Registers the selected users (status 0) | server: none | dbo.UsersSimple, dbo.Organization, PD.Registrations | PD.Registrations (I) | `Diocese.administration_registerUsers`; `dbo.StringSplit` | Client: at least one user ("This field is required."). SQL: user must be in a school of the diocese; already registered users skipped (unique EventID+UserID). No capacity, registration window or event-diocese check; list parameter VARCHAR(1000) truncates long selections | Toastr "Saved Successfully." / "Unable to Save..!"; page reload |
| Add / remove all staff of a school | `/Administration/Training/registerschool` (AJAX FormData `eventID`, `organizationID`, `remove`) | Training/registerschool | POST* (after confirm "add all staff for this school" / "remove all registrations for this school") | remove=0: register every active staff/admin of the school not yet registered. remove=1: delete the school's registrations except users with attendance | server: none | PD.Events, dbo.UsersSimple, PD.EventSessions, PD.Attendance | PD.Registrations (I/D) | `Diocese.administration_updateTrainingEventRegistrationSchool` | Event must be diocese-level of the session diocese ("Event not found"); school not checked against the diocese; no capacity check | Toastr "The school has  been added to the event." / "The school has been removed from the event." / error variants |
| Unregister school (dead) | `/Administration/Training/Unregisterschool` | Training/Unregisterschool | POST* | Despite its name calls `administration_registerUsers` (registers users) | server: none | as AddUsersToEvent | PD.Registrations (I) | `Diocese.administration_registerUsers` | No caller in views or scripts | - |
| Attendance page | `/event-attendance?EventSessionID=` | Training/EventAttendance | GET* | Registered (status 0) users of the session's event with an Attended checkbox and a check-all box | server: none | PD.EventSessions, PD.Events, PD.Registrations, dbo.Users, dbo.Organization, PD.Attendance | - | `Diocese.administration_getTrainingEventAttendancePage` | Diocese-level, not deleted events only | - |
| Mark attendance | `/Administration/Training/updateEventAttendance?eventSessionID=&userID=&isChecked=` (AJAX, `js/EventAttendance/event-attendance.js`) | Training/updateEventAttendance | POST* | Attended = 1: insert attendance and a verified staff PD record; 0: delete both. userID -1 = all registered users (check-all) | server: none | PD.Events, PD.EventSessions, PD.Registrations | PD.Attendance (I/D), SMS.ProfessionalDevelopmentEvents_BASE (I/D) | `Diocese.administration_updateTrainingEventAttendance` | Only registered (status 0) users of a diocese-level event of the session diocese; no duplicates. PD record: Activity = title, category, sub-category, city, state, time of day, hours = session credit hours, instructor, location, IsVerified = 1, StartDate = session start (session **end** for diocese 176) | Client toastr "Attendance saved successfullly" on any HTTP 200 (even when the save failed); the server also sets a wrong TempData text ("The school has been removed from the event.") shown on the next page |

- Business rules worth keeping: a registration with attendance cannot be removed; a session with attendance cannot be
  deleted; attendance creates the staff's verified PD credit (`SMS.ProfessionalDevelopmentEvents_BASE`), which is the
  school system's professional-development record (5 other procedures, all outside the Diocese schemas), and event edits
  flow into those records.
- Registration statuses (`PD.RegistrationStatuses`): 0 Registered, 1 Completed, 2 Waitlisted, 3 No-show, 4 Holding for
  Approval. Data: 52,228 rows status 0, 1,505 status 2. Capacity is stored and shown but never enforced here.
- Volumes: PD.Events 2,325 (1,395 diocese-level, 5 dioceses with live events), PD.EventSessions 2,574, PD.Registrations
  53,733, PD.Attendance 34,140, ProfessionalDevelopmentEvents_BASE 154,511 (34,753 linked to an event session).
  PD.* tables are shared with the school PD module (20 to 24 other procedures each).
- Session date/time values are serialised with the server culture (`DateTime.ToString()`) into XML and read with
  `.value('...','SMALLDATETIME')`; the edit page builds the session JavaScript array with `@Html.Raw` and broken escaping
  (instructor `'` replaced with `/'`).
- `wwwroot/js/Training/details.js` (calls `/services/administration/training/...`, starts with `alert()`) is not
  loaded by any view: dead.

## 8. UserRight (user permissions and module rights)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules/validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| User permissions page | `/user-permissions?siteLoginID=` | UserRight/UserPermissions | GET* (from the personnel list) | Username, Enabled, Groups multi-select, Custom Permissions multi-select, description of each permission group | server: none. UI: reached from the personnel list (menu 5001) | Access.SiteLogins, Access.Logins, Diocese.Users, Access.Groups, Access.GroupMembers, Access.GroupPermissions, Access.Permissions, Access.SiteLoginPermissions | - | `Diocese.administration_getUserPermissionsPage` | Site 1 only. Custom permissions hide 5000 (General); 5030 (Scholarship) only for dioceses 24, 177; 5035/5036 (Ad hoc create/view) only for dioceses 177, 17, 119, 121, 24. The login lookup does **not** filter by diocese | - |
| Update user permissions | `/Administration/UserRight/UpdateUserPermission` (form post) | UserRight/UpdateUserPermission | POST* | Sets enabled flag, replaces group memberships and custom permissions | server: none | Access.SiteLogins, Diocese.Users, Access.Groups, Access.Permissions | Diocese.Users (U: IsLoginDisabled), Access.GroupMembers (D/I), Access.SiteLoginPermissions (D/I) | `Diocese.administration_updateUserPermissions`; `dbo.StringSplit` | SQL: login must belong to a user of the session diocese ("User not found"); one transaction; only numeric IDs. Group and permission IDs are **not** checked against site 1 or the diocese restrictions above | Toastr "Saved Successfully." / "Unable to Save..!" titled "Permission Details"; redirect to the personnel list. Effective at the user's next login (permissions are copied into the session at login) |
| Module rights page | `/diocese-user-right?UserId=&ModuleId=` | UserRight/UserRight | GET* (URL only) | User dropdown (active diocesan users), module dropdown, grid of module/sub-module with Access/Deny switches | server: none | Diocese.Users (`SELECT *`, includes the encrypted password column), DioceseNew.ModuleFeatures, DioceseNew.ModuleRights | - | `DioceseNew.GetModuleRightByUserId` | Module dropdown skips the first module (loop starts at 1) | Sets session `AdministrationMenuActivePage` |
| Save module rights | `/Administration/UserRight/SaveUserRights` (AJAX) | UserRight/SaveUserRights | POST* (`async:false`) | Creates missing ModuleRights rows (AccessRight 0) for the posted features and sets AccessRight per feature; UserId 0 applies to every active user of the diocese | server: none | DioceseNew.ModuleFeatures, Diocese.Users | DioceseNew.ModuleRights (I/U) | `DioceseNew.SaveUserRights`; `dbo.splitstring`, `dbo.System_PopLongInts` | Lists are comma-separated feature IDs and 1/0 flags. Parameter names are sent with a trailing space (`"FeatureId "`) | Client toastr "Saved Successfully." / "Unable to save the information..!" titled "User Rights" |

- Module rights (`DioceseNew.ModuleRights`, 252 rows, 1 diocese; 28 features) are loaded into the session at login, but
  only the commented-out menu reads them: the feature has no visible effect today.
- Permission model actually used: `Access.Groups` (12 for site 1) bundle `Access.Permissions` (32 for site 1) through
  `Access.GroupPermissions`; a login gets groups (`Access.GroupMembers`, 1,980 rows) and custom permissions
  (`Access.SiteLoginPermissions`, 9,392 rows); at login each permission ID becomes a session key "50xx" = "1".
- Defect: `UserRightConstants.Admin_AddUpdateDeleteUsers = "5003"` while the enum says 5007 (`Parish_AddUpdateDelete`
  is also 5003). Not used in this area, but a trap for the migration mapping.

## Tables and procedures of this area

### Tables

"Other procs" = procedures in `optionccom` (sys.sql_expression_dependencies) that reference the table, excluding the
41 procedures of this area; "outside Diocese schemas" = of those, the ones not in schema `Diocese` or `DioceseNew`
(the school system and other systems). No cross-database reference and no trigger exists on these tables or in these
procedures.

| Table | R/W in this area | Rows | Other procs | Outside Diocese schemas | Functions/views/triggers referencing |
|---|---|---|---|---|---|
| PD.UserCertificationPeriods | R/W | 7 | 2 | 1 | 0 |
| dbo.Diocese | R/W | 189 | 211 | 174 | 6 |
| dbo.FileUploads | R/W | 11,948 (106 diocese) | 45 | 44 | 1 |
| Diocese.Users | R/W | 6,926 | 69 | 33 | 0 |
| Access.Logins | R/W | n/a | 18 | 1 | 0 |
| Access.SiteLogins | R/W | 625 (site 1) | 27 | 4 | 0 |
| Diocese.SchoolGroups | R/W | 49 | 8 | 2 | 0 |
| Diocese.SchoolGroupSchools | R/W | 770 | 10 | 2 | 4 |
| Diocese.SchoolGroupMembers | R/W | 51 | 3 | 0 | 1 |
| dbo.I_Logins | R/W | 80 | 88 | 82 | 3 |
| NewViper.ModuleRights | W | n/a | 8 | 8 | 0 |
| DioceseNew.ModuleRights | R/W | 252 | 1 | 0 | 0 |
| Access.GroupMembers | R/W | 1,980 | 12 | 9 | 0 |
| Access.SiteLoginPermissions | R/W | 9,392 | 4 | 1 | 0 |
| PD.Events | R/W | 2,325 (1,395 diocese-level) | 25 | 24 | 0 |
| PD.EventSessions | R/W | 2,574 | 22 | 21 | 0 |
| PD.Registrations | R/W | 53,733 | 21 | 20 | 0 |
| PD.Attendance | R/W | 34,140 | 7 | 7 | 0 |
| SMS.ProfessionalDevelopmentEvents_BASE | W | 154,511 | 5 | 5 | 1 |

Read only: dbo.Organization (view on dbo.Organization_BASE), dbo.UsersSimple (view on dbo.Users_BASE,
dbo.OrganizationIntegrations), dbo.Users (view on dbo.Users_BASE, SMS.Families, SMS.FamilyUsers), dbo.StateList (view on
dbo.States_Full), PD.DioceseSettings (6), dbo.FileLibraryAccessLogs (4,496,899), Access.Groups, Access.GroupPermissions,
Access.Permissions, DioceseNew.ModuleFeatures (28), NewViper.UserRoles, NewViper.ModuleFeatures, dbo.I_UserTypes,
PD.DioceseCategories, PD.DioceseSubCategories, PD.DioceseTimes, PD.RegistrationStatuses (5), dbo.Terms, dbo.Classes,
dbo.Courses, dbo.GradeLevels (through `dbo.StaffCoursesTaught`).

### Procedures and functions

| Object | Called by | R/W | Tables |
|---|---|---|---|
| Diocese.administration_getUserCertificationPeriodsPage | CertificationPeriodsList | R | Organization |
| Diocese.administration_getUserCertificationPeriodsDataPage | CertificationPeriodsList | R | PD.DioceseSettings, UsersSimple, Organization, PD.UserCertificationPeriods |
| Diocese.administration_insertupdateUserCertificationPeriod | UpdateCertificationPeriodsList | W | PD.UserCertificationPeriods (I/U); R PD.DioceseSettings, UsersSimple, Organization |
| Diocese.administration_getDioceseProfilePage | DioceseProfile | R | dbo.Diocese |
| Diocese.administration_updateDioceseProfile | UpdateDioseseDetails | W | dbo.Diocese (U) |
| Diocese.administration_getFileUploadListPage | FileLibraryList | R | dbo.FileUploads |
| Diocese.administration_getFileUploadAccessedPage | FileUploadAccess | R | FileUploads, FileLibraryAccessLogs, UsersSimple, Organization |
| Diocese.administration_getFileUploadDetailsPage | NewFileUpload | R | dbo.FileUploads |
| Diocese.administration_insertFileUpload | SaveFileUpLoad | W | dbo.FileUploads (I) |
| Diocese.administration_updateFileUpload | SaveFileUpLoad | W | dbo.FileUploads (U, diocese filter broken) |
| Diocese.administration_deleteFileUpload | DeleteFile | W | dbo.FileUploads (D, diocese filter broken) |
| Diocese.administration_getDiocesanUserListPage | PersonnelList | R | Diocese.Users, Access.SiteLogins, Access.Logins |
| Diocese.administration_getUserDetailsInfoPage | PersonnelListAdd | R | Diocese.Users, Access.SiteLogins, Access.Logins |
| DioceseNew.Diocese_checkDuplicate | DioceseUsersSave | R | Diocese.Users (call fails, see defects) |
| Diocese.administration_insertUser | DioceseUsersSave | W | Diocese.Users (I), Access.Logins (I), Access.SiteLogins (I) |
| Diocese.administration_updateUser | DioceseUsersSave | W | Diocese.Users (U), Access.Logins (I), Access.SiteLogins (I) |
| Diocese.administration_deleteUser | DeleteUser | W | Diocese.Users (U) |
| Diocese.administration_getSchoolGroupListPage | SchoolGroupList | R | SchoolGroups, SchoolGroupSchools |
| Diocese.administration_getSchoolGroupDetailsPage | SchoolGroupAdd, FetchSchoolGroupDetails | R | SchoolGroups, SchoolGroupSchools, SchoolGroupMembers, Diocese.Users, Access.SiteLogins, Organization; fn Diocese.getSchools |
| Diocese.administration_insertSchoolGroup | InsertSchoolGroup | W | SchoolGroups (I), SchoolGroupSchools (I), SchoolGroupMembers (I); R Organization, Access.SiteLogins, Diocese.Users |
| Diocese.administration_updateSchoolGroup | UpdateSchoolGroup | W | SchoolGroups (U), SchoolGroupSchools (D/I), SchoolGroupMembers (D/I) |
| Diocese.administration_deleteSchoolGroup | DeleteSchoolGroup | W | SchoolGroupSchools (D), SchoolGroupMembers (D), SchoolGroups (D) |
| NewViper.StaffDirectory_CRUD | OptionCStaffDirectoryAdd/Save/Delete | R/W | dbo.I_Logins (I/U/R), dbo.I_UserTypes, NewViper.ModuleRights (I), NewViper.ModuleFeatures |
| NewViper.UserRoles_CRUD | OptionCStaffDirectoryAdd | R (ActionId 0) | NewViper.UserRoles, dbo.I_UserTypes (the proc can also write UserRoles; not used here) |
| inline SQL (StaffDirectoryRepository) | OptionCStaffDirectory | R | dbo.I_Logins |
| Diocese.administration_getUserPermissionsPage | UserPermissions | R | Access.SiteLogins, Access.Logins, Diocese.Users, Access.Groups, Access.GroupMembers, Access.GroupPermissions, Access.Permissions, Access.SiteLoginPermissions |
| Diocese.administration_updateUserPermissions | UpdateUserPermission | W | Diocese.Users (U), Access.GroupMembers (D/I), Access.SiteLoginPermissions (D/I) |
| DioceseNew.GetModuleRightByUserId | UserRight | R | Diocese.Users, DioceseNew.ModuleFeatures, DioceseNew.ModuleRights |
| DioceseNew.SaveUserRights | SaveUserRights | W | DioceseNew.ModuleRights (I/U); R ModuleFeatures, Diocese.Users; calls dbo.System_PopLongInts |
| Diocese.administration_getTrainingEventListPage | TrainingList | R | PD.Events, PD.EventSessions, PD.Registrations, StateList |
| Diocese.administration_getTrainingEventDetailsPage | AddTrainingList, TrainingDetails, (end of updateTrainingEvent) | R | PD.Events, PD.DioceseCategories, PD.DioceseSubCategories, PD.DioceseTimes, PD.Registrations, PD.EventSessions, PD.Attendance, StateList |
| Diocese.administration_getTrainingEventSubCategoryPage | GetSubCategory | R | PD.DioceseSubCategories |
| Diocese.administration_insertTrainingEvent | SaveTrainingEvent | W | PD.Events (I), PD.EventSessions (I); R StateList |
| Diocese.administration_updateTrainingEvent | UpdateTrainingEvent | W | PD.Events (U), PD.EventSessions (D/U/I), SMS.ProfessionalDevelopmentEvents_BASE (U); R PD.Attendance, StateList |
| Diocese.administration_deleteTrainingEvent | DeleteTraining | W | PD.Events (U) |
| Diocese.administration_getTrainingEventRegistrationPage | EventRegistrations | R | PD.Events, PD.Registrations, PD.RegistrationStatuses, dbo.Users, Organization, PD.EventSessions, PD.Attendance; fn StaffCoursesTaught, Diocese.getSchools |
| DioceseNew.general_getStaffLookupPage | EventRegistrations | R | Organization, UsersSimple |
| Diocese.administration_updateTrainingEventRegistration | UpdateTrainingEventRegistrations | W | PD.Registrations (U/D); R PD.EventSessions, PD.Attendance, PD.Events |
| Diocese.administration_registerUsers | AddUsersToEvent, Unregisterschool | W | PD.Registrations (I); R UsersSimple, Organization |
| Diocese.administration_updateTrainingEventRegistrationSchool | registerschool | W | PD.Registrations (I/D); R PD.Events, UsersSimple, PD.EventSessions, PD.Attendance |
| Diocese.administration_getTrainingEventAttendancePage | EventAttendance | R | PD.EventSessions, PD.Events, PD.Registrations, dbo.Users, Organization, PD.Attendance |
| Diocese.administration_updateTrainingEventAttendance | updateEventAttendance | W | PD.Attendance (I/D), SMS.ProfessionalDevelopmentEvents_BASE (I/D); R PD.Events, PD.EventSessions, PD.Registrations |
| fn Diocese.getSchools | getSchoolGroupDetailsPage, getTrainingEventRegistrationPage (and many other portal procs) | R | SchoolGroupMembers, SchoolGroupSchools, Organization |
| fn dbo.StaffCoursesTaught | getTrainingEventRegistrationPage | R | UsersSimple, Terms, Classes, Courses, GradeLevels; fn System_getCurrentSchoolYearID |
| fn dbo.EncryptUserPassword | insertUser, updateUser | - | EncryptByPassPhrase with a passphrase hard-coded in the function body (value not reproduced) |
| fn dbo.StringSplit, fn dbo.splitstring, proc dbo.System_PopLongInts | list parsing | - | none |

## Defects and security notes

Critical and high (authorization, data integrity):

1. **No authentication or authorization on the server.** No `[Authorize]`, no global filter, no session check. Every
   action runs for any caller; only `FileLibraryList` checks a permission (and the wrong one, 5030). Menu and button hiding
   is the only gate. Without a session most procedures receive DioceseID NULL and touch nothing, except:
   - Training actions default to **diocese 177** (`?? "177"`), so an anonymous request can create, change and delete
     diocese 177 training events, registrations and attendance;
   - StaffDirectory has no diocese scope: anonymous read of all OptionC staff contact data and add/edit/delete of
     `dbo.I_Logins` accounts (another system's staff accounts; plain-text passwords stored on insert);
   - FileLibrary update/delete (next item) and `SaveFile`.
2. **FileUploads cross-tenant tampering**: `administration_updateFileUpload` / `administration_deleteFileUpload` use
   `WHERE DioceseID = DioceseID`, so any of the 11,948 diocese **and school** file rows can be edited or deleted by ID.
3. **Arbitrary file write / path traversal**: `FileLibraryController.SaveFile(IFormFile, string DioceseId)` is public and
   so an action; the folder comes from the request value and the file name from the upload (`file.FileName`, not
   sanitised). `SaveFileUpLoad` also uses the raw upload file name. No extension, content-type or size check; same-name
   files are overwritten.
4. **Permission escalation**: `UpdateUserPermission` accepts any group and permission IDs (no site or diocese filter),
   bypassing the UI restriction of 5030/5035/5036 to certain dioceses; no check that the caller holds 5001.
   `getUserPermissionsPage` does not filter the login by diocese (reads another diocese's username and name).
5. **IDOR in SQL**: `insertupdateUserCertificationPeriod` updates by period ID without checking user or diocese;
   `registerUsers` does not check that the event belongs to the diocese; `updateTrainingEventRegistrationSchool` does not
   check that the school belongs to the diocese; `updateTrainingEvent` updates staff PD records by posted session ID
   without tying them to the event.
6. **CSRF**: no anti-forgery token anywhere; deletes are plain GET links (file, user, school group, training event,
   staff, unregister).
7. **XSS**: `OptionCStaffDirectory` renders `ICQName` with `@Html.Raw`; `StaffDirectorylist` renders OfficePhone and
   ICQName raw; `TrainingDetails` injects instructor and location into a script block with `@Html.Raw` and broken
   escaping; training descriptions are CKEditor HTML stored as-is (sanitisation needed in the new system).
8. **External report server** for sign-in sheets over plain HTTP with the diocese ID in the query string.
9. Passwords: diocesan user passwords are reversible (`EncryptByPassPhrase`, key inside `dbo.EncryptUserPassword`);
   `GetModuleRightByUserId` returns `SELECT *` of `Diocese.Users` including the encrypted password column; StaffDirectory
   edit loads the I_Logins password into the model.

Functional defects:

10. Duplicate-username check never runs (`Diocese_checkDuplicate` called with an extra `@UserID`); the unique index gives a
    generic failure instead.
11. Diocese profile: success toast shown even on failure (`"false"` string is truthy).
12. Attendance: success toast on every HTTP 200; wrong TempData text ("The school has been removed from the event.").
13. Training save: client waits only for the sessions-form validation; empty description stored as "Test"; sessions
    without an instructor silently dropped; sessions with attendance silently kept when removed; `TimeOfDayID = TimeOfDayID`
    no-op in the PD record update; capacity never enforced; registration window not enforced on admin registration.
14. `Unregisterschool` registers users (calls `registerUsers`); not called by the UI.
15. StaffDirectory edit page crashes (UserRoles null); update resets role and flag columns of `I_Logins` to defaults;
    role dropdown not posted; list shows deleted rows.
16. FileLibrary: physical file not deleted with the row; `getFileUploadDetailsPage` TargetAudience uses the wrong column;
    missing scripts (`Uploadfiles`, `~/js/Page-js/group.js`, `~/pd-certification-periods .js`).
17. PD Certification Periods fail for dioceses without a `PD.DioceseSettings` row (NULL dates).
18. Module rights (UserRight page) are saved but nothing reads them (menu that used them is commented out); module
    dropdown skips the first module.
19. Hard-coded diocese IDs: 176/177 (cert periods menu, attendance date rule for 176, demo schools for 177, session
    fallback 177), 24/177 and 177/17/119/121/24 (permission visibility).
20. `UserRightConstants.Admin_AddUpdateDeleteUsers = "5003"` vs enum 5007.
21. Performance: the registration page loads every staff member of the diocese into one select; the access-log query
    groups `dbo.FileLibraryAccessLogs` (4.5 M rows; index OrgID, FileID, UserID, so FileID is not a leading key).

## Open questions

1. Should the new system enforce the permissions the menu implies (5001 personnel/permissions, 5002 profile update, 5006
   school groups, 5013 training and certification periods, 5024 files) on every endpoint? Which permission should guard the
   File Library: 5024 (Admin_ManageFiles) or 5030 as today?
2. StaffDirectory edits OptionC's internal staff (`dbo.I_Logins`, Viper system). Drop it from the Diocese migration?
3. Module rights (`DioceseNew.ModuleRights`, UserRight page): drop, since nothing reads them, or replace the group and
   permission model with them?
4. PD Certification Periods are shown only to dioceses 176/177 and hold 7 rows; keep it as a general feature with a
   per-diocese year start setting, or limit it?
5. Attendance writes the staff's PD credit into `SMS.ProfessionalDevelopmentEvents_BASE` (school system). In the new
   system, who owns that record: the Diocese service (writing into the school schema) or an integration event?
   Keep the diocese 176 rule (credit dated at the session end)?
6. Should capacity, waitlist (status 2) and the registration window be enforced when the diocese adds registrants?
   How do statuses 1, 3 and 4 get set (school side?), since this area only sets 0 or deletes?
7. Sign-in sheet printing uses an external report server: rebuild the report in the new system?
8. File storage: keep the per-diocese disk folder under `Doc_BasePath`, or move to blob storage? File type and size
   limits? Should delete remove the physical file? Files open through a public static URL today: must downloads be
   authorised and logged (the school side logs access into `FileLibraryAccessLogs`)?
9. Training description is HTML (CKEditor): which sanitiser and allowed tags?
10. Is `Diocese.getSchools` school-group scoping (a user in a group sees only that group's schools) to be kept as the
    row-level rule of the whole Diocese service?
11. Password migration: legacy diocesan passwords are decryptable with the legacy passphrase; confirm the plan to
    re-encrypt them with the new `fn_PasswordEncrypt`.
12. Session date strings for training sessions depend on the server culture: confirm the production culture (en-US)
    so legacy data is interpreted correctly.
