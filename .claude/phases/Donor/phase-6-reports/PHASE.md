# Phase 6 - Donor Reports

State: Closed (2026-11-19) | Started: 2026-11-19 | Depends on: 2, 3 | Scope: the Admin reports of the legacy Reports menu (Donor List, Donation By Individual, Donation By Family, Donor Groups, Event Based Donation, Failed Donation, Organization Based Donation) and the Top Donor List, paged, sorted and totalled in SQL, each with a server XLSX export and Print | Items: 9 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Design written 2026-11-19 (sections 1.1 and 2) after the legacy pages, scripts, API and procedures were read again (skill `legacy-migration`, sections 3 and 4). The owner answered Q1 and Q2 on 2026-11-19 ("do as legacy") and gave the GO the same day. Built, reviewed (standards and security) and tested on 2026-11-19, then closed (`SUMMARY.md`, `TEST.md`); `Verified` stays with the owner.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.21 | Top Donor List. | Build | Analyzed | slice A: `/top-donor-list` (no menu row, as the legacy) (034) |
| D-A.33 | Failed donations (online and cheque) with print/Excel/Word client export. | Build | Analyzed | **already built in phase 3** (`/failed-donation`, Donor 315); the legacy page rendered no export icon (H 1.6); closed with this phase without new work |
| D-A.45 | Receipts, tax statements, PDF output: not found in this slice; need requirements from other sources. | Dropped | Dropped | Not in the legacy (H 1.9); owner Q1 2026-11-19 "do what legacy does": not built |
| D-A.46 | Exports are client-side only (print, Excel, Word via HTML); only server export is the donor import template download. | Merged | Merged | Server XLSX export + Print on every report of this phase (D-B.28) |
| D-B.21 | Donor List report (`donor-report`): 6 dynamic filters, 13 columns, API `getdonor-report` -> `Donor.ReportDonorList` (+ unused `report-ind... | Build | Analyzed | slice A: `/donor-report` (214) (034) |
| D-B.22 | Event Based Donation report (`event-donation-summary`): cash/gift tabs, 4 filters, per-event tables and group accordions; `Donor.ReportEv... | Build | Analyzed | slice B: `/event-donation-summary` (218) (035) |
| D-B.23 | Organization Based Donation report (`org-donation-summary`): category, donor type, dates; `Donor.ReportOrgDonationSummary`. | Build | Analyzed | slice B: `/organization-donation-summary` (220) (035) |
| D-B.24 | Family and Individual donation reports (`family-donation-report`, `individual-donation-report`): cash/gift tabs; `Donor.ReportFamilyDonat... | Build | Analyzed | slice B: `/family-donation-report` (216), `/individual-donation-report` (215) (035) |
| D-B.25 | Failed donations report (`failed-donation`): online and check tabs, org-donation highlighting, grand total; `Donor.FailedOnlineDonations`... | Build | Analyzed | slice C: `/failed-donation` by role, Admin report (219) (036); owner Q2 |
| D-B.27 | Group details report (`group-details-report`): family vs friends groups, active/inactive members; `Donor.GetGroupReport`. | Build | Analyzed | slice C: `/group-details-report` (217) (037) |
| D-B.28 | Client-side export (print, Excel HTML, Word HTML) shared by all reports; no server export, no PDF, no paging. | Build | Analyzed | every report: Export To Excel (server XLSX) and Print (browser); Word dropped |

Legacy analysis: `Doc/Migration/Donor/Inventory/H_phase6_reports_recheck.md` (10 report API routes in scope, 9 page routes, 10 procedures + 1 helper + 4 views, 16 defects, 4 questions). Findings that change earlier notes:
- **D-A.33 is the donor's own Failed Donations page and phase 3 built it** (`/failed-donation`, menu 315, `Giving/GetFailedDonations`). Its legacy page loaded the export script but rendered no export icon, so nothing is left to build; the row is closed with this phase. The **Admin** report (D-B.25, menu 219) shares the path `/failed-donation` and is built here; the path renders by role, as `/events`, `/feedback` and `/surveys`.
- **Top Donor List has no menu row** in the legacy: only the Admin dashboard "View More" opens it (phase 7 adds that link).
- The legacy **Failed Donations online rule** is wider than the donor page of phase 3: every completed transaction that is not Funded or Pending (156 rows today, 152 of them "New"), not only Rejected (owner Q2).
- No phase-6 report writes anything; the legacy Event Based report did (`EXEC EMS.AutoEventCompleted`), which is dropped.

### 1.1 Decisions (2026-11-19)

**Defaults (skill section 5: follow the legacy; fix defects and security holes; H-numbers are the sections and defects of the analysis):**
- **Who and which organisation.** Every report is Admin only (the legacy Admin Reports menu), for the organisation of the token. The legacy took the organisation from the query string and checked no role (H defect 1); a picked donor, family group, group, event or category of another organisation answers 404.
- **One source of donations.** Every amount comes from `Donor.fn_OrganizationDonation(@OrgId)` (016): paid online donations (status 3) to the organisation's events or to the organisation, in-hand cash, gift lines by their estimate, approved cheques. The four legacy views and `GetDonorsByOrganization` are not read. This fixes the cross-organisation rows and the missing non-member donations (H defects 4, 5) and gives every report and the phase-2 Donation Details the same numbers.
- **Cash / Online Transfers vs Gifts** (the legacy tabs, FilterId 1 / 2): Cash = cash, cheque, credit card, eCheck and other online rows (`DonationTypeId` 1, 3, 4, 5, 0); Gifts = gift lines (`DonationTypeId` 2), with Is Inkind (a per-item gift), Gift Type (the item name of `Donor.EventItem` or the gift text) and Gift Quantity. "Donated As" texts are the phase-2 ones: By Cash, By Check, By CC, By eCheck, "-" for another online method.
- **Filters.** Copied per report (section 2.3). Dates are inclusive days and default to today, as every legacy report; an empty date means no bound; "End Date Cannot Be Before Start Date." (phase 5 text). The legacy "Choose Filters" multi-select (Donor List, Event Based) only switched a filter to "All": every filter is shown with its "All" value instead (H question 4), so "Please select any controls " is not needed.
- **Event Status** uses the shown status of 013 (Planning, Active, Completed, Suspended; Active past its end date = Completed), as the phase-2 Donation Details; organisation donations have no status and are left out when a status is chosen. `EMS.AutoEventCompleted` is not run (H defect 3).
- **Grouping as the legacy, paged in SQL.** The Event Based report groups by event (and by group in Group mode), the Organization Based report by category (and group). Rows come sorted by the group keys with the group's total (`EventTotal`, `CategoryTotal`, `GroupTotal`, over the whole filter, not the page); the page shows a header row per group with its total. The grand total ("Grand Total"; gifts "Estimated Grand Total") comes in the summary result set. The legacy blanking of repeated names (`ROW_NUMBER() = 1`) is dropped: every row carries its names (H defect 11).
- **Organisation donations** are marked as the legacy pink rows: an "Organization" badge in the Event / Category cell and the legacy note, in sentence case as body text (F-12; "The rows marked Organization refer to the organization donations."), on Donation By Family, Donation By Individuals and Failed Donations.
- **Donor List (D-B.21).**
  - Rows: the members of `Donor.fn_OrganizationMember` with role 2 or 3 and `IsDMSAccess = 1`; an OptionC user only when he gave to the organisation (legacy).
  - Donor Status: Active (default, membership not deleted), Inactive (deleted), All.
  - Invited On = `MemberSince` (the phase-1 join date of the donor list; legacy `CreatedDate` / `InvitedOn`); the date filter applies to it.
  - Group Associated = joined (status 2), not exited, not deleted memberships of not-deleted groups (legacy).
  - Donated Events = distinct events with a counted donation (fix: the legacy counted pending and rejected ones, H defect 6).
  - Funds Donated = money only (online, cash, approved cheques), for event and organisation donations alike (fix: the legacy added gift estimates of event donations only, H defect 6).
  - Association = whole years since `MemberSince` ("Below 1 Year" for 0; fix: the legacy subtracted calendar years, H defect 7).
  - Range filters as the legacy: Donated Events Count in blocks of 5 up to the organisation's event count, Funds Donated in steps of 100 to 1,000, 1,000 to 10,000, then 10,000, up to the largest member total, Association 0 to the largest; the bounds come from `DonorReport/GetFilters`.
  - Columns: the 13 of H 1.2 (the " * " suffix of an OptionC user kept); default sort Donor Name.
- **Top Donor List (D-A.21).** One row per donor of the organisation with a counted donation: Funds Raised (money) and Estimated Gifts Value (gift estimates). Default sort Donor Name ascending, as the user saw it (the legacy browser re-sorted the procedure's order; H question 3); Funds Raised and Estimated Gifts Value sortable. Donors without an e-mail are left out (legacy script). View opens `/donations/donor` (`state: { donorId }`, phase 2; legacy `single-donations`). No menu row (legacy); the phase-7 Admin dashboard "View More" links it.
- **Donation By Family / Individuals (D-B.24).**
  - Family Group picker: the organisation's not-deleted family groups (the phase-1 group scope, from `InHand/GetFormData`); the page opens with the first one (legacy). Rows: the donations made as that group (`DonorTypeId 2`) to the organisation, with the member's Relation Name (`dbo.RelationTypes` of his member row, "-" when none).
  - Donor picker: the organisation's members (from `InHand/GetFormData`); the page opens with the first one (legacy). Rows: the donor's donations to the organisation, individual or as a group (Group Name).
  - Both restricted to the organisation (fix H defect 4).
- **Failed Donations, Admin (D-B.25).**
  - Online Donations: the online donations of the organisation (its events or `DonateToOrgId`), not Funded (3) and not Pending (7), with `IsTransactionCompleted = 1` (**legacy rule, owner Q2 2026-11-19**), `TransactionOn` in the dates; columns as the legacy + Failed Reason when the donation has one (phase 3).
  - Check Donations: the organisation's rejected in-hand cheques (`IsChequeStatus 2`) with their reason; the dates filter `SubmittedOn`, the date the page shows (fix: the legacy filtered `ChequeDate`, H defect 7).
  - Both tabs: Grand Total; donations of non-members included (fix H defect 5).
- **Donor Groups (D-B.27).** The organisation's not-deleted, not-OptionC groups (the phase-1 scope; fix: the legacy listed any group with one member among the organisation's donors, H defect 4). Picker "All" + optgroups Family Groups / Friends Groups. Rows sorted Family first, then Friends, by name, with the two sub-header rows; Active Members = joined (status 2), not exited, not deleted, `DonorId <> 0`; Inactive Members = any other status, not deleted, `DonorId <> 0` (legacy). The unreachable members modal is dropped (the members are on `/donors` Group Donors, phase 1).
- **Export and Print (D-B.28, D-A.46).**
  - Export To Excel on every report, built on the server with `IExcelWorkbookService` (BSoft.XlsxForge, decision EV11 / D11; never GemBox or OLE DB): the whole filtered result, not the page, at most 10,000 rows (more answers 422 "Too Many Rows To Export. Narrow The Filters."); one sheet with the report title, the filters applied and the columns of the screen, then the total row; file names from the legacy export titles (`DonorList.xlsx`, `TopDonorList.xlsx`, `EventDonations.xlsx`, `OrganizationDonation.xlsx`, `FamilyDonation.xlsx`, `IndividualDonation.xlsx`, `FailedDonations.xlsx`, `DonorGroups.xlsx`). Cell values are written as values, never formulas (a text starting with `=`, `+`, `-`, `@` is written as text).
  - Print: the browser prints the report as shown (filters, the current page, the totals), as the legacy `Exports(title, 1, ..., paging 0)`; the shared print rules hide the navigation (phase 5 Survey Report).
  - Word is dropped (HTML saved as `.doc`), as planned for every report (D-B.28; phase 5 did the same). The Failed Donations report gets both actions too: the legacy page loaded the export script but forgot its icons (H 1.6).
- **Security fixes (without asking).** All of these follow H section 3 (defects 1 to 3, 9): the organisation and role from the token, nothing from the client; no state change in a read; no transaction around reads; no SQL built from input; every text rendered by React, never as HTML; the export written as cell values.
- **Dropped:** `report-individual-donor-list` / `Donor.Report_GetDonorList` and `ReportIndividualDonation` FilterId 3 (no caller); the Word export; `EMS.AutoEventCompleted` in a report; the "Choose Filters" control (its effect kept); the Donor Groups members modal; the coordinator parameters (`@IsCoOrdinator`, EMS only).
- **Waived by the owner:** the 100,000-row plan check (all phases). The plan is still read on real rows with `SET STATISTICS IO` (organisation 1030: 271 online donations).

**Questions for the owner** (answered 2026-11-19):
- **Q1. Receipts and tax statements (D-A.45).** The legacy has no receipt, tax statement or PDF anywhere (H 1.9), so phase 6 has nothing to copy.
  - *Recommendation:* keep D-A.45 Deferred and outside phase 6. If they are needed before go-live, the owner gives the requirement (per gift or yearly statement, the legal text and the organisation's tax details, PDF or e-mail, who may download), and it becomes its own phase after phase 8 (with MattMoney last).
  - *Alternative:* build a yearly giving statement per donor now (PDF of the donor's counted donations to one organisation for a calendar year, for the Admin and the donor himself).
  - **Owner answer (2026-11-19): "do what legacy does".** The legacy has none, so nothing is built; D-A.45 is Dropped (not in the legacy).
- **Q2. Failed Donations, online tab (D-B.25).** The legacy Admin report lists every completed online transaction that is not Funded or Pending (156 today: 152 "New", 4 "Rejected"), with a Payment Status column. Phase 3 (owner Q11) decided that a failure is recorded as status 2 (Rejected) with its reason, and the donor's own page lists only those.
  - *Recommendation:* the legacy rule for the Admin report (legacy behaviour; the Payment Status column tells the rows apart), with the Failed Reason column added for rejected rows.
  - *Alternative:* status 2 (Rejected) only, the same rows as the donor's page (4 today).
  - **Owner answer (2026-11-19): "do as legacy".** The legacy rule (completed, not Funded, not Pending), with the Payment Status and Failed Reason columns.

## 2. Design

### 2.1 Database (`Source/Database/Optionccom_ed/`, continuing at 034)

No table, column or menu row is added; every report reads the reused legacy tables through the functions of 009 and 016. Every procedure takes `@OrgId` from the token, runs read-only (no transaction), and pages, sorts and searches in SQL with a unique tie-breaker; the total count and the totals come in a second result set of the same call.

| Script | Objects |
|---|---|
| `034_Donor_DonorReport.sql` | **`Donor.usp_DonorReport_Manage`** (Admin):<br>1 filter bounds: `EventsCount` (the organisation's not-deleted events), `MaxAmountDonated` (the largest member's money total), `YearCount` (the largest whole years of membership);<br>2 Donor List (filters `@StateId`, `@IsDeleted` (NULL = All), `@EventsFrom` / `@EventsTo`, `@AmountFrom` / `@AmountTo`, `@AssociationYears` (NULL = All, 0 = Below 1 Year), `@DateFrom` / `@DateTo` on MemberSince; search = first or last name or e-mail prefix; sort `name` (default) / `joined` / `events` / `amount`); result set 2 TotalCount, TotalAmount;<br>3 Top Donors (donors with a counted donation and an e-mail; search = name prefix; sort `name` (default) / `funds` / `gifts`); result set 2 TotalCount, TotalFunds, TotalGifts.<br>Aggregates per donor once (`GROUP BY` over `fn_OrganizationDonation`), joined to `fn_OrganizationMember`; group counts from `Donor.DonorGroupMembers` with `IX_DonorGroupMembers_DonorId_StatusId`. |
| `035_Donor_DonationReport.sql` | **`Donor.usp_DonationReport_Manage`** (Admin); common filters `@Kind` (1 Cash / Online Transfers, 2 Gifts), `@DateFrom` / `@DateTo` on DonatedOn:<br>1 Event Based (`@DonorTypeId` 1 / 2, `@EventId` (NULL = all events), `@EventStatusId` (shown status, NULL = all); event donations only; sort by event name, then group name (type 2), then donor name, newest first; columns EventId, EventName, GroupId, GroupName, DonorId, DonorName, Email, PhoneNumber, DonatedAs, IsInKind, GiftType, Quantity, DonatedOn, Amount, EventTotal, GroupTotal);<br>2 Organization Based (`@DonorTypeId`, `@CategoryId` (NULL = all, the global one included); organisation donations only; sort category, group, donor, newest first; + CategoryName, CategoryTotal);<br>3 Donation By Family (`@GroupId`: a not-deleted family group of the organisation, else outcome 2 Not Found; the rows given as that group; + RelationName, IsOrgDonation, the event or category name);<br>4 Donation By Individuals (`@DonorId`: a member of the organisation, else outcome 2; + GroupName, IsOrgDonation).<br>Actions 3 and 4 answer result set 1 Outcome (1 found, 2 not found) first; then every action answers the page, then TotalCount, TotalAmount. |
| `036_Donor_FailedDonationReport.sql` | **`Donor.usp_FailedDonationReport_Manage`** (Admin), `@DateFrom` / `@DateTo`:<br>1 Online Donations (Q2 answered: the legacy rule; columns DonationId, DonorName, Email, PhoneNumber, EventName or CategoryName, IsOrgDonation, GroupName, DonatedOn (TransactionOn), PaymentType, PaymentStatusId, PaymentStatusName (`Donor.PaymentStatus`, 019), FailedReason, Amount; sort `date` (default, newest first) / `donor` / `amount`);<br>2 Check Donations (rejected cheques; DonatedOn = SubmittedOn, Reason, ChequeNumber, Amount = ChequeAmount; same sorts).<br>Result set 2 TotalCount, TotalAmount. |
| `037_Donor_GroupReport.sql` | **`Donor.usp_GroupReport_Manage`** (Admin):<br>1 group picker (the organisation's not-deleted, not-OptionC groups: GroupId, GroupName, IsFamilyGroup; by name; bounded, returned whole as the phase-1 pickers);<br>2 Donor Groups (`@GroupId` NULL = All, else one of the picker's groups (outcome 2 otherwise); search = group name prefix; sort Family first, then `name` (default) / `active` / `inactive`; columns GroupId, GroupName, Purpose, IsFamilyGroup, ActiveCount, InactiveCount); result set 2 TotalCount. |

**Indexes.** None is planned: every predicate seeks an index already created by 003, 009, 010, 012, 013, 015, 016, 019, 020 and 021 (listed in H section 2), and the volumes are small (664 online donations, 81 in-hand headers, 24 groups). The plan of each action is read on organisation 1030 with `SET STATISTICS IO`. Only if it shows a scan of `Donor.Donations` for the failed online rows (the status range plus `IsTransactionCompleted`, `PaymentMethod`, `FailedReason` read by key lookups) is a guarded `IX_Donations_EventId_TransactionOn` INCLUDE (PaymentStatusId, IsTransactionCompleted, DonorId, DonatedBy, Amount, PaymentMethod) added in `036`, after a duplicate check of `sys.indexes`, and recorded in `LOG.md`.

ActionIds come from `DefaultNumber`, without gaps; any other ActionId raises with THROW 50001. Each script is re-runnable (`CREATE OR ALTER`) and applied twice with `sqlcmd -C -I -b -d optionccom_ed`.

### 2.2 Backend (`Source/Backend/src/Services/Donor`)

| Controller | Role | Actions |
|---|---|---|
| `DonorReportController` | Admin | `GetFilters`, `GetList`, `Export`, `GetTopDonors`, `ExportTopDonors` |
| `DonationReportController` | Admin | `GetEventBased`, `ExportEventBased`, `GetOrganizationBased`, `ExportOrganizationBased`, `GetFamily`, `ExportFamily`, `GetIndividual`, `ExportIndividual` |
| `FailedDonationReportController` | Admin | `GetList`, `Export` (`listKind` 1 Online Donations, 2 Check Donations, as phase 3) |
| `GroupReportController` | Admin | `GetGroups`, `GetList`, `Export` |

18 endpoints: DonorReport 5, DonationReport 8, FailedDonationReport 2, GroupReport 3. Every action is a GET (`[DonorRoleAccess(DonorRole.Admin)]`); the organisation and the user come from `UserContextData`. A list takes the paged query (`PagedQueryDTO`: page 1 to n, size 1 to 100, `search`, `sortBy`, `sortDescending`) plus its filters and answers `DonationPagedResult<T>` (phase 2: `items`, `totalCount`, `totalAmount`; the Top Donors result adds `totalFunds`, `totalGifts`). An Export takes the same filters without paging, calls the same ActionId with the export cap (10,000), answers 422 when the total is larger, and returns the file through `ApiFileResultArgs` (as `DonorImport/GetTemplate` and `SurveyReport/Export`). The workbook is built by one Application helper per report from the rows, with the column headers of the screen.

Validators (FluentValidation, before the action): dates (end not before start), `kind` 1 or 2, `donorTypeId` 1 or 2, `listKind` 1 or 2, positive ids, ranges (from 0, from not above to), `associationYears` 0 to 100, `sortBy` from the list of each action. Messages go in `DonorMessageCatalog`, in Title Case: "Select A Valid Donation Type.", "Select A Valid Donor Type.", "Select A Valid List." (phase 3), "Select A Family Group.", "Select A Donor.", "Select A Valid Range.", "End Date Cannot Be Before Start Date.", "Too Many Rows To Export. Narrow The Filters.", "No Record Found." (404), and the per-filter texts of `API-CONTRACT.md`. Constants in `QueryText.cs` / `StoredProcedure.cs` / `Params.cs` (`Params.DonorReport`, `Params.DonationReport`; as built, FailedDonationReport and GroupReport use only `Params.Common`, so they have no class of their own, rule 0.4). Tests mirror the source folders: controllers, validators, services (the export builders included), security (an anonymous call 401, a Donor 403, another organisation's ids 404).

### 2.3 Frontend (`Source/Frontend/donor`)

New module `reports` (pages, hooks, services, validators); every table is server-bound (`DataTable` `server`, `PageQuery` / `PagedResult<T>`, debounced search), every wait uses the shared loaders, every label is Title Case, every message comes from the API. Each page has Run Report (applies the filters; the page opens with the legacy defaults already applied), Export To Excel and Print in the toolbar, and the total under the table (`DonationTotal`, phase 2).

| Path (menu) | Page |
|---|---|
| `/donor-report` (214) | **Donor List**: Donor State (All + `Lookup/GetStates`), Donor Status (Active, Inactive, All), Start Date / End Date (today), Donated Events Count, Donor's Association (tooltip "Donor's Association With The Organization"), Funds Donated (range options built from `DonorReport/GetFilters` as the legacy); columns Donor Name, Gender, Email, Phone Number, Address, City, State, Zip Code, Invited On, Group Associated, Donated Events, Associated, Funds Donated |
| `/top-donor-list` (no menu row) | **Top Donor Details**: search; columns Donor Name, Phone Number, Email, Estimated Gifts Value, Funds Raised; row action View (`/donations/donor`, `state: { donorId }`) |
| `/event-donation-summary` (218) | **Event Based Donation**: tabs Cash/Online Transfers, Gifts; Event Status (All + the four shown statuses), Donor Type (Individual default, Group), Events (All + `Event/GetPicker`), Start / End Date; rows grouped by event (Group mode: by event and group) with the group total in the header row; Grand Total / Estimated Grand Total |
| `/organization-donation-summary` (220) | **Organization Based Donation**: tabs as above; Category (All + `Category/GetPicker`), Donor Type, dates; grouped by category (and group) |
| `/family-donation-report` (216) | **Donation By Family**: tabs; Family Group (the family groups of `InHand/GetFormData`, the first preselected), dates; the Organization note and badge |
| `/individual-donation-report` (215) | **Donation By Individuals**: tabs; Donor (searchable, from `InHand/GetFormData`, the first preselected), dates; the Organization note and badge |
| `/failed-donation` (219 Admin, 315 Donor) | **By role** (`FailedDonationByRolePage`): the Admin gets **Failed Donations** (tabs Online Donations, Check Donations; Start / End Date; the Organization note and badge; Grand Total); any other role keeps the phase-3 page |
| `/group-details-report` (217) | **Donor Groups**: Group (All, optgroups Family Groups / Friends Groups); columns Group Name, Group Purpose, Active Members, Inactive Members with the Family Groups / Friends Groups header rows |

Route names: the legacy routes, except `/organization-donation-summary` (legacy `org-donation-summary`), which keeps the path menu 220 has carried since `003` (changing it would need a menu re-seed, and a rerun of `003` would bring it back). Shared code: none changed (as built). The group subtotal lines use the `renderSubRow` the donor app's `DataTable` already has (rows already sorted by the server); the planned `groupBy` was not needed. It stays in `donor` (owner decision 2026-11-16: no sync to the other five apps; the accepted F-15 deviation). Print: `window.print()` with the shared print rules (as the phase-5 Survey Report). The export downloads the API file (the phase-5 export hook pattern).

### 2.4 Slices

| Slice | Contents |
|---|---|
| A | `034` + `DonorReportController` (5 actions), tests, `/donor-report`, `/top-donor-list` |
| B | `035` + `DonationReportController` (8 actions), tests, the group subtotal lines (`renderSubRow`), `/event-donation-summary`, `/organization-donation-summary`, `/family-donation-report`, `/individual-donation-report` |
| C | `036`, `037` + `FailedDonationReportController`, `GroupReportController` (5 actions), tests, `/failed-donation` by role, `/group-details-report` |

Each slice: scripts applied twice, plan read, a build with 0 warnings and 0 errors, tests, `npm run check` in `donor`. `e2e-phase6.ps1` (in `Source/Tests/E2E/Donor/phase-6-reports/`) grows with each slice and runs direct and through the gateway: each list, filter, sort, total and export (the file opens as XLSX and its row count equals `totalCount`), the 401 / 403 / 404 cases, and a checksum proving the donation tables are unchanged by the reports.

### 2.5 Optimisations

| Legacy | New |
|---|---|
| Whole sets to the browser, client DataTables or HTML tables, no paging; the DataSet returned as a JSON string | Paged, sorted and searched in SQL with the totals in the same call; typed JSON |
| Four views of `UNION ALL` over the donation tables, joined to `Event.Events`, filtered by `CASE`; member lists from a procedure into temp tables | One inline function (`fn_OrganizationDonation`, 016) seeking the indexes of 015 / 016 / 019, SARGable predicates, no temp table, no transaction |
| Per-group totals added up in the browser; repeated names blanked by `ROW_NUMBER()` | Window sums over the filtered set (`EventTotal`, `CategoryTotal`, `GroupTotal`) and one grand total |
| Export by cloning the HTML of the visible page | XLSX built on the server from the whole filtered result |

## 3. Work breakdown

- [x] Legacy re-read and design written (2026-11-19): `H_phase6_reports_recheck.md`, sections 1.1 and 2, `API-CONTRACT.md` draft
- [x] Owner answered Q1 and Q2 (2026-11-19, "do as legacy")
- [x] Owner gives the GO (2026-11-19)
- [x] Database: `034` to `037` applied twice, exit 0, and `038` (the group-count scope fix from the security review) twice, exit 0; plan read on real rows (`SET STATISTICS IO`); the 100,000-row check **Waived by the owner**
- [x] Backend, tests, build 0 / 0 (Donor API 1046, Application 573)
- [x] End to end: `e2e-phase6.ps1` direct and through the gateway (18 / 19, E6-15 Not Run); regressions of phases 0 to 5 through the gateway pass
- [x] Frontend: the pages of the phase in the `donor` app, `npm run check` (exit 0); headless Chrome 11 / 11
- [x] Notes in both places, `MAPPING.md`, `LOG.md`, `API-CONTRACT.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above: scripts applied twice; build 0 warnings and 0 errors; all tests pass; `e2e-phase6.ps1` passes direct and through the gateway; `npm run check` passes in `donor`; every report's export matches its list (row count and totals); D-A.33 closed as built by phase 3; D-A.45 Dropped (owner Q1: not in the legacy); the notes updated in both places. The 100,000-row plan check is **Waived** by the owner (all phases). The owner's click-through stays `Not Run` until the owner runs it.
