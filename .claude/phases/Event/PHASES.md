# Event migration - phases

Source: legacy EcoSystem (`D:\Catholic soft\Backend\EcoSystem`: `Areas/EMS` and the `EMS_*` API in `ECOSystem.API`). Volunteer (VMS) excluded.
Target: service `Event` (`Source/Backend/src/Services/Event`, port 5085, gateway `/event`), app `event` (`Source/Frontend/event`, port 5185) and, from phase 5, the participant app `event-acutis` (`Source/Frontend/event-acutis`, port 5182), schema `Event` and shared `dbo` objects in `Source/Database/2.Script`, database `optionccom_parish`.
Rules: `.claude/skills/legacy-migration/SKILL.md` (read first). Analysis, decisions and the item checklist: `Doc/Migration/Event/` (`README.md` decisions EV1 to EV14, `MAPPING.md` 274 items, `Inventory/`).
**The Event phases are numbered 0 to 11 on their own; the Donor service has its own list, numbered from 0** (`.claude/phases/Donor/PHASES.md`). The two services depend on each other in three places, written in the "Depends on" column and in "Build order across both services" below.

## Status board

Updated: 2026-11-16. The state words are the ones of the skill (section 3.1). "Closed" means every gate of skill section 6 holds. "Items" count the build rows of the phase in `MAPPING.md` (dropped, deferred and merged rows are counted separately there).

