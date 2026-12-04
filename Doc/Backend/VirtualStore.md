# Virtual Store (Parish portal)

> **Superseded in scope (2026-11-26):** the owner's v5 document turns the store into a full store (inventory ledger, physical sales, member cart and orders, online payment, delivery). This file describes what is built (the information-only catalogue); the analysis of v5, the corrected scope and the phases are in `Doc/Backend/VirtualStoreV5.md`.

> **Status (2026-11-25):** built, reworked to the owner's two mockups and **tested end to end**. Scripts `485_Parish_VirtualStore.sql`, `486_Parish_VirtualStore_Overview.sql` (the dashboard figures, the member sort Newest and the item code on the member cards) and `488_Parish_VirtualStore_CategorySort.sql` (a fix found by the end-to-end test) are applied to the development database, each run twice. Checks: 44 of 44 database cases (485), the 486 and 488 check scripts run and rolled back, **28 of 28 end-to-end cases** (`Source/Tests/E2E/Parish/phase-15-virtual-store/e2e-phase15-virtual-store.ps1`, against a Parish API started from the current source, with cleanup proof of 0 rows and 0 files), and a **browser check** (Chromium driven by Playwright: the Admin dashboard and tabs, the Add Item and Store Settings pages, the Member catalogue, search, chips, badges and item details; 21 steps). The API builds with 0 warnings and the Parish unit tests pass (4,959 API, 2,337 Application); the frontend passes `npm run check`. **Not verified:** the 100,000-row plan check (`db-plan-485-virtual-store.sql` is not run), photo upload from the browser form (the e2e script covers the upload API), the Announce button into the announcement form, and the pages on a phone width. The detailed notes are in `.claude/architecture/Parish/{backend,database,endpoints,objects,pages,tests}.md` and `Doc/Frontend/MENUS.md`.

## 1. Purpose

The Virtual Store is an information-only catalogue of the religious items a parish store has and how many are available. A family can check it online before visiting the parish office; the parish office keeps it up to date. Members also see the store's hours, contact and the note "Items Are Available For Purchase In Person At The Parish Store Only."

Not included: cart, order, reservation, checkout, payment, delivery. Prices are optional for the catalogue, but an item needs a price to be sold or ordered; staff always see and set prices, members see them only when the parish turns on Show Prices.

## 2. Who uses it

| Parish role | Right on Virtual Store (117) | Right on Store Settings (118) | What the role does |
|---|---|---|---|
| Admin (1) | Read/Write | Read/Write | Everything, including the store settings |
| Pastor (6), Staff (7) | Read/Write | none | Manage categories and items, publish, update quantity |
| Associate Pastor (11), Assistant Pastor (12), Member (10) | Read Only | none | View the catalogue |
| Diocese and Acutis portals | none | none | Not used |

These are the default rights seeded by the script; a parish changes them on its User Rights page. A parish sees only its own data (the parish comes from the signed-in user). Only signed-in users see the store. Notes For Office and unpublished or archived items are never returned to a Read Only role.

## 3. Where it is

- **Menu:** one link **Virtual Store** (`/virtual-store`, feature 117) in the Administration section of the Parish menu; **Store Settings** (118) is a rights row under it, opened from the Quick Actions of the dashboard as the page `/store-settings`.
- **Tables** (schema `Parish`, database `optionccom_parish`): `StoreUnit`, `StoreCategory`, `StoreItem`, `StoreItemImage`, `StoreSetting`, `StoreHour`, `StoreItemLog`.
- **API** (Parish service, 32 endpoints): StoreCategory 6, StoreItem 18 (including photo, history, Announce text, print, export and the dashboard figures `GetStoreItemOverview`), StoreCatalog 6 (the member page), StoreSetting 2.
- **Frontend:** `Source/Frontend/parish/src/modules/virtual-store`. One route serves every role: a Read/Write role sees the header with an Add Item button and the tabs Virtual Store (the dashboard), Items, Category and Master Stock Update; a Read Only role sees the member catalogue.

## 4. Fields

### Store Settings (one per parish, Admin)
Store Enabled (default No), Store Name, About The Store, Location, Map Link, Contact Phone, Contact Email, Opening Hours (per weekday), Temporary Notice with optional dates, Currency, Show Prices, Show Quantity To Members, Stale After (Days).

### Category
Category Name (unique in the parish), Description, Display Order, In Use (No hides the category and its items from members), audit columns.

