# Catholic Connect - Report service

The Report service builds printable and downloadable reports (PDF, Excel, CSV, Word) from the data of the other services. Code in `Source/Backend/src/Report` (not `src/Services`, the owner's choice), tests in `Source/Backend/tests/Report`. Port **5087**, gateway prefix **`/report`**, Swagger document `Report`. It has no frontend app of its own: the existing apps call it.

How it is built (engine components, registrations, settings, tests, open items) is `.claude/architecture/Report/backend.md`; its SQL side is `.claude/architecture/Report/database.md`. This page is for the people who call the API, write a report, or build the solution.

## Before you build

The engine is **DevExpress Reporting** (`DevExpress.Reporting.Core` 26.1.3, commercial). Every machine that builds the solution needs **DevExpress 26.1 installed with a licence that includes Reporting**: the packages restore from the DevExpress offline packages folder of the machine (the repository has no `nuget.config`). On a machine with only a trial licence the build stops with warning `DX1000`; do not suppress it, build on a licensed machine (the build server is licensed).

## Calling the API

Both actions need a staff token (`Authorization: Bearer ...`), through the gateway at `http://localhost:5080/report/api/v1/Report/{Action}`. A report runs only in the scope of the token: the diocese, the parish or the organisation it carries.

| Action | Verb | Body | Answer |
|---|---|---|---|
| `GetReports` | GET | none | the `ResultArgs` envelope with the reports this token may run: `key`, `title`, `scope` (1 Diocese, 2 Parish, 3 Organization), `formats`, `parameters` (`name`, `label`, `type` 1 Text, 2 Integer, 3 Decimal, 4 Date, 5 Boolean, `required`, `maxLength`) |
| `ExportReport` | POST | `{ "reportKey": "...", "format": 1, "inline": false, "parameters": { "FromDate": "2026-01-01" } }`; `format` 1 PDF, 2 XLSX, 3 CSV, 4 DOCX | **the file** with HTTP 200. With `inline: false` it is a download with a file name (`{key}_{yyyyMMdd_HHmmss}.{ext}`); with `inline: true` it has no file name, for a print preview in the browser |

Parameter values are always sent as text: whole numbers, decimals with a `.` point, dates as `yyyy-MM-dd`, booleans as `true` / `false` / `1` / `0`. An unknown name, a missing required value or a value that does not parse is refused; nothing is guessed.

When `ExportReport` refuses, the answer is the usual `ResultArgs` envelope and its `statusMessage` is shown unchanged: 400 (invalid request), 401 (no valid active user), 403 (the token has no diocese, parish or organisation for this report), 404 (unknown report key), 422 (format not offered, a parameter refused, or more rows than the limit: narrow the filters), 500.

## Adding a report

1. Write the stored procedure `Report.usp_{Report}_Get` in a numbered script (the first one also creates the `Report` schema). It receives the report's own parameters, the scope parameter (`@DioceseId`, `@ParishId` or `@OrganizationId`) and `@MaxRows`; it filters every row by the scope and returns at most `SELECT TOP (@MaxRows)` rows.
2. Add one definition class that derives from `ReportDefinition<TRow>`: key, title, scope, the database (`Parish` for the Diocese, Parish and ParishAcutis data, `EventDonor` for the Event and Donor data), the procedure, its parameters and the layout (usually `TabularReportBuilder`). Do not declare a parameter named `DioceseId`, `ParishId`, `OrganizationId` or `MaxRows`: the engine adds those, and the report fails if a definition declares one.
3. Register it in `ServiceExtension`: `services.AddSingleton<IReportDefinition, {Report}Definition>();`.
4. Add its tests, and update `.claude/architecture/Report/` (backend and database notes) and the Platform indexes.

## Settings

`ConnectionStrings`: `ConnString` (the Diocese, Parish and ParishAcutis database), `EDConnString` (`optionccom_ed`, the Event and Donor database) and `AuditLogDB`. The committed Development values are `localhost` with Windows authentication; put the team server values in user secrets:

```powershell
cd Source/Backend
dotnet user-secrets set "ConnectionStrings:ConnString" "..." --project src/Report/CatholicConnect.Report.API
dotnet user-secrets set "ConnectionStrings:EDConnString" "..." --project src/Report/CatholicConnect.Report.API
dotnet user-secrets set "ConnectionStrings:AuditLogDB" "..." --project src/Report/CatholicConnect.Report.API
```

`Report:MaxRows` (50000) is the largest report the service builds; `Report:MaxConcurrentRenders` (2) is how many exports run at the same time (the others wait). Reports are built in memory and never stored.

## Run

```powershell
cd Source/Backend
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile http   # http://localhost:5087
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http       # http://localhost:5080/report/...
```

The gateway reaches the Report service over `http://localhost:5087` in every environment, Development included, so use the `http` profile behind the gateway.
