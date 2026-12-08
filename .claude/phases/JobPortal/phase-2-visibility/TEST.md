# Phase JP2 - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The dev stack was stopped before this work (LOG 14:30); the JobPortal API and the gateway were started per run from the solution build (`dotnet run --no-build`) by a helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`): the API on `http://localhost:5090` (http profile) for the direct runs, and the API (https profile) with the gateway on `http://localhost:5080` for the gateway runs. Connection strings given to the API and the scripts as environment variables, never written to a file. Test data: fictional accounts at `example.invalid`, jobs titled "E2E JP2", removed by the script; the database checks run inside a transaction that is rolled back.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd -C -I -b -i Source/Database/2.Script/696_JobPortal_JobAudience.sql` (twice; changed for the empty list, then twice again) | exit 0 four times (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-2-visibility/db-test-696-audience.sql` | 23 PASS, 0 FAIL (V1 to V22 with V9b; V18 to V20 counted as three), rolled back (2026-12-04) |
| plan check in `db-test-696-audience.sql`: `fn_VisibleJob` on 3,000 rolled-back jobs (3,017 live, 1,012 visible to the seeker); a first, smaller check: the 100,000-row check below replaces it | Index Seek on `IX_JobAudience_Place` (4 seeks, 13 logical reads), hash right semi join, `Job` through `IX_Job_Owner`; 172 to 297 ms (2026-12-04) |
| plan check: picker (`usp_JobAudience_Manage` 3) over every main parish, page 37; search "Sacred" | 125 ms, `Parish` 230 logical reads; 78 ms (2026-12-04) |
| `dotnet build Source/Backend/CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors (2026-12-04) |
| `dotnet test Source/Backend/CatholicConnect.slnx --no-build` | every project passed, 0 failed; JobPortal API 316, JobPortal Application 167 at this point, before the review fixes (177 after them, rows below) (2026-12-04) |
| `Source/Tests/E2E/JobPortal/phase-2-visibility/e2e-phase2.ps1 -BaseUrl http://localhost:5090` | 26 / 26 passed (third run; the first two found faults in the script and one in the DTO, see LOG 14:40) |
| `e2e-phase2.ps1 -BaseUrl http://localhost:5080/job-portal` (through the gateway) | 26 / 26 passed |
| `e2e-phase1b.ps1`, `e2e-phase1a.ps1`, `e2e-phase0.ps1` against `http://localhost:5090` (regression) | 30 / 30, 31 / 31, 13 / 13 passed. The 1b and 1a clean-ups now delete `JobAudienceHistory` and `JobAudience` rows before the jobs (the new foreign keys have no cascade) |
| **Security and standards review fixes (2026-12-04):** `sqlcmd -C -I -b -i Source/Database/2.Script/697_JobPortal_JobAudience_ReviewFixes.sql` (twice) | exit 0 twice |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-2-visibility/db-test-697-review-fixes.sql` | 9 PASS, 0 FAIL (W1 to W9), rolled back |
| re-runs after 697: `db-test-696-audience.sql`, `db-test-691-job.sql`, `db-test-692-review-fixes.sql`, `db-test-694-forms.sql`, `db-test-695-review-fixes.sql` | 23 / 23, 26 / 26, 7 / 7, 18 / 18, 7 / 7 PASS |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx --no-build` | 21 projects passed, 0 failed; JobPortal API 316, JobPortal Application 177 |
| final full run after 697 (measured by the coordinator): `dotnet test CatholicConnect.slnx` | 21 projects, 24,027 passed, 0 failed |
| `npm run check` in `Source/Frontend/job-portal` after the review fixes (measured by the coordinator) | exit 0, zero warnings |
| **100,000-row check** (not waived for JP2; it replaces the 3,000-job check above; 696's header still says "waived", the script is applied and not edited): `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-2-visibility/db-plan-697-visibility.sql` | 100,000 rolled-back jobs (states mixed: 60 % Open, Scheduled, Closed, Draft, closing date passed), 113,714 audience rows over the real dioceses, vicariates and 5,000 main parishes (Everyone, the seeker's diocese, vicariate and parish, other places; every 7th job a second parish); 2,400 Open jobs visible to the test seeker, as expected. Warm runs, reads per table: |
| T1 seeker with a parish, page 1 of 20 by `PublishAt` DESC (fn_VisibleJob joined to Job, the JP4 shape) | 41 ms (156 ms cold); `JobAudience` 16 reads (Index Seek on `IX_JobAudience_Place`, 4 executions, 4,000 rows), `Job` 19,618 reads (Clustered Index Seek on `PK_Job` per audience row, no scan), `Account` 2, `UserDetails` 3; TopN Sort of 2,400 rows |
| T2 the same, page 100 | 63 ms; same reads |
| T3 COUNT for the seeker with a parish | 31 ms; 2,400; `JobAudience` 16, `Job` 12,259 |
| T4 seeker with no place (organization user), page 1 | 16 ms; `JobAudience` 3 (one seek: Everyone), `Job` 4,917 |
| T5 COUNT for the seeker with no place | 15 ms; 600; `JobAudience` 3, `Job` 3,071 |
| T6 / T7 picker of a Diocese Poster, dioceses / vicariates, page 1 | 0 ms (`Diocese` 2 + 4) / 32 ms (`Diocese` 60 + 15, `Vicariate` 3 + 3) |
| T8 / T9 picker, parishes page 1 / page 400, no search | 73 ms (`Parish` 67 + 230, `Diocese` 120 + 4) / 78 ms (`Parish` 290 + 230, `Diocese` 64 + 4) |
| T10 / T11 picker, parishes searched "St" / dioceses searched "Diocese of B" | 47 ms (`Parish` 66 + 126) / 15 ms (`Diocese` 2 + 3) |
| verdict | every plan seeks; no `JobPortal` table is scanned; the slowest warm call is 78 ms, the slowest cold call 156 ms (limit about 500 ms), so no index is added and there is no script 698. Note for JP4: the page reads one `Job` row per audience match (about 8 reads per visible job); fine at this volume, to be measured again with the JP4 filters |
| `e2e-phase2.ps1` (with E2-26), `e2e-phase1b.ps1`, `e2e-phase1a.ps1`, `e2e-phase0.ps1` directly (`http://localhost:5090`) and through the gateway (`http://localhost:5080/job-portal`) | 27 / 27, 30 / 30, 31 / 31, 13 / 13 on both |

