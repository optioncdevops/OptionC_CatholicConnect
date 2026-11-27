# Phase 7 - Donor Dashboards - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server, through the Donor API user-secrets `ConnectionStrings:ConnString`. The password is only in `SQLCMDPASSWORD` for each run, never printed or stored.
- **APIs (coordinator, 2026-11-19):** the Donor API built alone to a scratch folder (`api7build`, 0 / 0), first on `http://localhost:5197` (direct runs), then on `https://localhost:5086` behind the coordinator's gateway `http://localhost:5080` (`gw7build`, 0 / 0), with the `donor` app on `http://localhost:5186` (Vite, `VITE_API_BASE_URL=http://localhost:5080` set in the process; no file changed). All were stopped afterwards (ports 5186, 5080, 5086, 5197 free).
- **Mail:** not used by this phase.
- **Date:** 2026-11-19.

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (to a scratch output, `build7`) | 0 warnings, 0 errors |
| `dotnet test`: Donor API tests | 1056 passed (1048 before phase 7) |
| `dotnet test`: Donor Application tests | 582 passed (576 before phase 7) |
| `npm run check` in `donor` (from PowerShell), after the review fixes | exit 0: tsc, eslint 0 warnings, vite build OK. Vite still notes the existing chunk above 700 kB |
| F review greps over `src/modules/dashboard` (standards reviewer) | clean |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | `039_Donor_Dashboard.sql` applied twice with `sqlcmd -C -I -b`, exit 0 | exit 0, exit 0 (`LOG.md`) | Pass |
| DB-2 | Yes | Every ActionId answers its result sets; an unknown ActionId throws | smoke 1 (donor 1273), 2 (organisations 1040, 1087), 3, 4 (donor 1371) as in `API-CONTRACT.md`; ActionId 5 -> THROW 50001 | Pass |
| DB-3 | Yes | The dashboards write nothing; legacy rows unchanged | E7-14 checksum before and after every dashboard call; E7-99 legacy checksum unchanged after cleanup | Pass |
| DB-4 | Yes | Plans on real rows (`SET STATISTICS IO`, donor 1273, organisation 1087) | at most 82 logical reads per table, seeks on the donor indexes; no index added (`LOG.md`, script header) | Pass |
| DB-5 | No | Plans on 100,000 rows (rule 0.28) | Waived by the owner | N/A (Waived by the owner) |

## End to end (`Source/Tests/E2E/Donor/phase-7-dashboards/e2e-phase7.ps1`, 18 cases)

| Id | Case | Status |
|---|---|---|
| E7-00 | Setup: organisations A (licence ends in 7 days) and B, Admins, donors 1, 2, 3, a deleted donor 4, the SuperAdmin; 7 events of A, 1 of B; an item, an item pledge, a money pledge; family group with a share, friends group with an open invitation; online (paid, unpaid, last year), cash, gift, cheques (approved, rejected) | Pass |
| E7-01 | Refusals on the 4 endpoints: anonymous 401; every other role 403 | Pass |
| E7-02 | Donor totals: Year to Date 225.00, Overall 230.00, gifts 2 / 30.00, Active Events 4, commitments 2 | Pass |
| E7-03 | Donor recent donations: the 7 counted rows newest first, the organisation donation named, methods By CC / By eCheck / By Cash / By Gift / By Cheque | Pass |
| E7-04 | Donor commitments (the My Commitments rows) and the event invitation (Feast via the family group, invited by donor 2) | Pass |
| E7-05 | Scope: donor 3 sees only his own giving | Pass |
| E7-06 | Bell: donor 1 has one open, unread invitation; donor 3 none | Pass |
| E7-07 | Admin funds: Overall 300.00, Year to Date 295.00, gifts 2 / 30.00, not organisation B's | Pass |
| E7-08 | Admin counts: donors 3 / 2, retention 75.0 / 66.7, events 1 / 5, licence 7 days | Pass |
| E7-09 | Next event (the legacy rule: Active or Completed, any kind) and upcoming events (fund-raising, Planning or Active) | Pass |
| E7-10 | Top donors (donor 1 230.00 / 30.00, donor 2) and Target Exceeded (Drive only) | Pass |
| E7-11 | Chart: the events touching this month, one row per month to date, this year's amounts only | Pass |
| E7-12 | Scope: Admin B sees organisation B only | Pass |
| E7-13 | Super Admin counters equal the organisation counts | Pass |
| E7-14 | The dashboards wrote nothing | Pass |
| E7-15 | Group/MarkRead (phase 1) empties the bell | Pass |
| E7-16 | Commitment/DeleteMine (phase 2) on a dashboard commitment: count falls to 1 | Pass |
| E7-99 | Cleanup: 0 rows left; legacy rows unchanged | Pass |

Runs: direct (`http://localhost:5197`) run 1 15 / 18 (3 script defects, `LOG.md` 16:16), run 2 18 / 18; through the gateway (`http://localhost:5080/donor`) 18 / 18, exit 0.

**Regressions through the gateway (same API, 2026-11-19):** phase 6 18 / 19 (E6-15 Not Run, as at its close), phase 5 34 / 34, phase 4 28 / 28, phase 3 33 / 37 (its 4 Not Run need the stub instances), phase 2 77 / 77, phase 1 91 / 91, phase 0 52 / 52; exit 0 each.

## Browser (headless Chrome, `donor` app, fixture = the setup and cleanup of `e2e-phase7.ps1`)

