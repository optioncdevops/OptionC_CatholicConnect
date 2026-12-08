---
name: microservice-scaffold
description: Creates, renames or deletes a Catholic Connect backend service skeleton (API, Application, Infrastructure, two test projects, launch port, appsettings, solution entries, gateway route, notes folder, frontend app). Structure only, no business code. Use when asked to add, scaffold, rename or remove a service.
---

# Microservice Scaffold (Catholic Connect)

Builds the empty-but-compiling skeleton of one backend service so every service in `Source/Backend/CatholicConnect.slnx` starts with the same architecture. It writes **structure only**: no business logic, no entities, no invented endpoints.

Stack: .NET 10, ASP.NET Core controllers, Dapper over SQL Server (`CatholicConnect.Persistence` holds only `IDapperHandler` / `DapperHandler` and its second-database variant `IEdDapperHandler` / `EdDapperHandler`; no Entity Framework), FluentValidation, JWT bearer, Swashbuckle and Scalar (in every service, picked on its start page at `/`, and at the gateway), YARP gateway.

---

## 0. INPUT: service name and port (read this first)

The user gives **a service name and a port**, for example *"create Billing on 5088"*. Everything else is derived from those two values.

| Value | Meaning | Example |
|---|---|---|
| `{S}` | PascalCase service name, no spaces, without the word `Service`. Used in project, namespace, folder and Swagger-document names. | `Parish` |
| `{Display}` | Human label (spaces allowed) used in XML docs and the gateway label. | `Parish` |
| `{kebab}` | Lowercase, hyphenated. Gateway path prefix and gateway service key. | `parish` |
| `{Port}` | HTTP port of the API host. | `5088` |

Rules for missing input:
- Name given, **no port**: take the next free port (highest port in the table below + 1) and tell the user which one you picked.
- Port given, **no name**: ask for the name. Never guess a service name.
- Port already used in the table: stop and tell the user. Do not reuse a port.
- Derive `{Display}` and `{kebab}` from `{S}` unless the user supplied them (`DioceseOffice` -> `Diocese Office` / `diocese-office`).

### Default services and ports (this repository)

Keep this table current: add a row whenever a service is scaffolded and remove it when one is deleted.

| Service `{S}` | Port | Gateway prefix | Swagger document |
|---|---|---|---|
| Gateway (`CatholicConnect.Gateway`, YARP + Scalar) | **5080** | - | - |
| `ParishAcutis` | **5081** | `/parish-acutis` | `ParishAcutis` |
| `Diocese` | **5083** | `/diocese` | `Diocese` |
| `Parish` | **5084** | `/parish` | `Parish` |
| `Event` | **5085** | `/event` | `Event` |
| `Donor` | **5086** | `/donor` | `Donor` |
| `Congregation` | **5087** | `/congregation` | `Congregation` |
| `Report` (in `src/Report/` and `tests/Report/`, not `src/Services/`: owner decision; no frontend app; DevExpress Reporting) | **5088** | `/report` | `Report` |
| `AIAssistant` (no frontend app: owner decision 2026-12-07; its pages go into `parish-acutis`, `diocese` and `parish`; database `optionccom_parish`) | **5082** | `/ai-assistant` | `AIAssistant` |
| `Seminary` (the Seminary Portal; frontend app `seminary`, dev port 5189) | **5089** | `/seminary` | `Seminary` |
| `JobPortal` (frontend app `job-portal`, 5190) | **5090** | `/job-portal` | `JobPortal` |

The next free port is `5091`. Browsers refuse some ports (`ERR_UNSAFE_PORT`, for example 5060, 5061, 6000, 6665 to 6669, 10080); check a new port is not on that list. Every API host has an `http` and an `https` launch profile on the same port number and a profile lists **one** scheme only (a profile listing the same port for http and https fails with "address already in use"). The gateway reaches services over `http` in Pilot, Staging and Live; its Development upstreams are `https` for 5081 to 5090.

### The first feature is named after the service

Every service starts with one feature skeleton named after the service itself, in every layer: for `Parish` that is `ParishController`, `ParishDTOValidator`, `IParishService`/`ParishService`, `IParishRepository`/`ParishRepository`, `ParishDTO`, `ParishResult`.

Authentication logic (login, token issue, refresh, password flows) is **not built yet**: there is no Auth service in this solution, and which service will issue tokens is an open decision (backend note, section 7). Every service only **validates** JWTs through `AddAuthenticationSetup` in `CatholicConnect.Core`, and `[Authorize]` is added on controllers together with the first endpoint.

