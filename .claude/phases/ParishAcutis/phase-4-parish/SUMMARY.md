# Phase 4 - summary (status at 2026-11-10)

**State: Testing.** Database, API and the three Parish pages are built and tested as far as an agent can without a browser. Not Closed: the owner's browser click-through is outstanding and the pages have only run in mock mode against the API contract.

## Result

The Acutis administrators can administer parishes across all dioceses. The list is paged across dioceses with a diocese filter, search, sort and the mission-parish count per row. A parish is created in one transaction with its administrator account (hash only, never returned) and its clergy; the administrator is addressed through the parish, never by a client user id, so one parish can no longer overwrite another parish's account (legacy S-6). Update now saves the state, the member-registration switch and the e-mail correctly. Delete is refused while the parish has mission parishes, a pastor or clergy, or other accounts, and otherwise soft-deletes the parish and its administrator only. The parish administrator is refused by the Diocese portal sign-in (no Diocese portal access). A duplicate diocese name typed in the Diocese portal now answers a 409 instead of a 500 (regression from phase 3, fixed here).

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 3 | `033_dbo_Parish_AcutisAdmin.sql` (`IsMemberRegistrationEnabled`, narrow list indexes `IX_Parish_AcutisList*`, `IX_UserAccount_ParishUsers`), `034_ParishAcutis_Parish.sql` (`usp_Parish_Manage`, ActionId 1 to 8), `035_Diocese_DioceseProfile_NameConflict.sql` (`Diocese.usp_Diocese_UpdateProfile` v2) |
| Endpoints | 8 | `Parish/GetParishes, GetParish, GetParishOptions, GetParishUsers, GetLogo, SaveParish, UpdateParish, DeleteParish` |
| Backend tests | ParishAcutis API 564 (was 403), Application 242 (was 182), Diocese API 126 (was 125), Diocese Application 135 (was 132) | all pass (agent-reported; the coordinator's independent run is the next phase agent's step 0) |
| End-to-end | 60 cases | **60 / 60 direct on the development database** (the figure was 58 / 58, run by the coordinator on 2026-11-10 after the scripts were applied there; the two cases API-3.11 and API-3.12 of the addendum 2026-11-10 made it 60; re-run 2026-11-12 on the current model: 60 / 60 direct; no leftover rows) |
| Frontend | `parishService` (+ test), mock, module `parishes` (list, form, users), 78 new tests | `npm run check`: 322 tests in 29 files (coordinator-verified) |

## Commands and results

| Command | Result |
|---|---|
| scripts 033 to 035 on `optionccom_parish`, `sqlcmd -C -I -b`, twice each | exit 0 (coordinator; the agent had first built them on a local SQL Server copy because the development server was unreachable at that time) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (agent-reported) |
| `dotnet test CatholicConnect.slnx` | zero failures (agent-reported counts above) |
| `e2e-phase4.ps1` | 60 / 60 direct on the development database (2026-11-12, after the script was brought to the model of scripts 050 and 051; it was 58 / 58 before the two cases of the 2026-11-10 addendum) |
| plan check on 100,000 parishes / 100,000 users of a parish (rolled back) | every call 1 to 84 ms; the sort by diocese name reads the whole narrow index (about 80 ms) |
| `npm run check` (parish-acutis) | pass: 322 tests in 29 files (coordinator) |

## Differences from the plan

- The first end-to-end run passed 49 of 58: all nine failures were mistakes in the script (a wrong test e-mail, a PowerShell `.Count` quirk, the pastor's account still pointing at the parish during the delete-guard case), not in the code; fixed.
- The diocese is chosen on create and cannot be changed by an update; the pastor and clergy are set on create only; the staff code is not stored; the parish e-mail is required and unique; the code is unique per diocese (decisions taken by default).
- Shared parameters of the diocese and parish procedures moved from `Params.Diocese` to `Params.Common` and `DioceseRepository` was updated.
- The multipart body builder is in `parishService.ts` because the shared `toUserFormData` cannot repeat a form field.
- The legacy Sign In (Deferred) and EDV import (Deferred) actions, the Excel / PDF export and the input masks are not built; dates are not defaulted to today.

## Legacy defects fixed / not reproduced

Anonymous access; plaintext password in the edit call and the users grid; the update overwriting any account by a client user id; the state ignored on update; the registration switch ignored; the staff code saved wrongly; blank parish e-mails colliding; delete soft-deleting every user of the parish; audit ids from the browser; unrestricted logo upload to a public folder; whole list loaded and paged in the browser.

## Not done / deferred

- Browser click-through (UI cases) and the pages against the real API.
- Sign-in-as the parish administrator and the EDV access import (phase 7, Deferred).

## Open items

1. **State rule (to fix in the next backend phase):** the API requires a state for every country, but the reference data has states only for some countries, so a parish (and a diocese) in a country with no states cannot be saved. The agreed rule (decision D-A11) is "state required only when the country has states"; the backend validation for parishes and dioceses must follow it.
2. The owner's confirmation of the defaults above.
3. `dotnet format --verify-no-changes` reports line-ending and import-order findings in files that were not touched by this phase.

## Next phase

Phase 5, User Rights: backend in progress.

## Addendum 2026-11-10: frontend rework

**Frontend rework (2026-11-10).** On the owner's instruction the frontend tests and the feature mock files created in this phase were deleted, and the module was rebuilt to `frontend-standards` F-1 to F-27 (feature layout with `types`, `validators`, `utils`, `services`, `hooks`, `routes/index.tsx`, `index.ts`; limits as validator constants; shared converters and hooks; stable ids; Cancel then Save; routes `/add-x`, `/edit-x` with the id in `location.state`; `//#region` blocks; title-only page header). Test counts, mock files and route names quoted above for the frontend are superseded; `npm run check` passes (zero warnings) in the app; the browser click-through is still open. See `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md` and `.claude/architecture/ParishAcutis/frontend/SKILL.md`.
