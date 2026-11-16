---
name: backend-architecture-map
description: End-to-end reference for how the Catholic Connect .NET 10 backend is built today, written from the real code in Source/Backend/CatholicConnect.slnx. Use this skill whenever someone needs to understand the system rather than add one feature - which projects exist (the YARP CatholicConnect.Gateway, six microservices ParishAcutis/EventAcutis/Diocese/Parish/Event/Donor each split into API + Application + Infrastructure, the shared CatholicConnect.Core / Persistence / Unified, the test projects), what is real versus an empty skeleton (today no service has an endpoint, no [Authorize], no token issuing), the Controller -> Service -> Repository -> Dapper (SQL Server, stored procedures) request flow, the ResultArgs envelope and how a status code becomes an HTTP status, FluentValidation, JWT bearer setup (one shared key per environment), CORS, Serilog console/file/SQL Server audit logging, the Environment key and the appsettings overlays, the gateway route and Swagger/Scalar discovery, ports, how to build and run, and known gotchas and open items. For writing a new service use the microservice-scaffold skill; for tables, procedures and queries use the database-architecture-map skill.
---

# Catholic Connect Backend Architecture (how it actually works)

A *reference of the running code* in `Source/Backend/`. It does not repeat the scaffold recipe (templates, checklists, step order): that is `.claude/skills/microservice-scaffold/SKILL.md`; nor the coding rules for a feature (one-line signatures, layer duties, validators, audit columns, XML comments): that is `.claude/skills/backend-api-standards/SKILL.md`. Database specifics are in `.claude/architecture/Platform/database/SKILL.md`. The frontend note is `.claude/architecture/Platform/frontend/SKILL.md`.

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

- **Diocese, ParishAcutis, Parish and Event are being built; EventAcutis and Donor are empty skeletons.** The Diocese service has its first features (sign-in, rights, Diocese details, Vicariates, Parishes, Mission Parishes: section 3.1 and `../../Diocese/backend/SKILL.md`); the Parish service has its sign-in, session, role switch, password change and server-side rights check (`../../Parish/backend/SKILL.md`, the Parish Portal migration phase 0); the Event service has its sign-in, support data, events, event settings, organisation profile, speakers, sponsors, photo gallery, ticketing, registration setup and, since phase 5, the public portal side (public event reads, participant accounts, bookings, notifications) and the staff orders list (`../../Event/backend/SKILL.md`, Event phases 0 to 5). Each skeleton service has one controller, validator, service, repository, DTO and Result named after the service, with no members and no endpoints, and three empty constant classes in Infrastructure (`QueryText`, `StoredProcedure`, `Params`). What works today is the plumbing: hosting, routing through the gateway, Swagger/Scalar, JWT validation setup, CORS, logging, mail and file helpers.
- **The Diocese service issues the tokens of diocese users** (`Authentication/SignIn`, `JwtTokenGenerator` in its API project, decision D1 of `Doc/Migration/DiocesePortal/README.md`) and **the ParishAcutis service issues the tokens of Acutis users** (same approach, decision D-A5 of `Doc/Migration/ParishAcutis/README.md`; claims without a diocese) and **the Parish service issues the tokens of parish users** (decision P1 of `Doc/Migration/ParishPortal/README.md`; claims with the diocese and the parish, `SessionField.ParishId`) and **the Event service issues the tokens of Event portal staff** (decision EV2 of `Doc/Migration/Event/README.md`; the same claims as Parish, flag `HasEventPortalAccess`, rights in `Event.ModuleRight`). Every service *validates* tokens with the shared key and rebuilds `UserContextData` from their claims (section 2.5). Which service issues the tokens of the donor users is open until phase 8 (section 7).
- **No Entity Framework.** `CatholicConnect.Persistence` holds only `IDapperHandler` / `DapperHandler`. Tables and stored procedures are scripts in `Source/Database/2.Script`, created in `dbo` (common to all services) or in the schema named after the owning service; a feature's procedure takes `@ActionId`, whose value is a `DefaultNumber` member (database note, section 3.1).
- Services do **not** reference each other's projects and none calls another over HTTP yet. They share one database.
- The gateway has no auth and no database; it only routes and aggregates API docs.

## 1. Solution map

