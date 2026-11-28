# Virtual Store - test plan and results (phase C, 2026-11-26)

Database `optionccom_parish` on the shared development server (connection string from the Parish API user-secrets; password only through `SQLCMDPASSWORD`).

| Check | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| xUnit: store tests incl. `StoreCommerceAccessTests` (173) | pass; unrelated known failures: `NewsAccessTests` (1) and 4 `Core.Tests` `CommonAppExtensionTests` (pre-existing) |
| `npm run check` in `parish` | pass |
| `db-test-583-orders.sql` | 131 / 131 |
| `db-test-586-security.sql` | 21 / 21 (rolled back) |
| `db-plan-583-orders.sql` | plans checked on the volume of the script |
| `e2e-phase18-store-orders.ps1` | 38 / 38 (phases 15, 16, 17 also pass) |
| Browser, member and office flows | passed after three fixes (see `LOG.md`) |

Not run: `My Returns`, the Cancel Order and Extend Hold dialogs in the browser; the print Back and member panel fixes were not re-checked in the browser; no gateway run of the e2e; the owner's own click-through.

## Phase E, delivery (2026-11-27)

| Check | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| `dotnet test` | Parish API 5701 of 5702 (known `NewsAccessTests`), Parish Application all pass, Core 267 of 271 (known 4) |
| `npm run check` in `parish` | pass |
| `db-test-588-delivery.sql` | 147 Pass, 0 FAIL (plus printed MUST checks, read by eye) |
| `db-plan-588-delivery.sql` | 100,000 orders: queue and filters 31 to 93 ms; expiry job batch of 1000 about 0.7 s (unchanged logic) |
| `db-test-583-orders.sql` / `db-test-586-security.sql` | 131 / 22 |
| `e2e-phase19-store-delivery.ps1` | 41 / 41 since the V5 gaps round (E19-40 delivery report; 40 / 40 before) (phases 15 to 18: 28, 27, 44, 38) |

Known: `db-test-485-virtual-store.sql` fails in `usp_StoreCatalog_Manage` (temp-table column mismatch; reported as pre-existing, not investigated). Not run: the Delivery tab, the cart delivery section and the delivery dialogs in a browser; a gateway run; the two races of script 593 need two connections (checked through their effects only). E19-38 only checks the 409.

## Phase D, online card payment (2026-11-27)

Honest status: what was run is separated from what was not.

| Check | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 2026-11-27 with the Parish API stopped: **0 warnings, 0 errors** (an earlier build used `-p:OutDir=` because a running API locked the folder) |
| xUnit: `Payments.Tests` (9 methods), `StorePayment*` in Parish API and Application | pass (reported by the building session; totals not recorded) |
| xUnit: `Core.Tests` `CommonAppExtensionTests.MapApiHomeSetup_OutsideDevelopmentAndStaging_MapsNothing` | **4 cases fail** (the known 4 of phases C and E): `MapApiHomeSetup` serves "/" and "/scalar" in every environment, the test expects 404 for Live and Pilot. Owner decision, not touched; everything else of `dotnet test` passes (2026-11-27) |
| `npm run check` in `parish` | pass |
| `db-test-594-payment.sql` | after the online-only rework 159/159 (see the entry at the end); earlier 160 cases, re-run 2026-11-27: 160 Pass, 0 FAIL, rolled back, 0 leftovers; regressions 583 (131), 586 (22), 588 (147), 580 (79), 578 (57) pass |
| `db-plan-594-payment.sql` | 100,000 orders, about 93,000 attempts: pages 15 to 110 ms; stress cases above 100 ms are the 365-day report (about 140 ms) and the two jobs. Re-run clean after the online-only rework (see the entry at the end). Earlier note: not re-run on 2026-11-27 (heavy on the shared server) |
| `e2e-phase20-store-payment.ps1` | **run 2026-11-27 against `optionccom_parish` (Fake gateway): 48 of 48** (49 of 49 since the V5 gaps round: new E20-50 export payments) (E20-01 to E20-49, E20-23 and E20-25 not used; E20-99 cleanup 0 rows left). It found and fixed one bug (a cash refund of an online-paid sale answered 500, now 422 -52; see `LOG.md`). The refund cap -51 on a partly refunded payment is covered only by the database test |
| Browser: Phase D screens (2026-11-27, in-app browser, Fake gateway, signed callback by script) | **passed** for the member payment choice, Place Order And Pay, return page (waiting, Payment Received, Payment Not Completed, Try Again), My Orders and member dialog, office Payments tab, payment detail, Payment Settings (now in Store Settings), order dialog payment block, Cancel Order of a paid order (refunded). **Not checked**: Payment Report tab, return and Mark Refund Done dialogs, Request Refund dialog, phone layout, dark theme, owner click-through. Four fixes (return page hint, Try Again hidden while polling, Refund To Card alert, duplicate required note) typechecked and built, not re-checked in the browser. Details: `LOG.md` |
| Browser: Store Settings tab with four sub-tabs (2026-11-27) | **not checked** (`npm run check` passes). To check: each sub-tab loads and saves with the right (118 or 126); Orders shows only the Order Queue; Sales and Payments show no settings sub-tab; a role with 126 Read but not 118 Read sees the tab (expected: Online Payment) |