## Cases

### Database (`db-test-696-audience.sql`)

Fixture (rolled back): Diocese Poster PD, Parish Posters PP (parish P1) and PP4 (parish P4), Organization Poster PO; seekers S1 to S6 (S5 has no place, S6 is inactive).

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| V1 | Yes | default audience of a new job | diocese job (1, D1), parish job (3, P1), organization job none | Pass |
| V2 | Yes | publish without an audience, save Everyone, publish | -9, 1, 1 | Pass |
| V3 | Yes | close, reopen without an audience, reopen with one | 1, -9, 1 | Pass |
| V4 | Yes | a Draft without an audience and a passed closing date | -5 (the closing date first) | Pass |
| V5 | Yes | get the audience (ActionId 1), and by another unit | the job and the parish with "vicariate, diocese"; no rows for another unit | Pass |
| V6 | Yes | Parish Poster: ids 0, then its own diocese, vicariate and parish | -6; 1, OpenToMovers stored, a Draft not logged | Pass |
| V7 | Yes | Parish Poster: another parish, vicariate or diocese, own plus another parish | -6 each, set and flag unchanged | Pass |
| V8 | Yes | 20 invalid sets: NULL, not JSON, an object, scalars, kind 4, Everyone with an id, id 0 or negative, kind "abc", id "x", no id, Everyone mixed, a duplicate, an unknown diocese, vicariate or parish, an id over int, a deleted diocese, 51 places, over 10,000 characters | -6 each, set and flag unchanged | Pass |
| V9 | Yes | another unit, a Job Seeker, an unknown job | -1, -2, -1 | Pass |
| V9b | Yes | an empty set; publish; Everyone with OpenToMovers 1 | 1 with no place left; -9; 1, the flag kept | Pass |
| V10 | Yes | visibility matrix: 21 jobs (poster kinds x Everyone / place rows x states) x 6 seekers | exactly the 37 expected (seeker, job) pairs (S1 12, S2 9, S3 6, S4 7, S5 3, S6 0) | Pass |
| V11 | Yes | OpenToMovers set on every matrix job | the same pairs (no effect until JP3) | Pass |
| V12 | Yes | an Open job's audience changed, then saved unchanged | one history row (old and new sets sorted, flags 0 -> 1, ChangedBy); nothing for the second save | Pass |
| V13 | Yes | a Scheduled job: only the flag changed | logged | Pass |
| V14 | Yes | closed by hand; closing date passed | -4, -4, no history | Pass |
| V15 | Yes | a deleted job | -1 | Pass |
| V16 | Yes | duplicate | the copy has the same places and OpenToMovers 1, no history, Draft | Pass |
| V17 | Yes | Organization Poster saves D2 + V1 + P3 | 1; S1, S2, S3, S4 see the job, S5 no longer | Pass |
| V18 | Yes | picker of the Parish Poster | its diocese; its vicariate with the diocese; its parish with "vicariate, diocese"; totals 1, 1, 1; a search that misses 0 | Pass |
| V19 | Yes | picker of the Diocese Poster | dioceses page 1 of 5 by name with the live total; vicariates of D1; parishes of D2 searched "St", page 2 | Pass |
| V20 | Yes | picker: search "%"; a Job Seeker | the wildcard escaped; empty, total 0 | Pass |
| V21 | Yes | an inactive account in a parish with visible jobs | no visible job | Pass |
| V22 | Yes | `usp_JobAudience_Manage` unknown ActionId | THROW 50001 | Pass |

