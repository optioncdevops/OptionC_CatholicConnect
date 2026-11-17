# Phase 8 - Event Donations and In-kind Items (Event side)

State: Built, pending test (design 2026-11-17; database, backend, frontend and the end-to-end script written 2026-11-17, owner click-through Not Run) | Depends on: 2 (**no longer on Donor phase 2**, see P8-1) | Scope: the donations (cash, cheque, card) and the in-kind gift items with their donor gifts that an event organiser records and sees | Items: 12 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Started on 2026-11-17 on the **owner decision of 2026-11-17: Event phase 8 uses its own tables in the `Event` schema. It does not depend on Donor phase 2 and reads and writes no Donor table; Donor stays a separate system.** The earlier plan (the Event screens on the tables that Donor phase 2 creates) is withdrawn; `PHASES.md`, the dependency table, the build order and the Donor notes were changed with this file. The legacy pages and API were read again from `Inventory/B_event_support_modules.md` section 2.6, section 3 (procedures 9 and 10), the defect 17 and the open questions 6 and 7. The procedure bodies are not available (open question 1 of the inventory); every rule that lived only in SQL is re-specified from the callers and recorded as a decision P8-n (defaults, owner to confirm). Module decisions in force: EV1 (the parish is the tenant), EV6 (no payment gateway: the donations are manual entries), EV13 (start empty).

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-B.53 | MVC page Donations `/view-donation`: grid and add/edit modal (cash, cheque, card). | Build | Migrated (API); page In Progress | `/donations`: summary header, paged table, add / edit dialog, delete |
| E-B.56 | MVC page In Kind Gifts `/add-inkind-item`: item grid, add/edit modal, donor details modal, activate/deactivate. | Build | Migrated (API); page In Progress | `/in-kind-gifts`: item table, add / edit dialog, activate / deactivate, donor gifts dialog |
| E-B.58 | API `get-ems-donation` `[EMS].[DonationsDetails]` 1. | Build | Migrated | `Donation/GetDonations` (paged, sorted, searched in SQL) |
| E-B.59 | API `get-ems-donation-details` 5. | Build | Migrated | `Donation/GetDonationById` (`id=0` = blank form with the payment types) |
| E-B.60 | API `save-ems-donation` 2 (type field mismatch). | Build | Migrated | `Donation/SaveDonation`, `UpdateDonation`; the payment type is saved (defect 17 fixed) |
| E-B.61 | API `delete-ems-donation` 3. | Build | Migrated | `Donation/DeleteDonation` |
| E-B.62 | API `get-event-donation-inkind-items` `[EMS].[DonationInKindItems]` 1. | Build | Migrated | `InKindItem/GetInKindItems` (bounded list, received quantity computed) |
| E-B.63 | API `get-donation-item-by-id` 5. | Build | Migrated | `InKindItem/GetInKindItemById` |
| E-B.64 | API `save-donation-item` 2. | Build | Migrated | `InKindItem/SaveInKindItem`, `UpdateInKindItem` |
| E-B.65 | API `get-donation-inkinddetails-byid` 6 (donor gifts). | Build | Migrated | `InKindItem/GetInKindGifts` (paged) and the gift add / edit / delete (P8-8) |
| E-B.66 | API `delete-donation-item` 3. | Build | Migrated | `InKindItem/DeleteInKindItem` |
| E-B.67 | API `deactivate-donation-inkind-detailsById` 7. | Build | Migrated | `InKindItem/SetInKindItemActive` |

Not rebuilt (rows of the mapping, outside the 12): E-B.54 `/add-donation` static mock, E-B.55 `/view-inkind-item` defective copy, E-B.57 `GetDonation` stub (all `Dropped`, dead code).

## 2. Design

### 2.1 Decisions (defaults in force until the owner changes them)

