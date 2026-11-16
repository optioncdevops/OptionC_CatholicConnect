# Phase 12 - test plan and results

## 1. Scope and environment

- Items 12.1 to 12.3 of `PHASE.md` (the surveys and their questions, the Survey Form and the results, the audit report).
- Database `optionccom_parish` on the development server; the connection string from the Parish API user-secrets (`ConnectionStrings:ConnString`), never written to a file. Scripts 102 to 104, each applied twice with `sqlcmd -C -I -b`.
- Parish API on 5084 (`http` profile for direct runs, `https` profile behind the gateway), gateway on 5080 (`/parish`). Every API and gateway process was stopped after the runs (no listener left on 5084, 5080, 7084).
- Frontend: the `parish` app only (no shared code changed in this phase); `npm run check` from an upper-case `D:\` working directory, never in parallel with a .NET build.

## 2. Automated tests

| Command | Result (2026-11-14) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (after each step) |
| `dotnet test CatholicConnect.slnx --no-build` | every project passes; 8,685 tests (Parish API 4,242, Parish Application 1,940; the phase added 137 API and 44 Application tests to the 4,105 / 1,896 after the reworks: step A +86 / +18, step B +41 / +22, step C +10 / +4) |
| `npm run check` in `parish` (after each step) | tsc, ESLint with zero warnings, Vitest 23 files / 98 tests, build: pass |

New test classes: `Controllers/{Survey,SurveyResponse,AuditReport}/*` with their fakes (`Controllers/SurveyFakes.cs`); `Validators/{Survey,SurveyResponse,AuditReport}/*`; `Security/{Survey,SurveyResponse,AuditReport}AccessTests.cs`; `Services/{Survey,SurveyResponse,AuditReport}/*` with their fakes (`Services/SurveyFakes.cs`).

## 3. Cases

### Database (row checks in the scratchpad check files, each inside a rolled-back transaction; nothing left after each)

| Id | Required | Script | Case | Result | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | 102 | `check_102.sql`: S1 the name rule per parish; Q1 a choice question, the option rules (-6: one option, options on a text question, a repeated option), the text rule (-99), another parish (0), the next order; Q2 an edit keeping the id of a kept option and soft-deleting a removed one; the get and list; D1 the delete of a survey with its questions | all PASS | Pass |
| DB-2 | Yes | 103 | `check_103.sql`: A1 a save; once per user (-99); a missing required answer (-7); two options on a single choice, an option of another question, a text on a choice question, a blank text (-6); no answer (-8); a closed survey, another parish, a survey without questions (0); the text trimmed; the open list with the answered flag; the form; the results with a removed option still counted; the text answers; nothing for another parish | all PASS (after the revisions of section 5) | Pass |
| DB-3 | Yes | 104 | `check_104.sql`: Y1 the four counts per year, live rows of the parish only, by the sacrament date, the year bounds; Y2 one category with the others NULL and a year without rows 0; Y3 a reversed range, 51 years and an unknown category answer no row, 50 years 50 rows | all PASS | Pass |
| DB-4 | Yes | 102 to 104 | volume checks on 100,000 rolled-back rows, figures in each script header: the survey list page 1 3 + 30 + 553 reads, page 5,000 882 + 30 + 553; the results 3 + 312 + 2,739 + 663 reads on 100,002 responses; text answers page 5,000 306 + 30 + 20; the audit report range seeks 214 / 873 / 797 / 899 reads over 50 years | within the budget | Pass |
| DB-5 | Yes | 102 to 104 | static checks: no `SELECT *`, cursor, `NOLOCK` or dynamic SQL; every object in `Parish`; every multi-table write in a transaction | none found | Pass |

### API (each script run direct on 5084 and through the gateway on 5080)

| Script | Cases | Covers | Direct | Gateway |
|---|---|---|---|---|
| `e2e-phase12-surveys.ps1` | 7 | rights, the surveys and the name rule per parish, the questions with the text rule, the option rule and a survey of another parish, an option kept by its text on an edit while a removed one is soft deleted, the deletes with the cascade, cleanup | 7 / 7 | 7 / 7 |
| `e2e-phase12-survey-form.ps1` | 8 | rights, the open list, the form of an open, closed and empty survey and of another parish, the refused answers, the answers once per person with Read Only, the results and text answers without names and not for another parish, an option removed after answers kept in the results, cleanup | 8 / 8 | 8 / 8 |
| `e2e-phase12-audit-report.ps1` | 7 | rights, all categories by the registration and sacrament dates with deleted rows and another parish left out, one category with the others null, the refused ranges and category, 50 years, another parish's own counts, cleanup | 7 / 7 | 7 / 7 |

### Browser (owner)

| Id | Required | Case | Status |
|---|---|---|---|
| UI-1 | Yes | Survey: add a survey (it opens for questions), add a text, a single choice and a multiple choice question with options, edit a question's options, the order, Delete a question and a survey; View as Read Only | Not Run |
| UI-2 | Yes | Survey Form: as a parishioner, the open surveys, Answer with a required question left empty (the message), send, the survey shown answered with its date | Not Run |
| UI-3 | Yes | Survey Results: from the Surveys list, the response count, the bar chart of each choice question, the text answers paged | Not Run |
| UI-4 | Yes | Audit Report: the default five years, a category, more than 50 years refused, the totals, charts and table | Not Run |

## 4. Coverage check (legacy against the new cases)

| Legacy | New | Case |
|---|---|---|
| `Survey/*` category and question actions (8 called) | `Survey/*` (10 survey and question actions) | E12A-02 to E12A-06, DB-1 |
| `Survey/GetSurveyQuestionbyParishId`, `SaveSurveyAnswerDetails` | `SurveyResponse/GetOpenSurveys`, `GetSurveyForm`, `SaveSurveyResponse` | E12B-02 to E12B-05, DB-2 |
| none (no results page in the legacy, Inventory E Q7) | `Survey/GetSurveyResults`, `GetSurveyTextAnswers` | E12B-06, E12B-07, DB-2 |
| `AuditReport/GetAuditReportYearly` | `AuditReport/GetAuditReport` | E12C-02 to E12C-06, DB-3 |
| `Survey/GetAuditReportDetails` (defined, not called) | not built (Not Required, Inventory E section 10) | - |

Every legacy page of the phase has a `MAPPING.md` row with a final state (Tested).

## 5. Defects found

- `GetSurvey` answered 500 ("expects parameter '@ActionId'"): the grid read of the survey list and the single read of a survey used the same result type on the same procedure, so Dapper reused a cached entry without a parameter reader. The list now reads `SurveyListResult` and the get `SurveyResult` (derived).
- 103: the text answers were paged after the join (page 5,000: 103,129 reads of `SurveyResponse`); the page is now chosen on the index first and `IX_SurveyAnswer_Question` is keyed (QuestionId, OptionId, Id), by a re-runnable block.
- 103: the form of a closed survey and the results for another parish answered 500 ("The reader has been disposed"): the procedure returned before any result set; actions 2 and 4 now answer every result set, empty when not found.
- Each 103 revision was made the same day, before any other use of the script, and is recorded in its header.

## 6. Result

Every Required automated, database and API case passes. The owner's browser cases UI-1 to UI-4 are Not Run, so the phase is in `Testing`, not `Closed`.
