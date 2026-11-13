# Donor inventory B: events, feedback and surveys, reports, groups/organization screens, shared infrastructure

Legacy source: `D:\Catholic soft\Backend\EcoSystem` (read-only analysis, nothing under it was changed).
Slice: DMS part B (MVC controllers EventDetails, FeedbackDetails, GroupInfo, Reports; API controllers DMS_Events, DMS_EventDonation, DMS_Feedback, DMS_Survey, DMS_Report) plus the cross-cutting infrastructure shared by Event and Donor.
Volunteer (VMS) is out of scope and only mentioned where it is wired into a shared object.
Rule applied: where something was not found or could not be proven it says "not found" or "unknown". No password, key, connection string or token value is copied; settings are named only.

Terminology used in this file:
- "MVC" = project `ECOSystem` (ASP.NET Core 2.2 MVC web site, Razor + jQuery, area `DonorManagement`).
- "API" = project `ECOSystem.API` (ASP.NET Core 2.2 Web API, JWT bearer). The browser calls it directly from JavaScript with `Authorization: Bearer <token>`, URL base from session key `DonorAPIurl` (hidden fields `Login_DonorAPIurl`, `Login_token`, `Login_UserId`, `Login_OrgId`, `Login_UserName`, `Login_DMSFilepath` rendered in the layout).
- "Table / Table1 ..." = DataSet table index returned by a stored procedure and serialized to JSON.

---------------------------------------------------------------------------------------------------

## 1 Overview and file list

### 1.1 What the slice is

| Feature | MVC side (page shell) | API side (data) | Belongs to |
|---|---|---|---|
| Donor-side fund-raising "event" admin list/settings/upcoming | EventDetailsController | DMS_EventsController | Donor (reads/writes the `Donor` schema); the events themselves are the EMS events (see 2.1.0) so it is the Donor<->Event link |
| Event donation (make a donation to an event, schedule, commitments, MattMoney hand-off) | none in this slice (page `Make_Donation` is in EndUser, other slice) | DMS_EventDonationController, DMS_EventsController (commitment, donation details) | Donor, payment |
| Feedback to organization / admin reply | FeedbackDetailsController (ViewFeedback, AddFeedback, ViewFAQ, RepliedFeedbackbyAdmin) | DMS_FeedbackController | Donor |
| Surveys (admin builder, default survey, donor answering, results, settings, share by mail) | FeedbackDetailsController (Survey ... DefaultSurvey) | DMS_SurveyController | Donor (event surveys are tied to an event) |
| Reports (donor list, event/org/family/individual donation, failed donation, giving tree, group report, survey reports) | ReportsController | DMS_ReportController | Donor |
| Groups and organization screens | GroupInfoController | served by DMS_MyProfile / DMS_LogIn / DMS_SuperAdmin controllers (other slice A; only the UI and the proc names are recorded here) | Donor |
| Shared infrastructure | Controllers ErrorLog, Organization, MattMoneySettings, UpdatePaymentStatus, Login (auth only), Startup, Framework, DBEngine, API Service/Data base classes | AuthenticationController (JWT) | Event + Donor (+ Volunteer + school products) |

### 1.2 Files read (all under `D:\Catholic soft\Backend\EcoSystem`)

MVC controllers (`ECOSystem\Areas\DonorManagement\Controllers`): EventDetailsController.cs, FeedbackDetailsController.cs, GroupInfoController.cs, ReportsController.cs.
MVC data/models: `Data\EventDetailsRepository.cs`, `Data\ReportsRepository.cs` (empty interface), `Data\FeedbackRepository.cs` (empty), `Models\EventDetails.cs` (EventDetails, ShareEventLink), `Models\GroupDetails.cs`, `Models\Donor_CommonVariables.cs`.
MVC views (`Areas\DonorManagement\Views`):
- EventDetails: EventList, EventSetting, EventShare, UpcomingEvents (4 files).
- FeedbackDetails: AddFeedback, ViewFeedback, ViewFAQ, RepliedFeedbackbyAdmin, Survey, Survey_bkp (backup, not routed), SurveySetting, AdminSurvey, DefaultSurvey, DonorSurvey, DonorSurveyDetails, DonorSurveyQuestionDetails, EndUserSurveyDetails, ShareSurveyDetails, SurveyQuestionDetails (15 files).
- GroupInfo: AddGroups, GroupList, OrganizationAdd, OrganizationView (4 files).
- Reports: DonorReport, EventDonationSummary, OrganizationDonationSummary, FamilyDonation, IndividualDonation, FailedDonation, GivingTree, NewTreeView, GroupDetailsReport, SurveyReportDetails, DefaultSurveyReport (11 files).
- Shared partials: `_EventInfo`, `_EventCSS`, `_EventJS`, `_SurveyInfo` (not opened in detail, only referenced).
Client scripts (`ECOSystem\wwwroot\assets\js`): CommonFunction.js, Exports.js (located, export logic read via report-individual-donor-list.js copy), `scripts\pages\` admin-events, event-share-donors, events, explore-event, event-donation, feedback-add, feedback-replied, Survey, DonorSurvey, survey-report, default-survey-report, report-individual-donor-list, report-event-donation-summary, report-org-donation-summary, report-family-donation, report-individual-donation, groupdonor-report, group-add (89 KB, read by search of functions/URLs/messages, not line by line), organization-add; `scripts\validation\` event-details, add-feedback, feedback-replied, survey-validation, my-group.
API controllers (`ECOSystem.API\Controllers`): DMS_EventsController, DMS_EventDonationController, DMS_FeedbackController, DMS_SurveyController, DMS_ReportController, AuthenticationController (token issue, read for the auth section).
API data (`ECOSystem.API\Data`): DMS_IEventRepository, DMS_IEventDonationRepository, DMS_IFeedbackRepository, DMS_ISurveyRepository, DMS_IReportRepository, MailService, SettingConfiguration, SISSessionRepository, plus proc-name scan of DMS_IMyProfile, IDMS_LogInRepository, DMS_ISuperAdminRepository, DonorDetailsRepository.
API models: DMS_CommonVariables.cs (parameter names + `DMS_Routings`), DMS_Donor.cs (DTOs), Event.cs/Groups.cs scanned.
Shared: `ECOSystem.Framework` (CommonURLRouting.cs, CommonVariable.cs, CommonMethods.cs, EnumCommand.cs, DataValueBase.cs, ResultArgs.cs, MessageCatalog.cs, Helper\*, Extension\*), `ECOSystem.DBEngine\SQLServerHandler.cs`, `ECOSystem.Common` (only an empty csproj), API `Service\AuthenticateService.cs`, MVC `Startup.cs`, API `Startup.cs`, MVC `Controllers\ErrorLogController.cs`, `OrganizationController.cs`, `MattMoneySettings.cs`, `UpdatePaymentStatus.cs`, `LoginController.cs` (auth parts only), `appsettings.json` (both, key names only), `wwwroot\AppData\ConfigurationSettings.json` (key names only).
Stored procedure bodies: NOT AVAILABLE (45 procedures used). There is no `.sql` file anywhere under `D:\Catholic soft` (searched recursively, 0 files). Every proc below is known only by name, parameters passed and how the result is consumed. Result shapes are inferred from the JavaScript that reads them.

### 1.3 Counts

| Item | Count |
|---|---|
| MVC actions in the four controllers | 48 (EventDetails 11, FeedbackDetails 18, GroupInfo 6, Reports 13) |
| MVC views found | 34 routed + 1 backup (Survey_bkp) |
| MVC actions with no view file found | 6 (EventAdd, Events, EventDetailsView, DonationListReport, OrganizationDetailsReport, GroupListView) |
| API actions in the five controllers | 58 (53 routed endpoints + 5 empty `Index` view actions) |
| Distinct stored procedures called by the slice | 45 (46 counting one declared but unused, `Donor.GetDonorProfile`); list in section 4 |
| Inline SQL statements in the slice | 5 (one belongs to the group login code) |
| Shared-infrastructure items documented | 24 (section 3) |

---------------------------------------------------------------------------------------------------

## 2 Features

### 2.0 Conventions common to every screen of this slice (read once)

| Topic | Fact |
|---|---|
| Routing | Each MVC action has `[Area("DonorManagement")]` and `[Route(URLRouting.DonorDetails.X)]` with a lower-case, area-less path (example `event-list`). The routes are constants in `ECOSystem.Framework\CommonURLRouting.cs` class `URLRouting.DonorDetails`. No verb attribute: every MVC action answers any verb (GET and POST). |
| Authorization (MVC) | No `[Authorize]` and no server-side session check on any MVC action. The only guard is client JavaScript: `CheckUserIDSession()` (CommonFunction.js) POSTs `Login/CheckUserIDSession`, which returns `Success=false` when session key `UserId` is empty, then toasts "Session is expired. Please Sign In again" and redirects to `/Login/Index` after 2.5 s. A direct request to any page or any action such as `SaveEventDetails` works without a session. |
| Authorization (API) | Every API controller in the slice has `[Authorize(AuthenticationSchemes = JwtBearer)]` and `[EnableCors("AllowOrigin")]`. The JWT carries only the user name claim and expires after 1 hour. No role, org or user-id claim is read by any action: `DonorId`, `OrgId`, `OrganizationId`, `UserId`, `CreatedBy`, `RespondedBy` all come from query string or body, so any signed-in user can act as any donor or organization (IDOR). |
| Layout | `_Layout` (set per view) which resolves to the layout in session key `CurrentLayout` (menu DMS, VMS, EMS, EndUser, SuperAdmin) else falls back to `_LayoutVMS`. `DefaultSurvey`, `DefaultSurveyReport` use `_LayoutSuperAdmin`. `GroupDetailsReport` has its Layout line commented out, so it uses `_ViewStart` (session layout or the VMS fallback). `OrganizationAdd` uses `_LayoutEndUser`. |
| Page loader | `<partial name="_PageLoader" />` on reports and Survey page. |
| Messages | Toasts through `ShowToastr(message, title, type)` (toastr). Server-side toasts via `TempData["ToastrMessage"]` built from `MessageCatalog.ToastrStyle.Toastr_Style` with text from `MessageCatalog.Messages` ("Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", "Unable to save the information.", "Unable to update the information.", "Unable to delete the information.") and title `MessageTitle.EventDetails` = "Event Details". API returns the status codes of `APIResponseCode` as plain strings: Success "200", Failed "203" (others defined: 201, 202, 204, 205, 206, 304, 400, 401, 403, 404, 422, 500). The UI maps "200" to a hard-coded success toast. |
| JSON from API | Two styles: (a) `Json(JsonConvert.SerializeObject(dataSet))` = a JSON string inside JSON, client does `jQuery.parseJSON(response)` and reads `Table`, `Table1` (PascalCase column names); (b) `Json(dataTable)` or `Json(dataSet)` = camelCase (`table`, `table1`, `eventID`). Mixed per endpoint, noted below. |
| Grids | Client-side jQuery DataTables (sorting, search, paging done in the browser on the full result). Typical page settings: lengthMenu 25/50/75/All, pageLength 25, scrollX, paginate icons. There is no server paging anywhere. |
| Export | Client-side only (Exports.js / `page.Exports(title,type,IsLandscape,paging)`): type 1 = print in a new window, 2 = Excel (HTML table posted as `data:application/vnd.ms-excel;base64`, file name = title, no extension), 3 = Word (`data:application/vnd.ms-word`, `.doc`). `paging=0` means do not expand the grid first. Elements `#ExportHtml`/`#export-content` are cloned and `noprint`, `dataTables_*` parts removed. No server-side export and no PDF in this slice. |
| Number/date format | `formatter.format(x)` (USD currency, defined in layout JS), dates `mm/dd/yyyy` through pickadate (`selectYears 200`), `dateformat()` helper, phone formatted `(xxx) xxx-xxxx` when exactly 10 digits (`ExactPhoneFormat`). |
| Title Case labels | Legacy labels are mixed case ("Donor list", "Feedback description"); the new system must apply Title Case. |

---------------------------------------------------------------------------------------------------

### 2.1 Events (EventDetailsController, DMS_EventsController, DMS_EventDonationController)

#### 2.1.0 What an "event" is here (important dependency)

