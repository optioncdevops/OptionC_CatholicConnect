# Phase RC5 - Works and the Parish view

State: **Closed** 2026-11-20 (the owner click-through T16 is the owner's review) | Depends on: RC1 (parish links, houses), RC4 (assignments, open item 15) | Legacy pages: none (new module) | New objects: 2 tables (1 lookup), 1 foreign key, 2 procedures (one with a second version), new versions of 2 applied procedures, 1 Parish menu row with its rights, 12 Diocese routes (6 actions x 2 menus), 3 Parish routes, 1 tab in `diocese`, 1 page in `parish`

Built in the git worktree `D:\Nelson\Official\wt-rc5` (branch `rc5-works`) while RC6 was built in parallel in another worktree; script numbers 330 to 349 were reserved for RC5 (RC6: 350 to 369).

Design reference: `Doc/Migration/ReligiousCongregation/README.md` decisions RC7, RC12, RC13; sections 5.1 (`CongregationWorkType`), 5.3 (`CongregationWork`), 5.4, 6.2, 6.3, 7.1, 7.3; PHASES.md open item 15.

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC5.1 | Works tab of Congregation Details (Active and Type filters; Add / Edit with server-searched parish and parish institution; Delete) | `{Men|Women}CongregationWork/GetWorks`, `GetWork`, `GetWorkOptions`, `SaveWork`, `UpdateWork`, `DeleteWork` | `dbo.CongregationWorkType` (11 rows), `dbo.CongregationWork` (330), `dbo.usp_CongregationWork_Manage` (331) | Built |
| RC5.2 | Assignment dialog: Congregation Work offered (server-searched work select) | `GetTargetOptions` kind 2, `SaveAssignment` / `UpdateAssignment` kind 2 (no more 422 before the database) | `FK_CongregationAssignment_CongregationWork` (330), assignment procedure v3 (333) | Built |
| RC5.3 | Profile tab: Works count; presence delete refused with works | `GetCongregation` (`WorkCount`), `DeleteCongregation` (409) | presence procedure v5 (332) | Built |
| RC5.4 | `parish` page `/religious-congregations`: Congregations (View dialog) and Religious Serving Here | `ParishCongregation/GetCongregations`, `GetReligiousServing`, `GetCongregation` | `dbo.usp_CongregationParishView_Get` (334, v2 336), `Parish.ModuleFeature` 113 + rights (335) | Built |

## 2. Design

### 2.1 Scripts

| Script | Content |
|---|---|
| `330_dbo_CongregationWork.sql` | lookup by `MERGE`; `dbo.CongregationWork` (`UX_CongregationWork_PresenceId_Name` filtered, `IX_CongregationWork_ParishId`, FKs to presence, type, parish, parish institution, state, country; `CK_CongregationWork_EndedOn`); `FK_CongregationAssignment_CongregationWork` WITH CHECK |
| `331_dbo_CongregationWork_Manage.sql` | the work procedure below |
| `332_dbo_CongregationPresence_Manage_V5.sql` | presence v5 from the live v4: delete -4 also with live works; `WorkCount` in the get |
| `333_dbo_CongregationAssignment_Manage_V3.sql` | assignment v3 from the live v2: only kind 2 changes (accepted, target check, names, target options) |
| `334_dbo_CongregationParishView_Get.sql` | the Parish read view below |
| `335_Parish_ModuleFeature_ReligiousCongregations.sql` | `Parish.ModuleFeature` 113 (next free id in the database; Kind 1, `/religious-congregations`, icon Church, SortOrder 12) and the rights of feature 100 copied per role and parish row, the way script 148 (`origin/rea_diocese`) seeded 111 and 112 |
| `336_dbo_CongregationParishView_Get_V2.sql` | found by the plan check: the name steps read by seeks (APPLY, loop joins) instead of scanning `Parish.Institution`, `dbo.Congregation`, `dbo.CongregationPresence` |

### 2.2 Procedures (ActionIds in order, no gap)

| Procedure | Actions and codes |
|---|---|
| `dbo.usp_CongregationWork_Manage` | 1 insert, 2 update, 3 delete (-4 with current kind 2 assignments of live members), 4 get, 5 list (`@PresenceId`, `@IsActive`, `@WorkTypeId`, search name prefix, sort name / type / parish / city / startedOn / active; `HeadName` = latest current kind 2 assignment with role 11 or 13), 6 options (work types; active works of every presence of the diocese, both types, by prefix, at most 20). Codes: 0 not found (other diocese / type), -5 parish or institution not of the diocese or institution of another parish, -6 type, -7 dates, -99 name. When only the institution is given, the parish is set to its parish |
| `dbo.usp_CongregationAssignment_Manage` v3 | kind 2: exactly `WorkId`, a live work of a live presence of the same diocese (either type), else -5; Ministry roles; target options of kind 2 = the works of the diocese (Detail = congregation abbreviation, else name); list / get `TargetName` = work name, `TargetDetail` = congregation |
| `dbo.usp_CongregationParishView_Get` | `@ActionId` 1 congregations related to the parish (open link, house or work in the parish; active presences of the token's diocese): link kind (Entrusted before Serves In), since, houses / works / serving here; type filter, search, sort name / type / link. 2 religious serving: current assignments of kind 4 to the parish, kind 3 to its institutions, kind 2 to works in the parish; search member / congregation, sort member / congregation / place / role / startDate / expectedEndDate; status 1 to 3. 3 one related congregation: profile, houses and works in the parish (no row when not related). A parish outside the token's diocese gets empty answers |

### 2.3 Endpoints

- Diocese API (`[Authorize]`, features 71 / 72 by the derived controller, RC11): `{Men|Women}CongregationWork` (6). Code in DPCommon; base and derived controllers and the two query validators in the Diocese API.
- Parish API: `ParishCongregationController` (`[FeatureAccess(ParishFeature.ReligiousCongregations)]` = 113, 3 GETs) over the DPCommon `CongregationParishViewService`; `CongregationParishViewQueryDTOValidator` in the Parish API.

### 2.4 Pages

- `diocese`: Works tab (`CongregationWorksTab.tsx`, `WorkFormModal.tsx`) between Away & Abroad and Parishes in `DETAIL_TABS`; Profile Works count; `ASSIGNMENT_KIND_FORM_OPTIONS` removed, kind 2 work select.
- `parish`: module `religious-congregations`, route `/religious-congregations`, read only, tabs Congregations (View dialog) and Religious Serving Here.

## 3. Optimisations

- The head and the counts are derived, never stored; computed for the page rows only.
- The Parish view starts from the parish's own index seeks (`IX_CongregationParish_ParishId`, `IX_CongregationHouse_ParishId`, `IX_CongregationWork_ParishId`, `IX_CongregationAssignment_ParishId` / `_ParishInstitutionId` / `_WorkId`) and reads every name by primary-key seeks (v2).

## 4. Work breakdown

1. [x] Scripts 330 to 336 applied twice to `optionccom_parish`
2. [x] `db-test-330-work-parish-view.sql` (48 / 48 + 22 printed lists), `db-plan-330-work-parish-view.sql` (100,000 works, 210,000 assignments)
3. [x] DPCommon: work and parish view services, repositories, DTOs, results, validators, enums, limits, messages; assignment refusal removed; `Params` moves
4. [x] Diocese API: base and derived controllers, query validators, Swagger docs, action names
5. [x] Parish API: `ParishCongregationController`, validator, Swagger docs, action names, `ParishFeature.ReligiousCongregations`
6. [x] Unit tests; `dotnet build --no-incremental` 0 warnings; `dotnet test` all pass
7. [x] `diocese` Works tab, assignment kind 2, Profile count; `parish` page; `npm run check` in both
8. [x] `e2e-rc5.ps1` (and `e2e-rc1.ps1` to `e2e-rc4.ps1` regression)
9. [x] Notes and documents (BUILD-BRIEF section 6)
10. [x] `TEST.md`, self-review; `SUMMARY.md` text in the build report

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to RC5: scripts applied twice and database-tested, list plans checked at 100,000 rows, build with 0 warnings, all tests pass, the end-to-end script passes, `npm run check` passes in `diocese` and `parish`, notes updated in both places, `TEST.md` without a Required case Fail or Not Run except the owner's browser case, `SUMMARY.md` text written.
