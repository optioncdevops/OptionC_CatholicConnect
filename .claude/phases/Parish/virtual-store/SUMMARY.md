# Virtual Store - summary (state Testing)

Built: inventory ledger (A), physical sales, returns and reports (B), member shopping with reserve-and-collect orders (C). Scripts 578 to 587; next free 588. 59 endpoints in phases A to C (17 + 21 + 21); feature rights 118 to 124.

## Open items (owner decisions, recorded, not changed)

1. The office free-text order notes and cancel reason are shown to the member.
2. Read Only on Store Orders (123) can open an order (member phone and e-mail) and export orders.
3. A Release vs Complete Order deadlock is possible; it self-recovers.
4. `Params.StoreOrder` grouping and one procedure per feature are proposed accepted deviations.
5. Settled 2026-11-27: `003_dbo_ClearChurchData.sql` finds the store tables by foreign key and now sets `StoreLedgerPurge`; the change was not run (dry run on a copy before go-live, see below).
6. Settled 2026-11-26: the staff dashboard strip and the item details banner follow the Ordering Enabled setting (reserve and collect vs in person only; replaced 2026-11-27 by the online-only wording, see the last section).
7. Phases D (online payment) and E (delivery) are built since: see the sections below.
8. Nothing is committed; commit the store files apart from the other in-flight Parish changes.

## Phase E (delivery), 2026-11-27

Built: scripts 588 to 593, `StoreDeliveryController` (right 125), the Delivery tab, Pickup or Delivery in the cart. State Testing. Next free script 594 at that time (now 600, see the last section).

Open items for the owner: a Packed delivery order expires like a pickup order; Return To Parish with a non-damaged item over 99,999 stock is stuck; zone answers carry no currency; the delivery detail shows no cancel reason; the Return To Parish dialog has no autoFocus (needs a shared `FormCheckboxGroup` change in six apps); `Params` names repeated per controller should move to `Params.Common`; the unsaved-changes guard is missing module-wide; `db-test-485-virtual-store.sql` fails (pre-existing); the browser check of the delivery screens; phase D still waits for the payment provider.

## Phase D (online card payment), 2026-11-27

Built: scripts 594 to 598 (six payment tables, order status 12, right 126), the shared project `CatholicConnect.Payments` (Fake default, MattMoney), `StorePaymentOffice` (9), `StorePaymentCallback` (1) and three `StoreShop` actions (13 endpoints), the payment job, the member and office screens. State Testing. Next free script 599 at that time (now 600). Detail: `Doc/Backend/VirtualStorePhaseD.md` sections 16 to 18.

