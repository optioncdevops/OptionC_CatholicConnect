# Phase 6 - work log (append only)

Format: `[area]  what  ->  result / evidence`, in the order the work was done (all 2026-11-10; clock times were not recorded).

- [step 0]  Build and tests before the change (a helper agent)  ->  build 0 warnings / 0 errors; ParishAcutis API 634, Application 272, Diocese 126 / 135, Core 230, Unified 600, Gateway 85 all passed
- [db]  Scripts 040 (`ParishAcutis.LiturgyReading`, filtered unique index on the date, list index) and 041 (`usp_LiturgyReading_Manage`, ActionId 1 to 6) applied to `optionccom_parish`  ->  the table and the procedure exist, 0 rows (checked by the coordinator on 2026-11-10); script 041 was re-applied twice after the whitespace fix below
- [backend]  `LiturgyReadingController` (6 actions), service, repository, four validators, DTOs and results, Swagger text, DI, `LiturgyReadingLimits`  ->  built; the coordinator's build of the solution: 0 errors, 0 warnings
- [test]  108 new unit tests (service 27, controller 18, validators 37 and the access / fake tests)  ->  coordinator run of the two ParishAcutis test projects: Application 299 passed, API 715 passed, 0 failed
- [test]  `e2e-phase6.ps1` against the development database  ->  reported in TEST.md: 54 / 54 direct and 54 / 54 through the gateway (agent-reported, not re-run by the coordinator)
- [defect found by e2e API-3.6]  An optional text of only spaces and a new line was stored as text (`RTRIM` does not remove CR or LF)  ->  fixed in script 041 (the emptiness test trims space, tab, line feed and carriage return), re-applied twice
- [defect found by the plan check]  The default sort by date sorted 100,000 rows because the tie-breaker `LiturgyId` is not in the key of the unique date index  ->  fixed: the date is unique among the rows that are not deleted, so it is the total order (explained in the header of script 041)
- [test script]  Mistakes in the script (hashtable `+` with a common key, a seed date built from a varchar, a stale expected total)  ->  fixed in the script
- [shared code, not changed]  `FluentValidationExtension` answers a body that does not parse (a date that is not `yyyy-MM-dd`) with a 400 before the validator runs and the error message differs from the validator texts  ->  reported in TEST.md section 5, not fixed (shared code)
- [stop]  The owner asked to stop the work here; the phase 6 helper agent was stopped while it was writing this log and PHASE.md. The coordinator wrote them, the status board, the notes and the script README from the helper's TEST.md, the code and the database  ->  see PHASES.md "Where work stopped"
