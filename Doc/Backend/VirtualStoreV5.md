# Virtual Store v5 (Parish Store Management and E-Commerce): analysis and plan

> **Since 2026-11-27 the Sales tab is the Receipts tab and New Sale is not offered** (owner decision: no counter selling; frontend only, the API and database still support it). Detail: `.claude/architecture/Parish/pages.md`, paragraph 'No counter selling'.

> **Since 2026-11-27 the screens are online-only.** Owner decision: the store has no physical orders and members pay online by card only. Frontend only (parish app, module virtual-store; the API and database are unchanged: at that time the server still accepted a pay-at-hand-over order; since script 600 it is online-only, PaymentMode 2 only). The cart offers only Pay Online Now, and ordering needs online payment available; the switches Allow Pay At Pickup and Allow Cash Or Check On Delivery are gone from the screens. Complete Order and Mark Delivered take no payment (the member has paid online; the office confirms with a note), the return refund offers only Card and Extend Hold is not offered (since script 600 the API refuses a payment at hand-over and a non-card refund with 400; Extend Hold can no longer succeed). This page keeps the design as written; where it describes reserve and pay at pickup or on delivery, read it as history. Detail: `.claude/architecture/Parish/pages.md`, paragraphs 'Online-only screens' and 'Complete Order takes no payment'.

> **Status (2026-11-26, updated 2026-11-27):** analysis and plan. Phases A (scripts 578 and 579), B (scripts 580 to 582), C (scripts 583 to 587) and E (scripts 588 to 593) are built and verified (see the end of this file); phase D (online payment) is built on the Fake gateway (e2e phase 20 49/49, main flows browser-checked 2026-11-27, `VirtualStorePhaseD.md` sections 16 to 18); the last gaps against this plan (packing slip, Export Payments, delivery report) were built on 2026-11-27 (see the end of this file); what remains is owner decisions and provider items only. It compares the owner's document "Parish Store Management & E-Commerce (v5)" with the Virtual Store that exists (`Doc/Backend/VirtualStore.md`, scripts 485, 486, 488) and with the repo's rules, and proposes the corrected scope and the order of work. The business decisions in section 6 are open; the document itself calls them "proposed requirements".

## 1. What v5 changes

> Since 2026-11-27 the order, sales and online payment settings are in the Store Settings tab (sub-tabs Store, Orders And Delivery, Sales, Online Payment), not in the Orders, Sales or Payments tabs. Text below that names those sub-tabs is the history of V5.

The Virtual Store was an information-only catalogue (no cart, order or payment). v5 turns it into a full parish store, still behind **one** sidebar link:

| Area | v5 adds |
|---|---|
| Inventory | A stock ledger: Stock In, Stock Out, Adjustments, Stock History, opening stock, reversals; reports Stock Balance, Stock Movement, Low Stock |
| Physical sales | New Sale (walk-in or member), discounts, tax, payment method, unique receipt number, reprint, sales history, returns and refunds |
| Member buying | Cart, checkout, reserve and collect, pickup or home delivery, My Orders, My Receipts, My Returns |
| Online payment | Hosted payment gateway, server-side confirmation, expiring holds, refunds |
| Office orders | Order queue, processing, packing slip, pickup, cancellations |
| Delivery | Zones and fees, packing, shipping with manual carrier and tracking, tracking statuses for the member |
| Reports | Sales (daily, item-wise, payment summary, returns), inventory, delivery |
| Settings | Purchase methods, payment provider, currency, tax, delivery zones and fees, reservation expiry, return policy, receipt numbering and footer, default low-stock threshold |
| Rights | Refunds and financial reports assigned separately; Admin only for settings |

## 2. Navigation (corrected)

One sidebar link. The tabs below replace the earlier tabs (Virtual Store dashboard, Items, Category, Master Stock Update; Store Settings reached from Quick Actions).

| Who | Tabs |
|---|---|
| Parish office | Dashboard, Items, Categories, Inventory, Sales, Orders, Delivery, Reports, Store Settings |
| Member | Shop, My Cart, My Orders, My Receipts, My Returns |

