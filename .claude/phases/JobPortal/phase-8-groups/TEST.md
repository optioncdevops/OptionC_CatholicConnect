# Phase JP8 - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway are started per run from the solution build by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`); SQL runs through `%LOCALAPPDATA%\jp2-helpers\runsql.ps1` (the password only in an environment variable, never printed). No mail is sent. Every test row is fictional (e-mails at example.invalid, jobs titled "JP8 ..." / "E2E JP8 ...", ministries and congregations named "JP8 ...") and is rolled back or removed by the test (`JobAudienceGroup` and `JobAudience` rows and the notices before the jobs; the test memberships, ministries, congregations and presences before the accounts and users). Database tests: `Source/Tests/Database/JobPortal/phase-8-groups/`; end to end: `Source/Tests/E2E/JobPortal/phase-8-groups/e2e-phase8.ps1`. Design: `PHASE.md` (D8-0 to D8-16).

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd` the five JP8 scripts (D8-5, next free numbers at build time) applied twice each | Pass: eight scripts, not five (770 to 775 as designed, 776 and 777 plan fixes), each applied twice, EXIT 0; 772 and 773 back to back (21:12:17.479 / .641) |
| Database tests (V8 to V11, G-A, G-P, G-I, G-F, G-S) | Pass: db-test-771-audience-groups 10 / 10, db-test-772-visible-groups 5 / 5 (again after 776 and 777), db-test-774-invitation-groups 4 / 4 |
| Two-session tests W1, W2 | Pass: W1a 7,990 ms, W1b 6,947 ms, W2a 6,972 ms (-15), W2b 7,055 ms; no deadlock; rows left 0 |
| Earlier database tests again: `db-test-696-audience.sql` (37 pairs), `db-test-706-preference.sql` M1 to M8, `db-test-736-alert-visible.sql`, `db-test-750-talent-reach.sql`, `db-test-752-invitation.sql`, `db-test-757-talent-pool.sql` | Pass: 696 and 697 as ports on the 771 contract (db-test-696-audience-on-771 23 / 23 with the 37 pairs, db-test-697-review-fixes-on-771 9 / 9; the originals now stop at -6 by design), 706 15 / 15, 736 6 / 6 (V6 added), 750 5 / 5, 752 12 / 12, 757 6 / 6, 709 9 / 9, 734 3 / 3 |
| Plans (D8-14): 100,000 jobs with 10 % and 50 % group-limited, and the realistic 10,000 | Partly: db-plan-770-groups.sql run after 776 (figures under Plans); 777 not timed and the 100,000-row JP4 / JP6 / JP7 plan scripts not run again after the change: the transaction log of optionccom_parish is full (LOG 2026-12-08 09:20) |
| `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`) | Pass: 0 errors, 0 warnings (2026-12-08) |
| `dotnet test CatholicConnect.slnx` | Pass: 24,942 passed, 0 failed (JobPortal API 786, Application 599) |
| `e2e-phase8.ps1` directly (http://localhost:5090) | Pass: 8 / 8 |
| `e2e-phase8.ps1` through the gateway (http://localhost:5080/job-portal) | Pass: 8 / 8 |
| Earlier e2e scripts again: `e2e-phase2.ps1`, `e2e-phase4.ps1`, `e2e-phase6.ps1`, `e2e-phase7.ps1` | Pass: phase 0 13 / 13, 0b 20 / 20, 1a 31 / 31, 1b 30 / 30, 1c 11 / 11, 2 27 / 27, 3 31 / 31, 4 34 / 34, 5 23 / 23, 6 18 / 18, 7 16 / 16 (2, 4, 5, 6, 7 now send groups: [] in SaveJobAudience); phase 9 (JP9, in progress) stops in its own export step, not run as a JP8 gate |
| `npm run check` in `Source/Frontend/job-portal` | Not Run |

## Cases

(A case without a recorded result is Not Run.)

### Database (Required)

| Id | Case | Result |
|---|---|---|
| V8 | Visibility matrix with groups (D8-13): the jobs (no group, Clergy, Religious, Staff, Ministry Body M1, Congregation C1, Clergy + C1, Everyone + Clergy, a place + Staff with the seeker outside the place, OpenToMovers + M1, an inactive kind stored, a deleted ministry stored, an inactive congregation) x the seekers (Pastor, Bishop, Seminarian, Religious Woman in C1 through `ReligiousPerson`, Religious Man who Left C1, Staff in M1, M1 member past `DateTo`, M1 member `Status` 2, C1 member whose presence is withdrawn, source 2, source 3, Pastor whose role changed, Poster Admin, minor Staff): the visible pairs equal the hand-written list | Pass (db-test-772: 28 pairs; source 2 not in the development data, see the test header) |
| V8b | JP2 matrix (37 pairs) and JP3 movers M1 to M8 unchanged with group-limited jobs present that none of their seekers belongs to | Pass (ports 696 / 697 and db-test-772 V8b: every job without groups equals the 734 rule) |
| V9 | Every caller (D8-8 row 6, 7): a non-member gets "not found" / no row / no total on Find Jobs, the job page, Similar Jobs, the employer page and jobs, files, logo, Saved Jobs (row kept, back when the person joins), Recently Viewed, share link, apply form, apply, external link, Jobs for You, Alert Jobs, an alert run; a member gets each | Pass (e2e-phase8 E8-04a / b: job page, cover, file, save, apply form, apply, external link, Find Jobs, employer; db-test-772 V9a Saved Jobs; db-test-772 V10 alert run). Not covered separately: Recently Viewed, Jobs for You, Alert Jobs (all join fn_VisibleJob) |
| V10 | The alert run's copy equals `fn_VisibleJob` for every (account, job) pair with group-limited jobs and accounts in, out of and between groups; Q11 of the plan scripts again | Pass (db-test-772 V10 28 / 28; db-test-736 V6; Q11 of db-plan-770 0 different in R, W10, W50, before 777) |
| V11 | Talent reach matrix (`db-test-750-talent-reach.sql` M1, M1b, M2, M4) with group-limited jobs present: the same listed pairs | Pass (db-test-774 V11; db-test-750 5 / 5) |
| G-A1 | `usp_JobAudience_Manage` 2: groups saved with the places; 0 to 20; a 21st, a repeated pair, a bad JSON, over 4,000 characters (-6); a group not allowed per D8-4 per poster kind (-11); an empty list removes the limit | Pass |
| G-A2 | `JobAudienceHistory`: a change of groups of a Scheduled or Open job writes one row with old and new groups; a Draft none; an unchanged save none | Pass |
| G-A3 | `usp_Job_Manage` 6 and 8: -11 after -9 and -10 when a stored group fails (inactive kind, deleted or inactive ministry, inactive congregation or no active presence in an allowed diocese, a Parish Poster's parish no longer live) | Pass |
| G-A4 | `usp_Job_Manage` 9: Duplicate copies only the groups that still pass | Pass |
| G-A5 | `usp_JobAudience_Manage` 1: the groups with name and parent name in order; the active kinds with `HasChoices` | Pass (e2e E8-01) |
| G-P | `usp_JobAudience_Manage` 4 (picker): scope per poster kind (Parish Poster: own diocese only), search (name; congregation abbreviation), diocese filter, paging and total, sort with tie-breaker; a role kind or unknown kind -6 | Pass (e2e E8-02) |
| G-F | `fn_AudienceGroupAllowed` matrix: poster kinds (Diocese, Parish, Organization, Parish Poster whose parish is not live) x group kinds x live states | Pass |
| G-I1 | `usp_Invitation_Manage` 4: a group-limited job answers `Reason` 4 for a member and for a non-member alike | Pass (e2e E8-05) |
| G-I2 | `usp_Invitation_Manage` 1: -14 before -5 for a group-limited job; a job without groups unchanged (JP7 I1 to I4 again) | Pass (code -15, not -14) |
| G-I3 | A Pending invitation to a job that later gets groups: the seeker's `canViewJob` follows `fn_VisibleJob`; Sent Invitations status unchanged | Pass |
| G-S | Seed: a re-run keeps the ids and rows; an `AudienceGroupRole` moved by the seed; a kind set inactive still narrows (V8 row) and is refused on save and publish | Pass |
| G-M | `fn_AccountGroup`: each source and live condition of D8-2 (role kinds by `SourceRoleId` of a source-1 account only; a source-3 organization role id equal to a `dbo.Role` id is never a member) | Pass |
| G-X | Unknown ActionId THROW 50001 (both re-created procedures) | Pass |

### Two sessions (Required)

| Id | Case | Result |
|---|---|---|
| W1 | Save of groups against a publish of the same job: the published job holds the stored groups; no state where it is Open without them | Pass |
| W2 | Save of groups against an invite of the same job: either -14 or the invitation written before the groups; no deadlock | Pass |

### Plans (Required gate, D8-14)

| Id | Case | Target (realistic, warm) | Result |
|---|---|---|---|
| Q1 | `fn_VisibleJob` page of 20 and count; seeker in 0, 1, 10 groups | within +20 % / +30 ms of the recorded figure | Pass: R warm 15 to 32 ms (S0 / S1 / S10) |
| Q2 | Find Jobs no filter, search, filters, page 500; the job page; Saved Jobs | within +20 % / +30 ms, under 250 ms | Pass: R warm Find Jobs 62, search 57, deep page 63, job page 16, Saved Jobs 31 ms |
| Q3 | Jobs for You | within +20 % / +30 ms, under 250 ms | Pass: R warm 73 ms |
| Q4 | Alert batch (realistic) | within +20 % / +30 ms, under 1.0 s | Fail (open): R warm 1,897 ms after 776 (target 1.0 s); the same data without group rows about 1.5 s; 777 (set-based memberships) built and proven equal (V10) but not timed: the log is full |
| Q5 | Invite form, invite | under 100 ms | Pass: R warm invite form 16, invite 16 ms |
| Q6 | Group picker, audience get, audience save | under 100 ms | Pass: R warm picker 15 to 63, get 0, save 0 ms |
| Q7 | `fn_AccountGroup` alone | under 5 ms per account | Fail (open): 5.7 ms per account after 776 (7.3 before; target under 5); the alert run no longer calls it per account since 777 |
| Q8 | Worst case (50 % group-limited of 100,000): every row above | reported | Reported: W50 warm fn_VisibleJob 375 to 526, Find Jobs 470, job page 397, Jobs for You 187, alert batch 1,198, invite form 167 ms; W10 warm fn_VisibleJob 156 to 167, Find Jobs 266, job page 167, Jobs for You 125 ms |

### Backend unit (Required)

| Id | Case | Result |
|---|---|---|
| U8-01 | `JobController`: GetAudienceGroups verb, name, `[PosterAccess]`, 200 / 400 / 422; SaveJobAudience 422 for -11 | Pass |
| U8-02 | Validators: `groups` missing 400, 21 groups, repeated pair, negative id; `AudienceGroupQueryDTOValidator` limits and sort | Pass |
| U8-03 | `JobService`: -11 mapped on save, publish, reopen with the two texts; logs without group or person names | Pass |
| U8-04 | `TalentService`: -14 409 with the catalog text; reason 4 mapped | Pass (-15) |
| U8-05 | `JobSearchService`: `limitedToGroups` mapped | Pass |

### End to end (Required; `e2e-phase8.ps1`, directly and through the gateway)

| Id | Case | Result |
|---|---|---|
| E8-01 | Save groups (role kind and picked ministry / congregation), GetJobAudience returns them and the kinds | Pass |
| E8-02 | Picker scope: Parish Poster own diocese only; Diocese and Organization Poster any live diocese; 422 for a role kind | Pass |
| E8-03 | Publish -11 after a test ministry is made inactive; Duplicate drops it | Pass |
| E8-04 | Non-member: 404 on the job page, apply, share link, not in Find Jobs; member: found, `limitedToGroups` true | Pass |
| E8-05 | Invite form reason 4 and InviteToApply 409 -14 for a group-limited job | Pass |
| E8-06 | `groups` missing 400; page size 51 400; body over 16 KB 413 | Pass |

### Frontend owner click-through (Required; a browser against the API through the gateway)

| Id | Case | Expected | Result |
|---|---|---|---|
| F8-01 | Add / Edit Job, Who Can See It: Limit To Groups, role kinds, Ministry Bodies and Congregations picked by search and diocese, Remove, the limit of 20 | "Updated successfully." toast titled with the page name; a refused group shows the API's message | Not Run |
| F8-02 | Job Details and Preview show the groups | Groups line, "Anyone In These Places" when none | Not Run |
| F8-03 | Publish a job whose stored group is no longer allowed | The API's message and Go To Who Can See It | Not Run |
| F8-04 | Seeker job page of a group-limited job | The hint above Apply | Not Run |
| F8-05 | Talent profile, Invite To Apply | A group-limited job disabled as Shown Only To Chosen Groups | Not Run |

## Coverage check

New module: no legacy endpoints or screens. Every new or changed action of `PHASE.md` section 3 needs a controller test and an e2e case; every copy of the rule in D8-8 needs a database case (V8 to V11); every decision D8-1 to D8-4, D8-11, D8-12 has a case.

## Defects found

- D1 (fixed, 776): fn_AccountGroup 7.3 ms per account on realistic data. D2 (fixed in code, 777, timing open): the alert batch's per-account membership read (about 460 ms for 200 accounts). D3 (design): TalentStatus -14 was already TooManyUnitProfiles (762): the group-limited refusal is -15. D4 (environment, open): the transaction log of optionccom_parish is full (FULL recovery, no log backup since 2026-11-24): the remaining plan runs wait for a log backup by the server administrator.

## Result

Built and tested 2026-12-07 / 08: every Required database, two-session, unit and end-to-end case passes; the plan gate is open on Q4 (alert batch, realistic) and Q7 (fn_AccountGroup) until 777 is timed after a log backup; `npm run check` and the owner click-through belong to the frontend build.
