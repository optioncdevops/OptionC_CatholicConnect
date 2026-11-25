# Phase RC9 - Reports and dashboard

State: **Closed** 2026-11-20 (the owner click-through T11 is the owner's review) | Depends on: RC0 to RC6 (presences, houses, members, formation, assignments, absences, works, parish links, the Congregation scheme) | Legacy pages: the Institute Report (feature 37, `/reports/institutes`, reads the retired `Diocese.Institute`) | Worktree `D:\Nelson\Official\wt-rc9`, branch `rc9-reports` (built in parallel with RC7 in `wt-rc7`; script numbers 420 to 439 reserved for RC9)

Design reference: `Doc/Migration/ReligiousCongregation/README.md` sections 5.4 (`usp_CongregationReport_Get`), 6.2 (`CongregationReport`), 7.1 (Dashboard cards), 8 (RC9), 10 (portal, RC17 scope).

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC9.1 | - | Diocese `CongregationReport/GetSummary`, `GetAwayMembers`, `GetAssignmentsEnding`, `GetHouses`, `GetWorks` (feature 37) | `dbo.usp_CongregationReport_Get` (420, v2 423 from the plan check) | Built |
| RC9.2 | `diocese` Congregation Report `/reports/congregations` (tabs Summary, Away & Overdue, Assignments Ending, Houses, Works; CSV export of the whole list) replaces the Institute Report page | the old `Report/GetInstituteReport`, `GetInstituteMemberReport`, `GetInstitutionReport` stay (feature 37), unlinked | `Diocese.ModuleFeature` 37 retitled and rerouted (422) | Built |
| RC9.3 | `diocese` Dashboard: Congregations and Religious Away Now cards | `Dashboard/GetDashboard` counts `congregations`, `religiousAwayNow` | `Diocese.usp_Dashboard_Get` v5 (421) | Built |
| RC9.4 | (portal reports page: RC7 / the `congregation` app) | `PortalReport/GetSummary`, `GetAwayMembers`, `GetAssignmentsEnding` (Congregation scheme, token scope) | same procedure (420) | Built |

## 2. Design

### 2.1 Feature and guard

The existing Diocese reports are guarded per action by one report feature each (`[FeatureAccess(DioceseFeature.DirectoryReport)]`, `InstituteReport`, `PastorTransferReport`), never by the feature of the data. The congregation reports follow that pattern: **one report feature, 37**, renamed in C# from `InstituteReport` to `CongregationReport` (same value; its rights rows are kept). The reports cover both types (a Type filter), so features 71 / 72 are not used. The three old Institute report actions keep feature 37 (they work, the menu no longer links them).

### 2.2 Procedure `dbo.usp_CongregationReport_Get` (script 420)

One procedure for both callers. Scope from the token, never from the request: the Diocese API passes `@DioceseId` (and the optional filters `@CongregationType`, `@PresenceId`); the portal passes `@CongregationId`, `@ProvinceId`, `@HouseId` (RC17, as `usp_CongregationPortal_Manage`). Exactly one of `@DioceseId` / `@CongregationId` (THROW 50002 otherwise). A Local Superior (`@HouseId`) sees only the current residents of the house and that house.

| ActionId | Content |
|---|---|
| 1 Summary | one row per presence in scope: congregation, type, diocese, province, presence status, houses (active), members (status 1 to 5) and one count per status 1 to 7, in formation (RC3 rule), away now, overdue, works (active), parishes (open links); filter presence status |
| 2 Away members | open absences started on or before today: status filter 1 Away Now (Away and Overdue, default) / 2 Overdue; abroad filter (country differs from the presence diocese's country) |
| 3 Assignments ending | open temporary assignments whose expected end is within `@Days` (1 to 365, default 30) or past: status filter 1 Ending Soon / 2 Overdue / none = both |
| 4 Houses | houses of the presences in scope: type, parish, city, Local Superior, residents, established, active; filter active |
| 5 Works | works of the presences in scope: type, parish, city, head, started, active; filter active |

Every list: one page then the total count, sort whitelist with a unique tie-breaker, search by name prefix. "Today" is the database server's date (RC4 open item 16).

### 2.3 Dashboard v5 (script 421)

New version from the live definition of `Diocese.usp_Dashboard_Get` (identical to script 106, checked 2026-11-20), adding only two counts to the first result set: `Congregations` (present presences, status 1) and `ReligiousAwayNow` (live members of the diocese's presences with an absence started on or before today and not returned).

### 2.4 Menu (script 422)

`Diocese.ModuleFeature` 37: Title "Congregation Report", RoutePath `/reports/congregations` (re-runnable update); `Diocese.ModuleRight` rows of 37 unchanged.

## 3. Work breakdown

- [x] Phase folder, RC9 In Progress; remote branches checked for 420 to 439
- [x] Scripts 420 to 423 applied twice; db-test; db-plan at 100,000 rows
- [x] Diocese backend: CongregationReport controller, service, repository, DTOs, results, validators, Swagger docs, catalog; DioceseFeature 37 renamed; Dashboard counts
- [x] Portal: PortalReport controller and service on the Congregation scheme
- [x] Tests: controllers, validators, services, security (feature 37 both ways, Congregation scheme both ways)
- [x] `diocese`: Congregation Report page (5 tabs), Dashboard cards, Institute Report page removed; `npm ci` + `npm run check`
- [x] e2e-rc9 (Diocese API :5083)
- [x] Notes (BUILD-BRIEF section 6), module README "Built in RC9"
- [x] TEST.md, LOG.md, PHASES.md RC9 row; commit on `rc9-reports`