`Source/Backend/CatholicConnect.slnx`; target framework `net10.0` everywhere (needs Visual Studio 2026 or the .NET 10 SDK). Style is enforced by the build: `.editorconfig` (many `error` rules: block-scoped namespaces, no `var` for built-ins, `ArgumentNullException.ThrowIfNull` on public parameters, XML docs, naming) and `Directory.Build.props` (`EnforceCodeStyleInBuild`, `GenerateDocumentationFile`, `TreatWarningsAsErrors` **true**, no generated `web.config`). Every `.editorconfig` severity is `error`, `silent` or `none`, so the solution, tests included, builds with 0 warnings and any new one fails the build (backend-api-standards rule 0.16). `CA1716` is `none` because one service is called `Event` (a Visual Basic keyword); `csharp_style_prefer_top_level_statements` is `true:error` because every `Program.cs` uses top-level statements.

### 1.1 Shared projects (`src/Shared/`)

| Project | Purpose | Key contents |
|---|---|---|
| `CatholicConnect.Unified` | Constants and helpers, no web hosting logic. References `Newtonsoft.Json` | `Constant.cs` (route template `api/v1/[controller]/[action]`, `DBConnectionName`, `ConfigSection`, `CorsPolicy`, `SwaggerDocs`, `SwaggerModuleDoc`, `LogName`, `LogProperty`, `JWTDocs`, `SessionField`), `ResultArgs.cs`, `MessageCatalog.cs` (`APIHttpType`, `ErrorCodes`, `ErrorMessages`, `AuditLogMessages`, `ExceptionMessages`, `HttpClientLogMessages`, `SmtpLogMessages`), `ApiActionName.cs` (one empty nested class per service), `AppEnvironment`, `CorsExtension`, `AppLogger`, `CommonMethods`, `ConversionHelper`, `HashEncryption`, `Enums/{DbDataType,DefaultNumber,DefaultValues}`, `MailService/*`, `Services/*` (file handler, remote bearer token cache), `PasswordResetSetting`, `LoginTransferSetting`, `LoginTransferPortal`, `EventPortal/EventPortalSetting` (`EventPortal:PublicBaseUrl`, the public address of the event portal the Event share links and invitation mails point to (Development `http://localhost:5187/`), and `EventPortal:RequireVerifiedEmail`, false while mail is off; bound by the Event API only), `MailContents.PasswordResetLink` (the Acutis reset mail), `Excel/*` (the one door to the company package BSoft.XlsxForge, decision D11: build a workbook to bytes, read the first sheet; registered by `AddExcelWorkbookSetup`; features never call the library; first used by the ParishAcutis reading import), `ConversionHelper.ToDateOnlyNull`, `FileDownloadResult.FileName` (a file answer of `BaseController.ApiFileResultArgs` now carries its download name), `Models/{UserContextData,BearerTokenRequest,PagedQueryDTO,PagedResult}`, `Constant.Paging`, `ValidationMessages` (shared list validation texts) |
| `CatholicConnect.Persistence` | Database access shared by all services. References Unified, Dapper 2.1.89, Microsoft.Data.SqlClient 7.1.1 | `Handlers/{IDapperHandler,DapperHandler}` only |
| `CatholicConnect.Core` | ASP.NET wiring for every host. References Unified; FluentValidation 12, JwtBearer 10, Swashbuckle 10 (+ Annotations), Scalar.AspNetCore, Microsoft.Data.SqlClient, Serilog.AspNetCore + Serilog.Sinks.MSSqlServer | `BaseController`, `ResultArgsHandler`, `CommonServiceExtension`, `CommonAppExtension`, `FluentValidationExtension` + `FluentValidationFilter`, `ApiStartPage`, `JWTSetting`, `PagedQueryDTOValidator`, `SwaggerDocsInspector`, `Extension/SerilogExtension`, `Middlewares/{GlobalExceptionHandlerMiddleware,LoggingContextMiddleware}` |

