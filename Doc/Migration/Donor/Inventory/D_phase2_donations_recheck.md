# Donor phase 2 "Donations Core" - legacy analysis (facts only)

Date 2026-11-16. Read only: nothing in the legacy source or in any database was changed (SELECT, OBJECT_DEFINITION, sys.* and INFORMATION_SCHEMA only).
Sources:
- `LEG` = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`. `MVC` = `LEG\ECOSystem`, `AREA` = `MVC\Areas\DonorManagement`, `EMSA` = `MVC\Areas\EMS`, `API` = `LEG\ECOSystem.API`, `JS` = `MVC\wwwroot\assets\js\scripts`.
- `DB` = `optionccom_ed` on the dev server. Every module of the `Donor`, `dbo`, `ACH` and `Event` schemas (236 modules) was dumped with OBJECT_DEFINITION and grepped; `EMS.AutoEventCompleted`, `EMS.Event_UpdateEventDetails`, `EMS.DonationInKindItems`, `EMS.Event_GetEventDetailsById` were read one by one.
- Every API route is `GET {DonorAPIurl}<route>` with query-string parameters unless marked POST (route constants: `API\Models\DMS_CommonVariables.cs` class `DMS_Routings`). All `DMS_*` controllers carry `[Authorize]` (JWT) only; no role or ownership check anywhere in this phase.
- "Phase 3" marks online-payment matter (Make Donation, frequencies, wishlist, My Giving, failed donations, gateway) that touches phase-2 tables.

---

## 0. What earlier phases already built (reuse, do not rebuild)

Scripts `Source/Database/Optionccom_ed/001..010` (all applied). Phase-1 detail: `C_phase1_directory_recheck.md` and `.claude/phases/Donor/phase-1-directory/PHASE.md` 1.1 / 2.

| Object | Script | Use in phase 2 |
|---|---|---|
| Password encryption, `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches` | 001 | In-hand "new donor" creates an account (D-A.23) |
| `Donor.Menu_List` | 003 / 008 | Phase-2 routes already seeded: Admin 204 `/charitable-organization-donation`, 205 `/events`, 206 `/donations`, 207 `/in-hand`, 209 `/event-settings` (phase 4), 210 `/pledges`; Donor 306 `/events` (phase 4), 312 `/my-commitments`. Not seeded: single donor donations (`single-donations`, reached from dashboard / top-donor links), commitment confirmation (reached from Pledges) |
| `Donor.fn_UserMembership`, `Donor.usp_Authentication_GetAccess` | 005 | Token org / role check per call |
| Trigger `dbo.EDV_SSOUserInsert` disabled | 007 | In-hand new donor inserts into `dbo.UserDetails` (trigger is AFTER UPDATE; `DonorRegister` also UPDATEs `JoinedDate` / `IsDeleted`) |
| Indexes on `Donor.Ref_DonorDetails`, `Donor.GroupsDetails`, `Donor.DonorGroupMembers`; table types `Donor.IdList`, `Donor.DonorAccessList`, ... | 008 | Donor and group pickers of the donation filters and in-hand form |
| `Donor.fn_OrganizationMember(@OrgId)` (one membership per user, home row winning, orphans ignored) | 009 | Replaces legacy `Donor.GetDonorsByOrganization` in every donor picker |
| `Donor.usp_Lookup_Get` (states, countries, relation types) | 009 | Address block of single-donor view / commitment confirmation |
| `Donor.fn_DonorProfile(@UserId)` (profile + state / country names) | 010 | Donor block of single-donor view and commitment confirmation |
| `Donor.usp_Donor_Manage` 1 (create donor with typed password, existing e-mail -> membership) | 010 | Same rule as in-hand "new donor" (see 1.2 and Q3) |

Phase 1 left for phase 2: the group donations modal (`get-group-donations`, `Donor.GetGroupDonationByGroupAdmin`, phase-1 Q7 settled "move to phase 2") and the Subscription "Paid" amount (phase 1 PHASE.md 1.1). Both read only phase-2 tables (1.9).

**DB state changed today by work outside Donor** (sys.objects dates, row counts): the Event service created in `optionccom_ed` `dbo.Event` (2 rows, org 1175, ids 1 and 2), `Event.EventDetail`, `Event.EventSetting`, `Event.EventImage`, `Event.Booking`, `Event.Ticket`, ... (all 0-2 rows) with foreign keys to `dbo.Organizations`, `dbo.UserDetails`, `dbo.Country`, `dbo.State`, and 22 `Event.usp_*` / `Event.fn_*` modules (created 09:40-12:16). `dbo.Event` ids overlap the legacy `Event.Events` ids. Since the phase-1 analysis: `dbo.Organizations` 104 -> 105 (org 1184 "Dev Test Org", created today), `dbo.UserDetails` 572 -> 575 (users 2104-2106 `@dev.catholicconnect.local`, org 1184, 12:26 today). The legacy tables of this phase (`Event.Events`, `Event.InKindRequests`, all `Donor.*` donation tables) were not modified (last modify dates 2021-2024).

---

## 1. Items

### 1.1 D-A.22 Donation List (Admin)

**Screen** `AREA\Views\DonationDetails\DonationLIst.cshtml` (route `donation-list`, `DonationDetailsController.DonationList`; title "Donation Details"), JS `JS\pages\donation-details.js` (899 lines), `JS\validation\ChequeRejectStatus.js`. Menu: Admin > Administration > Donation Details (`_LayoutDMSMenu.cshtml`; seeded `/donations`).
- Tabs (lines 88-104): "Online Cash" (`DonationType('online')`, FilterId 1), "In-Hand Cash/Gifts" (FilterId 2), "Checks Cleared" (FilterId 3). On load `DonationType('-1')` = FilterId -1 (treated as online).
- "Choose Filters" multi-select `DynamicFilters` (options 5 Date, 3 Donor Type, 4 Events, 1 Event Status; all four preselected on load and re-selected on every tab click by `Filtervalues()`). Filters: Event Status (`.ddleventStatus`: All -1 + `EMS.Status` rows), Donor Type (`ddlDonorType`: 2 Group, 1 Individual; "Organization" option commented out), Individual Donor (`.ddlDonorList`, All -1), Group Name (`.ddlGroupList`, All -1), Events/Organization (`.ddlEventList`, "All Events/Organization" -1), Start Date / End Date (pickadate `mm/dd/yyyy`, both default today). Button Filter. "Add" button commented out.
- Client rules: start <= end else toast "End Date can not be less than Start Date." (title " Donation Details"); no filter chosen -> "Please select any controls " (title "Donation Details").
- Grids (client DataTables, 25 per page, client sort): Online: Event Name ("Organization" and pink row when no event), [Group Name], Donor Name, Email, Funds Given (link opens Donation History modal: Donated On, Transaction type, Donated Amount, "Grand Total"). In-hand: one section per event (`Table1`) plus "Organization" section; columns [Group Name], Donor Name, Email, Phone number (formatted when 10 digits), Is Inkind ("Yes"), Category Name (organisation rows), Gift Type ("By Cash" / "By Check" / gift text / item name), Description, Donation On, Gift Quantity (blank for cash / cheque), Amount, per-section "Total:". Cheque: Action (approve / reject icons only when status 0), Event Name (or category for organisation cheques), [Group Name], Donor Name, Email, Check Number, Check Submitted Date, Check Date, Description, Amount, Status (0 "Submitted", 1 "Reconciliation", 2 "Rejected"), Reason for Check Rejected.
- Cheque actions (`donation-details.js` 594-625, 690-735): confirm "Are you sure to approve this Checks Cleared?" / "... reject ..." (title "Checks Cleared", buttons Yes / No). Approve -> `update-check-payment?ChequeId&Status=1&Reason=`. Reject -> modal "Check Reject Reason", Reason `txtreason` text max 500, required (`ChequeRejectStatus.js`), then Status=2. Toast "Approved Successfully." / "Rejected Successfully." (title "Checks Cleared"); the failure branch is unreachable (`if (true)`, line 719).

**API -> procedure** (`API\Controllers\DMS_DonationsController.cs`)
- `get-donationcommon-values?OrganizationId` -> `Donor.GetDonationCommonFields(@OrganizationId, @IsCoOrdinator=0, @CoOrdinatorUserId=0)`: T0 donors of the org (`GetDonorsByOrganization @Org, 1` = including deleted memberships; "Last, First" only when `LastName <> null or <> ''` = always "Last, First" unless empty), T1 groups having any member who is a donor of the org (deleted groups included), T2 events of the org with `IsFundRaisingEvent = 1` (+ `Event.EventStatus` name, deleted events included), T3 `EMS.Status` by DisplayOrder, T4 default start / end = today.
- `GetDonationDetails?OrganizationId&FilterId&EventStatuId&EventId&DonorTypeId&DonatedBy&StartDate&EndDate` (lines 55-81) -> `Donor.GetDonationDetails`:
  - FilterId 1 / -1, DonorType 1: `Donor.Donations` with `DonorTypeId 1`, `PaymentStatusId = 3`, event of the org or (`EventId = 0` and `DonateToOrgId = @Org`), event / status / date (`TransactionOn`) / donor filters; summed per (donor, event). DonorType 2: same for `DonorTypeId 2` grouped per (group = `DonatedBy`, member = `DonorId`, event); the org-donation branch uses `DonorTypeId = @DonorType` and a misplaced OR (operator precedence) so the date / status filters apply only to the second branch.
  - FilterId 2: view `Donor.InKindDonations` of the org (`OrganizationId = @Org`), DonorTypeId 1 or 2; cheques only when `IsChequeStatus = 1`, cash / gift always; gift text = `GiftType` or `Event.InKindRequests.ItemName`; quantity = GiftQuantity or InkindQuantity; amount = cash amount / gift `EstimatedAmount` / cheque amount; event-status filter is `StatusId >= @EventStatus` (not `=`); donor filter by DonatedDonorId (individual) or group id. Row-number trick blanks the donor / e-mail / phone after the first row per (donor, event). T1 = events of the org (by status), T2 (DonorType 2) = donated groups.
  - FilterId 3: `Donor.Ref_InHandChequeDetails` joined to `InKindOrCashInHand` (`DonationType 3`, org, donor type), filters on `SubmittedOn`, all statuses; returns ChequeId, number, dates `MM/dd/yyyy`, amount, `IsChequeStatus`, Reason, Description, IsOrgDonation, CategoryName.
  - Every branch ends with T1 events of the org (`IsFundRaisingEvent = 1`).
- `update-check-payment?ChequeId&Status&Reason` -> `Donor.UpdateChequePayment`: `UPDATE Ref_InHandChequeDetails SET IsChequeStatus=@Status, Reason=@Reason WHERE Ref_InHandChequeId=@ChequeId` (no org check, no status-transition check: an approved cheque can be rejected or re-approved by URL). Returns `resultArgs.Success`.
- `get-online-donation-history?DonatedGroup&EventId&DonorTypeId&StartDate&EndDate&DonorId` -> `Donor.GetOnlineDonationHistory`: `Donor.Donations` rows of that donor / event (and group), `PaymentStatusId 3`, dates; columns TransactionOn `MM/dd/yyyy`, Amount, PaymentMethod ('-' when NULL). Reads a phase-3 table.

**Business rules (legacy)**: only `PaymentStatusId = 3` counts as an online donation; cheques count only when status 1; cash and gifts always count; gift value = estimate. Cheque status: 0 Submitted, 1 approved ("Reconciliation"), 2 Rejected (reason required only in the UI).

### 1.2 D-A.23 In-hand donation entry (Admin)

**Screen** `AREA\Views\DonationDetails\Inhands.cshtml` (route `in-hands`, `Inhands(ActiveDonationType=1)`; heading "In Hand Cash/Gift/Check"; seeded `/in-hand`), JS `JS\pages\inhand-gifts.js` (650 lines), `JS\validation\inhand-gifts.js`.

**Fields** (view line, rules from `validation\inhand-gifts.js`)

| Field | Control | Max | Required | Rule / values | Stored in |
|---|---|---|---|---|---|
| Donation From | radio Existing Donor (1, default) / New Donor (2) | | | API parameter `DonorType` (not the donor type below) | - |
| Donation For | `ddlDonationTo` 0 Event / 1 Organization | | | "Event" option removed when the org has no fund-raising event | `IsOrgDonation` |
| Donor Type | `ddlDonorType` 1 Individual / 2 Group | | | | `DonorTypeId` |
| First Name / Last Name | `txtfirstname` / `txtlastname` (new donor) | 50 / 50 | yes / yes | | `UserDetails` via `Donor.DonorRegister` |
| Email | `txtemail` type email (new donor) | 60 | yes, `customemail`, trimmed | | `UserDetails.Email` varchar(50) |
| Phone Number | `txtphonenumber` mask `(###) ###-####` | 14 | yes, min 14 ("Please enter minimum 10 digits.") | digits sent | `DonorRegister @PhoneNumber varchar(10)` |
| Donor Name | `ddlDonorList` (existing, individual) | | yes | T0 of `GetInhandDetails` | `DonatedDonorId` |
| Group Donors | `ddlGrouplist` optgroups "Family Groups" / "Friends Groups" | | yes | T1 | `DonatedByGroup` |
| Group Member | `ddlmemberlist` | | yes | `fetchgroupmembers?GroupId` -> `Donor.FetchGroupMembersDetails` (StatusId 2, not deleted, "Last, First") | `DonatedDonorId` |
| Events | `ddlEventList` | | yes | T2; change loads in-kind items when type Gift | `EventId` (0 for organisation) |
| Category | `ddlOrgDonationCategory` + link "(Add Category)" `/GetOrgdonationpurpose` | | yes | T3 (org + global -1, not deleted) | `OrgDonationCategoryId` (only when Donation For = Organization) |
| Donation Type | radio Cash (default) / Gift / Check | | | 1 / 2 / 3 | `DonationType` |
| Check Number | `txtchequenumber` digits only | 20 | yes | | `Ref_InHandChequeDetails.ChequeNumber` varchar(30) |
| Account Number | `txtaccountnumber` digits only | 17 | yes | | `AccountNumber` varchar(30) |
| Check Date | `chequedate` `.futuredate` | | yes | empty -> "now" -> NULL | `ChequeDate` date NN; also `InKindOrCashInHand.ReceivedOn` |
| Gift Type | `txtgifttype` (gift, non in-kind event) | 100 | yes | | `Ref_InKindOrGiftDetails.GiftType` varchar(100) |
| Gift Quantity | `txtgiftquantity` digits | 10 | yes | | `GiftQuantity` int |
| Amount | `txtamount` currency, pattern `^\$\d{1,3}(,\d{3})*(\.\d+)?$` | | yes | integer part 1..8 digits ("Please enter minimum amount of $1.", "In amount field length should be with in 8."); for Gift the amount is the estimate; gifts may be $0 | cash `Ref_InHandCashDetails.Amount` decimal(18,2); cheque `ChequeAmount`; gift `EstimatedAmount` |
| In Kind Gifts table (in-kind event + Gift) | per item: name, Required Quantity, Contribution Quantity (digits, max 4), Overall Estimate Amount (currency) | | at least one quantity ("You have selected inkind gift, Please put entry on inkind contribution quantity field.") | items `Event.InKindRequests` of the event, `IsDeleted = 0` (deactivated items `IsActive = 1` are still offered) | one `Ref_InKindOrGiftDetails` row per item with quantity > 0 |
| Description | `txtdescription` textarea | 500 | no | | `InKindOrCashInHand.Description` varchar(1000) |

Buttons Save (`SaveInHandsByAdmin()`), Cancel. Messages (title "In Hand Cash/Gift/Check"): "Saved Successfully" (then reload `/in-hands` after 1 s), "Saved Failed", "Save Falied.", "Email is exists already.", "Registered Successfully." / "Registered failed." (title "New Donor", after the password mail).

**API -> procedures**
- `GetInhandDetails?OrganizationId[&EventId]` -> `Donor.GetInhandDetails`: EventId > 0 -> items (ItemId, ItemName, Quantity) of the event (`IsDeleted = 0`, no org check); else T0 donors (`GetDonorsByOrganization @Org` = non-deleted memberships, role not 1, **includes Admins**), T1 non-deleted groups with any member who is a donor of the org (member status not checked), T2 events of the org with `IsFundRaisingEvent = 1`, `IsDeleted = 0` (any status), T3 categories `OrgId IN (@Org, -1)`, not deleted.
- `SaveInHandsByAdmin?InHandDetails(JSON)&DonorData(JSON)&DonorType&UserId` (GET, controller lines 227-336): when DonorType = 2 (new donor) calls `Donor.DonorRegister` (FirstName, LastName, Email, CreatedBy = `UserId` query, PhoneNumber, OrgId = `SharedOrgId` from JSON, SharedEventId = event, Sharedthrough 0, DMSAccess 1, IsFromInHand 1, RoleId 3); then `Donor.SaveInHandsDetails` with every value from the JSON (`OrgId`, `ReceivedBy` = `Login_UserId`, `DonatedDonorId`, amounts, CSV `InkindItemId`, `InkindQuantity`, `EstimateAmount` (= `QuantityAmount`)). Returns `[200|203, email, "1" if no DonorId came back else "0", generated password]`; the page then calls MVC `Login/SentPasswordToNewUser` (anonymous mail with the plain password).
- `Donor.DonorRegister` (new-donor path): e-mail already an account -> **no error**: reactivates a deleted home row / Ref row in the org, or adds a Ref row (role 3, access 1, `Isaccepted` 0), and returns the existing DonorId with empty password, so the donation is recorded on the existing account and the "Email is exists already." branch is never reached. New e-mail -> `GENERATEPWD`, INSERT `UserDetails` (DMSRoleId 3, IsDMSAccess = 1, Password legacy-encrypted, `SharedEventId` = event, `SameasPhysicalAddress 1`), `JoinedDate = now` (IsFromInHand), group-invite linking, `EventShareTreeView` row when SharedBy > 0 (0 here).
- `Donor.SaveInHandsDetails` (one transaction; CATCH rolls back and **swallows the error**, so the API reports success): INSERT `Donor.InKindOrCashInHand` (FromInHand 1, DonorTypeId, EventId, DonationType, OrganizationId, ReceivedBy, `ReceivedOn` = cheque date for cheques else now, Description, IsInkindEvent, IsOrgDonation = DonationTo, OrgDonationCategoryId) then two UPDATEs for DonatedByGroup / DonatedDonorId; child row: cash -> `Ref_InHandCashDetails(Amount)`; gift + in-kind event -> WHILE over the three CSV lists (`dbo.System_PopString`), one `Ref_InKindOrGiftDetails(InkindItemId, InkindQuantity, EstimatedAmount)` per quantity > 0 (`IsInkind` left 0); gift otherwise -> one row (GiftType, GiftQuantity, EstimatedAmount); cheque -> `Ref_InHandChequeDetails(ChequeAmount, AccountNumber, ChequeNumber, ChequeDate, SubmittedOn = today)`, status 0.

**Business rules (legacy)**: an existing donor is required for Existing Donor (individual: donor; group: group + joined member); organisation donations need a category and get `EventId = 0`; in-kind gifts are recorded per item of the event; a cheque is "received" on its cheque date and pending until approved; the receiver is the signed-in admin.

### 1.3 D-A.24 Pledges admin and commitment confirmation

**Screen 1** `AREA\Views\DonationDetails\DonorCommitments.cshtml` (route `donorcommitment-list`, `DonorCommitments(EventId=-1, DonorType=2)`; menu "Pledges", seeded `/pledges`), JS `JS\pages\committments-admin.js`.
- Tabs "Pledges" (clicked on load) and "Pledge Status" (marked active in markup). Filters: Events (`ddlevents`: "All" -1, built with a broken `<option value="-1">All<option>` tag, line 23, which adds an empty option), Donor Type (`donortype`: 2 Group / 1 Individual from TempData; Pledges tab only), Filter.
- Pledges grid: view icon (only on rows with CommitmentId > 0 -> `/commitment-confirm?DonorId&EventId&DonorType`), Event Name, Donor Name / Group Name, In Kind ("Yes" for item pledges), One-Time ("Yes" for money pledges), Gift Type (item name or "Cash"), Committed Quantity, Committed Date, Committed Amount (money only). Pledge Status grid: Event Name (shown once per event), Gift Type, Required Quantity, Total Committed Quantity, Total Received Quantity, Quantity yet to receive.
- `get-committment?DonorType&EventId&OrgId` -> `Donor.GetCommittments` (dynamic SQL, `EXEC(@sql)`, ints concatenated): T0 events of the org with a name (deleted and non-fund-raising included); T1 = `#Ref_Commitments` = item pledges (`Donor.Commitments`, `IsItemReceived = 0`, donor type, event of the org) UNION money pledges (`Donor.Donations` with `DonationFequency = 2` "One Time (Schedule)", donor type, event of the org; **any payment status, paid ones included**; `CommitmentId 0`, `DonorId 0`, item "Cash"). ROW_NUMBER blanks CommitmentId / EventId / DonorId / names after the first row per (donor or group, event), so only the first pledge per donor and event has the view link. Group pledges show GroupName in the DonorName column.
- `get-committment-status?EventId&OrgId` -> `Donor.GetPledgesStatus`: received quantity per (event, item) from `InKindOrCashInHand` + `Ref_InKindOrGiftDetails` (`IsInkindEvent = 1`, org), committed quantity per item from **all** `Donor.Commitments` (received and open, any org), inner-joined: an item appears only when it has at least one receipt **and** one commitment; `UnReceivedQuantity = committed - received` (can be negative).

**Screen 2** `CommitmentConfirmation.cshtml` (route `commitment-confirm`, `CommitmentConfirmation(DonorType, DonorId, EventId)`; heading "Confirm Donation"), JS `JS\pages\confirm-inkind-donation.js`, `JS\validation\committment-confirm.js`.
- Sections Donor Profile (Group Name for groups, Donor Name, Email, Phone Number, Address, City, State, Country, photo), Event Info (Event Name, Posted By "Org (id)", Start Date + time, End Date + time, Location, Current Status, cover images carousel from `Attachment/EcoSystem/EMSCoverImage/`).
- Grid: No, Gift Name, Required Quantity, Committed Quantity, Committed Date, Received Quantity* (digits, max 4), Estimate Amount (currency, max 10), Received By (select of admins, signed-in admin preselected; required when a quantity is entered). Buttons Confirm, Cancel (back to the Pledges list).
- `get-inkind-committment?DonorType&DonorId&EventId&ActionId=1` -> `Donor.GetCommittmentsForConfirmation` ActionId 1: T0 donor (`UserDetails` + `States_Full` / `Countries` names; for groups the group of the first open commitment of that donor / event); T1 event (`Event.Events` + **`optionccom.dbo.Organization_BASE`** (another database) for the organisation name + `Event.EventStatus` name); T2 open commitments of that donor / event / donor type (CommitmentId, ItemId, ItemName, required Quantity, CommittedQuantity, CommittedOn); T3 admins = `UserDetails WHERE DMSRoleId = 2 AND OrgId = event org` (home-row admins only; Ref-row admins never listed).
- POST `confirm-Inkindcommittment-admin` body `{ActionId 2, OrgId (from T1), ItemIds, CommittmentIds, ReceivedQuantitys, ReceivedBy, EstimateAmount}` (CSV, every row sent, empty quantity -> 0) -> same procedure, any ActionId <> 1: WHILE over the lists; for each row with quantity > 0 and a receiver: INSERT `InKindOrCashInHand` by **positional** `SELECT 0, DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, 2, @OrgId, @ReceivedBy, GETDATE(), NULL, 1, 0, 0 FROM Commitments` (FromInHand 0, gift, in-kind event, not org, category 0), INSERT `Ref_InKindOrGiftDetails` (item, quantity, `IsInkind 1`, estimate), `UPDATE Commitments SET ReceivedOn = today, IsItemReceived = 1` (**a partial quantity closes the pledge**). No transaction. Toast "Saved Successfully." / "Saved Falied." (title "Confirm Donation"), "Received quantity can not be empty." when no quantity; redirect `/donorcommitment-list?EventTd=...` (typo, line 265: EventId is lost).

### 1.4 D-A.25 Charitable organisation donation categories (Admin)

**Screen** `AREA\Views\DonationDetails\OrgDonationPurposeView.cshtml` (route `GetOrgdonationpurpose`; heading "Charitable Organization Donation"; seeded `/charitable-organization-donation`), JS `JS\pages\orgdonation-purpose-category.js`, `JS\validation\orgdonation-category.js`.
- "Include Deleted Category" radios Yes / No (No checked on load). Grid: Action (Edit / Delete only for `IsDeleted = 0 AND OrgId > 0`; the global category is read-only), Category Name (deleted rows suffixed " *"). Add / Edit modal "Add Category" / "Edit Category": Category Name `txtcategoryname` max 100, required, input filter `/^[a-zA-Z]*$/` (letters only, no spaces, copy / paste / cut blocked) - client only.
- `getorgdonation-category?ActionId&OrgId&CategotyId&CategoryName&IsDeleted&IncludeDeletedCategory` -> `Donor.GetOrganizationDonationCategory`: 1 add (refused with `CategoryExists = 1` when the name exists in `OrgId IN (@Org, -1)`, **deleted rows included**, case-insensitive collation `SQL_Latin1_General_CP1_CI_AS`), else INSERT (`CreatedOn = now`); 2 with IsDeleted = 1 -> soft delete by CategoryId (no org check; the global category is deletable by URL); 2 otherwise -> rename unless another row of the org / global has the name (same name as itself allowed), `LastUpdatedOn`; other -> list. Every branch returns the list (org + global, deleted per flag, by name) with `CategoryExists`.
- `GetOrganizationCategory?categoryId` -> `Donor.GetOrganizationCategory` (edit load; `IsDeleted = 0`; no org check).
- Messages (title "Charitable Organization Donation"): "Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", "Could not save, Category Already Exists.", "Could not update, Category Already Exists.", confirm "Are you sure to delete this category?" (Yes / No).
- Used by: in-hand form (T3), Make Donation category list (`GetDetailsforDonation` T2, phase 3), donation list / single donor / reports (name).

### 1.5 D-A.26 Single donor donations view (Admin)

**Screen** `AREA\Views\DonationDetails\SingleDonorDonations.cshtml` (route `single-donations`, `SingleDonorDonations(DonorId)`), JS `JS\pages\individual-donor-donation.js`. Reached from the admin dashboard top donors (`dashboard-admin.js` line 48) and Top Donor List (`TopDonorList.cshtml` line 119); not in any menu. Back button -> `/admin-dashboard`.
- Donor Info: Name ("Last, First"), Email, Phone Number `(###) ###-####`, Address 1, Address 2, City, State, Zip Code, Country, photo.
- Donation Details grid: Event Name, Organization Name, Group Name, Donation Date, Donation Type, Donation Category, In Kind (Yes/No), Gift Name, Donated Qty, Check Number, Amount, footer total.
- `get-individual-donor-donation-details?DonorId&OrgId` (`OrgId` from MVC session) -> `Donor.GetIndividualDonorDonationDetails`: T0 profile with **state defaulted to 33 (New York) and country to 1 when NULL** (`ISNULL(PhysicalState,33)`); T1 view `Donor.OverAllDonations` of the donor where the event's org (or the org of an organisation donation) = @OrgId; online rows only when `PaymentStatusId = 3`, cheques only when status 1; type labels "By Cash", "By Gift", "By cheque", "By CC" (4), "By eCheck" (5); amount by type; newest first. No check that the donor is a member of the org.

### 1.6 D-A.28 In-kind commitment (pledge) by donor

**Screen** Make Donation `AREA\Views\EndUser\Make_Donation.cshtml` (route `donation?IsInkind=1&eventid=`), in-kind panel; JS `JS\pages\event-donation.js` (`GetGroupDetailsForEventShare` lines 20-150, `SaveCommittment` lines 664-740), `JS\validation\Make-donation.js`.
- `GetDetailsforDonation?DonorId&EventId&OrgId` -> `Donor.GetDetailsforDonation`: T0 the donor's joined groups (not deleted); T1 one row per item of the event (`IsDeleted = 0`, `IsActive` ignored) with Required Quantity, RaisedCount (all receipts of the item for the event), DonatedItemsCount (this donor's receipts), DateFrom / DateTo / Purpose of the item, prayer intention (joined on `Prayers.RecurringTransactionId = CommitmentId`), and the donor's **open** commitment (CommitmentId, CommittedQuantity, CommittedOn, DonatedByGroup); T2 categories (phase 3).
- Grid columns: No, Gift Type, Required Quantity, Raised Quantity, Donated Quantity, Committed As (Individual / Group select; Group offered only when the donor has groups, "You do not have any groups."), Group (required when Group), Committed Quantity (digits, max 4), Committed Date (`.futuredate`, enabled and required only when quantity > 0). Button "Save Commitment".
- POST `save-committment` (`DMS_EventsController.SaveCommittment`, lines 282-315) body CSV lists for every row (`CommitmentIds`, `ItemIds`, `CommittedQuantitys`, `CommittedDates`, `DonorTypeId`, `DonatedByGroup`), `EventId`, `DonatedDonorId` = `Login_UserId` (line 706) -> `Donor.SaveCommittments`: WHILE over the lists; CommitmentId 0 and quantity <> 0 and a date -> INSERT `Donor.Commitments` (DonatedByGroup 0 for individual); CommitmentId > 0 -> UPDATE quantity, date, donor type, group `WHERE CommitmentId AND ItemId AND IsItemReceived = 0` (quantity 0 is stored, the pledge is not removed); prayer-intention branches exist but the API never passes them. Returns "200"/"203". Toast "Saved Successfully." (title "Make Donation") then `/my-committments`; "Committed quantity can not be empty or 0." when no row > 0; "Committed Falied." on error.
- Rules: one open pledge per (donor, event, item) is edited in place; a received pledge is not editable; the date must be a future date (client).

