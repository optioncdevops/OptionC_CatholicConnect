# Inventory C: Catholic Schools, School Directory, Student Search

Read-only analysis of the legacy OptionC Diocese API (`D:\Project\OptionC_React_SRC`) for six endpoints and four screens of the legacy React app `FrontEnd\diocese`. Every path below is relative to the legacy root. Procedure texts were read from the legacy database copy `optionccom` on the dev SQL Server (`OBJECT_DEFINITION`, SELECT only); none of the five procedures exists as a `.sql` file in the legacy repo (the repo has only 5 unrelated scripts under `Scripts/`). Row counts quoted under "Size" come from SELECT COUNT queries on that dev copy.

## Source files

| Short name | Path (relative to legacy root) |
|---|---|
| CatholicSchoolController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Organization/CatholicSchoolController.cs` |
| CatholicSchoolDirectoryController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/People/CatholicSchoolDirectoryController.cs` |
| StudentSearchController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/People/StudentSearchController.cs` |
| CatholicSchoolService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Organization/CatholicSchoolService.cs` |
| CatholicSchoolDirectoryService | `BackEnd/OptionCService/OptionC.DioceseService/Service/People/CatholicSchoolDirectoryService.cs` |
| StudentSearchService | `BackEnd/OptionCService/OptionC.DioceseService/Service/People/StudentSearchService.cs` |
| CatholicSchoolRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Organization/CatholicSchoolRepository.cs` |
| CatholicSchoolDirectoryRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/People/CatholicSchoolDirectoryRepository.cs` |
| StudentSearchRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/People/StudentSearchRepository.cs` |
| StroredProc | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/StroredProc.cs` |
| SQLParams | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/SQLParams.cs` (class `DBParameterName`) |
| ResultArgs | `BackEnd/OptionC.Common/ResultArgs.cs` |
| XmlJsonHelper | `BackEnd/OptionC.Common/XmlJsonHelper.cs` |
| MessageCatalog | `BackEnd/OptionC.Common/MessageCatalog.cs` (`ErrorCodes`, `ErrorMessages`) |
| BaseController | `BackEnd/OptionCMicroservice/OptionC.Base/BaseController.cs` |
| ResultArgsHandler | `BackEnd/OptionCMicroservice/OptionC.Base/ResultArgsResult.cs` |
| CommonServiceExtension | `BackEnd/OptionCMicroservice/OptionC.Base/CommonServiceExtension.cs` |
| Unused XML models | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Output/CatholicSchool{ListXml,DetailsXml,EnrollmentChartXml,ListResult,DetailsResult}.cs` (referenced by no code; they partly disagree with the real procedure output, see Findings) |
| React | `FrontEnd/diocese/src/modules/organization/...` and `FrontEnd/diocese/src/modules/people/...` (paths per screen below) |

## Common behaviour (applies to all six endpoints)

### Route, verb, authentication

| Item | Value | Source |
|---|---|---|
| Route template | `api/v1/[controller]/[action]`, e.g. `GET api/v1/CatholicSchool/GetList` | `BackEnd/OptionC.Common/Constant.cs:16`, `BaseController:17` |
| Action names | `GetList`, `GetDetails`, `GetEnrollmentChartData`; `GetSchools`, `GetContacts`; `Search` | `BackEnd/OptionC.Common/APIActionName.cs:2788-2793, 2830-2834, 2842-2845` |
| Verb | `[HttpGet]` on all six | controllers |
| `[Authorize]` | none: commented out on `BaseController:19`, absent on the three controllers | |
| Authorization policy | `DisableAuthenticationPolicy` replaces `IPolicyEvaluator` with `DisableAuthenticationPolicyEvaluator` **in both branches** (Development and every other environment), so every policy succeeds | `CommonServiceExtension:30-45`, `BackEnd/OptionCMicroservice/OptionC.Base/DisablePolicy.cs:7-18`, `BackEnd/OptionCMicroservice/OptionC.Diocese/Program.cs:50` |
| Caller identity | not used by any of the six endpoints: `dioceseId` and `siteLoginId` are plain `[FromQuery]` values chosen by the caller | |

### Envelope (serialized)

`ResultArgs` (`ResultArgs:5-13`). The Diocese API uses default `AddControllers()` (System.Text.Json, web defaults = camelCase); no `AddJsonOptions`, `PropertyNamingPolicy` or `AddNewtonsoftJson` exists in `OptionC.Base` or `OptionC.Diocese` (searched; the only `PropertyNamingPolicy` hits in the backend are local serializers in Family, Payment and SMS services). Nulls are not ignored.

| Serialized name | C# | Type | Meaning |
|---|---|---|---|
| `statusCode` | `StatusCode` | number (long), default 200 | Business status; also drives the HTTP status (below) |
| `statusMessage` | `StatusMessage` | string, default `"Success"` | Message text |
| `resultData` | `ResultData` | any | Payload (see each endpoint) |
| `errors` | `Errors` | array of `{ "field": string, "message": string }`, always `[]` here | Validation errors (unused by these endpoints) |
| `traceId` | `TraceId` | string (new GUID per response) | |
| `timestamp` | `Timestamp` | string (UTC ISO date) | |
| `rowUniqueId` | `RowUniqueId` | string or `null` (always `null` here) | |

HTTP status mapping (`BaseController:162-194`): `statusCode` 200 -> HTTP 200 with body; 204 -> `NoContent()` (HTTP 204, **empty body**, the envelope is lost); 400 -> HTTP 400 with body; 404 -> HTTP 404; 500 -> HTTP 500 with body. `ResultArgsHandler.SetResultArgs` (`ResultArgsHandler:14-22`) does nothing when `StatusCode != 0`, which is always the case because the default is 200.

Status values (`MessageCatalog`): `ErrorCodes.Success = 200` (line 15), `NoRecordFound = 204` (19), `BadRequest = 400` (28), `InternalServerError = 500` (44), `NotFound = 404` (47). `ErrorMessages.Success = "Success"` (140), `NotFound = "Record not found."` (333), `NoRecordFound = "No record found."` (339), `BadRequest = "The request was invalid or cannot be served. The exact error should be explained in the error payload as above."` (372), `InternalServerError = "Sorry, something went wrong on our end. We're working to fix the issue. Please try again later."` (379).

