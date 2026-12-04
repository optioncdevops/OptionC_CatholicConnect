# Phase 11 - tests (steps 1 to 5)

## 1. Scope and environment

Steps 1 (second connection), 2 (Organizations list and read by id) and 3 (add, edit and access rights) of phase 11, 2026-11-26. Database checks on the development `optionccom_ed` (106 organisations); the end-to-end script starts the ParishAcutis API on port 5091 with both connection strings taken from the shell (never from a file), creates temporary fictional accounts and removes them afterwards (since step 3 also the test organisation and its Admin in `optionccom_ed`); since step 3 it can run an already built API dll from its own folder (`$env:E2E_API_DLL`). Step 4 was first dropped and step 5 not done (owner decisions 2 and 3 of 2026-11-26); owner decisions 6 to 8 of the same day reinstated step 4 (the logo in CHMS) and part of step 5 (CFR Sync in CHMS, the Donor menu entries hidden), whose cases are in section 7.

## 2. Automated tests (commands, counts)

| Run | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | Passed, 0 warnings, 0 errors (after the review fixes) |
| `dotnet test CatholicConnect.slnx` | Passed except the 4 pre-existing `CatholicConnect.Core.Tests` failures `MapApiHomeSetup_OutsideDevelopmentAndStaging_MapsNothing` (Pilot and Live), present on `origin/dev` without this change |
| ParishAcutis `API.Tests` | 1,314 (step 1 added `ServiceExtensionTests.cs`, 3 tests; step 2 added `Controllers/Organization/OrganizationControllerTests.cs`, `Controllers/OrganizationFakes.cs`, `Validators/Organization/OrganizationValidatorTests.cs`, `Security/OrganizationAccessTests.cs`) |
| ParishAcutis `Application.Tests` | 781 (780 before one service test was split in two in the review fixes; step 2 added `Services/Organization/OrganizationServiceTests.cs`, `Services/OrganizationFakes.cs`) |
| Filter Organization + ServiceExtension | 27 API, 9 Application (counted before the split), all pass |
| `Source/Tests/Database/ParishAcutis/phase-11-organizations/db-test-organization.sql` | DB-1 to DB-9 as expected; re-run after the ActionId renumber (4 get, 5 list), all as expected |
| `Source/Tests/E2E/ParishAcutis/phase-11-organizations/e2e-phase11.ps1` | 12 / 12; re-run after the ActionId renumber, 12 / 12 |
| Persistence handlers | `CatholicConnect.Persistence` has no test project; the missing-connection-string tests of `DapperHandler` / `EdDapperHandler` live in the ParishAcutis `API.Tests/ServiceExtensionTests.cs` (accepted note, 2026-11-26) |
| `npm run check` in `Source/Frontend/parish-acutis` | Passed |
| Step 3: build and test | Built and tested into a scratch `BaseOutputPath`, because the owner's running APIs lock the bin folders. ParishAcutis `API.Tests` **1,381**, `Application.Tests` **804**, all pass (`OrganizationServiceTests`, `OrganizationControllerTests`, new `Controllers/Organization/OrganizationAccessRightControllerTests.cs`, `OrganizationValidatorTests`, `OrganizationAccessTests` over both controllers, write actions included). In that combined folder Gateway.Tests (8), Donor.API.Tests (4) and Unified.Tests (1) fail because the services' appsettings files overwrite each other there - not caused by this change. The 4 pre-existing `Core.Tests` `MapApiHomeSetup` failures remain. **A normal full `dotnet test CatholicConnect.slnx` run is pending** until the APIs are stopped |
| Step 3: `Source/Tests/Database/ParishAcutis/phase-11-organizations/db-test-organization-write.sql` | W-1 to W-11 all PASS inside one rolled-back transaction |
| Step 3: `e2e-phase11.ps1` | 25 / 25 (12 of step 2 + W-1 to W-12 + SEC-2) |
| Step 3: `npm run check` in `Source/Frontend/parish-acutis` | Passed; review greps clean |
| Owner decision 1 (`Optionccom_ed/064`, CreatedBy -1): re-run | `064` applied twice (exit 0); build 0 warnings 0 errors; ParishAcutis `API.Tests` 1,381, `Application.Tests` 804, all pass; `db-test-organization-write.sql` all PASS (W-2 expects CreatedBy -1); `e2e-phase11.ps1` 25 / 25 (W-3 expects -1). The normal full `dotnet test CatholicConnect.slnx` run is still pending |
| Owner decisions 6 to 8 (logo in CHMS, CFR Sync in CHMS, Donor menu): build and test | Scratch builds, 0 warnings. ParishAcutis `API.Tests` **1,441**, `Application.Tests` **822**; Donor `API.Tests` **1,202**, `Application.Tests` **702**; `Unified.Tests` **856**; `EDCommon.Application.Tests` **106**. New: `Controllers/Organization/OrganizationLogoControllerTests.cs`, `OrganizationCfrSyncControllerTests.cs`, `Controllers/OrganizationCfrSyncFakes.cs`, `Validators/Organization/OrganizationCfrSyncValidatorTests.cs`, `Security/AnonymousSurfaceTests` (the anonymous logo action in its documented list); Donor `Services/Subscription/AcutisLogoClientTests.cs`, `AcutisLogoFakes.cs`, `SubscriptionServiceTests` extended. After the review fixes (`[Authorize]` on the `OrganizationLogoController` class, the logo HttpClient without redirects): ParishAcutis `API.Tests` **1,442**, `Application.Tests` **823**. The normal full `dotnet test CatholicConnect.slnx` run is still pending |
| Owner decision 6: `Optionccom_ed/065` | N/A (script removed, owner decision 9). It had been applied twice to the development `optionccom_ed` and W-12 (script version) had passed; undone 2026-11-26 (`LOG.md`) |
| Owner decisions 6 and 8: `Optionccom_ed/066`, `067` | N/A (scripts removed, owner decision 9). They had been applied twice to the development `optionccom_ed`; undone 2026-11-26 (`LOG.md`) |
| Owner decision 9 ("do it without the scripts"): build and test | Scratch builds, 0 warnings, all pass: ParishAcutis `API.Tests` **1,442**, `Application.Tests` **824** (new `GetOrganizationByIdAsync_StoredLogoFileName_SetsHasLogo`); Donor `API.Tests` **1,202**, `Application.Tests` **702** (the five Acutis-logo tests of `SubscriptionServiceTests` replaced by `FileNotInDonorFolder_ReturnsTheAcutisLogo`, `DonorFileFound_DoesNotCallTheAcutisApi`, `NoLogo_DoesNotCallTheAcutisApi`, `FileNotInDonorFolderAndAcutisApiFails_ReturnsNotFound`, `FileNotInDonorFolderAndAcutisTimesOut_ReturnsNotFound`). The three `QueryText` logo statements: DB Q-1 (section 3). The normal full `dotnet test CatholicConnect.slnx` run is still pending |
| Owner decisions 6 and 7: `npm run check` in `Source/Frontend/parish-acutis` | Passed |

