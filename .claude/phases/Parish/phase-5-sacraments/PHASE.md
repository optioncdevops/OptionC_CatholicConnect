# Phase 5 - Sacramental registers: baptism, eucharist, confirmation, matrimony, anointing, funerals, imports, certificates

State: Testing (started 2026-11-12; built and tested through the API 2026-11-12, the owner's browser click-through open) | Depends on: phase 0 (sign-in, rights, `FeatureAccess`), phase 1 (`Parish.ParishSetting` register prefixes and `IsAutomaticCode`, the parish profile and logo), phase 3 (`Parish.Member`, `Parish.Family`, `Parish.MemberSacrament`, `Parish.CodeCounter`), phase 4 (`Parish.usp_Person_Search`, the shared Excel helper and the `Parish.ImportBatch` pattern of script 075) | Legacy pages: the six register lists and forms, four imports, five certificates (`Doc/Migration/ParishPortal/Inventory/C_sacraments.md` sections 1 to 7, 9, 10) | Decisions: P16, P29 to P33 of `Doc/Migration/ParishPortal/README.md` (P29 to P32 are the owner's answers of 2026-11-12)

The phase is built in five steps, each closed (database, backend, tests, e2e, frontend) before the next starts: **A** the foundation and Baptism, **B** Holy Eucharist and Confirmation, **C** Matrimony, **D** Anointing of the Sick and Funerals, **E** the four imports.

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Step | State |
|---|---|---|---|---|---|
| 5.1 | Baptism list `baptism` -> `Baptism/GetBaptismDetails`, `DeleteBaptismDetails` (anonymous) | `[Parish].[FetchBaptismDetails]`, `[SaveBaptismDetails]` (2), `dbo.BaptismDetails` | `/baptism` -> `Baptism/GetBaptisms`, `DeleteBaptism` | A | Tested |
| 5.2 | Add / edit baptism `add-baptism[/:baptismId]` -> `SaveBaptismDetails`, `GetBaptismDetailsByID`, `CheckBaptismMemberExist`, `GetBaptismSupportData`, `GetMemberByFamilyId` | `[Parish].[SaveBaptismDetails]` (1, 4, 5, 6) | `/add-baptism`, `/edit-baptism` -> `Baptism/GetBaptism`, `GetBaptismOptions`, `SearchBaptismMembers`, `GetBaptismMember`, `SaveBaptism`, `UpdateBaptism` | A | Tested |
| 5.3 | Import baptism `import-baptism` | `[Parish].[DataImport_Baptism*]` | `/import-baptism` -> `BaptismImport/*` | E | Tested |
| 5.4 | Eucharist list `eucharist` | `[Parish].[GetEucharistDetails]`, `Parish.HolyEucharistDetails` | `/eucharist` -> `Eucharist/GetEucharists`, `DeleteEucharist` | B | Tested |
| 5.5 | Add / edit eucharist | `[Parish].[SaveEucharistDetails]` | `/add-eucharist`, `/edit-eucharist` -> `Eucharist/*` | B | Tested |
| 5.6 | Import eucharist | `[Parish].[DataImport_Eucharist*]` | `/import-eucharist` -> `EucharistImport/*` | E | Tested |
| 5.7 | Confirmation list `confirmation` | `[Parish].[GetConfirmationDetails]` (1), `Parish.ConfirmationDetails` | `/confirmation` -> `Confirmation/GetConfirmations`, `DeleteConfirmation` | B | Tested |
| 5.8 | Add / edit confirmation | `[Parish].[SaveConfirmationDetails]`, `[GetEditConfirmationData]` | `/add-confirmation`, `/edit-confirmation` -> `Confirmation/*` | B | Tested |
| 5.9 | Import confirmation | `[Parish].[DataImport_Confirmation*]` | `/import-confirmation` -> `ConfirmationImport/*` | E | Tested |
| 5.10 | Member picker of the register forms -> `Confirmation/GetConfirmationSupportdataAsync`, `FilterMemberDetailsAsync` | `[Parish].[GetConfirmationDetails]` (2, 3) | `{Register}/Search{Register}Members` over `Parish.usp_Person_Search` (type 10) and `{Register}/Get{Register}Member` over `Parish.usp_SacramentMember_Get` | A to D | Tested |
| 5.11 | Matrimony list `matrimony` | `[Parish].[GetMatrimonyDetails]`, `[DeleteMatrimonyDetails]` | `/matrimony` -> `Matrimony/GetMatrimonies`, `DeleteMatrimony` | C | Tested |
| 5.12 | Add / edit matrimony | `[Parish].[SaveMatrimonyDetails]`, `[GetMatrimonyMemberDetailsById]`, `[GetMatrimonyMemberExist]` | `/add-matrimony`, `/edit-matrimony` -> `Matrimony/*` (both spouses optional members, P30) | C | Tested |
| 5.13 | Import matrimony | `[Parish].[DataImport_Matrimony*]` | `/import-matrimony` -> `MatrimonyImport/*` | E | Tested |
| 5.14 | Anointing of the sick (list, form) | `[Parish].[GetAnointingoftheSickDetails]`, `[SaveAnointingoftheSickDetails]` | `/anointing-sick`, `/add-anointing`, `/edit-anointing` -> `Anointing/*` | D | Tested |
| 5.15 | Bereavement and funerals (list, form) | `[Parish].[GetBereavementAndFuneralDetails]`, `[SaveBereavementAndFuneralDetails]` | `/funerals`, `/add-funeral`, `/edit-funeral` -> `Funeral/*` | D | Tested |
| 5.16 | Register request (modal on five lists) and its approval | `[Parish].[UpdateSacramentRequestStatus]`, `Parish.SacramentRequestHistory` | phase 6 (requests), P33 | - | Deferred |
| 5.17 | Certificates (View Certificate on five lists) -> `RDLCReport/Get*Certificate` (anonymous, PDF in the public folder) | `[Parish].[Get*Certificate]`, `[dbo].[GetReportCommonDetails]` | `{Register}/Get{Register}Certificate` (the entry and the parish header with the logo) and the print page `/…-certificate` of each register (P29) | A to D | Tested |
| 5.18 | Old request views `*-request-view` and `Request.jsx` | request actions of the save procedures | - | - | Dropped (P33: no live link) |

