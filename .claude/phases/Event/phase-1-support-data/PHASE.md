# Phase 1 - Event Support Data

State: Closed by the owner's instruction on 2026-11-13, although the gates "script applied to `optionccom_parish`" and "owner click-through" are still open (2026-11-13: script 080 on the scratch database, 7 endpoints, 119 API and 60 Application tests, e2e 86 / 86 direct and through the gateway, `npm run check` passes; open: script on `optionccom_parish`, owner click-through and confirmation of P1-1 to P1-6) | Depends on: 0 (sign-in, token with `ParishId`, `FeatureAccessFilter`, `EventFeature` ids 16 to 25) | Scope: the 10 lookups: location, category, event type, status, offer type, payment type, task category, ticket type (8 editable lists per parish) and country, state (2 read-only lists) | Items: 40 rows of `Doc/Migration/Event/MAPPING.md` with this phase number | New objects: 1 script (080), 2 tables, 1 procedure, 7 endpoints, 10 pages (one page component per lookup is NOT built: see section 2.4)

Decisions in force (`Doc/Migration/Event/README.md`): EV1 tenant is the parish, EV4 countries and states reuse `dbo.Country` / `dbo.State`, EV5 support data per parish with a seeded default set and one generic structure where the lookups are identical, EV13 no legacy data copied. The decisions of this phase (P1-1 to P1-6, section 2.5) are defaults until the owner changes them.

## 1. Scope (items)

| Item | Legacy item | Disposition | New | State |
|---|---|---|---|---|
| E-B.100 | MVC `/category-view` | Build | page `/categories` (node 2) | Tested (API) |
| E-B.101 | MVC `/country-view` | Build (read only, P1-1) | page `/countries` | Tested (API) |
| E-B.102 | MVC `/event-type-view` | Build | page `/event-types` (node 3) | Tested (API) |
| E-B.103 | MVC `/locations-view` | Build | page `/locations` (node 1) | Tested (API) |
| E-B.104 | MVC `/offer-type-view` | Build | page `/offer-types` (node 5) | Tested (API) |
| E-B.105 | MVC `/payment-type-view` | Build | page `/payment-types` (node 6) | Tested (API) |
| E-B.106 | MVC `/state-view` | Build (read only, P1-1) | page `/states` | Tested (API) |
| E-B.107 | MVC `/status-view` | Build | page `/statuses` (node 4) | Tested (API) |
| E-B.108 | MVC `/task-category-view` | Build | page `/task-categories` (node 7) | Tested (API) |
| E-B.109 | MVC `/ticket-type-view` | Build | page `/ticket-types` (node 8) | Tested (API) |
| E-B.110 / 113 / 125 / 128 / 131 / 134 / 137 / 122 | API `get-*-details` (locations, category, event type, offer type, payment type, task category, ticket type, status) | Build | `SupportData/GetSupportData` (list, paged) and `GetSupportDataById` | Tested (API) |
| E-B.111 / 114 / 126 / 129 / 132 / 135 / 138 / 123 | API `save-*` (same eight) | Build | `SupportData/SaveSupportData` (insert) and `UpdateSupportData` (edit: the legacy edit was a save with an id) | Tested (API) |
| E-B.112 / 115 / 127 / 130 / 133 / 136 / 139 / 124 | API `delete-*` (same eight) | Build | `SupportData/DeleteSupportData` | Tested (API) |
| E-B.116 / 119 | API `get-state-details`, `get-country-details` | Build | `SupportData/GetStates`, `SupportData/GetCountries` (read only, paged) | Tested (API) |
| E-B.117, 118, 120, 121 | API `save-state`, `delete-state`, `save-country`, `delete-country` | **Dropped in Event** (P1-1) | the global lists are maintained in the ParishAcutis app (`ParishAcutis.usp_SupportData_Manage`, script 069) | Tested (API) |

## 2. Design

### 2.1 Tables (script `080_Event_SupportData.sql`)

