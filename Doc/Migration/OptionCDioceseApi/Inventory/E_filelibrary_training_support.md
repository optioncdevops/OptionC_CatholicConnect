# Inventory E: File Library, Training, Certification Periods, Secure Message

Read-only analysis of 22 endpoints of the legacy OptionC Diocese API (`D:\Project\OptionC_React_SRC`) and the screens of the legacy React app `FrontEnd\diocese` that use them. Every path is relative to the legacy root.

- **Procedure texts:** read with `OBJECT_DEFINITION` (SELECT only) from the legacy copy `optionccom` on the dev SQL Server. None of the 22 procedures exists as a `.sql` file in the legacy repo.
- **Row counts** under "Size" come from SELECT COUNT queries on that copy.
- **Code state:** endpoints are described as the code reads them, including the uncommitted working-tree change in `OptionC.Diocese/Program.cs` (see "Differences from inventory C").

## Source files

| Short name | Path (relative to legacy root) |
|---|---|
| FileLibraryController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Administration/FileLibraryController.cs` |
| TrainingController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Administration/TrainingController.cs` |
| CertificationPeriodsController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Administration/CertificationPeriodsController.cs` |
| SecureMessageController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Support/SecureMessageController.cs` |
| FileLibraryService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Administration/FileLibraryService.cs` |
| TrainingService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Administration/TrainingService.cs` |
| CertificationPeriodsService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Administration/CertificationPeriodsService.cs` |
| SecureMessageService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Support/SecureMessageService.cs` |
| FileLibraryRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Administration/FileLibraryRepository.cs` |
| TrainingRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Administration/TrainingRepository.cs` |
| CertificationPeriodsRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Administration/CertificationPeriodsRepository.cs` |
| FileLibraryInputs | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/FileLibraryInputs.cs` |
| TrainingInputs | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/TrainingInputs.cs` |
| UpdateCertificationPeriodsRequest | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/CertificationPeriods/UpdateCertificationPeriodsRequest.cs` |
| SecureMessageInputs | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/SecureMessageInputs.cs` |
| FileLibraryPreviewData | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Output/FileLibraryPreviewData.cs` |
| StroredProc | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/StroredProc.cs`: Training `65-80`, FileLibrary `82-90`, CertificationPeriods `92-97` |
| SQLParams | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/SQLParams.cs`: Administration `66-101`, `Organization.DioceseID` `161`, `Organization.OrganizationID` `177`, FileLibrary `284-295` |
| Action names | `BackEnd/OptionC.Common/APIActionName.cs`: Diocese CertificationPeriods `2920-2924`, Training `2927-2941`, FileLibrary `2943-2951`, Support.SecureMessage `2702-2705` |
| DapperHandler | `BackEnd/OptionC.DBEngine/DapperHandler.cs` (`ExecuteAsync` `85-91`) |
| ResultArgsHandler / BaseController | `BackEnd/OptionCMicroservice/OptionC.Base/ResultArgsResult.cs`, `.../OptionC.Base/BaseController.cs` |
| TokenScopeMiddleware | `BackEnd/OptionCMicroservice/OptionC.Diocese/Middlewares/TokenScopeMiddleware.cs` (uncommitted) |
| ClientInfoMiddleware | `BackEnd/OptionCMicroservice/OptionC.Base/Middlewares/ClientInfoMiddleware.cs` (sets `ICurrentUserService.DioceseID` from the claim, `201-204`) |
| SMTP | `BackEnd/OptionC.Common/MailService/SMTPService.cs` (`SendMail` `75-168`, `FormatMailContent` `48-64`) |
| SISSessionRepository | `BackEnd/OptionC.Common/Services/SISSessionRepository.cs` (source of `Doc_BasePath`) |
| React | `FrontEnd/diocese/src/modules/administration/...` and `FrontEnd/diocese/src/modules/support/...` (paths per screen below). Below, `A/` = `FrontEnd/diocese/src/modules/administration/`, `S/` = `FrontEnd/diocese/src/app/`, `SUP/` = `FrontEnd/diocese/src/modules/support/` |

## Differences from inventory C "Common behaviour"

The route template, the `ResultArgs` envelope, the HTTP mapping and the XML-to-JSON rules of `C_catholic_schools.md` ("Common behaviour") apply here as well. These are the differences.

1. **Authentication in the working tree.**
   - The uncommitted `Program.cs` uses `MapControllers().RequireAuthorization()` (`Program.cs:69`) and no longer uses `DisableAuthenticationPolicy` (`:50-51`).
   - `TokenScopeMiddleware` (`:20-93`) does three things:
     - removes `dioceseId` / `siteLoginId` from the query string and appends them from the token claims (`:38-55`);
     - in a JSON body, replaces those keys **only if the body already contains one of them** (`:57-90`);
     - never rewrites multipart form fields.
   - All in-scope endpoints take `dioceseId` from the query, except CertificationPeriods and SecureMessage, so the diocese is effectively forced from the token.
   - In the committed code (no `[Authorize]`, policy disabled), `dioceseId` is whatever the caller sends.
2. **CertificationPeriods takes the diocese from the claim, not from the query.**
   - It uses `ICurrentUserService.DioceseID` (filled by `ClientInfoMiddleware:201-204`).
   - Without a token (committed code) it is 0, so every call returns 400.
3. **Writes with an unknown status.** `ErrorCodes.Failed = 203` (`MessageCatalog:18`) is not in `BaseController.GetResponseByStatusCode` (`:162-194`). It falls to `_ => BadRequest(resultArgs)`: **HTTP 400 with the envelope, `statusCode: 203`**.
4. **The "rows affected" checks are unreachable.**
   - Every write procedure starts with `SET NOCOUNT ON`. `dapperHandler.ExecuteAsync` (Dapper `ExecuteAsync` = `ExecuteNonQuery`) therefore returns **-1**.
   - The `rowsAffected == 0 -> Failed` branches in FileLibraryService, TrainingService and CertificationPeriodsService never run.
   - **Every write reports success even when no row was touched**, for example an unknown or foreign id.
5. **Model-binding 400s.**
   - `Nullable` is enabled (`OptionC.DioceseInfrastructure.csproj:6`), and `AddControllers()` has no `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes` and no `SuppressModelStateInvalidFilter` (`CommonServiceExtension:90`, `ServiceExtension:69`).
   - So every non-nullable `string` DTO property and `string` action parameter is implicitly `[Required]`.
   - If such a value is missing or `""`, or if an `int`/`bool`/`DateTime` value cannot be parsed, `[ApiController]` returns **HTTP 400 `ValidationProblemDetails`** (`{type,title,status,errors{Field:[...]}}`) instead of the envelope, before the service runs.
6. **PreviewFile returns raw bytes**, or `{ "message": "..." }` (camelCase) on failure, not the envelope (`FileLibraryController:87-112`).
7. **Lowercase names.** Some procedures write lowercase XML element names (`DioceseNew.general_getStaffLookupPage`: `items`, `Lookup`, `id`, `display`), so those `resultData` names are lowercase.
8. **Empty documents.** All read procedures are `SELECT (subquery) ... FOR XML PATH('X')` without a FROM, so they always return exactly one row. An empty or foreign result is `<X/>`, giving `resultData: null` with status 200. The `TryAssignResult` 204 branch is unreachable, as in inventory C.

---

## 1. `GET api/v1/FileLibrary/GetFileList`

### a) Parameters

`FileLibraryController:27-32`

| Name | Binding | C# type | Sent by legacy React |
|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | yes, `useAuth().diocese.dioceseId` (`A/services/fileLibrary/fileLibraryService.ts:34-36`) |

### b) `resultData` shape

Root `FileUploadListPage` is removed. All values are strings.

```json
{ "Files": { "FileUpload": [ {
  "Title": "Handbook 2024", "Name": "Handbook2024.pdf", "StartDate": "08/01/2024", "EndDate": "06/30/2025",
  "AddedDate": "07/15/2024", "IsAvailable": "1", "Description": "School handbook", "ID": "16579",
  "TargetSchools": "Catholic Schools", "TargetAudience": "Staff & Administrators" } ] } }
```

| Property | Source / rule |
|---|---|
| `Files.FileUpload` | object (one file) or array; ordered by `FileUploadDate DESC` |
| `Title` | `FileUploads.FileName` (the user title, varchar 50) |
| `Name` | `FileUploads.FilePath` (the stored file name, no folder) |
| `StartDate` / `EndDate` / `AddedDate` | `CONVERT(VARCHAR, ..., 101)`, i.e. `MM/dd/yyyy`; absent when NULL |
| `IsAvailable` | `"1"`/`"0"` |
| `Description` | `FileDescription`; absent when NULL, `null` when `''` is impossible here (no TYPE wrapper per column) |
| `ID` | `FileUploads.ID` |
| `TargetSchools` | `OrganizationTypeID` 1 -> `"Catholic Schools"`, 2 -> `"Religious Ed Schools"`, else `"All Schools"` |
| `TargetAudience` | `AvailableToGroup` 2 -> `"Staff & Administrators"`, 4 -> `"Staff"`, 9 -> `"Administrators"`, else **absent** |

No files: `resultData: null`.

### c) Service logic

`FileLibraryService:24-46`

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| `dioceseId <= 0` | 400 | `ErrorMessages.BadRequest` | 400 |
| OK | 200 | "Success" | 200 |
| Exception | 500 | `ErrorMessages.InternalServerError` | 500 |

### d) Procedure

`[Diocese].[administration_getFileUploadListPage]` (`StroredProc:84`), `@DioceseID` (`FileLibraryRepository:18-23`). `WHERE fu.DioceseID = @DioceseID`.

**Diocese restriction: Restricted.**

### e) Size

Not paged. Largest diocese on the dev copy: 84 files (106 diocese files in total).

## 2. `GET api/v1/FileLibrary/GetFileDetails`

### a) Parameters

`FileLibraryController:47-52`

| Name | Binding | C# type | Sent by React |
|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | yes |
| `fileUploadId` | `[FromQuery]` | `int`, default `0` | Edit: the id from router state. **Add: `0`**, to get only the dropdown options (`fileLibraryService.ts:45-53`) |

### b) `resultData` shape

Root `FileUploadDetailsPage`.

```json
{ "FileUpload": { "Title": "...", "Name": "...", "StartDate": "08/01/2024", "EndDate": "06/30/2025",
    "AddedDate": "2024-07-15T10:22:31.457", "IsAvailable": "1", "Description": "...", "ID": "16579",
    "TargetSchools": "Catholic Schools", "TargetAudience": "Staff & Administrators" },
  "Schools": { "SelectOption": [ { "Value": "1", "Display": "All Schools", "IsSelected": "0" },
                                 { "Value": "2", "Display": "Catholic Schools", "IsSelected": "1" },
                                 { "Value": "3", "Display": "Religious Ed Schools", "IsSelected": "0" } ] },
  "Targets": { "SelectOption": [ { "Value": "2", "Display": "Staff & Administrators", "IsSelected": "1" },
                                 { "Value": "9", "Display": "Administrators", "IsSelected": "0" },
                                 { "Value": "4", "Display": "Staff", "IsSelected": "0" } ] } }
```

- `FileUpload` is the same as in the list, except that `AddedDate` is a raw `datetime` (ISO). It is absent when the id is 0, unknown or foreign.
- `Schools` and `Targets` are always present (built from constants).
- `Schools.IsSelected` rules:
  - "All Schools" = 1 when the file's `OrganizationTypeID` is NULL. This includes `fileUploadId` 0, unknown or foreign ids (none matched, so the variable stays NULL).
  - With `fileUploadId = -1`, `@OrganizationTypeID = 999`, so nothing is selected.
