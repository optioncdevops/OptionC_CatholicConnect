# Phase 2 - test plan and results

## 1. Scope and environment

Items 2.1 to 2.7 of `Doc/Migration/ParishPortal/MAPPING.md` (Diocese, Vicariate, Parish profile and edit, Mission Parishes list and form, Our Pastors). Run on 2026-11-11 against the development database `optionccom_parish`, the Parish API (port 5084, `http` profile for the direct run, `https` profile behind the gateway) and the gateway (port 5080). The browser click-through was **not** run (the owner does it; cases UI-1 to UI-10 are `Not Run`).

| Item | Value |
|---|---|
| Database scripts | 061, 062 (no new table) |
| Commands | `dotnet build CatholicConnect.slnx --no-incremental`, `dotnet test CatholicConnect.slnx --no-build`, `npm run check` (in the six apps), `Source/Tests/E2E/Parish/phase-2-church-profile/e2e-phase2.ps1` (direct and `-BaseUrl http://localhost:5080/parish`) |
| Secrets | none in this file; the script reads the database login from the Parish API user-secrets and generates its own passwords; the logo folder comes from `appsettings.Development.json` (`ApplicationFilePath:Doc_BasePath`) |

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| `CatholicConnect.Parish.Application.Tests` | `dotnet test` | **221 passed**, 0 failed (151 before this phase + 70 of this phase) |
| `CatholicConnect.Parish.API.Tests` | `dotnet test` | **403 passed**, 0 failed (286 before + 117 of this phase; includes the Swagger documentation check of every controller and action) |
| Whole solution | `dotnet build CatholicConnect.slnx --no-incremental` | **0 errors, 0 warnings** |
| Whole solution | `dotnet test CatholicConnect.slnx --no-build` | every project passed, 2,823 tests: Unified 600, Core 230, Gateway 85, Diocese API 126, Diocese Application 137, ParishAcutis API 715, ParishAcutis Application 299, Parish API 403, Parish Application 221, DPCommon 2, EDCommon 2, Event API 1, EventAcutis API 1, Donor API 1 |
| `parish` app | `npm run check` | typecheck, ESLint (0 warnings), **75 tests in 17 files**, production build: pass |
| `diocese`, `parish-acutis`, `event-acutis`, `event`, `donor` | `npm run check` | pass: 90 / 42 / 42 / 42 / 42 tests; the shared `layout/Fact.tsx`, `utilities/valueConvert.ts` and the `/components` page are byte-identical in the six apps |

What the unit tests cover, per feature: controller (verbs, `[Authorize]`, the feature on the class or on the action (Diocese 31, Vicariate 32, Our Pastors 101), one-line delegation, status to HTTP, no parish, diocese, code, user or audit value in any request DTO, the file answer of the logo, `[FromForm]` on the update), access (the real `FeatureAccessFilter` against the 13 actions: Deny 403, Read Only reads only, Read/Write all, no user 401, no anonymous action), validators (every place rule and message: required fields, column sizes, dates not in the future and in order, the United States zip, the phones with 10 digits, the e-mail, the website with http or https, a priest chosen once, the logo by signature, extension and size; the mission parish code and id rules; the paging query), service (every procedure outcome with its exact status code and message, the unauthenticated refusal, the exception path, the logo stored under a server name and removed after a refusal, a replacement or `RemoveLogo`, a failed cleanup that does not change the answer).

## 3. Cases

`Required` = must pass before the phase closes. Results are from this session.

### Database