### 1.7 D-A.32 My Commitments (Donor)

**Screen** `AREA\Views\EndUser\MyCommittments.cshtml` (route `my-committments`; heading "My Commitments"; seeded `/my-commitments`), JS `JS\pages\my-commitments.js`.
- Grid: Action, Event Name, Group Name, Gift Name, Committed Date, Committed Quantity, Committed Amount. Item pledge: Edit -> `/donation?IsInkind=1&eventid=` (1.6), Delete. Money pledge: Edit -> `/donation?TransactionId={DonationId}` (Make Donation edit, phase 3; the page loads it with `fetch-commitmentamount-details?DonationId` -> `Donor.GetEventInfo` ActionId 1: event header + Amount, DonatedBy, DonorTypeId, DonationFequency, TransactionOn, group), Delete.
- `get-commitment-details?DonorId` -> `Donor.GetPledges` (ActionId 0): view `Donor.DonorCommitments` of the donor (`DonorId` from the query): open item pledges (`ReceivedOn IS NULL AND IsItemReceived = 0`) UNION money pledges (`Donor.Donations` with `DonationFequency = 2 AND FuzeId IS NULL`, `IsDeleted` not checked), newest first; date `MM/dd/yyyy`.
- `Delete-commitment-details?DonorId&CommitmentId&ActionId=2` -> `DELETE Donor.Commitments WHERE CommitmentId AND IsItemReceived = 0` (**no DonorId check**); `...&DonationId&ActionId=3` -> `DELETE Donor.Donations WHERE DonationId AND DonorId` (hard delete of a phase-3 row). Confirm "Do you want to delete this commitment?" (title "My Pledges"); toasts "Deleted Successfully." / "Deleted Falied." (title "My Commitments").

