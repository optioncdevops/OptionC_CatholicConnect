# Phase RC4 - tests

## Scope and environment

Database `optionccom_parish` (development), the Diocese API (localhost:5083, its own Development settings), app `diocese`. Test data is fictional, created and removed by the scripts. Run on 2026-11-20. The e2e runs set the sqlcmd variables in the environment of that run only (nothing written, nothing printed).

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors | Pass |
| `dotnet test CatholicConnect.slnx` | 16,508 passed | 16,804 passed, 0 failed (Diocese API 2,309 -> 2,527, DPCommon 345 -> 423; others unchanged) | Pass |
| `db-test-302-assignment-absence.sql` | - | 88 / 88 assertions, the two unknown-ActionId cases, 25 printed lists as expected; run twice (the second after script 307); 0 rows left | Pass |
| `db-plan-302-assignment-absence.sql` (100,000 members, 200,000 assignments, 200,000 absences, 10,000 houses) | - | see T15 | Pass |
| `e2e-rc4.ps1` | - | 29 / 29, 0 rows left | Pass |
| `e2e-rc1.ps1`, `e2e-rc2.ps1`, `e2e-rc3.ps1` (regression) | 44, 26, 15 | 44 / 44, 26 / 26, 15 / 15 | Pass |
| `npm run check` in `diocese` | - | tsc, ESLint 0 warnings, build (Vite chunk-size notice only) | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 302 to 307 applied twice | no error, no duplicate | exit 0 on every run; 19 roles, 8 purposes | Pass | LOG; db L1 to L4 |
| T2 | Yes | DB | Constraints: target of the kind, temporary without expected end, end before start, one current residence, absence return before start | 547 / 2601 | as expected | Pass | db C1 to C5 |
| T3 | Yes | Assignment | Insert of every kind (1, 3, 4, 5, 6); a second residence -98; a house of another presence, an institution / parish of another diocese, an unknown country, a column of another kind -5; a ministry role on a residence and a house role on a ministry, Other without note -6; dates -7; kind 2 -9; member of another type or diocese 0 | as designed | as expected | Pass | db A1 to A22; e2e T2; service tests |
| T4 | Yes | Assignment | Update (kind change, residence move, second residence -98, other type 0), end (-7, today, -97, other diocese 0), get (names, detail, derived status 1 to 4), delete | as designed | as expected | Pass | db U1 to U6, E1 to E5, G1 to G7, D1, D2; e2e T3b, T4, T7a |
| T5 | Yes | Assignment | List by presence and by member; filters kind, Current, Ending In 30 Days, Overdue, Ended; search; sort; another diocese / type empty; presence and member together 400 | as designed | as expected | Pass | db AL1 to AL7; e2e T3a, T3c; validator tests |
| T6 | Yes | Assignment | Target options: houses of the presence, institutions and parishes of the diocese by prefix, roles of the kind, countries for kind 6; kind 9 400 | as designed | as expected | Pass | db AO1 to AO4; e2e T1 |
| T7 | Yes | Absence | Insert (abroad, planned, past with return); overlap -98 (two cases); country -5; purpose -6; dates -7; other type 0 | as designed | as expected | Pass | db B1 to B12; e2e T6b, T6g |
| T8 | Yes | Absence | Record return (-7, overlap -98, 1, -97, other diocese 0), update (overlap -98, 1, other type 0), get (status Planned / Away / Overdue / Returned, abroad), delete | as designed | as expected | Pass | db R1 to R5, U7 to U9, G8 to G12; e2e T6e, T6f, T6h |
| T9 | Yes | Absence | List filters Planned, Away Now (Away + Overdue), Overdue, Returned; by member; search; another diocese empty; options (8 purposes, countries, diocese country) | as designed | as expected | Pass | db BL1 to BL3; e2e T6a, T6c |
| T10 | Yes | House guard | Delete refused (-4 / 409) with current residents, allowed with ended residences only; Local Superior and Residents in the list | as designed | as expected | Pass | db H1 to H3, HL1, HL2; e2e T5b, T5c; service test |
| T11 | Yes | Members | House, House Role, Away columns; House filter and sort; the unlink ends the open assignments today and leaves the absence and the other members' assignments | as designed | as expected | Pass | db ML1, ML2, M1 to M7; e2e T5a, T6d, T7b |
| T12 | Yes | Presence | AwayNowCount in the list and the get (Away and Overdue members; returned not counted) | as designed | as expected | Pass | db P1, P2, PL1; e2e T6d |
| T13 | Yes | Security | Anonymous 401; no right on 72 403; Read Only reads, cannot write; MVC discovery, real filter and AuthenticationService over the 18 derived controllers | as designed | as expected | Pass | e2e T8; `CongregationAccessTests` |
| T14 | Yes | Frontend | `npm run check` in `diocese` | pass | pass | Pass | command |
| T15 | Yes | Performance | List, get, options, overlap and guard plans at 100,000 members | seeks | see the table below | Pass | db-plan |
| T16 | Yes | Unit | Every new service outcome, validator rule, controller action, registration | covered | DPCommon +78, Diocese API +218 | Pass | test projects |
| T17 | No | Browser | Owner click-through: Assignments and Away & Abroad tabs on both menus and on Member Details (dialogs, End Assignment, Record Return, filters, chips), Members tab columns and House filter, Houses Local Superior / Residents, Away Now | as designed | - | Not Run | owner |

