# Database scripts

All SQL of the system is kept here, in **two folders**, and **not** inside the backend projects (`QueryText.cs` holds query text, `StoredProcedure.cs` holds procedure names, never DDL). The database is **SQL Server**, managed with SQL Server Management Studio.

| Folder | What it holds | Run against |
|---|---|---|
| `1.GoLiveScript/` | One-time go-live scripts, run by hand on the target database after a backup, never as part of a deployment | `CatholicConnect` |
| `2.Script/` | Every table, schema, index, constraint, view, function, stored procedure and seed row, as numbered, re-runnable T-SQL scripts applied in number order | `CatholicConnect` |

Two databases are used (`ConnectionStrings:ConnString` and `AuditLogDB`). Only `CatholicConnect` has scripts: the audit tables (`{Name}_audit_log`, `_error_logs`, `_warning_logs`, `_debug_logs`) are created by Serilog at start-up.

## Rules (starting set, refine as the schema is designed)

1. One flat number sequence for the whole database: `{NNN}_{Schema}_{Topic}.sql`, where `{Schema}` is `dbo` (objects common to all services) or the owning service (`ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event`, `Donor`), for example `001_dbo_Schemas.sql`, `002_Diocese_Deanery.sql`.
2. Every script is re-runnable: `IF NOT EXISTS` / `CREATE OR ALTER` for procedures, views and functions, guarded `ALTER TABLE`, `MERGE` or `IF NOT EXISTS` for seed rows.
3. Never edit an applied script; a change is a new, higher-numbered script. A stored procedure change is a new script with `CREATE OR ALTER PROCEDURE`.
4. Schema and names: an object common to all applications is created in `dbo`, any other object in the schema named after the owning service; never without its schema name. Tables `{Schema}.{Feature}` (singular), views `{Schema}.vw_{Name}`, functions `{Schema}.fn_{Name}`, procedures `{Schema}.usp_{Feature}_Manage` (one per feature, selected by `@ActionId`) or `{Schema}.usp_{Feature}_{Purpose}`; keys and indexes `PK_`, `FK_`, `UX_`, `IX_`, `DF_` + table (+ columns). Never the `sp_` prefix. Procedures are listed in the owning service's `StoredProcedure.cs` and their parameters in its `Params.cs`.
5. No secrets and no personal data in a script.
6. `@ActionId` values start at 1 and run 1, 2, 3, ... in ascending order with no gap and no reuse (a new action takes the next number; an applied number is never renumbered). `@ActionId` is the first parameter of every procedure that serves more than one action. Its value is a `DefaultNumber` member (`CatholicConnect.Unified.Enums`): `One` insert, `Two` update, `Three` delete, `Four` get by id, `Five` get list, `Six` and above feature-specific. The header comment of the script lists every ActionId the procedure handles; an unknown value ends in `THROW`.
7. Performance: every list procedure pages on the server (`OFFSET / FETCH`, total count as a second result set), sorts through a `CASE` whitelist with a unique tie-breaker, and its table script creates the indexes it needs; the plan is checked on at least 100,000 rows (backend-api-standards 0.28, database note section 3.2).
8. Apply with `sqlcmd -C -I -b -i {script}`: the `-I` flag turns QUOTED_IDENTIFIER on, which scripts with filtered indexes or MERGE on such tables need (without it they fail with error 1934). Give the password through the `SQLCMDPASSWORD` environment variable, never in a command kept in a file. `sqlcmd -v` cannot carry a value that contains `=` (a password hash): pass such values as environment variables, which `$(NAME)` in a script also reads.
