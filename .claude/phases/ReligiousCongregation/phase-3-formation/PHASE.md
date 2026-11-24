# Phase RC3 - Formation

State: **Closed** 2026-11-19 (the owner click-through T14 is the owner's review) | Depends on: RC2 (`dbo.CongregationMember`, Member Details with `MEMBER_TABS`, `DETAIL_TABS`) | Legacy pages: none (new module); reuses `dbo.ReligiousPersonFormation` and `dbo.FormationStage` (decision RC9) | New objects: 3 seed rows, 1 procedure, 6 Diocese routes (3 actions x 2 menus), 2 tabs in `diocese`

Design reference: `Doc/Migration/ReligiousCongregation/README.md` decision RC9; sections 5.1 (formation stages), 5.4 (`usp_CongregationFormation_Get`), 6.2, 7.1.

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC3.1 | the person forms (Religious Men, Seminarians, Pastors in `diocese`; Religious Men, Seminarians in `parish`) offer and accept the new stages | none (the existing options and saves read `dbo.FormationStage`) | `dbo.FormationStage` 15 Temporary Professed, 16 Perpetually Professed, 17 Diaconate (300) | Built |
| RC3.2 | Formation tab of Congregation Details (list, Stage filter, View) | `{Men|Women}CongregationFormation/GetFormation`, `GetFormationStageOptions` | `dbo.usp_CongregationFormation_Manage` actions 1, 3 (301) | Built |
| RC3.3 | Formation tab of Member Details (history read only, Edit opens the person form) | `GetMemberFormation` | action 2 (301) | Built |
| RC3.4 | religious seminarians in the men's formation list | (RC3.2) | (rule of action 1) | Built |

## 2. Design

### 2.1 Where the stage list is read (checked before the seed)

`dbo.usp_ReligiousPerson_Manage` action 6 offers `IsForWomen = 0` stages to types 8 and 35 and `IsForWomen = 1` to type 9; its save refuses a stage of the other kind (-11). `Diocese.usp_Person_Manage` offers and accepts `IsForWomen = 0`. No C# or TypeScript list, limit or whitelist of stage ids exists (`ReligiousFormationDTOValidator`, `PriestFormationDTOValidator`: `> 0` only; the dialogs show the API list). So the seed alone makes the stages appear and be accepted; nothing else changed. Side effect (accepted): the Pastors form also offers Temporary Professed / Perpetually Professed (a religious priest may be a pastor) and Diaconate.

### 2.2 Scripts

| Script | Content |
|---|---|
| `300_dbo_FormationStage_Men.sql` | MERGE of the three rows on the fixed ids (re-runnable) |
| `301_dbo_CongregationFormation_Manage.sql` | the procedure below |

### 2.3 Procedure `dbo.usp_CongregationFormation_Manage` (read only; ActionIds in order)

Named `_Manage` (three actions) instead of the design's `_Get`.
1 formation list of a presence (two result sets: page, total). **Rule:** live member, religious person (pastors not listed), status 2 In Formation, or status 1 Active and not perpetually professed (no `PerpetualProfessionDate` and current stage not 14 / 16) and not ordained (no `OrdinationDate`). Current stage = latest `dbo.ReligiousPersonFormation` row by `DateFrom`, `DateTo`, `SortOrder`, `Id`; Since = its `DateFrom`. Kind as RC2 (1 Priest, 2 Brother, 3 Seminarian, 4 Sister). Filter `@FormationStageId` (current stage); search first / last name prefix; sort name (default), kind, stage, since, entryDate, firstProfessionDate, perpetualProfessionDate; tie-breaker last, first name, id.
2 member history (two result sets always: member row (Id, ReligiousPersonId, UserId, MemberKind) or none; the formation rows in date order, from `Diocese.PersonFormation` for a pastor).
3 stage options of the type (Men `IsForWomen = 0`, Women `IsForWomen = 1`).
Scope: `@DioceseId` (token) and `@CongregationType` (controller); another diocese or type: empty page / no member row.

### 2.4 Endpoints (Diocese API, `[Authorize]`, features 71 / 72 by the derived controller, RC11)

`{Men|Women}CongregationFormation`: `GetFormation` (GET, paged, `CongregationFormationQueryDTO`), `GetMemberFormation` (GET `id`, 404 when not found), `GetFormationStageOptions` (GET). DPCommon: `ICongregationFormationService`, repository, DTO, results; Diocese API: `CongregationFormationControllerBase`, two sealed controllers, `CongregationFormationQueryDTOValidator`, Swagger docs, 3 `ApiActionName.Diocese` names.

### 2.5 Pages (`diocese`, module `congregations`)

- Congregation Details: tab **Formation** after Members in `DETAIL_TABS` (Member, Kind, Current Stage, Since, First Profession, Perpetual Profession; Stage filter; View opens Member Details).
- Member Details: tab **Formation** in `MEMBER_TABS` (Stage, Institution, Head Of Institution, Date From, Date To, Place; **Edit** opens `/edit-religious-man`, `/edit-seminarian`, `/edit-religious-woman` or `/edit-priest` with the id in `location.state`; that page checks its own right).

## 3. Optimisations

- No new table or column: the stages and the formation rows already exist (RC9); the current stage is derived on read and cannot go stale.
- The list reads only the Active / In Formation members of one presence through `IX_CongregationMember_List`, then one `TOP (1)` per member on `IX_ReligiousPersonFormation_PersonId` (plan check: about 750 reads per page of a 100-member presence at 100,000 members, all seeks).

## 4. Work breakdown

1. [x] Scripts 300, 301 applied twice to `optionccom_parish`
2. [x] `db-test-301-formation.sql`, `db-plan-301-formation.sql` (100,000 members, 300,000 formation rows)
3. [x] DPCommon: service, repository, DTO, results, registrations, log texts, `StoredProcedure` / `Params`
4. [x] Diocese API: base and derived controllers, query validator, Swagger docs, action names
5. [x] Unit tests; `dotnet build --no-incremental` 0 warnings; `dotnet test` all pass
6. [x] `diocese`: Formation tabs; `npm run check`
7. [x] `e2e-rc3.ps1` (and `e2e-rc2.ps1` regression)
8. [x] Notes and documents (BUILD-BRIEF section 6)
9. [x] `TEST.md`, self-review; `SUMMARY.md` text in the build report

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to RC3: scripts applied twice and database-tested, list plan checked at 100,000 rows, build with 0 warnings, all tests pass, the end-to-end script passes, `npm run check` passes in `diocese`, notes updated in both places, `TEST.md` without a Required case Fail or Not Run except the owner's browser case, `SUMMARY.md` text written.
