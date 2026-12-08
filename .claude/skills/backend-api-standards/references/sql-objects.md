# SQL Server objects: naming, ActionId, fast queries (rules 0.24, 0.25, 0.28)

Moved out of `SKILL.md` of the `backend-api-standards` skill on 2026-11-17 so that `SKILL.md` stays short. The text and the section numbers are unchanged, so every document that cites a section number still points to the right text. The `SKILL.md` stub of each section says when to read this file.

### 0.24 Database changes are numbered scripts in `Source/Database`, written with the code
A new table, column, index, constraint, view, function, **stored procedure**, trigger or seed row is a **script in `Source/Database/2.Script/`**, created in the same change as the code that needs it, never an ad-hoc statement run by hand and never a file inside a backend project (`QueryText.cs` holds queries only, `StoredProcedure.cs` holds procedure names only, no DDL). The folder rules, naming (`{NNN}_{Schema}_{Topic}.sql`), idempotency and the one-time `Source/Database/1.GoLiveScript/` scripts are in `Source/Database/README.md` and `.claude/architecture/Platform/database.md`. A new or changed procedure is a new script (`CREATE OR ALTER PROCEDURE`); then add its name to `StoredProcedure.cs`, its parameters (including `ActionId`) to `Params.cs`, and update the database note. Schema, object names and `ActionId` follow rule 0.25.