| Phase | Name | Items (MAPPING) | Depends on | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|---|
| 0 | Foundation: staff sign-in with JWT, session, role switch, menu from rights, server-side permission check, `ParishId` scope, change password, EMS access info, layout and menu of the app (E-A.5, E-B.146, E-B.151 to E-B.155) | 7 | scripts 001 to 076 | **Testing**: scripts 077 to 079 applied twice to a scratch LocalDB database (not yet to `optionccom_parish`), 4 endpoints, 29 service + 32 API unit tests, `e2e-phase0.ps1` 36 / 36 direct and 36 / 36 through the gateway; the `event` app signs in through the Event API and shows the API menu (every entry is "Coming Soon" until its phase); open: scripts on `optionccom_parish`, owner click-through (`TEST.md`) | 2026-11-13 | - | [phase-0-foundation](phase-0-foundation) |
| 1 | Support Data: the 10 lookups - location, category, event type, status, offer type, payment type, task category, ticket type, country, state - list, add, edit, delete, duplicate rules, seeded defaults (E-B.100 to E-B.139) | 40 | 0 | **Closed by the owner's instruction on 2026-11-13** with these items still open (script on `optionccom_parish`, owner click-through, decisions P1-1 to P1-6): script 080 applied twice to the scratch database (plan check 100,000 rows: 3 reads a page, 210 at page 2,500), 7 endpoints, Event API tests 119 and Application tests 60, `e2e-phase1.ps1` 86 / 86 direct and through the gateway, `event` app `npm run check` passes (8 editable lists, read-only countries and states); open: script on `optionccom_parish`, owner click-through, decisions P1-1 to P1-6 | 2026-11-13 | 2026-11-13 | [phase-1-support-data](phase-1-support-data) |
| 2 | Event Core: events create / edit / view / list (tabs, search, paging) / delete / status lifecycle, greetings, cover image and logo upload, event settings (feature toggles), organisation profile; creates `dbo.Event` (E-A.2 to E-A.4, E-A.10, E-A.11, E-A.49 to E-A.58, E-A.114, E-B.78 to E-B.82, E-B.142, E-B.147, E-B.148) | 22 | 1 | **Testing**: scripts 081 to 084 on the scratch database (plan check 100,000 events, first page 3 reads), 4 controllers, Event API tests 349 and Application tests 174, `e2e-phase2.ps1` 154 / 154 direct and through the gateway, regression 86 / 86 and 36 / 36, `event` app `npm run check` passes (events, event settings, organisation profile); open: scripts on `optionccom_parish`, owner click-through, owner decisions P2-1 to P2-16 and questions 1 to 5 (recommended defaults in force) | 2026-11-13 | - | [phase-2-event-core](phase-2-event-core) |
| 3 | Content: speakers (logo, public list), sponsors (amount or in-kind, public list), photo gallery (upload, public view, delete) (E-B.1 to E-B.16, E-B.83 to E-B.87) | 18 | 2 | **Testing**: started by the owner's instruction on 2026-11-13 while phases 0 and 2 are Testing. Scripts 085 to 087 applied twice to the scratch database, 21 endpoints, Event API tests 567 and Application tests 319, `e2e-phase3.ps1` 80 / 80 direct and through the gateway, `event` app `npm run check` passes (speakers, sponsors, photo gallery); open: scripts on `optionccom_parish`, owner click-through, decisions P3-1 to P3-15 | 2026-11-13 | - | [phase-3-content](phase-3-content) |
| 4 | Ticketing and Registration Setup: tickets with barcodes, discounts and price preview, registration form builder, registration settings, marketing and invitations (mail off) (E-A.13, E-A.15, E-A.20, E-A.22 to E-A.24, E-A.62 to E-A.71, E-A.87 to E-A.90, E-A.110 to E-A.112, E-B.149, E-B.150) | 24 | 1, 2 | **Analysing**: started 2026-11-13 by the owner's instruction (phases 3 and 4 one after the other), backend first from script 088 | 2026-11-13 | - | [phase-4-ticketing-and-registration-setup](phase-4-ticketing-and-registration-setup) |
| 5 | Participant Portal and Orders: sign-up (e-mail verification), sign-in, password, public landing, ticket picker with live discounts, registration summary and confirmation, booking and payment record (gateway behind the interface), orders list, my events, edit details, notifications, find events (E-A.17, E-A.36 to E-A.45, E-A.72 to E-A.78, E-A.86, E-A.100 to E-A.109, E-A.113, E-A.115, E-A.116) | 32 | 4 | **Built, pending test**: started 2026-11-14 by the owner's instruction (phase 4 still waits for its scripts and click-through; rule "one phase at a time" waived). Scripts 092 to 095 applied twice to the scratch database only (**not on `optionccom_parish`: they wait for the owner, like 088 to 091**), 23 endpoints in 5 controllers (the second JWT scheme `Participant`), Event Application tests 539 (API tests of the five controllers and `e2e-phase5.ps1` are not written), new app `event-acutis` (port 5182) and the staff `orders` page of `event`, `npm run check` passes in both; open: scripts on `optionccom_parish`, owner click-through (`TEST.md`), payment provider (EV6), decisions P5-1 to P5-17 | 2026-11-14 | - | [phase-5-participant-portal-and-orders](phase-5-participant-portal-and-orders) |
| 6 | Attendees, Check-in and Badges: attendees list and manage, check-in (scan and manual), add and view, Excel import and template export, badge templates, custom badges, dynamic badge generation and print (E-A.25 to E-A.35, E-A.79 to E-A.85, E-A.91 to E-A.99, E-A.117) | 28 | 5 | **In Progress**: started 2026-11-14 by the owner's instruction (phases 4 and 5 still wait for their scripts and click-through; rule waived again). Scripts 096 and 097 applied twice to the scratch database only (hand tests, plan check at 100,000 attendees; **not on `optionccom_parish`**), 19 endpoints in 3 controllers (Attendee, CheckIn, Badge; features 28 to 30), Event API tests 897 and Application tests 647, build 0 / 0; next: `e2e-phase6.ps1`, the frontend modules `attendees`, `check-in`, `badges`; open: the phase 5 API tests, scripts on `optionccom_parish`, owner click-through, decisions P6-1 to P6-12 | 2026-11-14 | - | [phase-6-attendees-check-in-and-badges](phase-6-attendees-check-in-and-badges) |
| 7 | Operations: budgets with expenses and attachments, checklist, contact directory, live streaming (link-only) (E-B.17 to E-B.18, E-B.22 to E-B.32, E-B.36 to E-B.45, E-B.47 to E-B.52, E-B.68 to E-B.77) | 39 | 2 | **In Progress**: started 2026-11-14 by the owner's instruction ("start with next phase"; phase 6 still needs its end-to-end script and frontend; rule waived again). Design (decisions P7-1 to P7-13) and API contract (35 endpoints) written; scripts 098 to 101 applied twice to the scratch database only (hand tests, plan checks at 100,000 rows; **not on `optionccom_parish`**); backend built: 35 endpoints in 4 controllers (Budget, Checklist, Contact, LiveStream) and `ParticipantBooking/GetMyLiveStreams`, Event API tests 1,049 and Application tests 841, build 0 / 0; next: `e2e-phase7.ps1`, the frontend modules; open: owner decisions P7-1 to P7-13 | 2026-11-14 | - | [phase-7-operations](phase-7-operations) |
| 8 | Donations and In-kind Items (Event side): the donations and in-kind items an event organiser records and sees (E-B.53, E-B.56, E-B.58 to E-B.67). Uses the donor and donation tables created by **Donor phase 2** | 12 | 2, **Donor 2** | Not Started | - | - | [phase-8-donations-and-in-kind-items](phase-8-donations-and-in-kind-items) |
| 9 | Surveys and Feedback (Event side): the **shared survey engine** (answers by option id; used by Donor phase 5), event and default surveys, builder, post-event evaluation and feedback (E-A.8, E-A.9, E-A.59 to E-A.61, E-B.88 to E-B.99) | 17 | 2 | **In Progress**: started 2026-11-14 by the owner's instruction (the only Event phase that does not need the donor tables of Donor phase 2; phase 7 still needs its end-to-end script and frontend; rule waived again). Design (decisions P9-1 to P9-14: one survey engine in `dbo`, event and default surveys of the parish, participant answers once per Confirmed booking, the staff evaluation on the same engine, share to attendees recorded Not Sent) and API contract (21 endpoints) written; scripts 102 (`dbo` survey engine, 14 ActionIds) and 103 (`Event` side) applied twice to the scratch database only (hand tests of every ActionId, plan checks at 100,000 responses and surveys; **not on `optionccom_parish`**); backend built 2026-11-16: 21 endpoints in 3 controllers (Survey, Evaluation, ParticipantSurvey), Event API tests 1,179 and Application tests 961, build 0 / 0; `e2e-phase9.ps1` 62 / 62 direct and through the gateway on the scratch database (2026-11-16; regression `e2e-phase0` to `e2e-phase4` pass); next: the frontend modules `surveys` and `evaluations` and the participant surveys of `event-acutis`; open: owner decisions P9-1 to P9-14 | 2026-11-14 | - | [phase-9-surveys-and-feedback](phase-9-surveys-and-feedback) |
| 10 | Dashboard and Calendar: event dashboard and event calendar (E-A.1, E-A.6, E-B.140, E-B.141, E-B.143, E-B.144, E-B.157) | 7 | 2 to 9 | Not Started | - | - | [phase-10-dashboard-and-calendar](phase-10-dashboard-and-calendar) |
| 11 | Parity Review and Close-out: coverage check of every Event row of `MAPPING.md`, security list, re-run of every Event end-to-end script, owner click-through collection, final notes | - | all Event phases | Not Started | - | - | [phase-11-parity-review-and-close-out](phase-11-parity-review-and-close-out) |

