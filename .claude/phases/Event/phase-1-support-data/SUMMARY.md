# Phase 1 - Event Support Data - summary

State: **Closed by the owner's instruction on 2026-11-13** (the gates of the skill section 6 that stay open: the scripts are on the local scratch database only, the owner has not run the browser click-through or confirmed decisions P1-1 to P1-6). Written 2026-11-13.

## Result

The ten lookups of the legacy Support Data screens exist in the Event service and the `event` app: eight editable lists per parish (location, category, event type, status, offer type, payment type, task category, ticket type) and two read-only global lists (country, state).

## What exists (counts)

- Database: script `080_Event_SupportData.sql` (tables `Event.SupportData`, `Event.SupportDataSeed`; procedure `Event.usp_SupportData_Manage`, ActionIds 1 to 7), applied twice to the scratch database `CcEventScratch`.
- Backend: `SupportDataController` with 7 endpoints (`GetSupportData`, `GetSupportDataById`, `SaveSupportData`, `UpdateSupportData`, `DeleteSupportData`, `GetCountries`, `GetStates`), service, repository, validators, per-list right check (`NodeFeatureAccess` over the Phase 0 filter).
- Frontend: module `modules/support-data` (one generic list page for 8 routes, read-only country and state pages); 10 paths removed from the placeholder list (16 remain).
- Tests: Event API.Tests 32 -> 119, Application.Tests 29 -> 60.

## Commands and results (run by the session, 2026-11-13)

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passes (Event API 119, Application 60).
- `e2e-phase1.ps1`: 86 / 86 direct (5085) and 86 / 86 through the gateway (5080/event, Staging, `--no-launch-profile`); `e2e-phase0.ps1` regression 36 / 36 direct. No test rows left in the scratch database.
- `npm run check` in `Source/Frontend/event`: tsc, ESLint (0 warnings), 66 tests in 18 files, build pass.
- Plan check (script header and `TEST.md`): 100,000 rolled-back rows, first page 3 logical reads, deep page 2,500 210 reads, index seeks only.
- Style greps (private methods, `inheritdoc`): nothing.

## Differences from the plan

- Per-list rights needed a new `NodeFeatureAccess` attribute handled by `FeatureAccessFilter` (Parish has a single right for its whole screen).
- List statements are split by sort direction (not `CASE` in `ORDER BY`) so the index order serves the page.
- Frontend validation texts were aligned to the API texts by the session after the build.

## Legacy defects fixed / not reproduced

Global lists editable by every user (countries and states are now read only here); delete reported success when the row was in use (now 409); duplicate check on trimmed versus untrimmed names; whole table loaded and filtered in the browser; edit without a get-by-id.

## Not done / deferred

Script 080 on `optionccom_parish`; the owner's browser click-through (`TEST.md` UI cases, `Not Run`); owner confirmation of P1-1 to P1-6 (read-only countries and states, name rule, seeded default sets, one generic table, Category and Event Type kept apart, in-use answer). The seeded default names are the session's proposal because the legacy values are not in the repository.

## Open items

`dotnet format --verify-no-changes --severity info` reports IDE0002 and xUnit2032 in `tests/Shared/CatholicConnect.Core.Tests` (not touched by this phase; fix or report to the owner). The menu icon names of script 078 that the shared `navIcons.ts` does not know show a neutral dot (a shared change in all six apps).

## Next phase

Phase 2, Event Core (design in `phase-2-event-core/PHASE.md`, scripts from 081), after the owner answers its open questions and Phase 1 is closed.