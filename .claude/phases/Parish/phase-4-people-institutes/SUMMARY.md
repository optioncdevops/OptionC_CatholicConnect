# Phase 4 - summary (written 2026-11-12, phase in `Testing`)

## Result

The People and institutes items are built and tested through the API and the database, directly and through the gateway: Staff with notes and the staff part of Archive Users (step A), Religious Women, Religious Men and Seminarians in both portals over one DPCommon service (step B, with the Diocese items D3.3 to D3.5), Institutions with their office bearers (step C) and the two Excel imports (step D). The `parish` app has their modules and the `diocese` app the religious people module; the owner's browser click-through (`TEST.md` UI-1 to UI-14) is open, so the phase is `Testing`, not `Closed`. Item 4.8 (Institutes) is deferred (P23) and 4.11 (the old member import and unused institute endpoints) dropped.

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 6 | 070 (`Parish.Staff`, `Parish.StaffNote`, `usp_Staff_Manage` 1 to 10, `usp_StaffNote_Manage` 1 to 5), 071 (`dbo.Designation`, `FormationStage`, `EducationLevel`, `EducationProgram` with the legacy ids), 072 (`dbo.ReligiousPerson` and its sacrament, education and formation tables, two table types, `dbo.usp_ReligiousPerson_Manage` 1 to 9), 073 (`dbo.ManagementRole`, 8 rows), 074 (`Parish.Institution`, `Parish.InstitutionMember`, `usp_Institution_Manage` 1 to 6, `usp_InstitutionMember_Manage` 1 to 5, `usp_Person_Search`), 075 (`Parish.ImportBatch` and three staging tables, three table types, `usp_StaffImport_Manage` 1 to 6, `usp_FamilyImport_Manage` 1 to 7); each applied twice to `optionccom_parish` |
| Tables | 17 | `Parish`: Staff, StaffNote, Institution, InstitutionMember, ImportBatch, StaffImportRow, FamilyImportFamily, FamilyImportMember; `dbo` (shared, P21): Designation, FormationStage, EducationLevel, EducationProgram, ReligiousPerson, ReligiousPersonSacrament, ReligiousPersonEducation, ReligiousPersonFormation, ManagementRole; 5 table types |
| Procedures | 8 | the ones listed above |
| Endpoints | 67 Parish, 27 Diocese | Parish: `Staff` 10, `StaffNote` 5, `ReligiousMen` / `ReligiousWomen` / `Seminarians` 9 each, `Institution` 6, `InstitutionMember` 6, `StaffImport` 6, `FamilyImport` 7 (Parish total 129, was 62); Diocese: the three religious people controllers, 27 (Diocese total 52) |
| Shared code | 3 | DPCommon: the religious person service, repository, DTOs, form validators and messages (registered by `AddDPCommonSetup`); Unified: `Excel/ExcelWorkbookHelper` with its models and `ConversionHelper.Excel.cs` (BSoft.XlsxForge 1.2.0 added), `ApiActionName` (Parish 103, Diocese 34); frontend: `app/utilities/fileDownload.ts` (`saveFile`) in the six apps, `downloadCsv` now using it |
| Backend tests | 960 new | Parish API 1,071 (was 591), Parish Application 521 (was 318), DPCommon 121 (was 2), Diocese API 234 (was 126), Unified 650 (was 600); solution 4,071 (was 3,111) |
| End-to-end cases | 67 | `e2e-phase4.ps1` 22, `e2e-phase4-religious.ps1` 16 (both portals), `e2e-phase4-institutions.ps1` 15, `e2e-phase4-imports.ps1` 14; every script passes direct and through the gateway (the Diocese API direct on 5093) |
| Frontend | 6 modules, 26 routes | `parish`: `modules/staff` (`/staff`, `/add-staff`, `/edit-staff`), the Staff tab of `modules/archived-members`, `modules/religious-people` (9 routes), `modules/institutions` (`/institutions`, `/add-institution`, `/edit-institution`), `modules/staff-import` (`/import-staff`), `modules/family-import` (`/import-families`); `diocese`: `modules/religious-people` (9 routes); `placeholder/routes.tsx` 55 paths left in `parish`, 26 in `diocese` |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passed, 4,071 tests (counts in `TEST.md`).
- `sqlcmd -C -I -b` on 070 to 075: exit 0 twice each; the static checks (no `SELECT *`, cursor, `NOLOCK`, dynamic SQL; objects in `Parish` or the shared `dbo`) print nothing.
- Volume checks on 100,000 rolled-back rows (`TEST.md` DB-4): staff page 1 335 ms, staff search 1,133 ms, archived staff 145 ms, religious people page 1 204 ms, institutions page 1 3 reads, import rows page 1 6 reads; 0 rows left after each rollback.
- The four e2e scripts: 67 / 67 direct and through the gateway (`e2e-phase4.ps1` re-run after each later step).
- `npm run check`: `parish` 76 tests, `diocese` 91, `parish-acutis`, `event-acutis`, `event`, `donor` 43 each; 0 lint warnings; builds OK.

