# Phase 6 - Attendees, Check-in and Badges - summary

State: **In Progress** as `PHASES.md` says (not Closed: scripts 096 and 097 are on the scratch database only, script 121 is not applied to `optionccom_parish`, the owner has not run the click-through, decisions P6-1 to P6-12 run on defaults). Started 2026-11-14 by the owner's instruction; this summary written 2026-11-17 from `PHASE.md`, `LOG.md`, `TEST.md`, `API-CONTRACT.md` and the phase 6 row of `PHASES.md`. The figures are those the phase files record.

## Result

A parish staff user can, in the Event service and the `event` app, add, edit, delete, import (Excel) and export a template of attendees, check attendees in by code or by row (and undo), and create badge templates, preview and print badges. The add, import, delete and check-in rules, the Completed event lock and the rights (features 28 Attendees, 29 Check-In, 30 Badges) are enforced on the server.

## What exists (counts)

- Database: scripts 096 (Attendee, staff bookings) and 097 (Badge) applied twice to the scratch database on 2026-11-14 (hand tests of every ActionId, plan check at 100,000 attendees); `optionccom_ed` takes the `_LegacyED` text (script 112). Fix scripts (decision P6-14, 2026-11-17): 121 for `optionccom_parish` (not applied, waits for the owner) and 122 for `optionccom_ed` (applied twice).
- Backend: 3 controllers (Attendee 7, CheckIn 4, Badge 8) = 19 endpoints (`API-CONTRACT.md`).
- Frontend: modules `attendees`, `check-in`, `badges` exist in `event` (`PHASES.md`, 2026-11-17 reconciliation).
- Tests: Event API 805 -> 897 and Application 539 -> 647 at the end of the phase (2026-11-14, build 0 / 0); 1,450 (API) and 1,080 (Application) for the whole Event service on 2026-11-17 after the fixes (Application +6, API +1).

## Evidence

- Scratch database: no end-to-end script; hand tests and the plan check only (2026-11-14).
- `optionccom_ed`, `e2e-phase6-ed.ps1`, 2026-11-17, before the fix: direct 117 cases, 109 Pass, 5 Fail, 3 N/A; through a private gateway the same five defects.
- 2026-11-17 fixes (P6-14): ids below 1 answer 400 (E6-08, E6-49); badge template title and body give the catalog messages (E6-73); attendees of Cancelled bookings are treated as not found and left out of the print (E6-46, E6-84) by scripts 121 and 122.
- After the fix, direct, fresh build, 2026-11-17: 117 cases, **114 Pass, 0 Fail, 3 N/A** (Read Only, by design). The gateway run was not repeated after the fix.
- Build 0 errors and 0 warnings and `dotnet test` pass (2026-11-14 and again with the 2026-11-17 fix).

## Disagreements between files

- `PHASE.md` still says the frontend and end to end are not done; `PHASES.md` and `LOG.md` (newer) say they exist and were run.
- `PHASE.md` P6-1 says default rights are Admin only; the `LOG.md` 2026-11-14 database entry says script 096 seeded roles 1, 6, 7, 11 and 12 Read/Write. Not resolved: owner to confirm.
- `TEST.md` result tables are the first run (109 / 5 / 3); the post-fix run is in `LOG.md` and `PHASES.md`.

## Not done / open

- Scripts 096, 097 and 121 on `optionccom_parish` and an end-to-end run there.
- Gateway run after the 2026-11-17 fixes.
- Read Only rights not tested (does not exist on `optionccom_ed`); camera or scanner device not covered.
- Phase 5 controller and validator tests and a security test of the filter (`PHASE.md` section 3, unchecked).
- Owner click-through (not run) and confirmation of P6-1 to P6-12.
