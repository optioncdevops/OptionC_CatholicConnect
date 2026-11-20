# Inventory G: Scholarship (Angel Program)

Read-only analysis of the 21 actions of `ScholarshipController` in the legacy OptionC Diocese API (`D:\Project\OptionC_React_SRC`) and the seven scholarship screens of the legacy React app `FrontEnd\diocese`. Every path is relative to the legacy root. No procedure exists as a `.sql` file in the legacy repo: the texts were read with `OBJECT_DEFINITION` from the `optionccom` copy on the dev SQL Server ("def. line" = line in that definition). Row counts come from SELECT COUNT queries on that copy. Two driver behaviours were checked on the same server with a read-only SqlClient call (table variable only, nothing persisted): an untyped `FOR XML PATH` result arrives as **several rows of 2,033 characters**, and `ExecuteNonQuery` returns **-1** under `SET NOCOUNT ON`.

The module is the "Angel Award" scholarship program (`SMS.ScholarshipPrograms` row 3) of one diocese: on the dev copy only diocese 24 has real data (27,513 of 31,657 `dbo.ScholarshipStudent` rows, 440 of 442 donors, school years 2016-2021); diocese 73 has 57 rows, the demo diocese 177 has 4 rows and 2 donors. Program ids 1-10 and "Angel = 3" are hard-coded in SQL and belong to diocese 24.

## Source files

