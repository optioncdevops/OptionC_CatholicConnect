# Phase 3 - test plan and results (partial: Institutes 4.8, Pastors 3.1 and 3.2, Pastor Transfer 3.6)

The other items of the phase (the person tables, Pastors, Religious Men and Women, Seminarians, Pastor Transfer) add their own sections to this file when they are built. Nothing in this file is claimed for them.

## Scope and environment

| What | Value |
|---|---|
| Item | 4.8 Institutes (`/institutes`, `/add-institute`, `/edit-institute`; `InstituteController`, feature 12) |
| Script | `080_Diocese_Institute.sql` (`Diocese.Institute`, `Diocese.usp_Institute_Manage`), applied twice, exit 0 both times, to the shared development database `optionccom_parish` and to a local SQL Server Express copy |
| Direct end to end | the real Diocese API (`http://localhost:5083`, Development) on a local copy, and on the shared development database through a temporary fictional diocese `E2E-Institute-Temp` with its own administrator (e-mail ending `@e2e.catholicconnect.local`, a random password held only in process environment variables) |
| Not run | the gateway (`http://localhost:5080/diocese`), a browser |
| Date | 2026-11-14 |

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet format whitespace CatholicConnect.slnx --verify-no-changes --include <the 14 Institute files>` | exit 0 |
| `dotnet test CatholicConnect.slnx` | every project passes; Diocese `API.Tests` 333 (288 before this item: +45 for `InstituteController`, the four validators and the filter-level access tests), `Application.Tests` 375 (349 before: +26 for `InstituteService`) |
| `npm run check` in `Source/Frontend/diocese` (PowerShell) | passes with zero warnings: typecheck, ESLint, Vitest, build |

What the unit tests cover: the class needs a token and the Institutes feature; each action has its verb and calls its service method once with the bound value; the status of the `ResultArgs` becomes the HTTP answer (200, 201, 403, 404, 409); the class has exactly the five public actions; the real `FeatureAccessFilter` asks for feature 12 without write on the two reads and with write on the three changes and stops the action when the check refuses; no action is anonymous; the validators (code required and at most 15, name required, at most 250, no digit but punctuation allowed, Manage By 1 or 2 only, an update needs an id, paging limits); the service outcome of every procedure result (new id, -99, -98, done, not found), the unauthorised user (the repository is never called), and a throwing repository (500 with the generic message).

## Cases (direct, `e2e-phase3-institute.ps1`)

36 cases ran on the local copy, 37 on the shared development database (IN-35 needs a second diocese, which a local copy does not have). Every case: Pass.

| Id | Required | Case | Expected | Actual (shared development database) | Status |
|---|---|---|---|---|---|
| IN-1 | Yes | Sign in as the diocese administrator | 200 with a token | 200 | Pass |
| IN-2 | Yes | Anonymous call | 401 | 401 | Pass |
| IN-3 | Yes | The list before the run | 200, no E2E institute | 200, total 0 | Pass |
| IN-4 | Yes | Add an institute | 201 Saved Successfully. and the new id | 201 Saved Successfully., id 1 | Pass |
| IN-5 | Yes | Same id again | 409 Institute Id Already Exists. | 409 with that message | Pass |
| IN-6 | Yes | Same name again | 409 Institute Name Already Exists. | 409 with that message | Pass |
| IN-7 | Yes | The refused adds saved nothing | 1 row | 1 row | Pass |
| IN-8 | Yes | Get the institute | 200 with the saved values | 200, E2E-01, Alpha, 1, True | Pass |
| IN-9 | Yes | The creator is the signed-in user (from the token) | CreatedBy = the administrator | the administrator | Pass |
| IN-10 | Yes | Update an institute | 200 Updated Successfully. and the new values | as expected | Pass |
| IN-11 | Yes | The update stamps UpdatedBy and UpdatedAt | administrator and a time | administrator, 1 | Pass |
| IN-12 | Yes | Update to the id or the name of another institute | 409 and 409 with the messages | 409 and 409 with the messages | Pass |
| IN-13 | Yes | Save with its own id and name | 200 (not a clash) | 200 | Pass |
| IN-14 | Yes | Update an institute that does not exist | 404 No Record Found. | 404 No Record Found. | Pass |
| IN-15 | Yes | Get an institute that does not exist | 404 | 404 | Pass |
| IN-16 | Yes | Two per page, sorted by name | total 4, page 1 Alpha Renamed and Beta, page 2 Delta and Gamma | as expected | Pass |
| IN-17 | Yes | Sort by id descending | E2E-05, E2E-04, E2E-03, E2E-01 | as expected | Pass |
| IN-18 | Yes | Sort by Manage By | Religious Men first | 1, 2, 2, 2 | Pass |
| IN-19 | Yes | Sort by Status descending | 200, Active first | 200, True | Pass |
| IN-20 | Yes | Search by the start of the id | 1 row, Gamma | 1 row, Gamma | Pass |
| IN-21 | Yes | A word in the middle of a name does not match | total 0 | total 0 | Pass |
| IN-22 | Yes | An empty form | 400 with the three required messages | 400 | Pass |
| IN-23 | Yes | A name with a digit | 400 Institute Name Cannot Contain Digits. | 400 | Pass |
| IN-24 | Yes | An id of 16 characters | 400 Institute Id Is Too Long. | 400 | Pass |
| IN-25 | Yes | Manage By 3 | 400 Manage By Is Required. | 400 | Pass |
| IN-26 | Yes | An update without an id | 400 Institute Is Required. | 400 | Pass |
| IN-27 | Yes | Page number 0, page size 5000 | 400 and 400 | 400 and 400 | Pass |
| IN-28 | Yes | No refused request saved anything | same row count | same row count | Pass |
| IN-29 | Yes | Delete | 200 Deleted Successfully. | 200 Deleted Successfully. | Pass |
| IN-30 | Yes | The row is soft deleted and stamped | IsDeleted 1, UpdatedBy the administrator | as expected | Pass |
| IN-31 | Yes | Delete again | 404 No Record Found. | 404 No Record Found. | Pass |
| IN-32 | Yes | A deleted institute is neither served nor listed | get 404, total 3 | get 404, total 3 | Pass |
| IN-33 | Yes | The id and the name of a deleted institute can be used again | 201 | 201 | Pass |
| IN-34 | Yes | Delete an institute that does not exist | 404 | 404 | Pass |
| IN-35 | Yes | An institute of another diocese cannot be read, changed, deleted or listed | get, put, delete 404; row untouched; not in the list | 404, 404, 404, row untouched | Pass (shared database only; Not Run on the local copy: one diocese) |
| IN-36 | Yes | Read Only (right 2): reads work, every change is refused | list 200, get 200, post, put, delete 403, row untouched | 200, 200, 403, 403, 403, untouched | Pass |
| IN-37 | Yes | Deny (right 0): even reading is refused | 403 and 403 | 403 and 403 | Pass |
| IN-GW | Yes | The same script through the gateway | as above | - | Not Run (gateway not started) |
| IN-UI | Yes | `/institutes` in a browser: the list, the add and edit form, a duplicate id, a duplicate name, delete with the confirm dialog, a Read Only role (no Add, no Edit, no Delete) | as the legacy page | - | Not Run (no browser here; for the owner) |

Database checks that ran by hand on the local copy in a rolled-back transaction before the API existed (all as expected): insert, duplicate code -99, duplicate name -98, update, update of a missing row 0, code clash on update -99, list sorted by manage-by with the total, get by id, delete, get after delete returns nothing, unknown ActionId 50001, nothing left over. A plan check on 100,000 rows was not run: the list is one diocese's institutes (a few dozen in practice), the code and name sorts and the search read an index in order, and the other two sorts read the diocese's rows from a covering filtered index.

## Coverage check

| Legacy call or screen | New | Case |
|---|---|---|
| `Institution/GetDioceseInstitutes` (the whole list, client side) | `GetInstitutes` paged, sorted and searched on the server | IN-3, IN-16 to IN-21 |
| `Institution/GetDioceseInstituteById` (threw when missing) | `GetInstitute` (404 when missing) | IN-8, IN-15 |
| `Institution/SaveDioceseInstituteAsync` (insert and update by one call, `CreatedBy` overwritten on update) | `SaveInstitute` and `UpdateInstitute`, the creator and updater from the token | IN-4 to IN-14 |
| `Institution/DeleteDioceseInstituteAsync` (no reference check) | `DeleteInstitute` (soft delete); the reference check comes with the member link | IN-29 to IN-34 |
| Modal "Add Institute" / "Edit Institute" | form pages `/add-institute`, `/edit-institute` | IN-UI |
| Legacy rights (UI only, the server was anonymous) | enforced on the server | IN-2, IN-36, IN-37 |
| Another diocese's institutes (IDOR in the legacy) | limited to the token's diocese | IN-35 |
| Parish-level institute thunks of `InstituteAction.js` | Dropped (no page dispatches them) | - |

## Defects found

| Id | Found by | Defect | Fix |
|---|---|---|---|
| D-1 | the first local e2e run | Get by id answered 500 once the list had been read in the same API process (SQL error 201, "expects parameter @ActionId"). The list and the edit read of one procedure returned the same class, so Dapper's parameter-reader cache entry created by the grid read (without parameters) was reused by the single-row read, which then sent the properties of `DynamicParameters` instead of the parameters | split into `InstituteSummaryResult` (list) and `InstituteResult : InstituteSummaryResult` (detail); recorded on the class and in the notes. A unit test cannot see it (the fakes replace Dapper); only the running API did |
| D-2 | the first local e2e run | the test data named institutes "E2E ..." and the name rule refuses digits | the names now start with "Etoe"; the codes keep "E2E-" |
| D-3 | the first build | IDE0072: the delete status switch lacked two members | arms added |
| D-4 | the first `npm run check` | the zod enum made the form value type narrower than the string form values | string refinements |

## Result

Item 4.8 is **Tested**: script 080 applied twice to the shared development database; 45 + 26 new unit tests and the whole solution green; `npm run check` green; 36 of 36 end-to-end cases on a local copy and 37 of 37 on the shared development database through a temporary diocese that was removed afterwards (counts back to 1 diocese, 2 users, 0 institutes). Not **Verified**: not run through the gateway, not clicked through in a browser. The phase stays `In Progress`.

## Pastors (items 3.1 and 3.2), added 2026-11-14

| Item | 3.1 Pastors list and delete, 3.2 Add and Edit Pastor (`/priests`, `/add-priest`, `/edit-priest`; `PriestController`, feature 14) |
|---|---|
| Scripts | `082_Diocese_Person.sql`, `083_Diocese_Person_Manage.sql`, `085_Diocese_PersonFile.sql` (and `081`, `084`), each applied twice, exit 0 both times, to the local copy and to the shared development database; lookups from `081` are the teammate's rows (5 levels, 21 programs, 7 designations, 14 stages), unchanged |
| Database tests | `db-test-083-person.sql` 66 of 66 and `db-plan-083-person.sql` (100,000 rolled-back people: list 63 to 235 ms, get by id 62 ms) on the local copy; script 085 in a rolled-back run (set, replace, clear, other diocese, missing) |
| Automated tests | Diocese API 333 -> 453, Application 375 -> 449, Unified 639 -> 649 (`ConversionHelper.ToExperienceText`); `dotnet build CatholicConnect.slnx --no-incremental` 0 warnings / 0 errors; every test project passes; `npm run check` in `diocese` passes (typecheck, eslint zero warnings, vitest, build) |
| End to end | `e2e-phase3-priests.ps1`: **69 of 69** on a local copy (PR-67 needs a second diocese and is skipped there) and **70 of 70** on the shared development database through the temporary diocese `E2E-Priests-Temp`, removed afterwards (counts back to 1 diocese, 2 users, 0 persons, 0 history, 0 parishes) |

Cases (all Required, all Pass): PR-1 to PR-4 sign in, anonymous 401, the form lists (roles 4, 6, 11, 12; designation 13 not offered); PR-5 to PR-17 add (the pastor of a parish is set, one open history row, creator from the token; a second pastor displaces the first and closes his posting; associate and assistant join the clergy; a person without sign-in access gets an account that cannot sign in; the Bishop has no parish and a second Bishop is a 409; duplicate login e-mail and contact e-mail are 409 and save nothing; a role that is not a pastor role is a 400; a parish that is not in the diocese is a 422); PR-18 to PR-26 validation answers 400 before the action (empty form, mobile format, weak or unconfirmed password, future birth date, mailing address, education above level 3 without a program, formation dates, sacrament order, update without an id, paging limits) and saves nothing; PR-27 to PR-32 get (no password, hash or file name anywhere in the answer; sacraments, education, formation, history with the experience text; 404 for a missing pastor); PR-33 to PR-39 update (profile and the three lists replaced; an empty password keeps the stored password and a new one replaces it; the role and the parish never change; UpdatedBy from the token; contact e-mail clash 409; missing 404); PR-40 to PR-46 list (server paging, sort ascending and descending, prefix search by e-mail, a word in the middle does not match, all seven sort columns answer, the referred flag); PR-47 to PR-59 photo and signature (upload, served with the right media type, server-chosen file name in the database, replace removes the old file from the folder, script text named .png, a .gif, a file over 1 MB and no file are refused and leave the stored photo as it was, remove, remove again 404, no file left in the folder, missing pastor 404); PR-60 to PR-66 delete (a pastor of a parish is a 409 and nothing changes; an unposted person is soft deleted with the account inactive; again 404; the e-mail of a deleted person can be used again); PR-67 another diocese's pastor cannot be read, changed, deleted, given a photo or listed; PR-68 Read Only (reads 200; add, update, delete, photo upload and photo removal 403; nothing changes); PR-69 Deny (list, get and photo 403).

| Id | Required | Case | Status |
|---|---|---|---|
| PR-GW | Yes | the same script through the gateway | Not Run (gateway not started) |
| PR-UI | Yes | `/priests`, `/add-priest`, `/edit-priest` in a browser: the tabs, the dialogs, photo and signature upload, a refused save, a Read Only role | Not Run (no browser here; for the owner) |
| PR-REG | No | the pastor save against a pastor that has a mission parish (the e2e posts to main parishes only) | Not Run |

Defects found: none in the product code by the end to end run. Two cases of my own script were wrong (a duplicate contact e-mail with no sign-in access is reported as a login clash first, because the login e-mail defaults to the contact e-mail) and were corrected; every other first-run failure was in the build (IDE0055 twice, one non-exhaustive guard) and is in LOG.md.
## Pastor Transfer (item 3.6), added 2026-11-14

| Item | 3.6 Pastor Transfer (`/pastor-transfer`; `PastorTransferController`, feature 33) |
|---|---|
| Script | `084_Diocese_PastorTransfer.sql` (written and tested in the database earlier: `db-test-084-transfer.sql` 51 of 51, `db-plan-084-transfer.sql` 100,000 rolled-back people: list 48 to 149 ms, transfer of 40 people 119 ms); no new script for the API |
| Automated tests | Diocese API 453 -> 498 (+45: controller, validators, filter-level access tests), Application 449 -> 471 (+22: service and status map); `dotnet build CatholicConnect.slnx --no-incremental` 0 warnings / 0 errors; every test project passes; `npm run check` in `diocese` (PowerShell) passes (typecheck, eslint zero warnings, 66 Vitest tests, build) |
| End to end | `e2e-phase3-transfer.ps1`: **37 of 37** on a local copy (TR-36 needs a second diocese and is skipped there) and **38 of 38** on the shared development database through the temporary diocese `E2E-Transfer-Temp`, removed afterwards (counts back to 1 diocese, 2 users, 0 parishes, 0 history rows, 0 persons; API stopped) |
| Not run | the gateway, a browser |

Cases (all Required, all Pass): TR-1 to TR-3 sign in, anonymous 401 on the three actions, the fixture (3 parishes through the Parish API, five people through the Pastors API); TR-4 the parish options (name and city, the live main parishes); TR-5 to TR-12 the list (the five people and no bishop, parish and time in post of a posted row and none for an unposted one, sort by last name descending and by role, parish and date, an unknown sort column falls back without error, paging, prefix search by first or last name, the parish filter and 0 = all, bad page / size / filter / sort values 400); TR-13 to TR-17 a pastor moved to a parish that has a pastor (the displaced pastor is detached and keeps his role, both histories correct, the new posting carries the signed-in user from the token); TR-18 and TR-19 a swap of two pastors between two parishes in one call (one open posting each); TR-20 to TR-23 an associate, an assistant and an unposted pastor moved to one parish, a no-change ("No Changes To Save.", history untouched), a role change in the same parish; TR-24 to TR-30 validation (no moves, over 200 moves, a role that is not 6, 11 or 12, a person twice, two pastors for one parish, no ids; the refused requests saved nothing); TR-31 to TR-35 server rules (a bishop and an unknown person are refused naming the person, an unknown parish, one valid and one invalid move saves nothing, a disabled account); TR-36 a person or a parish of another diocese cannot be used, listed or offered; TR-37 Read Only (reads 200, the transfer 403, nothing changes); TR-38 Deny (list, parishes and transfer 403).

| Id | Required | Case | Status |
|---|---|---|---|
| TR-GW | Yes | the same script through the gateway | Not Run (gateway not started) |
| TR-UI | Yes | `/pastor-transfer` in a browser: the filter, the per-row selects, choices kept across pages and sorts, the confirm dialog, a refused transfer, a Read Only role | Not Run (no browser here; for the owner) |
| TR-200 | No | a transfer of 200 people in one call against the database (the e2e sends 201 moves to prove the 400; the database plan check moved 40) | Not Run |

Defects found: none in the product code. The first draft of the e2e script had a wrong fixture insert for the foreign parish (required columns of `dbo.Parish`) and an operator precedence slip in TR-11; both were corrected before the first run. Build: IDE0055 once (LF line endings of the files written by the tool), fixed by `dotnet format whitespace`.
