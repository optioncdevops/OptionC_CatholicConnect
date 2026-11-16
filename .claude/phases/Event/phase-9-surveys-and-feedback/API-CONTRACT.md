# Phase 9 - API contract for the frontend (`event`, `event-portal`): Surveys, Event Evaluations, Participant Surveys

Written from the design (`PHASE.md` section 2, decisions P9-1 to P9-14) before the code, then kept in step with it; a change of a name after this point is logged in `LOG.md` and here. Base URL through the gateway: `http://localhost:5080/event/api/v1/` (direct: `http://localhost:5085/api/v1/`). Every staff call needs `Authorization: Bearer <token>` of a **staff** sign-in; `ParticipantSurvey/*` needs the **participant** token. Routes are `{Controller}/{Action}`; ids go in the query string; add and update take a JSON body; the image upload is `multipart/form-data`.

## Envelope, rights and common rules

Same as phase 7 (`../phase-7-operations/API-CONTRACT.md`): the envelope `{ statusCode, statusMessage, resultData, errors, traceId, timestamp }`, the HTTP status equals `statusCode`, `statusMessage` is Title Case and shown **unchanged** in the toast titled with the page name ("Surveys", "Survey Details", "Survey Results", "Event Evaluations", "My Surveys"); 400 = validation (`errors: [{ field, message }]`), 401 only signs out, 403 no right, 404 "No Record Found.", 500 "An Internal Server Error Occurred.".

- **Rights**: `Survey/*` needs **Surveys** (40, new); `Evaluation/*` needs **Event Evaluations** (27). Read Only may call every `GET`; `POST`, `PUT`, `DELETE` answer 403 for it.
- A survey, event or attendee of another parish, or a deleted survey: **404**.
- Never send `parishId`, `createdBy`, `updatedBy`, a respondent id, a participant id or an e-mail address of a recipient: they are not read.
- Paged lists: `pageNumber`, `pageSize` (1 to 100), `search` (prefix, max 100), `sortBy`, `sortDescending`.
- Enumerations: `audience` 1 Participants, 2 Donors (Donor phase 5, refused here), 3 Staff evaluation; `status` 1 Draft, 2 Published, 3 Closed; `questionType` 1 Text, 2 Single Choice, 3 Multiple Choice.

## Surveys (`Survey`, feature 40)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Survey/GetSurveys` (+ paging; `eventScope` 1 Event Surveys / 2 Default Surveys, `audience` 1 or 3, optional `eventId` (scope 1); `sortBy` `title` / `created` (default, newest first); search = title prefix) | - | 200 paged `SurveyRow[]` |
| GET | `Survey/GetSurveyById?id` (`id=0` = blank form) | - | 200 `{ survey: SurveyDetail \| null, events: [{ id, name }] }` (the events of the parish for the event picker) |
| GET | `Survey/GetSurveyImage?id` | - | the PNG or JPEG file; 404 when none |
| GET | `Survey/GetSurveyResults?id&eventId` (`eventId` optional for a default survey: all events) | - | 200 `{ surveyId, title, eventId, responseCount, questions: [{ id, text, questionType, answerCount, options: [{ id, text, count }] }] }` |
| GET | `Survey/GetSurveyTextAnswers?id&questionId&eventId` (+ paging, newest first) | - | 200 paged `[{ answerText, submittedAt }]` |
| GET | `Survey/GetSurveyRespondents?id&eventId` (+ paging; `sortBy` `submitted` (default) / `name`) | - | 200 paged `[{ responseId, name, email, eventName, submittedAt }]` |
| POST | `Survey/SaveSurvey` | `SurveyInput` | 201 new id |
| POST | `Survey/UploadSurveyImage?id` | multipart part `file` | 200 "Saved Successfully." (replaces the previous image) |
| POST | `Survey/ShareSurvey?id&eventId` | `{ attendeeIds: [1, 2], subject, message }` (1 to 200 ids, each once) | 200 "Saved Successfully." with `{ recorded, status: "Not Sent" }` while mail is off |
| PUT | `Survey/UpdateSurvey?id` | `SurveyInput` | 200 "Updated Successfully." |
| PUT | `Survey/SetSurveyStatus?id&status` | - | 200 "Updated Successfully." |
| DELETE | `Survey/DeleteSurvey?id` | - | 200 "Deleted Successfully." (soft delete; the responses stay) |
| DELETE | `Survey/DeleteSurveyImage?id` | - | 200 "Deleted Successfully." |

