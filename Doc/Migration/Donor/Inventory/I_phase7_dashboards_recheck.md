# Donor phase 7 "Dashboards" - legacy analysis (facts only)

Date 2026-11-19. Read only: nothing in the legacy source or in any database was changed (SELECT, OBJECT_DEFINITION, sys.* and INFORMATION_SCHEMA only). No personal data is copied here: counts and organisation ids only.
Sources:
- `LEG` = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem` (`ECOSystem` MVC, `ECOSystem.API`, `ECOSystem.Framework`, `ECOSystem.DBEngine`).
- `DB` = `optionccom_ed` on the dev server. The procedures `Donor.FetchDonorDashboardDetails`, `Donor.GetAdminDashboardDetails`, `dbo.GetSuperAdminDashboardDetails`, `Donor.GetPledges`, `Donor.FetchAllFailedTransactions`, `Donor.FetchLoginOrganizationPermissionDetails`, the functions `Donor.EventDonationAmount`, `Donor.GetEventAmount_Year`, `Donor.IsThisMonthEvent` and the views `Donor.OverAllDonations`, `EventFundedDonations`, `OrganizationFundedDonations`, `InKindDonations`, `DonorCommitments`, `DonorDetails` were read with OBJECT_DEFINITION. The line numbers given for a procedure or view refer to that definition text (line 1 = first line of OBJECT_DEFINITION); the dumps themselves are not kept in the repository.
- Part 1 is item D-A.15 (Donor dashboard, role 3); part 2 is item D-A.16 (Admin dashboard, role 2) and the counters of the Super Admin dashboard (role 1; the organisation grid of that page was built in phase 1).

---

## Part 1 - D-A.15 Donor dashboard (role 3)

Facts only. Paths are relative to `LEG = D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`.
Short names: VIEW = `ECOSystem\Views\Login\EndUserDashboard.cshtml`, JS = `ECOSystem\wwwroot\assets\js\scripts\pages\donor-dashboard.js`, LAYOUT = `ECOSystem\Views\Shared\_Layout.cshtml`, MVCC = `ECOSystem\Controllers\LoginController.cs`, APIL = `ECOSystem.API\Controllers\DMS_LogInController.cs`, APIA = `ECOSystem.API\Controllers\DMS_MyActivitiesController.cs`, REPA = `ECOSystem.API\Data\DMS_IMyActivitiesRepository.cs`, REPL = `ECOSystem.API\Data\IDMS_LogInRepository.cs`.

### 1.1 Screen

MVC route `user-dashboard` (`ECOSystem.Framework\CommonURLRouting.cs:143`), action `LoginController.EndUserDashboard` (MVCC:543-552). Also rendered by `switch-role?type=donor` (MVCC:476-520, `return View("EndUserDashboard")`) and by sign-in landing when the role is not 1/2 (MVCC:377-382). Page title `ViewData["title"] = "Donor Dashboard"` (VIEW:9); the header block is commented out (VIEW:95-101).

#### Top cards (VIEW:105-180)
| Card header | Sub-labels | Element | Source | Format |
|---|---|---|---|---|
| Amount Donated (VIEW:111) | "Year to Date" / "Overall" | `#hYeartoDate`, `#hOverAll` | `fundsGiven[0].yeartoDate`, `.overall` (JS:27-28) | `Intl.NumberFormat('en-US',{style:'currency',currency:'USD'})` (VIEW:623-626); null -> 0 -> `$0.00` |
| Gifts Donated (VIEW:133) | "Gifts Count" / "Estimated Amount" | `#lblGiftCount`, `#lblGiftAmount` | `fundsGiven[0].giftQuantity` (raw int), `.giftAmount` (currency) (JS:29-30) | count unformatted; amount USD |
| Active Events (VIEW:155) | "Overall" | `#hAcEvents`, a link to `/event` (VIEW:159) | `activeEventCount` (JS:37) | raw int, default text `0` |
| Commitments (VIEW:170) | "Overall" | `#hCommitments`, a link to `/my-committments` (VIEW:174) | `commitment` (JS:41) | raw int, default `0` |

If `fundsGiven` is empty, the first two cards stay blank (JS:26 guard, no else).

#### "Donations" card (VIEW:182-199)
Card title "Donations"; note "* Indicates an organization donations" (VIEW:189). Highcharts 3D donut in `#container` (JS:117-161): title "Recent 10 Donations", `innerSize:100`, `depth:45`, `alpha:45`, series name "Amount", point label `donationFor + "-" + paymentMethod + "(" + dateDonated + ")"`, value `amount` (JS:124). Empty: `<div class="error-title">No data available</div>` (JS:156-160). Highcharts credits hidden (VIEW:31-33). Scripts: highcharts, highcharts-3d, exporting, export-data, accessibility (VIEW:434-438).

#### "Invitation for events" card (VIEW:200-221)
Columns: "Event Name" (link `/event-info?EventId={eventId}`, text eventName), "Invited By " (sharebyname), "Group Name" (groupName) (JS:105-109). Empty: "No data available in table" colspan 3 (JS:113).

#### "Recent 10 Commitments" grid (VIEW:223-257)
Columns: "Action", "Event Name", "Group Name", "Item Name", "Committed Date ", "Committed Quantity", "Committed Amount" (right aligned) (VIEW:235-241).
- Action, in-kind row (`isInkind == 1`): Edit link `/donation?IsInkind=1 &eventid={eventId}` (note the space) + Delete -> `AlertDeleteCommitments1(..., commitmentId)` (JS:51-52).
- Action, money row: Edit link `/donation?TransactionId={donationId}` + Delete -> `AlertDeleteMoneyCommitments1(..., donationId)` (JS:54-55).
- Date = `commitmentDate` string as returned (mm/dd/yyyy, style 101); quantity raw; amount USD (JS:57-62).
- Empty: "No data available in table" colspan 7 (JS:67).
- "View More" button -> `/my-committments` (VIEW:248-252), always visible.

#### "Recent 10 Donations" grid (VIEW:258-287)
Columns: "Event Name" (donationFor), "Group Name" (groupName only when `donorTypeId == 2`, else or null "-"), "Donation Type" (paymentMethod, raw), "Donation Date" (dateDonated string), "Amount" (USD, right aligned) (JS:79-89). A commented View action to `/donor-donations` (JS:83).
Empty: "No data available in table" colspan 5 (JS:96); "View More" (`#dvrecentdonation`, -> `/my-giving`, VIEW:279-283) hidden when empty (JS:91, 94).

#### Modals
- "You Have Events In Your Wishlist" / body "Would you like to Review?" / Yes -> `/addtowishlist`, No closes (VIEW:316-342). Opened by `_ShowModal()` when `check-wishlist-exists` returns count > 0 (VIEW:451-471).
- "Failed Donations" (static backdrop, VIEW:377-429), tabs "Online Donations" / "Inhand Checks" (the second carries `active` in markup). Online grid: "Event Name", "Donation Category", "Reference Id", "Failed Reason", "Failed Date", "Amount" (VIEW:403-408). Cheque grid: "Event Name", "Donation Category", "Check Date", "Check Number", "Reason", "Check Amount" (VIEW:416-421). DataTables: order col 0 asc, page 25, lengths 25/50/75/All (VIEW:565-622).
- "Save Life" modal `#default` (VIEW:290-315): static text and image `/assets/images/module/enduser/event-bg-4.jpg`; nothing on this page opens it (only `my-giving.js` targets `#default`, for its own page). Dead.
- "Send FeedBack" modal `#modalReplyFeedback` (VIEW:343-376): no opener, Send button only dismisses. Dead.

#### Once-per-session popups
`HttpContext.Session["EndUserModal"]` is set to "1" at sign-in (MVCC:100), on `admin-dashboard` (MVCC:534) and on switch to admin (MVCC:504). `EndUserDashboard` (MVCC:546-549) and switch to donor (MVCC:509-512) flip it to "2" and put `TempData["_ShowModal"] = "_ShowModal();"`. The view then emits (VIEW:629-637) `GetFailedDonationdetails();` + `_ShowModal();`. So both the failed-donations modal and the wishlist modal run once after sign-in, and again after each visit to the admin dashboard. `GetFailedDonationdetails()` at document ready is commented out (VIEW:444).

### 1.2 Scripts and routes

Every route literal used by the page, its scripts and the layout script that also calls the endpoint:

| Literal | Kind | Where | Parameters sent |
|---|---|---|---|
| `donor-dashboard-details` | API GET | JS:16 | `DonorId = $('#Login_UserId').val()` (hidden field, LAYOUT:334) |
| `donor-dashboard-details` | API GET (bell notifications, every page while SwitchRoleId == 3) | LAYOUT:432-433, 446-491 | same `DonorId` |
| `Delete-commitment-details` | API GET (deletes) | JS:192 (money), JS:239 (in-kind) | `DonorId`, `DonationId`, `ActionId: 3` / `DonorId`, `CommitmentId`, `ActionId: 2` |
| `check-wishlist-exists` | API GET | VIEW:455 | `DonorId` (session value rendered into the script, VIEW:456) |
| `FetchAllFailedDonations` | API GET | VIEW:486 | `DonorId` (session rendered, VIEW:487) |
| `Login/CheckUserIDSession` | MVC POST | `CommonFunction.js:4`, called VIEW:442 | none |
| `/donation?IsInkind=1 &eventid={id}` | nav | JS:52 | |
| `/donation?TransactionId={donationId}` | nav | JS:55 | |
| `/donation?IsInkind={val}` | nav, `Donate(val)` | VIEW:448-450, never called on the page | |
| `/event-info?EventId={id}` | nav | JS:106 | |
| `/event` | nav | VIEW:159 | |
| `/my-committments` | nav (card + View More) | VIEW:174, 250 | |
| `/my-giving` | nav (View More) | VIEW:281 | |
| `/addtowishlist` | nav (wishlist modal Yes) | VIEW:329 | |
| `/donor-donations` | commented out | JS:83 | |
| `/group-list?GroupId=&GMemberId=&GotoInvitation=1` | nav from bell (layout) | LAYOUT:493-495 | |

MVC route constants: `addtowishlist`, `my-committments`, `my-giving`, `event`, `event-info`, `donation` (`ECOSystem.Framework\CommonURLRouting.cs:122-128`). API route constants: `DMS_CommonVariables.cs:323` (`~/FetchAllFailedDonations`), :352 (`~/Delete-commitment-details`), :358 (`~/check-wishlist-exists`), :397 (`~/donor-dashboard-details`).

Delete flow (JS:168-260): SweetAlert title "Do you want to delete this commitment?", text "", buttons "Yes" / "No"; on success response `'200'` -> toastr "Deleted Successfully." title "Commitment", then `FetchDashboardDetails()` after 1 s; otherwise "Deleted Falied." (typo in legacy) title "Commitment". The "Deleted Successfully." / "My Pledges" arguments passed to the Alert functions are unused.

Dead helpers: `Showwishlist()` is `alert()` (VIEW:476-480); `Donate(val)` (VIEW:448-450); `<input id="UserId">` (VIEW:430) unused by the page script.

### 1.3 API

#### `GET donor-dashboard-details` -> `DMS_LogInController.GetDonorDashboardDetails(int DonorId = 0)` (APIL:89-124)
Class `[Authorize(JwtBearer)]` (APIL:34) but no check that `DonorId` belongs to the token. Calls `[Donor].[FetchDonorDashboardDetails] @DonorId` (REPL:124-137, DataSet). Maps by index (APIL:107-114):

| Model property (JSON name) | Table index used | What that index actually is (procedure order) |
|---|---|---|
| `FundsGiven` (`fundsGiven`) | 0 | #1 funds given |
| `Commitment`, `ActiveEventCount` | 1, row 0 | #2 counts |
| `DonorCommitmentDetails` | 2 | #3 commitments list |
| `RecentDonations` | 3 | #4 **TOP 5 by Amount DESC** |
| `GroupInvitation` | 4 | #5 TOP 10 recent donations |
| `EventInvitation` | 5 | #6 unread group invitations |
| (none) | 6 | #7 event invitations, never read |

Model: `ECOSystem.API\Models\DMS_Donor.cs:56-66` (DataTables + two ints; a `RecentGiftCommitments` line is commented out, APIL:109). Exceptions are logged and an empty/partial object is returned (APIL:116-123).

#### `GET Delete-commitment-details` -> `DMS_MyActivitiesController.DeleteCommitments(DonorId, CommitmentId, ActionId, DonationId)` (APIA:163-195)
If `DonationId > 0` sends `@DonationId`, else `@CommitmentId`; always `@DonorId`, `@ActionId` (all from the query string). Calls `[Donor].[GetPledges]` with `ExecuteCommandAsync` (REPA:62-76). Returns JSON string "200" on success, "203" on failure (`CommonVariable.cs:1548-1551`), "" on exception.
`Donor.GetPledges` (:10-17): ActionId 2 -> `DELETE FROM Donor.Commitments WHERE CommitmentId=@CommitmentId AND IsItemReceived=0` (no DonorId filter); ActionId 3 -> `DELETE FROM Donor.Donations WHERE DonationId=@DonationId AND DonorId=@DonorId`; then selects the commitment list (unused by the caller). Hard deletes.

#### `GET check-wishlist-exists` -> `Checwishlistexists(int DonorId = 0)` (APIA:368-391)
`REPA:195-199`: static SQL built by concatenation: `select count(WishlistId) as count from donor.MyWishlist where DonorId = {DonorId} and IsDeleted = 0`. Returns serialized DataTable as a JSON string; the page parses it with `jQuery.parseJSON` and reads `result[0]["count"]` (VIEW:462-463).

#### `GET FetchAllFailedDonations` -> `FetchAllFailedDonations(int DonorId)` (APIA:421-441)
Calls `[Donor].[FetchAllFailedTransactions] @DonorId, @ActionId = 1` (REPA:122-134). Returns serialized DataSet string.
Procedure ActionId 1 (:10-28): Table = `ACH.FailedTransactionInfo` joined to `Donor.Donations`/`Event.Events`/`Donor.OrgDonationPurposeCategory`, filter `MMUserID = (UserDetails.MM_UserId of @DonorId)` and `ISNULL(DS.IsTransactionCompleted,0) = 1`; columns RefId, TotalAmount, ResultDetails, Paymentfaileddate (101), EventName, CategoryName; no order. Table1 = `Donor.Ref_InHandChequeDetails` + `InKindOrCashInHand` where `DonationType = 3 AND DonatedDonorId = @DonorId AND IsChequeStatus = 2` (bounced); columns EventName, SubmittedOn, ChequeDate (101), ChequeAmount, ChequeNumber, ChequeId, IsOrgDonation, Description, Reason, CategoryName; no order. Modal opens with the online tab if Table has rows, else the cheque tab if Table1 has rows (VIEW:534-541).

### 1.4 Procedure `[Donor].[FetchDonorDashboardDetails] @DonorId INT`

It returns **7** result sets, not 6. No org parameter: everything is across all organisations of the donor.

Pre-step (:9-18): `#TempOrgId` = `Donor.Ref_DonorDetails` rows of the donor with `Isaccepted = 1 AND IsDMSAccess = 1 AND IsDeleted = 0` (OrgId, IsSubscribed) UNION-by-two-inserts `dbo.UserDetails` row of the donor with `IsDMSAccess = 1 AND IsDeleted = 0` (home org). Used only for the active event count.

#### Result #1 funds given (:21-34) -> `#FundsGiven(YeartoDate decimal(8,2), Overall decimal(8,2), GiftQuantity int, GiftAmount decimal(8,2), EventDonate int)`
Source view `Donor.OverAllDonations` (UNION ALL of `Donor.Donations` as online rows `IsOnlineDonation = 1`; `Donor.InKindOrCashInHand` + `Ref_InHandCashDetails` (DonationType 1 cash), + `Ref_InKindOrGiftDetails` (2 gift), + `Ref_InHandChequeDetails` (3 cheque) as offline rows `IsOnlineDonation = 0`). The view has no `IsDeleted` filter.
- **YeartoDate** = `SUM(OnlineAmount)+SUM(InHandAmount)+SUM(ChequeAmount)` where `DonorId = @DonorId`; cheque rows only if `ChequeStatus = 1`; online rows only if `PaymentStatusId = 3` (Funded, `Donor.PaymentStatus`) and `YEAR(TransactionOn) = YEAR(GETDATE())`; offline rows only if `YEAR(InHandReceivedOn) = YEAR(GETDATE())` (InHandReceivedOn = `InKindOrCashInHand.ReceivedOn`, also for cheques, not ChequeDate). Calendar year, server clock.
- **Overall** = same sum and status filters, no date filter. Covers event + organisation donations, online (Funded only) + cash in hand + cleared cheques. Gifts contribute 0 (their InHandAmount/ChequeAmount are 0.00). Pending/new/rejected online rows are excluded. Recurring and scheduled `Donations` rows count only when status is 3.
- **GiftQuantity** = `SUM(GiftQuantity)+SUM(InkindQuantity)` of `DonationType = 2` rows, all time.
- **GiftAmount** = `SUM(GiftEstimatedAmount)` of `DonationType = 2` rows, all time.
- **EventDonate** = `COUNT(DISTINCT EventId)` from view `Donor.EventFundedDonations` (online Funded with EventId <> 0 + in-hand non-org with cleared cheques) - not used by the page.
- Any sub-select with no rows gives NULL (each has `GROUP BY DonorId`).

