# Virtual Store Phase C: member shopping without online payment (design and contract)

> **Since 2026-11-27 the screens are online-only.** Owner decision: the store has no physical orders and members pay online by card only. Frontend only (parish app, module virtual-store; the API and database are unchanged: at that time the server still accepted a pay-at-hand-over order; since script 600 it is online-only, PaymentMode 2 only). The cart offers only Pay Online Now, and ordering needs online payment available; the switches Allow Pay At Pickup and Allow Cash Or Check On Delivery are gone from the screens. Complete Order and Mark Delivered take no payment (the member has paid online; the office confirms with a note), the return refund offers only Card and Extend Hold is not offered (since script 600 the API refuses a payment at hand-over and a non-card refund with 400; Extend Hold can no longer succeed). This page keeps the design as written; where it describes reserve and pay at pickup or on delivery, read it as history. Detail: `.claude/architecture/Parish/pages.md`, paragraphs 'Online-only screens' and 'Complete Order takes no payment'.

> **Status (2026-11-26):** built and verified (scripts 583 to 587, backend, tests and the `parish` frontend, which is built; the e2e phase 18 was run against the development database, 38 of 38 pass (40 of 40 after the online-only test rework, 2026-11-27); the member and office screens were checked in a browser, and the purchase note follows the Ordering Enabled setting everywhere (`storePurchaseNote`)). **Update 2026-12-16 (script 927):** there is no Ordering Enabled switch any more; ordering is on exactly when Online Payment is on (the column mirrors it). The design text below is kept as written; section 5 lists the deviations recorded when the scripts were written. Parent plan: `Doc/Backend/VirtualStoreV5.md` section 7, phase C. Decisions taken as the proposed defaults (the user said to start the next phase without further answers): **reserve and collect, pay at pickup, pickup only** (delivery is Phase E, online payment Phase D), one tax rate per store (the Phase B setting), **no discount for a member order** (staff can still discount in the New Sale). Every member purchase mode is a **setting, off by default**; while it is off, every member write action is refused by the API (acceptance check of v5).

## 1. Scope

> Since 2026-11-27 the order, sales and online payment settings are in the Store Settings tab (sub-tabs Store, Orders And Delivery, Sales, Online Payment), not in the Orders, Sales or Payments tabs. Text below that names those sub-tabs is the history of phase C.

A signed-in member browses the catalogue, keeps a cart, and places an order that **reserves** the stock for a limited time. The parish office confirms, packs and marks it ready for pickup; the member collects it and pays at the office; the office completes the order, which creates the receipt (a Phase B sale, posted once) and deducts the stock. A member can cancel an order that is not yet packed; an unpaid order that is not collected expires and releases the stock (a background job). Members see My Orders, My Receipts and My Returns (read only). Notifications to the member when the order is confirmed, ready, cancelled or expired.

Not in Phase C: online payment, delivery, discounts on orders, partial pickup, order edits after placing (cancel and place again), several stores.

## 2. Stock rule (the core change)

`Available = Quantity - ReservedQuantity`, never below 0. `Parish.StoreItem` gets `ReservedQuantity int NOT NULL DEFAULT 0` (cached sum of the active reservations of the item, changed only inside the order procedures under the item row lock, with `CK_StoreItem_Reserved` `>= 0`). A reservation lowers **available** only; stock is deducted (physical, ledger type 6 Sale) at completion, never at placing. A Stock Out or adjustment is limited by **physical** stock (Phase A, unchanged); if it leaves the physical stock below the reserved quantity, the affected order cannot be completed (refused with -34 at completion) and the office cancels or adjusts it.
Existing code that must now use Available (a new script that replaces the procedures, never an edit of an applied one): **the New Sale** (`Parish.usp_StoreSale_Manage` action 1 stock check and action 5 item search, answer the available quantity), **the member catalogue** (`usp_StoreCatalog_*`: the availability status and the quantity shown to members), and the stock balance **shows Reserved and Available** columns (`usp_StoreInventory_Manage` action 6, plus the Result and the Stock Balance table/print/export columns Reserved and Available). The low stock rule stays on the physical quantity.

