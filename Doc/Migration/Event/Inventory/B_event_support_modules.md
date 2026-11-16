# Event (EMS) inventory, part B: support modules

Source: `D:\Catholic soft\Backend\EcoSystem` (read-only analysis, nothing modified).
Scope: Speakers, Sponsors, Budget, Checklist, Contact Directory, Event Donations and In-Kind gifts, Zoom live streaming, Organization Profile, Photo Gallery, Post-Event Survey, Support Data, EMS dashboard / calendar / menu / layout, and the settings API. Part A (Event, Registration, ParticipantRegistration, Attendees, Orders, Ticketing, Discount, Promotions, Badges) and Volunteer (VMS) are out of scope and only mentioned where part B depends on them.

Conventions used below:
- "MVC" = `ECOSystem/Areas/EMS` (Razor shell pages). "API" = `ECOSystem.API/Controllers/EMS_*Controller.cs` (JWT web API, base URL taken from the session value `DonorAPIurl`, rendered into the hidden field `Login_APIurl`).
- The MVC controllers are almost empty: they only `return View()`. All data work is done by jQuery `$.ajax` calls from the page (or from `wwwroot/assets/js/scripts/ems-page/*.js`) straight to the API with header `Authorization: Bearer <Login_token>`.
- Stored procedure names come from `ECOSystem.API/Data/EMS_I*Repository.cs` (`sSQL = "[EMS].[...]"`). Parameter names are the string constants in `ECOSystem.API/Models/EMS_CommonVariables.cs` (the constants resolve to the same-named SQL parameter; the literal values were not expanded for every constant). **No `.sql` file exists anywhere under `D:\Catholic soft`, so no procedure body, table or column definition was found. Every "tables touched" and "result shape" statement below is inferred from the calling code and is marked "inferred".**
- Action codes (`EMS_CommonVariables`): Get = 1, Save = 2, Delete = 3, GetSupportData = 4, Edit(by id) = 5, SetPriority = 6, SetasCompleted = 7, SetasNotCompleted = 8, CheckListFilter = 2, `Exists` return value = "1". Several procedures reuse the number with a different meaning (listed per feature).
- Save/Delete repository calls pass `getlastinsert_ID = true` or `false` to `SQLServerHandler.ExecuteCommandAsync`. When `true`, the handler adds an `@ReturnValue int OUTPUT` parameter, so that procedure must declare it. When `false` there is no output, and `result.Success` only means "no exception". Command timeout is 0 (unlimited) for all calls.
- Event status 3 means "Completed": many pages disable their controls client-side when `hdnEventStatus == 3` (hidden field filled from session `Status`). This is never enforced on the server.
- Session-driven context: `_ViewStart.cshtml` writes hidden fields `Login_token`, `Login_APIurl`, `Login_url`, `hdnEventId` (session `EventId`), `hdnOrgId` (session `Event-OrgId`), `hdnEventStatus` (session `Status`) into every EMS page.

---

## 1. Overview and file list

### 1.1 Counts

| Item | Count |
|---|---|
| MVC controllers in slice | 11 (Speakers, Sponsors, Budget, Checklist, ContactDirectory, Donation, EMS_Zoom, OrganizationProfile, PhotoGallery, PostEvaluation, SupportData) |
| MVC public actions | 56 (of which 12 are dummy stubs, mock pages or helper endpoints with no real use, see section 4) |
| API controllers in slice | 13 |
| API actions | 94 (SupportData alone has 30) |
| Views in slice folders | 39 `.cshtml` (+ shared/layout/dashboard views in 1.3) |
| Distinct stored procedures | 33 |
| `.sql` files found | 0 |

### 1.2 Backend files