### How `resultData` is built (XML to JSON)

Every procedure returns one `FOR XML PATH(...)` document. The repository reads it with `dapperHandler.QueryAsync<string>` and returns the row list (`rows?.ToList() ?? []`, never `null`). The service concatenates the rows and converts them with `XmlJsonHelper.ToJsonElement(xml)` (`XmlJsonHelper:130-140`): Newtonsoft `JsonConvert.SerializeXmlNode(doc, Formatting.None, omitRootObject: true)` (`XmlJsonHelper:79-92`), then `JsonDocument.Parse`. The result is a `JsonElement`, which System.Text.Json writes verbatim, so **the camelCase policy does not apply inside `resultData`: property names are the XML element names exactly as the procedure writes them (PascalCase, `ID`, `DOB`, ...)**. Consequences, verified with the same Newtonsoft version on sample XML:

| XML | JSON inside `resultData` |
|---|---|
| Root element (`<SchoolListPage>` etc.) | removed (`omitRootObject`), its children become the top-level properties |
| Every leaf value (numbers, bits, dates) | **string**: `"123"`, `"1"`/`"0"` for bits, `"2010-05-03T00:00:00"` for datetime |
| Column value `NULL` | element omitted, so the property is **absent** |
| Column value `''` inside a `TYPE` subquery | serialized by SQL Server as `<X/>`, so the property is `null` |
| One repeated child (one school, one student) | a single **object**, not an array |
| Two or more repeated children | an **array** |
| Empty document (`<SchoolDetailsPage/>`) | JSON `null`, so `resultData: null` with `statusCode` 200 |

When the procedure returns no row at all, `TryGetXmlString` fails and the services that use `TryAssignResult` set `resultData` to the raw empty list (`[]`) with status 200.

---

## 1. `GET api/v1/CatholicSchool/GetList`

### a) Parameters

`CatholicSchoolController:26-31`

| Name | Binding | C# type | Meaning | Sent by legacy React | From |
|---|---|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | Diocese whose schools are listed | yes (omitted when 0) | `useAuth().diocese.dioceseId`, from the login session in `sessionStorage`/`localStorage` (`FrontEnd/diocese/src/app/auth/sessionService.ts:43-99`) |
| `siteLoginId` | `[FromQuery]` | `int` | Site login of the user; restricts to the user's school groups | yes (omitted when 0) | `Number(user.userAccessId \|\| user.userId)` from the session (`userAccessId` is parsed from `userAccessId`/`SiteLoginID` of the login response, `app/auth/authParsers.ts:205`) |

### b) `resultData` shape

Procedure output (root `SchoolListPage`):

```json
{
  "TotalSchools": "12",
  "TotalSharingWithDiocese": "5",
  "TotalOptionCCustomer": "7",
  "TotalStudents": "2310",
  "Schools": {
    "Organization": [
      {
        "ID": "8601", "Phone": "5551234567", "Fax": "5557654321", "Principal": "Doe, Jane",
        "Enrollment": "312", "Name": "St. Mary School", "SharesDataWithDiocese": "1",
        "IsOptionCCustomer": "1", "LowGrade": "PK", "HighGrade": "8", "AllowDioceseLogin": "0",
        "Address": { "Street": "1 Main St", "City": "Springfield", "State": "IL", "Zip": "62701" }
      }
    ]
  }
}
```

| Property (as serialized) | Type | Meaning / rule |
|---|---|---|
| `TotalSchools` | string (int) | `COUNT` of schools in the list (always present) |
| `TotalSharingWithDiocese` | string (int), absent when no school | Schools with `Organization.OptionCSMS = 1` and share flag from `Diocese.getSchools` = 1 |
| `TotalOptionCCustomer` | string (int), absent when no school | Schools with `OptionCSMS = 1` |
| `TotalStudents` | string (int), absent when no school | Sum of `Students` over schools with `OptionCSMS = 1` (sharing or not) |
| `Schools` | object, absent when no school | Wrapper |
| `Schools.Organization` | object (one school) or array | One per school, ordered by `OrganizationName` |
| `.ID` | string (int) | `Organization.OrganizationID` |
| `.Phone` | string; `null` when not a customer; absent when NULL | `OrgMainPhone` only if `OptionCCustomer = 1`, else `''` |
| `.Fax` | string / `null` / absent | `OrgFax`, same rule |
| `.Principal` | string / `null` / absent | `FullName` ("Last, First") of the first enabled user with `IsPrincipal = 1 AND Permission = 9`, only if `OptionCCustomer = 1` |
| `.Enrollment` | string (int) | Count of enabled students (`UsersSimple.Permission = 3`, `IsLoginDisabled = 0`); returned for **every** school |
| `.Name` | string | `OrganizationName` |
| `.SharesDataWithDiocese` | `"1"` / `"0"` | `OptionCCustomer = 1 AND` share flag = 1 |
| `.IsOptionCCustomer` | `"1"` / `"0"` | `COALESCE(OptionCCustomer, 0)` |
| `.LowGrade` / `.HighGrade` | string | `GradeLevels.ShortDisplay` of the lowest/highest `DispOrder` among enabled students, `'Unknown'` when none |
| `.AllowDioceseLogin` | `"1"` / `"0"` | `COALESCE(Organization.AllowDioceseLogin, 0)` |
| `.Address` | object, always present (forced by `ISNULL(OrgAddress, '')`) | |
| `.Address.Street` | string, or `null` when the address is empty | `ISNULL(OrgAddress, '')` |
| `.Address.City` / `.State` / `.Zip` | string, absent when NULL | `OrgCity`, `OrgState`, `OrgPostalCode` |

### c) Service logic

`CatholicSchoolService:19-51`.

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| `dioceseId <= 0` or `siteLoginId <= 0` | 400 | `ErrorMessages.BadRequest` | 400 |
| Procedure returns XML | 200 | `"Success"` | 200, `resultData` as above |
| Procedure returns no row | 200 | `"Success"` | 200, `resultData: []` |
| `data == null` (cannot happen, repository never returns null) | 204 then message overwritten with `"Record not found."` | | 204, empty body |
| Exception (incl. `RAISERROR` from the procedure) | 500 | `ErrorMessages.InternalServerError` | 500 |

