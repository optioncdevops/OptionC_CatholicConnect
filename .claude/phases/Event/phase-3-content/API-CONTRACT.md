# Phase 3 - API contract for the frontend (`event`): Speakers, Sponsors, Photo Gallery

Built and tested against the real API and a database (`e2e-phase3.ps1`, 80 / 80 direct and 80 / 80 through the gateway, on the local scratch database; scripts 085 to 087 are still to be applied to the development database, see `LOG.md`). Base URL through the gateway: `http://localhost:5080/event/api/v1/` (direct: `http://localhost:5085/api/v1/`). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `{Controller}/{Action}`; **the event and the row ids go in the query string** (`eventId`, `id`); add and update take a JSON body; logo and photo uploads are `multipart/form-data`. There is **no anonymous endpoint**: the public lists of the participant pages come with phase 5.

## Envelope, rights and common rules

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast titled with the page name ("Speakers", "Sponsors", "Photo Gallery"); it is Title Case and ends with a period.
- 400 (validation): `statusMessage` "Invalid Request.", `errors` = `[{ "field": "FirstName", "message": "First Name Is Required." }]` (`field` is the PascalCase DTO property). 401 only signs the user out. 403: the role has no right on the page's feature, or has Read Only and the action writes. 500: "An Internal Server Error Occurred.".
- Rights (menu features of phase 0): `Speaker/*` needs **Speakers** (feature 8), `Sponsor/*` **Sponsors** (9), `PhotoGallery/*` **Photo Gallery** (10). Read Only (`accessRight` 2) may call every `GET`; every `POST`, `PUT`, `DELETE` answers 403 for it: hide Add, Edit, Delete, Upload and Remove for a Read Only user.
- **Locks, enforced by the server.** Every write answers **409** when the event is Completed ("This Event Is Completed And Cannot Be Changed.") or when the page's module is switched off in Event Settings ("The Speakers Module Is Switched Off For This Event." / "The Sponsors Module Is Switched Off For This Event." / "The Photo Gallery Module Is Switched Off For This Event."). Reads still work. Every list returns `isCompleted` and `isModuleEnabled`: when either forbids a change, show the page read-only (and a short notice).
- An event of another parish, a deleted event, or a row of another event answers **404** "No Record Found." (never data).
- **Never send** `parishId`, `createdBy`, `updatedBy` or an event id in a body: they are not read (the event is the `eventId` of the query string, the parish and the user come from the token).
- Files: the server names every file (32 hex characters and the extension); a `logoFileName` / `fileName` in a result is only a cache key, never a URL. Load the bytes with the `Get...Logo` / `GetPhoto` action as a blob with the token (as the event cover images of phase 2).
- Paged lists: query `pageNumber` (default 1), `pageSize` (default 10, 1 to 100), `search` (max 100, a **prefix** match), `sortBy` (letters, digits, underscore; an unknown name falls back to the default), `sortDescending` (`true` / `false`). Answer `resultData`: `{ "eventName": "...", "isCompleted": false, "isModuleEnabled": true, "items": [...], "totalCount": 3, "pageNumber": 1, "pageSize": 10, "totalPages": 1 }` (the existing-users list has no `eventName`, `isCompleted`, `isModuleEnabled`). `eventId` missing or below 1: 400 "Event Is Required.".

## Speakers (`Speaker`, feature 8)

### `GET Speaker/GetSpeakers?eventId=5`

`sortBy`: `name` (default: last name, first name) or `email`. `search`: prefix of the first **or** last name. 200 `resultData` as above with `items`: `[{ "id": 4, "logoFileName": "3f2a...e1.png", "userId": null, "isExistingUser": false, "firstName": "Ann", "lastName": "Alpha", "email": "ann@example.org", "jobTitle": "Pastor", "organization": "Parish", "profile": "..." }]` (`logoFileName` null = no logo; `userId` set and `isExistingUser` true for a speaker who is a user of the parish). 404 for an event that is not of the parish. Legacy card: picture, `firstName lastName`, `jobTitle`, `email`, `profile`; edit and delete per card.

### `GET Speaker/GetSpeakerById?eventId=5&id=4`

200 `resultData`: one speaker, the same fields as a list row. 404 "No Record Found.". Fills the edit form.

### `GET Speaker/GetExistingUsers?eventId=5`

The "Existing User" picker (server search, debounced): `search` = prefix of the first or last name, `sortDescending` reverses the order (last name, first name). 200 `resultData`: `{ "items": [{ "id": 12, "name": "E2E Staff", "email": "staff@example.org", "isSpeaker": true }], "totalCount": 2, "pageNumber": 1, "pageSize": 10, "totalPages": 1 }`: the **active users of the signed-in user's parish**; `isSpeaker` true = already a speaker of this event (disable that option: a second time answers 409).

### `POST Speaker/SaveSpeaker?eventId=5` and `PUT Speaker/UpdateSpeaker?eventId=5&id=4`

Body (JSON):