### Item
Category, Item Name, Item Code, Short Description, Full Description, Photos (up to 5, one Main; JPEG or PNG, 2 MB), Quantity Available, Unit, Low Stock Level, Price and Price Note (always on the staff form; members see the price only when Show Prices is on; an item without a price cannot be sold or ordered), Featured, New Until, Publish Status (Draft, Published, Unpublished, Archived), Notes For Office (Read/Write roles only), Quantity Updated On, audit columns.

**Availability** is computed on the server from the quantity: Out Of Stock at 0, Low Stock at or below the Low Stock Level, otherwise Available.

## 5. What each role sees and does

- **Members:** the Parish Store banner (store name and about text, the temporary notice), category chips with the number of published items (All Items first), the search ("Search items by name, code or keyword..."), Sort By (Newest is the default, then Name, Recently Updated, Featured First), a grid or list toggle, the Featured and New Arrivals strips, cards (photo, status, name, item code, price when shown, quantity, View Details, 24 a page), Item Details with a photo gallery, and on the right Our Parish Store (hours, location, contact, e-mail) and the Purchase In Person Only note. The exact quantity shows only when Show Quantity To Members is on.
- **Staff, tab Virtual Store (the dashboard):** six count cards (Total Items, Published, Available, Low Stock, Out Of Stock, Draft), the store strip (name, location, hours, the in-person note), Quick Actions (Add New Item, Manage Items, Manage Categories, Update Stock (Bulk), Publish / Unpublish, Store Settings for a role with a right on 118), Items By Availability (donut with legend), Items By Category (bars) and the ten Recently Updated Items with a row menu and View All.
- **Staff, the other tabs:** Items (filters, Add and Edit with Save and Save And Publish, Update Quantity with a reason, Publish, Unpublish, Archive, Restore, bulk actions, a History panel of the last 20 changes, an Announce button that opens the existing announcement form with the title and text filled in, Print and Export To Excel), Category (list, add, edit) and Master Stock Update (the quantity grid of a page of 50 items with one reason, saved together).

## 6. Rules

1. Quantity is a whole number, never negative.
2. Item names are unique within category and parish; item codes within the parish.
3. Delete only for a Draft that was never published; everything else is archived.
4. If two users change the same item, the second save is refused (rowversion).
5. Members receive only published items of an enabled store in their own parish, in an In Use category.
6. Every quantity and publish change is written to the history table.
7. The server checks the right on every action; a staff read needs Read/Write (`FeatureAccessAttribute.WriteRequired`).
8. Every list is paged, sorted and searched in SQL.

## 7. Not built

Track Quantity and Coming Soon, scheduled publish, subcategories and category images, variants with separate stock, Excel import of items, automatic notifications, view analytics. The Announce button passes the title and text only (the announcement form has no image field).

## 8. Open

1. Restart the owner's Parish API (it still runs the code from before this work: the store endpoints and the fix to the Map Link message are only in the build started for the test), sign out and in, and click through the pages once on a real device. Run `db-plan-485-virtual-store.sql` (100,000 rows, rolled back) when the shared database can take the load.
2. The script numbers 485 to 487 are also used by other files on `origin/rea_diocese`; decide the order of application on merge (next free number 489).
3. Observed, not changed: the history of another parish's item answers 200 with no rows (the other actions answer 404); `GetStoreItem` and `GetCatalogItem` return `mainImageId` as null (the pages use `images`); the shared `Form` keys sections inside `Show` by position, so two such sections in one form clash (the item form uses explicit keys).
4. Client decisions still open: whether prices are used at all (Show Prices defaults to No), whether Associate and Assistant Pastors may see office notes (today: no), exact quantity or status only (setting, default exact).

## Phase A built (2026-11-26)
The inventory ledger and the new navigation are built and verified: scripts 578 and 579, `StoreInventoryController` (17 actions; 18 since 2026-12-03 with `SaveBulkStockIn`, script 690), the Inventory tab, tests and e2e phases 15 and 16. See `.claude/architecture/Parish/endpoints.md`.


## Phase B built (2026-11-26)
Physical sales, returns and refunds and the sales reports are built and verified: scripts 580 (tables, triggers, features 120 to 122), 581 (`usp_StoreStock_Post` types 6 Sale and 7 Return) and 582 (`usp_StoreSale_Manage`, ActionIds 1 to 15); four controllers with 21 actions (`StoreSale`, `StoreSaleSetting`, `StoreReturn`, `StoreSalesReport`); the tabs Sales, Returns and Reports and the receipt print page; e2e phase 17. Contract: `Doc/Backend/VirtualStorePhaseB.md`. Next free script number: 583. See `.claude/architecture/Parish/endpoints.md`.
