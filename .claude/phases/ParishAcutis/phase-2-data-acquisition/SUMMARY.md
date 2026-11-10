# Phase 2 - summary (status at 2026-11-09)

**State: Testing.** Database, API and the frontend page are built and tested as far as an agent can without a browser. Not Closed: the owner's browser click-through is outstanding and the page has only been run in mock mode.

## Result

The Data Acquisition page of the Acutis portal works end to end on the API: four lists (Diocese Role, Parish Role, Country, State) over the shared `dbo.Role`, `dbo.Country`, `dbo.State` tables, each paged, sorted and searched on the server, with add, rename and delete. System roles are read-only, a row in use cannot be deleted, a duplicate name is refused, and a row of another type cannot be renamed through the wrong node. The legacy procedures built SQL by string concatenation (injectable); the new procedure is static and parameterised, and a name like `'; DROP TABLE` is stored as plain text.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 2 | `026_dbo_SupportData_Schema.sql` (role type 2 allowed in `CK_Role_RoleType`; audit columns on `dbo.Country` and `dbo.State`; unique `UX_Role_RoleType_Name` and `UX_State_CountryId_Name`; list indexes), `027_ParishAcutis_SupportData.sql` |
| Procedures | 1 | `ParishAcutis.usp_SupportData_Manage` (`@SupportDataId` 1 to 4, `@ActionId` 1 to 6, static SQL) |
| Endpoints | 6 | `SupportData/GetSupportData, GetSupportDataById, SaveSupportData, UpdateSupportData, DeleteSupportData, GetCountryOptions` |
| Backend tests | ParishAcutis API 261 (was 176), Application 127 (was 84) | full solution passes |
| End-to-end | 75 cases | all pass direct (5081) and through the gateway (5080) (reported by the implementing agent; not re-run by the coordinator) |
| Frontend | types, `supportDataService` (+ test), mock, module `data-acquisition` (page, modal, hook, schema), 38 new tests | `npm run check`: 174 tests in 23 files (was 136) |

## Commands and results (2026-11-09)

| Command | Result |
|---|---|
| scripts 026 and 027, `sqlcmd -C -I -b`, twice each | exit 0 (reported by the agent) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (run by the coordinator) |
| `dotnet test CatholicConnect.slnx --no-build` | all pass, including Diocese API 125 / Application 132, Core 230, Unified 600 (run by the coordinator) |
| `e2e-phase2.ps1` | 75 / 75 direct and 75 / 75 through the gateway (agent-reported) |
| plan check on 100,000 roles, countries and states (rolled back; counts back to 24 / 232 / 69) | every page 15 to 89 ms except a sort by country over 100,000 states (about 220 to 245 ms) and page 2,000 descending (about 220 ms): volumes that do not exist in reality (real: 24 roles, 232 countries, 69 states) |
| `npm run check` (parish-acutis) | pass: 174 tests in 23 files, 0 lint warnings, build ok (run by the coordinator) |

## Differences from the plan

- **Failure and fix:** the first end-to-end run passed 65 of 75: `GetSupportDataById` returned 500 after a list call, because Dapper shares one cached command setup between a `QueryMultipleAsync` list call and a `QueryFirstOrDefaultAsync<T>` call on the same procedure with the same row type, so the by-id call lost its parameters. Fixed with a separate row type (`SupportDataEditResult`). The same trap applies to every future feature; it is recorded in the backend note and in `IMPLEMENTATION-BRIEF.md`. The shared `DapperHandler` was not changed.
- The role total count scanned the whole role table; rewritten as two index seeks.
- Type 0 roles ("both") are shown read-only in both role nodes; state names are unique per country (not across countries, legacy F-31); countries and states are hard-deleted (refused while referenced), roles soft-deleted; name limits 50 (roles) and 60 (country, state) follow the column sizes (the legacy form allowed 100).
- The node picker is the shared `Tabs`, not a left tree; the grid adds a Country column, System and In Use badges, a state country filter and a delete confirmation; "Save" became "Save Changes".

## Legacy defects fixed / not reproduced

Dynamic SQL built by concatenation and run with `EXEC`; `IsDefault` true for every row (so Edit disabled everywhere); delete with no in-use check; any role renameable through node 1 or 2; deleted countries and states loadable; the `ReferenceError` in the 500 toast branch; duplicate check ignoring the type; anonymous access.

## Not done / deferred

- Browser click-through (UI-6) and a run of the page against the real API.
- The Excel / PDF export button (it was disabled in the legacy page).

## Open items

1. Confirm the defaults above (type 0 roles read-only, hard delete of country and state, name limits).
2. The frontend must treat only 401 as sign-out (403 / 409 / 422 are messages): done in the page; keep it for later pages.
3. `dotnet format --verify-no-changes` is not clean repo-wide (line endings, import order in `GlobalUsings.cs`); the build is clean.

## Next phase

Phase 3, Diocese management: backend in progress.

## Addendum 2026-11-10: frontend rework

**Frontend rework (2026-11-10).** On the owner's instruction the frontend tests and the feature mock files created in this phase were deleted, and the module was rebuilt to `frontend-standards` F-1 to F-27 (feature layout with `types`, `validators`, `utils`, `services`, `hooks`, `routes/index.tsx`, `index.ts`; limits as validator constants; shared converters and hooks; stable ids; Cancel then Save; routes `/add-x`, `/edit-x` with the id in `location.state`; `//#region` blocks; title-only page header). Test counts, mock files and route names quoted above for the frontend are superseded; `npm run check` passes (zero warnings) in the app; the browser click-through is still open. See `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md` and `.claude/architecture/ParishAcutis/frontend/SKILL.md`.
