# Phase 4 - Staff: summary

Written 2026-11-14 from the command output of the build, test and end-to-end runs recorded in `LOG.md` and `TEST.md`.

## Result

Items 3.7 (Staff list, delete), 3.8 (Add / Edit Staff) and 3.9 (Import Staff) are built and **Tested**: unit tests, a database test per script and end-to-end cases against the real API on a local copy and on the shared development database. None is **Verified** (owner acceptance in the browser), and none was run through the gateway, so the phase state is **Testing**, not Closed.

## What exists (counts)

| Layer | Content |
|---|---|
| Database | script 086 (`Diocese.Staff`, `Diocese.usp_Staff_Manage`, 9 actions), script 087 (`Diocese.usp_StaffImport_Manage`, 2 actions) |
| Backend | `StaffController` (9 endpoints) and `StaffImportController` (3 endpoints) on feature 17 |
| Frontend | `modules/staff`: `/staff`, `/add-staff`, `/edit-staff`, `/import-staff` |
| Backend tests | Diocese API 498 -> 620, Application 471 -> 627 |
| Database tests | `db-test-086-staff.sql` (69 cases), `db-test-087-staff-import.sql` (38 cases, 3 throws, 1 race), plan check of the list at 100,000 staff |
| End to end | `e2e-phase4-staff.ps1` 66 of 66 local and 68 of 68 shared; `e2e-phase4-staff-import.ps1` 30 of 30 on both |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors (run again by the coordinator after the last agent finished).
- `dotnet format whitespace --verify-no-changes`: exit 0.
- `dotnet test CatholicConnect.slnx`: every project passes (Diocese 620 + 627, Parish 598 + 327, ParishAcutis 826 + 439, Core 231, Unified 649, Gateway 85, DPCommon 2, EDCommon 2).
- `npm run check` in `Source/Frontend/diocese` (PowerShell): passes with zero warnings (66 tests).
- Scripts 086 and 087 applied twice each to the local copy and to the shared development database (exit 0).
- The shared end-to-end runs used a temporary fictional diocese that was removed in one guarded transaction; counts returned to 1 diocese and 2 users with nothing left behind.

## Differences from the plan

- Staff are listed from `Diocese.Staff`, not from role ids (decision D13).
- The import file has no password column; the administrator types one default password on the Save step (decision D14): encrypted in SQL Server, never returned, logged or stored in the file.
- Blood group is optional in the import file although the form requires it.
- The import commit sends its rows as one JSON array, not a table type.

## Legacy defects fixed (not reproduced)

State and country swapped on insert; photo erased on every edit; every save returned the whole user table; parish ids sent as Int16; inverted "same as physical address" flag; non-unique automatic codes; admin accounts listed as staff and staff with a diocese role invisible; a delete that accepted any user id of any diocese; clear-text passwords in the import grids, a staging table and a public upload folder; error rows imported when the client skipped the check; automatic mode wiping the duplicate-e-mail errors; an unknown state or country silently dropping the row; no role rows for imported staff; an import that always reported success.

## Coverage check

| Legacy item | New | Cases |
|---|---|---|
| `/staff` list, `GetStaffDetailsAsync` | `Staff/GetStaffMembers` | SF-29 to SF-34 |
| Delete (`DeleteUserProfileAsync`) | `Staff/DeleteStaff` | SF-54 to SF-66 |
| `/add-staff[/:id]`, `GetStaffDetailByIdAsync`, `SaveStaffDetailsAsync` | add and edit endpoints, options, photo | SF-3 to SF-28, SF-35 to SF-53 |
| `Common/*` lists and settings | `GetStaffOptions` (with `CodeSetting`) | SF-3, SF-24, SF-25 |
| `/import-user` and its five endpoints | `/import-staff`, `StaffImport/*` | SI-1 to SI-23 |
| Read Only and Deny | feature access filter | SF-67, SF-68, SI-22, SI-23 |

## Not done

- The gateway run.
- The owner's browser click-through (the item state Verified).
- A workbook saved by desktop Excel.
- A plan check of the import (at most 1,000 rows per call).

## Open items

- Closing the phase needs the gateway run and the click-through.
- The owner confirms that admin accounts are not listed as staff.
- `origin/rea_diocese` has a separate, parish-scoped staff that this phase does not use; script numbers 067 to 088 of the two branches collide at merge.

## Next phase

Phase 5, Ministry bodies.
