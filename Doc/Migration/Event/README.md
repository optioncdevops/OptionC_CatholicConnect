# Event and Donor migration (legacy EcoSystem MVC)

One migration, two target services. Source: the legacy EcoSystem solution (`D:\Catholic soft\Backend\EcoSystem`: `ECOSystem` MVC web with `Areas/EMS` and `Areas/DonorManagement`, `ECOSystem.API` web API with `EMS_*` and `DMS_*` controllers, `ECOSystem.Framework`). Target: services `Event` (port 5085, `/event`, schema `Event`, app `event`) and `Donor` (port 5086, `/donor`, schema `Donor`, app `donor`), shared objects in `dbo`, scripts in `Source/Database/2.Script` (next free number: see `Source/Database/2.Script/README.md`; **627** on 2026-11-27, 142 when this page was written), database `optionccom_parish`. Rules: `.claude/skills/legacy-migration/SKILL.md`. Plan and status: `.claude/phases/Event/PHASES.md` (Event phases 0 to 11) and `.claude/phases/Donor/PHASES.md` (Donor phases 0 to 8); each service numbers its phases from 0, and the dependencies between them are written in both files. The same decisions apply to both services, so `Doc/Migration/Donor/README.md` points here.

## 1. Scope

| Legacy area | Verdict |
|---|---|
| `EMS` area + `EMS_*` API (Event Management) | **In scope** -> service `Event` |
| `DonorManagement` area + `DMS_*` API (Donor Management) | **In scope** -> service `Donor` |
| `VMS` area + `VMS_*` API (Volunteer) | **Excluded completely** (owner instruction). Where an Event or Donor page reads volunteer data it is rebuilt on the Catholic Connect user (`dbo.UserDetails`) or dropped (decisions V1 to V4) |
| `eForms`, `ParentAlerts` | Out of scope: school and communication product, no link to Event or Donor (analysis D-B.37, to be confirmed by the owner) |
| `SuperAdmin` | Organisation, access-rights and default-survey setup shared by EMS, DMS and VMS: organisation management belongs to the Diocese/Parish services and is **not** rebuilt here; the default survey is rebuilt in Event phase 9 |
| `Samples` | Demo only: dropped |

## 2. Analysis (the legacy facts)

| File | Covers | Items |
|---|---|---|
| `Event/Inventory/A_event_registration_orders.md` | events, tickets, discounts, registration, participant portal, orders, attendees, badges, invitations | E-A.1 to E-A.117 |
| `Event/Inventory/B_event_support_modules.md` | speakers, sponsors, budget, checklist, contacts, event donations and in-kind, live stream, organisation profile, gallery, post-event survey, 10 support-data lookups, dashboard, layout and menu | E-B.1 to E-B.157 |
| `Donor/Inventory/A_donor_donations_account.md` | sign-in, roles, donors, groups, import, donations, pledges, online giving, wishlist, subscription, rights | D-A.1 to D-A.48 |
| `Donor/Inventory/B_donor_events_feedback_reports_and_shared.md` | donor-side events, feedback, surveys, reports, trees, shared infrastructure | D-B.1 to D-B.40 |

362 items in all. `Event/MAPPING.md` (274 items) and `Donor/MAPPING.md` (88 items) map every one to a phase or to a reason it has none.

**Facts that shape the design**
- **No `.sql` exists in the legacy repository.** 35 + 33 `EMS` and 71 + 45 `Donor` procedures are known only by their callers. Business rules that live only in procedure bodies (ticket capacity, discount maths, donation status codes, recurrence generation, cheque states) are **re-specified** in each phase's `PHASE.md` from the calling code and the UI, recorded as a decision, and checked with the owner at the phase's close. Nothing is ported line by line (skill section 7).
- **Donor "events" are the EMS events** (D-B.6): the legacy Donor event editor is dead (hard-coded ids, no view). Events have one owner, the Event service.
- **Event donations and in-kind items share tables with the Donor donations** (E-B.53 to E-B.67 vs D-A.22 to D-A.28), so they are built together.
- **Surveys exist twice** (EMS post-event survey, Donor survey) with the same shape and a defective answer encoding (option position): one survey engine in `dbo`, answers by option id.
- Every legacy API trusts the ids the browser sends (organisation, event, user, created-by): the new code takes them from the token (`UserContextData`).

## 3. Decisions (defaults; the owner confirms or changes them at the first phase that depends on one)