**Group libraries (`src/Shared/Common/{G}Common/`).** Code that exactly two services share lives in a group library, not in either service. It is **not a service**: no API project, no controller, no port, no gateway route. It is compiled into the hosts of its member services and registered through DI like their own repositories and services. Each library has `CatholicConnect.{G}Common.Application` (`{G}CommonExtension.Add{G}CommonSetup(this IServiceCollection)`, `Constants/{G}CommonMessageCatalog.cs`) and `CatholicConnect.{G}Common.Infrastructure` (`QueryText.cs`, `StoredProcedure.cs`, `Params.cs` with `Params.Common`); root namespaces `CatholicConnect.{G}Common.{Application|Infrastructure}`. Both are skeletons: no repository, service or SQL object yet.

| Library | Shared by | Registered by | Tests |
|---|---|---|---|
| `DPCommon` | Diocese, Parish | `services.AddDPCommonSetup()` in each host's `ServiceExtension` | `tests/Shared/Common/DPCommon/CatholicConnect.DPCommon.Application.Tests` (2 tests) |
| `EDCommon` | Event, Donor | `services.AddEDCommonSetup()` in each host's `ServiceExtension` | `tests/Shared/Common/EDCommon/CatholicConnect.EDCommon.Application.Tests` (2 tests) |

The `Application` project of each member service references the library's `Application` project (see 1.6). Put code in a library only when it is identical for both services; a change to it changes both services. How to add one: `microservice-scaffold` skill, section 2.

### 1.2 Services (`src/Services/{S}/`)

Each service also has its own notes, `.claude/architecture/{S}/{backend,database,frontend}/SKILL.md`: identity, endpoints, settings, tests, SQL objects and frontend pages of that service only. This note keeps what is common to all of them.

Each service has three projects: `CatholicConnect.{S}.API` (host), `.Application` (business layer), `.Infrastructure` (data layer). **The project name, folder, assembly and namespace are the same and contain no `Service`** (`<RootNamespace>CatholicConnect.{S}.{API|Application|Infrastructure}</RootNamespace>`; the projects were renamed from `CatholicConnect.{S}Service.*` on 2026-11-09), so `CatholicConnect.Parish.Application.Services.Parish` holds `ParishService`.

