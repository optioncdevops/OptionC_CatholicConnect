# Phase 4 - People and institutes: staff, religious, seminarians, institutions, imports

State: Testing (started 2026-11-12; built and tested 2026-11-12, the owner's click-through open) | Depends on: phase 0 (sign-in, rights), phase 1 (`Parish.UserProfile`, `Parish.ParishSetting` prefixes, the parish roles of `dbo.Role`, Data Acquisition), phase 2 (mission parishes), phase 3 (`Parish.CodeCounter`, `Parish.Family`, `Parish.Member`, the person lookups of script 063, Archive Users) | Legacy pages: Staff list / form / import, Import Families & Members, Religious Women, Religious Men, Seminarians (list and form each), Institutions list / form with its members (`Doc/Migration/ParishPortal/Inventory/B_profile_people_institutes.md` sections 1.F.5, 1.S, 1.I; `Doc/Migration/DiocesePortal/Inventory/B_members.md` sections 1 and 2.3 to 2.6 for the religious forms) | Decisions: P21 to P27 of `Doc/Migration/ParishPortal/README.md` (P21, P23, P24 are the owner's answers of 2026-11-12)

The phase is built in four steps, each closed (database, backend, tests, e2e, frontend) before the next starts: **A** Staff, **B** Religious people (DPCommon, both portals), **C** Institutions and their members, **D** the two imports.

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Step | State |
|---|---|---|---|---|---|
| 4.1 | Staff list `staff` -> `UserProfile/GetUserProfileAsync`, `DeleteUserProfileAsync`, `FamiliesAndMember/ArchiveMemberDetails` | `[Parish].[GetUserProfileDetails]`, `[DeleteUserProfileDetails]`, `[ArchiveUserDetails]` | `/staff` -> `Staff/GetStaffList`, `DeleteStaff`, `ArchiveStaff`; Archive Users lists archived staff (`RestoreStaff`) | A | Tested |
| 4.2 | Add / edit staff `add-staff[/:userid]` (+ staff notes) -> `GetUserProfileByIdAsync`, `SaveUserProfileAsync` (multipart), notes endpoints | `[GetUserProfileDetailsById]`, `[SaveUserProfileDetails]`, `[ManageUserNotesDetails]` | `/add-staff`, `/edit-staff` -> `Staff/GetStaff`, `GetStaffOptions`, `GetStaffPhoto`, `SaveStaff`, `UpdateStaff`; `StaffNote/*` | A | Tested |
| 4.3 | Import staff `import-staff` -> `UserProfile/GetStaffTemplateAsync`, `ImportStaffDataAsync`, `GetStaffImportedData`, `GetStaffFinalDataAsync`, `StaffFinalConfirmationAsync`, `GetImportStepAsync` | `[Parish].[DataImport_User*]`, `Parish.DataImport_User` | `/import-staff` -> `StaffImport/*` (6 actions, feature 7), `Parish.usp_StaffImport_Manage` (script 075) | D | Tested |
| 4.4 | Import families and members `import-family-members` -> `FamiliesAndMember/GetImportTemplateAsync`, `ImportFamilyAndMembers`, `GetImportedData`, `FinalImportFamilyAndMembers`, `FamilyAndMembersFinalConfirmationAsync` | `[Parish].[Import_*]`, `[DataImport_FamilyAndMemberCompleteGenericImport]`, `dbo.TempImport*` | `/import-families` -> `FamilyImport/*` (7 actions, feature 5), `Parish.usp_FamilyImport_Manage` (script 075) | D | Tested |
| 4.5 | Religious women (parish) -> `Priest/*` type 9 | `[Diocese].[GetPriestProfile]`, `[SavePriestDetails]`, `[DeletePriestProfile]`, `[GetPriestSupportData]` | `/religious-women`, `/add-religious-woman`, `/edit-religious-woman` -> Parish `ReligiousPerson/*` over DPCommon (type 9) | B | Tested |
| 4.6 | Religious men (parish) -> type 8 | same | `/religious-men`, `/add-religious-man`, `/edit-religious-man` (type 8) | B | Tested |
| 4.7 | Seminarians (parish) -> type 35 | same | `/seminarians`, `/add-seminarian`, `/edit-seminarian` (type 35) | B | Tested |
| 4.8 | Institutes | `Parish.InstituteDetails`, `Diocese.InstituteNames` | - | - | Deferred (P23: waits for the diocese institute master) |
| 4.9 | Institutions `institutions`, `add-institutions[/:id]` -> `Institution/GetInstitutionAsync`, `GetInstitutionByIdAsync`, `SaveInstitutionAsync`, `DeleteInstitutionAsync`, `GetSupportDtaAsync` | `[Parish].[GetInstitutionDetails]`, `[GetInstitutionDetailsById]`, `[SaveInstitutionDetails]`, `[DeleteInstitutionDetails]` | `/institutions`, `/add-institution`, `/edit-institution` -> `Institution/*` | C | Tested |
| 4.10 | Institution members (dialog) and the person picker -> `Institution/SaveCouncilMemberAsync`, `FilterUserType`, member delete | `[Parish].[SaveCouncilMemberDetails]`, `[FilterByUserType]` | Members card of the institution form -> `InstitutionMember/*`, `Institution/SearchPeople` (the institute side is Deferred with 4.8) | C | Tested |
| 4.11 | Old member import and unused institute endpoints | `[DataImport].*`, ... | - | - | Dropped (dead code, MAPPING 4.11) |
| D3.3 to D3.5 | Diocese portal: Religious Men, Religious Women, Seminarians (`Doc/Migration/DiocesePortal/MAPPING.md` 3.3 to 3.5, features 15, 16, 43) | as 4.5 to 4.7 | Diocese `ReligiousPerson/*` over the same DPCommon service; `diocese` app routes `/religious-men`, `/religious-women`, `/seminarians` | B | Tested |

