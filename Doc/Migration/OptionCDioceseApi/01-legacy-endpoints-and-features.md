# Legacy OptionC Diocese API: features and endpoints

Written 2026-11-18 as a reference of what the old system offers, so the owner can choose which functionality the new Diocese portal takes over. Read only: nothing in the legacy source or database was changed, and nothing is built from this document until the owner decides.

| | |
|---|---|
| Legacy API | `D:\Project\OptionC_React_SRC\BackEnd\OptionCMicroservice\OptionC.Diocese\OptionC.Diocese.csproj` (.NET 10, port 5012 in `launchSettings.json`) |
| Business layer | `BackEnd\OptionCService\OptionC.DioceseService` |
| Data layer | `BackEnd\OptionCInfrastructure\OptionC.DioceseInfrastructure` (Dapper repositories; procedure names in `StroredProc.cs`, inline SQL in `SQLQueryText.cs`) |
| Legacy frontend | `D:\Project\OptionC_React_SRC\FrontEnd\diocese` (React, Vite) |
| Database | `optionccom` (the legacy database also used by the OptionCSIS school system) |

How this was produced: every controller was parsed for its actions (verb, action name, parameters and the `Purpose` text of the action's own comment); each action was followed through the service and repository classes of its own controller to the stored procedures it calls; the routes of the React app were read per module. Section 3 lists the features with their functionality; section 4 lists every endpoint.

## Contents

1. [How the legacy API works](#1-how-the-legacy-api-works)
2. [Counts](#2-counts)
3. [Features and functionality](#3-features-and-functionality)
4. [Endpoint catalogue](#4-endpoint-catalogue)
5. [Notes on the legacy API](#5-notes-on-the-legacy-api)

## 1. How the legacy API works

| Topic | Fact |
|---|---|
| Route | `api/v1/{Controller}/{Action}`; parameters in the query string, request bodies as JSON |
| Answer | a `ResultArgs` envelope (status code, message, data) |
| Sign-in | `Auth/Login` checks the diocese user (procedure `DioceseNew.DioceseLogin`) and returns a JWT; `Auth/AutoLogin` signs in with a one-time transfer id |
| Current user | read from the JWT claims (user id, site login) by a middleware |
| Data access | stored procedures of `optionccom` through Dapper; a few statements as inline SQL; files in Azure Blob storage (file library, data-request submissions, scholarship documents) |

## 2. Counts

| | Count |
|---|---|
| Controllers | 26 |
| Features (one per controller, section 3) | 26, in 12 modules |
| Endpoints | **155**: GET 107, POST 35, PUT 3, DELETE 10 |
| Endpoints that change data (POST, PUT, DELETE) | 48 |
| Endpoints traced to their stored procedures | 92 (the other 63 go through helper methods, another service, inline SQL or file storage and are marked "not traced") |

| Module | Features | Endpoints |
|---|---|---|
| Sign-in and shell | Sign In, Menu, Header Notifications | 7 |
| Dashboard | Dashboard | 2 |
| Administration | Diocese Profile, Diocesan Users, User Permissions, PD Certification Periods, File Library, Training Events | 31 |
| Organization | Parishes, Catholic Schools, Religious Ed Schools, U.S. Diocese Directory | 11 |
| People | Parish Clergy, Catholic School Directory, Religious Ed Directory, Diocese Staff Directory, Student Search | 10 |
| School Groups | School Groups | 5 |
| Communication | Notifications, Data Requests | 18 |
| Reports | Reports and Ad Hoc Reports | 46 |
| Scholarship | Scholarship Program | 21 |
| Profile | My Profile | 3 |
| Support | Support | 1 |
| **Total** | **26** | **155** |

## 3. Features and functionality

Each feature gives what it is for, the screens of the legacy React app, and its functionality: one line per endpoint, in the words of the endpoint's own comment, with the verb and action name (section 4 has the route, parameters and procedures).

### Sign-in and shell

#### 3.1 Sign In

Signs a diocese user in to the legacy portal: the diocese list of the logon page, sign-in with user name and password (a JWT is issued), auto-login with a one-time transfer id from another OptionC site, sign-out.

- Screens of the legacy app: auth/*, login, forgot-password
- Endpoints: 4 (`AuthController`, catalogue section 4)

Functionality:

- Obtains metadata (such as the list of active dioceses) necessary to render the client logon dropdown and page UI. (`GET GetLogonPage`)
- Performs manual sign-in using username and password, then returns the user profile along with a newly generated JWT access token. (`POST Login`)
- Allows direct access or automatic sign-in using an active authorization token instead of prompting for username and password. (`POST AutoLogin`)
- Ends the active session and returns a success response to notify the client to clear local session state/tokens. (`POST Logout`)

#### 3.2 Menu

Builds the navigation menu of the signed-in user.

- Screens of the legacy app: (sidebar)
- Endpoints: 1 (`MenuController`, catalogue section 4)

Functionality:

- Generates the navigation sidebar/menu tree representing modules and activities the user is authorized to see. (`GET GetNavigation`)

#### 3.3 Header Notifications (Bell)

Shows the notifications addressed to the signed-in user in the header and marks one as read.

- Screens of the legacy app: (header)
- Endpoints: 2 (`HeaderNotificationController`, catalogue section 4)

Functionality:

- Gets the list of header notifications and unread count for the current user. (`GET GetHeaderNotifications`)
- Marks a given notification as read. (`PUT MarkNotificationAsRead`)

### Dashboard

#### 3.4 Dashboard

Diocese overview: counts of Catholic and Religious Ed schools, schools on OptionC, schools sharing data, enrolment, active priests and deacons, parishes and parishes without a pastor, active notifications; the saint of the day.

- Screens of the legacy app: dashboard, admin-dashboard, saint-of-the-day
- Endpoints: 2 (`DashboardController`, catalogue section 4)

Functionality:

- Returns parsed metric counts, circular progress percentages, and lists for the dashboard page. (`GET GetDetails`)
- Exposes detailed Saint of the Day info (description, questions, links) for the details view. (`GET Saint`)

### Administration

#### 3.5 Diocese Profile

View and update the diocese's name, street, city, state, zip, phone, fax and website.

- Screens of the legacy app: diocese-profile
- Endpoints: 2 (`DioceseProfileController`, catalogue section 4)

Functionality:

- Retrieve contact and descriptive configuration data for a specific diocese. (`GET GetProfile`)
- Save changes to the diocese's general name, address, phone, fax, and website URL fields. (`POST SaveProfile`)

#### 3.6 Diocesan Users (Personnel)

Manage the diocese office users: list, add, edit, delete; personal and work contact details; user name, password and whether the user can sign in; duplicate user-name check.

- Screens of the legacy app: diocese-users, diocese-users/add, diocese-users/edit
- Endpoints: 4 (`PersonnelController`, catalogue section 4)

Functionality:

- Load lists of active/inactive diocesan administrative personnel users. (`GET GetPersonnelList`)
- Retrieve personal, contact, and system access permission properties for a single personnel user. (`GET GetPersonnelDetails`)
- Insert new personnel user records or save modifications to existing user attributes. (`POST SavePersonnel`)
- Deactivate or delete a diocesan personnel administrative user account. (`DELETE DeletePersonnel`)

#### 3.7 User Permissions and Module Rights

Give a user permission groups and custom permissions (which pages and actions they may use) and set module (menu) rights per user.

- Screens of the legacy app: user-permissions, diocese-user-right
- Endpoints: 4 (`UserRightController`, catalogue section 4)

Functionality:

- Load screen access and function rights for a target user under administrative module filters. (`GET GetModuleRights`)
- Load active security groups, role mappings, and custom checkbox permissions for a user login. (`GET GetUserPermissions`)
- Save checkbox selection updates for modular access permissions (read/write/update/delete flags). (`POST SaveUserRights`)
- Save roles and authorization groups for a user login. (`POST UpdateUserPermissions`)

#### 3.8 PD Certification Periods

Keep the professional-development certification period (start and end year) of each staff user, filtered by school and period length.

- Screens of the legacy app: pd-certification-periods
- Endpoints: 3 (`CertificationPeriodsController`, catalogue section 4)

Functionality:

- Load options and school search items needed on the certification periods configuration page. (`GET GetCertificationPeriodsList`)
- Retrieve users' specific certification periods filtered by organization and period duration length. (`GET GetCertificationList`)
- Update or save start and end year details for a specific user's certification period record. (`POST UpdateCertificationPeriodsList`)

#### 3.9 File Library

Share files with the diocese's schools: list, upload, edit, delete, preview; target school type and audience; see who opened a file.

- Screens of the legacy app: file-library-list, file-library-list/add, file-library-list/edit
- Endpoints: 6 (`FileLibraryController`, catalogue section 4)

Functionality:

- Retrieve cataloged file records and publications for the specified diocese. (`GET GetFileList`)
- Load details, school targets, and metadata of a file record for editing or detail view. (`GET GetFileDetails`)
- Audit which diocese/school users have clicked, viewed, or downloaded a specific library file. (`GET GetFileAccessLog`)
- Stream a physical file from the storage directory for inline viewing (like PDFs or images) in the browser. (`GET PreviewFile`)
- Commit file metadata and physically write uploaded binary data to disk. (`POST SaveFile`)
- Remove metadata files and access visibility of a specific file upload in the library context. (`DELETE DeleteFile`)

#### 3.10 Training Events

Professional-development events: create, edit, delete events and their sessions; register users and schools; record attendance (which gives the attendees their PD credit); staff look-up.

- Screens of the legacy app: training-event-list (+ add, edit, registrations, attendance)
- Endpoints: 12 (`TrainingController`, catalogue section 4)

Functionality:

- Load active cataloged training events for a diocese. (`GET GetEventList`)
- Load detailed metadata properties, location, description and sessions of a training event. (`GET GetEventDetails`)
- Load dynamic dropdown lookup sub-categories depending on the parent event category. (`GET GetSubCategories`)
- Load active registered staff, schools, and capacity metrics for a specific event. (`GET GetEventRegistrations`)
- Load candidate directory lookup search lists for manual registration actions. (`GET GetStaffLookup`)
- Load the checked-in list of staff for a specific session code. (`GET GetEventAttendance`)
- Create a new training event catalog item or commit edit changes to an existing event. (`POST SaveEvent`)
- Batch-register diocese staff users to an event. (`POST RegisterUsers`)
- Toggle a single user's event registration status (register or unregister). (`POST UpdateEventRegistration`)
- Toggle registrations for all staff belonging to a target school. (`POST UpdateEventRegistrationSchool`)
- Record checked-in or absent details for session users. (`POST UpdateEventAttendance`)
- Delete a training event record and cancel session schedules. (`DELETE DeleteEvent`)

### Organization

#### 3.11 Parishes

List, add, edit and delete the parishes of the diocese with their address, contact details, internal id and pastor.

- Screens of the legacy app: parish-list, add-parish-list, parish-list/edit
- Endpoints: 4 (`ParishController`, catalogue section 4)

Functionality:

- Load lists of active diocesan parishes. (`GET GetParishList`)
- Load profile, pastor clergy, contact and address properties for a single parish. (`GET GetParishDetails`)
- Create a new parish record or save edits to name, city, phone, website or pastor fields. (`POST SaveParish`)
- Soft-delete a parish organization from diocese directories. (`DELETE DeleteParish`)

#### 3.12 Catholic Schools

List of the diocese's Catholic schools and the details of one school (address, principal, grades, enrolment when the school shares data), enrolment chart; link to sign in to the school's own site when allowed.

- Screens of the legacy app: catholic-school-list, catholic-schools-details
- Endpoints: 3 (`CatholicSchoolController`, catalogue section 4)

Functionality:

- Load directories of registered Catholic schools within the diocese. (`GET GetList`)
- Retrieve administrator, phone, fax, and grade level enrollment metrics for a single Catholic school. (`GET GetDetails`)
- Load historical grade level student totals for graphing school progress across school years. (`GET GetEnrollmentChartData`)

#### 3.13 Religious Ed Schools

The same as Catholic Schools for the Religious Education schools.

- Screens of the legacy app: religious-ed-school-list, religious-ed-school-details
- Endpoints: 3 (`ReligiousEdSchoolController`, catalogue section 4)

Functionality:

- Load directories of registered religious education schools within the diocese. (`GET GetList`)
- Retrieve administrator, phone, fax, and grade level enrollment metrics for a single religious education school. (`GET GetDetails`)
- Load historical grade level student totals for graphing school progress across school years. (`GET GetEnrollmentChartData`)

#### 3.14 U.S. Diocese Directory

Contact list of all dioceses in the United States.

- Screens of the legacy app: us-diocese-directory
- Endpoints: 1 (`UsDioceseDirectoryController`, catalogue section 4)

Functionality:

- Load contact information, diocese names, states, website URLs, and bishop descriptions of all registered U.S. dioceses. (`GET GetDirectory`)

### People

#### 3.15 Parish Clergy

List, add, edit and delete clergy (priests, deacons, candidates, seminarians, bishops) with type, status, contact details, dates and the parishes they serve.

- Screens of the legacy app: parish-clergy-details (+ add, edit)
- Endpoints: 4 (`ParishClergyController`, catalogue section 4)

Functionality:

- Load contact sheets and status registers for active/inactive diocesan clergy members. (`GET GetList`)
- Load detailed profile cards (names, assignments, contact details) of a clergy member, or load empty defaults for a new record. (`GET GetDetails`)
- Insert new clergy entries or update profile attributes, phone lines, email addresses, or parish assignments. (`POST SaveClergy`)
- Soft-delete a clergy member record, removing them from directory views. (`DELETE DeleteClergy`)

#### 3.16 Catholic School Directory

Pick a Catholic school and list its staff, students, parents or alumni with contact details.

- Screens of the legacy app: catholic-school-directory
- Endpoints: 2 (`CatholicSchoolDirectoryController`, catalogue section 4)

Functionality:

- Load active schools in the diocese to populate dropdown selector controls. (`GET GetSchools`)
- Fetch the contact registry (teachers, administrators, staff) for a specific school, filtered by type (e.g. "school" or "religious ed"). (`GET GetContacts`)

#### 3.17 Religious Ed Directory

The same as the Catholic School Directory for Religious Ed schools.

- Screens of the legacy app: religious-school-directory
- Endpoints: 2 (`ReligiousEdDirectoryController`, catalogue section 4)

Functionality:

- Retrieves list of Religious Ed schools for dropdown context. (`GET GetSchools`)
- Retrieves directory contacts grouped alphabetically for a selected Religious Ed school. (`GET GetContacts`)

#### 3.18 Diocese Staff Directory

Phone list of the diocese office users.

- Screens of the legacy app: diocese-staff-directory
- Endpoints: 1 (`DioceseStaffDirectoryController`, catalogue section 4)

Functionality:

- Load contact cards (emails, work phones, extensions, departments) of active diocesan personnel. (`GET GetDirectory`)

#### 3.19 Student Search

Find students, alumni and prospects of the schools that share data, by name or id.

- Screens of the legacy app: student-search
- Endpoints: 1 (`StudentSearchController`, catalogue section 4)

Functionality:

- Query student directories across multiple diocese schools using name wildcard values. (`GET Search`)

### School Groups

#### 3.20 School Groups

Group schools; a diocese user who is a member of a group sees only that group's schools everywhere in the portal. List, add, edit, delete.

- Screens of the legacy app: school-group-list (+ add, edit)
- Endpoints: 5 (`SchoolGroupController`, catalogue section 4)

Functionality:

- Load lists of active school groups within the diocese. (`GET GetSchoolGroupListPage`)
- Retrieve metadata details and affiliated schools of a school group. (`GET GetSchoolGroupDetailsPage`)
- Insert a new custom school group cluster defining member schools. (`POST InsertSchoolGroup`)
- Save updates to names or member school lists of an existing group. (`POST UpdateSchoolGroup`)
- Soft-delete or dissolve a school group, removing reporting associations. (`DELETE DeleteSchoolGroup`)

### Communication

#### 3.21 Notifications

Send notifications to diocese users and to schools (all Catholic, all Religious Ed, one school or a school group, to administrators or staff); list, add, edit, cancel.

- Screens of the legacy app: notification-list, notifications/new, notifications/edit
- Endpoints: 4 (`NotificationsController`, catalogue section 4)

Functionality:

- Load published announcements and system notification logs for the active user context. (`GET GetList`)
- Load detail structures and option lookups to initialize the notification save or edit forms. (`GET GetForm`)
- Publish a new announcement or update fields of an unexpired alert. (`POST SaveNotification`)
- Cancel/expire a published notification immediately, removing it from target display feeds. (`POST CancelNotification`)

#### 3.22 Data Requests

Ask the schools for information: request categories, requests sent to schools of a type, school list, school submissions with files (download, accept or reject), archive and reverse archive.

- Screens of the legacy app: communication/category-list, request-list, school-list, submissions, archived-list
- Endpoints: 14 (`DataRequestController`, catalogue section 4)

Functionality:

- Load category groups containing detailed active/archived data requests. (`GET GetCategoryList`)
- Retrieve metadata details and parameters of a specific category record. (`GET GetCategoryListByID`)
- Retrieve option catalogs (school list directories, category folders) to populate controls in the "New Request" designer UI. (`GET GetNewDataRequestPage`)
- Load active data request definition rows scoping the logged-in diocese context. (`GET GetRequestList`)
- Load responses and documents uploaded by target schools in response to a data request. (`GET GetSubmissionList`)
- Stream a physical file attachment submitted by a school for administrative download. (`GET DownloadSubmissionFile`)
- Get submission status cards (complete, pending, missing) grouped by school. (`GET GetSchoolList`)
- Retrieve completed and historically archived data requests. (`GET GetArchivedRequestList`)
- Create a new custom category bucket to group data request tasks. (`POST InsertCategory`)
- Remove an existing custom category if no active requests are associated with it. (`POST DeleteCategory`)
- Soft-delete or cancel a published data request, removing it from target school queues. (`POST CancelDataRequest`)
- Publish a new data collection request, or save description/date changes for an active one. (`POST SaveDataRequest`)
- Move a request definition to complete or archived status, closing school submission options. (`POST CompleteDataRequest`)
- Record review choices (Accepting or Rejecting file uploads) for a school submission. (`POST SaveSubmissionDisposition`)

### Reports

#### 3.23 Reports and Ad Hoc Reports

The report catalogue and the school reports and exports (enrolment, attendance, staff, prospects, meals, buses, NYS, NCEA, Terra Nova, school archive, feature usage ...), the school-days approval, and ad hoc reports over students, staff, parents and schools that can be saved and reused.

- Screens of the legacy app: report-list, one route per report, school-days, ad-hoc/*
- Endpoints: 46 (`ReportsController`, catalogue section 4)

Functionality:

- Retrieves the diocese report catalog list page. (`GET GetReportListPage`)
- Retrieves filter options for generic report pages. (`GET GetGenericReportPage`)
- Retrieves filter options for the NYS Regents exam export report. (`GET GetNysRegentsReportPage`)
- Exports NYS Regents exam data as a downloadable text file payload. (`GET ExportNysRegentsExamData`)
- Exports Healthy High Five data as a downloadable text file payload. (`GET ExportHealthyHighFiveData`)
- Exports NYS student lite data as a downloadable text file payload. (`GET ExportNysStudentLiteData`)
- Exports NYS student entry/exit data as a downloadable text file payload. (`GET ExportNysStudentEntryExitData`)
- Exports Terra Nova user data as a downloadable Excel file payload. (`GET ExportTerraNovaUserData`)
- Retrieves professional staff report rows for the selected school. (`GET GetProfessionalStaffReportData`)
- Retrieves safeguarding / Virtus / abuse prevention report data. (`GET GetSafeguardingVirtusReportData`)
- Retrieves school classes and teachers report rows. (`GET GetSchoolClassesAndTeachersData`)
- Exports school archive data as a multi-sheet Excel file payload. (`GET ExportSchoolArchiveData`)
- Retrieves school attendance report data for the selected filters. (`GET GetSchoolAttendanceReportData`)
- Retrieves religious ed enrollment by grade and gender tables. (`GET GetReligiousEdEnrollmentByGradeGenderData`)
- Retrieves school enrollment by grade and gender tables. (`GET GetEnrollmentByGradeGenderData`)
- Retrieves top 5 zip codes report data. (`GET GetTop5ZipCodesReportData`)
- Retrieves school prospect counts report data. (`GET GetSchoolProspectCountsReportData`)
- Retrieves grade-level filter options for the selected school. (`GET GetSchoolFilterAjaxPage`)
- Retrieves bus information report rows for the selected filters. (`GET GetBusInformationReportData`)
- Retrieves C* grade report rows for the selected filters. (`GET GetCStarGradesReportData`)
-  (`GET ExportNceaData`)
- Exports feature usage data as a downloadable Excel file payload. (`GET ExportFeatureUsageData`)
- Retrieves free or reduced meals report rows for the selected filters. (`GET GetFreeOrReducedMealsReportData`)
- Retrieves missing attendance report rows for the selected school. (`GET GetMissingAttendanceReportData`)
- Retrieves school enrollment by grade report rows for the selected school and date. (`GET GetSchoolEnrollmentByGradeData`)
- Retrieves school enrollment trend report data for the selected school and date. (`GET GetSchoolEnrollmentTrendData`)
- Retrieves school enrollment by parish and grade report rows for the selected school and date. (`GET GetSchoolEnrollmentByParishAndGradeData`)
- Exports non report card course enrollment data as an Excel file payload. (`GET ExportNonReportCardCourseData`)
- Retrieves non report card course enrollment report rows for the selected school and year. (`GET GetNonReportCardCourseReportData`)
- Retrieves student retention summary report data for the selected school and year. (`GET GetStudentRetentionSummaryData`)
- Exports student prospect contact data as a downloadable Excel file payload. (`GET ExportProspectContactData`)
- Exports student contact data as an Excel file payload. (`GET ExportStudentContactData`)
- Retrieves the school days report page payload. (`GET GetSchoolDaysReportPage`)
- Exports student profile summary data as a downloadable Excel file payload. (`GET ExportStudentProfileData`)
- Retrieves the staff list for the selected school. (`GET GetStaffListPage`)
- Retrieves staff professional development report data. (`GET GetStaffProfessionalDevelopmentReportData`)
- Retrieves school registration for next year detail rows. (`GET GetEnrollmentNextYearReportData`)
- Retrieves school registration for next year grade summary rows. (`GET GetEnrollmentNextYearGradeSummaryReportData`)
- Retrieves the ad hoc report builder page for create/edit/view. (`GET GetAdHocPage`)
- Retrieves student ad hoc report results for the selected filters and columns. (`GET GetAdHocStudentResultsPage`)
- Retrieves staff ad hoc report results for the selected filters and columns. (`GET GetAdHocStaffResultsPage`)
- Retrieves parent ad hoc report results for the selected filters and columns. (`GET GetAdHocParentResultsPage`)
- Retrieves school ad hoc report results for the selected filters and columns. (`GET GetAdHocSchoolResultsPage`)
- Commit approved or rejected state for school year days calendars. (`POST UpdateSchoolDaysApprovalStatus`)
- Save custom ad hoc report column structures and filters. (`POST SaveAdHocReport`)
- Delete custom ad hoc report definitions. (`DELETE DeleteAdHocReport`)

### Scholarship

#### 3.24 Scholarship Program

Scholarship students and donors: lists and details, donor notes, files and templates, Excel upload of the award file, manual matching of students, enrolment verification export, donor mailing PDF and ZIP.

- Screens of the legacy app: student-list, donor-list, file-list, manual-update, scholarship-upload, details pages
- Endpoints: 21 (`ScholarshipController`, catalogue section 4)

Functionality:

- Load student lists tagged for scholarship applications. (`GET GetStudentListPage`)
- Load active donors and contact notes for a school year. (`GET GetDonorListPage`)
- Load active template files catalog. (`GET GetFileListPage`)
- Load student personal info, scholarship details, requirement checklist status, and attached documents. (`GET GetStudentDetailsPage`)
- Load donor name, historical notes, contact profiles, and allocations. (`GET GetDonorDetailsPage`)
- Load details to support bulk updates to application status flags. (`GET GetManualUpdatePage`)
- Autocomplete student search to add them to scholarship rosters. (`GET SearchStudents`)
- Stream a physical template document for administrative download. (`GET DownloadFileTemplate`)
- Stream an uploaded student document (e.g. proof of income) for administrative review. (`GET DownloadStudentFile`)
- Export active scholarship rosters as an Excel file to verify enrollment status details with schools. (`GET DownloadEnrollmentVerificationExport`)
- Concatenate donor tax receipts or mailings into a single printable PDF file. (`GET DownloadDonorPdf`)
- Compress all generated donor communication letters into a downloadable ZIP archive. (`GET DownloadDonorZip`)
- Create new donor accounts or update donor notes and profile details. (`POST SaveDonorDetails`)
- Link a student record to the scholarship application tracking module. (`POST InsertStudent`)
- Remove a student record from the active scholarship tracking module. (`POST RemoveStudent`)
- Upload a template file (such as docx or pdf) for a specific scholarship type. (`POST UploadFileTemplate`)
- Attach scanned documents or validation cards to a student requirement folder. (`POST UploadStudentFile`)
- Bulk-import applications, donors, or allocation data rows from an external spreadsheet. (`POST UploadScholarshipData`)
- Delete a scholarship document template from the server catalog. (`DELETE RemoveFileTemplate`)
- Delete the uploaded attachment from the student requirement record. (`DELETE RemoveStudentFile`)
- Clear/reset a student requirement checkbox status details, removing any linked data. (`DELETE RemoveStudentRequirement`)

### Profile

#### 3.25 My Profile

View and update the signed-in user's own profile; change the password.

- Screens of the legacy app: profile, change-password
- Endpoints: 3 (`ProfileController`, catalogue section 4)

Functionality:

- Returns general, contact, work address, and home address fields shown on the Profile page. (`GET GetProfile`)
- Updates contact details, phone extensions, prefix, suffixes and home/work address fields for the active login profile. (`PUT UpdateProfile`)
- Securely changes user password, verifying legacy values and applying updates. (`PUT ChangePassword`)

### Support

#### 3.26 Support

Send a message to support (the FAQ and contact pages of the app are static).

- Screens of the legacy app: faq-details, contact-information, send-secure-message
- Endpoints: 1 (`SecureMessageController`, catalogue section 4)

Functionality:

- Dispatches secure support messages, system bug reports, or feature queries directly to technical support channels. (`POST SendMessage`)

## 4. Endpoint catalogue

Route = `/api/v1/{Controller}/{Action}`. "Used for" is the purpose text of the action's own comment. "Stored procedures" are the procedures the action reaches through the service and repository classes of its own controller; "(not traced)" means the path goes through a helper method, another service, inline SQL or file storage.

#### Administration / CertificationPeriods (`CertificationPeriodsController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/CertificationPeriods/GetCertificationPeriodsList` | - | Load options and school search items needed on the certification periods configuration page. | (not traced) |
| 2 | GET | `/api/v1/CertificationPeriods/GetCertificationList` | int organizationId = -1, int periodLength = -1 | Retrieve users' specific certification periods filtered by organization and period duration length. | (not traced) |
| 3 | POST | `/api/v1/CertificationPeriods/UpdateCertificationPeriodsList` | UpdateCertificationPeriodsRequest request | Update or save start and end year details for a specific user's certification period record. | Diocese.administration_insertupdateUserCertificationPeriod |

#### Administration / DioceseProfile (`DioceseProfileController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/DioceseProfile/GetProfile` | int dioceseId | Retrieve contact and descriptive configuration data for a specific diocese. | Diocese.administration_getDioceseProfilePage |
| 2 | POST | `/api/v1/DioceseProfile/SaveProfile` | int dioceseId, DioceseProfileInputs.SaveDioceseProfile input | Save changes to the diocese's general name, address, phone, fax, and website URL fields. | Diocese.administration_updateDioceseProfile |

#### Administration / FileLibrary (`FileLibraryController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/FileLibrary/GetFileList` | int dioceseId | Retrieve cataloged file records and publications for the specified diocese. | Diocese.administration_getFileUploadListPage |
| 2 | GET | `/api/v1/FileLibrary/GetFileDetails` | int dioceseId, int fileUploadId = 0 | Load details, school targets, and metadata of a file record for editing or detail view. | Diocese.administration_getFileUploadDetailsPage |
| 3 | GET | `/api/v1/FileLibrary/GetFileAccessLog` | int dioceseId, int fileUploadId | Audit which diocese/school users have clicked, viewed, or downloaded a specific library file. | Diocese.administration_getFileUploadAccessedPage |
| 4 | GET | `/api/v1/FileLibrary/PreviewFile` | int dioceseId, string fileName | Stream a physical file from the storage directory for inline viewing (like PDFs or images) in the browser. | (not traced) |
| 5 | POST | `/api/v1/FileLibrary/SaveFile` | int dioceseId, FileLibraryInputs.FileSave input, IFormFile? file = null | Commit file metadata and physically write uploaded binary data to disk. | Diocese.administration_updateFileUpload, Diocese.administration_insertFileUpload |
| 6 | DELETE | `/api/v1/FileLibrary/DeleteFile` | int dioceseId, int fileUploadId | Remove metadata files and access visibility of a specific file upload in the library context. | Diocese.administration_deleteFileUpload |

#### Administration / Personnel (`PersonnelController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Personnel/GetPersonnelList` | int dioceseId | Load lists of active/inactive diocesan administrative personnel users. | (not traced) |
| 2 | GET | `/api/v1/Personnel/GetPersonnelDetails` | int dioceseId, int userId | Retrieve personal, contact, and system access permission properties for a single personnel user. | (not traced) |
| 3 | POST | `/api/v1/Personnel/SavePersonnel` | int dioceseId, PersonnelInputs.SavePersonnel input | Insert new personnel user records or save modifications to existing user attributes. | DioceseNew.Diocese_checkDuplicate, Diocese.administration_updateUser, Diocese.administration_insertUser |
| 4 | DELETE | `/api/v1/Personnel/DeletePersonnel` | int dioceseId, int userId | Deactivate or delete a diocesan personnel administrative user account. | Diocese.administration_deleteUser |

#### Administration / Training (`TrainingController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Training/GetEventList` | int dioceseId, int monthsBack = -1 | Load active cataloged training events for a diocese. | (not traced) |
| 2 | GET | `/api/v1/Training/GetEventDetails` | int dioceseId, int eventId = -1 | Load detailed metadata properties, location, description and sessions of a training event. | (not traced) |
| 3 | GET | `/api/v1/Training/GetSubCategories` | int dioceseId, int categoryId | Load dynamic dropdown lookup sub-categories depending on the parent event category. | (not traced) |
| 4 | GET | `/api/v1/Training/GetEventRegistrations` | int dioceseId, int eventId | Load active registered staff, schools, and capacity metrics for a specific event. | (not traced) |
| 5 | GET | `/api/v1/Training/GetStaffLookup` | int dioceseId | Load candidate directory lookup search lists for manual registration actions. | (not traced) |
| 6 | GET | `/api/v1/Training/GetEventAttendance` | int dioceseId, int eventSessionId | Load the checked-in list of staff for a specific session code. | (not traced) |
| 7 | POST | `/api/v1/Training/SaveEvent` | int dioceseId, TrainingInputs.EventSave input | Create a new training event catalog item or commit edit changes to an existing event. | Diocese.administration_updateTrainingEvent, Diocese.administration_insertTrainingEvent |
| 8 | POST | `/api/v1/Training/RegisterUsers` | int dioceseId, TrainingInputs.RegisterUsers input | Batch-register diocese staff users to an event. | Diocese.administration_registerUsers |
| 9 | POST | `/api/v1/Training/UpdateEventRegistration` | int dioceseId, TrainingInputs.UpdateRegistration input | Toggle a single user's event registration status (register or unregister). | Diocese.administration_updateTrainingEventRegistration |
| 10 | POST | `/api/v1/Training/UpdateEventRegistrationSchool` | int dioceseId, TrainingInputs.UpdateRegistrationSchool input | Toggle registrations for all staff belonging to a target school. | Diocese.administration_updateTrainingEventRegistrationSchool |
| 11 | POST | `/api/v1/Training/UpdateEventAttendance` | int dioceseId, TrainingInputs.UpdateAttendance input | Record checked-in or absent details for session users. | Diocese.administration_updateTrainingEventAttendance |
| 12 | DELETE | `/api/v1/Training/DeleteEvent` | int dioceseId, int eventId | Delete a training event record and cancel session schedules. | Diocese.administration_deleteTrainingEvent |

#### Administration / UserRight (`UserRightController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/UserRight/GetModuleRights` | int userId, int moduleId, int dioceseId | Load screen access and function rights for a target user under administrative module filters. | DioceseNew.GetModuleRightByUserId |
| 2 | GET | `/api/v1/UserRight/GetUserPermissions` | int siteLoginId, int dioceseId | Load active security groups, role mappings, and custom checkbox permissions for a user login. | Diocese.administration_getUserPermissionsPage |
| 3 | POST | `/api/v1/UserRight/SaveUserRights` | int dioceseId, UserRightsInputs.SaveUserRightsDto input | Save checkbox selection updates for modular access permissions (read/write/update/delete flags). | DioceseNew.SaveUserRights |
| 4 | POST | `/api/v1/UserRight/UpdateUserPermissions` | int dioceseId, UserRightsInputs.UpdateUserPermissionsDto input | Save roles and authorization groups for a user login. | Diocese.administration_updateUserPermissions |

#### Auth / Auth (`AuthController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Auth/GetLogonPage` (anonymous) | - | Obtains metadata (such as the list of active dioceses) necessary to render the client logon dropdown and page UI. | Diocese.general_getLogonPage |
| 2 | POST | `/api/v1/Auth/Login` (anonymous) | AuthLoginInput request | Performs manual sign-in using username and password, then returns the user profile along with a newly generated JWT access token. | (not traced) |
| 3 | POST | `/api/v1/Auth/AutoLogin` (anonymous) | AuthAutoLoginInput request | Allows direct access or automatic sign-in using an active authorization token instead of prompting for username and password. | (not traced) |
| 4 | POST | `/api/v1/Auth/Logout` (anonymous) | - | Ends the active session and returns a success response to notify the client to clear local session state/tokens. | (not traced) |

#### Communication / DataRequest (`DataRequestController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/DataRequest/GetCategoryList` | - | Load category groups containing detailed active/archived data requests. | Diocese.communication_getDataRequestCategoryListPage, Diocese.communication_getDataRequestCategoryDetailsPage |
| 2 | GET | `/api/v1/DataRequest/GetCategoryListByID` | int categoryId | Retrieve metadata details and parameters of a specific category record. | (not traced) |
| 3 | GET | `/api/v1/DataRequest/GetNewDataRequestPage` | - | Retrieve option catalogs (school list directories, category folders) to populate controls in the "New Request" designer UI. | Diocese.communication_getNewDataRequestPage |
| 4 | GET | `/api/v1/DataRequest/GetRequestList` | - | Load active data request definition rows scoping the logged-in diocese context. | Diocese.communication_getDataRequestListPage |
| 5 | GET | `/api/v1/DataRequest/GetSubmissionList` | int dataRequestId, int dispositionTypeId = -1 | Load responses and documents uploaded by target schools in response to a data request. | Diocese.communication_getDataRequestSubmissionsPage |
| 6 | GET | `/api/v1/DataRequest/DownloadSubmissionFile` | int submissionId | Stream a physical file attachment submitted by a school for administrative download. | (not traced) |
| 7 | GET | `/api/v1/DataRequest/GetSchoolList` | int dioceseId | Get submission status cards (complete, pending, missing) grouped by school. | Diocese.communication_getDataRequestSchoolListPage |
| 8 | GET | `/api/v1/DataRequest/GetArchivedRequestList` | int dioceseId | Retrieve completed and historically archived data requests. | Diocese.communication_getArchivedDataRequestListPage |
| 9 | POST | `/api/v1/DataRequest/InsertCategory` | DataRequestInputs.SaveCategoryDto request | Create a new custom category bucket to group data request tasks. | Diocese.communication_insertDataRequestCategory |
| 10 | POST | `/api/v1/DataRequest/DeleteCategory` | int categoryId | Remove an existing custom category if no active requests are associated with it. | Diocese.communication_deleteDataRequestCategory |
| 11 | POST | `/api/v1/DataRequest/CancelDataRequest` | int requestId | Soft-delete or cancel a published data request, removing it from target school queues. | (not traced) |
| 12 | POST | `/api/v1/DataRequest/SaveDataRequest` | DataRequestInputs.SaveDataRequestDto request | Publish a new data collection request, or save description/date changes for an active one. | Diocese.communication_insertDataRequest, Diocese.communication_updateDataRequest, Diocese.communication_cancelDataRequest |
| 13 | POST | `/api/v1/DataRequest/CompleteDataRequest` | int requestId, bool isComplete = true | Move a request definition to complete or archived status, closing school submission options. | Diocese.communication_completeDataRequest |
| 14 | POST | `/api/v1/DataRequest/SaveSubmissionDisposition` | DataRequestInputs.SaveSubmissionDispositionDto request | Record review choices (Accepting or Rejecting file uploads) for a school submission. | Diocese.communication_saveDataRequestSubmissionDisposition |

#### Communication / Notifications (`NotificationsController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Notifications/GetList` | - | Load published announcements and system notification logs for the active user context. | (not traced) |
| 2 | GET | `/api/v1/Notifications/GetForm` | bool includeCatholicSchools = false, bool includeReligiousEdSchools = false, int notificationId = 0 | Load detail structures and option lookups to initialize the notification save or edit forms. | (not traced) |
| 3 | POST | `/api/v1/Notifications/SaveNotification` | NotificationInputs.SaveNotification input | Publish a new announcement or update fields of an unexpired alert. | dbo.generic_updateNotification, dbo.generic_insertNotification |
| 4 | POST | `/api/v1/Notifications/CancelNotification` | NotificationInputs.CancelNotification input | Cancel/expire a published notification immediately, removing it from target display feeds. | dbo.generic_cancelNotification |

#### Dashboard / Dashboard (`DashboardController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Dashboard/GetDetails` | int dioceseId, int siteLoginId | Returns parsed metric counts, circular progress percentages, and lists for the dashboard page. | Diocese.general_getDashboardData |
| 2 | GET | `/api/v1/Dashboard/Saint` | int? saintId | Exposes detailed Saint of the Day info (description, questions, links) for the details view. | Diocese.general_getSaintOfTheDayPage |

#### Menu / Menu (`MenuController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Menu/GetNavigation` (anonymous) | int? userId, int? dioceseId | Generates the navigation sidebar/menu tree representing modules and activities the user is authorized to see. | (not traced) |

#### Organization / CatholicSchool (`CatholicSchoolController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/CatholicSchool/GetList` | int dioceseId, int siteLoginId | Load directories of registered Catholic schools within the diocese. | (not traced) |
| 2 | GET | `/api/v1/CatholicSchool/GetDetails` | int dioceseId, int siteLoginId, int schoolId | Retrieve administrator, phone, fax, and grade level enrollment metrics for a single Catholic school. | (not traced) |
| 3 | GET | `/api/v1/CatholicSchool/GetEnrollmentChartData` | int dioceseId, int schoolId | Load historical grade level student totals for graphing school progress across school years. | (not traced) |

#### Organization / Parish (`ParishController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Parish/GetParishList` | - | Load lists of active diocesan parishes. | DioceseNew.organizations_getDiocesanParishListPage |
| 2 | GET | `/api/v1/Parish/GetParishDetails` | int parishId | Load profile, pastor clergy, contact and address properties for a single parish. | Diocese.organizations_getParishDetailsEditPage |
| 3 | POST | `/api/v1/Parish/SaveParish` | ParishSaveInput input | Create a new parish record or save edits to name, city, phone, website or pastor fields. | DioceseNew.Organizations_updateParishData, DioceseNew.Organizations_insertNewParish |
| 4 | DELETE | `/api/v1/Parish/DeleteParish` | int parishId | Soft-delete a parish organization from diocese directories. | Diocese.organizations_deleteParish |

#### Organization / ReligiousEdSchool (`ReligiousEdSchoolController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/ReligiousEdSchool/GetList` | int dioceseId, int siteLoginId | Load directories of registered religious education schools within the diocese. | (not traced) |
| 2 | GET | `/api/v1/ReligiousEdSchool/GetDetails` | int dioceseId, int siteLoginId, int schoolId | Retrieve administrator, phone, fax, and grade level enrollment metrics for a single religious education school. | (not traced) |
| 3 | GET | `/api/v1/ReligiousEdSchool/GetEnrollmentChartData` | int dioceseId, int schoolId | Load historical grade level student totals for graphing school progress across school years. | (not traced) |

#### Organization / UsDioceseDirectory (`UsDioceseDirectoryController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/UsDioceseDirectory/GetDirectory` | - | Load contact information, diocese names, states, website URLs, and bishop descriptions of all registered U.S. dioceses. | Diocese.directory_getGlobalDioceseDirectoryPage |

#### People / CatholicSchoolDirectory (`CatholicSchoolDirectoryController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/CatholicSchoolDirectory/GetSchools` | int dioceseId, int siteLoginId | Load active schools in the diocese to populate dropdown selector controls. | (not traced) |
| 2 | GET | `/api/v1/CatholicSchoolDirectory/GetContacts` | int dioceseId, int siteLoginId, int schoolId, string type | Fetch the contact registry (teachers, administrators, staff) for a specific school, filtered by type (e.g. "school" or "religious ed"). | (not traced) |

#### People / DioceseStaffDirectory (`DioceseStaffDirectoryController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/DioceseStaffDirectory/GetDirectory` | int dioceseId | Load contact cards (emails, work phones, extensions, departments) of active diocesan personnel. | (not traced) |

#### People / ParishClergy (`ParishClergyController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/ParishClergy/GetList` | int dioceseId | Load contact sheets and status registers for active/inactive diocesan clergy members. | (not traced) |
| 2 | GET | `/api/v1/ParishClergy/GetDetails` | int dioceseId, int clergyId = -1 | Load detailed profile cards (names, assignments, contact details) of a clergy member, or load empty defaults for a new record. | (not traced) |
| 3 | POST | `/api/v1/ParishClergy/SaveClergy` | int dioceseId, ClergySaveInput input | Insert new clergy entries or update profile attributes, phone lines, email addresses, or parish assignments. | Diocese.administration_updateClergy, Diocese.administration_insertClergy |
| 4 | DELETE | `/api/v1/ParishClergy/DeleteClergy` | int dioceseId, int clergyId | Soft-delete a clergy member record, removing them from directory views. | Diocese.administration_deleteClergy |

#### People / ReligiousEdDirectory (`ReligiousEdDirectoryController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/ReligiousEdDirectory/GetSchools` | int dioceseId, int siteLoginId | Retrieves list of Religious Ed schools for dropdown context. | (not traced) |
| 2 | GET | `/api/v1/ReligiousEdDirectory/GetContacts` | - | Retrieves directory contacts grouped alphabetically for a selected Religious Ed school. | (not traced) |

#### People / StudentSearch (`StudentSearchController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/StudentSearch/Search` | int dioceseId, int siteLoginId, string? searchString | Query student directories across multiple diocese schools using name wildcard values. | Diocese.directory_getStudentSearchPage |

#### Portal / HeaderNotification (`HeaderNotificationController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/HeaderNotification/GetHeaderNotifications` | - | Gets the list of header notifications and unread count for the current user. | DioceseNew.General_getUserNotificationsAjaxPage |
| 2 | PUT | `/api/v1/HeaderNotification/MarkNotificationAsRead` | int id | Marks a given notification as read. | (not traced) |

#### Profile / Profile (`ProfileController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Profile/GetProfile` | int siteLoginId | Returns general, contact, work address, and home address fields shown on the Profile page. | (not traced) |
| 2 | PUT | `/api/v1/Profile/UpdateProfile` | int siteLoginId, UpdateUserProfileInput request | Updates contact details, phone extensions, prefix, suffixes and home/work address fields for the active login profile. | (not traced) |
| 3 | PUT | `/api/v1/Profile/ChangePassword` | int siteLoginId, ChangePasswordInput request | Securely changes user password, verifying legacy values and applying updates. | (not traced) |

#### Reports / Reports (`ReportsController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Reports/GetReportListPage` | int categoryId = -1 | Retrieves the diocese report catalog list page. | DioceseNew.report_getReportListPage |
| 2 | GET | `/api/v1/Reports/GetGenericReportPage` | - | Retrieves filter options for generic report pages. | Diocese.report_getGenericReportPage |
| 3 | GET | `/api/v1/Reports/GetNysRegentsReportPage` | - | Retrieves filter options for the NYS Regents exam export report. | Diocese.report_getNYSRegentsExportPage |
| 4 | GET | `/api/v1/Reports/ExportNysRegentsExamData` | int schoolId, int courseId, string reportDate | Exports NYS Regents exam data as a downloadable text file payload. | Diocese.report_getNYSRegentsExportData |
| 5 | GET | `/api/v1/Reports/ExportHealthyHighFiveData` | int schoolId | Exports Healthy High Five data as a downloadable text file payload. | Diocese.report_getHealthyHighFiveExportData |
| 6 | GET | `/api/v1/Reports/ExportNysStudentLiteData` | int schoolId, int year, string grades | Exports NYS student lite data as a downloadable text file payload. | Diocese.reports_getNYSStudentLiteData |
| 7 | GET | `/api/v1/Reports/ExportNysStudentEntryExitData` | int schoolId, int year, string grades | Exports NYS student entry/exit data as a downloadable text file payload. | Diocese.reports_getNYSEntryExitData |
| 8 | GET | `/api/v1/Reports/ExportTerraNovaUserData` | - | Exports Terra Nova user data as a downloadable Excel file payload. | DioceseNew.report_getTerraNovaUserExportData |
| 9 | GET | `/api/v1/Reports/GetProfessionalStaffReportData` | int schoolId | Retrieves professional staff report rows for the selected school. | Diocese.report_getProfessionalStaffReportAjaxPage |
| 10 | GET | `/api/v1/Reports/GetSafeguardingVirtusReportData` | int schoolId = -1 | Retrieves safeguarding / Virtus / abuse prevention report data. | Diocese.report_getVirtusReportAjaxPage |
| 11 | GET | `/api/v1/Reports/GetSchoolClassesAndTeachersData` | int schoolId = -1 | Retrieves school classes and teachers report rows. | Diocese.Report_getClassesAndTeachersAjaxPage |
| 12 | GET | `/api/v1/Reports/ExportSchoolArchiveData` | int schoolId | Exports school archive data as a multi-sheet Excel file payload. | Diocese.report_getSchoolArchiveData |
| 13 | GET | `/api/v1/Reports/GetSchoolAttendanceReportData` | int schoolId, string startDate, string endDate | Retrieves school attendance report data for the selected filters. | Diocese.report_getAttendanceReportAjaxPage |
| 14 | GET | `/api/v1/Reports/GetReligiousEdEnrollmentByGradeGenderData` | string targetDate | Retrieves religious ed enrollment by grade and gender tables. | (not traced) |
| 15 | GET | `/api/v1/Reports/GetEnrollmentByGradeGenderData` | string targetDate | Retrieves school enrollment by grade and gender tables. | (not traced) |
| 16 | GET | `/api/v1/Reports/GetTop5ZipCodesReportData` | - | Retrieves top 5 zip codes report data. | Diocese.report_getSchoolsTopZip |
| 17 | GET | `/api/v1/Reports/GetSchoolProspectCountsReportData` | - | Retrieves school prospect counts report data. | Diocese.reports_getSchoolProspectCountPage |
| 18 | GET | `/api/v1/Reports/GetSchoolFilterAjaxPage` | int schoolId | Retrieves grade-level filter options for the selected school. | Diocese.report_getSchoolFilterAjaxPage |
| 19 | GET | `/api/v1/Reports/GetBusInformationReportData` | int schoolId, int transportationType, string gradeLevelList | Retrieves bus information report rows for the selected filters. | Diocese.report_getStudentBusInformation |
| 20 | GET | `/api/v1/Reports/GetCStarGradesReportData` | int schoolId, int termId, string gradeLevelList, decimal minGrade, decimal maxGrade | Retrieves C* grade report rows for the selected filters. | Diocese.report_getStudentCStarGrades |
| 21 | GET | `/api/v1/Reports/ExportNceaData` | int schoolYear, string gradeLevels, string? yearName |  | Diocese.SP_report_getNCEAExportData_2020, Diocese.report_getNCEAExportData |
| 22 | GET | `/api/v1/Reports/ExportFeatureUsageData` | int monthCount | Exports feature usage data as a downloadable Excel file payload. | Diocese.report_getFeatureUsageExportData |
| 23 | GET | `/api/v1/Reports/GetFreeOrReducedMealsReportData` | int schoolId, int mealType, string gradeLevelList | Retrieves free or reduced meals report rows for the selected filters. | Diocese.report_getStudentFreeReducedMeal |
| 24 | GET | `/api/v1/Reports/GetMissingAttendanceReportData` | int schoolId | Retrieves missing attendance report rows for the selected school. | DioceseNew.report_getMissingAttendanceData |
| 25 | GET | `/api/v1/Reports/GetSchoolEnrollmentByGradeData` | int schoolId, string targetDate | Retrieves school enrollment by grade report rows for the selected school and date. | Diocese.report_getSchoolGradeLevelEnrollment |
| 26 | GET | `/api/v1/Reports/GetSchoolEnrollmentTrendData` | int schoolId, string targetDate | Retrieves school enrollment trend report data for the selected school and date. | Diocese.report_getEnrollmentTrendReportAjaxPage |
| 27 | GET | `/api/v1/Reports/GetSchoolEnrollmentByParishAndGradeData` | int schoolId, string targetDate | Retrieves school enrollment by parish and grade report rows for the selected school and date. | Diocese.report_getParishGradeLevelEnrollment |
| 28 | GET | `/api/v1/Reports/ExportNonReportCardCourseData` | int schoolId, int year | Exports non report card course enrollment data as an Excel file payload. | Diocese.report_getNonReportCardStudentCountExportData, Diocese.report_getEnrollmentByGradeAndGender |
| 29 | GET | `/api/v1/Reports/GetNonReportCardCourseReportData` | int schoolId, int year | Retrieves non report card course enrollment report rows for the selected school and year. | Diocese.report_getNonReportCardStudentCountExportData, Diocese.report_getEnrollmentByGradeAndGender |
| 30 | GET | `/api/v1/Reports/GetStudentRetentionSummaryData` | int schoolId, int targetYearStart | Retrieves student retention summary report data for the selected school and year. | Diocese.report_getStudentRetentionSummary |
| 31 | GET | `/api/v1/Reports/ExportProspectContactData` | int schoolId | Exports student prospect contact data as a downloadable Excel file payload. | Diocese.report_getProspectContactExportData |
| 32 | GET | `/api/v1/Reports/ExportStudentContactData` | int schoolId, string gradeLevelList | Exports student contact data as an Excel file payload. | Diocese.report_getStudentContactExportData |
| 33 | GET | `/api/v1/Reports/GetSchoolDaysReportPage` | - | Retrieves the school days report page payload. | Diocese.report_getSchoolDaysPage |
| 34 | GET | `/api/v1/Reports/ExportStudentProfileData` | int schoolId, string profileType, string studentType, string disabledType | Exports student profile summary data as a downloadable Excel file payload. | Diocese.report_getProfileSummary |
| 35 | GET | `/api/v1/Reports/GetStaffListPage` | int schoolId | Retrieves the staff list for the selected school. | Diocese.general_getStaffListPage |
| 36 | GET | `/api/v1/Reports/GetStaffProfessionalDevelopmentReportData` | int schoolId, string startDate, string staffIds | Retrieves staff professional development report data. | Diocese.report_getStaffPDReportData |
| 37 | GET | `/api/v1/Reports/GetEnrollmentNextYearReportData` | string orgOrGroupId | Retrieves school registration for next year detail rows. | Diocese.Report_getEnrollmentNextYearAjaxPage |
| 38 | GET | `/api/v1/Reports/GetEnrollmentNextYearGradeSummaryReportData` | string orgOrGroupId | Retrieves school registration for next year grade summary rows. | Diocese.Report_getEnrollmentNextYearGradeSummaryAjaxPage |
| 39 | GET | `/api/v1/Reports/GetAdHocPage` | int reportId = 0, string type = "1" | Retrieves the ad hoc report builder page for create/edit/view. | Diocese.reports_getAdHocPage |
| 40 | GET | `/api/v1/Reports/GetAdHocStudentResultsPage` | string orgOrGroupId, string? groups, string? religions, string gender, string? section, string studentTypes, string active, string youngestOldest, string columnList | Retrieves student ad hoc report results for the selected filters and columns. | Diocese.reports_getAdHocStudentResultsPage |
| 41 | GET | `/api/v1/Reports/GetAdHocStaffResultsPage` | GetAdHocStaffResultsPageQueryDto query | Retrieves staff ad hoc report results for the selected filters and columns. | Diocese.reports_getAdHocSchoolStaffResultsPage |
| 42 | GET | `/api/v1/Reports/GetAdHocParentResultsPage` | GetAdHocParentResultsPageQueryDto query | Retrieves parent ad hoc report results for the selected filters and columns. | Diocese.reports_getAdHocParentResultsPage |
| 43 | GET | `/api/v1/Reports/GetAdHocSchoolResultsPage` | GetAdHocSchoolResultsPageQueryDto query | Retrieves school ad hoc report results for the selected filters and columns. | Diocese.reports_getAdHocSchoolResultsPage |
| 44 | POST | `/api/v1/Reports/UpdateSchoolDaysApprovalStatus` | int schoolId, int statusId, string? reason | Commit approved or rejected state for school year days calendars. | Diocese.reports_updateSchoolDaysApprovalStatus |
| 45 | POST | `/api/v1/Reports/SaveAdHocReport` | SaveAdHocReportRequest request | Save custom ad hoc report column structures and filters. | Diocese.reports_insertUpdateAdHocReport |
| 46 | DELETE | `/api/v1/Reports/DeleteAdHocReport` | int adHocReportId | Delete custom ad hoc report definitions. | Diocese.reports_deleteAdHocReport |

#### Scholarship / Scholarship (`ScholarshipController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/Scholarship/GetStudentListPage` | int schoolYear = 0, int schoolId = 0 | Load student lists tagged for scholarship applications. | (not traced) |
| 2 | GET | `/api/v1/Scholarship/GetDonorListPage` | int schoolYear = 0 | Load active donors and contact notes for a school year. | (not traced) |
| 3 | GET | `/api/v1/Scholarship/GetFileListPage` | - | Load active template files catalog. | (not traced) |
| 4 | GET | `/api/v1/Scholarship/GetStudentDetailsPage` | int studentId | Load student personal info, scholarship details, requirement checklist status, and attached documents. | (not traced) |
| 5 | GET | `/api/v1/Scholarship/GetDonorDetailsPage` | int donorId, int schoolYear = 0 | Load donor name, historical notes, contact profiles, and allocations. | (not traced) |
| 6 | GET | `/api/v1/Scholarship/GetManualUpdatePage` | - | Load details to support bulk updates to application status flags. | (not traced) |
| 7 | GET | `/api/v1/Scholarship/SearchStudents` | int schoolYear, string searchTerm, int isScholarship = 0 | Autocomplete student search to add them to scholarship rosters. | (not traced) |
| 8 | GET | `/api/v1/Scholarship/DownloadFileTemplate` | int documentId | Stream a physical template document for administrative download. | (not traced) |
| 9 | GET | `/api/v1/Scholarship/DownloadStudentFile` | int studentId, int studentDocumentId | Stream an uploaded student document (e.g. proof of income) for administrative review. | (not traced) |
| 10 | GET | `/api/v1/Scholarship/DownloadEnrollmentVerificationExport` | int schoolYear | Export active scholarship rosters as an Excel file to verify enrollment status details with schools. | (not traced) |
| 11 | GET | `/api/v1/Scholarship/DownloadDonorPdf` | string groupName, int scholarshipDonorId = 0, int schoolYear = 0 | Concatenate donor tax receipts or mailings into a single printable PDF file. | (not traced) |
| 12 | GET | `/api/v1/Scholarship/DownloadDonorZip` | string groupName, int scholarshipDonorId = 0, int schoolYear = 0 | Compress all generated donor communication letters into a downloadable ZIP archive. | (not traced) |
| 13 | POST | `/api/v1/Scholarship/SaveDonorDetails` | SaveDonorDetailsRequest request | Create new donor accounts or update donor notes and profile details. | (not traced) |
| 14 | POST | `/api/v1/Scholarship/InsertStudent` | InsertScholarshipStudentRequest request | Link a student record to the scholarship application tracking module. | (not traced) |
| 15 | POST | `/api/v1/Scholarship/RemoveStudent` | RemoveScholarshipStudentRequest request | Remove a student record from the active scholarship tracking module. | (not traced) |
| 16 | POST | `/api/v1/Scholarship/UploadFileTemplate` | int documentId, IFormFile? templateFile | Upload a template file (such as docx or pdf) for a specific scholarship type. | (not traced) |
| 17 | POST | `/api/v1/Scholarship/UploadStudentFile` | int studentId, int studentDocumentId, IFormFile? file | Attach scanned documents or validation cards to a student requirement folder. | (not traced) |
| 18 | POST | `/api/v1/Scholarship/UploadScholarshipData` | IFormFile? scholarshipFile | Bulk-import applications, donors, or allocation data rows from an external spreadsheet. | (not traced) |
| 19 | DELETE | `/api/v1/Scholarship/RemoveFileTemplate` | int documentId | Delete a scholarship document template from the server catalog. | (not traced) |
| 20 | DELETE | `/api/v1/Scholarship/RemoveStudentFile` | int studentId, int studentDocumentId | Delete the uploaded attachment from the student requirement record. | (not traced) |
| 21 | DELETE | `/api/v1/Scholarship/RemoveStudentRequirement` | int studentId, int studentDocumentId | Clear/reset a student requirement checkbox status details, removing any linked data. | (not traced) |

#### SchoolGroup / SchoolGroup (`SchoolGroupController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/SchoolGroup/GetSchoolGroupListPage` | - | Load lists of active school groups within the diocese. | (not traced) |
| 2 | GET | `/api/v1/SchoolGroup/GetSchoolGroupDetailsPage` | int schoolGroupId = -1 | Retrieve metadata details and affiliated schools of a school group. | (not traced) |
| 3 | POST | `/api/v1/SchoolGroup/InsertSchoolGroup` | SaveSchoolGroupRequest request | Insert a new custom school group cluster defining member schools. | Diocese.administration_insertSchoolGroup |
| 4 | POST | `/api/v1/SchoolGroup/UpdateSchoolGroup` | SaveSchoolGroupRequest request | Save updates to names or member school lists of an existing group. | Diocese.administration_updateSchoolGroup |
| 5 | DELETE | `/api/v1/SchoolGroup/DeleteSchoolGroup` | int schoolGroupId | Soft-delete or dissolve a school group, removing reporting associations. | Diocese.administration_deleteSchoolGroup |

#### Support / SecureMessage (`SecureMessageController`)

| # | Verb | Route | Parameters | Used for | Stored procedures |
|---|---|---|---|---|---|
| 1 | POST | `/api/v1/SecureMessage/SendMessage` | SecureMessageInputs.SendSecureMessage input | Dispatches secure support messages, system bug reports, or feature queries directly to technical support channels. | (not traced) |


## 5. Notes on the legacy API

Facts found while reading the source; they describe the legacy system and decide nothing.

| # | Note |
|---|---|
| N1 | The `[Authorize]` attribute of the legacy `BaseController` is commented out, so the API itself checks no sign-in; many actions take `dioceseId`, `siteLoginId` or `userId` from the query string |
| N2 | The four create endpoints `Parish/SaveParish`, `ParishClergy/SaveClergy`, `Personnel/SavePersonnel` and `Notifications/SaveNotification` answer only the number of rows changed, not the id of the new record (the procedures compute it, the API does not return it) |
| N3 | The committed development settings of the legacy repository contain the database password (not copied into this document) |
| N4 | The legacy app also has a `sample` module (demo pages `sample/add`, `users`, `view`, `wizard`) that is not a feature |
