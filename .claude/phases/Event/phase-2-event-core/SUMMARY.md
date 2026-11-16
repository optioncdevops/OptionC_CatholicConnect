# Phase 2 - Event Core - summary

State: **Testing** (not Closed: the scripts are on the local scratch database only, the owner has not run the browser click-through, and the owner decisions P2-1 to P2-16 and questions 1 to 5 run on the recommended defaults). Written 2026-11-13.

## Result

Events can be created, edited, viewed, listed (tabs All, Ongoing, Upcoming, Past), deleted (soft) and moved through their status in the Event service and the `event` app, with greetings, up to 10 cover images, an organiser logo, per-event module settings and the parish's organisation profile. `dbo.Event` is shared with the Donor service. A Completed event is locked on the server.

## What exists (counts)

- Database: scripts 081 (system key on `Event.SupportData`), 082 (`dbo.Event`), 083 (`Event.EventDetail`, `EventSetting`, `EventImage`, procedures `usp_Event_Manage` ActionIds 1 to 9, `usp_EventImage_Manage`, `usp_EventSetting_Manage`, function `fn_EventIsCompleted`), 084 (`Event.OrganizationProfile`, `usp_OrganizationProfile_Manage`); each applied twice to `CcEventScratch`.
- Backend: four controllers (`Event`, `EventFile`, `EventSetting`, `OrganizationProfile`), services, repositories, validators; shared converter `ConversionHelper.ToTimeOnlyNull` (8 tests).
- Frontend: modules `events`, `event-settings`, `organization-profile`; 13 menu paths remain "Coming Soon".
- Tests: Event API.Tests 119 -> 349, Application.Tests 60 -> 174, Unified.Tests 639 -> 647.

## Commands and results (run by the session, 2026-11-13)

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings. `dotnet test`: every project passes.
- `e2e-phase2.ps1`: 154 / 154 direct and 154 / 154 through the gateway; regression `e2e-phase1.ps1` 86 / 86 and `e2e-phase0.ps1` 36 / 36 direct. Uploaded files and test rows removed, servers stopped.
- `npm run check` in `Source/Frontend/event`: passes (66 tests in 18 files).
- Plan check (agent's figures, in the 083 header and `TEST.md`; not re-run by the session): 100,000 events, first page 3 logical reads, count 864, deep page about 862, no scan of the event table.
- Style greps (private methods, `inheritdoc`): nothing.

## Differences from the plan

- Dates travel as four text fields (`startDate`, `startTime`, `endDate`, `endTime`) in the event's own zone; the SQL converts to UTC.
- The list uses dynamic SQL with a fixed sort whitelist (all values parameters) and reads lookup names after the page, because a join before the page scanned `Event.SupportData`.
- Parameters `UserId`, `Id`, `Name`, `CountryId`, `EventId` moved to `Params.Common` (phase 0 and 1 repositories updated); the phase 1 delete now answers 409 for the system status.
- Extension, signature and size checks of uploads run in the validators only.

## Legacy defects fixed / not reproduced

See `PHASE.md` section 3: saves by GET, ids from the browser, anonymous upload with path traversal, anonymous reads by any id, delete through a get procedure, client-only Completed lock, duplicate Ticketing switches and forced Payment, crash without a cover image, organisation profile that could not be edited.

## Not done / deferred

Scripts 077 to 084 on `optionccom_parish`; the owner's click-through (UI cases `Not Run`); no thumbnails (no imaging package, question 3); no per-event left menu; the view page does not link enabled modules; public (anonymous) event pages belong to phase 5. Known plan limits: the Ongoing and Past tab pages read about 433 pages' worth of index (a few hundred reads at 100,000 events), and sorting by location or status sorts the whole parish.

## Open items

Owner decisions (P2-1 to P2-16, five questions); `dotnet format --verify-no-changes --severity info` reports IMPORTS on `GlobalUsings.cs` files (also in untouched projects) and xUnit2032 in `Core.Tests`; a shared `toPageQuery` helper is copied in two event modules (candidate for `src/app/utilities` in all six apps).

## Next phase

Phase 3, Content (speakers, sponsors, photo gallery), design still to be written; scripts from 085.