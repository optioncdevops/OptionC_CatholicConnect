# Report Service - Backend

> **Scope:** How the Report microservice (CatholicConnect.Report, port 5087, gateway prefix /report) is built today - location, projects, namespaces, reports, the DevExpress Reporting setup, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding a report or changing anything in the Report API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`. The page for people is `Doc/Backend/README.md` (ports, layout, the DevExpress licence).

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Report` (display name "Report") |
| Location | **`Source/Backend/src/Report/`**, not `src/Services/Report/` (owner decision; a known deviation from the scaffold layout, `microservice-scaffold` section 0). Tests in `Source/Backend/tests/Report/`. Solution folders `/src/Report/` and `/tests/Report/` in `CatholicConnect.slnx` |
| Port | **5087** (`http://localhost:5087`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/report` (gateway key `report`) -> `http://localhost:5080/report/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding). The gateway upstream is `http://localhost:5087` in all four environments, Development included (the other services use `https` in Development), so run the `http` profile behind the gateway |
| Swagger document / `SwaggerModuleDoc` | `Report` (`GET http://localhost:5087/swagger/docs.json` returns `["Report"]`) |
| Log name / `LogName` | `Report` -> `serilogs/Report_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.Report` in `CatholicConnect.Unified/ApiActionName.cs` (empty: reports are served by the DevExpress viewer endpoint, section 4) |
| SQL schema | none: the `Report` schema is not created and the service has no SQL objects of its own; it reuses the existing ParishAcutis procedures (owner decision; `database.md`) |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Report\` in Development; empty in Pilot, Staging and Live until the real folder is provided |
| Frontend | no app of its own (owner decision); the `parish-acutis` app shows the Diocese List report (`frontend.md`) |

## 2. Projects and namespaces

```
Source/Backend/src/Report/
  CatholicConnect.Report.API/             host        namespace CatholicConnect.Report.API   (DevExpress.AspNetCore.Reporting)
  CatholicConnect.Report.Application/     business    namespace CatholicConnect.Report.Application
  CatholicConnect.Report.Infrastructure/  data layer  namespace CatholicConnect.Report.Infrastructure
Source/Backend/tests/Report/
  CatholicConnect.Report.API.Tests/            namespace CatholicConnect.Report.API.Tests
  CatholicConnect.Report.Application.Tests/    namespace CatholicConnect.Report.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`. Never a reference to another service's project.

**Package (API):** `DevExpress.AspNetCore.Reporting` 26.1.6. **DevExpress is commercial:** every machine that restores and builds this project needs a DevExpress licence that includes Reporting. A machine with only a trial licence gets the build warning `DX1000`, which fails the build (warnings are errors); it is **never** suppressed in a committed file.

## 3. What exists

One feature, `Report`, in every layer (the skeleton's placeholder `ReportDTO`, `ReportResult` and `ReportDTOValidator` were removed with the first report):

| Layer | Files |
|---|---|
| API | `Controllers/Report/ReportController.cs` (`[ApiExplorerSettings(GroupName = SwaggerModuleDoc.Report)]`, `[SwaggerTag]`, derives from `BaseController`, **no action**), `Controllers/ReportViewer/ReportViewerController.cs` (below), `Reports/ReportNames.cs` (report names and URL parameter names), `Reports/ReportsFactory.cs` (name -> report), `Reports/DioceseList/DioceseListReport.cs` and `DioceseListReportLayout.cs`, `Reports/Storage/ReportStorage.cs`, `Validators/Report/DioceseListReportQueryDTOValidator.cs`, `Constants/ReportSwaggerOperationDocs.cs`, `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/Report/IReportService.cs`, `Services/Report/ReportService.cs`, `Constants/ReportMessageCatalog.cs` (`ReportMessages`, `ReportLogMessages`; `ReportErrorCodes` empty) |
| Infrastructure | `Interfaces/Report/IReportRepository.cs`, `Repositories/Report/ReportRepository.cs`, `Models/Input/Report/DioceseListReportQueryDTO.cs`, `Models/Output/Report/DioceseListReportResult.cs` (one row) and `DioceseListReportDataResult.cs` (`Rows` and `TotalCount`), `Constants/ReportLimits.cs` (`ReportLimits.MaxRows = 5000` and `AcutisFeature.Diocese = 3`), `QueryText.cs` (empty), `StoredProcedure.cs`, `Params.cs` (`database.md` section 3) |

`AddDIServicesSetup` registers: `IDapperHandler`, `IReportRepository`, `IReportService`, the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

**DevExpress Reporting (only in this service).** `ServiceExtension.AddReportingSetup(IHostEnvironment)`, called by `Program.cs` right after `AddDIServicesSetup`, calls `AddDevExpressControls()`, registers `ReportStorage` as the scoped `ReportStorageWebExtension`, and calls `ConfigureReportingServices`: `UseDevelopmentMode()` in Development only (full error text in the viewer), the Web Document Viewer with `UseCachedReportSourceBuilder()`, and `UseAsyncEngine()`. `Program.cs` calls `app.UseDevExpressControls()` (the client resources of the viewer) before `UseCustomMiddlewareSetup`; the rest of the pipeline is the standard one (`../Platform/backend.md` section 2.4). `ReportViewerController` derives from the DevExpress `WebDocumentViewerController` (route `DXXRDV`, from the base class), carries `[Authorize]` and is hidden from Swagger (`IgnoreApi = true`); DevExpress needs this descendant to start. There is **no report designer**: reports are built in code (`XtraReport` descendants), with no `.repx` file and no saved layout (`ReportStorage.CanSetData` is `false`).

**How a report is served.** The client (the DevExpress viewer) posts to `DXXRDV` with a report URL `{ReportName}?{parameters}`, for example `DioceseList?search=Ma&isClosed=false`. `ReportStorage` (`IsValidUrl`, `GetData`) finds the report through `ReportsFactory` by the part before `?`; `AfterGetDataAsync` parses the parameters, runs the report's validator, calls the service and binds the rows as the report's `DataSource`. Every refusal (an unknown report, "The Report Was Not Found."; a bad parameter; a validator error; the service's `StatusMessage` on any non-200 outcome) is thrown as a DevExpress `FaultException` carrying the API's message, which the viewer shows unchanged. A new report adds its name in `ReportNames`, a case in `ReportsFactory` and in `ReportStorage.AfterGetDataAsync`, its query DTO and validator, the service and repository member (calling an existing procedure of the owning service, never a new one of its own: owner decision, `database.md`) and its tests.

**Diocese List report** (`ReportNames.DioceseList`, the printable form of the Parish Acutis "Diocese Details" list):

- **Parameters** (report URL): `search` (prefix of the code or the name, trimmed; empty = all; at most `Paging.MaxSearchLength`, 100), `isClosed` (`true` / `false`; empty = all; any other value is refused with "Status Must Be Open Or Closed."), `sortBy` (`name` by default, `code`, `startedOn`, `establishedOn`; checked by `DioceseListReportQueryDTOValidator` with the shared `Paging` length and pattern; the procedure sorts by name for any other value), `sortDescending` (`true`, anything else false).
- **Access and outcomes** (`ReportService.GetDioceseListReportAsync`; the user comes from `UserContextData`, never from the request): 401 when there is no user; **403 when the token carries a `DioceseId`, `ParishId` or `OrganizationId`** (only Acutis tokens may run it; logged as a warning); 403 when the role's right on the Acutis feature 3 "Diocese" is 0 (`IReportRepository.GetAcutisAccessRightAsync(AcutisFeature.Diocese)` over `ParishAcutis.usp_ModuleRight_GetAccess`, checked **before** any row is read; `database.md` section 2); then the rows are read (`GetDioceseListReportAsync`: `ParishAcutis.usp_Diocese_Manage` ActionId 5, one page of `ReportLimits.MaxRows`); **422 "The Report Has More Than 5000 Rows. Narrow The Search Or The Status And Print Again."** when `TotalCount > ReportLimits.MaxRows` (a report is never cut silently); 200 with the rows ("Data Retrieved Successfully."); 500 on an exception, logged.
- **Layout** (`DioceseListReport`, `internal sealed`, built in code; sizes and texts in `DioceseListReportLayout`): A4 landscape; columns Code, Diocese Name, Start Date, Establishment Date, Mobile, Email, City, Status; "Total Dioceses: n" at the end; "Page X Of Y" at the foot of every page.

## 4. Endpoints

No controller action of its own: `ReportController` is empty and `ApiActionName.Report` has no member. Reports are served through the DevExpress viewer endpoint (`[Authorize]`: an unauthenticated POST answers 401; not in Swagger; its actions belong to DevExpress). Add a row per report (and per action, if one is ever built):

| Controller | Route | Verb | Report URL | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|---|
| `ReportViewerController` (DevExpress `WebDocumentViewerController`) | `/report/DXXRDV` (through the gateway `http://localhost:5080/report/DXXRDV`) | POST (DevExpress viewer protocol) | `DioceseList?search=&isClosed=&sortBy=&sortDescending=` | `DioceseListReportQueryDTO`, built by `ReportStorage`, checked by `DioceseListReportQueryDTOValidator` | the rendered document over `DioceseListReportResult` rows; a refusal as a `FaultException` with the API message | `ParishAcutis.usp_ModuleRight_GetAccess` (feature 3), then `ParishAcutis.usp_Diocese_Manage` / 5 (existing ParishAcutis procedures) | `ReportStorageTests`, `DioceseListReportQueryDTOValidatorTests`, `ReportServiceTests` |

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`), the same keys as the other services. Only `ConnString`: no second (ED, `optionccom_ed`) connection yet (section 8). The JWT section is the same in every service. Pilot, Staging and Live hold `<set-locally>` / `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). No DevExpress setting. Details: `.claude/architecture/Platform/backend.md` section 2.8.