## 3. Cases

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| DB-1 | Yes | Database | List page 1, size 5, default sort (name) | `usp_Organization_Manage` 5 | 5 rows by name, TotalCount = all rows | As expected (106) | Passed | db-test-organization.sql |
| DB-2 | Yes | Database | Sort by id descending, page 1 size 3 | ActionId 5, `@SortBy` id | first row is the highest id | As expected | Passed | same |
| DB-3 | Yes | Database | Search by an id (contains) | ActionId 5, `@Search` = an id | that organisation is listed | As expected | Passed | same |
| DB-4 | Yes | Database | Search "Yes" (Donor or Event access) | ActionId 5 | rows with an access flag on | As expected | Passed | same |
| DB-5 | Yes | Database | A typed % is literal | ActionId 5, `@Search` % | no row unless a name holds % | As expected | Passed | same |
| DB-6 | Yes | Database | Page past the end | ActionId 5, high page | no rows, same total | As expected | Passed | same |
| DB-7 | Yes | Database | Get by id | ActionId 4 | one row | As expected | Passed | same |
| DB-8 | Yes | Database | Get an unknown id | ActionId 4 | no row | As expected | Passed | same |
| DB-9 | Yes | Database | Unknown ActionId | an ActionId other than 4 and 5 | error 50001 | As expected | Passed | same |
| PAR-1 | Yes | Parity | List equals Donor's list | ActionId 5 vs `Donor.usp_Organization_Manage` 5, searches '', 'Dev', 'Yes', '2025', '1' | same ids, order and totals | Identical | Passed | run by the author 2026-11-26 |
| PLAN-1 | No | Volume | 100,000-row plan check | - | - | - | Waived | owner waiver for Donor data; `dbo.Organizations` is about 100 rows |
| SETUP | Yes | E2E | Temporary accounts sign in; role 5 has no right on feature 14 | e2e-phase11.ps1 | three tokens, right 0 | As expected | Passed | e2e-phase11.ps1 |
| API-1 | Yes | E2E | No token | GetOrganizations | 401 | 401 | Passed | same |
| API-2 | Yes | E2E | Read/Write list | GetOrganizations | 200 "Data Retrieved Successfully.", page of 10, TotalCount = all rows of `dbo.Organizations` | As expected | Passed | same |
| API-3 | Yes | E2E | Sort by Org ID descending | GetOrganizations | first row = highest id | As expected | Passed | same |
| API-4 | Yes | E2E | Search by Org ID | GetOrganizations | that organisation found | As expected | Passed | same |
| API-5 | Yes | E2E | Page size above 100, sort value that is not a name | GetOrganizations | 400 before the action | 400 / 400 | Passed | same |
| API-6 | Yes | E2E | Get by id | GetOrganization | 200 with the row of `optionccom_ed` (id, name, city) | As expected | Passed | same |
| API-7 | Yes | E2E | Unknown id; id 0 | GetOrganization | 404 "No Record Found."; 400 | As expected | Passed | same |
| API-8 | Yes | E2E | Read Only on feature 14 | both actions | 200, 200 | As expected | Passed | same |
| API-9 | Yes | E2E | Role without the right | both actions | 403, 403 | As expected | Passed | same |
| SEC-1 | Yes | Security | No answer carries a password, an encrypted password or a logo file name | all answers | no such field | As expected | Passed | same |
| CLEAN | Yes | E2E | Every temporary account and right removed | end of the script | 0 left | 0 | Passed | same |
| FE-1 | Yes | Frontend | `npm run check` | `Source/Frontend/parish-acutis` | typecheck, ESLint 0 warnings, build | Passed | Passed | run by the author |
| UI-1 | Yes | Browser (owner) | Menu and list | sign in as an Acutis Admin, open Organizations | the list loads with Donor's columns (Org ID, Organization Name, City, State, DMS Access, Event Access, Start Date, End Date, Active Donors), no row action | - | Not Run | - |
| UI-2 | Yes | Browser (owner) | Search, sort, paging | type a name, an id, Yes, a date; sort the columns; page | the server answers each; the totals follow | - | Not Run | - |
| UI-3 | Yes | Browser (owner) | Export | export the list | every row of the current search, not only the page | - | Not Run | - |
| UI-4 | Yes | Browser (owner) | Right | a role with Deny on Organizations | the menu entry is hidden and the route is refused | - | Not Run | - |

