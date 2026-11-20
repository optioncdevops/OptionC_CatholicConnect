# Phase RC0 - tests

## Scope and environment

Database `optionccom_parish` (development), the ParishAcutis and Diocese APIs, apps `parish-acutis` and `diocese`. Test data is fictional, created and removed by the scripts. Part A (database, ParishAcutis, `parish-acutis`) and part B (DPCommon, Diocese API, `diocese`) were run on 2026-11-19. Part B ran the Diocese API (localhost:5083) and the ParishAcutis API (localhost:5081) with `ConnectionStrings__ConnString` set from the Diocese Development settings in the environment of that run only (no file changed, nothing printed).

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors (part A and again after part B) | Pass |
| `dotnet test CatholicConnect.slnx` | 15,450 passed, 0 failed (16 assemblies; ParishAcutis API 826, Application 439) | part A 15,696 passed; part B 15,881 passed, 0 failed (+185: Diocese API 1,857, DPCommon 171) | Pass |
| `db-test-142-congregation.sql` | - | 73 / 73 assertions, 4 / 4 unknown-ActionId cases, 13 printed reads as expected, 0 rows left | Pass |
| `db-plan-142-congregation.sql` (100,000 rows) | - | see T17 | Pass (with the noted sorts) |
| `e2e-rc0.ps1` (part A) | - | 31 / 31 | Pass |
| `e2e-rc0-diocese.ps1` (part B) | - | 30 / 30, 0 rows left | Pass |
| `npm run check` in `parish-acutis` | - | tsc, ESLint 0 warnings, build | Pass |
| `npm run check` in `diocese` | - | tsc, ESLint 0 warnings, build | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 142 to 146 applied twice | no error, no duplicate row | 142 to 148 each applied twice, exit 0; the second run of 145 / 146 changed 0 rows; 146 added 376 `Diocese.ModuleRight` rows (71, 72 x 188 live dioceses) and 2 default-right rows | Pass | LOG 2026-11-19 |
| T2 | Yes | Acutis | Add, edit, list (search, sort, type filter), delete a congregation | 200 with the catalog messages; list paged in SQL | 201 "Saved Successfully.", 200 "Updated Successfully.", list total 1 with the type filter and search; delete 200 "Deleted Successfully." with the logo file (db C19, service tests) | Pass | e2e T2a to T2e; db C1 to C20 |
| T3 | Yes | Acutis | Duplicate name in the same type | refused, duplicate message | 409 "A Congregation With This Name Already Exists." (the same name in the women type is accepted) | Pass | e2e T3, T2b; db C2, C3 |
| T4 | Yes | Acutis | Delete a congregation present in a diocese or with a province | refused, in-use message | 409 "This Congregation Is In Use And Cannot Be Deleted." for both | Pass | e2e T4a, T4b; db C17, C18 |
| T5 | Yes | Acutis | Women congregation with `IsClerical`; Diocesan right without a home diocese | refused by the validator | 400 with "Clerical Or Lay Applies Only To A Men's Congregation." and "Home Diocese Is Required For A Congregation Of Diocesan Right."; the CHECK also refuses IsClerical for women (db K1) | Pass | e2e T5a, T5b; validator tests |
| T6 | Yes | Acutis | Provinces add, edit, list, delete; duplicate name in a congregation | 200; duplicate refused | 201, 200, list 1, delete 200; duplicate 409 "A Province With This Name Already Exists In This Congregation."; a province a presence uses 409 (db P9) | Pass | e2e T6a to T6d; db P1 to P11 |
| T7 | Yes | Acutis | Logo upload PNG / JPEG under 1 MB, wrong type, too large, download, delete | stored server-named; wrong ones refused | PNG 200, stored as a 32-hex name; download image/png; GIF 400 "Logo Must Be A PNG Or JPEG Image."; 1 MB + 1 byte 400; remove 200 then 404 | Pass | e2e T7a to T7f; validator tests |
| T8 | Yes | Diocese | Send a request (Men menu); second pending request with the same name | 200; second refused | 201 "Request Sent Successfully." stored with the token's diocese, type 1, Pending; second 409 "A Request For This Congregation Is Already Pending."; empty name / ftp website 400 with the validator texts; a name already present 409 "Congregation Already Added To The Diocese."; listed on the Men menu only | Pass | e2e T8a to T8f; db R1, R2; service and validator tests |
| T9 | Yes | Diocese | Withdraw a pending request; withdraw an approved one | 200; second refused | 200 "Request Withdrawn Successfully."; again 409 "This Request Is No Longer Pending."; an approved one 409 | Pass | e2e T9a to T9c; db R5 to R8 |
| T10 | Yes | Acutis | Approve as new | master created, presence created for the requesting diocese, request Approved, in one transaction | 200 "Request Approved Successfully."; master, presence with the requested province and status 2 checked in the database; approve again 409; link to an existing one of the same type 200 with the presence | Pass | e2e T10a to T10e; db R9 to R15 |
| T11 | Yes | Acutis | Approve by linking an existing congregation of the other type | refused, no row changed | 422 "The Selected Congregation Is Of The Other Type."; request still pending, no presence | Pass | e2e T11; db R12, R12b |
| T12 | Yes | Acutis | Reject without a note; with a note | refused; 200, status Rejected | 400 "A Note Is Required To Reject A Request."; 200 "Request Rejected Successfully.", status 3 | Pass | e2e T12a, T12b; db R16 to R19 |
| T13 | Yes | Diocese | Add Congregation from the master; add it again; add one of the other type; province of another congregation | 200; the three others refused | 201 "Saved Successfully."; again 409 "Congregation Already Added To The Diocese."; a women master on the Men menu 422 "The Selected Congregation Is Not Available."; a province of another congregation 422; Arrived On in the future 400; the master search lists only the men masters not yet present; delete 200 and the row leaves the list | Pass | e2e T13a to T13j; db S1 to S5 |
| T14 | Yes | Diocese | Men endpoint reads or deletes a Women presence | not found | the Men menu deleting a women presence 404; withdrawing a Men request through the Women menu 404; each list shows only its type | Pass | e2e T14a, T14b; db S8, S11, L11 |
| T15 | Yes | Security | A diocese token reads or deletes another diocese's presence or request | not found | diocese B sees none of diocese A's requests or presences; with Read/Write it still gets 404 deleting A's presence or withdrawing A's request | Pass | e2e T15a to T15d; db S7, S12, R5, L9 |
| T16 | Yes | Security | Anonymous call; Diocese token on Acutis endpoints; role without the right; Read Only right on a write | 401; 401 or 403; 403; 403 | Acutis part: anonymous 401, role 2 without the rights 403 on both features and on Reject; unit level: the real `FeatureAccessFilter` over all 18 actions (Deny 403, Read Only reads but 403 on writes, no user 401). Diocese part: anonymous 401; no right on 72 403 on read and write; Read Only on 71 reads 200, write 403; a Diocese token on the Acutis API 403; unit level: MVC discovery of the four derived controllers (route, verb, feature 71 / 72 in the endpoint metadata) and the real filter and AuthenticationService on those descriptors (Deny 403, Read Only 403 on writes, no user 401) | Pass | e2e T16a to T16c, T16d1 to T16d4; ParishAcutis and Diocese `CongregationAccessTests` |
| T17 | Yes | Performance | List plans at 100,000 masters and presences | index seek, no large scan or key lookup | See the plan table below: every list action seeks, except the sorts noted | Pass (with notes) | db-plan |
| T18 | No | Browser | Owner click-through of the five Acutis pages and the two Diocese pages | as designed | - | Not Run | owner |

