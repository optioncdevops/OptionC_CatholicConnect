# Phase 8 - Donor Parity Review and Close-out

State: Closed (2026-11-19) | Started: 2026-11-19 | Depends on: all Donor phases (0 to 7 Closed) | Scope: coverage check of every Donor row, the security list (D-B.38), re-run of every end-to-end script, the owner's click-through collected in one list, final notes | Items: 1 row of this phase (D-B.38) plus the 11 cross-cutting `Merged` rows still at `Analyzed` / `Merged`

Started on the owner's "phase 8" (2026-11-19). Nothing is built unless the review finds a gap; a gap is fixed in this phase (numbered script from `040`, tests) or recorded as an open item for the owner. The MattMoney integration (D-A.29, D-B.34, `Deferred`) comes after this phase (owner 2026-11-17).

## 1. Scope (items)

| Item | Legacy item (shortened) | Disposition | State | Note |
|---|---|---|---|---|
| D-B.38 | Critical security defects to fix by design in the new system: open ErrorLog file read/delete, SetSessionStorage bypass, unauthenticated payment callbacks, IDOR on every id, SQL injection in survey title check, stored XSS, secrets in static files, state change by GET | Merged | Tested | all 8 fixed; the review's two new findings (shared JWT audience, no rate limit) fixed in this phase (`SUMMARY.md`) |

The cross-cutting `Merged` rows without a final state are settled with evidence in this phase: D-A.42, D-A.43, D-A.44, D-A.47, D-B.30, D-B.32, D-B.33, D-B.35, D-B.36, D-B.37, D-B.40.

## 2. Design (tracks)

| Track | Work | Who |
|---|---|---|
| A. Coverage | (1) every row of `MAPPING.md` has a final state with evidence; (2) a whole-area sweep of the legacy Donor area: every API route constant of `DMS_CommonVariables.cs` (`DMS_Routings`), every action of the `DMS_*` API controllers, every MVC route of `CommonURLRouting.cs` and the Donor / Admin / SuperAdmin menu of `_LayoutMenu.cshtml` is matched to a new endpoint or page, or to a `Dropped` / `Deferred` / out-of-scope (Volunteer, Event, eForms) reason; anything unmatched is a gap | read-only agent, then the coordinator |
| B. Security list | each of the 8 D-B.38 defects checked against the new Donor API, database and app (code search and the end-to-end evidence of phases 0 to 7) | read-only security agent |
| C. Regression | `dotnet build --no-incremental` 0 / 0, `dotnet test` (Donor), `npm run check` (`donor`), every `e2e-phase{0..7}.ps1` directly and through the gateway | coordinator |
| D. Click-through | the manual cases (`M*`) of every phase's `TEST.md` collected into `CLICK-THROUGH.md` for the owner | coordinator |
| E. Close-out | `MAPPING.md` final states, `PHASES.md`, `Doc/Migration/Donor/README.md`, the architecture notes (both places), `TEST.md`, `SUMMARY.md` | coordinator / doc-sync |

## 3. Work breakdown

- [x] A. Coverage sweep and the final states of the `Merged` rows
- [x] B. D-B.38 verified item by item; the two new findings fixed (Donor JWT audience, rate limit)
- [x] C. Build 0 / 0, tests, e2e 0 to 8 direct and through the gateway (`npm run check` not needed: no frontend change)
- [x] D. `CLICK-THROUGH.md`
- [x] Gaps fixed or recorded as owner items
- [x] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for this phase; every row of `MAPPING.md` in a final state; the owner's click-through stays `Not Run` until the owner runs it.
