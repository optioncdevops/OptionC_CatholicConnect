---
name: database-architecture-map
description: How the Catholic Connect SQL Server data layer is set up today and what it still lacks. Use this skill whenever you need to add or change a table, column, stored procedure, raw T-SQL query, SQL parameter name, connection string or audit/log table - it covers the two databases (CatholicConnect for business data, CatholicConnect_AuditLog for the Serilog tables), the Source/Database script folders (1.GoLiveScript, 2.Script), Dapper through IDapperHandler with the three per-service Infrastructure files QueryText.cs (T-SQL text), StoredProcedure.cs (procedure names) and Params.cs (SQL parameter names), the audit tables Serilog creates on its own, the domain objects the schema will have to hold (not provided yet), and the decisions still open. Read it before touching anything the database sees.
---

# Catholic Connect Database Reference

Reference for the SQL Server data layer as the code stands. **The business schema has started with the Diocese Portal migration and continues with the Acutis Portal migration**: scripts 001 to 032 (schemas, the shared `dbo` master tables including parishes, the Diocese menu and rights, the Diocese procedures, the Acutis roles, menu rights, sign-in procedures, user profile, user and lookup procedures, the support-data schema changes and procedure, the diocese administration: administrator link, default rights, procedure, list indexes) are applied to the development database `optionccom_parish` (2026-11-09); apply them with `sqlcmd -C -I -b` (`-I` = QUOTED_IDENTIFIER on, needed by the filtered indexes); Pilot, Staging and Live have none yet. This note records the plumbing that exists, the rules to follow when the schema is created and the decisions still open. How the services call the database is in `.claude/architecture/Platform/backend/SKILL.md`. **There is no Entity Framework in this solution**: no DbContext, no entities, no migrations, no scaffold; every access is Dapper through `IDapperHandler`.

## 1. Databases

| Database (committed placeholder name) | Connection key | Used by | Purpose |
|---|---|---|---|
| `CatholicConnect` | `ConnectionStrings:ConnString` | the six services (`IDapperHandler`) | Business data. Empty today |
| `CatholicConnect_AuditLog` | `ConnectionStrings:AuditLogDB` | Serilog SQL Server sinks of the six services (the gateway passes no connection string, so it logs to console and file only) | Log and audit tables, created by the logger at startup. Never read by the application |

- SQL Server, managed with SQL Server Management Studio. Development connection strings use Windows authentication on `localhost` (`Server=localhost;Database=CatholicConnect;Trusted_Connection=True;TrustServerCertificate=True`); Pilot, Staging and Live hold `<set-locally>` placeholders for the user and password. Supply the real values with `dotnet user-secrets` or the environment variables `ConnectionStrings__ConnString` / `ConnectionStrings__AuditLogDB`.
- The connection key names are the constants `DBConnectionName.ConnString` and `DBConnectionName.AuditLogDB` (`CatholicConnect.Unified/Constant.cs`).
- Packages: `Microsoft.Data.SqlClient` 7.1.1 and Dapper 2.1.89 (`CatholicConnect.Persistence`), `Serilog.Sinks.MSSqlServer` 10.0.0 (`CatholicConnect.Core`); `System.Security.Cryptography.Pkcs` 10.0.13 is pinned in both because SqlClient pulls in a 9.0.x version with known advisories that fail the build (warnings are errors).

## 2. Schemas, tables and stored procedures

**All SQL lives in `Source/Database/`, in two folders** (rules in `Source/Database/README.md`): `2.Script/` holds every schema, table, index, constraint, view, function, stored procedure and seed row as numbered, re-runnable T-SQL scripts `{NNN}_{Schema}_{Topic}.sql` (one sequence for the whole database `CatholicConnect`, applied in number order, never edited once applied; a procedure change is a new script with `CREATE OR ALTER PROCEDURE`), with the script index in `2.Script/README.md`; `1.GoLiveScript/` holds one-time, destructive go-live scripts. When the first tables and procedures are created, record here, per schema: the tables, keys, foreign keys, the procedures that touch them, and the script that holds the current definition.

