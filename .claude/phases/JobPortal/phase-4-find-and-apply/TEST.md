# Phase JP4 - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway are started per run from the solution build by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`); connection strings as environment variables only. Test data is fictional (`example.invalid`, jobs titled "E2E JP4 ..."), created and removed by each script with every file it stored.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd` 708, 709, 710, 711, 712 applied twice to `optionccom_parish`, 2026-12-07 10:01 | Pass: exit 0 each run |
| `sqlcmd` 713, 714, 715 (usp_JobSearch_Manage plan and search fixes) applied twice, 2026-12-07 10:14 / 10:15 / 10:17 | Pass: exit 0 each run |
| `db-test-709-job-search.sql`, `db-test-710-saved-job.sql`, `db-test-711-application.sql`, `db-test-712-external-apply.sql` (`Source/Tests/Database/JobPortal/phase-4-find-and-apply/`), 2026-12-07 10:05 to 10:11 | Pass: 9/0, 8/0, 16/0, 6/0 (709 again after 715: 9/0) |
| `db-test-711-form-lock-session-a.sql` + `-session-b.sql` (two sessions: a form save during an apply's transaction), 2026-12-07 10:10 | Pass: the form save waited 4,102 ms and ended in 1222; no row left |
| `db-plan-709-find-jobs.sql` (100,000 jobs, 100,300 applications, rolled back; after 715), 2026-12-07 10:17 | Pass: warm Find Jobs 214 ms, search 198, all filters 219, page 500 193, filters 57, job page 110, employer jobs 89, Saved Jobs 15, Recently Viewed 0, My Applications 31 / 16, apply form 0 ms |
| `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`), 2026-12-07 10:45 | Pass: 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx`, 2026-12-07 10:46 | Pass: 24,359 passed, 0 failed (JobPortal API 525, JobPortal Application 299) |
| `e2e-phase4.ps1` directly (http://localhost:5090), 2026-12-07 10:57 | Pass: 31/31 (first run 30/31: E4-03 expected a diocese an organization job does not have; the test was corrected) |
| `e2e-phase4.ps1` through the gateway (http://localhost:5080/job-portal), 2026-12-07 10:58 | Pass: 31/31 |
| Earlier scripts again: e2e-phase0, 0b, 1a, 1b, 1c, 2, 3 (directly), 2026-12-07 11:00 | Pass: 13/13, 20/20, 31/31, 30/30, 11/11, 27/27, 31/31 |
| `npm run check` in `Source/Frontend/job-portal` (tsc -b, eslint --max-warnings 0, vite build), 2026-12-07 09:58 | Pass: exit 0, zero warnings |
| Review fixes: `sqlcmd` 716 (`usp_JobSearch_Manage`, ActionId 7 its own branch) and 717 (`usp_Application_Manage`, a link answer refuses characters below NCHAR(32)) applied twice, 2026-12-07 11:21 | Pass: exit 0 each run |
| Review fixes: `db-test-717-link-answer.sql` (new; first run against 711 before 717: 1/2, a NUL link was accepted), then after 717 twice, 2026-12-07 11:21 to 11:22 | Pass: 3/0 twice |
| Review fixes: `db-test-711-application.sql`, `db-test-709-job-search.sql` again after 716 / 717, 2026-12-07 11:21 | Pass: 16/0, 9/0 |
| Review fixes: `db-plan-709-find-jobs.sql` after 716, 2026-12-07 11:23 (cold / warm ms) | Pass: Find Jobs 500 / 204, search 188 / 187, all filters 213 / 214, page 500 209 / 204, filters 328 / 156, job page 608 / 219, employer jobs 375 / 93, Saved Jobs 443 / 16, Recently Viewed 428 / 16, My Applications 31 / 31, status 15 / 15, apply form 0 / 79 |
| Review fixes: `dotnet build CatholicConnect.slnx --no-incremental`, 2026-12-07 11:29 | Pass: 0 errors, 0 warnings |
| Review fixes: `dotnet test CatholicConnect.slnx`, 2026-12-07 11:29 | Pass: every project, 0 failed (JobPortal API 529, JobPortal Application 302, Gateway 123) |
| Review fixes: `e2e-phase4.ps1` directly and through the gateway (E4-31 to E4-33 added), 2026-12-07 11:27 | Pass: 34/34 and 34/34 (first runs 33/34: E4-33 expected 413; directly the API answers 400 "Failed to read the request form. Request body too large.", through the gateway the connection is closed before the body is sent; the case now accepts any refusal and checks nothing is stored) |
| Review fixes: earlier scripts again: e2e-phase0, 0b, 1a, 1b, 1c, 2, 3 (directly), 2026-12-07 11:28 | Pass: 13/13, 20/20, 31/31, 30/30, 11/11, 27/27, 31/31 |
| Review fixes: `npm run check` in `Source/Frontend/job-portal`, 2026-12-07 11:24 | Pass: exit 0, zero warnings |

## Cases

(A case without a recorded result is Not Run.)

### Database (Required)

| Id | Case | Result |
|---|---|---|
| D4-T1 | `usp_JobSearch_Manage` 1 to 7: filters, Find Jobs (visible set only, search, every filter, sorts, paging and total), job page (Recently Viewed recorded, not for a hidden job), employer and its jobs, files and logo only of visible jobs | Pass |
| D4-T2 | `usp_SavedJob_Manage` 1 to 4: save idempotent, the saved-job limit, unsave, Saved Jobs and Recently Viewed hide jobs that are no longer visible | Pass |
| D4-T3 | `usp_Application_Manage` 1 to 5: the answers' checks (30 refusals, each -3 with the form unlocked again), the modes, the snapshot, the duplicate, the form lock, screen-out, Hidden modes not stored, withdraw rules, account delete cascades | Pass |
| D4-T4 | The form lock against a concurrent form save (two sessions) | Pass |
| D4-T5 | `usp_ExternalApply_Manage` 1, 2: a click counted once per person, "I applied" only after a click, cleared | Pass |
| D4-T6 | Plans at 100,000 jobs (Find Jobs, search, Saved Jobs, Recently Viewed, My Applications) | Pass (again after 716) |
| D4-T7 | 717: a link answer with a character below NCHAR(32) inside it (NUL, tab, LF, CR, CR LF, 31, 7; sent as JSON escapes) is -3 with the form unlocked; the 711 http and space rules kept; a clean link with a non-ASCII character stored unchanged; a second apply -6 (L1 to L3 of `db-test-717-link-answer.sql`) | Pass |
| D4-T8 | 716: `usp_JobSearch_Manage` ActionId 7 in its own branch after 6, same answers (S4, S5 of `db-test-709-job-search.sql`) | Pass |

### Backend unit (Required)

| Id | Case | Result |
|---|---|---|
| U4-01 | `JobSearchControllerTests`, `SavedJobControllerTests`, `ApplicationControllerTests`: `[Authorize]` + `[SeekerAccess]`, each verb and catalog name, the request size limits of Apply and MarkExternalApplied, the input passed, the statuses, the files through ApiFileResultArgs | Pass |
| U4-02 | `JobSearchValidatorsTests`, `SavedJobValidatorsTests`, `ApplicationValidatorsTests`: page size 1 to 50, sort whitelist, filter lists and values, unit kind 1 to 3, the apply shape (answers JSON, file answers paired with their question ids, file names, cover letter length, a résumé id or a file, not both), status 1 to 5, job id | Pass |
| U4-03 | `JobSearchServiceTests`: every status mapped, 404 for a job or employer out of reach, cover and logo content types, the description file name | Pass |
| U4-04 | `SavedJobServiceTests`: save / unsave messages and statuses, the limit 422, lists | Pass |
| U4-05 | `ApplicationServiceTests`: 413 and 415 before anything is stored, the library résumé copied, the upload and file answers stored, every stored file removed on a refusal or an exception, only the résumé copy removed when it was not recorded, each SeekerJobStatus mapped, completeness, withdraw, external link and mark | Pass |
| U4-06 | Review fixes, `ApplicationServiceTests`: the Apply pre-check (a job out of reach 404 and a job already applied to 409 before any file is checked or stored), GetApplyForm 409 without the form; every action's exception path 500 with `ErrorMessages.InternalServerError` and one Error log entry with the exception (`RecordingLogger`); success messages asserted | Pass |
| U4-07 | Review fixes, `JobSearchServiceTests`, `SavedJobServiceTests`, `ResumeServiceTests`: every exception path 500 with `ErrorMessages.InternalServerError` and an Error log entry with the exception; success messages asserted | Pass |
| U4-08 | Review fixes, validator tests: `EmployerJobsQueryDTOValidator`, `SeekerPageQueryDTOValidator`, `MyApplicationsQueryDTOValidator` include `PagedQueryDTOValidator` (page size 0, page number 0 / too large, sort shape, search length) with page size 50 on top; `EmployerKeyValidator` (IEmployerKey) serves both employer DTOs | Pass |
| U4-09 | Review fixes, gateway tests: `UploadRoutes` binding (paths, limits, invalid entries), the extra exact-path route (order, cluster, transform, metadata), `GatewayUploadLimits.ApplyAsync` (sets the limit, keeps the default without metadata or with a bad value, leaves a read-only feature), every environment raises only Job Portal Apply to 50 MB | Pass |

### End to end (Required; `e2e-phase4.ps1`, directly and through the gateway)

| Id | Case | Result |
|---|---|---|
| E4-01, E4-02 | Anonymous 401; a poster token 403 "This page is for job seekers." on JobSearch, SavedJob and Application | Pass |
| E4-03 | GetJobFilters: categories, employment and workplace types, hiring dioceses of the visible jobs, each { id, name } | Pass |
| E4-04, E4-05 | FindJobs: the visible jobs only, the 17 card fields; sort 3, repeated employmentTypeIds and the other filters, no match for another type or closing within 7 days; page size 51 and sort 9: 400 | Pass |
| E4-06 | GetJobDetail: job fields at the top level, employer, applicantCount, similarJobs (not itself, not hidden), apply, mine; no audience or click count; Recently Viewed recorded | Pass |
| E4-07 | A hidden job: job page, cover, description file, save, apply form, apply and external link all 404 "Job not found." | Pass |
| E4-08, E4-09 | Cover (image/png) and description file (application/pdf, its title); 404 "File not found."; employer page, its jobs, its logo; 404 "Employer not found."; unit kind 4: 400 | Pass |
| E4-10, E4-11 | Save twice (one row), Saved Jobs with savedAt, Unsave of a job not saved 200; Recently Viewed with viewedAt; page size 51: 400 | Pass |
| E4-12 | GetApplyForm shape (options { id, text }, no screen-out flag); a website job: 404 | Pass |
| E4-13 to E4-16 | Apply refusals: 400 shapes, 422 answers, 422 résumé required, 413, 415, 404 "Résumé not found."; no application, no stored file, form still unlocked | Pass |
| E4-17 to E4-21 | Apply with a library résumé (copied under a new name) and a file answer 201; duplicate 409 with its files removed; the poster's form locked; another seeker with an upload (not in the library); résumé-hidden job: cover letter required 422, then 201 with no résumé recorded and its copy removed | Pass |
| E4-22, E4-23 | My Applications (newest first, row shape, status filter, status 9: 400); the application detail (history, cover letter, résumé name, option texts, file name); another seeker 404 | Pass |
| E4-24, E4-25 | After applying: mine and applicantCount, card hasApplied; withdraw 200 (history 1,5), again 409, another seeker 404, apply after withdraw 409 | Pass |
| E4-26 to E4-28 | "I applied" before a click 409; OpenExternalLink { url }, clicks 2, people 1; a Job Portal job 404; mark true (My Applications kind 2, mine flags), mark false; job id 0: 400 | Pass |
| E4-29 | A saved job that leaves the audience is not listed and its page 404; the application stays readable; back in the audience it is listed again | Pass |
| E4-30, E4-CL | The poster's change to a locked question 409; test rows and every stored file removed, no new file left under Applications | Pass |
| E4-31 | Review fix: GetApplyForm of a job already applied to: 409 "You have already applied to this job." without the form (E4-12 no longer expects hasApplied; E4-18 is now refused by the pre-check before any file is stored) | Pass |
| E4-32 | Review fix: Apply with a 5 MB résumé upload and two 5 MB file answers (about 15 MB): 201 and three 5 MB files recorded, directly and through the gateway (its Apply upload route lifts the 10 MB default) | Pass |
| E4-33 | Review fix: a body over the caps is refused and stores nothing: Apply of about 55 MB and UploadResume of 12 MB (directly 400 "Request body too large." from model binding; through the gateway the connection is closed before the body is sent) | Pass |

### Frontend owner click-through (Required; a browser against the API through the gateway)

| Id | Case | Expected | Result |
|---|---|---|---|
| F4-01 | Find Jobs: search, filters, sort, paging; open a job | Cards from the server with the total; the job page with employer, Similar Jobs and how to apply | Not Run |
| F4-02 | Save and unsave from a card and from the job page; Saved Jobs, Recently Viewed | Toasts with the API message; the lists follow | Not Run |
| F4-03 | Apply with a library résumé, with an upload, with a file answer; a refused apply | Toast "Your application has been sent."; a refusal shows the API message | Not Run |
| F4-04 | My Applications and the detail; Withdraw | The status, history and answers; Withdraw shows the API message | Not Run |
| F4-05 | A website job: Apply On Website, the leaving notice, Continue; "I applied" set and cleared | The link opens in a new tab; My Applications shows the external row while marked | Not Run |
| F4-06 | The employer page from a job | About, website, logo and the employer's jobs | Not Run |
