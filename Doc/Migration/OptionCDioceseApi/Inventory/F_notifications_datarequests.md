# Inventory F: Notifications and Data Requests

Read-only analysis of the legacy OptionC Diocese API (`D:\Project\OptionC_React_SRC`) for 18 endpoints (4 `Notifications`, 14 `DataRequest`) and the screens of the legacy React app `FrontEnd\diocese` that call them. Every path is relative to the legacy root. None of the procedures exists as a `.sql` file in the legacy repo (only 5 unrelated scripts under `Scripts/`); their texts, the table definitions and the counts quoted under "Size" were read from the legacy database copy `optionccom` on the dev SQL Server (`OBJECT_DEFINITION`, `INFORMATION_SCHEMA`, SELECT COUNT only). Two procedures named by the code do not exist in any of the 23 databases of that server (see 17 and 18).

The envelope, the XML-to-JSON conversion of `resultData` (PascalCase names, every value a string, NULL omitted, one item = object, empty document = `null`), the 204 empty-body behaviour and the missing authentication at `HEAD` are described in [C_catholic_schools.md, "Common behaviour"](C_catholic_schools.md#common-behaviour-applies-to-all-six-endpoints). Only the differences are noted here.

> **State of the legacy repo.** The analysis describes the committed `HEAD`. On 2026-11-19 the legacy working tree has an **uncommitted** change: `BackEnd/OptionCMicroservice/OptionC.Diocese/Program.cs` modified (drops `DisableAuthenticationPolicy`, adds `MapControllers().RequireAuthorization()` and `app.UseMiddleware<TokenScopeMiddleware>()`) and `BackEnd/OptionCMicroservice/OptionC.Diocese/Middlewares/TokenScopeMiddleware.cs` untracked (overwrites every `dioceseId` / `siteLoginId` of the query string, any case, and of the top-level JSON body with the `DioceseID` / `SiteLoginID` claims of the token). Where it changes a verdict it is marked "(uncommitted fix)".

## Source files

| Short name | Path (relative to legacy root) |
|---|---|
| NotificationsController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Communication/NotificationsController.cs` |
| DataRequestController | `BackEnd/OptionCMicroservice/OptionC.Diocese/Controllers/Communication/DataRequestController.cs` |
| NotificationsService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Communication/NotificationsService.cs` |
| DataRequestService | `BackEnd/OptionCService/OptionC.DioceseService/Service/Communication/DataRequestService.cs` |
| NotificationsRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Communication/NotificationsRepository.cs` |
| DataRequestRepository | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Repositorys/Communication/DataRequestRepository.cs` |
| NotificationInputs | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/NotificationInputs.cs` |
| DataRequestInputs | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/Models/Input/DataRequestInputs.cs` |
| StroredProc | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/StroredProc.cs` (`Communication.Notification` 120-129, `Communication.DataRequest` 131-148) |
| SQLParams | `BackEnd/OptionCInfrastructure/OptionC.DioceseInfrastructure/SQLParams.cs` (`Communication` 142-156, `DataRequestCategory` 264-268, `DataRequest` 271-281) |
| Action names | `BackEnd/OptionC.Common/APIActionName.cs:2978-3005` |
| ClientInfoMiddleware | `BackEnd/OptionCMicroservice/OptionC.Base/Middlewares/ClientInfoMiddleware.cs` |
| CloudFileStorage | `BackEnd/OptionC.Common/Services/CloudFileStorage.cs` |
| MessageCatalog | `BackEnd/OptionC.Common/MessageCatalog.cs` |
| BaseController | `BackEnd/OptionCMicroservice/OptionC.Base/BaseController.cs` |
| School-side upload (other API) | `BackEnd/OptionCService/OptionC.ComponentService/Service/DioceseDataRequest/DioceseDataRequestService.cs` |
| React | `FrontEnd/diocese/src/modules/notifications/...`, `FrontEnd/diocese/src/modules/data-requests/...` |

## Differences from the common behaviour

| Item | This feature |
|---|---|
| Where `dioceseId` / `siteLoginId` come from | 16 of the 18 endpoints take **no** `dioceseId`/`siteLoginId` parameter: they read `ICurrentUserService.DioceseID` / `.SiteLoginId`, filled by `ClientInfoMiddleware` **only when the request carries a valid token** (`ClientInfoMiddleware:23-27` skips anonymous requests; `SiteLoginId` = claim `SiteLoginID`, else the decrypted user id, 65-72; `DioceseID` = claim `DioceseID`, 201-204). At `HEAD` an anonymous call therefore gets `dioceseId = 0` and answers 400. Exceptions: `GetSchoolList` and `GetArchivedRequestList` bind `[FromQuery] int dioceseId` (caller-chosen at `HEAD`, token value with the uncommitted fix), and `GetCategoryListByID` passes the constant **177** (`DataRequestController:45`). |
| Server-side rights | None. The React rights `5004` (Notifications) and `5005` (Send to diocese users) (`FrontEnd/diocese/src/modules/notifications/constants/notification/notification.constants.ts:2,5`) and any data-request right are checked only in the UI. |
| `statusCode` 203 | `ErrorCodes.Failed = 203` (`MessageCatalog:18`) is not in `GetResponseByStatusCode` (the 203 line is commented, `BaseController:170`), so it falls to `_ => BadRequest(resultArgs)` (`BaseController:193`): **HTTP 400 with the envelope, `statusCode` 203**. |
| Rows affected | Every write procedure has `SET NOCOUNT ON`, so `IDapperHandler.ExecuteAsync` (`BackEnd/OptionC.DBEngine/DapperHandler.cs:85-90`) always returns **-1**. Notifications treat "0" as failure, data requests treat "-1" as success: in practice every write reports success whether or not a row was changed. |
| C#-built `resultData` | Write actions of `DataRequest` return `new { RowsAffected = rowsAffected }`, serialized camelCase: `{"rowsAffected": -1}`. Notification writes leave `resultData: null`. |
| File download | `DownloadSubmissionFile` returns a file, not the envelope (see 18). |
| Messages used | `ErrorMessages` (`MessageCatalog`): `SaveSuccess = "Saved Successfully."` (298), `UpdateSuccess = "Updated Successfully."` (302), `UpdateFailed = "Unable to Updated record."` (306), `CancelSuccess = "Cancelled successfully."` (307), `SaveFailed = "Unable to save record."` (332), `DeleteSuccess = "Deleted Successfully."` (335), `DeleteFailed = "Unable to delete record."` (336), `CancelFailed = "The cancellation is failed."` (424), plus `BadRequest`, `NotFound`, `NoRecordFound`, `InternalServerError` as in C. |
| Empty result | The read procedures always return one row (`SELECT (subquery) FOR XML PATH('Root')`); when the subquery is empty the document is `<Root/>`, so `resultData: null` with 200. `TryAssignResult` (`NotificationsService:205-219`, `DataRequestService:578-597`) never sees `null` (repositories return a list); the "204 / Record not found." branch is dead code. |
| Body binding | `BaseController` has `[ApiController]` (line 16): malformed JSON gives the framework 400 ProblemDetails, not the envelope. |

---

## Notification model (needed for every notification endpoint)

Tables (dev copy): `dbo.Notifications` (`NotificationID`, `NotificationTypeID tinyint` 1 OptionC / 2 diocese / 3 school, `AffiliationID int` = diocese id for type 2, `Title varchar(100)`, `Content varchar(max)`, `StartDate`/`EndDate smalldatetime`, `CancelledDate smalldatetime NULL`, `EnteredByUserID`, `EnteredByLoginUserID`, `IsDeleted bit`, `InsertedDateTime`, `UpdatedDateTime`) and `dbo.NotificationTargets` (`NotificationTargetID`, `NotificationID`, `DioceseID`, `OrganizationID`, `GroupID`, `PermissionID`, `OrganizationTypeID`, `InsertedDateTime`). Read receipts: `dbo.NotificationReceipts` (by `SiteLoginID` for diocese users, by `UserID` for school users).

How a save turns the form into target rows (`dbo.generic_insertNotification`, same block in `dbo.generic_updateNotification`):

| Form choice | `NotificationTargets` row(s) |
|---|---|
| "Diocese Users" (`SendToDioceseUsers = 1`) | one row `(NotificationID, DioceseID)`, every other column NULL |
| School list value `-1` ("All Catholic Schools") | per selected permission: `OrganizationID = -1, OrganizationTypeID = 1` |
| `-2` ("All Religious Ed Schools") | per permission: `OrganizationID = -1, OrganizationTypeID = 2` |
| a school id `8601` | per permission: `OrganizationID = 8601, OrganizationTypeID = NULL`; kept only when `Organization.DioId = @DioceseID` |
| a school group `G5` | per permission: `GroupID = 5, OrganizationID = NULL`; kept only when `Diocese.SchoolGroups.DioceseID = @DioceseID` |
| School users list | `PermissionID`: 9 = Administrators, 4 = Staff (UI); the procedure accepts any numeric value. Rows on the dev copy: 9 (339), 4 (341), 2 parents (84), 3 students (47), 0 (1), NULL = diocese rows (223) |

The school list is CROSS JOINed with the school-users list, so schools without a selected user group create **no** target row (silently).

**Where recipients see them (legacy readers)**

| Recipient | Reader | Rule |
|---|---|---|
| Diocese portal users | `[DioceseNew].[General_getUserNotificationsAjaxPage]` (header dropdown, `StroredProc:128`); detail + receipt `Diocese.general_getDisplayNotificationAjaxPage` | `nt.DioceseID = @DioceseID AND nt.OrganizationID IS NULL AND nt.GroupID IS NULL`, `StartDate <= now < EndDate + 1 day`, not cancelled, not deleted |
| School staff, classic SIS dashboard | `dbo.staff_getNotifications` and `SIS.staff_getNotifications` (block `If @IsDioceseSchool = 1`), message link `messagedetails.asp?src=d&ID=` | `NT.DioceseID = @DioID` (or -1), `NT.OrganizationID = @OrgID OR (NT.OrganizationID = -1 AND NT.OrganizationTypeID = school type)`, `NT.PermissionID = user Permission`, `NT.GroupID IS NULL`; plus group rows through `Diocese.SchoolGroupSchools.OrganizationID = @OrgID`; same date window |
| School staff, detail + read receipt | `dbo.getStaffNotifications @Type = 'd'` (used by the SMS API, `BackEnd/OptionCInfrastructure/OptionC.SMSInfrastructure/StroredProc.cs:827`) | inserts `NotificationReceipts(NotificationID, UserID)`; returns the notification when **any** target of it has the user's diocese (no organization/permission check) |
| School staff, React SIS dashboard | `SIS.Staff_GetDashboard_New` / `SIS.Staff_GetAnnouncements` (`SMSInfrastructure/StroredProc.cs:847,851`) call `SIS.staff_getNotifications_New`, whose diocesan block is **commented out** | the React school portal does **not** list diocesan notifications |
| Students / relatives / mobile | `dbo.getNotificationsByUserID`, `API.getNotificationsByUserID` | requires `nt.OrganizationTypeID = school type` and `nt.PermissionID = user Permission`: individual-school targets (type NULL) and group targets never match; only "All Catholic/RE Schools" rows with permission 2 or 3 reach parents/students |

---

## 1. `GET api/v1/Notifications/GetList`

### a) Parameters

`NotificationsController:22-27`: none. `dioceseId`, `siteLoginId` from the token (`NotificationsService:23-24`). The React app still sends `dioceseId` and `siteLoginId` as query values (`notificationService.ts:64-76`); they are ignored.

### b) `resultData`

```json
{ "Notifications": { "Notification": [
  { "ID": "192", "Subject": "Snow day", "IsCancelled": "0", "StartDate": "01/10/2026", "EndDate": "01/12/2026",
    "SendToDiocese": "1", "SchoolList": " All Catholic Schools, North Deanery", "SchoolUserList": " Administrators, Staff" } ] } }
```

| Property | Rule |
|---|---|
| `ID` | `NotificationID` |
| `Subject` | `Title` |
| `IsCancelled` | `"1"` when `CancelledDate` is set |
| `StartDate`, `EndDate` | `CONVERT(VARCHAR, ..., 101)`, `MM/dd/yyyy` |
| `SendToDiocese` | `"1"` when a diocese-users target row exists |
| `SchoolList` | `", "`-joined names: `All Catholic Schools`, `All Religious Ed Schools`, school names, group names. Absent when no school/group target. Built with `STUFF(... FOR XML PATH(''),1,1,'')`, which removes only the comma: **leading space**, and `&`, `<` in names come out entity-encoded (`&amp;`) |
| `SchoolUserList` | `", "`-joined `Administrators` / `Staff` / `Parents` (permission 6, never stored), same leading space; permissions 2, 3, 0 are not named and do not appear |

`resultData: null` when the user has no notification in the window.

### c) Service logic

`NotificationsService:17-49`. `dioceseId <= 0 || siteLoginId <= 0` -> 400 `ErrorMessages.BadRequest`; success 200 `"Success"`; exception 500 `InternalServerError`. No side effect.

### d) Procedure

`Diocese.communication_getNotificationListPage @DioceseID, @SiteLoginID` (`StroredProc:122`, `NotificationsRepository:21-28`). Filters `n.NotificationTypeID = 2 AND n.AffiliationID = @DioceseID AND n.IsDeleted = 0 AND n.EnteredByUserID = @SiteLoginID AND n.EndDate > DATEADD(DAY, -7, GETDATE())`, `ORDER BY n.StartDate DESC`.

Diocese restriction: **Restricted** (diocese and author from the token). Each user sees only notifications **he** entered.

### e) Size

Not paged. Bounded by the author's notifications ending within the last 7 days or later (dev copy: at most 217 type-2 notifications for one diocese in total, 22 targets per notification at most). The UI pages client side (25 rows).

---

## 2. `GET api/v1/Notifications/GetForm`

### a) Parameters

`NotificationsController:40-45`

| Name | Binding | C# type | Default | React sends |
|---|---|---|---|---|
| `includeCatholicSchools` | `[FromQuery]` | `bool` | false | `hasPermission("5004")` |
| `includeReligiousEdSchools` | `[FromQuery]` | `bool` | false | `hasPermission("5004")` |
| `notificationId` | `[FromQuery]` | `int` | 0 | **-1** for a new form, the id from route state for view (`NotificationFormPage.tsx:105-111`) |

`notificationId > 0` -> detail procedure, else new-page procedure (`NotificationsService:74-76`).

### b) `resultData`

New form (root `NewNotificationPage`):

```json
{ "Schools": { "SelectOption": [
    { "Value": "-1", "Display": "All Catholic Schools" },
    { "Value": "-2", "Display": "All Religious Ed Schools" },
    { "Value": "G5", "Display": "North Deanery (school group)" },
    { "Value": "8601", "Display": "St. Mary School (Springfield)" } ] },
  "SchoolUsersGroups": { "SelectOption": [
    { "Value": "9", "Display": "Administrators", "IsSelected": "0" },
    { "Value": "4", "Display": "Staff", "IsSelected": "0" } ] } }
```

Detail form (root `NotificationDetailPage`) adds:

```json
"Notification": { "ID": "192", "Subject": "...", "Content": "<p>html</p>", "IsDeleted": "0", "IsCancelled": "0",
  "StartDate": "01/10/2026", "EndDate": "01/12/2026", "SendToDiocese": "1", "SchoolList": "-1,G5,8601", "SchoolUserList": "4,9" }
```

`SchoolList` here is the comma-joined option **values** (`-1`, `-2`, `G{id}`, organization id), `SchoolUserList` the permission ids (no spaces). `Notification` is **absent** when the id is not a live type-2 notification of the caller's diocese.

Option rules: order `-1`, `-2`, groups, schools, then by `Display`. `-1`, `-2` and groups only when the login is in no `Diocese.SchoolGroupMembers` row (`@ShowAllOption`) and the matching flag is on. Schools from `Diocese.getSchools(@DioceseID, @SiteLoginID, 1, @OrganizationTypeID)` (only `OptionCSMS = 1` schools, and only the login's group schools); type NULL when both flags, 1 when only Catholic, **2 when neither flag** (a user without right 5004 gets the Religious Ed list). `Display` is `OrganizationName + ' (' + OrgCity + ')'`: **absent when `OrgCity` is NULL**.

### c) Service logic

`NotificationsService:58-92`: 400 when the token has no diocese/login; 200; 500 on exception. No side effect.

### d) Procedures

- `Diocese.communication_getNewNotificationPage @DioceseID, @SiteLoginID, @IncludeCatholicSchools, @IncludeReligiousEdSchools` (`StroredProc:123`).
- `[Diocese].[communication_getNotificationDetailInfoPage] @DioceseID, @NotificationID, @SiteLoginID, @IncludeCatholicSchools, @IncludeReligiousEdSchools` (`StroredProc:124`, `NotificationsRepository:54-60`): notification filtered by `NotificationTypeID = 2 AND AffiliationID = @DioceseID AND IsDeleted = 0 AND NotificationID = @NotificationID` (not by author).

Diocese restriction: **Restricted.** `notificationId` is fenced by `AffiliationID = @DioceseID`; schools by `getSchools`, groups by `SchoolGroups.DioceseID`. Any user of the diocese can read any notification of the diocese (not only his own, unlike the list).

### e) Size

One notification plus the school options (all OptionC-customer schools of the diocese, tens to a few hundred).

---

## 3. `POST api/v1/Notifications/SaveNotification`

### a) Parameters

`NotificationsController:59-64`, `[FromBody] NotificationInputs.SaveNotification` (`NotificationInputs:15-56`). No validation attributes.

| JSON property | C# type | Default | Server rule | React sends (`notificationService.ts:95-116`) |
|---|---|---|---|---|
| `notificationId` | `int` | 0 | > 0 = update | 0 (the edit screen is read-only, so never > 0) |
| `subject` | `string` | `""` | trimmed; procedure `@Title VARCHAR(100)` (silent truncation, non-Latin -> `?`) | form value, UI max 50 |
| `content` | `string` | `""` | not trimmed, not sanitized; `VARCHAR(MAX)` | rich-text HTML |
| `startDate`, `endDate` | `string` | `""` | trimmed; converted by SQL Server to `SMALLDATETIME` (`MM/dd/yyyy` under `us_english`); `""` becomes **1900-01-01**; an invalid string is a conversion error -> 500 | `MM/dd/yyyy` |
| `sendToDioceseUsers` | `bool` | false | none | form value, forced false without right 5005 |
| `schoolList` | `string` | `""` | trimmed; CSV of `-1`, `-2`, `G{id}`, school ids (`VARCHAR(8000)`) | `schoolIds.join(",")` |
| `schoolUsersList` | `string` | `""` | trimmed; CSV of permission ids | `schoolUserIds.join(",")` |
| (`dioceseId`, `siteLoginId`) | not bound | | | sent, ignored |

### b) `resultData`

`null`.

### c) Service logic

`NotificationsService:103-151`.

| Case | `statusCode` | `statusMessage` | HTTP |
|---|---|---|---|
| body null, or no diocese/login in the token | 400 | `BadRequest` | 400 |
| insert (`notificationId <= 0`), procedure returns | 200 | `"Saved Successfully."` | 200 |
| update (`notificationId > 0`) | 500 | `InternalServerError` | 500 (always, see d) |
| `rowsAffected == 0` | 203 | `"Unable to save record."` / `"Unable to Updated record."` | 400 (never reached, NOCOUNT gives -1) |
| exception | 500 | `InternalServerError` | 500 |

No server check of: dates order, end >= start, subject/content required, school-users required when schools are chosen, rights 5004/5005, group-membership restriction (`@ShowAllOption`) of the user. No e-mail and no push: the notification is only stored, and readers pick it up between `StartDate` and `EndDate` + 1 day.

### d) Procedures

`NotificationsRepository:73-99` adds `Title, Content, StartDate, EndDate, DioceseID, NotificationTypeID = 2 (line 88, constant line 11), EnteredByUserID = siteLoginId, SendToDioceseUsers, SchoolList, SchoolUsersList`, plus `NotificationID` on update.

- Insert: `[dbo].[generic_insertNotification]` (`StroredProc:125`). Sets `AffiliationID = @DioceseID` for type 2, inserts the notification and the target rows (table above) in one transaction. School ids kept only when `o.DioId = @DioceseID OR value IN ('-1','-2') OR @DioceseID IS NULL`; groups only when `sg.DioceseID = @DioceseID`. `ISNUMERIC` filters non-numbers.
- Update: `[dbo].[generic_updateNotification]` (`StroredProc:126`) has **no `@NotificationTypeID` parameter**, but the repository always sends it: SQL Server rejects the call ("too many arguments specified") before it runs, so **update always fails with 500**. If fixed, the procedure updates `WHERE NotificationID = @NotificationID AND AffiliationID = @AffiliationID` (= diocese for type 2), then deletes and re-creates all targets.

Diocese restriction: **Restricted** for the notification and the school/group ids. **Not restricted:** permission ids (any number, e.g. 2 parents, 3 students), and the "All" options / schools outside the user's school groups for a group-limited user.

### e) Size

One notification; targets = (schools + groups) x permissions.

---

## 4. `POST api/v1/Notifications/CancelNotification`

### a) Parameters

`NotificationsController:74-80`, `[FromBody] NotificationInputs.CancelNotification` (`NotificationInputs:61-77`): `dioceseId int`, `siteLoginId int` (bound but **unused**), `notificationId int`. React sends all three (`notificationService.ts:118-132`). Null body -> `ArgumentNullException` -> 500 from the framework.

### b) `resultData`

`null`.

### c) Service logic

`NotificationsService:158-193`: no diocese/login or `notificationId <= 0` -> 400; otherwise always 200 `"Cancelled successfully."` (the `rowsAffected == 0` -> 203 `"The cancellation is failed."` branch is unreachable). Exception -> 500.

Effect: `CancelledDate = GETDATE(), IsDeleted = 0` when the notification has started; `CancelledDate = NULL, IsDeleted = 1` when it starts in the future (it then disappears from the list). `EnteredByUserID` is overwritten with the canceller.

### d) Procedure

`dbo.generic_cancelNotification @AffiliationID = dioceseId, @EnteredByUserID = siteLoginId, @NotificationID` (`StroredProc:127`, `NotificationsRepository:108-116`): `UPDATE dbo.Notifications ... WHERE NotificationID = @NotificationID AND AffiliationID = @AffiliationID`.

Diocese restriction: **Restricted, with a gap.** Fenced by `AffiliationID`, but **not by `NotificationTypeID = 2`**: a type-1 or type-3 notification whose `AffiliationID` equals the caller's diocese number (type 3 = a school's `OrganizationID`) can be cancelled (0 such rows on the dev copy). Not restricted to the author. Success is reported for an id of another diocese too.

### e) Size

One row.

---

## Data request model

Tables (dev copy): `Diocese.DataRequestCategories` (`DataRequestCategoryID`, `DataRequestCategoryName varchar(50)`, `DataRequestCategoryDescription varchar(max) NULL` (HTML), `DioceseID NULL` = global, `IsDeleted`), one global category "General"; `Diocese.DataRequest` (`DataRequestID`, `DataRequestCategoryID`, `DataRequestTypeID`, `DioceseID`, `IsSchoolRequest`, `IsReligiousEdRequest`, `DataRequestName varchar(100)`, `DataRequestDescription varchar(1000)`, `DueDate date`, `IsMandatory`, `IsComplete`, `IsDeleted`, `InsertedDateTime`, `UpdatedDateTime`); `Diocese.DataRequestSubmission` (`DataRequestSubmissionID`, `DataRequestID`, `OrganizationID`, `DateSubmittedBySchool`, `DataRequestDispositionTypeID`, `DateDispositioned`, `DispositionComment varchar(100)`, `SubmissionStatement varchar(2000)`, `SubmissionAffirmation bit`, `SubmissionDate`, `SubmissionFile varchar(1000)`, `SubmissionFileExtension varchar(8)`, `SubmissionNumber decimal`, `DispositionSiteLoginID`); lookups `Diocese.DataRequestTypes` (1 Statement, 2 Affirmation, 3 Date, 4 File, 5 Number) and `Diocese.DataRequestDispositionTypes` (1 New, 2 Accepted, 3 Rejected, 4 Withdrawn).

Schools submit through the **Component** API (`OptionC.Component/Controllers/DioceseDataRequest/DioceseDataRequestController.cs`, procedures `School.communication_*`). A file upload creates a submission row with `SubmissionFile = 'Data Requests/CategoryID {c}/DataRequestID {r}/{Name}.{School}.{SubmissionID}'` (`School.communication_insertDataRequestFileSubmission`) and stores the blob at `SubmissionFile + extension` in Azure container `diocese-{dioceseId}` (`DioceseDataRequestService.cs:174-178`). Nobody is notified when a request is published or dispositioned: schools see open requests in their own list (`School.communication_getDataRequestListPage`). Data requests target only "Catholic schools" (organization type 1) and/or "Religious Ed schools" (type 2) of the diocese; there is no per-school or per-group targeting.

The three list procedures compute per request: `NewSubmissions`, `SubmissionsAccepted`, `SubmissionsRejected` = `COUNT(DISTINCT OrganizationID)` of submissions with disposition 1/2/3, and `TotalParticipatingOrganizations` = schools of `Diocese.getSchools(@DioceseID, -1, 0, NULL)` whose type matches the request flags.

Request item shape (shared by 5, 6, 8, 12):

| Property | Rule |
|---|---|
| `DateCreated` | `InsertedDateTime`, `MM/dd/yyyy` |
| `DataRequestID`, `DataRequestTypeID`, `DataRequestTypeName` | |
| `IsSchoolRequest`, `IsReligiousEdRequest`, `IsComplete`, `IsMandatory` | `"1"` / `"0"` |
| `DataRequestName`, `DataRequestDescription` | |
| `DueDate` | `MM/dd/yyyy` |
| `NewSubmissions`, `SubmissionsAccepted`, `SubmissionsRejected`, `TotalParticipatingOrganizations` | string ints |

---

## 5. `GET api/v1/DataRequest/GetCategoryList`

### a) Parameters

`DataRequestController:25-30`: none (token diocese). React sends `dioceseId` (ignored), `dataRequestsService.ts:37`.

### b) `resultData`

```json
{ "DataRequestCategoryList": { "DataRequestCategory": [
  { "DataRequestCategoryID": "1", "DataRequestCategoryName": "General", "DataRequestCategoryDescription": "<p>..</p>",
    "DataRequests": { "DataRequest": [ { "DateCreated": "08/01/2026", "DataRequestID": "105", "...": "..." } ] } },
  { "DataRequestCategoryID": "7", "DataRequestCategoryName": "Finance", "DioceseID": "177" } ] } }
```

`DioceseID` absent for the global category; `DataRequestCategoryDescription` absent when NULL; `DataRequests` absent when the category has no active request. Only active requests (`IsComplete = 0`, not deleted). Categories ordered by id.

### c) Service logic

`DataRequestService:20-49`: `dioceseId <= 0` -> 400; 200; 500.

### d) Procedure

`[Diocese].[communication_getDataRequestCategoryListPage] @DioceseID` (`StroredProc:133`, `DataRequestRepository:18-25`): categories `IsDeleted = 0 AND (DioceseID = @DioceseID OR DioceseID IS NULL)`; requests `dr.DioceseID = @DioceseID`.

Diocese restriction: **Restricted.**

### e) Size

Not paged; dev copy: at most 20 categories and 147 requests for one diocese.

---

## 6. `GET api/v1/DataRequest/GetCategoryListByID`

### a) Parameters

`DataRequestController:41-46`: `categoryId` (`int`, no attribute, bound from the query). Diocese: **hard-coded `177`** (line 45). React: `fetchDataRequestCategoryDetails(categoryId)` from the category edit form (`dataRequestsService.ts:55`).

### b) `resultData`

Root `DataRequestCategoryDetailsPage`:

```json
{ "Category": { "DataRequestCategoryID": "7", "DataRequestCategoryName": "Finance", "DataRequestCategoryDescription": "<p>..</p>",
  "DioceseID": "177", "IsDeleted": "0", "DataRequests": { "DataRequest": [ { "...": "..." } ] } } }
```

All requests of the category, completed ones included (no `IsComplete` filter). `null` when the category is not diocese 177's or global.

### c) Service logic

`DataRequestService:57-86`: `categoryId <= 0` -> 400; 200; 500.

### d) Procedure

`[Diocese].[communication_getDataRequestCategoryDetailsPage] @DioceseID, @DataRequestCategoryID` (`StroredProc:134`, `DataRequestRepository:33-41`).

Diocese restriction: **Not restricted to the caller.** Every caller (with or without token at `HEAD`, also with the uncommitted fix, which cannot rewrite a constant) reads **diocese 177's** category and its data requests; every other diocese gets `null` for its own categories, so its edit screen fails.

### e) Size

One category with its requests.

---

## 7. `GET api/v1/DataRequest/GetNewDataRequestPage`

### a) Parameters

`DataRequestController:55-60`: none (token diocese). React sends `dioceseId` (ignored).

### b) `resultData`

```json
{ "Schools": { "SelectOption": [ { "Value": "-1", "Display": "All Schools" }, { "Value": "1", "Display": "All Catholic Schools" }, { "Value": "2", "Display": "All Religious Ed Schools" } ] },
  "DataRequestTypes": { "SelectOption": [ { "Value": "2", "Display": "Affirmation (a designation of yes or no)" }, { "Value": "3", "Display": "Date (a date entry)" }, { "Value": "4", "Display": "File (a file to be uploaded)" }, { "Value": "5", "Display": "Number (a numeric entry)" }, { "Value": "1", "Display": "Statement (a sentence or two)" } ] },
  "DataRequestCategories": { "SelectOption": [ { "Value": "7", "Display": "Finance" } ] } }
```

### c) Service logic

`DataRequestService:129-158`: 400 / 200 / 500.

### d) Procedure

`[Diocese].[communication_getNewDataRequestPage] @DioceseID` (`StroredProc:144`): fixed school options; all types; categories `IsDeleted = 0 AND (DioceseID = @DioceseID OR NULL)`.

Diocese restriction: **Restricted.**

### e) Size

Small lookups.

---

## 8. `GET api/v1/DataRequest/GetRequestList`

### a) Parameters

`DataRequestController:69-74`: none (token diocese).

### b) `resultData`

Root `DataRequestListPage`: `{ "DataRequestList": { "DataRequest": [ ... ] } }`, item = request item plus `DataRequestCategoryID`, `DataRequestCategoryName`, `DataRequestCategoryDescription`. Ordered `DueDate ASC, NewSubmissions DESC`. Active only.

### c) Service logic

`DataRequestService:93-122`: 400 / 200 / 500.

### d) Procedure

`Diocese.communication_getDataRequestListPage @DioceseID` (`StroredProc:138`): `dr.IsDeleted = 0 AND dr.IsComplete = 0 AND dr.DioceseID = @DioceseID`; the category is joined **without** a diocese filter.

Diocese restriction: **Restricted** for requests. A request attached to another diocese's category (possible through 15) would show that category's name and description.

### e) Size

Not paged; at most 147 requests per diocese on the dev copy.

---

## 9. `GET api/v1/DataRequest/GetSubmissionList`

### a) Parameters

`DataRequestController:86-91`

| Name | Binding | C# type | Default | React |
|---|---|---|---|---|
| `dataRequestId` | `[FromQuery]` | `int` | | from route state |
| `dispositionTypeId` | `[FromQuery]` | `int` | -1 | not sent (filters client side) |

`dispositionTypeId`: -1 all, 0 schools without a submission, 1-4 a disposition.

### b) `resultData`

Root `DataRequestSubmissionsPage`:

```json
{ "TotalSchools": "42", "SchoolsWithASubmission": "30", "AcceptedSchools": "25",
  "DataRequest": { "DataRequestID": "105", "DataRequestName": "...", "DataRequestDescription": "...", "IsComplete": "0", "DueDate": "09/30/2026", "DataRequestTypeName": "File" },
  "DataRequestSubmissionsList": { "DataRequestSubmission": [
    { "OrganizationID": "8601", "OrganizationName": "St. Mary School", "DataRequestSubmissionID": "1101", "DataRequestTypeName": "File",
      "DataRequestID": "105", "DateSubmittedBySchool": "09/12/2026", "DispositionTypeName": "New", "DataRequestDispositionTypeID": "1",
      "DispositionComment": "..", "DateDispositioned": "2026-09-13T10:12:00", "SubmissionStatement": "..", "SubmissionAffirmation": "1",
      "SubmissionDate": "09/12/2026", "SubmissionFile": "Data Requests/CategoryID 7/DataRequestID 105/Report.StMarySchool.1101",
      "SubmissionFileExtension": ".pdf", "SubmissionNumber": "12.50" },
    { "OrganizationID": "8602", "OrganizationName": "St. Joseph School" } ] },
  "DispositionTypes": { "SelectOption": [ { "Value": "2", "Display": "Accepted" }, { "Value": "1", "Display": "New" }, { "Value": "3", "Display": "Rejected" }, { "Value": "4", "Display": "Withdrawn" } ] } }
```

One row per school of the request's school type (latest submission per school); a school without a submission has only `OrganizationID` and `OrganizationName`. `DateDispositioned` is a raw datetime (ISO), the other dates `MM/dd/yyyy`.

### c) Service logic

`DataRequestService:167-196`: `dioceseId <= 0 || dataRequestId <= 0` -> 400; 200; 500.

### d) Procedure

`Diocese.communication_getDataRequestSubmissionsPage @DioceseID, @DataRequestID, @DispositionTypeID` (`StroredProc:141`, `DataRequestRepository:78-87`). School set `Diocese.getSchools(@DioceseID, -1, 0, @OrgType)`; latest submission per school in `#TopSubmission` restricted to `o.DioId = @DioceseID`.

Diocese restriction: **Partly restricted.** The school rows are fenced, but the `DataRequest` header (name, description, due date, type, complete flag), `SchoolsWithASubmission`, `AcceptedSchools` and the school-type choice are read by `DataRequestID` **without a diocese filter**: any diocese can read another diocese's request header and counts by number.

### e) Size

Not paged: one row per school of the diocese (max 147 submissions per request on the dev copy).

---

## 10. `GET api/v1/DataRequest/GetSchoolList`

### a) Parameters

`DataRequestController:120-125`: `[FromQuery] int dioceseId`. React sends the session diocese.

### b) `resultData`

Root `DataRequestSchoolListPage`: `{ "Schools": { "DataRequestSchoolStatus": [ { "OrganizationID", "OrganizationName", "Needed", "NeededThisMonth", "AcceptedThisMonth", "New", "Accepted", "Rejected", "Withdrawn" } ] } }`, ordered by `OrganizationID`.

### c) Service logic

`DataRequestService:203-232`: `dioceseId <= 0` -> 400; 200; 500 (log text inline).

### d) Procedure

`Diocese.communication_getDataRequestSchoolListPage @DioceseID` (`StroredProc:142`): schools `getSchools(@DioceseID, -1, 1, NULL)` (OptionC customers only) LEFT JOIN every request `dr.DioceseID = @DioceseID AND dr.IsComplete = 0` (cancelled requests **not** excluded, school type **not** matched to the request flags), LEFT JOIN all submissions. "This month" = `DATEDIFF(month, GETDATE(), DueDate) < 1` (past-due included).

Diocese restriction: procedure **restricted to `@DioceseID`**, but at `HEAD` `dioceseId` is the caller's query value: **any diocese's school status by number** (with or without token). (uncommitted fix: forced from the token.)

### e) Size

Not paged; schools x active requests x submissions rows aggregated per school.

---

## 11. `GET api/v1/DataRequest/GetArchivedRequestList`

### a) Parameters

`DataRequestController:135-140`: `[FromQuery] int dioceseId`. React sends the session diocese.

### b) `resultData`

Root `DataRequestListPage`: `{ "DataRequestList": { "DataRequest": [ ... ] } }`, same item as 8 plus `DateUpdated` (`MM/dd/yyyy`, used as "archived on").

### c) Service logic

`DataRequestService:239-268`: 400 / 200 / 500.

### d) Procedure

`Diocese.communication_getArchivedDataRequestListPage @DioceseID` (`StroredProc:143`): `IsDeleted = 0 AND IsComplete = 1 AND dr.DioceseID = @DioceseID`.

Diocese restriction: as 10, **caller-chosen `dioceseId` at `HEAD`** (uncommitted fix: forced from the token).

### e) Size

Not paged; grows forever (every completed request of the diocese).

---

## 12. `POST api/v1/DataRequest/InsertCategory`

### a) Parameters

`DataRequestController:155-161`, `[FromBody] DataRequestInputs.SaveCategoryDto` (`DataRequestInputs:14-25`): `name string?`, `description string?` (null -> `""`). React sends `{ name, description }` (`dataRequestsService.ts:87`); the description is rich-text HTML (UI max 250 characters, name max 50). **The same call is used to "edit" a category** (`DataRequestCategoryFormPage.tsx:129-132`): no id is sent, so editing creates a new category.

### b) `resultData`

`{"rowsAffected": -1}`.

### c) Service logic

`DataRequestService:363-390`: no diocese or blank name -> 400; `-1` -> 200 `"Saved Successfully."`; else 203 `"Unable to save record."` (HTTP 400, unreachable); exception 500. A name longer than 50 characters passes the procedure parameter (`VARCHAR(100)`) and fails the column (`varchar(50)`) -> 500. Description not sanitized.

### d) Procedure

`[Diocese].[communication_insertDataRequestCategory] @DioceseID, @DataRequestCategoryName, @DataRequestCategoryDescription` (`StroredProc:135`): plain `INSERT`.

Diocese restriction: **Restricted** (token diocese).

### e) Size

One row.

---

## 13. `POST api/v1/DataRequest/DeleteCategory`

### a) Parameters

`DataRequestController:171-176`: `[FromQuery] int categoryId` on a POST with empty body. React: `post("DataRequest/DeleteCategory", null, { params: { categoryId } })`.

### b) `resultData`

`{"rowsAffected": -1}`.

### c) Service logic

`DataRequestService:398-425`: 400 when no diocese or `categoryId <= 0`; 200 `"Deleted Successfully."` always otherwise; 500. Soft delete; its data requests are **not** deleted (they drop out of the category view because the category is deleted, but still show in the request list).

### d) Procedure

`[Diocese].[communication_deleteDataRequestCategory] @DioceseID, @DataRequestCategoryID` (`StroredProc:137`): `UPDATE ... SET IsDeleted = 1 WHERE DataRequestCategoryID = @id AND DioceseID = @DioceseID` (the global "General" category cannot be deleted, but success is still reported).

Diocese restriction: **Restricted.**

---

## 14. `POST api/v1/DataRequest/CancelDataRequest`

### a) Parameters

`DataRequestController:186-191` (method `DeleteDataRequest`): `[FromQuery] int requestId`, empty body.

### b) `resultData`

`{"rowsAffected": -1}`.

### c) Service logic

`DataRequestService:468-495`: 400 / 200 `"Deleted Successfully."` / 500. Soft delete, also with existing submissions; schools are not told.

### d) Procedure

`[Diocese].[communication_cancelDataRequest] @DioceseID, @DataRequestID` (`StroredProc:136`): `UPDATE Diocese.DataRequest SET IsDeleted = 1 WHERE DataRequestID = @id AND DioceseID = @DioceseID`.

Diocese restriction: **Restricted.**

---

## 15. `POST api/v1/DataRequest/SaveDataRequest`

### a) Parameters

`DataRequestController:201-206`, `[FromBody] DataRequestInputs.SaveDataRequestDto` (`DataRequestInputs:30-76`):

| JSON property | C# type | Server rule | Procedure type | React sends (`DataRequestFormPage.tsx:150-160`) |
|---|---|---|---|---|
| `dataRequestId` | `int` | 0 = insert, else update | INT | 0 or the edited id |
| `dataRequestCategoryId` | `int` | none | INT (FK) | selected category |
| `dataRequestTypeId` | `int` | none | INT (FK) | selected type |
| `isSchoolRequest`, `isReligiousEdRequest` | `bool` | none (both false allowed) | BIT | from "Type of Schools": `-1` both, `1` Catholic, `2` RE |
| `dataRequestName` | `string?` | required (not blank) | `VARCHAR(100)`, silent truncation | UI max 50 |
| `dataRequestDescription` | `string?` | none | `VARCHAR(1000)`, silent truncation; column NOT NULL, so null -> 500 | textarea, UI max 350, required in UI |
| `dueDate` | `string?` | empty -> DBNull | `DATETIME`; column NOT NULL, so null -> 500 | `yyyy-MM-ddT23:59:59` |
| `isMandatory` | `bool` | none | BIT | checkbox |

### b) `resultData`

`{"rowsAffected": -1}`.

### c) Service logic

`DataRequestService:433-460`: no diocese, null body or blank name -> 400; 200 `"Saved Successfully."` (insert and update alike); 500. No check that the category belongs to the diocese, that the due date is in the future, or that no school has submitted yet (the UI says "You may modify a Data Request as long as no schools have made a submission." but nothing enforces it). No notification to schools.

### d) Procedures

- Insert `Diocese.communication_insertDataRequest` (`StroredProc:139`): `INSERT` with `DioceseID = @DioceseID`, `IsDeleted = 0`.
- Update `Diocese.communication_updateDataRequest` (`StroredProc:140`): `UPDATE ... WHERE DataRequestID = @id AND DioceseID = @DioceseID`.

Diocese restriction: `dataRequestId` **restricted**; `dataRequestCategoryId` **not restricted** (any category id of any diocese is accepted; 0 such rows on the dev copy).

---

## 16. `POST api/v1/DataRequest/CompleteDataRequest`

### a) Parameters

`DataRequestController:217-222`: `[FromQuery] int requestId`, `[FromQuery] bool isComplete = true`, empty body. React: `true` to archive, `false` to "Reverse Archive".

### b) `resultData`

`{"rowsAffected": -1}`.

### c) Service logic

`DataRequestService:504-531`: 400 / 200 `"Saved Successfully."` / 500. Archiving closes the request to new school submissions (school side reads `IsComplete`).

### d) Procedure

`Diocese.communication_completeDataRequest @DioceseID, @DataRequestID, @IsComplete` (`StroredProc:145`): `UPDATE ... SET IsComplete = @IsComplete WHERE DataRequestID = @id AND DioceseID = @DioceseID`.

Diocese restriction: **Restricted.**

---

## 17. `POST api/v1/DataRequest/SaveSubmissionDisposition`

### a) Parameters

`DataRequestController:232-237`, `[FromBody] DataRequestInputs.SaveSubmissionDispositionDto` (`DataRequestInputs:81-97`): `dataRequestSubmissionId int`, `dispositionTypeId int`, `dispositionComment string?`. React sends 2 (Accept) / 3 (Reject) with a comment (UI max 150) per row, 1 with `""` for "Undo", and one call per pending submission for "Update All New".

### b) `resultData`

`{"rowsAffected": ...}` on success (never reached today).

### c) Service logic

`DataRequestService:539-566`: no diocese, null body or `dataRequestSubmissionId <= 0` -> 400; else the procedure call -> **always 500** today (d). `dispositionTypeId` is not validated.

### d) Procedure

`[Diocese].[communication_saveDataRequestSubmissionDisposition]` (`StroredProc:146`) with `@DioceseID, @DataRequestSubmissionID, @DispositionTypeID, @DispositionComment` (`DataRequestRepository:239-249`). **The procedure does not exist** (none of the 23 databases on the dev server). The existing equivalent is `Diocese.communication_insertDataRequestDisposition @DioceseID, @SiteLoginID = NULL, @DataRequestSubmissionID, @DispositionTypeID, @DispositionComment VARCHAR(100)` (also `DioceseNew.` with `@DispositionComment = ''`): it updates the submission only when `DataRequest.DioceseID` of the submission's request equals `@DioceseID`, and sets `DateDispositioned = GETDATE()`, `DispositionSiteLoginID = @SiteLoginID` (the C# code does not pass it). `Diocese.communication_insertDataRequestDispositionAllNew` does the same for all `New` submissions of one request in one call.

Diocese restriction: **endpoint broken**; the existing procedure would be **restricted** (submission -> request -> diocese).

---

## 18. `GET api/v1/DataRequest/DownloadSubmissionFile`

### a) Parameters

`DataRequestController:102-110`: `[FromQuery] int submissionId`. React: `httpClient.raw.get(..., { responseType: "blob" })`, file name from `Content-Disposition`, fallback `${SubmissionFile}${SubmissionFileExtension}` (`dataRequestsService.ts:308-336`).

### b) Response

Not the envelope. Success: `File(content, "application/force-download", fileName)` (`Content-Disposition: attachment; filename=...`), `fileName = Path.GetFileName(SubmissionFile + extension)`, e.g. `Report.StMarySchool.1101.pdf`. Failure (any cause, exceptions included): HTTP 404 with the plain text `File not found or access denied.`.

### c) Service logic

`DataRequestService:276-350`: no diocese or `submissionId <= 0` -> 404; reads the XML row, takes `SubmissionFile`/`SubmissionFileExtension` (or `FilePath`, `CurrentPath` variants), adds a leading dot when missing, then reads the blob from **Azure Blob Storage**, container `diocese-{token diocese}`, path `SubmissionFile + extension`, via `CloudFileStorage` (`AppStrings:StorageConnectionString`, present only in `appsettings.Development.json` of the Diocese API; the constructor fires `CreateIfNotExistsAsync` without awaiting, `CloudFileStorage:16-27, 41-48`). The whole file is buffered in memory. No disk storage.

### d) Procedure

`[Diocese].[communication_getDataRequestSubmissionFile]` (`StroredProc:147`, parameters `DioceseID`, `DataRequestSubmissionID`, `DataRequestRepository:123-131`): **does not exist**, so the call throws, the exception is logged and the endpoint **always answers 404**. The existing equivalent `Diocese.communication_getDataRequestSubmissionFilePath @DioceseID, @DataRequestSubmissionID` returns `SubmissionFile, SubmissionFileExtension FOR XML PATH('DataRequestSubmission')` filtered `s.DataRequestSubmissionID = @id AND dr.DioceseID = @DioceseID`. Allowed upload extensions are enforced on the school side (`_allowedFileExtensions` in `DioceseDataRequestService`); dev copy: 2,908 submissions with a file (`.pdf`, `.docx`, `.doc` most common).

Diocese restriction: **endpoint broken**; the existing procedure would be **restricted**, and the container is the token diocese. Note: 27 submissions on the dev copy belong to a school whose `DioId` differs from the request's diocese; the school-side upload writes to `diocese-{the school user's diocese}`, so such files may be in another container than the one the diocese reads.

---

## Screen: Notification List (`/notification-list`)

`FrontEnd/diocese/src/modules/notifications/pages/NotificationListPage.tsx`; route `routes/index.tsx:27-30` (old paths `/notifications`, `/communication/notification` redirect here).

- Card title "Notification List"; header button "Add New Notification" (only with right 5005, navigates to `/notifications/new`, 232-239).
- Grid (`CustomDataTable`, global search, column filters, export `Notification_List`, 25 rows per page, 286-302):

| Header | Field |
|---|---|
| Actions | View (eye, opens `/notification-list/edit` with `state.notificationId`), Cancel (disabled when cancelled) |
| Subject | `Subject` (link to view) |
| Start Date | `StartDate` |
| End Date | `EndDate` |
| To Diocese | `SendToDiocese` -> Yes/No |
| To School List | `SchoolList` |
| To School Users | `SchoolUserList` |
| Is Cancelled | `IsCancelled` -> Yes/No |

- Cancel confirmation: "Are you sure that you want to cancel this notification?" (Yes / No, destructive); success toast = API `statusMessage` ("Cancelled successfully."); error toast "Unable to cancel this notification right now. Please try again.". After a cancel the header notification dropdown is refreshed.
- Errors: empty state "Unable to load notifications" with Retry; "Diocese context is required to load notifications." when the session has no diocese.

## Screen: New Notification (`/notifications/new` -> `/new-notification`) and View Notification (`/notifications/edit` -> `/notification-list/edit`)

`pages/NotificationFormPage.tsx`, `validator/NotificationValidator.ts`. `/new-notification?id=N` redirects to the edit route. The edit route needs `location.state.notificationId`, otherwise it returns to the list (no deep link). **The edit route is always read-only** (`setIsReadOnly(!isNew)`, line 124): there is no update in the legacy UI.

- Titles: "Add New Notification" / "View Notification". Section "General Information" (mandatory indicator), section "Send To".

| Label | Control | Required | Limits / rules | Options |
|---|---|---|---|---|
| Subject | text | yes | max 50, not blank, "This field is required." / "Maximum 50 characters allowed." | |
| Start Date | date picker, output `MM/dd/yyyy` | yes | default today | |
| End Date | date picker | yes | "End date must be on or after start date." | default today |
| Content | **rich text editor** (HTML), min height 220 | yes | empty HTML counts as empty | |
| Diocese Users | checkbox | no | disabled without right 5005 | |
| Schools | multi-select | no | | `Schools.SelectOption` |
| School Users | multi-select | yes when a school is selected | | `SchoolUsersGroups` (defaults "Administrator"/"Staff" when no school is selected) |

- Buttons: "Add Notification" (new only) / Cancel (to `/notifications` = list). Invalid form toast: "Please fill in the required fields.". Success toast: API message ("Saved Successfully.") or "Notification saved successfully."; error "Unable to save this notification right now. Please try again.". The Schools list is loaded with both flags = right 5004.

## Screen: Data Requests, category view (`/category-list`)

`pages/DataRequestListPage.tsx` with `pages/partials/CategoryViewTab.tsx`; routes `modules/data-requests/routes/index.tsx:12-27` (old `/communication/...` paths redirect). Tabs (`constants/dataRequestTabs.ts:16-21`): "Category View" (`/category-list`), "Data Request View" (`/request-list`), "School View" (`/school-list`), "Archived Data Requests" (`/archived-list`, hidden on the category view).

- Card title "Data Request Category List"; button "Add New Category" (to `/category`).
- One accordion per category: name, Edit and Delete icons (hidden for a category named "General"), "Accepted Submissions: a / b" bar (sum over its requests); body: description rendered as **raw HTML** (`dangerouslySetInnerHTML`, line 263), "Data Requests in this Category", button "Add New Request" (to `/request` with the category), empty text "No active data requests in this category.".
- Nested grid (no paging/search/export): Request Name, Due Date, Mandatory (True/False), Request Type, Schools (All / Catholic Schools / Religious Ed Schools / None), Submissions (accepted / total %, bar), Missing (total - accepted - new), Accepted, Rejected, New, button "View Submissions".
- Delete category: dialog "Delete this item?" / `Are you sure you want to delete "{name}"?` (Delete / Cancel); toast "Category deleted successfully." (UI text, not the API message).
- Category form (`/category`, `DataRequestCategoryFormPage.tsx`): titles "New Data Request Category" / "Edit Data Request Category"; Category Name (text, required, max 50), Description (rich text, required, max 250); Save / Cancel; "No changes detected." warning; success toast = API message or "Category saved successfully."; edit mode lists the category's requests with a submissions modal. Edit saves through `InsertCategory` (duplicate) and loads through `GetCategoryListByID` (diocese 177).

## Screen: Data Request View (`/request-list`)

`RequestViewTab.tsx`: card "Data Request List", button "Add New Request", grid with export `data_request_list`:

| Header | Field |
|---|---|
| Actions | Edit (to `/request` with the row), Delete |
| Category | `DataRequestCategoryName` |
| Request Name | `DataRequestName` (link to edit) |
| Due Date | `DueDate` + badge "Past Due" / "Due today" / "Due tomorrow"-style / "Completed" |
| Submissions | accepted / `TotalParticipatingOrganizations` % |
| Missing | total - accepted - new |
| Accepted | `SubmissionsAccepted` |
| Rejected | `SubmissionsRejected` |
| New | `NewSubmissions` |
| View Submissions | button |

Delete dialog as above; toast "Data request deleted successfully.".

Request form (`/request`, `DataRequestFormPage.tsx`): titles "New Data Request" / "Edit Data Request" / "Archived Data Request Details" (read-only); note "You may modify a Data Request as long as no schools have made a submission."; fields Request Name (text, required, max 50), Data Request Category (dropdown, required, link to add a category), Type of Data Requested (dropdown, required, `DataRequestTypes`), Description (textarea, required, max 350), Due Date (date, required, min today, output `yyyy-MM-dd`), Type of Schools (dropdown, required, `Schools`), Mandatory Submission (checkbox). Buttons Save, Cancel, Complete & Archive (confirm: "Are you sure that you want to complete and archive this Data Request ? Schools will no longer be able to make submissions and the request will be moved to the archive.", Yes/No), Reverse Archive (confirm "Reversing an archive will again require schools to fulfill this Data Request.Are you sure ?"). Toasts: "Data request created successfully." / "Data request updated successfully." / "Data request completed and archived successfully." / "Data request restored successfully." (all built in the UI).

## Screen: School View (`/school-list`)

`SchoolViewTab.tsx`: card "School Submissions View", grid with export `data_request_school_status`: School Name, Submissions Due This Month ("Accepted: x%", `AcceptedThisMonth / NeededThisMonth`, bar), Total Submissions Overall (`Needed`), Missing (needed - accepted - new), Accepted, Rejected, School Withdrawn, New. Read-only.

## Screen: Submissions (`/submissions`)

`DataRequestSubmissionsPage.tsx`. Needs `location.state.request`; without it toast "No data request specified." and redirect to `/category-list`.

- Link "Return to Data Request List" / "Return to Archive List" (284), tabs, card title `Data Request :: {name} Latest Submissions` or `ARCHIVED Submissions :: {name}` (316-320).
- Progress cards (active only): "Submission Progress — Schools with a submission: a / b", "Approval Progress — Schools with accepted submission: a / b".
- Header: `{type} Submission Due Date: {date}`, description, buttons "View Request Details" (to `/request`), "Complete & Archive" (confirm "Complete & Archive Request?" / "Are you sure you want to complete and archive this data request?", toast "Data request completed and archived successfully.").
- Filter chips (client side, 386-398): All Schools, No Submission, Pending, Accepted, Rejected.
- Table (415-418): School Name, Date Submitted ("Not Submitted"), Latest Submission (file link `{SubmissionFile}{ext}` that downloads, else statement text or "-"; date/number/affirmation answers are not shown), Disposition: for a pending submission of an active request a select Accept/Reject, comment input (placeholder "Enter Comments (optional)", max 150) and Save; for a decided one the status badge, the comment and "Undo" (confirm "Revert Status?" / "Are you sure you want to undo this review and set it back to Pending?"); otherwise "No action required".
- Bulk card "Update All New/Pending As:" (Status Accept/Reject, Comments max 150, button "Update All New"; confirm "Bulk Update Submissions" / "Are you sure you want to update all {n} new/pending submissions at once?").
- Toasts: "Downloading file..." / "File downloaded successfully." / "Failed to download file."; "Submission status saved successfully."; "Submission status reverted to Pending."; `Successfully updated {n} submissions.`; "An error occurred during bulk update."; "Failed to load submissions list.". No upload on the diocese side (uploads are made by schools).

## Screen: Archived Data Requests (`/archived-list`)

`ArchivedViewTab.tsx`: card "Archived Data Requests", grid with export `data_request_archived`: Data Request Category, Request Name (+ "Archived" tag), Created (`DateCreated`), Archived (`DateUpdated`), Submissions (accepted / total %), button "View Submissions".

---

## Findings

### Security (diocese restriction)

1. **`GetCategoryListByID` is pinned to diocese 177** (`DataRequestController:45`): every caller reads diocese 177's category and data requests; the uncommitted fix cannot change it. Remove it from the allow-list, or re-implement with the token diocese.
2. **`GetSubmissionList` leaks another diocese's request header and counts** (name, description, due date, type, complete flag, schools with a submission, accepted schools) by `dataRequestId`. Fence: check `DataRequest.DioceseID = token diocese` before returning anything.
3. **`GetSchoolList` and `GetArchivedRequestList` take `dioceseId` from the query** at `HEAD` (any diocese by number, even anonymously). Only the uncommitted fix closes it; the new API must take the diocese from the token.
4. **`CancelNotification` is fenced by `AffiliationID` only**, not by `NotificationTypeID = 2`: a school (type 3) or OptionC (type 1) notification whose `AffiliationID` equals the diocese number can be cancelled. Not restricted to the author. Fence with type 2 + diocese, and report a real "not found".
5. **`SaveNotification` accepts any permission id** in `schoolUsersList` (parents 2, students 3, 0 are stored and reach parents/students through `getNotificationsByUserID`), and ignores the user's school-group limitation (a group-limited user can post to "All" schools or schools outside his groups). Validate both on the server.
6. **`SaveDataRequest` does not check `dataRequestCategoryId`**: a request can be attached to another diocese's category, whose name and description then appear in this diocese's request and archive lists.
7. **No server-side rights**: any signed-in diocese user can create, cancel, send to diocese users, publish data requests and disposition submissions; rights 5004/5005 are UI-only.
8. **Stored HTML without sanitizing**: notification `Content` (shown in school portals and the diocese header) and category descriptions (rendered with `dangerouslySetInnerHTML` in `CategoryViewTab.tsx:263`) are stored raw. The new API must sanitize rich text.
9. Restricted as written: `GetList`, `GetForm`, `GetCategoryList`, `GetNewDataRequestPage`, `GetRequestList`, `InsertCategory`, `DeleteCategory`, `CancelDataRequest`, `CompleteDataRequest`; `SaveSubmissionDisposition` and `DownloadSubmissionFile` would be restricted by the existing equivalent procedures.

### Defects

1. **Notification update always fails** (500): the repository sends `@NotificationTypeID` to `dbo.generic_updateNotification`, which has no such parameter (`NotificationsRepository:88`). Hidden in the legacy UI because the edit screen is read-only.
2. **`SaveSubmissionDisposition` always 500** and **`DownloadSubmissionFile` always 404**: their procedures `communication_saveDataRequestSubmissionDisposition` / `communication_getDataRequestSubmissionFile` do not exist; the real ones are `communication_insertDataRequestDisposition` and `communication_getDataRequestSubmissionFilePath`.
3. **Editing a category creates a duplicate** (the form calls `InsertCategory`, no update endpoint, although `Diocese.communication_updateDataRequestCategory` exists), and the edit screen loads diocese 177's data.
4. **Every write reports success** (`SET NOCOUNT ON` -> -1): cancelling/deleting/archiving an unknown or foreign id answers "Cancelled successfully." / "Deleted Successfully." / "Saved Successfully.". The 203 failure branch maps to HTTP 400.
5. Silent truncation and type gaps: notification title `VARCHAR(100)` and content `VARCHAR` (non-Unicode); data request name 100 / description 1000; disposition comment 100 vs UI 150; category name parameter 100 vs column 50 (-> 500); empty notification dates become 1900-01-01; dates are parsed by the SQL Server language setting.
6. List rendering: `SchoolList` / `SchoolUserList` start with a space and contain entity-encoded `&amp;`; school options without a city lose their `Display`.
7. School status view: counts cancelled requests, does not match the school type to the request flags, counts re-submissions more than once, and "due this month" includes past-due requests; it lists only OptionC-customer schools while the other views count all schools (`TotalParticipatingOrganizations` differs between views).
8. `#TopSubmission` joins back by `(OrganizationID, DateSubmittedBySchool)` without `DataRequestID`; the submissions page shows only statement answers (no date, number or affirmation).
9. Cancel of a not-yet-started notification sets `IsDeleted = 1` (it vanishes instead of showing "Cancelled"); cancel overwrites `EnteredByUserID`, so the original author loses it from his list.
10. School recipients: the React school portal (`SIS.staff_getNotifications_New`) no longer shows diocesan notifications at all; parent/student readers ignore individual-school and group targets; `dbo.getStaffNotifications 'd'` returns any notification of the diocese by id.
11. Nothing is paged; the archive and notification history grow without bound; `DownloadSubmissionFile` buffers whole files in memory.
12. No e-mail or push: recipients only see notifications when they open a portal; schools are not told about new, changed, cancelled or dispositioned requests.

### Open questions

1. Parishes as a second recipient kind: `NotificationTargets` addresses organizations through `OrganizationID` + `OrganizationTypeID` (1 Catholic school, 2 Religious Ed school) and groups through `GroupID`. Does the new portal add parishes as a new `OrganizationTypeID` (and a new "All Parishes" option, e.g. `-3`), or a separate target column/table, and which reader (Parish portal) shows them, with which roles in place of Administrators/Staff (permissions 9/4)?
2. Should the new API keep writing the legacy tables (`dbo.Notifications`, `dbo.NotificationTargets`) so that the classic SIS readers still work, given that the React SIS dashboard no longer reads them?
3. Keep "each user sees only his own notifications" (list filter `EnteredByUserID`) or show all notifications of the diocese?
4. Should notifications be editable (the legacy edit is read-only and the update path is broken)? If yes, until when (before `StartDate`?).
5. Which permission groups may be targeted (only Administrators/Staff, or also parents/students as in old data)?
6. Data requests for parishes: do Religious Ed "schools" (organization type 2) map to parishes in the new model?
7. Which blob container holds a submission file when the school's diocese differs from the request's diocese (27 rows on the dev copy)?
8. Should disposition (accept/reject) or a new request notify the school (e-mail), which legacy never did?
