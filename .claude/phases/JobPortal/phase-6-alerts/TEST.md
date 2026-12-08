# Phase JP6 - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway are started per run from the solution build by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`); SQL runs through `%LOCALAPPDATA%\jp2-helpers\runsql.ps1` (the password only in an environment variable, never printed). The background worker stays off in every run (`BackgroundJob:Enabled` and `NoticeMail:Enabled` false in every committed settings file): the alert run of the database and end-to-end tests is `JobPortal.usp_AlertRun_Manage` called directly, as the worker calls it; the worker itself is covered by unit tests with fakes. No mail is sent. Every test row is fictional (e-mails at example.invalid, jobs titled "JP6 ..." / "E2E JP6 ...") and is rolled back or removed by the test.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd` 727 (tables, `Notice.JobAlertId`, `CK_Notice_Kind` 1 to 9, the Notice indexes, `IX_Job_PublishAt`, the lease seed) applied twice, 2026-12-07 13:37 | Pass: exit 0 each run |
| `sqlcmd` 728, 729, 730, 731 applied twice each, 2026-12-07 13:40 | Pass: exit 0 each run (729 re-applied twice at 13:46 after the lease boundary `LeaseUntil <= now`) |
| `db-test-728-job-alert.sql` (`Source/Tests/Database/JobPortal/phase-6-alerts/`), 2026-12-07 13:43 | Pass: 13/0 |
| `db-test-729-alert-run.sql`, 2026-12-07 13:46 | Fail then Pass: 13/3 (R2 to R4: the test did not expect J6, applied by seeker 1 only, to be sent to seeker 2 and the minor; expectations corrected), then 16/0 |
| `db-test-729-poison.sql` (committed rows, cleaned at both ends), 2026-12-07 13:48 | Pass: 5/0 |
| Two sessions: `db-test-729-race-setup.sql`, `db-test-729-race1..3-session-a/-b.sql`, `db-test-729-race-cleanup.sql`, 2026-12-07 13:49 to 13:52 | Pass on the third run: W1 31 ms (READPAST), W2 waited 8,143 ms then -12, W3 waited 8,141 ms then deleted, no orphan; rows left 0 (first run Msg 1046 / 102 in the test files; second run W1 failed in the test: session A's copy of the claim kept a read-ahead U lock in its open transaction) |
| `db-test-730-jobs-for-you.sql`, 2026-12-07 13:53 | Fail then Pass: 3/1 (Y1 read the job letter at the wrong position in the test), then 4/0 |
| JP5 `db-test-722-notice.sql` against 731, 2026-12-07 13:53 | Pass: 7/0 |
| `db-plan-729-alert-run.sql` (100,000 jobs, 1,000 in the window, 10% Everyone; 20,000 seekers; 100,000 alerts; 101,000 notices; rolled back), before 732, 2026-12-07 14:05 (cold / warm ms) | Fail: batch of 200 6,375 / 5,779; 25 batches 162,648 (queue of 100,000 extrapolated 54 minutes); empty window 125 / 47; list 109 / 62; Alert Jobs 1,741 / 313; notices 31 / 0; mail claim 235 / 78; clean-up 172 / 125 |
| `sqlcmd` 732 (`usp_AlertRun_Manage` plan fix) applied twice; `db-test-729-alert-run.sql`, `db-test-729-poison.sql` again, 2026-12-07 14:12 | Pass: exit 0 each run; 16/0, 5/0 |
| `db-plan-729-alert-run.sql` after 732, 2026-12-07 14:17 (cold / warm ms) | Partly: batch of 200 4,351 / 4,017; 25 batches 123,686 (4,947 per batch; queue extrapolated 41 minutes); empty window 78 / 31; list 47 / 63; Alert Jobs page 1 1,511 / 334, page 30 308 / 385; notices 31 / 0; mail claim 230 / 78; clean-up of 1,000 156 / 141; the visible-set statement 17,806 reads, 53 ms per account (drives from the new jobs). The batch and queue targets of D6-10 are not met on this data (every alert reaches the 100 cap: 13,902 jobs sent per batch of 200) |
| Alert Jobs shape experiment (scratch, same data), 2026-12-07 14:25 | IN `fn_VisibleJob` 193 / 203 ms (kept), CROSS APPLY by id 824 / 901, EXISTS 198 / 187 |
| `db-plan-730-jobs-for-you.sql` (100,000 Everyone jobs, 3 skills each; a seeker with 50 skills and 5 places; rolled back), before 733, 2026-12-07 15:47 | Fail: stopped by hand after more than 8 minutes in the score statement (the procedure's plan was cached by the small db test); the session's transaction rolled back |
| `sqlcmd` 733 (`usp_JobForYou_Manage` with OPTION (RECOMPILE) on the four table-variable statements) applied twice; `db-test-730-jobs-for-you.sql` again, 2026-12-07 16:13 | Pass: exit 0 each run; 4/0 |
| `db-plan-730-jobs-for-you.sql` after 733, 2026-12-07 16:20 (run 1 / run 2 ms) | Partly: page 1 3,463 / 2,714, page 20 3,346 / 2,584, no signal 0 / 0. Per step (cold): visible set 1,472 (100,000 rows), skill matches 1,021, score 890 (87,498 rows), page 141. The 300 ms target is not met on this worst case (every job Everyone and nearly every job scoring) |
| Flake probe (a temporary script through the e2e helper, deleted after): publish an Everyone job through the API, read Jobs for You at once, 40 times, 2026-12-07 15:52 to 16:00 | Reproduced: 10 of 40 first reads missed the job (total 0), the second read listed it; read through the procedure directly 5 of 20; at every miss `DATEDIFF(MICROSECOND, PublishAt, SYSUTCDATETIME())` was negative (-37 to -326 µs) and the server clock advanced in steps of about 15.6 ms; no clock skew between 11 schedulers (960 reads on 48 sessions, none backwards). Cause: `usp_Job_Manage` stores PublishAt rounded to datetime2(3) (up to 0.5 ms ahead), `fn_VisibleJob` compared it with the unrounded `SYSUTCDATETIME()` |
| `db-plan-730-jobs-for-you.sql` before 735 (now two data sets, W worst case and R realistic, each rolled back), 2026-12-07 16:22 (run 1 / 2 / 3 ms) | W page 1 3,728 / 2,830 / 2,997, page 20 2,935 / 2,886 / 2,831; R page 1 891 / 433 / 443, page 20 447 / 443 / 432; no signal 0 to 15 |
| `sqlcmd` 734 (`fn_VisibleJob`: the clock rounded to datetime2(3); PublishAt and the type ids answered) and 735 (`usp_JobForYou_Manage` set-based) applied twice each, 2026-12-07 16:25 to 16:30 (735 re-applied three times while tuned: no-signal early answer), last at 17:00 | Pass: exit 0 each run; the pages and totals of 733 and 735 compared equal on the W data (page 1 and 20 of 50 rows, byte for byte) |
| `sqlcmd` 736 (`usp_AlertRun_Manage`: set-based batch, one write transaction with a per-account fallback, the 5-minute watermark overlap) applied twice, 2026-12-07 17:00; tuned before inside rolled-back runs of the plan (per-account visible statement through CROSS APPLY 6.2 s per batch, rejected; set-based rule 3.7 s; per-account tables never emptied 2.4 s; one write transaction 1.9 s) | Pass: exit 0 each run |
| Database tests after 734 to 736, 2026-12-07 17:00: `db-test-728` 13/0, `db-test-729-alert-run` 16/0 (R3 now expects the watermark 5 minutes before the last run, 736), `db-test-729-poison` 5/0 (the failed batch is written again one account at a time), `db-test-730` 4/0 (the same order and reasons), `db-test-734-visible-clock` 3/0, `db-test-736-alert-visible` 3/0, JP5 `db-test-722-notice` 7/0; JP2 / JP3 / JP4 against the new `fn_VisibleJob`: 696 23/0, 697 9/0, 706 15/0, 709 9/0, 710 8/0, 711 16/0, 712 6/0 | Pass |
| Two sessions again after 736 (`db-test-729-race-setup`, race 1 to 3 A / B, clean-up), 2026-12-07 17:01 | Pass: W1 103 ms (READPAST), W2 waited 8,985 ms then -12, W3 waited 9,051 ms then deleted, no orphan; rows left 0 |
| `db-plan-730-jobs-for-you.sql` after 735, 2026-12-07 17:05 (run 1 / 2 / 3 ms) | W (100,000 Everyone jobs, 87,498 scoring): page 1 1,276 / 553 / 505, page 20 490 / 506 / 522; R (100,000 jobs of a year, 4,291 visible in 60 days): page 1 694 / 188 / 188, page 20 188 / 188 / 207; no signal 0. Realistic meets 300 ms; the worst case does not (about 0.5 s; was 2.6 to 2.9 s) |
| `db-plan-729-alert-run.sql` after 736 (worst case: 1,000 new jobs, every alert near the cap, 13,902 sent per batch), 2026-12-07 17:07 (cold / warm ms) | Partly: batch of 200 2,746 / 2,385; 25 batches 67,683 (2,707 per batch; queue extrapolated 22.6 minutes; an earlier run at 16:47 1.9 s warm); Q11 80 alerts, 0 pairs different from fn_VisibleJob; empty window 136 / 78; list 104 / 57; Alert Jobs page 1 788 / 324, page 30 323 / 307; notices 31 / 0; mail claim 260 / 104; clean-up 172 / 136. Q9 prints no figure since 736 (the statement is compiled with RECOMPILE, so it is not kept in the query statistics) |
| `db-plan-736-alert-run-realistic.sql` (new: 100,000 jobs of a year, 274 in the window, 5 % Everyone; the same 20,000 seekers and 100,000 alerts), before 736 at 16:55 and after at 17:09 (cold / warm ms) | Before (732): batch 2,273 / 1,433, 1,763 per batch, queue 14.7 minutes. After (736): 1,413 / 1,018, 1,252 per batch, queue 10.4 minutes (the run at 16:55, just after the 732 one: 1,487 / 862, 944 per batch, queue 7.9 minutes); Q11 0 pairs different. The development server was shared with other agents during these runs |
| Alert Jobs shape experiment (scratch, 100,000 jobs, a seeker who may see 41,523, 3,000 sent rows), 2026-12-07 16:58 | No cheap fix: current 188 ms warm, SELECT INTO a temporary table 182 to 187, EXISTS with the Job join 193 to 198. The cost is the seeker's whole visible set; not changed |
| `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`), 2026-12-07 15:19 | Fail then Pass: the two existing fakes of `IJobSearchService` / `IJobSearchRepository` lacked the new member, then IDE0005 (a global using the test namespace already sees); then 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx`, 2026-12-07 15:21 | Pass: every project, 0 failed (JobPortal API 640, JobPortal Application 453) |
| `e2e-phase6.ps1` directly (http://localhost:5090), 2026-12-07 15:24 to 15:50 | Pass: 18/18 (first run 14/18: the test's Organ alert filtered on the hiring diocese of an organization job, and PowerShell 5.1 unwrapped one-element arrays; E6-14 missed a just-published job on its first read in 2 of 12 runs, see the note below) |
| `e2e-phase6.ps1` through the gateway (https profile, http://localhost:5080/job-portal), 2026-12-07 15:52 | Pass: 18/18 |
| After 734 to 736, the E6-14 retry removed (one read right after the publish): `e2e-phase6.ps1` directly 16 times, 2026-12-07 17:02 to 17:05; through the gateway (https profile) at 17:03; `e2e-phase5.ps1` and `e2e-phase4.ps1` directly at 17:03 / 17:04 | Pass: 18/18 every run, 18/18 through the gateway, 23/23, 34/34; no dotnet process left |
| Earlier scripts again directly: e2e-phase0, 0b, 1a, 1b, 1c, 2, 3, 4, 5, 2026-12-07 15:55 to 16:05 | Pass: 13/13, 20/20, 31/31, 30/30, 11/11, 27/27, 31/31, 34/34; phase 5 22/23 then 23/23 (E5-04's notice field list now includes the contract's `jobAlertId`, 731) |
| Live worker smoke: the API started once with `BackgroundJob__Enabled=true`, `BackgroundJob__RunOnStart=true` in that process's environment only (mail off), 2026-12-07 15:41 | Pass: one round at the start through the real DI scope and procedure ("background round alerts: 1 batches, 0 alerts run ..." and "done: ... 214 ms."), the lease released |
| `dotnet build` / `dotnet test` again after the CRLF normalisation of the changed C# files, 2026-12-07 15:40 | Pass: 0 / 0; every project, 0 failed |
| Review of 736 (S1 to S6, R1 to R9), 2026-12-07 17:27 to 18:25: before 737, the new tests against 736: `db-test-737-alert-write.sql` and the two-session W4 pair | Fail as expected: G1 (a duplicate sent row: AlertsFailed 1, error 2627, the account poisoned), W4 (6 sent: the closed job and the inactive account's jobs) |
| `sqlcmd` 737 (`usp_AlertRun_Manage`: duplicate skipped, the sent rows filtered again inside the write, FORCESEEK on the claimed alerts, the minor's name blank in the mail claim) applied twice, first at 17:27, re-applied twice after each change, last at 18:09 | Pass: exit 0 each run |
| Database tests on 737, 2026-12-07 18:09: `db-test-727-tables` 7/0 (run twice, new), `db-test-728` 13/0, `db-test-729-alert-run` 16/0, `db-test-729-poison` 5/0, `db-test-730` 4/0, `db-test-734-visible-clock` 3/0, `db-test-736-alert-visible` 5/0 (V4, V5 new), `db-test-737-alert-write` 4/0 (new) | Pass |
| Two sessions on 737, 2026-12-07 18:09: W1 to W3 (`db-test-729-race*`), W4 (`db-test-737-race4-session-a/-b.sql`, new) | Pass: W1 93 ms, W2 waited 8,762 ms then -12, W3 waited 8,834 ms, W4 waited 6,127 ms then 2 sent (X Keep, Apply; nothing of the closed job or the inactive account); rows left 0. Earlier on 737 without FORCESEEK (17:36 / 17:38): W1 waited 27,939 and 23,138 ms on session A's alert rows (`SELECT @MinWatermark` scanned JobAlert; fixed by FORCESEEK, then 828 ms); W3 once 25,161 ms while another agent's 100,000-row test held locks, 8,802 ms on the rerun |
| `db-plan-729-alert-run.sql` after 737, with 736 re-applied for a baseline in the same hour, 2026-12-07 17:47 to 18:08 (cold / warm / average of 25 ms) | 736: 2,247 / 1,548 / 2,243. First 737: 9,395 / 2,565 / 3,391 (per statement: the sent INSERT 1.2 s instead of 0.57 s, a Halloween spool because it read its own table in NOT EXISTS). Final 737 (@Open, @Current, the rows to send chosen into @Send first): 2,788 / 2,127 / 2,520 (queue extrapolated 21 minutes); Q11 80 alerts, 0 pairs different from `fn_VisibleJob` on every run; empty window 151 / 63; list 172 / 47; Alert Jobs 537 / 156; mail claim 214 / 47; clean-up 73 / 47. The server was shared with the JP7 agents' plan tests |
| `dotnet build CatholicConnect.slnx --no-incremental`, 2026-12-07 17:30 to 18:10 | Fail (another agent's half-finished JP7 files: `InvitationRowResult`, `ITalentRepository` not found) three times, then Pass at 18:10: 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx --no-build`, 2026-12-07 18:11 | Pass: every project, 0 failed (JobPortal API 702, JobPortal Application 519; both include the JP7 agents' tests) |
| `e2e-phase6.ps1` directly 18:12, through the gateway (https profile) 18:25; `e2e-phase5.ps1` directly 18:24 | Pass: 18/18, 18/18, 23/23 (E6-03 now expects "Frequency must be Daily or Weekly.") |

Note on E6-14 (closed 2026-12-07 by 734): twice in twelve runs the first Jobs for You read made right after a publish did not list the job just published. Cause, proven by a probe (10 of 40) and by `db-test-734-visible-clock.sql` C1 (the 707 comparison hid the job in 20 of 20 moments whose time rounds up): `usp_Job_Manage` stores PublishAt as datetime2(3), rounded, so up to 0.5 ms later than the publish; `fn_VisibleJob` compared it with the unrounded `SYSUTCDATETIME()`, and the server clock moves in steps of about 15.6 ms, so for up to one step the job was "scheduled". 734 compares with `CAST(SYSUTCDATETIME() AS datetime2(3))`. The same gap could lose a job for good in the alert run (candidates up to the rounded @Now, then the watermark moved past them); 734 closes it, and 736 adds a 5-minute watermark overlap for a publish that commits after a run read the jobs (its PublishAt is the start of its call). The e2e retry is removed.

## Cases

(A case without a recorded result is Not Run.)

### Database (Required)

| Id | Case | Result |
|---|---|---|
| A1 | `usp_JobAlert_Manage`: a Poster or an unknown account -2 on insert, update, delete, pause | Pass |
| A2 | Insert: name and search trimmed, duplicate type ids stored once; `WatermarkAt` = `CreatedAt`; `NextRunAt` + 1 day (Daily) / + 7 days (Weekly) | Pass |
| A3 | Every bad filter -3 (blank name, frequency 3, hiring kind 5, unknown category, deleted diocese, unknown type, a decimal id, an object, a list over 200 characters, malformed JSON); nothing stored | Pass |
| A4 | Name unique per account, case-insensitive (-7); another account may use it | Pass |
| A5 | At most 10 alerts (the 11th -8), counted under the account row lock | Pass |
| A6 | Update: another account -1, the name of another own alert -7, a bad filter -3; a frequency change re-computes `NextRunAt` from the creation; the watermark kept; types replaced | Pass |
| A7 | Get: the own alert with its type ids; another account's: empty | Pass (printed) |
| A8 | Pause / resume: another account -1, no flag -3; a resume clears the system pause and `FailCount`, sets the watermark to now and the next run to now + one period | Pass |
| A9 | List: newest first, `NextRunAt` NULL while paused, `UnreadCount` = the new jobs of the unread kind-9 notices, the type names | Pass (printed) |
| A10, A11 | Alert Jobs: only the jobs visible now (1 of 3: another place, closed), the own alert's kind-9 notices marked read, another account's call marks nothing | Pass |
| A12 | Delete: another account -1; the own: its notices, sent rows and types removed in one transaction | Pass |
| A13 | Unknown ActionId THROW 50001 | Pass |
| R1 | Lease: taken, renewed by its holder, refused to another (-12), no holder -12; a batch of a non-holder -12 with nothing claimed | Pass |
| R2, R3 | Visibility at sending: never a job of another place, closed, scheduled, past its closing date, or of an account no longer current; applied jobs left out for the one who applied; one kind-9 notice per alert with jobs (Count = jobs); watermarks and next runs moved; a paused alert untouched | Pass |
| R4 | A repeated run (watermarks set back) sends nothing twice (`JobAlertSent` primary key) | Pass |
| R5 | Coalescing: an unread kind-9 notice is raised (Count + n); after it is read a new row is written | Pass |
| R6 | A new alert and a resumed alert get none of the jobs published before them | Pass |
| R7 | Every filter: search, category, employment type, workplace type, hiring kind, hiring diocese | Pass |
| R8 | The cap: 100 of 105 sent (the newest), the notice raised by 100 | Pass |
| R9 | A long-idle alert runs once and its next run moves by whole periods past now (Daily -60 h -> +12 h; Weekly -20 days -> +1 day) | Pass |
| R10 | 731: the notice list answers `JobAlertId` and `AlertName` | Pass (printed) |
| R11, R12 | Mail claim: a non-holder -12 stamps nothing; the holder stamps the unread recent notices (a minor's too) and answers only the adults; a 30-hour-old notice never stamped; read notices untouched; a second claim answers nothing | Pass |
| R13 | Clean-up: a non-holder -12; a notice read 200 days ago deleted, an unread one of 200 days and one read 10 days ago kept; an old sent row of a closed job deleted, of an open job kept; no application touched | Pass |
| R14 | Release: by another -12, by the holder 1; taken by another after the release; taken over after an expiry | Pass |
| R15 | Delete of an alert that has run: its notices and sent rows gone, no kind-9 notice without its alert | Pass |
| R16 | Unknown ActionId THROW 50001 | Pass |
| P1 | Poison: a failing account (error 8115, forced by an unread notice at the int maximum) rolls back alone; the other account's run commits; `FailCount` 1, `NextRunAt` + 60 minutes, the watermark kept | Pass |
| P2, P3 | Four failures: still active; the fifth: paused by the system; not claimed again | Pass |
| P4 | Resume clears the system pause | Pass |
| W1 | Two sessions: while session A holds seeker 1's alerts, session B's batch skips them (READPAST, 31 ms) and runs seeker 2's alert only | Pass |
| W2 | Two sessions: a second runner asks for the lease while A takes it: waits (8,143 ms), then -12; its batch -12 with nothing claimed | Pass |
| W3 | Two sessions: the seeker deletes an alert while A's run of it is open: the delete waits (8,141 ms), then removes the alert and the notice A wrote; no orphan | Pass |
| C1 to C3 | `db-test-734-visible-clock.sql`: a job published at a moment that rounds up is visible at once (20 of 20; 707 would have hidden it in all 20); a job 1 second in the future is not; an alert run in the clock step of the publish sends it | Pass |
| V4, V5 | `db-test-736-alert-visible.sql` extended (review of 736, run against 737): a minor, a seeker of the other diocese who would work in a parish and a vicariate of the first, a seeker whose places are also the own diocese and parish, three source-1 accounts from `dbo.UserDetails` (current, user row locked, parish changed); a draft, closed, deleted, scheduled and past-closing Everyone job | Pass: sent / fn_VisibleJob 8/8, 10/10, 9/9, 4/4, 0/0, 0/0; 47 pairs, 0 different; no job that is not Open sent |
| G1 | `db-test-737-alert-write.sql` (S1): a job already in `JobAlertSent` for an alert whose matching does not look it up (LastRunAt NULL) is skipped, not a failure | Fail on 736 (AlertsFailed 1, error 2627, the account poisoned), Pass on 737 (FailCount 0, run, J2 sent, notice Count 1) |
| G2 | `db-test-737-alert-write.sql` (S2, one session): closed, deleted, draft, scheduled, past-closing jobs and an account no longer current get nothing | Pass |
| G3 | `db-test-737-alert-write.sql` (S6): the poster's mail claim answers ApplicantName "Ada Adult" for the adult and empty for an account stored as not adult, a source-1 account whose parish record says 10 years old and a source-2 parishioner born 12 years ago (Parish.Member.DateOfBirth is NOT NULL here, so "no birth date" cannot be built) | Pass (printed) |
| W4 | Two sessions (`db-test-737-race4-session-a/-b.sql`, S2): B's batch waits in its visible-set statement on A's uncommitted application; A closes a job and makes seeker Y inactive, then commits; the write re-checks the matches | Fail on 736 (6 sent: Close and Y's jobs), Pass on 737 (2 sent: X Keep and Apply; Y 0; waited about 6 s) |
| T1 to T6 | `db-test-727-tables.sql` (named in 727's header; run twice, rolled back; 727 itself is not applied again, see the note): five tables, `Notice.JobAlertId`, the 12 indexes; `FK_Notice_JobAlert` NO ACTION, the alert cascades from the account and to its types and sent rows, `FK_JobAlertSent_Job` not; the lease seed; `CK_Notice_Kind` takes 9 and refuses 0; an alert with a notice cannot be deleted | Pass: 7/0 twice |
| V1 to V3 | `db-test-736-alert-visible.sql`: the run sends exactly the jobs `fn_VisibleJob` shows (Everyone, own diocese / vicariate / parish, another vicariate, another diocese and its parish with and without OpenToMovers; a mover 10, a seeker of the other diocese 6, an account no longer current 0; 16 pairs, 0 different) | Pass |
| Y1 to Y4 | `usp_JobForYou_Manage`: A (2 skills, employment type, own parish, new) 60, D (6 skills counted 5) 50, B (workplace type, own deanery, new) 30, F (a place the seeker would work, new) 15 in that order; C (nothing), E (own diocese only, 5), G (applied), H (70 days old), I (closed) never; no signal or a Poster: HasSignals 0, empty; unknown ActionId THROW | Pass (Y2, Y3 printed) |
| Q1 to Q9 | Plans at 100,000 rows: the alert batch, the queue, an empty window, the list, Alert Jobs, the notice list, the mail claim, the clean-up, the visible-set reads | Partly after 736 (figures above): realistic data about 1.0 s a batch, queue 8 to 10 minutes (met or at the limit); worst case 1.9 to 2.4 s a batch, queue about 23 minutes (not met); Alert Jobs about 190 to 320 ms warm (not changed) |
| Q10 | Plan of Jobs for You at 100,000 jobs (after 735) | Realistic: 188 to 207 ms warm (met); worst case (100,000 Everyone jobs, 87,498 scoring): about 0.5 s warm (not met; was 2.6 to 2.9 s) |
| Q11 | The sent jobs of every no-filter alert of Q1 equal the newest 100 of `fn_VisibleJob` (worst case and realistic data) | Pass: 80 alerts, 0 pairs different (again after 737, 2026-12-07 18:08) |

### Backend unit (Required)

| Id | Case | Result |
|---|---|---|
| U6-01 | `JobAlertControllerTests`: `[Authorize]` + `[SeekerAccess]`, each verb and action name, the 16 KB limit of the three JSON writes, the argument passed, 200 / 201 / 403 / 404 / 409 / 422 | Pass |
| U6-02 | `JobSearchControllerTests`: GetJobsForYou is a GET with its name and passes the paging | Pass |
| U6-03 | `JobAlertValidatorsTests`: a valid alert with and without filters; a blank name, a name over 100 after trimming (100 with spaces around passes; since the review the length is the one `ConversionHelper.TrimSqlWhitespace` leaves, which the repository binds: tab, CR, LF and space trimmed, a no-break space counted), each filter with its own message ("Category is not valid.", "Employment Type is not valid.", "Workplace Type is not valid.", "Hiring For is not valid.", "Diocese is not valid."), "Frequency must be Daily or Weekly.", frequency 0 / 3, keywords over 100, 7 employment / 4 workplace types, ids 0 / 300 / -1, an id twice, category 0, hiring kind 0 / 5, diocese 0; the update id, the pause id, the Alert Jobs page size and id | Pass |
| U6-04 | `JobAlertServiceTests`: every AlertStatus of add, update, pause, delete with its status and message (201 with { id }), 404 for another account's alert on get and Alert Jobs, every exception path logged | Pass |
| U6-05 | `BackgroundJobServiceTests`: the lease refused (Information, nothing done); batches until one is not full, the counts, clean-up and release; the batch limit of a round; a failing account logged at Error with its id and SQL error number only; a lost lease stops the round (no clean-up, no release); mail off by either switch; mail on without an AppUrl that is an absolute http / https address (blank, `<set-at-deployment>`, `javascript:`, a relative path, ftp) warns and claims and sends nothing, a valid http / https address is linked; the digest of an adult with the HTML-encoded sentences, the subject and the link; a failed or throwing send counted and logged without the e-mail, name or alert name; an exception never escapes | Pass |
| U6-06 | `NoticeServiceTests`: kind 9 "1 new job matches your alert "{name}"." / "{n} new jobs match your alert "{name}"." and its jobAlertId | Pass |
| U6-07 | `JobSearchServiceTests`: Jobs for You answered, its exception path | Pass |
| U6-08 | `JobPortalWorkerTests`: off by default with the design values and the clamps; disabled returns without a round; RunOnStart runs one round in a scope with the holder GUID:pid:machine; registered as a hosted service | Pass |

### End to end (Required; `e2e-phase6.ps1`, directly and through the gateway)

| Id | Case | Result |
|---|---|---|
| E6-01 | Anonymous 401; a Poster 403 on the alerts and Jobs for You | Pass |
| E6-02 | AddJobAlert 201 "Job alert saved." with { id }; the same name for another seeker | Pass |
| E6-03 | Name taken 409; a category that does not exist 422; a blank name, frequency 3, 7 employment types 400 with their messages | Pass |
| E6-04 | The 11th alert 422 "You can have at most 10 job alerts."; deletes 200 "Job alert deleted." | Pass |
| E6-05 | GetJobAlerts / GetJobAlert: the contract names (summary, lastRunAt, nextRunAt, unreadCount, the ids, [] for none) | Pass |
| E6-06 | Another seeker's alert 404 "Job alert not found." on get, jobs, update, pause, delete | Pass |
| E6-07 | Update, pause (isPaused, nextRunAt null), resume with their messages | Pass |
| E6-08 | The run: a diocese-1 job sent to both alerts of seeker 1 and not to seeker 2; one kind-9 notice per alert with its sentence and jobAlertId | Pass |
| E6-09 | Alert Jobs { alert { id, name }, page }: the job with sentAt; the alert's notice read after it; seeker 2's alert 0 jobs | Pass |
| E6-10 | A second run sends nothing and raises no notice | Pass |
| E6-11 | The list after the run: lastRunAt; unreadCount 1 / 0 | Pass |
| E6-12 | The job closed: Alert Jobs no longer shows it | Pass |
| E6-13 | Jobs for You without signals: hasSignals false, empty | Pass |
| E6-14 | Jobs for You: the own-diocese job before the Everyone job; reasons { skillMatches, employmentType, workplaceType, place, isNew }; one read right after the publish | Pass (16 direct runs and the gateway after 734; see the note) |
| E6-15 | Kind-9 notices carry jobAlertId; deleting the alert removes them; a second delete 404 | Pass |
| E6-16 | Page size 51 on Alert Jobs and Jobs for You 400; a 20 KB body refused (413) | Pass |
| E6-17 | `BackgroundJob:Enabled` and `NoticeMail:Enabled` false in the Development settings | Pass |
| E6-CL | No test row left, the lease freed | Pass |

### Frontend owner click-through (Required; a browser against the API through the gateway)

| Id | Case | Expected | Result |
|---|---|---|---|
| F6-01 | Job Alerts: Add Alert, Edit, Pause, Resume, Delete (after the confirmation); the 10-alert limit | The list follows; the toasts show the API messages; Add Alert disabled at 10 with the reason | Not Run |
| F6-02 | Save As Alert from Find Jobs | The modal opens with the current filters; "Job alert saved." | Not Run |
| F6-03 | A notice "n new jobs match your alert ..." (after a run of the worker, switched on for the test) | Opens Alert Jobs of that alert; the bell count goes down | Not Run |
| F6-04 | Alert Jobs: Found On, Edit Alert, Show In Find Jobs | Find Jobs opens with the alert's filters | Not Run |
| F6-05 | Jobs for You: the Why You See This chips; a seeker without skills or preferences | The chips match the reasons; the notice with Go To My Profile and Go To Job Preferences | Not Run |