### 1.8 D-B.5 Events (Donor's own events, re-specified)

**Legacy editor in the Donor area is dead**: `EventDetailsController.EventAdd` (`event-add`) returns a view that does not exist; `SaveEventDetails` posts hard-coded org 8931 / users 130721, 1 (`EventDetailsController.cs` lines 113-116); `DeleteEventDetails` and `GetEventDetailsByID` call `Donor.GetEventDetails`, `SaveEventDetails` calls `Donor.SaveEventDetails` - **neither procedure exists in `optionccom_ed`** (sys.objects); their table `Donor.EventDetails` has 2 columns (EventId, EventName) and 0 rows. `UploadFiles` writes `StaticFilePath\Attachment\Donor\EventImages\{client name}` and returns "". The only link to `EventAdd` is in the static mock `RecentCommitments.cshtml` (line 48).

**Real event source in the legacy**: every Donor screen and procedure reads the EMS table `Event.Events` (72 rows) and its in-kind items `Event.InKindRequests` (43 rows), written by the EMS editor (`EMSA\Views\Event\EventBasicInfo.cshtml`, API `save-event` -> `EMS.Event_UpdateEventDetails`; items `EMSA\Views\Donation\AddInKindItem.cshtml` -> `EMS.DonationInKindItems`). 49 Donor modules read `Event.Events`, 18 read `Event.InKindRequests` (6.3).

