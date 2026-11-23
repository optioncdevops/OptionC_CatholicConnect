# Donor phase 5 "Feedback and Donor Surveys" - legacy analysis (facts only)

Date 2026-11-18. Read only: nothing in the legacy source or in any database was changed (SELECT, OBJECT_DEFINITION, sys.* and INFORMATION_SCHEMA only).
Sources:
- `LEG` = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`. `MVC` = `LEG\ECOSystem`, `AREA` = `MVC\Areas\DonorManagement`, `API` = `LEG\ECOSystem.API`, `JS` = `MVC\wwwroot\assets\js\scripts`, `FW` = `LEG\ECOSystem.Framework`.
- `DB` = `optionccom_ed` on the dev server. The definitions of the 20 Donor procedures, 4 functions and 2 views listed in 6.3 were dumped with OBJECT_DEFINITION and read; every module of the database was searched (`sys.sql_modules`) for the `Survey` schema, `Feedback` and the uncalled objects.
- API routes are constants in `API\Models\DMS_CommonVariables.cs` class `DMS_Routings` (feedback: lines 261-263, 302; survey: 265, 365-383). `DMS_FeedbackController` and `DMS_SurveyController` carry `[Authorize]` (JWT, name claim only) and `[EnableCors("AllowOrigin")]` (`DMS_FeedbackController.cs` 21-22, `DMS_SurveyController.cs` 23). **The MVC `FeedbackDetailsController` carries no `[Authorize]`** (`AREA\Controllers\FeedbackDetailsController.cs` 15-17): its pages and its two image-upload actions are anonymous; the pages check the session only in the browser (`CheckUserIDSession()`).
- Every route literal of the phase-5 pages was extracted with a search of the page scripts and views (`feedback-add.js`, `feedback-replied.js`, `Survey.js`, `DonorSurvey.js`, `survey-report.js`, `default-survey-report.js`, `event-donation.js` (post-donation survey), `AREA\Views\FeedbackDetails\*.cshtml`, `AREA\Views\Reports\SurveyReportDetails.cshtml`, `DefaultSurveyReport.cshtml`, `AREA\Views\EndUser\Make_Donation.cshtml`, `MVC\Controllers\LoginController.cs` (survey-link landing)); the result is 6.1.
- No personal data is copied here: counts and organisation / event ids only.

---

## 0. What earlier phases already built (reuse, do not rebuild)

Scripts `Source/Database/Optionccom_ed/001..027` (all applied). Detail: `F_phase4_donor_events_recheck.md`, `.claude/phases/Donor/phase-4-donor-events/PHASE.md`, `API-CONTRACT.md`.

| Object | Script / place | Use in phase 5 |
|---|---|---|
| `Donor.Menu_List` | 003 | Paths already seeded: SuperAdmin 106 `/default-survey` (Default Survey), 108 `/default-survey-report` (Survey Report); Admin 211 `/feedback` (Feedback), 212 `/surveys` (Survey Details), 222 `/survey-report` (Survey Report); Donor 307 `/feedback` (Feedback), 308 `/surveys` (Survey). **Admin 211 and Donor 307 share `/feedback`; Admin 212 and Donor 308 share `/surveys`** (the phase-4 `/events` pattern). No row for Survey Settings (the legacy menu had none either, 1.9). Highest ids in use: SuperAdmin 109, Admin 223, Donor 315. Today these paths show "Coming Soon" (`modules/placeholder`) |
| `Donor.fn_UserOrganization(@UserId)` | 012 | The caller's organisations (home and accepted, not-deleted memberships): the organisation list of Add Feedback |
| `Donor.Event` (legacy ids kept), `Donor.usp_Event_Manage` | 013 | `Survey.SurveyDetails.EventId`, `Survey.DonorAnsweredDetails.EventId` and `Donor.Feedback.EventId` hold the legacy `Event.Events` ids, the same ids as `Donor.Event` |
| `Donor.EventFundRaisingStatus.IsEventSurvey` + `EventSetting/GetSettings`, `SaveSettings` | 024, phase 4 | **The per-event switch Event Survey (1) / Default Survey (0) is stored; no row = 0 (Default).** Phase 5 reads it to decide which survey an event offers (1.7) |
| Visibility rule of a donor's events (`EventDonor`) | 024, phase 4 | "Visible" event: fund-raising, not deleted, not Suspended, of an organisation where the caller is a member with an active licence |
| `Donor.EventShareLink` + `EventShareService` (32 random bytes, Base64Url, only the SHA-256 hash stored; anonymous `Resolve` with one generic 404; `Accept` after sign-in); `/share/:token` page | 026, phase 4 | The pattern for a non-guessable survey link (1.10). No rate limiter exists in the Donor service (phase-4 LOG) |
| `/donation` Make Donation (`modules/giving`, `Giving/GetDonationForm`, `Giving/Donate`) | 020, 021, phase 3 | The legacy post-donation survey (1.7) was moved here from phase 4 (`phase-4-donor-events/PHASE.md` 1.1 "Moved") |
| `IFileHandlerService`, `DonorFilePaths` (folders `DonorProfile`, `OrganizationLogo`, `EventImage`; server-generated names `{id}_{guid}{ext}`), `ImageUploadLimits.MaxBytes` = 1 MB (`DonorLimits.cs` 149) | phases 1, 2 | Survey images (1.11). Legacy image files were not copied in phase 2 (owner decision 4) |
| `IExcelWorkbookService` (BSoft.XlsxForge) | phase 1 (import) | Server XLSX export of the survey report (decision EV11) |
| Mail off ("would send" log) | phase 0 | Survey share mail (1.10) |
| **Event-service objects in `optionccom_ed`**: `dbo.Survey`, `dbo.SurveyQuestion`, `dbo.SurveyOption`, `dbo.SurveyResponse`, `dbo.SurveyAnswer` (0 rows each), `dbo.usp_Survey_Manage`, `Event.SurveyInvitation`, `Event.usp_EventSurvey_Manage` | `Source/Database/2.Script/114_dbo_Survey_LegacyED.sql`, `115_Event_Survey_LegacyED.sql` (created 2026-11-16 by Event phase 9) | Not Donor's: `dbo.Survey` has `FK_Survey_Event` to the Event service's `dbo.Event` (not `Donor.Event`) and per-organisation default surveys; its header says Donor "may reuse this engine later". Donor is a separate system (owner 2026-11-14); see 1.3 |

**Not built anywhere yet**: any read or write of `Donor.Feedback` or of the `Survey` schema; any survey or feedback endpoint or page.

---

## 1. Items

### 1.1 D-B.10 Add Feedback (`feedback-add`, Donor)

**Screen** `AREA\Views\FeedbackDetails\AddFeedback.cshtml` (151 lines; route `feedback-add`, `FeedbackDetailsController.AddFeedback` 27-31; heading "Add Feedback", 49; tabs "Add Feedback" and "FAQ" (`href="~/faq"`, the static page of D-B.12), 55-60), JS `JS\pages\feedback-add.js` (180 lines), rules `JS\validation\add-feedback.js`. Menu: Donor "Feedback" (`_LayoutMenu.cshtml` 199).

| Label | Control | Rule | Source |
|---|---|---|---|
| Organization's * | `ddlOrganization` select2, first option "(Select)" value '' | required (jQuery validate) | `getfeedback-donor` ActionId 1, Table2 (OrgName "Name (id)", OrgID) |
| Events | `ddlEvents` select2, first option "(Select)" value -1 | optional | `getfeedback-donor` ActionId 2 with `OrgId` (reloaded on organisation change, only when the id >= 0) |
| Feedback Type | `ddlFeedbackType` select2, options 1 Appreciation, 2 Improvement, 3 Positive notes (no empty option: 1 is preselected) | none | static |
| Feedback description * | `txtfeedback` textarea 8 rows | required; truncated to 500 on keyup, counter "You have N characters remaining" (red at <= 25) | |
| Buttons | Save (`SaveFeedback()`), Cancel (`/user-dashboard`) | | |

- **Save** (feedback-add.js 21-54): GET `savefeedback-donor` `{ ActionId 1, DonorId = Login_UserId, Feedback, Feedbacktype, OrgId, EventId }` (`DMS_FeedbackController.SaveFeedbackByDonor` 47-73, `ExecuteCommandAsync` of `[Donor].[GetFeedbackOnDonor]`). "200" -> toast "Saved Successfully." (title "Feedback"), the four fields cleared (type and event set to '' so a second save without choosing sends an empty type, bound to 0), list reloaded after 1 s and the organisation's accordion opened; else "Saved Failed." (error).
- **Procedure** `Donor.GetFeedbackOnDonor` ActionId 1: when `@FeedBack <> ''` INSERT `Donor.Feedback (DonorId, FeedbackTypeId, PostedOn = GETDATE(), PostedTime = time of GETDATE(), FeedBack, OrgId, EventId)` (no check of the organisation, the event, the type or the length; `EventId -1` stored as given); then three result sets: T0 per organisation of the caller (accepted `Ref_DonorDetails` rows **without the IsDeleted test** + the home `UserDetails.OrgId`, joined to `dbo.Organizations`) OrgName, OrgID, TotalFeedback, Responded (the `LEFT JOIN` is turned into an inner join by `WHERE F.DonorId = @DonorId`, so organisations without feedback are missing); T1 every feedback of the caller, newest first: FeedbackId, OrganizationName, EventName (**from `Event.Events`**), FeedBackType text (`CASE 1 Appreciation, 2 Improvement, ELSE 'Positive notes'`: type 0 shows "Positive notes"), FeedBack, RespondedBy "Last, First", PostedOn `MM/dd/yyyy hh:mm tt`, Response, RespondedOn `MM/dd/yyyy`, OrgID; T2 the organisation list (same set as T0 without counts). ActionId 2: `SELECT EventId, EventName FROM Event.Events WHERE OrganizationID = @OrgId AND IsFundRaisingEvent = 1` (deleted and any status included), by name.
- **List** (`GetFeedbackonDonor`, 55-145): "Feedback List" (102); one accordion per T0 organisation, header "OrgName  Responded/Total"; per feedback "{Type} added by {session UserName} on {PostedOn}", Event (when set), Feedback, then Reply + "Replied by {RespondedBy} on {RespondedOn}" or "Reply yet to come."; empty -> "No feedback found." Texts concatenated into HTML unencoded.
- The API takes `DonorId` and `OrgId` from the query string (any signed-in user can post as anyone to any organisation); state change through GET.

Data (2026-11-18): `Donor.Feedback` 4 rows (organisations 1007, 1012, 1030, 20001; 3 of the 4 organisations are not in `dbo.Organizations`), types 1: 2 rows, 2: 2 rows, none replied, one row with `EventId -1`, three with 0 / NULL, posted 2023-07-07 to 2024-01-12, longest text 21 characters.

### 1.2 D-B.11 Feedback replies (`feedback-reply`, Admin)

**Screen** `AREA\Views\FeedbackDetails\RepliedFeedbackbyAdmin.cshtml` (190 lines; route `feedback-reply`, `FeedbackDetailsController.RepliedFeedbackbyAdmin` 37-41; heading "Feedback", 61), JS `JS\pages\feedback-replied.js` (307 lines), rules `JS\validation\feedback-replied.js` (`txtreplyfeedback` required). Menu: Admin "Feedback" (`_LayoutMenu.cshtml` 135).

| Filter | Control | Values |
|---|---|---|
| Donor list | `ddlDonors` | All (-1) + the donors who ever posted feedback to the organisation (Table3, "Last, First") |
| Events | `ddlEvents` | All (-1) + the organisation's fund-raising `Event.Events` (Table1) |
| Feedback Type | `ddlFeedbackType` | All (-1), 1 Appreciation, 2 Improvement, 3 Positive notes |
| Start Date, End Date | pickadate `mm/dd/yyyy`; both set to today when the pickers start; Start Date's close moves End Date forward | client check "End Date can not be less than Start Date." (warning, title "Feedback", 239) |
| Button | Filter (`GetFeedbackonAdmin()`) | |

- **Load** (document ready, 180-189, before the pickers exist, so both dates are ''): GET `getfeedback-donoradmin` `{ DonorId, OrganizationId = Login_OrgId, EventId, FeedbackTypeId, StartDate, EndDate }` (`GetFeedbackByDonorAdmin` 115-141; dates typed `Date`) -> `Donor.GetFeedbackOnDonorAdmin`: with both dates empty `@Default_StartDate = @Default_EndDate = today`; T0 donor summary (DonorId, "Last, First", TotalFeedback, Responded) filtered by organisation, event, donor, type and the **raw** dates (no date filter when empty); T1 the organisation's fund-raising events (deleted included); T2 the feedback rows filtered by the same, but by the **default** dates (today when empty), ordered by donor then newest: DonorId, FeedbackId, EventName, FeedBackType, FeedBack, PostedBy, PostedOn, Response, RespondedOn (**built from PostedOn and PostedTime, not RespondedOn**), RespondedBy; T3 donor picker; T4 the default dates (today) or ''. So the first view shows the all-time count per donor and only today's feedback rows.
- **Display**: Donor All -> a collapsible card per T0 donor ("Name  Responded/Total") with its T2 rows: "{Type} added by {PostedBy} on {PostedOn}", Event, Feedback; unanswered -> a reply icon that shows a textarea (500 characters, counter) and a Reply button; answered -> "Replied by {RespondedBy} on {RespondedOn}" and Response. One donor selected -> the same for that donor, but "added by" shows the **signed-in Admin's name** (`sessionStorage UserName`, 136). Empty -> "No feedback found."
- **Reply** (`SaveResponse`, 277-307): GET `savefeedback-donoradmin` `{ RespondedBy = Login_UserId, ResponseByAdmin, FeedbackId }` (`SaveFeedbackByAdmin` 150-173) -> **the read procedure** `Donor.GetFeedbackOnDonorAdmin` with `@ResponseByAdmin <> ''`: `UPDATE Donor.Feedback SET Response, RespondedOn = GETDATE(), RespondedBy WHERE FeedbackId` (no organisation check, no "already replied" check, no length check; `RespondedBy` passed as varchar), then the five read sets. "200" -> "Replied Successfully." (success, title "Feedback"), reload after 1 s; else "Replied Failed.".
- The UI offers a reply only on unanswered feedback; the server accepts any number of replies (the last one wins).

### 1.3 The legacy survey model (shared by 1.4 to 1.10)

- **Tables** (all in the `Survey` schema, reused by the Donor procedures): `Survey.SurveyDetails` (one row per survey: OrgId, SurveyTitle, ImageName, CreatedBy, CreatedOn, StatusId, IsDeleted, EventId, IsDefault, EMSEventId), `Survey.QuestionDetails` (SurveyId, Question, QuestionType 1 Textbox / 2 Single Choice / 3 Multiple Choice stored as varchar, QuestionOptions = the option texts joined with `$`, IsDeleted, SortOrder), `Survey.DonorAnsweredDetails` (one row per donor, event and question: DonorId, EventId, QuestionId, Answer varchar(100): the text, or **the 1-based option positions joined with `$`**, IsDeleted, EMSEventId, ParticipantId). No response header, no answer date, no key other than the identity, no foreign key.
- **Kinds of survey**: an **event survey** (IsDefault 0, OrgId and EventId of a Donor event), the **default survey** (IsDefault 1, OrgId 0, EventId 0; one row exists; edited by the SuperAdmin; offered for any organisation's event whose switch says Default), and **EMS event surveys** (EMSEventId set: written by the legacy EMS procedures `EMS.SaveEventSurveyDetails`, `EMS.FetchEventSurvey`, `EMS.GetEventSurveyResult` of the Event Management area, which share these tables; their answers carry EMSEventId / ParticipantId).
- **Options never change in place**: the save procedure (1.5) replaces a question whose text, type or options changed by a new row (soft-deleting the old one when it has answers, deleting it otherwise), so the positions stored in an answer always match the options of the question id it points to. Positional answers are therefore convertible to option ids exactly.
- **Which survey an event offers** (`Donor.GetSurveyQuestionDetails`, the only answering read that is reached): `IsEventSurvey` of `Donor.EventFundRaisingStatus` for the event (no row -> NULL -> default): 1 -> the questions of the live surveys with `EventId = @EventId`; else -> the questions of every live `IsDefault = 1` survey. No organisation, licence, membership or "already answered" check; the organisation-level `Survey.SurveySetting` is not read (1.9).

Data (2026-11-18):

| Rows | Event surveys (Donor) | Default survey | EMS surveys |
|---|---|---|---|
| `Survey.SurveyDetails` 65 | 13 live in 4 organisations (10 of them in organisation 8931, which is not in `dbo.Organizations`); 6 point at an event that is not in `Donor.Event`, 6 at an event of another organisation, 2 at a deleted event; no event has two live surveys; 1 has an image name; all StatusId 0 | 1 live (OrgId 0, EventId 0) | 22 live + 29 deleted |
| `Survey.QuestionDetails` 184 | 25 live + 9 deleted (live: 16 text, 8 single, 1 multiple; 2 to 4 options; longest question 65, longest option 15 characters; no duplicate or empty option; 4 question texts contain a comma) | (included left) | 110 live + 3 deleted; 37 more questions belong to surveys that no longer exist (hard deletes) |
| `Survey.DonorAnsweredDetails` 94 | 15 rows by 3 donors, all to the default survey, events 8, 15, 18, 43 (answers by type: 3 text, 6 single, 6 multiple; no answer beyond its option count); 2 (donor, question, event) triples answered twice | (included left) | 79 rows (EventId 0, participant ids in DonorId, 19 on deleted questions) |

### 1.4 D-B.13 Survey Details list (`survey`, Admin)

**Screen** `AREA\Views\FeedbackDetails\Survey.cshtml` (790 lines; route `survey`, `FeedbackDetailsController.Survey(defaultsurvey)` 42-47; heading "Survey Details", 327; tabs "Survey" and "Default Survey", 335-340; note "Basic Information: Survey Details / Surveys once responded cannot be deleted.", 350-352). Menu: Admin "Survey Details" (`_LayoutMenu.cshtml` 136).
- **Load**: GET `fetch-survey-details?OrgId={Login_OrgId}` (`FetchSurveyDetails` 266-290) -> `Donor.GetSurveyDetails`: T0 the organisation's live non-default surveys (SurveyId, SurveyTitle, ImageName, StatusId, QuestionCount, EventName **from `Event.Events`**, EventId, AnsweredCount = `Donor.SurveyDonoransweredCount` = number of answer rows, not of respondents); T1 per event of the organisation that has answers to the default survey: EventId, SurveyId, SurveyTitle, ImageName, EventName.
- **Survey tab**: a "Create Survey" card first (`/admin-survey?Surveyheader=Create Survey`), then a card per survey: image (`{DocBaseURL}/Attachment/EcoSystem/Survey/{orgid}/{ImageName}` or `/images/no-image-available.jpg`), a Draft tag when StatusId 1, Survey Title, Event Name; Edit (`/admin-survey?SurveyId&Title&ImageName&Surveyheader=Edit Survey`, values not encoded); Delete only when AnsweredCount 0 (SweetAlert "Are you sure to delete the Survey?" -> GET `delete-survey-details?SurveyId` -> toast "Deleted Successfully." title "Survey Details", reload); View (`survey-question-details?SurveyId&Isdefault=2`). No paging (all cards).
- **Default Survey tab**: a card per (default survey, event) with View (`survey-question-details?SurveyId&EventId&Isdefault=1`); empty -> "No Survey found.".
- **Delete** (`DeleteSurveyDetails` 322-348, GET) -> inline `DELETE FROM [Survey].[SurveyDetails] WHERE SurveyId = {SurveyId}`: hard delete, no organisation check, no answered check (the rule is in the browser only); the questions stay as orphans (37 in the data).
- **Share modal** "Send Survey" (381-...; dual list box of donors and groups) and `LoadShareModal` exist, but no control opens the modal: see 1.10.

### 1.5 D-B.14 Create / Edit Survey (`admin-survey`, Admin)

**Screen** `AREA\Views\FeedbackDetails\AdminSurvey.cshtml` (428 lines; route `admin-survey`, `FeedbackDetailsController.AdminSurvey(surveyType, SurveyId, Title, ImageName, Surveyheader)` 48-57, values put into TempData and written raw into JavaScript strings, 387-411), JS `JS\pages\Survey.js` (330 lines), rules `JS\validation\survey-validation.js`. Heading = the `Surveyheader` query text ("Create Survey" / "Edit Survey").

| Label | Control | Rule |
|---|---|---|
| (image) | `imageUpload` file, preview | optional; client: extension jpg / jpeg / gif / png ("Please upload only image file.", title "Image"), name <= 100 ("Image Name should be within 100 characters.") |
| Survey Title * | `txtSurveyTitle` maxlength 100 | required |
| Events * | `ddlevents` select2, "(Select)" 0 | > 0 enables Save; edit mode: the survey's event, disabled |
| Questions * | repeater `dvQuestion{n}`; first block has no delete icon | text required ("This field is required."), maxlength 200 |
| Question type | `Questionstype`: 1 Textbox, 2 Single Choice, 3 Multiple Choice | |
| Options (types 2, 3) | **four inputs**: options 1 and 2 required (maxlength 100), options 3 and 4 optional and removable (no maxlength) | duplicate (case-insensitive) -> "This option already exist." |
| Buttons | Add Question (refused with "Please fill the question." while an error label exists), Save (`SaveSurveyImageFile(0)`, disabled until a title is typed), Cancel (`/survey`); "Save as draft" commented out (245) | |

- **Load**: POST `fetch-admin-survey` `{ SurveyId, OrgId, Isdefaultsurvey false }` (`FetchAdminSurvey` 165-201) -> `Donor.FetchAdminSurvey` (ActionId 0): T0 the survey's live questions (QuestionId, QuestionName, OptionType, Options, ImageName, SurveyTitle, EventId, EventName from `Event.Events`), by SortOrder; T1 the event picker: `Event.Events` of the organisation, fund-raising, `Status IN (2, 5, 7)` (codes of `Event.EventStatus` 2 Published, 5 Active, 7 Completed, while the stored codes are `EMS.Status` 1 Planning, 2 Active, 3 Completed, 4 Suspended: only stored Active matches), no deleted test, **not already used by any live survey of any organisation**, by name.
- **Save** (`SaveSurveyImageFile` 345-380 -> `CESurveyName` -> `SaveQuestion`): (1) when a file is chosen, POST `/DonorManagement/FeedbackDetails/SurveyImageUpload` (1.11); (2) GET `check-exist-survey` `{ SurveyId, SurveyTitle, OrgId }` (`CheckExistSurveyName` 476-498 -> **inline SQL with the title concatenated**: `... WHERE SurveyTitle = '{title}' AND IsDeleted = 0 AND OrgId = {OrgId} [AND SurveyId <> {id}]`; answers true when the title is free); false -> "Already Exist Survey Title." (warning, title "Add Survey Details"); (3) loop `i = 1 .. count of .Question` over `#dvQuestion{i}` (a deleted middle block leaves a gap, so a later question is skipped and a missing one read empty) building `{ QuestionId, QuestionName, InputType, Options (non-empty inputs joined with $), SortOrder = i }`; (4) POST `save-admin-survey` (form) `{ SurveyId, SurveyXml (the JSON array), SurveyTitle, OrgId, CreatedBy = Login_UserId, ImageName, StatusId 0, EventId, Isdefaultsurvey false }` (`SaveAdminSurvey` 126-162: `JsonConvert.DeserializeXmlNode` outside the try) -> `Donor.SaveSurveyDetails`. "200" -> "Saved Successfully." / "Updated Successfully." (title "Survey"), `survey` after 3 s; else "Unable to save.".
- **`Donor.SaveSurveyDetails`**: new survey (SurveyId 0) -> INSERT `Survey.SurveyDetails (OrgId, SurveyTitle, ImageName, CreatedBy, CreatedOn = GETDATE(), StatusId, EventId, IsDefault)`, `@@IDENTITY`, INSERT every question (no transaction, no uniqueness or event check). Existing survey -> UPDATE ImageName and SurveyTitle only (EventId and StatusId ignored); the loop meant to remove questions no longer sent is dead (`WHILE ... <> NULL` is never true, and it uses the wrong variable); then per question (pipe-joined strings popped with `dbo.System_PopString`, so a `|` in a question breaks the pairing): unchanged -> SortOrder updated; changed and answered -> old row IsDeleted 1 + new row; changed and unanswered -> DELETE + new row; new -> INSERT.
- **Question delete** (`DeleteQuestions`, Survey.js 20-27): confirmation "Are you sure to delete the question?" then, for a saved question, GET `delete-survey-details?QuestionId` immediately (before Save) -> `Donor.DeleteSurveyQuestion`: answered -> IsDeleted 1, else DELETE. Toast "Deleted Successfully." (title "Survey Question") on success **and on failure** (type error).
- **Business rules (legacy)**: title unique per organisation among live surveys (browser-side call only); one live survey per event (picker only); a survey with answers cannot be deleted (browser only); options 2 to 4.

