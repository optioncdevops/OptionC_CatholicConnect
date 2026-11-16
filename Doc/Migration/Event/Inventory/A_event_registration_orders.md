# Event (EMS) legacy inventory - Part A: Event, Registration, Orders, Tickets, Discounts, Attendees, Badges, Participant portal, Invitations

Scope: read-only analysis of `D:\Catholic soft\Backend\EcoSystem` (legacy ASP.NET Core 2.x MVC + Web API). VMS area and `VMS_*` API are out of scope and ignored. Nothing under `D:\Catholic soft` was modified.

Conventions: "API" = `ECOSystem.API` (Web API, JWT). "MVC" = `ECOSystem` (Razor area `EMS`). Routes of the API are the `EMS_Routings` constants in `ECOSystem.API\Models\EMS_CommonVariables.cs` (prefix `~/`, so they are root-relative on the API host). Secrets seen in code are never copied; only the setting or constant name is given.

---

## 1. Overview and file list

### 1.1 Architecture as found

- The MVC area `EMS` is almost only a **page shell**: controllers return `View()`; the page JavaScript calls the Web API directly with `$.ajax` and header `Authorization: Bearer <token>` (token and API url are put in hidden fields `Login_APIurl` / `Login_token` by the layout from MVC session keys `DonorAPIurl` and `token`).
- Only a few MVC actions do real work: dashboard/event-info fetch (RestSharp to API), file uploads (cover image, logo, attendee import file), attendee Excel template export, payment return handler (`Confirmation`), session-set helper for the participant portal.
- Many MVC actions are **prototype/mock** leftovers (`GetOrders`, `GetTicketing`, `GetDiscount`, `GetRegistration`, `GetManageAttendees`, `GetAttendeesList` return hard-coded lists; several views `AddTicket`, `AddDiscount`, `CustomRegistration`, `RegistrationFormView`, `ViewTickets`, `EventBadgeOne/Two/Three` are static HTML).
- The real ticket, discount, registration-question and settings screens live in other views: ticketing and registration questions in `Registration/CreateRegistrationForm.cshtml` (+ `registration.js`, `ticketing.js`), discounts in a modal inside `Discount/ViewDiscounts.cshtml` (+ `discount-codes.js`).
- There is **no server-side authorization on the MVC side** (no `[Authorize]`, no action filter anywhere under `ECOSystem`; the only `Authorize` match in the project is unrelated). Pages are reachable by anyone who knows the route; data protection depends only on the API.
- MVC routing: attribute routes from `ECOSystem.Framework\CommonURLRouting.cs` (classes `Events`, `Ticketing`, `Attendees`, `Discount`, `Orders`, `Eventbadges`, `Registration`, `ParticipantRegistration`, `Promotions`), plus a conventional route `{area:exists}/{controller=TermScheduling}/{action=Index}`, so every public method of an EMS controller (including non-view helpers) is also reachable as `/EMS/{Controller}/{Action}`.
- API: ASP.NET Core 2.2 MVC, `UseMvc()` with **no conventional routes**, so only attribute-routed actions are reachable. JWT bearer (symmetric key from setting `AppSettings:key`), `ValidateIssuer=false`, `ValidateAudience=false`, no roles/policies. CORS policy `AllowOrigin` = any origin/method/header with credentials. Data access: `ISqlServerHanlder` (ADO.NET) executing stored procedures in schema `EMS`; parameters passed through `DataValue.Add(name, value, type)`.
- The same stored procedure is reused for read, save, delete, via an `ActionId` parameter (values in `EMS_CommonVariables`: Get=1, Save=2, Delete=3, GetSupportData=4, Edit/ById=5, SetPriority/CheckIn-set=6, SetasCompleted=7, SetasNotCompleted=8, CheckIn(list)=7, feedback: Get=1, GetById=2, Save=3). Some controllers use literal numbers.
- Stored procedure source (`.sql`) is **not in the repo** (no `.sql`, `.bak`, `.dacpac` found under `D:\Catholic soft`). All procedure behaviour below is inferred from the calling code and the JavaScript that consumes the results. Marked "body not found".

### 1.2 Files in this slice

MVC controllers (`ECOSystem\Areas\EMS\Controllers`): `EventController.cs`, `RegistrationController.cs`, `ParticipantRegistrationController.cs`, `AttendeesController.cs`, `OrdersController.cs`, `TicketingController.cs`, `DiscountController.cs`, `PromotionsController.cs`, `BadgesController.cs`.

MVC data/models: `Areas\EMS\Data\IEventRepository.cs` (`EventRepository.SavePhotoGallery` - proc `[EMS].[Event_PhotoGallery]`, no caller in this slice), `Areas\EMS\Data\IParticipantRegistration.cs` (`UpdateParticipatePaymentInfo`), `Areas\EMS\Models\{Event,Orders,Ticketing,Discount,Attendees,Registration,PaymentDetails,EMSCommonMethod}.cs` (Event.cs also holds demo classes `Employee`, `Customer`, and `EventFeedBack`, `EventFeedBackAnswer`).

MVC views (`Areas\EMS\Views`):
- Event: `Index.cshtml`, `Index - Old.cshtml` (dead copy), `EventBasicInfo.cshtml`, `Events.cshtml`, `EventSettings.cshtml`, `EventChangePassword.cshtml`, `CalendarEvents.cshtml`, `GridView.cshtml`, `AddEventSummary.cshtml`, `ViewEventsSummary.cshtml`
- Registration: `RegistrationSettings`, `RegistrationFormView`, `CreateRegistrationForm`, `CustomRegistration`
- Orders: `ViewOrders`; Ticketing: `ViewTickets`, `AddTicket`; Discount: `ViewDiscounts`, `AddDiscount`
- Promotions: `Marketing`, `SendInvitations`, `Sharing`
- Badges: `ViewEventBadges`, `ViewBadgeTemplateCollections`, `AddCustomBadge`, `EventBadgeOne`, `EventBadgeTwo`, `EventBadgeThree`, `GenerateDynamicBadges`
- Attendees: `ViewCheckInAttendees`, `CheckInAttendees`, `ViewAttendees`, `AddAttendees`, `ImportAttendees`
- ParticipantRegistration: `ParticipantRegistration` (102 KB landing + ticket picker), `RegistrationSummary`, `Confirmation`, `ParticipantLogin`, `UserRegistration`, `FindMoreEvents`, `ViewMyEvents`, `EditparticipantDetails`, `ParticipantChangePassword`, `ViewNotifications`, `Payment` (empty stub "Payment" heading, no action)
- Shared partials: `_EventInfo`, `_GetEventMenuNavaigation`, `_CustomQuestions`, `_NoRecords`, `_Notification`, `_JsGridFiles`, `_TostUIGridCSS`, `_TostUIGridJs`

Page JavaScript (`ECOSystem\wwwroot\assets\js\scripts\ems-page`): `EventBasicInfo.js`, `EventFeedback.js`, `event-change-password.js`, `registration.js`, `registrationquestions.js`, `ticketing.js`, `discount-codes.js`, `ImportAttendees.js`, `Badges.js`, `badge-template.js`, `sent-invitations.js`, `participantregistration.js`, `participate-payment.js`, `ViewMyEvents.js`, `dashboard.js`, `ems.pages.js`. **`Attendees.js` is referenced by `AddAttendees.cshtml` but does not exist** (see defects).

API controllers (`ECOSystem.API\Controllers`): `EMS_EventController`, `EMS_RegistrationController` (holds all Ticketing API), `EMS_AttendeesController`, `EMS_OrdersController`, `EMS_DiscountsController`, `EMS_BadgesController`, `EMS_ParticipantsController`, `EMS_ParticipantAuthentication`, `EMS_ParticipatePaymentController`, `EMS_SendInvitationsController`. There is **no Promotions/Marketing API** and no separate Ticketing API controller; Promotions uses `EMS_SendInvitationsController`.

API data (`ECOSystem.API\Data`): `EMS_IEventRepository`, `EMS_IRegistrationRepository`, `EMS_IAttendeesRepository`, `EMS_IOrdersRepository`, `EMS_IDiscountsRepository`, `EMS_IBadgesRepository`, `EMS_IParticipantsRepository`, `eMS_IParticipantAuthenticationRepository`, `EMS_IParticipatePaymentRepository`, `EMS_ISendInvitationsRepository`, `MailService.cs`. API models: `EMS_Event`, `EMS_Ticketing` (contains `EMS_Ticket`, nested classes), `EMS_Discounts`, `EMS_Participant` (+ `EMS_ParticipantPayment`, `EMS_TicketBooking`, `EMS_TicketItem`), `EMS_Badges`, `EMS_CommonVariables` (constants and `EMS_Routings`).

### 1.3 Dependencies outside this slice (called by these pages, not analysed here)

| Called route | Owner (probable) | Used by |
|---|---|---|
| `get-event-data` (`GetEventsDashboardData`) | `EMS_DashboardController` | MVC `Event/Index` (RestSharp) |
| `get-event-settings`, `save-event-settings`, `get-registration-settings`, `save-registration-settings` | `EMS_SettingsController` | EventSettings, RegistrationSettings pages |
| `get-tickettype-details`, `get-category-details`, `get-locations-details`, `get-status-details` | `EMS_SupportDataController` | ticket type / event type dropdowns |
| `get-speakers-details`, `get-sponsors-details`, `get-photo-gallery` | Speakers/Sponsors/PhotoGallery controllers | participant landing page |
| `get-donor-add-details` (state/country), `Update-password`, `get-user-accessinfo`, `ems-access-info` | Donor/DMS API | sign-up dropdowns, admin change password, layout |
| `get-checklist-by-filter`, `setas-completed` | `EMS_CheckListController` | dashboard widget |
| Payment gateway "MM" (MattMoney) `api/MMPayment/MMAccessToken` and `profile?AccessToken=` | external, setting `AppSettings:MMAPIurl` | payment |
| Zoom meeting data inside `get-my-events-by-id` | `EMS_Zoom*` | ViewMyEvents |

Settings names used by this slice (values not copied): `AppSettings:DonorAPIurl`, `AppSettings:MMAPIurl`, `AppSettings:DMSURL`, `AppSettings:EMSRedirectUrl`, `AppSettings:DocBaseURL`, `ApplicationFilePath:StaticFilePath`, `SMTPMailConfig:*` (SendMailFlag, SMTPServer, SMTPPort, IsSSLEnabled, MUserName, MPassword, DisplayName, LoginURL, ContactUsMailId), API `AppSettings:key`, `AppSettings:Token`, `ConnectionStrings:OptionCConnString`, GemBox `GemBoxSettings.LicenseKey`.

---

## 2. Features

Common client behaviour (all pages): messages via `ShowToastr(message, title, type)`; grids are Toast UI Grid with **client-side** paging (25 per page), sorting and column filters (text filter with Apply/Clear, select filter) unless stated; jQuery Validate with `errorElement span`, class `help-block help-block-error`; `sweetAlertConfirm` / `Swal.fire` for delete confirmation ("Are you sure to delete?" Yes/No). Date format `mm/dd/yyyy`, time `hh:mm AM/PM`. Phone mask `(999) 999-9999` (`phone-mask`), names letters-only through `AllowCharectersOnly`. All API calls are HTTP GET unless stated (even saves and deletes), data as query string.

### 2.1 Event dashboard (E-A.1)

- MVC route `event-dashboard`, `EventController.Index(Int32 OrgId, string AdminOrgName = "")`, GET, view `Event/Index.cshtml`, `@model DataSet`.
- Controller: if `OrgId>0` sets session `Event-OrgId`; if `AdminOrgName` set stores `AdminOrgName`; **resets session `EventId` to 0**; RestSharp GET `{DonorAPIurl}get-event-data?OrgId={session Event-OrgId}` with Bearer token; deserialises to `DataSet`. It also adds a process-wide `ServicePointManager.ServerCertificateValidationCallback` returning true (TLS validation disabled for the whole process). Exceptions go to `ErrorLog` and an empty model is rendered.
- View content (DataSet tables, by index as used by Razor): table 0 counts (`OngoingEventCount`, upcoming count; the card shows "Ongoing Events"/"Upcoming Events" and links `/view-events?activeEvent=2|3`); table 1 events (`EventID`, `EventName`, `Attachment`, `Location`, `StartDate`, `StartTime`, `EndDate`, `EndTime`, `EventType`, `TargetAmount`, `FundsRaisd`, `EventStatus` 1=ongoing card, 2=upcoming card, `TitleSponsers`, `AssociateSponsers`, `CheckListTotal`, `CheckListCompleted`, `Speakers`); table 2 speakers (`EventId`, `Name`, `Email`, `SpeakerLogo`); table 3 sponsors (`EventId`, `TypeofSponsor` 1=Title 2=Associate, `SponsorName`, `SponsorLogo`); table 4 fund-raising events; table 5/6 today's/upcoming calendar entries (`EventName`, `StartDate`, `StartTime`, `EndTime`); table 7 speakers for calendar. Up to 5 events per card with "View More" (`/view-events?activeEvent=1|3`) when more than 5. Fund amounts formatted `ToString("C", en-US)`; checklist progress = completed*100/total. Cover image shown only if `File.Exists(DocBaseURL + Attachment)` (server file check on a URL-style setting).
- Buttons/links: card to `/view-events?activeEvent=N`, checklist link `view-checklist?eventId=`, view-more. `dashboard.js` adds checklist widget: `get-checklist-by-filter` (filter/sort) and `setas-completed` (belongs to checklist module).
- Permissions: none checked.
- Stored procedure: behind `get-event-data` (not in this slice). Not found.
- Defect: `Index - Old.cshtml` dead duplicate; `Model.Tables[x]` accessed without null checks beyond a few guards.