Deferred rows (in `MAPPING.md`): the payment provider rows are Donor's (`Donor/PHASES.md`). Dropped: the mock, stub, dead and demo rows are listed in `MAPPING.md`.

## Where the Event service needs the Donor service (and the reverse)

| Event phase | Needs | Why |
|---|---|---|
| 8 Donations and In-kind Items | Donor phase 2 | the donation, donor and category tables are created by Donor; the Event side adds its own screens on the same data |
| 9 Surveys and Feedback | - | Event builds the survey engine; Donor phase 5 reuses it |
| Donor phase 0 | Event phase 2 | the donor app reads events |

## Build order across both services

1. Event phases 0 to 7 (the Event service without donations, surveys and dashboard).
2. Donor phases 0 to 2 (needs the event record of Event phase 2; phase 2 creates the donation tables).
3. Event phases 8 and 9.
4. Donor phases 3 to 6 (phase 5 needs Event phase 9).
5. Event phase 10 and Donor phase 7 (dashboards read everything).
6. Event phase 11 and Donor phase 8 (close-outs).

## How the order inside Event was decided

1. Sign-in, scope and menu come first (nothing else can be guarded without them).
2. Lookups, then events: every page hangs on an event, and an event form needs the lookups.
3. Content, ticketing, participants, attendees: each needs the one before (ticket -> registration -> booking -> attendee -> badge).
4. Operations (budget, checklist, contacts, live stream) depend only on events.
5. Donations need the Donor tables; surveys need events; dashboards read everything, so they come last.