### 2.0 Schema index (keep in step with the service notes)

One row per schema. The tables, procedures and columns of a service are section 2 of its own `database/SKILL.md`; **this index lists only the scripts and counts**, so a new object is recorded in both places (rule 1 of `.claude/architecture/README.md`) and in `Source/Database/2.Script/README.md`.

| Schema | Own notes | Tables | Procedures | Scripts |
|---|---|---|---|---|
| `ParishAcutis` | `../../ParishAcutis/database/SKILL.md` | 5 | 10 (+ 1 table type) | `040_ParishAcutis_LiturgyReading.sql` (`LiturgyReading`, filtered unique date index, title list index), `041_ParishAcutis_LiturgyReading_Manage.sql` (`usp_LiturgyReading_Manage`, ActionId 1 to 6), `020_ParishAcutis_ModuleFeature.sql` (`ModuleFeature`, `ModuleRight`), `021_ParishAcutis_Authentication.sql` (3 procedures), `022_ParishAcutis_UserProfile.sql` (`UserProfile` + the filtered list indexes on `dbo.UserAccount`), `023_ParishAcutis_User.sql` (`usp_User_Manage`, ActionId 1 to 7), `024_ParishAcutis_Lookup.sql` (`usp_Lookup_Manage`, 1 and 2), `025_ParishAcutis_UserStatusIndex.sql` (narrow status index), `027_ParishAcutis_SupportData.sql` (`usp_SupportData_Manage`, ActionId 1 to 6 over `dbo.Role`, `dbo.Country`, `dbo.State`), `029_ParishAcutis_DioceseDefaultRight.sql` (`DioceseDefaultRight`, 340 rows), `030_ParishAcutis_Diocese.sql` and `032_ParishAcutis_Diocese_V2.sql` (`usp_Diocese_Manage`, ActionId 1 to 8: creates a diocese with its administrator, settings and rights in one transaction), `033_dbo_Parish_AcutisAdmin.sql` (`dbo.Parish.IsMemberRegistrationEnabled`, the `IX_Parish_AcutisList*` indexes, `IX_UserAccount_ParishUsers`) and `034_ParishAcutis_Parish.sql` (`usp_Parish_Manage`, ActionId 1 to 8: creates a parish with its administrator and clergy in one transaction; applied to the development database on 2026-11-10), `035_Diocese_DioceseProfile_NameConflict.sql` (`Diocese.usp_Diocese_UpdateProfile` version 2), `036_ParishAcutis_UserRight.sql` (`ParishAcutis.UserRightType` and `usp_UserRight_Manage`, ActionId 1 to 4: the User Rights screen for the Acutis and Diocese portals, the rights saved from a table-valued parameter in one transaction), `037_dbo_Parish_StateOptional.sql` (`dbo.Parish.StateId` nullable), `038_ParishAcutis_Parish_V2.sql` (`usp_Parish_Manage` version 2: the state is required only when the country has states), `039_Diocese_Parish_StateOptional.sql` (`Diocese.usp_Parish_Manage` version 2: the parish read uses a `LEFT JOIN` to the state); go-live `1.GoLiveScript/002_ParishAcutis_FirstAdministrator.sql` |
| `EventAcutis` | `../../EventAcutis/database/SKILL.md` | 0 | 0 | `001_dbo_Schemas.sql` (schema only) |
| `Diocese` | `../../Diocese/database/SKILL.md` | 4 | 9 | `007_Diocese_Setting.sql`, `008_Diocese_ModuleFeature.sql`, `009_Diocese_Authentication.sql`, `010_Diocese_DioceseProfile.sql`, `011_Diocese_Vicariate.sql`, `014_Diocese_Authentication_PortalAccess.sql`, `015_Diocese_Vicariate_InUse.sql` (new versions of earlier procedures), `016_Diocese_Parish.sql`, `017_Diocese_MissionParish.sql` |
| `Parish` | `../../Parish/database/SKILL.md` | 0 | 0 | `001_dbo_Schemas.sql` (schema only) |
| `Event` | `../../Event/database/SKILL.md` | 0 | 0 | `001_dbo_Schemas.sql` (schema only) |
| `Donor` | `../../Donor/database/SKILL.md` | 0 | 0 | `001_dbo_Schemas.sql` (schema only) |
| `dbo` (common) | this note | 9 | 0 | `001_dbo_Schemas.sql` (schemas), `002_dbo_Reference.sql` (`Country`, `State`), `003_dbo_Diocese.sql`, `004_dbo_Role.sql`, `005_dbo_UserAccount.sql` (`UserAccount`, `UserRole`), `006_dbo_Vicariate.sql`, `012_dbo_UserAccount_PortalAccess.sql` (columns), `013_dbo_Parish.sql` (`Parish`, `ParishClergy`), `037_dbo_Parish_StateOptional.sql` (`Parish.StateId` nullable), `018_dbo_Parish_FilteredIndexes.sql`, `019_dbo_Role_Acutis.sql` (role type 4 and roles 36 to 40, column `UserAccount.HasAcutisPortalAccess`), `026_dbo_SupportData_Schema.sql` (`CK_Role_RoleType` allows 2 = parish role, audit columns on `Country` and `State`, `UX_Role_RoleType_Name`, `UX_State_CountryId_Name`, `IX_Role_Name`, `IX_State_Name`), `028_dbo_Diocese_AdminUser.sql` (`dbo.Diocese.AdminUserId` = the portal administrator account, `FK_Diocese_AdminUser`, unique `UX_Diocese_Name`, `IX_UserAccount_DioceseUsers`), `031_dbo_Diocese_ListIndexes.sql` (`IX_Diocese_List*`); go-live `1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql` |