### 1.6 D-B.15 Default Survey editor and report (SuperAdmin)

- **Editor** `AREA\Views\FeedbackDetails\DefaultSurvey.cshtml` (386 lines; route `default-survey`, `FeedbackDetailsController.DefaultSurvey` 206; heading "Default Survey", 82). Menu: SuperAdmin "Default Survey" (`_LayoutMenu.cshtml` 79; SuperAdmin dashboard button, `SuperAdminDashboard.cshtml` 121). Same editor as 1.5 with `Isdefaultsurvey = true` (248): no event field, question maxlength **150** (137) instead of 200, no duplicate-title check, OrgId 0 and EventId 0 on save, image through `DefaultSurveyImageUpload` into `Attachment\EcoSystem\DefaultSurvey\`; the API base URL and **the session JWT are rendered into hidden inputs** `txtApiUrl`, `txtToken` (237-238). Load: `fetch-admin-survey` with Isdefaultsurvey true -> `FetchAdminSurvey` returns the questions of **every** live IsDefault survey, ordered by survey then SortOrder; the page takes the SurveyId of the first row (so a second default survey would be merged into one editor). After save the page reloads.
- **Report** `AREA\Views\Reports\DefaultSurveyReport.cshtml` (125 lines; route `default-survey-report`, `ReportsController.DefaultSurveyReport` 76; title "Default Survey Report", heading "Survey Answered Details", 63). Menu: SuperAdmin "Reports > Survey Report" (`_LayoutMenu.cshtml` 87). JS `default-survey-report.js` (353 lines): GET `fetch-default-survey-report` (no parameter) -> `Donor.FetchDefaultSurveyReportDetails`: every row of the view `Donor.SurveyAnsweredDetails` with IsDefault 1, with Percentage (`Donor.SurveyDonoransweredPercentage`, HTML text built in SQL) and AnsweredCount (`Donor.SurveyQuestionAnsweredCount`), EventName from `Event.Events`, all organisations, by event then SortOrder. Rendered per (survey, event): "Survey Title:", "Event Name:", table Sno / Question / Answered Count / "Option - Answered Count (Percentage)", then per question an Options filter (`fetch-options-values`) and a Name / Answer table. Exports Print, Excel, Word (client HTML, `page.Exports`).

### 1.7 D-B.16 Donor survey pages and the post-donation survey (answering)

- **Donor list** `AREA\Views\FeedbackDetails\DonorSurveyDetails.cshtml` (449 lines; route `donor-survey-details`; heading "Donor Survey"). Menu: Donor "Survey" (`_LayoutMenu.cshtml` 200). GET `fetch-donor-survey?DonorId={Login_UserId}` (`FetchDonorSurvey` 376-399) -> `Donor.FetchSurveyQuestions` (`@DonorId > 0`): the distinct (EventId, SurveyId, ImageName, SurveyTitle, EventName from `Event.Events`) **the donor has already answered** (live surveys). Cards: image read from the **viewer's** organisation folder (`Login_OrgId`, not the survey's), Survey Title, Event Name, View (`/donor-survey?ViewSurveyId&EventId`). Empty -> "You don't have any survey at this moment" + "Back to Home" (`/user-dashboard`). The list never shows a survey still to answer.
- **Donor view / answer page** `AREA\Views\FeedbackDetails\DonorSurvey.cshtml` (129 lines; route `donor-survey`, `FeedbackDetailsController.DonorSurvey(surveyType, SurveyId, ViewSurveyId, EventId)` 58-66; heading "Survey"), JS `JS\pages\DonorSurvey.js` (239 lines). With `ViewSurveyId`: POST `fetch-donor-view-survey` `{ SurveyId, DonorId, EventId }` (`FetchDonorViewSurvey` 205-229) -> `Donor.FetchAdminSurvey` ActionId 1: the questions of the survey with the donor's answer for that event (deleted questions included), rendered read-only, Save hidden. **The answer mode is commented out** (`DonorSurvey.cshtml` the `FetchAdminSurvey` call; and `DonorSurvey.js` 83 reads `Table1`, while the procedure it reaches returns one table): the page can only display. Its Save (`SaveQuestion`, 3-67) would POST `save-donor-survey` without `EventId` (stored 0), with a module-level list never cleared.
- **Post-donation survey** (the only working answer path; `Make_Donation.cshtml` 585-626, `JS\pages\event-donation.js` 796-960): after a payment the "Payment Details" modal (`mdPaymentref`) is shown; **closing it** (`#mdclose`) calls POST `fetch-admin-survey` `{ UserId, EventId }` -> `FetchAdminSurvey` with `UserId > 0` -> `Donor.GetSurveyQuestionDetails(@EventId)` (1.3 rule). When questions come back, the modal "Survey" opens: the title, then per question a text input (maxlength 100), radios (value = position) or checkboxes (value = position); buttons Submit and Skip (Skip -> `event`). Submit keeps only answered questions; none -> "Please answer any one question." (warning, title "Survey"); POST `save-donor-survey` `{ SurveyXml [{ SurveId, QuestionId, Answer }], DonorId = Login_UserId, EventId }` (`SaveSurveyResult` 231-261) -> `Donor.SaveSurveyResult`: INSERT one `Survey.DonorAnsweredDetails` row per item (no check of question, survey, event, donor or earlier answers). "200" -> "Saved Successfully." (title "Survey"), `event` after 3 s; else "Unable to save.". The same donor donating again is asked again and stores a second set.
- `get-event-info` (phase 3) also returns `Isdefault`, `Isevent` (organisation setting) and `IsEventSurvey`; the page stores them in `localStorage` (event-donation.js 465-467) and nothing reads them.
- Survey link landing (1.10): `LoginController` 430-432 redirects to `DonorSurvey` with `SurveyId` (not `ViewSurveyId`), which renders nothing (answer mode commented out).

