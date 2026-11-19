# Phase 12 - Users - TEST

## Database (optionccom_ed, script 130 applied twice)

`Source/Tests/Database/Event/phase-12-users/db-test-user-manage.sql` (one transaction, ROLLED BACK; fictional rows): 25 checks, 25 PASS, 0 FAIL, 0 fixtures left. Covers: insert (row shape: organisation, `IsEMSAccess` 1, `EMSRoleId` 2, DMS 0, `CreatedBy`, password stored encrypted and matching), duplicate e-mail in any letter case (-1), the e-mail of an account of another organisation (-1, row untouched), a character the column cannot store (-6), an empty password (-6), an unknown organisation (0), by id (own row; none for another organisation), list (search, sort, an empty page past the end, total count), update (stored, e-mail unchanged, other organisation 0), set password (new matches, old does not, other organisation 0), a member through `Ref_EventManagerDetails` (listed with `IsHomeOrganization` 0; update, set password and delete answer -5), delete (himself -3, soft delete, again 0, the e-mail of a deleted account -2, no longer found by the sign-in function of script 104), the last Event Manager (-4), an unknown ActionId (THROW 50001).

`db-plan-user-list.sql` (tempdb copy of the columns with the same indexes; 100,000 staff of one organisation, 563 other accounts, 44 member rows; nothing written to `optionccom_ed`):

| Statement | Logical reads | Time |
|---|---|---|
| page 1, default sort (last name, first name) | 181 (index in order + Top) | 1 ms |
| page 5,000, default sort | 1,454 | 36 ms |
| page 1, e-mail sort, descending | 1,454 | 37 ms |
| page 1, search prefix on the e-mail | 181 | 1 ms |
| total count | 1,288 | 7 ms |

The first version (the function joined to the table, one sort of the whole organisation) read 180,872 pages for page 1; it was rewritten before it was kept. Real volume is tens of staff per organisation.

## Unit tests (2026-11-18)

New: `API.Tests` `Controllers/User/UserControllerTests.cs` 18, `Validators/User/UserValidatorTests.cs` 26; `Application.Tests` `Services/User/UserServiceTests.cs` 39 (total 83, all pass). Whole projects: `Application.Tests` 1,120 pass, `API.Tests` 1,535 pass (Swagger-docs test included: every action has its summary and description), `Unified.Tests` 764 pass, `Core.Tests` 235 pass. Build of the solution: 0 warnings, 0 errors (built with `-p:OutDir=` because a running Event API locks the DLLs of its project).

## End to end (2026-11-18)

Script `e2e-phase12-ed.ps1` (this folder), run against the Event API built into a scratch folder and started on `http://localhost:5195` (Development, user-secrets connection to `optionccom_ed`, script 130 applied); the API was stopped afterwards. Fixtures: two organisations "E2E Org P12 <tag> A/B", one Event Manager each, accounts created through the API, one `Ref_EventManagerDetails` row; all removed by the run's own tag.

| Run | Cases | Pass | Fail |
|---|---|---|---|
| Direct (5195) | 34 | 34 | 0 |

(The first run had 33 Pass and 1 Fail, a script defect fixed in the script; see `LOG.md`.) Cleanup case E12-199: 0 rows left; checked again by SQL (0 `dbo.UserDetails` rows with the e2e or fx tags, 0 organisations of the run).

| Area | Ids |
|---|---|
| Setup, no token on all six endpoints, forged tokens | E12-00 to E12-02 |
| List of a fresh organisation (envelope, no password field) | E12-10 |
| Add: 201, row shape, encrypted password and sign-in, duplicate e-mail (cases), e-mail of another organisation not taken over, optional last name and phone, extra body fields ignored | E12-20 to E12-26 |
| Validation: 18 invalid bodies, update and password rules, paging limits, ids below 1 | E12-30 to E12-33 |
| Read, update, set password, other organisation (404 and unchanged) | E12-40 to E12-46 |
| List: search, sort, paging, isolation | E12-50 |
| Member through `Ref_EventManagerDetails`: listed, 403, removed membership | E12-55, E12-56 |
| Delete: himself 409, other organisation 404, soft delete, again 404, removed e-mail 409, password of a deleted user 404 | E12-60 to E12-65 |
| No membership row created, no password in the API log files | E12-70, E12-71 |
| Cleanup | E12-199 |

Not covered: through the gateway (not run), the Deny and Read Only rights (they do not exist on `optionccom_ed`), the last-Event-Manager refusal through the API (unreachable, covered in the database test), the browser page (`npm run check` only; no click-through yet).