| Id | Role | Case | Status |
|---|---|---|---|
| UI7-01 | Donor | Sign-in lands on the dashboard; the Failed Donations dialog opens once on the Inhand Checks tab with the rejected cheque; no wishlist dialog | Pass |
| UI7-02 | Donor | Cards Amount Donated $225.00 / $230.00, Gifts Donated 2 / $30.00, Active Events 4, Commitments 2 | Pass |
| UI7-03 | Donor | Recent 10 Donations (7 rows, the organisation note), Invitation For Events, Recent 10 Commitments | Pass |
| UI7-04 | Donor | Bell "1", "1 New Notification", "Group Invitation: Please Accept Our Invitation. From 11/19/2026", opens `/groups` | Pass |
| UI7-05 | Donor | After a page reload the session dialogs stay closed; View More opens `/my-giving` | Pass |
| UI7-06 | Admin | Access Permission Alert once (7 days) | Pass |
| UI7-07 | Admin | Funds Raised $295.00 / $300.00, Gifts Received, Donor Retention 66.7% / 75%, the Upcoming Event card | Pass |
| UI7-08 | Admin | Upcoming Events, Top Donors (2 rows, no View More), Target Exceeded, the line chart | Pass |
| UI7-09 | SuperAdmin | The two counters; no bell | Pass |

Runs: 8 / 9 (UI7-05: the dialogs reopened after a reload; fixed by persisting the flags), 6 / 9 (UI7-01 test timing, fixed in the check), 9 / 9, and 9 / 9 again on the final frontend after the review fixes. Each run's cleanup: 0 rows left, legacy unchanged.

## Owner click-through (manual, Required for `Verified`)

| Id | Steps | Expected | Status |
|---|---|---|---|
| M7-01 | Sign in as a donor who has donations, pledges, a shared event and an unread group invitation | the four cards, the donut and Recent 10 Donations, Invitation For Events, Recent 10 Commitments; the bell with the invitation; Failed Donations / wishlist dialogs once | Not Run |
| M7-02 | Delete and edit a commitment from the dashboard | the confirmation "Do You Want To Delete This Commitment?", the API's message; Edit opens the pledge page or Make Donation | Not Run |
| M7-03 | Sign in as an Admin | the cards, the chart, Target Exceeded, Upcoming Events and Top Donors with View More; the licence alert when the licence ends within 10 days | Not Run |
| M7-04 | Sign in as the SuperAdmin | the two counters | Not Run |

## Coverage check (skill section 11)

| # | Check | Result |
|---|---|---|
| 1 | Endpoints | Every literal of the legacy dashboards (I 1.2, I 2.2) is mapped: `donor-dashboard-details` -> `Dashboard/GetDonorDashboard` (and, for the layout bell, `Dashboard/GetNotifications`); `Delete-commitment-details` -> the existing `DELETE Commitment/DeleteMine` (phase 2, owner checked); `check-wishlist-exists` -> `Wishlist/GetCount` (phase 3); `FetchAllFailedDonations` -> `Giving/GetFailedDonations` (phase 3); `admin-dashboard-details` -> `Dashboard/GetAdminDashboard`; `GetLogin-OrgAccess-Details` -> `licenceDaysLeft` of `GetAdminDashboard`; `superadmin-dashboard-details` -> `Dashboard/GetSuperAdminDashboard` (counters; the organisation grid is phase 1); `exceptionhandle` Dropped (P7-28); `get-user-accessinfo` Dropped (app switcher, P7-27); `Login/CheckUserIDSession` replaced by the app's session refresh (`Authentication/GetSession`, phase 0) |
| 2 | Procedures | `Donor.FetchDonorDashboardDetails`, `Donor.GetAdminDashboardDetails`, `dbo.GetSuperAdminDashboardDetails` (counters), `Donor.FetchLoginOrganizationPermissionDetails` -> `Donor.usp_Dashboard_Manage` 1 to 4; `Donor.GetPledges` 2 / 3 -> `usp_Commitment_Manage` 3 (phase 2); `Donor.FetchAllFailedTransactions` 1 -> `usp_Giving_Manage` 8 (phase 3); the wishlist count SQL text -> `usp_Wishlist_Manage` 4 (phase 3); the legacy functions `EventDonationAmount`, `GetEventAmount_Year`, `IsThisMonthEvent` and views are replaced by set-based SQL and left in place, unused |
| 3 | Pages and routes | `user-dashboard`, `admin-dashboard`, `super-admin-dashboard` -> `/` and `/dashboard` (one page, the view of the role; menu Home rows 101, 201, 301 of `003`); every drill-down target exists (`API-CONTRACT.md` Links) |
| 4 | Fields and validations | The dashboards have no form; no parameter is taken from the request |
| 5 | Grids and filters | Columns as I 1.1 / I 2.1 (Title Case); 5 rows + View More when a sixth exists (Admin), 10 rows (Donor), 5 invitations; no export or print on the legacy dashboards |
| 6 | Messages | Delete: the API's "Deleted Successfully." (legacy typo "Deleted Falied." not kept); dialog texts copied from the legacy (wishlist question, the access permission sentences kept in the legacy wording, P7-26); empty states per table |
| 7 | Permissions | One role per action (Donor, Admin, SuperAdmin, Donor), anonymous 401 and every other role 403 (E7-01); scope from the token (E7-05, E7-12) |
| 8 | Side effects | None (read only, E7-14); the two writes reachable from the dashboard are the existing owner-checked actions of phases 1 and 2 (E7-15, E7-16) |
| 9 | Quality | Gates of section 6 below; standards review (findings fixed or recorded in `SUMMARY.md`), security review (1 low fixed, 3 checks answered) |
| 10 | Docs | Notes in both places, `Doc/`, the scripts README, `MAPPING.md`, `PHASES.md` (`SUMMARY.md`) |
