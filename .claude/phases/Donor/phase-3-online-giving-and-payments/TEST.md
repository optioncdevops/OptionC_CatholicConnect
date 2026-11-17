# Phase 3 - Donor Online Giving and Payments - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server, reached with the Donor API user-secrets `ConnectionStrings:ConnString`.
- **APIs:** all instances were started by the coordinator from the artifacts build, and stopped afterwards.
  - Working-tree instances: `http://localhost:5196` (Development, stub Funded), `5197` (`PaymentGateway__Stub__Outcome=Rejected`), `5198` (`PaymentGateway__Stub__Ready=false`).
  - Close-out: `https://localhost:5086` behind the gateway `http://localhost:5080`.
- **Frontend:** the `donor` app on `http://localhost:5186`.
- **Payment provider:** the stub `StubPaymentGateway`. MattMoney is integrated as the last step of the Donor migration (owner 2026-11-17), so no real payment was made.
- **Date:** 2026-11-17, after the merge of master (HEAD `084ea27` plus the uncommitted slice B frontend and slice C).

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental --artifacts-path <scratch>` | 0 warnings, 0 errors |
| `dotnet test`, Donor API tests | 694 passed (542 before phase 3) |
| `dotnet test`, Donor Application tests | 455 passed (362 before phase 3) |
| `dotnet test`, other projects | all passed |
| `npm run check` in `donor` (from PowerShell) | tsc, eslint 0 warnings, build OK. The notice about a chunk above 700 kB is the existing spreadsheet-library chunk |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | Scripts `019` to `023` applied twice, exit 0 | 019, 020, 023: twice, exit 0 (`LOG.md`). 021, 022: applied 12:10, then run twice more on 2026-11-17 by the coordinator, exit 0 all four times; `e2e-phase3.ps1` 37 / 37 afterwards | Pass |
| DB-2 | Yes | Legacy donations, schedules and prayers unchanged | checksum before and after compared by `e2e-phase3.ps1` on every run | Pass |
| DB-3 | Yes | List plans on real rows (`SET STATISTICS IO`) | in the script headers and `LOG.md` | Pass |
| DB-4 | Yes | List plans on 100,000 rows (backend 0.28) | not run | **N/A (waived by the owner 2026-11-17, as for phases 0 to 2)** |

## End to end (`e2e-phase3.ps1`, 37 cases: Giving, Payment callbacks, schedules, My Giving, Failed Donations, Subscription Paid, Wishlist, cleanup)

| Run | Base URL | Result |
|---|---|---|
| Direct, with the Rejected and Not-Ready instances | `http://localhost:5196` (+ `5197`, `5198`) | **37 / 37**; `e2e-phase2` 77 / 77; `e2e-phase1` 91 / 91 |
| **Close-out, through the gateway** | `http://localhost:5080/donor` | **33 / 37 Pass, 0 Fail**. 4 Not Run: these need the Rejected and Not-Ready instances and passed in the direct run. `e2e-phase2` 77 / 77, `e2e-phase1` 91 / 91, `e2e-phase0` 52 / 52 |

## Browser (headless Chrome, scratch Playwright script; click-through delegated by the owner as for phases 1 and 2)

| Id | Role | Case | Status |
|---|---|---|---|
| UI-1 | Donor | My Giving opens; Single and Recurring tabs | Pass |
| UI-2 | Donor | Failed Donations opens | Pass |
| UI-3 | Donor | My Wishlist opens | Pass |
| UI-4 | Donor | Subscribe card shows "Paid: $0.00" and Donate | Pass |
| UI-5 | Donor | Donate opens Make Donation for the organisation (organisation header, amount buttons, Pay As, Category, Prayer Intentions; no frequency, as the legacy) | Pass |
| UI-6 | Donor | Make Donation, empty Pay: "Category Is Required.", nothing saved | Pass |
| UI-7 | Donor | `/donation` without a target goes back to Subscribe | Pass |
| UI-8 | Donor | My Commitments opens | Pass |
| - | Donor | Page errors or 5xx answers during the pass | none |

Not exercised in the browser (covered through the API by the 37 e2e cases): paying, schedules (create, edit, stop), wishlist Pay and its summary dialog, the money-pledge edit. Items stay `Tested`; `Verified` is the owner's.

## Coverage check (skill section 11)

- **Routes and procedures:** every route and procedure of analysis 6.1 and 6.3 has a new endpoint or a recorded Dropped / Deferred / moved reason (`PHASE.md` 1.1, `MAPPING.md`).
- **Defects:** the 28 defects of analysis section 3 are fixed, dropped with their feature, or (the provider-side ones: 6, 26) moved to the MattMoney step.
- **Permissions:**
  - every Giving and Wishlist action is Donor only, and Admin, SuperAdmin and anonymous callers are refused (e2e);
  - callbacks without a valid signature are refused before the body is read.
- **Side effects:**
  - no membership is created by a donation (owner decision);
  - no mail;
  - provider calls only through `IPaymentGateway`.

## Defects found during the phase

- `fn_InstalmentDates` overflowed the year range in the annual branch. The e2e found it, and it was fixed before close (`LOG.md`).

## Result

Every Required case passes; DB-4 (the 100,000-row plan check) is N/A, waived by the owner on 2026-11-17.
