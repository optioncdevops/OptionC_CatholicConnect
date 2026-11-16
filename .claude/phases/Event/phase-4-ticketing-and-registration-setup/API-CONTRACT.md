# Phase 4 - API contract for the frontend (`event`): Tickets, Discounts, Registration Settings, Registration Form, Marketing, Send Invitations

Built and tested against the real API and a database (`e2e-phase4.ps1`, 69 / 69 direct and 69 / 69 through the gateway, on the local scratch database; scripts 088 to 091 are still to be applied to the development database, see `LOG.md`). Base URL through the gateway: `http://localhost:5080/event/api/v1/` (direct: `http://localhost:5085/api/v1/`). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `{Controller}/{Action}`; **the event and the row ids go in the query string** (`eventId`, `id`); add and update take a JSON body. There is **no anonymous endpoint**: the public ticket picker, the public price preview and the public `sharing` landing come with phase 5.

## Envelope, rights and common rules

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast titled with the page name ("Tickets", "Registration Form", "Discounts", "Registration Settings", "Marketing", "Send Invitations"); it is Title Case and ends with a period.
- 400 (validation): `statusMessage` "Invalid Request.", `errors` = `[{ "field": "Price", "message": "Ticket Price Must Be Greater Than 0 And At Most 999,999.99." }]` (`field` is the PascalCase DTO property; a question of the form is `Questions[1].Label`). 401 only signs the user out. 403: no right on the page's feature, or Read Only and the action writes. 500: "An Internal Server Error Occurred.".
- Rights (menu features of phase 0): `Ticket/*` needs **Tickets** (6); `Discount/*` **Discounts** (7); `Registration/*` (settings and form) **Registration Form** (5); `Invitation/*` (Marketing and Send Invitations) **Events** (3: the menu has no Marketing feature). Read Only (`accessRight` 2) may call every `GET`; every `POST`, `PUT`, `DELETE` answers 403 for it: hide Add, Edit, Delete, Save and Send.
- **Locks, enforced by the server.** Every write answers **409** "This Event Is Completed And Cannot Be Changed." for a Completed event. The ticket and registration-form writes answer **409** "The Registration Form Module Is Switched Off For This Event." when the event's Registration Form switch is off (Event Settings); the discount writes **409** "The Discounts Module Is Switched Off For This Event." when the Discounts switch is off. The registration settings and the invitations have no switch. Reads still work; the lists return `isCompleted` and `isModuleEnabled`, the other reads `isCompleted`: when either forbids a change, show the page read-only with a short notice.
- An event of another parish, a deleted event, or a row of another event answers **404** "No Record Found." (never data).
- **Never send** `parishId`, `createdBy`, `updatedBy`, an event id in a body, or a ticket code: they are not read.
- Paged lists: query `pageNumber` (default 1), `pageSize` (default 10, 1 to 100), `search` (max 100, a **prefix** match), `sortBy`, `sortDescending` (`true` / `false`); an unknown `sortBy` falls back to the default. `eventId` missing or below 1: 400 "Event Is Required.". Answer `resultData`: `{ "eventName": "...", "isCompleted": false, "isModuleEnabled": true, "items": [...], "totalCount": 3, "pageNumber": 1, "pageSize": 10, "totalPages": 1 }`.
- Dates are `yyyy-MM-dd`, times `HH:mm`, in the **event's time zone** (`timeZoneId` of the ticket list); the server converts them.

## Tickets (`Ticket`, feature 6)

### `GET Ticket/GetTicketTypes`