### Database (`db-test-697-review-fixes.sql`, review fixes)

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| W1 | Yes | a Parish Poster of a parish without a vicariate saves another vicariate, a parish of another diocese, another diocese | -6 each (696 let them through), the default audience unchanged | Pass |
| W2 | Yes | the same poster: its own diocese and parish; Everyone | 1, 1 | Pass |
| W3 | Yes | a Parish Poster whose parish is deleted: save another diocese, save Everyone, publish its job | -2, -2, refused (-10) | Pass |
| W4 | Yes | a Diocese Poster saves a vicariate and a parish; the vicariate is deleted; publish | 1; -10, the job stays a Draft | Pass |
| W5 | Yes | duplicate of that job | the copy keeps the parish and OpenToMovers 1, drops the deleted vicariate | Pass |
| W6 | Yes | publish and close with the vicariate live; vicariate deleted: reopen; live again: reopen | 1, 1, -10, 1 | Pass |
| W7 | Yes | Organization Poster: a mission parish; a vicariate and a parish of a deleted diocese; the same places when live | -6, -6, -6, 1 | Pass |
| W8 | Yes | a 10,001-character array; a 2,000,000-character text that is not JSON | -6, -6 before parsing (about 0 ms), the stored set unchanged | Pass |
| W9 | Yes | `fn_AudiencePlaceAllowed` directly: a parish without a vicariate against kind 2; a NULL unit; unit kind 0; Everyone for a Diocese and an Organization Poster | none, none, none; one row each | Pass |

### Backend unit tests (new in JP2)

| Area | File | What |
|---|---|---|
| Controller | `API.Tests/Controllers/Job/JobControllerTests.cs` | GetJobAudience and GetAudiencePlaces (GET), SaveJobAudience (PUT): verb, catalog name, one service call with the argument; SaveJobAudience 404 / 403 / 409 / 422 / 500 passed through; GetJobAudience 404; SaveJobAudience carries `[RequestSizeLimit]` of `AudienceLimits.RequestMaxBytes`; PublishJob and ReopenJob pass 422 through |
| Validators | `API.Tests/Validators/Job/JobAudienceValidatorsTests.cs` | valid places, Everyone alone, an empty list, 50 places, the same id under another kind; refusals with their messages: no list, 51 places (and the message names `AudienceLimits.PlacesMax`), Everyone with a place, a place twice, kind -1 / 4, Everyone with an id, kinds 1 to 3 with id 0 or negative, a null place, job id 0 / negative; `ToSqlJson` writes `PlaceKind` / `PlaceId` and `[]` for an empty list. Picker query: each kind 1 to 3, no diocese, sort "name"; kind 0 / 4, diocese 0 / negative, sort "Id", page 0 refused |
| Service | `Application.Tests/Services/Job/JobServiceTests.cs` | GetJobAudienceAsync found / not found / error; GetAudiencePlacesAsync page / error; SaveJobAudienceAsync done (200 "Updated successfully.", the job id) and every outcome: -1 404, -2 403, -4 409 "A closed job cannot be changed...", -6 422 "Choose a diocese, deanery or parish from the list.", -3 / -5 / -7 / -8 / -9 / -10 500; error 500; PublishJobAsync and ReopenJobAsync answer -9 with 422 and the AudienceMissing text, and -10 with 422 and the AudienceNotAllowed text (review fixes); Close, SaveJobForm, Delete and SaveJobAudience answer -9 and -10 with 500; no audience text says "vicariate" |
| Service | `Application.Tests/Services/FormTemplate/FormTemplateServiceTests.cs` | save, update and delete answer -9 and -10 with 500 (review fixes) |

### End to end (`e2e-phase2.ps1`)

