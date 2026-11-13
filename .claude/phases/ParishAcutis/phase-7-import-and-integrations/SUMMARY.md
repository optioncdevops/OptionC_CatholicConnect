# Phase 7 - summary (status at 2026-11-12)

**State: Testing (item 6.6 built and tested through the API; 7.4 Blocked; 6.7, 3.5, 4.5, 4.6 Deferred).** Not Closed: the pages are not run against the live API and not clicked through (`TEST.md` UI-1 to UI-4).

## Result

Item 6.6, Import Readings, replaces a legacy import that never completed (it answered "Failed" on every path, saved nothing, kept uploads in a public folder and used GemBox and an OLE DB driver). Now: `GET LiturgyReading/GetTemplate` builds the workbook in memory (sheet "Reading" with the nine columns, `*` on the required ones, sheet "Instructions"); `POST ImportValidate` reads the file and answers the counts, every row and every error (row, column, message) without writing; `POST ImportCommit` validates again on the server and saves all rows in one transaction or none (422 with the errors, 409 for a date that already has a reading, even when another request took it a moment earlier). No file is kept; no staging table; the user comes from the token. The page `/import-reading` is a four-step stepper (Download Template, Upload Data, Validate Data, Save Data) with an Import Reading button on the Liturgy Calendar for Read/Write users.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Script | 1 | `067_ParishAcutis_LiturgyReading_Import.sql` (applied three times to `optionccom_parish`) |
| Table type / procedure | 1 / 1 | `ParishAcutis.LiturgyReadingImportType`, `usp_LiturgyReading_Import` (ActionId 1 and 2) |
| Endpoints | 3 | `LiturgyReading/GetTemplate, ImportValidate, ImportCommit` (ParishAcutis now has 47) |
| Shared code | backend: `Excel` helper in `CatholicConnect.Unified` (BSoft.XlsxForge 1.2.0, decision D11), `ConversionHelper.ToDateOnlyNull`, `FileDownloadResult.FileName`; frontend: `downloadBlob` in all six apps |
| New unit tests | 146 | Application 84, API 37, Unified 24, Core 1 (coordinator run, 0 failed) |
| End-to-end | 43 | `e2e-phase7.ps1` 43 / 43 (coordinator run); `e2e-phase6.ps1` 54 / 54 after its fix |
| Frontend | | `LiturgyReadingImportPage`, `LiturgyImportResultView`, three service calls, three hooks, validator limits (2 MB, 1,000 rows, .xlsx); parish-acutis 45 tests, `npm run check` passes in the six apps |

## Decisions and differences from the plan

- **7.4 Forgot / reset password: Blocked.** A reset link can only be delivered by mail and mail is off until the owner gives SMTP values; building the token table without a way to send it would leave a dead feature. The legacy defect (the link returned in the HTTP response, anyone could reset any password) is not reproduced.
- **6.7 saint of the day, 3.5 / 4.5 sign-in-as, 4.6 EDV import: Deferred** (integrations, decision D-C3 / D-A7 / D-B3); nothing was built, as the owner has not asked.
- The plan said "template generated in memory, table-valued parameter, no staging table": done as designed. The plan said the helper would exist already: it did not, so it was written (decision D11).
- A file problem is 400 (upload checks) or 422 (not a real workbook, wrong header, no rows, too many rows); a readable file with row errors is 200 "Data Validated With Errors." (read `errorRows`); more than 200 errors list 200 plus a closing note with row 0.
- A file with no valid row cannot go to the Save step.

## Legacy defects fixed / not reproduced

Import never completed and always answered Failed; the only check was the header; uploads kept forever under `wwwroot` (public); OLE DB and GemBox dependency and a licence key in source; the staging rows had no owner; the template carried a developer's absolute path in its metadata; a non-xlsx file crashed the page.

## Not done / open

- The owner's browser click-through (`TEST.md` UI-1 to UI-4) and a run through the gateway (https profile).
- 7.4 needs SMTP values (owner); 6.7, 3.5, 4.5, 4.6 need the owner's request.
- (Settled the same day: the e2e scripts of phases 0 to 5 were fixed to the current model and re-run, all pass; see `PHASES.md` open item 7.)
- `dotnet format --verify-no-changes` still lists findings in files of earlier work (IMPORTS on a `GlobalUsings.cs`, IDE0001, IDE0002, xUnit2032, line endings); none in a file of this phase.
