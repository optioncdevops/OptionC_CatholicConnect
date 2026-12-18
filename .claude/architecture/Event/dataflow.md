# Event Service - Data flow

> **Scope:** the data flow of the Event service (API port 5085, gateway prefix `/event`; frontend `Source/Frontend/event`, dev port 5185): which page writes which data, through which endpoint, procedure and table, and which other pages, public pages, emails, payments or services reflect it. Written 2026-12-17 from the code (frontend `Source/Frontend/event/src/modules/*`, backend `Source/Backend/src/Services/Event/*` and `Source/Backend/src/Shared/Common/EDCommon`, scripts `Source/Database/2.Script/*_LegacyED.sql` and `Source/Database/Optionccom_ed/*`); the source is the truth, anything not proven in a file is marked **unverified**. Companion notes: `backend.md`, `database.md`, `frontend.md` (rules, settings), `pages.md`, `endpoints.md`, `objects.md`, `features.md`, `tests.md`. Read it to answer "if I add or change X, which page do I use and who shows it".

## 1. How to read this note

### 1.1 Legend

| Mark | Meaning |
|---|---|
| `route` | frontend route of `Source/Frontend/event` (staff app and the public participant portal live in this one app) |
| `Ctl/Action` | API route `api/v1/{Controller}/{Action}` of the Event API |
| `SP#n` | stored procedure and `@ActionId` (a `DefaultNumber` member, 1, 2, 3 ... with no gap); a procedure with no `@ActionId` is named alone |
| `T:` | table. Every Event table is in the database **`optionccom_ed`** (the legacy Event / Donor database, shared with Donor; `appsettings.Development.json`, `ConnectionStrings:ConnString`) |
| tenant | the organisation: in this service the JWT claim `ParishId` / `UserContextData.ParishId` carries the **legacy organisation id** (`dbo.Organizations.OrganizationId`), and every procedure takes `@ParishId` and filters on `dbo.Event.OrgId = @ParishId` (`database.md` sections 1 and 5; `Event.usp_Event_Manage` insert) |
| **reflects** | a page, report, email or service that READS the data (no copy) |
| **unverified** | not proven in a file during this pass |

The Event procedures sit in `Source/Database/2.Script/NNN_Event_*_LegacyED.sql` (and `53x_Event_SearchAllColumns_*`) but are run ONLY against `optionccom_ed` (`-d optionccom_ed`); `optionccom_parish` never has them. Where several scripts redefine one procedure the highest number is the live text (`ls 2.Script | grep Event`), with the caveat in G-1.

A staff write: page -> `services/*Service.ts` -> `hooks/use*.ts` (TanStack mutation) -> `httpClient` -> controller (one return line, `[FeatureAccess(EventFeature.X)]`) -> service (the only try/catch) -> repository -> procedure. Query cache: shared `queryClient` has `staleTime` 30 s and no refetch on focus (`app/config/queryClient.ts`); each module invalidates its own keys (`event-management/events/hooks/useEvents.ts` also invalidates `['events','band']` and `['events','switches']`; tickets also invalidate `['discounts']`, `event-operations/tickets/hooks/useTickets.ts`; cancel order invalidates `['orders','list']`, `orders/hooks/useOrders.ts`). The Dashboard and Calendar do NOT refetch when another module saves; they show the change after 30 s on the next mount or after a reload.

### 1.2 Two audiences, two tokens

| Audience | Sign-in | Token scheme | Menu |
|---|---|---|---|
| Staff (organisers) | `/login` -> `Authentication/SignIn` (or CFR launch `/sso/authorization`) | staff JWT, audience `CatholicConnect.Clients` | `Event.ModuleFeature` x `Event.ModuleRight` of the role (`Event.usp_Authentication_GetUser`) |
| Participants (public attendees) | `/sign-in`, `/sign-up` -> `ParticipantAccount/SignIn|SignUp` | second scheme `Participant`, audience `CatholicConnect.Clients.Participant` (`Security/ParticipantAuthentication.cs`; `Platform/backend.md`) | none: `ParticipantShell` header |

A staff token never opens a participant endpoint and the reverse (different audience).

## 2. Core entities, owners and who reflects them

