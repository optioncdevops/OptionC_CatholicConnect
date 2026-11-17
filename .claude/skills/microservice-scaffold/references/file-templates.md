# File templates of a new service (section 3)

Moved out of `SKILL.md` of the `microservice-scaffold` skill on 2026-11-17 so that `SKILL.md` stays short. The text and the section numbers are unchanged, so every document that cites a section number still points to the right text. The `SKILL.md` stub of each section says when to read this file.

## 3. FILE TEMPLATES

Copy the real files of `CatholicConnect.Parish.*` (skeleton) and swap the names; the templates below are the content that matters.

Style comes from `Source/Backend/.editorconfig`, which the build enforces (`Directory.Build.props` turns the analyzers on and `error` rules fail `dotnet build`). The skeleton builds with 0 errors and 0 warnings; keep it so (`TreatWarningsAsErrors` is on, and a project file carries no `<NoWarn>`: backend-api-standards rule 0.16). Rules that bite most often: block-scoped namespaces; block-bodied methods and constructors (expression-bodied only for properties and accessors); explicit types for built-ins (`string x`, not `var x`); `ArgumentNullException.ThrowIfNull(param)` on every parameter of a public method (CA1062, including controller actions taking a DTO); primary constructors when a constructor only assigns fields (IDE0290); `class Foo: IFoo` with no space before the colon; an XML doc `<param>` for **all** parameters or none (CS1573). Do not call `ILogger.LogX` directly (CA1848); use `[LoggerMessage]` partial methods.

### 3.1 API host

`Program.cs` (top-level statements, no file-level `using`; usings live in `GlobalUsings.cs`):
```csharp
var builder = AppEnvironment.CreateBuilder(args);

// Serilog: console + daily file (serilogs/), plus the audit database tables when AuditLogDB is reachable
builder.Host.AddSerilogConfiguration(builder.Environment.ContentRootPath, builder.Configuration.GetConnectionString(DBConnectionName.AuditLogDB), LogName.{S});

builder.Services.AddCommonServicesSetup();
builder.Services.AddFluentValidationSetup();
builder.Services.AddDIServicesSetup(builder.Configuration);
builder.Services.AddSwaggerGenSetup(SwaggerModuleDoc.{S}, typeof(Program).Assembly);
builder.Services.AddAuthenticationSetup(builder.Configuration);
builder.Services.AddCorsSetup(builder.Configuration);

var app = builder.Build();

var swaggerGenOptions = app.Services.GetRequiredService<IOptions<SwaggerGenOptions>>().Value;
app.UseCustomMiddlewareSetup();
app.UseCommonAppSetup(SwaggerModuleDoc.{S}, swaggerGenOptions);
app.MapControllers();
app.MapApiHomeSetup(SwaggerModuleDoc.{S}, swaggerGenOptions);

app.Run();
```
Add `public const string {S} = "{S}";` to **both** `SwaggerModuleDoc` and `LogName` in `CatholicConnect.Unified/Constant.cs`.

`MapApiHomeSetup` (CatholicConnect.Core, `CommonAppExtension`) maps the start page `GET /` (the shared `ApiStartPage` of `CatholicConnect.Core`: the two cards for `/swagger` and `/scalar`) and the Scalar API reference at `/scalar`, one Scalar document per Swagger document of the service. Starting a service opens that page and the developer chooses: Visual Studio opens `/swagger` by itself when a profile has no `launchUrl` key and the project references Swashbuckle (its web project system detects `EmitsSwagger`), so every profile carries the key with an empty value, `"launchUrl": ""` (never `swagger`, and never leave the key out).