Sub-areas: Inventory (Stock Balance, Stock In, Stock Out, Adjustments, Stock History); Sales (New Sale, Sales History, Receipts, Returns); Orders (Online Orders, Reservations, Processing, Cancellations); Delivery (Pickup, Packing, Shipping, Tracking). Checkout and addresses open inside My Cart; tracking and cancellations inside My Orders. A tab or action is hidden when its feature is switched off or the user has no right.

## 3. What exists today against v5

| v5 requirement | Today | Change |
|---|---|---|
| One Virtual Store menu | Done (feature 117 under Administration) | none |
| Dashboard tab, Items, Categories | Done | Rename "Virtual Store" tab to Dashboard and "Category" to Categories; Quick Actions moves to the new tabs |
| Master Stock Update tab | Done (a quantity grid) | **Replaced** by the Inventory tab; each grid change becomes an adjustment record |
| Store Settings as a tab | Page `/store-settings`, opened from Quick Actions | Make it a tab (Admin) |
| Quantity Available "calculated from inventory" | `StoreItem.Quantity` is a column that staff set; `StoreItemLog` records the change | **Core change:** quantity becomes physical stock minus active reservations, computed from a movement ledger; staff can no longer overwrite it |
| Update Quantity (counted quantity and reason, difference recorded) | Set or add/subtract with a reason, one log row | Becomes an Adjustment movement (counted quantity, mandatory reason, difference stored) |
| Opening stock as a movement | A quantity typed on the item form | The first quantity creates an Opening Stock movement |
| Low stock threshold | Per item (Low Stock Level) | Keep per item, add a store default (Additional settings) |
| Price | Optional, Currency, Show Prices | **Changes:** Price becomes the selling price used by sales and checkout. Show Prices controls only what members see. Online ordering needs prices visible |
| Show Quantity To Members | Done | none |
| Member page: banner, Featured row, cards, search, filters, details | Done | Banner also shows the enabled purchase and delivery options; the purchase note is setting-driven (done in Phases C and E: In Person Only, Reserve And Collect, or Reserve, Collect Or Delivery, from the ordering and delivery settings); cards get quantity and Add To Cart when ordering is on |
| Announce, Print, Export, bulk actions, 5 photos, Featured, New | Done | none |
| Rights: Admin, Pastor, Staff, Associate/Assistant, Member | Two feature rows: 117 (Virtual Store), 118 (Store Settings) | **More feature rows** (section 5.3) |
| Members' own orders, receipts, returns | Not present | New |
| Sales, returns, orders, delivery, online payment, reports | Not present | New |

## 4. Gaps and contradictions in the v5 document

These need an owner answer or a stated assumption before building.

| # | Where | Issue | Proposed resolution |
|---|---|---|---|
| 1 | Page 1 against pages 5 and 7 | The earlier decision was "no purchase". v5 allows purchase, ordering and delivery | v5 supersedes. Every purchase mode is a setting, off by default |
| 2 | Items table | Price is "Required for sellable items" but the field is "No" | Price is required when the item is marked Sellable (new flag); optional for display-only items |
| 3 | Items and Show Prices | "Online purchasing requires visible selling prices", yet Show Prices can be No | When online ordering or reservation is on, Show Prices is forced on, and the settings page says so |
| 4 | Stock Out rule | "Cannot exceed available stock": available excludes reservations, but damage affects physical stock | Stock Out is limited by **physical** stock; a sale or reservation is limited by **available** stock |
| 5 | Orders and Delivery screens | Order statuses (New Order, Processing, Ready To Ship, Shipped, Delivered) differ from delivery statuses (To Pack, Packed, Shipped, Out For Delivery, Delivered, Delivery Failed) | One state machine per fulfilment type (section 5.4) |
| 6 | "Authorized staff" | Rights are per role (Admin, Pastor, Staff), not per person | Authorized means the role holds the feature right; per-person grants are out of scope unless the owner asks |
| 7 | Page 4 | "Turn on Features" | Read as Featured |
| 8 | Page 12 | The sample UI shows PayPal and Apple Pay; the text says one approved hosted gateway | One provider, behind an interface; no other method in the first release |
| 9 | Returns | "Refund according to parish policy" and "once through the original method" | The settings hold a return period and refund method; a gateway refund only for gateway payments |
| 10 | Receipts | "Unique sale number" and receipt numbering | A per-parish sequence table with an atomic increment, prefix and footer from settings |
| 11 | Delivery fees and tax | Zones, fees and tax rules are unconfirmed | Delivery zones (ZIP prefixes) and one flat fee per zone, one tax rate per store, until confirmed |
| 12 | US sample data | States, ZIP, "Philadelphia" in screens | Address fields follow the parish country; the service area is a list of postal codes |

