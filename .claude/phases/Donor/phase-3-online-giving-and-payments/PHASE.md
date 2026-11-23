# Phase 3 - Donor Online Giving and Payments

State: Closed | Closed: 2026-11-17 | Started: 2026-11-17 | Depends on: 2 | Scope: make donation, wishlist, my giving, recurring, failed donations, payment model and IPaymentGateway (provider deferred) | Items: 8 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Design written 2026-11-17 (sections 1.1 and 2); owner GO 2026-11-17. Slices A, B and C are built and tested (section 3); the gateway e2e run, `TEST.md`, `SUMMARY.md` and the owner's click-through are open.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.3 | Payment return handled by `Make_Donation` GET query string; `UpdatePaymentInfo` trusted. Need signed gateway callback and server-side ver... | Build | Tested | slice A |
| D-A.4 | `api/UpdatePaymentStatus` and `api/MattMoneySettings` anonymous POST endpoints (ACH settlement and MM org settings). Need signed webhook ... | Build | In Progress | slice A: settlement callback; MattMoneySettings with MattMoney |
| D-A.27 | Make Donation: online money donation with 5 frequencies (immediate, scheduled, weekly with days, monthly with day, annual), authorised-un... | Build | Tested | slice A: new donations; slice B: edit and stop |
| D-A.29 | MattMoney integration: access-token redirect, return handler, auto-payment per wishlist item, failed-transaction recording, ACH status ca... | Deferred | Deferred | MattMoney gateway: interface built, provider integration deferred |
| D-A.30 | Wishlist (add, remove, edit amount, pay selected, payment summary) and Add-to-Cart mock. | Build | Tested | slice C (Add to Cart dropped, PHASE.md 1.1) |
| D-A.31 | My Giving: donations, active/inactive recurring, in-hand, filters (online yes/no, type cash/gift/check/CC/eCheck, status processing/funde... | Build | Tested | slice B: My Giving, Stop Recurring, Failed Donations |
| D-A.41 | Wishlist payment parsing defects (comma/dollar delimited query, float money, mismatched param names, synchronous MM loop). | Build | Tested | slice C: typed rows, decimal amounts checked on the server, one donation id per row |
| D-B.8 | Event donation API: `get-event-info`, `get-donation-info`, `save-donation-details` (frequencies 1 to 5, schedule rules, gateway token), `... | Build | Tested | slice A: form and save; slice B: edit |
| D-B.9 | In-kind commitments API `save-committment` -> `Donor.SaveCommittments` (CSV lists, donor from DonatedDonorId). | Build | Tested | built and tested in phase 2 |
| D-B.33 | File upload folders: Donor/EventImages, EcoSystem/Survey/{org}, EcoSystem/DefaultSurvey, EMSCoverImage, NonOptionCOrganizationLogo; no va... | Merged | Merged | File folders: ApplicationFilePath per service |
| D-B.34 | Payment gateway Matt Money (MM/ACH/Fuze): MMAccessToken and MMAutoPayment REST calls, local settings procs, public callback endpoints `ap... | Deferred | Deferred | MattMoney integration |

**Carried in from phase 2 (2026-11-16):** the Subscription card's "Paid" amount (legacy `Donor.GetDonorOrganizationDetails` ActionId 1: paid online organisation donations + in-hand cash + approved cheques + gift estimates of the organisation), next to the card's Donate link; and the money-pledge edit (My Commitments Edit -> Make Donation with `TransactionId`).

D-B.9 (in-kind commitments API) is already built by phase 2 (script 017 ActionId 1, `CommitmentController`); phase 3 only sets its mapping state. Legacy analysis: `Doc/Migration/Donor/Inventory/E_phase3_online_giving_recheck.md` (23 routes, 18 procedures, 28 defects, 15 questions).

### 1.1 Decisions (2026-11-17)

Owner answers:
- **MattMoney is available and is integrated last** (owner: "the mattmoney is available we need to put it last"). Every payment path goes through `IPaymentGateway` with a stub now. The real provider comes as the final step of the Donor migration: hosted payment page, stored-method charge, account set-up, recurring charging and its signed callbacks. Until then, scheduled and recurring instalments are created as Pending and **nothing charges them**: no job in this phase.
- **Shared-event membership side effect dropped** (Q15, defect 20): donating never creates a membership.

Defaults, from the skill section 5 (follow the legacy; fix defects and security holes). Q-numbers are those of the analysis section 5:
- **Q2. Schedules:** instalments are created up front, as in the legacy: one `dbo.RecurringTransactions` row plus one `Donor.Donations` row per instalment. Every write happens in one transaction.
- **Q2. Schedule edit:** works in place on the same schedule id. It regenerates only the future unpaid instalments (fixes defects 10 and 11).
- **Q3. Payment status codes:** stored codes 0 to 7 stay, with a lookup table `Donor.PaymentStatus`. 7 is labelled "Pending". Only 3 counts as paid. Status only moves forward (7 -> 0/1 -> 3 or 2; 3 -> 5/6), and 4 means stopped by the donor.
- **Q4. Status changes:** come only from the gateway's verified answer or a signed callback (D-A.3, D-A.4). The callback is idempotent per provider reference. The browser return only shows what the server holds.
- **Q5. Stored payment data:** only provider references, never card or bank data. Ids, amounts and the donor are never taken from the browser beyond what the donor types.
- **Q6. Legacy rows:** are never charged or changed; status 7 is shown as "Pending".
- **Q7. Stop Recurring:** cancels the unpaid instalments dated on or after Stop On. The comment is at most 200 characters.
- **Q8. Annual frequency:** uses the month of Effective From and the chosen day (1 to 28). No instalment falls before Effective From (fixes defect 7). Weekly days are stored as `char(7)` (Monday first).
- **Range cap (not in the legacy):** Authorized Until is at most 5 years after Effective From. The legacy has no limit.
- **Q9. Prayer intention:** stored in the typed columns `DonationId` / `ScheduleId`. The 42 legacy rows stay as they are.
- **Q10. Wishlist Pay:** follows the legacy. Each selected row is charged at once as a one-time donation through `IPaymentGateway.ChargeStoredMethod`, and a summary shows the result per row. The amount is not stored. The add stays idempotent ("Already Added to Wishlist.").
- **Q11. Failures:** are recorded on the donation itself: status 2 plus `FailedReason` and `FailedOn`. Failed Donations lists the caller's own failed online donations and rejected cheques. The 26 unlinked `ACH.FailedTransactionInfo` rows are not shown.
- **Q12. Amounts:** from 1.00 to 999,999.99 with two decimals, checked on the server.
- **Q13. Who can pay:** the set-up of the **event's** (or the donated organisation's) organisation decides, not the token organisation's. The rule (organisation set-up `dbo.MattMoneyDetails` + donor `MM_UserId`) sits behind `IPaymentGateway.CanPay`; the stub answers "ready" from configuration.
- **Q14. Subscription "Paid":** comes from `Donor.fn_OrganizationDonation` (016) for every organisation of the donor. Donate shows when the organisation has DMS access and can take payments.
- **Dropped:**
  - Add to Cart (mock);
  - the Account Settings mock pages;
  - Pay As Organisation, the terms checkbox and the account picker (all commented out);
  - `update-echeck-payment` (no caller);
  - `IsfromVMSorEMS` role grant (defect 3);
  - the `IsDMSAccess` write inside a read (defect 19).