| Entity | Tables | The ONE write page | Endpoint -> procedure | Reflected by (read only) |
|---|---|---|---|---|
| Organisation licence + staff access | `dbo.Organizations` (`IsEMSAccess`, `DMSStartDate`, `DMSEndDate`), `dbo.UserDetails` (`OrgId`, `IsEMSAccess`, `EMSRoleId`), `dbo.Ref_EventManagerDetails` | NOT in Event: the Acutis portal Organizations / Organization Rights (`../ParishAcutis/dataflow.md` PA-7, PA-8) | - | Event sign-in and menu (`Event.fn_UserMembership`) |
| Support lists (11 nodes per organisation) | `Event.SupportData` (node 1 Location, 2 Category, 3 Event Type, 4 Status, 5 Offer Type, 6 Payment Type, 7 Task Category, 8 Ticket Type, 9 Budget Category, 10 Sponsorship Type, 11 Contact Category), `Event.SupportDataSeed` | Setup pages (`/locations`, `/categories`, `/event-types`, `/statuses`, `/offer-types`, `/payment-types`, `/task-categories`, `/ticket-types`, `/budget-categories`, `/sponsorship-types`, `/contact-categories`); `/countries`, `/states` | `SupportData/Save|Update|DeleteSupportData` -> `Event.usp_SupportData_Manage` (1 to 7) | the event form selects, ticket form, budgets, sponsors, contacts, public page (location name); defaults seeded on the FIRST read of a node |
| Event | `dbo.Event` (the event row, `OrgId`, `StatusId`, `IsArchived`, `IsFundRaising`, `TargetAmount`, `CurrencyCode`), `Event.EventDetail`, `Event.EventSetting` (one row per event), `Event.EventImage`, files | Events (`/events`, `/events/new`, `/events/:id/edit`) | `Event/SaveEvent|UpdateEvent|DeleteEvent|CopyEvent|ArchiveEvent|RestoreEvent|UpdateEventStatus|UpdateGreetings`, `EventFile/UploadEventImages|UploadOrganizerLogo` -> `Event.usp_Event_Manage` (1 insert, 2 update, 3 soft delete, 4 get, 5 list by tab, 6 set status, 7 greetings, 8 coordinators, 9 form options, 10 archive, 11 restore), `Event.usp_Event_Copy`, `Event.usp_EventImage_Manage` (1 to 5) | event band on every event page, Dashboard, Calendar, public Find Events and landing page, Orders, check-in ... (all children hang off `dbo.Event.Id`) |
| Event module switches | `Event.EventSetting` (Checklist, Budget, Donation, InKindGifts, RegistrationForm, Discounts, Sponsors, Speakers, PhotoGallery enabled, all default 1) | Event Settings (`/event-settings?eventId=`) | `EventSetting/UpdateEventSetting` -> `Event.usp_EventSetting_Manage` (1 get, 2 save; -6 for a Completed event) | which tabs the event shows (`event-context/utils/eventTabs.ts`), what the public page shows, which endpoints answer (the procedures check the switch) |
| Registration setup | `Event.RegistrationSetting` (on/off, dates, max registrations), `Event.RegistrationForm`, `Event.RegistrationQuestion` | Registration Form (`/registration-form`) | `Registration/SaveRegistrationSettings|SaveRegistrationForm` -> `Event.usp_RegistrationSetting_Manage` (1, 2), `Event.usp_RegistrationForm_Manage` (1 to 3) | public registration page, checkout questions, attendee forms, attendee import template |
| Tickets | `Event.Ticket` (+ ticket type row in `Event.SupportData` node 8) | Tickets (`/tickets`, `/add-ticket`, `/edit-ticket`) | `Ticket/*` -> `Event.usp_Ticket_Manage` (1 to 6) | public ticket list (remaining, on-sale window), Orders, Attendees, Discounts, Dashboard |
| Discounts | `Event.Discount`, `Event.DiscountRange` | Discounts (`/discounts`, `/add-discount`, `/edit-discount`) | `Discount/*` -> `Event.usp_Discount_Manage` (1 to 7); price rule `Event.fn_TicketOrderDiscount` | public price preview, booking total, staff price preview |
| Speakers, Sponsors, Photos, Live streams | `Event.Speaker`, `Event.Sponsor`, `Event.EventPhoto`, `Event.LiveStream` | `/speakers`, `/sponsors`, `/photo-gallery`, `/live-streaming` (merged tabs of the event) | `Speaker|Sponsor|PhotoGallery|LiveStream/*` -> `Event.usp_Speaker_Manage` (1 to 8), `usp_Sponsor_Manage` (1 to 8), `usp_EventPhoto_Manage` (1 to 4), `usp_LiveStream_Manage` (1 to 6) | public landing page (only when the switch is on), participant "My live streams" |
| Booking (order) | `Event.Booking`, `Event.BookingItem`, `Event.BookingDiscount`, `Event.BookingPayment` | PUBLIC: Checkout (`/checkout`); staff only READ and cancel (Registrations page `/orders`) | `ParticipantBooking/SaveBooking|PayBooking|UpdateAttendees`, `Order/GetOrders|CancelOrder` -> `Event.usp_Booking_Manage` (1 create, 2 my list, 3 my get, 4 update attendees, 5 staff orders), `Event.usp_Payment_Manage` (1 start, 2 complete), `Event.usp_Booking_Cancel` | Orders grid, Dashboard figures, participant My Events, tickets sold / remaining |
| Attendee | `Event.Attendee`, `Event.AttendeeAnswer` (a staff add creates a Confirmed zero-amount booking per person) | Registrations page > Attendees (`/attendees`, `/add-attendee`, `/edit-attendee`, `/import-attendees`) | `Attendee/*` -> `Event.usp_Attendee_Manage` (1 list, 2 get, 3 add, 4 update, 5 delete, 6 import, 7 check in, 8 undo, 9 import template) | Check-In, Badges, Dashboard, survey invitations, participant booking tickets |
| Check-in | `Event.Attendee` check-in columns | Registrations > Check-In (`/check-in`) | `CheckIn/CheckIn|CheckInAttendee|UndoCheckIn` -> `usp_Attendee_Manage` 7, 8 | the same grid, Dashboard attendee cards (**unverified** that Dashboard counts check-ins) |
| Badges | `Event.BadgeTemplate` | Badges (`/badges`, `/badge-templates`, `/add-badge-template`) | `Badge/*` -> `Event.usp_Badge_Manage` (1 to 7) | printed A6 PDF (`Badge/PrintBadges`); people = attendees + speakers |
| Participant account | `Event.Participant`, `Event.ParticipantCode` | PUBLIC `/sign-up`, `/edit-my-details`, `/change-password`, `/verify-email` | `ParticipantAccount/*` -> `Event.usp_Participant_Manage` (1 sign up, 2 sign-in read, 3 profile, 4 change password, 5 save code, 6 verify) | Participants staff list (`/participants`, `ParticipantDirectory/GetParticipants`), booking checkout pre-fill |
| Participant notifications | `Event.ParticipantNotification` | none (written by booking) | `ParticipantNotification/*` -> `usp_ParticipantNotification_Manage` (1 to 3) | the bell of the participant header |
| Donations and pledges | `Event.Donation`, `Event.DonationPledge`, `dbo.Event.IsFundRaising / TargetAmount` | Donations (`/donations`, tab Pledges); public `PublicEvent/Donate` for pledges | `Donation/*` -> `Event.usp_Donation_Manage` (1 to 5), `PublicEvent/Donate` -> `Event.usp_DonationPledge_Manage` (1 add, 2 list, 3 delete) | Dashboard "Collected Amount" (donations only, NOT pledges, NOT ticket revenue), Budgets fund raised |
| In-kind gifts | `Event.InKindItem`, `Event.InKindGift` | In-Kind Gifts (`/in-kind-gifts`) | `InKindItem/*` -> `Event.usp_InKindItem_Manage` (1 to 11) | the same page |
| Budgets and expenses | `Event.Budget`, `Event.Expense` | Budgets (`/budgets`, `/add-budget`, `/edit-budget`) | `Budget/*` -> `Event.usp_Budget_Manage` (1 to 12) | Money tab, event summary |
| Checklist | `Event.ChecklistTask` | Checklist (`/checklist`) | `Checklist/*` -> `Event.usp_Checklist_Manage` (1 to 6, 8, 9) | Dashboard pending / overdue tasks |
| Surveys and evaluations | `dbo.Survey`, `dbo.SurveyQuestion`, `dbo.SurveyOption`, `dbo.SurveyResponse`, `Event.SurveyInvitation` | Surveys (`/surveys`, `/add-survey`, `/edit-survey`), Event Evaluations (`/event-evaluations`) | `Survey|Evaluation/*` -> `Event.usp_EventSurvey_Manage` (1 to 9) | Survey Results, Evaluation Results, participant My Surveys / Answer Survey |
| Invitations | `Event.Invitation`, `Event.InvitationRecipient` | Send Invitations (`/send-invitations`) | `Invitation/SendInvitation` -> `Event.usp_Invitation_Manage` (1 to 4) + mail | the invitation history box; recipients' mailboxes |
| Contacts | `Event.Contact`, `Event.EventContact`, `Event.ContactUserFavourite` | Contact Directory (`/contact-directory`), event Contacts block | `Contact/*` -> `Event.usp_Contact_Manage` (1 to 11) | public landing page contacts block, checklist assignee |
| Staff users | `dbo.UserDetails`, `dbo.Ref_EventManagerDetails` | Users (`/users`, `/add-user`, `/edit-user`) | `User/*` -> `Event.usp_User_Manage` (1 insert, 2 update, 3 delete, 4 get, 5 list, 6 set password) | sign-in, coordinator list, checklist, CFR |
| Roles and rights | `Event.Role` (built-in role 2 "Event Manager"; custom RoleId from 1000), `Event.ModuleRight` (ParishId NULL = default) | Roles (`/roles`), Role Rights (`/role-rights`) | `Role/*` -> `Event.usp_Role_Manage` (1 to 6), `RoleRight/*` -> `Event.usp_RoleRight_Manage` (1 to 3) | menu and every `[FeatureAccess]` of that role |
| Organisation profile | `Event.OrganizationProfile` | Organization Profile (`/organization-profile`) | `OrganizationProfile/*` -> `Event.usp_OrganizationProfile_Manage` (1 to 3) | its own page only (**unverified** whether any email or page reads it) |
| Dashboard and Calendar | none (read) | - | `Dashboard/GetDashboard` -> `Event.usp_Dashboard_Get` (8 result sets), `Dashboard/GetCalendar` -> `Event.usp_Calendar_Get` | `/dashboard`, `/events-calendar` |

