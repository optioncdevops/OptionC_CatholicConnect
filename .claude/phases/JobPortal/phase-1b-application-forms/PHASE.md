# Phase JP1b - Application forms (poster side)

State: **In Progress** (started 2026-12-04; built, reviewed and tested; owner click-through open) | Depends on: JP1a | Legacy pages: none (new module) | New objects: 5 tables, 1 column, 3 functions, 2 procedures (and `usp_Job_Manage` re-created for the duplicate), about 7 endpoints, 2 pages and the form step

The second half of JP1 (PHASES.md plan change 2026-12-04). Design: `Doc/Migration/JobPortal/README.md` JP-D20 and section 3.4 (step 6, How to apply). The applications themselves (answers, screening result) come in JP4; this phase builds the form a seeker will answer.

## 1. Scope (items)

| Id | Item | New page | New API | New DB | State |
|---|---|---|---|---|---|
| JP1b-1 | The job's application form: questions of 9 kinds, Required or not, choice options with screen-out answers | Add / Edit Job, step How To Apply (form builder) | `Job/GetJobForm`, `Job/SaveJobForm` | `JobQuestion`, `JobQuestionOption`; `usp_JobForm_Manage` 1, 2 | Not Analyzed |
| JP1b-2 | Lock after the first application: existing questions unchanged, only optional questions added | form builder (locked notice) | `Job/SaveJobForm` (-7) | `Job.FormLockedAt` (set by JP4) | Not Analyzed |
| JP1b-3 | Duplicate copies the form | My Jobs, Job Details | `Job/DuplicateJob` (unchanged) | `usp_Job_Manage` 9 re-created | Not Analyzed |
| JP1b-4 | Form templates per employer (posting unit): list, add, edit, delete; load into a job; save a job's form as a template | Form Templates, Add / Edit Form Template; form builder (Load Template, Save As Template) | `FormTemplate/GetFormTemplates`, `GetFormTemplate`, `SaveFormTemplate`, `UpdateFormTemplate`, `DeleteFormTemplate` | `FormTemplate`, `FormTemplateQuestion`, `FormTemplateOption`; `usp_FormTemplate_Manage` 1 to 5 | Not Analyzed |
| JP1b-5 | Job Details and Preview show the form (questions, Required, options; screen-out marked for the poster only) | Job Details, Preview step | `Job/GetJobForm` | - | Not Analyzed |
| JP1b-6 | Menu: Hiring > Form Templates | layout | - | - | Not Analyzed |

## 2. Design

- **Question kinds** (`QuestionKind`, tinyint): 1 Short Text, 2 Long Text, 3 Yes / No, 4 Single Choice, 5 Multiple Choice, 6 Number, 7 Date, 8 File, 9 Link. The résumé and cover-letter modes (1 Required, 2 Optional, 3 Hidden) are already columns of `Job` saved by `SaveJob` / `UpdateJob` (JP1a); the form API carries the questions only. A template carries both modes and its questions.
- **Options:** kinds 3, 4 and 5 have options; the others have none. Yes / No always has exactly two options, "Yes" then "No" (the server stores these texts). Kinds 4 and 5 have 2 to 20 options, texts unique within the question. **Screen-out** (`IsScreenOut`) is allowed only on options of kinds 3, 4 and 5, and at least one option of a question must not be screen-out. A screen-out answer still submits in JP4, marked "Not qualified" for the poster.
- **Limits** (`FormLimits`): at most 20 questions per form, 20 options per question; question text 1 to 300 characters, help text up to 500, option text 1 to 150, template name 1 to 100 (unique per unit among live templates).
- **Order:** the array order is the order (`SortOrder` 1, 2, 3 ... set by the server).
- **Saving the job's form** replaces the set. Allowed while the job is Draft, Scheduled or Open (not Closed: -4), for the poster's unit only (-1 not found). Ids of existing questions and options are sent back so they survive a save.
- **Lock (JP-D20):** `Job.FormLockedAt` (datetime2(3) NULL) is set by JP4 when the first application arrives. When it is set, every existing question must come back unchanged (same id, kind, text, help text, Required, the same options with the same ids, texts and screen-out flags; the order may change) and new questions must be optional; otherwise -7 (`FormLocked`). Questions are never deleted once locked, so answers (JP4) always find their question by id.
- **Templates** belong to the posting unit (`UnitKind`, `UnitId` from `fn_PosterUnit`), like the employer profile; any current Poster of the unit manages them; soft delete. Loading a template into a job happens in the browser: it fills the builder (and the two modes), and the poster saves the job and the form as usual. Save As Template posts the builder's questions to `SaveFormTemplate`.
- **Duplicate** (`usp_Job_Manage` 9) copies the questions and options into the new Draft inside its transaction, unlocked.
- **Results** (`JobManageStatus` gains -7 FormLocked; a duplicate template name answers -8 `NameTaken`): -1 not found, -2 not a Poster, -4 wrong state, -6 lookup invalid (unknown question kind reaching SQL), -7 form locked, -8 name taken, 1 done. HTTP: -1 404, -2 403, -4 409, -6 422, -7 409, -8 409.
- **Passing a question set to SQL:** one `nvarchar(max)` JSON parameter `@Questions` read with `OPENJSON` (as `@OrganizationUsers` of JP0), validated again in SQL (kinds, counts, lengths, option rules).