- `Event.SupportData` (Id int IDENTITY PK, ParishId int NOT NULL FK `dbo.Parish`, NodeId tinyint NOT NULL, Name nvarchar(50) NOT NULL, CreatedBy, CreatedAt datetime2(3) default UTC now, UpdatedBy, UpdatedAt). `CK_SupportData_NodeId` NodeId between 1 and 8. Unique `UX_SupportData_ParishId_NodeId_Name (ParishId, NodeId, Name)` (the list, search, duplicate check and seed read this one index; the list sorts by Name then Id). Later phases refer to a row with an ordinary foreign key to `Event.SupportData (Id)`; the procedures that save such a reference check that the row has the expected `NodeId` and the parish (P1-4).
- `Event.SupportDataSeed` (ParishId, NodeId, SeededAt; PK `(ParishId, NodeId)`, FK to `dbo.Parish`): marks that the default set of a node was copied for a parish, so a list the parish emptied on purpose is not filled again.
- Nodes (`SupportDataNode`, never renumbered): 1 Location, 2 Category, 3 Event Type, 4 Status, 5 Offer Type, 6 Payment Type, 7 Task Category, 8 Ticket Type. The node to menu feature (right) map: 1 -> `EventFeature.Locations` (16), 2 -> `Categories` (17), 3 -> `EventTypes` (18), 4 -> `Statuses` (20), 5 -> `OfferTypes` (21), 6 -> `PaymentTypes` (22), 7 -> `TaskCategories` (19), 8 -> `TicketTypes` (23); Countries 24, States 25 (read only for every role).
- Default sets (P1-3, owner to confirm; names are the seed of every parish on its first list of the node, kept in the procedure as a `VALUES` list, Title Case, letters and spaces only): Location: Church, Parish Hall, Online. Category: Fundraiser, Retreat, Festival, Conference. Event Type: Mass, Retreat, Fundraiser, Conference, Social Gathering. Status: Planned, Ongoing, Completed, Cancelled. Offer Type: Cash, In Kind. Payment Type: Cash, Cheque, Credit Card, Online. Task Category: Planning, Logistics, Publicity, Finance. Ticket Type: General Admission, VIP, Early Bird, Student.

### 2.2 Procedure (script 080)

`Event.usp_SupportData_Manage(@ActionId, @ParishId, @NodeId, @Id, @Name, @CountryId, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending)`; ActionIds in order, all `DefaultNumber` members: 1 insert (Result = new id, -1 name exists in the parish list), 2 update (1 done, 0 not found in the parish, -1 name exists), 3 delete (1 done, 0 not found, -4 in use: foreign key error 547 of a later phase), 4 get by id (Id, Name, NodeId), 5 get list of one node (seeds the node once, then one page: Id, Name; prefix search; sort by name asc or desc, `Id` tie-breaker; total count second result set), 6 countries (page: Id, Name, Code, HasStates; prefix search; total count), 7 states (page: Id, CountryId, CountryName, Name, Code; optional `@CountryId`; prefix search; total count). The parish is always `@ParishId` from the token. Unknown ActionId or NodeId: `THROW`. Insert and update run in a transaction with `UPDLOCK, HOLDLOCK` on the duplicate check and map unique-index errors 2601 / 2627 to -1 (the pattern of `Parish.usp_SupportData_Manage`, script 058, which is the reference).

### 2.3 Backend (Event service)

