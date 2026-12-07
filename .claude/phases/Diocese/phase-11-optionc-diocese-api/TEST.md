# Phase 11 - test plan and results

Steps D11-A (guarded forwarder), D11-B (menu of 2026-11-19), D11-C to D11-E, D11-G (school system pages), D11-D parish half (`ParishNotificationController`, scripts 146 and 147), D11-H (all-ministries page, script 143) and owner decision O15 (the diocese link on `dbo.Diocese`, script 152; corrected 2026-11-20 by script 154: set only by SQL). D11-F is deferred (O11). Nothing here is Verified: only the owner does that.

## Environment

| Item | Value |
|---|---|
| Database | shared development `optionccom_parish` (connection from the Diocese API user-secrets) |
| API | Diocese API built Debug, started by the e2e script on http://localhost:5083 with `LegacyDioceseApi:BaseUrl` and `SigningKey` from the environment (random key); since O15 diocese A is linked in the database (`dbo.Diocese.LegacyDioceseId` 77, `LegacyUserId` 900, case DB-4), diocese B is not; not through the gateway |
| Legacy API | `Source/Tests/E2E/Diocese/phase-11-optionc-diocese-api/fake-legacy-api.js` on 127.0.0.1:5399: checks the token as the legacy API does (HMAC SHA-256 over the ASCII key bytes, expiry), records each request, answers a ResultArgs envelope (a PDF for `FileLibrary/PreviewFile`) and sets a cookie |
| Real legacy API | **Not run**: no legacy test diocese, user or signing key yet (owner) |
| Legacy diocese-scope fixes | the running legacy OptionC Diocese API built from the uncommitted working tree `D:\Project\OptionC_React_SRC`, against the `optionccom` development copy with the procedure scripts `BackEnd/Database/DioceseScopeFix/001` to `007` applied (the runtime check of the agent that wrote the fixes) |

## Commands and results (2026-11-19)

