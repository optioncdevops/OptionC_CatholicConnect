# Phase 2 - Church profile completion: Parishes, Mission Parishes, General Settings, imports, standards alignment

State: In Progress (started 2026-11-09; parishes and mission parishes built and API-tested; item 2.0 alignment is done (Migrated); General Settings and both imports are built and Tested through the API) | Depends on: phases 0 and 1 | Legacy pages: Parish list / add / edit / profile, Mission Parish list / add / edit, General Settings, Import Vicariate, Import Parish | New objects (planned for the open items): 1 to 2 scripts, 1 table (banners), ~13 endpoints (Settings 5, VicariateImport 3, ParishImport 3, plus the alignment), 3 pages + 2 import pages

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| **2.0** | (no legacy page) **Standards alignment of everything built in phases 0 to 2**, see section 2.1 | - | Diocese app modules to the current frontend standards; backend audit | **Migrated** (2026-11-13: frontend moved to F-1, backend audited; pages not run against the live API) |
| 2.2 | General Settings `/Settings` -> `Settings/GetSettingsbyIdAsync`, `SaveSettingsAsync` | `[Diocese].[GetDioceseSettingDetails]`, `[SaveDioceseSettingDetails]`, `Diocese.DioceseSetting`, `Diocese.BannerImages` | `/settings` -> `DioceseSetting/GetSetting`, `SaveSetting`; `Diocese.DioceseSetting` (exists), `Diocese.BannerImage` | Tested (API, shared development database) |
| 2.3 | Diocese logo / digital signature (orphaned in legacy) -> `Settings/SaveDioceseLogoAsync`, `SaveDigitalSignatureAsync` | `[SaveDioceseSettingDetails]` 1, 2 | in General Settings -> `DioceseSetting/SaveLogo`, `SaveSignature` | Tested (API, shared development database) |
| 2.6 | Vicariate's parishes grid | part of `GetVicariateprofilebyIdAsync` | grid on `/edit-vicariate` -> `Parish/GetParishes?vicariateId=` | Migrated (API tested, grid built) |
| 2.7 | Import Vicariate `/import-vicariate` -> `Vicariates/GetVicariateTemplateAsync`, `ImportVicariateDataAsync`, `GetVicariateImportedDataAsync`, `GetVicariateFinalDataAsync`, `VicariateFinalConfirmationAsync` | `Diocese.DataImport_Vicariate`, `[Diocese].[GetVicarForane]` | `/vicariates/import` -> `VicariateImport/GetTemplate`, `ImportValidate`, `ImportCommit` | Tested (API, shared development database) |
| 2.8 | Parish list `/parish-details` -> `Parish/GetParishDetailsbyDioceseId`, `DeleteParishDetailbyId` | `[Diocese].[GetParishDetails]` 4, 3 | `/parishes` -> `Parish/GetParishes`, `DeleteParish` | Migrated (API tested) |
| 2.9 | Add / Edit Parish `/add-parish-details`, `/edit-parish-details/:id` -> `GetParsihSupportData`, `GetParishDetailbyId`, `SaveParishDetails` | `[Diocese].[GetParishDetails]` 2, `[SaveParishDetails]` | `/add-parish`, `/edit-parish` -> `GetParish`, `GetParishOptions`, `SaveParish`, `UpdateParish` | Migrated (API tested) |
| 2.10 | Parish Profile `/parish-profile/:id` -> `Parish/GetParishProfile` | `[dbo].[GetParishProfileById]` | `/parish-profile` -> `Parish/GetParish` | Migrated (API tested) |
| 2.11 | Import Parish `/import-parish` -> `Parish/GetParishTemplateAsync`, `ImportParishDataAsync`, ... | `Diocese.DataImport_Parish` | `/parishes/import` -> `ParishImport/GetTemplate`, `ImportValidate`, `ImportCommit` | Tested (API, shared development database) |
| 2.12 | Mission Parish list `/sub-parish-details` -> `SubStation/GetSubstationDetailsbyDioceseId`, `DeleteSubstationDetails` | `[Diocese].[GetSubStationDetailsByDioceseId]` | `/mission-parishes` -> `MissionParish/GetMissionParishes`, `DeleteMissionParish` | Migrated (API tested) |
| 2.13 | Add / Edit Mission Parish `/add-sub-parish`, `/sub-parish/:id` -> `GetSubstationDetailsById`, `GetParishDetailsbyParishId`, `SaveSubstationDetails` | `[Parish].[SaveSubStationDetails]` | `/add-mission-parish`, `/edit-mission-parish` -> `MissionParish/*` | Migrated (API tested) |
| 2.14 | Legacy `Parish/GetDioceseDetailsbyId` (thunk `GetDefaultDetailsById` of `ParishAction.js`; no page or component dispatches it, searched 2026-11-13) | - | not needed (the diocese comes from the token) | Dropped (dead code) |

