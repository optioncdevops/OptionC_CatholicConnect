# Phase 3 - Clergy, religious, institutes and pastor transfer

State: In Progress (4.8, 3.1, 3.2 and 3.6 Tested 2026-11-14) | Depends on: phase 2 (item 2.0 alignment, General Settings: the member codes and the photo folder) | Legacy pages: Pastors, Religious Men, Religious Women, Seminarians (no menu in the legacy), Pastor Transfer, Institutes | New objects (planned, to confirm at the Designed step): 2 to 3 scripts, 5 to 7 tables, 2 table types, ~30 endpoints, ~14 routes in 4 modules

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 4.8 | Institutes `/institute` + modal -> `Institution/GetDioceseInstitutes`, `SaveDioceseInstituteAsync`, delete / get by id | `[Diocese].[GetInstituteNames]`, `[SaveInstituteName]`, `Diocese.InstituteNames` | `/institutes` -> `Institute/GetInstitutes` (paged), `GetInstitute`, `SaveInstitute`, `UpdateInstitute`, `DeleteInstitute`; `Diocese.Institute` | 12 | Tested (API on a local copy and on the shared development database, 2026-11-14; not run through the gateway, not clicked through) |
| 3.1 | Pastors list `/priests` -> `Priest/GetPriestDetailsAsync` (type 6), `DeletePriestProfile` | `[Diocese].[GetPriestProfile]`, `[DeletePriestProfile]`, `dbo.UserDetails` | `/priests` -> `Priest/GetPriests`, `DeletePriest`; `Diocese.usp_Priest_Manage` | 14 | Tested (API, shared development database) |
| 3.2 | Add / Edit Pastor `/add-priests[/:id]`, tabs Education, Formation, History, Sacraments -> `Priest/GetPriestSupportDataAsync`, `SavePriestAsync`, `GetSubParishDataAsync`, `GetProgramDataAsync` | `[Diocese].[SavePriestDetails]` (12 tables, no transaction), `Diocese.EducationDetails`, `PriestFormationDetailsXrefId`, `PriestHistoryDetailsXref` | `/priests/new`, `/priests/:id/edit` -> `Priest/GetPriest`, `GetPriestOptions`, `SavePriest`, `UpdatePriest`, `GetPriestPhoto`; `Diocese.PriestEducation`, `PriestFormation`, `PriestHistory` | 14 | Tested (API, shared development database) |
| 3.3 | (on origin/rea_diocese, not rebuilt here) Religious Men list / add / edit `/religious-brothers-details` -> `Priest/*` (type 8), `PromoteReligiousbrotherASpastorbyId` | `[Diocese].[PromoteReligiousMenAsPastor]` | `/religious-men` -> `ReligiousMember/*` (type 8), `PromoteToPastor` | 15 | Analyzed |
| 3.4 | Religious Women list / add / edit -> `Priest/*` (type 9) | as 3.3 | `/religious-women` -> `ReligiousMember/*` (type 9) | 16 | Analyzed |
| 3.5 | Seminarians `/view-semenarian-details` (no menu) -> `Priest/*` (type 35) | role 35 missing from `dbo.Roles` | `/seminarians` -> `ReligiousMember/*` (type 35), role Seminarian seeded | 43 | Analyzed |
| 3.6 | Pastor Transfer `/pastor-transfer` -> `Priest/GetPriestListAsync`, `TransferPriestAsync` | `[Diocese].[GetPastorList]`, `[PastorTransfer]` | `/pastor-transfer` -> `PastorTransfer/GetTransferPastors`, `GetTransferParishes`, `TransferPastors`; `dbo.PriestHistory`, `dbo.Parish` | 33 | Tested (API, shared development database; script 084, 38 end-to-end checks) |
| 3.10 | Dead legacy calls: `NonOrdainedMember/GetReligiousBrothersAsync`, `Common/GetCommunitiesById`, the `Institution/*Async` actions (`GetInstitutionAsync`, `GetInstitutionByIdAsync`, `SaveInstitutionAsync`, `DeleteInstitutionAsync`) | - | none | - | Dropped (no page or component dispatches them, searched 2026-11-13) |

Item ids follow `MAPPING.md`. 3.10 is the row added to `MAPPING.md` on 2026-11-13 (the literals were missing from the analysis).

## 2. Design

