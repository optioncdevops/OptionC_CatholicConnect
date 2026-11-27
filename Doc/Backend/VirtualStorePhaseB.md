# Virtual Store Phase B: physical sales (design and contract)

> **Since 2026-11-27 the Sales tab is the Receipts tab and New Sale is not offered** (owner decision: no counter selling; frontend only, the API and database still support it). Detail: `.claude/architecture/Parish/pages.md`, paragraph 'No counter selling'.

> **Status (2026-11-26):** built and verified (scripts 580 to 582 applied to the development database; database test 78 of 78, plan check on 100,000 sales rolled back, e2e phase 17 44 of 44, 86 API and 51 Application xUnit tests; the deviations of section 4 are as built). Not verified: the screens were not checked in a browser. Five solution-test failures exist that come from the News work and the Core settings tests, not from this change. Next free script number: 594 (after Phase E). Decisions taken (the owner's proposed defaults, confirmed by the user on 2026-11-26): **one tax rate per store**, **Admin and Pastor approve refunds**, payment methods **Cash, Card, Check, Other**. Assumptions added here: a discount above the staff limit needs Admin or Pastor; an item is sellable when it is not archived and has a Price; no card data is ever stored. Money is recorded only: no payment gateway (Phase D). Scripts 580 to 582. Parent plan: `Doc/Backend/VirtualStoreV5.md` section 7, phase B.

## 1. Scope

> Since 2026-11-27 the order, sales and online payment settings are in the Store Settings tab (sub-tabs Store, Orders And Delivery, Sales, Online Payment), not in the Orders, Sales or Payments tabs. Text below that names those sub-tabs is the history of phase B.

New Sale (walk-in or member), item lines, one sale-level discount (percent or amount), tax, one or more payments (Cash, Card, Check, Other) with change for cash, a unique receipt number per parish, receipt reprint, sales history, returns and refunds (record only), settings for the sales, and the sales reports (daily, item-wise, payment summary, returns). Every sale posts a **Sale** movement (type 6) and every restocked return a **Return** movement (type 7) to the Phase A ledger. Not in Phase B: cart, orders, online payment, delivery, void of a sale (a mistake is corrected by a return), per-line discounts, several tax rates, tax exemption.

## 2. Rights (feature rows, children of 117, tab rights not drawn in the sidebar, like 118 and 119)

| Id | Title | Route | Default rights |
|---|---|---|---|
| 120 | Store Sales | `/virtual-store/sales` | Admin (1), Pastor (6), Staff (7) Read/Write |
| 121 | Store Returns And Refunds | `/virtual-store/returns` | Admin (1), Pastor (6) Read/Write |
| 122 | Store Financial Reports | `/virtual-store/reports` | Admin (1), Pastor (6) Read/Write |

Sales settings are read on 118 (Read) and saved on 118 (Read/Write, Admin only), like Store Settings. The script stops with a `THROW` if an id is used by another row (the same guard as 119).

## 3. Tables (schema `Parish`, database `optionccom_parish`; script 580)

- `StoreSalesSetting`: `ParishId` PK/FK, `TaxRate decimal(5,2)` default 0 (percent, 0 to 100), `ReceiptPrefix nvarchar(10)` default `R`, `ReceiptFooter nvarchar(250) NULL`, `ReturnPeriodDays int NULL` default 30 (NULL = no limit, 0 to 3650), `StaffMaxDiscountPercent decimal(5,2)` default 10 (0 to 100), `UpdatedBy`, `UpdatedAt`. A parish without a row uses the defaults. The currency is `StoreSetting.Currency`.
- `StoreNumberSequence`: `ParishId`, `SequenceType tinyint` (1 Receipt, 2 Return), `LastNumber int`; PK (`ParishId`, `SequenceType`); incremented atomically (`UPDATE ... SET @n = LastNumber = LastNumber + 1`, row created on first use inside the same transaction). Receipt number = prefix + `-` + zero padded 6 digits (`R-000001`), return number = `RT-000001`. Unique per parish.
- `StoreSale`: `Id bigint` identity, `ParishId`, `ReceiptNumber nvarchar(30)`, `SaleDate date` (parish-local day, `Parish.fn_StoreToday`), `MemberId int NULL` (FK `Parish.Member`; confirm the real table and key name in script 485 or the Member scripts), `CustomerName nvarchar(150) NULL` (walk-in; the member's name is copied when a member is chosen), `Subtotal`, `DiscountType tinyint NULL` (1 Percent, 2 Amount), `DiscountValue decimal(18,2)`, `DiscountAmount`, `TaxRate decimal(5,2)` (copied from the settings at sale time), `TaxAmount`, `Total`, `AmountPaid`, `ChangeDue` (all `decimal(18,2)`), `Currency nvarchar(3)`, `Status tinyint` (1 Completed, 2 Partially Returned, 3 Fully Returned), `Notes nvarchar(500) NULL`, `IdempotencyKey nvarchar(64) NULL`, `CreatedBy`, `CreatedAt datetime2(3)`. The money columns never change after the insert (a check constraint set and an `INSTEAD OF DELETE` trigger with the same `StoreLedgerPurge` session exception as the ledger; only `Status` is updated, by a return).
- `StoreSaleLine`: `Id bigint`, `SaleId`, `ParishId`, `ItemId`, `ItemName` and `ItemCode` (copied at sale time), `Quantity int`, `UnitPrice`, `LineSubtotal`, `DiscountAmount` (the share of the sale discount), `TaxAmount`, `LineTotal`, `ReturnedQuantity int` default 0, `RefundedAmount` default 0.
- `StoreSalePayment`: `Id`, `SaleId`, `ParishId`, `Method tinyint` (1 Cash, 2 Card, 3 Check, 4 Other), `Amount`, `Reference nvarchar(50) NULL` (a check number or a terminal approval code; the procedure refuses a reference that is 13 or more digits, so a card number is never stored).
- `StoreReturn`: `Id bigint`, `ParishId`, `SaleId`, `ReturnNumber nvarchar(30)`, `ReturnDate date`, `Reason nvarchar(250)` (required), `RefundMethod tinyint` (1 to 4 as stored; the API accepts Card only since script 600 and the validators of 2026-11-27), `RefundAmount`, `Notes NULL`, `IdempotencyKey NULL`, `CreatedBy` (the approver), `CreatedAt`. Never updated or deleted (the same trigger).
- `StoreReturnLine`: `Id`, `ReturnId`, `ParishId`, `SaleLineId`, `ItemId`, `Quantity`, `RefundAmount`, `Restock bit`.
- Table types: `Parish.StoreSaleLineType (ItemId int PK, Quantity int)`, `Parish.StoreSalePaymentType (Method tinyint, Amount decimal(18,2), Reference nvarchar(50))`, `Parish.StoreReturnLineType (SaleLineId bigint PK, Quantity int, Restock bit)`.
- Indexes created with the tables: sale by (`ParishId`, `SaleDate`, `Id`) including the totals, unique (`ParishId`, `ReceiptNumber`), unique (`ParishId`, `IdempotencyKey`) filtered, `MemberId`; sale line by `SaleId` and by (`ParishId`, `ItemId`); payment by `SaleId`; return by (`ParishId`, `ReturnDate`, `Id`), by `SaleId`, unique return number and key; return line by `ReturnId` and `SaleLineId`.

## 4. Stock (script 581)

`Parish.usp_StoreStock_Post` (script 578) is replaced (`CREATE OR ALTER`, a new script, 578 is not edited) so that it also posts **type 6 Sale** (a positive `@Quantity`, change negative, `-14` when the stock is short, no reason code needed, `@Reference` = the receipt number) and **type 7 Return** (positive change, `@Reference` = the return number). A reversal of a movement of type 6 or 7 is refused with -16 (it is corrected by a return). Everything else in the procedure stays as it is. The sale and the return call it inside their own transaction, so the sale, its lines, its payments, the receipt number and the stock movements commit or roll back together. (Deviation: the sale and the return post their movements set-based inside `usp_StoreSale_Manage`; `usp_StoreStock_Post` handles types 6 and 7 for any other caller. A refused sale or return is decided before the first write, so it ends the transaction with a commit, never a rollback, because a ROLLBACK is not allowed inside an INSERT-EXEC. An index IX_StoreSale_Customer serves the customer-name search.)

## 5. Procedure `Parish.usp_StoreSale_Manage` (script 582)

Every action takes `@ParishId` (from the token) and `@UserId` (from `UserContextData`). `@RoleId` (from `UserContextData`) is passed to action 1 and 11 only. `@ActionId`, in ascending order with no gaps:

| Id | `DefaultNumber` | Action | Result sets |
|---|---|---|---|
| 1 | One | Create a sale. In: `@MemberId`, `@CustomerName`, `@DiscountType`, `@DiscountValue`, `@Notes`, `@IdempotencyKey`, `@Lines` (TVP), `@Payments` (TVP), `@RoleId` | one row `Result, SaleId, ReceiptNumber, Total, ChangeDue, Replayed, FailedItemId` |
| 2 | Two | Get one sale for the receipt or a return. In: `@SaleId` or `@ReceiptNumber` | 1 header (with the store name, location, phone, footer, currency, member name), 2 lines, 3 payments, 4 returns of the sale (number, date, refund amount, method) |
| 3 | Three | Sales history, one page. Filters `@DateFrom`, `@DateTo`, `@PaymentMethod`, `@SaleStatus`, `@MemberId`; search on receipt number, customer name (prefix match); sort date (default, newest first) / receipt / total / customer | page, then count |
| 4 | Four | Sales summary of a range (default this month to today): sales count, gross sales (Subtotal), discounts, tax, total sales, returns total, net sales | one row |
| 5 | Five | Items for the New Sale (sellable: not archived, Price not null, quantity above 0 first); search name or code; category filter; at most 30 | list |
| 6 | Six | Members for the New Sale: search name, phone, e-mail (prefix), at most 20, own parish | list |
| 7 | Seven | Create a return. In: `@SaleId`, `@Reason`, `@RefundMethod`, `@Notes`, `@IdempotencyKey`, `@ReturnLines` (TVP) | one row `Result, ReturnId, ReturnNumber, RefundAmount, Replayed, FailedLineId` |
| 8 | Eight | Returns list, one page. Filters dates, `@SaleId`, search on return or receipt number; sort date / number / amount | page, count, totals (count, refund amount) |
| 9 | Nine | Get one return (header, lines). In: `@ReturnId` | 1 header, 2 lines |
| 10 | Ten | Get the sales settings (defaults when no row) with the currency | one row |
| 11 | Eleven | Save the sales settings. In: `@TaxRate`, `@ReceiptPrefix`, `@ReceiptFooter`, `@ReturnPeriodDays`, `@StaffMaxDiscountPercent` | one row `Result` |
| 12 | Twelve | Report: daily sales, one page by day (sales count, subtotal, discount, tax, total, returns, net); range up to 366 days | page, count, totals |
| 13 | Thirteen | Report: item-wise, one page (item code and name, category, quantity sold, quantity returned, net quantity, net amount); filters range, category, search | page, count, totals |
| 14 | Fourteen | Report: payment summary of a range (per method: payments, received, refunds, net; four rows, unpaged) plus totals | list, totals row |
| 15 | Fifteen | Sale options of the caller: tax rate, currency, receipt prefix, whether the caller may give any discount (`@RoleId` is 1 or 6), the maximum discount percent for the caller, the return period, the store name, whether the store is enabled | one row |

(Report actions 12 to 14 and the history use the index `IX` on `SaleDate`; every list is paged and sorted by a `CASE` whitelist with the `Id` tie-breaker.)

### Create a sale (action 1), in one transaction
1. Replay: a repeated `IdempotencyKey` answers the first sale (`Result = 1`, `Replayed = 1`); the same key with other values is `-29`.
2. At least one line, each quantity 1 to 99999, items unique (a repeat is merged by the caller); `-28` otherwise. At most 100 lines. Payments: at least one unless the total is 0; amounts above 0; methods 1 to 4 (the procedure; the API accepts Card only since 2026-11-27).
3. Lock and read the items (`UPDLOCK, HOLDLOCK`, in `ItemId` order so two sales cannot deadlock): the item must belong to the parish, be live and not archived and have a Price (`-24`, `FailedItemId`), and the quantity must not exceed the physical stock (`-23`, `FailedItemId`). Price is the current `StoreItem.Price`, never a value from the client.
4. Subtotal = sum of price x quantity. Discount: percent (0 to 100) or amount (0 to subtotal) of the subtotal, rounded to 2 decimals; a caller whose role is not 1 or 6 may give at most `StaffMaxDiscountPercent` of the subtotal (`-21`). The discount is shared across the lines in proportion to their subtotal, the last line takes the rounding remainder. Tax per line = `ROUND((line subtotal - line discount) * TaxRate / 100, 2)` (tax is added to the price). Total = subtotal - discount + tax.
5. Payments: the sum must cover the total; the excess is `ChangeDue` and is allowed only when a Cash payment exists and the Cash amount is at least the excess; otherwise `-22`.
6. Receipt number from `StoreNumberSequence`, the sale, lines and payments inserted, the Sale movements (type 6, no idempotency key: the sale itself is idempotent) posted set-based in the same statement block (one update of the item quantities with OUTPUT, one movement and one history row per item) instead of one `usp_StoreStock_Post` call per line (rule 0.28, no row loops).

### Create a return (action 7)
The sale must be of the parish and the return period must not have passed (`ReturnPeriodDays`, counted from the sale date, `-25`); each line must be a line of the sale with a quantity from 1 to what is still returnable (`-26`, `FailedLineId`); the refund method must be 1 to 4 (`-27`; the procedure still accepts 1 to 4, the API validator accepts Card only since 2026-11-27, see `.claude/phases/Parish/virtual-store/SUMMARY.md` finding (e)); the reason is required (`-13`). The refund of a line = `ROUND(LineTotal x quantity / sale quantity, 2)`; when the last units of a line are returned the line takes what is left (`LineTotal - RefundedAmount`), so the refunds of a line never exceed its total. Cash refunds are not limited by the drawer (the books are the record). `Restock = 1` posts a Return movement (type 7) for the quantity; `Restock = 0` (damaged) posts nothing. The sale `Status` becomes 2 (some returned) or 3 (all units returned). A refund is recorded once per return; the user who saves it is the approver, and only a user with the right on feature 121 (Admin, Pastor by default) can save it.

### Result codes of the two writes
1 done, 0 not found (sale, member, line), -11 quantity or amount out of range, -13 reason required, -21 discount above the allowed limit, -22 payment does not cover the total or the change is not covered by cash, -23 not enough stock, -24 item cannot be sold (archived, no price, other parish), -25 the return period has passed, -26 more than returnable, -27 payment or refund method not valid, -28 no lines or too many lines, -29 the idempotency key was used with other values, -30 the reference looks like a card number.

## 6. API (Parish service)

| Controller | Right | Actions |
|---|---|---|
| `StoreSaleController` | 120 | GetSales, GetSale, GetSalesSummary, GetSaleOptions, SearchSaleItems, SearchSaleMembers (Read); SaveSale (Read/Write); ExportSales (Read) |
| `StoreSaleSettingController` | 118 | GetSalesSettings (Read), SaveSalesSettings (Read/Write) |
| `StoreReturnController` | 121 | GetReturns, GetReturn, GetSaleForReturn (Read, by sale id or receipt number); SaveReturn (Read/Write); ExportReturns (Read) |
| `StoreSalesReportController` | 122 | GetDailySales, GetItemSales, GetPaymentSummary (Read); ExportDailySales, ExportItemSales, ExportPaymentSummary (Read) |

Writes take an `IdempotencyKey` (letters, digits, `-`, `_`, at most 64), required for SaveSale and SaveReturn. Every outcome sets `StatusCode` and `StatusMessage` from `ParishMessageCatalog` (Title Case). The exports follow the pattern of `StoreInventoryController` (Excel through the shared export helper). The receipt is printed by the frontend from `GetSale`.

## 7. Frontend (`Source/Frontend/parish/src/modules/virtual-store`)

New tabs for the parish office, shown by the right: **Sales** (120: New Sale, Sales History with receipt view and reprint, sales settings, moved to Store Settings on 2026-11-27), **Returns** (121: Returns list, New Return by receipt number), **Reports** (122: Daily Sales, Item Sales, Payment Summary). The Phase A tab layout and the Inventory tab are the pattern.

## 8. Tests

Database cases in `Source/Tests/Database/Parish/virtual-store/db-test-580-sales.sql` (rolled back) and the plan check `db-plan-580-sales.sql` (100,000 sales, rolled back); xUnit tests for every new service, controller action and validator; end-to-end phase `Source/Tests/E2E/Parish/phase-17-store-sales/`.
