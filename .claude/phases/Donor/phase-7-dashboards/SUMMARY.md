# Phase 7 - Donor Dashboards - summary

## Result

**State: Closed (2026-11-19).** Built, reviewed (standards and security) and tested. The owner waived the 100,000-row plan check (`TEST.md` DB-5), as for phases 0 to 6. D-A.15 and D-A.16 are `Tested`; `Verified` stays with the owner's click-through (`TEST.md` M7-01 to M7-04, Not Run).

## What exists (counts)

| Area | What was built |
|---|---|
| Database | 1 script, `039_Donor_Dashboard.sql`: `Donor.usp_Dashboard_Manage` 1 Donor dashboard, 2 Admin dashboard, 3 Super Admin counters, 4 donor notifications. Read only. No table, column, type, index or menu row |
| Backend | `DashboardController`, 4 GET endpoints (`GetDonorDashboard` Donor, `GetAdminDashboard` Admin, `GetSuperAdminDashboard` SuperAdmin, `GetNotifications` Donor); `DashboardService`, `DashboardRepository`, the results (bases `DashboardAmountResult`, `DashboardEventAmountResult`; commitments reuse `CommitmentResult`) |
| Tests | Donor API 1048 -> 1056, Donor Application 576 -> 582; `e2e-phase7.ps1` 18 cases; headless Chrome 9 cases |
| Frontend (`donor`) | `modules/dashboard`: the view of the role at `/` and `/dashboard` (Donor, Admin, Super Admin), the once-per-session dialogs (Failed Donations, wishlist, Access Permission Alert), the donor's notification bell in the layout's header slot. Donor-only shared additions: `StatCard` `facts`, `LineChartCard`, donut `formatValue` and empty state, `currentYear`, `formatCount`, `formatPercent` (not synced to the other apps, owner decision 2026-11-16) |

The dashboards reuse the existing endpoints `Commitment/DeleteMine` (phase 2), `Giving/GetFailedDonations` and `Wishlist/GetCount` (phase 3).

## Commands and results

See `TEST.md`.

| Check | Result |
|---|---|
| Build (`--no-incremental`) | 0 warnings, 0 errors |
| Donor tests | 1056 and 582, all pass |
| `npm run check` (`donor`, final code) | exit 0 |
| `039` applied twice | exit 0, exit 0 |
| `e2e-phase7.ps1` | 18 / 18 direct and through the gateway |
| Regressions through the gateway | phase 6 18 / 19 (E6-15 Not Run), 5 34 / 34, 4 28 / 28, 3 33 / 37 (4 Not Run), 2 77 / 77, 1 91 / 91, 0 52 / 52 |
| Headless Chrome | 9 / 9 on the final frontend; no page error, no 5xx; cleanup 0 rows, legacy unchanged |

## Decisions (`PHASE.md` 1.1)

- **Owner (2026-11-19, "follow legacy"):** Q1 the donor's notification bell is built as the legacy meant it (unread group invitations); the GO for the legacy-following design.
- **Fixed legacy defects:** ids from the browser (the user and organisation now come from the token, one role per action); `decimal(8,2)` totals; the one-off result-set index that showed the 5 largest donations as "Recent 10 Donations" and group invitations as event invitations; the unlimited commitments list and its short count; dates ordered as text; `TOP` without `ORDER BY`; chart months adding earlier years; the whole-number retention; `SELECT *`; deleted events in the Admin lists; the Super Admin call that failed; HTML built from names (stored XSS) and `console.log` of the answer.
- **Copied from the legacy:** Year to Date = calendar year to today; the Donor dashboard reads every organisation of the donor; counted money (Funded online, cash, approved cheques), gifts on their own card; admins counted as donors; the retention formula (members not deleted / all members); the events, next-event, upcoming, top-donor and target-exceeded rules; the 10-day licence alert; the dialog wording.
- **Dropped:** the "Save Life" and feedback modals, `Donate()`, `Showwishlist()` (dead code); the Event / Volunteer app switcher (P7-27); `exceptionhandle` and the coordinator filters (P7-28).

## Differences from the plan

- `PHASE.md` listed D-A.17 as Deferred: it is a phase 1 item, already `Tested` in `MAPPING.md`; the row was corrected. Only the two counters of the Super Admin dashboard were built here.
- `API-CONTRACT.md` named the success message "Loaded Successfully.", which does not exist: the API answers "Data Retrieved Successfully." as the phase 6 reads; the contract was corrected.
- The bell (Q1) added ActionId 4 and `Dashboard/GetNotifications` to the design.
- Organisation 1030, the busiest by legacy donation rows, has no `dbo.Organizations` row (orphan legacy data), so the plan was read on organisation 1087 and the Admin smoke on 1040 and 1087.

## Review findings

- **Security (no critical or high):** fixed the dashboard query keys, which carried no user or organisation, so a later sign-in in the same tab could see the previous user's cached figures; every per-user key now carries user : organisation : role. Answered without change: Top Donors' contacts follow the phase 6 Top Donor List rule; organisation 0 is refused by `usp_Authentication_GetAccess`; invitations of any organisation's events in the donor's groups follow the legacy and the phase 4 Shared Events tab.
- **Standards, fixed:** the validator held only display constants and texts (moved to `utils/dashboardUtils.ts`, validator removed); the barrel now exports the service and utils; the routes moved to `routes/index.tsx`; `COMMITMENT_KIND_IDS` replaces a bare `1`; a comment names the commitments module's key; `organizationId` is `number | null`; the id on a plain text was removed; the bell label is Title Case.
- **Standards, recorded (conflict with the legacy or an earlier pattern, not changed in this phase):** the Access Permission Alert keeps the legacy sentence (built in the app with the organisation name, sentence case; P7-26); `useDashboardNotices` is a feature store in `hooks/` (no rule names a home for one); the bell lives in `components/` because the layout uses it; the commitments grid keeps the hand-built action column of My Commitments; `toPageQuery` / `orDash` are copied as in the commitments, categories, donations and reports modules; `ISNULL(column, 0) = 0` on nullable legacy columns, as scripts 017 to 030 (the plan was read).

## Open items

1. The owner's click-through (`TEST.md` M7-01 to M7-04) moves D-A.15 and D-A.16 to `Verified`.
2. Next: phase 8 (Parity Review and Close-out), then the MattMoney integration (open item 1 of `PHASES.md`).
3. The recorded standards conflicts above, for the owner to settle across the modules if wanted (one home for confirmation texts and feature stores; a shared `toPageQuery` / `orDash`).