The Ticket Type select (the parish's list; the default set General Admission, VIP, Early Bird, Student is added on the first call). 200 `resultData`: `[{ "id": 12, "name": "Early Bird" }]` (by name, at most 500).

### `GET Ticket/GetTickets?eventId=5`

`sortBy`: `name` (default, the ticket type name), `price`, `salesStart`. `search`: prefix of the name. 200 `resultData` = the common page plus `numberOfParticipants`, `eventEndDate`, `eventEndTime`, `timeZoneId`, with `items`: `[{ "id": 7, "name": "General Admission", "isPaid": true, "price": 25.00, "quantity": 10, "ticketTypeId": 12, "description": "...", "salesStartDate": "2026-11-15", "salesStartTime": "09:00", "salesEndDate": "2026-11-16", "salesEndTime": "09:00", "minPerOrder": 1, "maxPerOrder": 10, "barcode": "TKAA2JMKS8V7" }]`. `quantity` 0 = show "Unlimited"; `price` 0 with `isPaid` false = "Free". "Tickets Sold" comes with phase 5. An event holds at most 50 tickets.

### `GET Ticket/GetTicketById?eventId=5&id=7`

200 one ticket (the fields of a list row). 404.

### `POST Ticket/SaveTicket?eventId=5` and `PUT Ticket/UpdateTicket?eventId=5&id=7`

| Field | Rule (server, authoritative) |
|---|---|
| `ticketTypeId` | required, a type of `GetTicketTypes` ("Ticket Type Is Required."); one ticket per type per event (409 "This Event Already Has A Ticket Of This Ticket Type."); 422 "The Selected Ticket Type Is Not Valid." for a type that is not the parish's |
| `isPaid` | `true` paid, `false` free (radio Free / Paid) |
| `price` | when paid: above 0, at most 999999.99 ("Ticket Price Must Be Greater Than 0 And At Most 999,999.99."); a number, not formatted text; ignored for a free ticket (stored 0) |
| `quantity` | 0 to 99999, 0 = unlimited ("Available Quantity Must Be Between 0 And 99,999."); the limited quantities of all the tickets may not exceed the event's number of participants (422 "The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event.") |
| `description` | optional, at most 500 ("Ticket Description Must Be At Most 500 Characters.") |
| `salesStartDate`, `salesStartTime`, `salesEndDate`, `salesEndTime` | `yyyy-MM-dd` / `HH:mm` in the event's time zone ("Sales Start Date Is Not A Valid Date.", "Sales Start Time Is Not A Valid Time.", "Sales End Date ...", "Sales End Time ..."); the end after the start ("The Sales Period Must End After It Starts."); the end in the future (on add, or when it changes) and no later than the event's end (422 "The Sales Period Must End In The Future And No Later Than The End Of The Event.": bound the picker by `eventEndDate` / `eventEndTime`) |
| `minPerOrder`, `maxPerOrder` | 1 to 100 ("Tickets Per Order Must Be Between 1 And 100."), min not above max ("Minimum Tickets Per Order Cannot Be More Than The Maximum."), max not above a limited quantity ("Maximum Tickets Per Order Cannot Be More Than The Available Quantity.") |

Answers: Save **201** "Saved Successfully." with `resultData` = the new id (the server generates the code `barcode`); Update **200** "Updated Successfully." (the code never changes); 409 type used, Completed, module off; 422 type, sales period, "An Event Can Have At Most 50 Tickets.", capacity; 404; 400.

### `DELETE Ticket/DeleteTicket?eventId=5&id=7`

200 "Deleted Successfully." (confirm first: **the discounts of the ticket are deleted with it**); 404; 409.

## Discounts (`Discount`, feature 7)

### `GET Discount/GetDiscountTickets?eventId=5`

The Ticket select of the discount form and of the preview: `[{ "id": 7, "name": "General Admission", "isPaid": true, "price": 30.00, "quantity": 10 }]` (by name; an event of another parish gives an empty list). Show only paid tickets as choices for a discount (a free ticket is refused, 422).

### `GET Discount/GetDiscounts?eventId=5`

Sorted by code (`sortDescending` reverses); `search` = prefix of the code. 200 the common page with `items`: `[{ "id": 3, "code": "EARLY", "ticketId": 7, "ticketName": "General Admission", "offerType": 3, "buyQuantity": null, "getQuantity": null, "value": 50.00, "appliesTo": 1, "ticketNumbers": null, "validFrom": null, "validTo": null, "usageLimit": null }]`. Legacy grid: Code, Offer Type, Ticket Category (`ticketName`), Discount Value, Ticket Number; edit and delete per row.

### `GET Discount/GetDiscountById?eventId=5&id=3`

200 one discount (the fields of a list row). 404.

### `POST Discount/SaveDiscount?eventId=5` and `PUT Discount/UpdateDiscount?eventId=5&id=3`

| Field | Rule |
|---|---|
| `ticketId` | required ("Ticket Is Required."); a live ticket of the event (422 "The Selected Ticket Is Not Valid."); a free ticket is refused (422 "The Discount Must Be Less Than The Ticket Price.") |
| `code` | 1 to 30 letters, digits, `-` or `_` ("Discount Code Is Required.", "Discount Code Must Be At Most 30 Characters.", "Discount Code Can Only Contain Letters, Digits, Hyphens And Underscores."); unique in the event, any letter case (409 "A Discount With This Code Already Exists For This Event.") |
| `offerType` | `1` Buy X Get Y Free, `2` Reduction, `3` Percentage ("Offer Type Must Be Buy X Get Y Free, Reduction Or Percentage."); toggles the fields below |
| `buyQuantity`, `getQuantity` | offer 1 only: 1 to 99 each ("Quantity To Buy And Quantity To Get Must Be Between 1 And 99."); of every buy + get tickets of an order, get are free |
| `value` | offer 2: above 0, at most 999999.99 and **below the ticket price** ("Discount Value Must Be Greater Than 0 And At Most 999,999.99.", 422 "The Discount Must Be Less Than The Ticket Price."); offer 3: above 0, at most 100 ("Discount Percentage Must Be Greater Than 0 And At Most 100.") |
| `appliesTo` | offers 2 and 3: `1` All Tickets, `2` Specific Tickets, `3` Ticket Range ("Applies To Must Be All Tickets, Specific Tickets Or A Ticket Range.") |
| `ticketNumbers` | `appliesTo` 2: numbers above 0 separated by commas, no spaces, e.g. `1,2,5` ("Ticket Numbers Must Be Numbers Above 0 Separated By Commas, Like 1,2,5."); 3: `1-10`, first not above second ("Ticket Range Must Be Two Numbers Above 0 Like 1-10, The First Not Above The Second."); at most 30 characters; not above a limited ticket quantity (422 "The Ticket Numbers Cannot Exceed The Ticket Quantity."). A ticket number is the place of the ticket in its sale (1 = the first ticket sold) |
| `validFrom`, `validTo` | optional `yyyy-MM-dd` (the event's time zone, inclusive), to not before from ("Valid From Is Not A Valid Date.", "Valid To Is Not A Valid Date.", "Valid To Cannot Be Before Valid From.") |
| `usageLimit` | optional, 1 to 99999 ("Usage Limit Must Be Between 1 And 99,999."): the most tickets the discount applies to |

The fields of the other offer types are stored empty (`null` in reads). **One discount per ticket number**: an offer 1 discount or "All Tickets" covers every number, so a second discount of the same ticket that meets it answers 409 "Some Of These Tickets Already Have Another Discount.". Answers: Save 201 "Saved Successfully." with the new id; Update 200 "Updated Successfully."; 404; 409; 422; 400.

### `DELETE Discount/DeleteDiscount?eventId=5&id=3`

200 "Deleted Successfully."; 404; 409.

### `GET Discount/GetPricePreview?eventId=5&ticketId=7&quantity=3`

The price box of the discount page (staff preview of an order). `quantity` 1 to 100 (400 "Quantity Must Be Between 1 And 100."), and within the ticket's tickets per order (422 "The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket."). 200 `resultData`: `{ "result": 1, "ticketName": "General Admission", "unitPrice": 30.00, "quantity": 3, "ticketAmount": 90.00, "discountAmount": 45.00, "totalAmount": 45.00, "discountCodes": "EARLY" }` (`discountCodes` null when none applied). The discounts that apply: valid today, Discounts switch on, paid ticket; the order's ticket numbers are 1 to quantity (no ticket is sold before phase 5). 404 for a ticket that is not of the event.

## Registration Settings (`Registration`, feature 5)

### `GET Registration/GetRegistrationSettings?eventId=5`

200 `resultData`: `{ "eventName": "...", "isCompleted": false, "eventStartDate": "2026-11-16", "eventEndDate": "2026-11-16", "isRegistrationEnabled": false, "startDate": null, "endDate": null, "maxRegistrations": 0 }` (the defaults when nothing was saved). 404.

### `PUT Registration/SaveRegistrationSettings?eventId=5`

Body `{ "isRegistrationEnabled": true, "startDate": "2026-11-14", "endDate": "2026-11-16", "maxRegistrations": 20 }`. When enabled both dates are required ("Registration Start Date Is Not A Valid Date.", "Registration End Date Is Not A Valid Date."), end not before start ("Registration End Date Cannot Be Before The Start Date."), end no later than `eventEndDate` (422 "The Registration Period Must End No Later Than The End Date Of The Event."); when disabled the dates are ignored and cleared (as the legacy page). `maxRegistrations` 0 to 99999, 0 = no limit ("Max Registration Count Must Be Between 0 And 99,999."). 200 "Saved Successfully."; 404; 409 Completed; 422; 400.

## Registration Form (`Registration`, feature 5)

### `GET Registration/GetRegistrationForm?eventId=5`

200 `resultData`: `{ "eventName": "...", "isCompleted": false, "isModuleEnabled": true, "title": "Sign Up", "description": null, "questions": [{ "id": 31, "label": "Shirt Size", "inputType": 3, "options": "S,M,L", "isRequired": true, "sortOrder": 1 }] }` (in their order). 404.

### `PUT Registration/SaveRegistrationForm?eventId=5`

Saves the **whole form**: send every question in its order; a question not sent is removed; a kept question sends its `id`, a new one `id: 0`.

```json
{ "title": "Sign Up", "description": "Tell us more.", "questions": [ { "id": 31, "label": "Shirt Size", "inputType": 3, "options": "S,M,L", "isRequired": true }, { "id": 0, "label": "Diet", "inputType": 1, "options": null, "isRequired": false } ] }
```

| Field | Rule |
|---|---|
| `title` | at most 100 ("Form Title Must Be At Most 100 Characters.") |
| `description` | at most 150 ("Form Description Must Be At Most 150 Characters.") |
| `questions` | at most 30 ("A Registration Form Can Have At Most 30 Questions."); field names unique in the form, any letter case ("Each Field Name Can Be Used Only Once In The Form.") |
| `questions[].label` | "Field Name", 1 to 100 ("Field Name Is Required.", "Field Name Must Be At Most 100 Characters.") |
| `questions[].inputType` | `1` Text, `2` Radio Button, `3` Dropdown, `4` Date ("Input Type Must Be Text, Radio Button, Dropdown Or Date.") |
| `questions[].options` | "Input Values" for 2 and 3: 2 to 20 comma separated values of 1 to 50 characters ("Input Values Are Required For A Radio Button Or Dropdown.", "Input Values Must Be 2 To 20 Comma Separated Values Of At Most 50 Characters Each."); ignored for 1 and 4 |
| `questions[].id` | 0 or a question of the event (422 "A Question Of The Form Does Not Belong To This Event."); never negative |

200 "Saved Successfully."; 404; 409 Completed / module off; 422; 400.

### `DELETE Registration/DeleteRegistrationQuestion?eventId=5&id=31`

The trash icon of a question (confirm first). 200 "Deleted Successfully."; 404; 409.

## Marketing (`Invitation`, feature 3)

### `GET Invitation/GetShareLinks?eventId=5`

200 `resultData`: `{ "eventName": "...", "isCompleted": false, "registrationUrl": "http://localhost:5185/registration?eventId=5", "invitationUrl": "http://localhost:5185/sharing?eventId=5", "facebookUrl": "https://www.facebook.com/sharer/sharer.php?u=...", "twitterUrl": "https://twitter.com/intent/tweet?url=...&text=..." }`. Show `registrationUrl` read-only with a Copy button; open `facebookUrl` / `twitterUrl` in a new window. The links point to the public pages of phase 5. 404; 500 when the environment's `EventPortal:PublicBaseUrl` is not set. The legacy hid the Promotions pages of a Completed event: show them read-only.

## Send Invitations (`Invitation`, feature 3)

### `POST Invitation/SendInvitation?eventId=5`

Body `{ "subject": "Parish Feast", "message": "Please come.", "recipients": ["a@example.org", "b@example.org"] }`. `subject` 1 to 150 ("Subject Is Required.", "Subject Must Be At Most 150 Characters."); `message` up to 2000, plain text (the server encodes it and adds the landing link; "Message Must Be At Most 2000 Characters."); `recipients` 1 to 50 addresses ("At Least One Recipient Is Required.", "At Most 50 Recipients Can Be Invited At Once.", "Every Recipient Must Be A Valid Email Address Of At Most 255 Characters.", "A Recipient Is Listed More Than Once."): split the legacy comma-separated box into the array and trim each. An address already invited to the event answers 409 "Some Recipients Have Already Been Invited To This Event." (nothing is saved). **201** with `resultData` `{ "invitationId": 9, "recipientCount": 2, "sentCount": 0 }` and the message "Sent Successfully." (all mails sent), "The Invitation Is Saved But Some Mails Were Not Sent." or "The Invitation Is Saved But The Mails Were Not Sent." (**mail sending is off in every environment for now: expect the last one**). 404; 409 Completed; 400.

### `GET Invitation/GetInvitations?eventId=5`

The history ("Invitation already sent to"): newest first by default; `sortBy=createdAt&sortDescending=false` oldest first, `sortBy=email` by address; `search` = prefix of the address. 200 the common page (`isModuleEnabled` is always true) with `items`: `[{ "id": 14, "invitationId": 9, "email": "a@example.org", "subject": "Parish Feast", "status": 1, "sentAt": null, "createdAt": "2026-11-14T09:12:03.147" }]` (`status` 1 Not Sent, 2 Sent; times UTC without a zone suffix). 404.

## Summary of the 21 endpoints

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Ticket/GetTicketTypes` | - | 200 list |
| GET | `Ticket/GetTickets?eventId` (+ paging) | - | 200 page with event header |
| GET | `Ticket/GetTicketById?eventId&id` | - | 200 ticket |
| POST | `Ticket/SaveTicket?eventId` | `TicketDTO` | 201 new id |
| PUT | `Ticket/UpdateTicket?eventId&id` | `TicketDTO` | 200 |
| DELETE | `Ticket/DeleteTicket?eventId&id` | - | 200 |
| GET | `Discount/GetDiscountTickets?eventId` | - | 200 list |
| GET | `Discount/GetDiscounts?eventId` (+ paging) | - | 200 page with event header |
| GET | `Discount/GetDiscountById?eventId&id` | - | 200 discount |
| GET | `Discount/GetPricePreview?eventId&ticketId&quantity` | - | 200 preview |
| POST | `Discount/SaveDiscount?eventId` | `DiscountDTO` | 201 new id |
| PUT | `Discount/UpdateDiscount?eventId&id` | `DiscountDTO` | 200 |
| DELETE | `Discount/DeleteDiscount?eventId&id` | - | 200 |
| GET | `Registration/GetRegistrationSettings?eventId` | - | 200 settings |
| PUT | `Registration/SaveRegistrationSettings?eventId` | `RegistrationSettingDTO` | 200 |
| GET | `Registration/GetRegistrationForm?eventId` | - | 200 form |
| PUT | `Registration/SaveRegistrationForm?eventId` | `RegistrationFormDTO` | 200 |
| DELETE | `Registration/DeleteRegistrationQuestion?eventId&id` | - | 200 |
| GET | `Invitation/GetShareLinks?eventId` | - | 200 links |
| GET | `Invitation/GetInvitations?eventId` (+ paging) | - | 200 page with event header |
| POST | `Invitation/SendInvitation?eventId` | `InvitationDTO` | 201 counts |

Picking the event: as phase 3 (`?eventId=` from the event view page, otherwise the event picker on `Event/GetEvents`, which needs the Events right).