E2E re-run 2026-11-27 after scripts 594 to 598 (superseded: phases 17 to 20 are now 44, 40, 43, 49 and 17 to 19 start their own API, see 'Test rework online-only'): phase 15 28/28, 16 27/27, 17 44/44, 18 38/38, 19 40/40, 20 48/48 (15 to 19 need the Parish API on http://localhost:5084 and the connection string in user-secrets or `ConnectionStrings__ConnString`; 20 starts its own API and reads the Development appsettings). Phase 16 now re-applies 594 to 598 after 578; E19-07 expects 'This Payment Option Is Not Available. Please Choose Online Payment.' for -45. No e2e user or diocese is left in the database.

Not run: the browser re-check of the four UX fixes; any call to a real MattMoney or a sandbox (none exists in the code); `db-plan-594-payment.sql` (run clean later the same day); the dry run of the changed go-live script `003_dbo_ClearChurchData.sql`.

V5 gaps round 2026-11-27 (packing slip, ExportPayments, delivery report, script 599): Parish.Application.Tests 2,745 and Parish.API.Tests 5,830 pass (new: StorePaymentOfficeServiceTests 3 export tests, StorePaymentOfficeControllerTests, StoreDeliveryServiceTests 3 report tests, StoreDeliveryControllerTests 'Class_DeclaresOnlyTheThirteenActions', StoreDeliveryValidatorTests report range). E2E phase 19 now 41/41 (new E19-40 delivery report: totals, zones add up, reader 200, member and no-right 403, bad range 400, other parish 0, far future 0), phase 20 now 49/49 (new E20-50 export payments); phases 15 to 18 not re-run (nothing they cover changed). The e2e found a bug, fixed: the report's default last day was the parish-local today (Pacific/Honolulu = the day before the UTC day) and missed today's orders; it is now the UTC today. Build 0 warnings 0 errors, built to an output folder outside the repo (a debug session held the API output): re-run the plain `--no-incremental` build with the APIs stopped. `npm run check` in parish passes. NOT browser-checked: packing slip page, Export To Excel button, Delivery Report tab, the four earlier UX fixes. NOT run: the plan check of script 599 at 100,000 orders.

Price fix 2026-11-27 (item form always shows and sends the price, Price column in Items and Recently Updated Items, Categories sorted by Display Order): `npm run check` passes in `parish`. NOT browser-checked; to check: with Show Prices = No add an item with a price, see it in New Sale, and see 'No Price' for an item without one.

Detail dialogs redesign 2026-11-27 (frontend only, shared components): `npm run check` passes in `parish`. NOT browser-checked. To check, open each dialog with real data and look at the layout, the totals cards and the footer: Order Details (strip, Payment Method, Order Items, Subtotal/Tax/Delivery Fee/Total, History, footer buttons in one row), My Order (member), Delivery Details (strip, Deliver To, Shipment, Order Items, totals, History), Sale Receipt (Items Sold, Subtotal/Discount/Tax/Total, Payments, Returns), Return Details (facts, Refund, Items Returned) and Payment Details (Refunds, Gateway Events, History); History shows no doubled title.

Online-only screens 2026-11-27 (frontend only; the API and database are unchanged): `npm run check` passes in `parish`. NOT browser-checked. To check: (1) My Cart with online payment on: only the payment note and Place Order And Pay, no radio group, hold time shown; (2) My Cart with online payment off or not ready: the warning Ordering Is Not Available Yet and Place Order And Pay disabled; (3) Add To Cart on the Shop cards and the My Cart tab hidden when online payment is off (or ordering is off); (4) Store Settings > Online Payment without Allow Pay At Pickup, and Orders And Delivery without Allow Cash Or Check On Delivery, both still save; (5) the member notes in the banner, the info panel and the item details: Online Ordering Not Available Yet, Order Online And Collect, Order Online, Collect Or Delivery; (6) an older order paid at hand-over shows Pay In Person and cannot be completed from the screen (superseded by the check below); (7) a delivery order needs online payment.

Complete Order takes no payment (2026-11-27, frontend only; `npm run check` passes in `parish`): browser check NOT done. To check: (1) Complete Order on a paid-online order: no payment form, the alert Payment Received, optional note, the order completes; (2) Complete Order on an order not paid online: the alert Payment Not Received and the button disabled; (3) Mark Delivered on a delivery order: same dialog, no payment form; (4) a return offers only the Card refund method; (5) Reports > Payment Summary shows the Card row only; (6) the order detail has no Extend Hold button and no extend dialog.

No counter selling (2026-11-27, frontend only, `npm run check` passes): browser check NOT done. To check: the Receipts tab opens on the receipt list (no sub-tabs, no New Sale); Store Settings > Sales has no Staff Maximum Discount field and still saves; Returns still finds a receipt by number.

Validation review fixes 2026-11-27. Done: Parish.API.Tests 5,830 and Application.Tests 2,745 pass with 0 warnings; script 600 run twice on optionccom_parish; `npm run check` passes in `parish`. The e2e scripts of phases 18 to 20 and the database scripts db-test-594 / db-plan-594 that assumed payment at hand-over: DONE (see 'Test rework online-only' below).

Test rework online-only (2026-11-27, `LOG.md` '[Test rework online-only]'): DONE. e2e phase 17 44/44, 18 40/40, 19 43/43, 20 49/49. Database tests: db-test-594 159/159, 588 146/146, 583 130/130, 580 79/79, 586 22/22, 485 46/46, 578 57/57 all pass; db-plan 583, 588 and 594 run clean. Phases 17, 18 and 19 now build the Parish API into a temp folder and start their own on a free port (Fake provider, random secrets; flags `-ApiOutput` and `-Port` replace `-BaseUrl`; no API on 5084 needed) and stop only their own process, like phase 20. Run the database scripts one at a time (the expiry job of one run works on every parish). Orders start Awaiting Payment (12) and are paid with a signed callback. The counts in the older rows above are from earlier runs. Open findings (a) to (g): `SUMMARY.md`. NOT checked in a browser: Complete Order notes limit and the Free Above message.
