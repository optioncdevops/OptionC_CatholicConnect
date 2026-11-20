# D. Report Manager area: inventory (legacy OptionCSIS Diocese Portal)

Read-only discovery of `OptionC.DiocesePortal/Areas/ReportManager` (ASP.NET Core 2.2 MVC), done 2026-11-18.
Sources: the 8 controllers (AdHocReports, EducationStandards, FinancialInfo, ReportDetails, SchoolInfo, StaffInfo,
StudentStatistics, UserDemographics), the 8 repositories in `Areas/ReportManager/Data`, the models, all 50 views, the
page JavaScript they load (`wwwroot/js/Ad-HocReports/**`, `wwwroot/modulejs/reportmanager/*.js`,
`wwwroot/js/Page-js/{bus-information,enrollment-trend,enrollment-next-year,parish-enrollment-by-grade,retention-summary,school-days}.js`,
`wwwroot/js/attendance-report.js`, `wwwroot/js/plugins/piechat/*`, `Areas/ReportManager/Views/SchoolInfo/js/enrollment-by-grade.js`),
`Models/DioceseURLRouting.cs`, `Models/UserServices.cs`, `Models/CommonConstants.cs`, `Views/Shared/_Layout*.cshtml`,
`Startup.cs`, and every procedure, function and view definition in `optionccom` reached from those repositories (read
with the read-only helper, nested procedures and functions followed). Dependency counts come from
`sys.sql_expression_dependencies`; row counts from `sys.partitions` (counts only, no row values).

## Conventions used in the tables

- **Verb**: no action in this area has `[HttpGet]`/`[HttpPost]` except two (`/enrollment-nextyear` GET,
  `/enrollment-summary-nextyear` POST) and none has `[ValidateAntiForgeryToken]`, so almost every action answers any
  verb. The verb shown is the one the UI uses (`GET*` = link or `window.location`, `POST*` = form or AJAX).
- **Route**: the attribute route from `DioceseURLRouting.ReportManager` where one exists; otherwise the conventional
  area route `/{area}/{controller}/{action}` (`Startup.cs`, e.g. `/ReportManager/StudentStatistics/GetCStarGrade`).
- **Permission**: "server" = what the action itself checks; "UI" = what hides the link. Only the Ad Hoc entry action
  checks a right. There is no `[Authorize]`, no global filter and no server session check; `_Layout.cshtml` only emits a
  client-side `window.location.href = '/'` when the session has no `DioceseName`, which does not protect JSON, file and
  HTML-fragment endpoints. The permissions `CatholicSchool_Reports` (5015) and `ReligiousEd_Reports` (5022) are defined
  in `UserServices.cs`/`CommonConstants.cs` but are **never checked** anywhere in this area. The live menu shows
  "Reports > All Reports" (`/report-list`) to every signed-in user.
- **DioceseID / SiteLoginID** always come from the session (`SessionField.DioceseId`, `SessionField.SiteLoginID`).
  School and group identifiers come from the request.
- **Scope codes** (which schools a report includes):
  - **G** = `Diocese.getSchools(@DioceseID, @SiteLoginID, ...)` **and** `SharesDataWithDiocese = 1`. `getSchools` returns
    the schools of the diocese (`Organization.DioID`, `IsDioceseSchool = 1`, demo schools and "Available School"
    excluded except diocese 177); when the user is a member of school groups (`Diocese.SchoolGroupMembers`) only the
    schools of those groups. This is the intended model.
  - **G-** = `getSchools` without the share filter: schools that do not share data with the diocese are included.
  - **D** = `Organization.DioID = @DioceseID AND ShareDataWithDiocese = 1` (ignores the school-group restriction).
  - **D-** = `Organization.DioID = @DioceseID` only.
  - **NONE** = the OrganizationID / `O<id>` / `G<id>` from the request is used as is; the diocese is not checked
    (cross-diocese read, see "Defects and security notes").
- **[page]** = `Diocese.report_getGenericReportData` (school drop-down via `Diocese.SchoolListXMLReport`: G, OptionC SMS
  customers, `SiteNum > 0`, not disabled; grade levels of active students of G schools; school years started on or
  before today). Reads `dbo.Organization`, `dbo.UsersSimple`, `dbo.GradeLevels`, `dbo.SchoolYears`, `Diocese.SchoolGroupMembers`,
  `Diocese.SchoolGroupSchools`.
- **Data access**: `objHandler.FetchData` (DataTable/DataSet), `FetchDatabyClass<T>` (FOR XML page procedures
  deserialised into a model) and `ExecuteCommand` (`OptionCSIS.DBEngine`). Every `DataValue` entry becomes a parameter;
  an unknown parameter makes SQL Server reject the call. `SQLServerHandler.SetSqlCommand` sends an **empty string as
  `DBNull`**, so a blank filter reaches the procedure as NULL, not `''`.
- **Exports**: "DT buttons" = client-side DataTables buttons (colvis, copy, CSV, Excel, PDF via pdfmake, print) from
  `_DataTableSortingJS` / page JS; "GemBox xlsx", "ClosedXML xlsx" = server-side files; "CSV-in-JSON" = the action
  returns `[fileName, csvText]` and the browser saves it as `.txt` through a data URI. No Rotativa or PdfSharp is used
  in this area (Rotativa is imported in StaffInfoController but never called). "External" = the page opens a report on
  the legacy WebForms report server (`reportv2.*` host, plain `http`, diocese/user IDs in the query string).
- Most procedures run under `READ UNCOMMITTED`. No cross-database or linked-server reference exists in any procedure of
  this area (checked `referenced_database_name`/`referenced_server_name`).
- Procedure R/W notation: `R` read, `W` write (I insert, U update, D delete).

### Report catalogue (`DioceseNew.Reports`, read by `/report-list`)

41 standard reports (39 enabled), plus Ad Hoc reports from `Diocese.AdHocReports` (78 rows, 6 dioceses; 4 report types).
Filtered by `DioceseID IS NULL OR = session diocese` and `StateFilter IS NULL OR = Diocese.DioState`.

| # | Name | URL | Diocese | State | Enabled | Category |
|---|---|---|---|---|---|---|
| 1 | Bus Information | /bus-information | all | - | 1 | School Info |
| 2 | C* Grades | /c-star-grades | all | - | 1 | Student Statistics |
| 3 | Free or Reduced Meals | /free-reduced-meal | all | - | 1 | Student Statistics |
| 4 | School Prospect Counts | /school-prospect-counts | all | - | 1 | School Info |
| 5 | Student Prospect Information Export | /prospect-contact-export | all | - | 1 | School Info |
| 6 | Staff Professional Development History | /staff-professional-development | all | - | 1 | Staff Info |
| 7 | Non Report Card Course Enrollment Export | /non-report-card-courses-export | all | - | 1 | School Info |
| 8 | Safeguarding / Virtus / Abuse Prevention | /safeguarding-virtus-abuse | all | - | 1 | Staff Info |
| 9 | School Attendance | /school-attendance-report | all | - | 1 | School Info |
| 10 | School Enrollment by Grade | /enrollment-by-grade | all | - | 1 | School Info |
| 11 | School Enrollment by Parish and Grade | /parish-enrollment-by-grade | all | - | 1 | School Info |
| 12 | School Enrollment Trend | /school-enrollment-trend | all | - | 1 | School Info |
| 13 | Terra Nova User Export | /terra-nova-user-export | all | - | 1 | Education / Standards |
| 14 | Healthy High Five Data Export | /healthy-five-export | all | - | 1 | Education / Standards |
| 15 | Enrollment by Grade and Gender | /enrollment-grade-gender | all | - | 1 | School Info |
| 16 | Student Profile Export | /student-profile-export | all | - | 1 | Student Statistics |
| 17 | Student Contact Information Export | /student-contact-export | all | - | 1 | Student Statistics |
| 18 | Feature Usage Data Export | /feature-usage-export | all | - | 1 | School Info |
| 19 | NCEA Summary Report | /ncea-summary | all | - | 1 | User Demographics |
| 20 | NCEA Data Export | /ncea-data-export | all | - | 1 | User Demographics |
| 21 | Professional Staff | /professional-staff | all | - | 1 | Staff Info |
| 22 | School Days | /school-days | all | - | 1 | Education / Standards |
| 23 | Top 5 Zip Codes | /top-5-zips | all | - | 1 | Student Statistics |
| 24 | Religious Ed Enrollment by Grade and Gender | /religious-enrollment-grade-gender | all | - | 1 | User Demographics |
| 25 | NYS Student Lite Export | /nys-student-lite-export | all | NY | 1 | Education / Standards |
| 26 | NYS Regents Exam Export | /nys-regents-exam-export | all | NY | 1 | Education / Standards |
| 27 | NYS Student Entry/Exit Export | /nys-entry-exit-export | all | NY | 1 | Education / Standards |
| 28 | Philadelphia Enrollment Report | /philadelphia-enrollment-report | 119 | - | 1 | Education / Standards |
| 29 | Philadelphia Faculty Report | /philadelphia-faculty-report | 119 | - | 1 | Education / Standards |
| 30 | School Archive Report | /school-archive-report | all | - | 1 | School Info |
| 31 | Diocese ID Reconcilliation Export | /diocese-id-verification-export | 24 | - | 1 | Financial Info |
| 32 | Prospect Export | /prospect-export | 24 | - | 1 | Financial Info |
| 33 | Philadelphia Drill Log | /philadelphia-drill-log-report | 119 | - | 1 | School Info |
| 34 | Pennsylvania Average Daily Membership | /pennsylvania-adm-report | 119 | - | 1 | Student Statistics |
| 35 | School Classes and Teachers | /school-classes-teachers | all | - | 1 | Staff Info |
| 36 | School Registration for Next Year | /enrollment-next-year | all | - | 1 | School Info |
| 37 | Missing Attendance | /missing-attendance | all | - | 1 | School Info |
| 38 | Brooklyn Prospect Management Report | /brooklyn-prospect-management | 24 | - | 1 | Student Statistics |
| 39 | Brooklyn Enrollment Summary Report | /brooklyn-enrollment-summary | 24 | - | 0 | Student Statistics |
| 40 | Brooklyn School Summary Report | /brooklyn-school-summary | 24 | - | 0 | School Info |
| 41 | Nutritional Development Services Report | /nutritional-development-dervice (typo; route is `/nutritional-development-service`, link 404s) | 119 | - | 1 | Student Statistics |

Not in the catalogue but routed: `/brooklyn-diocese-student-data` (broken, see SchoolInfo).
Categories (`Diocese.ReportCategories`, 11 rows): School Info, Financial Info, User Demographics, Staff Info, Diocese
Info, Academics, Education / Standards, Fundraising, Religion, Student Statistics, Ad Hoc Reports (ID 13).

## 1. ReportDetails (Report List)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Report list | `/report-list?sCategoryId=<encrypted>` | ReportDetails/ReportList | GET* | Category drop-down (with report counts) and grid of standard + Ad Hoc reports (number, name link, category, type Standard/Custom/Ad Hoc, description) | server: none. UI: Ad Hoc rows and category 13 removed unless session `5036` (View Ad Hoc) = "1"; "Ad Hoc Reports" create menu shown only with `5035` (Create Ad Hoc) | DioceseNew.Reports, Diocese.Reports, Diocese.AdHocReports, Diocese.ReportCategories, dbo.Diocese | - | `DioceseNew.report_getReportListPage` (R) | CategoryId (decrypted with `EncryptionHelper`, -1 = all), UserID = SiteLoginID, DioceseID, StateFilter = '' | Category label = `DisplayCategory (count)` where count = standard reports of `Diocese.Reports` + visible Ad Hoc reports | none (DataTables sort only) |

