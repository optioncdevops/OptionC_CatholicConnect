# Phase 2 - Data Acquisition (roles, countries, states)

State: **Testing (backend and frontend built and tested; the owner's browser click-through is open)** | Depends on: phase 1 | MAPPING items: 2.1 to 2.3 | Pages: Data Acquisition tree + grid, add / edit modal, delete | New objects: 2 scripts (026, 027), 1 procedure, 6 endpoints, 0 new tables

This file is the plan. Details of the legacy behaviour are in `Doc/Migration/ParishAcutis/Inventory/`; the decisions are in `Doc/Migration/ParishAcutis/README.md` section 3 (defaults taken, not confirmed by the owner). Script numbers taken: **026** and **027** (the next free number is **028**).

## 1. Scope (items)

| Item | Old page / feature | New API / outcome | State |
|---|---|---|---|
| 2.1 | Data Acquisition `/data-acquisition` | `SupportData/GetSupportData` (paged), `SupportData/GetCountryOptions` | Tested (API); page Migrated, Tested (mock + API contract) |
| 2.2 | Add / edit modal | `SupportData/GetSupportDataById`, `SaveSupportData`, `UpdateSupportData` | Tested (API); page Migrated, Tested (mock + API contract) |
| 2.3 | Delete | `SupportData/DeleteSupportData` (in-use check) | Tested (API); page Migrated, Tested (mock + API contract) |

## 2. Design (as built)

- **Tables.** Over the shared `dbo.Role`, `dbo.Country`, `dbo.State`; no new table. Script `026_dbo_SupportData_Schema.sql`: `CK_Role_RoleType` also allows 2 (parish role, DEC-8); audit columns `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt` on `dbo.Country` and `dbo.State` (NULL for the seeded rows); unique `UX_Role_RoleType_Name` (RoleType, Name) filtered on `IsDeleted = 0 AND DioceseId IS NULL`; unique `UX_State_CountryId_Name`; list indexes `IX_Role_Name` (filtered likewise) and `IX_State_Name`. `dbo.Country` and `dbo.State` already had `IsActive`; **country and state are deleted for real** (the procedure refuses while anything refers to them, so nothing is lost and the unique name is free again), a role is soft deleted with the existing `IsDeleted`.
- **Procedure.** `ParishAcutis.usp_SupportData_Manage` (script `027`): `@SupportDataId` 1 Diocese Role, 2 Parish Role, 3 Country, 4 State; `@ActionId` 1 insert, 2 update, 3 delete, 4 get by id, 5 paged list (page, then the total count; prefix search on the name; `CASE` sort whitelist name / country with the id as tie-breaker; optional `@CountryId` for states), 6 country options. Static parameterised SQL only, no `EXEC` of a built string. `IsSystem` (a system role, or a role of the other type) and `InUse` (EXISTS on indexed foreign keys: role held by `UserAccount`, `UserRole`, `ParishClergy`, `Diocese.ModuleRight`, `ParishAcutis.ModuleRight`; country used by `State`, `Diocese`, `Parish`, `ParishAcutis.UserProfile`; state used by `Diocese`, `Parish`, `UserProfile`) are computed for the rows of the page only. One transaction per write, duplicate check under a range lock, unique indexes as backstop (error 2601 / 2627 answers "name exists"). Writes return `Result` = new id / 1 / a negative status (-1 name exists, -2 system role, -3 role of another type, -4 in use, -5 country not valid, -6 state in use cannot change country, 0 not found).
- **Role nodes.** Node 1 shows the roles of type 1 and the type 0 ("every portal") roles, node 2 those of type 2 and type 0 (the legacy lists were `TypeId IN (1, 0)` and `(2, 0)`); global roles only (no `DioceseId`, not deleted); the type 0 roles are system roles and read only in both nodes. A role of any other type (ministry 3, Acutis 4, diocese-only roles through node 2 ...) cannot be renamed or deleted through a node (422).
- **Backend.** `SupportDataController` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.DataAcquisition)]`), service with explicit status codes and catalog texts, validators (node 1 to 4, name required and at most 50 / 60, country required for a state), DTO / result inheritance, Swagger text, DI; audit from `UserContextData`. Contract for the frontend: `API-CONTRACT.md`.
- **Frontend (as built).** `parish-acutis/src/modules/data-acquisition` (route `/data-acquisition`): the four nodes as the shared `Tabs`, a server-bound `DataTable` (name, Country for State, System and In Use badges, row menu Edit / Delete disabled from `isSystem` / `inUse`, a country filter for State), an add / edit `Modal` (react-hook-form + zod mirroring the validator, Country select for State, refusals shown in the form), a `ConfirmDialog` for delete; `supportDataService` with a mock branch (`mocks/supportData.ts`); `data-acquisition` left `PENDING_PATHS`. Notes: `.claude/architecture/ParishAcutis/frontend/SKILL.md`.

Decisions taken (defaults, logged in `LOG.md`): states unique per country (not across countries, legacy defect F-31); type 0 roles shown read only in both role nodes; system role refusal is 403, role of another type 422, in use 409; country / state hard delete; no country / state `Code` field in the modal (the legacy modal had none); name limits are the column sizes.

## 3. Optimisations

The four legacy procedures built SQL by string concatenation and ran it with `EXEC` (SQL injection surface, `varchar(3000)`); the new procedure is static and parameterised (injection attempts are stored as text, proven by `API-5.x`). `IsDefault` was true for every role row; the new `IsSystem` is real. Correlated counts per row became `EXISTS` on the rows of the page. The role total is two index seeks, not a scan.

## 4. Work breakdown

- [x] Re-check the legacy inventory and `MAPPING.md` rows for the items; log any difference (`LOG.md`)
- [x] Owner answers to the open decisions: not asked (defaults taken and logged, as the brief says)
- [x] Database: numbered scripts 026 and 027, applied twice, plans checked on 100,000 rows (`TEST.md` DB-2)
- [x] Backend: constants, DTOs / results, repository, service, validators, controller with `[Authorize]` and `[FeatureAccess]`, DI, Swagger text, tests in the mirrored folders (43 + 85 tests)
- [x] Frontend: types, service with mock branch, hooks, schema, page, modal, routes; `PENDING_PATHS` updated (the sidebar entry already existed); `npm run check` passes (174 tests, 38 of them new); the owner's browser click-through is open (`TEST.md` UI-6)
- [x] End-to-end script `e2e-phase2.ps1` in this folder and its run recorded in `TEST.md` (75 / 75 direct and through the gateway)
- [x] Self-review (skill section 11) recorded in `TEST.md` "Coverage check"
- [x] Architecture notes in both places (backend, database and frontend), `Doc/Migration` mapping, script README, `PHASES.md`
- [ ] `SUMMARY.md` written (the coordinator)

## 5. Definition of done

Skill section 6, gates 1 to 8, for items 2.1 to 2.3. Gates 1 to 3, 5 to 8 hold for the backend and database (gate 5: the browser click-through is the owner's); gate 4 (`npm run check`) holds for the frontend (zero warnings, 174 tests).