| Short name | Path |
|---|---|
| Ctl | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Scholarship/ScholarshipController.cs` |
| Svc | `BackEnd/OptionCService/OptionC.DioceseService/Service/Scholarship/ScholarshipService.cs` |
| Pages | `BackEnd/OptionCService/OptionC.DioceseService/Service/Scholarship/ScholarshipServicePages.cs` (second part of the partial class) |
| Parser | `BackEnd/OptionCService/OptionC.DioceseService/Service/Scholarship/ScholarshipPayloadParser.cs` |
| DonorFile | `BackEnd/OptionCService/OptionC.DioceseService/Service/Scholarship/ScholarshipDonorFileService.cs` |
| StudentDoc | `BackEnd/OptionCService/OptionC.DioceseService/Service/Scholarship/ScholarshipStudentDocumentService.cs` |
| Import | `BackEnd/OptionCService/OptionC.DioceseService/Service/Scholarship/ScholarshipImportHelper.cs` |
| Repo | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Scholarship/ScholarshipRepository.cs` |
| DTOs | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/Scholarship/{SaveDonorDetailsRequest,InsertScholarshipStudentRequest,RemoveScholarshipStudentRequest}.cs` |
| StroredProc | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/StroredProc.cs:212-232` (class `Scholarship`) |
| SQLParams | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/SQLParams.cs:159-177` (`Organization`), `:235-254` (`Scholarship`) |
| Action names | `BackEnd/OptionC.Common/APIActionName.cs:2739-2762` |
| CloudFileStorage | `BackEnd/OptionC.Common/Services/CloudFileStorage.cs` |
| CurrentUser | `BackEnd/OptionCMicroservice/OptionC.Base/Middlewares/ClientInfoMiddleware.cs` |
| GlobalException | `BackEnd/OptionCMicroservice/OptionC.Base/Middlewares/GlobalExceptionHandlerMiddleware.cs` |
| React | `FrontEnd/diocese/src/modules/scholarship/` (`routes/index.tsx`, `pages/*.tsx`, `services/scholarshipService.ts`, `utils/scholarshipParsers.ts`, `components/ScholarshipMenu.tsx`, `components/ScholarshipStudentListGate.tsx`, `templates/ScholarshipUploadTemplate.xlsx`) |

`SQLQueryText.cs` has no scholarship text. No SQL text is written inline.

## Common behaviour, differences from Inventory C

The envelope, the HTTP mapping (`statusCode` 204 -> empty HTTP 204), the XML -> JSON rules (PascalCase names, every leaf a string, NULL -> absent, one child -> object, empty document -> `null`) and the missing authentication at HEAD are as described in [C_catholic_schools.md, "Common behaviour"](C_catholic_schools.md#common-behaviour-applies-to-all-six-endpoints). Differences for this controller:

1. **Diocese and site login never come from the request.** `Ctl:32-37` reads `currentUserService.SiteLoginId` and `currentUserService.DioceseID`, which `ClientInfoMiddleware:63-72, 201-204` fills from the token claims `SiteLoginID` (falls back to the user id when absent) and `DioceseID`. At HEAD a request **without a token** skips that middleware, so both are 0: every action that validates `> 0` answers 400, the others run with diocese 0 (see UploadScholarshipData). The uncommitted `Program.cs` change (`MapControllers().RequireAuthorization()`, `TokenScopeMiddleware`) only adds the token requirement here; the middleware's query/body rewrite has no effect on this controller.
2. **No server-side permission check.** Any signed-in diocese user may call all 21 actions. The React app gates only `/student-list` (`components/ScholarshipStudentListGate.tsx:14-31`: permission key `5024` present and `5023` = "1").
3. **Only the first row of the XML is read.** Every XML read in `Repo` returns `rows?.FirstOrDefault()` (e.g. `Repo:26-27`), while the services of Inventory C concatenate the rows. All procedures end with an untyped `FOR XML PATH('...Page')`, which SqlClient delivers in 2,033-character rows. **Any page longer than 2,033 characters is cut**, `XmlDocument.LoadXml` throws, and the action answers 500 (see each endpoint: the student list, donor list, donor details and most student details exceed it on real data).
4. **Write procedures always report "not found".** `Repo:241-242, 261-262, 279-280, 299-300` return `rowsAffected >= 0`; every procedure has `SET NOCOUNT ON`, so Dapper gets -1 and the service sets `statusCode` 204 / `"No record found."`, which `BaseController` turns into **HTTP 204 with an empty body whether the row was changed or not**. The React `assertApiSuccess` (`services/scholarshipService.ts:4-17`) reads `statusCode` from the empty body, defaults to 200 and shows its success toast, so the defect is hidden in the UI.
5. **`ErrorCodes.Failed` (203)** is not in `BaseController.GetResponseByStatusCode`, so it would fall to `BadRequest(resultArgs)` (HTTP 400). It is unreachable here (InsertStudent/RemoveStudent repositories always return `true`).
6. **Uncaught exceptions** (download actions call the service without try/catch) reach `GlobalExceptionHandlerMiddleware:26-44`: HTTP 500, body `{"StatusCode":500,"Message":"<exception message>"}` (PascalCase, **exception text leaked**: Azure storage errors, `"AppStrings:StorageConnectionString is not configured."`, `"The requested operation requires an element of type 'Object', but the target element has type 'Null'."`).
7. **Empty XML page inside the C# parsers:** an empty document becomes a JSON `null` element and `Parser.TryGetPageRoot` (`Parser:204-311`) calls `TryGetProperty` on it, which throws `InvalidOperationException`. So "not found" in a parser-based action (file details, donor files, student search) is a **500**, not a 404 or an empty list.
8. **`[ApiController]` + `<Nullable>enable</Nullable>`** (`OptionC.Base/BaseController.cs:16`, `OptionC.Diocese.csproj:5`): non-nullable `string` parameters and DTO properties are implicitly required. A missing or empty `searchTerm`, `groupName`, `DonorName` or `ExternalApplicationStudentId` gives HTTP 400 `ValidationProblemDetails` (`{"type":...,"title":"One or more validation errors occurred.","status":400,"errors":{"groupName":["The groupName field is required."]}}`) before the action runs. `int` parameters are never required (missing -> 0).
9. **Files:** Azure Blob Storage through `CloudFileStorage` (`AppStrings:StorageConnectionString`). `CloudFileStorage:26` calls `CreateIfNotExistsAsync` and `:35-39` `DeleteIfExistsAsync` **without awaiting** (fire-and-forget, errors lost). Containers: templates `diocese-{dioceseId}` (`Svc:316-319`); student files `angel-program-{schoolYear}`, `demo-angel-program-{schoolYear}` for diocese 177 (`StudentDoc:104-107`, `DonorFile:207-210`) — **one container per year shared by all dioceses**. No disk path is used. No upload size limit is configured anywhere (Kestrel default 30,000,000 bytes). The controller sets no `Access-Control-Expose-Headers`, so a cross-origin browser cannot read `Content-Disposition` or `X-Export-Row-Count`.
10. **Default school year differs:** the procedures use month 8-12 -> this year, else previous year (`scholarship_getStudentListPage` def. line 28-35, same in donor list and enrolment export); `DioceseNew.scholarship_getManualUpdatePage` uses 9-12; the React pages use month >= 9 (`pages/ScholarshipStudentListPage.tsx:22-27`). The React app always sends `schoolYear`, so the procedure default only matters for direct calls.

---

## 1. `GET api/v1/Scholarship/GetStudentListPage`

### a) Parameters
`Ctl:52-57`.

| Name | Binding | C# type | Sent by React |
|---|---|---|---|
| `schoolYear` | `[FromQuery]` | `int`, default 0 | yes, the selected year (`services/scholarshipService.ts:78-95`) |
| `schoolId` | `[FromQuery]` | `int`, default 0 | never |

0 is passed as `NULL` (`Repo:23-24`).

### b) `resultData`
Root `StudentListPage` removed:

```json
{
  "Students": { "ScholarshipStudent": [ {
      "ID": "35249", "FirstName": "Jane", "LastName": "Doe", "OptionCID": "908103", "GradeLevel": "3",
      "OrganizationName": "St. Mary", "RequiredFiles": "9", "MissingFiles": "2", "Amount": "1500.0000",
      "IsProspect": "0", "LoginDisabled": "0", "FamilyEmail": "x@y.org", "FamilyPhone": "(555) 123-4567",
      "Donor": { "ID": "167", "InternalID": "6239", "Name": "Smith Family" },
      "Files": { "StudentScholarshipFile": [ { "ReceivedDateTime": "2020-10-01T10:11:12", "Name": "All About Me Essay", "ID": "12" } ] } } ] },
  "Documents": { "SelectOption": [ { "Display": "All About Me Essay", "Value": "12" } ] },
  "SchoolYear": "2020"
}
```

`ID` = `ScholarshipStudentID`; `OptionCID` = user id; `Files[].ID` = `DocumentID` (not `StudentDocumentID`); `Donor` absent when no donor; `ReceivedDateTime` absent when not received; `Students`/`Documents` absent when empty.

### c) Service logic
`Svc:26-48` -> `ConvertXmlPayloadToResult` (`Svc:289-309`).

| Case | statusCode / message | HTTP |
|---|---|---|
| diocese or site login <= 0 | 400 / `ErrorMessages.BadRequest` | 400 |
| XML read | 200 / "Success" | 200 |
| no row | 204 / "No record found." | 204 empty |
| XML longer than 2,033 characters (truncated) or SQL error | 500 / `ErrorMessages.InternalServerError` | 500 |

### d) Procedure
`Diocese.scholarship_getStudentListPage` (`StroredProc:214`), `@DioceseID`, `@SchoolYear`, `@OrganizationID` (`Repo:19-28`). Students = `ScholarshipStudent` with `ScholarshipProgramID = 3`, `Amount != 0`, `SchoolYear = @SchoolYear`, student in `dbo.StudentsAndProspects` whose organization has `o.DioId = @DioceseID` (def. line 41-57); inner joins to `SMS.Families` and `GradeLevels` drop students without family or grade. Documents = `dbo.Document` with `DocumentCategoryID = 1`, `DioceseID = @DioceseID`, `Active = 1`, excluding the two report cards. `RequiredFiles` counts every `StudentDocument` row of the year **including report cards** (the document filter is on a LEFT JOIN), while the file columns exclude them.

**Diocese restriction: restricted** (`o.DioId = @DioceseID`; `@OrganizationID` only narrows inside it).

### e) Size
Not paged. Diocese 24: 341-692 students per year (2016-2021). At ~350+ characters per student the page exceeds 2,033 characters from about 6 students, so **this endpoint returns 500 for every real year on the dev copy**.

## 2. `GET api/v1/Scholarship/GetDonorListPage`

### a) Parameters
`Ctl:67-72`: `schoolYear` `[FromQuery] int` = 0 (-> `NULL`, `Repo:36-44`). React sends the selected year.

### b) `resultData`
```json
{ "Donors": { "ScholarshipDonor": [ { "ID": "167", "Name": "Smith Family", "InternalID": "6239", "Notes": "...",
  "StudentCount": "146", "FileCount": "800", "MissingFileCount": "120" } ] }, "SchoolYear": "2020" }
```
`FileCount` = received documents, `MissingFileCount` = not received; `Notes` absent when NULL.

### c) Service logic
`Svc:57-79`; same table as endpoint 1.

### d) Procedure
`Diocese.scholarship_getDonorListPage`: per donor of angel students (`o.DioId = @DioceseID`, program 3, `Amount != 0`) counts students and documents; **inner join to `StudentDocument`**, so a donor whose students have no document row is not listed; a second insert adds active donors of `sd.DioceseID = @DioceseID` with 0 students, which `WHERE d.Students > 0` then drops (dead code).

**Diocese restriction: restricted** (`o.DioId`, `sd.DioceseID`).

### e) Size
Not paged. 240 donors with documents in diocese 24 for 2020 (440 donors in all): far over 2,033 characters -> **500 on real data**.

## 3. `GET api/v1/Scholarship/GetFileListPage`

### a) Parameters
`Ctl:81-86`: none besides the token context.

### b) `resultData`
```json
{ "Files": { "ScholarshipFile": [ { "ID": "12", "Name": "All About Me Essay", "TemplatePath": "Scholarship File Templates\\All About Me Essay Template.pdf", "Hidden": "0" } ] } }
```
`TemplatePath` absent when none; `Hidden` = `Document.HiddenFromFamiy`.

### c) Service logic
`Svc:87-109`; same table as endpoint 1.

### d) Procedure
`Diocese.scholarship_getFileListPage`: `Document` of category 1 with `d.DioceseID = @DioceseID`, all (also inactive), ordered by `SortOrder`. **Restricted.**

### e) Size
21 `Document` rows in all (10 for diocese 24, 11 for 177). Measured page for diocese 24: 1,782 characters, just under the 2,033 cut; three more documents would break it.

## 4. `GET api/v1/Scholarship/GetStudentDetailsPage`

### a) Parameters
`Ctl:96-101`: `studentId` `[FromQuery] int` = the **`ScholarshipStudentID`** (repository parameter `@ScholarshipStudentID`, `Repo:102-110`; 0 -> `NULL`). React sends the `studentId` URL value, which is the list row `ID` (`pages/ScholarshipStudentListPage.tsx:130`).

### b) `resultData`
```json
{ "SchoolYear": "2020",
  "Student": { "FirstName": "Jane", "LastName": "Doe", "ID": "908103", "Amount": "1500.0000",
    "Donor": { "Name": "Smith Family", "ID": "167" },
    "Files": { "StudentScholarshipFile": [ { "ID": "5512", "ReceivedDateTime": "2020-10-01T10:11:12", "Name": "Easter Letter", "AcceptedFormat": ".pdf, .jpg, .jpeg, .png", "DocumentID": "17" } ] } } }
```
`Student.ID` = **user id**; `Files[].ID` = `StudentDocumentID`. A foreign or unknown id gives `{ "SchoolYear": "2020" }` (or `null` when the id does not exist at all), HTTP 200.

### c) Service logic
`Pages:19-28` -> `LoadXmlPageAsync` (`Pages:479-501`): same table as endpoint 1. The error log reuses the student-list template with one argument for four placeholders.

### d) Procedure
`Diocese.scholarship_getStudentDetailsPage`: `@SchoolYear` is read from `ScholarshipStudent` **without a diocese check** (def. line 28-30), then the student block requires `ss.ScholarshipStudentID = @ScholarshipStudentID AND o.DioID = @DioceseID AND ScholarshipProgramID = 3`. Files: every `StudentDocument` of the user for that year (all categories).

**Diocese restriction: restricted** for the student; only the school year of a foreign `ScholarshipStudentID` leaks.

### e) Size
One student. Measured on the 692 angel students of diocese 24 for 2020: page length 1,120-2,725 characters, average 2,127; **534 of 692 (77%) exceed 2,033 and return 500.**

## 5. `GET api/v1/Scholarship/GetDonorDetailsPage`

### a) Parameters
`Ctl:112-117`: `donorId` `[FromQuery] int` (`@ScholarshipDonorID`), `schoolYear` `[FromQuery] int` = 0 (-> `NULL`, `Repo:119-128`). React sends both from the URL (`pages/ScholarshipDonorDetailsPage.tsx:46-71`).

### b) `resultData`
```json
{ "Donor": { "Name": "Smith Family", "InternalID": "6239", "Notes": "...", "ID": "167",
  "Students": { "ScholarshipStudent": [ { "FirstName": "Jane", "LastName": "Doe", "ID": "35249", "Amount": "1500.0000",
    "Files": { "StudentScholarshipFile": [ { "ReceivedDateTime": "2020-10-01T10:11:12", "Name": "Easter Letter" } ] } } ] } } }
```
**No `SchoolYear` is returned.** Student `ID` = `ScholarshipStudentID`. Without `schoolYear` the procedure compares with `NULL` and returns the donor with no students.

### c) Service logic
`Pages:38-48` -> `LoadXmlPageAsync`; same table as endpoint 1.

### d) Procedure
`Diocese.scholarship_getDonorDetailsPage`: donor `sd.DioceseID = @DioceseID AND sd.ScholarshipDonorID = @ScholarshipDonorID`; its angel students of the year (any amount, also 0) through `dbo.UsersSimple`, **not checked against the diocese** (a student of another diocese linked to the donor would be listed).

**Diocese restriction: restricted** (donor id fenced by `sd.DioceseID`).

### e) Size
Up to 146 students for one donor in one year (donor 167, 2020): **500** for any donor with more than a handful of students.

## 6. `GET api/v1/Scholarship/GetManualUpdatePage`

### a) Parameters
`Ctl:126-131`: none (`@SiteLoginID` is passed, `Repo:136-144`, and unused).

### b) `resultData`
`{ "SchoolYear": "2026" }` (month 9-12 -> this year, else previous).

### c) Service logic
`Pages:56-64`; same table as endpoint 1 (never long enough to be cut).

### d) Procedure
`DioceseNew.scholarship_getManualUpdatePage` (`StroredProc:221`): computes the year only. No id; n/a.

### e) Size
Constant.

## 7. `GET api/v1/Scholarship/SearchStudents`

### a) Parameters
`Ctl:143-148`.

| Name | Binding | C# type | Sent by React |
|---|---|---|---|
| `schoolYear` | `[FromQuery]` | `int` | selected radio year |
| `searchTerm` | `[FromQuery]` | `string`, implicitly required | typed text, only from 3 characters (`pages/ScholarshipManualUpdatePage.tsx:129-153`) |
| `isScholarship` | `[FromQuery]` | `int` = 0 | `0` for "add", `1` for "remove" |

### b) `resultData`
**Built in C# (camelCase), an array:** `[ { "id": "908103", "text": "Doe, Jane : 05/03/2012 : 908103 : D-1234 : St. Mary" } ]` (`Pages:87-89`). `text` = `FullName : DOB(MM/DD/YYYY) : user id : DioceseUserID or "(none)" : OrganizationName`.

### c) Service logic
`Pages:75-99`.

| Case | statusCode / message | HTTP |
|---|---|---|
| missing/empty `searchTerm` | ProblemDetails (model validation) | 400 |
| diocese/site login <= 0 or blank term | 400 / BadRequest | 400 |
| matches, page <= 2,033 characters | 200 / "Success" | 200 |
| **no match** (empty page -> parser throws, finding 7 of the common part) | 500 | 500 |
| more than ~15 matches (page cut) | 500 | 500 |

### d) Procedure
`DioceseNew.scholarship_getStudentSearchPage` (`StroredProc:222`), `@DioceseID`, `@SiteLoginID` (unused), `@SchoolYear`, `@SearchString VARCHAR(100)`, `@IsScholarship BIT` (the C# int is converted). Term of 2 characters or fewer -> no result; numeric term (`ISNUMERIC`) -> exact user id (non-integer numerics such as `1e5` -> conversion error -> 500); otherwise `FullName LIKE @SearchString + '%'` (wildcards not escaped). Filters `o.DioId = @DioceseID AND Permission = 3`, and "has / has no `ScholarshipStudent` row in that year" by `@IsScholarship`. A student with several rows in the year appears several times. No `TOP`.

**Diocese restriction: restricted.**

### e) Size
Unbounded: 90,803 students (Permission 3) in diocese 24. In practice cut at 2,033 characters (-> 500).

## 8. `GET api/v1/Scholarship/DownloadFileTemplate`

### a) Parameters
`Ctl:158-166`: `documentId` `[FromQuery] int`. React sends the row id and its own file name (`services/scholarshipService.ts:231-242`, `pages/ScholarshipFileListPage.tsx:25-31`).

### b) Response
File: `File(content, "application/force-download", fileName)` -> `Content-Disposition: attachment; filename=...; filename*=UTF-8''...`, `fileName` = `Document.Name` + extension of `TemplatePath` (`Svc:117-130`). Blob container `diocese-{dioceseId}`, blob name = `TemplatePath`.

### c) Service logic
No validation, no try/catch. Details via `GetFileDetailsAsync` (`Svc:327-331`, `Parser:54-75`).

| Case | HTTP |
|---|---|
| found, `TemplatePath` set | 200 file |
| found, no `TemplatePath` | 404 empty (`NotFound()`) |
| unknown/foreign id, or diocese 0 (no token at HEAD) | **500** (`GlobalException` JSON with the exception text), see common finding 7 |
| blob missing / storage error | 500 with exception text |

### d) Procedure
`[Diocese].[scholarship_getFileDetailsPage]` (`StroredProc:217`): `d.DioceseID = @DioceseID AND d.DocumentID = @DocumentID`, category 1. **Restricted** (and the container is per diocese).

### e) Size
One blob (templates on the dev copy: 8 for diocese 24).

## 9. `GET api/v1/Scholarship/DownloadStudentFile`

### a) Parameters
`Ctl:177-185`: `studentId` `[FromQuery] int`, `studentDocumentId` `[FromQuery] int`. **The service passes `studentId` as `@UserID`** (`Pages:108-118, 464-468`), i.e. it must be the student's **user id**, but React sends the `ScholarshipStudentID` from the URL (`pages/ScholarshipStudentDetailsPage.tsx:61, 146-149`), so from the UI **the lookup never matches**.

### b) Response
File `application/force-download`, name = `Path.GetFileName(CurrentPath)` (`StudentDoc:37-49`; works only on Windows, the stored path uses `\`). Container `[demo-]angel-program-{StudentDocument.SchoolYear}`, blob `{Last}.{First}.{UserID}\{Document.Name}{ext}` (e.g. `Feustel.Aurora.908103\End of Year Letter.pdf`). React passes no file name; without exposed `Content-Disposition` a cross-origin browser saves it as `download` (no extension).

### c) Service logic
No validation, no try/catch. No row (wrong/foreign ids, diocese 0) -> 404 empty; row without `FilePath` -> 404; blob error -> 500 with exception text.

### d) Procedure
`Diocese.scholarship_getUploadDocumentPage` (`StroredProc:223`): `sd.StudentDocumentID = @StudentDocumentID AND sd.UserID = @UserID AND o.DioID = @DioceseID`; returns `Path`, `SchoolYear`, `CurrentPath` (= `FilePath`). **Restricted** (the shared container is reachable only through a path read from a diocese-checked row).

### e) Size
One blob; 10,621 `StudentDocument` rows have a file (19,404 rows, 1,764 students).

## 10. `GET api/v1/Scholarship/DownloadEnrollmentVerificationExport`

### a) Parameters
`Ctl:195-213`: `schoolYear` `[FromQuery] int`. React: menu buttons for the current and next school year (`components/ScholarshipMenu.tsx:120-141`).

### b) Response
`.xlsx` (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`), name `{Y}_{Y+1}_EnrollmentVerificationExport_MM-dd-yyyy.xlsx` (`Pages:143-149`), one sheet `Data` built by `ReportExcelExportBuilder.BuildXlsx` (`Import:219-236`); header row = procedure column names; empty result -> only the 21 fixed headers (`Import:43-66`). Response header `X-Export-Row-Count`.

Columns: `OptionCID`, `FACTSStudentID` (`ExternalApplicationStudentID`), `DioceseID` (**actually `DioceseUserID`**), `FirstName`, `LastName`, `GradeLevel`, `School`, `Gender`, `StudentType` (Prospect/Student), `IsActive` (Yes/No/''), `DisabledDate`, `DisabledReason`, `DisabledExplaination`, `CurrentAward` (program names), `CurrentAwardAmount`, `PreviousAwards` (`[YYYY-YYYY : program : $amount]`), `RecordsAtOtherSchools` (other users with the same `DioceseUserID` in the diocese and their years), `FirstAttendanceDate`, `LastAttendanceDate`, `DaysPresent`, `RegistrationDate`.

### c) Service logic
| Case | statusCode / message | HTTP |
|---|---|---|
| `schoolYear <= 0` | 400 / "School year is required." | 400 |
| diocese 0, exception, or empty workbook | 400 / "Unable to generate the enrollment verification export." | 400 |
| success | file | 200 |

### d) Procedure
`Diocese.scholarship_getEnrollmentExport` (`StroredProc:224`), `@DioceseID`, `@SchoolYear` (`Repo:197-204`, `QueryMultipleTableSetAsync`, 1 table). All `ScholarshipStudent` rows of the year (every program, also amount 0 and manual matches) for students with `o.DioId = @DioceseID`. Attendance comes from `dbo.getStudentSchoolAttendance` for **the school's current school year** (`System_getCurrentSchoolYearID`), not the requested year.

**Restricted.**

### e) Size
Not paged: 2,618-6,128 rows per year for diocese 24.

## 11. `GET api/v1/Scholarship/DownloadDonorPdf`

### a) Parameters
`Ctl:225-233`.

| Name | Binding | C# type | React |
|---|---|---|---|
| `groupName` | `[FromQuery]` | `string`, implicitly required | `First`/`Second`/`Third`/`Fourth` |
| `scholarshipDonorId` | `[FromQuery]` | `int` = 0 | donor id |
| `schoolYear` | `[FromQuery]` | `int` = 0 | selected year |

### b) Response
PDF built with PdfSharp (`DonorFile:22-124`): page 1 `"{groupName} mailing for {donor name} {InternalID}"`; per student a title page `"{FirstName} {last initial}"`, then each received document of the group: PDF pages imported, images (System.Drawing, Windows only) rotated to portrait and scaled to 500 x 750 pt on an A4 page; an unreadable PDF gets a red error page "Error adding document for ...". Name `{letters of donor name} {InternalID}.pdf`, content type `application/force-download`. Blobs read from `[demo-]angel-program-{schoolYear}`.

### c) Service logic
`Svc:140-151`, no validation, no try/catch: only the **first donor** of the result is used.

| Case | HTTP |
|---|---|
| missing `groupName` | 400 ProblemDetails |
| donor found | 200 PDF |
| donor not found / foreign / id 0 / diocese 0 | **500** (empty page, common finding 7), not 404 |
| page over 2,033 characters (donor with many students) | 500 |
| image blob missing | 500 for the whole PDF (download is outside the try) |

### d) Procedure
`Diocese.scholarship_getDonorFilesPage` (`StroredProc:218`), `@DioceseID`, `@GroupName VARCHAR(50)` (empty -> all groups, unreachable through the API), `@ScholarshipDonorID` (0 is passed as 0, not NULL, so "all donors" is unreachable), `@SchoolYear`. Donor `sd.DioceseID = @DioceseID`; its angel students with `Amount != 0`; received documents with `d.GroupName = @GroupName`.

**Restricted** (donor fenced; the donor's students are not re-checked against the diocese).

### e) Size
One donor, up to 146 students and hundreds of blobs per call, all in memory.

## 12. `GET api/v1/Scholarship/DownloadDonorZip`

### a) Parameters
`Ctl:245-253`, same as endpoint 11.

### b) Response
`application/force-download`, name `{letters} {InternalID}.zip` (`"donor files.zip"` when the id is 0, unreachable). **The archive is always empty** (`DonorFile:135-195`: PDF entries and converted image entries are commented out), yet every non-PDF blob is downloaded and rendered.

### c) Service logic
`Svc:161-172`; same cases as endpoint 11 (a missing blob -> 500).

### d) Procedure
Same as endpoint 11. **Restricted.**

### e) Size
As endpoint 11.

## 13. `POST api/v1/Scholarship/SaveDonorDetails`

### a) Body
`Ctl:267-273`, `[FromBody] SaveDonorDetailsRequest` (`DTOs/SaveDonorDetailsRequest.cs:8-24`).

| Property | Type | Rule | React sends |
|---|---|---|---|
| `DonorId` | `int` | service: > 0 | `donorId: Number(...)` |
| `DonorName` | `string` (= "") | implicitly required (ProblemDetails on ""), trimmed | `donorName` (max 200 in the form) |
| `Notes` | `string?` | blank -> NULL | `notes` ("" when empty; max 800 in the form) |

`InternalID` is not editable.

### b) `resultData`
None (`null`).

### c) Service logic
`Pages:177-205`: diocese/site login/donor <= 0 or blank name -> 400 BadRequest; then the update, which **always reports 204 / "No record found." (HTTP 204 empty)**, common finding 4; exception -> 500. React shows "Saved successfully.".

### d) Procedure
`Diocese.scholarship_updateDonorDetails` (`StroredProc:227`): `@Name VARCHAR(100)`, `@Notes VARCHAR(1000)` (the column is `varchar(200)`; names over 100 characters are cut silently), `UPDATE ... WHERE sd.DioceseID = @DioceseID AND sd.ScholarshipDonorID = @ScholarshipDonorID`, inside a transaction. **Restricted.**

### e) Size
One row (longest name on the dev copy 56, notes 115).

## 14. `POST api/v1/Scholarship/InsertStudent`

### a) Body
`Ctl:283-289`, `InsertScholarshipStudentRequest` (`DTOs/InsertScholarshipStudentRequest.cs:8-24`): `SchoolYear int` (> 0), `StudentId int` (user id, > 0), `ExternalApplicationStudentId string` (implicitly required, trimmed; procedure `VARCHAR(50)`). React (`pages/ScholarshipManualUpdatePage.tsx:155-186`): selected year, the search result `id`, "FACTS Student ID".

### b) `resultData`
None.

### c) Service logic
`Pages:216-247`: ids <= 0 or blank FACTS id -> 400 BadRequest; success -> 200 / "Saved Successfully."; any SQL error, **including "Student could not be found."**, -> 500 / InternalServerError text.

### d) Procedure
`Diocese.scholarship_insertStudent` (`StroredProc:229`): `RAISERROR 'Student could not be found.'` unless the user is in `StudentsAndProspects` with `o.DioId = @DioceseID`; then `INSERT dbo.ScholarshipStudent (UserID, SchoolYear, ExternalApplicationStudentID)` with **no program, no amount, no duplicate check** (`@SiteLoginID` unused). The new row is therefore not on the Student List (program 3 / amount filter), but appears in the enrolment export and in the "remove" search. **Restricted** (existence check); `schoolYear` not validated.

### e) Size
One row.

## 15. `POST api/v1/Scholarship/RemoveStudent`

### a) Body
`Ctl:299-305`, `RemoveScholarshipStudentRequest`: `SchoolYear int`, `StudentId int` (user id). React: selected year and the "remove" search result.

### b) `resultData`
None.

### c) Service logic
`Pages:257-288`: <= 0 -> 400; success -> 200 / "Deleted Successfully."; "Student could not be found." -> 500. No confirmation in the UI.

### d) Procedure
`Diocese.scholarship_deleteStudent` (`StroredProc:230`): same diocese check, then `DELETE dbo.ScholarshipStudent WHERE UserID = @StudentID AND SchoolYear = @SchoolYear` — **every program row of that year** (awards imported from the Excel file too), and the student's `StudentDocument` rows stay. **Restricted.**

### e) Size
All rows of one student and year.

## 16. `POST api/v1/Scholarship/UploadFileTemplate`

### a) Form
`Ctl:316-334`, `multipart/form-data`: `documentId` `[FromForm] int`, `templateFile` `IFormFile?`. React: `documentId`, `templateFile` (`services/scholarshipService.ts:206-219`), no `accept` filter on the input.

Controller checks: no/empty file -> 400 "Template file is required."; extension not in `.png .pdf .jpg .jpeg .doc .docx .xls .xlsx .txt` (`Ctl:16-19`, case-insensitive, name only, no content check) -> 400 "Unsupported file type.".

### b) `resultData`
None.

### c) Service logic
`Svc:187-233`: ids <= 0 -> 400; document details (unknown/foreign id -> **500**, common finding 7); delete old blob (fire-and-forget); upload `Scholarship File Templates\{Document.Name} Template{ext}` to `diocese-{dioceseId}`; update path -> **always HTTP 204** (common finding 4). React: "Template uploaded successfully.".

### d) Procedures
Read `[Diocese].[scholarship_getFileDetailsPage]`; write `[DioceseNew].[scholarship_updateDocumentTemplate]` (`StroredProc:231`): `UPDATE Document SET TemplatePath WHERE d.DioceseID = @DioceseID AND d.DocumentID = @DocumentID`. **Restricted.**

### e) Size
One blob, max 30,000,000 bytes (Kestrel default).

## 17. `POST api/v1/Scholarship/UploadStudentFile`

### a) Form
`Ctl:346-364`: `studentId` `[FromForm] int` (**used as user id**), `studentDocumentId` `[FromForm] int`, `file` `IFormFile?`. Checks: no file -> 400 "File is required."; extension not `.png .pdf .jpg .jpeg` (`Ctl:24-27`) -> 400 "Unsupported file type.". React sends the `ScholarshipStudentID` as `studentId` (`pages/ScholarshipStudentDetailsPage.tsx:121-125`) and checks the same four extensions ("Please select a PNG, PDF, JPG, or JPEG file.").

### b) `resultData`
None.

### c) Service logic
`Pages:300-338`: ids <= 0 -> 400; no matching `StudentDocument` -> 204 "No record found."; else delete the old blob (fire-and-forget), upload `{Path}{ext}`, update -> **always HTTP 204**. With the id React sends, the lookup never matches, so nothing is stored, yet the UI shows "File uploaded successfully.".

### d) Procedures
Read `Diocese.scholarship_getUploadDocumentPage`; write `[DioceseNew].[scholarship_updateDocument]` (`StroredProc:226`): sets `FilePath = @Path`, `ReceivedDateTime` = school-local now (`System_getCurrentSchoolDateTime`), `WHERE sd.StudentDocumentID AND sd.UserID AND o.DioID = @DioceseID`. **Restricted.**

### e) Size
One blob, 30 MB limit.

## 18. `POST api/v1/Scholarship/UploadScholarshipData`

### a) Form
`Ctl:374-399`: `scholarshipFile` `IFormFile?` (no `[FromForm]`, bound from the form by name). React (`services/scholarshipService.ts:300-332`): `.xlsx` only (`isScholarshipUploadFile`), posted as a blob request.

Expected columns (`Import:13-33`, header cells reduced to letters only by `[^a-zA-Z]`; the first non-empty row is the header; **one** expected column may be missing): `StudentInternalID`, `StudentName`, `Donorname`, `DonorID`, `TeddyForstmannReturning`, `BishopsScholarshipReturning`, `DOBScholarshipReturning`, `EvangelizationScholarshipReturning`, `AngelReturning`, `NIAFNatlItalianAmericanFoundRet`, `TriStateItalianAmericanCongress`, `TeddyForstmannNewKOnly`, `TeddyForstmannNewGrades`, `TeacherScholarshipNew`, `EvangelizationScholarship`, `DOBNew`, `AngelNew`, `SchoolYear`. The template `templates/ScholarshipUploadTemplate.xlsx` has exactly these headers and one sample row (`c123456`, "Smith, John", "Smith Family", 6239, AngelNew 1500, SchoolYear 2025); no screen links it. Unknown columns are passed through; repeated `ApplicantAddress` columns are numbered. Cells are read with BSoft.XlsxForge (`Import:75-175`) into a `DataSet("applicants")` / table `applicant` and written as XML.

### b) Response
`.xlsx`, name `{dioceseId}_scholarship_upload_{guid}.xlsx` (`Pages:438`). Sheet names prepared: "UNMATCHED STUDENTS", "DUPLICATE STUDENTS", "UNMATCHED SCHOOLS", "PARTIALLY MATCHED STUDENTS", "MATCHED AND IMPORTED" (`Import:182-212`), but `QueryMultipleTableSetAsync(..., 1)` (`Repo:217-225`) reads one table and the procedure returns one, so the file has **only "UNMATCHED STUDENTS"**: columns `OptionCUserID, StudentName, StudentInternalID, SchoolYear, DonorID, DonorName, TeddyForstmannAmount, TeacherAmount, EvangelizationAmount, BishopsAmount, DOBAmount, AngelAmount, NIAFAmount, TriStateAmount`, one row per unmatched line (blank sheet without headers when all matched). React downloads it (name from `Content-Disposition`, fallback `scholarship-import-results.xlsx`) and toasts "Your file has been uploaded and a results file should download now.".

### c) Service logic
`Pages:421-451`. **No check of diocese or site login.**

| Case | statusCode / message | HTTP |
|---|---|---|
| no/empty file | 400 / "Scholarship file is required." | 400 |
| no used range | 400 / "The uploaded file does not contain a worksheet." | 400 |
| no header row | 400 / "The uploaded file does not contain a header row." | 400 |
| more than one expected column missing | 400 / "The uploaded file does not match the required scholarship template. Please verify the column headers and try again." | 400 |
| unreadable file | 400 / "Unable to read the uploaded file. Please use a valid Excel .xlsx file." | 400 |
| no XML | 400 / "The uploaded file does not contain any scholarship data to import." | 400 |
| SQL error (bad amount, bad year...) | 400 / "Unable to process the uploaded scholarship file. Please try again later." | 400 |
| success | results file | 200 |

React shows any error as a warning toast with the API text (fallback "The uploaded file does not match the required scholarship template. Please check the file format and try again.").

### d) Procedure
`Diocese.scholarship_importScholarshipStudents` (`StroredProc:225`), `@DioceseID`, `@SiteLoginID` (unused), `@ApplicantXml XML`. No transaction. Steps (def. lines):
1. Parse rows (66-81); `SchoolYear` = first 4 characters. Amounts summed per program. **The procedure reads `TeddyForstmannNewGrades18` and `EvangelizationScholarshipNew`, which the C# never writes** (`TeddyForstmannNewGrades`, `EvangelizationScholarship`), so the Teddy Forstmann and Evangelization sums are always NULL.
2. Insert donors (`InternalID` = `DonorID`, `Name` = `Donorname`) of rows with `AngelAmount > 0` not yet in `ScholarshipDonor` for `@DioceseID` (85-100).
3. **Match students only by `StudentInternalID` = `c{user id}`** against `StudentsAndProspects`, **with no diocese, school or name check** (104-109). Other rows stay unmatched.
4. Build one row per program 1-8 per matched student (113-160); "unawarded" = all amounts 0 (never true because of the NULL sums, step 1).
5. Update existing `ScholarshipStudent` rows of the same user/year/program: amount, donor (looked up in `@DioceseID`), program NULL when amount <= 0 (190-199) — **programs 5 and 6 get amount NULL and program NULL** because of step 1.
6. Insert awarded rows (203-213); insert unawarded placeholders (216-222); delete NULL-program rows of users with an award (225-230) — this removes the rows nulled in step 5 and **rows added by InsertStudent** for those students; delete duplicate NULL-program rows (233-245).
7. Insert the diocese's active category-1 documents (by `GradeLevelIDs`) as `StudentDocument` rows for angel awards when the student has no document row that year (249-268).
8. Return the unmatched rows (271-273).

The richer procedures `Diocese.scholarship_getStudentMatchingResults` and `Diocese.scholarship_insertMatchedStudents` (matching by name, school, duplicates; the source of the four other sheet names) exist on the database but are not called.

**Diocese restriction: NOT restricted.** Any user id written as `c{id}` is matched in every diocese; its `ScholarshipStudent` rows (all programs) are updated, inserted or deleted, and `StudentDocument` rows of this diocese's documents are attached to it. At HEAD the action runs without a token with diocese 0 (no validation): donors cannot be inserted (FK to `Diocese`), but a file without donor ids still changes students of any diocese.

### e) Size
No row limit; the whole workbook and its XML are held in memory; 30 MB request limit.

## 19. `DELETE api/v1/Scholarship/RemoveFileTemplate`

### a) Parameters
`Ctl:413-418`: `documentId` `[FromQuery] int`. React: row id, only when a template exists, **no confirmation** (`pages/ScholarshipFileListPage.tsx:99-114`).

### b) `resultData`
None.

### c) Service logic
`Svc:242-278`: ids <= 0 -> 400; details (unknown/foreign -> 500); delete blob (fire-and-forget); set path NULL -> **always HTTP 204**. React: "Template removed successfully.".

### d) Procedure
`[DioceseNew].[scholarship_updateDocumentTemplate]` with `@TemplatePath = NULL` (NULL stays NULL). **Restricted.**

### e) Size
One row, one blob.

## 20. `DELETE api/v1/Scholarship/RemoveStudentFile`

### a) Parameters
`Ctl:429-434`: `studentId` `[FromQuery] int` (**user id**), `studentDocumentId` `[FromQuery] int`. React sends the `ScholarshipStudentID`, no confirmation.

### b) `resultData`
None.

### c) Service logic
`Pages:348-375`, **no input validation**: delete the blob when the row is found, then update with `@Path = NULL` -> **always HTTP 204**. React: "File removed successfully.".

### d) Procedure
`[DioceseNew].[scholarship_updateDocument]`: `ReceivedDateTime = CASE WHEN @Path = '' THEN NULL ELSE now END` — with `NULL` the test is unknown, so **the document is marked received now with no file** (the blob is gone). **Restricted** (`o.DioID`).

### e) Size
One row.

## 21. `DELETE api/v1/Scholarship/RemoveStudentRequirement`

### a) Parameters
`Ctl:445-450`: `studentId` (user id), `studentDocumentId`, both `[FromQuery] int`. React: confirmation dialog, then the `ScholarshipStudentID` as `studentId`.

### b) `resultData`
None.

### c) Service logic
`Pages:385-412`, no input validation: delete blob, delete row -> **always HTTP 204**. React: "Requirement removed successfully.".

### d) Procedure
`Diocese.scholarship_deleteDocumentRequirement` (`StroredProc:228`): `DELETE StudentDocument WHERE StudentDocumentID AND UserID AND o.DioID = @DioceseID`. **Restricted.**

### e) Size
One row.

---

## Screen: Scholarship menu (shared)

`components/ScholarshipMenu.tsx:30-158`, shown on every scholarship page: buttons "Student List" (`/student-list?schoolYear=`), "Donor List" (`/donor-list?schoolYear=`), "File List", "Scholarship Upload", "{Y} Enrollment Verification" and "{Y+1} Enrollment Verification" (Y = current school year, month >= 9; label "Downloading..." while busy), "Manual Update". Export toasts: "No enrollment records found for {Y}-{Y+1}. Downloaded an empty export with column headers." when the row count is 0, else "Enrollment verification export downloaded ({n} records)."; error "Unable to download enrollment verification export.". `ScholarshipYearSwitcher` (`:166-206`): links "{Y-1} - {Y}" | **"{Y} - {Y+1}"** | "{Y+1} - {Y+2}".

Routes (`routes/index.tsx:12-50`, inside `AuthGate`, root paths): `student-list` (gated), `student-details`, `donor-list`, `donor-details`, `file-list`, `scholarship-upload`, `manual-update`. No menu entry in the React code; the paths match the legacy DMS menu `RoutingUrl`.

## Screen: Student List (`/student-list`)

`pages/ScholarshipStudentListPage.tsx`. Gate: permission `5024` present and `5023` = "1", else redirect to the landing page. Document title and card "Scholarship Student List"; heading "{Y} Student List"; menu + year switcher; year in the URL (`?schoolYear=`). Call GetStudentListPage. Loader "Loading scholarship students..."; error toast (API text or "Unable to load scholarship student list."). Grid (client side, `REPORT_DATA_TABLE_DEFAULTS`, initial sort Name asc, export Excel/print, file `scholarship-student-list`, empty "No data available"):

| Header | Field |
|---|---|
| OptionC ID | `OptionCID` |
| Name | `LastName, FirstName`; link `/student-details?studentId={ID}` |
| School | `OrganizationName` |
| Grade Level | `GradeLevel` |
| Enrolled? | "No" when `LoginDisabled` or `IsProspect`, else "Yes" |
| Family Phone | `FamilyPhone` |
| Family Email | `FamilyEmail` |
| Donor | `Donor.Name`; link `/donor-details?donorId={Donor.ID}&schoolYear={Y}` |
| Donor ID | `Donor.InternalID` |
| Amount | `Amount`, USD, right aligned |
| # Required | `RequiredFiles` |
| # Missing | `MissingFiles` |
| one column per `Documents.SelectOption` (header `Display`) | received date (MM/DD/YYYY) of the file with `ID = Value`, blank when not received, "Not Required" when absent |

## Screen: Student Details (`/student-details?studentId=`)

`pages/ScholarshipStudentDetailsPage.tsx`. Title "Scholarship Student Details"; menu (Student List active). Read-only fields: "School Year" (`{Y} - {Y+1}`), "Student Name" (`Last, First`), "Amount ($)" (USD), "Donor Name". Section "Student Files", note "Please note changes to the files below are saved automatically.". Loader "Loading student details..."; no id: "Student ID is required."; error toast "Unable to load scholarship student details.". Grid (no export, empty "No files required"):

| Header | Field |
|---|---|
| Name | `Files[].Name` |
| Accepted Types | `AcceptedFormat` |
| Received on | `ReceivedDateTime` (date and time) |
| File | links "Upload New File" (hidden input, `accept=".png,.pdf,.jpg,.jpeg"`), when received "Download File" and "Remove File", always "Remove Requirement" |

Upload: client check of the 4 extensions ("Please select a PNG, PDF, JPG, or JPEG file."), no size check; toasts "File uploaded successfully." / "Unable to upload file.". Download error "Unable to download file.". Remove File: no confirmation, "File removed successfully." / "Unable to remove file.". Remove Requirement: dialog "Remove Requirement" / `Are you sure you want to remove requirement for "{name}"?` Yes/No, then "Requirement removed successfully." / "Unable to remove requirement.". All four actions send the `ScholarshipStudentID` where the API expects the user id. Link "Back to Student List".

## Screen: Donor List (`/donor-list`)

`pages/ScholarshipDonorListPage.tsx`. Title "Scholarship Donor List"; heading "{Y} Donor List"; menu + year switcher. Loader "Loading scholarship donors..."; error "Unable to load scholarship donor list.". Grid (sort Donor Name asc, export Excel/print `scholarship-donor-list`):

| Header | Field |
|---|---|
| Donor Name | `Name`; link `/donor-details?donorId={ID}&schoolYear={Y}` |
| ID | `InternalID` |
| Assigned Students | `StudentCount` |
| Total Files | `FileCount` (received only) |
| Notes | `Notes` |
| Files | for "1st/2nd/3rd/4th Mailing" (`First`..`Fourth`): links "PDF" and "ZIP" (DownloadDonorPdf/Zip); error "Unable to download donor files." |

`MissingFileCount` is not shown.

## Screen: Donor Details (`/donor-details?donorId=&schoolYear=`)

`pages/ScholarshipDonorDetailsPage.tsx`. Title "Scholarship Donor Details"; menu (Donor List active). Buttons "Download 1st Mailing".."Download 4th Mailing" (PDF; **always disabled**, they require a school year > 0 and the page takes it from the response, which has none). Form (mandatory indicator):

| Label | Control | Rules |
|---|---|---|
| Donor Name | text, required | max 200 (API cuts to 100); blank -> toast "Donor name is required." |
| Internal ID | text, read-only/disabled | |
| Notes | text (single line) | max 800 |

Buttons "Save" (toast "Saved successfully." / "Unable to save donor details.") and "Cancel" (`/donor-list`, without year since the year is 0). Heading "Students" (year suffix never shown). Grid (no export, empty "No students found"): "Name" (`Last, First`, link `/student-details?studentId={ID}`), "Files" (each file name with a green check when received, red "!" otherwise), "Amount" (USD). No donor id: "Donor ID is required.".

## Screen: File List (`/file-list`)

`pages/ScholarshipFileListPage.tsx`. Title "Scholarship File List"; heading "File List"; menu. Loader "Loading scholarship files..."; error "Unable to load scholarship file list.". Grid (sort Name, export Excel/print `scholarship-file-list`): "Name", "Hidden From Family" (Yes/No), "Template": "Upload New Template" (hidden file input, **no type filter**; the API allows 9 extensions), and when a template exists "Download Template" (file name `{Name}{ext}`) and "Delete Template" (**no confirmation**). Toasts: "Template uploaded successfully." / "Unable to upload template.", "Unable to download template.", "Template removed successfully." / "Unable to remove template.". Documents cannot be added, renamed, hidden or reordered anywhere in the app.

## Screen: Scholarship Upload (`/scholarship-upload`)

`pages/ScholarshipUploadPage.tsx`. Title "Scholarship Upload"; menu. Drop zone "Drop files here or click to upload", text "Upload your applicant Excel file that will produce a matching results file.", "Excel files only (.xlsx)", button "Choose File" (`accept=".xlsx,..."`). Client check: name ends `.xlsx` or the xlsx MIME type, else toast "Only Excel .xlsx files are supported for scholarship upload."; no size check. While uploading: loader "Your file is processing. Please be patient.". Success toast "Your file has been uploaded and a results file should download now."; failure: warning toast with the API message. A result file whose name contains `_scholarship_upload_error_` (never produced by this API) triggers "Sorry, but something happened that we didn't expect. Please check the format of your upload file.". The bundled template is not offered for download.

## Screen: Manual Update (`/manual-update`)

`pages/ScholarshipManualUpdatePage.tsx`. Title "Manual Update"; menu (Manual Update active); mandatory indicator. Radio group "Modify Students For" (required): `{Y}-{Y+1}` and `{Y+1}-{Y+2}` from GetManualUpdatePage, default the second; changing it clears the fields. Loader "Loading manual update..."; error "Unable to load scholarship manual update page.".

- Section "Add a Scholarship Student Match", note "Search for a student to add in the format of [Last Name, First Name].": "Student" (server-side dropdown, required, placeholder "Please enter 3 or more characters", search placeholder "Search students...", min 3 characters, SearchStudents with `isScholarship=0`), "FACTS Student ID" (text, required, 1-50, placeholder "Enter FACTS Student ID"). Button "Add this Student" ("Saving..."); toasts "Saved successfully." / API text or "Sorry, unable to save.".
- Section "Remove a Match Scholarship Student", note "Search for a student to remove in the format of [Last Name, First Name]. This should only be used when a student was matched incorrectly during the scholarship import process.": "Student" (same dropdown, `isScholarship=1`). Button "Remove this Student" ("Removing..."), **no confirmation**; toasts "Student removed successfully." / "Sorry, unable to remove student.".

---

## Findings

### Security

1. **UploadScholarshipData is not restricted to the diocese** and must be removed from the allow-list or fenced: the import matches `c{user id}` against every student of every diocese and updates, inserts and deletes their `ScholarshipStudent` rows (all eight programs) and attaches `StudentDocument` rows. At HEAD it needs no token at all (diocese 0 is not rejected); with the uncommitted change any signed-in diocese user can do it. A new implementation must match only students of the caller's diocese (and sharing schools) and run in one transaction.
2. Every other id the client sends is fenced by the token's diocese in SQL (table below). The diocese and site login come from the token (`ICurrentUserService`), never from the request — the only controller in the inventory so far that does this.
3. **No server-side permission**: the student-list gate (5024/5023) is client-side only; all 21 actions are open to any diocese token. The new service needs a right per action (view, edit donors, manage templates, upload, manual update).
4. **Exception text returned to the client** by the download actions (`GlobalExceptionHandlerMiddleware`), including storage and configuration errors.
5. **Student file container is shared by all dioceses** (`angel-program-{year}`); access is safe only because blob names come from diocese-checked rows. The new service should store per diocese under its own `ApplicationFilePath` folder.
6. Uploads check only the extension of the client file name, not the content; no size limit besides Kestrel's 30 MB; templates accept `.doc/.docx/.xls/.xlsx/.txt`.
7. Minor leaks: GetStudentDetailsPage returns the school year of any `ScholarshipStudentID`; donor details and donor PDF list the donor's students without re-checking their diocese.
8. Search and export are unbounded PII (DOB, diocese user id, school; up to 90,803 students searchable; up to 6,128 export rows), `LIKE` wildcards unescaped.

| Endpoint | Verdict |
|---|---|
| GetStudentListPage | Restricted (`o.DioId`) |
| GetDonorListPage | Restricted (`o.DioId`, `sd.DioceseID`) |
| GetFileListPage | Restricted (`d.DioceseID`) |
| GetStudentDetailsPage | Restricted (`o.DioID`); school year of a foreign id leaks |
| GetDonorDetailsPage | Restricted (`sd.DioceseID`) |
| GetManualUpdatePage | No id (n/a) |
| SearchStudents | Restricted (`o.DioId`) |
| DownloadFileTemplate | Restricted (`d.DioceseID`, container per diocese) |
| DownloadStudentFile | Restricted (`sd.UserID` + `o.DioID`) |
| DownloadEnrollmentVerificationExport | Restricted (`o.DioId`) |
| DownloadDonorPdf | Restricted (`sd.DioceseID`) |
| DownloadDonorZip | Restricted (`sd.DioceseID`) |
| SaveDonorDetails | Restricted (`sd.DioceseID`) |
| InsertStudent | Restricted (existence check `o.DioId`) |
| RemoveStudent | Restricted (existence check `o.DioId`) |
| UploadFileTemplate | Restricted (`d.DioceseID`) |
| UploadStudentFile | Restricted (`o.DioID`) |
| **UploadScholarshipData** | **NOT restricted** (students matched in all dioceses; no check at all at HEAD) |
| RemoveFileTemplate | Restricted (`d.DioceseID`) |
| RemoveStudentFile | Restricted (`o.DioID`) |
| RemoveStudentRequirement | Restricted (`o.DioID`) |

### Defects

9. **XML pages cut at 2,033 characters** (`rows?.FirstOrDefault()`): Student List, Donor List, Donor Details, 77% of Student Details, any search with more than ~15 hits and the donor PDF/ZIP for larger donors answer 500 on real data. The module cannot have worked against diocese 24 data.
10. **Write actions always answer HTTP 204 empty** (`rowsAffected >= 0` with `SET NOCOUNT ON` -> -1): SaveDonorDetails, UploadFileTemplate, RemoveFileTemplate, UploadStudentFile, RemoveStudentFile, RemoveStudentRequirement; the UI shows success whether or not a row changed.
11. **Student file actions use the wrong id**: React sends the `ScholarshipStudentID`, the API expects the user id, so upload/remove silently do nothing (204 + success toast) and download is 404.
12. **RemoveStudentFile marks the document received** (`@Path = NULL` makes `ReceivedDateTime` = now) after deleting the blob.
13. **Import column mismatch**: the procedure reads `TeddyForstmannNewGrades18` and `EvangelizationScholarshipNew`, the C# writes `TeddyForstmannNewGrades` and `EvangelizationScholarship`; the two sums are NULL, existing Teddy Forstmann/Evangelization awards are nulled and then deleted, "unawarded" never triggers. The import has no transaction (partial writes on error) and also deletes manual matches (InsertStudent rows) of students with an award.
14. Import result workbook has only "UNMATCHED STUDENTS" (one table read; the other four sheet names are dead); a blank header cell shifts data columns (`Import:94-153`); blank rows become unmatched lines.
15. **Donor ZIP is always empty** but still downloads every image blob; donor PDF/ZIP for an unknown donor or id 0 is 500, not 404; "all donors" and "all groups" variants are unreachable.
16. **Donor Details never gets a school year** (procedure returns none): mailing buttons always disabled, "Cancel" loses the year; donor name above 100 characters cut silently (`@Name VARCHAR(100)` vs column 200, form max 200).
17. Empty XML in the parsers throws (`TryGetProperty` on `null`): a search with no hit and an unknown document id give 500.
18. InsertStudent: no duplicate check, no program/amount (row invisible on the Student List), "Student could not be found." surfaces as a generic 500. RemoveStudent deletes every program row of the year without confirmation.
19. Enrolment export attendance uses the school's current year, not the requested year; column `DioceseID` holds `DioceseUserID`.
20. Student list `RequiredFiles`/`MissingFiles` count report cards that the file columns hide; donor list ignores donors whose students have no document row; GetStudentListPage drops students without family or grade.
21. School-year default differs (procedures 8-12 vs manual update and React 9-12); `CloudFileStorage` create/delete not awaited; `Path.GetFileName` on `\` paths and `System.Drawing` work only on Windows; `Content-Disposition` and `X-Export-Row-Count` not exposed for CORS (file saved as `download`, row-count toasts never shown cross-origin); student-details error log uses the student-list template with the wrong argument count.

### Open questions

22. Is the Angel scholarship module still in use? On the dev copy the newest data is school year 2021 and only diocese 24 (and 73 in 2017) has data; program ids and names in SQL are diocese 24's. Migrate, migrate for diocese 24 only, or drop?
23. Should the import match by name/school/date of birth (as the unused `scholarship_getStudentMatchingResults` / `scholarship_insertMatchedStudents` do) and produce the five-sheet result file, instead of OptionC id only?
24. Which permission keys govern each action (the React gate uses 5024 "manage files" and 5023 "manage clergy" for the student list only)?
25. Where do the files go in the new system (per-diocese `ApplicationFilePath` folder vs the existing Azure containers), and do existing blobs need copying?
26. Should "Remove a Match" delete all program rows of the year or only the manual match, and should both manual actions ask for confirmation?
