# Inventory D: U.S. Diocese Directory, School Groups, Dashboard

Read-only analysis of the legacy OptionC Diocese API (`D:\Project\OptionC_React_SRC`) for eight endpoints (seven in scope plus `Dashboard/Saint`, which the dashboard links to) and five screens of the legacy React app `FrontEnd\diocese`. Every path is relative to the legacy root. None of the procedures exists as a `.sql` file in the legacy repo; their texts, the table definitions and the row counts quoted under "Size" were read from the legacy database copy `optionccom` on the dev SQL Server (`OBJECT_DEFINITION`, catalog views, SELECT COUNT only).

The envelope, the XML-to-JSON conversion of `resultData` (PascalCase names, every value a string, NULL omitted, one item = object, empty document = `null`), the 204 empty-body behaviour and the missing authentication are described once in [C_catholic_schools.md, "Common behaviour"](C_catholic_schools.md#common-behaviour-applies-to-all-six-endpoints). Only the differences are noted here.

> **State of the legacy repo.** The analysis describes the committed `HEAD` (`bf9f94d02`, 2026-11-11). On 2026-11-19 the legacy working tree has an **uncommitted** change: `BackEnd/OptionCMicroservice/OptionC.Diocese/Program.cs` modified and `BackEnd/OptionCMicroservice/OptionC.Diocese/Middlewares/TokenScopeMiddleware.cs` untracked. That change drops `DisableAuthenticationPolicy`, adds `MapControllers().RequireAuthorization()` and overwrites every `dioceseId` / `siteLoginId` in the query string or top-level JSON body with the `DioceseID` / `SiteLoginID` claims of the token. Where it changes a verdict it is noted as "(uncommitted fix)". It is not in production.

## Source files

| Short name | Path (relative to legacy root) |
|---|---|
| UsDioceseDirectoryController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Organization/UsDioceseDirectoryController.cs` |
| UsDioceseDirectoryService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Organization/UsDioceseDirectoryService.cs` |
| UsDioceseDirectoryRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Organization/UsDioceseDirectoryRepository.cs` |
| UsDioceseDirectoryXml | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Output/UsDioceseDirectoryXml.cs` |
| SchoolGroupController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/SchoolGroup/SchoolGroupController.cs` |
| SchoolGroupService | `BackEnd/OptionCService/OptionC.DioceseService/Service/SchoolGroup/SchoolGroupService.cs` |
| SchoolGroupRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/SchoolGroup/SchoolGroupRepository.cs` |
| SaveSchoolGroupRequest | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/SchoolGroup/SaveSchoolGroupRequest.cs` |
| DashboardController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Dashboard/DashboardController.cs` |
| DashboardService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Dashboard/DashboardService.cs` |
| DashboardRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Dashboard/DashboardRepository.cs` |
| StroredProc | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/StroredProc.cs` (Dashboard 9-10, Directory 51, SchoolGroup 236-240) |
| SQLParams | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/SQLParams.cs` (`Organization.DioceseID` 161, `Organization.SiteLoginID` 175, `Common.SaintID` 183, `SchoolGroup.*` 256-262) |
| APIActionName | `BackEnd/OptionC.Common/APIActionName.cs` (`SchoolGroup` 2764-2771, `UsDioceseDirectory` 2818-2821, `Dashboard` 2856-2860) |
| MessageCatalog | `BackEnd/OptionC.Common/MessageCatalog.cs` (`SaveSuccess` 298, `UpdateSuccess` 302, `DeleteSuccess` 335; log texts 1875-1890) |
| CurrentUserService / ClientInfoMiddleware | `BackEnd/OptionCService/OptionC.CommonService/Service/CurrentUserService.cs:47`, `BackEnd/OptionCMicroservice/OptionC.Base/Middlewares/ClientInfoMiddleware.cs:20-27, 201-204` |
| JWT | `BackEnd/OptionCMicroservice/OptionC.Base/IJwtTokenGenerator.cs:62-111` (claims), `BackEnd/OptionCMicroservice/OptionC.Base/CommonServiceExtension.cs:223-262` (JwtBearer), `BackEnd/OptionCMicroservice/OptionC.Base/CommonAppExtension.cs:68, 103-110` (pipeline) |
| React | `FrontEnd/diocese/src/modules/organization/...`, `FrontEnd/diocese/src/modules/school-groups/...`, `FrontEnd/diocese/src/modules/dashboard/...` |

## Differences from "Common behaviour"

| Item | Difference |
|---|---|
| Where the diocese comes from | `UsDioceseDirectory/GetDirectory`: no diocese at all (global list). `SchoolGroup/*`: **not from the query** but from `ICurrentUserService.DioceseID`, which `ClientInfoMiddleware` fills from the `DioceseID` claim of a valid JWT (`ClientInfoMiddleware.cs:201-204`). Without a token (or with a token without the claim) it stays 0 and every SchoolGroup action answers 400. `Dashboard/GetDetails`: `dioceseId` and `siteLoginId` from the query, as in inventory C. |
| Token | The React `httpClient` sends `Authorization: Bearer <session.accessToken>` on every call (`FrontEnd/diocese/src/app/config/httpClient.ts:390-401`, `app/auth/AuthContext.tsx:108,127`). The token is issued by `Auth` sign-in and carries `DioceseID`, `SiteLoginID`, `UserId`, `RoleId`, ... (`IJwtTokenGenerator.cs:62-99`), signed HMAC-SHA256, issuer/audience not validated (`CommonServiceExtension.cs:254-261`). No role, permission or site check is applied by any of these endpoints. |
| `resultData` naming for GetDirectory | Built by `XmlSerializer` into the C# class `UsDioceseDirectoryXml`, so it is serialized by System.Text.Json: **camelCase** names, every declared property present (`null` when missing), lists always arrays. |
| Body validation (Insert/Update) | `BaseController` has `[ApiController]` (`BaseController.cs:16`) and the infrastructure project has `<Nullable>enable</Nullable>`, so the non-nullable `Name`, `Schools`, `Members` are implicitly `[Required]`. A missing, empty or whitespace `name`, a `null` `schools`/`members`, or a wrongly typed value (numbers instead of strings in `schools`) is rejected **before** the service with HTTP 400 `ValidationProblemDetails` (`{ "type", "title": "One or more validation errors occurred.", "status": 400, "errors": { "Name": ["The Name field is required."] }, "traceId" }`), not with the `ResultArgs` envelope. |
| Write procedures | Executed with `ExecuteAsync`; the row count is ignored. Success = no exception. Any SQL error (including the procedures' own `RAISERROR`) becomes 500 `InternalServerError`. |
| Dashboard empty result | The repository concatenates the rows (`string.Concat`); with no row the service would put `""` in `resultData` (status 200). The procedure always returns one row, so in practice `resultData` is an object (or `null` for an empty `<DashboardPage/>`). |

---

## 1. `GET api/v1/UsDioceseDirectory/GetDirectory`

### a) Parameters

None (`UsDioceseDirectoryController:23-28`). The React app calls it without a query string (`FrontEnd/diocese/src/modules/organization/services/usDioceseDirectory/usDioceseDirectoryService.ts:3-11`).

### b) `resultData` shape

The XML (root `DioceseDirectoryPage`) is deserialized with `XmlSerializer` into `UsDioceseDirectoryXml` (`UsDioceseDirectoryRepository:19-23`, `XmlJsonHelper.TryDeserializeXmlQueryResult`, `BackEnd/OptionC.Common/XmlJsonHelper.cs:160-183`), then serialized camelCase:

```json
{
  "directoryGroups": [
    {
      "name": "A",
      "users": [
        {
          "lastName": "Archdiocese of Anchorage-Juneau",
          "workPhone": "9072972700",
          "workFax": "9072799056",
          "website": "www.example.org",
          "address": { "street": "225 Cordova St", "street2": null, "city": "Anchorage", "state": "AK", "zip": "99501", "country": null }
        }
      ]
    }
  ]
}
```

| Property | Type | Meaning / source |
|---|---|---|
| `directoryGroups` | array (always) | One per first letter, ordered A-Z |
| `.name` | string | First letter of the diocese name after removing `"Archdiocese of "` / `"Diocese of "` |
| `.users` | array | Dioceses of that letter, ordered by the formatted name |
| `.lastName` | string | `dbo.Diocese.DioName` (full name, e.g. "Diocese of Albany") |
| `.workPhone` / `.workFax` | string or `null` | `DioPhone` / `DioFax` (raw, unformatted) |
| `.website` | string or `null` | `DioURL` |
| `.address` | object (always, forced by `'' AS 'Address'`) | |
| `.address.street` / `.city` / `.state` / `.zip` | string or `null` | `DioAddress`, `DioCity`, `DioState`, `DioZip` |
| `.address.street2`, `.address.country` | always `null` | Declared in the class, never written by the procedure |

### c) Service logic

`UsDioceseDirectoryService:24-47`. No input, no validation, no mapping.

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| Procedure returns the document | 200 | `"Success"` | 200 |
| Repository returns `null` (no row or unparsable XML) | 204 | `"No record found."` | 204, empty body |
| Exception | 500 | `ErrorMessages.InternalServerError` | 500 |

### d) Procedure

`Diocese.directory_getGlobalDioceseDirectoryPage` (`StroredProc:51`), no parameters. Reads `dbo.Diocese` where `(IsDeleted != 1 OR IsDeleted IS NULL) AND DioceseID != 177 AND DioCountry = 'United States'`.

Diocese restriction: **not applicable** (public reference data of all U.S. dioceses; no per-diocese data and no id from the client). The demo diocese 177 is excluded.

### e) Size

182 dioceses on the dev copy, about 25 letter groups. Not paged; static reference data, small.

---

## 2. `GET api/v1/SchoolGroup/GetSchoolGroupListPage`

### a) Parameters

None from the client. `dioceseId` = `currentUserService.DioceseID` (token claim) (`SchoolGroupController:25-30`). React: `GET SchoolGroup/GetSchoolGroupListPage` (`FrontEnd/diocese/src/modules/school-groups/services/schoolGroupService.ts:18-22`).

### b) `resultData` shape

Root `SchoolGroupListPage` (removed):

```json
{ "SchoolGroups": { "SchoolGroup": [ { "Name": "North Deanery", "ID": "12", "SchoolCount": "9" } ] } }
```

| Property | Type | Meaning |
|---|---|---|
| `SchoolGroups` | object, absent when the diocese has no group (then `resultData` is `null`) | Wrapper |
| `SchoolGroups.SchoolGroup` | object (one group) or array | One per group, **no ORDER BY** (React sorts by name) |
| `.Name` | string | `Diocese.SchoolGroups.Name` |
| `.ID` | string (int) | `SchoolGroupID` |
| `.SchoolCount` | string (int) | `COUNT(*)` of `Diocese.SchoolGroupSchools` rows of the group (counts every linked organization, also those not returned by `getSchools`) |

### c) Service logic

`SchoolGroupService:18-45`, `TryAssignXmlResult` 263-282.

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| `dioceseId <= 0` (no token / no claim) | 400 | `ErrorMessages.BadRequest` | 400 |
| XML returned | 200 | `"Success"` | 200 |
| No row | 200 | `"Success"` | 200, `resultData: []` |
| Exception | 500 | `ErrorMessages.InternalServerError` | 500 |

### d) Procedure

`[Diocese].[administration_getSchoolGroupListPage]` (`StroredProc:236`), `@DioceseID` (`SchoolGroupRepository:18-23`). `WHERE sg.DioceseID = @DioceseID`.

Diocese restriction: **Restricted** (to the token's diocese). Not restricted by the caller's own school-group membership: a login limited to its groups still sees and can edit every group of the diocese.

### e) Size

49 groups in 8 dioceses on the dev copy; at most 20 groups in one diocese. Not paged.

---

## 3. `GET api/v1/SchoolGroup/GetSchoolGroupDetailsPage`

### a) Parameters

| Name | Binding | C# type | Meaning | Sent by legacy React |
|---|---|---|---|---|
| `schoolGroupId` | `[FromQuery]`, default `-1` | `int` | Group to edit; `-1` = new group (only the option lists) | `-1` on Add; on Edit the `groupId` from router state (`location.state.groupId`) |

`dioceseId` = token claim (`SchoolGroupController:41-46`). React: `schoolGroupService.ts:24-30`.

### b) `resultData` shape

Root `SchoolGroupDetailsPage`:

```json
{
  "SchoolGroup": { "Name": "North Deanery", "ID": "12" },
  "Schools": { "SelectOption": [ { "Value": "8601", "Display": "St. Mary School (Springfield)", "IsSelected": "1" } ] },
  "Members": { "SelectOption": [ { "Value": "350", "Display": "Jane Doe", "IsSelected": "0" } ] }
}
```

| Property | Type | Meaning |
|---|---|---|
| `SchoolGroup` | object; **absent** for `-1`, an unknown id or a group of another diocese | |
| `.Name` / `.ID` | string | Group name and id |
| `Schools.SelectOption` | object or array; `Schools` absent when the diocese has no school | Every school of the diocese from `Diocese.getSchools(@DioceseID, -1, 0, NULL)` (all organization types: Catholic and Religious Ed; diocese schools only; no demo / "Available School" except diocese 177), ordered by name |
| `.Value` | string (int) | `OrganizationID` |
| `.Display` | string; **absent when `OrgCity` is NULL** (`Name + ' (' + NULL + ')'` = NULL) | `"{OrganizationName} ({OrgCity})"` |
| `.IsSelected` | `"1"` / `"0"` | School is in the group |
| `Members.SelectOption` | object or array; `Members` absent when no user | Every enabled, not deleted `Diocese.Users` row of the diocese that has a Diocese-site login (`Access.SiteLogins.SiteID = 1`), ordered by full name |
| `.Value` | string (int) | `Access.SiteLogins.SiteLoginID` (not the user id) |
| `.Display` | string; absent when first or last name is NULL | `"{FirstName} {LastName}"` |
| `.IsSelected` | `"1"` / `"0"` | Login is a member of the group |

### c) Service logic

`SchoolGroupService:53-85`. Only `dioceseId <= 0` -> 400 `BadRequest`. `schoolGroupId` is not validated (0, -5, a foreign id all return the option lists without `SchoolGroup`; never 404). Other outcomes as in endpoint 2.

### d) Procedure

`[Diocese].[administration_getSchoolGroupDetailsPage]` (`StroredProc:237`), `@DioceseID`, `@SchoolGroupID` (`SchoolGroupRepository:31-37`).

- Group: `WHERE sg.DioceseID = @DioceseID AND sg.SchoolGroupID = @SchoolGroupID`.
- Schools: `getSchools(@DioceseID, -1, 0, NULL)` (diocese-bound), `LEFT JOIN SchoolGroupSchools` on `@SchoolGroupID` for `IsSelected`.
- Members: `Diocese.Users u JOIN Access.SiteLogins sl ON sl.UserID = u.ID AND sl.SiteID = 1 WHERE u.DioID = @DioceseID AND u.IsLoginDisabled = 0 AND u.IsDeleted = 0`, `LEFT JOIN SchoolGroupMembers` for `IsSelected`.

Diocese restriction: **Restricted.** A foreign `schoolGroupId` returns no `SchoolGroup`, and the option lists are always the caller's diocese (a foreign group's schools/members are of another diocese, so nothing shows as selected).

### e) Size

Option lists: all diocese schools (largest real diocese about 330, demo diocese 177 about 10,800) and all enabled diocese-site users (at most 17 per diocese on the dev copy). Not paged; the React multi-select is searchable client side.

---

## 4. `POST api/v1/SchoolGroup/InsertSchoolGroup` and 5. `POST api/v1/SchoolGroup/UpdateSchoolGroup`

### a) Parameters

`[FromBody] SaveSchoolGroupRequest` (`SchoolGroupController:60-66, 76-82`); `dioceseId` = token claim. Body as bound (System.Text.Json web defaults, case-insensitive):

| JSON property | C# | Type | Meaning | Sent by React |
|---|---|---|---|---|
| `schoolGroupId` | `SchoolGroupId` (`SaveSchoolGroupRequest.cs:13`) | int | Group to update; ignored on insert | Insert: `0`; Update: `groupId` from router state (`schoolGroupService.ts:32-50`) |
| `name` | `Name` (18) | string, implicitly required | Group name | Form "Name", trimmed client side |
| `schools` | `Schools` (23) | array of **strings**, implicitly required | Organization ids | Selected `Value`s of the Schools multi-select (strings) |
| `members` | `Members` (28) | array of strings, implicitly required (may be empty) | Site login ids | Selected `Value`s of the Group Members multi-select |

### b) `resultData`

Not set: `resultData: null`.

### c) Service logic

`SchoolGroupService:97-127` (insert), `135-168` (update), `TryValidateSaveRequest` 211-246, `JoinIds` 248-261.

Validation (in this order; each failure = 400 `BadRequest`, `statusMessage` = `ErrorMessages.BadRequest` "The request was invalid or cannot be served. The exact error should be explained in the error payload as above."):

1. `dioceseId <= 0` or blank `Name` (blank is in practice already rejected by `[ApiController]`, see Differences).
2. `Name.Trim().Length > 50`.
3. `Schools` empty or all blank.
4. Update only: `SchoolGroupId <= 0`.

`Members` may be empty. Ids are trimmed, blanks dropped, joined with `,` and passed as one string; no check that they are numeric, unique, or belong to the diocese (the procedure filters, below).

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| Insert OK | 200 | `"Saved Successfully."` (`ErrorMessages.SaveSuccess`) | 200 |
| Update OK | 200 | `"Updated Successfully."` (`ErrorMessages.UpdateSuccess`) | 200 |
| Update of an unknown or foreign group | 500 | `ErrorMessages.InternalServerError` ("Sorry, something went wrong on our end. We're working to fix the issue. Please try again later.") | 500 (procedure `RAISERROR('School group not found')`) |
| Duplicate name in the diocese | 500 | `ErrorMessages.InternalServerError` | 500 (unique index `UX_DioceseID_Name` violation; **no friendly duplicate message**) |
| The same school or member id twice in the list | 500 | `ErrorMessages.InternalServerError` | 500 (primary key violation, whole transaction rolled back) |
| A non-integer token that passes `ISNUMERIC` (`1e5`, `1.5`, `$`) or any non-numeric token (implicit `varchar` -> `int` conversion in the JOIN) | 500 | `ErrorMessages.InternalServerError` | 500 |
| `[ApiController]` model errors | n/a | n/a | 400 `ValidationProblemDetails` |

### d) Procedures

Insert: `[Diocese].[administration_insertSchoolGroup]` (`StroredProc:238`) with `@DioceseID INT`, `@Name VARCHAR(50)`, `@Schools VARCHAR(8000)`, `@Members VARCHAR(8000)` (`SchoolGroupRepository:51-59`). In one transaction:

1. `INSERT Diocese.SchoolGroups (Name, DioceseID)`; `@SchoolGroupID = SCOPE_IDENTITY()`.
2. `INSERT Diocese.SchoolGroupSchools` from `dbo.StringSplit(@Schools, ',')` `JOIN dbo.Organization o ON o.OrganizationID = ss.strval WHERE ISNUMERIC(ss.strval) = 1 AND o.DioId = @DioceseID`.
3. `INSERT Diocese.SchoolGroupMembers` from `dbo.StringSplit(@Members, ',')` `JOIN Access.SiteLogins sl ON sl.SiteLoginID = ss.strval JOIN Diocese.Users u ON u.ID = sl.UserID WHERE ISNUMERIC(ss.strval) = 1 AND u.DioId = @DioceseID AND sl.SiteID = 1`.

Update: `[Diocese].[administration_updateSchoolGroup]` (`StroredProc:239`) with `@DioceseID`, `@SchoolGroupID`, `@Name`, `@Schools`, `@Members` (`SchoolGroupRepository:70-79`). In one transaction: `UPDATE SchoolGroups SET Name = @Name WHERE SchoolGroupID = @SchoolGroupID AND DioceseID = @DioceseID`; `IF @@ROWCOUNT != 1 RAISERROR('School group not found')`; delete all school and member rows of the group (joined to `sg.DioceseID = @DioceseID`); re-insert schools and members with the same filters as insert (full replace).

Tables (dev copy): `Diocese.SchoolGroups (SchoolGroupID int identity PK, DioceseID int FK -> dbo.Diocese, Name varchar(100), InsertedDateTime)`, unique `UX_DioceseID_Name (DioceseID, Name)`; `Diocese.SchoolGroupSchools (SchoolGroupID, OrganizationID FK -> Organization_BASE, InsertedDateTime)`, PK `(SchoolGroupID, OrganizationID)`, **no FK to SchoolGroups**; `Diocese.SchoolGroupMembers (SchoolGroupID, SiteLoginID FK -> Access.SiteLogins, InsertedDateTime)`, PK `(SchoolGroupID, SiteLoginID)`, no FK to SchoolGroups. No triggers.

Diocese restriction:

- Group id (update): **Restricted** (`DioceseID = @DioceseID` on update and on the delete of the old links; a foreign id raises "School group not found" before anything changes).
- School ids: **Restricted to the diocese** (`o.DioId = @DioceseID`), silently dropped otherwise. Not restricted to `IsDioceseSchool = 1`, organization type, demo or "Available School": any organization row with that `DioId` can be linked (12 such links exist on the dev copy); they count in `SchoolCount` but are invisible in the edit form, so the next update from the UI silently removes them.
- Member ids (site logins): **Restricted to the diocese** (`Diocese.Users.DioId = @DioceseID` and `SiteID = 1`), silently dropped otherwise. Not filtered on `IsLoginDisabled` / `IsDeleted` (the form only lists enabled users; 40 of the 51 member rows on the dev copy belong to disabled or deleted users, and an update from the UI drops them).

### e) Size

`@Schools` / `@Members` are `VARCHAR(8000)`: about 1,100 six-digit ids; longer lists are silently truncated by the parameter (a cut id at the end can make the JOIN fail). Largest group on the dev copy: 79 schools.

---

## 6. `DELETE api/v1/SchoolGroup/DeleteSchoolGroup`

### a) Parameters

| Name | Binding | C# type | Meaning | Sent by React |
|---|---|---|---|---|
| `schoolGroupId` | `[FromQuery]` | `int` | Group to delete | `row.id` of the list (`schoolGroupService.ts:52-57`) |

`dioceseId` = token claim (`SchoolGroupController:96-101`).

### b) `resultData`

`null`.

### c) Service logic

`SchoolGroupService:176-205`. `dioceseId <= 0 || schoolGroupId <= 0` -> 400 `BadRequest`. Otherwise the procedure runs and the result is always 200 `"Deleted Successfully."` (`ErrorMessages.DeleteSuccess`), **also when nothing was deleted** (unknown or foreign id). Exception -> 500 `InternalServerError`.

### d) Procedure

`Diocese.administration_deleteSchoolGroup` (`StroredProc:240`), `@DioceseID`, `@SchoolGroupID` (`SchoolGroupRepository:87-93`). **Hard delete** in one transaction: `DELETE SchoolGroupSchools` and `DELETE SchoolGroupMembers` (both joined to `SchoolGroups` with `sg.DioceseID = @DioceseID`), then `DELETE SchoolGroups WHERE SchoolGroupID = @SchoolGroupID AND DioceseID = @DioceseID`. No soft delete, no audit row. Effect: every member of the group loses that restriction; a login that was only in this group immediately sees **all** schools of the diocese again (see the membership model below).

Diocese restriction: **Restricted** (all three deletes require `DioceseID = @DioceseID`).

### e) Size

One group per call.

### What school groups do in the legacy system (membership model)

- A **school group** (`Diocese.SchoolGroups`) is a named set of schools of one diocese (`Diocese.SchoolGroupSchools`), with a set of **members** (`Diocese.SchoolGroupMembers`) that are **site logins** (`Access.SiteLogins.SiteLoginID`, `SiteID = 1` = the Diocese site) of diocese users (`Diocese.Users`).
- Users become members only through this screen (the "Group Members" multi-select). There is no self-service and no other writer (`administration_insertSchoolGroup` / `administration_updateSchoolGroup` are the only procedures that insert into these tables).
- Effect: `Diocese.getSchools(@DioceseID, @SiteLoginID, @OnlyOptionCSMS, @OrganizationTypeID)` returns, **when the site login is in at least one `SchoolGroupMembers` row**, only the distinct schools of all that login's groups (still `DioID = @DioceseID`, `IsDioceseSchool = 1`); a login in no group sees every school of the diocese. `getSchools` is referenced by 62 procedures/functions (school lists, directories, reports, dashboard). `SchoolGroupMembers` is also read directly by the notification pages (a member gets no "all schools" option: `communication_getNewNotificationPage`), the ad hoc reports (`reports_getAdHoc*`), next-year enrolment reports and the school-side `staff_getNotifications`.
- So a group is an **access restriction**, not just a reporting cluster: membership narrows what a diocese user sees. The group-admin screens themselves are not narrowed (endpoints 2-6 ignore the caller's own membership).

---

## 7. `GET api/v1/Dashboard/GetDetails`

### a) Parameters

`DashboardController:26-31`.

| Name | Binding | C# type | Meaning | Sent by legacy React | From |
|---|---|---|---|---|---|
| `dioceseId` | `[FromQuery]` | `int` | Diocese of the dashboard | yes | `useAuth().diocese.dioceseId` |
| `siteLoginId` | `[FromQuery]` | `int` | Site login; narrows the school figures to the login's school groups | yes | `Number(user.userAccessId \|\| user.userId)` |

React skips the call when either is 0 (`FrontEnd/diocese/src/modules/dashboard/pages/AdminDashBoard.tsx:108-142`; service `services/dashboardService.ts:20-29`).

### b) `resultData` shape

Root `DashboardPage`; the figures are flat top-level properties:

```json
{
  "DioceseName": "Diocese of Example",
  "CatholicSchoolCount": "42", "ReligiousEdSchoolCount": "60",
  "CatholicSchoolsSharingWithDiocese": "18", "CatholicSchoolCustomers": "25",
  "CatholicEnrollment": "6120", "ReligiousEdEnrollment": "0",
  "TotalActivePriests": "150", "TotalActiveDeacons": "80",
  "ParishCount": "120", "ParishesWithoutPastor": "7",
  "Notifications": { "Notification": [ { "ID": "991", "From": "OptionC", "Subject": "Maintenance", "StartDate": "11-18-2026" } ] },
  "SaintOfDay": { "Title": "St. Elizabeth of Hungary", "Summary": "...", "ID": "321", "Image": "1117.jpg", "PostedDate": "11/17/2026" }
}
```

| Property | Type | Meaning / computation |
|---|---|---|
| `DioceseName` | string | `dbo.Diocese.DioName` of `@DioceseID` |
| `CatholicSchoolCount` | string (int); **absent when the school set is empty** (SUM of no rows) | Schools from `getSchools(@DioceseID, @SiteLoginID, 0, NULL)` with `OrganizationTypeID = 1` |
| `ReligiousEdSchoolCount` | same | Same set, `OrganizationTypeID = 2` |
| `CatholicSchoolsSharingWithDiocese` | same | Type 1 with `Organization.OptionCSMS = 1` and share flag (`ShareDataWithDiocese`) = 1 |
| `CatholicSchoolCustomers` | same | Type 1 with `OptionCSMS = 1` |
| `CatholicEnrollment` | same | Sum of enabled students (`UsersSimple.Permission = 3 AND IsLoginDisabled = 0`) of type-1 schools with `OptionCSMS = 1` **and** share flag = 1 (students are counted only for sharing schools) |
| `ReligiousEdEnrollment` | string (int), always present (`ISNULL(..., 0)`) | Same for type 2 |
| `TotalActivePriests` | string (int), absent when the diocese has no clergy row | `Diocese.Clergy` with `DioceseID = @DioceseID`, `IsDeleted = 0`, `ClergyStatusID = 1`, `ClergyTypeID = 1` |
| `TotalActiveDeacons` | same | Same with `ClergyTypeID = 2` |
| `ParishCount` | string (int), always present | `COUNT` of `Diocese.ParishList` with `DioID = @DioceseID AND IsDeleted = 0` |
| `ParishesWithoutPastor` | string (int), absent when no parish | Same rows with `PastorClergyID IS NULL` |
| `Notifications.Notification` | object or array; absent when none | Active notifications targeted at the whole diocese: `dbo.Notifications` joined `dbo.NotificationTargets` with `nt.DioceseID = @DioceseID AND nt.OrganizationID IS NULL AND nt.GroupID IS NULL`, `IsDeleted = 0`, `StartDate <= now < EndDate + 1 day`, not cancelled; newest first |
| `.ID` | string (int) | `NotificationID` |
| `.From` | string; absent for a type other than 1/2 | `"OptionC"` (type 1) or the diocese name (type 2) |
| `.Subject` | string | `Title` |
| `.StartDate` | string `mm-dd-yyyy` | `CONVERT(VARCHAR, StartDate, 110)` |
| `SaintOfDay` | object, array when two saints share the day (4 days on the dev copy), absent when none | `Content.SaintOfDay` rows whose `PostDate` month/day = today (global, not per diocese) |
| `.Title` / `.Summary` | string | |
| `.ID` | string (int) | `SaintID` |
| `.Image` | string | `ImagePath` (file name) |
| `.PostedDate` | string `M/D/YYYY` | Month/day of `PostDate` with the **current** year |

The procedure also computes `Principal` per school, which is never returned (wasted work).

### c) Service logic

`DashboardService:23-52`, `TryAssignResult` 91-110.

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| `dioceseId <= 0` or `siteLoginId <= 0` | 400 | `ErrorMessages.BadRequest` | 400 |
| XML returned | 200 | `"Success"` | 200 |
| No row (cannot happen) | 200 | `"Success"` | 200, `resultData: ""` |
| Exception | 500 | `ErrorMessages.InternalServerError` | 500 |

### d) Procedure

`Diocese.general_getDashboardData` (`StroredProc:9`), `@DioceseID INT`, `@SiteLoginID INT` (`DashboardRepository:17-26`). School set from `Diocese.getSchools(@DioceseID, @SiteLoginID, 0, NULL)` into `#SchoolList`, two correlated `UPDATE`s over `dbo.UsersSimple` (principal, students), then one row `FOR XML PATH('DashboardPage')`.

Diocese restriction: **Restricted to the `dioceseId` passed** (schools via `getSchools` `DioID = @DioceseID` and the login's groups; clergy, parishes, notifications by `DioceseID` / `DioID`). At `HEAD` both ids come from the query, so any caller can read any diocese's dashboard and pass any `siteLoginId` (the uncommitted fix overwrites them with the token's claims). `@SiteLoginID` is not checked to belong to `@DioceseID`.

### e) Size

One object; notifications are the only list (active diocese-wide notifications, small). Cost: a pass over `UsersSimple` per school of the diocese.

### `GET api/v1/Dashboard/Saint` (contrary to the brief, it **is** used)

`DashboardController:42-47`, `[FromQuery] int? saintId`; `DashboardService:57-79`; `DashboardRepository:31-47`; procedure `[Diocese].[general_getSaintOfTheDayPage]` (`StroredProc:10`), `@SaintID INT` (no default). Returns `SaintOfTheDayPage.SaintOfTheDay` with `Title`, `Summary`, `ID`, `PostedDate`, `Image`, `Content` (HTML, `Details`), `MemberSchools`, `Lived`, `Questions.QandA[] {Question, Answer}`, `Links.Link[] {Url, Text, Label}`. Global content, no diocese. Used by the React page `/dashboard/saint-of-the-day` (`FrontEnd/diocese/src/modules/dashboard/pages/SaintOfTheDay.tsx`), reached from the dashboard "read more" link with router state `{ id: ID }`. Without `saintId` (page opened directly) the parameter is not sent and the procedure fails ("expects parameter @SaintID") -> 500. The page renders `Content` with `dangerouslySetInnerHTML`. 370 saints on the dev copy.

---

## Screen: U.S. Diocese Directory (`/us-diocese-directory`)

Files: `FrontEnd/diocese/src/modules/organization/routes/index.tsx:50-51`, `pages/usDioceseDirectory/UsDioceseDirectoryPage.tsx`, `services/usDioceseDirectory/usDioceseDirectoryService.ts`, `components/common/AlphabeticalDirectory.tsx` (all under `FrontEnd/diocese/src/modules/organization/`).

- Call: `GET UsDioceseDirectory/GetDirectory` on load (and on Retry).
- Card title: "U.S. Diocese Directory".
- Parsing (`UsDioceseDirectoryPage.tsx:47-137`): reads `directoryGroups[].name` and `.users[]` (also accepts PascalCase); entries without a name are dropped; address = `street, street2, "city state zip", country` joined with commas.
- Directory list (not a grid; `AlphabeticalDirectory`): search box labelled "Search", placeholder "Search by diocese name" (client-side filter over name, phone, fax, website, address), letter index, one block per diocese:
  - Heading: diocese name (`lastName`).
  - "Phone:" `workPhone` formatted `(xxx) xxx-xxxx`; "Fax:" `workFax` (only when present); "Email:" (always empty, no email is returned); "Website:" link (only when present; `https://` prefixed when it does not start with `http`, opens in a new tab); "Address:" formatted address.
  - Empty: "No records found".
- Loading: "Loading U.S. Diocese Directory" / "Fetching diocese contact information…". Error: EmptyState "Unable to load directory" + message (fallback "Unable to load the U.S. diocese directory right now. Please try again.") + "Retry".
- No add, edit or delete.

## Screen: School Group List (`/school-group-list`)

Files: `FrontEnd/diocese/src/modules/school-groups/routes/index.tsx:9-12`, `pages/SchoolGroupListPage.tsx`, `utils/schoolGroupParsers.ts:86-105`, `constants/schoolGroup.constants.ts`.

- Call: `GET SchoolGroup/GetSchoolGroupListPage` on load and after a delete. `document.title` and card title: "School Group List".
- Permission: actions, the name link and the add button require the UI permission `5006` (`MANAGE_SCHOOL_GROUPS_PERMISSION`, `constants/schoolGroup.constants.ts:5`); the API does not check it.
- Header button: "Add School Group" -> `/school-group-list/add`.
- Grid (`CustomDataTable`, client-side pagination, 50 per page, options 10/25/50/100/all, column filters, no export, no column manager); rows sorted by name client side:

| Header | Field | Notes |
|---|---|---|
| Actions | | only with permission 5006; icons "Edit" (-> `/school-group-list/edit` with state `{ groupId: ID }`) and "Delete" |
| Name | `Name` | sortable; link to edit (with permission) |
| # of Schools | `SchoolCount` | sortable |

- Delete: confirm dialog (SweetAlert, warning) title "Delete this item?", text `Are you sure you want to delete "{Name}"?`, buttons "Delete" / "Cancel" (focus on Cancel). Success toast "School group deleted successfully." (UI text, the API message is ignored); error toast = API `statusMessage` or "Unable to delete school group.".
- Loading: "Loading school groups...". Empty: "No school groups found.". Load error: toast with the API message or "Unable to load school group list.".

## Screen: School Group Add / Edit (`/school-group-list/add`, `/school-group-add`, `/school-group-list/edit`)

Files: `FrontEnd/diocese/src/modules/school-groups/routes/index.tsx:13-24`, `pages/SchoolGroupFormPage.tsx`, `utils/schoolGroupParsers.ts:44-57, 107-129`, `services/schoolGroupService.ts:24-50`.

- Mode: Add when the path ends with `/add` (note: the alias `/school-group-add` does **not** end with `/add`, so it is treated as Edit without a group id and redirects to the list). Edit takes `groupId` from router state only; missing -> redirect to `/school-group-list` ("Returning to school group list...").
- Call: `GET SchoolGroup/GetSchoolGroupDetailsPage?schoolGroupId=-1` (Add) or `=groupId` (Edit).
- Title: Add "New School Group"; Edit `"{Name} School Group Details"` (live from the Name field), fallback "Edit School Group".
- Without permission 5006: page header with description "You do not have permission to add or edit school groups.", card "Access denied" with the same text and button "Back to School Group List".
- Section "General Information" with the mandatory-field indicator; two-column grid:

| Label | Control | Required | Limits / validation | Options / value |
|---|---|---|---|---|
| Name | text input, placeholder "Enter your group name", autocomplete off | yes | `maxLength` 50; empty -> "This field is required." | `SchoolGroup.Name` |
| Schools | multi-select, searchable, not clearable, placeholder "Select" | yes | none selected -> "This field is required." | `Schools.SelectOption` (`Value` / `Display`), preselected where `IsSelected` = 1 |
| Group Members | multi-select, searchable, placeholder "Select" | no | | `Members.SelectOption`, preselected where `IsSelected` = 1 |

  Options without `Value` or `Display` are dropped by the parser (so schools with a NULL city can never be selected).
- Footer buttons (centered): "Add Group" / "Update Group" (submit, spinner while saving) and "Cancel" (-> list).
- Save: `POST SchoolGroup/InsertSchoolGroup` or `UpdateSchoolGroup` with `{ schoolGroupId, name (trimmed), schools, members }`. Success toasts (UI text): "School Group added successfully." / "School Group updated successfully.", then back to the list. Error toast: API `statusMessage` (so a duplicate name shows the generic 500 text) or "Unable to save this school group right now. Please try again.".
- Loading: "Loading school group details...". Load error: error alert titled with the page title, text = API message or "Unable to open the new school group form right now. Please try again." / "Unable to load this school group right now. Please try again.", button "Back to School Group List".
- No delete on this page.

## Screen: Dashboard (`/dashboard/admin-dashboard`; `/dashboard` redirects to it)

Files: `FrontEnd/diocese/src/modules/dashboard/routes/index.tsx:9-26`, `pages/AdminDashBoard.tsx`, `services/dashboardService.ts:20-29`.

- Call: `GET Dashboard/GetDetails?dioceseId&siteLoginId` once (skipped when either is 0, then "No dashboard data available for this account.").
- Card title: `"{DioceseName} Dashboard"` (fallback: session diocese name).
- Six link tiles in three columns (background photos `/assets/images/dashboard/*.jpg`):

| Column | Label | Value | Link |
|---|---|---|---|
| 1 top | Number of Diocesan Parishes: | `ParishCount` | `/parish-list` |
| 1 bottom | Total Active Clergy: | `TotalActivePriests + TotalActiveDeacons` | `/parish-clergy-details` |
| 2 top | Number of Catholic Schools: | `CatholicSchoolCount` | `/catholic-school-list` |
| 2 bottom | Students in Catholic Schools: | `CatholicEnrollment` | `/catholic-school-directory` |
| 3 top | Number of Religious Ed Schools: | `ReligiousEdSchoolCount` | `/religious-ed-school-list` |
| 3 bottom | Students in Religious Ed Schools: | `ReligiousEdEnrollment` | `/religious-school-directory` |

- Three circular progress items (SVG ring, percentage in the centre, rounded):

| Label | Text | Percentage | Colour |
|---|---|---|---|
| Schools Using OptionC | `CatholicSchoolCustomers / CatholicSchoolCount` | customers / count x 100 (0 when count 0) | `#5b9bd5` |
| Schools Sharing Data With Diocese | `CatholicSchoolsSharingWithDiocese / CatholicSchoolCount` | sharing / count x 100 | `#5b9bd5` |
| Parishes Without A Pastor | `ParishesWithoutPastor / ParishCount` | without / parishes x 100 | `#00b050` |

- Saint of the Day panel (only when `SaintOfDay` exists; first item when an array): image `{API base}/images/SaintImages/{Image}`, fallback `{API base}/Attachment/Viper/SaintImages/{Image}`, hidden when both fail; heading "Saint of the Day : {Title}"; date `PostedDate` formatted "Month D, YYYY"; `Summary`; link "read more" -> `/dashboard/saint-of-the-day` with state `{ id: ID }`.
- **Notifications are returned but not shown anywhere.** No chart.
- Loading: "Loading dashboard data...". Error: red box with the API message or "Failed to load dashboard details." (the service fallback "Unable to load dashboard details." is used when the body has no message).

---

## Findings

### Security

1. **Verdicts on diocese restriction (as implemented in SQL):**

| Endpoint | Verdict | Reason |
|---|---|---|
| UsDioceseDirectory/GetDirectory | Not applicable (public reference data) | Global list of U.S. dioceses; no id from the client |
| SchoolGroup/GetSchoolGroupListPage | Restricted | `sg.DioceseID = @DioceseID`; diocese from the token claim |
| SchoolGroup/GetSchoolGroupDetailsPage | Restricted | Group filtered on `DioceseID`; option lists from `getSchools` and `Diocese.Users.DioID` of the token's diocese |
| SchoolGroup/InsertSchoolGroup | Restricted | Schools kept only if `Organization.DioId = @DioceseID`; members only if `Diocese.Users.DioId = @DioceseID` and `SiteID = 1`; foreign ids silently dropped |
| SchoolGroup/UpdateSchoolGroup | Restricted | `UPDATE ... AND DioceseID = @DioceseID` + `RAISERROR` when not found (foreign group -> 500, nothing changed); same school/member filters as insert |
| SchoolGroup/DeleteSchoolGroup | Restricted | All three deletes require `DioceseID = @DioceseID`; foreign id = no-op (but reported "Deleted Successfully.") |
| Dashboard/GetDetails | Restricted to the `dioceseId` passed, which is **caller-chosen at HEAD** | All figures filtered by `@DioceseID`; `dioceseId`/`siteLoginId` come from the query (fenced only by the uncommitted fix) |

2. **School groups are an access-control feature.** Membership narrows `Diocese.getSchools` (62 callers) for the member's site login. Therefore the group endpoints are privileged: anyone who can call them can lift or impose restrictions on any diocese user. At HEAD the API checks only that a valid token with a `DioceseID` claim is present; **no role or permission** (the UI permission `5006` is not enforced on the server). Any signed-in user of the diocese, including a restricted group member, can edit or delete any group (including their own) and so remove their own restriction. The new service must require a manage-school-groups right on the server and should decide whether a restricted member may manage groups at all.
3. **Token scope.** The SchoolGroup endpoints trust the `DioceseID` claim of any token signed with `JWTSetting:SecurityKey`; issuer and audience are not validated. If the same key signs tokens of the school (SMS) site, a school staff token (which also carries its school's `DioceseID`, `IJwtTokenGenerator.cs:96`) would be accepted. Open question 19.
4. **Dashboard at HEAD is anonymous and caller-scoped** (the uncommitted working-tree change requires a token and replaces both ids with the token's claims, which closes this once deployed): any diocese's counts, clergy and parish figures and its diocese-wide notification subjects can be read by changing `dioceseId`; `siteLoginId` can be any login (choosing one without groups shows the unrestricted figures). The new endpoint must take both from `UserContextData`.
5. **Membership is not cleaned up for disabled users** and is not validated against `IsLoginDisabled`/`IsDeleted` on save (40 of 51 member rows on the dev copy are disabled or deleted users). Harmless for access while the login stays disabled; re-enabling the user silently re-applies an old restriction.
6. **Saint of the Day `Content` is rendered with `dangerouslySetInnerHTML`** (`SaintOfTheDay.tsx`): stored HTML from `Content.SaintOfDay.Details` (global content). Must go through the rich-text sanitising rule if migrated.

### Defects

7. Duplicate group name, duplicate ids in `schools`/`members`, and a non-integer id all end as 500 with the generic "Sorry, something went wrong..." text; there is no duplicate-name check or message (unique index `UX_DioceseID_Name` only).
8. Update of an unknown or foreign group returns 500, not 404; delete of an unknown or foreign group returns 200 "Deleted Successfully.".
9. Insert/Update accept any organization with the diocese's `DioId` (not only `IsDioceseSchool = 1` diocese schools of `getSchools`); such links count in `SchoolCount` but are invisible in the form and are silently removed by the next UI update. Same for disabled members (finding 5).
10. Schools with a NULL `OrgCity` (3 on the dev copy) and users with a NULL first/last name get no `Display`, are dropped by the React parser and can never be selected.
11. `ISNUMERIC` filter in the insert/update procedures does not prevent conversion errors (`1e5`, `1.5`, `$`); the `varchar` -> `int` JOIN can also fail before the filter is applied.
12. `@Schools`/`@Members` are `VARCHAR(8000)`: long lists are silently truncated. `@Name` is `VARCHAR(50)` while the column is `varchar(100)`.
13. `SchoolGroupSchools` and `SchoolGroupMembers` have no FK to `SchoolGroups` (orphans possible; none on the dev copy). Delete is hard, with no audit.
14. List procedure has no `ORDER BY`; the details procedure lists all organization types (Catholic and Religious Ed) with no type shown in the label.
15. Body validation is split: `[ApiController]` implicit `[Required]` returns `ValidationProblemDetails` (different shape from `ResultArgs`) for blank name / null lists, the service returns the envelope for the other cases; the success toasts in React are UI texts, not the API `statusMessage`.
16. Dashboard: SUMs over an empty school set or no clergy return NULL, so `CatholicSchoolCount`, `TotalActivePriests`, `ParishesWithoutPastor`, etc. are **absent** (React shows 0); the per-school `Principal` lookup is computed and never returned; the notification `WHERE` clause repeats three conditions twice; notifications are returned but not displayed. `CatholicEnrollment` counts only sharing schools, while the Catholic School List card "Current Students" (inventory C, `TotalStudents`) counts every OptionC SMS school: the two "students" figures differ for the same diocese. `PostedDate` of the saint uses the current year, not the post year.
17. `Dashboard/Saint` without `saintId` -> 500 (procedure parameter has no default); the saint page depends on router state, so a refresh or bookmark fails.
18. React: the route alias `/school-group-add` is treated as Edit and redirects to the list; the edit page depends on router state (`groupId`), so refresh/bookmark fails; the U.S. directory shows an always-empty "Email:" row.

### Open questions

19. Does the Diocese API share `JWTSetting:SecurityKey` with the school (SMS) and family APIs? If yes, which token types must the new service reject (finding 3)?
20. Who may manage school groups in the new portal (right id, Acutis-only per the menu decision?), and may a restricted group member manage groups?
21. Should membership be limited to enabled users and should disabled users' memberships be removed or kept?
22. Should groups be limited to diocese Catholic schools (type 1), or keep Religious Ed and non-diocese organizations as today?
23. Duplicate name: keep the unique `(DioceseID, Name)` rule with a proper "already exists" message (case-insensitive under the database collation)?
24. Dashboard: should the notification list be shown (it is returned but unused), and should the Saint of the Day be migrated at all (global content, separate page)?
25. Which "students" figure is authoritative for the dashboard and the school list (finding 16)?
