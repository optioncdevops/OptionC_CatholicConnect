# Phase 5 - Donor Feedback and Donor Surveys

State: Closed (2026-11-19) | Started: 2026-11-18 | Depends on: 0, 2 (and the per-event survey switch of phase 4) | Scope: donor feedback with admin replies, surveys built in Donor itself (event and default surveys, builder, post-donation answering, answers by option id, answered details and reports, survey settings, sharing) | Items: 9 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Design written 2026-11-18 (sections 1.1 and 2); the owner answered Q1 and Q2 and gave the GO on 2026-11-18. Built and tested on 2026-11-18 (slices A, B, C): scripts `028` to `032` applied twice, 33 endpoints, unit tests, `e2e-phase5.ps1` 34 / 34, the `donor` pages (`SUMMARY.md`, `TEST.md`). Closed on 2026-11-19 after the e2e run through the gateway (34 / 34), the headless-Chrome pass (9 / 9) and the Back fix of Survey Answered Details; the owner's click-through (`Verified`) stays with the owner.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-B.10 | Feedback add screen (`feedback-add`): org, event, type, 500-char description, own feedback list; APIs `savefeedback-donor`, `getfeedback-... | Build | Tested | slice A: `/feedback` (Donor) (028) |
| D-B.11 | Admin feedback replies screen (`feedback-reply`): filters donor/event/type/dates, reply 500 chars; APIs `getfeedback-donoradmin`, `savefe... | Build | Tested | slice A: `/feedback` (Admin) (028) |
| D-B.13 | Survey list (`survey`): event and default survey tabs, delete only when no answers (UI rule), edit/view links; API `fetch-survey-details`... | Build | Tested | slice B: `/surveys` (Admin) (029) |
| D-B.14 | Survey create/edit (`admin-survey`): title (100), event, image, 3 question types, option rules, duplicate title check, XML payload to `Do... | Build | Tested | slice B: `/survey-editor` (029) |
| D-B.15 | Default survey editor and report (`default-survey`, `default-survey-report`): super admin only by layout, OrgId 0/EventId 0, own image fo... | Build | Tested | slice B editor `/default-survey` (029); slice C report `/default-survey-report` (031) |
| D-B.16 | Donor survey list and answer/view screens (`donor-survey-details`, `donor-survey`): positional option answers, EventId not stored, API `f... | Build | Tested | slice B: post-donation survey in `/donation`, `/surveys` (Donor), `/survey-response` (030) |
| D-B.17 | Survey answered details (`survey-question-details`) and survey report (`survey-report`, option filter via `fetch-options-values`): comma-... | Build | Tested | slice C: `/survey-answers`, `/survey-report`, XLSX export (031) |
| D-B.18 | Survey settings (`survey-setting`): enable default and/or event survey per organization, exactly one rule, GET on page load creates row; ... | Build | Tested | slice B: `/survey-settings` (029); owner Q1: built as the organisation master switch, menu 224 |
| D-B.19 | Survey share by e-mail (`share-survey`): UI unreachable, template text, injected Url/SurveyName, unencrypted link; `Donor.FetchShareSurve... | Build | Tested | slice C: Send Survey, `/survey/:token` (032); owner Q2: built as legacy (no To Answer tab) |

Legacy analysis: `Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md` (24 API routes + 2 upload actions, 20 procedures, 10 tables, 26 defects, 7 questions). Findings that change earlier notes:
- The only working answer path of the legacy is the **post-donation survey** of Make Donation; the donor "Survey" page lists only surveys already answered, its answer mode is commented out, and the survey-link landing renders nothing (G 1.7, 1.10).
- The organisation-level **Survey Settings** page has no menu link and its values are never used; the per-event switch of phase 4 alone decides which survey an event offers (G 1.9).
- The `Survey` tables are shared with the legacy EMS area (51 of 65 surveys, 79 of 94 answers are EMS rows). Only 14 live Donor surveys and 15 Donor answers exist (G 1.3).
- The Event service's survey engine (`dbo.Survey*`, created in `optionccom_ed` on 2026-11-16) is tied to the Event service's `dbo.Event` and is not used by Donor (decision below).

### 1.1 Decisions (2026-11-18)