| Field | Rule (server, authoritative) |
|---|---|
| `userId` | `null` for a typed ("New") speaker; for an "Existing User" the `id` from `GetExistingUsers` (above 0, else 400 "Existing User Is Invalid."). With a `userId` the server copies the user's first name, last name and e-mail and **ignores** `firstName`, `lastName`, `email` (send them empty) |
| `firstName`, `lastName` | required when `userId` is null; 1 to 100 characters; letters, spaces, apostrophes, hyphens and periods only ("First Name Is Required.", "First Name Must Be At Most 100 Characters.", "Last Name Is Required.", "Last Name Must Be At Most 100 Characters.", "First Name And Last Name Can Only Contain Letters, Spaces, Apostrophes, Hyphens And Periods.") |
| `email` | required when `userId` is null; an e-mail address, at most 255 ("Email Is Required.", "Enter A Valid Email Address.", "Email Must Be At Most 255 Characters."); unique among the speakers of the event, any letter case |
| `jobTitle` | optional, at most 250 ("Job Title Must Be At Most 250 Characters.") |
| `organization` | optional, at most 100 ("Organization Must Be At Most 100 Characters."; the legacy box was never saved, it is now) |
| `profile` | optional, at most 500 ("Profile Must Be At Most 500 Characters."), a text area with a counter |

Answers: Save **201** "Saved Successfully.", `resultData` = the new speaker id (then upload the logo, if one was chosen); Update **200** "Updated Successfully.". **409** "A Speaker With This Email Or User Already Exists For This Event." (the e-mail or the user is already a speaker of the event); **422** "The Selected User Is Not Valid." (not an active user of the parish); 409 Completed / module off; 404; 400.

### `DELETE Speaker/DeleteSpeaker?eventId=5&id=4`

200 "Deleted Successfully." (confirm first); 404 (also for a second delete); 409 Completed / module off.

### Speaker logo: `POST Speaker/UploadSpeakerLogo?eventId=5&id=4`, `GET Speaker/GetSpeakerLogo?eventId=5&id=4`, `DELETE Speaker/DeleteSpeakerLogo?eventId=5&id=4`

- Upload: `multipart/form-data` with **one part named `file`**; PNG or JPEG by extension (`.png`, `.jpg`, `.jpeg`) **and** content, at most **1 MB**, file name at most 100 characters ("Only PNG Or JPEG Images Are Allowed.", "The Logo Must Be At Most 1 MB.", "The File Name Must Be At Most 100 Characters.", "A Logo File Is Required." - all 400). 200 "Saved Successfully."; a new logo replaces the old one. 404 for a speaker that is not of the event; 409 Completed / module off. `.gif` is not accepted (the legacy listed it).
- Get: 200 the image (`image/png` or `image/jpeg`); 404 JSON envelope when there is no logo.
- Delete (the "Remove" link): 200 "Deleted Successfully." (also when there was no logo); 404; 409.

## Sponsors (`Sponsor`, feature 9)

### `GET Sponsor/GetSponsors?eventId=5`

`sortBy`: `name` (default) or `sponsorshipType` (Title first, then name). `search`: prefix of the name. 200 `resultData` as the common page with `items`: `[{ "id": 7, "logoFileName": null, "name": "Acme", "sponsorshipType": 1, "donationType": 1, "amount": 1500.5, "itemName": null, "itemCount": null }]`. Legacy grid: logo cards (a sponsor without a logo shows a "Sponsor" placeholder), edit and delete per card.

### `GET Sponsor/GetSponsorById?eventId=5&id=7`

200 one sponsor (same fields); 404.

### `POST Sponsor/SaveSponsor?eventId=5` and `PUT Sponsor/UpdateSponsor?eventId=5&id=7`

| Field | Rule |
|---|---|
| `name` | required, 1 to 100 characters, no `<` or `>` ("Sponsor Name Is Required.", "Sponsor Name Must Be At Most 100 Characters.", "Sponsor Name Cannot Contain The Characters < Or >.") |
| `sponsorshipType` | `1` Title Sponsor, `2` Associate Sponsor (a select with those two labels; "Type Of Sponsorship Must Be Title Sponsor Or Associate Sponsor.") |
| `donationType` | `1` Amount, `2` In Kind Gifts ("Type Of Donation Must Be Amount Or In Kind Gifts."); toggles the next fields |
| `amount` | when `donationType` 1: a number above 0 and at most 9999999.99 ("Donation Amount Must Be Greater Than 0 And At Most 9,999,999.99."); send a number, not the formatted text; ignored for type 2 |
| `itemName` | when `donationType` 2: 1 to 150 characters ("Item Name Is Required For In Kind Gifts.", "Item Name Must Be At Most 150 Characters."); ignored for type 1 |
| `itemCount` | when `donationType` 2: 1 to 99999999 ("Item Count Must Be Between 1 And 99,999,999."); ignored for type 1 |