The sacramental reports (features 79 to 83) are phase 13 (P33).

## 2. Design

### Common to every register (P29 to P32)
- **One table per register** in the `Parish` schema: `Id`, `ParishId`, `Code` nvarchar(20) (unique per parish among the live rows), the person (`MemberId` NULL -> `Parish.Member`, and the names always stored on the entry, prefilled from the member, typed for a non-member, P30), the sacrament date, `Place` nvarchar(150) (typed, the form defaults to the parish name), `MinisterName` nvarchar(150) (defaults to the parish pastor), `BookNumber`, `PageNumber`, `EntryNumber` nvarchar(20) (optional), `Notations` nvarchar(1000), `Remarks` nvarchar(500), soft delete, audit. No `DioceseId` copy (the parish gives it, Inventory C 11.1), no denormalised parish or family names, no request columns (phase 6).
- **Codes** (P32): when `Parish.ParishSetting.IsAutomaticCode = 1` (or no row) the code is the register prefix + the next number of `Parish.CodeCounter` (kinds 4 baptism, 5 eucharist, 6 confirmation, 7 matrimony, 8 anointing, 9 funeral; the check widened to 1..9), taken under `UPDLOCK, HOLDLOCK` in the insert transaction; otherwise the code is typed and required. The code is not changed by an update (the legacy rule).
- **Rules** (P31, server-enforced): for a linked member, eucharist, confirmation and matrimony need a baptism (a live baptism entry, or a baptism date in `Parish.MemberSacrament`); at most one live baptism, eucharist, confirmation and funeral per member; anointing unique per member and date; a baptism cannot be deleted while the member has a live eucharist, confirmation or matrimony entry; a funeral marks the member and the sign-in account inactive and its delete restores them. No age rule; nothing checked for a non-member. The registers do not write `Parish.MemberSacrament` (P16).
- **Scope**: the parish is the token's; a caller of role 10 (a parishioner with sign-in) sees only the entries of the members of the own family (the rule of the Families list, script 065), in the list, the entry and the certificate. Rights through `FeatureAccess` (features 9, 10, 11, 12, 14, 15).
- **Lists**: paged, sorted and searched in SQL (prefix of the last name, the first name or the code), optional date range on the sacrament date (the legacy defaulted to six months; the server-paged list needs no default).
- **Member picker**: `Search{Register}Members` (type 10 of `Parish.usp_Person_Search`, the live members of the parish) and `Get{Register}Member` (`Parish.usp_SacramentMember_Get`: the names, gender, date of birth, family and the baptism data of the member: the live baptism entry, else the summary date), one shared `ISacramentMemberService` behind thin actions of each register so the feature right applies.
- **Certificate** (P29): `Get{Register}Certificate?id=` answers the entry, the issue date and the parish header (name, address, diocese, pastor name) with the parish logo as bytes (no second call needing feature 33); the `parish` app renders a print-styled page and the browser prints it. Nothing is stored, no signature image, no PDF on the server.