- `TargetAudience` in `FileUpload` has a bug: `WHEN fu.OrganizationTypeID = 4 / 9` instead of `AvailableToGroup`, so "Staff" and "Administrators" are never returned (absent). `Targets.IsSelected` is correct.

### c) Service logic

`FileLibraryService:59-81`. Only `dioceseId <= 0` -> 400. `fileUploadId` is not validated. Otherwise the same as section 1.

### d) Procedure

`[Diocese].[administration_getFileUploadDetailsPage]` (`StroredProc:85`), `@DioceseID`, `@FileUploadID` (`FileLibraryRepository:31-37`). Both the lookup and the row filter use `fu.DioceseID = @DioceseID AND fu.ID = @FileUploadID`.

**Diocese restriction: Restricted.** A foreign id returns no `FileUpload`.

### e) Size

One row plus six options.

## 3. `GET api/v1/FileLibrary/GetFileAccessLog`

### a) Parameters

`FileLibraryController:67-72`: `dioceseId` `[FromQuery] int`, `fileUploadId` `[FromQuery] int`. React sends both when the access-log modal opens (`fileLibraryService.ts:73-81`).

### b) `resultData` shape

Root `FileUploadAccessedPage`.

```json
{ "FileName": "Handbook 2024",
  "Users": { "FileUploadAccess": [ { "FirstName": "Jane", "LastName": "Doe", "OrganizationName": "St. Mary School",
      "FirstAccessed": "2024-08-02T09:15:00", "LastAccessed": "2024-09-10T14:01:12.320" } ] } }
```

- `FileName` is the file **title**.
- `Users` is grouped by first name, last name and organization, ordered by organization, last name, first name.
- An unknown or foreign file gives `resultData: null`.

### c) Service logic

`FileLibraryService:94-116`. `dioceseId <= 0 || fileUploadId <= 0` -> 400. Otherwise the same as section 1.

### d) Procedure

`[Diocese].[administration_getFileUploadAccessedPage]` (`StroredProc:86`). Both subqueries filter `fu.DioceseID = @DioceseID` (the log rows through `JOIN dbo.FileUploads fu ON fu.ID = fal.FileID`).

**Diocese restriction: Restricted.**

- The users listed are school staff (any diocese school that opened the file).
- `dbo.FileLibraryAccessLogs` is **never written by this API**: neither preview nor any other endpoint here logs an access.

### e) Size

Not paged. Up to 2,095 distinct users for one file on the dev copy.

## 4. `GET api/v1/FileLibrary/PreviewFile`

### a) Parameters

`FileLibraryController:87-112`

| Name | Binding | C# type | Sent by React |
|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | yes |
| `fileName` | `[FromQuery]` | `string` (non-nullable, so implicitly required: missing -> 400 ProblemDetails) | the details `Name` (the stored file name), not the title (`A/pages/fileLibrary/AddEditFilePage.tsx:95-128`, `fileLibraryService.ts:58-67`, `responseType: "blob"`) |

### b) Response

**Success.** HTTP 200, the file bytes, with:

- `Content-Type` from `ResolveContentType` (`FileLibraryService:326-347`):

  | Extension | Content type |
  |---|---|
  | .png | image/png |
  | .jpg / .jpeg | image/jpeg |
  | .gif | image/gif |
  | .webp | image/webp |
  | .bmp | image/bmp |
  | .svg | **image/svg+xml** |
  | .pdf | application/pdf |
  | .txt | text/plain |
  | .csv | text/csv |
  | .json | application/json |
  | .doc | application/msword |
  | .docx | `application/vnd.openxmlformats-officedocument.wordprocessingml.document` |
  | .xls | application/vnd.ms-excel |
  | .xlsx | `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` |
  | anything else | application/octet-stream |

- `Content-Disposition: inline; filename=...` (RFC 6266 encoded, `SetHttpFileName`).
- `Access-Control-Expose-Headers: Content-Disposition`.

**Failure.**

| Case | HTTP | Body |
|---|---|---|
| Bad request | 400 | `{ "message": "<ErrorMessages.BadRequest>" }` |
| File not found | **404** | `{ "message": "No record found." }` (from `NoRecordFound` 204) |
| Other errors | 500 | `{ "message": "<InternalServerError text>" }` |

**Where the file is read from: the local disk, not Azure Blob.**

- Folder: `Path.Combine(Doc_BasePath, "wwwroot", "images", "attachments", "FileLibrary", "Diocese", "{dioceseId}")` (`FileLibraryService:150-152`).
- `Doc_BasePath` comes from `SISSessionRepository.Configuration.ApplicationFilePath.Doc_BasePath`. The Diocese API appsettings have **no `ApplicationFilePath` section** (only `AppStrings:StorageConnectionString`, which is unused here). The value is therefore `""` unless an environment variable sets it, and the folder is relative to the process working directory: `{cwd}/wwwroot/images/attachments/FileLibrary/Diocese/{dioceseId}/`.

### c) Service logic

`FileLibraryService:129-189`

1. `dioceseId <= 0` or blank `fileName` -> 400.
2. `safeFileName = Path.GetFileName(fileName.Trim())`, which blocks path traversal. If it is empty -> 400.
3. If the file is missing, retry with spaces removed (uploads are stored without spaces). If it is still missing -> 404 "No record found.".
4. Read all bytes into memory (`File.ReadAllBytesAsync`) and return them.

- It does **not** check that the name belongs to a `FileUploads` row, nor `IsAvailable`, start or end date.
- No access log is written.
- The exception log reuses `FailedToLoadFileLibraryDetails` with id 0.

### d) Procedure

None.

**Diocese restriction: Restricted by folder.** Only files under the folder of the (token-forced) `dioceseId` can be read, and `Path.GetFileName` prevents `..`. Any file in that folder can be read, including orphan files whose record was deleted (DeleteFile never removes the file, section 6).

### e) Size

The whole file is buffered in memory. There is no range support and no size limit on read (uploads are capped only by the Kestrel default, section 5).

## 5. `POST api/v1/FileLibrary/SaveFile`

### a) Parameters

`FileLibraryController:132-138`, `[Consumes("multipart/form-data")]`.

| Name | Binding | C# type |
|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` (forced from the token) |
| `input` | `[FromForm]` | `FileLibraryInputs.FileSave` (`FileLibraryInputs:13-54`) |
| `file` | form file (implicit) | `IFormFile?`, default null |

`FileSave` as bound (form field names, case-insensitive):

| Property | C# type | Required (binding) | Limit | React sends (`fileLibraryService.ts:92-109`) |
|---|---|---|---|---|
| `Id` | `int` | no (0 = add) | | `"0"` on add, details `ID` on edit |
| `Title` | `string` (`null!`) | **implicit required** (missing/empty -> 400 ProblemDetails) | none in C#; procedure `varchar(50)`, silently truncated | the text typed (UI max 50) |
| `Description` | `string?` | no | procedure `varchar(2000)` | the text, or `""` (bound as null, sent as `''` by the repository) (UI max 100) |
| `StartDate` | `DateTime` | no (missing = `0001-01-01`) | | `yyyy-MM-ddT00:00:00` |
| `EndDate` | `DateTime` | no | | `yyyy-MM-ddT00:00:00` |
| `TargetSchools` | `int` | no | | option `Value` `"1"`/`"2"`/`"3"` |
| `TargetAudience` | `int` | no | | option `Value` `"2"`/`"9"`/`"4"` |
| `IsAvailable` | `bool` | no | | `"true"`/`"false"` |
| `file` | `IFormFile` | add only (service check) | Kestrel default request limit 30,000,000 bytes; no `RequestSizeLimit`/`FormOptions` configured | `File`, only on add (the UI checks the extension list and 5 MB, section "Screen: File Library Add/Edit") |

`StartDate` and `EndDate` are passed to the procedure as `DbType.String` (`FileLibraryRepository:84-85`). The `DateTime` is converted to text by SqlClient and back to `datetime` by SQL Server, so the result depends on culture and language settings.

### b) `resultData`

Always `null`. Only `statusCode` and `statusMessage` matter.

### c) Service logic

`FileLibraryService:207-273`

1. `input == null || dioceseId <= 0` -> 400 BadRequest.
2. **Add (`Id == 0`):**
   - `file` null or empty -> 400 "A physical file is required for new uploads." (literal, `:229`).
   - Create the folder `{Doc_BasePath}/wwwroot/images/attachments/FileLibrary/Diocese/{dioceseId}` if it does not exist.
   - `cleanFileName = file.FileName.Trim().Replace(" ", "")`. **No other sanitising**: no `Path.GetFileName`, no extension or MIME allow-list, no size check.
   - `File.Create(Path.Combine(folder, cleanFileName))`: **overwrites** an existing file with the same name, then copies the stream.
   - `FilePath = cleanFileName`, `FileSize = (int)file.Length`.
3. **Edit (`Id > 0`):** no file handling; a `file` that is sent is ignored.
4. Insert or update the metadata.
   - `rowsAffected == 0` -> 203 "Unable to save record." (HTTP 400). Unreachable, see "Differences" 4.
5. Success -> 200 **"Saved Successfully."** for both add and edit (no "Updated Successfully.").
6. Exception -> 500 InternalServerError text. The physical file stays on disk when the insert fails.

No audit columns (user, date) are written except the table defaults. No e-mail is sent.

### d) Procedures

Add: `[Diocese].[administration_insertFileUpload]` (`StroredProc:87`), with `@FilePath`, `@FileSize`, `@DioceseID`, `@IsAvailable`, `@Title`, `@FileDescription`, `@FileStartDate`, `@FileEndDate`, `@SchoolID` (= `TargetSchools`), `@AvailableToGroup` (= `TargetAudience`) (`FileLibraryRepository:65-91`).

- `@SchoolID` maps to `OrganizationTypeID`: 1 -> NULL (All Schools), 2 -> 1 (Catholic), **any other value -> 2** (Religious Ed), including 0. The C# comment "Use 0 for all schools" is wrong.
- `INSERT dbo.FileUploads` with `OrgID = -1`, `FileUploadCategoryID = 1516`, `IsPublic = 0`, `IsCalendarFile = 0`, `DioceseID = @DioceseID`.
- `@AvailableToGroup` is not validated (any int).

Edit: `[Diocese].[administration_updateFileUpload]` (`StroredProc:88`), with `@FileUploadID`, the same fields, no path or size.

- `UPDATE dbo.FileUploads SET ... WHERE DioceseID = DioceseID AND ID = @FileUploadID`.
- **`DioceseID = DioceseID` is a tautology** (column compared with itself, not with `@DioceseID`).

**Diocese restriction:**

- Add: **Restricted.** `DioceseID = @DioceseID`; the file goes to the diocese folder.
- Edit: **NOT restricted.** Any file record of any diocese can be retitled, re-dated, re-targeted and switched on or off by sending its `Id`, and the API answers "Saved Successfully.".

### e) Size

One file per call. The Kestrel default max body is about 28.6 MiB. Title max 50 and `FilePath` max 100 are enforced only by silent truncation. A stored name longer than 100 characters makes the DB name differ from the disk name, so Preview returns 404.

## 6. `DELETE api/v1/FileLibrary/DeleteFile`

### a) Parameters

`FileLibraryController:157-162`: `dioceseId` `[FromQuery] int`, `fileUploadId` `[FromQuery] int`. React sends both after the confirmation (`fileLibraryService.ts:117-125`).

### b) `resultData`

`null`.

### c) Service logic

`FileLibraryService:285-315`

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| `dioceseId <= 0` or `fileUploadId <= 0` | 400 | `ErrorMessages.BadRequest` | 400 |
| `rowsAffected == 0` (unreachable) | 203 | "Unable to delete record." | 400 |
| Otherwise | 200 | "Deleted Successfully." | 200 |
| Exception | 500 | InternalServerError text | 500 |

The physical file is **not deleted**, and neither are its access logs.

### d) Procedure

`Diocese.administration_deleteFileUpload` (`StroredProc:89`): `DELETE FROM dbo.FileUploads WHERE DioceseID = DioceseID AND ID = @FileUploadID`. This is the same tautology as in the update.

**Diocese restriction: NOT restricted.** Any diocese's file record can be deleted by id (ids are sequential integers), and the API answers "Deleted Successfully." even for ids that do not exist.

### e) Size

One row.

---

## 7. `GET api/v1/Training/GetEventList`

### a) Parameters

`TrainingController:28-33`

| Name | Binding | C# type | Sent by React |
|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | yes |
| `monthsBack` | `[FromQuery]` | `int`, default `-1` | the "Time Period Filter": `-1` (All Events, default) or `1`..`6` (`A/constants/training/training.constants.ts:1-11`, `A/services/training/trainingService.ts:110-115`) |

### b) `resultData` shape

Root `TrainingEventListPage`.

```json
{ "TrainingEvents": { "TrainingEvent": [ { "ID": "269", "Title": "Safe Environment", "Capacity": "40", "City": "Rochester",
    "State": "NY", "NumberOfSessions": "2", "StartDateTime": "2024-09-12T09:00:00",
    "RegistrationStartDate": "2024-08-01", "RegistrationEndDate": "2024-09-10", "RegistrationCount": "12" } ] } }