## 3. Flow chains

### EV-1 Staff sign-in and the menu
1. `/login` -> `Authentication/SignIn` -> `Event.usp_Authentication_GetUser`: memberships from `Event.fn_UserMembership` = the user's home organisation (`dbo.UserDetails.OrgId`, `EMSRoleId`, `IsEMSAccess = 1`) plus every `dbo.Ref_EventManagerDetails` row, each joined to `Event.Role`; an organisation is ACTIVE only when `dbo.Organizations.IsEMSAccess = 1` and `DMSStartDate <= today <= DMSEndDate` (`161_Event_Role_LegacyED.sql`).
2. The role of the active membership gives the menu from `Event.ModuleFeature` x `Event.ModuleRight` (a parish-specific row beats the default row).
3. The token carries `ParishId` = organisation id; `SwitchRole` changes organisation. `EDCommon` `CfrLaunchRouter.RecordSignInAsync` writes `dbo.UserDetails.LastAppId = 1` (Event) so the CFR launch can send the person to the app they used last.
4. CFR hub launch: `/sso/authorization` -> `Authentication/AuthenticateLaunch` -> `CfrLaunchClient.ExchangeCodeAsync` (EDCommon) -> same sign-in; a user with Donor access only is handed to Donor through `dbo.CfrLaunchTransfer` (2 minute single-use token; only when `CfrLaunch:RedirectToLastApp` is on).
5. Forgot password: `/forgot-password` -> `Authentication/ForgotPassword` -> `Event.usp_PasswordReset_Manage` 1 (`Access.PasswordResetRequests`, token hash) -> mail through `IBackgroundMailOutbox` (queued, sent by `Workers/MailQueueWorker`; nothing is sent while `SMTPMailConfig:SendMailFlag` is 0) -> `/reset-password`.