| # | Decision | Default |
|---|---|---|
| EV1 | **Tenant** (legacy `OrgId`) | the **Parish**: `ParishId` in the token, as the Parish service does (`SessionField.ParishId`). A diocese-level view of events or donors is a later extension. *Owner question 1* |
| EV2 | **Who signs in** | staff of the Event and Donor apps are `dbo.UserDetails` with a portal flag per service (the pattern of scripts 053 and 055), each service issues its own staff tokens (`JwtTokenGenerator` as Diocese and Parish). *Owner question 1* |
| EV3 | **Participants and donors** (legacy participant JWT, donor role 3) | separate public identities: `Event.Participant` (sign-up with e-mail verification) and donors as `Donor.Donor` rows with their own sign-in, never the organiser token. The participant token carries a `Participant` role that no staff endpoint accepts |
| EV4 | **Shared master data** | `dbo.Event` (id, parish, status, dates, venue, cover, flags) is common to Event and Donor (rule 0.25); everything else in the service schema. Countries and states reuse `dbo.Country` / `dbo.State` |
| EV5 | **Support data (10 lookups)** | per parish with a seeded default set; one generic structure where the lookups are identical (id, name, active, sort), separate tables only where a lookup has extra columns |
| EV6 | **Payment gateway (MattMoney)** | an integration: **deferred**. The payment model (booking, donation, status, recurrence, failure record) and a `IPaymentGateway` interface are built; the provider stays a stub until the owner supplies the gateway and its callback contract (signed, verified server-side). Until then a paid booking or online gift stays `Pending` and the manual (cash, cheque, in-hand) paths work. *Owner question 2* |
| EV7 | **Zoom** | **link-only**: a meeting row stores the join link and time; the Zoom API (key and secret in the legacy code and browser) is not reproduced |
| EV8 | **Mail** | stays off (`SMTPMailConfig:SendMailFlag = 0`); every mail point is built behind the shared mail service and logged as "would send" |
| EV9 | **Volunteer coupling** | checklist assignment and contact directory use users of the parish (`dbo.UserDetails`) instead of volunteers; the volunteer availability check and merged volunteer contacts are dropped (V1 to V4 in the log) |
| EV10 | **Passwords** | the owner's rule (2026-11-10) applies: AES-256 in SQL Server (`dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`), no password in any result, no password in a URL, no browser-side check, no universal or static-token bypass |
| EV11 | **Reports, receipts, tax statements** | the 13 legacy reports are rebuilt with server paging and a real server export (XLSX through the shared BSoft.XlsxForge helper). Receipts and tax statements do not exist in the legacy code: deferred, the owner specifies them |
| EV12 | **Files** | each service's `ApplicationFilePath:Doc_BasePath`, validated for type, size and name; the legacy `Attachment/...` files are not copied (start empty) |
| EV13 | **Data** | legacy data is not copied (decision D3 of the other migrations); lookup lists are re-seeded in a script |
| EV14 | **Dropped** | mock and prototype pages, stubs and dead actions, demo actions, `Samples`, the open error-log file reader, the session-writing helpers (see `MAPPING.md`, disposition `Dropped`) |

**Confirmed by the owner on 2026-11-13:** EV1 and EV2 (the tenant is the parish, each service issues its own staff tokens) and EV6 (payment provider deferred, interface and stub built). The other defaults stand until the owner changes them.