## 2. Design

### Step A - Staff (P24, P25)
- **Tables** (`067`+ scripts, numbers taken when written): `Parish.Staff` (UserId = key -> `dbo.UserDetails`, ParishId, Code nvarchar(20) unique per parish among live rows, PrefixId, MiddleName, DateOfBirth, BloodGroupId, MissionParishId, ContactEmail, IsArchived, ArchivedAt, audit); `Parish.StaffNote` (as `Parish.MemberNote`, keyed by the staff UserId). Contact and photo in `Parish.UserProfile`; names, gender, login e-mail, password, primary role, active, locked in `dbo.UserDetails`; every role in `dbo.UserRole`.
- **Procedures**: `Parish.usp_Staff_Manage` (1 insert in one transaction: login row with the password key, roles, profile, staff row, code from the counter; 2 update (password only when given, roles replaced); 3 delete (soft, never self, not the parish administrator); 4 get; 5 list (paged, searched, sorted); 6 options (allowed roles for the caller, prefixes, blood groups, mission parishes, countries, states, setting); 7 archive; 8 restore; 9 photo name); `Parish.usp_StaffNote_Manage` (1 to 5); Archive Users: a new version of the archived list that unions staff.
- **Backend**: `StaffController` (feature 7; `RestoreStaff` feature 86), `StaffNoteController` (feature 7); multipart save with the photo under `Users/Photos` (the My Profile folder).
- **Frontend**: `modules/staff` (`/staff`, `/add-staff`, `/edit-staff` with the Notes card), Archive Users shows the type.

### Step B - Religious people (P21, P22)
- **Tables** (`dbo`): `dbo.Designation`, `dbo.FormationStage`, `dbo.EducationLevel`, `dbo.EducationProgram` (legacy ids); `dbo.ReligiousPerson` (RoleId 8 / 9 / 35, DioceseId, ParishId, MissionParishId, UserId only with sign-in, profile, contact, physical and mailing address, photo, notes, audit, soft delete), `dbo.ReligiousPersonSacrament`, `dbo.ReligiousPersonEducation`, `dbo.ReligiousPersonFormation`; table types for the two grids.
- **Procedures**: `dbo.usp_ReligiousPerson_Manage` (insert / update with the grids in one transaction, delete, get, list, options, photo) scoped by diocese and, for the Parish portal, by parish.
- **Backend** (as built): DPCommon `IReligiousPersonService` / repository / DTOs / results / message catalog / limits and the form validators (registered by `AddDPCommonSetup`; deviation from rule 0.20 for the group library); in each API three thin controllers `ReligiousMen`, `ReligiousWomen`, `Seminarians` (Parish features 36, 37, 105; Diocese 15, 16, 43) with 9 actions each (`GetPeople`, `GetPerson`, `GetPersonOptions`, `GetPhoto`, `SavePerson` JSON, `UploadPhoto` multipart, `UpdatePerson` JSON, `RemovePhoto`, `DeletePerson`) and the query validator; photos under `People/Photos` of the shared file root (P28); tests in DPCommon and both APIs.
- **Frontend**: `modules/religious-people` in the `parish` app and in the `diocese` app (three list and form routes each).

### Step C - Institutions (P23, P27)
- **Tables** (as built, scripts 073 and 074): `dbo.ManagementRole` (legacy 1 to 8), `Parish.Institution` (no institute link until the institutes exist, P23), `Parish.InstitutionMember` (one of MemberId / UserId / ReligiousPersonId by a check, a computed PersonId, unique per institution, role and person among the live rows).
- **Procedures**: `Parish.usp_Institution_Manage` (1 to 6), `Parish.usp_InstitutionMember_Manage` (1 to 5), `Parish.usp_Person_Search` (the picker, each type paged in SQL).
- **Backend / frontend**: `InstitutionController` and `InstitutionMemberController` (`SearchPeople` included), both feature 100, JSON saves; `modules/institutions` with the Members card and its dialog (the shared `Select` with server search).