### EV-2 Setup before the first event
1. Open Setup pages: the FIRST read of a node seeds the default rows for the organisation (`Event.SupportDataSeed`, `usp_SupportData_Manage`); add or rename Locations, Categories, Event Types, Statuses, Ticket Types, Task / Budget / Contact categories, Sponsorship Types.
2. Role Rights: the built-in "Event Manager" has the default rights; create a role (`Role/SaveRole` -> `usp_Role_Manage` 1) and give it rights (`RoleRight/UpdateRoleRights` -> `usp_RoleRight_Manage` 3 -> `Event.ModuleRight`); users with that role see the new menu at next sign-in.
3. Users: `/add-user` -> `User/SaveUser` -> `usp_User_Manage` 1 -> `dbo.UserDetails` (`OrgId`, `IsEMSAccess = 1`, `EMSRoleId`), or a `dbo.Ref_EventManagerDetails` row when the e-mail already has an account in another organisation; then `CfrSyncService.SyncSavedUserAsync` pushes the user to CFR when the organisation is enabled (`User/UserService.cs` lines 146, 214; never blocks the save).
4. Organization Profile (own table, own page).

### EV-3 Create an event and what it provisions
1. Events `/events/new` Save -> `Event/SaveEvent` -> `Event.usp_Event_Manage` 1 (one transaction). Refuses: used name in the organisation (-1); a location / category / status / event type that is not a row of the organisation's `Event.SupportData` (-2); coordinator not an active user of the organisation (-3, picked from `Event/GetCoordinators` = `usp_Event_Manage` 8); bad time zone, end before start or start in the past (-5); Completed status on a new event (-7); unknown currency (-10).
2. Writes `dbo.Event` (times stored UTC from local + time zone), `Event.EventDetail` (participants, tags) and `Event.EventSetting` (ONE default row: every switch on).
3. NO registration, ticket, form or public visibility exists yet: `Event.RegistrationSetting` is created by the first save on Registration Form; the public page shows the event only when registration is enabled (EV-5).
4. Images / organiser logo: `EventFile/UploadEventImages|UploadOrganizerLogo` -> files under `{Doc_BasePath}\Event` (`EventFilePaths`), rows in `Event.EventImage` / `Event.EventDetail.OrganizerLogoFileName`.
5. Appears: Events list (tabs by status and Archived), Calendar, Dashboard cards, the event band on every child page, and (once registration is on) Find Events. Update (`usp_Event_Manage` 2) re-validates the same rules and answers -13 for an archived event; Set status (6) is the one write a Completed event accepts (reopen); Delete (3) soft-deletes; Copy (`usp_Event_Copy`) clones event, detail, settings, registration form, tickets, discounts, speakers, sponsors, in-kind items, budgets, checklist, live streams, contacts and badge templates into a new Planned event (not attendees, orders, donations or photos); Archive (10) hides it from tabs, Dashboard, Calendar and the public page and locks it until Restore (11) (`630_Event_EventArchive_LegacyED.sql`; see G-1).

### EV-4 Event switches decide what the event offers
`/event-settings?eventId=` Save -> `EventSetting/UpdateEventSetting` -> `usp_EventSetting_Manage` 2 -> `Event.EventSetting`. Reflected by: the merged tabs (`eventTabs.ts`: Speakers & Sponsors need `speakersEnabled` / `sponsorsEnabled`, Registration Setup needs `registrationFormEnabled` (Tickets follow it) and `discountsEnabled`, Money needs `budgetEnabled`, `donationEnabled` or `isFundRaising`, `inKindGiftsEnabled`, Photos need `photoGalleryEnabled`, Live Streaming needs an online event that is not completed); `usp_PublicEvent_Manage` (speakers, sponsors, photos, donate button, discount offers are returned only when the switch is on); the child procedures (for example `usp_Donation_Manage` reads `EventSetting`). A Completed event refuses every switch change (-6, script 138). Turning a switch off hides, it deletes nothing.

