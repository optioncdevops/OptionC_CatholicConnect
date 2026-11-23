# Phase RC0 - summary

## Result

**Closed** 2026-11-19. The congregation master and the request review (Acutis), and the two Diocese menus Religious Men / Women Congregations (list, Add Congregation from the master, Request New Congregation, My Requests, Withdraw) are built, tested and documented. Every Required case of `TEST.md` passes; T18 (owner click-through of the seven pages) is the owner's review.

## What exists (counts)

| Area | Count |
|---|---|
| Scripts (applied twice to `optionccom_parish`) | 7: 460 to 466 (4 tables, 4 procedures, 2 procedure versions, Acutis menus 10 / 11, Diocese menus 70 / 71 / 72 with Read/Write for role 1 in every live diocese) |
| ParishAcutis endpoints | 18: `Congregation` 9, `CongregationProvince` 5, `CongregationRequest` 4 |
| Diocese endpoints | 16 routes: `MenCongregation` / `WomenCongregation` 5 each (`GetCongregations`, `GetMasterOptions`, `GetProvinceOptions`, `SaveCongregation`, `DeleteCongregation`), `MenCongregationRequest` / `WomenCongregationRequest` 3 each (`GetRequests`, `SaveRequest`, `WithdrawRequest`), over two abstract base controllers (RC11) |
| DPCommon | 2 services, 2 repositories, 3 form validators, DTOs, results, `CongregationLimits` and enums |
| Pages | `parish-acutis`: modules `congregations`, `congregation-requests` (5 pages); `diocese`: module `congregations` (2 routes, one page with two tabs and two modals) |
| Tests | 15,450 before RC0, 15,696 after part A, 15,881 after part B (all pass); `db-test-460-congregation.sql` 73 / 73; `e2e-rc0.ps1` 31 / 31; `e2e-rc0-diocese.ps1` 30 / 30 |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CatholicConnect.slnx`: 15,881 passed, 0 failed (ParishAcutis API 988, Application 523; Diocese API 1,857, Application 1,091; DPCommon 171).
- `npm run check` in `parish-acutis` and `diocese`: pass (tsc, ESLint 0 warnings, build).
- `e2e-rc0.ps1` (Acutis) 31 / 31, `e2e-rc0-diocese.ps1` (Diocese, plus a Diocese token on the Acutis API) 30 / 30; the APIs ran with `ConnectionStrings__ConnString` from the environment of the run; every test row removed.

## Differences from the plan

- Scripts 465 and 466 were added while building (approval transaction, dioceses sort); 461 and 462 were not edited.
- `GetCongregation` and `UpdateCongregation` of README 6.2 are not exposed on the Diocese side yet: they come with the RC1 edit form (PHASE.md 2.2); the procedure actions are database-tested.
- The Congregations list shows Congregation, Abbreviation, Province, Arrived On, Status; Houses, Members and Away Now join it in RC1, RC2 and RC4.
- `WithdrawRequest` is a PUT with `{ id }` (like the Acutis approve and reject), not a DELETE: the row stays, its status changes.
- RC11 held: MVC discovery and the real filter prove the derived controllers' features and routes, so no fallback controllers were written.

## Legacy defects fixed / not reproduced

New module. The legacy per-diocese name list (`Diocese.Institute`) is replaced by one global master with requests (RC2); its retirement (RC10) is RC1 work.

## Not done / deferred

- Owner click-through (T18).
- Presence edit form, details page, houses, parishes, documents (RC1) and the later phases.

## Open items

`PHASES.md` open items 1 to 5: default Diocese rights (Admin only), Acutis rights (role 1 only), the Link To Existing picker needing feature 10, the ParishAcutis Development database name, and (new) the public helper methods of `CatholicConnect.Core.BaseController` that MVC discovers as verb-less actions on every controller (pre-existing; a `[NonAction]` fix in shared code needs an owner go-ahead).

## Next phase

RC1: presence details (`GetCongregation`, `UpdateCongregation`, `GetCongregationOptions`), `CongregationHouse`, `CongregationParish` (RC13), `CongregationDocument`, the details page with its tabs, and the retirement of `Diocese.Institute` (RC10).
