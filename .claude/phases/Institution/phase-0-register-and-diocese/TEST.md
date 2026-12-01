# Phase IN0 - test plan and results

## Scope and environment

Register and Diocese pages of the Institutions module (items IN0-1 to IN0-9 of `PHASE.md`): scripts 619 to 626, the DPCommon services, the Diocese API controllers `Institution`, `InstitutionParish` and `InstitutionImport` (feature 73), and the `diocese` app module `institutions`. Development database `optionccom_parish`; Diocese API on 5083. The scripts are **not applied yet** (the owner applies them), so every database and end-to-end case is Not Run.

## Automated tests (commands, counts)

| Command | Result (2026-11-27) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (artifacts in the scratch folder: the running APIs lock `bin`) | 0 warnings, 0 errors |
| `dotnet test tests/Shared/Common/DPCommon/CatholicConnect.DPCommon.Application.Tests` | 1046 passed, 0 failed (new: `InstitutionServiceTests`, `InstitutionParishServiceTests`, `InstitutionImportServiceTests`, `InstitutionValidatorTests`, one `DPCommonExtensionTests` case) |
| `dotnet test tests/Services/Diocese/CatholicConnect.Diocese.API.Tests` | 3195 passed, 0 failed (new: `InstitutionControllerTests`, `InstitutionParishControllerTests`, `InstitutionImportControllerTests`, `InstitutionAccessTests`, `InstitutionQueryDTOValidatorTests`, and the per-service Swagger docs test covers the three new controllers) |
| `dotnet test CatholicConnect.slnx` | 17 failed, none in code of this phase: Gateway.Tests 12 (`GatewaySettingsFilesTests`: Congregation 5087, Report 5088, eight services), Core.Tests 4 (`MapApiHomeSetup_OutsideDevelopmentAndStaging_MapsNothing`), Parish.API.Tests 1 (`NewsAccessTests`: `ConvertEventToNews` not listed). They come with the `origin/dev` merge (0ab726bc); reported, not fixed here |
| `npm run check` in `Source/Frontend/diocese` | typecheck, ESLint (0 warnings), build: pass |
| Review greps of the frontend standards (F-17, F-18, F-6) on `src/modules/diocese/institutions` | nothing but list-emptiness checks |
| `Source/Tests/Database/Institution/phase-0-register-and-diocese/db-test-619-626-register.sql` | Not Run (scripts not applied) |
| `Source/Tests/E2E/Institution/phase-0-register-and-diocese/e2e-in0.ps1` (parses: 0 errors) | Not Run (scripts not applied) |

## Cases

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| D1 | Yes | Database | Scripts 619 to 626 apply twice | `sqlcmd -C -I -b -i` each, in order, twice | no error, no duplicate rows | | Not Run | |
| D2 | Yes | Database | Every ActionId of 623, 624, 625: success and refusal codes | run `db-test-619-626-register.sql` | every line PASS, nothing left (rolled back) | | Not Run | |
| D3 | Yes | Database | List and similar-name plans on 100,000 rolled-back rows | plan script (to write with the run) | seeks on `IX_Institution_List`, `IX_Institution_DioceseId_NameKey` | | Not Run | |
| T0 | Yes | API | Sign-in of the two seeded administrators | `e2e-in0.ps1` | two tokens | | Not Run | |
| T1 | Yes | API | Options: 14 types without Seminary, parishes of the diocese, 10 categories, 6 document types | `e2e-in0.ps1` | as stated | | Not Run | |
| T2a-f | Yes | API | Add (with Admin, job roles copied), duplicate 409, validator 400s, parish of another diocese 422, Independent Catholic 201 | `e2e-in0.ps1` | as stated | | Not Run | |
| T3 | Yes | API | Similar names (St / Saint, apostrophe, plural s; exact; own row left out) | `e2e-in0.ps1` | as stated | | Not Run | |
| T4a-b | Yes | API | List: count, CanEdit per owner, Admin name, filters, search, sort, bad sort 400 | `e2e-in0.ps1` | as stated | | Not Run | |
| T5a-c | Yes | API | Get, update 200, update of a parish-owned institution 403, administrators | `e2e-in0.ps1` | as stated | | Not Run | |
| T6a-b | Yes | API | Supporting parishes: add, duplicate, other diocese, not owned, end (order), delete | `e2e-in0.ps1` | as stated | | Not Run | |
| T7 | Yes | API | Close (future refused, again 409), reopen (again 409) | `e2e-in0.ps1` | as stated | | Not Run | |
| T8 | Yes | API | Delete: not owned 403, Admin-only staff 200, then 404 | `e2e-in0.ps1` | as stated | | Not Run | |
| T9 | Yes | API | Import template download | `e2e-in0.ps1` | 200, `.xlsx` | | Not Run | |
| T10 | Yes | Security | Anonymous 401; other diocese 404; Read Only write 403 | `e2e-in0.ps1` | as stated | | Not Run | |
| U1 | Yes | Unit | Service outcomes, messages and status codes; validators; controller attributes and feature 73; filter asks for write on every write action | `dotnet test` | pass | 1046 / 3195 passed | Pass | command output 2026-11-27 |
| M1 | Yes | Browser | List: filters, search, paging, owner badges, View only on parish- or congregation-owned rows | owner, in the browser | as prototype page 2 | | Not Run | |
| M2 | Yes | Browser | Add Institution: Owned By, recognition date only for Independent Catholic, similar names while typing, first Admin, Save opens the details | owner | as prototype page 3 | | Not Run | |
| M3 | Yes | Browser | Details: tabs Profile, Supporting Parishes (add, end, delete), Administrators; Edit; Close and Reopen; read only for a parish-owned one | owner | as prototype pages 4 and 4a | | Not Run | |
| M4 | Yes | Browser | Import: template, upload a workbook with valid, error and similar rows, check counts and messages, Confirm imports the valid rows, Cancel discards | owner | as prototype page 5 | | Not Run | |

## Coverage check

New module (no legacy screens). Every endpoint of the three controllers has a case: `GetInstitutionOptions` T1; `SaveInstitution` T2; `GetSimilarInstitutions` T3; `GetInstitutions` T4; `GetInstitution`, `UpdateInstitution`, `GetInstitutionAdministrators` T5; `GetSupportingParishes`, `SaveSupportingParish`, `EndSupportingParish`, `DeleteSupportingParish` T6; `CloseInstitution`, `ReopenInstitution` T7; `DeleteInstitution` T8; `GetInstitutionTemplate` T9; `ValidateInstitutionImport`, `CommitInstitutionImport` M4 and the unit tests (a workbook is needed). Every page of the prototype pages 2 to 5 has a manual case (M1 to M4).

## Defects found

None in this phase's code so far. Found outside it: the 17 failing tests listed above (from the `origin/dev` merge).

## Result

Not finished: the database and end-to-end cases wait for the scripts to be applied; the browser cases wait for the owner.
