# Virtual Store Phase E: delivery (design, contract and as built)

> **Since 2026-11-27 the screens are online-only.** Owner decision: the store has no physical orders and members pay online by card only. Frontend only (parish app, module virtual-store; the API and database are unchanged: at that time the server still accepted a pay-at-hand-over order; since script 600 it is online-only, PaymentMode 2 only). The cart offers only Pay Online Now, and ordering needs online payment available; the switches Allow Pay At Pickup and Allow Cash Or Check On Delivery are gone from the screens. Complete Order and Mark Delivered take no payment (the member has paid online; the office confirms with a note), the return refund offers only Card and Extend Hold is not offered (since script 600 the API refuses a payment at hand-over and a non-card refund with 400; Extend Hold can no longer succeed). This page keeps the design as written; where it describes reserve and pay at pickup or on delivery, read it as history. Detail: `.claude/architecture/Parish/pages.md`, paragraphs 'Online-only screens' and 'Complete Order takes no payment'.

> **Status (2026-11-27):** built and verified: scripts 588 to 593 (section 9), the backend (section 10) and the review fixes (section 11); sections 1 to 8 are the original design, kept for the decisions, and section 9.8 lists where the build differs. Builds on Phase C (`VirtualStorePhaseC.md`, scripts 583 to 587) and the plan in `VirtualStoreV5.md`. Next free script number at that time: 594 (now 600; the later delivery report is script 599 and `StoreDelivery/GetDeliveryReport`, the 13th action of the controller, see the end of this file).

## 1. Scope

> Since 2026-11-27 the order, sales and online payment settings are in the Store Settings tab (sub-tabs Store, Orders And Delivery, Sales, Online Payment), not in the Orders, Sales or Payments tabs. Text below that names those sub-tabs is the history of phase E.

A member chooses **Pickup** or **Delivery** when placing an order. For a delivery the member gives an address, the order gets a delivery fee from the zone of the ZIP code, and the office packs it, ships it with a manual carrier and tracking number, and records the outcome (delivered, failed, returned to the parish). The member follows the status in My Orders.

Not in Phase E: carrier APIs or live tracking, online payment (Phase D), several stores, delivery outside the zones, partial shipments, route planning.

## 2. Settings and rights