## 3. API contract (JSON names, camelCase)

```
Question       { id?: number|null, kind: 1..9, text: string, helpText?: string|null, isRequired: boolean, options: Option[] }
Option         { id?: number|null, text: string, isScreenOut: boolean }

GET    Job/GetJobForm?id=           -> { jobId, isLocked: boolean, questions: Question[] (with ids) }
PUT    Job/SaveJobForm               <- { jobId, questions: Question[] }                      -> 200 "Updated successfully."
GET    FormTemplate/GetFormTemplates?pageNumber&pageSize&search&sortBy(Name|UpdatedAt)&sortDescending
                                     -> PagedResult<{ id, name, questionCount, updatedAt }>
GET    FormTemplate/GetFormTemplate?id= -> { id, name, resumeMode, coverLetterMode, questions: Question[] }
POST   FormTemplate/SaveFormTemplate <- { name, resumeMode, coverLetterMode, questions }       -> 201 new id
PUT    FormTemplate/UpdateFormTemplate <- { id, name, resumeMode, coverLetterMode, questions } -> 200
DELETE FormTemplate/DeleteFormTemplate?id=                                                     -> 200
```

All endpoints `[Authorize][PosterAccess]`. A template's question ids are its own (`FormTemplateQuestion`); loading a template into a job drops them (the builder sends the questions without ids).

## 4. Work breakdown

- [x] Database: `694_JobPortal_ApplicationForm.sql` (tables, `Job.FormLockedAt`, `usp_JobForm_Manage`, `usp_FormTemplate_Manage`, `usp_Job_Manage` re-created with the form copy in 9); applied twice; `db-test-694-forms.sql`; plan check of the template list
- [x] Backend: enums, limits, DTOs and results, Params, StoredProcedure, repositories, services, validators, controllers (`Job` actions, `FormTemplateController`), swagger text, `ApiActionName`, DI; build 0 / 0
- [x] Backend tests (API and Application) and the full suite
- [x] End to end: `e2e-phase1b.ps1` 30 / 30 (25 before the review fixes), JP1a 31 / 31, JP0 13 / 13, each directly (https 5090) and through the gateway (2026-12-04)
- [x] Frontend: form builder in How To Apply, form shown in Job Details and Preview, Form Templates list and Add / Edit Form Template, menu entry; `npm run check` exit 0 (after the review fixes)
- [x] Standards and security review: findings fixed in `695_JobPortal_ApplicationForm_ReviewFixes.sql` and in the C# and frontend code; S2 (JP4 must lock the form first) moved to PHASES open item 12
- [x] Notes: JobPortal and Platform notes, script README, `Doc/`
- [ ] Owner click-through
- [ ] SUMMARY.md, close

## 5. Definition of done

As JP1a: the gates of `.claude/skills/legacy-migration/references/gates.md` (build 0 / 0, tests green, database test and end-to-end script pass, `npm run check` passes in `job-portal`, F-15 shared files unchanged, notes in both places, reviews without open findings, no Required case Fail or Not Run in TEST.md).
