# Phase 6 - test plan and results

Backend and database are built and tested (2026-11-10). The frontend (calendar, grid, popup, form) was built on 2026-11-12: its static checks (FE-1 to FE-4) were run and pass; the pages were not run against the live API and not clicked through, so UI-1 to UI-3 stay `Not Run`. `Required` = must pass before the phase closes. The case ids below are those printed by `e2e-phase6.ps1` (the first plan used a shorter list; the plan's DB-1, API-2 to API-5 and UI-6 are covered by DB-1, API-1 to API-7 and UI-1).

## 1. Scope and environment

Items 6.1 to 6.5 of `Doc/Migration/ParishAcutis/MAPPING.md` (6.6 import and 6.7 saint of the day are phase 7). Environment: development database `optionccom_parish` (SQL Server 2022, collation `SQL_Latin1_General_CP1_CI_AS`), the ParishAcutis API (direct on 5081 with the `http` profile; behind the gateway on 5080 with the `https` profile), Windows PowerShell 5.1. The database connection comes from the API user-secrets and the environment of the shell (`SQLCMDSERVER`, `SQLCMDDBNAME`, `SQLCMDUSER`, `SQLCMDPASSWORD`); nothing secret is written in this file or in the script.

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| Full solution build | `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`) | 0 Warning(s), 0 Error(s), at the start (step 0) and after the change |
| Full solution tests, before the change (step 0) | `dotnet test CatholicConnect.slnx --no-build` | ParishAcutis API 634, ParishAcutis Application 272, Diocese API 126, Diocese Application 135, Core 230, Unified 600, Gateway 85, the group libraries and the four skeleton API projects as before: all passed |
| Full solution tests, after the change | `dotnet test CatholicConnect.slnx --no-build` | `Passed!  - Failed: 0, Passed: 715` ParishAcutis API (+81); `Passed! - Failed: 0, Passed: 299` ParishAcutis Application (+27); every other project unchanged and passing (Diocese API 126, Diocese Application 135, Core 230, Unified 600, Gateway 85) |
| End-to-end, direct | `e2e-phase6.ps1` against `http://localhost:5081/api/v1` | **54 cases, 54 passed, 0 failed** |
| End-to-end, through the gateway | `ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1`, API on the `https` profile | **54 cases, 54 passed, 0 failed** |
| End-to-end, re-run 2026-11-12 (review pass) | `e2e-phase6.ps1` direct against `http://localhost:5081/api/v1` (API `http` profile, development database), after the script was fixed (defect 6) | **54 cases, 54 passed, 0 failed**, cleanup line `readings=0 accounts=0 rights=0 admin=7/37->7/37`; run by the coordinator, not agent-reported. Not re-run through the gateway |
| `parish-acutis` | `npm run check` | not part of this change (frontend built separately) |

New unit tests (108): `LiturgyReadingServiceTests` 27 (every outcome of the six methods with its exact code and message, no user, repository exception), `LiturgyReadingControllerTests` 18 (class attributes, verbs, catalog action names, no audit or user field in any request type, status mapping), `LiturgyReadingValidatorTests` 37 (every rule and message of the four validators, including the boundaries 1900 / 2100, the 62-day window and the 20,000-character limits), `LiturgyReadingAccessTests` 26 (the real access filter against the real attributes: anonymous 401, no right 403, Read Only reads but cannot add, change or delete, Read/Write runs everything, every public action covered, none anonymous); the Swagger documentation test of the service (rule 0.22) also passes for the six new actions.

## 3. Cases

Result of the last run of `e2e-phase6.ps1`, direct and through the gateway (identical). Every case is `Required`.

