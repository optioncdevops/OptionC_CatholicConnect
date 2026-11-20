# Inventory H: School Reports (ReportsController)

This is a read-only analysis of `ReportsController` in the legacy OptionC Diocese API (`D:\Project\OptionC_React_SRC`) and of the Reports module of the legacy React app (`FrontEnd/diocese/src/modules/reports`). It covers 45 endpoints. `GetReligiousEdEnrollmentByGradeGenderData` is out of scope because the owner dropped Religious Ed.

- **Paths:** every path is relative to the legacy root.
- **Procedure texts:** none of the 45 procedures exists as a `.sql` file in the legacy repo (only 5 unrelated scripts under `Scripts/`). Their texts were read from the dev copy `optionccom` with `OBJECT_DEFINITION`, SELECT only.
- **Sizes:** row counts come from SELECT COUNT queries on the same copy.
- **Common behaviour:** see [C_catholic_schools.md, "Common behaviour"](C_catholic_schools.md#common-behaviour-applies-to-all-six-endpoints) (route template, envelope, XML-to-JSON rules, HTTP 204 with an empty body). This file lists only the differences.

## Source files

| Short name | Path |
|---|---|
| Controller | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Reports/ReportsController.cs` |
| Service | `BackEnd/OptionCService/OptionC.DioceseService/Service/Reports/ReportsService.cs` |
| Repository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Reports/ReportsRepository.cs` |
| StroredProc | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/StroredProc.cs:163-210` (class `Reports`) |
| SQLParams | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/SQLParams.cs:186-233` (`DBParameterName.Reports`) |
| Ad hoc models | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Output/AdHocReportModels.cs` (`AdHocColumnMeta` :8, `SaveAdHocReportRequest` :93-129, `GetAdHocStaffResultsPageQueryDto` :134, `GetAdHocParentResultsPageQueryDto` :170, `GetAdHocSchoolResultsPageQueryDto` :216) |
| Tabular reader | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Helpers/ReportTabularExportReader.cs`. Duplicate column names get the suffix `_2`, `_3`; a blank name becomes `ColumnN` (:17-43) |
| Excel builders | `BackEnd/OptionCService/OptionC.DioceseService/Utilities/ReportExcelExportBuilder.cs`, `.../Utilities/NceaExportExcelBuilder.cs` |
| Constants | `.../OptionC.DioceseInfrastructure/Constants/SchoolArchiveSheetNames.cs` (23 sheets), `.../Constants/TerraNovaUserExportColumns.cs` |
| Action names | `BackEnd/OptionC.Common/APIActionName.cs:2862-2911` (`API_Diocese.Reports`) |
| Current user | `BackEnd/OptionCMicroservice/OptionC.Base/Middlewares/ClientInfoMiddleware.cs:16-230`, `BackEnd/OptionCService/OptionC.CommonService/Service/CurrentUserService.cs` |
| React | `FrontEnd/diocese/src/modules/reports/` (routes `routes/index.tsx:41-193`, service `services/reportsService.ts`, parsers `utils/reportParsers.ts`) |

## Differences from the common behaviour of inventory C

1. **Diocese and site login come from the token, not from the query string.**
   - The controller reads `currentUserService.DioceseID` and `SiteLoginId` (`ReportsController.cs:10-12`). No action has a `dioceseId` or `siteLoginId` parameter, so the uncommitted `TokenScopeMiddleware` has nothing to rewrite here.
   - `ClientInfoMiddleware` fills both values from the `DioceseID` and `SiteLoginID` claims (`ClientInfoMiddleware.cs:65-72, 201-204`). When `SiteLoginID` is missing, `SiteLoginId` falls back to the user id.
   - An anonymous request (possible at HEAD, where every policy is disabled) gets `0` for both and every action answers 400.
   - **Gap:** several actions do not pass the diocese to their procedure at all (`GetStaffListPage`, `GetEnrollmentNextYear*`, `UpdateSchoolDaysApprovalStatus`, `DeleteAdHocReport`, and the ad hoc results repository methods). Restriction then depends on the procedure only; see the security column.
2. **Not every `resultData` is XML-to-JSON.** Five payload kinds exist:
   - **XML:** procedure `FOR XML` output, converted as in inventory C (property names verbatim, every leaf a string, one item is an object and not an array). The difference is `TryAssignResult` (`ReportsService.cs:1984-2001`): when the XML is blank, the repository returns `null` (`ReportsRepository.cs:662-667`), which gives `statusCode` 204 (HTTP 204, empty body), not `resultData: []` or `null`.
   - **Tabular** (`BuildTabularJsonPayload`, `ReportsService.cs:1916-1941`):
     - Shape: `{ "columns": [ "<column name>", ... ], "rows": [ { "<column name>": "<string>" } ] }`.
     - The keys `columns` and `rows` are camelCase. The row keys are the SQL column aliases **verbatim**, spaces included (`DictionaryKeyPolicy` is not set).
     - Every value is a string: `NULL` becomes `""`, a `DateTime` becomes `"MM/dd/yyyy HH:mm:ss"`, a `bool` becomes `"Yes"`/`"No"` (`FormatCellValue` :1961-1976).
     - An empty result gives `columns: []` or the real columns with `rows: []`, status 200 (never 204).
   - **Multi-table** (`BuildMultiTableJsonPayload` :1948): `{ "tables": [ <tabular>, <tabular> ] }`.
   - **Text file** (`BuildTextExportPayload` :1797, `BuildTabularTextExportPayload` :1822):
     - Shape: `{ "fileName": "{dioceseId}_{prefix}_{UtcTicks}.txt", "content": "<lines>" }`.
     - Values are joined with `,`, with **no quoting or escaping**.
     - The "Tabular" variant writes a header line; the dynamic variant does not.
   - **Excel file** (`BuildExcelExportPayload` :1852, `...WithSectionHeaders` :1867, `BuildMultiSheetExcelPayload` :1891):
     - Shape: `{ "fileName": "{dioceseId}_{prefix}_{UtcTicks}.xlsx", "contentBase64": "<base64>", "mimeType": "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" }`.
     - The archive is named `{schoolId}_archive_{ticks}.xlsx`.
     - **Every file is returned base64 inside the JSON envelope.** No endpoint returns a `FileResult`.
   - **Ad hoc results:** `{ "columns": [ { "name", "databaseName", "asRaw" } ], "rows": [ { "<DatabaseName>": <raw value> } ] }`. Row values keep their SQL type: numbers stay numbers, datetimes are ISO strings, `NULL` becomes `null` (`ReportsService.cs:1486-1504`).
3. **Paging:** no endpoint is paged, sorted or searched on the server. Every result and every file is built whole in memory; the sizes are given per family.
4. **Errors:**
   - **Procedures with `TRY/CATCH`:** errors are re-raised with `RAISERROR` as an XML string.
   - **Procedures without `TRY/CATCH`** (`report_getVirtusReportAjaxPage`, `report_getAttendanceReportAjaxPage`, `report_getSchoolFilterAjaxPage`): errors propagate raw.
   - **Service response:** every exception becomes 500 with `ErrorMessages.InternalServerError`. Bad dates and non-numeric lists (`CONVERT(INT, ...)`) also end in 500.

---

## Endpoint table

Every route is `api/v1/Reports/{Action}`. In the columns below, C = `ReportsController.cs` line, S = `ReportsService.cs` line, P = `StroredProc.cs` line.

- **Binding:** all parameters are `[FromQuery]`, except `SaveAdHocReport`, which takes `[FromBody]`.
- **School scope** comes from `Diocese.getSchools(@DioceseID, @SiteLoginID, @OnlyOptionCSMS, @OrganizationTypeID)`. That function returns the diocese's schools (`DioID = @DioceseID`, `IsDioceseSchool = 1`), narrowed to the login's school groups when the login is a group member (see inventory C §1 d).
- **"share"** means the procedure also requires `ShareDataWithDiocese = 1`.

| # | Verb, Action (C / S / P) | Parameters (query, C# type) | Returns | Procedure | Diocese restriction |
|---|---|---|---|---|---|
| 1 | GET `GetReportListPage` (23 / 20 / 165) | `categoryId` int = -1 | XML `ListPage` | `[DioceseNew].[report_getReportListPage]` (`@UserID` = siteLoginId, `@CategoryID`, `@DioceseID`, `@StateFilter` = NULL) | Restricted: `Reports.DioceseID IS NULL OR = @DioceseID`; ad hoc rows also need `VisibleTo = 2` or the creator |
| 2 | GET `GetGenericReportPage` (34 / 57 / 166) | none | XML `GenericReportPage` | `Diocese.report_getGenericReportPage` | Restricted (`getSchools`, groups `DioceseID = @DioceseID`) |
| 3 | GET `GetNysRegentsReportPage` (45 / 92 / 167) | none | XML `NYSRegentsReportPage` | `Diocese.report_getNYSRegentsExportPage` | Schools restricted. **Courses are hard-coded to `DioID = 24` for every diocese** |
| 4 | GET `ExportNysRegentsExamData` (59 / 130 / 168) | `schoolId` int, `courseId` int, `reportDate` string (MM/dd/yyyy) | Text file `nys_regents` | `Diocese.report_getNYSRegentsExportData` | **NOT restricted**: `@DioceseID` and `@SiteLoginID` are unused; any `@OrganizationID` |
| 5 | GET `ExportHealthyHighFiveData` (71 / 162 / 169) | `schoolId` int (-1 = all) | Text file `healthy_high_five` (header row) | `Diocese.report_getHealthyHighFiveExportData` | Restricted (`getSchools(..,1,1)`), no share check |
| 6 | GET `ExportNysStudentLiteData` (85 / 196 / 170) | `schoolId` int, `year` int, `grades` string (CSV of GradeLevelID) | Text file `nys_student_lite` | `Diocese.reports_getNYSStudentLiteData` (`@TargetYear`, `@GradeLevels`) | Restricted indirectly: `@SchoolYearID` comes only from `getSchools` + share, so a foreign school gives no rows. Medical data is still decrypted for it first |
| 7 | GET `ExportNysStudentEntryExitData` (99 / 230 / 171) | same as 6 | Text file, **also named `nys_student_lite`** | `[Diocese].[reports_getNYSEntryExitData]` | Restricted indirectly (same as 6) |
| 8 | GET `ExportTerraNovaUserData` (110 / 261 / 172) | none | Excel, sheet `Data`, fixed headers `TerraNovaUserExportColumns` | `[DioceseNew].[report_getTerraNovaUserExportData]` | Restricted (`o.DioID = @DioceseID` + share). **Hard-coded:** org 8191 included without sharing; orgs 8446, 8206, 8138, 8309 excluded for 119; rows only for dioceses 24 and 119. No school-group restriction |
| 9 | GET `GetProfessionalStaffReportData` (120 / 293 / 173) | `schoolId` int (-1 = all) | Tabular | `Diocese.report_getProfessionalStaffReportAjaxPage` | Restricted (`getSchools`), no share check |
| 10 | GET `GetSafeguardingVirtusReportData` (130 / 325 / 174) | `schoolId` int = -1 | XML `VirtusReportAjaxPage` | `Diocese.report_getVirtusReportAjaxPage` | Restricted (`getSchools`), no share check |
| 11 | GET `GetSchoolClassesAndTeachersData` (140 / 361 / 175) | `schoolId` int = -1 | Tabular | `[Diocese].[Report_getClassesAndTeachersAjaxPage]` (via `Diocese.getCustomerSchoolList`) | Restricted (`DioID = @DioceseID` + share + customer). No school-group restriction |
| 12 | GET `ExportSchoolArchiveData` (150 / 392 / 176) | `schoolId` int | Excel, 23 sheets | `[Diocese].[report_getSchoolArchiveData]`, which runs `Reports.getSchoolArchiveData` | Restricted: `RAISERROR 'School was not found in this Diocese'` unless `o.DioId = @DioceseID`. **No share check, no school-group check**; the whole school is exported, including decrypted immunizations |
| 13 | GET `GetSchoolAttendanceReportData` (160 / 426 / 177) | `schoolId` int (-1 = all, not validated), `startDate` string, `endDate` string | XML `AttendanceReportAjaxPage` | `[Diocese].[report_getAttendanceReportAjaxPage]` | Restricted (`getSchools`), no share check |
| 14 | GET `GetEnrollmentByGradeGenderData` (180 / 494 / 178) | `targetDate` string (required) | Multi-table (2) | `Diocese.report_getEnrollmentByGradeAndGender` (`@OrganizationTypeID = 1`) | Restricted + share |
| 15 | GET `GetTop5ZipCodesReportData` (190 / 525 / 187) | none | Tabular | `Diocese.report_getSchoolsTopZip` | Restricted + share |
| 16 | GET `GetSchoolProspectCountsReportData` (200 / 556 / 188) | none | Tabular | `Diocese.reports_getSchoolProspectCountPage` | Restricted + share |
| 17 | GET `GetSchoolFilterAjaxPage` (210 / 588 / 189) | `schoolId` int > 0 | XML `SchoolFiltersAjaxPage` | `[Diocese].[report_getSchoolFilterAjaxPage]` | **NOT restricted**: only `@OrganizationID` is used (exposes term names and grade levels of any organization) |
| 18 | GET `GetBusInformationReportData` (220 / 626 / 190) | `schoolId` int > 0, `transportationType` int, `gradeLevelList` string | Tabular | `Diocese.report_getStudentBusInformation` | **NOT restricted**: `@DioceseID` unused; any school's students, home addresses, DOB, phones |
| 19 | GET `GetCStarGradesReportData` (230 / 662 / 191) | `schoolId` int > 0, `termId` int > 0, `gradeLevelList` string, `minGrade` decimal, `maxGrade` decimal | Tabular | `Diocese.report_getStudentCStarGrades` | **NOT restricted**: `@DioceseID` unused; `termId` is not checked against the school either |
| 20 | GET `ExportNceaData` (237 / 696 / 192-193) | `schoolYear` int, `gradeLevels` string, `yearName` string? | Excel. For `schoolYear > 2018`: `NceaExportExcelBuilder.BuildModernWorkbook`; otherwise sheet `NCEA` | `[Diocese].[report_getNCEAExportData]`, or `[Diocese].[SP_report_getNCEAExportData_2020]` when `schoolYear > 2018` | Restricted (`o.DioID = @DioceseID` + share) |
| 21 | GET `ExportFeatureUsageData` (249 / 745 / 194) | `monthCount` int > 0 | Excel, `Sheet1` | `[Diocese].[report_getFeatureUsageExportData]` | Restricted (`getSchools` + `DioID`) |
| 22 | GET `GetFreeOrReducedMealsReportData` (259 / 779 / 195) | `schoolId` int > 0, `mealType` int 0-2, `gradeLevelList` string | Tabular | `Diocese.report_getStudentFreeReducedMeal` (`@OrganizationID` sent as a **string**, `@Mode`) | **NOT restricted**: `@DioceseID` unused; any school's meal-eligibility list |
| 23 | GET `GetMissingAttendanceReportData` (269 / 811 / 196) | `schoolId` int > 0 | Tabular | `[DioceseNew].[report_getMissingAttendanceData]` | Restricted + share (the `-1` branch is unreachable because the service requires > 0) |
| 24 | GET `GetSchoolEnrollmentByGradeData` (279 / 980 / 179) | `schoolId` int (-1 = all), `targetDate` string | Tabular (dynamic pivot) | `Diocese.report_getSchoolGradeLevelEnrollment` | Restricted + share |
| 25 | GET `GetSchoolEnrollmentTrendData` (289 / 1013 / 180) | `schoolId` int (-1 = all), `targetDate` string | XML `EnrollmentTrendReportAjaxPage` | `[Diocese].[report_getEnrollmentTrendReportAjaxPage]` | Restricted + share |
| 26 | GET `GetSchoolEnrollmentByParishAndGradeData` (299 / 1050 / 181) | `schoolId` int (-1 = all), `targetDate` string | Tabular (dynamic pivot) | `[Diocese].[report_getParishGradeLevelEnrollment]` | Restricted + share |
| 27 | GET `ExportNonReportCardCourseData` (309 / 1120 / 182) | `schoolId` int (-1 = all), `year` int | Excel, `Sheet1` | `Diocese.report_getNonReportCardStudentCountExportData` | Restricted (`getSchools`), no share check |
| 28 | GET `GetNonReportCardCourseReportData` (319 / 1153 / 182) | same as 27 | Tabular | same as 27 | same as 27 |
| 29 | GET `GetStudentRetentionSummaryData` (329 / 1083 / 202) | `schoolId` int > 0, `targetYearStart` int > 0 | XML `StudentRetentionSummaryAjaxPage` | `[Diocese].[report_getStudentRetentionSummary]` | **NOT restricted**: `@DioceseID` unused; any school's students with withdrawal reasons |
| 30 | GET `ExportProspectContactData` (339 / 1185 / 185) | `schoolId` int (-1 = all) | Excel, `Sheet1` | `[Diocese].[report_getProspectContactExportData]` | Restricted + share |
| 31 | GET `ExportStudentContactData` (349 / 1218 / 186) | `schoolId` int (-1 = all), `gradeLevelList` string | Excel, `Sheet1` | `Diocese.report_getStudentContactExportData` | Restricted + share |
| 32 | GET `GetSchoolDaysReportPage` (359 / 1249 / 183) | none | XML `SchoolDaysReportPage` | `Diocese.report_getSchoolDaysPage` | Restricted (`getSchools`), no share check |
| 33 | GET `ExportStudentProfileData` (368 / 839 / 197) | `schoolId` int > 0, `profileType` string, `studentType` string, `disabledType` string | Excel with section header rows, `Sheet1`, `profile_{type}` | `Diocese.report_getProfileSummary` (then a sub-procedure per type) | Restricted + share (`#Users` from `getSchools`) |
| 34 | GET `GetStaffListPage` (380 / 1284 / 198) | `schoolId` int > 0 | XML `StaffListPage` | `Diocese.general_getStaffListPage` (`@SiteLoginID`, `@OrganizationID`; **no diocese passed**) | **NOT restricted**: staff names and ids of any organization |
| 35 | GET `GetStaffProfessionalDevelopmentReportData` (394 / 1322 / 199) | `schoolId` int > 0, `startDate` string, `staffIds` string (CSV, `-1` = all) | Tabular (second result set) | `Diocese.report_getStaffPDReportData` (`@StartDate`, `@UserList`) | Restricted + share (`@OrganizationID IN getSchools(..,0,1)`). **Not called by React** |
| 36 | GET `GetEnrollmentNextYearReportData` (406 / 1353 / 200) | `orgOrGroupId` string (`O{id}` or `G{id}`) | Tabular | `[Diocese].[Report_getEnrollmentNextYearAjaxPage]` (`@SiteLoginID`, `@OrgOrGroupID`; **no diocese passed**) | **NOT restricted**: `@DioceseID` is computed from the login and never used; any `O{orgId}` and any `G{schoolGroupId}` |
| 37 | GET `GetEnrollmentNextYearGradeSummaryReportData` (418 / 1384 / 201) | `orgOrGroupId` string | Tabular | `[Diocese].[Report_getEnrollmentNextYearGradeSummaryAjaxPage]` | **NOT restricted** (same as 36) |
| 38 | GET `GetAdHocPage` (430 / 1412 / 203) | `reportId` int = 0, `type` string = `"1"` (`1` student, `2` parent, `3` staff, `4` school, or `view`) | XML `AdHocPage` | `Diocese.reports_getAdHocPage` | Restricted: the report must have `DioceseID = @DioceseID` and `Deleted = 0`, and the caller must be the creator or `VisibleTo = 2`; otherwise a stub is returned. School list via `getSchools` + share |
| 39 | GET `GetAdHocStudentResultsPage` (440 / 1444 / 204) | `orgOrGroupId`, `groups`?, `religions`?, `gender`, `section`?, `studentTypes`, `active`, `youngestOldest`, `columnList` (all strings) | Ad hoc results | `Diocese.reports_getAdHocStudentResultsPage` (`@UserID` = siteLoginId; **no diocese passed**) | **NOT restricted**: any `O{orgId}` or `G{schoolGroupId}`; no share check |
| 40 | GET `GetAdHocStaffResultsPage` (450 / 1519 / 205) | DTO: `OrgOrGroupId`, `Type`, `Teaches`, `ReligiousStatus`, `Active`, `ColumnList` | Ad hoc results | `Diocese.reports_getAdHocSchoolStaffResultsPage` | **NOT restricted** (same as 39) |
| 41 | GET `GetAdHocParentResultsPage` (460 / 1577 / 206) | DTO: `OrgOrGroupId`, `Groups`, `Religions`, `Gender`, `Active`, `Relationship`, `Virtus`, `ColumnList` | Ad hoc results | `Diocese.reports_getAdHocParentResultsPage` | **NOT restricted** (same as 39) |
| 42 | GET `GetAdHocSchoolResultsPage` (470 / 1635 / 207) | DTO: `SchoolType`, `CustomerFilter`, `ColumnList` | Ad hoc results | `Diocese.reports_getAdHocSchoolResultsPage` (`@UserID`, `@OrganizationType`, `@CustomersOnly`) | Restricted: `getSchools(@DioceseID, @UserID, ..)` with the diocese **read from the login** (`Diocese.Users.DioID`), not from the token |
| 43 | POST `UpdateSchoolDaysApprovalStatus` (491 / 1699 / 184) | `schoolId` int > 0, `statusId` int, `reason` string? (query, no body) | `{ "success": true }` (camelCase) | `[Diocese].[reports_updateSchoolDaysApprovalStatus]` (`@SchoolDaysApprovalStatusID` as Int16 into `TINYINT`, `@Reason VARCHAR(50)`; **no diocese passed**) | **NOT restricted**: approves or rejects the current school year of any organization |
| 44 | POST `SaveAdHocReport` (506 / 1727 / 208) | body `SaveAdHocReportRequest` | number: new or updated id, `0` when the login's diocese differs | `Diocese.reports_insertUpdateAdHocReport` | Insert restricted (the login's diocese must equal the token diocese). **Update** is restricted to the diocese but **not to the creator**, and ignores `VisibleTo` |
| 45 | DELETE `DeleteAdHocReport` (525 / 1762 / 209) | `adHocReportId` int > 0 | number, always `0` (the procedure selects nothing) | `Diocese.reports_deleteAdHocReport` (`@UserID`, `@AdHocReportID`) | Diocese restricted (from the login), **not restricted to the creator**: soft-deletes any ad hoc report of the diocese, including another user's private one |

