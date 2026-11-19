# Catholic Connect Database Reference

> **Scope:** How the Catholic Connect SQL Server data layer is set up today and what it still lacks.

Reference for the SQL Server data layer as the code stands. **The business schema has started with the Diocese Portal migration and continues with the Acutis and Parish Portal migrations** (Parish: scripts 053 to 069, the menu, rights and sign-in, administration, church profile and people of the Parish portal, applied 2026-11-11 and 2026-11-12): scripts 001 to 032 (schemas, the shared `dbo` master tables including parishes, the Diocese menu and rights, the Diocese procedures, the Acutis roles, menu rights, sign-in procedures, user profile, user and lookup procedures, the support-data schema changes and procedure, the diocese administration: administrator link, default rights, procedure, list indexes) are applied to the development database `optionccom_parish` (2026-11-09); apply them with `sqlcmd -C -I -b` (`-I` = QUOTED_IDENTIFIER on, needed by the filtered indexes); Pilot, Staging and Live have none yet. This note records the plumbing that exists, the rules to follow when the schema is created and the decisions still open. How the services call the database is in `.claude/architecture/Platform/backend.md`. **There is no Entity Framework in this solution**: no DbContext, no entities, no migrations, no scaffold; every access is Dapper through `IDapperHandler`.

## 1. Databases

| Database (committed placeholder name) | Connection key | Used by | Purpose |
|---|---|---|---|
| `CatholicConnect` | `ConnectionStrings:ConnString` | the six services (`IDapperHandler`) | Business data. Empty today |
| `CatholicConnect_AuditLog` | `ConnectionStrings:AuditLogDB` | Serilog SQL Server sinks of the six services (the gateway passes no connection string, so it logs to console and file only) | Log and audit tables, created by the logger at startup. Never read by the application |

- SQL Server, managed with SQL Server Management Studio. Development connection strings use Windows authentication on `localhost` (`Server=localhost;Database=CatholicConnect;Trusted_Connection=True;TrustServerCertificate=True`); Pilot, Staging and Live hold `<set-locally>` placeholders for the user and password. Supply the real values with `dotnet user-secrets` or the environment variables `ConnectionStrings__ConnString` / `ConnectionStrings__AuditLogDB`.
- Development databases on the team server (`appsettings.Development.json`): Diocese and Parish use `optionccom_parish`; **Event uses the legacy Event/Donor database `optionccom_ed`** (owner decision 2026-11-16; legacy tables, only script 104 applied, Event database note section 5); `AuditLogDB` of those three points at `audits`. Donor, EventAcutis and ParishAcutis keep the `localhost` defaults in the committed file.
- **Donor** (owner decisions 2026-11-14) also works in `optionccom_ed`, through its own user-secrets: the database holds a full copy of the legacy EcoSystem database, and **for Donor an existing table is reused instead of creating a new one, even where its legacy name breaks rule 0.25**; new tables and all procedures follow the rules (`.claude/architecture/Donor/database.md` section 1.1). Donor's scripts are in `Source/Database/Optionccom_ed/`, numbered from `001` on their own; Donor keeps its own objects (for example `Donor.Event`, not the Event service's `dbo.Event`). The legacy source is `optionccom_catholicsoft`, read only.
- The connection key names are the constants `DBConnectionName.ConnString` and `DBConnectionName.AuditLogDB` (`CatholicConnect.Unified/Constant.cs`).
- Packages: `Microsoft.Data.SqlClient` 7.1.1 and Dapper 2.1.89 (`CatholicConnect.Persistence`), `Serilog.Sinks.MSSqlServer` 10.0.0 (`CatholicConnect.Core`); `System.Security.Cryptography.Pkcs` 10.0.13 is pinned in both because SqlClient pulls in a 9.0.x version with known advisories that fail the build (warnings are errors).

## 2. Schemas, tables and stored procedures

**All SQL lives in `Source/Database/`, in two folders** (rules in `Source/Database/README.md`): `2.Script/` holds every schema, table, index, constraint, view, function, stored procedure and seed row as numbered, re-runnable T-SQL scripts `{NNN}_{Schema}_{Topic}.sql` (one sequence for the whole database `CatholicConnect`, applied in number order, never edited once applied; a procedure change is a new script with `CREATE OR ALTER PROCEDURE`), with the script index in `2.Script/README.md`; `1.GoLiveScript/` holds one-time, destructive go-live scripts. When the first tables and procedures are created, record here, per schema: the tables, keys, foreign keys, the procedures that touch them, and the script that holds the current definition.

### 2.0 Schema index (keep in step with the service notes)

