# Phase RC1 - tests

## Scope and environment

Database `optionccom_parish` (development), the Diocese API (localhost:5083, its own Development settings), app `diocese`. Test data is fictional, created and removed by the scripts. Run on 2026-11-19. The e2e run set the sqlcmd variables in the environment of that run only (nothing written, nothing printed).

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors | Pass |
| `dotnet test CatholicConnect.slnx` | 15,881 passed (Diocese API 1,857, DPCommon 171) | 16,303 passed, 0 failed (Diocese API 2,156, DPCommon 294; others unchanged) | Pass |
| `db-test-149-house-parish-document.sql` | - | 99 / 99 assertions, 3 / 3 unknown-ActionId cases, 9 printed lists as expected; run twice; 0 rows left | Pass |
| `db-test-152-institute-retire.sql` | - | 11 / 11; run twice; 0 rows left, feature 12 still hidden after the rollback | Pass |
| `db-plan-149-house-parish-document.sql` (100,000 rows) | - | see T18 | Pass |
| `e2e-rc1.ps1` | - | 44 / 44, 0 rows left | Pass |
| `npm run check` in `diocese` | - | tsc, ESLint 0 warnings, build | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 149 to 152 applied twice | no error, no duplicate row | exit 0 both runs; second run of 149 merged 0 rows, 152 "menu hidden now 0" | Pass | LOG |
| T2 | Yes | Diocese | GetCongregation: master card, counts; other type / diocese | 200; 404 | 200 with canonical right, clerical, founder, counts 0; Women menu 404, diocese B 404 | Pass | e2e T1a, T1b; db |
| T3 | Yes | Diocese | UpdateCongregation; withdrawn without date; agreement order; province of another congregation; Read Only; other type | 200 "Updated Successfully."; 400; 400; 422; 403; 404 | as expected, row stored | Pass | e2e T2a to T2d; validator and service tests |
| T4 | Yes | Diocese | GetCongregationOptions | the active presences of the diocese and type | the two men presences | Pass | e2e T1c |
| T5 | Yes | Houses | Options, add, duplicate name, parish of another diocese, closed before established, list, get, update | 200, 201, 409, 422, 400, list with type and parish, 200, 200 | as expected | Pass | e2e T3a to T3g; db H cases |
| T6 | Yes | Houses | A house read through the other menu or by another diocese | 404 | 404 / 404 | Pass | e2e T3h; db |
| T7 | Yes | Presence | List Houses column; delete refused with a house, with only a parish link, with only a document; released when no child is left | HouseCount; 409 "This Congregation Has Houses, Parishes Or Documents And Cannot Be Deleted."; 200 | as expected (db: house, ended link, document each -4; another diocese 0) | Pass | e2e T4a, T4b, T8b, T8c; db |
| T8 | Yes | Parishes | Parish search (diocese only; linked parish left out; house form without presence) | 2, then 1 and 2 | as expected | Pass | e2e T5a, T5c; db |
| T9 | Yes | Parishes | Serves In; second open link; Entrusted (men); second entrusted congregation; Entrusted on Women; Serves In on Women; agreement on Serves In | 201; 409; 201; 409; 422; 201; 400 | as expected | Pass | e2e T5b, T5d to T5h; service tests |
| T10 | Yes | Parishes | Update; end before start; end; end again; entrust again after the end; list filters | 200; 400; 200 "Parish Link Ended Successfully."; 409; 201; filters work | as expected | Pass | e2e T5i to T5l; db |
| T11 | Yes | Documents | Types; upload PDF (row server-named, application/pdf, size); GIF renamed .pdf; > 5 MB; house of another congregation | 5; 201; 400; 400; 422 | as expected | Pass | e2e T6a to T6e; validator and service tests |
| T12 | Yes | Documents | List; download (same bytes, type, original name, nosniff); other menu / diocese | list; 200; 404 | as expected | Pass | e2e T6f to T6h; controller test |
| T13 | Yes | Documents | Delete removes the file; refused or failed upload leaves no file | 200 then 404; no file | as expected | Pass | e2e T8a; service tests |
| T14 | Yes | Security | Anonymous; no right on 72; Read Only write; diocese B on A's rows | 401; 403; 403; 404 / empty | as expected; unit level: MVC discovery of the ten derived controllers (route, verb, feature 71 / 72), the real `FeatureAccessFilter` and `AuthenticationService` over every action (Deny 403, Read Only 403 on writes, no user 401) | Pass | e2e T7a, T7b, T1b, T3h, T5m, T6h; `CongregationAccessTests` |
| T15 | Yes | RC10 | Live institutes become pending requests (type, name, code as abbreviation, LegacyInstituteId, no requester); deleted, duplicate pending and already present skipped; second run inserts nothing | as designed | 4 inserted, 3 skipped, rerun 0 | Pass | db-test-152 |
| T16 | Yes | RC10 | Institutes menu hidden, rights and API kept | feature 12 IsActive 0; ModuleRight untouched; access check still answers the right | 1,890 rights rows untouched; access check 1 | Pass | db-test-152; LOG |
| T17 | Yes | Frontend | `npm run check` in `diocese` | pass | pass | Pass | command |
| T18 | Yes | Performance | List plans at 100,000 houses, links, documents | seeks, no large scan | see the table below | Pass | db-plan |
| T19 | Yes | Unit | Every new service outcome, validator rule, controller action | covered | DPCommon +123, Diocese API +299 | Pass | test projects |
| T20 | No | Browser | Owner click-through of the edit page and the four tabs on both menus | as designed | - | Not Run | owner |

