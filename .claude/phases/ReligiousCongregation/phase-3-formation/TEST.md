# Phase RC3 - tests

## Scope and environment

Database `optionccom_parish` (development), the Diocese API (localhost:5083, its own Development settings), app `diocese`. Test data is fictional, created and removed by the scripts. Run on 2026-11-19. The e2e runs set the sqlcmd variables in the environment of that run only (nothing written, nothing printed).

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors | Pass |
| `dotnet test CatholicConnect.slnx` | 16,439 passed | 16,508 passed, 0 failed (Diocese API 2,253 -> 2,309, DPCommon 332 -> 345; others unchanged, the religious person and priest tests included) | Pass |
| `db-test-301-formation.sql` | - | 12 / 12 assertions, the unknown-ActionId case, 15 printed lists as expected; run twice; 0 rows left | Pass |
| `db-plan-301-formation.sql` (100,000 members, 300,000 formation rows) | - | see T12 | Pass |
| `e2e-rc3.ps1` | - | 15 / 15, 0 rows left | Pass |
| `e2e-rc2.ps1` (regression) | 26 / 26 | 26 / 26 | Pass |
| `npm run check` in `diocese` | - | tsc, ESLint 0 warnings, build (Vite chunk-size notice only) | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 300 and 301 applied twice | no error, no duplicate | exit 0 on every run; 17 stages | Pass | LOG |
| T2 | Yes | Stages | 15 to 17 seeded for men; 1 to 14 unchanged | 3 rows, 14 rows | as expected | Pass | db S1 to S3 |
| T3 | Yes | Stages | The person forms: Religious Men and Seminarians offer 15 to 17, Religious Women not; a seminarian save with 15 and 17 is stored, with a women's stage refused (-11) | as designed | as expected | Pass | db P1 to P4; e2e T2a; validator tests (stages 15 to 17 pass) |
| T4 | Yes | Formation list | Rule: temporary professed brother, seminarian, In Formation member with a perpetual date, member without a stage listed; perpetually professed (date or stage 16), ordained, retired, pastor, unlinked left out | as designed | as expected | Pass | db F1, F9; e2e T3a |
| T5 | Yes | Formation list | Current stage = latest row by date (not SortOrder), Since, kind, profession dates | as designed | as expected (B: Diaconate since 2024-02-01 after the save) | Pass | db F1; e2e T3b |
| T6 | Yes | Formation list | Stage filter, search, sort since / stage, paging; women list | as designed | as expected | Pass | db F2 to F6; e2e T3c, T3d |
| T7 | Yes | Formation list | Another type or diocese: empty page; stage 0 or no presence: 400 | as designed | as expected | Pass | db F7, F8; e2e T3e, T3f; validator tests |
| T8 | Yes | History | Religious person rows in date order; pastor rows from `Diocese.PersonFormation`; another type, diocese or an unlinked member: not found (404) | as designed | as expected | Pass | db H1 to H6; e2e T4a to T4c; service tests |
| T9 | Yes | Stage options | Men 1 to 7 and 15 to 17; Women 8 to 14 | as designed | as expected | Pass | db O1 to O5; e2e T1a, T1b |
| T10 | Yes | Security | Anonymous 401; no right on 72 403; Read Only reads; MVC discovery, real filter and AuthenticationService over the 14 derived controllers | as designed | as expected | Pass | e2e T5a, T5b; `CongregationAccessTests` |
| T11 | Yes | Frontend | `npm run check` in `diocese` | pass | pass | Pass | command |
| T12 | Yes | Performance | Formation list and history plans at 100,000 members | seeks | see the table below | Pass | db-plan |
| T13 | Yes | Unit | Every new service outcome, validator rule, controller action, registration | covered | DPCommon +13, Diocese API +56 | Pass | test projects |
| T14 | No | Browser | Owner click-through: Formation tab on both menus (Stage filter, View), Formation tab of Member Details (Edit opens the person form), the new stages on the person forms | as designed | - | Not Run | owner |

### T12 plan check (`db-plan-301-formation.sql`: 10 dioceses x 10,000 religious men, 100 presences per diocese, 100 members per presence (statuses 1 to 5), 3 formation rows per person)

| Call | Logical reads | Plan |
|---|---|---|
| Formation list, default sort (40 Active / In Formation of 100 members) | Member 4 + 120 + 30, ReligiousPerson 131, ReligiousPersonFormation 480 (40 seeks), Sacrament 80, FormationStage 80 | seek on `IX_CongregationMember_List` (PresenceId, MemberStatus IN (1, 2)); PK seeks; `IX_ReligiousPersonFormation_PersonId` seek + key lookups per member |
| Formation list, stage filter, sort since descending | same as above | same |
| Formation list, name search | ReligiousPersonFormation 48, ReligiousPerson 131 | the search is applied on the PK-read person rows of the presence |
| Member history | Member 3, ReligiousPersonFormation 12 | PK seek; index seek, 3 rows |
| Stage options | FormationStage 2 | scan of the 17-row lookup |

The cost grows with the size of one presence, not with the table. An index `(PersonId, DateFrom) INCLUDE (FormationStageId, DateTo, SortOrder)` on `dbo.ReligiousPersonFormation` would remove the key lookups (about 360 reads per page); not needed at this volume (open item).

## Coverage check

Every endpoint of PHASE.md 2.4 has e2e cases and controller tests for both types (T6 to T10); every procedure action has database cases (db-test-301); the seed and its readers (religious person options and save) have database, e2e and validator cases (T2, T3).

Self-review (`legacy-migration/references/gates.md` section 11):
1. Endpoints: 6 Diocese routes = PHASE.md 2.4 (3 actions x 2 menus); RC11 held (MVC discovery proves feature and route of the derived controllers). The design named only `GetFormation`; `GetMemberFormation` and `GetFormationStageOptions` added (logged).
2. Procedures: `usp_CongregationFormation_Manage` 1 to 3 (named `_Manage`, not `_Get`: three actions), `DefaultNumber` in C#, unknown ActionId throws; no applied script edited; no existing procedure changed.
3. Pages and routes: Formation tab in `DETAIL_TABS` (after Members) and in `MEMBER_TABS`; no new route.
4. Fields and validations: the stage filter (> 0) and the presence (required) in FluentValidation; the shared paging rules.
5. Grids: Formation paged, sorted and searched in SQL; the history is small and read whole.
6. Messages: no new user message (the standard read texts); three new log texts in `DPCommonLogMessages`.
7. Permissions: features 71 / 72 per derived controller; Deny, Read Only, no user tested at unit level and end to end. The Edit link opens the person page, which checks its own feature (14, 15, 16, 43).
8. Side effects: none (read only).
9. Quality: build 0 warnings; XML comments on every member, no `inheritdoc`; controller actions one return line; try/catch only in the service; names in `Params` / `StoredProcedure`; no inline SQL; `BaseController` untouched; no shared `src/app` file changed.
10. Docs: notes in both places (Diocese, Parish, Platform), `2.Script/README.md`, the module README. No secret in a changed file.

## Defects found

- None in the code. The first build stopped on IDE0031 (a null check in the new repository; simplified to `member?.Stages = ...`).

## Result

Pass: T1 to T13 (every Required case). T14 (owner click-through) is Not Run and is the only open case.
