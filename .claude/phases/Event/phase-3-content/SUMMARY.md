# Phase 3 - Event Content - summary

State: **Testing** (not Closed: the scripts are on the local scratch database only, the owner has not run the browser click-through, and the owner decisions P3-1 to P3-15 run on the recommended defaults). Written 2026-11-13. Started by the owner's instruction while phases 0 and 2 were still Testing (logged in `PHASES.md`, "Plan changes").

## Result

A parish staff user can manage the speakers (typed or an existing parish user, with a logo), the sponsors (Title or Associate, an amount or an in-kind gift, with a logo) and the photo gallery (upload, view, delete) of an event of their parish, in the Event service and the `event` app. A Completed event and a switched-off module lock every write on the server; reads stay allowed.

## What exists (counts)

- Database: scripts 085 (`Event.Speaker`, `Event.usp_Speaker_Manage` ActionIds 1 to 8), 086 (`Event.Sponsor`, `Event.usp_Sponsor_Manage` 1 to 7), 087 (`Event.EventPhoto`, `Event.usp_EventPhoto_Manage` 1 to 4); each applied twice to `CcEventScratch`. Next free script number: 088.
- Backend: controllers `Speaker` (9 actions), `Sponsor` (8), `PhotoGallery` (4) = 21 endpoints, all `[Authorize]` and checked against features 8, 9 and 10; `Params.Common.FileName` moved from `Params.EventFile`; `ApiActionName.Event` +21.
- Frontend: modules `speakers`, `sponsors`, `photo-gallery` (list, add / edit form pages, logo upload, gallery grid with viewer, upload in batches); a Content card on the event view page; placeholder paths 13 -> 10. Shared `ImagePreview` got an optional `fit` prop in all six apps (byte-identical).
- Tests: Event API.Tests 349 -> 567, Event Application.Tests 174 -> 319.

## Commands and results

Run by the session on 2026-11-13:
- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings. `dotnet test --no-build`: every project passes (Event API 567, Application 319). Nothing listens on 5085 or 5080.
- `npm run check` in `Source/Frontend/event`: exit 0 (18 test files, 66 tests). SHA-256 of `src/app/components/ui/ImagePreview.tsx` identical in the six apps.

Reported by the helper agents (not re-run by the session):
- `e2e-phase3.ps1`: 80 / 80 direct and 80 / 80 through the gateway; regressions `e2e-phase2.ps1` 154 / 154, `e2e-phase1.ps1` 86 / 86, `e2e-phase0.ps1` 36 / 36 direct.
- `npm run check` exit 0 in the other five apps.
- Plan check on 100,000 rolled-back rows per table: speaker page 6 / 4 reads (name), 38 / 39 (e-mail), search 16 with count 2,076; sponsor page 3, count 758; photo page 3, count 1,212; photo limit check 9; duplicate e-mail check 3.

## Differences from the plan

- The legacy card lists are server-bound tables with a logo per row; the add / edit modals are form pages (F-4, F-14, F-21).
- The form pages make a one-row list call to read the event name and the lock flags, because the get-by-id endpoints do not return them.
- Each module has its own event picker copy (a module never imports another module).

## Legacy defects fixed / not reproduced

Saves by GET, ids and scope from the browser, anonymous upload helper (`SaveUniqueFile`) writing to public folders, no Completed-event lock on the server, no module-switch check on the server. Details in `PHASE.md` section 3.

## Not done / deferred

- Scripts 085 to 087 on `optionccom_parish` and the end-to-end run there.
- Owner click-through (UI-1 to UI-5 `Not Run`).
- Anonymous public speaker, sponsor and gallery lists: phase 5.
- No thumbnails (no imaging package, same as phase 2).

## Open items

- Owner decisions P3-1 to P3-15 (`PHASE.md` section 2.6).
- Known plan limit: the speaker search count reads every speaker row of the event (2,076 reads at 100,000).
- Photo captions format the UTC `createdAt`, so the day can differ around midnight.
- Phase 2 gap found here: `UploadEventImages` accepts 10 images of 2 MB in one request, which can exceed the gateway's 10 MB body limit.

## Next phase

Phase 4, Ticketing and Registration Setup (scripts from 088), started the same day by the owner's instruction.