**Defaults (skill section 5: follow the legacy; fix defects and security holes; G-numbers are the questions of the analysis, section 5):**
- **Where surveys live (G1).**
  - The legacy tables are reused, rows kept (database rule 1.1): `Survey.SurveyDetails`, `Survey.QuestionDetails`, `Survey.DonorAnsweredDetails`, `Survey.SurveySetting`, `Survey.DonorSurveySharedDetails`, `Survey.GroupSurveySharedDetails`. Only guarded indexes are added to them; no column is added or changed.
  - EMS rows (`EMSEventId` or `ParticipantId` set) are excluded by every new read and never changed.
  - Not the Event service's `dbo.Survey` engine: it references the Event service's `dbo.Event`, and Donor is a separate system that builds its own surveys (owner 2026-11-14).
  - Left alone: `Survey.DefaultSurveyQuestionDetails`, `Donor.DonorSurvey`, `Donor.SurveyResult` (0 rows, no reachable writer), the legacy views and functions.
- **Answers by option id.**
  - Two new Donor tables: `Donor.SurveyOption` (the options of a question, in order) and `Donor.SurveyAnswerOption` (the options a choice answer chose).
  - The legacy options of every Donor question are split once into option rows. The 12 legacy Donor choice answers are converted once from positions to option ids. The conversion is exact: the legacy never changed a question's options in place (it re-created the question), so a stored position always matches its question id (G 1.3).
  - New rows write `''` into the legacy text columns `QuestionOptions` and, for choice answers, `Answer` (both NOT NULL); the new code never reads them.
- **Survey kinds, as the legacy.**
  - **Event survey:** an organisation's survey tied to one of its events, at most one live survey per event.
  - **Default survey:** one survey for every organisation (OrgId 0, EventId 0), managed by the SuperAdmin; created by the editor when none exists.
- **Event picker (G4).** The organisation's fund-raising, not-deleted events with stored status Active or Completed and no live survey. The legacy `Status IN (2, 5, 7)` used the codes of the wrong lookup (defect 12); this is the intent "Published, Active, Completed" mapped to the stored codes. Events of other organisations no longer hide an event.
- **Which survey an event offers.**
  - The per-event switch of phase 4 (`EventFundRaisingStatus.IsEventSurvey`; no row = Default) picks the event's own live survey or the default survey.
  - Nothing is offered when the picked survey does not exist or has no live question.
  - The organisation setting applies only if the owner answers Q1 "build".
- **Answering (G5).**
  - The legacy dialog after a donation is kept. It opens when the donor closes the result of an event donation on Make Donation, with Submit and Skip.
  - The caller must be allowed to see the event (phase-4 rule).
  - One response per donor, survey and event: the legacy stored duplicates (defect 8). The 2 legacy duplicates stay.
  - At least one question must be answered (legacy "Please answer any one question."). A text answer is at most 100 characters (legacy maxlength and column). A single choice takes exactly one option of its question, a multiple choice one or more.
  - Saved in one transaction.