### 0.25 SQL Server objects: schema, names and ActionId
1. **Schema.** A table, view, function or stored procedure that is common to all the applications (shared reference data, shared audit or utility objects) is created in the **`dbo`** schema; any other object is created in the schema **named after the API service that owns it**: `ParishAcutis`, `Diocese`, `Parish`, `Event`, `Donor`, `Congregation`, `Report`, `Seminary`, `AIAssistant`, `JobPortal` (the service name without the word `Service`; the `EventAcutis` schema exists in the database from script 001 and has no service now). Never put a service-specific object in `dbo`, never create an object in another service's schema, never create an object without its schema name. The first six schemas (`ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event`, `Donor`) are created by the first script (`001_dbo_Schemas.sql`, `CREATE SCHEMA` guarded by `IF NOT EXISTS`); a schema of a later service by its own script in the same way (`440_Congregation_Schema.sql`, `612_Seminary_Schema.sql`, `672_JobPortal_Schema.sql`, and `AIAssistant/001_AIAssistant_Schema.sql` in the own-numbered `AIAssistant/` folder; the `Report` schema is not created yet). The script file name carries the same schema (`{NNN}_{Schema}_{Topic}.sql`).
2. **Object names** are PascalCase and meaningful, never abbreviated or generic (no `Proc1`, `Temp`, `Data`): table `{Schema}.{Feature}` (singular, for example `Diocese.Deanery`); view `{Schema}.vw_{Name}`; function `{Schema}.fn_{Name}`; stored procedure `{Schema}.usp_{Feature}_{Purpose}`; primary key `PK_{Table}`, foreign key `FK_{Table}_{ReferencedTable}`, unique constraint or index `UX_{Table}_{Columns}`, index `IX_{Table}_{Columns}`, default `DF_{Table}_{Column}`. Never the `sp_` prefix (reserved for system procedures). Parameter names are PascalCase with `@` (`@ActionId`, `@Name`) and equal the constants of `Params.cs`.
3. **One procedure per feature, selected by `@ActionId`.** The read/write procedure of a feature is `{Schema}.usp_{Feature}_Manage`; it takes `@ActionId int` as its **first** parameter and branches on it (`IF @ActionId = 1 ... ELSE IF @ActionId = 2 ...`); an unknown `@ActionId` ends in `THROW`. A procedure for a distinct job (a report, an export, a batch) is `{Schema}.usp_{Feature}_{Purpose}` (for example `Parish.usp_Parish_GetReport`) and takes `@ActionId` only when it serves more than one action.
4. **ActionId values come from `CatholicConnect.Unified.Enums.DefaultNumber`.** The repository passes `parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);`, never a literal number and never a second enum of action ids; `NegativeOne` and `Zero` are never an ActionId, so a procedure has at most 18 actions (`One` to `Eighteen`). **ActionIds are in order:** they start at `One` and run 1, 2, 3, 4, ... with no gap and no reuse; the `IF / ELSE IF` branches of the procedure, its header comment and the repository methods list them in ascending order; a new action takes the next free number (never a lower unused slot), and once a script is applied an ActionId is never renumbered or reassigned (a retired action keeps its number, marked retired in the header). Default meaning, the same in every procedure so a reader does not have to look it up: `One` insert, `Two` update, `Three` delete, `Four` get by id, `Five` get list (search / paging); `Six` and above are feature-specific (status change, exists check, lookup list, ...). The header comment of the procedure script lists every ActionId it handles with its `DefaultNumber` member, and the repository method's `Repository Interaction:` comment names the ActionId it passes.
5. **Constants.** The procedure name is one constant in `StoredProcedure.cs` (`DeaneryManage = "Diocese.usp_Deanery_Manage"`), the parameter name one constant in `Params.cs` (`Params.Common.ActionId = "@ActionId"`; a parameter of one controller is in `Params.{Controller}`). A `dbo` procedure used by several services is listed in the `StoredProcedure.cs` of each service that calls it.
```sql
-- Diocese.usp_Deanery_Manage: deanery operations. Depends on 002_Diocese_Deanery.sql. Safe to run more than once.
-- @ActionId, in ascending order with no gaps: 1 = insert (DefaultNumber.One), 2 = update (Two), 3 = delete (Three),
--                                             4 = get by id (Four), 5 = get list (Five)
CREATE OR ALTER PROCEDURE Diocese.usp_Deanery_Manage
    @ActionId  int,
    @Id        int           = NULL,
    @Name      nvarchar(200) = NULL,
    @CreatedBy int           = NULL,
    @UpdatedBy int           = NULL,
    @PageNumber int          = 1,
    @PageSize  int           = 10,
    @Search    nvarchar(100) = NULL,
    @SortBy    nvarchar(50)  = NULL,
    @SortDescending bit      = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- insert
    BEGIN
        INSERT INTO Diocese.Deanery (Name, CreatedBy) VALUES (@Name, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Id;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        UPDATE Diocese.Deanery SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        DELETE FROM Diocese.Deanery WHERE Id = @Id;
        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE IF @ActionId = 4   -- get by id
        SELECT Id, Name FROM Diocese.Deanery WHERE Id = @Id;
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        SELECT Id, Name
        FROM Diocese.Deanery
        WHERE @Search IS NULL OR Name LIKE @Search + N'%'        -- prefix match can use IX_Deanery_Name
        ORDER BY CASE WHEN @SortBy = N'Name' AND @SortDescending = 1 THEN Name END DESC,   -- sort column from a fixed whitelist
                 CASE WHEN ISNULL(@SortBy, N'Name') = N'Name' AND @SortDescending = 0 THEN Name END ASC,
                 Id                                                                          -- unique tie-breaker: stable pages
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Diocese.Deanery WHERE @Search IS NULL OR Name LIKE @Search + N'%' OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
```
(Names are illustrations; the real tables and procedures come from the owner's requirements.)


### 0.28 Queries are fast by design: optimise every query and procedure, page every list on the server (MUST)
A page must open fast. Before a query, a procedure or a list endpoint is done:
1. **Return only what the screen shows.** Explicit columns, never `SELECT *`; no large text or binary column in a list; a list procedure returns **one page**, never the table.
2. **Every list is paged, sorted and searched in SQL** (server-side binding). The query DTO inherits `PagedQueryDTO`, the service answers `PagedResult<T>` (`Items`, `TotalCount`, `PageNumber`, `PageSize`), the procedure uses `ORDER BY ... OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY` and returns the **total count in the same call** (a second result set read with `QueryMultipleAsync`, one round trip). Never load all rows and page in C#. The page size is capped by `Constant.Paging.MaxPageSize` (validator, rule 0.20). A list that is bounded and tiny (reference data of a few dozen rows, a dropdown) may return the whole list, and says so in its header.
3. **Stable, safe sorting.** `ORDER BY` always ends with a unique tie-breaker (`Id`) so pages do not overlap. `SortBy` is never concatenated into SQL text: the procedure maps it to a column with `CASE` over a fixed whitelist, and an unknown name falls back to the default order.
4. **SARGable predicates.** No function or conversion on a column in `WHERE` / `JOIN` (`YEAR(col) = 2026`, `LEFT(col, 3) = ...`, `CAST(col ...)`): compare the column with a range or a typed parameter. Search is a prefix match (`col LIKE @Search + N'%'`); a leading wildcard (`'%x'`) on a large table needs a full-text index and is agreed first. No `OR` chains across different columns on big tables without checking the plan.
5. **Parameter types match column types.** Pass the exact type and length (`DbType.String` with `size:` for `nvarchar`, `DbType.AnsiString` for `varchar`, `DbType.Int32`, `DbType.Date`, `DbType.Boolean`) so SQL Server does no implicit conversion; the procedure declares the same types.
6. **Set-based, one round trip.** No cursors, no `WHILE` row loops, no scalar user functions in `SELECT` / `WHERE` over many rows, no N+1: a screen that needs a parent and its children gets them from one procedure call (`QueryMultipleAsync`). No `WITH (NOLOCK)`. `SET NOCOUNT ON`, short transactions, `SET XACT_ABORT ON` (rule 0.25).
7. **Indexes are designed with the table, in the same script.** Every foreign-key column, every column used to filter, join or sort in a list procedure, and every unique business key gets an index named `IX_` / `UX_` (rule 0.25); a list that filters and sorts on the same columns gets one covering index (`INCLUDE` the displayed columns). Do not over-index write-heavy tables. The procedure header names the indexes it relies on.
8. **Prove it.** Run the procedure against realistic volume (seed at least 100,000 rows in a development database) and read the **actual execution plan**: no table or clustered-index scan on a large table, no key lookup that a covering index removes, no implicit-conversion warning, sensible `SET STATISTICS IO` reads. A list page should answer in well under 200 ms on the server; record the check in the script header. Where `@Search IS NULL OR ...` produces a poor plan, use `OPTION (RECOMPILE)` as the sample in rule 0.25 does.
9. **The application adds no cost.** One repository call per screen load, all calls `async` and awaited, no loop of calls, no per-row call. Rarely changing reference lists may be cached in the service with an expiry (`IMemoryCache`), never data that is per user or changes often.
10. **The frontend asks for less too** (frontend-standards F-13, F-14): debounced search, one page at a time, the shared loader while a request runs.


---

