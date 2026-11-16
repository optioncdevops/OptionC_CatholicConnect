# Phase 3 - test plan and results

State of this file: **database, backend, unit tests and end-to-end script built and run (2026-11-09); the frontend pages built and checked in mock mode (2026-11-10); the owner's browser click-through is not done** (`Not Run`). `Required` = must pass before the phase closes.

## 1. Scope and environment

Items 3.1 to 3.4 of `Doc/Migration/ParishAcutis/MAPPING.md` (3.5 Deferred, 3.6 and 3.7 Dropped). Environment: development database `optionccom_parish` (scripts 028 to 032 applied twice each with `sqlcmd -C -I -b`, exit code 0 every time), the ParishAcutis API run directly (port 5081) and behind the gateway (API `https`, gateway `http`, port 5080), the Diocese API started by the script on port 5083 for the sign-in cases, the end-to-end script `e2e-phase3.ps1` in this folder. The secrets are read from the environment, never written here.

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| Full solution build | `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`) | **0 Warning(s), 0 Error(s)** |
| ParishAcutis Application tests | `dotnet test CatholicConnect.slnx --no-build` | `Passed!  - Failed: 0, Passed: 182, Skipped: 0, Total: 182` (was 127: +55, `DioceseServiceTests`) |
| ParishAcutis API tests | same | `Passed!  - Failed: 0, Passed: 403, Skipped: 0, Total: 403` (was 261: +142: `DioceseControllerTests` 26, `DioceseValidatorTests` 82, `DioceseAccessTests` 34) |
| Diocese service (shared tables changed) | same | API `Passed: 125`, Application `Passed: 132`, both unchanged and green |
| Other projects | same | Core 230, Unified 600, Gateway 85, DPCommon 2, EDCommon 2, Parish / Event / EventAcutis / Donor API 1 each, all passed |
| `parish-acutis` | `npm run check` (from `Source/Frontend/parish-acutis`: tsc, eslint `--max-warnings 0`, vitest, vite build) | exit 0, zero warnings: `Test Files  26 passed (26)`, `Tests  243 passed (243)` (was 174: +69 = `modules/dioceses/schema.test.ts`, `app/services/dioceseService.test.ts`, `modules/dioceses/pages/DiocesePages.test.tsx` 8) |

Zero-warning rules: no private method added, no `inheritdoc`, XML comments on every member, CRLF files (the new `.cs` files were converted from LF), no secret in any new file.

## 3. Cases

Direct = `e2e-phase3.ps1` against `http://localhost:5081/api/v1`; Gateway = `ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1`. The script creates its own temporary accounts, dioceses (code / name starting `E2E`), rights, vicariates, parishes and logo files and removes all of them; afterwards the database holds the 1 original diocese, 3 original accounts and no logo file.

**Run results: direct 54 / 54 passed, gateway 54 / 54 passed** (`54 cases, 54 passed, 0 failed`).