| Id | Decision | Why |
|---|---|---|
| P8-1 | **Own tables, no Donor dependency** (owner decision 2026-11-17): `Event.Donation`, `Event.InKindItem`, `Event.InKindGift` in the `Event` schema (rule 0.25), created by script 117 (and 118 for `optionccom_ed`). Nothing of the Donor service (its tables, procedures, endpoints, database) is read or written; the Donor service stays a separate system with its own donation tables. A later bridge between the two (for example donor pledges showing as gifts) is a separate owner decision (open item D1) | owner decision |
| P8-2 | The existing menu features are used: 13 **Donations** (`/donations`) and 14 **In-Kind Gifts** (`/in-kind-gifts`) (script 078, rights as there; on `optionccom_ed` through 104 and 106: Read/Write or Deny). No new feature. A GET needs Read, every other verb Read/Write | legacy menu; nothing to add |
| P8-3 | Donations, in-kind items and gifts belong to **one event of the token's parish** (an event of another parish or a deleted event is 404; a row of another event 404). Every write is refused for a Completed event (-6) and when the event's own switch is off (-9): the **Donation** switch for donations, the **In-Kind Gifts** switch for items and gifts (the switches `DonationEnabled`, `InKindGiftsEnabled` of Event Settings, script 083, as phase 7 does for Budget and Checklist). Reads are always allowed; the lists return `isCompleted` and `isModuleEnabled` | legacy `EventSettings` flags `Donation`, `InKind`; legacy defect 1 (no scope check) fixed |
| P8-4 | **Donation** (the legacy "Income/Donation"): donor name 1 to 100 (legacy 50: too short for a full name), amount 0.01 to 99,999,999.99 with at most 2 decimals (`decimal(18,2)`, currency = the event's `CurrencyCode`; the legacy field accepted digits only, no cents: defect 17), payment type = a row of the parish's Support Data node 6 **Payment Type** (Cash, Cheque, Credit Card, Online seeded; -2 when not of the parish), required (this **replaces the three hard-coded radios** and fixes the type that was lost by the `Type` / `DonationType` name mismatch: defect 17), donation date required, a date (the legacy stored text `MM/dd/yyyy`: defect 17) and **not in the future** in the event's time zone (-5). No duplicate check (the legacy procedure code for it was never used). Edit and delete are built (the legacy grid had its action column commented out). Hard delete: nothing refers to a donation | legacy modal and defect 17 |
| P8-5 | **Donation list**: paged, sorted and searched in SQL (backend 0.28): `sortBy` `date` (default, newest first), `name`, `amount`; search = prefix of the donor name; the header carries the event, the Completed flag, the switch, the currency and the **total amount** of the event's donations (the legacy list had no total). The payment type column shows the lookup name | legacy grid (Name, Date, Type, Amount) |
| P8-6 | **In-kind item**: item name 1 to 50, unique among the event's items in any letter case (-1, the legacy "1 = exists"), required quantity 0 to 99,999 (the legacy limit of 5 digits; 0 means "no fixed target" and the page shows "-" as the legacy did), active flag (new items are active). At most 200 items per event (-8): the list is returned whole (bounded, rule 0.28.2), by name, with the counts. Computed on the server, never sent: `ReceivedQuantity` (sum of the item's gifts) and `GiftCount` | legacy grid (the legacy had no paging and no limit) |
| P8-7 | **Activate / deactivate** (legacy `deactivate-donation-inkind-detailsById?ItemID&Type`, its `Type` 1 deactivate / 0 activate becomes the boolean `isActive`): an inactive item takes **no new gifts** (-28) and stays in the list; existing gifts stay; edits and deleting its gifts remain possible. The toggle is a write: Completed and the switch apply | legacy confirm texts; the legacy meaning of "inactive" was not documented, this is the smallest useful one |
| P8-8 | **Donor gifts** (E-B.65, the legacy "View In Kind Gifts" modal: name, role, quantity, date): the legacy read them from the Donor module's commitments. Without that link the gifts are **recorded by the organiser** on the In-Kind Gifts page: donor name 1 to 100, role 0 to 50 (free text, optional, the legacy "Role" column), quantity 1 to 99,999, gift date required and not in the future (-5). Add (-28 for an inactive item), edit (name, role, quantity, date; not the item) and delete are built; the list of an item is paged, sorted (`date` newest first default, `name`, `quantity`) and searched (prefix of the donor name) in SQL. The received quantity of the item list is the sum of these gifts | owner decision P8-1; legacy modal fields |
| P8-9 | **Delete an item** is refused while it has gifts (-4 "in use", 409): deactivate it instead. An item with no gifts is hard-deleted. The legacy procedure body is not available; this avoids losing the records of who gave what | safest default |
| P8-10 | The sponsors of phase 3 with an in-kind donation (`Event.Sponsor` DonationType 2: item name and count) are **not** copied into the item list: the legacy link (`SponsorsId` column) was inferred, never verified (inventory question 6). The sponsors page keeps its own item name and count. Open item D2 | unverified legacy link |
| P8-11 | The legacy budget card "Fund Raised" (donation income) that phase 7 left for this phase (P7-3) is **not** added here: it needs a change of `Event.usp_Budget_Manage` and of the Budgets page of phase 7. The total of the donations is on the Donations page header (P8-5). Open item D3 (recommended: add `totalDonations` to the budget list header after the owner confirms) | keeps phase 7 untouched while its end-to-end script is being run |
| P8-12 | No payment gateway: a donation is a manual record (EV6, inventory 2.6 "no payment gateway in part B"); a "paid by card" donation is only a label. The online donation of a participant is the Donor service's and phase 5's concern | legacy |
| P8-13 | Money and dates cross the API as in phase 7: numbers with two decimals; dates `yyyy-MM-dd`; "today" for the not-in-the-future rule is the event's time zone, returned in the header as `today` | phase 7 |

