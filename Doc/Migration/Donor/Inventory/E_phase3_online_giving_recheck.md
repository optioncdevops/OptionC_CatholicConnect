# Donor phase 3 "Online Giving and Payments" - legacy analysis (facts only)

Date 2026-11-17. Read only: nothing in the legacy source or in any database was changed (SELECT, OBJECT_DEFINITION, sys.*, INFORMATION_SCHEMA and `msdb.dbo.sysjobs` only).
Sources:
- `LEG` = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`. `MVC` = `LEG\ECOSystem`, `AREA` = `MVC\Areas\DonorManagement`, `API` = `LEG\ECOSystem.API`, `JS` = `MVC\wwwroot\assets\js\scripts`. The whole `D:\GitSource\OptionCEco\OptionC_CHMS\Backend` tree was also searched for callers of the payment procedures (6.3).
- `DB` = `optionccom_ed` on the dev server. The definitions of the 27 procedures and 2 functions listed in 6.3 were dumped with OBJECT_DEFINITION and read; every module of the database was searched for the tables of 6.4 (`sys.sql_modules`).
- API routes are constants in `API\Models\DMS_CommonVariables.cs` class `DMS_Routings` (lines 264-392), called as `{DonorAPIurl}<route>`. Every `DMS_*` controller carries `[Authorize]` (JWT) only. The MVC controllers `UpdatePaymentStatus` and `MattMoneySettings` (`MVC\Controllers`) and the MVC page actions of `EndUserController` carry **no** `[Authorize]` attribute (`EndUserController.cs` lines 19-21; `UpdatePaymentStatus.cs` lines 23-24; `MattMoneySettings.cs` lines 15-17); the pages check the session only in the browser (`CheckUserIDSession()`).
- "MM" = the payment provider Matt Money; its base address is setting `AppSettings:MMAPIurl`. Setting values are not recorded anywhere in this file.
- Every route literal of the phase-3 pages was extracted with a search of the page scripts and views (`event-donation.js`, `wishlist.js`, `my-giving.js`, `Subscription.js`, `my-commitments.js`, `events.js`, `donor-dashboard.js`, `Make_Donation.cshtml`, `AddtoWishlist.cshtml`, `MyGiving.cshtml`, `Faileddonation.cshtml`, `EndUserDashboard.cshtml`); the result is 6.1.

---

## 0. What earlier phases already built (reuse, do not rebuild)

Scripts `Source/Database/Optionccom_ed/001..017` (all applied). Detail: `C_phase1_directory_recheck.md`, `D_phase2_donations_recheck.md`, `.claude/phases/Donor/phase-2-donations-core/PHASE.md` 1.1 / 2 and `SUMMARY.md`.

| Object | Script | Use in phase 3 |
|---|---|---|
| `Donor.Menu_List` | 003 | Donor routes already seeded: 306 `/events`, 309 `/subscription`, 311 `/wishlist`, 312 `/my-commitments`, 313 `/my-giving`, 315 `/failed-donation`. Make Donation has no menu row (legacy: reached from Events, Event details, Subscription Donate, My Commitments / dashboard Edit, My Giving Edit) |
| `Donor.fn_UserMembership`, `Donor.usp_Authentication_GetAccess` | 005 | Token org / role per call |
| `Donor.fn_OrganizationMember(@OrgId)` | 009 | Membership checks (shared-event join, see 1.1) |
| `Donor.fn_DonorProfile`, `Donor.usp_Lookup_Get` | 009 / 010 | Donor block, if a payment summary shows it |
| `Donor.fn_UserOrganization`, joined-group rule, `Donor.usp_Subscription_Manage` 1 to 6 | 012 | "The donor's organisations" and "the donor's joined groups" (Pay As Group). The Subscription list (ActionId 1) returns OrganizationId, OrganizationName, HasLogo, IsSubscribed: **no Paid amount and no Donate link yet** (carried item, 1.9) |
| `Donor.Event`, `Donor.EventItem`, `Donor.EventImage` (legacy ids kept) and the shown-status rule | 013 | Make Donation header (name, dates, location, description, images), fund-raising check. All 664 `Donor.Donations.EventId` values > 0 and all 43 `Donor.MyWishlist.EventId` values resolve in `Donor.Event` (query 2026-11-17: 0 missing) |
| `Donor.OrgDonationPurposeCategory`, `Donor.usp_Category_Manage` | 014 | Category list of an organisation donation (legacy `GetDetailsforDonation` T2: `OrgId IN (@OrgId, -1)`, not deleted, by name) |
| `IX_Donations_EventId_PaymentStatusId`, `IX_Donations_DonateToOrgId_PaymentStatusId`, `IX_Donations_DonorId_PaymentStatusId` on `Donor.Donations` | 015 | Reads by donor / event / organisation and status (My Giving, totals) |
| `Donor.fn_OrganizationDonation(@OrgId)`, `Donor.usp_Donation_Manage` 1 to 7 | 016 | Rule "only `PaymentStatusId = 3` is a paid online donation"; donation type of an online row from `PaymentMethod` ('Credit Card', 'Credit', '4' -> 4 CC; 'eCheck', '5' -> 5 eCheck); cheque reject (status 2 + reason) feeds the failed-cheque tab (1.6); single-donor and group lists already read online rows |
| `Donor.usp_Commitment_Manage` 1 save pledges, 2 event picker, 3 delete own, 4 pledge form, 5 my list | 017 | **D-B.9 is built** (ActionId 1 replaces `Donor.SaveCommittments`; `CommitmentController` PUT). ActionId 4 = the in-kind panel of Make Donation (result set 4 = the joined groups of Pay As Group). ActionId 5 lists money pledges (`DonationFequency 2`, `FuzeId` NULL, not deleted, not paid) with their `DonationId`: the target of the money-pledge Edit (1.9). ActionId 3 soft-deletes an unpaid money pledge, outcome 10 when paid |
| Backend: `CommitmentController`, `DonationController`, `EventController`, `CategoryController`, `SubscriptionController`, `PledgeController`, `InHandController`; enum `DonationOutcome` 1..10 | phase 1 / 2 | Patterns and outcome codes to extend |
| Frontend `donor`: modules `events`, `categories`, `donations`, `pledges`, `commitments`; `utilities/money.ts` (`formatMoney`), `components/ui/LinkButton.tsx` | phase 2 | Money display, links; the in-kind pledge form already exists in `commitments` |

**Not built anywhere yet**: any write to `Donor.Donations` other than the money-pledge soft delete (017 ActionId 3), `dbo.RecurringTransactions`, `Donor.Prayers`, `Donor.MyWishlist`, any payment / provider code, the Subscription Paid amount and Donate link.

---

## 1. Items

### 1.1 D-A.27 / D-B.8 Make Donation (online money donation)

**Screen** `AREA\Views\EndUser\Make_Donation.cshtml` (1170 lines; route `donation`, `EndUserController.Make_Donation`, lines 95-171; heading "Make Donation"), JS `JS\pages\event-donation.js` (954 lines), validation `JS\validation\Make-donation.js` (78 lines). Entry points: Events card Donate `/donation?eventid&MMOrgId&EventImage` (`events.js` 149), Event details (`Event_Details.cshtml` 201), explore (`explore-event.js` 3, 123), Subscription Donate `/donation?IsShowEvent=0&Orgpay=1&OrgId&MMOrganizationId&CategoryOrgId` (`Subscription.js` 49), money-pledge Edit `/donation?TransactionId={DonationId}` (`my-commitments.js` 27, `donor-dashboard.js` 55), My Giving Edit `/donation?TransactionId={RecurringTransactionId}` (`my-giving.js` 147, 182), dashboard `Donate(val)` `/donation?IsInkind=` (`EndUserDashboard.cshtml` 449).

**Action parameters** (GET, all from the query string): `IsInkind, IsShowEvent=1, eventid, RefId, TotalAmount (double), FuzeId, ResultCode, ResultDetails, PaymentStatus, AccountType, ID, UserID, TransactionId, IsBacktoOrg=2, Orgpay, OrgId, MMOrganizationId, MMOrgId, EventImage, CategoryOrgId, UserId, SharedEvent_GroupId, IsfromVMSorEMS, RoleId`. Side effects: session `EventId`; `IsfromVMSorEMS = 1` -> `Donor.AuthorizeVMSUserInDMS(@OrgId = session org, @UserId, @DMSRoleId = RoleId from the query)` sets `IsDMSAccess = 1, DMSRoleId = @DMSRoleId` on the home row or the Ref row (defect 14); `ResultDetails` not empty -> payment return (1.2).

**Fields** (view line; rule from `Make-donation.js` / `event-donation.js`)

| Field | Control (line) | Rule / values | Sent as |
|---|---|---|---|
| Event header | `#EventImage`, `lblEventname`, Posted By, Start Date, End Date, Location, Description (126-157) | shown when `IsShowEvent = 1` (Subscription Donate sets 0); carousel from `Attachment/EcoSystem/EMSCoverImage/` | - |
| Donation Method | radios Online Donation / In Kind (172-183) | In Kind hidden when the event has no items (`event-donation.js` 123-126) | in-kind panel = phase 2 (017 ActionId 4) |
| Amount | buttons $100 / $200 / $500 / Others (275-278), `txtAmount` text, maxlength 15, currency mask (284) | required; `> 0` else "Please enter a minimum of $1.00 for your donations." (`event-donation.js` 202, 344) - the test is `> 0`, not `>= 1` | `Amount` (`parseFloat`) |
| Donation Frequency | `ddlDonationFrequency` (303-308): 1 One Time(Immediate), 2 One Time(Schedule), 3 Weekly, 4 Monthly, 5 Anually | hidden and forced to 1 for an organisation donation (`Orgpay = 1`, script 671 (former 656)-660; `event-donation.js` 236-239) | `DonationFequency` |
| Choose Date | `ddlMonthdate` 1..28 (314-318) | monthly and annual | `RecurringDate` |
| Effective From | `txteffectivefrom` / `...month` / `...year` (325-339), pickadate `mm/dd/yyyy`, min today | required (weekly); sets Authorized Until to +6 days / +1 month / +1 year on close (913-1017) | `EffectiveFrom` |
| Authorized Until Date | `txtauthorized` / `...month` / `...year` (348-362) | weekly >= from + 6 days, monthly >= + 1 month, annual >= + 1 year, else "Please select valid date range." (`ValidateRecurringdates`, 763-792; the annual branch reads the monthly field, line 788) | `Authorizeduntil` |
| Date | `txtUpcomming` default today (371-373) | One Time(Schedule) only; required | `TransactionOn` |
| Post Payment on these days | 7 checkboxes Monday..Sunday (384-424) | weekly: at least one, "Please select atleast one day from the week days." (898-905) | `RecurringDays` = 7-character string of 0/1 in Monday-first order (`event-donation.js` 221-227) |
| Pay As | `PaymentType` (450-454): Individual; "Group" appended only when the donor has joined groups (`event-donation.js` 41-47); the Group option in markup and the Organization selector are commented out (453, 470-481, 194-222) | | `DonorTypeId` 1 / 2 |
| Group | `GroupLevel` (460-461) | groups of `GetDetailsforDonation` T0 | `DonatedBy` = group id, else the signed-in user id |
| Category | `ddlCategory` (466-467) | shown only for an organisation donation (`event-donation.js` 21); required when shown | `OrgDonationCategoryId` |
| Prayer Intentions | checkbox `intention` + `txtIntention` textarea maxlength 200 (498, 515-516) | optional | `PrayerIntention` |
| Change Account in Matt Money | `checksetting` (506-507), shown for frequencies 2-5 (`DonationType()`, 793-841) | | `IsChangeAccount` |
| Terms "I Agree to the Terms and Conditions", "Choose Account" picker | 483-493, 436-447 | **commented out** (dead) | - |
| Buttons | Pay `btnpay`, Update `btnupdate` (edit), Cancel (`/subscription` when `Orgpay` else `/event`), Save Commitment (522-530) | Pay disabled unless `MMOrganizationId > 0` and `MM_UserId > 0` (the `FuzeId` test `!= null || != ''` is always true); note "If you could not pay you do not have mattmoney account / this organization do not have mattmoney setup" (`event-donation.js` 470-483) | |

