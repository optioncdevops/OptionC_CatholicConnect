# Donor phase 5 - API contract (as built, 2026-11-18)

Scripts (applied twice each): `028_Donor_Feedback.sql` (slice A), `029_Donor_Survey.sql` and `030_Donor_SurveyAnswer.sql` (slice B), `031_Donor_SurveyReport.sql` and `032_Donor_SurveyShare.sql` (slice C). **(Q1)** was answered "build", **(Q2)** "as legacy" (no To Answer tab, no `SurveyAnswer/GetShared`). The texts below are the catalogue texts as built (`DonorMessageCatalog`); every case is checked by `Source/Tests/E2E/Donor/phase-5-feedback-and-donor-surveys/e2e-phase5.ps1` (34 / 34).

**As built: corrections to the tables below.**
- Every create answers its outcome row: `Feedback/Save` -> `{ outcome, feedbackId }`, `Survey/Create` -> `{ outcome, surveyId }`, `SurveyShare/Share` -> `{ outcome, recipientCount }`.
- `Feedback/GetDonorSummary`: `search` = donor first or last name prefix; `sortBy` `name` (default) or `total`. `Feedback/GetList`: `sortBy` `posted` (default) or `donor`. Extra validator text "Select A Valid Donor." (a donor filter that is not positive).
- `Survey/Create`: an Admin without `eventId` answers 400 "Select An Event." (checked in the service: the role is the token's). `Survey/UploadImage` uses the phase-2 image texts "Image Is Required.", "Image Must Be At Most 1 MB.", "Upload A PNG, JPG Or GIF Image." (not "Select An Image."). The options of `SurveyDetail`, `SurveyToAnswer` and the report also carry `questionId`.
- `SurveyAnswer/Save`: 422 "Select One Option." (a Single Choice with more than one option) or "The Answers Do Not Match The Questions." (a Textbox with options or without text, a choice with text or without an option); an option of another question is 404. Extra validator text "Select A Valid Option.". `SurveyAnswer/GetForEvent` of a visible event answers 200 with `resultData: null` when nothing is offered.
- `SurveyReport/GetRespondents`: an option without its question answers 400 "Select A Question Before An Option."; a survey out of scope answers 404 (like `GetSummary` and `Export`). `Export` sheets: "Summary" and "Answers".
- `SurveyShare/GetDonors` and `GetGroups` answer an empty page (not 404) for a survey out of scope. `SurveyShare/Resolve` and `Open` take the phase-4 `ShareTokenDTO` (`{ token }`).

Base: `http://localhost:5086/api/v1/{Controller}/{Action}` direct, `http://localhost:5080/donor/api/v1/{Controller}/{Action}` through the gateway. Conventions as phase 4:
- JSON is camelCase, and every answer is the `ResultArgs` envelope `{ statusCode, statusMessage, resultData, errors }`. A 400 carries `errors: [{ field, message }]`. Dates travel as ISO text.
- Lists take `pageNumber`, `pageSize` (1 to 100), `search`, `sortBy`, `sortDescending` and answer `PagedResult { items, totalCount, pageNumber, pageSize }`.
- The caller, his organisation and his role always come from the token. An anonymous call answers 401, a wrong role 403. An id outside the caller's scope answers 404 "No Record Found.".
- EMS rows of the `Survey` tables are never returned.

**Visible event** (Donor): the phase-4 rule (fund-raising, not deleted, not Suspended, of an organisation where the caller is a member with an active licence).

## Slice A - Feedback

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `Feedback/GetMyOrganizations` | GET | Donor | none | 200 `[{ organizationId, organizationName, totalCount, respondedCount }]`: the caller's organisations (home and accepted memberships), by name, 0/0 included |
| `Feedback/GetEvents?organizationId=` | GET | Donor, Admin | Donor: one of his organisations; Admin: the parameter is ignored (token organisation) | 200 `[{ eventId, eventName }]`: fund-raising, not-deleted events, by name; 404 (not his organisation) |
| `Feedback/GetMine` | GET | Donor | paging; `organizationId` (optional); `sortBy` `posted` (default, newest first) | 200 `PagedResult<{ feedbackId, organizationId, organizationName, eventName, feedbackTypeId, feedbackTypeName, feedback, postedOn, response, respondedByName, respondedOn }>` |
| `Feedback/Save` | POST | Donor | `{ organizationId, eventId (optional), feedbackTypeId (1 to 3), feedback (1 to 500) }` | 201 "Saved Successfully." `{ feedbackId }`; 404 (organisation not his, or event not a fund-raising, not-deleted event of it) |
| `Feedback/GetDonorSummary` | GET | Admin | paging; filters `donorId`, `eventId`, `feedbackTypeId`, `startDate`, `endDate` (the page sends today for both on first load); `sortBy` `name` (default) | 200 `PagedResult<{ donorId, donorName, totalCount, respondedCount }>`: donors with feedback to the organisation in the filter |
| `Feedback/GetList` | GET | Admin | the same filters (+ `donorId` to expand one donor); `sortBy` `posted` (default, newest first) | 200 `PagedResult<{ feedbackId, donorId, postedByName, eventName, feedbackTypeId, feedbackTypeName, feedback, postedOn, response, respondedByName, respondedOn, canReply }>` |
| `Feedback/GetDonors` | GET | Admin | none | 200 `[{ donorId, donorName }]`: the donors who posted feedback to the organisation |
| `Feedback/Reply` | POST | Admin | `{ feedbackId, response (1 to 500) }` | 200 "Replied Successfully."; 404 (feedback of another organisation); 409 "This Feedback Is Already Replied." |

Type names: 1 Appreciation, 2 Improvement, 3 Positive Notes.

Validator texts: "Select An Organization.", "Select A Valid Event.", "Select A Valid Feedback Type.", "Feedback Is Required.", "Feedback Must Be At Most 500 Characters.", "Select A Feedback.", "Reply Is Required.", "Reply Must Be At Most 500 Characters.", "End Date Cannot Be Before Start Date." (legacy "End Date can not be less than Start Date.").

## Slice B - Surveys, settings, answering

### Survey (Admin; SuperAdmin for the default survey)

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `Survey/GetList` | GET | Admin | paging; `search` (title prefix); `sortBy` `title` (default), `event`, `created` | 200 `PagedResult<{ surveyId, surveyTitle, eventId, eventName, hasImage, questionCount, answeredCount (respondents), canDelete }>`: the organisation's live event surveys |
| `Survey/GetEventPicker` | GET | Admin | none | 200 `[{ eventId, eventName }]`: fund-raising, not-deleted events of the organisation, stored status Active or Completed, without a live survey |
| `Survey/GetDefaultSurveyEvents` | GET | Admin | paging; `search` (event name prefix) | 200 `PagedResult<{ surveyId, surveyTitle, eventId, eventName, hasImage, respondentCount }>`: the organisation's events with answers to the default survey (the Default Survey tab) |
| `Survey/GetDefault` | GET | SuperAdmin | none | 200 `{ surveyId }` (0 when none exists yet) |
| `Survey/GetById?surveyId=` | GET | Admin (own event survey), SuperAdmin (default survey) | the survey | 200 `SurveyDetail`; 404 |
| `Survey/Create` | POST | Admin (event survey), SuperAdmin (default survey) | `SurveyInput` with `eventId` (Admin, required; SuperAdmin: none) | 201 "Saved Successfully." `{ surveyId }`; 404 (event not in the picker rule); 409 "Survey Title Already Exists." / "This Event Already Has A Survey." / "The Default Survey Already Exists." |
| `Survey/Update` | PUT | as `GetById` | `SurveyInput` with `surveyId` (the event cannot change) | 200 "Updated Successfully."; 404 (also a question id that is not of the survey); 409 "Survey Title Already Exists." |
| `Survey/Delete?surveyId=` | DELETE | Admin | the survey | 200 "Deleted Successfully."; 404; 409 "Surveys Once Responded Cannot Be Deleted." |
| `Survey/UploadImage` | POST (multipart) | as `GetById` | `surveyId`, `file` (JPG, PNG or GIF, at most 1 MB) | 200 "Updated Successfully."; 404; 400 the phase-2 image texts ("Select An Image.", the size and type texts) |
| `Survey/GetImage?surveyId=` | GET | Admin, SuperAdmin, Donor (a survey offered to him, answered by him, or shared with him) | the survey | 200 the file (`image/png`, `image/jpeg`, `image/gif`); 404 (no image, file missing, out of scope) |

**SurveyInput**: `{ surveyId (update), eventId (create, Admin), surveyTitle (1 to 100), questions: [{ questionId (0 = new), questionText (1 to 200), questionType (1 Textbox, 2 Single Choice, 3 Multiple Choice), options: [{ optionText (1 to 100) }] }] (1 to 50, in display order) }`. A choice question has 2 to 4 options with distinct texts (ignoring case); a text question has none.

**SurveyDetail**: `{ surveyId, surveyTitle, eventId, eventName, isDefault, hasImage, questions: [{ questionId, questionText, questionType, sortOrder, hasAnswers, options: [{ optionId, optionText, sortOrder }] }] }`.

Update rules:
- an unanswered question is changed in place (options replaced);
- a changed answered question gets a new `questionId`, and the old one is kept, soft-deleted;
- an omitted question is deleted (soft when answered).

Validator texts:
- Title and event: "Survey Title Is Required.", "Survey Title Must Be At Most 100 Characters.", "Select An Event.".
- Questions: "Add At Least One Question.", "A Survey Can Have At Most 50 Questions.", "Question Is Required.", "Question Must Be At Most 200 Characters.", "Select A Valid Question Type.", "Each Question Can Be Entered Only Once." (a repeated `questionId`).
- Options: "Enter Between 2 And 4 Options.", "Option Is Required.", "Option Must Be At Most 100 Characters.", "Each Option Can Be Entered Only Once." (legacy "This option already exist."), "A Textbox Question Has No Options.".

### SurveySetting (Admin) (Q1)

| Action | Verb | Request | Response |
|---|---|---|---|
| `SurveySetting/Get` | GET | none | 200 `{ isDefaultEnabled, isEventEnabled }` (no row: both true; nothing is written) |
| `SurveySetting/Save` | PUT | `{ isDefaultEnabled, isEventEnabled }` | 200 "Updated Successfully."; 400 "Enable Exactly One Survey Type." (legacy "enable any one.") |

### SurveyAnswer (Donor)

| Action | Verb | Request | Response |
|---|---|---|---|
| `SurveyAnswer/GetForEvent?eventId=` | GET | a visible event | 200 `SurveyToAnswer` or `null` when nothing is offered: the event's switch picks the event survey or the default survey; the organisation must have that kind enabled (Q1); already answered by the caller for this event; no live question; 404 (event not visible) |
| `SurveyAnswer/Save` | POST | `{ surveyId, eventId, answers: [{ questionId, answerText (type 1), optionIds (types 2, 3) }] }` | 201 "Saved Successfully."; 404 (not the survey offered for the event, nor shared with the caller (Q2); a question or option not of the survey); 409 "You Have Already Answered This Survey." |
| `SurveyAnswer/GetMine` | GET | paging; `search` (title prefix); `sortBy` `event` (default), `title` | 200 `PagedResult<{ surveyId, surveyTitle, eventId, eventName, hasImage }>`: the surveys the caller answered |
| `SurveyAnswer/GetMyAnswers?surveyId=&eventId=` | GET | an answered survey and event | 200 `SurveyToAnswer` with `answers: [{ questionId, answerText, optionIds }]` (questions removed since then included, marked `isRemoved`); 404 |

**SurveyToAnswer**: `{ surveyId, surveyTitle, eventId, eventName, hasImage, questions: [{ questionId, questionText, questionType, isRemoved, options: [{ optionId, optionText }] }] }`.

Validator texts: "Select A Survey.", "Select An Event.", "Answer At Least One Question." (legacy "Please answer any one question."), "Each Question Can Be Answered Only Once.", "Answer Must Be At Most 100 Characters.", "Select One Option." (single choice), "Select At Least One Option." (multiple choice), "Each Option Can Be Selected Only Once.".

## Slice C - Answered details, reports, sharing

### SurveyReport (Admin; SuperAdmin for the default survey)

| Action | Verb | Request | Response |
|---|---|---|---|
| `SurveyReport/GetSurveys` | GET | none | 200 `[{ surveyId, surveyTitle, isDefault }]` |
| `SurveyReport/GetSummary?surveyId=&eventId=&questionId=` | GET | the survey; `eventId` optional; `questionId` optional | 200 `{ surveyId, surveyTitle, events: [{ eventId, eventName }], questions: [{ questionId, questionText, questionType, isRemoved, answeredCount, options: [{ optionId, optionText, answeredCount, percentage }] }] }`; 404 |
| `SurveyReport/GetRespondents?surveyId=&eventId=&questionId=&optionId=` | GET | paging; `sortBy` `name` (default), `event`; `optionId` needs `questionId` (the legacy option filter) | 200 `PagedResult<{ donorId, donorName, eventId, eventName, answers: [{ questionId, answerText, optionIds }] }>`; 404 |
| `SurveyReport/Export?surveyId=&eventId=` | GET | as `GetSummary` | 200 an `.xlsx` file (summary sheet + answers sheet, at most 10,000 respondents); 404 |

Scope:
- Admin: his organisation's event surveys, and the default survey limited to his organisation's events.
- SuperAdmin: the default survey across all events.

The Answered Details page uses `GetSummary` (without counts shown) and `GetRespondents`. Percentage = the option's count / the question's answered count × 100, rounded to 2 decimals.

### SurveyShare (Q2)

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `SurveyShare/GetDonors?surveyId=` | GET | Admin | paging; `search` (name or e-mail prefix) | 200 `PagedResult<{ donorId, donorName }>`: accepted, not-deleted Donor members of the organisation not yet shared |
| `SurveyShare/GetGroups?surveyId=` | GET | Admin | paging; `search` | 200 `PagedResult<{ groupId, groupName, isFamilyGroup }>`: not-deleted groups of the organisation not yet shared |
| `SurveyShare/Share` | POST | Admin | `{ surveyId, donorIds: [0 to 100], groupIds: [0 to 50] }` (at least one) | 201 "Survey Shared. Mail Is Off, So No Email Was Sent." `{ recipientCount }` (one link per new recipient; members of a group expanded); 200 "This Survey Is Already Shared With The Selected Donors." when no recipient is new; 404 (a survey, donor or group out of scope; nothing saved) |
| `SurveyShare/Resolve` | POST | anonymous | `{ token }` | 200 `{ surveyTitle, organizationName }`; 404 "This Link Is Not Valid Or Has Expired." for any unknown, malformed or no longer valid link (survey deleted, event deleted) |
| `SurveyShare/Open` | POST | Donor | `{ token }` | 200 `{ surveyId, eventId }` (marks the share read); 404 as `Resolve`, also when the caller is not the recipient |

The link is `/survey/{token}`: 43 URL-safe characters (32 random bytes); the server keeps only its SHA-256 hash. No token, address or name is logged.

Validator texts: "Select A Survey.", "Select At Least One Donor Or Group.", "Select At Most 100 Donors.", "Select At Most 50 Groups.", "Each Donor Can Be Selected Only Once.", "Each Group Can Be Selected Only Once.", "This Link Is Not Valid Or Has Expired." (empty or longer than 64 characters).