**Event fields** (`Event.Events` column; EMS form control / limit; who reads it in Donor)

| Field | Column (type) | EMS form | Read by Donor (phase) | Note |
|---|---|---|---|---|
| Id | EventID int IDENTITY NN | | all | **no primary key / no index** on the table |
| Organisation | OrganizationID int | session org | all (scope) | 27 of 72 events belong to org ids not in `dbo.Organizations` (1, 1009, 1030, 1039, 20001) |
| Name | EventName varchar(500) | `eventname` max 50, required; unique per org among non-deleted (`-99`) | all (2, 4) | max stored 46 |
| Description | EventDescription varchar(2000) | textarea max 500, required | GetEventInfo, GetEventInformation, GetExploreEventDetails (4) | max stored 500 |
| Start date / time | StartDate date, StartTime time | `startdate` future date, `starttime`, required | lists, confirmation, explore (2, 4) | |
| End date / time | EndDate date, EndTime time | required; end >= start (client `ValidateTimeRange`) | same; auto-complete | 0 rows end < start |
| Location | Location varchar(500) | max 50, required | admin list "Venue", explore, confirmation (2, 4) | |
| Fund-raising flag | IsFundRaisingEvent bit DF 0 | "Is a fund raising event?" | every Donor list filters `= 1` (2, 4) | 62 of 72 |
| Target amount | FundRaisingAmount decimal(18,2) | currency, shown when fund-raising | admin list "Target Amount", upcoming, donor cards "Goal" (4) | 14 rows 0, max 1,000,000,000 |
| Status | Status int | select, required (1 Planning, 2 Active, 3 Completed, 4 Suspended) | filters (2), auto-complete, upcoming excludes 3,4,6,7, donor list by status (4) | values in data 1-4; `EMS.AutoEventCompleted` (run by `GetEventDetailsByDonorAdmin`, `GetEventInformation`) sets 2 -> 3 when EndDate < today (a write inside a read) |
| Cover images | Attachment varchar(500) | multi-file `.jpg .jpeg .png`, comma list of names under `Attachment/EcoSystem/EMSCoverImage/` | confirmation, Make Donation, donor cards, explore (2, 3, 4) | 19 events have images, 5 with several |
| Global share | IsGlobalShareEvent bit NN DF 0 | "Is a global share event?" | `GetEventInformation` (4) | 46 of 72 |
| Deleted | IsDeleted bit NN DF 0 | EMS delete (`Event_GetEventDetailsById` 2) | 19 Donor modules filter it, others do not (donation list event pickers, `GetCommittments` T0, `GetDonationCommonFields`) | 9 deleted |
| Created on / by | CreatedOn datetime DF getdate(), CreatedBy int | | admin list "Posted On" (4), explore "CreateBy" (4) | |
| Volunteers needed | NoofVolunteersRequired int | max 3 digits | `GetEventInformation`, `GetExploreEventDetails` (volunteer link, 4) | Volunteer is out of scope |
| Donor co-ordinator | DonorManager int | "Event Co-Ordinator" | 11 Donor procs via `@IsCoOrdinator` | **no caller in `LEG` passes `IsCoOrdinator`** (grep): dead filter |
| Not read by any Donor module | EventManager, IsVolunteerRequired, EventType, EventTags, Logo, TimeZone (-5..0 US zones), IsVolunteerNeededWithinOrg, Greetings1/2, ModeofEvent, NumberofParticipants, VolunteerManager | EMS-only fields | - | |