- The donor-facing event cards (`events.js`, `explore-event.js`) show images from `Attachment/EcoSystem/EMSCoverImage/`, sponsor logos (`EMSSponsorlogo`), gallery, "No of volunteers required", status and Mattmoney organization id. These come from the EMS (Event Management System) event tables via `Donor.GetEventInformation` / `Donor.GetExploreEventDetails`. So a Donor event = an EMS event with a fund-raising goal.
- The legacy DMS event editor (`event-add`) writes `Donor.SaveEventDetails` with fixed ids (see defect DEF-B.1); it is a second, older event model (columns Name, Image, Link, Goal, Description, Venue, Startdate, EndDate). No view file for it exists in the folder.
- Flags that the Event side must expose to Donor: `IsShow` (show raised amount), `IsFundRaisingEvent`, `IsKind` (in-kind gifts), `IsEventSurvey` (event survey vs default survey), `IsGlobalShareEvent`, `IsShowVolunteer`, `MMOrgId`/`mmOrganizationId` (Mattmoney org linked to the event's organization), `FundRaisingAmount` (goal), `Amount` (raised), `DonorCount`.

#### 2.1.1 EventDetailsController (MVC)

| # | Action | Route (URLRouting.DonorDetails) | Verb | View | Purpose |
|---|---|---|---|---|---|
| E1 | EventList(string StartDate="", string EndDate="", int ddlstatus=0) | `event-list` | any | EventDetails/EventList | Admin list of events with funds raised. Stores StartDate/EndDate ("-1" when empty) and ddlstatus in TempData; the view pre-fills the pickers from them. |
| E2 | EventAdd(int EventID) | `event-add` | any | **EventAdd.cshtml not found** (runtime error "view not found") | EventID>0: calls `Donor.GetEventDetails` (ActionID=1, EventID) into `EventDetails.EventList`, first row to `_EventDetails`, TempData IsAdd=EventID; else IsAdd=0. Fields can only be inferred from the model and SaveEventDetails: Event Name, Link, Goal (decimal), Venue, Description, Start date, End date, Event image (+ hidden ExistImageName). |
| E3 | Events() | `events` | any | **Events.cshtml not found in DonorManagement** (an unrelated `Areas\EMS\Views\Event\Events.cshtml` exists) | empty action. |
| E4 | EventDetailsView() | `event-details` | any | **view not found** | empty action. |
| E5 | UpcomingEvents() | `upcoming-events` | any | EventDetails/UpcomingEvents | empty action, data loaded by JS. |
| E6 | SaveEventDetails(EventDetails ObjeventDetails, int IsAdd) | none (convention `/DonorManagement/EventDetails/SaveEventDetails`) | any | redirect to EventList | Insert or update an event (ActionID 0 add, 1 update). Reads StartDate, EndDate, EventImage (falls back to ExistImageName), EventDescription from Request.Form. TempData toast "Saved/Updated Successfully." or "Unable to save/update the information." with title "Event Details". |
| E7 | DeleteEventDetails(int EventID) | none | any (GET link) | redirect to EventList | Calls `Donor.GetEventDetails` with ActionID=2, EventID, SearchByID=0 (the "get" proc doubles as delete). Toast "Deleted Successfully." / "Unable to delete the information.". |
| E8 | UploadFiles(string FileName) | none | any (multipart) | JSON | Saves every uploaded file through SaveUniqueFile; returns an always-empty string (variable `Saint_Image` is never assigned, `FNames` unused). |
| E9 | SaveUniqueFile(IFormFile) (public, therefore also routable) | none | any | string | Writes to `{ApplicationFilePath:StaticFilePath}\Attachment\Donor\EventImages\{original file name}` (creates folder; overwrites same name; the "_OLD" rename block is commented out). Returns the original file name. |
| E10 | EventShare() | `event-share` | any | EventDetails/EventShare | empty action. |
| E11 | EventSetting() | `eventsetting` | any | EventDetails/EventSetting | empty action, data by JS. |

Data access (MVC, `EventDetailsRepository`): `GetEventDetailsByID` and `GetEventList` call proc `Donor.GetEventDetails` (FetchData, DataTable, StoredProcedure); `SaveEventDetails` calls `Donor.SaveEventDetails` (ExecuteCommand). Row mapping for GetEventDetailsByID: EventID, Name, Startdate, EndDate, Image, Link, Goal, Description, Venue.

SaveEventDetails parameters (names from `Donor_CommonVariables`/MVC variables): ActionID (Int16), EventID (Int16 - note: narrower than the int in the model), EventName (Varchar), EventImage, EventLink, EventGoal (Decimal), Description, Startdatetime (String), Enddatetime (String), Venue, PostedByOrg, PostedByUserID, EventCreatedBy, UpdatedBy. Server-side validation: none (no model validation, no required check, no length check, no date-order check, no goal range check). Permissions: none.

Hard-coded values (defect): PostedByOrg = 8931, PostedByUserID = 130721, EventCreatedBy = 1, UpdatedBy = 130721 (the session org/user are ignored).

#### 2.1.2 Screen E1: Event List (`event-list`, EventList.cshtml)

- Page title "Event Details", heading `<h6>Event Details</h6>`. `@model DataTable` is declared but no model is passed.
- Filter form `#event-details`:

| Label | Control id | Type | Required | Source / values | Default |
|---|---|---|---|---|---|
| Event Status | ddlstatusid | select2 single | no | static: All(-1), Active(2), Completed(3), Planning(1), Suspended(4) (Table1 StatusId/EventStatus from the API is read but the append is commented out) | All |
| Start Date | startdate | text, pickadate `mm/dd/yyyy` | no (jQuery rules in event-details.js target another form id `#event-from`, so nothing is enforced) | TempData StartDate or API `DefaultStartDate` | filled from first response |
| End Date | enddate | text, pickadate | no | TempData EndDate or API `DefaultEndDate` | filled from first response |
| button Filter | - | calls `BindEventList()` | | | |

- Behaviour: on ready `CheckUserIDSession()`, select2 init, restores filter from TempData (raw `@TempData[...]` is written into the JavaScript without encoding), then `BindEventList()`.
- `BindEventList()` (admin-events.js): `$(form).valid()`; client check `new Date(start) > new Date(end)` then warning toast "End Date can not be less than Start Date." (title "Event Details"); else GET `GetEventListByAdmin` {OrganizationId = Login_OrgId, StatusId, StartDate, EndDate}.
- Grid `#tblEventList` (client DataTable: scrollY 350px, scrollX, paging off, fixedColumns left 1, fixedHeader, default sort enabled, no search box customisation):

| Column | Source field (Table) | Note |
|---|---|---|
| Event Name | EventName | link `/event-info?EventId={EventId}&Isfromadmin=1` (donor-facing event page, other slice) |
| In Kind Gifts | IsKind | "Yes" or "-" |
| Target Amount | FundRaisingAmount | currency, right aligned |
| Overall Funds Raised | FundsRaisd (sic) | currency; CSS class `Exceed` (green) when FundRaisingAmount <= FundsRaisd and FundRaisingAmount != 0 |
| Posted On | CreatedOn | text as returned |
| Donor Count | DonorCount | |
| Start Date | StartDate | |
| End Date | EndDate | |
| Venue | Venue | |

- No row actions, no buttons beyond Filter; no export; `Table.length == 0` leaves an empty grid.
- Data: API `GetEventListByAdmin` -> `Donor.GetEventDetailsByDonorAdmin(OrganizationId int, StatusId int, StartDate date (null when empty), EndDate date (null when empty))` -> DataSet: Table (event rows incl. DefaultStartDate/DefaultEndDate) and Table1 (StatusId, EventStatus).
- Business rules visible: the "Active/Completed/Planning/Suspended" status codes 1 to 4 (code 5 and 7 appear in a commented filter, meaning more statuses exist in `Table1`), date range defaults come from the database.

#### 2.1.3 Screen E5: Upcoming Events (`upcoming-events`, UpcomingEvents.cshtml)

- Heading "Upcoming Events". Table `#tblupcomingevents`, columns: Action (view icon), Event Name, Goal (right), Raised (right), Event Date.
- Load: `$(document).ready` calls `GetUpcomingEventList()()` (double call, defect: TypeError after the Ajax is already sent, harmless but wrong). GET `get-upcoming-event-details` {OrgId = Login_OrgId}; response is a JSON array (camelCase) with eventID, eventName, fundRaisingAmount, amount, startDate. View link: `/event-info?EventId={eventID}&Isfromadmin=1 &IsfromDashboard=1` (stray space in query string). Empty list empties the body; no "no data" message. On any exception in the success handler, the page calls API `exceptionhandle` (DMS_LogIn controller, passes the exception object).
- Data: `Donor.GetUpComingEventDetails(OrgId)`, DataTable. API action `GetUpcomingEventDetails` returns `Json(resultArgs.DataSource.Table)` and is not null-safe (NullReference if the proc fails).

#### 2.1.4 Screen E11: Event Settings (`eventsetting`, EventSetting.cshtml)

- Heading "Event Settings". Table `#tblEvents`, columns: Event Name, Show Raised Amount, Event Survey / Default Survey. Buttons: Update (`UpdateEventFundstatus()`), Cancel (`BackToDashboard()` -> `/admin-dashboard?Name=Admin`). If no events, a "No data available in table" row is shown and both buttons are hidden.
- Load: GET `GetAllevents` {OrgId = Login_OrgId} -> `Donor.GetEventInfo(OrgId, ActionId=2)` DataSet; Table rows: EventName, EventID, IsShow, Id (survey setting row id), IsEventSurvey.
- Each row has two toggle switches (checkbox hidden): Show/Hide raised amount (checked when IsShow == 0, label "Show"/"Hide") and Event/Default survey (checked when IsEventSurvey == 0, label "Event"/"Default"). Value convention: `0` = Show / Event survey, `1` = Hide / Default survey (inverted flags).
- Update: GET `SaveEventFundstatus` {OrgId, ActionId=3, Eventlist = "id,id,...", Eventstatus = "0,1,...", Surveystatus = "0,1,..."} (comma-terminated lists, trimmed server-side only when ActionId==3). "200" -> toast "Updated Successfully." (title "Event Settings") else "Updated Failed." (error).
- Data: `Donor.UpdateEventFundStatus(OrgId, ActionId, Eventlist varchar, Eventstatus varchar, Surveystatus varchar)` via FetchDataAsync(DataSet) (the DataSet is ignored; success = no exception). A state-changing call is made with GET (defect). The survey lists are positional only (no ids), so ordering must match.
- Validation server side: none. Permission: any authenticated token for any `OrgId`.

#### 2.1.5 Screen E10: Event Share / Invite Donors (`event-share`, EventShare.cshtml)

- Heading "Invite Donors", breadcrumb "Donor Management > Event Details > Invite Donors". Fields: Email (type email, id txtemail, label marked required with a star), button Add Member, table `#Usertable` (Action, Email). Buttons Invite (submit), Cancel (empty href).
- JS `event-share-donors.js`: `AddMember()` validates by regex `^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9-]+(?:\.[a-zA-Z0-9-]+)*$`, appends a row with a delete icon whose handler only shows a confirmation call `sweetAlertConfirm('Deleted Successfully.','Donor','Are you sure to delete?',...)` (does not remove the row), invalid email is silently ignored, duplicates are allowed, DataTable re-init.
- The form has `action="javascript:void(0)"` and no submit code: **Invite does nothing**. The page is an unfinished prototype. Real event sharing is done on the donor Events page (see 2.1.7).

#### 2.1.6 API DMS_EventsController

| # | Action | Route | Verb | Parameters | Proc / SQL | Result and notes |
|---|---|---|---|---|---|---|
| A1 | Index | none | any | | view `DMS_Events/Index` | no view in project; unused |
| A2 | AddWishList | `~/AddWishList` | GET | DonorId int, EventId int | `[Donor].[SaveWishList]` (FetchDataAsync DataTable) | Returns the serialized table. UI treats a non-empty table as "Already Added to Wishlist." (warning) else "Added to Wishlist." (success), title "Events". Callers: events.js `AddtoCart`, explore-event.js `AddtoWishlist`. |
| A3 | GetEventListByAdmin | `~/GetEventListByAdmin` | GET | OrganizationId, StatusId, StartDate, EndDate (strings, empty -> null, typed Date) | `[Donor].[GetEventDetailsByDonorAdmin]` (DataSet) | JSON string of DataSet. Caller admin-events.js (E1). |
| A4 | GetEventInformation | `~/GetEventInformation` | GET | DonorId, ActionId | `[Donor].[GetEventInformation]` (DataSet) | Table: events of subscribed organizations (EventId, OrganizationId, EventName, EventDescription, EventImage comma list, Goal, Raised, IsShow, MMOrgId, IsDMSAccess, IsGlobalShareEvent, IsShowVolunteer, status); Table1: organizations (OrgID, OrgName). Caller events.js `EventListBinding` with ActionId=1. |
| A5 | GetGroupsByEvent | `~/GetGroupsByEvent` | GET | DonorId, ActionId, EventId | **calls repository GetGroupsByEvent which runs `[Donor].[SaveSharedEventsViaGroup]`** (same proc as A6, mode by ActionId) | Table: GroupId, GroupName, IsFamilyGroup. UI passes ActionId=1. |
| A6 | SaveSharedEventsViaGroup | `~/SaveSharedEventsViaGroup` | GET | GroupInfo = JSON {DonorId, ActionId (2), EventId, GroupIds string[], Description} | `[Donor].[SaveSharedEventsViaGroup]` (DataSet) with DonorId, ActionId, EventId, GroupId (comma list), Description | Table rows GroupName + EventSharedSuccess (1 shared, else already shared). `GroupIds` null -> NullReference outside the try (500). State change by GET. |
| A7 | GetExploreEventDetails | `~/get-explore-event-details` | GET | EventId (default 0), DonorId (unused) | `[Donor].[GetExploreEventDetails]` (DataSet, sync) | `EventExplore { EventDetails, EventSponsorDetails, EventGallery }` = Tables[0..2], camelCase JSON; throws if the proc returns fewer than 3 tables (caught, returns empty object). Caller explore-event.js (page `event-info`, other slice). |
| A8 | GetUpcomingEventDetails | `~/get-upcoming-event-details` | GET | OrgId | `[Donor].[GetUpComingEventDetails]` (DataTable) | see E5. |
| A9 | GetDetailsforDonation | `~/GetDetailsforDonation` | GET | DonorId, EventId, OrgId (default 0) | `[Donor].[GetDetailsforDonation]` (DataSet) | data for Make Donation page (groups, in-kind items, categories; shape unknown, consumed by event-donation.js line 34). |
| A10 | SaveCommittment | `~/save-committment` | POST (body JSON `SaveCommittments`) | DonorId, EventId, DonatedDonorId, DonatedByGroup, DonorTypeId, CommitmentIds, CommittedQuantitys, ItemIds, CommittedDates (all CSV strings) | `[Donor].[SaveCommittments]` (ExecuteCommandAsync) with CommitmentId (trimmed CSV), EventId, DonorTypeId and DonatedByGroup (**untrimmed**), DonatedDonorId, ItemId, CommittedQuantity, CommittedOn | Returns "200"/"203". In-kind commitment by a donor. UI: "Saved Successfully." then redirect `/my-committments`; "Committed quantity can not be empty or 0." warning (client). `DonorId` of the body is not passed to the proc (the proc must take donor from `DonatedDonorId`). Any null CSV property -> NullReference (caught, empty response). |
| A11 | GetAllevents | `~/GetAllevents` | GET | OrgId | `[Donor].[GetEventInfo]` (DataSet) with OrgId, ActionId=2 (hard-coded) | see E11. |
| A12 | SaveEventFundstatus | `~/SaveEventFundstatus` | GET | OrgId, ActionId, Eventlist, Eventstatus, Surveystatus | `[Donor].[UpdateEventFundStatus]` | "200"/"203". `Eventlist` etc. are dereferenced only when ActionId==3. |

Repository interface also declares `CheckDonorExistWithEmails` (proc `[Donor].[CheckDonorExistWithEmails]`) which this controller does not use (used by the API route `checkexists-donor` in another controller; note that the DMS_LogIn repository maps the same route to a `dbo.UserPasswordUpdation` call, which looks like a copy-paste mistake).

#### 2.1.7 Donor-facing screens that use these APIs (UI owned by slice A, behaviour recorded here because the API is in this slice)

Events page (`event`, events.js):
- On load `EventListBinding()` calls GetEventInformation ActionId=1. Cards are grouped by organization (Table1.OrgName heading). Per card: image carousel (comma list of images from `{DMSFilepath}/Attachment/EcoSystem/EMSCoverImage/`), Goal, Raised and a percentage progress bar only when `IsShow == 1` (percentage capped at 100, 0 when both Raised and Goal are 0), name, description, actions: View (`/event-info?EventId&MMOrgId`), Donate (`/donation?eventid&MMOrgId&EventImage`, enabled only when `IsDMSAccess == 1` and `MMOrgId` is set), Interested (add to wishlist) and Share (only when `IsMobileAppUser == 0`), Volunteer link (`/vmsadmin-dashboard?Name=Volunteer`, only when `IsShowVolunteer == 1` and `status == 1`).
- Share panel: Facebook and Twitter use `DonorManagement/EndUser/GetEncryptedLink`, email uses `DonorManagement/EndUser/ShareEventsToEmail` (MVC EndUser controller, slice A; `ShareEventLink` model: organizationid, subject, date, converdate, EventId, link, emails, content, description, sharedtype, sharedby, Sharedthrough). Share via group: `GetGroupsByEvent` then `SaveSharedEventsViaGroup`, requires group list and description; toasts list groups already shared (warning) and newly shared (success).
- `GetDonorExistWithEmails` calls `checkexists-donor` (Emails).

Make Donation (`donation`, event-donation.js) - page in EndUser, API in 2.1.8:
- Donation frequency select: 1 One Time (Immediate), 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually; payment type 1 Individual / 2 Group; minimum amount $1.00 ("Please enter a minimum of $1.00 for your donations." / "Please select valid date range." warnings).
- Recurring validation (client only, `ValidateRecurringdates`): Weekly needs Authorized-until >= effective-from + 6 days; Monthly >= + 1 month; Annually >= + 1 year (the annual branch reads the monthly field `#txtauthorizedmonth`, defect). Frequencies 1 and 2 skip the check.
- Save: GET `save-donation-details` {DonationInfo JSON}; response `"200$<token or -99>"`; for one-time/immediate or when "change setting" is ticked the browser is redirected to `{MMAPIurl}profile?AccessToken=...` (payment gateway page).
- After a donation, a post-donation event survey is shown (`fetch-admin-survey`, `save-donor-survey`), skip goes to `event`.

#### 2.1.8 API DMS_EventDonationController

| # | Action | Route | Verb | Parameters | Proc / SQL | Behaviour |
|---|---|---|---|---|---|---|
| D1 | Index | none | any | | view | unused |
| D2 | GetEventInfo | `~/get-event-info` | GET | EventId, UserId=0, OrgId=0 | `[Donor].[GetEventInfo]` (DataTable) with OrgId, EventId, UserId | Event header data for Make Donation page; returns serialized table. |
| D3 | GetDonationInfo | `~/get-donation-info` | GET | TransactionId | `[Donor].[EditRecurringTransaction]` (DataSet) | Loads an existing recurring donation for editing. |
| D4 | SaveDonationDetails | `~/save-donation-details` | GET | DonationInfo JSON (`EventDonationInformation`: TransactionId, EventId, DonorTypeId, DonatedBy, DonorId, DonationFequency, Amount, EffectiveFrom, TransactionOn, AuthorizedUntil, RecurringDate, RecurringDays, PrayerIntention, PrayerIntentionId, OrgId, OrgDonationCategoryId, Id, IsChangeAccount, IsRecurring, RedirectUrl, MMUserId, MM_OgdId, SharedEvent_GroupId) | `[Donor].[SaveDonationDetails]` (scalar = new donation id), params OrgId, EventId, DonorTypeId, DonorId, DonatedBy, DonationFequency, Amount, RecurringDate, EffectiveFrom, AuthorizedUntil, TransactionOn, RecurringDays, PrayerIntention, OrgDonationCategoryId, SharedEventGroup | After saving, POSTs to the payment service `{AppSettings:MMAPIurl}api/MMPayment/MMAccessToken?OrgId={MM_OgdId}&Amount&Id={donationId}&IsChangeAccount&IsRecurring&RedirectUrl&MMUserId` (RestSharp, no timeout, query values not URL-encoded), logs the request object, and returns `"200$" + ResultDetail` (the gateway access token / redirect token) or `"203$-99"`. EffectiveFrom for non-weekly = `Month/RecurringDate/Year` built from the posted date; weekly uses the posted date. The donation row is committed before the gateway call; a gateway failure leaves an orphan unpaid row. Amount, dates and ids are trusted from the client; Amount is not range-checked on the server. |
| D5 | UpdateEcheckPaymentDetails | `~/update-echeck-payment` | any | PaymentId int, RefId, FuzeId, Amount float, AccountType | `[Donor].[UpdatePaymentInfo]` (scalar via sync FetchData inside an async method) with DonationId, RefId, FuzeId, TotalAmount, AccountType | Gateway callback. No UI caller found. Returns `Json(Response)` where `Response` is the controller's HttpResponse object (not a string, serialization of the HttpResponse, defect). All params typed Int64 while FuzeId, AccountType are strings. |
| D6 | UpdateDonationDetails | `~/Update-donation-details` | GET | DonationInfo JSON | inline SQL `DELETE FROM Donor.Donations WHERE CONVERT(VARCHAR,TransactionOn,101) >= CONVERT(VARCHAR,GETDATE(),101) AND FuzeId IS NULL AND ACHTransactionRefId IS NULL AND RecurringTransactionId = {TransactionId}` then `[Donor].[SaveDonationDetails]` | Editing a recurring donation = delete all future, unprocessed scheduled rows then save the new schedule, not in a transaction (a failed save loses the schedule). String concatenation of TransactionId (int, so not injectable), varchar date comparison (not SARGable). Returns `"200$" + donationId` or `"203$-99"`; there is no payment call here. |
| D7 | AddMMAccount | `~/add-mmaccount-info` | GET | MMAccountInfo JSON (`MMAccount`: OrgID, Id, IsRecurring, RedirectUrl, Email, MMUserId, MMUserUpdateUrl) | none (REST call) | POSTs `{MMAPIurl}api/MMPayment/MMAccessToken?OrgID&Id&IsRecurring&RedirectUrl&Email&MMUserId` and returns `ResultDetail`. Caller AddtoWishlist page (donor sets up payment account). Query values not encoded. |

Repository `GetEventDetails` (proc `[Donor].[GetDonorProfile]`) is declared and not used by any controller.

---------------------------------------------------------------------------------------------------

### 2.2 Feedback (FeedbackDetailsController views + DMS_FeedbackController)

#### 2.2.1 MVC actions (feedback part)

| # | Action | Route | View | Notes |
|---|---|---|---|---|
| F1 | ViewFeedback | `feedback-list` | ViewFeedback | **static mock page**: hard-coded rows dated 03/17/2021, hard-coded FAQ modal; type select (2 Appreciation, 3 Complaint) toggles rows with CSS. No API call. Not the real list. |
| F2 | AddFeedback | `feedback-add` | AddFeedback | Real page: donor adds feedback and sees own feedback list. |
| F3 | ViewFAQ | `faq` | ViewFAQ | **static**: three hard-coded Q and A items; tab buttons Add Feedback and FAQ List. |
| F4 | RepliedFeedbackbyAdmin | `feedback-reply` | RepliedFeedbackbyAdmin | Admin reads feedback per donor and replies. |

#### 2.2.2 Screen F2: Add Feedback (`feedback-add`)

| Label | Control | Type | Required | Length / pattern | Source |
|---|---|---|---|---|---|
| Organization's | ddlOrganization (name ddlOrganization) | select2 | yes (jQuery validate required) | | API `getfeedback-donor` ActionId=1 `Table2` (OrgID, OrgName), first option "(Select)" |
| Events | ddlEvents | select2 | no | | `getfeedback-donor` ActionId=2 with OrgId -> `Table` (EventId, EventName), first option "(Select)" value -1; reloaded on organization change (`GetEventsByOrg`, runs only when org id >= 0) |
| Feedback Type | ddlFeedbackType | select2 | no | | static: 1 Appreciation, 2 Improvement, 3 Positive notes |
| Feedback description | txtfeedback | textarea 8 rows | yes | max 500 characters enforced on keyup by truncation, live counter "You have N characters remaining" (red when <= 25) | |

- Buttons: Save (`SaveFeedback()`), Cancel (`/user-dashboard`). Required star legend "* indicates a required field".
- Save: validates `#add-feedback`; GET `savefeedback-donor` {ActionId=1, DonorId=Login_UserId, Feedback, Feedbacktype, OrgId, EventId}; on "200": clears fields, toast "Saved Successfully." (title "Feedback"), after 1 s reloads the list and opens the accordion of that organization; else "Saved Failed." (error). Note the Save also sets Feedback type and Events to '' after save, and EventId can be -1 (meaning none).
- List below the form (`GetFeedbackonDonor`): accordion per organization showing "OrgName  Responded/TotalFeedback"; each feedback: "{Type} added by {user} on {PostedOn}", Event name, Feedback text, then either "Reply yet to come." or Reply text + "Replied by {RespondedBy} on {RespondedOn}". Tables used: Table (OrgID, OrgName, Responded, TotalFeedback), Table1 (OrgID, FeedBackType, PostedOn, EventName, FeedBack, Response, RespondedBy, RespondedOn), Table2 (organizations list). Empty -> "No feedback found.".
- Feedback text and names are concatenated into HTML without encoding (stored XSS, see defects).

#### 2.2.3 Screen F4: Feedback replies for admin (`feedback-reply`)

- Filters: Donor list (ddlDonors, from Table3 DonorId/DonorName with "All"), Events (ddlEvents, Table1 EventId/EventName with "All"), Feedback Type (-1 All, 1 Appreciation, 2 Improvement, 3 Positive notes), Start Date, End Date (pickadate; end date defaults to today; Start date also set to today on start), button Filter (`GetFeedbackonAdmin()`), first load without filter.
- Validation: if StartDate is set and `new Date(start) > new Date(end)` toast "End Date can not be less than Start Date." (warning, title "Feedback"). Also the start-date onClose pushes end date forward.
- Display: when donor = All, collapsible card per donor (`Table`: DonorId, DonorName, Responded, TotalFeedback) with feedback items of `Table2` (DonorId, FeedBackType, PostedBy, PostedOn, EventName, FeedBack, Response, RespondedBy, RespondedOn, FeedbackId); defaults `Table4[0].StartDate/EndDate`. Unanswered item shows a reply icon; clicking reveals a textarea (max 500, counter) and a Reply button.
- Reply: jQuery rule `txtreplyfeedback` required; GET `savefeedback-donoradmin` {RespondedBy = Login_UserId, ResponseByAdmin, FeedbackId}; "200" -> "Replied Successfully." (success, title "Feedback"), reload after 1 s; else "Replied Failed.".
- Replying to an already replied feedback is not offered in the UI; the server does not check it.

#### 2.2.4 API DMS_FeedbackController

| # | Action | Route | Verb | Parameters | Proc | Notes |
|---|---|---|---|---|---|---|
| FB1 | SaveFeedbackByDonor | `~/savefeedback-donor` | GET | ActionId, DonorId, Feedback, Feedbacktype, OrgId, EventId | `[Donor].[GetFeedbackOnDonor]` via ExecuteCommandAsync (params ActionId, DonorId, Feedback, FeedbackTypeId, OrgId, EventId) | The **same proc** is the list proc (FB2). The UI sends ActionId=1 for both save and list, so the proc must branch on the presence of @Feedback (unknown, bodies not available). Returns "200"/"203". No length check (500 is client-only), no allowed-type check. |
| FB2 | GetFeedbackByDonor | `~/getfeedback-donor` | GET | DonorId, ActionId, OrgId | `[Donor].[GetFeedbackOnDonor]` (DataSet) | ActionId 1 = donor's feedback lists (Table, Table1, Table2), ActionId 2 = events of an org (Table). |
| FB3 | GetFeedbackByDonorAdmin | `~/getfeedback-donoradmin` | GET | DonorId, OrganizationId, EventId, FeedbackTypeId, StartDate, EndDate | `[Donor].[GetFeedbackOnDonorAdmin]` (DataSet) | Tables 0..4 as in 2.2.3. Dates typed Date and passed even when empty. |
| FB4 | SaveFeedbackByAdmin | `~/savefeedback-donoradmin` | GET | RespondedBy, FeedbackId, ResponseByAdmin | **repository `GetFeedbackByDonorAdmin` = `[Donor].[GetFeedbackOnDonorAdmin]`** with FeedbackId, ResponseByAdmin, RespondedBy (RespondedBy typed Varchar) | Reply is the read proc invoked with different parameters (proc branches by parameters; unknown). `result.Success` is true when no exception. State change by GET. |

---------------------------------------------------------------------------------------------------

### 2.3 Surveys (FeedbackDetailsController views + DMS_SurveyController)

Concepts: an admin creates a survey (event survey tied to one event, or a platform-wide "default survey" created by a super admin with OrgId 0 and EventId 0). Questions are of three types: 1 Textbox, 2 Single Choice, 3 Multiple Choice; options are one string joined by `$`. A donor answers after a donation to an event or from "Donor Survey" list. Settings per organization decide whether the default survey and/or event survey is enabled. Question and answer data is moved as XML built from JSON by `JsonConvert.DeserializeXmlNode("{\"Row\":[...]}", "root")` and passed as a single varchar parameter to the procedure (`SurveyXml`).

#### 2.3.1 MVC actions (survey part)

| # | Action | Route | View | Parameters / TempData | Notes |
|---|---|---|---|---|---|
| S1 | Survey(int defaultsurvey=0) | `survey` | Survey | TempData IsDefaultsurvey | Admin survey list (tabs Survey / Default Survey). |
| S2 | AdminSurvey(surveyType, SurveyId, Title, ImageName, Surveyheader) | `admin-survey` | AdminSurvey | TempData SurveyId, Surveyheader, Title, ImageName; ViewBag.surveyType | Create/edit survey. Header text "Create Survey" or "Edit Survey" is passed in the query string and drives behaviour (edit locks the event). |
| S3 | DonorSurvey(surveyType, SurveyId, ViewSurveyId, EventId=0) | `donor-survey` | DonorSurvey | TempData SurveyId, ViewSurveyId, SurveyEventId | Donor answers (ViewSurveyId == 0) or views own answered survey (read-only). |
| S4 | DonorSurveyDetails | `donor-survey-details` | DonorSurveyDetails | | Donor's survey list (cards). |
| S5 | ShareSurveyDetails | `ShareSurvey-Details` | ShareSurveyDetails | | **Prototype**: static rows, calls `donor-details` with OrgId hard-coded 8931 and a non-existing `send-survey` API. Not functional. |
| S6 | SurveyQuestionDetails(int SurveyId, int EventId, int Isdefault) | `survey-question-details` | SurveyQuestionDetails | TempData SurveyId, EventId, Isdefault | Admin sees answers per question. |
| S7 | EndUserSurveyDetails | `end-user-survey-details` | EndUserSurveyDetails | | **Static mock** (three identical hard-coded rows, hard-coded donor names and emails). |
| S8 | DonorSurveyQuestionDetails | `end-user-survey-question-details` | DonorSurveyQuestionDetails | | **Static shell**, no data load (empty tbody, functions never bound). |
| S9 | SurveySetting | `survey-setting` | SurveySetting | | Enable/disable default survey and event survey. |
| S10 | DefaultSurvey | `default-survey` | DefaultSurvey | | Super admin default survey editor. |
| S11 | SurveyImageUpload(FileName) | none | JSON | multipart | Saves survey image, returns stored file name. |
| S12 | SaveSuveyImageFile(IFormFile) (public) | none | string | | Writes `{StaticFilePath}\Attachment\EcoSystem\Survey\{Session OrgId}\{name}_{timestamp}{ext}`; timestamp = `DateTime.Now.ToString()` with "/" -> "_" and ":" removed (culture dependent, includes spaces). |
| S13 | DefaultSurveyImageUpload | none | JSON | multipart | Same for default survey. |
| S14 | DefaultSaveSuveyImageFile (public) | none | string | | Writes `{StaticFilePath}\Attachment\EcoSystem\DefaultSurvey\...`. |
| - | Survey_bkp.cshtml | not routed | - | | Older copy of the Survey page (still contains the share modal and `share-survey` call). |

Upload rules (server): none for extension, content type, size or file name sanitising; the stored name keeps the client name and extension. Client rule (AdminSurvey/DefaultSurvey): extension must be jpg, jpeg, gif, png (case variants), name length <= 100 else warning toasts "Image Name should be within 100 characters." / "Please upload only image file." (toastr, titles "Image").

#### 2.3.2 Screen S1: Survey list (`survey`)

- Heading "Survey Details", tabs "Survey" and "Default Survey" (tab "Default Survey" auto-opened when TempData IsDefaultsurvey == 1). Note panel: "Basic Information: Survey Details / Surveys once responded cannot be deleted."
- Load: `FetchSurveyDetails()` GET `fetch-survey-details` {OrgId} -> `Donor.GetSurveyDetails(OrgId)` DataSet camelCase: `table` = organization surveys (surveyId, surveyTitle, imageName, statusId, eventName, answeredCount), `table1` = default surveys (surveyId, surveyTitle, imageName, statusId, eventName, eventId).
- Card grid ("Create Survey" card first, link `/admin-survey?Surveyheader=Create Survey`). Per survey card: image (`{DocBaseURL}/Attachment/EcoSystem/Survey/{orgid}/{imageName}` or `/images/no-image-available.jpg`), "Draft" tag icon when statusId == 1, Survey Title, Event Name, icons: Edit (`/admin-survey?SurveyId&Title&ImageName&Surveyheader=Edit Survey`, values not URL-encoded), Delete (only when answeredCount == 0; SweetAlert "Are you sure to delete the Survey?" then GET `delete-survey-details` {SurveyId}; toast "Deleted Successfully." title "Survey Details" and reload), View (`survey-question-details?SurveyId&Isdefault=2`).
- Default Survey tab: cards with View only (`survey-question-details?SurveyId&EventId&Isdefault=1`); "No Survey found." when empty.
- Send/share: the modal "Send Survey" (dual list box of donors and groups) and `LoadShareModal/SendSurvey` exist, but **no control opens the modal** in the current card layout, so survey sharing is unreachable from the UI. API `share-survey` still exists (S/A below). The `ddlDonors` list would be loaded from `fetch-survey-sharedetails` (Table = donors userId$email + userName; Table1 = groups groupId + groupname + " [Group]"); donors with value `userId$email`, groups with value `-groupId`.
- Server toast block via TempData is commented out.

#### 2.3.3 Screen S2: Create/Edit Survey (`admin-survey`) and S10 Default Survey (`default-survey`)

| Label | Control | Type | Required | Length / pattern | Source |
|---|---|---|---|---|---|
| Survey Title | txtSurveyTitle | text | yes (jQuery validate) | maxlength 100 | |
| Events | ddlevents | select2 | yes (value > 0 enables Save) | | API `fetch-admin-survey` `Table1` (EventID, EventName) with "(Select)" value 0; in edit mode fixed to the survey's event (`Table[0].EventId/EventName`) and disabled |
| (image) | imageUpload (file) via click on profile image | file | no | jpg, jpeg, gif, png; name <= 100 | preview via FileReader |
| Questions | repeater of question blocks | | at least 1 | Question text required, maxlength 200 (DefaultSurvey view: 150) | |
| Question type | Questionstype | select | | 1 Textbox, 2 Single Choice, 3 Multiple Choice | |
| Options | Qoption inputs | text | first two options required for type 2 and 3 | maxlength 100; duplicates (case-insensitive) flagged "This option already exist." | more options can be added/removed |

- Buttons: Add Question (`AdminSurvey.AddQuestions()`; refuses with toast "Please fill the question." when any `.lblerror` exists), Save (`SaveSurveyImageFile(0)`, disabled until title and event are chosen), Cancel (`/survey`). A "Save as Draft" button (`btnsavedraft`) is referenced in script but not rendered, so StatusId is always 0 from the UI (the list shows a Draft tag for statusId 1, which the UI can never create).
- The first question block has no delete icon. Other questions: SweetAlert "Are you sure to delete the question?" then `AdminSurvey.DeleteQuestions` which immediately calls GET `delete-survey-details` {QuestionId} for saved questions (QuestionId > 0), removes the block and decrements the counter. Toast on success "Deleted Successfully." title "Survey Question"; the failure branch also says "Deleted Successfully." (type error), defect. Deleting a middle question breaks the sequential `dvQuestion{i}` ids that the save loop iterates (1..count), so a following question can be skipped and an empty one read (defect). The delete is persisted before the user presses Save.
- Save sequence: (1) optional image upload POST `/DonorManagement/FeedbackDetails/SurveyImageUpload` (default: `DefaultSurveyImageUpload`); (2) GET `check-exist-survey` {SurveyId, SurveyTitle, OrgId}; if false toast "Already Exist Survey Title." (warning, title "Add Survey Details"); (3) validate `#dvsurveytitle` and `#frmSurvey`; (4) POST `save-admin-survey` with form-encoded {SurveyId, SurveyXml (JSON array of {QuestionId, QuestionName, InputType, Options joined by '$', SortOrder}), SurveyTitle, OrgId (0 for default), CreatedBy = Login_UserId, ImageName, StatusId (0), EventId (0 for default), Isdefaultsurvey}; "200" -> toastr "Saved Successfully." or "Updated Successfully." (title "Survey"), after 3 s redirect `survey` (default: reload); else "Unable to save.". The default survey editor skips the duplicate check.
- Default Survey page (S10): same editor; `SurveyId` is taken from `Table[0].SurveyId` of `fetch-admin-survey` with Isdefaultsurvey=true; image in `Attachment/EcoSystem/DefaultSurvey/`; the API url and JWT are read from hidden inputs `txtApiUrl` and `txtToken` rendered from session (token exposed in the DOM).
- Edit mode populates from `fetch-admin-survey` `Table` (SurveyId, QuestionId, QuestionName, OptionType, Options, EventId, EventName, SurveyTitle, ImageName). The page header text and image/title come from TempData (values written raw into JavaScript string literals: `'@TempData["Title"]'`, XSS and script break with an apostrophe).
- Business rules: unique survey title per organization among non-deleted surveys (server check is a dynamic SQL query; the Save path in the API itself does not re-check uniqueness); an event survey needs an event; survey with answers cannot be deleted (UI only, the API deletes by SurveyId without checking answers).

#### 2.3.4 Screen S3/S4: Donor survey

- S4 `donor-survey-details`: heading "Donor Survey"; load GET `fetch-donor-survey` {DonorId = Login_UserId} (camelCase list: surveyId, surveyTitle, imageName, eventName, eventId). Cards with image, title, event, View icon -> `/donor-survey?ViewSurveyId={surveyId}&EventId={eventId}`. Empty: "You don't have any survey at this moment" + button Back to Home (`/user-dashboard`). Note: the images are read from the *viewer's* org folder (`Login_OrgId`), not the survey's org.
- S3 `donor-survey`: heading "Survey" + title. If `ViewSurveyId != 0`: POST `fetch-donor-view-survey` {SurveyId, DonorId, EventId} -> `Table` (QuestionId, SurveyId, QuestionName, OptionType, Options, Answer) rendered read-only with the donor's previous answers and the Save button hidden. Else answer mode: POST `fetch-admin-survey` {UserId, EventId} (UserId > 0 selects the questions of the event) -> `Table1` (SurveyTitle, SurveyId, QuestionId, Question, QuestionType, QuestionOptions).
- Answer controls: type 1 text (no length limit in this page, 100 in the post-donation modal), type 2 radio (value = 1-based option index), type 3 checkboxes (value = index; several joined with `$`).
- Save (`Survey.SaveQuestion()`): at least one answer required else warning "Please answer any one question." (title "Survey"); builds [{SurveId (sic), QuestionId, Answer}] and POSTs `save-donor-survey` {SurveyXml, DonorId = Login_UserId}; `EventId` is NOT sent, so the API stores EventId 0; success "Saved Successfully." (title "Survey") then redirect `donor-survey-details` after 3 s; failure "Unable to save.". The array `objList` is module level and is not reset, so a retry duplicates rows (defect). Question text and options are inserted into HTML unencoded (XSS from admin-authored content).
- Option/answer encoding: answers are stored by option position (1,2,3), not by option text; reordering or editing options after answers exist corrupts old answers.

#### 2.3.5 Screen S6: Survey answered details (`survey-question-details`)

- Heading "Survey Answered Details". Load GET `get-survey-questions` {SurveyId, EventId} -> camelCase list (question, questionType, questionOptions, answredDonorId (sic), answredDonorName, answer; donor ids/names/answers are comma-joined strings). For each question a table (Name, Answer) with radio/checkbox rendering of the donor's selection; empty -> "No data available in table". Button Back -> `/survey?defaultsurvey={Isdefault}`. (a modal "Donor List" and `ListAnsweredDonorsDetails` are unused.)
- Comma-joined name/answer strings break when a name or text answer contains a comma (defect).

#### 2.3.6 Screen S9: Survey Settings (`survey-setting`)

- Heading "Survey Settings"; table rows "Default Survey" and "Event Survey", each with Enable/Disable switch (checked = enabled when `Isdefault`/`Isevent` == 0, inverted flags again). Buttons Update (`UpdateSurveySettings()`), Cancel (`/admin-dashboard?Name=Admin`).
- On every page load the page first calls `save-survey-setting` {OrgId} (a GET that creates the default settings row if none, ignores the response) then `fetch-survey-setting` {OrgId, ActionId=1} -> `Table[0]` (Id, Isdefault, Isevent).
- Rule enforced in the browser: exactly one of the two must be enabled ("enable any one." warning, title "Survey Settings") - both enabled or both disabled is rejected.
- Update: GET `save-survey-setting` {OrgId, Id, Isdefault, Isevent} -> "Updated Successfully." / "Updated Failed." (title "Survey Settings").
- Data: both calls use `[Donor].[Savesurveysetting]` (one for write, one for read; the read passes ActionId).

#### 2.3.7 API DMS_SurveyController

| # | Action | Route | Verb | Parameters | Proc / SQL | Notes |
|---|---|---|---|---|---|---|
| SV1 | Index | none | any | | view | unused |
| SV2 | SaveAdminSurvey | `~/save-admin-survey` | POST (form) | SurveyXml, SurveyTitle, OrgId, CreatedBy, SurveyId, ImageName, StatusId (Int16), EventId, Isdefaultsurvey (bool) | `[Donor].[SaveSurveyDetails]` (FetchDataAsync scalar) params EventId, SurveyId, OrgId, CreatedBy, SurveyTitle, ImageName (null -> ""), SurveyXml (= `InnerXml` of the converted JSON), StatusId, Isdefaultsurvey (bit) | "200"/"203". `JsonConvert.DeserializeXmlNode` runs outside the try (invalid JSON -> 500). CreatedBy comes from the client. |
| SV3 | FetchAdminSurvey | `~/fetch-admin-survey` | POST | SurveyId (string), OrgId, EventId, Isdefaultsurvey, ActionId=0, UserId=0 | UserId > 0: `[Donor].[GetSurveyQuestionDetails]` (EventId only; the donor id line is commented out); else `[Donor].[FetchAdminSurvey]` (SurveyId varchar, OrgId, EventId, Isdefaultsurvey bit) | DataSet as JSON string. `Table`/`Table1` meaning differs per caller (see 2.3.3, 2.3.4); the donation page reads `Table`, DonorSurvey page reads `Table1`: unknown which table the proc fills when (to verify with the procedure bodies). |
| SV4 | FetchDonorViewSurvey | `~/fetch-donor-view-survey` | POST | SurveyId, DonorId, EventId | `[Donor].[FetchAdminSurvey]` with DonorId, ActionId=1, SurveyId, EventId (all varchar) | donor's answered view. |
| SV5 | SaveSurveyResult | `~/save-donor-survey` | POST | SurveyXml, DonorId, EventId (default 0) | `[Donor].[SaveSurveyResult]` (scalar) with DonorId, EventId, SurveyXml | "200"/"203". XML elements SurveId, QuestionId, Answer. |
| SV6 | FetchSurveyDetails | `~/fetch-survey-details` | GET | OrgId | `[Donor].[GetSurveyDetails]` | returns `Json(DataSet)` camelCase. |
| SV7 | FetchOptionsValues | `~/fetch-options-values` | GET | QuestionId, Optionvalue (-1) | `[Donor].[SurveyOptionBasedValuesGet]` (sync) with QuestionId, Option | Used by the survey report to filter donors by chosen option (`getselectedoptionvalues`). |
| SV8 | DeleteSurveyDetails | `~/delete-survey-details` | GET | SurveyId, QuestionId=0 | QuestionId > 0: `[Donor].[DeleteSurveyQuestion]`; else inline `DELETE FROM [Survey].[SurveyDetails] WHERE SurveyId = {SurveyId}` | Returns `result.Success`. Hard delete of the survey row with no ownership, no answered-count check. Delete via GET. |
| SV9 | FetchSurveyShareDetails | `~/fetch-survey-sharedetails` | GET | OrgId, SurveyId | `[Donor].[ShareSurveyDonorList]` | donors (userId, email, userName) and groups (groupId, groupname). |
| SV10 | FetchDonorSurvey | `~/fetch-donor-survey` | GET | DonorId | `[Donor].[FetchSurveyQuestions]` | donor survey list. Empty result returns empty table. |
| SV11 | ShareSurvey | `~/share-survey` | GET | Donors (CSV: items containing "-" are group ids, others `userId$email`), SurveyId, OrgId, ImageName, Url, SurveyName | `[Donor].[FetchShareSurveyDonorList]` (sync) with SurveyId, Email (CSV), GroupIds (CSV) -> list of emails | **Sends e-mail** (see below). Returns `IsSentSuccess` of the last send only. |
| SV12 | CheckExistSurveyName | `~/check-exist-survey` | GET | SurveyTitle, SurveyId=0, OrgId=0 | inline `SELECT COUNT(SurveyId) AS GetCount FROM [Survey].[SurveyDetails] WHERE SurveyTitle = '{SurveyTitle}' AND IsDeleted = 0 AND OrgId = {OrgId} [AND SurveyId <> {SurveyId}]` | **SQL injection** (SurveyTitle concatenated). Returns true when the name does NOT exist (inverted naming). A title with an apostrophe breaks the check. |
| SV13 | GetSurveyQuestions | `~/get-survey-questions` | GET | SurveyId=0, EventId=0 | inline `SELECT * FROM Donor.SurveyAnsweredDetails WHERE SurveyId = {n} AND (CASE WHEN ISDefault = 1 THEN CASE WHEN EventId = {n} THEN 1 ELSE 0 END ELSE 1 END) = 1` | int values (not injectable); `SELECT *` on a view or table. |
| SV14 | GetSurveyAnsweredDonors | `~/get-surveyanswered-donors` | GET | QuestionId, ActionId | `[Donor].[FetchSurveyAnsweredDonors]` | no UI caller found. |
| SV15 | GetSurveySharedDonors | `~/get-surveyshared-donors` | GET | QuestionId, ActionId | **same repository method as SV14** (copy-paste; does not return shared donors) | no UI caller found. |
| SV16 | FetchSurveyReport | `~/fetch-survey-report` | GET | OrgId, SurveyId=-1, QuestionId=-1 | `[Donor].[FetchSurveyReportDetails]` | `Json(DataSet)` camelCase: `table` report rows, `table1` survey list, `table2` question list. |
| SV17 | FetchDefaultSurveyReport | `~/fetch-default-survey-report` | GET | none | `[Donor].[FetchDefaultSurveyReportDetails]` | `Json(DataSet)`; no organization filter in the call. |
| SV18 | SaveSurveySetting | `~/save-survey-setting` | GET | OrgId, Isdefault=0, Isevent=0, Id=0 | `[Donor].[Savesurveysetting]` (scalar) | When Isdefault or Isevent > 0 sends Isdefault, ID, Isevent; always sends OrgId. State change by GET. |
| SV19 | FetchSurveySetting | `~/fetch-survey-setting` | GET | OrgId, ActionId | `[Donor].[Savesurveysetting]` (DataSet) | same proc as SV18. |
| SV20 | FetchDefaultSurvey | `~/fetch-default-survey` | POST | none | `Donor.FetchAndSaveDefaultSurvey` | no UI caller found (default-survey-report.js uses `fetch-default-survey-report`). |
| SV21 | SaveCustomSurvey | `~/save-custom-survey` | POST | QuestionsId, Answer, DonorId | repository `SaveDefaultSurvey` runs `ExecuteCommandAsync` with **an empty procedure name** | Always fails (exception caught, returns nothing/"203" path not reached). No UI caller. Dead and broken. |

ShareSurvey mail (SV11): subject "DMS Survey"; HTML body "Dear Donor, This email contains a link to our most recent survey {SurveyName} ... To begin the survey, please click on the following link ..." + image (`{AppSettings:DocBaseURL}/Attachment/EcoSystem/Survey/{OrgId}/{ImageName}` or a hosted default "no image" picture on the legacy host) + link `{Url}Login/index?SurveyId={id} &SharedOn={today short date}&IsDMSAccess=1` (note the stray space after the id and unencrypted values, unlike group/event links) + "Thank you for your participation ...". Sent one by one with `MailService.SendMail` (wraps the body in the OptionC header/footer template; every occurrence of the text "URL" in the content is replaced by a "Login Now" button). `Url` and `SurveyName` come from the client and are placed into the mail unescaped (phishing relay risk). Each recipient failure is swallowed.

---------------------------------------------------------------------------------------------------

### 2.4 Reports (ReportsController + DMS_ReportController)

Common to all reports: page shell only in MVC (13 empty actions), data by Ajax GET to the API, results rendered client side, export client side (see 2.0). Filters are interpreted by the stored procedure with `-1` meaning "all" and `Onlyfilters = 1` meaning "return only filter lookups". Dates are typed `Date` and sent as the client string (`mm/dd/yyyy`), including empty strings for most reports (empty-string-to-date conversion behaviour unknown, the UI always fills dates before calling). Permission: any signed-in token; OrganizationId from the browser.

#### 2.4.1 MVC actions

| # | Action | Route | View | Notes |
|---|---|---|---|---|
| R1 | DonationListReport | `donation-list-report` | **view not found** | action exists, no view in the area. |
| R2 | EventDonationSummary | `event-donation-summary` | EventDonationSummary | "Event Based Donation". The static DMS menu links `donation-summary` (does not exist) |
| R3 | DonorReport | `donor-report` | DonorReport | "Donor List". |
| R4 | FailedDonation | `failed-donation` | FailedDonation | "Failed Online Transfers" / "Failed Donations". |
| R5 | GivingTree | `the-giving-tree` | GivingTree | "The Giving Tree" nested list. |
| R6 | GroupDetailsReport | `group-details-report` | GroupDetailsReport | "Donor Groups". |
| R7 | OrganizationDetailsReport | `organization-details-report` | **view not found** | linked from the static DMS menu: broken link. |
| R8 | NewTreeView | `new-tree-view` | NewTreeView | "Giving Tree" org chart. |
| R9 | OrganizationDonationSummary | `org-donation-summary` | OrganizationDonationSummary | "Organization Based Donation". |
| R10 | FamilyDonation | `family-donation-report` | FamilyDonation | "Donation by Family". |
| R11 | IndividualDonation | `individual-donation-report` | IndividualDonation | "Donation by Individuals". |
| R12 | SurveyReportDetails | `survey-report` | SurveyReportDetails | "Survey Report". |
| R13 | DefaultSurveyReport | `default-survey-report` | DefaultSurveyReport (SuperAdmin layout) | "Survey Answered Details" for default surveys. |

(The `ReportsRepository` is an empty interface; the MVC controller does not even inject it.)

#### 2.4.2 API DMS_ReportController

| # | Action | Route | Verb | Parameters | Proc | Result |
|---|---|---|---|---|---|---|
| RP1 | Index | none | any | | view | unused |
| RP2 | ReportGetIDonorList | `~/report-individual-donor-list` | GET | OrgId=0, StateId=-1, FundDonated=-1, DonorAge=-1, EventsCount=-1, DonorStatus=-1, StartDate="", EndDate="" | `[Donor].[Report_GetDonorList]` (sync DataSet) params OrgId, DonatedEventsCount, DonorAge, FundDonated, DonorStatus, DonorState, [StartDate, EndDate varchar only when StartDate given] | `ReportIDonorViewModel { StateList = Tables[0], IDonorList = Tables[1] }`. **No UI caller** (the donor list page uses RP6). Older version of the donor list. |
| RP3 | GetDonaionTreeView | `~/get-donation-treeview` | GET | EventId, OrganizationId, DonorType | DonorType == 1: `[Donor].[GetTreeDonation]`; else `[Donor].[TreeDonationOnGroup]` (params OrganizationId, EventId) | DataSet JSON string. |
| RP4 | GetEventDonors | `~/get-event-donors` | GET | EventId, OrganizationId | `[Donor].[GetEventDOnors]` | Table: EventID, EventName (events drop-down); Table1: donors (UserId, Username) (commented out in UI). |
| RP5 | GetGivingTree | `~/get-giving-tree` | GET | OrganizationId, EventId, DonorId | `[Donor].[GetGivingTree]` with EventId only (OrganizationId and DonorId ignored) | Builds an org-chart JSON by string concatenation (see 2.4.4) and returns a `JObject`. Tables: Table0 rows (SharedBy, SharedTo, UserName, Amount), Table1 events (EventID, EventName, RaisedAmount). |
| RP6 | GetDonorReport | `~/getdonor-report` | GET | OrganizationId, StateId, Status, EventsRange ("a,b"), FundDonatedRange ("a,b"), DonorAgeRange, StartDate, EndDate, Onlyfilters | `[Donor].[ReportDonorList]` params OrganizationId, Onlyfilters, StateId, DonorStatus, EventCountStartRange, EventCountEndRange, DonorAgeRange, AmountStartRange, AmountEndRange, StartDate, EndDate | Ranges parsed with `string.Split(",")` and `ConversionHelper.ToInt32`, 0 -> -1. Onlyfilters=1 -> Table (states: ID, StateName), Table1 (EventsCount, MaxAmountDonated, YearCount); else Table (donor rows). |
| RP7 | GetEventDonationSummary | `~/getdonation-summary-report` | GET | OrganizationId, FilterId, EventId, EventStatus, DonorType, StartDate, EndDate, Onlyfilters | `[Donor].[ReportEventDonationSummary]` | Onlyfilters=1: Table events (EventId, EventName), Table1 statuses (StatusId, StatusName), Table2 default dates (Defaultstartdate, Defaultenddate). Else Table rows, Table1 events, Table2 groups. |
| RP8 | GetOrgDonationSummary | `~/get-orgdonation-summary-report` | GET | OrganizationId, FilterId, DonorType, StartDate, EndDate, CategoryId | `[Donor].[ReportOrgDonationSummary]` | Table rows, Table1 default dates (DefaultStartDate, DefaultEndDate), Table2 categories (CategoryId, CategoryName), Table3 groups. |
| RP9 | GetFamilyDonation | `~/get-familydonation-report` | GET | OrganizationId, FilterId, FamilyGroupId, StartDate, EndDate | `[Donor].[ReportFamilyDonation]` | Table family groups (GroupId...), Table1 donation rows. |
| RP10 | GetIndividualDonation | `~/get-individualdonation-report` | GET | OrganizationId, FilterId, DonorId, StartDate, EndDate | `[Donor].[ReportIndividualDonation]` | Table donors (DonorId...), Table1 rows. |
| RP11 | GetFailedDonation | `~/get-faileddonation-report` | GET | OrganizationId, StartDate, EndDate | `[Donor].[FailedOnlineDonations]` | Table failed online payments. |
| RP12 | GetFailedCheque | `~/get-failed-cheque` | GET | OrgId, StartDate, EndDate (Varchar) | `[Donor].[FetchAllFailedTransactions]` with OrgId, StartDate, EndDate, ActionId=2 (hard-coded) | Table rejected cheques. Different parameter naming/typing than RP11 (OrgId vs OrganizationId). |
| RP13 | GetGroupReport | `~/getgroupreport-details` | GET | GroupId, OrganizationId | `[Donor].[GetGroupReport]` params GroupId, OrgId | Table groups (GroupId, GroupName, IsFamilyGroup), Table1 (GroupId, GroupName, Purpose, ActiveMembersCount, InActiveMembersCount, IsFamilyGroup). |

FilterId convention: 1 = cash / online transfers, 2 = gifts (in-kind), from `sessionStorage 'DonationType'` ('cash' or 'gift'). DonorType: 1 = individual, 2 = group.

#### 2.4.3 Report screens

R3 Donor List (`donor-report`, report-individual-donor-list.js)
- Filters: "Choose Filters" multi-select (values 3 Date, 6 Donor Age, 5 Donated Events Count, 1 Donor State, 2 Donor Status, 7 Fund Donated; all pre-selected), then per filter: Donor State (ddlstate: All(-1) + states), Donor Status (0 Active, 1 Inactive), Start Date/End Date (default today), Donated Events Count (ranges built in blocks of 5: "1 to 5", "6 to 10"... up to the donor maximum), Donor's Association (ddldonorage: All(-1), Below 1 year(0), 1..n year(s); tooltip "Donor's association with the organization"), Funds Donated (ranges in steps of 100 up to 1,000, 1,000 up to 10,000, then 10,000). Deselecting a filter empties its control and the value falls back to all.
- Button Run Report (`BindDonorList()`); no filter selected -> warning "Please select any controls " (title "Donor List"); start > end -> "End Date can not be less than Start Date." Export icons Print/Excel/Word.
- Lookup data: `getdonor-report` with Onlyfilters=1.
- Grid `#tblIDonorList` columns: Donor Name (suffix " * " when IsOptionCUser == 1, i.e. donor is an OptionC school user), Gender (1 Male, 2 Female, else Others, empty -> Male), Email, Phone Number, Address (PhysicalAddress1), City, State (StateName), Zip code, Invited On (DonorJoinedOn), Group associated (GroupCount), Donated Events (DonatedEventCount), Associated (DonorAge years or "Below 1 year"), Funds Donated (DonatedAmount). DataTable scrollY 350px, scrollX, page length 25, sort col 0 asc, client search.
- Defect: donor-age option values are inconsistent (selected branch uses "N year" as value).

R2 Event Based Donation (`event-donation-summary`, report-event-donation-summary.js)
- Tabs: "Cash/Online Transfers" (FilterId 1), "Gifts" (FilterId 2). Filters multi-select: 5 Date, 3 Donor Type, 4 Events, 1 Event Status; controls Event Status (ddleventstatus), Donor Type (2 Group, 1 Individual), Events (ddlevents, with All), Start/End Date (default today then replaced by server `Defaultstartdate/Defaultenddate`). Button Run Report (`BindEventDonationSuammry()`), same date check and "Please select any controls " warning (title "Event Based Donation").
- Output grouped by event (heading = event name, one table per event with a total row; "No data available" row when empty). Cash columns: Donor Name (hidden for group mode), Email, Phone Number, Donated as, Donated On, Amount. Gift columns: Donor Name, Email, Phone Number, Is Inkind, Gift Type, Donated On, Gift Quantity, Amount. Group mode (DonorType 2) renders an accordion per event with a sub-table per group (Table2 groups). Export Print/Excel/Word ("EventDonations").

R9 Organization Based Donation (`org-donation-summary`)
- Tabs Cash/Online Transfers and Gifts; filters Category (ddlcategoryId, from Table2, All), Donor Type (2 Group, 1 Individual), Start/End Date. Cash columns: Category Name, Donor Name, Email, Phone Number, Donated As, Donated On, Amount. Gift columns: Category Name, Donor Name, Email, Phone Number, Donation On, Gift Type, Gift Quantity, Amount. Grouped accordions per category and group in group mode. Export "OrganizationDonation". (A second hidden "Category" select `ddlcategory` is commented out.)

R10 Donation by Family (`family-donation-report`): tabs Cash / Gifts; filter Family Group list (ddlfamilygroupId), dates; note "The rows highlighted in pink refers to the Organization donations." Cash columns: Family Member Name, Relation Name, Email, Phone Number, Event Name, Donated As, Donated On, Amount; Gift columns: Family Member Name, Relation Name, Email, Phone Number, Event Name, Donation On, Gift Type, Gift Quantity, Amount; footers with totals. Export "FamilyDonation".

R11 Donation by Individuals (`individual-donation-report`): tabs Cash / Gifts; filter Donor list (ddldonorId), dates; pink rows = organization donations. Cash columns: Donor Name, Email, Phone Number, Event Name, Group Name, Donated As, Donated On, Amount; Gift columns: Donor Name, Email, Phone Number, Event Name, Group Name, Donation On, Gift Type, Gift Quantity, Amount. Export "IndividualDonation".

R4 Failed Donations (`failed-donation`): tabs "Online Donations" (RP11) and "Check Donations" (RP12, which is the active tab when the page is created, then the script clicks Online); start/end default today; each tab has its own Run Report button; date check warning "End Date can not be less than Start Date." (title "Failed Donations"). Online columns: Donor Name, Email, Phone Number, Event Name, Group Name, Donated On, Payment Type, Payment Status, Amount; cheque columns: Donor Name, Email, Phone Number, Event Name (or CategoryName when event name empty), Group Name, Donated On (SubmittedOn), Rejected Reason, (payment status commented out), Amount (ChequeAmount). Pink background when `IsOrgDonation == 1`. Grand Total row. Export script loaded but no export icons rendered.

R6 Donor Groups (`group-details-report`): filter Group (ddlGroupdetails, optgroups "Family Groups" / "Friends Groups", "All" = -1), onchange reloads. Grid columns: Group Name, Group Purpose ("-" when null), Active Members, InActive Members; sub-header rows "Family Groups" and "Friends Groups". No paging/sorting (ApplyGroupReportStyle never called). Export "DonorGroups". A "Group Members" modal exists but its trigger icon is commented out. A `TempData["ToastrMessage"]` JS toast block is present: `if ("@TempData[...]" != null) ShowToastr(@Html.Raw(...))` which produces a JS syntax error when no toast is set (defect).

R12 Survey Report (`survey-report`): filters Survey Name (ddlsurveylist, All, filled from `table1`), Question Name (ddlQuestions, shown only when a survey is selected, from `table2`), both call `BindSurveyReport()` on change. Output per survey: heading "Survey Title: ... / Event Name: ...", summary table (Sno, Question, Answered Count, "Option - Answered Percentage") and per question a table (Name, Answer) with radio/checkbox rendering and an option filter that calls `fetch-options-values` (QuestionId, Optionvalue). Export "SurveyReport". Back to `/admin-dashboard`.

R13 Default Survey Report (`default-survey-report`): same renderer grouped by event (header "Option - Answered Count (Percentage)"), data `fetch-default-survey-report` using the session API url and token from hidden inputs (`txtApiUrl`, `txtToken`, `txtloginuserId`). Back to `/super-admin-dashboard`.

#### 2.4.4 Giving Tree screens

R5 `the-giving-tree` (GivingTree.cshtml): filters Events (ddleventid, loaded from `Table`), Donor Type (1 Individual, 2 Group). Calls `get-donation-treeview` {OrganizationId, EventId (-1 first time), DonorType} synchronously (`async:false`). Header: "Event Name: {name} (Total Amount: {OverAllEventAmount})" from `Table6[0]` (individual) or `Table2[0]` (group). Individual: nested `ul/li` up to 5 levels from Table1..Table5 (each row DonorName, Amount, OverallSharedAmt, Level, DonorId, SharedBy, SharedTo) showing "Name (Amount: x + y = total)"; group mode: flat list from Table1 (GroupName, Amount) printed as "Amount: x+$0.00=x". Defect: the third level test uses `data.Table3[j].Level` with the wrong index; level 5 rows are printed outside the `ul`. Legacy tree plugin scripts also loaded; there is a dead `BindTreeView1` using bootstrap-treeview.
R8 `new-tree-view` (NewTreeView.cshtml): Events (ddleventid from `get-event-donors` Table), Donor List (ddldonorlist, empty, star-marked required but not required in code). Calls `get-giving-tree` {OrganizationId, EventId, DonorId} and renders an `orgchart` of the returned object `{name, title, className, children[]}`; no data -> "No data available".
Server tree build (RP5): rows as (SharedBy, SharedTo, UserName, Amount); roots = rows with SharedBy == 0; up to 5 nested levels hard-coded; JSON assembled by string concatenation with single quotes, names inserted unescaped (a name with an apostrophe produces invalid JSON and an empty chart); `TreeValue` is reset for every event so only the LAST event of Table1 is returned; trailing commas are tolerated by `JObject.Parse`; the sub-level loop at the last level iterates the parent's children again (duplicates). Titles contain HTML `<b>Raised Amount:</b>$...`.

---------------------------------------------------------------------------------------------------

### 2.5 GroupInfoController (groups and organizations, UI side)

Groups, group members, chat and organization invitations are donor-network features served by APIs in other controllers (slice A: DMS_MyProfile, DMS_LogIn). Recorded here: the MVC actions, screens and the API routes and procedures they call.

| # | Action | Route | View | Notes |
|---|---|---|---|---|
| G1 | AddGroups(int GroupId, int Grouptype=1) | `group-add` | AddGroups | Create group (GroupId 0) or edit group members; builds the invite link in TempData `GroupLink`: `{session DMSURL}Login/index?Sharedthrough=E("3")&SharedOn=E(today)&SharedBy=E(userId)&SharedGIdOrBId=E(groupId)&SharedEventId=E("0")&SharedOrgId=E(orgId)&IsDMSAccess=E("1")` where `E` = `EncryptionHelper.EDV_EncryptValue` (AES, fixed salt). Anyone with the link joins the group flow. |
| G2 | GroupList(int GroupId, int GMemberId, int GotoInvitation=0, int Grouptype=1) | `group-list` | GroupList | ViewBag values; tabs Created Groups, Referred Groups, OptionC Groups (system and school groups through `get-SMS-groups-details`), Shared Events; Invited tab commented out. |
| G3 | GroupListView | `group-list-view` | **view not found** | |
| G4 | OrganizationView(int activeTab=1) | `org-view` | OrganizationView | Tabs Invited Organization (activeTab 1) / Referred Organization. |
| G5 | OrganizationAdd(int BusinessId) | `organization-add` | OrganizationAdd (EndUser layout) | **Broken**: calls `SaveBusiness`, `SaveBusinessMembers`, `UpdateBusiness`, `AddMember`, `btnsentMailToGMembers` that exist in no script under `wwwroot\assets` (searched); no API route for it in `DMS_Routings`. |
| G6 | MailSentForNewMembers(string groupDetails, int SharedBy) | none (`DonorManagement/GroupInfo/MailSentForNewMembers`) | JSON | **Sends group invitation e-mails.** groupDetails JSON {GroupId, GroupName, Purpose, UserName, OrgId, Email[]}; subject "Invited for Group"; body "Posted By: {UserName} / GROUP DETAILS / You are invited for this: {GroupName} / Purpose: {Purpose} / REFERENCE / Use this link for to join the group: {encrypted link}" (SharedBy from the client, not from the session); one mail per address with `MailService.SendMail`; returns "1,0," style status string; after a response the UI calls `update-group-mailsent`. Content unescaped HTML. |

G1 Add Group screen: fields: Group Type (radio Family=1 default, Friends=0), Group Name (text, required, maxlength 100), For the purpose of (textarea, required), Email (textarea, required, comma separated e-mails, live validation message "Enter a valid email address." by `validateMultipleMailId`), buttons Add Member (`CheckGroupMember()` calls API `CheckEmail` {Email, GroupId, DonorId}; already-members shown in a warning "Group Member Exists Already"), link "(View New Members)" (API `new-groupmembers`), link "(Invite Group link)" (copies the encrypted link, toast "Link Copied."), Save (`SaveGroup()` for new -> API `save-group` {groupDetails JSON}, toast "Saved Successfully." (title "Group"), redirect `group-add?GroupId={id}&Grouptype=1`; failure "Saved Falied."; or `SaveGroupMembers(GroupId)` for edit -> `save-groupmember`), Cancel (`GoBack()` to `group-list`). Members table: Action, Name, Email, Phone Number, Is Admin? (checkbox), Relative Type (family groups only), Invited Status. Modal "New Group Members": Email, Invited By, Invited On, Select Member and button Send Mail (`btnsentMailToGMembers`; mail only to selected rows; "Select atleast one email address." warning; "Mail sent Falied."/"Mail Sent Successfully."). Information text: "When you click the button 'Add Member', please click on the save button to successfully add members to the group."
G2 Group List: Created Groups grid (Action, Group Name, Start Date, Purpose, Active Member Count) with actions (members, donations, edit, delete, chat), Referred Groups grid (Action, Group Name, Start Date, Purpose, Active Member Count, Invited by, Your Response with Join/Reject), group members modal (Action, Group Member Name, Role, Member Status, Joined On, Exit Date, Total Days Spent, Cash Given, Gift Estimated Amount), Group Donations modal (Group Member Name, Email, Phone Number, Event/Category, Gift/Cash, Donated On, Donated Quantity, Amount; pink rows = organization donations), shared events grid (Group Name, Event Name, Event Description, Shared by) and event shared history modal, group chat panel (messages, send, delete, notification polling `get-chatbot-notification`). Confirmations by SweetAlert; toasts: "Deleted Successfully.", "Exited Successfully.", "Joined Successfully.", "Rejected Successfully." (failure texts "Deleted Falied.", "Exit Falied.", "Rejected Falied." with the legacy spelling).
G4 Organization View: Referred grid (Org ID, Organization Name, Principal Name, Address, City, Country, Zip Code, Phone Number, Referred On, Referred By), Invited grid (Org ID, Organization Name, Principal Name, Invited Date, Invited by, Status with Join/Reject links); data `GetDonorOrganizationsDetails` {DonorId, ActionId=1}; accept/reject uses the same route with ActionId=4 and Status 1/2 via GET; toast "{Joined|Rejected} Successfully." (title "Organization Details") then redirect `/org-view?activeTab=...` after 3 s.
APIs called by group/organization screens (owned by slice A; procedure names from the repositories): `save-group` -> `[Donor].[SaveGroupDetails]`, `GetCreatedGroupList` -> `[Donor].[GetGroupViewList]`, `save-groupmember` -> `[Donor].[SaveGroupMemberDetails]`, `update-group-operations`/`delete-group`/`delete-group-member`/`exit-group-member` -> `[Donor].[GroupOperations]`, `new-groupmembers` -> `[Donor].[GetNewGroupMembers]`, `update-group-mailsent` -> `[Donor].[MailSentUpdateNewMembers]`, `GetGroupMessages` -> `[Donor].[GetGroupMessage]`, `get-chatbot-notification` -> `[Donor].[GetGroupNotificationCount]`, `get-group-donations` -> `[Donor].[GetGroupDonationByGroupAdmin]`, `GetSharedEventsByGroup` -> `[Donor].[GetSharedEventsByGroup]`, `GetDonorOrganizationsDetails` -> `[Donor].[GetDonorOrganizationDetails]`, `UpdateReadInvitation` -> inline `UPDATE [Donor].[DonorGroupMembers] SET IsReaded=1 WHERE GroupId={GroupId} AND GMemberId={GMemberId}` (int concatenation).

---------------------------------------------------------------------------------------------------

## 3 Shared infrastructure and shared database objects

### 3.1 Solution layout (projects)

| Project | Target | Role |
|---|---|---|
| ECOSystem (MVC) | netcoreapp2.2, MVC 2.2 compatibility | Razor site: areas DonorManagement, EMS, VMS, eForms, ParentAlerts, SuperAdmin, Samples; controllers Login, Home, ErrorLog, Organization, MattMoneySettings, UpdatePaymentStatus. |
| ECOSystem.API | netcoreapp2.2 | Web API for DMS, EMS, VMS + authentication; RestSharp 106.12, ZXing.Net, BarcodeLib. |
| ECOSystem.Framework | netcoreapp2.2 | shared helpers: Extension (17 files), Helper (ConversionHelper, DataMapper, EncryptionHelper, ErrorLogHelper), CommonMethods (Excel export/import through GemBox.Spreadsheet, file read, OTP, IP), CommonURLRouting (all MVC route constants), CommonVariable (104 KB of parameter-name constants), DataValueBase (parameter bag), EnumCommand, MessageCatalog, ResultArgs. |
| ECOSystem.DBEngine | netcoreapp2.2 | `SQLServerHandler` (System.Data.SqlClient 4.8.2). |
| ECOSystem.Common | netcoreapp2.2 | **empty project** (only the csproj, no code). |

### 3.2 Framework and data access pattern

- Every query goes through `ISqlServerHanlder` (sic): `FetchData`, `FetchDataAsync`, `ExecuteCommand`, `ExecuteCommandAsync`, `ExecuteScalar(Async)`, `FetchDatabyClass<T>`, `FetchXmlReader`; command type `SQLStoredProcedure`, `SQLStatic` or `SQLDynamic`; result kinds DataSet, DataTable, DataReader, DataView, Scalar, XmlReader. Parameters are an ordered `DataValue` bag of (name, value, `EnumCommand.DataType`) with types Varchar, nVarchar, Int, Int16, Int32, Int64, BigInt, Decimal, Double, Money, Date, DateTime, smalldatetime, bit, Xml, etc. Proc parameter names are the bag names (no `@`).
- Connection string from `ConnectionStrings:OptionCConnString`; **CommandTimeout = 0 (no timeout)** on all commands; one `SqlConnection` field per handler (transient registration).
- `ResultArgs`: Success, RowsAffected, IsDeadLock, ReturnValue, RowUniqueId, `DataSource` {Data, Table, TableSet, TableView, Scalar}. Success is true when no exception, not when the proc reports a business failure.
- The API controllers call repository methods that catch and log every exception (`ErrorLog.WriteLog`) and return an empty `ResultArgs`; controllers then read `result.DataSource.Table` without null check in several places (GetUpcomingEventDetails, GetExploreEventDetails).
- API registers repositories as transient in `Startup.ConfigureServices`; also registers `AppDbContext` (Entity Framework SQL Server) which no DMS action uses.
- `ConversionHelper` (ToInt32/Int64/Decimal/DateTime/Boolean ..., FormatSQL, TosqlDate), `DataTableExtension`, `StringExtension` (21 KB), `DateTimeExtension` etc. are generic utilities (not catalogued method by method).

### 3.3 Authentication and authorization approach

1. Sign-in is in the MVC `LoginController` (page `Login/Index`, also routes `chmsedv-auth`, `auto-login`, `switch-role`, `mobileapp-user`, `admin-dashboard`, `super-admin-dashboard`, `user-dashboard`, `register`, `landing`, `change-password`). It POSTs credentials to API `ecosystem-auth` (`AuthenticationController.Post`, route constant `EcoSystem_CommonVariables.auth`).
2. API `Post`: (a) if `LoginTranferId` is sent, loads the user name and **stored password** from `[dbo].[GetUserDetailsbyTransferId]` (single sign-on transfer from CHMS/OptionC); (b) checks `[dbo].[IsNonOptionCUser]` (email); if the user is an OptionC (school) user, validates against the external OptionC API (`OptionCapi`/`OptionCAuthapi` settings, token then user info) and syncs name, gender, OptionCUserId, OptionCOrgId, role into EcoSystem users; (c) `[dbo].[UserAuthentication]` with user name and password (clear text parameter; hash scheme unknown, `EncryptionHelper.HashPassword/VerifyPassword` use PBKDF2 10 000 iterations but no caller was seen in this slice); (d) mobile app / Acutis call path accepts a shared static token (`AppSettings:Token`) and then issues a JWT with no user check; (e) issues a JWT (HS256, key `AppSettings:Key`, 1 hour, only `ClaimTypes.Name`) and returns the whole user row (DMSRoleId, VMSRoleId, MasterUserId, MM_RefId, OrgId, token, IsDMSAccess, IsEMSAccess, IsVMSAccess, ZoomAPIKey, ZoomAPISecret, password column ...) as JSON to the browser.
3. MVC stores the user in the server session (30 min idle, in-memory cache, HttpOnly cookie): keys `UserId`, `UserName`, `Email`, `OrgId`, `DMSRoleId`, `VMSRoleId`, `MasterUserId`, `MM_RefId`, `MMRefId`, `token`, `DonorAPIurl`, `IsDMSAccess`, `IsEMSAccess`, `IsVMSAccess`, `IsOptionCUser`, `LandingEventId`, `SurveyId`, `IsDirectlanding`, `MattmoneyOrgId`, `LoginUserPassword` (the user's password), `ZoomAPIKey`, `ZoomAPISecret`, `AdminOrgName`, `IsMobileAppUser`, `DMSURL`, `DMSFilepath`, `SwitchRoleId`, `UserSwitchRoleId`, `SignInMode`, `Menus`, `CurrentLayout`, `GroupId`, `HaveDMSOrgAccess`, `IsOptionCOrganization`.
4. Roles: DMS role id (SRoleId) selects the dashboard/menu: super admin (layout `_LayoutSuperAdmin`), admin (`_LayoutDMSMenu`), end user donor (`_LayoutEndUser`); `switch-role` toggles. The menu itself is generated from the database (`get-user-menu-list` -> `[Donor].[GetMenuList]`, `[Donor].[GetUserRoleAndAccess]`) and stored in session `Menus`; `_LayoutDMSMenu.cshtml` also contains a static menu (hrefs: account-view, addtocart, addtowishlist, admin-dashboard, admin-survey, donation-list, donor-list, donor-survey, event, Event-list, feedback-add, group-list, in-hands, my-committments, my-giving, org-view, profile, subscription, survey, user-dashboard, donation-summary [broken], donorcommitment-list, donor-report, feedback-reply, group-details-report, matt-money, new-tree-view, organization-details-report [no view], the-giving-tree).
5. Authorization enforcement: none server side in MVC (only client `CheckUserIDSession`); API enforces only "has a valid JWT". Access flags `IsDMSAccess/IsEMSAccess/IsVMSAccess` and DMS role id are used by the browser to show or hide menu items.
6. Dangerous login surface: `Login/SetSessionStorage` (GET) deserializes a JSON from the query string into session keys UserId, OrgId, token, DMSRoleId, IsDMSAccess, ... without any check, allowing anyone to fabricate a session; `Login/Index` and `auto-login` accept ids and flags from query strings.
7. Cross-system: sessions are shared by passing encrypted query-string values (`EDV_EncryptValue`, AES with a fixed salt and a static key setting) for invitation/share links.
8. CORS: API policy "AllowOrigin" = any origin, any method, any header, with credentials; MVC policy "AllowAll".
9. HTTPS: `RequireHttpsMetadata = false` for JWT; `https_port` setting present in both appsettings.

### 3.4 Mail sending

- Single sender: `MailService.SendMail(subject, content, to, cc=null, attachmentFiles=null)` in ECOSystem.API\Data (MVC has the same class in namespace `ECOSystem.Data`, same use). SMTP via `System.Net.Mail.SmtpClient`, settings from `ConfigurationSettings.json` section `SMTPMailConfig` (keys: SendMailFlag, SMTPServer, SMTPPort, DisplayName, MUserName, MPassword, IsSSLEnabled, ContactUsMailId, CCMailId, LoginURL) and `SMTPConfig:ContactUsMailId`. The sender is on Office 365. `SendMailFlag != "1"` silently disables all mail (returns false). Synchronous send, one `SmtpClient` per mail, one recipient per call, failures only logged.
- Template: `FormatMailContent` wraps the body in a bordered section with a logo image `{LoginURL}/Images/optioclogo_email.jpg` and a footer "DISCLAIMER ... contact us via {ContactUsMailId}". The literal text "URL" in the content is replaced by a "Login Now" button linking to `{LoginURL}/find-school`. Other formatters exist (lesson plan submission, notification, parish mail) for other products.
- Mail sent by this slice: survey invitation (SV11), group invitation (G6). Other callers in login flow: `SentPasswordToNewUser`, `SentPasswordToNewVolunteer`, `SentPasswordToAdmin` (sends a password in the mail body) in `LoginController`.

### 3.5 File upload paths

| What | Written by | Path pattern (base `ApplicationFilePath:StaticFilePath`) | Read back from |
|---|---|---|---|
| Legacy event image | EventDetails.SaveUniqueFile | `\Attachment\Donor\EventImages\{file}` | `DocBaseURL` + path (not verified) |
| Survey image | FeedbackDetails.SaveSuveyImageFile | `\Attachment\EcoSystem\Survey\{OrgId from session}\{name}_{timestamp}{ext}` | `{DocBaseURL}/Attachment/EcoSystem/Survey/{orgId}/{imageName}` |
| Default survey image | FeedbackDetails.DefaultSaveSuveyImageFile | `\Attachment\EcoSystem\DefaultSurvey\{name}_{timestamp}{ext}` | `{DocBaseURL}/Attachment/EcoSystem/DefaultSurvey/{imageName}` |
| EMS event cover image (read only here) | EMS area | `/Attachment/EcoSystem/EMSCoverImage/` | `{DMSFilepath}` + path |
| EMS sponsor logo (read only here) | EMS area | hidden `EMSSponsorlogo` value | `{DMSFilepath}` + value |
| Non-OptionC organization logo | SuperAdmin Organization.SaveUniqueFile | `\Attachment\EcoSystem\NonOptionCOrganizationLogo\{name}_{OrgId}{ext}` | |
| Donor import template | config `FamilyModuleUpload:DonorImportTemplate` | `ImportTemplete\DonorListImport.xlsx` | |
- No upload action validates extension, MIME, size or sanitizes the file name (path characters in the name, overwrite). Files land in a folder that is served by the doc web site.
- Config keys of the section `ApplicationFilePath`: FamilyPortal_BasePath, Viper_BasePath, Documentation_BasePath, StaticFilePath, RCLogoPath.

### 3.6 Payment gateway (Matt Money, "MM", ACH/Fuze) - names only

- External payment service "Matt Money" (MM): API base `AppSettings:MMAPIurl`; endpoints used: `api/MMPayment/MMAccessToken` (POST, returns `ResultCode`, `ResultDetail`), `api/MMAutoPayment` (POST JSON {OrgId, MMUserId, PaymentAmount, PaymentId}), browser redirect `profile?AccessToken=...`/`profile?OrgID=...`.
- Settings (names): `AppSettings:MMAPIurl`, `MMOgdId`, `MMFuzeId`, `MMMerchantId`, `DMSURL`, `DMSRedirectUrl`, `RediretAccountSetupUrl`, `EMSRedirectUrl`, `AchFuzeTestingOrgId`.
- Local objects: tables/columns `MM_RefId`, `MMOrganizationId`, Fuze id, merchant id, `IsAchEnable`; procedures `[dbo].[UpdateMMSettings]`, `[dbo].[UpdateMMUserId]`, `[dbo].[UpdatePaymentStatus]`, `[Donor].[UpdatePaymentInfo]`, `[ACH].[UpdateFailedTransactionInfo]`, `[Donor].[SaveDonationDetails]`; tables `Donor.Donations` (columns seen: TransactionOn, FuzeId, ACHTransactionRefId, RecurringTransactionId).
- Inbound callbacks exposed by the MVC site with no authentication: `POST api/MattMoneySettings` (OrganizationId, MMOrganizationId, FuzeId, MerchantId, AchEnable -> `[dbo].[UpdateMMSettings]`), `POST api/MattMoneySettings/update-Mattmoney-userid` (IsBacktoOrg, MMUserId, Id; also writes session `MM_RefId`), `POST api/UpdatePaymentStatus` (ACHTransactionRefId, FuzeId, PaymentStatus -> `[dbo].[UpdatePaymentStatus]`), `GET api/UpdatePaymentStatus/update-wishlist` (DonationInfo string of `$`-separated, `,`-separated donations: saves each donation, calls `api/MMAutoPayment` with the session MM_RefId, writes success/failure rows via `[Donor].[UpdatePaymentInfo]` / `[ACH].[UpdateFailedTransactionInfo]`, returns a table of Orgname, Eventname, Amount, Paymentstatus, Paymentdetails). Also stub methods `Get`, `Get(id)`, `Put`, `Delete` that return sample data (`value1`, `value2`).
- Payment flow summary (donor to event): save pending donation row -> request MM access token -> browser opens MM profile page -> MM calls back `api/UpdatePaymentStatus` / `UpdateEcheckPaymentDetails` -> failed ones listed by the failed-donation report.

### 3.7 Configuration keys (names only)

- API `appsettings.json`: `AppSettings:key`, `AppSettings:Token`, `ConnectionStrings:OptionCConnString`, `https_port`, `Logging:LogLevel:Default`, `AllowedHosts`.
- MVC `appsettings.json`: `ConnectionStrings:OptionCConnString`, `https_port`, `AppSettings:DonorAPIurl`, `MMAPIurl`, `DMSURL`, `MMOgdId`, `MMFuzeId`, `MMMerchantId`, `EMSAPIurl`, `Logging`, `AllowedHosts`. `appsettings.Development.json` exists in both (not read for values).
- `wwwroot\AppData\ConfigurationSettings.json` (both projects; read through `SISSessionRepository.Configuration`, cached statically; the MVC one is read by relative path from the app base directory): sections `SMTPMailConfig`, `SMTPConfig`, `ApplicationFilePath`, `AppSettings` (OptionCBaseURL, OnlineFormBaseURL, CommunitySupportBaseURL, OptionCLMSBaseURL, FamilyBaseURL, DocBaseURL, eFormsBaseURL, ReportsBaseURL, ReportsBaseURLV2, ReportCardsURL, StorageConnectionString, OptionCAPIBaseURL, AchFuzeTestingOrgId, DonorAPIurl, DMSURL, DMSRedirectUrl, MMAPIurl, MMOgdId, MMFuzeId, MMMerchantId, EMSAPIurl, OptionCapi, RediretAccountSetupUrl, OptionCAuthapi, EMSRedirectUrl, ParentAlertExePath, ParentAlertAttachmentExePath, MaxFileSizeParentAlertCkEditor), `FamilyModuleUpload` (SiteName, NewStudentsPhysicalDir, StudentUpdatesPhysicalDir, NewStudentsCompletedDir, SchoolMealBaseURL, NewStudentsTempDir, DonorImportTemplate, VolunteersImportTemplate, NewStudentsTempVDir, NewStudentsTemplateFile, SuccessMsgTo/CC/BCC, DefaultMsgFrom, HelpPageLinkFormat, HelpPageUseQueryString), `FileLibrary`, `SupportDocuments`, `SiteDetails` (LoginMode, DefaultFeature, ParentAlertChanges, SiteText), `SecureMessageMail`, `EdFiSettings`.
- Hard-coded encryption: AES (PBKDF2 salt constant in code) with a key constant in `EncryptionHelper`; `CryptoEngine` TripleDES ECB with the same key. Key values not recorded here.
- **Plaintext SMTP credentials, a cloud storage account connection string and a signing key are present in the committed configuration files; the AppData folder sits in `wwwroot` (served by `UseStaticFiles` in the MVC project). Values intentionally not reproduced.**

### 3.8 Logging

- `ErrorLog` (ECOSystem.Framework.Helper): writes text files `{AppBaseDirectory}\ErrorLog\{yyyy}\{M}\Log_{date}.log` and `APILog_{date}.log` with message, source, stack trace; never throws. No rotation. Failures are swallowed.
- MVC `ErrorLogController` exposes these files (see defect DEF-B.4): route `ErrorLog/{*path}` lists folders/files, returns file content as `text/plain`; action `Delete(path)` deletes a file. No authentication.
- `OrganizationController` (MVC, three empty actions): routes `organization-info` (list: Organization ID, Organization Name, Active Events, Donors Count, Fund-raised), `organization-details` (school organization info: School Type, address, Diocese, Admin Username, Admin Password label, Students, Staff, Alumni counts: **school (CHMS) product screen**), `mattmoney` (Matt Money setup form: service fee plan, fee paid by Payor/Payee, one-time annual or per transaction, auto-withdrawal, eCheck limits and fees, credit-card setup fee, refundable options). The three views fetch data through JS; the APIs are not in this slice.

### 3.9 Shared database objects (stored procedures and tables) used by both Event and Donor

No DDL was found. Names below are taken from calls. Schemas: `dbo` (platform / users / organizations), `Donor` (DMS), `Survey`, `EMS`, `VMS`, `ACH`, `DynamicForm` (eForms), `Alerts` (ParentAlerts).

| Object | Kind | Evidence | Used by |
|---|---|---|---|
| `dbo.Users_Base` | table | inline SQL comment in `DonorDetailsRepository` (`select top 10000 * From dbo.Users_Base`) | EcoSystem user master (Event, Donor, Volunteer) |
| `dbo.users` | table | joined in eForms updates | school (CHMS) users; not Donor/Event |
| organization master (name unknown) | table | `dbo.GetOrganizations`, `dbo.SaveOrganizations`, `OrgId`/`OrganizationId` everywhere | shared; columns seen: OrganizationId, OrganizationName, MMOrganizationId, FuzeId, MerchantId, IsOptionCOrganization, EDV start/end date, EMS/DMS/VMS access flags, logo |
| roles / access rights (names unknown) | tables | `dbo.GetEcoSystemAccessRights`, `[Donor].[GetUserRoleAndAccess]`, `DMSRoleId`, `VMSRoleId`, `IsDMSAccess` etc. | shared |
| countries / states | tables | `getdonor-report` returns StateName/ID; EMS `SupportData` screens CountryView, StateView | shared lookup (EMS SupportData and Donor profile) |
| `Donor.Donations` | table | inline SQL | Donor, recurring donations |
| `Donor.DonorGroupMembers` | table | inline SQL | Donor groups |
| `Donor.MyWishlist` | table | inline SQL in DMS_MyActivities | Donor + Event (wishlist of events) |
| `Donor.SurveyAnsweredDetails` | table or view | inline SQL | survey answers |
| `Survey.SurveyDetails` | table | inline SQL (columns SurveyId, SurveyTitle, OrgId, IsDeleted) | survey master |
| `EMS.Notifications`, `EMS.Ticketing_Ref` | tables | inline SQL in EMS code | Event (not this slice) |
| `ACH.*` | schema | `[ACH].[UpdateFailedTransactionInfo]` | payments |

### 3.10 Other areas: scope and links

| Area | What it is | Belongs to | Link to Event/Donor |
|---|---|---|---|
| eForms (`ECOSystem\Areas\eForms`) | Dynamic online-forms engine of the school (CHMS) product: form designer, templates, preview, PDF export, field mapping, Excel import, staff/parent/student response screens, SMS history. 7 controllers, schema `DynamicForm`, routes such as `eforms-list`, `active-forms`, `view-online-forms`, `template-forms`; joins `dbo.users`; menu appears in `_LayoutCommunicationMenu` (Communication product, flag `IsCommunicationAccess`). | none (school/communication product) | No reference to the Donor schema, DMS or EMS was found in its code. Only shares the platform (login session, `dbo.users`, layout menu). |
| ParentAlerts (`Areas\ParentAlerts`) | Parent alert/message system (new alert, status, upcoming, on-hold, error lists, family preferences, health check, job listing, attachments) of the school product; schema `Alerts`, procs `Alerts.*`, setting `ParentAlertExePath`, `ParentAlertAttachmentExePath`, `MaxFileSizeParentAlertCkEditor`. | none | No Donor or Event code reference found; shares only platform layout/session. |
| SuperAdmin (`Areas\SuperAdmin`, controller `Organization`) | Platform administration: Add/Edit Organization (`add-organization`; OptionC or non-OptionC organization, access toggles EMS, DMS, VMS, EDV start/end dates, Matt Money organization id, Fuze id, merchant id, address, admin e-mail which triggers `Login/SentPasswordToAdmin`), Organization Access Rights (`ecosystem-accessrights`: per-organization EMS/DMS/VMS toggles with start and end dates), General Setting (`general-setting`: chat visible hours -> `save-chat-delete-time`), non-org success page, logo upload. APIs `get-organizationSetup`, `save-organization`, `get-ecosystem-accessrights`, `save-chat-delete-time` in DMS_SuperAdminController (procs `[dbo].[GetOrganizations]`, `[dbo].[SaveOrganizations]`, `[dbo].[GetEcoSystemAccessRights]`, `[dbo].[GetSuperAdminDashboardDetails]`, `[dbo].[GetGroupChatDeleteTime]`). Rules: EMS access is mandatory and one of DMS/VMS must be enabled; school e-mail mandatory for Matt Money setup. | Shared by Event, Donor and Volunteer | It is the tenant/organization and licence setup that switches Event (EMS) and Donor (DMS) on per organization; also holds the default-survey and default-survey-report pages (Donor). |
| Samples (`Areas\Samples`, controller `Grid`) | Three UI demo pages (BasicGrid, ColumnFixedGrid, DatatableFixedColumnGrid) using a VMS model; plus `DonorManagement\Views\Sample` (Add, Index, Tree; routes `sample-view`, `sample-add`, `sample-tree`; `SampleController`). | none | Demo only. |
| EMS (`Areas\EMS`, 20 controllers) | Event Management System: events, tickets, registration, sponsors, speakers, budget, checklist, badges, attendees, discounts, photo gallery, zoom, post-event evaluation (`AdminEventSurvey`, `EventSurvey`), participant portal. | Event | This is the real Event product; Donor reads its events (2.1.0). Not part of this inventory slice. |
| VMS | Volunteer area | Volunteer | Out of scope; linked through `IsVMSAccess`, the Volunteer button on event cards and `GroupInfo` views duplicated in VMS. |

---------------------------------------------------------------------------------------------------

## 4 Database objects table (stored procedures and inline SQL touched by this slice)

Bodies are NOT available (no .sql). "Mode" = the call kind in the handler. Columns of results are inferred from the JavaScript.

| # | Object | Caller | Mode | Parameters (names as sent) | Result shape (inferred) |
|---|---|---|---|---|---|
| 1 | Donor.GetEventDetails | MVC EventDetailsRepository (GetEventDetailsByID, GetEventList/delete) | FetchData table | ActionID, EventID, SearchByID | EventID, Name, Startdate, EndDate, Image, Link, Goal, Description, Venue |
| 2 | Donor.SaveEventDetails | MVC EventDetailsRepository | ExecuteCommand | ActionID, EventID, EventName, EventImage, EventLink, EventGoal, Description, Startdatetime, Enddatetime, Venue, PostedByOrg, PostedByUserID, EventCreatedBy, UpdatedBy | success only |
| 3 | Donor.GetEventDetailsByDonorAdmin | API A3 | FetchDataAsync set | OrganizationId, StatusId, StartDate, EndDate | Table events (EventId, EventName, IsKind, FundRaisingAmount, FundsRaisd, CreatedOn, DonorCount, StartDate, EndDate, Venue, DefaultStartDate, DefaultEndDate); Table1 (StatusId, EventStatus) |
| 4 | Donor.SaveWishList | API A2 | FetchDataAsync table | DonorId, EventId | rows when already exists |
| 5 | Donor.GetEventInformation | API A4 | set | DonorId, ActionId | Table events, Table1 organizations |
| 6 | Donor.SaveSharedEventsViaGroup | API A5 (list) and A6 (save) | set | DonorId, ActionId, EventId, GroupId (csv), Description | list: GroupId, GroupName, IsFamilyGroup; save: GroupName, EventSharedSuccess |
| 7 | Donor.GetExploreEventDetails | API A7 | FetchData set | EventId | 3 tables: event, sponsors, gallery |
| 8 | Donor.GetUpComingEventDetails | API A8 | FetchData table | OrgId | eventID, eventName, fundRaisingAmount, amount, startDate |
| 9 | Donor.GetDetailsforDonation | API A9 | set | DonorId, EventId, OrgId | unknown |
| 10 | Donor.SaveCommittments | API A10 | ExecuteCommandAsync | CommitmentId, EventId, DonorTypeId, DonatedByGroup, DonatedDonorId, ItemId, CommittedQuantity, CommittedOn | success only |
| 11 | Donor.GetEventInfo | API A11 (OrgId, ActionId=2) and D2 (OrgId, EventId, UserId) | set / table | as listed | A11: EventName, EventID, IsShow, Id, IsEventSurvey; D2: event header |
| 12 | Donor.UpdateEventFundStatus | API A12 | set | OrgId, ActionId, Eventlist, Eventstatus, Surveystatus | none used |
| 13 | Donor.EditRecurringTransaction | API D3 | set | TransactionId | recurring donation (Table[0].DonationFequency ...) |
| 14 | Donor.SaveDonationDetails | API D4, D6 | scalar | OrgId, EventId, DonorTypeId, DonorId, DonatedBy, DonationFequency, Amount, RecurringDate, EffectiveFrom, AuthorizedUntil, TransactionOn, RecurringDays, PrayerIntention, OrgDonationCategoryId, SharedEventGroup | new donation id |
| 15 | Donor.UpdatePaymentInfo | API D5 | scalar | DonationId, RefId, FuzeId, TotalAmount, AccountType | none |
| 16 | Donor.GetDonorProfile | API repo (unused method) | table | none | unused here |
| 17 | inline DELETE Donor.Donations | API D6 | static | TransactionId concatenated | future unprocessed recurring rows deleted |
| 18 | Donor.GetFeedbackOnDonor | API FB1 (save), FB2 (list) | ExecuteCommandAsync / set | save: ActionId, DonorId, Feedback, FeedbackTypeId, OrgId, EventId; list: ActionId, DonorId, OrgId | list: Table (OrgID, OrgName, Responded, TotalFeedback), Table1 (feedback rows), Table2 (organizations); ActionId 2: Table events |
| 19 | Donor.GetFeedbackOnDonorAdmin | API FB3 (list), FB4 (reply) | set | list: DonorId, OrganizationId, EventId, FeedbackTypeId, StartDate, EndDate; reply: FeedbackId, ResponseByAdmin, RespondedBy | Tables 0..4 |
| 20 | Donor.SaveSurveyDetails | API SV2 | scalar | EventId, SurveyId, OrgId, CreatedBy, SurveyTitle, ImageName, SurveyXml, StatusId, Isdefaultsurvey | survey id (unused) |
| 21 | Donor.SaveSurveyResult | API SV5 | scalar | DonorId, EventId, SurveyXml | none |
| 22 | Donor.GetSurveyDetails | API SV6 | set | OrgId | table (event surveys), table1 (default surveys) |
| 23 | Donor.DeleteSurveyQuestion | API SV8 | set | QuestionId | none |
| 24 | inline DELETE Survey.SurveyDetails | API SV8 | static | SurveyId concatenated | hard delete |
| 25 | Donor.FetchAdminSurvey | API SV3, SV4 | set | SurveyId, OrgId, EventId, Isdefaultsurvey, or DonorId, ActionId, SurveyId, EventId | question rows |
| 26 | Donor.GetSurveyQuestionDetails | API SV3 | set | EventId | Table1: SurveyTitle, SurveyId, QuestionId, Question, QuestionType, QuestionOptions |
| 27 | Donor.ShareSurveyDonorList | API SV9 | set | OrgId, SurveyId | donors, groups |
| 28 | Donor.FetchSurveyQuestions | API SV10 | table | DonorId | donor survey list |
| 29 | Donor.FetchShareSurveyDonorList | API SV11 | FetchData table | SurveyId, Email, GroupIds | Email column |
| 30 | Donor.SurveyOptionBasedValuesGet | API SV7 | table | QuestionId, Option | donors by option |
| 31 | Donor.FetchSurveyAnsweredDonors | API SV14, SV15 | table | QuestionId, ActionId | |
| 32 | Donor.FetchSurveyReportDetails | API SV16 | set | OrgId, QuestionId, SurveyId | table, table1, table2 |
| 33 | Donor.FetchDefaultSurveyReportDetails | API SV17 | set | none | table |
| 34 | Donor.Savesurveysetting | API SV18, SV19 | scalar / set | OrgId [, Isdefault, ID, Isevent, ActionId] | Table: Id, Isdefault, Isevent |
| 35 | Donor.FetchAndSaveDefaultSurvey | API SV20 | table | none | |
| 36 | (empty procedure name) | API SV21 | ExecuteCommandAsync | Question, Answers, DonorId | always fails |
| 37 | inline SELECT COUNT ... Survey.SurveyDetails | API SV12 | static | SurveyTitle (injectable), OrgId, SurveyId | GetCount |
| 38 | inline SELECT * Donor.SurveyAnsweredDetails | API SV13 | static | SurveyId, EventId | answer rows |
| 39 | Donor.Report_GetDonorList | API RP2 | FetchData set | OrgId, DonatedEventsCount, DonorAge, FundDonated, DonorStatus, DonorState, StartDate, EndDate | 2 tables |
| 40 | Donor.GetTreeDonation | API RP3 | set | OrganizationId, EventId | Table events, Table1..Table5 levels, Table6 totals |
| 41 | Donor.TreeDonationOnGroup | API RP3 | set | OrganizationId, EventId | Table events, Table1 groups, Table2 total |
| 42 | Donor.GetEventDOnors | API RP4 | set | OrganizationId, EventId | Table events, Table1 donors |
| 43 | Donor.GetGivingTree | API RP5 | set | EventId | Table (SharedBy, SharedTo, UserName, Amount), Table1 (EventID, EventName, RaisedAmount) |
| 44 | Donor.GetGroupReport | API RP13 | set | GroupId, OrgId | Table, Table1 |
| 45 | Donor.ReportDonorList | API RP6 | set | OrganizationId, Onlyfilters, StateId, DonorStatus, EventCountStartRange, EventCountEndRange, DonorAgeRange, AmountStartRange, AmountEndRange, StartDate, EndDate | Table (+ Table1 when filters) |
| 46 | Donor.ReportEventDonationSummary | API RP7 | set | OrganizationId, Onlyfilters, FilterId, DonorType, EventId, EventStatus, StartDate, EndDate | Tables 0..2 |
| 47 | Donor.ReportOrgDonationSummary | API RP8 | set | OrganizationId, FilterId, CategoryId, DonorType, StartDate, EndDate | Tables 0..3 |
| 48 | Donor.ReportFamilyDonation | API RP9 | set | OrganizationId, FilterId, FamilyGroupId, StartDate, EndDate | Table, Table1 |
| 49 | Donor.ReportIndividualDonation | API RP10 | set | OrganizationId, FilterId, DonorId, StartDate, EndDate | Table, Table1 |
| 50 | Donor.FailedOnlineDonations | API RP11 | set | OrganizationId, StartDate, EndDate | Table (DonorName, Email, PhoneNumber, EventName, GroupName, DonatedOn, PaymentType, PaymentStatus, Amount, IsOrgDonation) |
| 51 | Donor.FetchAllFailedTransactions | API RP12 | set | OrgId, StartDate, EndDate, ActionId | Table (..., SubmittedOn, Reason, ChequeAmount, CategoryName, IsOrgDonation) |
| 52 | dbo.UserAuthentication, dbo.IsNonOptionCUser, dbo.GetUserDetailsbyTransferId, dbo.SelectAdminRoleInMultipleOrganization, dbo.GetEVDAccessOrganizationList | API AuthenticateService | set / table | credentials, ids | user row incl. roles, access flags, org |
| 53 | Donor.GetMenuList, Donor.GetUserRoleAndAccess, Donor.EVuserDMSauthorization, dbo.ValidateUserViaEmail, dbo.UserPasswordUpdation | API Authentication/DMS_LogIn | various | | menu, role, password update |
| 54 | dbo.GetOrganizations, dbo.SaveOrganizations, dbo.GetEcoSystemAccessRights, dbo.GetSuperAdminDashboardDetails, dbo.GetGroupChatDeleteTime | DMS_SuperAdmin | various | | organizations and access rights |
| 55 | dbo.UpdateMMSettings, dbo.UpdateMMUserId, dbo.UpdatePaymentStatus, ACH.UpdateFailedTransactionInfo | MVC MattMoneySettings / UpdatePaymentStatus | ExecuteCommand | see 3.6 | |
| 56 | Group procs (SaveGroupDetails, GetGroupViewList, SaveGroupMemberDetails, GroupOperations, GetNewGroupMembers, MailSentUpdateNewMembers, GetGroupMessage, GetGroupNotificationCount, GetGroupDonationByGroupAdmin, GetSharedEventsByGroup, GetDonorOrganizationDetails) | DMS_MyProfile (slice A) | various | see 2.5 | |
| 57 | inline UPDATE Donor.DonorGroupMembers | DMS_LogIn UpdateReadInvitation | static | GroupId, GMemberId concatenated | |

(Rows 1 to 51 are the 45 procedures plus 5 inline statements of this slice; rows 52 to 57 list infrastructure and slice A objects for reference and are not counted in 1.3.)

---------------------------------------------------------------------------------------------------

## 5 Defects and security issues

Severity: C critical, H high, M medium, L low.

| ID | Sev | Where | Defect |
|---|---|---|---|
| DEF-B.1 | H | EventDetails.SaveEventDetails | Organization id 8931, user ids 130721 and 1 are hard-coded into every event save; session org/user are ignored. Every event is posted by the same org. |
| DEF-B.2 | H | EventDetails (all) | No server-side authentication on any MVC action; guard is client JavaScript only. Save, delete, upload, mail and survey image upload are open to anonymous callers. |
| DEF-B.3 | C | API (all slice controllers) | Authorization is only "valid JWT"; every id (`DonorId`, `OrgId`, `OrganizationId`, `UserId`, `CreatedBy`, `RespondedBy`) comes from the request, no claim check: any user can read other organizations' reports, reply to feedback, delete surveys, change event/survey settings. |
| DEF-B.4 | C | MVC ErrorLogController | Route `ErrorLog/{*path}` has no authentication and builds a file path by concatenation: a request like `/ErrorLog/..\..\wwwroot\AppData\ConfigurationSettings.json` can read any file reachable by the process; `Delete(path)` deletes files the same way (the `Replace("/ErrorLog/","")` is bypassable). The listing filter compares the extension against names without a dot, so it never filters. Remote file read and delete. |
| DEF-B.5 | C | wwwroot\AppData\ConfigurationSettings.json (both projects) | Plain-text SMTP login, cloud storage connection string and other settings are committed inside `wwwroot` and served as static content in the MVC project; appsettings holds the JWT signing key, shared static `Token` and DB connection string. All must be rotated and moved to a secret store. (Values not copied here.) |
| DEF-B.6 | C | Login.SetSessionStorage (MVC) | Anonymous GET writes UserId, OrgId, token, roles and access flags into the session from a query-string JSON: full authentication bypass of the MVC site. |
| DEF-B.7 | H | AuthenticationController.Post | Static `AppSettings:Token` equality grants a JWT without user validation; LoginTransferId flow reads the stored password; the whole user row (including password column and Zoom secrets) is returned to the browser; session keeps `LoginUserPassword` and Zoom API secret in memory. Password hash scheme unknown (clear text proc parameter). |
| DEF-B.8 | H | JWT/CORS | Only name claim, no role/org claim, 1 hour lifetime; `RequireHttpsMetadata=false`; CORS allows any origin with credentials; token is rendered into the DOM (`Login_token`, `txtToken`) and appended to every Ajax call. |
| DEF-B.9 | H | DMS_Survey.CheckExistSurveyName | SQL injection: `SurveyTitle` concatenated into a SELECT. |
| DEF-B.10 | H | DMS_Survey.DeleteSurveyDetails | Hard `DELETE FROM [Survey].[SurveyDetails]` by id, no owner check, no "has answers" check (the rule exists only in the browser), executed by GET. |
| DEF-B.11 | H | State change via GET | AddWishList, SaveSharedEventsViaGroup, SaveEventFundstatus, SaveFeedbackByDonor, SaveFeedbackByAdmin, SaveDonationDetails, UpdateDonationDetails, AddMMAccount, ShareSurvey, DeleteSurveyDetails, SaveSurveySetting, DeleteEventDetails: CSRF-prone, cached, logged in URLs. |
| DEF-B.12 | H | Stored XSS | Feedback text, survey titles, questions, options, group and event names, donor names are concatenated into HTML strings without encoding (feedback-add.js, feedback-replied.js, Survey.js, DonorSurvey.js, reports, events.js). TempData values (`Title`, `ImageName`, `StartDate`, `EndDate`) are written raw inside JavaScript string literals in AdminSurvey/EventList. |
| DEF-B.13 | H | DMS_EventDonation.SaveDonationDetails | Amount, frequency, dates, ids are trusted from the client (query string JSON); donation row is created before the gateway call (orphans on failure); no transaction; gateway call is synchronous with infinite timeout, URL built by concatenation without encoding; response parsing not null-checked. |
| DEF-B.14 | M | DMS_EventDonation.UpdateDonationDetails | Deletes future scheduled rows before saving the replacement, not atomic; varchar-converted date comparison. |
| DEF-B.15 | M | DMS_EventDonation.UpdateEcheckPaymentDetails | Returns the controller `Response` (HttpResponse) as JSON; declared `async` but calls sync `FetchData`; typed parameters wrong (all Int64); callback not authenticated against the gateway (only JWT); no UI caller. |
| DEF-B.16 | C | MVC MattMoneySettings, UpdatePaymentStatus | Public `api/MattMoneySettings` and `api/UpdatePaymentStatus` POST endpoints change organization payment settings and mark payments as paid or failed without authentication; sample stub methods left; `update-wishlist` takes a `$`/`,` delimited string and triggers payments. |
| DEF-B.17 | H | DMS_Feedback | Reply uses the read proc (`GetFeedbackOnDonorAdmin`) with a different parameter set and save uses the list proc (`GetFeedbackOnDonor`): behaviour depends on hidden branching; `ActionId` 1 is used for both; reply allowed repeatedly; no length check (500 only in browser); RespondedBy typed as Varchar. |
| DEF-B.18 | M | DMS_Survey.SaveCustomSurvey / SaveDefaultSurvey | Empty procedure name: endpoint always fails; endpoint `get-surveyshared-donors` calls the answered-donors method (copy-paste); `fetch-default-survey` and `report-individual-donor-list` have no UI caller (dead). |
| DEF-B.19 | M | Survey answers | Answers stored by option position; editing or reordering options after answers corrupts history; answers split by comma (names and text with commas break the report); donor answer EventId not sent (0). `objList` array is never cleared (duplicate rows on retry). |
| DEF-B.20 | M | AdminSurvey / Survey.js | Deleting a non-last question breaks the sequential id loop and loses or duplicates questions; question delete is persisted immediately before Save; failure toast says "Deleted Successfully."; draft button missing (StatusId always 0) while list shows Draft for 1; question length 200 vs 150 between pages; deleted counter `QuestionNo -= 1`. |
| DEF-B.21 | M | Survey list | Share modal (`LoadShareModal`) has no trigger: survey sharing unreachable; `ShareSurvey` mail link contains a stray space and unencrypted values; `Url` and `SurveyName` from client injected into mail HTML (phishing relay); only the last send status returned; per-recipient failures swallowed. |
| DEF-B.22 | M | Survey settings page | Opening the page triggers a state-changing GET (`save-survey-setting`); rule "exactly one enabled" only in the browser. |
| DEF-B.23 | M | Event pages | `EventAdd`, `Events`, `EventDetailsView`, `DonationListReport`, `OrganizationDetailsReport`, `GroupListView` actions have no view (runtime 500); `UpcomingEvents` page calls `GetUpcomingEventList()()` (TypeError); `EventShare` Invite is not wired; `ViewFeedback`, `ViewFAQ`, `EndUserSurveyDetails`, `DonorSurveyQuestionDetails`, `ShareSurveyDetails` are static prototypes with fake data. |
| DEF-B.24 | M | EventDetails upload | `UploadFiles` returns an empty string always; no extension/size/name validation; client file name used as path (overwrite and path characters); `SaveUniqueFile` is a public method (routable). Same for survey image uploads. |
| DEF-B.25 | M | DeleteEventDetails | Delete is the "get" proc with ActionID=2, via GET link, no confirmation server side. |
| DEF-B.26 | M | RP5 GetGivingTree | Tree JSON assembled by string concatenation (apostrophes break it), hard limit of 5 levels, only the last event survives (`TreeValue` reset per event), OrganizationId/DonorId ignored, duplicate children at last level; GivingTree.cshtml wrong-index test `Table3[j].Level` and unclosed `ul` at level 5. |
| DEF-B.27 | M | Reports | Dates sent as empty strings typed Date; report endpoints return whole result sets (no paging, thousands of donors) and all filtering/sorting/export is client side; amounts and phone numbers inserted in HTML unescaped; `GetFailedCheque` uses different parameter names than `GetFailedDonation`; `GroupDetailsReport` has the Layout line commented out and a JS toast block that throws when there is no toast; static menu link `donation-summary` and `organization-details-report` broken. |
| DEF-B.28 | L | Event List | Date validation attached to the wrong form id; status drop-down from the server ignored; `StartDate` compared with an empty end date. |
| DEF-B.29 | M | Infrastructure | `CommandTimeout = 0` for all commands, one shared connection field per transient handler, exceptions swallowed by repositories (callers cannot tell failure from empty data), `Success` does not reflect business errors; `AppDbContext` registered but unused; file-based error log with no rotation; `ECOSystem.Common` empty. |
| DEF-B.30 | M | Encryption | `EncryptionHelper` uses a constant salt and static key; TripleDES-ECB class present; encrypted values are used as the only protection of invitation links (group link, event share) and can be replayed (date is part of the value but not validated server side in the code seen). |
| DEF-B.31 | L | Mail | `SendMail` swallows errors, one SMTP client per mail, every "URL" substring in any mail body is replaced by a button, `SendMailFlag` off returns false without logging. |
| DEF-B.32 | M | Naming and typing | Proc parameter `EventID` is Int16 in `SaveEventDetails` (overflow beyond 32767); `Savesurveysetting` used for read and write; ActionId semantics differ per proc; spellings (`FundsRaisd`, `answredDonorId`, `Falied`, `Anually`, `Committments`) are API/DB contract names that the new service must map. |
| DEF-B.33 | M | OrganizationAdd page | Calls functions defined in no script (`SaveBusiness`, `SaveBusinessMembers`, `UpdateBusiness`, `AddMember`): page non-functional. |
| DEF-B.34 | M | Group invitation mail | `SharedBy`, `OrgId`, group name and purpose come from the client; content unescaped; invitation link encrypted with a static key; link grants a registration/join path. |
| DEF-B.35 | L | Menus | `_LayoutDMSMenu` static hrefs differ from route constants (`Event-list` vs `event-list`, `donation-summary`), so the static menu partially points to missing routes (the real menu is generated from the database). |

---------------------------------------------------------------------------------------------------

## 6 Open questions

1. Stored procedure bodies (all 45 used procedures) are not in the repository. They are needed to confirm result shapes, multi-purpose procs (ActionId branching in `GetFeedbackOnDonor`, `GetFeedbackOnDonorAdmin`, `SaveSharedEventsViaGroup`, `Savesurveysetting`, `GetEventDetails`, `GetEventInfo`), pagination readiness and indexes. Where can the live database script or a schema dump be obtained?
2. Which survey table does each of `FetchAdminSurvey` / `GetSurveyQuestionDetails` fill (`Table` or `Table1`)? The donation page and the donor survey page read different tables.
3. Exact table names and columns of the organization master, users/roles, countries/states, event, donation, feedback, survey tables are unknown (only a handful of names appear in inline SQL).
4. Is the legacy DMS event editor (`event-add`, `Donor.SaveEventDetails`, `Donor.GetEventDetails`) still used or replaced by EMS events? The view is missing and the save uses hard-coded ids. Should the new Event service be the only source of events with Donor reading it (recommended reading of the code)?
5. What are all event status ids (UI lists 1 Planning, 2 Active, 3 Completed, 4 Suspended; code mentions 5 and 7)?
6. Meaning of donation frequency ids 1 to 5 in the DB and of `DonorTypeId` 1 (individual) and 2 (group), `PaymentStatus` values, and `FilterId` 1 and 2 in the stored procedures.
7. How do the MM callbacks reach the system (which of `UpdateEcheckPaymentDetails` in the API or `api/UpdatePaymentStatus` in MVC is live)? Is `api/MMAutoPayment` called for scheduled recurring payments by a job (not found in this code)?
8. Which password storage is used by `dbo.UserAuthentication` (hash or clear)? The helper has PBKDF2 hashing but no caller in this slice.
9. Is the shared static `AppSettings:Token` used by the mobile app and Acutis (comment in code) and must be kept?
10. Report delivery: should exports remain client-side HTML-as-Excel/Word, or become real server-side XLSX/PDF with paging?
11. Which reports are really used (no UI caller for `report-individual-donor-list`, `fetch-default-survey`, `get-surveyanswered-donors`, `get-surveyshared-donors`, `update-echeck-payment`, `save-custom-survey`)?
12. Should survey answers keep option-position encoding or be re-modelled by option id (migration of existing answers needs the position-to-option mapping)?
13. SuperAdmin pages (add organization, access rights, general setting, default survey) look like platform features: confirm who owns them in the new system (DioceseAdmin? Platform?).
14. eForms and ParentAlerts: confirm they belong to the school (CHMS) product and are dropped from this migration.
15. File storage: the doc site base path and public URL differ between environments; the new `ApplicationFilePath:Doc_BasePath` per service needs a data migration of `Attachment/EcoSystem/Survey/{org}`, `.../DefaultSurvey`, `.../EMSCoverImage`, `.../NonOptionCOrganizationLogo`, `Attachment/Donor/EventImages`.

---------------------------------------------------------------------------------------------------

## Item list

- D-B.1 Event list admin screen (`event-list`): status, start/end filter, 9-column client grid, links to `event-info`; API `GetEventListByAdmin` -> `Donor.GetEventDetailsByDonorAdmin`.
- D-B.2 Upcoming events screen (`upcoming-events`): 5-column grid, API `get-upcoming-event-details` -> `Donor.GetUpComingEventDetails`; double-call bug.
- D-B.3 Event settings (`eventsetting`): per-event Show raised amount and Event or Default survey switches, API `GetAllevents` + `SaveEventFundstatus` (`Donor.GetEventInfo`, `Donor.UpdateEventFundStatus`), inverted 0/1 flags.
- D-B.4 Event share/invite page (`event-share`): unfinished prototype, Invite not wired.
- D-B.5 Legacy event add/edit/delete/image upload (`event-add`, `SaveEventDetails`, `DeleteEventDetails`, `UploadFiles`): view missing, hard-coded org/user ids, delete via get-proc, no validation.
- D-B.6 Event cards and exploring (events.js, explore-event.js): APIs `GetEventInformation`, `GetExploreEventDetails`, `AddWishList`; events are EMS events with goal, raised, IsShow, IsKind, MMOrgId, volunteer flag.
- D-B.7 Event sharing via groups (`GetGroupsByEvent`, `SaveSharedEventsViaGroup` share one proc) and via e-mail/social (EndUser actions, other slice).
- D-B.8 Event donation API: `get-event-info`, `get-donation-info`, `save-donation-details` (frequencies 1 to 5, schedule rules, gateway token), `Update-donation-details` (delete future rows then save), `update-echeck-payment`, `add-mmaccount-info`.
- D-B.9 In-kind commitments API `save-committment` -> `Donor.SaveCommittments` (CSV lists, donor from DonatedDonorId).
- D-B.10 Feedback add screen (`feedback-add`): org, event, type, 500-char description, own feedback list; APIs `savefeedback-donor`, `getfeedback-donor` (`Donor.GetFeedbackOnDonor`).
- D-B.11 Admin feedback replies screen (`feedback-reply`): filters donor/event/type/dates, reply 500 chars; APIs `getfeedback-donoradmin`, `savefeedback-donoradmin` (`Donor.GetFeedbackOnDonorAdmin`, same proc for read and reply).
- D-B.12 Static prototype pages: `feedback-list`, `faq`, `end-user-survey-details`, `end-user-survey-question-details`, `ShareSurvey-Details`, EventShare (no real data).
- D-B.13 Survey list (`survey`): event and default survey tabs, delete only when no answers (UI rule), edit/view links; API `fetch-survey-details`, `delete-survey-details`.
- D-B.14 Survey create/edit (`admin-survey`): title (100), event, image, 3 question types, option rules, duplicate title check, XML payload to `Donor.SaveSurveyDetails`; question delete bugs.
- D-B.15 Default survey editor and report (`default-survey`, `default-survey-report`): super admin only by layout, OrgId 0/EventId 0, own image folder, token in DOM.
- D-B.16 Donor survey list and answer/view screens (`donor-survey-details`, `donor-survey`): positional option answers, EventId not stored, API `fetch-donor-survey`, `fetch-admin-survey`, `fetch-donor-view-survey`, `save-donor-survey`.
- D-B.17 Survey answered details (`survey-question-details`) and survey report (`survey-report`, option filter via `fetch-options-values`): comma-joined name/answer strings.
- D-B.18 Survey settings (`survey-setting`): enable default and/or event survey per organization, exactly one rule, GET on page load creates row; `Donor.Savesurveysetting`.
- D-B.19 Survey share by e-mail (`share-survey`): UI unreachable, template text, injected Url/SurveyName, unencrypted link; `Donor.FetchShareSurveyDonorList`, MailService.
- D-B.20 Dead or broken survey APIs: `save-custom-survey` (empty proc), `get-surveyshared-donors` (wrong method), `fetch-default-survey`, `get-surveyanswered-donors` (no caller).
- D-B.21 Donor List report (`donor-report`): 6 dynamic filters, 13 columns, API `getdonor-report` -> `Donor.ReportDonorList` (+ unused `report-individual-donor-list` -> `Donor.Report_GetDonorList`).
- D-B.22 Event Based Donation report (`event-donation-summary`): cash/gift tabs, 4 filters, per-event tables and group accordions; `Donor.ReportEventDonationSummary`.
- D-B.23 Organization Based Donation report (`org-donation-summary`): category, donor type, dates; `Donor.ReportOrgDonationSummary`.
- D-B.24 Family and Individual donation reports (`family-donation-report`, `individual-donation-report`): cash/gift tabs; `Donor.ReportFamilyDonation`, `Donor.ReportIndividualDonation`.
- D-B.25 Failed donations report (`failed-donation`): online and check tabs, org-donation highlighting, grand total; `Donor.FailedOnlineDonations`, `Donor.FetchAllFailedTransactions`.
- D-B.26 Giving tree and new tree view (`the-giving-tree`, `new-tree-view`): referral tree up to 5 levels, string-built JSON, only last event; `Donor.GetTreeDonation`, `TreeDonationOnGroup`, `GetGivingTree`, `GetEventDOnors`.
- D-B.27 Group details report (`group-details-report`): family vs friends groups, active/inactive members; `Donor.GetGroupReport`.
- D-B.28 Client-side export (print, Excel HTML, Word HTML) shared by all reports; no server export, no PDF, no paging.
- D-B.29 Group screens (`group-add`, `group-list`, `org-view`, `organization-add`) and `MailSentForNewMembers` group invitation mail with encrypted link; APIs in slice A (`Donor` group procs).
- D-B.30 Shared infrastructure: Framework (ConversionHelper, DataValue, ResultArgs, EnumCommand, CommonVariable, MessageCatalog), SQLServerHandler (no timeout, swallowed errors), empty ECOSystem.Common, ErrorLog file logging.
- D-B.31 Authentication: login -> `ecosystem-auth` JWT (HS256, 1 h, name claim only), session keys, DMS/VMS/EMS access flags and role ids, DB-driven menu; OptionC (school) SSO and external OptionC API validation.
- D-B.32 Mail sending: `MailService.SendMail` SMTP (Office 365), `SendMailFlag`, HTML template with "URL" button replacement; callers survey share, group invite, password mails.
- D-B.33 File upload folders: Donor/EventImages, EcoSystem/Survey/{org}, EcoSystem/DefaultSurvey, EMSCoverImage, NonOptionCOrganizationLogo; no validation.
- D-B.34 Payment gateway Matt Money (MM/ACH/Fuze): MMAccessToken and MMAutoPayment REST calls, local settings procs, public callback endpoints `api/MattMoneySettings`, `api/UpdatePaymentStatus`.
- D-B.35 Configuration keys (appsettings and ConfigurationSettings.json sections and key names), plaintext secrets in static-served wwwroot (values not recorded).
- D-B.36 Shared database objects: `dbo.Users_Base`, organization master, roles/access rights, countries/states, `Donor.Donations`, `Donor.MyWishlist`, `Donor.DonorGroupMembers`, `Survey.SurveyDetails`, `Donor.SurveyAnsweredDetails`, ACH schema (names only, no DDL available).
- D-B.37 Area verdicts: eForms and ParentAlerts = school/communication product, none of Event/Donor (out of scope); SuperAdmin = shared tenant/licence setup for EMS+DMS+VMS (partially in scope: organization, access rights, default survey); Samples = demo only (drop).
- D-B.38 Critical security defects to fix by design in the new system: open ErrorLog file read/delete, SetSessionStorage bypass, unauthenticated payment callbacks, IDOR on every id, SQL injection in survey title check, stored XSS, secrets in static files, state change by GET.
- D-B.39 Missing views / dead actions: EventAdd, Events, EventDetailsView, DonationListReport, OrganizationDetailsReport, GroupListView, OrganizationAdd JS, Survey_bkp.
- D-B.40 Open questions: procedure bodies unavailable, status/frequency code tables, password storage, MM callback path, report usage, answer encoding migration (section 6).