### Step A - Foundation and Baptism (script 076)
- **Tables**: `Parish.Baptism` (the common columns, plus `Gender`, `DateOfBirth`, `PlaceOfBirth`, `FatherName`, `MotherName`, `BaptismName`, `BaptismDate`, `GodfatherName`, `GodmotherName`); `UX_Baptism_ParishId_Code`, `UX_Baptism_MemberId` (live, member set), `IX_Baptism_List` (parish, date).
- **Procedures**: `Parish.usp_Baptism_Manage` (1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options: the code setting and prefix, the parish name and the pastor name as defaults, 7 certificate); `Parish.usp_SacramentMember_Get`.
- **Backend**: `BaptismController` (9 actions, feature 9), `IBaptismService`, `IBaptismRepository`, `ISacramentMemberService` / repository (shared by the registers), DTOs and results with a register base class (rule 0.26), validators.
- **Frontend** (`parish` app): `modules/baptism` (`/baptism`, `/add-baptism`, `/edit-baptism`, `/baptism-certificate`), the member picker (the shared `Select` with server search), a generic print layout component (`src/app/components`, all six apps, F-15/F-19) and the menu entry.

### Step B - Holy Eucharist and Confirmation
- `Parish.Eucharist` (+ `ReconciliationDate`, `FatherName`, `MotherName` optional, prefilled from the baptism), `Parish.Confirmation` (+ `ConfirmationName`, `SponsorName`, `FatherName`, `MotherName`); the baptism rule; `usp_Baptism_Manage` gains the delete rule (`CREATE OR ALTER` in the step B script). Certificates: the confirmation certificate prints the baptism data of the member when one exists (the legacy contract).

### Step C - Matrimony
- `Parish.Matrimony`: groom and bride each with an optional member, names, date of birth, father, mother; `MarriageDate`, two witnesses; the baptism rule for each linked spouse; the delete rule of baptism extended to matrimony.

### Step D - Anointing and Funerals
- `Parish.AnointingOfTheSick` (several per member, unique member + date; `MassDate`, `Location` (parish or hospital, saved: the legacy dropped it)); `Parish.Funeral` (`DateOfDeath`, `PlaceOfDeath`, `CauseOfDeath`, `BurialDate`, `BurialPlace`, `SpouseName`; the member and its sign-in account inactive in the same transaction, restored on delete).

