# Catholic Connect - Backend

.NET 10 microservices behind a YARP gateway (code in `Source/Backend`), using Dapper, stored procedures and SQL Server. The Diocese service has 53 endpoints (including shared religious-person features), ParishAcutis has 55, Parish has 540 across migration phases 0 to 13, and Event has 170 across phases 0 to 9. Diocese, ParishAcutis, Parish, Event and Donor are being built (Donor: phases 0 to 2 closed, phase 3 in progress (slice A: Make Donation and the signed payment callback, behind a stub payment gateway), its own database `optionccom_ed`, scripts in `Source/Database/Optionccom_ed`); EventAcutis remains an empty skeleton; Report is the reporting host with DevExpress Reporting (one report, the Diocese List, shown in the `parish-acutis` app; no frontend app of its own). The Event payment provider is not configured yet.

Related documents: `Doc/Frontend/README.md` (the app that will call this API), `.claude/architecture/Platform/backend.md` (how the system works in detail), `.claude/architecture/Platform/database.md` (the data layer), `.claude/skills/backend-api-standards/SKILL.md` (how code must be written) and `.claude/skills/microservice-scaffold/SKILL.md` (adding a service).

## Layout

```
Source/Backend/
  CatholicConnect.slnx    solution
  .editorconfig           code style, enforced by the build
  Directory.Build.props   analyzers on (EnforceCodeStyleInBuild)
  src/Gateway/            CatholicConnect.Gateway - YARP reverse proxy + start page + Swagger UI + Scalar API reference
  src/Services/{Name}/    CatholicConnect.{Name}.API / .Application / .Infrastructure
  src/Report/             CatholicConnect.Report.API / .Application / .Infrastructure (the Report service sits outside src/Services by owner decision)
  src/Shared/             CatholicConnect.Core (web/JWT/Swagger/FluentValidation/Serilog setup)
                          CatholicConnect.Persistence (Dapper handler for SQL Server)
                          CatholicConnect.Unified (constants, ResultArgs, AppEnvironment, helpers, mail, files)
  src/Shared/Common/      DPCommon (shared by Diocese and Parish) and EDCommon (shared by Event and Donor): each has .Application and .Infrastructure only,
                          no API and no port; the host registers it with AddDPCommonSetup() / AddEDCommonSetup() in ServiceExtension
  tests/                  xUnit projects: one pair (API, Application) per service (tests/Services/{Name}, tests/Report for Report), tests/Shared (Unified, Core), tests/Shared/Common (DPCommon, EDCommon) and the gateway
Source/Database/          all SQL: 1.GoLiveScript (one-time) and 2.Script (numbered, re-runnable)
```

## Ports

| Service | Port | Gateway prefix |
|---|---|---|
| CatholicConnect.Gateway | 5080 | - (`/` start page, `/swagger`, `/scalar`) |
| CatholicConnect.ParishAcutis | 5081 | `/parish-acutis` |
| CatholicConnect.EventAcutis | 5082 | `/event-acutis` |
| CatholicConnect.Diocese | 5083 | `/diocese` |
| CatholicConnect.Parish | 5084 | `/parish` |
| CatholicConnect.Event | 5085 | `/event` |
| CatholicConnect.Donor | 5086 | `/donor` |
| CatholicConnect.Report | 5087 | `/report` |

Requests go through the gateway: `http://localhost:5080/{prefix}/api/v1/{Controller}/{Action}`. The next free port is 5088. Keep this table, the table in the scaffold skill, the root `README.md` and `.claude/architecture/Platform/backend.md` in step when a service is added or removed.

## Build, run and test

```
cd Source/Backend
dotnet build CatholicConnect.slnx --no-incremental
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http    # direct calls; use --launch-profile https behind the gateway (its development upstream is https://localhost:5081)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http
dotnet test CatholicConnect.slnx
```

The gateway and every service open a start page at `/` (every launch profile has `"launchUrl": ""`, present but empty): choose **Swagger UI** (`/swagger`) or **Scalar** (`/scalar`). The build must show 0 errors and 0 warnings: warnings are treated as errors and every analyzer rule in `.editorconfig` is an error. `net10.0` needs Visual Studio 2026 or the .NET 10 SDK.

