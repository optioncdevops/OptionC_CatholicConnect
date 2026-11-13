# Phase 7 - test plan and results

Item 6.6 (Import Readings): database and backend built and tested on 2026-11-12; the frontend stepper is built separately and its cases are `Not Run` here. Items 7.4 (forgot / reset password, SMTP values needed), 6.7, 3.5, 4.5 and 4.6 are Blocked or Deferred and have no case. `Required` = must pass before the phase closes. The case ids are those printed by `e2e-phase7.ps1`.

## 1. Scope and environment

Item 6.6 of `Doc/Migration/ParishAcutis/MAPPING.md`: `LiturgyReading/GetTemplate`, `ImportValidate`, `ImportCommit` (contract: `API-CONTRACT.md`), the shared Excel helper `IExcelWorkbookService` of `CatholicConnect.Unified` (BSoft.XlsxForge 1.2.0), script `067_ParishAcutis_LiturgyReading_Import.sql`. Environment: development database `optionccom_parish` (script 067 applied three times, the last time after the plan check wrote its result into the header), the ParishAcutis API on the `http` profile (port 5081, started by the run and stopped afterwards; the run through the gateway was not repeated). The secrets are read from the user-secrets of the API into the shell environment and are written nowhere.

## 2. Automated tests

| Project | Command | Result (2026-11-12) |
|---|---|---|
| Whole solution build | `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| ParishAcutis Application tests | `dotnet test` | 383 passed (299 before: 84 new, `LiturgyReadingImportServiceTests`) |
| ParishAcutis API tests | `dotnet test` | 752 passed (715 before: 37 new; the controller tests, `LiturgyReadingImportDTOValidatorTests`, the three actions added to `LiturgyReadingAccessTests` and the Swagger docs test) |
| Unified tests | `dotnet test` | 624 passed (600 before: 24 new, 14 for `ExcelWorkbookService`, 10 for `ConversionHelper.ToDateOnlyNull`) |
| Core tests | `dotnet test` | 231 passed (230 before: 1 new, the download name of `ApiFileResultArgs`) |
| Other projects | `dotnet test CatholicConnect.slnx` | Diocese 126 + 137, Parish 591 + 317, Gateway 85, DPCommon 2, EDCommon 2, Donor / Event / EventAcutis 1 each: all pass |
| Format | `dotnet format CatholicConnect.slnx --verify-no-changes --severity info --no-restore` | no finding in a new file; findings that were there before and are not in this change: `IMPORTS` on the `GlobalUsings.cs` of seven test and source projects (the Diocese and Parish ones too), `IDE0001` in `ParishAcutis` `DioceseRepository.cs`, `IDE0002` in `PagedQueryDTOValidatorTests.cs`, `xUnit2032` in `BaseControllerTests.cs`, and `ENDOFLINE` / `FINALNEWLINE` in files of other projects |
| Review greps | `inheritdoc`, private methods in the service projects, `Private Helper Methods`, secret patterns in the changed files | nothing printed |
| `parish-acutis` frontend | `npm run check` | not part of this change (sibling work) |

## 3. Cases

### API (end to end, `e2e-phase7.ps1`: 43 / 43 PASS, run against the real API and database; every temporary account, reading and right removed)

| Id | Req | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| SETUP | Yes | Four temporary accounts (roles 1, 3 Read/Write, 4 Read Only, 5 no right) sign in | four tokens | four tokens | Pass |
| API-5.1 | Yes | Anonymous: template, validate, commit | 401 x 3 | 401 401 401 | Pass |
| API-5.2 | Yes | A role without the Liturgy Calendar right | 403 x 3, nothing written | 403 403 403, 0 rows | Pass |
| API-5.3 | Yes | Read Only | template 200; validate and commit 403, nothing saved | 200 403 403 | Pass |
| API-1.1 | Yes | `GetTemplate` | 200, the Excel media type, `filename=LiturgyReadingTemplate.xlsx`, a zip (PK) | 200, 8,125 bytes, `attachment; filename=LiturgyReadingTemplate.xlsx` | Pass |
| API-1.2 | Yes | The template opened as a zip | worksheets Reading and Instructions, the nine headings, `yyyy-mm-dd`, no data | all present | Pass |
| API-1.3 | Yes | The template uploaded as it is | 422 "The File Has No Data Rows." (its headings are the expected ones) | as expected | Pass |
| API-1.4 | No | The Acutis Admin also gets it; nothing is kept between calls | 200, same size | 200, same size | Pass |
| API-2.1 | Yes | Clean file: a text date, an Excel date cell, line breaks, Greek / Cyrillic / Hebrew / Japanese / emoji | 200 "Data Validated Successfully.", 3 / 3 / 0, rows 2 to 4 | as expected | Pass |
| API-2.2 | Yes | The preview rows | dates `2095-03-04,2095-03-05,2095-03-06` (the Excel date as `yyyy-MM-dd`), titles, `isValid` | as expected | Pass |
| API-2.3 | Yes | Validate writes nothing | row count unchanged | unchanged | Pass |
| API-2.4 | Yes | A file with errors (12 rows) | 200 "Data Validated With Errors.", 12 / 1 / 11 | 12 / 1 / 11 | Pass |
| API-2.5 | Yes | Date errors: empty, not `yyyy-MM-dd`, year 1899 | the three messages, column `Date` | as expected | Pass |
| API-2.6 | Yes | Required cells: Title, First Reading, Alleluia, Gospel | "... Is Required." on each column | as expected | Pass |
| API-2.7 | Yes | Title of 501 and first reading of 20,001 characters | the limit messages | as expected | Pass |
| API-2.8 | Yes | A date repeated in the file; a date that already has a reading | row 12 names row 11; row 13 "A Reading Already Exists For This Date." | as expected | Pass |
| API-2.9 | Yes | Row list and error order | only row 11 valid; errors in row order | `000000000100`, ordered | Pass |
| API-2.10 | Yes | A blank row between two readings | skipped, not counted, rows 2 and 4 | 2 rows, numbers 2,4 | Pass |
| API-2.11 | No | Headings in another case, with spaces, "Day of Special" | accepted | accepted | Pass |
| API-2.12 | Yes | Exactly 1,000 rows | 1,000 valid | 1,000 valid | Pass |
| API-2.13 | Yes | 1,001 rows | 422 "The File Has More Than 1,000 Rows.", no data | as expected | Pass |
| API-2.14 | Yes | A wrong heading in column B | 422 "Heading Of Column B Must Be Title *." | as expected | Pass |
| API-2.15 | Yes | A `.xls` name; text named `.xlsx`; `PK` + junk | 400 type; 422 type; 422 "File Is Not A Valid Excel Workbook." | as expected | Pass |
| API-2.16 | Yes | An empty file; no file part; a file over 2 MB | 400 each with "File Is Empty." / "File Is Required." / "File Must Be At Most 2 MB." in `errors` | as expected | Pass |
| API-2.17 | Yes | Headings only | 422 "The File Has No Data Rows." | as expected | Pass |
| API-3.1 | Yes | Commit of the file with errors | 422 "The File Has Errors. Nothing Was Saved.", same counts and errors, not even the valid row saved | as expected | Pass |
| API-3.2 | Yes | Commit of the clean file | 201 "Imported Successfully.", `importedRows` 3 | as expected | Pass |
| API-3.3 | Yes | The readings in the grid | 3 readings by date | 3 | Pass |
| API-3.4 | Yes | `GetReading` of the Excel-date row | date 2095-03-05, LF and CRLF kept, optional texts saved | as expected | Pass |
| API-3.5 | Yes | The non-ASCII row | text equal character for character, empty optional texts null | equal | Pass |
| API-3.6 | Yes | Audit | `CreatedBy` = the token user although `createdBy`, `userId`, `isDeleted`, `CreatedAt` were sent; not deleted; no updater | `19|0|now|noupdater` | Pass |
| API-3.7 | Yes | The same file again | 422, every row "A Reading Already Exists For This Date.", nothing more saved | as expected | Pass |
| API-3.8 | Yes | A date twice in the file, committed | 422, neither reading saved | as expected | Pass |
| API-3.9 | Yes | Commit of 1,000 rows | 201, `importedRows` 1000, 1,000 rows in the table | as expected | Pass |
| API-3.10 | Yes | The Acutis Admin imports | 201, creator = the admin account | as expected | Pass |
| API-3.11 | Yes | Commit with a wrong extension, no file, the empty template | 400, 400, 422 | 400 400 422 | Pass |
| API-7.1 | Yes | Every message of the run | Title Case, ends with a period | 16 distinct messages, all Title Case | Pass |
| API-7.2 | Yes | No password, hash, stack trace or library name in an answer | none | none | Pass |
| DB-1.1 | Yes | Script 067 | no dynamic SQL, no `SELECT *`, no cursor, no `WHILE`, no `NOLOCK` | none | Pass |
| DB-1.2 | Yes | The procedure with the same date twice in `@Rows`; an unknown `@ActionId` | `-1` and nothing saved; `THROW 50001` | `-1`, 0 rows; "Unknown ActionId." | Pass |
| DB-1.3 | Yes | 100,000 readings, a 1,000-row `@Rows` (500 taken dates) | ActionId 1 finds 500 in under 400 ms warm, ActionId 2 commits the other 500 in under 1,000 ms | 500; 15 ms and 31 ms | Pass |
| DB-1.4 | Yes | After the rolled-back seed | nothing left | nothing left | Pass |
| CLEAN | Yes | After the run | no temporary reading, account or right; rights of role 1 as before (`7/37`) | 0 / 0 / 0, `7/37 -> 7/37` | Pass |

The earlier phase 6 script `e2e-phase6.ps1` was run again after the controller gained its second service: 54 / 54 pass, nothing left behind.

### Plan check (DB-1.3, also in the header of script 067)

`SET STATISTICS PROFILE` with 100,000 readings (about 3 KB of text each, one transaction, rolled back, 0 rows left) and a 1,000-row `@Rows`: ActionId 1 reads `@Rows` once (an ordered index scan of the table variable) and does 1,000 index seeks on `UX_LiturgyReading_LiturgyDate` (3,213 logical reads, no scan of the large table); 187 ms for the first call (compile), 15 ms warm. ActionId 2 with the 500 new rows: 57 ms in the manual run, 31 ms in the script. Both are far below the 200 ms target of backend rule 0.28 for a warm call.

### UI (browser click-through, for the owner)

| Id | Req | Case | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| FE-1 | Yes | Frontend static checks | `npm run check` in `Source/Frontend/parish-acutis` (typecheck, ESLint `--max-warnings 0`, vitest, build) | all four pass | passes, 14 test files, 45 tests (coordinator run, 2026-11-12) | Pass |
| FE-2 | Yes | Shared files in the six apps | `md5sum` of `downloadFile.ts`, `downloadFile.test.ts`, `Fact.tsx`, `calendarDates.ts` across the apps; `npm run check` in the other five | one hash per file; all pass | one distinct hash per file; event-acutis 45, event 45, donor 45, diocese 93, parish 78 tests, all pass (coordinator run) | Pass |
| FE-3 | Yes | Review greps of frontend standards section F | on `src/modules/liturgy-calendar` | each prints nothing | nothing printed (run by the frontend helper agent, not repeated by the coordinator) | Pass |
| UI-1 | Yes | The four steps of `/import-reading` with a good file | download the template, fill two rows, upload, validate, save | counts shown, a toast with "Imported Successfully.", the readings in the calendar | not run (frontend built separately) | Not Run |
| UI-2 | Yes | A file with errors | upload the error file of the case API-2.4 | the errors are listed per row; Save is not offered | not run | Not Run |
| UI-3 | Yes | Read Only | sign in with a Read Only role | no Import Reading button; a direct visit cannot save (403) | not run | Not Run |
| UI-4 | No | The template in Excel | open the downloaded file | two worksheets, bold headings, the date column shows `yyyy-mm-dd` | not run | Not Run |

Always also: anonymous refused, wrong right refused, no secret or password in any answer, messages in Title Case (all covered by the API cases above).

## 4. Coverage check (skill section 11), item 6.6

1. **Endpoints.** The legacy calls of the import (`Doc/Migration/ParishAcutis/Inventory/C_liturgy_shared.md` section 2.5 and 5): `GetReadingTemplateAsync` (C6) -> `GetTemplate`; `ImportReadingDataAsync` (C7) -> `ImportValidate` + `ImportCommit`; the three staff endpoints copied into the reading actions (`GetStaffImportedData`, `GetStaffFinalDataAsync`, `StaffFinalConfirmationAsync`) are not part of the liturgy feature and are Dropped.
2. **Procedures.** The legacy staging table `dbo.DataImport_Reading` (0 rows, no key) and the bulk copy through OLE DB are replaced by `ParishAcutis.usp_LiturgyReading_Import` (table-valued parameter, no staging table); no legacy procedure behind the import exists.
3. **Pages and routes.** `/import-reading` is built (`modules/liturgy-calendar/routes/index.tsx`, `LiturgyReadingImportPage`, 2026-11-12); FE-1 to FE-3 pass, its browser cases are `UI-1` to `UI-4` (Not Run). 7.4 `/forgot-password` is Blocked (SMTP).
4. **Fields and validations.** The nine columns and the `*` required set of the legacy template (Date, Title, First Reading, Alleluia, Gospel) are kept; the legacy validated only the header (and threw on a null cell): the new import checks the header, every cell, the date range, the lengths, dates repeated in the file and dates already taken.
5. **Grids and filters.** The preview of the four-step page is the `rows` list of `ImportValidate` (at most 1,000 rows) with the error list.
6. **Messages and statuses.** The legacy answered "Failed" with status 500 on every path; the new answers use `ParishAcutisMessages` constants in Title Case with explicit status codes (200, 201, 400, 409, 422).
7. **Permissions.** The legacy upload had no right check; now `[Authorize]` plus the Liturgy Calendar feature: Read Only may download the template only, a change needs Read/Write (cases API-5.1 to API-5.3, `LiturgyReadingAccessTests`).
8. **Side effects.** The legacy saved the upload into a public `wwwroot` folder and never deleted it, and committed a GemBox licence key in source: the new import keeps no file (in memory), uses the company package BSoft.XlsxForge (decision D11) and has no key. No mail, no trigger.
9. **Quality.** Build 0 / 0, 146 new unit tests, no private method, XML comments on every member without `inheritdoc`, constants in `StoredProcedure`, `Params`, `LiturgyReadingImportLimits` and `ParishAcutisMessages`, no SQL in a repository, `DefaultNumber` for the ActionIds, typed `date` parameters, nothing converted inline except the `ToDateOnlyNull` converter added to `ConversionHelper`.
10. **Docs.** The API contract, this file, the ParishAcutis backend and database notes and the script README are updated in this change; the Platform notes, `PHASE.md`, `LOG.md`, `SUMMARY.md`, `MAPPING.md` and `PHASES.md` are updated by the coordinator.

## 5. Defects found

1. The shared `FileDownloadResult` had no file name, so a download could not carry `Content-Disposition: attachment; filename=...`: fixed (`FileName` property, `ApiFileResultArgs` uses it when it is set, one new test in `CatholicConnect.Core.Tests`; backward compatible, an image still has no name).
2. In `e2e-phase7.ps1` itself, found by its first runs and fixed in the script (the API was right each time): a single result of `Where-Object` has no `.Count` in Windows PowerShell 5.1 (the cases wrap it in `@()`), a one-row `@((DataRow ...))` is flattened into nine one-cell rows (written `@(, (DataRow ...))`), a multipart request with no part at all is malformed (the "no file" probe sends another form field), and the admin test date lay inside the 1,000-day bulk range (moved to 2099-11-11).
3. Outside this phase: the end-to-end scripts of phases 0 to 5 still insert `PasswordHash` into `dbo.UserDetails` and use roles 36 to 40 (the model before scripts 050 and 051), so they cannot create their test accounts any more; the phase 6 script was repaired on 2026-11-12. They are not changed here.

No defect was found in the API, the procedure or the helper by the end-to-end run.

## 6. Result

Database and backend of item 6.6: **Tested** (43 / 43 end-to-end cases, 146 new unit tests, build 0 / 0, script 067 applied three times, plan checked on 100,000 readings). Not run: the browser cases `UI-1` to `UI-4`, a run through the gateway, and anything for 7.4, 6.7, 3.5, 4.5 and 4.6 (Blocked or Deferred). The phase is **not closed**.