## Differences from the plan

- Religious people: the save is JSON (the education and formation grids are lists) and the photo has its own actions; three thin controllers per portal (the feature right depends on the type) over one DPCommon service; the form validators live in DPCommon (a recorded deviation from rule 0.20 for the group library); one file root for both services (P28).
- Imports: no wizard step column; one pending upload per parish and kind replaces the legacy step (a new upload replaces it, confirm or discard ends it). The upload is read with the OpenXML SDK in one pass instead of the BSoft.XlsxForge readers (quadratic: 134 s for 10,000 rows), stopping at the first row past the sheet's limit; XlsxForge builds the templates. The staff template has Date Of Birth and Blood Group (required by `Parish.Staff`); the members name their family by a Family Ref column; a member's sign-in e-mail and password are needed only with Sign-In Access = Yes.
- Institutions: the institute link waits for the institutes (P23); the person picker is a server-searched select.

## Legacy defects and holes not reproduced

Staff roles and parish chosen by the browser (self-promotion to Admin); staff deleted by bare id of any parish, the own account included; count + 1 staff codes; the anonymous `Priest/*` controller returning the decrypted password, comma-joined grids without a transaction and seminarians saved with a role that did not exist; the anonymous institution controller, deletes by bare id, office bearers left behind by a deleted institution, the edit of an office bearer refused as a duplicate and a removed person who could not be added again, the United States zip format forced for every country; import staging shared by every parish (two parishes importing at once corrupted each other), dynamic SQL and nested cursors without a transaction, plain-text passwords shown in the review grid and kept in staging, uploads kept in the web root, one imported staff row coded and no role row written, members joined to their family by the family name, a wrong Members header that still answered success, every exception swallowed into an empty 200.

## Not done / deferred

- The owner's browser click-through (`TEST.md` UI-1 to UI-14).
- Institutes (4.8, P23) and the institute side of the office bearers; the "Approve to be certified as an ordained priest" action (Diocese priests); the transfer and promotion of religious people (Diocese portal).

## Open items

- **Owner decision**: the upload reader uses the OpenXML SDK instead of BSoft.XlsxForge (whose readers are quadratic and whose package object is not public); the alternative is the XlsxForge reader with about 1,000 to 2,000 rows per file. The package's readers should be fixed upstream either way.
- The staff search takes 1.1 s on 100,000 staff of one parish (DB-4); a parish has a few dozen staff, so no index was added. Revisit only if a parish ever holds thousands of staff accounts.
- The dev connection string with its password is committed in the two `appsettings.Development.json` files (reported 2026-11-12; restore the placeholder and rotate the password).
- Decisions P22, P25, P26, P27 (defaults) and the earlier P1 to P20 are unconfirmed.