**In-kind items** (`Event.InKindRequests`; EMS form `AddInKindItem.cshtml`): ItemID int IDENTITY (PK), EventID int, ItemName varchar(500) (form "In Kind Gifts" max 50, required, unique per event among non-deleted), Quantity int (form "Required Quantity" max 5 digits, required), IsDeleted bit, IsActive int (**1 = deactivated, 0 = active**, `AddInKindItem.cshtml` line 453; Donor in-kind lists ignore it), DateFrom / DateTo datetime, Purpose varchar(500) (read by `GetDetailsforDonation`), SponsorID / SponsorRecivedQuantity (EMS sponsors; 5 rows). Raised quantity of an item = sum of `Ref_InKindOrGiftDetails.InkindQuantity` (in-hand + confirmed pledges).

**Event settings** (phase 4 screen, phase-2 table `Donor.EventFundRaisingStatus`): IsShow (show raised amount), IsEventSurvey (event survey vs default survey) per (OrgId, EventId); written by `Donor.UpdateEventFundStatus` ActionId 3 (insert sets IsShow only; update sets both). The settings page writes **0 when "Show" is checked** (`EventSetting.cshtml` lines 190, 234) while the donor event cards show the raised amount **when IsShow = 1** (`events.js` line 114) and the default for a missing row is 1 (`ISNULL(IsShow,1)`): the two pages read the flag in opposite ways (Q2). All 8 rows have IsShow 1.

**Raised amount and donor count** (read paths that the new event table must serve):
- `Donor.EventDonationAmount(@EventId,0,0)` = SUM over view `Donor.EventFundedDonations` = online `PaymentStatusId 3` + in-hand cash + gift estimates + approved cheques, `IsOrgDonation = 0` (used by upcoming events, donor cards, explore; phase 4).
- `Donor.GetEventDetailsByDonorAdmin` "FundsRaisd" = online status 3 + cash + approved cheques, **gifts excluded** (admin event list; phase 4). Donor count = distinct donors over online (status 3) and in-hand (cheque approved).
- `Donor.GetExploreEventDetails`: same donor count, sponsors (`Event.EventSponsors` 0 rows / `Event.Sponsors` 25), gallery `EMS.PhotoGallery` (78), organisation name from `optionccom.dbo.Organization_BASE` (phase 4).
- Event lists: in-hand (fund-raising, not deleted), donation-list filters (fund-raising, deleted included), pledges (all named events of the org), event settings (`GetEventInfo` 2: fund-raising, not deleted), donor events (`GetEventInformation`: subscribed orgs with `IsDMSAccess = 1`), upcoming (`StartDate > now`, status not 3,4,6,7).

**Side effect on read**: `Donor.GetEventInfo` (Make Donation header, My Commitments edit, event settings list) starts with `UPDATE dbo.UserDetails SET IsDMSAccess = 1 WHERE Email = <the user's e-mail> AND IsDeleted = 0` on every call with a UserId.

**Phase 4 needs from the same event record**: name, description, start / end date and time, location, target, status (+ auto-complete), cover images, global share, deleted, created on / by, show-raised flag and event-survey flag (`EventFundRaisingStatus`), in-kind items with required / raised quantity, raised amount and donor count; `Donor.MyWishlist` (43 rows), `Donor.EventsSharedViaGroup` (14), `Donor.EventShareTreeView` (69) and `Survey.*` reference `EventId` too.

### 1.9 Carried from phase 1: group donations modal and subscription "Paid"

- `get-group-donations?GroupId` (`DMS_MyProfileController.GetGroupDonations`) -> `Donor.GetGroupDonationByGroupAdmin`: all members of the group (any status) and their group donations (`DonorTypeId 2`, `DonatedBy`/`DonatedByGroup` = group) from `EventFundedDonations`, `OrganizationFundedDonations` and gifts from `InKindDonations`; columns FamilyMemberName ("Last ,First", blanked after the first row), Email, EventName / CategoryName, PhoneNumber, GiftType ("By Cash", "By Cheque", "By eCheck", "By CC", item or gift text), DonatedOn, Amount, GiftQuantity, IsOrgDonation. No caller check.
- Subscription "Paid" (`Donor.GetDonorOrganizationDetails` ActionId 1): paid online org donations (`EventId = 0`, status 3) + in-hand cash + accepted cheques + gift estimates of the org.

---

## 2. Tables

Notation: type(length), NN = NOT NULL, DF = default. Rows from `sys.partitions` on 2026-11-16. No table of this phase has a foreign key, a trigger or a check constraint; the only indexes are the clustered primary keys listed.