**Owner decision 2026-11-16 (database):** the Event service runs on the legacy Event/Donor database `optionccom_ed` (as the Donor service does), not on a database built from scripts 001 to 103. This reopens EV1 and EV13 in practice: on `optionccom_ed` the tenant is the legacy organisation (`dbo.Organizations`, `OrgId`) and the users are the legacy accounts. Done so far: script `104_Event_Authentication_LegacyED.sql` re-writes the three sign-in procedures over the legacy tables with the same API contract (the organisation id travels in the `ParishId` slot), checked with `Source/Tests/E2E/Event/phase-0-foundation/e2e-phase0-ed.ps1`; `106` writes the final menu and `109` takes the Event Operations section out of it (those pages open from the tabs of the event's Edit page; Contact Directory moves to Settings); phases 1 to 6 are ported as `105`, `107`, `108`, `110`, `111` and `112` (110 also raises the database compatibility level from 120 to 130, owner decision) (the text of 080 to 087 keyed by `OrgId`, user pickers over the legacy `dbo.UserDetails`). Open: the phase 7 and 9 tables (098 to 103) are not on `optionccom_ed` yet and are ported the same way, one phase at a time; whether the API names (`ParishId`) are renamed to the organisation is to be decided.

**Owner questions** (blocking only where stated; defaults apply meanwhile; questions 1 and 2 are answered, see above)
1. Tenant and identity (EV1, EV2): is the organisation of an event or a donation a parish, a diocese, or both? This is needed before phase 0 is built.
2. Payment (EV6): which gateway replaces MattMoney, and is online payment in scope for the first release? Needed before phases 5 and 11 are closed.
3. Legacy database access: a read-only copy of the EcoSystem database would settle the unknown procedure rules (status codes, frequency ids, discount maths). Without it the re-specified rules are confirmed by the owner in each phase.
4. Receipts and tax statements (EV11) and the "Revert last import" rule (D-A.18): confirm they are required.

## 4. Process

The phases of `.claude/phases/Event/PHASES.md` run in order. Each phase writes `PHASE.md` first (scope, design, checklist), keeps `LOG.md`, and closes with `TEST.md` (the coverage check of skill section 11 against the inventory items of the phase) and `SUMMARY.md`; the `MAPPING.md` states change with the code. A discovery that changes the plan is written to `PHASES.md` ("Plan changes") the same day.

**EV6 update (2026-12-08, owner request "start the real payment, check the Donor"):** the hosted-page design of 2026-11-18 (token call, payment window, return page with a browser-reported result) is replaced by a card form on the portal and `POST ParticipantBooking/PayBooking`: the server charges the card through MattMoney's partner token API with the organisation keys of `dbo.OrganizationPayment`, as the Donor service does, and decides the payment itself; see `.claude/architecture/Event/backend.md`. Open: a try against the real MattMoney (`MattMoney:BaseUrl` and `OrgKeyEncryptionKey` of each environment), webhook and eCheck for Event.

## Parity re-check 2026-11-19

An independent re-check of the legacy EMS code against the Event service (four read-only reviews) found the gaps listed below; the owner approved the safe fixes the same day. Built: GIF accepted for the cover images, organizer logo, speaker photo, sponsor logo and gallery photos; Industry and Business Type on the organization profile (script 142, **supersedes decision P2-14**); an optional month filter on the dashboard (script 143); delete one survey question and a "not answered" list on the survey results page (script 144). Scripts 142 to 144 are written and parse-checked but **not yet applied to `optionccom_ed`**. Not changed on purpose, waiting for the owner: Event Type required, the Payment and Ticketing module switches, the rule for editing or deleting an Ongoing event. Open and out of this change: ticket barcode and QR image, participant password reset, survey mail (mail is off, EV8), camera QR check-in, badge PDF and the 200-person cap, Zoom API. The Phase 11 summary said the payment flow was deferred; it was built on 2026-11-18 (`MAPPING.md` E-A.116 is right).

## QA report fixes, open and deployment items (2026-12-02)

- **Script 671 (former 646)** (`Source/Database/2.Script/671_Event_QaFixes_LegacyED.sql (former 646)`, `optionccom_ed` only, written, NOT applied) re-creates `Event.usp_Authentication_ChangePassword` (same signature and result; the current password is compared in a SELECT before any write; RowsAffected from `UPDATE ... OUTPUT INTO`). It is for defect D40, which is **not confirmed fixed**: no defect was found in the repo code. If it persists, check the live `OBJECT_DEFINITION`, the triggers on `dbo.UserDetails` and which API host the event frontend reaches. Next free script number: 647.
- **Deployment values, required in every environment:** `Cors__AllowOrigin` = the Event app's site (since 2026-12-08 the reset link is built from the request Origin when it is on this list; `PasswordReset__ResetUrl` is no longer read) (D46: the deployed Event API pointed at the Diocese app; Live, Pilot and Staging now hold `https://event.newoptionc.com/reset-password` (2026-12-03); a server-side `PasswordReset__ResetUrl` still overrides it and must not point to another product; old mails need a new link; a value that is not an absolute http or https address sends no mail) and `ApplicationFilePath__Doc_BasePath` = a writable folder for the Event service only (D42, about 75% sure: empty in Staging, Live and Pilot; photos go to `<root>\Events\Gallery`, and the other Event file features fail the same way; the upload answers "Photo Storage Is Not Set Up On The Server. Please Contact Support.").
- **D50** (a registration question label reverts after save): no root cause found in the code. To diagnose, capture the body of `PUT SaveRegistrationForm` and check the live `Event.usp_RegistrationForm_Manage` definition and the triggers on `Event.RegistrationQuestion`.

## QA fixes parts F and G, scripts 671 (former 647) and 648 (2026-12-02)

- **Script 671 (former 647)** (`Source/Database/2.Script/671_Event_QaFixes_LegacyED.sql (former 647)`, `optionccom_ed` only, written, NOT applied) patches `Event.usp_Dashboard_Get`: Total Attendees and the next-events attendee count skip cancelled bookings (`Status <> 3`); open-task counts need `IsCompleted = 0 AND EndsAtUtc > @Now`. Root causes of D02: cancelled-booking seats were counted and open tasks of ended events were counted; a Bookings figure of $0.00 is correct for a free booking. **To check:** the live procedure from 632 appears to lack the `IsArchived` filter of 630 (archived events may still count); read the live text and fix it separately.
- **Script 671 (former 648)** (`671_Event_QaFixes_LegacyED.sql (former 648)`, same database, data only) cleans `Event.EventDetail` Greeting1 and Greeting2 rows that start with "Headline :" or "Message :" and renames `Event.ModuleFeature` 39 to "Live Streaming (Online Events)".
- **Open:** D06 duplicate-with-description and name defaults not done; D18 calendar name overlay width is approximate.

## QA fixes parts H, I and J, scripts 671 (former 649) to 651 (2026-12-02)

All three are `optionccom_ed` only, written, NOT applied, re-runnable REPLACE patches (details in `.claude/architecture/Event/database.md`).

- **Script 671 (former 649)** (`Source/Database/2.Script/671_Event_QaFixes_LegacyED.sql (former 649)`) `Event.usp_User_Manage` ActionId 5 returns `OrganizationName` (the user's own organization through `dbo.UserDetails.OrgId` and `dbo.Organizations`; ActionId 4 unchanged; the search does not cover the name). The Users list shows it (D15).
- **Script 671 (former 650)** (`671_Event_QaFixes_LegacyED.sql (former 650)`) adds `Event.EventDetail.MeetingLink` nvarchar(500) NULL and widens `CK_SupportData_NodeId` to 1..11. An Online event needs a meeting link (absolute http or https, at most 500 characters) and may omit the location (stored on the organization's node 1 row `Online`, created if missing); an Offline event needs a location (D43). Node 11 "Contact Category" (seeded Vendor, Sponsor, Speaker, Volunteer, Media, Clergy, Parishioner, Other on first read) replaces the Event Categories for contacts; existing contacts are migrated by name and leftover names stay until an admin edits them; menu feature 46 "Contact Categories" at SortOrder 37 (role 2 by default) (D23). Re-run 650 after re-running scripts 106 or 145.
- **Script 671 (former 651)** (`671_Event_QaFixes_LegacyED.sql (former 651)`) `Event.usp_Checklist_Manage`: a task can be assigned to a staff user (`Event.fn_OrganizationStaff`, or the user the task already holds); a contact and a user together return -3; ActionId 4 returns a 5th result set of users (D31).
- **Open:** D50, D16, D41, D05 and D53 remain (D40 closed as cannot reproduce, 2026-12-04). Next free script number 653 (652 is used, see below).

## Dashboard archive rule, script 671 (former 652) (2026-12-02)

- **Script 671 (former 652)** (`Source/Database/2.Script/671_Event_QaFixes_LegacyED.sql (former 652)`, `optionccom_ed` only, APPLIED twice, 18 archive predicates verified) patches `Event.usp_Dashboard_Get` so every event predicate also has `AND e.IsArchived = 0`. Script 632 had rebuilt the procedure from the pre-630 text and dropped the archive rule, so archived events were counted on the dashboard; this settles the open check of script 671 (former 647).
- Scripts 671 (former 643), 646, 647, 648, 649, 650 and 651 were applied to `optionccom_ed` on 2026-12-02 (each twice, exit 0); the "written, NOT applied" lines above are out of date for `optionccom_ed`.
- Next free script number 653.
- Event Participants page (D72, 2026-12-03): a read-only list of the participant accounts that booked an event of the organization (`/participants`, feature 47). Sign-up accounts are platform-wide participants, not Users, so a sign-up with no booking is not listed. Needs script 682 (applied 2026-12-03).
- Event forgot-password mail (D65, 2026-12-03): the reset mail is queued (`IBackgroundMailOutbox`) and sent by `MailQueueWorker`, so the answer time does not tell whether an address has an account.
- Event sign-up captcha (2026-12-03): the Cloudflare Turnstile check is replaced by a captcha built into the Event API (`ParticipantAccount/GetCaptcha`, an SVG image made in code, one try per image, five minutes, no setting, no key); the `Captcha` section is gone from every appsettings file.