| Id | Req | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| DB-1.1 | Yes | No dynamic SQL, no `SELECT *` in the procedure | none on the non-comment lines | none | Pass |
| DB-1.2 | Yes | List and users plans on 100,000 dioceses and 100,000 users of one diocese | every call < 400 ms, seed rolled back | direct: list name page 47 ms, deep page (offset 99,980) 62, desc 47, code 47, startedOn desc 32, establishedOn 47, name search 235, code search 31, closed filter 47, search+sort+filter 78; users name page 78, deep page (offset 9,980) 141, email desc 213, role 361, status 188, search last name 140, search e-mail 172; `ROWS 0 0`. Gateway run: same shape, slowest call 266 ms (users role) | Pass |
| DB-1.3 | Yes | The rolled-back seed leaves nothing | 0 rows | 0 | Pass |
| DB-4 | Yes | Scripts 028 to 032 apply twice | exit 0 | exit 0 | Pass |
| API-6.1 to 6.5 | Yes | Rights | anonymous and bad token 401 on all 8 actions; role without the right 403 on all 8 (standard message, nothing created); Read Only reads (200 x 4, `GetLogo` 404 not 403) and cannot write (403 x 3, nothing changed) | all as expected | Pass |
| API-2.1 to 2.6 | Yes | Create with administrator | 201 "Saved Successfully."; every column stored, `CreatedBy` = signed-in user, forged `createdBy` / `adminUserId` / `userId` / `roleId` / `dioceseId` / `isDeleted` ignored; account role 1, active, Diocese portal access, no Acutis access, v1 hash never the typed text; 340 rights rows = `DioceseDefaultRight` (role 1 Read/Write on every routed feature), one settings row; logo under `Dioceses\Logos` with a server-chosen name; `Diocese.usp_Authentication_GetUser` finds the account with its 43 menu rows, access check 1; **the Diocese API (5083) signs the new administrator in with the typed password** | all as expected | Pass |
| API-2.7 to 2.9 | Yes | Validation and rules | 24 invalid forms each 400 with the catalog message; HTML in a `.png`, `.html`, PNG named `.jpg`, > 1 MB logo 400 and nothing stored; unknown country, no state for a country with states, state of another country 422 | all as expected | Pass |
| API-3.1 to 3.4 | Yes | Duplicates | code, name (any case), administrator e-mail (any case, Acutis account, other diocese) 409; no half-created rows, no orphan logo; **concurrent double submit** (3 rounds, 2 identical saves at once) one 201 + one 409 each, one diocese / account / settings row / rights set per code; two dioceses with the same administrator e-mail at once: one 201, one 409, one account | all as expected | Pass |
| API-1.1 to 1.12 | Yes | Reads | `GetDiocese` (no password / hash / account id / file name), 404; options (232 countries, 69 states); `GetLogo` image/png + nosniff, 404; list envelope, prefix search, sort whitelist both directions (name, code, startedOn, establishedOn), unknown column falls back, unsafe column 400, closed filter, server page, bad paging 400, `inUse` false for a new diocese; users: only portal users (not no-portal, not deleted), administrator flagged, no password column, sorts (name, email, role, status), search, page, 404 | all as expected | Pass |
| API-4.1 to 4.10 | Yes | Update | 200 "Updated Successfully."; `UpdatedBy` = the user, `CreatedBy` kept, category / history / notes / bishop untouched; administrator changed through the diocese (same account), hash unchanged without a password; new password changes only the hash, e-mail change keeps one account; Diocese API accepts the new e-mail + password and refuses the old; duplicates 409; logo replace removes the old file, RemoveLogo clears; refused updates store no file; 404 / 422 / 400; diocese without administrator account: 422 without a password, account created and linked with one | all as expected | Pass |
| API-5.1 to 5.7 | Yes | Delete guard | 409 with other users, vicariate, parish, mission parish (nothing changed); deleted vicariate and parishes do not count; delete 200 soft-deletes only the diocese and its administrator, logo file removed, 404 afterwards, no longer found by the Diocese sign-in, no other account touched; 404 again; code, name and e-mail reusable; rights and settings kept | all as expected | Pass |
| API-7.1 to 7.3 | Yes | Messages, secrets, swagger | every message Title Case with a period; no password, hash or stack trace in any answer; Swagger list 200 | all as expected | Pass |
| UT-1 | Yes | Service, controller, validator, security tests | all pass | 55 + 26 + 82 + 34 new tests passed (section 2) | Pass |
| UI-7 | Yes | List, form with logo, users in the browser | owner click-through | pages built, not clicked through | Not Run |
| FE-1 | Yes | Schema preview of the validator (`schema.test.ts`) | every rule of `DioceseBaseDTOValidator` and the add / update password rules gives the API's text: code 20, name 250, motto 50, address 255, city 50, zip 10 (US `12345` / `12345-6789` only for country 1), mobile and phone at least 10 digits, fax digits max 15, website http(s), dates not in the future and establishment not before start, state required only for a country with states, administrator names 100 any characters, e-mail, password 8 to 40 with upper, lower, digit and any special character, pair equal, optional on an edit | all as expected | Pass |
| FE-2 | Yes | Service in mock mode (`dioceseService.test.ts`) | list paged / sorted by name, code, startedOn, establishedOn / prefix search on code or name, `inUse`; get, 404; options; users with the diocese name, search, sort, no password, 404; logo image / 404; add 201 "Saved Successfully."; 409 code, name, e-mail (any case); 422 country, state required, state of another country; update "Updated Successfully.", 404, 409, 422 password required for a diocese without an administrator account; logo kept / removed; delete 409 in use, "Deleted Successfully.", 404 afterwards; multipart body leaves out empty values | all as expected | Pass |
| FE-3 | Yes | Pages in mock mode (`DiocesePages.test.tsx`) | list columns and Add Diocese, row menu Edit / Users / Delete with Delete disabled when in use, delete question; empty add form refusals (code, name, start date, mobile, e-mail, password, state); edit form filled with "New Password" empty and the logo preview; a refused save (409 duplicate code) shown in the form, stays on the form; a saved edit returns to the list; users page with name, no password column, no sign-in | all as expected | Pass |
| FE-4 | Yes | No `any`, no suppression, no raw HTML or `className` in a page, shared code untouched | eslint passes with `--max-warnings 0`; the only changed existing files are `app/routes/index.tsx` and `modules/placeholder/routes.tsx` (both app-specific) | as expected | Pass |
| FE-5 | Yes | Pages against the live API (`VITE_DATA_SOURCE=api`, gateway, https API) | owner | not run (mock texts and shapes follow `API-CONTRACT.md`; the API side is proven by `e2e-phase3.ps1`) | Not Run |