The fields of the other donation type are stored empty (`null` in reads). No duplicate rule: the same name may appear twice (money and goods as two rows, as the legacy). Answers: Save 201 "Saved Successfully." with the new id; Update 200 "Updated Successfully."; 404; 409 Completed / module off; 400.

### `DELETE Sponsor/DeleteSponsor?eventId=5&id=7`; logo: `POST Sponsor/UploadSponsorLogo`, `GET Sponsor/GetSponsorLogo`, `DELETE Sponsor/DeleteSponsorLogo` (`?eventId=5&id=7`)

Exactly as the speaker delete and logo actions (part `file`, PNG or JPEG, at most 1 MB).

## Photo Gallery (`PhotoGallery`, feature 10)

### `GET PhotoGallery/GetPhotos?eventId=5`

Newest first; `sortBy=createdAt&sortDescending=false` gives oldest first. No search. 200 `resultData` as the common page with `items`: `[{ "id": 31, "fileName": "9b0c...42.jpg", "createdAt": "2026-11-13T14:52:24.475" }]` (`createdAt` is UTC without a zone suffix). Load each photo with `GetPhoto` (there are **no thumbnails**: show the image scaled down; a lightbox shows it full size).

### `GET PhotoGallery/GetPhoto?eventId=5&id=31`

200 the image (`image/png` or `image/jpeg`); 404 JSON envelope (another event or parish, deleted).

### `POST PhotoGallery/UploadPhotos?eventId=5`

`multipart/form-data` with **1 to 10 parts named `files`**. Each file PNG or JPEG by extension and content, **at most 5 MB**, name at most 100 characters; **all files of one request at most 9 MB together** (the gateway refuses a body over 10 MB: upload one file per request, as the legacy Dropzone did, or small groups). 400 messages: "At Least One Photo Is Required.", "At Most 10 Photos Can Be Uploaded At Once.", "Each Photo Must Be At Most 5 MB.", "The Photos Of One Upload Must Be At Most 9 MB Together.", "Only PNG Or JPEG Images Are Allowed.", "The File Name Must Be At Most 100 Characters.". **201** "Saved Successfully." with `resultData` = the new photo ids. **422** "An Event Can Have At Most 200 Photos." (the photos of the request saved before the limit stay and their ids are returned); 404; 409 Completed / module off.

### `DELETE PhotoGallery/DeletePhoto?eventId=5&id=31`

200 "Deleted Successfully." (the photo and its file are removed; confirm first, legacy text "Are You Sure You Want To Delete?" is the page's own confirm); 404; 409 Completed / module off.

## Summary of the 21 endpoints

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Speaker/GetSpeakers?eventId` (+ paging) | - | 200 page with event header |
| GET | `Speaker/GetSpeakerById?eventId&id` | - | 200 speaker |
| GET | `Speaker/GetExistingUsers?eventId` (+ paging) | - | 200 page of users |
| GET | `Speaker/GetSpeakerLogo?eventId&id` | - | 200 image |
| POST | `Speaker/SaveSpeaker?eventId` | `SpeakerDTO` | 201 new id |
| POST | `Speaker/UploadSpeakerLogo?eventId&id` | multipart `file` | 200 |
| PUT | `Speaker/UpdateSpeaker?eventId&id` | `SpeakerDTO` | 200 |
| DELETE | `Speaker/DeleteSpeaker?eventId&id` | - | 200 |
| DELETE | `Speaker/DeleteSpeakerLogo?eventId&id` | - | 200 |
| GET | `Sponsor/GetSponsors?eventId` (+ paging) | - | 200 page with event header |
| GET | `Sponsor/GetSponsorById?eventId&id` | - | 200 sponsor |
| GET | `Sponsor/GetSponsorLogo?eventId&id` | - | 200 image |
| POST | `Sponsor/SaveSponsor?eventId` | `SponsorDTO` | 201 new id |
| POST | `Sponsor/UploadSponsorLogo?eventId&id` | multipart `file` | 200 |
| PUT | `Sponsor/UpdateSponsor?eventId&id` | `SponsorDTO` | 200 |
| DELETE | `Sponsor/DeleteSponsor?eventId&id` | - | 200 |
| DELETE | `Sponsor/DeleteSponsorLogo?eventId&id` | - | 200 |
| GET | `PhotoGallery/GetPhotos?eventId` (+ paging) | - | 200 page with event header |
| GET | `PhotoGallery/GetPhoto?eventId&id` | - | 200 image |
| POST | `PhotoGallery/UploadPhotos?eventId` | multipart `files` (1 to 10) | 201 new ids |
| DELETE | `PhotoGallery/DeletePhoto?eventId&id` | - | 200 |

Picking the event: these pages work on one event. Use `?eventId=` in the URL (links from the event view page) and, without it, an event picker fed by `Event/GetEvents` (server search), as the Event Settings page does (`GetEvents` needs the Events right, feature 3: a role with only the Speakers, Sponsors or Photo Gallery right cannot use the picker and reaches the page from a link with `?eventId=`). The event name for the page title comes from `eventName` of the list.