### EV-5 Open an event for registration (setup of what the public sees)
1. Registration Form `/registration-form`: Settings (enable, start and end date, max registrations) -> `Registration/SaveRegistrationSettings` -> `usp_RegistrationSetting_Manage` 2 (-5 end before start, -10 max above the event capacity) -> `Event.RegistrationSetting`. Questions -> `Registration/SaveRegistrationForm` -> `usp_RegistrationForm_Manage` -> `Event.RegistrationForm`, `Event.RegistrationQuestion` (deleting a question that already has answers is guarded in `usp_RegistrationForm_Manage`).
2. Tickets `/add-ticket`: `Ticket/SaveTicket` -> `usp_Ticket_Manage` 1 (the typed ticket name creates / reuses a node 8 row, `633_Event_TicketName_LegacyED.sql`; price, quantity, min / max per order, sales window, free or paid). A paid ticket needs the organisation payment key (EV-7).
3. Discounts `/add-discount`: `Discount/SaveDiscount` -> `usp_Discount_Manage` 1 (offer type, code, valid dates, ticket numbers) -> `Event.Discount` (+ `DiscountRange`).
4. Public page: `PublicEvent/GetEvents` -> `usp_PublicEvent_Manage` 1 lists events with `RegistrationSetting.IsRegistrationEnabled = 1`, not deleted, not ended, not Completed, not archived; the landing page (2) is open to any active event (registration off shows details, `RegistrationOpen = false`). `RegistrationOpen` also needs today inside the registration dates (event time zone). Tickets (3) show remaining = quantity minus attendees of non-cancelled bookings and the offers valid today; form (5); public images (6). Public addresses carry an ENCRYPTED event token, never the id (`Security/PublicLinkProtector.cs`, `PublicEventService.cs` line 20).

### EV-6 A participant registers and books (the central chain)
1. Find Events `/find-events` or a shared link `/registration` -> read-only public endpoints (EV-5).
2. Sign up `/sign-up` (captcha `ParticipantAccount/GetCaptcha`) -> `ParticipantAccount/SignUp` -> `Event.usp_Participant_Manage` 1 -> `Event.Participant`; sign-in `/sign-in` -> participant token. `SendVerificationCode` -> `usp_Participant_Manage` 5 + mail with the code (`ParticipantAccountService.cs` line 260); `VerifyEmail` -> 6. When `EventPortal:RequireVerifiedEmail` is on an unverified participant cannot book (403).
3. Checkout `/checkout` (tickets, quantities, attendee names, answers to the registration form) -> `ParticipantBooking/SaveBooking` -> `BookingService.SaveBookingAsync`:
   - checks the participant still exists; verified e-mail rule; `HasUnpayableTicketAsync` (a paid ticket whose organisation has no active `dbo.OrganizationPayment` key answers 409 "Online payment is not set up for this event");
   - `Event.usp_Booking_Manage` 1 (one transaction): refuses Completed (-6), registration closed (-15), max registrations (-16), quantity outside min / max (-14), sold out (-17, counts attendees of bookings with `Status <> 3`), ticket not on sale (-20), missing / invalid answers (-18, -19); prices through `Event.fn_TicketOrderDiscount`;
   - writes `Event.Booking` (code `BK` + 10 chars; `Status` 2 Confirmed when the total is 0, else 1 Pending Payment), `Event.BookingItem`, `Event.BookingDiscount`, `Event.Attendee` (code `AT` + 10 chars, ticket numbers continue per ticket), `Event.AttendeeAnswer`, and `Event.ParticipantNotification` ("Booking Confirmed" / "Booking Pending Payment");
   - sends the confirmation mail (`ISmtpMailService.SendMailAsync`, HTML-encoded; a mail not sent is logged only).
4. `/booking-confirmation` shows the booking (`GetMyBookingById` -> `usp_Booking_Manage` 3); `/my-events` lists them (2); `/booking-tickets` shows attendee codes; `/edit-my-details` names -> `UpdateAttendees` -> `usp_Booking_Manage` 4 (tickets and amounts never change).
5. Appears for staff: Registrations > Orders (`Order/GetOrders` -> `usp_Booking_Manage` 5), Attendees / Check-In / Badges lists, Dashboard (confirmed / pending bookings, attendees, revenue of Confirmed bookings), Tickets list ("sold"), Events list (`ParticipantCount`, `ChecklistTotal`), `/participants`.

