# Phase 7 - Operations - summary

State: **In Progress** (as `PHASES.md` says; not Closed: scripts 098 to 101 are on the scratch database only, script 113 is on `optionccom_ed` only, neither is on `optionccom_parish`; no owner click-through; decisions P7-1 to P7-13 run on the recommended defaults). Started 2026-11-14 by the owner's instruction (rule "one phase at a time" waived again); this summary written 2026-11-17 from `PHASE.md`, `LOG.md`, `TEST.md`, `API-CONTRACT.md` and the phase row of `PHASES.md`. The figures are those the phase files record.

## Result

A parish staff user can keep budgets with expenses and one attachment per expense, an event checklist, a parish contact directory (with a Parish Users tab) and link-only live streams for an event of their parish, in the Event service and the `event` app; a participant with a Confirmed booking sees the join links in the participant app. A Completed event, a module switch that is off and every right are enforced on the server.

## What exists (counts)

- Database: scripts 098 (Budget, Expense; 12 ActionIds), 099 (ChecklistTask; 8), 100 (Contact, ContactUserFavourite; 8), 101 (LiveStream and feature 39; 6), each applied twice to the scratch database (2026-11-14; hand tests of every ActionId, plan checks at 100,000 rows). Script `113_Event_Operations_LegacyED.sql` (same objects with `OrgId`) applied twice to `optionccom_ed` (2026-11-16).
- Backend: 4 controllers (Budget 13, Checklist 8, Contact 8, LiveStream 5) plus `ParticipantBooking/GetMyLiveStreams` = 35 endpoints.
- Frontend: `event` modules `budgets`, `checklist`, `contacts`, `live-streaming`; participant module `participant-live-streams`.
- Tests: Event API 897 -> 1,049 and Application 647 -> 841 at the end of the phase (2026-11-14, build 0 / 0); 1,449 and 1,074 on 2026-11-17 before the phase 6 fix.

## Evidence

- Scratch database: no `e2e-phase7.ps1`; hand tests and plan checks only (2026-11-14).
- `e2e-phase7-ed.ps1` on `optionccom_ed`, first run 2026-11-16, direct and through the gateway: 173 cases each, 163 Pass, 5 Fail, 5 N/A.
- Fresh build, direct, 2026-11-17: 164 Pass, 4 Fail, 5 N/A (validation-before-right E7-158 fixed: the right filter runs before the validation filter).
- After the Dapper fix, 2026-11-17, direct, in the failing order: **168 of 173, 0 Fail, 5 N/A**. The `Budget/GetExpenseById` 500 (E7-36, E7-41, E7-145, E7-149) had its root cause in a shared Dapper cache problem, fixed in `CatholicConnect.Persistence` `DapperHandler.QueryMultipleAsync` (the same latent risk existed in every service). Same day: phase 9 74 of 78 (0 Fail, 4 N/A), phase 10 17 of 17; build 0 warnings, 0 errors.
- `npm run check` passed in `event` and the participant app on 2026-11-16; not re-run since.

## Disagreements between files

- `PHASE.md` section 4 still shows end to end and frontend unchecked; `LOG.md` and `PHASES.md` (newer) say both exist.
- The `TEST.md` table (163 / 5 Fail) is superseded by the `LOG.md` 2026-11-17 entries (168 of 173, 0 Fail).
- The `LOG.md` [defects] entry calls the GetExpenseById 500 a stale binary; the later [rerun] and [root cause + fix] entries correct that.

## Not done / open

- Owner decisions P7-1 to P7-13 and the owner click-through.
- Scripts 098 to 101 on `optionccom_parish` and the end-to-end run there.
- Gateway run of `e2e-phase7-ed.ps1` after the 2026-11-17 fixes.
- No automated test of the Dapper handler fix (needs a database); the Parish, Diocese and Donor e2e scripts were not re-run on the fixed handler.
- Missing unit tests (`TEST.md`): `Security/*AccessTests.cs` for the four controllers and a repository test of the `GetExpenseByIdAsync` parameters.
- 5 N/A by design: Read Only x4 and Completed on contacts.
- Dashboard checklist widget (E-B.43) went to phase 10 (P7-13).