- Delivery is a setting, **off by default** (`DeliveryEnabled` on a new `Parish.StoreDeliverySetting`: `ParishId` PK/FK, `DeliveryEnabled bit` 0, `AllowCashOnDelivery bit` 0, `DeliveryNote nvarchar(500) NULL`, `UpdatedBy`, `UpdatedAt`). The API refuses a delivery order while it is off (a new result code, next after -38; the member sees the API's message).
- `Parish.StoreDeliveryZone`: `Id`, `ParishId`, `Name nvarchar(80)`, `ZipPrefixes nvarchar(200)` (comma-separated prefixes, 3 to 10 characters each, a prefix belongs to one zone of the parish), `Fee decimal(10,2)` (0 allowed), `FreeAbove decimal(10,2) NULL`, `IsActive bit`, audit columns. **Proposed:** flat fee per zone; no weight or distance rules.
- New feature right **125 Store Delivery** (`/virtual-store/delivery`, child of 117, tab right like 118 to 124): Admin (1), Pastor (6), Staff (7) Read/Write. Zones and the delivery setting are saved on **118** (Read for the tab, Read/Write to save). Members use **124**, writes limited to the caller's own rows as in Phase C. The script stops with a `THROW` if the id is used by another row.

## 3. Order changes

`Parish.StoreOrder` gets (new script, guarded `ALTER TABLE`): `FulfilmentType tinyint NOT NULL DEFAULT 1` (1 Pickup, 2 Delivery), `DeliveryFee decimal(10,2) NOT NULL DEFAULT 0`, `ZoneId int NULL`. Existing rows stay Pickup. The order total becomes subtotal + tax + fee (**Proposed:** the fee is not taxed; decision 4).

`Parish.StoreDelivery` (one row per delivery order): `OrderId` PK/FK, `ParishId`, `RecipientName nvarchar(100)`, `Phone nvarchar(30)`, `AddressLine1 nvarchar(120)`, `AddressLine2 nvarchar(120) NULL`, `City nvarchar(80)`, `State nvarchar(50)`, `Zip nvarchar(10)`, `Instructions nvarchar(300) NULL`, `Carrier nvarchar(60) NULL`, `TrackingNumber nvarchar(80) NULL`, `ShippedAt`, `DeliveredAt`, `FailureReason nvarchar(300) NULL`, audit columns. The address is a **copy taken at placing**, never a link to the member record, so a later change of the member's address does not change an order.

Personal data: members read only their own order's address; the address and phone are never written to a log (`AppLogger`) or an exception text; the office list shows the city and ZIP only, the full address only in the order dialog.

`Parish.StoreDeliveryHistory`: `Id`, `OrderId`, `FromStatus`, `ToStatus`, `Note`, `ChangedBy`, `ChangedAt` (same pattern as `StoreOrderStatusHistory`).

## 4. State machine (delivery orders)

Order status values continue the Phase C numbers; new values: 7 Shipped, 8 Out For Delivery, 9 Delivered, 10 Delivery Failed, 11 Returned To Parish. Cancelled stays 6.

`New (1)` -> `Confirmed (2)` -> `Packed (3)` -> `Shipped (7)` -> `Out For Delivery (8)` (optional step) -> `Delivered (9)`; `Shipped` or `Out For Delivery` -> `Delivery Failed (10)` -> `Out For Delivery` again (retry) or `Returned To Parish (11)`. Cancel is allowed only before `Shipped`. Pickup orders never use 7 to 11. The open-orders limit and the expiry job count 1 to 4 only, as today; **an order from Shipped on is not expired**.

**Stock rule (Proposed, decision 5):** a reservation lowers available only. Stock is **deducted at Shipped** (a new ledger type in `usp_StoreStock_Post`, "Delivery Dispatch", the next type number with no gap); the reservations become Fulfilled at the same time. Returned To Parish **posts the quantities back** (a "Delivery Return" posting) unless the office marks an item damaged (then no posting back and a note is required). Delivered posts nothing more.

**Money (Proposed, decision 3):** pay on delivery (cash or check), recorded at **Delivered** with the same payment form as Complete Order; Delivered creates the sale and receipt once (idempotency key on the call, like Complete Order). The delivery fee is a line of the sale (a fee line, not an item). No payment is taken before delivery. Delivery Failed and Returned To Parish create no sale; a refund of an online payment belongs to Phase D.

## 5. Procedures (scripts from 588; numbers proposed)

- `Parish.usp_StoreDelivery_Manage` (office, `@ParishId`, `@UserId`; ActionIds 1 to 12, always `(int)DefaultNumber.X`): 1 zones list, 2 get zone, 3 save zone (refuses an overlapping ZIP prefix), 4 delete zone (refused while an open order uses it), 5 delivery queue (page: status, zone, date range, search order number or recipient name prefix; sort date, number, status), 6 get delivery (order, address, lines, history), 7 Pack, 8 Ship (`@Carrier`, `@TrackingNumber`; deducts stock), 9 Out For Delivery, 10 Delivered (payments, idempotency key; creates the sale), 11 Delivery Failed (`@Reason`), 12 Return To Parish (damaged items through a table type). One transaction per action, items locked in `ItemId` order, as in `usp_StoreOrder_Manage`.
- `usp_StoreShop_Manage` (a new script that replaces it, never an edit): action 1 also answers `DeliveryEnabled`, the zone names and fees and `AllowCashOnDelivery`; action 5 takes `@FulfilmentType` and the address, and resolves the zone by the longest ZIP prefix (no zone: a new result code); actions 6 and 7 answer the fulfilment type, fee and the member's own delivery block (carrier, tracking number, status, history, no staff notes); a new action 12 answers the **fee for a ZIP** so the cart can show it before placing.
- `usp_StoreOrder_Manage` list and get answer `FulfilmentType` and the city and ZIP; the pickup steps refuse a delivery order and the reverse, with the API's message.
- Lists are paged and sorted in SQL, SARGable, indexes created with the table; execution plans checked on 100,000 orders (`db-plan-*-delivery.sql`).

## 6. API and frontend

- `StoreDeliveryController` (feature 125, new): zones (list, get, save, delete), delivery queue, get delivery, and the step actions; the delivery setting goes with `StoreOrderSettingController` (118). Member side: the `StoreShop` actions above (124). Every action has `[FeatureAccess]`, explicit `StatusCode` and `StatusMessage` from `ParishMessageCatalog`, FluentValidation (address lengths, ZIP format, phone, tracking number, carrier), XML comments, tests in the mirrored test folders, and an access test like `StoreCommerceAccessTests`.
- Member (`modules/virtual-store`): My Cart gets a Pickup or Delivery choice, the address form (sent only for Delivery), the fee line from the fee-for-ZIP call and the total; My Orders shows the delivery block, the status steps and the tracking number. Office: tab **Delivery** (right 125) with the sub-tabs Delivery Queue (cards by status, filters, detail with the address, Pack, Ship with carrier and tracking number, Out For Delivery, Delivered with the payment form, Delivery Failed, Return To Parish) and Delivery Zones. Labels Title Case; toasts show the API message; shared loaders; server-bound `DataTable`; a shared file changes only if a missing shared component is found (then in all six apps).
- The banner and info panel notes follow the settings: `storePurchaseNote` also takes the delivery flag.

## 7. Tests and acceptance

- Database (`Source/Tests/Database/Parish/virtual-store/db-test-*-delivery.sql`, rolled back): zone overlap and prefix match (longest wins), no zone, delivery off, fee and free-above, address copy at placing, every step and every refused step, stock at Ship and at Return (damaged and not), idempotent Delivered, one sale per order, a member sees only their own address, another parish's order refused, the expiry job ignores Shipped.
- E2E `Source/Tests/E2E/Parish/phase-19-store-delivery/e2e-phase19-store-delivery.ps1` (fictional data created and removed; no secrets): place, pack, ship, deliver; fail then return; cancel after ship refused; Pickup unaffected; phases 15 to 18 still pass.
- xUnit for the new controller, validator and service; build 0 warnings 0 errors; `npm run check`; a browser check of both sides; the standards and security reviews (address and phone are personal data; member-scoped access).
- Acceptance from v5: disabled delivery cannot be invoked by the API; cross-parish access denied; no negative balances or duplicate posting; pickup and shipping complete correctly.

## 8. Decisions needed from the owner

1. Delivery by the parish itself only (manual carrier and tracking), as proposed, or real carriers later (no carrier API in this phase either way)?
2. Zones by ZIP prefix with one flat fee each and an optional free-above amount: confirm, or give the real zones and fees.
3. Payment at hand-over (cash or check on delivery) as the only payment until Phase D: confirm. If the parish wants card payment for deliveries, Phase E waits for Phase D.
4. Is the delivery fee taxed? Proposed: no.
5. Stock deducted at Ship (proposed) or at Delivered. A failed delivery then needs the return posting.
6. Who may ship and mark delivered: right 125 Read/Write (Admin, Pastor, Staff) as proposed, or a narrower role.
7. After how many failed attempts, if any, must the order be returned to the parish?
8. Should the member be notified at Shipped and Delivered? Proposed: the bell notification only, since mail is off.

## 9. As built (database, 2026-11-26)

Scripts `588` to `592` in `Source/Database/2.Script` (applied twice to `optionccom_parish`; script `593` of section 11 followed); checks `Source/Tests/Database/Parish/virtual-store/db-test-588-delivery.sql` (147 cases after the review fixes, rolled back) and `db-plan-588-delivery.sql` (100,000 orders, rolled back). The regressions `db-test-583-orders.sql`, `db-test-586-security.sql`, `db-test-578-inventory.sql` and `db-test-580-sales.sql` still pass (the temp tables of the 583 test got the new trailing columns). The backend is built (section 10, review fixes in section 11). Everything in this section is what the SQL does; the backend codes against it.

### 9.1 Scripts

| Script | Content |
|---|---|
| `588_Parish_StoreDelivery.sql` | Tables `StoreDeliverySetting`, `StoreDeliveryZone` (adds `IsDeleted`: a zone that orders used is marked deleted, never removed), `StoreDelivery`, `StoreDeliveryHistory` (append-only trigger, purge session as in 583); `StoreOrder.DeliveryFee decimal(10,2) NOT NULL DEFAULT 0` and `ZoneId int NULL` (`FulfilmentType` existed since 583); checks: order status 1 to 11 (also in `StoreOrderStatusHistory`), `Total = Subtotal + TaxAmount + DeliveryFee`, a pickup order has fee 0 and no zone; `StoreSaleLine.ItemId` becomes NULL-able (the fee line); ledger check `MovementType` 1 to 9; table type `Parish.StoreDeliveryDamagedType (ItemId int)`; indexes `UX_StoreDeliveryZone_Name`, `IX_StoreDeliveryZone_Parish`, `IX_StoreDelivery_Recipient`, `IX_StoreDeliveryHistory_Order`, `IX_StoreOrder_Delivery`, `IX_StoreOrder_Zone`; feature **125** `Store Delivery` (`/virtual-store/delivery`, child of 117, sort 110; `THROW 50004` if the id is used by another row) with the default rights Admin 1, Pastor 6, Staff 7 (AccessRight 1, as 123 and 124). |
| `589_Parish_StoreStock_Delivery.sql` | `usp_StoreStock_Post` (copy of 581) posts types 8 and 9 (a reversal of 8 or 9 answers -16); `usp_StoreInventory_Manage` (copy of 584): the movement report counts type 9 as a receipt and 8 as an issue, `CanReverse` is 0 for 8 and 9. |
| `590_Parish_StoreDelivery_Procedures.sql` | `Parish.usp_StoreDelivery_Manage` (new). |
| `591_Parish_StoreDelivery_Shop.sql` | `Parish.fn_StoreDeliveryZoneForZip(@ParishId, @Zip)` (inline function, one row ZoneId, Name, Fee, FreeAbove: the active live zone with the longest matching prefix) and `Parish.usp_StoreShop_Manage` (copy of 587 plus the changes in 9.4). |
| `592_Parish_StoreDelivery_Order.sql` | `Parish.usp_StoreOrder_Manage` (copy of 586 plus the changes in 9.5). `usp_StoreOrder_Release` (585) is unchanged: it closes the statuses 1 to 4 only. |

### 9.2 Values

- **Order status:** 1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled, 7 Shipped, 8 Out For Delivery, 9 Delivered, 10 Delivery Failed, 11 Returned To Parish. `StatusName` is answered in this spelling by every list and detail.
- **FulfilmentType:** 1 Pickup, 2 Delivery.
- **Ledger types** (`StoreStockMovement.MovementType`): 1 Opening, 2 Stock In, 3 Stock Out, 4 Adjustment, 5 Reversal, 6 Sale, 7 Return, **8 Delivery Dispatch** (at Ship, negative, `Reference` = the order number), **9 Delivery Return** (at Return To Parish, positive, `Reference` = the order number, `Reason` = the office note).
- **Steps:** (1 or 2) -> Pack -> 3 -> Ship -> 7 -> [Out For Delivery -> 8] -> Delivered -> 9; 7 or 8 -> Delivery Failed -> 10 -> Out For Delivery -> 8 (again) or Return To Parish -> 11. Delivered is allowed from 7 or 8. Cancel (`usp_StoreOrder_Manage` 6) only before Shipped (statuses 1 to 4); from 7 on it answers -36. The expiry job, the open-order limit and "expiring soon" count the statuses 1 to 4 only; a delivery order that is still 1, 2 or 3 expires like a pickup order.
- **Open delivery orders** (zone in use, queue `OpenCount`): statuses 1, 2, 3, 7, 8, 10.
- **Stock:** Ship locks the item rows in `ItemId` order, needs `Quantity >= ordered` (else -34 and the item id), lowers `Quantity` and `ReservedQuantity`, posts type 8 and marks the reservations Fulfilled. Return To Parish locks in `ItemId` order and adds the quantity back (type 9) for every item that is not damaged. Delivered posts no stock.
- **Money:** `Total = Subtotal + TaxAmount + DeliveryFee`; the fee is the zone fee, 0 when the item subtotal (before tax) is at least `FreeAbove`. Delivered creates the sale like Complete Order (same receipt number sequence, same payment checks, idempotency key on the sale): the sale `Subtotal` = order Subtotal + fee, `TaxAmount` = the order tax, `Total` = the order total; the sale lines are the order lines plus, when the fee is above 0, one **fee line**: `ItemId NULL`, `ItemName 'Delivery Fee'`, `Quantity 1`, `UnitPrice = LineSubtotal = LineTotal = fee`, `ReturnedQuantity 1`, `RefundedAmount 0`. The fee line is already counted as returned (nothing returnable) and the return procedure answers "not found" when a return names it, so a delivery fee is never returned through a return. **Backend consequence: every DTO that reads sale lines must accept a NULL `ItemId` (`int?`), and so must the frontend type of a receipt line.**
- **Address:** copied into `StoreDelivery` at placing; a later change of the member does not change it. ZIP is saved upper case. Phone: 5 characters or more, digits and `+ ( ) . / - space` only. ZIP: 3 to 10 characters, letters, digits, space, hyphen. Zone prefixes: 3 to 10 characters, letters, digits, hyphen, 1 to 40 per zone, saved upper case, trimmed, de-duplicated, sorted, joined with a comma (at most 200 characters).
- **History texts:** `StoreOrderStatusHistory.Note` (read by the member) holds a fixed text only (`Packed`, `Shipped`, `Out For Delivery`, `Delivered And Paid`, `Delivery Failed`, `Returned To Parish`); the staff text (note, reason) goes to `StoreDeliveryHistory.Note` and `StoreDelivery.FailureReason`, which the member never reads.

### 9.3 Result codes (continue after -38, no gap)

| Code | Meaning | Where |
|---|---|---|
| -39 | Delivery is not enabled (setting off, or store or ordering off) | shop 5, shop 12 |
| -40 | No active zone covers the ZIP | shop 5, shop 12 |
| -41 | The order is a delivery order and the step is a pickup step | order 4, order 5 |
| -42 | The order is a pickup order and the step is a delivery step | delivery 7 to 12 |
| -43 | A ZIP prefix already belongs to another zone (`ConflictZoneId`) | delivery 3 |
| -44 | The zone is in use by an open delivery order | delivery 4 |
| -45 | Cash on delivery is not allowed (the only payment until Phase D) | shop 5, shop 12 |
| -46 | The zone name is used by another live zone (compared without case) | delivery 3 |

Existing codes reused: 0 not found (also another parish's row), -11 value out of range (missing carrier, bad address, bad zone data, a damaged item that is not in the order), -13 reason or note required, -22, -27, -29, -30 (as Complete Order), -34 not enough physical stock (`FailedItemId`), -36 the order cannot move to that status, -38 the order is cancelled or its hold has expired (Pack and Ship also refuse an expired New, Confirmed or Packed order).

### 9.4 `usp_StoreShop_Manage` (member; `@ActionId`, `@ParishId`, `@UserId` as before)

New optional parameters (read by action 5 and, for `@Zip`, action 12): `@FulfilmentType tinyint` (NULL = 1), `@RecipientName nvarchar(100)`, `@Phone nvarchar(30)`, `@AddressLine1 nvarchar(120)`, `@AddressLine2 nvarchar(120)`, `@City nvarchar(80)`, `@State nvarchar(50)`, `@Zip nvarchar(10)`, `@Instructions nvarchar(300)`. A pickup ignores the address.

- **1 shop options:** the old 11 columns, then `DeliveryEnabled bit` (store enabled AND ordering on AND delivery on), `AllowCashOnDelivery bit`, `DeliveryNote nvarchar(500)`.
- **5 place order:** the result row is unchanged (`Result, OrderId, OrderNumber, Total, ExpiresAt, Replayed, FailedItemId`). Order of the checks: -31, -32, replay or -29 (the same key with another note or another fulfilment type), `@FulfilmentType` not 1 or 2 -> -11, for a delivery: -39, -45, address incomplete or malformed -> -11, no zone -> -40; then -33, -37 and the stock as before. A delivery order gets the `Total` with the fee, `ZoneId`, its `StoreDelivery` row and the first `StoreDeliveryHistory` row.
- **6 my orders:** result sets unchanged (page, `TotalCount`); the page row has `FulfilmentType, DeliveryFee` appended after `SaleId`.
- **7 my order:** four result sets: header (old columns, then `DeliveryFee`, `ZoneName`), lines, status history (unchanged), **delivery block** (one row or none: `RecipientName, Phone, AddressLine1, AddressLine2, City, State, Zip, Instructions, Carrier, TrackingNumber, ShippedAt, DeliveredAt`; no failure reason). Only the caller's own order answers anything.
- **12 fee for a ZIP** (`@Zip`): one row `Result, ZoneId, ZoneName, ZoneFee, FreeAbove, DeliveryFee, IsFree, Subtotal, TaxAmount, Total` (items, tax and fee of the cart; all NULL except `Result` when it is not 1). `Result`: 1, -31, -32, -39, -45, -11 (ZIP malformed), -40. `IsFree` = the fee is 0 although the zone fee is above 0.
- **13 delivery zones for the member:** rows `ZoneId, Name, ZipPrefixes, Fee, FreeAbove` (active live zones, at most 50, by name; no row while delivery is not available).

### 9.5 `usp_StoreOrder_Manage` (office; rights 118 and 123)

- **1 list:** old columns, then `FulfilmentType, DeliveryFee, City, Zip` (City and Zip NULL for a pickup). Second set `TotalCount` as before. `StatusName` covers 1 to 11.
- **2 get:** four sets as before; the header gets `DeliveryFee, City, Zip` at the end (`FulfilmentType` was there).
- **3 cards:** the old 8 columns, then `ShippedCount, OutForDeliveryCount, DeliveredCount, DeliveryFailedCount, ReturnedCount` (both fulfilment types).
- **4 change status, 5 complete:** a delivery order answers -41. **6 cancel, 7 extend:** from status 7 on -36.
- **8 get settings:** the old 6 columns, then `DeliveryEnabled bit, AllowCashOnDelivery bit, DeliveryNote nvarchar(500)` (defaults 0, 0, NULL).
- **9 save settings:** new optional parameters `@DeliveryEnabled bit`, `@AllowCashOnDelivery bit`, `@DeliveryNote nvarchar(500)`. A NULL `@DeliveryEnabled` leaves the delivery setting untouched (so the existing call keeps working); when it is given, `@AllowCashOnDelivery` is required (-11) and a NULL `@DeliveryNote` clears the note. One transaction for both settings. Row: `Result`.

### 9.6 `Parish.usp_StoreDelivery_Manage` (office; right 125; ActionIds 1 to 12, always `(int)DefaultNumber.X`)

Signature: `@ActionId int, @ParishId int, @UserId int = NULL, @OrderId bigint = NULL, @ZoneId int = NULL, @Name nvarchar(80) = NULL, @ZipPrefixes nvarchar(200) = NULL, @Fee decimal(10,2) = NULL, @FreeAbove decimal(10,2) = NULL, @IsActive bit = NULL, @OrderStatus tinyint = NULL, @DateFrom date = NULL, @DateTo date = NULL, @Note nvarchar(300) = NULL, @Reason nvarchar(300) = NULL, @Carrier nvarchar(60) = NULL, @TrackingNumber nvarchar(80) = NULL, @Payments Parish.StoreSalePaymentType READONLY, @Damaged Parish.StoreDeliveryDamagedType READONLY, @IdempotencyKey nvarchar(64) = NULL, @PageNumber int = 1, @PageSize int = 10, @Search nvarchar(100) = NULL, @SortBy nvarchar(50) = NULL, @SortDescending bit = 0`. `@Payments` and `@Damaged` are always passed (an empty table-valued parameter when unused). An unknown `@ActionId` ends in `THROW 50001`.

| Action | Parameters used | Result sets (columns in order) |
|---|---|---|
| 1 zones list | `@IsActive`, `@Search` (name prefix), `@SortBy` name (default) or fee, `@SortDescending`, paging | (1) `ZoneId, Name, ZipPrefixes, Fee, FreeAbove, IsActive, OpenOrders, UpdatedAt`; (2) `TotalCount` |
| 2 get zone | `@ZoneId` | one row or none: `ZoneId, Name, ZipPrefixes, Fee, FreeAbove, IsActive, CreatedAt, UpdatedAt` |
| 3 save zone | `@ZoneId` (NULL = new), `@Name`, `@ZipPrefixes`, `@Fee`, `@FreeAbove`, `@IsActive` (NULL = 1) | `Result, ZoneId, ConflictZoneId` (1, -11, 0, -46, -43) |
| 4 delete zone | `@ZoneId` | `Result, ZoneId` (1, 0, -44) |
| 5 delivery queue | `@OrderStatus`, `@ZoneId`, `@DateFrom`, `@DateTo` (UTC days of the order date), `@Search` (starts with `O-`: order number prefix; else recipient name prefix), `@SortBy` date (default newest first), number, status, `@SortDescending`, paging | (1) `OrderId, OrderNumber, Status, StatusName, RecipientName, City, Zip, ZoneId, ZoneName, Total, DeliveryFee, Currency, UnitCount, Carrier, TrackingNumber, CreatedAt, ShippedAt, DeliveredAt`; (2) `TotalCount`; (3) cards, one row: `NewCount, ConfirmedCount, PackedCount, ShippedCount, OutForDeliveryCount, DeliveredCount, DeliveryFailedCount, ReturnedCount, CancelledCount, OpenCount` |
| 6 get delivery | `@OrderId` | (1) header, none when it is not a delivery order of the parish: `OrderId, OrderNumber, Status, StatusName, MemberId, MemberName, Subtotal, TaxRate, TaxAmount, DeliveryFee, Total, Currency, Notes, ExpiresAt, ZoneId, ZoneName, RecipientName, Phone, AddressLine1, AddressLine2, City, State, Zip, Instructions, Carrier, TrackingNumber, ShippedAt, DeliveredAt, FailureReason, SaleId, ReceiptNumber, CreatedAt, UpdatedAt`; (2) lines `OrderLineId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal`; (3) delivery history `HistoryId, FromStatus, ToStatus, ToStatusName, Note, ChangedBy, ChangedByName, ChangedAt` |
| 7 pack | `@OrderId`, `@Note` | `Result, OrderId, OrderNumber, MemberId, MemberUserId, Status` (all but `Result` NULL unless Result = 1; Status = 3) |
| 8 ship | `@OrderId`, `@Carrier` (required), `@TrackingNumber`, `@Note` | as action 7 plus `FailedItemId` (set when -34); Status = 7 |
| 9 out for delivery | `@OrderId`, `@Note` | as action 7; Status = 8 |
| 10 delivered | `@OrderId`, `@Payments`, `@IdempotencyKey`, `@Note` | `Result, OrderId, SaleId, ReceiptNumber, Total, ChangeDue, Replayed, MemberId, MemberUserId, OrderNumber, Status` (Status = 9); a replay answers Result 1, Replayed 1 and the first sale |
| 11 delivery failed | `@OrderId`, `@Reason` (required) | as action 7; Status = 10 |
| 12 return to the parish | `@OrderId`, `@Damaged`, `@Note` (required when `@Damaged` has rows) | `Result, OrderId, OrderNumber, MemberId, MemberUserId, Status, RestockedUnits, DamagedUnits` (Status = 11) |

`MemberUserId` is the signed-in user of the member (for the bell notification). `OpenOrders` of a zone counts delivery orders in 1, 2, 3, 7, 8, 10.

### 9.7 `DefaultNumber` members the backend relies on

`One` to `Twelve` for `usp_StoreDelivery_Manage` (actions 1 to 12) and `Twelve` (fee for a ZIP) and `Thirteen` (zones for the member) for the new actions 12 and 13 of `usp_StoreShop_Manage`. All of them already exist in `CatholicConnect.Unified.Enums.DefaultNumber`; none was added.

### 9.8 Differences from the design above, and why

- A zone is marked deleted (`IsDeleted`) instead of removed, because orders keep a foreign key to their zone; the unique name and the prefix check ignore deleted zones.
- Shop action 1 answers one result set (the delivery flags are three trailing columns); the zone names and fees are a **separate action 13**, because the existing check scripts read action 1 into a one-set temp table and a second result set would break every reader that takes the first one.
- Two result codes beyond the design: -45 (cash on delivery not allowed: until Phase D the only payment is at hand-over, so a delivery order without it has no payment path) and -46 (zone name in use).
- The fee line is a sale line without an item (`ItemId` NULL) with `ReturnedQuantity = Quantity`, so the receipt shows it, the sale totals still satisfy the existing constraints, and a return can neither refund it nor leave the sale "Partially Returned" for ever. Nothing else in the sale tables changed.
- The failure reason and the staff notes are never part of the member's view (shop 7); the member sees the fixed history texts, the carrier, the tracking number and the dates.
- Pack accepts New or Confirmed (the Confirmed step of the pickup flow is not needed for a delivery order). The delivery procedure has no cancel: the office cancels through `usp_StoreOrder_Manage` 6 (right 123) before Shipped.
- Plan check (100,000 orders, 50,000 of them delivery): every queue page, filter and search answers in under 100 ms (the timer granularity is about 15 ms), the sort by status under 50 ms, Ship, Delivered and Return under 50 ms. The expiry job with a batch of 1000 takes about 0.7 s (unchanged logic of 585; it is not a list).

## 10. Backend as built (2026-11-26)

Parish API, through the gateway `/parish/api/v1/{Controller}/{Action}`. The envelope is `ResultArgs` (`statusCode`, `statusMessage`, `resultData`); every message is written by the API (Title Case) and the toast shows it unchanged. A GET needs Read Only on the feature, any other verb Read/Write. Result codes -39 to -46 map as below; -11 on a delivery action or on place order is "One Of The Delivery Values Is Not Valid." (422). Personal data: the address and the phone are never logged, the queue shows city and ZIP only, the full address is in `GetDelivery` only.

### 10.1 `StoreDeliveryController` (feature 125, `/api/v1/StoreDelivery/...`)

| Action | Verb | Request (type, bound from) | `resultData` | Status codes |
|---|---|---|---|---|
| `GetDeliveryZones` | GET | `StoreDeliveryZoneQueryDTO` (query: `pageNumber`, `pageSize`, `search`, `sortBy` name or fee, `sortDescending`, `isActive`) | `PagedResult<StoreDeliveryZoneRowResult>` | 200 |
| `GetDeliveryZone` | GET | `StoreDeliveryZoneIdDTO` (query: `zoneId`) | `StoreDeliveryZoneResult` | 200, 404 |
| `SaveDeliveryZone` | POST | `StoreDeliveryZoneSaveDTO` (body: `zoneId` null for new, `name`, `zipPrefixes` comma separated, `fee`, `freeAbove` or null, `isActive`) | `StoreDeliveryZoneOutcomeResult` (`result`, `zoneId`, `conflictZoneId`; also on -43) | 201 new, 200 change, 404, 409 (-43 prefix, -46 name), 422 |
| `DeleteDeliveryZone` | DELETE | `StoreDeliveryZoneIdDTO` (query: `zoneId`) | none | 200, 404, 409 (-44) |
| `GetDeliveries` | GET | `StoreDeliveryQueryDTO` (query: paging, `search` (`O-` prefix = order number, else recipient name), `sortBy` date or number or status, `orderStatus` 1 to 11, `zoneId`, `dateFrom`, `dateTo`) | `StoreDeliveryQueueResult` (`items` of `StoreDeliveryRowResult`, `totalCount`, `pageNumber`, `pageSize`, `cards` `StoreDeliveryCardsResult`) | 200 |
| `GetDelivery` | GET | `StoreOrderIdDTO` (query: `orderId`) | `StoreDeliveryDetailResult` (`header` with the full address, `lines`, `history`) | 200, 404 (also a pickup order) |
| `PackDelivery` | POST | `StoreDeliveryStepDTO` (body: `orderId`, `note`) | `StoreDeliveryStepOutcomeResult` | 200, 404, 409 (-36, -38, -42), 422 |
| `ShipDelivery` | POST | `StoreDeliveryShipDTO` (body: `orderId`, `carrier` required, `trackingNumber`, `note`) | `StoreDeliveryStepOutcomeResult` (`failedItemId` on -34) | 200, 404, 409, 422 (-34, -11) |
| `MarkOutForDelivery` | POST | `StoreDeliveryStepDTO` | `StoreDeliveryStepOutcomeResult` | 200, 404, 409 |
| `MarkDelivered` | POST | `StoreDeliveryDeliveredDTO` (body: `orderId`, `payments[]` `method`/`amount`/`reference`, `notes` (300), `idempotencyKey`) | `StoreDeliveryDeliveredOutcomeResult` (`saleId`, `receiptNumber`, `total`, `changeDue`, `replayed`) | 201 (also a replay), 404, 409 (-29, -36, -38, -42), 422 (-22, -27, -30) |
| `MarkDeliveryFailed` | POST | `StoreDeliveryFailedDTO` (body: `orderId`, `reason` required, 300) | `StoreDeliveryStepOutcomeResult` | 200, 404, 409, 422 |
| `ReturnDeliveryToParish` | POST | `StoreDeliveryReturnDTO` (body: `orderId`, `damagedItemIds[]`, `note` required when an item is damaged) | `StoreDeliveryReturnOutcomeResult` (`restockedUnits`, `damagedUnits`) | 200, 404, 409, 422 (-11, -13) |

Success texts: "Saved Successfully." / "Updated Successfully." / "Deleted Successfully.", "Delivery Order Packed Successfully.", "Delivery Order Shipped Successfully.", "Delivery Order Is Out For Delivery.", "Delivery Order Delivered Successfully.", "Delivery Failure Recorded Successfully.", "Delivery Order Returned To The Parish Successfully.". The member gets a bell notification at Ship and at Delivered (not on a replay).

Refusal map: -39 delivery off 422, -40 no zone for the ZIP 422, -41 delivery order and pickup step 409, -42 pickup order and delivery step 409, -43 prefix in another zone 409, -44 zone in use 409, -45 payment on delivery not allowed 422, -46 zone name in use 409.

### 10.2 `StoreShopController` (feature 124) additions

- `GET GetDeliveryFee?zip=` (`StoreDeliveryFeeQueryDTO`) returns `StoreDeliveryFeeResult` (`zoneId`, `zoneName`, `zoneFee`, `freeAbove`, `deliveryFee`, `isFree`, `subtotal`, `taxAmount`, `total`); 200, or 422 (-31, -32, -33, -39, -40, -45, -11 for a malformed ZIP).
- `GET GetMyDeliveryZones` returns `List<StoreDeliveryZoneBaseResult>` (`zoneId`, `name`, `zipPrefixes`, `fee`, `freeAbove`); empty while delivery is not available.
- `GetShopOptions` also answers `deliveryEnabled`, `allowCashOnDelivery`, `deliveryNote`.
- `POST PlaceOrder` body `StoreOrderPlaceDTO`: `notes`, `idempotencyKey`, `fulfilmentType` (1 Pickup default, 2 Delivery), `address` (`StoreDeliveryAddressDTO`: `recipientName`, `phone`, `addressLine1`, `addressLine2`, `city`, `state`, `zip`, `instructions`; required for a delivery, ignored for a pickup). Extra 422: -39, -40, -45, -11.
- `GetMyOrders` rows and `GetMyOrder` header answer `fulfilmentType` and `deliveryFee` (header also `zoneName`); `GetMyOrder` answers `delivery` (`StoreDeliveryAddressResult`: address, `carrier`, `trackingNumber`, `shippedAt`, `deliveredAt`; null for a pickup). Statuses 1 to 11; the `orderStatus` filter accepts 1 to 11.

### 10.3 Office order endpoints and settings

- `StoreOrderController` (123): `GetOrders` rows and `GetOrder` header answer `fulfilmentType`, `deliveryFee`, `city`, `zip`; `GetOrderSummary` adds `shippedCount`, `outForDeliveryCount`, `deliveredCount`, `deliveryFailedCount`, `returnedCount`; the `orderStatus` filter accepts 1 to 11; `ChangeOrderStatus` and `CompleteOrder` answer 409 (-41) for a delivery order; `CancelOrder` and `ExtendOrder` answer 409 (-36) from Shipped on.
- `StoreOrderSettingController` (118): `GetOrderSettings` answers `deliveryEnabled`, `allowCashOnDelivery`, `deliveryNote`; `SaveOrderSettings` takes the optional `deliveryEnabled`, `allowCashOnDelivery` (required when `deliveryEnabled` is given), `deliveryNote` (500); leaving `deliveryEnabled` out keeps the delivery setting.
- Sale line results (`StoreSaleLineResult`) answer `itemId` as null for the delivery fee line (`itemName` "Delivery Fee").

## 11. Review fixes (2026-11-27)

Script `593_Parish_StoreDelivery_ReviewFixes.sql` (applied twice) re-creates `usp_StoreDelivery_Manage` (from 590) and `usp_StoreShop_Manage` (from 591); the result sets, columns and codes are unchanged.

- **S1 place order replay:** a repeated idempotency key is a replay (Result 1, Replayed 1, the first order) only when the member, the note, the fulfilment type and, for a delivery, the saved address (recipient, address line 1, ZIP, compared with the `StoreDelivery` row) match; any difference answers -29. The check runs before and again inside the transaction.
- **S2 zone race:** inside the transaction, after the member lock and before the item locks, the zone is read again `WITH (UPDLOCK, HOLDLOCK)`; a zone that is deleted, inactive or no longer covers the ZIP answers -40, and the locked fee and free-above amount are charged. Lock order of place order: member, zone, items. Zone save (590 action 3, locks the zones of the parish) and zone delete (action 4, locks the zone row, then reads the orders) take no member or item lock, so they cannot form a wait cycle with a placing order; a delete that waits for a placing order then sees the open order (-44).
- **S3 Delivered replay:** after the order lock the key is looked up again; a repeat that waited for the first delivery answers the replay (Result 1, Replayed 1, the first sale) or -29 for other payments, instead of -36.
- **S4 member-visible text** (`usp_StoreShop_Manage` 7): the history shows a fixed text per status (Order Placed, Confirmed, Packed, Ready For Pickup, Collected And Paid, Shipped, Out For Delivery, Delivered And Paid, Delivery Failed, Returned To Parish, Hold Extended, Cancelled By The Member / By The Office, Reservation Expired); staff notes stay in `StoreOrderStatusHistory` and `StoreDeliveryHistory` (office views). `CancelReason` is answered only for a cancel by the member (CancelSource 1, the text the member typed) or the expiry system text (3); never the office's reason (2), for delivery and pickup orders alike.
- **Code:** `StoreDeliveryRepository.ToDamagedTable` names its column with `Params.StoreDelivery.DamagedItemColumn`; the notification warnings in `StoreDeliveryService` use `(int)DefaultNumber.One`.
- **Left as owner decisions (unchanged):** a Packed delivery order still expires like a pickup order (statuses 1 to 4 only), and Return To Parish is not capped.
- **Tests:** `db-test-588-delivery.sql` cases S1 to S4. The two race windows (S2, S3) need two connections; the single-connection test checks the observable results (changed fee charged, deleted and deactivated zone -40, replay of a delivered order).

## 12. Delivery report (2026-11-27, script 599)
Added after the phase: `Parish.usp_StoreDelivery_Report @ParishId, @DateFrom, @DateTo` (read only, its own procedure; the ActionIds 1 to 12 of `usp_StoreDelivery_Manage` are unchanged) with three result sets: totals, by zone, by carrier. It counts delivery orders **placed** in a UTC day range; default the last 30 days up to the UTC today (the same day rule as the order queue filters; a parish-local default missed today's orders for a parish west of UTC), at most 366 days. `StoreDelivery/GetDeliveryReport` (GET, right 125 Read; `StoreDeliveryReportQueryDTO`, the end must not be before the start, `ParishMessages.StoreDateRangeInvalid`), so the controller now has 13 actions (section 10.1 lists the first 12). Frontend: sub-tab 'Delivery Report' of the Delivery tab. Checks: e2e E19-40 (phase 19 41/41), xUnit. Open: the plan check at 100,000 orders was not run; the tab is not browser-checked.