Plan numbers (`SET STATISTICS IO`, 100,000 dioceses and 100,000 users of one diocese, page of 20): list by name 3 reads for the page ids (`IX_Diocese_ListName`) + 60 reads per table for the three `InUse` seeks + 626 for the count; by code the same; name search 685 reads; users by name 79 reads for the page ids (`IX_UserAccount_DioceseUsers`) + 1,688 for the count; users by e-mail 1,688 + 1,688 (sort of the 100,000 rows of one diocese).

Limits recorded honestly: the users sorts other than name sort all the users of one diocese (a diocese with 100,000 portal users does not exist; 361 ms is the worst case at that size), and the users deep page at offset 50,000 took 330 to 400 ms in a manual check (the e2e measures page 500, offset 9,980: 141 ms), because the optimizer chose a clustered scan with a sort instead of the covering index for that offset; not tuned further.

## 4. Coverage check (skill section 11)

1. **Endpoints.** Legacy `DioceseInfo/GetAllDioceseDetailsAsync` (B1) -> `Diocese/GetDioceses`; `GetDioceseDetailsByIdAsync` (B2) -> `GetDiocese`; `Diocese/GetDioceseDetailPageData` (B3, states and countries) -> `GetDioceseOptions`; `SaveAcutisDioceseDetailAsync` (B4, add and update in one call) -> `SaveDiocese` / `UpdateDiocese`; `DeleteDioceseDetailsAsync` (B5) -> `DeleteDiocese`; `GetDioceseAndParishUsersList` actionid 1 (B6) -> `GetDioceseUsers`; the logo (static file) -> `GetLogo`. `GetLoginTransferID` (B7) Deferred (3.5), dead `GetDioceseUsersList` and the closed history Dropped (3.6, 3.7).
2. **Procedures.** `[acutis].[GetAllDiocesesDetails]`, `[acutis].[SaveDioceseInfo]`, `[acutis].[DeleteDioceseDetails]`, `[dbo].[GetDioceseAndParishUsersData]`, `[Diocese].[GetDioceseSupportData]` -> `ParishAcutis.usp_Diocese_Manage` ActionIds 5 / 4, 1 / 2, 3, 7, 6; `[acutis].[UpdateDioceseClosedHistory]` Dropped (DEC-9).
3. **Pages and routes.** `/diocese-details` -> `/diocese-details` (`DioceseListPage`), `/add-diocese-details/:id` -> `/diocese-details/new` and `/diocese-details/:id` (`DioceseFormPage`), `/diocese-users/:id` -> `/diocese-details/:id/users` (`DioceseUsersPage`); all lazy, behind the Diocese feature (`useFeatureAccess('/diocese-details')` hides Add, Save and Delete for Read Only); `diocese-details` left `PENDING_PATHS`.
4. **Fields and validations.** Legacy form against the validator: code max 50 -> **20** (column; existing codes need 13), name 250, motto 100 -> **50** (column), address 255, city 28 -> **50** (column), zip US pattern (now US only, max 10), mobile and landline at least 10 digits, fax digits max 15, website URL, e-mail 255, start / establishment dates not in the future and establishment not before start, administrator names 50 letters only -> **100, any characters** (defect F-11), administrator e-mail 255 (legacy column 50, defect F-1 fixed), password policy with every special character accepted (defect F-2), "Temporarily closed" switch kept; logo PNG / JPEG by signature, 1 MB, enforced on the server (S-7).
5. **Grids and filters.** List columns code, name, start and establishment dates, mobile, address kept; added e-mail, closed flag and `inUse`; search and sort on the server (prefix); users grid without the password column and without "Disabled" (no equivalent: `isActive` and `isLocked`).
6. **Messages.** "Saved successfully" / "Diocese Code already exists" / "User email already exists" / "Deleted successfully" / "Something went wrong" -> "Saved Successfully." / "A Diocese With This Code Already Exists." / "A Diocese With This Name Already Exists." / "A User With This Email Already Exists." / "Deleted Successfully." / "This Diocese Cannot Be Deleted Because It Still Has Parishes, Vicariates, Mission Parishes Or Users." / "A Password Is Required To Create The Administrator Account Of This Diocese." plus the standard texts.
7. **Permissions.** None in the legacy (S-1); now the Diocese feature (3) with Read Only / Read/Write, tested.
8. **Side effects.** Logo files under the service `Doc_BasePath` (`Dioceses/Logos`), removed on replace, remove, delete and failed save; closed history and the SSO / EDV triggers not reproduced (D4); sign-in-as Deferred.
9. **Quality.** Build 0 / 0; no private methods; XML comments; no `inheritdoc`; DTO and result inheritance; ActionIds 1 to 8 in order from `DefaultNumber`; Title Case; queries static and indexed.
10. **Docs.** `PHASE.md`, `LOG.md`, this file, `API-CONTRACT.md`, `PHASES.md`, `MAPPING.md`, the ParishAcutis and Platform notes (backend and database), the Diocese database note, the script README. `SUMMARY.md` stays for the coordinator.