- **Moved to other phases:**
  - the post-donation survey goes to phase 5;
  - the Admin failed-donation report goes to phase 6;
  - the event-card Donate / Interested buttons go to phase 4. Until then Make Donation is reached from Subscription, My Commitments and My Giving, and from an event through the API.

## 2. Design

### 2.1 Payment model and `IPaymentGateway`

`Donor.Application` interface `IPaymentGateway`, with the provider-neutral DTOs used by the service:

| Member | Used by | Stub (`StubPaymentGateway`, the only implementation in this phase) |
|---|---|---|
| `CanPay(orgSetup, donorAccount)` | Make Donation, Wishlist, Subscription Donate | `PaymentGateway:Stub:Ready` (default true) |
| `StartPaymentAsync(request)` -> status, provider reference, optional redirect | one-time donation, money-pledge pay | no redirect; answers `PaymentGateway:Stub:Outcome` (Funded 3 / Rejected 2 with a fixed reason), a generated reference |
| `ChargeStoredMethodAsync(request)` | Wishlist Pay (and the recurring charging of the MattMoney step) | same as above |
| `VerifyCallback(signature, body)` | `POST Payment/Callback` | HMAC-SHA256 with `PaymentGateway:CallbackSecret` (user-secrets, never committed) |

Settings: `PaymentGateway:Provider` (`Stub`), `PaymentGateway:Stub:*` and `PaymentGateway:CallbackSecret`. Dependency injection picks the implementation from `Provider`. The MattMoney implementation is added later behind the same interface.

