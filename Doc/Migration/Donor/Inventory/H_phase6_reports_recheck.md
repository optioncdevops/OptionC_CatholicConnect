# Donor phase 6 "Reports" - legacy analysis (facts only)

Date 2026-11-19. Read only: nothing in the legacy source or in any database was changed (SELECT, OBJECT_DEFINITION, sys.* and INFORMATION_SCHEMA only).
Sources:
- `LEG` = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`. `MVC` = `LEG\ECOSystem`, `AREA` = `MVC\Areas\DonorManagement`, `API` = `LEG\ECOSystem.API`, `JS` = `MVC\wwwroot\assets\js\scripts\pages`, `FW` = `LEG\ECOSystem.Framework`.
- `DB` = `optionccom_ed` on the dev server. The definitions of the 10 report procedures, the helper `Donor.GetDonorsByOrganization` and the 4 legacy donation views listed in 6.3 were dumped with OBJECT_DEFINITION and read.
- API routes are constants in `API\Models\DMS_CommonVariables.cs` class `DMS_Routings` (reports: lines 269-286; failed donations of the donor: 323; Top Donor: 405). `DMS_ReportController` carries `[Authorize]` (JWT, name claim only) and `[EnableCors("AllowOrigin")]` (`DMS_ReportController.cs` 19-20); `GetTopDonorDetails` is in `DMS_LogInController` (388-409, `[Authorize]` at 34). **The MVC `ReportsController` and `DonorDetailsController` carry no `[Authorize]`** (`AREA\Controllers\ReportsController.cs` 12-15, `DonorDetailsController.cs` 31): the report pages are anonymous shells; their data needs the JWT read from hidden inputs of the layout.
- MVC page routes: `FW\CommonURLRouting.cs` (`TopDonorList` 88, `DonationSummary` 115, `OrganizationDonationSummary` 116, `FamilyDonation` 117, `IndividualDonation` 118, `DonorFailedDonation` 140, `DonorReport` 149, `FailedDonation` 150, `GroupDetailsReport` 159). Admin menu: `MVC\Views\Shared\_LayoutMenu.cshtml` 138-166 (Reports group); Donor menu 220 (`donor-failed-donation`).
- Every route literal of the report pages was extracted with a search of the views (`AREA\Views\Reports\*.cshtml`, `AREA\Views\DonorDetails\TopDonorList.cshtml`, `AREA\Views\EndUser\Faileddonation.cshtml`) and their scripts (`report-individual-donor-list.js`, `report-event-donation-summary.js`, `report-org-donation-summary.js`, `report-family-donation.js`, `report-individual-donation.js`, `groupdonor-report.js`, `MVC\wwwroot\assets\js\Exports.js`); the result is 6.1.
- No personal data is copied here: counts and organisation ids only.

---

## 0. What earlier phases already built (reuse, do not rebuild)

Scripts `Source/Database/Optionccom_ed/001..033` (all applied). Detail: `G_phase5_feedback_surveys_recheck.md`, `.claude/architecture/Donor/objects.md`, `endpoints.md`.

| Object | Script / place | Use in phase 6 |
|---|---|---|
| `Donor.Menu_List` | 003 | Admin rows already seeded under 213 Reports: 214 Donor List `/donor-report`, 215 Donation By Individual `/individual-donation-report`, 216 Donation By Family `/family-donation-report`, 217 Donor Groups `/group-details-report`, 218 Event Based Donation `/event-donation-summary`, 219 Failed Donation `/failed-donation`, 220 Organization Based Donation `/organization-donation-summary` (legacy route `org-donation-summary`), 221 Giving Tree (phase 4), 222 Survey Report (phase 5). **Admin 219 and Donor 315 share `/failed-donation`** (phase 3 page; an Admin gets a 403 alert today, phase-3 SUMMARY). No row for Top Donor List (the legacy had none, 1.1). Today 214 to 220 show "Coming Soon" |
| `Donor.fn_OrganizationDonation(@OrgId)` | 016 | Every counted donation of an organisation (paid online donation of an event of the organisation or `DonateToOrgId`, cash header, gift line, approved cheque) with SourceId, DonorId, DonorTypeId, GroupId, EventId, IsOrgDonation, CategoryId, DonatedOn, DonationTypeId (1 cash, 2 gift, 3 cheque, 4 credit card, 5 eCheck), IsInKind, ItemId, GiftType, Quantity, Amount. **The single source of the donation reports** (replaces the legacy views of 6.3) |
| `Donor.fn_OrganizationMember(@OrgId)` | 009 | One membership per user of the organisation (home row wins; RoleId, IsDMSAccess, IsDeleted, MemberSince, IsHome): the Donor List rows |
| `Donor.usp_Donation_Manage` 2 to 7 + `/donations`, `/donations/donor` | 016, phase 2 | Donation Details lists (same filters as the Event Based report: event status shown 1 to 4, donor type, donor / group, event, dates) and the single donor donations page (`state: { donorId }`): the Top Donor "View" target (legacy `single-donations?DonorId=`) |
| `Donor.usp_Giving_Manage` 8 + `/failed-donation` (Donor) | 021, phase 3 | **The donor's own Failed Donations page already exists** (D-A.33's legacy page `donor-failed-donation`): tabs Online Donations (own status-2 donations with `FailedReason`, `FailedOn`) and In-Hand Checks (own rejected cheques), paged, Total. Phase 3 moved "the Admin failed-donation report" to this phase (phase-3 `PHASE.md` 1.1) |
| Pickers | phases 1, 2 | `Lookup/GetStates` (states), `Event/GetPicker` (events of the organisation), `Category/GetPicker` (the organisation's categories + the global one), `InHand/GetFormData` (donors, groups with IsFamilyGroup, events, categories of the organisation) |
| `Donor.Event` (StatusId 1 Planning, 2 Active, 3 Completed, 4 Suspended; shown status: Active past its end date = Completed) | 013 | Event names and the Event Status filter (legacy `Event.Events` / `EMS.Status`) |
| Group scope of phase 1 (`usp_Donor_Manage` 9): `Donor.GroupsDetails` of the organisation (`OrgId`), not deleted, not OptionC | 010, 012 | The groups of the Donor Groups and Donation By Family reports |
| `IExcelWorkbookService` (BSoft.XlsxForge, decision EV11 / D11) | phase 1; phase 5 `SurveyReport/Export` | Server XLSX export of every report (D-B.28, D-A.46) |
| Print | phase 5 Survey Report (`window.print()`), `PrintableTable` (shared) | The browser prints the report as shown (legacy `Exports(title, 1, ...)`) |

**Not built anywhere yet**: any Admin report of phase 6 (Donor List, Top Donor List, Event / Organization / Family / Individual donations, the Admin Failed Donations report, Donor Groups).

---

## 1. Items

### 1.1 D-A.21 Top Donor List (`top-donor-list`, Admin)

**Screen** `AREA\Views\DonorDetails\TopDonorList.cshtml` (195 lines; route `top-donor-list`, `DonorDetailsController.TopDonorList` 843-847, no `[Authorize]`; heading "Top Donor Details", 50). **No menu row**: reached only from the Admin dashboard "View More" link (`MVC\Views\Login\AdminDashboard.cshtml` 447).

| Column | Source |
|---|---|
| Action | eye icon -> `/single-donations?DonorId={id}` (single donor donations, phase 2 `/donations/donor`) |
| Donor Name | "Last, First" (first name only when no last name) |
| Phone Number | `(xxx) xxx-xxxx` when 10 digits |
| Email | |
| Estimated Gifts Value | `giftAmount` (right aligned, currency) |
| Funds Raised | `amount` (right aligned, currency) |

- No filter, no export, no total. Client DataTable: page length 25 (25 / 50 / 75 / All), **default order column 1 (Donor Name) ascending**, scrollY 350px, client search. Rows whose e-mail is empty are skipped by the script (`if (data[i]["email"] != '')`, 114). Empty -> "No data available in table".
- API `GET get-top-donor-details?OrgId` (`DMS_LogInController.GetTopDonorDetails` 388-409) -> `Donor.GetTopDonorDetails` (DataTable, any error swallowed and an empty result returned).
- **Procedure** `Donor.GetTopDonorDetails @OrgId`: from the view `Donor.OverAllDonations` LEFT JOIN `Event.Events`, `dbo.UserDetails`; organisation by `CASE` (event donation: `Events.OrganizationID = @OrgId`; organisation donation: `OrganizationId = @OrgId`); counted rows by `CASE` (online: `PaymentStatusId = 3`; in hand: cheque only when `ChequeStatus = 1`, cash and gifts always); `Amount = SUM(OnlineAmount + InHandAmount + ChequeAmount)`, `giftAmount = SUM(GiftEstimatedAmount)`; grouped per donor; `ORDER BY SUM(OnlineAmount + GiftEstimatedAmount + InHandAmount + ChequeAmount) DESC` (re-sorted by name in the browser). Every donor of the organisation, not a "top N".
- Data (2026-11-19): 664 `Donor.Donations` (44 Funded), 81 in-hand headers (46 cash, 20 gift headers with 27 lines, 15 cheques: 9 Submitted, 6 Approved, 0 Rejected). Organisation 1030 holds 271 of the online donations.

### 1.2 D-B.21 Donor List report (`donor-report`, Admin, menu 214)

**Screen** `AREA\Views\Reports\DonorReport.cshtml` (265 lines; heading "Donor List"), JS `JS\report-individual-donor-list.js` (446 lines).

| Filter | Control | Values / rule | Source |
|---|---|---|---|
| Choose Filters | multi-select `DynamicFilters`, all 6 pre-selected: 3 Date, 6 Donor Age, 5 Donated Events Count, 1 Donor State, 2 Donor Status, 7 Fund Donated | a de-selected filter hides its control and empties it (the value falls back to "all"); nothing selected -> warning "Please select any controls " (title "Donor List") | static |
| Donor State | `ddlstate` | All (-1) + states | `getdonor-report` `Onlyfilters=1` Table (all `dbo.States_Full` rows, 69) |
| Donor Status | `ddlstatus` | 0 Active (first), 1 Inactive | static (membership `IsDeleted`) |
| Start Date / End Date | pickers, default today | start > end -> "End Date can not be less than Start Date." | client |
| Donated Events Count | `ddleventscount` | All (`-1,-1`), then blocks of 5 ("1 to 5", "6 to 10", ...) up to the organisation's event count | `Onlyfilters=1` Table1 `EventsCount` (count of the organisation's events) |
| Donor's Association | `ddldonorage` (tooltip "Donor's association with the organization") | All (-1), Below 1 year (0), 1..n "year" | Table1 `YearCount` (years since the earliest `JoinedDate` of a home user) |
| Funds Donated | `ddldonatedfund` | All (`-1,-1`), ranges of 100 up to 1,000, of 1,000 up to 10,000, then of 10,000, up to the largest donor total | Table1 `MaxAmountDonated` |
| Button | Run Report (`BindDonorList()`); export icons Print / Excel / Word (`Exports('DonorList', 1|2|3, ...)`, view 168-170) | | |

- **Grid** `#tblIDonorList` (13 columns): Donor Name (suffix " * " when `IsOptionCUser = 1`), Gender (1 Male, 2 Female, else Others; empty -> Male), Email, Phone Number, Address (`PhysicalAddress1`), City, State, Zip Code, Invited On (`DonorJoinedOn`), Group Associated (`GroupCount`), Donated Events (`DonatedEventCount`), Associated (`DonorAge` "N year" or "Below 1 year"), Funds Donated (`DonatedAmount`). Client DataTable, page length 25, sort column 0 ascending, client search; no total.
- **API** `GET getdonor-report` (`DMS_ReportController.GetDonorReport`): `OrganizationId, StateId, Status, EventsRange ("a,b"), FundDonatedRange ("a,b"), DonorAgeRange, StartDate, EndDate, Onlyfilters`; ranges split on "," and 0 -> -1; dates typed `Date`; returns the DataSet serialised to a JSON **string** (parsed again by the page).
- **Procedure** `Donor.ReportDonorList` (164 lines; runs in `BEGIN TRANSACTION` / `COMMIT` although it only reads; the CATCH prints '..' and rolls back, returning nothing):
  - members (#DonorList): home users of the organisation (`UserDetails.OrgId`) and `Ref_DonorDetails` rows of it, role not 1, `IsDMSAccess = 1`, `IsDeleted = @DonorStatus` (Status -1: any); an OptionC user only when he has a row in `OverAllDonations`; join date = `UserDetails.CreatedDate` (home) or `Ref_DonorDetails.InvitedOn` (Ref).
  - Group count: joined (`StatusId 2`), not exited, not deleted memberships of not-deleted groups (any organisation's group).
  - Donated event count: distinct events of `OverAllDonations` of the organisation's events (any payment status, rejected cheques included).
  - Donated amount: `OrganizationFundedDonations` (organisation donations: online paid, cash, approved cheques; gifts excluded) + `EventFundedDonations` (event donations: online paid, cash, **gifts by estimate**, approved cheques).
  - Association: `YEAR(GETDATE()) - YEAR(join date)` (calendar years, not completed years).
  - Filters by `CASE` (not SARGable); state on `PhysicalState`; dates on the join date; `ORDER BY FirstName`.
  - `Onlyfilters = 1`: `SELECT * FROM dbo.States_Full` and one row (EventsCount, MaxAmountDonated (largest donor total of paid online + cash + approved cheques), YearCount, today as default dates).
- **Unused** `report-individual-donor-list` -> `Donor.Report_GetDonorList` (older version; no UI caller).

### 1.3 D-B.22 Event Based Donation (`event-donation-summary`, Admin, menu 218)

**Screen** `AREA\Views\Reports\EventDonationSummary.cshtml` (272 lines; heading "Event Based Donation"), JS `JS\report-event-donation-summary.js` (974 lines). The static legacy menu linked the non-existing `donation-summary`.

| Filter | Control | Values |
|---|---|---|
| Tabs | Cash/Online Transfers (FilterId 1), Gifts (FilterId 2) | session value `DonationType` |
| Choose Filters | multi-select: 5 Date, 3 Donor Type, 4 Events, 1 Event Status (all pre-selected) | as 1.2; warning "Please select any controls " (title "Event Based Donation") |
| Event Status | `ddleventstatus` | All + `EMS.Status` rows (stored event statuses) |
| Donor Type | `ddldonortype` | 2 Group, 1 Individual (default 1) |
| Events | `ddlevents` | All + the organisation's fund-raising events (filtered by the status) |
| Start / End Date | pickers | today (server `Defaultstartdate` / `Defaultenddate`); start > end -> "End Date can not be less than Start Date." (title "Event Details") |
| Button | Run Report; export Print / Excel / Word ("EventDonations", view 166-168) | |

- **Output** grouped by event: a heading per event (event name), one table per event with a total row ("Grand Total"; gifts "Estimated Grand Total"); "No data available in table" per empty event. Cash columns: Donor Name (hidden in group mode), Email, Phone Number, Donated As (By Cash, By Check, By CC, By eCheck), Donated On, Amount. Gift columns: Donor Name, Email, Phone Number, Is Inkind, Gift Type, Donated On, Gift Quantity, Amount. **Group mode** (Donor Type 2): an accordion per event with a sub-table per group (Table2), Group Name and the member's Donor Name.
- **API** `GET getdonation-summary-report` (`GetEventDonationSummary`): `OrganizationId, FilterId, EventId, EventStatus, DonorType, StartDate, EndDate, Onlyfilters`.
- **Procedure** `Donor.ReportEventDonationSummary` (201 lines):
  - **first statement `EXEC [EMS].[AutoEventCompleted]`**: every run of the report (a read) writes event statuses.
  - `Onlyfilters = 1`: events of the organisation (`Event.Events`, fund-raising), `EMS.Status` list, today's dates.
  - donors = `Donor.GetDonorsByOrganization @OrgId, 1` (members, deleted ones included); cash rows from `Donor.EventFundedDonations` of those donors (**any organisation's events**; the page renders only the organisation's events); gift rows from `Donor.InKindDonations` (`DonationType 2`, `DonorTypeId = @DonorType`); donations of non-members to the organisation's events are missing.
  - names repeated rows blanked with `ROW_NUMBER() ... row_num = 1`; filters by `CASE`; dates compared to `date` values converted from text; the `@IsCoOrdinator` / `@CoOrdinatorUserId` parameters are never sent (EMS coordinators).
  - Table1 events (by the status when > 0), Table2 the groups that donated (group mode).

### 1.4 D-B.23 Organization Based Donation (`org-donation-summary`, Admin, menu 220 `/organization-donation-summary`)

**Screen** `AREA\Views\Reports\OrganizationDonationSummary.cshtml` (219 lines; heading "Organization Based Donation"), JS `JS\report-org-donation-summary.js` (761 lines).

| Filter | Control | Values |
|---|---|---|
| Tabs | Cash/Online Transfers (1), Gifts (2) | |
| Category | `ddlcategoryId` | All (-1) + the organisation's categories and the global one (`OrgId IN (@OrgId, -1)`); a second hidden "Category" select is commented out |
| Donor Type | `ddldonortype` | 2 Group, 1 Individual (default 1) |
| Start / End Date | pickers | today (server `DefaultStartDate` / `DefaultEndDate`); start > end -> "End Date can not be less than Start Date." (title "Organization Donation Summary") |
| Button | Run Report; export Print / Excel / Word ("OrganizationDonation", 129-131) | |

- **Output**: cash columns Category Name, Donor Name, Email, Phone Number, Donated As, Donated On, Amount, footer "Grand Total:"; gift columns Category Name, Donor Name, Email, Phone Number, Donation On, Gift Type, Gift Quantity, Amount, footer "Estimated Grand Total:"; group mode: accordions per category and group. Empty -> "No data available" with an image.
- **API** `GET get-orgdonation-summary-report`: `OrganizationId, FilterId, DonorType, StartDate, EndDate, CategoryId`.
- **Procedure** `Donor.ReportOrgDonationSummary` (177 lines): cash from `Donor.OrganizationFundedDonations` (`OrgId = @OrgId`, `DonorTypeId = @DonorType`), **dates compared with the raw `@StartDate` / `@EndDate`** (the computed defaults are not used in the cash branch); gifts from `InKindOrCashInHand` + `Ref_InKindOrGiftDetails` + category (`IsOrgDonation = 1`, `GiftType <> ''`), dates on `ReceivedOn`; group mode reads **every group of every organisation** into #GroupList (then joined to the rows); returns the default dates, the categories, the groups.

### 1.5 D-B.24 Donation by Family and Donation by Individuals (`family-donation-report` menu 216, `individual-donation-report` menu 215, Admin)

**Screens** `AREA\Views\Reports\FamilyDonation.cshtml` (193 lines; heading "Donation by Family"), `IndividualDonation.cshtml` (196; "Donation by Individuals"); JS `report-family-donation.js` (148), `report-individual-donation.js` (152). Both: note "The rows highlighted in pink refers to the Organization donations."; tabs Cash / Gifts; Start / End Date (today); Run Report; export Print / Excel / Word ("FamilyDonation" / "IndividualDonation").

| Report | Picker | Cash columns | Gift columns | Footer |
|---|---|---|---|---|
| Family | Family Group (`ddlfamilygroupId`): family groups with a member among the organisation's donors (any organisation's group); none chosen -> the first one | Family Member Name, Relation Name, Email, Phone Number, Event Name (category name for an organisation donation), Donated As, Donated On, Amount | Family Member Name, Relation Name, Email, Phone Number, Event Name, Donation On, Gift Type, Gift Quantity, Amount | "Grand Total" / "Estimated Grand Total" |
| Individual | Donor (`ddldonorId`): the organisation's members (deleted included), by name; none chosen -> the first one | Donor Name, Email, Phone Number, Event Name, Group Name, Donated As, Donated On, Amount | Donor Name, Email, Phone Number, Event Name, Group Name, Donation On, Gift Type, Gift Quantity, Amount | same |

- **API** `GET get-familydonation-report` (`OrganizationId, FilterId, FamilyGroupId, StartDate, EndDate`), `GET get-individualdonation-report` (`OrganizationId, FilterId, DonorId, StartDate, EndDate`).
- **`Donor.ReportFamilyDonation`** (103 lines): members of the group (every member row, any status) with their `RelationType` (`dbo.RelationTypes`); cash = `EventFundedDonations` with `GroupId = group` and `DonorTypeId 2` (**any organisation's events**) + `OrganizationFundedDonations` with `GroupId = group` (**any organisation**, the category as "event"); gifts = `InKindDonations` `DonationType 2`, `DonatedByGroup = group` (**any organisation**); dates on the donation date; names `"Last, First"` in cash, `"Last ,First"` in gifts.
- **`Donor.ReportIndividualDonation`** (136 lines): cash = `EventFundedDonations` of the donor on the organisation's events + `OrganizationFundedDonations` of the donor to the organisation; **FilterId 3** = failed online donations of the donor (no UI caller: the page sends 1 or 2); gifts = `InKindDonations` `DonationType 2` of the donor (**any organisation**).

### 1.6 D-B.25 Failed Donations report (`failed-donation`, Admin, menu 219) and D-A.33 (`donor-failed-donation`, Donor)

**Admin screen** `AREA\Views\Reports\FailedDonation.cshtml` (361 lines, script inline; heading "Failed Donations"; note "The rows highlighted in pink refers to the Organization donations."). Tabs "Online Donations" and "Check Donations" (the check tab is marked active, then the script clicks Online); Start / End Date (today); each tab has its own Run Report; start > end -> "End Date can not be less than Start Date." (title "Failed Donations"). `Exports.js` is loaded and the content is wrapped in `#export-content`, but **no export icon is rendered**.

| Tab | API | Columns | Footer |
|---|---|---|---|
| Online Donations | `GET get-faileddonation-report` (`OrganizationId, StartDate, EndDate`) -> `Donor.FailedOnlineDonations` | Donor Name, Email, Phone Number, Event Name (category for an organisation donation), Group Name, Donated On, Payment Type, Payment Status, Amount | "Grand Total" |
| Check Donations | `GET get-failed-cheque` (`OrgId, StartDate, EndDate` as varchar; ActionId 2 hard-coded) -> `Donor.FetchAllFailedTransactions` 2 | Donor Name, Email, Phone Number, Event Name (or Category Name), Group Name, Donated On (`SubmittedOn`), Rejected Reason, Amount (`ChequeAmount`); Payment Type / Status columns commented out | "Grand Total" |

- Rows with `IsOrgDonation = 1` get a pink background.
- **`Donor.FailedOnlineDonations`** (60 lines): donors = members of the organisation (`GetDonorsByOrganization`, deleted included); rows of `Donor.Donations` of those donors, an event of the organisation or `DonateToOrgId`, **`PaymentStatusId NOT IN (3, 7)` and `IsTransactionCompleted = 1`** (every completed transaction that is neither Funded nor Pending), `TransactionOn` in the dates; Payment Status text by `CASE` (0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal, 6 Disputed, else "on Reserve"); amount typed `decimal(8,2)` (overflows above 999,999.99).
- **`Donor.FetchAllFailedTransactions` 2** (38 lines): in-hand cheques of the organisation with `IsChequeStatus = 2`, **filtered on `ChequeDate`** while the page shows `SubmittedOn`.
- Data (2026-11-19): the legacy online rule matches **156** donations (152 status 0 "New" with `IsTransactionCompleted = 1`, 4 status 2 "Rejected"); `FailedOn` is set on none (phase 3 column, new rejections only); rejected cheques: 0; `ACH.FailedTransactionInfo` 26 rows (not linked, phase 3 Q11).
- **D-A.33, the donor's own page** (`AREA\Views\EndUser\Faileddonation.cshtml`, route `donor-failed-donation`, Donor menu "My Activities", `_LayoutMenu.cshtml` 220): tabs Online (Event Name, Donation Category, Reference Id, Failed Reason, Failed Date, Amount) and In-Hand (Event Name, Donation Category, Check Date, Check Number, Reason, Check Amount); API `FetchAllFailedDonations` -> `Donor.FetchAllFailedTransactions` 1 (by the donor's `MM_UserId` in `ACH.FailedTransactionInfo`). `Exports.js` is loaded, **no export icon is rendered** (the "print/Excel/Word" of the mapping text is not reachable). **Built in phase 3** as `/failed-donation` (Donor 315; `Giving/GetFailedDonations`, `usp_Giving_Manage` 8; owner Q11: status 2 + `FailedReason` / `FailedOn`, rejected cheques).

### 1.7 D-B.27 Donor Groups (`group-details-report`, Admin, menu 217)

**Screen** `AREA\Views\Reports\GroupDetailsReport.cshtml` (410 lines, script inline; heading "Donor Groups"; its `Layout` line is commented out, so `_ViewStart` picks the session layout). Filter Group (`ddlGroupdetails`: "All" (-1), optgroups "Family Groups" / "Friends Groups"; change reloads). Export Print / Excel / Word ("DonorGroups", 102-104).

- **Grid** `#tblGroupDetails`: sub-header rows "Family Groups" and "Friends Groups", then per group: Group Name, Group Purpose ("-" when NULL), Active Members, InActive Members (a Total Members column and a "View Group Members" icon are commented out; `groupdonor-report.js` `GetGroupMembersList` modal unreachable). No paging, sorting or total. Empty -> "No data available in table".
- **API** `GET getgroupreport-details` (`GroupId, OrganizationId`) -> `Donor.GetGroupReport` (56 lines): groups = not-deleted groups **with a member among the organisation's donors** (`GetDonorsByOrganization`), any organisation's group; Active = members `StatusId 2`, not exited, not deleted, `DonorId <> 0`; InActive = members `StatusId <> 2`, not deleted, `DonorId <> 0` (invited, rejected, exited, removed); Table = the picker, Table1 = the rows (all or one group).
- `TempData["ToastrMessage"]` block `if ("@TempData[...]" != null) ShowToastr(@Html.Raw(...))` (178) is a JavaScript syntax error when no toast is set.
- Data (2026-11-19): 24 groups (17 live family, 5 live friends, 2 deleted) in 11 organisations (at most 7 in one); 59 member rows (status 1: 24, 2: 30, 3: 1, 4: 2, 5: 2).

### 1.8 D-B.28 / D-A.46 Export (all reports)

`MVC\wwwroot\assets\js\Exports.js` (110 lines), `page.Exports(title, type, IsLandscape, paging)`: clones `#ExportHtml` / `#export-content`, removes `noprint` and `dataTables_*` parts; type 1 Print (a new window with the HTML, `window.open`, 54-58), 2 Excel (`data:application/vnd.ms-excel;base64,` of an HTML table, file name = title without extension, 63-), 3 Word (`data:application/vnd.ms-word`, `.doc`, 96). `paging = 0` on every call: the grid is not expanded, so a DataTables grid prints / exports only the page shown. No server export, no PDF anywhere in the reports (the only server Excel of the legacy is the import template, GemBox).

### 1.9 D-A.45 Receipts and tax statements

Not found: no receipt, tax statement or PDF generator in the Donor area or the `DMS_*` API controllers (file search for "receipt", "tax statement": no match), and none in the database (`sys.sql_modules` searched for `Receipt`, `TaxStatement`, `Tax Statement`, `TaxReceipt`: the only match is the new `Donor.usp_Commitment_Manage` of phase 2, whose "receipt" is the receipt of a pledged in-kind item). Already `Deferred` in `MAPPING.md`.

### 1.10 Reports in the menu or the code but not in the phase-6 items

| Item | Evidence | Where |
|---|---|---|
| `survey-report`, `default-survey-report` | menu Admin 222, SuperAdmin 108 | built in phase 5 (D-B.15, D-B.17) |
| `the-giving-tree`, `new-tree-view` (`get-donation-treeview`, `get-giving-tree`, `get-event-donors`) | menu Admin 221 | phase 4 (D-B.26: `/giving-tree`, the-giving-tree dropped) |
| `donation-list-report`, `organization-details-report` | actions without a view | D-B.39 Dropped |
| `donation-summary` | static menu link to a missing route | the real page is `event-donation-summary` (1.3) |
| `report-individual-donor-list` -> `Donor.Report_GetDonorList` | no UI caller | Drop (1.2) |
| `ReportIndividualDonation` FilterId 3 (failed online of one donor) | no UI caller | Drop (1.5) |
| Admin dashboard top donors grid | `AdminDashboard.cshtml` | phase 7 (D-A.16); its "View More" opens 1.1 |

---

## 2. Tables

Notation as the G file. Rows from `COUNT(*)` on 2026-11-19. Every table below is a legacy table already reused (and indexed) by phases 1 to 3; phase 6 only reads.

| Table (rows) | Phase-6 role | Indexes already there |
|---|---|---|
| `Donor.Donations` (664; status 0: 168, 2: 4, 3: 44, 4: 53, 7: 395; `IsTransactionCompleted = 1`: 195) | online donations, failed online | `IX_Donations_EventId_PaymentStatusId` INCLUDE (DonorId, DonorTypeId, DonatedBy, Amount, TransactionOn), `IX_Donations_DonateToOrgId_PaymentStatusId` INCLUDE (+ EventId, OrgDonationCategoryId), `IX_Donations_DonorId_PaymentStatusId`, `IX_Donations_DonatedBy_DonorTypeId` |
| `Donor.InKindOrCashInHand` (81: cash 46, gift 20, cheque 15; organisation donations 8) | in-hand cash, gifts, cheques | `IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn` INCLUDE (DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, IsOrgDonation, OrgDonationCategoryId, IsInkindEvent), `_DonatedDonorId`, `_DonatedByGroup` |
| `Donor.Ref_InHandCashDetails` (46), `Donor.Ref_InKindOrGiftDetails` (27), `Donor.Ref_InHandChequeDetails` (15; 0 rejected) | amounts, gift lines, cheque status and reason | the `Ref_InHandId` indexes of 015 |
| `Donor.GroupsDetails` (24), `Donor.DonorGroupMembers` (59) | Donor Groups, Donation By Family | `IX_GroupsDetails_OrgId_IsDeleted`, `IX_DonorGroupMembers_GroupId_StatusId`, `IX_DonorGroupMembers_DonorId_StatusId` |
| `dbo.UserDetails` (576), `Donor.Ref_DonorDetails` (566) | members, names, address, gender | `IX_UserDetails_OrgId_LastName`, `IX_Ref_DonorDetails_OrgId_DonorId`, `IX_Ref_DonorDetails_DonorId` |
| `Donor.Event` (72), `Donor.OrgDonationPurposeCategory` (51, 1 global `OrgId -1`), `Donor.EventItem`, `dbo.RelationTypes`, `dbo.States_Full` (69) | names, categories, item names, relations, states | primary keys, `IX_Event_OrgId_IsDeleted_StartDate` |
| Legacy readers replaced | `Event.Events`, `Event.InKindRequests`, `EMS.Status`, the views of 6.3 | replaced by `Donor.Event`, `Donor.EventItem`, the shown status of 013, `Donor.fn_OrganizationDonation` (016) |

---

## 3. Defects and security holes

| # | Finding (evidence) |
|---|---|
| 1 | The organisation comes from the request on every report route (`OrganizationId` / `OrgId` query values of RP6 to RP13 and `get-top-donor-details`): any signed-in user (a Donor too: no role check, JWT with the name claim only) reads any organisation's donors, e-mails, phone numbers, addresses and amounts |
| 2 | Anonymous MVC page shells (`ReportsController`, `DonorDetailsController` without `[Authorize]`); the token and API URL are read from hidden inputs of the layout |
| 3 | A read changes data: `ReportEventDonationSummary` starts with `EXEC [EMS].[AutoEventCompleted]` (event statuses written on every report run); `ReportDonorList` wraps its reads in a transaction whose CATCH swallows the error |
| 4 | Cross-organisation rows: Donation by Family (cash, organisation donations and gifts of the group to **any** organisation), Donation by Individuals (gifts to any organisation), Event Based (donations of the members to any organisation's events fetched, filtered only by the rendering), Organization Based group mode (every group of every organisation read), Donor Groups and the family picker (groups of other organisations listed when one member belongs to this one) |
| 5 | Missing rows: Event Based and Failed Donations count only donations of current members (`GetDonorsByOrganization`), so a donation to the organisation's event by a non-member (or by a member who left before the legacy join rows) is missing; Top Donor hides donors without an e-mail (`TopDonorList.cshtml` 114) |
| 6 | Inconsistent amounts: Donor List "Funds Donated" includes gift estimates of event donations but not of organisation donations; "Donated Events" counts events of every donation whatever its status (pending, rejected) while the amount counts only paid ones; Top Donor sorts by funds + gifts while showing them apart; the Admin dashboard and Top Donor use different procedures |
| 7 | Date defects: Organization Based cash compares the raw `@StartDate` / `@EndDate` (the defaults computed for an empty date are ignored); failed cheques are filtered on `ChequeDate` while the page shows `SubmittedOn`; dates travel as `mm/dd/yyyy` text and are formatted in SQL (`CONVERT(..., 101)`); `GETDATE()` server time; Association = difference of calendar years (a donor who joined in December counts one year in January) |
| 8 | Report filters by `CASE` (not SARGable), temp tables, `SELECT *`, no paging anywhere (whole sets to the browser, then client DataTables or HTML tables); the API returns the DataSet as a JSON string parsed twice |
| 9 | Stored XSS: every name, e-mail, event, category, group, purpose, gift type and reason is concatenated into HTML unencoded (all report scripts and the inline scripts of `FailedDonation.cshtml`, `GroupDetailsReport.cshtml`, `TopDonorList.cshtml`) |
| 10 | Export: "Excel" is an HTML table sent as `application/vnd.ms-excel` without a file extension; Word is HTML as `.doc`; `paging = 0` exports only the visible page of a paged grid; the Failed Donations pages load the export script but render no icon |
| 11 | Name formatting: `LastName <> null` (always unknown) in the "Last, First" rule; `"Last ,First"` in the gift branches; repeated names blanked by `ROW_NUMBER() = 1` (an export loses the name of every following row) |
| 12 | `decimal(8,2)` for failed online amounts (overflow above 999,999.99); Payment Status "on Reserve" for unknown codes (7 Pending is excluded, so it never shows) |
| 13 | Donor List: the "Choose Filters" de-selection empties a control but the Donor Status value then falls back to -1 (any), so "all statuses" is reachable only by removing the filter; the donor-age option of a re-selected year is written with the value "N year" (`report-individual-donor-list.js`), which the API reads as 0 (Below 1 year) |
| 14 | Group report: a JavaScript syntax error from the `TempData` toast block (`GroupDetailsReport.cshtml` 178); the members modal unreachable (icon commented out) |
| 15 | Dead code: `report-individual-donor-list` / `Donor.Report_GetDonorList` and `ReportIndividualDonation` FilterId 3 have no caller; `@IsCoOrdinator` / `@CoOrdinatorUserId` never sent |
| 16 | Message texts with mixed case and typos: "Please select any controls ", "End Date can not be less than Start Date.", the toast title "Event Details" on the Event Based page and "Organization Donation Summary" / "Family Donation" / "Individual Donation" titles that do not match the page headings |

---

## 4. Out of scope or dead (with evidence)

| Item | Evidence | Disposition |
|---|---|---|
| `report-individual-donor-list`, `Donor.Report_GetDonorList` | no UI caller (1.2) | Drop |
| `ReportIndividualDonation` FilterId 3 | no UI caller (1.5) | Drop |
| Word export (type 3) | HTML as `.doc` (1.8) | Drop (D-B.28: XLSX on the server + Print) |
| `donation-list-report`, `organization-details-report`, `donation-summary` | no view / missing route | already Dropped (D-B.39) |
| `[EMS].[AutoEventCompleted]` inside the Event Based report | write inside a read (defect 3) | Drop (the shown status of 013 replaces it) |
| Survey reports, giving trees | phases 5 and 4 | built there |
| Admin dashboard top donors grid | `AdminDashboard.cshtml` | phase 7 |
| `GetGroupMembersList` modal of the Donor Groups report | trigger commented out | Drop (the members are on `/donors` Group Donors, phase 1) |
| Receipts, tax statements, PDF | not in the legacy (1.9) | Deferred (owner Q1 of `PHASE.md`) |

---

## 5. Questions the legacy cannot answer (or answers in two ways)

1. **Receipts and tax statements (D-A.45)**: the legacy has none (1.9). *Recommended:* keep Deferred, outside phase 6; the owner writes the requirement (content, legal text, yearly or per gift, delivery) before go-live, and it becomes its own phase after phase 8.
2. **Which online donations does the Admin Failed Donations report list?** The legacy report lists every completed transaction that is neither Funded nor Pending (156 rows today: 152 "New", 4 "Rejected"), with a Payment Status column; the donor's own page of phase 3 (owner Q11) lists only status 2 (Rejected) with its reason. *Recommended:* the legacy rule for the Admin report (it is the legacy behaviour and the column shows the status), with the Failed Reason of phase 3 added when present.
3. **Top Donor List order**: the procedure sorts by the total given, the browser re-sorts by name (1.1). *Recommended:* follow what the user saw (Donor Name ascending by default), with Funds Raised and Estimated Gifts Value sortable; no question to the owner.
4. **Choose Filters** (Donor List, Event Based): the control only switches a filter to "All". *Recommended:* show every filter with its "All" value and optional dates (the effect of the legacy control), no question to the owner.

---

## 6. Coverage list

### 6.1 API routes in scope (legacy -> phase-6 disposition)
```
get-top-donor-details           DMS_LogIn.GetTopDonorDetails (GET)            Donor.GetTopDonorDetails                          build (DonorReport/GetTopDonors, ExportTopDonors)
getdonor-report                 DMS_Report.GetDonorReport (GET)               Donor.ReportDonorList (Onlyfilters 1 | 0)         build (DonorReport/GetFilters, GetList, Export)
report-individual-donor-list    DMS_Report.ReportGetIDonorList (GET)          Donor.Report_GetDonorList                         drop (no caller)
getdonation-summary-report      DMS_Report.GetEventDonationSummary (GET)      Donor.ReportEventDonationSummary (Onlyfilters)    build (DonationReport/GetEventBased, ExportEventBased; pickers reused)
get-orgdonation-summary-report  DMS_Report.GetOrgDonationSummary (GET)        Donor.ReportOrgDonationSummary                    build (DonationReport/GetOrganizationBased, ExportOrganizationBased)
get-familydonation-report       DMS_Report.GetFamilyDonation (GET)            Donor.ReportFamilyDonation                        build (DonationReport/GetFamily, ExportFamily)
get-individualdonation-report   DMS_Report.GetIndividualDonation (GET)        Donor.ReportIndividualDonation (FilterId 1, 2)    build (DonationReport/GetIndividual, ExportIndividual); FilterId 3 drop
get-faileddonation-report       DMS_Report.GetFailedDonation (GET)            Donor.FailedOnlineDonations                       build (FailedDonationReport/GetList listKind 1, Export)
get-failed-cheque               DMS_Report.GetFailedCheque (GET)              Donor.FetchAllFailedTransactions (2)              build (FailedDonationReport/GetList listKind 2, Export)
getgroupreport-details          DMS_Report.GetGroupReport (GET)               Donor.GetGroupReport                              build (GroupReport/GetGroups, GetList, Export)
FetchAllFailedDonations         DMS_MyActivities (GET)                        Donor.FetchAllFailedTransactions (1)              built in phase 3 (Giving/GetFailedDonations)
Phase 4 (built): get-donation-treeview, get-event-donors, get-giving-tree. Phase 5 (built): fetch-survey-report, fetch-default-survey-report, fetch-options-values.
```
Count: 10 JWT API routes in scope (8 built here, 1 dropped, 1 built in phase 3) + 6 report routes built in phases 4 and 5.

### 6.2 MVC page routes in scope
```
top-donor-list (DonorDetails/TopDonorList, no menu)          (Admin)   build at /top-donor-list (no menu row; the phase-7 dashboard "View More" links it)
donor-report (DonorReport)                       menu 214    (Admin)   build at /donor-report
event-donation-summary (EventDonationSummary)    menu 218    (Admin)   build at /event-donation-summary
org-donation-summary (OrganizationDonationSummary) menu 220  (Admin)   build at /organization-donation-summary (the seeded path of 003)
family-donation-report (FamilyDonation)          menu 216    (Admin)   build at /family-donation-report
individual-donation-report (IndividualDonation)  menu 215    (Admin)   build at /individual-donation-report
failed-donation (FailedDonation)                 menu 219    (Admin)   build at /failed-donation (by role: Admin report; Donor = phase 3 page, menu 315)
group-details-report (GroupDetailsReport)        menu 217    (Admin)   build at /group-details-report
donor-failed-donation (EndUser/Faileddonation)   menu 315    (Donor)   built in phase 3 (/failed-donation)
```
Count: 9 page routes (7 to build with a menu row, 1 without, 1 built in phase 3).

### 6.3 Legacy procedures, views and functions in scope
```
Donor.GetTopDonorDetails
Donor.ReportDonorList                    (Onlyfilters 1 lookups, 0 rows)
Donor.ReportEventDonationSummary         (Onlyfilters 1 lookups, 0 rows; EXEC EMS.AutoEventCompleted)
Donor.ReportOrgDonationSummary
Donor.ReportFamilyDonation
Donor.ReportIndividualDonation           (FilterId 1, 2; 3 without caller)
Donor.FailedOnlineDonations
Donor.FetchAllFailedTransactions         (ActionId 2 here; 1 = the donor page, phase 3)
Donor.GetGroupReport
No caller: Donor.Report_GetDonorList
Helper: Donor.GetDonorsByOrganization (@GetActiveDonor 0 | 1)
Views: Donor.OverAllDonations, Donor.EventFundedDonations, Donor.OrganizationFundedDonations, Donor.InKindDonations (left in place; replaced by Donor.fn_OrganizationDonation, 016)
Other: EMS.AutoEventCompleted (EMS, not Donor; not called by the new code)
```
Count: 10 report procedures read (9 with a caller), 1 helper, 4 views.

### 6.4 Tables touched
```
Write:      none (the legacy Event Based report wrote event statuses through EMS.AutoEventCompleted; not carried over)
Read:       Donor.Donations (664), Donor.InKindOrCashInHand (81), Donor.Ref_InHandCashDetails (46), Donor.Ref_InKindOrGiftDetails (27),
            Donor.Ref_InHandChequeDetails (15), Donor.GroupsDetails (24), Donor.DonorGroupMembers (59), dbo.UserDetails (576),
            Donor.Ref_DonorDetails (566), Donor.Event (72), Donor.EventItem, Donor.OrgDonationPurposeCategory (51), dbo.RelationTypes,
            dbo.States_Full (69), dbo.Countries
Replaced:   Event.Events, Event.InKindRequests, EMS.Status (legacy readers)
```
Count: 0 tables written, 15 read.
