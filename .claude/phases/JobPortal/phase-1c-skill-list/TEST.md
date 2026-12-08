# Phase JP1c - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway were started per run from the solution build (`dotnet run --no-build`) by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`): the API on `http://localhost:5090` (http profile) for the direct runs, and the API (https profile) with the gateway on `http://localhost:5080` for the gateway runs. Connection strings given to the API and the scripts as environment variables, never written to a file. Test data: a fictional account at `example.invalid`, jobs titled "E2E JP1c", two test skills named "jp1c-e2e ...", removed by the script; the database checks run inside a transaction that is rolled back.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `git ls-tree --name-only <branch> Source/Database/2.Script/` for every remote branch | 698 and 699 free everywhere (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Database/2.Script/698_JobPortal_SkillList.sql` (twice) | exit 0 twice; 150 skills, 150 active (2026-12-04) |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-1c-skill-list/db-test-698-skill-list.sql` | 12 PASS, 0 FAIL (K1 to K12), rolled back |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-1c-skill-list/db-test-691-job-on-698.sql` (the C1 to C24 cases of `db-test-691-job.sql` with listed skill ids) | 26 PASS, 0 FAIL, rolled back |
| re-runs after 698: `db-test-692-review-fixes.sql`, `db-test-694-forms.sql`, `db-test-695-review-fixes.sql`, `db-test-696-audience.sql`, `db-test-697-review-fixes.sql`, `db-test-675-account-source.sql` | 7 / 7, 18 / 18, 7 / 7, 23 / 23, 9 / 9, ALL PASS |
| re-run: `db-test-691-job.sql` | stops at C3 with "@Skills is not a parameter for procedure usp_Job_Manage": expected, it sends the 691 contract (skill names); replaced by `db-test-691-job-on-698.sql` above, as `db-test-675` replaced `db-test-674` |
| plan | not measured on 100,000 rows: 698 adds no list over a large table (the skill list is about 150 rows read whole; the id checks seek `PK_Skill` and `PK_JobSkill`) |
| `dotnet build Source/Backend/CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test Source/Backend/CatholicConnect.slnx --no-build` | 21 projects, 24,034 passed, 0 failed; JobPortal API 321 (316 before), JobPortal Application 179 (177 before) |
| `Source/Tests/E2E/JobPortal/phase-1c-skill-list/e2e-phase1c.ps1 -BaseUrl http://localhost:5090` | 11 / 11 passed |
| `e2e-phase1c.ps1 -BaseUrl http://localhost:5080/job-portal` (through the gateway) | 11 / 11 passed (a first gateway run with the API on the http profile failed for every script: the gateway's Development upstream is `https://localhost:5090`; LOG 15:30) |
| `e2e-phase0.ps1`, `e2e-phase1a.ps1` (now sends `skillIds`, E1-07 checks `id` and `isActive`), `e2e-phase1b.ps1`, `e2e-phase2.ps1` (send `skillIds: []`) directly and through the gateway | 13 / 13, 31 / 31, 30 / 30, 27 / 27 on both |

## Cases

### Database (`db-test-698-skill-list.sql`)

Fixture (rolled back): a Diocese Poster PD, a Job Seeker; listed skills S1 Pastoral Care, S2 Bookkeeping, S3 Organ, S4 First Aid; an inactive test skill "jp1c-old typed skill" (Old).

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| K1 | Yes | the seed | `Skill.IsActive` bit NOT NULL; 150 active; no duplicate name | Pass |
| K2 | Yes | insert with S2, S1, S3 | new id; JobSkill in that order | Pass |
| K3 | Yes | insert with an unknown id; with an inactive id | -6, -6; no job written | Pass |
| K4 | Yes | update with 11 malformed lists: not JSON, an object, a string id, 0, a negative id, a decimal, an id over int, a repeat, a nested array, 21 ids, over 1,000 characters | -6 each, the skills unchanged, the caller's transaction still open | Pass |
| K5 | Yes | S1 set inactive; update with S1, S2, S4 | 1; stored in that order (the inactive S1 kept) | Pass |
| K6 | Yes | update adding Old (inactive, not on the job) | -6; title and skills unchanged; `@@TRANCOUNT` 1 (the refusal committed its own empty transaction) | Pass |
| K7 | Yes | a Job Seeker; an unknown job with an inactive id | -2; -1 (the job check comes before the "already on the job" check) | Pass |
| K8 | Yes | duplicate | the copy has S2 and S4 with SortOrder 1, 2; the inactive S1 not copied | Pass |
| K9 | Yes | update with `[]`; insert with NULL | 1 and no skill left; a new id and no skill | Pass |
| K10 | Yes | ActionId 4 | the skills as Id, Name, IsActive in order: Pastoral Care 0, Bookkeeping 1, First Aid 1 (read from the printed result set) | Pass |
| K11 | Yes | ActionId 12 | seven result sets; the last is 149 active skills from Accounting, without Pastoral Care (read from the printed result set) | Pass |
| K12 | Yes | no name inserted by a save | 151 rows (150 listed + the test's one) | Pass |

### Database (`db-test-691-job-on-698.sql`)

The 26 cases C1 to C24 of `.claude/phases/JobPortal/phase-1a-job-post/TEST.md` on the 698 procedures, with C3 sending two listed ids and C8 one: 26 Pass.

### Backend unit tests (changed or new in JP1c)

| Area | File | What |
|---|---|---|
| Validators | `API.Tests/Validators/Job/JobValidatorsTests.cs` | the valid job sends `SkillIds`; 20 ids pass; no skill passes; refused with "Choose at most 20 skills from the list, each once.": 21 ids, a repeated id, id 0, id -3, a null list (the old "duplicate in another case" name test is removed) |
| Service | `Application.Tests/Services/Job/JobServiceTests.cs` | SaveJobAsync passes the skill ids unchanged (the old trim test of names changed); GetJobOptionsAsync returns the listed skills; GetJobAsync returns a skill no longer listed with `IsActive` false; the existing -6 test of SaveJobAsync (422, "A chosen option is no longer available. Reload the page and try again.") covers an unknown or inactive id |

### End to end (`e2e-phase1c.ps1`)

| Id | Required | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| E1C-01 | Yes | GetJobOptions | the active skills only, sorted by name, each `{ id, name }` | 150 of 150, sorted, fields id,name | Pass |
| E1C-02 | Yes | SaveJob with three ids, GetJob | 201; skills `{ id, name, isActive }` in the poster's order | as expected | Pass |
| E1C-03 | Yes | an unknown id; an inactive id | 422 "A chosen option is no longer available. Reload the page and try again." twice | as expected | Pass |
| E1C-04 | Yes | a repeated id | 400 "Choose at most 20 skills from the list, each once." | as expected | Pass |
| E1C-05 | Yes | 21 ids | 400, the same text | as expected | Pass |
| E1C-06 | Yes | id 0 | 400, the same text | as expected | Pass |
| E1C-07 | Yes | a skill of the job set inactive by SQL | GetJob keeps it with `isActive` false; GetJobOptions no longer lists it | as expected | Pass |
| E1C-08 | Yes | UpdateJob keeping that skill | 200 "Updated successfully."; stored in the new order | as expected | Pass |
| E1C-09 | Yes | UpdateJob adding another inactive skill | 422; title and skills unchanged | as expected | Pass |
| E1C-10 | Yes | DuplicateJob | 201; the copy has only the active skill | as expected | Pass |
| E1C-CL | Yes | clean-up | no account, job or test skill left | 0 left | Pass |

All 11 passed directly (`http://localhost:5090`) and through the gateway (`http://localhost:5080/job-portal`).

### Owner (browser)

| Id | Required | Case | Status |
|---|---|---|---|
| F1C-01 | Yes | the skill picker on the job form, "No Longer Listed" on an edited job, Job Details and Preview: click-through with the built frontend | Not Run |
