# Catholic Connect Backend Architecture (how it actually works)

> **Scope:** End-to-end reference for how the Catholic Connect .NET 10 backend is built today, written from the real code in Source/Backend/CatholicConnect.slnx.

A *reference of the running code* in `Source/Backend/`. It does not repeat the scaffold recipe (templates, checklists, step order): that is `.claude/skills/microservice-scaffold/SKILL.md`; nor the coding rules for a feature (one-line signatures, layer duties, validators, audit columns, XML comments): that is `.claude/skills/backend-api-standards/SKILL.md`. Database specifics are in `.claude/architecture/Platform/database.md`. The frontend note is `.claude/architecture/Platform/frontend.md`.

Conventions: paths are repo-relative; secrets are never reproduced here.

## 0. The system in one picture

```text
 Browser SPA (Source/Frontend, not started)
        |  http://localhost:5080/{prefix}/api/v1/{Controller}/{Action}
        v
 CatholicConnect.Gateway (YARP :5080)  --/parish-acutis--> CatholicConnect.ParishAcutis.API :5081
                                       --/event-acutis-->  CatholicConnect.EventAcutis.API  :5082
   also serves /swagger,               --/diocese-->       CatholicConnect.Diocese.API       :5083
   /scalar and a start page            --/parish-->        CatholicConnect.Parish.API        :5084
                                       --/event-->         CatholicConnect.Event.API         :5085
                                       --/donor-->         CatholicConnect.Donor.API         :5086

 every service --Dapper (Microsoft.Data.SqlClient)--> SQL Server database "CatholicConnect"  (ConnString)
 every host    --Serilog sinks------------------------> SQL Server database "CatholicConnect_AuditLog" (AuditLogDB, optional)
 every service --SMTP---------------------------------> mail (SMTPMailConfig)
```

Facts that surprise newcomers:

- **Diocese, ParishAcutis, Parish, Event and Donor are being built; EventAcutis is an empty skeleton.** Diocese includes its administration and shared religious-person features (`../Diocese/backend.md`); Parish includes phases 0 to 9 and 12 to 14 (`../Parish/backend.md`); Event includes staff and participant features through phase 9 (`../Event/backend.md`); Donor includes its phases 0 to 5 (`../Donor/backend.md`). The skeleton services have no endpoint yet. Hosting, gateway routing, Swagger/Scalar, JWT validation, CORS, logging, mail and file helpers are in place.
- **The Diocese service issues the tokens of diocese users** (`Authentication/SignIn`, `JwtTokenGenerator` in its API project, decision D1 of `Doc/Migration/DiocesePortal/README.md`) and **the ParishAcutis service issues the tokens of Acutis users** (same approach, decision D-A5 of `Doc/Migration/ParishAcutis/README.md`; claims without a diocese) and **the Parish service issues the tokens of parish users** (decision P1 of `Doc/Migration/ParishPortal/README.md`; claims with the diocese and the parish, `SessionField.ParishId`) and **the Event service issues the tokens of Event portal staff** (decision EV2 of `Doc/Migration/Event/README.md`; the same claims as Parish, flag `HasEventPortalAccess`, rights in `Event.ModuleRight`). Every service *validates* tokens with the shared key and rebuilds `UserContextData` from their claims (section 2.5). Which service issues the tokens of the donor users is open until phase 8 (section 7).
- **The Donor service issues the tokens of donor-app users** (Donor phase 0, 2026-11-14; claims with the organisation, `SessionField.OrganizationId`; its own database `optionccom_ed`; `../Donor/backend.md`).
- **No Entity Framework.** `CatholicConnect.Persistence` holds only `IDapperHandler` / `DapperHandler`. **Dapper cache rule (2026-11-17):** `QueryMultipleAsync` passes a `DynamicParameters` to Dapper as a private subclass (`GridParameters`); without it, a list read (a grid whose first result type equals the result type of a later `QueryFirstOrDefaultAsync` / `QueryAsync` of the same procedure) made the later single read fail with SQL error 201 ("expects parameter @ActionId") until the process restarted, because Dapper builds the grid cache entry without example parameters. It broke `Budget/GetExpenseById` (phase 7) in 4 e2e cases; found with an Extended Events capture and a scratch reproduction; no automated test (DapperHandler needs a database: `Persistence` has no test project). **Side effect found by the Donor phase 6 e2e (2026-11-19):** a `DbType.Decimal` parameter added with `precision` / `scale` fails in that copy with SQL error 8114 ("Error converting data type void type to decimal"); pass a decimal to a `QueryMultipleAsync` call without precision / scale (the Donor report amounts do), or fix the copy in `DapperHandler` in a shared change (open). Tables and stored procedures are scripts in `Source/Database/2.Script`, created in `dbo` (common to all services) or in the schema named after the owning service; a feature's procedure takes `@ActionId`, whose value is a `DefaultNumber` member (database note, section 3.1).
- Services do **not** reference each other's projects and none calls another over HTTP yet. They share one database.
- The gateway has no auth and no database; it only routes and aggregates API docs.

## 1. Solution map

`Source/Backend/CatholicConnect.slnx`; target framework `net10.0` everywhere (needs Visual Studio 2026 or the .NET 10 SDK). Style is enforced by the build: `.editorconfig` (many `error` rules: block-scoped namespaces, no `var` for built-ins, `ArgumentNullException.ThrowIfNull` on public parameters, XML docs, naming) and `Directory.Build.props` (`EnforceCodeStyleInBuild`, `GenerateDocumentationFile`, `TreatWarningsAsErrors` **true**, no generated `web.config`). Every `.editorconfig` severity is `error`, `silent` or `none`, so the solution, tests included, builds with 0 warnings and any new one fails the build (backend-api-standards rule 0.16). `CA1716` is `none` because one service is called `Event` (a Visual Basic keyword); `csharp_style_prefer_top_level_statements` is `true:error` because every `Program.cs` uses top-level statements.

### 1.1 Shared projects (`src/Shared/`)

