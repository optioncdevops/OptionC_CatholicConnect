# Phase 5 - test plan and results

State of this file: **database, backend, unit tests and the end-to-end script built and run on 2026-11-10 against the development database `optionccom_parish`** (direct and through the gateway). The frontend page was built afterwards (section 7): `npm run check` passes; the page was NOT run against the live API and NOT clicked through, so the UI cases stay `Not Run`. The coverage check (section 4) is done for the backend; the frontend part is section 7.

## 1. Scope and environment

Items 5.1 (User Rights: roles, diocese selector, the feature tree, the save) and the password-must-differ fix of `Authentication/ChangePassword` (found in phase 1); 5.2 (Parish portal rights) is Blocked and has no case. Environment: development database `optionccom_parish` (scripts `001` to `039` applied; 033 to 035 were checked present before the phase started, 036 to 039 were applied twice each), the ParishAcutis API (direct: `http` profile on port 5081; through the gateway: `https` profile plus the gateway on 5080), and the Diocese API started by the script on port 5083 (`http` directly, `https` through the gateway) to prove that the Diocese portal follows a saved change. The secrets are read from the environment at run time and never written here.

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| Full solution build (before any change) | `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`) | **0 Warning(s), 0 Error(s)** |
| Full solution build (after) | same | **0 Warning(s), 0 Error(s)** |
| ParishAcutis Application tests | `dotnet test CatholicConnect.slnx --no-build` | `Passed!  - Failed: 0, Passed: 272, Skipped: 0, Total: 272` (was 242: +28 = `UserRightServiceTests` 25 and 3 password-must-differ tests in `AuthenticationServiceTests`, +2 `StateRequired` rows of the optional-state rule in `ParishServiceTests`; 270 before that rule) |
| ParishAcutis API tests | same | `Passed!  - Failed: 0, Passed: 634, Skipped: 0, Total: 634` (was 564: +68 = `UserRightControllerTests` 13, `UserRightValidatorTests` 37, `UserRightAccessTests` 18; +2 Parish validator tests of the optional-state rule; 632 before that rule) |
| Other projects | same | Diocese API 126, Diocese Application 135, Core 230, Unified 600, Gateway 85, DPCommon 2, EDCommon 2, Parish / Event / EventAcutis / Donor API 1 each, all passed (unchanged) |
| `parish-acutis` | `npm run check` (from `Source/Frontend/parish-acutis`) | **Pass** 2026-11-10: `tsc -b` and ESLint `--max-warnings 0` clean, `Test Files  12 passed (12)`, `Tests  41 passed (41)`, `vite build` ok (see section 7) |

Zero-warning rules: no private method added in a service project, no `inheritdoc` anywhere, XML comments on every member, CRLF `.cs` files, no secret in any new file (search at the end of section 6). `dotnet format --verify-no-changes --severity info` still reports findings in files this phase did not create (the `IMPORTS` order of four `GlobalUsings.cs` files of the ParishAcutis projects and `IDE0001` in `DioceseRepository.cs`, plus the LF and final-newline findings of the skeleton services and shared projects): reported, not fixed.

## 3. Cases

Direct = `e2e-phase5.ps1` against `http://localhost:5081/api/v1`; Gateway = `ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1` with `E2E_VIA_GATEWAY=1` (the Diocese portal cases then go through `http://localhost:5080/diocese/api/v1`). The script creates its own temporary accounts (five), two temporary dioceses (`E2E5 Diocese Alpha`, `Beta`, made through the Acutis diocese API) and one temporary diocese role, takes a snapshot of the Acutis rights rows of roles 37 to 40, and puts everything back in its `finally` block.

**Run results: direct 49 / 49 passed, gateway 49 / 49 passed** (`49 cases, 49 passed, 0 failed`). Both runs passed first time; no failure of the code or of the script. After the runs: no temporary account, diocese, role or right row was left (counted by SQL: `Diocese.ModuleRight` 34 rows and `dbo.Diocese` 1 row, as before; roles 37 to 40 have no Acutis right; role 36 has its 7 Read/Write rows) and no listener on 5080, 5081 or 5083.

