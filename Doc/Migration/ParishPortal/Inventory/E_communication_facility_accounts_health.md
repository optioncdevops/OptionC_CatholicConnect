# E. Communication, Facility Management, Accounting and Church Health (Parish Portal)

Read-only legacy inventory for the migration. Scope: Communication (`pages/communication/**`), Facility Management (`pages/facilityManagement/**`), Accounting (`pages/accountAndPayroll/**`), Church Health (`pages/chruchHealth/**`) of the old parish app, their Redux slices, controllers, console jobs and database objects.

Abbreviations:
- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-parish\src`
- **BE** = `D:\Project\CHMS_SRC\Backend\OptionC_CHMS`
- **DB** = legacy database `optionccom_chms` (read with read-only `OBJECT_DEFINITION` / catalog queries)

---

## 0. Cross-cutting facts of the area

### 0.1 Authorization: every controller of the area is anonymous

None of the controllers of this area carries `[Authorize]`, and `BE\CHMS.API\Program.cs` registers no fallback policy (no `AddAuthorization` / `FallbackPolicy` / `RequireAuthorization` in the file). Every endpoint below is callable without a token.

| Controller | File | Attribute |
|---|---|---|
| `AlertMessageController` | `BE\CHMS.API\Areas\Alerts\AlertMessageController.cs:20` | `[Authorize]` commented out |
| `AnnouncementController` | `BE\CHMS.API\Areas\Administration\AnnouncementController.cs:10-14` | none |
| `ConnectCardController` | `BE\CHMS.API\Areas\Parish\ConnectCard\ConnectCardController.cs:21` | `[AllowAnonymous]` on the class (and again on Save, `:86`) |
| `BlogsAndForumsController` | `BE\CHMS.API\Areas\Parish\BlogsAndForums\BlogsAndForumsController.cs:17` | `[Authorize]` commented out |
| `BuildingManagementController` | `BE\CHMS.API\Areas\Parish\FacilityManagement\BuildingManagement\BuildingManagementController.cs:16-19` | none |
| `AccountController`, `CategoryController`, `FundsController`, `PayeeController`, `RegisterTranscationController` | `BE\CHMS.API\Areas\Parish\AccountandPayroll\*.cs` | none |
| `SurveyController`, `AuditReportController` | `BE\CHMS.API\Areas\Parish\ChruchHealth\**` | none |

Route template for all: `api/[controller]/[action]` (`BE\CHMS.Framework\CHMSController.cs:19`); the action name is the `[ActionName(CHMSActionName....)]` constant, which equals the literal the frontend uses.

### 0.2 Scope ids come from the browser

Every page takes `parishId` / `userId` / `roleId` from the `login` redux slice or from the decrypted `localStorage` user object (`GetUserList`, `FE\constant\Common.jsx`) and sends them as query or body fields. No endpoint of the area derives the parish or the acting user from a token. Single-record reads and deletes by id (for example `BuildingManagement/GetRoomDetailsById?id=`, `BlogsAndForums/DeleteBlogDetails?id=`, `AlertMessage/DeleteProcessedAlert?messageID=`) take only the record id.

### 0.3 Error handling

Controllers and services catch every exception, write it with `ErrorLog().WriteLog` and return HTTP 200 with an empty `ResultArgs` (for example `BE\CHMS.Service\Services\AlertServices.cs:36-40`, `:120-124`). The client cannot tell a crash from "no data".

### 0.4 Files are written under the public web root

Blog images (`wwwroot/Attachments/BlogImages`, `BlogsAndForumsController.cs:70`), building images (`wwwroot/Attachments/BuildingImages/{id}`, `BuildingManagementController.cs:115-143`), room images (`wwwroot/Attachments/RoomsImages/{id}`, `:318-346`), asset images (`wwwroot/Attachments/AssetImages`, `:395-414`) are saved below `WebRootPath` and served by `app.UseStaticFiles()` (`Program.cs:137`) without any access check. Alert attachments go to the folder named by the settings `AppSettings:CHMSAPIAlertAttachPathURL` + `MessageCatalog.ParentAlertURLs.AlertsFilePath` (`AlertServices.cs:272`).

### 0.5 Menu, rights and the shared table component

- Menu rows (`Parish.ModuleFeatures`) of the area: parent 17 Communication (18 Connect Cards, 19 Alerts, 20 Newsletters, 21 Announcements, 91 Pastor Message, 99 E-Forms, 109 Blogs, 110 Forums), parent 25 Facility Management (26 to 29), top-level accounting rows 46 to 55 and 85 under the heading 45, parent 107 "Accounts & Payroll" (108 Budget), parent 67 Church Health (87, 88, 90), and the hand-over rows 22 Community Impact (Giving) `donation`, 23 Event `event`, 24 Volunteer `volunteer`.
- Rights (`Parish.ModuleRights`, AccessRight 1 Read/Write, 2 Read Only, 0 Deny): most features have about 200 role x parish rows; the accounting features 46 to 55 have only 6 rows each; 109 Blogs 114 rows, 110 Forums 142 rows, 108 Budget 201 rows of which 51 are Read Only.
- List pages read `UserAccessRight` from `useMenuDetails()` and only test `=== 2` (buttons disabled); add / edit pages never check; the server never checks. No route of the area is wrapped in `PrivateRoutes` (only `layout` and `dashboard` are, `AppRouting.jsx:38-46`).
- Every grid is the shared client-side table (whole list in one call, client paging / search / sort, Excel / PDF / print toolbar). No list endpoint of the area is paged, searched or sorted on the server.
- Every procedure of the area returns a status code as a result set (`SELECT 200 AS StatusCode`, `-99`, `203`, `-207`, `410`, `404`, `500`) that the service maps to `MessageCatalog.ErrorMessages.*`; some pages override the message with their own text ("Saved successfully", "Already exists", "Deleted successfully": facility maintenance, request form, survey).

### 0.6 Dead files in the scoped folders

`pages/chruchHealth/surveyquestion/TestForm.jsx` (no import, no route). All other files of the four page folders are reached by a route or imported by a routed page (`AlertTabs.jsx`, `About.jsx`, `AnnouncementDetails.jsx`, `AddNewsLetter.jsx`, `ConnectCardSetting.jsx`, `Sidebar.jsx`, `ManageCommentDialog.jsx`, `AddMaintainance.jsx`, `ViewFacilityDetailsPreview.jsx`, `product-box.jsx`, `AccountDetails.jsx`, `AddCategory.jsx`, `SurveyIndex.jsx`, `AddSurveyCategories.jsx`, `AddSurveyQuestions.jsx`). Thunks defined and never dispatched by a page: `GetNewsLetterDetailsByIdAsync`, `getFacilityByFacilityType`. Dead pages that are routed but functionally empty: see 3 (Settings modal), 7.7, 7.8.

---

## 1. Alerts (e-mail / SMS / voice broadcast)

Routes (all children of the layout route, no per-route `PrivateRoutes`): `alerts` (`pages/communication/alert/Home.jsx`), `add-alert` and `edit-alert/:Id` (`NewAlert.jsx`), `alert-list` (`AlertList.jsx`), `alert-status` (`AlertStatus.jsx`), `settings` (`Settings.jsx`), `alert-preference` (`Alert preference.jsx`). `AlertTabs.jsx` renders the five tabs About / Add Alert / Alert Status / Settings / Alert Preferences; `About.jsx` is the static text of the first tab.

### 1.1 Architecture of the alert system

The alert module is a port of an older school product ("OptionC Parent Alerts": the names `SIS`, `School`, `Parent Alert`, `HighGround` remain in the procedures). It does not send anything itself: it posts form-encoded requests to an external partner web service (host `www.myschoolcast.com`, `PartnerService.asmx`), one request per channel.

| Piece | Where | What it does |
|---|---|---|
| Message header | `Alerts.Messages` (24 columns) | AlertName varchar(50), OrgID (= ParishId), GroupID, LaunchDateTime, ProcessStatusID, Email/Voice/Text StatusID and TransactionID, AlertType (1 Priority, else Regular), Bcc, ReLaunchCount, ReLaunchDateTime, FailedAlertNotified, SubmittedToHighGround, IsDeleted |
| Channel content | `Alerts.EmailDetails` (TypeID 1: Subject varchar(100), HTMLMessage, ReplyToEmail), `Alerts.VoiceDetails` (TypeID 3: CallerID, VoiceRecordingID varchar(20)), `Alerts.TextDetails` (TypeID 5: TextMessage varchar(280)) | one row per channel that is switched on |
| Recipients | `Groups.Groups` / `Groups.GroupMembers` (a hidden group "Alerts MessageID #n" created by `Groups.group_createGroup`, type 2, from the `@Members` CSV) -> `Alerts.Families` (expanded user ids at send time) -> `Alerts.Targets` (one row per address / number) | see 1.6 |
| Attachments | `Alerts.Attachments` (OriginalFileName, UniqueFileName, ExternalAttachmentID, ProcessStatus 1 new / 2 picked / 3 uploaded, FileSize) | uploaded to the provider by `CHMS.AlertAttachment` |
| Provider calls | `Alerts.Transactions` (TypeID, StatusID, ConfirmID, XMLPost, XMLReturn, HTMLStatusID, HTMLMessage, SentDate, ReturnDate) | one per message and channel |
| Provider endpoints | `Alerts.Types` (6 rows: 1 EB, 2 ET, 3 VB, 4 VT, 5 MB, 6 MT; columns PostURL, ReportURL) | only 1 (e-mail), 3 (voice), 5 (text) are used |
| Per-parish settings | `Alerts.OrgInfo` (18 columns: PIN, EmailReplyTo, VoiceCallerID, TextCallerID, VoiceCallPhone, VoiceCallPhoneExt, TextAppend, TextAppendCount, EmailAppend, FailedAlertEmail, SenderName, ...) + `dbo.ParishDetails.ESTOffset` | row auto-created by `Alerts.GetDefaultPage` |
| Lookups | `Alerts.Statuses` (0 No Message, 1 Not Yet Processed, 2 Processing, 3 Complete, 4 Failed, 5 Failed (retrying), 6 Overlap Cleanup, 7 No Targets), `Alerts.ProcessStatuses` (-1 Deleted, 1 In Queue, 2 On Hold, 3 Completed, 4 Processing, 5 Failed) | |
| Opt-in | `dbo.UserEmails.ReceiveEMailAlerts`, `dbo.UserPhones.ReceiveTextAlerts`, `dbo.UserPhones.ReceiveVoiceAlerts` | read at send time by `Alerts.message_insertTargets` |
| Status cache | `Alerts.MessageStatuses` (raw provider status XML per request), `Alerts.AlertLog` (non-200 responses) | |

Row counts in the development copy: `Alerts.OrgInfo` 8, `Alerts.Types` 6, `Alerts.Statuses` 8, `Alerts.ProcessStatuses` 6; **every transactional table is empty** (`Messages`, `Transactions`, `Targets`, `Families`, `Attachments`, `EmailDetails`, `VoiceDetails`, `TextDetails`, `MessageStatuses`, `AlertLog` = 0 rows). No alert was ever saved in this copy.

Provider credentials (names only, values not reproduced):
- a partner license GUID hard-coded in `BE\CHMS.Service\Services\AlertServices.cs:189` (voice recording request), in the body of `Alerts.message_createXMLPost` (with a fixed `ClientID`), in `Alerts.message_getStatusCallDetails` and in `dbo.admin_processAttachments`;
- console job settings in `BE\CHMS.Alert\App.config`: `dbconnection`, `AttachmentExePath`, `RetryCount`, `SendMail`, `LoginURL`, `ContactUs`, `smtp_server`, `smtp_port`, `DisplayName`, `smtp_user`, `smtp_password`, `smtp_ssl`, `CCMailId`, `FailThisAlert`; `BE\CHMS.AlertAttachment\App.config`: `dbconnection`, `filepath`;
- API settings `AppSettings:AlertExePath`, `AppSettings:AlertAttachmentExePath`, `AppSettings:CHMSAPIAlertAttachPathURL`.

### 1.2 Sending flow

1. `AlertMessage/SaveAlertDetails` (multipart) -> `AlertServices.SaveAlertDetailsAsync` -> `AlertRepository.SaveAlertDetailsAsync` -> `Alerts.message_insertupdateMessage` (returns the MessageID).
   - "Send now" (`AlertSendMode == 1` and new message): the repository overwrites `LaunchDateTime` with the server clock, moved 1 or 2 minutes forward when the minute is a multiple of 5 (`AlertRepository.cs:188-205`).
   - Each uploaded file is written to the alert attachment folder, renamed `{MessageID}_{name}_{5 chars of a GUID}{ext}`, and registered with `Alerts.message_insertAttachment` (`AlertServices.cs:266-317`). No extension or size check.
   - If `AlertSendMode == 1 && ProcessStatusID == 1 && MessageID == 0`, the API **starts the console executables on the web server and waits for them**: first `AlertAttachmentExePath` when files exist, then `AlertExePath {MessageID}` (`BE\CHMS.Service\Services\AlertExeProcess.cs:15-28`, `Process.Start` + `WaitForExit` inside the HTTP request).
2. `CHMS.Alert.exe` (`BE\CHMS.Alert\Program.cs`), run with a MessageID or (scheduled task, no argument) for everything pending:
   - `Alerts.message_processAlerts [@AlertID]`: picks messages with `ProcessStatusID IN (1,4,5)` and a channel in status 1 or 5 (**no filter on `LaunchDateTime`** in the scheduled branch; the name `'Test - Alert in Queue'` is skipped), drops those whose attachments are not uploaded yet, sets ProcessStatusID 4, then **in a WHILE loop** per message: `Alerts.message_insertFamilies` (group -> users, inactive / deleted removed), `Alerts.message_createTransaction` per channel (-> `message_insertTargets`, `message_createXMLPost`). Returns the transactions (`URL`, `XMLPost`) ordered by AlertType, and a second set of attachments.
   - For each row the program POSTs `XMLPost` to `URL`, then calls `Alerts.message_processAlertReturn @TransactionID, @HTMLStatus, @HTMLMessage, @XML`: HTTP 200 and a positive confirmation id -> status 3 Complete; time-out (-99999) or provider code -109 (invalid target list) -> 5 retry; else 4 Failed. After 11 relaunches the message is put On Hold (2). `Alerts.message_updateProcessStatusID` closes the message (3 Completed, or 5 when a channel is retrying).
   - An alert whose name contains "Test - Failed Alert" is never posted (test hook left in production code, `Program.cs:82`).
   - `Alerts.message_getFailedAlerts`: mails the creator (`dbo.UserEmails`, EmailType 2) through `MailService.SendMail` (SMTP settings above) when an alert is still unprocessed up to 30 minutes after launch. **The procedure is hard-coded to `OrgID = 154`**, so no other parish is ever notified.
   - If attachments are pending it starts `AttachmentExePath`.
3. `CHMS.AlertAttachment.exe` (`BE\CHMS.AlertAttachment\Program.cs`): `dbo.admin_processAttachments` (attachments with `ExternalAttachmentID IS NULL` and `ProcessStatus = 1`) -> reads the file from `filepath`, calls the provider SOAP method `PartnerService.UploadAttachment`, writes the provider id back with `dbo.admin_processAttachmentReturn` (ProcessStatus 3). One retry after 3 seconds through a `goto`.
4. `CHMS.MailService\SMPTService.cs`: the shared SMTP sender of the API (`SendMail(subject, body, to, cc, attachments, bcc)`): reads `SMTPMailConfig` (`SendMailFlag`, `DisplayName`, `MUserName`, `MPassword`, `SMTPServer`, `SMTPPort`, `IsSSLEnabled`, `LoginURL`, `ContactUsMailId`) and `AppSettings:CHMSBaseURL` / `CHMSAPIBaseURL` (logo images) through `ConfigSettingsService`; wraps the body in a fixed HTML template; sends nothing when `SendMailFlag <> "1"`; **sleeps 10 seconds after every send** (`SMPTService.cs`, `Thread.Sleep(10000)`) and retries once with `goto`. In this area it is called only by the facility request approval (`BuildingManagementService.cs:717`). The `CHMS.Alert` job has its own copy (`CHMS.Alert.Helper.MailService`) configured by the App.config keys above.

### 1.3 Recipient resolution (`Alerts.message_insertTargets`)

- E-mail (type 1): `dbo.UserEmails` of every user of the group where `UserDetails.ParishId = message OrgID`, `ReceiveEmailAlerts = 1` and the address is not the placeholder `noemail@email.com`; plus the message `Bcc` list; **plus one hard-coded developer e-mail address that is appended to every e-mail alert as BCC** (and then removed from `Alerts.Targets` so it does not show on the status page).
- Voice (type 3): `dbo.UserPhones` with `ReceiveVoiceAlerts = 1`, numbers not starting with `555`.
- Text (type 5): `dbo.UserPhones` with `ReceiveTextAlerts = 1`, numbers not starting with `555`.
- E-mail format check `LIKE '%_@_%.__%'`; phones reduced to digits. The list is sent as `First|Last|target;` (literal words "First" and "Last", no personalisation), base64 + URL-encoded by scalar functions (`Alerts.EncodeBase64`, `Alerts.URLEncode`).
- SMS text is cut to `280 - OrgInfo.TextAppendCount` and `OrgInfo.TextAppend` is appended; e-mail body is wrapped by `Alerts.EmailBegin()` / `Alerts.EmailEnd(@OrgID)` (appends `OrgInfo.EmailAppend`). Sender name sent to the provider is the constant `CHMS Alerts`; the stored `FromEmail` is a constant no-reply address; `OrgInfo.SenderName` is saved by the settings page but never used when posting.

### 1.4 Pages

#### 1.4.1 About / home: `alerts` (`Home.jsx`, `About.jsx`)
- Calls `AlertMessage/About` (GET `OrgId`, `UserId`) -> `Alerts.GetDefaultPage`: **inserts the `Alerts.OrgInfo` row of the parish when missing** (caller id = digits of `ParishDetails.Mobile`) - a write inside a GET - and returns `IsEnabled = 1`, `PIN`, `IsPASAccess = 1` (both constants).
- Static explanatory text.

#### 1.4.2 Add / edit alert: `add-alert`, `edit-alert/:Id` (`NewAlert.jsx`, 955 lines)
- Fields (`NewAlert.jsx:135-165`, labels `:441-947`): Basic Information: Alert Name (required, 50), Status (required; In Queue / On Hold, from `ProcessStatuses`), Launch Date and Launch Time (shown when "Schedule" is chosen), Message Types (checkboxes Email / Voice / Text; at least one is required through `target`), Alert Type (radio Regular / Priority). Email Details (when Email is checked): Subject (required, 100), Reply To Email (required, e-mail format "Invalid email", 50), Messages (rich text, required), Attachments (multiple files, text "The combined file size limit is 8 Mb." - checked nowhere). Voice Details: Phone To Call (required when Voice; the provider calls it), button that calls `AlertMessage/VoiceRecording`, Voice Recording ID (required when Voice, 100). Text Details: Text Message (required when Text, 150 in the page; 280 minus the parish append in SQL). Target Details: Show (filter of the pick list), BCC (comma list, 100), Targets (required; the pick list of groups / families / members produced by `Groups.group_getPickListDetailsV2`, sent as the `Members` CSV of user ids). Required message everywhere: "This field is required".
- Buttons: Save (`AlertSendMode = 2`: save without sending, or when the status is On Hold), "Schedule to Send Alert" dialog (Launch Date / Launch Time, then `AlertMessage/GetDateandTime` to confirm the server time, then save with `AlertSendMode = 2`), Send Now (`AlertSendMode = 1`), Cancel -> `/alert-list`. A banner is shown when `previousProcessStatusID == 1` (the alert was moved On Hold by opening it).
- API: `AlertMessage/GetNewAlert` (POST `{OrgID, MessageID}`) -> `dbo.Alerts_message_getMessage`, returns one XML document (`FOR XML PATH('MessageDetailPage')`) that the controller deserialises: parish caller ids, `TextAppend`, `TextCharacterCount = 140 - TextAppendCount`, the pick list XML from `Groups.group_getPickListDetailsV2`, and the message (default launch time = parish time + 2 minutes rounded to 5). **Opening an "In Queue" alert for edit sets it On Hold** (`ProcessStatusID 1 -> 2`, an UPDATE inside a read). A MessageID of another parish silently becomes "new message". Editable only while `ProcessStatusID IN (1,2,4)` (`Alerts.IsMessageEditable`).
- `AlertMessage/GetDateandTime` (POST): same procedure, returns only `LaunchDateTime`.
- `AlertMessage/VoiceRecording` (GET `MobileNumber`) -> `AlertServices.GetVoiceRecordingId`: POSTs the phone number to the provider method `RecordSound` (the provider calls that phone and records the voice message) and returns the recording id.
- `AlertMessage/SaveAlertDetails` (POST multipart `SaveAlertParams`: UserID, ParishId, MessageID, AlertName, ProcessStatusID, EmailStatusID, VoiceStatusID, TextStatusID, LaunchDateTime, EmailSubject, EmailReplyTo, EmailMessage, VoiceRecordingID, SMSText, Members, AlertType, Bcc, DeletedAttachments, AlertSendMode, files[]).
- `Alerts.message_insertupdateMessage`: one transaction; on update the three detail rows are deleted and re-inserted and the group is rewritten (`Groups.group_updateGroup`); attachments listed in `@DeletedAttachments` are deleted (rows only, the files stay on disk).

#### 1.4.3 Alert list: `alert-list` (`AlertList.jsx`)
- Grid columns: actions (edit -> `/edit-alert/{messageID}`, delete), Alert ID, Sent Status, Alert Name, Alert Type, Launch Date, Email, Voice, Text (the three channel cells open the status page for that channel).
- `AlertMessage/GetJobList` (GET `OrgID`) -> `dbo.message_getJobListing`: XML list of all non-deleted messages of the parish with `ProcessStatusID > 0`, newest launch first, no paging. Status text is computed in SQL: a message still In Queue / Processing one day after launch is shown as "Failed".
- `AlertMessage/DeleteProcessedAlert` (DELETE `messageID`) -> `Alerts.message_DeleteMessage` -> `Alerts.admin_deleteMessage`: **hard delete** of the message and all its child rows in a transaction; the parish is read from the message itself, so any id can be deleted by anyone.

#### 1.4.4 Alert status: `alert-status` (`AlertStatus.jsx`)
- Grid: Name, Target, Status, Date and Time Sent.
- `AlertMessage/AlertMessageStatus` (GET `OrgId`, `MessageId`, `Type`) -> `Alerts.message_getStatusCallDetails` (builds the provider report request) -> the API POSTs it to the provider `ReportURL` (`AlertServices.cs:98`) -> `Alerts.message_getTransactionStatuses` stores the raw XML in `Alerts.MessageStatuses`, shreds it (per e-mail: status, Opened, Spam Reported, Unsubscribed; per call: response code, answered by; per SMS: reason) and joins it to `Alerts.Targets`.

#### 1.4.5 Settings: `settings` (`Settings.jsx`)
- Fields: Reply-To Email (required, max 50), Phone Caller ID (max 10), Phone To Call For Recording Voice Message (max 25), Timezone (select), Failed Alerts Notified To (Email), Alert Name / sender name (required, max 50). Validation text "This field is required".
- `AlertMessage/GetSettingDetails` (GET `OrgId`) -> `dbo.Alerts_settings_getSettings`; `AlertMessage/SaveSettings` (POST JSON) -> `Alerts.Alerts_settings_updateSettings`: updates `Alerts.OrgInfo` and **`dbo.ParishDetails.ESTOffset`** (the parish time zone, shared with other areas). The service splits a voice phone longer than 10 digits into phone + extension (`AlertServices.cs:153-157`).

#### 1.4.6 Alert preferences: `alert-preference` (`Alert preference.jsx`)
- Read-only table of every active family of the parish with its members and, per member, each phone (`ReceiveVoice`, `ReceiveText`) and e-mail (`ReceiveEmail`).
- `AlertMessage/AlertPreferences` (GET `OrgId`) -> `Alerts.report_getFamilyInfoV2` (nested `FOR XML`, whole parish in one call, no paging). The family-level flags are constants (1, 1, 1). **The page cannot change a preference**; the flags are written by the member / staff save procedures (`dbo.UpdateUserEmail`, `dbo.UpdateUserPhones`, other areas).

### 1.5 Defects and security holes (alerts)
- Anonymous controller (`AlertMessageController.cs:20`): anyone can create and launch an alert to a whole parish, read every family's phones and e-mails (`AlertPreferences`), trigger a provider phone call to any number (`VoiceRecording`), and delete any alert.
- Provider license hard-coded in C# (`AlertServices.cs:189`) and in four procedure bodies.
- `Process.Start` + `WaitForExit` of two executables inside the web request (`AlertExeProcess.cs:18-28`).
- Hard-coded developer BCC on every e-mail alert (`Alerts.message_insertTargets`); hard-coded `OrgID = 154` in `Alerts.message_getFailedAlerts`.
- Scheduled branch of `Alerts.message_processAlerts` has no launch-time condition; whether the provider or the task schedule delays the send was not determined (the launch time is not part of the posted request built by `Alerts.message_createXMLPost`).
- Writes inside reads: `Alerts.GetDefaultPage` (insert), `dbo.Alerts_message_getMessage` (status change).
- `dbo.Alerts_message_getMessage` reads the time zone from `dbo.Organizations` in edit mode and from `dbo.ParishDetails` in new mode (inconsistent source).
- Duplicate objects: the API calls `dbo.Alerts_message_getMessage`, `dbo.message_getJobListing`, `dbo.Alerts_settings_getSettings` while equivalents exist in the `Alerts` schema; many `_TEST`, `BK`, `_SAVE` copies.
- All procedures run `READ UNCOMMITTED`.

---

## 2. Announcements, Pastor Message, Newsletter

All three are served by `AnnouncementController` (`BE\CHMS.API\Areas\Administration\AnnouncementController.cs`, anonymous) -> `AnnouncementServie` -> `AnnouncementRepository` (Dapper, stored procedures only). The same controller also serves the Diocese Portal (announcements with `DioceseId`, bishop message).

### 2.1 Announcements: `announcement`, `add-announcement`, `edit-announcement/:announcementId`

- Components: `pages/communication/Announcements/index.jsx` (list), `AddAnnouncement.jsx` (add / edit), `AnnouncementDetails.jsx` (view dialog). Menu FeatureID **21** "Announcements" (parent 17 Communication).
- Rights: list reads `UserAccessRight` (`index.jsx:39`); value 2 disables Add / Edit / Delete; the "Previous Announcements" filter is shown only when `UserAccessRight == 1` (`index.jsx:230`). **Edit and Delete are also disabled when `isAuthor == 0`** (`index.jsx:139`): only the creator can change an announcement, even the pastor cannot. The add / edit page checks nothing.
- Purpose: a parish posts an announcement to chosen audiences for a date range; the list also shows the announcements of the diocese that are addressed to the parish level.
- Fields (`AddAnnouncement.jsx:107-125`):

  | Field | Control | Required | Limit | Source |
  |---|---|---|---|---|
  | Post To | multi-select | yes | saved as CSV in `PostTo` varchar(255) | `Announcement/GetAnnouncementSupportDataAsync` |
  | Announcement Title | text | yes | 200 (column 300) | |
  | Date From | date | yes | | |
  | Date To | date | no | must be >= Date From: "Date To must be greater than or equal to Date From" | |
  | Announcement | rich text editor | yes | varchar(max) | |

  Required message: "This field is required".
- Grid: actions (Edit, Delete, View), Post To (`postFor`), Announcement Title, Date From, Date To. Client-side paging / search / export (shared table). Filter: checkbox "Previous Announcements" + Date Range.
- API:

  | Endpoint | Verb | Request | Procedure |
  |---|---|---|---|
  | `Announcement/GetAnnouncementDetailsAsync` | POST | `dioceseId 0, parishId, fromDate, toDate, roleId, userId, createdBy` | `Diocese.GetAnnouncementDetails` |
  | `Announcement/GetAnnouncementDetailsByIdAsync` | GET | `AnnouncementId, DioceseId, ParishId` | same procedure, by-id branch |
  | `Announcement/SaveAnnouncementDetailsAsync` | POST JSON | `AnnouncementId, AnnouncementTitle, Announcement, DateFrom, DateTo, DioceseId 0, ParishId, CreatedBy, PostTo` | `Diocese.SaveAnnouncementDetails` |
  | `Announcement/DeleteAnnouncementAsync` | DELETE | `AnnouncementId, DioceseId, ParishId` | `Diocese.DeleteAnnouncementDetails` |
  | `Announcement/GetAnnouncementSupportDataAsync` | GET | `DioceseId, ParishId` | `Parish.GetAnnouncementSupportData` |

- Messages: 200 -> `SaveSuccess`, -99 -> `Exist` (duplicate title), else `SaveFailed`; delete 200 -> `DeleteSuccess`.
- Database:
  - Tables `Diocese.Announcements` (39 rows; parish rows have `DioceseId = 0, ParishId = n`; `PostTo` CSV; soft delete `IsDelete`) and `dbo.AnnouncementsXref` (58 rows: `AnnouncementId`, `PostTo` int; no FK). The CSV and the xref are both written (duplicate storage).
  - **Audience codes** (`PostTo`): a `dbo.Roles.RoleId`, or -1 All, -2 Diocese, -3 Parish, -4 Family Head, -5 Diocese Ministries Head, -6 (Parish) Ministries Head. For a parish, `Parish.GetAnnouncementSupportData` offers the roles with `TypeId IN (0,2)`, `ParishId IN (0,@ParishId)`, not 1 / 6 / 11 / 12, not deleted, plus All, Family Head, Ministries Head.
  - **Visibility rule** (`Diocese.GetAnnouncementDetails`, parish branch): four UNION ALL sets - (a) the parish's own announcements when the caller's role is 6 (Pastor) or 1 (Admin), or the caller is the author, or the audience is All or the caller's role; (b) the diocese's announcements (diocese found through `ParishDetails.DioceseId`): pastors / admins see all except audience -5, others see All, Parish or their role; (c) audience -6 when `dbo.IsUserPresident(@UserId, @RoleId, 0, @ParishId) > 0` (head of a ministry); (d) audience -4 when the user is a `Parish.Families.Familyhead`.
  - **Expiry rule**: without a date range, an announcement is shown while `DateTo >= today` or `DateTo` is empty (there is no check that `DateFrom <= today`: future announcements are visible immediately). With a range ("Previous Announcements"), both `DateFrom` and `DateTo` (today when empty) must lie inside the range.
  - Sort `DateFrom ASC` on a `varchar` formatted `MM/dd/yyyy` (string sort, wrong across years). `DISTINCT`, correlated `FOR XML` for the audience names, scalar function per row, `READ UNCOMMITTED`. No paging.
- Defects:
  - `Diocese.SaveAnnouncementDetails` update branch: the duplicate-title predicate compares `CASE WHEN @ParishId = 0 THEN DioceseId ELSE ParishId END` with `CASE WHEN ParishId = @ParishId THEN @DioceseId ELSE 0 END`, which is not a scope test; after a successful update the procedure returns **two** result sets (200 then -99, the API reads the first); the update overwrites `CreatedBy` with the editor (authorship moves to the last editor).
  - `Diocese.DeleteAnnouncementDetails` also returns 200 then -99; its existence test uses only `DioceseId = @DioceseId` (0 for a parish).
  - `roleId` and `userId` used by the visibility rule come from the request body: any caller can ask as role 6.
  - No transaction around header + xref writes.

### 2.2 Pastor Message: `pastor-message`

- Component `pages/communication/PastorMessage/index.jsx`. Menu FeatureID **91** "Pastor Message". `UserAccessRight === 2` hides / disables Save (`index.jsx:108`).
- Purpose: one rich-text "Message from the Pastor" per parish, shown on the dashboard (`pastor-message-view`, component `pages/dashboard/partials/dashViews/PastorMessageView`, another area).
- Field: Message (rich text, required "This field is required").
- API: `Announcement/GetPastorMessageDetailsAsync` (GET `parishId`) -> `Parish.GetPastorMessageDetails` (`TOP 1 ... ORDER BY ModifiedDate DESC`); `Announcement/SavePastorMessageDetailsAsync` (POST `{messageId, message, parishId, createdBy}`, DTO `BishopMessageDTO`) -> `Parish.SavePastorMessageDetails`: update when `MessageId > 0` and it belongs to the parish, else insert unless the same text already exists for the parish (-99 `Exist`).
- Table `Parish.PastorMessages` (1 row; `MessageId` **smallint**, `Message` varchar(max), `ParishId`, `IsDelete` never used, CreatedBy, dates). No history is kept by the page (it always updates the latest row).
- Not found in the legacy app: no image or file for the pastor message.

### 2.3 Newsletter: `newsletter`

- Components `pages/communication/NewsLetter/index.jsx` (list + filter + viewer), `AddNewsLetter.jsx` (modal). Menu FeatureID **20** "Newsletters". `UserAccessRight === 2` disables Add and Delete.
- Fields (modal): Newsletter Name (required, max 200), Date From (required), Date To (optional, >= Date From, same message as announcements), Upload File (required; accepted `application/pdf`, `image/jpeg`, `image/png`; only the browser checks the type). Title is "Edit Newsletter" when `newsLetterId > 0`, but **there is no edit**: the procedure only inserts.
- Grid: actions (Delete, View), Newsletter Name, Date From, Date To; export names "Newsletters". Filter: Date Range (required to search; "Both dates must be valid"). View opens `IFrameModal` on the public URL `/Attachments/Newsletter/{newsLetter}` (`index.jsx:242`).
- API: `Announcement/GetNewsLetterDetailsAsync` (GET `ParishId, DateFrom, DateTo`), `Announcement/SaveNewsLetterDetailsAsync` (POST multipart `NewsLetterDTO`), `Announcement/DeleteNewsLetterDetailsAsync` (DELETE `NewsLetterId, ParishId`). `Announcement/GetNewsLetterDetailsByIdAsync` exists and is **not called** by the parish app (thunk defined in `newsLetterAction.js:21`, no page dispatches it).
- Backend: the repository (not the service) saves the file: `AnnouncementRepository.UploadImage` (`BE\CHMS.Repository\Repository\AnnouncementRepository.cs:292-314`) writes to `wwwroot/Attachments/Newsletter/{name}_{MM_dd_yyyy_hh_mm_ss}{ext}` - public folder, no extension / size check on the server, the original file name is used in the path.
- Database: `Parish.GetNewsLetterDetails` (list by parish where DateFrom or DateTo falls in the range; **non-SARGable** `CAST(FORMAT(CONVERT(...)))` on both columns; the by-id parameter `@NewsLetterId` is ignored), `Parish.SaveNewsLetterDetails` (insert only; duplicate name in the parish -> -99; `@NewsLetterId` ignored), `Parish.DeleteNewsLetterDetails` (soft delete; returns 200 then -99). Table `Parish.NewsLetter` (10 rows: NewsLetter = stored file name, FileName = original name, FileType, ParishId, NewsletterName varchar(200), DateFrom, DateTo, IsDeleted). The file is not removed on delete.
- No e-mail is sent: the newsletter is only a file list (it is not mailed to members).
## 3. Connect cards

Routes `connect-cards` (`pages/communication/connectCards/ViewConnectCards.jsx`), `add-connect-card` and `add-connect-card/:id` (`AddConnectCard.jsx`), `view-connect-card/:connectCardId` (`ViewDetailedConnectCard.jsx`). Menu FeatureID **18** "Connect Cards". `ConnectCardSetting.jsx` is a modal opened from the list.

**What a connect card is in the legacy app:** not a public form. It is a tile (background image + content / link / gallery) that the parish publishes to chosen roles for a date range. No public (unauthenticated) page renders or submits a connect card in the parish app; "Form Card", "Event Card", "Giving Card" and "Attendance Card" exist only as **deleted** rows of `Parish.ConnectCardType`.

- Card types (`Parish.ConnectCardType`, 8 rows): 1 Page Card, 2 Link Card, 6 Quote Card, 8 Gallery Card are active; 3 Event Card, 4 Form Card, 5 Giving Card, 7 Attendance Card have `Isdeleted = 1`.
- Rights: `UserAccessRight === 2` hides Add (`ViewConnectCards.jsx:287`); Edit and Delete are disabled unless `isAuthor` (`:248`, `:256`).
- List: card tiles (not a grid): background image, name, View / Edit / Delete; a Link Card opens its link in a new tab. Filter: Type (required, "All" = -1), Card Name (max 50, `LIKE '%x%'`).
- Fields (`AddConnectCard.jsx:182-240`):

  | Field | Control | Required | Limit / rule |
  |---|---|---|---|
  | Background Image | image upload | yes, except type 6 (Quote) | |
  | Card Type | select | yes | active types |
  | Card Name | text | yes | 150; unique per parish (-99 `Exist`) |
  | Show To | multi-select of roles | yes (custom test) | `GetConnectCardSupportData` 3rd set |
  | Date From / Date To | dates | both required; Date To >= Date From | stored as **varchar** |
  | Event Name | select | when type 3 | list is a constant empty row (`SELECT 1, ''`) |
  | Link | text | when type 2; must be a URL: "Please enter valid URL.(http://www.example.com/index.html" | 250 |
  | Content | rich text | all types except 2 and 8 | |
  | Footer | text | when type 6 | 50 |
  | Media | multiple images (png, jpeg) | gallery (type 8) | |

- API (all anonymous): `ConnectCard/GetConnectCardSupportDataAsync` (GET `ParishId`), `GetConnectCardDetailsAsync` (GET `ParishId, userId, RoleId`), `GetConnectCardDetailsbyIdAsync` (GET `ConnectCardId, ParishId`), `SaveConnectCardAsync` (POST multipart), `DeleteConnectCardAsync` (DELETE `ConnectCardId, LoginUserId`), `FilterConnectCardDetilsAsync` (POST), `DeleteGalleryImageById` (DELETE `ImageId, FileName`). `SaveConnectCardSettingsAsync` and `GetConnectCardSettingsAsync` exist in the controller and are **not called**: the Settings modal (`ConnectCardSetting.jsx`, one "Card Name" field) dispatches nothing - a stub; `Parish.ConnectCardSetting` has 0 rows.
- Backend: `ConnectCardRepository` saves the files itself: background image to `wwwroot/Attachments/ConnectCardB...` and gallery images to `wwwroot/Attachments/ConnectCardGalleryImage` (`BE\CHMS.Repository\Repository\ConnectCardRepository.cs:308-321`); `DeleteGalleryImageById` deletes the row and then the file whose name comes from the query string (`:198-210`) - **path built from client input**.
- Database:
  - `Parish.GetConnectCardDetails` (list or by id; by id returns the card and its gallery images), `Parish.FilterConnectCardDetails`, `Parish.SaveConnectCardDetails`, `Parish.SaveGalleryCardImage`, `Parish.DeleteConnectCardDetails` (soft delete, any parish), `Parish.DeleteGalleryImageById` (hard delete), `Parish.GetConnectCardSupportData`.
  - Tables: `Parish.ConnectCardDetails` (39 rows; almost every column `varchar(max)`, dates as varchar, `IsShow` = CSV of role ids), `Parish.ConnectCardShowXREF` (41; card x role), `Parish.ConnectCardXref` (90; gallery images), `Parish.ConnectCardType` (8), `Parish.ConnectCardSetting` (0).
- Defects:
  - **The "Show To" audience is stored but never applied**: `@RoleId` is accepted by `GetConnectCardDetails` and `FilterConnectCardDetails` and not used in any predicate; every caller sees every card of the parish. Date From / Date To are not applied either.
  - `Parish.GetConnectCardSupportData` hard-codes `ParishId = 2` in the role list and never uses `@OrgId`.
  - `StroredProc.ConnectCard.GetConnectCardDetailsResult` points to `[Parish].[GetMassScheduleDetailsResult]` (copy-paste, unused).
  - WHILE loop with `system_PopString` to split the role CSV; no transaction around card + xref + gallery writes.
  - After a successful save of some card types the page navigates to `/formcard`, a route that does not exist (`AddConnectCard.jsx:268`) - see section 5.

## 4. Blogs and forums

Routes `view-blog-details` (`BlogDetails.jsx`), `show-blog-details/:blogId` (`ShowBlogDetails.jsx`), `add-blog-details[/:blogId]` (`AddBlogDetails.jsx`), `view-forum-details` (`ForumDetails.jsx`), `show-forum-details/:forumId` (`ShowForumDetails.jsx`), `add-forum-details[/:forumId]` (`AddForumDetails.jsx`); shared `Sidebar.jsx` (categories, tags, recent three) and `partials/ManageCommentDialog.jsx`. Menu FeatureID **109** "Blogs" and **110** "Forums".

- Blog fields: Upload Image, Blog Date (required), Blog Title (required, 100, unique per parish -> 203 Exists), Blog Content (required, 5000), Blog Media Link (URL, 100), Tags (multi), Blog Category (required), Active Status (1 Active, 2 Inactive).
- Forum fields: the same without the image: Forum Date, Forum Title (100), Forum Content (5000), Forum Media Link, Tags, Forum Category (required), Active Status.
- List page: cards with title, date, Like / Dislike / Comment / Share buttons and counts; sidebar filters by category and tag. Detail page: content, comments (newest first) with Edit / Delete for the comment's author or role 1 (`ShowBlogDetails.jsx:224`); the "Report" button is commented out (`:250`).
- Comment dialog: Comment (required, 500).
- API (`BlogsAndForumsController`, anonymous):

  | Endpoint | Verb | Procedure / action |
  |---|---|---|
  | `BlogsAndForums/GetBlogDetailsAsync` | POST | `dbo.ManageBlogDetails` @ActionId 1 (list or by id: blogs, top 3 recent, comments, tags) |
  | `BlogsAndForums/SaveBlogDetails` | POST multipart | image to `wwwroot/Attachments/BlogImages` in the controller (`BlogsAndForumsController.cs:60-100`), then @ActionId 2 |
  | `BlogsAndForums/DeleteBlogDetails` | DELETE `id` | @ActionId 3 (soft delete, no parish check) |
  | `BlogsAndForums/GetForumDetailsAsync`, `SaveForumDetails`, `DeleteForumDetails` | POST / POST multipart / DELETE | `dbo.ManageForumDetails` 1 / 2 / 3 |
  | `BlogsAndForums/GetDefaultDetailsById` | GET `ParishId, ActionId, IsFrom` | action 4 (categories, tags) or 5 (sidebar counts) of the blog (`IsFrom == 1`) or forum procedure; **the action id is chosen by the client** |
  | `BlogsAndForums/GetCommentDetailsAsync` | GET `CommentId, ParishId` | `dbo.ManageBlogsAndForumsCommentDetails` 1 |
  | `BlogsAndForums/SaveCommentDetails` | POST | action 2 (insert or update) |
  | `BlogsAndForums/DeleteCommentDetails` | DELETE `id` | action 3 (soft delete) |
  | `BlogsAndForums/BlogsAndForumsLikeDislikeDetails` | POST | `dbo.ManageBlogsAndForumsLikeDetails` 2 (upsert; `IsLiked` 1 like, 2 dislike) |

- Tables: `dbo.BlogDetails` (12 rows), `dbo.ForumDetails` (8), `dbo.BlogsAndForumsCategoryDetails` (9), `dbo.BlogsAndForumsTagDetails` (5) - all four **heaps without a primary key**; `Parish.BlogsAndForumsCommentDetails` (29, no PK), `Parish.BlogsAndForumsLikeDetails` (17), `Parish.BlogsAndTagDetailsRef` (11). Tags are stored twice (CSV `Tags` + ref table).
- **Moderation: none.** There is no approval step; a comment is active as soon as it is inserted; `IsReported` exists in the table and DTO but no page sets it; nothing in the app maintains categories or tags (no page, no endpoint writes `BlogsAndForumsCategoryDetails` / `BlogsAndForumsTagDetails`: the rows were inserted by hand). The `IsActive` 1 / 2 status of a blog or forum is shown but the list procedure does not filter on it.
- Defects: the sidebar "(All)" counts are computed over **all parishes** (no `WHERE` in the first branch of action 5); the tag set of a forum joins `baftdr.BlogId = fd.ForumId` (wrong column); the like upsert with `@BlogId = 0 AND @ForumId = 0` would update every like of the user; every predicate is wrapped in `CASE WHEN ... THEN 1 ELSE 0 END = 1` (non-SARGable); `COUNT(*)` with `GROUP BY` on every column including `varchar(max)` content; WHILE loops for tags; no transaction; the image path uses the client file name.

## 5. E-Forms and EcoSystem hand-over routes

- **Feature 99 "E-Forms", route `formcard`:** the menu row exists (`Parish.ModuleFeatures` 99, parent 17, rights rows for about 200 role x parish pairs) but **no route `formcard` is declared** in `AppRouting.jsx`; the URL falls to the catch-all `<Route path="*" element={<NoAccess />}>`. The only reference in the source is `navigate("/formcard")` in `AddConnectCard.jsx:268`. Dead in the parish app; whether the menu component redirects feature 99 to the external eForms site was not determined in this area (menu rendering belongs to the shell area).
- **Routes `event`, `donation`, `eforms`, `volunteer`** all render `pages/auth/EcoSystemAutoLogin.jsx` (auth area): the parish app holds no page for them, it hands the signed-in user over to the EcoSystem (EDV: Event / Donor / Volunteer) or eForms site. Menu rows: 22 "Community Impact (Giving)" `donation`, 23 "Event" `event`, 24 "Volunteer" `volunteer`; `eforms` has no menu row of its own. The hand-over mechanism (token, target URL) is documented by the authentication area.
- `BE\CHMS.eForms` is a separate project of the solution (not analysed here).
## 6. Facility Management

One controller, `BuildingManagementController` (27 actions, anonymous) -> `BuildingManagementService` -> `BuildingManagementRepository`. Procedures are "Manage" procedures selected by `@ActionId`, with the action id hard-coded as a literal in the repository.

Menu: parent 25 "Facility Management"; **26** Buildings and Rooms (`buildings-and-rooms`), **27** Assets (`view-asset-details`), **28** Request Form (`view-request-form`), **29** Maintenance (`view-maintainance`). List pages read `UserAccessRight` (2 = buttons disabled); add / edit pages check nothing.

### 6.1 Buildings and rooms: `buildings-and-rooms`, `add-building-details[/:id]`, `add-room-details[/:roomId]`

- Components `buildingsAndRooms/ViewBuildingsAndRoom.jsx` (two tabs, `?activeTab=`), `AddBuildingDetails.jsx`, `AddRoomDetails.jsx`.
- Building fields: Building Name (unique per parish; on update unique on name + location -> 203 `Exist`), Description (500), Location, Available For Booking?, Maintenance Required?, Maintenance Frequency, Maintainance Date (planned), Actual Maintainance Date, Maintainance cost, image upload.
- Room fields: Room ID (`RoomNumber` varchar(10), unique within the building -> 203), Room Name, Description, Room Type, Can be a Meeting Hall?, Amenities, Building, Floor, Default Occupancy, Maximum Occupancy, Maximum Adults, Maximum Children, Maximum Beds Available, Available For Booking?, Chargeable?, Charges Per Day (`DECIMAL(5,2)`: maximum 999.99), Maintenance Required?, Maintenance Frequency, House-keeping Required?, image upload. The edit page also shows the room's maintenance report.
- API: `BuildingManagement/GetBuildingDetails` (GET `ParishId`) -> `Parish.GetBuildingDetails`; `GetRoomDetails` (GET `ParishId`) -> `Parish.GetRoomDetails` (computes `IsReferred` from open requests); `SaveBuildingDetails` (POST multipart) -> `Parish.ManageBuildingDetails` @ActionId 1 (returns the new id as "StatusCode"), then the controller deletes and rewrites the image folder `wwwroot/Attachments/BuildingImages/{id}` (`BuildingManagementController.cs:115-143`); `GetBuildingDetailsById` (action 2); `DeleteBuildingDetails` (action 3: soft delete of the building **and all its rooms**, `IsAvailable = 2`); `SaveRoomDetails` (POST multipart) -> first `Parish.ManageRoomDetails` action 6 (is the building available) then action 1; images under `wwwroot/Attachments/RoomsImages/{id}`; `GetRoomDetailsById` (action 2, with maintenance rows), `GetDefaultRoomDetailsById` (action 4: buildings of the parish), `DeleteRoomDetails` (action 3).
- Tables: `Parish.BuildingDetails` (16 rows, PK), `Parish.RoomDetails` (32 rows, 31 columns, **no PK**).
- Defects: `ManageRoomDetails` / `ManageAssetDetails` read maintenance rows with the three-part name `[optionccom_chms].[Parish].[FacilityMaintenanceDetails]` filtered only by `FacilityId` (no facility type: a room shows the maintenance of the asset with the same id); the `IsReferred` test `(IsApproved <> 2 OR IsApproved <> 3)` is always true; delete does not check open bookings on the server.

### 6.2 Assets: `view-asset-details`, `add-asset-details[/:assetId]`

- Components `assetDetails/ViewAssetDetails.jsx`, `AddAssetDetails.jsx` (762 lines).
- Fields: Basic Details (Asset ID = `AssetNumber` varchar(10), unique per parish -> -98; Asset Name, unique per parish -> 203; Description; Asset Type; Chargeable?; Charges Per Day; Location; Asset Manager (users of the parish with role 1); Maintenance Team (users with role 10)), Asset Status (Available For Booking?; Asset Insurance date; Warranty Details; Software License), Maintenance Status (Maintenance Required?; Maintenance Frequency; Asset Repair Status; Upgrade Status; Replacement Parts; Maintenance Schedule Date), Financial Data (Asset Procurement; Asset Cost; Purchase Date; Disposal Cost; Operating Expenses; Revenue Generated), Depreciation Tracking (Depreciation Type; Effective Lifetime; Cost To Replace), image, Maintenance Report (read-only).
- API: `GetAssetDetails` (GET `ParishId`) -> `Parish.GetAssetDetails`; `SaveAssetDetails` (POST multipart; image to `wwwroot/Attachments/AssetImages`, `BuildingManagementController.cs:395-414`) -> `Parish.ManageAssetDetails` 1; `GetAssetDetailsById` (2), `GetDefaultAssetDetailsById` (4), `DeleteAssetDetails` (3, soft).
- Table `Parish.AssetDetails` (43 rows, 36 columns, **no PK**; money, dates and statuses are `varchar(100)`).
- Defects: the duplicate checks run only on insert (an update can create duplicates); the by-id query resolves the asset manager name with a hard-coded `ud.ParishId = 1`; all financial fields are free text and no depreciation is calculated anywhere.

### 6.3 Facility request: `view-request-form`, `add-request-form[/:formId]`, `View-Facility-Request-Detailed-Page/:FacilityId/:FacilityTypeId`, `View-Facility-Request-Asset-Preview/:FacilityId/:FacilityTypeId`, `approve-reject-form[/:formId]`

- Components: `requestForm/ViewFormDetails.jsx` (tabs "Facility For Request" = catalogue of bookable rooms and assets as tiles, `ViewFacilityDetailsPreview.jsx` + `partials/product-box.jsx`; "Facility Requested" = grid), `ViewFacilityRequestDetailedPage.jsx` (room detail + Request button), `ViewFacilityDetailsAssetPreview.jsx` (asset detail + Request button), `AddRequestForm.jsx` (modal), `ApproveRejectForm.jsx`.
- Request fields: Facility (preset), Date From, Time From, Date To, Time To (all required), Reason For Request (500), Amount Payable (read-only, calculated).
- Grid "Facility Requested": Facility Type, Facility, Date From, Time From, Date To, Time To, Amount Payable ($), Requested On, Requested By, Approved/Rejected On, Approved/Rejected By, Status; Excel export only ("Facility Request Details", PDF and print disabled). Edit and Delete are enabled only while the status is "Requested".
- **Statuses** (`Parish.ApproveRejectFormDetails.IsApproved`): 0 Requested, 1 Approved, 2 Rejected, 3 Done. Rows in the copy: 29 / 10 / 7 / 5.
- **Amount rule** (`Parish.ManageRequestFormDetails` actions 5 and 6): `ChargesPerDay x days`, where days = `DATEDIFF(DAY, start, end) + 1` when the difference is positive, else 1. The per-day charge is copied onto the request at save time.
- **Conflict rule** (action 1, insert only): the procedure expands **every request of the whole table** (all parishes, deleted and rejected ones included) into one row per day in a temp table (using `master..spt_values`) and returns **-207** (`AlreadyRequested`) when a day of the same facility type + facility falls inside the requested range. Times are ignored (a booking blocks whole days); an update is not checked at all; a rejected or deleted request still blocks the dates. Other codes: 203 `Exist` (identical request), -77 (same user and same `RequestedOn`; not mapped to a message), 400 `DateValidation` (mapped in the service, never returned by the procedure).
- **Approval** (`ApproveRejectForm.jsx`): Is Approved (required select), Date / Time From / To, Amount Payable (read-only), Amount Paid (0 to 1000, "Number must be less than or equal to 1000"), Notes (min 10, max 500 characters). `BuildingManagement/saveFormDetails` -> `Parish.ManageFormDetails` 1: updates the approval row, **sets `IsOccupied = 1` on the room or asset whatever the decision is** (also on reject; nothing ever resets it), returns 200 (approved), 410 (`RejectedSuccess`), 202 (done). The service then loads the mail template (`MailCode.FaciltyRequestApprove = 10` / `FaciltyRequestReject = 11` through `CommonRepository.GetMailContentAsync`) and sends an e-mail to the requester with `SMPTService.SendMail` from a fire-and-forget `async void` (`BuildingManagementService.cs:652-671`, `:712-717`).
- **Who approves: not enforced anywhere.** The server has no role check, and **no page of the parish app links to `approve-reject-form`** (a search of the source finds the route only in `AppRouting.jsx`); the approval page is reachable only by typing the URL. The list shows "Approved/Rejected By" from `ApproveRejectFormDetails.ApprovedBy`.
- Data restriction: `Parish.GetRequestFormDetails` shows all requests of the parish, except to role 10 (parishioner), who sees only his own (`@RoleId` and `@UserId` from the request body).
- API: `GetRequestFormDetails` (POST `{parishId, roleId, userId, statusId, filterId}`: grid + catalogue; `filterId` 0 all, 1 rooms, 2 assets), `SaveRequestFormDetails` (POST), `GetRequestFormDetailsById` (GET), `GetRequestFormAmountDetails` (POST), `DeleteRequestFormDetails` (DELETE, soft), `GetFacilityByFacilityType` (GET), `GetFormDetailsById` (GET), `saveFormDetails` (POST). `GetMemberByParishIdAction` is not called by this area (it is dispatched from `redux/chruchProfile/CouncilDetails/action/councilAction.js:110`, church profile area, and runs `Parish.ManageBuildingDetails` @ActionId 5).
- Tables: `Parish.RequestFormDetails` (51 rows, PK; its own `IsApproved` column is written 0 and never updated), `Parish.ApproveRejectFormDetails` (51 rows, **no PK**, `Id` = FormId), `Parish.RequestFormBookingDateDetails` (0 rows, no PK, unused).
- Other entry point: `pages/worshipSchedule/Templates/templateDetails.jsx:39` navigates to `/add-request-form/{id}` (worship area).

### 6.4 Maintenance: `view-maintainance`

- Components `maintainance/ViewMaintainance.jsx` (list + filter), `AddMaintainance.jsx` (modal).
- Filter: Facility Type (1 Assets, 2 Buildings, 3 Rooms - **different numbering from the request form**, where 1 = Rooms and 2 = Assets), facility, Date Range (required; "Both dates are required", "Both dates must be valid").
- Grid: Facility Type, Facility, Planned Date, Actual Date, Maintenance Cost($), Maintenance Status. Toasts written in the page: "Saved successfully", "Unable to save", "Deleted successfully", "Unable to delete".
- Fields: Category (required), facility (required), planned date (required), actual date, cost (max 6 characters), Status (1 Cancelled, 2 Completed, 3 Delayed, 4 In Progress, 5 Not Started, 6 On Hold, 7 Pending - labels in the procedure), Notes (required).
- API: `GetMaintainanceDetails` (GET) -> `Parish.GetMaintainanceDetails` action 1 / 2 (three lookup sets of facilities with "maintenance required" + the list), `GetMaintainanceDetailsById` (action 3), `SaveMaintainanceDetails` (POST) -> `Parish.SaveMaintainanceDetails`, `DeleteMaintainanceDetails` (action 4, soft).
- Table `Parish.FacilityMaintenanceDetails` (32 rows; dates and cost stored as `varchar(50)`).
- Defects: the list LEFT JOINs assets, buildings and rooms all on `FacilityId` without the facility type (harmless for the name because of the CASE, but the planned-date predicate wraps the column in `CAST(FORMAT(CONVERT()))`); nothing links a maintenance record to the availability of the facility.
## 7. Accounting

**State of the module in the legacy app: an unfinished prototype.** Every transactional table is empty in the development copy (`Parish.Accounts`, `Categories`, `Funds`, `TransactionDetails`, `TransactionXref`, `AccountPayeeDetails` = 0 rows; `Parish.AccountTypes` 2 rows: 1 Asset, 2 Liability; `Parish.PayeeAccountTypes` 4 rows). The menu rights of features 46 to 55 exist for only 6 role x parish pairs (all Read/Write), against about 200 for the other features. No accounting page reads `UserAccessRight` except `ViewBudget.jsx`.

Menu rows (top level, `ParentId = 0`, under the heading 45 "Accounting"): **46** Accounts `accounts`, **47** Categories `categories`, **48** Funds `funds`, **49** Register Transaction `trans-register`, **85** Transaction Summary `transaction-summary`, **54** Saved Payees `saved-payees`; and under 107 "Accounts & Payroll": **108** Budget `view-budget-details`.

**Menu features whose route has no page** (confirmed: no `<Route path>` in `AppRouting.jsx`, so they fall to `NoAccess`): **50** Revenue `revenue`, **51** Expenses `expenses`, **52** Budget `budgets`, **53** Transferring Money `transferring-money`, **55** Accounting Reports `accounting-report`.

### 7.1 Data model

- `Parish.Accounts`: AccountName, AccountTypeId (Asset / Liability), BeginingBalance, BeginingDate **varchar(30)**, default Categoryid, default FundId, ParishId, IsDelete.
- `Parish.Categories`: CategoryName, CategoryNumber, `TransectionId` (1 Income, 2 Expense), `SubCategoryId` (**= a FundId**: the "sub-category" of a category is its default fund), CategoryStatus (1 Active, 2 InActive).
- `Parish.Funds` ("funds" = route `funds`, component folder `SubCategories`): FundName, CurrentFundBalance **int** (never maintained), FundStatus (2 InActive, else Active).
- `Parish.TransactionDetails` (header: Date, AccountId, Refnum **int**, PayeeOrDescription, TranscationType, Transactiontotal) and `Parish.TransactionXref` (split lines: Category, Fund, Note, Debit, Credit, Amount, TransxrefFundId).
- `Parish.AccountPayeeDetails` (payee + bank details), `Parish.PayeeAccountTypes`.
- No foreign key, no index besides the primary keys. No budget table, no period / fiscal year table, no reconciliation, no check register. `dbo.RecurringTransactions` / `dbo.RecurringTransactionDates` (0 rows) belong to events (EventId), not to this module.
- **Balance calculation:** there is no stored running balance. An account balance is `SUM(Credit) - SUM(Debit)` over all split lines of its transactions (`Parish.GetAccountDetails`, `Parish.FetchTransSupportdata`); a fund balance inside an account is the same sum grouped by fund (`Parish.GetAccountFundDetails`). The opening balance is not added as a number: creating an account **inserts a transaction** "Opening Balance" (type 2 Deposit, Ref 3) with today's date - not the opening date - through a nested call to `Parish.SaveTransactionDetails`. Editing the opening balance later changes nothing in the balance.
- **Period summary:** `Parish.GetTransactionSummary` returns the filtered split lines and one total row (`SUM(Debit)`, `SUM(Credit)`); no grouping by month or period, no opening / closing balance.

### 7.2 Accounts: `accounts`, `accounts/add-account`, `accounts/edit-account/:accountId`, `accounts/view-account/:accountId`

- Components `Accounts/Accounts.jsx` (grid; `AccountDetails.jsx` is also imported as a dialog), `AddAccount.jsx`, `AccountDetails.jsx`.
- Grid: actions, Account Name, Account Type, Balance, Begining Date, Default Category, Default Fund. View: per fund Credit, Debit, Fund Balance.
- Fields: Account Name (required, 100), Account Type (required), Opening Balance (required, 9 characters), Opening Date (required), Default Category, Default Fund (labels not marked mandatory, schema requires them).
- API: `Account/GetAccountDetailsAsync` (GET `parishId`), `GetAccountDetailsByIdAsync` (GET), `SaveAccountDetailsAsync` (POST), `DeleteAccountDetailsAsync` (DELETE), `GetAccountSupportData` (GET), `GetAccountFundDetailByIdAsync` (GET `accountId`, no parish).
- Defects: `Parish.DeleteAccount` filters `ParishId = ParishId` (column compared with itself: any parish); no duplicate-name check; delete does not look at transactions; the list `GROUP BY` multiplies nothing but returns NULL credit / debit for an account without lines.

### 7.3 Categories: `categories`

- `Categories/Categories.jsx` + `AddCategory.jsx` (modal). Grid: Category Number, Category Name, Transaction Type, Default Fund, Category Status. Fields: Category Number (required, 100), Category Name (required, 100), Transaction Type, Default Fund, Category Status (all required in the schema).
- API: `Category/GetCategoryDetailsAsync`, `GetCategoryDetailsByIdAsync`, `SaveCategoryDetailsAsync`, `DeleteCategoryDetailsAsync` -> `Parish.GetCategoryDetails` (with `IsReferred` = used by an account), `Parish.SaveCategoryDetails`, `Parish.DeleteCategory`.
- Defects: no uniqueness check on name or number; the constant `StroredProc.AccountAndPayroll.GetCategorySupportData = "[dbo].[GetCategorySupportData]"` names a procedure that **does not exist** in the database (unused by the repository).

### 7.4 Funds: `funds`

- `SubCategories/ViewandAddSubCategoris.jsx` (grid + inline form). Fields: Fund Name (required, 100), Status (required). Grid: Fund Name, Status.
- API: `Funds/GetFundsDetails` (POST; list or by id), `Funds/SaveFundsDetails` (POST) -> `Parish.SaveFundDetails` @ActionId 0, `Funds/DeleteFundDetails` (DELETE `FundId`) -> same procedure @ActionId 1 (soft delete, no parish).
- Defects: the duplicate-name check is **global** (no `ParishId`): a fund name used by one parish is refused to all others; `IsReferred` uses `UNION` of two counts (duplicates collapse).

### 7.5 Register transaction: `trans-register`

- `Register/TransactionRegister.jsx`. Header: Account Name (required), Date (required), Ref/Num (required; list: Next Check Number, DEP, TRX, ATM, PMT, JE, ACH, ...), Transaction Type (required: 1 Expense / Charge, 2 Deposit / Credit, 3 Transfer Between Accounts, 4 Transfer Between Funds), Avaliable Balance (read-only, from `RegisterTranscation/GetTranscationSupportdata`), Description (150). Split lines: Category (required), Fund (required), Note, Amount $ (required, 6 characters). After save the page goes to `/transaction-summary`.
- API: `RegisterTranscation/GetTranscationSupportdata` (GET `ParishId, AccountId`) -> `Parish.FetchTransSupportdata` (categories, funds, accounts, categories again, balance); `RegisterTranscation/SaveTranscation` (POST) -> `Parish.SaveTransactionDetails`.
- `Parish.SaveTransactionDetails`: the split lines arrive as **five parallel CSV strings** (`@Category`, `@Fund`, `@Amount`, `@Note`, `@TransXrefId`) and are popped one by one in a WHILE loop with `dbo.system_PopString`. Type 1 -> Debit; type 4 -> a negative amount is a Debit, a positive one a Credit (fund-to-fund transfer inside one account); every other type (2 **and 3**) -> Credit.
- Defects:
  - **Transfer Between Accounts (type 3) is not implemented**: there is no destination account, the amount is simply credited to the selected account.
  - A note containing a comma shifts every following value (CSV protocol).
  - `Refnum` is an `int` column while the page offers text codes.
  - The update branch is inverted: when the split line **exists** it inserts a new line, when it does not exist it updates; it writes `Amount` and never Debit / Credit, so an edited transaction no longer counts in any balance. No page edits a transaction, so the branch is dead.
  - No transaction scope around header + lines; no check that the lines add up to the total; no balance check for an expense; no delete of a transaction anywhere.

### 7.6 Transaction summary: `transaction-summary`

- `Register/TransactionSummary.jsx`. Filters: Account Name, Category Name, Fund Name (each "All" = -1), Date Range (required). Grid: Date, Account Name, Category Name, Fund Name, Debit, Credit, with totals.
- API: `RegisterTranscation/GetTransactionSummary` (POST) -> `Parish.GetTransactionSummary` (3 lookup sets, lines, totals). `SELECT DISTINCT` over the lines **drops identical split lines** (same date, account, category, fund, note and amounts) from the list while the totals still count them. `CASE ... = 1` predicates and `CAST(TD.[Date] AS DATE)`; the sentinel date 1900-01-01 means "no date filter".

### 7.7 Saved payees: `saved-payees`, `add-payees` - STUB

- `SavedPayees/ViewSavedPayees.jsx` is a **copy of the Categories page**: it lists categories (columns Category Number, Category Name, Transaction Type, Default Fund, Category Status) and its Delete button deletes a **category**. No endpoint returns payees (the controller has no list action).
- `SavedPayees/AddSavedPayees.jsx`: full form (Account Category, Payee Name, Phone Number, Email, Address Line 1 / 2, City, State, Country; bank: Account Holder Name, Account Number, Account Type, Bank Name, SWIFT/BICCode, Branch Name, State, Country; Notes/Comments 500) whose `onSubmit` builds the object and **does nothing with it** (`AddSavedPayees.jsx:92-115`). Only `Payee/GetPayeeSupportDataById` is called.
- Backend exists and is unused: `Payee/SavePayeeDetailsAsync` -> `Parish.SaveAccountPayeeDetails`, whose INSERT lists the columns in one order and the values in another (PayeeName receives the category id, phone receives the state, ...), and whose duplicate e-mail check is global. Bank account numbers would be stored in clear text.

### 7.8 Budget: `view-budget-details`, `add-budget-details` - STUB

- `Budget/ViewBudget.jsx`: grid Budget Name, Budget Date, Income Categories, Planned Budget, Amount Received, Amount Pending, Total Annual Budget, bound to a **constant empty array** (`ViewBudget.jsx:148`); its Delete dispatches `DeleteProgramDetailsAsync` of the ministries program module.
- `Budget/AddBudget.jsx`: fields budget name (required, 100), start date, end date, category (required), sub-category, include in total, Budget Amount($) (6), Budget Mode; submit calls `SaveProgramDetailsAsync`, which **is not imported in the file** (`AddBudget.jsx:127`): a ReferenceError at run time.
- **No budget endpoint, procedure or table exists** in the backend or the database. Budget is served nowhere.
## 8. Church Health

Menu parent 67 "Church Health": **87** Survey `view-survey-details`, **88** Audit Report `audit-report`, **90** Survey Form `survey-questions`; the route `survey-Categories` has no menu row (reached from the survey tabs). Controllers `SurveyController` (11 actions) and `AuditReportController` (1 action), both anonymous, no `UserAccessRight` check in any page.

### 8.1 Where the survey SQL is

**The `Survey` schema is not used by the parish app.** Its 5 tables (`Survey.SurveyDetails`, `QuestionDetails`, `SurveySetting`, `DefaultSurveyQuestionDetails`, `GroupSurveySharedDetails`, all 0 rows) and the view `Survey.SurveyHistory` belong to the EcoSystem donor module: the only code that reads or writes them is inline SQL concatenated in `D:\Project\CHMS_SRC\Backend\EcoSystem\ECOSystem.API\Data\DMS_ISurveyRepository.cs` (for example `:146`, `:211`), and the view references `Survey.DonorAnsweredDetails`, a table that does not exist in `optionccom_chms` (the view is broken there). Nothing in `CHMS.API` references the schema.

The parish survey lives in **`Parish.*`** tables with procedures in `Parish`: `Parish.Survey_Category` (15 rows: SurveyId, SurveyName, SurveyDescription, ParishId, dates, IsActive, IsDeleted), `Parish.Survey_Questions` (14: QuestionId, SurveyId, QuestionText, FieldType, Options nvarchar(max) CSV, Required, ParishId), `Parish.Survey_FieldTypes` (3 rows, `ParishId = 1`: 1 Text Box TXT, 2 Single Choice RDB, 3 Multiple Choice CHK), `Parish.SaveSurveyAnswerData` (12: SurveyId, QuestionId, UserId, Answer nvarchar(max)). No foreign keys, no secondary indexes.

### 8.2 Survey categories and questions: `view-survey-details`, `survey-Categories`

- Components `ManageSurvey/views/ViewSurveyQuestionDetails.jsx` (grid: Category, Question, Field Type, Is Required, Created Date; Edit / Delete), `ViewSurveyCategoriesDetails.jsx` (grid: Category, Category Description, Created Date), `SurveyIndex.jsx` (tab bar), modals `AddSurveyQuestions.jsx` and `AddSurveyCategories.jsx`.
- Category fields: Category (required, 50), Category Description (140). Unique name per parish -> toast "Category already exists" (text built in the page).
- Question fields: Category (required), Field Type (required), Is Required, Question (required, 200), Options (required for choice types; each option max 50; Add / Delete rows, saved as CSV). Unique question text per parish -> "Question already exists".
- Toasts are written in the page: "Saved successfully", "Deleted successfully".
- API: `Survey/GetSurveyDetails` (GET `ParishId`) -> `Parish.GetSurveyDetails` (categories with `IsReferred`, questions); `Survey/GetSurveySupportDatabyId` (GET) -> `Parish.GetSurveySupportDatabyId`; `Survey/SaveSurveyCategoryDetailAsync` (POST) -> `Parish.ManageSurveyCategoryDetails` @ActionId 1; `Survey/GetSurveyCategoryDetailbyIdAsync` (GET `SurveyId`) -> action 3; `Survey/DeleteSurveyCategoryDetailAsync` (DELETE `SurveyId`) -> action 2 (soft; no parish; its questions stay active); `Survey/SaveSurveyQuestionDetailAsync`, `GetSurveyQuestionDetailbyIdAsync`, `DeleteSurveyQuestionDetailAsync` -> `Parish.ManageSurveyQuestionDetails` 1 / 3 / 2.
- The "Manage" procedures open a transaction even for the read action and declare no CATCH that rolls back (a failed statement leaves the transaction open on the connection).

### 8.3 Survey form: `survey-questions`

- Component `surveyquestion/views/SurveyQuestionsPanel.jsx` (`TestForm.jsx` in the same folder is **dead**: no import, no route). Renders every active question of the parish grouped by category as text / radio / checkbox controls (required ones validated) and saves all answers in one call.
- API: `Survey/GetSurveyQuestionbyParishId` (GET `ParishId`) -> `Parish.GetSurveyQuestions`; `Survey/SaveSurveyAnswerDetails` (POST `{surveyIds, questionIds, userId, answers}`) -> `Parish.SaveSurveyAnswer`: three parallel strings split on the character U+25C6 in a WHILE loop; **a user may answer only once in his life** (`IF EXISTS (... WHERE UserId = @UserId) -> -99`, toast "Already exists"), regardless of survey, parish or date. No `ParishId`, no survey id on the answer set, no answered-on date. No page reads the answers back (`Survey/GetAuditReportDetails` is not called; there is no result or statistics page).
- `Survey/GetAuditReportDetails` (GET `ParishId`) -> `dbo.GetAuditReportDetails` (sacrament counts per year from `dbo.MemberSacramentsDetails`): defined, **not called** by the parish app.

### 8.4 Audit report: `audit-report`

- Component `AuditReport.jsx`: filters From Year, To Year, Category (all required; categories -1 All, 1 Families, 2 Baptisms, 3 Confirmations, 4 Matrimonies); Highcharts stacked column chart (series per category, tooltip "{point.y} / {point.stackTotal}") and a table.
- API: `AuditReport/GetAuditReportYearly` (GET `ParishId, FromYear, ToYear, CategoryId`) -> `Parish.GetParishAuditRepotYearly`: a recursive CTE of years joined to four per-year counts: families by `Parish.Families.RegistrationDate`, baptisms by **`BaptismDetails.InsertedDate`** (the date the record was typed, not the baptism date), confirmations by `Parish.ConfirmationDetails.CreateDate`, matrimonies by `Parish.MatrimonyDetails.CreatedDate` (same remark); `YEAR()` on the column in every predicate (non-SARGable); the recursive CTE fails beyond 100 years (default MAXRECURSION). The service returns a `DataTable` instead of `ResultArgs`.
- Reads tables of other areas only (sacraments, families): no table of its own.
## 9. Endpoint index

Every action of the 12 controllers and every API literal of the scoped pages and thunks (extracted with a search for `axiosInstance` in `redux/{communication,Alert,ConnectCard,facilityManagement,accountAndPayroll,chruchHealth}` and the four page folders; no page calls `axiosInstance` directly). Auth is "anonymous" for every row (section 0.1). FE paths are relative to `FE\redux` unless they start with `pages`.

| Controller/Action | Verb | Auth | Called from | Procedure(s) |
|---|---|---|---|---|
| `AlertMessage/GetNewAlert` | POST | anonymous | `Alert/action/AlertAction.js:210` | `dbo.Alerts_message_getMessage` (+ `Groups.group_getPickListDetailsV2`) |
| `AlertMessage/SaveAlertDetails` | POST multipart | anonymous | `AlertAction.js:88` | `Alerts.message_insertupdateMessage`, `Alerts.message_insertAttachment`; starts `CHMS.AlertAttachment.exe` / `CHMS.Alert.exe` |
| `AlertMessage/VoiceRecording` | GET | anonymous | `AlertAction.js:52` | none (provider HTTP call `RecordSound`) |
| `AlertMessage/GetSettingDetails` | GET | anonymous | `AlertAction.js:141` | `dbo.Alerts_settings_getSettings` |
| `AlertMessage/SaveSettings` | POST | anonymous | `AlertAction.js:116` | `Alerts.Alerts_settings_updateSettings` |
| `AlertMessage/About` | GET | anonymous | `AlertAction.js:164` | `Alerts.GetDefaultPage` |
| `AlertMessage/AlertPreferences` | GET | anonymous | `AlertAction.js:187` | `Alerts.report_getFamilyInfoV2` |
| `AlertMessage/GetJobList` | GET | anonymous | `AlertAction.js:10` | `dbo.message_getJobListing` |
| `AlertMessage/AlertMessageStatus` | GET | anonymous | `AlertAction.js:231` | `Alerts.message_getStatusCallDetails`, provider report HTTP call, `Alerts.message_getTransactionStatuses` |
| `AlertMessage/DeleteProcessedAlert` | DELETE | anonymous | `AlertAction.js:30` | `Alerts.message_DeleteMessage` -> `Alerts.admin_deleteMessage` |
| `AlertMessage/GetDateandTime` | POST | anonymous | `AlertAction.js:253` | `dbo.Alerts_message_getMessage` |
| `Announcement/GetAnnouncementDetailsAsync` | POST | anonymous | `communication/announcement/action/announcemntAction.js:9`; also `pages/dashboard` (other area) | `Diocese.GetAnnouncementDetails` |
| `Announcement/GetAnnouncementDetailsByIdAsync` | GET | anonymous | `announcemntAction.js:27` | `Diocese.GetAnnouncementDetails` |
| `Announcement/SaveAnnouncementDetailsAsync` | POST | anonymous | `announcemntAction.js:45` | `Diocese.SaveAnnouncementDetails` |
| `Announcement/DeleteAnnouncementAsync` | DELETE | anonymous | `announcemntAction.js:63` | `Diocese.DeleteAnnouncementDetails` |
| `Announcement/GetBishopMessageDetailsAsync` | GET | anonymous | not called by the parish app (diocese app) | `Diocese.GetBishopMessageDetails` |
| `Announcement/SaveBishopMessageDetailsAsync` | POST | anonymous | not called by the parish app (diocese app) | `Diocese.SaveBishopMessageDetails` |
| `Announcement/GetPastorMessageDetailsAsync` | GET | anonymous | `announcemntAction.js:81`; dashboard view | `Parish.GetPastorMessageDetails` |
| `Announcement/SavePastorMessageDetailsAsync` | POST | anonymous | `announcemntAction.js:99` | `Parish.SavePastorMessageDetails` |
| `Announcement/GetAnnouncementSupportDataAsync` | GET | anonymous | `announcemntAction.js:117` | `Parish.GetAnnouncementSupportData` |
| `Announcement/GetNewsLetterDetailsAsync` | GET | anonymous | `communication/newsLetter/action/newsLetterAction.js:9` | `Parish.GetNewsLetterDetails` |
| `Announcement/GetNewsLetterDetailsByIdAsync` | GET | anonymous | thunk `newsLetterAction.js:26`, no page dispatches it | `Parish.GetNewsLetterDetails` |
| `Announcement/SaveNewsLetterDetailsAsync` | POST multipart | anonymous | `newsLetterAction.js:44` | file write + `Parish.SaveNewsLetterDetails` |
| `Announcement/DeleteNewsLetterDetailsAsync` | DELETE | anonymous | `newsLetterAction.js:63` | `Parish.DeleteNewsLetterDetails` |
| `ConnectCard/GetConnectCardDetailsAsync` | GET | anonymous | `ConnectCard/action/ConnectCardAction.js:28` | `Parish.GetConnectCardDetails` |
| `ConnectCard/GetConnectCardDetailsbyIdAsync` | GET | anonymous | `ConnectCardAction.js:47` | `Parish.GetConnectCardDetails` |
| `ConnectCard/SaveConnectCardAsync` | POST multipart | anonymous | `ConnectCardAction.js:79` | file writes + `Parish.SaveConnectCardDetails` (+ `Parish.SaveGalleryCardImage`) |
| `ConnectCard/GetConnectCardSupportDataAsync` | GET | anonymous | `ConnectCardAction.js:9` | `Parish.GetConnectCardSupportData` |
| `ConnectCard/DeleteConnectCardAsync` | DELETE | anonymous | `ConnectCardAction.js:101` | `Parish.DeleteConnectCardDetails` |
| `ConnectCard/FilterConnectCardDetilsAsync` | POST | anonymous | `ConnectCardAction.js:120` | `Parish.FilterConnectCardDetails` |
| `ConnectCard/SaveConnectCardSettingsAsync` | POST | anonymous | not called by the parish app | `Parish.SaveConnectCardSettings` |
| `ConnectCard/GetConnectCardSettingsAsync` | GET | anonymous | not called by the parish app | `Parish.GetConnectCardSettingsById` |
| `ConnectCard/DeleteGalleryImageById` | DELETE | anonymous | `ConnectCardAction.js:139` | `Parish.DeleteGalleryImageById` + file delete |
| `BlogsAndForums/GetBlogDetailsAsync` | POST | anonymous | `communication/blogsAndForums/action/blogsAndForumsAction.js:9` | `dbo.ManageBlogDetails` 1 |
| `BlogsAndForums/SaveBlogDetails` | POST multipart | anonymous | `blogsAndForumsAction.js:26` | file write + `dbo.ManageBlogDetails` 2 |
| `BlogsAndForums/DeleteBlogDetails` | DELETE | anonymous | `blogsAndForumsAction.js:46` | `dbo.ManageBlogDetails` 3 |
| `BlogsAndForums/GetForumDetailsAsync` | POST | anonymous | `blogsAndForumsAction.js:70` | `dbo.ManageForumDetails` 1 |
| `BlogsAndForums/SaveForumDetails` | POST multipart | anonymous | `blogsAndForumsAction.js:87` | `dbo.ManageForumDetails` 2 |
| `BlogsAndForums/DeleteForumDetails` | DELETE | anonymous | `blogsAndForumsAction.js:107` | `dbo.ManageForumDetails` 3 |
| `BlogsAndForums/GetDefaultDetailsById` | GET | anonymous | `blogsAndForumsAction.js:131` | `dbo.ManageBlogDetails` or `dbo.ManageForumDetails`, action id from the client (4 or 5) |
| `BlogsAndForums/GetCommentDetailsAsync` | GET | anonymous | `blogsAndForumsAction.js:177` | `dbo.ManageBlogsAndForumsCommentDetails` 1 |
| `BlogsAndForums/SaveCommentDetails` | POST | anonymous | `blogsAndForumsAction.js:155` | `dbo.ManageBlogsAndForumsCommentDetails` 2 |
| `BlogsAndForums/DeleteCommentDetails` | DELETE | anonymous | `blogsAndForumsAction.js:200` | `dbo.ManageBlogsAndForumsCommentDetails` 3 |
| `BlogsAndForums/BlogsAndForumsLikeDislikeDetails` | POST | anonymous | `blogsAndForumsAction.js:223` | `dbo.ManageBlogsAndForumsLikeDetails` 2 |
| `BuildingManagement/GetBuildingDetails` | GET | anonymous | `facilityManagement/buildingsAndRooms/action/buildingsAndRoomsAction.js:73` | `Parish.GetBuildingDetails` |
| `BuildingManagement/GetRoomDetails` | GET | anonymous | `buildingsAndRoomsAction.js:95` | `Parish.GetRoomDetails` |
| `BuildingManagement/SaveBuildingDetails` | POST multipart | anonymous | `buildingsAndRoomsAction.js:11` | `Parish.ManageBuildingDetails` 1 + image folder |
| `BuildingManagement/GetBuildingDetailsById` | GET | anonymous | `buildingsAndRoomsAction.js:117` | `Parish.ManageBuildingDetails` 2 |
| `BuildingManagement/GetRoomDetailsById` | GET | anonymous | `buildingsAndRoomsAction.js:136`; `pages/.../ViewFacilityRequestDetailedPage.jsx:33` | `Parish.ManageRoomDetails` 2 |
| `BuildingManagement/GetDefaultRoomDetailsById` | GET | anonymous | `buildingsAndRoomsAction.js:155` | `Parish.ManageRoomDetails` 4 |
| `BuildingManagement/GetDefaultAssetDetailsById` | GET | anonymous | `facilityManagement/assets/action/assetAction.js:100` | `Parish.ManageAssetDetails` 4 |
| `BuildingManagement/DeleteBuildingDetails` | DELETE | anonymous | `buildingsAndRoomsAction.js:174` | `Parish.ManageBuildingDetails` 3 |
| `BuildingManagement/DeleteRoomDetails` | DELETE | anonymous | `buildingsAndRoomsAction.js:194` | `Parish.ManageRoomDetails` 3 |
| `BuildingManagement/GetMemberByParishIdAction` | GET | anonymous | not called by this area (`redux/chruchProfile/CouncilDetails/action/councilAction.js:110`) | `Parish.ManageBuildingDetails` 5 |
| `BuildingManagement/SaveRoomDetails` | POST multipart | anonymous | `buildingsAndRoomsAction.js:45,51` | `Parish.ManageRoomDetails` 6 then 1 + image folder |
| `BuildingManagement/GetAssetDetails` | GET | anonymous | `assetAction.js:9` | `Parish.GetAssetDetails` |
| `BuildingManagement/SaveAssetDetails` | POST multipart | anonymous | `assetAction.js:32` | file write + `Parish.ManageAssetDetails` 1 |
| `BuildingManagement/GetAssetDetailsById` | GET | anonymous | `assetAction.js:61`; `ViewFacilityRequestDetailedPage.jsx:35` | `Parish.ManageAssetDetails` 2 |
| `BuildingManagement/DeleteAssetDetails` | DELETE | anonymous | `assetAction.js:80` | `Parish.ManageAssetDetails` 3 |
| `BuildingManagement/GetRequestFormDetails` | POST | anonymous | `facilityManagement/requestForm/action/requestFormAction.js:9` | `Parish.GetRequestFormDetails` |
| `BuildingManagement/SaveRequestFormDetails` | POST | anonymous | `requestFormAction.js:29` | `Parish.ManageRequestFormDetails` 1 |
| `BuildingManagement/saveFormDetails` | POST | anonymous | `requestFormAction.js:150` | `Parish.ManageFormDetails` 1 + mail |
| `BuildingManagement/GetRequestFormAmountDetails` | POST | anonymous | `requestFormAction.js:68` | `Parish.ManageRequestFormDetails` 5 or 6 |
| `BuildingManagement/GetRequestFormDetailsById` | GET | anonymous | `requestFormAction.js:49` | `Parish.ManageRequestFormDetails` 2 |
| `BuildingManagement/DeleteRequestFormDetails` | DELETE | anonymous | `requestFormAction.js:87` | `Parish.ManageRequestFormDetails` 3 |
| `BuildingManagement/GetFacilityByFacilityType` | GET | anonymous | thunk `requestFormAction.js:109`, no page dispatches it | `Parish.ManageRequestFormDetails` 4 |
| `BuildingManagement/GetFormDetailsById` | GET | anonymous | `requestFormAction.js:130` | `Parish.ManageFormDetails` 2 |
| `BuildingManagement/GetMaintainanceDetails` | GET | anonymous | `facilityManagement/maintainance/action/maintainanceAction.js:10` | `Parish.GetMaintainanceDetails` 1 / 2 |
| `BuildingManagement/GetMaintainanceDetailsById` | GET | anonymous | `maintainanceAction.js:54` | `Parish.GetMaintainanceDetails` 3 |
| `BuildingManagement/SaveMaintainanceDetails` | POST | anonymous | `maintainanceAction.js:33` | `Parish.SaveMaintainanceDetails` |
| `BuildingManagement/DeleteMaintainanceDetails` | DELETE | anonymous | `maintainanceAction.js:79` | `Parish.GetMaintainanceDetails` 4 |
| `Account/GetAccountDetailsAsync` | GET | anonymous | `accountAndPayroll/Action/AccountsAction.js:9` | `Parish.GetAccountDetails` |
| `Account/GetAccountDetailsByIdAsync` | GET | anonymous | `AccountsAction.js:29` | `Parish.GetAccountDetails` |
| `Account/SaveAccountDetailsAsync` | POST | anonymous | `AccountsAction.js:72` | `Parish.SaveAccountDetails` (-> `Parish.SaveTransactionDetails`) |
| `Account/DeleteAccountDetailsAsync` | DELETE | anonymous | `AccountsAction.js:51` | `Parish.DeleteAccount` |
| `Account/GetAccountSupportData` | GET | anonymous | `AccountsAction.js:100` | `Parish.GetAccountSupportData` |
| `Account/GetAccountFundDetailByIdAsync` | GET | anonymous | `AccountsAction.js:120` | `Parish.GetAccountFundDetails` |
| `Category/GetCategoryDetailsAsync` | GET | anonymous | `accountAndPayroll/Action/CategoryAction.js:8` | `Parish.GetCategoryDetails` |
| `Category/GetCategoryDetailsByIdAsync` | GET | anonymous | `CategoryAction.js:28` | `Parish.GetCategoryDetails` |
| `Category/SaveCategoryDetailsAsync` | POST | anonymous | `CategoryAction.js:72` | `Parish.SaveCategoryDetails` |
| `Category/DeleteCategoryDetailsAsync` | DELETE | anonymous | `CategoryAction.js:50` | `Parish.DeleteCategory` |
| `Funds/GetFundsDetails` | POST | anonymous | `accountAndPayroll/SubCategories/action/FundAction.js:11,31` | `Parish.GetFundDetails` |
| `Funds/SaveFundsDetails` | POST | anonymous | `FundAction.js:50` | `Parish.SaveFundDetails` 0 |
| `Funds/DeleteFundDetails` | DELETE | anonymous | `FundAction.js:73` | `Parish.SaveFundDetails` 1 |
| `Payee/GetPayeeSupportDataById` | GET | anonymous | `accountAndPayroll/payee/action/PayeeAction.js:8` | `Parish.GetPayeeSupportDataById` |
| `Payee/SavePayeeDetailsAsync` | POST | anonymous | not called by the parish app (form submit is empty) | `Parish.SaveAccountPayeeDetails` |
| `RegisterTranscation/SaveTranscation` | POST | anonymous | `accountAndPayroll/RegisterTranscation/action/RegisterTranscation.js:33` | `Parish.SaveTransactionDetails` |
| `RegisterTranscation/GetTranscationSupportdata` | GET | anonymous | `RegisterTranscation.js:10` | `Parish.FetchTransSupportdata` |
| `RegisterTranscation/GetTransactionSummary` | POST | anonymous | `RegisterTranscation.js:61` | `Parish.GetTransactionSummary` |
| `Survey/GetSurveyDetails` | GET | anonymous | `chruchHealth/manageSurvey/action/ManageSurveyAction.js:8` | `Parish.GetSurveyDetails` |
| `Survey/GetSurveySupportDatabyId` | GET | anonymous | `ManageSurveyAction.js:30` | `Parish.GetSurveySupportDatabyId` |
| `Survey/SaveSurveyCategoryDetailAsync` | POST | anonymous | `ManageSurveyAction.js:54` | `Parish.ManageSurveyCategoryDetails` 1 |
| `Survey/DeleteSurveyCategoryDetailAsync` | DELETE | anonymous | `ManageSurveyAction.js:101` | `Parish.ManageSurveyCategoryDetails` 2 |
| `Survey/GetSurveyCategoryDetailbyIdAsync` | GET | anonymous | `ManageSurveyAction.js:76` | `Parish.ManageSurveyCategoryDetails` 3 |
| `Survey/SaveSurveyQuestionDetailAsync` | POST | anonymous | `ManageSurveyAction.js:127` | `Parish.ManageSurveyQuestionDetails` 1 |
| `Survey/GetSurveyQuestionDetailbyIdAsync` | GET | anonymous | `ManageSurveyAction.js:149` | `Parish.ManageSurveyQuestionDetails` 3 |
| `Survey/DeleteSurveyQuestionDetailAsync` | DELETE | anonymous | `ManageSurveyAction.js:174` | `Parish.ManageSurveyQuestionDetails` 2 |
| `Survey/GetSurveyQuestionbyParishId` | GET | anonymous | `ManageSurveyAction.js:199` | `Parish.GetSurveyQuestions` |
| `Survey/SaveSurveyAnswerDetails` | POST | anonymous | `ManageSurveyAction.js:224` | `Parish.SaveSurveyAnswer` |
| `Survey/GetAuditReportDetails` | GET | anonymous | not called by the parish app | `dbo.GetAuditReportDetails` |
| `AuditReport/GetAuditReportYearly` | GET | anonymous | `chruchHealth/manageSurvey/action/AuditReportAction.js:9` | `Parish.GetParishAuditRepotYearly` |

Totals: 101 controller actions; 92 called by the parish app (2 of them only through thunks no page dispatches: `GetNewsLetterDetailsByIdAsync`, `GetFacilityByFacilityType`); 9 not called by this area: `GetBishopMessageDetailsAsync`, `SaveBishopMessageDetailsAsync`, `SaveConnectCardSettingsAsync`, `GetConnectCardSettingsAsync`, `GetMemberByParishIdAction` (another area), `SavePayeeDetailsAsync`, `GetAuditReportDetails`, plus the two thunk-only ones. Routes without a page: `formcard`, `revenue`, `expenses`, `budgets`, `transferring-money`, `accounting-report`.

## 10. Database object index

Classification: **Reuse** (an equivalent exists in `optionccom_parish`: today only `dbo.UserDetails`, `dbo.Role`, `dbo.Parish`, `dbo.Diocese`, `Parish.ModuleFeature` / `ModuleRight`), **Migrate** (redesign and rebuild in `Parish`), **Optimize**, **Merge**, **Replace**, **Remove**, **Not Required**. Row counts are from the development copy. "no PK" = heap without a primary key; no table of the area has a foreign key, a secondary index or a trigger (checked in `sys.foreign_keys`, `sys.indexes`, `sys.triggers`).

### 10.1 Tables

| Object | Type | Used for | Rows | Keys | Classification |
|---|---|---|---|---|---|
| `Alerts.Messages` | table | alert header | 0 | PK, 1 FK (type) | Migrate -> `Parish.Alert` (name 100, launch `datetime2`, status enums, audit columns, FK parish / user) |
| `Alerts.EmailDetails`, `Alerts.VoiceDetails`, `Alerts.TextDetails` | tables | channel content | 0 | PK each | Merge -> `Parish.AlertChannel` (one row per channel with Subject, Body, ReplyTo, RecordingId, Text) |
| `Alerts.Families`, `Alerts.Targets` | tables | resolved recipients | 0 | PK | Merge -> `Parish.AlertRecipient` (user, channel, address, status) |
| `Alerts.Transactions`, `Alerts.MessageStatuses`, `Alerts.AlertLog`, `Alerts.WSLog`, `Alerts.VerifyCredentialsLog` | tables | provider request / response log | 0 | PK (AlertLog, VerifyCredentialsLog none) | Replace -> one `Parish.AlertDelivery` log table shaped for the chosen provider |
| `Alerts.Attachments` | table | alert files | 0 | PK | Migrate -> `Parish.AlertAttachment` (file under `Doc_BasePath`) |
| `Alerts.OrgInfo` | table | per-parish alert settings | 8 | PK | Migrate -> `Parish.AlertSetting` (reply-to, caller id, sender name, failed-alert e-mail, time zone); the time zone must not live in `ParishDetails` |
| `Alerts.Types` | table | provider endpoint URLs and license | 6 | PK | Remove (provider configuration belongs in typed settings / user secrets) |
| `Alerts.Statuses`, `Alerts.ProcessStatuses` | tables | lookups | 8, 6 | PK | Replace by enums (`CatholicConnect.Unified.Enums`) |
| `Alerts.Lists`, `Alerts.ListTypes`, `Alerts.ListUpdates`, `Alerts.UserDefaults`, `Alerts.HGErrorCodes` | tables | provider list sync, legacy | 0 | PK | Not Required (nothing in CHMS.API reads them) |
| `Groups.Groups`, `Groups.GroupMembers` | tables | hidden recipient group per alert | 0 | PK / no PK | Replace -> recipients stored directly on the alert |
| `dbo.UserEmails`, `dbo.UserPhones` | tables | opt-in flags `ReceiveEMailAlerts`, `ReceiveTextAlerts`, `ReceiveVoiceAlerts` | 551, 602 | PK | Owned by the members area; the alert feature needs the three flags on the new contact tables (see 11) |
| `Diocese.Announcements` | table | announcements (diocese and parish) | 39 | PK | Migrate -> `dbo.Announcement` (shared by Diocese and Parish services; audience in a child table only) |
| `dbo.AnnouncementsXref` | table | audience rows | 58 | PK | Merge -> `dbo.AnnouncementAudience` (FK, audience code enum + RoleId); drop the CSV column |
| `Parish.PastorMessages` | table | pastor message | 1 | PK | Migrate -> `Parish.PastorMessage` (int key, IsCurrent, history by date) |
| `Parish.NewsLetter` | table | newsletter files | 10 | PK | Migrate -> `Parish.Newsletter` (file name, type, dates `date`, audit) |
| `Parish.ConnectCardDetails` | table | connect cards | 39 | PK | Migrate -> `Parish.ConnectCard` (typed columns: dates `date`, name 150, type FK, link 250) |
| `Parish.ConnectCardShowXREF` | table | audience roles | 41 | PK | Migrate -> `Parish.ConnectCardRole` (FK) and remove the `IsShow` CSV |
| `Parish.ConnectCardXref` | table | gallery images | 90 | PK | Migrate -> `Parish.ConnectCardImage` |
| `Parish.ConnectCardType` | table | lookup (4 active) | 8 | PK | Replace by an enum (Page, Link, Quote, Gallery) |
| `Parish.ConnectCardSetting` | table | unused settings | 0 | PK | Not Required |
| `dbo.BlogDetails`, `dbo.ForumDetails` | tables | posts | 12, 8 | no PK | Merge -> `Parish.Post` with `PostType` (Blog / Forum): same columns except the blog image |
| `dbo.BlogsAndForumsCategoryDetails`, `dbo.BlogsAndForumsTagDetails` | tables | lookups with no maintenance page | 9, 5 | no PK | Migrate -> `Parish.PostCategory`, `Parish.PostTag` with a maintenance endpoint (owner question Q4) |
| `Parish.BlogsAndTagDetailsRef` | table | post x tag | 11 | PK | Migrate -> `Parish.PostTagMap`; remove the CSV `Tags` column |
| `Parish.BlogsAndForumsCommentDetails` | table | comments | 29 | no PK | Migrate -> `Parish.PostComment` (FK, moderation columns if Q4 says so) |
| `Parish.BlogsAndForumsLikeDetails` | table | likes | 17 | PK | Migrate -> `Parish.PostReaction` (unique user x post) |
| `Parish.BuildingDetails` | table | buildings | 16 | PK | Migrate -> `Parish.Building` (typed dates / money; maintenance fields moved to the maintenance table) |
| `Parish.RoomDetails` | table | rooms | 32 | no PK | Migrate -> `Parish.Room` (FK building; `ChargesPerDay decimal(18,2)`) |
| `Parish.AssetDetails` | table | assets | 43 | no PK | Migrate -> `Parish.Asset` (typed financial columns; FK manager user) |
| `Parish.RequestFormDetails` | table | facility requests | 51 | PK | Migrate -> `Parish.FacilityRequest` (status column here, times as `time`) |
| `Parish.ApproveRejectFormDetails` | table | approval row per request | 51 | no PK | Merge into `Parish.FacilityRequest` (approval columns) |
| `Parish.RequestFormBookingDateDetails` | table | unused | 0 | no PK | Not Required |
| `Parish.FacilityMaintenanceDetails` | table | maintenance records | 32 | PK | Migrate -> `Parish.FacilityMaintenance` (one facility-type enum shared with requests, typed dates / cost) |
| `Parish.Accounts`, `Parish.AccountTypes` | tables | accounts | 0, 2 | PK | Migrate -> `Parish.Account` (+ enum for type) if accounting is kept (Q6) |
| `Parish.Categories` | table | categories | 0 | PK | Migrate -> `Parish.AccountCategory` |
| `Parish.Funds` | table | funds | 0 | PK | Migrate -> `Parish.Fund` (drop `CurrentFundBalance`) |
| `Parish.TransactionDetails`, `Parish.TransactionXref` | tables | transactions and split lines | 0 | PK | Migrate -> `Parish.Transaction` / `Parish.TransactionLine` (typed, with transfer counterpart account, period index) |
| `Parish.AccountPayeeDetails`, `Parish.PayeeAccountTypes` | tables | payees (never written) | 0, 4 | PK | Migrate -> `Parish.Payee` only if Q6 keeps payees; bank data needs encryption |
| `dbo.RecurringTransactions`, `dbo.RecurringTransactionDates` | tables | events module | 0 | PK | Not Required (not this area) |
| `Parish.Survey_Category`, `Parish.Survey_Questions`, `Parish.Survey_FieldTypes`, `Parish.SaveSurveyAnswerData` | tables | parish survey | 15, 14, 3, 12 | PK | Migrate -> `Parish.Survey`, `Parish.SurveyQuestion`, `Parish.SurveyQuestionOption` (rows, not CSV), `Parish.SurveyResponse` + `Parish.SurveyAnswer`; field types as enum |
| `Survey.SurveyDetails`, `Survey.QuestionDetails`, `Survey.SurveySetting`, `Survey.DefaultSurveyQuestionDetails`, `Survey.GroupSurveySharedDetails` | tables | EcoSystem donor survey | 0 | PK | Not Required (other system; the view `Survey.SurveyHistory` is broken in this database) |
| `dbo.ParishDetails` (column `ESTOffset`) | table | time zone written by the alert settings | - | - | the time zone belongs to the parish profile (other area); the alert setting page must not write it |

### 10.2 Procedures, functions, views

| Object | Type | Used for | Classification |
|---|---|---|---|
| `dbo.Alerts_message_getMessage`, `Alerts.message_getMessage`, `Alerts.message_getEditDetails`, `Alerts.message_getDetails`, `Alerts.message_getProcessEditDetails` | P | new / edit alert page (XML) | Replace -> `Parish.usp_Alert_Manage` (4 get by id, 5 list) returning rows, no XML, no write inside a read |
| `dbo.message_getJobListing`, `Alerts.message_getJobListing`, `Alerts.admin_getRecentlySent`, `Alerts.admin_getUpcomingAlerts`, `Alerts.admin_getFailures` | P | alert list | Replace -> `Parish.usp_Alert_Manage` 5 (paged, status computed in a view or column) |
| `Alerts.message_insertupdateMessage`, `Alerts.message_insertupdateAlert`, `Alerts.message_insertMembers`, `Alerts.message_insertAutomatedVoiceAlert` | P | save alert | Replace -> `Parish.usp_Alert_Manage` 1 / 2 with a table-valued recipient parameter |
| `Alerts.message_insertAttachment`, `Alerts.message_getMessageAttachements` | P | attachments | Replace -> `Parish.usp_AlertAttachment_Manage` |
| `Alerts.message_DeleteMessage`, `dbo.message_DeleteMessage`, `Alerts.admin_deleteMessage` | P | hard delete | Replace -> soft delete, action 3, parish-scoped |
| `dbo.Alerts_settings_getSettings`, `Alerts.settings_getSettings`, `Alerts.settings_getSettings_updated`, `Alerts.Alerts_settings_updateSettings`, `dbo.Alerts_settings_updateSettings`, `Alerts.settings_updateSettings`, `Alerts.settings_updateSettings_Updated`, `Alerts.admin_setOrgInfo` | P | settings | Replace -> `Parish.usp_AlertSetting_Manage` |
| `Alerts.GetDefaultPage`, `Alerts.settings_getDashboard`, `Alerts.settings_getDashboardNew` | P | about page | Remove (constants) |
| `Alerts.report_getFamilyInfoV2`, `Alerts.report_getFamilyInfo` | P | preferences page | Replace -> `Parish.usp_AlertPreference_List` (paged by family) and an update action for the opt-in flags |
| `Alerts.message_processAlerts`, `dbo.message_processAlerts`, `Alerts.message_processAlertsBK07062021`, `Alerts.message_processAlertStart`, `Alerts.message_processAlertReturn`, `dbo.message_processAlertReturn`, `Alerts.message_createTransaction`, `dbo.message_createTransaction`, `Alerts.message_insertFamilies`, `Alerts.message_insertFamilies_TEST`, `Alerts.message_insertTargets`, `dbo.message_insertTargets`, `Alerts.message_InsertTransactionsTargetsfamilies`, `Alerts.message_createXMLPost`, `dbo.Alerts_message_createXMLPost`, `Alerts.Alerts_message_createXMLPost`, `Alerts.message_updateProcessStatusID`, `Alerts.message_updateTransactionStatus`, `Alerts.message_getTargetList`, `Alerts.admin_manuallyCreateXML`, `Alerts.admin_updateFailedAlert`, `Alerts.admin_updateProcessStatusID`, `Alerts.message_getFailedAlerts` | P | sending pipeline (console job) | Replace -> `Parish.usp_Alert_Dequeue` / `usp_AlertRecipient_Resolve` / `usp_AlertDelivery_Record` driven by a hosted background service with a provider interface (deferred integration) |
| `Alerts.message_getStatusCallDetails`, `Alerts.message_getTransactionStatuses`, `Alerts.message_getTransactionStatuses_TEST`, `Alerts.admin_getMessagePostDetails` | P | status page | Replace -> status rows stored by the delivery service; `Parish.usp_AlertDelivery_List` |
| `dbo.admin_processAttachments`, `Alerts.admin_processAttachments`, `dbo.admin_processAttachmentReturn`, `Alerts.admin_processAttachmentReturn` | P | attachment upload job | Remove (attachments sent with the message by the new provider adapter) |
| `Alerts.listupdate_getListXML`, `Alerts.listupdate_updateWithAPIResponse`, `Alerts.ws_getGroupTargetList`, `Alerts.ws_verifyCredentials` | P | provider list sync / web service | Not Required |
| `Alerts.AdjustTime`, `Alerts.AsciiFix`, `Alerts.CleanAttachmentFilename`, `Alerts.CreatePIN`, `Alerts.DecodeBase64`, `Alerts.EncodeBase64`, `Alerts.EmailBegin`, `Alerts.EmailEnd`, `Alerts.EmailSubstitute`, `Alerts.fn_char2hex`, `Alerts.fn_urlencode`, `Alerts.URLEncode`, `Alerts.URLEncode2`, `Alerts.URLEncode_SAVE20170322`, `Alerts.HighGroundErrorCodes`, `Alerts.IsMessageEditable`, `Alerts.RemoveNonASCII`, `Alerts.StripCharacters` | FN (18) | string / encoding helpers for the provider post | Remove (encoding is the adapter's job in C#; "editable" is a status rule in the procedure) |
| `Groups.group_createGroup`, `Groups.group_updateGroup`, `Groups.group_getGroupUsers`, `Groups.group_getPickListDetailsV2`, `Groups.getGroupMembers` | P / TF | recipient groups and the pick list | Replace -> `Parish.usp_AlertRecipient_Options` (families, ministries, roles, members: paged and searched) |
| `Diocese.GetAnnouncementDetails` | P | list / by id, visibility rule | Optimize -> `dbo.usp_Announcement_Manage` (shared with Diocese) with the audience rule set-based, dates typed, paged |
| `Diocese.SaveAnnouncementDetails`, `Diocese.DeleteAnnouncementDetails` | P | save / delete | Migrate -> same procedure, actions 1 / 2 / 3, one transaction, one result set |
| `Parish.GetAnnouncementSupportData` | P | audience options | Migrate -> action 6 of the same procedure |
| `Diocese.GetBishopMessageDetails`, `Diocese.SaveBishopMessageDetails` | P | diocese app | Not Required here (Diocese service) |
| `Parish.GetPastorMessageDetails`, `Parish.SavePastorMessageDetails` | P | pastor message | Migrate -> `Parish.usp_PastorMessage_Manage` |
| `Parish.GetNewsLetterDetails`, `Parish.SaveNewsLetterDetails`, `Parish.DeleteNewsLetterDetails` | P | newsletter | Optimize -> `Parish.usp_Newsletter_Manage` (SARGable date filter, update action) |
| `Parish.GetConnectCardDetails`, `Parish.FilterConnectCardDetails`, `Parish.SaveConnectCardDetails`, `Parish.SaveGalleryCardImage`, `Parish.DeleteConnectCardDetails`, `Parish.DeleteGalleryImageById`, `Parish.GetConnectCardSupportData` | P | connect cards | Replace -> `Parish.usp_ConnectCard_Manage` (audience and date range applied; roles table-valued) |
| `Parish.SaveConnectCardSettings`, `Parish.GetConnectCardSettingsById` | P | unused settings | Not Required |
| `dbo.ManageBlogDetails`, `dbo.ManageForumDetails` | P | posts | Merge -> `Parish.usp_Post_Manage` (paged; counts by a grouped join; tags table-valued) |
| `dbo.ManageBlogsAndForumsCommentDetails` | P | comments | Migrate -> `Parish.usp_PostComment_Manage` |
| `dbo.ManageBlogsAndForumsLikeDetails` | P | likes | Migrate -> `Parish.usp_PostReaction_Manage` (keyed on post + user) |
| `Parish.GetBuildingDetails`, `Parish.ManageBuildingDetails`, `Parish.GetFacilityBuildingStatus` | P | buildings | Migrate -> `Parish.usp_Building_Manage` |
| `Parish.GetRoomDetails`, `Parish.ManageRoomDetails` | P | rooms | Migrate -> `Parish.usp_Room_Manage` |
| `Parish.GetAssetDetails`, `Parish.ManageAssetDetails` | P | assets | Migrate -> `Parish.usp_Asset_Manage` |
| `Parish.GetRequestFormDetails`, `Parish.ManageRequestFormDetails`, `Parish.ManageFormDetails` | P | requests and approval | Replace -> `Parish.usp_FacilityRequest_Manage` (conflict check by overlapping interval on the same facility within the parish, open requests only; approve / reject actions with role check; no `IsOccupied`) |
| `Parish.GetMaintainanceDetails`, `Parish.SaveMaintainanceDetails` | P | maintenance | Migrate -> `Parish.usp_FacilityMaintenance_Manage` |
| `Parish.GetAccountDetails`, `Parish.SaveAccountDetails`, `Parish.DeleteAccount`, `Parish.GetAccountSupportData`, `Parish.GetAccountFundDetails` | P | accounts | Migrate (if Q6) -> `Parish.usp_Account_Manage`; opening balance as a typed column, balance from an indexed view or summary |
| `Parish.GetCategoryDetails`, `Parish.SaveCategoryDetails`, `Parish.DeleteCategory` | P | categories | Migrate -> `Parish.usp_AccountCategory_Manage` |
| `Parish.GetFundDetails`, `Parish.SaveFundDetails` | P | funds | Migrate -> `Parish.usp_Fund_Manage` (parish-scoped uniqueness) |
| `Parish.SaveTransactionDetails`, `Parish.FetchTransSupportdata`, `Parish.GetTransactionSummary` | P | register and summary | Replace -> `Parish.usp_Transaction_Manage` (table-valued lines, transfers with a counterpart, period summary grouped by month with opening / closing balance) |
| `Parish.GetPayeeSupportDataById`, `Parish.SaveAccountPayeeDetails` | P | payees | Replace -> `Parish.usp_Payee_Manage` (the legacy INSERT is broken) |
| `dbo.GetCategorySupportData` | P | named in `StroredProc.cs:708`, does not exist | Remove |
| `Parish.GetSurveyDetails`, `Parish.GetSurveySupportDatabyId`, `Parish.ManageSurveyCategoryDetails`, `Parish.ManageSurveyQuestionDetails`, `Parish.GetSurveyQuestions`, `Parish.GetSurveyQuestionDetails` | P | survey definition | Merge -> `Parish.usp_Survey_Manage` and `Parish.usp_SurveyQuestion_Manage` |
| `Parish.SaveSurveyAnswer` | P | answers | Replace -> `Parish.usp_SurveyResponse_Manage` (table-valued answers, one response per user per survey, dated) |
| `dbo.GetAuditReportDetails` | P | unused sacrament counts | Not Required |
| `Parish.GetParishAuditRepotYearly` | P | audit report | Optimize -> `Parish.usp_AuditReport_Yearly` (date-range predicates on the sacrament dates, years table instead of a recursive CTE) |
| `Survey.SurveyHistory` | V | EcoSystem donor survey, references a missing table | Not Required |
| `dbo.system_PopString`, `dbo.SplitString`, `dbo.StringSplit`, `dbo.FormatDateTime`, `dbo.FormatPhone`, `dbo.getNumberCharsOnly`, `dbo.FileMimeType`, `dbo.IsUserPresident` | P / FN | CSV splitting and formatting used by the procedures above | Remove for this area (table-valued parameters and typed columns; `IsUserPresident` becomes a join on the ministries tables, see 11) |

## 11. Shared dependencies

- **Authentication and user context (area A):** every endpoint needs the parish, user id and role from the token; the legacy sends them from the browser (0.2). Rights per feature come from `Parish.ModuleRight` (already in the new database).
- **Members and families (area B):** `dbo.UserDetails` (names for comments, requesters, approvers, asset managers, creators), `dbo.UserEmails` / `dbo.UserPhones` with the three opt-in flags (alert recipients and the preference page), `Parish.Families` / `Parish.FamilyUsers` / `Parish.FamilyRelationshipTypes` (alert pick list and preferences, audit report family counts, announcement audience "Family Head" = `Families.Familyhead`).
- **Ministries / groups (area C or D):** `dbo.IsUserPresident(UserId, RoleId, DioceseId, ParishId)` decides the "Ministries Head" audience of announcements; the alert pick list (`Groups.group_getPickListDetailsV2`) offers ministries and groups as targets.
- **Sacraments (area C):** the audit report reads `BaptismDetails`, `Parish.ConfirmationDetails`, `Parish.MatrimonyDetails`; `dbo.MemberSacramentsDetails` for the unused `GetAuditReportDetails`.
- **Parish profile:** `dbo.ParishDetails` (`ESTOffset` time zone, `Mobile` as default caller id, `Name` as default sender name, `DioceseId` for diocese announcements, `OrgId`).
- **Roles:** `dbo.Roles` (announcement and connect card audiences by role; `TypeId`, `ParishId`, `IsDelete`).
- **Diocese Portal / Diocese service:** `Diocese.Announcements` is shared: parish users read diocese announcements addressed to the parish level; `AnnouncementController` serves both portals. The new `dbo.Announcement` must be designed with the Diocese service.
- **Dashboard (area A):** `pages/dashboard/partials/ParishNews.jsx` reuses `AnnouncementDetails.jsx` and `GetAnnouncementDetailsAsync`; `pastor-message-view` shows the pastor message.
- **Worship schedule:** `templateDetails.jsx:39` navigates to `/add-request-form/{id}`.
- **Mail:** `SMPTService` (API) and the console job's own mail helper; mail templates by `MailCode` 10 / 11 from `CommonRepository.GetMailContentAsync` (table not in this area).
- **Files:** `wwwroot/Attachments/{BlogImages,BuildingImages,RoomsImages,AssetImages,Newsletter,ConnectCardGalleryImage,ConnectCardB...}` and the alert attachment folder; all must move under `ApplicationFilePath:Doc_BasePath` with an authenticated download endpoint.
- **External systems:** the alert provider (`www.myschoolcast.com` partner service: e-mail, SMS, text-to-speech / recorded voice, attachment upload, status report; license in code), the EcoSystem / eForms sites (routes `event`, `donation`, `eforms`, `volunteer`), the `CHMS.eForms` project.
- **Console jobs:** `CHMS.Alert.exe` (scheduled task and started by the API), `CHMS.AlertAttachment.exe`; their `App.config` keys are listed in 1.1.

## 12. Proposed mapping rows

| # | Old page (route) | Old API | Old DB | New page (route) | New API | New DB | Permission | Functional | Build | Test | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| x.1 | Alerts home `/alerts` (About tab) | `AlertMessage/About` | `Alerts.GetDefaultPage` | *Alerts `/communication/alerts`* | - | - | 19 Alerts | Analyzed | - | - | Static text; the OrgInfo auto-insert is dropped |
| x.2 | Alert list `/alert-list` | `AlertMessage/GetJobList`, `DeleteProcessedAlert` | `dbo.message_getJobListing`, `Alerts.admin_deleteMessage` | *Alerts `/communication/alerts`* | *`Alert/GetList`, `Alert/Delete`* | *`Parish.usp_Alert_Manage` 5 / 3* | 19 | Analyzed | - | - | Server paging; soft delete scoped to the parish; status computed from the delivery rows |
| x.3 | Add / edit alert `/add-alert`, `/edit-alert/:Id` | `AlertMessage/GetNewAlert`, `GetDateandTime`, `SaveAlertDetails`, `VoiceRecording` | `dbo.Alerts_message_getMessage`, `Alerts.message_insertupdateMessage`, `message_insertAttachment`, `Groups.*` | *Alert Details `/communication/alerts/new`, `/communication/alerts/:id`* | *`Alert/Get`, `Alert/Save`, `Alert/Send`, `Alert/Schedule`, `AlertRecipient/GetOptions`* | *`Parish.usp_Alert_Manage` 1 / 2 / 4 / 6, `Parish.usp_AlertRecipient_Options`, `Parish.usp_AlertAttachment_Manage`* | 19 | Analyzed | - | - | Provider integration deferred (Q1); no process start from the API; recipients as a table-valued parameter; no write in a read |
| x.4 | Alert status `/alert-status` | `AlertMessage/AlertMessageStatus` | `Alerts.message_getStatusCallDetails`, `message_getTransactionStatuses` | *Alert Status `/communication/alerts/:id/status`* | *`AlertDelivery/GetList`* | *`Parish.usp_AlertDelivery_List`* | 19 | Analyzed | - | - | Status rows written by the delivery service, not fetched live from the provider on every view |
| x.5 | Alert settings `/settings` | `AlertMessage/GetSettingDetails`, `SaveSettings` | `dbo.Alerts_settings_getSettings`, `Alerts.Alerts_settings_updateSettings` | *Alert Settings `/communication/alerts/settings`* | *`AlertSetting/Get`, `AlertSetting/Save`* | *`Parish.usp_AlertSetting_Manage`* | 19 | Analyzed | - | - | Time zone comes from the parish profile, not written here |
| x.6 | Alert preferences `/alert-preference` | `AlertMessage/AlertPreferences` | `Alerts.report_getFamilyInfoV2` | *Alert Preferences `/communication/alerts/preferences`* | *`AlertPreference/GetList`, `AlertPreference/Save`* | *`Parish.usp_AlertPreference_Manage`* | 19 | Analyzed | - | - | Paged by family; the flags become editable here (Q2) |
| x.7 | Alert sending jobs (`CHMS.Alert.exe`, `CHMS.AlertAttachment.exe`) | - | `Alerts.message_processAlerts` family | *hosted background service in the Parish API* | - | *`Parish.usp_Alert_Dequeue`, `usp_AlertRecipient_Resolve`, `usp_AlertDelivery_Record`* | - | Analyzed | - | - | Blocked until Q1 (provider); launch time respected; failed-alert mail to the creator for every parish |
| x.8 | Announcements `/announcement`, `/add-announcement`, `/edit-announcement/:id` | `Announcement/GetAnnouncementDetailsAsync`, `GetAnnouncementDetailsByIdAsync`, `SaveAnnouncementDetailsAsync`, `DeleteAnnouncementAsync`, `GetAnnouncementSupportDataAsync` | `Diocese.GetAnnouncementDetails`, `SaveAnnouncementDetails`, `DeleteAnnouncementDetails`, `Parish.GetAnnouncementSupportData` | *Announcements `/communication/announcements`, `/communication/announcements/new`, `/:id`* | *`Announcement/GetList`, `Get`, `Save`, `Delete`, `GetOptions`* | *`dbo.usp_Announcement_Manage` 1-6* | 21 | Analyzed | - | - | Shared with the Diocese service (Q3); audience rule copied, date rule fixed (DateFrom <= today), author-only edit rule copied, server-side role check |
| x.9 | Pastor message `/pastor-message` | `Announcement/GetPastorMessageDetailsAsync`, `SavePastorMessageDetailsAsync` | `Parish.GetPastorMessageDetails`, `SavePastorMessageDetails` | *Pastor Message `/communication/pastor-message`* | *`PastorMessage/Get`, `PastorMessage/Save`* | *`Parish.usp_PastorMessage_Manage`* | 91 | Analyzed | - | - | One current message per parish |
| x.10 | Newsletter `/newsletter` (list, add modal, viewer) | `Announcement/GetNewsLetterDetailsAsync`, `SaveNewsLetterDetailsAsync`, `DeleteNewsLetterDetailsAsync` | `Parish.GetNewsLetterDetails`, `SaveNewsLetterDetails`, `DeleteNewsLetterDetails` | *Newsletters `/communication/newsletters`* | *`Newsletter/GetList`, `Save`, `Delete`, `Download`* | *`Parish.usp_Newsletter_Manage`* | 20 | Analyzed | - | - | File under `Doc_BasePath`, type and size checked on the server, authenticated download; edit added |
| x.11 | Connect cards `/connect-cards`, `/add-connect-card[/:id]`, `/view-connect-card/:id` | `ConnectCard/*` (7 called) | `Parish.*ConnectCard*` | *Connect Cards `/communication/connect-cards`, `/new`, `/:id`* | *`ConnectCard/GetList`, `Get`, `Save`, `Delete`, `GetOptions`, `DeleteImage`* | *`Parish.usp_ConnectCard_Manage`* | 18 | Analyzed | - | - | Audience and date range enforced; only the 4 active types; Settings modal dropped |
| x.12 | Blogs `/view-blog-details`, `/show-blog-details/:id`, `/add-blog-details[/:id]` and Forums `/view-forum-details`, `/show-forum-details/:id`, `/add-forum-details[/:id]` | `BlogsAndForums/*` (11) | `dbo.ManageBlogDetails`, `ManageForumDetails`, `ManageBlogsAndForumsCommentDetails`, `ManageBlogsAndForumsLikeDetails` | *Blogs `/communication/blogs`, Forums `/communication/forums` (one module, PostType)* | *`Post/GetList`, `Get`, `Save`, `Delete`, `GetOptions`, `PostComment/Save`, `Delete`, `PostReaction/Save`* | *`Parish.usp_Post_Manage`, `usp_PostComment_Manage`, `usp_PostReaction_Manage`, `usp_PostCategory_Manage`, `usp_PostTag_Manage`* | 109, 110 | Analyzed | - | - | Category / tag maintenance page added; moderation per Q4; counts scoped to the parish |
| x.13 | E-Forms menu `formcard`; hand-over routes `event`, `donation`, `eforms`, `volunteer` | - | - | - | - | - | 99, 22, 23, 24 | Analyzed | - | - | Deferred (external systems); `formcard` is dead |
| x.14 | Buildings and rooms `/buildings-and-rooms`, `/add-building-details[/:id]`, `/add-room-details[/:id]` | `BuildingManagement/{Get,Save,Delete}BuildingDetails*`, `*RoomDetails*`, `GetDefaultRoomDetailsById` | `Parish.GetBuildingDetails`, `ManageBuildingDetails`, `GetRoomDetails`, `ManageRoomDetails` | *Buildings `/facilities/buildings`, Rooms `/facilities/rooms`* | *`Building/*`, `Room/*`* | *`Parish.usp_Building_Manage`, `usp_Room_Manage`* | 26 | Analyzed | - | - | Delete refused while open requests exist; images under `Doc_BasePath` |
| x.15 | Assets `/view-asset-details`, `/add-asset-details[/:id]` | `BuildingManagement/*Asset*` | `Parish.GetAssetDetails`, `ManageAssetDetails` | *Assets `/facilities/assets`* | *`Asset/*`* | *`Parish.usp_Asset_Manage`* | 27 | Analyzed | - | - | Typed financial columns; uniqueness checked on update too |
| x.16 | Facility request `/view-request-form`, `/add-request-form[/:id]`, `/View-Facility-Request-Detailed-Page/...`, `/View-Facility-Request-Asset-Preview/...` | `BuildingManagement/GetRequestFormDetails`, `SaveRequestFormDetails`, `GetRequestFormDetailsById`, `GetRequestFormAmountDetails`, `DeleteRequestFormDetails` | `Parish.GetRequestFormDetails`, `ManageRequestFormDetails` | *Facility Requests `/facilities/requests`, `/new`, `/:id`* | *`FacilityRequest/GetList`, `Get`, `Save`, `Delete`, `GetAmount`, `GetCatalogue`* | *`Parish.usp_FacilityRequest_Manage`* | 28 | Analyzed | - | - | Conflict = overlapping interval on the same facility, open requests of the parish only, checked on update too; parishioners see their own |
| x.17 | Approve / reject `/approve-reject-form[/:id]` | `BuildingManagement/GetFormDetailsById`, `saveFormDetails` | `Parish.ManageFormDetails` + mail | *Facility Request Approval (action on `/facilities/requests/:id`)* | *`FacilityRequest/Approve`, `Reject`, `Complete`* | *`Parish.usp_FacilityRequest_Manage` 6-8* | 28, approver role (Q5) | Analyzed | - | - | Role enforced on the server; no `IsOccupied` flag; mail through the shared mail service with a template |
| x.18 | Maintenance `/view-maintainance` | `BuildingManagement/*Maintainance*` | `Parish.GetMaintainanceDetails`, `SaveMaintainanceDetails` | *Maintenance `/facilities/maintenance`* | *`FacilityMaintenance/*`* | *`Parish.usp_FacilityMaintenance_Manage`* | 29 | Analyzed | - | - | One facility-type enum for the whole module |
| x.19 | Accounts `/accounts`, `/accounts/add-account`, `/edit-account/:id`, `/view-account/:id` | `Account/*` (6) | `Parish.GetAccountDetails`, `SaveAccountDetails`, `DeleteAccount`, `GetAccountSupportData`, `GetAccountFundDetails` | *Accounts `/accounting/accounts`* | *`Account/*`* | *`Parish.usp_Account_Manage`* | 46 | Analyzed | - | - | Subject to Q6; opening balance typed, balance by summary |
| x.20 | Categories `/categories` | `Category/*` (4) | `Parish.GetCategoryDetails`, `SaveCategoryDetails`, `DeleteCategory` | *Account Categories `/accounting/categories`* | *`AccountCategory/*`* | *`Parish.usp_AccountCategory_Manage`* | 47 | Analyzed | - | - | Q6 |
| x.21 | Funds `/funds` | `Funds/*` (3) | `Parish.GetFundDetails`, `SaveFundDetails` | *Funds `/accounting/funds`* | *`Fund/*`* | *`Parish.usp_Fund_Manage`* | 48 | Analyzed | - | - | Q6; name unique per parish |
| x.22 | Register transaction `/trans-register` | `RegisterTranscation/GetTranscationSupportdata`, `SaveTranscation` | `Parish.FetchTransSupportdata`, `SaveTransactionDetails` | *Transactions `/accounting/transactions/new`* | *`Transaction/GetOptions`, `Transaction/Save`* | *`Parish.usp_Transaction_Manage`* | 49 | Analyzed | - | - | Q6; transfers between accounts implemented with a counterpart; lines table-valued; totals validated |
| x.23 | Transaction summary `/transaction-summary` | `RegisterTranscation/GetTransactionSummary` | `Parish.GetTransactionSummary` | *Transaction Summary `/accounting/transactions`* | *`Transaction/GetList`, `Transaction/GetSummary`* | *`Parish.usp_Transaction_Manage` 5, `usp_Transaction_Summary`* | 85 | Analyzed | - | - | Q6; paged lines plus period totals with opening / closing balance |
| x.24 | Saved payees `/saved-payees`, `/add-payees` (stub) | `Payee/GetPayeeSupportDataById` (`SavePayeeDetailsAsync` never called) | `Parish.GetPayeeSupportDataById`, `SaveAccountPayeeDetails` | *Payees `/accounting/payees`* | *`Payee/*`* | *`Parish.usp_Payee_Manage`* | 54 | Analyzed | - | - | Q6; legacy list shows categories and the save is empty: rebuilt from the field list; bank data encrypted or dropped |
| x.25 | Budget `/view-budget-details`, `/add-budget-details` (stub) | none | none | *Budgets `/accounting/budgets`* | *`Budget/*`* | *`Parish.Budget`, `Parish.BudgetLine`, `usp_Budget_Manage`* | 108 | Analyzed | - | - | Q6: nothing exists in the legacy backend; design from the grid columns (planned / received / pending per category and period) or drop |
| x.26 | Menu rows without a page: `revenue`, `expenses`, `budgets`, `transferring-money`, `accounting-report` | - | - | - | - | - | 50, 51, 52, 53, 55 | Analyzed | - | - | Dropped (dead menu rows); revenue / expense views become filters of x.23 if Q6 keeps accounting |
| x.27 | Survey categories and questions `/view-survey-details`, `/survey-Categories` | `Survey/*` (8) | `Parish.GetSurveyDetails`, `GetSurveySupportDatabyId`, `ManageSurveyCategoryDetails`, `ManageSurveyQuestionDetails` | *Surveys `/church-health/surveys`, `/church-health/surveys/:id/questions`* | *`Survey/*`, `SurveyQuestion/*`* | *`Parish.usp_Survey_Manage`, `usp_SurveyQuestion_Manage`* | 87 | Analyzed | - | - | Options as rows; deleting a survey deletes its questions |
| x.28 | Survey form `/survey-questions` | `Survey/GetSurveyQuestionbyParishId`, `SaveSurveyAnswerDetails` | `Parish.GetSurveyQuestions`, `SaveSurveyAnswer` | *Survey Form `/church-health/surveys/:id/respond`* | *`SurveyResponse/Get`, `SurveyResponse/Save`* | *`Parish.usp_SurveyResponse_Manage`* | 90 | Analyzed | - | - | One response per user per survey (not per lifetime); a results page is new (Q7) |
| x.29 | Audit report `/audit-report` | `AuditReport/GetAuditReportYearly` | `Parish.GetParishAuditRepotYearly` | *Audit Report `/church-health/audit-report`* | *`AuditReport/GetYearly`* | *`Parish.usp_AuditReport_Yearly`* | 88 | Analyzed | - | - | Counts by sacrament date, not record creation date (Q8); depends on the sacrament tables of area C |

## 13. Risks and questions for the owner

- **Q1 Alert provider.** The legacy sends e-mail, SMS and voice through a third-party partner web service with a license key hard-coded in C# and in procedures, and starts two console executables from the web request. Decision needed: keep that provider (then the license goes to user secrets and a provider adapter is written) or choose another e-mail / SMS / voice service. Until decided the sending pipeline is Blocked; the alert pages (compose, list, settings, preferences) can be built against an interface.
- **Q2 Alert preferences.** The legacy page only displays the opt-in flags; they are set by the member / staff save screens of another area. Should the Alert Preferences page become editable (per phone and e-mail), and may a parishioner change his own flags?
- **Q3 Announcements are shared with the Diocese service.** The same table and visibility rule serve both portals (diocese announcements addressed to "Parish" level appear in the parish list). Proposal: one `dbo.Announcement` + `dbo.AnnouncementAudience` owned by a shared script, each service with its own procedure. Confirm, and confirm the legacy rule that only the author (not the pastor) can edit or delete.
- **Q4 Blog / forum moderation and lookups.** The legacy has no moderation, no "report" action and no page to maintain categories and tags. Proposal: a category / tag maintenance page; comments published immediately, with delete rights for the author, pastor and admin; no approval queue unless wanted.
- **Q5 Who approves a facility request.** The legacy enforces nothing and no page links to the approval form. Proposal: Pastor (6), Admin (1) and Staff (7) approve; parishioners (10) only request. Also confirm the conflict rule: whole-day blocking (legacy) or time-interval overlap (proposed), and whether a rejected request frees the dates (legacy: no).
- **Q6 Accounting scope.** The module is an unfinished prototype (empty tables, transfers between accounts not implemented, payees and budgets are stubs, five menu rows without pages). Options: (a) drop accounting from this migration; (b) rebuild the working subset (accounts, categories, funds, transactions, summary) with a proper double-entry design; (c) rebuild everything including payees and budgets from the field lists. Recommendation: (a) or (b); the design cost of (c) is that of a new product.
- **Q7 Survey results.** No legacy page shows the answers. Proposal: a results page per survey (counts per option, text answers list) and one response per user per survey.
- **Q8 Audit report dates.** The legacy counts baptisms, confirmations and matrimonies by the date the record was entered, families by registration date. Proposal: count by the sacrament date. Confirm.
- **Risk: files in public folders.** Every image and newsletter is served anonymously from `wwwroot/Attachments`; alert attachments are stored with the client file name. The new design moves them under `Doc_BasePath` with authenticated download; links embedded in old newsletters or cards will not survive (data is not copied anyway).
- **Risk: hidden data flows.** The alert settings page writes the parish time zone (`ParishDetails.ESTOffset`); a developer e-mail is BCC'd on every e-mail alert; the failed-alert notification is hard-coded to one parish. None of these is reproduced.