### EV-7 Pay for a booking (MattMoney)
1. A booking with a total above 0 stays Pending Payment. `/booking-confirmation` Pay Now -> `ParticipantBooking/PayBooking` -> `BookingService.PayBookingAsync`.
2. Gateway: `IPaymentGateway.IsConfigured` (`MattMoney` settings; `MattMoney:UseStub` swaps `StubPaymentGateway` in Development, charges nothing). Not configured -> 409 "Online payment is not available yet", nothing written.
3. `Event.usp_Payment_Manage` 1 starts (reuses an open Started payment of the same amount; an older amount is closed Failed) -> `Event.BookingPayment` Started.
4. `MattMoneyPaymentGateway.ChargeCardAsync` reads the organisation's keys through `dbo.usp_OrganizationPayment_Manage` 1 (written by Acutis > Organizations > Payment, `../ParishAcutis/dataflow.md` PA-10; no key or card not enabled = NotAccepted without a call), charges the card typed on the page (never logged, never stored).
5. `usp_Payment_Manage` 2 completes: result code 0 and amount match -> payment Succeeded and the booking `Pending -> Confirmed` (unless the event Completed meanwhile); anything else -> payment Failed, booking stays Pending Payment, answers Declined / NotAccepted / 503 Unavailable.
6. Appears: Orders status "Confirmed", Dashboard confirmed bookings and revenue, My Events. No mail and no notification row is written on payment success (only the booking save writes them; **unverified** by a full grep of `usp_Payment_Manage` = writes `Event.BookingPayment` and `Event.Booking` only, `sp` scan).
7. There is no refund path in this service: Cancel Booking (EV-8) sets `Status = 3` and "no money is paid back by this action" (`797_Event_Booking_Cancel_LegacyED.sql`).

### EV-8 Staff work the day: attendees, check-in, cancel, badges
1. Attendees `/add-attendee` -> `Attendee/SaveAttendee` -> `usp_Attendee_Manage` 3: one STAFF booking per person (Confirmed, amounts 0, `Source` 2) with attendee and answers; Import (`/import-attendees`, template from `GetImportTemplate` = 9, upload = 6, all rows or none, `Source` 3). Delete (5) is refused for a participant's attendee (-14) or a checked-in one (-15).
2. Check-In `/check-in`: scan or type a code -> `CheckIn/CheckIn` -> `usp_Attendee_Manage` 7 (already checked in -15, Completed -6, unknown code 404); row action Check In / Undo (8, -21 when not checked in).
3. Cancel Booking (Orders row action, Read/Write on Registration Form) -> `PUT Order/CancelOrder?id` -> `Event.usp_Booking_Cancel` -> `Event.Booking.Status = 3`. EVERY count ignores Status 3, so tickets are free again and the figure leaves Dashboard revenue at once; attendees of a cancelled booking become "not found" in get / update / check-in / badges (`122_Event_Attendee_CancelledBooking_LegacyED.sql`). No mail, no participant notification, no refund.
4. Badges: templates `/add-badge-template` -> `Badge/SaveBadgeTemplate` (multipart background image) -> `usp_Badge_Manage` -> `Event.BadgeTemplate`; Print Badges -> `Badge/PrintBadges` builds an A6 document per selected person (attendees and speakers) from live data.

### EV-9 Money side: donations, pledges, budgets, in-kind
1. Fund raising: Event form Fund Raising + Target Amount + Currency -> `dbo.Event.IsFundRaising / TargetAmount / CurrencyCode`.
2. Public "Donate Now" -> `PublicEvent/Donate` (anonymous, public rate limit) -> `usp_DonationPledge_Manage` 1 -> `Event.DonationPledge`. NOTHING IS CHARGED. The pledge shows only in Donations > Pledges (`Donation/GetPledges`, delete `DeletePledge`).
3. Staff record a received donation: Donations `/donations` -> `Donation/SaveDonation` -> `usp_Donation_Manage` 1 -> `Event.Donation` (needs the Donation switch and a non-Completed event). Dashboard "Collected Amount" = `SUM(Event.Donation.Amount)`; pledges and ticket revenue are excluded (`137_Event_DashboardCards_LegacyED.sql`, `141_Event_DonationPledge_LegacyED.sql`).
4. Budgets `/add-budget`, expenses and attachments -> `usp_Budget_Manage` (1 to 12) -> `Event.Budget`, `Event.Expense`; "fund raised" on a budget reads donations.
5. In-kind items and gifts -> `usp_InKindItem_Manage` -> `Event.InKindItem`, `Event.InKindGift`. No link to Donor (see section 6).

### EV-10 Promotion and communication
1. Marketing `/marketing` -> `Invitation/GetShareLinks`: registration, Facebook / Twitter share links and the landing link built from `EventPortal:PublicBaseUrl` with the encrypted event token.
2. Send Invitations `/send-invitations` -> `Invitation/SendInvitation` -> `InvitationService`: `usp_Invitation_Manage` 1 stores the invitation with each recipient Not Sent (a recipient already invited = -1) THEN one mail per recipient through `ISmtpMailService` (landing link appended); sent recipients are marked Sent. With `SendMailFlag = 0` nothing is sent and the answer says so. Shown in the history box (`GetInvitations`).
3. Survey Share (Surveys page) -> `Survey/ShareSurvey` -> `usp_EventSurvey_Manage` -> `Event.SurveyInvitation` rows "Not Sent" per attendee with an e-mail (mail is off by design, decision EV8): the survey appears for the participant in My Surveys (`/my-surveys`, `ParticipantSurvey/*`) ; no email goes out.
4. The only other mail senders are booking confirmation (EV-6), participant verification code and the password reset queue (`MailQueueWorker`).