### 4.1 Coverage check of the legacy pages (frontend), every difference

Fields and validations (form, inventory B 3.2): Basic Information (logo, Id, Diocese Name, Motto, Start Date, Establishment Date), Address Details (Address Line 1 / 2, City, Country, State, Zip Code), Contact (Mobile Number, Phone (Landline), Diocese Email, Fax, Website), User Account (First Name, Last Name, Gender, Email, Password, Confirm Password) and the "Temporarily Closed" switch are all present with the legacy labels (Title Case, F-12). Differences:

| # | Legacy | New | Why |
|---|---|---|---|
| 1 | Id max 50, motto max 100, city max 28, zip `maxLength` 9 with a 10-character mask | code 20, motto 50, city 50, zip 10 | the limits are the columns (backend; inventory B F-1, F-26) |
| 2 | Administrator first / last name: letters only, max 50 | any characters, max 100 | defect F-11 fixed (the validator is authoritative) |
| 3 | Administrator e-mail 255 in the form, 50 in the database | 255 | defect F-1 fixed |
| 4 | Password regex allowed only `@$!%*?&`; the message promised `#` | any special character, 8 to 40 | defect F-2 fixed |
| 5 | Edit form filled with the decrypted password | never returned; "New Password" / "Confirm New Password", empty keeps the password | B S-2, S-5 |
| 6 | State list of every country (not filtered) | only the states of the chosen country, shown and required only for a country with states | defect F-31 |
| 7 | Phone and zip input masks (`(000) 000-0000`, `00000-0000`); fax key filter | plain inputs with the validator's rules and texts; the fax shows a message when it has a non-digit | masks are a shared-component change (F-15); the server stores the text as typed |
| 8 | "Id" disabled when the signed-in user has a diocese | always editable (Acutis administrators only) | the Acutis portal has no diocese-bound user (contract) |
| 9 | Dates: JavaScript `Date` sent as UTC (day shift) | native date input, `yyyy-MM-dd` text, no time zone | defect F-10 |
| 10 | Required errors all read "X is required." | the field's own message from the validator text | F-11 |
| 11 | Toasts built in the browser; nothing for status 0 / 404 | the API's `statusMessage` unchanged under "Diocese Details" / "Diocese Users"; a refused save shows in the form (409 / 422 / 403 / 404); a failed load shows an alert | F-11 |
| 12 | Save redirected to the list after 1 s | immediately after the toast | no timer needed |
| 13 | Cancel = `navigate(-1)` | Cancel goes to the list | stable when the form was opened by a link |
| 14 | Logo: any type could be posted, shown from the static folder | PNG / JPEG, 1 MB (client check, server authoritative); shown through the authorised `GetLogo` blob; "Remove Logo" / "Keep Logo" on an edit | S-7 |
| 15 | Hidden fields `bishopId`, `bishopSecretaryId` read and not sent | not in the form (the API never touches them) | dead code, F-27 |

