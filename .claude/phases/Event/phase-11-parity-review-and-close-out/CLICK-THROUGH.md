# Event service: owner click-through checklist

Collected by phase 11 (2026-11-17). Every case is **Not Run**: only the owner can run a browser click-through, and only the owner moves a row of `Doc/Migration/Event/MAPPING.md` from Tested to Verified. The API side of every phase already passes its end-to-end script on `optionccom_ed` (see each phase `LOG.md`).

## Setup

- Database: `optionccom_ed` only (owner decision 2026-11-17). Nothing is applied to `optionccom_parish`.
- Start the Event API on its https profile (port 5085) and the gateway (port 5080); then `npm run dev` in `Source/Frontend/event` (staff app, port 5185) and `Source/Frontend/event-acutis` (participant app, port 5182).
- Staff sign-in: an organiser account of an organisation with a current licence on `optionccom_ed`. Participant: sign up in the participant app.
- Sign-up answers "Registration Received. Please Sign In To Continue." and goes to Sign In (security review M3); there is no automatic sign-in after sign-up. A used e-mail gives the same answer.
- Mail is off, so no mail arrives; payment is not available (a paid booking stays Pending Payment, E-A.116).
- Mark each case Pass or Fail here and note the page and what you saw; send the Fail rows back.

## Phases 0 to 5 (cases written in each phase's TEST.md, corrected here)

