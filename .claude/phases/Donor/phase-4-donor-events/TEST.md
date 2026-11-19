# Phase 4 - Donor Events - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server, through the Donor API user-secrets `ConnectionStrings:ConnString`.
- **APIs** (started by the coordinator from the artifacts build, then stopped):
  - working-tree instances on `http://localhost:5196`, plus `5197` and `5198` for the phase 3 regression;
  - at close-out, `https://localhost:5086` behind the gateway `http://localhost:5080`.
- **Frontend:** the `donor` app on `http://localhost:5186`.
- **Mail:** off. E-mail sharing logs "would send" (count and user id only).
- **Date:** 2026-11-17.

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental --artifacts-path <scratch>` | 0 warnings, 0 errors |
| `dotnet test`: Donor API tests | 826 passed (694 before phase 4) |
| `dotnet test`: Donor Application tests | 498 passed (455 before phase 4) |
| `dotnet test`: every other project | all passed |
| `npm run check` in `donor` (from PowerShell) | tsc, eslint 0 warnings, build OK. Vite still notes that the existing spreadsheet chunk is above 700 kB |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | Scripts `024` to `027` applied twice, exit 0 | each run twice, exit 0 (`LOG.md`) | Pass |
| DB-2 | Yes | Unique indexes on the legacy tables only after a duplicate check | 0 duplicates on `EventShareTreeView` (EventId, SharedTo), `EventsSharedViaGroup` and `EventFundRaisingStatus` (`LOG.md`) | Pass |
| DB-3 | Yes | Legacy rows unchanged by the tests | the legacy checksum is compared before and after by `e2e-phase4.ps1`; cleanup leaves 0 rows | Pass |
| DB-4 | Yes | List plans on real rows (`SET STATISTICS IO`) | in the script headers and `LOG.md` | Pass |
| DB-5 | Yes | List plans on 100,000 rows (backend 0.28) | not run | **Waived by the owner (2026-11-18), as for phases 0 to 3** |

## End to end (`Source/Tests/E2E/Donor/phase-4-donor-events/e2e-phase4.ps1`, 28 cases)

The 28 cases cover the donor events, event details, images, Upcoming Events, Event Settings, the admin list columns, share links (social, e-mail, group), Resolve, Accept with the automatic join and the referral, the trees, and the refusals.

| Run | Base URL | Result |
|---|---|---|
| Direct | `http://localhost:5196` (+ `5197` and `5198` for phase 3) | **28 / 28**; regressions: phase 3 37 / 37, phase 2 77 / 77, phase 1 91 / 91 |
| **Close-out, through the gateway** | `http://localhost:5080/donor` | **28 / 28**. Phase 3 33 / 37, with 4 Not Run that need the Rejected and Not-Ready instances (they passed directly). Phase 2 77 / 77, phase 1 91 / 91, phase 0 52 / 52 |

## Browser (headless Chrome, scratch Playwright script; the click-through was delegated as in the earlier phases)

| Id | Role | Case | Status |
|---|---|---|---|
| UI-1 | Donor | `/events` shows the donor Events page (filter Planning And Active, search, empty state "No Events Found" because the dev organisation has no events), not the admin list | Pass |
| UI-2 | Donor | Invited Tree View opens | Pass |
| UI-3 | Donor | My Wishlist opens | Pass |
| UI-4 | Admin | `/events` shows the admin Event Details list | Pass |
| UI-5 | Admin | Upcoming Events, Event Settings and Giving Tree open | Pass |
| UI-6 | Anonymous | `/share/<invalid>` shows "Event Invitation" with the one generic message "This Link Is Not Valid Or Has Expired." | Pass |
| - | All | Page errors or 5xx answers | none |

**Not exercised in the browser** (the 28 e2e cases cover them through the API):
- event cards with data, event details, the Share dialog;
- Accept after sign-in;
- the Group Details "Shared Events" tab (`/groups`);
- Invite Donors;
- trees with data.

Items stay `Tested`; `Verified` is the owner's.

## Coverage check (skill section 11)

- **Routes, pages and procedures:** every route and procedure in sections 6.1 to 6.3 of the analysis has a new endpoint or a recorded Dropped / moved reason (`PHASE.md` 1.1, `MAPPING.md`: all 10 items Tested).
- **Security:**
  - The share token is 32 random bytes from `RandomNumberGenerator` (Base64Url). Only its SHA-256 is stored.
  - `Resolve` is the only anonymous action. It returns two names, and one generic answer for any invalid link.
  - Tokens and e-mail addresses are not logged.
  - Wrong role, other organisation and anonymous calls are refused (e2e and unit security tests).

## Defects found during the phase

See `LOG.md`.

## Result

Every Required case passes; DB-5 (the 100,000-row check) is waived by the owner (2026-11-18).
