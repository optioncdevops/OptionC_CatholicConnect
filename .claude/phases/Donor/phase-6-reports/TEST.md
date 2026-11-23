# Phase 6 - Donor Reports - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server, through the Donor API user-secrets `ConnectionStrings:ConnString`. The password is only in `SQLCMDPASSWORD` for each run, never printed or stored.
- **APIs:**
  - **Build agents:** their own instances from scratch artifacts builds (`build6`, `build6b`) on `http://localhost:5197`, stopped by PID.
  - **Close-out (coordinator, 2026-11-19):** `https://localhost:5086` behind the gateway `http://localhost:5080`, from a fresh `--no-incremental` build (`verify6`), with the `donor` app on `http://localhost:5186` (Vite). All three were stopped afterwards.
- **Mail:** not used by this phase.
- **Date:** 2026-11-19.

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental --artifacts-path <scratch>\verify6` (final code) | 0 warnings, 0 errors |
| `dotnet test`: Donor API tests | 1046 passed (998 before phase 6) |
| `dotnet test`: Donor Application tests | 573 passed (559 before phase 6) |
| `npm run check` in `donor` (from PowerShell), after the review fixes | exit 0: tsc, eslint 0 warnings, vite build OK. Vite still notes that the existing chunk is above 700 kB |
| F review greps over `src/modules/reports` (frontend standards reviewer) | clean |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | Scripts `034` to `037` applied twice with `sqlcmd -C -I -b`, exit 0 | each twice, exit 0; `036` re-applied twice after its guarded index and again after a header-only change, before any other use (`LOG.md`) | Pass |
| DB-2 | Yes | `038` (the group-count scope fix from the security review) applied twice | exit 0, exit 0; the live definition carries the filter | Pass |
| DB-3 | Yes | Unique or new indexes only after a duplicate check | `IX_Donations_EventId_TransactionOn` (036) guarded; no unique index on a legacy table | Pass |
| DB-4 | Yes | The reports write nothing; legacy rows unchanged | E6-16 checksum before and after every report and export call; E6-99 legacy checksum unchanged after cleanup | Pass |
| DB-5 | Yes | List plans on real rows (`SET STATISTICS IO`, organisation 1030) | in `LOG.md` and the script headers | Pass |
| DB-6 | No | List plans on 100,000 rows (rule 0.28) | Waived by the owner | N/A (Waived by the owner) |

## End to end (`Source/Tests/E2E/Donor/phase-6-reports/e2e-phase6.ps1`, 19 cases)

| Id | Case | Status |
|---|---|---|
| E6-00 | Setup: organisations A and B, Admins, donors, the SuperAdmin, family and friends groups, events, categories, online / cash / cheque / gift donations, failed online rows | Pass |
| E6-01 | Refusals on all 18 report endpoints: anonymous 401, Donor 403, SuperAdmin 403 | Pass |
| E6-02 | Validation 400 before the action: end before start, kind, unknown sort, amount range, family without a group, listKind, an export with bad dates | Pass |
| E6-03 | Filter bounds of A (event count, largest money total, longest membership) | Pass |
| E6-04 | Donor List of A: members only (not the SuperAdmin, not B's donor), the computed columns | Pass |
| E6-05 | Donor List filters, search, sort and paging | Pass |
| E6-06 | Donor List export: a real `DonorList.xlsx`, data rows = totalCount | Pass |
| E6-07 | Top Donor List: rows, sort, totals = the sums | Pass |
| E6-08 | Event Based: counted rows only, Donated As, the event total = Grand Total | Pass |
| E6-09 | Event Based export; an event of B 404 | Pass |
| E6-10 | Organization Based: the organisation donation, category filter and total; another category 404 | Pass |
| E6-11 | Donation By Family: the group donation with the relation; friends group and B's group 404; export | Pass |
| E6-12 | Donation By Individuals: all of the donor's rows = 195.00; gifts; B's donor 404; sort | Pass |
| E6-13 | Failed Donations, the legacy online rule (owner Q2) and the rejected cheques, with totals | Pass |
| E6-14 | Donor Groups: the picker (A only), family first, active / inactive counts, export | Pass |
| E6-15 | An export of more than 10,000 rows answers 422 | Not Run (no organisation has 10,000 report rows; covered by the service tests) |
| E6-16 | The reports wrote nothing (checksum) | Pass |
| E6-17 | Group scope of the Donor List (038): only the groups of A are counted | Pass |
| E6-99 | Cleanup 0 rows; legacy rows unchanged | Pass |

| Run | Base URL | Result |
|---|---|---|
| Direct (build agents) | `http://localhost:5197` | 18 / 19 Pass, 1 Not Run (E6-15) |
| **Close-out, through the gateway** | `http://localhost:5080/donor` | **18 / 19 Pass, 1 Not Run (E6-15)** |

## Regressions (close-out, through the gateway, same build)