`SurveyInput`: `{ title, eventId (null = default survey of the parish), audience (1 or 3), status, questions: [{ id (0 or absent = new), text, questionType, isRequired, options: [{ id (0 = new), text }] }] }` (questions and options in the order shown). `SurveyRow`: `{ id, title, eventId, eventName, audience, status, hasImage, questionCount, responseCount, createdAt }`. `SurveyDetail`: `SurveyRow` + `questions` (with their ids and `options`) + `isLocked` (true once a response exists: only `title`, `status` and the image may change).

Rules (server): "Survey Title Is Required And Must Be At Most 100 Characters." (409 "A Survey With This Title Already Exists."); "Add Between 1 And 50 Questions."; "Question Text Is Required And Must Be At Most 200 Characters."; "Question Type Must Be Text, Single Choice Or Multiple Choice."; "A Choice Question Needs Between 2 And 20 Options."; "Option Text Is Required And Must Be At Most 100 Characters."; "This Option Already Exists." (same question, any case); "Status Must Be Draft, Published Or Closed."; the event not of the parish: 422 "The Selected Event Is Not Valid."; a structure change after a response: 409 "This Survey Already Has Answers. Only The Title, The Image And The Status Can Change."; 200 live surveys: 409 "A Parish Can Have At Most 200 Surveys Of This Kind.". Image: "The Survey Image Must Be A PNG Or JPEG Image.", "The Survey Image Must Be At Most 1 MB.", "The File Name Must Be At Most 100 Characters.". Share: "Select Between 1 And 200 Attendees, Each Once.", "Subject Is Required And Must Be At Most 150 Characters.", "Message Is Required And Must Be At Most 2000 Characters."; a survey that is not Published: 409 "Only A Published Survey Can Be Shared."; an attendee not of the event: 422 "The Selected Attendees Must Belong To This Event."; no selected attendee has an e-mail address: 422 "None Of The Selected Attendees Has An Email Address." (added with the backend). `PUT Survey/SetSurveyStatus?id&status` answers 400 "Status Must Be Draft, Published Or Closed." for another status.

## Event Evaluations (`Evaluation`, feature 27)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Evaluation/GetEvaluations` (+ paging; `sortBy` `start` (default, newest first) / `name`; search = event name prefix) | - | 200 paged `[{ eventId, eventName, startsAt, evaluationCount, myEvaluationAt }]` (the events of the parish) |
| GET | `Evaluation/GetEventEvaluation?eventId` | - | 200 the results of the event's evaluation form, as `Survey/GetSurveyResults`, plus `respondents: [{ name, submittedAt }]` (at most the staff of the parish); 404 when no form is published |
| GET | `Evaluation/GetEvaluationForm?eventId` | - | 200 `{ eventName, survey: SurveyDetail, answers: [{ questionId, optionIds, answerText }] }` (the user's own answers, empty before the first save); 404 "No Evaluation Form Is Published For This Parish." |
| POST | `Evaluation/SaveEvaluation?eventId` | `{ surveyId, answers: [{ questionId, optionIds: [], answerText }] }` | 200 "Saved Successfully." (the first save) or "Updated Successfully." (again) |

Rules: an answer text at most 1000 ("An Answer Must Be At Most 1000 Characters."); a required question unanswered: 422 "Answer Every Required Question."; a single-choice question with more than one option, or an option not of its question: 422 "An Answer Is Not One Of The Allowed Options."; the form is the newest Published staff survey of the event, else of the parish (decision P9-10).

## Participant Surveys (`ParticipantSurvey`, participant token)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `ParticipantSurvey/GetMySurveys?bookingId` | - | 200 `{ eventName, items: [{ surveyId, title, hasImage, questionCount, isAnswered, answeredAt }] }` (Published participant surveys of the event and default ones of its parish); 404 for a booking of another participant or not Confirmed |
| GET | `ParticipantSurvey/GetMySurvey?bookingId&surveyId` | - | 200 `{ survey: SurveyDetail, answers: [...] }` (`answers` filled once answered: read only) |
| GET | `ParticipantSurvey/GetMySurveyImage?bookingId&surveyId` | - | the PNG or JPEG file; 404 |
| POST | `ParticipantSurvey/SaveMySurvey?bookingId&surveyId` | `{ answers: [{ questionId, optionIds: [], answerText }] }` | 201 "Saved Successfully." |

Rules: as the evaluation answers; a second answer: 409 "You Have Already Answered This Survey."; a Closed or Draft survey: 409 "This Survey Is Not Open For Answers.".

## Summary of the 21 endpoints

Survey 13, Evaluation 4, ParticipantSurvey 4.
