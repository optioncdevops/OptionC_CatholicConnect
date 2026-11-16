# Phase 5 - test plan and results (items 4.1 to 4.5: Council, Commissions, Communities, Associations and the association process; database and API tested through the API; the pages are built and checked by `npm run check`, not clicked through)

## Scope and environment

Database and API of the four ministry bodies and of the association process. Environments, all 2026-11-14: a SQL Server Express copy (`optionccom_parish_local`, Windows authentication, all scripts through 089) and the shared development database `optionccom_parish` (scripts through 089; for the end-to-end run a temporary fictional diocese `E2E-Ministry-Temp` created with `Source/Database/1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql` and removed in one guarded transaction). The Diocese API ran directly on port 5083 with its files in a scratch folder. **Not run through the gateway, not clicked through** (no page exists yet). No credential is in any file; the temporary administrator's password existed only in the environment of one process.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` | every project passes; Diocese API 819 (498 before: +321 for the four controllers, the process controller, the validators and the access filter of the five controllers), Diocese Application 717 (471 before: +246 for `MinistryService` for every kind, `MinistryStatusMap`, `MinistryKindNames` and `AssociationProcessService`); the other projects are unchanged (Parish 598 + 327, ParishAcutis 826 + 439, Core 231, Unified 649, Gateway 85, DPCommon 2, EDCommon 2) |
| `sqlcmd ... -i 088_dbo_ManagementRole.sql` and `089_Diocese_Ministry.sql`, twice each | exit 0 each time, on the local copy and on the shared development database |

## Database tests

