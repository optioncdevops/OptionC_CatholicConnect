# Phase RC7 - tests

## Scope and environment

Database `optionccom_parish` (development); the Diocese API on http://localhost:5093, the ParishAcutis API on http://localhost:5091 (e2e-rc6 only) and the Parish API on http://localhost:5097 (e2e-rc5 only), each with `ASPNETCORE_URLS` and the connection string set in the run's environment only (RC8 and RC9 ran in parallel on their own ports). App `congregation`. Test data is fictional, created and removed by the scripts. Database steps run on 2026-11-20 (21:45 to 22:20) in the worktree `D:\Nelson\Official\wt-rc7`, before the announced server shutdown; build, unit tests and notes finished on 2026-11-23.

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors | Pass |
| `dotnet test CatholicConnect.slnx` | 16,966 passed (RC6 branch) | 17,196 tests in 16 assemblies, all passing (Diocese API 2,588 -> 2,708, Diocese Application 1,145 -> 1,187). In the full parallel run the timing test `ExcelListWriterTests.Build_TheLargestExport_OpensAndIsFast` (Unified, not touched by RC7) took 22 s and failed once; rerun alone, Unified 755 / 755 | Pass |
| `db-test-390-portal-members.sql` | - | 84 / 84 assertions, 7 unknown-ActionId cases, 6 printed lists and 3 printed Parish view / presence sets as expected; 0 rows left (run again after 404 and 405: 84 / 84) | Pass |
| `db-plan-390-portal-members.sql` (one congregation in 100 dioceses, 100,000 members, 1,000 houses, 100,000 residences, 20,000 open absences, 5,000 Pending kind 4 assignments, 100 works, 100 Pending parish links) | - | see T16; two fixes (404, 405) | Pass |
| `e2e-rc7.ps1` | - | 41 / 41 (run again after 405: 41 / 41), 0 rows left | Pass |
| `e2e-rc6.ps1` (regression, Diocese :5093, ParishAcutis :5091) | 58 | 58 / 58 | Pass |
| `e2e-rc4.ps1` (regression, presence v6) | 29 | 29 / 29 | Pass |
| `e2e-rc5.ps1` (regression, Parish view v3; Parish API :5097) | 21 | 21 / 21 | Pass |
| `npm ci` + `npm run check` in `congregation` | - | tsc, ESLint 0 warnings, build (Vite chunk-size notice only) | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 390 to 405 applied twice | no error | exit 0 on every run | Pass | LOG |
| T2 | Yes | DB | Approval CHECK: status 0 / 4 refused; existing rows NULL | 547, 0 | as expected | Pass | db C1 to C3 |
| T3 | Yes | Houses | Insert (in scope, other province 0, Local Superior 0, duplicate -99), update (own house by Local Superior, other house 0), delete (residents -4, Local Superior 0), other congregation 0 | as designed | as expected | Pass | db H1 to H11; e2e P1 to P3, L1 to L3, S4 |
| T4 | Yes | Members | Insert creates the person in the presence's diocese (role, country, e-mail) and the membership in one transaction; refusals leave no row (kind -6, dates -7, e-mail -9, scope 0); caller transaction kept | as designed | as expected | Pass | db M1 to M7, M6b to M6d; e2e P4 to P5b |
| T5 | Yes | Members | Update (person and membership; Local Superior: residents only; kind -6), get (scope, resident), list (whole scope, Local Superior) | as designed | as expected | Pass | db M8 to M16, L1, L2; e2e P6 to P8, L4, L5 |
| T6 | Yes | Transfer | Same person row gets the new diocese, membership the new presence, kinds 1 to 5 end on the date, kind 6 stays, one history row; refusals (Local Superior, other province, own presence, other congregation) | as designed | as expected | Pass | db T1 to T11; e2e P20 to P23 |
| T7 | Yes | Formation | Save new / edit row, stage of the type (-6), dates (-7), row of another person (0), delete in scope, stage options by type, list with diocese | as designed | as expected | Pass | db F1 to F8; e2e P9 to P11, L9 |
| T8 | Yes | Assignments | Kinds 3 to 5 Pending, others NULL; material change back to Pending (decision cleared), notes-only change keeps Approved, kind change to 6 clears; end / delete (Local Superior 0, -97); get with approval; target options | as designed | as expected | Pass | db A1 to A16; e2e P12 to P15, L6, L7 |
| T9 | Yes | Absences | Local Superior for a resident only; overlap -98; return; other province 0; options with the diocese country | as designed | as expected | Pass | db B1 to B5, L6; e2e P18, L8 |
| T10 | Yes | Works | Provincial insert / delete; Local Superior 0 (403 in the API); other congregation 0 | as designed | as expected | Pass | db W1 to W4; e2e P19, L6 |
| T11 | Yes | Parishes | Proposal Pending; same parish again -99; Entrusted on women -8; Local Superior 0 (403); list with approval | as designed | as expected | Pass | db P1 to P4, L4; e2e P16, P17, L6 |
| T12 | Yes | Current rule | Parish view: a Pending kind 4 row not listed, listed after approval; presence ParishCount without the Pending link | as designed | as expected | Pass | db V1 to V3 (printed); e2e-rc5 21 / 21 |
| T13 | Yes | Security | Staff token and anonymous 401 on the portal; another congregation / province / house 404; Local Superior 403 on every Provincial-only action (before validation); only the portal controllers name the Congregation scheme | as designed | as expected | Pass | e2e S1 to S4, L2, L6; `PortalScreenControllerTests`, `CongregationPortalSecurityTests` |
| T14 | Yes | Unit | Every new service outcome and message, 401 without a call for staff / anonymous, 500 on failure, 404 gets; every controller action's verb, name, binding, access attribute and service call; requests carry no scope | covered | Diocese API +120, Diocese Application +42 | Pass | test projects |
| T15 | Yes | Frontend | `npm run check` in `congregation` | pass | pass | Pass | command |
| T16 | Yes | Performance | Plans at 100,000 members | seeks; bounded reads | see below | Pass | db-plan |
| T17 | Yes | Build | build 0 / 0, every test passes | pass | pass | Pass | commands |
| T18 | Yes | Regression | e2e-rc6, e2e-rc4, e2e-rc5 | unchanged | 58 / 58, 29 / 29, 21 / 21 | Pass | runs |
| T19 | Yes | Docs | Notes in both places, phase files | updated | updated | Pass | diff |
| T20 | No | Browser | Owner click-through of the `congregation` app against the RC6 / RC7 endpoints | as designed | - | Not Run | owner |

T16 measured (logical reads, elapsed on the shared development server, after 404 / 405): house list of the whole congregation 7,000 / 0.2 to 2.4 s (1,000 houses, resident counts for the page); house get 23; member list of the whole congregation (100,000) about 18,500 / 2.2 s; member list of one presence about 7,200 / 0.2 s; Local Superior's residents about 3,500 / 0.3 s; name search of the whole congregation about 6,000 / 0.7 s; member get 50 (6,768 before 404 / 405); transfer history 11; formation list of a province (50,000) about 380,000 / 2 s (one formation and one sacrament seek per Active member not perpetually professed: the RC3 rule, open item 14), of one presence about 3,000 / 0.1 s; Pending assignments (5,000 of 105,000) about 48,600 / 0.6 s (names of every Pending row before paging); assignments of a presence about 8,300 / 0.4 s, of a member 53; Away Now of the whole congregation (20,000) about 66,000 / 1.1 s, absences of a presence about 3,800 / 0.2 s; works 700; Pending parish links 900; Parish view v3 actions 1 and 2 about 900 / 0.2 s; Diocese presence get v6 241. The whole-scope lists read every row of the scope before sorting (PHASES.md open item 26); accepted for RC7.
