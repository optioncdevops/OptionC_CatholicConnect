# Phase 0 log (append only)

Format: `YYYY-MM-DD  [area]  what  ->  result / evidence`. The history before 2026-11-13 is reconstructed from `Doc/Migration/DiocesePortal/MAPPING.md` (header "Phase 0 and 1 checks") and the architecture notes; this folder did not exist then.

2026-11-09  [build]  scripts 001 to 011, Authentication feature, `FeatureAccessFilter`, sign-in and sidebar in the `diocese` app  ->  `dotnet build` 0 warnings / 0 errors, 1,062 tests passed (146 new Diocese tests), `npm run check` passed in six apps (MAPPING.md header).
2026-11-09  [e2e]  42 scenario checks against the Diocese API and gateway (sign-in refusals, no password hash in any answer, role switch, Read Only and Deny refused on the server, CORS)  ->  passed (by hand, no script kept).
2026-11-10  [decision]  D7 revised: passwords encrypted in SQL Server, readable by an administrator (scripts 042 to 050)  ->  Diocese sign-in and password change adapted (scripts 043, 044).
2026-11-13  [audit]  `.claude/phases/Diocese/` created; the phase files for 0 to 10 written from the legacy source and the existing documents  ->  see `PHASES.md`. Diocese tests run today: API 133 passed, Application 147 passed (`dotnet test` of the two projects, 0 failed).
2026-11-13  [open]  `TEST.md`, `SUMMARY.md` and a scripted `e2e-phase0.ps1` do not exist yet  ->  to write from a re-run before the phase can be Closed.