`db-test-089-ministry.sql` (ONE rolled-back transaction with fictional data: a temporary diocese, a second diocese, a pastor, a bishop, the administrator, a staff member with a staff row, an inactive pastor, a foreign pastor, a staff-role account without a staff row; nothing is left behind): **272 of 272 cases and 5 of 5 THROW cases** on the local copy and on the shared development database. It runs the same battery for each of the four kinds: insert, duplicate name, the same name in another kind and another diocese, diocese gone, update (values, `UpdatedBy`, `CreatedBy` kept, the name of another body, its own name, unknown id, another diocese, another kind), member add (a pastor, a staff member, the administrator, the bishop with an exit; a person of another diocese, an inactive account, a staff-role account without a staff row, an unknown role, joined before the establishment date, exit before joining, the Exit status without a date and the reverse, the same person and role, the same person in another role), member update (itself is not a duplicate, onto another member, unknown, another diocese), member remove (again, another diocese, a removed role can be given again), the inactive body (-7 for add, update and remove), the JSON save (members saved, a repeated person -> -8 at row 2, a foreign person -> -2 at row 2, a kept row keeps its id, an omitted row is removed, a new row is added, `NULL` keeps the members, an empty list removes them all, an `Id` of a removed member -> -10, joined before establishment -> -4), delete (soft, members go with it, another diocese, again) and a deleted name used again; then the association settings (a pastor refused, staff allowed, the reverse, the administrator always allowed, a council ignores the flags) and the process procedure (insert, duplicate title, another kind, another diocese, update, title clash, activate, one active at a time, delete the active one -> -4, delete an inactive one, deactivate, list, the association's deletion removes its processes). The THROW cases: unknown ActionId (50001) for both procedures, unknown kind (50002), members that are not a JSON array and invalid JSON (50003). The shapes of actions 4, 5 and 6 are printed and were inspected; the API cases below prove them again.

`db-plan-089-ministry.sql` (100,000 bodies of one diocese, 300,000 members, 50 people, rolled back): list first page with the first compile 183 ms, page 5,000 51 ms, name descending 87 ms, establishment date descending 86 ms, status 115 ms, prefix search (100 matches) 0 ms, search with no match 10 ms, get with its members 0 ms, options search 0 ms, member add 16 ms, member update / remove / delete 0 ms, insert with 200 members as JSON 20 ms. No index was added.

## End to end through the API

`e2e-phase5-ministry.ps1`: **132 of 132** on the local copy (the cases that need a second diocese are skipped there) and **137 of 137** on the shared development database. Per kind (ids CN council, CM commission, AS association, CY community; 30 cases each):

| Id | Required | Case | Status |
|---|---|---|---|
| xx-01 | Yes | list: anonymous call is refused (401) | Pass |
| xx-02, xx-03 | Yes | options: 8 roles and the active people by prefix (the pastor as Clergy, the staff member as Staff; not the inactive pastor, the staff-role account without a staff row, another diocese); more rows than the limit -> 400 | Pass |
| xx-04, xx-05 | Yes | add with two members -> 201 Saved Successfully.; the row: kind, active, created by the signed-in user, two members | Pass |
| xx-06, xx-07, xx-08 | Yes | the same name -> 409 "{Kind} Name Already Exists."; the same name in another kind -> 201; an id read through another kind's controller -> 404 | Pass |
| xx-09 | Yes | validation 400: empty name, future date, Exit without a date, repeated person and role, joined before establishment; nothing saved | Pass |
| xx-10, xx-11, xx-12 | Yes | 422 naming the member: a person of another diocese (member 2; nothing saved), an inactive account, a staff-role account without a staff row, an unknown role ("Member 1 Has An Invalid Role.") | Pass |
| xx-13, xx-14 | Yes | get: the body and its members with person and role names, Director first; unknown id -> 404 No Record Found. | Pass |
| xx-15 to xx-20 | Yes | update: rename, keep one member (its id survives, role President), drop one (row IsDeleted 1), add one that has exited (date saved), `UpdatedBy` stamped; no member list leaves the members alone; a foreign person -> 422 and members unchanged; the name of another body -> 409; unknown id -> 404 | Pass |
| xx-21 to xx-24 | Yes | list: prefix search with the member count; paging and descending name; sort by establishment date and status, an unknown sort column falls back; a body with no members has no directors | Pass |
| xx-25, xx-26, xx-27 | Yes | delete -> 200 Deleted Successfully., soft delete of the body and its members; get and delete again -> 404; a deleted name is used again | Pass |
| xx-28 | Yes | a body of another diocese cannot be read, changed, deleted or listed (shared database only) | Pass |
| xx-29, xx-30 | Yes | Read Only: reads 200, post / put / delete 403, row untouched; Deny: list, get and options 403 | Pass |
| AS-31 to AS-34 | Yes | association settings saved (clergy refused, staff allowed); a pastor refused 422, a staff member accepted; a council stores both flags as allowed | Pass |
| AP-01 to AP-12 | Yes | process: anonymous 401; add (created inactive, the description kept as typed with commas and markup); duplicate title 409; empty fields 400 and a council as the association 404; update, title clash 409, unknown id 404; activate (only one active), list with the active one first; delete the active one 422, an inactive one 200, again 404; deactivate; another diocese's association (shared database only: AP-10); Read Only; Deny | Pass |

Cases that need a second diocese (the xx-28 of each kind and AP-10, five in all) ran only on the shared development database, where the real diocese served as the other one. The script removes everything it made; afterwards the shared database was back to 1 diocese, 2 users, 0 ministries, 0 members, 0 processes, and the temporary diocese was gone.

| Id | Required | Case | Status |
|---|---|---|---|
| MN-GW | Yes | the same script through the gateway | Not Run (gateway not started) |
| MN-UI | Yes | the four pages, the members dialog and the process tab in a browser (list, add, edit, delete, Read Only, an inactive body, a member exit, the process activate / delete) | Not Run (pages built 2026-11-14; no browser here: for the owner) |
| MN-FILES | No | a plan check of the API with realistic volume through HTTP | Not Run (the database plan check is recorded above) |

## Frontend checks (2026-11-14)

| Check | Result |
|---|---|
| `npm run check` in `Source/Frontend/diocese` (PowerShell): `tsc -b`, `eslint --max-warnings 0`, `vitest run`, `vite build` | exit 0; 18 test files, 66 tests, zero warnings; the module builds as `MinistryListPage`, `MinistryFormPage` and `useMinistries` chunks |
| The 24 action names of the four kinds in `MINISTRY_KINDS` against `ApiActionName.Diocese` | all 24 present (Get / Get one / Options / Save / Update / Delete for Council, Commission, Association, Community) |
| The six process calls of `associationProcessService` against `AssociationProcessController` | all six present |
| The four list routes against `Diocese.ModuleFeature` 19 to 22 (script 008) | `/councils`, `/commissions`, `/associations`, `/communities` match |
| The list sort ids (`name`, `establishedOn`, `status`) against the API whitelist | match; the Director and Members columns are not sortable |
| Review greps on `src/modules/ministries`: limits as literals in JSX, inline conversions (`toLocale`, `Number(`, `toLowerCase`), raw markup or `className`, imports of other modules, lint or TypeScript suppression | nothing found (a first draft had two `toLowerCase()` calls and one lint suppression; both were removed) |

The pages were not exercised against the live API and not clicked through (no browser here): case MN-UI.
## Coverage check (legacy against cases)

| Legacy item | New | Cases |
|---|---|---|
| `DioceseCouncilManagement/GetDioceseCouncilDetails`, `DeleteDioceseCouncilDetails` | `Council/GetCouncils`, `DeleteCouncil` | CN-21 to CN-26 |
| `DioceseCouncilManagement/GetDioceseCouncilDetailsById`, `SaveDioceseCouncilDetails`, `GetMemberAndRoles` | `GetCouncil`, `SaveCouncil`, `UpdateCouncil`, `GetCouncilOptions` | CN-02 to CN-20 |
| `DioceseMinistries/GetCommissionList`, `DeleteCommissionAsync`, `GetCommissionersAndCommissionAsync`, `SaveCommission`, `GetMemberAndRoles` | `Commission/*` | CM-02 to CM-27 |
| `DioceseMinistries/GetCommunityList`, `DeleteCommunityAsync`, `GetMemberAndCommunityAsync`, `SaveCommunity` | `Community/*` | CY-02 to CY-27 |
| `DioceseGroupsandAssociation/GetAssociateGroupList`, `DeleteGroupAsync`, `GetMemberAndGroupAsync`, `SaveGroup`, `GetMemberAndRoles` (settings) | `Association/*`, the two flags of the body | AS-02 to AS-34 |
| `GroupsAndAssociation/GetAssociationprocessTracking`, `SaveGroupProcess` | `AssociationProcess/*` (6 actions) | AP-01 to AP-12 |
| Read Only and Deny (legacy: only the buttons were disabled, no server check) | the feature access filter on every action | xx-29, xx-30, AP-11, AP-12, the access tests |
| Activities and Minutes of Meeting tabs of each body | phase 6 | - |
| The Groups ("my ministries") page and its two calls | phase 6 | - |

## Defects found

None in the procedures or the API. Defects of the tests and scripts themselves, all fixed and recorded in `LOG.md`: an unbracketed OR / AND in the duplicate-name check of the first draft of the procedure (caught before the first apply); a one-column result inserted into a two-column test table; one body name reused across kinds; a subquery inside PRINT; a name clash between two e2e fixtures; CA1062, IDE0048 and IDE0072 in the C# tests and services.

## Result

Items 4.1 to 4.5: database and API **Tested** (unit tests, database test and end to end against the shared development database); the four pages and the process tab are built (Migrated) and pass the frontend check, none is Verified, the gateway was not run, and the phase is Testing.
