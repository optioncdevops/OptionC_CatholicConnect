# Phase 3 - Donor Online Giving and Payments - summary

## Result

**State: Testing (2026-11-17).** Phase 3 is built and tested, and it closes when the owner waives the 100,000-row plan check (`TEST.md` DB-4), as for phases 0 to 2. Items are `Tested`; `Verified` stays with the owner.

## What exists (counts)

| Area | What was built |
|---|---|
| Database | 5 scripts in `Source/Database/Optionccom_ed/`: `019_Donor_Payment`, `020_Donor_Giving`, `021_Donor_GivingManage`, `022_Donor_SubscriptionPaid`, `023_Donor_Wishlist`. Renumbered from 018 after master added `018_dbo_PasswordEncryption_Passphrase`. Details below |
| Backend | 3 new controllers, 1 extended. Details below |
| Payment | `IPaymentGateway` (CanPay, StartPayment, ChargeStoredMethod, VerifyCallback) with `StubPaymentGateway`. Settings `PaymentGateway:*`; the callback secret is in user-secrets only |
| Tests | Donor API 542 -> 694, Donor Application 362 -> 455; `e2e-phase3.ps1` 37 cases |
| Frontend (`donor`) | Module `giving`: Make Donation `/donation` (new and edit), My Giving `/my-giving`, Failed Donations `/failed-donation`. Module `wishlist`: My Wishlist `/wishlist`. Subscription card Paid + Donate; My Commitments money-pledge Edit. A donor-only `renderSubRow` prop on `DataTable` |

**Database objects:**
- Lookup `Donor.PaymentStatus` and callback log `Donor.PaymentCallback`.
- Payment columns on `Donor.Donations`; schedule columns on `dbo.RecurringTransactions`; typed keys on `Donor.Prayers`.
- `Donor.fn_InstalmentDates`.
- `Donor.usp_Payment_Manage` (ActionIds 1 to 2), `Donor.usp_Giving_Manage` (1 to 8), `Donor.usp_Wishlist_Manage` (1 to 4).
- `usp_Subscription_Manage` ActionId 1 now returns the Paid amount.

**Backend:**
- New controllers: `Giving` (8 actions), `Payment` (Callback: anonymous, HMAC-signed) and `Wishlist` (Add, Remove, GetList, GetCount, Pay).
- `Subscription` (`GetList`) now returns `PaidAmount` and `CanDonate`.

## Commands and results

See `TEST.md`. The coordinator re-ran every check after each slice and after the master merge:
- build: 0 warnings, 0 errors; tests: all pass;
- e2e direct: 37 / 37, 77 / 77, 91 / 91;
- e2e through the gateway: phase 3 33 / 37 with 4 Not Run (they need the extra stub instances), 77 / 77, 91 / 91, 52 / 52;
- `npm run check`: OK;
- headless-Chrome pass: 8 / 8.

## Decisions (`PHASE.md` 1.1)

- **Owner:**
  - MattMoney is available and is integrated **last**, so recurring instalments stay Pending until then;
  - a donation never creates a membership.
- **Defaults:**
  - status codes 0 to 7 in a lookup (7 Pending), moving forward only;
  - status changes only from the gateway answer or a signed callback;
  - Stop On respected;
  - annual giving uses the Effective From month;
  - schedules edited in place;
  - amounts from 1.00 to 999,999.99;
  - Pay enabled from the event's organisation;
  - Paid amount through `fn_OrganizationDonation`;
  - a recurring schedule runs at most 5 years (not in the legacy).
- **Coordinator:**
  - a rejected payment answers 422;
  - Wishlist Pay checks every row before charging any; some rows not funded gives 201 with "Some Of Your Payments Were Not Successful.";
  - the e2e uses extra instances for Rejected and Not-Ready, with no test switch in production code.

## Legacy defects fixed or not reproduced

- the payment return trusted from the browser, and the anonymous status and settings endpoints (D-A.3, D-A.4);
- the URL role grant (`IsfromVMSorEMS`);
- every id taken from the browser;
- state changes through GET;
- the provider answer ignored;
- annual frequency broken, first instalment before Effective From, weekdays stored as an int;
- mixed prayer keys;
- no transaction on save;
- the schedule edit orphaning the schedule and comparing dates as strings;
- the money-pledge edit loading the wrong schedule;
- Stop ignoring Stop On;
- My Giving rows missing from both lists;
- Pay enabled by the token organisation;
- the wishlist string parsing, float amounts and sequential unchecked calls;
- the Failed Donations list always empty;
- inline SQL;
- the cross-database join;
- the `IsDMSAccess` write inside a read;
- the shared-event membership;
- message typos.

## Not done or deferred

- **MattMoney** (D-A.29, D-B.34), the last step of the Donor migration:
  - the hosted payment page, stored-method charge and donor account set-up;
  - recurring charging (a job), the real signed callbacks and organisation registration.
- 100,000-row plan check (DB-4).
- Owner browser acceptance (`Verified`).

## Open items

- `/failed-donation` is also the Admin menu path (219, the phase 6 report): an Admin opening it now gets a 403 alert, until phase 6.
- Wishlist Pay accepts any event the donor may donate to, not only listed ones (as the legacy, which sent whatever rows the page had).
- Make Donation shows no event images, because `Event/GetImage` is Admin only; the donor event screens come in phase 4.
- Until phase 4, Make Donation is reached from Subscription, My Commitments and My Giving.
- `021` and `022`: the second run was not recorded.
- Existing Donor code has a few private helpers and `inheritdoc` in tests, against the standards. This was found during the phase and is left for the phase 8 review.

## Next phase

Phase 4, Donor Events: donor-facing event list, explore and share, the event-card Donate and Interested buttons on top of this phase, and the invitation and giving trees.
