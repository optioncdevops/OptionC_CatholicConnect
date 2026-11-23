# Phase 7 - Donor Dashboards

State: Closed (2026-11-19) | Started: 2026-11-19 | Depends on: 1 to 6 | Scope: the Donor dashboard (role 3), the Admin dashboard (role 2) and the two counters of the Super Admin dashboard (role 1), all at `/` and `/dashboard` | Items: 2 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Design written 2026-11-19 (sections 1.1 and 2) after the legacy pages, scripts, API and procedures were read again (skill `legacy-migration`, sections 3 and 4; the facts are in `Doc/Migration/Donor/Inventory/I_phase7_dashboards_recheck.md`, cited below as I 1.x for the Donor dashboard and I 2.x for the Admin and Super Admin dashboards). The owner answered Q1 and the GO with "follow legacy" the same day. Built, reviewed (standards and security) and tested on 2026-11-19, then closed (`SUMMARY.md`, `TEST.md`); `Verified` stays with the owner.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.15 | Donor dashboard: funds given YTD/overall, commitment count, active event count, recent commitments, recent donations, group and event inv... | Build | Tested | `Dashboard/GetDonorDashboard`, the Donor view of `/dashboard`; the failed-donations and wishlist popups once per session (I 1.1); the bell `Dashboard/GetNotifications` (P7-16) |
| D-A.16 | Admin dashboard: upcoming events, top donors, donor counts, event counts, immediate event, exceed donations, donor retention, chart, fund... | Build | Tested | `Dashboard/GetAdminDashboard`, the Admin view of `/dashboard`; the licence-expiry alert once per session (I 2.2); the Super Admin counters `Dashboard/GetSuperAdminDashboard` (I 2.5) |
| D-A.17 | Super admin dashboard and organisation management (OptionC vs non-OptionC, EVD access dates and flags, MM registration at create, chat-de... | (phase 1) | Tested in phase 1 | not an item of this phase (`MAPPING.md`: phase 1, Tested; this planning row said Deferred, corrected at close); only the two counters of its dashboard are built here (they read no organisation-management rule) |

### 1.1 Decisions (2026-11-19)

Defaults follow the legacy (owner rule: copy the legacy, ask only where it has no answer); defects and security holes are fixed (skill section 5). Every figure comes from the same sources as phases 2 to 6, so a dashboard total equals the page its "View More" opens.

**Both dashboards**

| # | Legacy (inventory) | Decision |
|---|---|---|
| P7-1 | The browser sends `DonorId`, `UserId`, `OrgId`; any signed-in user reads any donor's or organisation's dashboard, with donor e-mails and phones (I 1.6 security, I 2.7 #2, #3) | **Fix**: the user, organisation and role come from the token (`UserContextData`); each endpoint is limited to its role (Donor, Admin, SuperAdmin) |
| P7-2 | Totals held as `decimal(8,2)`: 1,000,000.00 or more fails the whole dashboard (I 1.6 #4, I 2.7 #12) | **Fix**: `decimal(18,2)` throughout |
| P7-3 | Names, e-mails and reasons concatenated into HTML (stored XSS); `console.log` of the whole answer (I 1.6 #7, I 2.7 #20, #21) | **Fix**: shared components render text only; nothing is logged in the browser |
| P7-4 | "Year to Date" = 1 January of the current calendar year (server clock) to today (I 1.5, I 2.6 #2) | **Copy** |
| P7-5 | Money as en-US USD, counts as integers, dates `MM/dd/yyyy` (I 1.5, I 2.6 #1) | **Copy** through the shared formatters |
| P7-6 | The views count deleted donations (I 1.6 #5) | **Fix** on the Donor dashboard: deleted online donations are left out, as in My Giving (phase 3). The Admin dashboard reads `Donor.fn_OrganizationDonation` unchanged, as the event Raised (phase 4) and the reports (phase 6) do; it counts only Funded online rows, and the 9 deleted online donations of the database are all Cancelled (status 4), so no deleted row is counted on either side (checked 2026-11-19) |

**Donor dashboard (D-A.15)**

| # | Legacy (inventory) | Decision |
|---|---|---|
| P7-7 | Scope: every organisation of the donor, no organisation filter (I 1.4) | **Copy** (My Giving of phase 3 has the same scope) |
| P7-8 | Cards Amount Donated (Year to Date, Overall), Gifts Donated (Gifts Count, Estimated Amount), Active Events (link `/event`), Commitments (link `/my-committments`) (I 1.1) | **Copy**: paid online (Funded) + cash + approved cheques; gifts only in the Gifts card, all time; links to `/events` and `/my-commitments` |
| P7-9 | "Recent 10 Donations" grid and chart show the 5 largest donations (wrong table index, I 1.6 #1, #19) | **Fix**: the 10 most recent counted donations, newest first, as the label says; an organisation donation is marked, with the note of phase 6 ("The rows marked Organization refer to the organization donations.", the legacy "* Indicates an organization donations"); the chart (legacy Highcharts 3D donut) becomes the shared donut chart of the same 10 rows; "View More" to `/my-giving`, hidden when empty |
| P7-10 | "Invitation for events" is filled from unread group invitations and shows `undefined` (I 1.6 #1); the real event invitations (result #7) never reach the screen | **Fix**: the events shared with the donor's joined, subscribed groups, top 5 (the same rows as the Group Details "Shared Events" tab of phase 4), columns Event Name (link to the event details), Invited By, Group Name; deleted events left out |
| P7-11 | "Recent 10 Commitments" has no limit (I 1.6 #2); the count leaves out organisation money pledges (#3) | **Fix**: the 10 newest commitments of My Commitments (open in-kind pledges and money pledges), the count equal to that list; Edit and Delete as on My Commitments (Delete through the existing `Commitment/DeleteMine`, owner checked, confirmation "Do you want to delete this commitment?"); "View More" to `/my-commitments` |
| P7-12 | Active events = fundraising events, Planning or Active, not deleted, of the organisations where the donor is accepted, subscribed and has Donor access; no date filter (I 1.4 result #2) | **Copy** (on `Donor.Event` and `Donor.fn_UserOrganization`); the double count of #13 cannot happen (one row per organisation) |
| P7-13 | Failed-donations popup (Online Donations, Inhand Checks) and wishlist popup ("You Have Events In Your Wishlist" / "Would you like to Review?" Yes to the wishlist), once per session after sign-in (I 1.1) | **Copy**, once per sign-in session, through the existing `Giving/GetFailedDonations` and `Wishlist/GetCount` |
| P7-14 | "Save Life" modal, "Send FeedBack" modal, `Donate()`, `Showwishlist()` (dead, I 1.6 #18) | **Drop** |
| P7-15 | Delete over GET with the `ActionId` chosen by the browser, hard delete, no owner check (I 1.3) | **Fix**: the existing owner-checked `DELETE Commitment/DeleteMine` |
| P7-16 | The layout bell (role 3 only) calls the whole dashboard on every page and shows recent donations as group invitations (I 1.2, #15); meant: the donor's unread group invitations, "{n} new notification", each "Group Invitation: Please accept our invitation. From {date}", opening the group invitation | **Copy the intent** (owner Q1, "follow legacy"): a bell in the Donor app header for a Donor, its own small call (`Dashboard/GetNotifications`), the donor's open (StatusId 1), unread, not-deleted invitations of not-deleted groups; a click opens `/groups` (the invitation is marked read there, phase 1 `usp_Group_Manage` 14) |

**Admin dashboard (D-A.16)**

| # | Legacy (inventory) | Decision |
|---|---|---|
| P7-17 | Funds Raised = event raised (gift estimates included) + organisation donations without organisation gifts (I 2.4 table 9, #13) | **Fix the inconsistency**: every counted donation of `Donor.fn_OrganizationDonation` (paid online, cash, gift estimates, approved cheques; event and organisation), the same total as the event Raised of phase 4 and the reports of phase 6 |
| P7-18 | Gifts Received: gift count and estimated amount, all time (I 2.4 table 9) | **Copy** |
| P7-19 | Donors: members with Donor access, admins included, not deleted; Year to Date = joined this year; links to the Donor List (with the year's dates) (I 2.4 table 3) | **Copy** (admins included, as the legacy); the links open `/donors` |
| P7-20 | Donor Retention = non-deleted / all donor records, rounded to a whole number by a column type (I 2.4 table 7, #11) | **Copy the formula**, **fix the rounding**: one decimal, as the procedure intended (`ROUND(..., 1)`) |
| P7-21 | Events: Year to Date = fund-raising events started this year and already ended; Overall = all fund-raising events, not deleted; the YTD link filters Active instead (I 2.4 table 4, #16) | **Copy the counts**; both links open the Admin event list `/events` |
| P7-22 | Upcoming Events card (the next event: Active or Completed, start after now, name, Goal, Raised) and grid (Planning or Active fund-raising events, start after now; 5 shown, "View More" to `/upcoming-events` when there are more), ordered as text (I 2.4 tables 1 and 5, #5 to #7) | **Copy the status rules**; **fix**: ordered by the real start date, deleted events left out, an empty text "No Upcoming Events" on the card |
| P7-23 | Top Donors grid: 5 shown, "View More" to `/top-donor-list` when a sixth exists; columns Donor Name, Phone Number, Email, Estimated Gifts Value, Funds Raised; View opens the donor's donations (I 2.4 table 2) | **Copy**, with the rule of the Top Donor List of phase 6 (`usp_DonorReport_Manage` 3) ranked by funds + gifts, unique tie-breaker; View opens `/donations/donor` |
| P7-24 | Target Exceeded: up to 4 events (Active or Completed) whose raised amount is above the goal, in no order; bars always 50 / 50 (I 2.4 table 6, #8, #18) | **Copy the rule**; **fix**: newest first, deleted events left out, a goal-against-raised bar drawn to scale |
| P7-25 | Statistics chart "Funds Raised in {year}": up to 10 fund-raising events whose dates touch the current month, cumulative raised per month from January to the current month; months of earlier years are added in (I 2.4 table 8, #9, #10) | **Copy the chart**; **fix**: only this year's donations, events in start-date order, no `SELECT *` |
| P7-26 | Access Permission Alert: once per browser session when the organisation's Donor licence ends within 10 days or has ended (I 2.2) | **Copy**, once per sign-in session, as a dialog |
| P7-27 | Table 10 (the user's Event / Volunteer access) drives the layout's app switcher (I 2.4 table 10) | **Drop**: the Donor app has no app switcher (Donor is a separate system, owner 2026-11-14) |
| P7-28 | Coordinator filters never passed; `exceptionhandle` GET with the browser's exception (I 2.7 #17, #22) | **Drop** |

**Super Admin counters**

| # | Legacy (inventory) | Decision |
|---|---|---|
| P7-29 | "Total organizations associated / Over All" = every organisation; "Newly joined organizations / Year to Date" = created this calendar year "/" every organisation; the legacy call fails on a parameter mismatch and shows 0 and 0/0 (I 2.5, #4) | **Copy the intended values** (no OptionC split, as the phase 1 organisation list) above the Super Admin's dashboard; no click action |

### 1.2 Owner question (one)

| # | Question | Recommendation | Owner answer (2026-11-19) |
|---|---|---|---|
| Q1 | The legacy layout shows a notification bell to a donor on every page, meant to list his unread group invitations and open the group invitation (I 1.2; broken in the legacy: it lists recent donations). Build it now (a bell in the Donor app header listing the unread group invitations, opening `/groups`), or leave it out (the invitations stay on the Groups page of phase 1)? | Build it, Donor app only (the shared layout of the other apps is not touched, owner 2026-11-16) | "follow legacy": built as the legacy meant it (P7-16) |

The owner answered the GO question ("Can I start building phase 7?") with "follow legacy" as well, taken as the GO for the legacy-following design of section 1.1.

## 2. Design

### 2.1 Database (`Source/Database/Optionccom_ed/`, continuing at 039)

| Script | Objects |
|---|---|
| `039_Donor_Dashboard.sql` | `Donor.usp_Dashboard_Manage`, read only (no transaction), `@UserId` and `@OrgId` of the token:<br>**1 Donor dashboard** (`@UserId`): totals (YearToDateAmount, OverallAmount, GiftQuantity, GiftAmount, ActiveEventCount, CommitmentCount); the 10 newest counted donations (DonationId / InHandId, EventId, EventName or the organisation name with IsOrgDonation, GroupName, PaymentMethod text, DonatedOn, Amount); the 10 newest commitments (the rows of My Commitments, with the kind and the ids Edit and Delete need); the top 5 event invitations (EventId, EventName, GroupId, GroupName, InvitedBy).<br>**2 Admin dashboard** (`@OrgId`): funds (YearToDateAmount, OverallAmount, GiftQuantity, GiftAmount from `Donor.fn_OrganizationDonation`); counts (DonorsYearToDate, DonorsOverall, RetentionYearToDate, RetentionOverall, EventsYearToDate, EventsOverall, LicenceDaysLeft); the next event; the upcoming events (top 6); the top donors (top 6); target exceeded (top 4); the chart rows (EventId, EventName, MonthNumber, Amount; at most 10 events x the months to date).<br>**3 Super Admin counters**: OverallCount, YearToDateCount of `dbo.Organizations`.<br>**4 Donor notifications** (`@UserId`): the open, unread group invitations (GroupId, GroupName, InvitedOn), newest first, at most 20, and their count.<br>Every ordering ends on a unique key; amounts `decimal(18,2)`; set-based (the month series from a numbers row set, no loop, no scalar function per row); deleted events and donations left out. Indexes: the plans are read with `SET STATISTICS IO` on organisation 1030 and on the busiest donor; a guarded index is added only where a scan shows up (the 100,000-row check is waived by the owner) |

No table, column, type or menu row is added: `/dashboard` is already seeded for every role (`003`, Home 101, 201, 301).

### 2.2 Backend (`Source/Backend/src/Services/Donor`)

- Constants: `StoredProcedure.DashboardManage`; no new parameter name (`ActionId`, `UserId`, `OrgId` are in `Params.Common`); `ApiActionName` entries `GetDonorDashboard`, `GetAdminDashboard`, `GetSuperAdminDashboard`; messages in `DonorMessageCatalog` (Title Case, the existing "loaded" wording of phase 6).
- Results (rule 0.26, at most three levels): `DashboardAmountResult` (YearToDateAmount, OverallAmount, GiftQuantity, GiftAmount) inherited by the Donor and Admin totals; `DashboardEventAmountResult` (EventId, EventName, TargetAmount, RaisedAmount) inherited by the next event, the upcoming events and target exceeded; the Donor commitment row reuses the My Commitments result where its columns match; the answers `DonorDashboardResult`, `AdminDashboardResult`, `SuperAdminDashboardResult`.
- `DashboardRepository` (one Dapper multi-result call per action through `IDapperHandler`), `DashboardService` (the only try/catch, `ResultArgs`, `AppLogger`), `DashboardController` with four `GET` actions (`GetDonorDashboard`, `GetAdminDashboard`, `GetSuperAdminDashboard`, `GetNotifications`), one return line each, each with the role of the existing access filter (`Donor` for the first and the last, `Admin`, `SuperAdmin`). No input DTO, so no validator.
- Tests in the mirrored folders: controller (role and route attributes, one-line delegation), service (success, empty, failure logged, the user and organisation passed from `UserContextData`).

### 2.3 Frontend (`Source/Frontend/donor`, module `modules/dashboard`)

- `DashboardPage` keeps the session refresh and Change Password and shows the view of the current role: `DonorDashboard`, `AdminDashboard` or the Super Admin counters (the Super Admin's organisation list stays on `/organizations`).
- Donor view: four `StatCard`s; the donut chart and the Recent 10 Donations table; Invitation For Events; Recent 10 Commitments with Edit and Delete (the existing commitments hooks); "View More" links; the two once-per-session dialogs (the failed donations with the tabs Online Donations and Inhand Checks; the wishlist question).
- Admin view: the `StatCard`s (Funds Raised, Gifts Received, Donors, Donor Retention, Events, Upcoming Events); the line chart "Funds Raised In {Year}" (shared `Charts`, `recharts`, months January to the current month, one line per event); Target Exceeded with `ProgressBar`s; Upcoming Events and Top Donors tables (5 rows, "View More" when more exist); the licence dialog once per session.
- The bell (P7-16): a donor-only header item of the Donor app's `AppLayout` (shown for role 3), with the count badge, "{n} New Notification" and one entry per invitation ("Group Invitation: Please accept our invitation. From {date}") opening `/groups`; refreshed when a page opens, not polled.
- Types, service (`apiPath('donor', 'Dashboard', ...)`), hooks (TanStack Query), utils (paths, the once-per-session flags in the session store, not in browser storage), the shared loaders while waiting (F-13), messages from the API only (F-11), Title Case labels (F-12), stable ids.
- Shared code: only donor-app files change; the other five apps are not synced (owner 2026-11-16).

### 2.4 Slices

| Slice | Content |
|---|---|
| A | `039` (actions 1 to 3), backend (constants, results, repository, service, controller, tests) |
| B | Frontend: the three views, the dialogs, the bell if Q1 says so |
| C | `e2e-phase7.ps1` (direct and through the gateway), headless-Chrome pass, regressions of phases 0 to 6, reviews (standards and security), notes, `TEST.md`, `SUMMARY.md` |

Slice A's database and backend parts and slice B can run in parallel once the result shapes are fixed (they are fixed in section 2.1).

### 2.5 Optimisations

- One call per dashboard (the legacy layout called the whole donor procedure on every page; Q1 decides whether the bell gets its own small call).
- The donor totals read `Donor.Donations` and `Donor.InKindOrCashInHand` by donor once each (no view stack of four `UNION ALL` views); the Admin dashboard reads `Donor.fn_OrganizationDonation(@OrgId)` once into a temporary table that every result set uses.
- The chart: one grouped query by event and month, the cumulative sum by window function (`SUM() OVER (PARTITION BY EventId ORDER BY MonthNumber)`), not one scalar call per event and month.

## 3. Work breakdown

- [x] Legacy re-read and inventory `I_phase7_dashboards_recheck.md` (2026-11-19)
- [x] Design written (sections 1.1, 2) (2026-11-19)
- [x] Owner answer to Q1 and GO (2026-11-19, "follow legacy")
- [x] Database: `039` applied twice; plan read on donor 1273 and organisation 1087 (1030 has no organisation row; 100,000-row check Waived)
- [x] Backend, tests, build 0 / 0
- [x] End to end: `e2e-phase7.ps1` direct and through the gateway; regressions 0 to 6
- [x] Frontend: the three views and the bell in the `donor` app, `npm run check`, headless-Chrome pass
- [x] Standards and security reviews
- [x] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.