| Id | Case | Expected | Status |
|---|---|---|---|
| P0-1 | Sign in on the `event` app (port 5185) with a staff account of an organisation with a current licence | the menu shows the 8 section headers and 32 pages the API returned; every entry opens a real page (no Not Found, no Coming Soon page remains) | Not Run |
| P0-2 | Switch role (account with two roles) | the menu follows the new role | Not Run |
| P0-3 | Wrong password, then sign out | one error message, the same for a wrong password and an unknown e-mail; the session is cleared | Not Run |
| P0-4 | Change Password: wrong current password, then the right one | the wrong one is refused; the change works; the old password no longer signs in | Not Run |
| P2-1  |  Events list: the four tabs, search, sort, paging, Add, View, Edit, Delete for a Read/Write user and no write controls for a Read Only user  |  Not Run  | Not Run |
| P2-2  |  Event form: create, validation messages, coordinator search, fund-raising and volunteer fields, image upload (type, size, 10 limit), logo, greetings, status buttons, reopen  |  Not Run  | Not Run |
| P2-3  |  Event settings: picker, nine switches, Discounts locked for a Completed event  |  Not Run  | Not Run |
| P2-4  |  Organization profile: pre-filled first load, country then state, save  |  Not Run  | Not Run |
| P2-5  |  Time zone: an event created in another zone shows the same local times after a reload  |  Not Run  | Not Run |
| P3-1  |  Speakers page: list with logos, event picker and `?eventId=`, Add with "New" and with "Existing User" (search, a user already a speaker disabled), Edit, Delete (confirm), logo upload, replace and remove, validation messages  |  Not Run  | Not Run |
| P3-2  |  Sponsors page: list with logos (initials without a logo), Add / Edit with Title or Associate and Amount or In Kind Gifts (the fields switch), Delete, logo  |  Not Run  | Not Run |
| P3-3  |  Photo Gallery: grid newest first, lightbox, Upload (one or several photos, a refused type or size shows the API message), Delete  |  Not Run  | Not Run |
| P3-4  |  A Read Only user sees no Add, Edit, Delete, Upload or Remove on the three pages; a Deny user does not reach the page  |  Not Run  | Not Run |
| P3-5  |  A Completed event, and an event with the module switched off in Event Settings: the pages are read-only and say why  |  Not Run  | Not Run |
| P4-1  |  Tickets: add a free and a paid ticket, the sales dates in the event's time zone, quantities above the participants refused with the message, edit, delete (its discounts go too), the code shown  |  Not Run  | Not Run |
| P4-2  |  Registration Form: add, reorder, edit and remove questions of the four input types, the values of a radio button and a dropdown, save, delete one  |  Not Run  | Not Run |
| P4-3  |  Discounts: the three offer types and the three "applies to" choices switch their fields; overlap, price and quantity messages; the price preview  |  Not Run  | Not Run |
| P4-4  |  Registration Settings: enable with dates bounded by the event end, disable clears them, max count  |  Not Run  | Not Run |
| P4-5  |  Marketing: copy the registration link, Facebook and Twitter open their share pages  |  Not Run  | Not Run |
| P4-6  |  Send Invitations: the not-sent message while mail is off, the history, an address already invited refused  |  Not Run  | Not Run |
| P4-7  |  Read Only and Deny users; a Completed event and the Registration Form / Discounts switches off make the pages read-only  |  Not Run  | Not Run |
| P5-1  |  Anonymous, no sign-in: open `http://localhost:5182/` (Find Events); search by the start of an event name; open the event from the list  |  only public events that have not ended and are not Completed; the landing shows the banner, details, speakers, sponsors and photos (a module switched off in Event Settings hides its part)  | Not Run |
| P5-2  |  Anonymous: on the landing change the quantity of each ticket; open `/sharing?eventId=` and the share link from the staff Marketing page  |  a price preview per line from the server (ticket amount, discount, total, the discount codes); sold-out and not-on-sale tickets are shown as such; the share link opens the same landing  | Not Run |
| P5-3  |  Anonymous: open the landing of an event whose registration is off, deleted or unknown (change `eventId`)  |  the page says the event is not found; no data is shown  | Not Run |
| P5-4  |  Press Checkout without signing in  |  sent to `/sign-in`; after signing in you return to the checkout  | Not Run |
| P5-5 | Sign up with a new e-mail (all required fields, country then state) | the page shows "Registration Received. Please Sign In To Continue." and opens Sign In (no automatic sign-in); signing in with the new account works and the header shows the account menu; signing up again with the same e-mail in any letter case shows the identical message and creates no second account | Not Run |
| P5-6  |  Sign out, sign in with the right password, then with a wrong password and with an unknown e-mail  |  the first signs in; the other two show the same message (no hint which one is wrong)  | Not Run |
| P5-7  |  Change Password: wrong current password, then the right one with a new password that follows the rules, then sign out and in with the new one  |  the wrong current password is refused; the change works; the old password no longer signs in  | Not Run |
| P5-8  |  Verify E-mail (mail is off): send a code, enter a wrong code five times, then another code  |  the API's messages are shown; no code is shown on screen or returned by the API; the page does not stop booking (verification is not required while mail is off)  | Not Run |
| P5-9  |  Checkout of a paid and a free ticket together (quantity 2 or more): one attendee block per ticket; first one pre-filled from the profile; leave a required answer empty, then fill every block  |  the empty required answer is refused with the API's message; the booking is saved with "Saved Successfully."; the totals are the preview's  | Not Run |
| P5-10  |  Booking confirmation of the paid booking  |  booking code, the ticket lines, discounts, totals; status Pending Payment; Pay Now shows the API's 409 message "Online Payment Is Not Available Yet. The Booking Stays Pending Payment." and the booking stays Pending Payment  | Not Run |
| P5-11  |  Book only a free ticket  |  status Confirmed at once; no Pay Now  | Not Run |
| P5-12  |  Refusals at checkout: more tickets than "tickets per order", more than are left, a ticket whose sales period ended, an event whose registration was closed in the meantime  |  the API's messages are shown in the toast; nothing is booked (My Events shows no new booking)  | Not Run |
| P5-13  |  My Events  |  your bookings, newest first, paged; a row opens the booking; only your own bookings are listed  | Not Run |
| P5-14  |  Edit My Details of a booking: change an attendee's name, e-mail and an answer; try to clear a required answer  |  the change is saved with "Updated Successfully."; tickets and amounts do not change; the required answer cannot be cleared; a Completed event cannot be edited  | Not Run |
| P5-15  |  Notifications: after a booking the header bell shows an unread count; open the list; mark one read  |  one notification per booking ("Booking Confirmed" or "Booking Pending Payment"); the count drops after marking read; the list shows only your notifications  | Not Run |
| P5-16  |  Staff app `event` (5185), signed in as staff: open an event (`/events/:id`) and press Orders (or open `/orders?eventId=`)  |  the bookings of the event: Booking Code, Buyer, Tickets, Ticket Count, Booked On, Amount, Discount Codes, Status; sort by Booked On, Buyer, Amount; search by the start of a booking code or the buyer's e-mail; a user without the Registration Form right gets the access message  | Not Run |
| P5-17  |  Refusal: send a participant token to a staff endpoint (for example `GET /event/api/v1/Event/GetEvents` with the token of the portal session)  |  401; and a staff token on a participant endpoint (`ParticipantBooking/GetMyBookings`) is 401 as well  | Not Run |
| P5-18  |  Refusal: with the booking id of another participant, open `/booking-confirmation` or `/edit-my-details` (a second account)  |  the booking is not found (404); nothing of the other participant is shown  | Not Run |
| P5-19  |  Discount rules in a real booking: book more tickets than the usage limit of a discount, and book a second time after the first booking  |  the usage limit counts the tickets already discounted; the ticket numbers continue after the highest sold number (a discount "on tickets 1 to 3" no longer applies to the second booking)  | Not Run |