- Ad Hoc report visible when `Deleted = 0` and (`VisibleTo = 2` shared or `CreatedByUserID = SiteLoginID`).
- `@StateFilter` is passed as `''`, which the DB engine sends as NULL, so the procedure looks up `Diocese.DioState`
  and NY-only reports (25-27) appear only for NY dioceses.
- Category counts are taken from `Diocese.Reports`, the grid from `DioceseNew.Reports` (two catalogues that can drift).
- Descriptions are written with `@Html.Raw(item.Description)`; Ad Hoc descriptions are user text (stored XSS).

## 2. AdHocReports (Ad Hoc report builder)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Ad Hoc page (create / edit / view) | `/ReportManager/AdHocReports/AdHocReportsAdd?ReportId=&Type=` (Type 1-4 = new/edit of that type, `view` = read only) | AdHocReports/AdHocReportsAdd | GET* | Loads the report definition (XML), column catalogue by category, filters, school/group list, religions, sections, groups, report categories; renders the builder | server: session `5035` Create Ad Hoc = "1", else redirect to Access Denied (also for `Type=view`) | Diocese.AdHocReports, Diocese.ReportCategories, Diocese.SchoolGroups, dbo.Religions, dbo.GradeLevels, dbo.Classes, dbo.Terms, Groups.Groups, dbo.UsersSimple, dbo.Organization + [getSchools] | - | `Diocese.reports_getAdHocPage` (R), functions `Diocese.getAdHocColumns`, `Diocese.getAdHocCategories`, `Diocese.getSchools`, `dbo.System_getCurrentSchoolYearID` | DioceseID, SiteLoginID, ReportID, Type; also stores `ReportType` in session | Permission = creator or shared (`VisibleTo = 2`) or new (ID 0); otherwise an empty page ("report could not be found") | - |
| Run (refresh results) | `/ReportManager/AdHocReports/GetRefreshData` | AdHocReports/GetRefreshData | POST* (AJAX `ad-hoc.js`) | Runs the type's result procedure and returns an HTML table fragment (`get-data.cshtml`) that the page turns into a DataTable | server: none | see type rows below | - | type 1 `Diocese.reports_getAdHocStudentResultsPage`, 2 `..._getAdHocParentResultsPage`, 3 `..._getAdHocSchoolStaffResultsPage`, 4 `..._getAdHocSchoolResultsPage` (all R) | form: reportType, school (`O<id>`/`G<id>`), groups, religions, gender, active, section, studentTypes, youngestOldest (1); relationship, virtus (2); type, teaches, religiousStatus (3); orgType, customerFilter (4); columnList (space separated) | Parent type: phones reformatted `(999) 999-9999` in C# | DT buttons (colvis, copy, CSV, Excel, PDF, print) + page "Export To xls" (HTML table saved as `export.xls`) + "Printer Friendly" (new window) |
| Save report | `/ReportManager/AdHocReports/SaveAdHocReportDetails` | AdHocReports/SaveAdHocReportDetails | POST* (AJAX) | Serialises selected columns + filters into `AdHocReportSettings` XML and inserts/updates the report | server: none | Access.Logins, Access.SiteLogins, Diocese.Users | Diocese.AdHocReports (I/U) | `Diocese.reports_insertUpdateAdHocReport` (R/W) | reportID, reportType, name (max 100), description (max 2000 UI / 8000 DB), availableTo (1 private, 2 staff), category, columnList, filters | Saves only when the user's `Diocese.Users.DioID` = session diocese and login enabled | - |
| Delete report | `/ReportManager/AdHocReports/DeleteAdHocReportDetails?reportID=` | AdHocReports/DeleteAdHocReportDetails | POST* (AJAX) | Soft delete (`Deleted = 1`) | server: none | Access.Logins, Access.SiteLogins, Diocese.Users | Diocese.AdHocReports (U) | `Diocese.reports_deleteAdHocReport` (R/W) | UserID = SiteLoginID, AdHocReportID | Only reports of the user's diocese | - |

Result procedures (all return 2 result sets: column metadata from `getAdHocColumns` joined to the requested list, then
all rows with **every** column; `get-data.cshtml` picks the requested columns by name):

| Type | Procedure | Scope | Tables R | Filters | Columns (catalogue) |
|---|---|---|---|---|---|
| 1 Student | `Diocese.reports_getAdHocStudentResultsPage` | **NONE** (`@DioceseID` computed, never used) | dbo.Users_BASE, dbo.UsersSimple, dbo.Users, dbo.UserPermissions, SMS.FamilyUsers, SMS.Families, SMS.RelativeStudents, SMS.EmergencyContacts, SMS.UserPhones, SMS.UserEmails, SMS.Demographics, SMS.Sacrament, SMS.MedicalInformation, dbo.Religions, dbo.StudentHomerooms, dbo.Classes, dbo.GradeLevels, dbo.GovernmentFundedPrograms, dbo.PublicSchools, dbo.PublicSchoolDistricts, dbo.Ethnicity, dbo.ParishList, dbo.StateList, dbo.Countries, Admissions.Prospects, Admissions.ApplicationStatusTypes, Admissions.ProspectMilestones(+Types), Admissions.ReEnrollmentMilestones(+Types), Diocese.SchoolGroupSchools, dbo.Organization; functions Groups.getGroupMembersWithProspects(+ForDioceseSchoolGroup), dbo.getStudentSchoolAttendance(+ForDioceseSchoolGroupCurrentYear) (AttendanceHistory, ClassAttendanceRecords, ClassAttendanceRegistrations, AttendanceStatus, StudentGradeLevels) | school or group; groups (OptionC groups); religions (incl. -1 "All except Catholic"); gender A/M/F; section; student types S/A/P (student, alumni, prospect); active A/I/B; youngest/oldest child A/Y/O. Deleted/unfinished prospects removed | 78 columns in 8 categories (Student 18, Student (other) 24, Enrollment 6, Physical Address 5, Mailing Address 5, Family 11, Religious 5, Attendance 4). Free/reduced meal columns show "Not viewable" when the user is staff (Permission 4) without lunch admin rights |
| 2 Parent | `Diocese.reports_getAdHocParentResultsPage` | **NONE** | dbo.Users_BASE, dbo.Users, dbo.UsersSimple, SMS.FamilyUsers, SMS.Families, SMS.FamilyStudents, SMS.RelativeStudents, SMS.UserPhones(+Types), SMS.UserEmails(+Types), SMS.Demographics, SMS.Sacrament, dbo.Ethnicity, dbo.Religions, dbo.GradeLevels, dbo.StudentHomerooms, dbo.Classes, dbo.ParishList, Diocese.SchoolGroupSchools, dbo.Organization; Groups.getGroupMembers(+ForDioceseSchoolGroup) | school/group, groups, gender, active, relationship, Virtus Y/N/B | 52 columns (Parent 19, Phone 11, Email 5, Physical 5, Mailing 5, Virtus 7) |
| 3 School staff | `Diocese.reports_getAdHocSchoolStaffResultsPage` | **NONE** | dbo.Users_BASE, dbo.Users, dbo.StaffInfo, dbo.YearlyStaffInformation, SMS.Demographics, SMS.Families, SMS.Sacrament, SMS.UserEmails(+Types), SMS.UserPhones(+Types), dbo.Ethnicity, dbo.Religions, dbo.Classes, dbo.ParishList, Diocese.SchoolGroupSchools, dbo.Organization; SMS.family_hasActiveStudents | school/group, type, teaches, religious status, active | 55 columns (Staff 19, Academic 8, Phone 6, Email 5, Physical 5, Mailing 5, Virtus 7) |
| 4 School | `Diocese.reports_getAdHocSchoolResultsPage` | **G-** (diocese of the user, groups respected, non-sharing schools included) | dbo.Organization, dbo.OrganizationTypes, dbo.OrganizationSettings, dbo.StudentRegistrationOptions, Admissions.SchoolSettings, Admissions.Prospects, Admissions.ApplicationStatusTypes, Diocese.SchoolGroups, Diocese.SchoolGroupSchools, dbo.Classes, dbo.ClassRegistrations, dbo.Terms, dbo.Years, dbo.GradeLevels, dbo.GovernmentFundedPrograms, SMS.Sacrament, dbo.ParishList, dbo.PublicSchools, dbo.PublicSchoolDistricts, dbo.UsersSimple | organization type B/S/R, customers B/C/N | 37 columns (School 12, Diocesan Association 3, Address 5, Terms 6, Enrollment 11) |

**Ad Hoc design (how it works)**

- **Definition**: a report = type (1-4) + selected columns (ordered) + filters. Stored in `Diocese.AdHocReports`
  (`AdHocReportID, AdHocReportTypeID, ReportCategoryID, DioceseID, Name varchar(200), Description varchar(8000),
  ReportSettings xml, VisibleTo, CreatedByUserID, Deleted, InsertedDateTime, UpdatedDateTime`) as XML
  `<AdHocReportSettings><Columns><AdHocColumn><DatabaseName/><Selected/>..</Columns><Filters><AdHocFilter><Name/><Value/>..</Filters>`.
  Current data: 78 rows (type 1: 47, type 2: 7, type 3: 17, type 4: 7; 14 soft-deleted, 64 live; 6 dioceses).
- **Column catalogue**: hard-coded in the table-valued function `Diocese.getAdHocColumns(@Type)` (222 columns:
  category, display name, `DatabaseName`, order, `AsRaw`); categories in `Diocese.getAdHocCategories`.
