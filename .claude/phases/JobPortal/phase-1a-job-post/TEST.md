# Phase JP1a - tests

## Scope and environment

Development database `optionccom_parish` on the team server; JobPortal API on `http://localhost:5090` (http profile) and behind the gateway `http://localhost:5080/job-portal` (API on the https profile). Connection strings given to the API as environment variables, never written to a file. Files under the Development `ApplicationFilePath:Doc_BasePath`. Test data: fictional accounts at `example.invalid` and jobs titled "E2E JP1a" / "JP1A Test", removed by each script with their files.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd -C -I -b -i Source/Database/2.Script/691_JobPortal_Job.sql` (twice, after the edit of 2026-12-04) | exit 0 twice |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-1a-job-post/db-test-691-job.sql` | 26 / 26 PASS, rolled back (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-1a-job-post/db-plan-691-job-list.sql` | 100,000 jobs (2,000 of the poster's parish): 34 pages of `Job` per call; 468 / 266 / 406 ms; rolled back (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Database/2.Script/692_JobPortal_Job_ReviewFixes.sql` (twice) | exit 0 twice (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Database/2.Script/693_JobPortal_Job_ForeignKeyIndexes.sql` (twice) | exit 0 twice; the 9 indexes present in `sys.indexes` (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-1a-job-post/db-test-692-review-fixes.sql` | 7 / 7 PASS, rolled back; `db-test-691-job.sql` re-run after 692: 26 / 26 PASS (2026-12-04) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors (2026-12-04) |
| `dotnet test CatholicConnect.slnx` | 21 projects, 23,806 passed, 0 failed; JobPortal API 174, JobPortal Application 107, Unified 866 (2026-12-04) |
| `Source/Tests/E2E/JobPortal/phase-1a-job-post/e2e-phase1a.ps1` | 31 / 31 passed direct (`http://localhost:5090`) and through the gateway (`http://localhost:5080/job-portal`, API on https) (2026-12-04) |
| `Source/Tests/E2E/JobPortal/phase-0-foundation/e2e-phase0.ps1` (regression) | 13 / 13 passed direct (2026-12-04) |
| `npm run check` (job-portal) | exit 0, zero warnings (tsc, eslint, build), after the review fixes (2026-12-04) |

## Cases

### Database (`db-test-691-job.sql`)

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| D1-C1 | Yes | hiring units of a parish Poster | the parish first, then its sponsored institution, not another parish's institution | Pass |
| D1-C2 | Yes | a Job Seeker | no posting unit, no hiring unit | Pass |
| D1-C3 | Yes | insert a Draft for the sponsored institution | lists saved, a repeated skill is one row, the Curia office of a parish job dropped | Pass |
| D1-C4 | Yes | hiring for another parish's institution | -3 | Pass |
| D1-C5 | Yes | a Job Seeker inserts | -2 | Pass |
| D1-C6 | Yes | unknown category or lookup | -6 | Pass |
| D1-C7 | Yes | the diocese Poster updates the parish's job | -1 (another unit's job is not found) | Pass |
| D1-C8 | Yes | update by the parish Poster | fields and lists replaced, external link kept with method 2 | Pass |
| D1-C9 | Yes | publish with a passed closing date | -5 | Pass |
| D1-C10 | Yes | publish on a future date, then re-schedule to now (C10a, b, c) | Scheduled, then Open | Pass |
| D1-C11 | Yes | publish an Open job again | -4 | Pass |
| D1-C12 | Yes | delete an Open job | -4 | Pass |
| D1-C13 | Yes | close, close again | done, then -4 | Pass |
| D1-C14 | Yes | update a Closed job | -4 | Pass |
| D1-C15 | Yes | reopen with a past, then a future closing date | -5, then Open | Pass |
| D1-C16 | Yes | a job past its closing date | counts as Closed: reopen yes, close no | Pass |
| D1-C17 | Yes | cover photo set, replaced, touched by another unit | old name returned; -1 | Pass |
| D1-C18 | Yes | job-description file with its title, removed | title cleared with the file | Pass |
| D1-C19 | Yes | duplicate | a new Draft with the lists, no files; the source's file names returned | Pass |
| D1-C20 | Yes | delete the Draft copy | soft delete, then not found | Pass |
| D1-C21 | Yes | employer profile | a row before the first save; save; logo set and replaced; a Job Seeker -2 and no row | Pass |
| D1-C22 | Yes | the source user is locked | no unit, a write answers -2 at once | Pass |
| D1-C23 | Yes | a refusal inside the caller's transaction | the caller's transaction stays open | Pass |
| D1-C24 | Yes | unknown ActionId | THROW 50001 | Pass |

### Database, review fixes (`db-test-692-review-fixes.sql`)

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| G1 | Yes | the sponsorship of the hiring institution ends | publish -3, duplicate -3, nothing written | Pass |
| G2 | Yes | the job's category is switched off | publish -6, duplicate -6 | Pass |
| G3 | Yes | duplicate after the hiring unit is renamed | a new Draft with the current hiring name | Pass |
| G4 | Yes | publish, close, end the sponsorship, reopen | 1, 1, -3 | Pass |
| G5 | Yes | cover, file and removal on a Closed job | -4 each, files unchanged | Pass |
| G6 | Yes | cover on an Open job | 1 | Pass |
| G7 | Yes | cover on an Open job whose closing date has passed | -4 | Pass |

### End to end (`e2e-phase1a.ps1`)

| Id | Required | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| E1-01 | Yes | GetMyJobs without a token | 401 | as expected (direct and gateway) | Pass |
| E1-02 | Yes | GetMyJobs with a Job Seeker token | 403 (poster filter) | as expected (direct and gateway) | Pass |
| E1-03 | Yes | GetJobOptions of a parish Poster | the own parish and every lookup | as expected (direct and gateway) | Pass |
| E1-04 | Yes | SaveJob without a title | 400 with the field message | as expected (direct and gateway) | Pass |
| E1-05 | Yes | SaveJob for another parish | 422 | as expected (direct and gateway) | Pass |
| E1-06 | Yes | SaveJob | 201 with the new id | as expected (direct and gateway) | Pass |
| E1-07 | Yes | GetJob | script removed, empty part null, lists, Draft | as expected (direct and gateway) | Pass |
| E1-08 | Yes | GetMyJobs by title prefix | total 1, the job | as expected (direct and gateway) | Pass |
| E1-09 | Yes | GetMyJobs with a sort column outside the list | 400 | as expected (direct and gateway) | Pass |
| E1-10 | Yes | GetJob by another unit's Poster | 404 | as expected (direct and gateway) | Pass |
| E1-11 | Yes | UpdateJob of the Draft | 200 | as expected (direct and gateway) | Pass |
| E1-12 | Yes | SaveJobCover with a text file named .png | 400 | as expected (direct and gateway) | Pass |
| E1-13 | Yes | SaveJobCover with a PNG | stored under a server-chosen name | as expected (direct and gateway) | Pass |
| E1-14 | Yes | a second cover | old file removed from disk | as expected (direct and gateway) | Pass |
| E1-15 | Yes | GetJobCover | image/png | as expected (direct and gateway) | Pass |
| E1-16 | Yes | SaveJobFile and GetJobFile | application/pdf | as expected (direct and gateway) | Pass |
| E1-17 | Yes | PublishJob now | Open | as expected (direct and gateway) | Pass |
| E1-18 | Yes | DeleteJob of an Open job | 409 | as expected (direct and gateway) | Pass |
| E1-19 | Yes | PublishJob of an Open job | 409 | as expected (direct and gateway) | Pass |
| E1-20 | Yes | DuplicateJob | a new Draft with copies of both files | as expected (direct and gateway) | Pass |
| E1-21 | Yes | CloseJob | 200 | as expected (direct and gateway) | Pass |
| E1-22 | Yes | UpdateJob of a Closed job | 409 | as expected (direct and gateway) | Pass |
| E1-23 | Yes | ReopenJob | Open again | as expected (direct and gateway) | Pass |
| E1-24 | Yes | PublishJob with a later moment | Scheduled | as expected (direct and gateway) | Pass |
| E1-25 | Yes | DeleteJobCover twice | 200 and the file gone, then 404 | as expected (direct and gateway) | Pass |
| E1-26 | Yes | DeleteJob of a Draft | 200, both files gone | as expected (direct and gateway) | Pass |
| E1-27 | Yes | GetEmployer before the first save | the parish as the unit | as expected (direct and gateway) | Pass |
| E1-28 | Yes | SaveEmployer with an http website | 400 | as expected (direct and gateway) | Pass |
| E1-29 | Yes | SaveEmployer with an event handler in the about text | 200, handler removed | as expected (direct and gateway) | Pass |
| E1-30 | Yes | logo save, get, delete | 200 each, file removed | as expected (direct and gateway) | Pass |
| E1-CL | Yes | clean-up | no test rows or files left | as expected (direct and gateway) | Pass |

### Owner (browser)

| Id | Required | Case | Status |
|---|---|---|---|
| F1-01 | Yes | Employer Profile, My Jobs, Add / Edit Job with Preview, Job Details: click-through after the frontend is built | Not Run |