No mapping or computed field in C#; the organization type is fixed to `DioceseOrganizationTypeIds.CatholicSchool = 1` (`BackEnd/OptionC.Common/Constant.cs:868-873`).

### d) Procedure

`[Diocese].[organizations_getDiocesanSchoolListPage]` (`StroredProc:36`), called by `CatholicSchoolRepository:20-28` with `@DioceseID = dioceseId`, `@SiteLoginID = siteLoginId`, `@OrganizationTypeID = 1` (names `SQLParams:161,175,176`).

Logic: school set = `Diocese.getSchools(@DioceseID, @SiteLoginID, 0, @OrganizationTypeID)`; principal, student count, low/high grade per school via correlated `UPDATE`s on a temp table; computes `@Year` and `SchoolYearID` that are never used.

`Diocese.getSchools(@DioceseID, @SiteLoginID, @OnlyOptionCSMS, @OrganizationTypeID)` (table function) returns `dbo.Organization` rows with `DioID = @DioceseID AND IsDioceseSchool = 1`, matching type, excluding `'Available School'` and demo schools (both except in diocese 177); **when the site login is a member of any `Diocese.SchoolGroupMembers` row, only the schools of that login's school groups**; with `@OnlyOptionCSMS = 1` only `OptionCSMS = 1` schools.

