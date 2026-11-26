# Report Service - Backend

> **Scope:** How the Report microservice (CatholicConnect.Report, port 5087, gateway prefix /report) is built today - projects, namespaces, the report engine, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding a report or changing anything in the Report API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`. The request contract for callers and the steps for a report author are in `Doc/Backend/Report.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Report` (display name "Report") |
| Location | **`Source/Backend/src/Report/`**, not `src/Services/Report/` (owner's choice; a known deviation from the scaffold layout, `microservice-scaffold` section 0). Tests in `Source/Backend/tests/Report/` |
| Port | **5087** (`http://localhost:5087`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/report` -> `http://localhost:5080/report/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding). The gateway upstream is `http://localhost:5087` in all four environments, Development included (the other services use `https` in Development), so run the `http` profile behind the gateway |
| Swagger document / `SwaggerModuleDoc` | `Report` |
| Log name / `LogName` | `Report` -> `serilogs/Report_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.Report` in `CatholicConnect.Unified/ApiActionName.cs` (`GetReports`, `ExportReport`) |
| SQL schema | `Report` (planned, not created yet; `database.md`) |
| Databases | both business databases: `ConnString` (Diocese, Parish, ParishAcutis data) through `IDapperHandler`, `EDConnString` (`optionccom_ed`: Event, Donor data) through `IEDDapperHandler`; the only service with two |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Report\` in Development; empty in Pilot, Staging and Live. Reports are built in memory and never stored |
| Frontend | none of its own; the existing apps call `/report` (`frontend.md`) |

## 2. Projects and namespaces

```
Source/Backend/src/Report/
  CatholicConnect.Report.API/             host        namespace CatholicConnect.Report.API
  CatholicConnect.Report.Application/     business    namespace CatholicConnect.Report.Application   (DevExpress.Reporting.Core)
  CatholicConnect.Report.Infrastructure/  data layer  namespace CatholicConnect.Report.Infrastructure
