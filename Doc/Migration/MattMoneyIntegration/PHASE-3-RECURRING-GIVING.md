# Phase 3: Recurring giving, charging job, reconcile, failed donations

Branch: MattMoney `feature/donor-to-mattmoney` (phases 1 and 2 uncommitted in the same tree). Decision 2 of `GAP-ANALYSIS.md`: Option A, extend MM's own recurring payment schedules and the `MattMoneyEXE` rather than port Donor's tables and job. Behaviour follows the Donor service (`Source/Backend/src/Services/Donor`, database `optionccom_ed`) where MM has no rule.

## Scope

| # | Item | What |
|---|---|---|
| R1 | Recurring gift schedule | A donor (role 5, church Platform org) sets up a recurring gift: weekly, monthly, annual, or a scheduled one-time gift on a future date; start date, optional "authorised until" end date, amount, category or event, prayer intention, saved MM payment account. Built on MM's subscription schedules, adding the missing frequencies and fields in a `Donor` side table where MM's own tables cannot carry them. |
| R2 | My recurring gifts | Donor lists, pauses or stops a schedule (stop date + comment, as in Donor); admin sees all schedules of the org (server paged). |
| R3 | Charging job | A donation step in `MattMoneyEXE`: picks due instalments, charges the saved account through the same exactly-once path as phase 2 (idempotency key per schedule + due date), writes a `Donor.Donation` row per instalment, moves the next due date, ends the schedule after its authorised-until date. |
| R4 | Reconcile | The same job checks donations stuck in Processing (older than a threshold) against MM's payment record and settles them Completed or Failed; never charges again. |
| R5 | Failed donations | Donor sees their failed gifts (declined, returned, rejected cheques); admin report of failed donations, server paged. |

## Safety rules

- Exactly once per instalment: claim `(ScheduleID, DueDate)` under a unique index before charging; a crash between claim and charge leaves Processing for R4, never a second charge.
- The EXE step runs per org, isolated: one org's failure logs and moves on.
- No real payments: tests use mocks; no Payroc call on dev.
- Scripts: dated, guarded, re-runnable; applied to dev `optioncmm` twice.

## Status

**Separation (2026-12-16), supersedes Option A below.**
- A recurring gift is now a `Donor.RecurringGift` row only, with its own identity key (`SubscriptionID INT IDENTITY`). No `Billing.SubscriptionRecurringTransactions` header or Members row is written.
- The `NOT EXISTS ... Donor.RecurringGift` guards were removed from the seven MattMoney subscription procedures, which are back to their original text (`2026-12-16_Donor_Restore_MattMoney.sql`).
- The ACH files and tests and the PaymentInfrastructure `SQLParams` / `StroredProc` are restored. Instalments are charged through `ACHPaymentService.SaveAchPaymentAsync` unchanged.
- The MattMoneyEXE Donor block is an additive, isolated step after the existing steps, with its own try/catch. It runs the status sync first, then reconcile and charge.

Built 2026-12-15 on `feature/donor-to-mattmoney` (not committed). Nothing has run against a payment provider.

**Built**
- Script `database/2026-12-15_Donor_Recurring.sql`, applied to dev `optioncmm` twice: both runs clean. A rolled-back verification script covered create, replay, the claim, overdue skip, pause/resume/stop, reconcile and the lists, and left no data.
- R1/R2/R5 API: `DonorRecurringController` (church only, rate-limited create), with validators, service and repository. Donor actions: create, pause, resume, stop, my gifts, my failed gifts. Admin lists (server paged): recurring gifts and failed donations.
- R3/R4: the `DonorRecurringGiving` step in MattMoneyEXE, which runs after the refund flow. It is controlled by the `DonorRecurring` section, and **`Enabled` is false by default**. For each org it reconciles first, then claims and charges. Each instalment is charged through MM's `ACHPaymentService.SaveAchPaymentAsync` in its own scope, with the donor's user context.
- Frontend: donor Recurring Gifts list (pause, resume, stop) and Add Recurring Gift; a Failed Gifts tab in My Giving; admin Recurring Gifts and Failed Donations. The menu entries come from `MattMoneyMenuBuilder`.
- Tests: AdminService `DonorRecurringTests` (55), MattMoneyEXE `DonorRecurringGivingTests` (the whole project, 51, passes), and a menu theory in AcutisService.

**Decisions**
- Option A: each gift is an MM subscription header (`Billing.SubscriptionRecurringTransactions`) plus a Members row, with **no Dates rows**. MM's nightly `charge_nightlyRecurring` therefore never charges a gift. `Donor.RecurringGift` holds the donor fields: frequency, next due date, authorised-until, target, prayer intention, account, status, stop date and comment.
- Exactly once: every instalment is a `Donor.Donation` row with `ScheduleID`/`DueDate`, key `R{id}-{yyyymmdd}` and a unique filtered index on (ScheduleID, DueDate). The claim inserts the row as Processing and moves the next due date in the same transaction, before any charge. A crash or an unknown answer leaves the row Processing for R4.
- Reconcile: a stale Processing instalment is set Completed when an unused online `BillingChurchTransactions` row matches it (same user, amount, from 2 minutes before to 1 day after the claim). Otherwise it is set Failed. Nothing is ever charged again. (Replaced 2026-12-16 by the exact-reference reconcile, see the payment-safety fix below: payer + amount + time is no longer used.)
- Legacy behaviour copied: an instalment more than `MaxDaysOverdue` (3) days old is skipped, never charged late. A decline fails the instalment with no retry. The schedule continues when the account is gone, the target is closed or the amount is 5,000 or more. The schedule is stopped when the donor or the header is gone.
- Legacy procs changed in a backward-compatible way: `dbo.FetchSubsciptionlist` and `dbo.FetchSubsciptionById` hide the headers that have a `Donor.RecurringGift` row. This stops the member Subscription Schedule page from editing a gift, which would add Dates rows and lead to a double charge. Other orgs and other schedules are unchanged. `Donor.usp_Donation_GetList` was re-created to also return ScheduleID and DueDate.

