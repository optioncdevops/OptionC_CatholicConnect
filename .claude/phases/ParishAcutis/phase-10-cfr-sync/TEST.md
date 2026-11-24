# Phase 10 - tests

| Case | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | Passed, 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` | Passed except 4 pre-existing `Core.Tests` cases (`MapApiHomeSetup_OutsideDevelopmentAndStaging_MapsNothing`, Pilot and Live; they fail without this change too); ParishAcutis API 934, Application 561 |
| `db-test-158-cfr-sync.sql` on `optionccom_parish_local` (every ActionId and both kinds, users by flags, cursor loop, rolled back; ActionId 2 read by eye) | Passed |
| `db-plan-158-cfr-sync.sql` (120,102 source rows) | Run: status about 1 s, list page 1.4 to 1.5 s, batch 0.15 to 0.8 s on SQL Express |
| Local API + stub CFR (both identities, both pages, user with both flags, `DIOCESE_NOT_ONBOARDED` retry through the Diocese identity, refused user with the password removed, wrong-kind entity type 400) | Passed |
| Real CFR | Not Executed |
| Pages `npm run check` in `Source/Frontend/parish-acutis` (`tsc -b`, ESLint 0 warnings, `vite build`) | Passed |
| Unit tests of the pages | Not Executed (the app has no test runner by rule F-7) |
| Browser click-through of the two pages | Not Executed |