### T18 plan check (`db-plan-149-house-parish-document.sql`: 20 dioceses x 100 parishes x 500 presences; 100,000 houses, links and documents; the measured presence has 10 of each)

| Call | Logical reads | Elapsed | Plan |
|---|---|---|---|
| House list, default sort | House 36, Parish 30 | ~50 ms (219 ms first, recompile) | seek on `UX_CongregationHouse_PresenceId_Name`, no sort |
| House list, name search | House 33 | 49 ms | seek |
| House list, sort by parish | House 36, Parish 60 | 50 ms | seek, sort of 10 rows |
| Parish links, current | Link 28, Parish 48 | 513 ms (recompile) | seek on `IX_CongregationParish_PresenceId` |
| Parish search with a presence | Parish 304, Link 198 | 72 ms | seek on the diocese, one key lookup (city) and one link seek per parish; optional index noted in PHASES.md open item 7 |
| Parish search without a presence | Parish 304 | 22 ms | seek |
| Document list | Document 36 | 206 ms | seek |
| Presence list with HouseCount (500 presences) | Presence 38, Congregation 50, House 30 | 125 ms | RC0 plan plus one house seek per page row |
| Presence detail with counts | 3 to 5 per table | 95 ms | seeks |
| Presence delete refused | House 3 | 25 ms | seeks |

## Coverage check

Every endpoint of PHASE.md 2.3 has at least one e2e case and controller tests for both types: presence additions (T2 to T4, T7), house (T5, T6), parish (T8 to T10), document (T11 to T13), security (T14); every procedure action has database cases (db-test-149); RC10 has T15, T16.

Self-review (`legacy-migration/references/gates.md` section 11):
1. Endpoints: 40 Diocese routes built = PHASE.md 2.3 (20 actions x 2 menus); `GetDocumentTypeOptions` added to the design (logged).
2. Procedures: house 1 to 6, parish 1 to 6, document 1 to 5, presence v2 (3, 4, 5 changed); ActionIds in order, `DefaultNumber` in C#, unknown ActionId throws.
3. Pages and routes: `/edit-religious-{men|women}-congregation`, `/religious-{men|women}-congregation`; the Add Congregation stays the RC0 modal (no add route).
4. Fields and validations: FluentValidation (authoritative) and the zod schemas use the same limits and texts (house 200 / 255 / 100 / 10 / 20 / 1000; presence notes 4000; title 200; file 5 MB, PDF / JPEG / PNG).
5. Grids: Houses (name, type, parish, city, established, active), Parishes (parish, link, started, agreement, ended; kind and status filters), Documents (type, title, house, date, valid to, size; type filter) paged, sorted and searched in SQL.
6. Messages: every new text is a `DPCommonMessages` constant in Title Case; the toast shows the API message.
7. Permissions: features 71 / 72 per derived controller; Deny, Read Only and no user tested at unit level and end to end.
8. Side effects: document files under `Doc_BasePath/Congregations/Documents` (created on upload, removed on delete, refusal or failure); no mail.
9. Quality: build 0 warnings; XML comments on every member, no `inheritdoc`; controller actions one return line; try/catch only in services; names in `Params` / `StoredProcedure`; no inline SQL; `BaseController` untouched.
10. Docs: notes in both places, `2.Script/README.md`, the module README where the build differs. No secret in a changed file (searched for `Password=`, `Pwd=`).

## Defects found

None in the procedures or the code; two test-data mistakes in the first db-test run were fixed in the test (LOG).

## Result

Pass: T1 to T19 (every Required case). T20 (owner click-through) is Not Run and is the only open case.
