# Phase RC2 - tests

## Scope and environment

Database `optionccom_parish` (development), the Diocese API (localhost:5083, its own Development settings), apps `diocese` and `parish`. Test data is fictional, created and removed by the scripts. Run on 2026-11-19. The e2e runs set the sqlcmd variables in the environment of that run only (nothing written, nothing printed).

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors | Pass |
| `dotnet test CatholicConnect.slnx` | 16,303 passed | 16,439 passed, 0 failed (Diocese API 2,156 -> 2,253, Diocese Application 1,091 -> 1,092, DPCommon 294 -> 332; others unchanged) | Pass |
| `db-test-471-member.sql` | - | 55 / 55 assertions, the unknown-ActionId case, 11 printed lists as expected; run twice (after 476 and again after 478); 0 rows left | Pass |
| `db-plan-471-member.sql` (100,000 people and members) | - | see T16 | Pass |
| `e2e-rc2.ps1` | - | 26 / 26, 0 rows left | Pass |
| `e2e-rc1.ps1` (regression) | 44 / 44 | 44 / 44 (T4b expected text updated to the new in-use message) | Pass |
| `npm run check` in `diocese` and `parish` | - | tsc, ESLint 0 warnings, build (Vite chunk-size notice only) | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 471 to 478 applied twice | no error, no duplicate | exit 0 on every run | Pass | LOG |
| T2 | Yes | DB | Table rules: exactly one person, status 1 to 7, dates in order, one live congregation per person | 547, 547, 547, 2601 | as expected | Pass | db C1 to C4 |
| T3 | Yes | Members | Add a religious man, a seminarian, a pastor (Men), a sister (Women) | 201 "Saved Successfully." | as expected | Pass | e2e T2a, T2b; db M1 to M4, M19 |
| T4 | Yes | Members | Type match (RC5): sister on Men, man or pastor on Women; person of another diocese, deleted, not a pastor; both / neither | 422 type; 422 not in diocese; 400 / -5 | as expected; the Women pastor refused by the service before the database | Pass | e2e T2d, T2e, T2f; db M7 to M14; service tests |
| T5 | Yes | Members | Already a member of any congregation; dates out of order; status 9 | 409; 400; 400 | as expected | Pass | e2e T2c, T2f; db M5, M6, M15, M16; validator tests |
| T6 | Yes | Members | List: kinds (Priest by ordination date or pastor, Brother, Seminarian, Sister), default name sort, status filter, name search, sort, page | as designed | as expected | Pass | e2e T3a, T3b; db R1 to R5 |
| T7 | Yes | Members | Get: person summary and congregation; update; update dates out of order | 200; 200 "Updated Successfully."; 400 | as expected | Pass | e2e T3c, T3e, T3f; db M20 to M26 |
| T8 | Yes | Members | Another type or diocese: get, update, list, insert | 404 / empty page | as expected | Pass | e2e T2g, T3d, T3f, T6b; db M17, M18, M23, M24, M27, M28, M36 |
| T9 | Yes | Members | Person search: men = religious men, seminarians, pastors; women = religious women; members, other diocese, deleted, staff left out; an unlinked person is offered again; search > 100 | as designed; 400 | as expected | Pass | e2e T1a to T1c, T7a; db M37 to M39, M43 |
| T10 | Yes | Members | Delete (unlink); again; the unlinked person joins another congregation | 200 "Deleted Successfully."; 404; new id | as expected | Pass | e2e T7a; db M40 to M44 |
| T11 | Yes | Presence | MemberCount in list and details; delete refused with members (new text); released when the members are gone | 3; 409 "Houses, Members, Parishes Or Documents"; 200 | as expected | Pass | e2e T4a, T4b, T7b; db P1 to P6 |
| T12 | Yes | RC10 | Approve a request with a legacy institute: its pastors (same diocese, pastor roles) become active members of the new presence in the same transaction; a pastor already a member, a pastor of another diocese, a women's request, a request without an institute: nothing; the result row unchanged; approve again -97 | as designed | as expected; `Diocese.Person.InstituteId` kept | Pass | db R1 to R11 (rolled back) |
| T13 | Yes | Person lists | Congregation column: Religious Men, Seminarians, Religious Women (DPCommon, Diocese and Parish), Pastors (Diocese); none or status 6 = Diocesan | name and abbreviation; null | as expected | Pass | e2e T5a to T5c; db L1 to L4; service tests |
| T14 | Yes | Security | Anonymous 401; no right on 72 403; Read Only write 403; MVC discovery, real filter and AuthenticationService over the 12 derived controllers | as designed | as expected | Pass | e2e T6a, T6b; `CongregationAccessTests` |
| T15 | Yes | Frontend | `npm run check` in `diocese` and `parish` | pass | pass | Pass | command |
| T16 | Yes | Performance | List and search plans at 100,000 people and members | seeks | see the table below | Pass | db-plan |
| T17 | Yes | Unit | Every new service outcome, validator rule, controller action, the new columns | covered | DPCommon +38, Diocese API +97, Diocese Application +1 | Pass | test projects |
| T18 | Yes | Regression | ParishAcutis approve contract unchanged; RC1 e2e | no code change; 44 / 44 | as expected | Pass | `CongregationRequestApproveResult` unchanged; e2e-rc1 |
| T19 | No | Browser | Owner click-through: Members tab, Add Member, Member Details, Congregation column on the four lists, both menus | as designed | - | Not Run | owner |