### EV-11 Surveys, evaluations and what results look like
Survey builder `/add-survey` -> `Survey/SaveSurvey` -> `usp_EventSurvey_Manage` -> `dbo.Survey`, `dbo.SurveyQuestion`, `dbo.SurveyOption` (max 200 surveys, title unique, edit refused once answered); status Draft / Published / Closed (`SetSurveyStatus`). Participant answers `/answer-survey` -> `ParticipantSurvey/SaveMySurvey` -> `dbo.SurveyResponse`. Staff read: Survey Results (`/survey-results`: summary, text answers, respondents, not answered), Evaluation Results (`/event-evaluation-results`). Event Evaluations (`/event-evaluations`, `/evaluate-event`) are surveys tied to an event. There are no separate report pages in Event: reports = Dashboard, Orders and Attendees exports (`event-context/utils/exportAllPages.ts`), Survey / Evaluation results, Budgets.

### EV-12 Dashboard and Calendar (pure readers)
`/dashboard` -> `Dashboard/GetDashboard` -> `usp_Dashboard_Get` (period filter; eight result sets: totals, ongoing / upcoming / past, attendees, confirmed and pending bookings, pending and overdue tasks, speakers, sponsors, cards of at most 5 ongoing and 5 upcoming events with collected amount and top sponsors); archived and deleted events excluded. `/events-calendar` -> `usp_Calendar_Get`. Tiles follow the role's rights (`data.access`, `event dashboard D58`).

### EV-13 CFR (organisation and user push)
Not started in Event: the organisation switch is in Acutis (`../ParishAcutis/dataflow.md` PA-9). Event contributes (a) `UserService` push of a saved staff user (EV-2 step 3), (b) CFR launch sign-in (EV-1 step 4). Code: `Shared/Common/EDCommon`.

## 4. Dependencies, prerequisites and setup order

| To use | You need |
|---|---|
| any Event page | database `optionccom_ed` with `Event` scripts (`2.Script` `104` to `634`, `698`, `797` run ONLY there) and `Optionccom_ed` `001`, `002`, `018`, `043`, `044`, `079` to `081`; `ConnectionStrings:ConnString` pointing at it |
| sign-in | an organisation with Event access and a licence covering today (Acutis Organizations), an account with `IsEMSAccess = 1` and an `Event.Role` (built-in role 2) |
| first event | Support data seeded (open each Setup page once), a coordinator user, a time zone, a Planned status row |
| public registration | `Event.RegistrationSetting` enabled with dates, at least one ticket on sale, event not Completed / archived, `EventPortal:PublicBaseUrl` for links |
| paid tickets | `dbo.OrganizationPayment` active key (Acutis Payment tab), card enabled, `MattMoney:BaseUrl` (+ `UseStub` in Development) |
| mail | `SMTPMailConfig` (`SendMailFlag` 1, server, sender); mail is off in Development |
| files | `ApplicationFilePath:Doc_BasePath` (portal folder `Event`: images, logos, speakers, sponsors, gallery, badge templates, expense attachments, survey images) |
| CFR | `CfrSync` (Event and Donor clients), `CfrLaunch` (`EventAppUrl`, `DonorAppUrl`, `RedirectToLastApp`) |

Setup order for a new customer: (1) Acutis creates the organisation with Event access and a licence window; (2) the Admin signs in to Event; (3) Setup lists; (4) Organization Profile; (5) Roles, Role Rights, Users; (6) Contacts; (7) Event: create, Event Settings, Registration Form, Tickets, Discounts, Speakers, Sponsors, Photos; (8) Publish: registration on, then Marketing / Invitations; (9) event day: Attendees, Check-In, Badges; (10) after: Surveys, Evaluations, Budgets, Donations; set status Completed (locks writes) or Archive.

## 5. Where do I add X

| I want to ... | Use (route) | Note |
|---|---|---|
| a new event | Events `/events/new` | EV-3 |
| make it bookable | Registration Form (on, dates) + Tickets | EV-5; nothing public before this |
| a new ticket type name | typed on the Ticket form, or Ticket Types | creates a node 8 row |
| a discount / promo code | Discounts | applies to PAID tickets only (`fn_TicketOrderDiscount` joins `IsPaid = 1` on the public offers) |
| hide speakers / sponsors / photos publicly | Event Settings switches | hides, keeps data |
| register someone at the door or import a list | Attendees add / import | staff booking, Confirmed, amount 0 |
| check someone in | Check-In | EV-8 |
| remove an order | Orders > Cancel Booking | no refund |
| print badges | Badges | |
| take a donation on the event | Donations (staff) | the public Donate is a pledge only |
| a new staff user / role / rights | Users, Roles, Role Rights | EV-2 |
| a new organisation or license | NOT here: Acutis Organizations | `../ParishAcutis/dataflow.md` PA-7 |
| online payments for an organisation | NOT here: Acutis Organizations > Payment | PA-10 |
| a new list value (location, category ...) | Setup page of that node | seeded per organisation |
| send the event link | Marketing / Send Invitations | needs `EventPortal:PublicBaseUrl` |
| change the public page text | Event form (description, greetings via `UpdateGreetings`), speakers, sponsors, contacts | |
| a new field on the registration form | Registration Form question | appears on checkout, attendee form, import template |
| a new Event page | module under `src/modules`, route in `app/routes/index.tsx`, `EventFeature` id + `Event.ModuleFeature` / `ModuleRight` script, the merged tab entry in `eventTabs.ts` if it belongs to an event | and the notes in both places (CLAUDE.md) |