### 2.2 Events list (E-A.2)

- MVC route `view-events`, `EventController.Events(int activeEvent)`, GET, view `Event/Events.cshtml`. Stores `TempData["activeEvent"]`, resets session `EventId=0`.
- Tabs ("My Events"): All (`status=0`, `GetAllEvent`), Ongoing (1), Upcoming (3), Past (2); active tab chosen by `activeEvent` (3 upcoming, 4 past, 1 all, otherwise ongoing). Search box `txtEventSearch` (placeholder "Search by Event Name"; keyup triggers the active tab loader with `eventName`; empty text clears).
- Data: API `GET view-events` (`EMS_EventController.GetEvent`, `[AllowAnonymous]`) params `OrgId, Status, offset, eventName`; offset = `(page*10)-10`, page size **10 server-side** (Toast UI `Pagination`, `totalItems = Table1[0].TotalEventsCount`). Result `Table` rows: `EventID`, `OrganizationID`, `EventName`, `Attachment` (comma-separated image names, first shown, slideshow), `StartDt`, `CheckListCompletedCount`, `CheckListTotal`, `ParticipantCount`, `Catagoryofevent` (1 ongoing, 2 past, 3 upcoming).
- Card actions: View (`event-basic-info?eventid=..&&1`), Edit (`event-basic-info?eventid=..&& 2`, only for upcoming `Catagoryofevent == 3`), "create" tile linking `/event-basic-info`. Card footer "Starts on"/"Ended on". Delete action exists as JS function `DeleteEvent(id, IsActiveTab)` (calls `delete-event`); no delete control found in the card markup read (not found / possibly commented).
- Dead JS: `ApplyGridStyle()` sets up a DataTable on `.tblaccountList` that does not exist.

### 2.3 Event create / edit / view (E-A.3)

- MVC route `event-basic-info`, `EventController.EventBasicInfo(Int32 EventId)`, GET, view `Event/EventBasicInfo.cshtml`. Sets session `EventMenuActivePage`; if `EventId != 0`: stores session `EventId`, calls API `get-event-by-id?EventId=..&From=Eco` (RestSharp) and stores `dt.Rows[0]["status"]` in session `Status` (NullReference/ArgumentOutOfRange if no row; no try/catch here).
- Fields (id, label, type, required, length/pattern):
  - `eventname` "Event Name" text, required `*`, maxlength 50
  - `rbtnOnline` "Mode of Event" required: Online/Offline radio (`ModeofEvent` int; value read with `$('#rbtnOnline').val()`, default Offline checked; page also contains a select with the same id - duplicate id)
  - `nop` "Number of Participants" text, required, maxlength 5, numbers only (`numbersonly`)
  - `startdate` "Event Starts On" required, `mm/dd/yyyy`, class `futuredate` (datepicker, only future dates); `starttime` "Starts At" required, timepicker
  - `enddate` "Event Ends On" required (datepicker start bound = startdate); `endtime` "Ends At" required
  - `eventdescription` "Event Description" textarea required, maxlength 500, live char counter
  - `timezone` "Time Zone" select required; `location` "Location" text required, maxlength 50 (was a select in an older design)
  - `ddlEventStatus` "Event Status" select required (options from `get-all-event-data` Table2: `StatusId`/`StatusName`)
  - `eventtype` "Event Type" select required (Table1: `CategoryId`/`CategoryName`)
  - `eventtags` "Event Tags" text (optional, no maxlength)
  - `isvolunteerrequired` checkbox "Are volunteers required?" (toggles volunteer fields); `maxvolunteers` "Max.volunteers required" text maxlength 3 numeric default 0; `isvolunteerwithinorg` "Are volunteers taken within the organization?"
  - `isfundraising` checkbox "Is a fund raising event?" toggles `fundraisingamount` "Target Amount" (currency pattern `^\$\d{1,3}(,\d{3})*(\.\d+)?$`, formatted live)
  - `isglobalshareevent` "Is a global share event?"
  - `fuplEventCoverImage` "Upload Cover Image" multiple, accept `.jpg,.jpeg,.png`, file name length <= 100; stored as comma list in hidden `hdfuplEventCoverImage`
  - `eventcoordinators` "Event Co-Ordinator" select required (Table: `UserId`/`Name`); "Event Organizer" text (unbound); `fuplOrganizerLogo` "Organizer Logo/Image"
  - hidden `evenid`, `orgid` (session `Event-OrgId`), `userid` (session `UserId`)
  - A modal "Invite Volunteers" (Specific/All, search, Send Invite) is markup only (VMS dependency, not wired here).
- Dropdown sources: `get-all-event-data?OrgId` (coordinators, event types, statuses; `GetAllEventData`), `get-locations-details`, `get-category-details`, `get-coordinators-data?OrgId` (older loaders, also present). Time zones: static options in the view.
- Client validation: jQuery Validate form `jquery-val-formevent` + `ValidateTimeRange()` (End must be after Start when same date: message "End Time should be greater than Start Time"; separate date message). Start/End date pickers linked (end min = start). Fund amount and volunteer fields toggled by checkboxes.
- Save: button "Save" -> `SaveEvent()` -> API GET `save-event?Events=<json>` (`EMS_EventController.SaveEvent`, authorize JWT). Parameters sent to `[EMS].[Event_UpdateEventDetails]`: `EventId, OrganizationId, EventName, EventDescription, StartDate, EndDate, StartTime, EndTime, Location, IsFundRaisingEvent(bit), FundRaisingAmount(decimal), NoofVolunteersRequired, Status, Attachment (TrimEnd(',')), EventManager, EventType, Logo (Path.GetFileName), TimeZone, IsVolunteerRequired, IsVolunteerNeededWithinOrg, IsGlobalShareEvent, CreatedBy, ModeofEvent, NumberofParticipants`. Returns string `"{Success},{ReturnValue}"`.
- Result handling: `ReturnValue == -99` -> toast "Event name exist already." (warning); `True,<id>` -> "Saved Successfully." then redirect: edit -> `/view-events?activeEvent=1`, new -> `/event-settings?EventId=<id>`; otherwise "Unable to Save.". Toast title "Event".
- Load for edit/view: `get-event-detail-by-id` (`GetEventDetailById`, anonymous, `ActionId=1`) fills the form (status, tags, carousel of images, fund amount formatted `$`). View mode (`&&1`) disables inputs (`GetEventDetailsByIdforView`).
- Delete: `delete-event?EventID` (`DeleteEvent`, `ActionId=2`) calls `[EMS].[Event_GetEventDetailsById]` with `ExecuteCommandAsync` (a "get" procedure used for delete, soft delete semantic unknown); returns bool; toast "Deleted Successfully." / "Unable to Delete.".
- `get-volunteer-detail-by-id` (`ActionId=3`) returns volunteer list for event (`Volunteer` column) shown as "List of Volunteers".
- Side effects: files (see 2.4). Workflow/status: see 2.14.
- Defects specific: `eMS_Events.Attachment.TrimEnd(',')` throws NullReferenceException when no image is selected (swallowed by try/catch; response empty "" and the UI reports nothing useful); `CreatedBy` and `OrganizationID` come from the client (not from the token); both a select and a radio use id `rbtnOnline`; save is a GET with all data in the URL (length limits: description 500 chars plus other fields).

### 2.4 Event file uploads (E-A.10, E-A.11)

- `Event/UploadFiles` (cover image) and `Event/UploadLogo` (organizer logo): MVC, no route attribute (reachable `/EMS/Event/UploadFiles`), POST multipart from the page (field names `file-0..n`), no `[HttpPost]`, no auth, no extension/size/content check.
- Cover: saves file under `{ApplicationFilePath:StaticFilePath}\Attachment\EcoSystem\EMSCoverImage\{file.FileName}` (original name, overwrites on collision) and a 150x150 thumbnail under `...\EMSCoverImageThumbnail\{file.FileName}` (`EMSCommonMethod.GetReducedImage`); creates folders when missing. Returns JSON string of the joined file names. Logo: `...\EMSOrganizerLogo\{file.FileName}`.
- The public helpers `SaveUniqueFile`, `SaveUniqueOrganizerLogo` (names suggest uniqueness but do not rename) are also public methods and therefore reachable as actions.
- Dead demo actions in the same controller: `CreateCustomer` (POST, validates `Customer` ModelState, returns text; DB code commented out), `EditCustomer`, `DeleteCustomer`; classes `Customer`, `Employee`.

### 2.5 Event settings, change password, calendar, grid sample (E-A.4 to E-A.7)

- `event-settings` (`EventSettings(Int32 EventId)`): sets session `EventId`, `EventMenuActivePage`. Checkbox list (labels): Event Basic Info (always on, disabled), Checklist, Budget, Donation, Payment, In Kind Gifts, Ticketing (id `chkRegistrationForm`), Discounts, Ticketing (`chkTicketing`, duplicate label; always saved as 0), Sponsors, Speakers, Photo Gallery. Buttons Save (`SaveEventSettings`, API `save-event-settings` with `Settings` JSON incl. `EventSettingId, EventId, per-module 0/1, DiscountCodes, Ticketing, OrgId`) and Cancel (`/view-events`). Toast "Saved Successfully." / "Unable to Save." / "Please select any one item." (title "Settings"). Load via `get-event-settings`. When `hdnEventStatus == 3` the Discounts checkbox is disabled. Also shows an event countdown (days/hours until start; compares to `StartDate`/`EndDate`). Backed by `EMS_SettingsController` (outside slice). Setting flags drive which menu items appear in `_GetEventMenuNavaigation` (hidden `li` ids `lichecklist, libudget, lidonation, liinkind, liregistration, lidiscound, lisponsors, lispeakers, liphoto`).
- `event-change-password` (`EventChangePassword`): organizer password change. Fields: User Name (session Email, disabled), Current Password* (maxlength 50), New Password* (maxlength 50, strength meter, `PasswordStrength != 0`), Confirm Password*. Client rule: current password typed must equal the **password held in the session/page hidden field** (`Usercurrentpassword` from session `LoginUserPassword` or `sessionStorage['Currentpassword']`), new == confirm. API: `Update-password` on the Donor API (`Username, Password, Currentpassword`), response `"200"` = success. Toasts: "Updated Successfully." / "Updated Failed." / "Password does not meet requirements/Password Mismatched" / "Your current password is not correct." (title "Change Password"). Defect: the current password is held in the browser/session in clear.
- `calendar-events` (`CalendarEvents`): Toast UI calendar widget shell (`@model DataSet`, the action passes no model, so it renders empty); `dashboard.js`. Prototype.
- `grid-sample` (`GridView`): sample grid, prototype/dead.

### 2.6 Event evaluation / feedback (E-A.8, E-A.9, E-A.59 to E-A.61)

