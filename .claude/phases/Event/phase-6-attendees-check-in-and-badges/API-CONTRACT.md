# Phase 6 - API contract for the frontend (`event`): Attendees, Check-In, Badges

Written from the design (`PHASE.md` section 2, decisions P6-1 to P6-12) before the code, then kept in step with it; a change of a name after this point is logged in `LOG.md` and here. Base URL through the gateway: `http://localhost:5080/event/api/v1/` (direct: `http://localhost:5085/api/v1/`). Every call needs `Authorization: Bearer <token>` of a **staff** sign-in (`Authentication/SignIn`); the participant token is refused (401). Routes are `{Controller}/{Action}`; **the event and the row ids go in the query string** (`eventId`, `id`); add and update take a JSON body; the two uploads (`Attendee/ImportAttendees`, `Badge/SaveBadgeTemplate`) are `multipart/form-data`.

## Envelope, rights and common rules

Same as phase 4 (`../phase-4-ticketing-and-registration-setup/API-CONTRACT.md`): the envelope `{ statusCode, statusMessage, resultData, errors, traceId, timestamp }`, the HTTP status equals `statusCode`, `statusMessage` is Title Case and shown **unchanged** in the toast titled with the page name ("Attendees", "Check-In", "Badges", "Import Attendees", "Badge Templates"); 400 = validation (`errors: [{ field, message }]`, `field` is the PascalCase DTO property), 401 only signs out, 403 no right, 404 "No Record Found.", 500 "An Internal Server Error Occurred.".

- **Rights** (menu features added by script 096): `Attendee/*` needs **Attendees** (28, `/attendees`), `CheckIn/*` **Check-In** (29, `/check-in`), `Badge/*` **Badges** (30, `/badges`). Read Only (`accessRight` 2) may call every `GET`; every `POST`, `PUT`, `DELETE` answers 403 for it: hide Add, Edit, Delete, Import, Check In, Undo Check-In, Save Template, Delete Template. **`Badge/PrintBadges` is a `POST`, so a Read Only user is refused (403) there too: hide Print Badges for Read Only; `Badge/PreviewBadge` is a `GET` and stays open.**
- An event of another parish, a deleted event, or a row of another event answers **404** "No Record Found." (never data).
- **Never send** `parishId`, `createdBy`, `checkedInBy`, `source`, a ticket number or an attendee code (except the code typed into the scan box): they are not read.
- **Completed event** (decision P6-4 / P6-6): add, update, delete, import, check in and undo answer **409** "This Event Is Completed And Cannot Be Changed.". The lists and the details return `isCompleted`: show the page read-only. **Badges are not locked by a Completed event** (templates and printing work after the event).
- Paged lists as phase 4: `pageNumber` (default 1), `pageSize` (default 10, 1 to 100), `search` (max 100, a **prefix** match), `sortBy`, `sortDescending`; an unknown `sortBy` falls back to the default; `eventId` missing or below 1: 400 "Event Is Required.". Answer `resultData` = `{ "eventName": "...", "isCompleted": false, "items": [...], "totalCount": 3, "pageNumber": 1, "pageSize": 10, "totalPages": 1 }` (the **`AttendeePage`**, **`BadgePeoplePage`**; there is no `isModuleEnabled` in this phase).
- Times are UTC without a zone suffix (`"2026-11-14T09:12:03.147"`), as `createdAt` of phase 5: show them in the event's time zone or as local time.

## Attendees (`Attendee`, feature 28)

### The attendee row (`AttendeeRow`)

```json
{ "id": 41, "attendeeCode": "ATK3M9Q2W7XD", "ticketId": 7, "ticketName": "General Admission", "ticketNumber": 12, "isPaid": true,
  "firstName": "Mary", "lastName": "Jones", "email": "mary@example.org", "source": 1, "checkedInAt": null, "createdAt": "2026-11-14T09:12:03.147" }
```

`source`: 1 booked by a participant, 2 added by staff, 3 imported. `email` may be null. `checkedInAt` null = not checked in. `attendeeCode` = `AT` + 10 characters (the check-in code; print it or let the scanner type it).