| Id | Req | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| SETUP, SETUP-2 | Yes | Temporary accounts and dioceses | five accounts sign in; two dioceses created (201) with the default rights matrix | as expected | Pass |
| API-1.1 | Yes | Anonymous calls (four actions and a bad token) | 401 | 401 x5 | Pass |
| API-1.2, 1.3 | Yes | A role without the User Rights right | 403 on every action, nothing written, standard permission message | 403 x4, nothing written, "You Do Not Have Permission To Perform This Action." | Pass |
| API-1.4 | Yes | Read Only on User Rights | the three reads 200, `SaveRights` 403, nothing written | 200 200 200, save 403 | Pass |
| API-2.1 | Yes | Roles of the Acutis portal | exactly roles 36 to 40 | `36,37,38,39,40` | Pass |
| API-2.2 | Yes | Roles of the Diocese portal | global roles of type 0 and 1 only; a diocese-added role only for its diocese | global 11, alpha 12, beta 11 | Pass |
| API-2.3, 2.4 | Yes | Diocese selector | server-paged, prefix search any case, "contains" finds nothing, total count; page size 101 is 400 | page 1 of 1 / total 2, case-insensitive 1, contains 0; 400 | Pass |
| API-3.1 | Yes | Tree of an Acutis role | every active feature, effective access, no row = Deny, headers not grantable | 9 features, 7 grantable, all Deny | Pass |
| API-3.2 to 3.6 | Yes | Grant and revoke a feature for role 37 and sign in as a user of that role (the case DB-1 / API-2 of the plan, proving the access check reads the database on every request) | before: menu has no page, User Details 403; after granting Read Only: the SAME token sees the menu entry (2), `GetUsers` 200, a delete 403; Read/Write: the delete answers 404 (past the write check); after revoking: `GetUsers` 403, entries gone, rows kept with access 0 and the updater stamped | exactly that; rows `5=2 by {admin id};8=1 by {admin id}` then `5=0 upd {admin id};8=0 upd {admin id}` | Pass |
| API-3.7 to 3.9 | Yes | Tree after revoke, fresh sign-in, a forged creator in the body | Deny again; same menu; `createdBy` 999 in the body ignored, row stamped with the administrator from the token | as expected | Pass |
| DB-1.1 | Yes | Idempotent re-save | 200, 0 changed, same rows, no new timestamp | `changed=0`, identical count / checksum / `MAX(UpdatedAt)` | Pass |
| DB-1.2 | Yes | A failing row rolls everything back | a header (feature 2 or 6) or an unknown feature among valid rights: 422 and NOT ONE row written | 422 x3, role 37 rows unchanged | Pass |
| DB-1.3, 1.4 | Yes | Wrong portal | a diocese role on the Acutis portal, an Acutis role or a ministry role on the Diocese portal, another diocese's role, an unknown role: 422 role message; a missing diocese: 422 diocese message; `GetRights` refuses the same | 422 everywhere, no tree | Pass |
| API-4.1, 4.2 | Yes | Diocese portal tree | the whole Diocese menu (43 features) with the access of Staff in Alpha (34 Read/Write pages from the default matrix); a role with no rows shows all Deny | as expected | Pass |
| API-4.3 to 4.6 | Yes | Diocese portal rights follow at once (Diocese API on 5083) | a staff user of Alpha: Vicariate in the menu and `GetVicariates` 200; after Deny the SAME token gets 403 and the menu entry is gone; after Read Only it reads (200), a delete is 403, menu shows 2 | as expected | Pass |
| API-4.7 | Yes | Other dioceses untouched | Beta keeps its rows (count and checksum) | `340/96316 -> 340/96316` | Pass |
| API-4.8, 4.9 | Yes | API-3: rights written WITH the diocese id | the first rights of a new role are inserted with Alpha's id; a group feature in the list is refused; Deny writes no row; no orphan row anywhere; the run added exactly the rows of the new role | `{alpha}/8=2;{alpha}/9=1`, orphans 0, new rows 2 | Pass |
| API-4.10, 4.11 | Yes | Idempotent and mixed Diocese saves | second save 0 changed; a mixed save updates, inserts and denies in one call | 0; 3 (`8=1;9=0;10=2`) | Pass |
| API-5.1 to 5.3 | Yes | API-4: own lock-out | lowering one's OWN role to Read Only or Deny: 409 "You Cannot Remove Your Own Access To User Rights." and nothing of the save written; keeping Read/Write while changing other rights: 200; changing ANOTHER role's User Rights access: 200 | 409 409 (kept 1); 200; 200 200 | Pass |
| API-5.4, 5.5 | Yes | Acutis Admin floor | lowering role 36 below Read/Write on feature 7: 409 "The Acutis Admin Role Must Keep Read/Write Access To User Rights." (the administrator himself gets the own-access 409); role 36 rows unchanged; keeping Read/Write is allowed | 409 409 409, `7/37` unchanged; 200, 0 changed | Pass |
| API-6.1, 6.2 | Yes | Validation | portal 3, role 0, diocese missing for portal 2, no rights, access 3, feature 0, a feature twice, 201 rights, `GetRights` without a role, an unknown portal: 400 with the catalog texts; an injection-looking search is just text | 400 x10 with the expected messages; 200, no row, table intact | Pass |
| API-7.1 to 7.3 | Yes | Change password must differ | a new password equal to the current one: 422 "The New Password Must Be Different From The Current Password." and the old password still signs in; a different one: 200 and only the new one signs in; again equal: 422; a wrong current password is reported first | as expected | Pass |
| API-8.1, 8.2 | Yes | Messages and secrets | every message of the run (22) is Title Case and ends with a period; no password, hash or stack trace in any answer | none outside Title Case; none found | Pass |
| DB-2.1 | Yes | Script review | no dynamic SQL, `SELECT *`, cursor, `WHILE` or `NOLOCK` on the non-comment lines of 036 | none | Pass |
| DB-2.2, 2.3 | Yes | Plan check on 100,000 rows | with 100,000 dioceses and 100,000 Diocese rights of other dioceses and roles (rolled back): every call under 400 ms; row counts back to the start | 0 to 57 ms per call; `ROWS 0 0`; nothing left behind | Pass |
| UI-5 | Yes | Selectors, tree and cascade in the browser | owner click-through | page built (section 7); not clicked through | Not Run |