### Step D - Imports (P26)
- **Tables** (as built, script 075): `Parish.ImportBatch` (one pending upload per parish and kind 1 staff / 2 families: file name, uploader, time; a new upload replaces it, confirm and discard delete it), `Parish.StaffImportRow`, `Parish.FamilyImportFamily`, `Parish.FamilyImportMember` (the text as typed, the resolved ids, the password encrypted at staging, `ErrorFlags` with one bit per rule, persisted `HasError`); three table types (every cell as text).
- **Procedures**: `Parish.usp_StaffImport_Manage` (1 stage and check, 2 confirm, 3 discard, 4 summary, 5 rows, 6 options) and `Parish.usp_FamilyImport_Manage` (the same plus 7 member rows); set-based checks; the confirm names the reviewed batch, re-checks the conflicts and saves only the rows without an error in one transaction; a family is imported whole or not at all.
- **Backend**: `StaffImportController` (6 actions, feature 7), `FamilyImportController` (7, feature 5); templates and the reading of uploads through the shared `CatholicConnect.Unified/Excel/ExcelWorkbookHelper` (templates with BSoft.XlsxForge; uploads read in one pass with the OpenXML SDK, because the package's readers are quadratic: 134 s for 10,000 rows; owner to confirm); the error bits become catalog messages in the service. Deviations from the legacy template: Date Of Birth and Blood Group added to the staff sheet (required by `Parish.Staff`), a Family Ref column links the members (the legacy matched the family name), the sign-in e-mail and password of a member only with Sign-In Access = Yes.
- **Frontend**: `modules/staff-import` (`/import-staff`), `modules/family-import` (`/import-families`), Import buttons on the Staff and Families lists, the shared `saveFile` utility in the six apps.

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Staff role ids and parish chosen by the browser (self-promotion to Admin) | roles checked on the server against the caller (P24); parish from the token |
| Staff code = count + 1, only one imported row coded, no role rows for imported staff | counter per parish and kind; every row coded; role rows written |
| Religious people through an anonymous API returning the decrypted password; comma-joined grids; no transaction; seminarians invisible (role 35 missing) | `[Authorize]` and feature rights per portal; table-valued grids in one transaction; no password in any answer; role 35 exists |
| Institution member edit refused as a duplicate; removed member could not be re-added; deletes by bare id | uniqueness among live rows excluding the edited row; parish scope on every row |
| Import staging shared by every parish, cursors, no transaction, plain-text passwords shown, files kept in the web root | batch staging, set-based validation and commit in one transaction, no password shown, the file not kept |
| Members joined to their family by the family name text; the upload read with the ACE OLE DB driver; a wrong Members header still answered success | a Family Ref column; the upload read in memory in one pass with a row limit per sheet (a larger file is refused without being read); a wrong header refuses the file |

## 4. Work breakdown

- [x] Step A Staff: script 070, backend (Staff 10 and StaffNote 5 endpoints), tests (Parish 704 + 381), `e2e-phase4.ps1` 22 / 22 direct and through the gateway, `modules/staff` and the Staff tab of Archive Users
- [x] Step B Religious people: scripts, DPCommon, both APIs, tests, e2e, both frontends
  - [x] scripts 071, 072; DPCommon service, repository, validators; 3 controllers in each API (27 endpoints per portal); tests (DPCommon 121, Parish API 866, Diocese API 234); `e2e-phase4-religious.ps1` 16 / 16
  - [x] `modules/religious-people` in the `parish` and `diocese` apps (`npm run check` in both)
- [x] Step C Institutions: scripts 073, 074; 12 endpoints (`Institution` 6, `InstitutionMember` 6); tests (Parish API 984, Application 449); `e2e-phase4-institutions.ps1` 15 / 15 direct and through the gateway; plan check; `modules/institutions`
- [x] Step D Imports: script 075 (plan check on 100,000 staged rows); the shared Excel helper in `CatholicConnect.Unified` (Unified tests 650); 13 endpoints (`StaffImport` 6, `FamilyImport` 7); tests (Parish API 1,071, Application 521; solution 4,071); `e2e-phase4-imports.ps1` 14 / 14 direct and through the gateway; `modules/staff-import`, `modules/family-import` and the shared `saveFile` (`npm run check` in the six apps)
- [x] Notes in both places (Parish, Diocese, Platform), `MAPPING.md` (Parish and Diocese), `TEST.md`, `SUMMARY.md` (2026-11-12; the 100,000-row checks of the staff and religious people lists, missing from steps A and B, run while writing `TEST.md`)
- [ ] Owner: browser click-through

## 5. Definition of done

The gates of skill section 6 for the items above; 4.8 Deferred and 4.11 Dropped with their reasons; the owner's click-through stays `Not Run` until the owner runs it.