### Step E - Imports (baptism, eucharist, confirmation, matrimony)
- Kinds 3 to 6 of `Parish.ImportBatch` (the check widened), one staging table per register with `ErrorFlags`, the confirm re-checking the rules; the shared `ExcelWorkbookHelper`; the member matched by its code in the parish.

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Three anonymous controllers, the certificate controller anonymous, reads and deletes by bare id of any parish | `[Authorize]`, `FeatureAccess`, the parish from the token on every row |
| Code = prefix + count of rows + 1 (duplicates after a delete; the funeral number appended twice; matrimony with the member prefix; the eucharist flag read from parish 7) | `Parish.CodeCounter` per parish and kind, the register's own prefix, the parish's own setting |
| Whole six-month list fetched and paged in the browser, sorted on a formatted date string, operator-precedence leak of deleted and other-parish rows | paged, sorted and searched in SQL with the parish and soft-delete filters on every branch |
| Every entry must be a member; the other spouse free text only | members or non-members, both spouses linkable (P30) |
| The rules split between the picker and the procedures (confirmation needs eucharist in the picker only), summary rows written by every save | one rule set on the server (P31); the summary left to the member profile (P16) |
| Member filter by family returned the whole parish (missing join) | the shared person search, paged in SQL |
| Certificates rendered to PDF in a public folder under a guessable name, the same default signature image for every parish | the certificate data answered to an authorised user of the parish and printed by the browser; nothing stored (P29) |
| Funeral deactivated the member and never restored it on delete; the edit could overwrite the name with another person's | deactivation and restore in one transaction; the row read by id and parish |

## 4. Work breakdown

### Step A
- [x] Script 076: `CK_ParishCodeCounter_CodeKind` 1..9, `Parish.Baptism`, `usp_Baptism_Manage` 1 to 7, `usp_SacramentMember_Get`; applied twice; 17 row checks PASS; plan check on 100,000 rows (page 1 40 ms, search 300 ms, page 2,500 216 ms)
- [x] Backend constants (`ApiActionName` Parish 112, `Params.Sacrament` / `Params.Baptism` / `Params.Common.MemberId`, `StoredProcedure` 31, `SacramentLimits`, 21 messages, 9 log texts), DTOs and results with the register bases, repositories, services, validators, `BaptismController` (9 actions), DI, Swagger docs
- [x] Tests (API controller, validators, security; Application services): Parish API 1,148, Application 570, solution 4,197; build 0 warnings, 0 errors
- [x] e2e `e2e-phase5-baptism.ps1`: 12 / 12 direct and through the gateway; regression `e2e-phase3.ps1` 41 / 41, `e2e-phase4-institutions.ps1` 15 / 15
- [x] Frontend `modules/baptism` (4 routes), `PrintableDocument`, `toImageDataUrl` and the `.print-area` rule in the six apps (the menu comes from the API; `baptism` left the placeholder paths); `npm run check` in the six apps
- [x] Notes: Parish backend, database, frontend; Platform notes (and the three app notes for the theme drift found); `Doc/Backend/README.md`; script README; MAPPING 5.1, 5.2 Tested, 5.10, 5.17 In Progress
- [ ] The owner's browser click-through of the Baptism screens and a printed certificate