## Where work stands (2026-11-13) and how to resume

- **Inventories:** four inventories read (E-A 117, E-B 157, D-A 48, D-B 40 items); `MAPPING.md` has a row for every item; decisions EV1 (parish tenant), EV2 (own tokens) and EV6 (payment deferred) confirmed by the owner on 2026-11-13.
- **Phase 0** is built and tested through the API directly and through the gateway, on a scratch database only. The scripts are not on `optionccom_parish`; the owner's browser click-through is open. The phase 0 backend and frontend wiring were found missing from the working tree on 2026-11-13 and were re-created (see the phase 0 `LOG.md`, entry [recovery]).
- **Nothing is committed to git**; all work is in the working tree (together with uncommitted work of other sessions: do not revert it).
- No API, gateway or dev server of this work should be left running; stop the listeners on 5085 and 5080 before a build.
- Running behind the gateway: the Development gateway settings proxy to `https://localhost:5085`, so start the Event API on its `https` profile, or start the gateway with `ASPNETCORE_ENVIRONMENT=Staging` (http upstreams) and the API on its `http` profile.

### Next steps, in order

1. Verify before trusting (skill section 13): `dotnet build CatholicConnect.slnx --no-incremental` (0 / 0), `dotnet test CatholicConnect.slnx --no-build`, `phase-0-foundation/e2e-phase0.ps1` direct and with `-BaseUrl http://localhost:5080/event`.
2. Close phase 0: apply scripts 077 to 079 to `optionccom_parish` (twice, `sqlcmd -C -I -b`), re-run `e2e-phase0.ps1` there (including case E0-15), the owner's click-through.
3. Phase 1 is closed by the owner's instruction and Phase 2 (Event Core) is built and tested on the scratch database (rows above). Both carry the open items: scripts 077 to 084 on `optionccom_parish` (apply each twice with `sqlcmd -C -I -b`, then re-run `e2e-phase0.ps1`, `e2e-phase1.ps1`, `e2e-phase2.ps1` there), the owner click-through, and the owner decisions (P1-1 to P1-6, P2-1 to P2-16, questions 1 to 5 of phase 2). Next: phase 3 (Content: speakers, sponsors, photo gallery) once the owner says so; its `PHASE.md` design is still to be written (scripts from 085).
4. Close-out of each phase: the owner's browser click-through, confirmation of the defaults in `Doc/Migration/Event/README.md`, then `Closed` only when the gates of the skill (section 6) hold.

## Plan changes

