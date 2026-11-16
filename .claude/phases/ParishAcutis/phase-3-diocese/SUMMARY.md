# Phase 3 - summary (status at 2026-11-10)

**State: Testing.** Database, API and the three Diocese pages are built and tested as far as an agent can without a browser. Not Closed: the owner's browser click-through is outstanding and the pages have only been run in mock mode against the API contract.

## Result

The Acutis administrators can administer dioceses across the platform. Creating a diocese is one transaction: the `dbo.Diocese` row, its portal administrator account (password stored as a hash, never returned), and its default `Diocese.ModuleRight` rows; the new administrator is accepted by the Diocese service's own sign-in (proved with the typed password against the Diocese API on port 5083). Update changes only what the form edits and the administrator only through the diocese; a password changes only when a new one is typed. Delete is refused while the diocese still has parishes, vicariates, mission parishes or other users, and otherwise soft-deletes the diocese and its administrator only (the legacy soft-deleted every user of the diocese). Duplicate code, name and administrator e-mail are refused, also under a concurrent double submit. The users of a diocese are a read-only paged list without any password column.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 5 | `028_dbo_Diocese_AdminUser.sql` (`dbo.Diocese.AdminUserId`), `029_ParishAcutis_DioceseDefaultRight.sql` (default rights table), `030_ParishAcutis_Diocese.sql` (`usp_Diocese_Manage`), `031_dbo_Diocese_ListIndexes.sql`, `032_ParishAcutis_Diocese_V2.sql` |
| Tables | 1 new, 1 column | `ParishAcutis.DioceseDefaultRight`; `dbo.Diocese.AdminUserId`; unique `UX_Diocese_Name`; covering list indexes |
| Procedures | 1 | `ParishAcutis.usp_Diocese_Manage` (ActionId 1 to 8: insert, update, delete, get by id, paged list, options, users of a diocese, logo file name) |
| Endpoints | 8 | `Diocese/GetDioceses, GetDiocese, GetDioceseOptions, GetDioceseUsers, GetLogo, SaveDiocese, UpdateDiocese, DeleteDiocese` |
| Backend tests | ParishAcutis API 403 (was 261), Application 182 (was 127) | Diocese service tests unchanged and passing |
| End-to-end | 55 cases | 55 / 55 direct and 55 / 55 through the gateway (agent-reported; the figure was 54 before case API-2.10 of the 2026-11-10 addendum; re-run 2026-11-12 on the current model: 55 / 55 direct) |
| Frontend | `dioceseService` (+ test), mock, module `dioceses` (list, form, users), 69 new tests | `npm run check`: 243 tests in 26 files, then 244 after the shared row-click fix |

## Commands and results

| Command | Result |
|---|---|
| scripts 028 to 032, `sqlcmd -C -I -b`, twice each | exit 0 (agent-reported) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (agent-reported; re-run by the phase 4 agent as its step 0, see phase 4 log) |
| `dotnet test CatholicConnect.slnx` | all pass (agent-reported: ParishAcutis API 403, Application 182, Diocese API 125, Diocese Application 132, Core 230, Unified 600, Gateway 85) |
| `e2e-phase3.ps1` | 55 / 55 direct and through the gateway (agent-reported; 55 / 55 direct again on 2026-11-12 after the script was brought to the model of scripts 050 and 051) |
| plan check on 100,000 dioceses and 100,000 users of one diocese | every call under 400 ms after the fixes below; the users deep page (offset 50,000) is about 400 ms and the user sorts other than name are not tuned (recorded in `TEST.md`) |
| `npm run check` (parish-acutis) | pass: 243 tests in 26 files (coordinator-verified), 244 after the shared fix |
| `npm run check` in all six apps after the shared `DataTable` fix | pass: parish-acutis 244, event-acutis 66, diocese 114, parish 71, event 66, donor 66 (coordinator-verified; `DataTable` files byte-identical) |

## Differences from the plan

- ActionId 8 (logo file name) was added to `usp_Diocese_Manage`; the default rights are a table (`DioceseDefaultRight`) and not a rule inside the procedure; a unique `UX_Diocese_Name` was added.
- **Failure and fixes:** the first plan check failed (list calls 1.8 to 2.3 s). The unique name index cannot deliver the order `(Name, Id)`, so every page sorted all rows: script 031 adds covering list indexes. The "in use" flag scanned `dbo.UserAccount`: script 032 reads it with three forced seeks. Scripts 031 and 032 were amended after their first apply because they had not left this change (logged in `LOG.md`).
- The default rights of roles 4, 5, 6, 7, 8, 9, 11, 12 and 35 are an assumption (only role 1 matches the go-live matrix); the owner must confirm the matrix.
- Field lengths equal the columns (code 20, motto 50, city 50): no column was widened. The legacy bishop selects are not in the form (the API contract has none).
- The Diocese pages have no sign-in-as button (Deferred, phase 7) and no password column; Edit labels the administrator password "New Password"; the closed-filter control is not on the list yet (the API supports it).
- The shared row-menu defect found while building the pages was fixed in all six apps (see above).

## Legacy defects fixed / not reproduced

Anonymous access; plaintext password returned by the edit call and the users grid; password re-encrypted and overwritten on every save; audit user ids from the browser; unrestricted logo upload to a public folder; delete soft-deleting every user of the diocese; no transaction on save (and about 280 rights rows with nine statements: now one set-based insert); `DioceseClosedHistory` (Dropped); the dead users-list call (Dropped).

## Not done / deferred

- Browser click-through (UI cases) and the pages against the real API.
- Sign-in-as the diocese administrator (phase 7), logo display in the Diocese portal (a logo uploaded here lives in the ParishAcutis file folder only), the closed-filter control.

## Open items

1. **Regression to fix (assigned to phase 4):** `UX_Diocese_Name` makes a duplicate name typed in the Diocese portal's profile update fail at the index with HTTP 500, because the Diocese service does not check the name. Phase 4 was asked to make that service answer a typed 409.
2. Owner confirmation of the default rights matrix and of the decisions above.
3. User sorts other than name and the deepest users page are not tuned.

## Next phase

Phase 4, Parish management: backend in progress.

## Addendum 2026-11-10: frontend rework

**Frontend rework (2026-11-10).** On the owner's instruction the frontend tests and the feature mock files created in this phase were deleted, and the module was rebuilt to `frontend-standards` F-1 to F-27 (feature layout with `types`, `validators`, `utils`, `services`, `hooks`, `routes/index.tsx`, `index.ts`; limits as validator constants; shared converters and hooks; stable ids; Cancel then Save; routes `/add-x`, `/edit-x` with the id in `location.state`; `//#region` blocks; title-only page header). Test counts, mock files and route names quoted above for the frontend are superseded; `npm run check` passes (zero warnings) in the app; the browser click-through is still open. See `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md` and `.claude/architecture/ParishAcutis/frontend/SKILL.md`.
