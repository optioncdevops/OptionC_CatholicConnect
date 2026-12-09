# Phase JP1b - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API that was already running on port 5090 (https profile, started outside this work) is an older build: it answers 404 for the JP1b endpoints, so it was left running and the JP1b build was started from an ignored artifacts folder on `http://localhost:5091` (Development environment). Connection strings given to the API and the scripts as environment variables, never written to a file. Test data: fictional accounts at `example.invalid`, jobs titled "E2E JP1b" and templates named "E2E JP1b ...", removed by the script; the database checks run inside a transaction that is rolled back.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd -C -I -b -i Source/Database/2.Script/694_JobPortal_ApplicationForm.sql` (twice, final text) | exit 0 twice (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-1b-application-forms/db-test-694-forms.sql` | 18 PASS, 0 FAIL (H1 to H22; H7 to H11 counted as one case; H13 holds 23 invalid sets), rolled back (2026-12-04) |
| plan check in `db-test-694-forms.sql`: `usp_FormTemplate_Manage` 5 on 3,000 rolled-back templates (150 of the poster's parish) | seek on `UX_FormTemplate_UnitKind_UnitId_Name`; `FormTemplate` 3 to 5 logical reads; 47 ms and 16 ms (2026-12-04) |
| JP1a database tests after 694: `db-test-691-job.sql`, `db-test-692-review-fixes.sql` | 26 / 26 PASS, 7 / 7 PASS (2026-12-04) |
| `dotnet build CatholicConnect.slnx --no-incremental --artifacts-path Source/Backend/bin/jp1b-art` | 0 warnings, 0 errors (2026-12-04). A build into the usual `bin` folders could not copy its output while the running API (5090) and gateway (5080) hold their DLLs open (MSB3027); the compile itself is the same |
| `dotnet test CatholicConnect.slnx --no-build --artifacts-path Source/Backend/bin/jp1b-art` | 21 projects, 23,919 passed, 0 failed; JobPortal API 254, JobPortal Application 140, Gateway 101 (2026-12-04) |
| `Source/Tests/E2E/JobPortal/phase-1b-application-forms/e2e-phase1b.ps1 -BaseUrl http://localhost:5091` (twice) | 25 / 25 passed both runs (2026-12-04) |
| `Source/Tests/E2E/JobPortal/phase-1a-job-post/e2e-phase1a.ps1 -BaseUrl http://localhost:5091` (regression, twice) | 31 / 31 passed both runs (2026-12-04) |
| `Source/Tests/E2E/JobPortal/phase-0-foundation/e2e-phase0.ps1 -BaseUrl http://localhost:5091` (regression) | 13 / 13 passed (2026-12-04) |
| After the dev stack was restarted on the JP1b build (API https profile on 5090, gateway https on 5080): `e2e-phase1b.ps1`, `e2e-phase1a.ps1`, `e2e-phase0.ps1` against `https://localhost:5090` and through the gateway `https://localhost:5080/job-portal` | 25 / 25, 31 / 31, 13 / 13 passed on both (2026-12-04) |
| `dotnet build CatholicConnect.slnx --no-incremental` in place (after the restart freed `bin`) | 0 warnings, 0 errors (2026-12-04) |
| **Security and standards review fixes (2026-12-04):** `sqlcmd -C -I -b -i Source/Database/2.Script/695_JobPortal_ApplicationForm_ReviewFixes.sql` (twice) | exit 0 twice |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-1b-application-forms/db-test-695-review-fixes.sql` | 7 PASS, 0 FAIL (R1 to R7), rolled back |
| re-runs after 695: `db-test-694-forms.sql`, `db-test-691-job.sql`, `db-test-692-review-fixes.sql` | 18 PASS, 26 / 26 PASS, 7 / 7 PASS; the template plan check again 3 to 5 logical reads (62 ms and 16 ms) |
| dev stack stopped (`dev-down.ps1`, and the dev server on 5190), `dotnet build CatholicConnect.slnx --no-incremental` in place | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx --no-build` | 21 projects, 23,950 passed, 0 failed; JobPortal API 269, JobPortal Application 147, Core 275, Unified 871, Gateway 101 |
| dev stack restarted; `e2e-phase1b.ps1`, `e2e-phase1a.ps1`, `e2e-phase0.ps1` against `https://localhost:5090` and through the gateway `https://localhost:5080/job-portal` | 30 / 30, 31 / 31, 13 / 13 passed on both. The first JP1b run answered 500 instead of 413 for E1b-25 (the shared `GlobalExceptionHandlerMiddleware` turned Kestrel's `BadHttpRequestException` into a 500); fixed in the middleware, then 30 / 30 |

## Cases

### Database (`db-test-694-forms.sql`)

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| H1 | Yes | save a form of every kind | 1; 9 questions in order, 7 options, Yes / No texts set by the server, help text trimmed, an empty help text NULL | Pass |
| H2 | Yes | get the form (ActionId 1) | three result sets: the job, its questions, their options | Pass |
| H3 | Yes | save again with the ids sent back, a text changed, questions removed, one added | 1; kept ids unchanged, removed questions and their options gone | Pass |
| H4 | Yes | another unit's Poster saves the form | -1, the form unchanged | Pass |
| H5 | Yes | a Closed job (published, then closed) | -4 | Pass |
| H6 | Yes | locked: the same questions and a new optional one | 1 | Pass |
| H7-H11 | Yes | locked: a changed text, a text changed only in letter case, a removed question, a new required question, a changed screen-out flag | -7 each | Pass |
| H12 | Yes | locked: the same questions in another order | 1 | Pass |
| H13 | Yes | 23 invalid question sets: NULL, not JSON, an object instead of an array, elements that are not objects, kind 0, 10 and "abc", a blank text, a 301-character text, a 501-character help text, an option on a short text, a Yes / No with one option or both screen-out, a choice with 1 or 21 options, two options equal ignoring case, an empty or 151-character option text, options as an object or a string, the id "x", the id of a question of another job, 21 questions | -6 each, nothing written | Pass |
| H14 | Yes | unlocked: an empty set | 1, no question left | Pass |
| H15 | Yes | duplicate the job | the copy has the same questions and options under new ids, `FormLockedAt` NULL | Pass |
| H16 | Yes | template insert with ids in the set, then get | new id, name trimmed, modes, 2 questions, 2 options; ids sent are ignored | Pass |
| H17 | Yes | template update; a name taken by another live template (insert and update, any letter case) | 1 with the questions replaced; -8, -8 | Pass |
| H18 | Yes | another unit's Poster | update -1, delete -1; the same name is free in its own unit | Pass |
| H19 | Yes | template rules; an account that is not a Poster | empty name -6, mode 0 -6, choice without options -6; template -2, job form -2 | Pass |
| H20 | Yes | template delete, delete again, reuse the name | 1, -1, the name saved again | Pass |
| H21 | Yes | `usp_JobForm_Manage` unknown ActionId | THROW 50001 | Pass |
| H22 | Yes | `usp_FormTemplate_Manage` unknown ActionId | THROW 50001 | Pass |

### Database (`db-test-695-review-fixes.sql`, review fixes)

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| R1 | Yes | a job form question set of exactly 600,000 characters, then of 600,001 | 1, then -6 (32 ms) | Pass |
| R2 | Yes | a 2,000,000-character question set | -6 before any OPENJSON (0 ms) | Pass |
| R3 | Yes | job form texts with tab, CR, LF and space around them; a help text of whitespace only | stored trimmed; the help text NULL | Pass |
| R4 | Yes | an option text of a tab and a line feed only | -6 | Pass |
| R5 | Yes | template name and texts with tab, CR and LF around them | stored trimmed | Pass |
| R6 | Yes | template insert and update with a question set over the limit | -6, -6 | Pass |
| R7 | Yes | a template name of whitespace only; a name taken once trimmed | -6; -8 | Pass |

### Backend unit tests (new in JP1b)

| Area | File | What |
|---|---|---|
| Controller | `API.Tests/Controllers/Job/JobControllerTests.cs` | GetJobForm (GET) and SaveJobForm (PUT): verb, catalog name, one service call with the argument; SaveJobForm 404 / 403 / 409 / 422 / 500 passed through; GetJobForm 404 |
| Controller | `API.Tests/Controllers/FormTemplate/FormTemplateControllerTests.cs` | `[Authorize]` and `[PosterAccess]`, no anonymous action; five actions with their verbs and names; Save 201 / 403 / 409 / 422 / 500; Update 404 / 409; Get and Delete 404 |
| Validators | `API.Tests/Validators/Job/JobFormValidatorsTests.cs` | a valid form, an empty form, every kind without options, 20 questions; refusals with their messages: job id, 21 questions, null list, kind 0 / 10, text missing or too long, help text too long, options on a short text, Yes / No with 1 or 3 options or both screen-out, choice with 1 or 21 options, option text missing or too long or repeated ignoring case, every option screen-out, ids 0 / negative / repeated (also across questions) |
| Validators | `API.Tests/Validators/FormTemplate/FormTemplateValidatorsTests.cs` | a valid template; name missing or too long, modes 0 / 4, an invalid question, update id 0, the update runs the template rules, sort whitelist Name / UpdatedAt, page size 0 |
| Service | `Application.Tests/Services/Job/JobServiceTests.cs` | GetJobFormAsync found / not found / error; SaveJobFormAsync done (200 "Updated successfully.", the job id) and every refusal: -1 404, -2 403, -4 409, -6 422 "The application form is not valid...", -7 409 "This form is locked...", -8 and -3 500; error 500; PublishJobAsync answers 500 for -7 and -8 |
| Service | `Application.Tests/Services/FormTemplate/FormTemplateServiceTests.cs` | list, get found / not found / error; save 201 with the new id, update 200 with the template id; -1 404, -2 403, -6 422, -8 409 "A form template with this name already exists.", -7 and -4 500; delete 200, -1 404, -2 403, -8 500; errors 500 |

| Review fixes | `API.Tests/Validators/Job/JobFormValidatorsTests.cs`, `FormTemplateValidatorsTests.cs` | raw length checked before the trim (a text, help text, option text or name over the limit only because of whitespace is refused); a text or name of tabs and line breaks only refused; a null question answers "Each question is required."; a Yes / No option text over 150 answers "Each option text must be at most 150 characters.", null Yes / No texts are valid; two options equal after trimming a tab refused |
| Review fixes | `API.Tests/Controllers/Job/JobControllerTests.cs`, `FormTemplateControllerTests.cs` | SaveJobForm, SaveFormTemplate and UpdateFormTemplate carry `[RequestSizeLimit]` of `FormLimits.RequestMaxBytes`; UpdateFormTemplate calls `UpdateFormTemplateAsync` |
| Review fixes | `Application.Tests/Services/FormTemplate/FormTemplateServiceTests.cs` | Save and Update split: save refusals (403, 422, 409, NotFound and FormLocked 500); `UpdateFormTemplateAsync` done 200 and refusals 404 / 403 / 422 / 409 / 500, error 500 |
| Review fixes | `Application.Tests/Services/Job/JobServiceTests.cs` | `FormQuestionsDTO.ToSqlJson()` trims the texts and leaves the request unchanged (exact JSON) |
| Review fixes | `Unified.Tests/ConversionHelperTextTests.cs` | `TrimSqlWhitespace` trims tab, LF, CR and space only (a no-break space kept, null stays null) |
| Review fixes | `Core.Tests/Middlewares/GlobalExceptionHandlerMiddlewareTests.cs` | a client `BadHttpRequestException` answers its own 413 / 400 with "The request is too large." / "Invalid request." and a warning; a 5xx one stays 500; after the response started it is rethrown |

### End to end (`e2e-phase1b.ps1`)

| Id | Required | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| E1b-01 | Yes | GetJobForm without a token | 401 | 401 (direct, 5091) | Pass |
| E1b-02 | Yes | GetJobForm and GetFormTemplates with a Job Seeker token | 403 (poster filter) | 403 / 403 | Pass |
| E1b-03 | Yes | GetJobForm of a new Draft | 200, not locked, no questions | as expected | Pass |
| E1b-04 | Yes | SaveJobForm with a choice question of one option | 400 "A choice question needs 2 to 20 options." | as expected | Pass |
| E1b-05 | Yes | SaveJobForm with three questions | 200 "Updated successfully." | as expected | Pass |
| E1b-06 | Yes | GetJobForm after the save | 3 questions with ids, Yes / No texts "Yes" / "No" from the server, screen-out kept | as expected | Pass |
| E1b-07 | Yes | SaveJobForm with a question id that is not the job's | 422 "The application form is not valid..." | as expected | Pass |
| E1b-08 | Yes | GetJobForm and SaveJobForm by another unit's Poster | 404 / 404 | as expected | Pass |
| E1b-09 | Yes | SaveJobForm with the questions and options reordered | 200, ids kept, new order stored | as expected | Pass |
| E1b-10 | Yes | GetJobForm after `FormLockedAt` is set through SQL | isLocked true | as expected | Pass |
| E1b-11 | Yes | locked: a changed question | 409 "This form is locked..." | as expected | Pass |
| E1b-12 | Yes | locked: a removed question | 409 | as expected | Pass |
| E1b-13 | Yes | locked: a new required question | 409 | as expected | Pass |
| E1b-14 | Yes | locked: unchanged questions and a new optional one | 200, 4 questions | as expected | Pass |
| E1b-15 | Yes | DuplicateJob of the locked job | 201; the copy has 4 questions under new ids, not locked, screen-out kept | as expected | Pass |
| E1b-16 | Yes | SaveJobForm of a Closed job | 409 "A closed job cannot be changed. Reopen it first." | as expected | Pass |
| E1b-17 | Yes | SaveFormTemplate without a name | 400 with the name message | as expected | Pass |
| E1b-18 | Yes | SaveFormTemplate | 201 with the new id, "Saved successfully." | as expected | Pass |
| E1b-19 | Yes | SaveFormTemplate with the name in another letter case | 409 "A form template with this name already exists." | as expected | Pass |
| E1b-20 | Yes | GetFormTemplates by name prefix; sort column outside the list | total 1, question count 3; 400 | as expected | Pass |
| E1b-21 | Yes | GetFormTemplate; by another unit's Poster | modes and 3 questions (Yes / No texts); 404 | as expected | Pass |
| E1b-22 | Yes | UpdateFormTemplate; rename another template onto that name | 200 with the questions replaced; 409 | as expected | Pass |
| E1b-23 | Yes | DeleteFormTemplate twice | 200 "Deleted successfully.", then 404 | as expected | Pass |
| E1b-24 | Yes | rename onto the deleted template's name | 200 | as expected | Pass |
| E1b-25 | Yes | a body over 512 KB to SaveJobForm, SaveFormTemplate, UpdateFormTemplate | 413 each | 413 / 413 / 413 | Pass |
| E1b-26 | Yes | a question text over 300 characters only because of trailing spaces | 400 "Question text is required..." | as expected | Pass |
| E1b-27 | Yes | a null question | 400 "Each question is required." | as expected | Pass |
| E1b-28 | Yes | tab, CR and LF around the question, help and option texts | 200; read back 'Shift', no help text, 'Day' | as expected | Pass |
| E1b-29 | Yes | a template name with a tab and a line break around it | 201; read back trimmed | as expected | Pass |
| E1b-CL | Yes | clean-up | no test rows left | 0 left | Pass |

### Owner (browser)

| Id | Required | Case | Status |
|---|---|---|---|
| F1b-01 | Yes | Form builder in How To Apply, the form on Job Details and Preview, Form Templates list and Add / Edit Form Template: click-through after the frontend is built | Not Run |
