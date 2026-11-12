# Phase 2 - Church profile

State: Testing (built and tested through the API and the database on 2026-11-11; the owner's click-through open) | Depends on: phase 0 (sign-in, rights, `FeatureAccessFilter`), phase 1 (the file handling pattern of banners and photos) | Legacy pages: Diocese details, Vicariate details, Parish details and edit, Mission parishes and form, Our pastors (`Doc/Migration/ParishPortal/Inventory/B_profile_people_institutes.md` section 1.C) | New objects (planned): 2 scripts, 3 procedures over the shared `dbo` tables (no new table), 13 endpoints, 6 pages

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| 2.1 | Diocese details `diocese-details` (read only) -> `ParishVicariate/GetDioceseDetailsByParishId` | `[Parish].[GetDioceseDetailsInChurchProfile]` | `/diocese` -> `ChurchProfile/GetDiocese`; `Parish.usp_ChurchProfile_Get` 1 | Tested |
| 2.2 | Vicariate details `vicariate-details` (read only) -> `ParishVicariate/GetParishVicariateById` | `[Parish].[GetvicariatesProfile]` | `/vicariate` -> `ChurchProfile/GetVicariate`; `Parish.usp_ChurchProfile_Get` 2 | Tested |
| 2.3 | Parish details `parish-details`, `parish-profile` -> `Parish/GetParishProfile`, `ParishVicariate/GetParishProfileById`, `SubStation/GetSubstationDetails` | `[dbo].[GetParishProfileById]`, `[Diocese].[GetParishDetails]` (5), `[Parish].[GetSubStationDetails]` | `/parish` -> `ParishProfile/GetParishProfile`, `GetParishLogo`; `Parish.usp_ParishProfile_Manage` 1, 4 | Tested |
| 2.4 | Edit parish profile `edit-parish-profile/:parishId/:dioceseId` -> `Parish/GetParishDetailbyId`, `GetParsihSupportData`, `SaveParishDetails` | `[Diocese].[GetParishDetails]` (2), `[GetParishSupportDetails]`, `[SaveParishDetails]` (`@IsFromParish = 1`) | `/edit-parish` -> `ParishProfile/GetParishProfile`, `GetParishOptions`, `UpdateParishProfile` (multipart with the logo); `Parish.usp_ParishProfile_Manage` 2, 3 | Tested |
| 2.5 | Mission parishes `sub-parish-details`, `view-substation-profile` -> `SubStation/GetSubstationDetails`, `DeleteSubstationDetails` | `[Parish].[GetSubStationDetails]`, `[DeleteSubStationDetails]` | `/mission-parishes` -> `MissionParish/GetMissionParishes`, `DeleteMissionParish`; `Parish.usp_MissionParish_Manage` 5, 3 | Tested |
| 2.6 | Add / edit mission parish (five routes) -> `SubStation/GetSubstationDetailsById`, `Parish/GetParsihSupportData`, `SubStation/SaveSubstationDetails` | `[Parish].[GetSubStationDetailsByParishId]`, `[Diocese].[GetParishSupportDetails]`, `[Parish].[SaveSubStationDetails]` | `/add-mission-parish`, `/edit-mission-parish` -> `MissionParish/GetMissionParish`, `GetMissionParishOptions`, `SaveMissionParish`, `UpdateMissionParish`; `Parish.usp_MissionParish_Manage` 4, 6, 1, 2 | Tested |
| 2.7 | Our pastors `view-our-pastors` -> `Parish/GetPriestHistoryDetails` | `[Parish].[PastorHistory]` over `Diocese.PriestHistoryDetailsXref` | `/our-pastors` -> `ParishProfile/GetPastors` (the current pastor and clergy); `Parish.usp_ParishProfile_Manage` 5. The history of past pastors waits for the priest history of the Diocese portal (no table yet) | Tested (history Deferred) |
| 2.8 | Ordained priests (menu 35, no route) | - | Dropped (P8) | Dropped |

Dropped: the diocese selector of the edit form (a parish never moves itself to another diocese), the parish code edit (never saved by the legacy either), the settings and registration flags the legacy form re-sent from hidden state, the legacy `parish-profile` read-only duplicate (one profile page), the image upload of a mission parish (the Diocese portal has none; the logo belongs to the parish).

## 2. Design

- **Procedures** (`061_Parish_ChurchProfile.sql`, `062_Parish_MissionParish.sql`): no new table; everything the legacy pages showed exists in `dbo.Parish`, `dbo.ParishClergy`, `dbo.Diocese`, `dbo.Vicariate`, `dbo.UserDetails` of the earlier migrations. The counters of people, ministries and institutes come with their phases. `usp_ChurchProfile_Get` (1 diocese, 2 vicariate, each with the counts that exist today); `usp_ParishProfile_Manage` (1 profile with clergy and mission parishes, 2 update in one transaction with the pastor and clergy rules of `Diocese.usp_Parish_Manage`, the clergy rows replaced, the logo kept / replaced / removed, 3 options, 4 logo file name, 5 pastors); `usp_MissionParish_Manage` (the Diocese portal's rules scoped to the token's parish; the codes from the same diocese setting and counter; a delete refused while users are attached).
- **Backend**: `ChurchProfileController` (`GetDiocese` with feature 31, `GetVicariate` with feature 32: the attribute on the action), `ParishProfileController` (feature 33: `GetProfile`, `GetOptions`, `GetLogo`, `UpdateParish` multipart; `GetPastors` with feature 101 on the action), `MissionParishController` (feature 34: `GetMissionParishes`, `GetMissionParish`, `GetOptions`, `SaveMissionParish`, `UpdateMissionParish`, `DeleteMissionParish`). The parish comes from the token everywhere; the place rules (`ParishPlaceBaseDTOValidator`) are shared by the parish and the mission parish forms; the logo follows the banner pattern (`Parishes/Logos/{guid}{ext}`, PNG or JPEG, 1 MB, the previous file removed).
- **Frontend** (`parish` app): `modules/church-profile` (`/diocese`, `/vicariate`), `modules/parish-profile` (`/parish`, `/edit-parish`), `modules/mission-parishes` (`/mission-parishes`, `/add-mission-parish`, `/edit-mission-parish` with the id in `location.state`, F-22), `modules/our-pastors` (`/our-pastors`); the prototype `modules/parishes`, `app/services/parishService.ts` (+ test), `app/types/parish.ts` and `mocks/parishes.ts` removed; the dashboard keeps the "My Profile" button and loses the prototype figures (phase 13 brings the real ones).

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Parish id from the browser; the controllers anonymous (`ParishVicariate`, `SubStation`, `Parish` `[AllowAnonymous]`) | the parish from the token; `[Authorize]` and the feature right on every action |
| The diocese counters counted every diocese's members and the inactive councils; the bishop message failed with two rows | the counts that exist (parishes, mission parishes, vicariates) computed for the parish's diocese; the people counters come with their phases |
| The vicariate read threw when the parish had none | an empty answer the page shows as "No Vicariate" |
| The profile as one nested XML document with a scalar function per counter | three result sets read by Dapper |
| The edit form could move the parish to another diocese and re-sent settings it did not show; the pastor xref tables deleted and re-inserted from comma lists without a transaction | the diocese and the code never change; one transaction; the clergy from JSON arrays with the Diocese portal's validity rules |
| Mission parish codes counted deleted rows; duplicates checked among deleted rows; the main parish's state and country shown on the edit; delete without a check of the attached users | the diocese counter; duplicates among live rows; the mission parish's own address; the delete refused while users are attached |
| Pastor history by `YEAR()` on a varchar (non-SARGable) | the current clergy; the history with the Diocese priest history (deferred) |

## 4. Work breakdown

- [x] Database: scripts 061, 062 applied twice
- [x] Backend, tests, build 0 / 0 (Parish 403 API + 221 Application tests; solution 2,823)
- [x] End to end: `e2e-phase2.ps1` 43 / 43 direct and 43 / 43 through the gateway
- [x] Frontend: the four modules, the prototype removed, `npm run check` in the six apps (the shared `Fact` and `joinFilled`)
- [x] Notes in both places, `MAPPING.md`, `TEST.md`, `SUMMARY.md`
- [ ] The owner's click-through (`TEST.md` UI-1 to UI-10)

## 5. Definition of done

The gates of skill section 6 for the seven items; the owner's click-through of the six pages stays `Not Run` until the owner runs it.