## Settings

Every `appsettings.{Environment}.json` (Development, Pilot, Staging, Live) carries the SQL Server connection strings `ConnString` and `AuditLogDB`, the JWT issuer and audience, the JWT signing key, `SMTPMailConfig` and `ApplicationFilePath:Doc_BasePath`. Development uses Windows authentication on `localhost` and a generated development JWT key, so it starts without extra setup (the SQL Server itself is only needed once a repository runs a query). Pilot, Staging and Live hold `<set-locally>` / `<set-from-environment>` placeholders and the host refuses to start until the JWT key is supplied. Supply real values through user secrets or environment variables: `JWTSetting__SecurityKey`, `SMTPMailConfig__MPassword`, `SMTPMailConfig__SendMailFlag`, `ConnectionStrings__ConnString`, `ConnectionStrings__AuditLogDB`. The Diocese, ParishAcutis and Parish API projects have a `UserSecretsId`: their development connection string (the team's development database) is set with `dotnet user-secrets set "ConnectionStrings:ConnString" "..." --project src/Services/{S}/CatholicConnect.{S}.API`, never in a committed file (without it a service falls back to the committed `localhost` string and every call answers 500). These three services also issue the sign-in tokens of their own users; `JWTSetting:AccessTokenMinutes` (default 1440) is their lifetime. The Event API also issues participant tokens with the audience `{JWTSetting:Audience}.Participant`, so no staff endpoint accepts them, and it refuses to start when `JWTSetting:Audience` is empty; its `EventPortal:PublicBaseUrl` (Development `http://localhost:5182/`, the `event-acutis` app) and `EventPortal:RequireVerifiedEmail` (false while mail is off) are public values.

## Shared helpers (`CatholicConnect.Unified`)

`ApiActionName`, `CommonMethods`, `ConversionHelper`, the Excel helpers (`Excel/ExcelWorkbookHelper`: import templates with BSoft.XlsxForge, uploads read in one pass; `Excel/ExcelListWriter`: exported lists written in one pass with the OpenXML SDK), `HashEncryption`, `UserContextData`, `AppLogger`, `HttpBearerTokenCache`, `DbDataType` and `DefaultValues`, the SMTP `MailService` and the file handler service. Swagger texts live in each service's `Constants/{Name}SwaggerOperationDocs.cs`; messages and log templates in each service's `Application/Constants/{Name}MessageCatalog.cs`.

## Mail and files

Every service has the `SMTPMailConfig` section; sending is off (`SendMailFlag` `"0"`). Every service has `ApplicationFilePath:Doc_BasePath`, **that service's own upload folder** (Development: `D:\CatholicConnectData\{Name}\`, except that the Diocese and Parish services share `D:\CatholicConnectData\DPCommon\`, decision P28 of the Parish migration, because the religious people of the DPCommon library are saved by one portal and read by the other; the other environments are empty until provided, and a service whose `Doc_BasePath` is empty throws on the first file operation).

## Database access

Dapper only (`IDapperHandler` in `CatholicConnect.Persistence`) on SQL Server. Each service's Infrastructure project has `QueryText.cs` (T-SQL text), `StoredProcedure.cs` (schema-qualified procedure names) and `Params.cs` (SQL parameter names in nested classes: `Params.Common`, with `ActionId` and the paging parameters, and `Params.{Controller}` per API controller). Tables and procedures are created by the numbered scripts in `Source/Database/2.Script`, in `dbo` (common to all services) or in the schema named after the owning service; the procedure action is selected by `@ActionId` taken from `DefaultNumber`. See `Source/Database/README.md`.

## Logging

Serilog writes to the console and to `serilogs/{Name}_.log` in each host folder (git-ignored); when `AuditLogDB` is reachable it also writes audit, error, warning and debug tables there (created automatically).

## Tests

Each service has `CatholicConnect.{Name}.API.Tests` and `CatholicConnect.{Name}.Application.Tests`; the shared code has `tests/Shared/CatholicConnect.Unified.Tests` and `CatholicConnect.Core.Tests`; the gateway has `CatholicConnect.Gateway.Tests`. A new controller, action, service or validator comes with its tests in the same change (rule 0.23 of the `backend-api-standards` skill). `dotnet test CatholicConnect.slnx` runs 9,088 tests (2026-11-16): 980 for the shared code and the gateway, 373 for the Diocese service (234 API, 139 Application), 1,015 for the ParishAcutis service (715 API, 300 Application), 6,570 for the Parish service (4,403 API, 2,167 Application), 121 in the DPCommon test project (the religious person service, its form validators and the registrations) and two in the EDCommon one (`tests/Shared/Common`) and one in each of the other three service API test projects (every controller and action has its Swagger text).

## Report service (DevExpress Reporting)

`CatholicConnect.Report` (port 5087, prefix `/report`) is in `src/Report/` and `tests/Report/`, not under `src/Services/` (owner decision), and has no frontend app of its own. It has no API action (only the HTML pages of the Report Portal, below): reports are `XtraReport` classes compiled into the API, either built in code (Diocese List) or laid out in the Visual Studio report designer (Users, `Reports/Users/DXItem`; its data type is listed in `DesignerDataTypeProvider` and `TrustedDataTypeRegistry`), with no web designer and no saved layout, and served by the DevExpress Web Document Viewer endpoint `/report/DXXRDV` (signed-in users only, not in Swagger), which the viewer calls with a report URL such as `DioceseList?search=Ma&isClosed=false`. A read-only `ViewerLayoutStore` finds the report, validates the parameters, calls the service and binds the rows; a refusal reaches the viewer as the API's own message.

- **Diocese List**: the printable Parish Acutis "Diocese Details" list, A4 landscape, filters Search and Status, read through the existing ParishAcutis procedures `usp_ModuleRight_GetAccess` (the access check) and `usp_Diocese_Manage` ActionId 5 (the rows); the Report service has no SQL of its own (owner decision). Only Acutis users whose role has a right on the Diocese feature may run it (403 otherwise); more than 5000 rows is refused with 422 and a message asking to narrow the filters. Shown in `parish-acutis` on `/diocese-report` (Print on the Diocese Details list).
- **Users** (listed as "Diocese Contacts"): a designer report over the same rows, data and access (Code, Email, Mobile); no React page shows it yet.

**Report Portal** (Development only: `ReportPortal:Enabled` is true only in `appsettings.Development.json`; every page answers 404 otherwise). Server-rendered MVC pages of the Report API: `/reports` lists the reports under a menu bar of modules (Diocese, Parish, Event, Donor) and opens each one at `/reports/{name}` in the same tab, where a parameter box and Print open it in the DevExpress JS viewer (client files 26.1.6 from `cdn.jsdelivr.net`), which calls `DXXRDV`. Sign in at `/reports/login` with an Acutis account's e-mail and password, checked by the existing `ParishAcutis.usp_Authentication_GetUser` (the password is compared in SQL Server; no password in configuration); antiforgery on the forms and at most 10 sign-in attempts per minute per client. The API then signs a token with the shared JWT settings into an HttpOnly, Secure, SameSite=Strict cookie (`ReportPortal:SessionMinutes`, 60), which the service reads when a request has no `Authorization` header; the report access checks above still apply. Links are relative, so it works on `https://localhost:5087/reports` and through the gateway on `https://localhost:5080/report/reports`.

Its API project references the commercial packages `DevExpress.AspNetCore.Reporting` and `DevExpress.Reporting.Core` 26.1.6: **every machine that builds the solution needs a DevExpress licence that includes Reporting**. With a trial licence the build stops with `DX1000` (since the first report, exactly that one error); it is never suppressed in a committed file (`-p:WarningsNotAsErrors=DX1000` on the command line only, to check the rest of the build on such a machine). In Development the gateway reaches it over `https://localhost:5087`, like the other services (`http` in Pilot, Staging and Live), so run it with `--launch-profile https`:

```powershell
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile https   # https://localhost:5087, or https://localhost:5080/report through the gateway
```

Details and open items: `.claude/architecture/Report/backend.md`.

## Adding a service

Follow `.claude/skills/microservice-scaffold/SKILL.md`. Coding rules for the code inside a service are in `.claude/skills/backend-api-standards/SKILL.md`.
