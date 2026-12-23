# Diocese Health Dashboard

> Written 2026-12-22. Landing page of the Diocese portal (`Source/Frontend/diocese`, module `dashboard`) and its API (`Diocese` service, `HealthDashboardController`). This file is the contract between the database script, the API and the page. Update it with the code.

## 1. Implementation assessment (what exists, what is missing)

| Need | Already in the system | Missing (added by script 944 or reported as a gap) |
|---|---|---|
| Deaneries | `dbo.Vicariate` (the portal's word for a deanery; `dbo.Parish.VicariateId`) | nothing |
| Parishes | `dbo.Parish` (`EstablishedOn`, `StartedOn`, `MainParishId` mission parish, `PastorId`, `VicariateId`, `IsDeleted`) | **no closure, suppression or merger date**: a deleted parish has only `UpdatedAt`. Added: `Diocese.ParishLifecycleEvent` |
| Pastor history | `dbo.PriestHistory` (UserId, ParishId, RoleId, DateFrom, DateTo nullable); `dbo.ParishClergy`; `Diocese.Person` | nothing |
| Bishop and diocesan office holders | only the current ones: `dbo.Diocese.BishopId`, `BishopSecretaryId`, `VicarGeneralId`, `AdministratorId`; `Diocese.Staff` | **no appointment history**. Added: `Diocese.LeadershipAppointment` (never overwritten; a new appointment closes the open one) |
| Clergy | `Diocese.Person` + `dbo.UserRole` (4 Bishop, 6 Pastor, 11 Associate, 12 Assistant), `dbo.Designation`, Religious Men / Women, Seminarians (Seminary service) | no ordination date, no retirement date: **clergy growth over time and retired priests are not available** (shown as a gap) |
| Religious institutes | `Diocese.Institute` (ManageBy 1 men / 2 women, IsActive), `dbo.Congregation`, `CongregationProvince`, `CongregationPresence`, `CongregationHouse`, `CongregationParish`, `CongregationMember` (serves many parishes: not exclusive) | nothing for the current picture; no founding year per presence unless `CongregationPresence` carries dates (read it) |
| Ministries | `Diocese.Ministry` (Kind 1 association, 2 council, 3 commission, 4 community; `EstablishedOn`, `IsActive`, vision, mission), `MinistryMember` (role, dates), Parish ministries (`Parish.Ministry`) | no deanery or institute level ministries (levels shown: Diocese, Parish) |
| Activities | `Diocese.Activity` (Status 1 Planned, 2 Pending, 3 In Progress, 4 Completed, 5 Postponed, 6 Cancelled; `StartsAt`; `Expenses`; `ResultsAchieved`), `Diocese.Program`, `Parish.Activity` | **no approval workflow** (submitted, approved, rejected), approving authority, approved budget, actual end date, evidence: reported as gaps. **Overdue** is derived, never stored: status 1, 2 or 3 and `StartsAt` before today. Pending (status 2) and Overdue are separate measures |
| Governance | Ministry Kind 2 (councils: Finance, Presbyteral, Pastoral) and 3 (commissions), `Diocese.Staff` (offices), `Diocese.MinutesOfMeeting`, FileLibrary (legacy forwarder) | policies, pastoral plans, decrees, annual reports, document expiry, audit log of the portal: reported as gaps |
| Institutions, schools | `dbo.Institution`, `InstitutionType`, legacy school figures | nothing |
| Sacramental and membership statistics | Parish portal tables (members, sacraments) | not aggregated by year per diocese: gap unless the tables carry dates |
| Sign-in, rights | token (`UserContextData`), `Diocese.ModuleRight` through `[FeatureAccess(DioceseFeature.Dashboard)]`; person data gated by `CanSeePeople` as in `usp_Dashboard_Get` | finance gated by the right on the Ministries feature |

Nothing is invented: a figure with no source comes back `available = false` with `missingSource` text, and the page shows an empty state with that text. No backfill of past appointments, closures or parish counts is made: the history starts when someone records it (section 5).

## 2. Period and comparison (all read endpoints)

Query parameters: `fromDate`, `toDate` (ISO `yyyy-MM-dd`, both optional: default is 1 January of the current year to today), `compareMode` (0 none, 1 previous period of the same length ending the day before `fromDate`, 2 same dates one year earlier).
Every answer starts with `period { fromDate, toDate }` and `comparison { fromDate, toDate } | null`, computed on the server.

Counting rule for parishes (as of a date D): `Established <= D` (`EstablishedOn`) and not closed by a lifecycle event of type Closed, Suppressed or Merged-away with `EffectiveOn <= D` (a reopening event after it counts it again). A merger records the merged-away parish (type 3, `RelatedParishId` = the surviving parish): the survivor is counted once, the merged-away one stops counting on `EffectiveOn`, so the merger is a removal and never a second addition. A parish soft-deleted with no lifecycle event is **not** counted in history before today and is listed as "Deleted without a recorded date" in the data-quality list. Closing = Opening + Established in period + Reopened - Closed - Suppressed - Merged away. Mission parishes (`MainParishId` not null) are counted separately and never in the parish total.

## 3. Endpoints (route `/diocese/HealthDashboard/{Action}`, GET unless noted, envelope `ResultArgs`)

All answers are of the diocese of the token. `canSeePeople` false: person names are replaced by null and the person lists are empty. `canSeeFinance` false: every amount is null.

| Action | Query | Answer (camelCase) |
|---|---|---|
| `GetOverview` | period params | `period`, `comparison`, `kpis[]` (`{ key, label, group, current, previous, available, missingSource }`; keys: totalParishes, activeParishes, inactiveParishes, vicariates, totalClergy, diocesanPriests, religiousPriests, deacons, bishops, religiousInstitutes, religiousCommunities, activeMinistries, institutions, totalActivities, completedActivities, pendingActivities, overdueActivities), `growth[]` (`{ year, parishes, ministries, institutions, religiousInstitutes, clergy }`, each number nullable = no source for that year), `distribution { parishesByVicariate[{name,count}], clergyByParish[top 10], ministriesByLevel[], institutesPresence[] }`, `monitoring { pendingApprovals, overdueActivities, parishesMissingInformation, expiringDocuments }` (each `{ value, available, missingSource }`), `alerts[]` (`{ key, severity: info|warning|error, text, tab }`), `dataGaps[]` (strings) |
| `GetLeadership` | period params, `designation?`, `pageNumber`, `pageSize` | `current[]` (office holders today: from the appointment table, else flagged `recorded=false` for the bishop, vicar general, administrator and secretary set on Diocese Details), `timeline` `PagedResult` of appointments (`id, personId, personName, designation, designationKind, appointmentAuthority, appointedOn, startsOn, endsOn, decreeNote, previousDesignation, status (Current|Former|Upcoming), vision, mission, priorities, achievements`) overlapping the period|
| `GetPastorHistory` | period params, `parishId?`, paged | `PagedResult` of `PriestHistory` rows overlapping the period (`personName, parishId, parishName, role, dateFrom, dateTo`) |
| `SaveLeadershipAppointment` (POST) | body: `id?`, `personId`, `designation`, `appointmentAuthority`, `appointedOn`, `startsOn`, `endsOn?`, `decreeNote`, `previousDesignation`, `vision`, `mission`, `priorities`, `achievements` | saves; a new appointment with no end for a single-holder designation closes the open one the day before `startsOn`; never deletes or overwrites a closed row's dates |
| `GetParishAnalytics` | period params | `lifecycle { opening, established, reopened, closed, suppressed, mergedAway, closing, missionParishes }` (current and `comparison` block), `byYear[]` (year-end count, established, closed per year for the last 10 years from the period end), `byVicariate[]`, `withoutPastor[]` (top 50), `profileCompleteness[]` (per field: count of parishes missing it), `dataQuality[]` (parishes soft-deleted with no lifecycle event) |
| `GetParishDrilldown` | `parishId`, period params | `profile`, `lifecycleEvents[]`, `pastors[]` (PriestHistory), `clergy[]`, `ministries[]`, `activities[]` (latest 20), `congregations[]` (institutes serving), `gaps[]` (strings: councils, sacramental and membership statistics, documents with no source) |
| `SaveParishLifecycleEvent` (POST) | body: `parishId`, `eventType` (1 Established record, 2 Closed, 3 Merged away, 4 Suppressed, 5 Reopened), `effectiveOn`, `relatedParishId?` (required for 3), `decreeNote` | saves; refuses a date before `EstablishedOn` and a second closing with no reopening between |
| `GetClergyCongregations` | period params | `clergy { byCategory[{key,label,count,available,missingSource}], vacantAssignments[], multipleParish[] }`, `institutes` `{ rows[] (name, manageBy, parishesServed, communities, members, active), total }` and the two presence charts |
| `GetClergyAssignments` | `personId`, period params | assignment history of one clergy member (`PriestHistory`) |
| `GetMinistriesActivities` | period params, paged `activities` | `ministries { byLevel[], byKind[], rows[] (paged) }`, `activities { byStatus[], plannedVsCompleted[by month of the period], overdue[], outcomes[] , total }`, `budget { available, expenses }` (only when `canSeeFinance`), `approval { available:false, missingSource }` |
| `GetGovernance` | period params | `bodies[]` (councils and commissions with members count, active, last meeting), `offices[]` (Diocese.Staff roles), `documents { available:false, missingSource }`, `approvals { available:false, missingSource }`, `auditLog { available:false, missingSource }`, `reports[]` (the export catalogue the role may run: `{ key, label }`) |
| `Export` | `report` (key from `reports[]`), `format` (`xlsx` or `pdf`), period params | file; refused (403) when the role has no right on the data the report holds |

## 4. Database (script `944_Diocese_HealthDashboard.sql`, re-runnable, T-SQL, `optionccom_parish`)

- `Diocese.LeadershipAppointment` (Id, DioceseId FK, UserId FK `dbo.UserDetails`, Designation tinyint with a CHECK-free lookup `Diocese.LeadershipOffice` (Id, DioceseId NULL = built-in, Name, Kind, IsSingleHolder, IsActive, SortOrder: configurable per diocese, seeded with the offices of the brief: Diocesan Bishop, Archbishop, Auxiliary Bishop, Coadjutor Bishop, Diocesan Administrator, Apostolic Administrator, Vicar General, Episcopal Vicar, Chancellor, Judicial Vicar, Finance Officer, Other), AppointmentAuthority nvarchar(200), AppointedOn date, StartsOn date, EndsOn date NULL, DecreeNote nvarchar(500), PreviousOfficeId NULL, Vision / Mission / Priorities / Achievements nvarchar(2000), IsDeleted, audit columns; `CK_..._Dates` EndsOn >= StartsOn; filtered unique index on single-holder open rows; index (DioceseId, StartsOn)).
- `Diocese.ParishLifecycleEvent` (Id, DioceseId, ParishId FK, EventType tinyint CHECK 1..5, EffectiveOn date, RelatedParishId NULL FK, DecreeNote, IsDeleted, audit; index (DioceseId, EffectiveOn) INCLUDE (ParishId, EventType)).
- `Diocese.usp_HealthDashboard_Manage` (one procedure, `@ActionId` from `DefaultNumber`, one branch per action above; set-based; the period, the vicariate grouping and the history counts as a single pass with a date table generated by `GENERATE_SERIES` or a numbers CTE; no cursor, no per-row call). Permission flags read from `Diocese.ModuleRight` for the token's role.
- No seed of parishes, counts or appointments. No backfill.

## 5. How history starts (limitations)

Past parish closures, bishops and office holders before this release are not in the database. The prototype has no Record Parish Event button (removed on the owner's instruction 2026-12-23); how the diocese enters them is still to be decided from its own records (decree and date); how leadership appointments are entered is an open question (the Add Appointment idea was dropped in the prototype, 2026-12-22). Until then the history before the first recorded row reads as current data only and the page says so. The backfill strategy is manual entry from decrees; no script guesses dates.

## 6. Page (frontend)

`Source/Frontend/diocese/src/modules/dashboard`, route `/`. Six icon tabs, a global date filter (Start Date, End Date, Compare With) and an Alerts list in the header. Each tab shows one view at a time (a pill control) and tables of 5 to 6 rows, so the page is designed not to scroll; only the open tab calls the API. The earlier dashboard cards are the Diocese Life view of the overview. Notes: `.claude/architecture/Diocese/pages.md` (row `modules/dashboard` Health Dashboard) and `frontend.md` (open items: `GetLeadershipOptions`, office ids in the appointment body, clergy-only person picker).

**Status 2026-12-22: the page is a frontend-only prototype on sample data (no backend built, none until the owner approves).** The sections above are the proposed contract.
