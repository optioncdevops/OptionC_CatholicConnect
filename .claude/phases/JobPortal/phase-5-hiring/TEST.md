# Phase JP5 - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway are started per run from the solution build by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`); SQL runs through `%LOCALAPPDATA%\jp2-helpers\runsql.ps1`; connection strings as environment variables only. Test data is fictional (`example.invalid`, organization ids 9905xx / 9906xx, jobs titled "E2E JP5 ..." / "JP5 ..."), created and removed by each script with every file it stored; the database tests and plans run inside a transaction that is rolled back, the two-session tests on committed rows removed by `db-test-race-cleanup.sql`.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd` 718 (tables, computed `ApplicantName`, indexes, `fn_UnitPosterAccount`) applied twice, 2026-12-07 11:55 | Pass: exit 0 each run |
| `sqlcmd` 719, 720, 721, 722, 723 applied twice each, 2026-12-07 12:01 | Pass: exit 0 each run |
| `sqlcmd` 724 (`usp_Applicant_Manage` file fix and plan fixes, two indexes, `IX_Account_OrganizationId`, `fn_UnitPosterAccount` re-shaped) applied twice, 2026-12-07 12:40 | Pass: exit 0 each run |
| JP4 database tests again against 723: `db-test-709`, `-710`, `-711`, `-712`, `-717` (`phase-4-find-and-apply/`), 2026-12-07 12:12 | Pass: 9/0, 8/0, 16/0, 6/0, 3/0 |
| `db-test-719-applicant.sql` (`Source/Tests/Database/JobPortal/phase-5-hiring/`), 2026-12-07 12:14 | Fail then Pass: 14/2 before 724 (H3, H11: a file of another application, unit or a withdrawn application was answered); 16/0 after 724 |
| `db-test-720-message.sql`, 2026-12-07 12:22 | Pass: 11/0 |
| `db-test-721-interview.sql`, 2026-12-07 12:25 | Pass: 12/0 |
| `db-test-722-notice.sql`, 2026-12-07 12:25 | Pass: 7/0 (first run N6 fixed in the test: XACT_ABORT OFF around the refused delete) |
| Two sessions: `db-test-race-setup.sql`, `db-test-719-race-session-a/-b.sql`, `db-test-721-race-session-a/-b.sql`, `db-test-race-cleanup.sql`, 2026-12-07 12:40 | Pass: R1 to R5 (third run; first runs fixed in the tests: PRINT with a subquery, session B's own look-up blocked by session A's lock); rows left 0 |
| `db-plan-719-applicants.sql` (100,000 seekers, 100,000 applications of one job + 100,000 over 1,000 jobs of one unit, 100,000 messages, 100,000 notices; rolled back), before 724, 2026-12-07 12:33 (cold / warm ms) | Fail: sort 2 193 / 250, sort 3 308 / 297, sort 4 250 / 234, search 589 / 589 (over 200 ms); the apply scanned Account |
| `db-plan-719-applicants.sql` after 724, 2026-12-07 12:45 (cold / warm ms) | Pass: list sort 1 93 / 47, sort 2 63 / 62, sort 3 62 / 47, sort 4 73 / 63, search 99 / 93, filters 42 / 32, withdrawn page 100 47 / 47, small job 0 / 0, counts 62 / 47, detail 79 / 0, thread 218 / 16, send 26 / 0, notices 141 / 31, unread only 31 / 16, badge 16 / 15, My Applications 47 / 47, apply 375 / 16 |
| `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`), 2026-12-07 12:31 | Pass: 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx`, 2026-12-07 12:32 | Pass: every project, 0 failed (JobPortal API 597, JobPortal Application 407) |
| `e2e-phase5.ps1` directly (http://localhost:5090), 2026-12-07 12:45 | Pass: 21/21 (first run stopped in the setup: a helper function missing in the script) |
| `e2e-phase5.ps1` through the gateway (http://localhost:5080/job-portal), 2026-12-07 12:46 | Pass: 21/21 |
| Earlier scripts again: e2e-phase0, 0b, 1a, 1b, 1c, 2, 3, 4 (directly), 2026-12-07 12:49 to 12:51 | Pass: 13/13, 20/20, 31/31, 30/30, 11/11, 27/27, 31/31, 34/34 (phase 4 after its clean-up deletes the test notices and E4-22 / E4-23 know the JP5 fields) |
| **Review fixes.** `sqlcmd` 725 (`usp_Applicant_Manage` re-created from 724: kind-3 notice coalesced, no interviews of a withdrawn application, branches 4, 5, 6) and 726 (`usp_ApplicationMessage_Manage` re-created from 720: the sender's Account row locked before the per-account count, `IsNew` on the thread) applied twice each, 2026-12-07 13:00 | Pass: exit 0 each run |
| `db-test-719-applicant.sql` after 725, 2026-12-07 13:02 | Pass: 18/0 (H7 expects one coalesced kind-3 notice, new H17, H18) |
| `db-test-720-message.sql` after 726, 2026-12-07 13:02 | Pass: 12/0 (new M12; the printed pages show `IsNew` 1 on the new message at the first open and 0 at the second) |
| `db-test-721-interview.sql`, `db-test-722-notice.sql` again, 2026-12-07 13:02 | Pass: 12/0, 7/0 |
| Two sessions again with the new pair `db-test-720-race-session-a/-b.sql` (R6), 2026-12-07 13:02 to 13:03 | Pass: R1 6,949 ms -4; R2 4,998 ms -4; R3 6,959 ms -8; R4 5,006 ms -8; R5 4,997 ms -7; R6 6,965 ms -9 (one message of the poster); rows left 0 |
| `db-plan-719-applicants.sql` after 725 and 726 (new P8 status change), 2026-12-07 13:04 to 13:06 (cold / warm ms) | Pass: list sort 1 110 / 63, sort 2 78 / 78, sort 3 62 / 78, sort 4 79 / 57, search 125 / 94, filters 47 / 31, withdrawn page 100 49 / 47, small job 0 / 0, counts 95 / 41, detail 68 / 16, thread 47 / 0, send 26 / 0, notices 46 / 31, unread only 16 / 31, badge 31 / 16, My Applications 47 / 47, apply 344 / 15, status change 26 / 0; every warm figure under 100 ms |
| `dotnet build CatholicConnect.slnx --no-incremental`, 2026-12-07 13:09 to 13:10 | Fail then Pass: CA1869 and IDE0007, then IDE1006 in the new validator test (fixed in the test); then 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx`, 2026-12-07 13:10 | Pass: every project, 0 failed (JobPortal API 598, JobPortal Application 408) |
| `npm run check` (`Source/Frontend/job-portal`), 2026-12-07 13:12 | Pass: exit 0, zero warnings |
| `e2e-phase5.ps1` directly, through the gateway; `e2e-phase4.ps1` directly, 2026-12-07 13:13 to 13:14 | Pass: 23/23, 23/23, 34/34 |