List (3.1): the columns Id (`code`), Diocese Name, Start Date, Establishment Date, Mobile, Address (address 1, 2, city) are kept. Differences: (16) dates read "15 Jan 1950" instead of SQL `MM/dd/yyyy` text, and Id, Diocese Name, Start Date and Establishment Date sort on the server (keys `code`, `name`, `startedOn`, `establishedOn`); (17) Email and a Closed / Open badge added; (18) the name is not a link to the users, the row menu has Edit (View for Read Only), Users and Delete instead of the pinned Edit / Delete / Sign-In icons, and no row click opens a record (a click on the row menu bubbles to the row in the shared `DataTable`, see `LOG.md`); (19) Delete is disabled by the server's `inUse` flag (parishes, vicariates, mission parishes or other users, deleted rows ignored) and a confirm dialog "Delete Diocese" asks first; the user id is never sent; (20) Sign-In (sign in as the diocese administrator) is not built (Deferred, phase 7); (21) search is a prefix match on code or name on the server, paging and sorting on the server (the legacy loaded the whole list); (22) the closed filter of the API has no control (the legacy had none); (23) no Excel / PDF export: the shared grid exports the page as CSV; the list is requested once after a delete (the legacy requested it twice).

Users (3.3): Name (`lastName, firstName`), Role, Email, Active, Locked are kept. Differences: (24) the Password column and the password in the exports are gone (S-2), the legacy "Disabled" column has no equivalent (the API sends `isActive` and `isLocked`), an Administrator column was added; (25) no Sign-In button (Deferred); (26) paged, searched and sorted on the server, with its own query key (no stale rows of the Parish users page), and an error shows an alert instead of a white screen (defect F-13); (27) the diocese name is shown under the title and a Back To Diocese Details button replaces the back arrow.

Messages: "Saved successfully" -> "Saved Successfully."; "Diocese Code already exists" -> "A Diocese With This Code Already Exists." (and the name and e-mail texts); "User email already exists" -> "A User With This Email Already Exists."; "Deleted successfully" -> "Deleted Successfully."; "Something went wrong" -> "An Internal Server Error Occurred."; new: the 422 texts, "No Record Found.", the delete refusal. Permissions: none in the legacy; now Read Only sees the list, the records and the users and has no Add, Save or Delete.

## 5. Defects found (and fixed in this phase)