## 6. Tests

`API.Tests` (19 tests): `Controllers/Report/ReportControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text; it inspects the whole API assembly, so `ReportViewerController` too, which carries its `[SwaggerTag]`), `Validators/Report/DioceseListReportQueryDTOValidatorTests.cs` and `Reports/Storage/ReportStorageTests.cs` (report lookup, the report URL parsed, refusals as `FaultException`, the rows bound to the report). `Application.Tests` (8 tests): `Services/Report/ReportServiceTests.cs` (the outcomes of section 3). All pass. A new report, controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `API.Tests/Reports/...`, `Application.Tests/Services/{Feature}`).

**Build without a DevExpress licence.** Since `DioceseListReport` derives from `XtraReport`, the strict build (`dotnet build CatholicConnect.slnx --no-incremental`) on a machine with only the evaluation licence ends with exactly one error, `DX1000`. The rest was verified clean on such a machine with `-p:WarningsNotAsErrors=DX1000` given **on the command line only**; that switch is never committed (no `<NoWarn>`, no `WarningsNotAsErrors` in a project or props file). A licensed build machine is needed for the zero-warning build (section 8).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile http   # http://localhost:5087 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http       # then http://localhost:5080/report/swagger/docs.json
```

## 8. Open items

- **The first report is built (Diocese List, section 3); settled.** Further reports (names, scope, parameters, layouts, procedures) are to be supplied by the owner; nothing is invented here. There is a report storage (`ReportStorage`, read-only) but no report designer and no stored layout; whether one is wanted is for the owner.
- **Coupling to ParishAcutis:** the report calls `ParishAcutis.usp_ModuleRight_GetAccess` and `ParishAcutis.usp_Diocese_Manage` ActionId 5 (owner decision: no procedure of its own). A change to either procedure's parameters or result columns affects the report; after the merge with `origin/dev` (script `575_ParishAcutis_Diocese_Manage_CongregationInUse.sql` re-creates `usp_Diocese_Manage`) check ActionId 5 still returns the report's columns and `TotalCount`. The report is not yet run against a database (`database.md` sections 2 and 5).
- **Second database not wired:** reports on Event and Donor data need `optionccom_ed`; there is no `EDConnString` and no second Dapper handler yet (`database.md` section 5).
- **DevExpress licence:** every developer and build machine needs a DevExpress licence that includes Reporting (section 2). Since the first `XtraReport`, the strict build on an unlicensed machine fails with `DX1000` (section 6), so a licensed build machine is needed. `DX1000` is never suppressed in a committed file.
- **Access:** the service validates the shared tokens like every other. For the Diocese List the rule is in code (only Acutis tokens, gated by the role's right on the Acutis feature "Diocese", section 3); which users may run each further report (portal, feature right, scope) is for the owner to decide with that report (`.claude/architecture/Platform/backend.md` section 7).

## 9. Keep this note current

Change it in the same change as the code: a new report, endpoint, registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/service-index.md` (endpoint count and tests), `../Platform/backend.md` sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.