```

| Property | Rule |
|---|---|
| `StartDateTime` | first session start (`MIN(es.StartDateTime)`), smalldatetime ISO |
| `RegistrationStartDate` / `RegistrationEndDate` | `date`, `yyyy-MM-dd`; absent when NULL |
| `State` | `StateList.StateAbbr`; events whose `StateID` is NULL or unknown are **missing from the list** (inner join) |
| `RegistrationCount` | registrations with `RegistrationStatusID IN (0,2)` |
| `NumberOfSessions` | count of sessions |

- No order: no `ORDER BY` in the procedure; React sorts by ID descending.
- An event with no session never appears (inner join on `EventSessions`).
- No events: `resultData: null`.

### c) Service logic

`TrainingService:20-82`

1. `dioceseId <= 0` -> 400.
2. When `monthsBack > 0`, **a second filter in C#** (`:35-66`):
   - The XML is parsed.
   - Every `TrainingEvent` whose `StartDateTime` (first session) is before `Now.AddMonths(-monthsBack).Date` **or after today 23:59:59.9999999** is removed.
   - `DateTime.TryParse` uses the server culture.
   - A parse failure only logs a warning.
3. `TryAssignResult` (`:523-537`). OK -> 200 "Success". Exception -> 500.

### d) Procedure

`[Diocese].[administration_getTrainingEventListPage]` (`StroredProc:67`), `@DioceseID`, `@MonthsBack` (`TrainingRepository:19-26`).

- Filters `e.DioID = @DioceseID AND e.IsDeleted = 0 AND e.OrganizationID IS NULL`.
- With `@MonthsBack <> -1`: `HAVING MAX(es.StartDateTime) >= DATEADD(MONTH, -@MonthsBack, GETDATE())`. Note `@MonthsBack = 0` returns only events whose last session is today or later.

**Diocese restriction: Restricted.**

### e) Size

Not paged. Up to 1,041 non-deleted diocesan events in one diocese on the dev copy (1,359 in total). Two correlated `COUNT`s per row.

## 8. `GET api/v1/Training/GetEventDetails`

### a) Parameters

`TrainingController:48-53`: `dioceseId` `[FromQuery] int`, `eventId` `[FromQuery] int` default `-1`.

React sends the router-state id on edit, or **`-1` on add** (lookups only) (`trainingService.ts:131-136`).

### b) `resultData` shape

Root `TrainingEventDetailsPage`.

```json
{ "Categories": { "SelectOption": [ { "Value": "12", "Display": "Catechesis", "IsSelected": "1" } ] },
  "SubCategories": { "SelectOption": [ { "Value": "40", "Display": "Level 1", "IsSelected": "0" } ] },
  "TimeOfDays": { "SelectOption": [ { "Value": "3", "Display": "Evening", "IsSelected": "1" } ] },
  "TrainingEvent": { "ID": "269", "Title": "...", "Description": "<p>...</p>", "Capacity": "40", "City": "Rochester",
    "StateID": "33", "State": "NY", "RegistrationStartDate": "2024-08-01", "RegistrationEndDate": "2024-09-10",
    "RegistrationCount": "12", "AttendanceCount": "20",
    "Sessions": { "TrainingEventSession": [ { "ID": "77", "Instructor": "Fr Smith", "Location": "Hall",
        "StartDateTime": "2024-09-12 09:00:00", "EndDateTime": "2024-09-12 12:00:00", "CreditHours": "3.00" } ] } } }
```

| Part | Rule |
|---|---|
| `Categories` | `PD.DioceseCategories` of the diocese (`IsAvailable = 1`, not deleted), by name |
| `SubCategories` | sub-categories of the event's category only; absent on add (`@CategoryID` NULL) |
| `TimeOfDays` | `PD.DioceseTimes` of the diocese with `IsAvailable = 1` |
| `TrainingEvent` | absent for add, unknown or foreign event |
| `State` | the 2-letter abbreviation (React reads `State`) |
| Session `StartDateTime` / `EndDateTime` | `CONVERT(VARCHAR(20), ..., 120)`, i.e. `yyyy-MM-dd HH:mm:ss` **with a space**, unlike the list (ISO `T`) |
| `CreditHours` | decimal as a string, e.g. `"3.00"` |
| `AttendanceCount` | attendance rows over all sessions |

### c) Service logic

`TrainingService:90-119`. `dioceseId <= 0` -> 400. `eventId` is not validated. Otherwise the same as section 7.

### d) Procedure

`[Diocese].[administration_getTrainingEventDetailsPage]` (`StroredProc:68`), `@DioceseID`, `@EventID` (`TrainingRepository:34-41`).

- Event and selected ids: `e.EventID = @EventID AND e.DioID = @DioceseID AND IsDeleted = 0 AND OrganizationID IS NULL`.
- Lookups by `DioID = @DioceseID`.
- The `RegistrationCount`, `AttendanceCount` and `Sessions` subqueries use `@EventID` only, but are inside the diocese-filtered event row.

**Diocese restriction: Restricted.**

### e) Size

One event, its sessions, and the lookups.

## 9. `GET api/v1/Training/GetSubCategories`

### a) Parameters

`TrainingController:67-72`: `dioceseId` `[FromQuery] int`, `categoryId` `[FromQuery] int`. React calls it when the category changes (`A/pages/training/TrainingEventAddPage.tsx:186-251`).

### b) `resultData`

Root `TrainingEventSubCategoryPage`: `{ "SubCategories": { "SelectOption": [ { "Value": "40", "Display": "Level 1" } ] } }`, with no `IsSelected`. No rows -> `null`.

### c) Service logic

`TrainingService:127-156`.

- **Only `categoryId == 0` -> 400.** `dioceseId` is not validated, and negative ids pass.
- Otherwise 200, or 500 on an exception.

### d) Procedure

`Diocese.administration_getTrainingEventSubCategoryPage` (`StroredProc:69`): `dsc.DioID = @DioceseID AND dsc.CategoryID = @CategoryID AND IsAvailable = 1 AND IsDeleted = 0`.

**Diocese restriction: Restricted.** A foreign category returns `null`.

### e) Size

A few rows.

## 10. `GET api/v1/Training/GetEventRegistrations`

### a) Parameters

`TrainingController:86-91`: `dioceseId` `[FromQuery] int`, `eventId` `[FromQuery] int`. React takes the id from the URL `:eventId` (`A/pages/training/TrainingEventRegistrationsPage.tsx:26-32, 64-67`).

### b) `resultData` shape

Root `TrainingEventRegistrationPage`.

```json
{ "Registrations": { "TrainingEventRegistration": [ { "FirstName": "Jane", "LastName": "Doe", "ID": "88123",
     "OrganizationName": "St. Mary School", "Email": "jdoe@x.org", "Phone": "5551234567",
     "RegistrationStatusID": "0", "RegistrationStatus": "Registered", "Teaches": "Grade 3", "AttendanceCount": "1" } ] },
  "TrainingEvent": { "ID": "269", "Title": "Safe Environment" },
  "Schools": { "SelectOption": [ { "Value": "8601", "Display": "St. Mary School" } ] } }
```

- `Registrations` are ordered by registration time, then name.
- `Teaches` = `dbo.StaffCoursesTaught(us.ID)`.
- `Email` and `Phone` come from `dbo.Users`; absent when NULL.
- `AttendanceCount` = sessions of this event attended by the user.
- `Schools` = `Diocese.getSchools(@DioceseID, -1, 0, 1)` with `OptionCProfessionalDevelopment = 1 OR OptionCSMS = 1`, by name.

### c) Service logic

`TrainingService:164-193`. `dioceseId <= 0 || eventId <= 0` -> 400. Otherwise the same as section 7.

### d) Procedure

`[Diocese].[administration_getTrainingEventRegistrationPage]` (`StroredProc:73`).

- Registrations join `PD.Events e` with `e.DioID = @DioceseID`, not deleted, `OrganizationID IS NULL`, and `o.IsDioceseSchool = 1`.
- The registrant's own organization is **not** limited to the diocese.

**Diocese restriction: Restricted (event).** It does, however, list registrants from schools of **other** dioceses when such registrations exist. They can be created through UpdateEventRegistrationSchool (section 15), which exposes their names, e-mails and phones.

### e) Size

Not paged. Up to 478 registrations for one event on the dev copy.

## 11. `GET api/v1/Training/GetStaffLookup`

### a) Parameters

`TrainingController:103-108`: `dioceseId` `[FromQuery] int`. React loads it once with the registrations (`TrainingEventRegistrationsPage.tsx:64-67`) and searches on the client.

### b) `resultData` shape

Root `LookupResultsPage`. The names are **lowercase** because the procedure aliases them that way.

```json
{ "items": { "Lookup": [ { "id": "88123", "display": "Jane Doe (St. Mary School)" } ] } }
```

- `display` = `FirstName + ' ' + LastName + ' (' + OrganizationName + ')'`. When any part is NULL, the whole value is NULL and the property is absent.
- No `ORDER BY`.

### c) Service logic

`TrainingService:200-229`. `dioceseId <= 0` -> 400. Otherwise the same as section 7.

### d) Procedure

`[DioceseNew].[general_getStaffLookupPage]` (`StroredProc:74`), `@DioceseID`.

- `@Search` (`varchar(50)`, default `''`) is **never passed**, so it becomes `'%%'` and returns **all** staff of the diocese.
- Filters: `o.DioId = @DioceseID`, `IsDioceseSchool = 1`, `OptionCCustomer = 1`, not demo (except diocese 177), `Permission IN (4,9)`, login enabled.

**Diocese restriction: Restricted.**

### e) Size

Unbounded. Up to 1,747 staff in one diocese on the dev copy.

## 12. `GET api/v1/Training/GetEventAttendance`

### a) Parameters

`TrainingController:120-125`: `dioceseId` `[FromQuery] int`, `eventSessionId` `[FromQuery] int`. React takes it from the URL `:sessionId` (`A/pages/training/TrainingEventAttendancePage.tsx:23-31`).

### b) `resultData` shape

Root `TrainingEventAttendancePage`.

```json
{ "Registrations": { "TrainingEventRegistration": [ { "FirstName": "Jane", "LastName": "Doe", "ID": "88123",
     "OrganizationName": "St. Mary School", "Email": "...", "Phone": "...", "AttendanceCount": "1" } ] },
  "TrainingEvent": { "ID": "269" },
  "TrainingEventSession": { "ID": "77", "StartDateTime": "2024-09-12T09:00:00" } }
