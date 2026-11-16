# Phase 8 - summary (written 2026-11-16, phase in `Testing`)

## Result

Items 5.3 Announcements and 5.4 Bishop's Message are built and tested through the API against the shared development database (51 of 51 end-to-end cases); the diocese app has the two modules and passes `npm run check`. The owner's click-through and a run through the gateway are open, so the phase is `Testing`, not `Closed`.

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 1 | 100 (applied twice to the shared development database); next free number 101 |
| Objects | see script 100 | `dbo.Announcement` and `dbo.AnnouncementAudience` (already on the shared database, defined guarded in the script), `Diocese.BishopMessage`, `Diocese.usp_Announcement_Manage`, `Diocese.usp_BishopMessage_Manage`, index `IX_Announcement_Diocese_List` |
| Endpoints | 8 | Announcement 6 (feature 5), BishopMessage 2 (feature 6) |
| Backend tests | 117 new | Diocese API 1,455 and Application 1,028 in all (re-run by the orchestrator: all pass, build 0 warnings, 0 errors) |
| End to end | 51 cases | `e2e-phase8.ps1`, two temporary fictional dioceses, cleanup counts equal the baseline (agent report) |
| Frontend | 2 modules | `announcements`, `bishop-message`; `npm run check` exit 0 (19 files, 70 tests) |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors (orchestrator).
- `dotnet test CatholicConnect.slnx --no-build`: every project passes (orchestrator).
- `npm run check` in `Source/Frontend/diocese`: exit 0 (orchestrator).
- Script 100 twice; plan check at 100,000 rows (100 dioceses of 1,000 rows: 31 to 120 ms a call; all rows in one diocese, a stress case: Admin up to 119 ms, Pastor 198 to 775 ms, not tuned further); `e2e-phase8.ps1 -UseUserSecrets` 51 of 51: backend agent report, evidence in `TEST.md`.

## Differences from the plan

- The announcement tables already existed on the shared database (see README D18): the JSON field is `content` (not `body`), the audience table is `dbo.AnnouncementAudience` and the field `audienceIds`; the message table is `Diocese.BishopMessage`, not `dbo`.
- A plain index replaces the planned filtered one because the list did not match the filtered index.
- The "today" of the date rule is the UTC date; `SaveMessage` is a `PUT` answering 200 "Saved Successfully.".

## Legacy defects fixed / not reproduced

The anonymous controller; the role, user, diocese and author taken from the browser, so visibility was bypassable; the update without a diocese check that overwrote the diocese and author; the update branch that answered 200 and then -99; the author rule that only the UI knew (now enforced on the server); stored XSS through `dangerouslySetInnerHTML` (the text is plain text and shown as text); the filtered list that sent `createdBy` instead of `userId` so Edit and Delete were disabled; raw HTML of the Bishop's Message on the dashboard.

## Not done / deferred

- A run through the gateway and the owner's browser click-through (`TEST.md` UI-1 to UI-7, all `Not Run`).
- A re-run of the end-to-end script by the orchestrator.
- The dashboard cards that show the latest message and announcements (phase 9).

## Open items

- `dbo.Announcement`, `dbo.AnnouncementAudience` and `Parish.usp_Announcement_Manage` were created on the shared database by the Parish side on 2026-11-13 and no script for them exists in this repository or on origin: the owner or the Parish developer should add their script to the repository (script 100 only repeats the definitions, guarded). The Parish list uses a filtered index that the optimizer does not match for the list (clustered scan, 3,082 reads in the Diocese test): reported, not changed.
- The header of script 100 names MAPPING rows 3.1 and 3.2; they are 5.3 and 5.4 (left, the script was already applied).
- A rich-text editor is a later shared decision; the text stays plain.

## Next phase

Phase 9 Dashboard and general reports (items 1.1, 1.4, 6.2 to 6.6); read `PHASE.md` of `../phase-9-dashboard-and-reports`.