| Id | Required | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| E2-01 | Yes | GetJobAudience without a token | 401 | 401 | Pass |
| E2-02 | Yes | the three audience actions with a Job Seeker token | 403 (poster filter) | 403 / 403 / 403 | Pass |
| E2-03 | Yes | GetJobAudience of a new parish Draft | 200, anyPlace false, one place: the parish with "deanery, diocese" as parent | as expected | Pass |
| E2-04 | Yes | GetJobAudience of a new organization Draft | 200, anyPlace true, no place | as expected | Pass |
| E2-05 | Yes | PublishJob without an audience | 422 "Choose who can see this job before you publish or reopen it." | as expected | Pass |
| E2-06 | Yes | SaveJobAudience with `places: null` | 400 "Choose Everyone or chosen places." | as expected (the first run answered the framework's "The Places field is required."; `Places` made nullable) | Pass |
| E2-07 | Yes | 51 places | 400 "A job can be shown to at most 50 places." | as expected | Pass |
| E2-08 | Yes | Everyone with a place | 400 "Everyone cannot be combined with chosen places." | as expected | Pass |
| E2-09 | Yes | the same place twice | 400 "Each place can be chosen only once." | as expected | Pass |
| E2-10 | Yes | kind 4; Everyone with id 7; a deanery with id 0 | 400 "Choose a diocese, deanery or parish from the list." | as expected | Pass |
| E2-11 | Yes | save Everyone with openToMovers true, read back | 200 "Updated successfully."; one row { 0, 0, "Everyone", null }, openToMovers true | as expected | Pass |
| E2-12 | Yes | save a parish, a deanery and a diocese, read back | by kind: diocese (no parent), deanery (its diocese), parish | 1:21 2:35 3:1 | Pass |
| E2-13 | Yes | an unknown parish; a deleted diocese | 422 "Choose a diocese, deanery or parish from the list." | 422 / 422 | Pass |
| E2-14 | Yes | Parish Poster: another diocese; Everyone | 422; 200 (PHASE.md section 2 allows Everyone) | 422 / 200 | Pass |
| E2-15 | Yes | Parish Poster: its own diocese, deanery and parish | 200 | as expected | Pass |
| E2-16 | Yes | GetJobAudience and SaveJobAudience of another unit's job | 404 / 404 | as expected | Pass |
| E2-17 | Yes | a 29,941-byte body | 413 | 413 | Pass |
| E2-18 | Yes | publish with an audience; change while Open; same set in another order | 200; one history row (flag 1, ChangedBy the poster); no second row | history 0 -> 1 | Pass |
| E2-19 | Yes | DuplicateJob | 201; the copy has the 2 places and openToMovers true | as expected | Pass |
| E2-20 | Yes | SaveJobAudience of a Closed job | 409 "A closed job cannot be changed. Reopen it first." | as expected | Pass |
| E2-21 | Yes | ReopenJob after the audience rows are removed through SQL | 422 with the AudienceMissing text | as expected | Pass |
| E2-22 | Yes | picker: dioceses by name; deaneries of one diocese; parishes page 2 of size 5 | the diocese found; every deanery of kind 2 with the diocese as parent; 5 parishes, total over 5, pageNumber 2 | 1 / 27 / 5 | Pass |
| E2-23 | Yes | picker of a Parish Poster, dioceses and parishes | total 1 each: its own diocese, its own parish | as expected | Pass |
| E2-24 | Yes | picker kind 0; dioceseId 0; sortBy Id | 400 "Choose diocese, deanery or parish as the kind of place."; 400; 400 | as expected | Pass |
| E2-25 | Yes | `fn_VisibleJob` for a seeker of the poster's parish and for the organization user | the seeker sees the Everyone, deanery and own-parish jobs, not another diocese's, the Draft copy or the Closed job; the organization user sees the Everyone job only | as expected | Pass |
| E2-26 | Yes | a deleted diocese written into the audience through SQL: ReopenJob of the Closed job, PublishJob of the Draft copy (697) | 422 "Some places this job is shown to can no longer be chosen. Check who can see it before you publish or reopen it." twice | 422 / 422 | Pass |
| E2-CL | Yes | clean-up | no test rows left | 0 left | Pass |

The first 26 cases passed both directly (`http://localhost:5090`) and through the gateway (`http://localhost:5080/job-portal`). After the review fixes, all 27 cases (E2-26 included) passed on both.

### Owner (browser)

| Id | Required | Case | Status |
|---|---|---|---|
| F2-01 | Yes | Who Can See It step, the audience on Job Details and Preview, Publish without an audience: click-through with the built frontend | Not Run |
