# Donor phase 2, slice A - API contract (as built 2026-11-16)

Base: `http://localhost:5086/api/v1/{Controller}/{Action}` direct, `http://localhost:5080/donor/api/v1/{Controller}/{Action}` through the gateway. JSON is camelCase. Every answer is the `ResultArgs` envelope `{ statusCode, statusMessage, resultData, errors, traceId, timestamp, rowUniqueId }`; the toast shows `statusMessage` unchanged. A 400 from validation carries `statusMessage` "Invalid Request." and `errors: [{ field, message }]` (messages below are Title Case). Ids of GET / DELETE travel in the query string. Every endpoint needs `Authorization: Bearer <token>`: no token 401; a role the action does not allow, or a role the database no longer confirms, 403 (`statusMessage` "You Do Not Have Permission To Perform This Action."). The organisation is always the token's (`OrganizationId` claim) and the user the token's; no body or query field names a user, a creator or an organisation (any such field sent is ignored). File downloads (`GetImage`) answer the raw image (`image/png` or `image/jpeg`, `X-Content-Type-Options: nosniff`) on success and the JSON envelope otherwise.

Paged lists take the query `pageNumber` (default 1, >= 1), `pageSize` (default 10, 1 to 100), `search` (at most 100, prefix match), `sortBy` (letters, digits, underscore; unknown names fall back to the default sort), `sortDescending` (bool) and answer `resultData: { items: [...], totalCount, pageNumber, pageSize }`.

Common messages: "Data Retrieved Successfully." (reads), "Saved Successfully." (201 create), "Updated Successfully.", "Deleted Successfully.", "No Record Found." (404), "An Internal Server Error Occurred." (500).

Both controllers are **Admin only** (role 2; the SuperAdmin and a Donor get 403). An event or category of another organisation answers 404 "No Record Found.", exactly as an unknown id.

## Event (Admin; the token's organisation)