**Fixes (2026-12-16, written with phase 4)**
- Script `database/2026-12-15_Donor_Recurring_Fixes.sql`, applied to dev `optioncmm` twice (9 batches, both runs clean), verified with a rolled-back script.
- Gifts are hidden from, and refused by, every MM subscription path other than the Donor one: `Billing.Subscription_GetOrganizationList` (admin View Subscriptions) and `Subscription_GetHistory` leave gift headers out; `SP_Subscription_updateRecurring` answers "not found" for a gift header, so it can never get Dates rows (a double charge); `DeleteSubscriptionDetail` does not delete one; `Event.charge_nightlyRecurring` skips gift headers as a last guard. Each body is the dev definition plus one `NOT EXISTS` on `Donor.RecurringGift`: orgs without gifts get exactly the same results.
- Risk Duplicate deferral: `usp_RecurringGift_ClaimDue` has an optional `@RiskWindowSeconds` (default 0 = old behaviour) plus `@SelectedCount`/`@DeferredCount` outputs. With a window, a gift whose (donor, account, amount) had an online donation in the window, or in one batch after the first such gift, is not claimed: it stays due, and the EXE runs a second pass after the window (option `DonorRecurring:RiskWindowSeconds`). New filtered index `IX_Donor_Donation_RiskKey`. The claim is still the only way to a charge. MattMoneyEXE tests: 59 passed.
- Resume needs a usable payment account (2026-12-16, after phase 8): `database/2026-12-16_Donor_Recurring_Resume.sql` (dev only, run twice, clean, verified rolled back) re-creates `usp_RecurringGift_ChangeStatus` so a resume to Active refuses a gift with no usable account of the same donor (a migrated gift with AccountID 0, or a removed account: 409 "Add a payment account to resume this gift."), and takes an optional `AccountId`, checked under the gift's lock with the create/claim rule and attached to the gift; another donor's account answers 400. The donor Recurring Gifts page asks for one of the donor's accounts on Resume when the gift has none or its account is gone.
- Reconcile on an exact key only (2026-12-16, payment-safety fix for phases 2 and 3): the old reconcile could mark a failed gift Completed with another same-amount payment of the donor. Now the Donor API and the EXE put the donation's reference `[DonorDonation:{id}]` on the payment request before the charge (`SaveAchPaymentRequest.LedgerReference`, never read from a request body); MM's payment path appends it to the ledger row's Note and puts it in front of the decline audit text (`ACH.TransactionFailed.Description`) when nothing was charged; no legacy procedure changed. `database/2026-12-16_Donor_Reconcile_Exact.sql` (dev only, run twice, both clean; verified rolled back: exact row -> Completed with that TransRefID, unrelated same-amount payment -> Needs Review and its webhook changes nothing, recorded decline -> Failed, deleted ledger row -> Needs Review, second run changes nothing, Needs Review gets no receipt, a late exact row completes it; no data left) adds status 10 Needs Review (never charged again, never receipted or mailed, outside every total) and re-creates `usp_Donation_ReconcileProcessing` (Completed only on one exact ledger row; Failed only on a recorded decline; else Needs Review, re-checked for 30 days), `usp_Donation_GetFailedList` and `usp_Report_FailedDonations` (list Needs Review, reason "Needs Review: ..."). `usp_Donation_ApplyPaymentStatus` already matched only the donation's own TransRefID (unchanged). The EXE logs a warning with the Needs Review donation IDs. Frontend: the "Needs Review" label in My Giving, admin Donations (also as a filter) and the Failed Donations lists. Donations created before this build carry no reference: a stale one becomes Needs Review. Open: no admin action to settle a Needs Review donation yet (check Payroc by hand).
- Needs Review page (2026-12-16, limits fix 3, settles the open item above): Administration > Needs Review (`/donations-needs-review`, `DonorNeedsReviewController`: `GetNeedsReviewList`, `MarkCompleted` with an optional TransRefID, `MarkFailed`, each with a required comment). Full access acts, Full or ReadOnly views; a second decision answers 409. Who, when and the comment go to `Donor.DonationReview`; Completed issues the receipt through the unchanged `usp_Receipt_Issue` (mailed only within the 7-day window). Script `database/2026-12-16_Donor_Limits_Fixes.sql` (dev, twice, clean; verified rolled back). No Payroc look-up button: MattMoney's payment gateway has no call that searches or fetches a transaction.

**Known limits**
- Weekly means every 7 days from the start date. A monthly or annual gift must start on day 1 to 28. A gift can only be paused, resumed or stopped, not edited. MM fees are added to each instalment.
- `TermId` is 0 for church payments. `SchoolYearID` is NULL on dev for org 10282.
- Reconcile cannot see a Payroc charge that MM never recorded.
- The form previews the start date in the browser's local time; the server checks it against Eastern time with one day of slack.
- Before go-live: enable the EXE step per environment and do one UAT run.