### 2.2 Database (schema `Event`, rule 0.25; scripts 117 and 118)

- **`117_Event_Donation.sql`** (database `optionccom_parish`): `Event.Donation` (Id, EventId FK `dbo.Event`, Name nvarchar(100), PaymentTypeId FK `Event.SupportData`, Amount decimal(18,2) `CK_Donation_Amount` 0.01 to 99,999,999.99, DonationDate date, audit columns; `IX_Donation_EventId_DonationDate` (EventId, DonationDate DESC, Id DESC) INCLUDE (Name, PaymentTypeId, Amount): the default list and the totals, `IX_Donation_EventId_Name` (EventId, Name, Id) INCLUDE (PaymentTypeId, Amount, DonationDate): the name sort and search, `IX_Donation_EventId_Amount` (EventId, Amount, Id) INCLUDE (Name, PaymentTypeId, DonationDate): the amount sort, `IX_Donation_PaymentTypeId` (the foreign key)). `Event.InKindItem` (Id, EventId FK, Name nvarchar(50), RequiredQuantity int `CK` 0 to 99,999, IsActive bit, audit columns; `UX_InKindItem_EventId_Name` (EventId, Name) INCLUDE (RequiredQuantity, IsActive): the unique name and the list). `Event.InKindGift` (Id, ItemId FK `Event.InKindItem`, EventId FK (scope), DonorName nvarchar(100), DonorRole nvarchar(50) NULL, Quantity int `CK` 1 to 99,999, GiftDate date, audit columns; `IX_InKindGift_ItemId_GiftDate` (ItemId, GiftDate DESC, Id DESC) INCLUDE (DonorName, DonorRole, Quantity): the item totals and the default page, `IX_InKindGift_ItemId_DonorName` (ItemId, DonorName, Id) INCLUDE (Quantity, GiftDate, DonorRole), `IX_InKindGift_EventId` (the foreign key)).
  Procedure **`Event.usp_Donation_Manage`**: 1 insert, 2 update, 3 delete, 4 by id (`@Id = 0`: the blank form; header with `Today`, the donation, the payment types of the parish seeded once as script 080), 5 list (header with the total amount and `Today`; page; total count). Codes: new id / 1, 0 not found, -2 payment type not of the parish, -5 future date, -6 Completed, -9 switch off.
  Procedure **`Event.usp_InKindItem_Manage`**: 1 insert item, 2 update item, 3 delete item, 4 item by id (header, item), 5 list (header with the totals; the whole list, at most 200), 6 set active, 7 insert gift, 8 update gift, 9 delete gift, 10 gift by id, 11 gifts of an item (header with the item and `Today`; page; total count). Codes: new id / 1, 0 not found, -1 name used, -4 item has gifts, -5 future gift date, -6, -8 (200 items), -9, -28 item inactive.