#### Result #2 counts (:38-57) -> `#CommitmentCount`
- **CommitmentCount** = `COUNT(EventId)` from view `Donor.DonorCommitments` where `DonorId = @DonorId`, no other filter. The view = `Donor.Commitments` not received (`ReceivedOn IS NULL AND IsItemReceived = 0`, in-kind, `IsInkind = 1`, Amount 0.00) UNION ALL `Donor.Donations` with `DonationFequency = 2` (One Time (Schedule), `Make_Donation.cshtml:304-308`) and `FuzeId IS NULL` (money, `IsInkind = 0`, CommittedOn = TransactionOn). The view's EventId is `Ev.EventId` from a LEFT JOIN, so an organisation-level scheduled donation (EventId 0) has NULL EventId and is not counted by `COUNT(EventId)`, while it is listed in result #3.
- **ActiveEventCount** = `COUNT(E.EventId)` from `Event.Events` joined to `#TempOrgId` where `O.IsSubscribed = 1 AND E.IsFundRaisingEvent = 1 AND Org.IsDMSAccess = 1 AND E.Status IN (1,2)` (Planning, Published; `Event.EventStatus`) `AND E.IsDeleted = 0`. No date filter (no StartDate/EndDate test). LEFT JOINs to `dbo.MattMoneyDetails` and `Donor.EventFundRaisingStatus` are not used in the filter or output.
- YeartodateCommitted (`YEAR(CommittedOn)` = current) and YeartodateActiveEventCount (`YEAR(StartDate)` = current) are computed but not used by the API.

#### Result #3 commitments list (:61-62)
`SELECT DonorId, GroupId, DonationId, CommitmentId, DonorTypeId, EventId, EventName, ItemName, CommittedQuantity, CONVERT(VARCHAR, CommittedOn, 101) AS CommitmentDate, Amount, IsInkind, GroupName FROM Donor.DonorCommitments WHERE DonorId = @DonorId ORDER BY CommittedOn DESC`. **No TOP**: all rows. GroupName = '' for DonorTypeId 1, GroupName for 2, NULL otherwise.

#### Result #4 top 5 donations (:68-114), comment "Get top 5 donations"
`TOP 5` from `Donor.OverAllDonations` LEFT JOIN `Event.Events`, `Donor.GroupsDetails`, `dbo.Organizations`; same donor/status filter as Overall; `ORDER BY Amount DESC` (date ordering commented out). Columns: DonationId, DonorId, EventId, OrganizationId, GroupName, DonorTypeId, IsOnlinedonation, DonationType, DonationFor, Amount, dateDonated, PaymentMethod.
- DonationFor: online -> EventName if EventId <> 0 else `'*' + OrganizationName + ' (' + OrganizationId + ')'`; offline -> EventName if IsOrganizationDonation = 0 else the same `*Org (id)` text. The `*` is what the "* Indicates an organization donations" note explains.
- Amount: online OnlineAmount; offline cash InHandAmount, gift GiftEstimatedAmount, cheque ChequeAmount; `ROUND(...,2)`.
- dateDonated: `CONVERT(varchar, TransactionOn|InHandReceivedOn, 101)` (mm/dd/yyyy).
- PaymentMethod: online '' if empty, 'By eCheck', 'By CC' (only for literal 'eCheck' / 'Credit Card'; other stored values give NULL); offline 'By Cash' / 'By Gift' / 'By Cheque'.
- **This is the table the page shows as "Recent 10 Donations"** (API index 3).

#### Result #5 ten recent donations (:116-162)
Same as #4 with `TOP 10 ... ORDER BY TransactionOn (online) / InHandReceivedOn (offline) DESC`. API puts it into `GroupInvitation`; the dashboard does not use it; the layout bell reads it as group invitations (LAYOUT:458-482).

#### Result #6 unread group invitations (:165-166)
`SELECT GroupId, GMemberId, CONVERT(varchar, InvitedDate, 101) AS InvitedDate FROM Donor.DonorGroupMembers WHERE DonorId = @DonorId AND IsDeleted = 0 AND IsReaded = 0 AND IsSuperAdmin = 0`. API puts it into `EventInvitation`; the page renders it in "Invitation for events" reading eventId/eventName/sharebyname/groupName, which this table does not have.

#### Result #7 invitation for events (:169-193), never reaches the UI
`#tempGroup` = groups where the donor is an active member (`DonorGroupMembers` with `IsGroupMemberExit = 0 AND IsDeleted = 0 AND StatusId = 2 AND Issubscribed = 1`, `GroupsDetails.IsDeleted = 0`). `#SharedEventsByGroup` = `Donor.EventsSharedViaGroup` rows for those groups, grouped by (EventId, GroupId), with `Sharebyname` = comma list of `UserDetails.FirstName + ' ' + LastName` of every sharer (`FOR XML PATH`, not entity-safe). Output `TOP 5 EventId, EventName, GroupId, GroupName, EventDescription, Sharebyname ORDER BY G.GroupId`. No event status, deleted or date filter.

### 1.5 Rules (as implemented)

- Scope: one donor, `DonorId` from the browser; all organisations; no org filter anywhere in the procedure.
- Funded = online `PaymentStatusId = 3`; cheque `ChequeStatus (IsChequeStatus) = 1`; cash always counts; gifts count in the Gifts card only (quantity + estimated amount, all time).
- YTD = calendar year of `GETDATE()` on `Donations.TransactionOn` (online) and `InKindOrCashInHand.ReceivedOn` (offline).
- Commitments = open in-kind commitments (not received) + one-time scheduled money donations without FuzeId. Count excludes rows with NULL EventId.
- Active events = fundraising events with status Planning or Published, not deleted, of organisations where the donor is accepted with DMS access and subscribed (or home org with DMS access and subscribed), org with DMS access.
- Failed donations (popup, once per session): online failures from `ACH.FailedTransactionInfo` by the donor's MattMoney user id; bounced cheques (`IsChequeStatus = 2`).
- Wishlist popup (once per session): count of `Donor.MyWishlist` rows of the donor with `IsDeleted = 0` > 0.
- Formats: currency en-US USD; dates mm/dd/yyyy strings from SQL; counts raw.

### 1.6 Defects

1. **Wrong table index mapping** (APIL:110-112): `RecentDonations = Tables[3]` is the TOP 5 by amount, not the 10 most recent; `GroupInvitation = Tables[4]` is the 10 recent donations; `EventInvitation = Tables[5]` is unread group invitations; Tables[6] (event invitations) is never read. Effects: "Recent 10 Donations" grid and chart show the 5 largest donations; "Invitation for events" renders `undefined` cells and `/event-info?EventId=undefined` links when the donor has unread group invitations (JS:105-108); the layout bell (LAYOUT:458-482) counts recent donations as invitations and builds `GoToInvitedGroup(groupId, undefined, 1)`.
2. "Recent 10 Commitments" has no TOP 10 in SQL (proc :61) and no limit in JS (JS:49): all rows shown.
3. CommitmentCount uses `COUNT(EventId)` over a LEFT-JOINed EventId (proc :39, view :4, :15): organisation-level scheduled donations are listed but not counted.
4. `decimal(8,2)` temp columns (proc :9): YTD/Overall/GiftAmount >= 1,000,000.00 overflow and fail the whole procedure; the API swallows it (APIL:116-122) and the page shows blank cards.
5. Views `Donor.OverAllDonations`, `Donor.DonorCommitments`, `Donor.EventFundedDonations` have no `Donations.IsDeleted` filter (9 deleted Donations rows exist in the copy).
6. `PaymentMethod` CASE (proc :92-96, :140-144) returns NULL for stored values other than 'eCheck'/'Credit Card' (the copy holds '0', '4', '5', 'Credit', NULL); JS:86 prints the raw value, so "null" appears in "Donation Type" and in chart labels (JS:124). The safe `Paymentmethod` variable (JS:80) is computed and unused.
7. Unencoded HTML concatenation of eventName, groupName, itemName, sharebyname, donationFor, failed reason etc. (JS:57-59, 84-87, 106-108; VIEW:499-526): stored XSS; `Sharebyname` via `FOR XML PATH` also entity-escapes `&`.
8. After a delete, `FetchDashboardDetails()` appends to the three tbodies without emptying them (JS:70, 99, 115): duplicate rows.
9. Edit URL with a space `/donation?IsInkind=1 &eventid=` (JS:52).
10. Null text: commitments with NULL EventName/GroupName print "null" (JS:57-58).
11. `GetFailedDonationdetails` reads `result.Table.length` outside the `if (result.Table)` guard (VIEW:534) and `result.Table1.length` (VIEW:538): throws when the API returns "" or a missing table; the "no data" row has one cell in a 6-column table (VIEW:510).
12. `_ShowModal` `jQuery.parseJSON(response)` on "" (exception path) throws (VIEW:462).
13. ActiveEventCount can double count an event when the same org is in both `#TempOrgId` inserts (proc :13-17, no DISTINCT); 379 donor/org pairs exist in both sources in the copy, 0 currently qualify on both. Unused LEFT JOINs (proc :41-43, :49-51) can also fan out if those tables ever hold more than one row per org/event (0 today).
14. No date notion in "Active Events" (status only, proc :45).
15. Unused computed columns (EventDonate, YeartodateCommitted, YeartodateActiveEventCount) and unused result #5/#7 work on every call; the layout bell calls the whole dashboard procedure on every page load for role 3 (LAYOUT:432-433).
16. Delete via HTTP GET (APIA:163-166) with `ActionId` chosen by the browser (JS:193, 240); hard DELETE (GetPledges :12, :16).
17. Toast text typo "Deleted Falied." (JS:206, 210, 253, 257).
18. Dead UI: "Save Life" modal (VIEW:290-315), feedback modal (VIEW:343-376), `Donate()` (VIEW:448), `Showwishlist()` (VIEW:476); "View More" for commitments never hidden (VIEW:248) while the donations one is (JS:94).
19. Highcharts title "Recent 10 Donations" (JS:137) over data that is the top 5 by amount (defect 1).