Diocese restriction: **Restricted.** Every school comes from `getSchools`, which filters on `o.DioID = @DioceseID` (and on the login's school groups).

### e) Size

Not paged, no search parameter: one row per Catholic school of the diocese (the largest diocese on the dev copy has 6,092 type-1 schools, likely the demo diocese; real dioceses have tens to a few hundred). The procedure runs four correlated `UPDATE`s over `UsersSimple` per call. The UI pages, filters and searches client side (25 rows per page).

---

## 2. `GET api/v1/CatholicSchool/GetDetails`

### a) Parameters

`CatholicSchoolController:43-48`

| Name | Binding | C# type | Meaning | Sent by legacy React | From |
|---|---|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | Diocese | yes | session (`diocese.dioceseId`) |
| `siteLoginId` | `[FromQuery]` | `int` | Site login (school-group restriction) | yes | `Number(user.userAccessId ?? user.userId)` (note `??` here vs `\|\|` on the other pages) |
| `schoolId` | `[FromQuery]` | `int` | `OrganizationID` of the school | yes | `location.state.schoolId`, set by the Name link of the list page |

### b) `resultData` shape

Procedure output (root `SchoolDetailsPage`):

```json
{
  "School": {
    "ID": "8601", "Phone": "5551234567", "Fax": "5557654321", "Principal": "Doe, Jane",
    "Name": "St. Mary School", "SharesDataWithDiocese": "1", "IsOptionCCustomer": "1",
    "AllowDioceseLogin": "0",
    "Address": { "Street": "1 Main St", "City": "Springfield", "State": "IL", "Zip": "62701" }
  },
  "Enrollment": {
    "GradeLevel": [ { "Name": "Kindergarten", "Enrollment": "25" }, { "Name": "1", "Enrollment": "28" } ]
  }
}
```

| Property | Type | Meaning / rule |
|---|---|---|
| `School` | object, **absent** when the school is not found / not in the diocese | |
| `School.ID`, `.Phone`, `.Fax`, `.Principal`, `.Name`, `.IsOptionCCustomer`, `.Address{Street,City,State,Zip}` | as in GetList | Same rules (Phone/Fax/Principal only for `OptionCCustomer = 1`; principal via `LEFT JOIN UsersSimple ... IsPrincipal = 1`, which can return **several `School` elements** if a school has several principals) |
| `School.SharesDataWithDiocese` | `"1"`/`"0"` | `OptionCCustomer = 1 AND Organization.ShareDataWithDiocese = 1` |
| `School.AllowDioceseLogin` | `"1"`/`"0"` | `COALESCE(AllowDioceseLogin, 0)`, **forced to 1 when `@SiteLoginID = 301 AND @DioceseID = 119`** |
| `Enrollment` | object, absent when the school does not share data, is not an OptionC SMS school, or has no enabled student | |
| `Enrollment.GradeLevel` | object (one grade) or array | One per grade level, ordered by `GradeLevels.DispOrder` |
| `.Name` | string | `GradeLevels.GradeLevel` (long grade name) |
| `.Enrollment` | string (int) | `COUNT(DISTINCT UsersSimple.ID)` of enabled students in that grade |

There is no `CurrentEnrollmentTotal`; the React parser falls back to the sum of `GradeLevel.Enrollment`. School not found gives `<SchoolDetailsPage/>` -> `resultData: null`, status 200.

### c) Service logic

`CatholicSchoolService:60-86`. **No input validation** (no check of `dioceseId`, `siteLoginId`, `schoolId`). Success 200 `"Success"`; not found returns 200 with `resultData: null` (not 404); the `TryAssignResult` not-found branch is unreachable; exception 500 with `InternalServerError`.

### d) Procedure

`[Diocese].[organizations_getSchoolDetailsEditPage]` (`StroredProc:37`), `CatholicSchoolRepository:38-47`: `@DioceseID = dioceseId`, `@SiteLoginID = siteLoginId`, `@OrganizationID = schoolId`, `@OrganizationTypeID = 1` (procedure parameter order is `@DioceseID, @OrganizationID, @SiteLoginID, @OrganizationTypeID`; Dapper binds by name).

- School part: `FROM Diocese.getSchools(@DioceseID, @SiteLoginID, 0, @OrganizationTypeID) s JOIN dbo.Organization o ... WHERE o.OrganizationID = @OrganizationID AND o.DioId = @DioceseID`.
- Enrolment part: `FROM Diocese.getSchools(@DioceseID, @SiteLoginID, 1, @OrganizationTypeID) s JOIN dbo.UsersSimple us ... JOIN dbo.GradeLevels gl ON gl.GradeLevelID = us.GradeLevel WHERE s.OrganizationID = @OrganizationID AND s.SharesDataWithDiocese = 1 AND us.Permission = 3 AND us.IsLoginDisabled = 0`.

Diocese restriction: **Restricted.** `schoolId` must be returned by `getSchools` for the diocese (and the login's school groups) and `o.DioId = @DioceseID` is checked again; a foreign `schoolId` yields `resultData: null`.

### e) Size

One school plus at most ~15 grade rows. Small.

---

## 3. `GET api/v1/CatholicSchool/GetEnrollmentChartData`

### a) Parameters

`CatholicSchoolController:59-64`

| Name | Binding | C# type | Meaning | Sent by legacy React | From |
|---|---|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | Diocese | yes | session |
| `schoolId` | `[FromQuery]` | `int` | School `OrganizationID` | yes | `location.state.schoolId` |

No `siteLoginId`.

### b) `resultData` shape

Procedure output (root `SchoolEnrollmentChartData`):

```json
{ "ChartData": { "YearTotalEnrollment": [ { "YearName": "2011-2012SchoolYear", "TotalStudents": "301" } ] } }
```

| Property | Type | Meaning |
|---|---|---|
| `ChartData` | object, absent when no data | |
| `ChartData.YearTotalEnrollment` | object (one year) or array | One per school year, ordered by `SchoolYear.StartDate` |
| `.YearName` | string | `REPLACE(SchoolYear.SchoolYearName, ' ', '')` (spaces removed, e.g. `"2011-2012SchoolYear"`) |
| `.TotalStudents` | string (int) | `COUNT(DISTINCT ClassRegistrations.UserID)` over all classes of all terms of that year |

`NumberOfSchools` (in the unused `CatholicSchoolEnrollmentChartXml` model and the React type) is **not returned**; React reads it as 0.

### c) Service logic

`CatholicSchoolService:94-118`. No input validation. 200 `"Success"`; no data -> `resultData: null`, 200; exception -> 500.

### d) Procedure

`Diocese.organizations_getSchoolEnrollmentChartData` (`StroredProc:38`), `CatholicSchoolRepository:55-62`: `@DioceseID = dioceseId`, `@OrganizationID = schoolId`. Body: `dbo.ClassRegistrations r JOIN dbo.Classes c JOIN dbo.Terms_BASE t JOIN dbo.SchoolYear y JOIN dbo.Organization o ON o.OrganizationID = y.OrgID WHERE y.OrgID = @OrganizationID AND o.DioID = @DioceseID GROUP BY REPLACE(y.SchoolYearName,' ',''), y.StartDate`.

Diocese restriction: **Restricted to the diocese only** (`o.DioID = @DioceseID`). It does **not** go through `Diocese.getSchools`: no school-group restriction for the login, no `IsDioceseSchool`, no organization type, no demo exclusion, and **no `ShareDataWithDiocese` check**, so it returns yearly student counts of schools that do not share data with the diocese.

### e) Size

One row per school year (max 23 years per school on the dev copy). Small, but the query aggregates all class registrations of the school.

---

## 4. `GET api/v1/CatholicSchoolDirectory/GetSchools`

### a) Parameters

`CatholicSchoolDirectoryController:92-97`

| Name | Binding | C# type | Meaning | Sent by legacy React | From |
|---|---|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | Diocese | yes | session |
| `siteLoginId` | `[FromQuery]` | `int` | Site login | yes | `Number(user.userAccessId \|\| user.userId)` |

### b) `resultData` shape

Built in C# (`CatholicSchoolDirectoryService:134-149`) as `List<object>` of anonymous `{ Id, Name }`, so this one **is** camelCased by System.Text.Json:

```json
[ { "id": 8601, "name": "St. Mary School" } ]
```

| Property | Type | Meaning |
|---|---|---|
| `id` | number (int) | `Organization.ID` from the list XML |
| `name` | string | School name |

Order: as in the procedure (by name). Rows with `id <= 0` or empty name are dropped.

### c) Service logic

`CatholicSchoolDirectoryService:24-81`: reuses `ICatholicSchoolRepository.GetCatholicSchoolListAsync(dioceseId, siteLoginId, 1)` (the full list procedure of endpoint 1) and keeps only ID and Name by walking the JSON (`CollectOrganizationTokens`, lines 156-218).

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| `dioceseId <= 0` or `siteLoginId <= 0` | 400 | BadRequest text | 400 |
| No XML / empty XML / zero schools | 204 | `"No record found."` | **204, empty body** |
| Success | 200 | `"Success"` | 200 |
| Exception | 500 | InternalServerError text | 500 |

### d) Procedure

Same as endpoint 1: `[Diocese].[organizations_getDiocesanSchoolListPage]` with `@DioceseID`, `@SiteLoginID`, `@OrganizationTypeID = 1`. Diocese restriction: **Restricted** (via `Diocese.getSchools`). The dropdown lists every Catholic school of the diocese (`@OnlyOptionCSMS = 0`), including schools for which GetContacts returns nothing (it uses `@OnlyOptionCSMS = 1`).

### e) Size

One entry per school (see endpoint 1). It runs the whole list procedure (student counts, grade ranges, principals) only to get ID and name.

---

## 5. `GET api/v1/CatholicSchoolDirectory/GetContacts`

### a) Parameters

`CatholicSchoolDirectoryController:110-115`

| Name | Binding | C# type | Meaning | Sent by legacy React | From |
|---|---|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | Diocese | yes | session |
| `siteLoginId` | `[FromQuery]` | `int` | Site login | yes | session |
| `schoolId` | `[FromQuery]` | `int` | School `OrganizationID` | yes | school dropdown (GetSchools `id`) |
| `type` | `[FromQuery]` | `string` (non-nullable, so required by `[ApiController]` model validation) | Directory kind: `school-staff`, `parents`, `students`, `school-alumni` | yes | active tab value |

### b) `resultData` shape

Procedure output (root `DirectoryGroupsPage`):

```json
{
  "DirectoryGroups": {
    "DirectoryGroup": [
      {
        "Name": "D",
        "Users": {
          "User": [
            {
              "FirstName": "Jane", "LastName": "Doe", "Phone": "5551234567", "UserRole": "Teacher",
              "Email": "jane@example.org",
              "Address": { "Street": "1 Main St", "City": "Springfield", "Zip": "62701" },
              "Prefix": "Mrs.", "Suffix": "Jr."
            }
          ]
        }
      }
    ]
  }
}
```

| Property | Type | Meaning |
|---|---|---|
| `DirectoryGroups` | object, absent when no contact (then `resultData: null`) | |
| `DirectoryGroups.DirectoryGroup` | object (one letter) or array | One per distinct first letter of `LastName`, ordered by letter |
| `.Name` | string | The letter (`LEFT(LastName, 1)`); absent for a NULL last name |
| `.Users.User` | object (one person) or array | People of that letter, ordered by `LastName, FirstName` |
| `.FirstName`, `.LastName` | string / absent | `dbo.Users` |
| `.Phone` | string / absent | `dbo.Users.Phone` |
| `.UserRole` | string / absent | `dbo.Users.UserRole` |
| `.Email` | string / absent | `dbo.Users.Email` |
| `.Address` | object, or `null` when Street, City and Zip are all NULL | Forced by `'' AS Address` |
| `.Address.Street`, `.City`, `.Zip` | string / absent | `Users.Street`, `City`, `Zip` (**no State**; `Street2`, `State`, `Title`, `WorkEmailAddress` are read in the CTE but not output) |
| `.Prefix`, `.Suffix` | string / absent | |

### c) Service logic

`CatholicSchoolDirectoryService:91-123`. 400 (BadRequest text) when `dioceseId`, `siteLoginId` or `schoolId <= 0` or `type` blank; success 200 `"Success"` (also when empty: `resultData: null`); exception 500. Organization type passed as the literal `1` (line 104). The `type` value is not validated against the four known values: an unknown value returns an empty result.

### d) Procedure

`Diocese.directory_getDirectoryGroupsPage` (`StroredProc:54`), `CatholicSchoolDirectoryRepository:22-37`: `@DioceseID`, `@SiteLoginID`, `@OrganizationID = schoolId`, `@Type = type` (`VARCHAR(20)`), `@OrganizationTypeID = 1`.

| `@Type` | `Users.Permission` | Enabled filter |
|---|---|---|
| `school-staff` | 4, 9 | `IsLoginDisabled = 0` |
| `students` | 3 | `IsLoginDisabled = 0` |
| `parents` | 2 | `IsLoginDisabled = 0` |
| `school-alumni` | -1 | none (alumni included even when disabled) |

Data: `FROM Diocese.getSchools(@DioceseID, @SiteLoginID, 1, @OrganizationTypeID) s JOIN dbo.Users u ON u.OrganizationID = s.OrganizationID WHERE ... AND s.OrganizationID = @OrganizationID`.

Diocese restriction: **Restricted** (school must be in `getSchools` for the diocese, the login's school groups and `OptionCSMS = 1`). It does **not** check `SharesDataWithDiocese`: student, parent and alumni contacts (names, phones, emails, home addresses) of schools that do not share data with the diocese are returned.

### e) Size

**Large and unpaged.** The whole directory of one school and one type in one response, grouped by letter; maximums per school on the dev copy: 4,903 alumni, 1,263 parents, 792 students, 131 staff (permission 4) and 24 permission-9 users. No paging, no search parameter; the UI filters client side.

---

## 6. `GET api/v1/StudentSearch/Search`

### a) Parameters

`StudentSearchController:145-150`

| Name | Binding | C# type | Meaning | Sent by legacy React | From |
|---|---|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | Diocese | yes | session |
| `siteLoginId` | `[FromQuery]` | `int` | Site login (validated > 0 but **ignored by the procedure**) | yes | session |
| `searchString` | `[FromQuery]` | `string?` | Last name prefix, `"Last, First"` prefix, or a numeric user ID | yes (trimmed, at least 2 characters, max 50 in the input) | search box |

### b) `resultData` shape

Procedure output (root `StudentSearchPage`):

```json
{
  "Students": {
    "StudentSearchResult": [
      {
        "ID": "123456", "Name": "Doe, John", "Grade": "5", "OrganizationID": "8601",
        "OrganizationName": "St. Mary School", "DioceseUserID": "D-001", "Address1": "1 Main St",
        "City": "Springfield", "DOB": "2014-05-03T00:00:00", "Enrolled": "1",
        "FathersName": "Doe, Jim", "MothersName": "Doe, Jane", "IsProspect": "0", "SortBy": "1",
        "Status": "Student"
      }
    ]
  }
}
```

| Property | Type | Meaning |
|---|---|---|
| `Students` | object, absent when nothing matches (then `resultData: null`) | |
| `Students.StudentSearchResult` | object (one hit) or array | Ordered by `SortBy`, `FullName` |
| `.ID` | string (int) | User ID (`dbo.StudentsAndProspects.ID`) |
| `.Name` | string | `FullName` = `"LastName, FirstName"` (or `LastName` when the first name is empty) |
| `.Grade` | string; `null` for alumni; absent when no grade | `GradeLevels.ShortDisplay` |
| `.OrganizationID` | string (int) | School ID |
| `.OrganizationName` | string | School name |
| `.DioceseUserID` | string / absent | Diocesan student number |
| `.Address1`, `.City` | string / absent | Primary family's physical address (`SMS.Families`) |
| `.DOB` | string (ISO datetime) / absent | Date of birth |
| `.Enrolled` | `"1"`/`"0"` | `IsLoginDisabled = 0` |
| `.DisabledDate` | string (ISO datetime), only when disabled | |
| `.FathersName`, `.MothersName` | string / absent | `UsersSimple.FullName` of `dbo.FamilyDad(...)` / `dbo.FamilyMom(...)` of the primary family |
| `.IsProspect` | `"1"`/`"0"` | |
| `.SortBy` | `"0"`/`"1"` | 0 when `LastName` equals the search string exactly (only for sorting) |
| `.Status` | `"Alumni"` / `"Prospect"` / `"Student"` | `Permission = -1` -> Alumni, else `IsProspect = 1` -> Prospect, else Student |

### c) Service logic

`StudentSearchService:269-315`. `searchString` trimmed. 400 when `dioceseId <= 0` or `siteLoginId <= 0`. Empty search: no database call, `resultData` = conversion of `<StudentSearchPage/>` = `null`, 200 `"Success"`. Otherwise the XML is converted as above; exception 500. There is no minimum-length check in C# (only in the UI and the procedure). The class comment names `Diocese.New_directory_getStudentSearchPage`, which does not exist; the code calls `[Diocese].[directory_getStudentSearchPage]`.

### d) Procedure

`[Diocese].[directory_getStudentSearchPage]` (`StroredProc:53`), `StudentSearchRepository:54-64`: `@DioceseID`, `@SiteLoginID`, `@SearchString` (`VARCHAR(100)`, sent as `DbType.String`).

- `LEN(@SearchString) < 2` -> replaced by `'do not return anything'`.
- `ISNUMERIC(@SearchString) = 1` -> `@StudentUserID = CONVERT(INT, @SearchString)`, `@SearchString = NULL` (search by user ID).
- `FROM dbo.StudentsAndProspects us JOIN SMS.FamilyUsers fu (IsPrimaryFamily = 1) JOIN SMS.Families f JOIN dbo.Organization o LEFT JOIN UsersSimple (dad, mom) LEFT JOIN GradeLevels WHERE (us.FullName LIKE @SearchString + '%' OR @StudentUserID IS NOT NULL) AND (us.ID = @StudentUserID OR @StudentUserID IS NULL) AND us.Permission IN (-1, 3) AND o.ShareDataWithDiocese = 1 AND o.DioId = @DioceseID`.

Diocese restriction: **Restricted to the diocese** (`o.DioId = @DioceseID`) and to schools that share data. Not restricted to the login's school groups (`@SiteLoginID` unused), and not limited to `IsDioceseSchool = 1` or organization type 1 (religious-ed or other organizations with that `DioId` are included). Students without a primary family are never found (inner join).

### e) Size

**Unbounded.** No `TOP`, no paging. A 2-character prefix returns every match in the diocese; `%` and `_` in the input are not escaped, so `searchString=%%` (length 2) returns **every student and alumnus of every sharing school in the diocese** (up to 87,706 rows for the largest diocese on the dev copy) with DOB, address and parents' names. The UI pages client side.

---

## Screen: Catholic School List (`/catholic-school-list`)

Files: `FrontEnd/diocese/src/modules/organization/routes/index.tsx:34-35`, `pages/catholicSchoolList/CatholicSchoolListPage.tsx`, `components/common/SchoolSummaryCards.tsx`, `utils/catholicSchoolList/catholicSchoolParsers.ts`, `utils/catholicSchoolList/catholicSchoolFormatters.ts`, `services/catholicSchoolList/catholicSchoolService.ts:63-76` (all under `FrontEnd/diocese/src/modules/organization/`).

- Call: `GET CatholicSchool/GetList?dioceseId&siteLoginId` on load (and on Retry).
- Page title (card): "Catholic School List"; table title "Catholic School List"; export file name `Catholic_School_List`.
- Summary cards (`SchoolSummaryCards.tsx:170-193`):

| Label | Value |
|---|---|
| Total Schools | `TotalSchools` |
| Schools Using OptionC | `TotalOptionCCustomer / TotalSchools` |
| Schools Sharing Data | `TotalSharingWithDiocese / TotalSchools` |
| Current Students | `TotalStudents` (formatted with thousands separators) |

- Grid (`CatholicSchoolListPage.tsx:75-186`), client-side pagination (25 per page), global search, column filters, export; rows re-sorted client side by numeric ID ascending (`catholicSchoolParsers.ts:162`), overriding the server's name order:

| Header | Field | Notes |
|---|---|---|
| ID | `ID` | sortable |
| Name | `Name` | sortable; link to `/catholic-schools-details` with router state `{ schoolId: ID }` |
| Principal | `Principal` | sortable |
| Address | `Address.Street` | sortable |
| City | `Address.City` | sortable |
| State | `Address.State` | sortable |
| Zip | `Address.Zip` | sortable |
| Phone | `Phone` | formatted `(xxx) xxx-xxxx` when 10 digits |
| Grades | `LowGrade / HighGrade` | shown only when `IsOptionCCustomer` and `SharesDataWithDiocese` |
| Students | `Enrollment` | right aligned; shown only when `IsOptionCCustomer` and `SharesDataWithDiocese` |
| OptionC Customer | `IsOptionCCustomer` | Yes/No |
| Shares Data | `SharesDataWithDiocese` | Yes/No |

- Not shown: `Fax`, `AllowDioceseLogin`.
- Loading: "Loading Catholic schools" / "Fetching school list and summary data…". Error: EmptyState "Unable to load Catholic schools" + message + "Retry". Empty list: the data table's own empty state.
- No "Login to School" button or link exists anywhere in the legacy React app (`AllowDioceseLogin` is parsed but never used).

## Screen: Catholic School Details (`/catholic-schools-details`)

Files: `FrontEnd/diocese/src/modules/organization/routes/index.tsx:38-39`, `pages/catholicSchoolList/CatholicSchoolDetailsPage.tsx`, `components/common/SchoolEnrollmentChart.tsx`, `utils/catholicSchoolList/catholicSchoolDetailsParsers.ts`, `services/catholicSchoolList/catholicSchoolService.ts:78-107`.

- Input: `schoolId` from `location.state` only (no URL parameter, so the page cannot be bookmarked or opened in a new tab). Invalid/missing -> error "Invalid school identifier.".
- Calls, in parallel: `GET CatholicSchool/GetEnrollmentChartData?dioceseId&schoolId` (failure -> empty chart) and `GET CatholicSchool/GetDetails?dioceseId&siteLoginId&schoolId` (failure -> error state).
- Title: `"{School.Name} in {School.Address.City}"`, fallback "Catholic school details". Footer button "Cancel" -> `/catholic-school-list`.
- Left column, label/value rows:

| Section | Label | Field |
|---|---|---|
| General Information | Name | `School.Name` |
| | Principal | `School.Principal` |
| Address | Address | `School.Address.Street` |
| | City | `School.Address.City` |
| | State | `School.Address.State` |
| | Zip | `School.Address.Zip` |
| Contact | Phone | `School.Phone` (formatted) |
| | Fax | `School.Fax` (formatted) |
| Misc | OptionC Customer | `School.IsOptionCCustomer` (Yes/No) |
| | Shares Data with Diocese | `School.SharesDataWithDiocese` (Yes/No) |

- Right column:
  - Section "Enrollment": Recharts `AreaChart`, one series `students` (name "Students") = `TotalStudents` per year, x labels = `YearName` normalised by `formatSchoolYearLabel` (e.g. `"2011-2012SchoolYear"` -> `2011-2012`), hidden Y axis, tooltip "{year}" / "Students: {n}", height 220, stroke `#4b8162`, fill gradient `#91b78d`. Empty: "No enrollment trend data available.". Loader while loading. **Shown for every school, also when it does not share data.**
  - Section "Current Enrollment": sum of `Enrollment.GradeLevel[].Enrollment`.
  - Two-column table grade name / count from `Enrollment.GradeLevel`; when empty: "This school is not sharing their data with the Diocese.".
- Loading: "Loading school details" / "Fetching school information…". Error: EmptyState "Unable to load school details" + message + "Retry".
- Not shown: `ID`, `AllowDioceseLogin`. No "Login to School" action.

## Screen: Catholic School Directory (`/catholic-school-directory`)

Files: `FrontEnd/diocese/src/modules/people/routes/index.tsx:18-19`, `pages/catholicSchoolDirectory/CatholicSchoolDirectoryPage.tsx`, `services/catholicSchoolDirectory/catholicSchoolDirectoryService.ts`, `FrontEnd/diocese/src/modules/organization/components/common/AlphabeticalDirectory.tsx`.

- Calls: `GET CatholicSchoolDirectory/GetSchools?dioceseId&siteLoginId` on load; `GET CatholicSchoolDirectory/GetContacts?dioceseId&siteLoginId&schoolId&type` whenever the school or tab changes.
- Title: "Catholic School Directory". If `dioceseId` or `siteLoginId` is 0: error "Invalid authentication or diocese context.".
- Tabs (buttons, default "Staff"): Staff = `school-staff`, Parents = `parents`, Students = `students`, Alumni = `school-alumni`.
- Dropdown "Select School" (label hidden, placeholder "Select", searchable), options from GetSchools `{ id, name }`.
- No school selected: "Please select a school to load the directory contacts.".
- Directory list (not a grid): search box "Search" (client-side filter over name, phone, email, address), letter index from `DirectoryGroup.Name`, one block per person:
  - Heading line 1 `"{LastName}, {FirstName}"`, line 2 `"{FirstName} {LastName}"` (+ `" - {JobTitle}"`, never returned).
  - Phone: `Phone` (falls back to `MobilePhone`/`WorkPhone`, never returned), Email (mailto link), Address: `Street, City, Zip` joined with commas.
  - Not shown: `UserRole`, `Prefix`, `Suffix`.
  - Empty: "No records found".
- Loading: "Loading Catholic School Directory" / "Fetching available schools list…"; contacts: "Fetching contact directory…". Error: EmptyState "Unable to load directory data" + "Retry" (the Retry button sets the same school id and does nothing).

## Screen: Student Search (`/student-search`)

Files: `FrontEnd/diocese/src/modules/people/routes/index.tsx:22-23`, `pages/studentSearch/StudentSearchPage.tsx`, `services/studentSearch/studentSearchService.ts`, `utils/studentSearch/studentSearchParsers.ts`, `utils/studentSearch/studentSearchFormatters.ts`.

- Title: "Student Search". Input "Search" (max length 50, placeholder "Enter last name or last, first (ex: Doe, John)", search icon), button "Search", Enter submits. Fewer than 2 characters after trim: "Please enter 2 or more characters.". No call until a search is submitted.
- Call: `GET StudentSearch/Search?dioceseId&siteLoginId&searchString`. Missing context: "Diocese context is required to search students.".
- Grid (client-side pagination, global search, export; rows re-sorted by `Name` client side, so the server's exact-last-name-first `SortBy` order is lost):

| Header | Field |
|---|---|
| OptionC ID | `ID` |
| Diocese ID | `DioceseUserID` |
| Student | `Name` |
| DOB | `DOB` (MM/DD/YYYY) |
| Grade | `Grade` |
| Type | `Status` (Student / Prospect / Alumni) |
| School ID | `OrganizationID` |
| School Name | `OrganizationName` |
| Enabled | `Enrolled` (Yes/No) |
| Disabled Date | `DisabledDate` (MM/DD/YYYY) |
| Address | `Address1` |
| City | `City` |
| Father | `FathersName` |
| Mother | `MothersName` |

- Loading: "Searching students" / "Loading student search results…". Error: EmptyState "Unable to load student search results" + "Retry". Empty: data table empty state. `IsProspect` and `SortBy` are not shown.

---

## Findings

### Security

1. **No authentication or authorization on any of the six endpoints.** No `[Authorize]` (commented out at `BaseController:19`) and `DisableAuthenticationPolicyEvaluator` is installed in every environment (`CommonServiceExtension:30-45`, both branches identical). Anyone who can reach the API can call them anonymously.
2. **The diocese and site login come from the query string, not from a token.** All procedures do restrict to the `dioceseId` that is passed (verdicts below), but the caller chooses it, so in practice any diocese, any school group (`siteLoginId`) and any school can be read. The new service must take the diocese and site login from `UserContextData` and must never accept them from the request.
3. Diocese restriction per endpoint (as implemented in SQL):

| Endpoint | Verdict | Reason |
|---|---|---|
| CatholicSchool/GetList | Restricted | Schools from `Diocese.getSchools` (`DioID = @DioceseID`, plus the login's school groups) |
| CatholicSchool/GetDetails | Restricted | `schoolId` must be in `getSchools` for the diocese and `o.DioId = @DioceseID`; foreign id -> `resultData: null` |
| CatholicSchool/GetEnrollmentChartData | Restricted (diocese only) | `o.DioID = @DioceseID` only; not via `getSchools`, so no school-group, school-type, demo or data-sharing check |
| CatholicSchoolDirectory/GetSchools | Restricted | Same procedure as GetList |
| CatholicSchoolDirectory/GetContacts | Restricted | `getSchools(@DioceseID, @SiteLoginID, 1, 1)` and `s.OrganizationID = @OrganizationID`; no data-sharing check |
| StudentSearch/Search | Restricted (diocese only) | `o.DioId = @DioceseID AND o.ShareDataWithDiocese = 1`; `@SiteLoginID` ignored, so no school-group restriction |

4. **Data-sharing flag not enforced everywhere.** GetContacts returns students, parents and alumni (names, phones, emails, home addresses) of schools that do not share data with the diocese; GetEnrollmentChartData returns yearly student counts of such schools and the details page draws the chart for them; GetList returns `Enrollment`, `LowGrade`, `HighGrade` for every school and only the UI hides them. Whether the diocese may see these needs an owner decision; the safe default is to apply `SharesDataWithDiocese` on the server.
5. **School-group restriction inconsistent.** GetList, GetDetails, GetSchools, GetContacts limit a login that belongs to a school group to its groups' schools; GetEnrollmentChartData and StudentSearch do not.
6. **Hard-coded override in `organizations_getSchoolDetailsEditPage`:** `AllowDioceseLogin` is forced to 1 when `@SiteLoginID = 301 AND @DioceseID = 119`. Must not be carried over.
7. **Unbounded PII export through Student Search:** no `TOP`/paging, LIKE wildcards not escaped, so `searchString=%%` returns all students and alumni of the diocese with DOB, address and parents' names. A numeric search string reads one student by user ID (still diocese-bound).
8. **Unbounded directory:** GetContacts returns the whole school directory of one type in one response (up to ~4,900 alumni or ~1,260 parents per school on the dev copy).

### Defects

9. Empty results are inconsistent: GetList with no procedure row -> `resultData: []`; GetDetails/Chart/Contacts/Search with no data -> `resultData: null` (200); GetSchools with no school -> HTTP 204 with an empty body (envelope lost). GetDetails for an unknown or foreign school returns 200 `null`, never 404; the React parser then builds a school with empty strings and shows a blank details page titled " in ".
10. The `TryAssignResult` not-found branch (`statusCode` 204, message overwritten with "Record not found.") is unreachable (the repositories never return `null`) and would return an empty 204 body anyway.
11. GetDetails and GetEnrollmentChartData have no input validation (GetList, GetSchools, GetContacts, Search check `> 0`).
12. All `resultData` values from XML are strings, and single-item lists become objects instead of arrays; the React parsers compensate everywhere (`getArray`, `readOrganizationRows`, ...).
13. `GetDetails` can return several `School` elements (then an array) when a school has more than one enabled principal (`LEFT JOIN UsersSimple ... IsPrincipal = 1` without `TOP 1`); GetList uses `TOP 1`.
14. `organizations_getDiocesanSchoolListPage` computes `@Year` and `#SchoolList.SchoolYearID` that are never used (wasted work); GetSchools runs this whole procedure only to get ID and name.
15. Totals in the list use `Organization.OptionCSMS`, while the row flags `SharesDataWithDiocese` and `IsOptionCCustomer` use `OptionCCustomer`: the "Schools Sharing Data" and "Schools Using OptionC" cards can disagree with the Yes/No columns.
16. The grade join differs: the list joins `GradeLevels.ID = UsersSimple.Gradelevel`, details and search join `GradeLevels.GradeLevelID = GradeLevel`.
17. Student search: `ISNUMERIC` accepts values such as `1e5`, `1.5`, `$1`, `-`; `CONVERT(INT, ...)` then fails and the API returns 500. Students without a primary family (`SMS.FamilyUsers.IsPrimaryFamily = 1`) are never found. Results are not limited to diocesan Catholic schools (`IsDioceseSchool`, organization type).
18. Contacts: `Street2`, `State`, `Title`, `WorkEmailAddress` are read but not returned; the React page reads `JobTitle`, `MobilePhone`, `WorkPhone`, which are never returned. A user with a NULL `LastName` produces a `DirectoryGroup` without `Name`/`Users` (a `null` array item), which makes the React `alphabet` mapping throw (`g.Name` on `null`).
19. `type` is not validated against the four known values; an unknown value returns an empty directory.
20. React: Directory "Retry" does nothing (sets the same state); details page uses `user.userAccessId ?? user.userId` while the other pages use `||` (an empty `userAccessId` leaves the details loader spinning); details page depends on router state, so refresh in a new tab or a bookmark fails; list and search re-sort client side, overriding the server order.
21. `StudentSearchService` class comment names `Diocese.New_directory_getStudentSearchPage`, which does not exist; the code calls `[Diocese].[directory_getStudentSearchPage]`.
22. The output models `CatholicSchoolListXml`, `CatholicSchoolDetailsXml`, `CatholicSchoolEnrollmentChartXml` (and the `...Result` classes) are unused and partly wrong (`GradeLevel` at root, `NumberOfSchools` that the procedure never returns).

### Ambiguous / to decide

23. "Login to School" (`AllowDioceseLogin`) is returned by GetList and GetDetails but the legacy React app has no such button; whether the new portal needs it (and how the login hand-off works) is open.
24. Whether diocese users should see data of schools that do not share data (finding 4) and whether school-group members should be limited in Student Search and the enrolment chart (finding 5).
25. `TotalStudents` in the list counts students of all OptionC SMS schools, including those not sharing data; the card label is "Current Students".
26. The enrolment chart counts distinct users with any class registration in the year (not only students, not only enabled), while "Current Enrollment" counts enabled students by grade; the two numbers are not comparable.
27. The demo diocese (177) keeps demo and "Available School" schools in `getSchools`; whether the new system needs this exception.
