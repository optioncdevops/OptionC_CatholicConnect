# Phase 1 - test plan and results

Backend part (database, API, unit tests, end-to-end script) built and run on 2026-11-09. The frontend part (section 7) was built the same day: its automated tests and `npm run check` were run; the browser cases (`UI-9.x`) stay `Not Run` for the owner. `Required` = must pass before the phase closes.

## 1. Scope and environment

Items 1.1 to 1.7 of `Doc/Migration/ParishAcutis/MAPPING.md`, backend part. Environment: development database `optionccom_parish` (connection string in the ParishAcutis API user-secrets, never in a file), the ParishAcutis API on 5081 (`--launch-profile http --no-build`) and once more through the gateway 5080 (API with the `https` profile), file folder `D:\CatholicConnectData\ParishAcutis\` (`ApplicationFilePath:Doc_BasePath`). The end-to-end script creates its own temporary fictional accounts (`@e2e.catholicconnect.local`) and removes everything in a `finally` block (checked after both runs: 0 temporary accounts, 0 profiles, 0 photo files, the real administrator active again, the temporary rights removed).

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| Full solution build | `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`) | 0 errors, 0 warnings |
| Full solution tests | `dotnet test CatholicConnect.slnx --no-build` | all pass |
| ParishAcutis Application tests | same | `Passed!  - Failed: 0, Passed: 84, Skipped: 0, Total: 84` (was 29: +55: `UserServiceTests` 48 incl. theories, `LookupServiceTests` 7) |
| ParishAcutis API tests | same | `Passed!  - Failed: 0, Passed: 176, Skipped: 0, Total: 176` (was 47: +129: `UserControllerTests`, `LookupControllerTests`, `UserValidatorTests`, `UserAccessTests`) |
| Core tests (shared) | same | `Passed!  - Failed: 0, Passed: 230, Skipped: 0, Total: 230` (was 226: +4 `BaseController.ApiFileResultArgs`) |
| Other projects (unchanged) | same | Diocese 125 + 132, Unified 600, Gateway 85, DPCommon 2, EDCommon 2, five skeleton API tests 1 each |
| `parish-acutis` | `npm run check` (from `Source/Frontend/parish-acutis`) | `Test Files  18 passed (18)`, `Tests  112 passed (112)` (was 41: +71), typecheck and ESLint with zero warnings, production build ok (section 7) |

## 3. Cases

Database (`DB`), API through the running service (`API`, run by `e2e-phase1.ps1`: **73 cases, 73 PASS** directly on 5081, and again **73 / 73 PASS** through the gateway on 5080), browser (`UI`).

| Id | Req | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 022 to 025 apply twice | exit 0 both times | `sqlcmd -C -I -b -i` run twice per script, 8 runs, exit 0 each (one syntax error in 023 on the first attempt, see Defects) | Pass |
| DB-2 | Yes | List plan on 100,000 Acutis users (rows inserted in a transaction and rolled back) | page read by an ordered index scan or seek, no sort, no key look-up storm, total count in the same call | see section 3.1; every sort and search page reads in under 100 ms except sort by role (about 230 ms); rolled back: 0 test rows left (`UsersLeft` = 3 = the rows before) | Pass (one note) |
| DB-3 | Yes | Row-level checks of `usp_User_Manage` (each ActionId: success, not found, duplicate, invalid) | results as the script header says | insert 100020 (status 0 honoured, flag 1, diocese NULL, CreatedBy 9); duplicate -1; role 6 -> -2; no state -> -5; state of another country -> -4; update 1 with the previous photo returned, password hash / CreatedBy untouched, UpdatedBy 9; delete last admin -6; delete self -7; delete 1 (previous photo returned); delete again 0; roles 5 rows; list 1 row | Pass |
| API-3.1 to 3.9 | Yes | Anonymous 401; a role without the User Details right gets 403 on every User action (also GetPhoto, SaveUser, UpdateUser, DeleteUser) and nothing is created; **Read Only reads (200) and cannot write (403)**; **Read/Write reads, creates, deletes**; lookups need only a token; the 403 message | 401 / 403 / 200 as listed | all PASS (9 cases). **This closes phase 0 case API-28** (guarded controller, end to end) | Pass |
| API-4.1 to 4.26 | Yes | Create (201 "Saved Successfully.", values saved, CreatedBy = signed-in user, forged `createdBy` / `dioceseId` / flags ignored, only a PBKDF2 hash stored, signs in), get (no password / hash / file name), duplicate e-mail 409 (also other letter case), role / country / state rules 422, 24 invalid forms 400 with the field message, exact column lengths accepted, JSON body refused, update 200 "Updated Successfully." changing only the form columns, duplicate e-mail on update 409, unknown id 404, delete 200 "Deleted Successfully." (soft), delete again 404, e-mail reusable, photo removed on delete | as listed | all PASS (26 cases) | Pass |
| API-5.1 to 5.5 | Yes | Delete guards: self 409; an administrator can be deleted while another remains; the last active Acutis Admin cannot be deleted, deactivated or given another role (409, unchanged in the database); he can still edit his own data | 409 / 200 | all PASS (5 cases) | Pass |
| API-6.1, 6.2 | Yes | Status honoured on create (Inactive created Inactive, cannot sign in: 403) and on update | as listed | PASS (2) | Pass |
| API-7.1 to 7.12 | Yes | Photo: valid PNG stored under `Doc_BasePath\Users\Photos` with a generated name; `GetPhoto` returns `image/png` with `nosniff`; 404 without photo / unknown user; 8 bad files (text renamed .png, executable renamed .png, PNG content as .exe / .svg / .jpg, SVG text as .png, empty file, 1 MB + 1 byte) all 400 with the photo message and nothing created; exactly 1 MB accepted; a client name `..\..\evil.png` never used; replacing removes the old file and returns `image/jpeg`; a bad photo on update keeps the old one; `removePhoto` clears it and deletes the file | as listed | all PASS (12 cases) | Pass |
| API-8.1 to 8.12 | Yes | List: paging (3 per page, totalCount = database count, page 2 different rows), page size 0 / 101, page 0, `sortBy` with SQL characters and a 101-character search each 400, size 100 accepted, unknown `sortBy` ignored, sort by name / email / role / status ascending and descending, prefix search by e-mail, last name, first name (and "ve" finds nobody: prefix, not contains), no password in a row, work phone shown, only Acutis users listed | as listed | all PASS (12 cases) | Pass |
| API-L1, L2, R1 | Yes | `GetCountries` (230+, US has states, St. Maartens none), `GetStates` (56 / 13 / empty / empty), `GetRoles` = 36 to 40 only | as listed | PASS (3) | Pass |
| API-9.1 to 9.3 | Yes | Every message sent is Title Case with a period; no password, hash or typed password in any answer of the run; Swagger list answers | as listed | PASS (3) | Pass |
| UI-9 | Yes | User list, form, delete, profile, change password in the browser | owner click-through | frontend built (section 7); the click-through cases `UI-9.1` to `UI-9.12` are listed there | Not Run |

### 3.1 Plan check on 100,000 Acutis users (case DB-2)

Seeded inside a transaction (100,000 accounts with the Acutis flag, role 36 to 40, status mixed, plus 100,000 profiles), `UPDATE STATISTICS`, `SET STATISTICS IO, TIME, PROFILE ON`, then rolled back (the 3 original accounts remain). Script `022` has the three name / first name / e-mail indexes, `025` the narrow status index. Reads are logical reads of `dbo.UserAccount`; times are the elapsed time of the whole procedure call (page + count) under `STATISTICS PROFILE`, which adds overhead.

| Call | Page selection | Count | Whole call |
|---|---|---|---|
| default (name, page 1) | `IX_UserAccount_AcutisName` ordered scan, 3 reads, no sort | `IX_UserAccount_AcutisStatus` scan, 139 reads | 60 ms |
| name descending, page 5000 | same index scanned backwards past 49,990 rows (deep OFFSET), 1,054 reads | 139 reads | 73 ms |
| search "Last19" (5,501 matches) | ordered index scan with the OR predicate, 1,101 reads | `IX_UserAccount_AcutisName` scan, 2,130 reads (3 columns searched) | 162 ms |
| search "plan123" (e-mail prefix) | three index seeks (`AcutisName`, `AcutisFirstName`, `AcutisEmail`) + distinct + TopN, 13 reads | same seeks, 13 reads | 41 ms |
| sort email | `IX_UserAccount_AcutisEmail` ordered scan, 3 reads | 139 reads | 56 ms |
| sort status descending | `IX_UserAccount_AcutisStatus` ordered backward scan, 2 reads | 139 reads | 51 ms |
| sort role | hash join with `dbo.Role` over the clustered index + TopN sort (2,128 reads) | 139 reads | 283 ms |
| get by id | clustered seeks (user, role, profile), 3 + 3 reads | - | under 1 ms |

Before script 025 the count read the clustered index (2,128 reads, about 47 ms) and sort by status scanned and sorted the whole table (about 215 ms); the narrow index fixed both. **Note:** sort by role at 100,000 users is about 280 ms (above the 200 ms target) because the role name is not an index key; the real volume is a handful of users (5 in the legacy system), so no further index was added. Rows per page and counts were checked in the output; no implicit-conversion warning appeared.

## 4. Coverage check (skill section 11)

1. **Endpoints.** Legacy calls of the pages of the phase (searched in `Frontend/optionc-acutis/src/pages/userDetails` and the Redux files): `UserDetails/GetUserDetails` (E5) -> `User/GetUsers`; `UserDetails/SaveUserDetails` (E6, create and edit) -> `User/SaveUser` + `User/UpdateUser`; `UserDetails/GetUserDetailsById` (E7) -> `User/GetUser`; `UserDetails/DeleteUserDetails` (E8) -> `User/DeleteUser`; `Common/GetCountryDetails` (E12) -> `Lookup/GetCountries`; `Common/GetStateDetailsById` (E13) -> `Lookup/GetStates`. New, not in the legacy: `User/GetRoles` (the legacy hard-coded the roles in three places), `User/GetPhoto` (the legacy served the file from a public folder). E-C11 to E-C14 (`Common/GetStateDetails`, `GetParishBydioceseId`, `GetMissionParishByparishId`, `GetCommunitiesById`) are Dropped (MAPPING 1.7). Items 1.5 (profile and change password) use the phase 0 calls.
2. **Procedures.** `[dbo].[ManageAcutisUserDetails]` (ActionIds 1, 3, 4; 2 unused) and `[dbo].[GetAcutisUserDetails]` -> `ParishAcutis.usp_User_Manage` ActionIds 1 to 7; `[dbo].[GetCountryDetails]`, `[dbo].[GetStateDetailsById]` -> `ParishAcutis.usp_Lookup_Manage` 1 and 2. No other legacy procedure is reachable from these pages.
3. **Pages and routes.** `/user-details`, `/add-user-details[/:userId]`, `/user-profile` -> frontend agent (routes in MAPPING 1.1 to 1.5).
4. **Fields and validations** (legacy form vs `UserBaseDTOValidator`; differences): first / last name max 100 (legacy UI 50; the column is 100); the "letters only" key filter was client-only and is not enforced on the server (names such as O'Brien); middle name optional, max 50; gender required 0 / 1; home phone optional but now needs 10 digits when given (legacy: no check, F-2.10); mobile and work phone required, at least 10 digits, max 20 (legacy columns 15); address lines 150 (legacy column 50, F-2.4); city 50 (legacy UI 25); state required only when the country has states and must belong to the country (legacy: always required, `varchar(2)` held an id, F-2.9); zip: the United States format only for the United States (legacy applied it to every country); e-mail 255 and unique on create **and update** (legacy: 50 and none on update); password only on create, 8 to 40 with upper, lower, digit and special character (legacy message and regex disagreed, F-1.5; maximum 50 vs 40 at sign-in), confirm password; role must be an Acutis role from the API (not hard-coded); status honoured on create; photo PNG / JPEG by content and extension, 1 MB, checked on the server (legacy: browser only, S-12).
5. **Grids and filters.** Columns Name, Email, Phone, Role, Status, row actions Edit / Delete (frontend). Added: server paging, prefix search, sort. Excel / PDF export buttons of the legacy grid: not in this phase (not listed in MAPPING; frontend agent decides, default Dropped with the other `CommonDataTable` extras).
6. **Messages and statuses.** "Saved successfully" -> "Saved Successfully."; "Deleted successfully" -> "Deleted Successfully."; "Email already exists" -> "A User With This Email Already Exists."; "Unable to save" -> "Failed To Save Record." (only for an unmapped outcome) and "An Internal Server Error Occurred."; the image warnings -> "Photo Must Be 1 MB Or Smaller." / "Photo Must Be A PNG Or JPEG Image."; "Please fix the following errors" -> the 400 `errors[]` of the API.
7. **Permissions.** The legacy had no server check (S-1). New: `[Authorize]` + `[FeatureAccess(UserDetails)]`, re-read from the database on every request; tested for no token, no right, Read Only, Read/Write (API-3).
8. **Side effects.** Photo file (stored under `Doc_BasePath\Users\Photos`, removed on replace / remove / delete, cleaned when the save fails); the legacy second save call, the password in the answers and the creator replaced on edit are gone. No mail, no trigger.
9. **Quality.** Build 0 / 0; `grep inheritdoc` empty; no private method in the ParishAcutis projects (checked with the skill 0.17 pattern); XML comments on every member; DTOs and results inherit; messages Title Case; no secret in any new file (search for `Password=`, `Pwd=`, `Bearer `, the server name, hashes: nothing).
10. **Docs.** `PHASE.md`, `LOG.md`, `SUMMARY.md`, `API-CONTRACT.md`, `PHASES.md`, `MAPPING.md`, the architecture notes in both places, the script README and phase 0 `TEST.md` updated.

## 5. Defects found (and fixed)

| # | Found by | Defect | Fix |
|---|---|---|---|
| 1 | DB apply | `THROW` after an `END` without a semicolon: syntax error in script 023 (twice) | `END;` before the re-throw; both runs of the corrected script exit 0 |
| 2 | Validator test | An empty zip with country 1 gave two messages (required and format) | the format rule applies only when a zip was typed |
| 3 | Plan check | The total count and the status sort scanned the clustered index (2,128 reads) | script 025, narrow filtered index `IX_UserAccount_AcutisStatus` (139 reads) |
| 4 | e2e API-4.13 (first run) | An empty field of a multipart form is read as null, and the framework answered "The FirstName field is required." before the validator, so the catalog text was lost | `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true` in the ParishAcutis `ServiceExtension`; the 24 invalid forms now return the catalog messages |
| 5 | e2e API-8.8 (first run) | The test itself overwrote the names in later updates | test fixed (names passed again); not a product defect |

## 6. Result

Backend, database and end-to-end: all Required cases `Pass` (DB-1 to DB-3, API-3 to API-9, 73 / 73 e2e cases twice). Frontend: `npm run check` passes (112 tests), the pages were exercised in mock mode by component tests; they were **not** run against the real API from the browser, and `UI-9.x` is `Not Run` (the browser click-through is for the owner). The phase stays at **Testing**.

## 7. Frontend (app `parish-acutis`, built 2026-11-09)

Built on the contract in `API-CONTRACT.md`. No browser and no running API were used by the frontend agent (the API port may be in use by another agent): the checks below are the automated tests and the component tests in mock mode. Mock mode answers with the status codes and texts of the API (`mocks/users.ts`, `mocks/lookups.ts`), so the mock tests prove the pages and services against the **contract**, not against the live API.

### 7.1 Automated tests

| File | What it proves | Tests |
|---|---|---|
| `src/app/services/userService.test.ts` | list (default order, page size, total count, prefix search, sort by email / status), get, roles, photo as an image and 404 without one, add 201 "Saved Successfully." + duplicate e-mail 409 (also another letter case), update "Updated Successfully." + 404 + duplicate 409, photo kept / removed, delete "Deleted Successfully." + 404, delete self 409, last active administrator 409 (delete, deactivate, re-role), `toUserFormData` (no empty value, booleans, file part) | 16 |
| `src/app/services/lookupService.test.ts` | countries (United States first, `hasStates`), states of a country, empty list with 200 for a country without states, session of the signed-in user, change password 422 "The Current Password Is Incorrect." then 200 "Password Changed Successfully." | 4 |
| `src/modules/users/schema.test.ts` | every rule of `UserDTOValidator` with the API's text (29 refusal cases), US zip only for the United States, state required only when the country has states, no password rules on an edit, mapping form <-> API body | 37 |
| `src/modules/profile/schema.test.ts` | every rule of `ChangePasswordDTOValidator` with the API's text, the legacy same-password hint | 10 |
| `src/modules/users/pages/UserPages.test.tsx` | list page renders the first page, status badge, Add User; empty add form shows the refusals and the State field; edit form is filled from the record, has no password fields, shows the photo preview and Remove Photo | 3 |
| `src/modules/profile/pages/ProfilePage.test.tsx` | read-only name / e-mail / role; empty form refusals; a wrong current password shows the API text above the form | 1 |
| Whole app | `npm run check`: `tsc -b`, `eslint . --max-warnings 0`, `vitest run`, `vite build` | `Test Files  18 passed (18)`, `Tests  112 passed (112)` |

### 7.2 Browser cases (owner)

Run the API with the `https` profile and the gateway, `VITE_DATA_SOURCE=api` in `.env.development.local`, `npm run dev` (port 5181), sign in with the Acutis administrator.

| Id | Req | Case | Expected | Status |
|---|---|---|---|---|
| UI-9.1 | Yes | Open User Details from the sidebar | list of Acutis users, spinner on the table while loading, Name as "Last, First", Status badge, Add User button | Not Run |
| UI-9.2 | Yes | Search, sort by Name / Email / Role / Status, page size and next page | server paging (the network call carries `pageNumber`, `pageSize`, `search`, `sortBy`, `sortDescending`); a search matches the start of a name or e-mail | Not Run |
| UI-9.3 | Yes | Add a user with every field and a PNG photo | toast "Add User Details" / "Saved Successfully.", back to the list, the new user is listed | Not Run |
| UI-9.4 | Yes | Add with empty fields, a short phone, a bad zip, a weak password | the zod messages of 7.1 appear under the fields; a server refusal (for example a duplicate e-mail) shows in the red box above the form with the API text | Not Run |
| UI-9.5 | Yes | Change the country: a country with states shows State (required), one without hides it; a US zip is checked, another country takes free text | as described | Not Run |
| UI-9.6 | Yes | Photo: a 2 MB file, a text file renamed .png | refused (client text from the upload box, the server text if it gets through) | Not Run |
| UI-9.7 | Yes | Edit a user: values loaded, no password fields, photo shown, Remove Photo, replace photo, Save Changes | toast "Edit User Details" / "Updated Successfully."; the photo changes | Not Run |
| UI-9.8 | Yes | Delete a user (confirm dialog) | toast "User Details" / "Deleted Successfully."; the list refetches | Not Run |
| UI-9.9 | Yes | Delete yourself, delete or deactivate the last active administrator | 409 toast (warning) with the API text; nothing changes | Not Run |
| UI-9.10 | Yes | Sign in as a Read Only role (rights set in the database) | no Add User button, no row actions, no row click; the API still answers 403 to a forced call | Not Run |
| UI-9.11 | Yes | Profile (`/profile`, "My Profile" on the dashboard): name, e-mail, role | read-only values of the session | Not Run |
| UI-9.12 | Yes | Change password: wrong current password; weak new password; correct change; sign out and in with the new one | 422 text above the form; zod messages; toast "Change Password" / "Password Changed Successfully."; sign-in works | Not Run |

### 7.3 Coverage check, frontend (skill section 11, items 3 to 5): legacy form, grid and profile against the new pages

Source: inventory A 1.4, 2.1, 2.2. Every difference is listed; "API" = the validator or procedure of phase 1 decides.

**Form fields and validations**

| Legacy field (rule) | New field (rule) | Difference |
|---|---|---|
| Upload Image: PNG / JPEG / JPG, at most 1,024 KB, checked in the browser only; delete icon | Upload Image (shared `FileUpload`): PNG / JPG / JPEG, 1 MB, client preview; the server re-checks type by content and size | Server check added; the saved photo is shown from `GetPhoto`; Remove Photo (new, `removePhoto`) |
| First Name: required, 50, letters only | First Name: required, 100 | Maximum 100 (column size); the letters-only key filter is **not** carried (the API does not enforce it; names such as O'Brien) |
| Middle Name: optional, 50, letters only | Middle Name: optional, 50 | Letters-only filter dropped |
| Last Name: required, 50, letters only | Last Name: required, 100 | as First Name |
| Gender: required, Male 0 / Female 1 | Gender: required radio, no default | same values |
| Home Phone: optional, mask `(000) 000-0000` | Home Phone: optional; if given 10+ digits, only digits and `+ ( ) - .` and spaces, 20 | **Mask dropped** (the API accepts international numbers); a placeholder shows the US format |
| Mobile Number / Work Phone: required, 10+ digits, mask | same, no mask, 20 | mask dropped; length 20 (legacy column 15) |
| Address Line 1: required, 150; Line 2: optional, 150 | same | none |
| City: required, 25, letters only on key press | City: required, 50 | 50 (column), letters filter dropped |
| State: always required, list for the country (legacy held an id in `varchar(2)`) | State: shown and required only when the country has states (`hasStates`); cleared when the country changes | rule fix (A F-2.9) |
| Zip Code: required, `^\d{5}(-\d{4})?$` for every country | required, max 20; the US pattern only for the United States (id 1) | other countries free text |
| Country: required, default 1 | Country: required searchable select from `GetCountries` (about 230), default United States | none beyond the list size |
| Email: required, valid, 255 | same (255); unique among live users on create **and update** (409 text from the API) | uniqueness on update is new |
| Password (create only): required, 8+, regex with `@$!%*?&` only, max 50 | 8 to 40, upper + lower + digit + any non-alphanumeric character (as the API); show / hide toggle | rule fix (A F-1.5); edit has no password fields (as legacy) |
| Confirm Password (create only) | same, text "Password And Confirm Password Do Not Match." | none |
| User Role: required, hard-coded list 1 to 5 | User Role: required select from `GetRoles` (36 to 40) | no hard-coded list |
| Status: radio, Active default; ignored on create by the legacy procedure | Status radio, Active default; honoured on create and update | fix (A F-2.1) |
| Save / Cancel; "Please fix the following errors" toast listing "{label} is required." | Save (Add) / Save Changes (Edit) / Cancel; each message under its field; a server refusal in the form alert; toast = page title + the API's message | messages are the API's texts, Title Case |
| Edit route `/add-user-details/<base64 id>` | `/user-details/:id` (plain id), `/user-details/new` | routes renamed |

**Grid (`/user-details`)**

| Legacy | New | Difference |
|---|---|---|
| Columns Name ("Last, First"), Email, Phone (office), Role, Status | the same five columns | none |
| All rows fetched, searched / sorted / paged in the browser, search over every column | server paging, sort on Name / Email / Role / Status, search by the **start** of last name, first name or e-mail (debounced) | Phone is not sortable (no API sort key); search is prefix, not "contains" |
| Edit and Delete buttons per row (never disabled in practice, `IsReferred`) | "..." row menu with Edit and Delete (only with Read/Write), row click opens Edit; Delete asks "Delete User" | none |
| Delete: confirm, then "Deleted successfully", always "success" | confirm, then toast with the API message (409 for yourself / last administrator) | guards from the API |
| Add User button | Add User button (Read/Write only) | hidden for a Read Only role |
| Excel and PDF export of the grid | CSV export of the page on screen (shared `DataTable`) | **Excel / PDF dropped** (default of the inventory for the `CommonDataTable` extras); CSV is the current page only |
| Status text | Status badge Active / Inactive | none |

**Profile (`/user-profile` -> `/profile`)**

| Legacy | New | Difference |
|---|---|---|
| Photo, full name, role | initials avatar, full name, e-mail, role (from `GetSession`, stored session while loading) | **no photo** on the profile page: `GetPhoto` needs the User Details right, so a user without it could not read even his own photo (phase 1 decision 8) |
| Contact Information panel: first / middle / last name, gender, mobile, office phone, address, city, state, country, e-mail | not shown | the session carries none of it; a user with the User Details right sees it in the edit form. Gap for the owner: a "my profile" endpoint (read-only) would restore the panel |
| Change Password: current, new, confirm; regex with a fixed special-character set; min 8, max 40; warning when equal to the current password | same fields; API rules and texts; the equal-password warning stays a **client-only** preview | the API did **not** refuse a new password equal to the current one in phase 1 (the legacy procedure did, -99); fixed in phase 5: 422 "The New Password Must Be Different From The Current Password." (`phase-5-user-rights/e2e-phase5.ps1` API-7.x) |
| Reached from the header menu "Profile" | "My Profile" button on the dashboard and the address `/profile` | the account menu is shared layout code (all six apps); no Profile entry was added to it |

Result of the coverage check: no legacy field, grid column or validation was lost without a row above; the open points for the owner are the dropped Excel / PDF export, the missing photo and contact panel on the profile page, and the unenforced "new password must differ" rule.

## Addendum 2026-11-10: frontend rework

**Frontend rework (2026-11-10).** On the owner's instruction the frontend tests and the feature mock files created in this phase were deleted, and the module was rebuilt to `frontend-standards` F-1 to F-27 (feature layout with `types`, `validators`, `utils`, `services`, `hooks`, `routes/index.tsx`, `index.ts`; limits as validator constants; shared converters and hooks; stable ids; Cancel then Save; routes `/add-x`, `/edit-x` with the id in `location.state`; `//#region` blocks; title-only page header). Test counts, mock files and route names quoted above for the frontend are superseded; `npm run check` passes (zero warnings) in the app; the browser click-through is still open. See `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md` and `.claude/architecture/ParishAcutis/frontend/SKILL.md`.

## 8. Re-run of `e2e-phase1.ps1` on the current model (2026-11-12)

The script of the first runs was stale after the owner decisions of scripts 050 (passwords reversibly encrypted as `PasswordEncrypted`, no hash) and 051 (Acutis users and roles in `ParishAcutis.UserDetails` and `ParishAcutis.Role`, roles 1 to 5 instead of 36 to 40, profile and photo name in the same table, no portal flag, no `ParishAcutis.UserProfile`). It was brought to the current model (stale expectations only; no product defect): see the LOG entry of 2026-11-12 for the list.

| Item | Result |
|---|---|
| Script | `e2e-phase1.ps1`, direct on `http://localhost:5081/api/v1`, development database `optionccom_parish` |
| Date | 2026-11-12 |
| Result | **73 cases, 73 passed, 0 failed** (same ids and intent; the count equals SUMMARY.md). First run 72 / 73: API-4.4 still expected the old default role 37 (stale expectation, script fixed) |
| Cleanup | no leftover row (no `@e2e.catholicconnect.local` account in `ParishAcutis.UserDetails` or `dbo.UserDetails`, rights rows unchanged, no photo file left) |
| Defects | none in the product (section 5 unchanged) |