### 1.8 D-B.17 Survey Answered Details and Survey Report (Admin)

- **Answered details** `AREA\Views\FeedbackDetails\SurveyQuestionDetails.cshtml` (271 lines; route `survey-question-details`, `FeedbackDetailsController.SurveyQuestionDetails(SurveyId, EventId, Isdefault)` 69-70; heading "Survey Answered Details"). GET `get-survey-questions?SurveyId&EventId` (`GetSurveyQuestions` 500-521) -> **inline** `SELECT * FROM Donor.SurveyAnsweredDetails WHERE SurveyId = {n} AND (CASE WHEN IsDefault = 1 THEN (EventId = {n}) ELSE 1 END) = 1` (integers, not injectable; **no organisation check**, deleted questions included). The view gives per question (and event) the answering donor ids, names ("Last First") and answers as **comma-joined strings** (`STUFF ... FOR XML PATH`). Per question: number, question, table Name / Answer (text, or the options with the chosen ones checked); no answer -> "No data available in table". Back -> `/survey?defaultsurvey={Isdefault}`. A modal "Donor List" and `ListAnsweredDonorsDetails` are unused.
- **Survey report** `AREA\Views\Reports\SurveyReportDetails.cshtml` (145 lines; route `survey-report`, `ReportsController.SurveyReportDetails` 73; title "Survey Answered Details", heading "Survey Report"), JS `JS\pages\survey-report.js` (472 lines). Menu: Admin "Reports > Survey Report" (`_LayoutMenu.cshtml` 166). Filters: Survey Name (All -1 + the organisation's surveys), Question Name (All -1 + the questions of the chosen survey). GET `fetch-survey-report` `{ SurveyId, QuestionId, OrgId }` (`FetchSurveyReport` 580-608) -> `Donor.FetchSurveyReportDetails`: T0 the view rows of the organisation's non-default surveys (filters by `CASE`, not SARGable) with Percentage and AnsweredCount (functions of 1.6); T1 `SELECT *` of the organisation's surveys **including deleted ones**; T2 `SELECT *` of the chosen survey's questions (deleted included). Rendered per survey: "Survey Title:", "Event Name:", table Sno / Question / Answered Count / "Option - Answered Percentage", then per question an Options select (All + options) that calls GET `fetch-options-values?QuestionId&Optionvalue` (`FetchOptionsValues` 293-318, synchronous) -> `Donor.SurveyOptionBasedValuesGet`: the answers of the question that contain the option (split by `$`), with UserName (**no organisation check**); and a Name / Answer table. The multiple-choice renderer reuses the loop variable `l` of the donor loop (survey-report.js 92 and 135), so after the first donor the remaining donors of that question are skipped. Exports Print, Excel, Word (client HTML).
- **Percentage** (`Donor.SurveyDonoransweredPercentage`): cursors over `dbo.SplitString`; counts only positions 1 to 4; integer division; returns HTML (`<b>`, `<br/>`) built in SQL. AnsweredCount counts answer rows of the question and event.

### 1.9 D-B.18 Survey Settings (`survey-setting`, Admin)

**Screen** `AREA\Views\FeedbackDetails\SurveySetting.cshtml` (273 lines; route `survey-setting`, `FeedbackDetailsController.SurveySetting` 204; heading "Survey Settings"). **No menu entry and no link anywhere in `MVC`** (search of `href`, `_Layout*Menu.cshtml`); reachable only by typing the address.
- **Load**: GET `save-survey-setting?OrgId` first (a state-changing GET: `Donor.Savesurveysetting` inserts `(OrgId, Isdefault 0, Isevent 0, Isdeleted 0)` when the organisation has no row), then GET `fetch-survey-setting?OrgId&ActionId=1` (the same procedure; ActionId > 0 selects the row).
- **Grid**: "Survey" / "Survey Settings": rows "Default Survey" and "Event Survey", each a switch (`Enable` / `Disable` labels). As in the phase-4 Event Settings page, a checked switch hides its left label ("Enable") and shows "Disable"; the switch is checked when the stored value is 0 and sends 0 when checked. **Stored meaning: 1 = enabled, 0 = disabled**; the row created on load (0, 0) means both disabled.
- **Update**: the browser accepts only exactly one enabled ("enable any one.", warning, title "Survey Settings"); GET `save-survey-setting` `{ OrgId, Id, Isdefault, Isevent }` -> UPDATE when one value > 0. "200" -> "Updated Successfully." / "Updated Failed.". Cancel -> `/admin-dashboard?Name=Admin`.
- **Effect: none.** No procedure reads `Survey.SurveySetting` except `Donor.Savesurveysetting` itself and `Donor.GetEventInfo` (phase 3), whose values the donation page puts in `localStorage` unread (1.7). The survey offered for an event depends only on the per-event switch (1.3).
- Data: 1 row (organisation 8931, which is not in `dbo.Organizations`; Isdefault 0, Isevent 0).

### 1.10 D-B.19 Survey sharing (`share-survey`)

- **UI**: the modal "Send Survey" of `Survey.cshtml` (381-...; dual list box `ddlDonors`, button `btnsharesurvey`) is filled by GET `fetch-survey-sharedetails?OrgId&SurveyId` (`FetchSurveyShareDetails` 350-374 -> `Donor.ShareSurveyDonorList`: donors whose home organisation is `@OrgId`, not deleted, DMS access, role not SuperAdmin, in `Donor.GetDonorsByOrganization`, not yet shared this survey ("Last,First", UserId, Email); groups with a member among them, not deleted, not yet shared) and sent by GET `share-survey`. **No control opens the modal** in the current card layout (the older `Survey_bkp.cshtml`, not routed, still had it). The prototype page `ShareSurvey-Details` (D-B.12, dropped) calls a non-existing `send-survey` route.
- **API** `ShareSurvey` (402-474, GET): `Donors` = CSV of `userId$email` items and `-groupId` items; `Url`, `SurveyName`, `ImageName`, `OrgId` from the client -> `Donor.FetchShareSurveyDonorList`: the e-mails of the joined, subscribed members of the groups not yet shared + the given e-mails; INSERT `Survey.GroupSurveySharedDetails` per group and `Survey.DonorSurveySharedDetails` per e-mail that has an account; returns the e-mails. Mail subject "DMS Survey", body "Dear Donor, This email contains a link to our most recent survey {SurveyName} ..." with the image (or a hosted "no image" picture) and the link `{Url}Login/index?SurveyId={id} &SharedOn={short date}&IsDMSAccess=1` (ids in clear, stray space, client `Url` and `SurveyName` inserted unencoded); one `MailService.SendMail` per address; answers the result of the last send.
- **Landing**: `Login/Index` keeps `SurveyId`; after sign-in `IsDirectlanding` is set (`Index.cshtml` 1499-1501) and `LoginController` 430-432 redirects to `DonorSurvey?SurveyId`, which renders nothing (1.7). So sharing never led to an answer.
- `Survey.DonorSurveySharedDetails` (DonorId, SurveyId, IsRead, IsDeleted) and `Survey.GroupSurveySharedDetails` (SurveyId, GroupId, IsDeleted): 0 rows each. `Donor.SurveySharedDonorCount` has no caller.

### 1.11 Survey images

- Upload actions of the anonymous MVC controller (`FeedbackDetailsController.cs` 75-202): `SurveyImageUpload` -> `SaveSuveyImageFile` writes `{StaticFilePath}\Attachment\EcoSystem\Survey\{Session OrgId}\{client name}_{DateTime.Now text with / -> _ and : removed}{client extension}`; `DefaultSurveyImageUpload` -> `DefaultSaveSuveyImageFile` writes into `...\DefaultSurvey\`. No extension, type, size or name check on the server; both helper methods are public (routable as actions); errors swallowed (an empty name is returned).
- Pages load the file straight from the document web root (`{DocBaseURL}/Attachment/EcoSystem/Survey/{orgid}/{name}`). Legacy files were not copied to the new store (phase 2, owner decision 4); 1 live Donor survey has an image name.

### 1.12 Cross-phase links found

- Post-donation survey on Make Donation (phase 3 `/donation`): moved here by phase 4.
- Per-event Event / Default survey switch: phase 4 `EventSetting` (stored, read here).
- Donor dashboard and Admin dashboard: no survey or feedback widget found in `Donor.FetchDonorDashboardDetails` / `Donor.GetAdminDashboardDetails` (search of the two definitions for `Survey` and `Feedback`: none). `EndUserDashboard.cshtml` 343-358 has a modal "Send FeedBack" with a 100-character textarea and no submit handler (static).
- Reports phase 6: the survey reports are in this phase (D-B.17, D-B.15), not in phase 6.

---

## 2. Tables

Notation: type(length), NN = NOT NULL, DF = default. Rows from `sys.partitions` on 2026-11-18. No table below has a foreign key, a trigger or a check constraint; the only index of each is its clustered primary key.

| Table (rows) | Columns | Keys | Phase-5 role |
|---|---|---|---|
| `Donor.Feedback` (4) | FeedbackId int IDENTITY NN; DonorId int NN; FeedbackTypeId int NN (1 Appreciation, 2 Improvement, 3 Positive notes); PostedOn date; FeedBack varchar(2000) NN; RespondedOn datetime; RespondedBy int; Response varchar(2000); OrgId int; EventId int; PostedTime time | PK | feedback and reply |
| `Survey.SurveyDetails` (65) | SurveyId int IDENTITY NN; OrgId int NN; SurveyTitle varchar(100) NN; ImageName varchar(100); CreatedBy int NN; CreatedOn datetime; StatusId smallint DF 0; IsDeleted bit DF 0; EventId int DF 0; IsDefault bit DF 0; EMSEventId int | PK | survey header (Donor and EMS rows) |
| `Survey.QuestionDetails` (184) | QuestionId int IDENTITY NN; SurveyId int NN; Question varchar(250); QuestionType varchar(100) ('1' to '3'; one NULL and one '' row); QuestionOptions nvarchar(1000) NN (texts joined with `$`); IsDeleted bit DF 0; SortOrder int NN DF 0 | PK | questions |
| `Survey.DonorAnsweredDetails` (94) | AnswerId int IDENTITY NN; QuestionId int NN; DonorId int NN; Answer varchar(100) NN (text or positions joined with `$`); IsDeleted bit DF 0; EventId int DF 0; EMSEventId int; ParticipantId int | PK | answers (Donor and EMS rows) |
| `Survey.SurveySetting` (1) | Id int IDENTITY NN; OrgId int; Isdefault int; Isevent int (1 enabled, 0 disabled); Isdeleted int | PK (no unique OrgId) | organisation switches (1.9) |
| `Survey.DonorSurveySharedDetails` (0) | DonorSId int IDENTITY NN; SurveyId int NN; DonorId int NN; IsRead bit DF 0; IsDeleted bit DF 0 | PK | survey shared to a donor (1.10) |
| `Survey.GroupSurveySharedDetails` (0) | GroupSId int IDENTITY NN; SurveyId int NN; GroupId int NN; IsDeleted bit DF 0 | PK | survey shared to a group (1.10) |
| `Donor.EventFundRaisingStatus` (8) | (phase 4) IsEventSurvey int DF 0: 0 on 6 rows, 1 on 2 (events 26, 27; neither has a live survey) | PK, `UX_EventFundRaisingStatus_OrgId_EventId` (024) | per-event survey switch |
| Dead (0 rows, no writer reached) | `Survey.DefaultSurveyQuestionDetails` (QuestionId IDENTITY, Question varchar(150), QuestionOptions varchar(150), Isdeleted; read only by the uncalled `fetch-default-survey`), `Donor.DonorSurvey` (written only by the uncalled `Donor.SaveAdminSurvey`), `Donor.SurveyResult` (no writer) | PK | leave |
| Read, built earlier | `Donor.Event` (72), `dbo.UserDetails` (575), `dbo.Organizations` (105), `Donor.Ref_DonorDetails`, `Donor.GroupsDetails` (24), `Donor.DonorGroupMembers` (59), `Donor.Menu_List` | | names, membership, groups, menu |
| Legacy readers replaced | `Event.Events` (event names and pickers of every legacy procedure above) | | replaced by `Donor.Event` (013) |
| Event service (not Donor) | `dbo.Survey`, `dbo.SurveyQuestion`, `dbo.SurveyOption`, `dbo.SurveyResponse`, `dbo.SurveyAnswer` (0 rows each), `Event.SurveyInvitation` (0) | FK to `dbo.Event` / `dbo.Organizations` | not used (0) |

---

## 3. Defects and security holes

| # | Finding (evidence) |
|---|---|
| 1 | Every id comes from the request on the JWT routes: `DonorId` (`savefeedback-donor`, `getfeedback-donor`, `fetch-donor-survey`, `fetch-donor-view-survey`, `save-donor-survey`, `fetch-admin-survey` `UserId`), `OrgId` / `OrganizationId` (`getfeedback-donoradmin`, `fetch-survey-details`, `save-admin-survey`, `check-exist-survey`, `fetch-survey-report`, `save-survey-setting`, `fetch-survey-sharedetails`, `share-survey`), `CreatedBy`, `RespondedBy`; ids of surveys, questions and feedback are used without an organisation check (`delete-survey-details`, `get-survey-questions`, `fetch-options-values`, `savefeedback-donoradmin`, `fetch-default-survey-report` for any signed-in role): any signed-in user reads and changes any organisation's feedback and surveys |
| 2 | SQL injection: `CheckExistSurveyName` concatenates `SurveyTitle` into a SELECT (`DMS_ISurveyRepository.cs` 211-213); an apostrophe also breaks it |
| 3 | Anonymous MVC controller (`FeedbackDetailsController`, no `[Authorize]`): pages and the two upload actions are open; the upload helpers `SaveSuveyImageFile` / `DefaultSaveSuveyImageFile` are public (routable); no extension, content, size or name check; client file name kept; culture-dependent timestamp; files in a public web folder (1.11) |
| 4 | The SuperAdmin's JWT and API URL are rendered into hidden inputs of the Default Survey page (`DefaultSurvey.cshtml` 237-238) |
| 5 | State changes through GET: `savefeedback-donor`, `savefeedback-donoradmin`, `delete-survey-details`, `save-survey-setting` (also on every load of Survey Settings), `share-survey` |
| 6 | Hard delete of a survey by GET with no organisation and no answered check (the "responded surveys cannot be deleted" rule is browser-only); its questions become orphans (37 in the data) |
| 7 | Answers stored by option position joined with `$` and read back by splitting comma-joined strings (`Donor.SurveyAnsweredDetails`, `Survey.SurveyHistory`): a name or text answer with a comma shifts every later column of the answered details and the report; percentages count positions 1 to 4 only, integer division, HTML built in SQL |
| 8 | No uniqueness of a response: `Donor.SaveSurveyResult` inserts without checking earlier answers, the question's survey, the event or the donor; a donor who donates twice answers twice (2 duplicate triples in the data); the donor-page Save sends no `EventId` (0) and never clears its list (duplicates on retry) |
| 9 | Donor answer path broken: the donor survey list shows only surveys already answered; the answer mode of `donor-survey` is commented out and reads `Table1` of a one-table result; the survey-link landing opens that page with `SurveyId` and shows nothing; the only working path is the post-donation modal |
| 10 | Editor: deleting a middle question breaks the `dvQuestion{1..n}` loop (questions skipped or read empty); the delete is persisted before Save; the failure toast says "Deleted Successfully."; the removed-questions loop of `SaveSurveyDetails` is dead (`<> NULL`) and uses the wrong variable; pipe-joined parameters break on a `|` in a question; no transaction; `@@IDENTITY`; JSON-to-XML conversion outside the try (invalid JSON -> 500) |
| 11 | Editor limits differ: question 200 (Admin) vs 150 (Default); options 3 and 4 have no maxlength; Draft status shown for StatusId 1 but no control can create it (the button is commented out) |
| 12 | Event picker of the editor filters `Status IN (2, 5, 7)` with the codes of `Event.EventStatus` while the stored codes are `EMS.Status` (only Active matches; Completed and Planning never offered); deleted events offered; an event used by another organisation's survey is hidden from every organisation |
| 13 | Event surveys pointing at events that are not in `Donor.Event` (6), of another organisation (6) or deleted (2); 10 of the 14 live Donor surveys belong to organisation 8931, which is not in `dbo.Organizations` |
| 14 | Default survey: the editor loads the questions of every live IsDefault survey and saves them under the first SurveyId; the default report has no organisation scope in its call (any role reaches the API) |
| 15 | Survey Settings: hidden page (no menu link); a GET on page load creates a row (0, 0 = both disabled), which breaks its own "exactly one enabled" rule; the rule is browser-only; the stored values are never used (1.9); `Savesurveysetting` serves both read and write; no unique OrgId |
| 16 | Survey share: modal unreachable; ids in the link in clear with a stray space; `Url` and `SurveyName` from the client inserted unencoded into the mail (phishing relay); only the last send's result returned; per-recipient failures swallowed; the landing is dead (defect 9) |
| 17 | Feedback save: no check of organisation membership, event, type (an empty type is saved as 0 and shown as "Positive notes") or length (500 only in the browser); `EventId -1` stored (1 row); `Ref_DonorDetails` read without the IsDeleted test; organisations without feedback dropped from the accordion by a WHERE on the outer table |
| 18 | Feedback reply through the read procedure, by GET, any number of times (last wins), no organisation or length check, `RespondedBy` typed varchar; "added by" shows the Admin's own name when one donor is filtered (`feedback-replied.js` 136); RespondedOn built from PostedOn / PostedTime; the first load counts all dates in the donor headers but lists only today's rows |
| 19 | Event names read from `Event.Events` instead of the Donor event record in every procedure; feedback event pickers include deleted events |
| 20 | Report: multiple-choice rendering reuses the donor loop variable (later donors skipped, survey-report.js 92 / 135); report and answered details include deleted questions and (report picker) deleted surveys without marking them; `SELECT *` results; filters by `CASE` (not SARGable); no paging anywhere; `fetch-options-values` synchronous |
| 21 | Stored XSS: feedback texts, replies, names, survey titles, questions, options and answers are concatenated into HTML unencoded (`feedback-add.js`, `feedback-replied.js`, `Survey.js`, `DonorSurvey.js`, `event-donation.js` 835-, `survey-report.js`, `default-survey-report.js`, `SurveyQuestionDetails.cshtml`); TempData `Title` / `ImageName` / `Surveyheader` written raw into JavaScript strings (`AdminSurvey.cshtml` 387-411) |
| 22 | Donor survey cards load the image from the viewer's organisation folder, not the survey's (`DonorSurveyDetails.cshtml` 380-385) |
| 23 | Dead or broken endpoints: `save-custom-survey` runs an empty procedure name (always fails); `get-surveyshared-donors` calls the answered-donors method (copy-paste); `fetch-default-survey`, `get-surveyanswered-donors`, `get-surveyshared-donors` have no UI caller; `Donor.FetchDonorSurveyQuestions`, `Donor.EditSurveyDetails`, `Donor.SaveAdminSurvey`, `Donor.SurveySharedDonorCount` have no caller |
| 24 | Message texts with typos and mixed case: "Saved Failed.", "Replied Failed.", "Updated Failed.", "Already Exist Survey Title.", "This option already exist.", "enable any one.", "Unable to save."; titles vary ("Feedback", "Survey", "Survey Details", "Survey Question", "Add Survey Details", "Image", "Survey Settings") |
| 25 | `PostedOn` / `CreatedOn` / `RespondedOn` from `GETDATE()` (server local time) and formatted as text in SQL (`MM/dd/yyyy hh:mm tt`) |
| 26 | The answer table is shared with the legacy EMS area (EMSEventId / ParticipantId rows: 79 of 94 answers, 51 of 65 surveys): Donor readers that do not filter them (`Donor.SurveyAnsweredDetails`, `SurveyOptionBasedValuesGet`) mix EMS rows in |

---

## 4. Out of scope or dead (with evidence)

| Item | Evidence | Disposition |
|---|---|---|
| `feedback-list` (ViewFeedback), `faq` (ViewFAQ), `end-user-survey-details`, `end-user-survey-question-details`, `ShareSurvey-Details`; the FAQ tab of Add Feedback | static mock pages (D-B.12, already Dropped in `MAPPING.md`) | Drop |
| `Survey_bkp.cshtml` | not routed | Drop |
| "Save as draft" (StatusId 1) | button commented out (`AdminSurvey.cshtml` 245, `DefaultSurvey.cshtml` 224) | Drop (StatusId stays 0) |
| `save-custom-survey`, `fetch-default-survey`, `get-surveyanswered-donors`, `get-surveyshared-donors` | no UI caller; one broken (defect 23) | Drop |
| `Donor.FetchDonorSurveyQuestions`, `Donor.EditSurveyDetails`, `Donor.SaveAdminSurvey`, `Donor.SurveySharedDonorCount`, `Survey.SurveyHistory` (read only by the first) | 0 callers (source search, `sys.sql_modules`) | Leave |
| `Donor.DonorSurvey`, `Donor.SurveyResult`, `Survey.DefaultSurveyQuestionDetails` | 0 rows, no reachable writer | Leave |
| "Send FeedBack" modal of the donor dashboard | no submit handler (`EndUserDashboard.cshtml` 343-358) | Drop |
| EMS survey rows in the `Survey` tables and the EMS procedures | Event Management area | Not Donor: excluded by every new read, never changed |
| Event service survey engine (`dbo.Survey*`, `dbo.usp_Survey_Manage`, `Event.SurveyInvitation`) | Event phase 9 | Not used by Donor (Donor separate, owner 2026-11-14) |
| Volunteer feedback (`Volunteer.*Feedback*`) | Volunteer | Ignored |

---

## 5. Questions the legacy cannot answer

Each question has a recommended answer. Mail is off: a share builds the message and logs that it would send (phase 0 pattern).

1. **Where do surveys live?** Two candidates exist in `optionccom_ed`: the legacy `Survey` tables (65 surveys with Donor and EMS rows, 94 answers, positional encoding) and the Event service's `dbo.Survey` engine (empty, answers by option id, but tied to the Event service's `dbo.Event`). *Recommended:* reuse the legacy `Survey` tables (database rule 1.1: reuse an existing table; owner 2026-11-14: Donor is separate and builds its own surveys), exclude EMS rows everywhere, and add two Donor tables for options and chosen options, with a one-time exact conversion of the legacy positional answers (1.3).
2. **What does the organisation-level Survey Settings do?** The legacy page is hidden and its values are never used (1.9); the per-event switch decides. *Recommended:* see the owner question Q1 of `PHASE.md` 1.1.
3. **Survey sharing**: unreachable in the legacy and its landing is dead (1.10). *Recommended:* see the owner question Q2 of `PHASE.md` 1.1.
4. **Which events may get an event survey?** The legacy filter matches stored Active only by accident (defect 12). *Recommended:* the organisation's fund-raising, not-deleted events with stored status Active or Completed (the legacy intent "Published, Active, Completed" mapped to the stored codes), without a live survey.
5. **When may a donor answer?** The legacy offers the survey after a donation and stores every submission. *Recommended:* after a donation (the legacy dialog), for an event the caller may see (phase 4 rule); one response per donor, survey and event; at least one answer.
6. **Editing an answered survey.** *Recommended:* the legacy versioning (a changed answered question becomes a new question, the old one is kept for the answers), applied on Save in one transaction; deleting a survey refused when it has answers, otherwise a soft delete.
7. **Feedback replies.** *Recommended:* one reply per feedback (the legacy UI rule, enforced on the server), 1 to 500 characters, by an Admin of the feedback's organisation; filters as the legacy with the dates applied to the headers and the rows alike.

---

## 6. Coverage list

### 6.1 API routes in scope (legacy -> phase-5 disposition)
```
savefeedback-donor              DMS_Feedback.SaveFeedbackByDonor (GET)        Donor.GetFeedbackOnDonor (1, @FeedBack set)       build (POST Feedback/Save)
getfeedback-donor               DMS_Feedback.GetFeedbackByDonor (GET)         Donor.GetFeedbackOnDonor (1 lists; 2 events)      build (organisations, events, my list)
getfeedback-donoradmin          DMS_Feedback.GetFeedbackByDonorAdmin (GET)    Donor.GetFeedbackOnDonorAdmin (read)              build (donor summary, list, pickers)
savefeedback-donoradmin         DMS_Feedback.SaveFeedbackByAdmin (GET)        Donor.GetFeedbackOnDonorAdmin (@ResponseByAdmin)  build (POST Feedback/Reply)
fetch-survey-details            DMS_Survey.FetchSurveyDetails (GET)           Donor.GetSurveyDetails                            build (survey list, default-survey tab)
save-admin-survey               DMS_Survey.SaveAdminSurvey (POST)             Donor.SaveSurveyDetails                           build (Create / Update)
fetch-admin-survey              DMS_Survey.FetchAdminSurvey (POST)            Donor.FetchAdminSurvey (0) | Donor.GetSurveyQuestionDetails (UserId > 0)   build (editor load, picker; survey of an event)
check-exist-survey              DMS_Survey.CheckExistSurveyName (GET)         inline SQL (injectable)                           merged into Create / Update (409)
delete-survey-details           DMS_Survey.DeleteSurveyDetails (GET)          inline DELETE | Donor.DeleteSurveyQuestion        build (soft delete survey); question delete merged into Update
fetch-donor-survey              DMS_Survey.FetchDonorSurvey (GET)             Donor.FetchSurveyQuestions (@DonorId)             build (my answered surveys)
fetch-donor-view-survey         DMS_Survey.FetchDonorViewSurvey (POST)        Donor.FetchAdminSurvey (1)                        build (my answers, read only)
save-donor-survey               DMS_Survey.SaveSurveyResult (POST)            Donor.SaveSurveyResult                            build (answers by option id)
get-survey-questions            DMS_Survey.GetSurveyQuestions (GET)           inline SELECT * FROM Donor.SurveyAnsweredDetails  build (answered details)
fetch-survey-report             DMS_Survey.FetchSurveyReport (GET)            Donor.FetchSurveyReportDetails                    build (report summary, pickers)
fetch-default-survey-report     DMS_Survey.FetchDefaultSurveyReport (GET)     Donor.FetchDefaultSurveyReportDetails             build (SuperAdmin report)
fetch-options-values            DMS_Survey.FetchOptionsValues (GET)           Donor.SurveyOptionBasedValuesGet                  build (respondents by option)
save-survey-setting             DMS_Survey.SaveSurveySetting (GET)            Donor.Savesurveysetting                           build or drop (Q1)
fetch-survey-setting            DMS_Survey.FetchSurveySetting (GET)           Donor.Savesurveysetting (ActionId 1)              build or drop (Q1)
fetch-survey-sharedetails       DMS_Survey.FetchSurveyShareDetails (GET)      Donor.ShareSurveyDonorList (+ GetDonorsByOrganization)   build or drop (Q2)
share-survey                    DMS_Survey.ShareSurvey (GET, mail)            Donor.FetchShareSurveyDonorList                   build or drop (Q2), mail off
fetch-default-survey            DMS_Survey.FetchDefaultSurvey (POST)          Donor.FetchAndSaveDefaultSurvey                   drop (no caller)
get-surveyanswered-donors       DMS_Survey.GetSurveyAnsweredDonors (GET)      Donor.FetchSurveyAnsweredDonors                   drop (no caller)
get-surveyshared-donors         DMS_Survey.GetSurveySharedDonors (GET)        Donor.FetchSurveyAnsweredDonors (copy-paste)      drop (no caller)
save-custom-survey              DMS_Survey.SaveCustomSurvey (POST)            empty procedure name                              drop (broken, no caller)
DonorManagement/FeedbackDetails/SurveyImageUpload          MVC (anonymous)    file write Survey\{org}                           build (Survey/UploadImage, file handler)
DonorManagement/FeedbackDetails/DefaultSurveyImageUpload   MVC (anonymous)    file write DefaultSurvey                          build (same action, default survey)
send-survey                     (prototype page ShareSurvey-Details)          no such route                                     drop (D-B.12)
Phase 3 (built): get-event-info returns Isdefault, Isevent, IsEventSurvey (unread by the page)
```
Count: 24 JWT API routes (4 feedback, 20 survey; 4 dropped as dead), 2 anonymous MVC upload actions (+ their 2 public helper methods), 1 non-existing prototype route.

### 6.2 MVC page routes in scope
```
feedback-add (AddFeedback)                                   (Donor)       build at /feedback (by role)
feedback-reply (RepliedFeedbackbyAdmin)                      (Admin)       build at /feedback (by role)
survey (Survey: Survey and Default Survey tabs)              (Admin)       build at /surveys (by role)
admin-survey (AdminSurvey: Create / Edit Survey)             (Admin)       build at /survey-editor
default-survey (DefaultSurvey)                               (SuperAdmin)  build at /default-survey
survey-question-details (SurveyQuestionDetails)              (Admin)       build at /survey-answers
donor-survey-details (DonorSurveyDetails)                    (Donor)       build at /surveys (by role)
donor-survey (DonorSurvey: view; answer mode dead)           (Donor)       build at /survey-response (view and answer)
Make_Donation survey modal (event-donation.js)               (Donor)       build in /donation (phase 3 page)
survey-report (SurveyReportDetails)                          (Admin)       build at /survey-report
default-survey-report (DefaultSurveyReport)                  (SuperAdmin)  build at /default-survey-report
survey-setting (SurveySetting, no menu link)                 (Admin)       build or drop (Q1)
Login/Index?SurveyId (survey-link landing, dead)             (anonymous)   replace by /survey/{token} or drop (Q2)
feedback-list, faq, end-user-survey-details, end-user-survey-question-details, ShareSurvey-Details   static   dropped (D-B.12)
```
Count: 16 page routes (11 to build, 1 depending on Q1, 4 static dropped) + the post-donation modal + the survey-link landing.

### 6.3 Legacy procedures, views and functions in scope
```
Donor.GetFeedbackOnDonor                 (ActionId 1 save + lists; 2 events)
Donor.GetFeedbackOnDonorAdmin            (read; reply when @ResponseByAdmin is set)
Donor.GetSurveyDetails
Donor.SaveSurveyDetails
Donor.FetchAdminSurvey                   (ActionId 0 editor and picker; 1 donor view)
Donor.GetSurveyQuestionDetails           (survey offered for an event; reads Donor.EventFundRaisingStatus.IsEventSurvey)
Donor.DeleteSurveyQuestion
Donor.SaveSurveyResult
Donor.FetchSurveyQuestions               (@DonorId: answered list; @SurveyId: questions)
Donor.FetchSurveyReportDetails
Donor.FetchDefaultSurveyReportDetails
Donor.SurveyOptionBasedValuesGet
Donor.Savesurveysetting                  (write and read)
Donor.ShareSurveyDonorList               (+ Donor.GetDonorsByOrganization)
Donor.FetchShareSurveyDonorList          (writes the share rows)
Donor.FetchAndSaveDefaultSurvey          (no caller)
Donor.FetchSurveyAnsweredDonors          (no caller)
No caller: Donor.FetchDonorSurveyQuestions, Donor.EditSurveyDetails, Donor.SaveAdminSurvey
Functions: Donor.SurveyDonoransweredCount, Donor.SurveyDonoransweredPercentage, Donor.SurveyQuestionAnsweredCount, Donor.SurveySharedDonorCount (no caller)
Views: Donor.SurveyAnsweredDetails, Survey.SurveyHistory (read only by an uncalled procedure)
Helpers: dbo.System_PopString, dbo.SplitString; Donor.GetEventInfo (phase 3, returns the setting values)
Other writers of the Survey tables (EMS, not Donor): EMS.SaveEventSurveyDetails, EMS.FetchEventSurvey, EMS.GetEventSurveyResult
```
Count: 20 Donor procedures read (17 with a caller, 2 of them only from dead endpoints; 3 without a caller), 4 functions, 2 views, 2 helpers.

### 6.4 Tables touched
```
Write:      Donor.Feedback (4), Survey.SurveyDetails (65), Survey.QuestionDetails (184), Survey.DonorAnsweredDetails (94),
            Survey.SurveySetting (1), Survey.DonorSurveySharedDetails (0), Survey.GroupSurveySharedDetails (0)
Read:       Donor.EventFundRaisingStatus (8), Donor.Ref_DonorDetails, dbo.UserDetails (575), dbo.Organizations (105),
            Donor.GroupsDetails (24), Donor.DonorGroupMembers (59), Event.Events (72; legacy readers, replaced by Donor.Event)
Dead:       Survey.DefaultSurveyQuestionDetails, Donor.DonorSurvey, Donor.SurveyResult (0 rows each)
Not Donor:  dbo.Survey, dbo.SurveyQuestion, dbo.SurveyOption, dbo.SurveyResponse, dbo.SurveyAnswer, Event.SurveyInvitation (Event service, 0 rows)
```
Count: 7 legacy tables written, 3 dead, 6 Event-service tables not used.