---

## 1. WHAT GETS CREATED (per service)

Solution root is `Source/Backend`. Replace `{S}`.

```
src/Services/{S}/
  CatholicConnect.{S}.API/                      host
    CatholicConnect.{S}.API.csproj
    Program.cs  ServiceExtension.cs  GlobalUsings.cs
    Constants/{S}SwaggerOperationDocs.cs     Swagger text of this service: the controller description and a summary/description pair per action
    Controllers/{S}/{S}Controller.cs
    Validators/{S}/{S}DTOValidator.cs        FluentValidation validator
    Properties/launchSettings.json           http, https and IIS Express profiles
    Properties/PublishProfiles/FolderProfile.pubxml    (tracked in git, see .gitignore)
    appsettings.json  appsettings.Development.json  appsettings.Pilot.json  appsettings.Staging.json  appsettings.Live.json
  CatholicConnect.{S}.Application/              business layer
    CatholicConnect.{S}.Application.csproj  GlobalUsings.cs
    Contracts/{S}/I{S}Service.cs
    Services/{S}/{S}Service.cs
    Constants/{S}MessageCatalog.cs           {S}ErrorCodes, {S}Messages, {S}LogMessages
  CatholicConnect.{S}.Infrastructure/           data layer (Dapper, SQL Server)
    CatholicConnect.{S}.Infrastructure.csproj  GlobalUsings.cs
    QueryText.cs                             static class QueryText: raw T-SQL text constants for IDapperHandler (only when a statement is not a procedure)
    StoredProcedure.cs                       static class StoredProcedure: schema-qualified procedure names ({S}.usp_{Feature}_Manage; dbo.usp_... only for a procedure common to all services)
    Params.cs                                static class Params: SQL parameter names, the only place they are written, in nested classes like the message catalog: `Params.Common` (ActionId and the paging parameters, shipped with the skeleton) and one `Params.{Controller}` class per controller (the skeleton has `Params.{S}`)
    Interfaces/{S}/I{S}Repository.cs
    Repositories/{S}/{S}Repository.cs
    Models/Input/{S}/{S}DTO.cs
    Models/Output/{S}/{S}Result.cs

tests/Services/{S}/
  CatholicConnect.{S}.API.Tests/                xUnit, references the API project; GlobalUsings.cs and Controllers/{S}/{S}ControllerSwaggerDocsTests.cs
  CatholicConnect.{S}.Application.Tests/        xUnit, references the Application project
    Controllers/{Feature}/, Validators/{Feature}/ (API.Tests) and Services/{Feature}/ (Application.Tests) are added with the first member of a feature, never ahead of it
```

Shared projects that already exist and are **never** copied per service (the group libraries `src/Shared/Common/{DP,ED}Common` are described in section 2): `src/Shared/CatholicConnect.Core` (controller base, ResultArgs handling, Swagger/JWT/FluentValidation setup, exception middleware), `CatholicConnect.Persistence` (`Handlers/IDapperHandler` and `Handlers/DapperHandler`, plus `IEdDapperHandler` / `EdDapperHandler` on `EdConnString`, which a new service does not register: no DbContext, no entities), `CatholicConnect.Unified` (constants, `ResultArgs`, `AppEnvironment`, CORS setup, `ApiActionName`, `CommonMethods`, `ConversionHelper`, `HashEncryption`, `Models/UserContextData`, `MailService`).