## 3. Rights and settings

| Id | Title | Route | Default rights |
|---|---|---|---|
| 123 | Store Orders | `/virtual-store/orders` | Admin (1), Pastor (6), Staff (7) Read/Write |
| 124 | Store Shopping | `/virtual-store/shop` | Admin (1), Pastor (6), Staff (7), Associate Pastor (11), Assistant Pastor (12), Member (10) Read/Write |

Children of 117, tab rights not drawn in the sidebar (like 118 to 122). Find out how Mass Requests lets a member with a limited right write only the caller's own rows, and follow that. The script stops with a `THROW` if an id is used by another row. Order settings are read and saved on 118 (Read, Read/Write; Admin).
The member is `Parish.Member` whose `UserId` is the signed-in user (the member is never sent by the client). A user with no member row of the parish gets -32.

`Parish.StoreOrderSetting`: `ParishId` PK/FK, `OrderingEnabled bit` default 0, `ReservationHours int` default 48 (1 to 720; the time an order is held), `MaxOpenOrdersPerMember int` default 5 (1 to 50), `MaxLinesPerOrder int` default 30 (1 to 100), `PickupInstructions nvarchar(500) NULL`, `UpdatedBy`, `UpdatedAt`. No row = the defaults (ordering off).

## 4. Tables (schema `Parish`; script 583)