Hidden values also posted: `IsRecurring` (frequency <> 1), `RedirectUrl` = setting `DMSRedirectUrl` (`hdRedirecturl`, view 580), `MMUserId` = session `MM_RefId` (582), `MM_OgdId` = `MMOrganizationId` (Subscription) else `MMOrgId` (event card), `SharedEvent_GroupId` (581), `EventId` = session-storage `CurrentEventId` (`event-donation.js` 241), `OrgId` = `OrgId` query value only for an organisation donation (236-237; for an event donation it is undefined and not sent).

**API -> procedure**
- `get-event-info?EventId&UserId&OrgId` (`DMS_EventDonationController.GetEventInfo`, lines 39-65) -> `Donor.GetEventInfo` ActionId 0: `UPDATE dbo.UserDetails SET IsDMSAccess = 1` for every row with the caller's e-mail (write inside a read, phase-2 defect 14), then one row of `Event.Events` (`IsFundRaisingEvent = 1`) with organisation "Name (id)", dates `MM/dd/yyyy`, times `hh:mm tt`, `Attachment`, IsShow, survey flags, **`MattMoneyDetails` of `@OrgId` (the token organisation, not the event's)** `MMOrganizationId, MerchantId, FuzeId`, and the caller's `UserDetails.MM_UserId`.
- `GetDetailsforDonation?DonorId&EventId&OrgId` -> `Donor.GetDetailsforDonation`: T0 joined groups (not deleted, `StatusId 2`), T1 in-kind items (phase 2), T2 categories `OrgId IN (@OrgId, -1)` where `@OrgId` = `CategoryOrgId` of an organisation donation, else the token organisation.
- `save-donation-details?DonationInfo=<JSON>` (**GET**, controller lines 91-178; JSON class `EventDonationInformation`, `API\Models\DMS_Donor.cs` 198-224): `EffectiveFrom` passed as the posted date for weekly, else rebuilt as `{month of EffectiveFrom}/{RecurringDate}/{year}` (115-118, 127); no `RecurringMonth`, no `TransactionId`, no `PrayerIntentionId` is passed to the procedure (119-133). Calls `Donor.SaveDonationDetails` (scalar = first column `DonationId`), then **always** POSTs `{MMAPIurl}api/MMPayment/MMAccessToken?OrgId={MM_OgdId}&Amount&Id={DonationId}&IsChangeAccount&IsRecurring&RedirectUrl&MMUserId` (143-158; values concatenated without encoding, `Timeout = -1`, the URL logged at 145-150) and answers `"200$" + ResultDetail` (the MM access token) whatever MM's `ResultCode`; `"203$-99"` when the procedure fails.
- Browser after `200`: when frequency = 1 or Change Account is ticked, the MM page `{MMAPIurl}profile?AccessToken={token}` opens in the iframe `#iframemm` of the modal "Matt Money" (`event-donation.js` 306-320; view 548-560); otherwise toast "Saved Successfully." (title "Donation", 322) and no MM page. `203` -> "Unable to save." (327).
- `Donor.SaveDonationDetails` (no transaction):
  - Frequency 1 (or 6, no UI): one `Donor.Donations` row `PaymentStatusId 7`, `TransactionOn = GETDATE()`, `DonateToOrgId = @OrgId`, `OrgDonationCategoryId`, `GroupDescription`; `WishListTransactionId` when given.
  - Frequency 2: one `dbo.RecurringTransactions` row (EventId, Amount, EffectiveFrom, AuthorizedUntil, `RecurringDate = @RecurringDays`) or UPDATE of `@TransactionId` (never passed by the API); one `Donor.Donations` row status 7, `TransactionOn = @TransactionOn`, `IsAutoPayment 1`, `RecurringTransactionId`.
  - Frequency 3: `RecurringTransactions` row (`RecurringDate = @RecurringDays`, stored in an **int** column, so leading zeros are lost: data `10000`, `1000000`) then `dbo.Donation_InsertRepeating`: `SET DATEFIRST 1`, one `Donor.Donations` row (status 7, `IsAutoPayment 1`) per day from EffectiveFrom to AuthorizedUntil whose weekday position is '1' in the string.
  - Frequency 4: `RecurringTransactions` row (`RecurringDate` = day of month) and one row per month from `dbo.DateRange_To_Table(@EffectiveFrom, @AuthorizedUntil, @RecurringDate)` (recursive CTE over days, style-101 strings).
  - Frequency 5: `RecurringTransactions` row with `RecurringMonth` and rows from `dbo.DateRange_To_Year(..., @RecurringDate, @RecurringMonth)` = `DATEFROMPARTS(year, @Recurringmonth, day)` for each day of the start month equal to the chosen day; `@RecurringMonth` defaults to 0 and the API never sends it (defect 7).
  - `@PrayerIntention <> ''` -> `Donor.Prayers(RecurringTransactionId = @DonationId, PrayerIntention, PostedOn, EventId, DonorId)`; `@DonationId` is the donation id for frequencies 1 and 2, the **RecurringTransactions id** for a new weekly schedule, **0** for monthly and annual (defect 8).
  - `@SharedEventGroup > 0` and the donor has no `dbo.UserOrganizationsAndAccess` row for the event's organisation -> INSERT `Donor.Ref_DonorDetails` (accepted, subscribed, role 3, `InvitedBy` / `InvitedOn` from `Donor.EventsSharedViaGroup`) unless one exists: donating to an event shared through a group joins its organisation.
  - Returns `DonationId, RecurringTransactionId`. `@Amount DECIMAL(8,2)` (max 999,999.99) while the column is `decimal(18,2)`.

**Business rules (legacy)**: amount > 0 (client); a one-time donation is charged at once through the MM page; a scheduled or recurring donation creates every instalment row up front with status 7 and `IsAutoPayment 1` and is charged later without the donor (1.2); an organisation donation is always one-time and needs a category; a group donation names one of the donor's joined groups; the donor needs an MM account (`UserDetails.MM_UserId`) and the organisation an MM set-up before Pay is enabled.

### 1.2 D-A.3 / D-A.29 / D-B.34 Payment flow end to end (for `IPaymentGateway`)

**A. Organisation set-up (once per organisation)**
1. SuperAdmin creates a non-OptionC organisation: `DMS_SuperAdminController.SaveOrganization` (IsUpdate 0) POSTs the organisation to `{MMAPIurl}api/MMUpdateOrgDetails` (line 211) and on `OrgId > 0 && MMOrgId > 0` calls `dbo.UpdateMMSettings(OrganizationId, MMOrganizationId)` (246-255).
2. MM later calls the anonymous MVC `POST api/MattMoneySettings?OrganizationId&MMOrganizationId&FuzeId&MerchantId&AchEnable` (`MattMoneySettings.cs` 34-72) -> `dbo.UpdateMMSettings`: INSERT `dbo.MattMoneyDetails` when the organisation has no row; when FuzeId or MerchantId is not empty, UPDATE `FuzeId, MerchantId, IsAchEnable` **by `MMOrganizationId`**. Answer `{ResultCode 0|1, ResultDetails "Mattmoney settings updated." | "Unable to update mattmoney settings."}`.
3. "Can this organisation take online payments" = a `MattMoneyDetails` row (Subscription Donate link: `MMOrganizationId` not null, `Subscription.js` 47-59; wishlist row enabled when `mmOrganizationId` not null, `wishlist.js` 30-41; Make Donation Pay needs `MMOrganizationId > 0` and `FuzeId`).