- Writes: `SET XACT_ABORT ON`, one transaction, `UPDLOCK` on the event row before the limit and the checks (as 098 to 101). Plan checks on 100,000 rows (donations of one event, gifts of one item, items above the 200 limit by direct insert) rolled back; the figures are in the script headers (backend 0.28).
- **`118_Event_Donation_LegacyED.sql`** (database `optionccom_ed`, as 113): the text of 117 with the tenant column `OrgId` (`dbo.Event.OrgId`, `Event.SupportData.OrgId`, `Event.SupportDataSeed.OrgId`; `@ParishId` carries the organisation id); same object names, parameters, ActionIds and result columns, so the C# is unchanged. No menu block (106 holds features 13 and 14).

### 2.3 Backend (Event service)

| Controller | Feature (right) | Actions |
|---|---|---|
| `DonationController` | Donations (13) | `GET GetDonations?eventId` (paged + total), `GET GetDonationById?eventId&id` (`id=0` blank form), `POST SaveDonation?eventId`, `PUT UpdateDonation?eventId&id`, `DELETE DeleteDonation?eventId&id` |
| `InKindItemController` | In-Kind Gifts (14) | `GET GetInKindItems?eventId`, `GET GetInKindItemById?eventId&id`, `POST SaveInKindItem?eventId`, `PUT UpdateInKindItem?eventId&id`, `DELETE DeleteInKindItem?eventId&id`, `PUT SetInKindItemActive?eventId&id&isActive`, `GET GetInKindGifts?eventId&itemId` (paged), `GET GetInKindGiftById?eventId&id`, `POST SaveInKindGift?eventId&itemId`, `PUT UpdateInKindGift?eventId&id`, `DELETE DeleteInKindGift?eventId&id` |

16 endpoints. Layers as phase 7; messages in `EventMessageCatalog`; limits in `DonationLimits` and `InKindLimits`; the result codes in `DonationSaveStatus`; tests with the code (controller, validator, service).

### 2.4 Frontend (app `event`)

Modules `donations` (`/donations`: event picker as the other event modules (`?eventId=`), the total, paged server-bound table (Name, Date, Payment Type, Amount; sort and search), Add Donation / Edit dialog, Delete with confirm) and `in-kind-gifts` (`/in-kind-gifts`: the whole item table with Required, Received, status and the row actions Edit, Activate / Deactivate, View Gifts, Delete; Add Item / Edit dialog; the Gifts dialog of an item: paged table, Add Gift, Edit, Delete). `donations` and `in-kind-gifts` leave `PENDING_PATHS`. To the frontend standards F-1 to F-27.

## 3. Optimisations

The legacy loaded every donation and every item into client grids, formatted dates as text and saved by GET query string. Here the donation list is paged, sorted and searched in SQL with the total in the same call (one covering index per sort), the item list is bounded (200) and its received quantities come from one seek per item on the gift index, the gift list of an item is paged, and every write is one transaction under the event row lock.

## 4. Work breakdown

- [x] Design written (defaults in force; owner to confirm P8-1 to P8-13)
- [x] API contract (`API-CONTRACT.md`)
- [x] Database: scripts 117 and 118; hand tests; plan checks on 100,000 rows (see `LOG.md`, `TEST.md` for what was applied where)
- [x] Backend: 2 controllers (16 endpoints), services, repositories, validators; tests; build 0 / 0 (Release)
- [x] End to end: `e2e-phase8-ed.ps1` (see `TEST.md` for the run)
- [x] Frontend: modules `donations` and `in-kind-gifts` in `event`, `npm run check`
- [x] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`
- [ ] Owner click-through (`TEST.md`, Not Run) and the decisions P8-1 to P8-13

## 5. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it. The phase is **not Closed**.