- **Accounts.** Pastors, religious men and women and seminarians are `dbo.UserDetails` rows (shared with the Parish portal, risk 2 of the README) distinguished by role (legacy role ids 6 Pastor, 8 Religious Men, 9 Religious Women, 35 Seminarian; check which ones `dbo.Role` seeds already and seed the rest); no table of their own for the person. Passwords: encrypted in SQL Server (D7), never returned, an empty password on edit keeps the current one; the e-mail is unique among live accounts.
- **Detail tables** (`Diocese` schema, D2): `PriestEducation` (study level, institution, program, year, notes), `PriestFormation` (stage, institution, year from / to, place, date of joining, head), `PriestHistory` (parish, role in the parish, from / to, written by the transfer), sacrament blocks as columns of one row per person. All written with the person in **one transaction** (the legacy touched 12 tables without one), the lists sent as a table type, not as comma-joined parallel strings.
- **Procedures:** `usp_Priest_Manage` (1 insert, 2 update, 3 delete, 4 get, 5 list by role type, 6 options, 7 photo name), `usp_Institute_Manage` (1 to 5), `usp_PastorTransfer_Manage` (1 transfer, 2 pastors with their current parish, 3 history); ActionIds in order from `DefaultNumber`.
- **Backend.** `PriestController`, `ReligiousMemberController`, `InstituteController`, `PastorTransferController`; the diocese and the user from the token, never from the request; photo through the file handler under `Doc_BasePath` with type and size checks (the legacy kept photos in the public `wwwroot`, which allowed stored XSS).
- **Frontend** (`diocese` app, built to F-1): `modules/priests`, `modules/religious-members` (men, women, seminarians share one form module), `modules/institutes`, `modules/pastor-transfer`; routes as in the table; multipart save for the photo; the Education / Formation / History / Sacraments tabs.
- **Fixed on purpose.** Seminarians now list (role 35 exists); transfer swapped the associate and assistant columns; the parish list's delete reaches the server (phase 2); the institute link of a religious member was never written from the diocese pages (legacy defect D-9: only `DioInstituteId` was stored; the new save stores the institute link and the form lists the diocese's institutes, so the Institutes module is built first in this phase); the delete branch that removed from the wrong institute table is gone.

### 2.1 Decisions for the Designed step (Q3 and Q4 decided 2026-11-13, Q8 still a default)

| # | Question | Proposed default |
|---|---|---|
| Q3 (decided: move; amended in 2.2, the lists stay and four dbo lookups are added) | `Parish.StudyLevel` and `Parish.Program` (script 058, created by the Parish service) are needed by the pastor education tab. Rule 0.25 puts a shared object in `dbo`. | A script moves them to `dbo` (and the Parish procedures and tests follow) before this phase uses them; both services read the one list. Alternative: a copy in `Diocese` (two lists to keep in step). |
| Q4 (decided: `dbo`) | `PriestHistory` is read by the Parish portal's Our Pastors page (Parish open item 10: "history of past pastors waits for the priest history of the Diocese portal"). D2 puts it in `Diocese`. | Create it in `dbo.PriestHistory` (common, rule 0.25) so the Parish service can read it without a reference to another service; update D2's list in the README. |
| Q8 | Promote Religious Man to Pastor changes the role of an account. | Keep the legacy feature, one transaction, log in `PriestHistory`; Read/Write on feature 15 required. |

### 2.2 Designed step (2026-11-13; the lookup and religious-person parts are superseded by 2.3)

**Q3 amended.** `Parish.StudyLevel` / `Parish.Program` are lists each parish owns (`ParishId NOT NULL`, unique per parish), so a diocese cannot read one shared list from them, and moving them would rewrite the closed Parish procedures and tests. Decision: they stay as they are; the Diocese education, designation and formation lists are four common seeded lookups in `dbo` (script 081): `dbo.EducationLevel` (with `HasPrograms`, replacing the legacy hard-coded "level id above 3"), `dbo.EducationProgram` (`DioceseId` NULL = global default; a diocese adds its own from Data Acquisition, phase 7), `dbo.Designation` (`DioceseId` NULL = global; flags `ForPastors`, `ForReligious` replace the legacy per-type exclusion of positions 1, 2 and 13), `dbo.FormationStage` (`IsForWomen` replaces the legacy `IsNun`). The legacy values were not readable (no access to the legacy database), so the seed is a default set (8 levels, 28 programs, 18 designations, 16 stages); the owner confirms or edits it in a later script.

**Tables (scripts 080 to 082, applied twice to the local copy).**

| Script | Objects |
|---|---|
| 080 | `Diocese.Institute`, `Diocese.usp_Institute_Manage` (item 4.8) |
| 081 | `dbo.EducationLevel`, `dbo.EducationProgram`, `dbo.Designation`, `dbo.FormationStage` + seed |
| 082 | `Diocese.Person` (one row per person: profile, contact e-mail, addresses, photo and signature file names, `IsDeleted`), `Diocese.PersonSacrament` (five sacrament blocks as columns), `Diocese.PersonEducation`, `Diocese.PersonFormation`, `dbo.PriestHistory` (Q4; one open posting per person) |

Account columns map onto `dbo.UserDetails`: sign-in access = `HasDiocesePortalAccess`, locked out = `IsLocked`, disabled = `IsActive = 0`, role = `PrimaryRoleId` (+ `dbo.UserRole`). The legacy `Diocese.PriestHolyOrderDetailsXrefId` was never filled by any page and is dropped. `ParishClergy` (existing) keeps the associate and assistant pastor links, `dbo.Parish.PastorId` the pastor; `dbo.PriestHistory` is written by the pastor save and by the transfer.

**Procedures to write (scripts 083 onward, one per feature, ActionIds from `DefaultNumber` in order):** `Diocese.usp_Person_Manage` (insert, update, delete, get with its education / formation / history result sets, paged list by role type, form lists, promote, photo and signature file names), `Diocese.usp_PastorTransfer_Manage` (list pastors with their current parish, transfer, history). Education and formation rows travel as JSON arrays (`OPENJSON`), never as comma-joined strings. The save is one transaction.

