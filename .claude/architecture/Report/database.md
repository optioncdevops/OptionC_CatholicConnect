# Report Service - Database

> **Scope:** The SQL Server side of the Report microservice - the two business databases it reads, its planned schema (Report), the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts and audit-log tables. Read it before writing the procedure of a report; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service reads data

| Item | Value |
|---|---|
| Databases | **two**: `ConnectionStrings:ConnString` (the Diocese, Parish and ParishAcutis data, `optionccom_parish`) through `IDapperHandler`, and `ConnectionStrings:EDConnString` (the Event and Donor data, `optionccom_ed`) through `IEDDapperHandler`; a definition picks one with `ReportDatabase` (`Parish` or `EventDonor`). Stored procedures only, no Entity Framework; the service reads and writes nothing else |
| Committed values | Development: `localhost`, Windows authentication (`optionccom_parish`, `optionccom_ed`, `CatholicConnect_AuditLog`); Pilot, Staging and Live: `<set-locally>`. Team-server values go in user secrets (`backend.md` section 5) |
| Schema | `Report` (owner decision; rule 0.25). **Not created yet**: `001_dbo_Schemas.sql` does not create it; the script of the first report does (`IF NOT EXISTS`) |
| Common objects | an object shared by all services is created in `dbo`, never in `Report` |
| Script names | `{NNN}_Report_{Topic}.sql` in `Source/Database/2.Script/` (one flat number sequence; never edit an applied script). Where the script of a report on `EDConnString` goes (`Source/Database/Optionccom_ed/`, which has its own numbering, is the likely place) is to be settled with the first such report (section 5) |

## 2. Objects of this service

| Kind | Objects |
|---|---|
| Tables | none (a report reads the tables of the other services; it owns none) |
| Stored procedures | none yet. One read procedure per report, **`Report.usp_{Report}_Get`** (no `@ActionId`: one action). It receives the report's own parameters, the scope parameter (`@DioceseId`, `@ParishId` or `@OrganizationId`, `int`) and **`@MaxRows`** (`int`, `Report:MaxRows` + 1), filters every row by the scope and **must apply `SELECT TOP (@MaxRows)`**, so the engine can tell "too many rows" without reading them all |
| Functions, views | none yet |
| Seed rows | none |

Add a row per procedure when its script is written: name, script file, database, parameters, the tables it reads and the indexes it relies on. The rules of rule 0.28 apply: SARGable predicates on the scope column, typed parameters, indexes that serve the filter, the plan checked on realistic volume.

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` | empty |
| `StoredProcedure.cs` | empty; one schema-qualified name per report procedure |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`) and `Params.Report` (the engine parameters `DioceseId`, `ParishId`, `OrganizationId`, `MaxRows`). A report's own parameter names are declared by its definition, not here (exception to rule 0.4 for the owner to confirm, `backend.md` section 3) |

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable: `Report_audit_log`, `Report_error_logs`, `Report_warning_logs`, `Report_debug_logs`. They are never read by the application.

## 5. Open items

- The first report and its procedure are to be supplied by the owner; that script also creates the `Report` schema (in each database it uses).
- The script folder of a report procedure on `optionccom_ed` (`EDConnString`) is not settled (section 1).
- The scope parameter is the only access filter in SQL; the Diocese scope has the token open item of `backend.md` section 8.

## 6. Keep this note current

Update it in the same change as the script: a new procedure, function, the schema, or a settled or new open item. **Also update the Platform note**: `../Platform/schema-index.md` (counts and script name of this schema) and, for a new rule, `../Platform/database.md` sections 3 and 5, plus the script index in `Source/Database/2.Script/README.md` (or the `Optionccom_ed` folder's index).