| Command | Result |
|---|---|
| `sqlcmd -C -I -b -i 142_Diocese_ModuleFeature_SchoolMenu.sql` twice | exit 0, exit 0; ModuleFeature 57, ModuleRight 94, DioceseDefaultRight 362 (re-applied twice after its guard was removed, exit 0) |
| `sqlcmd -C -I -b -i 143_Diocese_Ministry_ListAll.sql` twice | exit 0, exit 0; plan at 100,000 rolled-back bodies: page 1 by name 3 reads + count 643, page 2,000 352 reads, one kind by date 1,016 reads |
| `sqlcmd -C -I -b -i 144_Diocese_ModuleFeature_ScholarshipsDeferred.sql` twice | exit 0, exit 0; feature 56 inactive |
| `sqlcmd -C -I -b -i 146_Diocese_ParishNotification.sql` twice | exit 0, exit 0 |
| `Source/Tests/Database/Diocese/phase-11-optionc-diocese-api/db-test-146-parish-notification.sql` | **25 / 25** and the 3 THROW cases, rolled back (counts back to the start) |
| `db-plan-146-parish-notification.sql` (100,000 notifications in one diocese, rolled back) | list 31 to 78 ms, no scan of the main table and no sort (after `IX_ParishNotification_DioceseId_Title` was added on the first plan check); get 0 ms; cancel 0 to 16 ms (an index seek); send to every parish (173 recipients) 15 to 32 ms; reads in the header of script 146 |
| `sqlcmd -C -I -b -i 147_Diocese_ParishNotification_VicariateIndex.sql` twice | exit 0, exit 0 |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` | 16 projects, 15,544 passed, 0 failed (new: 44 Diocese API, 37 Diocese Application, 2 Core, 8 Unified; steps D11-A and D11-B) |
| `dotnet build` and the Diocese test projects after steps D11-C to D11-H and the review fixes | 0 warnings, 0 errors; Diocese API **1,830**, Diocese Application **1,160**, Unified 761 pass |
| `npm run check` in `Source/Frontend/diocese` | passes |
| `Source/Tests/Database/Diocese/phase-11-optionc-diocese-api/db-test-152-legacy-link.sql` (O15; fictional dioceses and legacy ids, guarded cleanup) | **18 / 18**: actions 1, 2, 3, 4 of `ParishAcutis.usp_Diocese_Manage` with the link and result -9, `Diocese.usp_LegacyLink_Get` (linked, unknown, closed, deleted), `CK_Diocese_LegacyLink` (547 x3), `UX_Diocese_LegacyDioceseId` (2601), `Diocese.usp_Diocese_UpdateProfile` names no legacy column, a deleted diocese frees its legacy diocese |
| `sqlcmd -C -I -b -i 154_ParishAcutis_Diocese_Manage_NoLegacyLink.sql` twice (O15 correction, 2026-11-20) | exit 0, exit 0 |
| `Source/Tests/Database/Diocese/phase-11-optionc-diocese-api/db-test-154-no-legacy-link.sql` (O15 correction; replaces db-test-152, which no longer runs) | **20 / 20**: `usp_Diocese_Manage` has no link parameter, no legacy column and no -9; insert stores NULL/NULL; the link set by SQL survives an Acutis update (ActionId 2: form columns saved, `LegacyDioceseId` / `LegacyUserId` kept, also through a logo save and its removal) and `usp_LegacyLink_Get` still finds it; -1 unchanged; get by id returns the 23 columns without the link; `usp_LegacyLink_Get` unknown / not linked / closed / deleted; CK (547 x2), UX (2601); `usp_Diocese_UpdateProfile` names no legacy column; SQL unlink; a deleted diocese frees its legacy diocese; cleanup 0 / 0 |
| `dotnet build CatholicConnect.slnx --no-incremental` and `dotnet test` of the touched projects after the O15 correction (2026-11-20) | 0 warnings, 0 errors; Diocese API **1,830**, Diocese Application **1,167**, ParishAcutis API **826** (-10), ParishAcutis Application **439** (-3), Unified **795** pass |
| `npm run check` in `parish-acutis` after the "School System Link" section was removed (2026-11-20) | passes (typecheck, ESLint zero warnings, build) |
| `dotnet test` of the touched projects after O15 (2026-11-19) | Diocese API **1,830**, Diocese Application **1,167**, ParishAcutis API **836**, ParishAcutis Application **442**, Unified **761** pass |
| `npm run check` in `parish-acutis`, `parish`, `event`, `donor` (shared converters of 2026-11-19) | passes |
| `e2e-phase11-legacy.ps1 -UseUserSecrets` | **90 / 91** after the O15 correction (2026-11-20, script 154; the link set by SQL, nothing calls the ParishAcutis API; DB-1 the same open case, cleanup counts equal); **90 / 91** after O15 (new DB-4, LINK-1 to LINK-3 pass; DB-1 fails, see the case); before it **87 / 87** with all the page cases (cleanup counts equal); before them 49 / 49 with MIN and SG, 39 / 39 with the Catholic Schools cases (2026-11-19, D11-C part 1); before them 32 / 32 (earlier runs 25 / 27, 28 / 28 before the security fixes, 31 / 32 and one deadlock on the shared server; see LOG) |
| O16 (2026-11-20): `sqlcmd -C -I -b -i 155_dbo_LegacySync.sql` twice | exit 0, exit 0 | Pass |
| O16: `Source/Tests/Database/Diocese/phase-11-optionc-diocese-api/db-test-155-legacy-sync.sql` (one rolled-back transaction, fictional rows) | **21 / 21** (objects; GetDiocese values, mobile fallback, no password column; SetDioceseLink stores, never overwrites, -1 for a used legacy diocese, 0 unknown; pending parishes without missions, @MaxRows, oldest first; GetParish landline first; SetParishLink negative id, never overwrites, -1, CK refuses 0; a deleted parish frees its legacy id and is not linked again; deleted rows still return their links) | Pass |
| O16: `dotnet build CatholicConnect.slnx --no-incremental`; `dotnet test` Core / Unified / ParishAcutis Application, API / Diocese Application, API | 0 warnings, 0 errors; **256 / 799 / 474 / 826 / 1,188 / 1,830** all pass (new: 18 client + 4 setting + 35 ParishAcutis + 21 Diocese) | Pass |
| O16: `e2e-phase11-sync.ps1 -UseUserSecrets` (ParishAcutis API 5081 and Diocese API 5083 against `fake-legacy-api.js`) | **17 / 17**: SET-1; SYNC-1 Acutis SaveDiocese 201 + one CreateDiocese + link stored; SYNC-2 sync token (claim true, UserId 0, no DioceseID / SiteLoginID); SYNC-3 body (name, admin e-mail and names, state code, typed password length, no dioceseId); SYNC-4 no password in our answer; SYNC-5 / SYNC-6 Acutis parish create (negative id stored) and delete (both legacy ids, the link kept on the deleted row); SYNC-7 / SYNC-8 Diocese API parish create and delete; DOWN-1 legacy down: 201 "Saved Successfully.", link empty; DOWN-2 parish of the unlinked diocese saved, not copied; RETRY-1 the next update links with a random 16-character password; RETRY-2 the waiting parish copied; RETRY-3 a linked diocese makes no call; SYNC-9 Acutis DeleteDiocese + one DeleteDiocese; SEC-1 no password in the fake log; CLEAN-1 counts as at the start | Pass |
| O16: `e2e-phase11-legacy.ps1 -UseUserSecrets` again (the fake changed) | 90 / 91 (DB-1 as before) | Pass (DB-1 open, unrelated) |
| O16 legacy: `DioceseScopeFix/008`, `009` twice, rollback twice, again twice on the `optionccom` development copy; `test-008-catholicconnect-sync.ps1` | exit 0 each; **28 / 28** (cases in the legacy README) | Pass |
| O16: `1.GoLiveScript/003_dbo_LegacyLinkMatch.sql` with `Apply = 0` on the development database | dioceses 186 matched / 1 ambiguous ("Diocese of Hamilton": legacy 181 and 195 share the name) / 1 unmatched ("Diocese of Hamilton (Legacy 195)"); legacy dioceses matched by none: 181, 195; parishes 17,976 matched / 399 ambiguous (duplicate names inside a diocese) / 0 unmatched; nothing written | Pass |
| O17: `156_dbo_LegacyXref.sql` twice on `optionccom_parish`; `db-test-156-legacy-xref.sql` (`Source/Tests/Database/Diocese/phase-11-optionc-diocese-api`) | exit 0, exit 0; **38 / 38** (tables, indexes, cascading keys, old columns gone; every LinkResult of SetDioceseLink / SetParishLink / SetUserLink incl. -1 and 0 with the caller's transaction kept; GetUser without password; LegacyLink_Get: no login / sync due / login in use / changed account / closed diocese; GetRemovedUsers for a deactivated and a moved account; SetUserDisabled; cascade on delete); 0 rows left | Pass |
| O17: `dotnet build CatholicConnect.slnx --no-incremental`; `dotnet test` | 0 warnings, 0 errors; all pass: Core **266**, Unified 799, ParishAcutis Application **476** / API 826, Diocese Application **1,215** / API 1,830, Parish Application **2,265** / API 4,524 (new: 8 client, 24 Diocese sync and forwarder, 3 ParishAcutis, 6 + 2 Parish, 4 Diocese Profile hook) | Pass |
| O17: `e2e-phase11-sync.ps1 -UseUserSecrets` | **20 / 20** (new UPD-1, UPD-2, UPD-3; RETRY-3 changed) | Pass |
| O17: `e2e-phase11-legacy.ps1 -UseUserSecrets` | **93 / 94** (DB-1 as before; new LINK-1B, LINK-2, LINK-2B, LINK-2C) | Pass (DB-1 open, unrelated) |
| O17 legacy: `DioceseScopeFix/010` twice on the `optionccom` development copy; `test-010-catholicconnect-sync.ps1`; test-008 again | exit 0 each; **37 / 37**; 28 / 28 | Pass |
| O17: `1.GoLiveScript/006_dbo_LegacyXrefMatch.sql` with `Apply = 0` on the development database | dioceses 186 / 1 / 1, parishes 17,976 matched / 399 ambiguous, accounts 9 matched / 2,358 unmatched (user name only, active and unlocked accounts, after the security review); nothing written | Pass |
| O17 manual: a diocese account opens a school page against the real legacy API and the legacy audit shows that person; a renamed parish shows the new name in the legacy portal | Not Run (needs the real legacy API with the development key and 010 deployed) | Not Run |
| O18: `157_dbo_LegacySyncQueue.sql` twice; `db-test-157-legacy-sync-queue.sql`; `db-test-156` updated to the 157 versions | exit 0, exit 0; **17 / 17** (objects, CK, Add and re-Add with version, Claim and lock, Complete with an old and the claimed version, Fail with delay, a re-queued row only freed, give-up and replacement, AddPendingParishes, GetRemovedUsers of a closed diocese, claim of 20 among 100,000 rows 510 ms); **38 / 38**; 0 rows left | Pass |
| O18: `dotnet build --no-incremental`; `dotnet test` | 0 warnings, 0 errors; all pass: Core 268, Unified 804, DPCommon **159**, ParishAcutis 463 / 826, Diocese 1,188 / **1,831**, Parish 2,259 / 4,524 | Pass |
| O18: `e2e-phase11-sync.ps1 -UseUserSecrets` | **22 / 22** (new KEY-1: every sync call signed with the sync-only key; QUEUE-1: no queue row left) | Pass |
| O18: `e2e-phase11-legacy.ps1 -UseUserSecrets` | **93 / 94** (DB-1 as before; LINK-2C through the sweep) | Pass (DB-1 open, unrelated) |
| O18 legacy: test-011 (sync key), test-008, test-010 | **15 / 15**, 28 / 28, 37 / 37 | Pass |
| O16 manual: an Acutis administrator creates a diocese in the browser against the real legacy API, signs in to the legacy Diocese portal with the same e-mail and password, sees every school | Not Run (needs the real legacy API with the development key in both APIs' user-secrets) | Not Run |
| Legacy diocese-scope fixes (`D:\Project\OptionC_React_SRC\BackEnd\Database\DioceseScopeFix` 001 to 007, 17 rollback files) on the `optionccom` development copy | fixes applied twice, rollbacks applied twice (definitions equal to the originals), fixes applied twice again; legacy build 0 errors, no new warning; **runtime check 95 / 95** against the running legacy API (an id of another diocese answers 404 and changes nothing; ad hoc save and delete only by the creator; the SecureMessage sender from the token). Done on the development copy only: the legacy team merges and deploys it |

## Unit tests (Required)

| Area | File | Cases | Status |
|---|---|---|---|
| Guard: success, any account of a linked diocese gets the link (O15), case-insensitive names, write right per verb (4 features), no user, 8 refused endpoints, wrong method, refused right passed through, not configured, not linked, a link without both ids, the link read throws, exception, null arguments | `Application.Tests/Services/LegacyDiocese/LegacyDioceseServiceTests.cs` | 33 (counted from the file after O15) | Pass |
| Allow-list: 90 endpoints in 12 controllers since 2026-12-04 (91 in 13 before the Support page was removed; 119 in 14 for D11-A and D11-B), nothing the new portal owns or the owner dropped (11), no Religious Ed or saint, the 11 features used (no 56, no 57), 67 reads and 23 changes | `Application.Tests/Constants/LegacyDioceseEndpointsTests.cs` | 15 | Pass |
| Settings: section name, defaults, trimmed address and key, token life held to 1..60, binding reads the four settings and ignores an old `Dioceses` map (O15) | `Unified.Tests/LegacyDioceseApiSettingTests.cs` | 10 (counted from the file after O15) | Pass |
| BaseController maps 503 to 503 (shared) | `Core.Tests/BaseControllerTests.cs` | 2 | Pass |
| Controller: token required, verb and absolute route per action, route values and method passed, guard answer handed to the forwarder | `API.Tests/Controllers/LegacyDiocese/LegacyDioceseControllerTests.cs` | 9 | Pass |
| Validator: valid, required, 5 unsafe names, length | `API.Tests/Validators/LegacyDiocese/LegacyForwardDTOValidatorTests.cs` | 8 | Pass |
| Token: valid with the legacy key and claims (`OrgId` = the legacy diocese id since O15), no sub, refused with another key, expiry, no key throws | `API.Tests/Security/LegacyDioceseTokenGeneratorTests.cs` | 4 | Pass |
| Forwarder: 5 refusals answered without a call, success without target, allowed call sent to BaseUrl, legacy down 503 | `API.Tests/Legacy/LegacyDioceseForwarderTests.cs` | 8 | Pass |
| Transformer: legacy route with the linked scope, another diocese in the query (3 shapes) replaced, only allowed request headers with the legacy token, JSON body scope replaced (since the security review a theory over application/json, text/json and application/*+json, +2), JSON body without scope unchanged, legacy 401 / 403 / 500 / 502 replaced by the catalog 503, only allowed answer headers (ours kept) with nosniff, a file gets a sandbox | `API.Tests/Legacy/LegacyDioceseTransformerTests.cs` | 13 | Pass |
| Form value binding removed, attribute on the controller | `API.Tests/Legacy/NoFormValueBindingAttributeTests.cs` | 2 | Pass |
| Swagger text of every action (existing test) | `DioceseControllerSwaggerDocsTests` | 1 | Pass |
| **Removed 2026-11-20 (O15 correction)** ParishAcutis Acutis Diocese form (O15): the link both ids or none, each 1 to int max, the messages of a half pair and of an id below 1; result -9 -> 409 "Another Diocese Is Already Linked To This Legacy Diocese Id." on add and update, 500 on delete | `ParishAcutis.API.Tests/Validators/Diocese/DioceseValidatorTests.cs`, `ParishAcutis.Application.Tests/Services/Diocese/DioceseServiceTests.cs` | 10 API, 3 Application | Pass |
| All-ministries page (D11-H): controller (token, verb, right 50, status to HTTP), query validator (paging, sort, kind 1 to 4 or none), service (every outcome) | `API.Tests/Controllers/MinistryOverview/MinistryOverviewControllerTests.cs`, `API.Tests/Validators/Ministry/MinistryOverviewValidatorTests.cs`, `Application.Tests/Services/Ministry/MinistryOverviewServiceTests.cs` | 12 API, 4 Application | Pass |
| Parish notifications (D11-D): controller (5 actions, verbs, `[FeatureAccess]` 51, status to HTTP), the three validators (title, content, recipients, scope, vicariate, 1 to 500 parishes, cancel id, list query; Title Case texts), access (feature 51 read and write by verb), service (every procedure code and its status and message) | `API.Tests/Controllers/ParishNotification/ParishNotificationControllerTests.cs`, `API.Tests/Validators/ParishNotification/ParishNotificationValidatorTests.cs`, `API.Tests/Security/ParishNotificationAccessTests.cs`, `Application.Tests/Services/ParishNotification/ParishNotificationServiceTests.cs` (fakes `ParishNotificationFakes.cs` in both projects) | about 50 API, 24 Application | Pass |

## End-to-end cases (Required; `e2e-phase11-legacy.ps1`, 2026-11-19)

| Id | Case | Expected | Actual | Status |
|---|---|---|---|---|
| DB-1 | Menu tree after 142 | the 57 rows of the plan | 57 rows, same tree until the run of 2026-11-19 after O15; then row 12 "Institutes" has `IsActive` = 0 on the shared database, set outside this branch's scripts (another team's change) | Fail (open, not a defect of this phase) |
| DB-2 | New-diocese template | 12 school rows for role 1; 50 = 19 for every role | 12/10/10 | Pass |
| DB-3 | A diocese created after 142 | first administrator Read/Write on 13 new rows | 13 | Pass |
| DB-4 | Script 152 (O15): diocese A linked in `dbo.Diocese` | A 77/900, B not linked (0/0) | same | Pass |
| SET-1 | Fictional dioceses and accounts sign in | 3 tokens | 3 | Pass |
| MENU-1 | Session menu of the administrator | 14 new rows, no hidden 34 | all, no 34 | Pass |
| SEC-1 | Anonymous | 401 | 401 | Pass |
| SEC-2 | `Auth/Login` | 404 "This School System Function Is Not Available." | same | Pass |
| SEC-3 | `Parish/GetParishList` (new portal owns it) | 404 | 404 | Pass |
| SEC-4 | `ReligiousEdSchool/GetList` (O8) | 404 | 404 | Pass |
| SEC-5 | GET on a DELETE endpoint | 404 | 404 | Pass |
| SEC-6 | Name with a dash | 400 | 400 | Pass |
| SEC-7 | Staff, no right on 47 | 403 | 403 | Pass |
| SEC-8 | Staff, Read Only on 53, save | 403 | 403 | Pass |
| SEC-9 | Administrator of an unlinked diocese | 409 "This Diocese Is Not Linked To The School System." | same | Pass |
| SEC-10 | BaseController route `api/v1/LegacyDiocese/ForwardLegacyGet` | 404 | 404 | Pass |
| SEC-11 | Refused calls reach the legacy API | 0 requests | 0 | Pass |
| FWD-1 | Allowed read | legacy envelope unchanged | 200 Success | Pass |
| FWD-2 | Route, query, method at the legacy API | `GET /api/v1/CatholicSchool/GetList?type=school&page=2` | same | Pass |
| FWD-3 | Legacy token | valid; DioceseID 77, UserId 900, SiteLoginID 900, OrgId 77 (the legacy diocese, O15; was a separate `LegacyOrgId` 5 before); no sub | same | Pass |
| FWD-4 | Cookie, Origin, Referer out; legacy cookie back | none | none | Pass |
| SCOPE-1 | `dioceseId=999&DIOCESEID=5&siteLoginId=1&SiteLoginID=2` in the query | the legacy API sees only `dioceseId=77&siteLoginId=900` | same | Pass |
| SCOPE-2 | `X-Forwarded-For`, `X-Custom` sent | not at the legacy API | not there | Pass |
| SCOPE-3 | JSON body with `dioceseId` 999, `SiteLoginId` 1 | legacy body `{notificationId 4, dioceseId 77, siteLoginId 900}` | same | Pass |
| FWD-5 | JSON save | same method and body (scope added to the query) | same | Pass |
| FWD-6 | Multipart upload, 70,298 bytes | byte for byte, same content type | same SHA-256 | Pass |
| FWD-7 | File download | application/pdf, the bytes, nosniff, sandbox | same | Pass |
| DOWN-2 | Legacy 500 with exception text | 503 catalog message, no exception text, no X-Powered-By | same | Pass |
| FWD-8 | Staff Read Only reads 53 | 200 | 200 | Pass |
| FWD-9 | No right on 1: legacy counts and the Dashboard | 403 / 403 | 403 / 403 | Pass |
| FWD-10 | Read Only on 1: legacy counts | 200 | 200 | Pass |
| CS-1 to CS-6 | The six endpoints of the Catholic Schools pages (GetList, GetDetails, GetEnrollmentChartData, GetSchools, GetContacts, Search) | 200, the legacy API gets the call with `dioceseId=77&siteLoginId=900` | same | Pass |
| CS-7 | Staff without rights on 48 and 49 calls GetContacts and Search | 403 / 403, no legacy request | same | Pass |
| MIN-1 | The administrator reads the Ministries page (every kind) | 200, a page | same | Pass |
| MIN-2 | A kind that is not one of the four | 400 "Kind Must Be Association, Council, Commission Or Community." | same | Pass |
| MIN-3 | Staff without a right on Ministries (50) | 403 | 403 | Pass |
| SG-1 to SG-5 | `UsDioceseDirectory/GetDirectory`, `SchoolGroup/GetSchoolGroupListPage`, `GetSchoolGroupDetailsPage`, `DeleteSchoolGroup`, `Dashboard/GetDetails` | the legacy API gets the call with its method and `dioceseId=77&siteLoginId=900` | same | Pass |
| SG-6 | A school group save | POST reaches the legacy API with its name, 2 schools and 1 member unchanged | same | Pass |
| SG-7 | Staff with Read Only on School Group List (53) deletes a group | 403, 0 legacy requests | same | Pass |
| NT-1, NT-2 | `Notifications/GetList` (GET), `SaveNotification` (POST) | the legacy call with its method and the linked diocese in the query and, for a JSON body, in the body | same | Pass |
| DR-1 to DR-4 | `DataRequest/GetRequestList`, and the re-added `GetSubmissionList`, `DownloadSubmissionFile`, `SaveSubmissionDisposition` | as NT | same | Pass |
| FL-1 to FL-3 | `FileLibrary/GetFileList`, and the re-added `SaveFile` (POST), `DeleteFile` (DELETE) | as NT | same | Pass |
| TR-1 to TR-5 | `Training/GetEventList`, and the re-added `Training/SaveEvent`, `RegisterUsers`, `UpdateEventRegistrationSchool`, `CertificationPeriods/UpdateCertificationPeriodsList` | as NT | same | Pass |
| SUP-1 | The re-added `SecureMessage/SendMessage` | as NT | same | Pass (case removed from the script on 2026-12-04 with the Support page) |
| RP-1 to RP-15 | `Reports/GetReportListPage`, `GetSchoolFilterAjaxPage`, `GetStaffListPage` and the re-added report data, ad hoc results, School Days approval, ad hoc save and delete endpoints | as NT | same | Pass |
| EXC-1 | The endpoints left out: NYS, Terra Nova, Healthy High Five (O14), `DataRequest/GetCategoryListByID`, Scholarship (O11) | 404 x5, 0 legacy requests | same | Pass |
| EXC-2 | Staff without a right on Notification, Data Request, File Library, Training and School Reports (51, 52, 54, 55, 58; Support 57 dropped on 2026-12-04) | 403 x5, 0 legacy requests | same (run with Support, 403 x6) | Pass; not run since the change |
| PN-1 | The administrator reads the parish notifications of the diocese | 200, a page | same | Pass |
| PN-2 | The form options (vicariates and parishes of the diocese) | 200 | 200 | Pass |
| PN-3 | A notification without a title | 400 (validator) | 400 | Pass |
| PN-4 | A parish that is not the diocese's | 422, nothing written | 422 | Pass |
| PN-5 | Cancel a notification that is not the diocese's | 404 | 404 | Pass |
| PN-6 | Staff without a right on Notification (51) | 403 | 403 | Pass |
| LINK-1 | The diocese administrator's own Diocese Profile save (`PUT Diocese/UpdateDiocese`) with `legacyDioceseId` and `legacyUserId` in the body | 200, the address saved, the link still 77/900 | same | Pass |
| LINK-2 | A new account (role 1) added to diocese A while the API runs calls a school page | 200; DioceseID 77, UserId 900, OrgId 77; `?dioceseId=77&siteLoginId=900`; no settings change | same | Pass |
| LINK-3 | Diocese A temporarily closed, then reopened | 409 "This Diocese Is Not Linked To The School System." with no legacy call, then 200 (1 legacy request) | same | Pass |
| DOWN-1 | Legacy API stopped | 503 "The School System Is Not Available. Please Try Again Later." | same | Pass |
| CLN-1 | Cleanup | counts as at the start | equal | Pass |

NT, DR, FL, TR, SUP and RP are 30 page calls in all, the 24 endpoints re-added after the legacy fixes among them; each checks the method and the linked diocese in the query and, for a JSON body, in the body. Last run 2026-11-20 after the O15 correction (script 154): **90 / 91** (DB-1 open, see the case), cleanup counts equal; 2026-11-19 after O15 90 / 91; before O15 87 / 87.

## Frontend (D11-C to D11-H, 2026-11-19)

| Check | Result |
|---|---|
| `npm run check` in `diocese` | Pass |
| `npm run check` in the five other apps (shared `valueConvert.ts` changed) | Pass (event-acutis, event and donor after `npm ci`) |
| Review greps of the frontend standard over `modules/catholic-schools` | nothing printed |
| The four pages in the browser against the real legacy API | Not Run (no legacy test diocese or key; owner) |
| `npm run check` in `diocese` after D11-C part 2 to D11-H and the review fixes | Pass (only the existing chunk-size note) |
| `npm run check` in `parish-acutis`, `parish`, `event`, `donor` (shared converters `fromUsDate`, `toUsDate`, `isIsoDateTime`, `spacedToIsoDateTime`, `isoYear`, `splitList`, `valueToText`, `escapeXml`, `base64ToBytes`) | Pass |
| `/ministries`, `/diocese-directory`, the dashboard Schools card, School Groups, Notification (both tabs and the parish form), Data Request, File Library, Training, Support, School Reports in the browser | Not Run (no browser test; owner click-through) |

## Not run

| Case | Why | Status |
|---|---|---|
| The same cases through the gateway (`/diocese/api/v1/Legacy/...`) | the gateway was not running; the gateway route `/diocese` is unchanged | Not Run |
| A call to the real legacy API | no legacy test diocese, user and key (owner) | Not Run |
| Browser cases of every page of steps D11-C to D11-H | no browser run; the owner's click-through | Not Run |
| Owner click-through of the new menu | owner | Not Run |