| Service `{S}` | Port | Gateway prefix | Swagger doc / log name | Registrations in `AddDIServicesSetup` |
|---|---|---|---|---|
| `ParishAcutis` | 5081 | `/parish-acutis` | `ParishAcutis` | Dapper handler, repository, service, validators, mail, file handler |
| `EventAcutis` | 5082 | `/event-acutis` | `EventAcutis` | Dapper handler, repository, service, validators, mail, file handler |
| `Diocese` | 5083 | `/diocese` | `Diocese` | same |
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
| `tests/Services/{S}/CatholicConnect.{S}.API.Tests` and `.Application.Tests`, `tests/Shared/CatholicConnect.{Unified,Core}.Tests`, `tests/Gateway/CatholicConnect.Gateway.Tests` | xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.11.0, runner 4.0.1, `FrameworkReference Microsoft.AspNetCore.App`, one `ProjectReference` to the project under test. **The four services other than Diocese and ParishAcutis have an empty Application test project and one API test, the Swagger documentation check; the Diocese test projects hold 261 tests (126 API, 135 Application) and the ParishAcutis ones 906 (634 API, 272 Application).** `CatholicConnect.Unified.Tests` (600 tests), `CatholicConnect.Core.Tests` (230) and `CatholicConnect.Gateway.Tests` (85) cover the shared code and the gateway; the two group-library test projects (`tests/Shared/Common/{DP,ED}Common`) hold 2 tests each (the registration entry point): 2,090 tests in all (2026-11-10). `CatholicConnect.Persistence` has none (`DapperHandler` needs a database). Tests are written with the code they test, in folders that mirror the source (`backend-api-standards` rule 0.23) |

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
| 403, 408, 412, 415, 500 | `StatusCode(n, body)` with the body |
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
- Claim names are the constants of `SessionField` (`UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `RoleId`, `DioceseId`, `ParishId`; the parish claim is written only by the Parish service, 2026-11-11); `UserContextData` (`CatholicConnect.Unified/Models`: `UserId`, `DioceseId`, `ParishId`, `RoleId`, `UserDetails`) is the one user context, registered **scoped** by `AddCommonServicesSetup` and built per request by `UserContextData.FromClaims` from the validated token's claims (an anonymous request gives an empty context, `UserId` 0; a claim that is absent gives 0). `JWTSetting:AccessTokenMinutes` (default 1440) is the lifetime of a token the Diocese, ParishAcutis or Parish service issues.
- **The Participant scheme (Event service only, Event phase 5, decision P5-1).** `ParticipantAuthentication.AddParticipantAuthentication` registers a second JWT bearer scheme `Participant` for the participants of the public event portal: the same `JWTSetting` key and issuer, but the audience `{JWTSetting:Audience}.Participant` (`CatholicConnect.Clients.Participant`). **The audience rule:** every staff scheme validates the configured audience, so a participant token is refused (401) by every staff endpoint of every service, and a staff token by the participant controllers; a service that issues a second kind of token must give it its own audience, and the Event API refuses to start when `JWTSetting:Audience` is empty (otherwise the staff scheme would not check it). The participant token carries `UserId` (the participant id), `UserName`, `Email`, `FirstName`, `LastName` and no `RoleId`, `ParishId` or `DioceseId`; `UserContextData` reads it as usual (RoleId 0, ParishId 0). The participant controllers use `[Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)]` (`.../Event/backend/SKILL.md`, section 3).
- The Diocese and Parish controllers carry `[Authorize]` (only `SignIn` is anonymous) and their menu rights (`Diocese.ModuleRight`, `Parish.ModuleRight`) are checked on the server before every guarded action (each service's `FeatureAccessFilter`; the Parish one reads the right of the role in the token's parish, parish row else default row). `BaseController` has no `[Authorize]` and there is no fallback policy, so a controller of another service must add it with its first endpoint.

### 2.6 CORS

`AddCorsSetup` (gateway and every service) registers the policy `AllowSpecificOrigins`. With no `Cors:AllowOrigin` setting (the committed state) **any origin is allowed, without credentials**; a comma-separated `Cors:AllowOrigin` restricts to those origins and then allows credentials. Any method, any header.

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
| Gateway | `Gateway:SwaggerRoutePrefix`, `Gateway:Services:{kebab}:{Enabled,Label,PathPrefix,UpstreamOrigin,DangerousAcceptAnyServerCertificate}`; no connection strings, no JWT |

Development connection strings use Windows authentication on `localhost`; Pilot, Staging and Live hold `<set-locally>` for user and password (database note, section 1). No password is committed. Pilot, Staging and Live carry localhost gateway upstreams as Development does.

### 2.9 Mail and files

- Mail: `CatholicConnect.Unified.MailService` (`ISmtpMailService.SendMailAsync` with one retry, `FormatMailContent`; `MailContents` has the branded shell and the bodies `NewUserCredentials`, `PasswordResetCode`). `SendMailFlag` `"0"` is committed (sending is **off**), `MUserName`, `MPassword` and `ContactUsMailId` are `<set-locally>`; to send, set `SMTPMailConfig__SendMailFlag=1` and the other values through the environment or user secrets.
- Files: `FileHandlerService` is rooted at `Doc_BasePath`, resolves every relative path against it, rejects anything that would leave it and reduces client file names to their name part. Development uses `D:\CatholicConnectData\{S}\`, one folder per service; the other environments are empty until provided. Files leave a service only through its authenticated download action (`backend-api-standards` rule 0.18).
- Remote sign-in: `HttpBearerTokenCache` (registered by `AddHttpBearerTokenCacheSetup()`, not used by any service yet) caches a remote bearer token until shortly before expiry; credentials and tokens are never logged.

## 3. Endpoints

Only the Diocese service (26 endpoints), the ParishAcutis service (55 endpoints: the Authentication feature of migration phase 0, the User and Lookup features of phase 1, the SupportData feature of phase 2, the Diocese feature of phase 3, the Parish feature of phase 4, the UserRight feature of phase 5, the LiturgyReading feature of phases 6 and 7, the import included) and the Parish service (38 endpoints: the Authentication feature of the Parish Portal migration phase 0, the UserRight, SupportData, ParishSetting and Profile features of phase 1, the ChurchProfile, ParishProfile and MissionParish features of phase 2) and the Event service (170 endpoints: Authentication of Event phase 0, SupportData of phase 1, Event, EventFile, EventSetting and OrganizationProfile of phase 2, Speaker, Sponsor and PhotoGallery of phase 3, Ticket, Discount, Registration and Invitation of phase 4, PublicEvent, ParticipantAccount, ParticipantBooking, ParticipantNotification and Order of phase 5, Attendee, CheckIn and Badge of phase 6, Budget, Checklist, Contact and LiveStream of phase 7 with ParticipantBooking/GetMyLiveStreams, Survey, Evaluation and ParticipantSurvey of phase 9) have endpoints (each note section 4). In the two other services every `{S}Controller` is an empty `BaseController` subclass with `[ApiExplorerSettings]` and `[SwaggerTag]`, their `ApiActionName.{S}` classes are empty, and their `QueryText`, `StoredProcedure` and `Params` are empty.

### 3.1 Service index (keep in step with the service notes)

One row per service. The full endpoint table of a service (route, verb, request, response, procedure, tests) is section 4 of its own `backend/SKILL.md`; **this index only counts them**, so a change of an endpoint is made in both places (rule 1 of `.claude/architecture/README.md`).

| Service | Own notes | Endpoints | Tests |
|---|---|---|---|
| `ParishAcutis` | `../../ParishAcutis/backend/SKILL.md` | 55 (Authentication 8: SignIn, GetSession, ChangePassword, GetProfile, GetMyPhoto, ForgotPassword, ValidateResetToken, ResetPassword; User 7: GetUsers, GetUser, GetRoles, GetPhoto, SaveUser, UpdateUser, DeleteUser; Lookup 2: GetCountries, GetStates; SupportData 6: GetSupportData, GetSupportDataById, GetCountryOptions, SaveSupportData, UpdateSupportData, DeleteSupportData; Diocese 9: GetDioceses, GetDiocese, GetDioceseOptions, GetDioceseUsers, GetLogo, SaveDiocese, UpdateDiocese, DeleteDiocese, CreateLoginTransfer; Parish 9: GetParishes, GetParish, GetParishOptions, GetParishUsers, GetLogo, SaveParish, UpdateParish, DeleteParish, CreateLoginTransfer; UserRight 5: GetRightRoles, GetRightDioceses, GetRightParishes, GetRights, SaveRights; LiturgyReading 9: GetReadings, GetCalendar, GetReading, SaveReading, UpdateReading, DeleteReading, GetTemplate, ImportValidate, ImportCommit) | Swagger-docs test, controller, validator, security (826 API) and service (439) tests; end-to-end scripts `.claude/phases/ParishAcutis/phase-0-foundation/e2e-phase0.ps1`, `phase-1-users/e2e-phase1.ps1`, `phase-2-data-acquisition/e2e-phase2.ps1`, `phase-3-diocese/e2e-phase3.ps1`, `phase-4-parish/e2e-phase4.ps1` and `phase-5-user-rights/e2e-phase5.ps1` |
| `EventAcutis` | `../../EventAcutis/backend/SKILL.md` | 0 | Swagger-docs test |
| `Diocese` | `../../Diocese/backend/SKILL.md` | 26 (Authentication 5 (with the anonymous ConsumeLoginTransfer of the Acutis Sign In), Diocese 3, Vicariate 6, Parish 6, MissionParish 6) | Swagger-docs test, controller, validator, security (125) and service (132) tests |
| `Parish` | `../../Parish/backend/SKILL.md` | 38 (Authentication 5: SignIn, SwitchRole, GetSession, ChangePassword, ConsumeLoginTransfer (anonymous, single-use transfer of the Acutis Sign In); UserRight 3: GetRightRoles, GetRights, SaveRights; SupportData 6: GetSupportData, GetSupportDataById, GetStudyLevelOptions, SaveSupportData, UpdateSupportData, DeleteSupportData; ParishSetting 5: GetSetting, GetBanner, SaveBanner, SaveSetting, DeleteBanner; Profile 6: GetProfile, GetProfileOptions, GetPhoto, UploadPhoto, UpdateContact, RemovePhoto; ChurchProfile 2: GetDiocese, GetVicariate; ParishProfile 5: GetParishProfile, GetParishOptions, GetParishLogo, GetPastors, UpdateParishProfile; MissionParish 6: GetMissionParishes, GetMissionParish, GetMissionParishOptions, SaveMissionParish, UpdateMissionParish, DeleteMissionParish) | Swagger-docs test, controller, validator, security (403 API) and service (221) tests; end-to-end scripts `.claude/phases/Parish/phase-0-foundation/e2e-phase0.ps1`, `phase-1-administration/e2e-phase1.ps1` and `phase-2-church-profile/e2e-phase2.ps1` |
| `Event` | `../../Event/backend/SKILL.md` | 170 (Authentication 4: SignIn, SwitchRole, GetSession, ChangePassword; SupportData 7: GetSupportData, GetSupportDataById, SaveSupportData, UpdateSupportData, DeleteSupportData, GetCountries, GetStates (the rights of SupportData are per node: `NodeFeatureAccess` and `SupportDataNodeFeature`); phase 2: Event 9, EventFile 5, EventSetting 2, OrganizationProfile 3; phase 3: Speaker 9, Sponsor 8, PhotoGallery 4 (rights on the features Speakers 8, Sponsors 9, Photo Gallery 10; writes refused for a Completed event and a switched-off module); phase 4: Ticket 6, Discount 7 (with the staff price preview GetPricePreview), Registration 5, Invitation 3 (rights on Tickets 6, Discounts 7, Registration Form 5, Events 3; Completed lock and the Registration Form / Discounts switches; the typed setting `EventPortal:PublicBaseUrl` builds the share links; invitation mail through the shared mail service, off); phase 5: PublicEvent 8 (anonymous: GetEvents, GetEvent, GetTickets, GetPricePreview, GetRegistrationForm, GetEventFile, GetCountries, GetStates), ParticipantAccount 6 (SignUp and SignIn anonymous; GetProfile, ChangePassword, SendVerificationCode, VerifyEmail), ParticipantBooking 5 (SaveBooking, GetMyBookings, GetMyBookingById, UpdateAttendees, StartPayment), ParticipantNotification 3 (GetNotifications, GetNotificationSummary, MarkNotificationRead) (the three on the `Participant` JWT scheme, audience `{Audience}.Participant`), Order 1 (GetOrders, staff, Registration Form right 5); the payment provider stays behind `IPaymentGateway` (EV6, `StartPayment` answers 409); phase 6: Attendee 7 (GetAttendees, GetAttendeeById, GetImportTemplate, SaveAttendee, ImportAttendees, UpdateAttendee, DeleteAttendee), CheckIn 4 (GetCheckIns, CheckIn, CheckInAttendee, UndoCheckIn), Badge 8 (GetBadgePeople, GetBadgeTemplates, GetBadgeTemplateById, GetBadgeTemplateImage, PreviewBadge, SaveBadgeTemplate, PrintBadges, DeleteBadgeTemplate) (rights on Attendees 28, Check-In 29, Badges 30; the attendee import reads .xlsx through the shared `IExcelWorkbookService`; the badge print answers a server-built `text/html` document); phase 7: Budget 13 (budgets with the four totals, expenses, PDF/PNG/JPEG expense attachments under `Events/Expenses`), Checklist 8, Contact 8 (contacts and the parish users tab), LiveStream 5 (link-only, no Zoom API), ParticipantBooking/GetMyLiveStreams 1 (rights on Budgets 12, Checklist 11, Contact Directory 15 and the new Live Streaming 39; Completed lock and the Budget / Checklist switches); phase 9: Survey 13 (GetSurveys, GetSurveyById, GetSurveyImage, GetSurveyResults, GetSurveyTextAnswers, GetSurveyRespondents, SaveSurvey, UploadSurveyImage, ShareSurvey, UpdateSurvey, SetSurveyStatus, DeleteSurvey, DeleteSurveyImage), Evaluation 4 (GetEvaluations, GetEventEvaluation, GetEvaluationForm, SaveEvaluation), ParticipantSurvey 4 (GetMySurveys, GetMySurvey, GetMySurveyImage, SaveMySurvey; the `Participant` scheme) (rights on the new Surveys 40 and Event Evaluations 27; the survey engine `dbo.usp_Survey_Manage` is shared with the Donor service; the share records invitations Not Sent, mail is off)) | Swagger-docs test, controller, validator, security (per-feature and per-node 403) and service tests (1,179 API, 961 Application on 2026-11-16; phase 5 has Application tests only, no API tests yet); end-to-end scripts `.claude/phases/Event/phase-0-foundation/e2e-phase0.ps1` (36), `phase-1-support-data/e2e-phase1.ps1` (86), `phase-2-event-core/e2e-phase2.ps1` (154), `phase-3-content/e2e-phase3.ps1` (80), `phase-4-ticketing-and-registration-setup/e2e-phase4.ps1` (69), each direct and through the gateway |
| `Donor` | `../../Donor/backend/SKILL.md` | 0 | Swagger-docs test |

When the first endpoint of a service is built, add its row to the endpoint table of that service note and update the count here, and register its pair under the matching comment group in `ServiceExtension.cs`. The order for a new feature `{F}`: constants (`StoredProcedure`, `Params`, `QueryText`) + DTO + Result, repository interface + implementation, service contract + implementation, validator + controller, DI registrations, tests, and the SQL script. Every file sits in a subfolder named after its feature in every layer.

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

Launch profiles open a browser tab on the start page `/` (every profile has `"launchUrl": ""`, the key present with an empty value). A restore error that says the assets file has no target for `net10.0` means stale `obj` folders: `dotnet restore CatholicConnect.slnx --force`. A publish copies the four environment appsettings files but never `appsettings.json` or `web.config`; `FolderProfile.pubxml` (`PublishUrl` `C:\wwwroot\CatholicConnect.{S}.API`) is the publish profile. Visual Studio (or another IDE) watching the folder can hold directories open while files are being renamed; create files under their final names instead of renaming folders.

## 6. Identifier and data rules

Not decided yet, because there is no schema (database note, section 5): decide the key type (int, bigint or GUID) before the first table and record it there. `UserContextData.UserId` is an `int`.

## 7. Gotchas and open items

1. **Token issuing for the other portals.** The Diocese service issues the tokens of diocese users, the ParishAcutis service those of Acutis users and the Parish service those of parish users and the Event service those of Event portal staff (sections 0 and 2.5; the Parish and Event sign-ins reuse `dbo.UserDetails` with the flags `HasParishPortalAccess` and `HasEventPortalAccess`). Decide which service issues the tokens of donor users (phase 8 of `.claude/phases/Event/PHASES.md`; participants of an event and donors are separate identities, decision EV3; the participants' own token and scheme exist since Event phase 5, section 2.5), and whether a fallback `[Authorize]` policy replaces the class-level attribute.
2. **Secrets.** No password or real key is committed. The Development JWT key is a generated development default that protects nothing; Pilot, Staging and Live keys, SMTP values and SQL logins come from outside source control.
3. **`Doc_BasePath`.** Each service has its own Development folder `D:\CatholicConnectData\{S}\`; the other environments are empty, so the file service throws on first use until the real folder is provided. Create the Development folders or change the path before the first upload feature.
4. **Frontend and gateway do not line up yet.** There is no frontend; when it is built, agree the contract (OpenAPI) and the base URL (`/{prefix}/api/v1/...` through the gateway).
5. **Audit tables on SQL Server are untested.** The Serilog SQL Server sinks compile and the host falls back to file logging when the database is unreachable (verified), but table creation against a real SQL Server has not been run (database note, section 2.1).
6. **`_debug_logs` stays empty** because the minimum log level is Information.
7. **Tests.** Shared code and the gateway are tested; each service API test project holds only the Swagger documentation check and the Application test projects none, because the services have no code. Business rules must be implemented and tested on the server.
8. **Services are not yet connected to each other.** Decide early how services obtain data from one another (shared database, gateway HTTP, or messaging); the scaffold skill forbids project references between services.
9. **Mail is off by default** (`SendMailFlag` `"0"`) in every environment.
10. The `.csproj.user` files and `.vs` are git-ignored.
11. **SQL schema of the group libraries.** Rule 0.25 allows `dbo` (common to all services) or the schema of the owning service; an object of `DPCommon` or `EDCommon` is common to only two services, so it fits neither. Decide (a new schema such as `DPCommon`, or `dbo`) and change rule 0.25 before the first table or procedure of a group library (database note, section 5).