## 5. How it fits this codebase

### 5.1 Facts checked in the code

- **Member link:** `Parish.Member.UserId` links a member to a sign-in. `UserContextData` holds only `UserId`, `ParishId` and `RoleId`, so "own orders" is enforced in SQL through that link (no member id from the client).
- **Payments:** Parish has no payment gateway. MattMoney and `IPaymentGateway` exist in the **Donor** service (database `optionccom_ed`). Parish must not call into Donor; it needs its own gateway interface and its own provider settings, or the owner decides on a shared gateway project.
- **Background jobs:** Parish has none. Donor (`RecurringChargeJob`) and Diocese (`LegacySyncWorker`) have hosted workers to copy. The expiry of unpaid holds needs one.
- **Time zones:** Parish has no time-zone code. `Doc/Backend/TimeZones.md` stores UTC and one zone per diocese, so parish-local store hours and daily reports use the diocese zone.
- **Money:** Platform rule: `decimal(18,2)` with an explicit currency. Already followed in Store Settings.
- **Imports, print, export, notifications, announcements:** exist in Parish and can be reused.

### 5.2 Data model (proposed, schema `Parish`)

Ledger and stock: `StoreStockMovement` (append-only: item, type Opening/In/Out/Adjustment/Sale/Return/Reversal, quantity, before, after, reason, source, reference, linked movement, user, time), `StoreReservation` (order line, quantity, status, expires on).
Sales: `StoreSale`, `StoreSaleLine` (price and tax saved at sale time), `StoreSalePayment`, `StoreReceiptSequence`, `StoreReturn`, `StoreReturnLine`.
Orders and delivery: `StoreCart`, `StoreCartLine`, `StoreOrder`, `StoreOrderLine`, `StoreOrderPayment` (gateway reference and an idempotency key, never card data), `StoreDelivery` (carrier, tracking number, status history), `StoreDeliveryZone`, `StoreAddress`.
Settings: extra columns or tables for purchase modes, tax rate, return policy, reservation expiry, receipt prefix and footer, default threshold.
`StoreItem.Quantity` becomes a computed or cached value from the ledger. Completed movements are never edited or deleted; a correction is a linked reversal.

### 5.3 Rights (one menu, several feature rows)

Rights are Read/Write, Read Only or Deny per feature. v5 needs separate rights, drawn as tabs and not as sidebar entries (the same pattern as feature 118):