| Script | Result | Status |
|---|---|---|
| `e2e-phase5.ps1` | 34 / 34 | Pass |
| `e2e-phase4.ps1` | 28 / 28 | Pass |
| `e2e-phase3.ps1` | 33 / 37: the 4 Not Run cases need the Rejected and Not-Ready stub instances (they pass directly), as at every close since phase 3 | Pass (4 Not Run) |
| `e2e-phase2.ps1` | 77 / 77 | Pass |
| `e2e-phase1.ps1` | 91 / 91 | Pass |
| `e2e-phase0.ps1` | 52 / 52 | Pass |

## Browser (headless Chrome, scratch Playwright script, close-out on the final build)

The fixture is the set-up and clean-up of `e2e-phase6.ps1`. Cleanup left 0 rows, and the legacy checksum was unchanged.

| Id | Role | Case | Status |
|---|---|---|---|
| UI6-01 | Admin | `/donor-report`: Donor List with the fixture rows | Pass |
| UI6-02 | Admin | Export To Excel downloads `DonorList.xlsx` (a real `.xlsx`, starts with `PK`) | Pass |
| UI6-03 | Admin | `/top-donor-list`: Top Donor Details with the fixture rows | Pass |
| UI6-04 | Admin | `/event-donation-summary`: rows, "Event Total - ..." line, Grand Total $170.00 | Pass |
| UI6-05 | Admin | `/organization-donation-summary`: Category Total, Grand Total $25.00 | Pass |
| UI6-06 | Admin | `/family-donation-report`: family group preselected, donor 2 row, $40.00 | Pass |
| UI6-07 | Admin | `/individual-donation-report`: rows with the Organization badge, $195.00 | Pass |
| UI6-08 | Admin | `/failed-donation`: Admin report, both tabs with their totals | Pass |
| UI6-09 | Admin | `/group-details-report`: family and friends groups | Pass |
| UI6-10 | Donor | `/failed-donation` shows the donor's own phase 3 page | Pass |
| UI6-11 | Donor | `/donor-report` shows no report data (API 403; the page shows the permission message) | Pass |
| - | All | Page errors or 5xx answers | none |

**Not exercised in the browser** (the e2e cases cover them through the API): the Print dialog, and the exports of the other seven reports.

## Reviews (independent agents, read only)

| Review | Result |
|---|---|
| Frontend standards (F-1 to F-27) | No serious finding. Fixed: unused paths removed; role and enum ids moved to utils; named constants used; the organisation note in sentence case (F-12). Accepted deviation: 5 service files, as `events` already has 2. Known shared-code item: `orDash`, `yesNo` and the event status options are copied in several modules; a shared fix is an F-15 change across six apps, outside the Donor-only scope |
| Backend standards (0.1 to 0.28) | No serious finding. Fixed: success messages asserted in the service tests; duplicated columns moved into base DTOs and Results within the three-level limit of 0.26 (the remaining double declarations are listed in `LOG.md`). Known deviations, kept as Donor's existing pattern: `ISNULL(col, 0) = 0` on nullable legacy bits, the shown-status `CASE` filter, multi-case test names |
| Security | No fail-level finding. Fixed: the Donor List group count crossed organisations (`038`, E6-17). Open, low: the XLSX formula-injection behaviour is right, as the library writes text cells, but no unit test pins it; that test belongs to shared code. `%` and `_` in search are not escaped (own organisation only; performance, not data) |

## Coverage check (skill section 11)

- **Endpoints and procedures:** `Doc/Migration/Donor/Inventory/H_phase6_reports_recheck.md` lists every report route literal of the legacy pages: 10 in scope. 8 are built (18 new endpoints), 1 is Dropped (no caller) and 1 was built in phase 3. Every legacy procedure has its new object (`034` to `037`) or a Dropped reason.
- **Pages and routes:** 9 legacy page routes. 8 are built in `modules/reports`, the Top Donor List without a menu row as in the legacy, and `/failed-donation` renders by role.
- **Mapping:** `MAPPING.md` D-A.21, D-A.33, D-A.46, D-B.21 to D-B.25, D-B.27 and D-B.28 are `Tested`; D-A.45 is `Dropped` (owner Q1).
- **Security:**
  - every report is Admin only, for the organisation in the token;
  - a foreign id answers 404;
  - nothing is written by a read;
  - no SQL is built from input;
  - the export is capped and writes values only.
- **Quality:**
  - build 0 / 0, all tests pass, `npm run check` 0 warnings;
  - standards and security reviews done, with their fixes applied.

## Manual (owner, browser)

| Id | Case | Status |
|---|---|---|
| M-1 | Admin: each of the 8 reports with real data: filters, tabs, sort, paging, totals | Not Run |
| M-2 | Admin: Export To Excel and Print on each report | Not Run |
| M-3 | Donor: `/failed-donation` shows the donor's own page | Not Run |

## Result

Every Required case passes. E6-15 is Not Run, because no organisation has that many rows; the service tests cover it. DB-6, the 100,000-row check, is waived by the owner.
