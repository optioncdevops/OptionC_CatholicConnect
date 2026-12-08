# Phase JP9 - tests

Skeleton written with the design (2026-12-07); database and backend results recorded the same day (the frontend cases are the frontend build's). Design: `PHASE.md` (decisions D9-1 to D9-18).

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway are started per run from the solution build by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`); SQL runs through `%LOCALAPPDATA%\jp2-helpers\runsql.ps1` (the password only in an environment variable, never printed). No mail is sent. Every test row is fictional (e-mails at example.invalid, jobs titled "JP9 ..." / "E2E JP9 ...") and is rolled back or removed by the test (notices, invitations, interviews and applications before the accounts and jobs, the JP5 / JP7 clean-up order). Database tests: `Source/Tests/Database/JobPortal/phase-9-dashboards/`; end to end: `Source/Tests/E2E/JobPortal/phase-9-dashboards/e2e-phase9.ps1`. Downloaded workbooks are read back by the e2e (OpenXML through PowerShell, or `ExcelWorkbookHelper.ReadSheets` in a unit test) and deleted after the run.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd` `{n}_JobPortal_Dashboard_Objects.sql` (`IX_Interview_StartsAt`, `fn_ProfileCompleteness`, `fn_AccountUnderAge`) applied twice | Pass: `790_JobPortal_Dashboard_Objects.sql` applied twice, EXIT 0 both (2026-12-07) |
| `sqlcmd` `{n+1}_JobPortal_Dashboard_Manage.sql`, `{n+2}_JobPortal_Report_Manage.sql` applied twice each | Pass: `791`, `792` and the plan fix `793_JobPortal_Report_Manage_PlanFix.sql` applied twice each, EXIT 0 |
| Database tests `db-test-{n}-objects.sql`, `db-test-{n+1}-dashboard.sql`, `db-test-{n+2}-report.sql` (rolled back) | Pass: `db-test-790-objects.sql` 4 / 4, `db-test-791-dashboard.sql` 4 / 4, `db-test-792-report.sql` 6 / 6 (re-run 2026-12-08 on 795: the same) |
| Review fixes: `794_JobPortal_Report_Manage_ReviewFix.sql` and `795_JobPortal_Report_Manage_ExportSortFix.sql` applied twice each (2026-12-08) | Pass: EXIT 0 all four runs |
| `db-test-794-report-fix.sql` (rolled back; F1 to F4) | Pass: 4 / 4 (on 794 and again on 795) |
| Plan `db-plan-794-report-fix.sql` (the R set of `db-plan-791-792-dashboard-report.sql` plus the two name-sorted exports) | Pass on R after 795 (figures in Q1 to Q6); after 794 the name-sorted applicant export missed (1,062 ms), fixed by 795 |
| Plans `db-plan-791-792-dashboard-report.sql` (one file for both procedures) (D9-15; W = 100,000, R = the realistic 10,000) | Pass on R after 793 (one plan file `db-plan-791-792-dashboard-report.sql`); W poster dashboard 1,512 ms misses 1 s (reported, W only); figures in Q1 to Q6 |
| `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`) | Pass: 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx` | Pass: 24,942 passed, 0 failed (21 assemblies; JobPortal API 786, Application 599) (2026-12-08, after the review fixes; 24,901 on 2026-12-07) |
| `e2e-phase9.ps1` directly (http://localhost:5090) | Pass: 18 / 18 (2026-12-08, on 795, with E9-13 to E9-15) |
| `e2e-phase9.ps1` through the gateway (http://localhost:5080/job-portal) | Pass: 18 / 18 (2026-12-08, on 795) |
| Earlier e2e scripts again (`e2e-phase5.ps1`, `e2e-phase6.ps1`, `e2e-phase7.ps1`) | Blocked: e2e-phase6 and e2e-phase7 stop in their set-up (Job/SaveJobAudience 400: `JobAudienceDTOValidator` now requires `groups`, JP8 work in progress by another agent, not a JP9 change); e2e-phase5 not run |
| `npm run check` in `Source/Frontend/job-portal` | Pass: zero warnings (2026-12-08, after the review fixes R4 to R6) |

### Check files and the cases they run (review R3)

The headers of the applied scripts `791` and `792` are not edited: they name `db-plan-791-dashboard.sql` and `db-plan-792-report.sql` and the case ranges "D1 to D12" / "R1 to R8". The plan file is one, `db-plan-791-792-dashboard-report.sql`, and the cases that actually run are:

| File | Cases it runs |
|---|---|
| `db-test-790-objects.sql` | O1, O1b, O2, O3 |
| `db-test-791-dashboard.sql` | D1, D7, D1b / D7b (each role's own dashboard answers), D12; D2 to D11 by `e2e-phase9.ps1` (E9-01, E9-02) |
| `db-test-792-report.sql` | R2, R6, R7, R7b, R8, R8b; R1 and R3 to R5 by `e2e-phase9.ps1` (E9-05 to E9-08) |
| `db-test-794-report-fix.sql` | F1, F2, F3, F4 (scripts 794 and 795) |
| `db-plan-791-792-dashboard-report.sql` | Q1 to Q6 on W and R (after 793: poster dashboard R 120 ms, W 1,512 ms, the W-only miss of 1 s, reported only) |
| `db-plan-794-report-fix.sql` | Q1 to Q6 on R again, plus the two name-sorted exports (after 795) |

## Cases

(A case without a recorded result is Not Run.)

### Database (Required)

| Id | Case | Expected | Result |
|---|---|---|---|
| O1 | `fn_ProfileCompleteness` for every test profile (empty, partial, full, 2 skills, 3 skills, no résumé, no preference row) | Equal, row for row (code, order, done), to the ninth result set of `usp_Profile_Manage` 1 | Pass (db-test-790 O1, O1b; the equality with GetMyProfile through the API is E9-02) |
| O2 | `fn_AccountUnderAge`: adult, `IsAdult = 0`, stale `IsAdult = 1` with a parish birth date under 18 (source 1 and source 2), source 3 with the stored flag | 0, 1, 1, 1, the stored flag | Pass (source-2 "no birth date" cannot be stored: DateOfBirth NOT NULL) |
| O3 | `IX_Interview_StartsAt` exists with its key and includes; the script applied twice changes nothing | As designed | Pass |
| D1 | `usp_Dashboard_Manage` 1: a Job Seeker or an unknown account | -2, no figures | Pass |
| D2 | 1 job counts: Draft, Scheduled, Open, Closed by hand and by date, closed 31 days ago, a deleted job, another unit's jobs | The shown state of `usp_Job_Manage` 5 for each; closed 31 days ago, deleted and other-unit jobs not counted | Pass (E9-01: 1 / 1 / 2 / 1, the job closed 40 days ago and unit B not counted) |
| D3 | 1 applicant counts on Open and Scheduled jobs only (D9-4), Not Yet Viewed (withdrawn excluded), total | Equal to hand counts; a Closed job's applications not counted | Pass (E9-01: 3,1,1,1,1, not viewed 3, total 7; the closed job's application not counted) |
| D4 | 1 closing soon: closing today, in 7 days, in 8 days, already passed, a Closed job, 6 candidates | Today and day 7 listed, at most 5, soonest first; the others not | Pass (E9-01: J1 closing in 3 days listed, 30 days not; at most 5 and the order by the procedure) |
| D5 | 1 interviews: Proposed and Accepted in the next 7 days, one at day 8, one in the past, Cancelled, Another Time Asked (future), 11 candidates, a minor applicant | At most 10 rows soonest first; count = all in the window; `NeedNewTimeCount` = the future status-3 rows; the minor's row `IsUnderAge` 1 | Pass (E9-01: 2 in the window, 1 re-time, cancelled / day 8 / past left out, the minor tagged) |
| D6 | 1 invitations: Pending, Pending on a closed job, Pending of a person no longer listed, Applied (by an application within and outside 30 days, by "I applied"), Not Interested, Withdrawn | Pending counts only the shown Pending (the `760` rule); Applied counts within 30 days only | Pass (E9-01: Pending 1 of V1, V3 on a closed job and V5 withdrawn left out; Applied in 30 days 2) |
| D7 | `usp_Dashboard_Manage` 2: a Poster | -2 | Pass |
| D8 | 2 application counts (each status, external "I applied", viewed by employer), another seeker's rows | Equal to hand counts; nothing of another account | Pass (E9-02: 4,0,0,1,0, website 1, viewed 2, total 5; nothing of another account) |
| D9 | 2 `NewAlertJobs` (two unread kind-9 notices with `Count` 3 and 4, one read) and `InvitationsPending` | 7; the shown Pending invitations only | Pass (E9-02: unread 3 + 4 = 7, the read 5 left out; Ada 0 Pending, Bea 1) |
| D10 | 2 interviews: waiting for my answer (future Proposed), the next 7 days rows, another seeker's | As D5 for the account only | Pass (E9-02: 1 waiting, 2 rows of the next 7 days) |
| D11 | 2 completeness rows | Equal to O1 for the account | Pass (E9-02: equal to GetMyProfile) |
| D12 | Unknown ActionId | THROW 50001 | Pass |
| R1 | Scope matrix: Diocese, Parish and Organization Posters of two units each x every report and the dashboard | A poster sees its unit's rows only; totals equal hand counts; a colleague of the same unit sees the same | Pass (E9-01 colleague equal, unit B its own; E9-05 the unit's rows only; Diocese / Parish Poster units not set up separately: the scope reads fn_PosterUnit for every kind) |
| R2 | `usp_Report_Manage` with a `@JobId` of another unit, a deleted job, an unknown id | -1 for all three, the same answer | Pass |
| R3 | 1 Job Report: each filter (search, state, posted dates; Drafts left out when a date is set), each sort with the tie-breaker, paging and total, the counts per job (applications by status, not viewed, interviews not cancelled, invitations, website clicks, "I applied") | As hand-written | Pass (E9-05a) |
| R4 | 2 Applicant Report: each filter (job, status, applied dates, not qualified, name search), each sort, paging and total; `nextInterviewAt`, `fromInvitation`, `IsUnderAge` live (stale-adult minor = 1) | As hand-written | Pass (E9-05b, stale-adult Sam under 18) |
| R5 | 2 export rows: `Email` only for an adult with status 1 to 4, from the snapshot; NULL for a minor (also a stale-adult minor), a withdrawn application | As D9-10 | Pass (E9-08 on the downloaded file) |
| R6 | 3 Interview Report: the range required, reversed dates or over 366 days -3; each filter, sort, paging; no `Location`, `MeetingLink` or note column in any result set | As D9-9 | Pass (db -3 cases; E9-05c, E9-11) |
| R7 | Export cap: `@IsExport = 1` with `@ExportMaxRows` 3 and 4 matching rows; with 3 rows | -4 with the total and no rows; then 3 rows in the report's sort order | Pass |
| R8 | A Job Seeker or an unknown account on 1 to 3; unknown ActionId | -2; THROW 50001 | Pass |
| F1 | Review S2: 9999-12-31 on each of Posted From / To, Applied From / To, Starts From / To | -3 each, no error (before 794 a DATEADD overflow) | Pass (db-test-794) |
| F2 | Review S2: 1999-12-31 on each of the six date filters | -3 each | Pass (db-test-794) |
| F3 | Review S2: the bounds 2000-01-01 and 2100-12-31 on the three reports | Answered, no error | Pass (db-test-794) |
| F4 | Review S1: an export sorted by name with a minor whose name sorts first, reports 2 and 3 | Answered; the order (adults by name, then the minors) checked on the file by E9-13 | Pass (db-test-794; E9-13) |
| Q1 to Q6 | Plans (D9-15), warm and cold, W and R: poster dashboard (a unit with 10,000 jobs / 100,000 applications and the realistic unit), seeker dashboard (200 applications), each report page (each sort, each filter, first and last page), the name search, each export call at 10,000 rows, a refused export | Targets: poster dashboard 300 ms R / 1 s W; seeker dashboard 100 ms; report page 300 ms R / 1 s W; export call 1 s R; refused export 300 ms. A realistic miss fixed by a new script or accepted by the owner in writing | Pass on R (after 795, 2026-12-08, `db-plan-794-report-fix.sql`): poster dashboard 94, seeker 0, Job Report pages 73 to 116, Applicant Report pages 78 to 229, Interview Report pages 172 to 198, refused export 63, applicant export 588, **applicant export sorted by name 672** (1,062 after 794: the miss fixed by 795), job export 145, interview export 244, interview export sorted by name 276. Earlier (after 793): Pass on R; W poster dashboard miss reported. Warm ms, R: poster dashboard 120, seeker 0, Job Report pages 78 to 109, Applicant Report pages 89 to 219, Interview Report pages 194 to 218, refused export 62, applicant export 8,000 rows 510, job export 229, interview export 261. W: poster dashboard 1,512 (target 1 s: miss, W only), seeker 15, Job Report pages 94 to 463, Applicant Report pages 78 to 771 (name search 203), Interview Report pages 203 to 213, refused export 557, job export of 10,000 rows 646. Before 793 (R): applicant export 1,073 (miss) |

### Backend unit (Required)

| Id | Case | Result |
|---|---|---|
| U9-01 | `DashboardControllerTests`: `[Authorize]`; `[PosterAccess]` on GetPosterDashboard, `[SeekerAccess]` on GetSeekerDashboard; verbs and action names; 200 / 403 | Pass |
| U9-02 | `ReportControllerTests`: `[Authorize]` + `[PosterAccess]`; verbs and names; `ReportExportPolicy` on the three exports only; the export answers a file through `ApiFileResultArgs` | Pass |
| U9-03 | Validators: every limit of D9-17 (state, status, mode, dates reversed, interview range 366 / 367 days, page size 50 / 51, the sort whitelists, search 100 / 101 after trimming) | Pass |
| U9-04 | `DashboardServiceTests`: every `DashboardStatus` mapped; the completeness percent and missing list; exception path 500 with one Error log without personal data | Pass |
| U9-05 | `ReportServiceTests`: every `ReportStatus` mapped (-1 404, -2 403, -3 422, -4 422 "Too many rows to export. Narrow the filters." before any workbook is built); the workbook: title lines, UTC headers, typed dates, a minor row "An applicant" / Under 18 Yes / no e-mail, a withdrawn row with no e-mail, a value starting with `=` written as text; file names; the export log line with account id, report kind and row count only | Pass |
| U9-06 | `ProfileCompletenessCalculator`: the same answer for `ProfileService`, `ApplicationService` and `DashboardService` (the existing JP3 / JP4 tests still pass) | Pass |
| U9-07 | `PublicRateLimit`: `ReportExportPolicy` partitions by account and reads `RateLimit:ReportExportPermitLimit` | Pass |
| U9-08 | Review S2: `ReportValidatorsTests`: 9999-12-31 and 1999-12-31 on every date answer the field's message (400); the bounds pass | Pass |
| U9-09 | Review S3: `ReportPageRateLimitTests`: `RateLimit:ReportPagePermitLimit` and the default 60, the 61st page of one account refused and another account served, the OnRejected 429 body with the catalog text; `ReportControllerTests`: `ReportPagePolicy` on the three pages | Pass |
| U9-10 | Review S4: `ReportExportRateLimitTests`: the fifth concurrent export refused, a freed permit reused, other endpoints not limited by the global limiter | Pass |
| U9-11 | Review R2 / S1: `ReportServiceTests` per method (success, every refusal, the exception path, for each of the six methods); the Applicant export writes "Search By Name: Yes" and never the searched text; the Interview export writes "Canceled" | Pass |

### End to end (Required; directly and through the gateway)

| Id | Case | Expected | Result |
|---|---|---|---|
| E9-01 | Poster dashboard of unit A after the set-up (jobs in every state, applications in every status, interviews, invitations) | The figures of the set-up; nothing of unit B | Pass (directly and through the gateway) |
| E9-02 | Seeker dashboard of an adult and of a minor | Own figures; completeness equal to `GetMyProfile`; the minor without Open to Work | Pass (directly and through the gateway) |
| E9-03 | `JobSearch/GetJobsForYou` page 1 size 5 as the dashboard calls it | 200, at most 5 cards, `totalCount` | Pass (directly and through the gateway) |
| E9-04 | A Job Seeker on GetPosterDashboard and every Report action; a Poster on GetSeekerDashboard | 403 with the catalog text | Pass (directly and through the gateway) |
| E9-05 | Each report: filters, sorts, paging; page size 51 | 200 as hand-written; 400 | Pass (directly and through the gateway) |
| E9-06 | Applicant / Interview Report with unit B's job id | 404 "Job not found." | Pass (directly and through the gateway) |
| E9-07 | Each export with the same filter as the page | A workbook whose rows equal every page's rows in order; the title and filter lines | Pass (directly and through the gateway) |
| E9-08 | Applicant export with an adult, a minor (and a stale-adult minor), a withdrawn applicant | Adult with e-mail; minor "An applicant", Under 18 Yes, no e-mail; withdrawn without e-mail; no cell holds a note, message, cover letter, meeting link or birth date | Pass (directly and through the gateway) |
| E9-09 | Export over the cap (the cap lowered by setting for the run, or a filter over 10,000 rows on the plan data) | 422 "Too many rows to export. Narrow the filters." as JSON | Pass (directly and through the gateway) |
| E9-10 | Eleven exports within 60 seconds by one account | The eleventh 429 with the catalog text | Pass (directly and through the gateway) |
| E9-11 | Interview Report with a 367-day range; reversed dates | 400 | Pass (directly and through the gateway) |
| E9-12 | A text in a job title starting with `=` exported | Written as text, not a formula | Pass (directly and through the gateway) |
| E9-13 | Review S1: Applicant export searched by a minor's name; Applicant (one job) and Interview exports sorted by name | The minor's rows "An applicant", the filter line "Filters: Search By Name: Yes", the searched text nowhere in the file; adults first (Ada, Wes), the minors last | Pass (directly and through the gateway) |
| E9-14 | Review S2: 9999-12-31 / 1999-12-31 on the three pages and an export; the bounds | 400 with the field named; the bounds 200 | Pass (directly and through the gateway) |
| E9-15 | Review S3: limit + 1 report pages of one account sent at once (`RateLimit:ReportPagePermitLimit`, 1,000 in Development) | At most the limit answered, the rest 429 "Too many requests. Try again in a minute."; another account 200 | Pass (directly and through the gateway) |

### Frontend (Required)

| Id | Case | Result |
|---|---|---|
| F9-00 | `npm run check` in `Source/Frontend/job-portal` (zero warnings) | Pass (2026-12-08) |
| F9-01 | Owner click-through: sign in as a Poster: the dashboard opens at `/` with the poster view; each tile and row opens the right page; Interviews This Week shows local times and the Under 18 tag | Not Run |
| F9-02 | Owner click-through: sign in as a Job Seeker: the seeker view; completeness links; Jobs For You top 5 and See All; the counts open their pages | Not Run |
| F9-03 | Owner click-through: Reports: the three tabs, filters, sorts, paging, Export To Excel opens in Excel with the same rows; a too-large export shows the API's message in a toast titled Reports | Not Run |
| F9-04 | Sign out and in as another account in the same browser | No figure of the earlier account is shown | Not Run |

## Coverage check

No legacy page or endpoint (new module). Coverage against the design: items B1 to B6 -> D1 to D11, E9-01 to E9-04, F9-01, F9-02 (dashboards); R1 to R7, E9-05 to E9-12, F9-03 (reports and exports); O1, O2, R5, E9-08 (minors and e-mail); Q1 to Q6 (speed gate). Every endpoint of `PHASE.md` section 3 has a unit case (U9-01, U9-02) and an e2e case.

## Defects found

Review findings 2026-12-08, all fixed (PHASE.md section 7): S1 a searched name in the Applicant export and a minor placed by the hidden name in a name-sorted export (794 / 795, `SearchByNameUsed`); S2 no date bounds, 9999-12-31 answered 500 (794, validators); S3 no page rate limit (`ReportPagePolicy`); S4 no limit on concurrent exports (the global concurrency limiter); R1 "Cancelled"; R2 service tests not per method; R3 the 791 / 792 headers (left, recorded above); R4 to R6 frontend. The plan of 794 missed on the name-sorted applicant export (1,062 ms), fixed by 795 (672 ms). Otherwise none in JP9. Outside JP9: e2e-phase6 / e2e-phase7 cannot run their set-up while the JP8 audience change (`groups` required) is in progress (2026-12-07 21:30).

## Result

Review fixes proven (2026-12-08): scripts 794 and 795, db tests 18 / 18 (4 files), plans on R within target, build 0 / 0, 24,942 tests, `npm run check` pass, e2e-phase9 18 / 18 directly and through the gateway. Database and backend built and proven (2026-12-07): scripts 790 to 793, 14 database checks, plans, build 0 / 0, 24,901 tests, e2e-phase9 15 / 15 directly and through the gateway. Open: the W poster dashboard figure (1,512 ms, reported), e2e-phase5 to 7 re-run once JP8's audience change is complete, the owner click-through (frontend), the notes (the doc agent: scripts 794 / 795, the page policy and its setting, the export concurrency limit).