| Table (rows) | Columns | Keys | Phase-2 role |
|---|---|---|---|
| `Donor.InKindOrCashInHand` (81) | InHandId int IDENTITY NN; FromInHand bit DF 0; DonorTypeId int; DonatedByGroup int; DonatedDonorId int; EventId int NN; DonationType int (1 cash, 2 gift, 3 cheque); OrganizationId int; ReceivedBy int; ReceivedOn datetime; Description varchar(1000); IsInkindEvent bit DF 0; IsOrgDonation bit DF 0; OrgDonationCategoryId int | PK InHandId | header of every in-hand donation and confirmed pledge |
| `Donor.Ref_InHandCashDetails` (46) | Ref_InHandCashId int IDENTITY NN; Ref_InHandId int NN; Amount decimal(18,2) | PK | cash amount |
| `Donor.Ref_InHandChequeDetails` (15) | Ref_InHandChequeId int IDENTITY NN; Ref_InHandId int NN; ChequeAmount decimal(18,2); AccountNumber varchar(30) NN; ChequeNumber varchar(30) NN; ChequeDate date NN; SubmittedOn date; IsChequeStatus int DF 0 (0 submitted, 1 approved, 2 rejected); Reason varchar(500) | PK | cheque and its approval |
| `Donor.Ref_InKindOrGiftDetails` (27) | Ref_InKindId int IDENTITY NN; Ref_InHandId int NN; GiftType varchar(100); GiftQuantity int; InkindItemId int; InkindQuantity int; IsInkind bit DF 0; EstimatedAmount decimal(18,2) | PK | gift lines (several per header for in-kind events) |
| `Donor.Commitments` (19) | CommitmentId int IDENTITY NN; EventId int NN; DonorTypeId int; DonatedByGroup int; DonatedDonorId int; ItemId int; CommittedQuantity int; IsItemReceived bit DF 0; CommittedOn date; ReceivedOn date | PK | item pledges |
| `Donor.OrgDonationPurposeCategory` (51) | CategoryId int IDENTITY NN; CategoryName varchar(100) NN; OrgId int NN (-1 = global); IsDeleted bit DF 0; CreatedOn datetime; LastUpdatedOn datetime | PK | charitable categories |
| `Donor.EventFundRaisingStatus` (8) | Id int IDENTITY NN; OrgId int NN; EventId int NN; IsShow int; Isdeleted int; IsEventSurvey int DF 0 | PK | per-event settings (screen in phase 4) |
| `Event.Events` (72) | see 1.8 (31 columns) | **heap, no PK** | legacy event record read by every Donor screen (Q1) |
| `Event.InKindRequests` (43) | ItemID int IDENTITY NN; ItemName varchar(500); Quantity int; EventID int; IsDeleted bit DF 0; SponsorID int; SponsorRecivedQuantity int; IsActive int DF 0; DateFrom, DateTo datetime; Purpose varchar(500) | PK ItemID | in-kind items (Q1) |
| `EMS.Status` (4) | StatusId int IDENTITY NN; StatusName varchar(500); IsDeleted bit DF 0; DisplayOrder int | heap | event status names used by the Donor filters: 1 Planning, 2 Active, 3 Completed, 4 Suspended (display order 2,3,1,4) |
| `Event.EventStatus` (7) | EventStatusId int IDENTITY NN; EventStatus varchar(50) | heap | 1 Planning, 2 Published, 3 Suspended, 4 Closed, 5 Active, 6 InActive, 7 Completed: **disagrees with `EMS.Status` for the stored values 2-4**; used for the "Current Status" text (confirmation, explore, `GetDonationCommonFields` T2) |
| `Donor.Donations` (664) - phase 3 table, read here | DonationId int IDENTITY NN; EventId int NN (0 = organisation); DonorId int NN; DonorTypeId int NN; DonatedBy int NN (group id for type 2, else donor id); DonationFequency int NN (1..5); PaymentMethod varchar(50); Amount decimal(18,2); TransactionOn datetime NN; PaymentStatusId int NN; ACHTransactionRefId int; RecurringTransactionId int; FuzeId int; IsAutoPayment bit; IsAutowithdrawalComplete bit; DonateToOrgId int; OrgDonationCategoryId int; IsRecurringstopped bit; TransactionCompletedOn datetime; IsTransactionCompleted bit; GroupDescription varchar(250); WishListTransactionId int; IsDeleted bit; MMRecurringTransactionId bigint | PK | online donations (list, history), money pledges (frequency 2) |
| `Donor.Prayers` (42) - phase 3 | PrayerId int IDENTITY NN; RecurringTransactionId int (donation or commitment id); PrayerIntention varchar(250) NN; PostedOn datetime; EventId int DF 0; DonorId int DF 0 | PK | read by `GetDetailsforDonation` |
| Phase-1 tables read | `dbo.UserDetails` (575), `dbo.Organizations` (105), `Donor.Ref_DonorDetails` (562), `Donor.GroupsDetails` (21), `Donor.DonorGroupMembers` (53), `dbo.States_Full` (69), `dbo.Countries` (233), `dbo.MattMoneyDetails` (86, phase 3) | | donors, groups, receivers, org names |
| Phase-4 tables keyed by EventId | `Donor.MyWishlist` (43), `Donor.EventsSharedViaGroup` (14), `Donor.EventShareTreeView` (69), `Event.Sponsors` (25), `Event.EventSponsors` (0), `EMS.PhotoGallery` (78), `Survey.SurveySetting` (1) | | not changed in phase 2 |
| Dead legacy tables (0 rows, no reader in scope) | `Donor.EventDetails` (EventId int, EventName varchar(100); old editor), `Donor.GiftOrCashInHand`, `Donor.Ref_Commitments`, `Donor.Ref_Donations`, `Donor.RecurringTransaction`, `dbo.Ref_InHandChequeDetails`, `dbo.EventDetails` (volunteer) | | leave |
| Views | `Donor.InKindDonations`, `Donor.EventFundedDonations`, `Donor.OrganizationFundedDonations`, `Donor.OverAllDonations`, `Donor.DonorCommitments`; function `Donor.EventDonationAmount` | | rules in section 1 |

**Data facts**
- In-hand headers by (type, donor type, in-kind, org, from-in-hand): cash 1/1/0/0: 33, cash individual to org: 4, cash group: 9; gift individual free text to event: 7, to org: 1; gift in-kind individual: 6 in-hand + 3 confirmed pledges (FromInHand 0), group in-kind: 3; cheque individual event: 12, individual org: 2, group org: 1. Every header has its child rows (no orphans either way); 7 headers have several gift lines.
- `EventId = 0` <=> `IsOrgDonation = 1` <=> category set: 8 rows; all 73 event rows have no category. ReceivedOn 2023-07-07 .. 2024-04-23. Description max 55.
- `OrganizationId` not in `dbo.Organizations`: 28 rows (org 1030: 24, 1: 1, 1039: 1, 20001: 2), consistent with their events' org. `DonatedDonorId` without an account: 6 rows (users 1266, 1398, 1426, 15750). `ReceivedBy` without an account: 23 rows (1266, 1384, 1394, 1426, 15749). Group rows: 13, every donor is a member of the group.
- Cash: 46 rows, 1.00 .. 10,000.00, total 22,276.75. Cheques: status 0: 9, status 1: 6, **status 2 (rejected) never used, Reason empty on all**; numbers / account numbers are test values up to 15 / 17 digits; one cheque dated after its submission.
- Gift lines: 16 in-kind lines from the in-hand form with `IsInkind 0`, 3 confirmed-pledge lines with `IsInkind 1`, 8 free-text gifts; estimates never NULL or 0 (max 150).
- Commitments: 19, all individual (`DonorTypeId 1`, `DonatedByGroup 0`); 16 open (CommittedOn 2024-01-19 .. 2025-01-02, quantities 1..600), 3 received (quantity 100 each); no item / event mismatch; 2 rows whose donor has no account; no duplicate open (donor, event, item).
- Categories: 51 rows; OrgId -1 "General" (global); 43 rows belong to org ids not in `dbo.Organizations` (884, 886, 8931, 20006, ...); no duplicate within an org; names with spaces, digits and symbols exist (e.g. `$%^&&***`, `Category Name*`), so the letters-only rule was never enforced; 2 names with trailing spaces. No in-hand row uses a deleted or foreign category.
- `Event.Events`: 72 rows over 16 org ids (5 not in `dbo.Organizations`); status 1: 16, 2: 6, 3: 48, 4: 2; fund-raising 62; deleted 9; target 0 on 14; 17 events have `DonorManager 0`. `Event.InKindRequests`: 43 items over 17 events, 7 deleted, `IsActive` NULL 9 / 0 34, 15 without DateFrom, 3 items on non-fund-raising events, 5 sponsor items.
- `Donor.Donations`: PaymentStatusId 0: 168, 2: 4, 3: 44, 4: 53, 7: 395 (status 7 holds most money, 19,407.83 of the event one-time rows; only 3 is counted by any phase-2 total); DonationFequency 2 (money pledges): 33 rows, of which `FuzeId IS NULL` 26 (status 4: 4, 7: 22); DonorId without an account: 47; `IsDeleted 1`: 9 (not filtered by the views); 346 event donations also carry `DonateToOrgId`.
- `Donor.Prayers`: 42, only 5 linked to a commitment id; 26 with an event.

---

## 3. Defects and security holes