| Feature row | Tab | Default |
|---|---|---|
| Virtual Store (117, exists) | Dashboard, Items, Categories | Admin, Pastor, Staff Read/Write; Associate, Assistant, Member Read Only |
| Store Inventory | Inventory | Admin, Pastor, Staff Read/Write |
| Store Sales | Sales (new sale, history, receipts) | Admin, Pastor, Staff Read/Write |
| Store Returns And Refunds | Returns, refunds | Admin, Pastor only |
| Store Orders | Orders | Admin, Pastor, Staff Read/Write |
| Store Delivery | Delivery | Admin, Pastor, Staff Read/Write |
| Store Reports | Reports (operational) | Admin, Pastor, Staff |
| Store Financial Reports | Sales and payment reports | Admin, Pastor only |
| Store Settings (118, exists) | Store Settings | Admin only |
| Store Shopping | Shop, My Cart, My Orders, My Receipts, My Returns | Member (writes limited to the caller's own rows, "Read Only enough" like Mass Requests) |

### 5.4 State machines

- **Order (pickup):** New, Confirmed, Packed, Ready For Pickup, Completed (the sale is created once), Cancelled.
- **Order (delivery):** New, Confirmed, Packed, Shipped, Out For Delivery, Delivered, Delivery Failed, Returned To Parish, Cancelled.
- **Reservation:** Active, Released (cancelled or expired), Fulfilled.
- **Stock effect:** a reservation lowers **available** only; stock is deducted (physical) at pickup or dispatch, never again at payment or completion. Example from the document: 100 physical and 5 reserved is 95 available; dispatch 5 gives 95 physical, 0 reserved, 95 available.

### 5.5 Risks that need design attention

1. **Overselling and double posting:** stock checks inside one transaction with row locks, an idempotency key on every sale, order and payment, and a unique constraint on gateway event ids.
2. **Card data:** never stored; hosted gateway only; the gateway result is confirmed on the server (signed callback), never from the browser.
3. **Refunds and receipts:** immutable sales and receipts, linked return records, one refund per return.
4. **Personal data:** delivery address and phone are personal data; members read only their own; no address in logs.
5. **Security review:** payments, refunds and member-scoped access need the security-review checklist and the `security-reviewer` before release.

## 6. Decisions needed from the owner

1. Payment provider (MattMoney, which today is Donor-only) and whether Parish may share its gateway project, or Parish gets its own.
2. Tax and exemption rules; one rate per store or several.
3. Refund policy, return period, who approves a refund (Admin and Pastor only is proposed).
4. Discount authorization: who may give a discount and up to what amount.
5. Delivery: parish delivery, carriers, zones, fees; only manual tracking in the first release (as the document says).
6. Payment methods for physical sales (Cash, Card, Check, Other) and whether pay at pickup or cash on delivery is allowed.
7. Accounting integration (none is proposed) and multiple store locations (one store per parish is proposed).
8. Whether "authorized Staff" means a role right (proposed) or a per-person grant.

## 7. Phases (proposed)

| Phase | Contents | Money involved |
|---|---|---|
| A. Inventory ledger and navigation | New tabs and rights rows; stock ledger with Stock In, Stock Out, Adjustments, History, opening stock, reversals; Update Quantity and the quantity grid become adjustments; Stock Balance, Movement and Low Stock reports; settings tab; default threshold; parish-local time | No |
| B. Physical sales | New Sale, receipts and numbering, payment record (no card data), discounts, tax, sales history, returns and refunds records, sales reports | Records only |
| C. Member shopping without online payment | Cart, reserve and collect, pay at pickup, orders queue, processing, pickup, cancellations, notifications, hold-expiry job, My Orders, My Receipts, My Returns | No gateway |
| D. Online payment | Hosted gateway, checkout, server-side confirmation, idempotent callbacks, gateway refunds | Yes |
| E. Delivery | Zones and fees, address, packing, shipping, tracking, failed delivery and return to parish | Fees |

Each phase is an independent release with its own scripts (new numbers; scripts 485 to 488 are never edited), tests, end-to-end script and notes. Phase A is the foundation for all the others, because stock, sales, reservations and returns all post to the ledger.

## 8. Acceptance checks from v5, mapped to a phase

| Check | Phase |
|---|---|
| Disabled purchase modes cannot be invoked by the API | C, D, E |
| Cross-parish access denied | all |
| Hidden quantity and private notes never exposed | already tested; keep |
| Duplicate gateway events do not duplicate sales | D |
| Expired holds release stock | C |
| Pickup and shipping complete correctly | C, E |
| No negative balances, no duplicate stock posting | A, B, C |

## Phase A built (2026-11-26)
The inventory ledger and the new navigation are built and verified: scripts 578 and 579, `StoreInventoryController` (17 actions; 18 since 2026-12-03 with `SaveBulkStockIn`, script 690), the Inventory tab, tests and e2e phases 15 and 16. See `.claude/architecture/Parish/endpoints.md`.

## Phase B built (2026-11-26)
Physical sales, returns and refunds and the sales reports are built and verified: scripts 580 (tables, triggers, features 120 to 122), 581 (`usp_StoreStock_Post` types 6 Sale and 7 Return) and 582 (`usp_StoreSale_Manage`, ActionIds 1 to 15); four controllers with 21 actions (`StoreSale`, `StoreSaleSetting`, `StoreReturn`, `StoreSalesReport`); the tabs Sales, Returns and Reports and the receipt print page; e2e phase 17. Contract: `Doc/Backend/VirtualStorePhaseB.md`. See `.claude/architecture/Parish/endpoints.md`.

## Phase C built (2026-11-26)
Member shopping without online payment is built and verified: scripts 583 (tables `StoreCartLine`, `StoreOrder`, `StoreOrderLine`, `StoreReservation`, `StoreOrderStatusHistory`, `StoreOrderSetting`, features 123 Store Orders and 124 Store Shopping), 584 (available quantity: `StoreItem.ReservedQuantity` and the computed `AvailableQuantity`, used by the New Sale, the member catalogue and the stock balance) and 585 (`usp_StoreShop_Manage`, ActionIds 1 to 11, `usp_StoreOrder_Manage`, ActionIds 1 to 10, the helper `usp_StoreOrder_Release`, the table type `StoreOrderIdType`); three controllers with 21 actions (`StoreShop` 11, `StoreOrder` 8, `StoreOrderSetting` 2); the hosted `StoreReservationExpiryWorker` (settings section `StoreOrderExpiry`); the member tabs Shop, My Cart, My Orders, My Receipts and My Returns and the office tab Orders (Order Queue; the order settings are in Store Settings since 2026-11-27); xUnit tests, `db-test-583-orders.sql` (131 of 131) and `db-plan-583-orders.sql`. Scripts 586 (the function `Parish.fn_StoreLooksLikeCardNumber`: a payment reference with 12 or more digits is refused with -30; my receipt is a member projection; placing locks the member row and is a replay on a double submit) and 587 (`@ReceiptNumber`: my receipt by id or receipt number) followed; check `db-test-586-security.sql` (21 cases) and the xUnit `StoreCommerceAccessTests` (173 cases). The e2e phase 18 (`Source/Tests/E2E/Parish/phase-18-store-orders/e2e-phase18-store-orders.ps1`) was run against the development database: 38 of 38 pass (phases 15, 16, 17: 28, 27, 44 of 44); the screens were not checked in a browser. Open items (owner decisions, not done): the order history and cancel notes shown to the member include free text typed by the office (settled by script 593: the member sees fixed texts and no office cancel reason; see Phase E); Read Only on Store Orders (123) can open an order (member phone and e-mail) and export orders; a possible deadlock between the expiry job's release and an in-flight Complete Order (no inconsistency, the job retries in 5 minutes); the parameter grouping of `Params.StoreOrder` and the one-procedure-per-feature grouping of `usp_StoreOrder_Manage` and `usp_StoreShop_Manage` are accepted deviations pending the owner. Contract and the deviations recorded as built: `Doc/Backend/VirtualStorePhaseC.md`. Next free script number: 594 (see Phase E built below). See `.claude/architecture/Parish/endpoints.md`.

## Phase E built (2026-11-26 and 27)
Delivery is built and verified: scripts 588 (tables `StoreDeliverySetting`, `StoreDeliveryZone`, `StoreDelivery`, `StoreDeliveryHistory`, order statuses 7 to 11, `StoreOrder.DeliveryFee` and `ZoneId`, `StoreSaleLine.ItemId` NULL-able, feature 125 Store Delivery), 589 (ledger types 8 Delivery Dispatch and 9 Delivery Return), 590 (`usp_StoreDelivery_Manage`, ActionIds 1 to 12), 591 (`fn_StoreDeliveryZoneForZip`, `usp_StoreShop_Manage` ActionIds 12 and 13), 592 (`usp_StoreOrder_Manage` delivery columns and settings) and 593 (review fixes: replay rules, zone race, member-visible texts); `StoreDeliveryController` (12 actions) and `GetDeliveryFee` and `GetMyDeliveryZones` on `StoreShop` (Parish +14); the office tab Delivery (Delivery Queue, Delivery Zones), the delivery section of My Cart and the delivery block of My Orders; xUnit tests, `db-test-588-delivery.sql` (147 cases), `db-plan-588-delivery.sql` and the e2e phase 19 (40 of 40; phases 15 to 18 still pass). Zones are saved on right 125, the delivery setting on 118 with the order setting. Open items (owner decisions, not done): a Packed delivery order still expires like a pickup order; Return To Parish with a non-damaged item over 99,999 stock is stuck; the zone answers carry no currency; the delivery detail shows no cancel reason. Contract and as built: `Doc/Backend/VirtualStorePhaseE.md`. Next free script number: 594. See `.claude/architecture/Parish/endpoints.md`.

## Last gaps built (2026-11-27)
The v5 items "packing slip" (Office orders) and "Reports: delivery" are now covered:

- **Packing slip** (frontend only, parish app, module `virtual-store`): print page `StorePackingSlipPrintPage` at `/store-packing-slip-print`; it reads the office `GetOrder` (and `GetDelivery` for a delivery order; the address only when the user may read it), shows no prices and no payment data, and lists the items with an empty tick box. Button 'Print Packing Slip' in the order dialog of an open order.
- **Export Payments:** `StorePaymentOffice/ExportPayments` (GET, right 126 Read, the query of `GetPayments`, Excel up to `ReportLimits.ExportRowsMax` rows, 422 above); button 'Export To Excel' on the Payments queue.
- **Delivery report:** script `599_Parish_StoreDelivery_Report.sql` (`Parish.usp_StoreDelivery_Report`: totals, by zone, by carrier; delivery orders placed in a UTC day range, default the last 30 days up to the UTC today, at most 366 days), `StoreDelivery/GetDeliveryReport` (GET, right 125 Read), sub-tab 'Delivery Report' of the Delivery tab. The plan check at 100,000 orders was not run. The e2e found that a parish-local default for the last day missed the orders placed today (a parish west of UTC): the default is the UTC today, the same day rule as the order queue filters.
- Parish gained 2 endpoints (StorePaymentOffice 10, StoreDelivery 13); next free script number 600. Checks: xUnit passes (Application 2,745, API 5,830), e2e phase 19 41/41 (43/43 after the online-only test rework) and phase 20 49/49. **Not browser-checked:** the packing slip page, the Export To Excel button, the Delivery Report tab.

Left of the v5 plan, by decision (provider-dependent or optional): `CancelPaymentAttempt`, the status-inquiry poll of stale attempts, `RegisterPaymentAccount` and the provider settings push (the MattMoney contract is unconfirmed); saved cards and gift cards are out of scope. The owner decisions of section 6 that stay open are recorded in `.claude/phases/Parish/virtual-store/SUMMARY.md`.

Price fix (2026-11-27, parish app only): the item form, the Items grid and Recently Updated Items always show the price; Show Prices controls only what members see. Open: not browser-checked; the New Sale picker shows a plain 'No results' for an item without a price (a hint could be added); the Inventory grids have no price column (optional); the placeholder rows of Recently Updated Items come from the shared `ImagePreview` (change in all F-15 apps).

## Validation review fixes (2026-11-27, script 600)

The server is online-only: PlaceOrder PaymentMode 2 only, return refund Card only, SavePaymentSettings refuses AllowPayAtPickup true, `600_Parish_StorePayment_OnlineOnly.sql` (applied twice) sets the default 0. Order status filters accept 1 to 12; Complete Order notes max 250; Free Above above 0; bulk key max 53. The e2e phases 17 to 20 and db-test-594 / db-plan-594 were reworked and pass (2026-11-27); the payment forms accept Card refunds only; open findings (a) to (g) of the rework are in `.claude/phases/Parish/virtual-store/SUMMARY.md`; smaller review findings. Detail: `.claude/architecture/Parish/database.md`, `endpoints.md`. Next free script number: 601.

## Staff pages rework (2026-12-03)

`SaveBulkStockIn` (POST, feature 119; 1 to 200 different items, quantity 1 to 99,999; one transaction, all or none; 201 "{n} Items Stocked In Successfully."; procedure `Parish.usp_StoreInventory_StockInBulk`, script 690 not yet applied). In the Parish app the Inventory tab has Stock In (a grid of all non-archived items), Stock Adjustment (a grid with a reason per changed row) and no Stock Out; the backend `SaveStockOut` stays for sales and orders. New staff Item Details page `/store-item-details`. Not done: Receipts KPI cards and New Sale button, the Orders five-step workflow, reorder of saved photos. Notes: `.claude/architecture/Parish/frontend.md`.