| Project | Purpose | Key contents |
|---|---|---|
| `CatholicConnect.Unified` | Constants and helpers, no web hosting logic. References `Newtonsoft.Json` and `BSoft.XlsxForge` 1.2.0 (decision D11) | `Constant.cs` (route template `api/v1/[controller]/[action]`; `ApiRouteConstants.LegacyForward` `~/api/v1/Legacy/{legacyController}/{legacyAction}` and `LegacyApiPrefix` `/api/v1/`, used by the Diocese legacy forwarder since 2026-11-19, `DBConnectionName`, `ConfigSection`, `CorsPolicy`, `SwaggerDocs`, `SwaggerModuleDoc`, `LogName`, `LogProperty`, `JWTDocs`, `SessionField`), `ResultArgs.cs`, `MessageCatalog.cs` (`APIHttpType`, `ErrorCodes`, `ErrorMessages`, `AuditLogMessages`, `ExceptionMessages`, `HttpClientLogMessages`, `SmtpLogMessages`), `ApiActionName.cs` (one empty nested class per service), `AppEnvironment`, `CorsExtension`, `AppLogger`, `CommonMethods`, `ConversionHelper` (with `ConversionHelper.Excel.cs`: `ToCellText`, a workbook cell as text; `ConversionHelper.Experience.cs`: `ToExperienceText`, the years, months and days of a posting), `Excel/*` (`ExcelListWriter.Build(ExcelListDefinition)` (since Parish phase 13 step A) writes an exported list (the title lines, a bold header row with a filter, typed dates and numbers, text as inline strings so a value is never a formula, the footer line, the header frozen) with the OpenXML SDK in one pass, because the XlsxForge cell and range writers also grow with the square of the row count (5.4 s for 1,000 rows cell by cell, 12.8 s for 5,000 rows as one range, 2026-11-14), with `ExcelListColumn` and `ExcelListValueKind`; `ExcelWorkbookHelper`: `BuildTemplate` builds an import template in memory with BSoft.XlsxForge, drop-downs fed by the hidden `Datasource` sheet; `ReadSheets` reads an upload in one forward pass with the OpenXML SDK the package is built on, because the package's own readers slow down with the square of the row count (134 s for 10,000 rows of 19 columns, 2026-11-12), checks the sheets and headers and stops past a sheet's row limit; `ExcelSheetDefinition`, `ExcelColumnDefinition`, `ExcelSheetRow`, `ExcelReadResult` / `ExcelReadStatus`; first used by the Parish imports), `HashEncryption`, `Enums/{DbDataType,DefaultNumber,DefaultValues}`, `MailService/*`, `Services/*` (file handler, remote bearer token cache), `PasswordResetSetting`, `LoginTransferSetting`, `LoginTransferPortal`, `MailContents.PasswordResetLink` (the Acutis reset mail), `Excel/*` (the one door to the company package BSoft.XlsxForge, decision D11: build a workbook to bytes, read the first sheet; registered by `AddExcelWorkbookSetup`; features never call the library; first used by the ParishAcutis reading import), `ConversionHelper.ToDateOnlyNull`, `FileDownloadResult.FileName` (a file answer of `BaseController.ApiFileResultArgs` now carries its download name), `Models/{UserContextData,BearerTokenRequest,PagedQueryDTO,PagedResult}`, `Constant.Paging`, `ValidationMessages` (shared list validation texts), `EventPortal/EventPortalSetting` (`PublicBaseUrl` and `RequireVerifiedEmail`, bound by Event), `LegacyDioceseApi/LegacyDioceseApiSetting` (the `LegacyDioceseApi` section, bound by Diocese only), plus the event portal public URL and verification settings from the other branch. |
| `CatholicConnect.Persistence` | Database access shared by all services. References Unified, Dapper 2.1.89, Microsoft.Data.SqlClient 7.1.1 | `Handlers/{IDapperHandler,DapperHandler}` only |
| `CatholicConnect.Core` | ASP.NET wiring for every host. References Unified; FluentValidation 12, JwtBearer 10, Swashbuckle 10 (+ Annotations), Scalar.AspNetCore, Microsoft.Data.SqlClient, Serilog.AspNetCore + Serilog.Sinks.MSSqlServer | `BaseController` (its status map has a 503 arm since 2026-11-19, section 2.3), `ResultArgsHandler`, `CommonServiceExtension`, `CommonAppExtension`, `FluentValidationExtension` + `FluentValidationFilter`, `ApiStartPage`, `JWTSetting`, `PagedQueryDTOValidator`, `SwaggerDocsInspector`, `Extension/SerilogExtension`, `Middlewares/{GlobalExceptionHandlerMiddleware,LoggingContextMiddleware}` |

**Group libraries (`src/Shared/Common/{G}Common/`).** Code that exactly two services share lives in a group library, not in either service. It is **not a service**: no API project, no controller, no port, no gateway route. It is compiled into the hosts of its member services and registered through DI like their own repositories and services. Each library has `CatholicConnect.{G}Common.Application` (`{G}CommonExtension.Add{G}CommonSetup(this IServiceCollection)`, `Constants/{G}CommonMessageCatalog.cs`) and `CatholicConnect.{G}Common.Infrastructure` (`QueryText.cs`, `StoredProcedure.cs`, `Params.cs` with `Params.Common`); root namespaces `CatholicConnect.{G}Common.{Application|Infrastructure}`. `EDCommon` is a skeleton. `DPCommon` holds the religious people of the Parish migration phase 4 step B (decision P21): `Application` has `Contracts/ReligiousPerson/IReligiousPersonService.cs`, `Services/ReligiousPerson/ReligiousPersonService.cs` (every method takes the type 8 / 9 / 35 from the calling controller; scope from `UserContextData`: the diocese, narrowed to the parish when the token has one; photos under `People/Photos` through `IFileHandlerService`), `Validators/ReligiousPerson/ReligiousPersonValidators.cs` (the form validators, registered by `AddDPCommonSetup` with `AddValidatorsFromAssembly`: a recorded deviation from "validators in the API project", rule 0.20, because both APIs bind the same DTOs; the query validators stay in each API because `PagedQueryDTOValidator` is in Core) and `Constants/DPCommonMessageCatalog.cs` (`DPCommonMessages`, `DPCommonLogMessages`, `DPCommonFilePaths`); `Infrastructure` has the DTOs and results, `IReligiousPersonRepository` / `ReligiousPersonRepository`, `Constants/ReligiousPersonLimits.cs` (`ReligiousPersonType`, the limits) and the data-layer files (`StoredProcedure`: `dbo.usp_ReligiousPerson_Manage` and the two table types). The controllers stay in each API (three per portal, one per feature right). The SQL objects of DPCommon are in `dbo` (owner decision 2026-11-12, item 11 of section 7).

