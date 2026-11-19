# Event Service - Frontend

> **Scope:** The Event frontend app (Source/Frontend/event, dev port 5185) - its own copy of the Catholic Connect React app, trimmed to the Event API (gateway prefix /event): what it contains, how it is run and what is still a placeholder. Read it before building a page, hook or service for Event; update it in the same change.

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-15) is `.claude/architecture/Platform/frontend.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it will call is `backend.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/event` (one of the six API apps: the shared app code plus this API's own module; the staff side of the Event API. The public participant side is the app `event-acutis`, section 2.1) |
| Package | `catholic-connect-event-web` |
| Dev server | `http://localhost:5185` (`npm run dev`, strict port) |
| API | `Event` through the gateway: `API_PREFIX.event = 'event'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('event', '{Controller}', '{Action}')` -> `/event/api/v1/{Controller}/{Action}` |
| Backend | `Source/Backend/src/Services/Event`, port of the API host in `backend.md` |

## 2. What the app contains

**Moved to `pages.md` next to this file (same text, 2026-11-17, so that this note stays short): the inventory of the app's modules, pages, routes, services and types. Open it when you add or change a page, a route or a service call; a change of that kind is made there.**

## 2.1 The participant portal app `event-acutis` (phase 5)

The public side of the Event API is the app `Source/Frontend/event-acutis` (built in phase 5 as `event-portal`, a seventh app, owner answer of 2026-11-14; on 2026-11-16 the owner had it moved into the `event-acutis` folder and `event-portal` removed). It calls the Event API, not the EventAcutis API, so the staff app and the shared code of the apps are not changed by it.

| Item | Value |
|---|---|
| App folder / package | `Source/Frontend/event-acutis`, `catholic-connect-event-acutis-web` (the API app `event` is the staff app; this one has no staff menu) |
| Dev server | `http://localhost:5182` (`npm run dev`, strict port); `EventPortal:PublicBaseUrl` of the Event API Development settings is `http://localhost:5182/`, so the share links and mails point to it |
| API | `Event` through the gateway: `API_PREFIX.event = 'event'` (the only key); anonymous reads `PublicEvent/*`, participant calls `ParticipantAccount/*`, `ParticipantBooking/*`, `ParticipantNotification/*` with the participant token |
| Session | its own store key `cc-portal-session` (never shares a session with the staff app); the participant token is sent only to these controllers |
| Shared code | its own copy of the shared app code of `event` (components, data layer, tooling); **it is not one of the six apps of rule F-15**: whether it joins the shared set is an open item. One portal-only shared converter, `formatMoney(amount, currencyCode?)` in `src/app/utilities/format.ts` |
| Layout | the public layout: header with Find Events, My Events, the Notifications bell and an account menu (Change Password, Sign Out); no staff menu; `appConfig.moduleTitle` "Event Portal", `signInPath` `/sign-in` |