**B. Donor account at MM (once per donor)**
4. Wishlist page link "Please click here." (`AddtoWishlist.cshtml` 139/174) -> `LoadMMAccountSetupPage()` (371-426) -> `add-mmaccount-info?MMAccountInfo=<JSON {OrgID = session MattmoneyOrgId, IsRecurring 1, RedirectUrl = setting RediretAccountSetupUrl, MMUserId, Id = user id, Email, MMUserUpdateUrl}>` (`DMS_EventDonationController.AddMMAccount` 282-321) -> POST `{MMAPIurl}api/MMPayment/MMAccessToken?OrgID&Id&IsRecurring&RedirectUrl&Email&MMUserId` -> token -> iframe `{MMAPIurl}profile?AccessToken={token}`. The donor enters card or bank data **at MM only** (the in-app Account Settings pages `account-add`, `account-view`, `matt-money` are static mock-ups without a save handler; inventory A 2.6).
5. MM redirects the iframe to `RediretAccountSetupUrl` = `addtowishlist?IsBacktoOrg=1&MMUserId&Id` -> `EndUserController.AddtoWishlist` (172-200): session `MM_RefId = MMUserId`; `dbo.UpdateMMUserId(@MMUserID, @ID)` = `UPDATE dbo.UserDetails SET MM_UserId WHERE UserId = @ID`; the page in the iframe calls `window.parent.closeModal(1)`, which reloads the parent (319-343). Same write through the anonymous `POST api/MattMoneySettings/update-Mattmoney-userid?IsBacktoOrg&MMUserId&Id` (`MattMoneySettings.cs` 74-105).
6. The only donor-side provider reference stored is `dbo.UserDetails.MM_UserId` (int). Session `MM_RefId` is loaded from it at sign-in (`LoginController.cs` 298, 655-657).

**C. One-time donation (frequency 1)**
7. `save-donation-details` writes the row with status **7** and asks MM for an access token (1.1).
8. Browser shows `profile?AccessToken=...` in the iframe; the donor confirms or changes the payment account at MM.
9. MM redirects the iframe to `DMSRedirectUrl` = MVC `/donation?RefId&TotalAmount&FuzeId&ResultCode&ResultDetails&PaymentStatus&AccountType&ID&UserID&IsBacktoOrg` (parameter list of `Make_Donation`, line 96). With `ResultDetails` not empty the action calls `Donor.UpdatePaymentInfo(@RefId, @TotalAmount, @FuzeId, @ResultCode, @ResultDetails, @PaymentStatus, @AccountType, @ID, @MMUserID = UserID)` (134-156): `UPDATE Donor.Donations SET FuzeId, PaymentStatusId = @PaymentStatus, ACHTransactionRefId = @RefId, PaymentMethod = @AccountType, IsTransactionCompleted = 1 WHERE DonationId = @ID`, and `UPDATE dbo.UserDetails SET MM_UserId WHERE UserId = @DonorId` (`@DonorId` is never passed: no row). `@ResultCode`, `@ResultDetails` (declared `varchar` = varchar(1)) and `@TotalAmount` are not stored or compared. TempData `result 99` -> the page in the iframe calls `window.parent.closeModal(amount, refid, resultcode, 0)` (733) -> toast "Your payment has been processed successfully." (title "Donor") and modal "Payment Details": "Your recent payment of ${amount} is being processed. Please refer to the transaction ID #{refid} for future reference." when `ResultCode = 0`, empty otherwise (665-686, 743-763). Closing that modal opens the event survey (`fetch-admin-survey`, phase 5).
10. Settlement: MM calls the anonymous MVC `POST api/UpdatePaymentStatus?ACHTransactionRefId&FuzeId&PaymentStatus` (`UpdatePaymentStatus.cs` 75-111; duplicate MVC route `paymentstatusupdate`, `EndUserController` 542-576, any verb) -> `dbo.UpdatePaymentStatus`: when both ids > 0, `UPDATE Donor.Donations SET PaymentStatusId = @PaymentStatus WHERE ACHTransactionRefId AND FuzeId`, the same on `EMS.ParticipatePayment` (event-participant payments of the EMS module share the callback), and INSERT / UPDATE `ACH.PaymentStatus(ACHTransactionRefId, FuzeId, PaymentStatus, LastUpdatedOn)`. Answer `{ResultCode 0|1, ResultDetails "Payment status updated." | "Unable to update payment status."}`.

