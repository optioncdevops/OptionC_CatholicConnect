# Phase 5 - Ministry bodies: Council, Commissions, Communities, Associations

State: In Progress (database and API built and Tested 2026-11-14; the four pages and the process tab built 2026-11-14 in one module, `npm run check` passes; not run through the gateway, not clicked through) | Depends on: phases 3 and 4 (the members are diocese accounts: pastors, staff, the administrator) | Legacy pages: Council, Commissions, Communities, Associations with their members, Association process tracking | New objects (built): 2 scripts (088, 089), 3 tables, 2 procedures, 30 endpoints in 5 controllers; built: 12 routes in one frontend module (`ministries`)

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 4.1 | Council `/council`, `/add-council-members[/:id]` + members -> `DioceseCouncilManagement/*` (6 actions), `DioceseGroupsandAssociation/GetMemberAndRoles` | `[Diocese].[GetDioceseCouncilDetails]`, `[Parish].[ManageCouncilDetails]`, `Parish.CouncilDetails`, `Parish.CouncilMemberDetails` | `Council/GetCouncils`, `GetCouncil`, `GetCouncilOptions`, `SaveCouncil`, `UpdateCouncil`, `DeleteCouncil`; `Diocese.Ministry` (Kind 2) | 19 | API Tested; page Migrated (not browser-verified) |
| 4.2 | Commissions list / add / edit + members -> `DioceseMinistries/GetCommissionList`, `SaveCommission`, ... | `[dbo].[ManageCommission]`, `dbo.Commission`, `dbo.Commissioners` | `Commission/*` (the same six actions); `Diocese.Ministry` (Kind 3) | 20 | API Tested; page Migrated (not browser-verified) |
| 4.3 | Communities list / add / edit + members -> `DioceseMinistries/GetCommunityList`, `SaveCommunity`, ... | `[dbo].[ManageCommunities]`, `dbo.Communities`, `dbo.CommunityMembers` | `Community/*` (the same six actions); `Diocese.Ministry` (Kind 4) | 22 | API Tested; page Migrated (not browser-verified) |
| 4.4 | Associations list / add / edit + members + settings -> `DioceseGroupsandAssociation/*` (5 actions) | `[Diocese].[ManageGroupAssociationDetails]`, `Parish.AssociateGroup`, `Parish.AssociateGroupMember` | `Association/*` (the same six actions; the settings AllowPriestNun and AllowStaff are fields of the body); `Diocese.Ministry` (Kind 1) | 21 | API Tested; page Migrated (not browser-verified) |
| 4.5 | Association process + tracking `/association-tracking/:id` (orphan page) -> `GroupsAndAssociation/GetAssociationprocessTracking`, `SaveGroupProcess` | `dbo.AssociationProcessTrackingXref` | `AssociationProcess/GetAssociationProcesses`, `SaveAssociationProcess`, `UpdateAssociationProcess`, `ActivateAssociationProcess`, `DeactivateAssociationProcess`, `DeleteAssociationProcess`; `Diocese.AssociationProcess` | 21 | API Tested; tab Migrated (not browser-verified) |

Legacy routes covered: `council`, `add-council-members/:id`, `commissions`, `add-commission`, `communities`, `add-communities`, `groups-association`, `add-group-association`, `association-tracking/:id`. The new routes (built): `/councils`, `/add-council`, `/edit-council`, and the same shape for `/commissions`, `/associations`, `/communities`.

## 2. Design

### 2.1 Designed step (2026-11-14)