### `GET Attendee/GetAttendees?eventId=5`

Query: the paging values above plus `ticketId` (optional int, a ticket of the event), `isPaid` (optional `true` / `false`: paid or free ticket), `checkedIn` (optional `true` / `false`: checked in or not). `sortBy`: `name` (default: last name, first name), `ticket` (ticket name), `email`, `checkedInAt` (not checked in first when ascending); `sortDescending` reverses. `search`: **prefix** of the first name, the last name, the e-mail or the attendee code (any letter case). 200 `resultData` = the `AttendeePage` with `items` = `AttendeeRow[]`. Attendees of Cancelled bookings are not listed (none exist yet).

### `GET Attendee/GetAttendeeById?eventId=5&id=41`

The edit form and (with `id=0`) the **blank add form**: one call gives the form its tickets and questions. 200 `resultData`:

```json
{ "eventName": "Parish Feast", "isCompleted": false,
  "attendee": { "...every field of AttendeeRow...": "", "answers": [ { "questionId": 31, "answer": "M" } ] },
  "questions": [ { "id": 31, "label": "Shirt Size", "inputType": 3, "options": "S,M,L", "isRequired": true, "sortOrder": 1 } ],
  "tickets": [ { "id": 7, "name": "General Admission", "isPaid": true, "price": 25.00, "quantity": 10 } ] }
```

`id=0`: `attendee` is `null` (a blank form; `eventName`, `isCompleted`, `questions`, `tickets` are filled). `id` above 0 and not an attendee of the event: 404. `tickets` = the live tickets of the event by name (`quantity` 0 = unlimited); `questions` in their order (`inputType` 1 Text, 2 Radio Button, 3 Dropdown, 4 Date; `options` comma separated, for 2 and 3). A negative `id`: 400.

### `POST Attendee/SaveAttendee?eventId=5`

Staff add (decision P6-2, P6-4): the attendee gets a **staff booking** (status Confirmed, amounts 0), the next ticket number and an attendee code. Body (JSON):

```json
{ "ticketId": 7, "firstName": "Mary", "lastName": "Jones", "email": "mary@example.org", "answers": [ { "questionId": 31, "answer": "M" } ] }
```

| Field | Rule (server, authoritative) |
|---|---|
| `ticketId` | required, above 0 ("Each Attendee Must Name Its Ticket Or Attendee."); a live ticket of the event (422 "The Selected Ticket Is Not Valid.") |
| `firstName`, `lastName` | 1 to 50 after trimming ("Attendee First Name Is Required And Must Be At Most 50 Characters.", "Attendee Last Name Is Required And Must Be At Most 50 Characters.") |
| `email` | optional, a valid address of at most 255 ("Attendee Email Must Be A Valid Email Address Of At Most 255 Characters."); the same address may be used for several attendees |
| `answers` | at most 30, each question once ("An Attendee Can Answer At Most 30 Questions, Each Named Once."), each answer at most 1000 ("An Answer Must Be At Most 1000 Characters."); a blank answer is no answer; **every required question must be answered** (422 "Please Answer Every Required Question For Each Attendee."); an answer of a radio or dropdown question must be one of its values, a date `yyyy-MM-dd` (422 "An Answer Is Not Valid For Its Question.") |

Not applied (staff may add after the sales close): the sales period, the registration dates, the tickets per order. Applied: the ticket quantity, the event's number of participants and the max registrations (422 "Not Enough Tickets Are Left For This Ticket Or The Event."). Answers: **201** "Saved Successfully." with `resultData` = the new attendee id; 400; 403; 404; 409 Completed; 422.

### `PUT Attendee/UpdateAttendee?eventId=5&id=41`

Body: the same as the save **without `ticketId`** (a ticket never changes): `{ "firstName", "lastName", "email", "answers" }`, same rules. Works for any attendee of the event, including one booked by a participant. 200 "Updated Successfully."; 400; 403; 404; 409 Completed; 422 (answers).