**Naming rules**
- Projects: `CatholicConnect.{S}.{API|Application|Infrastructure}` (and `...API.Tests`, `...Application.Tests`). **The project name, its folder, its assembly and its root namespace are the same string, and none of them contains the word `Service`**: every csproj sets `<RootNamespace>CatholicConnect.{S}.{API|Application|Infrastructure}</RootNamespace>` (tests: `CatholicConnect.{S}.API.Tests`, `CatholicConnect.{S}.Application.Tests`), so a file in `Services/Parish/` is in `CatholicConnect.Parish.Application.Services.Parish`. Namespaces must match the folder path under the root namespace (`IDE0130` is an error). (Until 2026-11-09 the projects were named `CatholicConnect.{S}Service.*` while the namespaces already dropped `Service`; a path or script that still says `{S}Service` is out of date.)
- Controller `{Feature}Controller` -> `I{Feature}Service` / `{Feature}Service` (Application `Contracts/`, `Services/`) -> `I{Feature}Repository` / `{Feature}Repository` (Infrastructure `Interfaces/`, `Repositories/`).
- **Every file sits in a subfolder named after its feature**, in every layer: `Controllers/{Feature}/`, `Validators/{Feature}/`, `Contracts/{Feature}/`, `Services/{Feature}/`, `Interfaces/{Feature}/`, `Repositories/{Feature}/`, `Models/Input/{Feature}/`, `Models/Output/{Feature}/`. The namespace carries the folder (`CatholicConnect.Parish.Application.Services.Parish`); never put a file directly in one of these folders. A new feature `{F}` adds its own `{F}` subfolder in each.
- Each service has one message catalog `Application/Constants/{S}MessageCatalog.cs` with three static classes: `{S}ErrorCodes` (service-specific `ResultArgs.StatusCode` values, in addition to the shared `ErrorCodes`), `{S}Messages` (user-facing `StatusMessage` text) and `{S}LogMessages` (log templates, used with `[LoggerMessage]`). The skeleton leaves them empty; add constants as features need them. A constant goes into `CatholicConnect.Unified/MessageCatalog.cs` **only** when the code that uses it is shared by all (or several) services, for example the helpers that live in `CatholicConnect.Unified` itself; anything one service uses stays in that service's `{S}MessageCatalog.cs` (for example `User/CatholicConnect.UserService.Application/Constants/UserMessageCatalog.cs`). Further features may add their own catalog file (`{Feature}MessageCatalog.cs`) in the same folder.
- Models are grouped by feature: input `Models/Input/{Feature}/{Feature}DTO.cs` (class `{Feature}DTO`), output `Models/Output/{Feature}/{Feature}Result.cs` (class `{Feature}Result`). Never put files directly in `Models/Input` or `Models/Output`. Namespace: `CatholicConnect.{S}.Infrastructure.Models.Input.{Feature}`.
- Validators: `{Dto}Validator : AbstractValidator<{Dto}>` in the API project `Validators/` folder (auto-registered by `AddValidatorsFromAssembly`).
- **Swagger text:** the skeleton controller carries `[SwaggerTag({S}SwaggerOperationDocs.{S}ControllerDescription)]` (one sentence, `public const string {S}ControllerDescription` in the same class), and `{S}ControllerSwaggerDocsTests` in the API test project calls `SwaggerDocsInspector.FindMissingDocs`, so a controller or action without its Swagger text fails `dotnet test`. The summary and description of each endpoint are `const string` pairs `{Action}Summary` / `{Action}Description` in the API project's `Constants/{S}SwaggerOperationDocs.cs` (not in a shared project), used as `[SwaggerOperation(Summary = {S}SwaggerOperationDocs.GetXxxSummary, Description = {S}SwaggerOperationDocs.GetXxxDescription)]`. Action names are the constants of the service's nested class in `CatholicConnect.Unified/ApiActionName.cs` (`[ActionName(ApiActionName.{S}.GetXxx)]`, `public const string GetXxx = nameof(GetXxx);`); add the nested class for a new service there.
- **Shared helpers in `CatholicConnect.Unified`** (use them instead of writing new ones): `CommonMethods` (JSON, URL-safe Base64, unique file name, secure OTP and random password, age, `ObjectStringTrimmer`), `ConversionHelper` (forgiving `ToInt32`/`ToDecimal`/`ToBoolean`/`ToDateTimeNull`..., invariant-culture date formatting with an optional `TimeZoneInfo`, `FormatAge`, `AppendCode`), `HashEncryption` (`HashPassword`/`VerifyPassword` PBKDF2-SHA256, not used for user passwords since 2026-11-10: those are encrypted in SQL Server, `Source/Database/README.md` rule 9; `Sha256Hex`, `CreateToken`, and AES-256-GCM `Encrypt`/`Decrypt` where **the caller passes the key** from configuration or a secret store; `GenerateKey()` makes one; there is no key in code), and `Models/UserContextData` (the user loaded by Auth before a token is issued). Never add a hard-coded key, IV or default password to these helpers.
- **Logging text:** write log messages with `AppLogger` (`CatholicConnect.Unified`), never with the `ILogger.LogX` extension methods (analyzer rule CA1848): `AppLogger.LogWarning(logger, exception, ParishLogMessages.NotFound, parishId)` for 0 to 6 placeholder values, with the template taken from the service's `{S}LogMessages` class (pass `null` when there is no exception). The number of arguments must equal the number of placeholders. In a class where source generation is simpler, a `[LoggerMessage]` partial method is equally fine.
- **Remote sign-in tokens:** `IHttpBearerTokenCache` (`HttpBearerTokenCache`, singleton, registered with `AddHttpBearerTokenCacheSetup()` only in the External API service) signs in to a remote HTTP API with a `BearerTokenRequest`, caches the token until shortly before it expires (one sign-in at a time per remote service and account) and returns the request's fallback token, or throws when `ThrowOnFailure` is set, if the sign-in fails. Credentials and tokens are never logged.
- **Enums and constants:** `Enums/DbDataType` (database parameter/column types with fixed numeric values; never renumber), `Enums/DefaultValues` (text constants such as `"0"`, `"-1"`) and `Enums/DefaultNumber` (the same defaults as integers, 0 to 18 and -1: `(int)DefaultNumber.Five`). Domain enums of a service (for example an event status) belong in that service or in a shared project the services reference, not in `CatholicConnect.Unified`.
- **Mail:** `CatholicConnect.Unified.MailService` is deliberately small: `ISmtpMailService`/`SmtpMailService` (`SendMailAsync` with one retry and `FormatMailContent`), `SmtpMailConfig` (the `SMTPMailConfig` section) and `MailContents` (the branded HTML shell and one method per mail body: `NewUserCredentials`, `PasswordResetCode`). Add a method to `MailContents` per mail. Every `ServiceExtension` registers it with `services.AddMailServiceSetup(configuration)` and every environment file carries the `SMTPMailConfig` section with `SendMailFlag` `"0"` (sending is off) and `MPassword` set to the placeholder `<set-locally>`; to really send, supply `SMTPMailConfig__SendMailFlag=1` and `SMTPMailConfig__MPassword` from the environment or user secrets. Never commit the password.
- **Uploaded files:** `CatholicConnect.Unified.Services` (`IFileHandlerService`/`FileHandlerService`, bound to `ApplicationFilePath:Doc_BasePath`) is registered with `services.AddFileHandlerSetup(configuration, FilePortalFolder.{S})` in every service, and every service carries the `ApplicationFilePath` section. `Doc_BasePath` is the **common document folder of every app** (owner decision 2026-12-02), the same value in every service of an environment, provided by the deployment; there is no default in code or configuration and it is never the gateway's `wwwroot`; the file service throws `InvalidOperationException` when it is empty. The service's files live in its own **portal folder** under it, `{Doc_BasePath}\{PortalFolder}`, set in code, never in configuration. A new service adds its constant to `CatholicConnect.Unified/Services/FilePortalFolder.cs` (a single folder name, normally `{S}`; never another service's folder, the only approved exceptions are listed in `backend-api-standards/references/known-deviations.md`, "Shared file folder") and passes it to `AddFileHandlerSetup`; its `appsettings.Development.json` holds the common Development value `"Doc_BasePath": "D:\\CatholicConnectData\\"` and Pilot, Staging and Live an empty value until the deployment provides the common folder. All paths are relative to the portal folder and anything that would leave it is rejected; keep it that way.
- **SQL Server access:** a repository calls `IDapperHandler` (`CatholicConnect.Persistence.Handlers`, registered in every `ServiceExtension`; inject it on the repository's primary constructor) and never writes SQL text, a procedure name or a parameter name inline. Three static classes in the Infrastructure project hold them: `QueryText.cs` (`CatholicConnect.{S}.Infrastructure.QueryText`, T-SQL text constants for statements that are not procedures), `StoredProcedure.cs` (schema-qualified procedure names, run with `CommandType.StoredProcedure`) and `Params.cs` (SQL parameter names with the leading `@`, including `ActionId`, used to build the `DynamicParameters`). The service's own SQL objects live in the SQL Server schema named `{S}`; a new service therefore also needs its schema created (a `Source/Database/2.Script` script, backend-api-standards rule 0.25), and `ActionId` values come from `DefaultNumber`. Named parameters only, never string concatenation. `IDapperHandler` offers `QueryAsync<T>`, `QueryFirstOrDefaultAsync<T>`, `QuerySingleAsync<T>`, `ExecuteScalarAsync<T>`, `ExecuteAsync` and `QueryMultipleAsync` (the callback reads the grids while the connection is open); each call opens and disposes its own `SqlConnection` on `ConnectionStrings:ConnString`. The procedures and tables are numbered scripts in `Source/Database/2.Script`.
- There are no entities and no EF mappings in this solution: `CatholicConnect.Persistence` holds only the Dapper handler. Tables and stored procedures are scripts in `Source/Database/2.Script`.
- `FolderProfile.pubxml` is committed: `Source/Backend/.gitignore` ignores `*.pubxml` (Visual Studio template) but re-includes `**/PublishProfiles/FolderProfile.pubxml`.

**Why the project and namespace root have no `Service`:** C# resolves a simple name by walking the enclosing namespaces *before* it looks at `using` directives. With a namespace `CatholicConnect.ParishService`, the name `ParishService` inside any `CatholicConnect.ParishService.*` code would be the namespace, never the class `ParishService`, so the class could only be used fully qualified. With `CatholicConnect.Parish`, `ParishService` and `IParishService` are used by their plain names (in `ServiceExtension`, tests, everywhere). The project is named like its namespace so the two cannot drift apart. Do not change the `RootNamespace`, and do not put `Service` back into a project name. The same rule means an entity or type named exactly like a service or feature (`Parish`, `Event`, ...) is hidden by the namespace of that name inside that service's code; refer to it with a longer qualified name or give the entity a more specific name (for example `ParishApplication`).

---

## 2. PROJECT REFERENCES (the dependency rule)

```
API            -> Application, CatholicConnect.Core
Application    -> Infrastructure, CatholicConnect.Unified
Infrastructure -> CatholicConnect.Persistence
Core           -> Unified          Persistence -> Unified
Gateway        -> CatholicConnect.Core
```

These are the **direct** references; project references are transitive, so the API also sees Infrastructure, Persistence and Unified through Application/Core (that is how `ServiceExtension` reaches `IDapperHandler` and the repositories). Consequences to keep in mind: Application cannot see `CatholicConnect.Core` (so `JWTSetting` and `BaseController` are not available there; put shared types an Application class needs, such as the JWT options for a token generator, in `CatholicConnect.Unified`).

Never reference another service's projects. Services talk to each other through the gateway or messaging, never project references.

### Group libraries (code shared by two or more services, injected, never run on their own)

Code that two or more services share lives in a **group library** under `src/Shared/Common/{G}Common/`, not in either service and not in `CatholicConnect.Unified`. Today: `DPCommon` (Diocese + Parish + Congregation) and `EDCommon` (Event + Donor; since 2026-11-26 also referenced by ParishAcutis, only for the CFR sync of the Donor / Event organisations, see `backend-api-standards` section 19). A group library is **not a service**: it has no API project, no controller, no port, no gateway route and no Swagger document; it is compiled into the hosts of its member services and registered through DI like their own repositories and services.

```
src/Shared/Common/{G}Common/
  CatholicConnect.{G}Common.Application/       {G}CommonExtension.cs (Add{G}CommonSetup), GlobalUsings.cs, Constants/{G}CommonMessageCatalog.cs
  CatholicConnect.{G}Common.Infrastructure/    QueryText.cs, StoredProcedure.cs, Params.cs (Params.Common)
tests/Shared/Common/{G}Common/CatholicConnect.{G}Common.Application.Tests/    {G}CommonExtensionTests.cs
```

- **References:** `{G}Common.Application -> {G}Common.Infrastructure, CatholicConnect.Unified`; `{G}Common.Infrastructure -> CatholicConnect.Persistence`; the `Application` project of **each member service** adds a `ProjectReference` to `{G}Common.Application` (`..\..\..\Shared\Common\{G}Common\CatholicConnect.{G}Common.Application\...csproj`). The API sees the library through that reference (references are transitive). A library never references a service.
- **Names:** projects `CatholicConnect.{G}Common.{Application|Infrastructure}`, root namespace the same (no `Service` word), the extension class `{G}CommonExtension` in the Application root namespace.
- **Injection:** each member host adds `services.Add{G}CommonSetup();` in `ServiceExtension.AddDIServicesSetup`, right after its own service registration, and adds `global using CatholicConnect.{G}Common.Application;` to its `GlobalUsings.cs`. Every repository and service the library gets is registered inside `Add{G}CommonSetup` (under its `// Infrastructure` and `// Application` comments), never in a host. `IDapperHandler` is still registered by each host.
- **Rules:** same as a service project (`backend-api-standards`): feature subfolders, `QueryText.cs` / `StoredProcedure.cs` / `Params.cs` for every SQL string, a catalog `{G}Common{ErrorCodes|Messages|LogMessages}`, XML comments, no private methods, tests in the same change. Put code in a library only when it is identical for **both** services; a change to it changes both.
- **Solution:** `<Folder Name="/src/Shared/Common/{G}Common/">` (two projects) and `<Folder Name="/tests/Shared/Common/{G}Common/">` in `CatholicConnect.slnx`.
- **Open item:** the SQL schema for the objects of a group library is not decided (rule 0.25 knows only `dbo` and the service schemas); settle it before the first table or procedure (`Platform/database` section 5).

### API host `.csproj`
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <RootNamespace>CatholicConnect.{S}.API</RootNamespace>
    <ImplicitUsings>enable</ImplicitUsings>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\CatholicConnect.{S}.Application\CatholicConnect.{S}.Application.csproj" />
    <ProjectReference Include="..\..\..\Shared\CatholicConnect.Core\CatholicConnect.Core.csproj" />
  </ItemGroup>

  <ItemGroup>
    <Content Update="web.config">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
      <CopyToPublishDirectory>Never</CopyToPublishDirectory>
    </Content>
    <Content Update="appsettings.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
      <CopyToPublishDirectory>Never</CopyToPublishDirectory>
    </Content>
  </ItemGroup>

</Project>
```
A publish never copies `web.config` or `appsettings.json` (and `Directory.Build.props` stops the Web SDK from generating a `web.config`), so the deployed site keeps its own `Environment` value and logging levels; edit the server's copy by hand when they change. The four `appsettings.{Environment}.json` files are published.

Application (`<RootNamespace>CatholicConnect.{S}.Application</RootNamespace>`; `..\CatholicConnect.{S}.Infrastructure`, `..\..\..\Shared\CatholicConnect.Unified`) and Infrastructure (`<RootNamespace>CatholicConnect.{S}.Infrastructure</RootNamespace>`; `..\..\..\Shared\CatholicConnect.Persistence`) use `Microsoft.NET.Sdk` with `net10.0`, `ImplicitUsings` and `Nullable`. Packages come only from `CatholicConnect.Core` (FluentValidation, JwtBearer, Swashbuckle) and `CatholicConnect.Persistence` (Dapper, Microsoft.Data.SqlClient); do not add them again per service. Keep every project on `net10.0`.

---

## 3. FILE TEMPLATES

**Full rule in `references/file-templates.md`. MUST be read when creating a service (step 5 of the checklist).**

## 4. SOLUTION, TESTS AND GATEWAY WIRING

### 4.1 `CatholicConnect.slnx`
Add the three service projects under `<Folder Name="/src/Services/{S}/">` and the two test projects under `<Folder Name="/tests/Services/{S}/">`, same order as the existing entries:
```xml
<Folder Name="/src/Services/{S}/">
  <Project Path="src/Services/{S}/CatholicConnect.{S}.API/CatholicConnect.{S}.API.csproj" />
  <Project Path="src/Services/{S}/CatholicConnect.{S}.Application/CatholicConnect.{S}.Application.csproj" />
  <Project Path="src/Services/{S}/CatholicConnect.{S}.Infrastructure/CatholicConnect.{S}.Infrastructure.csproj" />
</Folder>
```
Test projects (the shared-code projects `tests/Shared/CatholicConnect.{Project}.Tests` and `tests/Gateway/CatholicConnect.Gateway.Tests` use the same package set): `Microsoft.NET.Test.Sdk` 18.11.0, `xunit` 2.9.3, `xunit.runner.visualstudio` 4.0.1, `FrameworkReference Microsoft.AspNetCore.App`, one `ProjectReference` to the project they test (`..\..\..\..\src\Services\{S}\CatholicConnect.{S}.API\...csproj`). The tests of a feature are created in the same change as the feature, in folders that mirror the source: `API.Tests/Controllers/{Feature}/`, `API.Tests/Validators/{Feature}/`, `Application.Tests/Services/{Feature}/` (rule 0.23 of the `backend-api-standards` skill). The skeleton Application test project stays empty until the first member exists; the skeleton API test project holds `GlobalUsings.cs` (the controller namespace, `CatholicConnect.Core`, `Xunit`) and the one Swagger-docs test.

### 4.2 Gateway route
Add an entry to **all four** `src/Gateway/CatholicConnect.Gateway/appsettings.{Development,Pilot,Staging,Live}.json` under `Gateway:Services`. The gateway builds the YARP routes from this list (`GatewayServiceCatalog`); the Swagger UI (`/swagger`) and Scalar (`/scalar`) document lists are **not** configured: `GatewayDocsCatalog` reads each service's document names at runtime from `{UpstreamOrigin}/swagger/docs.json` (served by every host through `UseCommonAppSetup`), so a new service or document appears by itself and no gateway code changes:
```json
"{kebab}": {
  "Enabled": true,
  "Label": "{Display}",
  "PathPrefix": "/{kebab}",
  "UpstreamOrigin": "http://localhost:{Port}"
}
```
Never add a `Docs` or `SwaggerDoc` key: there is none. A service that is down is skipped in the document lists (a warning is logged, the lookup is retried every few seconds, last known documents are kept; lists are cached for 30 seconds). Requests arrive as `http://localhost:5080/{kebab}/api/v1/{Controller}/{Action}`; the prefix is stripped before forwarding, and the gateway rewrites each service's `swagger.json` so Scalar's "Try it" calls use the prefix. Non-local environments keep the same entry with that environment's real upstream host. Only list services that exist in the solution: a route to a service that is not running answers 502. `DangerousAcceptAnyServerCertificate` defaults to `false`; set it only for an https upstream with a self-signed localhost certificate.

---

## 5. STEPS (do them in this order)

1. Resolve `{S}`, `{Display}`, `{kebab}`, `{Port}` (section 0). Check the port is free in the table and that `src/Services/{S}` does not exist. If an untracked leftover folder exists, keep what is there and add the missing files.
2. Create the three projects and their `.csproj` files (section 2).
3. Create folders and `.gitkeep` files, then `Program.cs`, `ServiceExtension.cs`, `GlobalUsings.cs`, `launchSettings.json`, `FolderProfile.pubxml` and the five appsettings files (section 3). Add the `SwaggerModuleDoc.{S}` constant.
4. Create the two test projects (section 4.1).
5. Add everything to `CatholicConnect.slnx` and the route to the four gateway settings files (section 4).
6. Update the table in section 0 of this skill, the port table in `Doc/Backend/README.md`, the root `README.md` and `backend-api-standards` section 19, and give the new frontend app its `API_PREFIX` key (camelCase of `{S}`, value `{kebab}`, step 6b).
6a. Create the service's knowledge-base folder `.claude/architecture/{S}/{backend,database,frontend}.md` by copying an existing service folder and swapping the names, port, prefix and frontend state; add the service to the tree and the port tables in `.claude/architecture/README.md` and `.claude/architecture/Platform/backend.md` section 1.2. Also add the service's row to the three Platform index tables (`Platform/backend` section 3.1, `Platform/database` section 2.0, `Platform/frontend` "API usage per service"), see "Updating together" in `.claude/architecture/README.md`.
6b. Create the service's frontend app `Source/Frontend/{kebab}`: copy the tracked files of the reference app `Source/Frontend/parish` (the shared code, `src/app`, `src/designSystem`, `public`, the tooling and the `.env.*` files; never `node_modules` or `dist`) and strip its modules, keeping only `modules/authentication` (sign-in and forgot-password), `modules/dashboard` (an empty state) and `modules/placeholder` ("Coming Soon" for the new module's route). No app is a placeholder any more (`donor`, the base until 2026-12-02, has real modules since Donor phase 0); `job-portal` (2026-12-02) was built this way. Adapt the copy to the new API as the existing API apps are (list in `.claude/architecture/Platform/frontend.md`, "One app per API"): `apiRoutes.ts` with only its key, `app.config.ts` `authApi` (the API that issues the app's tokens, or `null` while none does), `nav.ts` (Dashboard and its module), `app/routes/index.tsx` (only the kept modules), the route and title of `modules/placeholder`, the env values that belong to another app (CFR switcher, Catholic Content widget) left blank, `app.config.ts` `moduleTitle`, the dashboard text, `index.html` title, package name `catholic-connect-{kebab}-web` (also in `package-lock.json`), dev port = API port + 100 in `vite.config.ts`. `npm install` and `npm run check` must pass in it. Add its row to the app tables (`Source/Frontend/README.md`, `Doc/Frontend/README.md`, `Platform/frontend` "One app per API"). *Note (2026-12-07):* step 6b is skipped only on an explicit owner decision, as for `Report` and `AIAssistant`: the owner decided that `AIAssistant` gets no app of its own (its management pages go into `parish-acutis`, its chat panel into `diocese` and `parish`); the service's notes say so in `frontend.md`, and `Platform/frontend` "One app per API" names the exception.
7. `dotnet build CatholicConnect.slnx` from `Source/Backend` must show `0 Error(s)` and `0 Warning(s)` (run once with `--no-incremental` after adding files: analyzer results are cached by incremental builds).
8. Run check: start the host (`dotnet run --project src/Services/{S}/CatholicConnect.{S}.API --launch-profile http`) and the gateway (`dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http`). The host must log `Now listening on: http://localhost:{Port}`; `curl http://localhost:5080/{kebab}/swagger/docs.json` must return a JSON array that names the service's Swagger document; `http://localhost:5080/swagger` and `http://localhost:5080/scalar` must list the service. Stop both processes afterwards. (The launch profiles open a browser tab; use `--no-launch-profile` with `ASPNETCORE_ENVIRONMENT=Development` and `ASPNETCORE_URLS` to avoid it.)
9. If a restore error says the assets file has no target for `net10.0`, the `obj` folders are stale: run `dotnet restore CatholicConnect.slnx --force`, and use Visual Studio 2026 (`net10.0` is not supported by Visual Studio 2022).

Deleting a service is the reverse: remove its three project folders and two test folders, its `.claude/architecture/{S}/` notes folder, its frontend app folder `Source/Frontend/{kebab}`, its rows in the three Platform index tables, its `API_PREFIX` key in the frontend, its `.slnx` entries, its gateway entries in all four files and its `SwaggerModuleDoc` constant, then update the tables. Do not commit or push unless the user asks; do not run destructive git commands.

---

## 6. CHECKLIST BEFORE SAYING DONE

- [ ] Name and port resolved and confirmed free; table in section 0 updated
- [ ] `.claude/architecture/{S}/{backend,database,frontend}.md` created and the architecture README, port tables and frontend `API_PREFIX` updated, and the service has a row in the three Platform index tables
- [ ] The frontend app `Source/Frontend/{kebab}` exists (port = API port + 100), `npm run check` passes in it, and it is listed in the frontend app tables (unless the owner decided the service has none, as for `Report` and `AIAssistant`: then the service's `frontend.md` and `Platform/frontend` say so)
- [ ] The controller has `[SwaggerTag]` with a description constant, and `API.Tests/Controllers/{S}/{S}ControllerSwaggerDocsTests.cs` passes
- [ ] 3 projects exist with exactly the reference graph in section 2 and a project name, folder and `RootNamespace` that are all `CatholicConnect.{S}.{Layer}` (no `Service`); 2 test projects reference the API / Application project
- [ ] The `{S}` feature files exist in all three layers (controller, validator, contract, service, repository interface, repository, DTO, Result) plus `QueryText.cs`, `StoredProcedure.cs` and `Params.cs`, and are registered in `ServiceExtension`
- [ ] `Program.cs`, `ServiceExtension.cs` (`IDapperHandler`, comment groups, `AddValidatorsFromAssembly`), `GlobalUsings.cs` in the API host; `SwaggerModuleDoc.{S}` added
- [ ] `launchSettings.json` uses `{Port}`, one scheme per profile; `FolderProfile.pubxml` has `PublishUrl` `C:\wwwroot\CatholicConnect.{S}.API`, a new `ProjectGuid`
- [ ] The host `.csproj` has the `Content Update` item for `appsettings.json` (copy to output, never to publish)
- [ ] `appsettings.json` holds `Environment`, `Logging`, `AllowedHosts`; the four environment files hold `ConnectionStrings` (`ConnString` and `AuditLogDB`), `JWTSetting`, `SMTPMailConfig` and `ApplicationFilePath` (same issuer, audience and Development key as the other services; Pilot/Staging/Live key empty; `Doc_BasePath` the common folder, `D:\\CatholicConnectData\\` in Development, empty elsewhere); no `Cors` section
- [ ] `FilePortalFolder.{S}` added to `CatholicConnect.Unified/Services/FilePortalFolder.cs` and passed to `services.AddFileHandlerSetup(configuration, FilePortalFolder.{S})` ("Uploaded files" above)
- [ ] `.gitkeep` only in folders without a file; none left in a folder that has files; `FolderProfile.pubxml` not ignored by git
- [ ] Added to `CatholicConnect.slnx`; gateway entry in all four environment files; the SQL schema `{S}` is created by a script in `Source/Database/2.Script` (rule 0.25)
- [ ] No new credentials, real connection strings or production keys written (the SMTP account the owner supplied is the only real credential in the settings files)
- [ ] `dotnet build CatholicConnect.slnx --no-incremental` shows 0 errors and 0 warnings
- [ ] Run check (section 5 step 8) passed and both processes were stopped
