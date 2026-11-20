# Phase 11 - OptionC Diocese API in the Diocese portal

Second legacy source of the Diocese service: the OptionC Diocese API (`D:\Project\OptionC_React_SRC\BackEnd\OptionCMicroservice\OptionC.Diocese`), the .NET 10 / React rewrite of the OptionCSIS Diocese Portal over the database `optionccom`. Owner instruction 2026-11-19: bring its functionality into the new portal, the frontend calling the legacy endpoints for create, read, update and delete (no copy of legacy data, no synonyms), in the menus the owner listed. Documents: `Doc/Migration/OptionCDioceseApi/` (01 the inventory, 03 the plan with decisions O1 to O15; 02 is an on-hold draft of the earlier sync idea).

State: **In Progress**. D11-A, D11-B and D11-H Tested 2026-11-19; D11-C, D11-D, D11-E and D11-G Migrated 2026-11-19 (pages built; their forwarded calls e2e-tested against the fake legacy API, not against the real one, not clicked through; the parish notification API of D11-D Tested); D11-F Deferred by the owner (O11). Nothing is Verified (only the owner moves an item there). The Parish half of the owner's instruction (Parish menu, Parish 360 View, Mass Requests, parishioner rights) is Parish phase 14.

## 1. Scope (items)

| Item | Legacy | New | State |
|---|---|---|---|
| A1 Endpoint and feature inventory | 155 endpoints in 26 controllers | `01-legacy-endpoints-and-features.md` | Analyzed |
| A2 Implementation plan and owner decisions O1 to O15 | | `03-implementation-plan.md` | Analyzed |
| D11-A Guarded forwarder | all 91 allowed endpoints (13 legacy controllers, 67 reads, 24 changes; 119 in 14 when first built, narrowed by O11, O14 and the scope findings, 24 re-added after the legacy fixes of O13) | `LegacyDioceseController` (4 actions, `~/api/v1/Legacy/{legacyController}/{legacyAction}`), `LegacyDioceseService` (allow-list, right, link), `LegacyDioceseForwarder` (YARP), `LegacyDioceseTokenGenerator` (O9), setting `LegacyDioceseApi` (BaseUrl, TimeoutSeconds, TokenMinutes, SigningKey) | Tested |
| O15 Diocese link in the database | | script 152 (`dbo.Diocese.LegacyDioceseId` / `LegacyUserId`, `CK_Diocese_LegacyLink`, `UX_Diocese_LegacyDioceseId`, `ParishAcutis.usp_Diocese_Manage` version 4, `Diocese.usp_LegacyLink_Get`), `LegacyDioceseRepository`, Acutis Diocese form section "School System Link"; replaces the `LegacyDioceseApi:Dioceses` map | Tested 2026-11-19 (db-test-152 18 / 18, e2e DB-4, LINK-1 to LINK-3) |
| D11-B Diocese menu of 2026-11-19 and default rights | | script 142 (features 45 to 58, renames, moves), placeholder routes in the `diocese` app | Tested |
| D11-C Schools, part 1 | CatholicSchool, CatholicSchoolDirectory, StudentSearch (analysis `Inventory/C_catholic_schools.md`) | module `catholic-schools`: pages 47 (list, details), 48 (directory), 49 (student search) | Migrated (forwarded calls e2e-tested against the fake legacy API; not against the real legacy API, not clicked through) |
| D11-C Schools, part 2 | UsDioceseDirectory, SchoolGroup, Dashboard/GetDetails (analysis `Inventory/D_directory_groups_dashboard.md`) | page 45 (in `catholic-schools`), module `school-groups` (53), the Dashboard Schools card | Migrated 2026-11-19 (e2e SG-1 to SG-7 against the fake legacy API) |
| D11-D Communication | Notifications (schools) + parish notifications (new, O4), DataRequest (analysis `Inventory/F_notifications_datarequests.md`) | modules `notifications` (51: Schools and Parishes tabs, parish form) and `data-requests` (52); `ParishNotificationController` (5 endpoints), scripts 146 and 147, delivery to the Parish bell `Parish.Notification` | Migrated 2026-11-19 (e2e NT, DR against the fake legacy API; the parish notification API Tested: unit tests, database test 25 / 25, e2e PN-1 to PN-6) |
| D11-E Administration | FileLibrary, Training, CertificationPeriods, SecureMessage (analysis `Inventory/E_filelibrary_training_support.md`) | modules `file-library` (54), `training` (55), `support` (57) | Migrated 2026-11-19 (e2e FL, TR, SUP against the fake legacy API) |
| D11-F Scholarships | Scholarship (analysis `Inventory/G_scholarship.md`: broken on real data, import not limited to the diocese) | page 56 hidden by script 144, controller out of the allow-list, `/scholarships` Coming Soon | Deferred (owner, O11) |
| D11-G School Reports | Reports (45 endpoints; general reports only, O14; analysis `Inventory/H_school_reports.md`) | module `school-reports` (58: catalogue, report, School Days, ad hoc reports), 39 Reports endpoints in the allow-list | Migrated 2026-11-19 (e2e RP against the fake legacy API) |
| D11-H All ministries page (O10) | | script 143, `MinistryOverviewController`, `/ministries` | Tested 2026-11-19 (16 unit tests, e2e MIN-1 to MIN-3) |