Always also (all covered above): anonymous refused, wrong right refused, Read Only cannot write, no secret or password in any answer, messages in Title Case, the diocese list server-paged.

**Plan check (DB-2, `SET STATISTICS IO ON`, 100,000 dioceses and 100,000 `Diocese.ModuleRight` rows seeded in a transaction and rolled back; the rolled-back seed left no `SEED5/` diocese):** tree of the Diocese portal (role 7 and role 4 of a seeded diocese) 3 logical reads on each of `Diocese`, `Role`, `ModuleRight` (one seek on `UX_ModuleRight_DioceseId_RoleId_FeatureId`) and 3 on the 43-row `ModuleFeature`; tree of the Acutis portal 18 reads on `ModuleRight` (the whole 7-row table, tiny) and 2 on `ModuleFeature`; roles of the Diocese portal 6 reads on `Role` (two seeks of the union); save of 30 rights as insert 95 + 336 reads on `ModuleRight` (30 seeks to update, 30 inserts with their foreign-key checks, 78 reads each on `Role` and `Diocese` for the foreign keys) and as a no-change repeat 90 + 90 reads, 0 changed; diocese page 1: 3 reads on `IX_Diocese_ListName` (the page) and 626 for the total count (the whole narrow index, as in phase 3), deep page 5000 940 reads, prefix search 3 reads for the page and 11 for the count. Timings from the script: trees 0 to 16 ms, saves 0 ms to under a millisecond, diocese page 1 31 ms, deep page 57 ms, prefix search 16 ms.

## 4. Coverage check (skill section 11)