| Library | Shared by | Registered by | Tests |
|---|---|---|---|
| `DPCommon` | Diocese, Parish | `services.AddDPCommonSetup()` in each host's `ServiceExtension` | `tests/Shared/Common/DPCommon/CatholicConnect.DPCommon.Application.Tests` (121 tests: the religious person service, the form validators, the registrations) |
| `EDCommon` | Event, Donor | `services.AddEDCommonSetup()` in each host's `ServiceExtension` | `tests/Shared/Common/EDCommon/CatholicConnect.EDCommon.Application.Tests` (2 tests) |

The `Application` project of each member service references the library's `Application` project (see 1.6). Put code in a library only when it is identical for both services; a change to it changes both services. How to add one: `microservice-scaffold` skill, section 2.

### 1.2 Services (`src/Services/{S}/`)

Each service also has its own notes, `.claude/architecture/{S}/{backend,database,frontend}.md`: identity, endpoints, settings, tests, SQL objects and frontend pages of that service only. This note keeps what is common to all of them.

Each service has three projects: `CatholicConnect.{S}.API` (host), `.Application` (business layer), `.Infrastructure` (data layer). **The project name, folder, assembly and namespace are the same and contain no `Service`** (`<RootNamespace>CatholicConnect.{S}.{API|Application|Infrastructure}</RootNamespace>`; the projects were renamed from `CatholicConnect.{S}Service.*` on 2026-11-09), so `CatholicConnect.Parish.Application.Services.Parish` holds `ParishService`.

| Service `{S}` | Port | Gateway prefix | Swagger doc / log name | Registrations in `AddDIServicesSetup` |
|---|---|---|---|---|
| `ParishAcutis` | 5081 | `/parish-acutis` | `ParishAcutis` | Dapper handler, repository, service, validators, mail, file handler |
| `EventAcutis` | 5082 | `/event-acutis` | `EventAcutis` | Dapper handler, repository, service, validators, mail, file handler |
| `Diocese` | 5083 | `/diocese` | `Diocese` | same, plus the legacy school system forwarder (`LegacyDioceseApiSetting`, `AddHttpForwarder()` from Yarp.ReverseProxy 2.3.0, the only service with that package; `../Diocese/backend.md` section 3) |
| `Parish` | 5084 | `/parish` | `Parish` | same |
| `Event` | 5085 | `/event` | `Event` | same |
| `Donor` | 5086 | `/donor` | `Donor` | same |

Files in each service (all empty classes except the registrations):

```text
API              Program.cs  ServiceExtension.cs  GlobalUsings.cs  Constants/{S}SwaggerOperationDocs.cs
                 Controllers/{S}/{S}Controller.cs   Validators/{S}/{S}DTOValidator.cs
                 Properties/{launchSettings.json, PublishProfiles/FolderProfile.pubxml}   appsettings{,.Development,.Pilot,.Staging,.Live}.json
Application      Constants/{S}MessageCatalog.cs ({S}ErrorCodes, {S}Messages, {S}LogMessages)
                 Contracts/{S}/I{S}Service.cs   Services/{S}/{S}Service.cs
Infrastructure   QueryText.cs (T-SQL text)  StoredProcedure.cs (schema-qualified procedure names)  Params.cs (SQL parameter names: Params.Common + Params.{Controller})
                 Interfaces/{S}/I{S}Repository.cs   Repositories/{S}/{S}Repository.cs
                 Models/Input/{S}/{S}DTO.cs   Models/Output/{S}/{S}Result.cs
```

The Application skeleton classes and the `I*` interfaces are empty on purpose (no constructor parameters until the first method uses them). `ServiceExtension` already registers `IDapperHandler`, the repository/service pair as `Scoped`, `AddValidatorsFromAssembly`, mail and the file handler. Diocese and Parish also call `AddDPCommonSetup()`, Event and Donor `AddEDCommonSetup()` (section 1.1), right after their own service registration.

### 1.3 Gateway (`src/Gateway/CatholicConnect.Gateway`)

