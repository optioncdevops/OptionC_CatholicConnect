# ParishAcutis migration - phases

Source: legacy Acutis portal (`D:\Project\OptionC_CHMS`: `Frontend/optionc-acutis` + `Backend/OptionC_CHMS/CHMS.API/Areas/Acutis`, plus the liturgy and common controllers).
Target: service `ParishAcutis` (`Source/Backend/src/Services/ParishAcutis`, port 5081, gateway `/parish-acutis`), app `parish-acutis` (`Source/Frontend/parish-acutis`, port 5181), schema `ParishAcutis` and shared `dbo` objects in `Source/Database/2.Script`, database `optionccom_parish`.
Rules: `.claude/skills/legacy-migration/SKILL.md` (read first). Analysis, decisions and the item checklist: `Doc/Migration/ParishAcutis/` (`README.md` decisions D-A1 to D-C5, `MAPPING.md`, `Inventory/A,B,C`).

## Status board

Updated: 2026-11-10, when the owner stopped the work (see "Where work stopped" below). The state words are the ones of the skill (section 3.1). "Closed" means every gate of skill section 6 holds.

| Phase | Name | Items (MAPPING) | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|
| 0 | Foundation: roles, menu rights, sign-in, session, access filter, app wiring | 0.1 to 0.10 | **Testing** (API and database proven end to end; unit tests and the browser click-through still open, see its `SUMMARY.md`) | 2026-11-09 | - | [phase-0-foundation](phase-0-foundation) |
| 1 | User administration and profile | 1.1 to 1.7 | **Testing** (database, API, unit tests and the end-to-end script done and passing, 73 / 73; frontend built and `npm run check` passes with 112 tests, pages checked in mock mode only; the owner's browser click-through and a run against the live API are open, see its `TEST.md` section 7) | 2026-11-09 | - | [phase-1-users](phase-1-users) |
| 2 | Data Acquisition (roles, countries, states) | 2.1 to 2.3 | **Testing (built and tested except the owner's browser click-through)**: scripts 026 and 027 applied twice, 6 endpoints, 43 service + 85 API unit tests, end-to-end script 75 / 75 direct and 75 / 75 through the gateway, 100,000-row plan check done; the `parish-acutis` page `/data-acquisition` is built and `npm run check` passes (174 tests, 38 new, mock mode); the owner's browser click-through against the live API is open, see its `TEST.md` | 2026-11-09 | - | [phase-2-data-acquisition](phase-2-data-acquisition) |
| 3 | Diocese management | 3.1 to 3.7 | **Testing (built and tested except the owner's browser click-through)**: scripts 028 to 032 applied twice, 8 endpoints, 55 service + 142 API unit tests, end-to-end script 54 / 54 direct and 54 / 54 through the gateway, 100,000-row plan check done; the `parish-acutis` pages `/diocese-details` (list, form, users) are built and `npm run check` passes (243 tests, 69 new, mock mode); the owner's browser click-through against the live API is open, see its `TEST.md` | 2026-11-09 | - | [phase-3-diocese](phase-3-diocese) |
| 4 | Parish management | 4.1 to 4.6 | **Testing (built and tested except the owner's browser click-through)**: scripts 033 to 035 applied twice on a local SQL Server copy first and then on `optionccom_parish` (2026-11-10), where `e2e-phase4.ps1` passed 58 of 58 direct and through the gateway, 8 endpoints, 60 service + 161 API unit tests, end-to-end script 58 / 58 direct and 58 / 58 through the gateway, 100,000-row plan check done; also fixes the Diocese service regression of phase 3 (duplicate diocese name now 409, script 035, 3 + 1 tests); frontend `modules/parishes` (list with a diocese filter, form, users) and `parishService` built, `npm run check` 322 tests (78 new) with zero warnings in mock mode; the owner's browser click-through (UI-6) and the pages against the live API (FE-5) are `Not Run`, see its `TEST.md` | 2026-11-10 | - | [phase-4-parish](phase-4-parish) |
| 5 | User Rights (Acutis and Diocese portals) | 5.1, 5.2 | **Testing (backend and frontend built)**: script 036 applied twice to `optionccom_parish` (2026-11-10), 4 endpoints (`UserRight/GetRightRoles`, `GetRightDioceses`, `GetRights`, `SaveRights`), 28 service + 68 API unit tests (+2 + 2 for the optional-state rule of phase 4) (3 of the service tests for the password-must-differ rule of `Authentication/ChangePassword`, which is now enforced), end-to-end script 49 / 49 direct and 49 / 49 through the gateway, 100,000-row plan check done; 5.2 (Parish portal rights) stays Blocked: the Parish service has no rights table; the `parish-acutis` page `/user-rights` is built (`modules/user-rights`, `npm run check` passes; not run against the live API, not clicked through) and the owner's browser click-through is open, see its `TEST.md` | 2026-11-10 | - | [phase-5-user-rights](phase-5-user-rights) |
| 6 | Liturgy Calendar | 6.1 to 6.5 | **Testing (backend built and tested; frontend not started)**: scripts 040 and 041 applied, 6 endpoints, 108 new unit tests (ParishAcutis API 715, Application 299), end-to-end script 54 / 54 direct and through the gateway (agent-reported), 100,000-row plan check done; the `liturgy-calendar` frontend module is the next work | 2026-11-10 | - | [phase-6-liturgy-calendar](phase-6-liturgy-calendar) |
| 7 | Liturgy import, password reset, deferred integrations | 6.6, 6.7, 3.5, 4.5, 4.6, 7.4 | Not Started | - | - | [phase-7-import-and-integrations](phase-7-import-and-integrations) |

## Where work stopped (2026-11-10) and how to resume

The owner stopped the work here and will continue from this point. **Nothing is committed to git** (everything is in the working tree). All helper agents are stopped; no API, gateway or dev server of this work is running (the three `dotnet` processes on the machine belong to the VS Code C# extension).

| Area | State when stopped |
|---|---|
| Phases 0 to 5 | Backend, database and frontend built; phases 0 to 5 have a `SUMMARY.md`; each is `Testing`: only the owner's browser click-through, a run of the pages against the live API and the owner's confirmation of the defaults are open |
| Phase 6 | **Backend and database done and tested** (scripts 040, 041; 6 endpoints; 108 tests; e2e 54 / 54 agent-reported); `LOG.md`, `PHASE.md`, `SUMMARY.md`, the status row, the notes and the script README were completed by the coordinator at the stop. **Frontend not started.** |
| Phase 7 | Not started (backend and frontend) |
| Frontend standards | `.claude/skills/frontend-standards/SKILL.md` was rewritten on 2026-11-10 (F-1 to F-15 kept, F-16 to F-27 added from the SaaS standard). Shared code was extended in all six apps (id forwarding, converters, hooks, `FormRequiredNote`, `formErrors`, `multipart`, `public/web.config`, `MonthCalendar`, a `DataTable` row-click fix). The five finished `parish-acutis` modules and the new `user-rights` module follow it; feature tests and feature mock files were removed on the owner's instruction (no test files and no mock data in feature modules) |
| Database | Scripts 019 to 041 are applied to `optionccom_parish`; next free number **042**; the development Acutis administrator `acutis.admin@dev.catholicconnect.local` exists (account 9; its password is not in any file: set your own with `New-PasswordHash.ps1` and an `UPDATE`) |

### Next steps, in order

1. **Verify before trusting.** The helper agents' end-to-end counts were only partly re-run by the coordinator. From `Source/Backend`: `dotnet build CatholicConnect.slnx --no-incremental` (expect 0 / 0) and `dotnet test CatholicConnect.slnx --no-build` (expect every project to pass; ParishAcutis API 715, Application 299, Diocese 126 / 135, Core 230, Unified 600, Gateway 85). Re-run the `e2e-phase{1..6}.ps1` scripts you care about with the environment variables described in each script header (they create and remove their own temporary accounts). Run the API with `--launch-profile https` behind the gateway.
2. **Phase 6 frontend:** build `src/modules/liturgy-calendar` in `Source/Frontend/parish-acutis` to the frontend standards (feature layout, validators with limits, shared converters, stable ids, Cancel then Save, routes `/liturgy-calendar`, `/add-liturgy-calendar`, `/edit-liturgy-calendar` with the id in `location.state`, `//#region` blocks) using `FRONTEND-REWORK-BRIEF.md` and `phase-6-liturgy-calendar/API-CONTRACT.md`: the month calendar uses the shared `MonthCalendar` (loads by the visible range through `GetCalendar`, click opens a popup that loads `GetReading` and has an Edit button), the grid is the server-bound `DataTable` (`GetReadings`), the form allows any date and a free-text title; remove `liturgy-calendar` from `PENDING_PATHS`; run `npm run check`; update the notes, `MAPPING.md` section 6, `TEST.md` and `PHASES.md`; then write nothing in `SUMMARY.md` before the phase is checked (update the existing stub).
3. **Phase 7** (needs owner input where noted): backend `LiturgyReading` import (validate then commit on the shared BSoft.XlsxForge helper, template generated in memory, decision D-C4 and D-C5), forgot / reset password (needs SMTP values: mail is off), and the deferred integrations only if the owner asks (saint of the day, sign-in-as, EDV import, SSO); then the frontend import stepper and the forgot / reset pages. See `phase-7-import-and-integrations/PHASE.md`.
4. **Close-out:** the owner's browser click-through for every phase (the `UI-*` cases in each `TEST.md`), confirmation or change of the defaults in `Doc/Migration/ParishAcutis/README.md` section 3, then move each phase to `Closed` only when the gates of the skill (section 6) hold.

How a phase is built (database, backend, tests, e2e, documents): `IMPLEMENTATION-BRIEF.md`. How a frontend module is built: `FRONTEND-REWORK-BRIEF.md` and the frontend standards skill. The rules and gates of the whole migration: `.claude/skills/legacy-migration/SKILL.md` (section 13 explains how to resume).

Order rationale: phase 0 gives every later controller its token and its right check; phase 1 proves the access filter end to end with the first guarded controller and creates the accounts the administrators need; phase 2 is small and independent; phases 3 and 4 need the countries and states of phase 1 and the roles of phase 2; phase 5 needs the dioceses of phase 3 (and the parishes of phase 4 once the Parish rights table exists); phase 6 is independent and can move earlier if the owner wants; phase 7 collects what needs an owner decision, an external system or SMTP values.

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Every new object goes into `optionccom_parish` through a numbered script in `Source/Database/2.Script` (next free number: **042**), applied twice and checked with `sqlcmd -C -I -b`.
- No secret in any file (the connection string is in the API user-secrets); no legacy data is copied (D3).
- Backend: `dotnet build CatholicConnect.slnx --no-incremental` 0 errors / 0 warnings, `dotnet test` all pass. Frontend: `npm run check` in `parish-acutis`; shared files untouched (they are byte-identical in the six apps, rule F-15).
- Architecture notes in both places and `Doc/` in the same change (CLAUDE.md "Working agreements").

## Open items (owner decisions and known gaps)

1. The decisions of `Doc/Migration/ParishAcutis/README.md` section 3 are defaults, not confirmed by the owner.
2. Sign-in has no lockout or rate limit (the legacy had none); decide the policy before go-live.
3. The Parish portal's rights table does not exist (blocks half of phase 5).
4. SMTP values (mail is off) block the password reset mail (phase 7).
5. The audit log database is unreachable with the committed default; set `ConnectionStrings:AuditLogDB` in user-secrets to create the audit tables.
6. A browser click-through of every page is for the owner (the cases are in each `TEST.md` as `Not Run`).
