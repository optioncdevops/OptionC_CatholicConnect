# Phase RC0 - Master, requests and the diocese list

State: **Closed** 2026-11-19 (part A: database, ParishAcutis, `parish-acutis`; part B: DPCommon, Diocese API, `diocese` app; the owner click-through T18 is the owner's review) | Depends on: nothing (uses `dbo.Diocese`, `dbo.Country`, `dbo.State`, `ParishAcutis.ModuleFeature`, `Diocese.ModuleFeature`) | Legacy pages: none (new module) | New objects (planned): 4 tables (the lookups of README 5.1 come with the phases that use them), 4 procedures, 34 endpoints (18 Acutis, 16 Diocese), 7 pages (5 Acutis, 2 Diocese, one module each)

Design reference: `Doc/Migration/ReligiousCongregation/README.md` sections 4 (RC2, RC3, RC4, RC11), 5.2, 5.3 (`CongregationPresence`), 6.1, 6.2, 7.1, 7.2.

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC0.1 | Acutis `/congregations` (list), `/add-congregation`, `/edit-congregation` (Details, Provinces tab, logo) | `Congregation/*` (9), `CongregationProvince/*` (5) | `dbo.Congregation`, `dbo.CongregationProvince`, `dbo.usp_Congregation_Manage`, `dbo.usp_CongregationProvince_Manage` | Not Analyzed -> Analyzed (design below) |
| RC0.2 | Acutis `/congregation-requests`, `/congregation-request` (review) | `CongregationRequest/*` (4) | `dbo.CongregationRequest`, `dbo.usp_CongregationRequest_Manage` | Analyzed |
| RC0.3 | Diocese `/religious-men-congregations`, `/religious-women-congregations`: tab Congregations (list, Add Congregation modal, Delete), tab My Requests (Request New Congregation modal, Withdraw) | `{Men|Women}Congregation/*` (5 each), `{Men|Women}CongregationRequest/*` (3 each) | `dbo.CongregationPresence`, `dbo.usp_CongregationPresence_Manage`, request procedure actions 1, 2, 5 | Analyzed |
| RC0.4 | Menus | - | Acutis features 10, 11; Diocese features 70, 71, 72; default rights | Analyzed |

## 2. Design

### 2.1 Scripts

| Script | Content |
|---|---|
| `460_dbo_Congregation.sql` | `dbo.Congregation`, `dbo.CongregationProvince`, `dbo.CongregationRequest`, `dbo.CongregationPresence` with keys, checks and indexes (README 5.2 and 5.3) |
| `461_dbo_Congregation_Manage.sql` | `dbo.usp_Congregation_Manage`, `dbo.usp_CongregationProvince_Manage` |
| `462_dbo_CongregationRequest_Manage.sql` | `dbo.usp_CongregationRequest_Manage`, `dbo.usp_CongregationPresence_Manage` |
| `463_ParishAcutis_ModuleFeature_Congregation.sql` | Acutis features 10 Congregations (`/congregations`), 11 Congregation Requests (`/congregation-requests`); Read/Write for role 1 Acutis Admin |
| `465_dbo_CongregationRequest_Manage_V2.sql` | (added while building) `dbo.usp_CongregationRequest_Manage` version 2: the approval decides its refusals before the transaction and uses a savepoint inside a caller's transaction; actions, parameters and codes unchanged |
| `466_dbo_Congregation_Manage_V2.sql` | (added while building) `dbo.usp_Congregation_Manage` version 2: the dioceses sort counts the presences once (plan check P4) |
| `464_Diocese_ModuleFeature_Congregation.sql` | Diocese feature 70 Religious Congregations (group, Church Profile section, beside Institutes), 71 Religious Men Congregations (`/religious-men-congregations`), 72 Religious Women Congregations (`/religious-women-congregations`); default rights the way the existing Diocese features were seeded (open item 1 of PHASES.md) |

### 2.2 Procedures (ActionIds in order, no gap)

| Procedure | Actions |
|---|---|
| `dbo.usp_Congregation_Manage` | 1 insert, 2 update, 3 delete (refused -4 when a live presence or province uses it), 4 get, 5 list (paged; filters type, right, active; search name or abbreviation prefix; sort name, abbreviation, type, right, dioceses), 6 options (type, active), 7 set logo, 8 clear logo |
| `dbo.usp_CongregationProvince_Manage` | 1 insert, 2 update, 3 delete (refused -4 when a presence uses it), 4 get, 5 list (one congregation, paged), 6 options (one congregation, active) |
| `dbo.usp_CongregationRequest_Manage` | 1 insert (diocese; -99 a pending request of the same diocese, type and name; -98 the congregation is already present in the diocese), 2 withdraw (diocese, pending only), 3 approve (Acutis; `@CongregationId` null = create the master from the request, else link; one transaction: master if new, presence for the requesting diocese, request row; -97 not pending, -96 type of the linked congregation differs), 4 reject (Acutis; note required), 5 list (paged; Acutis: all dioceses with a status filter; diocese: its own rows of one type), 6 get |
| `dbo.usp_CongregationPresence_Manage` | 1 insert (diocese; master active and of the menu type, -99 already present, -6 province of another congregation), 2 update, 3 delete (RC0: no children yet; the refusals for members, houses and works are added with those tables), 4 get, 5 list (paged; diocese and type; search name or abbreviation prefix; sort name, abbreviation, province, arrived on, status), 6 options, 7 master options (type, active, not yet present, name prefix), 8 province options (one congregation) |

Actions 2, 4 and 6 of the presence procedure get their endpoints in RC1; they are written and database-tested in RC0 so the procedure is complete.

### 2.3 Endpoints

ParishAcutis (`[Authorize]`, Acutis feature access; code in the ParishAcutis service):

- `Congregation`: `GetCongregations`, `GetCongregation`, `GetCongregationOptions`, `SaveCongregation`, `UpdateCongregation`, `DeleteCongregation`, `GetCongregationLogo`, `SaveCongregationLogo`, `DeleteCongregationLogo` (feature 10). Logo: PNG or JPEG, 1 MB, server-named under `Doc_BasePath/Congregations/Logos` of ParishAcutis.
- `CongregationProvince`: `GetProvinces`, `GetProvince`, `SaveProvince`, `UpdateProvince`, `DeleteProvince` (feature 10).
- `CongregationRequest`: `GetRequests`, `GetRequest`, `ApproveRequest`, `RejectRequest` (feature 11).

Diocese (`[Authorize]`, `[FeatureAccess(71)]` / `[FeatureAccess(72)]`; services, repositories, DTOs and form validators in DPCommon; RC11 base controllers in the Diocese API):

- `{Men|Women}Congregation`: `GetCongregations`, `GetMasterOptions`, `GetProvinceOptions`, `SaveCongregation`, `DeleteCongregation`.
- `{Men|Women}CongregationRequest`: `GetRequests`, `SaveRequest`, `WithdrawRequest`.

Messages: Acutis texts in `ParishAcutisMessageCatalog`, Diocese texts in `DPCommonMessageCatalog`; standard texts "Saved Successfully.", "Updated Successfully.", "Deleted Successfully."; new texts in Title Case, for example "Request Sent Successfully.", "Request Approved Successfully.", "Request Rejected Successfully.", "Request Withdrawn Successfully.", "Congregation Already Added To The Diocese.", "A Request For This Congregation Is Already Pending.".

### 2.4 Pages

- `parish-acutis`: module `congregations` (list, form page with tabs Details and Provinces, logo upload) and module `congregation-requests` (list with a status filter, review page with similar master names, Approve As New / Link To Existing / Reject).
- `diocese`: module `congregations` driven by the type (like `modules/ministries`); two routes, two menu items; list tab with Add Congregation (modal: Congregation from the master, Province, Arrived On) and Delete; My Requests tab with Request New Congregation (modal: Name, Abbreviation, Province Name, Website, Notes) and Withdraw.

## 3. Optimisations

- One master for every diocese (RC2) instead of the legacy per-diocese name list.
- Every list paged, sorted and searched in SQL; master options searched by name prefix, never a full list in the browser.
- An approval is one transaction (master, presence, request) so a half-approved request cannot exist.

## 4. Work breakdown

1. [x] Script 460 (tables), applied twice
2. [x] Script 461 and 462 (and the fixes 465, 466) (procedures), applied twice; `db-test-460-congregation.sql` (every ActionId: success, not found, duplicate, invalid, other diocese, other type) and `db-plan-460-congregation.sql` (100,000 master rows, rolled back)
3. [x] Scripts 463 and 464 (menus, rights), applied twice
4. [x] ParishAcutis backend: constants, DTOs / Results, repository, service, validators, three controllers, DI, Swagger docs
5. [x] DPCommon backend: presence and request service, repository, DTOs, form validators; Diocese API: base controllers and the four derived controllers, query validators
6. [x] Unit tests (ParishAcutis API 988, Application 523; Diocese API 1,857, DPCommon 171; 15,881 in all) (API and Application test projects of ParishAcutis, Diocese, DPCommon); `dotnet build --no-incremental` 0 warnings, `dotnet test` all pass
7. [x] (`e2e-rc0.ps1` 31 / 31, `e2e-rc0-diocese.ps1` 30 / 30) `Source/Tests/E2E/ReligiousCongregation/phase-0-master-and-requests/e2e-rc0.ps1` against the development database
8. [x] `parish-acutis` modules and menu; `npm run check`
9. [x] `diocese` module and menu; `npm run check`
10. [x] Notes: `.claude/architecture/{ParishAcutis,Diocese}/{backend,database,frontend}.md` and their catalogues, `Platform/schema-index.md`, `Platform/backend.md` (DPCommon), `Source/Database/2.Script/README.md`
11. [x] `TEST.md` filled, self-review (skill section 11), `SUMMARY.md`

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to RC0: scripts applied twice and database-tested, list plans checked at 100,000 rows, build with 0 warnings, all tests pass, the end-to-end script passes, `npm run check` passes in both apps, notes updated in both places, `TEST.md` without a Required case Fail or Not Run except the owner's browser cases, `SUMMARY.md` written.