#### Security (parameters from the browser)
- `donor-dashboard-details?DonorId=` (JS:17, LAYOUT:451): any authenticated token reads any donor's totals, commitments, donations and invitations (IDOR). No OrgId is sent or used.
- `Delete-commitment-details?DonorId=&CommitmentId=&DonationId=&ActionId=` (JS:193, 240): ActionId 2 deletes any `Donor.Commitments` row by id with no owner check (GetPledges :12); ActionId 3 deletes any `Donor.Donations` row when the caller also supplies its DonorId (GetPledges :16). State change over GET.
- `check-wishlist-exists?DonorId=` and `FetchAllFailedDonations?DonorId=` (VIEW:456, 487): DonorId rendered from session into the page but accepted from the query string by the API; failed-donation data of any donor readable. `check-wishlist-exists` builds SQL by string concatenation (REPA:198; int parameter, so not injectable, but against the parameter rule).
- JWT token rendered into hidden field / inline script (LAYOUT:341, VIEW:459, 490).

### 1.7 Data in the copy (counts only)

Busy org = OrganizationId 1030 (most `OverAllDonations` rows):
- `Donor.OverAllDonations`: 330 rows, 15 distinct donors; 306 online (Funded status 3: 22; Pending 7: 197; New 0: 86; Rejected 2: 1), 24 offline (cash 15, gift 2, cheque 7 of which cleared 2).
- Rows dated in the current calendar year (2026): 0; latest date 2025-03-08. YTD is $0 for every donor on this copy.
- `Event.Events`: 14, of which 2 fundraising with status 1/2 not deleted.
- `Donor.DonorCommitments` rows on this org's events: 25 (15 in-kind).
- `Donor.Ref_DonorDetails`: 14 not deleted, 1 accepted + DMS access + subscribed.
- `Donor.MyWishlist` on this org's events, not deleted: 9. `Donor.EventsSharedViaGroup` on this org's events: 11.
Whole database: Donations 664, InKindOrCashInHand 81, Commitments 19 (16 open), DonorCommitments view 42 (15 donors, max 14 per donor), money commitments (frequency 2, no FuzeId) 26, MyWishlist 43, EventsSharedViaGroup 14, DonorGroupMembers 59 (15 unread invitations), Ref_DonorDetails 566, ACH.FailedTransactionInfo 26.

### 1.8 Open questions

