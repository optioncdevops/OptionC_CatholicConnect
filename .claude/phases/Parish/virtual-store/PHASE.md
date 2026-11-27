# Virtual Store (Parish) - phases A, B and C

State: Testing (A and B built 2026-11-26; C built, e2e-tested and browser-checked 2026-11-26; E built, e2e-tested and browser-checked 2026-11-27) | Not a legacy migration: owner-requested feature. Design: `Doc/Backend/VirtualStoreV5.md` (plan), `VirtualStorePhaseB.md`, `VirtualStorePhaseC.md` (contracts). Folder name has no number because the store phases A to C are numbered by the e2e folders 15 to 18, which clash with the migration phases 15 (Communication content).

## Steps

| Step | Contents | Scripts | E2E |
|---|---|---|---|
| A | Inventory ledger, new navigation (`StoreInventoryController`, 17 actions, Inventory tab) | 578, 579 | `phase-15-virtual-store`, `phase-16-inventory` |
| B | Physical sales, returns and refunds, sales reports, receipt print (4 controllers, 21 actions; features 120 to 122) | 580 to 582 | `phase-17-store-sales` |
| C | Member shopping without online payment: cart, reserve-and-collect orders, pay at pickup, expiry job (3 controllers, 21 actions; features 123, 124) | 583 to 587 | `phase-18-store-orders` |
| E | Delivery: zones by ZIP prefix with a flat fee, Pickup or Delivery at placing with an address copy, ship with a manual carrier and tracking, deliver (cash or check at hand-over), fail, return to the parish (3 + 12 actions; right 125) | 588 to 593 | `phase-19-store-delivery` |

Phase C rules: `Available = Quantity - ReservedQuantity`; the stock is reserved when the order is placed and deducted when it is completed; statuses 1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled; idempotency keys on place and complete; ordering is off until the Admin turns it on (Order Settings, feature 118). The member sees a projection of the receipt (no cashier, no payment reference).

## Not started

- Phase D: online payment (needs an owner decision on the provider).
- Phase E: built (see the table); design and contract in `Doc/Backend/VirtualStorePhaseE.md`.

Next free script number: **594**.