The "Migrated" rows were checked end to end against the Diocese API with 30 parish checks on 2026-11-09 (`MAPPING.md` header). They become `Tested` when the same run is repeated through the gateway and recorded in `TEST.md`; `Verified` only by the owner.

### 2.1 Item 2.0 - standards alignment (do first)

Found on 2026-11-13: the Diocese app was built on 2026-11-09, before the frontend standards were rewritten on 2026-11-10 (F-1 to F-27) and before the owner removed feature mocks and feature tests. The ParishAcutis and Parish apps were reworked; the Diocese app was not. Today it has:

| Finding | Standard | Action |
|---|---|---|
| `mocks/diocese.ts`, `parishes.ts`, `vicariates.ts` and `VITE_DATA_SOURCE` mock branches in the services | F-9: a feature service calls the API only; no feature mock file | remove the three mock files and every `useMockApi` branch of the Diocese services |
| `modules/{diocese,vicariates,parishes}/schema.test.ts`, `app/services/{parishService,vicariateService}.test.ts` | F-7: a feature module carries no test | remove them (the shared `authService.test.ts` is shared code and stays) |
| Services and types in `src/app/services` and `src/app/types` (`dioceseService`, `vicariateService`, `parishService`, `missionParishService`, `diocese.ts`, `vicariate.ts`, `parish.ts`, `missionParish.ts`) | F-1: a feature owns its services, types, validators, utils inside `src/modules/{feature}` | move into the modules, split to `types/`, `validators/` (with limits as named constants), `services/`, `hooks/`, `utils/`, `pages/`, `routes/`, `index.ts` barrel; `schema.ts` becomes `validators/` |
| Module layout `hooks/ pages/ routes.tsx schema.ts` | F-1, F-6, F-12 (Title Case), F-16 to F-27 (stable ids, `location.state` routes, form pages, shared converters) | rework each page to the standard; reference app `parish` (`modules/church-profile`, `mission-parishes`) and `parish-acutis` (`modules/dioceses`, `parishes`) |
| `PENDING_PATHS` placeholder list | no change; shrinks phase by phase | keep |
| Backend | `backend-api-standards` 0.1 to 0.28 | audit, not rewrite: 0 `inheritdoc`, 0 `#pragma` / `SuppressMessage` / `NoWarn` were found by search on 2026-11-13; still to check: ActionIds all `(int)DefaultNumber.X` and in order with no gap, `Params.Common`, DTO / Result inheritance (0.26), Title Case messages, XML comment on every member, `QueryText.cs` empty on purpose |
| Documents | code wins | `MAPPING.md` rows 0.1 and 2.1 name `usp_Authentication_Manage` and `usp_Diocese_Manage`; the code has `usp_Authentication_GetUser` / `ChangePassword` and `usp_Diocese_GetProfile` / `GetOptions` / `UpdateProfile`. Correct the document (done for the two rows when this plan was written) or, if the standard requires `_Manage`, record the deviation |
| Notes | stale counts | `Diocese/backend/SKILL.md` says 125 + 132 tests; the run of 2026-11-13 gives 133 + 147 (see `PHASES.md`) |

Any change to shared code (`src/app`) goes into all six apps, byte-identical (F-15).

## 2. Design (the open items)

