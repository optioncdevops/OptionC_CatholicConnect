# Phase 5 - Participant Portal and Orders - summary

State: **Built, pending test** (the wording of the `PHASES.md` row; not Closed: scripts 092 to 095 are on the scratch database only and not on `optionccom_parish`; the owner has not run the browser click-through, UI-1 to UI-19 are Not Run; decisions P5-1 to P5-17 run on the recommended defaults; the payment provider is deferred, EV6). Started 2026-11-14 by the owner's instruction (rule "one phase at a time" waived); this summary written 2026-11-17 from `PHASE.md`, `LOG.md`, `TEST.md` and `PHASES.md`. There is no `API-CONTRACT.md` in this folder (`PHASE.md` section 4 says "not written"). The figures are those the phase files record; none was re-run for this summary.

## Result

A participant can find public events, see a landing with a server-priced ticket picker, sign up and sign in (own JWT scheme `Participant`), book tickets with the attendees' answers (the server prices the order, a free booking is Confirmed, a paid one stays Pending Payment), edit the attendees' details, read notifications and list the own bookings; staff see the orders of an event of their parish. `StartPayment` answers 409 until a provider exists. Verification mail is off, so no code is mailed.

## What exists (counts)

- Database: scripts 092 (Participant), 093 (Booking), 094 (Discount pricing), 095 (PublicEvent): 8 tables, 1 function, 4 procedures (`usp_Discount_Manage` re-created); each applied twice to the scratch database (hand tests of every ActionId and refusal code, plan checks at 99,990 bookings and 100,000 notifications, 2026-11-14). `optionccom_ed` takes script 111 (`111_Event_Orders_LegacyED.sql`); its objects were found present by the 2026-11-16 pre-flight.
- Backend: 5 controllers (PublicEvent 8, ParticipantAccount 6, ParticipantBooking 5, ParticipantNotification 3, Order 1) = 23 endpoints.
- Frontend: participant app (`event-portal`, port 5187 in `PHASE.md` and `LOG.md`; `PHASES.md` says it moved on 2026-11-16 into `event-acutis`, port 5182) with modules `public-events`, `participant-account`, `bookings`, `notifications`, and the staff module `orders` in `event`.
- Tests: Event Application 443 -> 539 (2026-11-14) -> 966 (`TEST.md`, 2026-11-17); Event API 805 (2026-11-14, none for this phase) -> 1,362 (`TEST.md`, 2026-11-17: +178 = 55 controller and 123 validator tests).

## Evidence

- Scratch database (2026-11-14): scripts applied twice, exit 0; build 0 / 0; no e2e script was written for the scratch database.
- `optionccom_ed`, `e2e-phase5-ed.ps1`: first run 86 cases, 84 Pass, 1 Fail (D5-1), 1 N/A; after the D5-1 fix 86 cases, 85 Pass, 0 Fail, 1 N/A (E5-131 Read Only on Orders, by design), direct and through the gateway.
- `npm run check` passed in the portal app (14 test files, 53 tests) and in `event` on 2026-11-14; not re-run since the move to `event-acutis`; no browser click-through of the portal was done.

## Disagreements between files

- `PHASES.md` dates the 86-case re-run 2026-11-17; `LOG.md` and `TEST.md` say 2026-11-16 (used here).
- Test counts: `PHASES.md` and the 2026-11-14 text say 805 API tests; the newest `TEST.md` entry says 1,362 (used here).

## Not done / open

- Scripts 092 to 095 on `optionccom_parish` (after 088 to 091) and the end-to-end run there; the scratch `e2e-phase5.ps1` was never written; regression run of phases 0 to 4 for this phase not done.
- Owner click-through UI-1 to UI-19 and confirmation of P5-1 to P5-17; payment provider decision EV6 (E-A.116 Deferred).
- Missing tests (`TEST.md`): booking actions of `ParticipantBookingController`, `Security/OrderAccessTests.cs`, `Security/ParticipantAuthenticationTests.cs`, repository tests.
- Known gaps: no rate limit on anonymous endpoints and no sign-in lockout; an expired licence does not stop the participant side; no confirm, cancel, refund or manual payment action; an event with bookings can still be deleted; open question whether the portal app joins rule F-15.
