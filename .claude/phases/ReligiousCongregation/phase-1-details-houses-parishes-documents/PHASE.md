# Phase RC1 - Presence details, houses, parishes, documents

State: **Closed** 2026-11-19 (the owner click-through T20 is the owner's review) | Depends on: RC0 (`dbo.Congregation`, `dbo.CongregationPresence`, the Diocese controllers on RC11 bases, the diocese module `congregations`) | Legacy pages: none (new module); RC10 retires the legacy `Diocese.Institute` list | New objects: 5 tables (2 lookups), 3 procedures and a new version of 1, 1 one-time conversion script, 40 Diocese routes (20 actions x 2 menus), 2 pages and 4 tabs in `diocese`

Design reference: `Doc/Migration/ReligiousCongregation/README.md` decisions RC10, RC11, RC13; sections 5.1 (house and document types), 5.3 (`CongregationHouse`, `CongregationParish`, `CongregationDocument`), 5.4, 6.2, 7.1.

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC1.1 | `/edit-religious-{men|women}-congregation` (edit form), `/religious-{men|women}-congregation` (Congregation Details: Profile tab) | `{Men|Women}Congregation/GetCongregation`, `UpdateCongregation`, `GetCongregationOptions` (presence actions 4, 2, 6) | `dbo.usp_CongregationPresence_Manage` version 2 (script 151): master card and counts in action 4, `HouseCount` in action 5, delete refused (-4) with houses, parish links or documents | Built |
| RC1.2 | Houses tab (list, Add / Edit House modal, Delete) | `{Men|Women}CongregationHouse/*` (6) | `dbo.CongregationHouseType` (lookup), `dbo.CongregationHouse`, `dbo.usp_CongregationHouse_Manage` (1 to 6) | Built |
| RC1.3 | Parishes tab (list, Add / Edit Parish modal, End Link, Delete) | `{Men|Women}CongregationParish/*` (6) | `dbo.CongregationParish` (RC13), `dbo.usp_CongregationParish_Manage` (1 to 6) | Built |
| RC1.4 | Documents tab (list, Upload Document modal, Download, Delete) | `{Men|Women}CongregationDocument/*` (5) | `dbo.CongregationDocumentType` (lookup), `dbo.CongregationDocument`, `dbo.usp_CongregationDocument_Manage` (1 to 5) | Built |
| RC1.5 | Congregations tab: Houses column | (list of RC1.1) | (script 151) | Built |
| RC1.6 | Institutes menu (12) hidden | Institutes API unchanged | `152_Diocese_Institute_Retire.sql` (RC10: live institutes to pending requests with `LegacyInstituteId`; `Diocese.ModuleFeature` 12 `IsActive = 0`) | Built |

## 2. Design

### 2.1 Scripts

| Script | Content |
|---|---|
| `149_dbo_CongregationHouse.sql` | lookups `dbo.CongregationHouseType` (9 rows), `dbo.CongregationDocumentType` (5 rows) by `MERGE`; tables `dbo.CongregationHouse`, `dbo.CongregationParish`, `dbo.CongregationDocument` with keys, checks and indexes |
| `150_dbo_CongregationHouse_Manage.sql` | `dbo.usp_CongregationHouse_Manage`, `dbo.usp_CongregationParish_Manage`, `dbo.usp_CongregationDocument_Manage` |
| `151_dbo_CongregationPresence_Manage_V2.sql` | `dbo.usp_CongregationPresence_Manage` version 2 (144 is applied and was not edited) |
| `152_Diocese_Institute_Retire.sql` | RC10 one-time, re-runnable conversion and the Institutes menu hidden |

### 2.2 Procedures (ActionIds in order, no gap)

| Procedure | Actions and codes |
|---|---|
| `dbo.usp_CongregationHouse_Manage` | 1 insert, 2 update, 3 delete, 4 get, 5 list (presence; active filter; search name prefix; sort name, type, parish, city, establishedOn, active), 6 options (house types, then the active houses of the presence). Codes: 0 not found, -5 parish not in the diocese, -6 house type, -7 closed before established, -99 name used. The refusal for current residents comes with the assignments (RC4) |
| `dbo.usp_CongregationParish_Manage` | 1 insert, 2 update, 3 end, 4 delete, 5 list (presence; kind and current / ended filters; search parish name prefix; sort parish, linkKind, startedOn, agreementValidTo, endedOn), 6 parish options (parishes of the diocese by prefix, max 20; with a presence its open links are left out). Codes: 0, -5 parish, -7 dates, -8 Entrusted on women, -97 already ended, -98 parish already entrusted, -99 already linked |
| `dbo.usp_CongregationDocument_Manage` | 1 insert, 2 delete (returns the stored file name), 3 get (download), 4 list (presence; type filter; search title prefix; sort title, type, documentDate, validTo), 5 type options (added: the design listed 1 to 4; the upload dialog needs the types). Codes: 0, -5 house of another presence, -6 type, -7 valid-to before the date |
| `dbo.usp_CongregationPresence_Manage` v2 | actions unchanged; 3 refuses -4 with live houses, parish links (current or ended) or documents; 4 adds the master card and the counts; 5 adds `HouseCount` |

### 2.3 Endpoints (Diocese API, `[Authorize]`, features 71 / 72 by the derived controller, RC11)

- `{Men|Women}Congregation`: + `GetCongregation`, `GetCongregationOptions`, `UpdateCongregation` (PUT).
- `{Men|Women}CongregationHouse`: `GetHouses`, `GetHouse`, `GetHouseOptions`, `SaveHouse`, `UpdateHouse` (PUT), `DeleteHouse`.
- `{Men|Women}CongregationParish`: `GetParishes`, `GetParishOptions`, `SaveParish`, `UpdateParish` (PUT), `EndParish` (PUT `{ id, endedOn }`), `DeleteParish`. Entrusted is refused on the Women controller by the service (422) and again by the procedure (-8).
- `{Men|Women}CongregationDocument`: `GetDocuments`, `GetDocumentTypeOptions` (added, see 2.2), `GetDocumentFile` (the file itself, stored content type, original name, nosniff), `SaveDocument` (multipart; PDF / JPEG / PNG by extension and signature, 5 MB, stored as `{GUID}{ext}` under `Doc_BasePath/Congregations/Documents`), `DeleteDocument` (soft delete, file removed).

Code: services, repositories, DTOs, results, form validators and constants in DPCommon; base and derived controllers and the query validators in the Diocese API.

### 2.4 Pages (`diocese`, module `congregations`)

- List tab: Houses column; row actions View, Edit, Delete.
- `/edit-religious-{men|women}-congregation` (id in `location.state`): Congregation (read only), Province, Arrived On, Status, Withdrawn On, Agreement Signed On, Agreement Valid To, Contact Name, Contact Email, Contact Phone, Notes.
- `/religious-{men|women}-congregation` (id in `location.state`): Congregation Details with tabs from one definition array: Profile, Houses, Parishes, Documents (RC2 to RC5 append Members, Formation, Assignments, Away & Abroad, Works).

## 3. Optimisations

- One parish search action serves two dialogs (Add Parish without the parishes already linked; the house form with every parish of the diocese).
- The house count of the list is computed for the page rows only.
- A refused or failed upload never leaves a file; a deleted document removes its file.

## 4. Work breakdown

1. [x] Scripts 149 to 152, applied twice to `optionccom_parish`
2. [x] `db-test-149-house-parish-document.sql` (99 / 99), `db-test-152-institute-retire.sql` (11 / 11), `db-plan-149-house-parish-document.sql` (100,000 rows)
3. [x] DPCommon: three services, repositories, DTOs, results, form validators, limits, enums, messages; presence service additions
4. [x] Diocese API: three base controllers and six derived controllers, presence actions, query validators, Swagger docs, action names
5. [x] Unit tests (DPCommon services and validators, Diocese API controllers, query validators, access tests with MVC discovery and the real filter); `dotnet build --no-incremental` 0 warnings; `dotnet test` all pass
6. [x] `diocese` module: edit page, details page and tabs; `npm run check`
7. [x] `e2e-rc1.ps1` against the Diocese API and the development database
8. [x] Notes and documents (BUILD-BRIEF section 6), README of the module where the build differs
9. [x] `TEST.md`, self-review; `SUMMARY.md` text in the build report (the build agent could not write the file)

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to RC1: scripts applied twice and database-tested, list plans checked at 100,000 rows, build with 0 warnings, all tests pass, the end-to-end script passes, `npm run check` passes in `diocese`, notes updated in both places, `TEST.md` without a Required case Fail or Not Run except the owner's browser case, `SUMMARY.md` written.