| Action | Verb | Request | Response |
|---|---|---|---|
| `Event/GetList` | GET | paged query + `statusId` (1 to 4, the shown status), `dateFrom`, `dateTo` (`yyyy-MM-dd`, on the start date); `search` = event name prefix; `sortBy` `start` (default: newest start first when `sortBy` is empty) / `name` / `status` | 200 `{ items: [{ eventId, eventName, startDate, endDate, location, isFundRaising, targetAmount, statusId, itemCount, imageCount }], ... }` (not-deleted events; `statusId` is the shown status); 400 ("End Date Cannot Be Less Than Start Date.", "Select A Valid Status.") |
| `Event/GetById?eventId=` | GET | - | 200 `EventDetail` (below); 404 (unknown, deleted or another organisation's) |
| `Event/Create` | POST | `EventForm` (below, items without `itemId`) | 201 "Saved Successfully." `{ outcome: 1, eventId }`; 400; 409 "An Event With This Name Already Exists."; 422 "The Items Of The Event Are Not Valid." |
| `Event/Update` | PUT | `{ eventId, ...EventForm }`; `items` is the **whole** item list: a row with `itemId` updates that item, a row without `itemId` adds one, an item of the event missing from the list is removed (soft delete; donations and pledges keep it) | 200 "Updated Successfully."; 400; 404; 409; 422 (an `itemId` that is not an item of this event, or the same name twice) |
| `Event/Delete?eventId=` | DELETE | - | 200 "Deleted Successfully." (soft delete; donations keep the event); 404 |
| `Event/UploadImage` | POST multipart | fields `eventId`, `file` | 201 "Saved Successfully." `{ outcome: 1, eventId, eventImageId }`; 400 (see Files); 404; 422 "An Event Can Have At Most 5 Images." |
| `Event/DeleteImage?eventId=&imageId=` | DELETE | - | 200 "Deleted Successfully." (the row, then the file); 404 |
| `Event/GetImage?eventId=&imageId=` | GET | - | the image; 404 (unknown image, deleted event, another organisation's, or the file is missing) |
| `Event/GetPicker?includeDeleted=` | GET | `includeDeleted` (bool, default false; true for the donation-list filter) | 200 `[{ eventId, eventName, startDate, endDate, statusId, isDeleted }]`: the organisation's **fund-raising** events, by name, returned whole |

**EventForm**: `eventName` (required, trimmed, at most 50; unique among the organisation's not-deleted events, case-insensitive), `description` (required, at most 500), `startDate` (required, `yyyy-MM-dd`; not before today on **create** only, EMS editor), `startTime` (required, `HH:mm:ss`), `endDate` (required, not before the start date), `endTime` (required; after the start time when the dates are equal), `location` (required, at most 50), `isFundRaising` (bool), `targetAmount` (0 to 999,999,999.99, two decimals; greater than 0 when `isFundRaising`; stored as 0 when not fund-raising), `statusId` (1 Planning, 2 Active, 3 Completed, 4 Suspended), `isGlobalShare` (bool), `items` (0 to 50 rows, no name twice, case-insensitive): `[{ itemId (null for a new row), itemName (required, trimmed, at most 50), requiredQuantity (1 to 99,999), purpose (at most 500, optional), dateFrom, dateTo (optional `yyyy-MM-dd`; `dateTo` not before `dateFrom`), isActive (bool; an inactive item is not offered for donations or pledges) }]`.

**EventDetail**: `eventId, eventName, description, startDate, startTime, endDate, endTime, location, isFundRaising, targetAmount, statusId (stored), displayStatusId (shown), isGlobalShare, createdOn, items: [{ itemId, itemName, requiredQuantity, purpose, dateFrom, dateTo, isActive }] (not-deleted items, by id), images: [{ eventImageId, sortOrder }] (by sort order)`. Show an image with `GetImage?eventId=&imageId=`. The form edits `statusId`; lists show `displayStatusId`.

**Shown status**: an Active (2) event whose end date has passed is shown as Completed (3) in `GetList`, `GetPicker` and `displayStatusId`; nothing is written (the legacy auto-complete wrote it inside reads). The 6 copied Active events are all past their end date and show as Completed.

**Legacy events**: the 72 EMS events and their 43 items were copied once into `Donor.Event` / `Donor.EventItem` with the same ids (script `013`), so donations, pledges and settings still find them. They have no images (owner decision 4); an Admin can upload new ones. Copied values outside the form limits stay as they are until edited (one target of 1,000,000,000.00, one item quantity of 4,564,564, names with trailing spaces): saving such an event needs valid values.

Validation (400 messages): "Event Name Is Required.", "Event Name Must Be At Most 50 Characters.", "Description Is Required.", "Description Must Be At Most 500 Characters.", "Start Date Is Required.", "Start Date Cannot Be Before Today." (create), "Start Time Is Required.", "End Date Is Required.", "End Date Cannot Be Less Than Start Date.", "End Time Is Required.", "End Time Must Be After Start Time.", "Location Is Required.", "Location Must Be At Most 50 Characters.", "Target Amount Must Be Between 0 And 999,999,999.99.", "Target Amount Can Have At Most Two Decimals.", "Target Amount Is Required For A Fund Raising Event.", "Select A Valid Status.", "An Event Can Have At Most 50 Items.", "Each Item Name Can Be Used Only Once In An Event.", "Item Name Is Required.", "Item Name Must Be At Most 50 Characters.", "Required Quantity Must Be Between 1 And 99,999.", "Item Purpose Must Be At Most 500 Characters.", "Item End Date Cannot Be Less Than Item Start Date.", "Select A Valid Item." (`itemId` 0 or negative), "Event Is Required." (`eventId` 0), "Select A Valid Image." (`imageId` 0).

## Category (Admin; the token's organisation and the global "General")

| Action | Verb | Request | Response |
|---|---|---|---|
| `Category/GetList` | GET | paged query + `includeDeleted` (bool, default false); `search` = name prefix; sorted by name (`sortDescending` turns it) | 200 `{ items: [{ categoryId, categoryName, isDeleted, isGlobal }], ... }` (the organisation's rows and the global row) |
| `Category/GetById?categoryId=` | GET | - | 200 `{ categoryId, categoryName, isDeleted, isGlobal }` (own or global, not deleted); 404 |
| `Category/Create` | POST | `{ categoryName }` | 201 "Saved Successfully." `{ outcome: 1, categoryId }`; 400; 409 "Could Not Save, Category Already Exists." |
| `Category/Update` | PUT | `{ categoryId, categoryName }` | 200 "Updated Successfully."; 400; 404 (the global row, another organisation's, unknown or deleted); 409 "Could Not Update, Category Already Exists." |
| `Category/Delete?categoryId=` | DELETE | - | 200 "Deleted Successfully." (soft delete; donations keep the id and show the name); 404 (the global row, another organisation's, unknown or already deleted) |
| `Category/GetPicker` | GET | - | 200 `[{ categoryId, categoryName, isGlobal }]`: the organisation's and the global rows, not deleted, by name, returned whole |

Rules: `categoryName` is required, trimmed, at most 100; spaces, digits and symbols are allowed (the legacy letters-only filter was browser-only and is dropped). The name must not be used by another **not-deleted** row of the organisation or by the global row, case-insensitive (a deleted name can be added again). The global row (`isGlobal` true, "General") is read-only: show no Edit / Delete for it nor for deleted rows (legacy grid); the list marks deleted rows with " *" after the name. Delete asks "Are You Sure To Delete This Category?".

Validation (400 messages): "Category Name Is Required.", "Category Name Must Be At Most 100 Characters.", "Category Is Required." (`categoryId` 0).

## Files (event images)

Multipart field `file`; `.png`, `.jpg` or `.jpeg`, at most 1 MB, and the first bytes must match the extension. 400 "Invalid Request." with `errors[].message` "Image Is Required.", "Image Must Be At Most 1 MB." or "Upload A PNG Or JPG Image.". At most 5 images per event (422 "An Event Can Have At Most 5 Images."). The server names the file `{eventId}_{guid}{ext}` under `ApplicationFilePath:Doc_BasePath` in `EventImage/`, never uses the client's name, never returns a path, and deletes a file only after the database no longer records it (a failed record deletes the new file instead).

## Menu

Seeded by `003` (unchanged): Admin 204 "Charitable Organization Donation" `/charitable-organization-donation`, Admin 205 "Event Details" `/events`. Pages: `/events` (list), `/events/add`, `/events/edit` (form; the id in `location.state`, as the phase 1 edit pages), `/charitable-organization-donation`.