**Logging (Serilog)** is set up by `AddSerilogConfiguration` in `CatholicConnect.Core` (`Extension/SerilogExtension.cs`), the same way for the gateway (no audit database) and every service: console, a daily rolling file `serilogs/{LogName}_.log` (30 files kept; the folder is git-ignored) and, only when the `AuditLogDB` SQL Server database (`Serilog.Sinks.MSSqlServer`) is reachable at startup (3 s probe, otherwise a console warning and file-only logging), four auto-created tables: `{LogName}_audit_log` (events that carry a `ChangeData` property, written with `BaseController.AuditSeriLog(userId, controller, action, changeData)`; columns `user_id`, `controller_name`, `action_name`, `change_data`), `{LogName}_error_logs`, `{LogName}_warning_logs` and `{LogName}_debug_logs`. `LoggingContextMiddleware` (registered after authentication in `UseCommonAppSetup`) adds `UserId` (the `UserId` claim) and `ActionName` (the request path) to every event. The database user needs the right to create tables in `AuditLogDB`. Use `[LoggerMessage]` partial methods or `Log.*` with the `{S}LogMessages` templates; never string-interpolate into a log message. Controllers carry `[ApiExplorerSettings(GroupName = SwaggerModuleDoc.{S})]` and derive from `BaseController` (route `api/v1/[controller]/[action]`).

`ServiceExtension.cs` (namespace `CatholicConnect.{S}.API`; every later feature registers its pair under the matching comment group):
```csharp
public static IServiceCollection AddDIServicesSetup(this IServiceCollection services, IConfiguration configuration)
{
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(configuration);

    // SQL Server through Dapper: QueryText.cs, StoredProcedure.cs and Params.cs of the Infrastructure project
    services.AddScoped<IDapperHandler, DapperHandler>();

    // Infrastructure
    services.AddScoped<I{S}Repository, {S}Repository>();

    // Application
    services.AddScoped<I{S}Service, {S}Service>();

    // FluentValidation - validators run before controller actions
    services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

    return services;
}
```

`GlobalUsings.cs`: only namespaces that are used and that already contain a type (a `global using` of an empty namespace fails with CS0246, an unused one with IDE0005). Format per `.editorconfig`: `System*` first, a blank line between root namespaces, `global using static` last. API skeleton: `FluentValidation`, `CatholicConnect.{S}.API`, `CatholicConnect.{S}.API.Constants`, `Microsoft.AspNetCore.Mvc`, `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.Options`, `CatholicConnect.{S}.Application.Contracts.{S}`, `CatholicConnect.{S}.Application.Services.{S}`, `CatholicConnect.{S}.Infrastructure.Interfaces.{S}`, `...Infrastructure.Models.Input.{S}`, `...Infrastructure.Repositories.{S}`, `CatholicConnect.Core`, `CatholicConnect.Persistence.Entities.Data`, `CatholicConnect.Unified`, `Swashbuckle.AspNetCore.Annotations`, `Swashbuckle.AspNetCore.SwaggerGen`, `static CatholicConnect.Unified.Constant`. Application: `CatholicConnect.{S}.Application.Contracts.{S}`; Infrastructure: `CatholicConnect.{S}.Infrastructure.Interfaces.{S}`. A new feature adds its own namespaces (for example `Models.Input.{Feature}`) together with its first file.

`Properties/launchSettings.json`: an `iisSettings` block (`iisExpress.applicationUrl` `http://localhost:{Port}`, `sslPort` 0, anonymous authentication) and three profiles: `http` (`http://localhost:{Port}`), `https` (`https://localhost:{Port}`) and `IIS Express` (`commandName` `IISExpress`); `"launchUrl": ""` in every profile (the key present with an empty value; never `swagger`, and never omitted: when the key is missing, Visual Studio sees the Swashbuckle reference and opens `/swagger` by itself, skipping the choice): the browser opens the start page at `/`, where the developer picks Swagger UI or Scalar; `ASPNETCORE_ENVIRONMENT` `Development`. The gateway has the same file on port 5080 and opens its own start page.

