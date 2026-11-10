# Phase 3 - Diocese management

State: **Testing (built and tested except the owner's browser click-through)** | Depends on: phases 1 and 2 | MAPPING items: 3.1 to 3.7 | Pages: Diocese list, add / edit with administrator, delete, users of a diocese

This file is the plan. Details of the legacy behaviour are in `Doc/Migration/ParishAcutis/Inventory/`; the decisions are in `Doc/Migration/ParishAcutis/README.md` section 3 (defaults taken, not confirmed by the owner). Before starting: re-read the skill (`.claude/skills/legacy-migration/SKILL.md`), confirm with the owner any decision this phase says is open, and take the next free script number (**028** when this phase started; scripts 028 to 032 were taken).

## 1. Scope (items)

| Item | Old page / feature | New API / outcome |
|---|---|---|
| 3.1 | Diocese list `/diocese-details` | `Diocese/GetDioceses` (paged) |
| 3.2 | Add / edit diocese with its administrator and logo | `Diocese/GetDiocese`, `GetDioceseOptions`, `SaveDiocese`, `UpdateDiocese` |
| 3.3 | Delete diocese | `Diocese/DeleteDiocese` (guarded) |
| 3.4 | Diocese users | `Diocese/GetDioceseUsers` (paged, no password) |
| 3.5 | Sign-in-as diocese administrator | Deferred to phase 7 |
| 3.6 | Closed history | Dropped (closed flag only) |
| 3.7 | Dead user list call | Dropped |

## 2. Design

- **Tables.** Reuses `dbo.Diocese`, `dbo.UserAccount`, `Diocese.DioceseSetting`, `Diocese.ModuleRight`. Script 028 adds `dbo.Diocese.AdminUserId` (DEC-4, FK, index, backfill), the unique name `UX_Diocese_Name` and the list / users indexes; 029 the default rights matrix `ParishAcutis.DioceseDefaultRight` (DEC-3, 340 rows); 031 the covering list indexes.
- **Procedure.** `ParishAcutis.usp_Diocese_Manage` (scripts 030 and 032: 1 insert, 2 update, 3 delete, 4 get by id, 5 paged list, 6 options, 7 users of a diocese, 8 logo file name): one transaction creates the diocese, its administrator (hashed password), its `Diocese.DioceseSetting` row and its default `Diocese.ModuleRight` rows with one set-based `INSERT ... SELECT`; duplicates also guarded by the unique indexes; delete refused while the diocese has parishes, mission parishes or users (D-B2).
- **Backend.** `DioceseController` with `[FeatureAccess(ParishAcutisFeature.Diocese)]`; the administrator is addressed through the diocese, never by a client user id; logo through the file handler.
- **Frontend.** `modules/dioceses` (list, form, users); remove `diocese-details` from `PENDING_PATHS`.

## 3. Optimisations

The legacy save is not transactional, copies about 280 rights rows with nine statements, returns plaintext passwords and trusts client user ids; the new save is one transaction, set-based, hashed, scope-safe.

## 4. Work breakdown

- [x] Re-check the legacy inventory and `MAPPING.md` rows for the items; log any difference
- [ ] Owner answers to the open decisions recorded in `LOG.md` (defaults taken: DEC-3, DEC-4, lengths, unique name; not confirmed)
- [x] Database: numbered script(s), applied twice, plans checked on 100,000 rows (028 to 032)
- [x] Backend: constants, DTOs / results, repository, service, validators, controller with `[Authorize]` and `[FeatureAccess]`, DI, Swagger text, tests in the mirrored folders (55 + 142 tests)
- [x] Frontend: types, service with mock branch, hooks, schema, pages, routes, sidebar; `PENDING_PATHS` updated; `npm run check` (parish-acutis, 243 tests, 69 new; mock mode only, no browser click-through)
- [x] End-to-end script `e2e-phase3.ps1` in this folder and its run recorded in `TEST.md` (54 / 54 direct, 54 / 54 gateway)
- [x] Self-review (skill section 11) recorded in `TEST.md` "Coverage check" (backend and frontend parts; the owner's browser click-through UI-7 is `Not Run`)
- [x] Architecture notes in both places, `Doc/`, script READMEs, `MAPPING.md`, `PHASES.md`
- [ ] `SUMMARY.md` written

## 5. Definition of done

Skill section 6, gates 1 to 8, for items 3.1 to 3.7.
