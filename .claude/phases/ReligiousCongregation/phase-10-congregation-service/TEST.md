# Phase RC10 - tests

All results 2026-11-23, main folder, development database `optionccom_parish`.

| Id | Case | How | Result |
|---|---|---|---|
| T1 | Scripts 440 to 453 apply twice without error | sqlcmd -C -I -b, twice each | Pass |
| T2 | Moved objects behave as before: every body equal to the live dbo definition after reversing the renames | OBJECT_DEFINITION comparison (11 objects) | Pass, 11 / 11 equal |
| T3 | Schema, menu, rights, `Congregation.usp_ModuleRight_Manage` (rights per role, congregation override, menu per role, unknown ActionId) | `db-test-440-congregation-schema.sql` | 24 / 26: the two failures are "dbo copies dropped" and "no object references a dropped dbo name", expected until script 454 is applied |
| T4 | The RC6 / RC7 / RC8 database cases on the Congregation names | `db-test-350/390/370-on-congregation-schema.sql` (rolled back) | Pass, 67 / 67, 84 / 84, 45 / 45, 0 rows left |
| T5 | Script 454 (drop the dbo copies) | sqlcmd | **Not run**: the agent's permission check refused the DROP on the shared database; owner to apply twice after review, then re-run T3 (26 / 26 expected) |
| T6 | Build | `dotnet build CatholicConnect.slnx --no-incremental` | Pass, 0 warnings, 0 errors |
| T7 | Unit tests | `dotnet test CatholicConnect.slnx` | Pass, 17,420 (before 17,391: Congregation.API 108 and Congregation.Application 109 new; Diocese.API 2,850 -> 2,754, Diocese.Application 1,204 -> 1,100; DPCommon 502 -> 506; Gateway 85 -> 93) |
| T8 | `congregation` app | `npm run check` | Pass (the "chunks larger than 700 kB" line is the existing Vite notice, the same in `parish`) |
| T9 | Portal foundation end to end on the Congregation API (sign-in, audience refusals both ways, profile, password flows, dashboard, presences, house picker, users, Local Superior limits, the server menu of both roles, GetSession) | `e2e-rc6.ps1` (Congregation :5087, Diocese :5083, ParishAcutis :5081) | Pass, 61 / 61, 0 rows left |
| T10 | Portal screens (houses, members, formation, assignments, absences, works, parishes, transfer, Local Superior limits, staff token refused) | `e2e-rc7.ps1` | Pass, 41 / 41, 0 rows left |
| T11 | Diocese approvals and read-only switch (regression of the Diocese API without the portal) | `e2e-rc8.ps1` | Pass, 17 / 17, 0 rows left |
| T12 | Diocese congregation report and the portal reports (portal part on :5087) | `e2e-rc9.ps1` | Pass, 24 / 24, 0 rows left |
| T13 | Gateway route | gateway on 5080 with `/congregation` -> :5087: `swagger/docs.json`, anonymous call | Pass (`["Congregation"]`, 401) |
| T14 | Owner click-through of the `congregation` app on the new API (sign-in, menu per role, every page) | owner | Open (owner review) |