1. **Endpoints.** The legacy page calls three endpoints: E9 `AcutisUserRights/GetUserRightsSupportDataAsync` (dioceses, parishes, roles, main menus) -> `GetRightRoles` + `GetRightDioceses` (the main-menu list is dropped: the tree is returned whole; the parish list is the Blocked Parish portal half); E10 `GetUserRightsAsync` -> `GetRights`; E11 `SaveUserRightsAsync` -> `SaveRights`. Each is in `MAPPING.md` row 5.1; the Parish portal calls (Portal 2 of the legacy) are row 5.2, Blocked.
2. **Procedures.** `[Acutis].[ManageUserRights ]` ActionId 1, 2, 3 -> `ParishAcutis.usp_UserRight_Manage` ActionId 2, 1 + 4, 3; `dbo.System_PopString` is not needed (table-valued parameter). No other legacy procedure is reachable from the page.
3. **Pages and routes.** `/user-rights` -> `/user-rights` in the `parish-acutis` app (feature 7 User Rights in the Acutis menu; frontend pending).
4. **Fields and validations.** Legacy Portal (mandatory; Diocese 1, Parish 2) -> `portalId` 1 Acutis or 2 Diocese (the numbering changed: the Acutis portal is new, the Diocese portal moved from 1 to 2; the frontend sends the new values); Diocese (mandatory) -> `dioceseId`, required for portal 2 and validated against the table; Parish (mandatory for portal 2) -> not built (Blocked); Role (mandatory) -> `roleId > 0`, checked against the portal; Main Menu (optional filter) -> dropped. Differences from the legacy: at least one and at most 200 rights, no feature twice, access 0 to 2, only pages (a route) can take a right.
5. **Grids and filters.** The legacy grid (S.No, Category, Main Menu, Sub-Menu, Access Rights with two or three radios and the parent-to-children copy) -> the tree of `GetRights` (`featureId`, `parentId`, `title`, `kind`, `canGrant`, `accessRight`) in menu order; the cascade is a frontend helper; the legacy "no paging" is kept because the tree is 9 (Acutis) or 43 (Diocese) rows; the diocese selector is server-paged and searched.
6. **Messages and statuses.** Legacy "Saved successfully" (200), "Unable to save" (500), "Please fill the required fields", "This field is required." -> the catalog texts in Title Case: 200 "Updated Successfully." (with the number of rights changed), 422 role / diocese / feature / access messages, 409 own-access and Acutis-Admin-floor messages, 400 field messages. The legacy numeric codes and the 500-that-never-clears defect are gone.
7. **Permissions.** Feature 7 User Rights: Read Only reads, Read/Write saves, no right 403, anonymous 401 (API-1.x and `UserRightAccessTests`, 18 tests); the legacy had no check at all (A S-1, S-15).
8. **Side effects.** None in the legacy besides the rows; the saved rights reach signed-in users at their next request (A F-3.7 fixed, API-3.4 to 3.6, 4.5, 4.6). No file, mail or trigger.
9. **Quality.** Gates of skill section 6: script 036 applied twice, plan on 100,000 rows, build 0 / 0, tests green, notes and `MAPPING.md` updated (frontend note and the page open); backend checklist (one-line signatures and returns, at most 3 parameters, no private methods, XML comments without `inheritdoc`, DTO and Result inheritance, constants in `StoredProcedure` / `Params` / the catalog, no secret). One deliberate bend: the table type name is a constant of `StoredProcedure.cs` (its header now says so) because no rule file holds type names.
10. **Docs.** `PHASE.md`, `LOG.md`, this file, `API-CONTRACT.md`, `PHASES.md`, `MAPPING.md`, the ParishAcutis and Platform notes (backend and database), `Source/Database/2.Script/README.md`, `Doc/Backend/README.md`, the phase 1 notes about the password rule.

Legacy defects not reproduced: A S-1 and S-15 (anonymous rights changes), S-11 (ids and audit values from the browser), F-3.1 (no screen for the Acutis rights), F-3.2 (a role without rights seeing an empty sidebar is now managed on this screen), F-3.3 (inner join and Read/Write default), F-3.4 (rights written without the diocese, no transaction, loops), F-3.5 (a `SELECT *` per change, the main-menu list that only showed existing rows), F-3.6 (`ROW_NUMBER` numbering) and F-3.7 (the grid not refreshed; the change not reaching signed-in users).

## 5. Defects found

None in the code. Found in other places and fixed: the architecture notes still said scripts 033 to 035 were applied only to a local copy (they are on the development database since 2026-11-10; verified by SQL before the phase and the notes corrected). Reported, not fixed (not in scope): the `dotnet format` findings listed in section 2.

## 6. Result