### Check files named in the script headers (review B3)

Applied scripts are not edited, so four headers keep a file name that does not exist; the real checks are:

| Script header names | Real check |
|---|---|
| 718 `db-test-718-tables.sql` (the one-statement delete) | `phase-5-hiring/db-test-719-applicant.sql` case H15; the tables are used by every JP5 database test |
| 720 and 722 `db-plan-720-722-messages-notices.sql` | `phase-5-hiring/db-plan-719-applicants.sql` P4a, P4b (thread, send) and P5a to P5c (notices, unread only, badge) |
| 723 `db-test-723-application.sql` | `phase-5-hiring/db-test-719-applicant.sql` H1 (apply notices) and H8 (withdraw), `db-test-721-interview.sql` I10, I11 (withdrawn, the seeker reads), `db-test-720-message.sql` M10, and the JP4 tests `phase-4-find-and-apply/db-test-709` to `-712`, `db-test-717-link-answer.sql` run again (12:12) |
| 725, 726 (new) | the headers name the real files: `db-test-719-applicant.sql`, `db-test-720-message.sql`, `db-test-719-race-session-a/-b.sql`, `db-test-720-race-session-a/-b.sql`, `db-test-race-setup.sql`, `db-test-race-cleanup.sql`, `db-plan-719-applicants.sql` |

## Cases

(A case without a recorded result is Not Run.)

### Database (Required)