- **General Settings (2.2, 2.3).** One page `/settings` (feature 35): the code-prefix block (`IsAutoCode` and the prefixes already in `Diocese.DioceseSetting`), the diocese logo and the digital signature (files under `ApplicationFilePath:Doc_BasePath` for the Diocese service, never a public folder, type and size checked on the server), the banner images (`Diocese.BannerImage`, rows and files in one transaction; the legacy `IsManual` flag meant the opposite of its name and is already named `IsAutoCode`). The Google Calendar fields of the legacy page stay saved as settings but are inert (D4). `usp_DioceseSetting_Manage` (1 get, 2 save, 3 save logo, 4 save signature, 5 banner list, 6 banner add, 7 banner delete). The Parish app's General Settings (`parish`, `modules/general-settings`) is the reference for the page.
- **Imports (2.7, 2.11).** Template, validate, commit as three endpoints each, Excel through the shared helper over BSoft.XlsxForge (D11; reference: ParishAcutis phase 7 `LiturgyReading` import). Validation results are returned per row; commit is one transaction; the legacy vicar-forane check hard-coded to `DioceseId = 1` is fixed (the diocese is the token's); duplicates are checked against the live rows and inside the file (the legacy reset its duplicate flags in later steps). No staging table in `dbo`: one table per import in the `Diocese` schema only if the validate step needs to keep rows between calls (decide at the Designed step; otherwise the file is validated and committed in one request each).
- **Parish pieces still open inside the built parish module:** the parish and mission parish logo upload (with the settings files), the count tiles of the profile (institutes, families, members, councils, groups, communities) and the pastor history come with the phases that own that data (3, 4, 5, 6); the baptism-record guard on parish delete comes with phase 10.

## 3. Optimisations

The legacy imports parsed Excel with GemBox and ACE OLEDB and kept uploads under `wwwroot`; the new ones use BSoft.XlsxForge and the file handler. The legacy settings save wrote banners and settings in separate calls; the new one is one transaction.

## 4. Work breakdown

- [x] Parishes (2.8 to 2.10) and Mission Parishes (2.12, 2.13): scripts 013, 016, 017, 018, 039 applied twice; plan check; Diocese tests; 30 end-to-end checks; frontend modules
- [x] **2.0 alignment** (2026-11-13): mocks and feature tests removed, services and types moved into the modules, pages reworked to F-1 and F-16 to F-27, backend audited (0 inheritdoc, 0 suppressions, ActionIds through DefaultNumber, no inline SQL or parameter names, no private methods), notes corrected; `npm run check` passes in `diocese` (18 files, 66 tests, zero warnings; run from PowerShell), `dotnet build CatholicConnect.slnx --no-incremental` 0 warnings / 0 errors; no shared file changed, so the other apps are untouched
- [x] Database for General Settings: script 077 (`Diocese.BannerImage`, `usp_DioceseSetting_Manage`) applied twice with all 77 scripts to a local SQL Server Express copy (0 failures) and every ActionId exercised; applied twice to the shared development database `optionccom_parish` on 2026-11-13; scripts 078 (`Diocese.usp_VicariateImport_Manage`) and 079 (`Diocese.usp_ParishImport_Manage`) were applied the same way and to the local copy (next free number **080**)
- [x] Backend: DioceseSetting feature (9 endpoints), tests (API 216, Application 201), `dotnet build CatholicConnect.slnx --no-incremental` 0 / 0 and all test projects pass; VicariateImport and ParishImport done (3 endpoints each, API 288 + Application 349 tests in all)
- [x] Frontend: `modules/general-settings` (`/settings`), `npm run check` passes (18 files, 66 tests, zero warnings); `/import-vicariate` and `/import-parish` built; the logo upload in the parish and mission parish forms still to do
- [ ] `e2e-phase2.ps1` direct and through the gateway (covering 2.8 to 2.13 again plus the new items), `TEST.md`, coverage check (skill section 11), `SUMMARY.md`
- [ ] Notes in both places, `MAPPING.md`, `Doc/`

## 5. Definition of done

Gates 1 to 8 of the skill for items 2.0, 2.2, 2.3, 2.6 to 2.14. The owner's click-through stays `Not Run` until the owner runs it. Decision to confirm: D5, D6 (defaults) and the open items of `PHASES.md`.

- **Decision D12 (2.11, taken 2026-11-13, owner delegated it):** the parish file keeps the 14 legacy columns and appends Administrator First Name, Last Name, Email and Password (all required, the rules of the add form), because a new parish needs an administrator login and the legacy file had none; see `Doc/Migration/DiocesePortal/README.md` D12.