## 2. Design

`03-implementation-plan.md` section 2. Built as planned with two changes found while building: no token cache (signing one token per call is cheap and leaves nothing to invalidate), and the default rights of the school rows go to role 1 in every diocese (an unlinked diocese's school pages answer 409 with "This Diocese Is Not Linked To The School System.").

**Link of a diocese (owner decision O15, 2026-11-19).** Security is per diocese, not per person: every account of a linked diocese reaches the school pages its menu rights allow, all as the one legacy user of the link. The link is the pair `dbo.Diocese.LegacyDioceseId` / `LegacyUserId` (script 152: both NULL or both > 0, a legacy diocese used by one live diocese only), edited only by the Acutis super admin on the Acutis Diocese form; the Diocese portal's own profile save cannot change it; a closed or deleted diocese counts as not linked (409). The legacy token's `OrgId` claim carries the legacy diocese id (no separate `LegacyOrgId`). The settings keep only BaseUrl, TimeoutSeconds, TokenMinutes and SigningKey (the key in user-secrets or the environment only).

What the browser calls: `/diocese/api/v1/Legacy/{Controller}/{Action}` with the legacy query string and body. What the legacy API receives: `/api/v1/{Controller}/{Action}`, the same query and body, a legacy token signed with `LegacyDioceseApi:SigningKey` for the legacy diocese and user of the caller's diocese (its `dbo.Diocese` link), and no cookie, Origin, Referer or portal token. What comes back: the legacy status, headers (no cookie) and body unchanged.

Feature ids of the school rows (same in `DioceseFeature`, `LegacyDioceseEndpoints` and script 142): 45 Diocese Directory, 47 Catholic Schools, 48 Catholic School Directory, 49 Student Search, 51 Notification, 52 Data Request, 53 School Group List, 54 File Library, 55 Training (with Certification Periods), 56 Scholarships, 57 Support, 58 School Reports; 1 Dashboard for `Dashboard/GetDetails`. 46 is the Catholic Schools group, 50 the all-ministries page.

## 3. Optimisations

- One shared `HttpMessageInvoker` (one connection pool) for every forwarded call; bodies are streamed, never buffered.
- Refused calls never reach the legacy API (allow-list and rights first; e2e SEC-11).

## 4. Work breakdown

- [x] Remove the synonym-based step 1 (2026-11-18)
- [x] Inventory of the legacy API (2026-11-18)
- [x] Owner chooses the functionality: all of it except Religious Ed (2026-11-19, O1 to O10)
- [x] D11-A forwarder, D11-B menu (2026-11-19)
- [x] D11-C to D11-H pages, each with its e2e cases against the fake legacy API (2026-11-19, `e2e-phase11-legacy.ps1` 87 / 87; D11-F deferred, O11)
- [x] Legacy diocese-scope fixes (O13) on the legacy development copy, runtime 95 / 95 (2026-11-19)
- [ ] The legacy team merges and deploys the legacy fixes (authentication, `TokenScopeMiddleware`, `DioceseScopeFix` 001 to 007)
- [x] O15: the diocese link moved from the settings to `dbo.Diocese` (script 152, Acutis Diocese form; 2026-11-19, `e2e-phase11-legacy.ps1` 90 / 91, DB-1 open: menu row 12 deactivated on the shared database outside this branch)
- [ ] A run against the real legacy API: needs a legacy diocese id and legacy user id of one test diocese, entered on the Acutis Diocese form, and `LegacyDioceseApi:SigningKey` in the Diocese API user-secrets (owner)
- [ ] DB-1: who set Diocese menu row 12 "Institutes" `IsActive` = 0 on the shared database (not in this branch's scripts); restore it or change the expected tree once the owner decides
- [ ] Owner click-through

## 5. Definition of done

Gates of `.claude/skills/legacy-migration/references/gates.md`. Not closed.