Source/Backend/tests/Report/
  CatholicConnect.Report.API.Tests/            namespace CatholicConnect.Report.API.Tests
  CatholicConnect.Report.Application.Tests/    namespace CatholicConnect.Report.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`. Never a reference to another service's project: the Report service reads other services' data only through stored procedures (`database.md`). The API project has a `UserSecretsId` (section 5).

**Packages (Application):** `DevExpress.Reporting.Core` 26.1.3, plus `System.Security.Cryptography.Pkcs` and `System.Security.Cryptography.Xml` 10.0.13 pinned because DevExpress pulls in 8.0.x versions with advisories (NU1902/NU1903, which fail the build). **DevExpress is commercial:** every machine that restores and builds this project needs DevExpress 26.1 installed (the packages restore from its offline packages folder; there is no `nuget.config` in the repository) and a DevExpress licence that includes Reporting. A machine with only a trial licence gets the build warning `DX1000`, which fails the build (warnings are errors); it is **never** suppressed in a committed file. The licensed build server builds clean.

## 3. What exists

**The report engine** (Application `Services/Engine`, contracts in `Contracts/Engine`, models in `Models/Engine`):

| Component | Does |
|---|---|
| `IReportDefinition` / abstract `ReportDefinition<TRow>` | one report: `Key`, `Title`, `Scope`, `Formats` (default all four), `Parameters` (default none), the `Database` and the one stored procedure it reads. `BuildAsync` hands the repository a typed `ReportDataQuery` (database, procedure, scope, scope id, `MaxRows` = `Report:MaxRows` + 1, the bound values), refuses more than `Report:MaxRows` rows and calls `CreateReport` |
| `ReportRepository` (Infrastructure) | builds the `DynamicParameters` from the `ReportDataQuery`: the report's own values, then the **engine parameters** from `Params.Report` (the scope parameter `@DioceseId`, `@ParishId` or `@OrganizationId`, and `@MaxRows`); a definition that declares one of those four names fails closed (`InvalidOperationException`, `ReportRepositoryMessages`). It picks the handler from `ReportDatabase` (`Parish` -> `IDapperHandler`, `EventDonor` -> `IEDDapperHandler`) |
| `ReportCatalog` | every registered `IReportDefinition`, looked up by key (case-insensitive), listed by title |
| `ReportParameterBinder` | strict binding of the request's text values to the definition's parameters: unknown name, missing required value, invalid value or text longer than `MaxLength` is refused; types `Text`, `Integer` (`ConversionHelper.ToInt64Null`), `Decimal` (`ToDecimalNull`, `.` decimal point), `Date` (`yyyy-MM-dd` only), `Boolean` (`ToBooleanNull`: true/false/1/0) |
| `ReportScopeResolver` | scope -> claim of the token: `Parish` -> `ParishId`, `Organization` -> `OrganizationId`, `Diocese` -> `DioceseId` **only for a token without `ParishId`** (parish and Event staff tokens also carry `DioceseId`); 0 means no access |
| `ReportGate` | at most `Report:MaxConcurrentRenders` exports at a time; the service holds one slot around the whole export (fetch, build and render), so the host never holds more reports in memory than that; the client's cancellation token cancels the wait |
| `TabularReportBuilder` | a code-built A4 table report (title, "Printed By ... On ... UTC" line, header row repeated per page, page "x Of y" footer) from a `TabularReportLayout` of `TabularColumn`s; sizes and fonts are the `ReportLayout` constants (Application `Constants/`) |
| `DevExpressReportRenderer` | stateless; exports in memory to PDF, XLSX, CSV or DOCX |

`ReportService` (Application `Services/Report`) checks the user, the key, the scope, the format and the parameters, then builds and renders inside a gate slot. Enums in Infrastructure `Constants/`: `ReportFormat` (1 Pdf, 2 Xlsx, 3 Csv, 4 Docx), `ReportScope` (1 Diocese, 2 Parish, 3 Organization), `ReportParameterType` (1 Text ... 5 Boolean), `ReportDatabase` (1 Parish, 2 EventDonor); request limits in `ReportLimits` (Infrastructure `Constants/`), messages in Application `Constants/ReportMessageCatalog.cs`.

**Parameter names (exception to rule 0.4, for the owner to confirm):** a report's own parameter names are declared by its definition (`ReportParameterResult.Name`), not in `Params.cs`; only the four engine parameters are in `Params.Report` (`backend-api-standards` section 19, "Report engine parameters").

**No report is registered yet** (engine only). **Adding a report** = one definition class deriving from `ReportDefinition<TRow>` (its row Result type, `CreateReport` usually through `TabularReportBuilder`), its procedure name in `StoredProcedure.cs`, one line `services.AddSingleton<IReportDefinition, {Report}Definition>();` in `ServiceExtension`, its procedure script `Report.usp_{Report}_Get` (it receives the scope parameter and `@MaxRows` and must apply `SELECT TOP (@MaxRows)`; `database.md`), and its tests.

`AddDIServicesSetup` registers: `IDapperHandler` and `IEDDapperHandler` (scoped), `IReportRepository`, `IReportService` (scoped), `ReportSetting` bound to the `Report` section, `IReportCatalog`, `IReportParameterBinder`, `IReportGate`, `IReportRenderer` (singletons), the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

## 4. Endpoints

`ReportController` is `[Authorize]` (staff tokens; a participant token is refused by its audience). 2 endpoints:

| Controller | Action | Route | Verb | Request | Response | Procedure | Tests |
|---|---|---|---|---|---|---|---|
| `Report` | `GetReports` | `api/v1/Report/GetReports` | GET | none | `ResultArgs` with `List<ReportCatalogResult>` (key, title, scope, formats, parameters): only the reports whose scope the token carries; 200, 401, 500 | none (catalog) | `ReportControllerTests`, `ReportServiceTests` |
| `Report` | `ExportReport` | `api/v1/Report/ExportReport` | POST | `ReportExportDTO` (`ReportKey`, `Format` 1 to 4, `Inline`, `Parameters` name to text) | the file (`ApiFileResultArgs`; `Inline` = no file name, for print preview), or the envelope: 400 invalid request (`ReportExportDTOValidator`), 401 no active user, 403 the token lacks the scope of the report, 404 unknown key, 422 format not allowed, parameter refused or too many rows, 500 | the definition's own procedure, with the engine parameters | `ReportControllerTests`, `ReportExportDTOValidatorTests`, `ReportServiceTests`, the engine tests |

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json`: `ConnectionStrings` **`ConnString`, `EDConnString` and `AuditLogDB`**, `JWTSetting` (the shared values), `SMTPMailConfig`, `ApplicationFilePath`, and the **`Report`** section (`MaxRows` 50000, `MaxConcurrentRenders` 2; `ReportSetting` in `CatholicConnect.Unified/Report`, values below 1 become 1). The committed Development connection strings are `localhost` with Windows authentication (`optionccom_parish`, `optionccom_ed`, `CatholicConnect_AuditLog`); the team-server values go in user secrets (`UserSecretsId` on the API project): `ConnectionStrings:ConnString`, `ConnectionStrings:EDConnString`, `ConnectionStrings:AuditLogDB`. Pilot, Staging and Live hold `<set-locally>` / `<set-from-environment>`. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend.md` section 2.8.

## 6. Tests

91 tests, no database (hand-written fakes in `Application.Tests/Services/Fakes.cs`). `API.Tests` (25): the Swagger-docs check, the controller and the `ReportExportDTO` validator. `Application.Tests` (66): `ReportService`, every engine component under `Services/Engine/`, and `ReportRepository` (`Repositories/Report/`: the parameters it builds and the fail-closed engine names). The shared additions are tested in `CatholicConnect.Unified.Tests` (`ConversionHelperStrictTests`, `ReportSettingTests`) and `CatholicConnect.Persistence.Tests` (`DapperHandlerTests`). A new report comes with its tests.

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile http   # http://localhost:5087 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http       # then http://localhost:5080/report/swagger/docs.json
```

## 8. Open items

- **The first report** (its key, scope, parameters, layout and procedure) is to be supplied by the owner; its script also creates the `Report` schema (`database.md`).
- **No portal claim in the token.** No claim names the portal that issued a token. The Diocese scope is resolved only for a token without `ParishId`, but a Diocese-scope report still cannot tell a diocese token from an Event staff token that has no `ParishId`. **Settle this before the first Diocese report goes live** (same item: `../Platform/backend.md` section 7).
- **Report engine parameter names:** the exception to rule 0.4 (section 3) is for the owner to confirm.
- **DevExpress licence:** every developer and build machine needs DevExpress 26.1 with a Reporting licence (section 2); `DX1000` on a trial machine is never suppressed.
- **No frontend yet:** which app shows the report menu and how it downloads or previews a file is undecided (`frontend.md`).
- Scope is the token's diocese, parish or organisation only; finer rights (a menu right per report) are not modelled. Who may run which report beyond the scope is for the owner to decide.

## 9. Keep this note current

Change it in the same change as the code: a new report, endpoint, registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/service-index.md` (endpoint and test counts), `../Platform/backend.md` sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md`, `Doc/Backend/Report.md` and the port tables when a port, prefix or the request contract changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.
