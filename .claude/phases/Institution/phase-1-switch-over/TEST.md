# Phase IN1 - test plan and results

## Scope and environment

The switch-over (items IN1-1 to IN1-8 of `PHASE.md`): scripts 635 to 653, the DPCommon institution and congregation-assignment changes, the Parish and Congregation API institution controllers, the Diocese congregation changes, and the `parish`, `congregation` and `diocese` pages. No database is reachable from the build session: every database and API case below is **Not Run** until the owner applies 619 to 653 to the development database (in number order, 653 last) and runs the scripts named here.

## Automated tests (commands, counts)

| Command | Result (2026-12-01) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (artifacts in the scratch folder: the running APIs lock `bin`) | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` (before the review fixes) | 16 failed, none in code of this phase: Gateway.Tests 12 (`GatewaySettingsFilesTests`), Core.Tests 4 (`MapApiHomeSetup_OutsideDevelopmentAndStaging_MapsNothing`), both already failing on `dev`. Every other project passed |
| After the review fixes: DPCommon.Application.Tests | 1016 passed, 0 failed |
| After the review fixes: Diocese.API.Tests / Parish.API.Tests | 3121 passed / 5804 passed, 0 failed |
| After the review fixes: Congregation.API.Tests / Congregation.Application.Tests | 174 passed / 110 passed, 0 failed |
| Diocese.Application.Tests, Parish.Application.Tests, ParishAcutis API / Application, Unified (full run) | 1304, 2669, 1478 / 898, 860 passed |
| `npm run check` in `Source/Frontend/diocese`, `parish`, `congregation` | typecheck, ESLint (0 warnings), build: pass (parish after installing the DevExpress packages its `package.json` already listed) |
| Standards review (standards-reviewer agent) | 10 findings; 1 to 4, 6, 7, 10 fixed, 8 and 9 recorded in the 635 header, 5 left to the owner (`LOG.md`) |
| `db-test-635-636-scope.sql` | Not Run (scripts not applied) |
| `db-test-638-642-assignments.sql` | Not Run |
| `db-test-643-652-procedures.sql` | Not Run (part 2 prints EXPECT lines to compare by eye: multi-result procedures) |
| `e2e-in1.ps1` | Not written yet |

## Cases

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| D1 | Yes | Database | Scripts 635 to 653 apply twice, in order, after 619 to 626 | `sqlcmd -C -I -b -i` each, twice | no error; 653 drops the old tables once and is a no-op the second time | | Not Run | |
| D2 | Yes | Database | Portal scope of the register (diocese, parish with missions, congregation with its province) | `db-test-635-636-scope.sql` | every line PASS (31 checks), nothing left (rolled back) | | Not Run | |
| D3 | Yes | Database | Assignments kind 2 Institution: staff row added, ended, replaced on a role change, kind 3 refused, wrong job role refused, pending until approved | `db-test-638-642-assignments.sql` | every line PASS | | Not Run | |
| D4 | Yes | Database | Counts, dashboard, delete guards, report, parish view, presence, report procedures on the register | `db-test-643-652-procedures.sql` | part 1 PASS; part 2 matches the printed EXPECT lines | | Not Run | |
| D5 | Yes | Database | Parish-caller list plan on 100,000 rolled-back rows (OR of three index paths, 635 header) | extend `db-plan-623-institution.sql` with a parish caller | seeks on the three indexes, no scan of dbo.Institution | | Not Run | |
| D6 | Yes | Database | Nothing reads the dropped objects after 653 | `SELECT` from `sys.sql_modules` for `CongregationWork`, `Parish.Institution`, `WorkId`, `ParishInstitutionId` | no row | | Not Run | |
| A1 | Yes | API | Parish portal: list per tab (Owned, Lies In, Supported), add with a mission as owner, a diocese institution located in the parish is read only (403 on update) | e2e (to write) | as stated | | Not Run | |
| A2 | Yes | API | Congregation portal (Provincial): add in a diocese of its presence; -11 (422) for a withdrawn presence; another province's institution not found | e2e (to write) | as stated | | Not Run | |
| A3 | Yes | API | Diocese: a parish- or congregation-owned institution is read only (403); congregation details Institutions tab lists kind 3 of the presence | e2e (to write) | as stated | | Not Run | |
| A4 | Yes | API | Assignment kind 2 adds a staff row; ending it ends the row; kind 3 answers 400; job role of another institution 422 | e2e (to write) | as stated | | Not Run | |
| A5 | Yes | API | Retired endpoints answer 404: Parish `InstitutionMember/*`, Congregation `Work/*`, Diocese `{Men|Women}CongregationWork/*` | e2e (to write) | 404 | | Not Run | |
| S1 | Yes | Security | Anonymous 401, no feature right 403, Read Only refused on writes for the new Parish and Congregation controllers | unit tests `InstitutionAccessTests` (Parish, Congregation) | pass | pass | Pass | test runs above |
| S2 | Yes | Security | Scope only from the token (diocese, parish, congregation, province, house); no owner value accepted outside the caller's scope | code review; D2 | -3 / -5 / -11 / not found | | Not Run (D2) | review 2026-12-01 |
| M1 | Yes | Browser | `parish`: Institutions tabs, add / edit / details, Members card gone | owner | as `PHASE.md` IN1-1, IN1-7 | | Not Run | |
| M2 | Yes | Browser | `congregation`: Institutions menu (was Works), add / edit / details, assignment form with Institution and Job Role | owner | as IN1-2, IN1-4 | | Not Run | |
| M3 | Yes | Browser | `diocese`: congregation details Institutions tab, assignment form, a parish institution read only | owner | as IN1-3, IN1-4 | | Not Run | |
