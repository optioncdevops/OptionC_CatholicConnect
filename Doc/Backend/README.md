# Catholic Connect - Backend

.NET 10 microservices behind a YARP gateway (code in `Source/Backend`), using Dapper, stored procedures and SQL Server. **Every service is an empty skeleton today**: the hosting, routing, Swagger, JWT validation, logging, mail and file helpers work, but no service has an endpoint yet and nothing issues tokens.

Related documents: `Doc/Frontend/README.md` (the app that will call this API), `.claude/architecture/Platform/backend/SKILL.md` (how the system works in detail), `.claude/architecture/Platform/database/SKILL.md` (the data layer), `.claude/skills/backend-api-standards/SKILL.md` (how code must be written) and `.claude/skills/microservice-scaffold/SKILL.md` (adding a service).

## Layout

```
Source/Backend/
  CatholicConnect.slnx    solution
  .editorconfig           code style, enforced by the build
  Directory.Build.props   analyzers on (EnforceCodeStyleInBuild)
  src/Gateway/            CatholicConnect.Gateway - YARP reverse proxy + start page + Swagger UI + Scalar API reference
  src/Services/{Name}/    CatholicConnect.{Name}Service.API / .Application / .Infrastructure
  src/Shared/             CatholicConnect.Core (web/JWT/Swagger/FluentValidation/Serilog setup)
                          CatholicConnect.Persistence (Dapper handler for SQL Server)
                          CatholicConnect.Unified (constants, ResultArgs, AppEnvironment, helpers, mail, files)
  src/Shared/Common/      DPCommon (shared by Diocese and Parish) and EDCommon (shared by Event and Donor): each has .Application and .Infrastructure only,
                          no API and no port; the host registers it with AddDPCommonSetup() / AddEDCommonSetup() in ServiceExtension
  tests/                  xUnit projects: one pair (API, Application) per service, tests/Shared (Unified, Core), tests/Shared/Common (DPCommon, EDCommon) and the gateway
Source/Database/          all SQL: 1.GoLiveScript (one-time) and 2.Script (numbered, re-runnable)
```

## Ports

| Service | Port | Gateway prefix |
|---|---|---|
| CatholicConnect.Gateway | 5080 | - (`/` start page, `/swagger`, `/scalar`) |
| CatholicConnect.ParishAcutisService | 5081 | `/parish-acutis` |
| CatholicConnect.EventAcutisService | 5082 | `/event-acutis` |
| CatholicConnect.DioceseService | 5083 | `/diocese` |
| CatholicConnect.ParishService | 5084 | `/parish` |
| CatholicConnect.EventService | 5085 | `/event` |
| CatholicConnect.DonorService | 5086 | `/donor` |

Requests go through the gateway: `http://localhost:5080/{prefix}/api/v1/{Controller}/{Action}`. The next free port is 5087. Keep this table, the table in the scaffold skill, the root `README.md` and `.claude/architecture/Platform/backend/SKILL.md` in step when a service is added or removed.

## Build, run and test

```
cd Source/Backend
dotnet build CatholicConnect.slnx --no-incremental
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutisService.API --launch-profile http
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http
dotnet test CatholicConnect.slnx
```

The gateway and every service open a start page at `/` (every launch profile has `"launchUrl": ""`, present but empty): choose **Swagger UI** (`/swagger`) or **Scalar** (`/scalar`). The build must show 0 errors and 0 warnings: warnings are treated as errors and every analyzer rule in `.editorconfig` is an error. `net10.0` needs Visual Studio 2026 or the .NET 10 SDK.

## Settings

Every `appsettings.{Environment}.json` (Development, Pilot, Staging, Live) carries the SQL Server connection strings `ConnString` and `AuditLogDB`, the JWT issuer and audience, the JWT signing key, `SMTPMailConfig` and `ApplicationFilePath:Doc_BasePath`. Development uses Windows authentication on `localhost` and a generated development JWT key, so it starts without extra setup (the SQL Server itself is only needed once a repository runs a query). Pilot, Staging and Live hold `<set-locally>` / `<set-from-environment>` placeholders and the host refuses to start until the JWT key is supplied. Supply real values through user secrets or environment variables: `JWTSetting__SecurityKey`, `SMTPMailConfig__MPassword`, `SMTPMailConfig__SendMailFlag`, `ConnectionStrings__ConnString`, `ConnectionStrings__AuditLogDB`.

## Shared helpers (`CatholicConnect.Unified`)

`ApiActionName`, `CommonMethods`, `ConversionHelper`, `HashEncryption`, `UserContextData`, `AppLogger`, `HttpBearerTokenCache`, `DbDataType` and `DefaultValues`, the SMTP `MailService` and the file handler service. Swagger texts live in each service's `Constants/{Name}SwaggerOperationDocs.cs`; messages and log templates in each service's `Application/Constants/{Name}MessageCatalog.cs`.

## Mail and files

Every service has the `SMTPMailConfig` section; sending is off (`SendMailFlag` `"0"`). Every service has `ApplicationFilePath:Doc_BasePath`, **that service's own upload folder** (Development: `D:\CatholicConnectData\{Name}\`; the other environments are empty until provided, and a service whose `Doc_BasePath` is empty throws on the first file operation).

## Database access

Dapper only (`IDapperHandler` in `CatholicConnect.Persistence`) on SQL Server. Each service's Infrastructure project has `QueryText.cs` (T-SQL text), `StoredProcedure.cs` (schema-qualified procedure names) and `Params.cs` (SQL parameter names in nested classes: `Params.Common`, with `ActionId` and the paging parameters, and `Params.{Controller}` per API controller). Tables and procedures are created by the numbered scripts in `Source/Database/2.Script`, in `dbo` (common to all services) or in the schema named after the owning service; the procedure action is selected by `@ActionId` taken from `DefaultNumber`. See `Source/Database/README.md`.

## Logging

Serilog writes to the console and to `serilogs/{Name}_.log` in each host folder (git-ignored); when `AuditLogDB` is reachable it also writes audit, error, warning and debug tables there (created automatically).

## Tests

Each service has `CatholicConnect.{Name}Service.API.Tests` and `CatholicConnect.{Name}Service.Application.Tests`; the shared code has `tests/Shared/CatholicConnect.Unified.Tests` and `CatholicConnect.Core.Tests`; the gateway has `CatholicConnect.Gateway.Tests`. A new controller, action, service or validator comes with its tests in the same change (rule 0.23 of the `backend-api-standards` skill). `dotnet test CatholicConnect.slnx` runs 913 tests: 903 for the shared code and the gateway, one in each of the six service API test projects (every controller and action has its Swagger text) and two in each of the two group-library test projects (`tests/Shared/Common`, the DI registration entry point).

## Adding a service

Follow `.claude/skills/microservice-scaffold/SKILL.md`. Coding rules for the code inside a service are in `.claude/skills/backend-api-standards/SKILL.md`.