Step 2 had no Organization Access Rights menu row or page; step 3 adds them (cases below). Ids prefixed "DB" are the cases of `db-test-organization-write.sql`, ids prefixed "E2E" the cases of `e2e-phase11.ps1` (both scripts number them W-n).

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| DB W-1 | Yes | Database | Create | `usp_Organization_Manage` 1 | outcome 1, the new organisation | As expected | Passed | db-test-organization-write.sql (rolled back) |
| DB W-2 | Yes | Database | The first Admin | after W-1 | one account, Donor and Event role 2, CreatedBy = -1 (since `064`, the legacy "EDV Super Admin"; before: the given user), password encrypted and matching through `dbo.fn_PasswordMatches` | As expected (re-run after `064`) | Passed | same |
| DB W-3 | Yes | Database | Duplicate e-mail | ActionId 1 again, same e-mail | outcome 3, nothing added | As expected | Passed | same |
| DB W-4 | Yes | Database | Unknown state | ActionId 1 | outcome 12 | As expected | Passed | same |
| DB W-5 | Yes | Database | Update | ActionId 2 | outcome 1, columns changed, e-mail kept | As expected | Passed | same |
| DB W-6 | Yes | Database | Update an unknown organisation | ActionId 2 | outcome 2 | As expected | Passed | same |
| DB W-7 | Yes | Database | Save access rights | ActionId 7, table type | outcome 1, RowsAffected 1, both flags stored | As expected | Passed | same |
| DB W-8 | Yes | Database | Access-rights list | ActionId 6, search on the test name | one row, TotalCount 1 | As expected | Passed | same |
| DB W-9 | Yes | Database | Form options | ActionId 8 | states (2-letter code), then countries with United States first | As expected | Passed | same |
| DB W-10 | Yes | Database | ActionId 3 is not used | ActionId 3 | error 50001 | As expected | Passed | same |
| DB W-11 | Yes | Database | Nothing left | after the rollback | no test organisation or account | As expected | Passed | same |
| DB W-12 | Yes | Database | Logo (script 065 version) | ActionId 10 set, 4 HasLogo, 10 replace, 11 remove, 11 again, 10 for an unknown organisation | outcome 1 and the previous file name to delete; HasLogo 1; remove again and an unknown organisation outcome 2 | Passed before the script was removed | N/A (script 065 removed, owner decision 9). W-12 of `db-test-organization-write.sql` now runs the `QueryText` texts (set, read, replace, remove, remove again, unknown organisation): run as a file on the development `optionccom_ed` 2026-11-26, Passed (`set=1|null read=first.png replace=1|first.png remove=1|second.png again=2|null unknown=2|null`), with W-1 to W-11 of the file all PASS, rolled back | same |
| DB Q-1 | Yes | Database | Logo statements of `QueryText.cs` on `dbo.Organizations.Logo` (no script) | in one transaction on the development `optionccom_ed`, rolled back: `OrganizationLogoSet`, `OrganizationLogoGet`, `OrganizationLogoClear`, `OrganizationLogoClear` again, `OrganizationLogoSet` for an unknown organisation, `OrganizationLogoGet` for an unknown organisation | set 1 / NULL; get the name; clear 1 / the name; clear again 2; unknown set 2; unknown get no row | As expected | Passed | run by the author 2026-11-26, rolled back |
| E2E W-1 | Yes | E2E | Form options | `Organization/GetOrganizationOptions` | 200, states (Alabama = AL) and countries, United States first | As expected | Passed | e2e-phase11.ps1 |
| E2E W-2 | Yes | E2E | Add | `Organization/SaveOrganization` | 201 "Saved Successfully." with the new id; the row in `optionccom_ed` as sent | As expected | Passed | same |
| E2E W-3 | Yes | E2E | The first Admin | after W-2 | one account, Donor role 2, CreatedBy = -1 (since `064`; before: the Acutis user), the typed password matches as Donor sign-in checks it | As expected (re-run after `064`) | Passed | same |
| E2E W-4 | Yes | E2E | Add with the same e-mail | SaveOrganization | 409 "This Email Is Already Used By Another Organization." | As expected | Passed | same |
| E2E W-5 | Yes | E2E | Empty name; unknown state | SaveOrganization | 400 before the action; 422 "Select A Valid State And Country." | As expected | Passed | same |
| E2E W-6 | Yes | E2E | Read Only on feature 14 adds | SaveOrganization | 403 | As expected | Passed | same |
| E2E W-7 | Yes | E2E | Edit | `Organization/UpdateOrganization`, then GetOrganization | 200 "Updated Successfully."; name and city changed, e-mail kept | As expected | Passed | same |
| E2E W-8 | Yes | E2E | Edit an unknown organisation | UpdateOrganization | 404 "No Record Found." | As expected | Passed | same |
| E2E W-9 | Yes | E2E | Access-rights list | `OrganizationAccessRight/GetOrganizationAccessRights` | 200, the new organisation found by its name | As expected | Passed | same |
| E2E W-10 | Yes | E2E | Access-rights save | `OrganizationAccessRight/SaveOrganizationAccessRights` | 200 "Updated Successfully.", RowsAffected 1, both flags stored | As expected | Passed | same |
| E2E W-11 | Yes | E2E | Access-rights save without a row | SaveOrganizationAccessRights | 400 before the action | As expected | Passed | same |
| E2E W-12 | Yes | E2E | Rights on feature 15 | both actions | Read Only reads (200), cannot save (403); a role without the right 403 | As expected | Passed | same |
| SEC-2 | Yes | Security | The typed Admin password appears in no answer | all answers | not found | As expected | Passed | same |
| FE-2 | Yes | Frontend | `npm run check` after step 3 | `Source/Frontend/parish-acutis` | typecheck, ESLint 0 warnings, build | Passed | Passed | run by the author |
| UI-5 | Yes | Browser (owner) | Add | as Read/Write, "Add Organization", fill Organization Details, Access, Admin Account (password + confirm, Donor's hint) | defaults Donor access on, Event off, start today, United States; saved, toast "Saved Successfully." | - | Not Run | - |
| UI-6 | Yes | Browser (owner) | Add errors | an e-mail of another organisation; mismatched passwords | the API's 409 text; the form error | - | Not Run | - |
| UI-7 | Yes | Browser (owner) | Edit | Edit row action | the form loads by id, e-mail read only, no password fields; saved, "Updated Successfully." | - | Not Run | - |
| UI-8 | Yes | Browser (owner) | Read Only | a role with Read Only on Organizations | no "Add Organization", no Edit action | - | Not Run | - |
| UI-9 | Yes | Browser (owner) | Organization Rights | open "Organization Rights" (each DMS Access / Event Access cell shows only the toggle, the header names it), switch DMS / Event Access on several pages, Save; Cancel | changes kept across pages, saved with "Updated Successfully."; Cancel discards | - | Not Run | - |
| UI-10 | Yes | Browser (owner) | Organization Rights right | a role with Deny on feature 15 | the menu entry is hidden and the route is refused | - | Not Run | - |

## 4. Coverage check

| Donor piece | Covered by |
|---|---|
| `Organization/GetList` (Organization List) | DB-1 to DB-6, PAR-1, API-1 to API-5, API-8, API-9, UI-1 to UI-4 |
| `Organization/GetById` | DB-7, DB-8, API-6, API-7, E2E W-7; the edit form (UI-7) since step 3 |
| Organization Form options (states, countries) | DB W-9, E2E W-1 |
| `Organization/Create` | DB W-1 to DB W-4, E2E W-2 to E2E W-6, SEC-2, UI-5, UI-6, UI-8 |
| `Organization/Update` | DB W-5, DB W-6, E2E W-7, E2E W-8, UI-7 |
| `Organization/GetAccessRights`, `SaveAccessRights` | DB W-7, DB W-8, E2E W-9 to E2E W-12, UI-9, UI-10 |
| `Organization/GetLogo`, `UploadLogo` | first not migrated (owner decision 2); since owner decisions 6 and 9: DB Q-1, the unit tests of the logo actions and of `OrganizationLogoController`, `AnonymousSurfaceTests`, Donor `AcutisLogoClientTests` / `SubscriptionServiceTests`; L-1 to L-5 (section 7) not run yet |
| Donor SuperAdmin menu rows 104, 109 | M-1 (section 7) not run yet |
| `CfrSync/*` (CFR Sync tab) | since owner decision 7: `OrganizationCfrSyncControllerTests`, `OrganizationCfrSyncValidatorTests`, `ServiceExtensionTests`; C-1 to C-3 (section 7) not run yet |

## 5. Defects found

None in the product.

## 6. Result

Steps 1 and 2: every automated, database and end-to-end case passes; the owner's browser click-through of the list (UI-1 to UI-4) is Not Run. Phase 11 stays In Progress (steps 3 to 5 open). After the review corrections of 2026-11-26 (ActionIds 4 / 5, only menu feature 14) scripts 062 and 578 were each re-applied twice (exit 0), the database checks and `e2e-phase11.ps1` were re-run (all as expected, 12 / 12), and the final counts are API 1,314 and Application 781.

Step 3: the database cases (DB W-1 to DB W-11), the end-to-end script (25 / 25), the ParishAcutis unit tests (API 1,381, Application 804) and `npm run check` pass. Open: the owner's browser click-through (UI-5 to UI-10, and UI-1 to UI-4 of step 2) is Not Run; a normal full `dotnet test` run is pending until the owner's running APIs are stopped (the scratch-folder failures of Gateway, Donor.API and Unified tests are explained in section 2). Scripts `Optionccom_ed/063` and `2.Script/579` were each applied twice, and twice again after a header-only change (063) and the owner's rename (579). Phase 11 stays In Progress (steps 4 and 5 open).

Owner decisions of 2026-11-26: `Optionccom_ed/064` (CreatedBy -1) applied twice; DB W-2 and E2E W-3 now expect CreatedBy -1 and pass; the database cases, `e2e-phase11.ps1` (25 / 25), the ParishAcutis unit tests (API 1,381, Application 804) and the build (0 / 0) were re-run and pass. Step 4 is dropped and step 5 not done, so nothing else is to build. Remaining before close: the owner's browser click-through (UI-1 to UI-10) and a normal full `dotnet test` run.

## Browser click-through (automated, 2026-11-26)

Playwright 1.49.1, visible Chrome, against the running app with the restarted API; temporary fictional Acutis admin; all test data removed afterwards.

| Id | Case | Actual | Status |
|---|---|---|---|
| B-1 | Sign in; sidebar shows Organizations and Organization Rights | both links present | Pass |
| B-2 | Organizations list loads, Add Organization button | 25 rows of 107 | Pass |
| B-3 | Add with an empty form | inline errors ("Organization Name Is Required."), no call | Pass |
| B-4 | Add a fictional organisation | toast "Add Organization / Saved Successfully."; back on the list | Pass |
| B-5 | Search finds the new organisation | found (id 2157) | Pass |
| B-6 | Edit: e-mail read only, no password; change city, Save | toast "Edit Organization / Updated Successfully."; city Newtown in optionccom_ed | Pass |
| B-7 | Organization Rights: toggles only and centred; Save disabled without change; switch Event Access on, Save | toast "Organization Rights / Updated Successfully."; Event access on, the Admin became Event Manager | Pass |
| B-8 | Created by of the new Admin | CreatedBy -1 | Pass |

The owner's own acceptance of UI-1 to UI-10 stays open (only the owner moves an item to Verified).

## Access switch, end to end (2026-11-26)

One fictional organisation added through CHMS; its Admin signs in to the running Donor API and to an Event API copy while CHMS switches the access. Test data removed afterwards.

| Id | Case | Actual | Status |
|---|---|---|---|
| S-0 | CHMS adds the organisation, DMS and Event on | 201 | Pass |
| S-1 | Both on | Donor 200, Event 200, in the Donor sign-up list | Pass |
| S-2 | DMS off | Donor 403 "Your Organization Does Not Have An Active Donor Licence, Please Contact Administrator."; Event 200; not in the sign-up list | Pass |
| S-3 | Event off too | Event 403 "Your Account Is Disabled. Contact Your Administrator." | Pass |
| S-4 | While off, nothing deleted or demoted | Admin keeps Donor role 2 and Event role 2 | Pass |
| S-5 | Both back on | Donor 200, Event 200, back in the sign-up list | Pass |

## 7. Logo, CFR Sync and Donor menu (owner decisions 6 to 8, 2026-11-26)

Unit tests and DB Q-1 pass (sections 2 and 3). Since owner decision 9 no script is needed (065 to 067 were removed and undone), so the Donor cases below can run against the development database as it is. L-1, L-2, L-3 and M-1 were run in a browser on 2026-11-27 (see "Browser run 2026-11-27" below); the owner's own acceptance stays open.

| Id | Required | Area | Case | Expected | Status |
|---|---|---|---|---|---|
| L-1 | Yes | Browser (owner) | Add / edit an organisation with a PNG or JPEG logo up to 1 MB; Remove Logo, Keep Logo | the preview shows the logo; it is uploaded after the save; Remove deletes it | Pass for PNG add, edit preview and Remove (browser run 2026-11-27, B2-1 to B2-3, B2-5); JPEG and Keep Logo Not Run |
| L-2 | Yes | Browser (owner) | A file that is not PNG / JPEG by content, or above 1 MB | refused with the API's text | Pass: "not an image by content" (B2-4) and above 1 MB (B2-9 to B2-12) |
| L-3 | Yes | Donor | Donor Subscribe page of an organisation whose last logo was uploaded in CHMS (the file is not in Donor's folder) | the CHMS logo is shown | Pass (B2-6; also unit-tested: `FileNotInDonorFolder_ReturnsTheAcutisLogo`) |
| L-4 | Yes | Donor | the same organisation with `AcutisLogo:BaseUrl` empty, or the ParishAcutis API stopped | no logo is shown (404) | Not Run (unit-tested) |
| L-5 | Yes | Donor and CHMS | upload a logo on Donor's SuperAdmin form, then open the organisation in CHMS; then upload in CHMS and open the Donor Subscribe page | Donor shows its own file without calling CHMS; CHMS shows no preview (the file is in Donor's folder); after the CHMS upload both show the CHMS logo (one column, the last upload wins) | Not Run |
| C-1 | Yes | Browser (owner) | CFR Sync tab of Edit Organization: status, list, Enable CFR, Sync Users | the API's answers shown unchanged; `dbo.OrganizationCfr.UpdatedBy` = the Acutis user id after the switch | Not Run |
| C-2 | Yes | Configuration | `EventDonorCfrSync:ClientSecret` set through user secrets / `EventDonorCfrSync__ClientSecret` | a real run reaches CFR | Not Run |
| C-3 | Yes | Rights | Read Only on feature 14 | the tab reads, `RunCfrSync` / `UpdateCfrEnabled` answer 403 | Not Run (unit-tested) |
| M-1 | Yes | Donor | Sign in to Donor as SuperAdmin (the Donor API filter `DonorMenu.HiddenFeatureIds` in `AuthenticationRepository`; no script, `Donor.Menu_List` 104 and 109 stay `IsDeleted = 0`); also after a role switch or a page reload (the session, `GetAccountByIdAsync`) | no "Organization Access Rights" and no "Organizations" menu entry; the rest of the SuperAdmin menu unchanged | Pass for sign-in and page reload (B2-7, B2-8); role switch Not Run; owner sign-in check open |

### Browser run 2026-11-27 (automated)

Playwright 1.49.1, visible Chrome, against `parish-acutis` (5181) and `donor` (5186) through the gateway (5080), with the ParishAcutis (5081) and Donor (5086) APIs built from this branch, on the development `optionccom_parish` / `optionccom_ed`. Temporary fictional accounts (a CHMS administrator, and a donor and a SuperAdmin of the test organisation) and one fictional organisation ("E2E11 Logo Organization", id 2163), all removed afterwards (0 organisations / 0 users left; the logo file is deleted).

| Id | Case | Actual | Status |
|---|---|---|---|
| B2-1 | Add Organization, choose a PNG logo | preview shown before the save | Pass |
| B2-2 | Save | toast "Add Organization / Saved Successfully."; `SaveOrganizationLogo` 200; `dbo.Organizations.Logo` = a generated `.png` name; the file is in the ParishAcutis `Organizations/Logos` folder, not in Donor's `OrganizationLogo` folder | Pass |
| B2-3 | Reopen Edit | the saved logo shows in the preview; "Remove Logo" shown | Pass |
| B2-4 | Edit, choose a text file named `.png`, Save | `SaveOrganizationLogo` 400; toast and form error "Logo Must Be A PNG Or JPEG Image."; the organisation itself saved ("Updated Successfully."); the stored logo unchanged | Pass |
| B2-5 | Remove Logo, Save, reopen | toast "Edit Organization / Updated Successfully."; `DeleteOrganizationLogo` 200; `Logo` NULL; the file deleted; no preview and no "Remove Logo" | Pass |
| B2-6 | Donor (role 3) of that organisation opens Subscribe | `Subscription/GetLogo` 200 `image/png`; the CHMS logo shown on the organisation card | Pass |
| B2-7 | Donor SuperAdmin signs in | no "Organizations" and no "Organization Access Rights"; the menu is Home only (the other SuperAdmin rows 103, 105 to 108 were already `IsDeleted = 1` in the data, and "Administration" has no child left, so the sidebar leaves it out); `Donor.Menu_List` 104 and 109 still `IsDeleted = 0` | Pass |
| B2-8 | Reload the page (session read) | still hidden | Pass |
| B2-9 | Add Organization, choose a 1.5 MB PNG, Save | first run: the shared upload control dropped the file with its own text ("logo-1_5mb.png: larger than 1 MB") and Save stored the organisation without a logo (Fail, fixed: `ORGANIZATION_LOGO_PICK_MAX_MB`); after the fix: inline "Logo Must Be 1 MB Or Smaller.", nothing sent, the form stays open | Pass |
| B2-10 | Choose a PNG of exactly 1,048,576 bytes, Save | "Saved Successfully."; `SaveOrganizationLogo` 200; stored file 1,048,576 bytes | Pass |
| B2-11 | API directly (form bypassed): `SaveOrganizationLogo` with 1,048,577 bytes and with 3 MB | 400, field Image "Logo Must Be 1 MB Or Smaller."; the stored logo unchanged | Pass |
| B2-12 | API directly with exactly 1,048,576 bytes | 200 "Updated Successfully."; the new name stored, the replaced file deleted | Pass |

## 8. Payment Settings (owner decision 2026-12-01)

The MattMoney payment settings of an organisation moved from Donor's Admin Payment Settings page to the Payment Settings tab of Edit Organization. Script `Source/Tests/E2E/ParishAcutis/phase-11-organizations/e2e-phase11-payment.ps1` (this API on :5092; the API's own `MattMoney:BaseUrl` and `MattMoney:OrgKeyEncryptionKey`; `E2E_MM_ORGKEY` and `E2E_MM_PASSPHRASE` from the environment, never printed; one fictional organisation removed afterwards). Run 2026-12-01: **13 / 13 pass**. Unit tests: ParishAcutis `API.Tests` 1494, `Application.Tests` 920, all pass.

