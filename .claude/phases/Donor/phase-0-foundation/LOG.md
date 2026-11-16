# Phase 0 - Donor Foundation - work log

Append-only. `YYYY-MM-DD  [area]  what  ->  result / evidence`.

- 2026-11-14  [plan]  Owner decisions: own database `optionccom_ed`, legacy `optionccom_catholicsoft`; Donor standalone (own users, organisations, events); reuse existing tables; scripts in `Source/Database/Optionccom_ed/`  ->  `PHASES.md` plan changes
- 2026-11-14  [db]  Read `optionccom_ed`: a full copy of `optionccom_catholicsoft` (same objects and row counts); no database master key; `Donor.Menu_List` and `Org_Menu_List` have 0 rows; 571 users  ->  `sqlcmd` SELECTs only
- 2026-11-14  [analysis]  Rechecked the phase against the legacy code and procedures (helper agent, key facts re-run by hand)  ->  `PHASE.md` section 1.1; D-A.7 Dropped; D-A.47, D-B.30, D-B.32 Merged
- 2026-11-14  [plan]  Owner rule "follow the legacy": licence dates kept, SuperAdmin creates organisations (D-A.17 to phase 1), public sign-up kept, passwords converted, donor home organisation  ->  `PHASES.md` open item 8
- 2026-11-14  [frontend]  `donor` app: `npm ci` (first install corrupt, reinstalled) and `npm run check` -> 18 files, 66 tests passed, build OK; shared code differs from `parish` in 30 `src/app` files and 2 design-system files
- 2026-11-14  [design]  Design written (`PHASE.md` section 2): 5 scripts, 10 endpoints, frontend sync and pages
- 2026-11-14  [db]  Script 006 (Donor.usp_Authentication_GetUser version 2): the menu now uses the shared app's meaning (kind 1 top / 2 child, accessRight 1); version 1 sent kind 0/1 and accessRight 2, which the app reads as Read Only  ->  applied twice, exit 0 both
- 2026-11-14  [db+backend]  Helper agent built scripts 001 to 005 (each applied twice, exit 0), 10 endpoints, tests, `e2e-phase0.ps1`  ->  agent run: build 0/0, Donor 55 + 74 tests, e2e 52/52 direct and through the gateway
- 2026-11-14  [frontend]  Helper agent synced `donor` to `parish`, made the shared session-type change in the six apps, built the pages  ->  `npm run check` passes in the six apps
- 2026-11-14  [verify]  Coordinator re-ran: build 0 warnings 0 errors; `dotnet test` all pass (Donor 55 + 74, Unified 640); `e2e-phase0.ps1` direct after script 006: 52/52, 0 rows left; `npm run check` donor: 67 tests; secrets search over changed files: clean  ->  `TEST.md`, `SUMMARY.md`
- 2026-11-14  [state]  Phase 0 set to Testing; MAPPING rows D-A.1, 2, 6, 8, 9, 10, 11, 13, 14, D-B.31 set to Tested (API). Open: the 100,000-row plan check, the owner click-through
- 2026-11-16  [verify]  Re-checked the uncommitted phase 0: build 0 warnings 0 errors; `dotnet test` all pass (Donor 55 + 74, Unified 640); `donor` shared code identical to `parish` except the per-app files; secrets search clean  ->  this entry
- 2026-11-16  [frontend]  Open item "name limits" settled: the sign-in, password and sign-up forms allowed e-mail 255 and names 100, the API (`AuthenticationLimits`, `dbo.UserDetails` varchar(50)) 50; set all to 50, added `SignUp.validator.test.ts`  ->  `npm run check` donor: 19 files, 73 tests, build OK
- 2026-11-16  [frontend]  Removed `SignUp.validator.test.ts` added earlier today: a feature module carries no test file unless the owner asks (frontend standard F-7, owner instruction 2026-11-10). The 50-character limits stay  ->  donor back to 18 files, 67 tests
- 2026-11-16  [close]  Owner waived DB-6 (100,000 rows) and delegated the click-through; e2e-phase0 re-run through the gateway 52/52; headless Chrome pass of the sign-in, public and signed-in screens (phase 1 TEST.md UI-1 to UI-8)  ->  TEST.md UI cases set; phase 0 Closed
