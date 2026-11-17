# Phase 8 - API contract for the frontend (`event`): Donations and In-Kind Gifts

Written from the design (`PHASE.md` section 2, decisions P8-1 to P8-13) before the code, then kept in step with it; a change of a name after this point is logged in `LOG.md` and here. Base URL through the gateway: `http://localhost:5080/event/api/v1/` (direct: `http://localhost:5085/api/v1/`). Every call needs `Authorization: Bearer <token>` of a **staff** sign-in. Routes are `{Controller}/{Action}`; the event and row ids go in the query string; add and update take a JSON body. No file upload or download.

## Envelope, rights and common rules

Same as phase 7 (`../phase-7-operations/API-CONTRACT.md`): the envelope `{ statusCode, statusMessage, resultData, errors, traceId, timestamp }`, the HTTP status equals `statusCode`, `statusMessage` is Title Case and shown **unchanged** in the toast titled with the page name ("Donations", "In-Kind Gifts"); 400 = validation (`errors: [{ field, message }]`), 401 only signs out, 403 no right, 404 "No Record Found.", 500 "An Internal Server Error Occurred.".

- **Rights**: `Donation/*` needs **Donations** (13), `InKindItem/*` needs **In-Kind Gifts** (14). Read Only (where it exists) may call every `GET`; `POST`, `PUT`, `DELETE` answer 403 for it.
- An event of another parish, a deleted event, a row of another event or parish: **404**.
- **Completed event**: every write answers **409** "This Event Is Completed And Cannot Be Changed."; the lists and forms return `isCompleted`.
- **Module switch off** (Event Settings): donation writes when **Donation** is off, item and gift writes when **In-Kind Gifts** is off: **409** "The Donation Module Is Switched Off For This Event." / "The In-Kind Gifts Module Is Switched Off For This Event."; the lists and forms return `isModuleEnabled`.
- Never send `parishId`, `createdBy`, `updatedBy`, a received quantity, a total or a gift count: they are not read.
- Money: numbers with two decimals, in the event's `currencyCode` (returned by the headers). Dates `yyyy-MM-dd`. `today` in the headers is the current date in the event's time zone (the latest date a donation or a gift may carry).
- Paged lists: `pageNumber`, `pageSize` (1 to 100), `search` (prefix, max 100), `sortBy`, `sortDescending`.

## Donations (`Donation`, feature 13)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Donation/GetDonations?eventId` (+ paging; `sortBy` `date` (default, newest first) / `name` / `amount`; search = prefix of the donor name) | - | 200 `{ eventName, isCompleted, isModuleEnabled, currencyCode, today, totalAmount, items: DonationRow[], totalCount, pageNumber, pageSize, totalPages }` |
| GET | `Donation/GetDonationById?eventId&id` (`id=0` = blank form) | - | 200 `{ eventName, isCompleted, isModuleEnabled, currencyCode, today, donation: DonationRow \| null, paymentTypes: [{ id, name }] }` |
| POST | `Donation/SaveDonation?eventId` | `{ name, paymentTypeId, amount, donationDate }` | 201 new id, "Saved Successfully." |
| PUT | `Donation/UpdateDonation?eventId&id` | same | 200 "Updated Successfully." |
| DELETE | `Donation/DeleteDonation?eventId&id` | - | 200 "Deleted Successfully." |

`DonationRow`: `{ id, name, paymentTypeId, paymentTypeName, amount, donationDate, createdAt }`.

Rules (server): donor name 1 to 100 ("Donor Name Is Required And Must Be At Most 100 Characters."); payment type required ("Payment Type Is Required."), a Payment Type (Support Data node 6) of the parish (422 "The Selected Payment Type Is Not Valid."); amount 0.01 to 99,999,999.99 with at most 2 decimals ("Amount Must Be Between 0.01 And 99,999,999.99."); donation date `yyyy-MM-dd`, required, not after `today` ("Donation Date Is Required And Cannot Be In The Future." 400 for a bad format, 422 for a date after today in the event's time zone).

## In-Kind Gifts (`InKindItem`, feature 14)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `InKindItem/GetInKindItems?eventId` | - | 200 `{ eventName, isCompleted, isModuleEnabled, itemCount, totalReceived, items: InKindItemRow[] }` (all items, at most 200, by name) |
| GET | `InKindItem/GetInKindItemById?eventId&id` | - | 200 `{ eventName, isCompleted, isModuleEnabled, item: InKindItemRow }` (404 for `id=0` or an item of another event) |
| POST | `InKindItem/SaveInKindItem?eventId` | `{ name, requiredQuantity }` | 201 new id (the item is active) |
| PUT | `InKindItem/UpdateInKindItem?eventId&id` | same | 200 |
| DELETE | `InKindItem/DeleteInKindItem?eventId&id` | - | 200 |
| PUT | `InKindItem/SetInKindItemActive?eventId&id&isActive=true` | - | 200 "Updated Successfully." |
| GET | `InKindItem/GetInKindGifts?eventId&itemId` (+ paging; `sortBy` `date` (default, newest first) / `name` / `quantity`; search = prefix of the donor name) | - | 200 `{ eventName, isCompleted, isModuleEnabled, today, itemId, itemName, isActive, requiredQuantity, receivedQuantity, items: InKindGiftRow[], totalCount, pageNumber, pageSize, totalPages }`; 404 for an item that is not of the event |
| GET | `InKindItem/GetInKindGiftById?eventId&id` | - | 200 `InKindGiftRow` |
| POST | `InKindItem/SaveInKindGift?eventId&itemId` | `{ donorName, donorRole, quantity, giftDate }` | 201 new id |
| PUT | `InKindItem/UpdateInKindGift?eventId&id` | same | 200 |
| DELETE | `InKindItem/DeleteInKindGift?eventId&id` | - | 200 |

`InKindItemRow`: `{ id, name, requiredQuantity, receivedQuantity, giftCount, isActive }` (`requiredQuantity` 0 = no fixed target, show "-"). `InKindGiftRow`: `{ id, itemId, donorName, donorRole, quantity, giftDate, createdAt }`.

Rules (server): item name 1 to 50 ("Item Name Is Required And Must Be At Most 50 Characters."), unique in the event in any letter case (409 "An Item With This Name Already Exists For This Event."); required quantity a whole number 0 to 99,999 ("Required Quantity Must Be A Whole Number Between 0 And 99,999."); 200 items (409 "An Event Can Have At Most 200 In-Kind Items."); delete of an item that has gifts (409 "This Item Has Donor Gifts And Cannot Be Deleted. Deactivate It Instead."); a new gift for an inactive item (409 "This Item Is Inactive And Takes No New Gifts."); donor name 1 to 100 ("Donor Name Is Required And Must Be At Most 100 Characters."); role 0 to 50 ("Role Must Be At Most 50 Characters."); quantity a whole number 1 to 99,999 ("Quantity Must Be A Whole Number Between 1 And 99,999."); gift date `yyyy-MM-dd`, required, not after `today` ("Gift Date Is Required And Cannot Be In The Future." 400 for a bad format, 422 for a date after today).

## Summary of the 16 endpoints

Donation 5, InKindItem 11.
