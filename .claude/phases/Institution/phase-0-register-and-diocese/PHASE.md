# Phase IN0 - Register and Diocese pages

State: **In Progress** (built; database and end-to-end runs wait for the scripts to be applied) | Depends on: nothing (the register is new) | Legacy pages: none (new module) | Design: `Doc/Migration/Institution/README.md` (IN1 to IN32, section 9 defaults in force)
New objects (built 2026-11-27): 7 tables in `dbo` (3 lookups, register, supporting parishes, staff, documents), schema `Institution` with 2 tables, 3 procedures, 1 menu feature (73); 17 endpoints on three Diocese controllers (`Institution`, `InstitutionParish`, `InstitutionImport`); 1 frontend module `institutions` in the `diocese` app (list, add / edit page, details page, close and reopen dialogs, import page).

## 1. Scope (items)

| Id | Item | New page | New API (Diocese) | New DB | State |
|---|---|---|---|---|---|
| IN0-1 | Institution types, job role categories, document types | (lists in forms) | `GetInstitutionOptions` | `dbo.InstitutionType`, `dbo.InstitutionRoleCategory`, `dbo.InstitutionDocumentType` | Migrated |
| IN0-2 | The register | `/institutions` (list) | `GetInstitutions` | `dbo.Institution` | Migrated |
| IN0-3 | Add / edit an institution (owner fields, IN22), similar names (IN26), first Admin (IN8) | `/add-institution`, `/edit-institution` | `GetInstitution`, `GetSimilarInstitutions`, `SaveInstitution`, `UpdateInstitution` | `dbo.Institution`, `dbo.InstitutionStaff` (Admin row) | Migrated |
| IN0-4 | Starter job roles seeded on create (IN32) | - | (inside Save) | `Institution.JobRoleTemplate`, `Institution.JobRole` | Migrated |
| IN0-5 | Details: Profile, Supporting Parishes (IN12), Administrators | `/institution` (id in `location.state`) | `GetSupportingParishes`, `SaveSupportingParish`, `EndSupportingParish`, `DeleteSupportingParish`, `GetInstitutionAdministrators` | `dbo.InstitutionParish` | Migrated |
| IN0-6 | Close, reopen, delete (IN21; delete refused with current staff: close instead) | dialogs on the details page | `CloseInstitution`, `ReopenInstitution`, `DeleteInstitution` | `dbo.Institution` | Migrated |
| IN0-7 | Institutions import (IN28) | `/import-institutions` | `GetInstitutionTemplate`, `ValidateInstitutionImport`, `CommitInstitutionImport` (Discard = Cancel on the page: nothing is stored) | no staging table: rows travel as JSON (`dbo.usp_InstitutionImport_Manage`, script 588) | Migrated |
| IN0-8 | Menu and rights (IN27) | Diocese sidebar "Institutions" | `[FeatureAccess(Institutions)]` | `Diocese.ModuleFeature`, `Diocese.ModuleRight` | Migrated |
| IN0-9 | Staff and documents tables (written by the portal from IN3; the diocese reads them) | - | - | `dbo.InstitutionStaff`, `dbo.InstitutionDocument` | Migrated |

## 2. Design

**Tables** (scripts from 582; common columns `IsDeleted`, `CreatedBy`, `CreatedAt` UTC, `UpdatedBy`, `UpdatedAt`; uniqueness on live rows; every foreign key and list column indexed in the same script):