### 2.2 Database (`Source/Database/Optionccom_ed/`, continuing at 019)

| Script | Objects |
|---|---|
| `019_Donor_Payment.sql` | **Lookup:** `Donor.PaymentStatus` (0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal, 6 Disputed, 7 Pending).<br>**`Donor.Donations` new columns:** `FailedReason nvarchar(250)`, `FailedOn datetime2`, `ProviderReference varchar(100)`.<br>**Callback log:** `Donor.PaymentCallback` (provider reference + status unique, received on, applied flag).<br>**`Donor.usp_Payment_Manage`:** 1 apply a gateway result to a donation (forward-only transitions, outcome `InvalidState`); 2 record and apply a callback (idempotent). |
| `020_Donor_Giving.sql` | **`dbo.RecurringTransactions` new columns:** `RecurringDays char(7)`, `DonorId int`, `DonationFrequency tinyint`. New rows fill them; legacy rows stay as they are, and their owner is read through their instalments.<br>**`Donor.Prayers` new columns:** `DonationId`, `ScheduleId`.<br>**`Donor.fn_InstalmentDates`:** inline, set-based numbers over the range, for frequencies 2 to 5.<br>**`Donor.usp_Giving_Manage`:**<br>1 create a donation or schedule (event or organisation + category, individual or own joined group, prayer, one transaction);<br>2 update a schedule or money pledge in place (owner check, future unpaid instalments regenerated);<br>3 stop a schedule (Stop On, comment);<br>4 Make Donation form (event or organisation header, the event's organisation set-up, the donor's account, joined groups, categories);<br>5 schedule or money pledge for edit (owner check);<br>6 My Giving single list (online one-time + in-hand of the donor or the donor's groups; filters online, type, status; paged; total);<br>7 My Giving recurring list (active / inactive schedules with instalments; paged);<br>8 Failed Donations (own failed online + rejected cheques). |
| `023_Donor_Wishlist.sql` | **Index:** `UX_MyWishlist_DonorId_EventId` (filtered on not deleted).<br>**`Donor.usp_Wishlist_Manage`:** 1 add (restore a deleted row, outcome AlreadyAdded); 2 remove (own row); 3 list (event, organisation, goal, raised by the phase-2 rule, can-pay flags, joined groups); 4 count. |
| `022_Donor_SubscriptionPaid.sql` | `CREATE OR ALTER Donor.usp_Subscription_Manage`, which adds `PaidAmount` and the can-pay set-up to ActionId 1 (012 is not edited). |

Every list is paged, sorted and searched in SQL, with the total in the same call (0.28). The plan is checked with `SET STATISTICS IO` on the real rows; the 100,000-row check is waived only if the owner says so again.

### 2.3 Backend (`Source/Backend/src/Services/Donor`)

| Controller | Role | Actions |
|---|---|---|
| `GivingController` | Donor | `GetDonationForm` (event or organisation id), `SaveDonation` (POST), `GetSchedule` (schedule or money-pledge id), `UpdateSchedule` (PUT), `StopSchedule` (PUT), `GetSingleGiving` / `GetRecurringGiving` (paged), `GetFailedDonations` |
| `WishlistController` | Donor | `Add` (POST), `Remove` (DELETE), `GetList`, `GetCount`, `Pay` (POST: a typed list of rows; summary per row) |
| `PaymentController` | anonymous, signature required | `Callback` (POST); answers 401 without a valid signature |
| `SubscriptionController` (existing) | Donor | ActionId 1 now returns `PaidAmount` and `CanDonate` |

The donor, the organisation and the scope always come from `UserContextData`. New outcomes are added to `DonationOutcome` (or a new `GivingOutcome`), with messages in `DonorMessageCatalog` in Title Case. Each new controller, action, service and validator gets tests in the mirrored folders.

### 2.4 Frontend (`Source/Frontend/donor`, donor module `giving` + `wishlist`)

| Path | Page |
|---|---|
| `/donation` (no menu row, as in the legacy; state `{ eventId }`, `{ organizationId }`, `{ scheduleId }` or `{ donationId }`) | Make Donation: header; amount buttons $100 / $200 / $500 / Other; frequency with its date fields; Pay As Individual / Group; category for an organisation; prayer intention. The in-kind panel links to the phase 2 pledge form. Pay / Update / Cancel; payment result dialog |
| `/my-giving` (313) | My Giving: tabs Single / Recurring; Donor Type Individual / Group; filters; Stop Recurring dialog; Edit to `/donation` |
| `/failed-donation` (315) | Failed Donations: tabs Online / In-Hand Checks |
| `/wishlist` (311) | My Wishlist: grid with amount and Donate As per row, Remove, Pay, Payment Statement Summary dialog |
| `/subscription` (309, existing) | card shows "Paid" and Donate |
| `/my-commitments` (312, existing) | money-pledge Edit opens `/donation` |

### 2.5 Slices

| Slice | Contents |
|---|---|
| A | script 019 + 020 (ActionIds 1, 4); `IPaymentGateway` + stub; `GivingController` save/form; `PaymentController`; Make Donation page for new donations |
| B | `021_Donor_GivingManage.sql` (ActionIds 2, 3, 5 to 8 of `usp_Giving_Manage`); 022; schedule edit, stop, My Giving, Failed Donations, money-pledge edit, Subscription Paid + Donate |
| C | 023; `WishlistController`; My Wishlist page |

Each slice: scripts applied twice, build 0/0, tests, `e2e-phase3.ps1` grows per slice, `npm run check` in `donor`.

## 3. Work breakdown

- [x] Design written (2026-11-17); waiting for the owner's GO
- [x] Owner GO (2026-11-17)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
  - [x] Slice A: `019_Donor_Payment.sql`, `020_Donor_Giving.sql` (ActionIds 1, 4) applied twice, exit 0; plan check on real data (LOG.md); the 100,000-row seed is open
  - [x] Slice B: `021_Donor_GivingManage.sql` (ActionIds 2, 3, 5 to 8, `CREATE OR ALTER`), `022_Donor_SubscriptionPaid.sql`, each applied twice, exit 0
  - [x] Slice C: `023_Donor_Wishlist.sql` applied twice, exit 0; plan check on real data (LOG.md)
- [ ] Backend, tests, build 0 / 0
  - [x] Slice A: `IPaymentGateway` + `StubPaymentGateway` (`PaymentGatewaySetting`), `GivingController` (GetDonationForm, SaveDonation), `PaymentController` (Callback, `PaymentSignatureFilter`), tests (Donor API 542 -> 609, Application 362 -> 398); build 0 / 0
  - [x] Slice B: `GivingController` GetSchedule, UpdateSchedule, StopSchedule, GetSingleGiving, GetRecurringGiving, GetFailedDonations; `SubscriptionController` GetList PaidAmount / CanDonate; tests (Donor API 643, Application 423); build 0 / 0
  - [x] Slice C: `WishlistController` (GetList, GetCount, Add, Pay, Remove), `WishlistService`, validators, tests (Donor API 694, Application 455); build 0 / 0
- [ ] End to end: `e2e-phase3.ps1` direct and through the gateway
  - [x] Slice A direct on a working-tree instance (5196, and 5197 with the stub rejecting): 18/18; `e2e-phase2.ps1` 77/77 regression; the gateway run is open
  - [x] Slice B direct on own instances 5196 / 5197: phase 3 29/29, phase 2 77/77, phase 1 91/91
  - [x] Slice C direct on own instances 5196 / 5197 (Rejected) / 5198 (not ready): phase 3 37/37, phase 2 77/77, phase 1 91/91
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
  - [x] Slice A: module `giving`, Make Donation `/donation`; `npm run check` passes; not clicked through in a browser
  - [x] Slice B: Make Donation edit mode, `/my-giving`, `/failed-donation`, Subscription Paid + Donate, My Commitments money-pledge Edit; `npm run check` passes; not clicked through in a browser
  - [x] Slice C: module `wishlist`, My Wishlist `/wishlist`; `npm run check` passes; not clicked through in a browser
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`
  - [x] Slice A: notes, `MAPPING.md`, `LOG.md`, `API-CONTRACT.md`; `TEST.md` and `SUMMARY.md` at the phase close
  - [x] Slice B: `API-CONTRACT.md`, `MAPPING.md`, notes in both places, `LOG.md`
  - [x] Slice C: `API-CONTRACT.md`, `MAPPING.md`, notes in both places, Optionccom_ed README (023, next 024), `PHASES.md`, `LOG.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