**Moved to `schema-index.md` next to this file (same text, 2026-11-17, so that this note stays short): the schema and object index of every service. Open it when you add a table, procedure or script, or need to know which service owns an object; a change of that kind is made there.**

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
2. **Schemas: decided** (section 3.1): `dbo` for objects common to all services, otherwise the schema named after the owning service (`ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event`, `Donor`). Still to decide: which objects are common (shared reference data, audit and utility objects), The schema of the group libraries is **settled** (owner, 2026-11-12): the objects of `DPCommon` (Diocese, Parish) are in `dbo` (scripts 071 and 072, the religious people: `dbo.Designation`, `dbo.FormationStage`, `dbo.EducationLevel`, `dbo.EducationProgram`, `dbo.ReligiousPerson`, `dbo.ReligiousPersonSacrament`, `dbo.ReligiousPersonEducation`, `dbo.ReligiousPersonFormation`, the table types `dbo.ReligiousEducationType` / `dbo.ReligiousFormationType`, `dbo.usp_ReligiousPerson_Manage`), read as "common" for the services of the library; `EDCommon` (Event, Donor) follows the same rule unless the owner decides otherwise. Another shared lookup in `dbo`: `dbo.ManagementRole` (script 073, the office-bearer roles 1 to 8 with the legacy ids), used by the institutions of the Parish portal and later by the councils and associations of both portals.
3. **Soft delete, audit columns and concurrency.** Choose the common columns (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `IsDeleted`, a `rowversion` column) once. Column naming: PascalCase, matching the Result properties.
4. **Money and dates.** `decimal(18,2)` with an explicit currency column when money exists; never floating point. Dates: `datetime2` in UTC, deadlines evaluated on the server clock.
5. **Who owns which table**: write the owner service next to each table in section 2 and let other services read it only through the owner's API, or accept shared-database coupling consciously.
6. **Scripts.** Decided: `Source/Database/2.Script/` and `1.GoLiveScript/`. Still to decide: whether Pilot, Staging and Live are applied by hand or by a pipeline. **Legacy data (2026-11-19):** `1.GoLiveScript/003_dbo_ClearChurchData.sql` clears the church data (dioceses, parishes, users and their dependants; seed tables and `ParishAcutis` kept) and `004_dbo_LegacyDataMigration.sql` loads dioceses, vicariates, parishes, diocese users and clergy from `optionccom` (schema `Migration` keeps the id maps and the log); see `Doc/Migration/DataMigration/README.md`.
7. **Seed and reference data**: which lists are reference data (statuses, roles, dioceses, ...) and where they come from.

## 6. Gotchas and open items

1. Committed connection strings for Pilot, Staging and Live hold placeholders; replace them from outside source control before those environments exist (see backend note, section 7).
2. `AuditLogDB` is optional for startup, so a missing or unreachable database silently drops the audit tables; check the console for the `[Serilog] WARNING` line when audit rows are expected.
3. `CatholicConnect_AuditLog` and `CatholicConnect` are two databases on one server by default; nothing prevents pointing both keys at the same database (then the log tables sit beside the business schema).
4. The audit tables have no retention. Daily log files keep 30 days; the database tables grow without limit.
5. `TrustServerCertificate=True` in the Development connection strings is for a local server only; real environments use a trusted certificate.
6. **Passwords are reversible (owner decision 2026-11-10).** They are encrypted with AES-256 in SQL Server, never hashed (`Source/Database/README.md` rules 9 to 11). Since 2026-11-17 (owner request) the key is kept inside `dbo.fn_PasswordEncrypt` and `dbo.fn_PasswordDecrypt` (`WITH ENCRYPTION`), so a database restored on any server checks its passwords with no key step; the first version (database master key, `PasswordCertificate`, `PasswordKey`) was converted away by `117`, `118`, `119` (`optionccom_ed`: `018`). `dbo.UserDetails.PasswordEncrypted` is NOT NULL (script `050`): every account has a password, and applying the folder needs the environment variables `DefaultUserPassword` and `PasswordEncryptionKey` (always the key the database was built with; `042` and `117` refuse another). Consequences: the application login needs no key permission; whoever can run `dbo.fn_PasswordDecrypt` (db_owner, sysadmin, anyone with a copy of the database) can read every password; keep the key in the vault, because re-running `042` or `117` needs it. The development value is in the Diocese API user-secrets (`Database:PasswordEncryptionKey`).

**Script 116 (Event, 2026-11-16):** Event.usp_Dashboard_Get for the Event Dashboard page, on optionccom_ed only; details in Event/database.md.

**Script 120 (Diocese, 2026-11-17):** `Diocese.BishopMessage.Message` widened to nvarchar(max) and `Diocese.usp_BishopMessage_Manage` re-created with `@Message nvarchar(max)` (the Bishop's message is rich text; the API sanitises it and allows 20000 characters); details in Diocese/database.md.

**Script 119 (Event, 2026-11-17):** Event.usp_Calendar_Get for the Events Calendar page, on optionccom_ed only, applied 2026-11-17; details in Event/database.md. Next free number: 120.