1. "Recent 10 Donations": follow the label/procedure intent (10 most recent, result #5) or the observed behaviour (top 5 by amount, result #4)?
2. "Invitation for events": show result #7 (event invitations, as the column headers imply) instead of the mis-mapped group invitations? And should the bell (group invitations, result #6) be part of this item or of the layout/notifications item?
3. "Recent 10 Commitments": cap at 10 as labelled, or keep all rows?
4. Commitment count: include organisation-level scheduled donations (fix the NULL EventId) so the count equals the list?
5. Active events: keep status-only (Planning/Published) or add a date window? Should Planning (1) count as active for a donor?
6. Exclude `Donations.IsDeleted = 1` from all totals (the legacy does not)?
7. YTD on server clock calendar year: keep, or use the org's time zone?
8. Keep the once-per-session failed-donations and wishlist popups on the dashboard, and the delete actions in the commitments grid (with owner checks)?
9. Drop the dead "Save Life" and feedback modals?

---

## Part 2 - D-A.16 Admin dashboard (role 2) and the Super Admin counters (role 1)

Facts only, read-only analysis (2026-11-19). Abbreviations:
- MVC = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem\ECOSystem`
- API = `...\EcoSystem\ECOSystem.API`, DBE = `...\EcoSystem\ECOSystem.DBEngine`, FW = `...\EcoSystem\ECOSystem.Framework`
- JS = `MVC\wwwroot\assets\js\scripts\pages\dashboard-admin.js`
- VIEW = `MVC\Views\Login\AdminDashboard.cshtml`, SAVIEW = `MVC\Views\Login\SuperAdminDashboard.cshtml`
- PROC = `Donor.GetAdminDashboardDetails` (in this part, line 3 of PROC is its `CREATE PROCEDURE` line: two header lines come before the definition text)
- SAPROC = `dbo.GetSuperAdminDashboardDetails`
- The other objects read are listed in the Sources at the top.

Event status values (`EMS.Status`): 1 Planning, 2 Active, 3 Completed, 4 Suspended (no 5 exists; 0 events have Status 5).

---

### 2.1 Screen

#### 1.1 How the page is reached
- MVC `LoginController.AdminDashboard(string Name = "")`, route `admin-dashboard` (MVC\Controllers\LoginController.cs:530-535). Only sets session `EndUserModal = "1"`, returns the view. No role check, no `[Authorize]`; the page calls `CheckUserIDSession()` (POST `Login/CheckUserIDSession`, MVC\wwwroot\assets\js\CommonFunction.js:1-21) client-side: if the session is gone, toast "Session is expired. Please Sign In again" (title "Sign In", warning) and redirect to `/Login/Index` after 2.5 s.
- Landed on after sign-in/switch when `SRoleId == 2` (LoginController.cs:372-376) or `type == "admin"` (LoginController.cs:503-506).
- Layout `_Layout` (VIEW:5), page title (ViewData) "Donor Admin Dashboard" (VIEW:6). The header breadcrumb "Donor Admin Dashboard" is commented out (VIEW:193-201).
- `dashboard-admin.js` is loaded by the layout, not by the view (MVC\Views\Shared\_Layout.cshtml:395). Chart.js **v2.9.4** is loaded by the layout (`~/app-assets/vendors/js/charts/chart.min.js`, _Layout.cshtml:394).
- Money formatter: global `formatter = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' })` (MVC\wwwroot\assets\js\catholicapp.scrip.js:462-465) -> `$1,234.56`.

#### 1.2 Widgets, top to bottom (VIEW line, label, element, source)

Row 1 (VIEW:205-251)
| Card (header text) | Sub-label | Element | Value (JS) | Format |
|---|---|---|---|---|
| **Funds Raised** (icon fundraising.png) | "Year to Date" | `#hYeartoDate` | `fundsGiven[0].yearToDateRaisedAmount` or 0 (JS:29) | currency |
| | "Overall" | `#hOverAll` | `fundsGiven[0].overAllRaisedAmount` or 0 (JS:30) | currency |
| **Gifts Received** (bx bxs-gift) | "Gifts Count" | `#lblGiftCount` | `fundsGiven[0].giftQuantity` or 0 (JS:31) | plain integer |
| | "Estimated Amount" | `#lblGiftAmount` | `fundsGiven[0].giftAmount` or 0 (JS:32) | currency |

Both cards' bodies carry the same id `dvFundsDetails` (VIEW:214, 236). Initial value: empty (no "0") until the call returns; if `fundsGiven` is missing the cards stay empty.

Row 2 (VIEW:252-345)
| Card | Sub-label | Element | Value | Format / action |
|---|---|---|---|---|
| **Donors** (bx bx-group) | "Year to Date" | `#lblDonorYeartoDate` link, initial "0" | `donorCounts[0].yeartoDateDonors` (JS:179) | integer; click `ViewTopDonor(1)` -> `/donor-list?Startdate=01/01/{yyyy}&Endddate={M}/{D}/{yyyy}` (VIEW:513-517; note the spelling `Endddate`, which the target action also uses, DonorDetailsController.cs:48) |
| | "Overall" | `#lblDonorOverall` link, "0" | `donorCounts[0].overAllDonors` (JS:180) | click `ViewTopDonor(2)` -> `/donor-list` (VIEW:518-519) |
| **Donor Retention** (retention.png) | "Year to Date" | `#lblyeartodateretention`, "0%" | `donorRetention[0].yeartoDate + "%"` (JS:187) | integer + "%" (see 4.7) |
| | "Overall" | `#lbloverallretention`, "0%" | `donorRetention[0].overAll + "%"` (JS:188) | |
| **Events** (bx bxs-calendar-event) | "Year to Date" | `#lblEventYeartoDate` link, "0" | `eventCounts[0].yeartoDateEvents` (JS:183) | click `ViewTopDonor(3)` -> `/event-list?StartDate=01/01/{yyyy}&EndDate={M}/{D}/{yyyy}&ddlstatus=2` (VIEW:522-523) |
| | "Overall" | `#lblEventOverall` link, "0" | `eventCounts[0].overAllEvents` (JS:184) | click `ViewTopDonor(4)` -> `/event-list` (VIEW:525-526) |
| **Upcoming Events** (bx bx-calendar-check) | (event name) | `#lblIEventName` (h4, hidden) | `immediateEvent[0].eventName` (JS:169) | text |
| | "Goal" | `#lblGAmount` (hidden) | `immediateEvent[0].fundRaisingAmount` (JS:165) | currency |
| | "Raised" | `#lblRAmount` (hidden) | `immediateEvent[0].amount` (JS:166) | currency |

The dates in `ViewTopDonor` are built in the browser: start `01/01/{year}`, end `{month}/{day}/{year}` without zero padding (VIEW:514-515).
Upcoming Events card when `immediateEvent` is empty: name/goal/raised hidden; JS shows `#lblnorecods` (JS:175) but that element is commented out (VIEW:330-331), so the card shows only the headings "Goal" and "Raised" with no value and no empty text.

Row 3 (VIEW:346-385)
- **Statistics** card (VIEW:351): rotated label "Amount" (`#txtAmount`, a `<p>` rotated -90 deg, VIEW:357, not a Chart.js axis title), `#dvdonation` (empty-state host), `<canvas id="line-chart">` (VIEW:359), height 400 px. Details in 1.3.
  - Empty (`chartValue` empty): canvas hidden, `#dvdonation` gets "No data available" (centered), "Amount" hidden (JS:195-203).
- **Target Exceeded** card (VIEW:369): `#dvExceedDonation` inside `<figure>`. Per row of `exceedDonations` (JS:115-140):
  - `<h6>{eventName}</h6>`, then two adjacent bars (`span.block`, each `width:50%`):
    - bar 1 tooltip/title "Goal Amount", text `formatter.format(fundRaisingAmount)` (colour #004d8a),
    - bar 2 tooltip/title "Raised Amount", text `formatter.format(amount)` (colour #94a8cc, `.block:nth-of-type(2)`, VIEW:55-58).
  - A percentage is computed (goal / raised * 100, clamped to 20..80, JS:120-123) and written to a `percentage` attribute, but the code that set the bar widths from it is commented out (JS:141-144): both bars are always 50 % wide.
  - Empty: "No data available" (centered) (JS:146-151).

Row 4 (VIEW:386-418) **Upcoming Events** grid (`table.upcoming-events`, plain HTML table, no DataTables init):
| Column | Value (JS:84-94) | Format |
|---|---|---|
| Action (5 %) | eye icon `bx bx-show-alt`, title "View" -> `/event-info?EventId={eventID}&Isfromadmin=1 &IsfromDashboard=1` (JS:87; note the space after `Isfromadmin=1`) | |
| Event Name | `eventName` | raw HTML |
| Goal (right) | `fundRaisingAmount` | currency |
| Funds Raised (right) | `amount` | currency |
| Event Date | `startDate` (already `MM/dd/yyyy` text from SQL) | as is |
- Shows the first 5 rows (`4 >= i`, JS:83); "View More" button (`a.btn.btn-view`, title "View", `href="/upcoming-events"`, VIEW:409-413) shown only when more than 5 rows came back (JS:98-101).
- Empty: one row `colspan=5` "No data available in table " (trailing space, JS:106-108), View More hidden.

Row 5 (VIEW:419-452) **Top Donors** grid (`#top-donors`):
| Column | Value (JS:43-56) | Format |
|---|---|---|
| Action (5 %) | eye icon, title "View" -> `/single-donations?DonorId={donorId}` (JS:48) | |
| Donor Name | `lastName ? "lastName, firstName" : firstName` (JS:43) | raw HTML |
| Phone Number | `phonenumber` with `/(\d{3})(\d{3})(\d{4})/` -> `(xxx) xxx-xxxx`, else "" (JS:44) | |
| Email | `email` (prints "null" when null) (JS:53) | raw HTML |
| Estimated Gifts Value (right) | `giftAmount` | currency |
| Funds Raised (right) | `amount` | currency |
- First 5 rows shown; "View More" (`href="/top-donor-list"`, VIEW:445-449) shown only when the procedure returned more than 5 rows (it returns at most 6) (JS:61-64).
- Empty: one row `colspan=6` "No data available in table " (JS:71-76), View More hidden.

Modal **"Access Permission Alert !"** (`#loginorgaccess`, VIEW:473-492), button "Close": filled by `GetAccessPermissionDetails()` (VIEW:534-564), see 2.

Hidden `#UserId` = session `UserId` (VIEW:493) (not used by the dashboard script, which uses the layout's `#Login_UserId`).

#### 1.3 "Statistics" chart (JS:245-346)
- Library: Chart.js 2.9.4, `type: 'line'`, `responsive: true`, `maintainAspectRatio: false`, legend `position: 'top'`, `hover.mode: 'label'`, gridlines colour `#dae1e7`, `scaleLabel.display: true` on both axes but no label text (so no axis titles from Chart.js; the "Amount" text is the HTML `<p>`).
- Title: `"Funds Raised in " + new Date().getFullYear()` (browser year), font size 15 (JS:327-331).
- X labels: always the 12 month names `January` .. `December` (JS:293).
- Series: one line per row of `chartValue` (max 10 rows from SQL): `label = eventName`, `data = fundsGiven.split(",")` after `replace(/^,|,$|(,)+/g, '$1')` (removes a leading/trailing comma and collapses repeats), `borderColor = themeColors[i]` (`#5A8DEE, #FDAC41, #FF5B5C, #39DA8A, #00CFDD, #5A8DEE, #FDAC41, #FF5B5C, #39DA8A, #00CFDD, ...`), `fill: false` (JS:264-280).
- Y values are strings parsed by Chart.js; no tick or tooltip currency formatting (raw numbers).
- Data points exist only for January .. current month (see 4.8); the remaining months have no point.

---

### 2.2 Scripts and routes (every literal found by search in VIEW, JS, layout calls fired on this page)

API calls (base `#Login_DonorAPIurl` = session `DonorAPIurl`, header `Authorization: Bearer {#Login_token}`, all GET):
| Literal | Caller | Parameters sent | Purpose |
|---|---|---|---|
| `admin-dashboard-details` | JS:18-19 | `UserId = #Login_UserId`, `OrgId = #Login_OrgId` | all widgets |
| `exceptionhandle` | JS:225-226 | `{ ex }` (the JS exception object) | logs a JS exception from the success handler |
| `GetLogin-OrgAccess-Details` | VIEW:538-539 | `OrgId = #Login_OrgId` | org access expiry alert |
| `get-user-accessinfo` | _Layout.cshtml:503-504 | `UserId = #Login_UserId` | app switcher (Volunteer / Event) |
| `donor-dashboard-details` | _Layout.cshtml:450-451 | `DonorId = #Login_UserId` | only when `SwitchRoleId == "3"` (not on the admin dashboard) |

MVC calls: POST `Login/CheckUserIDSession` (CommonFunction.js:4).

Navigation targets (all relative):
| Literal | Source | MVC action |
|---|---|---|
| `/donor-list?Startdate=..&Endddate=..` | VIEW:517 | DonorDetailsController.DonorList(int issuccess, string Startdate, string Endddate) (Areas\DonorManagement\Controllers\DonorDetailsController.cs:47-53): puts them in TempData; DonorList.cshtml:575-577 fills `#dpstartdate` / `#dpenddate` |
| `/donor-list` | VIEW:519 | same |
| `/event-list?StartDate=..&EndDate=..&ddlstatus=2` | VIEW:523 | EventDetailsController.EventList(StartDate, EndDate, int ddlstatus) (EventDetailsController.cs:30-44) |
| `/event-list` | VIEW:526 | same (dates "-1") |
| `/upcoming-events` | VIEW:411 | EventDetailsController.UpcomingEvents (EventDetailsController.cs:84-88); built as D-B.2 (`/upcoming-events`, phase 4) |
| `/top-donor-list` | VIEW:447 | DonorDetailsController.TopDonorList (DonorDetailsController.cs:843-847); built as D-A.21 (phase 6) |
| `/event-info?EventId={id}&Isfromadmin=1 &IsfromDashboard=1` | JS:87 | EndUserController.Event_Details(IsShared, EventId, Isfromadmin, MMOrgId, IsfromDashboard, ...) (EndUserController.cs:74-75) |
| `/single-donations?DonorId={id}` | JS:48 | DonationDetailsController.SingleDonorDonations(int DonorId) (DonationDetailsController.cs:54-55) |
| `/Login/Index` | CommonFunction.js:13 | session expired |
| Layout app switcher: `auto-login?Name=Admin&AutoRirectTo=2&HaveDMSOrgAccess=..&AdminOrgId=..`, `/auto-login?AdminOrgId=..&AutoRirectTo=3&HaveDMSOrgAccess=..` | _Layout.cshtml:523, 529 | not dashboard specific |

`GetAccessPermissionDetails` (VIEW:534-564): API `GetLogin-OrgAccess-Details` -> `DMS_LogInController.GetLoginOrgAccessDetails(int OrgId)` (API\Controllers\DMS_LogInController.cs:206-226) -> `Donor.FetchLoginOrganizationPermissionDetails(@OrgId)`: `Remainingdays = DATEDIFF(DAY, today, Organizations.DMSEndDate)`. Returns the DataSet JSON string. If `Remainingdays <= 10` and `sessionStorage.Remainingdays` not yet set: stores it, and shows the modal with
- `Remainingdays >= 0`: "Your **{AdminOrgName}** organization access permission will be expired within {n} days. please contact Administrator"
- else (negative or null): "Your **{AdminOrgName}** organization access permission expired. please contact Administrator"
(`AdminOrgName` from session, Razor-encoded into the script, VIEW:551, 554). Once per browser session.

---

### 2.3 API

`DMS_LogInController` (class `[Authorize(AuthenticationSchemes = JwtBearer)]`, API\Controllers\DMS_LogInController.cs:34-36).

`GET ~/admin-dashboard-details` (route constant API\Models\DMS_CommonVariables.cs:404) -> `GetAdminDashboardDetails(int UserId = 0, int OrgId = 0)` (DMS_LogInController.cs:310-372):
- Adds `@UserId`, `@OrgId` (Int32) only; `@IsCoOrdinator` and `@CoOrdinatorUserId` are never sent (default 0) -> the coordinator filters in PROC are always off.
- Repository `FetchAdminDashboardDetails` -> `[Donor].[GetAdminDashboardDetails]`, DataSet (API\Data\IDMS_LogInRepository.cs:143-156).
- Maps `Tables[0..9]` into `AdminDashboardDetails` (API\Models\DMS_Donor.cs:68-81: `UpcomingEvents, TopDonorDetails, DonorCounts, EventCounts, ImmediateEvent, ExceedDonations, DonorRetention, ChartValue, FundsGiven, DonorEDVAccess`), each only when the table has rows; serialized camelCase (`upcomingEvents`, ... and column names camelCased: `eventID`, `phonenumber`, `yearToDateRaisedAmount`, ...).
- **Table-8 guard defect** (DMS_LogInController.cs:358-361): the 10th property is guarded with `Tables[8]` but reads `Tables[9]`. PROC returns no 10th result set when the user is in neither `dbo.UserDetails` nor `Donor.Ref_DonorDetails` for that org (PROC:157-165): then `Tables[9]` throws IndexOutOfRange, caught and logged (DMS_LogInController.cs:364-369); the response still carries the 9 earlier properties. When table 10 exists but is empty, it is assigned anyway.
- Any exception -> ErrorLog, returns whatever was filled. The DB handler swallows SQL errors (DBE\SQLServerHandler.cs:384-388, `Success=false`); then `DataSource.TableSet` is null -> NullReference in the controller -> caught -> empty object -> every widget shows its empty state.
- **Security**: `UserId` and `OrgId` are taken from the query string, i.e. from hidden inputs in the page (`#Login_UserId`, `#Login_OrgId`, _Layout.cshtml:334, 340). The API checks only that a JWT is present; it never compares them with the token or session, and has no role check. Any signed-in user (any role, any org) can read any organisation's dashboard, including the Top Donors' names, e-mails and phone numbers, by changing `OrgId`. Same for `GetLogin-OrgAccess-Details` (`OrgId`).

`GET ~/exceptionhandle` (DMS_CommonVariables.cs:406, DMS_LogInController.cs ~397) receives `Exception ex` from the query string and writes it to the error log.

`GET ~/top-donor-details` neighbour (`GetTopDonorDetails(OrgId)` -> `Donor.GetTopDonorDetails`, DMS_LogInController.cs:373-393) is not called by the dashboard (the "View More" goes to the page `/top-donor-list`).

---

### 2.4 Procedure `Donor.GetAdminDashboardDetails` (per table)

Signature (PROC:3-8): `@UserId INT, @OrgId INT, @IsCoOrdinator INT = 0, @CoOrdinatorUserId INT = 0`. When `@IsCoOrdinator = 1`, event-based sets add `DonorManager = @CoOrdinatorUserId` (never reached from the API). Result-set order in the code differs from the build order of the temp tables; the order below is the order returned.

#### Supporting objects
- `Donor.DonorDetails` (VIEW): `dbo.UserDetails` rows (`DonorId = UserId`, `OrganizationId = OrgId`) UNION ALL `Donor.Ref_DonorDetails` rows (other-org memberships, joined to `UserDetails` for profile). Filters: `IsDMSAccess = 1`, `DMSRoleId NOT IN (1)` (so **admins, role 2, are counted as donors**), OptionC users only if they have a donation in that org. `CreatedDate` is exposed as `CONVERT(varchar, CreatedDate, 101)` (text); `Ref_DonorDetails` has no CreatedDate, so the Ref branch uses the home account's `UserDetails.CreatedDate`. `IsDeleted` is not filtered in the view.
- `Donor.EventFundedDonations` (VIEW): event money = online `Donor.Donations` with `EventId <> 0` and `PaymentStatusId = 3`, UNION ALL `Donor.InKindOrCashInHand` with `IsOrgDonation = 0`, `EventId <> 0`: type 1 in-hand `Ref_InHandCashDetails.Amount`, **type 2 gift `Ref_InKindOrGiftDetails.EstimatedAmount`**, type 3 cheque `Ref_InHandChequeDetails.ChequeAmount` only when `IsChequeStatus = 1` (approved; pending/rejected cheques excluded). `TransactionOn` = online `TransactionOn` or `ReceivedOn`.
- `Donor.OrganizationFundedDonations` (VIEW): org (non-event) money = online `Donations` with `EventId = 0`, `PaymentStatusId = 3` (`OrgId = DonateToOrgId`), UNION ALL in-hand/cheque `InKindOrCashInHand` with `IsOrgDonation = 1`, `EventId = 0`, `DonationType <> 2` (**gifts excluded**), cheques only approved. `DonationDate` = `TransactionOn` / `ReceivedOn`.
- `Donor.OverAllDonations` (VIEW): one row per online donation (`IsOnlineDonation = 1`, `OnlineAmount`, `PaymentStatusId`, `OrganizationId` = `DonateToOrgId` or the event's org, `IsOrganizationDonation` = EventId 0) UNION ALL in-hand (type 1, `InHandAmount`), gift (type 2, `GiftQuantity`, `InkindQuantity`, `GiftEstimatedAmount`), cheque (type 3, `ChequeAmount`, `ChequeStatus = IsChequeStatus`); `OrganizationId` = `InKindOrCashInHand.OrganizationId` (set also for event gifts in this DB: 19 of 19 event gift rows).
- `Donor.EventDonationAmount(@EventId, 0, 0)` (scalar): `SUM(Amount)` of `EventFundedDonations` for the event (NULL when none). So an event's "raised" = online paid + in-hand + **gift estimates** + approved cheques.
- `Donor.GetEventAmount_Year(@EventId)` (scalar, varchar(2000)): for `@i = 1 .. MONTH(GETDATE())` appends `SUM(Amount)` of `EventFundedDonations` where `MONTH(TransactionOn) <= @i` (cumulative; **no year condition**), or `0`, each followed by a comma.
- `Donor.IsThisMonthEvent(@Start, @End)` (scalar): if `@End` is in the current month, moves it to the last day of that month; then counts the months generated from `@Start` stepping one month while `< @End` that fall in the current month/year. > 0 = the event's date range touches the current month (the start month always counts; a 1-month step from the start day, recursive CTE with the default MAXRECURSION 100).

#### Table 1 (index 0) UpcomingEvents (PROC:73-77)
- Columns: `EventID, EventName, StartDate (CONVERT(varchar, StartDate, 101) = MM/dd/yyyy), FundRaisingAmount, Amount (= EventDonationAmount)`.
- Source: `Event.Events`. Filters: `OrganizationID = @OrgId`, `StartDate > GETDATE()`, `Status IN (1, 2)` (Planning or Active), `IsFundRaisingEvent = 1`, coordinator filter. **No `IsDeleted` filter.**
- `GROUP BY EventID, EventName, StartDate, FundRaisingAmount ORDER BY StartDate ASC`; no TOP (all rows; the page shows 5).
- ORDER BY binds to the varchar alias `StartDate`, so the order is **text order of `MM/dd/yyyy`** (verified on the DB: `01/05/2027` sorts before `12/01/2026`).

#### Table 2 (index 1) TopDonorDetails (PROC:79-88)
- Columns: `DonorId, Email, Phonenumber, FirstName, LastName, Amount, giftAmount`.
- Source: `Donor.OverAllDonations DN` LEFT JOIN `Event.Events EV` (on EventId) LEFT JOIN `dbo.UserDetails UD` (on `DN.DonorId = UD.UserId`).
- Org scope: event donation -> `EV.OrganizationID = @OrgId`; org donation -> `DN.OrganizationId = @OrgId`.
- Status: online -> `PaymentStatusId = 3`; offline cheque (type 3) -> `ChequeStatus = 1`; offline in-hand and gift -> always.
- `ISNULL(DMSRoleId, '') != ''` (UD.DMSRoleId int; `''` converts to 0): the donor must exist in `UserDetails` with a non-zero DMS role (the LEFT JOIN becomes an inner join). Group donations (`DonorTypeId` group) are not split out; `DonorId` is used as a user id.
- `Amount = SUM(ISNULL(OnlineAmount,0) + ISNULL(InHandAmount,0) + ISNULL(ChequeAmount,0))`, `giftAmount = SUM(ISNULL(GiftEstimatedAmount,0))`.
- `TOP 6`, `ORDER BY SUM(OnlineAmount + GiftEstimatedAmount + InHandAmount + ChequeAmount) DESC`: ranking **includes gift estimates** although "Funds Raised" excludes them, and has no ISNULL (a row with any NULL part drops out of the ranking sum).
- No donor `IsDeleted` filter, no event `IsDeleted` filter, no `UD.OrgId` check (donor of another home org who gave to this org is included; correct for multi-org donors).
- The page shows 5, "View More" when 6 came back.

#### Table 3 (index 2) DonorCounts (PROC:27-31, 93)
- `YeartoDateDonors = COUNT(DonorId) FROM Donor.DonorDetails WHERE OrganizationId = @OrgId AND IsDeleted = 0 AND YEAR(CreatedDate) = YEAR(GETDATE())` ("YTD" = donor record created in the current calendar year; `CreatedDate` is text `MM/dd/yyyy`, works under `us_english`/`mdy`).
- `OverAllDonors = COUNT(DonorId) ... WHERE OrganizationId = @OrgId AND IsDeleted = 0`.
- Includes admins (role 2) because the view keeps every role except 1.

#### Table 4 (index 3) EventCounts (PROC:34-47, 97)
- `YeartoDateEvents = COUNT(EventId) FROM Event.Events WHERE OrganizationID = @OrgId AND IsFundRaisingEvent = 1 AND IsDeleted = 0 AND YEAR(StartDate) = YEAR(GETDATE()) AND StartDate <= GETDATE() AND EndDate <= today` = fundraising events of this year that have **already ended**. Status not filtered.
- `OverAllEvents = COUNT(EventId) ... OrganizationID = @OrgId AND IsFundRaisingEvent = 1 AND IsDeleted = 0` (any status, any date; status filter `IN (2,1)` commented out).
- The YTD link opens the Event List with **Status = Active (2)** and dates 01/01..today, which is not the same set as the count (ended events of any status).

#### Table 5 (index 4) ImmediateEvent (PROC:99-105)
- `TOP 1 EventID, EventName, StartDate (MM/dd/yyyy), FundRaisingAmount, Amount (EventDonationAmount)` from `Event.Events` where `OrganizationID = @OrgId`, `StartDate > GETDATE()`, **`Status IN (2, 3)`** (Active or Completed; differs from table 1 which uses 1, 2), coordinator filter. **No `IsFundRaisingEvent`, no `IsDeleted` filter.** `ORDER BY StartDate` = text order (same alias defect) -> "next event" can be wrong across a year boundary.
- Shown in the "Upcoming Events" card as name + Goal + Raised.

#### Table 6 (index 5) ExceedDonations (PROC:107-112)
- `TOP 4 EventId, EventName, FundRaisingAmount, Amount (EventDonationAmount)` from `Event.Events` where `OrganizationId = @OrgId`, `EventDonationAmount > FundRaisingAmount` (raised strictly above goal; raised includes gift estimates), `Status IN (2, 3)`, coordinator filter. No `IsDeleted`, no `IsFundRaisingEvent` filter. **No ORDER BY** -> which 4 is undefined. Card title "Target Exceeded".

#### Table 7 (index 6) DonorRetention (PROC:49-70, 116)
- `YeartoDate = ROUND(COUNT(non-deleted donors created this year) * 100.0 / COUNT(all donors created this year, deleted included), 1)` formatted `N2`, divide-by-zero -> 0 (TRY/CATCH).
- `OverAll = ROUND(COUNT(non-deleted donors of the org) * 100.0 / COUNT(all donors of the org), 1)`, divide-by-zero -> 0.
- I.e. "retention" = share of donor records not deleted; it is not a repeat-giving measure.
- The temp table declares `DECIMAL` without precision = `DECIMAL(18,0)` (PROC:18), so the value is **rounded to a whole number** (e.g. 84.6 -> 85). Shown as `{n}%`.

#### Table 8 (index 7) ChartValue (PROC:118-122)
- `SELECT TOP 10 *, Donor.GetEventAmount_Year(EventID) AS FundsGiven FROM Event.Events WHERE Donor.IsThisMonthEvent(StartDate, EndDate) > 0 AND IsFundRaisingEvent = 1 AND ISNULL(IsDeleted,0) = 0 AND OrganizationID = @OrgId` (+ coordinator filter; `Status IN (2,3)` commented out). **No ORDER BY**; **all columns of `Event.Events` are sent to the browser** (`SELECT *`).
- Meaning: fundraising events whose date range touches the current month; per event a comma list of cumulative raised amounts for months 1..current month. Because `GetEventAmount_Year` filters `MONTH(TransactionOn) <= i` without a year, donations of earlier years fall into the month buckets too (the chart title says "Funds Raised in {year}").

#### Table 9 (index 8) FundsGiven (PROC:124-155)
- `OverAllRaisedAmount = SUM(Amount)` of: `EventFundedDonations` joined to the org's events (all events, deleted included; **event gift estimates included**) + `OrganizationFundedDonations WHERE OrgId = @OrgId` (gifts excluded).
- `YearToDateRaisedAmount` = same rows with `DonationDate` from 1 January of the current year to today.
- `GiftQuantity = SUM(GiftQuantity) + SUM(InkindQuantity)` and `GiftAmount = SUM(GiftEstimatedAmount)` from `Donor.OverAllDonations WHERE DonationType = 2 AND OrganizationId = @OrgId` (event and org gifts; NULL when none -> the page shows 0).
- Temp columns and variables are `DECIMAL(8,2)` (PROC:124-136): any single row or total above 999,999.99 raises an arithmetic overflow; the handler swallows it and the whole dashboard comes back empty (none in this DB today).
- No date filter on gifts (Gifts Received is always overall).

#### Table 10 (index 9) DonorEDVAccess (PROC:157-165)
- If `dbo.UserDetails` has `UserId = @UserId AND OrgId = @OrgId AND IsDeleted = 0`: `IsDMSAccess, IsVMSAccess, IsEMSAccess` of that row (the user's EDV app flags).
- Else if `Donor.Ref_DonorDetails` has `DonorId = @UserId AND OrgId = @OrgId AND IsDeleted = 0`: constant `IsVMSAccess = 0, IsEMSAccess = 0`.
- Else: no result set (see the API guard defect).
- Page use (JS:204-217): shows/hides the layout's app-switcher items `#btnvolunteer` (Volunteer) and `#btnevent` (Event). The layout itself also sets them from `get-user-accessinfo` (_Layout.cshtml:500-535) and sets their `href`; the two calls race. Nothing on the dashboard body depends on it.

---

### 2.5 Super Admin counters (SAVIEW)

- MVC `LoginController.SuperAdminDashboard(bool IsOptionCOrgActive = true)`, route `super-admin-dashboard` (LoginController.cs:537-542); layout `_LayoutSuperAdmin` (SAVIEW:7), title "Super Admin".
- Cards (SAVIEW:82-109):
  | Card header | Sub-label | Element | Initial | Value (SAVIEW:209-212) |
  |---|---|---|---|---|
  | "Total organizations associated" (fa-users) | "Over All" | `#OverAll` (inside an `<a>` without href) | `0` | `Table[0].OverallOrganizationCount` |
  | "Newly joined organizations" (bxs-category-alt) | "Year to Date" | `#CurrentYearSchools` (inside `<a>` without href) | `0/0` | `CurrentYearOrganizationCount + '/' + OverallOrganizationCount` |
  No click action, plain integers.
- Call: `GET {DonorAPIurl}superadmin-dashboard-details` with `IsOptionCOrganization = true|false` (from the "OptionC Organization" / "Non-OptionC Organization" radio, SAVIEW:195-201), Bearer token from session rendered into the script (SAVIEW:204). The same call fills the organisation grid (`Table1`, built in phase 1). Loader `#AjaxLoader` "Loading" on every ajax (SAVIEW:183-189).
- API `DMS_SuperAdminController.GetSuperAdminDashboardDetails(bool IsOptionCOrganization = true)` (API\Controllers\DMS_SuperAdminController.cs:340-363; class only `[Authorize(JwtBearer)]`, line 23, **no role check**): adds parameter `IsOptionCOrganization` (bit) and returns the DataSet as a JSON string.
- SAPROC signature is `@OrgKey int = 1` only (SAPROC:2). The framework always binds `@{FieldName}` for stored procedures (DBE\SQLServerHandler.cs:576-585, 524-563), so `@IsOptionCOrganization` is sent to a procedure that does not declare it: SQL Server rejects the call, the handler swallows it (SQLServerHandler.cs:384-388) and the API returns an empty DataSet. Against this DB copy the counters therefore stay `0` and `0/0` (and `result.Table.length` throws in the browser). (Already recorded in phase 1: C_phase1_directory_recheck.md:55, 320.)
- Computation in SAPROC (SAPROC:9-14), first result set:
  - `OverallOrganizationCount = COUNT(*) FROM dbo.Organizations` - every row, no OrgKey, access flag, end-date or OptionC filter (the radio does not affect it).
  - `CurrentYearOrganizationCount = COUNT(*) FROM dbo.Organizations WHERE YEAR(CreatedDate) = YEAR(GETDATE())` (calendar year of creation; `CreatedDate` is `date`).
  - The organisation list (second set) is filtered by `ISNULL(OrgKey,0) = @OrgKey` (default 1), the counters are not.
- Current values in optionccom_ed (2026-11-19): 105 organisations (OrgKey 0: 46, 1: 13, 2: 46); created in 2026: 2 -> would display `105` and `2/105`.
- Side facts of the list part (not counters): "Active Events" counts `Status = 5`, which does not exist (always 0).

---

### 2.6 Rules (as implemented)

1. All money is USD `en-US` currency format; counts are plain integers; retention is a whole number + "%"; dates `MM/dd/yyyy` (SQL style 101).
2. "Year to Date" = from 1 January of the current calendar year (server clock) to today; for donors = record created this year; for events = started this year and already ended.
3. "Raised" (event) = online with PaymentStatusId 3 + in-hand cash + in-kind gift **estimated** value + cheques with IsChequeStatus 1 (approved).
4. "Funds Raised" (org card) = event raised (as 3, incl. gift estimates) + org-level online/in-hand/approved cheques (gifts excluded).
5. Top donors: ranked by online + in-hand + cheque + gift estimate; show cash total and gift estimate separately; top 5 shown, 6th row only switches on "View More".
6. Upcoming events: fundraising, Planning or Active, start after now; first 5 shown.
7. Next ("immediate") event: Active or Completed, start after now, the first by start text.
8. Target exceeded: up to 4 events (Active or Completed) with raised > goal.
9. Retention = non-deleted / all donor records (YTD on records created this year).
10. Chart: up to 10 fundraising events active in the current month, cumulative monthly raised, Jan..current month.
11. Org access alert: once per browser session when the org's DMS end date is within 10 days or past.

---

### 2.7 Defects (with references)

| # | Where | Defect |
|---|---|---|
| 1 | API DMS_LogInController.cs:358-361 | Table-8 guard: checks `Tables[8]`, reads `Tables[9]`; when PROC returns 9 sets -> IndexOutOfRange (caught, logged). |
| 2 | API DMS_LogInController.cs:317-326; JS:19; _Layout.cshtml:334,340 | `UserId`/`OrgId` from the browser, not checked against the token: any authenticated user reads any org's dashboard incl. donor e-mails/phones (IDOR). No role check. Same for `GetLogin-OrgAccess-Details` (VIEW:539). |
| 3 | API DMS_SuperAdminController.cs:23,342 | Super Admin data (all orgs) behind JWT only, no role check. |
| 4 | API DMS_SuperAdminController.cs:350 vs SAPROC:2 | Parameter `@IsOptionCOrganization` not declared (`@OrgKey`) -> call fails, counters show 0 / 0/0. |
| 5 | PROC:77, 105 | `ORDER BY StartDate` binds to the varchar `MM/dd/yyyy` alias: text ordering across years (verified). Wrong order in Upcoming Events and wrong "immediate" event. |
| 6 | PROC:76 | Upcoming Events: no `IsDeleted` filter. |
| 7 | PROC:104 | Immediate event uses `Status IN (2,3)` (Completed with a future start) while Upcoming uses `(1,2)`; no IsFundRaisingEvent / IsDeleted filter. |
| 8 | PROC:109-112 | Exceed donations: TOP 4 without ORDER BY; no IsDeleted / IsFundRaisingEvent filter. |
| 9 | PROC:120 | Chart: TOP 10 without ORDER BY; `SELECT *` sends every event column to the browser. |
| 10 | Function GetEventAmount_Year:16,19 | Month buckets ignore the year: prior years' donations are added into this year's chart. |
| 11 | PROC:18, 53, 60 | "Retention" is non-deleted/all records, not retention; `DECIMAL` (18,0) temp column rounds to an integer; `FORMAT(...,'N2')` string round-trip. |
| 12 | PROC:124-136 | `DECIMAL(8,2)` for totals: overflow above 999,999.99 aborts the whole dashboard (handler swallows, empty page). |
| 13 | PROC:139-141 | Org "Funds Raised" includes event gift estimates and deleted events, but excludes org-level gifts (inconsistent). |
| 14 | PROC:81-88 | Top donors: ranking includes gift estimates and has no ISNULL; result "Funds Raised" excludes gifts; no IsDeleted filters. |
| 15 | PROC:29-30, view Donor.DonorDetails | Donor counts include admins (role 2); YEAR() on a varchar date (depends on `mdy`); Ref members use the home account's CreatedDate. |
| 16 | PROC:37-39 vs VIEW:523 | Events YTD count = ended events of any status; its link filters Status Active (2): count and list differ. |
| 17 | PROC:7-8, 39, 46, 76, ... | Coordinator filters (`@IsCoOrdinator`, `@CoOrdinatorUserId`) never passed: dead code. |
| 18 | JS:120-123, 141-144 | Target Exceeded percentage computed but width code commented out: bars always 50/50; "percentage" is goal/raised, not raised/goal. |
| 19 | JS:175; VIEW:330-331 | `#lblnorecods` does not exist: no empty text on the Upcoming Events card. |
| 20 | JS:51-53, 90, 127 | Event names, donor names and e-mails concatenated into HTML without encoding (stored XSS). Null e-mail prints "null". |
| 21 | JS:25 | `console.log(data)` logs the whole response (donor PII) to the browser console. |
| 22 | JS:222-231 | A client exception is sent to `exceptionhandle` via GET as `{ ex }`. |
| 23 | JS:87 | URL contains a space: `Isfromadmin=1 &IsfromDashboard=1`. |
| 24 | JS:150, 200 | Extra closing `</div>` in the empty-state markup. |
| 25 | VIEW:214, 236 | Duplicate id `dvFundsDetails`. |
| 26 | VIEW:514-515 | Browser-built dates (`M/D/YYYY`, browser clock) for the drill-down links. |
| 27 | JS:97 | Upcoming rows appended without emptying first (harmless on first load only). |
| 28 | JS:204-217 vs _Layout.cshtml:500-535 | Two calls set the app-switcher visibility (race); dashboard can show an item whose href is still `#`. |
| 29 | LoginController.cs:530-535 | `admin-dashboard` has no server-side role/session check (client-side `CheckUserIDSession` only). |
| 30 | Function IsThisMonthEvent | Recursive CTE limited to 100 months (events longer than ~8 years would fail). |

---

### 2.8 Data presence (optionccom_ed, counts only)

Busiest org by donation rows: **OrgId 1030** (330 OverAllDonations rows; 14 events). Others: 1040 (177), 1041 (153).

For org 1030, replicating each table's filters with SELECTs:
| Item | Count |
|---|---|
| T1 upcoming events | 0 |
| T2 top donor groups before TOP 6 | 7 (-> 6 returned, "View More" shown) |
| T3 donors YTD / overall (non-deleted) | 0 / 22 (all records 26 -> overall retention 85 %) |
| T4 events YTD / overall | 0 / 11 |
| T5 immediate event candidates | 0 |
| T6 exceed-goal events | 2 |
| T8 chart events (touching current month) | 0 |
| Event-funded rows / org-funded rows | 36 / 5 |
| Gift rows (type 2) | 2 |
| Admins (role 2) in the org | 5 |
| Total > 999,999.99 | no |

System-wide: no event starts after today (latest event start year 2024), latest online donation 2025, latest in-hand 2024 -> every "Year to Date", upcoming, immediate and chart widget is empty for all orgs in this copy; overall counters, top donors, retention, gifts and target-exceeded have data. No org total exceeds 999,999.99. 0 events with Status 5. 105 organisations, 2 created in 2026.

---

### 2.9 Open questions

1. Keep "raised" including in-kind gift **estimates** for events (EventFundedDonations) while org-level "Funds Raised" excludes org gifts, or align?
2. Keep "Donor Retention" as non-deleted/all records (and whole-number rounding), or define real retention?
3. Should donor counts include admins (role 2), as the legacy view does?
4. Events YTD: count (ended this year, any status) vs link (Active, dates this year): which one wins in the new drill-down?
5. Immediate event status set (2,3) vs upcoming (1,2): copy as is?
6. Chart: keep the year-less month buckets (cumulative across years) or restrict to the current year as the title says? Ordering of the TOP 10 / TOP 4 (undefined in legacy)?
7. Target Exceeded: legacy bars are always 50/50; show proportional bars or copy?
8. Table 10 (EDV access): the new app has no Volunteer/Event switcher on the Donor side - drop?
9. Super Admin counters: legacy call fails on this DB (parameter mismatch); intended values are COUNT(all orgs) and created-this-year / all, independent of the OptionC radio. Confirm (phase 1 already lists the org list as "not split by OptionC").
10. The access-expiry alert (`GetLogin-OrgAccess-Details`, 10-day rule, once per session) - part of D-A.16 or already covered elsewhere?