- **Donor Survey page.** It lists the surveys the donor answered, with a read-only view (legacy). The legacy image bug (the viewer's organisation folder) is fixed: images come by survey id through an authorised read.
- **Builder limits (copied, one rule where the legacy had two).**
  - Title 1 to 100 characters, unique among the organisation's live Donor surveys. The check moves into Create / Update (409), which removes the SQL injection of `check-exist-survey`.
  - 1 to 50 questions. The legacy had no limit; 50 is a server cap.
  - A question is 1 to 200 characters: the Admin page used 200 and the Default page 150, so 200 applies to both.
  - Question types 1 Textbox, 2 Single Choice, 3 Multiple Choice.
  - A choice question has 2 to 4 options: the legacy had four inputs, the first two required. Each option is 1 to 100 characters, and no two options of a question match ignoring case. A text question has no options.
- **Survey image.**
  - Optional; JPG, PNG or GIF up to 1 MB (`ImageUploadLimits.MaxBytes`, as the other Donor images).
  - Stored through `IFileHandlerService` in a new folder `SurveyImage` under `Doc_BasePath`, with a server-generated name in `SurveyDetails.ImageName`.
  - Served only through `Survey/GetImage` with a role check. Legacy files are not copied (phase 2 decision), so a legacy image name without a file shows "no image".
- **Editing (G6).**
  - Every change is applied on Save in one transaction. The legacy deleted a question at once, before Save (defect 10).
  - The event is locked once the survey is created.
  - An unanswered question is updated in place, and its options are replaced.
  - A changed **answered** question becomes a new question and the old one is soft-deleted, as the legacy did, so the old answers keep their meaning. Removed answered questions are soft-deleted; removed unanswered ones are deleted with their options.
  - Answered details and reports show soft-deleted questions that have answers, marked "Removed". The legacy showed them unmarked.
- **Delete survey (G6).** A soft delete (`IsDeleted = 1`). It is refused with 409 "Surveys Once Responded Cannot Be Deleted." when the survey has answers: the legacy page note, now enforced on the server. The legacy hard delete and its orphans are fixed.
- **Draft dropped.** "Save as draft" is commented out in the legacy, so `StatusId` stays 0.
- **Feedback (G7).**
  - **Organisation:** one of the caller's organisations (`fn_UserOrganization`: home and accepted, not-deleted memberships).
  - **Event:** optional; a fund-raising, not-deleted event of that organisation. A missing event is stored as NULL; the legacy stored -1.
  - **Type:** required, 1 Appreciation, 2 Improvement or 3 Positive notes. The legacy select always had a value, but its reset saved 0.
  - **Text:** 1 to 500 characters (the legacy browser limit).
  - The legacy columns are written by the server (`PostedOn`, `PostedTime`).
  - The donor's list groups by organisation, with "Responded/Total" in the header, as the legacy. Organisations without feedback are shown with 0/0; the legacy dropped them.
- **Feedback replies (G7).**
  - Only an Admin of the feedback's organisation replies. One reply per feedback, enforced on the server (409; the legacy accepted repeats). 1 to 500 characters. `RespondedBy` comes from the token.
  - Filters as the legacy: Donor (the donors who posted to the organisation), Event, Feedback Type, Start / End Date.
  - Both dates start at today, as the legacy pickers did. They apply to the donor headers and the rows alike; the legacy counted all dates in the headers (defect 18).
  - "Added by" shows the poster's name, fixing the Admin's-own-name defect.
- **Reports (D-B.17, D-B.15).**
  - Answered details (survey, event): every question with its options, and the respondents paged, one row per donor and event.
  - Admin Survey Report: survey and question filters; per question the answered count and the per-option count and percentage, computed set-based by option id; the respondents of an option (the legacy `fetch-options-values`).
  - SuperAdmin Default Survey Report: the default survey across all events.
  - An Admin sees the default survey's answers only for his organisation's events (the legacy "Default Survey" tab).
  - Export: Excel built on the server (`IExcelWorkbookService`, decision EV11) and Print by the browser. The client-side Word export is dropped, as planned for every report (D-B.28).
- **Paths by role, as `/events` in phase 4.** `/feedback` renders the Admin replies page (menu 211) or the Donor Add Feedback page (307). `/surveys` renders the Admin Survey Details (212) or the Donor Survey page (308).
- **Security fixes (without asking).** All of these follow the legacy defects of G section 3 (defects 1 to 6, 21):
  - every id comes from the token or is checked against the token organisation;
  - no state change by GET;
  - no anonymous upload: uploads go through the file handler with type and size checks;
  - no token in the page;
  - no SQL text built from input;
  - texts are rendered by React, never as HTML.
- **Mail is off** (any survey share): the service logs "would send" with the count and the user id only.
- **Dropped:**
  - the static pages (D-B.12, already dropped) and the FAQ tab;
  - `Survey_bkp`;
  - `save-custom-survey` (broken), `fetch-default-survey`, `get-surveyanswered-donors`, `get-surveyshared-donors` (no caller);
  - `check-exist-survey` as an endpoint (merged into Create / Update);
  - the immediate question delete (merged into Update);
  - the dashboard "Send FeedBack" modal (no handler).
- **Waived by the owner:** the 100,000-row plan check (all phases). The plan is still read on real rows with `SET STATISTICS IO`.

**Questions for the owner** (answered 2026-11-18):
- **Q1. Survey Settings (D-B.18).** The legacy page has no menu link, and the values it stores are never used: the per-event Event Survey / Default Survey switch (phase 4) alone decides which survey an event offers.
  - *Recommendation:* build it, with a new menu row "Survey Settings" under Settings (`/survey-settings`, Admin), as an organisation master switch:
    - the kind the event's switch picks is offered only when it is enabled for the organisation;
    - an organisation without a settings row has both kinds enabled, so today's behaviour stays;
    - on save the legacy rule "enable exactly one" applies, and nothing is written when the page is opened.
  - *Alternative:* drop D-B.18 (the legacy setting has no effect).
  - **Owner answer: build it, as recommended.**
- **Q2. Survey sharing (D-B.19).** The legacy share dialog cannot be opened, and its e-mail link landed on an empty page; mail is off.
  - *Recommendation:* build it as an Admin "Send Survey" action on an event survey card:
    - pick donors and groups of the organisation not yet shared (the legacy lists); a group stands for its joined, subscribed members;
    - each recipient gets a non-guessable link `/survey/{token}`: 32 random bytes, only the SHA-256 hash stored (the phase-4 pattern);
    - the share is recorded in the legacy share tables, and mail logs "would send";
    - the donor's Survey page gains a "To Answer" tab listing the surveys shared with him and not answered yet, so the share works while mail is off;
    - the link, after sign-in, opens the same answer page; the anonymous page shows only the survey title and the organisation name.
  - *Alternative:* drop D-B.19.
  - **Owner answer: "do as legacy".** Built as the legacy share dialog was meant to work: the Admin Send Survey picks donors and groups of the organisation not yet shared (the legacy lists), the share is recorded in the legacy share tables, and each recipient gets an e-mail with the link (mail off: "would send"). Only the legacy defects are fixed: the link is non-guessable (`/survey/{token}`, hash stored) and lands on the answer page after sign-in instead of an empty page. **No "To Answer" tab** (the legacy had none) and no `SurveyAnswer/GetShared`.

## 2. Design

### 2.1 Database (`Source/Database/Optionccom_ed/`, continuing at 028)

| Script | Objects |
|---|---|
| `028_Donor_Feedback.sql` | **Legacy `Donor.Feedback` reused** (4 rows unchanged). Indexes: `IX_Feedback_OrgId_PostedOn` (OrgId, PostedOn DESC, FeedbackId DESC) INCLUDE (DonorId, EventId, FeedbackTypeId, RespondedBy); `IX_Feedback_DonorId_OrgId` (DonorId, OrgId) INCLUDE (PostedOn, RespondedBy).<br>**`Donor.usp_Feedback_Manage`:**<br>1 save (Donor);<br>2 my organisations with Total and Responded (Donor);<br>3 event picker of an organisation (Donor: one of his; Admin: the token's);<br>4 my feedback (Donor, paged, organisation filter);<br>5 donor summary (Admin, paged; filters donor, event, type, dates);<br>6 feedback list (Admin, paged; same filters);<br>7 donor picker (Admin: the donors who posted to the organisation);<br>8 reply (Admin; 409 when already replied). |
| `029_Donor_Survey.sql` | **New tables:**<br>- `Donor.SurveyOption`: OptionId int IDENTITY PK; QuestionId int FK -> `Survey.QuestionDetails`; SortOrder tinyint CHECK 1 to 4; OptionText nvarchar(100); `UX_SurveyOption_QuestionId_SortOrder`.<br>- `Donor.SurveyAnswerOption`: AnswerId FK -> `Survey.DonorAnsweredDetails`; OptionId FK -> `Donor.SurveyOption`; PK (AnswerId, OptionId); `IX_SurveyAnswerOption_OptionId`.<br>**One-time, guarded steps:**<br>- the options of every Donor (non-EMS) choice question, split from `QuestionOptions` with their position (OPENJSON keys, compatibility level 130);<br>- the 12 legacy Donor choice answers converted from positions to option rows.<br>**Indexes on the reused tables** (rows unchanged; no filtered index, because the legacy EMS writers run without QUOTED_IDENTIFIER):<br>- `IX_SurveyDetails_OrgId_IsDeleted` (OrgId, IsDeleted, IsDefault) INCLUDE (EventId, SurveyTitle, EMSEventId, ImageName);<br>- `IX_SurveyDetails_EventId`;<br>- `IX_QuestionDetails_SurveyId` (SurveyId, IsDeleted, SortOrder);<br>- `IX_DonorAnsweredDetails_QuestionId_EventId` INCLUDE (DonorId, IsDeleted, EMSEventId, ParticipantId);<br>- `IX_DonorAnsweredDetails_DonorId_EventId` INCLUDE (QuestionId);<br>- `UX_SurveySetting_OrgId` (only when no organisation is duplicated: 1 row today).<br>**Table types:** `Donor.SurveyQuestionList` (RowNo, QuestionId (0 = new), QuestionText nvarchar(200), QuestionType, SortOrder), `Donor.SurveyOptionList` (RowNo, SortOrder, OptionText nvarchar(100)).<br>**`Donor.usp_Survey_Manage`:**<br>1 create (an event survey of the token organisation; or the default survey, SuperAdmin, only when none exists);<br>2 update (title and questions, versioning of answered questions, event locked);<br>3 delete (soft; 409 when answered);<br>4 get by id (editor: header, event, questions with options and HasAnswers);<br>5 list (Admin, paged; search the title; AnsweredCount = respondents);<br>6 event picker (G4);<br>7 the default survey id (SuperAdmin; 0 when none);<br>8 the Default Survey tab: the organisation's events with answers to the default survey (Admin, paged);<br>9 set the image file name (returns the previous one);<br>10 the image file name for a read (by role: Admin of the organisation, SuperAdmin for the default survey, a Donor for a survey he may answer, has answered, or was shared).<br>**`Donor.usp_SurveySetting_Manage`** (Q1):<br>1 get (no row = both enabled; nothing written);<br>2 save (exactly one enabled; upsert).<br>**Menu** (Q1): Admin 224 "Survey Settings" `/survey-settings` under 208 (MERGE as `003`). |
| `030_Donor_SurveyAnswer.sql` | **Table type** `Donor.SurveyAnswerList` (QuestionId, OptionId NULL, AnswerText nvarchar(100) NULL).<br>**`Donor.usp_SurveyAnswer_Manage` (Donor):**<br>1 the survey offered for an event (visible event; kind from the event's switch; Q1 switch; nothing when already answered or no live question): header, questions, options;<br>2 save the answers (the offered or shared survey; not answered yet: 409, checked under UPDLOCK / HOLDLOCK; the rules of 1.1; one `DonorAnsweredDetails` row per answered question + `SurveyAnswerOption` rows; one transaction);<br>3 my answered surveys (paged; search the title);<br>4 my answers of one survey and event (read only);<br>5 the surveys shared with me, not answered (paged; Q2). |
| `031_Donor_SurveyReport.sql` | **`Donor.usp_SurveyReport_Manage`** (Admin; SuperAdmin for the default survey):<br>1 survey picker (Admin: the organisation's live event surveys, plus the default survey when it has answers for his events; SuperAdmin: the default survey);<br>2 summary (event and question filters; per question the answered count; per option the count and percentage; removed questions marked);<br>3 respondents (paged; one row per donor and event with the answers by question; filters event, question + option);<br>4 export rows (all respondents, at most 10,000) for the XLSX.<br>Admin scope: his organisation's surveys, and the default survey limited to his organisation's events. |
| `032_Donor_SurveyShare.sql` (Q2) | **New table `Donor.SurveyShareLink`:** ShareLinkId IDENTITY PK; TokenHash binary(32) with `UX_SurveyShareLink_TokenHash`; SurveyId; OrgId; DonorId (recipient); SharedBy; CreatedOn datetime2 DF SYSUTCDATETIME(); `IX_SurveyShareLink_DonorId_SurveyId`.<br>**Legacy share tables reused** (0 rows): `UX_DonorSurveySharedDetails_SurveyId_DonorId`, `UX_GroupSurveySharedDetails_SurveyId_GroupId`.<br>**Table type** `Donor.SurveyShareRecipientList` (DonorId, TokenHash).<br>**`Donor.usp_SurveyShare_Manage`:**<br>1 donor picker (Admin, paged: accepted, not-deleted members of the organisation not yet shared);<br>2 group picker (Admin, paged, not yet shared);<br>3 resolve the recipients (donor ids + group ids -> distinct eligible donors not yet shared);<br>4 share (the recipients with their token hashes, and the groups; all or nothing);<br>5 resolve a token (anonymous: the survey title and the organisation name only);<br>6 open a token (Donor: the caller must be the recipient; returns the survey and event; sets IsRead). |

Every list is paged, sorted and searched in SQL, with the total in the same call. Every procedure filters out the EMS rows. Every multi-table write runs in one transaction with `SET XACT_ABORT ON`. ActionIds come from `DefaultNumber`, without gaps. Each script is applied twice.

### 2.2 Backend (`Source/Backend/src/Services/Donor`)

| Controller | Role | Actions |
|---|---|---|
| `FeedbackController` | Donor; Admin | Donor: `GetMyOrganizations`, `GetEvents` (also Admin), `GetMine`, `Save`. Admin: `GetDonorSummary`, `GetList`, `GetDonors`, `Reply` |
| `SurveyController` | Admin; SuperAdmin (default survey) | `GetList`, `GetEventPicker`, `GetDefaultSurveyEvents` (Admin); `GetDefault` (SuperAdmin); `GetById`, `Create`, `Update`, `Delete`, `UploadImage` (Admin or SuperAdmin); `GetImage` (any signed-in role, checked by the procedure) |
| `SurveySettingController` (Q1) | Admin | `Get`, `Save` |
| `SurveyAnswerController` | Donor | `GetForEvent`, `Save`, `GetMine`, `GetMyAnswers` |
| `SurveyReportController` | Admin; SuperAdmin | `GetSurveys`, `GetSummary`, `GetRespondents`, `Export` (XLSX) |
| `SurveyShareController` (Q2) | Admin; `Resolve` anonymous; `Open` Donor | `GetDonors`, `GetGroups`, `Share`, `Resolve`, `Open` |

33 endpoints: Feedback 8, Survey 10, SurveySetting 2, SurveyAnswer 4, SurveyReport 4, SurveyShare 5. The caller, his organisation and his role always come from `UserContextData`. A donor's chosen organisation (Add Feedback) is checked against his memberships. Survey, question, option and feedback ids are checked against the token's scope inside the procedures; a failing check answers 404.

Messages go in `DonorMessageCatalog`, in Title Case. The survey image uses the phase-2 image texts. Share tokens follow `EventShareService`: `RandomNumberGenerator`, Base64Url, only the SHA-256 hash stored, nothing logged but counts and the user id. No rate limiter exists in the service; the anonymous `Resolve` gets none, as phase 4, and this is recorded for phase 8. Tests mirror the source folders: controllers, validators, services, security.

### 2.3 Frontend (`Source/Frontend/donor`)

| Path | Page |
|---|---|
| `/feedback` (211 Admin, 307 Donor) | **By role.**<br>Donor **Add Feedback**: Organization's, Events, Feedback Type, Feedback Description with the characters-left counter; Save, Cancel. Below it "Feedback List": a section per organisation with "Responded/Total", its feedback server-bound.<br>Admin **Feedback**: filters Donor List, Events, Feedback Type, Start Date, End Date, Filter; a card per donor with "Responded/Total"; opening it lists the donor's feedback with Reply (textarea with counter) on unanswered rows |
| `/surveys` (212 Admin, 308 Donor) | **By role.**<br>Admin **Survey Details**, tabs Survey and Default Survey: cards with image, Survey Title, Event Name, Edit, Delete (only when no answers; confirmation), View, Send Survey (Q2), and a Create Survey card; the note "Surveys Once Responded Cannot Be Deleted."<br>Donor **Survey** (answered surveys, as the legacy): cards with image, Survey Title, Event Name, Answer / View |
| `/survey-editor` (Admin, state `{ surveyId? }`) | **Create Survey** / **Edit Survey**: image, Survey Title, Events (locked in edit), the questions repeater (Question, Question Type, up to 4 options, Add Question, delete with confirmation); Save, Cancel |
| `/default-survey` (106 SuperAdmin) | **Default Survey**: the same editor without Events |
| `/survey-answers` (Admin, SuperAdmin; state `{ surveyId, eventId? }`) | **Survey Answered Details**: the questions with the respondents' answers (server-bound respondents); Back (Admin: `/surveys`; SuperAdmin: `/default-survey-report`) |
| `/survey-response` (Donor; state `{ surveyId, eventId, readOnly }`) | **Survey**: answer (Save, Cancel) or the read-only view |
| `/survey-report` (222 Admin), `/default-survey-report` (108 SuperAdmin) | **Survey Report** / **Default Survey Report**: Survey Name, Question Name filters; per survey the summary table (Sno, Question, Answered Count, Option - Answered Count (Percentage)); per question the Options filter and the respondents table (Name, Answer); Export To Excel, Print |
| `/survey-settings` (224 Admin, Q1) | **Survey Settings**: Default Survey and Event Survey switches (Enable / Disable); Update, Cancel |
| `/survey/:token` (public, Q2) | The survey title and the organisation name, Sign In and Sign Up; after sign-in `SurveyShare/Open`, then `/survey-response` |
| `/donation` (phase 3 page) | After the result of an event donation is closed: `SurveyAnswer/GetForEvent`; when a survey is offered, the dialog **Survey** (the questions; Submit, Skip) |

Menu rows: the legacy seeded paths are reused (106, 108, 211, 212, 222, 307, 308); 224 is new (Q1). Every label is Title Case, every message comes from the API, and every wait uses the shared loaders.

### 2.4 Slices

| Slice | Contents |
|---|---|
| A | `028` + Feedback: the controller, tests, `/feedback` by role (Add Feedback, Feedback replies) |
| B | `029`, `030` + Survey builder (event surveys, default survey, image), the Survey Details list with its two tabs, Survey Settings (Q1), the post-donation survey in `/donation`, the Donor Survey page (Answered) and `/survey-response` |
| C | `031`, `032` + Survey Answered Details, Survey Report and Default Survey Report with the XLSX export, survey sharing (Q2: Send Survey, `/survey/:token`) |

Each slice: scripts applied twice, a build with 0 warnings and 0 errors, tests, `npm run check` in `donor`. `e2e-phase5.ps1` (in `Source/Tests/E2E/Donor/phase-5-feedback-and-donor-surveys/`) grows with each slice and runs direct and through the gateway. Every run checks that the EMS rows and the legacy rows of the reused tables are unchanged (a checksum).

### 2.5 Optimisations

| Legacy | New |
|---|---|
| Whole lists returned and grouped in the browser; comma-joined strings built per row with `FOR XML PATH` subqueries; percentage by nested cursors and string splits | Paged lists with the total; option counts by one grouped query over `SurveyAnswerOption`; no string splitting at read time |
| `CASE`-wrapped filters, `SELECT *`, `Event.Events` joins | SARGable predicates on the indexes of `028` / `029`, explicit columns, `Donor.Event` |
| Save by pipe-joined strings popped in a loop, no transaction | Typed table-valued lists, set-based MERGE of questions and options, one transaction |

## 3. Work breakdown

- [x] Legacy re-read and design written (2026-11-18); owner answered Q1 (build) and Q2 (as legacy) on 2026-11-18; waiting for the GO
- [x] Database: `028` to `032` applied twice, exit 0; plan read on real rows (`SET STATISTICS IO`); the 100,000-row check waived by the owner
- [x] Backend, tests, build 0 / 0 (Donor API 988, Application 553)
- [x] End to end: `e2e-phase5.ps1` direct 34 / 34 and through the gateway 34 / 34 (2026-11-19); headless Chrome 9 / 9; regressions of phases 0 to 4 run: all pass except phase 1 D1-O18 (a procedure altered outside this repository, `LOG.md`; `PHASES.md` open item 9)
- [x] Frontend: the pages of the phase in the `donor` app, `npm run check` (exit 0, 0 warnings)
- [x] Notes in both places, `MAPPING.md`, `LOG.md`, `API-CONTRACT.md`; `TEST.md` and `SUMMARY.md` (state Closed, 2026-11-19)

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.
