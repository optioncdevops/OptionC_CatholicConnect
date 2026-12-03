# Phase 1 - Donor Directory - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server (`192.168.1.7\MSSQL2022`), reached with the Donor API user-secrets `ConnectionStrings:ConnString`.
- **API:** Donor API, direct (port 5086 for slice A; a working-tree instance on 5196 for slice B, because the owner's 5086 was an older build) and through the gateway (`http://localhost:5080/donor`, the owner's API restarted at 15:54 with slice B).
- **Frontend:** the `donor` app on `http://localhost:5186`.
- **Date:** 2026-11-16.

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (`--artifacts-path` while the owner's processes lock `bin\Debug`) | 0 warnings, 0 errors (re-run by the coordinator after each part) |
| `dotnet test` Donor API tests | 326 passed (74 before phase 1) |
| `dotnet test` Donor Application tests | 267 passed (55 before phase 1) |
| `npm run check` in `donor` (from PowerShell; under Git Bash vitest fails at `describe` on this machine, environmental) | tsc, eslint 0 warnings, 19 files / 72 tests, build OK |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | Scripts 007 to 010 applied twice, exit 0 | each run twice, exit 0 | Pass |
| DB-2 | Yes | Scripts 011 and 012 applied twice, exit 0 | each run twice, exit 0 (012 twice more after the e2e fixes) | Pass |
| DB-3 | Yes | List plans on real data (`SET STATISTICS IO`) | index seeks; numbers in the script headers and `LOG.md` | Pass |
| DB-4 | Yes | List plans checked on 100,000 rows (backend 0.28) | not run | **N/A (waived by the owner 2026-11-16: "dont run not needed")** |

## End to end (`e2e-phase1.ps1`, 91 cases: Lookup, Organization, Donor, Profile, Group, Membership, Subscription, DonorImport, cleanup)

| Run | Base URL | Result |
|---|---|---|
| Slice A | `http://localhost:5086` and `http://localhost:5080/donor` | 54 / 54 each |
| Slice A + B (working-tree instance) | `http://localhost:5196` | 91 / 91 |
| **Phase 1 complete, through the gateway** | `http://localhost:5080/donor` | **91 / 91**, cleanup 0 rows, 0 files |
| Phase 0 regression (script 012 re-created `usp_Registration_Manage`) | `http://localhost:5080/donor` (`e2e-phase0.ps1`) | 52 / 52 |

## Browser (`donor` app, headless Chrome driven by a scratch Playwright script; owner delegated the click-through 2026-11-16: "do what ever needed")

Signed in with the development accounts (`Source/Tests/E2E/Donor/dev-accounts.ps1`). Each screen checked for: no failed API call (photo / logo 404 excepted), no console error, no error alert, not the Coming Soon / Not Found page; empty Save of the add forms must show the validator texts and save nothing.

| Id | Role | Case | Status |
|---|---|---|---|
| UI-1 | public | `/sign-up`, `/forgot-password`, `/reset-password` load | Pass |
| UI-2 | SuperAdmin | Sign in; Dashboard; Organizations list; row opens Edit Organization; Add Organization; Organization Access Rights; Change Password | Pass |
| UI-3 | SuperAdmin | Add Organization, empty Save: 9 field messages, nothing saved | Pass |
| UI-4 | Admin | Sign in; Dashboard; Donor Details (row opens the details dialog; Group Donors tab); Add Donor; Import Donors; Donor Rights; My Profile | Pass |
| UI-5 | Admin | Add Donor, empty Save: 6 field messages, nothing saved | Pass |
| UI-6 | Donor | Sign in; Dashboard; My Profile; Group Details; Add Group; Organization Details; Subscribe | Pass |
| UI-7 | Donor | Add Group, empty Save: 2 field messages, nothing saved | Pass |
| UI-8 | all | Menu Home (`/dashboard`) shows the dashboard | **Fail, fixed, Pass**: it showed Coming Soon (the dashboard was only at `/`); `modules/dashboard/routes.tsx` now also serves `/dashboard` |

Not exercised in the browser (covered through the API by the e2e cases above): saving forms, uploads, import commit and revert, group invitations and responses, subscribe / unsubscribe. Items stay `Tested`; `Verified` is the owner's.

## Owner review 2026-12-01: Donor Rights removed (script `073`)

| Case | What | Expected | Actual | Status |
|---|---|---|---|---|
| R-RIGHTS-E2E | `e2e-phase1.ps1` D1-D18 rewritten (the former D1-D18 and D1-D19 tested the page): `Donor/GetRights` and `Donor/SaveRights` answer 404 and change no access flag | 404; 404; flag 1 | not run in this change | Not Run |
| R-RIGHTS-DB | Admin menu 223 `/donor-rights` hidden (last case of `db-test-072-category-status.sql`) | Pass | Pass (2026-12-01) | Pass |
| R-RIGHTS-UI | The Admin menu has no Donor Rights entry; `/donor-rights` shows Not Found | as described | route removed, `npx tsc -b` and ESLint pass; not clicked in the browser | Not Run |