### 2.1 Tables created by the logger (the only tables that exist by code)

Created automatically, per host, when `AuditLogDB` is reachable at startup (`AutoCreateSqlTable = true`, see `SerilogExtension`). `{LogName}` is `Gateway` (no database sinks), `ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event` or `Donor`.

| Table | Receives | Columns |
|---|---|---|
| `{LogName}_audit_log` | events carrying a `ChangeData` property (written with `BaseController.AuditSeriLog`) | `id`, `message`, `level`, `timestamp`, `exception`, `user_id`, `controller_name`, `action_name`, `change_data` |
| `{LogName}_error_logs` | level Error | `id`, `message`, `level`, `timestamp`, `exception`, `user_id`, `action_name` |
| `{LogName}_warning_logs` | level Warning | same as error logs |
| `{LogName}_debug_logs` | level Debug | same as error logs; **always empty**, because the minimum level is Information |

Up to 4 tables per service, 24 in total once the six services have started against a reachable database. The database user must be allowed to create tables. If the database cannot be reached within 3 seconds the host starts anyway with console and file logging only (`serilogs/{LogName}_.log`). **The table creation has not been run against a real SQL Server yet** (none was available when the project was set up): start one service against a reachable `AuditLogDB` and record the result here.

## 3. Dapper, QueryText, StoredProcedure and Params