Settled on 2026-11-27 (integration clean-up, `LOG.md`): the e2e phases 15 to 20 pass (28, 27, 44, 38, 40, 48; `phase-20` found and fixed a bug: `StoreReturnService` now maps refusals with `StoreOrderService.MapRefusal`); `db-test-594-payment.sql` 160 Pass, 0 FAIL; the plain `dotnet build --no-incremental` gives 0 warnings and 0 errors and `dotnet test` passes except item 3; `e2e-phase16-inventory.ps1` re-applies 594 to 598 after 578 (hazard closed); the callback 400 wording is a documentation fix (the validator's 'The Callback Values Are Not Valid.' is in the `errors` list, the top-level `statusMessage` of every FluentValidation 400 is 'Invalid Request.').

Open items for the owner: (1) the screens were checked in a browser on 2026-11-27 (main member and office flows, see `TEST.md`); the four small fixes from it are only typechecked and built, not re-checked in the browser, and the Payment Report tab, refund dialogs, phone layout, dark theme and owner click-through were not checked; `db-plan-594-payment.sql` (100,000 orders) was re-run clean later the same day (see 'Test rework online-only'); (2) MattMoney was not read: refund call (until then every refund is Manual Pending), status inquiry, event id, amount and timestamp in callbacks, sandbox, reference format and a Parish product with its callback URL are assumptions; no real money has moved and Live needs `StorePayment__Provider=MattMoney` and its secrets in the environment; (3) the Core test `MapApiHomeSetup_OutsideDevelopmentAndStaging_MapsNothing` (4 cases) fails because `MapApiHomeSetup` now serves "/" and "/scalar" in every environment: change the test or restrict the code (not touched); (4) the go-live script `1.GoLiveScript/003_dbo_ClearChurchData.sql` now sets `StoreLedgerPurge` (the store ledger tables' triggers refuse a delete without it; the gap existed for phases A to E and would have made the clear fail and roll back once store data existed; the payment tables are found by foreign key at run time, no list); that change was NOT run (destructive): run its dry run (`@DryRun = 1`) on a copy before go-live; (5) optional step D9, moving Donor onto `CatholicConnect.Payments`; (6) nothing is committed.

## V5 gaps closed, 2026-11-27

Built: packing slip (frontend only, `/store-packing-slip-print`, button in the order dialog), `StorePaymentOffice/ExportPayments` (right 126, Excel), delivery report (script 599 `usp_StoreDelivery_Report`, `StoreDelivery/GetDeliveryReport`, sub-tab Delivery Report). Parish +2 endpoints (StorePaymentOffice 10, StoreDelivery 13). Next free script **600**. Tests: Application 2,745, API 5,830; e2e phase 19 41/41, phase 20 49/49. Found by the e2e and fixed: the report's default last day is the UTC today, not the parish-local day.

Open: not browser-checked (packing slip, Export To Excel, Delivery Report tab, the four earlier UX fixes); the plan check of script 599 at 100,000 orders not run; the plain `--no-incremental` build to re-run with the APIs stopped. Left by decision (provider or optional): `CancelPaymentAttempt`, the status-inquiry poll of stale attempts, `RegisterPaymentAccount` and the provider settings push (MattMoney contract unconfirmed); saved cards and gift cards are out of scope.

## Detail dialogs redesign, 2026-11-27

Frontend only (parish app, module virtual-store, shared components only, `npm run check` passes, not browser-checked; no shared file, API or database change), owner mockup of Order Details. New partials `OrderSectionCard`, `OrderSummaryStrip`, `OrderTotalsCards` used by the Order, My Order, Delivery, Sale Receipt, Return and Payment dialogs. Detail: `.claude/architecture/Parish/pages.md`. Open (shared-component changes in all apps, F-15): the icon tile in the dialog header (`Modal` takes a text title only) and a green Total card (`StatCard` has no success tone); the shared `Modal` and `StatCard` already differ between the apps.

## Price fix, 2026-11-27

Store Settings tab (2026-11-27, frontend only, `npm run check` passes, not browser-checked): all settings are sub-tabs of Store Settings (Store, Orders And Delivery, Sales, Online Payment; rights unchanged: 118, and 126 for Online Payment). Orders is the Order Queue alone; Sales and Payments lost their settings sub-tabs. Detail: `.claude/architecture/Parish/pages.md`.

Frontend only: the item form, the Items grid and the dashboard now always show the price (an unconfigured store could not price items, so New Sale had nothing to pick); Show Prices only controls what members see. Categories open sorted by Display Order. Open: not browser-checked; `ImagePreview` placeholder height (shared, F-15); optional price column in the Inventory grids; a hint in the New Sale picker for an item without a price.

## Online-only screens, 2026-11-27

Owner decision: no physical orders, members pay online by card only. Frontend only (parish app, module virtual-store, `npm run check` passes, not browser-checked); API and database unchanged at that time (since the validation review fixes the server is online-only: PaymentMode 2 only; dated note). The cart offers only Pay Online Now and shows Ordering Is Not Available Yet while online payment is off; Add To Cart and My Cart need ordering and online payment; the member notes read Online Ordering Not Available Yet / Order Online And Collect / Order Online, Collect Or Delivery; the switches Allow Pay At Pickup and Allow Cash Or Check On Delivery were removed from the screens (saved as off); an older hand-over order is labelled Pay In Person. Detail: `.claude/architecture/Parish/pages.md`.

Counter selling: DONE on the screens (see below). Complete Order payment form: DONE on the screens (see 'Complete Order takes no payment'). DONE later the same day: the server-side rule that refuses an order without online payment (PaymentMode 2 only, Card refund only; script 600). Extend Hold can no longer succeed (finding (b) below).

## Complete Order takes no payment, 2026-11-27

Owner decision: the member pays online by card; the office checks the order and the payment, prepares it and hands it over (pickup or delivery); nothing is paid at hand-over. Frontend only (parish app, module virtual-store, `npm run check` passes, not browser-checked); API and database unchanged at that time (dated note; since the validation review fixes the API refuses a payment at hand-over and a refund by Cash, Check or Other with 400, and Extend Hold can no longer succeed). `OrderCompleteModal` (Complete Order, Mark Delivered) has no payment form: a paid-online order is confirmed with an optional note ('Payment Received'); an unpaid-online order shows 'Payment Not Received' with the button disabled (an older hand-over order cannot be completed from the screen; cancel it). The return form offers only Card; the Payment Summary shows the Card row only; the Extend Hold button and dialog were removed with their code (`OrderExtendModal`, `useExtendOrder`, `extendOrder`, `storeOrderExtendSchema`); the dead code of the old payment form was deleted. Detail: `.claude/architecture/Parish/pages.md`, paragraph 'Complete Order takes no payment'.

## No counter selling, 2026-11-27

Owner decision: no walk-in selling. Frontend only (parish app, module virtual-store, `npm run check` passes, not browser-checked); API and database unchanged and still support New Sale. The staff tab Sales is now Receipts (tab id `tabStoreReceipts`, right 120): the receipt list only. `NewSaleForm` and the client code only it used were deleted; the Staff Maximum Discount field is gone from the Sales section of Store Settings (value kept). Returns, Reports and My Receipts still use the receipts. Open: unused form-only leftovers (`StoreSaleFormValues`, `StoreSaleLineFormValues`, `STORE_DISCOUNT_TYPE`...). Detail: `.claude/architecture/Parish/pages.md`, paragraph 'No counter selling'.

## Validation review fixes, 2026-11-27

Six fixes after the validation-consistency review: the server is online-only (PaymentMode 2, Card refund, PayAtHandoverNotAvailable; script 600 applied twice), status filter 12, Complete Order notes 250, Free Above above 0, zone in use counts status 12, bulk key 53. Parish.API.Tests 5,830 and Application.Tests 2,745 pass, `npm run check` passes. Open: counter sale `SaveSale` and the Complete Order payment form accept methods 1 to 4 in the validators (later: the payment forms follow the online-only rules and the return refund is Card only; the counter-sale refund guard is open finding (e) below); the e2e phases 18 to 20 and db-test-594 / db-plan-594 are reworked and pass (DONE, see 'Test rework online-only'); smaller findings (message wording, Update Quantity reason 100 vs 250, receipt prefix preview, report dates, refund retry key, 413 for a big callback, status 12 in OpenCount). Detail: LOG '[Validation review fixes]'.

## Test rework online-only, 2026-11-27

DONE: the e2e and database test scripts that assumed payment at hand-over. e2e phase 17 44/44, 18 40/40, 19 43/43, 20 49/49; db-test-594 159, 588 146, 583 130, 580 79, 586 22, 485 46, 578 57 all pass; db-plan 583, 588 and 594 run clean. Phases 17 to 19 start their own API (flags `-ApiOutput`, `-Port`). Run the database scripts one at a time. Detail: `LOG.md` '[Test rework online-only]', `TEST.md`.

Open findings of the rework (none fixed, no code changed):
- (a) `usp_StoreShop_Manage` 5 still accepts payment mode 1 for a delivery order when AllowCashOnDelivery is 1 (only the validators refuse it).
- (b) Extend Hold (`usp_StoreOrder_Manage` 7) can no longer succeed: dead code.
- (c) An order awaiting payment shows on no office card (New and Open count 0).
- (d) A paid order whose ExpiresAt is forced into the past is still cancelled by the expiry job (not reachable in normal use).
- (e) `usp_StoreSale_Manage` 7 accepts refund methods 1 to 4 for a counter sale, so the API validator is the only guard; a cash counter sale can only be refunded by Card, which makes the card line of the Payment Summary negative.
- (f) A deadlock (1205) in SaveDeliveryZone gave a 500 on 2 of 5 phase 19 runs while other scripts ran on the same database (UPDLOCK HOLDLOCK on StoreDeliveryZone by ParishId): retry on 1205 or a narrower lock.
- (g) A payment form sent for a paid order on Delivered answers 409 with the text of a reused submission key, which is misleading.
