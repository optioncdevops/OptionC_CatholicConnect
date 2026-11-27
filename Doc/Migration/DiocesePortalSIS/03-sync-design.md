# 03 - Sync design (Phase 3, no triggers)

Written 2026-11-18, after checkpoint 2 (decisions S1 to S5 in [02-gap-analysis.md](02-gap-analysis.md) section 0). Facts below come from catalogue queries of this session on the development server (both databases on one instance, `SQL_Latin1_General_CP1_CI_AS` on both) and from the repository code. Nothing is built yet.

Constraints this design keeps: no trigger; no change to any OptionCSIS project; no schema change in `optionccom` (no new column, no Change Tracking) unless the owner approves one; no password or hash read from or copied to `optionccom`; no SQL in C# (stored procedures only, as every repository of the service today); existing new-portal features unchanged for unlinked records (S3).

## 0. Building blocks

| Block | What | Where |
|---|---|---|
| Synonyms | `Diocese.Legacy{Object}` -> `$(LegacyDatabase).{schema}.{object}` for every `optionccom` object the new portal reads or writes (section 0.1). The database name is a sqlcmd variable of the script, so Pilot / Staging / Live can point at their own copy | one re-runnable script in `Source/Database/2.Script` (`DROP SYNONYM IF EXISTS` + `CREATE SYNONYM`) |
| `Diocese.LegacyLink` | new id <-> legacy id per overlapping entity (02 section 4) plus the sync state: `LegacyHash varbinary(32)` (SHA-256 of the mapped legacy columns after the last push or pull), `PushedAt datetime2` (the new row's `UpdatedAt` last pushed), `PulledAt datetime2`, `IsLegacyMissing bit` | table in the `Diocese` schema |
| Extension tables | `Diocese.DioceseLegacyProfile`, `ParishLegacyProfile`, `PersonLegacyProfile`, `StaffLegacyProfile`, `AnnouncementLegacyProfile`, `AnnouncementSchoolTarget`: only the **Both**-owned extra fields. **Old**-owned display fields (short name, time zone, remote-login flag, combined parish, mass-card flags) are not stored: the GET procedure reads them live through the link | `Diocese` schema |
| Push procedures | `Diocese.usp_LegacyDiocese_Push`, `usp_LegacyParish_Push`, `usp_LegacyVicariate_Push`, `usp_LegacyClergy_Push`, `usp_LegacyUser_Push`, `usp_LegacyAnnouncement_Push` (`@NewId`, `@CallerId`): read the new row, convert (02 section 3), check the legacy limits, write the legacy row(s) with the side effects the old portal produced, store the new hash. **This is the prompt's `ILegacySyncWriter`: every `optionccom` write of an overlapping entity is in these six procedures and nowhere else** | `Diocese` schema |
| In-place procedures | the procedures of the old-only features (schools, school groups, PD, data requests, file library, reports, Login to School) read and write `optionccom` through the synonyms; one `usp_{Feature}_Manage` per feature as usual | `Diocese` schema |
| Sync run | `Diocese.usp_LegacySync_Run`: reconcile, then pull, then sweep tokens (sections A.4, B.3, D.5); guarded by `sp_getapplock` so only one instance runs at a time | `Diocese` schema |
| Worker | `LegacySyncWorker : BackgroundService` in the Diocese API, calls the run through a service and repository every `LegacySync:IntervalSeconds` (default 300) while `LegacySync:Enabled` is true; logs counts with `AppLogger`. The first hosted service of the solution: the Platform backend note gets the pattern | `CatholicConnect.Diocese.API` / Application / Infrastructure |
| Logs | `Diocese.LegacySyncLog` (run, entity, counts, error text), `Diocese.LegacySyncConflict` (entity, ids, the new and the legacy values as JSON, the rule applied) | `Diocese` schema |

### 0.1 Synonyms (first list; the build adds only what a feature uses)

Overlapping entities: `dbo.Diocese`, `Diocese.ParishList`, `Diocese.Vicariates`, `Diocese.Clergy`, `Diocese.ClergyParishes`, `Diocese.ClergyPrefixes`, `Diocese.ClergySuffixes`, `Diocese.ClergyTypes`, `Diocese.ClergyStatuses`, `Diocese.Users`, `Access.Logins`, `Access.SiteLogins`, `dbo.Notifications`, `dbo.NotificationTargets`, `dbo.NotificationReceipts`, `dbo.StateList`, `dbo.Countries`.
In place: `dbo.Organization` (view), `Diocese.SchoolGroups`, `Diocese.SchoolGroupSchools`, `Diocese.SchoolGroupMembers`, `PD.Events`, `PD.EventSessions`, `PD.Registrations`, `PD.Attendance`, `PD.UserCertificationPeriods`, `SMS.ProfessionalDevelopmentEvents_BASE`, `Diocese.DataRequest`, `Diocese.DataRequestCategories`, `Diocese.DataRequestSubmission`, `Diocese.DataRequestDispositionTypes`, `Diocese.DataRequestTypes`, `dbo.FileUploads`, `Access.LoginTransfer`, `dbo.SchoolDaysApprovals`, `Content.SaintOfDay`, and the report sources of each report phase.

### 0.2 Database rights

Cross-database ownership chaining stays **off** (it is a server-wide risk), so the procedures in `optionccom_parish` run the `optionccom` statements with the rights of the API's own login. Development: the existing development login already reads and writes both databases (checked: a cross-database query from `optionccom_parish` works). Pilot / Staging / Live: a database user for the API's login in `optionccom` with SELECT on the read objects and INSERT / UPDATE / DELETE only on the written tables of section 0.1, granted by the DBA; listed in `06-cutover.md`. No credential is written in any file.

## A. New portal -> OLD DB (write path)

### A.1 One local transaction, one procedure

Both databases are on the same SQL Server instance, so a statement in `optionccom_parish` can write `optionccom` through a synonym inside the same local transaction (no distributed transaction, no MSDTC). `IDapperHandler` has no transaction across calls (checked: `QueryAsync`, `ExecuteAsync`, `QueryMultipleAsync` only), so the transaction lives where it already lives today: inside the feature's `Manage` procedure (`SET XACT_ABORT ON`, `BEGIN TRY` / `BEGIN TRANSACTION`). The new version of a procedure that saves an overlapping entity (`usp_Diocese_UpdateProfile`, `usp_Parish_Manage`, `usp_Vicariate_Manage`, `usp_Person_Manage`, `usp_Staff_Manage`, `usp_Announcement_Manage`, and the import procedures):

1. writes the new row exactly as today;
2. writes the extension row when the request carried the extra fields;
3. `IF` the row is linked, or the diocese is linked and the record must exist in the school system (A.3), `EXEC Diocese.usp_Legacy{Entity}_Push` in the same transaction;
4. commits. Any failure in step 3 throws and rolls back steps 1 and 2: both databases change or neither does. The service maps the push's typed failures to messages (A.5).

For an unlinked diocese step 3 never runs, so the behaviour, results and messages of today's procedures are unchanged (S3). The existing API save endpoints gain one optional `legacy` object in their DTOs (the extra fields); a client that does not send it behaves as today.

### A.2 What each push reproduces (the old portal's side effects)

| Push | Writes in `optionccom` | Old-portal rules reproduced (read from its procedures) |
|---|---|---|
| Diocese | `dbo.Diocese` (update only: OptionC creates dioceses) | phone and fax stripped to letters and digits; only the 8 profile columns of 02 section 3.1 |
| Parish | `Diocese.ParishList` (insert or update), `Diocese.ClergyParishes` | `DioID`; state as `StateList.ID`; denormalised `Pastor` text rebuilt like `Diocese.getClergyName`; on insert a `ClergyParishes` row for the pastor; on a pastor change the missing row is added (also when the old pastor was NULL, which the old update missed); delete = `IsDeleted = 1` |
| Vicariate | `Diocese.Vicariates` (name), `ParishList.DeaneryID` of its parishes | link by name (Q-M3 default) |
| Clergy | `Diocese.Clergy` (insert or update), `Diocese.ClergyParishes` (replace) | type 1 for roles 6, 11, 12 and 5 for role 4; status 1 while active; `UpdatedDateTime`; the old update replaced every parish association, the push does the same for the linked parishes only (parishes of another diocese are never written) |
| User | `Diocese.Users` (insert or update); `Access.Logins` + `Access.SiteLogins` (site 1, **no password**) only when the user must be a school-group member (Q-M5) | `DioID`; delete = `IsDeleted = 1` and `UserName = NEWID()` as the old delete; `LastUserUpdate`; `IsLoginDisabled` left as it is (the old portal is retired) |
| Announcement | `dbo.Notifications` (`NotificationTypeID = 2`, `AffiliationID`), `dbo.NotificationTargets` (replace) | title max 100; content HTML-encoded with line breaks as `<br>`; `EndDate` required; cancel before start = soft delete, after start = `CancelledDate`; targets: diocese users row (only `DioceseID`), schools / all Catholic (-1, type 1) / all Religious Ed (-1, type 2) / school group x user type 9 or 4, only schools and groups of the diocese (as `dbo.generic_insertNotification`) |

Each push first compares the legacy row's current hash with `LegacyLink.LegacyHash`. A difference means the school system changed the row after the last sync: the push logs a conflict (C) and then writes (the save is the newest write).

### A.3 When a new record is created in `optionccom`

| Entity | Created in `optionccom` when | Else |
|---|---|---|
| Diocese | never (OptionC creates dioceses; the go-live links them) | - |
| Parish, mission parish | a parish is added in a linked diocese (the school system lists parishes: 8 school-system references) | - |
| Vicariate | a vicariate is added in a linked diocese | - |
| Pastor | a pastor is added in a linked diocese | - |
| Staff user | a staff member is added in a linked diocese | - |
| Announcement | the audience includes diocese users (-2) or a school target | not written (02 section 3.5) |
| "Not Yet Linked" completion | the user completes a legacy row: the save links to the existing legacy row (`@LegacyId`), never inserts a second one | - |

### A.4 Edits made in other new portals (reconcile)

`dbo.Diocese` is also edited by the ParishAcutis portal and `dbo.Parish` by the Parish portal; their code is not changed (S3). The sync run's first step pushes every linked row whose new `UpdatedAt` is later than `LegacyLink.PushedAt` (the Diocese portal's own saves set `PushedAt` in their transaction, so only other portals' edits are left). Lag: at most one interval (5 minutes by default).

### A.5 Failures the user sees

| Case | Answer |
|---|---|
| A value does not fit the school system (linked record) | 422, field message, e.g. "Name Must Be 50 Characters Or Fewer For The School System." (Title Case, `DioceseMessageCatalog`); nothing saved |
| A value cannot be stored in the school system's code page (characters outside Windows-1252) | 422, field message; nothing saved |
| `optionccom` unavailable or a legacy constraint fails | 503 "The School System Could Not Be Updated. Please Try Again."; nothing saved; the error is logged |

### A.6 If the databases ever move to different servers

Not built (same instance confirmed). The swap point is the body of the six push procedures and of the in-place procedures: the push bodies would insert a row into `Diocese.LegacyOutbox` (entity, new id, created at) in the same transaction, and the worker would apply it to the other server with retries, a processed-row id and the error log. Because every push sends the whole current state, re-applying a row is idempotent. The in-place features would need a second connection string and are the larger change; the owner is told before any server move.

## B. OLD DB -> new portal (read path)

### B.1 Strategy per entity

| Data | Strategy | Lag | Why |
|---|---|---|---|
| Schools and their flags (`dbo.Organization`), school users, students, families, enrolment, attendance, grades, admissions, every report source | **read in place** at request time | none | school-owned, tens of millions of rows, only displayed |
| School groups, PD / training, data requests and submissions, file library, School Days approvals, saint of the day, notification read receipts | **read and write in place** | none | shared with the school system; one store (Q-L1) |
| Old-owned display fields of overlapping entities (diocese short name, time zone, `EnableRemoteSchoolLogin`; parish combined name and mass-card flags; clergy title, origin, contact-list flag) | **read in place** through the link in the GET procedure | none | nothing to copy |
| Legacy rows not linked yet (parishes, clergy, users of a linked diocese) | **read in place** in the "Not Yet Linked" tabs | none | a row the school system or OptionC adds shows up at once |
| Both-owned fields of linked rows (02 section 3: diocese, parish, vicariate, clergy, user, announcement) | **hash poll** every interval (B.3), applied to the new tables | one interval | other new portals read `dbo.Diocese` / `dbo.Parish` directly, so the change must land in the new tables |

### B.2 Who changes the overlapping tables in the school system

Not fully determined: the catalogue scan of every procedure of `optionccom` that writes these tables was stopped (it ran over two minutes on the development server). Known writers from the inventory: OptionC's internal admin site writes `dbo.Diocese` (`NewViper.diocese_updateDiocese`) and `Diocese.Users` (`NewViper.diocese_insertStaff`, `diocese_updateStaff`); the school system reads parishes and notifications (8 and 11 references). The hash poll of B.3 does not depend on knowing the writers: it sees every change, whoever made it.

### B.3 The pull (hash poll)

Step 2 of the sync run, per entity, set-based:

1. compute `HASHBYTES('SHA2_256', CONCAT_WS('|', <mapped legacy columns>))` for every linked row (joined through `Diocese.LegacyLink`, primary-key seeks; about 40,000 links if every diocese were linked: 18,535 parishes + 13,600 clergy + 6,926 users + 189 dioceses at most);
2. rows whose hash differs from `LegacyHash`: convert and update the new row (and the extension) in one transaction per entity, set `LegacyHash`, `PulledAt` and `PushedAt` = the `UpdatedAt` it wrote;
3. a legacy row soft-deleted by the school system -> the new row is soft-deleted the same way (only for Both-owned entities); a legacy row hard-deleted -> `IsLegacyMissing = 1`, a log line, the new row is kept;
4. counts and errors go to `Diocese.LegacySyncLog`; a failing entity does not stop the others and is retried on the next run (the pull is state based, so a retry is safe).

Change Tracking on `optionccom` would replace the hash scan with "rows changed since version N", but it needs `ALTER DATABASE optionccom SET CHANGE_TRACKING` and `ALTER TABLE ... ENABLE CHANGE_TRACKING` on five tables the school system writes: a change to the old database that the master prompt allows only with approval. The hash poll needs none and its cost is small at these volumes. **Recommendation: hash poll now; Change Tracking only if the owner approves it later.** `rowversion` / modified-date polling is not usable: `dbo.Diocese` and `Diocese.ParishList` have no modified-date column.

### B.4 No sync loops

| Path | Why it cannot loop |
|---|---|
| Push -> pull | the push stores the hash of what it wrote; the next pull sees the same hash and does nothing |
| Pull -> push | the pull writes the new tables directly (not through the `Manage` procedures), so no push runs; it also sets `PushedAt` to the `UpdatedAt` it wrote, so the reconcile skips the row |
| Safety net | the pull sets `SESSION_CONTEXT(N'LegacySyncSource') = 'pull'`; every push procedure returns at once when it sees it. Each log row carries its source (`portal`, `reconcile`, `pull`) |

## C. Conflicts

1. **Ownership decides first** (02 section 3): Old-owned fields are never written by the new portal; New-owned fields are never pulled; only Both-owned fields can conflict.
2. **Order inside a run:** reconcile (push other portals' edits) before pull, so a row with an edit waiting on both sides is resolved in one place.
3. **Rule: last write wins, every conflict logged.**
   - A Diocese-portal save is synchronous, so it is the newest write: when the push finds a legacy hash different from `LegacyHash`, it writes `LegacySyncConflict` (both versions as JSON, rule "portal save wins") and overwrites.
   - In the reconcile, the same check runs; the newer side wins: the legacy modified time where the table has one (`Diocese.Clergy.UpdatedDateTime`, `Diocese.Users.LastUserUpdate`, `dbo.Notifications.UpdatedDateTime`), otherwise the new row's `UpdatedAt` against the time the legacy change was first seen. The losing values are kept in the conflict row.
4. **Field level, not row level, in the log:** the conflict row lists only the fields that differ, so an administrator can re-apply a lost value. A Conflicts list for administrators can be added in the build (Q-S3).

## D. Login and permissions

### D.1 Sign-in

- Diocese users sign in to the new portal as today: e-mail + password, JWT issued by the Diocese service (D1), the role and diocese from the token. The legacy diocese picker and user-name sign-in are not reproduced; the legacy user name is kept in `StaffLegacyProfile.UserName` for search and display (proposal; Q-S1).
- Credentials are owned by `optionccom_parish` only. No password, hash or encrypted value is read from or copied to `optionccom` (`dbo.DecryptUserPassword` is never called). The old logins are site 1 only (625 of 625), the retired portal itself, so no other system loses anything.
- A legacy user reaches the new portal through the Staff page: a linked record (backfill) or a "Not Yet Linked" record completed with **Create Login** (login e-mail and an initial password, the existing Staff rules), then the user changes it in My Profile; once SMTP values exist, the existing Forgot Password page also works. Nobody gets access without an administrator's action.

### D.2 Permissions (owned by the new portal)

Enforced by the existing mechanism: `[FeatureAccess(DioceseFeature.X)]` on every action and the global `FeatureAccessFilter`, which reads the role's right from the database **before every action** (GET needs Read Only or Read/Write, other verbs Read/Write). The master prompt names ASP.NET Core policy requirements and handlers; the repository's filter does the same job (a requirement per feature, checked per request), so it is mirrored instead of adding a second mechanism (CLAUDE.md: mirror the existing pattern and report the conflict). **A revoked right takes effect on the next request (0 minutes).**

New menu features (`Diocese.ModuleFeature`, ids after the current 44, and `DioceseFeature` constants):

| Legacy permission | New feature |
|---|---|
| 5000 General | any signed-in user (no feature) |
| 5001 Manage permissions | existing User Rights |
| 5002 Update diocese profile | existing Diocese Details (Read/Write) |
| 5003 Parish add / update / delete | existing Parishes (Read/Write) |
| 5004 Notifications, 5005 Send to diocese users | existing Announcements + new **School Announcements** (the school targets) |
| 5006 School groups | **School Groups** |
| 5007 Manage users | existing Staff |
| 5013 Training events | **Training Events**, **PD Certification Periods** |
| 5014 Catholic school list, 5016 Religious Ed schools | **Catholic Schools**, **Religious Ed Schools** |
| 5008 to 5011, 5017 to 5020 Directories (staff, students, parents, alumni per school type) | **eight directory features** under one "School Directories" menu parent (the old portal defined them and never checked them; the new one checks them) |
| 5012, 5021 Login to school | **Login To Catholic School**, **Login To Religious Ed School** |
| 5015, 5022 Reports | **Catholic School Reports**, **Religious Ed Reports** |
| 5023 Manage clergy | existing Pastors (+ the Clergy Directory tab) |
| 5024 Manage files | **File Library** |
| 5025 Add data request, 5026 Approve data request | **Data Requests**, **Data Request Approval** |
| 5030 Scholarship | Deferred (S4) |
| 5035 / 5036 Create / view ad hoc reports | existing Custom Reports (Read/Write / Read Only) |
| 5037 Update diocese user id | Dropped (never implemented, Q-R4) |
| 5038 Student search | **Student Search** |

Backfill per diocese: each of the 12 legacy groups used becomes a diocese role (`dbo.Role`, diocese-own) with the rights of the table; a user with custom grants gets a role per distinct grant set; linked users get the roles (`dbo.UserRole`). Nothing is written back (02 rule 5).

### D.3 Access the school grants (owned by `optionccom`, read live)

Every school query goes through one table function, `Diocese.fn_LegacySchoolScope(@LegacyDioceseId, @LegacySiteLoginId, @OrganizationTypeId)`, over `Diocese.LegacyOrganization` and the school-group synonyms: `DioID`, `IsDioceseSchool = 1`, not a demo / "Available School" row, the user's school groups. Student, staff, enrolment and directory data additionally require `ShareDataWithDiocese = 1`; contact fields require `OptionCCustomer = 1`. Because the flags are read at request time, **a school that turns sharing off is hidden on the next request (0 minutes)**. The ids passed are the token's diocese and user mapped through `Diocese.LegacyLink`, never values from the request.

### D.4 Login to School (Q-A2 yes)

`POST School/LoginToSchool` with the school id (no user id from the browser):

1. feature Login To Catholic School or Login To Religious Ed School, Read/Write;
2. the school is in `fn_LegacySchoolScope` for the caller; the school's `AllowDioceseLogin = 1` and the diocese's `EnableRemoteSchoolLogin = 1`, read live;
3. the school's administrator account is chosen as the old `Diocese.GetSchool` meant to (principal, else an administrator), with the `OrgID` type defect fixed;
4. one `Access.LoginTransfer` row is inserted through the synonym (the school site already consumes and deletes it: `SIS.Login_UserAuthenticate`, `dbo.System_DoLogin`, `Access.getUserIDByLoginTransferID`; checked); an audit row `Diocese.SchoolLoginAudit` (caller, school, target account, token, time) is written in the same transaction;
5. the answer is the school site's address `LegacySync:SchoolSiteBaseUrl` + `/auto-login?token=...`.

Expiry: the school site never checks a token's age (checked in the three procedures above), and its code is not changed. The sync run's sweep therefore deletes every token this portal issued that is older than `LegacySync:SchoolLoginTokenMinutes` (default 2) and still unused; a deleted token cannot sign in. The worker interval for the sweep is 60 seconds (separate from the 5-minute pull).

### D.5 Tokens from OptionC (Q-A3) - **Blocked** (2026-11-18)

The old portal accepted `Access.LoginTransfer` tokens issued by OptionC staff tools at `/auto-login`. The new `modules/auto-login` page gains a second source: the API consumes the legacy token (delete-on-read, refused when older than 2 minutes by its `InsertedDateTime`), maps its user to a linked new user, and issues the JWT; an unlinked user is refused.

**Not built.** While building step 1 it was found that no procedure of `optionccom` issues tokens for diocese users, and that `Access.LoginTransfer.UserID` holds school-user ids and diocese-user ids in the same column with nothing to tell them apart. Accepting legacy tokens could therefore sign a school token in as the diocese user who happens to have the same number. The item stays Blocked until the owner names the issuer of diocese tokens; then a discriminator (for example its `DestinationUrl` or `LoginMode`) can be checked.

## 1. Settings (names only)

`LegacySync:Enabled`, `LegacySync:IntervalSeconds` (300), `LegacySync:SweepIntervalSeconds` (60), `LegacySync:SchoolSiteBaseUrl`, `LegacySync:SchoolLoginTokenMinutes` (2), in the four appsettings files of the Diocese API (`<set-at-deployment>` outside Development). The legacy database name is a sqlcmd variable of the synonym script, not an application setting.

## 2. Build order (Phase 4, per the master prompt)

1. Synonyms, `LegacyLink`, logs, extension tables, push procedures, sync run, worker, settings (infrastructure).
2. Backfill scripts (`Source/Database/1.GoLiveScript` style, run by hand per diocese, never automatically).
3. Authentication additions (legacy token), permissions (new features, role backfill), `fn_LegacySchoolScope`.
4. **CHECKPOINT 4** before any feature.
5. Features in the priority order of 02 section 2 (P1, then P2, then P3).

## 3. Tests this design must pass (Phase 5)

- Each push: the `optionccom` rows equal what the old portal's procedure writes for the same input (compared on a test copy).
- A change made in `optionccom` appears in the new portal after one run; a change in another new portal appears in `optionccom` after one run.
- No loop: push then run, and pull then run, leave no further change and no duplicate row.
- Failure: a push against an unavailable or failing `optionccom` rolls back the new save; a failing pull entity is retried on the next run.
- Revocation: a removed right is refused on the next request; a school that stops sharing disappears on the next request; a Login to School token older than 2 minutes no longer exists.

## 4. Open questions for checkpoint 3

| # | Question | Proposed default |
|---|---|---|
| Q-S1 | Legacy users sign in with their e-mail only (no legacy user-name sign-in)? | yes |
| Q-S2 | Hash poll instead of Change Tracking on `optionccom` (no change to the old database)? | yes; Change Tracking only with a later approval |
| Q-S3 | A Conflicts list page for administrators, or the log table only? | log table now, page later |
| Q-S4 | Pull interval 5 minutes and token sweep 60 seconds? | yes |
| Q-S5 | Eight separate directory features (as the legacy permissions) or two (one per school type)? | eight, as the legacy permissions |
| Q-S6 | A production database user for the API in `optionccom` with the rights of 0.2 (DBA task at cutover)? | yes |

## 5. Deviations from the master prompt (for the record)

| Prompt | This design | Why |
|---|---|---|
| `LegacyDbContext` (EF Core), `ILegacySyncWriter` in C# | procedures over synonyms; the six push procedures are the single writer | the repository has no Entity Framework and keeps SQL in procedures (S2) |
| ASP.NET Core policy requirements and handlers | the existing `FeatureAccessFilter` (per-request database check) | mirror the existing pattern |
| Copy synced data into the new database | only overlapping entities are synced; school-shared old-only data is used in place | Q-L1 |
| Change Tracking poller | hash poll | no change to `optionccom` without approval (Q-S2) |
| GlobalId columns | `Diocese.LegacyLink` | 02 section 4 |

## 6. Evidence of this session

- Same instance and collation: both databases `SQL_Latin1_General_CP1_CI_AS`; a cross-database `SELECT` from `optionccom_parish` into `optionccom` works with the development login.
- `IDapperHandler`: no transaction across calls (`Source/Backend/src/Shared/CatholicConnect.Persistence/Handlers/IDapperHandler.cs`); no `BackgroundService` exists in `Source/Backend/src`.
- `Access.LoginTransfer` (`LoginTransferID`, `UserID`, `DestinationUrl`, `InsertedDateTime`, `ImpersonatingUserID`, `LoginMode`; 83 rows, oldest 2026-09-29): consumed and deleted by `SIS.Login_UserAuthenticate`, `dbo.System_DoLogin`, `Access.getUserIDByLoginTransferID`, none of which checks the age.
- Legacy states: 56 of 56 ids and codes equal the new `dbo.State` (02 section 3.1).