- `IDapperHandler` / `DapperHandler` (`CatholicConnect.Persistence/Handlers`, registered `Scoped` in every `ServiceExtension`): `QueryAsync<T>`, `QueryFirstOrDefaultAsync<T>`, `QuerySingleAsync<T>`, `ExecuteScalarAsync<T>`, `ExecuteAsync`, `QueryMultipleAsync` (the callback reads the grids while the connection is open). Each call opens and disposes its own `SqlConnection` on `ConnString`; command timeout **300 s**; `DefaultTypeMap.MatchNamesWithUnderscores = true`, so a snake_case alias also fills a PascalCase property. It throws `InvalidOperationException` when `ConnString` is missing. Pass `CommandType.StoredProcedure` to call a procedure.
- Each service's Infrastructure project has three static classes of `const string` next to its repository, all empty today:
  - `StoredProcedure.cs`: procedure names, schema-qualified (`{Service}.usp_{Feature}_Manage`, or `dbo.usp_...` for a procedure common to all services); one constant per procedure named `{Feature}Manage` or `{Feature}{Purpose}`.
  - `Params.cs`: SQL parameter names with the leading `@`, the only place a parameter name is written, grouped in nested static classes like the message catalog: `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`, and any parameter two or more controllers of the service share) and one `Params.{Controller}` per API controller, named like the controller without the suffix (`Params.Deanery` for `DeaneryController`). A parameter is declared once.
  - `QueryText.cs`: T-SQL text for statements that are not worth a procedure; named parameters only, never string concatenation, explicit columns, never `SELECT *`.
- Stored procedures are the normal path. A procedure that changes more than one table wraps the work in one transaction (`SET XACT_ABORT ON`, `BEGIN TRY` / `BEGIN TRANSACTION` / `COMMIT`, `BEGIN CATCH` / `ROLLBACK` / `THROW`), so the service never half-commits. The read/write procedure of a feature serves several actions and is selected by `@ActionId` (section 3.1).
- Result columns map to Result properties by name; use PascalCase column names or aliases.
- Every procedure and table is created by a numbered script in `Source/Database/2.Script`; never in a backend project.

### 3.1 Schemas, object names and ActionId (decided; backend-api-standards rule 0.25)

- **Schema.** A table, view, function or stored procedure common to all the applications is created in `dbo`; any other object is created in the schema named after the API service that owns it: `ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event`, `Donor`. Never a service-specific object in `dbo`, never an object in another service's schema, never an object without its schema name. Script `001_dbo_Schemas.sql` creates the six schemas (`IF NOT EXISTS`); script file names carry the same schema, `{NNN}_{Schema}_{Topic}.sql`.
- **Names** (PascalCase, meaningful, never `sp_`): table `{Schema}.{Feature}` (singular); view `{Schema}.vw_{Name}`; function `{Schema}.fn_{Name}`; procedure `{Schema}.usp_{Feature}_{Purpose}`; `PK_{Table}`, `FK_{Table}_{ReferencedTable}`, `UX_{Table}_{Columns}`, `IX_{Table}_{Columns}`, `DF_{Table}_{Column}`.
- **ActionId.** The read/write procedure of a feature is `{Schema}.usp_{Feature}_Manage` and takes `@ActionId int` as its first parameter; the procedure branches on it and `THROW`s on an unknown value. The value is always a member of `CatholicConnect.Unified.Enums.DefaultNumber` (`(int)DefaultNumber.One`, ...), never a literal; `NegativeOne` and `Zero` are not used, so one procedure has at most 18 actions. **ActionIds are in order**: they start at `One` and run 1, 2, 3, ... with no gap and no reuse, the procedure branches and its header list them in ascending order, a new action takes the next free number and an applied number is never renumbered or reassigned. Default meaning in every procedure: `One` insert, `Two` update, `Three` delete, `Four` get by id, `Five` get list; `Six` and above are feature-specific and listed in the header comment of the procedure script. A procedure for a distinct job (report, export, batch) is `{Schema}.usp_{Feature}_{Purpose}` and takes `@ActionId` only if it serves more than one action.
- The parameter constant is `Params.Common.ActionId = "@ActionId"` (present in every service); the `StoredProcedure.cs` constant holds the schema-qualified name.

### 3.2 Query performance and server-side lists (decided; backend-api-standards rule 0.28)

