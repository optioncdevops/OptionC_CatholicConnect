# Phase 6 - Donor Reports

State: Not Started | Depends on: 2, 3 | Scope: donor, event, organisation, family, individual, failed, group and top-donor reports with filters, paging and server XLSX export | Items: 9 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.21 | Top Donor List. | Build | Analyzed |  |
| D-A.33 | Failed donations (online and cheque) with print/Excel/Word client export. | Build | Analyzed |  |
| D-A.45 | Receipts, tax statements, PDF output: not found in this slice; need requirements from other sources. | Deferred | Deferred | Receipts and tax statements: not in legacy code, owner to specify |
| D-A.46 | Exports are client-side only (print, Excel, Word via HTML); only server export is the donor import template download. | Merged | Merged | Server export built in the reports phase |
| D-B.21 | Donor List report (`donor-report`): 6 dynamic filters, 13 columns, API `getdonor-report` -> `Donor.ReportDonorList` (+ unused `report-ind... | Build | Analyzed |  |
| D-B.22 | Event Based Donation report (`event-donation-summary`): cash/gift tabs, 4 filters, per-event tables and group accordions; `Donor.ReportEv... | Build | Analyzed |  |
| D-B.23 | Organization Based Donation report (`org-donation-summary`): category, donor type, dates; `Donor.ReportOrgDonationSummary`. | Build | Analyzed |  |
| D-B.24 | Family and Individual donation reports (`family-donation-report`, `individual-donation-report`): cash/gift tabs; `Donor.ReportFamilyDonat... | Build | Analyzed |  |
| D-B.25 | Failed donations report (`failed-donation`): online and check tabs, org-donation highlighting, grand total; `Donor.FailedOnlineDonations`... | Build | Analyzed |  |
| D-B.27 | Group details report (`group-details-report`): family vs friends groups, active/inactive members; `Donor.GetGroupReport`. | Build | Analyzed |  |
| D-B.28 | Client-side export (print, Excel HTML, Word HTML) shared by all reports; no server export, no PDF, no paging. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase6.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