## 6. Cross-service links

| With | Link | File |
|---|---|---|
| ParishAcutis | organisations, licence window, Event access flag, first Admin, payment keys, CFR switch are created / changed there (`optionccom_ed`) | `Optionccom_ed/064`, `071`, `080` |
| Donor | same database and same `dbo.Organizations` / `dbo.UserDetails` rows, one `dbo.OrganizationCfr`, shared EDCommon library; **no shared event data**: Donor has its own `Donor.Event` (fund-raising events for donors) which is never read by the Event service and vice versa | `Optionccom_ed/013_Donor_Event.sql` line 10 |
| EDCommon | `ICfrSyncService`, `ICfrLaunchClient`, `ICfrLaunchRouter` (`dbo.usp_CfrSync_Manage`, `dbo.usp_UserLastApp_Manage`, `dbo.usp_CfrLaunchTransfer_Manage`) | `Shared/Common/EDCommon` |
| Payments | MattMoney card charge via `dbo.OrganizationPayment` keys | `MattMoneyPaymentGateway.cs` |
| Files | `{Doc_BasePath}\Event` | `Event.API/ServiceExtension.cs` |
| Mail | booking confirmation, invitation, verification code, password reset | `BookingService.cs`, `InvitationService.cs`, `ParticipantAccountService.cs`, `PasswordResetService.cs` |
| Tokens | staff and participant schemes, same signing key as every service | `Platform/backend.md` |
| Reports API / AI | none found (**unverified**: no Event pages in the AI knowledge catalog, which follows the Diocese and Parish portals only) | CLAUDE.md |

## 7. Gotchas (with the proving file)

- **G-1 Script 632 can undo script 630. Repaired by script 931 (2026-12-17, `931_Event_EventArchive_Restore_LegacyED.sql`; written, applied to a local scratch database only: run it on `optionccom_ed`).** `630_Event_EventArchive_LegacyED.sql` adds `IsArchived` and filters archived events in `usp_Dashboard_Get`, `usp_Calendar_Get` and `usp_PublicEvent_Manage`; `632_Event_SponsorshipType_LegacyED.sql` (higher number) re-creates `usp_Dashboard_Get` and `usp_PublicEvent_Manage` and contains NO `IsArchived` (0 matches). Applied in number order, archived events reappear on the Dashboard and on the public page. Check `OBJECT_DEFINITION` on the live database; a fix is a new higher-numbered script. Same family: 631 / 634 (both `usp_Checklist_Manage`, 634 keeps TaskStatus) are fine.
- **G-2 Completed locks, Archive hides.** A Completed event refuses nearly every write (-6); only Set Status (reopen) works. An archived event is read-only (-13) and invisible everywhere until Restore.
- **G-3 Public Donate is not a donation.** `Event.DonationPledge` is excluded from `Event.Donation`, the Dashboard total and the budget fund raised (`141_Event_DonationPledge_LegacyED.sql`).
- **G-4 Cancel does not refund or notify.** `797_Event_Booking_Cancel_LegacyED.sql`; a Succeeded `Event.BookingPayment` stays. A cancelled booking's attendees disappear from check-in and badges (script 122).
- **G-5 Pay does not notify.** Only the booking save sends the mail and the notification row; payment success changes status silently (EV-7).
- **G-6 Survey share and invitations depend on mail.** Survey share never emails (status Not Sent); Send Invitations records first, mails second; with mail off the invitation exists but nothing is delivered.
- **G-7 Tenant is called ParishId.** Code, claims and procedure parameters say `ParishId`; the value is the organisation id; `DioceseId` is 0. Never use the Diocese / Parish meaning (`backend.md` section 1).
- **G-8 Two databases, two copies of Country / State.** Event reads `dbo.Country` / `dbo.State` of `optionccom_ed` (applied by `002_dbo_Reference.sql`, `105_Event_SupportData_LegacyED.sql` line 2), not the Acutis Data Acquisition tables in `optionccom_parish` (**unverified** that anything syncs them).
- **G-9 Licence expiry blocks sign-in, not data.** After `DMSEndDate` the staff cannot sign in (`Event.fn_UserMembership`), but public pages and participants keep working (public procedures do not check the licence, **unverified** for `usp_PublicEvent_Manage`: it joins `dbo.Organizations` but only for the name).
- **G-10 Sold count and capacity.** Remaining tickets and max registrations count attendees of bookings with `Status <> 3` (Pending Payment holds a seat until cancelled); nothing expires a pending booking automatically (no worker found).
- **G-11 Ticket and discount ownership.** One ticket name per event (`UX_Ticket_EventId_TicketTypeId`); discounts apply to paid tickets only.
- **G-12 Order of statuses.** Booking status 1 Pending Payment, 2 Confirmed, 3 Cancelled (`Infrastructure/Models/Output/Booking/BookingResult.cs`).
- **G-13 Event.OrganizationProfile feeds nothing found.** The public page shows `dbo.Organizations.OrganizationName`; profile edits do not change it (**unverified** for the future).
- **G-14 Query cache.** A save elsewhere (for example a ticket price) does not refresh an open Dashboard or Orders page for up to 30 s.
