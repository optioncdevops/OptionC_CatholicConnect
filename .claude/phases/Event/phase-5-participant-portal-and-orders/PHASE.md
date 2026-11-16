# Phase 5 - Participant Portal and Orders

State: Built, pending test (design written and built 2026-11-14; scripts 092 to 095 wait for `optionccom_parish`, the owner's click-through is `Not Run`) | Depends on: 2 (`dbo.Event`, `Event.EventDetail.NumberOfParticipants`, `Event.EventSetting`, `Event.fn_EventIsCompleted`, images), 3 (speakers, sponsors, photos), 4 (tickets, discounts, registration settings and form, share links) | Scope: the public event pages, participant sign-up (e-mail code), sign-in and password, the booking of tickets with the attendees' answers, my events and edit my details, notifications, the staff orders list; the payment provider stays behind an interface (EV6) | Items: 32 (rows of `Doc/Migration/Event/MAPPING.md` with this phase number) plus E-A.24 and E-A.64 (deferred to this phase by phase 4) | New objects: 4 scripts (092 to 095), 8 tables, 1 function, 4 procedures (one re-created), 5 controllers (23 actions), a new frontend app `event-portal` and one staff page (`/orders`)

Started on 2026-11-14 by the owner's instruction ("start implementing next phase") while phase 4 waits for the owner's click-through (the rule "one phase at a time" waived as for phases 3 and 4, `PHASES.md` "Plan changes"). Owner answers of 2026-11-14 (questions of this phase): **the participant portal is a new app `Source/Frontend/event-portal`** (a seventh app on the same Event API; the staff app and the shared code of the six apps are not changed) and **e-mail verification is built (a server-side code) but not required while mail is off** (an unverified account can sign in and book; a setting makes it required when mail is on). Decisions in force: EV1 (tenant = parish; a participant is not of a parish), EV3 (separate participant identity and token), EV6 (payment provider deferred, interface built), EV8 (mail off), EV10 (passwords AES in SQL), EV13 (no legacy data), P2-11 / P4-20 (the anonymous reads come in this phase, for public events only). The legacy procedure bodies are not available (`Inventory/A_event_registration_orders.md` section 3, procedures 14 to 24, 28, 34); every rule below is re-specified from the callers and recorded as a decision P5-n.

## 1. Scope (items)

| Item | Legacy | Disposition | New | State |
|---|---|---|---|---|
| E-A.17 | Page View Booking (`view-orders`) | Build (staff) | `event` app `/orders?eventId=` on `Order/GetOrders` | Migrated |
| E-A.24 | Public sharing landing (`sharing`) | Build (deferred here by phase 4) | `event-portal` `/sharing?eventId=` = the landing | Migrated |
| E-A.36 | Public landing with the ticket picker (`registration`) | Build | `event-portal` `/registration?eventId=` on `PublicEvent/*` | Migrated |
| E-A.37 | Registration summary with the attendees' questions | Build | `event-portal` `/checkout` | Migrated |
| E-A.38 | Confirmation, payment modal, payment return | Build (payment: interface, P5-14) | `event-portal` `/booking-confirmation` on `ParticipantBooking/StartPayment` | Migrated |
| E-A.39 | Participant sign-in | Build | `/sign-in` on `ParticipantAccount/SignIn` | Migrated |
| E-A.40 | Participant sign-up with e-mail OTP | Build (code server-side, P5-3) | `/sign-up`, `/verify-email` | Migrated |
| E-A.41 | Find more events | Build | `/` (`FindEventsPage`) on `PublicEvent/GetEvents` | Migrated |
| E-A.42 | View my events (Zoom join) | Build (Zoom: phase 7 link-only, EV7) | `/my-events` on `ParticipantBooking/GetMyBookings`, `GetMyBookingById` | Migrated |
| E-A.43 | Edit my registration details | Build | `/edit-my-details` on `ParticipantBooking/UpdateAttendees` | Migrated |
| E-A.44 | Participant change password | Build | `/change-password` on `ParticipantAccount/ChangePassword` | Migrated |
| E-A.45 | Notifications | Build | `/notifications` and the header bell on `ParticipantNotification/*` | Migrated |
| E-A.64 | `get-tickets` (anonymous) | Build (deferred here by phase 4) | `PublicEvent/GetTickets` | Migrated |
| E-A.72 | `save-Ticket-Booking` (admin booking, no caller) | Dropped (no caller; the staff booking of attendees is phase 6 "Add attendee") | - | Dropped |
| E-A.73 | `get-registration-Questions` | Build | `PublicEvent/GetRegistrationForm` | Migrated |
| E-A.74 | `get-registration-Questionsforupdate` | Build | `ParticipantBooking/GetMyBookingById` (answers included) | Migrated |
| E-A.75 | `update-Paticipant-details` | Build | `ParticipantBooking/UpdateAttendees` | Migrated |
| E-A.76 | `save-participantregistration-details` | Build (participant, priced by the server, P5-8) | `ParticipantBooking/SaveBooking` | Migrated |
| E-A.77 | `get-my-events` (anonymous) | Build (participant token) | `ParticipantBooking/GetMyBookings` | Migrated |
| E-A.78 | `get-my-events-by-id` | Build | `ParticipantBooking/GetMyBookingById` | Migrated |
| E-A.86 | `get-orders` (no authorization) | Build (staff, feature 5) | `Order/GetOrders` | Migrated |
| E-A.100 | `get-notifications` | Build | `ParticipantNotification/GetNotificationSummary` | Migrated |
| E-A.101 | `get-all-notifications` | Build | `ParticipantNotification/GetNotifications` | Migrated |
| E-A.102 | `emsmake-notification-read` | Build | `ParticipantNotification/MarkNotificationRead` | Migrated |
| E-A.103 | `check-login` | Build | `ParticipantAccount/SignIn` | Migrated |
| E-A.104 | `participant-update-password` | Build (current password required, P5-5) | `ParticipantAccount/ChangePassword` | Migrated |
| E-A.105 | `save-participant-registration` | Build | `ParticipantAccount/SignUp` | Migrated |
| E-A.106 | `verify-email` | Build (code never returned, P5-3) | `ParticipantAccount/SendVerificationCode` | Migrated |
| E-A.107 | `verify-otp` | Build (checked on the server) | `ParticipantAccount/VerifyEmail` | Migrated |
| E-A.108 | `confirmation-email` (anonymous mail relay) | Build as the booking mail (fixed text, mail off) | sent by `SaveBooking` through the mail service | Migrated |
| E-A.109 | `participate-payment` | Build as interface (EV6) | `ParticipantBooking/StartPayment` -> `IPaymentGateway` (stub: not configured) | Migrated |
| E-A.113 | Participant registration end to end | Build | the flow of section 2.5 | Migrated |
| E-A.115 | Ticket sale rules and discount calculation | Build | `Event.fn_TicketOrderDiscount`, `usp_Booking_Manage` 1 | Migrated |
| E-A.116 | Payment flow with gateway redirect and return | Deferred (EV6: provider and signed callback contract from the owner) | `IPaymentGateway` | Deferred |

Session helpers E-A.46 and E-A.47 stay Dropped (`MAPPING.md`). Live streaming join links (Zoom, E-A.42) come with phase 7 (EV7).

## 2. Design

### 2.1 Tables (schema `Event`, rule 0.25: only the Event service uses them)

- **`Event.Participant`** (script `092_Event_Participant.sql`): Id; Email nvarchar(255) (`UX_Participant_Email`, any letter case through the default collation); PasswordEncrypted varbinary(512) (`dbo.usp_Password_Encrypt`, EV10); FirstName, LastName nvarchar(50); MiddleName nvarchar(50) NULL; DateOfBirth date NULL; Gender tinyint NULL (1 Male, 2 Female, 3 Other); Phone nvarchar(20); AddressLine1 nvarchar(100); AddressLine2 nvarchar(100) NULL; City nvarchar(50); StateId int NULL FK `dbo.State`; ZipCode nvarchar(10); CountryId int NULL FK `dbo.Country`; IsEmailVerified bit; IsActive bit; CreatedAt; UpdatedAt.
- **`Event.ParticipantCode`** (092): ParticipantId PK FK; CodeHash varbinary(32) (`HASHBYTES('SHA2_256', id + ':' + code)`; the code itself is never stored); ExpiresAtUtc datetime2(0); Attempts tinyint; CreatedAt. One live code per participant.
- **`Event.ParticipantNotification`** (092): Id; ParticipantId FK; EventId NULL FK; Title nvarchar(100); Message nvarchar(500); IsRead bit; CreatedAt; `IX_ParticipantNotification_ParticipantId_Id (ParticipantId, Id DESC) INCLUDE (IsRead)`.
- **`Event.Booking`** (script `093_Event_Booking.sql`): Id; EventId FK; ParticipantId FK; BookingCode varchar(12) (`BK` + 10 Crockford characters, `UX_Booking_BookingCode`); Status tinyint (1 Pending Payment, 2 Confirmed, 3 Cancelled); TicketAmount, DiscountAmount, TotalAmount decimal(18,2); CreatedAt; UpdatedAt; `IX_Booking_EventId_Id`, `IX_Booking_ParticipantId_Id`.
- **`Event.BookingItem`** (093): Id; BookingId FK; TicketId FK; Quantity smallint; UnitPrice, TicketAmount, DiscountAmount, TotalAmount decimal(18,2); `IX_BookingItem_BookingId`.
- **`Event.BookingDiscount`** (093): (BookingItemId, DiscountId) PK; TicketCount int; Amount decimal(18,2); `IX_BookingDiscount_DiscountId`: the tickets each discount was used for (the usage limit counts them, P5-9).
- **`Event.Attendee`** (093): Id; BookingId FK; BookingItemId FK; EventId FK; TicketId FK; TicketNumber int (the place of the ticket in the sale of its ticket, 1 = first sold, P4-8); AttendeeCode varchar(12) (`AT` + 10 characters, `UX_Attendee_AttendeeCode`; the check-in code of phase 6); FirstName, LastName nvarchar(50); Email nvarchar(255) NULL; CreatedAt; UpdatedAt; `UX_Attendee_TicketId_TicketNumber` (one holder per number), `IX_Attendee_BookingId`, `IX_Attendee_EventId`.
- **`Event.AttendeeAnswer`** (093): (AttendeeId, QuestionId) PK; QuestionId FK `Event.RegistrationQuestion`; Answer nvarchar(1000).

No payment table: a payment row needs the provider's reference and callback contract (EV6); it comes with the provider. No legacy data copied (EV13).

### 2.2 Function and procedures

| Object | Script | ActionIds / shape | Codes |
|---|---|---|---|
| `Event.fn_TicketOrderDiscount(@TicketId, @Price, @FirstNumber, @Quantity, @Today, @DiscountsOn)` | 093 | inline table function: one row per discount that applies to the order (DiscountId, Code, TicketCount, Amount); the ticket numbers of the order are @FirstNumber to @FirstNumber + @Quantity - 1; the usage limit counts the tickets already discounted in live bookings (`Event.BookingDiscount`) | - |
| `Event.usp_Discount_Manage` | 094 (re-created) | unchanged except ActionId 7: priced with the function, the first number after the tickets already sold | as 089 |
| `Event.usp_Participant_Manage` | 092 | 1 sign up, 2 sign-in read (row with `PasswordMatches`), 3 profile, 4 change password, 5 save a code, 6 verify a code | -1 e-mail exists, 0 not found, -3 current password wrong, -4 no live code or expired, -5 wrong code, -7 too many tries |
| `Event.usp_ParticipantNotification_Manage` | 092 | 1 list (page, count), 2 summary (unread count, latest 5), 3 mark read | 0 not of the participant |
| `Event.usp_Booking_Manage` | 093 | 1 create (participant), 2 my bookings (page, count), 3 my booking by id (header, items, attendees, answers), 4 update attendees (participant), 5 orders of an event (staff: header, page, count) | 0 not found, -6 Completed, -15 registration closed, -16 a ticket is not on sale, -17 sold out (ticket quantity, event participants or max registrations), -14 quantity outside the tickets per order, -18 a required answer is missing, -19 an answer is not one of the values of its question, -20 the attendees do not match the quantities |
| `Event.usp_PublicEvent_Manage` | 095 | 1 find events (page, count), 2 event (event row, images, speakers, sponsors, photos), 3 tickets on sale with their offers, 4 price preview, 5 registration form, 6 file name of a public image | 0 not a public event |

`@ActionId` first, in ascending order with no gap (`DefaultNumber` in the repository). Writes: `SET XACT_ABORT ON`, one transaction, `UPDLOCK` on the event row before the capacity checks (two bookings cannot sell the same seat). Unknown ActionId: `THROW 50001`.

### 2.3 Backend (Event service)

| Controller | Auth | Actions |
|---|---|---|
| `PublicEventController` | anonymous (`[AllowAnonymous]` on the class) | `GET GetEvents`, `GET GetEvent?eventId`, `GET GetTickets?eventId`, `GET GetPricePreview?eventId&ticketId&quantity`, `GET GetRegistrationForm?eventId`, `GET GetEventFile?eventId&kind&id`, `GET GetCountries`, `GET GetStates` |
| `ParticipantAccountController` | Participant scheme; `SignUp`, `SignIn` anonymous | `POST SignUp`, `POST SignIn`, `GET GetProfile`, `POST ChangePassword`, `POST SendVerificationCode`, `POST VerifyEmail` |
| `ParticipantBookingController` | Participant scheme | `POST SaveBooking?eventId`, `GET GetMyBookings`, `GET GetMyBookingById?id`, `PUT UpdateAttendees?id`, `POST StartPayment?id` |
| `ParticipantNotificationController` | Participant scheme | `GET GetNotifications`, `GET GetNotificationSummary`, `PUT MarkNotificationRead?id` |
| `OrderController` | staff, `[FeatureAccess(EventFeature.RegistrationForm)]` (the legacy Registrations group, P5-16) | `GET GetOrders?eventId` |

**Participant token (P5-1).** A second JWT bearer scheme `Participant` in the Event API only: the same `JWTSetting` key and issuer, the audience `{JWTSetting:Audience}.Participant`. Every staff endpoint of every service validates the configured audience, so a participant token is refused there (the legacy defect C5). The Event API refuses to start when `JWTSetting:Audience` is empty (otherwise the staff scheme would not check it). Claims (as built): `UserId` = the participant id, `UserName` and `Email` (the e-mail), `FirstName`, `LastName`; no `RoleId`, `ParishId` or `DioceseId`. `UserContextData` reads it as usual (UserId, RoleId 0, ParishId 0). The participant controllers use `[Authorize(AuthenticationSchemes = ParticipantAuth.Scheme)]`.

Services own the only try/catch, `ResultArgs`, `AppLogger`; messages in `EventMessages`; the parish of staff and the participant come from `UserContextData`; no DTO carries a participant id, a parish, an amount, a discount or a ticket number. The mail points (verification code, booking confirmation) go through `ISmtpMailService` (off: logged "skipped"). `IPaymentGateway` (Application contract) with `NotConfiguredPaymentGateway` (Infrastructure); `StartPayment` answers 409 "Online Payment Is Not Available Yet. The Booking Stays Pending Payment." until a provider exists.

### 2.4 Pricing and sale rules (P5-6 to P5-11)

A booking of an event is open when: the event is not deleted and not Completed; registration is enabled (`Event.RegistrationSetting`) and today (the event's time zone) is between its start and end dates; each ticket of the order is live, its sales period contains now (UTC), the quantity is within its tickets per order; the sold tickets plus the order stay within the ticket quantity (0 = unlimited), within the event's number of participants and within the max registrations of the settings (0 = no limit; counted in attendees). Tickets sold = the attendees of the ticket in bookings that are not Cancelled. The ticket numbers of the order continue after the highest number sold of the ticket; the price of each ticket line is `fn_TicketOrderDiscount` over those numbers (the phase 4 rules: reduction at most the price, percentage rounded to cents per ticket, offer 1 gives Get free of every Buy + Get, the usage limit counts the tickets already discounted). The totals are stored; the client sends only `{ ticketId, quantity }` lines and the attendees. A booking with a total of 0 is Confirmed; otherwise Pending Payment (EV6).

### 2.5 Participant flow

`/registration?eventId=` (landing: banner, details, speakers, sponsors, photos, ticket picker with the offers and a server preview per line) -> Checkout -> sign in or sign up (sign-up signs in at once; verification later, P5-3) -> `/checkout` (one attendee block per ticket: first name, last name, e-mail, the form's questions; the first attendee is pre-filled from the profile) -> `SaveBooking` -> `/booking-confirmation` (booking code, totals, status; Pay Now calls `StartPayment`) -> `/my-events`.

### 2.6 Frontend

- **New app `Source/Frontend/event-portal`** (owner answer 2026-11-14; port 5187, package `catholic-connect-event-portal-web`): a copy of the shared app code of `event` with its own session store key, the public layout (header: Find Events, My Events, Notifications bell, account menu with Change Password and Sign Out; no staff menu), and the modules `public-events` (find events, landing, sharing), `participant-account` (sign-in, sign-up, verify e-mail, change password), `bookings` (checkout, confirmation, my events, edit my details), `notifications`. Its shared files are this app's own (it is not one of the six apps of rule F-15; a later shared change decides whether it joins them, open item).
- **Staff app `event`**: module `orders` (`/orders?eventId=` with the event picker; the event page links to it).
- `EventPortal:PublicBaseUrl` Development becomes `http://localhost:5187/` (the share links and mails point to the portal).

### 2.7 Decisions of this phase (defaults, owner to confirm)

| Id | Decision | Why |
|---|---|---|
| P5-1 | Participant tokens use their own audience and scheme; no staff endpoint of any service accepts them; no role claim | legacy C5 |
| P5-2 | A participant is one account per e-mail across parishes (not of a parish); password rules as the staff (8 to 40, upper, lower, digit, symbol) | EV3; one person books in several parishes |
| P5-3 | Verification code: 6 digits from `RandomNumberGenerator`, stored as a SHA-256 hash, 15 minutes, 5 tries, a new code replaces the old; never returned to the browser; sent through the mail service. Owner answer: unverified accounts may sign in and book while mail is off; `EventPortal:RequireVerifiedEmail` (false) makes it required | legacy H7; mail off (EV8) |
| P5-4 | Sign-in answers the same 401 text for an unknown e-mail and a wrong password; no lockout yet (open item 6 of `PHASES.md`) | no user enumeration |
| P5-5 | Change password needs the current password (the legacy reset by id is not reproduced) | legacy H8 |
| P5-6 | A public event: not deleted, registration enabled in its settings; the find list also needs the event not ended and not Completed; a non-public event answers 404 | P2-11, P4-20 |
| P5-7 | The booking is priced by the server only; amounts, discounts and ticket numbers from the browser are not read | legacy C3 |
| P5-8 | Sale limits in section 2.4 checked in one transaction with the event row locked | legacy capacity rules |
| P5-9 | A discount's usage limit counts the tickets it was used for in bookings that are not Cancelled | completes P4-11 |
| P5-10 | One attendee per ticket bought (1 to 100 per booking); each attendee has a first and last name (1 to 50) and an optional e-mail, and answers the event's questions (required ones must be answered; a radio or dropdown answer is one of the values; a date is `yyyy-MM-dd`; text at most 1000) | legacy summary page; P4-15 |
| P5-11 | A free booking is Confirmed at once; a paid one is Pending Payment until a provider confirms it (EV6); no cancel action in this phase (Cancelled is reserved) | legacy C2: never confirm before payment |
| P5-12 | Edit my details changes the attendees' names, e-mails and answers of the participant's own booking while the event is not Completed; tickets and amounts never change | legacy E-A.43 |
| P5-13 | Notifications are written by the booking (one per booking: "Booking Confirmed" or "Booking Pending Payment"); read and mark-read by their participant only | legacy C4 |
| P5-14 | `StartPayment` goes through `IPaymentGateway`; the stub answers "not configured" (409) and writes nothing; the gateway's return is never trusted from the browser (signed server-side callback when the provider comes) | legacy C1, C2; EV6 |
| P5-15 | Public images are served by `PublicEvent/GetEventFile` (kinds Cover, Image, Speaker, Sponsor, Photo) only for a public event and only for its own rows; the module switches of the event hide speakers, sponsors and photos | legacy H11 |
| P5-16 | Orders on the Registration Form right (5): the menu has no Orders feature (legacy group "Registrations"); columns: Booking Code, Buyer, Tickets, Ticket Count, Booked On, Amount, Discount Codes, Status | legacy grid plus code and status |
| P5-17 | The booking mail (E-A.108) is a fixed text to the participant only (the legacy anonymous relay is not reproduced) | legacy H6 |

## 3. Optimisations and legacy defects fixed

| Legacy | New |
|---|---|
| Amounts, discounts and ticket ids of a booking sent by the browser in a GET query string | the server prices the order; POST body with ticket lines and attendees |
| Booking confirmed when the payment token is created; payment return trusted from the query string | Pending until a provider confirms (signed callback, EV6) |
| Participant token accepted by every admin endpoint | own audience and scheme |
| OTP returned to the browser and compared on the client | hashed code on the server, expiry and tries |
| Credentials in the URL, the password returned to the page | POST, no password in any answer |
| Orders, my events and notifications anonymous with any id | scoped to the staff parish or the participant of the token |
| Pipe and semicolon strings for answers | JSON array of attendees with question ids |
| Whole lists paged in the browser | paged, sorted and searched in SQL |

## 4. Work breakdown

- [x] Design (this file); owner answers on the app and the verification
- [x] Database: scripts 092 to 095 applied twice to the scratch database; every ActionId hand-tested; plan check on 100,000 rolled-back rows (`LOG.md`); **not yet applied to `optionccom_parish`**
- [x] Backend: participant scheme, constants, DTOs, results, repositories, services, validators, controllers, DI, Swagger text
- [ ] Tests in the mirrored folders; build 0 / 0 (build 0 / 0 and Event Application tests 539 done; `API.Tests` for the five controllers, the validators and the participant / staff token refusal are not written, the API test count is still 805)
- [ ] End to end: `e2e-phase5.ps1` direct and through the gateway; regression of phases 0 to 4 (not written, not run)
- [ ] `API-CONTRACT.md` (not written)
- [x] Frontend: `event-portal` app; `event` app `orders` module; `npm run check` in both (portal 14 test files, 53 tests)
- [x] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `PHASES.md` (2026-11-14)

## 5. Definition of done

The gates of skill section 6: every row of section 1 Tested, Deferred or Dropped; scripts 092 to 095 applied twice to `optionccom_parish` with the plans confirmed; build 0 / 0 and every test passing; `e2e-phase5.ps1` passing through the gateway; the participant token refused by staff endpoints (and a staff token by participant endpoints); no amount trusted from the browser; `npm run check` in `event` and `event-portal`; the owner's click-through `Not Run` until the owner runs it.