### T17 plan check (`db-plan-142-congregation.sql`, 100,000 masters, 100,000 presences in four dioceses of 25,000, 100,000 requests, 20,000 provinces; times include the forced recompile)

| Call | Logical reads (congregation tables) | Elapsed | Plan |
|---|---|---|---|
| P1 master list, men, name | 547 | 84 to 294 ms | ordered scan of `IX_Congregation_Name` stopping at the page (no sort) |
| P2 master list, search prefix | 74 | 60 ms | seeks |
| P3 master list, abbreviation, page 100 | 583 | 79 ms | ordered `IX_Congregation_Abbreviation`, 2,000 rows to the page |
| P4 master list, sort dioceses (after script 148) | 2,218 (was 106,495) | 422 ms (was 1,348) | one grouped count of the presences, sort of the filtered type; accepted for a rare admin sort |
| P5 master options | 11 | 16 ms | TOP over an ordered seek |
| P6 provinces of one congregation | 9 | 58 ms | seek |
| P7 Acutis requests, pending | 1,396 | 98 ms | the 2,000 pending rows of `UX_CongregationRequest_Pending` with a clustered read; acceptable (pending requests are few in practice) |
| P8 Acutis requests, all, pending first | 1,582 | 325 ms | scan of `IX_CongregationRequest_Status_RequestedAt` (100,000 rows) and a sort for the pending-first order; accepted: the request table holds hundreds of rows in practice; revisit if it grows |
| P9 diocese requests | 444 | 135 ms | seek on `IX_CongregationRequest_DioceseId_Status` |
| P10 presence list, a diocese of 25,000 presences | 2,972 | 252 ms | hash join with a scan of the men half of `dbo.Congregation` (the optimiser's choice for a diocese holding a quarter of the master) |
| P10b presence list, a realistic diocese of 300 presences | 1,858 | 66 ms | seeks, no scan |
| P11 presence master options (not yet present) | 912 | 361 ms | TOP over an ordered seek with a seek on `UX_CongregationPresence_DioceseId_CongregationId` |
| P12 request get with similar names | 517 | 318 ms | seeks |

## Coverage check

Every endpoint of PHASE.md section 2.3 has at least one case: Congregation (T2 to T5, T7), CongregationProvince (T6), CongregationRequest Acutis (T10 to T12), Diocese Congregation (T13, T14), Diocese Request (T8, T9), security (T15, T16). Part A covers all 18 ParishAcutis actions by unit tests and the e2e script; part B covers all 16 Diocese routes (8 actions x 2 menus) by controller tests (both types), access tests (MVC discovery plus the real filter) and the e2e script.

Self-review (`legacy-migration/references/gates.md` section 11), part B:
1. Endpoints: 16 Diocese routes built = PHASE.md 2.3 (`GetCongregation`, `UpdateCongregation`, `GetCongregationOptions` of README 6.2 are RC1, as PHASE.md 2.2 says). New module, no legacy endpoint to map.
2. Procedures: the Diocese uses presence actions 1, 3, 5, 7, 8 and request actions 1, 2, 5; presence 2, 4, 6 are database-tested and wait for RC1. No procedure changed in part B.
3. Pages and routes: `/religious-men-congregations`, `/religious-women-congregations` in `diocese` (`modules/congregations`); menu from the server feature list (rows 70 to 72 of script 146).
4. Fields and validations: Add Congregation (congregation required, province positive, Arrived On not in the future) and Request (name required 250, abbreviation 20, province name 150, website 255 http / https, notes 1000) are the same in the FluentValidation validators and the zod schemas; the server is authoritative.
5. Grids: Congregations tab columns Congregation, Abbreviation, Province, Arrived On, Status (Houses, Members, Away Now come with RC1, RC2, RC4); status filter, search, sort keys of the procedure; My Requests with status filter and pending-first default.
6. Messages: every new text is a `DPCommonMessages` constant in Title Case; the toast shows the API message.
7. Permissions: features 71 / 72 per derived controller; Deny, Read Only and no-user tested at unit level and end to end.
8. Side effects: none (no mail, file or audit row).
9. Quality: build 0 warnings; XML comments on every member, no `inheritdoc`, no private methods (`MapRefusal` and `Scope` are public, as in `ReligiousPersonService`), controller actions one return line, try/catch only in the services, ActionIds from `DefaultNumber`, names in `Params` / `StoredProcedure`.
10. Docs: Diocese `backend.md`, `endpoints.md`, `database.md`, `frontend.md`, `pages.md`; Platform `backend.md` (DPCommon), `service-index.md`, `frontend.md`, `api-usage.md`; this phase's files. No secret in a changed file (searched for `Password=`, `Pwd=`).

## Defects found

1. (database, fixed) The approval of script 144 issued ROLLBACK inside the procedure: a caller's transaction would be undone and an INSERT ... EXEC refused. Fixed by script 147 (version 2).
2. (performance, fixed) The dioceses sort of the master list made one presence count per master (106,495 reads at 100,000 rows). Fixed by script 148 (version 2).

## Result

Pass: T1 to T17 (every Required case). T18 (owner click-through of the five Acutis and the two Diocese pages, not Required) is Not Run and is the only open case.
