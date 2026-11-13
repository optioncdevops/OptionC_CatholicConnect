# Phase 5 - summary (status at 2026-11-10)

**State: Testing.** Database, API and the User Rights page are built and tested as far as an agent can without a browser. Not Closed: the owner's browser click-through is outstanding, the page has not been run against the live API, and the Parish portal half (item 5.2) stays Blocked.

## Result

The Acutis administrators can grant and revoke the menu rights of the **Acutis** portal and of the **Diocese** portal per role (and per diocese for the Diocese portal). The server reads the rights fresh on every request, so a saved change reaches a signed-in user at their next call (proved end to end: grant a feature to an Acutis role, sign in as a user of that role, and the menu and the 200/403 on a guarded endpoint change at once). The save is one set-based, transactional operation that always writes the scope (the legacy inserted rights without the diocese: 302 orphan rows in its Parish table), a missing right is Deny (the legacy showed it as Read/Write), a role of the wrong portal or a header feature is refused, and the portal cannot lock itself out (own User Rights access and role 36 cannot be lowered). The page offers Acutis and Diocese only.

Two changes outside the page came with this phase: `Authentication/ChangePassword` now refuses a new password equal to the current one (422; the legacy refused it), and a **parish may have no state when its country has none** (decision D-A11; Diocese already followed it).

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 4 | `036_ParishAcutis_UserRight.sql` (table type `ParishAcutis.UserRightType`, `usp_UserRight_Manage` ActionId 1 to 4), `037` (`dbo.Parish.StateId` nullable), `038` (`ParishAcutis.usp_Parish_Manage` v2), `039` (`Diocese.usp_Parish_Manage` v2 with a LEFT JOIN so the Diocese portal still finds a parish without a state) |
| Endpoints | 4 new | `UserRight/GetRightRoles, GetRightDioceses, GetRights, SaveRights` (SaveRights is a PUT answering "Updated Successfully.") |
| Backend tests | ParishAcutis API 634 (was 564), Application 272 (was 242) | all pass; Diocese API 126, Diocese Application 135, Core 230, Unified 600, Gateway 85 unchanged |
| End-to-end (development database) | phase 5: 49 / 49 direct and 49 / 49 gateway; phases 3 and 4 re-run for the state rule: 55 / 55 and 60 / 60 direct and gateway | agent-reported, no temporary rows left |
| Frontend | module `user-rights` (barrel, types, validator, service, hooks, utils, `UserRightPage`, routes), parishes form fixed for the optional state | `npm run check` (coordinator): typecheck, ESLint zero warnings, 41 shared tests, build; 131 interactive tags all with ids, every input with a placeholder; no test or mock file in the module |

## Commands and results (2026-11-10)

| Command | Result |
|---|---|
| scripts 036 to 039 on `optionccom_parish`, `sqlcmd -C -I -b` | applied (agent-reported; the objects exist: `usp_UserRight_Manage`, `UserRightType` seen by the coordinator) |
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (agent-reported; the phase 6 agent re-runs it as its step 0) |
| `dotnet test CatholicConnect.slnx` | all pass (counts above, agent-reported) |
| `npm run check` (parish-acutis) | pass (coordinator-verified) |

## Differences from the plan

- A Deny writes no row (only existing rows are updated to 0); the caller's own role is read from the database, never from the request.
- The Parish portal is not offered (Blocked: the Parish service has no rights table). The legacy main-menu filter and the S.No column are dropped; only changed pages are sent; the grid is read again after a save; group rows show the common value of their children and set all of them.
- **Failure and fix:** the first e2e runs of phases 3 and 4 failed one performance case (the "users role" sort over 100,000 users took about 600 ms against a 400 ms limit); `UPDATE STATISTICS dbo.Role WITH FULLSCAN` on the development database brought it to about 290 ms. It is still close to the limit.
- Own User Rights row and role 36's row are disabled on the Acutis portal; the Portal select has no autofocus because the shared `Select` has no such prop (a six-app change).

## Legacy defects fixed / not reproduced

Anonymous rights editing (S-15); rights rows inserted without the diocese and without a transaction (F-3.4); missing right shown as Read/Write (F-3.3); an inner join that hid a role with no rows so it could not be configured (F-3.3); the page edited only Diocese and Parish rights and gave the Acutis roles no screen (F-3.1, now the Acutis portal is editable); a loop with `System_PopString`; `SELECT *` on every dropdown change; the grid not refreshed after save (F-3.7); the 500 toast firing again (F-3.7).

## Not done / deferred

- Browser click-through (UI cases) and a run of the page against the live API.
- Parish portal rights (5.2 Blocked until the Parish service has a rights table).
- The session menu of the signed-in user is not refetched after saving the rights of their own role; it follows at the next sign-in.
- The Diocese service's own parish saves still require a state and read a missing state as 0 (owner decision).

## Open items

1. Owner confirmation of the defaults (Deny writes no row, the lock-out guards, role 36 floor).
2. The users-role sort at 100,000 users is close to its limit.
3. `dotnet format` findings in files not created by this phase.

## Next phase

Phase 6, Liturgy Calendar: backend in progress.

## Update 2026-11-12

The end-to-end script was stale after the owner decisions of scripts 050 and 051 (roles 36 to 40 became 1 to 5, Acutis users moved to `ParishAcutis.UserDetails`, passwords are `PasswordEncrypted`). It was fixed and re-run by the coordinator: **49 / 49** direct, no leftover (see `LOG.md` and `TEST.md` section 8). No product code changed.