`Properties/PublishProfiles/FolderProfile.pubxml`: Release, `DeleteExistingFiles` true, `PublishUrl` `C:\wwwroot\CatholicConnect.{S}.API`, `net10.0`, a `ProjectGuid` that is unique per project (never copied from another project). The file is committed (see section 1). Never point `PublishUrl` at a folder that holds anything else.

Settings. `appsettings.json` holds only what is the same everywhere and is never published:
```json
{ "Environment": "Development", "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } }, "AllowedHosts": "*" }
```
Each `appsettings.{Development,Pilot,Staging,Live}.json` carries the same two sections:
```json
{
  "ConnectionStrings": {
    "ConnString": "<SQL Server connection string of the app database>",
    "AuditLogDB": "<SQL Server connection string of the audit-log database>"
  },
  "JWTSetting": { "Issuer": "CatholicConnect", "Audience": "CatholicConnect.Clients", "SecurityKey": "<Development: the shared development key; Pilot, Staging, Live: <set-from-environment>>" }
}
```
- **The JWT section is the same in every service**: whichever component will issue tokens and all the services that validate them use the same key, issuer and audience. Never invent a new key for one service: copy the `JWTSetting` section of an existing service of the same environment.
- `SecurityKey` needs at least 32 characters; the host throws at startup when it is missing. The four environment files are filled so that Development starts and the others fail fast: the same placeholder connection strings (no password; use `dotnet user-secrets` locally), the shared issuer and audience, and the **shared development signing key in `appsettings.Development.json` only** (a committed default that protects nothing). Pilot, Staging and Live hold `<set-from-environment>` (shorter than 32 characters, so the host refuses to start) until `JWTSetting__SecurityKey`, `ConnectionStrings__ConnString` and `ConnectionStrings__AuditLogDB` are supplied from the environment or a secret store. Both connection strings are always present; their names are the constants `DBConnectionName.ConnString` and `DBConnectionName.AuditLogDB`.
- There is no `Cors` section by default: with no `Cors:AllowOrigin` setting the policy allows any origin without credentials (the APIs use bearer tokens). To restrict it, add `"Cors": { "AllowOrigin": "https://app.example.org" }` (comma-separated) to the environment file; listed origins are then allowed with credentials.
- Do not copy credentials into skills, docs or code, and warn that appsettings files are tracked in git. (The SMTP mailbox name in `SMTPMailConfig:MUserName` is still committed; the password is not.)

### 3.2 Application and Infrastructure

The skeleton holds the `{S}` feature files listed in section 1 (empty classes, no constructor parameters) and the message catalog in `Constants/`. A further feature `{F}` adds, in this order: the constants it needs (`StoredProcedure.cs`, `Params.cs`, `QueryText.cs`), DTO + Result (Infrastructure `Models`), repository interface + implementation (Infrastructure), service contract + implementation (Application), validator + controller (API), DI registrations (`ServiceExtension`), then tests. What each of those files must contain (layer duties, one-line signatures, `ResultArgs` handling, validators, audit columns, XML comments, templates) is the `backend-api-standards` skill (`.claude/skills/backend-api-standards/SKILL.md`). Skeleton classes have **no constructor parameters on purpose**: an injected parameter nothing reads raises a warning; add the primary constructor together with the first method that uses it (`ParishService(IParishRepository repository): IParishService`).

Services return `ResultArgs` / `ResultArgs<T>`; controllers return `ApiResultArgs(result, APIHttpType.HttpPost)` from `BaseController`. Invalid requests are rejected by FluentValidation before the action runs and answer HTTP 400 with the field-level `errors` list. Data access goes through `IDapperHandler` with the constants of `StoredProcedure.cs`, `Params.cs` and `QueryText.cs`.

### 3.3 Authentication

The Diocese service issues the tokens of diocese users with its `JwtTokenGenerator` (Diocese API `Security/`), which writes the `Constant.SessionField` claims with the shared issuer, audience and key; every other service only validates them, and `UserContextData` is rebuilt from the claims in every service. Which service issues the tokens of the other portals is an open decision.

---