```

- `AttendanceCount` is `"1"`/`"0"`: attended this session.
- Only registrations with `RegistrationStatusID = 0`, ordered by last name, first name.

### c) Service logic

`TrainingService:237-266`. `dioceseId <= 0 || eventSessionId <= 0` -> 400. Otherwise the same as section 7.

### d) Procedure

`[Diocese].[administration_getTrainingEventAttendancePage]` (`StroredProc:78`). Every part joins `PD.Events e` with `e.DioID = @DioceseID`, not deleted, `OrganizationID IS NULL`.

**Diocese restriction: Restricted.**

### e) Size

Registrants of one event (up to about 478).

## 13. `POST api/v1/Training/SaveEvent`

### a) Parameters

`TrainingController:142-147`: `dioceseId` `[FromQuery] int`, `input` `[FromBody] TrainingInputs.EventSave` (`TrainingInputs:15-76`).

| Property | C# type | Binding note | Procedure type | React sends (`trainingService.ts:158-184`) |
|---|---|---|---|---|
| `eventId` | `int` | 0 = insert | | 0 or the router-state id |
| `title` | `string` | implicit required | `varchar(100)` (truncated) | trimmed (UI max 90) |
| `categoryId` | `int` | | `int` | parseInt |
| `subCategoryId` | `int` | JSON `null` -> binding error -> 400 ProblemDetails | `int` | parseInt; `NaN` -> `null` when empty |
| `description` | `string` | implicit required | `varchar(max)` | rich-text **HTML** (plain text max 250 in UI) |
| `capacity` | `int` | | **`smallint`** (> 32767 -> SQL error -> 500) | parseInt (UI max 4 digits) |
| `city` | `string` | implicit required | `varchar(50)` | letters and spaces only (UI max 40) |
| `state` | `string` | implicit required | `varchar(50)`, looked up in `StateList.StateAbbr` | 2-letter code |
| `timeOfDayId` | `int` | | `int` | parseInt |
| `registrationStartDate` / `registrationEndDate` | `string` | implicit required | `date` (sent as `DbType.String`) | `yyyy-MM-dd` |
| `sessions[]` | `List<SessionSave>` | | `@SessionsXML xml` | see below |
| `sessions[].id` | `int` | | | 0 for a new session |
| `sessions[].instructor` / `location` | `string` | implicit required | `varchar(100)` | letters only (UI max 90) |
| `sessions[].startDateTime` / `endDateTime` | `string` | implicit required | cast to `smalldatetime` | `yyyy-MM-ddTHH:mm:00` (local time) |
| `sessions[].creditHours` | `string` | implicit required | cast to `decimal(7,2)` | trimmed string such as `"1.5"` |

The repository builds `<Sessions><TrainingEventSession><ID/><Instructor/><Location/><StartDateTime/><EndDateTime/><CreditHours/></TrainingEventSession>...</Sessions>` (`TrainingRepository:239-253`).

### b) `resultData`

`null`. The update procedure also returns the details result set (`EXEC ...getTrainingEventDetailsPage`), which `ExecuteAsync` discards.

### c) Service logic

`TrainingService:278-311`

| Case | Result |
|---|---|
| `input == null` | 400. **No other validation**: `dioceseId` is not checked, so `0` inserts an event with `DioID = 0` in the committed code. Title, dates, capacity and sessions are not checked |
| `rowsAffected == 0` (unreachable) | 203 "Unable to Updated record." / "Unable to save record." |
| Success | 200 "Updated Successfully." (`eventId > 0`) / "Saved Successfully." |
| Exception (for example `CreditHours` empty or not numeric, capacity overflow, bad date) | 500 InternalServerError text |

### d) Procedures

**Insert:** `[Diocese].[administration_insertTrainingEvent]` (`StroredProc:70`, `TrainingRepository:111-138`). In one transaction:

- `@StateID` is looked up from `@State`. If not found it is NULL, and the event disappears from the list and details (inner joins).
- `INSERT PD.Events (DioID = @DioceseID, ...)`. `TimeOfDayID` 0 is stored as 0, not NULL.
- `INSERT PD.EventSessions` from the XML. The session `ID` is ignored.

**Update:** `[Diocese].[administration_updateTrainingEvent]` (`StroredProc:71`).

- `UPDATE PD.Events ... WHERE DioID = @DioceseID AND EventID = @EventID AND OrganizationID IS NULL`. It does **not** check `IsDeleted`, so a soft-deleted event can be edited. `TimeOfDayID` 0 -> NULL.
- If a row was updated:
  - delete sessions of this event that are missing from the XML **and have no attendance** (attended sessions are silently kept);
  - update the sessions that match `SessionID` and `es.EventID = @EventID`;
  - insert the sessions with ID 0;
  - then `UPDATE SMS.ProfessionalDevelopmentEvents_BASE pde ... FROM @Sessions s JOIN pde ON pde.EventSessionID = s.SessionID WHERE s.SessionID != 0`. This is **not restricted to the sessions of `@EventID`**. It also contains the no-op `TimeOfDayID = TimeOfDayID`.

**Diocese restriction:**

- Insert: **Restricted** (`DioID = @DioceseID`). `CategoryID`, `SubCategoryID` and `TimeOfDayID` are not validated against the diocese.
- Update: **the event row is restricted**, but the **professional-development update is NOT**. Sending any foreign `EventSessionID` in `sessions[]` (together with a valid own `eventId`) overwrites `Activity`, `CategoryID`, `SubCategoryID`, `Hours`, `Location`, `City`, `StateID`, `Instructor` and `StartDate` of the PD records of **every user of any diocese** who attended that foreign session.

### e) Size

One event. Sessions are unbounded.

## 14. `POST api/v1/Training/RegisterUsers`

### a) Parameters

`TrainingController:159-164`: `dioceseId` `[FromQuery] int`, body `TrainingInputs.RegisterUsers` (`:117-128`).

| Property | C# type | Note | React sends |
|---|---|---|---|
| `eventId` | `int` | | the event id |
| `usersList` | `string` | implicit required; procedure `varchar(1000)` (silently truncated after 1,000 characters, about 140 ids; the last id may be cut) | comma-joined lookup ids `"12,34,56"` (`trainingService.ts:231-238`) |

### b) `resultData`

`null`.

### c) Service logic

`TrainingService:359-391`.

- `input == null || eventId <= 0 || UsersList` blank -> 400.
- Otherwise 200 "Saved Successfully." (the 203 "Unable to save record." branch is unreachable).
- Exception -> 500.
- No capacity check and no e-mail.

### d) Procedure

`Diocese.administration_registerUsers` (`StroredProc:75`): `INSERT PD.Registrations (EventID, UserID, 0)` for each id in `dbo.StringSplit(@UsersList, ',')`.

- The id must join `UsersSimple` -> `Organization` with `o.DioId = @DioceseID`, and must not already be registered.
- **Any user type** of the diocese is accepted (students and parents too; no `Permission` filter).

**Diocese restriction: Partly restricted.**

- `userId`s: restricted to the diocese.
- **`eventId`: NOT checked.** Own-diocese users can be registered into another diocese's event (or into a school event, `OrganizationID IS NOT NULL`, or a deleted event).

### e) Size

At most about 140 ids per call (1,000 characters).

## 15. `POST api/v1/Training/UpdateEventRegistration`

### a) Parameters

`TrainingController:175-180`: `dioceseId` `[FromQuery] int`, body `UpdateRegistration {eventId int, userId int, remove bool}` (`TrainingInputs:133-149`).

React sends `{eventId, userId: row.ID, remove}` from the "Unregister" / "Add to event" buttons.

### b) `resultData`

`null`.

### c) Service logic

`TrainingService:399-431`

| Case | Result |
|---|---|
| `eventId <= 0` or `userId <= 0` | 400 (`dioceseId` not checked) |
| Success | 200 "Deleted Successfully." (`remove`) / "Saved Successfully." |
| Unreachable | 203 "Unable to delete record." / "Unable to save record." |
| Exception | 500 InternalServerError text |

When the user has attended a session, the procedure's `RAISERROR('Registration cannot be removed if the user has attended a session.')` is caught by its own CATCH and re-raised as an XML error string. The service turns it into a generic 500, so **the specific message is lost**.

### d) Procedure

`[Diocese].[administration_updateTrainingEventRegistration]` (`StroredProc:76`).

- `remove = 1`: the attendance check (by user and event, any diocese), then `DELETE r ... JOIN PD.Events e ... WHERE e.EventID = @EventID AND e.DioID = @DioceseID AND r.UserID = @UserID AND e.OrganizationID IS NULL`.
- `remove = 0`: `UPDATE r SET RegistrationStatusID = 0` with the same join. It only re-activates an **existing** registration (for example a wait-listed or cancelled one) and never inserts.

**Diocese restriction: Restricted** (the event through `e.DioID`). The `userId` can only match registrations of that event.

### e) Size

One row.

## 16. `POST api/v1/Training/UpdateEventRegistrationSchool`

### a) Parameters

`TrainingController:191-196`: `dioceseId` `[FromQuery] int`, body `UpdateRegistrationSchool {eventId int, organizationId int, remove bool}` (`TrainingInputs:154-170`).

React sends the selected `Schools` option `Value` as a number (`TrainingEventRegistrationsPage.tsx:137-187`).

### b) `resultData`

`null`.

### c) Service logic

`TrainingService:439-471`.

- `eventId <= 0 || organizationId <= 0` -> 400.
- Otherwise 200 "Deleted Successfully." / "Saved Successfully.".
- Exception -> 500. This includes "Event not found" raised by the procedure, which is re-raised by its CATCH and shown as the generic text.

### d) Procedure

`Diocese.administration_updateTrainingEventRegistrationSchool` (`StroredProc:77`).

- The event is checked: `PD.Events` with `DioID = @DioceseID AND OrganizationID IS NULL`, else `RAISERROR` -> 500. `IsDeleted` is not checked.
- `remove = 1`: delete the registrations of this event whose user has `us.OrganizationID = @OrganizationID` and who never attended.
- `remove = 0`: insert registrations for every enabled staff member (`Permission IN (4,9)`) with `us.OrganizationID = @OrganizationID` who is not yet registered.

**Diocese restriction: event restricted; `organizationId` NOT restricted.**

- Any organization of **any diocese** can be passed. Its whole staff is registered into the caller's event, and GetEventRegistrations (section 10, filter `o.IsDioceseSchool = 1`, no `DioId`) then returns their names, e-mails, phones and courses taught.
- This is a cross-diocese read of staff PII through a write. It is also not limited to the schools in the `Schools` list (no `getSchools` check).

### e) Size

The whole staff of one school per call.

## 17. `POST api/v1/Training/UpdateEventAttendance`

### a) Parameters

`TrainingController:207-212`: `dioceseId` `[FromQuery] int`, body `UpdateAttendance {eventSessionId int, userId int, attended bool}` (`TrainingInputs:175-191`).

React sends `{eventSessionId, userId, attended}` for each checkbox, and **`userId: -1`** for the "select all" header checkbox (`TrainingEventAttendancePage.tsx:74-147`).

### b) `resultData`

`null`.

### c) Service logic

`TrainingService:479-511`.

- Only `eventSessionId <= 0` -> 400. `userId` is not validated; `-1` means all registered users, and 0 does nothing.
- Success -> 200 "Updated Successfully.". Exception -> 500.

### d) Procedure

`[Diocese].[administration_updateTrainingEventAttendance]` (`StroredProc:79`).

`@Users` = registered users (`RegistrationStatusID = 0`) of the event of `@EventSessionID`, with `e.DioID = @DioceseID`, `OrganizationID IS NULL`, and `UserID = @UserID OR @UserID = -1`. `IsDeleted` is not checked. Then, in one transaction:

- **`attended = 1`:**
  - insert the missing `PD.Attendance` rows;
  - **insert `SMS.ProfessionalDevelopmentEvents_BASE` rows**: the user's PD credit, with `IsVerified = 1`, `Hours = CreditHours`, and `StartDate` = session start, or session **end for diocese 176** (hard-coded).
- **`attended = 0`:** delete the attendance rows and the PD records of those users for this session.

**Diocese restriction: Restricted.** `@Users` is empty for a foreign session, so nothing is written.

Side effect: it writes school-side PD records that the school portals show.

### e) Size

`-1` touches every registrant of the event (up to about 478).

## 18. `DELETE api/v1/Training/DeleteEvent`

### a) Parameters

`TrainingController:228-233`: `dioceseId` `[FromQuery] int`, `eventId` `[FromQuery] int`. React sends both after the confirmation.

### b) `resultData`

`null`.

### c) Service logic

`TrainingService:319-351`. `dioceseId <= 0 || eventId <= 0` -> 400. Otherwise 200 "Deleted Successfully." (the 203 "Unable to delete record." branch is unreachable). Exception -> 500.

### d) Procedure

`[Diocese].[administration_deleteTrainingEvent]` (`StroredProc:72`): soft delete, `UPDATE PD.Events SET IsDeleted = 1 WHERE DioID = @DioceseID AND EventID = @EventID AND OrganizationID IS NULL`.

- Registrations, attendance and PD records stay.
- No check for registrations or attendance.

**Diocese restriction: Restricted.** A foreign id changes nothing but still answers "Deleted Successfully.".

### e) Size

One row.

---

## 19. `GET api/v1/CertificationPeriods/GetCertificationPeriodsList`

### a) Parameters

`CertificationPeriodsController:26-31`: **none**. The diocese comes from `currentUserService.DioceseID` (token claim).

React calls it once on load (`A/services/certificationPeriods/certificationPeriodsService.ts:16-20`).

### b) `resultData`

Root `CertificationPeriodsPage`: `{ "Schools": { "SelectOption": [ { "Value": "8601", "Display": "St. Mary School" } ] } }`. No school -> `null`.

### c) Service logic

`CertificationPeriodsService:24-51`. `DioceseID <= 0` (always the case without a token) -> 400. Otherwise 200, or 500 on an exception.

### d) Procedure

`[Diocese].[administration_getUserCertificationPeriodsPage]` (`StroredProc:94`), `@DioceseID` (`CertificationPeriodsRepository:18-23`).

- Schools with `o.DioId = @DioceseID`, `ShareDataWithDiocese = 1`, `OptionCCustomer = 1`, not demo (except 177).
- `@OrganizationID` is declared but not passed or used.

**Diocese restriction: Restricted.**

### e) Size

The schools of one diocese.

## 20. `GET api/v1/CertificationPeriods/GetCertificationList`

### a) Parameters

`CertificationPeriodsController:46-51`: `organizationId` `[FromQuery] int` default `-1`, `periodLength` `[FromQuery] int` default `-1`. The diocese comes from the claim.

React sends `organizationId` (the "Filter by School" value; `-1` = all) and `periodLength: -1` (`certificationPeriodsService.ts:22-34`).

### b) `resultData` shape

Root `CertificationPeriodsDataPage`.

```json
{ "MaximumEndYear": "2036", "MinimumEndYear": "2027", "MaximumStartYear": "2026",
  "CertificationPeriods": { "CertificationPeriod": [ { "UserID": "88123", "FirstName": "Jane", "LastName": "Doe",
      "OrganizationName": "St. Mary School", "StartYear": "2026", "EndYear": "2027", "MinimumStartYear": "2016", "ID": "512" } ] } }
