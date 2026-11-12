# Phase 0 - summary (written 2026-11-11, phase in `Testing`)

## Result

Built and tested through the API and the database; the frontend is wired to the API and passes its checks; the owner's browser click-through (`TEST.md` UI-1 to UI-7) is open, so the phase is `Testing`, not `Closed`.

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 3 | 053 (`HasParishPortalAccess`), 054 (`Parish.ModuleFeature`, `Parish.ModuleRight`, seed), 055 (3 procedures); applied twice to `optionccom_parish` |
| Tables / columns | 2 / 1 | `Parish.ModuleFeature` (106 rows, 72 active pages), `Parish.ModuleRight` (445 default rows), `dbo.UserDetails.HasParishPortalAccess` |
| Procedures | 3 | `Parish.usp_Authentication_GetUser`, `Parish.usp_ModuleRight_GetAccess`, `Parish.usp_Authentication_ChangePassword` |
| Endpoints | 4 | `Authentication/SignIn`, `SwitchRole`, `GetSession`, `ChangePassword` |
| Shared code | 1 claim, 1 property | `SessionField.ParishId`, `UserContextData.ParishId` (read in every service) |
| Backend tests | 61 new | Parish API 32, Parish Application 29; Unified `UserContextDataTests` extended |
| End-to-end cases | 37 | `e2e-phase0.ps1`, 37 / 37 direct and 37 / 37 through the gateway |
| Frontend | 1 module, 3 app files, 4 shared files | `modules/placeholder` (71 paths), `app.config.ts`, `.env.development`, `nav.ts`, `routes/index.tsx`; shared `types/session.ts`, `services/authService.ts` (+ test), `AppLayout.tsx` in the six apps |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passed (counts in `TEST.md`).
- `dotnet format --verify-no-changes --severity info`: pre-existing findings in files outside this phase (reported, not changed).
- `sqlcmd -C -I -b` on 053, 054, 055: exit 0 twice.
- `e2e-phase0.ps1`: 37 / 37 on `http://localhost:5084`; 37 / 37 on `http://localhost:5080/parish`.
- `npm run check`: parish 47 tests, diocese 90, parish-acutis 42, event-acutis 42, event 42, donor 42; all pass with zero warnings.

## Differences from the plan

- `Parish.ModuleRight` uses default rows (`ParishId NULL`) with parish rows that win, instead of the legacy copy of about 600 rows per parish (decision P4; an optimisation, no behaviour lost).
- The three un-branded apps (`event`, `event-acutis`, `donor`) received the shared change in their own `AppLayout.tsx` version, because their shared files already differ from `parish` for the brand (the deviation recorded in the Platform frontend note); the other three shared files are byte-identical in all six.
- No list procedure, so no 100,000-row plan check in this phase (`TEST.md` DB-4).

## Legacy defects and holes not reproduced

Password-less sign-in by a user id (`TransferSSOToken`) or a transfer ticket; the role chosen by the client; the anonymous password set of any user; the different answers for an unknown e-mail, a wrong password and a locked account before the password check; the role switch without a token that is lost on reload; the rights lookup that ignored the parish; the "no access" page that loops to the dashboard; the dead landing page.

## Not done / deferred

- Forgot / reset password (SMTP values), the SSO, Acutis and EDV hand-overs, the saint and gospel widgets (P9, D4).
- The owner's browser click-through.
- The prototype `modules/parishes` of the `parish` app stays until phase 2 replaces it.

## Open items

- Decisions P1 to P11 and the owner questions of `Doc/Migration/ParishPortal/README.md` section 6 are unconfirmed; P5 (no default right for roles 8, 9, 10) changes what those users see.
- Inventory F (reports, print, export) was still open when this summary was written; `MAPPING.md` section 13 keeps its report rows `Not Analyzed`.
- `dotnet format` findings in other in-flight work (`PHASES.md` open item 4).

## Next phase

Phase 1, Administration (User Rights, Data Acquisition, General Settings, My Profile): `PHASES.md` "Next steps".