MVC (`D:\Catholic soft\Backend\EcoSystem\ECOSystem\Areas\EMS\`):
- `Controllers`: `SpeakersController.cs`, `SponsorsController.cs`, `BudgetController.cs`, `ChecklistController.cs`, `ContactDirectoryController.cs`, `DonationController.cs`, `EMS_ZoomController.cs`, `OrganizationProfileController.cs`, `PhotoGalleryController.cs`, `PostEvaluationController.cs`, `SupportDataController.cs`.
- `Data`: `EMS_IZoomRepository1.cs` (MVC-side Zoom repository, procedure `[EMS].[ZoomDetails_CRUD]`), `IEventRepository.cs` (only `SavePhotoGallery`, procedure `[EMS].[Event_PhotoGallery]`).
- `Models`: `Speakers.cs`, `Checklist.cs`, `ContactDirectory.cs`, `Donation.cs`, `OrganizationProfile.cs`, `PaymentDetails.cs` (dummy row types for the stub `GetXxx` actions), `EMS_Zoom.cs` (`EMS_Zoom`, `ZoomDetails`), `EMSCommonMethod.cs` (`GetReducedImage`, thumbnail via `Image.GetThumbnailImage`).
- Routes: `ECOSystem.Framework/CommonURLRouting.cs` (classes `LiveStream`, `Budget`, `Checklist`, `Speaker`, `Sponsors`, `ContactDirectory`, `OrganizationProfile`, `SupportData`, `PostEvaluation`, `PhotoGallery`, `Donation`, `Events`).

API (`D:\Catholic soft\Backend\EcoSystem\ECOSystem.API\`):
- `Controllers`: `EMS_SpeakersController`, `EMS_SponsorsController`, `EMS_BudgetController`, `EMS_CheckListController`, `EMS_ContactDirectoryController`, `EMS_DonationsController`, `EMS_ZoomController`, `EMS_OrganizationProfileController`, `EMS_PhotoGalleryController`, `EMS_PostEvalutionController`, `EMS_SupportDataController`, `EMS_DashboardController`, `EMS_SettingsController`.
- `Data`: `EMS_ISpeakersRepository`, `EMS_ISponsorsRepository`, `EMS_IBudgetRepository`, `EMS_ICheckListRepository`, `EMS_IContactDirectoryRepository` (class `EMS_ContactDirectorys`), `EMS_IDonationsRepository`, `EMS_IZoomRepository`, `EMS_IOrganizationProfileRepository`, `EMS_IPhotoGalleryRepository`, `EMS_IPostEvalutionRepository`, `EMS_ISupportDataRepository`, `EMS_IDashboardRepository`, `EMS_ISettingsRepository` (all in `Data\`).
- `Models`: `EMS_Budget.cs`, `EMS_CheckList.cs`, `EMS_ContactDirectory.cs`, `EMS_Donation.cs`, `EMS_OrganizationProfile.cs`, `EMS_SupportData.cs`, `EMS_Zoom.cs`, `EMS_Discounts.cs` (misnamed file: also holds `EMS_Speakers`, `EMS_Sponsors`, `EMS_RegistrationSettings`, `EMS_SendInvitations`, `EMS_EventSettings`), `EMS_CommonVariables.cs` (route constants `EMS_Routings`, parameter names, action codes).
- Infrastructure: `ECOSystem.DBEngine/SQLServerHandler.cs` (parameterised `SqlCommand`, `CommandType.StoredProcedure`), `ECOSystem.API/Startup.cs` (CORS policy `AllowOrigin`, JWT).

### 1.3 Views, scripts, layout (all under `ECOSystem\`)

Feature views: see each section in 2. Page scripts in `wwwroot\assets\js\scripts\ems-page\`: `speakers.js`, `sponsor.js`, `budget.js`, `checklist.js`, `ContactDirectory.js`, `organization-profile.js`, `photogallery.js`, `ZoomMeeting.js`, `AdminEventSurvey.js`, `dashboard.js`, `ems.pages.js`, `EventFeedback.js` (belongs to Event evaluation, part A). Validation helpers in `wwwroot\app-assets\js\scripts\forms\validation\`: `speakers-validation.js` (also used by Sponsors), `budget-validation.js`, `contactdirectory-validation.js`, `donation-validation.js`, `share-survey-validation.js`.

Dashboard / home / calendar / layout / menu (part B owns these):
- `Areas\EMS\Views\Event\Index.cshtml` (EMS home, route `event-dashboard`, served by part-A `EventController.Index`). `Index - Old.cshtml` is dead.
- `Areas\EMS\Views\Event\CalendarEvents.cshtml` (route `calendar-events`) + `wwwroot\app-assets\js\scripts\extensions\calendar\calendars-data.js`.
- `Areas\EMS\Views\Event\EventSettings.cshtml` (route `event-settings`, part-A controller, consumes the settings API of this part).
- `Views\Shared\_LayoutEMS.cshtml`, `Views\Shared\_LayoutEMSMenu.cshtml`, `Areas\EMS\Views\_ViewStart.cshtml`, `Areas\EMS\Views\_ViewImports.cshtml`, `Areas\EMS\Views\Shared\_EventInfo.cshtml`, `_GetEventMenuNavaigation.cshtml`, `_NoRecords.cshtml`, `_JsGridFiles.cshtml`, `_TostUIGridCSS.cshtml`, `_TostUIGridJs.cshtml`.
- Orphans: see section 1.4.

### 1.4 Orphans, dead and duplicated files

| File / code | Status |
|---|---|
| `Views\Speakers\AddSpeaker.cshtml` | Static mock (fields have no ids bound to script). Real add/edit is the modal inside `Speakers.cshtml`. Route `add-speaker` still reachable. |
| `Views\Sponsors\AddSponsor.cshtml` | Static mock (references a sample image `Sponsors/Dominos.png`, undefined `SponsorLogo` function). Real add/edit is the modal in `Sponsors.cshtml`. Route `add-sponsor`. |
| `Views\Budget\AddPayment.cshtml`, `PaymentDetails.cshtml` | Static mocks. `PaymentDetails` calls MVC stub `/EMS/Budget/GetPaymentDetails` (dummy data). Real payment add/edit is the modal in `AddBudget.cshtml`. Menu link `payment-details` is commented out. |
| `Views\Checklist\AddChecklist.cshtml` | Static mock with "Option 1..7" selects. Real add/edit is the right side-panel in `Checklist.cshtml`. |
| `Views\Checklist\Checklist_bkp-on-21-jul-2021.cshtml` | Backup copy (86 KB), no action. |
| `Views\Donation\AddDonation.cshtml` | Static mock. Real add/edit is the modal in `ViewDonation.cshtml`. |
| `Views\Donation\ViewInKindItem.cshtml` | Copy of the donation page with the wrong title "Donation In-Kind Items", an "Add" button pointing to `/create-live-stream`, hard-coded `hdnEventId=1` / `hdnOrgId=8931`, and it calls the cash-donation API. Route `view-inkind-item` exists. Menu uses `add-inkind-item` instead. Treat as dead. |
| `Views\OrganizationProfile\` has only `AddOrganizationProfile.cshtml`; the action `OrganizationProfile()` (route `organization-profile`) has **no view file** (`Views\OrganizationProfile\OrganizationProfile.cshtml` not found), so that route fails at runtime. |
| `Views\PostEvaluation\AddPostEvaluation.cshtml` | Static mock (predefined-question tables, no script). Menu link was replaced by `event-survey`. |
| `Views\EMS_Zoom\NewLiveStreaming.cshtml` | Legacy full-page form copied from the Volunteer module (breadcrumb "Volunteers", links `/admin-dashboard`, `~/viewvolunteers`, cancel to `~/view-live-stream?evntId=`). Superseded by the modal in `ViewZoomMeeting.cshtml`. |
| `EMS_ZoomController.CreateZoom` (route `add-live-stream`) and `DeleteZoom` (route `delete-live-stream`), `ZoomMeeting` view | Legacy server-side path (see 2.7); the live UI uses the API. |
| MVC stubs `GetSpeakers`, `GetPaymentDetails`, `GetCheckList`, `GetContactDirectory`, `GetDonation`, `GetOrganizationProfile` | Return hard-coded sample rows (names "Nikil", "Ryan", ...), dummy `GridResponse` classes. Only `PaymentDetails.cshtml` (a mock) calls one. |
| `Views\EventTest\*` (3 views) | No controller named `EventTest`; `JSGridSample` calls `/EMS/EventTest/GetCustomers` which does not exist. Orphan. |
| `Views\Event\Index - Old.cshtml`, `Views\Shared\_LayoutEMS._old.cshtml` | Old copies, not referenced. |
| `Views\Event\GridView.cshtml` (route `grid-sample`) | Demo page; calls `get-basic-grid-data` via `Areas\Samples`. |
| API `EMS_DashboardController.GetBasicGridData` (`get-basic-grid-data`) | Demo only (`[EMS].[GetBasicData]`). |
| API `EMS_SpeakersController`: commented-out duplicate `GetExistingSpeakers` | Dead comment. |
| API `EMS_CheckListController.GetCheckListDetails`: `ViewBag.NoofVolunteersRequired = ds.Tables[3]...` | `ViewBag` is meaningless in a JSON API; line throws (caught) when fewer than 4 tables are returned. Dead statement. |

Duplicated between MVC and API (MVC copy is a stub): speakers list, payment list, checklist list, contact list, donation list, organization list. The API is the only real implementation for all of them. File upload exists only in MVC (no API upload endpoint); Zoom create/list/delete exists in both (MVC legacy + API).

Files outside both parts that part B depends on and that were not assigned: API `EMS_ParticipantAuthentication.cs`, `EMS_ParticipantsController.cs`, `EMS_ParticipatePaymentController.cs`, `EMS_SendInvitationsController.cs` (probably part A, please confirm).

---

## 2. Features

Common for every API action below unless stated: class attribute `[Authorize(AuthenticationSchemes = JwtBearer)]`, `[EnableCors("AllowOrigin")]` (policy allows any origin), no role check anywhere, `OrgId`/`EventId`/`UserId` come from the client, all exceptions are swallowed (`ErrorLog().WriteLog`) and the call returns an empty/false value. Verbs are as declared (almost everything is GET even for save/delete).

### 2.1 Speakers

**MVC** (`SpeakersController`, `[Area("EMS")]`)

| Action | Route | Verb | View | Notes |
|---|---|---|---|---|
| `Speakers()` | `/speakers` | GET (any) | `Speakers/Speakers.cshtml` | main page |
| `AddSpeaker()` | `/add-speaker` | GET | `Speakers/AddSpeaker.cshtml` | static mock, orphan |
| `GetSpeakers(filter)` | no `[Route]`, conv. `/EMS/Speakers/GetSpeakers` | any | none | returns 5 hard-coded names, stub |
| `UploadFiles(FileName)` | conv. `/EMS/Speakers/UploadFiles` | POST (multipart) | JSON | saves first/last file of `Request.Form.Files` via `SaveUniqueFile`, returns the stored file name |
| `SaveUniqueFile(IFormFile)` | conv. public action | any | JSON-less string | helper left `public`, so also reachable as an action |

Upload behaviour: stored name = `<original name without extension>_<DateTime.Now.ToString() with "/"->"_" and ":" removed><ext>`; folder `<ApplicationFilePath:StaticFilePath>\Attachment\EcoSystem\EMSSpeakers\` (created if missing). No server-side extension, size, content-type or dimension check. Errors are logged and an empty name is returned (UI treats it as success and saves with an empty logo).

**Page `Speakers.cshtml`** (page title "Speakers"; includes `_EventInfo`, `_NoRecords`; scripts `speakers-validation.js`, `speakers.js`, `CommonFunction.js`, select2)
- Layout: card grid `#speakeridlst` (4 per row on large screens): per card edit pencil, delete trash (SweetAlert confirm with `DeleteMessage`), image, `FirstName LastName`, `JobTitle`, email, profile text. If no data: `_NoRecords` shown.
- Header button "Add" opens the right-side modal `#mdAddSpeakers` (title "Add Speaker" / "Edit Speaker").
- Modal fields (form `#speaker-val-form`; required = `*`):

| Label | id | Type | Required | Length / pattern | Notes |
|---|---|---|---|---|---|
| User Type | `rbUserType` (value 1 New) / `rb1UserType` (value 2 Existing, default checked) | radio | no | | switches between the two modes; changing it runs `ClearValues()` |
| Existing Users | `ddlExistingSpeakers` | select2 | yes (Existing mode) | | source: API `get-existing-speakers?OrgId=` (option text = `Name`, value = `UserID`) |
| First Name | `txtfirstname` | text | yes | max 50; `AllowCharectersOnly` on keydown | New mode only |
| Last Name | `txtlastname` | text | yes | max 50; letters only | |
| Email | `txtemail` | email | yes | max 50; custom regex `^\w+([-+.']\w+)*@\w+([-.]\w+)*\.\w+([-.]\w+)*$` | |
| Job Title | `txtjobtitle` | text | no | max 250 | |
| Profile | `txtprofile` | textarea | no | max 500 (char counter) | |
| Organization | `organization` | text | no | none | present in form but **not sent** (script sends `Organization: ''`) |
| Speaker Logo/Image | `fuplOrganizerLogo` | file | no | accept `.jpg .jpeg .gif .png`; JS checks the extension list, file-name length <= 100; note text "Max file size 2MB, max 200x200px" is **not enforced** for speakers | preview `#previewOrganizerLogo`, remove link `RemoveImage()` |
| hidden | `hdnprofileImage`, `hdnspeakerid` (0), `hdnfilepath`, `hdnfilepathsis` | | | | file base URLs from `AppSettings.DocBaseURL` + `\Attachment\EcoSystem\EMSSpeakers\` and `\Attachment\UserImages\` |

- Buttons: Save (`Uploadfile()`) and Cancel. **The Save button container has class `newspeaker`, which is hidden in "Existing" mode and "Existing" is the default**, so an existing user can only be added if the user first switches to "New"... and in New mode the existing-user dropdown is hidden. In effect the "existing user as speaker" branch of the API cannot be saved from this page (defect).
- Client logic: `Uploadfile()` validates the form, uploads the picture to `/EMS/Speakers/UploadFiles` (POST multipart), writes the returned name to `hdnprofileImage`, then `SpeakerSave()` sends `GET save-speakers?Speakers=<json>` with `UserId` (select value or 0), `SpeakerId`, names, `JobTitle`, `SpeakerLogo`, `Profile`, `Organization:''`, `Email`, `WebSite:''`, `SocialLink:''`, `OrgId` (`hdnOrgId`), `EventId` (`hdnEventId`).
- Result handling: `"1"` -> toast "already exists" (`ExistsMessage`), `"True"` -> `SaveSuccessMessage`, modal closes and list reloads, else `SaveFailedMessage`. Edit loads `get-speakers-by-id`. Delete confirms then `delete-speakers`.
- Display rule: if `IsOptioncUser == 1` the picture is `DocBaseURL\Attachment\UserImages\<OrgId>` (sic, uses `OrgId` as file name; probably a bug), else `...EMSSpeakers\<SpeakerLogo>`. File existence is tested by `doesFileExist(url)` (a synchronous HEAD/GET from the browser).
- Page disabled (CSS class `isDisabled`) when event status = 3.
- Events: toasts titled "Speakers".

**API** (`EMS_SpeakersController`) - repository `EMS_SpeakersRepository`

| Action | Route (`EMS_Routings`) | Verb | Auth | Params | Procedure (ActionId) | Result |
|---|---|---|---|---|---|---|
| `GetSpeakersDetails(EventId)` | `get-speakers-details` | GET | **AllowAnonymous** | `EventId` | `[EMS].[SpeakersDetails]` (1) | DataTable JSON string; columns used: `SpeakerId, FirstName, LastName, JobTitle, Email, Profile, SpeakerLogo, IsOptioncUser, OrgId` (inferred) |
| `GetSpeakersById(SpeakerId)` | `get-speakers-by-id` | GET | JWT | `SpeakerId` | same (5) | one row |
| `GetExistingSpeakers(OrgId)` | `get-existing-speakers` | GET | JWT | `OrganizationId` | `[EMS].[GetExistingSpeakers]` | `UserID, Name` |
| `SaveSpeakers(Speakers json)` | `save-speakers` | GET (data in query string) | JWT | if `UserID>0`: `UserId, OrgId, EventId, WebSite, SocialLink, Organization, Profile`; else `SpeakerId, FirstName, LastName, JobTitle, Profile, Email, Organization, SpeakerLogo, WebSite, SocialLink, OrgId, EventId` (ActionId 2) | `[EMS].[SpeakersDetails]` (2, with `@ReturnValue`) | returns "1" if proc returned 1 (exists) else `"True"/"False"` |
| `DeleteSpeakers(SpeakerId)` | `delete-speakers` | GET | JWT | `SpeakerId` | same (3) | bool |

Business rules visible in code: duplicate detection is inside the procedure (return value 1). Two kinds of speaker: free-text speaker (stored with logo) and "existing user" (OptionC user linked by `UserID`, whose image comes from the user-images folder). Tables touched: inferred a speakers table in schema `EMS` plus the shared OptionC user table (for `GetExistingSpeakers` and `IsOptioncUser`).

**Cross-use**: Event dashboard `Index.cshtml` reads speaker names/emails/logos from the dashboard dataset (see 2.12).

### 2.2 Sponsors

**MVC**: `Sponsors()` `/sponsor-list` -> `Sponsors/Sponsors.cshtml`; `AddSponsor()` `/add-sponsor` -> mock; `UploadFiles` (conv. `/EMS/Sponsors/UploadFiles`, POST) and public helper `SaveUniqueFile`: same logic as speakers, folder `...\Attachment\EcoSystem\EMSSponsors\`.

**Page `Sponsors.cshtml`** ("Sponsors"; scripts `speakers-validation.js` (shared rule file), `sponsor.js`, `slick-slider.js`, `CommonFunction.js`)
- Grid of logo cards (3-4 per row, `#sponsorslst`) with edit/delete; sponsors without logo show an icon "Sponsor". Add button opens modal `#mdAddSponsors` (form id `speaker-val-form`, same id as the speaker form).
- Fields:

| Label | id | Type | Required | Length / rule | Notes |
|---|---|---|---|---|---|
| Sponsor Name | `txtsponsername` | text | yes | max 100; letters only keydown | |
| Type of Sponsorship | `ddltypeofsponser` | select | yes | static: 1 Title Sponsor, 2 Associate Sponsor | |
| Type of Donation | `ddltypeofdonation` | select | yes | static: 1 Amount, 2 In Kind Gifts | toggles blocks |
| Donation Amount | `txtDonationAmount` | text currency | yes when type 1 | max 10; `data-type=currency` formatter (adds thousands separators, ".00" on blur) | block `#cost` |
| Item Name | `txtItemName` | text | yes when type 2 | max 150; letters only | block `#dvItem` |
| Item Count | `txtItemCount` | text | yes when type 2 | max 8; numbers only, thousands separator inserted on keyup | |
| Sponsor Logo/Image | `fuplSponsorLogo` | file | no | extension list jpg/jpeg/gif/png; name <= 100; **size <= 2,000,000 bytes (client)** | note text "max 500x500px" not enforced |
| hidden | `hdnsponsorsimage`, `hdnsponsorsid`, `hdnfilepath` | | | | |

- Client logic: `Uploadfile()` -> optional upload to `/EMS/Sponsors/UploadFiles` -> `SponsorSave()` sends `GET save-sponsors?Sponsors=<json>` with `SponsorsId, SonsorName (sic), SponsorLogo, TypeofSponsor, TypeOfDonation, DonationAmount (0 if not type 1), ItemName ('' if not type 2), ItemCount (0 if not type 2), OrgId, EventId`. Any truthy result closes the modal (including the string "False") and shows success (defect: success toast even when the save fails). The modal is also hidden unconditionally after sending, before the response.
- Edit loads `get-sponsors-by-id` (reads `SponsorID`, `SponsorName`, ...). Delete `delete-sponsors`. Disabled when status = 3.
- Business rule: a sponsor is either money (`TypeofDonation=1`) or in-kind (2). In-kind sponsors feed the In-Kind gifts list (`SponsorsId` column in `DonationInKindItems`, see 2.6), inferred.

**API** (`EMS_SponsorsController`, repository `EMS_SponsorsRepository`, procedure `[EMS].[SponsorsDetails]`)

| Action | Route | Verb | Auth | Params | ActionId | Result |
|---|---|---|---|---|---|---|
| `GetSponsorsDetails(EventId)` | `get-sponsors-details` | GET | **AllowAnonymous** | `EventId` | 1 | list |
| `GetSponsorsById(SponsorsId)` | `get-sponsors-by-id` | GET | JWT | `SponsorsId` | 5 | row |
| `SaveSponsors(Sponsors json)` | `save-sponsors` | GET | JWT | `SponsorsId, SonsorName, TypeofSponsor, TypeofDonation, DonationAmount (decimal), ItemName, ItemCount (commas stripped, Int32), SponsorLogo, OrgId, EventId` | 2 (no `@ReturnValue`) | `result.Success` bool (no duplicate check) |
| `DeleteSponsors(SponsorsId)` | `delete-sponsors` | GET | JWT | `SponsorsId` | 3 | bool |

Model `EMS_Sponsors`: `ItemCount` is a string; `TypeofSponsor` is a string while passed as Int.

### 2.3 Budget and payments (expenses)

**MVC** (`BudgetController`): `AddBudget` `/add-budget` (page), `ViewBudgets` `/view-budgets` (page), `AddPayment` `/add-payment` (mock), `PaymentDetails` `/payment-details` (mock), `GetPaymentDetails` (stub with `$50..$300`), `UploadFiles` (POST) + public `SaveUniqueFile` (folder `...\Attachment\EcoSystem\EMSPaymentAttachment\`, same unvalidated logic).

**Page `ViewBudgets.cshtml`** ("Budget")
- Four summary cards: BUDGET (sum of `EstimatedAmount`), FUND RAISED (`result[0].Income`, first row only), FUND ALLOTTED (sum `FundAllotted`), EXPENSES (sum `PaidAmount`), formatted with `Intl` currency formatter.
- Toast UI Grid `#divtablebudget`, 25 per page, client-side sort and text filter on each column. Columns: checkbox (multi delete), Action (edit link `add-budget?BudgetId=<id>`, delete icon), Budget Name, Budget Amount (`EstimatedAmount`), Allotted Amount (`FundAllotted`), Balance Amount (`BalanceAmount`), Expenses (`PaidAmount`), No of Payments (`NoofPayment`), Allotted Status (Completed when `EstimatedAmount == PaidAmount`, else "Inprogress"). Note: the older table code shows "Completed" in both branches.
- Buttons: Add (goes to `add-budget`), multi-select Delete (visible when at least one row is ticked; sends comma separated ids), per-row delete with confirm "Are you sure to delete?".
- API calls: `get-budget-details?EventId&OrgId` (twice, once for cards, once for grid) and `delete-budget?BudgetId=<id or csv>`.
- Disabled when status = 3.

**Page `AddBudget.cshtml`** (header text "Add Budget" / "Edit Budget", `BudgetId` read from `window.location.search.split('=')[1]`)
- Budget Details form `#jquery-val-form` (rules in `budget-validation.js`: required `budgetname`, `Category`, `budgetestimated`, `txtfundallotted`):

| Label | id | Type | Required | Length / pattern | Notes |
|---|---|---|---|---|---|
| Budget Name | `budgetname` | text | yes | max 100 | |
| Event Type (sic) | `Category` | select2 | yes | | source: API `get-category-details` (`CategoryId`, `CategoryName`), i.e. the Support Data "Category" list which the menu calls "Event Type" |
| Estimated Cost | `budgetestimated` | text currency | yes | max 10 (a second, older declaration with pattern `^\$\d{1,3}(,\d{3})*(\.\d+)?$` also exists in the markup, duplicated id) | `formatCurrency` keyup/blur |
| Fund Allotted | `txtfundallotted` | text currency | yes | max 10 (duplicate older declaration) | label `#balance` shows "Balance: $x" |
| Notes | `basicTextarea` | textarea | no | max 500 | |
| hidden | `budgetid` (0) | | | | |

- Save (`BudgetSave()`): `GET save-budget?Budget=<json>` with `BudgetId, EventId, BudgetName, CategoryId, EstimatedAmount, FundAllotted, Notes, BalanceAmount (text after "$" of the balance label), OrgId`. Amount strings still contain thousands commas (relies on Newtonsoft parsing "1,234.00" into decimal; not verified). Result: integer > 0 means new id (page URL is rewritten with `pushState` to `add-budget?BudgetId=<id>` and the Add payment button is enabled), "True" = updated, else failure toast. Toasts titled "Budget".
- Expense Details section (visible always): button Add (disabled with tooltip when the balance is 0: "There is no fund allotment or balance amount you can not make payment") opens modal `#mdAddPayment` (form `#jquery-val-formpayment`):

| Label | id | Type | Required | Notes |
|---|---|---|---|---|
| Budget | `budgetpayment` | select2 (also a hidden input with same id) | yes | source `get-budget` (all budgets: `BudgetId`, `BudgetName`) |
| Payment for | `txtName` | text | yes | max 150 |
| Cost | `txtEstimateAmount` | text currency | yes | pattern `^\$\d{1,3}(,\d{3})*(\.\d+)?$` declared, currency formatter |
| Payment Status | `sizeWeight` Pending (default) / `sizeDimensions` Paid | radio | no | "Paid" reveals date and attachment |
| Payment Date | `paymentdate` | pickadate, `class futuredate`, `min: true` (today onward!) | yes (when Paid) | a date in the past cannot be picked although it records a payment already made (rule oddity) |
| Payment Attachment | `paymentattachment` | file | no | client limit 2,388,608 bytes and name <= 100; any file type allowed; visible text "No file chosen" |
| hidden | `paymentid` (0), `hdnattachmentname`, `hdnfilepath` | | | |

- `Uploadfile()` posts the attachment to `/EMS/Budget/UploadFiles`, then `PaymentSave()` sends `GET save-payment?Payment=<json>`: `PaymentId, BudgetId, PaymentName, PaidAmount, PaymentDate ("" if Pending), PaymentStatus (0 Pending / 1 Paid), PaymentAttachment ("" if Pending)`.
- Response parsing: `"<ReturnValue>,<Success>"`; `-1,True` = payment exceeds the remaining balance (toast "Balance" message, warning); otherwise success and the balance label, button state and payment grid are refreshed.
- Payment grid `#divtablepayment` (Toast UI, 25/page): Action (edit / delete), Payments (`PaymentName`), Payment Status, Date, Amount (`PaidAmount`), Attachment (download link `FilePath + name` or "No Attachments"). Delete adds the cost back to the displayed balance client-side (calculation `parseInt(balance) + amount` uses `parseInt`, dropping cents) and refreshes.
- Business rules: Balance = Fund Allotted minus sum of paid payments (computed in the procedure, inferred). A payment cannot exceed the balance (server returns -1). Payment attachment saved to the shared static file folder.

**API** (`EMS_BudgetController`, `EMS_BudgetRepository`)

| Action | Route | Verb | Procedure (ActionId) | Params | Result |
|---|---|---|---|---|---|
| `GetBudgetDetails(EventId, OrgId)` | `get-budget-details` | GET | `[EMS].[BudgetDetails]` (1) | `EventId, OrgId` | rows: `BudgetId, BudgetName, EstimatedAmount, FundAllotted, BalanceAmount, PaidAmount, NoofPayment, Income` (inferred) |
| `GetBudgetDetailById(BudgetId)` | `get-budget-detail-by-id` | GET | same (5) | `BudgetId` | row |
| `SaveBudget(Budget json)` | `save-budget` | GET | same (2, `@ReturnValue`) | see above | returns ReturnValue if not "0" (new id), else `Success` |
| `GetBudget()` | `get-budget` | GET | same (4 GetSupportData) | none | budget dropdown list (no event or org filter, so it returns **all** budgets) |
| `DeleteBudget(BudgetId string)` | `delete-budget` | GET | same (3) | `BudgetIds` (csv, trailing comma trimmed) | bool |
| `SavePayment(Payment json)` | `save-payment` | GET | `[EMS].[SavePayementDetails]` (2, `@ReturnValue`) | `PaymentId, BudgetId, PaymentName, PaidAmount, PaymentDate, PaymentStatus (bit), PaymentAttachment` | `"<ReturnValue>,<Success>"` |
| `GetPaymentDetails(BudgetId)` | `get-payment-details` | GET | same (1) | `BudgetId` | rows |
| `GetPaymentDetailsById(PaymentId)` | `get-payment-details-by-id` | GET | same (5) | `PaymentId` | row |
| `DeletePayment(PaymentId)` | `delete-payment` | GET | same (3) | `PaymentId` | bool |

Notes: procedure name has a typo (`SavePayementDetails`). No event or org check on payment actions (any budget id can be read/changed by any authenticated user). `EMS_Payment.PaymentStatus` is a string deserialised from the number the client sends.

### 2.4 Checklist (task list)

**MVC** (`ChecklistController`): `Checklist(int eventId)` `/view-checklist` -> `Checklist/Checklist.cshtml`: sets `ViewBag.DashboarEventId` and, when `eventId > 0`, **overwrites session `EventId` with the query value** (any id accepted); `AddChecklist()` `/add-checklist` (mock); `GetCheckList(filter)` stub with 7 sample tasks.

**Page `Checklist.cshtml`** (to-do style page; scripts `checklist.js`, `ems.pages.js`, dragula, quill, `app-todo.js`)
- Header "Checklist (completed/total)" (`statusIdCount` from first row). Buttons: Add (opens right panel via `.add-task-btn`), "Save Sort Order" (`#btnSortOrder`, enabled only when at least one pending task exists), quick-add text box "Add a Task" (`#txtAddTask`, saves on change), search box `#todo-search` (client filter in the theme script).
- Two lists: pending (`#todo-task-list-drag`, drag and drop through dragula, handle icon) and "completed" (`#todo-task-list-drag1`). Per task: checkbox (mark completed / not completed), title, category badge, volunteers-required badge, up to two assigned volunteer avatars (image from `DocBaseURL\Attachment\EcoSystem\DonorProfile\<image>` or initials) and a "+n" dropdown listing all volunteers when 3 or more, priority star (important on/off), edit pencil, delete trash (confirm).
- Right panel "New Task" / "Edit Task" (form `#Checklist-val-form`):

| Label | id | Type | Required | Length / rule | Notes |
|---|---|---|---|---|---|
| Task Name | `tasktitle` | textarea | yes | max 200 | |
| Due Date | `duedate` | pickadate | no | min today, max = event end date (loaded via API `get-event-by-id`, part A) | |
| Task Category | `ddlTaskCategory` | select2 | no (0 if empty) | | source: dataset table 1 of `get-check-list-details` (`taskId`, `taskName`) = Support Data "Task Category" |
| Volunteers Required | `txtVolunteersCount` | text | no | max 5, numbers only, default 0 | hidden by script when `noofVolunteersRequired == 0` of dataset table 3 (the script tests `table3.count`, which does not exist on an array, so the hide never triggers) |
| Status | `sizeWeight` Pending (default) / `sizeDimensions` Completed | radio | no | | |
| Assigned To | `ddlUsers` | **not present in the markup** | | | script reads `$('#ddlUsers').val()` (undefined -> 0/''), so assignment is not implemented in this version (`BindDropdown(data.table2,"#ddlUsers"...)` is commented out); volunteers are assigned from the Volunteer module |
| hidden | `CheckListId`, `isdonation` (0), `hdnChecklistEventId`, `hdnUserId` (session `UserId`), `filepath` | | | | |

  Edit panel also shows "<FirstName> created this task <n> days ago" with creator image or initials.
- A modal "Send Donation Request" (message textarea, Specific/All radio, search, send) exists but has no script behind it: not implemented. The `isdonation` flag is always 0.
- Client save (`CheckListSave(0)` from panel; `CheckListSave(1)` from quick add): `GET save-check-list?CheckList=<json>` with `CheckListId, EventId, TaskDescription, DueDate, AssignedTo, CategoryId, StatusId (0 pending / 1 completed), IsDonationRequest, OrgId, VolunteersCount, CreatedBy, UpdatedBy` (both = session `UserId` from a hidden field). The quick-add path sends `DueDate = new Date()` when empty and `StatusId` of the radio, all `async:false`.
- Result codes (`result.ReturnValue`): `-1` saved, `-99` task already exists, positive N = "The number is insufficient to meet your requirements. There are only N volunteers available." (warning), other (0) = "There are no volunteers available to meet your requirements." Messages are hard-coded in the script ("Saved Successfully.", "Task exist already .", "Unable to Save.").
- Sort order: `SaveStatusOrder()` collects `data-smi` ids of pending items in DOM order and sends `GET save-sort-order?DisplayOrder=<csv>&EventId=`.
- Disabled elements when status = 3: Add, sort, checkboxes, star, edit, delete, quick add.
- Business rules: volunteer availability check is inside the save procedure (counts volunteers who can be assigned to the event; coupling to the Volunteer module). Priority (important) and completion are toggled by dedicated actions. Display order is persisted per event.

**API** (`EMS_CheckListController`, `EMS_CheckListRepository`, procedure `[EMS].[CheckListDetails]` except sort)

| Action | Route | Verb | Params | ActionId | Result |
|---|---|---|---|---|---|
| `GetCheckListDetails(eventId=0)` | `get-check-list-details` | GET | `EventId` | 1 | **DataSet** (JSON of the DataSet, camelCase): table = tasks (`checkListId, taskDescription, statusId, priority, categoryName, volunteersCount, statusIdCount, ...`), table1 = task categories (`taskId, taskName`), table2 = volunteers per task (`activityId, image, volunteer (initials), volunteerFullName`), table3 = `noofVolunteersRequired` (inferred) |
| `GetCheckListById(CheckListId)` | `get-check-list-by-id` | GET | `CheckListId` | 5 | row: `CheckListId, TaskDescription, DueDate, AssignedTo, CategoryId, StatusId, VolunteersCount, FirstName, CreatedDaysCount, CreatedUserImage, CreatedBy` |
| `SaveCheckList(CheckList json)` | `save-check-list` | GET | `CheckListId, EventId, TaskDescription, DueDate, AssignedTo, CategoryId, StatusId, IsDonationRequest, OrgId, VolunteersCount, CreatedBy, UpdatedBy` | 2 (`@ReturnValue`) | returns `ReturnValue` (-1/-99/N/0) |
| `DeleteCheckList(CheckListId)` | `delete-check-list` | GET | `CheckListId` | 3 | bool |
| `SetPriorityCheckList(CheckListId, Priority)` | `set-priority-check-list` | GET | `CheckListId, Priority` | 6 | bool |
| `SetasCompleted(CheckListId, isCompleted=false)` | `setas-completed` | GET | `CheckListId` | 7 if true else 8 | bool |
| `SaveSortOrders(DisplayOrder, EventId)` | `save-sort-order` | GET | `EventId, DisplayOrder` (strings) | none | `[EMS].[SaveSortOrder]`, bool |

Dashboard counterpart (in `EMS_DashboardController`): `GetChecklistByFilter(eventId, filter=0, sort=0)` route `get-checklist-by-filter`, procedure `[EMS].[GetDashboardEventsData]` with ActionId 2, params `EventId, FilterCheckList, SortCheckList`, returns a DataSet (table = tasks, table1 = volunteers). Used by `dashboard.js` (`FilterCheckList`, `SortCheckList`, `SetasCompleted`), whose widget is bound only in `CalendarEvents.cshtml` and the old dashboard. Defects in that script: the "View details" link is built as `/view-checklist?eventId=<statusId>` (wrong field), avatar images use a fixed template avatar, `CategoryName` casing mismatch (`response.table[i].CategoryName` vs `categoryName`), a leftover `debugger;`.

### 2.5 Contact Directory

**MVC** (`ContactDirectoryController`): `ContactDirectory()` `/contact-directory`; `AddContactDirectory(int contactId)` `/add-contact-directory` (sets `ViewBag.ContactId`); `GetContactDirectory(filter)` stub (dummy people). Unused private field `_appSettings` (never assigned).

**Page `ContactDirectory.cshtml`**
- Overall search box `txtOverallsearch` (on keyup/change calls `GetGridData(value)`; paste handler), Add button, Toast UI grid `#jsContactDirectoryListGrid` (25/page, sortable, text filters): Action (favourite star toggle, edit link `/add-contact-directory?contactId=<id>`, delete), Name, Phone Number (`MobileNo`), Job Title, Email, Company, Event Type (shown column = `CategoryName`). A second table-style variant with headers Action, Name, Mobile No, Email, Job Title, Company, Category Name exists in the markup and in `ContactDirectory.js` (`GetContactDirectory`), not the active path.
- The grid merges two sources: contact rows (`Table`) and **volunteer users** (`Table2`/volunteer rows with `UserId`, no edit/delete), each with a favourite star: contacts use `set-priority-contact-list`, volunteers use `set-priority-volunteer-contact-list`. So the page depends on the Volunteer data returned by the procedure.
- `GetGridData(Search)` contains the typo `if (Search = '')`, so it assigns instead of comparing; with the following `$('#txtOverallsearch').val('')` the typed search value is cleared before it is read (`search: $('#txtOverallsearch').val()`) - search term is effectively always empty when sent (defect, low confidence that it is exactly this order at runtime).
- Disabled when status = 3.

**Page `AddContactDirectory.cshtml`** (heading "Add/Edit Contact Directory", form `#contact-form`, rules in `contactdirectory-validation.js`)

| Label | id | Type | Required | Length / pattern |
|---|---|---|---|---|
| First Name | `txtFirstName` | text | yes | max 50, letters only |
| Last Name | `txtLastName` | text | no | max 50, letters only |
| Event Type (sic) | `ddlCategory` | select2 | yes | source `get-category-details-contact` (`CategoryId`, `CategoryName`) |
| Company / Individual Name | `txtCompanyName` | text | yes (HTML `required`) | max 50 |
| Job Title | `JobTitle` | text | yes (HTML `required`) | max 50 |
| Email | `txtEmail` | email | yes | max 50, HTML pattern `[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,4}$` and custom regex; value trimmed |
| Phone Number | `txtMobileNo` | text with phone mask | yes | max 14, min length 14 ("Please enter minimum 10 digits.") |
| Notes | `txtNotes` | textarea | no | max 500 (set by script) |
| hidden | `hdnContactId` (from `ViewBag.ContactId`), `hdnOrgId` | | | |

- Save (`SaveContactDirectoryDetails()`): **`POST save-contact-directory`**, form-encoded field `ContactDirectory=<json>` with `ContactId, FirstName, LastName, Company, Category, JobTitle, Email, Notes, MobileNo, OrgId`. Result "1" = "Already Exists." warning, truthy = "Saved Successfully." then redirect to `contact-directory` after 1.3 s, else "Unable to Save.". `CreatedBy`/`UpdatedBy` are not sent by the page (null).
- Edit mode: `get-directory-details?<id>` with `contactId` fills the form from `Table[0]` and the category list from `Table1`.
- Delete: **`DELETE delete-contact?contactId=`**. Favourite: **`PUT set-priority-*`** (jQuery sends data as body; verbs are the only non-GET calls in this feature set).

**API** (`EMS_ContactDirectoryController`, repository class `EMS_ContactDirectorys`)

| Action | Route | Verb | Procedure | ActionId | Params |
|---|---|---|---|---|---|
| `GetContactDirectoryDetails(contactId, search, OrgId)` | `get-directory-details` | GET | `[EMS].[ContactDirectoryDetails]` (DataSet) | 5 if `contactId>0` else 1 | `ContactId, Search, OrgId` -> tables: 0 contacts, 1 categories (edit mode), 2 volunteers |
| `SaveContactDirectoryDetails(ContactDirectory)` | `save-contact-directory` | POST | same | 2 (`@ReturnValue`) | `ContactId, FirstName, LastName, Company, JobTitle, Email, Notes, MobileNo, UpdatedBy, CreatedBy, Category, OrgId` |
| `GetCategoryDetails()` | `get-category-details-contact` | GET | `[EMS].[SaveCategory]` | 1 | none (shares the Support Data Category procedure) |
| `DeleteContact(contactId)` | `delete-contact` | DELETE | `[EMS].[ContactDirectoryDetails]` through the **save** repository method | 3 | `ContactId` |
| `SetPriorityContactList(ContactId, Priority)` | `set-priority-contact-list` | PUT | same | 6 | `ContactId, Priority` |
| `SetPriorityVolunteerContactList(UserId, Priority)` | `set-priority-volunteer-contact-list` | PUT | same | 6 | `UserId, Priority` (the volunteer flavour of action 6 is distinguished by the parameter) |

`GetContactDirectoryDetails` return code of the JSON branch: the serialisation line is filtered here, the page expects `{Table, Table1, Table2}` as a JSON string (`jQuery.parseJSON`). Duplicate detection (return 1) is inside the procedure.

### 2.6 Event donations and In-Kind gifts

**MVC** (`DonationController`): `AddDonation` `/add-donation` (mock), `ViewDonation` `/view-donation`, `ViewInKindItem` `/view-inkind-item` (defective copy), `AddInKindItem` `/add-inkind-item`, `GetDonation(filter)` stub (cash/check/card sample rows).

**Page `ViewDonation.cshtml`** (title "Donations", form `#frmAddDonation`, rules in `donation-validation.js`: required `nametextarea` (txtName), `amount`, `paymentdate`)
- Toast UI grid `#divtabledonation` (25 per page, sort, filters): Name (`name`), Date (`donationDate`, date filter), "Credit/Check/Cash" (`donationType`), Amount (`amount`, money format). The Action column (edit/delete) is commented out in the grid, so edit and delete are only reachable through scripts that are not wired to the grid (functions `EditDonation`, `DeleteDonation` exist). In `ViewInKindItem.cshtml` the older jsGrid version shows edit/delete buttons.
- Add button opens modal "Add an Income/Donation":

| Label | id | Type | Required | Notes |
|---|---|---|---|---|
| Name | `txtName` | text | yes | max 50 |
| Amount | `txtAmount` | text | yes | max 10, `AllowNumbersOnly` (digits only: no cents) |
| Payment Status | `rbtnCreditCard` (1), `rbtnCheck` (2, label "Cheque"), `rbtnCash` (3) | radio | no | default Credit Card (a second group of radios with other ids is left in the markup) |
| Payment Date | `txtPaymentDate` | pickadate | yes | |
| hidden | `hdnDonationId`, **`hdnEventId` value="1", `hdnOrgId` value="8931"** | | | |

  The page ids `hdnEventId` / `hdnOrgId` are declared twice (session-driven ones from `_ViewStart` and these hard-coded test values). `$('#hdnEventId')` returns the first element in the DOM, which is the session one only if `_ViewStart` output precedes the view; this was not proven at runtime.
- Save: `GET save-ems-donation?donation=<json>` with `DonationId, EventId, Name, PaymentDate, Amount, Type (radio value), OrgId`. **The model property is `DonationType` (string) but the script posts `Type`**, so `EMS_Donation.DonationType` deserialises as null and `Type` is passed as null to the procedure (defect; the procedure may then ignore or store null). The API returns `result.Success`, never the procedure's return value, and the page tests `result == "True"`.
- Edit fills from `get-ems-donation-details` (`donationId, name, amount, type, paymentDate`; date reformatted `MM/dd/yyyy`).
- Donation list API result mapping (`EMS_Donation`): `EventId, Name, DonationDate (MM/dd/yyyy), DonationType, Amount`.

**Page `AddInKindItem.cshtml`** (title "In Kind Gifts", form `#frmAddDonationItem`, rules: required `txtInkindItem`, `txtTotalQuantity`)
- Grid `#divtableinkind` (all rows, `perPage` commented out): columns Action (edit pencil, delete, activate / deactivate toggle, view donor details eye), In kind Gifts (`itemName`), Required Quantity (`quantity`; shows "-" when 0), Received Quantity (`recivedQuantity`), hidden `sponsorsId`, `isActive`. Rows that came from a sponsor (`sponsorsId > 0`) presumably hide edit/delete (not verified).
- Add modal: "In Kind Gifts" (`txtInkindItem`, text, required, max 50), "Required Quantity" (`txtTotalQuantity`, required, max 5, numbers only via `numbersonly`).
- "View In Kind Gifts" modal lists who gave what: grid columns Name (`donatedDonorName`), Role (`roleName`), Inkind Quantity (`inkindQuantity`), Donated Date (`donationDate`), source API `get-donation-inkinddetails-byid` (ActionId 6). These come from the Donor module (donor commitments), so In-Kind totals depend on Donor tables.
- Activate/deactivate: confirm text "Are you sure to deactivate / activate this In Kind Gift?", API `deactivate-donation-inkind-detailsById?ItemID&Type` (Type 1 deactivate, 0 activate).

**API** (`EMS_DonationsController`, `EMS_DonationsRepository`)

| Action | Route | Verb | Procedure | ActionId | Params | Result |
|---|---|---|---|---|---|---|
| `GetDonationDetails(orgId, eventId)` | `get-ems-donation` | GET | `[EMS].[DonationsDetails]` | 1 | `OrgId, EventId` | list of `{EventId, Name, DonationDate, DonationType, Amount}` |
| `GetDonationDetailById(DonationId)` | `get-ems-donation-details` | GET | same | 5 | `DonationId` | DataTable (camelCase) |
| `SaveDonation(donation json)` | `save-ems-donation` | GET | same (`@ReturnValue`) | 2 | `DonationId, EventId, Name, PaymentDate, Type, Amount, OrgId` (note: parameter `PaymentDate` receives the donation date, `Type` receives `DonationType`) | `result.Success` |
| `DeleteDonation(DonationId)` | `delete-ems-donation` | GET | same | 3 | `DonationId` | bool |
| `GetDonationInKindItems(EventId)` | `get-event-donation-inkind-items` | GET | `[EMS].[DonationInKindItems]` | 1 | `EventId` | `{ItemID, ItemName, Quantity ("-" if 0), RecivedQuantity, SponsorsId, IsActive}` |
| `GetDonationItemById(ItemID)` | `get-donation-item-by-id` | GET | same | 5 | `ItemID` | DataTable |
| `SaveDonationItem(donation json)` | `save-donation-item` | GET | same (`@ReturnValue`) | 2 | `ItemID, ItemName, Quantity, EventId` | "1" (exists) or bool |
| `GetDonationInkindDetailsById(ItemID)` | `get-donation-inkinddetails-byid` | GET | same | 6 (literal) | `ItemID` | `{DonatedDonorName, RoleName, DonationDate, InkindQuantity, InkindItemId}` |
| `DeleteDonationItem(ItemID)` | `delete-donation-item` | GET | same | 3 | `ItemID` | bool |
| `DeactivateDonationInkindDetailsById(ItemID, Type)` | `deactivate-donation-inkind-detailsById` | GET | same | 7 (literal) | `ItemID, Type` | bool |

Related setting: `EventSettings` flags `Donation`, `InKind` (and `IsFundRaisingEvent`) control the menu entries (see 2.12). Event donations are manual offline entries (name, amount, mode, date). **There is no payment gateway in part B**; online payments are in part A (`EMS_ParticipatePayment`).

### 2.7 Zoom live streaming

**MVC** (`EMS_ZoomController`, constructor takes `EMS_IZoomRepository1`)

| Action | Route | Behaviour |
|---|---|---|
| `ViewZoomMeeting(Int64 EventId)` | `/view-live-stream` | Loads `[EMS].[ZoomDetails_CRUD]` ActionId 1 (`EMSEventId`) into model `EMS_Zoom`; view `EMS_Zoom/ViewZoomMeeting.cshtml` (grid + modal). |
| `CreateZoom(ZoomId, MeetingTitle, Description, StartDate, StartTime, EndDate, EndTime, Password, EventId)` | `/add-live-stream` (returns `int` 1) | **Legacy**: builds a Zoom JWT (HS256, 300 s) with an API key and secret **hard-coded in this controller (values not copied here)**, `POST https://api.zoom.us/v2/users/me/meetings` via RestSharp (topic, `duration = MeetingDuration.Minutes` (minute component only, bug), `start_time = StartTime` (time only), type 2), then inserts the row (ActionId 2) including `APIKey`/`APISecret`, sets `TempData["zoomsuccessmessage"]`. No try/catch around `JObject.Parse` of the Zoom response. No UI calls it any more. |
| `NewLiveStreaming(ZoomId, Eventname, EventId)` | `/create-live-stream` | Loads row (ActionId 3) into `NewLiveStreaming.cshtml` (legacy volunteer-style page). |
| `DeleteZoom(ZoomId, EventId)` | `/delete-live-stream` | ActionId 4 delete, redirect to `ViewZoomMeeting`. Not used by the current grid. |
| `ZoomIndex()` | `/EMS/EMS_Zoom/ZoomIndex` (no route attr.) | View `ZoomIndex.cshtml`: Zoom Web SDK 1.9.7 join page (see below). |
| `ZoomMeeting()` | `/EMS/EMS_Zoom/ZoomMeeting` | View `ZoomMeeting.cshtml`: loads `source.zoom.us` SDK 1.9.7 scripts and `~/VMS/Zoom/CDN/js/tool.js`, `vconsole.min.js`, `meeting.js` (**files owned by the Volunteer module**). |

**Page `ViewZoomMeeting.cshtml`** ("View Live Streaming"; scripts `ZoomMeeting.js`, time picker, pickadate)
- Toast UI grid `#jsLiveStreamingGrid` (client paging 25, horizontal scroll): Action (edit, delete, **join** with a Zoom icon when `EnableZoom == 1`), Meeting Name, Meeting ID, Join URL, Date Created, Start Date, Start Time, End Date, End Time; hidden columns `APIKey`, `Password`, `APISecret`, `Email`, `UserName`. **Secrets and the meeting password are therefore present in the browser data.** A legacy server-rendered table (columns Action, Meeting Name, Meeting ID, Join URL, Date Created) is also in the page (rows from `Model.GetZoomDetails`, edit link `create-live-stream`, delete link `~/DeleteZoom`).
- Add button -> modal `#mdLiveStreaming` ("Add Live Stream" / "Edit Live Stream", form `#frmCreatZoom`):

| Label | id | Type | Required | Rule |
|---|---|---|---|---|
| Title | `txtMeetingTitle` | text | yes | max 50 |
| Description | `txtDescription` | text | yes (rule key is `txDescription`, field name matches) | max 50 |
| Password | `txtPassword` | password | yes | max 50 (no Zoom complexity rule; Zoom meeting passcode rules apply on their side) |
| Start Date | `txtStartDate` | pickadate | yes | min = event start date (`#hdnEventStartDate`), pre-selects the event start |
| End Date | `txEndDate` | pickadate | yes | max = event end date, min = chosen start date |
| Start Time | `txtStartTime` | bootstrap time picker (5-minute steps) | yes | `ValidateTimeRange()` on change |
| End Time | `txtEndTime` | time picker | yes | end must be after start (inline error) |
| hidden | `hdnZoomId`, `hdnZoomAPIKey`, `hdnZoomAPISecret` (from session `ZoomAPIKey` / `ZoomAPISecret`) | | |

- Save (`SaveLiveStream()`): `GET savezoom-live-stream?liveStream=<json>` with `ZoomId, MeetingName, Password, EventId, StartDate, EndDate, StartTime, EndTime, APIKey, APISecret`. Responses: `statusCode == 201` -> success (modal closes, grid reloads); `statusCode == 0` -> warning "This user doesn't have zoom account"; `!isSuccess` -> error. The Description field is **not sent**, so the API stores `Description` null.
- Join: `ZoomIndex1(this)` redirects to `/zoomindex?meet=&password=&email=&username=&dmn=&arole=&azk=&azs=&dmn1=` where every value is `btoa()` (Base64, not encryption) **including the Zoom API key and secret in the URL**; `dmn` is `<OptionCBaseURL>/zoommeeting` in the view and a hard-coded production host name in `ZoomMeeting.js`. `ZoomIndex.cshtml` decodes them and generates the meeting signature client-side with `ZoomMtg.generateSignature(apiKey, apiSecret, role)`, then navigates to the meeting page with the serialized config. Role is fixed to 1 (host).
- Edit (`GetLiveStreamById` -> `get-zoommeeting-by-id`) fills title, description, password, dates and times and shows the modal.
- Delete: confirm then `delete-zoom-meetings?ZoomId=`.
- Disabled when status = 3. Menu item "Live Streaming" shown only when the event setting `ModeofEvent == 1` (see 2.12).

**API** (`EMS_ZoomController`, `EMS_ZoomRepository`, procedure `[EMS].[ZoomDetails_CRUD]`)

| Action | Route | Verb | Params | ActionId | Result |
|---|---|---|---|---|---|
| `GetZoomMeetings(EventId)` | `get-ems-live-streaming` | GET | `EMSEventId` | 1 | JSON list: `ZoomId, MeetingId, HostId, MeetingName, Description, StartDate, StartTime, EndDate, EndTime, StartUrl, JoinUrl, CreatedDate, APIKey, APISecret, Email, UserName, Password, EventName, IsHostVideo, IsPartincipantsVideo, IsMuteUponEntry, EnableZoom` (inferred from the MVC mapper + grid) |
| `SaveZoomLiveStream(liveStream)` | `savezoom-live-stream` | GET | see above | 2 | `APIResponse {IsSuccess, StatusCode, ErrorMsg}` |
| `DeleteZoomMeetings(ZoomId)` | `delete-zoom-meetings` | GET | `ZoomId` | 4 | bool |
| `GetZoomMeetingById(ZoomId)` | `get-zoommeeting-by-id` | GET | `ZoomId` | 3 | row |

`SaveZoomLiveStream` logic: if `APIKey != null` -> create a JWT (HS256, `Issuer = APIKey`, 300 s, key = `APISecret`), `POST https://api.zoom.us/v2/users/me/meetings` (RestSharp, JSON body `topic`, `duration` = `TotalMinutes` of end time minus start time, `start_time = StartTime` (time-of-day only, no date, no time zone), `type = 2`, `password`). Zoom status 201 -> insert (`MeetingId = data.id`, `HostId`, `StartUrl`, `JoinUrl`, `CreatedDate = now`, `StatusCode`, `Password`, `APIKey`, `APISecret`, `Email`/`UserName = host_email`, dates and times as text) via the procedure. Any other status returns `StatusCode` only. Business notes:
- **Editing never updates the Zoom meeting**: the same path always creates a new Zoom meeting and passes the `ZoomId` to the procedure (whether the procedure updates or inserts was not verifiable).
- **Delete removes only the database row**, the Zoom meeting stays in the Zoom account.
- Meeting date is stored but never sent to Zoom; `start_time` carries only the time string.
- The JWT-with-API-key/secret app type (and Web SDK 1.9.7 signature with key and secret) is the old Zoom model; it needs replacing by OAuth / Server-to-Server OAuth and the Meeting SDK signature signed on the server.
- Zoom credentials per user: stored in the user record (fields `ApiKey`, `ApiSecret` read by `LoginController` into session) and re-stored on **every meeting row**.

### 2.8 Organization Profile

**MVC** (`OrganizationProfileController`): `OrganizationProfile()` `/organization-profile` (view file missing, route broken), `AddOrganizationProfile()` `/add-organization-profile` -> `OrganizationProfile/AddOrganizationProfile.cshtml`, `GetOrganizationProfile(filter)` stub. Menu: the link exists only in the commented horizontal menu in `_LayoutEMSMenu.cshtml` ("Organization Profile" under Settings); the active vertical menu has no entry. The page is therefore reachable only by typing the route.

**Page `AddOrganizationProfile.cshtml`** ("Organization Profile", form `#organization-profile`, script `organization-profile.js`)

| Label | id | Type | Required | Length |
|---|---|---|---|---|
| Organization Name | `orgname` | text | yes | none |
| Industry | `ddlIndustry` | select2 | marked required in markup; first option `0 (Select)` | source dataset table 0 (`IndustryId`, `IndustryName`) |
| Business Type | `ddlBusinessType` | select2 | same | table 1 (`BusinessTypeId`, `BusinessTypeName`) |
| Address Line 1 / 2 | `txtphysicalstreet1/2` | text | no | 100 |
| City | `txtphysicalcity` | text | no | 50 |
| State | `ddlphysicalstate` | select2 | markup `required` | table 2 (`StateId`, `StateName`) |
| Zip Code | `txtphysicalzipcode` | text | no | 10 |
| Country | `ddlPhysicalCountry` | select2 | markup `required` | table 3 (`CountryId`, `CountryName`) |
| Phone (Mobile) | `contact` | text with phone mask | yes | 15 |
| Email | `emailid` | email | yes | none |
| Web Address (URL) | `webaddress` | text | no | none |
| Twitter, Facebook | `twitter`, `facebook` | text | no | none |
| hidden | `orgid` value 0 | | | |

- Behaviour: on load `get-organization-add-data` fills the four dropdowns. **No call loads the existing organization**, and `orgid` is always 0, so every save sends `OrganizationId = 0` (it creates or the procedure resolves the organization from something not passed; the page cannot edit an existing profile). Save: `GET save-organization-profile?OrganizationDetails=<json>` (`OrganizationId, OrganizationName, Industry, BusinessType, AddressLine1/2, City, StateId, ZipCode, CountryId, Phone, Email, WebAddress, Twitter, Facebook`), toast "Saved Successfully.", page reload after 3 s. Note `OrgId` is not passed, so the target organization cannot be determined from the request (the procedure may use the token; not verifiable).

**API** (`EMS_OrganizationProfileController`, procedure `[EMS].[OrganizationProfileDetails]`)
- `GetOrganizationAddData()` route `get-organization-add-data`, GET, ActionId 1, returns DataSet `{Table: industries, Table1: business types, Table2: states, Table3: countries}`.
- `SaveOrganizationProfile(OrganizationDetails)` route `save-organization-profile`, GET, ActionId 2, parameters as above (no `@ReturnValue`), returns `result.Success`.
- Overlaps with the shared organization tables of the Donor/Volunteer systems and the Support Data `State`/`Country` lists (inferred).

### 2.9 Photo Gallery

**MVC** (`PhotoGalleryController`, constructor takes `IEventRepository`)
- `PhotoGallery()` `/view-photo-gallery` -> `PhotoGallery/PhotoGallery.cshtml`; `AddPhotoGallery()` `/add-gallery` -> `AddPhotoGallery.cshtml`.
- `SaveUniqueFile(IFormFile file, int orgid, int eventid)` (async, conv. `/EMS/PhotoGallery/SaveUniqueFile`, POST multipart): the page form posts here with `asp-route-orgid` / `asp-route-eventid` taken from the session (but they are plain route values: **a client can send any org or event id**).
  - Saves the original file as `<StaticFilePath>\Attachment\EcoSystem\EMSPhotoGallery\<orgid>\<eventid>\<file.FileName>` (**client-supplied name, not sanitised and not made unique: overwrites and path traversal are possible**), creates a 150x150 thumbnail with `Image.GetThumbnailImage` into `...\PhotoGalleryThumbnail\<orgid>\<eventid>\<file.FileName>` (`System.Drawing`; `GetReducedImage` returns `null` on any error and the next line `newImage.Save` would throw, caught and logged), then calls procedure `[EMS].[Event_PhotoGallery]` through `IEventRepository.SavePhotoGallery` with `OrgID`, `EventID`, `Name` (file name). Returns the file name as JSON even when the save fails.
  - No file type, size or count limit server-side. Dropzone (JS library) default configuration is used; the dropzone options file does not name this form, so client limits were not found.

**Page `PhotoGallery.cshtml`** ("Photo Gallery"): "Upload" button linking to `add-gallery`; grid of thumbnails (`#all-photogallery-content`) built by `photogallery.js` (`GetPhotoGallery`): each tile shows `FilePath/<OrgId>/<EventId>/<Name>` (the full image, not the thumbnail; the `thumbnailfilepath` hidden field is unused), opens in the Spotlight lightbox (`spotlight.min.js`, download/next/close), and has a delete trash (confirm "Are you sure you want to delete? "). Hidden `filepath`, `thumbnailfilepath`, `eventid`, `OrgId` (session `EventId` and `Event-OrgId`). Disabled when status = 3.
- **Page `AddPhotoGallery.cshtml`**: a Dropzone form (`#dpz-multiple-files`, "Drop Files Here To Upload") posting to the MVC action; Cancel link back. No explicit Save button; uploads start automatically on drop.

**API** (`EMS_PhotoGalleryController`, procedure `[EMS].[Event_GetPhotoGallery]`)

| Action | Route | Verb | Auth | Params | ActionId | Result |
|---|---|---|---|---|---|---|
| `GetPhotoGallery(OrgId, EventID)` | `get-photo-gallery` | GET | **AllowAnonymous** (so participants can view; also used by `participantregistration.js`) | `OrgId, EventId` | 1 | rows `{Id, Name, ...}` |
| `DeletePhotoGallery(OrgId, EventID)` | `delete-photo-gallery` | GET | JWT | `OrgId, EventId` | 2 | bool |

Defect: the delete action takes a parameter called `EventID`, and the page passes the **photo `Id`** in it (`data: { OrgId, EventID: id }`). Whether the procedure treats it as a photo id for action 2 cannot be verified. Delete removes the database row only; the image and thumbnail files stay on disk.

### 2.10 Post-event survey (post evaluation)

**MVC** (`PostEvaluationController`)

| Action | Route | Behaviour |
|---|---|---|
| `AddPostEvaluation()` | `/add-post-evaluation` | mock view |
| `EventSurvey()` | `/event-survey` | list page |
| `AdminEventSurvey(surveyType, SurveyId, Title, ImageName)` | `/admin-event-survey` | stores `SurveyId`, `Title`, `ImageName` in `TempData`, `ViewBag.surveyType`; builder page (create/edit) |
| `EventSurveyQuestionDetails(SurveyId, EventId, Isdefault)` | `/event-survey-question-details` | `TempData`; view of answers |
| `ParticipantSurvey(surveyType, SurveyId, Title, ImageName, OrgId, EventId)` | `/participant-survey` | **public page**, writes `Event-OrgId` and `EventId` into session from the query string |
| `SurveyImageUpload(FileName)` | conv. POST `/EMS/PostEvaluation/SurveyImageUpload` | saves the survey picture via `SaveSuveyImageFile` into `...\Attachment\EcoSystem\EventSurvey\<session OrgId>\` (note: session key `OrgId`, not `Event-OrgId`), unique name logic as speakers, no validation |
| `SaveSuveyImageFile(IFormFile)` | public helper | also reachable as an action |

**Page `EventSurvey.cshtml`** ("Post Event Survey"): two tabs, "Event Surveys" (surveys of the event/org, `table` of `fetch-event-survey`) and "Default Survey" (`table1`, surveys created by the super admin, EventId 0).
- Card per survey: image (`<appPath>/Attachment/EcoSystem/EventSurvey/<orgid>/<imageName>` or default cover), `surveyTitle`, `eventName`; actions: edit/open (`/admin-event-survey?SurveyId&Title&ImageName`), delete (SweetAlert confirm -> `delete-event-survey` on the **Donor** API URL `Login_DonorAPIurl`), answers (`event-survey-question-details?SurveyId&Isdefault=2`), share (modal). Default surveys: answers link `...&EventId=&Isdefault=1`. Card "Create Event Survey" links to `/admin-event-survey`.
- The page's HTML also contains a hard-coded sample event card ("Fr.Thadus Silver Jubliee W", `event-basic-info?eventid=69`) and a "Create Event" card (`event-basic-info`), leftover markup.
- Share modal (form `#modalSurvey`, rules in `share-survey-validation.js`): Participants (`ddlParticipants`, multi-select, required, from `get-attendees-details` (part A) showing "Last, First - email"), Subject (`subject`, required), Message (`messages`, required, single-line). "Send" -> `MailSentInvitations()`: builds the body as the message plus a link `https://<hard-coded production host>/participant-survey?SurveyId=&EventId=&OrgId=&Title=` (the host is **hard-coded in the script**) and calls `share-event-survey?Subject&Receipients=<csv of emails>&Message`.

**Page `AdminEventSurvey.cshtml` + `AdminEventSurvey.js`** (survey builder; form `#dvsurveytitle` + `#frmSurvey`)
- Header "Event Survey"; survey image upload (`imageUpload`, file, preview `#profileImage`, name goes to `SurveyprofileImage`); `Survey Title` (`txtSurveyTitle`, required, max 100); "Events" select (`ddlevents`, only relevant for default surveys, not populated here); question blocks: `QuestionName` (text, required, max 200, validation message "This field is required.") and answer type select `Questionstype`: 1 Textbox, 2 Single Choice, 3 Multiple Choice; options (`Qoption`, max 100, first two required for types 2 and 3, duplicates rejected case-insensitively "This option already exist.", add/remove option buttons). "Add Question" button, delete question (SweetAlert; for saved questions it calls `delete-event-survey` with `QuestionId` via `DELETE`), Save (`SaveSurveyImageFile(0)`), Cancel to `/event-survey`. The "Save as draft" button is commented out.
- Save flow: `SaveSurveyImageFile(0)` uploads the picture to `/EMS/PostEvaluation/SurveyImageUpload`, then `AdminSurvey.CESurveyName` calls the **Donor API** `GET check-exist-survey?SurveyId&SurveyTitle&OrgId` (duplicate title check, "Already Exist Survey Title." warning), then `SaveQuestion`: `POST save-admin-event-survey` with `SurveyId`, `SurveyXml` (JSON array of `{QuestionId, QuestionName, InputType, Options (joined by "$"), SortOrder}`), `SurveyTitle`, `OrgId`, `CreatedBy` (`#Login_UserId`), `ImageName`, `StatusId`, `EventId` (0 for default survey) and `Isdefaultsurvey`. On `Response == 200` -> toast then redirect after 3 s to `event-survey` (or `/super-admin-dashboard` for a default survey, which also uses a separate bearer token `txtToken`). Load: `POST fetch-admin-event-survey` with `SurveyId, OrgId, Isdefaultsurvey, EventId`.
- **Page `EventSurveyQuestionDetails.cshtml`**: shows each question with the donors' answers (table "Answers", radio/checkbox read-only rendering) and a modal "Donor List" (Donor Name, Email, Answer); data from the **Donor API** `get-survey-questions`, so it is a part of the Donor survey module.
- **Page `ParticipantSurvey.cshtml`** (public, own layout with logo and banner, no menu): loads `fetch-admin-event-survey`, renders text/radio/checkbox controls, Save posts `save-participant-survey` with `SurveyXml` (answers JSON `{QuestionId, SurveyId, Answer/Options}`), `ParticipantId` (session participant id or `UserId`), `EventId`. Anyone with the link can answer, repeatedly; there is no token check on the link.

**API** (`EMS_PostEvalutionController`, `EMS_PostEvalutionRepository`)

| Action | Route | Verb | Auth | Params | Procedure (ActionId) | Result |
|---|---|---|---|---|---|---|
| `SaveAdminEventSurvey` | `save-admin-event-survey` | POST | JWT | `OrgId, EventId, SurveyId, SurveyTitle, ImageName, SurveyXml` (JSON array converted to XML `<root><Row>...</Row></root>` through `JsonConvert.DeserializeXmlNode`) | `[EMS].[SaveEventSurveyDetails]` (2) scalar | "200" success / "203" failed |
| `FetchEventSurvey(OrgId, EventId)` | `fetch-event-survey` | GET | JWT | `OrgId, EventId` | same (1) DataSet | tables: 0 event surveys, 1 default surveys |
| `DeleteEventSurveyDetails(SurveyId, QuestionId=0)` | `delete-event-survey` | DELETE | JWT | `QuestionIds` if `QuestionId>0` else `SurveyId` | same (3) | bool (`result.Success`). The page script sends the body fields on DELETE, which ASP.NET binds as form values. |
| `FetchAdminEventSurvey(SurveyId, OrgId, EventId, Isdefaultsurvey)` | `fetch-admin-event-survey` | POST | **AllowAnonymous** | all four, no ActionId | `[EMS].[FetchEventSurvey]` DataSet | tables: `Table` questions: `SurveyId, QuestionId, QuestionName, OptionType, Options ("$" separated), SurveyTitle, ImageName` |
| `ShareEventSurvey(Subject, Receipients, Message)` | `share-event-survey` | GET | JWT | recipients csv | none; `MailService.SendMail(subject, message, to, null, null)` once per address, returns csv of 1/0 | **Side effect: email.** SMTP settings live in `MailService` (not in this slice, setting names not found). |
| `SaveParticipantSurvey(SurveyXml, ParticipantId, EventId=0)` | `save-participant-survey` | POST | **AllowAnonymous** | `ParticipantId, EMSEventId, SurveyXml` | `[EMS].[SaveParticipantSurvey]` scalar | "200"/"203" |

Business rules: question types 1/2/3 with options stored as one `$`-separated string; question order saved as `SortOrder`; default surveys (EventId 0) belong to the super admin and are visible to every event; drafts (`StatusId`) are sent but the draft button is disabled.

### 2.11 Support Data (lookup administration)

**MVC** (`SupportDataController`, `[Area("EMS")]`): ten page actions, all `return View()`:

| Route | Action | Page title / label | List shown as menu | Procedure |
|---|---|---|---|---|
| `/category-view` | `CategoryView` | "Event Type" (label "Event Type", max 50) | "Event Type" under Data Acquisition | `[EMS].[SaveCategory]` |
| `/country-view` | `CountryView` | "Country" (label "Country Name") | "Country" | `[EMS].[SaveCountry]` |
| `/event-type-view` | `EventTypeView` | "Event Type" (label "Event Type Name", max 50) | "Event Type" (second one) | `[EMS].[SaveEventType]` |
| `/locations-view` | `LocationsView` | "Locations" (label "Location Name", max 50) | "Locations" | `[EMS].[SaveLocations]` |
| `/offer-type-view` | `OfferTypeView` | "Offer Type" (max 50) | "Offer Type" | `[EMS].[SaveOfferType]` |
| `/payment-type-view` | `PaymentTypeView` | "Payment Options" (label "Payment Option Name", max 50) | "Payment Type" | `[EMS].[SavePaymentType]` |
| `/state-view` | `StateView` | "State" (label "State Name") | "State" | `[EMS].[SaveState]` |
| `/status-view` | `StatusView` | "Status" (label "Status Name", max 50) | "Status" | `[EMS].[SaveStatus]` |
| `/task-category-view` | `TaskCategoryView` | "Task Category" (max 50) | "Task Category" | `[EMS].[SaveTaskCategory]` |
| `/ticket-type-view` | `TicketTypeView` | "Ticket Category" (max 50) | "Ticket Category" | `[EMS].[SaveTicketType]` |

Each page has the same pattern: header + "Add" button, Toast UI grid (25 per page, sort and text filter) with columns Action (edit pencil, delete trash) and one name column (header equals the title: "Event Type", "Event Type Name", "Locations", "Offer Type Name", "Payment Options", "Status", "Task Category", "Ticket Category"; Country and State pages use a simpler table without those header definitions found), a modal with one required text field (id `txtname`, `txtTaskname`, `txtTicketType`), Save / Cancel, form id `support-data`. Name validation: letters only (`AllowCharectersOnly` / `AllowCharectersOnlyEMS`), max 50 on every page except Country and State (no max length declared). Edit takes the name from the grid cell text (client side), so no get-by-id exists. Save posts `GET save-<x>?<Json>=...`, response "1" -> "already exists" warning, "True" -> saved, otherwise failure; delete confirms and calls `delete-<x>`. Pages are disabled when status = 3 (no effect on admin data in reality).

Notes: **"Category" (`category-view`) and "Event Type" (`event-type-view`) are two separate lookups with the same on-screen name "Event Type"**; the budget and contact pages use the Category list (their label also says "Event Type"). Delete does not warn when a value is in use (foreign-key behaviour lives in the procedure; `SQLServerHandler` maps FK errors to -1/-2 but the pages do not read it).

**API** (`EMS_SupportDataController`, `EMS_SupportDataRepository`): 10 x (Get, Save, Delete), all GET, JWT. ActionIds Get = 1, Save = 2, Delete = 3. Routes and parameters:

| Entity | Get route (returns) | Save route (param, key) | Delete route (key) |
|---|---|---|---|
| Locations | `get-locations-details` (JSON string) | `save-locations` (`Location` JSON: `LocationId`, `LocationName`) | `delete-locations` (`LocationId`) |
| Category | `get-category-details` | `save-category` (`Categorys`: `CategoryId`, `CategoryName`) | `delete-category` |
| State | `get-state-details` (typed list `StateId`, `StateName`) | `save-state` (`States`) | `delete-state` |
| Country | `get-country-details` (typed list) | `save-country` (`Countries`) | `delete-country` |
| Status | `get-status-details` | `save-status` (`Statuses`: `StatusId`, `StatusName`) | `delete-status` |
| Event Type | `get-event-type-details` | `save-event-type` (`EventTypes`: `EventTypeId`, `EventTypeName`) | `delete-event-type` |
| Offer Type | `get-offer-type-details` | `save-offer-type` (`OfferTypes`) | `delete-offer-type` |
| Payment Type | `get-payment-type-details` | `save-payment-type` (`PaymentTypes`) | `delete-payment-type` |
| Task Category | `get-task-category-details` | `save-task-category` (`TaskCategory`: `TaskId`, `TaskName`) | `delete-task-category` |
| Ticket Type | `get-tickettype-details` | `save-tickettype` (`TicketType`: `TicketTypeId`, `TicketType`; route constant lacks the `~/` prefix) | `delete-tickettype` |

Save returns `"1"` if `ReturnValue == "1"` (name exists) otherwise `Success`; Delete returns `Success`. The lookups are **global (no `OrgId` or `EventId`)**: every organization shares and can edit them, with no role check. The dropdowns on other pages (task category, category, state, country) read these tables, so they must be seeded and migrated first. The Get actions of Locations, Category, Status, EventType, OfferType, PaymentType, TaskCategory, TicketType return the DataTable as a JSON string; State and Country return typed objects.

### 2.12 EMS dashboard, calendar, settings, menu and layout

**Dashboard (EMS home)**: `EventController.Index` (part A) route `/event-dashboard`: the MVC controller calls the API with RestSharp (`DonorAPIurl + "get-event-data?OrgId=" + session Event-OrgId`) and passes the result `DataSet` to `Event/Index.cshtml` (`@model DataSet`). View content: counters OngoingEventCount and UpcomingCount (links `/view-events?activeEvent=2` and `=3`), "Ongoing Events" and "Upcoming Events" cards (from table 1, filtered `EventStatus` 1 or 2) with cover image (`DocBaseURL\Attachment\EcoSystem\EMSCoverImage\<Attachment>`, checked with `File.Exists` on the web server), location, start and end date-time, type of event, funds targeted / collected (`TargetAmount`, `FundsRaisd` sic, `C` format in en-US), title / associate sponsors (table 3: `TypeofSponsor` 1 or 2), checklist progress (`CheckListCompleted * 100 / CheckListTotal`) with link `view-checklist?eventId=`, speakers (table 2), and two sidebar lists (tables 5/6/7) of ongoing / upcoming events with speaker logos from `EMSSpeakers` and `EMSSponsors` folders. The pattern depends on dataset table order from `[EMS].[GetDashboardEventsData_V1]` (ActionId 2, `OrgId`). Old copy `Index - Old.cshtml` uses `dashboard.js`.

**Calendar** (`/calendar-events`, `Event/CalendarEvents.cshtml`, Toast UI Calendar): `calendars-data.js` calls `get-event-dashboard-data?monthYear=&OrgId=` (ActionId 1 of the V1 procedure; default `monthYear` is today's date; `monthYear` may be "start-end" and is split on "-" into `StartDate` / `EndDate` text parameters) and builds colored calendar entries; filter menu by event type. Also includes the checklist widget script `dashboard.js`.

**API `EMS_DashboardController`** (JWT):

| Action | Route | Verb | Params | Procedure | ActionId / result |
|---|---|---|---|---|---|
| `GetDashboardData(monthYear="", OrgId=0)` | `get-event-dashboard-data` | GET | `MonthYear, StartDate, EndDate, OrgId` | `[EMS].[GetDashboardEventsData_V1]` | 1, DataSet serialised through `Json(dt)` |
| `GetEventsDashboardData(monthYear, OrgId)` | `get-event-data` | GET | `OrgId` (`monthYear` ignored) | same | 2, returns `DataSet` directly (not a `JsonResult`) |
| `GetBasicGridData(PageIndex=1, Limit=20)` | `get-basic-grid-data` | GET | `PageIndex` (= page x limit), `Limit` | `[EMS].[GetBasicData]` | sample grid, demo only |
| `GetChecklistByFilter(eventId, filter, sort)` | `get-checklist-by-filter` | GET | `EventId, FilterCheckList, SortCheckList` | `[EMS].[GetDashboardEventsData]` | 2 (`CheckListFilter`) |
| `EMSAccessInfo(UserId, OrganzationId)` | `ems-access-info` | GET | `UserId`, `OrganzationId` (sic) as varchar | `[EMS].[GetEMSRoleAndAccess]` | DataSet serialised to string: `Table[0].IsDMSAccess`, `IsVMSAccess` (and an `IsEMSAccess` read commented out) |

**Settings API `EMS_SettingsController`** (JWT):

| Action | Route | Verb | Params | Procedure | Result |
|---|---|---|---|---|---|
| `SaveRegistrationSettings(json)` | `save-registration-settings` | GET | `SettingId, EventId, StartDate, EndDate, IsRegistrationenabled (bit), NoofRegistration, OrgId`, ActionId 2 | `EMS.SaveRegistrationSettings` | bool (page: part A `RegistrationSettings.cshtml`) |
| `GetRegistrationSettings(EventId, OrgId)` | `get-registration-settings` | GET | `EventId, OrgId`, ActionId 1 | same | DataTable |
| `GetEventSettings(EventId)` | `get-event-settings` | GET | `EventId`, ActionId 1 | `[EMS].[SaveEventSettings]` | row with flags (and `IsFundRaisingEvent`, `ModeofEvent`, `IsCompleted` used by the menu) |
| `SaveEventSettings(json)` | `save-event-settings` | GET | `EventSettingId, EventId, EventBasicInfo, Checklist, Budget, Payment, DiscountCodes, Ticketing, Donation, RegistrationForm, Sponsors, Speakers, PhotoGallery, InKind (bits), OrgId`, ActionId 2 (`@ReturnValue`) | same | `ReturnValue` if not "0" else `Success` |

**Page `EventSettings.cshtml`** (route `event-settings`, part-A controller): list of toggle switches: Event Basic Info (always on, disabled), Checklist, Budget, Donation, Payment (always sent as 0), In Kind Gifts, Ticketing (registration form, `chkRegistrationForm`), Discounts, Ticketing (`chkTicketing`, a second switch with the same visible name), Sponsors, Speakers, Photo Gallery; hidden `eventsettingid`; Save / Cancel (`/view-events`). `SaveEventSettings()` sends bits for each switch. Disabled when status = 3. **Feature flags are per event and decide which menu items appear.**

**Menu and layout**:
- `_ViewStart.cshtml` sets the layout `_LayoutEMS.cshtml` and writes the hidden session fields (see conventions).
- `_LayoutEMS.cshtml` (about 30 KB): top bar with organization name (`AdminOrgName` from session), user name, the "switch apps" widget (links to DMS and VMS built with `auto-login?type=admin&SRoleId=2&AutoRirectTo=1&HaveDMSOrgAccess=...&OrgId=` and `auto-login?Name=Admin&AutoRirectTo=2&HaveDMSOrgAccess=...&AdminOrgId=`), `CheckUserIDSession()` (`POST Login/CheckUserIDSession`, redirects to `/Login/Index` on expired session after 2.5 s with a "Session is expired" toast) and `GetUserAccessInfo()` which calls `ems-access-info` on `Login_DonorAPIurl` to show or hide the Donor (DMS) and Volunteer (VMS) switch entries by `IsDMSAccess` / `IsVMSAccess`. Hidden fields `Login_EMSUserId`, `Login_Email`, `SwitchRoleId`, `UserSwitchRoleId`, `Login_DonorAPIurl` are written only `@if (session IsOptionCUser == "0")`.
- `_LayoutEMSMenu.cshtml`: vertical menu entries: Home (`event-dashboard`), Events Calendar (`calendar-events`), Events / Events Setup (`view-events`), Contact Directory (`contact-directory`), Reports, Data Acquisition group (Locations, Event Type (`category-view`), Task Category, State, Country, Status, Event Type (`event-type-view`), Offer Type, Payment Type, Ticket Category), "All Event Evaluation" (`view-events-summary`). When session `EventId != 0` the event menu is drawn by `_GetEventMenuNavaigation.cshtml`. Static dashboard demo entries (`dashboard-ecommerce.html`, `dashboard-analytics.html`) are template leftovers. There is **no role-based menu hiding** except the switch-apps links; "Data Acquisition" and "Organization Profile" are visible to every EMS user.
- `_GetEventMenuNavaigation.cshtml`: the per-event menu. Groups: Event Setup (Event Settings, Event Basic Info, Checklist `view-checklist`, Budget `view-budgets`, Donation `view-donation`, In kind Items `add-inkind-item`, Ticketing `create-registration-form`, Discounts `view-discounts`, Sponsors `sponsor-list`, Speakers `speakers`, Photo Gallery `view-photo-gallery`), Promotions (Marketing, Send Invitations, Live Streaming `view-live-stream?EventId=`), Registrations (Registration Settings, View Booking, Manage Attendees), During & After Event (Attendees List, Print Badges, Post Event Survey `event-survey`, Event Evaluation `add-event-summary`). `GetSettingsHideShow()` calls `get-event-settings` and shows `lichecklist`, `libudget`, `lidiscound`, `lidonation` (when `IsFundRaisingEvent == 1` or `Donation == 1`), `liregistration`, `lisponsors`, `lispeakers`, `liphoto`, `liinkind`, `livestreaming` (when `ModeofEvent == 1`) and the promotions group (when `IsCompleted == 0`).
- `_EventInfo.cshtml`: event header on each page (name, "Starts/From ..." line with start and end day/date/time and location) loaded from `get-event-by-id` (part A); "Preview" button to `/registration?EventId=<session>&OrgId=<session Event-OrgId>` (opens the public registration page). The publish/status button code is present but the button is commented out (`UpdateEventStatus` -> `update-event-status`).
- Shared partials: `_NoRecords` (empty-state), `_JsGridFiles`, `_TostUIGridCSS/_TostUIGridJs` (Toast UI Grid assets), `_PageLoader` (spinner, used by survey and zoom pages).

---

## 3. Database objects

All procedures are in schema `EMS`. No definition script was found, so parameters are as passed by the API; result sets and tables are inferred.

| # | Procedure | Used by (API action / MVC) | Actions (ActionId) | Main parameters | Result | Tables touched (inferred) |
|---|---|---|---|---|---|---|
| 1 | `[EMS].[SpeakersDetails]` | Speakers get/by id/save/delete | 1, 5, 2, 3 | `ActionId, EventId, SpeakerId, UserId, OrgId, FirstName, LastName, JobTitle, Profile, Email, Organization, SpeakerLogo, WebSite, SocialLink` + `@ReturnValue` on save | list / row; return 1 = exists | Speakers table; OptionC user table (when `UserId`) |
| 2 | `[EMS].[GetExistingSpeakers]` | GetExistingSpeakers | none | `OrganizationId` | `UserID, Name` | Org users (shared) |
| 3 | `[EMS].[SponsorsDetails]` | Sponsors | 1, 5, 2, 3 | `EventId, SponsorsId, SonsorName, TypeofSponsor, TypeofDonation, DonationAmount, ItemName, ItemCount, SponsorLogo, OrgId` | list / row | Sponsors; probably writes in-kind items |
| 4 | `[EMS].[BudgetDetails]` | Budget | 1, 5, 2, 3, 4 | `EventId, OrgId, BudgetId, BudgetName, CategoryId, Notes, EstimatedAmount, FundAllotted, BudgetIds` + `@ReturnValue` | budgets incl. `BalanceAmount`, `PaidAmount`, `NoofPayment`, `Income` | Budget, Payment (and donations for `Income`) |
| 5 | `[EMS].[SavePayementDetails]` (sic) | Payments | 1, 5, 2, 3 | `PaymentId, BudgetId, PaymentName, PaidAmount, PaymentDate, PaymentStatus, PaymentAttachment` + `@ReturnValue` (-1 = over balance) | rows | Payment, Budget |
| 6 | `[EMS].[CheckListDetails]` | Checklist | 1, 5, 2, 3, 6, 7, 8 | `EventId, CheckListId, TaskDescription, DueDate, AssignedTo, CategoryId, StatusId, IsDonationRequest, OrgId, VolunteersCount, CreatedBy, UpdatedBy, Priority` + `@ReturnValue` (-1, -99, N) | DataSet (tasks, categories, volunteers, volunteer counts) | Checklist, Task category, Volunteer assignment tables (VMS) |
| 7 | `[EMS].[SaveSortOrder]` | SaveSortOrders | none | `EventId, DisplayOrder` (csv) | none | Checklist |
| 8 | `[EMS].[ContactDirectoryDetails]` | Contact directory | 1, 5, 2, 3, 6 | `ContactId, Search, OrgId, FirstName, LastName, Company, JobTitle, Email, Notes, MobileNo, CreatedBy, UpdatedBy, Category, UserId, Priority` + `@ReturnValue` | DataSet (contacts, categories, volunteers) | Contact directory, Volunteer users |
| 9 | `[EMS].[DonationsDetails]` | Event donations | 1, 5, 2, 3 | `OrgId, EventId, DonationId, Name, PaymentDate, Type, Amount` + `@ReturnValue` | rows | Donation table (EMS) |
| 10 | `[EMS].[DonationInKindItems]` | In-Kind | 1, 5, 2, 3, 6, 7 | `EventId, ItemID, ItemName, Quantity, Type` + `@ReturnValue` | items; donor gifts for 6 | In-kind items, Donor in-kind donations (DMS) |
| 11 | `[EMS].[ZoomDetails_CRUD]` | Zoom (API and MVC) | 1, 2, 3, 4 | `EMSEventId, ZoomId, MeetingId, HostId, MeetingName, Description, StartUrl, JoinUrl, StartDate, StartTime, EndDate, EndTime, CreatedDate, StatusCode, Password, APIKey, APISecret, Email, UserName` | rows (+ `EventName`, `IsHostVideo`, `IsPartincipantsVideo`, `IsMuteUponEntry`, `EnableZoom`) | Zoom meeting table (stores credentials) |
| 12 | `[EMS].[OrganizationProfileDetails]` | Organization profile | 1, 2 | organization fields | DataSet of 4 lookups | Organization (shared with DMS/VMS?), Industry, BusinessType, State, Country |
| 13 | `[EMS].[Event_GetPhotoGallery]` | Photo gallery get/delete | 1, 2 | `OrgId, EventId` | `Id, Name` rows | Photo gallery |
| 14 | `[EMS].[Event_PhotoGallery]` | MVC `SaveUniqueFile` | none | `OrgID, EventID, Name` | DataSet | Photo gallery |
| 15 | `[EMS].[SaveEventSurveyDetails]` | Survey save / list / delete | 2, 1, 3 | `OrgId, EventId, SurveyId, SurveyTitle, ImageName, SurveyXml, QuestionIds` | scalar / DataSet | Survey, Survey questions (shared with Donor survey module) |
| 16 | `[EMS].[FetchEventSurvey]` | FetchAdminEventSurvey | none | `SurveyId, OrgId, EventId, Isdefaultsurvey` | questions | same |
| 17 | `[EMS].[SaveParticipantSurvey]` | SaveParticipantSurvey | none | `ParticipantId, EMSEventId, SurveyXml` | scalar | Survey answers |
| 18 | `[EMS].[GetDashboardEventsData_V1]` | Dashboard, calendar | 1, 2 | `MonthYear, StartDate, EndDate, OrgId` | calendar rows / 8-table DataSet | Event, Sponsors, Speakers, Checklist, Donation income |
| 19 | `[EMS].[GetBasicData]` | GetBasicGridData | none | `PageIndex, Limit` | rows | sample |
| 20 | `[EMS].[GetDashboardEventsData]` | GetChecklistByFilter | 2 | `EventId, FilterCheckList, SortCheckList` | DataSet | Checklist |
| 21 | `[EMS].[GetEMSRoleAndAccess]` | EMSAccessInfo | none | `UserId, OrganzationId` | `IsDMSAccess, IsVMSAccess` | User role / access tables |
| 22 | `EMS.SaveRegistrationSettings` | registration settings get/save | 2 (save), 1 (get) | `SettingId, EventId, StartDate, EndDate, IsRegistrationenabled, NoofRegistration, OrgId` | row | Registration settings |
| 23 | `[EMS].[SaveEventSettings]` | event settings get/save | 1, 2 | feature flags, `EventSettingId, EventId, OrgId` | row (+ `ModeofEvent`, `IsFundRaisingEvent`, `IsCompleted`) | Event settings, Event |
| 24-33 | `[EMS].[SaveLocations]`, `[EMS].[SaveCategory]` (also used by contact directory), `[EMS].[SaveState]`, `[EMS].[SaveCountry]`, `[EMS].[SaveStatus]`, `[EMS].[SaveEventType]`, `[EMS].[SaveOfferType]`, `[EMS].[SavePaymentType]`, `[EMS].[SaveTaskCategory]`, `[EMS].[SaveTicketType]` | Support Data get/save/delete | 1, 2, 3 | `<Entity>Id`, `<Entity>Name` | list; return 1 = exists | One lookup table each |

The count of distinct procedures is 33.

Other shared data dependencies seen in code: session values `DonorAPIurl`, `DMSURL`, `Event-OrgId`, `EventId`, `Status`, `ZoomAPIKey`, `ZoomAPISecret`, `UserId`, `OrgId`; folders under `ApplicationFilePath:StaticFilePath` (`Attachment\EcoSystem\EMSSpeakers`, `EMSSponsors`, `EMSPaymentAttachment`, `EMSPhotoGallery` (+ `PhotoGalleryThumbnail`), `EventSurvey`) and read-only folders `EMSCoverImage`, `EMSOrganizerLogo`, `UserImages`, `DonorProfile`, `Survey`, base `AppSettings.DocBaseURL`; `AppSettings.OptionCBaseURL`; mail through `MailService`.

---

## 4. Defects and risks

Security (high):
1. No server-side authentication or authorization on any MVC action (page shells are served to anyone; the only guard is the client script `CheckUserIDSession`). API checks only that a valid JWT exists: **no roles, no organization or event ownership check on any action** (`OrgId`, `EventId`, `UserId`, `CreatedBy` all come from the client). Any authenticated user can read or change budgets, payments, contacts, checklists, donations, sponsors, speakers, Zoom rows (including keys) of any organization by id.
2. Anonymous API endpoints in part B: `get-speakers-details`, `get-sponsors-details`, `get-photo-gallery`, `fetch-admin-event-survey`, `save-participant-survey` (the last accepts unlimited anonymous writes, any `ParticipantId`).
3. Zoom: API key and secret hard-coded in `EMS_ZoomController.CreateZoom` (setting/constant names: `apikey`, `apiSecret`; values not copied here); per-user key and secret copied into the session, hidden form fields, the grid data (hidden columns) and **placed in the query string** (Base64) of `/zoomindex` and `/zoommeeting`; stored in plain text on every meeting row; meeting password also in grid data; join page signs the SDK token in the browser.
4. File uploads (speakers, sponsors, budget payment attachment, survey image, photo gallery): no server-side extension, MIME, size or dimension validation; photo gallery uses the client file name directly (path traversal, overwrite, extension spoofing); files land under the static files path so uploaded HTML/SVG is served from the site origin (stored XSS); public helper methods `SaveUniqueFile` / `SaveSuveyImageFile` are also callable as actions.
5. Photo gallery `orgid` / `eventid` taken from the request: a user can write images into another organization's folder.
6. `ShareEventSurvey`: any authenticated user can send any subject and body to any list of addresses through the system mailer (spam relay); no recipient cap, no validation.
7. Save and delete operations are exposed as HTTP GET with JSON in the query string (CSRF-able via image tags if a cookie existed; here the JWT header protects, but the data also lands in server and proxy logs). Zoom credentials in query strings are logged the same way.
8. Cross-origin policy `AllowAnyOrigin` with `[EnableCors]`.
9. SQL injection: not found. All access goes through parameterised stored procedures (`CommandType.StoredProcedure`); the only text built from the client is a procedure parameter. `SQLServerHandler` rethrows after logging; the `DeleteBudget` list `BudgetIds` is passed as a string and must be split safely inside the procedure (not verifiable).
10. Hard-coded production host names in `ZoomMeeting.js` and `EventSurvey.cshtml` (survey link) and test data (`hdnEventId=1`, `hdnOrgId=8931`) in `ViewDonation.cshtml` and `ViewInKindItem.cshtml`.
11. Session `EventId` can be changed by a query parameter (`/view-checklist?eventId=`, `/participant-survey?...&EventId=&OrgId=`).

Functional defects:
12. Speakers: "Existing user" save button is hidden (inside `.newspeaker`) and the dropdown is hidden in "New" mode; the `Organization` text box is never sent; picture limit text (2 MB, 200x200) not enforced; IsOptionc user image path uses `OrgId` as file name.
13. Sponsors: success toast for any truthy response, modal hidden before the response arrives; no duplicate check; client-only size limit.
14. Budget: past payment dates cannot be selected (`min: true`); amounts sent as formatted strings; delete adjusts balance with `parseInt` (drops cents); `get-budget` returns all budgets for every event/org; duplicate element ids and duplicate field declarations in `AddBudget.cshtml`; label "Event Type" for a category; `PaymentStatus` types inconsistent (bit/string); procedure typo `SavePayementDetails`; unfinished "No of Payments"/status column logic.
15. Checklist: `Assigned To` control missing so assignment always sends 0; "Send Donation Request" modal and `IsDonationRequest` not implemented; volunteer-count hide logic tests a non-existent property; dashboard widget builds the wrong link (`eventId=<statusId>`); messages hard-coded in script; `ViewBag` in an API controller; `Checklist` page changes the session event from the query string; backup view left in the project.
16. Contact directory: `if (Search = '')` assignment bug and the search box being cleared before it is read; `CreatedBy` / `UpdatedBy` never sent; two competing implementations of the list (table and grid); API `DeleteContact` runs through the save repository method.
17. Donations: posted field `Type` does not match model `DonationType` (type lost); amount allows digits only (no cents); Action column of the grid is commented out (no edit/delete in the visible grid); `ViewInKindItem` is a broken copy; `SaveDonation` always returns `result.Success` (the procedure's exists/duplicate code unused); dates stored as text with local date format `MM/dd/yyyy`.
18. Zoom: edit creates a second Zoom meeting; delete leaves the Zoom meeting; `start_time` sends time only (no date, no time zone); legacy MVC `CreateZoom` uses `Duration.Minutes` instead of total minutes and no error handling; description not sent; the 'JWT app' mechanism is obsolete; the Web SDK version (1.9.7) is old; menu and join rely on files in the Volunteer area (`~/VMS/Zoom/CDN/js/*`); `NewLiveStreaming` still carries Volunteer breadcrumbs.
19. Organization profile: existing profile never loaded (`orgid` always 0, no `OrgId` sent); `OrganizationProfile` page action has no view; page not linked in the active menu.
20. Photo gallery: delete passes photo id in `EventID`; files not deleted from disk; grid shows full image not thumbnail; thumbnail creation depends on `System.Drawing` (`GetThumbnailImage`, Windows only, unreliable quality) and a failed thumbnail throws a `NullReferenceException` swallowed by the catch; file named by client name collides.
21. Survey: draft status sent but not used; duplicate-title check and delete use the Donor API (`Login_DonorAPIurl`) while save uses `Login_APIurl` (same base URL by session value, risk if they ever differ); delete on a DELETE verb relies on form-body binding; survey picture is stored under `session OrgId` whereas listing reads `hdnOrgId`/`Event-OrgId`; the public survey link has no token (anyone can answer any number of times, `ParticipantId` is client supplied); `EventSurvey.cshtml` contains hard-coded sample cards.
22. Support Data: lookups are global (no organization scope) and editable by any user; Category and Event Type duplicate each other in the UI; edit takes the name from the grid cell text; delete does not report a FK conflict; Country and State pages lack a length limit; menu shows two entries named "Event Type".
23. Dashboard: event images tested with `File.Exists` on the web server path (breaks if the file store moves); `GetEventsDashboardData` returns a raw `DataSet` (serialisation depends on the Newtonsoft setup); `monthYear` ignored; dashboard depends on the table order of a multi-result procedure; `dashboard.js` has `debugger;`, case mismatches (`CheckListId`, `CategoryName`), and a fixed avatar; `FundsRaisd` typo is part of the data contract.
24. Event settings: two "Ticketing" switches (`chkRegistrationForm`, `chkTicketing`); `Payment` is forced to 0; settings and "Completed" lock are client-only.
25. Cross-cutting: all errors are swallowed and the UI usually receives `false`/empty; command timeout 0 (no timeout); `Task`/`ResultArgs` return codes in `SQLServerHandler.ExecuteCommandAsync` use `ExecuteScalarAsync().ToString()` for `RowUniqueId` (returns the Task type name, only in the non-output branch).

---

## 5. Open questions

1. The SQL Server procedure and table scripts are not in the package. Needed for each procedure in section 3: exact result columns, validation (duplicates, balance check, volunteer availability), whether `ActionId` 2 inserts and updates by id, which tables are shared with Donor (DMS) and Volunteer (VMS), and the semantics of return values (-1, -99, N).
2. Which user fields store the Zoom key and secret (`ApiKey`, `ApiSecret` columns read in `LoginController`) and who sets them? Does the business still use Zoom at all (the JWT app type is discontinued) or should the migration use Zoom Meeting SDK / OAuth, or a link-only model?
3. Is organization scope enforced inside the procedures (for example by joining the token's organization)? Part B code never checks it.
4. Should the lookups (Support Data) stay global or become per organization in the new system? Are "Category" and "Event Type" the same business concept?
5. Is the checklist-volunteer coupling (volunteer availability check, avatars) to be kept when VMS is out of scope? What replaces volunteer data for the Checklist and Contact Directory screens?
6. Are In-Kind gifts donated through Donor module commitments only? How do `SponsorsId` rows relate to sponsor in-kind items?
7. Does the Donations screen have a designed payment type set (Credit Card, Cheque, Cash) and should "Paid by card" be an online payment? Currently entries are manual.
8. Is the public participant survey meant to be one answer per participant, identified by token or login?
9. Where does `MailService` read SMTP settings (names only) and what are its limits?
10. Is the `organization-profile` menu entry intentionally hidden? Should the profile be created or edited (the page never loads the existing record)?
11. `ModeofEvent`, `IsFundRaisingEvent`, `IsCompleted` flags used by the menu come from `get-event-settings`; where are they maintained (part A event form)?
12. `AppSettings.DocBaseURL`, `ApplicationFilePath:StaticFilePath`, `OptionCBaseURL`: expected file-store layout in production and virus scanning requirements for uploads.
13. Part-A overlap confirmations: `EMS_ParticipantAuthentication`, `EMS_ParticipantsController`, `EMS_ParticipatePaymentController`, `EMS_SendInvitationsController` and `EventFeedback.js` (save-event-feedback, get-event-feedback-by-id) belong to part A?

---

## 6. Item list

Ids are one per page, workflow or API action. "MVC" = Razor page or MVC endpoint, "API" = web API action.

Speakers
- E-B.1 MVC page Speakers `/speakers`: card list with add/edit modal, logo upload, existing-user toggle.
- E-B.2 MVC `/add-speaker` static mock (orphan).
- E-B.3 MVC `GetSpeakers` stub, hard-coded names (dead).
- E-B.4 MVC `UploadFiles` speaker logo upload to `EMSSpeakers` (and public `SaveUniqueFile` helper).
- E-B.5 API `get-speakers-details` (anonymous) `[EMS].[SpeakersDetails]` 1.
- E-B.6 API `get-speakers-by-id` `SpeakersDetails` 5.
- E-B.7 API `get-existing-speakers` `[EMS].[GetExistingSpeakers]`.
- E-B.8 API `save-speakers` (GET) `SpeakersDetails` 2, new or existing-user variant.
- E-B.9 API `delete-speakers` `SpeakersDetails` 3.

Sponsors
- E-B.10 MVC page Sponsors `/sponsor-list`: logo cards, add/edit modal, amount or in-kind.
- E-B.11 MVC `/add-sponsor` static mock (orphan).
- E-B.12 MVC `UploadFiles` sponsor logo upload to `EMSSponsors` (and `SaveUniqueFile`).
- E-B.13 API `get-sponsors-details` (anonymous) `[EMS].[SponsorsDetails]` 1.
- E-B.14 API `get-sponsors-by-id` 5.
- E-B.15 API `save-sponsors` (GET) 2.
- E-B.16 API `delete-sponsors` 3.

Budget and payments
- E-B.17 MVC page View Budgets `/view-budgets`: summary cards, grid, multi delete.
- E-B.18 MVC page Add/Edit Budget `/add-budget` with expense (payment) grid and modal, attachment.
- E-B.19 MVC `/add-payment` static mock (orphan).
- E-B.20 MVC `/payment-details` static mock (orphan, calls stub).
- E-B.21 MVC `GetPaymentDetails` stub (dead).
- E-B.22 MVC `UploadFiles` payment attachment upload to `EMSPaymentAttachment` (and `SaveUniqueFile`).
- E-B.23 API `get-budget-details` `[EMS].[BudgetDetails]` 1.
- E-B.24 API `get-budget-detail-by-id` 5.
- E-B.25 API `save-budget` 2 (returns new id).
- E-B.26 API `get-budget` 4 (all budgets, dropdown).
- E-B.27 API `delete-budget` 3 (csv ids).
- E-B.28 API `save-payment` `[EMS].[SavePayementDetails]` 2 (over-balance rule -1).
- E-B.29 API `get-payment-details` 1.
- E-B.30 API `get-payment-details-by-id` 5.
- E-B.31 API `delete-payment` 3.

Checklist
- E-B.32 MVC page Checklist `/view-checklist`: pending/completed lists, drag order, side panel, quick add.
- E-B.33 MVC `/add-checklist` static mock (orphan).
- E-B.34 MVC `GetCheckList` stub (dead).
- E-B.35 MVC `Checklist_bkp-on-21-jul-2021.cshtml` backup view (dead).
- E-B.36 API `get-check-list-details` `[EMS].[CheckListDetails]` 1 (DataSet).
- E-B.37 API `get-check-list-by-id` 5.
- E-B.38 API `save-check-list` 2 (return -1 / -99 / N volunteers).
- E-B.39 API `delete-check-list` 3.
- E-B.40 API `set-priority-check-list` 6.
- E-B.41 API `setas-completed` 7 / 8.
- E-B.42 API `save-sort-order` `[EMS].[SaveSortOrder]`.
- E-B.43 API `get-checklist-by-filter` (dashboard widget) `[EMS].[GetDashboardEventsData]` 2.

Contact Directory
- E-B.44 MVC page Contact Directory `/contact-directory`: grid with search, favourites, volunteers merged.
- E-B.45 MVC page Add/Edit Contact `/add-contact-directory`.
- E-B.46 MVC `GetContactDirectory` stub (dead).
- E-B.47 API `get-directory-details` `[EMS].[ContactDirectoryDetails]` 1 / 5 (DataSet).
- E-B.48 API `save-contact-directory` (POST) 2.
- E-B.49 API `get-category-details-contact` `[EMS].[SaveCategory]` 1.
- E-B.50 API `delete-contact` (DELETE) 3.
- E-B.51 API `set-priority-contact-list` (PUT) 6.
- E-B.52 API `set-priority-volunteer-contact-list` (PUT) 6.

Event donations and In-Kind
- E-B.53 MVC page Donations `/view-donation`: grid and add/edit modal (cash, cheque, card).
- E-B.54 MVC `/add-donation` static mock (orphan).
- E-B.55 MVC `/view-inkind-item` defective copy of donations page (dead).
- E-B.56 MVC page In Kind Gifts `/add-inkind-item`: item grid, add/edit modal, donor details modal, activate/deactivate.
- E-B.57 MVC `GetDonation` stub (dead).
- E-B.58 API `get-ems-donation` `[EMS].[DonationsDetails]` 1.
- E-B.59 API `get-ems-donation-details` 5.
- E-B.60 API `save-ems-donation` 2 (type field mismatch).
- E-B.61 API `delete-ems-donation` 3.
- E-B.62 API `get-event-donation-inkind-items` `[EMS].[DonationInKindItems]` 1.
- E-B.63 API `get-donation-item-by-id` 5.
- E-B.64 API `save-donation-item` 2.
- E-B.65 API `get-donation-inkinddetails-byid` 6 (donor gifts).
- E-B.66 API `delete-donation-item` 3.
- E-B.67 API `deactivate-donation-inkind-detailsById` 7.

Zoom live streaming
- E-B.68 MVC page View Live Streaming `/view-live-stream`: grid and add/edit modal, join.
- E-B.69 MVC `ZoomIndex` Web SDK join page (client-side signature with key and secret).
- E-B.70 MVC `ZoomMeeting` SDK meeting page (uses VMS CDN files).
- E-B.71 MVC `CreateZoom` `/add-live-stream` legacy server-side meeting creation (hard-coded credentials).
- E-B.72 MVC `NewLiveStreaming` `/create-live-stream` legacy full-page form (volunteer layout).
- E-B.73 MVC `DeleteZoom` `/delete-live-stream` legacy delete.
- E-B.74 API `get-ems-live-streaming` `[EMS].[ZoomDetails_CRUD]` 1.
- E-B.75 API `savezoom-live-stream` creates Zoom meeting (api.zoom.us) then row, 2.
- E-B.76 API `delete-zoom-meetings` 4.
- E-B.77 API `get-zoommeeting-by-id` 3.

Organization profile
- E-B.78 MVC page Add/Edit Organization Profile `/add-organization-profile`.
- E-B.79 MVC `/organization-profile` list route (no view file, broken).
- E-B.80 MVC `GetOrganizationProfile` stub (dead).
- E-B.81 API `get-organization-add-data` `[EMS].[OrganizationProfileDetails]` 1 (4 lookups).
- E-B.82 API `save-organization-profile` 2.

Photo gallery
- E-B.83 MVC page Photo Gallery `/view-photo-gallery`: thumbnails, lightbox, delete.
- E-B.84 MVC page Upload `/add-gallery` (Dropzone).
- E-B.85 MVC `SaveUniqueFile` `/EMS/PhotoGallery/SaveUniqueFile` upload, thumbnail, `[EMS].[Event_PhotoGallery]`.
- E-B.86 API `get-photo-gallery` (anonymous) `[EMS].[Event_GetPhotoGallery]` 1.
- E-B.87 API `delete-photo-gallery` 2.

Post-event survey
- E-B.88 MVC page Post Event Survey list `/event-survey` (event and default tabs, share modal).
- E-B.89 MVC page Survey builder `/admin-event-survey`.
- E-B.90 MVC page Survey answers `/event-survey-question-details` (data from Donor API).
- E-B.91 MVC public page `/participant-survey`.
- E-B.92 MVC `/add-post-evaluation` static mock (orphan).
- E-B.93 MVC `SurveyImageUpload` survey picture upload to `EventSurvey\<org>` (and `SaveSuveyImageFile`).
- E-B.94 API `save-admin-event-survey` (POST) `[EMS].[SaveEventSurveyDetails]` 2.
- E-B.95 API `fetch-event-survey` 1 (DataSet).
- E-B.96 API `delete-event-survey` (DELETE) 3 (survey or question).
- E-B.97 API `fetch-admin-event-survey` (POST, anonymous) `[EMS].[FetchEventSurvey]`.
- E-B.98 API `share-event-survey` sends email per recipient.
- E-B.99 API `save-participant-survey` (POST, anonymous) `[EMS].[SaveParticipantSurvey]`.

Support Data (MVC pages)
- E-B.100 MVC `/category-view` (Event Type, Category).
- E-B.101 MVC `/country-view`.
- E-B.102 MVC `/event-type-view`.
- E-B.103 MVC `/locations-view`.
- E-B.104 MVC `/offer-type-view`.
- E-B.105 MVC `/payment-type-view`.
- E-B.106 MVC `/state-view`.
- E-B.107 MVC `/status-view`.
- E-B.108 MVC `/task-category-view`.
- E-B.109 MVC `/ticket-type-view`.

Support Data (API)
- E-B.110 API `get-locations-details`.
- E-B.111 API `save-locations`.
- E-B.112 API `delete-locations`.
- E-B.113 API `get-category-details`.
- E-B.114 API `save-category`.
- E-B.115 API `delete-category`.
- E-B.116 API `get-state-details`.
- E-B.117 API `save-state`.
- E-B.118 API `delete-state`.
- E-B.119 API `get-country-details`.
- E-B.120 API `save-country`.
- E-B.121 API `delete-country`.
- E-B.122 API `get-status-details`.
- E-B.123 API `save-status`.
- E-B.124 API `delete-status`.
- E-B.125 API `get-event-type-details`.
- E-B.126 API `save-event-type`.
- E-B.127 API `delete-event-type`.
- E-B.128 API `get-offer-type-details`.
- E-B.129 API `save-offer-type`.
- E-B.130 API `delete-offer-type`.
- E-B.131 API `get-payment-type-details`.
- E-B.132 API `save-payment-type`.
- E-B.133 API `delete-payment-type`.
- E-B.134 API `get-task-category-details`.
- E-B.135 API `save-task-category`.
- E-B.136 API `delete-task-category`.
- E-B.137 API `get-tickettype-details`.
- E-B.138 API `save-tickettype`.
- E-B.139 API `delete-tickettype`.

Dashboard, calendar, settings, layout
- E-B.140 MVC EMS home dashboard view `Event/Index.cshtml` (route `event-dashboard`, data from `get-event-data`).
- E-B.141 MVC Events Calendar `/calendar-events` + `calendars-data.js`.
- E-B.142 MVC Event Settings page `/event-settings` (feature toggles, part-A controller).
- E-B.143 API `get-event-dashboard-data` `[EMS].[GetDashboardEventsData_V1]` 1.
- E-B.144 API `get-event-data` same 2 (returns DataSet).
- E-B.145 API `get-basic-grid-data` `[EMS].[GetBasicData]` (demo, dead).
- E-B.146 API `ems-access-info` `[EMS].[GetEMSRoleAndAccess]`.
- E-B.147 API `save-event-settings` `[EMS].[SaveEventSettings]` 2.
- E-B.148 API `get-event-settings` 1.
- E-B.149 API `save-registration-settings` `EMS.SaveRegistrationSettings` 2 (consumer is part A).
- E-B.150 API `get-registration-settings` 1.
- E-B.151 Layout `_LayoutEMS.cshtml` + `_ViewStart.cshtml` (session hidden fields, session check, app switcher).
- E-B.152 Menu `_LayoutEMSMenu.cshtml` (main menu, Data Acquisition group).
- E-B.153 Event menu `_GetEventMenuNavaigation.cshtml` (feature flags show/hide).
- E-B.154 Shared partial `_EventInfo.cshtml` (event header, preview link).
- E-B.155 Shared partials `_NoRecords`, `_JsGridFiles`, `_TostUIGridCSS`, `_TostUIGridJs`, `_PageLoader`, `_ViewImports`.
- E-B.156 Orphans: `_LayoutEMS._old.cshtml`, `Event/Index - Old.cshtml`, `EventTest/*` (3 views), `Event/GridView.cshtml` (demo).
- E-B.157 Script `dashboard.js` (checklist widget filter/sort/complete, only calendar and old dashboard).