- `StoreCartLine`: `Id bigint`, `ParishId`, `MemberId`, `ItemId`, `Quantity int` (1 to 99999), `CreatedAt`, `UpdatedAt`; unique (`MemberId`, `ItemId`). The cart reserves nothing; it is only the member's list. Lines of items that are no longer orderable are shown flagged and dropped at placing.
- `StoreOrder`: `Id bigint`, `ParishId`, `OrderNumber nvarchar(30)` (sequence type 3 of `StoreNumberSequence`, `O-000001`, unique per parish), `MemberId` NOT NULL, `Status tinyint` (1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled), `FulfilmentType tinyint` (1 Pickup; 2 Delivery is Phase E), `Subtotal`, `TaxRate`, `TaxAmount`, `Total` (`decimal(18,2)`, prices and tax saved at placing), `Currency`, `Notes nvarchar(500) NULL` (member's note), `ExpiresAt datetime2(3)` (UTC; placing time + `ReservationHours`), `CancelReason nvarchar(250) NULL`, `CancelSource tinyint NULL` (1 Member, 2 Office, 3 Expired), `SaleId bigint NULL` (set when completed), `IdempotencyKey nvarchar(64) NULL` (unique per parish, filtered), `CreatedAt`, `UpdatedAt`, `UpdatedBy int NULL`. Indexes: (`ParishId`, `Status`, `Id DESC`), (`MemberId`, `Id DESC`), (`Status`, `ExpiresAt`) for the job, unique number and key.
- `StoreOrderLine`: `Id`, `OrderId`, `ParishId`, `ItemId`, `ItemName`, `ItemCode` (snapshot), `Quantity`, `UnitPrice`, `LineSubtotal`, `TaxAmount`, `LineTotal`.
- `StoreReservation`: `Id`, `ParishId`, `OrderId`, `OrderLineId`, `ItemId`, `Quantity`, `Status tinyint` (1 Active, 2 Released, 3 Fulfilled), `ExpiresAt`, `ReleasedReason` (1 Cancelled, 2 Expired), `CreatedAt`, `ClosedAt`. Index (`Status`, `ExpiresAt`), (`ItemId`, `Status`).
- `StoreOrderStatusHistory`: `Id`, `OrderId`, `ParishId`, `FromStatus tinyint NULL`, `ToStatus`, `Note nvarchar(250) NULL`, `ChangedBy int NULL`, `ChangedAt`. Append-only.
- `StoreNumberSequence`: `SequenceType` 3 (Order) is used, the table check constraint is widened if it has one.
- `StoreSale.OrderId bigint NULL` (an order's sale points back; filtered index) so My Receipts can link the order; the money columns still never change. If Phase B's immutability checks forbid this column being set later, set it in the insert (the completion creates the sale and the order link in one transaction).
- Cart, order, reservation and history rows of the parish are removed by the test clean-up and by the go-live clearing registry (`Source/Database/1.GoLiveScript/`): add the tables there if the registry lists the other store tables.

## 5. Procedures

### `Parish.usp_StoreShop_Manage` (member; every action takes `@ParishId` and `@UserId`; the member is resolved from `@UserId`; every action first checks `OrderingEnabled`, except the read actions of receipts and returns; script 585)

`@ActionId` in ascending order, no gaps:

| Id | Action | Result sets |
|---|---|---|
| 1 | Shop options of the caller: ordering enabled, member found, reservation hours, pickup instructions, max open orders, max lines, tax rate, currency, store name, number of cart lines | one row |
| 2 | Get the cart: lines with item name, code, category, price, available quantity, `IsOrderable`, `Problem` text code (0 ok, 1 not orderable, 2 not enough available), line total, then the totals (subtotal, tax, total) | lines, totals |
| 3 | Save one cart line (`@ItemId`, `@Quantity`; 0 removes it; adds or sets) | one row `Result, LineCount` |
| 4 | Clear the cart | one row `Result` |
| 5 | Place the order from the cart (`@Notes`, `@IdempotencyKey`): one transaction: locks the items in `ItemId` order, checks each is published, in an In Use category, priced, store enabled, and quantity <= available; checks the open orders limit and the line limit; takes the order number; saves the order with prices and tax; creates lines, reservations, raises `ReservedQuantity`; writes history (New); clears the cart; an order from a repeated key answers the first | one row `Result, OrderId, OrderNumber, Total, ExpiresAt, Replayed, FailedItemId` |
| 6 | My orders, one page (filter status, search order number; sort date default newest first) | page, count |
| 7 | My order: header, lines, status history (`@OrderId`, only the caller's) | header, lines, history |
| 8 | Cancel my order (`@OrderId`, `@Reason` optional): only New or Confirmed; releases the reservations | one row `Result` |
| 9 | My receipts, one page (sales of the caller as member: receipt number, date, total, status, order number) | page, count |
| 10 | My receipt (the Phase B sale detail of one of the caller's sales: same four result sets as `usp_StoreSale_Manage` action 2, only when the sale's `MemberId` is the caller's) | 4 sets |
| 11 | My returns, one page (returns of the caller's sales) | page, count |

### `Parish.usp_StoreOrder_Manage` (office; `@ParishId`, `@UserId`; script 585)

| Id | Action | Result sets |
|---|---|---|
| 1 | Orders list, one page (filters status, date range, member, `Expiring` within N hours; search order number, member name prefix; sort date, number, total, expires) | page, count |
| 2 | Get one order (header with member name, phone, e-mail; lines; status history; reservations; sale and receipt number when completed) | header, lines, history |
| 3 | Cards: count of orders New, Confirmed, Packed, Ready For Pickup, Completed, Cancelled, expiring in 24 h | one row |
| 4 | Change the status (`@OrderId`, `@ToStatus` 2, 3 or 4, `@Note`): forward only, one step or more up to Ready For Pickup, never from Completed or Cancelled | one row `Result` |
| 5 | Complete the order (`@OrderId`, `@Payments` TVP, `@IdempotencyKey`, `@Note`): from Confirmed, Packed or Ready For Pickup; payments must cover the total (Phase B rules, Cash change); one transaction creates the Phase B sale with the **order's saved prices and tax** (receipt number from the receipt sequence, lines, payments, ledger Sale movements type 6, `StoreSale.OrderId`), marks the reservations Fulfilled, lowers `ReservedQuantity`, sets the order Completed with `SaleId`; a short physical stock is -34 (the order stays as it is) | one row `Result, OrderId, SaleId, ReceiptNumber, Total, ChangeDue, Replayed, FailedItemId` |
| 6 | Cancel an order (`@OrderId`, `@Reason` required): any status before Completed; releases reservations | one row `Result` |
| 7 | Extend the hold (`@OrderId`, `@Hours` 1 to 720 added to `ExpiresAt`, only an open order) | one row `Result, ExpiresAt` |
| 8 | Get the order settings (defaults when no row) | one row |
| 9 | Save the order settings | one row `Result` |
| 10 | Expire the orders (the job; `@ParishId` is NULL = all parishes): every open order (status 1 to 4) with `ExpiresAt` <= now: cancel with source Expired, release the reservations, write history; processes at most `@Batch` (default 200) orders per call with `READPAST, UPDLOCK` so two instances never do the same order | one row `Expired` (count) and the list of `OrderId, ParishId, MemberId, OrderNumber` that were expired (for the notifications) |

### Result codes of the order writes
1 done, 0 not found (order, member item), -11 out of range, -13 reason required, -22 payment does not cover the total, -31 ordering is not enabled, -32 no member profile for the signed-in user, -33 the cart is empty or has too many lines, -34 not enough available stock (placing) or physical stock (completing), `FailedItemId`, -35 an item cannot be ordered (not published, no price, archived, category not in use), `FailedItemId`, -36 the order cannot move to that status (or is already completed or cancelled), -37 too many open orders, -38 the order is already expired or cancelled, -29 key reused with other values. The Phase B codes keep their meaning for the payments of the completion.

### Deviations recorded when the scripts were written (583 to 585, applied)
1. **Reads are never refused.** Only the writes of the shop procedure that start a purchase (3 save a cart line, 4 clear the cart, 5 place the order) answer -31 while ordering is off; the reads (1 options, 2 cart, 6 my orders, 7 my order, 9 my receipts, 10 my receipt, 11 my returns) always answer the caller's own rows (empty without a member profile), and **8 cancel my order is allowed while ordering is off** (it only frees stock).
2. **Placing refuses, it does not drop.** A cart line whose item is no longer orderable (not published, no price, archived, category not in use) makes the placing answer -35 with `FailedItemId` instead of silently dropping the line (the member removes it); the cart read flags it (`Problem` 1).
3. **Replay of a placing** is the same key from the same member with the same note (the cart was emptied by the first placing); anything else with that key is -29.
4. **Office 2 (get one order)** answers **four** result sets: header, lines, history, reservations. Office 4, 5, 6 and 7 also answer `MemberUserId` (the sign-in of the member) so the service can notify the member. Office 10 (expire) answers two result sets (the count, then the list of the orders just expired).
5. **Status answers:** a Cancelled order answers -38 on every office write (-36 for a Completed one); a New order cannot be completed (-36); an open order whose hold has passed answers -38 until the job has run; an extension records a history row from the status to the same status ("Hold Extended By N Hours").
6. **Search of the office list:** a text that starts with `O-` searches the order number, anything else the first or last name of the member (prefix), so each search is a seek (an OR across both was a scan).
7. **Objects added:** the persisted computed column `StoreItem.AvailableQuantity`, the narrow index `IX_StoreOrder_Status` (the cards), the table type `Parish.StoreOrderIdType` and the helper `Parish.usp_StoreOrder_Release` (cancels orders and frees reservations; used by the member cancellation, the office cancellation and the job).
8. Verification: `db-test-583-orders.sql` 131 of 131 cases, `db-plan-583-orders.sql` (100,000 orders, 50,000 receipts, 5,000 returns, rolled back): every page answers in 15 to 126 ms except the list sorted by total (about 220 ms, a sort of the whole parish) and the job at batch 1000 (about 440 ms; the worker's batch of 200 takes about 110 ms).

## 6. Background job (expiry)

`StoreReservationExpiryWorker` (a hosted `BackgroundService` of the Parish API, the way `RecurringChargeJob` (Donor) and `LegacySyncWorker` (Diocese) are done): settings class `StoreOrderExpirySetting` (section `StoreOrderExpiry`: `Enabled` default true, `IntervalMinutes` default 5, `BatchSize` default 200) in every `appsettings.{Development,Pilot,Staging,Live}.json` of the Parish API, bound through `IOptions`; each tick opens a scope and calls `IStoreOrderService.ExpireOrdersAsync()` which runs `usp_StoreOrder_Manage` action 10 and posts the member notifications; failures are logged through `AppLogger` and never stop the loop; it stops with the host's token. The expiry logic is in the service (testable), the worker only loops.

## 7. Notifications

Reuse the Parish notification or announcement mechanism that already delivers a message to one member (find it first; Mass Requests or announcements may already notify a member). When an order is Confirmed, Ready For Pickup, Cancelled by the office or Expired the member gets a short message with the order number. If the existing mechanism cannot address one member without large new code, record the event in `StoreOrderStatusHistory` only and report that notifications are not built, with the reason, instead of building a new notification system.

## 8. API (Parish service)

| Controller | Right | Actions |
|---|---|---|
| `StoreShopController` | 124 | GetShopOptions, GetCart, GetMyOrders, GetMyOrder, GetMyReceipts, GetMyReceipt, GetMyReturns (Read); SaveCartLine, ClearCart, PlaceOrder, CancelMyOrder (Read/Write) |
| `StoreOrderController` | 123 | GetOrders, GetOrder, GetOrderSummary, ExportOrders (Read); ChangeOrderStatus, CompleteOrder, CancelOrder, ExtendOrder (Read/Write) |
| `StoreOrderSettingController` | 118 | GetOrderSettings (Read), SaveOrderSettings (Read/Write) |

`PlaceOrder` and `CompleteOrder` require an `IdempotencyKey` (letters, digits, `-`, `_`, at most 64). The member and the parish are the token's. A write of a disabled mode answers 422 with the -31 message. Existing controllers change as section 2 says (New Sale and catalogue use Available; the stock balance shows Reserved and Available). The catalogue item answers `quantity` (documented as the available quantity) and the Shop page needs `orderingEnabled` (from `GetShopOptions`).

## 9. Frontend (`Source/Frontend/parish/src/modules/virtual-store`)

Member tabs (right 124): **Shop** (the existing catalogue with an Add To Cart button on a card and on the item details when ordering is on, the available quantity), **My Cart** (lines with quantity edit and remove, problems flagged, the totals, a note, Place Order, the pickup instructions and the hold time), **My Orders** (list, detail with the status steps and Cancel Order), **My Receipts** (list and the receipt, reuse the receipt print page), **My Returns** (list, read only). Office tabs (right 123): **Orders** (cards by status, the queue with filters, the order detail with Confirm, Mark Packed, Mark Ready, Complete Order (payment form like New Sale), Cancel, Extend Hold; order settings with the 118 right; since 2026-11-27 they are in Store Settings). A tab or action is hidden when ordering is off or the user has no right. The Phase A/B tab layout is the pattern.

## 10. Tests

Database cases `Source/Tests/Database/Parish/virtual-store/db-test-583-orders.sql` (rolled back) and `db-plan-583-orders.sql` (100,000 orders, rolled back); xUnit for every new service, controller action, validator and the worker's service method; e2e `Source/Tests/E2E/Parish/phase-18-store-orders/e2e-phase18-store-orders.ps1`: ordering off refuses every write, a member with no member row, cart, place order reserves (available lowered, catalogue and New Sale see Available), over-reservation refused, idempotent placing, cancel by member and office releases, status steps, completion creates one receipt and deducts stock once, expiry job releases, My Orders/Receipts/Returns are the caller's only (another member's order is 404), cross-parish isolation, rights by role, Title Case messages, clean-up.
