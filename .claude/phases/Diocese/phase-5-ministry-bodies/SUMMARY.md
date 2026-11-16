# Phase 5 - Ministry bodies: summary

Written 2026-11-14 from the command output of the build, test and end-to-end runs recorded in `LOG.md` and `TEST.md`.

## Result

Items 4.1 Council, 4.2 Commissions, 4.3 Communities, 4.4 Associations and 4.5 Association process are built end to end. The database and the API are **Tested** (unit tests, a database test, a plan check, end-to-end cases on the local copy and on the shared development database). The four pages and the Process tab are **Migrated**: type-checked, linted and built, but not exercised in a browser. Nothing was run through the gateway, so the phase state is **Testing**, not Closed.

## What exists (counts)

| Layer | Content |
|---|---|
| Database | script 088 (guarded copy of the shared `dbo.ManagementRole`), script 089 (`Diocese.Ministry`, `Diocese.MinistryMember`, `Diocese.AssociationProcess`, `Diocese.usp_Ministry_Manage` 9 actions, `Diocese.usp_AssociationProcess_Manage` 6 actions) |
| Backend | 5 controllers, 30 endpoints, features 19 (Council), 20 (Commission), 21 (Association and process), 22 (Community) |
| Frontend | one module `src/modules/ministries` serving all four bodies, 12 routes |
| Backend tests | Diocese API 498 -> 819, Application 471 -> 717 |
| Database tests | `db-test-089-ministry.sql` 272 cases + 5 throw cases; plan check at 100,000 bodies and 300,000 members (list page 51 to 183 ms, everything else 20 ms or less) |
| End to end | `e2e-phase5-ministry.ps1` 132 of 132 on the local copy, 137 of 137 on the shared database |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors (run again by the coordinator).
- `dotnet test CatholicConnect.slnx`: every project passes.
- `npm run check` in `Source/Frontend/diocese` (PowerShell): passes, 66 tests, zero warnings (run again by the coordinator).
- Scripts 088 and 089 applied twice each to the local copy and to the shared development database; the shared end-to-end run used a temporary fictional diocese, removed in one guarded transaction; counts returned to 1 diocese and 2 users with nothing left behind.

## Differences from the plan

- Ten legacy tables became one Ministry pair with a kind column (decision D15), mirroring the Parish-portal design of `origin/rea_diocese`.
- One frontend module instead of four (the four bodies share one members grid and dialog; F-19 forbids sharing code between modules).
- A save carries the whole member list in one body; separate member endpoints are not exposed (the procedure has them for phase 6).
- The association settings are two checkboxes; the Process tab sends each change at once.

## Legacy defects fixed (not reproduced)

Council names unique across all dioceses; members re-inserted from comma lists in a loop with no transaction; reads, updates and deletes with no diocese check; the creator overwritten on edit; Int16 ids; the "referred" guard only in the browser; settings stored but ignored; process descriptions joined with commas and rendered as unsanitised HTML; a crashing process page; a `new date()` error in the member modals; name length 50 validated against an input of 100.

## Coverage check

Legacy pages and endpoints of items 4.1 to 4.5 map to the five controllers and the twelve routes; the case-by-case table is in `TEST.md` (cases MN-*; MN-UI is for the owner).

## Not done

- The gateway run and the owner's browser click-through (item state Verified).
- The delete guard for a body that has activities or minutes (needs the phase 6 tables).
- Religious people as members (`dbo.ReligiousPerson` exists only on `origin/rea_diocese`; at the merge a `ReligiousPersonId` column is added to `Diocese.MinistryMember`).
- The Activities and Minutes Of Meeting tabs and the Groups page (phase 6).

## Open items

- Closing the phase needs the gateway run and the click-through.
- Script numbers of the two branches collide at merge.

## Next phase

Phase 6, Ministry activity.