| Id | Case | Status |
|---|---|---|
| SETUP | The three temporary accounts (Read/Write, Read Only, no right on feature 14) sign in | Pass |
| PAY-1 | Without a token the read and the save answer 401 | Pass |
| PAY-2 | A new organisation: 200 "Data Retrieved Successfully." with no MattMoney id, no keys and both methods off | Pass |
| PAY-3 | Save without keys: 201 "Saved Successfully.", CanPay false; the row holds the id, no key, not active, saved by the Acutis user; not payable in `dbo.MattMoneyDetails` | Pass |
| PAY-4 | A key MattMoney does not accept: 422 "The Organization Key Was Not Accepted By MattMoney.", nothing stored | Pass |
| PAY-5 | A key MattMoney accepts: 201, CanPay true; both keys decrypt with the shared passphrase to what was sent; `dbo.MattMoneyDetails` has the MattMoney id and eCheck | Pass |
| PAY-6 | The read says both keys are stored and never sends a key | Pass |
| PAY-7 | A save with empty keys keeps the stored keys and changes the methods | Pass |
| PAY-8 | A MattMoney id of another organisation: 409 "The Payment Provider Id Belongs To Another Organization." | Pass |
| PAY-9 | Validation answers 400 with the field text: id 0, a key of 201 characters, no organisation | Pass |
| PAY-10 | Unknown organisation: 404 "No Record Found." on read and save; id 0 on read: 400 | Pass |
| PAY-11 | Read Only on feature 14 reads (200) but cannot save (403) | Pass |
| PAY-12 | A role without the right gets 403 on both | Pass |

Not covered here: 503 when MattMoney cannot be reached and 500 "The MattMoney Settings Are Incomplete." (service tests only); the tab in a browser.