| Module | Routes | Calls |
|---|---|---|
| `public-events` | `/` (`FindEventsPage`), `/registration?eventId=` and `/sharing?eventId=` (both `EventLandingPage` (an event the API answers 404 for, missing or not open for registration, shows one "Event Not Open For Registration" message, 2026-11-18): hero band with countdown, details, tabs for speakers, sponsors and photos (since 2026-11-19, see `pages.md`), the ticket picker `TicketPicker` with the offers and a server price preview per line) | `PublicEvent/{GetEvents, GetEvent, GetTickets, GetPricePreview, GetRegistrationForm, GetEventFile}` |
| `participant-account` | `/sign-in`, `/sign-up` (with `GetCountries` / `GetStates`; after Save the page shows the API message and goes to `/sign-in`, no session is made: M3), `/verify-email`, `/change-password` | `ParticipantAccount/{SignIn, SignUp, GetProfile, ChangePassword, SendVerificationCode, VerifyEmail}`, `PublicEvent/{GetCountries, GetStates}` |
| `bookings` | `/checkout` (one attendee block per ticket with the form's questions, the first pre-filled from the profile), `/booking-confirmation` (booking code, totals, status, Pay Now: opens the MattMoney page in a payment window, `PaymentModal` with `FrameEmbed`), `/payment-return` (where MattMoney sends the participant back: `PaymentReturnPage` hands `Id`, `RefId`, `ResultCode`, `ResultDetails`, `TotalAmount` to `ParticipantBooking/CompletePayment` once, shows the API's answer unchanged and, inside the frame, posts it to the confirmation page, which closes the window and reads the booking again), `/my-events`, `/edit-my-details` | `ParticipantBooking/{SaveBooking, GetMyBookings, GetMyBookingById, UpdateAttendees, StartPayment}` |
| `participant-live-streams` (phase 7) | `/my-live-streams` (`MyLiveStreamsPage`: the live streams of the event of one booking, `{ bookingId }` in the router state, client-side table with title, times in the event's time zone, meeting id, passcode and Join (new tab); reached from the **Live Streams** item of the My Events row menu, shown only for a Confirmed booking of an online event (`hasLiveStreams`)) | `ParticipantBooking/GetMyLiveStreams` |
| `notifications` | `/notifications` and the header bell | `ParticipantNotification/{GetNotifications, GetNotificationSummary, MarkNotificationRead}` |

`npm run check` passes (typecheck, ESLint 0 warnings, build). The portal pages have not been run in a browser yet.

## 3. When the screen is built

- Build a module `src/modules/{feature}/` with the layout of rule F-1 (`index.ts`, `pages/` and `pages/partials/`, `types/`, `validators/`, `services/`, `hooks/`, `utils/`, `routes/index.tsx`; the phase 2 and 3 modules are the pattern), lazy routes spread into `app/routes/index.tsx`, pages made of shared components only, and remove its path from `modules/placeholder` (the menu comes from the API).
- The module's own service calls `httpClient` through `apiPath('event', ...)`, unwraps the envelope and returns the API's `statusMessage` with the data for the toast (F-11); no mock branch (F-9); lists are bound on the server (`PageQuery` / `PagedResult<T>`, F-14). (Corrected 2026-11-13: this section still described the old `app/services` + mock layout; the code follows F-1 / F-9.)
- Routes and field names follow the real controller (`endpoints.md`), not a guess.

## 4. Run

```powershell
cd Source/Frontend/event
npm install
npm run dev      # http://localhost:5185 (real Event API through the gateway: start the gateway on 5080 and the Event API on 5085)
npm run check    # tsc -b + eslint + vite build, zero warnings (the frontend has no tests)
```

## 5. Open items

- The screens come with the phases of `.claude/phases/Event/PHASES.md`; the checklist is `Doc/Migration/Event/MAPPING.md`. The browser click-through of sign-in, role switch and the Coming Soon pages is for the owner (`.claude/phases/Event/phase-0-foundation/TEST.md`, `Not Run`).
- Phase 3 pages (Speakers, Sponsors, Photo Gallery) are checked by `npm run check` only: the owner's click-through against the API (`.claude/phases/Event/phase-3-content/TEST.md`) is `Not Run`. Each of the three modules and `event-settings` carries its own copy of the small event picker (a module never imports another module, F-1); a shared generic picker would need a change in all six apps.
- Phase 4 pages (Tickets, Discounts, Registration Form, Marketing, Send Invitations) pass `npm run check` and an agent click-through against the API on the scratch database (2026-11-14, `LOG.md` [browser]; not covered: the Completed lock and a Read Only role); the owner click-through (`TEST.md`) is `Not Run`. The shared `Select` has no `autoFocus`, so the first control of the ticket and discount forms is a `NativeSelect` (short lists) and the settings form starts with a checkbox, not a switch; adding `autoFocus` to `Select` would be a six-app change.
- Phase 5 pages (the staff Orders page and the whole `event-portal` app) pass `npm run check` only: no browser test of the portal yet and the owner's click-through (`.claude/phases/Event/phase-5-participant-portal-and-orders/TEST.md`) is `Not Run`. Open: whether `event-portal` joins the shared set of rule F-15 (today it is its own copy, byte-identical checks do not cover it), and a shared money converter in the six apps (`formatMoney` exists in the portal only). Payment (Pay Now) answers 409 until a provider exists (EV6).
- Phase 7 pages (Budgets, Checklist, Contact Directory, Live Streaming and the portal's My Live Streams) pass `npm run check` only (2026-11-16): the API of phase 7 could not be called on the dev database yet, so no browser click-through, no Completed lock or Read Only check, and the owner's `TEST.md` is `Not Run`. Open: a shared money converter (`amountText` is a feature util of `budgets`; a shared one would be a change in all apps), `GetExpenseById` is unused, and the portal module has no validator file (nothing to validate).
- The shared `src/app` code of this app is older than the one of `parish` and `diocese` (audit of 2026-11-13, `Platform/frontend.md`): the forgot-password and auto-login pieces the Parish app has are not in this app.
- The shared `src/app` code is copied into every app: a change to it must be made in all of them (rule F-15).
- The shared code of this app is behind `parish` (found 2026-11-12): the brand-theme commit `1faf9e8` was never applied here (layout pieces, `sessionNotice`, the brand logo, `ForgotPasswordPage`, the `font-heading` token; about 24 shared files differ). See the Platform frontend open items. The shared changes of 2026-11-13 (`IconButton` `badge`, `AppLayout` `headerActions`) were made here as the same edits in the drifted copies (`IconButton.tsx` keeps `size-10`, `AppLayout.tsx` its un-branded shell).
- Every message shown comes from the API (rule F-11): when a service exists it returns `ApiResult` (`data`, `statusCode`, `statusMessage`) and the page calls `notify.result(pageTitle, result)` / `notify.failure(pageTitle, error)`.

- Cards and page width (2026-11-16, rule F-28): the shell uses the full width and every screen is layered with `PrimaryCard` / `SecondaryCard` / `TertiaryCard` (`FormSection` and `DataTable` take a `level`); filter bars sit in a `PrimaryCard`. Shared files are identical to `parish`.
- Form controls (2026-11-17, shared in all six apps; detail in `../Platform/frontend.md`, "Form controls (2026-11-17)"): `DataTable` always puts the `actionsColumn` first (left-aligned); date, time and date-time fields open the browser picker on a click, icon at the end; `FileUpload` is one compact row with an `Avatar` `preview`; Address Line 1 and 2 are two side-by-side textareas in one `FormAddressLines` row (ids `txtaAddressLine1`, `txtaAddressLine2` ...); `RichTextEditor` is restyled (this app has no rich text field). The page is in `pages.md` (row "Form controls").

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../Platform/frontend.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.

- **Row actions as icons (2026-11-16, owner request; shared since 2026-11-17):** the `event`-only first-column version (`actionsFirst`, ids `ibtn{Action}{Table}{rowId}`) is gone; `RowActions.tsx` and `DataTable.tsx` are the shared copies of `parish` (icon buttons, at most four, the rest in a "More Actions" menu, always the first column since 2026-11-17; each item carries its own `id`, the event list items are `menuItemViewEvent`, `menuItemEditEvent`, `menuItemDeleteEvent`).
- **Unified Directory restyle rolled out (2026-11-17, owner instruction, from `parish` / `diocese`):** the shared components, `designSystem/theme/base.css`, `public/web.config` and `inputFormat.ts` are byte-copies of `parish` (Platform note, "Diocese differences"); all modules follow it: Save before Cancel (Send, Share and Save Order first), `FormActions variant="inline"` for dialogs and for edit pages with a card below the form (the events form is `inline` on edit and `bar` on add, `FormGrid cols={event ? 4 : 3}`), the invalid-submit toast takes the list, filters are a `FilterBar` above the table (attendees, check-in, badges, support data, surveys), child lists are a `SecondaryCard` with the Add button in its header (registration questions, survey questions) with `TertiaryCard` items, tables inside a primary card are `level="secondary"`, `FormGrid cols` set so no row is orphaned, `PageHeader` first on the dashboard. "Is Required." messages added to the validators of badges, budgets, contacts, discounts, events, live streaming, registration form, sponsors, tickets and the login e-mail. Left out on purpose: the `inputFormat` masks. Open: the login page has no control ids, placeholders or Forgot Password link; the "Choose An Event" pickers stay cards. `npm run check` passes.

- **Shared fixes of 2026-11-18 (Event review, rule F-15, details in `../Platform/frontend.md`):** profile menu stacking and width, client-side validation shown inline only (a refused submit scrolls to and focuses the first invalid field, no toast), one reserved message line under every field, wider table search box, `TextField` `startSymbol` / `endSymbol`, dark-mode logo chip, one highlighted menu entry with `NAV_ACTIVE_FOR` in `nav.ts`, Title Case 404 and empty title, `useUnsavedChangesGuard` / `UnsavedChangesDialog`. The `event` module pages can fill `NAV_ACTIVE_FOR` (`src/app/components/layout/nav.ts`) and use the guard and the `TextField` symbols.

- **Users page (phase 12, owner request 2026-11-18):** new module `src/modules/users` (list, add and edit form, Set Password dialog; see `pages.md`), route registered in `src/app/routes/index.tsx` (`userRoutes`), no shared file changed (the icon `UsersRound` is already in `navIcons.ts`), so no other app is touched. `npm run check` passes with zero warnings; not walked in a browser. The page needs the Event API with script 130 on `optionccom_ed`; before that the menu has no Users entry.

Payment window (2026-11-18, `event-acutis` only): `app/components/ui/FrameEmbed.tsx`, `app/utilities/frameContext.ts` (`isInFrame`, `postToParent`) and `limitText` in `app/utilities/valueConvert.ts` are new in this app's own copy of the shared code (not in the byte-identical set).

Tickets (2026-11-18, `event-acutis` only): new in this app's own copy of the shared code: `app/components/ui/QrCode.tsx`, `app/utilities/printPage.ts`, `print:hidden` on `PageHeader` and the `PortalLayout` header; new dependency `qrcode` (+ `@types/qrcode`). Module `bookings`: `TicketPass`, `BookingTicketsPage`, route `booking-tickets`, `hasTickets` and `ticketPassTitle` in `bookingUtils`.

Payment window hardening (2026-11-18, `event-acutis`): `FrameEmbed` is sandboxed (`allow-scripts allow-forms allow-same-origin allow-popups`, no referrer); `public/web.config` of this app sends `X-Frame-Options: SAMEORIGIN` and `frame-ancestors 'self'` (it was DENY and 'none', which would have blocked the payment return page inside the frame; the other apps keep DENY). Shared `valueConvert.ts` (all six apps) gains `withoutTrailingSlash` and `queryParam`, used by `env.ts` and the event app config.

Legacy parity review (2026-11-18, `event` app only, no shared file changed; `npm run check` passes): after Add Event the app goes to `/event-settings?eventId=<id>` (as the legacy), Start Date has min today on add and End Date has min = start date and follows it while empty or earlier; changing the event status asks first (`ConfirmDialog` "Change Status"); `PricePreviewCard` shows Ticket / Discount / Total as formatted amounts and says only paid tickets can be previewed, the discount grid shows a reduction as a formatted amount, the Discount form Ticket select has a hint and is disabled when editing; Ticket form Sales Start Date min today on add, Sales End Date min today. Second batch of the same day (front end only, no backend or database change; `npm run check` passes):
- Attendees, check-in, badges: the check-in time is shown the same on both lists; names read "Last, First"; the check-in list has Add Attendee and View; a last-checked-in card; a badge background preview; read-only notices; date questions have max today.
- Dashboard, calendar, surveys, evaluations: the calendar has a day modal, a legend and an empty-month note; evaluation results link to the written answers; Evaluate is disabled for events not started, with an info alert; Share Survey warns when no mail is sent; confirm dialogs for Publish, Close, Remove Question and Complete task; dashboard View More and Retry; survey form hints.
- Checklist, budgets, contacts, live streaming: a reorder hint, a Done checkbox and a one-click star, a "No Of Payments" column; unsaved-changes guards on the task drawer and the expense dialog; Add / Edit Contact titles; live stream Open Link, a Created column, dates limited to the event window, a masked passcode.
- Donations, in-kind, sponsors, speakers, photo gallery: image previews before save; Activate is not styled as danger; clearer delete texts; the donation dialog has a guard and a no-payment-types hint; a gallery loading indicator; state-aware empty states.
- Registration, promotions, orders, support data, profile: unsaved-changes guards; max registration count hidden when off; a Tickets shortcut; Copied resets; a last-event shortcut on the promotion picker; a live recipient count; an order Status badge; a read-only notice on Countries and States; matching social placeholders; a password rule checklist.

Open parity gaps (the two marked Done are built; the list after them is what is still open and needs an owner decision or backend / database work):
- Done 2026-11-18: Tickets Sold column on the ticket grid (script 133, `TicketResult.SoldCount`; right-aligned, not sortable).
- Barcode image per ticket (decision P4-3: text code only).
- "Volunteers taken within the organization" flag (needs a backend field).
- Done 2026-11-18: the events list has Cover (`EventCoverThumb`, loads through `useEventImage`, initials fallback), Participants and Checklist (`checklistText` in `eventUtils`: "3 / 8" or "-") columns, from `EventListSummaryResult` (script 133). The participants count excludes Cancelled bookings; the dashboard counts all attendees. Browser click-through not done.
- Edit and Delete are allowed on ongoing events, the legacy allows them on upcoming only: owner decision pending.
- ~~Preview link to the public registration page~~: not a gap. `PageHeader` already shows Preview on every event page when `VITE_PUBLIC_PORTAL_URL` is set (`app.config.ts` `pagePreview`; the earlier review only searched the events module).
- Event Settings and Edit Event now show the event header (`EventBand`: name, dates, location, status; 2026-11-18). Still open: the countdown line. DONE 2026-11-18: Event Settings shows an `Alert` and locks every switch and Save for a Completed event (the server refuses it too, script 138).
- Column filters on the ticket and discount grids, and per-column filters on the other list grids.
- Evaluation answer limit is 1000, the legacy 500; and the invitation Message is required in the legacy (needs an API validator).
- DONE 2026-11-18: CSV export of the attendee and check-in lists exports every matching row with the answer columns (`loadAllPages` and `answerKey` in `modules/event-context`, hooks `useAttendeeExport` and `useCheckInExport`, `DataTable` `exportAll`; the shared `DataTable` is untouched).
- DONE 2026-11-18: dashboard per-event cards (the Ongoing Events and Upcoming Events columns, View More; script 137). Not verified: browser click-through, a gateway run for the cards.
- Registration form starter questions (First Name, Last Name, Email, locked) and the lock once a form is in use need backend.
- Checklist volunteers (Volunteers Required, assignment) and the budget "Fund Raised" card need backend.
- Sponsor-linked in-kind items.
- Image rules: GIF, size limits, expense attachment types.
- Real sending of survey and invitation mail; a public survey answer link; default registration greetings.
- Industry / Business Type on the organization profile; images on the add-event form.
- Badge templates (designed shapes, fonts); QR / barcode images at check-in (with the barcode item above).
- Contact list sorting by job title, phone and category needs a backend whitelist.
- Event-window rule for live stream dates beyond the new input limits.
- Calendar 2 / 3-week views.
- Public landing page, owner decision needed (2026-11-19): the legacy "Volunteer Myself" button is not built (Volunteer is outside the migration) (owner: do not include; NOT built). "Donate Now": DONE (2026-11-19, pledge only, no payment): button on the hero band (fund-raising events with Donations on, not Completed), public route `/donate?eventId=` (`DonatePledgePage`: First Name, Last Name, Email, Amount, Message, thank-you message); the pledge goes to `PublicEvent/Donate` and `Event.DonationPledge`, see `endpoints.md`. Admin app: Pledges tab on the Donations page (pledged total shown separately, delete only). Not verified: browser click-through.

Parity build (2026-11-18, parity review against the legacy EMS screens, owner request "build the gaps"): new `modules/profile` (My Profile: the account from the token and the change password card; `appConfig.profilePath` = `/profile`, the account menu's Profile item; endpoint `Authentication/ChangePassword`); `event-context` gains `EventBand` (the event header of 28 event pages: name, start and end in the event's time zone, location, status; one `Event/GetEventById` call, never blocks the page), `useEventBand` and `answerColumns` (one column per registration question on Attendees and Check-In); Budgets: `ExpensesCard` disables Add Expense when no balance is left and `ExpenseModal` shows and checks the balance available (`hasBalance`, `availableBalance`, `isOverBalance` in `Budget.validator.ts`); Marketing: a Share Preview card with the event description; Registration Form: the questions are read only once the event has attendees (`hasRegistrations`, notice in `RegistrationLockNotice`); Evaluations: a hint that only completed events are listed; Orders: the amount is formatted; support data names accept `, / ( )`.

Decision items (2026-11-18, owner request "build the remaining decision items"): Event Settings: every switch and Save are off for a Completed event, with a notice; Events list: Edit and Delete only for an Upcoming event (`canEditEvent`, `EVENT_PHASE` in `eventUtils.ts`), the edit page of a started event is read only with a notice and the status card stays usable; Budgets: a Fund Raised tile; Expense dialog: the attachment control shows only for a Paid expense; Sponsors and Speakers: a Cards (default, the legacy look: large logo or photo, name, type, actions) and Table switch with a debounced search and paging (`SponsorCards`, `SpeakerCards`).


**Participant portal (2026-11-18):** My Events shows a "Verify Your Email Address" notice with a Verify Email button for an account that is not verified yet; it is the only link into `/verify-email` (before, the page had no way in). Forgot Password stays an open item (mail is off); the legacy link was dead.

**Participant portal landing page (2026-11-19, `event-acutis` only, frontend only):** `/registration?eventId=` (the page the Preview button opens) follows the legacy preview design: `EventHeroBand`, `EventCountdown` (visitor's device clock), `EventSectionTabs`, `EventDetailsCard` "Event Details", `TicketPicker` "Subtotal" / "Checkout Now"; detail in `pages.md`. `npm run check` passes; not viewed in a browser (SQL Server unreachable). Volunteer Myself and Donate Now are open items above.
