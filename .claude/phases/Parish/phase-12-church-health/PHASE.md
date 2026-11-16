# Phase 12 - Church health: surveys, the survey form, the audit report

State: Testing (built and tested 2026-11-14; the owner's browser check is open) | Depends on: phase 0 (rights), phase 3 (families, members), phase 5 (the registers: baptism, confirmation, matrimony dates) | Legacy pages: `view-survey-details`, `survey-Categories`, `survey-questions`, `audit-report` (`Doc/Migration/ParishPortal/Inventory/E_communication_facility_accounts_health.md` section 8) | Decisions: README section 2, P70 to P72 (defaults; questions 44 to 46 of section 6) | New objects (planned): 5 tables, 3 procedures, 3 controllers (about 16 endpoints), 3 frontend modules, scripts from 102

## 1. Scope (items)

| Item | Old page / API | Old DB | New page | New API | New DB | Step | State |
|---|---|---|---|---|---|---|---|
| 12.1 | Surveys and their questions (`view-survey-details`, `survey-Categories`; `Survey/*` 8 actions, anonymous) | `Parish.Survey_Category`, `Survey_Questions` (options as a comma list), `Survey_FieldTypes`; `ManageSurveyCategoryDetails`, `ManageSurveyQuestionDetails`, `GetSurveyDetails`, `GetSurveySupportDatabyId` | `/surveys` (list), `/add-survey`, `/edit-survey` (the survey with its Questions card and question dialog) | `Survey/*` (feature 87) | `Parish.Survey`, `Parish.SurveyQuestion`, `Parish.SurveyQuestionOption`; `Parish.usp_Survey_Manage`, `Parish.usp_SurveyQuestion_Manage` | A | Tested |
| 12.2 | Survey form (`survey-questions`; `Survey/GetSurveyQuestionbyParishId`, `SaveSurveyAnswerDetails`) and a results page (new, Inventory E Q7) | `Parish.SaveSurveyAnswerData` (one answer set per user in a lifetime); `GetSurveyQuestions`, `SaveSurveyAnswer` (a WHILE loop over three split strings) | `/survey-form` (the active surveys, then the form of one), `/survey-results` (per survey, from the Surveys list) | `SurveyResponse/*` (feature 90, Read Only enough), the results on `Survey/GetSurveyResults` (feature 87) | `Parish.SurveyResponse`, `Parish.SurveyAnswer`; `Parish.usp_SurveyResponse_Manage` | B | Tested |
| 12.3 | Audit report (`audit-report`; `AuditReport/GetAuditReportYearly`) | `Parish.GetParishAuditRepotYearly` (by the date a record was typed, `YEAR()` predicates, recursive CTE) | `/audit-report` (filters, bar chart, table) | `AuditReport/GetYearly` (feature 88) | `Parish.usp_AuditReport_Yearly` | C | Tested |

## 2. Design

### Decisions (defaults, owner to confirm: README questions 44 to 46)
- **P70 Surveys.** The legacy survey category becomes the survey: name unique per parish among the live ones (100), description (500), active flag. A question belongs to one survey: text unique within the survey (200), field type 1 Text, 2 Single Choice, 3 Multiple Choice, required, order; options as rows (`Parish.SurveyQuestionOption`, at least two for a choice question, each at most 50 characters, no duplicates; none for a text question). Deleting a survey deletes its questions (soft); a question with answers can still be deleted (soft, the answers keep it).
- **P71 Responses.** The Survey Form lists the active surveys with at least one live question; the user answers one survey once (one response per user per survey; the legacy: once per lifetime), no change after sending; the server checks the required questions, the option ids of the question, one option for a single choice, the text length (1000). Results per survey for the Survey right: the response count, per question the count of each option, the text answers (no names).
- **P72 Audit report.** Per year from From Year to To Year (at most 50 years): families by `RegisteredOn`, baptisms by `BaptismDate`, confirmations by `ConfirmationDate`, matrimonies by `MarriageDate`, live rows of the parish; SARGable date ranges; a year table instead of a recursive CTE; categories All (0), 1 Families, 2 Baptisms, 3 Confirmations, 4 Matrimonies.

### Step A - surveys and questions (script 102)
- `Parish.Survey` (Id, ParishId, Name nvarchar(100), Description nvarchar(500), IsActive, soft delete, audit; `UX_Survey_Name` (ParishId, Name) live, `IX_Survey_List`).
- `Parish.SurveyQuestion` (Id, SurveyId, QuestionText nvarchar(200), FieldType tinyint 1 / 2 / 3, IsRequired, SortOrder, soft delete, audit; `UX_SurveyQuestion_Text` (SurveyId, QuestionText) live, `IX_SurveyQuestion_SurveyId`).
- `Parish.SurveyQuestionOption` (Id, QuestionId, OptionText nvarchar(50), SortOrder; `UX_SurveyQuestionOption_Text`); `Parish.SurveyOptionType` (table type: SortOrder, OptionText).
- `Parish.usp_Survey_Manage` 1 insert, 2 update, 3 delete (with its questions), 4 get (with the question count), 5 list (paged; search prefix of the name; sort name / status / createdAt; the question count; the response count comes with step B).
- `Parish.usp_SurveyQuestion_Manage` 1 insert (with its options), 2 update (options matched by their text: a kept text keeps its row and its answers, a new one is added, a removed one is soft deleted), 3 delete, 4 get (with options), 5 list of one survey (bounded, by order).
- API `SurveyController` (feature 87): `GetSurveys`, `GetSurvey`, `SaveSurvey`, `UpdateSurvey`, `DeleteSurvey`, `GetSurveyQuestions`, `GetSurveyQuestion`, `SaveSurveyQuestion`, `UpdateSurveyQuestion`, `DeleteSurveyQuestion`.
- Frontend `modules/surveys`: the list, the form page with the Questions card (dialog with the options editor). A saved add opens the edit form so the questions can be added. Built 2026-11-14: e2e `e2e-phase12-surveys.ps1` 7/7 direct and through the gateway.

### Step B - the survey form and the results (script 103)
- `Parish.SurveyResponse` (Id, SurveyId, UserId, SubmittedAt; `UX_SurveyResponse_User` (SurveyId, UserId)), `Parish.SurveyAnswer` (ResponseId, QuestionId, OptionId NULL, AnswerText nvarchar(1000) NULL; key (ResponseId, QuestionId, OptionId)); table type of the answers.
- `Parish.usp_SurveyResponse_Manage` 1 the open surveys of the caller (answered or not, paged), 2 one survey's form (questions and options, with the answered flag: the page shows an answered survey read only), 3 save (checks, one transaction), 4 results of a survey (feature 87), 5 the text answers of a question (paged, feature 87). Actions 2 and 4 answer empty result sets when the survey is not open or not found. `Parish.usp_Survey_Manage` re-created with the response count.
- API `SurveyResponseController` (feature 90; the save `ReadIsEnough`): `GetOpenSurveys`, `GetSurveyForm`, `SaveSurveyResponse`; `Survey/GetSurveyResults` and `Survey/GetSurveyTextAnswers` (feature 87).
- Frontend `modules/survey-form` (`/survey-form`, `/answer-survey`), the results page in `modules/surveys` (`/survey-results`). Built 2026-11-14: e2e `e2e-phase12-survey-form.ps1` 8/8 direct and through the gateway.

### Step C - the audit report (script 104)
- `Parish.usp_AuditReport_Yearly` (@ParishId, @FromYear, @ToYear, @Category): one row per year with the counts asked; the plan check on 100,000 rows per register.
- API `AuditReportController` (feature 88): `GetAuditReport` (query FromYear, ToYear, Category).
- Frontend `modules/audit-report`: the filters, the shared `BarChartCard`, the table. Built 2026-11-14 with `IX_Family_RegisteredOn`: e2e `e2e-phase12-audit-report.ps1` 7/7 direct and through the gateway.

## 3. Optimisations
- The legacy stored the options as a comma list and the answers as three strings split in a WHILE loop: rows and a table-valued parameter, one set-based insert in a transaction.
- The legacy audit report used `YEAR(column)` predicates and a recursive CTE (100 years at most): date ranges on indexed columns and a year table.
- Every controller of the area was anonymous and took the parish and user ids from the browser: the token's parish and user, a feature right on every action.

## 4. Work breakdown
- [x] Step A: script 102, backend, tests, e2e, frontend, notes (2026-11-14)
- [x] Step B: script 103, backend, tests, e2e, frontend, notes (2026-11-14)
- [x] Step C: script 104, backend, tests, e2e, frontend, notes (2026-11-14)
- [x] TEST.md, SUMMARY.md, MAPPING 12.1 to 12.3, PHASES, the architecture notes (2026-11-14)

## 5. Definition of done
The gates of the legacy-migration skill section 6: every item with a final state; the scripts applied twice, the list plans checked on 100,000 rows; build 0 / 0 and every test passing; `npm run check` in `parish`; the e2e scripts direct and through the gateway; SUMMARY, LOG, TEST, MAPPING, PHASES and both note places updated; no secret in a file.