Backend and database: all required cases `Pass` (49 / 49 direct and 49 / 49 through the gateway). Frontend: `npm run check` passes; UI cases `Not Run` (section 7). Open: UI-5 (the owner's click-through) and `SUMMARY.md`.

Secrets search of everything created or changed by this phase (`Password=`, `Pwd=`, `Bearer `, hashes, the server name): nothing found.

## 7. Frontend (`parish-acutis`, module `user-rights`)

**What was run (2026-11-10):** `npm run check` in `Source/Frontend/parish-acutis` = `tsc -b` (0 errors), `eslint . --max-warnings 0` (0 warnings), `vitest run` (`Test Files  12 passed (12)`, `Tests  41 passed (41)`; the shared tests, the module has none by owner instruction), `vite build` (built). The review greps of `frontend-standards` section F print nothing for the new module (the hits left are in files not touched by this work); every control of the page has an id and every select a placeholder. **Not run:** the page against the live API, and in a browser. Shared code was not changed (no six-app change).

| Id | Req | Case | Expected | Status |
|---|---|---|---|---|
| UI-5.1 | Yes | Filter bar | Portal offers Acutis and Diocese only (no Parish portal); Diocese select appears only for the Diocese portal and finds dioceses by a debounced prefix search on the server; Role select loads by portal (and diocese) and is cleared when no longer listed | Not Run |
| UI-5.2 | Yes | Grid | After a role is chosen the whole menu appears in menu order with Category, Main Menu, Sub-Menu and Access; section headers have no radios; a page row has Read/Write, Read Only, Deny; "No Data Available" before a role is chosen | Not Run |
| UI-5.3 | Yes | Cascade | Choosing a value on a group row sets it on its pages; the group's radios show the common value of its pages (none when they differ) | Not Run |
| UI-5.4 | Yes | Save | Save sends only the changed pages; toast "User Rights" / "Updated Successfully."; the grid is read again and shows the saved values; a save with no change shows the validator toast and calls nothing | Not Run |
| UI-5.5 | Yes | Lock-out | On the Acutis portal the User Rights row of the signed-in user's own role and of role 36 is disabled; a forced 409 shows the API text in the form alert | Not Run |
| UI-5.6 | Yes | Read Only user | Radios disabled, no Save button | Not Run |
| UI-5.7 | Yes | Refusals | 403, 422 (role of another portal / diocese) and 400 show the API text unchanged (alert on a failed read, `Form error` on a failed save) | Not Run |
| UI-5.8 | Yes | Optional state (Parish form) | A country without states: no State select, the form saves with no state; a country with states: the State is required ("State Is Required For The Selected Country."); changing the country clears a state it does not hold | Not Run |

**Coverage check of the legacy page (A section 3):**
- **Filters.** Portal (mandatory) -> Portal select, Acutis 1 and Diocese 2 (the legacy Diocese 1 and Parish 2; Parish is Blocked, 5.2, and not offered); Diocese (mandatory) -> searchable, server-bound select for the Diocese portal; Parish (portal 2 of the legacy) -> not built (Blocked); Role (mandatory) -> Role select reloaded by portal and diocese; Main Menu (optional) -> dropped (the tree is whole); the "Filter" button -> not needed: the tree loads as soon as the portal, diocese and role are chosen.
- **Grid columns.** S.No -> dropped (the legacy number was not the display order); Category, Main Menu, Sub-Menu -> the same three columns, built from the section header, the top item and the child of the tree; Access Rights -> the Access column: Read/Write, Read Only, Deny for every page (the legacy "Access / Denied" two-radio rows are not needed), headers without radios.
- **Cascade.** Choosing a value on a main-menu row copies it to its children (legacy handleChange) -> the same for a group row, as a UI helper only (what is sent is the page rows).
- **Messages.** "Saved successfully" / "Unable to save" / "Please fill the required fields" / "This field is required." / "No data available" -> the API's `statusMessage` unchanged in a toast titled "User Rights" ("Updated Successfully."), the validator's Title Case texts in one error toast, "No Data Available" as the empty title.
- **Differences (fixed legacy defects).** A missing right shows Deny (A F-3.3); the grid is read again after a save (A F-3.7); only the changed pages are sent, one transaction, the scope always written (A F-3.4); the Acutis portal can be edited (A F-3.1); the diocese list is server-paged (A F-3.5); the own User Rights row and role 36 cannot be lowered (409); Save only for Read/Write users; no unsaved-change guard (not required).
- **Gaps.** The first control (Portal) has no `autoFocus` (the shared `Select` has no such prop). After a save of the signed-in user's own role the menu is not refetched (needs a shared session action).

## 8. Re-run on 2026-11-12 (review pass of the coordinator)

`e2e-phase5.ps1` direct against `http://localhost:5081/api/v1`, development database, after the script was moved to the current model (scripts 050 and 051): **49 cases, 49 passed, 0 failed**; no leftover row. The first run failed 3 cases (DB-1.3, DB-1.4: role 4 is now a valid Acutis role; API-7.3: the script sent equal current and new passwords): all three were script mistakes or stale expectations, no product defect. Not re-run through the gateway on this date.
