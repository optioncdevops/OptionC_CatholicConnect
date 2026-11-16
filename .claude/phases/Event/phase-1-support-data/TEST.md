# Phase 1 - Event Support Data: test report

State of the run: 2026-11-13, database and backend only (the frontend is built by another agent; its cases are `Not Run` below).

## 1. Scope and environment

| Item | Value |
|---|---|
| Scope | Script 080, the Event `SupportData` backend (7 endpoints), the per-node rights, the 86-case end-to-end script |
| Database | LocalDB `(localdb)\MSSQLLocalDB`, database `CcEventScratch` (scripts 077 to 080 applied twice); the development database `optionccom_parish` was not reachable and still needs the scripts |
| API | `dotnet run --no-build --launch-profile http`, `ASPNETCORE_ENVIRONMENT=Development`, port 5085, connection string only as the process environment variable `ConnectionStrings__ConnString` |
| Gateway | `--no-launch-profile`, `ASPNETCORE_ENVIRONMENT=Staging`, `ASPNETCORE_URLS=http://localhost:5080`, base URL `http://localhost:5080/event` |
| Build | `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors |

## 2. Automated tests

| Project | Before | After | New files |
|---|---|---|---|
| `CatholicConnect.Event.API.Tests` | 32 | 119 | `Controllers/SupportData/SupportDataControllerTests.cs`, `Validators/SupportData/SupportDataValidatorTests.cs`, `Security/SupportDataAccessTests.cs`, `Controllers/SupportDataFakes.cs` |
| `CatholicConnect.Event.Application.Tests` | 29 | 60 | `Services/SupportData/SupportDataServiceTests.cs`, `Services/SupportDataFakes.cs` |

`dotnet test CatholicConnect.slnx --no-build`: every project passed (0 failed). The Swagger-docs test of the Event service passes with the 7 new actions (every action has its `[SwaggerOperation]` text). Covered: verbs, right attributes and one call per action (controller); every validator rule with its message (name required, 50 and 51 characters, a digit, SQL text, accented letters, allowed punctuation, node 0 and 9, id 0, paging, sort, country filter); every service outcome with exact status code and message (success, no user, not found, duplicate, in use, unexpected status, exception); the per-node right (each node asks for the right feature, a right on another node does not help, Read Only reads but does not write, Deny, unknown node and no user are refused, the countries and states use their own features).

Skill greps (private methods, `inheritdoc`, `Private Helper Methods`): no output. `dotnet format whitespace` run on the solution.

## 3. End-to-end cases (`e2e-phase1.ps1`)

Run directly against the API (5085): **86 cases, 86 Pass, 0 Fail**. Run through the gateway (`/event`): **86 cases, 86 Pass, 0 Fail**. Actual results, grouped (every case id is in the script):

| Cases | What | Actual result |
|---|---|---|
| E1-00 | setup: two parishes, three accounts, rights of the staff role | three tokens |
| E1-01 to 05 | no token: list, save, countries, states, delete | 401 each |
| E1-06 to 09 | first list copies the default set; second list does not; the other seven nodes; seed markers | Church, Online, Parish Hall total 3; sizes 4, 5, 4, 2, 4, 4, 4; 8 markers |
| E1-10 to 15 | save (201 "Saved Successfully."), CreatedBy is the token user, duplicate in another case 409, same name in another node 201, trimmed name, allowed punctuation | all as expected |
| E1-16 to 23 | get by id, wrong node 404, update 200 "Updated Successfully." with UpdatedBy, duplicate 409, own name 200, missing id 404, wrong node 404 | all as expected |
| E1-24 to 26 | delete 200 "Deleted Successfully.", gone (404), delete again 404 | all as expected |
| E1-27 to 29 | row referred to by a foreign key (temporary table): 409 "This Record Is In Use And Cannot Be Deleted.", row still there, deleted once the table is dropped | all as expected |
| E1-30 to 44 | invalid node 0 / 9, empty and blank name, 51 characters 400 and 50 characters 201, digit, SQL text, id 0, node 0 on delete, page size 0, page number 0, sort with SQL characters, table still exists | 400 each (201 for 50 characters) |
| E1-45 to 49 | paging with prefix search (pages 1 and 2, total pages 3), sort descending, case-insensitive prefix, no match inside a name, a page past the end | all as expected |
| E1-50 to 58 | isolation of two parishes: own default set, read / rename / delete of the other parish's row 404 and unchanged, same name in the other parish, no cross-visibility, a `parishId` in the body ignored | all as expected |
| E1-60 to 65 | Read Only on Locations: list and get 200, save, update, delete 403 and nothing changed | as expected |
| E1-66 to 71 | Deny on Categories 403 for list and save; Read/Write on Event Types save, update, delete 200 / 201; the right of the node named in the body | as expected |
| E1-72 to 74 | Read Only on Countries 200, Deny on States 403, invalid node answered 400 before the right | as expected |
| E1-80 to 85 | countries: page of 10 of 232, prefix search "United" (United States has states), paging without overlap, sort ascending (Afghanistan) and descending (Zimbabwe), page size 0 400, POST on the read action 405 | all as expected |
| E1-86 to 90 | states: United States 56, all states 69, filter plus prefix "New" gives 4, country id 0 400, a country without states total 0 | all as expected |
| E1-99 | clean-up: parishes, accounts, rows, rights, temporary table removed | 0 rows left; nothing listens on 5080 or 5085 afterwards |

## 4. Database cases (by hand through sqlcmd, `CcEventScratch`)

Script 080 applied twice: exit 0 and 0 (and again twice after the header edit: 0 and 0).

| Case | Result |
|---|---|
| ActionId 5 seeds a node once; a second list copies nothing; an emptied list stays empty | Pass |
| Seed sizes per node 1 to 8 | 3, 4, 5, 4, 2, 4, 4, 4 (Pass) |
| ActionId 1: new id; duplicate -1 (other case); same name in another node and parish allowed | Pass |
| ActionId 4: row; wrong node and other parish give no row | Pass |
| ActionId 2: 1 done, -1 duplicate, 0 not found, 0 other parish | Pass |
| ActionId 3: 0 other parish, 1 done, 0 again; -4 with a foreign key (error 547) | Pass |
| ActionId 5: descending, prefix search, page 2 of size 2, total count | Pass |
| ActionId 6: 232 countries, page, prefix, descending; ActionId 7: country 1 = 56, all = 69, prefix with country | Pass |
| Unknown ActionId / unknown NodeId | error 50001 / 50002 (Pass) |

Plan check (100,000 rows for one parish and node plus 3 for another, inserted in a transaction that was rolled back, `SET STATISTICS IO ON`; the tables were empty afterwards):

| Statement | Logical reads | Actual plan |
|---|---|---|
| ActionId 5 first page of 20, no search | 3 (page) + 414 (count of 100,000) + 2 (seed marker) | Top + Index Seek, no Sort; Stream Aggregate + Index Seek |
| ActionId 5 first page with search `N0001` (100 matches) | 3 + 3 + 2 | range Index Seek on the prefix |
| ActionId 5 deep page 2500 (rows 49,981 to 50,000), ascending | 210 + 414 + 2 | Top + Index Seek, no Sort |
| ActionId 5 deep page 2500, descending | 210 + 414 + 2 | same index read backward, no Sort |
| ActionId 5 other parish (3 rows) | 3 + 3 + 2 | Index Seek |
| ActionId 4 get by id, ActionId 1 duplicate check | 3 each | seek |

The same figures are in the header of `Source/Database/2.Script/080_Event_SupportData.sql`.

## 5. Coverage check against the Phase 1 items

| Item | Covered by |
|---|---|
| E-B.100, 102, 103, 104, 105, 107, 108, 109 (the eight list pages) | backend: `GetSupportData`, per-node rights (e2e E1-06 to 74); the pages are the frontend's (section 7) |
| E-B.101 and E-B.106 (country and state pages, read only, P1-1) | `GetCountries`, `GetStates` (E1-80 to 90, rights E1-72, 73) |
| E-B.110 / 113 / 125 / 128 / 131 / 134 / 137 / 122 (get lists) | `GetSupportData`, `GetSupportDataById` (E1-06 to 09, 16, 17, 45 to 49) |
| E-B.111 / 114 / 126 / 129 / 132 / 135 / 138 / 123 (save) | `SaveSupportData`, `UpdateSupportData` (E1-10 to 23) |
| E-B.112 / 115 / 127 / 130 / 133 / 136 / 139 / 124 (delete) | `DeleteSupportData` (E1-24 to 29, "in use" 409, P1-6) |
| E-B.116 / 119 (get state / country details) | `GetStates`, `GetCountries` |
| E-B.117, 118, 120, 121 (Dropped in Event) | no endpoint: the controller has exactly the 7 actions (`SupportData_EveryPublicActionIsCoveredByTheTests`); POST on a read action is 405 (E1-85) |

## 6. Defects found

None open. Found and fixed while building: the first hand test wrapped the procedure in an outer transaction and the procedure's own `ROLLBACK` rolled it back (a test-harness error, not a defect); two analyzer errors (IDE0007, IDE0005) fixed in the code.

## 7. Open items

- UI cases for the owner (frontend, another agent): all `Not Run`. List, add, edit, delete with confirmation, Read Only role without add / edit / delete controls, the eight list pages, the Countries and States pages with the country filter, toasts with the page title and the API message: `Not Run`.
- Owner confirmation of P1-1 to P1-6 (default sets of P1-3 in particular).
- Scripts 077 to 080 still need to be applied to the development database.
- `UpdateSupportData` does not validate the query `id` (not positive: answered 404 by the procedure).
- A search containing `%` or `_` acts as a LIKE wildcard after the prefix (as in the Parish lists).
- `dotnet format --verify-no-changes --severity info` reports IDE0002 and xUnit2032 in `tests/Shared/CatholicConnect.Core.Tests` (not touched by this change).

## Re-run on the legacy database optionccom_ed (2026-11-16)

Environment: Event API already running from Visual Studio (https profile, `https://localhost:5085`) and through the gateway (`http://localhost:5080/event`); database `optionccom_ed` (the Event service's Development connection string, SQL login; nothing secret printed or written). Objects present (checked with `sys.objects`): `Event.SupportData` (with `SystemKey`), `Event.SupportDataSeed`, `Event.usp_SupportData_Manage` (version with SystemKey), `Event.usp_ModuleRight_GetAccess`, `Event.fn_UserMembership`, `Event.ModuleFeature`; nothing was missing and no script was applied. Script: `e2e-phase1-ed.ps1` (ported from `e2e-phase1.ps1`; DML on fictional fixtures only: four `E2E Org P1 <tag>` organisations, five `<tag>.*@e2e.catholicconnect.local` accounts, one `dbo.Event` row; no DDL; `dbo.UserDetails` only inserted and deleted; one UPDATE of the licence date of the script's own fixture organisation D). Transport is `curl.exe`: on this machine Windows PowerShell 5.1 `Invoke-WebRequest` stops connecting to the https dev server for the rest of the process after the first 403 answer (SendFailure on every later request), so a client-side artefact hid every case after a refusal.