**Input validation** (service): `dioceseId` and `siteLoginId` must be > 0 everywhere they are passed. The table above shows the `schoolId` rules. Missing checks:
- `targetDate`, `startDate`, `endDate` and `reportDate` are not checked as dates.
- `gradeLevelList`, `grades` and `staffIds` are not checked as lists of integers.
- `profileType`, `studentType` and `disabledType` are not checked against their values.
- `statusId` is not checked against the status table.
- `columnList` is not checked against `Diocese.getAdHocColumns`.

---

## Report families

### 1. Catalogue and filter sources

**`GetReportListPage`, root `ListPage`:**

- `Categories.SelectOption[]`: `{ Value, DisplayCategory, Display }`. `Display` is `"{DisplayCategory} ({count})"`.
  - Categories and counts come from **`Diocese.Reports`**, while the report rows come from **`DioceseNew.Reports`**, so the counts can disagree with the list.
- `Reports.Report[]`: `{ ID, IsAdHoc ("0"/"1"), Category, Name, Description, URL }`, ordered by `Name`.
  - Standard rows: `DioceseNew.Reports` with `IsEnabled = 1`, `DioceseID` NULL or equal, and `StateFilter` NULL or equal to the diocese's `DioState`. The service passes `@StateFilter = NULL` on purpose (`ReportsService.cs:32-34`).
  - Ad hoc rows: `Diocese.AdHocReports` with `Deleted = 0` and (`VisibleTo = 2` or the creator); for them `URL` is the `AdHocReportTypeID`.
  - There is no `IsCustom` field; the React parser reads it and always gets "Standard".