| Id | Area | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| SETUP | Access | Four temporary accounts (Acutis Admin, Read/Write and Read Only on feature 9, no right) sign in | tokens issued | all four signed in | Pass |
| API-5.1 | Access | Anonymous calls to all six actions and a bad token | 401 each | 401 x 7 | Pass |
| API-5.2 | Access | A role with no right on the Liturgy Calendar calls all six actions | 403 each; nothing written | 403 x 6; 0 readings written | Pass |
| API-5.3 | Access | The 403 body | "You Do Not Have Permission To Perform This Action." | as expected | Pass |
| API-5.4 | Access | Read Only reads (3 GET) and tries to add, update and delete | 200 x 3; 403 x 3; nothing changed | 200 200 200; 403 403 403; target unchanged | Pass |
| API-5.5 | Access | Read/Write (role 38) and Acutis Admin (role 36) add a reading | 201 each | 201, 201 | Pass |
| API-1.1 | CRUD | Add a reading with all nine columns | 201 "Saved Successfully." and the new id | 201, id returned | Pass |
| API-1.2 | CRUD | Get by id | nine columns equal to the input, date `yyyy-MM-dd`, no audit column | equal; no audit or deleted field in the answer | Pass |
| API-1.3 | Audit | Creator and CreatedAt of an add | creator = token user, CreatedAt set, no updater | `{adminId}|set|null|null|0` | Pass |
| API-1.4 | Audit | `createdBy`, `updatedBy`, `userId`, `isDeleted` in the body | ignored | creator = token user, row not deleted | Pass |
| API-1.5 | CRUD | Update keeping its own date; clear optional fields | 200 "Updated Successfully."; changes visible; cleared field is `null` | as expected | Pass |
| API-1.6 | Audit | Updater and UpdatedAt of an update | updater = token user, UpdatedAt set, creator untouched | `{creator}|{updater}|set` | Pass |
| API-1.7 | CRUD | Update moves the reading to another free date | 200; the get shows the new date | as expected | Pass |
| API-1.8 | CRUD | Delete | 200 "Deleted Successfully."; get 404 "No Record Found."; soft delete with updater | as expected; row `IsDeleted = 1`, updater stamped | Pass |
| API-1.9 | CRUD | Delete again, update and get of a deleted or unknown id | 404 "No Record Found." each | 404 x 5 | Pass |
| API-1.10 | CRUD | New reading on the date of a deleted one | 201 | 201 | Pass |
| API-2.1 | Duplicate | A second reading for a taken date (insert) | 409 "A Reading Already Exists For This Date."; one row | as expected | Pass |
| API-2.2 | Duplicate | Update to a date another reading has | 409, same message, reading unchanged | as expected | Pass |
| API-2.3 | Concurrency | 3 rounds of 6 simultaneous adds of one date | one 201 and five 409 per round; one row per date; no 500 | `201,409,409,409,409,409` x 3; 3 rows | Pass |
| API-2.4 | Concurrency | Two readings moved to the same free date at once | one 200 and one 409; one reading holds the date | `200,409` | Pass |
| API-3.1 | Values | Future date 2099-12-31 and the limits 1900-01-01 and 2100-12-31 | 201 (the legacy refused a future date) | 201 x 4 | Pass |
| API-3.2 | Values | Title with digits, punctuation, quotes, `&`, `#` | accepted, round trip equal | equal | Pass |
| API-3.3 | Values | Title of exactly 500 characters | accepted, stored whole | length 500 | Pass |
| API-3.4 | Values | CRLF, LF, tab, blank lines; accents, Greek, Cyrillic, Hebrew, Japanese, Tamil, an emoji outside the BMP | round trip character for character (`-ceq`) | equal | Pass |
| API-3.5 | Values | The stored bytes | the exact UTF-16 text sent (nvarchar) | byte-equal for the non-ASCII text and for the line breaks | Pass |
| API-3.6 | Values | Optional texts omitted, empty, or only spaces and new lines | stored as NULL | NULL in both rows (first run failed for a text of spaces and a new line, see section 5) | Pass |
| API-3.7 | Values | Every text exactly 20,000 characters | accepted, stored whole | 40,000 bytes | Pass |
| API-3.8 | Validation | Every text 20,001 characters | 400, one message per text | 400, 7 errors "... Must Be At Most 20,000 Characters." | Pass |
| API-3.9 | Validation | Empty form | 400 with the five required messages | exactly the five | Pass |
| API-3.10 | Validation | Blank title, title of 501, blank mandatory texts | 400, nothing saved | 400 x 3; no row | Pass |
| API-3.11 | Validation | Date 1899-12-31, 2101-01-01, `2095-13-45`, `March 1st`, a date with a time | 400, nothing saved | 400 x 5 | Pass |
| API-3.12 | Validation | Update with no or zero id | 400 "Reading Id Is Required." | as expected | Pass |
| API-3.13 | Validation | A body that is not JSON | 400, no technical text collected as a leak | 400 (the text is the framework's, section 5) | Pass |
| API-4.1 | Calendar | Window 2096-03-01 to 2096-03-31 with readings on both end days, the middle, the day before, the day after, and a deleted one | the three readings, by date, ends included | `2096-03-01,2096-03-15,2096-03-31` | Pass |
| API-4.2 | Calendar | Fields of an event | only `liturgyId`, `liturgyDate`, `liturgyTitle` | exactly those three | Pass |
| API-4.3 | Calendar | One-day window; empty window | the day; `[]` with 200 | 1 event; `[]` | Pass |
| API-4.4 | Calendar | 62-day window (leap-year February to April) and 63 days | 200 with all five readings; 400 "The Calendar Window Can Cover At Most 62 Days." | 200 / 5; 400 | Pass |
| API-4.5 | Calendar | End before start, missing dates, year 1899, impossible month, words, years-long window | 400 each | 400 x 7 | Pass |
| API-6.1 | Grid | Page envelope | items (at most pageSize), totalCount (deleted excluded), pageNumber, pageSize, totalPages | total 22 = the database count; 5 pages | Pass |
| API-6.2 | Grid | Fields of a row | only the five grid fields | exactly those five | Pass |
| API-6.3 | Grid | Prefix search, case, non-prefix, narrower prefix, quote and SQL fragment | 5; 0; 3; 200 with no row; table intact | 5 / 0 / 3 / 0 | Pass |
| API-6.4 | Grid | Sort by date and title, both directions | right order, in SQL | as expected | Pass |
| API-6.5 | Grid | Unknown `sortBy`; `date;drop`; `1date` | fallback to date (200); 400; 400 | as expected | Pass |
| API-6.6 | Grid | Three readings with the same title across pages of size 1 | no repeat, no skip; id ascending, and the exact reverse when descending | `200040,200041,200042` / `200042,200041,200040` | Pass |
| API-6.7 | Grid | Page size 0, 101, page 0, page size 100, a page past the end, a 101-character search | 400, 400, 400, 200, 200 with no item and the same total, 400 | as expected | Pass |
| API-6.8 | Grid | Date range: both ends, from only, to only, inverted, outside 1900 to 2100 | inclusive 3 / 3 / 2; 400; 400 | as expected | Pass |
| API-6.9 | Grid | A 1,010-character first reading and a short gospel | the row text is 200 characters ending with the ellipsis; the short text whole; the by-id read has all 1,010 | as expected | Pass |
| API-6.10 | Grid | 26 rows on one page of 100 | no first reading or gospel over 200 characters | 0 over | Pass |
| API-7.1 | Answers | Every message of the run | Title Case, ends with a period | 13 distinct messages, all Title Case | Pass |
| API-7.2 | Answers | Password, hash or stack trace in any answer | none | none (the answers to deliberately malformed bodies are not collected, section 5) | Pass |
| DB-1.1 | Database | Scripts 040 and 041 | no dynamic SQL, no `SELECT *`, no cursor, no `WHILE`, no `NOLOCK`, no `FORMAT()` | none found | Pass |
| DB-1.2 | Database | 100,000 readings of about 3 KB of text each inserted in one transaction, every call timed, then rolled back | every call under 400 ms; rows gone | direct run: list by date page 1 47 ms, size 100 31 ms, desc deep page 63 ms, by title page 1 47 ms, by title desc deep page 62 ms, search prefix (date) 16 ms, search prefix (title) 31 ms, no hit 16 ms, date range 15 ms, 62-day window 0 ms, get by id 0 ms; row count back to the start | Pass |
| DB-1.3 | Database | After the rollback | nothing of the seed remains | count equals the count before; no date before 1900 | Pass |
| CLEAN | Hygiene | After the run | no temporary reading, account or right; the rights of role 36 as before | 0 / 0 / 0; `7/37` before and after | Pass |
| FE-1 | Frontend | `npm run check` in `Source/Frontend/parish-acutis` (typecheck, ESLint `--max-warnings 0`, vitest, build) | all four pass | passes; 13 test files, 44 tests (2026-11-12) | Pass |
| FE-2 | Frontend | The review greps of frontend standards section F on `src/modules/liturgy-calendar` (`className=`/`style=`, literal `maxLength`, conversions, `@modules/` in `src/app`, `httpClient` in pages, `Save Changes` / mocks, pages without `//#region`) | each prints nothing | nothing printed | Pass |
| FE-3 | Frontend | Shared files changed (`Fact.tsx`, `calendarDates.ts`, `calendarDates.test.ts`) compared across the six apps; `npm run check` in the other five | identical hashes; all pass | one distinct hash per file; `event-acutis`, `event`, `donor` 44 tests each, `diocese` 92, `parish` 77, all pass (the font packages of `diocese` and `parish` had to be installed first, see `LOG.md`) | Pass |
| FE-4 | Frontend | Request names of the service against the controller DTOs (`FromDate`, `ToDate`, `From`, `To`, `id`; `GetReadings`, `GetCalendar`, `GetReading`, `SaveReading`, `UpdateReading`, `DeleteReading`) | same names and HTTP verbs | match (read from `LiturgyReadingController.cs` and `LiturgyReadingDTO.cs`) | Pass |
| UI-1 | UI | Calendar view in the browser: month grid, event per reading, popup with Edit, Delete, Close; free day opens the add form | as in the API contract | not run (built, not clicked through; not run against the live API) | Not Run |
| UI-2 | UI | Grid view: server search, sort, date filters, paging, cut texts, row actions | as in the API contract | not run | Not Run |
| UI-3 | UI | Add and edit form: any date, title with digits, line breaks kept, 409 and 404 toasts, Read Only sees no Add, Edit or Delete | as in the API contract | not run | Not Run |

### Plan check (DB-1), read from `SET STATISTICS PROFILE ON` on 100,000 readings

The first design (the date order with `LiturgyId` as a second sort key) could not use `UX_LiturgyReading_LiturgyDate`, because that unique index has no `LiturgyId` in its key: the list by date scanned the whole `IX_LiturgyReading_ListTitle` index and sorted 100,000 rows (about 100 ms, 1,262 reads) and the 62-day window ended in a sort. The date is unique among the rows that are not deleted, so the date alone is a total order: the tie-breaker was dropped for the date order (script 041 header), after which the plans are:

- list by date, first page: `Top(20)` over an **ordered scan** of `UX_LiturgyReading_LiturgyDate`, 5 logical reads; deep page descending: ordered backward scan, `Top` with offset, 993 reads (80,000 rows skipped), 32 ms; no `Sort` operator.
- list by title: `Top(20)` over an **ordered scan** of `IX_LiturgyReading_ListTitle` (16 reads); deep page descending: ordered backward scan (776 reads, 25 ms); the prefix search is an **index seek** on `IX_LiturgyReading_ListTitle` (`LiturgyTitle >= N'Sun...'`, 4 reads with the title order, 17 to 27 reads with the date order and 1,077 matching rows); the date range is an **index seek** on the unique index (4 to 9 reads).
- the page rows are read by **clustered key seeks** (20 seeks, 60 reads) for the two cut texts; the long columns are touched for the page rows only.
- calendar window (62 days): **index seek** on the unique index (the three columns are in the index: no key lookup), 5 logical reads, no sort.
- the total count scans the narrow filtered index (about 1,261 reads, about 33 ms for 100,000 rows); with a search or a range it is a seek.
- duplicate check and update by id: clustered key seek; the duplicate check is a range seek on the unique index under `UPDLOCK, HOLDLOCK`.

## 4. Coverage check (skill section 11)

1. **Endpoints.** Legacy calls of the phase (`Doc/Migration/ParishAcutis/Inventory/C_liturgy_shared.md` section 3): `GetLiturgyCalendarDetails` (C1) -> `GetReadings` and `GetCalendar` (6.1, 6.5); `GetLiturgyCalendarDetailsForCalendarView` (C2, never dispatched) -> `GetCalendar` (6.5, saints dropped from it, see 7); `SaveLiturgyCalendarDetails` (C3, one call for add and update) -> `SaveReading` and `UpdateReading` (6.3); `DeleteLiturgyCalendarDetails` (C4) -> `DeleteReading` (6.4); `GetLiturgyCalendarDetailsById` (C5) -> `GetReading` (6.2); C6 template and C7 import -> phase 7 (6.6); C8 saint of the day -> deferred (6.7). Every one has a MAPPING row.
2. **Procedures.** `ManageLiturgyCalendarDetails` (ActionIds 1 to 4) and `ManageLiturgyCalendarDetailsForCalendarView` -> `ParishAcutis.usp_LiturgyReading_Manage` (ActionIds 1 to 6). The import and saint procedures belong to phase 7.
3. **Pages and routes.** `/liturgy-calendar`, `/add-liturgy-calendar[/:liturgyId]`: built 2026-11-12 in `modules/liturgy-calendar/routes/index.tsx` as `/liturgy-calendar`, `/add-liturgy-calendar` and `/edit-liturgy-calendar` (the id in `location.state`, rule F-22), registered in `app/routes/index.tsx`; `/import-reading` is phase 7. Frontend fields: the nine fields, required flags and limits (title 500, texts 20,000) are in `LiturgyReading.validator.ts` with the API's texts; the date control has `min` 1900-01-01 and `max` 2100-12-31, no future-date refusal. `/import-reading` is phase 7.
4. **Fields and validations.** Legacy fields: Start Date (required, no future date: now any date 1900 to 2100, finding F-6), Title (required, letters only, 50: now free text, 500, F-7), First Reading, Alleluia, Gospel (required, 500: now 20,000), Psalms, Second Reading, Day Of Special, Notes (optional, 500: now 20,000). Differences: none left unrecorded; the legacy date label "Start Date" becomes "Date" (a reading has one date); the legacy text limits were page limits only (the columns were `varchar(max)`).
5. **Grids and filters.** Legacy grid columns Date, Title, First Reading, Gospel, with client-side search and sort: now server-side search (title prefix), sort (date, title), paging and an optional date range; the legacy export button is not carried (a later decision). Row actions Edit and Delete (stubs in the legacy) are now real.
6. **Messages.** "Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", "No Record Found." (standard); the duplicate "A Reading Already Exists For This Date." replaces "Asset name already Exist" (F-10); every validation message is a `ParishAcutisMessages` constant in Title Case.
7. **Permissions.** The legacy had no right check (S-1, S-13); now `[Authorize]` plus the Liturgy Calendar feature (9): no right 403, Read Only reads only, tested at unit level (`LiturgyReadingAccessTests`) and end to end (API-5.x).
8. **Side effects.** None in the legacy for the readings (no mail, no file, no trigger); the saint union of the calendar view is deferred (D-C3).
9. **Quality.** Build 0 / 0, 108 new tests, no private method, XML comments on every member without `inheritdoc` (checked by search), constants in `StoredProcedure`, `Params`, `LiturgyReadingLimits` and `ParishAcutisMessages`, no SQL in a repository, `DefaultNumber` for the ActionIds, typed `date` parameters, `dotnet format --verify-no-changes` reports nothing in the files of this change.
10. **Docs.** `PHASE.md`, `LOG.md`, this file, `API-CONTRACT.md`, `PHASES.md`, `MAPPING.md`, the script README, the ParishAcutis and Platform architecture notes (backend and database) and `Doc/` updated in the same change.

## 5. Defects found

| # | Where | Defect | Action |
|---|---|---|---|
| 1 | Procedure `usp_LiturgyReading_Manage`, found by e2e API-3.6 | An optional text of only spaces and a new line was kept as text (`RTRIM` does not remove CR or LF) | Fixed in the same phase: the emptiness test trims space, tab, line feed and carriage return (script 041 re-applied twice); the case passes |
| 2 | Plan check | The default sort by date sorted 100,000 rows because the tie-breaker `LiturgyId` is not in the key of the unique date index | Fixed: the date is unique, so it is the total order (header of 041 says why); plans in section 3 |
| 3 | Test script, found on the first runs | `+` on two hashtables with a common key, a seed date built from a `varchar` (datetime range) and a stale expected total | Fixed in the script (`With`, `CAST(... AS date)`, the strict `Msg` check of DB-1.2, the total read again) |
| 4 | **Shared code, not changed (outside this phase):** `CatholicConnect.Core` `FluentValidationExtension` (`InvalidModelStateResponseFactory`) | A body that does not parse (a date that is not `yyyy-MM-dd`, or text that is not JSON) is refused with 400 before the validator runs, and `errors[].message` carries the framework's English text with a .NET type name, for example `The JSON value could not be converted to System.Nullable`1[System.DateOnly]. Path: $.liturgyDate ...` | Reported to the coordinator. A fix would map every `ModelError` that has an exception to a catalog message in Core (with tests in `CatholicConnect.Core.Tests` and the notes of every service). The date picker never sends such a value; the e2e script does not collect those two answers for its leak check (API-7.2) |
| 5 | **Outside this phase, not changed:** `dotnet format --verify-no-changes` | Pre-existing findings in files this phase did not touch: IDE0001 in `ParishAcutis.Infrastructure/Repositories/Diocese/DioceseRepository.cs`, IDE0002 and xUnit2032 in `CatholicConnect.Core.Tests`, ENDOFLINE in `EDCommon.Application.Tests` (LF files) | Reported |
| 6 | **Test script (found by the review pass of 2026-11-12):** `e2e-phase6.ps1` | The script created its temporary accounts in `dbo.UserDetails` with `PasswordHash`, `HasAcutisPortalAccess` and roles 36 to 40. Since the owner decisions of 2026-11-10 / 11 (script 050: `PasswordEncrypted`, no hash; script 051: Acutis users and roles in `ParishAcutis.UserDetails` / `ParishAcutis.Role`, roles 1 to 5) no sign-in could succeed: the first run failed 29 of 30 cases with 401 at SETUP | Fixed: accounts are inserted into `ParishAcutis.UserDetails` with `dbo.usp_Password_Encrypt`, roles 1 (admin), 3 (Read/Write), 4 (Read Only), 5 (no right), rights snapshots of roles 2 to 5, no `dbo.UserRole` cleanup; the unused `NewHash` was removed; re-run 54 / 54. The e2e scripts of phases 0 to 5 have the same stale model (see `PHASES.md` open items) |

## 6. Result

Backend and database: **Tested** (54 / 54 end-to-end cases direct and through the gateway, 108 new unit tests, build 0 / 0, plan checked on 100,000 rows). The frontend is **built** (2026-11-12; FE-1 to FE-4 pass: `npm run check` in all six apps, review greps clean). The phase is **not closed**: a run of the pages against the live API and the owner's browser click-through (UI-1 to UI-3, `Not Run`) are open, and the owner's confirmation of the defaults of decisions D-C1, D-C2 and D-C8 (one reading per date, the mandatory Alleluia) is open.