`Microsoft.NET.Sdk.Web`, Yarp.ReverseProxy 2.3.0, Scalar.AspNetCore 2.18.3, references `CatholicConnect.Core`. Files: `Program.cs`, `GatewayServiceCatalog` (reads `Gateway:Services`, builds routes/clusters), `GatewayMessages`, `GatewayDocsCatalog` (discovers each service's Swagger doc names at runtime), `GatewaySwaggerUi`, `GatewayScalarUi`, `GatewayOpenApiRewrite`, `GatewayStartPage`, `GatewayDocs` (title "Catholic Connect API Gateway").

### 1.4 Ports table (keep in step with `README.md`, `Doc/Backend/README.md` and the microservice-scaffold skill)

Gateway 5080; services 5081 to 5086 as in 1.2. The next free port is **5087**. Each API host has `http` and `https` launch profiles on the same port number (one scheme per profile) plus an IIS Express profile; the gateway talks to services over `http` in every environment.

### 1.5 Tests

| Path | State |
|---|---|
| `tests/Services/{S}/CatholicConnect.{S}.API.Tests` and `.Application.Tests`, `tests/Shared/CatholicConnect.{Unified,Core}.Tests`, `tests/Gateway/CatholicConnect.Gateway.Tests` | xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.11.0, runner 4.0.1, `FrameworkReference Microsoft.AspNetCore.App`, one `ProjectReference` to the project under test. **The four services other than Diocese and ParishAcutis have an empty Application test project and one API test, the Swagger documentation check; the Diocese test projects hold 2,997 tests (1,830 API, 1,167 Application, 2026-11-19, after phase 11 steps D11-A to D11-H and owner decision O15) and the ParishAcutis ones 1,278 (836 API, 442 Application, 2026-11-19, after O15).** The Donor test projects hold 1,618 (1,045 API, 573 Application; after phase 6, 2026-11-19), and the Parish and Event counts are in section 3.1. `CatholicConnect.Unified.Tests` (761 tests on 2026-11-19, `UserContextDataTests` covering `OrganizationId`, `LegacyDioceseApiSettingTests`), `CatholicConnect.Core.Tests` (234 on 2026-11-19, the 503 arm of `BaseController` included) and `CatholicConnect.Gateway.Tests` (85) cover the shared code and the gateway; the two group-library test projects (`tests/Shared/Common/{DP,ED}Common`) hold 2 tests each (the registration entry point): 2,090 tests in all (2026-11-10). `CatholicConnect.Persistence` has none (`DapperHandler` needs a database). Tests are written with the code they test, in folders that mirror the source (`backend-api-standards` rule 0.23) |
| `.claude/phases/{S}/phase-N-*/e2e-phaseN[-ed].ps1` | PowerShell end-to-end scripts against a running API (curl.exe, SQL fixtures with a run tag, cleanup in `finally`, no secrets printed, no DDL). Event: `-ed` scripts for phases 0 to 7 on `optionccom_ed`; phase 6 (`e2e-phase6-ed.ps1`, 117 cases) and phase 9 (`e2e-phase9-ed.ps1`, 78 cases) added 2026-11-17. Results and defects: the phase `TEST.md` and `LOG.md` |

### 1.6 Project reference direction

```text
API -> Application -> Infrastructure -> CatholicConnect.Persistence -> CatholicConnect.Unified
API -> CatholicConnect.Core -> CatholicConnect.Unified
Application of Diocese and Parish -> DPCommon.Application -> DPCommon.Infrastructure -> CatholicConnect.Persistence   (DPCommon.Application also -> CatholicConnect.Unified)
Application of Event and Donor    -> EDCommon.Application -> EDCommon.Infrastructure -> CatholicConnect.Persistence   (EDCommon.Application also -> CatholicConnect.Unified)
Gateway -> CatholicConnect.Core
```

References are transitive, so the API host also sees Infrastructure, Persistence and Unified. Application cannot see `CatholicConnect.Core` (no `BaseController`, no `JWTSetting` there: put shared types an Application class needs in `CatholicConnect.Unified`). Never reference another service's projects; a group library (section 1.1) is not a service, and it never references one.

## 2. Request flow and cross-cutting behaviour

### 2.1 Layers

```text
HTTP -> {Feature}Controller (BaseController; one return line: ApiResultArgs(await service.X(), APIHttpType.HttpY))
     -> I{Feature}Service   (business rules; builds ResultArgs; logs with AppLogger + {S}LogMessages)
     -> I{Feature}Repository (IDapperHandler + StoredProcedure / QueryText / Params constants)
     -> SQL Server
```

Route: `BaseController` has `[Route("api/v1/[controller]/[action]")]`, `[ApiController]`, `[Produces("application/json")]`; `[action]` resolves from `[ActionName(ApiActionName.{S}.X)]`, so a URL is `api/v1/{ControllerWithoutSuffix}/{ActionName}`, for example `api/v1/Parish/GetParishes`. Through the gateway: `http://localhost:5080/parish/api/v1/Parish/GetParishes` (the prefix is stripped before forwarding). Controllers carry `[ApiExplorerSettings(GroupName = SwaggerModuleDoc.{S})]`. Swagger text of an action is the `{Action}Summary` / `{Action}Description` constant pair in the service's `Constants/{S}SwaggerOperationDocs.cs`.

### 2.2 Validation

`AddFluentValidationSetup` adds `FluentValidationFilter` (CatholicConnect.Core) to every controller: it runs the registered `IValidator<T>` of each action argument, puts the failures in the model state and answers through the same invalid-model-state factory as a binding error. An invalid model is answered with HTTP **400** and a `ResultArgs` body (`StatusCode` 400, `StatusMessage` "Invalid Request.", `Errors[]` of `{field, message}`, `TraceId`) before the action runs. Validators live in the API project `Validators/{Feature}/` and are registered by `AddValidatorsFromAssembly`.

**Rich text (owner decision P67, extended 2026-11-17).** A field the frontend fills with the shared Jodit editor is stored as sanitised HTML and shown with `RichTextView` without further escaping, so its service calls `ConversionHelper.ToSafeRichText` (`CatholicConnect.Unified/ConversionHelper.RichText.cs`: allow-list of tags and `href` links, no script, event attribute, javascript: link or style; null when no text is left) before the repository, and a required field is checked in its validator with `Must(m => ConversionHelper.ToSafeRichText(m) is not null)`. Fields today: Parish announcements, pastor message, posts, connect cards; Diocese Bishop's Message (script 120, limit 20000) and the `History` of the diocese, parishes and mission parishes; Parish `History` of the parish and of mission parishes. Every other text field, `Notes` included, stays plain text.

### 2.3 Result envelope and status mapping

- `ResultArgs` (`CatholicConnect.Unified/ResultArgs.cs`): `StatusCode` (long, default **200**), `StatusMessage` (default "Success"), `ResultData` (object), `Errors`, `TraceId`, `Timestamp` (UTC), `RowUniqueId`. `ResultArgs<T>` has a typed `ResultData`.
- `BaseController.ApiResultArgs(result, APIHttpType)` runs `ResultArgsHandler.SetResultArgs`: a non-zero `StatusCode` is kept; only `StatusCode == 0` is derived from the verb. Because the envelope default is 200, a service that never sets `StatusCode` answers 200 for every verb. A null result gives 400.
- Status code to HTTP response (`BaseController.GetResponseByStatusCode`):

| `StatusCode` | HTTP response |
|---|---|
| 200, 102 | `Ok(body)` |
| 201 | `Created("", body)` |
| 202 | `Accepted(body)` |
| 204 | `NoContent()` |
| 400, 401, 404, 409, 422 | `BadRequest` / `Unauthorized` / `NotFound` / `Conflict` / `UnprocessableEntity` with the body |
| 403, 408, 412, 415, 500, 503 | `StatusCode(n, body)` with the body (the 503 arm was added on 2026-11-19 for the Diocese legacy forwarder, `DioceseErrorCodes.LegacyApiUnavailable`; before, 503 fell to the last row and answered 400; `ErrorCodes` has no 503 member, a service names it in `{S}ErrorCodes`) |
| 205 Deleted | `Ok(body)` |
| 206 Exist, -99 AlreadyExist | `Conflict(body)` |
| anything else (203 Failed, -1, 0) | **`BadRequest(body)` (HTTP 400)** |

- `ErrorCodes`: Success 200, Created 201, Updated 202, Failed 203, NoRecordFound 204, Deleted 205, Exist 206, CustomMessage 102, BadRequest 400, UnAuthorized 401, Forbidden 403, NotFound 404, RequestTimeOut 408, Conflict 409, PreconditionFailed 412, UnsupportedMediaType 415, InternalServerError 500, AlreadyExist -99, NoRowsAffected 0, NotExist -1, plus UnprocessableEntity 422. Service-specific codes go in `{S}ErrorCodes` (Application `Constants/`), never in `CatholicConnect.Unified`.
- `GlobalExceptionHandlerMiddleware` (first in the pipeline) turns an uncaught exception into HTTP 500 with `{StatusCode:500, StatusMessage:"An internal server error occurred.", TraceId}`; the exception message is not sent, the trace id is logged with the exception. If the response already started, the exception is rethrown.

### 2.4 Pipeline order (every service host)

`AppEnvironment.CreateBuilder` -> `AddSerilogConfiguration` -> `AddCommonServicesSetup` -> `AddFluentValidationSetup` -> `AddDIServicesSetup` -> `AddSwaggerGenSetup(doc, assembly)` -> `AddAuthenticationSetup` -> `AddCorsSetup` -> `Build` -> `UseCustomMiddlewareSetup` (exception handler) -> `UseCommonAppSetup` (serves `GET /swagger/docs.json`, Swagger, Swagger UI at `/swagger`, CORS, `UseAuthentication`, `LoggingContextMiddleware`, `UseAuthorization`) -> `MapControllers` -> `MapApiHomeSetup` (`GET /` start page with the cards for `/swagger` and `/scalar`, and the Scalar API reference at `/scalar`). A service has no `/health` endpoint. **HTTPS redirection is not used in services** (TLS ends at the gateway or IIS).

### 2.5 Authentication and authorization

- `AddAuthenticationSetup` reads `JWTSetting` (`Issuer`, `Audience`, `SecurityKey`), throws at startup when the section is missing or the key is shorter than 32 characters, and registers JWT bearer with a **symmetric key**, `ValidateIssuerSigningKey` true, `ValidateIssuer` / `ValidateAudience` true when the value is configured (it is, in every committed file), `ClockSkew` zero, `SaveToken` true, plus `AddAuthorization()`.
- All six hosts share the **same issuer (`CatholicConnect`), audience (`CatholicConnect.Clients`) and, per environment, the same signing key** (Development holds a generated 64-character development key, identical in the six services; Pilot, Staging and Live hold `<set-from-environment>`, shorter than 32 characters, so the host refuses to start until `JWTSetting__SecurityKey` is supplied).
- Claim names are the constants of `SessionField` (`UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `RoleId`, `DioceseId`, `ParishId`, `OrganizationId`; the parish claim is written only by the Parish service, 2026-11-11, the organisation claim only by the Donor service, 2026-11-14); `UserContextData` (`CatholicConnect.Unified/Models`: `UserId`, `DioceseId`, `ParishId`, `RoleId`, `UserDetails`) is the one user context, registered **scoped** by `AddCommonServicesSetup` and built per request by `UserContextData.FromClaims` from the validated token's claims (an anonymous request gives an empty context, `UserId` 0; a claim that is absent gives 0). `JWTSetting:AccessTokenMinutes` (default 1440) is the lifetime of a token the Diocese, ParishAcutis or Parish service issues.
- **The Participant scheme (Event service only, Event phase 5, decision P5-1).** `ParticipantAuthentication.AddParticipantAuthentication` registers a second JWT bearer scheme `Participant` for the participants of the public event portal: the same `JWTSetting` key and issuer, but the audience `{JWTSetting:Audience}.Participant` (`CatholicConnect.Clients.Participant`). **The audience rule:** every staff scheme validates the configured audience, so a participant token is refused (401) by every staff endpoint of every service, and a staff token by the participant controllers; a service that issues a second kind of token must give it its own audience, and the Event API refuses to start when `JWTSetting:Audience` is empty (otherwise the staff scheme would not check it). The participant token carries `UserId` (the participant id), `UserName`, `Email`, `FirstName`, `LastName` and no `RoleId`, `ParishId` or `DioceseId`; `UserContextData` reads it as usual (RoleId 0, ParishId 0). The participant controllers use `[Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)]` (`.../Event/backend.md`, section 3).
- The Diocese and Parish controllers carry `[Authorize]` (only `SignIn` is anonymous) and their menu rights (`Diocese.ModuleRight`, `Parish.ModuleRight`) are checked on the server before every guarded action (each service's `FeatureAccessFilter`; the Parish one reads the right of the role in the token's parish, parish row else default row). `BaseController` has no `[Authorize]` and there is no fallback policy, so a controller of another service must add it with its first endpoint.
- The Donor `AuthenticationController` is `[Authorize]` (`SignIn`, `ForgotPassword`, `ResetPassword` anonymous), its `RegistrationController` is anonymous, and its `LookupController` (every role), `OrganizationController` (SuperAdmin), `DonorController` (Admin), `ProfileController` (Admin, Donor) and `GroupController`, `MembershipController`, `SubscriptionController`, `CommitmentController`, `GivingController` (Donor) are `[Authorize]` with a class-level `[DonorRoleAccess]`; its `PaymentController` (phase 3, the payment provider's callbacks) is anonymous but carries `[PaymentSignature]`: the Donor `PaymentSignatureFilter` (a resource filter, before model binding) answers 401 unless the `X-Payment-Signature` header is the HMAC-SHA256 of the raw body under `PaymentGateway:CallbackSecret` (user-secrets / environment only); phase 4 (2026-11-17): `EventDonorController` (Donor; details and images also Admin), `EventSettingController` (Admin), `EventShareController` and `EventTreeController` (no class role: every action carries its own `[DonorRoleAccess]`, which wins over a class one; `EventShare/Resolve` is anonymous, takes the share token in the body and answers one generic 404; the Donor service has no rate limiter, so Resolve is not rate limited: open item); phase 5 (2026-11-18): `SurveySettingController` (Admin), `SurveyAnswerController` (Donor) and `SurveyReportController` (Admin, SuperAdmin) with a class-level role, `FeedbackController`, `SurveyController` and `SurveyShareController` with a role per action (`Survey/GetImage` every role, the scope checked in the procedure; `SurveyShare/Resolve` anonymous, the survey share token in the body, one generic 404, not rate limited either); Donor has no feature rights (the menu is per role), so its `DonorRoleAccessFilter` checks that the token's role is one the action allows and re-reads the role, organisation and licence from the database (`Donor.usp_Authentication_GetAccess`) before every action marked `[DonorRoleAccess]`. `BaseController` has no `[Authorize]` and there is no fallback policy, so a controller of another service must add it with its first endpoint.

### 2.6 CORS

`AddCorsSetup(configuration, environment)` (gateway and every service) registers the policy `AllowSpecificOrigins`. A comma-separated `Cors:AllowOrigin` allows only those origins and then allows credentials; `*` allows any origin without credentials. With **no** `Cors:AllowOrigin` setting any origin is allowed **only in Development**; in Pilot, Staging and Live no cross-origin call is allowed until the setting is deployed (security review L4, 2026-11-17: the browsers call the gateway, so Live and Pilot must set `Cors:AllowOrigin` on the gateway to the frontend origins; the services behind it need none). Any method, any header. `SwaggerExposure.IsEnabled` (Unified) decides where the documentation is served: **Swagger UI, the Swagger JSON, the document list, the Scalar page and the start page of every service and of the gateway exist only in Development and Staging**; in Pilot and Live they answer 404, and the gateway start page then shows no documentation links. Tests: `Unified.Tests/CorsAndSwaggerExposureTests.cs`, `Core.Tests/CommonAppExtensionTests.cs`, `Gateway.Tests/GatewayStartPageTests.cs`.

### 2.7 Logging (Serilog)

`AddSerilogConfiguration(contentRootPath, auditConnectionString, LogName.X)` in `CatholicConnect.Core`:

- **Console** and a **daily rolling file** `{ContentRoot}/serilogs/{LogName}_.log` (30 files kept; git-ignored). Minimum level Information; `Microsoft` and `System` overridden to Warning, `Microsoft.Hosting.Lifetime` to Information.
- **SQL Server sinks** (`Serilog.Sinks.MSSqlServer`), only when `AuditLogDB` answers within 3 seconds at startup (otherwise a console warning and file-only logging): auto-created tables `{LogName}_audit_log` (events with a `ChangeData` property), `{LogName}_error_logs`, `{LogName}_warning_logs`, `{LogName}_debug_logs` (columns in the database note, section 2.1). The database user needs the right to create tables. Because the minimum level is Information, **nothing reaches `_debug_logs`**.
- `LoggingContextMiddleware` (after authentication) adds `UserId` (the `UserId` claim, else the identity name, else `"Anonymous"`) and `ActionName` (the request path) to every event. `BaseController.AuditSeriLog(userId, controller, action, changeData)` writes an audit event; nothing calls it yet.
- Write log text with `AppLogger.LogX(logger, exception, {S}LogMessages.X, args)` or `[LoggerMessage]` partial methods, never `ILogger.LogX` directly (analyzer CA1848).

### 2.8 Configuration and the Environment key

`AppEnvironment.CreateBuilder` picks the environment: `ASPNETCORE_ENVIRONMENT` / `DOTNET_ENVIRONMENT` / `--environment`, else the `"Environment"` key of `appsettings.json` (committed value `Development`), else Production. It then layers `appsettings.{Environment}.json` (Development, Pilot, Staging, Live).

| Host | Keys (names only) |
|---|---|
| every service | `ConnectionStrings:ConnString` / `AuditLogDB` (SQL Server), `JWTSetting:Issuer/Audience/SecurityKey`, `SMTPMailConfig:SendMailFlag/SMTPServer/SMTPPort/DisplayName/MUserName/MPassword/IsSSLEnabled/ContactUsMailId/CCMailId/LoginURL`, `ApplicationFilePath:Doc_BasePath` (the service's own file folder; no default, never the gateway's `wwwroot`; the file service throws when it is empty), optional `Cors:AllowOrigin` |
| Diocese only | `LegacyDioceseApi:BaseUrl/TimeoutSeconds/TokenMinutes` (`TokenMinutes` held between 1 and 60) and `LegacyDioceseApi:SigningKey` (a secret: user-secrets or `LegacyDioceseApi__SigningKey` only, never committed); the link of each diocese to the legacy system is not a setting but `dbo.Diocese.LegacyDioceseId` / `LegacyUserId` (owner decision O15, script 152, edited on the Acutis Diocese form); details `../Diocese/backend.md` section 5 |
| Gateway | `Gateway:SwaggerRoutePrefix`, `Gateway:Services:{kebab}:{Enabled,Label,PathPrefix,UpstreamOrigin,DangerousAcceptAnyServerCertificate}`; no connection strings, no JWT |

Development connection strings use Windows authentication on `localhost`; Pilot, Staging and Live hold `<set-locally>` for user and password (database note, section 1). No password is committed. Pilot, Staging and Live carry localhost gateway upstreams as Development does.

### 2.9 Mail and files

- Mail: `CatholicConnect.Unified.MailService` (`ISmtpMailService.SendMailAsync` with one retry, `FormatMailContent`; `MailContents` has the branded shell and the bodies `NewUserCredentials`, `PasswordResetCode`). `SendMailFlag` `"0"` is committed (sending is **off**), `MUserName`, `MPassword` and `ContactUsMailId` are `<set-locally>`; to send, set `SMTPMailConfig__SendMailFlag=1` and the other values through the environment or user secrets.
- Files: `FileHandlerService` is rooted at `Doc_BasePath`, resolves every relative path against it, rejects anything that would leave it and reduces client file names to their name part. Development uses `D:\CatholicConnectData\{S}\`, one folder per service; the other environments are empty until provided. Files leave a service only through its authenticated download action (`backend-api-standards` rule 0.18).
- Remote sign-in: `HttpBearerTokenCache` (registered by `AddHttpBearerTokenCacheSetup()`, not used by any service yet) caches a remote bearer token until shortly before expiry; credentials and tokens are never logged.

## 3. Endpoints

The Diocese (257 endpoints), ParishAcutis (55), Parish (553) and Event (171) services have endpoints (see each service's `endpoints.md`). Donor (182) has the endpoints of its phases 0 to 6 (`../Donor/endpoints.md`); EventAcutis remains an empty skeleton, with empty feature constants and no endpoints.

### 3.1 Service index (keep in step with the service notes)

**Moved to `service-index.md` next to this file (same text, 2026-11-17, so that this note stays short): the one-row-per-service index (endpoint counts, projects, state). Open it when you add a service or an endpoint, or need the state of every service at a glance; a change of that kind is made there.**

## 4. Gateway

- Routes: for each enabled `Gateway:Services` entry, `{PathPrefix}/{**catch-all}` with the transform `PathRemovePrefix`, cluster `{name}-cluster` with one destination `UpstreamOrigin`. The host throws at startup when no service is enabled or an entry has no `UpstreamOrigin`. A route to a service that is not running answers 502.
- Docs: `GatewayDocsCatalog` reads `{UpstreamOrigin}/swagger/docs.json` of each service (3 s timeout, cached 30 s, retried after 5 s, last known docs kept when a service is down) and builds the Swagger UI (`/swagger`) and Scalar (`/scalar`) lists; `GatewayOpenApiRewrite` sets `servers` so "Try it" calls carry the prefix. A new service needs only a `Gateway:Services` entry in the four gateway settings files.
- Other behaviour: `UseForwardedHeaders`, HTTPS redirection outside Development, request body limit 10 MB, `GET /` start page, no health endpoint of its own.

## 5. Build, run, test

```powershell
cd Source/Backend
dotnet build CatholicConnect.slnx --no-incremental     # must show 0 errors, 0 warnings (warnings are errors)
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http
# then: http://localhost:5080/ (start page), /swagger, /scalar, http://localhost:5080/parish-acutis/swagger/docs.json
dotnet test CatholicConnect.slnx
```

Code graph (Graphify, optional navigation aid for people and Claude): `scripts/setup-graphify.ps1` installs the pinned tool and builds `graphify-out/graph.json` from `Source/` (about 150 s, local, no model call); `.graphifyignore` decides what is indexed (no backend tests, documents, configuration files, one-time scripts; shared frontend code once). The graph is never committed and never replaces the source or these notes: `Doc/Tooling/Graphify.md`.

Launch profiles open a browser tab on the start page `/` (every profile has `"launchUrl": ""`, the key present with an empty value). A restore error that says the assets file has no target for `net10.0` means stale `obj` folders: `dotnet restore CatholicConnect.slnx --force`. A publish copies the four environment appsettings files but never `appsettings.json` or `web.config`; `FolderProfile.pubxml` (`PublishUrl` `C:\wwwroot\CatholicConnect.{S}.API`) is the publish profile. Visual Studio (or another IDE) watching the folder can hold directories open while files are being renamed; create files under their final names instead of renaming folders.

## 6. Identifier and data rules

Not decided yet, because there is no schema (database note, section 5): decide the key type (int, bigint or GUID) before the first table and record it there. `UserContextData.UserId` is an `int`.

## 7. Gotchas and open items

1. **Token issuing for the other portals.** The Diocese service issues the tokens of diocese users, the ParishAcutis service those of Acutis users and the Parish service those of parish users and the Event service those of Event portal staff (sections 0 and 2.5; the Parish and Event sign-ins reuse `dbo.UserDetails` with the flags `HasParishPortalAccess` and `HasEventPortalAccess`). Decide which service issues the tokens of donor users (phase 8 of `.claude/phases/Event/PHASES.md`; participants of an event and donors are separate identities, decision EV3; the participants' own token and scheme exist since Event phase 5, section 2.5), and whether a fallback `[Authorize]` policy replaces the class-level attribute. For Donor this is settled: the Donor service issues the tokens of donor-app users (Donor phase 0, 2026-11-14, a standalone system on `optionccom_ed`, not linked to Event).
2. **Secrets.** No password or real key is committed. The Development JWT key is a generated development default that protects nothing; Pilot, Staging and Live keys, SMTP values and SQL logins come from outside source control.
3. **`Doc_BasePath`.** Each service has its own Development folder `D:\CatholicConnectData\{S}\`, except Diocese and Parish, which share `D:\CatholicConnectData\DPCommon\` (decision P28, 2026-11-12: the religious people of DPCommon are written by one portal and read by the other); the other environments are empty, so the file service throws on first use until the real folder is provided. Create the Development folders or change the path before the first upload feature.
4. **Frontend and gateway do not line up yet.** There is no frontend; when it is built, agree the contract (OpenAPI) and the base URL (`/{prefix}/api/v1/...` through the gateway).
5. **Audit tables on SQL Server are untested.** The Serilog SQL Server sinks compile and the host falls back to file logging when the database is unreachable (verified), but table creation against a real SQL Server has not been run (database note, section 2.1).
6. **`_debug_logs` stays empty** because the minimum log level is Information.
7. **Tests.** Shared code and the gateway are tested; each service API test project holds only the Swagger documentation check and the Application test projects none, because the services have no code. Business rules must be implemented and tested on the server.
8. **Services are not yet connected to each other.** Decide early how services obtain data from one another (shared database, gateway HTTP, or messaging); the scaffold skill forbids project references between services.
9. **Mail is off by default** (`SendMailFlag` `"0"`) in every environment.
10. The `.csproj.user` files and `.vs` are git-ignored.
11. **SQL schema of the group libraries: settled 2026-11-12.** The owner chose `dbo` for the objects of `DPCommon` (scripts 071 and 072: `dbo.Designation`, `dbo.FormationStage`, `dbo.EducationLevel`, `dbo.EducationProgram`, `dbo.ReligiousPerson*`, `dbo.usp_ReligiousPerson_Manage`), a recorded reading of rule 0.25 for a group library (database note, section 5); `EDCommon` will follow the same choice unless the owner says otherwise.
12. **Calls to an external legacy API (Diocese, 2026-11-19).** The Diocese service forwards the school pages to the legacy OptionC Diocese API with YARP `IHttpForwarder` behind its own guard (allow-list, menu right, linked diocese: the user's own `dbo.Diocese` row with `LegacyDioceseId` and `LegacyUserId`, live and not closed, owner decision O15; security is per diocese, every account of a linked diocese passes with its menu rights) and signs a legacy token per call with the legacy key (`LegacyDioceseApi:SigningKey`, never committed). The legacy API takes the diocese from the `dioceseId` / `siteLoginId` parameters, not from its token, so the forwarder overwrites them with the linked values; only listed headers pass each way, and a legacy 401, 403 or 5xx becomes 503 (`../Diocese/endpoints.md`). Open: the legacy key is shared by 10 legacy OptionC services and committed in the legacy repository; the legacy team should rotate it and make it per environment, ideally a dedicated key with issuer and audience checks (owner); each legacy endpoint's object ids must be filtered by the forced `dioceseId` in its legacy code and procedure, else it stays out of the allow-list (91 endpoints in 13 legacy controllers since 2026-11-19, 24 of them re-added after the legacy diocese-scope fixes of decision O13, which are done on the legacy development copy only and still to be merged and deployed by the legacy team); every portal user of a diocese acts as one linked legacy user (the legacy creator and sender checks are per diocese, not per person; owner); legacy File Library files under the legacy static `wwwroot`; no rate limit on the forwarded `SecureMessage/SendMessage`; the key for Pilot, Staging and Live and the link of each real diocese (entered by the Acutis super admin on the Acutis Diocese form); a run against the real legacy API and through the gateway; found in step D11-C (owner): the legacy API had no authentication at all (`[Authorize]` commented out, its policy evaluator always succeeds in every environment), so anyone who can reach the legacy host reads any diocese (fixed in the uncommitted legacy working tree, not yet deployed), and it does not enforce a school's "shares data with diocese" flag for the directory contacts and the enrolment chart; "Login to School" (`AllowDioceseLogin`) is not built (`../Diocese/backend.md` section 8).
13. **Parish phase 14 (2026-11-19).** The Parish 360 View has no schools card: the parish's schools come from the legacy OptionC Diocese API, which only the Diocese API forwarder reaches, and a Parish caller holds no Diocese token (owner decision, item 8; `../Parish/backend.md` section 8). The standards review recorded two existing patterns that differ from the rules and were mirrored, not changed (owner decision): service `#region Helpers` and repository helper methods (rules 0.7, 0.17.2) and parameter names redeclared per controller class in `Params.cs` (`../Parish/backend.md` section 8).
14. **`/// <inheritdoc/>` in Donor test fakes** (found 2026-11-19 by the Parish phase 14 standards review): `tests/Services/Donor/CatholicConnect.Donor.API.Tests/Controllers/{DonationFakes,PledgeFakes}.cs` and `CatholicConnect.Donor.Application.Tests/Services/{DonationFakes,PledgeFakes}.cs` use it (39 members), against rule 0.8 (every member writes its own full comment); to fix in Donor work (`../Donor/backend.md` section 8).

Event service security review (2026-11-17): anonymous and credential endpoints of Event now have a rate limit (own copy of the Parish class, settings `RateLimit:CredentialPermitLimit` / `RateLimit:PublicPermitLimit`); the other services still have none on sign-in (open item).

Event service: `JWTSetting:AccessTokenMinutes` is 480 in its environment files (the shared `JWTSetting` default stays 1440 for the other services); the Event Development SQL login is in user-secrets, not in the repository (see Event/backend.md, security review L1).

Staff-app review 2026-11-18, server rules: Organization Profile web address must be an http or https address (OrganizationWebAddressInvalid, "Web Address Must Be A Valid Http Or Https Address.", optional, at most 255); its phone follows the contact rule (OrganizationProfileLimits.PhoneMaxLength = ContactLimits.PhoneMaxLength 20, ContactLimits.PhonePattern, 10 to 15 digits, "Phone Number Must Have 10 To 15 Digits."). Support data name messages name the node (EventMessages.SupportDataNameRequired / TooLong / Invalid are CompositeFormat templates filled from Application/Constants/SupportDataNodeName.cs: "Location Is Required.", "Event Type Must Be At Most 50 Characters.", ...). Check-in by code answers 404 "No Attendee Found For This Code." (EventMessages.AttendeeCodeNotFound; the row actions keep "No Record Found."). The survey message "No Evaluation Form Is Published For This Organization." uses the dominant spelling of the app (Organization). Checked and unchanged: a ticket quantity above the event participants is already 422 "The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event." (-10, sum of the live tickets; 0 = unlimited is allowed); a past start on create is already 422 -5 "The Start Must Not Be In The Past And The End Must Not Be Before The Start." (P2 rule, edit of an unchanged start is allowed); the time zone is validated against sys.time_zone_info and every UTC and local conversion is done by AT TIME ZONE in SQL (the first list entry as default and the shifted ticket times come from the browser side); the status Completed (SystemKey 1) cannot be deleted but can be renamed; the lifecycle tabs come from the dates, not from the status (P2-5, no auto update).

- **Dev start order (2026-11-18):** a service behind the Development gateway runs on its `https` profile (the gateway upstreams are `https://localhost:508x`); the Donor API lists `https` first in `launchSettings.json` so a plain `dotnet run` works.
- **Donor Event Access (2026-11-18, `033_Donor_OrganizationEventAccess.sql` in `optionccom_ed`; first written as `023` on the Event team's branch, renumbered at the 2026-11-19 merge because `023` is the wishlist script):** the Donor Super Admin creates an organisation with `isEventAccess` on, which sets `dbo.Organizations.IsEMSAccess = 1` and gives the first Admin `IsEMSAccess = 1`, `EMSRoleId = 2`; that Admin signs in to the Event app (`Event.usp_Authentication_GetUser`, script 104, same licence dates as DMS). Edit switched ON does the same for the organisation's existing Admins; OFF clears only the organisation flag. Details: `../Donor/backend.md`.

Event Users (phase 12, 2026-11-18, owner request): `UserController` (6 actions, feature 41 Users) lets an Event Manager add, edit, set the password of and delete the staff of the organisation; the organisation is the token slot `ParishId` and the caller `UserContextData.UserId`; the password is encrypted in SQL Server (`dbo.usp_Password_Encrypt`) and never returned or logged; an e-mail that already has an account is 409 and never taken over. Details: `Event/backend.md`, `Event/endpoints.md`, `Event/database.md`.
