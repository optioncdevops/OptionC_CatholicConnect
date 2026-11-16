# Phase 2 - test plan and results (partial: General Settings 2.2 and 2.3, Import Vicariate 2.7, Import Parish 2.11)

This file is the proof for what has been run. A case without an actual result is `Not Run`. The parts of phase 2 not covered here (the imports, the parish and mission parish pages again through the gateway, item 2.0 in a browser) have no recorded run yet.

## Scope and environment

| Item | Value |
|---|---|
| Date | 2026-11-13 |
| Database | (a) **local** SQL Server Express instance, database `optionccom_parish_local` (scratch, Windows authentication), scripts `001` to `077` applied twice; (b) the **shared development database** `optionccom_parish` (server 192.168.1.7), script `077` applied twice on 2026-11-13, scripts through `076` were already there |
| API | `CatholicConnect.Diocese.API`, `http` profile, port 5083, Development settings, connection string and `Doc_BasePath` from environment variables (no secret in any file); **not** through the gateway |
| Account | a fictional diocese and administrator made by `1.GoLiveScript/001`, a random password kept only in the environment |

## Automated tests (commands and counts)

| Command | Result |
|---|---|
| `dotnet test tests/Services/Diocese/CatholicConnect.Diocese.API.Tests` | 288 passed, 0 failed (133 before General Settings: +83 for it, +36 for the Import Vicariate and +36 for the Import Parish controller, upload validator and access filter) |
| `dotnet test tests/Services/Diocese/CatholicConnect.Diocese.Application.Tests` | 349 passed, 0 failed (147 before: +54 for `DioceseSettingService`, +59 for `VicariateImportService`, +89 for `ParishImportService`) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx --no-build` | every project passed (ParishAcutis 826 + 439, Parish 598 + 327, Core 231, Unified 639, Gateway 85, Diocese 288 + 349, the others as before) |
| `npm run check` in `Source/Frontend/diocese` (PowerShell) | `tsc -b`, `eslint --max-warnings 0`, vitest 18 files / 66 tests, `vite build`: all passed |

## Database cases (procedure `Diocese.usp_DioceseSetting_Manage`, run by hand on the local copy)

| Id | Required | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 001 to 077 applied twice | 0 failures | 0 failures on both passes | Pass |
| DB-2 | Yes | ActionId 1, diocese with no settings row | typed ids, no prefix, no banner | as expected | Pass |
| DB-3 | Yes | ActionId 1, unknown diocese | no row | no row | Pass |
| DB-4 | Yes | ActionId 2 automatic with prefixes, then typed | Result 1; prefixes and Google id cleared for typed | as expected | Pass |
| DB-5 | Yes | ActionId 2 and 3 and 6 for an unknown diocese | Result 0 | 0 | Pass |
| DB-6 | Yes | ActionId 3 eleven times | ids 1 to 10, then -3 | as expected | Pass |
| DB-7 | Yes | ActionId 5 own and other diocese | names / no row | as expected | Pass |
| DB-8 | Yes | ActionId 4 twice | 1 with the stored name, then 0 | as expected | Pass |
| DB-9 | Yes | ActionId 6 twice, 7, 8 | previous name returned (NULL, then the first); logo and signature names read back | as expected | Pass |
| DB-10 | Yes | Unknown ActionId | error 50001 | caught 50001 | Pass |
| DB-11 | No | Plan check on 100,000 rows | - | not needed: every access is a primary key or an index seek on `DioceseId` | N/A |

## End-to-end cases (`e2e-phase2-settings.ps1`, 32 cases, run 2026-11-13, direct on port 5083)

All 32 cases passed (ST-1 to ST-32): sign-in, anonymous refused (401), settings read, save with prefixes and Google fields (200 "Updated Successfully."), read back, missing prefix (400, the message), prefix of 16 characters (400), Google url of 501 characters (400), typed ids keep no prefix, a script named `.png` refused, a banner over 2 MB refused, a PNG banner saved (201 "Saved Successfully."), served as `image/png` with `X-Content-Type-Options: nosniff`, listed without a stored file name, the eleventh banner refused (409 with the message), ten files on disk and none for the refused one, a banner deleted (200 "Deleted Successfully."), deleted again (404), no longer served (404), its file removed from disk, an id of nobody (404), no logo yet (404), logo saved and served, logo replaced and the old file removed, logo over 1 MB refused, signature saved and served and the logo untouched, `hasLogo` and `hasSignature` true and no stored file name in any answer, Read Only (GET 200, PUT / upload / delete 403), Deny (GET 403). The script restored the settings row, the banners and the access right (checked afterwards: no banner, no settings row, right 1).

## Import Vicariate (item 2.7)

Database (script `078`, procedure `Diocese.usp_VicariateImport_Manage`): applied twice to the local copy and to the shared development database (exit 0 each time); every case of the procedure run by hand on the local copy in a rolled-back transaction with a fictional pastor: DB-12 clean check returns nothing, DB-13 existing code / name / e-mail and an unknown vicar return -99, -98, -97 and -2, DB-14 a refused commit saves nothing, DB-15 a commit saves the rows with the file values, DB-16 the same file again is refused with the three codes, DB-17 automatic ids IMP1, IMP2, IMP3 in row order with a code in the file ignored, DB-18 unknown ActionId throws 50001. All Pass.

End to end (`e2e-phase2-vicariate-import.ps1`, 21 cases, 2026-11-13): run twice, **21 of 21 on the local copy** and **21 of 21 on the shared development database** (through a temporary fictional diocese that was deleted afterwards; counts back to 1 diocese and 2 users). The cases: sign-in; the three actions refused without a token (401); the template is an xlsx with the worksheets Vicariate, Vicar General List and Instructions, served with `nosniff`; a `.csv` name (400); text named `.xlsx` (422); wrong headings (422 "Heading Of Column A Must Be Vicariate Id."); headings only (422 "The File Has No Data Rows."); two good rows validate (200 "Data Validated Successfully.") and validating saves nothing; five rows with errors (name required, mobile format, unknown vicar, repeated e-mail, future date) answer 200 "Data Validated With Errors." with each error naming its row, column and message; a commit of that file is refused (422) and saves nothing; a commit of the good file (201 "Imported Successfully.", 2 rows) saves the file values with the start date defaulting to the establishment date; the same file again is refused on id, name and e-mail already used, on both validate and commit; automatic ids follow the prefix in row order and ignore the Id column; Read Only (template 200, validate and commit 403); Deny (template 403). The script removed what it made and restored the settings, the code counter and the access right.

| Id | Required | Case | Status |
|---|---|---|---|
| IM-GW | Yes | the same script through the gateway | Not Run (gateway not started) |
| IM-UI | Yes | `/import-vicariate` in a browser: the four steps, the template download, a good file, a file with errors, a refused save, a Read Only role | Not Run (no browser here; for the owner) |
| IM-FILES | No | a real Excel-made workbook (the e2e files are written by the script as minimal valid xlsx; the template downloaded from the API is also read by the same library) | Not Run with a workbook saved by desktop Excel |
## Import Parish (item 2.11)

Database (script `079`, procedure `Diocese.usp_ParishImport_Manage`): applied twice to the local copy and to the shared development database (exit 0 each time); every case of the procedure run by hand on the local copy in a rolled-back transaction with fictional pastors: DB-19 clean check returns nothing, DB-20 vicariate, state / country, administrator e-mail, parish e-mail and a pastor chosen twice return -5, -6, -96, -97 and -2 (the first use of a pastor is accepted), DB-21 a refused commit saves nothing, DB-22 a commit saves the rows (codes T79-1, T79-2 from the counter in row order with a code in the file ignored, start date = establishment date, the administrator account with role 1 and no gender, the password readable with `dbo.fn_PasswordDecrypt`, the pastor linked), DB-23 the same file again refused with -96, -97 and -2, DB-24 unknown ActionId throws 50001, DB-25 typed ids: a repeated id is -99 and a single typed row saves with its code. All Pass.

End to end (`e2e-phase2-parish-import.ps1`, 27 cases, 2026-11-13): run twice, **27 of 27 on the local copy** and **27 of 27 on the shared development database** (through a temporary fictional diocese that was deleted afterwards; counts back to 1 diocese and 2 users). The cases: sign-in; the three actions refused without a token (401); the template is an xlsx with the six worksheets (Parish, Vicariate List, Pastor List, Country List, State List, Instructions), served with `nosniff`, and its lists hold the fictional vicariate, the free pastors and the country; a `.csv` name (400); text named `.xlsx` (422); wrong headings (422 "Heading Of Column A Must Be Parish Id."); the legacy 14-column file (422 "Heading Of Column O Must Be Administrator First Name *."); headings only (422); three good rows validate (200 "Data Validated Successfully.", vicariate by id, by name and none; pastor by "Id: Name", by id and none) and validating saves nothing; eight rows with errors (name, zip code, unknown vicariate, repeated e-mail, future date, weak administrator password, state of another country, unknown pastor) answer 200 "Data Validated With Errors." with each error naming its row, column and message; a commit of that file is refused (422) and saves nothing; a commit of the good file (201 "Imported Successfully.", 3 rows) saves the file values (start date = establishment date, administrator account with role 1, linked to its parish, no gender), the passwords are stored encrypted and match what the file held, the pastors are linked to their parishes, and no answer of validate or commit contains a password; the same file again is refused (the pastors are no longer free, id, e-mail and login already used) on both validate and commit; a row that only collides with saved data gets the three database messages; automatic ids follow the prefix in row order and ignore the Id column; Read Only (template 200, validate and commit 403); Deny (template 403). The script removed what it made and restored the settings, the parish code counter and the access right.

| Id | Required | Case | Status |
|---|---|---|---|
| PI-GW | Yes | the same script through the gateway | Not Run (gateway not started) |
| PI-UI | Yes | `/import-parish` in a browser: the four steps, the template download, a good file, a file with errors, a refused save, the password warning, a Read Only role | Not Run (no browser here; for the owner) |
| PI-SIGNIN | No | an imported parish administrator signs in to the Parish API | Not Run (the stored password was checked with `dbo.fn_PasswordMatches`; the Parish API was not started) |
| PI-FILES | No | a real Excel-made workbook (the e2e files are written by the script as minimal valid xlsx; the template downloaded from the API is also read by the same library) | Not Run with a workbook saved by desktop Excel |
## Not run

| Id | Required | Case | Why |
|---|---|---|---|
| GW-1 | Yes | the same script through the gateway (`-BaseUrl http://localhost:5080/diocese`) | gateway not started in this session |
| DEV-1 | Yes | script 077 and its e2e script on the shared development database | **Pass 2026-11-13:** 077 applied twice (exit 0), `e2e-phase2-settings.ps1 -UseUserSecrets` 32 / 32 through a temporary fictional diocese that was removed afterwards (counts back to 1 diocese, 2 users) |
| UI-1 | Yes | `/settings` in a browser: radio and prefix fields, the Google Calendar fields, logo and signature upload and replace, banner upload, delete and the ten-banner limit, a Read Only role | no browser here; for the owner |
| UI-2 | Yes | item 2.0 modules (`/diocese`, `/vicariates`, `/parishes`, `/mission-parishes` and their add / edit / profile pages) in a browser against the live API | no browser here; for the owner |

## Defects found

| # | Where | What | Fixed |
|---|---|---|---|
| 1 | script 077, first version | `THROW` after the closing `END` of an `IF` block is a syntax error (the statement before it must end with a semicolon) | Yes: `END;` |
| 2 | `e2e-phase2-settings.ps1`, case ST-30 | the check forbade the text "FileName" in the answer, but the banner list carries `originalFileName` by design | Yes: it now forbids `storedFileName`, `logoFileName` and `signatureFileName` |

## Result

Items 2.2 and 2.3: built, unit-tested and proven end to end through the real API on a local copy of the database; `Tested` against the shared development database through the API (the gateway was not run) and **not** `Verified` (owner's click-through open).
