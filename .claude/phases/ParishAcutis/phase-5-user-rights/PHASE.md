# Phase 5 - User Rights (Acutis and Diocese portals)

State: Testing (backend and frontend built) | Depends on: phases 3 and 4 | MAPPING items: 5.1 (Migrated, API Pass), 5.2 (Blocked) | Pages: User Rights with a portal selector (built, not clicked through)

This file is the plan and the state. Details of the legacy behaviour are in `Doc/Migration/ParishAcutis/Inventory/` (`A_auth_users_rights.md` section 3, 6, 8, 9.3, 10, 11); the decisions are in `Doc/Migration/ParishAcutis/README.md` section 3 (D-A4, defaults taken, not confirmed by the owner). The frontend contract is `API-CONTRACT.md` in this folder.

## 1. Scope (items)

| Item | Old page / feature | New API / outcome | State |
|---|---|---|---|
| 5.1 | User Rights `/user-rights` | `UserRight/GetRightRoles`, `GetRightDioceses`, `GetRights`, `SaveRights` | Migrated; API Pass (`e2e-phase5.ps1` 49 / 49); page built (`npm run check` passes; browser click-through Not Run) |
| 5.2 | Parish portal rights | Blocked: the Parish service has no rights table yet | Blocked |
| (fix, phase 4 open item) | The state of a parish was required for every country, but only some countries have states | required only when the country has states (scripts 037 to 039; see `phase-4-parish/LOG.md`) | Done (service and validator tests, `e2e-phase4.ps1` API-3.11 / 3.12, `e2e-phase3.ps1` API-2.10) |
| (fix) | `Authentication/ChangePassword` accepted a new password equal to the current one (found in phase 1) | 422 "The New Password Must Be Different From The Current Password." | Done (service, 3 tests, e2e API-7.x) |

## 2. Design (as built)

- **Tables.** `ParishAcutis.ModuleRight` and `Diocese.ModuleRight` exist; no new table. New in script 036: the table type `ParishAcutis.UserRightType (FeatureId int primary key, AccessRight tinyint)`. The Parish rights table is a Parish-service object and does not exist (README risk 1).
- **Procedure** `ParishAcutis.usp_UserRight_Manage` (script 036), ActionIds in order: 1 roles of a portal (Acutis: `dbo.Role` type 4; Diocese: global roles of type 0 or 1 plus those the diocese added), 2 the feature tree with the effective access of a role (missing row = Deny; `CanGrant` = the feature has a route), 3 save from the table-valued `@Rights` in one transaction (`SET XACT_ABORT ON`; role and diocese checked under `HOLDLOCK`; every feature exists, is active and is a page; access 0 to 2; own and Acutis Admin lock-out guards; one `UPDATE` plus one `INSERT`, scope columns always written, audit from the signed-in user), 4 one page of the dioceses (prefix search on the name).
- **Backend.** `UserRightController` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.UserRights)]`; three GET reads, `SaveRights` is a PUT so it needs Read/Write); `UserRightService` maps the procedure outcomes to 200 / 422 / 409; the creator and updater come from `UserContextData`; the signed-in user's own role is read by the procedure from his account, never from the request. A saved change reaches signed-in users at their next request because the access check reads the database every time (proven in the e2e for an Acutis role and for a diocese user of the Diocese API).
- **Frontend (built).** `modules/user-rights` (route `/user-rights`): portal, diocese (searchable, server-bound), role selectors, the feature tree as the shared client-mode `DataTable` with Read/Write, Read Only and Deny, the parent-to-children cascade as a UI helper, Cancel and Save; the save sends only the changed pages; `user-rights` removed from `PENDING_PATHS`. Also fixed in the frontend: the State of the Parish form is required only for a country that has states.

## 3. Optimisations

The legacy save looped with `System_PopString`, inserted rows without the diocese (302 orphan rows in the Parish table), had no transaction, treated a missing right as Read/Write and re-read `SELECT *` of dioceses and roles on every change; the new one is set-based, scoped and transactional, a missing right is Deny, the role and diocese lists are bounded and the diocese selector is server-paged. Plan on 100,000 dioceses and 100,000 Diocese rights: trees 3 reads per table, diocese page 3 reads (`TEST.md` DB-2).

## 4. Work breakdown

- [x] Re-check the legacy inventory and `MAPPING.md` rows for the items; log any difference (`LOG.md`)
- [x] Owner answers to the open decisions: none given; the defaults of the README were taken (`LOG.md` decisions)
- [x] Database: script 036 applied twice, plan checked on 100,000 rows
- [x] Backend: constants, DTOs / results, repository, service, validators, controller with `[Authorize]` and `[FeatureAccess]`, DI, Swagger text, tests in the mirrored folders
- [x] Frontend: `modules/user-rights` (types, validator, service, hooks, utils, page, routes, barrel) built to the frontend standards; `PENDING_PATHS` updated; `npm run check` passes (no mock branch: F-9)
- [x] End-to-end script `e2e-phase5.ps1` in this folder and its run recorded in `TEST.md`
- [x] Self-review (skill section 11) recorded in `TEST.md` "Coverage check"
- [x] Architecture notes in both places (backend and database; the frontend notes follow the frontend work), `Doc/Backend/README.md`, script README, `MAPPING.md`, `PHASES.md`
- [ ] `SUMMARY.md` written (the coordinator)

## 5. Definition of done

Skill section 6, gates 1 to 8, for items 5.1, 5.2. Open: the browser click-through (UI-5) and `SUMMARY.md`. Gate 4 (`npm run check`) passes.