### T15 plan check (`db-plan-302-assignment-absence.sql`: 10 dioceses x 10,000 religious men, 100 presences per diocese, 100 members per presence, 10 houses per presence, per member one residence and one parish ministry and two absences)

| Call | Logical reads | Plan |
|---|---|---|
| Q1 assignment list of a presence, default sort (v1, script 303) | House 127 (clustered index scan), Assignment 968 + 600, ReligiousPerson 621 | the house names were joined for all 200 rows: a scan of every house of every diocese |
| Q1 the same with v2 (script 307) | Assignment 967 (100 seeks on `IX_CongregationAssignment_MemberId`) + 600 key lookups, ReligiousPerson 621 (PK seeks), House 15 and Parish 15 (page rows only) | seeks only; `Parish.Institution` shows a 31-read scan: the table is empty on the development database (0 rows), the optimizer scans an empty table |
| Q2 Ending In 30 Days, sort expectedEndDate | Assignment 367 + 21, member 2 | seeks |
| Q3 list of one member / Q4 get | Assignment 9 to 15, member 3 | seeks |
| Q5 target options kind 4 | Parish 7 | seek on the parishes of the diocese |
| Q6 absence list, Away Now | Absence 415 (100 seeks) + 60 | seeks |
| Q7 absence insert (overlap check) | Absence 3 + 16 | seek |
| Q8 member list v4, House filter | Assignment 646 (residence seeks), Absence 30, member 2 + 60 | seeks |
| Q9 house list v2 | Member 303, Assignment 370 (`IX_CongregationAssignment_HouseId`) | seeks |
| Q10 house delete refusal | Assignment 6 | seek |
| Q11 presence list v4 (10 rows) | Absence 3,225 (one seek on `IX_CongregationAbsence_Open` per member of the 10 presences) | seeks; grows with the members of the page's presences, not with the table |
| Q12 member unlink v4 | Assignment 37 | seek |

## Coverage check

Every endpoint of PHASE.md 2.3 has e2e cases and controller tests for both types; every procedure action has database cases (db-test-302); the changed actions of the house, member and presence procedures have database and e2e cases.

Self-review (`legacy-migration/references/gates.md` section 11):
1. Endpoints: 28 Diocese routes = PHASE.md 2.3 (14 actions x 2 menus); RC11 held (MVC discovery proves the feature and route of the derived controllers). `GetAbsenceOptions` added to the design (logged).
2. Procedures: two new procedures with 7 actions each, `DefaultNumber` in C#, unknown ActionId throws; no applied script edited (the plan-check fix is the new script 307; the house, member and presence changes are new versions 304 to 306).
3. Pages and routes: Assignments and Away & Abroad in `DETAIL_TABS` (after Formation) and `MEMBER_TABS`; no new route.
4. Fields and validations: FluentValidation for every form and query (kind targets, role note, temporary rules, dates not in the future for end and return, presence xor member); the zod schemas mirror them.
5. Grids: every list paged, sorted and searched in SQL; member pickers in the dialogs searched on the server (20 rows).
6. Messages: 37 new Title Case messages and 14 log texts in the DPCommon catalogs; the frontend shows the API message unchanged.
7. Permissions: features 71 / 72 per derived controller; Deny, Read Only, no user tested at unit level and end to end.
8. Side effects: the member unlink ends open assignments (tested); the house delete guard (tested); nothing else.
9. Quality: build 0 warnings; XML comments on every member, no `inheritdoc`; controller actions one return line; try/catch only in the services; names in `Params` / `StoredProcedure`; no inline SQL; `BaseController` untouched; no shared `src/app` file changed.
10. Docs: notes in both places (Diocese, Parish, Platform), `2.Script/README.md`, the module README. No secret in a changed file.

## Defects found

- Script 303 (assignment list v1) scanned `dbo.CongregationHouse` at volume: fixed by script 307 (v2).
- Build: IDE0072 (populate switch) in the assignment service and IDE0048 (parentheses) in the query validators, fixed; three duplicate message constants (already in the catalog) removed.
- e2e: a first run failed on the script's own setup query (ORDER BY inside a UNION member); fixed in the script.

## Result

Pass: T1 to T16 (every Required case). T17 (owner click-through) is Not Run and is the only open case.