Shape of the port: tenant = `dbo.Organizations` row (the organisation id travels in the token's `ParishId`), users = legacy `dbo.UserDetails` (role 2, `IsEMSAccess = 1`), rights = script 104 (role 2 has Read/Write on every active page; there is no `Event.ModuleRight`), seed and lists = script 105.

| Run | Cases (rows) | Pass | Fail | N/A |
|---|---|---|---|---|
| Direct `https://localhost:5085` | 85 | 82 | 0 | 3 |
| Gateway `http://localhost:5080/event` | 85 | 82 | 0 | 3 |

Cases that apply and passed (both runs): E1-00 to E1-58 as in the original (anonymous 401, seed of the default sets and the seed markers per `OrgId`, save / get / update / delete with `CreatedBy` / `UpdatedBy` = the signed-in `UserId`, duplicates, trim, punctuation, invalid requests, injection text, paging, search, sort, isolation between two organisations including an organisation id in the body being ignored), E1-74, E1-80 to E1-90 (countries and states; the United States is looked up by name, id 1, 56 states), E1-99 (cleanup, 0 rows left).

Adapted: E1-27 to E1-29 (delete in use) use a fixture row of the legacy table `dbo.Event` (foreign keys `FK_Event_Location`, `FK_Event_Category`, `FK_Event_Status` to `Event.SupportData`) instead of a temporary referencing table, so no DDL: 409 This Record Is In Use And Cannot Be Deleted., the row stays, and it is deleted once the `dbo.Event` row is gone. E1-28b: a category and a status used by that event also answer 409.

Added for ED: E1-91 to E1-93 (the status Completed, SystemKey 1 of script 105: delete 409 "This Status Is Required By The System And Cannot Be Deleted.", rename 200, still undeletable after the rename, SystemKey kept), E1-94 (organiser of an expired-licence organisation: sign-in 403 "Your Account Is Disabled. Contact Your Administrator."), E1-95 (second tenant with a current licence gets its own seeded set), E1-96 (a valid token of an account deleted afterwards: 403, the right is read fresh), E1-75 (a valid token whose organisation licence expired afterwards: list and save both 403), E1-97 (the refused save wrote nothing), E1-98 (licence renewed: the same token works again).

N/A (3 report rows, covering E1-60 to E1-73): the per-list Read Only / Deny / cross-node right cases. Reason: they depended on `Event.ModuleRight` rows per role in the parish-keyed database; on `optionccom_ed` there is no `Event.ModuleRight` and the only role is 2 with Read/Write on every active page (script 104), so no Read Only or Deny user can exist. The original parish tables (`dbo.Parish`, `dbo.Diocese`, `Event.ModuleRight`, temporary referencing table) are not used; no case was skipped for DDL.

Defects found: none in the API or in scripts 104 to 106.

Cleanup verified with sqlcmd after both runs: organisations `E2E Org P1 %` 0, accounts `p1e%@e2e.catholicconnect.local` 0, `dbo.Event` rows `E2E Ev p1e%` 0, `Event.SupportData` rows of an organisation that no longer exists 0. Only rows carrying this run's own tag were deleted.


## N/A cases corrected (2026-11-16)

Checked after the owner asked why so many cases were N/A. On `optionccom_ed` there is no `Event.ModuleRight` table: the legacy rights model (script 104) gives AccessRight 1 (Read/Write) to an active organiser (EMS role 2, current licence) on an active page, otherwise 0 (Deny); Read Only (2) does not exist. The condensed N/A rows were replaced by one row per original case id.

- Real Deny tests added: fixture accounts with EMSRoleId 3, EMSRoleId 1, and IsEMSAccess 0 (INSERT only, removed by the cleanup) with a validly signed token (same claims, key and issuer as `JwtTokenGenerator`, read from the Development settings, never printed or written). Every read and write answers 403 and nothing is written or changed, which shows the right is re-read from the database and the token claim grants nothing. A token signed with another key answers 401. A token of the active organiser is accepted when it claims the held role 2 and refused (403) when it claims role 3, a role the account does not hold.
- Remaining N/A (Read Only has no equivalent in the legacy rights model), covered by `Event.API.Tests/Security` unit tests and by the scratch-database script of the same case ids: E1-60 (Read Only list), E1-61 (Read Only get by id), E1-72 (Read Only countries list).
- One test expectation was wrong and was corrected by the session: E1-76 first expected a forged token to be accepted whatever role it claims; the API correctly refuses a role the account does not hold (403). No API defect.

Results (run by the session on 2026-11-16 against the running Event API on https://localhost:5085 and the gateway http://localhost:5080/event, database `optionccom_ed`): **106 cases, 103 Pass, 0 Fail, 3 N/A** direct and the same through the gateway (before the correction: 85 rows, 82 Pass, 3 N/A). Cleanup checked with sqlcmd: 0 fictional organisations, 0 accounts, 0 events left; no uploaded file left.