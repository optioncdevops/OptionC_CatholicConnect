# Donor -> MattMoney, phase 2: Events and one-time giving (plan, 2026-12-15)

Branch: MattMoney `feature/donor-to-mattmoney` (phase 1 uncommitted in the same tree). Decisions: `GAP-ANALYSIS.md` section 3 (extend MM's event; donors are role 5 users of a church org). Recurring giving is phase 3; "pay as group" waits for donor groups (phase 4); pledges, gifts in kind and wishlist are phase 5.

## Design rules

- **Extend, don't fork.** MM's event (`[Billing].[SaveOrUpdateEventDetails]`, `EventListController`, `EventEditorPage.tsx`) and billing categories stay the base. Donor-only columns go in side tables in the `Donor` schema keyed by the MM id, so MM's legacy tables and procedures keep working unchanged.
- **Money goes through MM's existing payment path** (saved `[ACH]` accounts, `SaveACHPayment` / `[Billing].[payment_insertPayment]` with the event or category, Payroc through the PaymentGateway). Donor adds only the donation record on top (prayer intention, pay-as, in-hand details). The amount always comes from the request validated on the server against the event/category rules; one idempotency key per donation so a retry never charges twice.
- **No real charges while building:** payment calls are covered by unit tests with mocks; database checks run inside rolled-back transactions.

## Slice A: events and categories

| # | Item |
|---|---|
| E1 | Event fields MM lacks: Location, start/end **time**, Status (1 Planning, 2 Active, 3 Completed, 4 Suspended), fund-raising flag + target (MM `BudgetLimit` is the target), global share, several images (PNG/JPEG, size and content checked), **in-kind item lines** (up to 50: name, quantity, purpose, date range; used by pledges in phase 5). Side tables `Donor.EventDetail`, `Donor.EventItem`, `Donor.EventImage`. Admin editor and list extended; list paged, searched and filtered in SQL. |
| E2 | Donor-facing events (role 5): own page "Events" (search, paging, status Active, upcoming), event details with images, items, goal and raised (raised shown only if the event allows it). Menu item for role 5 in church orgs. |
| G1 | Charitable categories: MM billing categories marked as donation categories (`Donor.CategorySetting`: IsDonationCategory, IsActive), managed by the donor admin; the donor sees only active donation categories. |

## Slice B: giving

| # | Item |
|---|---|
| G2 | One-time online donation (role 5) to an event or a donation category: amount, prayer intention (optional, length-limited), pay as individual or organization, chosen saved MM account; through MM's payment path; record `Donor.Donation` (ledger/transaction reference, type, event or category, prayer intention, pay-as, status). Idempotent. |
| G3 | In-hand donations by the donor admin: cash, cheque (number, bank, cheque date), gift (description, value); for an existing role 5 donor of the org. Cheques start Pending; admin approves (posts the payment to the ledger) or rejects with a reason. Approve/reject is race-safe (only one decision per cheque). |
| G4 | Lists: "My Giving" for the donor (online and in-hand, by event/category, server paging); admin donation list with filters (date range, event, category, type, status), server paging; cheque queue. |

## Status (2026-12-15)

**Separation (2026-12-16).** These changes supersede the text below.
- The `PayrocWebhookService` change and `usp_Donation_ApplyPaymentStatus` were removed (webhook files and tests are byte-identical to master).
- `EventListController` / `EventListService` and `children.tsx` are restored.
- The event image is synced into `dbo.Events` through MattMoney's `Billing.SaveOrUpdateEventDetails`, called unchanged by `Donor.usp_EventImage_SyncLegacy`.
- An in-hand void goes through `dbo.billing_deleteTransaction`.
- Completed donations follow MattMoney's payment status through the MattMoneyEXE Donor status sync. It reads `BillingChurchTransactions` and the ACH update table with SELECT only, because no MattMoney procedure returns a status by TransRefID.
- The reconcile settles a stale Processing donation only on its own TransRefID. Otherwise the donation goes to Needs Review (10) and is never charged again.
- No MattMoney code or procedure is changed.
- Void recording (2026-12-16, limits fix 5): an in-hand void records who and when in `Donor.Donation.VoidedBy` / `VoidedOn` through `usp_Donation_VoidInHandRecord`, which calls the unchanged `usp_Donation_VoidInHand` (still `dbo.billing_deleteTransaction`); the admin Donations list shows "Voided by ... on ..." (donors do not see it). The void has no reason field, so none is recorded. Earlier voids were backfilled from UpdatedBy / UpdatedOn. Script `database/2026-12-16_Donor_Limits_Fixes.sql`.

Slices A and B built on `feature/donor-to-mattmoney`, uncommitted. Scripts `database/2026-12-15_Donor_Events.sql` and `2026-12-15_Donor_Giving.sql` applied to dev twice (no data left). No legacy MM procedure changed; the only legacy C# change is a guarded, best-effort call in `PayrocWebhookService` that updates `Donor.Donation` for church callbacks. Backend 0 errors / 746 warnings; frontend lint 3471, build passes. Donor tests 221 (Admin) + Acutis menu tests pass; PaymentService 271 pass. No real payment was made.

Notes: MM caps a payment at $5,000 (per payment and per account per day), so that is the real donation ceiling; ended events refuse online donations (MM rule); a donation whose charge outcome is unknown stays Processing and is never charged again: a reconcile job is planned for phase 3 (with the recurring charging job); church staff with full Fee Management Actions access keep event editing.

## Checks per slice

Dated guarded scripts in `database/`, applied to dev twice; controller -> service -> repository -> procedure; FluentValidation; xUnit tests incl. access rules (other org, other donor, non-church); build 0 errors and no new warnings (baseline 746); frontend lint (baseline 3471 warnings) and build.