### Step B
- [x] Script 077: `Parish.Eucharist`, `Parish.Confirmation`, `usp_Eucharist_Manage` and `usp_Confirmation_Manage` 1 to 7 (the baptism rule -96, checked on an update only when the member changes), `usp_Baptism_Manage` re-created with the rule -95 (no delete and no move of a baptism whose member has a live eucharist or confirmation); applied twice; 14 row checks PASS plus the printed lists (`check_077.sql`, rolled back, nothing left); plan check on 100,000 rows per register (eucharist page 1 3 + 373 reads, search 918 + 918, page 2,500 1,889 + 373; confirmation page 2,500 by confirmation name 2,134 + 373)
- [x] Backend: `Code` moved into `SacramentRecordDTO`, `SacramentParentsDTO` / `SacramentParentsResult` (baptism, eucharist and confirmation derive from them), `SacramentSaveStatus.BaptismRequired` (-96) and `BaptismInUse` (-95), `Params.Eucharist` / `Params.Confirmation`, `StoredProcedure` 33, 19 messages, 14 log texts, `ApiActionName` Parish 130, `CertificateLogo.AttachLogoAsync` (the three certificate services), DTOs, results, repositories, services, validators (`SacramentParentsDTOValidator`), `EucharistController` and `ConfirmationController` (9 actions each), DI, Swagger docs; `BaptismService` maps -95 to 409
- [x] Tests: controller, validator, security (18 more actions) and service tests of both registers, the -95 outcome of the baptism; Parish API 1,279, Application 654, solution 4,412; build 0 warnings, 0 errors
- [x] e2e `e2e-phase5-eucharist-confirmation.ps1`: 12 / 12 direct and through the gateway; regression `e2e-phase5-baptism.ps1` 12 / 12 direct and through the gateway
- [x] Frontend `modules/eucharist` and `modules/confirmation` (4 routes each, the member prefill from the baptism, the baptism rule shown by the form with the API's text); `eucharist` and `confirmation` left the placeholder paths; `npm run check` in `parish` (no shared file changed)
- [x] Notes: Parish backend (130 actions, 18 endpoint rows, the step B paragraph, tests, e2e), database (077, 33 names, Params, plan check), frontend; Platform backend (156 endpoints) and frontend notes; `Doc/Backend/README.md`; script README; MAPPING 5.4, 5.5, 5.7, 5.8 Tested, 5.10 and 5.17 updated; the next script 078 in both PHASES files and the ParishAcutis database note
- [ ] The owner's browser click-through of the Holy Eucharist and Confirmation screens and their printed certificates

### Step C
- [x] Script 078: `Parish.Matrimony` (groom and bride each an optional member, `CK_Matrimony_Spouses`, two witnesses), `usp_Matrimony_Manage` 1 to 7 (-2, -4 the same member twice, -97 one live entry per member and marriage date, -96 a linked spouse without a baptism, checked on an update only for a spouse who changes), `usp_Baptism_Manage` re-created with matrimony in the -95 rule; applied twice; 10 row checks PASS plus the printed lists (`check_078.sql`, rolled back); plan check on 100,000 rows (page 1 3 + 373 reads, groom search 246 + 1,741, bride search 262 + 1,741, page 2,500 by bride 3,137 + 373)
- [x] Backend: `SacramentRowResult` (the narrowest result base, the certificate entry type), `SacramentSaveStatus.SameMember` (-4, mapped in the three other services as an unexpected outcome), `Params.Matrimony`, `StoredProcedure` 34, 16 messages, 7 log texts, `ApiActionName` Parish 139, `MatrimonyDTO` / `MatrimonyUpdateDTO`, `MatrimonyListResult` / `MatrimonyResult`, repository, service, validators, `MatrimonyController` (9 actions), DI, Swagger docs; the baptism texts name matrimony
- [x] Tests: controller, validator, security (9 more actions) and service tests; Parish API 1,350, Application 697, solution 4,526; build 0 warnings, 0 errors
- [x] e2e `e2e-phase5-matrimony.ps1`: 12 / 12 direct and through the gateway; regression `e2e-phase5-baptism.ps1` and `e2e-phase5-eucharist-confirmation.ps1` 12 / 12 each, both ways
- [x] Frontend `modules/matrimony` (4 routes, one `SpouseFields` partial for the groom and the bride, the baptism and same-member rules shown by the form with the API's texts); `matrimony` left the placeholder paths; `npm run check` in `parish` (no shared file changed)
- [x] Notes: Parish backend (139 actions, 9 endpoint rows, the step C paragraph, tests, e2e), database (078, 34 names, Params, plan check), frontend; Platform backend (165 endpoints) and frontend notes; `Doc/Backend/README.md`; script README; MAPPING 5.11, 5.12 Tested, 5.17 extended; the next script 079
- [ ] The owner's browser click-through of the Matrimony screens and the printed certificate

### Step D
- [x] Script 079: `Parish.AnointingOfTheSick` (several per member, once per date; Location and MassDate), `Parish.Funeral` (one per member, `CK_Funeral_Dates`, MemberWasActive / AccountWasActive), `usp_AnointingOfTheSick_Manage` 1 to 6 (no certificate: none in the legacy) and `usp_Funeral_Manage` 1 to 7 (the member and the sign-in account inactive on insert, restored on delete or on a move to another person, the previous states kept); applied twice; 8 row checks PASS plus the printed lists (`check_079.sql`, rolled back; a check-file defect in F4 fixed and re-run); plan check on 100,000 rows per register
- [x] Backend: `Params.Anointing`, `Params.Funeral`, `StoredProcedure` 36, 21 messages, 13 log texts, `ApiActionName` Parish 156, DTOs and results, repositories, services, validators, `AnointingController` (8 actions, feature 14) and `FuneralController` (9 actions, feature 15), DI, Swagger docs
- [x] Tests: controller, validator, security (17 more actions) and service tests; Parish API 1,475, Application 768, solution 4,722; build 0 warnings, 0 errors
- [x] e2e `e2e-phase5-anointing-funeral.ps1`: 11 / 11 direct and through the gateway (the deceased parishioner's sign-in refused, restored by the move of the funeral); `e2e-phase5-matrimony.ps1` 12 / 12 through the gateway
- [x] Frontend `modules/anointing` (list and form) and `modules/funeral` (list, form, death and burial certificate); `anointing-sick` and `funerals` left the placeholder paths (49 left); `npm run check` in `parish` (no shared file changed)
- [x] Notes: Parish backend (156 actions, 17 endpoint rows, the step D paragraph, tests, e2e), database (079, 36 names, Params, plan check), frontend; Platform backend (182 endpoints) and frontend notes; `Doc/Backend/README.md`; script README; MAPPING 5.14, 5.15, 5.17 Tested; the next script 080
- [ ] The owner's browser click-through of the Anointing and Funeral screens and the printed death and burial certificate

### Step E
- [x] Script 080: `Parish.ImportBatch` kinds 1..6, one staging table `Parish.SacramentImportRow` and one table type for the four registers (decision: one shape with a kind instead of one staging table per register, see `SUMMARY.md`), `Parish.usp_SacramentImport_Manage` (1 stage, 2 confirm, 3 discard, 4 summary, 5 rows; 26 error bits with the rules of the register forms); applied twice; 10 row checks PASS (`check_080.sql`, rolled back; three wrong expectations of the first run corrected in the check, not in the procedure); volume check: 2,000 rows staged in 579 ms and confirmed in 406 ms
- [x] Backend: `SacramentImportKind`, `SacramentImportRowDTO`, the results and `SacramentImportErrors`, `ISacramentImportRepository` / repository, `SacramentImportTemplates` (one definition per register, `SacramentImportColumn`, `SacramentImportTexts`), `ISacramentImportService` / service, four thin controllers (`BaptismImport`, `EucharistImport`, `ConfirmationImport`, `MatrimonyImport`, 6 actions each, features 9 to 12), `Params.SacramentImport`, `StoredProcedure` 38, 10 messages, `ImportLimits.SacramentMaxRows` 2,000, `ApiActionName` Parish 180, DI, Swagger docs
- [x] Tests: four controller test classes, 24 actions in `SacramentAccessTests`, `SacramentImportServiceTests` (every register's template and messages); Parish API 1,615, Application 804, solution 4,898; build 0 warnings, 0 errors
- [x] e2e `e2e-phase5-imports.ps1`: 10 / 10 direct and through the gateway; with it all five phase 5 scripts (57 cases) and `e2e-phase4-imports.ps1` (14, the batch kinds changed) pass through the gateway
- [x] Frontend `modules/sacrament-import` (one page for the four routes) and an Import button on the four register lists; `npm run check` in `parish` (no shared file changed)
- [x] Notes: Parish backend (180 actions, 24 endpoint rows, the step E paragraph, tests, e2e), database (080, 38 names, Params, volume check), frontend; Platform backend (206 endpoints) and frontend notes; `Doc/Backend/README.md`; script README; MAPPING 5.3, 5.6, 5.9, 5.13 and 5.10 Tested; the next script 081
- [x] `TEST.md`, `SUMMARY.md` written; phase 5 in `Testing`
- [ ] The owner's browser click-through of the four import pages (`TEST.md` UI cases)

## 5. Definition of done
The gates of the legacy-migration skill (section 6) for every step: MAPPING rows final (5.16 Deferred to phase 6, 5.18 Dropped); scripts applied twice, plans checked on 100,000 rows, static checks clean; build 0 warnings and every test passing; `npm run check` in the apps touched with the shared files byte-identical; the e2e scripts passing direct and through the gateway; the coverage check of the legacy endpoints of Inventory C section 12; notes in both places; no secret in any file.
