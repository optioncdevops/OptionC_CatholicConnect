# Phase JP7 - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway are started per run from the solution build by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`); SQL runs through `%LOCALAPPDATA%\jp2-helpers\runsql.ps1` (the password only in an environment variable, never printed). No mail is sent. Every test row is fictional (e-mails at example.invalid, jobs titled "JP7 ..." / "E2E JP7 ...") and is rolled back or removed by the test (kind-10 notices, `TalentView`, `InvitationBlock` and `Invitation` rows before the accounts and jobs). Database tests: `Source/Tests/Database/JobPortal/phase-7-talent-search/`; end to end: `Source/Tests/E2E/JobPortal/phase-7-talent-search/e2e-phase7.ps1`.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd` `750_JobPortal_Talent_Tables.sql` (3 tables, `IX_Preference_OpenToWork`, `CK_Notice_Kind` 1 to 10, `fn_TalentAccount`, `fn_TalentReach`) applied twice, 2026-12-07 | Pass (0 errors both runs) |
| `sqlcmd` `751_JobPortal_TalentSearch_Manage.sql`, `752_JobPortal_Invitation_Manage.sql` and the plan fixes `753` (fn_TalentReach candidates first), `754` (page-only place names, VerifiedCount from ProfileBadge.IsShown, three reach statements), `755` (types as one set), `756` (one statement with COUNT(1) OVER ()); the speed pass `757` (TalentPool, triggers, fn_TalentPoolReach), `758` (search from the pool); the security fixes `759` (live count, 1,000-row guard, cap first), `760` (stale invitations Closed), `761` (kind-10 notices out of the digest); the review fixes `762` (TalentView unit columns, CK, IX_TalentView_Unit_LastViewedAt, the per-unit cap), `763` (the note refuses format characters), `764` (the digest drops kind-10 notices of a person not listed, JP6 procedure), `765` (FK_InvitationBlock_Account), `766` (the digest's recipients pass the live birth-date rule, JP6 procedure) applied twice each | Pass (0 errors) |
| Database tests `db-test-750-talent-reach.sql`, `db-test-751-talent-search.sql`, `db-test-752-invitation.sql`, `db-test-757-talent-pool.sql` (after 765) | Pass: 5 / 5 (M4 added), 7 / 7 (S2b, S3c added), 12 / 12, 6 / 6 (rolled back) |
| Database tests of the review fixes `db-test-762-unit-cap.sql`, `db-test-763-note-format.sql`, `db-test-764-digest-talent.sql` (2026-12-07) | Pass: 5 / 5 (U1 to U5), 3 / 3 (F1 to F3), 2 / 2 and G2 read (rolled back) |
| JP6 database tests again after 764 and again after 766 (`phase-6-alerts`: 727, 728, 729-alert-run, 729-poison, 730, 734, 736, 737) and JP6 two sessions W1 to W4 | Pass: 7 / 7, 13 / 13, 16 / 16, 5 / 5, 4 / 4, 3 / 3, 5 / 5, 4 / 4; W1 77 ms, W2 9,964 ms -12, W3 10,046 ms, W4 6,198 ms 2 sent; after 766 the same counts, W1 93 ms, W2 9,963 ms, W3 10,040 ms, W4 6,077 ms; rows left 0; e2e-phase6 18 / 18 |
| Two-session tests (run again after 757 to 761: 8 / 8 Pass, waits 6,949 to 7,079 ms) `db-test-752-race-setup.sql`, `db-test-752-race1-session-a/-b.sql`, `db-test-752-race2-session-a/-b.sql`, `db-test-752-race-cleanup.sql` | Pass: 8 / 8 (W1 6,901 ms -7; W2 6,982 ms -9; W3a 7,113 ms -1; W3b 6,998 ms 1; W4a 7,065 ms -1; W4b 6,999 ms 1; W5 6,950 ms -8; W6 10,301 ms -10); rows left 0. Again after 762 to 765: 8 / 8 (W1 9,984 ms -7, W2 7,042, W3a 7,029, W3b 7,025, W4a 6,874, W4b 6,963, W5 6,975, W6 6,866 -10) |
| Two-session test W7 (script 762) `db-test-762-race-setup.sql`, `db-test-762-race-session-a/-b.sql`, `db-test-762-race-cleanup.sql` | Pass: the second poster of one unit at a unit cap of 1 waited 6,944 ms on the unit's lock and answered -14; openings of the unit 1; rows left 0 |
| Plans `db-plan-751-talent-search.sql` and `db-plan-752-invitation.sql` (D7-15; W = 100,000, R = the realistic 10,000 the owner expects) | **Accepted by the owner** (2026-12-07, LOG 22:30 "Accept figures"): invitations Pass on R; the search misses 200 ms on R for the filtered searches of a Diocese or Organization Poster (figures in Q1 to Q8 below) |
| `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`) | Pass: 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx` | Pass: 24,797 passed, 0 failed (21 assemblies; JobPortal API 709, Application 531), after 765 |
| `e2e-phase7.ps1` directly (http://localhost:5090) | Pass: 16 / 16 (after 765; E7-04c also sends a note with U+202E: 400) |
| `e2e-phase7.ps1` through the gateway (http://localhost:5080/job-portal) | Pass: 16 / 16 (after 765) |
| Earlier e2e scripts again | Pass: `e2e-phase5.ps1` 23 / 23, `e2e-phase6.ps1` 18 / 18 (after 765; phases 0 to 4 not re-run) |
| `npm run check` in `Source/Frontend/job-portal` | Pass (2026-12-07, after the review fixes; no frontend change was needed for the 422 / 429 answers) |

## Cases

(A case without a recorded result is Not Run.)

### Database (Required)

| Id | Case | Result |
|---|---|---|
| M1 | Reach matrix (D7-16): Diocese, Parish, Organization Poster and a Parish Poster whose parish is not live x same parish, same deanery, same diocese, another diocese, a Place I Would Work inside / outside, no place, minor, stale-adult minor, source 2 without birth date, Open to Work off, not current, Poster account, blocking the unit: listed pairs equal the hand-written list | Pass (`db-test-750-talent-reach.sql`: the listed pairs equal the hand-written list; place filters M1b) |
| M2 | Every hidden pair of M1: profile, invite form and invite answer -1 with the same result | Pass (39 hidden pairs: -1, -1, -1; nothing written) |
| S1 | `usp_TalentSearch_Manage`: a Job Seeker or an unknown account -2; 1 the filters (`AnyPlace`, own places of a Parish Poster) | Pass (-2 on 1, 2, 3; the filters' rows: e2e E7-02a) |
| S2 | 2 search: each filter (keywords on name and headline, place kinds 1 to 3, skills, types), a place the poster may not choose -3, each sort with the tie-breaker, paging and total, `Reach` 1 / 2, `invitedCount` | Pass for the 13 refusals (-3); rows, filters, sorts, Reach and invitedCount: e2e E7-02b / E7-02c |
| S3 | 3 profile: no `Email` key, only shown badges, preferences, the unit's invitations; `TalentView` written; the 200-a-day cap (-10) with a low parameter; re-opening is free; the bounded clean-up of rows older than 180 days | Pass (TalentView, cap -10 at 1, re-opening free, window, clean-up 50 of 60); no `email`: e2e E7-03a |
| S4 | Unknown ActionId THROW 50001 | Pass (THROW 50001) |
| U1 to U5 | Per-unit profile cap (762, owner decision 2026-12-07): the opening records the unit; two posters share a unit cap (set to 2): a third person -14 for both with nothing written, the cap before the reach (an out-of-reach and an unknown id -14), a person the unit opened is free for the other poster; another unit is not counted; at both caps the account cap answers first (-10); openings older than 24 hours do not count | Pass (`db-test-762-unit-cap.sql` 5 / 5) |
| W7 | Two sessions: two posters of one unit at a unit cap of 1 cannot pass it together | Pass (6,944 ms, -14, one opening) |
| I1 | `usp_Invitation_Manage` 1 invite: success (one kind-10 notice, `UnitName` copied); profile -1, job -1 (other unit, deleted, Closed), -5 not visible, -6 applied (application, "I applied"), -7 invited (also after Not Interested and Withdrawn), -3 note with a control character | Pass (id, UnitName, note trimmed, one kind-10 notice; -4 job of another unit / deleted / closed / unknown, -5, -6 application and "I applied", -7, -3 control character and 501 characters, -2). Note: the job refusal is -4 ("Job not found."), not -1, so the two 404 texts can be told apart |
| I2 | Limits with low parameters: per poster, per unit (-9), per person per unit (-11), per person received (-12) | Pass (-9 poster, -9 unit, -11, -12, then allowed) |
| I3 | 2 Not Interested: another person's -1; answered or withdrawn -8; notice read; with block: the unit no longer finds, opens or invites the person | Pass (other person -1, Poster -2, block stored, again -8; the unit's profile, form and invite -1; another unit still reaches; without the block the job cannot be invited again -7) |
| I4 | 3 withdraw: another unit's -1; not Pending -8; the unread kind-10 notice deleted, a read one kept; not listed for the seeker | Pass (other unit -1, a colleague withdraws, again -8, the seeker -1, unread notice deleted, read kept, invite again -7, answered -8; applied -8) |
| I5 | 4 invite form: reasons 0 to 3, title search, paging; a hidden person -1 | Pass through e2e E7-04a / E7-04b (reasons 0, 3, then 1; title search; hidden -1 in M2) |
| I6 | 5 Sent Invitations: shown statuses (Applied, Closed), filters, search, sorts | Pass through e2e E7-08 (Applied, Not Interested, Withdrawn, Closed; status, job and name filters; sort) |
| I7 | 6 My Invitations: Pending only / all, `canViewJob`, `canAnswer`, withdrawn hidden, kind-10 notices marked read | Pass (notices read, Poster -2); rows through e2e E7-05 / E7-07 / E7-09 |
| I8 | 7 Blocked Employers, 8 unblock (no row -1) | Pass (unblock 1, again -1, Poster -2) |
| I9 | Unknown ActionId THROW 50001 | Pass (THROW 50001) |
| F1 to F3 | Note format characters (763): each of the 42 BMP format characters (category Cf, the .NET 10 set) but U+200D refused -3; U+200D in an emoji sequence, an emoji, accented letters, tab, CR LF pass the note check; control characters still -3 | Pass (`db-test-763-note-format.sql` 3 / 3) |
| G1 to G3 | Digest (764, 766): the claimed kind-10 notices of a person not in fn_TalentAccount (Open to Work off) are stamped and not mailed, the other kinds are; a current source-1 and source-2 account under 18 by the parish record (stored adult) gets no mail of any kind (766); every claimed notice is stamped and stays in-app; a listed person's kind 10 is mailed | Pass (`db-test-764-digest-talent.sql` 2 / 2, G2 read after 766: recipients Lee kind 10 and Oli kind 4 only; Mel and Nia none) |
| I10 | Cascade: deleting a test person removes invitations, blocks and views; the poster-side clean-up order works | Pass (the person's invitations, blocks and views cascade; the poster-side order removes every row) |
| W1 to W6 | Two sessions (D7-16): duplicate invite, per-poster limit, Open to Work off, block, withdraw against decline, profile cap | Pass (8 / 8, both orders of W3 and W4; again after 757 to 761 with the pool triggers) |
| Q1 to Q8 | Plans at 100,000 rows (D7-15): search worst case and filtered, Parish Poster, profile, invite form, invite, Sent Invitations, My Invitations, notices with kind 10; targets 500 / 200 / 100 ms warm | **Accepted by the owner (2026-12-07, "Accept figures"; the filtered searches miss 200 ms on the realistic data), after the speed pass and the security fixes (757 to 761); not re-measured after 762 (the profile adds one seek of IX_TalentView_Unit_LastViewedAt under the unit's lock).** Realistic search with its own compile (warm ms): no filter 417 to 474, keywords 339 to 397, types 474 to 490 (target 500: **met**); place filters of an Organization Poster 204 to 235, 5 skills 261 to 271, 1 skill + keywords 120 to 213, Parish Poster 110 to 230 (target 200: **missed by up to 35 %**); profile 15 to 26. When the realistic block runs after the worst case in the same file (the procedure's plans compiled for 100,000 rows are reused) the realistic search takes 0.8 to 1.3 s. Worst case: no filter 1.1 to 1.9 s, filters 0.4 to 0.9 s. Invitations after 760: realistic 0 to 32 (met); worst case Sent Invitations by name 2.1 to 2.4 s and by status 1.8 to 2.0 s (one unit with 100,000 invitations; report only). Earlier figures, before the speed pass: Warm ms (runs 2 and 3; the development server is shared and the same statement varies by up to 50 %). R = 10,000 Open to Work adults (+ 2,000 minors, 2,000 Open to Work off), W = 100,000 (+ 20,000, 20,000). Search (751 to 756): R no filter, Diocese / Organization Poster 448 to 800 (target 500: **miss**), keywords only 656 to 719 / types only 448 to 463, place filters of an Organization Poster 204 to 328 (target 200: **miss**), 5 skills 340 to 354 (**miss**), 1 skill + keywords 218 to 230 (**miss**); Parish Poster 120 to 230; profile 16 to 31; filters 0. W no filter 1.5 to 2.4 s, 5 skills 1.0 s, place filters 156 to 219, Parish Poster 93 to 338, profile 0 to 16 (with 100,000 views of the poster). Invitations (752): R every action 0 to 32 (Pass); W Sent Invitations newest / oldest / one job / name search 31 to 94, by name 1.4 to 2.2 s and by status 1.1 to 1.9 s (worst case, all 100,000 of one unit), invite form 0 to 16, invite 0 to 16, My Invitations 15 to 32, notices with kind 10 0 to 16. Before the fixes: 751 R no filter 0.9 to 1.5 s, 5 skills 9.6 s, a diocese filter 16 to 18 s. |

### Backend unit (Required)

| Id | Case | Result |
|---|---|---|
| U7-01 | `TalentControllerTests`: `[Authorize]` + `[PosterAccess]`, verbs and action names, `TalentPolicy` on the four actions, the 16 KB limit, 200 / 201 / 404 / 409 / 422 / 429 | Pass (`TalentControllerTests`) |
| U7-02 | `InvitationControllerTests`: `[Authorize]` + `[SeekerAccess]`, verbs and names | Pass (`InvitationControllerTests`) |
| U7-03 | Validators: every limit of D7-17 | Pass (`TalentValidatorsTests`, `InvitationValidatorsTests`; the note's format characters: six samples and every BMP Cf character but U+200D refused, a U+200D emoji sequence passes) |
| U7-04 | `TalentServiceTests` / `InvitationServiceTests`: every `TalentStatus` mapped; exceptions logged without names, search text or notes | Pass (`TalentServiceTests`, `InvitationServiceTests`: every code, -14 429 on the profile and 500 elsewhere, logs without the search text or the note) |
| U7-05 | `NoticeServiceTests`: kind 10 sentence | Pass (`NoticeServiceTests` kind 10) |
| U7-06 | `PublicRateLimit`: the talent policy partitions by account and reads `RateLimit:TalentPermitLimit` | Pass (`TalentRateLimitTests`) |

### End to end (Required; `e2e-phase7.ps1`, directly and through the gateway)

| Id | Case | Result |
|---|---|---|
| E7-01 | Anonymous 401; a seeker 403 on Talent, a poster 403 on Invitation | Pass (direct and gateway) |
| E7-02 | Search: only people in reach; each filter; no minor, no Open to Work off | Pass (E7-02a to E7-02c) |
| E7-03 | Profile: contract names, no `email` anywhere in the body; hidden people 404 "Profile not found." | Pass (E7-03a, E7-03b) |
| E7-04 | Invite 201 "Invitation sent."; second 409; hidden job 409; limits; 413; page size 51 400 | Pass (E7-04a to E7-04c; the limits per poster, unit and person received are proven in I2, the e2e proves 3 per person per unit) |
| E7-05 | Notice kind 10 with its sentence; My Invitations marks it read | Pass |
| E7-06 | Not Interested with block: the unit's search no longer lists the person, profile 404; Unblock restores | Pass |
| E7-07 | Withdraw: the person's list no longer shows it; the unread notice gone | Pass (and E7-08, E7-09: Sent Invitations and the profile's invitations with the shown statuses) |
| E7-10 | A person no longer listed: the Pending invitation Closed with no answer, the notice out of the digest; page 51 of 20 refused 422 | Pass (direct and gateway) |
| E7-CL | No test row left | Pass (0 rows left) |

### Frontend owner click-through (Required; a browser against the API through the gateway)

| Id | Case | Expected | Result |
|---|---|---|---|
| F7-01 | Talent Search: filters, sorts, Lives Here / Would Work Here | Only people in reach; the toasts show the API messages | Not Run |
| F7-02 | Talent profile and Invite To Apply | No e-mail or résumé shown; jobs that cannot be chosen disabled with the reason; "Invitation sent." | Not Run |
| F7-03 | Sent Invitations: filters, Withdraw | Status follows; "Invitation withdrawn." | Not Run |
| F7-04 | My Invitations: the notice opens it; View Job, Apply, Not Interested with the block; Blocked Employers, Unblock | The toasts show the API messages | Not Run |
| F7-05 | Job Preferences: the Open To Work hint | The new text | Not Run |

## Coverage check

New module: no legacy endpoints or screens. Every endpoint of `PHASE.md` section 3 has a controller test and an e2e case; every decision D7-2, D7-3, D7-6 to D7-13 has a database case.

## Defects found

- D7-1 (fixed in the build, 753 to 756): the first fn_TalentReach and search missed the plan targets by up to 90 times (see LOG.md); four plan-fix scripts brought the realistic search to the figures of Q1 to Q8; the remaining misses are open (Result).
- Security review of the speed pass (fixed in 759 to 761 and the C#): the total of 758 came from the pool's stored flags (High; now every counted or shown person passes the live fn_TalentAccount); no maximum offset (now 1,000 rows, 422); a Pending invitation of a person no longer listed showed Pending (now Closed, no answer) and its notice could be mailed (now stamped out of the digest; a parish birth date corrected to under 18 is caught at the next sign-in, an open item for the digest of JP6); -12 told a unit about other units' invitations (now the same 429 text as -9); the profile answered 404 before the cap (now the cap first). The note's format characters (Cf) and a per-unit profile cap went to a later fix: done in 762 / 763 and the C# (below).
- Review fixes 2026-12-07 (762 to 765 and the C#): the per-unit cap of 500 different people a day (owner decision; -14 429, race-safe under the unit's lock, W7); the note refuses format characters but U+200D (validator and procedure); the JP6 digest no longer mails a kind-10 notice to a person not listed now (a parish birth date corrected to under 18 before the next sign-in: the gap 761 left open); `TalentPersonBaseResult`; `InvitationDTO` in its own file and the Talent query DTOs named `TalentInviteJobQueryDTO` / `TalentSentInvitationQueryDTO`; `FK_InvitationBlock_Account`.
- Design change D7-1 / D7-4 (speed pass): TalentPool (757) holds the stored flags of every account in step through triggers; the search reads candidates, reach, sort and count from it, joined to the live rule; the profile, the invite form and the invite stay on fn_TalentReach alone.
- Decisions taken in the build (reported, not defects): the job refusal of the invite is its own code -4 "Job not found." (TalentStatus.JobNotFound; the design listed -1 for both); the shown status puts Withdrawn first (a withdrawn invitation stays Withdrawn even if the person applies on their own later), then Applied, Not Interested, Pending, Closed; Not Interested and Withdraw are refused (-8) once the person applied; VerifiedCount of the search row counts the badges the person chose to show (ProfileBadge.IsShown, each checked when it was saved) instead of a live fn_AccountBadge per row, the profile still shows the live badges only.

## Result

Database and backend built 2026-12-07 (scripts 750 to 765): every database, two-session, unit and end-to-end case Passes; the plan gate (D7-15) is met on the realistic data for the unfiltered search, keywords, types, the profile and every invitation action, and **not met for the filtered searches** (a place, a skill: about 200 to 270 ms against 200). The owner accepted the figures (2026-12-07). Review fixes 762 to 765 Pass (U1 to U5, W7, F1 to F3, G1 to G3, W1 to W6 again, the JP6 tests again). Frontend and the owner click-through are separate.
