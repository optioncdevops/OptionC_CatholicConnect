# Phase 12 - summary

## Result

Phase 12 (Church Health: the surveys, the Survey Form with the results, the audit report) is built and tested against the development database, direct and through the gateway, in three steps (A to C). State: `Testing` (the owner's browser check is open; decisions P70 to P72 are defaults, README questions 44 to 46).

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 3 | `102_Parish_Survey.sql`, `103_Parish_SurveyResponse.sql`, `104_Parish_AuditReport.sql` |
| Tables | 5 | `Parish.Survey`, `SurveyQuestion`, `SurveyQuestionOption` (A); `Parish.SurveyResponse`, `SurveyAnswer` (B) |
| Table types | 2 | `Parish.SurveyOptionType`, `Parish.SurveyAnswerType` |
| Indexes on existing tables | 1 | `IX_Family_RegisteredOn` (C) |
| Procedures | 4 | `usp_Survey_Manage` (1 to 5; re-created by 103 with the response count), `usp_SurveyQuestion_Manage` (1 to 5), `usp_SurveyResponse_Manage` (1 to 5), `usp_AuditReport_Yearly` |
| Endpoints | 16 | Survey 12 (10 survey and question actions, the results and the text answers), SurveyResponse 3, AuditReport 1; 16 action names |
| Unit tests | +137 API, +44 Application | Parish 4,242 + 1,940; solution 8,685 |
| E2E | 22 cases in 3 scripts | surveys 7, survey form 8, audit report 7 |
| Frontend | 3 modules | `modules/surveys` (`/surveys`, `/add-survey`, `/edit-survey`, `/survey-results`), `modules/survey-form` (`/survey-form`, `/answer-survey`), `modules/audit-report` (`/audit-report`); `PENDING_PATHS` from 20 to 17 |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings after every step.
- `dotnet test CatholicConnect.slnx --no-build`: every project passes, 8,685 tests.
- Scripts 102 to 104 applied twice each; `check_102` to `check_104` all PASS (rolled back); the volume checks in the script headers.
- The three e2e scripts pass direct and through the gateway (`TEST.md` section 3).
- `npm run check` in `parish`: 23 files / 98 tests, zero lint warnings, build.

## Differences from the plan

- The backend agent of step A stopped on the usage limit before writing a file; every backend of the phase was built inline, the tests too.
- The results got a second endpoint, `Survey/GetSurveyTextAnswers`, so the text answers are paged on the server instead of being returned with the counts (backend rule 0.28).
- The Survey Form lists the open surveys paged, with the caller's answered flag; an answered survey opens read only with its date (the answers are not shown back).
- The audit report shows a total and a bar chart per category with the shared Recharts card instead of the legacy Highcharts stacked column; the table keeps every count.
- Script 103 was revised twice the same day before any other use (the index and the paging of the text answers; the empty result sets); the revisions are in its header.

## Legacy defects fixed / not reproduced

- Anonymous controllers, the parish and the user taken from the browser: every action needs the menu right (Survey 87, Survey Form 90 with Read Only enough to answer, Audit Report 88), the caller is the token's.
- The options stored as a comma list, the answers as three comma lists split in a WHILE loop, a transaction opened for a read and never rolled back: option rows matched by text on an edit (the answers keep a removed option), table-valued parameters, one set-based save in a transaction.
- The delete of a survey category left its questions active: the questions go with the survey.
- One answer set per user in a lifetime: one response per user and survey.
- The audit report counted the sacraments by the date the record was typed, used `YEAR()` predicates and a recursive CTE that fails beyond 100 years: the sacrament dates, SARGable ranges, a numbers table, at most 50 years.

## Not done / deferred

- `Survey/GetAuditReportDetails` (defined, never called by the legacy app): Not Required.
- The dashboard tiles of the surveys and the audit report come with phase 13 if the owner wants them.

## Open items

- README questions 44 to 46 (defaults P70 to P72).
- The owner's browser click-through (`TEST.md` UI-1 to UI-4).

## Next phase

Phase 13 (the dashboard, reports, custom reports, print and export) from Inventory F and `MAPPING.md`; the alerts of phase 9 once the provider is chosen (P55).