- **Run**: **no dynamic SQL**. Each type has one static procedure that always computes and returns every column for the
  filtered population; the requested `ColumnList` is split (`dbo.StringSplit`) and only used to (a) choose the metadata
  rows and (b) skip a few expensive blocks (`LIKE '%Relatives%'`, `'%Emergency%'`, `'%AttendanceCount_%'`). Column names
  never reach SQL text, so there is **no SQL injection** path; unknown column names are dropped by the join with the
  catalogue. The rendering uses `row[col.DatabaseName]`, and writes `AsRaw` columns (milestones, prospect status,
  relatives, emergency contacts, parent's students) with `@Html.Raw`.
- **Share**: `VisibleTo` 1 = private (creator only), 2 = "Available to Staff" (every user of the diocese who has View Ad
  Hoc `5036`; note the page itself needs Create `5035`). Listed in `/report-list` under its category.
- No scheduling, no server-side export of Ad Hoc results, no per-column permission (all PII columns are always sent to
  the web server).

## 3. SchoolInfo

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Bus Information page | `/bus-information` | SchoolInfo/BusInformation | GET* | Filter form (school, transportation type, grades) | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| School filter (grades/terms of a school) | `/schoolfilter-ajaxpage?id=` | SchoolInfo/FetchSchoolFilterAjaxPage | GET* (AJAX `bus-information.js`) | JSON terms (core terms) and grade levels of active users of the school | none | dbo.SchoolYears, dbo.Terms, dbo.UsersSimple, dbo.GradeLevels | - | `Diocese.report_getSchoolFilterAjaxPage` (R) | DioceseID, SiteLoginID, OrganizationID | - | - |
| Bus Information data | `/businfo-data` | SchoolInfo/FetchBusInformation | POST* (AJAX) | Active students with address, phone, assigned bus district, bus used, DOB, grade, transport mode, public school district | none | dbo.Users, dbo.GradeLevels, dbo.GovernmentFundedPrograms, dbo.SubsidizedTransportModes, dbo.PublicSchools, dbo.PublicSchoolDistricts | - | `Diocese.report_getStudentBusInformation` (R) | school, transportation-type (-1 all), grades (CSV) | filter only | DT buttons |
| Enrollment by Grade and Gender | `/enrollment-grade-gender` (GET form, POST `gradedate`) | SchoolInfo/EnrollmentbyGradeandGender | GET*/POST* | Pivot: one row per school, columns `<grade> - M` / `<grade> - F`, plus a Total row | none | dbo.SchoolYear, dbo.Terms, dbo.Classes, dbo.Courses, dbo.ClassAttendanceRegistrations, dbo.UsersSimple, dbo.GradeLevels, dbo.Organization + [getSchools] | - | `Diocese.report_getEnrollmentByGradeAndGender` (R, dynamic PIVOT), `Diocese.GradeLevelName` | SiteLoginID, DioceseID, OrganizationTypeID (1 = Catholic schools), TargetDate | see "enrolled on target date" below; COUNT(UserID) per grade+gender | DT buttons |
| Feature Usage Data Export | `/feature-usage-export?month=&export=true` | SchoolInfo/FeatureUsageDataExport | GET* | Per-school OptionC feature usage (students, not in classes, last attendance/lunch, free/reduced counts, billing transactions, lesson plans, assignments, discipline, logins by role, staff attendance, uploads, GPA, Parent Alert, report cards, conferences, admissions, re-enrollment ...) | none | dbo.Organization, dbo.HomeTemplate, dbo.HomepageTemplates, dbo.StudentRegistrationOptions, dbo.OrganizationSettings, Viper.Logins, ReportCards.Settings, Admissions.SchoolSettings, dbo.ConferenceSettings, dbo.Classes, dbo.ClassRegistrations, dbo.ClassAttendanceRecords, dbo.ClassLunchRecords, dbo.BillingTransactions, LessonPlan.LessonPlansGeneral, LessonPlan.Comments, dbo.Tasks, dbo.UserDiscipline, dbo.UserLoginLogs, dbo.StaffAttendance, dbo.ClassUploads, dbo.FileUploads, dbo.MassCardRequests, dbo.SchoolBulletins, Alerts.Messages, Alerts.OrgInfo, dbo.GovernmentFundedPrograms, dbo.PublicSchools, dbo.PublicSchoolDistricts, dbo.SchoolLunchItems, dbo.Courses, dbo.Terms, dbo.Years, dbo.UsersSimple | - | `Diocese.report_getFeatureUsageExportData` (R; 25 correlated UPDATEs on a temp table) | SiteLoginID, DioceseID, MonthCount | Cutoff = today + `MonthCount` months; counts/maxima "BETWEEN cutoff AND now" | GemBox xlsx `<dio>_feature_usage.xlsx` |
| Missing Attendance | `/missing-attendance?schoolId=` | SchoolInfo/MissingAttendance | GET* | Homeroom class-days of the current school year without an attendance record | none | [page] + dbo.Organization, dbo.Terms, dbo.Classes, dbo.Courses, dbo.UsersSimple, dbo.DaysOff, dbo.ClassAttendanceRecords, dbo.ClassYearStartDelays, Diocese.Deaneries | - | `DioceseNew.report_getMissingAttendanceData` (R) -> for "all" `Diocese.report_getMissingAttendanceData` (R); `dbo.ExplodeDates`, `dbo.System_getCurrentSchoolYearID` | DioceseID, SiteLoginID, OrganizationID (-1 all) | Weekdays (Mon-Fri) from first core-term start to today, minus closed days (`DaysOff.IsClosed`), minus start delays, where the homeroom class has no `ClassAttendanceRecords` row; Pre-2 (grade 15) excluded for diocese 24 | none (HTML table) |
| Enrollment trend add | `/ReportManager/SchoolInfo/EnrollmentTrendAdd` | SchoolInfo/EnrollmentTrendAdd | GET | Returns `View()` named `EnrollmentTrendAdd`; the file is `enrollment-trendadd.cshtml` (empty) | none | - | - | - | - | - | - |
| Non Report Card Course page | `/non-report-card-courses-export` | SchoolInfo/NonReportCardCourse | GET* | School + year filter | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| Non Report Card Course export | `/export-nonreport-card?schoolId=&schoolYear=` | SchoolInfo/ExportNonReportCardCourse | GET* | School, course, teacher, starting term, student count for courses not on report cards | none | dbo.Organization, dbo.SchoolYear, dbo.Terms, dbo.Classes, dbo.Courses, dbo.UsersSimple, dbo.ClassAttendanceRegistrations + [getSchools] | - | `Diocese.report_getNonReportCardStudentCountExportData` (R) | SiteLoginID, DioceseID, OrganizationID (-1 all), Year | `COUNT(DISTINCT car.UserID)` per school/course/teacher; `MIN(RCDisplay)` = starting term; core terms, non-homeroom, `ShowOnReportCard = 0`, `YEAR(StartDate) = Year` | GemBox xlsx |
| School Archive page | `/school-archive-report` | SchoolInfo/SchoolArchiveReport | GET* | School drop-down | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| School Archive export | `/school-archive-report-export?schoolid=` | SchoolInfo/SchoolArchiveReportExport | GET* | Full school data dump in 23 sheets: students, immunizations (decrypted), student years, attendance, emergency contacts, Terra Nova scores, staff, staff years, staff PD, staff attendance, sick time, relatives, families, terms, course grades, skill grades, learner behavior grades, homeroom comments, principal comments, GPA, courses, conduct, scholarship | none | ~70 objects, see table list (Users_BASE, UsersSimple, Billing.BillingUsers(Simple), SMS.*, dbo.TermGrades, dbo.SkillGrades, dbo.LearnerBehaviorGrades, dbo.GPAs, ReportCards.PrincipalComments, dbo.UserDiscipline, dbo.StaffAttendance, dbo.AccumulatedSickDays, SMS.ImmunizationHistory, dbo.ScholarshipStudent, dbo.ScholarshipDonor, PD views ...) | - | `Diocese.report_getSchoolArchiveData` -> `Reports.getSchoolArchiveData` (R), `dbo.System_getMedicalKey` (passphrase), `dbo.getStudentSchoolAttendance`, `SMS.family_hasActiveStudents` | OrganizationID, DioceseID | Raises "School was not found in this Diocese" if the school is not in the diocese; immunizations decrypted with `DecryptByPassPhrase` | ClosedXML xlsx (23 worksheets) `<school>_archive_<ticks>.xlsx` |
| School Attendance page | `/school-attendance-report` | SchoolInfo/SchoolAttendance | GET* | Date range + school filter, stat tiles, charts | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| School Attendance data | `/school-attendance-report-export?StartDate=&Enddate=&Schoolid=` | SchoolInfo/GetShoolAttendenceAjaxData | GET* (AJAX `attendance-report.js`) | JSON: totals, % absent/tardy, per-day series, per-school table | none | dbo.Courses, dbo.Classes, dbo.ClassAttendanceRecords, dbo.AttendanceHistory, dbo.AttendanceStatus, dbo.ClassAttendanceRegistrations, dbo.Organization + [getSchools] | - | `Diocese.report_getAttendanceReportAjaxPage` (R) | SiteLoginID, DioceseID, StartDate, EndDate, OrganizationID | Per school per homeroom class date: Attendance = registrations active that day (`FirstAttendanceDate <= date <= WithdrawalDate/open`); Absent = SUM(`AttendanceStatus.Multiplier`) where `IsAbsent`; Tardy = SUM(Multiplier) where `IsTardy`; AbsentPercentage = Absent / Attendance x 100; TardyPercentage = Tardy / Attendance x 100 | jqPlot line/bar charts, circular stat, DT buttons |
| School Enrollment by Grade | `/enrollment-by-grade?orgID=&reportDate=` | SchoolInfo/SchoolEnrollmentbyGrade | GET* | Pivot school x grade with Total column and a footer of column sums | none | [page] + dbo.SchoolYear, dbo.Terms, dbo.Classes, dbo.ClassAttendanceRegistrations, dbo.Courses, dbo.UsersSimple, dbo.Organization, dbo.GradeLevels | - | `Diocese.report_getSchoolGradeLevelEnrollment` (R, dynamic PIVOT) | SiteLoginID, DioceseID, TargetDate (default today), OrganizationID (-1 all) | Enrolled on target date (below); Total = sum of grade columns; footer sums in Razor | none (HTML) |
| School Enrollment by Parish and Grade page | `/parish-enrollment-by-grade` | SchoolInfo/SchoolEnrollmentbyParishandGrade | GET* | Filter page | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... data | `/ParishEnrolment-bygrade-databind?organizationID=&targetDate=` | SchoolInfo/FetchEnrollmentNextYearReportData(int,string) | GET* (AJAX `parish-enrollment-by-grade.js`) | HTML table built in C#: parish, city, one column per grade, Total | none | dbo.ParishList (view incl. Diocese.ParishList), SMS.Sacrament, dbo.SchoolYear, dbo.Terms, dbo.Classes, dbo.Courses, dbo.ClassAttendanceRegistrations, dbo.UsersSimple, dbo.GradeLevels + [getSchools] | - | `Diocese.report_getParishGradeLevelEnrollment` (R, dynamic PIVOT) | SiteLoginID, DioceseID, OrganizationID, TargetDate | Students enrolled on target date grouped by their sacrament parish (`SMS.Sacrament.ParishID`); "(not entered)" names/phones/cities repaired by matching phone/name in ParishList; COUNT per parish x grade; Total | DT buttons |
| School Enrollment Trend page | `/school-enrollment-trend` | SchoolInfo/SchoolEnrollmentTrend | GET* | Filter page, stat tiles, chart, per-school table with link to Retention Summary | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... data | `/school-enrolment-data?orgID=&TargetDate=` | SchoolInfo/FetchSchoolEnrollmentTrend | GET* (AJAX `enrollment-trend.js`) | JSON for 16 school years | none | dbo.SchoolYear, dbo.SchoolYears, dbo.Terms, dbo.Classes, dbo.Courses, dbo.ClassAttendanceRegistrations, dbo.UsersSimple, dbo.Organization + [getSchools] | - | `Diocese.report_getEnrollmentTrendReportAjaxPage` (R) | SiteLoginID, DioceseID, OrganizationID, TargetDate | Target date and the same date in each of the 15 previous years; per school/year EnrollmentCount = COUNT(DISTINCT student) enrolled on that date; Change % = count / previous year count x 100 - 100; AverageEnrollment = SUM / COUNT(DISTINCT school) (integer division); HighestEnrollment = MAX; EnrollmentChangeStat = current-year total / previous-year total x 100 - 100 | Chart.js line/bar; DT buttons |
| Retention Summary | `/retention-summary?id=&year=` | SchoolInfo/RetentionSummary | GET* (link from trend table) | One school-year retention: counts, % tiles, top-8 "new from" and "withdrew to", student list | none | dbo.ClassRegistrations, dbo.Users, dbo.Users_BASE, dbo.UsersSimple, dbo.Classes, dbo.Terms, dbo.SchoolYears, dbo.ClassAttendanceRegistrations, dbo.AttendanceHistory, dbo.ClassAttendanceRecords, dbo.ClassWithdrawalDates, dbo.WithdrawalTypes, dbo.StudentGradeLevels, dbo.GradeLevels, dbo.Organization | - | `Diocese.report_getStudentRetentionSummary` (R) | SiteLoginID, DioceseID, OrganizationID, TargetYearStart | Enrolled = accepted homeroom registration in the year. New = enrolled this year, not last year; Withdrawn = homeroom withdrawal type 1 this year, or (past year) not enrolled next year; Remained = enrolled last and this (and next, for past years); "Year or Less" = new and withdrawn; Graduated = left with Permission -1; "Started School" = new in Pre-2/Pre-3/Pre-K/K; FirstYear = earliest school-year start; YearsAttended = target year - FirstYear; AverageYears = AVG(YearsAttended); Razor: % = count x 100 / EnrolledThisYear (integer), Net = enrolled - withdrawn - partial - graduated | Chartist / Chart.js pie, DT buttons |
| Nutritional Development Service page | `/nutritional-development-service` | SchoolInfo/NutritionalDevelopmentService | GET* | School drop-down | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/export-nutritional-development-service?schoolId=` | SchoolInfo/ExportNutritionalDevelopmentService | GET* | Active student roster in a state food-service import layout (site number, local ID, PAsecureID, names, DOB, gender, grade/room codes, address, ethnicity H/N, race codes, mother/father names, start/end date) | none | dbo.Users, dbo.UsersSimple, SMS.FamilyMoms, SMS.FamilyDads, dbo.Organization, dbo.GradeLevels, dbo.StudentInfo, SMS.Demographics, dbo.Ethnicity, dbo.StateList | - | `Diocese.report_getStudentInfo` (R) | SiteLoginID, DioceseID, orgid | Grade codes (14 -> KG; 15-18 -> PK; else 2 digits); race mapping of 27 ethnicity names to 2-letter codes | GemBox xlsx |
| Brooklyn diocese student data page | `/brooklyn-diocese-student-data` | SchoolInfo/BrooklynDioceseStudentData | GET | Returns `View()` but no view file exists (runtime error) | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/export-brooklyn-diocese-student-data?schoolId=` | SchoolInfo/ExportBrooklynDioceseStudentData | GET | Calls `Diocese.report_getStudentData` which **does not exist** in optionccom; returns redirect | none | - | - | `Diocese.report_getStudentData` (missing) | SchoolYear = 0 (school/diocese params commented out) | - | (GemBox xlsx, never produced) |
| School Prospect Counts | `/school-prospect-counts` | SchoolInfo/SchoolProspectCounts | GET* | School, prospect count | none | Billing.BillingUsersSimple, dbo.Organization + [getSchools] | - | `Diocese.reports_getSchoolProspectCountPage` (R) | DioceseID, SiteLoginID | COUNT(*) of users with `IsProspect = 1` and login enabled, per school | none (HTML) |
| School Registration for Next Year page | `/enrollment-next-year` | SchoolInfo/SchoolRegistrationforNextYear | GET* | School/group filter | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... detail | `/enrollment-nextyear?orgorgroupid=` | SchoolInfo/FetchEnrollmentNextYearReportData(string) | GET (AJAX, `[HttpGet]`) | HTML table built in C#: county, school, student, mother, father, address, family phone/email, religion, parish, next-year grade, new, retained, prospect, DOB, registration date | none | Billing.BillingUsersSimple, SMS.FamilyUsers, SMS.Families, SMS.FamilyRelationshipTypes, Admissions.Prospects, Admissions.ApplicationStatusTypes, dbo.ClassRegistrations, dbo.Classes, dbo.Terms, dbo.ParishList, SMS.Sacrament, dbo.UsersSimple, dbo.GradeLevels, dbo.Religions, dbo.Organization, Diocese.SchoolGroupSchools, Access.Logins, Access.SiteLogins, Diocese.Users | - | `Diocese.Report_getEnrollmentNextYearAjaxPage` (R); `dbo.FamilyMom`, `dbo.FamilyDad`, `dbo.ConvertBitToYesNo`, `dbo.FormatPhone` | SiteLoginID, OrgOrGroupID (`O<id>`/`G<id>`) | Population: active students with `IsEnrolledNextYear = 1`, plus prospects enrolled next year or "Accepted". New = no class registration in the current year; NextGradeLevel = grade whose `PreviousGradeLevelID` = current grade (returning, not retained), else same grade | DT buttons |
| ... grade summary | `/enrollment-summary-nextyear?orgorgroupid=` | SchoolInfo/FetchEnrollmentNextYearGradeSummaryReportData | POST (AJAX, `[HttpPost]`) | HTML table: next-year grade, capacity, currently enrolled, registered for next year, new; K-8 TOTAL and TOTAL rows | none | as above + dbo.ClassCapacityByGradeLevel, dbo.SchoolYears | - | `Diocese.Report_getEnrollmentNextYearGradeSummaryAjaxPage` (R) | SiteLoginID, OrgOrGroupID | Per next-year grade: RegNext = COUNT(students moving into it) + retained in it; New = COUNT(new); CurrentlyEnrolled = COUNT(DISTINCT active users in that grade this year); Capacity = SUM(`ClassCapacityByGradeLevel.Capacity`) for current term; K-8 TOTAL = sums over grades K,1-8; TOTAL = all grades | (rendered as HTML, no buttons) |
| Student Prospect Information page | `/prospect-contact-export` | SchoolInfo/StudentProspectInformationExport | GET* | School drop-down | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/prospect-export-excel-data?schoolid=` | SchoolInfo/ExportExcelProspectInformationExport | GET* | Prospects with family contact, addresses, parents, public school and rating, parish, application status, registered date, online registration | none | Billing.BillingUsersSimple, dbo.Users_BASE, SMS.FamilyUsers, SMS.Families, dbo.UsersExtended, dbo.Years, dbo.GovernmentFundedPrograms, Admissions.Prospects, Admissions.ApplicationStatusTypes, dbo.PublicSchools, SMS.Sacrament, dbo.ParishList, dbo.Organization + [getSchools] | - | `Diocese.report_getProspectContactExportData` (R) | SiteLoginID, DioceseID, OrganizationID (-1 all) | grade code mapping | GemBox xlsx |
| runReport (test leftover) | `/ReportManager/SchoolInfo/runReport` | SchoolInfo/runReport | any | Runs enrollment by grade/gender with the hard-coded date 9/16/2019, redirects | none | as Enrollment by Grade and Gender | - | `Diocese.report_getEnrollmentByGradeAndGender` | organizationTypeID (targetDate ignored) | - | - |
| Brooklyn School Summary | `/brooklyn-school-summary` | SchoolInfo/BrooklynSchoolSummary | GET* (catalogue: disabled) | Data-quality dashboard per school: active students/families, students not in classes, last attendance date, earliest registration, missing public school/religion/parish/start date, invalid start dates, families without parents/e-mail, families with conflicting religion/parish, pending prospects, prospects without follow-up, principal | none | dbo.Organization, Diocese.Deaneries, dbo.StudentsAndProspects, SMS.FamilyUsers, SMS.Families, SMS.UserEmails, SMS.Sacrament, dbo.ClassRegistrations_BASE, dbo.ClassAttendanceRecords_BASE, dbo.Classes, dbo.Terms, dbo.SchoolYear, dbo.Users_BASE, dbo.UsersSimple, dbo.GovernmentFundedPrograms, dbo.StudentComments, Admissions.ProspectMilestones + [getSchools] | - | `Diocese.report_getBrooklynSchoolSummary` (R) | SiteLoginID, DioceseID | COUNT/SUM(CASE) per school (e.g. MissingParish = Catholic students without sacrament parish; Discrepant = families with COUNT(DISTINCT religion/parish) > 1; ProspectsWithoutFollowup = "Received" prospects with no comments and no milestones) | DT buttons |

"Enrolled on target date" (used by Enrollment by Grade, by Grade and Gender, by Parish and Grade, Trend): per school take
the school year containing the date, its core terms (term end = day before next term start), the core term containing
the date, the homeroom registrations of that term; a student counts when (start <= date <= withdrawal or term end),
where start = the term start if the student was in the previous term's homeroom without withdrawal, else the
registration's first attendance date; or when the secondary first attendance date <= date. Grade = the homeroom
course's grade level.

## 4. StudentStatistics

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C* Grades page | `/c-star-grades` | StudentStatistics/CStarGrades | GET* | School, term, grades, min/max grade filter | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| School filters | `/ReportManager/StudentStatistics/GetSchoolFilters?orgId=` | StudentStatistics/GetSchoolFilters | GET* (AJAX, CStar and Free/Reduced pages) | JSON terms + grades of a school | none | dbo.SchoolYears, dbo.Terms, dbo.UsersSimple, dbo.GradeLevels | - | `Diocese.report_getSchoolFilterAjaxPage` (R) | SiteLoginID, DioceseID, OrganizationID | - | - |
| C* Grades data | `/ReportManager/StudentStatistics/GetCStarGrade` | StudentStatistics/GetCStarGrade | POST* (AJAX) | Students whose term grade (numeric) is in [min, max]: grade, class, student, grade level, phone, homeroom | none | dbo.UsersSimple, dbo.TermGrades (TermGrades_BASE 48.6M), dbo.Users, dbo.Terms, dbo.StudentGradeLevels, dbo.GradeLevels, dbo.Classes, dbo.StudentHomerooms | - | `Diocese.report_getStudentCStarGrades` (R) | organizationID, term, grades (CSV), minGrade, maxGrade | `TermGrades.CalculatedNumeric BETWEEN min AND max`, active students in the grades; ordered by grade desc | DataTable in page (no export buttons configured) |
| Free or Reduced Meals page | `/free-reduced-meal` | StudentStatistics/FreeorReducedMeals | GET* | Filter page | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... data | `/ReportManager/StudentStatistics/GetFreeorReducedMeals` | StudentStatistics/GetFreeorReducedMeals | POST* (AJAX) | Students with free/reduced breakfast or lunch, address | none | dbo.Users, dbo.GovernmentFundedPrograms, dbo.GradeLevels | - | `Diocese.report_getStudentFreeReducedMeal` (R) | organizationID, type (Mode 0 any, 1 reduced, 2 free), grades | Mode 0: Lunch > 0 or Breakfast > 0; else Lunch = Mode or Breakfast = Mode; codes 2 Free, 1 Reduced | DT buttons |
| Student Contact page | `/student-contact-export` | StudentStatistics/StudentContactInformation | GET* | School + grades | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/ReportManager/StudentStatistics/ExportStudentContact?orgID=&gradeLevels=` | StudentStatistics/ExportStudentContact | GET* | Active students with family, grade, gender, parents, contacts, religion, parish, ethnicity, public school ... | none | dbo.Users, dbo.Organization, SMS.Families, SMS.Demographics, SMS.Sacrament, dbo.Ethnicity, dbo.GovernmentFundedPrograms, dbo.GradeLevels, dbo.Religions, dbo.ParishList, dbo.PublicSchools, dbo.PublicSchoolDistricts + [getSchools] | - | `Diocese.report_getStudentContactExportData` (R); `dbo.FamilyDad/FamilyMom`, `Diocese.GradeLevelDisplay` | SiteLoginID, DioceseID, OrganizationID, GradeLevelList | - | GemBox xlsx (only when rows > 0) |
| Student Profile Export page | `/student-profile-export` | StudentStatistics/StudentProfileExport | GET* | School, profile type, student type, include disabled | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/ReportManager/StudentStatistics/ExportStudentProfileData?orgID=&profileType=&studentType=&disabledType=&page=` | StudentStatistics/ExportStudentProfileData | GET* | One of 7 profile layouts (main, demographics, family, family-condensed, government, sacraments, security) with a merged group header row | none | dbo.UsersSimple + [getSchools]; per layout: dbo.Users, dbo.UsersExtended, dbo.Ethnicity, dbo.Religions, SMS.MiscellaneousFieldNames, dbo.Classes, dbo.StudentHomerooms, dbo.Countries, dbo.Languages, SMS.Demographics, dbo.StateList, SMS.Families, SMS.UserEMails, SMS.UserPhones, dbo.GovernmentFundedPrograms, dbo.SubsidizedTransportModes, dbo.PublicSchools, dbo.PublicSchoolDistricts, SMS.Sacrament, dbo.ParishList, SMS.StudentSecurity, dbo.GradeLevels | - | `Diocese.report_getProfileSummary` (R) -> `Diocese.report_getProfileSummary{Main,Demographics,FamilyInfo,CondensedFamilyInfo,Government,Sacraments,StudentSecurity}` (R), `dbo.term_getCurrentTerm` | SiteLoginID, DioceseID, OrganizationID, ReportType, Permission (students 3, alumni -1, all 0 = 3 and -1), IncludeDisabled | Header ranges from result set 0 (StartPosition/EndPosition merged); dates formatted MM/dd/yyyy; header typo fixes in C# | GemBox xlsx |
| Pennsylvania Average Daily Membership | `/pennsylvania-adm-report` | StudentStatistics/PennsylvaniaAverageDailyMembership | GET* | School drop-down; opens external report `DioPennAvgDailyMembership.aspx?dioceseUserID=&dioceseID=&schoolID=` | none | [page] | - | `Diocese.report_getGenericReportData` | - | (external) | External |
| Top 5 Zip Codes | `/top-5-zips` | StudentStatistics/Top5ZipCodes | GET* | Per school: ID, name, SID (accounting number), the 5 most frequent physical ZIPs with counts | none | dbo.SchoolYears, dbo.Terms, dbo.Classes, dbo.ClassAttendanceRegistrations, dbo.Users, dbo.Organization + [getSchools] | - | `Diocese.report_getSchoolsTopZip` (R) | SiteLoginID, DioceseID | Year = the latest school-year start (over all schools) on or before today; per school COUNT(DISTINCT student) with a homeroom registration in that year, grouped by physical ZIP; ROW_NUMBER by count desc, top 5 | none (HTML, DataTables) |
| Brooklyn Enrollment Summary | `/brooklyn-enrollment-summary` | StudentStatistics/BrooklynEnrollmentSummary | GET* (catalogue: disabled) | Per school/deanery: next-year registrations by grade (N, PK, K, 1-8), K-8, N-8, N-PK, and K-8 census counts 1-4 years ago | none | dbo.Organization, Diocese.Deaneries, dbo.StudentsAndProspects, dbo.GradeLevels, dbo.Classes, dbo.Courses, dbo.Terms, dbo.SchoolYears, dbo.SchoolCensusDayRegistration + [getSchools] | - | `Diocese.report_getBrooklynEnrollmentSummary` (R) | SiteLoginID, DioceseID | Count = SUM(CASE) of students moving to next grade (`NextGradeLevelID`) or prospects in that grade, with `IsEnrolledNextYear`; Kto8 = K+1..8; Nto8 = Pre2/3+PK+K..8; NtoPreK = Pre2/3+PK; history from `SchoolCensusDayRegistration` | DT buttons |

## 5. StaffInfo

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Professional Staff | `/professional-staff?OrgID=` (form POST) | StaffInfo/ProfessionalStaff | GET*/POST* | School drop-down; grid of active professional staff: first, last, e-mail, school, school ID, full time, religious status | none | [page] + dbo.Organization, dbo.UsersSimple, dbo.StaffInfo, SMS.UserEmails | - | `Diocese.report_getGenericReportData`, `Diocese.report_getProfessionalStaffReportAjaxPage` (R) | SiteLoginID, DioceseID, OrganizationID (-1 all) | Permission >= 4, login enabled, `StaffInfo.IsProfessional = 1` | none (HTML); `professional-staff.js` calls a dead URL `/services/reports/...` |
| Professional Staff data (unused) | `/professional-staff-data?SchoolId=` | StaffInfo/ProfessionalStaffData | GET | Runs the same procedure, discards the result, returns `View()` with no view file | none | as above | - | `Diocese.report_getProfessionalStaffReportAjaxPage` | SchoolId | - | - |
| School Classes and Teachers | `/school-classes-teachers?OrgID=` | StaffInfo/SchoolClassesandTeachers | GET* | Current core-term classes: school, term, class ID, class, grade, teacher ID/name, teacher school e-mail | none | [page] + dbo.Organization, dbo.Courses, dbo.Classes, dbo.GradeLevels, dbo.Terms, dbo.SchoolYears, dbo.UsersSimple, SMS.UserEmails | - | `Diocese.Report_getClassesAndTeachersAjaxPage` (R) -> `Diocese.getCustomerSchoolList`; `dbo.System_getCurrentCoreTerm` | SiteLoginID, DioceseID, OrganizationID (-1 all; -2 = not run) | Only teachers with an e-mail of type 2 (INNER JOIN) | none (HTML) |
| Staff PD History page | `/staff-professional-development` | StaffInfo/StaffProfessionalDevelopment | GET* | School (SMS or PD customers, sharing), date range (diocese PD year start, last 10 years), staff list; opens external `DioStaffProfessionalHistory.aspx?DioceseID=&siteloginid=&OrgID=&StartDate=...` | none | Diocese.getSchools, dbo.Organization, PD.DioceseSettings | - | `Diocese.report_getStaffPDReportPage` (R) | SiteLoginID, DioceseID | Date options: diocese PD year start each year from today - 10 years, "All Dates" (-1), "Current Period" (-2) | External |
| Staff list of a school | `/ReportManager/StaffInfo/GetSchoolFilters?orgId=` | StaffInfo/GetSchoolFilters | GET* (AJAX) | JSON active staff (Permission >= 4) of a school | none | dbo.UsersSimple | - | `Diocese.general_getStaffListPage` (R) | SiteLoginID, OrganizationID | - | - |
| Staff PD PDF | `/staff-professional-pdf?SchoolId=&Date=&StaffList=` | StaffInfo/StaffProfDevPDF | GET | Redirects to `<ReportBaseURL>/WebUI/DioceseReports/StaffProfessionalDevelopment.apsx?SiteLoginID=&DioceseId=&...` (typo `.apsx`) | none | - | - | (external; `Diocese.report_getStaffPDReportData` exists but is never called from this portal) | SchoolId, Date, StaffList | - | External |
| Safeguarding / Virtus page | `/safeguarding-virtus-abuse` | StaffInfo/SafeguardingVirtusAbusePrevention | GET* | School filter, stat tiles, school table, detail table | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... data | `/safeguarding-virtus-abuse-data?schoolid=` | StaffInfo/SafeguardingVirtusAbusePreventionData | GET* (AJAX `virtus.js`) | JSON totals, percentages, per-school and per-person rows | none | dbo.UsersSimple (Virtus/abuse-certification columns of Users_BASE), dbo.Organization + [getSchools] | - | `Diocese.report_getVirtusReportAjaxPage` (R) | OrganizationID (-1 all), SiteLoginID, DioceseID | Staff = Permission 4/9, login enabled. Totals: people, Virtus certified, code of conduct signed, fingerprinted (date not null), state background check, abuse-prevention certified; each % = total / people x 100 (DECIMAL(5,2)); 1900-01-01 dates treated as NULL | circular stats, DT buttons |

## 6. EducationStandards

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Healthy High Five page | `/healthy-five-export` | EducationStandards/HealthyHighFiveData | GET* | School drop-down | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/healthy-five-data-export?SchoolId=` | EducationStandards/HealthyHighFiveDataExport | GET* (AJAX) | Students K-8: site, names, grade, DOB, gender, homeroom, mother/father names and home/work/cell phones, PE class | none | dbo.Organization, Diocese.Courses (view), dbo.Courses, dbo.Classes, dbo.ClassRegistrations, dbo.UsersSimple, SMS.FamilyUsers, dbo.GradeLevels, dbo.StudentHomerooms, SMS.UserPhones + [getSchools] | - | `Diocese.report_getHealthyHighFiveExportData` (R); `dbo.FamilyMom/FamilyDad`, `dbo.System_getCurrentTerm` | OrganizationID (-1 all), SiteLoginID, DioceseID | PE class = class of a diocesan course named like '%Physical Education%' in the current term | CSV-in-JSON `.txt` (header row; values joined with "," without quoting) |
| NYS Regents page | `/nys-regents-exam-export` | EducationStandards/NYSRegentsExamExport | GET* | School + course (diocesan Regents courses) + date | none | dbo.Organization, dbo.Courses + getSchools | - | `Diocese.report_getNYSRegentsExportPage` (R), `Diocese.SchoolListXML` | SiteLoginID, DioceseID | Course list hard-coded to diocese 24 | - |
| ... export | `/nys-regents-exam-export-data?SchoolId=&CourseId=&ReportDate=` | EducationStandards/NYSRegentsExamExportData | GET* (AJAX) | **Broken**: calls the Healthy High Five repository method and adds `DioCourseID` twice; the intended `Diocese.report_getNYSRegentsExportData` is never called | none | - | - | (intended `Diocese.report_getNYSRegentsExportData`: dbo.Classes, ClassRegistrations, ClassAttendanceRegistrations, Courses, Organization, Terms, UsersSimple, Years) | SchoolId, CourseId, ReportDate | - | CSV-in-JSON (empty) |
| NYS Entry/Exit page | `/nys-entry-exit-export` | EducationStandards/NYSStudentEntryExitExport | GET* | School, year, grades | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/nys-student-entryexit-export-data?school=&year=&grades=` | EducationStandards/FetchNYSStudentEntryExitExportData | GET* (AJAX) | NYS SIRS entry/exit fixed fields (district/location code, school year date, 9-digit student ID, entry date/type 0011, grade code, exit date/code) | none | dbo.Organization, dbo.SchoolYears, dbo.Years, dbo.UsersSimple, dbo.Users, dbo.StudentGradeLevels, dbo.GradeLevels, dbo.ClassRegistrations, dbo.Classes, dbo.Terms, SMS.StateExitCodes + [getSchools] | - | `Diocese.reports_getNYSEntryExitData` (R), `dbo.PopStrings` | SiteLoginID, DioceseID, OrganizationID, TargetYear, GradeLevels | Entry date = MIN(first attendance) in the year or StartDate, floored at year start; school year date = year end month + "-30"; grade codes 01-12, KF, PKF | CSV-in-JSON `.txt` (no header; file name says "student_lite") |
| NYS Student Lite page | `/nys-student-lite-export` | EducationStandards/NYSStudentLiteExport | GET* | School, year, grades | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | - |
| ... export | `/nys-student-lite-export-data?school=&year=&grades=` | EducationStandards/NYSStudentLiteExportData | GET* (AJAX) | NYS SIRS student lite record (demographics, guardians, homeroom, immunization date, ...) | none | dbo.Users, dbo.UsersSimple, dbo.StudentGradeLevels, dbo.GradeLevels, dbo.Classes, dbo.ClassRegistrations, dbo.Terms, dbo.Years, dbo.SchoolYears, SMS.Demographics, SMS.ImmunizationHistory, SMS.FamilyDads, SMS.FamilyMoms, dbo.Ethnicity, dbo.Countries, dbo.StateList, dbo.PublicSchools, dbo.GovernmentFundedPrograms, dbo.Organization + [getSchools] | - | `Diocese.reports_getNYSStudentLiteData` (R), `dbo.System_getMedicalKey`, `dbo.PopStrings` | SiteLoginID, DioceseID, OrganizationID, TargetYear, GradeLevels | Immunization date = MIN(decrypted date) where decrypted immunization ID = 19 | CSV-in-JSON `.txt` |
| School Days | `/school-days` | EducationStandards/SchoolDays | GET* | Per school: ID, name, phone, instruction days, professional days, approval status drop-down + reason + Save; school name opens external `SchoolDays.aspx?DioceseID=&OrgID=` | none | dbo.Organization, dbo.SchoolYear, dbo.DaysOff, Diocese.DayOffCodes, dbo.SchoolDaysApprovals, dbo.SchoolDaysApprovalStatuses + [getSchools] | - | `Diocese.report_getSchoolDaysPage` (R, `WITH RECOMPILE`, WHILE loop), `dbo.ExplodeDates`, `dbo.System_getCurrentSchoolYearID` | DioceseID, SiteLoginID | InstructionDays = weekdays of the current school year minus closed days (`DaysOff.IsClosed`); ProfessionalDays = COUNT(days off with code 'PD') from the 1st of the start month to year end; status default 3 when no approval row | DT buttons; External |
| Save school-days approval | `/update-school-days-status?OrgId=&Status=&Reason=` | EducationStandards/UpdateSchoolDaysStatus | GET (AJAX `school-days.js`) | Replaces the approval of the school's current year | none | dbo.SchoolYear (via function) | **dbo.SchoolDaysApprovals (D + I)** | `Diocese.reports_updateSchoolDaysApprovalStatus` (W) | OrgId, Status (tinyint), Reason (max 50) | DELETE all rows of the current school year, INSERT (SchoolYearID, SiteLoginID, status, reason, now) in a transaction | JSON true/false; toastr "Your status has been updated." |
| Terra Nova page | `/terra-nova-user-export` | EducationStandards/TerraNovaUserExport | GET* | One button | none | - | - | - | - | - | - |
| ... export | `/terra-nova-user-export-data` | EducationStandards/TerraNovaUserExportData | GET* | Terra Nova (CTB) student roster per diocese layout (district, school codes, test level/form, birth date, gender, ethnicity, accommodations ...) | none | dbo.Organization, dbo.Years, dbo.Diocese, dbo.Classes, dbo.StudentHomerooms, dbo.UsersSimple, dbo.Gradelevels, dbo.TerraNovaGradeLevels, dbo.TerraNovaIDs, dbo.Languages, dbo.GovernmentFundedPrograms, SMS.Demographics | - | `DioceseNew.report_getTerraNovaUserExportData` (R; `Diocese.` version is the old layout) | SiteLoginID, DioceseID | Hard-coded branches for diocese 24 (Brooklyn districts DJL01-04, K/1/2 district codes, form 096/097/107) and 119 (grade sets, CRH/CRI/CRJ/CRK); school 8191 included although it does not share data | ClosedXML xlsx saved with a `.xls` name |
| Philadelphia Enrollment | `/philadelphia-enrollment-report` | EducationStandards/PhiladelphiaEnrollmentReport | GET* | School drop-down; opens external `PhiladelphiaLauncher.aspx?dioceseID=&schoolID=&FromPage=enrollement` | none | [page] | - | `Diocese.report_getGenericReportData` | - | - | External |
| Philadelphia Faculty | `/philadelphia-faculty-report` | EducationStandards/PhiladelphiaFacultyReport | GET* | as above, `FromPage=faculity` | none | [page] | - | same | - | - | External |
| Philadelphia Drill Log | `/philadelphia-drill-log-report` | EducationStandards/PhiladelphiaEmergencyDrillReport | GET* | as above, `FromPage=drill&userID=` | none | [page] | - | same | - | - | External |
| Brooklyn Prospect Management | `/brooklyn-prospect-management` | EducationStandards/BrooklynProspectManagementReport | GET* | Opens external `DioProspectMgmt.aspx?DioceseID=` | none | - | - | - | - | - | External |

## 7. FinancialInfo (diocese 24 only in the catalogue)

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Diocese ID Reconciliation export | `/diocese-id-verification-export` | FinancialInfo/DioceseIDReconcilliationExport | GET* | Possible duplicate students across schools with different Diocese IDs, in 4 sheets | none | dbo.StudentsAndProspects, dbo.Organization, SMS.Families, dbo.UsersSimple | - | `Diocese.report_getDioceseUserIDVerificationData` (R); `dbo.FamilyDad/FamilyMom`, `dbo.FormatPhone` | SiteLoginID, DioceseID | Population: students/prospects of the diocese with a Diocese ID, or active, or disabled in the last 8 months (demo schools excluded). Round 1: same first+last+DOB with COUNT(DISTINCT DioceseUserID) > 1; round 2: first+last+DOB year+month; round 3: first+last+DOB year; round 4: first name + address line 1; each round excludes users already matched | ClosedXML xlsx, 4 sheets |
| Prospect export | `/prospect-export` | FinancialInfo/ProspectExport | GET* | **Wrong data**: calls the same verification procedure and exports only its first result set (round-1 matches), file named `_diocese_ids_` | none | as above | - | `Diocese.report_getDioceseUserIDVerificationData` (R) | SiteLoginID, DioceseID | - | ClosedXML xlsx |

## 8. UserDemographics

| Feature | Route | Controller/Action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Parameters | Calculations | Exports |
|---|---|---|---|---|---|---|---|---|---|---|---|
| NCEA Data Export page | `/ncea-data-export` | UserDemographics/NCEADataExport | GET* | Year + grades | none | getSchools, dbo.Organization, dbo.GradeLevels, Diocese.SchoolGroups, dbo.SchoolYears, dbo.UsersSimple | - | `Diocese.report_getGenericReportPage` (R) | SiteLoginID, DioceseID | - | - |
| NCEA export | `/export-NCEA-data?schoolYear=&gradeLevels=&yearName=` | UserDemographics/ExportNCEAData | GET* | NCEA annual data collection: per school location/sponsorship/gender, enrollment by race x Catholic/non-Catholic/unknown, by grade, staff by race/religion/role, Title I, reduced meals, transport, board, extended day, waiting list, internet, E-Rate, disabilities, Hispanic split | none | dbo.Organization, dbo.SchoolYear, dbo.NCEAProfile, dbo.UsersSimple, dbo.StudentGradeLevels, dbo.GradeLevels, SMS.Demographics, dbo.Ethnicity, dbo.StaffInfo, dbo.GovernmentFundedPrograms, SMS.AcademicSupport, SMS.AcademicSupport_Disabilities, dbo.SchoolTypes, dbo.SchoolLocations, dbo.SchoolSponsorship, dbo.SchoolGender, dbo.Diocese | **dbo.NCEAProfile (I)** (see side effects) | year > 2018: `Diocese.SP_report_getNCEAExportData_2020`; else `Diocese.report_getNCEAExportData` (R/W); `dbo.StringSplit`, `dbo.FormatPhone` | SiteLoginID, DioceseID, SchoolYear, GradeLevels | Report date = 10/1/<year>. Students counted from `StudentGradeLevels` of the year, active or disabled after the year start / report date, start date <= year start + 1 month; pivots by ethnicity x religion; C#: one 0/1 cell per location, sponsorship, gender and location x sponsorship; elementary vs secondary sheet by school type; column totals `=SUM(D11:D310)` and row totals `=SUM(C43:E43)` | year > 2018: GemBox fills template `wwwroot/Attachments/NCEA/DiocesanForm20-21.xls` (copied, loaded, temp file deleted), output `.xlsx`; else GemBox plain xlsx |
| NCEA Summary | `/ncea-summary` | UserDemographics/NCEASummaryReport | GET* | Date input; opens external `DioceseLauncher.aspx?DioceseID=&date=` | none | - | - | - | - | - | External |
| Religious Ed Enrollment by Grade and Gender | `/religious-enrollment-grade-gender` | UserDemographics/ReligiousEdEnrollment | GET*/POST* | Same pivot as Enrollment by Grade and Gender for religious-ed programs (OrganizationTypeID 2) | none | as Enrollment by Grade and Gender | - | `Diocese.report_getEnrollmentByGradeAndGender` (R) | SiteLoginID, DioceseID, OrganizationTypeID = 2, TargetDate | as above | DT buttons |
| runReport (test leftover) | `/ReportManager/UserDemographics/runReport` | UserDemographics/runReport | any | Returns the enrollment DataSet as JSON | none | as above | - | `Diocese.report_getEnrollmentByGradeAndGender` | targetDate, organizationTypeID | - | JSON |

Accidental endpoints: public helper methods on controllers are MVC actions: `StudentStatistics/ExportToExcelWithDataType`,
`UserDemographics/AssignvaluetoExcel`, `UserDemographics/AssignFormaula` (they fail on binding, but are routable).

### Scope per report (which schools are included)

| Scope | Features |
|---|---|
| G (correct) | Enrollment by Grade and Gender, Religious Ed Enrollment, School Enrollment by Grade, by Parish and Grade, Enrollment Trend, Missing Attendance, School Prospect Counts, Prospect Contact export, Student Contact export, Student Profile export, Top 5 ZIPs, Brooklyn summaries, Staff PD page, NYS Entry/Exit, NYS Student Lite (year lookup), all [page] drop-downs |
| G- (includes non-sharing schools) | Feature Usage, Non Report Card Course, School Attendance, Professional Staff, Virtus, Healthy High Five, School Days, Ad Hoc type 4 |
| D / D- (ignores school-group restriction) | School Classes and Teachers (D + customer), Terra Nova (D + customer + school 8191), NCEA (D + customer + SMS), School Archive (D-), Diocese ID verification (D-) |
| NONE (request ID trusted) | Ad Hoc types 1-3, Bus Information data, School filter AJAX (both), C* Grades data, Free/Reduced data, Retention Summary, Nutritional export, Next-year detail and summary, staff list AJAX, Save school-days approval |

## Tables and procedures of this area

`Other refs` = number of distinct procedures, functions and views **outside** the `Diocese` and `DioceseNew` schemas that
reference the object (`sys.sql_expression_dependencies`); `Dio refs` = referencing objects inside those two schemas.
A high other-ref count shows the object is owned by the school system. Row count = `sys.partitions` (tables only).

### Tables (base tables)

| Table | R/W | Other refs | Dio refs | Rows |
|---|---|---|---|---|
| Diocese.AdHocReports | R/W (I/U) | 0 | 5 | 78 |
| Diocese.Reports | R | 0 | 7 | 41 |
| DioceseNew.Reports | R | 0 | 1 | 41 |
| Diocese.ReportCategories | R | 0 | 6 | 11 |
| Diocese.SchoolGroups | R | 2 | 11 | 49 |
| Diocese.SchoolGroupSchools | R | 5 | 14 | 770 |
| Diocese.SchoolGroupMembers | R (getSchools) | 0 | 8 | 51 |
| Diocese.Users | R | 33 | 49 | 6,926 |
| Diocese.Deaneries | R | 13 | 4 | 45 |
| Diocese.DayOffCodes | R | 19 | 3 | 924 |
| dbo.SchoolCensusDayRegistration | R | 0 | 2 | 741 |
| dbo.SchoolDaysApprovals | **R/W (D/I)** | 2 | 3 | 69 |
| dbo.SchoolDaysApprovalStatuses | R | 2 | 2 | 3 |
| dbo.NCEAProfile | **R/W (I)** | 11 | 8 | 5,140 |
| dbo.TerraNovaIDs | R | 0 | 7 | 223 |
| dbo.TerraNovaGradeLevels | R | 5 | 6 | 4,960 |
| Access.Logins | R | 1 | 22 | 632 |
| Access.SiteLogins | R | 4 | 32 | 625 |
| dbo.Diocese | R | 180 | 39 | 189 |
| dbo.Users_BASE (behind Users, UsersSimple, Billing.BillingUsersSimple, StudentsAndProspects) | R | 401 | 8 | 1,287,924 |
| dbo.UserPermissions | R | 39 | 1 | 410,730 |
| dbo.GradeLevels | R | 684 | 79 | 23 |
| dbo.SchoolYear (behind SchoolYears, Years) | R | 174 | 16 | 6,409 |
| dbo.StudentGradeLevels | R | 128 | 14 | 1,515,954 |
| dbo.ClassRegistrations_BASE (behind ClassRegistrations, ClassAttendanceRegistrations) | R | 22 | 1 | 58,553,369 |
| dbo.ClassAttendanceRecords_BASE | R | 5 | 1 | 12,155,771 |
| dbo.ClassWithdrawalDates | R | 13 | 2 | 110,671 |
| dbo.ClassYearStartDelays | R | 13 | 2 | 3,894 |
| dbo.AttendanceStatus | R | 122 | 2 | 9,058 |
| dbo.AttendanceReasons | R | 27 | 0 | 7,027,902 |
| dbo.WithdrawalTypes | R | 1 | 2 | 3 |
| dbo.GovernmentFundedPrograms | R | 172 | 35 | 426,122 |
| dbo.SubsidizedTransportModes | R | 6 | 3 | 7 |
| dbo.TransportSubsidies | R | 1 | 1 | 3 |
| dbo.StaffInfo | R | 61 | 11 | 101,304 |
| dbo.YearlyStaffInformation | R | 19 | 1 | 110,099 |
| dbo.StaffAttendance | R | 24 | 1 | 327,592 |
| dbo.AccumulatedSickDays | R | 10 | 0 | 46,842 |
| dbo.StudentInfo | R | 8 | 1 | 68,431 |
| dbo.StudentComments | R | 17 | 2 | 27,507 |
| dbo.Ethnicity | R | 72 | 25 | 27 |
| dbo.Religions | R | 95 | 16 | 39 |
| dbo.Countries | R | 61 | 10 | 234 |
| dbo.Languages | R | 38 | 11 | 120 |
| dbo.OrganizationSettings | R | 161 | 2 | 19,624 |
| dbo.OrganizationTypes | R | 4 | 1 | 2 |
| dbo.StudentRegistrationOptions | R | 29 | 2 | 734 |
| dbo.HomeTemplate / dbo.HomepageTemplates | R | 42 / 14 | 3 / 1 | 31,496 / 8 |
| dbo.BillingTransactions | R | 173 | 1 | 24,234,322 |
| dbo.ClassLunchRecords | R | 69 | 1 | 4,903,789 |
| dbo.UserLoginLogs | R | 25 | 1 | 80,406,790 |
| dbo.UserDiscipline | R | 59 | 1 | 328,818 |
| dbo.Discipline_Actions / _Infraction / _NonClassLocations | R | 33 / 39 / 32 | 0 | 2,969 / 6,048 / 2,696 |
| dbo.ClassUploads / dbo.FileUploads | R | 54 / 45 | 1 / 7 | 69,328 / 11,948 |
| dbo.ConferenceSettings | R | 15 | 1 | 11,503 |
| dbo.MassCardRequests | R | 10 | 1 | 895 |
| dbo.SchoolBulletins | R | 29 | 1 | 18,974 |
| dbo.GPAs / dbo.GPAGroups | R | 34 / 26 | 0 | 901,763 / 377 |
| dbo.SkillGrades / dbo.SkillScaleValues | R | 30 / 41 | 0 / 1 | 88,591,408 / 21,761 |
| dbo.LearnerBehaviorGrades | R | 10 | 0 | 21,528,392 |
| dbo.LearnerBehaviors / ScaleValues / Values | R | 33 / 39 / 32 | 3 / 1 / 1 | 5,205 / 7,560 / 53,864 |
| dbo.GradeLevelTerraNovaScore | R | 11 | 0 | 54,836 |
| dbo.Immunizations | R | 21 | 0 | 75 |
| dbo.RankingDesignations / dbo.TermType | R | 3 / 1 | 0 | 3 / 7 |
| dbo.ScholarshipStudent / dbo.ScholarshipDonor | R | 5 / 1 | 14 / 11 | 31,657 / 442 |
| dbo.SchoolTypes / SchoolLocations / SchoolSponsorship / SchoolGender | R | 1 each | 2-3 | 3 / 5 / 4 / 3 |
| SMS.Families | R | 311 | 16 | 541,833 |
| SMS.FamilyUsers | R | 332 | 10 | 1,261,748 |
| SMS.FamilyRelationshipTypes | R | 102 | 3 | 18 |
| SMS.RelativeStudents | R | 61 | 2 | 9,910 |
| SMS.EmergencyContacts | R | 30 | 1 | 231,394 |
| SMS.Demographics | R | 121 | 27 | 740,754 |
| SMS.Sacrament | R | 86 | 18 | 371,640 |
| SMS.MedicalInformation | R | 21 | 1 | 66,614 |
| SMS.ImmunizationHistory (encrypted) | R | 14 | 2 | 1,203,609 |
| SMS.UserEmails / UserEmailTypes | R | 154 / 36 | 9 / 2 | 541,188 / 2 |
| SMS.UserPhones / UserPhoneTypes | R | 123 / 30 | 8 / 2 | 1,046,291 / 3 |
| SMS.StudentSecurity | R | 14 | 2 | 38,312 |
| SMS.MiscellaneousFieldNames | R | 22 | 3 | 686 |
| SMS.AcademicSupport / _Disabilities | R | 8 / 10 | 2 / 3 | 4,718 / 4,171 |
| SMS.UserDisableReasons / StateEntryTypes / ScholarshipPrograms | R | 20 / 10 / 2 | 5 / 1 / 1 | 33 / 5 / 10 |
| Admissions.Prospects | R | 81 | 9 | 182,944 |
| Admissions.ApplicationStatusTypes | R | 87 | 8 | 3,821 |
| Admissions.ProspectMilestones / Types | R | 19 / 15 | 3 / 2 | 63,932 / 2,608 |
| Admissions.ReEnrollmentMilestones / Types | R | 11 / 13 | 1 / 1 | 18,120 / 575 |
| Admissions.SchoolSettings | R | 57 | 2 | 588 |
| Alerts.Messages / Alerts.OrgInfo | R | 76 / 50 | 1 / 1 | 497,689 / 912 |
| LessonPlan.Comments | R | 8 | 1 | 28,419 |
| ReportCards.Settings / PrincipalComments | R | 53 / 12 | 1 / 0 | 848 / 369,043 |
| PD.DioceseSettings / FieldSettings / UserCertificationPeriods | R | 21 / 7 / 1 | 4 / 1 / 3 | 6 / 4 / 7 |

Views read (school-system views, no own rows): dbo.Organization (Organization_BASE 19,626; 947 other refs), dbo.Users
(936), dbo.UsersSimple (1,189), dbo.UsersExtended, Billing.BillingUsers(Simple), dbo.StudentsAndProspects, dbo.Classes
(Classes_BASE 3,387,493; 853), dbo.Courses (Courses_Full 372,828; 534), dbo.Terms (Terms_BASE 32,990; 608),
dbo.SchoolYears, dbo.Years, dbo.ClassRegistrations, dbo.ClassAttendanceRegistrations (also ClassFirstAttendanceDates
8,545,558), dbo.ClassAttendanceRecords, dbo.AttendanceHistory (AttendanceHistory_BASE 21,302,794), dbo.TermGrades
(TermGrades_BASE 48,607,360), dbo.StudentHomerooms, dbo.DaysOff (SchoolOffDays 859,956), dbo.ParishList (ParishList_BASE
5,577 + **Diocese.ParishList** 18,535), dbo.PublicSchools, dbo.PublicSchoolDistricts, dbo.StateList, dbo.Tasks,
dbo.SchoolLunchItems, dbo.ClassCapacityByGradeLevel, dbo.CourseGroups, dbo.Skills, dbo.SkillGroups,
dbo.StaffAttendanceStatus, Diocese.Courses, Groups.Groups, Groups.Members, LessonPlan.LessonPlansGeneral, PD.Categories,
PD.SubCategories, PD.Times, SMS.FamilyDads, SMS.FamilyMoms, SMS.FamilyStudents, SMS.ProfessionalDevelopmentEvents,
SMS.StateExitCodes, Viper.Logins.

Conclusion: apart from the report configuration (`Diocese.AdHocReports`, `Diocese/DioceseNew.Reports`,
`Diocese.ReportCategories`, school groups) and two small diocese snapshot tables (`dbo.SchoolCensusDayRegistration`,
`dbo.TerraNovaIDs`), every table is owned by the school system (tens to hundreds of other referencing procedures).

### Procedures and functions

| Object | R/W | Used by |
|---|---|---|
| DioceseNew.report_getReportListPage | R | Report list |
| Diocese.reports_getAdHocPage | R | Ad Hoc page |
| Diocese.reports_getAdHocStudentResultsPage / ParentResultsPage / SchoolStaffResultsPage / SchoolResultsPage | R | Ad Hoc run |
| Diocese.reports_insertUpdateAdHocReport | W (Diocese.AdHocReports I/U) | Ad Hoc save |
| Diocese.reports_deleteAdHocReport | W (Diocese.AdHocReports U) | Ad Hoc delete |
| Diocese.getAdHocColumns / getAdHocCategories (TVF) | R | Ad Hoc |
| Diocese.report_getGenericReportData | R | [page] for most reports |
| Diocese.report_getGenericReportPage | R | NCEA page (also unused StudentStatistics/StaffInfo repo methods) |
| Diocese.getSchools (TVF), Diocese.SchoolListXMLReport / SchoolListXMLwithCity / SchoolListXML (FN), Diocese.getCustomerSchoolList (P) | R | scoping |
| Diocese.report_getStudentBusInformation, report_getSchoolFilterAjaxPage | R | Bus info, filters |
| Diocese.report_getEnrollmentByGradeAndGender | R (dynamic SQL) | Enrollment by grade/gender, Religious Ed |
| Diocese.report_getFeatureUsageExportData | R | Feature usage |
| DioceseNew.report_getMissingAttendanceData -> Diocese.report_getMissingAttendanceData | R | Missing attendance |
| Diocese.report_getNonReportCardStudentCountExportData | R | Non report card |
| Diocese.report_getSchoolArchiveData -> Reports.getSchoolArchiveData (+ dbo.System_getMedicalKey) | R | School archive |
| Diocese.report_getAttendanceReportAjaxPage | R | School attendance |
| Diocese.report_getSchoolGradeLevelEnrollment | R (dynamic SQL) | Enrollment by grade |
| Diocese.report_getParishGradeLevelEnrollment | R (dynamic SQL) | Enrollment by parish |
| Diocese.report_getEnrollmentTrendReportAjaxPage | R | Trend |
| Diocese.report_getStudentRetentionSummary | R | Retention |
| Diocese.report_getStudentInfo | R | Nutritional export |
| Diocese.report_getStudentData | **missing** | Brooklyn diocese student export |
| Diocese.reports_getSchoolProspectCountPage | R | Prospect counts |
| Diocese.Report_getEnrollmentNextYearAjaxPage / Report_getEnrollmentNextYearGradeSummaryAjaxPage | R | Next year |
| Diocese.report_getProspectContactExportData | R | Prospect contact |
| Diocese.report_getBrooklynSchoolSummary / report_getBrooklynEnrollmentSummary | R | Brooklyn |
| Diocese.report_getStudentCStarGrades / report_getStudentFreeReducedMeal / report_getStudentContactExportData / report_getSchoolsTopZip | R | Student statistics |
| Diocese.report_getProfileSummary -> 7 report_getProfileSummary* sub-procedures | R | Profile export |
| Diocese.report_getProfessionalStaffReportAjaxPage / Report_getClassesAndTeachersAjaxPage / general_getStaffListPage / report_getStaffPDReportPage / report_getVirtusReportAjaxPage | R | Staff |
| Diocese.report_getStaffPDReportData | R | not called (repo method unused) |
| Diocese.report_getHealthyHighFiveExportData / report_getNYSRegentsExportPage / reports_getNYSEntryExitData / reports_getNYSStudentLiteData / report_getSchoolDaysPage | R | Education standards |
| Diocese.report_getNYSRegentsExportData | R | never reached (controller bug) |
| Diocese.reports_updateSchoolDaysApprovalStatus | W (dbo.SchoolDaysApprovals D/I) | School days save |
| DioceseNew.report_getTerraNovaUserExportData (Diocese. version unused) | R | Terra Nova |
| Diocese.report_getDioceseUserIDVerificationData | R | Financial info (both) |
| Diocese.SP_report_getNCEAExportData_2020 / Diocese.report_getNCEAExportData | R/W (dbo.NCEAProfile I) | NCEA export |
| Helper functions | R | dbo.StringSplit, dbo.PopStrings (P), dbo.ExplodeDates (IF), dbo.FormatPhone, dbo.FormatDateTime, dbo.FamilyMom, dbo.FamilyDad, dbo.ConvertBitToYesNo, dbo.getAlphaCharsOnly, dbo.System_getCurrentSchoolYearID, dbo.System_getCurrentCoreTerm, dbo.System_getCurrentTerm, dbo.System_getSchoolYearID, dbo.term_getCurrentTerm (P), Diocese.GradeLevelName, Diocese.GradeLevelDisplay, Groups.getGroupMembers(WithProspects)(ForDioceseSchoolGroup), dbo.getStudentSchoolAttendance(ForDioceseSchoolGroupCurrentYear), SMS.family_hasActiveStudents |

**Write features of the area**: Ad Hoc save and delete (`Diocese.AdHocReports`, diocese-owned), School Days approval
(`dbo.SchoolDaysApprovals`, school-year keyed), and the NCEA export's hidden insert of missing `dbo.NCEAProfile` rows
(copies last year's profile, else an empty row; effective in the pre-2019 procedure, effectively a no-op in the 2020
procedure because it INNER JOINs existing profiles first). The NCEA export also writes and deletes a temporary copy of the
template under `wwwroot/Attachments/NCEA`.

## Performance notes

- **No paging anywhere**: every report returns the full population to the web server (Ad Hoc for a whole school group,
  archive for a whole school, next-year lists, profile exports). DataTables pages in the browser only.
- **Ad Hoc procedures** always compute every column (including per-student `FOR XML PATH` string aggregations for
  re-enrollment and prospect milestones, regardless of the selected columns) into table variables without indexes or
  statistics; attendance columns call `getStudentSchoolAttendance*` over `AttendanceHistory_BASE` (21.3M rows) and
  `ClassRegistrations_BASE` (58.6M).
- **Feature Usage**: 25 correlated UPDATE subqueries per school against `UserLoginLogs` (80.4M), `BillingTransactions`
  (24.2M), `ClassLunchRecords` (4.9M), `Alerts.Messages` (0.5M) etc.; `dbo.System_getCurrentSchoolYearID/Term` scalar UDFs
  per row.
- **School Archive**: 23 result sets for one school including `SkillGrades` (88.6M), `TermGrades` (48.6M),
  `LearnerBehaviorGrades` (21.5M) scans, per-row `DecryptByPassPhrase`, all materialised in a ClosedXML workbook in
  memory (no streaming).
- **Missing Attendance**: `ExplodeDates` cross join of every weekday x every homeroom class; the `DioceseNew` wrapper
  computes the date grid and then, for "all schools", calls the `Diocese` version that computes it again. Joins on
  `t.SchoolYearID = dbo.System_getCurrentSchoolYearID(o.OrganizationID)` (non-SARGable scalar UDF).
- **School Days**: WHILE loop per school (RBAR) inserting exploded dates, `WITH RECOMPILE`.
- **NYS Student Lite**: `DecryptByPassPhrase(...) = 19` in a WHERE over `SMS.ImmunizationHistory` (1.2M) cannot use an
  index.
- **Enrollment pivots**: dynamic `EXEC(@SQL)` PIVOTs over temp tables (plan per run); `Diocese.GradeLevelName` scalar UDF
  per row; `report_getEnrollmentByGradeAndGender` builds a `#staging` table it never uses. Enrollment Trend repeats the
  term/registration logic for 16 dates.
- Non-SARGable predicates are common: `YEAR(sy.StartDate) = @Year`, `ISNULL(...)`, `OR @Param = -1` catch-all filters,
  scalar UDFs (`FamilyMom/FamilyDad`, `FormatPhone`) per row.
- C# side: HTML tables for next-year and parish reports built with `string +=` in nested loops (quadratic); GemBox
  cell-by-cell writes; NCEA sums 150 columns x rows by reading cells back; `async: false` AJAX calls freeze the browser.
- `Cache-Control: public, max-age=5` is set on every response (Startup), including report data and exports.

## Defects and security notes

Security
1. **Cross-diocese data access (IDOR)**: the procedures marked NONE use the school/group ID from the request without
   checking the session diocese, `ShareDataWithDiocese` or school-group membership: Ad Hoc student/parent/staff
   (`@DioceseID` computed and never used; full student PII incl. medical exam dates, meal status, emergency contacts,
   Virtus data), Bus Information, C* Grades, Free/Reduced Meals, Retention Summary, Nutritional export, Next-year detail
   and summary, school/staff filter AJAX. Any user (and, because no server session check exists, likely an anonymous
   caller with a guessed `O<id>`) can read another diocese's school data. Must be verify-tested before go-live of the
   replacement and fixed by scoping every query to the caller's diocese and allowed schools.
2. **No authorization**: only `AdHocReportsAdd` checks a right; Ad Hoc run/save/delete, all standard reports, the School
   Days approval write and the exports check nothing. Permissions 5015/5022 are unused.
3. **Ad Hoc ownership**: `reports_insertUpdateAdHocReport` updates and `reports_deleteAdHocReport` deletes any report of
   the diocese by ID; the creator is not checked, so a user can overwrite or delete a colleague's private report.
4. **CSRF**: no antiforgery tokens; `UpdateSchoolDaysStatus` changes data with a GET; Ad Hoc save/delete are POSTs
   without token.
5. **Stored XSS**: `@Html.Raw` on report descriptions (Ad Hoc descriptions are user input) and on Ad Hoc `AsRaw` columns
   (relatives, emergency contacts, milestones, parent's students: names typed by families/schools); next-year and parish
   HTML tables concatenate unencoded values in C#; DataTables rows added from JSON without encoding.
6. **External report server**: 8 reports open `http://reportv2.*` WebForms pages (plain HTTP) with `DioceseID`,
   `siteloginid`/`userID` and school IDs in the query string; any authorization there relies on those IDs.
7. School Archive and NYS Lite decrypt immunization data with the shared medical passphrase; the archive exports a whole
   school (students, staff, grades, discipline, immunizations) with no right check and no audit.
8. Ad Hoc procedures send every PII column to the web server even when not selected; filtering happens only at
   rendering.
9. CSV exports are joined with "," without quoting or formula escaping (broken files, CSV injection).

Functional defects
10. **Probable Ad Hoc filter failure (verify at runtime)**: the controller sends blank optional filters (`groups`,
    `religions`, `section`, ...) as `""`, the DB engine turns them into NULL, and the procedures (ANSI_NULLS ON) test
    `OR @Groups = ''` / `OR @Religions = ''` / `OR @Section = ''`, which are never true for NULL. A student run without a
    group, religion and section would then return no rows (same pattern in the parent and staff procedures).
11. Report 41 URL typo `/nutritional-development-dervice` (404).
12. `/brooklyn-diocese-student-data` has no view; its export calls the missing `Diocese.report_getStudentData`.
13. `EnrollmentTrendAdd` and `ProfessionalStaffData` return views that do not exist (empty/unnamed files).
14. NYS Regents export calls the Healthy High Five method and adds `DioCourseID` twice: always fails, returns an empty
    file; the Regents course list is hard-coded to diocese 24.
15. Financial "Prospect Export" exports the diocese-ID duplicate check (round 1) instead of prospects.
16. Feature Usage default month = 6 gives a cutoff 6 months in the future (`DATEADD(m, +6, now)`), so all "since cutoff"
    counts are zero unless the user types a negative number.
17. Ad Hoc save: the JS writes the whole redirected HTML page into the hidden `reportID` (`response.trim()`), so a second
    save in the same page fails; `Convert.ToInt16` on report IDs overflows above 32,767; `Type=view` needs the Create
    right (users with only View Ad Hoc cannot open shared reports).
18. Retention: `'Year or Les'` typo empties the withdrawal-comments block; the Razor percentages use integer division.
19. Healthy High Five: "Fathers Cell #" outputs the father's home phone (`DHP` instead of `DMP`).
20. Top 5 ZIPs groups by the full ZIP but displays 5 characters (ZIP+4 values split into duplicate rows); the year is the
    latest year over all schools, so schools without that year drop out.
21. Attendance and Virtus divide by zero when no attendance/people exist (SQL error, empty page).
22. Religious Ed form posts to `SchoolInfo/EnrollmentbyGradeandGender` (renders the Catholic-school page title/view).
23. NYS Entry/Exit file is named `_nys_student_lite_`; Terra Nova xlsx is saved as `.xls`.
24. `StaffProfDevPDF` redirects to `StaffProfessionalDevelopment.apsx` (typo); `professional-staff.js`,
    `enrollment-by-grade.js` and `school-days.js` `runReport` call dead `/services/reports/...` URLs.
25. School Classes and Teachers drops teachers without a type-2 e-mail (INNER JOIN).
26. NCEA 2020 template path is Windows-specific (`\\Attachments\\NCEA\\`), written into the web root.
27. Accidental public actions (`ExportToExcelWithDataType`, `AssignvaluetoExcel`, `AssignFormaula`) and test leftovers
    (`runReport` x2, one with a hard-coded 9/16/2019 date).

## Open questions

1. Which of the 41 standard reports are still used per diocese (usage data, especially the Brooklyn and Philadelphia
   specific ones and the two disabled Brooklyn summaries)? Can diocese-specific layouts (Terra Nova, NYS, Philadelphia,
   PA ADM, Nutritional) be dropped or parameterised?
2. Reports over school data: should Catholic Connect read the school system's tables directly (as today), call a school
   system API, or receive a reporting extract? Who owns enrollment/attendance definitions ("enrolled on target date")?
3. The 8 external `reportv2` reports (NCEA Summary, Philadelphia x3, PA ADM, Brooklyn Prospect Management, Staff PD
   history, School Days calendar): rebuild, keep linking, or retire? Is that server still in service?
4. Ad Hoc: keep the fixed column catalogue per type, or redesign? Must the 64 live saved definitions (XML) be migrated?
   Does the legacy Ad Hoc run return rows at all without optional filters (defect 10)?
   Should "shared" reports require only View Ad Hoc?
5. Should non-sharing schools (`ShareDataWithDiocese = 0`) ever appear (G- reports) and should school-group membership
   always restrict (D reports ignore it)?
6. Should the School Days approval stay a diocese write into a school-owned table, and the NCEA export keep creating
   `dbo.NCEAProfile` rows?
7. Which rights should gate the reports (5015 Catholic School Reports, 5022 Religious Ed Reports, 5035/5036 Ad Hoc), and
   should the School Archive (full school dump with decrypted medical data) be restricted further and audited?
8. Is the "Feature Usage" export (OptionC vendor metrics: contact person, Parent Alert sales, logins) meant for diocese
   users at all?