- **Catalogue size on dev:** 39 enabled reports (8 diocese-specific, 3 state-specific), 11 categories, 78 ad hoc reports (64 not deleted, 46 private).

**Catalogue to screen** (React `ReportListPage.tsx:99-175`, `constants/reports-portal-paths.ts:44-140`):

- An **ad hoc row** opens `/ad-hoc/{student|parent|staff|school}` for `URL` `1|2|3|4`, with router state `{reportId: ID, mode: "view"}`.
- A **standard row**: `URL` is a path that `LEGACY_REPORT_URL_MAP` resolves to an internal route, opened in a new tab. Any other URL becomes a raw `<a href>`.
- Enabled catalogue URLs with **no route and no endpoint in the new API**: `/philadelphia-enrollment-report`, `/philadelphia-faculty-report`, `/philadelphia-drill-log-report`, `/pennsylvania-adm-report`, `/diocese-id-verification-export`, `/prospect-export`, `/brooklyn-prospect-management`, `/nutritional-development-dervice`. Also `/religious-enrollment-grade-gender`, which is dropped.

**`GetGenericReportPage`, root `GenericReportPage`:**

- `Schools.SelectOption[]`: `{ Value, Display ("Name (City)"), IsSelected }`. The first option is `-1` "All Schools". Source: `Diocese.SchoolListXMLwithCity(@DioceseID, @SiteLoginID, 1, 1, 1, -1, 1)`, which returns customers that share data and are enabled.
- `SchoolsAndGroups.SelectOption[]`: `{ Display, Value }`, where `Value` is `G{SchoolGroupID}` (the diocese's groups) or `O{OrganizationID}`.
- `GradeLevels.SelectOption[]`: `{ Value (GradeLevelID), Display, DispOrder }`. These are the grades in use by enabled students of sharing schools.
- `Years.SelectOption[]`: `{ Display "2024 - 2025", Value "2024", IsSelected }`. The newest year is selected.
- **Defect:** `GradeLevels` and `Years` use `getSchools(@DioceseID, -1, ...)`, so they are not limited to the login's school groups.

**`GetSchoolFilterAjaxPage`, root `SchoolFiltersAjaxPage`:**
- `Terms.SelectJson[]`: `{ id (TermID), text "{year} {term}" }`, core terms only, newest first.
- `GradeLevels.SelectJson[]`: `{ id, text, DispOrder }`, the grades of enabled users.

**`GetNysRegentsReportPage`, root `NYSRegentsReportPage`:**
- `Schools.SelectOption[]`: `{ Value, Display, IsSelected }`, from `SchoolListXML` with "All Schools".
- `Courses.SelectOption[]`: `{ Value (DioCourseID), Display "Name (Info)" }`, **always from diocese 24**.

**`GetStaffListPage`, root `StaffListPage`:** `Staff.SelectOption[]`: `{ Display "First Last", Value (UserID) }`, the enabled users with `Permission >= 4` of the organization.

### 2. NYS and state exports (text files)

All four NYS reports are text files with no quoting.

**Regents** (`ExportNysRegentsExamData`):
- No header row; one line per student, 13 fields in this order: `DistrictCode, LocationCode, Version (yyyy-06-30), AdminMonth "Jun", StudentID, LastName, FirstName, GradeLevel (01..12/K/PK/N), CourseSection "", TeacherName "", StateCourseCode (Courses.Info), DistrictName "", School ""`.
- Filters:
  - `courseId` is matched against `Courses.DioCourseID`.
  - `reportDate` sets the school year (`System_getSchoolYearID`) and excludes homeroom withdrawals before that date.
- Size: the students of one course in one school.

**Student Lite** (`ExportNysStudentLiteData`):
- No header row; 51 fixed fields, including name, DOB, gender, race codes, address, home phone, guardian names, birthplace, immigrant data, district of residence, first polio date (decrypted with `System_getMedicalKey`) and status.
- Filters: `year` matches `YEAR(SchoolYear.StartDate)`; `grades` is the CSV of `StudentGradeLevels.GradeLevelID`.
- Size: every student of the chosen grades in one school.

**Entry/Exit** (`ExportNysStudentEntryExitData`):
- No header row; 15 fields: `DistrictCode, LocationCode, SchoolYearDate, StudentID, SchoolEntryDate, SchoolEntryType "0011", SchoolEntryComment, EnrollmentGradeLevel, ResidenceStatus, EnrollChangeCode, SchoolExitDate, SchoolExitType, SchoolExitComment, DistrictCodeResidence, EnrolledAtSchoolYearStart`.

**Healthy High Five** (`ExportHealthyHighFiveData`):
- Header row, then: `SiteID, Site Name, Student_ID, Student State ID, First, Middle, Last, Grade, DOB, Gender, Homeroom, Mothers First Name, Mothers Last Name, Mothers Home #, Mothers Work #, Mothers Cell #, Fathers First Name, Fathers Last Name, Fathers Home #, Fathers Work #, Fathers Cell #, PE Section/Class`.
- Rows: enabled students in grades 1-8 and K of the current term.
- `schoolId = -1` exports every school of the diocese in one file.

### 3. Assessment and diocesan exports (Excel)

**Terra Nova** (`ExportTerraNovaUserData`):
- Headers are fixed (`TerraNovaUserExportColumns`): Mode, District, District Code, State, School Name, School Code, Grade, Teacher, Last Name, First Name, Mid, Birth Date, Sex, Student ID, K..P, IEP, 504, LEP/ELL, Test ID, Test Form, Test Level, InView Level, race flags, Ethnicity, Home Language, Acc R1..SS3, and more.
- The repository maps the procedure columns onto these headers **by position** (`ReportsRepository.cs:669-709`).
- The output is all students of the diocese in the default grades: 3-7 plus custom grades for 119, 3-8 for 24.
- The React page warns: "This report can take a while to run."

**NCEA** (`ExportNceaData`):
- `schoolYear` is the start year and `gradeLevels` a CSV (`-1` = all).
- For years after 2018, the 2020 procedure returns 2 tables, which become a workbook built by `NceaExportExcelBuilder`.
- Older years export table 0 as the `NCEA` sheet.
- `yearName` is only a label inside the modern workbook.

**Feature Usage** (`ExportFeatureUsageData`):
- One row per customer school of the diocese with its feature flags and usage counts for the last `monthCount` months.
- Shape: Excel, `Sheet1`.

**Student Profile** (`ExportStudentProfileData`):
- `profileType` is one of `main`, `demographics`, `family`, `family-condensed`, `government`, `sacraments`, `security`.
- `studentType`: `students` gives Permission 3, `alumni` gives -1, anything else (`all`) gives 0 (students and alumni).
- `disabledType == "yes"` includes disabled users.
- Table 0 holds the section-group header row (labels and spans); table 1 holds the data.
- The service fixes column names: `Eligable` becomes `Eligible`, `Confimation` becomes `Confirmation`, a trailing `~` is trimmed. It also formats named date columns as `MM/dd/yyyy` (`ReportsService.cs:851-960`).

**School Archive** (`ExportSchoolArchiveData`):
- 23 sheets: students, student immunizations, student years, student attendance, student emergency contacts, student terra nova scores, staff, staff years, staff pd, staff attendance, staff sick time, relatives, families, terms, course grades, skill grades, learner behavior grades, homeroom comments, principal comments, gpa, courses, conduct, scholarship.
- Source: `Reports.getSchoolArchiveData`, 820 lines and 35 SELECTs.
- **This is the largest single export:** a whole school's history in one base64 payload.

### 4. Contact and student lists (Excel or tabular)

**Prospect Contact** (Excel):
- Columns: `School Name, User ID, First Name, Last Name, Grade Level, Family Phone, Family E-Mail, Mailing Address, Mailing Address 2, Mailing City, Mailing State, Mailing Zip, Mailing Country, Physical Street, Physical Street 2, Physical City, Physical State, Physical Zip, Physical Country, Mother First Name, Mother Last Name, Father First Name, Father Last Name, Public School Name, Public School Rating, Parish, Application Status, Registered, OnlineRegistration`.
- Rows: enabled prospects with a primary family.

**Student Contact** (Excel):
- Columns: `School Name, OptionC ID, First Name, Last Name, Family ID, Family Name, Grade Level, Gender, DOB, Religion, Current Parish, Ethnicity, Public School District, Public School, Family Phone, Family E-Mail, the same 14 mailing and physical address columns, Mother First Name, Mother Last Name, Father First Name, Father Last Name`.
- Filter: `gradeLevelList` is a CSV of `Users.GradeLevel`.
- Size: with `-1`, the whole diocese. The largest dev diocese (119) has 21,874 enabled students in sharing schools.

**Bus Information** (tabular):
- Columns: `FullName, Street, City, State, Zip, Phone, AssignedBusDistrict, BusUsed, DOB, GradeLevel, TransportMode, SchoolDistrict`.
- Filter `transportationType`: -1 all, 0 None, 1 Bussing, 5 Yes, 6 Full Fare, 7 Half Fare (`GovernmentFundedPrograms.SubsidizedTransport`).

**C\* Grades** (tabular):
- Columns: `Grade, ClassName, FullName, GradeLevel, Phone, Homeroom`.
- Rows: term grades with `CalculatedNumeric` between `minGrade` and `maxGrade` for one term, ordered by grade descending.
- React shows a `Rank` column that the API never returns.

**Free/Reduced Meals** (tabular):
- Columns: `ID, FullName, GradeLevel, Street, City, State, Zip, Breakfast, Lunch`. Breakfast and Lunch are `Free`, `Reduced` or `(None)`.
- `mealType`: 0 means Free or Reduced, 1 Reduced only, 2 Free only.
- React shows `#` as `Rank`, which is never returned.

**Professional Staff** (tabular): `First Name, Last Name, Email, School, School ID, Full Time, Religious Status`.

**Classes and Teachers** (tabular): `OrganizationID, School, Term, Class ID, Class, Class Grade Level, Teacher OptionC ID, Teacher First Name, Teacher Last Name, Email Address` (current core term).

**Staff PD** (tabular, table 1 of 2): professional-development history rows. React never calls this endpoint; it opens `DioStaffProfessionalHistory.aspx`.

### 5. Enrollment, attendance and statistics

**Enrollment by Grade and Gender** (multi-table):
- `tables[0].columns` = `School`, then `"{Grade} - M"` and `"{Grade} - F"` for each grade in use. "Grade" is the `GradeLevel` name, with `K` and `Pre-K` used for kindergarten and pre-kindergarten.
- `tables[1]` = `Label` ("Total") plus the same columns.
- With no data, the columns are `No Data - M` and `No Data - F`.
- Counting rules:
  - Students: homeroom registrations of the core term that contains `targetDate`, adjusted by the previous term.
  - Schools: those with a school year that contains `targetDate`.

**School Enrollment by Grade** (tabular):
- Columns: `ID, School`, one column per grade (`Diocese.GradeLevelName`), and `Total`. Built as dynamic `PIVOT` SQL from the grade names in the database, not from user input.
- With no data the procedure runs `EXEC(NULL)`, which gives `columns: [], rows: []`.

**Enrollment by Parish and Grade** (tabular): `Parish, City`, one column per grade, `Total`. A parish shows as `(not entered)` when not set.

**School Enrollment Trend** (XML `EnrollmentTrendReportAjaxPage`):
- Scalars: `AverageEnrollmentStat`, `HighestEnrollmentStat`, `TotalSchoolsStat`, `CurrentYear`, `EnrollmentChangeStat` (decimal, % change).
- Chart series:
  - `XAxis.string[]` ("2012-2013" ...).
  - `Enrollment.int[]`.
  - `AverageEnrollment.int[]`.
  - `SchoolCount.int[]`.
- Table: `TableData.EnrollmentTrendReportTableData[] { ID, Name ("Name (City)"), Year, Enrollment, Change }`. `Change` is absent for the first year.
- The procedure goes 15 years back from `targetDate`.

**Student Retention Summary** (XML `StudentRetentionSummaryAjaxPage`):
- Scalars: `School`, `TargetSchoolYear`, `EnrolledThisYear`, `Remained`, `Withdrawn`, `PartialYear`, `New`, `Started`, `Graduated`, `AverageYears`.
- Top 8 lists, each `SelectOption { Display = location or comment, Value = count }`: `NewLocations`, `WithdrawalLocations`, `WithdrawalComments`.
- `Students.StudentEnrollment[] { UserID, FirstName, LastName, GradeLevel, FirstYear, YearsAttended, EnrollmentStatus, FirstAttendanceDate, TransferFrom, WithdrawalDate, WithdrawalComment, WithdrawalTo }`.

**School Attendance** (XML `AttendanceReportAjaxPage`):
- Scalars: `TardyStat`, `AbsentStat`, `SchoolStat`, `AttendanceStat`, `AbsentPercentage`, `TardyPercentage`.
- Chart series:
  - `XAxis.string[]` (MM/dd/yyyy).
  - `Attendance.int[]`.
  - `Absent.decimal[]`.
  - `Tardy.decimal[]`.
- Table: `TableData.AttendanceReportTableData[] { ID, Name, Attendance, Absent, Tardy, TardyPercentage, AbsentPercentage }`.
- Source: homeroom attendance between `startDate` and `endDate`.

**Safeguarding / Virtus** (XML `VirtusReportAjaxPage`):
- Totals: `TotalSchools, TotalPeople, TotalVirtusCertified, TotalVirtusCodeOfConduct, TotalFingerPrinted, TotalStateCheck, TotalAPCertified`.
- Percentages: `VirtusCertifiedPercentage, VirtusCodeOfConductPercentage, FingerPrintedPercentage, StateCheckPercentage, APCertifiedPercentage`.
- `DetailTableData.VirtusReportDetailTableData[] { OrganizationID, OrganizationName, FullName, VirtusBackgroundCheckDate, Fingerprinting, ChildAbuseCertificationDate, StateBackgroundCheckDate, VirtusTraining, VirtusCertified, VirtusCodeConductSigned, AbusePreventionCertification }`. Dates are MM/dd/yyyy; the three flags are "Yes"/"No".
- `OrganizationTableData.VirtusReportOrganizationTableData[] { OrganizationID, OrganizationName, VirtusCodeOfConductSigned, VirtusCertified, FingerPrinted, StateCheck, APCertified, TotalPeople, *Percentage }`.
- People included: enabled users with Permission 4 or 9.

**Top 5 Zip Codes** (tabular): `ID, Name, SID (AccountingNumber), Zip1, Zip 1 Count, ..., Zip5, Zip 5 Count`. Counts are homeroom students of the latest school year; an empty zip slot is `-`.

**Prospect Counts** (tabular): `ID, School, Prospect Count`.

**Missing Attendance** (tabular):
- Columns: `OrganizationID, OrganizationName, ClassName, ClassDate, Term, Teacher, DeaneryName`.
- Rows: every weekday of the current school year up to today on which a homeroom has no attendance record and the school was not closed.
- Size: unbounded and can be large (classes × days).

**Non Report Card Courses** (tabular or Excel): `School, Course, Teacher Name, Starting Term, Student Count`, for non-homeroom courses with `ShowOnReportCard = 0`.

**School Registration for Next Year:**
- Detail (tabular): `School County, School ID, School, Student ID, Student First Name, Student Last Name, Mother Name, Father Name, Street, City, State, Zip, Family Home Phone, Family Home Email, Religion, Parish, Next Year Grade Level, New Student, Retained, Prospect, Date of Birth, Registration Date`.
- Grade summary (tabular): `Sort, Next Year Grade, Capacity, Currently Enrolled, Registered for Next Year, New`, plus `K-8 TOTAL` and `TOTAL` rows.

### 6. School days approval flow

**`GetSchoolDaysReportPage`**, root `SchoolDaysReportPage`:
- `Schools.SchoolDaysReportOrganization[] { ID, Name, Phone, InstructionDays, ProfessionalDays, ApprovalStatusID, ApprovalReason }`.
  - One row per school of `getSchools(.., 1, 1)`, for its **current** school year (`System_getCurrentSchoolYearID`).
  - `InstructionDays`: weekdays between the year start and end that are not `DaysOff.IsClosed`.
  - `ProfessionalDays`: `DaysOff` rows with code `PD` from the first of the start month. Absent when there are none.
  - `ApprovalStatusID` defaults to `3` when no approval row exists.
- `ApprovalStatuses.SelectOption[] { Display, Value }`. Values on dev: `1` Approved, `2` Approved with Reservation, `3` Not Approved.

**`UpdateSchoolDaysApprovalStatus`** (`?schoolId&statusId&reason`, POST with no body):
- The procedure takes `@SchoolYearID = System_getCurrentSchoolYearID(@OrganizationID)`.
- In one transaction it runs `DELETE FROM dbo.SchoolDaysApprovals WHERE SchoolYearID = @SchoolYearID`, then `INSERT (SchoolYearID, SiteLoginID, SchoolDaysApprovalStatusID, Reason, InsertedDateTime)`.
- Effects:
  - No history is kept.
  - A school with no current year gets a row with a NULL year.
  - `reason` is cut to 50 characters by the `VARCHAR(50)` parameter.
  - `statusId` outside 0-255 makes the TINYINT conversion fail, which gives 500.
  - Any other value is stored as given; there is no check against the status table.
- The response is always `{ "success": true }`.
- Dev data: 69 approval rows.

**React** (`pages/educationStandards/SchoolDaysReportPage.tsx`):
- Each row has a status dropdown, a reason input (max 50, optional for every status) and a "Save" button. There is no confirmation dialog.
- On success: toast "Your status has been updated.".
- The school name opens the legacy `SchoolDays.aspx?DioceseID&OrgID` calendar in a new window.

### 7. Ad hoc reports

**Model:**
- Table `Diocese.AdHocReports`: `AdHocReportID, AdHocReportTypeID (1 student, 2 parent, 3 staff, 4 school), Name VARCHAR(100), Description VARCHAR(8000), ReportSettings XML, DioceseID, VisibleTo (1 private, 2 available to staff), CreatedByUserID (= siteLoginId), Deleted, ReportCategoryID, UpdatedDateTime`.
- Columns are a fixed catalogue in `Diocese.getAdHocColumns(@Type)`, a function returning `Category, Name, DatabaseName, OrderBy, AsRaw`. Counts: type 1 has 78 columns, type 2 has 52, type 3 has 55, type 4 has 37.
- Column categories: Student, Student (other), Enrollment, Academic, Attendance, Family, Phone, Email, Mailing Address, Physical Address, Address, Religious, Diocesan Association, Virtus, Staff, Parent, School, Terms.
- Category order comes from `Diocese.getAdHocCategories(@Type)`.

**Saved definition** (`ReportSettings`). The client builds this XML and the server stores it unvalidated:

```xml
<AdHocReportSettings>
  <Columns><AdHocColumn><DatabaseName>OptionCID</DatabaseName><Selected>true</Selected></AdHocColumn>...</Columns>
  <Filters><AdHocFilter><Name>org or group</Name><Value>O8601</Value></AdHocFilter>...</Filters>
</AdHocReportSettings>
```

Filter names by type:
- **Student:** `org or group`, `religions`, `groups`, `types`, `gender`, `active`, `section`, `youngest oldest`.
- **Staff:** `Teaches`, `ReligiousStatus`, `StaffType`, `Active`. The school is not saved.
- **Parent:** `groups`, `religions`, `gender`, `active`, `relationship`, `virtus`. The school is not saved.
- **School:** `type`, `customer filter`.

**`GetAdHocPage`**, root `AdHocPage`:
- When the caller may not see the report: `{ ReportType "0", ID "0", VisibleTo "1", Name null, Description null }`.
- Otherwise:
  - Scalars: `ReportType, ID, VisibleTo, Name, Description`.
  - `SelectedColumns.AdHocColumn[] { Name, DatabaseName }`.
  - `Filters.AdHocFilter[] { Name, Value }`.
  - `SchoolsAndGroups.SelectOption[] { Display, Value }`.
  - `Categories.AdHocCategory[] { Name, Columns.AdHocColumn[] { Name, DatabaseName, Selected } }`.
  - `ReportCategories.SelectOption[] { Display, Value, IsSelected }`.
  - `Religions.SelectOption[]`, with `-1` "(All Except Catholic)".
  - `Sections.SelectOption[]` and `Groups.SelectOption[]`.
- `Sections` and `Groups` use the `OrganizationID` of the caller's `UsersSimple` row, which a diocese login normally does not have. So only the global groups (`OrgID = -1`, minus 12 hard-coded ids) come back.

**Results** (student, staff, parent, school):
- Result set 1 is the column metadata: `getAdHocColumns` filtered by `@ColumnList`, a space-separated list of `DatabaseName` values in the chosen order.
- Result set 2 is the data. **The data result set always carries every column of the type, whatever `columnList` says.** For students this includes medical exam dates (`SMS.MedicalInformation`), ethnicity, religion, family addresses and phones. The client only hides the columns not chosen.
- No paging and no `TOP`: a `G{group}` selection returns every student or parent of every school in the group.

**Filter values:**
- **Student:**
  - `studentTypes`: CSV of S, P, A.
  - `gender`: A, F, M.
  - `active`: A, I, B.
  - `youngestOldest`: A, Y, O.
  - `groups` and `religions`: CSV.
  - `section`: always empty.
- **Staff:**
  - `type`: A, N, B.
  - `teaches`: H, C, N, A.
  - `religiousStatus`: R, L, B.
  - `active`: A, I, B.
- **Parent:**
  - `relationship`: P, A, B.
  - `virtus`: B, Y, N.
  - `gender` and `active`: as for students.
  - `groups` and `religions`: CSV.
- **School:**
  - `schoolType`: B, S, R.
  - `customerFilter`: B, C, N.

**Save:**
- `SaveAdHocReportRequest { AdHocReportId (0 = new), Name, Description?, VisibleTo (1|2), AdHocReportTypeId, ReportCategoryId, ReportSettings }`.
- Service checks (`ReportsService.cs:1732-1739`): `Name` not blank, `ReportCategoryId > 0`, `VisibleTo` 1 or 2, `AdHocReportTypeId > 0`, `ReportSettings` not blank. Lengths are not checked: Name is `VARCHAR(100)` in the procedure, but the UI caps it at 50.
- The procedure inserts or updates only when the login's diocese (`Access.SiteLogins` → `Diocese.Users.DioID`) equals the token diocese.
- It then selects the id and afterwards `SELECT 0`. `ExecuteScalar` returns the first value, so the id comes back. On a mismatch only `0` comes back, still with status 200.

**Delete:** soft delete (`Deleted = 1`) where the id matches and the diocese is the login's. The creator is not checked. `resultData` is `0` (`ExecuteScalarAsync<int>` of no row).

**Permissions:** React shows ad hoc only with permission 5036 (view). Permission 5035 (create) is defined but never checked, and the server checks no permission at all.

---

## Screens

The full screen description (routes, titles, filter controls, grids, charts, exports) comes from `FrontEnd/diocese/src/modules/reports/`. Shared behaviour:
- Grids use `CustomDataTable`: client-side paging, column filters, export to Excel and print.
- The main button is "Run Report"; validation messages are toasts.
- Shared filter sources:
  - School and Year come from `GetGenericReportPage`.
  - Term and Grade Level come from `GetSchoolFilterAjaxPage` after a school is picked.
- Text downloads are written as `.txt` with a BOM. Base64 payloads are decoded with `atob` into a Blob of `mimeType` (`utils/reportExportDownload.ts`).

| Route (`routes/index.tsx` line) | Title | Filters (label: control, source, rule) | Result |
|---|---|---|---|
| `/report-list` (:44) | Report List | Category: searchable dropdown, `Categories`, "All" = -1 (reloads the list) | Grid: Report Number (ID padded to 4 digits, or "Ad Hoc"), Name (link), Category, Type (Standard/Custom/Ad Hoc), Description; 25 per page. Nav: "Report List", and "Ad Hoc Reports" with Create Student/Staff/Parent/School Report (only with permission 5036) |
| `/nys-regents-exam-export` (:48) | NYS Regents Exam Export Report | School (dropdown without -1, required); Select a Course (`Courses`); Select a Date to Report on (DatePicker, required) | Text download |
| `/nys-entry-exit-export` (:52) | NYS Entry/Exit Export Report | Select a School (required); Select a Year (`Years`, required); Grade Levels (multi-select, all by default, at least 1) | Text download |
| `/nys-student-lite-export` (:56) | NYS Student Lite Export Report | Same as Entry/Exit | Text download |
| `/terra-nova-user-export` (:60) | Terra Nova User Export Report | none | xlsx |
| `/healthy-five-export` (:64) | Healthy High Five Export | School (schools and groups, with -1) | Text download |
| `/professional-staff` (:68) | Professional Staff Report (browser tab: "Professional Staff List") | School (with -1, default -1) | Dynamic grid |
| `/safeguarding-virtus-abuse` (:76) | Safeguarding / Virtus / Abuse Prevention Report | School (with -1) | Tiles: Total Schools, Virtus Certified, Virtus COC Signed, Fingerprinted, State Checked, Abuse Prevention Certified. Tab "Abuse Prevention Report": School, Staff Member, SV Cert, SV COC, SV BG Check, SV Training, AP Cert, Fingerprinted, State BG Date. Tab "Abuse Prevention School Report": School, Staff Count, SV Cert, SV Cert %, SV COC, SV COC %, FP, FP %, State BG, State BG %, AP Cert, AP Cert % |
| `/school-archive-report` (:80) | School Archive Report | School (without -1, > 0) | Multi-sheet xlsx |
| `/prospect-contact-export` (:84) | Prospect Contact Export Report | School (with -1) | xlsx |
| `/school-attendance-report` (:88) | School Attendance Report | School (with -1); Start Date (default one month ago) and End Date (default today), both required | Tiles: Total Schools, Total Attendance, Absences, Tardy. Tab Graphs: bar "Attendance"; bars "Absent" and "Tardy". Tab Data: ID, Name, Attendance, Absences, Absence %, Tardy, Tardy % |
| `/bus-information` (:92) | Bus Information Report | School (without -1, required); Transportation Type (All -1 / Bussing 1 / Full Fare 6 / Half Fare 7 / None 0 / Yes 5); Grade Level(s) (multi-select, at least 1) | Grid: Student, Street, City, State, Zip, Phone, Bus Used, Bus District, Subsidized, School District, DOB, Grade Level |
| `/enrollment-grade-gender` (:96) | Enrollment Grade/Gender Report | Select a date to report on (required) | Pivot grid with M/F/T per grade and totals; client-built `.xls` export "Enrollment by Grade and Gender" |
| `/school-classes-teachers` (:100) | School Classes List with Teachers | School (with -1) | Dynamic grid |
| `/school-days` (:104) | School Days Report | none | Grid: ID, Name (opens ASPX), Phone, Instruction Days, Professional Days, Approval Status (dropdown + reason + Save) |
| `/top-5-zips` (:108) | Top 5 Zip Codes | none (runs on load) | Dynamic grid |
| `/student-contact-export` (:112) | Student Contact Export Report | School; Grade Levels (generic list, at least 1) | xlsx |
| `/c-star-grades` (:116) | C* Grade Report | School (without -1); Min Grade (93) and Max Grade (100); Term (required); Grade Level(s) | Grid: Rank, Student, Grade Level, Phone, Homeroom, Class, C* Grade |
| `/ncea-data-export` (:120) | NCEA Export Report | Year; Grade Levels | xlsx |
| `/ncea-summary` (:124) | NCEA Summary Report | Date | **No API call**: opens `DioceseLauncher.aspx?DioceseID&UserID&date` |
| `/feature-usage-export` (:128) | Feature Usage Export Report | Months back (input, default 6) | xlsx |
| `/free-reduced-meal` (:132) | Free/Reduced Meal Report | School (without -1); Type (Free & Reduced 0 / Reduced Only 1 / Free Only 2); Grade Level(s) | Grid: #, Student, Street, City, State, ZIP, Breakfast, Lunch, Grade Level |
| `/missing-attendance` (:136) | Missing Attendance Report | School (without -1) | Grid: School ID, School Name, Class Name, Class Date, Term, Teacher, Deanery |
| `/student-profile-export` (:140) | User Profile Export Report | School; Profile Section (7 values, default main); Group (alumni / students (default) / all); Include Disabled Users (yes / no (default)) | xlsx |
| `/staff-professional-development` (:144) | Staff Professional Development Report | School; Start date (`Years`); Staff member(s) ("All Staff Members" -1 + `GetStaffListPage`) | **Opens `DioStaffProfessionalHistory.aspx`**; the API endpoint is unused |
| `/school-registration-next-year` (:148) | School Registrations for Next Year | Select a School (`SchoolsAndGroups`, required) | Two dynamic grids (Grade Summary, Student Detail) |
| `/enrollment-by-grade` (:152) | School Enrollment by Grade | School (with -1); Date | Grid: ID, School, one column per grade, total row |
| `/school-enrollment-trend` (:156) | School Enrollment Trend Report | School (with -1); Date | Tiles: Total Schools, Average Enrollment, Total Enrollment Change. Line charts: Students; Number of Schools plus Average Enrollment. Grid: ID, Name, Year, Enrollment, % Change, and "View Retention Detail" |
| `/parish-enrollment-by-grade` (:160) | School Enrollment By Parish And Grade Report | School (with -1); Date | Grid: Parish, City, grade columns, total row |
| `/non-report-card-courses-export` (:164) | Non Report Card Courses Export Report | School (with -1); Year (required) | Grid **and** an automatic xlsx download (both endpoints are called) |
| `/school-prospect-counts` (:168) | Prospect Count Report | none | Dynamic grid |
| `/retention-summary` (:172) | Student Retention Summary Report | none: `{schoolId, year}` from router state or storage | Summary values; bar charts "Top Withdrawal Transfers" and "Top New Student Transfers"; grid: First Name, Last Name, Grade Level, Enrollment Status, New Student Start Date, Transferred From, Withdrawal Date, Transferred To, Withdrawal Reason |
| `/ad-hoc/student`, `/ad-hoc/staff`, `/ad-hoc/parent`, `/ad-hoc/school` (:176-191) | Saved name, or "Student/Staff/Parent/School Ad Hoc Report" | Report Columns (accordion picker, at least 1); Report Filters (section 7); Save Report Template: Report Name (required, max 50), Category (required), Share Report? (Private 1 / Available to Staff 2), Description (max 100) | "Refresh Data" grid (header `name`, cell `row[databaseName]`) with Excel export. Buttons: Save/Update Report, Edit Report (view mode), Delete Report (confirmation, then `DELETE`) |

---

## Findings

### Security

1. **Endpoints that are not restricted to the caller's diocese.** The procedure ignores the diocese or never receives it, so a valid diocese token can read or change another diocese's data by sending its id. Each of these must be **removed from the allow-list or fenced** before exposure: the new service must check every `schoolId`, `orgOrGroupId`, `termId`, `adHocReportId` against the caller's diocese (and school groups) before calling the query.
   - `ExportNysRegentsExamData`: students of any school.
   - `GetSchoolFilterAjaxPage`: terms and grades of any organization. Low sensitivity, but `termId` then feeds C\*.
   - `GetBusInformationReportData`: home addresses, DOB and phones of any school's students.
   - `GetCStarGradesReportData`: grades of any school and any term.
   - `GetFreeOrReducedMealsReportData`: meal-eligibility status, which is income-related, of any school.
   - `GetStudentRetentionSummaryData`: students and withdrawal reasons of any school.
   - `GetStaffListPage`: staff of any organization.
   - `GetEnrollmentNextYearReportData` and `GetEnrollmentNextYearGradeSummaryReportData`: any `O{orgId}` or `G{schoolGroupId}` (families, addresses, phones, DOB).
   - `GetAdHocStudentResultsPage`, `GetAdHocStaffResultsPage`, `GetAdHocParentResultsPage`: any `O{orgId}` or `G{schoolGroupId}`, with **every column of the type returned**, including medical exam dates, religion, ethnicity and family contacts.
   - `UpdateSchoolDaysApprovalStatus`: a write; it approves or rejects the school days of any organization.
2. **Restricted to the diocese, but not to the right person.**
   - `SaveAdHocReport` (update) and `DeleteAdHocReport` let any user of the same diocese overwrite or delete another user's report, including a private one (`VisibleTo = 1`).
   - The server checks no ad hoc permission: 5035 is never checked anywhere and 5036 only in the UI.
3. **The data-sharing flag (`ShareDataWithDiocese`) is not applied** by `ExportHealthyHighFiveData`, `GetProfessionalStaffReportData`, `GetSafeguardingVirtusReportData`, `GetSchoolAttendanceReportData`, `ExportNonReportCardCourseData` / `GetNonReportCardCourseReportData`, `GetSchoolDaysReportPage` and `ExportSchoolArchiveData`. The archive exports a non-sharing school's full history, including decrypted immunizations. This is the same open question as inventory C, finding 24.
4. **The school-group restriction is not applied** by `ExportTerraNovaUserData`, `GetSchoolClassesAndTeachersData`, `ExportSchoolArchiveData` and `ExportNceaData` (diocese only), nor by the `Years` and `GradeLevels` lists of `GetGenericReportPage`.
5. **Two diocese sources for ad hoc.** The ad hoc procedures derive the diocese from the login row (`Access.SiteLogins` → `Diocese.Users.DioID`), not from the token. Today they agree, but the new service must use only `UserContextData`.
6. **Hard-coded diocese and organization ids:**
   - Regents courses always come from diocese 24.
   - Terra Nova includes org 8191 without sharing, excludes four orgs for diocese 119, and returns rows only for dioceses 24 and 119.
   - Missing attendance skips grade 15 only for diocese 24.
   - `getSchools` keeps demo schools for diocese 177.
   - `GetAdHocPage` drops 12 hard-coded group ids.
7. **Unbounded PII in one response.** Student Contact, Prospect Contact, Student Profile, the ad hoc results, the School Archive and Terra Nova return the whole diocese or the whole school in one JSON body, base64 for files. Example: 21,874 enabled students in diocese 119; up to 792 per school. No paging, no `TOP`, no rate limit.
8. **The text exports do no CSV quoting** (`ReportsService.cs:1804, 1827-1833`): a comma or line break in a name corrupts the file, and `=`, `+`, `-` at the start of a cell are not neutralised (formula injection when the file is opened in Excel).
9. **Three screens put the diocese in a legacy ASPX URL** built by the client (`utils/reportLaunchUrls.ts:15-58`): `SchoolDays.aspx`, `DioceseLauncher.aspx` and `DioStaffProfessionalHistory.aspx`. These bypass the token and are out of scope for the new API; they must not be carried over.
10. **Writes that change state use GET-style query strings:** `UpdateSchoolDaysApprovalStatus` carries `schoolId`, `statusId` and `reason` in the query of a POST.

### Defects

11. **Inconsistent empty results:** XML endpoints answer HTTP 204 with an empty body (`TryAssignResult`); tabular endpoints answer 200 with `rows: []`; ad hoc delete always answers `0`; save answers `0` on a diocese mismatch, with status 200.
12. **`ExportNysStudentEntryExitData` names its file `nys_student_lite`** (`ReportsService.cs:243`).
13. **Healthy High Five `Fathers Cell #` reads the home phone (`DHP`)**; the `DMP` join is unused.
14. **`GetReportListPage` counts categories from `Diocese.Reports` but lists rows from `DioceseNew.Reports`.** The React `IsCustom` is never returned.
15. **Report Retention `WithdrawalComments` filters `'Year or Les'`** (typo), so partial-year withdrawals are missing from that list.
16. **Division by zero risk:** in Attendance, when attendance days exist but `AttendanceStat` or a school's attendance is 0, SQL error 8134 gives 500. In Virtus, `TotalPeople = 0` with a non-NULL numerator.
17. **Dates and lists are not validated in C#.** A malformed `targetDate`, `startDate`, `endDate` or `reportDate`, or a non-numeric `gradeLevelList` (`CONVERT(INT, strVal)` in Student Contact), gives 500. `GetSchoolAttendanceReportData` and `GetSafeguardingVirtusReportData` accept any `schoolId`. `UpdateSchoolDaysApprovalStatus` does not validate `statusId`; a value outside 0-255 gives 500. `reason` is silently cut to 50 characters.
18. **`SchoolDaysApprovals` is delete-and-insert** per school year: no history. A school without a current year gets a NULL-year row.
19. **`GetStaffProfessionalDevelopmentReportData` is unused** by React, and `/ncea-summary` calls no API. Both depend on legacy ASPX pages.
20. **`GetAdHocParentResultsPage`:** `Groups` and `Religions` are non-nullable `string` in `GetAdHocParentResultsPageQueryDto` (`AdHocReportModels.cs:180, 185`), while React sends them empty. To verify: `[ApiController]` with nullable reference types may answer 400.
21. **Staff and Parent ad hoc reports do not save the selected school or group** in `ReportSettings`; reopening falls back to the first option.
22. **`GetAdHocPage` `Sections` and `Groups`** use the caller's `UsersSimple.OrganizationID`, which is NULL for a diocese login, so school-specific groups and sections never appear.
23. **Ad hoc results return every column** whatever `columnList` holds (over-fetch, see finding 1).
24. **The Terra Nova repository remaps columns by position onto fixed headers** (`ReportsRepository.cs:669-709`); a column order change in the procedure silently mislabels data.
25. **Hidden NYS work for a foreign school:** NYS Student Lite and Entry/Exit decrypt immunizations and run the homeroom updates for any `schoolId` before `@SchoolYearID` empties the result.
26. **React side:**
    - Default dates use the dayjs format `"mm/dd/yyyy"`, which is wrong (minutes and weekday) on six pages.
    - Non Report Card "Run Report" runs the procedure twice.
    - The catalogue is filtered twice.
    - C\* and Free/Reduced show a `Rank` column that is never returned.
    - The retention page cannot be bookmarked.
    - Mismatched titles: "Professional Staff Report" vs "Professional Staff List"; "Enrolment Trend".
    - Eight enabled catalogue URLs have no route (section 1).

### Open questions

27. Which report families does the owner keep? Several are diocese-specific and hard-coded:
    - NYS exports and Regents (Brooklyn, 24).
    - Terra Nova (24 and 119 only).
    - The Philadelphia, Pennsylvania and Brooklyn catalogue entries that have no API.
28. Should every report apply `ShareDataWithDiocese` (finding 3) and the login's school groups (finding 4)?
29. Ad hoc reports:
    - Who may edit or delete a shared ad hoc report: only the creator, or any user with a "manage ad hoc" right?
    - Should permissions 5035 and 5036 be checked by the server?
30. Should the large exports (Archive, Student Contact, Profile, ad hoc) become streamed file downloads (`FileResult`) instead of base64 inside JSON, and should the ad hoc grid be paged on the server?
31. School days:
    - Should the approval keep history, and require a reason for "Not Approved" or "Approved with Reservation"?
    - Who may approve (any diocese user today)?
32. The legacy ASPX screens (School Days calendar, NCEA Summary, Staff PD history) need a replacement or a decision to drop them.
