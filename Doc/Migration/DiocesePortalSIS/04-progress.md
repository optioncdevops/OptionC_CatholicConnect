# 04 - Progress of the implementation (Phase 4)

Phase control files: `.claude/phases/Diocese/phase-11-sis-foundation/` (PHASE, LOG, TEST). Design: [03-sync-design.md](03-sync-design.md). Checkpoint 3 approved 2026-11-18 with the proposed defaults (Q-S1 to Q-S6).

## Step 1 - Infrastructure and authentication (2026-11-18) - built, waiting for CHECKPOINT 4

### Done

| Piece | What | Evidence |
|---|---|---|
| Synonyms | 19 `Diocese.Legacy{Object}` synonyms to `optionccom` (sqlcmd variable `LegacyDatabase`) | script 130, applied twice (exit 0); test case A |
| Link and sync tables | `Diocese.LegacyLink`, `LegacySyncLog`, `LegacySyncConflict`, `SchoolLoginAudit` | script 131, applied twice |
| Sync procedure | `Diocese.usp_LegacySync_Manage`: 1 link check, 2 Login to School token sweep; one run at a time (`sp_getapplock`); version 2 logs the link check only when a flag changed | scripts 131 and 134, applied twice; cases C1 to C3, D, E, F |
| School scope | `Diocese.fn_LegacySchoolScope` = the legacy `Diocese.getSchools` (school groups, share / customer / diocese-login flags read live) | script 132; cases B1 to B7: the same schools as the legacy function on 7 diocese / group / type / SMS combinations (8 to 330 schools each) |
| Permissions | 25 inactive menu features (45 to 69) for the school features; legacy permission -> feature map (39 rows); `Diocese.usp_LegacyAccess_Apply` gives a linked user the diocese role of his legacy rights (held role, never the primary role) | script 133; cases G1, G2, H, I, J, K |
| Backfill | per-diocese link script (vicariates, users, clergy, parishes; roles of linked users); inserts only links; guard `ConfirmLegacyName` | `1.GoLiveScript/003_Diocese_LegacyLinkBackfill.sql`; parse-checked only, **not run** (a run links the shared development diocese permanently) |
| Worker | `LegacySyncWorker` (the first `BackgroundService` of the solution): sweep every 60 s, link check every 300 s, disabled outside Development until deployment | build 0 / 0; smoke run: the API started for 40 s, the procedure ran twice, no error |
| Settings | `LegacySync` section (`Enabled`, `IntervalSeconds`, `SweepIntervalSeconds`, `SchoolLoginTokenMinutes`) in the four appsettings files | `LegacySyncSetting` tests |
| Tests | 20 database cases; 12 new unit tests (worker 2, service 6, setting 4) | `dotnet test`: all 16 test projects pass (Diocese API 1,724, Application 1,097, Unified 755) |

### Not done, on purpose

| Item | Why | State |
|---|---|---|
| Sign-in with legacy OptionC tokens (03 section D.5) | No procedure in `optionccom` issues tokens for diocese users (checked: `NewViper.DoLogin`, `API.GetAutoLoginToken`, `Viper.login_getloginUserByTransferPage`, the `Access.*LoginTransfer` procedures), and `Access.LoginTransfer.UserID` holds school-user ids and diocese-user ids in one column with nothing to tell them apart: accepting the tokens could sign a school token in as a diocese user with the same number | **Blocked**: the owner names the issuer (Q-A3) |
| Push procedures, reconcile and pull per entity | They belong to each overlapping feature (diocese, parish, vicariate, clergy, user, announcement) and are built with it in step 2 | Not Started |
| Frontend | No page in this step; the new menu rows stay inactive | Not Started |

### Files

Created: `Source/Database/2.Script/130_Diocese_LegacySynonyms.sql`, `131_Diocese_LegacySync.sql`, `132_Diocese_LegacySchoolScope.sql`, `133_Diocese_LegacyAccess.sql`, `134_Diocese_LegacySync_V2.sql`; `Source/Database/1.GoLiveScript/003_Diocese_LegacyLinkBackfill.sql`; `Source/Tests/Database/Diocese/phase-11-sis-foundation/db-test-130-134.sql`; `Source/Backend/src/Shared/CatholicConnect.Unified/LegacySync/LegacySyncSetting.cs`; Diocese `Infrastructure/Interfaces/LegacySync/ILegacySyncRepository.cs`, `Repositories/LegacySync/LegacySyncRepository.cs`, `Models/Output/LegacySync/LegacySyncRunResult.cs`, `Application/Contracts/LegacySync/ILegacySyncService.cs`, `Services/LegacySync/LegacySyncService.cs`, `API/Workers/LegacySyncWorker.cs`; tests `API.Tests/Workers/LegacySyncWorkerTests.cs`, `Application.Tests/Services/LegacySync/LegacySyncServiceTests.cs`, `Application.Tests/Services/LegacySyncFakes.cs`, `Unified.Tests/LegacySyncSettingTests.cs`.

Changed: Diocese `StoredProcedure.cs`, `Params.cs`, `DioceseMessageCatalog.cs`, `ServiceExtension.cs`, the three `GlobalUsings.cs`, the four `appsettings.{Development,Pilot,Staging,Live}.json`; the `GlobalUsings.cs` of the two Diocese test projects and of `Unified.Tests`; the architecture notes and script indexes (see the phase LOG).

SQL applied to the shared development database `optionccom_parish`: 130 to 134 (twice each). Nothing was written to `optionccom`.

### Known issues and findings of this step

1. **Script numbers.** `origin/dev_event` already holds 120 to 129 (not yet on `master`); this step used 130 to 134. Next free: 135.
2. **Local `master` was 3 commits behind `origin/master`** at the start of the step; it was fast-forwarded (no local commits, clean tree) before any code was written.
3. **Legacy deaneries:** 54 of the 197 live parishes with a `DeaneryID` point at an id that is not in `Diocese.Vicariates` (the vicariate link of step 2 must report them).
4. **Inventory correction:** the legacy `Diocese.getSchools` hides "Available School" placeholders only in the demo diocese 177 and shows demo schools only there; `Inventory/A` section 2.3 said the opposite and is corrected.
5. **Legacy permission names:** in `Access.Permissions`, 5009 is the Catholic School **Parent** directory and 5010 the **Student** directory, the reverse of the legacy C# enum; the map follows the database.
6. Script 130 header said 20 synonyms; there are 19 (comment-only correction of an applied script; no object changed).