| # | Finding (evidence) |
|---|---|
| 1 | No role, organisation or ownership check: OrganizationId / OrgId / DonorId / UserId / ReceivedBy / ChequeId / CategotyId / CommitmentId all come from the browser (`DMS_DonationsController`, `DMS_EventsController.SaveCommittment`, `DMS_MyActivitiesController.DeleteCommitments`, `DMS_MyProfileController`). Any signed-in user can approve or reject any cheque, record donations for any org, edit or delete any org's (and the global) category, read any donor's donations, confirm any pledge, delete any donor's item pledge (`GetPledges` ActionId 2 has no DonorId filter) |
| 2 | State changes through GET: `SaveInHandsByAdmin`, `update-check-payment`, `getorgdonation-category` (ActionId 1, 2), `Delete-commitment-details` |
| 3 | `Donor.SaveInHandsDetails` CATCH rolls back without re-raising: a failed save is reported "Saved Successfully" |
| 4 | In-kind entry posts all item ids but only the non-empty quantities (`inhand-gifts.js` lines 382-384): when an earlier item is left empty, later quantities are stored against the wrong item (lists are popped in parallel) |
| 5 | In-hand new donor: `DonorRegister` silently attaches the donation to an existing account with that e-mail (and reactivates / adds its membership); the "Email is exists already." branch is unreachable; a new account gets a generated password mailed in clear by anonymous `Login/SentPasswordToNewUser`; phone parameter `varchar(10)` |
| 6 | Cheque approve / reject: no status transition rule (approved can be rejected and vice versa by URL), reason not required on the server, failure toast unreachable (`donation-details.js` line 719) |
| 7 | `GetDonationDetails` FilterId 1 group branch: OR without parentheses, so date / status / donor filters do not apply to the event part; FilterId 2 status filter uses `>=`; donor pickers include deleted memberships (`GetDonorsByOrganization @Org, 1`), Admins, and deleted groups / events |
| 8 | Name formatting `LastName <> null` is never true (all list procs): falls back to the `<> ''` test only by accident; `GetGroupDonationByGroupAdmin` prints "Last ,First" |
| 9 | `GetPledgesStatus`: committed quantity summed over all commitments of the item (any org, received ones included) and the item is listed only when it has both a receipt and a commitment; "yet to receive" can be negative |
| 10 | Commitment confirmation: a partial receipt closes the pledge (`IsItemReceived = 1`); positional `INSERT ... SELECT` into `InKindOrCashInHand` (breaks on any column change); no transaction; redirect typo `EventTd` (`confirm-inkind-donation.js` line 265); receivers list ignores Ref-row admins (home-row `DMSRoleId 2` only) |
| 11 | `GetCommittments`: dynamic SQL by concatenation; money "pledges" include paid scheduled donations (any status); row-number blanking hides the view link on all but the first pledge per donor and event; group name returned in the DonorName column; broken `All<option>` markup (`committments-admin.js` line 23) |
| 12 | `SaveCommittments`: CSV parsing with `System_PopString`, `DonorTypeId` / `DonatedByGroup` lists not trimmed by the API, `CommittedOn` stored from a `mm/dd/yyyy` string (server language), quantity 0 kept as an open pledge instead of removing it, DonatedDonorId from the client |
| 13 | My Commitments delete of a money pledge hard-deletes a `Donor.Donations` row (phase-3 data) |
| 14 | `Donor.GetEventInfo` writes `UserDetails.IsDMSAccess = 1` for every account with the caller's e-mail on each read |
| 15 | `EMS.AutoEventCompleted` (an UPDATE) runs inside the read procedures `GetEventDetailsByDonorAdmin` and `GetEventInformation` |
| 16 | Cross-database reads: `GetCommittmentsForConfirmation` and `GetExploreEventDetails` read `optionccom.dbo.Organization_BASE` (organisation name of the event) |
| 17 | Two status lookups disagree for the stored values (`EMS.Status` 2 Active / 3 Completed vs `Event.EventStatus` 2 Published / 3 Suspended); "Current Status" shows the wrong word. The writer (EMS editor, auto-complete) uses `EMS.Status` |
| 18 | Raised amount differs by screen: `EventDonationAmount` counts gift estimates, `GetEventDetailsByDonorAdmin` does not |
| 19 | Single donor view shows New York / United States for donors without a state / country (`ISNULL(PhysicalState,33)`, `ISNULL(PhysicalCountry,1)`); no membership check of the donor |
| 20 | Categories: duplicate check counts deleted rows (a deleted name can never be re-added) and the global row; letters-only rule only in the browser (blocks spaces in normal names); delete has no org check |
| 21 | Deactivated in-kind items (`IsActive = 1`) are still offered in the in-hand form and Make Donation |
| 22 | `Event.Events` has no primary key or index; every Donor list scans it; the in-hand / donation tables have no foreign keys or secondary indexes |
| 23 | Event settings flag `IsShow` is read in opposite ways by the settings page and the donor cards; insert path of `UpdateEventFundStatus` drops `IsEventSurvey`; lists are positional CSV |
| 24 | Dead legacy event editor: missing view, missing procedures, hard-coded org / user ids, client file name used for the upload, public `SaveUniqueFile` |
| 25 | `@IsCoOrdinator` / `@CoOrdinatorUserId` parameters in 11 procedures are never passed by any caller (dead filter on `Event.Events.DonorManager`) |
| 26 | Every grid returns the whole set and pages / sorts / searches in the browser (`GetDonationDetails`, `get-committment`, single donor, categories) |
| 27 | Money handling only on the client: min $1, 8-digit integer part, any number of decimals accepted by the pattern; gift estimate may be 0; no server check of amount, quantity or dates |
| 28 | Message typos used as texts: "Falied", "Saved Falied.", "Committed Falied.", "Email is exists already.", "In amount field length should be with in 8.", title " Donation Details" with a leading space |

---

## 4. Out of scope or dead (with evidence)

| Item | Evidence | Disposition |
|---|---|---|
| Legacy Donor event editor (`event-add`, `Events`, `event-details`, `SaveEventDetails`, `DeleteEventDetails`, `UploadFiles`, `SaveUniqueFile`) | View missing; `Donor.GetEventDetails` / `Donor.SaveEventDetails` missing in DB; hard-coded ids | Re-specified from `Event.Events` and the EMS editor (1.8) |
| `Donor.EventDetails`, `Donor.GiftOrCashInHand`, `Donor.Ref_Commitments`, `Donor.Ref_Donations`, `Donor.RecurringTransaction`, `dbo.Ref_InHandChequeDetails` | 0 rows; no reader in the phase-2 procedures (grep) | Leave |
| `DonationDetailsController.GetDonationDetails` (MVC demo data), `AddToCartDonation`, `MakeDonation`, `DMS_DonationsController.Index` | No view / demo DataSet, not called by the pages | Drop |
| `RecentCommitments.cshtml`, `DonorDonations.cshtml` | Static shells, no data script | Drop |
| Event Share / Invite Donors page (`event-share`) | Invite button not wired | Phase 4 (D-B.6/7 family) |
| Event list admin, upcoming events, event settings, donor events, explore event, share, wishlist | `GetEventListByAdmin`, `get-upcoming-event-details`, `GetAllevents`, `SaveEventFundstatus`, `GetEventInformation`, `get-explore-event-details`, `AddWishList` | Phase 4 (on the phase-2 event record) |
| Make Donation online part, frequencies, `save-donation-details`, `Update-donation-details`, `get-donation-info`, MattMoney calls, `fetch-commitmentamount-details` edit page, wishlist payment, My Giving, failed donations, `Donor.Prayers` | Payment gateway | Phase 3 |
| Co-ordinator filters (`@IsCoOrdinator`, `DonorManager`) | No caller passes them | Drop |
| Volunteer link / count on events (`NoofVolunteersRequired`, `Volunteer.VolunteersDetails_Ref`) | Volunteer ignored | Drop |
| Sponsors and photo gallery on explore (`Event.Sponsors`, `EMS.PhotoGallery`) | EMS data, explore page only | Phase 4 decides |
| `Donor.GetEventTotalAmount`, `Donor.GetEventDOnors` | No caller in the phase-2 pages (`GetEventDOnors`: giving-tree report) | Phase 7 / not used |
| Reports and dashboards reading the phase-2 tables (`ReportDonationSummary`, `ReportOrgDonationSummary`, `ReportEventDonationSummary`, `ReportIndividualDonation`, `ReportFamilyDonation`, `ReportGroupDonation`, `ReportDonorList`, `GetAdminDashboardDetails`, `FetchDonorDashboardDetails`, `GetTopDonorDetails`, `GetTreeDonation`, `TreeDonationOnGroup`) | Read `InKindOrCashInHand`, `Commitments`, categories | Phase 7 (must read the same tables) |

---

## 5. Questions the legacy cannot answer

1. **Where Donor's own events live.** The owner decided "Donor keeps its own event record (`Donor` schema)", but the legacy event record is the EMS table `Event.Events` (72 rows, no primary key) with items in `Event.InKindRequests` (43), and every legacy donation, pledge, wishlist, share and setting row stores those `EventID` / `ItemID` values; the database rule 1.1 says reuse an existing table, and the Event service has just created `dbo.Event` in the same database with ids 1 and 2 that collide with legacy event ids. Choose: (a) reuse `Event.Events` / `Event.InKindRequests` as Donor's event tables (guarded key and indexes added, legacy rows keep working); (b) new `Donor.Event` / `Donor.EventItem` tables seeded once from the legacy rows with the same ids, so existing donations still resolve; (c) new empty tables, legacy donations to events keep a dangling `EventId`.
2. **Meaning of "show raised amount" (`Donor.EventFundRaisingStatus.IsShow`).** The settings page stores 0 for "Show" checked, the donor event cards show the amount when the value is 1, and a missing row means 1. Which value means "show" (all 8 stored rows are 1)?
3. **First password of a donor created from the in-hand form** (legacy: generated password mailed in clear; mail is off; phase 1 decided the Admin types the password in Add Donor and imported donors get none). The in-hand form has no password field: create the account without a usable password (as import), or add a password field (as Add Donor)?
4. **Existing event images.** Cover images are file names under the legacy `Attachment/EcoSystem/EMSCoverImage/` (19 events); the files are not in the database. Are they copied into Donor's file root (`ApplicationFilePath:Doc_BasePath`), or do legacy events show no image?