- `add-event-summary` (`AddEventSummary(Int32 EventId, int isEventFilter=0)`) and `view-events-summary` (`ViewEventsSummary`), views with `@model EventFeedBack`. Controllers call API via RestSharp: `get-event-feedback-by-id?OrgId={session Event-OrgId}` (note: the API action signature is `GetEventFeedbackById(Int64 eventId, Int64 orgId)`; the MVC call sends only `OrgId`, so `eventId` binds to 0) and `get-event-feedback`; the JSON `Table`/`Events1` are renamed by string replace (`Replace("Table","Events").Replace("Events1","EventFeedBackAnswer")`) before deserialising (fragile).
- Add page: when `isEventFilter=1` and no event in session, shows a required dropdown "Event Name" (`ddlEvent`, `Model.Events`); questions rendered as required textareas ("Event Evaluation"), `data-length` max with live counter, Save -> `SaveEventFeedback()`.
- API `save-event-feedback` (**POST**, `SaveFeedback`): param `lstAnswer` JSON list; only element `[0]` is used: `EventId, UserId, QuestionIds (TrimEnd ','), Answers (TrimEnd '|'), AnswerIds (TrimEnd ',')`, procedure `[EMS].[EventFeedBack]` with `ActionId=3`. `UserId` comes from the client (`hdnUserId`). Toasts "Saved Successfully." / "Unable to Submit..!" (title "Event Evaluation").
- API `get-event-feedback-by-id` (`ActionId=2`, params `EventId`, `OrgId`) -> DataSet (Table1: `QuestionId, Answer, AnswerId`); `get-event-feedback` (`ActionId=1`, no params -> all events' answers).
- View page lists each event (`Model.Events`) with Q/A. Pagination via Toast UI pagination (client).

### 2.7 Registration settings (E-A.13)

- MVC `registration-settings`, `RegistrationController.RegistrationSettings`, GET, view `Registration/RegistrationSettings.cshtml`.
- Fields: `chkregistration` "Enable Registration?" (checkbox; clears dates when off), `txtstartdate` "Registration StartDate"* (pickadate, max = event end date from `localStorage["EventEndDate1"]`), `txtendate` "Registration EndDate"* (min = start, max = event end), `txtMaxRegistrationCount` "Max Registration Count" (numeric, maxlength 5, 0 when empty). Hidden `settingid`, `eventid`, `orgid`. Buttons Save / Cancel.
- Save -> `save-registration-settings?RegistrationSettings=<json>` (`SettingId, EventId, StartDate, EndDate, NoofRegistration, OrgId`; also `IsRegistrationenabled` in the model) toast "Saved Successfully."/"Unable to Save." (title "Registrations Settings"); load -> `get-registration-settings?EventId&OrgId` (result keys `startDate, endDate, settingsId, isRegistrationEnabled`). Backed by `EMS_SettingsController` (outside slice). When `hdnEventStatus == 3` fields disabled.
- Participant landing uses `Table2[0].IsRegistrationEnabled` from `get-tickets` to decide whether tickets can be bought.

### 2.8 Ticket setup and registration form wizard (E-A.14 to E-A.19, E-A.62 to E-A.71)

Screens: `create-registration-form` (`Registration/CreateRegistrationForm.cshtml`, **live**), `custom-registration`, `registration-form-view`, `view-tickets`, `add-ticket` (**static prototypes**). Menu entry "Registration/Ticketing" points to `create-registration-form`.

**CreateRegistrationForm** (wizard: Ticketing -> Registration form -> Confirmation preview; scripts `registration.js`, `ticketing.js`):
- Ticket form (id `frmTicketing`): `ddlTicketTypeId` "Ticket Category"* (select from `get-tickettype-details`: `TicketTypeId`/`TicketType`), `txtTicketName` (required, maxlength 200; not sent in the JS payload - the name comes from the category), `txtQty` "Available Quantity"* (digits, maxlength 5; empty = 0 = unlimited), radio "Ticket Type" Free/Paid (`sizeWeight`/`sizeDimensions`; `TicketType` 0/1), `txtTicketPrice` "Ticket Price"* (shown only when Paid; currency pattern `^\$\d{1,3}(,\d{3})*(\.\d+)?$`, `Currencyformat`), `basicTextarea` "Ticket Description" (maxlength 500), "Sales Period": `txtstartdate` / `txtendate` (required, future date), `txtstarttime` / `txtendtime` (required, timepicker, minute step 5), "Tickets Per Order": `txtMinQty`, `txtMaxQty` (required, digits, maxlength 5; client rule min <= max else toast "Min Quantity should be smaller than Max quantity"). Hidden `ticketid`. Buttons: Save (`SaveTicket()`), Add (`btnAddTicket`), Cancel (`ticketcancel`).
- Grid (`get-ticketing-details?EventId&OrgId` -> columns): Action (edit pencil `GetTicketingById`, delete trash with confirm `DeleteTicketing`), Ticket Category (`TicketName`), Quantity (`AvailableQty`), Tickets Sold (`TicketsSold`), Price (`TicketPrice`, right aligned), Sales Period (`SalesPeriod`); text filters, sortable, client paging 25.
- Save result codes from `SaveTicket` string `"{ReturnValue},{Success}"`: `-2` duplicate -> toast `ExistsMessage` (title "Ticket"); `-1,True` saved -> "Saved Successfully." and grid reload; positive N -> "You have only N Tickets." (event participant capacity vs sum of ticket quantity); other -> "You already reached Participants limit"; failure -> "Unable to Save.".
- Registration-questions designer (same page, `registration.js`, API `save-custom-question` POST, `get-custom-question`, `Delete-custom-question`): form title (maxlength 100) and description (maxlength 150) at top; repeater of questions: "Field Name"* , "Input Type"* select (1 text, 2 radio, 3 dropdown, 4 date), "Input Value"* textarea (comma separated options for radio/dropdown), "Required" switch, delete trash (confirm "Are you sure to delete?"; toasts "Deleted Successfully." / "Unable to Delete..!"), "Add Field" button. Locked (system) questions (`IsLocked`) cannot be deleted/edited; `hideQuestions` (Table2) rows hide the delete when the event status is 3 or registrations exist. Save toast "Saved Successfully." / "Unable to Save..!" (title "Registration Questions").
- Greetings: `txtgreetings1` / `txtgreetings2` (maxlength 200; `onchange` -> `update-greetings`).
- Event header (name, date, banner slideshow) from `get-event-by-id`.

**API actions (`EMS_RegistrationController`, class-level JWT authorize):**

| Route (GET unless noted) | Action | Anonymous | Procedure / ActionId | Notes |
|---|---|---|---|---|
| `get-ticketing-details` | GetTicketingDetails(EventId, OrgId) | yes | `[EMS].[SaveTicketing]` Get=1 | returns DataTable JSON string |
| `get-ticketing-by-id` | GetTicketingDetailsById(TicketId) | no | `SaveTicketing` Edit=5 | |
| `save-ticket` | SaveTicket(Ticket json) | no | `SaveTicketing` Save=2 (FetchDataAsync, returns Table: `ReturnValue`, `TicketId`) | then barcode generation |
| `delete-ticket` | DeleteTicket(TicketId) | no | `SaveTicketing` Delete=3 | returns bool |
| `get-tickets` | GetTicketandDiscountCodes(EventId, OrgId) | yes | `[EMS].[GetTickets]` DataSet: Table tickets, Table1 discounts, Table2 settings (`IsRegistrationEnabled`) | participant landing |
| `applyDiscountDetail` | ApplyDiscountDetail(TicketId, TicketCount) | yes | `[EMS].[ApplyTicketDiscountDetails]` -> `TicketAmount, DiscountAmount, DiscountIds, BuyingTicketCount` | price calculation |
| `save-custom-question` (POST) | SaveCustomQuestion(lstQuestions) | no | `[EMS].[SaveCustomQuestions]` | element [0] only |
| `get-custom-question` | BindCustomQuestions(EventId) | no | `[EMS].[GetCustomQuestions]` ActionId=1 DataSet (Table questions, Table1 header, Table2 locked-check) | |
| `Delete-custom-question` | DeleteQuestions(QuestionId) | no | `GetCustomQuestions` ActionId=2 (ExecuteCommand) | returns "True"/"False" |
| (none - no `[Route]`) | GetCustomQuestions(RegistertionQuestions), SaveCustomQuestions(...) | n/a | `[EMS].[SaveRegistration]` | JSON converted to XML (`JsonConvert.DeserializeXmlNode`) param `RegistertionQuestionXML`; **unreachable** (no route; `UseMvc()` has no conventional routes) -> dead |
| `save-Ticket-Booking` | SaveTicketBooking(TicketBooking, Ticket) | no | `[EMS].[SaveTicketBooking]` | admin-style; loops ticket items; first call returns booking id, reused for next items |
| `get-registration-Questions` | GetRegistrationQuestions(EventId) | no (class authorize) | `[EMS].[GetRegistrationQuestions]` | participant forms |
| `get-registration-Questionsforupdate` | GetRegistrationQuestionsforupdate(RegisterId) | no | `[EMS].[GetRegistrationToUpdate]` ActionId=1 | no verb attribute |
| `update-Paticipant-details` | updatePaticipantDetails(ParticipantQuestionId, ParticipantDetails, registrationId) | no | `GetRegistrationToUpdate` ActionId=2 | no verb attribute |
| `save-participantregistration-details` | SaveParticipantRegistertionDetails(...) | **yes** | `[EMS].[SaveCustomParticipantRegistration]` (ExecuteCommand with return id) | see 2.11 |
| `get-my-events` | GetMyEvents(UserId) | **yes** | `[EMS].[GetMyEvents]` ActionId=1 | |
| `get-my-events-by-id` | GetMyEventById(UserId, EventId, Offset) | no | `GetMyEvents` | |

Business rules observed: ticket quantity 0 = unlimited (UI shows "Unlimited"); per-order min/max drive the quantity selector on the landing page (`GetSelectOPtions(min,max)`); `TicketType` bit 1=paid (price only meaningful when paid); capacity check against `NumberofParticipants` is inside the procedure (returns remaining count); duplicate ticket category per event returns `-2`.

**Barcode generation (side effect in `SaveTicket`, helper `Process(TicketId)`):** after a successful new save (`ReturnValue == -1`) the API calls `FetchTicketingBarcodeList` (`[EMS].[FetchTicketingBarcodeList]`, ActionId=1, param `TicketId`) which returns rows (`NameCode`, `EventName`, `Ref_TicketId`); deletes and recreates folder `{StaticFilePath}\Attachment\EcoSystem\TicketsBarcode\{TicketId}\`; writes a CODE128 image (ZXing, 288x96 px) per row named `{NameCode}.jpg` with content `"{NameCode} {EventName}"`; then calls the same procedure with `ActionId=2` and param `sQuery` = concatenated `UPDATE [EMS].[Ticketing_Ref] SET QRCode='<file>' WHERE Ref_TicketId =<id>` statements (dynamic SQL executed by the procedure). `GenerateBarcode(TicketId)` (BarcodeLib CODE128B) is an unused alternative. Barcode is only generated on first save, not on quantity edit (`-1` condition); the field is named `QRCode` but holds a CODE128 barcode image name.

Static prototypes (no data): `RegistrationFormView` (`GetRegistration` mock list "Form 1..5"), `CustomRegistration` (static fields Name/Email/Phone No + repeater, posts nowhere; calls `/VMS/Feedback/DeleteQuestions` - a VMS endpoint), `ViewTickets` (`GetTicketing` mock), `AddTicket` (static form, dropdown `Free`/`Paid`, no submit logic), `ViewOrders` mocks. These can be ignored in the migration; real behaviour is above.

### 2.9 Orders / booking list (E-A.17, E-A.86)

- MVC `view-orders`, `OrdersController.ViewOrders`, GET, `Orders/ViewOrders.cshtml` (menu text "View Booking", header "View Booking"). Buttons commented out (export, cancel, resend tickets, confirm, payment reminder, delete). `GetOrders(filter)` MVC action = mock list.
- API `get-orders?EventId` (`EMS_OrdersController.GetOrdersDetails`, **no `[Authorize]`**) -> `[EMS].[GetOrder]` param `EventId` -> DataTable JSON.
- Grid columns (client): Buyer Name (`BuyerName`), Ticket Category (`TicketType`, select filter), Ticket Count (`TicketCount`), Booked On (`TicketBookedDate`), Total Sales (`Amount`, `MoneyFormat`), Discount Code (`DiscountCode`); filters text; sort; client paging 25. Empty -> `_NoRecords`. No status, no row actions, no export.
- `EMS_OrdersController.Index` returns `View()` (no view in API; dead).

### 2.10 Participant registration portal (public)

This is the end-user flow (anonymous visitor -> participant). Session keys: `EventId`, `Event-OrgId`, `DonorAPIurl`, `token`, and `EMSCommonSessionVariables` (`ParticipantUserId`, `UserName`, `Email`, `Password`, `MMRefId`, `TicketBookingId`).

**Landing / ticket picker (E-A.36)** `registration` -> `ParticipantRegistrationController.ParticipantRegistration(int EventId, int OrgId)`: if both > 0 stores them in session and sets session `DonorAPIurl` from `AppSettings:DonorAPIurl` (anonymous). View `ParticipantRegistration/ParticipantRegistration.cshtml`: banner slideshow (cover images from `{DocBaseURL}\Attachment\EcoSystem\EMSCoverImage\`), event details/countdown (`get-event-by-id`), speakers, sponsors, photo gallery, tickets. Tickets from `get-tickets`: if registration disabled the checkout is hidden. Each ticket shows offers: "Buy X Tickets to get Y free", "Get $N discount ...", "Get N % discount ..."; quantity control = `<select>` from `MinQty..MaxQty` (or free text when quantity "Unlimited"); `onchange/onkeyup` -> `CalculateDiscountsforTicket()` which calls `applyDiscountDetail?TicketId&TicketCount` per ticket and builds array `{name, price, count, discountallowed, checkout, Buyingticket, id, offtype, DiscountIds}` stored in `sessionStorage["checkout"]` and `sessionStorage["count"]` (total participants); running total in `spncheckout` ("$ x.xx"); `btncheckout` "Checkout Now" enabled only when at least one ticket has quantity > 0. Buttons: "Volunteer Myself" (`attend-screening?OrgId=` - VMS), "Donate Now" (commented), sign-in modal with email and OTP (`txtEmail` maxlength 50, `txtOtp` maxlength 6).
- Logged-in state: `ParticipantUserId` hidden, user name shown; `BackToParticipantLogIn()` clears sessionStorage and goes to `participant-login?signout=1`.
- Pricing is calculated by the server (`ApplyTicketDiscountDetails`) per ticket line, but the **client sends the resulting amounts back** at save.

**Registration summary (E-A.37)** `registration-summary` (`RegistrationSummary(int value, int IsBacktoOrg=2, int RefId, int ResultCode, double TotalAmount, string ResultDetails, int FuzeId, Int64 Id, int PaymentStatus, Int64 MMUserId)`) returns `View()` only (parameters unused). View: table "Ticket Name, Ticket Type, Price, Quantity, Discount, Total" from `sessionStorage["checkout"]`; for offer type "5" (buy X get Y) the discount column shows free tickets. Participant form per ticket (loop `@i` for `ViewBag.TicketCount`, inside a Razor comment in this copy - the live copy is rendered by `registrationquestions.js GetRegistrationQuestion`): dynamic questions from `get-registration-Questions?EventId` (default set First Name, Middle Name, Last Name, DOB, Gender, Email, Phone Number, Referred By, Physically Challenged = each a question with `InputType`, `IsRequired`, `InputValues`; names with `#` replaced by space). Control rules: type 1 text (maxlength 50; First/Last Name letters only; Email gets `dyn-ctrl-email` email regex), 2 radio (first option checked by default), 3 select with "(Select)", 4 datepicker `mm/dd/yyyy`. Required controls get jQuery rule `required`. Payment mode radio (`paymentmode` 1 / 2, labels empty). Buttons "Complete Registration" (submit), "Download Ticket" (jsPDF `addHTML` of `#tickets`, hidden), "Send Ticket" (`SendConfirmationMail`, hidden; **recipient hard-coded to a personal address**, calls `confirmation-email`).
- Submit builds pipe/semicolon strings: `ParticipantQuestionId` (ids joined by `|`), `ParticipantDetails` (one participant per `;`, answers joined by `|`, blanks as one space), `TicketIdforindividualparticipant` (ticket id repeated per participant), plus `TicketId`, `IndividualTicketCount`, `Discount` (`discountallowed`), `checkout`, `DiscountId` (all `|`-joined) and `Booking` JSON `{EventId, UserId, IsparticipantUser, TotalAmount}` where `UserId = ParticipantUserId>0 ? ParticipantUserId : UserId` (session). Calls API GET `save-participantregistration-details` (**anonymous**, all values in the query string - long URL risk with many participants).
- API `SaveParticipantRegistertionDetails` -> `[EMS].[SaveCustomParticipantRegistration]` (`UserId, EventId, TotalAmount (decimal), Isparticipant (bool), TicketId, DiscountId, IndividualTicketCount, IndividualTicketDiscount, checkout, TicketIdforindividualparticipant, ParticipantQuestionId, ParticipantDetails`); condition `ParticipantQuestionId != "" && EventId > 0`; returns the new `TicketBookingId` (Int64; 0 on failure). Note the `EventId` and `UserId` method parameters are validated only for `EventId > 0`; the values written come from the `Booking` JSON.
- On success: JS stores `TicketBookingId` in `sessionStorage` and the MVC session (`EMS/ParticipantRegistration/EMSSetSessionStorage`), toast "Saved Successfully." (title "Registration"); if `hdnTotalamount > 0` -> redirect to `registration-confirmation` (payment) after 1.3 s; free -> `/View-My-Events`. Failure: "Unable to Save." (error).

**Confirmation and payment (E-A.38)** `registration-confirmation` (`Confirmation(...)` same parameter list). MVC reads `AppSettings:EMSRedirectUrl` into `TempData["EMSRedirectUrl"]`, sets `TempData["result"] = "-99"`; **if `ResultDetails` is non-empty (the gateway return)** it builds `DataValue` from the query-string values (`RefId, TotalAmount(decimal), FuzeId, ResultCode, ResultDetails, PaymentStatus, PaymentId=Id, MMUserID`) and calls `ParticipantRegistration.UpdateParticipatePaymentInfo` -> `[EMS].[UpdateParticipatePaymentInfo]` (ExecuteCommand). Success -> `TempData` `result=99`, `TransactionAmount`, `RefId`, `ResultCode`, otherwise `-99`. The view shows header "Your registration is complete, pending payment.", "Your Booking Details" (Booking ID, Total Amount), a MattMoney iframe modal (`iframemm`) and a "Payment Details" modal; the page inside the iframe calls `window.parent.closeModal(amount, refid, resultcode, IsBacktoOrg)` to show "Your payment has been processed successfully." (toast, title "Event"). Button `btnpay` -> `SaveParticipatePaymentInfo(TicketBookingId, EventId, MMUserId, UserID, OrgId, totalprice, RedirectUrl)`.
- API `participate-payment` (`EMS_ParticipatePaymentController.SaveParticipatePayment`, JWT, GET, param `ParticipateInfo` JSON `{TicketBookingId, EventId, MMUserId, Amount(decimal), UserId, OrgId, RedirectUrl}`): (1) `[EMS].[SaveParticipatePaymentInfo]` (scalar; returns payment id) with `TicketBookingId, EventId, UserId, OrgId, MMUserId, Amount` (all typed Int64 - **decimals truncated**); (2) on success RestSharp POST to `{MMAPIurl}api/MMPayment/MMAccessToken?OrgId&Amount&Id={paymentId}&RedirectUrl&MMUserId&IsCCaccountonly=True` (query values not URL-encoded); (3) response `ResultDetail` returned as `"200$<token>"`; the page then opens `{MMAPIurl}profile?AccessToken=<token>` in the iframe; (4) **immediately after creating the token** calls `[EMS].[ConfirmBooking]` (`TicketBookingId`) "to confirm booking for paid tickets" (before payment completion is known). Failure returns `"203$-99"`; toast "Unable to save." (title "Confirmation").
- Free registration path: no payment; goes to My Events.

**Participant sign-in (E-A.39)** `participant-login` (`ParticipantLogin(int signout=0)`): clears session when `signout=1` or when a participant/user is already signed in; sets session `DonorAPIurl`. View: Username (email, maxlength 100, email pattern) and Password (maxlength 50) + "remember" checkbox (not used). `CheckLogin()` -> API GET `check-login?Email&Password` (**anonymous**, credentials in query string) -> `[EMS].[ParticipantLogin]`; if a row is returned the API builds a JWT (HmacSha256, claim `Name=Email`, expiry 1 h, key = setting `AppSettings:key`) and returns `"<json of row>+<token>"` (the row includes `UserId, UserName, MM_UserId, OrgId, EventId, Email, Password`). The page copies `UserId, UserName, MM_RefId, OrgId, EventId, Email, LoginUserPassword, token` into MVC session through `EMS/ParticipantRegistration/EMSSetSessionStorage` and redirects to the event registration or `View-My-Events`. Toasts: "Username and Password is incorrect." (warning), "Sign In Failed." (error), title "Sign In".

**Participant sign-up (E-A.40)** `user-registration` (`UserRegistration`) with email OTP step (modal on landing/login page): `VerifyEmail()` -> API `verify-email?Subject&Receipients&Message` (subject "Hello this is verify your email", message "Your Otp is :") sends mail through `MailService.SendMail` and returns `"1,/<6-digit otp>"`; the page keeps the OTP in `sessionStorage["VerifyOTP"]` and `VerifyOTP()` calls API `verify-otp?OTP&VerifyOTP` which only compares the two strings the client supplies (returns 1 / -1; toast "OTP is valid." / "OTP is not valid."). Then redirect to `user-registration`. Form (id `participantregistertion-form`): First Name* (maxlength 50, letters only), Middle Name, Last Name*, DOB* (pickadate), Gender (radio Male=1 / Female=2), Email* (pattern `[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,4}$`, maxlength 100), Phone Number* (mask, maxlength 14), Password* (maxlength 50, strength, `PasswordStrength != 0`), Confirm Password*, Physical Address 1* (maxlength 100), Address 2, City* (maxlength 50), State (select), Zip Code* (maxlength 10), Country (select; options from Donor API `get-donor-add-details` Table/Table1, skipping index 0). Save `SaveParticipantRegistration()` -> API `save-participant-registration?Participant=<json>` (anonymous) -> `[EMS].[SaveParticipantRegistration]` (`ActionId=2` Save, `RegisterId, FirstName, MiddleName, LastName, DOB, Email, Gender, PhoneNumber, Password, PhysicalAddress1/2, City, State, ZipCode, Country, EventId, OrgId`); result `"1"` (= `Exists`) -> toast "Email Already Exists." else "Participant Registered Successfully." then redirect to `participant-login` and clear form. The model gender is `string` while the dv type is `Int`.

**Find more events (E-A.41)** `find-more-events`: grid of cards from `view-events` with `Status=4` (upcoming open for participants, `OrgId` from page), offset paging 10, card link `registration?eventid=&OrgId=`.

**View my events (E-A.42)** `View-My-Events`: `get-my-events?UserId` (anonymous) -> DataSet (Table events: `EventID, EventName, StartDate, ModeofEvent`; Table1 questions per event; accordion per event). Expanding loads `get-my-events-by-id?UserId&EventId&Offset` (Table1 registrations with `RegisterId`, `Payment`; Table2 Zoom meetings). Columns: Action, Payment, then one column per question. Row actions: edit (`edit-my-details?Id=<AES-encrypted RegisterId>`, key hard-coded in `crypto.js` usage), join Zoom (shown when payment is `3` or `-1`; meeting data incl. `MeetingId`, API key, secret, password are emitted in HTML attributes). Payment status map `GetPaymentStatus`: Free, New, Processing, Rejected, Paid, Cancelled, Reversal, Disputed, on Reserve (numeric codes -1.. in the view).

**Edit my registration (E-A.43)** `edit-my-details` (`EditparticipantDetails(string Id)`): `GetRegistrationQuestion` -> `get-registration-Questionsforupdate?RegisterID` renders the same dynamic form prefilled (`RegisteredValue`), Update -> `update-Paticipant-details` (`ParticipantQuestionId`, `ParticipantDetails`, `registrationId`) toast "Saved Successfully." / "Unable to Save." (title "Registration Questions") and back to `/View-My-Events`. Cancel link.

**Participant change password (E-A.44)** `participant-change-password`: User Name (session Email) disabled, Current Password disabled (value from session), New Password* (maxlength 50, strength), Confirm*. API `participant-update-password?Username&Password&Currentpassword` (see 2.12), response `"200"`/other; toasts "Updated Successfully." / "Updated Failed." / "Password does not meet requirements/Password Mismatched" / "Your current password is not correct.".

**Notifications (E-A.45)** `view-notifications`: `get-all-notifications?userId` (`GetNotification` ActionId=2) grid; header notification dropdown uses `get-notifications` (ActionId=1, DataSet) and `emsmake-notification-read?NotificationId` marks read.

**Session helpers (E-A.46, E-A.47):** `EMSSetSessionStorage(string SetSessionValues)` (GET, anonymous) deserialises JSON `ExistsingUser` and **writes whatever it receives into the session** (UserName, ParticipantUserId, Email, Password, MMRefId, Event-OrgId, EventId, TicketBookingId, token) - no verification; `CheckParticipantUserIDSession` (POST) returns `Login.Success` true when a participant or user id exists in the session.

Header navigation of the portal (participant layout): Find More Events, My Events, Change Password, Notifications, Sign Out (`participant-login?signout=1`).

### 2.11 Attendees (E-A.30 to E-A.35, E-A.79 to E-A.85)

MVC `AttendeesController` (constructor takes `IHostingEnvironment`):

| Action | Route | View | Notes |
|---|---|---|---|
| `ViewCheckInAttendees` | `view-checkin-attendees` | ViewCheckInAttendees | "Attendees List" (menu) / "Check-In Attendees" |
| `CheckInAttendees(int RegisterId)` | `check-in-attendees` | CheckInAttendees | ViewBag.RegisterId |
| `ViewAttendees` | `manage-attendees` | ViewAttendees | "Manage Attendees" |
| `AddAttendees(string registerId, int Attendee)` | `add-attendees` | AddAttendees | view/add attendee form |
| `ImportAttendees` | `import-attendees` | ImportAttendees | 3-step import |
| `ExportAttendees` | `export-attendees` | (file) | downloads the blank Excel template |
| `UploadFiles` | none (`/EMS/Attendees/UploadFiles`) | (JSON) | parses uploaded xlsx |
| `GetManageAttendees`, `GetAttendeesList` | none | - | mock lists |

**Check-in list** (`get-attendees-details?CheckIn&EventId`): filters `ddlTicketType` (Free/Paid, client), `ddlCheckInStatus` "Check-In Status" (0 All, 1 Check-In, 2 UnCheck-In; `onchange` reload). API maps: `CheckIn>0 && EventId>0`: 1->1, 2->0, ActionId=7 (CheckIn list) param `CheckIn`; else ActionId=8 (all attendees of event). Result DataSet: Table = question columns (`question`), Table1 = rows (dynamic columns by registration question + `checkIn`, `RegisterId`/value). Grid columns are built dynamically from the question names (names with `#`->space); column `checkIn` renders a check/uncheck icon (`SetCheckIn(id,1)` navigates to `check-in-attendees?RegisterId=`); row delete (`DeleteUser(id)` -> `delete-attendees`; toasts `DeleteSuccessMessage`/`DeleteFailedMessage`, title "Attendees List"). "Add" button -> `add-attendees`. Text filters, sort, client paging 25.
**Manage attendees** (`get-manage-attendees-details?tickettype&EventId`): `ddlTicketType` (0 All, 1 Free, 2 Paid); API: `tickettype>0 && EventId>0`: 1->0, 2->1, ActionId=10; else ActionId=9; same dynamic grid; buttons "Import Attendees" (`/import-attendees`), "Export Attendees" (anchor without handler - no behaviour).
**Check-in page**: "Scan to check-in (Switch to manual mode)" with `txtManualmode` (maxlength 15), "Process Entry" (`SetCheckIn()` -> `set-checkin?RegisterId&CheckIn=1`, API ActionId=6 on `[EMS].[AttendeesDetails]`, ExecuteCommand with `@ReturnValue`; returns the value; `>0` toast "Check In Successfully." else the **same success text with error type**; empty -> "Value Should Not Be Empty." warning; title "Check In"). Details panel from `get-attendees-details-by-id?RegisterId` (ActionId=5; Table[0] includes the barcode image name `QRCode`, shown from the file path). Cancel -> `/view-checkin-attendees`. Scanner = keyboard-wedge text input (no camera code found).
**Add/View attendee** (`AddAttendees`): dynamic registration form from `get-registration-Questions` for one ticket, or prefilled read-only (`get-registration-Questionsforupdate`) when viewing; buttons Save and Cancel (to `/view-checkin-attendees` or `/manage-attendees`). **Saving is unwired**: the page loads `ems-page/Attendees.js` which is missing; the API `save-eventregistration-details` (`EMS_AttendeesController.SaveParticipantRegistertionDetails`: `UserId, EventId, ParticipantQuestionId, ParticipantDetails` -> `[EMS].[SaveEventRegistrationByStaff]`, returns id) has no caller found.
**Delete** (`delete-attendees?RegisterId`): ActionId=3 on `AttendeesDetails`, returns bool.

**Import (3 steps: Download Excel Template, Upload, Import list)** `import-attendees` page, `ImportAttendees.js`:
1. Step 1: link "Download Excel Template for New Attendees" -> `/export-attendees`. `ExportAttendees` loads `wwwroot/ImportTemplete/EMSAttendeesList.xlsx` (GemBox.Spreadsheet, license key set in code), returns it as `EMSAttendeesList_{Event-OrgId}.xlsx` (no data, just the blank template).
2. Step 2: file input accept xlsx -> `Uploadfiles()` POST `/EMS/Attendees/UploadFiles/`. Server: only checks the **extension of the first file name** (`xlsx`), saves under `wwwroot\EMSAttendees_Import\` (renamed with a `ddMMyyyyHHmmssfff` suffix if the name exists), loads with GemBox, deletes the file, expects 9 columns (`FirstName, MiddleName, LastName, DOB, Gender, PhysicallyChallanged, Email, PhoneNumber, ReferredBy`; header texts "First Name *", "Middle Name", "Last Name", "DOB (mm/dd/yyyy)", "Gender (Male /Female)", "Physically Challanged (Yes/No)", "Email *", "Phone Number *(numbers only)", "ReferredBy"). Normalisation: phone digits -> `(###) ###-####`, DOB -> `MM/dd/yyyy`, gender `O/Other(s)`->Others, `F/Female`->Female, anything else (incl. empty)->Male, trims nulls. Returns the table as JSON; invalid -> a one-row table `IsValidFile=false` -> toast "Upload Valid File." (title "Import Attendees").
3. Step 3 grid of editable text inputs (maxlength 50) with per-row validation: FirstName required, Email required + valid, Phone required and >= 10 digits ("Please enter minimum 10 digits."), Gender must be a valid value ("Please enter a valid gender."), DOB required (labels in red). "Import" `SaveValidation()` -> if no `.requiredlabel` errors, builds comma-joined lists of each column and calls API `import-attendees` (GET, `Login_DonorAPIurl`) with params `FirstName, MiddleName, LastName, Gender, Email, DOB, PhoneNumber, PhysicallyChallanged, ReferedBy, OrgId` -> `[EMS].[ImportAttendeesDetails]` (DataSet; `table1` = rows that already exist with `email`). Toasts: success "Imported Successfully." (title "Attendees Import") and redirect to `/manage-attendees`; rows already present -> list of emails with title "Already Exist." (warning). Note: the API method signature is a single-row signature with scalar strings, and the procedure splits the comma lists (not found).
- Bug in header check: the loop sets `colcount = i` for every matching header and the file is accepted only when `colcount == 1`; the shipped template headers (e.g. "First Name  *", "Email  *") do not equal the expected strings, so the first column fails and `colcount` stays at its initial value 1 -> **the check accepts nearly any workbook and would reject a file whose headers all match**. Also `defaultvariable[i]` throws for sheets with more than 9 header cells.

### 2.12 Participant authentication API (E-A.103 to E-A.109)

`EMS_ParticipantAuthentication` (`[Route("api/[controller]")]`, `[ApiController]` but every action has its own `~/` route; **no class-level `[Authorize]`**: all actions are anonymous):
- `check-login` (`CheckLogin(Email, Password)`) -> `[EMS].[ParticipantLogin]` (DataTable). If rows: JWT as in 2.10; response `"<rows json>+<jwt>"`; no rows -> empty string. No lockout/rate limit. Password travels as query string.
- `participant-update-password` (`UpdatePassword(Username, Password, Currentpassword, ParticipantUserId=0, UserId=0)`) -> `[EMS].[UpdateParticipantPassword]`: `UserId>0` -> `ActionId=2`, `UserId`; `ParticipantUserId>0` -> `ActionId=1`, `ParticipantUserId` (no current password sent); otherwise `CurrentPassword`, `UserName`; always `NewPassword`. Returns `"200"` if procedure success else `"203"`. With a known `ParticipantUserId` the password can be reset without the current password (per the code read).
- `save-participant-registration` -> `[EMS].[SaveParticipantRegistration]` (see 2.10).
- `verify-email`, `confirmation-email` -> `MailService.SendMail` loop over comma separated recipients, returns `"1,0,.../"` status; `verify-email` also returns the generated 6-digit OTP (`Random.Next(0, 999999)` formatted `D6`) in the response. `verify-otp` compares client supplied strings.
- Mail: `MailService.SendMail(subject, content, to, cc, attachment)` sends only when `SMTPMailConfig:SendMailFlag == "1"` and wraps content in an HTML template (`FormatMailContent`, logo from `SMTPMailConfig:LoginURL`).

### 2.13 Discounts (E-A.20, E-A.21, E-A.87 to E-A.90)

- MVC `view-discounts` (`DiscountController.ViewDiscounts`): live page with modal **Add/Edit Discount** (`mdAddDiscount`, header `hdrtext` "Add Discount"/"Edit Discount"); `add-discount` (`AddDiscount`) is a static older prototype; `GetDiscount` mock.
- Modal fields: `txtDiscountCode` "Discount Code"* (maxlength 30), `ddlTicketTypeId` "Ticket Category"* (options come from `get-discounts-details` Table; disabled when editing), `ddlOfferType` "Offer Type"* (1 Buy X Get Y Free, 2 Reduction (fixed amount), 3 Percentage), `txtQtyBuy` / `txtQtyGet` "Quantity to Buy/Get"* (digits, maxlength 5; offer 1 only), `txtDiscountValue` "Discount Value"* (digits, max 100 intended for percentage; offer 2/3), `ddlAppliesTo` "Applies To"* (1 All the Ticket, 2 Specific Ticket, 3 Ticket Range; offers 2/3), `ddltickettype` (Free/Paid; when AppliesTo=2... see JS) and `ddlticketsname` "Ticket Number"* (maxlength 30; comma separated numbers for Specific, `a-b` range for Range, validators `NumberValidationS` / `NumberValidationR`). Visibility rules in `CheckOfferType()` / `CheckAppliesTo()`. Buttons Save (`DiscountSave()`), Cancel.
- Grid (`get-discounts-details?EventId`; DataSet Table = ticket categories, Table1 = discounts): Action (edit modal `GetDisCountDetailById`, delete with confirm), Discount Code, Offer Type, Ticket Category (`TicketCategory`), Discount Value, Ticket Number (`TicketType` column). Client paging 25; empty -> no-records block.
- API `save-discounts?Discounts=<json>` -> `[EMS].[DiscountCodeDetails]` ActionId=2 params `DiscountId, EventId, DiscountCode, OfferType, DiscountValue(decimal), AppliesTo, TicketType, TicketNumber (TrimEnd ','), TicketTypeId, QtyToBuy, QtyToGet, Seperator` (`","` when AppliesTo=2, `"-"` when 3, else empty). Returns Table row with `ReturnValue` and `From`: response string = `"1"` (exists) | `"<value>@<From>"` when `ReturnValue != "0"` | `Success` ("True"). UI: `"1"` -> `ExistsMessage` (warning); `"True"` -> `SaveSuccessMessage`, modal closes, grid reloads; `"-9999@..."` -> "From given tickets some of the tickets has already discount or There is no ticket to apply discount"; `"<n>@Price"` -> "Ticket Price is n. Please give the discount less then the Price."; `"<n>@Count"` -> "Ticket Quantity is n. Please give the ticket number less then or equal the quantity."; else `SaveFailedMessage` (title "Discounts").
- API `get-discounts-details-by-id` (ActionId=5), `delete-discounts` (ActionId=3), `get-discounts-details` (ActionId=1).
- Business rules visible: discounts are per event and per ticket category; a ticket cannot receive two discounts (-9999); fixed discount must be below price; quantity bound by ticket quantity; discount calculation at purchase is in `ApplyTicketDiscountDetails` (not found) and `get-tickets` Table1 returns discounts with `DiscountId, QtyToBuy, QtyToGet, DiscountValue, SNo, TicketId`. Offer type 1 with `offtype == "5"` handling in the summary indicates buy-X-get-Y.

### 2.14 Promotions and invitations (E-A.22 to E-A.24, E-A.110 to E-A.112)

- MVC `PromotionsController`: `marketing` (`Marketing`, sets `EventMenuActivePage`), `send-invitation` (`SendInvitations`), `sharing` (`Sharing`, public landing opened from the invitation e-mail link). No API for marketing.
- **Marketing**: "Share on Social Media": read-only registration link `{DMSURL}registration?EventId={session EventId}&OrgId={Event-OrgId}`, copy-to-clipboard (`ClipBoard()`), Facebook share (`https://www.facebook.com/sharer/...`) and Twitter share buttons (`GoToSocialMedia`); helper `fbs_click`/`ShareTwitter` build tracking links with `Sharedthrough`, `SharedOn`, `SharedBy`, `SharedEventId`, `SharedOrgId` (DMS feature).
- **Send Invitations**: fields `subject` "Subject"*, `messages` "Message" textarea, `mailid` "Recipients"* (comma separated, `validateMultipleMailId()` regex `^[A-Z0-9._%+-]+@([A-Z0-9-]+\.)+[A-Z]{2,4}$` and duplicate check against `mails`), read-only `mails` "Invitation already sent to". Button "Send Invitation" -> API `mail-sent-invitations?Subject&Receipients&Message&EventId&OrgId` (JWT): for every recipient `MailService.SendMail(Subject, Message + "<p>If you are interested <a href='{DMSURL}sharing?EventId=&OrgId=&Isparticipant=1' target='_blank'>Click here</a>", ...)`, returns string of `1,0,` per recipient; then the page calls `save-send-invitations?Receipients=<json>` (`InvitationId, EventId, Subject, Message, Receipients, OrgId`) -> `[EMS].[SaveSendInvitation]` ActionId=2 (ExecuteCommand) and shows "Sent Successfully." (title "Email Invitations"). Load history `get-send-invitations-details?EventId` (ActionId=1; DataTable `InvitationId`, `Receipients`). Note the JS success test is `if (result)` and the API returns a non-empty string even when every send failed.
- **Sharing**: Open Graph/Twitter meta tags, buttons "Are you interested?" Yes (`/registration`), No/close (`CloseWindow`), modals "Validate User" and "New User Sign Up?" ; unauthenticated.

### 2.15 Badges (E-A.25 to E-A.29, E-A.91 to E-A.99)

- MVC `BadgesController` (7 view actions, no logic): `view-event-badges` (`ViewEventBadges`), `view-event-badge-templates`, `add-custom-badge`, `badge-one`, `badge-two`, `badge-three`, `generate-dynamic-event-badges` (`GenerateDynamicBadges`).
- **Print Badges** (`ViewEventBadges`): filter `ddlUserRole` ("User Role": 0 All, 1 Participants, 2 Speakers) + "Filter" -> `get-event-badges-details?EventId&UserRoleId` -> `[EMS].[GetBadgesDetails]` (params `EventId`, `UserRoleId`, both typed Int though sent as strings) DataTable (`Name`, `EventName`, `Location`, `UserRole`, `Email`); grid with checkboxes; "Generate" -> `SaveBadgesList()` stores selected names in `localStorage["EventBadgesName"]` and calls `save-badges-info` (params from `lstEMSRoles` JSON array: `EventId, EventNames, Name ('|' separated), Location, UserRole, Email`, each cleaned of leading/trailing separators and `/`->space, `IsFlag=1`) -> `[EMS].[SaveBadgesList]` ActionId (none; `IsFlag=1`); then navigates to `view-event-badge-templates`. "Export Orders" link is a placeholder.
- **Template collections** (`ViewBadgeTemplateCollections`, `Badges.js ViewTemplateCollections`): `view-template?EventId` -> `[EMS].[SaveCK_EditordynamicTemplate]` ActionId=5, `IsPredefinedTemplate=1` -> templates (`TemplateId, TemplateTitle, TemplateImage, DynamicTemplateSource, PredefinedBadges`); predefined (ids <= 2 with `PredefinedBadges==1`) show image "Use This Badge" (`SavecustomBadges(id)` -> `generate-dynamic-event-badges?DynTemplateFlag=1&TempId=<id>=2`); custom ones show background image + HTML with delete (`DeleteTemplate` -> `delete-event-template?TemplateId`, ActionId=4, toast "Deleted Successfully." / "Unable to Delete..!" title "Badge Template") and "Use This Badge" (`SavePrecustomBadges`, ...`=3`). First tile "+" -> `add-custom-badge`. Static pages `badge-one/two/three` are non-functional.
- **Add custom badge** (`AddCustomBadge`): tabs Background / Text / Preview. Radio `customRadio` "Standard Badge" (1) vs "Custom Badge" (2); image upload `customFile` (accept `.jpg,.jpeg,.png`) -> `upload-files` (API `EMS_BadgesController.UploadFiles`, multipart; saves to `{StaticFilePath}\Attachment\EcoSystem\EMSBadgesImage\{name}_{timestamp}{ext}` where the timestamp is `DateTime.Now.ToString()` with `/`, `:`, spaces stripped; returns the new name), CKEditor 5 `editor` (maxlength 500) with placeholders `[NAME]`, `[EVENTNAME]`, `[LOCATION]`, `[USERROLE]`. "Preview" -> `preview-badges?EventId&DynamicTemplateSource&TemplateImage&IsPredefinedTemplate` -> `SaveCK_EditordynamicTemplate` ActionId=1 with `TemplateTitle="Demo Template"` (hard-coded), returns new template id (`RowUniqueId`) stored in `localStorage["LastInsertTemplateBadgesId"]`; `customize-template-badges?LastInsertTemplateBadgesId` (ActionId=3) reloads preview; `update-preview-badges?EventId&Templateid&IsActive` (ActionId=6) activates; "Generate Badge" -> `generate-dynamic-event-badges?=1`. Note the **API sends `IsPredefinedTemplate = 1` always** (ignores the client value) and the whole badge HTML is sent as a GET query parameter.
- **Generate/print** (`GenerateDynamicBadges`): `generate-dynamic-badges?EventId&Names&dyntemplateflag&tempid&templatetypeflag` -> two calls: `SaveBadgesList` ActionId=2 (`EventId, TemplateId, templatetypeflag`) then `SaveBadgesList` ActionId=3 (`Name` = names joined by `|`, with `/`->space, `EventId`, `TemplateId`) returning rows `Name, EventName, Location, UserRole, DynamicTemplateSource, TemplateImage`; JS replaces **only the first occurrence** of each placeholder via `String.replace` and renders the HTML straight into the page (`$().append`). Print: `PrintBadges()` opens a window with the markup and calls `w.print()` (browser print, no PDF/server export). Template selection is parsed from `window.location.search.split('=')` (fragile query parsing).
- Files: badge images in `EMSBadgesImage`; fallback background image hard-coded to an absolute URL on the doc server (`doc.allnewoptionc.com`).

### 2.16 Event lifecycle, status and menu (E-A.114)

- Status field `Event.Status` (int) comes from the support-data status list (`[EMS]` status table, administrated in `StatusView`; values not in this slice). Observed usages: dashboard `EventStatus` 1 = ongoing card, 2 = upcoming card; list tabs by `Status` param 0 all / 1 ongoing / 3 upcoming / 2 past (as parameter to `Event_GetEventDetails`); `Catagoryofevent` 1/2/3 returned per card; `_EventInfo` toggle "Publish" button (`update-event-status`) switches Status between 1 and 2 (text "Planning" when Status==2 else "Active"); session `Status` (`EventMenuActivePage`) and hidden `hdnEventStatus == 3` disable discounts, registration settings, ticket and registration edits (event closed/started - meaning to be confirmed from the status table).
- Left menu (`_GetEventMenuNavaigation`): Event Setup (Event Settings, Event Basic Info, Checklist, Budget, Donation, In-kind Items, Registration Form, Discounts, Sponsors, Speakers, Photo Gallery - each shown only if enabled in settings), Promotions (Marketing, Send Invitations, Live Streaming), Registrations (Registrations Settings, View Booking = orders, Manage Attendees), During & After Event (Attendees List = check-in, Print Badges, Post Event Survey, Event Evaluation).

### 2.17 Workflows (E-A.113, E-A.115 to E-A.117)

1. **Participant registration (paid)**: landing (`registration?EventId&OrgId`) -> pick tickets (client calls `applyDiscountDetail` per line) -> Checkout Now -> (sign-in or sign-up with e-mail OTP) -> registration summary + participant details per ticket -> `save-participantregistration-details` creates TicketBooking + registrations -> `registration-confirmation` -> `participate-payment` (payment row + MM token + `ConfirmBooking`) -> MM iframe -> gateway redirect back to MVC `registration-confirmation?...ResultDetails=...` -> `UpdateParticipatePaymentInfo` -> success toast. Free path skips payment. 
2. **Ticket sale rules**: registration window and max registrations from registration settings; per-ticket sales period, quantity, min/max per order; discount offers (X for Y free, fixed, percentage, all/specific/range) computed server-side by `ApplyTicketDiscountDetails`; participants limit vs event `NumberofParticipants`.
3. **Check-in**: attendee list -> open `check-in-attendees?RegisterId` -> scan or type barcode value -> `set-checkin` (note the page sends `RegisterId` from the hidden field, not the scanned text, so the typed/scanned value is only checked for non-empty).
4. **Badges**: select attendees -> save list -> choose template -> generate -> print.

---

## 3. Database objects (stored procedures called by this slice)

All in schema `EMS`. Source bodies **not found** in the repository; parameter lists come from the caller code. `A` = `ActionId` values used. Tables are inferred where named in code; otherwise "not found".

| # | Procedure | Called by | Parameters | Result shape | Tables / notes |
|---|---|---|---|---|---|
| 1 | `Event_UpdateEventDetails` | `save-event`, `update-greetings`, `update-event-status` | EventId, OrganizationId, EventName, EventDescription, StartDate, EndDate, StartTime, EndTime, Location, IsFundRaisingEvent, FundRaisingAmount, NoofVolunteersRequired, Status, Attachment, EventManager, EventType, Logo, TimeZone, IsVolunteerRequired, IsVolunteerNeededWithinOrg, IsGlobalShareEvent, CreatedBy, ModeofEvent, NumberofParticipants; or (Greetings1, Greetings2); or (ActionId=1, EventId, OrganizationId, Status) | `@ReturnValue` (new id, -99 duplicate name) | EMS event table(s) - not found |
| 2 | `Event_GetEventDetails` | `view-events` | OrganizationId, Status, Offset, EventName | DataSet: Table events (EventID, OrganizationID, EventName, Attachment, StartDt, CheckListCompletedCount, CheckListTotal, ParticipantCount, Catagoryofevent), Table1 (TotalEventsCount) | - |
| 3 | `Event_GetEventCoOrdinators` | `get-coordinators-data` | OrganizationId | Userid, Name | org users |
| 4 | `Event_GetEventDetailsById` | `get-event-detail-by-id` A=1, `delete-event` A=2, `get-volunteer-detail-by-id` A=3, `get-event-by-id` A=4 | ActionId, EventId | event row(s) (EventID, EventName, StartDate, EndDate, StartTime, EndTime, EventDescription, TimeZone, Location, EventType, EventManager, Status, flags, FundRaisingAmount, NoofVolunteersRequired, ModeofEvent, NumberofParticipants, Attachment, EventDay, EventTimer, Greetings) | delete is done by this proc (ExecuteCommand) |
| 5 | `Event_GetAllEventBasedDetails` | `get-all-event-data` | OrganizationId | DataSet: Table coordinators (UserId, Name), Table1 categories (CategoryId, CategoryName), Table2 statuses (StatusId, StatusName) | |
| 6 | `EventFeedBack` | `get-event-feedback*`, `save-event-feedback` | ActionId (1,2,3), EventId, OrgId, UserId, QuestionIds, Answers, AnswerIds | DataSet (Table events, Table1 QuestionId/Answer/AnswerId) | |
| 7 | `SaveTicketing` | tickets | ActionId (1,2,3,5), TicketId, EventId, TicketTypeId, AvailableQty, TicketType(bit), TicketPrice, TicketDescription, StartDate, EndDate, StartTime, EndTime, MinQty, MaxQty, OrgId | Table: TicketId, TicketName, AvailableQty, TicketsSold, TicketPrice, SalesPeriod, TicketTypeId, TicketType, StartDate.. ; Save returns Table(`ReturnValue`, `TicketId`) | ticketing table(s), `Ticketing_Ref` (per issued ticket) |
| 8 | `GetTickets` | `get-tickets` | EventId, OrgId | DataSet Table tickets (TicketId, name, price, AvailableQty "Unlimited", Min/Max), Table1 discounts, Table2 (IsRegistrationEnabled) | |
| 9 | `ApplyTicketDiscountDetails` | `applyDiscountDetail` | TicketId, TicketCount | TicketAmount, DiscountAmount, DiscountIds, BuyingTicketCount | discount logic |
| 10 | `FetchTicketingBarcodeList` | `save-ticket` side effect | ActionId (1 get, 2 save), TicketId or sQuery | NameCode, EventName, Ref_TicketId; A=2 executes `sQuery` text | `[EMS].[Ticketing_Ref]` (column QRCode) |
| 11 | `SaveRegistration` | unrouted `SaveCustomQuestions`/`GetCustomQuestions` | RegistertionQuestionXML | bool | dead |
| 12 | `SaveCustomQuestions` | `save-custom-question` | EventId, FormTitle, Description, Question (spaces->`#`, `,` list), InputType, InputValues (`|` list), IsRequired, QuestionId | success | questions + header tables |
| 13 | `GetCustomQuestions` | `get-custom-question` A=1, `Delete-custom-question` A=2 | ActionId, EventId, QuestionId | DataSet Table questions (QuestionId, Question, InputType, InputValues, IsRequired, IsLocked), Table1 header (FormTitle, Description), Table2 | |
| 14 | `GetRegistrationQuestions` | `get-registration-Questions` | EventId | QuestionId, Question, InputType, InputValues, IsRequired, FormTitle, Description | |
| 15 | `GetRegistrationToUpdate` | `get-registration-Questionsforupdate` A=1, `update-Paticipant-details` A=2 | RegisterId / registrationId, ParticipantQuestionId, ParticipantDetails, ActionId | questions + RegisteredValue | |
| 16 | `SaveTicketBooking` | `save-Ticket-Booking` | TicketBookingId, UserId, EventId, TotalAmount(int), ActionId=2, Amount, Discount, TicketId, TicketCount | `@ReturnValue` booking id | booking + booking items |
| 17 | `SaveCustomParticipantRegistration` | `save-participantregistration-details` | UserId, EventId, TotalAmount, Isparticipant, TicketId, DiscountId, IndividualTicketCount, IndividualTicketDiscount, checkout, TicketIdforindividualparticipant, ParticipantQuestionId, ParticipantDetails | `@ReturnValue` = TicketBookingId | booking, Ticketing_Ref, registrations/answers |
| 18 | `GetMyEvents` | `get-my-events*` | ActionId (1), UserId, EventId, Offset | DataSet (Table events, Table1 registrations+answers, Table2 zoom) | exposes Zoom API key/secret/password |
| 19 | `SaveParticipatePaymentInfo` | `participate-payment` | TicketBookingId, EventId, UserId, OrgId, MMUserId, Amount (Int64) | scalar payment id | payment table |
| 20 | `ConfirmBooking` | `participate-payment` | TicketBookingId | bool | booking status |
| 21 | `UpdateParticipatePaymentInfo` | MVC `Confirmation` | RefId, TotalAmount, FuzeId, ResultCode, ResultDetails, PaymentStatus, PaymentId, MMUserID | bool | payment + booking |
| 22 | `ParticipantLogin` | `check-login` | Email, Password | row incl. UserId, UserName, MM_UserId, OrgId, EventId, Email, Password | participant users (password storage format: not found) |
| 23 | `UpdateParticipantPassword` | `participant-update-password` | ActionId (1,2), ParticipantUserId or UserId, CurrentPassword, UserName, NewPassword | success | |
| 24 | `SaveParticipantRegistration` | `save-participant-registration` | ActionId=2, RegisterId, FirstName, MiddleName, LastName, DOB, Email, Gender, PhoneNumber, Password, PhysicalAddress1/2, City, State, ZipCode, Country, EventId, OrgId | `@ReturnValue` ("1" = email exists) | |
| 25 | `AttendeesDetails` | attendee APIs | ActionId (5 edit/by id, 3 delete, 6 check-in, 7 check-in list, 8 all, 9 manage all, 10 manage by ticket type), RegisterId, CheckIn, TicketType, EventId | DataSet Table (question names), Table1 (rows) | |
| 26 | `ImportAttendeesDetails` | `import-attendees` | OrgId, FirstName, MiddleName, LastName, Gender, Email, DOB, PhoneNumber, PhysicallyChallanged, ReferedBy (comma lists) | DataSet (table1 = already-existing emails) | |
| 27 | `SaveEventRegistrationByStaff` | `save-eventregistration-details` | UserId, EventId, ParticipantQuestionId, ParticipantDetails | id | |
| 28 | `GetOrder` | `get-orders` | EventId | BuyerName, TicketType, TicketCount, TicketBookedDate, Amount, DiscountCode | |
| 29 | `DiscountCodeDetails` | discounts | ActionId (1,2,3,5), DiscountId, EventId, DiscountCode, OfferType, DiscountValue, AppliesTo, TicketType, TicketNumber, TicketTypeId, QtyToBuy, QtyToGet, Seperator | DataSet / Table(ReturnValue, From) | |
| 30 | `GetBadgesDetails` | `get-event-badges-details` | EventId, UserRoleId | Name, EventName, Location, UserRole, Email | |
| 31 | `SaveCK_EditordynamicTemplate` | badge template APIs | ActionId (1 create, 3 get one, 4 delete, 5 list, 6 activate), EventId, TemplateId, TemplateTitle, DynamicTemplateSource, TemplateImage, IsPredefinedTemplate, IsActive | template rows / id | |
| 32 | `SaveBadgesList` | badge list/generate | ActionId (2 set template, 3 generate), IsFlag, Name, EventId, EventNames, Location, UserRole, Email, TemplateId, templatetypeflag | rows with rendered fields | |
| 33 | `SaveSendInvitation` | invitations | ActionId (1 get, 2 save), InvitationId, EventId, Subject, Message, Receipients, OrgId | DataTable | |
| 34 | `GetNotification` | `get-notifications` (A=1), `get-all-notifications` (A=2) | ActionId, UserId | DataSet / DataTable | |
| 35 | `Event_PhotoGallery` | MVC `EventRepository.SavePhotoGallery` | dv | DataSet | no caller in slice |

Inline SQL: `UPDATE [EMS].[Notifications] SET Isread =1 WHERE NotificationId=<id>` (`MakeNotificationRead`, concatenated; `NotificationId` is an int so not injectable, but still ad-hoc SQL); dynamic `UPDATE [EMS].[Ticketing_Ref] SET QRCode='...' WHERE Ref_TicketId =...` strings built in `Process`/`GenerateBarcode` and executed by procedure #10 (A=2). Tables explicitly named in code: `[EMS].[Notifications]`, `[EMS].[Ticketing_Ref]`. All other tables: not found.

---

## 4. Defects, security issues, dead code

Severity: C critical, H high, M medium, L low.

Security
1. C - **Payment confirmation is forgeable.** MVC `Confirmation` marks a payment as updated from plain query-string values (`ResultDetails`, `PaymentStatus`, `TotalAmount`, `Id`...) with no signature/token check and no server-to-server verification with the gateway.
2. C - **Booking confirmed before payment.** `participate-payment` calls `ConfirmBooking` right after obtaining the MM access token, not after payment success.
3. C - **Amounts supplied by the client.** `save-participantregistration-details` takes `TotalAmount`, `checkout`, `Discount`, `DiscountId`, ticket ids and counts from the client (they are only computed server-side during the preview call `applyDiscountDetail`); `participate-payment` takes `Amount` from the client and truncates decimals (Int64). Whether the procedures recompute is unknown (bodies not found).
4. C - **Unauthenticated data access / IDOR.** `EMS_OrdersController` (orders with buyer names) and `EMS_ParticipantsController` (notifications, mark read) have no `[Authorize]`; `get-my-events`, `get-event-detail-by-id`, `get-event-by-id`, `view-events`, `get-tickets`, `get-ticketing-details`, `applyDiscountDetail` are anonymous by design but accept arbitrary ids; all other APIs check only "any valid JWT", not ownership of `EventId`/`OrgId`/`UserId`/`RegisterId`/`TicketId`/`DiscountId` (client-supplied ids everywhere).
5. C - **No roles.** The participant JWT (issued by `check-login`, signed with the same key as organiser tokens, claim only e-mail) satisfies `[Authorize]` on every admin endpoint (`save-event`, `delete-event`, `delete-attendees`, `set-checkin`, `save-discounts`, `mail-sent-invitations`, ...). Any registered participant can administer events.
6. H - **Anonymous mail relay.** `verify-email` and `confirmation-email` are anonymous and send arbitrary subject/body (HTML) to arbitrary recipients; `mail-sent-invitations` injects raw `Message` HTML.
7. H - **OTP is not a control.** `verify-email` returns the OTP to the browser; `verify-otp` only compares two client strings; OTP kept in `sessionStorage`; random from `System.Random`. E-mail ownership is never actually verified server-side.
8. H - **Password handling.** Credentials in URL query strings (`check-login`, `participant-update-password`, `Update-password`); `check-login` response returns the user's `Password` column, which the page then stores in session via `EMSSetSessionStorage` and in hidden fields (also used client-side to validate "current password"); `participant-update-password` resets a password given only `ParticipantUserId`; no lockout/rate limit; storage format of passwords unknown (open question).
9. H - **Session injection.** `EMSSetSessionStorage` (anonymous GET) lets any visitor write `ParticipantUserId`, `Email`, `token`, `Event-OrgId`, `EventId`, `MMRefId`, `TicketBookingId` into the MVC session; later pages trust those values (`MM_UserId` passed to payment, `Event-OrgId` used for dashboard).
10. H - **Secrets in code/config** (names only): connection string with SQL login in `ECOSystem.API\appsettings*.json` (`ConnectionStrings:OptionCConnString`, remote server); JWT key `AppSettings:key` is a short human phrase and `AppSettings:Token`; SMTP credentials via `SMTPMailConfig:MUserName/MPassword`; GemBox license key hard-coded in `AttendeesController.ExportAttendees` and `UploadFiles` (plus `GemBoxSettings.LicenseKey`); client-side AES passphrase hard-coded in the view/JS for `RegisterId` encryption (`CryptoJS.AES.encrypt(..., '<passphrase>')`, security by obscurity); Zoom API key/secret/password returned by `get-my-events-by-id` into the page (any participant sees them).
11. H - **File upload.** `Event/UploadFiles`, `Event/UploadLogo` (anonymous, no extension/size/type check, original file name used in the path -> path traversal and overwrite), `Attendees/UploadFiles` (extension checked from the client-supplied name of the first file only; saved under `wwwroot`; name used in path), `upload-files` (badges: any extension) all write to the web/doc folders. Possible code execution if the doc host executes script types.
12. H - **XSS.** Badge `DynamicTemplateSource` (CKEditor HTML) is stored and rendered with `.append()`/`.html()` without sanitisation; participant names/answers concatenated into HTML strings in several grids (`ViewMyEvents`, registration forms); mail bodies built from unencoded input.
13. M - **TLS validation disabled** process-wide in `EventController.Index` (`ServerCertificateValidationCallback` returns true).
14. M - **CORS** policy allows any origin with credentials; JWT `ValidateIssuer/Audience=false`, `RequireHttpsMetadata=false`.
15. M - **SQL**: `FetchTicketingBarcodeList` (A=2) executes a client-of-procedure-built SQL string (`sQuery`) - dynamic SQL; `MakeNotificationRead` concatenates SQL (int typed). Everything else is parameterised through `DataValue`.
16. M - **State changes via GET** (save, delete, check-in, payment, status) with data in the query string: CSRF-able, logged in server/proxy logs, URL length limits (event, badge HTML, imports, multi-participant registrations).
17. M - `Confirmation`/`RegistrationSummary` accept 10 query parameters including `MMUserId`, `Id`, `TotalAmount`; `ParticipantRegistration` sets session `Event-OrgId` / `EventId` from the URL (anonymous).
18. L - `SendConfirmationMail` in `RegistrationSummary` has a hard-coded personal e-mail recipient (test code in production path).
19. L - Hard-coded absolute doc-server image URL in `Badges.js`; hard-coded demo texts ("Demo Template", "Hello this is verify your email").

Functional / logic
20. H - `SaveEvent`: `Attachment.TrimEnd(',')` null reference when no cover image; all errors swallowed and an empty response returned (the page then shows "Unable to Save.").
21. H - `AddAttendees` Save is unwired (`ems-page/Attendees.js` missing); API `save-eventregistration-details` has no caller; staff cannot add attendees from this page.
22. H - Attendee import: header validation `colcount == 1` is wrong (see 2.11), index-out-of-range when > 9 header cells, comma-joined values break on commas inside names, long GET URLs for large files, Gender defaults to Male when blank.
23. M - `CheckIn` page sends the hidden `RegisterId`; the scanned/typed text is not used; success toast text is used for the error branch.
24. M - `delete-event` uses a "get details" procedure with ActionId=2; semantics (soft/hard delete, cascade to tickets/orders) unknown.
25. M - `SaveTicketBooking` (API `save-Ticket-Booking`) sets `TotalAmount` as `Int32` and re-adds `TicketBookingId` in a loop; no caller found in slice (dead?).
26. M - Money typed as Int in `SaveParticipatePaymentInfo`/`SaveTicketBooking` (cents lost).
27. M - `GetEventFeedbackById` call from MVC omits `eventId` (always 0).
28. M - Duplicate element ids (`rbtnOnline`, `txtTicketName` unused/not sent), `ValidateTimeRange` text selectors; `GenerateDynamicBadges` parses the URL with `split('=')`; placeholders replaced only once per badge.
29. M - Barcode (CODE128) generated only on first ticket save, deletes and recreates the folder; field called `QRCode` but not a QR; files written under a path built from numeric TicketId (safe) but from a DB `NameCode` for the file name.
30. L - Unreachable API actions (no route): `GetCustomQuestions`, `SaveCustomQuestions`; public helper methods `Process`, `GenerateBarcode`, `SaveUniqueFile` appear as actions; `EMS_OrdersController.Index`, `EMS_BadgesController.Index` return views that do not exist.
31. L - Dead/prototype MVC code: `CreateCustomer/EditCustomer/DeleteCustomer`, `GetOrders/GetTicketing/GetDiscount/GetRegistration/GetManageAttendees/GetAttendeesList`, views `Index - Old`, `GridView`, `CalendarEvents` (no model), `AddTicket`, `ViewTickets`, `AddDiscount`, `CustomRegistration`, `RegistrationFormView`, `EventBadgeOne/Two/Three`, `Payment`, `Export Orders` / `Export Attendees` placeholders; `EventRepository.SavePhotoGallery` unused here.
32. L - MVC `EventBasicInfo` throws when the API returns no row (`dt.Rows[0]`); `Index` swallows all errors and shows an empty dashboard.
33. L - Menu/permission model: settings flags only hide menu items; the pages stay reachable by URL.

---

## 5. Open questions

1. Stored procedure bodies (all 35) are not in the repo: where is the database script source? Needed to confirm: capacity and duplicate checks, discount calculation, booking/payment status transitions, delete semantics, password storage, what `SaveCustomParticipantRegistration` recomputes.
2. Event `Status` code table: meaning of 1/2/3/4 (ongoing, upcoming, past, closed?) and the rule behind `hdnEventStatus == 3` disabling edits; how `Catagoryofevent` is derived (dates vs status).
3. Payment status codes (`Payment` -1..8 in `ViewMyEvents`, `PaymentStatus` from MM) and the booking states (New, Processing, Paid ...): official list and who may move between them. Is `ConfirmBooking` meant to mean "reserve seats"?
4. Payment gateway: is MattMoney ("MM") still the target gateway for the new system, and what is the callback contract (signed? webhook?). The legacy relies on a browser redirect.
5. Participant accounts: separate user store (`ParticipantLogin`) vs main users (`UserId`/`MM_UserId` mix); how are participants linked to donors/parishioners in the new system; password hashing scheme.
6. How are roles (organiser, admin, participant, volunteer) distinguished in the DMS login that issues organiser tokens? None are enforced in this slice.
7. Is QR/barcode check-in (camera or scanner) required? Legacy uses a keyboard-wedge text box and a CODE128 image per ticket (`Ticketing_Ref.QRCode`).
8. Are the static prototypes (custom registration forms, badge one/two/three, static ticket/discount add pages, calendar) in scope for migration or only the live equivalents?
9. Invitation emails: link target is `{DMSURL}sharing?...&Isparticipant=1`; confirm the new public landing route.
10. Tracking fields on share links (`Sharedthrough`, `SharedBy`...) - are they stored/used (DMS feature)?
11. Quantity semantics: `AvailableQty = 0` means unlimited, but does a "remaining" counter exist (the `-1/-2/N` return codes of `SaveTicketing` need the procedure to document).
12. Orders screen: expected columns (buyer, status, fees, net sales, actions) in the mock vs live grid - which set is required? Cancel/resend/confirm/reminder buttons are commented out.
13. Zoom meetings for participants: should credentials ever reach the browser? (belongs to Live Streaming slice).
14. Time zone handling: `TimeZone` stored as int; dates stored as `mm/dd/yyyy` strings passed as Varchar - confirm column types.

---

## 6. ITEM LIST

MVC pages and actions
- E-A.1 Event dashboard (`event-dashboard`, Event/Index, API get-event-data via RestSharp, 8 result tables).
- E-A.2 Events list with tabs All/Ongoing/Upcoming/Past, search, server paging 10 (`view-events`).
- E-A.3 Event create/edit/view form (`event-basic-info`, 25 fields, save-event, get-event-detail-by-id, delete-event).
- E-A.4 Event settings module toggles (`event-settings`, save/get-event-settings in Settings API).
- E-A.5 Organiser change password (`event-change-password`, Donor API Update-password).
- E-A.6 Events calendar (`calendar-events`, prototype, no data).
- E-A.7 Grid sample (`grid-sample`, prototype).
- E-A.8 Add event evaluation (`add-event-summary`, event dropdown + free-text answers).
- E-A.9 View events evaluation (`view-events-summary`).
- E-A.10 Cover image upload (`/EMS/Event/UploadFiles`, thumbnail 150x150).
- E-A.11 Organizer logo upload (`/EMS/Event/UploadLogo`).
- E-A.12 Demo actions CreateCustomer/EditCustomer/DeleteCustomer (dead).
- E-A.13 Registration settings (`registration-settings`, enable, window, max count).
- E-A.14 Registration form view (`registration-form-view`, mock).
- E-A.15 Create registration form wizard: tickets + registration questions + greetings (`create-registration-form`).
- E-A.16 Custom registration (`custom-registration`, static mock).
- E-A.17 View orders / booking (`view-orders`, client grid, get-orders).
- E-A.18 View tickets (`view-tickets`, mock).
- E-A.19 Add ticket (`add-ticket`, static mock).
- E-A.20 View discounts with add/edit modal (`view-discounts`).
- E-A.21 Add discount (`add-discount`, static mock).
- E-A.22 Marketing: share link, Facebook, Twitter (`marketing`).
- E-A.23 Send invitations (`send-invitation`, mail + history).
- E-A.24 Public sharing landing (`sharing`, invitation link target).
- E-A.25 Print badges attendee selection with role filter (`view-event-badges`).
- E-A.26 Badge template collections (`view-event-badge-templates`, use/delete).
- E-A.27 Add custom badge: background image + CKEditor text + preview (`add-custom-badge`).
- E-A.28 Static badge pages one/two/three (`badge-one`, `badge-two`, `badge-three`).
- E-A.29 Generate and print dynamic badges (`generate-dynamic-event-badges`).
- E-A.30 Check-in attendees list with filters (`view-checkin-attendees`).
- E-A.31 Check-in attendee entry page, scan/manual (`check-in-attendees`).
- E-A.32 Manage attendees list with ticket type filter (`manage-attendees`).
- E-A.33 Add / view attendee detail form (`add-attendees`, save unwired).
- E-A.34 Import attendees: template, upload parse, editable review, import (`import-attendees`, `/EMS/Attendees/UploadFiles`).
- E-A.35 Export blank attendee Excel template (`export-attendees`).
- E-A.36 Public registration landing: banner, speakers, sponsors, gallery, ticket picker with live discounts (`registration`).
- E-A.37 Registration summary with participant questions per ticket (`registration-summary`).
- E-A.38 Registration confirmation, payment modal, payment-return handler (`registration-confirmation`).
- E-A.39 Participant sign-in (`participant-login`).
- E-A.40 Participant sign-up with e-mail OTP (`user-registration`).
- E-A.41 Find more events (`find-more-events`).
- E-A.42 View my events and registrations, Zoom join (`View-My-Events`).
- E-A.43 Edit my registration details (`edit-my-details`).
- E-A.44 Participant change password (`participant-change-password`).
- E-A.45 Participant notifications (`view-notifications`).
- E-A.46 EMSSetSessionStorage helper (anonymous session writer).
- E-A.47 CheckParticipantUserIDSession helper.
- E-A.48 Mock grid actions GetRegistration/GetOrders/GetTicketing/GetDiscount/GetManageAttendees/GetAttendeesList (dead).

API actions (EMS_EventController)
- E-A.49 `save-event` create/update event.
- E-A.50 `view-events` paged event list by status (anonymous).
- E-A.51 `get-all-event-data` coordinators, categories, statuses.
- E-A.52 `get-coordinators-data` event co-ordinators.
- E-A.53 `get-event-detail-by-id` (anonymous).
- E-A.54 `delete-event`.
- E-A.55 `get-volunteer-detail-by-id`.
- E-A.56 `update-greetings`.
- E-A.57 `update-event-status`.
- E-A.58 `get-event-by-id` (anonymous, DataTable or JSON string).
- E-A.59 `get-event-feedback-by-id`.
- E-A.60 `get-event-feedback`.
- E-A.61 `save-event-feedback` (POST).

API actions (EMS_RegistrationController: tickets, questions, participant registration)
- E-A.62 `get-ticketing-details` (anonymous).
- E-A.63 `applyDiscountDetail` price/discount preview (anonymous).
- E-A.64 `get-tickets` tickets, discounts, registration flag (anonymous).
- E-A.65 `save-ticket` with barcode generation.
- E-A.66 `delete-ticket`.
- E-A.67 `get-ticketing-by-id`.
- E-A.68 `GetCustomQuestions` / `SaveCustomQuestions` (no route, dead).
- E-A.69 `save-custom-question` (POST).
- E-A.70 `get-custom-question`.
- E-A.71 `Delete-custom-question`.
- E-A.72 `save-Ticket-Booking` (admin booking, no caller).
- E-A.73 `get-registration-Questions`.
- E-A.74 `get-registration-Questionsforupdate`.
- E-A.75 `update-Paticipant-details`.
- E-A.76 `save-participantregistration-details` (anonymous, creates booking).
- E-A.77 `get-my-events` (anonymous).
- E-A.78 `get-my-events-by-id`.

API actions (EMS_AttendeesController)
- E-A.79 `get-attendees-details` check-in list.
- E-A.80 `get-manage-attendees-details`.
- E-A.81 `get-attendees-details-by-id`.
- E-A.82 `delete-attendees`.
- E-A.83 `set-checkin`.
- E-A.84 `import-attendees` (API).
- E-A.85 `save-eventregistration-details` (staff registration, no caller).

API actions (others)
- E-A.86 `get-orders` (no authorization).
- E-A.87 `get-discounts-details`.
- E-A.88 `get-discounts-details-by-id`.
- E-A.89 `save-discounts`.
- E-A.90 `delete-discounts`.
- E-A.91 `get-event-badges-details`.
- E-A.92 `upload-files` (badge image).
- E-A.93 `save-badges-info`.
- E-A.94 `customize-template-badges`.
- E-A.95 `preview-badges`.
- E-A.96 `update-preview-badges`.
- E-A.97 `generate-dynamic-badges`.
- E-A.98 `view-template`.
- E-A.99 `delete-event-template`.
- E-A.100 `get-notifications` (no authorization).
- E-A.101 `get-all-notifications` (no authorization).
- E-A.102 `emsmake-notification-read` (no authorization).
- E-A.103 `check-login` participant login and JWT (anonymous).
- E-A.104 `participant-update-password` (anonymous).
- E-A.105 `save-participant-registration` (anonymous).
- E-A.106 `verify-email` OTP mail (anonymous).
- E-A.107 `verify-otp` (anonymous).
- E-A.108 `confirmation-email` (anonymous).
- E-A.109 `participate-payment` payment record + gateway token + ConfirmBooking.
- E-A.110 `mail-sent-invitations`.
- E-A.111 `save-send-invitations`.
- E-A.112 `get-send-invitations-details`.

Workflows
- E-A.113 Participant registration end to end (paid and free).
- E-A.114 Event lifecycle, status and menu gating.
- E-A.115 Ticket sale rules and discount calculation.
- E-A.116 Payment flow with gateway redirect and return handler.
- E-A.117 Attendee check-in flow.

Duplicates MVC vs API: MVC and API expose no duplicated business actions (the MVC side is a shell); the only overlaps are the route strings reused on different hosts (`view-events`, `import-attendees`) and the participant landing/discount/ticket pages that exist both as mock MVC actions (`GetTicketing`, `GetDiscount`, `GetOrders`, `GetRegistration`) and as the real API actions (`get-ticketing-details`, `get-discounts-details`, `get-orders`, `get-custom-question`).