### T16 plan check (`db-plan-471-member.sql`: 10 dioceses x 10,000 religious men, 100 presences per diocese, 100 members per presence; 100,000 people and 100,000 members)

| Call | Logical reads | Plan |
|---|---|---|
| Member list, default sort (100 members) | Member 30 + 300, ReligiousPerson 315 (PK) | seek on `IX_CongregationMember_List`, PK seeks per member |
| Member list, status filter, sort entryDate desc | Member 60, ReligiousPerson 68 | seek on `(PresenceId, MemberStatus)` |
| Member list, name search | Member 30, ReligiousPerson 315 | seek on the presence, filter of 100 rows |
| Person search (action 6), version 1 / 2 | ReligiousPerson 3,348 | clustered scan (fixed by 477 / 478) |
| Person search, version 3 (script 478) | ReligiousPerson 89, Member 225, UserDetails 16 | seek on `IX_ReligiousPerson_Diocese`; the anti-join reads the member key index (225 pages at 100,000 members) |
| Religious Men list with Congregation | Member 30 (10 seeks), Presence 30, Congregation 30 | version 1 plan plus one seek per page row |
| Presence list with MemberCount (100 presences) | Member 24 | one seek per page row |
| Presence delete refused | Member 2 | seek |
| Pastors list with Congregation | UserDetails 16 | version 1 plan |

Elapsed times on the shared server varied between runs (the same call took 0.3 s in one run and 1 to 6 s in another, with the same reads); the reads are the measure recorded here.

## Coverage check

Every endpoint of PHASE.md 2.3 has e2e cases and controller tests for both types (T3 to T10, T14); every procedure action has database cases (db-test-471); the presence v3 (T11), request v3 (T12) and person list v2 changes (T13) have database and e2e cases.

Self-review (`legacy-migration/references/gates.md` section 11):
1. Endpoints: 12 Diocese routes = PHASE.md 2.3 (6 actions x 2 menus); RC11 held (MVC discovery proves feature and route of the derived controllers).
2. Procedures: member 1 to 6 (versions 472, 477, 478), presence v3, request v3, religious person v2, pastor v2; ActionIds in order, `DefaultNumber` in C#, unknown ActionId throws; applied procedures never edited (each change a new script; the live text of the four changed procedures was compared with their scripts first).
3. Pages and routes: Members tab in `DETAIL_TABS`; `/religious-{men|women}-congregation-member` with `MEMBER_TABS` (Details; RC3 / RC4 append).
4. Fields and validations: FluentValidation (authoritative) and the zod schemas use the same texts and limits (notes 2000, status 1 to 7, the three date orders, dates not in the future).
5. Grids: Members (name, kind, status, entryDate, firstProfessionDate, perpetualProfessionDate; status filter) paged, sorted and searched in SQL; person search on the server, max 20.
6. Messages: every new text is a `DPCommonMessages` constant in Title Case; toasts show the API message.
7. Permissions: features 71 / 72 per derived controller; Deny, Read Only, no user tested at unit level and end to end.
8. Side effects: none (no file, no mail); the approval inserts members inside its own transaction.
9. Quality: build 0 warnings; XML comments on every member, no `inheritdoc`; controller actions one return line; try/catch only in the service; names in `Params` / `StoredProcedure`; no inline SQL; `BaseController` untouched; no shared `src/app` file changed.
10. Docs: notes in both places (Diocese, Parish, ParishAcutis, Platform), `2.Script/README.md`, the module README where the build differs, MAPPING row 4.8. No secret in a changed file.

## Defects found

- The person search of procedure version 1 scanned `dbo.ReligiousPerson` (plan check); fixed by scripts 477 and 478 (logged).
- Test-data mistakes in the first db-test runs (role 2, INSERT ... EXEC of two result sets, XACT_ABORT around constraint cases, C1 hitting the unique index); fixed in the test.

## Result

Pass: T1 to T18 (every Required case). T19 (owner click-through) is Not Run and is the only open case.