| Date | Change | Reason |
|---|---|---|
| 2026-11-13 | Plan created from the four inventories (362 items) as one global list 0 to 16. | Owner request. |
| 2026-11-13 | Split into one list per service, each numbered from 0 like Parish: Event phases 0 to 11 (this file), Donor phases 0 to 8 (`Donor/PHASES.md`). Old 10, 13, 15, 16 became Event 8, 9, 10, 11; the Phase column of both `MAPPING.md` files was renumbered. Phase 0 is unchanged. | Owner request: each service has its own phases like Parish. |
| 2026-11-13 | Phases 3 and 4 started one after the other while phases 0 and 2 are Testing and phase 1 is closed with open items (rule "one phase at a time" waived for this). | Owner instruction: "start the phase 3 and 4 now continuously". |
| 2026-11-14 | Phase 5 started while phase 4 waits for scripts 088 to 091 and the owner's click-through (rule waived again). The participant portal is a seventh frontend app `event-portal` (port 5187, outside rule F-15; moved on 2026-11-16 into `event-acutis`, port 5182) and e-mail verification is built but not required while mail is off. | Owner instruction: "start implementing next phase"; owner answers of 2026-11-14. |
| 2026-11-14 | Phase 6 started while phases 4 and 5 wait for their scripts and click-through (rule waived again); the defaults P6-1 to P6-12 are in force. | Owner instruction: "just start next phase implement", then "continue the process". |
| 2026-11-14 | Phase 7 started while phase 6 waits for its end-to-end script and frontend (rule waived again); the defaults P7-1 to P7-13 are in force. Phase 7 also builds the participant join links left by phase 5 (E-A.42). | Owner instruction: "start with next phase". |
| 2026-11-14 | Phase 9 started before phase 8 while phase 7 waits for its end-to-end script and frontend (rule waived again); the defaults P9-1 to P9-14 are in force. Phase 8 waits for Donor phase 2 (the donation tables), so the build order of the two services is unchanged for it. | Owner instruction: "start next phase", then "check which phase doesn't need the donor tables and do that". |

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Every new object goes into `optionccom_parish` through a numbered script in `Source/Database/2.Script` (next free number: **113**; since 2026-11-16 the Development database of the Event service is `optionccom_ed`, which takes the `_LegacyED` scripts 104 to 112 instead of 077 to 103; its compatibility level is 130 since script 110), applied twice and checked with `sqlcmd -C -I -b`; objects common to both services in `dbo`, the rest in `Event` (rule 0.25).
- No secret in any file; no legacy data copied; the legacy ids from the browser are never trusted.
- Backend: `dotnet build CatholicConnect.slnx --no-incremental` 0 errors and 0 warnings, `dotnet test` all pass. Frontend: `npm run check` in `event`; a shared file changes in all six apps and stays byte-identical (rule F-15).
- Architecture notes in both places and `Doc/` in the same change (CLAUDE.md "Working agreements"); progress report to the owner at each phase close.

## Open items (owner decisions and known gaps)

1. Owner questions 1 to 4 of `Doc/Migration/Event/README.md` section 3 (tenant and identity, payment gateway, legacy database copy, receipts and revert): EV1, EV2 and the payment deferral (EV6) are answered; the rest are defaults until confirmed.
2. The legacy procedure bodies are not available: every rule that lived only in SQL is re-specified per phase and confirmed by the owner.
3. The legacy EcoSystem folder is outside this repository (`D:\Catholic soft`): it was read only.
4. Phase 0: the scripts are applied to a local scratch database only (`optionccom_parish` is not reachable from the session); the owner's click-through of the sign-in, menu, role switch and "Coming Soon" pages is `Not Run`.
5. Forgot / reset password by mail needs SMTP values (mail is off); deferred like Parish and Diocese.
6. Sign-in has no lockout or rate limit (as in the other portals); decide the policy before go-live.
7. The owner confirms the split of the shared areas: donations (tables built by Donor phase 2, Event screens in Event phase 8) and surveys (engine built by Event phase 9, reused by Donor phase 5).

