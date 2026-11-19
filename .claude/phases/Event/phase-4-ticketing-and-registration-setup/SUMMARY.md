# Phase 4 - Ticketing and Registration Setup - summary

State: **Testing** (not Closed: scripts 088 to 091 are on the scratch database and the legacy `optionccom_ed` path only, not on `optionccom_parish`; the owner has not run the browser click-through; decisions P4-1 to P4-22 run on the recommended defaults). Started 2026-11-13 by the owner's instruction; this summary written 2026-11-17 from `LOG.md`, `TEST.md` and `PHASES.md`.

## Result

A parish staff user can set up tickets (with server-made ticket codes, limits and sales window), discounts (percentage or amount, for chosen tickets, with a price preview), the registration form and registration settings, and marketing and invitations (mail off) for an event of their parish, in the Event service and the `event` app. A Completed event, a module switch that is off and every right are enforced on the server.

## What exists (counts)

- Database: scripts 088 (Ticket), 089 (Discount), 090 (Registration), 091 (Invitation), each applied twice to the scratch database (hand tests of every ActionId, plan checks at 100,000 rows); `optionccom_ed` takes the `_LegacyED` text (script 110).
- Backend: 4 controllers (Ticket 6 actions, Discount 7, Registration 5, Invitation 3) = 21 endpoints; `ISmtpMailService` and `EventPortalSetting` for invitations (mail off).
- Frontend: modules `tickets`, `discounts`, `registration-form`, `promotions` in `event`.
- Tests: Event API 567 -> 805, Event Application 319 -> 443 at the end of the phase (1,450 and 1,080 on 2026-11-17 for the whole Event service).

## Evidence

- `e2e-phase4.ps1` on the scratch database: 69 / 69 direct and through the gateway (2026-11-14).
- `e2e-phase4-ed.ps1` on `optionccom_ed`: 95 cases, 92 Pass, 0 Fail, 3 N/A direct and through the gateway (2026-11-16); direct again on a fresh build 2026-11-17 with the same result.
- `npm run check` in `event` passed and an agent click-through in the in-app browser passed (2026-11-14); not re-run on 2026-11-17.

## Not done / open

- Scripts 088 to 091 on `optionccom_parish` and the end-to-end run there.
- Owner click-through (`TEST.md`, Not Run) and owner confirmation of P4-1 to P4-22.
- Participant parts deferred to phase 5 (E-A.24, E-A.64); resend of invitations once mail is on.
- Gateway run after the 2026-11-17 fixes.