**Order of work.** 4.8 Institutes (script 080) -> 3.1 / 3.2 Pastors (add, edit, list, delete, photo, signature, education, formation, sacraments, history read-only) -> 3.3 to 3.5 Religious Men, Religious Women, Seminarians (one module with a type) and promote -> 3.6 Pastor Transfer -> `e2e-phase3.ps1`, TEST.md, SUMMARY.md.
### 2.3 Reconciliation with branch origin/rea_diocese (2026-11-14)

Found while applying the scripts to the shared development database: the remote branch `origin/rea_diocese` has two commits this branch does not ("Phase 4 completed", "Phase 7 completed", 919 changed files, Parish Portal work). They already contain, in the shared DPCommon library and the Diocese and Parish services, **Diocese items 3.3 Religious Men, 3.4 Religious Women and 3.5 Seminarians (Tested 2026-11-12)** on `dbo.ReligiousPerson` and `dbo.usp_ReligiousPerson_Manage`, and the four lookups `dbo.Designation`, `dbo.FormationStage`, `dbo.EducationLevel`, `dbo.EducationProgram` re-seeded with the legacy ids. Those scripts (their 071 and 072) are already applied to the shared database. Decisions (taken without merging, because this working tree has about 110 uncommitted files and a merge is the owner's call):

- Items 3.3, 3.4, 3.5 are **not rebuilt here**: they stay with the remote branch (rows to be set from its MAPPING when the branches are merged). The religious-man-to-pastor promotion (legacy `PromoteReligiousMenAsPastor`) is **deferred**: those people are `dbo.ReligiousPerson` rows, not `dbo.UserDetails` accounts, so promotion needs the owner's rule (create a pastor account from the person).
- The four lookups are the teammate's tables, unchanged. Script 081 of this branch is a guarded copy of their 071 so a database built from this branch alone has them; my own wider seed was dropped before it reached the shared database. A program is asked for only above education level 3 (the legacy rule), pastors are offered every active designation except id 13.
- This phase keeps **3.1 and 3.2 Pastors** (`Diocese.Person`, `PersonSacrament`, `PersonEducation`, `PersonFormation`, `dbo.PriestHistory`, script 082, applied to the shared database; `Diocese.usp_Person_Manage`, script 083, pastors only), **3.6 Pastor Transfer** and **4.8 Institutes** (script 080). Pastors must be `dbo.UserDetails` accounts because `dbo.Parish.PastorId` references them.
- **Script numbers collide at merge**: the remote branch uses 067 to 088 for different Parish scripts (the same numbers as this branch's 067 to 083). Both branches' scripts are guarded and apply by object name, so the shared database works; at merge this branch's scripts are renumbered after 088 and the README and the notes are updated (owner decision pending).
- Staff (3.7 to 3.9) may overlap the remote `070_Parish_Staff.sql`: checked at phase 4.
## 3. Optimisations

The legacy `Priest` controller was anonymous (README section 3) and took the diocese and user ids from the browser; the new lists are paged, sorted and searched in SQL, scoped to the diocese, and never return a password. One transaction per save instead of 12 unrelated writes.

## 4. Work breakdown

Institutes (4.8), done 2026-11-14: [x] database (script 080: `Diocese.Institute`, `Diocese.usp_Institute_Manage`), [x] backend (`InstituteController` 5 endpoints on feature 12, service, repository, validators, messages; the list row and the edit row are two classes, see the log of 2026-11-14), [x] tests (API +45, Application +26), [x] frontend (`modules/institutes`: list, add and edit form pages; `npm run check` passes), [x] `e2e-phase3-institute.ps1` (36 on a local copy, 37 on the shared development database), [x] notes in both places, MAPPING row 4.8, TEST.md. Left for the member link: the delete guard (-4 in use).

- [ ] Analyse again only what changed (inventory `B_members.md` sections for Priest, 2026-11-09 is current); answer Q3, Q4, Q8
- [x] Database: scripts 080 (Institute), 081 (the shared lookups, a copy of the Parish Portal script), 082 (person tables and dbo.PriestHistory), 083 (pastors), 084 (transfer), 085 (photo and signature names), all applied twice to the local copy and to the shared development database; plan checks on 100,000 rows for both lists (role 35 and the religious people are on origin/rea_diocese)
- [x] Backend: Institutes, Pastors and Pastor Transfer done (`PastorTransferController` 3 endpoints, API 498 and Application 471 tests in all, build 0 / 0); the religious people are on origin/rea_diocese
- [x] Frontend: Institutes, Pastors and Pastor Transfer done, `npm run check` passes (2026-11-14)
- [ ] `e2e-phase3.ps1` direct and through the gateway, `TEST.md`, coverage check, `SUMMARY.md`
- [ ] Notes in both places (Diocese service notes + Platform), `MAPPING.md`, `Doc/`; close the Parish open item 10 if Q4 is accepted

## 5. Definition of done

Gates 1 to 8 for items 4.8, 3.1 to 3.6, 3.10.
