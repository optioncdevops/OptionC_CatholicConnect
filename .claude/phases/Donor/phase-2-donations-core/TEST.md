# Phase 2 - Donor Donations Core - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server (`192.168.1.7\MSSQL2022`), reached with the Donor API user-secrets `ConnectionStrings:ConnString`.
- **API:**
  - During each slice: a working-tree instance on `http://localhost:5196`.
  - At close-out: an instance of the final build on `https://localhost:5086`, behind the gateway on `http://localhost:5080`. Both were started by the coordinator because the owner's processes were stopped, and both were stopped afterwards.
- **Frontend:** the `donor` app on `http://localhost:5186`.
- **Date:** 2026-11-16.

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental --artifacts-path <scratch>` | 0 warnings, 0 errors (re-run by the coordinator after each slice) |
| `dotnet test` Donor API tests | 542 passed (326 before phase 2) |
| `dotnet test` Donor Application tests | 362 passed (267 before phase 2) |
| `npm run check` in `donor` (from PowerShell) | tsc, eslint 0 warnings, 20 files / 79 tests, build OK |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | Scripts 013 to 017 applied twice, exit 0 | each run twice, exit 0 | Pass |
| DB-2 | Yes | One-time copy of the legacy events | 72 events and 43 items in `Donor.Event` / `Donor.EventItem` with the same ids, 0 missing either way; second run copies nothing; `Event.Events` / `Event.InKindRequests` unmodified (last change 2024-01-09) | Pass |
| DB-3 | Yes | Legacy donation rows untouched | in-hand 81, cash 46, cheque 15, gift 27, commitments 19, online donations 664 before and after | Pass |
| DB-4 | Yes | List plans on real data (`SET STATISTICS IO`) | numbers in the script headers and `LOG.md` | Pass |
| DB-5 | Yes | List plans checked on 100,000 rows (backend 0.28) | not run | **N/A (waived by the owner 2026-11-16, as for phases 0 and 1)** |

## End to end (`e2e-phase2.ps1`, 77 cases: Event, Category, InHand, Donation, Commitment, Pledge, cleanup)

| Run | Base URL | Result |
|---|---|---|
| Each slice (working-tree instance) | `http://localhost:5196` | A 30/30, B 56/56, C 77/77; `e2e-phase1.ps1` regression 91/91 each time |
| **Close-out, through the gateway** | `http://localhost:5080/donor` | **`e2e-phase2` 77/77**, `e2e-phase1` 91/91, `e2e-phase0` 52/52; cleanup 0 rows |

## Browser (headless Chrome, scratch Playwright script; click-through delegated by the owner as for phase 1)

Same checks as phase 1 `TEST.md`. The phase 0 / 1 screens were re-checked, 29 OK.

| Id | Role | Case | Status |
|---|---|---|---|
| UI-1 | Admin | Event Details list; Add Event | Pass |
| UI-2 | Admin | Add Event, empty Save: 5 field messages, nothing saved | Pass |
| UI-3 | Admin | Charitable Organization Donation | Pass |
| UI-4 | Admin | Donation Details | Pass |
| UI-5 | Admin | In Hand Cash/Gift/Check; empty Save: 3 field messages, nothing saved | Pass |
| UI-6 | Admin | Pledges | Pass |
| UI-7 | Donor | My Commitments; Pledge form | Pass |

Not exercised in the browser (covered through the API by the 77 e2e cases): saving events, items and images, categories, in-hand donations, cheque approve and reject, pledges and confirmations. Items stay `Tested`; `Verified` is the owner's.