---

## 6. Coverage list

### 6.1 API routes in scope (legacy -> phase-2 disposition)
```
get-donationcommon-values         DMS_Donations.GetDonationCommonValues       Donor.GetDonationCommonFields (+GetDonorsByOrganization)   build
GetDonationDetails                DMS_Donations.GetDonationDetails            Donor.GetDonationDetails                                   build
update-check-payment              DMS_Donations.UpdateChequePayment           Donor.UpdateChequePayment                                  build
get-online-donation-history       DMS_Donations.GetOnlineDonationHistory      Donor.GetOnlineDonationHistory                             build (reads phase-3 Donor.Donations)
GetInhandDetails                  DMS_Donations.GetInhandDetails              Donor.GetInhandDetails                                     build
fetchgroupmembers                 DMS_MyProfile.FetchGroupMembers             Donor.FetchGroupMembersDetails                             build
SaveInHandsByAdmin                DMS_Donations.SaveInHandsByAdmin            Donor.DonorRegister (new donor), Donor.SaveInHandsDetails  build (no mail, Q3)
Login/SentPasswordToNewUser       MVC mail                                    -                                                          drop (mail off)
get-committment                   DMS_Donations.GetCommittments               Donor.GetCommittments                                      build
get-committment-status            DMS_Donations.GetCommittmentsStatus         Donor.GetPledgesStatus                                     build
get-inkind-committment            DMS_Donations.GetInkindCommittmentDetails   Donor.GetCommittmentsForConfirmation (1)                   build
confirm-Inkindcommittment-admin   DMS_Donations.ConfirmInkindDonations (POST) Donor.GetCommittmentsForConfirmation (2)                   build
getorgdonation-category           DMS_Donations.GetOrgDonationPurposeView     Donor.GetOrganizationDonationCategory (1, 2, list)         build
GetOrganizationCategory           DMS_MyProfile.GetOrganizationCategory       Donor.GetOrganizationCategory                              build
get-individual-donor-donation-details DMS_MyProfile (GetIDDonatioDetails)     Donor.GetIndividualDonorDonationDetails                    build
GetDetailsforDonation             DMS_Events.GetDetailsforDonation            Donor.GetDetailsforDonation                                build (in-kind part; categories / groups shared with phase 3)
save-committment (POST)           DMS_Events.SaveCommittment                  Donor.SaveCommittments                                     build
get-commitment-details            DMS_MyActivities.GetCommitmentDetails       Donor.GetPledges (0) + view Donor.DonorCommitments         build
Delete-commitment-details         DMS_MyActivities.DeleteCommitments          Donor.GetPledges (2 item, 3 money)                         build (money delete touches phase-3 rows)
fetch-commitmentamount-details    DMS_MyActivities.FetchCommitmentAmountDetails Donor.GetEventInfo (1)                                   phase 3 (money pledge edit)
get-event-info                    DMS_EventDonation.GetEventInfo              Donor.GetEventInfo                                         phase 3 (Make Donation header)
get-group-donations               DMS_MyProfile.GetGroupDonations             Donor.GetGroupDonationByGroupAdmin                         build (carried from phase 1)
/DonorManagement/EventDetails/SaveEventDetails, DeleteEventDetails, UploadFiles, SaveUniqueFile  MVC  Donor.SaveEventDetails / Donor.GetEventDetails (missing)  rebuild as Donor events (Q1)
save-event / get-event-donation-inkind-items (EMS API)  EMS_Event / EMS_Donations  EMS.Event_UpdateEventDetails, EMS.DonationInKindItems  source of the event and item fields; rebuild in Donor
GetEventListByAdmin, get-upcoming-event-details, GetAllevents, SaveEventFundstatus, GetEventInformation, get-explore-event-details, AddWishList  DMS_Events  phase 4
save-donation-details, Update-donation-details, get-donation-info, update-echeck-payment, add-mmaccount-info  DMS_EventDonation  phase 3
```

### 6.2 MVC page routes in scope
```
donation-list, in-hands, donorcommitment-list, commitment-confirm, GetOrgdonationpurpose, single-donations   (Admin)   build
my-committments, donation?IsInkind=1&eventid= (in-kind panel of Make Donation)                               (Donor)   build
event-add, events, event-details (dead), event-list, upcoming-events, eventsetting, event-share               rebuild editor in phase 2; screens phase 4
add-to-cart, make-donation (no view)                                                                          drop
```

### 6.3 Legacy procedures, views and functions in scope
```
Donor.GetDonationCommonFields
Donor.GetDonationDetails
Donor.UpdateChequePayment
Donor.GetOnlineDonationHistory               (reads phase-3 table)
Donor.GetDonorsByOrganization                (replaced by Donor.fn_OrganizationMember, phase 1)
Donor.GetInhandDetails
Donor.FetchGroupMembersDetails
Donor.SaveInHandsDetails
Donor.DonorRegister                          (in-hand new-donor path)
dbo.GENERATEPWD, dbo.EncryptUserPassword     (not reproduced)
dbo.System_PopString                         (CSV helper, not reproduced)
Donor.GetCommittments
Donor.GetPledgesStatus
Donor.GetCommittmentsForConfirmation
Donor.GetOrganizationDonationCategory
Donor.GetOrganizationCategory
Donor.GetIndividualDonorDonationDetails
Donor.GetDetailsforDonation                  (in-kind part)
Donor.SaveCommittments
Donor.GetPledges
Donor.GetEventInfo                           (ActionId 1 phase 3; 2 phase 4; header phase 3)
Donor.GetGroupDonationByGroupAdmin           (carried from phase 1)
Donor.UpdateEventFundStatus                  (table phase 2, screen phase 4)
Donor.GetEventDetailsByDonorAdmin, Donor.GetUpComingEventDetails, Donor.GetEventInformation, Donor.GetExploreEventDetails   (event readers, phase 4)
EMS.Event_UpdateEventDetails, EMS.Event_GetEventDetailsById, EMS.DonationInKindItems, EMS.AutoEventCompleted              (legacy event writers, source of rules)
Donor.GetEventDetails, Donor.SaveEventDetails (referenced by the MVC editor, not in the database)
Views: Donor.InKindDonations, Donor.EventFundedDonations, Donor.OrganizationFundedDonations, Donor.OverAllDonations, Donor.DonorCommitments
Function: Donor.EventDonationAmount
Not used by phase-2 pages: Donor.GetEventTotalAmount, Donor.GetEventDOnors
```
Count: 25 procedures read for phase 2 (21 Donor + 4 EMS), 2 missing, 5 views, 1 function; 6 phase-4 / unused readers listed.

### 6.4 Tables touched
```
Write:      Donor.InKindOrCashInHand (81), Donor.Ref_InHandCashDetails (46), Donor.Ref_InHandChequeDetails (15), Donor.Ref_InKindOrGiftDetails (27),
            Donor.Commitments (19), Donor.OrgDonationPurposeCategory (51), Donor.EventFundRaisingStatus (8),
            event record and items (Q1: Event.Events (72) / Event.InKindRequests (43) or new Donor tables)
            dbo.UserDetails, Donor.Ref_DonorDetails (in-hand new donor; phase-1 rules)
Read:       Donor.Donations (664, phase 3), Donor.Prayers (42, phase 3), EMS.Status (4), Event.EventStatus (7),
            dbo.Organizations, Donor.GroupsDetails, Donor.DonorGroupMembers, dbo.States_Full, dbo.Countries
Phase 4:    Donor.MyWishlist, Donor.EventsSharedViaGroup, Donor.EventShareTreeView, Event.Sponsors, Event.EventSponsors, EMS.PhotoGallery
Not Donor:  dbo.Event, Event.EventDetail, Event.EventSetting, Event.EventImage and the other Event.* tables created today by the Event service
Dead:       Donor.EventDetails, Donor.GiftOrCashInHand, Donor.Ref_Commitments, Donor.Ref_Donations, Donor.RecurringTransaction, dbo.Ref_InHandChequeDetails
Other DB:   optionccom.dbo.Organization_BASE (read by two legacy procedures; not to be used)
```