| Id | Req | Case | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 061 and 062 apply | `sqlcmd -C -I -b -i` each script | exit 0 | exit 0, both | Pass |
| DB-2 | Yes | Scripts are re-runnable | apply each script a second time | exit 0, the procedures re-created | exit 0 | Pass |
| DB-3 | Yes | Row-level checks of every ActionId | `e2e-phase2.ps1` (the API runs the 2 + 5 + 6 actions of the three procedures: success, not found, duplicate, invalid, in use, code generation) | as the cases below | as the cases below | Pass |
| DB-4 | Yes | Plan check on 100,000 rows | in a transaction: a temporary main parish, 100,000 mission parishes under it, `SET STATISTICS IO ON`, `usp_MissionParish_Manage` 5 (page 1 default sort; page 500 with a search prefix and the city sort), `usp_ParishProfile_Manage` 1, `usp_ChurchProfile_Get` 1, `ROLLBACK` | the list reads the `IX_Parish_MainParishId` range once per statement, no table scan of `dbo.Parish` as a whole | list page: `Parish` scan count 1, **1,585 logical reads** (the page) + 1,585 (the count) for 100,000 rows under one parent (the sort over the parent's rows is unavoidable; a real parish has a handful); profile: 3 reads for the parish, 2 for the clergy, 1,666 for the unpaged mission parish list (bounded by domain); diocese: 856 for the two counts; 0 rows left after the rollback | Pass |
| DB-5 | Yes | No `SELECT *`, cursor, `NOLOCK`, dynamic SQL; objects in the `Parish` schema; no new object in `dbo` | search of scripts 061 and 062 | none | none (the `dbo.Parish`, `dbo.ParishClergy`, `Diocese.CodeCounter` rows are written through the shared tables the Diocese and Acutis portals use) | Pass |
| DB-6 | Yes | Diocese and ParishAcutis procedures unaffected | their tests | pass | Diocese 126 + 137, ParishAcutis 715 + 299 pass | Pass (unit) |

### API (`e2e-phase2.ps1`, 43 cases, run twice: direct on 5084 and through the gateway on 5080, both 43 / 43)

Setup: a fictional diocese with its code setting (automatic codes, prefix `MP-`), a bishop, a vicar, three free pastors (one inactive), an associate and an assistant pastor, a second parish with its own pastor, the test parish in the vicariate, an administrator, a staff member (Read Only on Diocese, Parish and Mission Parishes; Deny on Vicariate and Our Pastors through parish rows) and a member (no right) with random passwords; everything is removed in the `finally` block (rows and the logo files). Parity: each expected value is the legacy rule from Inventory B unless the "Legacy" column says what changed.

| Id | Req | Case | Expected | Actual (both runs) | Legacy | Status |
|---|---|---|---|---|---|---|
| E2-00 | Yes | Setup: the three accounts sign in | 200, 200, 200 | as expected | - | Pass |
| E2-01 | Yes | GetDiocese without a token | 401 | 401 | anonymous controller | Pass |
| E2-02 | Yes | GetDiocese as a member | 403 "You Do Not Have Permission To Perform This Action." | as expected | no check | Pass |
| E2-03 | Yes | GetDiocese as the administrator | 200, the diocese with the bishop, 2 parishes, 0 missions, 1 vicariate, the state and country names | as expected | counted every diocese's members, the inactive councils; two bishop messages failed | Pass |
| E2-04 | Yes | Staff: Read Only on Diocese reads, Deny on Vicariate refused | 200, 403 | as expected | - | Pass |
| E2-05 | Yes | GetVicariate as the administrator | 200, the vicariate with the vicar, 1 parish, 0 missions, the diocese name, the notes | as expected | - | Pass |
| E2-06 | Yes | GetVicariate when the parish has no vicariate | 404 "The Parish Has No Vicariate." | as expected | the procedure threw | Pass |
| E2-10 | Yes | GetParishProfile without a token, as a member | 401, 403 | as expected | anonymous | Pass |
| E2-11 | Yes | GetParishProfile | 200, the code, the diocese and vicariate names, no pastor, 0 clergy, hasLogo false, 0 missions, the state name | as expected | one XML document | Pass |
| E2-12 | Yes | GetParishOptions | the vicariate; pastors A and B, not C (another parish's) nor the inactive one; clergy A, the associate and the assistant, not the member; country 1 has states; states listed | as expected | every user of the diocese offered | Pass |
| E2-13 | Yes | GetParishLogo without a logo | 404 | 404 | a public path | Pass |
| E2-14 | Yes | UpdateParishProfile with an empty form | 400 | 400 | - | Pass |
| E2-15 | Yes | UpdateParishProfile as staff (Read Only) | 403 | 403 | Save disabled in the browser | Pass |
| E2-16 | Yes | Update with the pastor, an associate, an assistant and a PNG logo | 200 "Updated Successfully."; renamed, pastor A, 3 clergy with the pastor first, hasLogo; the pastor's user moved to the parish, 2 clergy rows, the code and diocese unchanged, the logo under a server name, 1 file more | as expected | the diocese could change; comma lists without a transaction | Pass |
| E2-17 | Yes | GetParishLogo | 200 image/png, the same bytes | as expected | - | Pass |
| E2-18 | Yes | A JPEG replaces the PNG | 200, image/jpeg, the same file count (the previous file removed) | as expected | files piled up | Pass |
| E2-19 | Yes | A logo over 1 MB; a PNG named .gif | 400, 400 | as expected | extension in the browser only | Pass |
| E2-20 | Yes | The pastor also chosen as an associate | 400 | 400 | - | Pass |
| E2-21 | Yes | The pastor of another parish; the new logo discarded | 422 "The Selected Pastor, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish."; the same file count | as expected | accepted | Pass |
| E2-22 | Yes | An inactive pastor; a member as assistant | 422, 422 | as expected | accepted | Pass |
| E2-23 | Yes | A vicariate of another diocese | 422 "The Selected Vicariate Is Not Valid For This Diocese." | as expected | accepted | Pass |
| E2-24 | Yes | A state of another country; no state for a country with states | 422 "The Selected State Does Not Belong To The Country.", 422 "State Is Required For The Selected Country." | as expected | no pair check | Pass |
| E2-25 | Yes | The e-mail of another parish | 409 "A Parish Or Mission Parish With This Email Already Exists." | as expected | - | Pass |
| E2-26 | Yes | A 4-digit United States zip, a website without http, an establishment before the start | 400, 400, 400 | as expected | browser only | Pass |
| E2-27 | Yes | GetPastors: member and staff (Deny) refused; the administrator | 403, 403, 200 with Pastor, Associate Pastor, Assistant Pastor | as expected | anonymous | Pass |
| E2-28 | Yes | RemoveLogo with no pastor, clergy or vicariate | 200; hasLogo false, 0 clergy, no vicariate, the landline saved; logo 404; 0 clergy rows, LogoFileName NULL, 1 file fewer | as expected | - | Pass |
| E2-40 | Yes | GetMissionParishes without a token, as a member | 401, 403 | as expected | anonymous | Pass |
| E2-41 | Yes | GetMissionParishOptions as staff | 200, isAutoCode true, prefix MP-, the main parish's country and state, countries and states | as expected | the main parish's state shown on the edit | Pass |
| E2-42 | Yes | SaveMissionParish with an empty form; as staff | 400, 403 | as expected | - | Pass |
| E2-43 | Yes | Save with automatic codes (the typed code ignored) | 201 "Saved Successfully.", the new id; code MP-1, the state name | as expected | the code counted deleted rows | Pass |
| E2-44 | Yes | A second mission parish | 201, code MP-2 | as expected | - | Pass |
| E2-45 | Yes | The e-mail of a parish | 409 | as expected | - | Pass |
| E2-46 | Yes | A state of another country; no state | 422, 422 with the messages | as expected | - | Pass |
| E2-47 | Yes | Manual codes: none typed, the main parish's code, a free code | 422 "Id Is Required.", 409 "A Parish Or Mission Parish With This Id Already Exists.", 201 | as expected | duplicates checked among deleted rows only | Pass |
| E2-48 | Yes | A page of 2 of 3, the search by code prefix, the sort by city, an oversized page | 2 of 3; 2 found; Alphaville first; 400 | as expected | client-side table | Pass |
| E2-49 | Yes | GetMissionParish with an unknown id, with a main parish's id | 404, 404 | as expected | any id | Pass |
| E2-50 | Yes | The profile and the diocese count the new mission parishes | profile 3 (count 3), diocese 3 | as expected | - | Pass |
| E2-51 | Yes | UpdateMissionParish as staff, with id 0, then valid (the code never changes) | 403, 400, 200 "Updated Successfully."; renamed, code MP-1 | as expected | - | Pass |
| E2-52 | Yes | Update with an unknown id, a used e-mail, a main parish's id | 404, 409, 404 | as expected | - | Pass |
| E2-53 | Yes | Delete while a user is attached | 409 "This Mission Parish Has Users And Cannot Be Deleted." | as expected | no check | Pass |
| E2-54 | Yes | Delete as staff, by the administrator, again | 403, 200 "Deleted Successfully.", 404; 2 left, soft deleted | as expected | - | Pass |
| E2-55 | Yes | Delete with the id of another parish | 404, the parish untouched | as expected | - | Pass |
| E2-99 | Yes | Cleanup | 0 rows left; no logo file left | 0; none | - | Pass |

### Frontend (for the owner; the pages were not clicked through by an agent)

| Id | Req | Case | Steps | Expected | Status |
|---|---|---|---|---|---|
| UI-1 | Yes | Diocese page | sign in as a parish administrator, open Parish Profile > Diocese | the three count tiles, the Diocese Information and Contact Details cards, the history when there is one | Not Run |
| UI-2 | Yes | Vicariate page | Parish Profile > Vicariate; then with a parish that has no vicariate | the counts and the cards; the empty state "The Parish Has No Vicariate." | Not Run |
| UI-3 | Yes | Parish page | Parish Profile > Parish | the logo (initials until one is uploaded), the id, patron, diocese, vicariate, pastor, dates, the contact details, the Pastor And Clergy card with the role badges, the Mission Parishes card with "View Mission Parishes", "Edit Parish" for a Read/Write role only | Not Run |
| UI-4 | Yes | Edit Parish | Edit Parish, change the name, choose a vicariate, a pastor, associates and assistants, upload a PNG, Save | the id and the diocese read only; the toast "Edit Parish" / "Updated Successfully."; back on the Parish page with the new values and the logo | Not Run |
| UI-5 | Yes | Edit Parish refusals | choose the pastor again as an associate; a 4-digit zip with the United States; Remove Logo then Save | the inline error and the error toast; the API's 422 in the form alert for a server rule; the logo gone after the save | Not Run |
| UI-6 | Yes | Mission Parishes list | Parish Profile > Mission Parishes | the server-bound grid (id, name, patron, establishment date, city, mobile), search, sort, paging; Add for a Read/Write role | Not Run |
| UI-7 | Yes | Add Mission Parish | Add Mission Parish with the diocese generating codes, then with manual codes | no Id field with automatic codes (the code appears in the grid as prefix + number); the Id field required with manual codes; the main parish's country and state preselected; the toast "Mission Parish Details" / "Saved Successfully." | Not Run |
| UI-8 | Yes | Edit and delete a mission parish | Edit (the id read only), rename, Save; Delete, confirm | "Updated Successfully."; the confirmation dialog; "Deleted Successfully."; a mission parish with users shows the API's 409 | Not Run |
| UI-9 | Yes | Read Only role | a role with Read Only on Parish and Mission Parishes | no Edit Parish, the edit form without Save, the grid without Add or Delete, Edit shown as View | Not Run |
| UI-10 | Yes | Our Pastors | Parish Profile > Our Pastors | the pastor first with the Pastor badge, then the associates and assistants with their e-mail; the empty state before a pastor is assigned | Not Run |

## 4. Coverage check (skill section 11)

1. **Endpoints.** Inventory B section 1.C: `ParishVicariate/GetDioceseDetailsByParishId` -> `ChurchProfile/GetDiocese` (2.1); `ParishVicariate/GetParishVicariateById` -> `ChurchProfile/GetVicariate` (2.2); `Parish/GetParishProfile`, `ParishVicariate/GetParishProfileById`, `SubStation/GetSubstationDetails` (profile part) -> `ParishProfile/GetParishProfile` + `GetParishLogo` (2.3); `Parish/GetParishDetailbyId`, `GetParsihSupportData`, `SaveParishDetails` -> `ParishProfile/GetParishProfile`, `GetParishOptions`, `UpdateParishProfile` (2.4); `SubStation/GetSubstationDetails`, `DeleteSubstationDetails` -> `MissionParish/GetMissionParishes`, `DeleteMissionParish` (2.5); `SubStation/GetSubstationDetailsById`, `Parish/GetParsihSupportData`, `SubStation/SaveSubstationDetails` -> `MissionParish/GetMissionParish`, `GetMissionParishOptions`, `SaveMissionParish`, `UpdateMissionParish` (2.6); `Parish/GetPriestHistoryDetails` -> `ParishProfile/GetPastors` (2.7, the history deferred); `ParishSetting/SaveParishLogoAsync` (phase 1 left it to 2.3) -> the logo part of `UpdateParishProfile`. Every row of `MAPPING.md` section 2 is `Tested` (2.8 Dropped).
2. **Procedures.** `[Parish].[GetDioceseDetailsInChurchProfile]`, `[GetvicariatesProfile]` -> `usp_ChurchProfile_Get`; `[dbo].[GetParishProfileById]`, `[Diocese].[GetParishDetails]` (2, 5), `[GetParishSupportDetails]`, `[SaveParishDetails]` -> `usp_ParishProfile_Manage`; `[Parish].[GetSubStationDetails]`, `[GetSubStationDetailsByParishId]`, `[SaveSubStationDetails]`, `[DeleteSubStationDetails]` -> `usp_MissionParish_Manage`; `[Parish].[PastorHistory]` -> `usp_ParishProfile_Manage` 5 for the current clergy, the history deferred. No reachable legacy procedure of these pages is without a row.
3. **Pages and routes.** `diocese`, `vicariate`, `parish`, `mission-parishes`, `our-pastors` are routes of the `parish` app and removed from `PENDING_PATHS` (63 left); `edit-parish-profile/:parishId/:dioceseId` -> `/edit-parish` (no id: the token's parish); the five legacy mission parish form routes -> `/add-mission-parish` and `/edit-mission-parish` with the id in `location.state` (F-22); `parish-profile` (read-only duplicate) merged into `/parish`; `priests` (2.8) Dropped.
4. **Fields and validations.** Parish and mission parish: name and patron required, 250; start and establishment dates required, not in the future, the establishment not before the start (legacy: max today, min start date in the browser); address line 1 and city required, 255 / 100; country required, the state required and of the country only where the country has states (legacy: both required, no pair check); zip required, 10, the United States format for country 1; mobile required with 10 digits, the landline the same when given; e-mail required, valid, unique among parishes; website http or https when given; landmark 255; the logo PNG or JPEG by signature, 1 MB (legacy: extension and size in the browser); the pastor and clergy valid priests of the diocese, a priest chosen once; the mission parish code 20, required only with manual codes, never changed (legacy: the same in the browser, duplicates among deleted rows); the paging query within the backend limits.
5. **Grids and filters.** Mission Parishes: the legacy client-side grid (Id, Name, Patron, Establishment Date, Mobile Number, Edit / Delete) becomes a server-bound grid with the city column, search by id or name prefix and sort on the whitelisted keys; the export comes with phase 13 (README question 12). Our Pastors: the legacy history grid becomes the current clergy grid (client mode, bounded). The Diocese, Vicariate and Parish pages have no grid.
6. **Messages.** "Updated Successfully", "Saved successfully", "Deleted successfully", "Unable to ...", "Parish Code already exists", "Email already exists", "Are you sure to delete this record?" -> the `ErrorMessages` standard texts, the `ParishMessages` constants (`NoVicariate`, `ParishEmailExists`, `ParishCodeExists`, `ParishCodeRequired`, `ParishVicariateInvalid`, `ParishClergyInvalid`, `MainParishInvalid`, `MissionParishInUse`, `StateNotInCountry`, `StateRequired`, the place and logo texts) and the `ConfirmDialog` texts; the save-failed toasts become the 4xx messages of the API.
7. **Permissions.** Features 31 (Diocese), 32 (Vicariate), 33 (Parish), 34 (Mission Parishes) and 101 (Our Pastors) are guarded by `[FeatureAccess]` (31, 32 and 101 on the action): Deny, Read Only and Read/Write tested by the access tests and by E2-02, 04, 10, 15, 27, 40, 42, 51, 54; the legacy controllers were anonymous and took the parish id from the browser.
8. **Side effects.** The logo file under `Parishes/Logos` with a server-chosen name, removed after a replacement, a removal or a refusal (E2-16, 18, 21, 28); the pastor's `dbo.UserDetails.ParishId` set to the parish (E2-16); the clergy rows replaced in the transaction; the diocese counter advanced per generated code (E2-43, 44); a soft delete (E2-54); no mail, no trigger.
9. **Quality.** Build 0 / 0, every test passes, no private method in the service projects, XML comments on every member, no `inheritdoc`, Title Case messages, `npm run check` in the six apps, the shared files byte-identical; no `Password=`, `Pwd=` or bearer token in a new file.
10. **Docs.** `MAPPING.md` section 2, `PHASES.md`, this folder (`PHASE.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`, `e2e-phase2.ps1`), the Parish and Platform notes (backend, database, frontend), `Doc/Backend/README.md`, `Doc/Migration/ParishPortal/README.md`, `Source/Database/2.Script/README.md`.

## 5. Defects found

- `ParishPlaceBaseDTOValidator`: the `When(StartedOn is not null)` of the establishment-date rule applied to the whole chain and hid "Establishment Date Is Required." when both dates were missing (found by the validator test): scoped to the comparison with `ApplyConditionTo.CurrentValidator`.
- A `[Theory]` of the access tests took a `Type` parameter and failed CA1062 (the build treats it as an error): it takes the controller name.
- `ParishFormPage` first used `FormTextField` for the read-only Id and Diocese fields (no `control`): replaced by `TextField` with `readOnly disabled`.

## 6. Result

Database (two scripts twice, the plan check), API (43 cases direct and through the gateway) and frontend checks (six apps) pass. The phase stays `Testing` until the owner runs UI-1 to UI-10.