```

- **`ID`** = `UserCertificationPeriodID` of the period that covers today. It is **absent** when the user has no current period, in which case `StartYear`/`EndYear` are the default diocese year (from `PD.DioceseSettings.YearStartMonth/Day`).
- `MinimumStartYear` = the year of the user's previous period start, else the current year - 10.
- No `ORDER BY`.
- If `PD.DioceseSettings` has no row, the default dates are NULL, so the years are absent.

### c) Service logic

`CertificationPeriodsService:65-92`. `DioceseID <= 0` -> 400. Otherwise the same as section 19.

### d) Procedure

`[Diocese].[administration_getUserCertificationPeriodsDataPage]` (`StroredProc:95`), `@DioceseID`, `@OrganizationID`, `@PeriodLength` (`CertificationPeriodsRepository:32-39`).

- Users: staff (`Permission IN (4,9)`, enabled) of schools with `o.DioId = @DioceseID`, `OptionCCustomer = 1`, `ShareDataWithDiocese = 1`, not demo.
- **`@PeriodLength` is unused.**
- A user with two periods that cover today gives two rows.

**Diocese restriction: Restricted.** A foreign `organizationId` returns no rows.

### e) Size

Not paged. Up to 1,404 staff in one diocese on the dev copy.

## 21. `POST api/v1/CertificationPeriods/UpdateCertificationPeriodsList`

### a) Parameters

`CertificationPeriodsController:69-75`: body `UpdateCertificationPeriodsRequest` (`UpdateCertificationPeriodsRequest:8-29`). The diocese comes from the claim.

| Property | C# type | Procedure | React sends (`CertificationPeriodsPage.tsx:75-91`) |
|---|---|---|---|
| `certificationPageID` | `int` | `@UserCertificationPeriodID` (0 = insert) | row `ID` (always > 0, see the screen) |
| `certificationPageUserID` | `int` | `@UserID` | row `UserID` |
| `startYear` | `string` (implicit required) | `@StartYear int` (sent as `DbType.String`) | `String(year)` |
| `endYear` | `string` (implicit required) | `@EndYear int` | `String(year)` |

`ArgumentNullException.ThrowIfNull(request)` is in the controller (`:73`).

### b) `resultData`

`null`. The procedure's `SELECT @UserCertificationPeriodID` is discarded.

### c) Service logic

`CertificationPeriodsService:109-134`.

- `request == null || DioceseID <= 0 || CertificationPageUserID <= 0` -> 400.
- Otherwise **always 200 "Saved Successfully."**: the `int` result is ignored and there is no failure branch.
- Exception -> 500. This covers "User is not in the Diocese" raised by the procedure, a non-numeric year, and a missing `DioceseSettings` row (`StartDate` NULL insert).
- Years are not range-checked, and `startYear <= endYear` is not checked.

### d) Procedure

`Diocese.administration_insertupdateUserCertificationPeriod` (`StroredProc:96`), with `@DioceseID`, `@UserID`, `@UserCertificationPeriodID`, `@StartYear`, `@EndYear` (`CertificationPeriodsRepository:54-64`).

- `StartDate` = the diocese year-start month and day of `@StartYear`. `EndDate` = `StartDate + (EndYear - StartYear) years - 1 day`.
- Check: `@UserID` belongs to an organization with `o.DioId = @DioceseID`, else `RAISERROR` -> 500.
- `@UserCertificationPeriodID = 0`: `INSERT PD.UserCertificationPeriods (UserID, StartDate, EndDate)`.
- Otherwise: `UPDATE PD.UserCertificationPeriods SET StartDate, EndDate WHERE UserCertificationPeriodID = @UserCertificationPeriodID`. This is **not restricted to `@UserID` or to the diocese**.

**Diocese restriction: `userId` restricted; `certificationPageID` NOT restricted.** With any own-diocese user id, the certification period of **any user in any diocese** can be overwritten by its id. The dates are computed with the caller's diocese year start.

### e) Size

One row.

---

## 22. `POST api/v1/SecureMessage/SendMessage`

### a) Parameters

`SecureMessageController:28-33`: body `SecureMessageInputs.SendSecureMessage` (`SecureMessageInputs:13-44`). There is no diocese or user parameter.

| Property | C# type | Binding | React sends (`SUP/services/secureMessage/secureMessageService.ts:43-60`) |
|---|---|---|---|
| `name` | `string` | implicit required | trimmed (UI max 50) |
| `preferredContactMethod` | `string` | implicit required | `"1"` (Telephone, default) or `"2"` (Email) |
| `emailAddress` | `string` | implicit required | trimmed (UI max 50, e-mail pattern) |
| `phone` | `string` | implicit required | digits only (`stripContactValue`), at least 10 |
| `subject` | `string` | implicit required | trimmed (UI max 50) |
| `message` | `string` | implicit required | trimmed (UI max 500) |

The server has no length limits.

### b) `resultData`

`null`.

### c) Service logic

`SecureMessageService:14-72`

1. `input == null` -> 400.
2. **To** = `SMTPMailConfig:ContactUsMailId` from appsettings, else the constant `DioceseSupportModules.ContactUsMailId` = `support@optionc.com` (`Constant.cs:877`).
3. `preferredContactMethod`: `"2"` -> "Email", `"1"` -> "Telephone", blank -> "Telephone", anything else is used verbatim (HTML-encoded).
4. The body is HTML. Name, preferred contact, e-mail, phone and message are each `WebUtility.HtmlEncode`d. It is wrapped by `SMPTService.FormatMailContent` (OptionC logo from `SMTPMailConfig:LoginURL` and the disclaimer "Please do not respond directly to this email...").
5. `SMPTService.SendMail(subject.Trim(), body, to, cc: emailAddress.Trim())` (`SMTPService.cs:75-168`):
   - From = `SMTPMailConfig:MUserName` with `DisplayName`.
   - **CC = the e-mail typed by the caller**, split on `;` (several CC addresses are possible).
   - Only when `SendMailFlag == "1"`; at most 2 tries.
   - Returns `false` when the flag is off, an address is invalid, the subject has CR/LF, or SMTP fails.

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| Sent | 200 | "Email sent successfully." (`MessageCatalog:398`) | 200 |
| Not sent (including `SendMailFlag` off) | 203 | "Failed to send message." (`MessageCatalog:215`) | **400** |
| Exception | 500 | "Failed to send message." | 500 |

- Nothing is stored and there is no audit row.
- The sender's identity (user, diocese) is not taken from the token or added to the mail; only what was typed is sent.

### d) Procedure

None.

**Diocese restriction: not applicable** (no id). The risk is mail relay (see Findings).

### e) Size

Unbounded strings. No rate limit.

---

## Screen: File Library List (`/file-library-list`)

Files: `A/routes/index.tsx:52-62`, `A/pages/fileLibrary/FileLibraryPage.tsx` (FLP), `A/pages/fileLibrary/partials/FileAccessLogModal.tsx`, `A/services/fileLibrary/fileLibraryService.ts`, `A/utils/fileLibrary/fileLibraryParsers.ts` (PAR).

**Data**

- Call: `GET FileLibrary/GetFileList?dioceseId` on load, after a delete and on Retry (FLP:59-74).
- The parser (PAR:73-84) accepts camelCase or PascalCase and a single object or an array. `IsAvailable` is true for `true/1/"true"/"1"`. Rows are **re-sorted by ID descending** on the client.

**Layout**

- Card title "File List"; header button "Add New File" goes to `/file-library-list/add` (FLP:215-257).
- Grid `CustomDataTable`, table title "File List":
  - client-side paging, 25 rows per page (25/50/75/100);
  - global search, column filters, export PDF/Excel/Print/CSV (file `File_Library_List`);
  - every column sortable except Actions.

| Header | Field | Notes |
|---|---|---|
| Actions | – | Icons: edit ("Edit details", goes to `/file-library-list/edit` with **router state** `{fileUploadId}`), delete ("Delete file"), history ("Access history logs", opens the modal) |
| Title | `Title` | link to edit (router state) |
| Description | `Description` | |
| Target Schools | `TargetSchools` | API text |
| Target Audience | `TargetAudience` | API text |
| Date Added | `AddedDate` | `MM/dd/yyyy` (text sort) |
| Start Date | `StartDate` | same |
| End Date | `EndDate` | same |
| Available | `IsAvailable` | lowercase "yes"/"no" |

- There is no preview action in the grid.

**Delete**

- Confirmation `CommonAlertDialog`: title "Delete this item?", text `Are you sure you want to delete "{Title}"?`, buttons "Delete" / "Cancel" (focus on Cancel).
- Success toast "File deleted successfully.", built in the UI.
- Error fallback "Unable to delete this file right now. Please try again.".

**States**

- Loader "Loading file library" / "Fetching files…".
- Error EmptyState "Unable to load file library" + message + "Retry".
  - Fallback "Unable to load the file library list right now. Please try again."
  - Without a diocese: "Diocese context is required to load file library."
- Empty: the grid default "No data available".

**Access log modal**

- `BaseModal` xl, title `"{FileName} Access Log"`; it reads " Access Log" while loading.
- Inner table "Access Log": all columns sortable, search on, no paging or export.
- Columns:

| Header | Field | Format |
|---|---|---|
| First Name | `FirstName` | |
| Last Name | `LastName` | |
| School | `OrganizationName` | |
| First Accessed | `FirstAccessed` | date + h:mm AM/PM |
| Last Accessed | `LastAccessed` | same |

- Loader "Loading access logs...".
- Error is an unstyled `alert alert-danger`: "Unable to load access logs. Please try again." / "File context is missing.".
- Button "Close".

**Toasts** (whole module): titles are "SUCCESS" / "ERROR" (`S/components/common/CustomToastMessage.tsx:111,116`), not the page name. Success texts are UI-built and the API `statusMessage` is never shown.

## Screen: File Library Add / Edit (`/file-library-list/add`, `/file-library-list/edit`)

Files: `A/pages/fileLibrary/AddEditFilePage.tsx` (AEF), `A/validator/FileLibraryValidator.ts` (VAL), `A/utils/fileLibrary/{fileLibraryDate,fileLibrarySelect}.ts`, `A/constants/fileLibrary/fileLibrary.constants.ts`, `S/components/formControls/FileUpload.tsx`.

**Routing and load**

- Mode = `pathname.endsWith("/add")` (AEF:197). Edit takes `fileUploadId` from router state only; without it the page redirects to the list (AEF:198-252).
- Title "New File Upload" / "File Details" (AEF:368). Section "General Information" with the mandatory indicator.
- Load: `GetFileDetails` (with id 0 on add) for the dropdown options and the record.
- Loader "Loading upload form" / "Loading file details form" + "Fetching file library details…".
- Load error: `CommonAlert` "Unable to load form" + "Retry".
  - Fallback "Unable to load file library details. Please try again."
  - Without a diocese: "Diocese context is required.".

**Form**

| Label | Control | Required | Limits | Default | Messages | Options |
|---|---|---|---|---|---|---|
| File | Add: `FileUpload variant="file"`. Edit: read-only `ExistingFileCard` (name, extension, eye preview), **no replace** | add only | accepted `.pdf,.doc,.docx,.xls,.xlsx,.csv,.txt,.png,.jpg,.jpeg` (extension or MIME); **max 5 MB**; single file | – | "This field is required." / "Selected file type is not accepted." / "File must be 5MB or smaller." | – |
| Title | InputField "Enter Title" | yes | 50 | "" | "This field is required." | – |
| Description | InputField "Enter Description" | no | 100 | "" | – | – |
| Start Date | DatePicker `MM/dd/yyyy` | yes | add: min today | "" | "This field is required." / "Enter a valid date." / add only: "Date must be today or in the future." | – |
| End Date | DatePicker | yes | min = start | "" | "This field is required." / "Enter a valid date." / "End date must be on or after start date." | – |
| Schools | Dropdown "Select a school" | yes | | from `IsSelected` | "This field is required." | API `Schools.SelectOption` (`{id: Value, value: Display}`) |
| Target Audience | Dropdown "Select target audience" | yes | | from `IsSelected` | same | API `Targets.SelectOption` |
| Is Available | Checkbox | – | | **true** | – | – |

- Drop-zone texts: "Click to upload or drag and drop" / "Supported: .pdf, .doc, .docx, .xls, .xlsx, .csv, .txt, .png, .jpg, .jpeg • Max 5MB".
- Invalid form toast: "Please fill in the required fields.".

**Buttons**

- Footer "Save" (spinner while saving) and "Cancel" (goes to the list).
- Success toast "File added successfully." / "File updated successfully." (UI-built), then back to the list.
- Error fallback "An error occurred while saving the file. Please try again.".

**Preview** (edit only, eye button)

- Calls `PreviewFile?dioceseId&fileName={Name}` as a blob and shows it in the app's `FilePreviewModal`:

| File type | Shown as |
|---|---|
| Images | `<img>` with zoom |
| PDF | PDF panel |
| DOCX | DOCX panel |
| XLSX / XLS | sheet panel |
| CSV / TXT / JSON / RTF | text panel |
| `.doc` | "Legacy Word (.doc) preview is not supported" |
| PPT / PPTX | "PowerPoint preview requires server conversion" |
| Other | "Preview is not available for this file type" |

- Over 15 MB: "File is too large for inline preview".
- Unsupported types offer a "Download" button.
- Error toast fallback "Unable to load the file preview. Please try again.". The blob error body is never parsed, so the user sees the HTTP status text.

**Parser notes**

- The parser reads `FileSize`, `ContentType`, `FileUrl`, `ThumbnailUrl`, which the API never returns.
- It does not read `AddedDate`.
- `IsSelected` `"True"` would not be recognised (the API sends `"1"`, so it works).

## Screen: Training Event List (`/training-event-list`)

Files: `A/pages/training/TrainingEventListPage.tsx`, `A/utils/training/{trainingParsers,trainingFormatters}.ts`, `A/constants/training/training.constants.ts`.

**Layout and data**

- Card "Event List"; header button "Add New Event" goes to `/training-event-list/add`.
- Dropdown "Time Period Filter":

| Value | Label |
|---|---|
| -1 (default) | All Events |
| 1 | 1 Month Back |
| 2 | 2 Months Back |
| 3 | 3 Months Back |
| 4 | 4 Months Back |
| 5 | 5 Months Back |
| 6 | 6 Months Back |

- A change reloads `GetEventList?dioceseId&monthsBack`.
- The parser reads `TrainingEvents.TrainingEvent` (array or object) and **sorts by ID descending**. `City` and `State` are not read (`trainingParsers.ts:72-87`).
- Grid: client paging 25 (25/50/75/100/All), search, column filters, export `Training_Event_List`.

| Header | Field | Format |
|---|---|---|
| Actions | Edit / Delete icons | Edit goes to `/training-event-list/edit`, router state `{eventId, monthsBack}` |
| Training | `Title` | link to edit |
| First Session | `StartDateTime` | `MM/DD/YYYY h:mm AM` |
| Registration Starts | `RegistrationStartDate` | `MM/DD/YYYY` |
| Registration Ends | `RegistrationEndDate` | `MM/DD/YYYY` |
| # of Sessions | `NumberOfSessions` | right aligned |
| Capacity | `Capacity` | right aligned |
| Registrations | `RegistrationCount` | right aligned |

**Delete**

- Confirmation "Delete this item?" / `Are you sure you want to delete "{title}"?` / "Delete" / "Cancel".
- Toast "Training event deleted successfully." (UI-built).
- Error fallback "Unable to delete this training event right now. Please try again.".

**States**

- Loader "Loading training events" / "Fetching event list…".
- Error EmptyState "Unable to load training events" + "Retry".
  - Fallback "Unable to load the training event list right now. Please try again."
  - Without a diocese: "Diocese context is required to load training events.".

## Screen: Training Event Add / Edit (`/training-event-list/add`, `/add-training-event`, `/training-event-list/edit`)

File: `A/pages/training/TrainingEventAddPage.tsx`; rules in `A/validator/TrainingEventValidator.ts`, parser `A/utils/training/trainingDetailsParsers.ts`.

**Routing and load**

- Mode = `pathname.endsWith("/add")`. **`/add-training-event` is therefore treated as edit** with no id and redirects to the list.
- Edit id from router state `eventId`.
- Title "Add Event" / "Edit Event". Sections "General Information", "Content", "Event Type", "Event Location", "Event Sessions" (with an "Add" button).
- Load: `GetEventDetails` (`eventId=-1` on add). On every category change: `GetSubCategories`, after which the sub-category is set to the first option.
- Loader "Loading add event form" / "Loading edit event form" + "Fetching training event details…".
- Error `CommonAlert` "Unable to load form" + "Retry". Not found: "This training event could not be found.".

**Form**

| Label | Control | Required | Limits | Default | Messages / options |
|---|---|---|---|---|---|
| Event Name | text "Enter Event Name" | yes | input 100, rule **90** | "" | "This field is required." / "Maximum 90 characters allowed." |
| Registration Starts | DatePicker | yes | min today (also on edit) | today (add) | required |
| Registration Ends | DatePicker | yes | min = start (calendar only) | today (add) | required |
| Content | RichTextEditor | yes | plain text 250 | "" | required / "Maximum 250 characters allowed." |
| Category | Dropdown "Select" | yes | | "" | API `Categories` |
| Sub Category | Dropdown "Select", disabled without a category | yes | | first option | API `SubCategories` / GetSubCategories |
| Time Type | Dropdown | yes | | first `TimeOfDays` option (add) | API `TimeOfDays` |
| Capacity | numbers only | yes | 4 digits | "" | "Enter a valid whole number." / "Maximum 4 characters allowed." / "Enter a value greater than zero." |
| City | letters only (strips "." and digits) | yes | 40 | "" | required / max |
| State | Dropdown | yes | | "" | constant `TRAINING_STATE_OPTIONS` (`training.constants.ts:24-77`): 50 states + PR + VI (no DC), id = 2-letter code |

Sessions (repeatable; "Add" appends; delete icon only when there is more than one row; no confirmation):

| Label | Control | Rules |
|---|---|---|
| Start Time | DateTimePicker | required; date >= Registration Starts: "Start Time must be on or after Registration Start Date" |
| End Time | DateTimePicker | required; >= start: "End Time must be on or after Start Time" |
| Credit Hours | decimal, max 5 | "Enter a valid number." (`^\d+(\.\d{1,2})?$`) / "Enter a value greater than zero." |
| Instructor | letters only | max 90 |
| Location | letters only | max 90 |

**Buttons and messages**

- Footer "Save" / "Cancel".
- Toasts (UI-built): "Training event saved successfully." / "Training event updated successfully.".
- Error fallback "Unable to save this training event right now. Please try again.".
- Invalid form: "Please fill all the required fields.".

**Edit toolbar** (`A/components/training/TrainingEventEditToolbar.tsx`)

- "View Registrations ({RegistrationCount})" goes to `/training-event-list/{eventId}/registrations`.
- "Print Sign In Sheet": one menu item per saved session, "Print for {date}". It opens `{VITE_REPORTS_BASE_URL_V2 | https://reportv2.allnewoptionc.com}/DioAttendanceSignReport.aspx?DioceseID={id}&classID={sessionId}` in a new tab; this is an external legacy report outside this API.
- "Record Attendance": "Attendance for {date}" goes to `/training-event-list/attendance/{sessionId}`.
- An empty menu shows "No sessions available.".

## Screen: Training Event Registrations (`/training-event-list/:eventId/registrations`)

File: `A/pages/training/TrainingEventRegistrationsPage.tsx`; parser `A/utils/training/trainingRegistrationParsers.ts`.

**Layout and load**

- Card "Event Registrations"; the event title is parsed but not shown. Footer "Cancel" goes back to edit.
- Calls in parallel: `GetEventRegistrations` and `GetStaffLookup`.
- Loader "Loading event registrations" / "Fetching registrants…".
- Error EmptyState "Unable to load registrations" + "Retry".

**Email list**

- Toggle "Hide Email List" / "Show Email List" (shown by default).
- The box reads "Email List: " followed by the e-mails joined with "; ", or "No registrant emails available.".

**Individual staff**

- Help text "To add individual staff members from any school to this event, search using the input below (more than one member can be added at one time)."
- `MultiSelect` with a client-side "contains" search over the full lookup.
- Button "Add Selected Staff Members". With nothing selected: "Select at least one staff member to add.".
- Call: `RegisterUsers {eventId, usersList:"12,34"}`.
- Toast "Selected staff members were added to this event.".

**Whole school**

- Help text "To add all staff members from a single school to this event, select the school and use the buttons below."
- Dropdown with the `Schools` options; the first one is preselected.
- Buttons "Add All School Members" / "Remove All School Members". Without a school: "Select a school first.".
- Confirmations:

| Action | Title | Text | Confirm button |
|---|---|---|---|
| Add | "Add School Members" | "Add all staff members from the selected school to this event?" | "Add" |
| Remove | "Remove School Members" | "Remove all staff members from the selected school for this event?" | "Remove" |

- Call: `UpdateEventRegistrationSchool`.
- Toasts "School members were added to this event." / "School members were removed from this event.".

**Grid "Registrants"** (export `Training_Event_Registrations`)

- Columns: #, First Name, Last Name, Teaches, Email, Phone (formatted), School, Status (`RegistrationStatus`), action.
- Action by row:
  - `RegistrationStatusID != 0`: "Add to event", no confirmation.
  - Status 0 and `AttendanceCount == 0`: "Unregister", with confirmation "Unregister User" / "Unregister {First} {Last} from this event?" / "Unregister".
  - Otherwise: no button.
- Toasts "User was unregistered from this event." / "User was added to this event.".
- No capacity check.

## Screen: Training Event Attendance (`/training-event-list/attendance/:sessionId`)

File: `A/pages/training/TrainingEventAttendancePage.tsx`; parser `A/utils/training/trainingAttendanceParsers.ts`.

- Card "Event Attendance", subtitle "Session: {MM/DD/YYYY h:mm AM}". Footer "Cancel" goes to edit (if the router state has an event id) or to the list.
- Grid (export `Training_Event_Attendance`):
  - columns #, "Attended?" (checkbox, exported as Yes/No), First Name, Last Name, Email, Phone, School;
  - the header checkbox selects all and sends `userId: -1`.
- Every change saves immediately with `UpdateEventAttendance`. Toast "Attendance updated successfully.".
- Error fallback "Unable to update attendance right now. Please try again." and a reload.
- Loader "Loading event attendance" / "Fetching registrants…".
- Error EmptyState "Unable to load attendance" + "Retry".

## Screen: PD Certification Periods (`/pd-certification-periods`)

Files: `A/routes/index.tsx:24-25`, `A/pages/certificationPeriods/CertificationPeriodsPage.tsx` (CPP), `A/services/certificationPeriods/certificationPeriodsService.ts`, `A/utils/certificationPeriods/certificationPeriodsParsers.ts` (CPR).

**Layout and load**

- Card "Certification Periods" (CPP:194).
- Dropdown "Filter by School" (CPP:197-205): options "All Schools" (`-1`, default) plus `GetCertificationPeriodsList` `Schools.SelectOption`. Load failure toast: "Failed to load school filters." (CPP:33).
- Each change calls `GetCertificationList?organizationId&periodLength=-1` (CPP:42-67). Error: `CommonAlert` with fallback "Failed to load certifications." (CPP:54).
- Loader "Loading page requirements…" (CPP:184); the grid has its own loading state.

**Grid** (CPP:111-221)

- Client paging 25, export `CertificationPeriods`, no column manager.

| Header | Field | Notes |
|---|---|---|
| School | `OrganizationName` | sortable |
| Name | `FirstName LastName` | sortable |
| Certification Range | two native `<select>`s: start year (`MinimumStartYear` .. `MaximumStartYear`) "to" end year (`MinimumEndYear` .. `MaximumEndYear`) | not exported |
| Action | "Save" button (success style, per row) | right aligned |

**Parser and save**

- The parser **keeps only rows with `ID > 0 && UserID > 0`** (CPR:76). Users without a current period (no `ID`) are not shown, so a first period can never be created from this screen. The insert branch of the procedure is unreachable from the UI.
- Save sends `{certificationPageID: row.id, certificationPageUserID: row.userId, startYear: "YYYY", endYear: "YYYY"}` to `POST CertificationPeriods/UpdateCertificationPeriodsList` (CPP:75-91).
- Toast "Certification period updated successfully." (UI-built), then a reload.
- Error fallback "Failed to update certification period.". The service's `assertApiSuccess` reads only `response.message` (`certificationPeriodsService.ts:9-14`), so the API `statusMessage` is never shown.

**Other**

- There is no validation that start <= end. No confirmation.
- Fallback years when the API omits them: max start = current year + 5, min end = 2000, max end = current year + 10.

## Screen: FAQ (`/faq-details`)

Files: `SUP/routes/index.tsx:7-16`, `SUP/pages/faq/FaqPage.tsx`, `SUP/components/faq/FaqAccordion.tsx`, `SUP/constants/faq/faq.constants.ts`.

- Static. **No API call.**
- Card title " Frequently Asked Questions" (with a leading space, `FaqPage.tsx:7`).
- Accordion, one item open at a time, chevron icon. Three items from constants:
  1. "What is the diocese site?"
  2. "Who has access to information on this site?"
  3. "Why don't all of the schools in my diocese don't show up in this site?", with three bullets:
     - the school does not share;
     - not an OptionC customer;
     - restricted by the administrator.
- The texts contain typos ("personel", "certains", the double "don't").
- Linked from the header (`designSystem/layouts/partials/main/HeaderPortals.tsx:179`) and the footer (`MainFooter.tsx:37`).

## Screen: Contact Information (`/contact-information`)

File: `SUP/pages/contactInformation/ContactInformationPage.tsx`; constants `SUP/constants/secureMessage/secureMessage.constants.ts:19-57`.

- Static. **No API call.**
- Card "Support", heading "OptionC Contact Information", "Corporate Address": OptionC, Inc., 4 Shagbark Way, Fairport, New York-14450.
- Plain HTML table with columns Department / Sent Message / Telephone / Fax:

| Department | Sent Message | Telephone | Fax |
|---|---|---|---|
| New Membership / Sales | Contact Sales | 855.822.8418 **x2** | 585.486.1875 |
| Customer Support | Contact Support | 855.822.8418 **x1** | 585.486.1875 |
| Training | Contact Training | 855.822.8418 **x1** | 585.486.1875 |
| Billing Department | Contact Billing | 855.822.8418 **x4** | 585.486.1875 |

- Footer row: "Support services are available Mon - Fri 08:00AM to 05:00PM EST.".
- The "Sent Message" cells are plain text, not links.

## Screen: Send Secure Message (`/send-secure-message`)

Files: `SUP/routes/index.tsx:18-27`, `SUP/pages/contactSupport/ContactSupportPage.tsx` (CSP), `SUP/services/secureMessage/secureMessageService.ts`, `SUP/validator/SecureMessageValidator.ts`, `SUP/constants/secureMessage/secureMessage.constants.ts`.

**Load**

- Prefill: `GET Profile/GetProfile?siteLoginId` (`modules/profile/services/profileService.ts:98-106`, another controller). It fills:
  - Name = first + last name;
  - Email = `workEmailAddress`;
  - Phone = `workPhone` formatted `(xxx) xxx-xxxx` (CSP:81-115).
- Without a session: "Unable to resolve the current user session.". Load error: card "Support" + `CommonAlert` "Unable to load page".
  - Fallback "Unable to load your contact information right now. Please try again.".
- Loader "Loading contact support" / "Fetching your profile details…".

**Form**

- Card "Contact Support". Sections "Your Information" (with the mandatory indicator) and "Your Message". Validation on change.

| Label | Control | Required | Max | Default | Messages / options |
|---|---|---|---|---|---|
| Name | InputField "Enter Name" | yes | 50 | profile | "This field is required." / "Maximum 50 characters allowed." |
| Preferred Method of Contact | Dropdown | yes | | "1" | `1` Telephone, `2` Email (constants:14-17) |
| Email | email "Enter Email" | yes | 50 | profile work e-mail | required / max / "Enter a valid email address." |
| Phone | tel "Enter Phone" | yes | 14 | profile work phone | "Phone number cannot start with 0." / "Please enter minimum 10 digits."; sent as digits only |
| Subject | InputField "Enter Subject" | yes | 50 | "" | required / max |
| Message | Textarea (5 rows) "Enter Message" | yes | 500 | "" | required / max |

**Buttons and messages**

- "Send Message" (spinner) and "Cancel" (goes to `APP_HOME_PATH`).
- Invalid form toast "Please fill in the required fields.".
- Success:
  - toast = the API `statusMessage` ("Email sent successfully."), fallback "Mail sent successfully.";
  - then a success panel: title "Your message was sent!", text "Thank you for contacting support. We will review your request and respond to you as soon as possible.".
- Error: the API message (camel or Pascal casing), else the fallback "Mail not sent.".
- This is the only screen in scope that shows the API message on success.

---

## Findings

### Security

1. **Diocese restriction per endpoint** (as implemented in SQL and C#):

| Endpoint | Verdict | Reason |
|---|---|---|
| FileLibrary/GetFileList | Restricted | `fu.DioceseID = @DioceseID` |
| FileLibrary/GetFileDetails | Restricted | `fu.DioceseID = @DioceseID AND fu.ID = @FileUploadID` |
| FileLibrary/GetFileAccessLog | Restricted | both parts filter `fu.DioceseID = @DioceseID` |
| FileLibrary/PreviewFile | Restricted (by folder) | reads only from `.../FileLibrary/Diocese/{dioceseId}/`, `Path.GetFileName`; no record, availability or date check |
| FileLibrary/SaveFile | **Add restricted; edit NOT restricted** | `updateFileUpload` has `WHERE DioceseID = DioceseID` (tautology): any diocese's file record can be changed by `Id` |
| FileLibrary/DeleteFile | **NOT restricted** | `deleteFileUpload` has the same tautology: any diocese's file record can be deleted by id |
| Training/GetEventList | Restricted | `e.DioID = @DioceseID` |
| Training/GetEventDetails | Restricted | event and lookups by `DioID` |
| Training/GetSubCategories | Restricted | `dsc.DioID = @DioceseID` |
| Training/GetEventRegistrations | Restricted (event) | shows registrants of other dioceses if they were added (see 16) |
| Training/GetStaffLookup | Restricted | `o.DioId = @DioceseID` |
| Training/GetEventAttendance | Restricted | `e.DioID = @DioceseID` |
| Training/SaveEvent | **Event restricted; session PD update NOT restricted** | `UPDATE SMS.ProfessionalDevelopmentEvents_BASE` joins any `SessionID` in `sessions[]`, not only those of `@EventID` |
| Training/RegisterUsers | **Users restricted; `eventId` NOT restricted** | users must be in the diocese, but the event is never checked |
| Training/UpdateEventRegistration | Restricted | delete or update joins `e.DioID = @DioceseID` |
| Training/UpdateEventRegistrationSchool | **Event restricted; `organizationId` NOT restricted** | registers or removes the whole staff of any organization of any diocese; their PII then appears in GetEventRegistrations |
| Training/UpdateEventAttendance | Restricted | `@Users` built from the diocese event only |
| Training/DeleteEvent | Restricted | `DioID = @DioceseID` |
| CertificationPeriods/GetCertificationPeriodsList | Restricted | `o.DioId = @DioceseID` (diocese from the claim) |
| CertificationPeriods/GetCertificationList | Restricted | `o.DioId = @DioceseID` |
| CertificationPeriods/UpdateCertificationPeriodsList | **`userId` restricted; `certificationPageID` NOT restricted** | `UPDATE ... WHERE UserCertificationPeriodID = @id` with no user or diocese check |
| SecureMessage/SendMessage | Not applicable (no id) | mail relay risk (see 7) |

2. **Endpoints that must leave the allow-list or be fenced before any HTTP sync or migration:**
   - FileLibrary/SaveFile (edit path) and FileLibrary/DeleteFile;
   - Training/SaveEvent (update path), Training/RegisterUsers, Training/UpdateEventRegistrationSchool;
   - CertificationPeriods/UpdateCertificationPeriodsList.

   A fence means checking first, inside the diocese, that the id belongs to the caller's diocese:
   - for `FileUploads.DioceseID`, `PD.Events.DioID` + `OrganizationID IS NULL` + `IsDeleted = 0`;
   - each session id belongs to the event;
   - the organization is in `Diocese.getSchools(@DioceseID, ...)`;
   - the period belongs to `@UserID`.

   The new service must apply these checks itself, in its own procedures.
3. **Writes always report success.** Because of `SET NOCOUNT ON` and `ExecuteAsync`, every write returns "Saved Successfully." / "Updated Successfully." / "Deleted Successfully." even when nothing was written (foreign, unknown or deleted id). A caller cannot tell a blocked write from a real one.
4. **SaveFile uploads are unsanitised.**
   - `file.FileName` is used with only spaces removed: no `Path.GetFileName`, no extension or MIME allow-list, no size limit beyond the Kestrel default.
   - A file name containing directory parts or a rooted path can therefore escape the diocese folder (`Path.Combine`). This is a path-traversal write; the exploit was not executed.
   - Any type can be stored. SVG is served by PreviewFile `inline` as `image/svg+xml`, which allows stored script in the API origin.
   - The same name silently **overwrites** another file of the diocese.
   - The 5 MB and extension rules exist only in the React control.
5. **Uploads land under a static-file folder.**
   - The Diocese API has no `ApplicationFilePath:Doc_BasePath`, so files go to `{working dir}/wwwroot/images/attachments/FileLibrary/Diocese/{id}/`.
   - `app.UseStaticFiles()` (`Program.cs:67`) runs outside `RequireAuthorization`. When the working directory is the content root (the default for `dotnet run` and IIS in-process), every uploaded file can be **downloaded anonymously** at `/images/attachments/FileLibrary/Diocese/{dioceseId}/{name}`, bypassing the token.
   - Deleted records leave their files there.
6. **No role or permission checks** on any of the 22 endpoints, and none in the React pages: any signed-in diocese user can manage files, events, attendance and certification periods. GetEventRegistrations, GetStaffLookup and GetCertificationList return staff names, e-mails and phones for the whole diocese (up to 1,747 rows) with no paging.
7. **SendMessage is an open relay to arbitrary addresses.**
   - The typed `emailAddress` is added as **CC**, split on `;`, so any signed-in user (anyone, in the committed code) can make the OptionC SMTP account send a mail with an arbitrary subject and text to any list of addresses.
   - There is no rate limit and no captcha.
   - The sender's real identity (token user, diocese) is not included.
   - The body is HTML-encoded, but the subject is used raw (CR/LF is rejected by `MailMessage`, which only causes "Failed to send message.").
8. **The diocese comes from the request in the committed code.** Without the uncommitted `TokenScopeMiddleware`, `dioceseId` is a free query value on 19 endpoints, so every "Restricted" verdict above holds only for the diocese the caller chooses. The new service must take the diocese from `UserContextData` only.
9. **Hard-coded diocese ids in procedures:**
   - 177 (demo schools kept) in `general_getStaffLookupPage` and the certification procedures;
   - 176 (PD record date = session end instead of start) in `administration_updateTrainingEventAttendance`.

   These must not be carried over blindly.

### Defects

10. `getFileUploadDetailsPage` returns `TargetAudience` from `OrganizationTypeID = 4/9` instead of `AvailableToGroup`, so "Staff" and "Administrators" never appear in details.
11. `insertFileUpload` / `updateFileUpload` map any `@SchoolID` other than 1 or 2 to Religious Ed. The C# comment "Use 0 for all schools" is wrong (0 means Religious Ed).
12. SaveFile:
    - writes the file before the insert, so a failed insert leaves an orphan file;
    - an edit cannot replace the file;
    - `Title` (varchar 50) and `FilePath` (varchar 100) are silently truncated, and a truncated `FilePath` breaks Preview;
    - `StartDate` and `EndDate` are passed as `DbType.String`, which is culture-dependent.
13. DeleteFile removes neither the physical file nor the access logs.
14. GetEventList with `monthsBack > 0` applies a second C# filter that also **drops future events** (first session after today), and the procedure filter uses the last session while the C# filter uses the first. The list shows nothing upcoming for "1-6 Months Back".
15. Events with an unknown `@State` (`StateID` NULL) or with no session disappear from the list and details (inner joins). `insertTrainingEvent` stores `TimeOfDayID` 0 as 0, while the update maps 0 to NULL.
16. `updateTrainingEvent` silently keeps removed sessions that have attendance, edits soft-deleted events (no `IsDeleted` check), and contains the no-op `TimeOfDayID = TimeOfDayID`. SaveEvent has no server validation at all (title, dates, capacity overflow of `smallint`, empty `creditHours` -> 500, `dioceseId` 0 accepted).
17. Procedure business errors are lost: "Registration cannot be removed if the user has attended a session.", "Event not found" and "User is not in the Diocese" are re-raised by the CATCH blocks as XML strings and returned as the generic 500 text.
18. RegisterUsers:
    - `@UsersList varchar(1000)` silently truncates long lists (the last id may be cut into a different id);
    - any user type of the diocese can be registered;
    - no capacity check (`Capacity` is never enforced by any procedure).
19. GetStaffLookup never passes `@Search`, so the whole staff list is returned and searched on the client.
20. GetSubCategories does not validate `dioceseId`. GetEventDetails, GetFileDetails and GetEventList do not validate their id parameters.
21. CertificationPeriods:
    - `@PeriodLength` is unused;
    - `UpdateCertificationPeriodsList` always returns 200 and never checks the procedure result or `startYear <= endYear`;
    - a user with two current periods appears twice;
    - the React parser hides every user without a current period (`ID` absent), so no first period can be created;
    - the React error path reads only `response.message`.
22. Session date format differs: details return `yyyy-MM-dd HH:mm:ss` (style 120, with a space), the list returns ISO with `T`. React keeps unparsed strings unchanged.
23. SendMessage returns 400 "Failed to send message." whenever `SMTPMailConfig:SendMailFlag` is not `"1"` (for example in Development), so the screen always fails there.
24. Messages:
    - `ErrorMessages.UpdateFailed` reads "Unable to Updated record." (grammar);
    - SaveFile answers "Saved Successfully." also for an edit;
    - success toasts in the File Library, Training and Certification screens are UI-built with the titles "SUCCESS" / "ERROR", contrary to rule F-11.
25. React:
    - `/add-training-event` redirects to the list;
    - edit pages depend on router state (no refresh or bookmark);
    - `monthsBack` is carried but never restored;
    - City, Instructor and Location strip digits and punctuation ("Room 101", "St. Louis");
    - Event Name input allows 100 characters but the rule allows 90;
    - a category without sub-categories cannot be saved;
    - list dates sort as text;
    - the access-log modal title reads " Access Log" while loading;
    - the access-log error uses Bootstrap classes in a Tailwind app;
    - the FAQ texts contain typos.

### Open questions

26. Should the diocese manage files of *its* schools only, and must `IsAvailable` / start and end dates restrict Preview? Today Preview ignores them, and the school portals that write `FileLibraryAccessLogs` are outside this API.
27. Storage target for the new service: local disk under `ApplicationFilePath:Doc_BasePath` (the Catholic Connect rule: never the gateway `wwwroot`, never a static folder) or Blob. Also how to migrate the 106 existing files from the legacy folder.
28. Should RegisterUsers and UpdateEventRegistrationSchool be limited to staff (`Permission IN (4,9)`) of schools in `getSchools` for the diocese, and should capacity be enforced?
29. Is the "Print Sign In Sheet" report (`reportv2 .../DioAttendanceSignReport.aspx`) to be rebuilt, or kept as an external link?
30. Who receives secure messages in the new system (`ContactUsMailId` or a per-environment address)? Should the copy to the sender be kept, but sent only to the signed-in user's own address from `UserContextData`?
31. Should the hard-coded diocese 176 rule (PD date = session end) and the demo-diocese 177 exception be kept as settings?
32. Should the Certification Periods screen let a first period be created for users on the default range (the insert branch exists in the procedure but the UI hides those users)?