| Id | Case | Result |
|---|---|---|
| H1 | 718 / 723: `ApplicantName` from the snapshot; the apply's kind-1 notice for every current poster of the unit, coalesced to Count 2; none for another unit | Pass |
| H2, H3 | `usp_Applicant_Manage`: not a poster -2; another unit -1 on note and status, no file, the detail marks nothing viewed | Pass (after 724) |
| H4, H5 | Note rules (empty, blanks, 1,001, control characters -3; tab / CR LF kept, trimmed); standalone notes of two posters of the unit | Pass |
| H6, H7 | Status: stale expected -4, Applied -> Selected -5, new status 5 -3, Applied -> Shortlisted with history, tied note and the seeker's kind-3 notice; Selected cancels the Proposed and future Accepted interviews; the corrections 3 -> 2 -> 4 -> 2; 2 -> 1 refused; since 725 the five changes leave one unread kind-3 notice (Count 5, the latest status) | Pass (after 725) |
| H17 | 725: the kind-3 notice coalesces only while unread: after the seeker reads it, the next change inserts a new row (Count 1), the one after updates it (Count 2, status 4) | Pass |
| H18 | 725: the detail of a withdrawn application answers no interview row although one exists (the printed seventh result set is empty) | Pass |
| H8 | 723 withdraw: kind-2 notices of both posters, the open interview cancelled by the seeker; then -6 (expected Withdrawn), -4; a note still taken | Pass |
| H9 | 200 notes: a note -11, a status change with a note -11, without a note 1 | Pass |
| H10 to H12 | Viewed set once on the first open (detail or download), not for a withdrawn application; the file only of the unit's own, not withdrawn, application | Pass (after 724) |
| H13, H14 | Counts and list run (each sort, the filters, the Withdrawn view, another unit Result -1); the search escapes the wildcards | Pass |
| H15 | 718: one DELETE of an application removes its notes (tied to history), history, messages, interviews and notices | Pass |
| H16, M11, I12, N7 | Unknown ActionId THROW 50001 in the four procedures | Pass |
| M1 to M10 | `usp_ApplicationMessage_Manage`: -2; body rules -3; another unit / seeker -1; employer messages and the seeker's coalesced notice; three in a row then -10, after a reply 1, posters notified; per-application and per-account rate -9 (window slides); read marks of each side only; withdrawn -6 both ways, still readable | Pass |
| M12 | 726: a colleague's new message is `IsNew` 1 at the seeker's first open (the other rows 0) and 0 at the second; it is marked read by the first open | Pass |
| I1 to I11 | `usp_Interview_Manage`: roles -2; 14 value refusals -3; another unit -1, not Shortlisted -5; propose (link trimmed, place not stored, kind-5 notice), second -7; answers (-1, -3, accept with kind-6 notices, -8 twice); cancel (-1, 1 with note and kind-8 notice, -8); another time (kind-7) and a new proposal; a past proposal -8; the 20 limit -11; withdrawn -6; 723 seeker reads with the interviews, unreadMessages, canMessage, hasProposedInterview | Pass |
| N1 to N6 | `usp_Notice_Manage`: not current -2; unread count; mark one (another account -1, ReadAt kept); the list; mark all only the own; an account with notices is not deleted by a cascade (547) | Pass |
| R1 | Two sessions: two status changes with the same expected status (the second waited 6,969 ms and answered -4) | Pass |
| R2 | Two sessions: a select against the seeker's withdraw (waited 5,013 ms, -4, status Withdrawn, no Selected history) | Pass |
| R3 | Two sessions: accept against accept (waited 6,953 ms, -8, one answer) | Pass |
| R4 | Two sessions: accept against cancel (waited 5,007 ms, -8, stays Cancelled) | Pass |
| R5 | Two sessions: two proposals on one application (waited 5,007 ms, -7, one Proposed row) | Pass |
| R6 | 726, two sessions: two sends of one poster on two applications with a per-account limit of 1 (the second waited 6,965 ms for the Account row, then -9; one message stored) | Pass |
| P1 to P8 | Plans at 100,000 rows (applicants list: every sort, the search, the filters, a deep page; counts; detail; thread and send; notices, unread only, badge; My Applications; apply with the coalesced notices; P8 a status change with the coalesced kind-3 notice) | Pass after 724, again after 725 / 726 (every warm figure under 100 ms) |

### Backend unit (Required)

| Id | Case | Result |
|---|---|---|
| U5-01 | `ApplicantControllerTests`: `[Authorize]` + `[PosterAccess]`, each verb and action name, the 16 KB limit of the five JSON writes, the argument passed, 201 / 404 / 409 / 422 / 403, the file as an attachment with nosniff | Pass |
| U5-02 | `NoticeControllerTests`: `[Authorize]` only, verbs and names, 200 / 401 / 404 | Pass |
| U5-03 | `ApplicationControllerTests`: the four seeker actions (verbs, names, 16 KB limits, statuses) | Pass |
| U5-04 | `ApplicantValidatorsTests`, `HiringValidatorsTests`, `NoticeValidatorsTests`, InterviewAnswer tests: every limit of `HiringLimits` (page 50, sort "1" to "4", status ranges, note 1,000 / message 2,000 / answer 500 plain text, start 60 minutes to 180 days, IANA time zone, 15 to 480 minutes, mode, place 300, https link 500) | Pass |
| U5-05 | `ApplicantServiceTests`: every HiringStatus of each action with its status and message, 404 per kind, the snapshot as the profile (and an unreadable one logged), the allowed statuses of D5-5, the file (stored name, folder, content type, cleaned name with the resume / file fallbacks, missing file logged), every exception path 500 with an Error log | Pass |
| U5-06 | `NoticeServiceTests`: the sentence of every kind (coalesced counts, sender by side, status names), 401 for an account no longer current, the marks, the exception paths | Pass |
| U5-07 | `ApplicationServiceTests`: the four seeker actions mapped, the answer sent (Accepted / AnotherTimeAsked), the exception paths | Pass |
| U5-08 | `TooManyRequestsResultFilterTests`: 429 with the body unchanged; other answers untouched | Pass |
| U5-09 | `ApplicantValidatorsTests.Interview_StartWithOffset_ComparedInUtc`: a start two days ahead with +05:30 or -12:00 passes, 30 minutes ahead written with +14:00 is refused, a JSON body with +05:30 binds to the same UTC moment (`UtcDateTime`, Kind Utc) | Pass |
| U5-10 | `ApplicantServiceTests.GetApplicantMessagesAsync_KeepsIsNewAndIsRead`: `IsNew` and `IsRead` of the thread page pass through unchanged | Pass |

