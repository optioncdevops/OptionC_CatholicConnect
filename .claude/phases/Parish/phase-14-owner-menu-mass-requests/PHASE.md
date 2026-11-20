# Phase 14 - Owner menu of 2026-11-19, Mass Requests, Parish 360 View, parish member rights

The Parish half of the owner instruction of 2026-11-19 ("bring all the functionality available in the legacy ... separate the menus for diocese, parish and give rights to members with eligible menus"). Plan and decisions: `Doc/Migration/OptionCDioceseApi/03-implementation-plan.md` sections 4.2, 4.3 and 5 (decisions O3, O5, O6, O7). The Diocese half is Diocese phase 11; the parish half of the combined Notification is Diocese step D11-D (script 146 delivers into `Parish.Notification`).

State: **Testing** (2026-11-19). P14-A, P14-B and P14-C are Tested (built, unit-tested, checked against the development database); the security and standards reviews are done and their fix pack (script 151) is applied; nothing is Verified: the owner's browser check (`TEST.md` UI-1 to UI-6) is open. Depends on: Parish phases 0 to 13 (menu, rights, people, registers, dashboard, reports). New objects: 1 table, 2 new procedures and 1 re-created, 1 function, 9 indexes, 13 endpoints in 3 controllers, 2 modules and 1 report page.

## 1. Scope (items)

| Item | Legacy | New | State |
|---|---|---|---|
| P14-A Parish menu (4.2) and role 10 Member defaults (4.3) | `Parish.ModuleFeatures` | script 148 (renames 30, 34, 89; moves 39 and its children, 92, 93, 89, 3, the Administration items; hides 59 and 64; adds 111 Parish 360 View, 112 Notifications, and the legacy ids 62 and 75 deleted by script 120); `ParishFeature` members 62, 75, 111, 112 | Tested (applied twice, rows and rights checked; the rights of 62 / 75 corrected by script 151, DB-7) |
| P14-B Mass Requests (O7, reverses P51 / P65 for 62 and 75 only) | `Doc/Migration/ParishPortal/Inventory/D_ministries_worship.md` 2.7 (MassRequestController, `Parish.MassRequest`), the approval on New Registrations, report 75 (`Inventory/F_reports_print_export.md`) | table, procedure, `MassRequestController`, list and form (`/mass-requests`), report (`/mass-request-report`); a role 10 caller sees and asks only for their own requests | Tested (db 32 / 32 + 2 THROW, e2e 11 / 11 after the fix pack; browser check open) |
| P14-C Parish 360 View (O5) | none (new) | script 150 (`Parish.fn_ParishCounts`, `usp_Parish360_Get`, `usp_Dashboard_Get` re-created), `Parish360Controller`, module `parish-360` (`/parish-360`) | Tested (db cases A to E, e2e 8 / 8 after the fix pack; schools card open; browser check open) |

## 2. Design

Menu ids and routes (script 148): 111 `/parish-360`, 112 `/notifications` (the existing notifications page of phase 6), 62 `/mass-requests`, 75 `/mass-request-report`. Rights of the new rows copied from a like feature (62 from 57, 75 from 74, 111 from 1, 112 from 21) for every role and parish row; role 10 defaults as section 4.3. Group and header rows have no route and need no right (sign-in procedure of script 055).

Open: the schools card of the 360 View (the parish's schools come from the legacy OptionC Diocese API, which is reached only through the Diocese API forwarder; a Parish caller has no Diocese token) is left out until the owner decides how the Parish portal may read them.

## 3. Optimisations

- The legacy `[Parish].[MassRequest]` was a heap with no key or index and the report procedure ignored `@ParishId`; `Parish.MassRequest` has a key, foreign keys, checks and nine filtered indexes, and the list and report are paged, sorted and searched in SQL (scripts 149, 151; warm calls 2 to 120 ms at 100,000 rows).
- The dashboard and the 360 View read one inline function for the parish counts (`Parish.fn_ParishCounts`), so the two pages always agree and each plan reads only the counts it uses.
- The role 10 path of the 360 View finds the own family member first (601,378 reads in the first version, 2,923 after).

## 4. Work breakdown

- [x] P14-A script 148 applied twice to `optionccom_parish`; `ParishFeature` 62, 75, 111, 112
- [x] P14-B Mass Requests (script 149)
- [x] P14-C Parish 360 View (script 150)
- [x] Routes registered in the `parish` app (`massRequestRoutes`, `parish360Routes`, `/mass-request-report` in `reportRoutes`), `npm run check` passes
- [x] e2e: `e2e-phase14-mass-requests.ps1` 11 / 11, `e2e-phase14-parish-360.ps1` 8 / 8, phase 13 dashboard 8 / 8 again
- [x] security-reviewer and standards-reviewer; fix pack: script 151, `ParishRoleIds.Member`, role 10 refusals and blanking, report controller in `Controllers/Report`, Excel Amount column and church line, `MassRequestMemberBaseResult`, autoFocus of the member view, `Parish360ListCard` ids
- [x] Notes (doc-sync 2026-11-19): Parish and Platform architecture notes, `2.Script/README.md` (148 to 151, next free 152), `Doc/Backend/README.md`, `Doc/Frontend/MENUS.md`, `Doc/Migration/ParishPortal/{README,MAPPING}.md`, `Doc/Migration/OptionCDioceseApi/03-implementation-plan.md`, `TEST.md`, `SUMMARY.md`
- [ ] The owner's browser check (`TEST.md` UI-1 to UI-6)
- [ ] The schools card of the 360 View (owner decision)

## 5. Definition of done

Skill section 6 applied: scripts applied twice and row-checked (done), plan checks at 100,000 rows (done), build 0 / 0 and every test passing (done), `npm run check` (done), e2e against the development database (done), reviews and their fixes (done), notes in both places and `Doc/` (done), `TEST.md` and `SUMMARY.md` (done), MAPPING rows Tested (done); the owner's browser check (open) is needed for Verified and Closed.
