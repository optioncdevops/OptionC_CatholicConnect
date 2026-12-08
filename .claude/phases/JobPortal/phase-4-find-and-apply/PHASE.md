# Phase JP4 - Find and apply

State: **Testing** (started 2026-12-07; built, reviewed and fixed the same day; owner click-through and SUMMARY open) | Depends on: JP1a (jobs, employer, files), JP1b (the job's form, `Job.FormLockedAt`), JP1c (skills), JP2 (`fn_VisibleJob`), JP3 (profile, résumés, `[SeekerAccess]`) | Legacy pages: none (new module) | New objects: about 8 tables, 4 procedures

Design source: `Doc/Migration/JobPortal/README.md` (JP-D6, JP-D11, JP-D13, JP-D15, JP-D16, JP-D19, JP-D20, JP-D21; section 3.2 rows JP4; section 3.4 last paragraph; section 4.1 rows `SavedJob` to `ExternalApply`; section 5 flow 3), PHASES.md open item 12 (lock the form before reading the questions). Owner rules that apply: job visibility is the main rule; fix safety gaps without asking; follow the other products where they have an answer.

## 1. Scope (items)

| Item | What | State |
|---|---|---|
| F1 | **Find Jobs**: search, filters (category, employment type, workplace type, hiring for, diocese, posted within, closing soon), sort, server-paged; only jobs the seeker may see | Tested |
| F2 | **Job page**: the job as posted (section 3.4), the employer, the applicant count, Similar Jobs, Save, Share link, the apply choice; viewing it records Recently Viewed | Tested |
| F3 | **Employer page**: the unit's name, about, logo, website and its jobs the seeker may see | Tested |
| F4 | **Saved Jobs** and **Recently Viewed** | Tested |
| F5 | **Easy Apply**: profile snapshot, résumé from the library or uploaded, cover letter, the job's form rendered from its questions and checked again on the server; one application per job; the form locked at the first application | Tested |
| F6 | **Apply on the employer's website**: the leaving notice, the click count, "I applied" | Tested |
| F7 | **My Applications**: both kinds, status, "Viewed by employer", the history, Withdraw while Applied or Shortlisted | Tested |

Out of this phase: the poster's applicants list, statuses other than Withdrawn, messages, interviews, notices and setting "viewed" (JP5); alerts and Jobs for You (JP6); invitations (JP7).

## 2. Design

**Decisions taken here (ours; no legacy page, nothing for the owner unless marked):**

- **D4-1 Every job read goes through the visibility rule.** All JP4 actions are for a current Job Seeker (`[SeekerAccess]`, and the procedures check the portal role again by account id from `UserContextData`). Every query that reads a job (lists, job page, similar jobs, employer page and its jobs, saved, recently viewed, cover photo, description file, logo, apply form, apply, external link) joins `JobPortal.fn_VisibleJob(@AccountId)`. A job that does not exist, is not Open, is deleted or is not visible to the seeker answers **404 "Job not found."** in every case (no way to tell them apart). Exception: the seeker's **own applications** (My Applications and the application detail) stay readable after the job closes or leaves their audience: they are the seeker's records. The job page itself still answers 404 then.
- **D4-2 Find Jobs** (server-bound, backend 0.28). Input: `search` (1 to 100 characters, trimmed; matched as a contained word part against the title and the hiring name, applied on the visible set only, so the driving set is `fn_VisibleJob`), `categoryId`, `employmentTypeIds` (up to 6), `workplaceTypeIds` (up to 3), `hiringKind` (1 diocese, 2 parish, 3 organization, 4 institution), `dioceseId` (the diocese of the hiring unit: a diocese job its own id, a parish job its parish's diocese, an institution job its institution's diocese; an organization job matches no diocese), `postedWithinDays` (1, 7 or 30, counted from the publish time or, when none, the first publish), `closingWithinDays` (7), paging (page size up to 50) and `sortBy` 1 newest (posted time, newest first), 2 closing soon (closing date, then newest), 3 title A to Z; tie-breaker the job id descending. Answer: `PagedResult` of rows `{ id, title, hiringName, hiringKind, categoryName, employmentTypeName, workplaceTypeName, location, salaryFrom, salaryTo, currencyCode, salaryPer, postedAt, closingDate, hasCover, isSaved, hasApplied }` with the salary fields null unless the job shows its salary. The plan of this list is checked on 100,000 jobs (not waived for Job Portal).
- **D4-3 Job page.** `{ job fields a seeker sees (title, hiring kind / name, Curia office, category, employment type, openings, the five description parts as stored sanitised rich text, experience and education level names, skills [{id,name}], languages, requirements [text], workplace type, location, salary only when shown, start date, closing date, posted at, contact name / e-mail / phone, hasCover, descriptionFileTitle or null), employer {unitKind, unitId, name, about, website, hasLogo}, applicantCount (applications not Withdrawn), similarJobs (up to 4 other visible jobs of the same category, newest first, the Find Jobs row), apply {method 1 Job Portal / 2 employer's website, resumeMode, coverLetterMode, questionCount}, mine {isSaved, applicationId or null, applicationStatus or null, externalClicked, externalApplied} }`. Never answered: the audience, the open-to-movers flag, the click count, the creator, internal ids other than the employer unit. The external link itself is answered only by D4-9. Reading the page records Recently Viewed (D4-6) in the same call.
- **D4-4 Employer page.** By the posting unit (`unitKind` 1 diocese, 2 parish, 3 organization + `unitId`, the `Employer` keys): `{ unitKind, unitId, name, about, website, hasLogo }` and, by a second paged call, its jobs the seeker may see (the Find Jobs row, newest first). The page answers only while the unit has **at least one job the seeker may see**; otherwise 404 "Employer not found." (no directory of units, and nothing about a unit that posts nothing to this seeker). The logo download follows the same rule.
- **D4-5 Saved Jobs.** Save and unsave are idempotent (saving twice keeps one row, unsaving a job not saved answers success). At most 200 saved jobs per account (422 with the catalog text). Saving a job the seeker may not see is 404. The list (paged, newest saved first) shows only jobs visible now; a saved row whose job is hidden stays stored and comes back if the job becomes visible again (JP-D15).
- **D4-6 Recently Viewed.** One row per account and job with the last view time; the write keeps the newest 50 per account and deletes older rows in the same statement. The list (paged, newest first) shows only jobs visible now. No "clear" action in JP4.
- **D4-7 Share.** The job page route carries the job id so that a link can be sent to another member; the link opens only for a seeker who may see the job (the page shows the API's 404 message otherwise). The Share button copies the link; nothing is sent by the server.
- **D4-8 Easy Apply** (JP-D13, JP-D19, JP-D20, section 3.4).
  - Only for a job with apply method 1 that the seeker may see and that is Open. One application per job and account (a unique index; a second apply, also after a withdrawal, is 409 "You have already applied to this job."). A minor may apply (JP-D16).
  - `GetApplyForm?jobId=` answers the job title and hiring name, the résumé and cover-letter modes, the questions `[{id, kind, text, helpText, isRequired, options[{id, text}]}]` in order (screen-out flags are never sent to the seeker), the seeker's résumés (the JP3 list), the profile completeness (percent and missing codes) and whether the seeker already applied.
  - `Apply` is multipart: `jobId`, `resumeId` (a library résumé of the account) **or** `resumeFile` (PDF, DOC, DOCX up to 5 MB, checked by content as JP3 D3-7, not added to the library), `coverLetter` (plain text up to 4,000), `answers` (JSON `[{questionId, value, optionIds[]}]`), and the file answers as `answerFiles` with `answerFileQuestionIds` in the same order (each PDF, DOC or DOCX up to 5 MB, by content). The whole request is at most 50 MB (413 above).
  - The résumé and the cover letter follow the job's modes: Required must be given (422), Hidden must not be sent (it is ignored and not stored).
  - Answers are checked on the server against the job's questions by question id and option id, never by position: a required question answered, each answer for a question of this job, at most one answer per question, the value of its kind (short text 1 to 300, long text 1 to 4,000, yes / no and single choice exactly one option of that question, multiple choice one or more distinct options of that question, number a decimal, date a valid date, file one file, link an `https` address up to 500). The validator checks the shapes; the procedure checks the ids and the required set again. Any check failing is 422 "Some answers are missing or not valid. Check the form and try again." (400 for shape errors from the validator).
  - **Order inside the procedure, one transaction** (PHASES open item 12): lock the `Job` row (`UPDLOCK, HOLDLOCK`), set `Job.FormLockedAt` when it is null, then re-check visible, Open and method 1, then read the question and option ids and check the answers, then insert. A poster's form save (`usp_JobForm_Manage` 2) waits on the same lock, so the questions cannot change between the read and the insert.
  - Stored: `Application` (status 1 Applied, the cover letter, `IsNotQualified` when any chosen option is a screen-out option, applied at, the profile snapshot as JSON built **by the procedure** from the stored profile and the badges the seeker shows, never from the request), `ApplicationAnswer` (question id, typed value), `ApplicationAnswerOption` (option ids), `ApplicationFile` (kind 1 the résumé copy, kind 2 a file answer with its question id; server-chosen stored name under `Doc_BasePath\Applications`, display name, file type, size), `ApplicationHistory` (status 1, at, by the applicant).
  - The résumé is **copied** (a library résumé's stored file is copied to the applications folder; a later rename or delete in the library changes nothing sent). The JP1a / JP3 file order: store the files, record them, remove the new files if the database refuses or throws.
  - Success: 201 "Your application has been sent." with `{ id }`.
- **D4-9 Apply on the employer's website** (JP-D19). `OpenExternalLink?jobId=` (POST) is only for a visible Open job with apply method 2: it records the click (`ExternalApply`: first and last click time, click count per account and job) and answers the `https` link; `Job.ExternalClickCount` counts **people** (raised only on an account's first click, so one person cannot inflate it). The page shows "You are leaving Job Portal" with the link's host before opening it in a new tab. `MarkExternalApplied` `{ jobId, applied }` sets or clears "I applied" (only after a click was recorded; 409 otherwise).
- **D4-10 My Applications.** Paged, newest first, optional status filter; one list of both kinds: kind 1 an application in Job Portal `{ kind, applicationId, jobId, jobTitle, hiringName, status, appliedAt, viewedByEmployer }` (viewed = `FirstViewedAt` is set; JP5 sets it), kind 2 an external job marked "I applied" `{ kind, jobId, jobTitle, hiringName, appliedAt }`. The detail `GetMyApplication?id=` answers the job title and hiring name, the status, `viewedByEmployer`, the history `[{status, at}]` (status changes only; poster notes are never shown to the seeker), the cover letter, the résumé's display name, the answers `[{questionText, kind, value, options[text], fileName}]` and `canWithdraw`. `IsNotQualified` is never answered to the seeker. Another account's application is 404 "Application not found.".
- **D4-11 Withdraw** while the status is 1 Applied or 2 Shortlisted: status 5 Withdrawn and a history row, "Your application has been withdrawn."; otherwise 409 "This application can no longer be withdrawn.".
- **D4-12 Statuses** `ApplicationStatus`: 1 Applied, 2 Shortlisted, 3 Selected, 4 Not Selected, 5 Withdrawn (stored as tinyint with a check; JP5 adds the poster's changes).
- **D4-13 The e-mail in the profile snapshot** (security review 2026-12-07, decided by the coordinator, following the other products; **the owner may overrule**). The profile snapshot stored with an application (D4-8) keeps the seeker's e-mail, so the employer receives it with the application (JP5).

## 3. API contract (JSON names, camelCase; every action needs a Job Portal token of a current Job Seeker)

```
GET    JobSearch/GetJobFilters            -> { categories[{id,name}], employmentTypes[{id,name}], workplaceTypes[{id,name}], dioceses[{id,name}] (live dioceses that have a job visible to the seeker) }
GET    JobSearch/FindJobs                 <- search, categoryId, employmentTypeIds, workplaceTypeIds, hiringKind, dioceseId, postedWithinDays, closingWithinDays, pageNumber, pageSize, sortBy
                                          -> PagedResult<JobCard>   JobCard = { id, title, hiringName, hiringKind, categoryName, employmentTypeName, workplaceTypeName, location,
                                                                                salaryFrom, salaryTo, currencyCode, salaryPer, postedAt, closingDate, hasCover, isSaved, hasApplied }
GET    JobSearch/GetJobDetail?id=         -> the job page of D4-3 (records Recently Viewed)
GET    JobSearch/GetJobCover?id=          -> the image
GET    JobSearch/GetJobDescriptionFile?id=-> the PDF, named "{descriptionFileTitle}.pdf"
GET    JobSearch/GetEmployer              <- unitKind, unitId   -> { unitKind, unitId, name, about, website, hasLogo }
GET    JobSearch/GetEmployerJobs          <- unitKind, unitId, pageNumber, pageSize   -> PagedResult<JobCard>
GET    JobSearch/GetEmployerLogo          <- unitKind, unitId   -> the image
PUT    SavedJob/SaveJob?jobId=
DELETE SavedJob/UnsaveJob?jobId=
GET    SavedJob/GetSavedJobs              <- pageNumber, pageSize   -> PagedResult<JobCard & { savedAt }>
GET    SavedJob/GetRecentlyViewed         <- pageNumber, pageSize   -> PagedResult<JobCard & { viewedAt }>
GET    Application/GetApplyForm?jobId=    -> D4-8
POST   Application/Apply                  <- multipart of D4-8   -> 201 { id }
POST   Application/OpenExternalLink?jobId=-> { url }
PUT    Application/MarkExternalApplied    <- { jobId, applied }
GET    Application/GetMyApplications      <- status, pageNumber, pageSize   -> PagedResult<{ kind, applicationId, jobId, jobTitle, hiringName, status, appliedAt, viewedByEmployer }>
GET    Application/GetMyApplication?id=   -> D4-10
PUT    Application/WithdrawApplication?id=
```

Statuses: 400 validator; 401 / 403 the seeker filter; 404 a job, employer or application out of reach (one text each, D4-1); 409 already applied, not withdrawable, "I applied" without a click; 413 too large; 415 a file type; 422 a rule of the procedure (saved limit, résumé or cover letter required, answers). Every message comes from the catalog in sentence case.

Frontend (`Source/Frontend/job-portal`, module group `src/modules/seeker`): menu entries for the Job Seeker role **Find Jobs** (`/jobs`), **Saved Jobs** (`/saved-jobs`), **Recently Viewed** (`/recently-viewed`), **My Applications** (`/applications`); pages Find Jobs (search, filter panel, sort, server-bound list of job cards, Save toggle), Job page (the share route with the job id; Save, Share, Apply or Apply on Website with the leaving notice and "I Applied"; Similar Jobs; the employer block linking to the Employer page), Employer page, Apply page (the dynamic form rendered from the questions, its zod schema built from them as a preview only, résumé choice or upload, cover letter by mode; the API's 422 shown unchanged), Saved Jobs, Recently Viewed, My Applications (list with the status filter) and the application detail with Withdraw.

## 4. Work breakdown

- [x] Database: next free number from 708 (check every remote branch); tables `SavedJob`, `JobView`, `Application`, `ApplicationAnswer`, `ApplicationAnswerOption`, `ApplicationFile`, `ApplicationHistory`, `ExternalApply` with keys, foreign keys and indexes; procedures for job search, saved jobs, applications (seeker side) and external applies; applied twice; database tests (each ActionId: success, not visible, not a seeker, limits, the answers' checks, the form lock against a concurrent form save, the duplicate apply); plans of Find Jobs, Saved Jobs and My Applications at 100,000 rows
- [x] Backend: enums, limits, DTOs and results, Params, StoredProcedure, repositories, services, validators, `JobSearchController`, `SavedJobController`, `ApplicationController`, swagger texts, `ApiActionName`, `JobPortalFilePaths.Applications`, DI; build 0 / 0
- [x] Backend tests (controllers, services, validators) and the full suite
- [x] End to end: `Source/Tests/E2E/JobPortal/phase-4-find-and-apply/e2e-phase4.ps1` directly and through the gateway (each endpoint; hidden job 404 on every job read; a poster 403; apply with a library résumé and with an upload, the form's checks, the duplicate 409, the form locked for the poster after the first application, withdraw and 409 after; external click and "I applied"); the earlier scripts again
- [x] Frontend: the pages, services, hooks, validators, routes, menu; `npm run check`
- [x] Standards and security review (visibility on every read, files, privacy of the snapshot and of the not-qualified mark), findings fixed
- [x] Notes: JobPortal and Platform notes, script README, `Doc/` (README section 3.2 and 4.1 rows)
- [ ] Owner click-through
- [ ] SUMMARY.md, close

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md`: build 0 / 0, all tests pass, e2e directly and through the gateway, `npm run check` with zero warnings, reviews fixed, notes in both places, TEST.md without a Required case Fail or Not Run except the owner click-through.