- **Every list is paged in SQL.** The query DTO inherits `PagedQueryDTO` (`PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`, all in `CatholicConnect.Unified/Models`; the five `Params.Common` constants `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending` map them), `PagedQueryDTOValidator` (`CatholicConnect.Core`) rejects out-of-range values (page size 1 to 100), the list action of the procedure (`ActionId` Five by default) uses `ORDER BY ... OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY` and returns the total count as a **second result set**, and the repository reads both with `QueryMultipleAsync` into `PagedResult<T>` (`Items`, `TotalCount`, `PageNumber`, `PageSize`): one round trip, the same shape the frontend table binds to.
- **Sorting and search.** `SortBy` is never concatenated into SQL: the procedure maps it to a column with a `CASE` whitelist, with a unique tie-breaker (`Id`) last. Search is a prefix match (`LIKE @Search + N'%'`) so it can use an index.
- **Indexes.** Created in the same script as the table: every foreign key, every filter / join / sort column of a list procedure, every unique business key; one covering index (`INCLUDE`) per hot list. The procedure header names the indexes it relies on.
- **Query shape.** SARGable predicates (no function or conversion on a column), parameter types and lengths equal to the column types (`size:` on string parameters), no `SELECT *`, no cursor or row loop, no scalar function over many rows, no N+1, no `WITH (NOLOCK)`.
- **Proof.** Test every list and search procedure on at least 100,000 seeded rows and read the actual execution plan (no large scan, no avoidable key lookup, no implicit conversion); record the check in the script header.

## 4. The domain the schema has to hold

**Not provided yet.** The six services are ParishAcutis, EventAcutis, Diocese, Parish, Event and Donor; their tables, rules and screens are to be supplied by the owner. When they are, list here, per service, the domain objects (what each carries, who owns it) before designing any table.

## 5. Decisions to take before the first table

1. **Key types: decided** (decision D5 of `Doc/Migration/DiocesePortal/README.md`): `int IDENTITY` (the legacy keys are `int`, `UserContextData.UserId` is `int`); reference lists seeded from the legacy database keep their legacy ids. Business reference numbers must be generated by the server in one place, never by the client.
2. **Schemas: decided** (section 3.1): `dbo` for objects common to all services, otherwise the schema named after the owning service (`ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event`, `Donor`). Still to decide: which objects are common (shared reference data, audit and utility objects), and the schema of the objects of the group libraries `DPCommon` (Diocese, Parish) and `EDCommon` (Event, Donor): they are common to two services only, so neither `dbo` nor a service schema fits as written; settle it (and update rule 0.25) before the first object of a group library.
3. **Soft delete, audit columns and concurrency.** Choose the common columns (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `IsDeleted`, a `rowversion` column) once. Column naming: PascalCase, matching the Result properties.
4. **Money and dates.** `decimal(18,2)` with an explicit currency column when money exists; never floating point. Dates: `datetime2` in UTC, deadlines evaluated on the server clock.
5. **Who owns which table**: write the owner service next to each table in section 2 and let other services read it only through the owner's API, or accept shared-database coupling consciously.
6. **Scripts.** Decided: `Source/Database/2.Script/` and `1.GoLiveScript/`. Still to decide: whether Pilot, Staging and Live are applied by hand or by a pipeline.
7. **Seed and reference data**: which lists are reference data (statuses, roles, dioceses, ...) and where they come from.

## 6. Gotchas and open items

1. Committed connection strings for Pilot, Staging and Live hold placeholders; replace them from outside source control before those environments exist (see backend note, section 7).
2. `AuditLogDB` is optional for startup, so a missing or unreachable database silently drops the audit tables; check the console for the `[Serilog] WARNING` line when audit rows are expected.
3. `CatholicConnect_AuditLog` and `CatholicConnect` are two databases on one server by default; nothing prevents pointing both keys at the same database (then the log tables sit beside the business schema).
4. The audit tables have no retention. Daily log files keep 30 days; the database tables grow without limit.
5. `TrustServerCertificate=True` in the Development connection strings is for a local server only; real environments use a trusted certificate.
