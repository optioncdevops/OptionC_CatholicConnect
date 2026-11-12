# Phase 2 - summary (written 2026-11-11, phase in `Testing`)

## Result

The seven Church profile items (Diocese, Vicariate, Parish profile, Edit parish, Mission Parishes list, Mission Parish form, Our Pastors) are built and tested through the API and the database, directly and through the gateway; the `parish` app has their four modules and its prototype parishes module is gone; the owner's browser click-through (`TEST.md` UI-1 to UI-10) is open, so the phase is `Testing`, not `Closed`. The history of past pastors (2.7) is deferred until the Diocese portal has a priest history.

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 2 | 061 (`usp_ChurchProfile_Get`, `usp_ParishProfile_Manage`), 062 (`usp_MissionParish_Manage`); applied twice to `optionccom_parish`; no new table (the shared `dbo.Parish`, `dbo.ParishClergy`, `Diocese.DioceseSetting`, `Diocese.CodeCounter`) |
| Procedures | 3 | `usp_ChurchProfile_Get` (2 actions), `usp_ParishProfile_Manage` (5), `usp_MissionParish_Manage` (6) |
| Endpoints | 13 | `ChurchProfile` 2, `ParishProfile` 5, `MissionParish` 6 (Parish total 37) |
| Shared code | 3 | `ApiActionName.Parish` (13 more names); the `Fact` layout component and the `joinFilled` converter in the six apps |
| Backend tests | 187 new | Parish API 403 (was 286), Parish Application 221 (was 151); solution 2,823 |
| End-to-end cases | 43 | `e2e-phase2.ps1`, 43 / 43 direct and 43 / 43 through the gateway |
| Frontend | 4 modules, 1 shared component, 1 shared converter, 3 app files, 4 prototype files removed | `modules/church-profile`, `parish-profile`, `mission-parishes`, `our-pastors`; `layout/Fact.tsx`; `valueConvert.joinFilled`; `routes/index.tsx`, `placeholder/routes.tsx` (63 paths left), `dashboard/pages/DashboardPage.tsx` (empty state); `modules/parishes`, `app/services/parishService.ts` (+ test), `app/types/parish.ts`, `mocks/parishes.ts` removed |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passed (counts in `TEST.md`).
- `sqlcmd -C -I -b` on 061 and 062: exit 0 twice each.
- Plan check (`TEST.md` DB-4): the mission parish list on 100,000 rolled-back rows under one parent reads the `IX_Parish_MainParishId` range once per statement (1,585 logical reads); the profile and the diocese counts stay on the indexes.
- `e2e-phase2.ps1`: 43 / 43 on `http://localhost:5084`; 43 / 43 on `http://localhost:5080/parish`; the logo folder is clean afterwards.
- `npm run check`: parish 75 tests, diocese 90, parish-acutis 42, event-acutis 42, event 42, donor 42; all pass with zero warnings.

## Differences from the plan

- `MAPPING.md` planned `ParishProfile/GetProfile`, `GetParish`, `GetOptions`, `UpdateParish`, `GetPastorHistory` and a `usp_ParishProfile_Get` / `usp_PastorHistory_Get`: built as `GetParishProfile` (one read for the page and the form), `GetParishOptions`, `GetParishLogo` (the logo as an authenticated image), `UpdateParishProfile` and `GetPastors` over one `usp_ParishProfile_Manage` (ActionId 1 to 5) plus `usp_ChurchProfile_Get`; the Diocese procedure was not reused for the mission parishes (`Parish.usp_MissionParish_Manage` scopes the same rules to the token's parish and shares the diocese counter).
- The `Parish` feature skeleton of the scaffold stays (empty, the scaffold convention); the profile lives in `ParishProfile`.
- Our Pastors shows the current pastor and clergy with their roles; the legacy history by year waits for the priest history of the Diocese portal (no table yet; deferred, not dropped).
- The Diocese page shows the counts that exist (parishes, mission parishes, vicariates); the legacy member, council and group counters (wrong: every diocese, inactive councils) come with their phases; the diocese logo and banners are not served across services.
- A shared `Fact` component (label over value) was added to the six apps for the read-only cards instead of a per-page copy.

## Legacy defects and holes not reproduced

The anonymous `ParishVicariate`, `SubStation` and `Parish` controllers and the parish id from the browser; the edit form that could move the parish to another diocese and re-sent hidden settings; the pastor xref tables deleted and re-inserted from comma lists without a transaction; the vicariate read that threw for a parish without one; the profile as one XML document with a scalar function per counter; the mission parish codes counted from deleted rows and duplicates checked among deleted rows only; the main parish's state shown on a mission parish edit; the delete without a check of the attached users; the image upload of a mission parish (the Diocese portal has none); the pastor history by `YEAR()` on a varchar.

## Not done / deferred

- The owner's browser click-through (`TEST.md` UI-1 to UI-10).
- The history of past pastors (2.7) with the Diocese priest history; the family check of a mission parish delete with the family table of phase 3; the mission parish export with phase 13; the ministry and institute blocks of the Parish page with their phases.

## Open items

- Decisions P1 to P11 and the questions of `Doc/Migration/ParishPortal/README.md` section 6 are unconfirmed.
- `dotnet format` findings in other in-flight work (`PHASES.md` open item 4).
