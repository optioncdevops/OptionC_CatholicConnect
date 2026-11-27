# Virtual Store (Parish) - phases A to E

State: Testing (A and B built 2026-11-26; C built, e2e-tested and browser-checked 2026-11-26; E built, e2e-tested and browser-checked 2026-11-27; D built 2026-11-27, e2e run 48 of 48, browser checked 2026-11-27 for the member and office payment flows; not checked: Payment Report tab, the return and Mark Refund Done refund dialogs, Request Refund dialog, phone layout, dark theme, owner click-through; the four small fixes of that check were not re-checked in the browser) | Not a legacy migration: owner-requested feature. Design: `Doc/Backend/VirtualStoreV5.md` (plan), `VirtualStorePhaseB.md`, `VirtualStorePhaseC.md`, `VirtualStorePhaseE.md`, `VirtualStorePhaseD.md` (contracts). Folder name has no number because the store phases A to C are numbered by the e2e folders 15 to 18, which clash with the migration phases 15 (Communication content).

## Steps

| Step | Contents | Scripts | E2E |
|---|---|---|---|
| A | Inventory ledger, new navigation (`StoreInventoryController`, 17 actions, Inventory tab) | 578, 579 | `phase-15-virtual-store`, `phase-16-inventory` |
| B | Physical sales, returns and refunds, sales reports, receipt print (4 controllers, 21 actions; features 120 to 122) | 580 to 582 | `phase-17-store-sales` |
| C | Member shopping without online payment: cart, reserve-and-collect orders, pay at pickup, expiry job (3 controllers, 21 actions; features 123, 124) | 583 to 587 | `phase-18-store-orders` |
| E | Delivery: zones by ZIP prefix with a flat fee, Pickup or Delivery at placing with an address copy, ship with a manual carrier and tracking, deliver (cash or check at hand-over), fail, return to the parish (3 + 12 actions, +1 `GetDeliveryReport` later; right 125) | 588 to 593, 599 | `phase-19-store-delivery` |
| D | Online card payment for member orders: provider MattMoney through the new shared project `CatholicConnect.Payments` (default gateway Fake), status 12 Awaiting Payment, signed idempotent callback, hosted-page return, refunds by Admin and Pastor (13 actions: StorePaymentOffice 9 (10 with ExportPayments later), StorePaymentCallback 1, StoreShop +3; right 126; codes -47 to -53) | 594 to 598 | `phase-20-store-payment` (run 2026-11-27: 48 of 48; browser checked 2026-11-27, main flows only, see `TEST.md`) |

Phase C rules: `Available = Quantity - ReservedQuantity`; the stock is reserved when the order is placed and deducted when it is completed; statuses 1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled; idempotency keys on place and complete; ordering is off until the Admin turns it on (Order Settings, feature 118). The member sees a projection of the receipt (no cashier, no payment reference).

## Built after C, and open

- Phase D: built (see the table); design, database, backend and frontend as built in `Doc/Backend/VirtualStorePhaseD.md` sections 16 to 18. Provider decided by the owner: MattMoney; the Live environment must still set `StorePayment__Provider=MattMoney` and its secrets, and MattMoney assumptions (refund call, status inquiry, sandbox, callback URL) are unconfirmed. Open after the clean-up of 2026-11-27: the 4 Core tests (owner decision), the browser re-check of four UX fixes, the dry run of the changed go-live script `003` (it now sets `StoreLedgerPurge`), `db-plan-594` not re-run (`SUMMARY.md`).
- Phase E: built (see the table); design and contract in `Doc/Backend/VirtualStorePhaseE.md`.

- V5 gaps (2026-11-27): packing slip (frontend), `StorePaymentOffice/ExportPayments`, delivery report (script 599, `StoreDelivery/GetDeliveryReport`) are built, e2e 41/41 (phase 19) and 49/49 (phase 20), not browser-checked. Left by decision (provider or optional): `CancelPaymentAttempt`, the status-inquiry poll of stale attempts, `RegisterPaymentAccount` and the provider settings push (MattMoney contract unconfirmed); saved cards and gift cards are out of scope.

Next free script number: **600**.