- `dbo.InstitutionType` (14 rows of IN7, no Seminary), `dbo.InstitutionRoleCategory` (10 rows of IN32), `dbo.InstitutionDocumentType` (6 rows: Charter / Articles, Bishop's Recognition, Sponsorship Agreement, Licence, Accreditation Certificate, Other).
- `dbo.Institution`: as README 5.2 (`SponsorKind` 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic; `CHECK` that the sponsor columns match the kind; `UX_Institution_DioceseId_Name`; `IX_Institution_List (DioceseId, SponsorKind) INCLUDE (Name, InstitutionTypeId, IsActive)`), plus `ClosedReason`.
- `dbo.InstitutionParish` (IN12): one open row per institution and parish.
- `dbo.InstitutionStaff` (IN10, IN25): as README 5.2 with `JobRoleId` (IN32) and `IsPortalAdmin` (open item 1).
- `dbo.InstitutionDocument`.
- Schema `Institution`: `Institution.JobRoleTemplate` (starter roles per institution type: name, category, system code, order) and `Institution.JobRole` (README 5.3).
- ~~`dbo.InstitutionImport` (staging rows)~~ **Changed when built:** no staging table. As in `087_Diocese_StaffImport.sql`, the rows travel as one JSON array and the file is sent again on Confirm (nothing is stored between the check and the save; Discard = Cancel).

**Procedures** (`@ActionId` from `DefaultNumber`, in order, no gap):

- `dbo.usp_Institution_Manage`: 1 insert (with the Admin staff row and the starter job roles of the type, one transaction), 2 update (owner fields only, IN22), 3 delete (refused while the institution has a current staff row other than the Admin: close instead), 4 get, 5 list (paged, sorted, searched in SQL; filters owner kind, type, active), 6 options (types, the diocese's parishes and missions, the congregations present, document types), 7 similar names (IN26: same words ignoring "St.", "Saint", punctuation and case, same diocese), 8 close (sets `ClosedOn`, `IsActive = 0`; the logins are switched off from IN2), 9 reopen, 10 administrators (added when built: the Administrators tab).
- `dbo.usp_InstitutionParish_Manage`: 1 insert, 2 end, 3 delete, 4 list.
- `dbo.usp_InstitutionImport_Manage` (as built): 1 check the JSON rows (errors and similar-name warnings per row), 2 commit (re-checks, then saves every row without an error as action 1 does, one transaction).
- Owner scope: the diocese edits kinds 1 and 4 of its own diocese and reads the rest (IN6); a parish- or congregation-owned institution is read only on the Diocese pages until IN1.

**Endpoints** (Diocese API, controllers `Institution`, `InstitutionParish` and `InstitutionImport` as built, `api/v1/{Controller}/{Action}`, one feature right (73); business code in DPCommon so Parish and Congregation reuse it in IN1): the actions listed in section 1. Validators for every input DTO; messages in the DPCommon catalog ("Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", "Closed Successfully.", "Reopened Successfully.").

**Pages** (`diocese` app, module `institutions`, F-1 layout, server-bound lists, form pages, Save first, Actions column first, icons): list with filters Owner and Type and Add Institution / Import buttons; add / edit page with the similar-names panel while typing; details page with tabs Profile, Supporting Parishes, Administrators under the header; Close and Reopen as dialogs; import page (template, upload, check, Confirm or Discard). The mock-ups are pages 2 to 5 of the Institutions QC set.

## 3. Optimisations

New module: lists are paged and searched in SQL with the covering index of `dbo.Institution`; the similar-name check runs on a persisted normalised-name column with an index, not a function on the column in `WHERE`.

## 4. Work breakdown

- [ ] Database: scripts 582 to 589 written (lookups, register, schema `Institution`, procedures, menu 73; no staging table); **not applied yet** (owner); applied twice, `db-test-582-589-register.sql`, list and similar-name plans on 100,000 rolled-back rows still to do
- [x] Backend: constants, DTOs / Results, repositories, services, validators in DPCommon; `InstitutionController`, `InstitutionParishController`, `InstitutionImportController` in the Diocese API (feature 73); DI; unit tests in the mirrored folders
- [x] Frontend: `diocese` module `institutions` (types, validators, service, hooks, utils, pages, routes, barrel); menu from the server
- [ ] Tests: `TEST.md`, `Source/Tests/Database/Institution/phase-0-register-and-diocese/`, `Source/Tests/E2E/Institution/phase-0-register-and-diocese/e2e-in0.ps1` (written; run after the scripts are applied)
- [ ] Notes: `.claude/architecture/Diocese/*`, `Platform/*`, the module README, `Source/Database/2.Script/README.md`

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md`: scripts applied twice; backend build 0 warnings 0 errors; `dotnet test` green; `npm run check` green in `diocese`; e2e script passing; `TEST.md` with no Required case Fail or Not Run except the owner's browser cases; notes updated in both places; `SUMMARY.md` written.