- **One table pair instead of ten legacy tables** (decision D15): `Diocese.Ministry` (one row per body; `Kind` 1 association, 2 council, 3 commission, 4 community, the legacy `ActivityFor` / `categoryId` numbers) and `Diocese.MinistryMember`. This is the design the teammate's branch `origin/rea_diocese` built for the Parish portal (`Parish.Ministry`, `Parish.MinistryMember`, script 083, kinds 1, 2 and 4), in the Diocese schema and scoped by `DioceseId`. The name is unique **per diocese and kind** among the live rows (the legacy council check ran across all dioceses). Vision, Mission, Description 500 characters; status is `IsActive` (the legacy 1 Active / 2 Inactive); soft delete.
- **Members** are diocese accounts only (`dbo.UserDetails`): clergy (roles 4, 6, 11, 12), staff (a live `Diocese.Staff` row) and the administrator. Office-bearer role from `dbo.ManagementRole` (script 088, a guarded copy of the teammate's 073: ids 1 Director, 2 President, 3 Vice President, 4 Coordinator, 5 Secretary, 6 Assistant Secretary, 7 Treasurer, 8 Member). Status 1 Active, 2 Inactive, 3 Exit; the exit date is present exactly when the status is Exit (a check constraint); one live row per body, role and person. A member who was deactivated after joining does not block editing the body (only a new or changed person is checked against the diocese).
- **Religious people** (`dbo.ReligiousPerson`, built on `origin/rea_diocese`) are not members yet: that table is not in this branch's scripts. A `ReligiousPersonId` column and the person-type rule are added when the two branches are merged.
- **The save carries the member list** (legacy parity: members were edited in the browser and sent on Save). `@Members` is one JSON array `[{ Id, UserId, ManagementRoleId, DateFrom, DateTo, Status }]` saved with the body in one transaction: rows with an `Id` are updated and keep their history, rows without one are added, live rows missing from the list are removed; `NULL` leaves the members alone on an update. Separate member endpoints are **not exposed**: `Diocese.usp_Ministry_Manage` has actions 7 (member add), 8 (member update) and 9 (member remove), tested in the database (database test 089), kept for the Groups page and the Minutes of Meeting of phase 6.
- **Association settings.** The legacy screen stored `AllowPriestNun` and `AllowStaff` as Yes = 0 / No = 1 and then ignored them. They are stored as true = allowed, and a person of a refused group cannot be added; the other kinds always store both as allowed.
- **Process tracking** (item 4.5) is real rows in `Diocese.AssociationProcess` (title unique per association, plain-text description up to 4,000 characters, at most one active process per association, a new process is inactive, the active one cannot be deleted). The legacy joined titles and HTML descriptions with commas (a comma in a description corrupted every following field), rendered the HTML unsanitised, and its table was empty.
- **Options** (`Get{Single}Options`): the 8 office-bearer roles and a name-prefix search of the people (at most 50 rows, default 10) instead of the legacy whole-diocese user list.
- **One implementation for the four controllers**: `MinistryService`, `MinistryRepository` and `MinistryStatusMap` take the kind as a parameter (`MinistryKind`); each controller passes its own. The list result and the detail result are different classes (Dapper caches its parameter reader per result type).
- **Delete** is a soft delete of the body, its members and its processes. A refusal because a body has activities or minutes (legacy `IsReferred`) comes with phase 6, when those tables exist.
- **The legacy missing procedure** `[Parish].[SaveCouncilMembers]` is dead code and is not reproduced.

### 2.2 Result codes of `Diocese.usp_Ministry_Manage`

New id or 1 = done, 0 not found, -99 name exists, -2 person not valid (or refused by the association), -3 role invalid, -4 joined before the establishment date, -5 exit before joining, -6 exit date and status do not match, -7 body inactive (member actions only), -8 same person twice in one role, -9 parallel change collided, -10 member row not of this body; `ErrorRow` = the 1-based position of the member a code is about. Process procedure: -99 title exists, -4 active process, 0 not found.

### 2.3 Frontend (2026-11-14)

- **One module for the four bodies** (`src/modules/ministries`, F-1 layout): the backend is one table pair behind four controllers, and the screens differ only in wording, routes and the association extras, so one list page, one form page and one set of partials are driven by a per-kind table (`MINISTRY_KINDS` in `utils/ministryUtils.ts`: controller, action names, routes, titles, labels). A page picks its kind from the route (`ministryKindFromPath`); a kind unknown to the table redirects to the dashboard. Four near-identical modules (F-1 allows one folder per feature, F-19 forbids sharing code between modules) would have meant four copies of the members grid and dialog.
- **Routes** (12, all lazy): `/councils`, `/add-council`, `/edit-council`; `/commissions`, `/add-commission`, `/edit-commission`; `/associations`, `/add-association`, `/edit-association`; `/communities`, `/add-community`, `/edit-community`. The list routes are the menu routes of `Diocese.ModuleFeature` 19 to 22 and carry the feature right (`useFeatureAccess(kind.paths.list)`). The four placeholder paths were removed from `modules/placeholder`.
- **List**: server paging, sort by name, establishment date or status, search by the start of the name; Director (the active directors) and Members (the active members) come from the server; Add, Edit and Delete only for a writer; a row opens the edit form.
- **Form**: Basic Information (name, establishment date, status; an association also has "Allow Priests And Nuns As Members" and "Allow Staff As Members"), Vision / Mission / Description (500 characters each), and the **Members** tab: a grid with a dialog (member searched on the server as the user types, at most 50 rows, role, date of joining not before the establishment date, status Active / Inactive / Exit, date of exit only with Exit). The rows live in the form and are saved with the body in one request (rows with a stored id are kept, new rows have none, removed rows are omitted). Add Member is disabled while the body is Inactive (the server refuses it too).
- **Process tab** (associations, on an edit only): the processes of the association with add and edit in a dialog, activate / deactivate and delete; unlike the members each change is sent at once and answers with its own message. The legacy page was an orphan with crashes; the description is plain text.
- **Not built (phase 6):** the Activities and Minutes Of Meeting tabs of the legacy forms, the Groups page, and the delete guard for a body that has activities or minutes.
- **Validators** mirror the API ones (`MINISTRY_FIELD_LIMITS`: name 100, text 500, process title 150, process description 4,000, 200 members); the legacy form allowed 100 characters in the input but validated 50: both are 100 now.
## 3. Optimisations

The legacy loaded every body and every user client-side and re-inserted all members from comma lists in a `WHILE` loop with no transaction. Lists are paged, sorted and searched in SQL (100,000 bodies with 300,000 members: first page 183 ms with the first compile, page 5,000 51 ms, a search 0 ms), the member list is one JSON array, and one transaction covers the body and its members.

## 4. Work breakdown

- [x] Database: scripts 088 (guarded copy of `dbo.ManagementRole`) and 089 (`Diocese.Ministry`, `MinistryMember`, `AssociationProcess`, `usp_Ministry_Manage`, `usp_AssociationProcess_Manage`), applied twice to the local copy and to the shared development database; database test 272 cases + 5 throw cases pass on both; plan check on 100,000 bodies
- [x] Backend: five controllers (30 endpoints), the shared `MinistryService`, `AssociationProcessService`, validators, messages, tests (Diocese API 498 -> 819, Application 471 -> 717), `dotnet build CatholicConnect.slnx --no-incremental` 0 / 0
- [x] `e2e-phase5-ministry.ps1`: 132 of 132 on a local copy, 137 of 137 on the shared development database (through a temporary fictional diocese)
- [x] Frontend: one module `ministries` (list and form pages for the four bodies, members tab and dialog, association process tab and dialog, 12 routes), `npm run check` in `diocese` passes (18 test files, 66 tests, zero warnings)
- [x] The coverage check (in `TEST.md`, 2026-11-14)
- [x] `SUMMARY.md` (written 2026-11-14 by the coordinator)
- [ ] The same e2e through the gateway, the owner's click-through
- [x] Notes in both places (Diocese + Platform backend and database), `MAPPING.md` rows 4.1 to 4.5, `Doc/` (README D15)

## 5. Definition of done

Gates 1 to 8 for items 4.1 to 4.5. Open: the gateway run and the owner's acceptance (gates 5 and 7); gate 4 holds (`npm run check` passes in `diocese`).
