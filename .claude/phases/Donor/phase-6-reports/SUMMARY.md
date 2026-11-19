# Phase 6 - Donor Reports - summary

## Result

**State: Closed (2026-11-19).** Built, reviewed (standards and security) and tested. The owner waived the 100,000-row plan check (`TEST.md` DB-6), as for phases 0 to 5. The items are `Tested`; `Verified` stays with the owner.

## What exists (counts)

| Area | What was built |
|---|---|
| Database | 5 scripts in `Source/Database/Optionccom_ed/` (`034` to `038`), listed below. No new table, column or menu row; 1 guarded index |
| Backend | 4 new controllers with 18 GET endpoints, all Admin only, listed below |
| Tests | Donor API 998 -> 1046, Donor Application 559 -> 573; `e2e-phase6.ps1` 19 cases |
| Frontend (`donor`) | New module `reports` with 8 pages, listed below. `/failed-donation` renders by role. No shared code under `src/app` changed except the app's own routes file |

**Scripts:**
- `034_Donor_DonorReport`: `usp_DonorReport_Manage` 1 filter bounds, 2 Donor List, 3 Top Donors.
- `035_Donor_DonationReport`: `usp_DonationReport_Manage` 1 Event Based, 2 Organization Based, 3 Donation By Family, 4 Donation By Individuals.
- `036_Donor_FailedDonationReport`: `usp_FailedDonationReport_Manage` 1 Online Donations (the legacy rule), 2 Check Donations, and the guarded index `IX_Donations_EventId_TransactionOn`.
- `037_Donor_GroupReport`: `usp_GroupReport_Manage` 1 picker, 2 Donor Groups.
- `038_Donor_DonorReportGroupScope`: the Donor List group count limited to the caller's organisation, without OptionC groups (security review).

Every procedure is read-only, and paged, sorted, searched and totalled in SQL. Every amount comes from `Donor.fn_OrganizationDonation` (016).

**Controllers:**

| Controller | Endpoints |
|---|---|
| `DonorReport` | 5: GetFilters, GetList, Export, GetTopDonors, ExportTopDonors |
| `DonationReport` | 8: the four reports and an export of each |
| `FailedDonationReport` | 2: GetList, Export |
| `GroupReport` | 3: GetGroups, GetList, Export |

Exports use `IExcelWorkbookService` and return at most 10,000 rows; more answers 422.

**Pages:**

| Route | Page |
|---|---|
| `/donor-report` (214) | Donor List |
| `/top-donor-list` (no menu row, as the legacy) | Top Donor Details |
| `/event-donation-summary` (218) | Event Based Donation |
| `/organization-donation-summary` (220) | Organization Based Donation |
| `/family-donation-report` (216) | Donation By Family |
| `/individual-donation-report` (215) | Donation By Individuals |
| `/failed-donation` (Admin 219; others the phase 3 page) | Failed Donations |
| `/group-details-report` (217) | Donor Groups |

Each report has Export To Excel and Print. Group subtotal lines use the donor app's existing `DataTable` `renderSubRow`.

## Commands and results

See `TEST.md`. The coordinator re-ran on the final code:

| Check | Result |
|---|---|
| Build | 0 warnings, 0 errors |
| Donor tests | 1046 and 573, all pass |
| `npm run check` | OK |

**Through the gateway:**

| Run | Result |
|---|---|
| `e2e-phase6.ps1` | 18 / 19 (E6-15 Not Run) |
| Phase 5 | 34 / 34 |
| Phase 4 | 28 / 28 |
| Phase 3 | 33 / 37 (4 Not Run, which need the stub instances) |
| Phase 2 | 77 / 77 |
| Phase 1 | 91 / 91 |
| Phase 0 | 52 / 52 |
| Headless Chrome | 11 / 11; no page error, no 5xx; cleanup 0 rows; legacy unchanged |

## Decisions (`PHASE.md` 1.1)

- **Owner (2026-11-19, "do as legacy"):**
  - Q1: receipts and tax statements are not built, because the legacy has none (D-A.45 Dropped).
  - Q2: the Admin Failed Donations online tab uses the legacy rule (completed, not Funded, not Pending), with Payment Status and Failed Reason columns.
- **Defaults:**
  - Admin only, for the organisation in the token.
  - One source of amounts (016).
  - Every filter gets an "All" value instead of the legacy "Choose Filters" control.
  - Grouping and totals as the legacy shows them, worked out in SQL.
  - Server XLSX export and Print; Word is dropped.
  - Top Donor List without a menu row, as the legacy.
  - D-A.33 (the donor's Failed Donations) was already built in phase 3.
- **Coordinator, after the reviews:**
  1. **Group count limited to the organisation:** script `038`, since `034` was already applied.
  2. **DTO and Result inheritance within three levels (rule 0.26).** A few columns are still declared twice where a fourth level would be needed (`LOG.md`).
  3. **Organisation note in sentence case,** as body text (F-12).
  4. **The planned `DataTable` `groupBy` was not built:** `renderSubRow` was enough, so shared code is unchanged.

## Legacy defects fixed or not reproduced

These are listed in `Doc/Migration/Donor/Inventory/H_phase6_reports_recheck.md` (16 defects):
- the organisation came from the request, and no role was checked;
- a report wrote data while reading (`EMS.AutoEventCompleted`);
- rows from other organisations appeared, and donations by non-members were missing;
- amounts were inconsistent between reports, and pending or rejected donations were counted;
- membership years were calendar-year arithmetic;
- the failed cheques were filtered on the wrong date;
- repeated names were blanked;
- names were written into the HTML unencoded;
- nothing was paged;
- the Excel and Word export was the HTML of the visible page.

## Not done or deferred

- **The 100,000-row check** (DB-6): waived by the owner.
- **E6-15** (an export over 10,000 rows answers 422): Not Run, because no organisation has that many rows. The service tests cover it.
- **The owner's browser acceptance** (`Verified`): M-1 to M-3 are Not Run.

## Open items

- **Shared code, outside the Donor scope:**
  - `DapperHandler.QueryMultipleAsync` loses the precision and scale of a `DbType.Decimal` parameter (SQL error 8114). The reports pass amounts without precision or scale as a workaround (`Donor/backend.md`, `Platform/backend.md`).
  - No unit test pins down that the XLSX writer stores `=`, `+`, `-` and `@` text as text. It does today: checked against BSoft.XlsxForge 1.2.0.
  - `orDash`, `yesNo` and the event status options are copied in several Donor modules. A shared helper is an F-15 change across six apps.
- **Search:** `%` and `_` typed in a report search are not escaped. This affects only the Admin's own organisation and is a performance issue, not a data leak (phase 8 security review).
- **Known Donor patterns, kept:**
  - `ISNULL(col, 0) = 0` on nullable legacy bits, which cannot seek on `IsDeleted`;
  - the shown-status `CASE` filter;
  - multi-case test names;
  - five report service files.
- **Direct URL:** a Donor who opens an Admin report by URL sees the page shell with the permission message; the API refuses the data. This is the same behaviour as other Admin pages.
- **Top Donor List** has no link until the phase 7 Admin dashboard adds "View More".
- **Pre-existing:** `inheritdoc` remains in the phase 2 test fakes `{Donation,Pledge}Fakes.cs`, for the phase 8 review.

## Next phase

Phase 7, Dashboards: the donor dashboard and the Admin dashboard, including the "View More" link to the Top Donor List.