## Phase 1 (Support Data) - no cases were written in its TEST.md; written here

| Id | Case | Expected | Status |
|---|---|---|---|
| P1-1 | Open each of the 8 lists (Locations, Categories, Event Types, Statuses, Offer Types, Payment Types, Task Categories, Ticket Types): add, edit, delete one row, search, change the page | the API message appears in a toast titled with the page; a duplicate name is refused; the list pages on the server | Not Run |
| P1-2 | Open Countries and States | read-only lists; search works | Not Run |

## Phase 6 (Attendees, Check-in and Badges)

| Id | Case | Expected | Status |
|---|---|---|---|
| P6-1 | Attendees: open the list of an event, filter by ticket type, add an attendee, edit, delete | the list, the add form and the messages work; an attendee of a Cancelled booking is not found | Not Run |
| P6-2 | Import Attendees: download the template, fill two rows, upload, review, import | the rows are listed for review; the import adds them; a bad file is refused with the API's message | Not Run |
| P6-3 | Check-In: check an attendee in by code and manually, then undo | the status changes; the list filters by checked in or not | Not Run |
| P6-4 | Badges: pick attendees, preview and print a badge from a system template; create a custom badge template with a background image | the preview and print page open; the custom template is listed and can be used or deleted | Not Run |

## Phase 7 (Operations)

| Id | Case | Expected | Status |
|---|---|---|---|
| P7-1 | Budgets: add a budget, add expenses (one with an attachment), delete an expense; try an expense above the balance | summary cards update; the attachment downloads; the over-balance expense is refused with the API's message | Not Run |
| P7-2 | Checklist: add tasks, set priority, drag the order, complete and reopen one | the pending and completed lists update and keep their order | Not Run |
| P7-3 | Contact Directory: add a contact, mark a favourite, search, delete | the grid and the messages work | Not Run |
| P7-4 | Live Streaming: add a stream with a join link; as a participant open My Live Streams | the link shows for the participant of the event; there is no Zoom meeting creation (link-only) | Not Run |

## Phase 8 (Donations and In-kind Items)

| Id | Case | Expected | Status |
|---|---|---|---|
| P8-1 | Donations: add a cash, a cheque and a card donation, edit, delete; check the total | the list and the total follow; messages from the API | Not Run |
| P8-2 | In-kind Gifts: add an item, add donor gifts to it, activate and deactivate | the item list and its gift list update; a deactivated item takes no new gift | Not Run |

## Phase 9 (Surveys and Feedback)

| Id | Case | Expected | Status |
|---|---|---|---|
| P9-1 | Surveys: build an event survey with questions, publish it, share it to attendees | it is listed under the event tab; share is recorded Not Sent while mail is off | Not Run |
| P9-2 | Participant app: My Surveys, answer a survey of a Confirmed booking | the answer is saved once; a second attempt is refused | Not Run |
| P9-3 | Survey Results and Respondents of that survey | the answers and the respondents list appear | Not Run |
| P9-4 | Event Evaluations: publish the default evaluation form, evaluate an event, open the results | the form, the saved evaluation and the results page work | Not Run |

## Phase 10 (Dashboard and Calendar)

| Id | Case | Expected | Status |
|---|---|---|---|
| P10-1 | Dashboard: open `/` | cards for events by phase, attendees, bookings, speakers, sponsors, income per currency and the Tasks To Do widget | Not Run |
| P10-2 | Tasks To Do: press Complete on a task | the task leaves the widget; the API message shows | Not Run |
| P10-3 | Events Calendar: open a month, move to the next, open an event from a day | events appear on every day they cover; an event opens its page | Not Run |

## Other, from the security review (owner decisions needed)

| Id | Case | Expected | Status |
|---|---|---|---|
| SEC-1 | In Pilot or Live: open the gateway from the frontend | works only after the gateway has `Cors:AllowOrigin` set to the frontend origin(s); `/swagger` and `/scalar` answer 404 there | Not Run |
| SEC-2 | Request a verification code, enter 5 wrong codes, request a new code, enter the right one | still refused with "Too Many Wrong Codes. Please Try Again Later." until an hour has passed | Not Run |