### `DELETE Attendee/DeleteAttendee?eventId=5&id=41`

Allowed only for a staff-added or imported attendee (`source` 2 or 3) that is not checked in; the empty staff booking goes with the last attendee (decision P6-5). 200 "Deleted Successfully." (confirm first); 404; 409 Completed; **409 "An Attendee Of A Participant Booking Cannot Be Deleted."** (`source` 1: hide the delete action for it); **409 "A Checked-In Attendee Cannot Be Deleted."**.

### `GET Attendee/GetImportTemplate?eventId=5`

An Excel file (`200`, `Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, `Content-Disposition: attachment; filename="AttendeeImportTemplate.xlsx"`; load it as a blob). Sheet "Attendees": row 1 = `Ticket`, `First Name`, `Last Name`, `Email`, then **one column per question of the event's form, headed with the question label**; a second sheet "Instructions" lists the tickets of the event, the allowed values of the radio / dropdown questions, the date format and the limits. 404 for an event of another parish; a Completed event still gives the file.

### `POST Attendee/ImportAttendees?eventId=5`

`multipart/form-data` with **one part named `file`**: an `.xlsx` of at most **2 MB** and **500 data rows** (decision P6-7). The first worksheet is read; row 1 must be exactly the template header (`Ticket`, `First Name`, `Last Name`, `Email` and the question labels of the event, in this order; the labels are matched after trimming, any letter case); every data row is validated on the server (ticket name must be one of the event's live tickets, names 1 to 50, e-mail, required questions, options, dates `yyyy-MM-dd`; a date cell in Excel is read as `yyyy-MM-dd`). **All rows or none**: nothing is written when any row is wrong. The file is not stored.

- **201** "Imported Successfully." with `resultData`: `{ "importedCount": 12, "duplicateEmailCount": 2 }` (`duplicateEmailCount` = rows whose e-mail is already used in the event or twice in the file; a **warning**, not an error: show "12 attendees imported. 2 e-mail addresses are used more than once.").
- **422** with the row errors: `statusMessage` "The File Has Errors. Nothing Was Imported.", `resultData` = `[ { "row": 3, "message": "Ticket Name Is Not A Ticket Of This Event." }, ... ]` (`row` = the worksheet row number, the header is row 1; at most 100 rows are listed; show them in a table). Other 422 (the `resultData` is an empty array): "The File Has No Rows To Import.", "The File Can Have At Most 500 Rows.", "The File Is Not A Valid Excel Workbook.", "The Columns Of The File Do Not Match The Template." (download the template again), "Not Enough Tickets Are Left For This Ticket Or The Event." (the capacity; nothing imported).
- **400** (before the action): part missing "An Excel File Is Required.", over 2 MB "The Excel File Must Be At Most 2 MB.", not an `.xlsx` by extension and first bytes (`PK`) "The File Must Be An Excel Workbook (.xlsx).", a declared file name over 100 characters "The File Name Must Be At Most 100 Characters.". 403; 404; 409 Completed.

## Check-In (`CheckIn`, feature 29)

### `GET CheckIn/GetCheckIns?eventId=5`

The same list as `Attendee/GetAttendees` (same query, sort, search and `AttendeePage` answer) for the check-in page; use `checkedIn=false` / `true` for the status filter, and `ticketId` for the ticket filter. 200 / 400 / 403 / 404.

### `POST CheckIn/CheckIn?eventId=5`

The scan box: a keyboard-wedge scanner types the code and presses Enter. Body `{ "attendeeCode": "ATK3M9Q2W7XD" }` (1 to 12 letters or digits, any letter case: "Attendee Code Is Required.", "Attendee Code Must Be 1 To 12 Letters Or Digits."). The code must be one of **this event**. Answers:

- **200** "Checked In Successfully." with `resultData` = the `AttendeeRow` (name and ticket for the confirmation line; `checkedInAt` is now set);
- **404** "No Record Found." (no attendee of this event has that code);
- **409** "This Attendee Is Already Checked In." with `resultData` = the `AttendeeRow` (so the screen can say who and when), or "This Event Is Completed And Cannot Be Changed.".
- 400; 403 (Read Only); 401.

### `PUT CheckIn/CheckInAttendee?eventId=5&id=41`

The row action "Check In". No body. 200 "Checked In Successfully." with `resultData` = the `AttendeeRow`; 404; 409 already checked in (same message and `resultData`) or Completed; 403; 400 (`id` below 1).

### `PUT CheckIn/UndoCheckIn?eventId=5&id=41`

The row action "Undo Check-In". No body. 200 "Check-In Undone Successfully." with `resultData` = the `AttendeeRow`; 404; **409 "This Attendee Is Not Checked In."**; 409 Completed; 403; 400.

## Badges (`Badge`, feature 30)

Badges are structured (decision P6-8): a template has a title, up to 500 characters of plain text with the placeholders `[NAME]`, `[EVENTNAME]`, `[LOCATION]`, `[USERROLE]` (every occurrence is replaced when printing), a text colour, a font size, an alignment and an optional background image. There is no HTML and no CKEditor. Templates are added and deleted, never edited. The two **system templates** (ids 1 and 2, `isSystem` true: "Classic" and "Simple", plain and centred) belong to every event and cannot be deleted.

### `GET Badge/GetBadgePeople?eventId=5`

Query: paging values (`sortBy`: `name` default, `role`), plus `role` (optional int: `0` or missing = all, `1` participants = the attendees of the event, `2` speakers of the event). `search` = prefix of the first or last name. 200 `resultData` = the `BadgePeoplePage`: `items` = `[ { "key": "A41", "name": "Mary Jones", "email": "mary@example.org", "role": "Participant" }, { "key": "S3", "name": "Fr. John Smith", "email": null, "role": "Speaker" } ]` (`key` = `A{attendee id}` or `S{speaker id}`; speakers have no e-mail). The page selects people by `key` (at most **200** per print; the page keeps the selected keys across pages).

### `GET Badge/GetBadgeTemplates?eventId=5`

The template picker and the Badge Templates page: the system templates first, then the event's own by title (at most 200, not paged). 200 `resultData` = `{ "eventName": "...", "isCompleted": false, "items": [ { "id": 1, "title": "Classic", "isSystem": true, "bodyText": "[NAME]\n[USERROLE]", "textColor": "#000000", "fontSize": 24, "alignment": 2, "hasBackground": false } ] }`.

### `GET Badge/GetBadgeTemplateById?eventId=5&id=9`

200 one template (the fields of an item above). 404 for a template that is neither a system one nor of this event.

### `POST Badge/SaveBadgeTemplate?eventId=5`

`multipart/form-data`; text parts **`title`**, **`bodyText`**, **`textColor`**, **`fontSize`**, **`alignment`** and the optional file part **`image`**:

| Part | Rule |
|---|---|
| `title` | 1 to 100 ("Template Title Is Required And Must Be At Most 100 Characters."); unique among the event's templates and the system ones, any letter case (409 "A Badge Template With This Title Already Exists For This Event.") |
| `bodyText` | 1 to 500 plain text, line breaks kept ("Badge Text Is Required And Must Be At Most 500 Characters.") |
| `textColor` | `#rrggbb` ("Text Color Must Be A Color Like #1A2B3C.") |
| `fontSize` | 12 to 48 ("Font Size Must Be Between 12 And 48.") |
| `alignment` | `1` left, `2` centre, `3` right ("Alignment Must Be Left, Center Or Right.") |
| `image` | optional, `.jpg`, `.jpeg` or `.png` by extension and first bytes, at most 1 MB, declared name at most 100 ("The Background Image Must Be A PNG Or JPEG Image.", "The Background Image Must Be At Most 1 MB.", "The File Name Must Be At Most 100 Characters.") |

201 "Saved Successfully." with `resultData` = the new template id; 400; 403; 404; 409 title exists. (A Completed event does not block it.)

### `DELETE Badge/DeleteBadgeTemplate?eventId=5&id=9`

200 "Deleted Successfully." (confirm first); 404; **409 "A System Badge Template Cannot Be Deleted."** (ids 1 and 2: hide the action when `isSystem`); 403.

### `GET Badge/GetBadgeTemplateImage?eventId=5&id=9`

The background image of a template: `200` `image/png` or `image/jpeg` (load as a blob for the live preview and the template card); 404 when the template has none (`hasBackground` false) or is not of the event.

### `POST Badge/PrintBadges`

Body (**the event is in the body here**, the one exception to the query rule): `{ "eventId": 5, "templateId": 9, "keys": ["A41", "S3"] }`. `keys` 1 to **200**, each `A` or `S` followed by digits, no key twice ("Select Between 1 And 200 People To Print.", "Each Badge Key Must Be A Letter A Or S Followed By A Number.", "A Person Is Selected More Than Once."); `templateId` above 0 and a template of the event or a system one (404); people that are not of the event are skipped, none left: 404 "No Record Found.". Answer: **200** `Content-Type: text/html; charset=utf-8`, a **complete printable HTML document** (one A6 page per badge, print stylesheet, no script, every value HTML-encoded). **Load it with the staff token as a blob (`responseType: 'blob'`), make an object URL and open it in a new tab; the person uses the browser's Print.** Never render it in the app's DOM. Errors are the JSON envelope (400, 401, 403, 404, 500). Needs Read/Write on Badges (a `POST`).

### `GET Badge/PreviewBadge?eventId=5&templateId=9`

The same document for **one sample badge** (the template with the sample values name "Sample Person", the real event name, the event's location, role "Participant"). `200` `text/html; charset=utf-8`, handled like the print answer (blob, new tab); 404; 400. Read Only may call it.

## Summary of the 19 endpoints

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Attendee/GetAttendees?eventId` (+ paging, `ticketId`, `isPaid`, `checkedIn`) | - | 200 `AttendeePage` |
| GET | `Attendee/GetAttendeeById?eventId&id` (`id=0` = blank form) | - | 200 detail |
| POST | `Attendee/SaveAttendee?eventId` | JSON `AttendeeDTO` | 201 new id |
| PUT | `Attendee/UpdateAttendee?eventId&id` | JSON (no `ticketId`) | 200 |
| DELETE | `Attendee/DeleteAttendee?eventId&id` | - | 200 |
| POST | `Attendee/ImportAttendees?eventId` | multipart `file` | 201 counts, 422 row errors |
| GET | `Attendee/GetImportTemplate?eventId` | - | 200 xlsx file |
| GET | `CheckIn/GetCheckIns?eventId` (+ paging and filters) | - | 200 `AttendeePage` |
| POST | `CheckIn/CheckIn?eventId` | JSON `{ attendeeCode }` | 200 `AttendeeRow` |
| PUT | `CheckIn/CheckInAttendee?eventId&id` | - | 200 `AttendeeRow` |
| PUT | `CheckIn/UndoCheckIn?eventId&id` | - | 200 `AttendeeRow` |
| GET | `Badge/GetBadgePeople?eventId` (+ paging, `role`) | - | 200 `BadgePeoplePage` |
| GET | `Badge/GetBadgeTemplates?eventId` | - | 200 list |
| GET | `Badge/GetBadgeTemplateById?eventId&id` | - | 200 template |
| POST | `Badge/SaveBadgeTemplate?eventId` | multipart (`title`, `bodyText`, `textColor`, `fontSize`, `alignment`, `image`) | 201 new id |
| DELETE | `Badge/DeleteBadgeTemplate?eventId&id` | - | 200 |
| GET | `Badge/GetBadgeTemplateImage?eventId&id` | - | 200 image |
| POST | `Badge/PrintBadges` | JSON `{ eventId, templateId, keys }` | 200 `text/html` |
| GET | `Badge/PreviewBadge?eventId&templateId` | - | 200 `text/html` |

(That is 7 + 4 + 8 = 19 endpoints; the design listed 19 actions.)
