# Phase 3 - Event Content - TEST

## 1. Scope and environment

Scope: the database and backend of the 18 items of `Doc/Migration/Event/MAPPING.md` with phase 3 (speakers with logos and the existing-user variant, sponsors with logos and amount or in-kind gifts, the photo gallery, the Completed lock and the module switches, the rights of the three pages). The frontend is built by a separate agent and is tested by its own `npm run check` and the owner's click-through (section 7).

Environment (2026-11-13): Windows 10, .NET 10, SQL Server Express LocalDB `(localdb)\MSSQLLocalDB`, scratch database `CcEventScratch` (scripts 001 to 087). API run with `dotnet run --no-build --launch-profile http` on 5085 (`ASPNETCORE_ENVIRONMENT=Development`; `ConnectionStrings__ConnString` and `ApplicationFilePath__Doc_BasePath` as process environment variables only, the folder a throw-away one under the session scratchpad, deleted afterwards); gateway on 5080 (`--no-launch-profile`, `ASPNETCORE_ENVIRONMENT=Staging`, `ASPNETCORE_URLS=http://localhost:5080`, base URL `http://localhost:5080/event`). Both stopped afterwards (no listener on 5085 or 5080). The script reaches the database with `E2E_SQL_SERVER` / `E2E_SQL_DATABASE` (Windows authentication).

## 2. Automated tests

`dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors. `dotnet test CatholicConnect.slnx --no-build`: every project passes.

| Project | Before | After |
|---|---|---|
| `CatholicConnect.Event.API.Tests` | 349 | 567 |
| `CatholicConnect.Event.Application.Tests` | 174 | 319 |
| every other project (Unified 647, Core 231, Gateway 85, Diocese 133 + 147, Parish 598 + 327, ParishAcutis 826 + 439, skeletons 1 + 1 + 2 + 2) | unchanged | all pass |

Phase 3 API tests: `Controllers/{Speaker,Sponsor,PhotoGallery}/*ControllerTests.cs` (the class attributes `[Authorize]` and the feature, the verb of every action, one service call with the bound arguments, the status mapping, files served only through `ApiFileResultArgs`, no parish or audit field in a DTO), `Validators/{EventContent,Speaker,Sponsor,PhotoGallery}/*ValidatorTests.cs` (every rule: a valid value and each failure with its message: event id, paging, the typed and the existing-user speaker, name pattern and lengths, e-mail, sponsor lists and donation fields, photo type by extension and signature, 5 MB, 9 MB together, 10 files, name length), `Security/ContentAccessTests.cs` (the real `FeatureAccessFilter` and `AuthenticationService` against every action of the three controllers: no user 401, no right 403, Deny 403, Read Only reads and cannot write, Read/Write runs; every controller `[Authorize]`, no `[AllowAnonymous]`; the features 8, 9, 10). Application tests: `Services/{Speaker,Sponsor,PhotoGallery}/*ServiceTests.cs` with the fakes of `Services/ContentFakes.cs` (every `ContentSaveStatus` of every method to its exact status code and message, the event header page and its 404, the logo files row first and file second with server names, the previous file removed, the previous logo restored when the save fails, a failed file delete only logged, the photo upload stopping at the limit with the saved ids returned, the row removed when the file save fails, no user 401, exception 500). The Swagger-docs test passes with the three new controllers. Greps of backend-api-standards 0.17.5 (private methods, "Private Helper Methods") and `inheritdoc`: nothing found. `dotnet format --verify-no-changes --severity info --include <the files of the phase>`: exit 0.

Frontend (2026-11-13, frontend agent): `npm run check` (`tsc -b`, `eslint . --max-warnings 0`, `vitest run`, `vite build`) exit 0 in every app the change touched:

| App | Result |
|---|---|
| `event` (the three phase 3 modules and the shared `ImagePreview` `fit` prop) | typecheck and ESLint clean, 18 test files / 66 tests pass, build ok |
| `parish-acutis`, `event-acutis`, `donor` (shared `ImagePreview` only) | 18 / 66 each, build ok |
| `diocese` (shared `ImagePreview` only) | 23 / 114, build ok |
| `parish` (shared `ImagePreview` only) | 23 / 99, build ok |

`ImagePreview.tsx` has the same SHA-256 in the six apps. The review greps of `frontend-standards` section F over `modules/speakers`, `modules/sponsors`, `modules/photo-gallery` (`className=` / `style=`, literal limits, `file.size` outside `validators/`, conversions, `httpClient` / `apiPath` in a `.tsx`, `Save Changes` / mocks, pages without `//#region`, `@modules/` imports): nothing found (the `file.size` hits are in the validators). The feature modules carry no test file (F-7). No browser run: the UI cases of section 7 stay `Not Run`.

## 3. End-to-end cases (`e2e-phase3.ps1`)

Direct (5085): 80 cases, 80 Pass, 0 Fail. Through the gateway (5080 `/event`): 80 cases, 80 Pass, 0 Fail. Regression, direct: `e2e-phase2.ps1` 154 of 154, `e2e-phase1.ps1` 86 of 86, `e2e-phase0.ps1` 36 of 36. The test parishes, accounts, events, speakers, sponsors, photos and uploaded files are removed by the script (E3-198, E3-199).

| Id | Case | Expected | Direct | Gateway |
|---|---|---|---|---|
| E3-00 | Setup: three sign-ins and four events through the API | three tokens, four event ids | Pass | Pass |
| E3-01 | All 21 endpoints without a token | all 401 | Pass | Pass |
| E3-10 | Speakers of a new event: empty page with the event header | 200; eventName E2E{tag} A, not completed, module on, total 0 | Pass | Pass |
| E3-11 | Add a typed speaker | 201 Saved Successfully., new id | Pass | Pass |
| E3-12 | The name is trimmed; CreatedBy is the signed-in user; no user link | Ann\|{admin id}\|{event A}\|null | Pass | Pass |
| E3-13 | The same e-mail again, in another case (-1) | 409 A Speaker With This Email Or User Already Exists For This Event. | Pass | Pass |
| E3-14 | The same e-mail on another event of the parish is allowed | 201 | Pass | Pass |
| E3-15 | Add an existing user: names and e-mail copied from the user, the typed ones ignored | 201; E2E\|Staff\|{staff e-mail}\|{staff id} | Pass | Pass |
| E3-16 | The same user twice (-1) | 409 | Pass | Pass |
| E3-17 | An inactive user (-3) | 422 The Selected User Is Not Valid. | Pass | Pass |
| E3-18 | A user of another parish (-3) | 422 | Pass | Pass |
| E3-19 | Invalid speaker forms | all 400 | Pass | Pass |
| E3-20 | SQL text in a field is stored as text | 201 and the table exists | Pass | Pass |
| E3-21 | Add a speaker to an event of another parish | 404 No Record Found. | Pass | Pass |
| E3-22 | View a speaker: the fields the frontend reads | 200; the listed field names | Pass | Pass |
| E3-23 | View a speaker from another parish, or through another event | 404 and 404 | Pass | Pass |
| E3-24 | Update a speaker | 200 Updated Successfully.; Alpha-Smith\|New Org\|{admin id} | Pass | Pass |
| E3-25 | Update to the e-mail of another speaker of the event (-1) | 409 | Pass | Pass |
| E3-26 | Another parish updates the speaker | 404 and the name is unchanged | Pass | Pass |
| E3-27 | Update a speaker that does not exist | 404 | Pass | Pass |
| E3-30 | List: page shape and the default order (last name, first name) | 200; eventName, isCompleted, isModuleEnabled, items, totalCount, pageNumber, pageSize, totalPages; Alpha-Smith,Staff,Text | Pass | Pass |
| E3-31 | List: name descending | Text,Staff,Alpha-Smith | Pass | Pass |
| E3-32 | List: e-mail ascending | ann, e2e (the staff address), sql | Pass | Pass |
| E3-33 | List: prefix search on the first or last name (not inside a name) | Staff; nothing for Smith | Pass | Pass |
| E3-34 | List: page 2 of size 2 | one row (Text), total 3, 2 pages | Pass | Pass |
| E3-35 | List of an event of another parish | 404 No Record Found. | Pass | Pass |
| E3-36 | Invalid list queries | all 400 | Pass | Pass |
| E3-37 | Existing users: active users of the parish only, flagged when already a speaker | 200; admin (not a speaker), staff (speaker), total 2 | Pass | Pass |
| E3-38 | Existing users: prefix search and paging | one row, E2E Admin | Pass | Pass |
| E3-40 | A speaker without a logo | 404 | Pass | Pass |
| E3-41 | Upload a speaker logo: a server name, the file under Events/Speakers | 200 Saved Successfully.; 32 hex + .png; on disk | Pass | Pass |
| E3-42 | Serve the speaker logo | 200 image/png, the same bytes | Pass | Pass |
| E3-43 | A new logo replaces the old one and the old file is removed | 200; new .jpg name; old file gone | Pass | Pass |
| E3-44 | The list names the logo file | the new logo file name | Pass | Pass |
| E3-45 | Refused logos: gif, fake signature, over 1 MB, no file | all 400 | Pass | Pass |
| E3-46 | Another parish uploads or reads the logo | 404 and 404 | Pass | Pass |
| E3-47 | Remove the speaker logo: row cleared, file removed | 200 Deleted Successfully.; null; file gone | Pass | Pass |
| E3-48 | An existing-user speaker may carry a logo too | 200 | Pass | Pass |
| E3-49 | Another parish deletes a speaker | 404 | Pass | Pass |
| E3-50 | Delete a speaker: soft, gone from reads, a second delete is not found | 200 Deleted Successfully.; IsDeleted 1; 404; 404 | Pass | Pass |
| E3-51 | The e-mail of a deleted speaker can be used again | 201 | Pass | Pass |
| E3-60 | Add an amount sponsor: the item fields of the other type are not stored | 201 Saved Successfully.; Acme\|1500.50\|null\|null\|{admin id} | Pass | Pass |
| E3-61 | Add an in-kind sponsor with the same name (no duplicate rule, as the legacy) | 201 | Pass | Pass |
| E3-62 | Invalid sponsor forms | all 400 | Pass | Pass |
| E3-63 | View a sponsor: the fields the frontend reads | 200; the listed field names | Pass | Pass |
| E3-64 | Update a sponsor from amount to in-kind: the amount is cleared | 200 Updated Successfully.; Acme Ltd\|null\|Tables\|3\|{admin id} | Pass | Pass |
| E3-65 | Sponsor list: header and name order | 200; E2E{tag} A; Acme,Acme Ltd,Zenith; total 3 | Pass | Pass |
| E3-66 | Sponsor list: by type of sponsorship (Title first), and name descending | 1Acme Ltd,2Acme,2Zenith / Zenith,Acme Ltd,Acme | Pass | Pass |
| E3-67 | Sponsor list: prefix search and paging | Zenith / page 3 of 3: Zenith | Pass | Pass |
| E3-68 | Another parish: list, view, update, delete, add on the event | all 404; the sponsor unchanged (Acme Ltd\|0) | Pass | Pass |
| E3-69 | Sponsor logo: upload under Events/Sponsors and serve it | 200; server name on disk; 200 image/png same bytes | Pass | Pass |
| E3-70 | Sponsor logo: replace removes the old file; another parish 404; wrong type 400 | 200 old gone; 404; 400 | Pass | Pass |
| E3-71 | Remove the sponsor logo | 200 Deleted Successfully.; file gone; then 404 | Pass | Pass |
| E3-72 | Delete a sponsor: soft, a second delete is not found, gone from the list | 200; IsDeleted 1; 404; total 2 | Pass | Pass |
| E3-80 | Gallery of a new event: empty page with the header | 200; E2E{tag} A; total 0 | Pass | Pass |
| E3-81 | Upload two photos: ids returned, server names, files under Events/Gallery | 201 Saved Successfully.; 2 ids; 32 hex + .png / .jpg; 2 files | Pass | Pass |
| E3-82 | Gallery list: newest first by default, oldest first on request; fields id, fileName, createdAt | {id},{id} / {id},{id} | Pass | Pass |
| E3-83 | Serve the photos through the authenticated action | 200 image/png same bytes; 200 image/jpeg | Pass | Pass |
| E3-84 | Another parish, or another event, asks for a photo or the list | 404, 404, 404 | Pass | Pass |
| E3-85 | Refused uploads: gif, fake signature, wrong extension, over 5 MB, over 9 MB together, 11 files, long name, no file; nothing stored | all 400; rows n and files unchanged | Pass | Pass |
| E3-86 | A photo of exactly 5 MB is accepted | 201 | Pass | Pass |
| E3-87 | The 201st photo of an event (-8) | 422 An Event Can Have At Most 200 Photos.; still 200 rows | Pass | Pass |
| E3-88 | Another parish deletes a photo | 404 | Pass | Pass |
| E3-89 | Delete a photo: the row and the file go; again 404; reading it 404 | 200 Deleted Successfully.; 0 rows; file gone; 404; 404 | Pass | Pass |
| E3-90 | Modules switched off: every write of the three features is refused (-9) | settings 200; all 409 with the module message | Pass | Pass |
| E3-91 | Modules switched off: the lists still read and say the module is off | 200 x3, isModuleEnabled false x3 | Pass | Pass |
| E3-92 | Modules switched on again: writes work | 200 and 200 | Pass | Pass |
| E3-93 | Fixture: event B (with a speaker, a sponsor and a photo) is Completed | 200 | Pass | Pass |
| E3-94 | Completed event: every write of the three features is refused (-6) | all 409 This Event Is Completed And Cannot Be Changed. | Pass | Pass |
| E3-95 | Completed event: reads still work and the header says Completed | 200 isCompleted true; 200; 200 | Pass | Pass |
| E3-96 | Reopened event: writes work again | 200 and 201 | Pass | Pass |
| E3-100 | Read Only on Speakers: the four reads | all 200 | Pass | Pass |
| E3-101 | Read Only on Speakers: every write is refused | all 403 | Pass | Pass |
| E3-102 | Deny on Sponsors: reads and writes refused | all 403 | Pass | Pass |
| E3-103 | Read Only on Photo Gallery: list and photo allowed, upload and delete refused | list=200 photo=200 upload=403 delete=403 | Pass | Pass |
| E3-104 | The refused writes changed nothing | 3 live speakers, 2 photos (b.jpg and the 5 MB one), the staff logo kept, Ann unchanged | Pass | Pass |
| E3-105 | A parish, an event or a creator in the body is ignored | 201; event {event A}, created by {admin id} | Pass | Pass |
| E3-106 | Delete an event that has a speaker and a sponsor; its lists are then not found | 200 and 404 | Pass | Pass |
| E3-199 | Cleanup: the test parishes, accounts, events, speakers, sponsors and photos are removed | 0 rows left | Pass | Pass |
| E3-198 | Cleanup: the files this run uploaded are removed | n files like before | Pass | Pass |

## 4. Database cases

Scripts 085 to 087 applied twice each with `sqlcmd -S "(localdb)\MSSQLLocalDB" -d CcEventScratch -E -C -I -b -i <file>`, exit 0 every time (and twice again after the plan-check fixes of the log). Hand tests through sqlcmd without an outer transaction (the procedures roll back themselves), explicit clean-up (0 rows left, 0 open transactions):

| Procedure | ActionIds run | Results seen |
|---|---|---|
| `Event.usp_Speaker_Manage` | 1 to 8, 99 | 1: new id, -1 (same e-mail in another case; same user twice), -3 (inactive user; user of another parish), 0 (event of another parish), -6 (Completed event), the e-mail of a deleted speaker reusable; 2: 1 (organization and UpdatedBy stored), -1, 0, -3; 3: -9 (module off), 1 (IsDeleted 1), 0 again; 4: the row, no row for another parish; 5: header + page + count, email sort with search, another parish: no header, 0 rows, count 0; 6: active users with IsSpeaker; 7: 1 with the previous file (none, then a.png); 8: 1 with the file, 0 for another parish; 99: THROW 50001 |
| `Event.usp_Sponsor_Manage` | 1 to 7, 99 | 1: new id (amount sponsor keeps no item), new id (in-kind keeps no amount), 547 for type 3 (`CK_Sponsor_SponsorshipType`), -6, 0; 2: 1 (amount cleared when changed to in-kind), 0; 4: the row; 5: header + page + count (sort by type descending); 6: 1, then NULL removes it and returns the previous file; 7: 1 with the file; 2 with the module off: -9; 3: 1, then 0; 99: 50001 |
| `Event.usp_EventPhoto_Manage` | 1 to 4, 99 | 1: new id, -6, 0 (other parish), -8 with 200 photos; 3: 1 with the file, 0 for another parish; 4: header + page + count; 2: -9 with the module off, 1 with the file name, 0 again; 99: 50001 |

Plan check (backend 0.28), `SET STATISTICS IO, PROFILE ON`, 100,000 rows of one event per table plus 3 of another event, inside a transaction that was rolled back (0 rows after). Page size 10; logical reads of the content table (the event row and the header add 3 + 3 + 6 + 2 reads of `dbo.Event`, `Event.SupportData` and `Event.EventSetting` per call).

| Call | Page (reads, plan) | Total count |
|---|---|---|
| Speakers, default sort (name ascending) | 6, Index Seek `IX_Speaker_EventId_LastName_FirstName` ORDERED FORWARD + Top, no Sort, no key lookup | 552, Stream Aggregate over `UX_Speaker_EventId_Email` (the narrowest) |
| Speakers, name descending | 4, the same index ORDERED BACKWARD, no Sort | 552 |
| Speakers, e-mail ascending / descending | 38 / 39, Index Seek `UX_Speaker_EventId_Email` in order + Top, no Sort, 10 key lookups | 552 |
| Speakers, search "Last0001" (100 matches) | 16 | 2,076: a seek on the event with the two prefixes (first OR last name) as a residual, bounded by the event (known limit) |
| Speakers, last page (10,000) | 2,076 (the index read to the offset) | 552 |
| Speakers, another event (3 rows) | 4 | 4 |
| Speaker duplicate check (ActionId 1) | 3, Index Seek `UX_Speaker_EventId_Email` | |
| Sponsors, name ascending / descending | 3 / 3, Index Seek `IX_Sponsor_EventId_Name` forward / backward + Top, no Sort | 758 |
| Sponsors, sponsorshipType ascending / descending | 3 / 3, Index Seek `IX_Sponsor_EventId_SponsorshipType` forward / backward, no Sort | 758 |
| Sponsors, search "Sponsor0001" (100 matches) | 3, range seek on `IX_Sponsor_EventId_Name` | 5 |
| Sponsors, last page (10,000) | 758 | 758 |
| Sponsors, another event | 3 | 4 |
| Photos, newest first / oldest first | 3 / 3, Index Seek `IX_EventPhoto_EventId` backward / forward + Top, no Sort | 1,212 at 100,000 photos (an event holds at most 200: 3 to 4 reads) |
| Photos, last page (10,000) | 1,212 | 1,212 |
| Photos, another event | 3 | 3 |
| Photo limit check (ActionId 1) | 9 reads: `COUNT` over `TOP (200)` of `IX_EventPhoto_EventId` | |

Known limits (recorded in the script headers and the notes): the speaker search is a prefix of the first OR the last name, so the count reads the whole event range as a residual (an event has a few dozen speakers in practice); deep pages read the index to the offset.

## 5. Coverage check against the phase 3 items (skill section 11)

| Check | Result |
|---|---|
| 1. Endpoints | Every legacy action in scope has a new endpoint or a reason: `get-speakers-details` -> `GetSpeakers` (anonymous part: phase 5), `get-speakers-by-id` -> `GetSpeakerById`, `get-existing-speakers` -> `GetExistingUsers`, `save-speakers` -> `SaveSpeaker` / `UpdateSpeaker`, `delete-speakers` -> `DeleteSpeaker`, MVC `Speakers/UploadFiles` -> `UploadSpeakerLogo` (+ `GetSpeakerLogo`, `DeleteSpeakerLogo`), `get-sponsors-details`, `get-sponsors-by-id`, `save-sponsors`, `delete-sponsors`, MVC `Sponsors/UploadFiles` -> the `Sponsor/*` actions, MVC `PhotoGallery/SaveUniqueFile` -> `UploadPhotos`, `get-photo-gallery` -> `GetPhotos` / `GetPhoto` (anonymous part: phase 5), `delete-photo-gallery` -> `DeletePhoto`. The public `SaveUniqueFile` helper actions of Speakers and Sponsors: dropped (not an action of the page). The stubs and mocks (E-B.2, E-B.3, E-B.11): already Dropped in `MAPPING.md` |
| 2. Procedures | `[EMS].[SpeakersDetails]` (1, 2, 3, 5) and `[EMS].[GetExistingSpeakers]` -> `Event.usp_Speaker_Manage` (1 to 8); `[EMS].[SponsorsDetails]` (1, 2, 3, 5) -> `Event.usp_Sponsor_Manage` (1 to 7); `[EMS].[Event_PhotoGallery]` and `[EMS].[Event_GetPhotoGallery]` (1, 2) -> `Event.usp_EventPhoto_Manage` (1 to 4). No other procedure is reachable from the three pages |
| 3. Pages and routes | `/speakers` -> `event` app `/speakers`, `/add-speaker`, `/edit-speaker`; `/sponsor-list` -> `/sponsors`, `/add-sponsor`, `/edit-sponsor`; `/view-photo-gallery` and `/add-gallery` -> `/photo-gallery` (grid, viewer, Upload Photos card). The legacy add/edit modals are form pages (rule F-21: a form with a file is a page); the card lists are server-bound tables with the logo per row (rule F-14). `MAPPING.md` rows E-B.1, E-B.10, E-B.83, E-B.84: Migrated |
| 4. Fields and validations | Speaker: first and last name required (legacy max 50, now 100 to hold a copied user, P3-3), letters only (now also spaces, apostrophes, hyphens, periods), e-mail required with a format (legacy regex, now the FluentValidation e-mail rule, max 255), job title 250 and profile 500 (as legacy), organization now stored (100), logo `.jpg .jpeg .gif .png` and name 100 (gif dropped, 1 MB enforced, P3-5). Sponsor: name 100 (legacy letters only -> any text without `<` `>`), Title / Associate, Amount / In Kind, amount 10 characters -> at most 9,999,999.99, item name 150, item count 8 digits -> at most 99,999,999, logo 2,000,000 bytes client-only -> 1 MB server (P3-5). Gallery: no legacy limit -> PNG or JPEG, 5 MB, 10 per request, 9 MB per request, 200 per event (P3-6) |
| 5. Grids and filters | Speaker cards (picture, name, job title, e-mail, profile, edit, delete), sponsor logo cards (placeholder without a logo, edit, delete), photo grid with lightbox and delete: every field is in the list results; paging, sort and prefix search are added (the legacy loaded every row) |
| 6. Messages | Legacy `ExistsMessage` -> "A Speaker With This Email Or User Already Exists For This Event."; `SaveSuccessMessage` -> "Saved Successfully." / "Updated Successfully."; `SaveFailedMessage` -> the explicit status of each failure; `DeleteMessage` (confirm) -> the page confirm and "Deleted Successfully."; the photo delete confirm -> the page confirm; the toasts are titled with the page names "Speakers", "Sponsors", "Photo Gallery" |
| 7. Permissions | Legacy: no role check, JWT only, anonymous lists. New: features 8, 9, 10 checked on the server; Read Only and Deny tested (E3-100 to E3-103, `ContentAccessTests`) |
| 8. Side effects | Files: the legacy wrote to the static folder under client names and never deleted; now server names under `Doc_BasePath`, deleted with the logo or photo (P3-8). The in-kind sponsor link to `DonationInKindItems`: phase 8 (P3-14). No mail, no trigger |
| 9. Quality | Build 0 / 0, every test passes, no private method, XML comments on every member, no `inheritdoc`, Title Case messages, ActionIds 1..n without gap, the Swagger-docs test passes |
| 10. Docs | Notes in both places, `Source/Database/2.Script/README.md`, `MAPPING.md` (API rows), `LOG.md`, this file; `SUMMARY.md` and `PHASES.md` are the lead's |

## 6. Defects found and fixed

1. Plan: the speaker e-mail sort read the name index and sorted all rows of the event (2,075 reads): the e-mail unique index was wide and the ORDER BY ended with `Id`, not a key column of it. Fixed in 085 (narrow unique index, order by the unique e-mail): 38 reads. Found by the plan check.
2. Plan: the photo limit check counted every photo of the event (1,212 reads at 100,000). Fixed in 087 with `COUNT` over `TOP (200)`: 9 reads.
3. Hand-test script: `INSERT ... EXEC` cannot capture a procedure that rolls back its own transaction (error 3915); the hand test was rewritten to plain `EXEC` calls. Test code only.

## 7. Open items and cases for the owner (Not Run)

Decisions P3-1 to P3-15 of `PHASE.md` run on their recommended defaults until the owner confirms them. The development database `optionccom_parish` still needs scripts 077 to 087 (only the scratch database was reachable); `e2e-phase3.ps1` is to be run there through the gateway.

| Id | UI case for the owner | Status |
|---|---|---|
| UI-1 | Speakers page: list with logos, event picker and `?eventId=`, Add with "New" and with "Existing User" (search, a user already a speaker disabled), Edit, Delete (confirm), logo upload, replace and remove, validation messages | Not Run |
| UI-2 | Sponsors page: list with logos (initials without a logo), Add / Edit with Title or Associate and Amount or In Kind Gifts (the fields switch), Delete, logo | Not Run |
| UI-3 | Photo Gallery: grid newest first, lightbox, Upload (one or several photos, a refused type or size shows the API message), Delete | Not Run |
| UI-4 | A Read Only user sees no Add, Edit, Delete, Upload or Remove on the three pages; a Deny user does not reach the page | Not Run |
| UI-5 | A Completed event, and an event with the module switched off in Event Settings: the pages are read-only and say why | Not Run |

## Re-run on the legacy database optionccom_ed (2026-11-16)

The Event service runs on the legacy database optionccom_ed (owner decision 2026-11-16; scripts 104 to 108 applied, 077 to 103 never run there). This section is the end-to-end re-run of phase 3 against that database, through the Event API that was already running (not rebuilt, not restarted).

**Environment.** Database optionccom_ed on the legacy SQL Server instance (connection read from the API's `appsettings.Development.json`, password only in the `SQLCMDPASSWORD` variable of the script process, nothing printed). Event API from Visual Studio at `https://localhost:5085` (direct) and the gateway at `http://localhost:5080/event`. Files: the API's `ApplicationFilePath:Doc_BasePath` folder (`D:\CatholicConnectData\Event\`), tiny fictional PNG/JPEG bytes only. Script: `e2e-phase3-ed.ps1` (ported from `e2e-phase3.ps1`; the old script is not to be run on this database). Pre-flight (read only): all ten objects it needs exist (`Event.Speaker`, `Event.Sponsor`, `Event.EventPhoto`, their three `usp_*_Manage` procedures, `Event.fn_EventIsCompleted`, `Event.EventSetting`, `Event.SupportData`, `dbo.Event`) and `Event.usp_Speaker_Manage` is the optionccom_ed version (`OrgId = @ParishId`); no script was applied, no DDL was run.

**Fixtures (all inserted by SQL, all removed in the finally block).** Two fictional organisations in `dbo.Organizations` (current EMS licence), four accounts in `dbo.UserDetails` (organiser A, staff A without EMS access, a deleted account A, organiser B; e-mail `{tag}.{name}@e2e.catholicconnect.local`, random passwords), their lookup rows in `Event.SupportData` (location, category, Planned, Completed with SystemKey 1) and four events in `dbo.Event` (A, B, C of organisation A, D of organisation B) with `Event.EventDetail` and `Event.EventSetting` rows. `dbo.UserDetails` was only inserted into and deleted from (no UPDATE, so the SSO update triggers never fired). The Completed state and the module switches were set by SQL on the fixture rows (the status and settings APIs belong to phase 2); the licence expiry was set by SQL on the fixture organisation and put back.

**Result (87 cases per run, each run with its own random tag).**

| Run | Cases | Pass | Fail | N/A |
|---|---|---|---|---|
| Direct `https://localhost:5085` | 87 | 79 | 0 | 8 |
| Gateway `http://localhost:5080/event` | 87 | 79 | 0 | 8 |

All 79 applicable cases of the old script that still make sense on the ED shape passed on both routes with the same expectations as before (E3-00 to E3-96, E3-105, E3-106 and E3-198 / E3-199: sign-in, 21 anonymous 401s, speakers add / existing user / rules / view / update / list / sort / search / paging / existing-users picker, logos, sponsors, photo gallery list / upload / serve / delete / 200-photo limit, module switches, Completed lock and reopen, event with content deleted, no secret fields from the body). Adaptations to the ED shape: the tenant is `dbo.Organizations` (the organisation id travels in `ParishId`), an existing user is a legacy `dbo.UserDetails` row (E3-17: a row with `IsDeleted = 1`), `CreatedBy` / `UpdatedBy` are the legacy `UserId`, events are inserted by SQL as script 107 defines `dbo.Event`.

New ED cases that passed on both routes: E3-110 (organisation isolation: B sees only its own content; A gets 404 on B's event for list, view, photo and delete; A's list holds no B row; B's speaker is still live), E3-111 (the existing-users picker of B lists only B's account), E3-112 (organisation A's licence expired by SQL: a token issued before is refused with 403 on three reads and four writes, and the speaker, sponsor and photo counts are unchanged), E3-113 (a new sign-in is refused with 403 "Your Account Is Disabled. Contact Your Administrator."), E3-114 (licence renewed: the same token works again; B was never affected).

**N/A cases (8) and why.**

| Case | Reason |
|---|---|
| E3-45b (logo over 1 MB), E3-85b (photos over 5 MB and over 9 MB together) | Not sent: only tiny bytes may be written to the real development folder; the size rules stay covered by the validator unit tests. |
| E3-86 (exactly 5 MB accepted) | It would write a 5 MB file to the real development folder. |
| E3-100 to E3-104 (Read Only / Deny rights, refused writes change nothing) | optionccom_ed has one role (2, Event Manager) with Read/Write on every active page and no `Event.ModuleRight` table (scripts 104 and 106); a Read Only or Deny user cannot exist. The refused writes of E3-90, E3-94 and E3-112 cover "refused writes change nothing". |

**Files.** The uploads were deleted through the API in the same run (logo replace, logo remove, photo delete); the files that stay by design until the event goes (decision P3-8: the logo of a speaker, the photos of events B and D, the remaining photo of event A) were removed by the script in the finally block by the names read from this run's own rows (`E3-198`: own files left 0). After the runs `D:\CatholicConnectData\Event` holds 0 files; the empty folders `Events\Gallery`, `Events\Speakers` and `Events\Sponsors` created by the API remain (the folders `Images` and `Logos` belong to the other phases).

**Cleanup verification.** The script counts its own leftovers (`E3-199`, 0 rows). After the last run an independent `sqlcmd` check found 0 rows with the fixture e-mail, organisation, event, support-data, speaker, sponsor or filler-photo patterns.

**Notes.** An earlier direct run (all 79 applicable cases passed) and a second one (78 of 79: `E3-198` failed because another agent's Phase 1/2 run, working in the same Doc_BasePath at the same time, removed four of its own files between the script's start and end, so the folder total was compared wrongly) were followed by a change of `E3-198` to compare only the files of this run; the two runs recorded in the table are after that change. Defects found: none. Observation for the owner: `dbo.UserDetails` has INSERT triggers `SSOUserInsert` and `EDV_SSOUserInsert` (besides the UPDATE ones in the memory note); the fixture inserts, here and in the phase 0 ED script, fire them and what they write to other databases was not examined.


## N/A cases corrected (2026-11-16)

The owner asked for fewer N/A rows in `e2e-phase3-ed.ps1` (legacy database optionccom_ed). Result on both routes (direct https://localhost:5085 and gateway http://localhost:5080/event): 88 rows, 87 pass, 0 fail, 1 N/A (before: 87 rows, 79 pass, 0 fail, 8 N/A). Every earlier passing case is unchanged.

| Case | Now | How |
|---|---|---|
| E3-45b | Pass | A speaker logo of 1 MB + 1 byte (PNG signature first, built in memory) answers 400 "Invalid Request." with the error "The Logo Must Be At Most 1 MB."; speaker rows and logo names unchanged. |
| E3-85b | Pass | One photo of 5 MB + 1 byte answers 400 with "Each Photo Must Be At Most 5 MB."; two photos of 4.6 MB (9.2 MB together) answer 400 with "The Photos Of One Upload Must Be At Most 9 MB Together."; photo rows and files unchanged. The gateway accepts 10 MB per request, so both reach the validator on both routes. |
| E3-86 | Pass | A photo of exactly 5 MB (5242880 bytes) answers 201 "Saved Successfully.", is on disk with that size, and is deleted through the API in the same case (200 "Deleted Successfully.", row and file gone). |
| E3-100 | Pass (Deny) | Real Deny: two fixture accounts are INSERTed in organisation A (EMSRoleId 3 with IsEMSAccess 1; IsEMSAccess 0 with EMSRoleId 1). Tokens are forged with the claim shape of the Event JwtTokenGenerator (signed with the Development JWT key, read into a variable, never printed) claiming RoleId 2 and RoleId 3. The four speaker reads answer 403 for all three tokens (12 of 12); a forged token of the real organiser with RoleId 2 answers 200 and with RoleId 3 answers 403 (so the refusal comes from the rights check, not from the token shape). |
| E3-101 | Pass (Deny) | Speaker save, update, delete, logo upload and logo delete, with valid bodies, answer 403 for the three tokens (15 of 15). |
| E3-102 | Pass (Deny) | Sponsor list, view, logo, save, update, delete, logo upload and logo delete answer 403 for the three tokens (24 of 24). |
| E3-103 | Pass (Deny) | Photo list, photo, upload and delete answer 403 for the three tokens (12 of 12). |
| E3-104 | Pass | Count and row checksum of the speakers, sponsors and photos of the event are identical before and after all the refused calls: nothing was written, which proves the right is re-read from the database (Event.usp_ModuleRight_GetAccess) on every request and not trusted from the token. |
| E3-100b | N/A | N/A by design: the legacy rights model has Read/Write or Deny only (no Event.ModuleRight table; Read Only does not exist on optionccom_ed). It is the Read Only half of the original E3-100 and E3-103 (reads allowed, writes refused). Covered by the unit tests in `Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests/Security` and by the scratch `e2e-phase3.ps1` cases E3-100 to E3-104. |

Safety: no DDL, no change to `Event.ModuleFeature`; the fixture accounts are INSERT only and are removed by the cleanup (`E3-199`: 0 rows left); the large bodies are made in memory (no temp file); only the 5 MB photo of E3-86 reaches the file folder and the API deletes it in the same case (`E3-198`: 0 own files left). `Invoke-Api` now returns Status 0 with a "transport error" message instead of throwing when the API is unreachable (HTTP transport unchanged).