1. The list "InUse" flag written as three `EXISTS` joined by `OR` scanned `dbo.UserAccount` (31,985 reads, 1.9 s for a page of 20); and as `OUTER APPLY (TOP 1)` the optimizer still chose a clustered scan per row (row goal); fixed with `FORCESEEK` (script 032).
2. The default sort "name" sorted all 100,000 rows because `UX_Diocese_Name` is unique and cannot deliver the order (Name, Id); new non-unique covering index (script 031). The name search then took 349 ms with a key look-up per row; the list indexes now INCLUDE the columns of the other predicates.
3. e2e script mistakes fixed while writing it: JSON escapes `+` as `+` so the 400 messages are compared from the parsed `errors`; indexes of the Diocese sign-in row; a wrong expected order for the code sort.
4. Observed in other code: the Diocese portal's own profile update does not check the diocese name, so a duplicate name typed there now fails at `UX_Diocese_Name` (HTTP 500 in that service). Not fixed (outside this phase).

## 6. Result

Database and backend: **Tested** (build 0 / 0, 55 + 142 new unit tests, 54 / 54 end-to-end cases directly and through the gateway, plans checked on 100,000 rows, Diocese service tests green). Frontend: **Tested (mock mode + API contract)**: `npm run check` passes (243 tests, 69 new), the pages follow `API-CONTRACT.md`; not run against the live API (FE-5) and not clicked through in a browser; the owner's click-through (UI-7) is **Not Run**, so the phase is not closed.

## Addendum 2026-11-10: frontend rework

**Frontend rework (2026-11-10).** On the owner's instruction the frontend tests and the feature mock files created in this phase were deleted, and the module was rebuilt to `frontend-standards` F-1 to F-27 (feature layout with `types`, `validators`, `utils`, `services`, `hooks`, `routes/index.tsx`, `index.ts`; limits as validator constants; shared converters and hooks; stable ids; Cancel then Save; routes `/add-x`, `/edit-x` with the id in `location.state`; `//#region` blocks; title-only page header). Test counts, mock files and route names quoted above for the frontend are superseded; `npm run check` passes (zero warnings) in the app; the browser click-through is still open. See `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md` and `.claude/architecture/ParishAcutis/frontend/SKILL.md`.

## Addendum 2026-11-10: country without states

Case **API-2.10** (Required: Yes): a diocese of a country WITHOUT states (country 3) saves without a state (201, `StateId` NULL in the table), the update keeps it (200) and `GetDiocese` answers a null `stateId`; a state of another country given with it answers 422 "The Selected State Does Not Belong To The Country."; the case deletes the diocese again. Result: **Pass**; the script is now 55 cases, **55 / 55 direct and 55 / 55 through the gateway** (development database, 2026-11-10). The case adds no code: the Diocese procedure and validator already had the rule (see LOG). The first runs failed only `DB-1.2` on a timing of the "users role" sort (see LOG), fixed by refreshing the statistics of `dbo.Role`.

## 7. Re-run of `e2e-phase3.ps1` on the current model (2026-11-12)

The script of the first runs was stale after the owner decisions of scripts 050 (passwords reversibly encrypted as `PasswordEncrypted`, no hash) and 051 (Acutis users and roles in `ParishAcutis.UserDetails` and `ParishAcutis.Role`, roles 1 to 5; the Diocese and Parish portal accounts stay in `dbo.UserDetails`). It was brought to the current model: see the LOG entry of 2026-11-12 for the list. Two expectations were stale because of owner decision 051 (not product defects): API-3.1 and API-4.5 used an Acutis account as an example of an administrator e-mail that is "already taken" (409); since script 051 an Acutis user and a Diocese account may share an e-mail (each portal has its own logins), so both cases now use accounts of `dbo.UserDetails` created by the script. The first run of the fixed script gave 54 / 55 (API-4.5 only), the second 55 / 55.

| Item | Result |
|---|---|
| Script | `e2e-phase3.ps1`, direct on `http://localhost:5081/api/v1` (the script starts the Diocese API on port 5083 for the Diocese portal sign-in cases and stops it again), development database `optionccom_parish` |
| Date | 2026-11-12 |
| Result | **55 cases, 55 passed, 0 failed** (SUMMARY.md said 54: it was written before case API-2.10; corrected to 55) |
| Cleanup | no leftover row (no `@e2e.catholicconnect.local` account in `ParishAcutis.UserDetails` or `dbo.UserDetails`, no "E2E" diocese, rights rows unchanged, no logo file, port 5083 free) |
| Defects | none in the product (section 5 unchanged) |
