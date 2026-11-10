# Phase 4 - Parish management

State: **Testing (built and tested except the owner's browser click-through)** | Depends on: phase 3 | MAPPING items: 4.1 to 4.6 | Pages: Parish list, add / edit with administrator, delete, users of a parish

This file is the plan. Details of the legacy behaviour are in `Doc/Migration/ParishAcutis/Inventory/`; the decisions are in `Doc/Migration/ParishAcutis/README.md` section 3 (defaults taken, not confirmed by the owner). Before starting: re-read the skill (`.claude/skills/legacy-migration/SKILL.md`), confirm with the owner any decision this phase says is open, and take the next free script number (**033** when this phase started; scripts 033 to 035 were taken).

## 1. Scope (items)

| Item | Old page / feature | New API / outcome |
|---|---|---|
| 4.1 | Parish list `/parish-details` | `Parish/GetParishes` (paged, diocese filter) |
| 4.2 | Add / edit parish | `Parish/GetParish`, `GetParishOptions`, `SaveParish`, `UpdateParish`, `GetLogo` |
| 4.3 | Delete parish | `Parish/DeleteParish` (guarded) |
| 4.4 | Parish users | `Parish/GetParishUsers` (paged, no password) |
| 4.5 | Sign-in-as parish administrator | Deferred to phase 7 |
| 4.6 | EDV access modal | Deferred to phase 7 |

## 2. Design

- **Tables.** Reuses `dbo.Parish`, `dbo.ParishClergy`, `dbo.UserAccount`. Script 033 adds `dbo.Parish.IsMemberRegistrationEnabled` (DEC-5), four narrow filtered list indexes on the main parishes (`IX_Parish_AcutisListName`, `_ListCode`, `_ListStartedOn`, `_ListEstablishedOn`) and `IX_UserAccount_ParishUsers`. DEC-6 (code unique per diocese: `UX_Parish_DioceseId_Code`), DEC-7 (parish e-mail required and unique: `UX_Parish_Email`, `Email NOT NULL`) and the administrator link (`AdminUserId`) were already in `013`.
- **Procedure.** `ParishAcutis.usp_Parish_Manage` (script 034: 1 insert, 2 update, 3 delete, 4 get by id, 5 paged list across dioceses, 6 form options, 7 users of a parish, 8 logo file name): one transaction creates the parish, its administrator (hashed password, role 1, no portal access), its pastor and clergy rows; update saves the **state** and the **registration switch**; delete is refused with three typed conflicts (mission parishes, pastor or clergy, other accounts); duplicates are checked under range locks and guarded by the unique indexes (2601 / 2627 mapped to the same codes).
- **Backend.** `ParishController` with `[FeatureAccess(ParishAcutisFeature.Parish)]`; the administrator account is addressed through the parish, never by a client user id; the logo goes through the file handler under `Parishes/Logos`.
- **Diocese service regression (found by phase 3).** Script 035 re-creates `Diocese.usp_Diocese_UpdateProfile` with a name check (-4); the service answers 409 "A Diocese With This Name Already Exists.".
- **Frontend.** `modules/parishes` in `Source/Frontend/parish-acutis` (list with a diocese filter, form with the administrator, logo and, on an add, the pastor and clergy, users), `parishService` with a mock branch, `parish-details` removed from `PENDING_PATHS`; see `API-CONTRACT.md` and `TEST.md` 4.1.

Decisions taken (defaults, logged in `LOG.md`): see the first entry of the log.

## 3. Optimisations

The legacy list loads every parish of every diocese; the new one is server-paged with a diocese filter, a sort whitelist and the mission-parish count computed per page row by index seeks. The legacy update overwrote any account by a client user id; the new one cannot. The legacy save was not transactional and computed `IsReferred` with a correlated count per row; the new one is one transaction and one `OUTER APPLY` per guard on indexed keys.

## 4. Work breakdown

- [x] Re-check the legacy inventory and `MAPPING.md` rows for the items; log any difference
- [ ] Owner answers to the open decisions recorded in `LOG.md` (defaults taken: DEC-5, DEC-6, DEC-7, diocese fixed on update, delete guards; not confirmed)
- [x] Database: numbered script(s), applied twice, plans checked on 100,000 rows (033 to 035; **applied to a local SQL Server Express copy only, see LOG**)
- [x] Backend: constants, DTOs / results, repository, service, validators, controller with `[Authorize]` and `[FeatureAccess]`, DI, Swagger text, tests in the mirrored folders (60 service + 161 API tests; Diocese service: 3 + 1)
- [x] Frontend: types, service with mock branch, hooks, schema, pages, routes, sidebar; `PENDING_PATHS` updated; `npm run check` (322 tests, 78 new, zero warnings, 2026-11-10; mock mode + API contract, the owner's browser click-through UI-6 and the live API run FE-5 are `Not Run`)
- [x] End-to-end script `e2e-phase4.ps1` in this folder and its run recorded in `TEST.md` (58 / 58 direct, 58 / 58 gateway)
- [x] Self-review (skill section 11) recorded in `TEST.md` "Coverage check" (backend part and, in 4.1 and 4.2, the frontend part against the legacy pages; the owner's browser click-through UI-6 is `Not Run`)
- [x] Architecture notes in both places, `Doc/`, script READMEs, `MAPPING.md`, `PHASES.md`
- [ ] `SUMMARY.md` written (coordinator)

## 5. Definition of done

Skill section 6, gates 1 to 8, for items 4.1 to 4.6.
