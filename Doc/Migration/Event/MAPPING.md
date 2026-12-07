# Event migration - MAPPING (checklist)

Generated from the item lists of the inventories in `Inventory/` (one row per legacy item). Volunteer (VMS) is excluded. State words: skill section 3.1; every row starts as `Analyzed` (or `Dropped` / `Deferred` / `Merged` with the reason). Phase numbers are those of `.claude/phases/Event/PHASES.md` (each service numbers its phases from 0). A row changes state in the same change as the code.

| Item | Legacy item | Phase | Disposition | State | Reason / note |
|---|---|---|---|---|---|
| E-A.1 | Event dashboard (`event-dashboard`, Event/Index, API get-event-data via RestSharp, 8 result tables). | 10 | Build | Tested | `event` `/` Dashboard on `Dashboard/GetDashboard` (`Event.usp_Dashboard_Get`, script 116): events by phase, attendees, bookings, checklist, revenue per currency, next events; the sponsors, speakers and donation income of the legacy tables are not built; script 116 applied 2026-11-16 |
| E-A.2 | Events list with tabs All/Ongoing/Upcoming/Past, search, server paging 10 (`view-events`). | 2 | Build | Tested |  |
| E-A.3 | Event create/edit/view form (`event-basic-info`, 25 fields, save-event, get-event-detail-by-id, delete-event). | 2 | Build | Tested |  |
| E-A.4 | Event settings module toggles (`event-settings`, save/get-event-settings in Settings API). | 2 | Build | Tested | Event settings |
| E-A.5 | Organiser change password (`event-change-password`, Donor API Update-password). | 0 | Build | Tested | Organiser change password |
| E-A.6 | Events calendar (`calendar-events`, prototype, no data). | 10 | Build | Tested | `event` `events-calendar` on `Dashboard/GetCalendar` (`Event.usp_Calendar_Get`, script 119, applied to `optionccom_ed` 2026-11-17); month grid of the shared `MonthCalendar`, multi-day events on every day, click opens the event; no event-type filter in the page (the API has it) |
| E-A.7 | Grid sample (`grid-sample`, prototype). | - | Dropped | Dropped | Grid sample prototype |
| E-A.8 | Add event evaluation (`add-event-summary`, event dropdown + free-text answers). | 9 | Build | Tested |  |
| E-A.9 | View events evaluation (`view-events-summary`). | 9 | Build | Tested |  |
| E-A.10 | Cover image upload (`/EMS/Event/UploadFiles`, thumbnail 150x150). | 2 | Build | Tested |  |
| E-A.11 | Organizer logo upload (`/EMS/Event/UploadLogo`). | 2 | Build | Tested |  |
| E-A.12 | Demo actions CreateCustomer/EditCustomer/DeleteCustomer (dead). | - | Dropped | Dropped | Demo actions, dead |
| E-A.13 | Registration settings (`registration-settings`, enable, window, max count). | 4 | Build | Tested | `event` app `/registration-form?eventId=`, tab Registration Settings (`modules/registration-form`, `RegistrationSettingsForm`) |
| E-A.14 | Registration form view (`registration-form-view`, mock). | - | Dropped | Dropped | Mock, replaced by E-A.15 |
| E-A.15 | Create registration form wizard: tickets + registration questions + greetings (`create-registration-form`). | 4 | Build | Tested | `event` app: tickets `/tickets`, `/add-ticket`, `/edit-ticket` (`modules/tickets`); questions `/registration-form`, tab Registration Form (`modules/registration-form`); greetings stay on the event form (phase 2) |
| E-A.16 | Custom registration (`custom-registration`, static mock). | - | Dropped | Dropped | Static mock |
| E-A.17 | View orders / booking (`view-orders`, client grid, get-orders). | 5 | Build | Tested | `event` app `/orders?eventId=` (`modules/orders`, from the Orders button of the event page) on `Order/GetOrders` (P5-16) |
| E-A.18 | View tickets (`view-tickets`, mock). | - | Dropped | Dropped | Static mocks, replaced by ticket setup E-A.15 |
| E-A.19 | Add ticket (`add-ticket`, static mock). | - | Dropped | Dropped | Static mocks, replaced by ticket setup E-A.15 |
| E-A.20 | View discounts with add/edit modal (`view-discounts`). | 4 | Build | Tested | `event` app `/discounts` with the Price Preview card, `/add-discount`, `/edit-discount` (`modules/discounts`; a form page instead of the modal: the form is long, F-21) |
| E-A.21 | Add discount (`add-discount`, static mock). | - | Dropped | Dropped | Static mock, covered by E-A.20 |
| E-A.22 | Marketing: share link, Facebook, Twitter (`marketing`). | 4 | Build | Tested | `Invitation/GetShareLinks` (links from `EventPortal:PublicBaseUrl`, P4-19); `event` app `/marketing` (`modules/promotions`, linked from the event page) |
| E-A.23 | Send invitations (`send-invitation`, mail + history). | 4 | Build | Tested | `Invitation/SendInvitation`, `GetInvitations` (mail off, P4-18); `event` app `/send-invitations` (`modules/promotions`, linked from the event page) |
| E-A.24 | Public sharing landing (`sharing`, invitation link target). | 4 | Build | Tested | `event-acutis` `/sharing?eventId=` (the landing, the same page as `/registration`); the invitation and share links point to it (P5-15) |
| E-A.25 | Print badges attendee selection with role filter (`view-event-badges`). | 6 | Build | Tested |  |
| E-A.26 | Badge template collections (`view-event-badge-templates`, use/delete). | 6 | Build | Tested |  |
| E-A.27 | Add custom badge: background image + CKEditor text + preview (`add-custom-badge`). | 6 | Build | Tested |  |
| E-A.28 | Static badge pages one/two/three (`badge-one`, `badge-two`, `badge-three`). | 6 | Build | Tested |  |
| E-A.29 | Generate and print dynamic badges (`generate-dynamic-event-badges`). | 6 | Build | Tested |  |
| E-A.30 | Check-in attendees list with filters (`view-checkin-attendees`). | 6 | Build | Tested |  |
| E-A.31 | Check-in attendee entry page, scan/manual (`check-in-attendees`). | 6 | Build | Tested |  |
| E-A.32 | Manage attendees list with ticket type filter (`manage-attendees`). | 6 | Build | Tested |  |
| E-A.33 | Add / view attendee detail form (`add-attendees`, save unwired). | 6 | Build | Tested |  |
| E-A.34 | Import attendees: template, upload parse, editable review, import (`import-attendees`, `/EMS/Attendees/UploadFiles`). | 6 | Build | Tested |  |
| E-A.35 | Export blank attendee Excel template (`export-attendees`). | 6 | Build | Tested |  |
| E-A.36 | Public registration landing: banner, speakers, sponsors, gallery, ticket picker with live discounts (`registration`). | 5 | Build | Tested | `event-acutis` `/registration?eventId=` on `PublicEvent/{GetEvent, GetTickets, GetPricePreview, GetEventFile}` (P5-6, P5-15) |
| E-A.37 | Registration summary with participant questions per ticket (`registration-summary`). | 5 | Build | Tested | `event-acutis` `/checkout`: one attendee block per ticket with the form's questions (P5-10) |
| E-A.38 | Registration confirmation, payment modal, payment-return handler (`registration-confirmation`). | 5 | Build | Migrated | `event-acutis` `/booking-confirmation`; Pay Now calls `ParticipantBooking/StartPayment` (MattMoney payment window, `/payment-return` hands the result to `CompletePayment`; 2026-11-18) |
| E-A.39 | Participant sign-in (`participant-login`). | 5 | Build | Tested | `event-acutis` `/sign-in` on `ParticipantAccount/SignIn` (Participant JWT scheme, P5-1, P5-4) |
| E-A.40 | Participant sign-up with e-mail OTP (`user-registration`). | 5 | Build | Tested | `event-acutis` `/sign-up`, `/verify-email` on `ParticipantAccount/{SignUp, SendVerificationCode, VerifyEmail}` (code on the server, not required while mail is off, P5-3; sign-up checks the built-in image captcha, `GetCaptcha`, 2026-12-03) |
| E-A.41 | Find more events (`find-more-events`). | 5 | Build | Tested | `event-acutis` `/` (`FindEventsPage`) on `PublicEvent/GetEvents` |
| E-A.42 | View my events and registrations, Zoom join (`View-My-Events`). | 5 | Build | Tested | `event-acutis` `/my-events` on `ParticipantBooking/{GetMyBookings, GetMyBookingById}`; the Zoom join link comes with phase 7 (EV7) |
| E-A.43 | Edit my registration details (`edit-my-details`). | 5 | Build | Tested | `event-acutis` `/edit-my-details` on `ParticipantBooking/UpdateAttendees` (P5-12) |
| E-A.44 | Participant change password (`participant-change-password`). | 5 | Build | Tested | `event-acutis` `/change-password` on `ParticipantAccount/ChangePassword` (current password required, P5-5) |
| E-A.45 | Participant notifications (`view-notifications`). | 5 | Build | Tested | `event-acutis` `/notifications` and the header bell on `ParticipantNotification/*` (P5-13) |
| E-A.46 | EMSSetSessionStorage helper (anonymous session writer). | - | Dropped | Dropped | Session helpers: replaced by token (anti-forgery) |
| E-A.47 | CheckParticipantUserIDSession helper. | - | Dropped | Dropped | Session helpers: replaced by token (anti-forgery) |
| E-A.48 | Mock grid actions GetRegistration/GetOrders/GetTicketing/GetDiscount/GetManageAttendees/GetAttendeesList (dead). | - | Dropped | Dropped | Dead mock grid actions |
| E-A.49 | `save-event` create/update event. | 2 | Build | Tested |  |
| E-A.50 | `view-events` paged event list by status (anonymous). | 2 | Build | Tested |  |
| E-A.51 | `get-all-event-data` coordinators, categories, statuses. | 2 | Build | Tested |  |
| E-A.52 | `get-coordinators-data` event co-ordinators. | 2 | Build | Tested |  |
| E-A.53 | `get-event-detail-by-id` (anonymous). | 2 | Build | Tested |  |
| E-A.54 | `delete-event`. | 2 | Build | Tested |  |
| E-A.55 | `get-volunteer-detail-by-id`. | 2 | Dropped | Dropped | Volunteer data (VMS) is excluded; phase 2 decision P2-10. |
| E-A.56 | `update-greetings`. | 2 | Build | Tested |  |
| E-A.57 | `update-event-status`. | 2 | Build | Tested |  |
| E-A.58 | `get-event-by-id` (anonymous, DataTable or JSON string). | 2 | Build | Tested |  |
| E-A.59 | `get-event-feedback-by-id`. | 9 | Build | Tested |  |
| E-A.60 | `get-event-feedback`. | 9 | Build | Tested |  |
| E-A.61 | `save-event-feedback` (POST). | 9 | Build | Tested |  |
| E-A.62 | `get-ticketing-details` (anonymous). | 4 | Build | Tested | Staff `Ticket/GetTickets` (paged, phase 4 (`.claude/phases/Event/phase-4-ticketing-and-registration-setup/`)); the anonymous variant is phase 5 (P4-20) |
| E-A.63 | `applyDiscountDetail` price/discount preview (anonymous). | 4 | Build | Tested | Staff `Discount/GetPricePreview` (computed in SQL, P4-12); the anonymous variant is phase 5 |
| E-A.64 | `get-tickets` tickets, discounts, registration flag (anonymous). | 4 | Build | Tested | `PublicEvent/GetTickets` (anonymous; tickets with what is left and their offers of today) |
| E-A.65 | `save-ticket` with barcode generation. | 4 | Build | Tested | `Ticket/SaveTicket`, `UpdateTicket`, `GetTicketTypes`; server ticket code, no image (P4-3) |
| E-A.66 | `delete-ticket`. | 4 | Build | Tested | `Ticket/DeleteTicket` (soft, with its discounts, P4-6) |
| E-A.67 | `get-ticketing-by-id`. | 4 | Build | Tested | `Ticket/GetTicketById` |
| E-A.68 | `GetCustomQuestions` / `SaveCustomQuestions` (no route, dead). | - | Dropped | Dropped | Dead, no route |
| E-A.69 | `save-custom-question` (POST). | 4 | Build | Tested | `Registration/SaveRegistrationForm` (the whole form, P4-14) |
| E-A.70 | `get-custom-question`. | 4 | Build | Tested | `Registration/GetRegistrationForm` |
| E-A.71 | `Delete-custom-question`. | 4 | Build | Tested | `Registration/DeleteRegistrationQuestion` |
| E-A.72 | `save-Ticket-Booking` (admin booking, no caller). | 5 | Dropped | Dropped | No caller; the staff booking of attendees is "Add attendee" of phase 6 |
| E-A.73 | `get-registration-Questions`. | 5 | Build | Tested | `PublicEvent/GetRegistrationForm` |
| E-A.74 | `get-registration-Questionsforupdate`. | 5 | Build | Tested | `ParticipantBooking/GetMyBookingById` (the answers and the event's questions are included) |
| E-A.75 | `update-Paticipant-details`. | 5 | Build | Tested | `ParticipantBooking/UpdateAttendees` (P5-12) |
| E-A.76 | `save-participantregistration-details` (anonymous, creates booking). | 5 | Build | Tested | `ParticipantBooking/SaveBooking` (participant token; priced and numbered by the server, P5-7, P5-8, P5-10, P5-11) |
| E-A.77 | `get-my-events` (anonymous). | 5 | Build | Tested | `ParticipantBooking/GetMyBookings` (participant token, scoped to the participant) |
| E-A.78 | `get-my-events-by-id`. | 5 | Build | Tested | `ParticipantBooking/GetMyBookingById` (another participant's booking is 404) |
| E-A.79 | `get-attendees-details` check-in list. | 6 | Build | Tested |  |
| E-A.80 | `get-manage-attendees-details`. | 6 | Build | Tested |  |
| E-A.81 | `get-attendees-details-by-id`. | 6 | Build | Tested |  |
| E-A.82 | `delete-attendees`. | 6 | Build | Tested |  |
| E-A.83 | `set-checkin`. | 6 | Build | Tested |  |
| E-A.84 | `import-attendees` (API). | 6 | Build | Tested |  |
| E-A.85 | `save-eventregistration-details` (staff registration, no caller). | 6 | Build | Migrated | Staff registration, no caller: replaced by phase 6 Add Attendee (`Attendee/SaveAttendee`); no separate action built (re-check 2026-11-19) |
| E-A.86 | `get-orders` (no authorization). | 5 | Build | Tested | `Order/GetOrders` (staff, Registration Form right 5, scoped to the parish, P5-16) |
| E-A.87 | `get-discounts-details`. | 4 | Build | Tested | `Discount/GetDiscounts` (paged) and `GetDiscountTickets` |
| E-A.88 | `get-discounts-details-by-id`. | 4 | Build | Tested | `Discount/GetDiscountById` |
| E-A.89 | `save-discounts`. | 4 | Build | Tested | `Discount/SaveDiscount`, `UpdateDiscount` |
| E-A.90 | `delete-discounts`. | 4 | Build | Tested | `Discount/DeleteDiscount` (soft) |
| E-A.91 | `get-event-badges-details`. | 6 | Build | Tested |  |
| E-A.92 | `upload-files` (badge image). | 6 | Build | Tested |  |
| E-A.93 | `save-badges-info`. | 6 | Build | Tested |  |
| E-A.94 | `customize-template-badges`. | 6 | Build | Tested |  |
| E-A.95 | `preview-badges`. | 6 | Build | Tested |  |
| E-A.96 | `update-preview-badges`. | 6 | Build | Tested |  |
| E-A.97 | `generate-dynamic-badges`. | 6 | Build | Tested |  |
| E-A.98 | `view-template`. | 6 | Build | Tested |  |
| E-A.99 | `delete-event-template`. | 6 | Build | Tested |  |
| E-A.100 | `get-notifications` (no authorization). | 5 | Build | Tested | `ParticipantNotification/GetNotificationSummary` |
| E-A.101 | `get-all-notifications` (no authorization). | 5 | Build | Tested | `ParticipantNotification/GetNotifications` |
| E-A.102 | `emsmake-notification-read` (no authorization). | 5 | Build | Tested | `ParticipantNotification/MarkNotificationRead` (only the participant's own) |
| E-A.103 | `check-login` participant login and JWT (anonymous). | 5 | Build | Tested | `ParticipantAccount/SignIn` |
| E-A.104 | `participant-update-password` (anonymous). | 5 | Build | Tested | `ParticipantAccount/ChangePassword` (current password required, P5-5) |
| E-A.105 | `save-participant-registration` (anonymous). | 5 | Build | Tested | `ParticipantAccount/SignUp` (signs in at once; built-in image captcha checked first, 2026-12-03) |
| E-A.106 | `verify-email` OTP mail (anonymous). | 5 | Build | Tested | `ParticipantAccount/SendVerificationCode` (hashed 6-digit code, never returned, P5-3) |
| E-A.107 | `verify-otp` (anonymous). | 5 | Build | Tested | `ParticipantAccount/VerifyEmail` (checked on the server) |
| E-A.108 | `confirmation-email` (anonymous). | 5 | Build | Tested | The booking mail: a fixed text to the participant, sent by `SaveBooking` through the mail service (off: logged, P5-17) |
| E-A.109 | `participate-payment` payment record + gateway token + ConfirmBooking. | 5 | Build | Migrated | `ParticipantBooking/StartPayment` through `IPaymentGateway` (`MattMoneyPaymentGateway`; script 131; the booking is confirmed only by `CompletePayment`, never on start; 2026-11-18) |
| E-A.110 | `mail-sent-invitations`. | 4 | Build | Tested | `Invitation/SendInvitation` (one call with E-A.111; mail off: recipients stored Not Sent, P4-18) |
| E-A.111 | `save-send-invitations`. | 4 | Build | Tested | `Invitation/SendInvitation` |
| E-A.112 | `get-send-invitations-details`. | 4 | Build | Tested | `Invitation/GetInvitations` (paged) |
| E-A.113 | Participant registration end to end (paid and free). | 5 | Build | Migrated | The flow of `PHASE.md` section 2.5; free bookings are Confirmed, paid ones stay Pending Payment (P5-11); not yet clicked through |
| E-A.114 | Event lifecycle, status and menu gating. | 2 | Build | Tested |  |
| E-A.115 | Ticket sale rules and discount calculation. | 5 | Build | Tested | `Event.fn_TicketOrderDiscount` and `usp_Booking_Manage` 1 (P5-7 to P5-9) |
| E-A.116 | Payment flow with gateway redirect and return handler. | 5 | Build | Migrated | Built 2026-11-18 as the legacy did (token call, payment window, browser return); MattMoney gives no signed callback, so the server checks the return (own Started payment, result 0, stored amount, idempotent); a signed callback stays open (EV6) |
| E-A.117 | Attendee check-in flow. | 6 | Build | Tested |  |
| E-B.1 | MVC page Speakers `/speakers`: card list with add/edit modal, logo upload, existing-user toggle. | 3 | Build | Tested | `event` app `/speakers`, `/add-speaker`, `/edit-speaker` (`modules/speakers`) |
| E-B.2 | MVC `/add-speaker` static mock (orphan). | - | Dropped | Dropped | Mock / stub |
| E-B.3 | MVC `GetSpeakers` stub, hard-coded names (dead). | - | Dropped | Dropped | Mock / stub |
| E-B.4 | MVC `UploadFiles` speaker logo upload to `EMSSpeakers` (and public `SaveUniqueFile` helper). | 3 | Build | Tested | Speaker/UploadSpeakerLogo, GetSpeakerLogo, DeleteSpeakerLogo (server names, Events/Speakers; the public SaveUniqueFile helper not reproduced) |
| E-B.5 | API `get-speakers-details` (anonymous) `[EMS].[SpeakersDetails]` 1. | 3 | Build | Tested | Speaker/GetSpeakers (staff, paged, event header); the anonymous public list is deferred to phase 5 (P3-11) |
| E-B.6 | API `get-speakers-by-id` `SpeakersDetails` 5. | 3 | Build | Tested | Speaker/GetSpeakerById |
| E-B.7 | API `get-existing-speakers` `[EMS].[GetExistingSpeakers]`. | 3 | Build | Tested | Speaker/GetExistingUsers (active users of the parish, paged, isSpeaker; P3-15) |
| E-B.8 | API `save-speakers` (GET) `SpeakersDetails` 2, new or existing-user variant. | 3 | Build | Tested | Speaker/SaveSpeaker, UpdateSpeaker (typed or existing user, P3-2) |
| E-B.9 | API `delete-speakers` `SpeakersDetails` 3. | 3 | Build | Tested | Speaker/DeleteSpeaker (soft, P3-8) |
| E-B.10 | MVC page Sponsors `/sponsor-list`: logo cards, add/edit modal, amount or in-kind. | 3 | Build | Tested | `event` app `/sponsors`, `/add-sponsor`, `/edit-sponsor` (`modules/sponsors`) |
| E-B.11 | MVC `/add-sponsor` static mock (orphan). | - | Dropped | Dropped | Mock |
| E-B.12 | MVC `UploadFiles` sponsor logo upload to `EMSSponsors` (and `SaveUniqueFile`). | 3 | Build | Tested | Sponsor/UploadSponsorLogo, GetSponsorLogo, DeleteSponsorLogo (Events/Sponsors) |
| E-B.13 | API `get-sponsors-details` (anonymous) `[EMS].[SponsorsDetails]` 1. | 3 | Build | Tested | Sponsor/GetSponsors (staff, paged, event header); the anonymous public list is deferred to phase 5 (P3-11) |
| E-B.14 | API `get-sponsors-by-id` 5. | 3 | Build | Tested | Sponsor/GetSponsorById |
| E-B.15 | API `save-sponsors` (GET) 2. | 3 | Build | Tested | Sponsor/SaveSponsor, UpdateSponsor (amount or in kind, P3-4) |
| E-B.16 | API `delete-sponsors` 3. | 3 | Build | Tested | Sponsor/DeleteSponsor (soft, P3-8) |
| E-B.17 | MVC page View Budgets `/view-budgets`: summary cards, grid, multi delete. | 7 | Build | Tested |  |
| E-B.18 | MVC page Add/Edit Budget `/add-budget` with expense (payment) grid and modal, attachment. | 7 | Build | Tested |  |
| E-B.19 | MVC `/add-payment` static mock (orphan). | - | Dropped | Dropped | Mock / stub |
| E-B.20 | MVC `/payment-details` static mock (orphan, calls stub). | - | Dropped | Dropped | Mock / stub |
| E-B.21 | MVC `GetPaymentDetails` stub (dead). | - | Dropped | Dropped | Mock / stub |
| E-B.22 | MVC `UploadFiles` payment attachment upload to `EMSPaymentAttachment` (and `SaveUniqueFile`). | 7 | Build | Tested |  |
| E-B.23 | API `get-budget-details` `[EMS].[BudgetDetails]` 1. | 7 | Build | Tested |  |
| E-B.24 | API `get-budget-detail-by-id` 5. | 7 | Build | Tested |  |
| E-B.25 | API `save-budget` 2 (returns new id). | 7 | Build | Tested |  |
| E-B.26 | API `get-budget` 4 (all budgets, dropdown). | 7 | Build | Tested |  |
| E-B.27 | API `delete-budget` 3 (csv ids). | 7 | Build | Tested |  |
| E-B.28 | API `save-payment` `[EMS].[SavePayementDetails]` 2 (over-balance rule -1). | 7 | Build | Tested |  |
| E-B.29 | API `get-payment-details` 1. | 7 | Build | Tested |  |
| E-B.30 | API `get-payment-details-by-id` 5. | 7 | Build | Tested |  |
| E-B.31 | API `delete-payment` 3. | 7 | Build | Tested |  |
| E-B.32 | MVC page Checklist `/view-checklist`: pending/completed lists, drag order, side panel, quick add. | 7 | Build | Tested |  |
| E-B.33 | MVC `/add-checklist` static mock (orphan). | - | Dropped | Dropped | Mock / stub / backup view |
| E-B.34 | MVC `GetCheckList` stub (dead). | - | Dropped | Dropped | Mock / stub / backup view |
| E-B.35 | MVC `Checklist_bkp-on-21-jul-2021.cshtml` backup view (dead). | - | Dropped | Dropped | Mock / stub / backup view |
| E-B.36 | API `get-check-list-details` `[EMS].[CheckListDetails]` 1 (DataSet). | 7 | Build | Tested |  |
| E-B.37 | API `get-check-list-by-id` 5. | 7 | Build | Tested |  |
| E-B.38 | API `save-check-list` 2 (return -1 / -99 / N volunteers). | 7 | Build | Tested |  |
| E-B.39 | API `delete-check-list` 3. | 7 | Build | Tested |  |
| E-B.40 | API `set-priority-check-list` 6. | 7 | Build | Tested |  |
| E-B.41 | API `setas-completed` 7 / 8. | 7 | Build | Tested |  |
| E-B.42 | API `save-sort-order` `[EMS].[SaveSortOrder]`. | 7 | Build | Tested |  |
| E-B.43 | API `get-checklist-by-filter` (dashboard widget) `[EMS].[GetDashboardEventsData]` 2. | 7 | Build | Tested | Dashboard widget `Tasks To Do` (10 most urgent pending tasks, Complete button via `Checklist/SetTaskCompleted`); filter and sort dropped; script 120 applied 2026-11-17, e2e E10-71 to E10-76 Pass |
| E-B.44 | MVC page Contact Directory `/contact-directory`: grid with search, favourites, volunteers merged. | 7 | Build | Tested |  |
| E-B.45 | MVC page Add/Edit Contact `/add-contact-directory`. | 7 | Build | Tested |  |
| E-B.46 | MVC `GetContactDirectory` stub (dead). | - | Dropped | Dropped | Stub |
| E-B.47 | API `get-directory-details` `[EMS].[ContactDirectoryDetails]` 1 / 5 (DataSet). | 7 | Build | Tested |  |
| E-B.48 | API `save-contact-directory` (POST) 2. | 7 | Build | Tested |  |
| E-B.49 | API `get-category-details-contact` `[EMS].[SaveCategory]` 1. | 7 | Build | Tested |  |
| E-B.50 | API `delete-contact` (DELETE) 3. | 7 | Build | Tested |  |
| E-B.51 | API `set-priority-contact-list` (PUT) 6. | 7 | Build | Tested |  |
| E-B.52 | API `set-priority-volunteer-contact-list` (PUT) 6. | 7 | Build | Tested |  |
| E-B.53 | MVC page Donations `/view-donation`: grid and add/edit modal (cash, cheque, card). | 8 | Build | Tested |  |
| E-B.54 | MVC `/add-donation` static mock (orphan). | - | Dropped | Dropped | Mock / defective copy |
| E-B.55 | MVC `/view-inkind-item` defective copy of donations page (dead). | - | Dropped | Dropped | Mock / defective copy |
| E-B.56 | MVC page In Kind Gifts `/add-inkind-item`: item grid, add/edit modal, donor details modal, activate/deactivate. | 8 | Build | Tested |  |
| E-B.57 | MVC `GetDonation` stub (dead). | - | Dropped | Dropped | Stub |
| E-B.58 | API `get-ems-donation` `[EMS].[DonationsDetails]` 1. | 8 | Build | Tested |  |
| E-B.59 | API `get-ems-donation-details` 5. | 8 | Build | Tested |  |
| E-B.60 | API `save-ems-donation` 2 (type field mismatch). | 8 | Build | Tested |  |
| E-B.61 | API `delete-ems-donation` 3. | 8 | Build | Tested |  |
| E-B.62 | API `get-event-donation-inkind-items` `[EMS].[DonationInKindItems]` 1. | 8 | Build | Tested |  |
| E-B.63 | API `get-donation-item-by-id` 5. | 8 | Build | Tested |  |
| E-B.64 | API `save-donation-item` 2. | 8 | Build | Tested |  |
| E-B.65 | API `get-donation-inkinddetails-byid` 6 (donor gifts). | 8 | Build | Tested |  |
| E-B.66 | API `delete-donation-item` 3. | 8 | Build | Tested |  |
| E-B.67 | API `deactivate-donation-inkind-detailsById` 7. | 8 | Build | Tested |  |
| E-B.68 | MVC page View Live Streaming `/view-live-stream`: grid and add/edit modal, join. | 7 | Build | Tested | Live stream: link-only model, Zoom API deferred |
| E-B.69 | MVC `ZoomIndex` Web SDK join page (client-side signature with key and secret). | 7 | Build | Migrated | Live stream: link-only model, Zoom API deferred |
| E-B.70 | MVC `ZoomMeeting` SDK meeting page (uses VMS CDN files). | 7 | Build | Migrated | Live stream: link-only model, Zoom API deferred |
| E-B.71 | MVC `CreateZoom` `/add-live-stream` legacy server-side meeting creation (hard-coded credentials). | 7 | Build | Migrated | Live stream: link-only model, Zoom API deferred |
| E-B.72 | MVC `NewLiveStreaming` `/create-live-stream` legacy full-page form (volunteer layout). | 7 | Build | Migrated | Live stream: link-only model, Zoom API deferred |
| E-B.73 | MVC `DeleteZoom` `/delete-live-stream` legacy delete. | 7 | Build | Migrated | Live stream: link-only model, Zoom API deferred |
| E-B.74 | API `get-ems-live-streaming` `[EMS].[ZoomDetails_CRUD]` 1. | 7 | Build | Tested | Live stream: link-only model, Zoom API deferred |
| E-B.75 | API `savezoom-live-stream` creates Zoom meeting (api.zoom.us) then row, 2. | 7 | Build | Migrated | Live stream: link-only model, Zoom API deferred |
| E-B.76 | API `delete-zoom-meetings` 4. | 7 | Build | Tested | Live stream: link-only model, Zoom API deferred |
| E-B.77 | API `get-zoommeeting-by-id` 3. | 7 | Build | Tested | Live stream: link-only model, Zoom API deferred |
| E-B.78 | MVC page Add/Edit Organization Profile `/add-organization-profile`. | 2 | Build | Tested |  |
| E-B.79 | MVC `/organization-profile` list route (no view file, broken). | - | Dropped | Dropped | Broken route, no view |
| E-B.80 | MVC `GetOrganizationProfile` stub (dead). | - | Dropped | Dropped | Stub |
| E-B.81 | API `get-organization-add-data` `[EMS].[OrganizationProfileDetails]` 1 (4 lookups). | 2 | Build | Tested |  |
| E-B.82 | API `save-organization-profile` 2. | 2 | Build | Tested |  |
| E-B.83 | MVC page Photo Gallery `/view-photo-gallery`: thumbnails, lightbox, delete. | 3 | Build | Tested | `event` app `/photo-gallery` (`modules/photo-gallery`; no thumbnails, P3-7) |
| E-B.84 | MVC page Upload `/add-gallery` (Dropzone). | 3 | Build | Tested | Upload Photos card of `/photo-gallery` |
| E-B.85 | MVC `SaveUniqueFile` `/EMS/PhotoGallery/SaveUniqueFile` upload, thumbnail, `[EMS].[Event_PhotoGallery]`. | 3 | Build | Tested | PhotoGallery/UploadPhotos (1 to 10 files, server names, Events/Gallery, 200 per event; no thumbnail, P3-6, P3-7) |
| E-B.86 | API `get-photo-gallery` (anonymous) `[EMS].[Event_GetPhotoGallery]` 1. | 3 | Build | Tested | PhotoGallery/GetPhotos, GetPhoto (staff); the anonymous public view is deferred to phase 5 (P3-11) |
| E-B.87 | API `delete-photo-gallery` 2. | 3 | Build | Tested | PhotoGallery/DeletePhoto (row and file, P3-8) |
| E-B.88 | MVC page Post Event Survey list `/event-survey` (event and default tabs, share modal). | 9 | Build | Tested |  |
| E-B.89 | MVC page Survey builder `/admin-event-survey`. | 9 | Build | Tested |  |
| E-B.90 | MVC page Survey answers `/event-survey-question-details` (data from Donor API). | 9 | Build | Tested |  |
| E-B.91 | MVC public page `/participant-survey`. | 9 | Build | Tested |  |
| E-B.92 | MVC `/add-post-evaluation` static mock (orphan). | 9 | Build | Migrated |  |
| E-B.93 | MVC `SurveyImageUpload` survey picture upload to `EventSurvey\<org>` (and `SaveSuveyImageFile`). | 9 | Build | Tested |  |
| E-B.94 | API `save-admin-event-survey` (POST) `[EMS].[SaveEventSurveyDetails]` 2. | 9 | Build | Tested |  |
| E-B.95 | API `fetch-event-survey` 1 (DataSet). | 9 | Build | Tested |  |
| E-B.96 | API `delete-event-survey` (DELETE) 3 (survey or question). | 9 | Build | Tested |  |
| E-B.97 | API `fetch-admin-event-survey` (POST, anonymous) `[EMS].[FetchEventSurvey]`. | 9 | Build | Tested |  |
| E-B.98 | API `share-event-survey` sends email per recipient. | 9 | Build | Tested |  |
| E-B.99 | API `save-participant-survey` (POST, anonymous) `[EMS].[SaveParticipantSurvey]`. | 9 | Build | Tested |  |
| E-B.100 | MVC `/category-view` (Event Type, Category). | 1 | Build | Tested |  |
| E-B.101 | MVC `/country-view`. | 1 | Build | Tested |  |
| E-B.102 | MVC `/event-type-view`. | 1 | Build | Tested |  |
| E-B.103 | MVC `/locations-view`. | 1 | Build | Tested |  |
| E-B.104 | MVC `/offer-type-view`. | 1 | Build | Tested |  |
| E-B.105 | MVC `/payment-type-view`. | 1 | Build | Tested |  |
| E-B.106 | MVC `/state-view`. | 1 | Build | Tested |  |
| E-B.107 | MVC `/status-view`. | 1 | Build | Tested |  |
| E-B.108 | MVC `/task-category-view`. | 1 | Build | Tested |  |
| E-B.109 | MVC `/ticket-type-view`. | 1 | Build | Tested |  |
| E-B.110 | API `get-locations-details`. | 1 | Build | Tested |  |
| E-B.111 | API `save-locations`. | 1 | Build | Tested |  |
| E-B.112 | API `delete-locations`. | 1 | Build | Tested |  |
| E-B.113 | API `get-category-details`. | 1 | Build | Tested |  |
| E-B.114 | API `save-category`. | 1 | Build | Tested |  |
| E-B.115 | API `delete-category`. | 1 | Build | Tested |  |
| E-B.116 | API `get-state-details`. | 1 | Build | Tested |  |
| E-B.117 | API `save-state`. | 1 | Dropped | Dropped | Global list, maintained in the ParishAcutis app; read only in Event (phase 1 decision P1-1). |
| E-B.118 | API `delete-state`. | 1 | Dropped | Dropped | Global list, maintained in the ParishAcutis app; read only in Event (phase 1 decision P1-1). |
| E-B.119 | API `get-country-details`. | 1 | Build | Tested |  |
| E-B.120 | API `save-country`. | 1 | Dropped | Dropped | Global list, maintained in the ParishAcutis app; read only in Event (phase 1 decision P1-1). |
| E-B.121 | API `delete-country`. | 1 | Dropped | Dropped | Global list, maintained in the ParishAcutis app; read only in Event (phase 1 decision P1-1). |
| E-B.122 | API `get-status-details`. | 1 | Build | Tested |  |
| E-B.123 | API `save-status`. | 1 | Build | Tested |  |
| E-B.124 | API `delete-status`. | 1 | Build | Tested |  |
| E-B.125 | API `get-event-type-details`. | 1 | Build | Tested |  |
| E-B.126 | API `save-event-type`. | 1 | Build | Tested |  |
| E-B.127 | API `delete-event-type`. | 1 | Build | Tested |  |
| E-B.128 | API `get-offer-type-details`. | 1 | Build | Tested |  |
| E-B.129 | API `save-offer-type`. | 1 | Build | Tested |  |
| E-B.130 | API `delete-offer-type`. | 1 | Build | Tested |  |
| E-B.131 | API `get-payment-type-details`. | 1 | Build | Tested |  |
| E-B.132 | API `save-payment-type`. | 1 | Build | Tested |  |
| E-B.133 | API `delete-payment-type`. | 1 | Build | Tested |  |
| E-B.134 | API `get-task-category-details`. | 1 | Build | Tested |  |
| E-B.135 | API `save-task-category`. | 1 | Build | Tested |  |
| E-B.136 | API `delete-task-category`. | 1 | Build | Tested |  |
| E-B.137 | API `get-tickettype-details`. | 1 | Build | Tested |  |
| E-B.138 | API `save-tickettype`. | 1 | Build | Tested |  |
| E-B.139 | API `delete-tickettype`. | 1 | Build | Tested |  |
| E-B.140 | MVC EMS home dashboard view `Event/Index.cshtml` (route `event-dashboard`, data from `get-event-data`). | 10 | Build | Tested |  |
| E-B.141 | MVC Events Calendar `/calendar-events` + `calendars-data.js`. | 10 | Build | Tested | see E-A.6 |
| E-B.142 | MVC Event Settings page `/event-settings` (feature toggles, part-A controller). | 2 | Build | Tested |  |
| E-B.143 | API `get-event-dashboard-data` `[EMS].[GetDashboardEventsData_V1]` 1. | 10 | Build | Tested | `Dashboard/GetDashboard` and `Dashboard/GetCalendar` (the calendar rows, ActionId 1 of the legacy procedure; script 119 applied 2026-11-17) |
| E-B.144 | API `get-event-data` same 2 (returns DataSet). | 10 | Build | Tested |  |
| E-B.145 | API `get-basic-grid-data` `[EMS].[GetBasicData]` (demo, dead). | - | Dropped | Dropped | Demo, dead |
| E-B.146 | API `ems-access-info` `[EMS].[GetEMSRoleAndAccess]`. | 0 | Build | Tested |  |
| E-B.147 | API `save-event-settings` `[EMS].[SaveEventSettings]` 2. | 2 | Build | Tested |  |
| E-B.148 | API `get-event-settings` 1. | 2 | Build | Tested |  |
| E-B.149 | API `save-registration-settings` `EMS.SaveRegistrationSettings` 2 (consumer is part A). | 4 | Build | Tested | `Registration/SaveRegistrationSettings` |
| E-B.150 | API `get-registration-settings` 1. | 4 | Build | Tested | `Registration/GetRegistrationSettings` |
| E-B.151 | Layout `_LayoutEMS.cshtml` + `_ViewStart.cshtml` (session hidden fields, session check, app switcher). | 0 | Build | Migrated |  |
| E-B.152 | Menu `_LayoutEMSMenu.cshtml` (main menu, Data Acquisition group). | 0 | Build | Migrated |  |
| E-B.153 | Event menu `_GetEventMenuNavaigation.cshtml` (feature flags show/hide). | 0 | Build | Migrated |  |
| E-B.154 | Shared partial `_EventInfo.cshtml` (event header, preview link). | 0 | Build | Migrated |  |
| E-B.155 | Shared partials `_NoRecords`, `_JsGridFiles`, `_TostUIGridCSS`, `_TostUIGridJs`, `_PageLoader`, `_ViewImports`. | 0 | Build | Migrated |  |
| E-B.156 | Orphans: `_LayoutEMS._old.cshtml`, `Event/Index - Old.cshtml`, `EventTest/*` (3 views), `Event/GridView.cshtml` (demo). | - | Dropped | Dropped | Orphan views |
| E-B.157 | Script `dashboard.js` (checklist widget filter/sort/complete, only calendar and old dashboard). | 10 | Build | Tested | see E-B.43 |



**Note (2026-11-18): phase 12 Users has no row here.** It is a new feature requested by the owner (an Event Manager adds the staff who work on the events of the organisation), not a migration of a legacy page: the legacy EMS created its users in the CHMS / EcoSystem portals (`dbo.RegisterUser`, `dbo.SaveOrganizations`). Its rules are re-specified in `.claude/phases/Event/phase-12-users/PHASE.md`; the item count above (274) is unchanged.
