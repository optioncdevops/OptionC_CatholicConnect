# Phase 1 - summary (status at 2026-11-09)

**State: Testing.** Database, API and the frontend are built; everything that can be run without a browser was run. Not Closed: nobody has clicked through the pages in a browser, and the frontend has only been exercised in mock mode.

## Result

An Acutis administrator can, through the API, list Acutis users (paged, sorted, searched, no password in any row), read one, add, edit and delete users (soft delete) with the optional photo, read the Acutis roles and the country / state lists. The server enforces the User Details right on every user action (no right 403, Read Only cannot change) and protects the last active Acutis Admin and the signed-in user. The `parish-acutis` app has the User Details list and form, a profile page and a change-password form.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 4 | `022_ParishAcutis_UserProfile.sql`, `023_ParishAcutis_User.sql`, `024_ParishAcutis_Lookup.sql`, `025` (narrow status index found by the plan check) |
| Tables | 1 new | `ParishAcutis.UserProfile` (+ filtered indexes on `dbo.UserAccount`) |
| Procedures | 2 | `usp_User_Manage` (ActionId 1 to 7), `usp_Lookup_Manage` |
| Endpoints | 9 new | `User/GetUsers, GetUser, GetRoles, GetPhoto, SaveUser, UpdateUser, DeleteUser`; `Lookup/GetCountries, GetStates` |
| Shared code added | 2 members | `BaseController.ApiFileResultArgs`, `FileDownloadResult` (so an action can answer a stored file); both tested |
| Backend tests | ParishAcutis API 176, Application 84, Core 230 (4 new) | full solution passes |
| Frontend | services `userService`, `lookupService`, `profileService`; mocks `users`, `lookups`; modules `users` and `profile`; 71 new tests | `npm run check`: 112 tests in 18 files (was 41) |

## Commands and results (2026-11-09)

| Command | Result |
|---|---|
| scripts 022 to 025, `sqlcmd -C -I -b`, twice each | exit 0 (reported by the implementing agent; the objects exist and the API tests and the end-to-end run depend on them) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (run by the coordinator after the agent finished) |
| `dotnet test CatholicConnect.slnx --no-build` | all pass: ParishAcutis API 176, ParishAcutis Application 84, Core 230, Unified 600, Gateway 85, Diocese API 125, Diocese Application 132, others unchanged (run by the coordinator) |
| `e2e-phase1.ps1` | 73 / 73 PASS direct and 73 / 73 through the gateway (reported by the implementing agent; not re-run by the coordinator because port 5081 was in use by the next phase) |
| 100,000-row plan check of `usp_User_Manage` | after script 025 every list shape is under 100 ms except a sort by role (about 280 ms); recorded in `TEST.md` |
| `npm run check` (parish-acutis) | pass: 112 tests in 18 files, build ok (run by the coordinator) |

## Differences from the plan

- ActionId 7 (photo file name) was added to `usp_User_Manage`; script 025 was not planned.
- The last-active-Acutis-Admin guard also covers an update that would deactivate or re-role that account, not only delete (decision taken by the implementing agent; to be confirmed).
- Guard refusals answer 409; `GetPhoto` needs the User Details right, so a user without it cannot read even their own photo.
- A multipart form with an empty field lost the validator message; fixed by `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes` in the ParishAcutis `ServiceExtension`.
- The profile page is read-only and has no photo or contact panel (the session carries neither); it is reached from a "My Profile" button on the dashboard because the account menu is in shared code.
- Legacy form differences (all in `TEST.md` 7.3): letters-only name filters and phone masks dropped; state required only when the country has states; Excel / PDF export replaced by the shared CSV export of the current page.

## Legacy defects fixed / not reproduced

Plaintext passwords in the list and by id; anonymous user administration; create ignoring the Status; edit overwriting unrelated columns and the creator; no e-mail uniqueness on update; form and column length mismatches; delete always reporting success; no self-delete / last-admin guard; unrestricted photo upload to a public folder; list loaded whole with the password; user ids from the browser.

## Not done / deferred

- Browser click-through (frontend cases `Not Run`).
- The frontend against the real API (only mock mode was run).
- Rule "new password must differ from the current one" (the legacy refused it): shown as a client warning only; **the API did not enforce it in phase 1**. Enforced since phase 5 (2026-11-10): `ChangePasswordAsync` answers 422 "The New Password Must Be Different From The Current Password." after the current password is verified (3 service tests; `e2e-phase5.ps1` API-7.1 to 7.3); the client warning stays as a preview.
- The shared exception middleware turns an oversized request body into a 500 instead of 413 (reported by the agent, not run, not fixed: shared code).

## Open items

1. Confirm the guard decisions above.
2. The password-must-differ rule on the server.
3. `dotnet format --verify-no-changes` reports import-order and line-ending findings in `GlobalUsings.cs` and shared test files that were there before this phase.

## Next phase

Phase 2, Data Acquisition: backend in progress.

## Addendum 2026-11-10: frontend rework

**Frontend rework (2026-11-10).** On the owner's instruction the frontend tests and the feature mock files created in this phase were deleted, and the module was rebuilt to `frontend-standards` F-1 to F-27 (feature layout with `types`, `validators`, `utils`, `services`, `hooks`, `routes/index.tsx`, `index.ts`; limits as validator constants; shared converters and hooks; stable ids; Cancel then Save; routes `/add-x`, `/edit-x` with the id in `location.state`; `//#region` blocks; title-only page header). Test counts, mock files and route names quoted above for the frontend are superseded; `npm run check` passes (zero warnings) in the app; the browser click-through is still open. See `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md` and `.claude/architecture/ParishAcutis/frontend/SKILL.md`.