**D. Scheduled and recurring donations (frequencies 2 to 5)**
11. Instalment rows exist from the save (status 7, `IsAutoPayment 1`, one `TransactionOn` per instalment). The MM page is shown only when Change Account is ticked; otherwise the donor's stored MM account is used.
12. **Nothing in `LEG` charges an instalment** (search of the whole `OptionC_CHMS\Backend` tree for `FetchDonationForAutowithdrawal`, `UpdateAutoPaymentStatus`, `UpdateEXEPaymentStatus`, `IsAutowithdrawalComplete`: no caller), and the dev server has **no SQL Agent job** for it (`msdb.dbo.sysjobs`: only `syspolicy_purge_history`). Evidence of an external scheduled program outside this repository:
    - `Donor.UpdateEXEPaymentStatus(@RefId, @FuzeId, @Amount, @ResultCode, @ResultDetails, @PaymentStatus, @AccountType, @RecurringTransactionId, @MMUserID, @TransactionOn, @RecurringDate)`: for the instalment of `@RecurringTransactionId` dated `@RecurringDate`, sets `FuzeId, PaymentStatusId, ACHTransactionRefId, PaymentMethod = @AccountType, IsTransactionCompleted 1, TransactionCompletedOn`, and logs a row in `Donor.DonationExePaymentStatusDetails`. That table has **72 rows written daily at about 05:00 from 2024-03-14 to 2024-07-01** (ResultCode 200: 68, 201: 4; PaymentStatus 0 or 2; AccountType '4' = CC: 29, '5' = eCheck: 43; `ResultDetails` 'S' / 'E', truncated by the varchar(1) parameter).
    - `Donor.Donations.MMRecurringTransactionId` (bigint) is set on 172 recurring / scheduled rows and **no module in the database and no code in `LEG` writes it**: the schedule id lives at MM.
    - An older path exists, unused: `Donor.FetchDonationForAutowithdrawal` (due rows: `IsAutoPayment 1`, `TransactionOn <= now`, `IsAutowithdrawalComplete 0`, not stopped, donor with `MM_UserId`, joined to `MattMoneyDetails` of the donor's home organisation) and `Donor.UpdateAutoPaymentStatus` (sets Amount, ids, status, `IsAutowithdrawalComplete 1`); `IsAutowithdrawalComplete` is 0 on all 664 rows.
13. Stop: My Giving Stop Recurring (1.5) sets status 4 on every unpaid instalment.

**E. Failure recording**
14. Only the wishlist path records a provider failure: `ACH.UpdateFailedTransactionInfo` -> `ACH.FailedTransactionInfo(RefId, FuzeId, TotalAmount, ResultCode, ResultDetails, AccountType, MMUserID, PaymentStatus 0, InsertedOn)`; the `@DonationId` parameter is accepted but **not inserted** (26 rows, all `DonationId` NULL, ResultCode 2, 2024-01-12..2024-01-30; texts "Account details not found" 10, "OrgId,MMUserId,PaymentAmount,PaymentId columns are mandatory.." 8, "Error:There was an error processing your transaction: 4001: Risk Duplicate" 8).
15. A full provider webhook record procedure exists, unused: `ACH.UpdatePaymentStatus` (about 100 parameters, INSERT / UPDATE `ACH.UpdateTransInfo`, then `ACH.DeleteTransactionDetails`); `ACH.UpdateTransInfo` has 0 rows and no caller in `LEG`.

**Payment status codes** (no lookup table; labels in `my-giving.js` 272-303 and `Donor.FailedOnlineDonations`): 0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal, 6 Disputed, 7 On Reserve. As written by the code: 7 = saved, waiting for the provider (`SaveDonationDetails`); the return sets the provider's status (data: 0 or 3); the settlement callback sets the final one; 4 = stopped by the donor. Page note: "New and On Reserve payment status is processing." (`MyGiving.cshtml` 84). Only 3 counts as paid anywhere (phase 2).

**What the gateway interface must offer (derived from the calls above)**

| Legacy call | Inputs | Outputs | Used for |
|---|---|---|---|
| `POST api/MMPayment/MMAccessToken` | provider org id, amount, our donation id (or user id for account set-up), IsChangeAccount, IsRecurring, return URL, provider user id, e-mail | `ResultCode`, `ResultDetail` (= access token) | start a hosted payment / account page |
| browser `profile?AccessToken=` | token | redirect to the return URL with RefId (provider transaction ref), TotalAmount, FuzeId (provider merchant / account id), ResultCode, ResultDetails, PaymentStatus, AccountType, ID (our donation id), UserID (provider user id) | one-time payment, account set-up / change |
| `POST api/MMAutoPayment` (JSON `OrgId, MMUserId, PaymentAmount, PaymentId`) | provider org id, provider user id, amount, our donation id | `TransRefID, FuzeID, PaymentId, IsAutoPayment, ResultCode, ResultDetail, AccountType, MMUserId, Amount` (class `PaymentStatus`, `AREA\Models\DonorDetails.cs` 204-215) | charge the stored account without the donor (wishlist) |
| `POST api/MMUpdateOrgDetails` | organisation details | `OrgId`, `MMOrgId` | register an organisation |
| inbound `api/UpdatePaymentStatus` | ACHTransactionRefId, FuzeId, PaymentStatus | `{ResultCode, ResultDetails}` | settlement status change |
| inbound `api/MattMoneySettings` | OrganizationId, MMOrganizationId, FuzeId, MerchantId, AchEnable | `{ResultCode, ResultDetails}` | organisation provider settings |
| inbound (external program) `Donor.UpdateEXEPaymentStatus` | RefId, FuzeId, Amount, ResultCode, ResultDetails, PaymentStatus, AccountType, RecurringTransactionId, MMUserID, completed-on, instalment date | - | result of a recurring charge |

**Sensitive items** (names only): settings `AppSettings:MMAPIurl`, `MMOgdId`, `MMFuzeId`, `MMMerchantId`, `DMSRedirectUrl`, `RediretAccountSetupUrl`, `AchFuzeTestingOrgId` in the committed `appsettings.json` and `wwwroot\AppData\ConfigurationSettings.json` of both projects (inventory B 3.7 already records committed credentials there); table `dbo.MattMoneyDetails` columns `FuzeId`, `MerchantId` (merchant identifiers, 86 rows); `dbo.UserDetails.MM_UserId`; `ACH.UpdateTransInfo` columns `Insight_Private_API_Key`, `Token`, `Token_SF`, `Fuze_Account_ID`, `CC_Last_4`, `ACH_Last_4`, `Expiration_Month`, `Expiration_Year`, `Account_Name` (0 rows). No card number, CVV or bank account number is stored in any Donor table or sent through the Donor API. The API logs the full MM request URL (amount, ids, return URL; `DMS_EventDonationController` 145-150) and the MVC logs every MM answer with user id, account type and refs (`UpdatePaymentStatus.cs` 184-185, 211-212).

### 1.3 D-A.4 Anonymous inbound endpoints

| Endpoint (verb) | File:lines | Writes | Check |
|---|---|---|---|
| `api/UpdatePaymentStatus` (POST) | `MVC\Controllers\UpdatePaymentStatus.cs` 75-111 | `Donor.Donations.PaymentStatusId`, `EMS.ParticipatePayment.PaymentStatus`, `ACH.PaymentStatus` via `dbo.UpdatePaymentStatus` | none (no attribute, no signature, any status value) |
| `paymentstatusupdate` (any verb) | `EndUserController.cs` 542-576 | same | none |
| `api/UpdatePaymentStatus/update-wishlist` (GET) | `UpdatePaymentStatus.cs` 112-252 | donations, charges, failures (1.4) | MVC session only (`MM_RefId`) |
| `api/UpdatePaymentStatus`, `/{id}` (GET), `/{id}` (PUT, DELETE) | 43-68 | none (scaffold returns "value1", "value2") | none |
| `api/MattMoneySettings` (POST) | `MattMoneySettings.cs` 34-72 | `dbo.MattMoneyDetails` | none |
| `api/MattMoneySettings/update-Mattmoney-userid` (POST) | 74-105 | `dbo.UserDetails.MM_UserId` of any user id, session | none |
| `donation?ResultDetails=...&ID=...&PaymentStatus=...` (GET) | `EndUserController.cs` 95-171 | `Donor.Donations` payment columns of any donation id | none (D-A.3) |
| `donation?IsfromVMSorEMS=1&UserId&RoleId` (GET) | same, 127-133 | `IsDMSAccess`, `DMSRoleId` of any user of the session organisation | none |
| `addtowishlist?MMUserId&Id` (GET) | `EndUserController.cs` 172-200 | `dbo.UserDetails.MM_UserId` of any user id | none |

Data: `ACH.PaymentStatus` 174 rows (status 0: 109, 3: 65; 2023-12-13..2024-05-01); 70 `EMS.ParticipatePayment` rows carry an ACH ref (the callback is shared with the Event area).

### 1.4 D-A.30 / D-A.41 Wishlist and Add to Cart

**Screen** `AREA\Views\EndUser\AddtoWishlist.cshtml` (route `addtowishlist`; heading "My Wishlist"; seeded `/wishlist`), JS `JS\pages\wishlist.js` (518 lines). Entry: Donor menu "My Wishlist"; event card "Interested" (`events.js` 15-30, `AddWishList`); explore page; dashboard modal "You Have Events In Your Wishlist" / "Would you like to Review?" when `check-wishlist-exists` returns a count > 0 (`EndUserDashboard.cshtml` 320-335, 449-470); Event details back link (`Event_Details.cshtml` 245).
- Add: `AddWishList?DonorId&EventId` (`DMS_EventsController` 35-58, GET) -> `Donor.SaveWishList`: insert when the (donor, event) pair has no row; restore a deleted row; otherwise return the event id -> toast "Already Added to Wishlist." (title "Events", `events.js` 30). Data: no duplicate pair.
- List: `donor-wishlist?DonorId` (`DMS_MyActivitiesController.GetWishlist` 197-229) -> `Donor.GetDonorWishList`: T0 the donor's not-deleted rows with event name, description, `FundRaisingAmount` (Goal), Raised (online status 3 + in-hand cash + cheques **of any status**, gifts excluded), `OrganizationID`, `OrganizationName`, `MattMoneyDetails.MMOrganizationId` of the event's organisation, the donor's `MM_UserId`; T1 the donor's joined groups (`StatusId 2`, group not deleted; membership `IsDeleted` / exit not checked); T2 organisation ids.
- Grid (149-156): Action (View `event-info?EventId&Wishlist=1`, Remove), Organization Name "Name (id)", Event Name, Description (+ "Goal: $x - Raised: $y"), Amount (text, maxlength 10, digits and one dot with 2 decimals, `isNumberKey` 319-338), Donate As Individual / Group select, Donate As Group (optgroups "Family Groups" / "Friends Groups"; "You do not have any groups."; required when Group). Rows of organisations without MM set-up are disabled and listed in the note "... has not yet set up the Matt Money payment service. Please contact the administrator for further details." (170-206). Total shown under the grid; Pay enabled only when total > 0 and the donor has `MM_UserId` (339-375).
- The amount is **not stored** (`Donor.MyWishlist` has WishlistId, DonorId, EventId, IsDeleted): "edit amount" is the input of the page only.
- Remove: confirm "Are you sure to remove the event?" (Yes / No) -> `remove-donor-wishlist?WishlistId` -> inline SQL `Update[Donor].[MyWishlist] Set IsDeleted = 1 Where [WishlistId] = {id}` (`DMS_IMyActivitiesRepository.cs` 186; no donor check) -> "Removed Successfully." (title "My Wishlist").
- Count: `check-wishlist-exists?DonorId` -> inline `select count(WishlistId) ... where DonorId = {id} and IsDeleted = 0` (198).
- Pay (`FetchWishlist`, 377-405): one record per grid row `EventId,DonorTypeId,DonorId,DonatedBy,Amount,MMOrgId,OrgName,EventName$` (390), sent as `DonationInfo` to the MVC `GET api/UpdatePaymentStatus/update-wishlist` (423). Total 0 -> browser `alert(total)` (401; the $1 toast is commented out). Server (`UpdatePaymentStatus.cs` 112-252): strip quotes, split on `$` then `,`; for each record with `float` amount > 0: `Donor.SaveDonationDetails` (frequency 1, `OrgId 0`) -> POST `{MMAPIurl}api/MMAutoPayment {OrgId = MM org id, MMUserId = session MM_RefId, PaymentAmount, PaymentId = DonationId}` (one call after another, `Timeout -1`); `ResultCode <> 0` -> grid row "Failed" + MM text and `ACH.UpdateFailedTransactionInfo` (passes `DonationId`); `ResultCode = 0` -> row "Succeeded" / "Your payment was successful" and `Donor.UpdatePaymentInfo` (passes `ID`, PaymentStatus 0). An empty MM answer deserialises to `ResultCode 0` and is reported as success. Answer: table Orgname, Eventname, Amount (MM's amount), Paymentstatus, Paymentdetails -> modal "Payment Statement Summary" (Event, Amount, Payment Status, Payment Details; 226-247).
- Not reachable from `LEG`: `Donor.SaveDonationWishTrasacationDetails` (INSERT `Donor.DonationTransactionsWishlist(Amount, DonorId, OrgId)`) and the `@IsfromWishlist = 1` branch of `UpdatePaymentInfo`; yet the table has 84 rows (2024-02-06..2024-03-04) and 76 donations carry `WishListTransactionId`: a newer wishlist flow ran against this database whose code is not in the repository.
- **Add to Cart** (`addtocart`, `EndUserController.AddtoCart` 34-46, `AddtoCart.cshtml`): static mock, hard-coded rows, inputs `txt1..3`, no data call; menu link commented out (`_LayoutDMSMenu.cshtml` 136).

### 1.5 D-A.31 My Giving

**Screen** `AREA\Views\EndUser\MyGiving.cshtml` (route `my-giving`; heading "My Giving"; seeded `/my-giving`), JS `JS\pages\my-giving.js` (575 lines).
- Note "New and On Reserve payment status is processing. If the donation type is empty it will consider as online donation." (84). Tabs "Single Transaction" and "Recurring Transaction" (88-99; last tab kept in localStorage `TabId`). **No in-hand tab**: `TransactionType 3` is never requested.
- Donor Type radios Individual / Group Donors (105-115). Filters (Single tab only): "Is Online Donation?" (All -1 / Yes 1 / No 2), Donation Type (All / By Cash 1 / By Gift 2 / By Check 3 / By CC 4 / By eCheck 5; list narrowed by the online filter), Payment Status (All / Processing 1 / Funded 2 / Cancelled 3; online-only list 0..7 when online = Yes or type CC / eCheck; disabled for Cash and Gift) (`Bindddloptions`, 324-436).
- Single grid (161-172): Event Name, Organization Name, [Group Name], Donation Type, Donation Date, Donation Category, In Kind, Gift Type, Check Number, No Of Gifts, Status, Amount, footer total.
- Recurring tab: "Active Recurring Transactions" (Action Edit `/donation?TransactionId={RecurringTransactionId}` and Stop, Event Name, [Group Name], Donation Frequency (5 "Anually", 4 "Monthly", else "Weekly"), Effective Date (instalment date), Start Date, End Date, Amount; instalments of one schedule grouped under an expandable first row); "Inactive Recurring Transactions" (Event Name, [Group Name], Donation Frequency, Donated Date, Transaction Status, Amount) (199-283).
- `get-my-giving?DonorId&DonorTypeId&TransactionType&IsonlineDonation&DonationType&PaymentStatus` (`DMS_MyActivitiesController.GetMyGiving` 289-336, no verb attribute; `IsonlineDonation` bound to the procedure parameter `@IsInkind`) -> `Donor.GetDonorDonationDetails`:
  - Type 1: view `Donor.OverAllDonations` rows of the donor and donor type with frequency 0 or 1 (in-hand rows and one-time online rows), joined to `Event.InKindRequests` and `Donor.DonorDetails`; filters as above (Processing = online status 0, 1, 7 or cheque 0; Funded = online 3, in-hand cash / gift, cheque 1; Cancelled = online 2, 4, 5 or cheque 2; status 6 matches no filter); labels "By Cash", "By Gift", "By cheque", "By CC", "By eCheck"; newest first.
  - Type 2: active = rows of frequency 2-5 of schedules not stopped with status 0, 1 or 7 (not deleted); inactive = rows of stopped schedules with status 2-6. Funded instalments of a running schedule and unpaid instalments of a stopped one appear in neither list; money pledges (frequency 2) appear as "Weekly" recurring rows (label fallback).
- Stop Recurring modal (287-340): Event Name (read only), Stop On (`dpRecurringstop`, future date, required "Please Select Date."), Comments (`txtComments` maxlength 200); the click handler is bound to the inner `<span id="btnstoprecurring">`, which is hidden below the `sm` breakpoint (331-333). `stop-recurring?TransactionId&StopOn&Comments` (GET; 337-367) -> `Donor.StopRecurringTransaction`: `RecurringTransactions SET IsRecurringstopped 1, RecurringStoppedOn = @StopOn, RecurringStopedPurpose = @Comments` and `Donor.Donations SET PaymentStatusId 4, IsRecurringstopped 1` for **every** instalment of the schedule without `FuzeId` / ref, whatever its date. Toast "Recurring Stoped Successfully." (title "My Giving").
- Edit (`/donation?TransactionId=`): `get-donation-info?TransactionId` (`GetDonationInfo` 66-89) -> `Donor.EditRecurringTransaction`: T0 schedule + event header (organisation from **`optionccom.dbo.Organization_BASE`**, another database, inner join) + frequency, prayer, donor type, group; T1 all rows of the schedule for frequencies 3 and 4. The page fills the form, shows Update (`event-donation.js` 518-592; weekdays re-derived from the instalment dates, 593-632). Update -> `Update-donation-details?DonationInfo=<JSON>` (GET; controller 214-281; JS 349-424 sends no OrgId, category or shared group): inline SQL `DELETE FROM Donor.Donations WHERE CONVERT(VARCHAR,TransactionOn,101) >= CONVERT(VARCHAR,GETDATE(),101) AND FuzeId IS NULL AND ACHTransactionRefId IS NULL AND RecurringTransactionId = {id}` (`DMS_IEventDonationRepository.cs` 102), then `Donor.SaveDonationDetails` **without `@TransactionId`** -> a new schedule row. Toast "Updated Successfully." on any answer. `Donor.UpdateRecurringTransaction` (delete + save + stop + prayer update) has no caller.

### 1.6 Failed Donations (Donor)

**Screen** `AREA\Views\EndUser\Faileddonation.cshtml` (route `donor-failed-donation`; heading "Failed Donations"; seeded `/failed-donation`), inline script (130-277). Tabs "Online Donations" / "Inhand Checks" (46-56); the online tab opens when it has rows.
- Online grid: Event Name, Donation Category, Reference Id, Failed Reason, Failed Date, Amount. Cheque grid: Event Name, Donation Category, Check Date, Check Number, Reason, Check Amount.
- `FetchAllFailedDonations?DonorId` (`DMS_MyActivitiesController` 421-445) -> `Donor.FetchAllFailedTransactions` ActionId 1: T0 `ACH.FailedTransactionInfo` rows whose `MMUserID` = the donor's `MM_UserId`, LEFT JOIN `Donor.Donations` on `DonationId`, **filtered `IsTransactionCompleted = 1`**; since no failure row has a `DonationId`, T0 is always empty. T1 the donor's in-hand cheques with `IsChequeStatus 2` (rejected; 0 rows today, reject built in phase 2).
- The same list is on the donor dashboard (`EndUserDashboard.cshtml` 494-514). The Admin report `get-faileddonation-report` -> `Donor.FailedOnlineDonations` (online rows with status not 3 or 7 and `IsTransactionCompleted 1`) belongs to phase 6.

### 1.7 D-B.9 In-kind commitments API

Built in phase 2: `Donor.usp_Commitment_Manage` ActionId 1 (script 017; typed `Donor.PledgeLineList`, donor from the token, quantity 0 removes) behind `CommitmentController` (PUT). Legacy behaviour recorded in `D_phase2_donations_recheck.md` 1.6. Nothing left for phase 3 except the item's state in `MAPPING.md`.

### 1.8 Prayer intentions

Written only by `Donor.SaveDonationDetails` (and the unused `UpdateRecurringTransaction`); read by `EditRecurringTransaction` (edit form), `GetDetailsforDonation` (joined on `CommitmentId`) and `Donor.GetPrayerIntention` (no caller in `LEG`). Data (42 rows): the key matches a donation id only 14, a schedule id only 8, both 15, 0 or NULL 5; max length 153 (column varchar(250), UI 200).

### 1.9 Carried from phase 2: Subscription "Paid" + Donate, money-pledge edit

- Subscription card (`Subscription.js` 7-60): `GetDMSSubscriptionDetails?DonorId&ActionId=1&OrgId` (`DMS_MyActivitiesController` 70-95) -> `Donor.GetDonorOrganizationDetails` ActionId 1: per organisation of the donor (accepted Ref rows + home row) `PaidAmount` = online `EventId = 0` donations with status 3 grouped by `DonateToOrgId` + in-hand cash of organisation donations (`IsOrgDonation 1`) + approved cheques of organisation donations + gift estimates of organisation donations **of `@OrgId` (the token organisation) only**; `MattMoneyDetails.MMOrganizationId`, `IsDMSAccess`. Card footer "Paid: $x" and Donate: link `/donation?IsShowEvent=0&Orgpay=1&OrgId&MMOrganizationId&CategoryOrgId` when `IsDMSAccess = 1` and `MMOrganizationId` set; disabled button without MM set-up; `isDisabled` link when no DMS access. Phase 1 rebuilt the card without both (0, `usp_Subscription_Manage` 1).
- Money-pledge edit: My Commitments and the donor dashboard link `/donation?TransactionId={DonationId}` (`my-commitments.js` 27, `donor-dashboard.js` 55). `Make_Donation` passes that value both to `GetDonationInfo` (as a **RecurringTransactionId**, view 726-727) and to `BindCommitmentAmountDetails` (as a DonationId, 1060-1062, 1085-1146: `fetch-commitmentamount-details?DonationId` -> `Donor.GetEventInfo` ActionId 1, any donation id, no donor check: event header + Amount, DonatedBy, DonorTypeId, DonationFequency, TransactionOn, GroupName). Update then deletes future unpaid rows `WHERE RecurringTransactionId = {DonationId}` (1.5).

---

## 2. Tables

Notation: type(length), NN = NOT NULL, DF = default. Rows from `sys.partitions` on 2026-11-17. No table below has a foreign key, a trigger or a check constraint; indexes are the clustered primary keys unless listed.

| Table (rows) | Columns | Keys | Phase-3 role |
|---|---|---|---|
| `Donor.Donations` (664) | DonationId int IDENTITY NN; EventId int NN (0 = organisation); DonorId int NN; DonorTypeId int NN (1, 2); DonatedBy int NN (group id for type 2, else donor); DonationFequency int NN (1..5); PaymentMethod varchar(50) (provider account type); Amount decimal(18,2); TransactionOn datetime NN (instalment date); PaymentStatusId int NN (0..7); ACHTransactionRefId int (provider ref); RecurringTransactionId int; FuzeId int (provider merchant ref); IsAutoPayment bit NN DF 0; IsAutowithdrawalComplete bit NN DF 0; DonateToOrgId int; OrgDonationCategoryId int; IsRecurringstopped bit DF 0; TransactionCompletedOn datetime; IsTransactionCompleted bit DF 0; GroupDescription varchar(250); WishListTransactionId int; IsDeleted bit DF 0; MMRecurringTransactionId bigint | PK; IX on (EventId, PaymentStatusId), (DonateToOrgId, PaymentStatusId), (DonorId, PaymentStatusId) (015) | every online donation, instalment and money pledge |
| `dbo.RecurringTransactions` (139) | RecurringTransactionId int IDENTITY NN; EventId int NN; Amount decimal(8,2) NN; EffectiveFrom datetime; AuthorizedUntil datetime; RecurringDate int (day of month, or the weekday string as a number); IsRecurringstopped bit NN DF 0; RecurringStopedPurpose varchar(350); RecurringStoppedOn datetime; IsDeleted bit NN DF 0; RecurringMonth int | PK | schedule of frequencies 2-5 (no donor, frequency or organisation column) |
| `Donor.Prayers` (42) | PrayerId int IDENTITY NN; RecurringTransactionId int; PrayerIntention varchar(250) NN; PostedOn datetime; EventId int DF 0; DonorId int DF 0 | PK | prayer intention (1.8) |
| `Donor.MyWishlist` (43) | WishlistId int IDENTITY NN; DonorId int NN; EventId int NN; IsDeleted bit DF 0 | PK | wishlist |
| `Donor.DonationTransactionsWishlist` (84) | TransactionID int IDENTITY NN; Amount decimal(10,2) NN; DonorID int NN; OrgId int; PaymentStatusId int; ACHTransactionRefId int; CreateDate datetime DF getdate() | PK | wishlist batch header of a flow not in `LEG` |
| `dbo.MattMoneyDetails` (86) | OrganizationId int NN; MMOrganizationId int NN; FuzeId varchar(100) NN; MerchantId varchar(100) NN; LastUpdatedDate date; IsAchEnable bit DF 0 | PK OrganizationId | organisation provider set-up |
| `dbo.UserDetails.MM_UserId` int (24 of 580 users set, 19 distinct values) | | | donor provider account |
| `ACH.FailedTransactionInfo` (26) | FailedTransactionId int IDENTITY NN; RefId int; FuzeId int; TotalAmount money; ResultCode int; ResultDetails varchar(150); PaymentStatus int; AccountType varchar(30); DonationId int; MMUserID int; InsertedOn datetime | PK | provider failures |
| `ACH.PaymentStatus` (174) | StatusId int IDENTITY NN; ACHTransactionRefId int NN; FuzeId int NN; PaymentStatus int NN; LastUpdatedOn datetime | PK | settlement callback log (Donor and EMS) |
| `Donor.DonationExePaymentStatusDetails` (72) | ID int IDENTITY NN; RefId int; FuzeId int; Amount real; ResultCode int DF 0; ResultDetails varchar(max); PaymentStatus int; AccountType varchar(30); RecurringTransactionId bigint; MMUserID int; TransactionOn datetime; TransactionCompletedOn datetime | heap | recurring-charge log of the external program |
| `ACH.UpdateTransInfo` (0) | full provider webhook record incl. the sensitive columns of 1.2 | | unused |
| Read, built earlier | `Donor.Event`, `Donor.EventItem`, `Donor.EventImage` (013), `Donor.OrgDonationPurposeCategory` (51), `Donor.GroupsDetails` (21), `Donor.DonorGroupMembers` (53), `Donor.InKindOrCashInHand` (81) and child tables, `Donor.Commitments` (19), `Donor.EventFundRaisingStatus` (8), `Donor.EventsSharedViaGroup` (14), `Donor.Ref_DonorDetails`, `dbo.Organizations`, `Survey.SurveySetting` | | headers, pickers, totals, shared-event join |
| Dead (0 rows, no writer in `LEG`) | `dbo.RecurringTransactionDates`, `Donor.RecurringTransaction`, `Donor.Ref_Donations` | | leave |
| Not Donor | `EMS.ParticipatePayment` (182), `EMS.Donations` (20) | | share `dbo.UpdatePaymentStatus` |

**Data facts** (2026-11-17)
- `Donor.Donations` by frequency / status (rows; amount): 1/0: 113 (562.73, all with provider refs); 1/3: 33 (50.83); **1/7: 300 (19,448.98, no provider ref: saved, never paid)**; 2/0: 6, 2/2: 1, 2/4: 4, 2/7: 22; 3/0: 30, 3/2: 2, 3/3: 8, 3/4: 12, 3/7: 26; 4/0: 13, 4/2: 1, 4/3: 3, 4/4: 29, 4/7: 27; 5/0: 6, 5/4: 8, 5/7: 20. Paid (status 3) total 44 rows. `IsAutoPayment 1` on every frequency 2-5 row; `IsAutowithdrawalComplete` 0 everywhere; 163 rows are due (date passed), auto-pay and not charged.
- Instalment dates 2023-08-31..2025-04-01; none in the future today. Schedules referenced: frequency 2: 23 (one row each; 10 of the 33 frequency-2 rows have no schedule), 3: 25 (78 rows), 4: 32 (73), 5: 23 (34). 36 `RecurringTransactions` rows have no donation (replaced by edits, 1.5); every `RecurringTransactionId` of a donation exists. `RecurringTransactions`: 119 running, 18 stopped, 2 deleted; 15 rows carry `RecurringMonth`.
- `PaymentMethod`: NULL 450, '0' 61, 'Credit Card' 71, 'Credit' 5, 'eCheck' 9, '4' 28, '5' 40 (the last two written by the external program).
- Donor type / target: individual to events 553 (327 with `DonateToOrgId`), group to events 57, individual to organisations 49 (48 with a category), group to organisations 5. Amount 0.01..6,000.00; 58 rows below $1.00.
- `dbo.MattMoneyDetails`: 86 rows, 41 for organisation ids not in `dbo.Organizations`, 36 with FuzeId / MerchantId / ACH enabled, 84 distinct `MMOrganizationId`; 45 of 105 organisations have a row.
- `Donor.MyWishlist`: 22 live (14 donors, 16 events), 21 deleted, no duplicate pair, every event resolves in `Donor.Event`.
- `Donor.DonationTransactionsWishlist`: 84 (status NULL 47, 0 37); 76 donations point to it.

---

## 3. Defects and security holes

| # | Finding (evidence) |
|---|---|
| 1 | Payment return trusted from the browser: GET `/donation` with `ResultDetails`, `ID`, `PaymentStatus`, `RefId`, `FuzeId`, `AccountType` updates any donation (`EndUserController` 134-156, `Donor.UpdatePaymentInfo`); no signature, no server call to the provider, no owner check, amount and ResultCode ignored; `EndUserController` has no `[Authorize]` (D-A.3) |
| 2 | Anonymous inbound endpoints change money and settings: `api/UpdatePaymentStatus`, `paymentstatusupdate`, `api/MattMoneySettings`, `update-Mattmoney-userid`, `addtowishlist?MMUserId&Id` (1.3); any status value, no transition rule (Funded can go back to New); `UpdateMMSettings` updates by `MMOrganizationId`, so one call can rewrite another organisation's FuzeId / MerchantId (D-A.4) |
| 3 | Privilege escalation by URL: `/donation?IsfromVMSorEMS=1&UserId&RoleId` sets `DMSRoleId` (2 = Admin possible) and DMS access of any user of the session organisation (`EndUserController` 127-133, `Donor.AuthorizeVMSUserInDMS`) |
| 4 | Every id comes from the browser on JWT endpoints: DonorId, DonatedBy, OrgId, EventId, category, MM ids and RedirectUrl (`save-donation-details`), TransactionId (`get-donation-info`, `Update-donation-details`, `stop-recurring`), DonationId (`fetch-commitmentamount-details`), WishlistId, DonorId (`donor-wishlist`, `check-wishlist-exists`, `AddWishList`, `get-my-giving`, `FetchAllFailedDonations`, `GetDMSSubscriptionDetails`): any signed-in user reads or changes any donor's giving, schedules and wishlist; no check that the group is the donor's, that the event is fund-raising or of one of his organisations |
| 5 | State changes through GET: `save-donation-details`, `Update-donation-details`, `stop-recurring`, `remove-donor-wishlist`, `AddWishList`, `update-wishlist`, `add-mmaccount-info`; `GetMyGiving`, `StopRecurring`, `UpdateEcheckPaymentDetails` have no verb attribute |
| 6 | MM access token requested on every save, MM `ResultCode` ignored, `"200$"` returned even when MM failed (controller 143-158); query values concatenated without URL encoding; `Timeout = -1`; the donation row is committed before the call, so abandoned payments stay status 7 forever (300 one-time rows) |
| 7 | Frequencies: annual never passes `@RecurringMonth` (controller 119-133), so `DateRange_To_Year` builds `DATEFROMPARTS(year, 0, day)`, which raises an error whenever a day qualifies; monthly / annual start date replaced by `{month}/{RecurringDate}/{year}` of the chosen date (115-118), so the first instalment can fall before Effective From; weekly days stored in an int column (leading zeros lost); the client check of the annual range reads the monthly field (`event-donation.js` 788); frequency 6 accepted by the procedure; day of month limited to 28 |
| 8 | `Donor.Prayers.RecurringTransactionId` mixes donation ids, schedule ids, commitment ids and 0 (1.8); `SaveDonationDetails` returns `DonationId` = the schedule id (weekly) or 0 (monthly, annual), which is then sent to MM as the payment id |
| 9 | `SaveDonationDetails` has no transaction (schedule row, instalments, prayer, membership); `@Amount DECIMAL(8,2)` vs column decimal(18,2); `@OrgId` stored as `DonateToOrgId` only for organisation donations; no server minimum (58 rows below $1.00, minimum 0.01) and the client tests `> 0` |
| 10 | Edit of a schedule (`Update-donation-details`): inline SQL by concatenation; future rows chosen by comparing `MM/dd/yyyy` **strings** (`>=` is wrong across months and years); `@TransactionId` not passed, so a new schedule row is created and the old one is orphaned (36 rows); no transaction (a failed save loses the schedule); OrgId, category, shared group and prayer id dropped; "Updated Successfully." shown whatever the answer |
| 11 | Money-pledge edit passes a `DonationId` where a `RecurringTransactionId` is expected (1.9): it loads the wrong schedule and the update can delete future unpaid rows of an unrelated schedule whose id equals the donation id |
| 12 | Stop Recurring cancels every unpaid instalment regardless of Stop On (past due ones too); no owner check; Comments 200 in the UI, 250 in the procedure, 350 in the column; the click handler sits on a span hidden on small screens (`MyGiving.cshtml` 331-333) |
| 13 | My Giving lists: funded instalments of a running schedule and unpaid ones of a stopped schedule are in no list; money pledges shown as "Weekly"; status 6 in no filter; "Funded" fallback label; in-hand tab never requested; `Bindddloptions` appends to an undefined variable in its else branch; the whole list is built in the browser |
| 14 | Pay enable reads `MattMoneyDetails` of the token organisation (`GetEventInfo` `@OrgId`), not of the event's organisation; the MM org sent to MM comes from the link (`MMOrgId`) |
| 15 | Wishlist payment (D-A.41): `$` / `,`-delimited string (names with a comma or `$` shift fields), float amount, MVC session `MM_RefId` instead of the token, synchronous one-by-one MM calls without timeout, `OrgId 0` on the donation, empty MM answer treated as success, failure branch passes `DonationId` and success branch `ID` (`UpdatePaymentStatus.cs` 189-196 vs 216-223), `ACH.UpdateFailedTransactionInfo` drops `DonationId`, summary shows MM's amount, `alert()` on a zero total |
| 16 | Failed Donations online tab is always empty (no `DonationId` stored + `IsTransactionCompleted = 1` filter); failures are matched by `MM_UserId`, which 24 accounts share as 19 values, so a donor could see another account's failures |
| 17 | Inline SQL by concatenation: `remove-donor-wishlist` (no donor check), `check-wishlist-exists`, `Update-donation-details` |
| 18 | `get-donation-info` reads `optionccom.dbo.Organization_BASE` (another database) with an inner join: a schedule whose organisation is missing there does not load |
| 19 | `GetEventInfo` writes `UserDetails.IsDMSAccess` on every read (phase-2 defect 14, also on Make Donation) |
| 20 | Donating to an event shared through a group silently makes the donor an accepted, subscribed member of the event's organisation, based on a browser value (`SharedEvent_GroupId`) |
| 21 | Subscription Paid: gift estimates counted only for the token organisation, other parts for every organisation; wishlist "Raised" counts cheques of any status and no gifts; three different "raised" formulas (phase-2 defect 18) |
| 22 | `UpdatePaymentInfo` / `UpdateEXEPaymentStatus` / `UpdateAutoPaymentStatus` declare `@ResultDetails varchar` (= varchar(1)) and `@TotalAmount` / `@Amount float`; `UpdatePaymentInfo` never updates `MM_UserId` (no caller passes `@DonorId`) |
| 23 | `UpdateEcheckPaymentDetails` (`update-echeck-payment`): no caller, any verb, `Amount float` and `AccountType` bound as Int64, returns the controller's `HttpResponse` object |
| 24 | Payment statuses have no lookup table; status 7 is the "saved, unpaid" state but is labelled "On Reserve"; three code lists exist (JS, `FailedOnlineDonations`, `GetDonorDonationDetails`) |
| 25 | Logs hold the MM request URLs and answers (amount, MM user id, refs, account type) (1.2); CORS `AllowOrigin` any |
| 26 | Recurring charging depends on a program outside the repository and a provider schedule id (`MMRecurringTransactionId`) written by nothing in the database; the in-database auto-withdrawal procedures are unused |
| 27 | Dead UI kept in markup: organisation pay-as with hard-coded names, terms checkbox, account picker with sample card numbers (`Make_Donation.cshtml` 194-222, 436-447, 470-493); Add to Cart mock |
| 28 | Message typos used as texts: "Recurring Stoped Successfully.", "Anually", "Please select atleast one day from the week days.", "Committed Falied."; titles vary ("Donation", "Make Donation", "Donor") |

---

## 4. Out of scope or dead (with evidence)

| Item | Evidence | Disposition |
|---|---|---|
| Add to Cart (`addtocart`) | Static mock, no data call, menu link commented out (`_LayoutDMSMenu.cshtml` 136) | Drop |
| Account Settings `account-add`, `account-view`, `matt-money`, `Organization\Mattmoney.cshtml` | Static views, empty repository, menu commented out (inventory A 2.6) | Drop (card data stays at the provider) |
| Pay As Organisation, terms checkbox, account picker | Commented out in `Make_Donation.cshtml` (194-222, 436-447, 470-493) | Drop |
| `update-echeck-payment` | No caller in `LEG` | Drop (replaced by the gateway callback) |
| `Donor.UpdateRecurringTransaction`, `Donor.FetchDonationForAutowithdrawal`, `Donor.UpdateAutoPaymentStatus`, `Donor.UpdateTransactionStatus`, `Donor.SaveDonationWishTrasacationDetails`, `Donor.GetPrayerIntention`, `ACH.UpdatePaymentStatus` | No caller in `LEG` (search of `OptionC_CHMS\Backend`) | Source of rules only |
| `Donor.UpdateEXEPaymentStatus`, `Donor.DonationExePaymentStatusDetails` | Written by a program outside the repository (72 rows, daily 05:00, 2024-03-14..07-01) | Behaviour to be re-specified behind `IPaymentGateway` (Q1) |
| `dbo.RecurringTransactionDates`, `Donor.RecurringTransaction`, `Donor.Ref_Donations`, `ACH.UpdateTransInfo` | 0 rows | Leave |
| `EMS.ParticipatePayment` branch of `dbo.UpdatePaymentStatus`, `EMS.*Payment*` procedures | EMS / Event area | Not Donor |
| `Donor.AuthorizeVMSUserInDMS` (`IsfromVMSorEMS`) | Entry from the VMS / EMS apps (Volunteer ignored; Event is its own service) | Drop |
| Post-donation survey (`fetch-admin-survey`, `save-donor-survey`) | Survey module | Phase 5 |
| Admin failed-donation report (`get-faileddonation-report` -> `Donor.FailedOnlineDonations`, `get-failed-cheque`) | Reports | Phase 6 (reads the same tables) |
| Event list / explore Donate and Interested buttons, event cards | Event screens | Phase 4 (link to phase-3 pages) |
| In-kind panel of Make Donation, `save-committment` (D-B.9) | Built in phase 2 (017) | Done |
| D-B.33 file folders | Merged ("ApplicationFilePath per service", MAPPING) | Nothing in phase 3 |
| MM organisation registration at organisation creation (`api/MMUpdateOrgDetails`) | SuperAdmin organisation screen (phase 1 dropped it, script 009) | Deferred with the provider |

---

## 5. Questions the legacy cannot answer

The provider is deferred ("interface built, provider integration deferred"). Each question has a recommended answer.

1. **Who charges scheduled and recurring instalments?** The legacy creates every instalment up front and something outside the repository charged them (external program + provider schedule id, 1.2 D). *Recommended:* Donor owns the schedule: a background job in the Donor service selects due, unpaid, not-stopped instalments and calls `IPaymentGateway.ChargeStoredMethod(...)`; the stub answers from configuration (success / decline). Provider-side subscriptions can be added behind the same interface later.
2. **Keep pre-generated instalment rows?** *Recommended:* yes, as the legacy (one `dbo.RecurringTransactions` row + one `Donor.Donations` row per instalment created on save), because My Giving, pledges, totals and reports read `Donor.Donations`; re-generate only future unpaid rows on edit, in one transaction, keeping the same schedule id (fixes defects 10, 11).
3. **Status codes and transitions.** *Recommended:* keep the stored codes 0..7 with a lookup in the Donor schema; 7 = "Pending" (saved, not yet sent / not returned), only 3 counts as paid (phase-2 rule), 4 = cancelled by the donor; transitions only forward (7 -> 0/1 -> 3 or 2; 3 -> 5/6), applied only from a verified provider callback.
4. **Trust of the return and callbacks.** *Recommended:* the browser return only displays a result read from our server; status changes come from a signed provider callback verified by `IPaymentGateway.VerifyCallback(...)` (the stub accepts a configured test secret), idempotent per provider reference; no anonymous settings or user-link endpoint (D-A.3, D-A.4).
5. **What provider data do we store?** *Recommended:* only provider references: per organisation (`dbo.MattMoneyDetails`-like: provider org id, merchant id, enabled flag) and per donor (provider customer id and stored-method reference, one per account, never shared), plus per payment the provider transaction reference and account type text. Never card or bank numbers; no secrets in the database.
6. **Legacy rows when the job starts.** 163 due-but-uncharged auto-pay rows and 300 abandoned one-time rows exist in the copy. *Recommended:* leave every legacy row unchanged and never charge rows created before the go-live (the job only takes rows created by the new code), and show status 7 rows as "Pending".
7. **Stop Recurring scope.** The legacy cancels all unpaid instalments regardless of Stop On. *Recommended:* cancel unpaid instalments dated on or after Stop On, keep the date and comment on the schedule (comment max 200, the UI limit).
8. **Annual frequency.** The legacy annual path cannot work (defect 7). *Recommended:* the month of Effective From and the chosen day (1-28) give the yearly date, from Effective From to Authorized Until.
9. **Prayer intention link.** *Recommended:* store the prayer with the donation id of the one-time donation or the schedule id of a schedule, in separate typed columns (or a `KindId`), and keep the 42 legacy rows as they are (read by event and donor only).
10. **Wishlist payment.** *Recommended:* follow the legacy: Pay charges each selected row at once as a one-time donation (frequency 1) through the stored method, with a per-row result summary (Event, Amount, Payment Status, Payment Details); rows of organisations without provider set-up are disabled; the amount stays unsaved; minimum $1.00 per row on the server.
11. **Failed donations.** *Recommended:* record a failure on the donation (status 2 Rejected + provider reason and date, linked by `DonationId`) instead of an unlinked table; the Donor page lists the caller's own failed online donations and rejected cheques; the 26 legacy `ACH.FailedTransactionInfo` rows are not shown (no donation link).
12. **Amount limits.** *Recommended:* $1.00 to 999,999.99 (the legacy client minimum and the procedure's `DECIMAL(8,2)`), two decimals, checked on the server.
13. **Pay enable rule.** *Recommended:* the event's (or the donated organisation's) provider set-up decides, not the token organisation's; the donor without a stored method is sent to the hosted set-up page instead of a disabled Pay button.
14. **Subscription Paid.** *Recommended:* per organisation of the donor, the donor's counted organisation donations from `Donor.fn_OrganizationDonation` (016): paid online (status 3) + cash + approved cheques + gift estimates, for every organisation (not only the token one); Donate shown when the organisation has provider set-up and DMS access.
15. **Shared-event membership side effect** (defect 20). *Recommended:* drop it: donating does not create a membership; the shared-event invitation flow (phase 4) owns joining.

---

## 6. Coverage list

### 6.1 API routes in scope (legacy -> phase-3 disposition)
```
get-event-info                    DMS_EventDonation.GetEventInfo (GET)           Donor.GetEventInfo (0)                                  build (Make Donation header, pay enable)
GetDetailsforDonation             DMS_Events.GetDetailsforDonation (GET)         Donor.GetDetailsforDonation (T0 groups, T2 categories)  reuse 017 ActionId 4 + 014 categories
save-donation-details             DMS_EventDonation.SaveDonationDetails (GET)    Donor.SaveDonationDetails (+Donation_InsertRepeating,   build (POST) + IPaymentGateway.StartPayment
                                                                                 DateRange_To_Table, DateRange_To_Year) + MM MMAccessToken
get-donation-info                 DMS_EventDonation.GetDonationInfo (GET)        Donor.EditRecurringTransaction                          build (schedule edit load)
Update-donation-details           DMS_EventDonation.UpdateDonationDetails (GET)  inline DELETE + Donor.SaveDonationDetails               build (PUT, in place)
fetch-commitmentamount-details    DMS_MyActivities.FetchCommitmentAmountDetails  Donor.GetEventInfo (1)                                  build (money-pledge edit load)
add-mmaccount-info                DMS_EventDonation.AddMMAccount (GET)           MM MMAccessToken (account set-up)                       interface only (stub)
update-echeck-payment             DMS_EventDonation.UpdateEcheckPaymentDetails   Donor.UpdatePaymentInfo                                 drop (no caller)
donor-wishlist                    DMS_MyActivities.GetWishlist (GET)             Donor.GetDonorWishList                                  build
AddWishList                       DMS_Events.AddWishList (GET)                   Donor.SaveWishList                                      build (POST; button lives on phase-4 event screens)
remove-donor-wishlist             DMS_MyActivities.RemoveWishlist (GET)          inline UPDATE Donor.MyWishlist                          build (DELETE)
check-wishlist-exists             DMS_MyActivities.Checwishlistexists (GET)      inline COUNT Donor.MyWishlist                           build (dashboard prompt; phase 7 page)
api/UpdatePaymentStatus/update-wishlist   MVC UpdatePaymentStatus.UpdateWishlist (GET, anonymous)  Donor.SaveDonationDetails + MM MMAutoPayment
                                                                                 + Donor.UpdatePaymentInfo / ACH.UpdateFailedTransactionInfo  build (POST, JWT) + IPaymentGateway.ChargeStoredMethod
get-my-giving                     DMS_MyActivities.GetMyGiving (any verb)        Donor.GetDonorDonationDetails (+ view OverAllDonations) build
stop-recurring                    DMS_MyActivities.StopRecurring (any verb)      Donor.StopRecurringTransaction                          build (PUT)
FetchAllFailedDonations           DMS_MyActivities.FetchAllFailedDonations (GET) Donor.FetchAllFailedTransactions (1)                    build
GetDMSSubscriptionDetails         DMS_MyActivities.GetDMSSubscriptionDetails     Donor.GetDonorOrganizationDetails (1: PaidAmount, MM)   build (extend usp_Subscription_Manage 1)
save-committment (POST)           DMS_Events.SaveCommittment                     Donor.SaveCommittments                                  built in phase 2 (017 ActionId 1)
api/UpdatePaymentStatus (POST, anonymous)        MVC                            dbo.UpdatePaymentStatus                                 build as verified callback (IPaymentGateway.VerifyCallback)
paymentstatusupdate (any verb, anonymous)        MVC EndUser.UpdatePaymentStatus  dbo.UpdatePaymentStatus                               drop (duplicate)
api/UpdatePaymentStatus GET, GET {id}, PUT {id}, DELETE {id}   MVC scaffold     -                                                       drop
api/MattMoneySettings (POST, anonymous)          MVC                            dbo.UpdateMMSettings                                    interface only (provider deferred)
api/MattMoneySettings/update-Mattmoney-userid (POST, anonymous)  MVC            dbo.UpdateMMUserId                                      interface only (account set-up return)
External MM: api/MMPayment/MMAccessToken, profile?AccessToken=, api/MMAutoPayment, api/MMUpdateOrgDetails                               IPaymentGateway (stub)
Phase 5: fetch-admin-survey, save-donor-survey (post-donation survey of Make Donation)
Phase 1 (built): GetOrganizationHistory, UpdateOrgSubscription, UpdateGroupSubscription
```
Count: 23 legacy Donor / MVC routes (17 JWT API + 6 anonymous MVC, the 4 scaffold stubs counted as one), 4 provider endpoints; 2 survey routes in phase 5.

### 6.2 MVC page routes in scope
```
donation (Make_Donation: online panel, MM return handler, schedule edit, money-pledge edit)   (Donor)  build
addtowishlist (My Wishlist, MM account set-up return)                                        (Donor)  build
my-giving                                                                                     (Donor)  build
donor-failed-donation                                                                         (Donor)  build
subscription (Paid amount + Donate link of the card; page built in phase 1)                   (Donor)  extend
EditRecurringCharges (conventional route, returns Make_Donation)                              (Donor)  drop (Edit uses donation?TransactionId)
paymentstatusupdate                                                                           (none)   drop
addtocart, account-add, account-view, matt-money                                              mocks    drop
```

### 6.3 Legacy procedures, views and functions in scope
```
Donor.SaveDonationDetails
dbo.Donation_InsertRepeating
dbo.DateRange_To_Table, dbo.DateRange_To_Year            (functions)
Donor.UpdatePaymentInfo
dbo.UpdatePaymentStatus
ACH.UpdateFailedTransactionInfo
dbo.UpdateMMSettings
dbo.UpdateMMUserId
Donor.GetEventInfo                                       (ActionId 0 Make Donation, 1 money-pledge edit; 2 event settings = phase 4)
Donor.GetDetailsforDonation                              (T0, T2; T1 built in phase 2)
Donor.EditRecurringTransaction
Donor.StopRecurringTransaction
Donor.GetDonorDonationDetails                            (reads view Donor.OverAllDonations)
Donor.FetchAllFailedTransactions                         (ActionId 1; 2 = admin cheques, phase 6)
Donor.GetDonorWishList
Donor.SaveWishList
Donor.GetDonorOrganizationDetails                        (ActionId 1 Paid; 2, 3 built in phase 1)
Donor.AuthorizeVMSUserInDMS                              (dropped)
Donor.SaveCommittments                                   (built in phase 2)
No caller in LEG: Donor.UpdateRecurringTransaction, Donor.FetchDonationForAutowithdrawal, Donor.UpdateAutoPaymentStatus,
                  Donor.UpdateEXEPaymentStatus (external program), Donor.UpdateTransactionStatus, Donor.SaveDonationWishTrasacationDetails,
                  Donor.GetPrayerIntention, ACH.UpdatePaymentStatus
Phase 6: Donor.FailedOnlineDonations
View: Donor.OverAllDonations
```
Count: 18 procedures read for phase 3 (1 built in phase 2, 1 dropped), 2 functions, 1 view; 8 procedures without a caller; 1 procedure for phase 6.

### 6.4 Tables touched
```
Write:      Donor.Donations (664), dbo.RecurringTransactions (139), Donor.Prayers (42), Donor.MyWishlist (43),
            ACH.FailedTransactionInfo (26), ACH.PaymentStatus (174), dbo.MattMoneyDetails (86), dbo.UserDetails.MM_UserId,
            Donor.Ref_DonorDetails (shared-event join, Q15), dbo.UserDetails.IsDMSAccess / DMSRoleId (GetEventInfo, AuthorizeVMSUserInDMS)
Written by code outside LEG: Donor.DonationTransactionsWishlist (84), Donor.DonationExePaymentStatusDetails (72), Donor.Donations.MMRecurringTransactionId
Read:       Donor.Event / EventItem / EventImage (013), Donor.OrgDonationPurposeCategory, Donor.GroupsDetails, Donor.DonorGroupMembers,
            Donor.InKindOrCashInHand + child tables, Donor.Commitments, Donor.EventFundRaisingStatus, Donor.EventsSharedViaGroup,
            dbo.Organizations, Survey.SurveySetting, Event.Events / Event.InKindRequests (legacy readers; replaced by 013)
Not Donor:  EMS.ParticipatePayment (182), EMS.Donations (20)
Dead:       dbo.RecurringTransactionDates, Donor.RecurringTransaction, Donor.Ref_Donations, ACH.UpdateTransInfo (0 rows each)
Other DB:   optionccom.dbo.Organization_BASE (read by Donor.EditRecurringTransaction; not to be used)
```