### End to end (Required; `e2e-phase5.ps1`, directly and through the gateway)

| Id | Case | Result |
|---|---|---|
| E5-01, E5-02 | Anonymous 401; a seeker on the Applicant actions and a poster on the seeker hiring actions 403 | Pass |
| E5-03 | A poster of another unit: 404 on counts, list, detail, file, status, note, messages and proposal; nothing marked viewed | Pass |
| E5-04, E5-05 | Coalesced "2 new applications for ..." for both posters of the unit; counts with title, state, openings and the five statuses | Pass |
| E5-06 | List: sort by name, row fields, not qualified and under 18, the filters, search, sort 9 and page size 51: 400 | Pass |
| E5-07 | Details: the profile object with the e-mail, cover letter, résumé, answers with screen-out marks and the file answer, allowedStatuses; viewed set and seen by the seeker | Pass |
| E5-08, E5-09 | Files as PDF attachments with their names, another application's file 404, nosniff | Pass |
| E5-10, E5-11 | Transitions (not allowed 409, stale 409, 400, 200 "Status updated.", the colleague's stale 409); notes and history with the authors; no note in the seeker's history | Pass |
| E5-12 to E5-14 | Messages both ways, unreadMessages, the employer by its hiring name, "Wait for a reply" 409, the colleague's coalesced message notice and the read marks, the rate 429 | Pass |
| E5-15 to E5-17 | Interviews: not Shortlisted 409, propose 201, second 409, bad time zone 400; accept (another seeker 404, 200, again 409) and the poster's notice; another time, cancel, cancel again 409; the notices of both sides | Pass |
| E5-18 | Selected cancels the accepted coming interview; unread count, mark one (another account 404), mark all | Pass |
| E5-19 | Withdraw: the posters' notice, the details with the name, dates and history only, file 404, status and messages 409, the Withdrawn filter with statusChangedAt | Pass |
| E5-20, E5-CL | Another seeker 404; a 20 KB body refused and not stored; every test row and file removed | Pass |
| E5-12, E5-13 (since 726) | The seeker's first read shows the employer's unread message with `isNew` true; the colleague's first read of the seeker's messages `isNew` true; the seeker's own message then `isRead` true and `isNew` false | Pass |
| E5-19 (since 725) | The withdrawn details also carry `withdrawnAt`, `canProposeInterview` false and no interview, although an open interview existed before the withdraw | Pass |
| E5-21 | An interview start sent with +05:30 is stored and shown as the same UTC moment (201); 30 minutes ahead written with +14:00 is refused (400) | Pass |
| E5-22 | Shortlisted, then Selected while the seeker had not read the first notice: one kind-3 notice "Your application for E2E JP5 Organist is now Selected." | Pass |

### Frontend owner click-through (Required; a browser against the API through the gateway)

| Id | Case | Expected | Result |
|---|---|---|---|
| F5-01 | Applicants: pick a job, the status tabs, filters, search, sort, paging; open an applicant | Rows from the server with the total; the details with the profile sent | Not Run |
| F5-02 | Change the status with a note; a stale change from a second tab | "Status updated."; a 409 shows the API message and the page reloads | Not Run |
| F5-03 | Download Résumé and a file answer; add a note | The file downloads; "Note added." | Not Run |
| F5-04 | Messages both ways; Show Older | The thread updates; the limits show the API messages | Not Run |
| F5-05 | Propose, accept, ask for another time, cancel | The toasts with the API messages; the lists follow | Not Run |
| F5-06 | Notices: the bell count, the list, open a notice, Mark All As Read | The target page opens; the count goes down | Not Run |
| F5-07 | A withdrawn application on the poster's side | Name, dates, history and notes only; actions closed | Not Run |