`SupportDataController` (`[Authorize]`; the access right is the node's feature: Read for GET, Read and Write for the others; the countries and states are `EventFeature.Countries` / `States` Read; a role with no right on the feature gets 403): `GET api/v1/SupportData/GetSupportData` (query `SupportDataQueryDTO`: NodeId + paging), `GET GetSupportDataById?nodeId&id`, `POST SaveSupportData` (`SupportDataDTO`: NodeId, Name), `PUT UpdateSupportData?id` (body `SupportDataDTO`), `DELETE DeleteSupportData?nodeId&id`, `GET GetCountries`, `GET GetStates` (+ optional `countryId`). Names are trimmed, 1 to 50 characters, letters and spaces with the punctuation of the legacy rule relaxed to `' - & .` (P1-2); limits in `SupportDataLimits` (50), messages Title Case in `EventMessages` ("Name Is Required.", "A Record With This Name Already Exists.", "This Record Is In Use And Cannot Be Deleted.", ...). Standard texts "Saved Successfully." / "Updated Successfully." / "Deleted Successfully.". Mirror the Parish `SupportDataController`, `SupportDataService`, `SupportDataRepository`, `SupportDataNode`, validators and tests; the per-node right check follows the way Parish decides its per-node right (read it first).

### 2.4 Frontend (`event` app)

One feature module `modules/support-data` with one generic list-and-form page component parameterised by node (title, route, node id), registered on the 8 routes (`/locations`, `/categories`, `/event-types`, `/statuses`, `/offer-types`, `/payment-types`, `/task-categories`, `/ticket-types`) and a read-only variant for `/countries` and `/states` (state page with a country filter). Pages are removed from `PENDING_PATHS`. Server-bound `DataTable` (F-14), debounced search, add and edit in a form dialog or form page as the Parish `support-data` module does, delete with confirmation, toast = page title + API message (F-11), Title Case labels (F-12), shared loaders (F-13), Read Only role: no add / edit / delete controls. Mirror `Source/Frontend/parish/src/modules/support-data` (or its real name) and keep to `.claude/skills/frontend-standards/SKILL.md`.

### 2.5 Decisions of this phase (defaults, owner to confirm)

| Id | Decision | Why |
|---|---|---|
| P1-1 | Country and State are read only in Event; their save and delete rows are Dropped | the lists are global (`dbo`); the legacy let any user of any organisation edit them. ParishAcutis already maintains them |
| P1-2 | Name rule: 1 to 50 characters, letters, spaces and `' - & .`; the legacy accepted letters only | keeps the legacy intent, allows real names such as "St. Mary's Hall" |
| P1-3 | Seeded default sets per parish (section 2.1), copied on the first list of a node | EV5; the legacy values are not in the repository (EV13) |
| P1-4 | One generic table for the 8 lists; a later foreign key points at `Event.SupportData (Id)` and its save procedure checks node and parish | EV5 (identical lists share one structure) |
| P1-5 | Category and Event Type stay two lists (the legacy has both; the budget and contact pages use Category) | parity; merge is a later owner decision |
| P1-6 | Delete of a row in use answers "in use" (409), never a silent failure | the legacy pages ignored the foreign key result |

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| 10 x 3 procedures, global lists editable by any user, edit by grid text (no get by id) | one procedure, per-parish lists, rights per list, get by id |
| Whole table returned and filtered in the browser | paged, searched and sorted in SQL, total count in the same call |
| Delete answered "Success" even when the row was in use | typed "in use" answer |
| Duplicate check by trimmed name vs untrimmed insert | trimmed on both sides, unique index, lock and 2601 / 2627 mapped |

## 4. Work breakdown

- [x] Design written (this file); owner confirmation of P1-1 to P1-6 open
- [x] Database: script 080 applied twice to the scratch database; plan check on 100,000 rolled-back rows (header of the script and `TEST.md`)
- [x] Backend: constants, DTOs, repository, service, validators, controller, access, DI; tests; build 0 / 0
- [x] End to end: `e2e-phase1.ps1` direct and through the gateway (86 / 86 both)
- [x] Frontend: module `support-data`, 10 routes out of `PENDING_PATHS`, `npm run check`
- [x] Notes in both places, `MAPPING.md` (states, the 4 Dropped rows), `LOG.md`, `TEST.md`, `SUMMARY.md`
- [ ] Script 080 on the development database optionccom_parish (not reachable from the session)
- [ ] Owner: browser click-through; confirmation of P1-1 to P1-6

## 5. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.
