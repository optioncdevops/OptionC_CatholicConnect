# Phase 8 - Donations and In-kind Items (Event side) - LOG

Append-only. One line per step, dated, with the evidence. This file was written on 2026-11-17 from the state recorded in `PHASES.md`, `PHASE.md`, `API-CONTRACT.md` and the e2e script; the entries marked [reconstructed] were not logged when they happened and carry only the facts those files give.

- 2026-11-17 [start] [reconstructed] Phase started on the owner decision "Event phase 8 uses its own tables in the Event schema; it does not depend on Donor phase 2 and reads and writes no Donor table; Donor stays a separate system". The earlier plan to build on the tables of Donor phase 2 is withdrawn. Phases 5 to 7 and 9 still wait for the owner (rule "one phase at a time" waived); the defaults P8-1 to P8-13 are in force.
- 2026-11-17 [design] [reconstructed] `PHASE.md` section 2: decisions P8-1 to P8-13, scripts 117 and 118, 2 controllers (Donation 5 endpoints, InKindItem 11) and the modules `donations` and `in-kind-gifts` of the `event` app. `API-CONTRACT.md` written (16 endpoints).
- 2026-11-17 [database] [reconstructed] Script 117 (`Event.Donation`, `Event.InKindItem`, `Event.InKindGift`, `Event.usp_Donation_Manage` with 5 ActionIds, `Event.usp_InKindItem_Manage` with 11) applied twice to the scratch database: hand tests of every ActionId, plan check at 100,001 donations and 100,003 gifts (figures in the script header). Script 118 (`_LegacyED`) applied twice to `optionccom_ed` on the instruction of the lead. **Neither is on `optionccom_parish`.**
- 2026-11-17 [backend] [reconstructed] 16 endpoints in 2 controllers, 178 new tests (Event API 74, Event Application 104), Release build 0 errors 0 warnings.
- 2026-11-17 [frontend] [reconstructed] Modules `donations` and `in-kind-gifts` in `event`; `npm run check` recorded as passing (not re-run in this entry).
- 2026-11-17 [e2e] [reconstructed] `e2e-phase8-ed.ps1` on `optionccom_ed`, direct and through a second gateway: 80 cases, 77 Pass, 1 Fail, 2 N/A. The one failure was the validation-before-right ordering (a Deny account sending an invalid body got 400, not 403); the 2 N/A are the Read Only rows (no AccessRight 2 on `optionccom_ed`).
- 2026-11-17 [e2e] Re-run direct (`https://localhost:5085`) on a fresh build of the current source, `optionccom_ed`, tag 196054: **80 cases, 78 Pass, 0 Fail, 2 N/A**. The validation-before-right case now passes: the right is checked before validation (`FeatureAccessFilter.FilterOrder` = -1000, below the FluentValidation filter). The gateway run was not repeated after the fix. The API was stopped after the run.
- 2026-11-17 [notes] `LOG.md` and `TEST.md` created (they were missing although `PHASE.md` section 4 listed them as done); the Phase 8 row of `PHASES.md` corrected to the 78 / 0 / 2 result.

## Open

- Owner click-through of `donations` and `in-kind-gifts` (`TEST.md`, Not Run).
- Owner decisions P8-1 to P8-13, including D1 (a bridge between Event and Donor), D2 (sponsors with an in-kind donation stay out of the item list, P8-10), D3 (the "Fund Raised" card of the budgets, P8-11).
- Scripts 117 on `optionccom_parish` (waits for the owner, like 088 to 091 and 121); the gateway re-run after the ordering fix; a `SUMMARY.md` (listed as done in `PHASE.md` section 4 but the file does not exist).
- 2026-11-17 [gateway] e2e-phase8-ed.ps1 re-run on a fresh build (0 / 0) direct and through the gateway (http://localhost:5080/event), optionccom_ed: 80 cases each, 78 Pass, 0 Fail, 2 N/A (by design); the gateway re-run after the ordering fix is done. Listeners stopped afterwards.
