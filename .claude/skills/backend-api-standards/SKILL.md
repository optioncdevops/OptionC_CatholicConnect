---
name: backend-api-standards
description: Coding standards for ANY Catholic Connect backend change (.NET 10, Controller > Service > Repository > Dapper > stored procedures, FluentValidation, ResultArgs). Use for a new or changed endpoint, controller, service, repository, DTO, validator, query, procedure call or test. New service: microservice-scaffold; SQL objects: database-change.
---

# Backend API Coding Standards (Catholic Connect)

Layered architecture: **Controller -> Service -> Repository -> Dapper (`IDapperHandler`) -> SQL Server (stored procedures)**, with FluentValidation running before the controller action. There is no Entity Framework, no DbContext and no entity class in this solution.

Use this file as the checklist when adding or changing any API. Section 19 lists the decisions this solution has taken; those rules win. How the system is wired today (projects, pipeline, ports, settings) is in `.claude/architecture/Platform/backend.md`; creating a new service is `.claude/skills/microservice-scaffold/SKILL.md`.

**Where the detail lives (progressive disclosure; section numbers are unchanged, so "0.25" or "section 5" still means the same text).** This file holds the style rules 0.x, file placement, naming, the checklist, what each layer must not do and this solution's decisions. Read a reference only when the task needs it:

| Read | When |
|---|---|
| `references/templates.md` (sections 4 to 15, 18) | Writing a brand-new feature from scratch (constants, DTOs, repository, service, controller, validators, DI, usings, ResultArgs, XML comments) |
| `references/sql-objects.md` (0.24, 0.25, 0.28) | Any table, procedure, function, script, `ActionId`, list or query |
| `references/testing.md` (0.23, 17) | Writing or changing any test |
| `references/editorconfig.md` (0.16) | A build analyzer or style error, or a change to `.editorconfig` |
| `references/known-deviations.md` (20) | Before copying an existing feature, so a known defect is not copied |

Example feature used throughout: **Deanery** in the **Diocese** service (reference data with list, save and delete). Replace `Deanery` with the real feature. The data model is not decided yet, so every table, column and entity name in the examples is illustrative.

## Placeholders used in this skill

| Placeholder | Meaning | Example |
|---|---|---|
| `{S}` | Service name, PascalCase, without the word `Service` (folder, project, namespace) | `Diocese` |
| `{Feature}` | The feature being built | `Deanery` |
| `{Procedure}` | A stored procedure of the feature, named `{Schema}.usp_{Feature}_Manage` (one procedure per feature, branching on `@ActionId`) or `{Schema}.usp_{Feature}_{Purpose}`, and listed in `StoredProcedure.cs` (rule 0.25) | `Diocese.usp_Deanery_Manage` |
| `{Schema}` | `dbo` for an object common to all services, otherwise the schema named after the owning service (`ParishAcutis`, `Diocese`, `Parish`, `Event`, `Donor`, `Congregation`, `Report`, `Seminary`, `AIAssistant`, `JobPortal`; the `EventAcutis` schema exists from script 001 and has no service now), rule 0.25 | `Diocese` |
| `{ApiProject}` | `CatholicConnect.{S}.API` (controllers, validators, DI, `Program.cs`, appsettings) | `CatholicConnect.Diocese.API` |
| `{AppProject}` | `CatholicConnect.{S}.Application` (service contracts, services, message catalog) | `CatholicConnect.Diocese.Application` |
| `{InfraProject}` | `CatholicConnect.{S}.Infrastructure` (repositories, models, `QueryText`) | `CatholicConnect.Diocese.Infrastructure` |
| Namespace root | `CatholicConnect.{S}.{API\|Application\|Infrastructure}`: **the word `Service` is dropped** | `CatholicConnect.Diocese.Application.Services.Deanery` |
| Shared projects | `CatholicConnect.Unified` (constants, `ResultArgs`, `ErrorCodes`, `AppLogger`, converters, mail, files), `CatholicConnect.Persistence` (`IDapperHandler` / `DapperHandler`, and `IEdDapperHandler` / `EdDapperHandler`, the same handler on the second connection `EdConnString`, registered by ParishAcutis only), `CatholicConnect.Core` (`BaseController`, JWT, Swagger, Serilog, middleware); group libraries under `src/Shared/Common/` (`CatholicConnect.DPCommon.{Application,Infrastructure}` for Diocese + Parish, `CatholicConnect.EDCommon.{Application,Infrastructure}` for Event + Donor, and since 2026-11-26 referenced by ParishAcutis for the organisation CFR sync only, see section 19): no API, no controller, no port, registered in the host by `AddDPCommonSetup()` / `AddEDCommonSetup()` | |

The result envelope is **`ResultArgs`** / **`ResultArgs<T>`** (`CatholicConnect.Unified`), not `MSResultArgs`.

## Solution layout (what this repo has today)

One solution, `Source/Backend/CatholicConnect.slnx`. Every service is three projects that mirror each other, plus two test projects, plus the shared projects and the gateway:

```
Source/Backend/
  .editorconfig  Directory.Build.props  CatholicConnect.slnx     style + analyzers, enforced by the build (rule 0.16)
  src/Gateway/CatholicConnect.Gateway                            YARP reverse proxy + start page, Swagger UI and Scalar
  src/Shared/
    CatholicConnect.Unified        Constant.cs, ResultArgs.cs, MessageCatalog.cs (ErrorCodes, ErrorMessages, APIHttpType), ApiActionName.cs, AppLogger.cs,
                         CommonMethods.cs, ConversionHelper.cs, HashEncryption.cs, Enums/, MailService/, Services/ (files, remote token cache), Models/
    CatholicConnect.Persistence    Handlers/{IDapperHandler,DapperHandler,IEdDapperHandler,EdDapperHandler} (SQL Server through Microsoft.Data.SqlClient + Dapper; nothing else)
    CatholicConnect.Core           BaseController, ResultArgsHandler, CommonServiceExtension, CommonAppExtension, FluentValidationExtension, JWTSetting, Extension/SerilogExtension, Middlewares/
    Common/DPCommon/CatholicConnect.DPCommon.{Application,Infrastructure}   shared by Diocese + Parish + Congregation: DPCommonExtension.AddDPCommonSetup(), Constants/DPCommonMessageCatalog.cs, QueryText/StoredProcedure/Params.cs
    Common/EDCommon/CatholicConnect.EDCommon.{Application,Infrastructure}   shared by Event + Donor (+ ParishAcutis for the organisation CFR sync, 2026-11-26): EDCommonExtension.AddEDCommonSetup(), Constants/EDCommonMessageCatalog.cs, QueryText/StoredProcedure/Params.cs
  src/Services/{S}/
    CatholicConnect.{S}.API             Program.cs, ServiceExtension.cs, GlobalUsings.cs, Constants/{S}SwaggerOperationDocs.cs, Controllers/{Feature}/, Validators/{Feature}/,
                                     appsettings{,.Development,.Pilot,.Staging,.Live}.json, Properties/{launchSettings.json, PublishProfiles/FolderProfile.pubxml}
    CatholicConnect.{S}.Application     Constants/{S}MessageCatalog.cs, Contracts/{Feature}/I{Feature}Service.cs, Services/{Feature}/{Feature}Service.cs, GlobalUsings.cs
    CatholicConnect.{S}.Infrastructure  QueryText.cs, StoredProcedure.cs, Params.cs, Interfaces/{Feature}/, Repositories/{Feature}/, Models/Input/{Feature}/, Models/Output/{Feature}/, GlobalUsings.cs
  tests/Services/{S}/CatholicConnect.{S}.API.Tests, CatholicConnect.{S}.Application.Tests     xUnit
  tests/Shared/CatholicConnect.Unified.Tests, CatholicConnect.Core.Tests, tests/Gateway/CatholicConnect.Gateway.Tests   xUnit (shared code and gateway)
  tests/Shared/Common/{DP,ED}Common/CatholicConnect.{DP,ED}Common.Application.Tests   xUnit (group libraries)
```

Services today: `ParishAcutis` 5081, `AIAssistant` 5082, `Diocese` 5083, `Parish` 5084, `Event` 5085, `Donor` 5086, `Congregation` 5087, `Report` 5088, `Seminary` 5089, `JobPortal` 5090 (gateway 5080; `Report` lives in `src/Report/` and `tests/Report/`, not `src/Services/`, owner decision; `AIAssistant`, 2026-12-07, has no frontend app of its own, owner decision). Each has a skeleton feature named after the service (`ParishController`, `IParishService`, ...) with no members. Reference graph: `API -> Application, CatholicConnect.Core`; `Application -> Infrastructure, CatholicConnect.Unified`; `Infrastructure -> CatholicConnect.Persistence -> CatholicConnect.Unified`. Never reference another service's projects. A group library (`src/Shared/Common/{DP,ED}Common`) is not a service: the Application project of each member service references the library's Application project (`Application -> {DP|ED}Common.Application -> {DP|ED}Common.Infrastructure -> CatholicConnect.Persistence`, and `{DP|ED}Common.Application -> CatholicConnect.Unified`), the library never references a service, and every rule of a service project (layers, constants files, XML comments, no private methods, tests) applies to it. A type named exactly like its service or feature (`Parish`, `Event`, `Donor`) is hidden by that service's namespace inside its own code: name a row or helper type more specifically.

## Step 0 - Discover the host project's conventions FIRST

Before writing code, open the skeleton of the service you change (and, once one exists, a recently built feature) and mirror it:

- The real project, namespace and folder names (`Repositories`, correctly spelled; `Contracts` for service interfaces; `Interfaces` for repository interfaces).
- The `GlobalUsings.cs` of each of the three projects: a namespace a file needs is added there, never at the top of the file (rule 0.10).
- The shared helpers you must reuse before writing anything: `ResultArgs`, `ErrorCodes`, `AppLogger`, `ConversionHelper`, `CommonMethods`, `HashEncryption`, `IFileHandlerService`, `ISmtpMailService`, `IDapperHandler`, `IHttpBearerTokenCache` (rule 0.17 and 0.19).
- That the data layer has three files next to the repository, `QueryText.cs`, `StoredProcedure.cs` and `Params.cs`, and that a repository never contains SQL text, a procedure name or a parameter name literal (rule 0.4).

---

## 0. STYLE RULES (MUST FOLLOW)

### 0.1 No file header, no file-level `using`
Every `.cs` file starts directly with `namespace` (block-scoped). There is no copyright header and no `using` line (the 10 `Program.cs` files start with top-level statements; every file is UTF-8 without BOM). A namespace a file needs is a `global using` in its project's `GlobalUsings.cs` (rule 0.10).

> **Scope of rules 0.2, 0.3, 0.14, 0.15 and 0.17:** they are the standard for every new file and every file you touch in a service project. Shared and gateway code that differs (section 20) is not rewritten as a drive-by.

### 0.2 Primary constructor is ONE line (controller, service, repository, every class)
The whole primary constructor (class name, every injected parameter and the base or interface list) is on a single line, however many dependencies there are. Never one parameter per line. The `:` before the base list has no space in front of it (`...logger): IDeaneryService`), as `.editorconfig` requires (`csharp_space_before_colon_in_inheritance_clause = false`). A constructor that only stores its parameters is a primary constructor (IDE0290 is an error). A skeleton class has no constructor parameters until its first method uses one.
```csharp
// YES
public class DeaneryService(IDeaneryRepository repository, ILogger<DeaneryService> logger): IDeaneryService

// NO
public class DeaneryService(
    IDeaneryRepository repository,
    ILogger<DeaneryService> logger): IDeaneryService
```

### 0.3 Controller action body is ONE return line
The body of every action is exactly one `return ApiResultArgs(await service.XxxAsync(...), APIHttpType.Xxx);` on one line; never `var result = ...; return ...;`.
```csharp
return ApiResultArgs(await service.GetDeaneryListAsync(query), APIHttpType.HttpGet);
```
One exception (CA1062, rule 0.16): when the action dereferences one of its own parameters (for example `file.OpenReadStream()` on an `IFormFile`), `ArgumentNullException.ThrowIfNull(file);` goes on the line before the return. Nothing else goes before it. Invalid DTOs never reach the action: FluentValidation answers 400 first (rule 0.20).

### 0.4 Data access: stored procedures first, three constant files, a Dapper call is ONE line
- **Stored procedures** are the normal way to read and write. The repository calls them through the injected `IDapperHandler` with `CommandType.StoredProcedure`. The procedure name is a constant of `{InfraProject}/StoredProcedure.cs` (schema-qualified, `{Schema}.usp_{Feature}_Manage`); the procedure itself is a numbered script in `Source/Database/2.Script/` (rules 0.24 and 0.25). Every procedure that serves more than one action takes `@ActionId` and the repository passes it as `(int)DefaultNumber.X` (rule 0.25).
- **Parameter names** are constants of `{InfraProject}/Params.cs`, the only place where a SQL parameter name is written. `Params` groups them in nested static classes, the way the message catalog groups its texts: **`Params.Common`** holds the parameters every procedure of the service can take (`ActionId` and the paging parameters `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`) and any parameter that two or more controllers of the service use; **`Params.{Controller}`** (named like the API controller without the `Controller` suffix, for example `Params.Deanery` for `DeaneryController`) holds the parameters only that controller's procedures take. A parameter is declared once: in `Common` when two or more controllers use it, otherwise in its controller's class. Add the controller's class when the controller is added. Parameters are passed as a `DynamicParameters` built with those constants (`Params.Common.ActionId`, `Params.Deanery.Name`), or as an anonymous object whose property names equal the parameter names without the `@`.
- **Raw T-SQL text** (`SELECT`, `EXISTS` checks, set-based statements that are not worth a procedure) is a `const string` in `{InfraProject}/QueryText.cs`, written in T-SQL with named parameters (`@name`), never concatenated; one constant per query named `{Feature}{Purpose}`.
- Never write SQL text, a procedure name or a parameter name literal inside a repository: it uses `QueryText.X`, `StoredProcedure.X`, `Params.Common.X` and `Params.{Controller}.X`.
- A Dapper call is ONE line:
```csharp
DeaneryResult? row = await dapperHandler.QueryFirstOrDefaultAsync<DeaneryResult>(StoredProcedure.DeaneryManage, new { ActionId = (int)DefaultNumber.Four, Id = id }, CommandType.StoredProcedure);
```
- No Entity Framework, no `DbContext`, no entities. The action a procedure performs is selected by the `@ActionId` parameter, whose value is always a `DefaultNumber` member (rule 0.25).

### 0.5 Repository results: typed Result DTOs; entities never leave Infrastructure
- Input -> `{InfraProject}/Models/Input/{Feature}/{Feature}DTO.cs` (class `{Feature}DTO`); output -> `{InfraProject}/Models/Output/{Feature}/{Feature}Result.cs` (class `{Feature}Result`); list/search input -> `{Feature}QueryDTO` in `Models/Input/{Feature}/` (rule 0.15). Never put a file directly in `Models/Input` or `Models/Output`.
- A repository returns `List<{Feature}Result>`, `{Feature}Result?`, `int` (new id or rows affected) or `bool`. It returns only Result DTOs: a change to a table or procedure column must not change the API. `dynamic` is not used in this solution.
- Dapper maps result columns to Result properties by name: use `PascalCase` column names (or aliases) in procedures and queries; `DapperHandler` also maps a snake_case alias (`created_at` -> `CreatedAt`).

### 0.6 try/catch lives ONLY in the Service
- **Controller:** no try/catch, no logging, no data access.
- **Service:** business rules + try/catch + `AppLogger` + `ResultArgs`.
- **Repository:** Dapper (`IDapperHandler`) only, no try/catch, no `ResultArgs`, no logging. An exception it throws is caught by the service; anything that still escapes is turned into a JSON 500 by `GlobalExceptionHandlerMiddleware` (the exception text is never sent to the client).
- Transactions: a unit of work that changes more than one table is one repository method that calls one stored procedure, and the procedure wraps the changes in `BEGIN TRY ... BEGIN TRANSACTION ... COMMIT ... END TRY BEGIN CATCH ... ROLLBACK ... THROW ... END CATCH` (`SET XACT_ABORT ON`), so the service never half-commits.

### 0.7 Regions by HTTP verb, only for the verbs the file uses (controller, service, repository and their interfaces)
Group methods in `#region GET Methods`, `POST Methods`, `PUT Methods`, `DELETE Methods`, in that order. Create a region only when the file has a method of that verb; never leave an empty region as a placeholder; a class with no methods has no region. When you add the first method of a verb, add its region in order; when you remove the last, remove the region. There is no `#region Private Helper Methods` (rule 0.17). If `StyleCop.Analyzers` is ever referenced, set `SA1124` to `none` in `.editorconfig` instead of dropping the verb regions (the file currently lists `SA1124 = error`, which does nothing until the package exists).
```csharp
#region GET Methods
/// ... GetDeaneryListAsync ...
#endregion GET Methods
```

### 0.8 XML comments are REQUIRED on everything, and `<inheritdoc />` is never used
- every class, interface, enum and record;
- **every method and property, in every layer and every project**: controller action, service method, repository method, validator, converter / helper method, DTO and Result property, interface member **and the class member that implements it**, using the template in section 15 (`<summary>`, `<remarks>` with Purpose / Request Flow / Validation Details / Business Logic / Repository or Service Interaction / Response Details, every `<param>`, `<typeparam>`, `<returns>`, `<exception>` where one is thrown, controller `<response>` tags);
- test helper classes and their members.

**`/// <inheritdoc />` (and `<inheritdoc cref="..." />`) is forbidden everywhere**: in the API, Application and Infrastructure projects, the shared projects, the gateway and the tests. An implementing member writes its own complete comment that says what *this* implementation does (the interface says what, the implementation says how: which procedure and ActionId, which rule, which message). Copy the interface comment and adjust it when the text is the same. A missing comment, an `inheritdoc` or a one-word summary is a defect. `CS1570`, `CS1572` and `CS1573` are errors (rule 0.16): a `<param>` for every parameter or none, well-formed XML (`&lt;` for a literal `<`). A missing comment is not reported by the build (`CS1591` is off) but this rule requires it; before finishing, `grep -rn "inheritdoc" Source` must find nothing. Swagger text is separate (rule 0.22).

### 0.9 The signed-in user comes from `UserContextData`; audit columns are never taken from the client
Whenever a feature needs to know who is signed in (creator / updater columns, a role check, a scope by deanery or region, an audit entry), it uses **`CatholicConnect.Unified/Models/UserContextData.cs`** and processes the values from it: `UserContextData.UserId` and the signed-in user's `UserDetails` row (`UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `RoleId`, `RoleName`, `IsActive`; the first row of `UserDetails` is the signed-in user). Never a second current-user class or helper, never a user id, role or scope taken from the request body, a query string, a header the client controls or a method argument, and never a hard-coded value.

**How the context is filled.** There is no Auth service in this solution yet: whichever component issues the tokens is to write the user's fields into the JWT claims named by `SessionField` (`UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `RoleId`). Every service rebuilds the same object from the **validated token's claims** (never from a client-sent value), once per request, in one place in `CatholicConnect.Core` (a scoped registration in `CommonServiceExtension` or a small middleware after `UseAuthentication`, beside `LoggingContextMiddleware`, which already reads the `UserId` claim). That one registration is written together with the first feature that needs the user, not before; it must not be duplicated per service or per feature. The id type of `UserContextData.UserId` (an `int` today) is fixed together with the database key decision (database note, open items).

**Using it:**
- The class that needs the user takes `UserContextData` on its one-line primary constructor and reads `userContext.UserId` / `userContext.UserDetails` (read only: no feature writes to it). Audit stamping is done in the **repository**; a role or scope check is done in the **service**; the controller never reads the user to pass it down.
- Tables with creator / updater columns (suggested names `created_by`, `created_at`, `updated_by`, `updated_at`, database note decision 4): **insert** sets `CreatedBy` / `CreatedAt` only; **update, status change and delete** set `UpdatedBy` / `UpdatedAt` only; never both on one save, never the other kind.
- `CreatedBy` / `UpdatedBy` are not properties of any Input DTO and never appear in a request body.
- A user whose `IsActive` is false, or a request with no user row, is answered `ErrorCodes.UnAuthorized` by the service before any data is touched.

### 0.10 No file-level `using` - every namespace is a global using in `GlobalUsings.cs`
A file has no `using` line (rule 0.1). Each of the three service projects has its own `GlobalUsings.cs` listing the namespaces its files use (section 13). Add a `global using` for a new namespace there together with the first file that needs it: a `global using` of a namespace that holds no type fails the build (CS0246), and an unused one fails it too (IDE0005 is an error; it is reported because `Directory.Build.props` generates the documentation file). Format: `System*` first, a blank line between root namespaces, alphabetical inside a group, `global using static` last. If two namespaces make a type name ambiguous (CS0104), fix it at the use site with the full name or a type alias in that one file, never by dropping the global using.

### 0.11 Configuration values come through a typed settings class
Never read `configuration["Section:Key"]` in a service or repository. Add a settings class and bind the section once, the way the shared ones are (`JWTSetting`, `SmtpMailConfig`, `ApplicationFilePathSetting`):
```csharp
public class DeaneryImportSetting
{
    /// <summary>Name of the configuration section.</summary>
    public const string SectionName = "DeaneryImport";

    /// <summary>Gets or sets the relative folder, under ApplicationFilePath:Doc_BasePath, for import templates.</summary>
    public string TemplateFolder { get; set; } = "Templates/Deaneries";
}
// ServiceExtension: services.Configure<DeaneryImportSetting>(configuration.GetSection(DeaneryImportSetting.SectionName));
// consumer:         public class DeaneryService(IOptions<DeaneryImportSetting> options, ...): IDeaneryService
```
- Location: `CatholicConnect.Unified` (the Application project can see it) in a folder named for the topic with the namespace equal to the folder (IDE0130 is an error); `CatholicConnect.Core` only for settings that hosts alone use (`JWTSetting`).
- XML comments on the class and every property; defaults and trimming live in the property so callers never repeat them (C# 14 `field` keyword for a normalising setter, IDE0032).
- When you add a setting, add its key to **every** `appsettings.{Development,Pilot,Staging,Live}.json` of each host that reads it. Never copy credentials or connection strings into code, docs or a new file; the committed settings already hold real secrets (backend note, section 7).

### 0.12 Log and error text lives in catalogs, never inline
Each service has `Application/Constants/{S}MessageCatalog.cs` (for example `src/Services/Diocese/CatholicConnect.Diocese.Application/Constants/DioceseMessageCatalog.cs`) with three static classes: `{S}ErrorCodes` (service-specific `StatusCode` values in addition to the shared `ErrorCodes`), `{S}Messages` (user-facing `StatusMessage` text in addition to the shared `ErrorMessages`) and `{S}LogMessages` (log templates). A further feature may add `{Feature}MessageCatalog.cs` in the same folder.

**Which catalog gets a constant:** put it in `CatholicConnect.Unified/MessageCatalog.cs` **only** when the code that uses it is shared by all (or several) services: an `ErrorCodes` / `ErrorMessages` value every service returns, or the log templates of a helper that itself lives in `CatholicConnect.Unified` (`SmtpLogMessages` for the mail service, `HttpClientLogMessages` for `HttpBearerTokenCache`). Anything that one service (or one of its features) uses goes in **that service's own** `{S}MessageCatalog.cs`, even when another service may one day need something similar: move it to Unified in a separate change when the second service actually uses it, and then delete the copy. Never add a constant to Unified "in case". Log with `AppLogger`, never with the `ILogger.LogX` extension methods (CA1848, CA2253 and CA2254 are errors): named placeholders only, the number of arguments equals the number of placeholders (0 to 6), `null` as the exception when there is none. This includes warnings and the text of `throw new ...Exception(...)`.
```csharp
// YES
AppLogger.LogWarning(logger, null, DioceseLogMessages.DeaneryNotFound, id);
throw new InvalidOperationException(DioceseMessages.DeanerySettingMissing);

// NO
logger.LogWarning("Deanery {Id} not found", id);
throw new InvalidOperationException("DeaneryImport:TemplateFolder is empty.");
```
Not covered: e-mail subjects and HTML bodies (content, kept in `MailContents`). Constants never go into `CatholicConnect.Unified` for one service's use.

### 0.13 No magic numbers: named values only
- A `StatusCode` is a named constant (`ErrorCodes.NoRecordFound`, `DeaneryErrorCodes.NameExists`), never a bare number.
- Fixed defaults and flags use `DefaultNumber` / `DefaultValues` (`CatholicConnect.Unified/Enums`) or a named constant; database parameter types use `DbDataType` (never renumber it).
- A domain status (for example an event status or a donation status) is an `enum` in the owning service, never in `CatholicConnect.Unified`. Its numeric values are fixed once stored.
- Comments and XML docs may still say "status 3" in words.

### 0.14 Member signatures and attributes are ONE line
Every method declaration in controllers, service contracts, services, repository interfaces and repositories is written on one line: modifiers, return type, name, the whole parameter list. Attributes (`[HttpGet]`, `[ActionName(...)]`, `[ApiExplorerSettings(...)]`, `[SwaggerOperation(...)]`, `[FromQuery]` on a parameter) are one line each. Long lines are accepted; the way to keep a line short is rule 0.15, not wrapping.
```csharp
[HttpGet]
[ActionName(ApiActionName.Diocese.GetDeaneries)]
public async Task<IActionResult> GetDeaneries([FromQuery] DeaneryQueryDTO query)
{
    return ApiResultArgs(await service.GetDeaneryListAsync(query), APIHttpType.HttpGet);
}
Task<ResultArgs> GetDeaneryListAsync(DeaneryQueryDTO query);
```

### 0.15 At most 3 parameters per method - more inputs go into a DTO
A controller action, service method, repository method or interface member takes **no more than 3 parameters** (a trailing `CancellationToken` counts, and is always last: CA1068).
- **List / search / filter endpoints:** one `{Feature}QueryDTO` bound with `[FromQuery]`, carrying paging, search and filters. Give properties defaults (`Page = 1`, `PageSize = 20`), document each, make optional values nullable (`string? Search`, `int? RegionId`). A non-nullable reference property without a default would make `[ApiController]` answer 400 (CS8618 is an error anyway).
- **Create / update:** the body DTO plus at most identifiers (`UpdateDeaneryAsync(int id, DeaneryDTO input)`). No `createdBy` / `updatedBy` parameters (rule 0.9).
- **Anything else with 4+ scalars:** introduce an Input DTO named for what it carries.
- Paging, search and sort **limits are not clamped in the service** (rule 0.17.3): the page, the page size (1 to `Constant.Paging.MaxPageSize`), the search text and the sort column come from `PagedQueryDTO` and are validated by `PagedQueryDTOValidator` (`CatholicConnect.Core`), which the feature validator includes (rule 0.26); out-of-range values answer 400 (rule 0.20), and the procedure applies the page as given (rule 0.28).
```csharp
public class DeaneryQueryDTO: PagedQueryDTO
{
    /// <summary>Gets or sets the region the deaneries are listed for, or null for all.</summary>
    public string? RegionCode { get; set; }
}
```

### 0.16 `Source/Backend/.editorconfig` is enforced by the build

**Full rule in `references/editorconfig.md`. Read it when the build reports an analyzer or style error, or before changing `Source/Backend/.editorconfig`.**

### 0.17 No private methods and no private limit constants in a service project; shared logic goes to the common projects
Applies to every controller, service, repository, validator, DTO or other class of the **API, Application and Infrastructure** projects of a service.

1. **No private methods.** No `private` (or `private static` / `private async`) method, no local function and no lambda or `Func` / `Action` variable used as a helper. The logic goes inside the public method that needs it, even when it grows. A `#region Private Helper Methods` is never written.
2. **Shared logic is a public common method, not a page-specific helper.** Search first: `CatholicConnect.Unified` (`CommonMethods`, `ConversionHelper`, `HashEncryption`, `AppLogger`, `MailService/`, `Services/`), `CatholicConnect.Persistence` (`IDapperHandler`) and `CatholicConnect.Core` (`BaseController`, extensions, middleware). Use what exists. Only when nothing fits **and** the logic is not specific to one feature, add a public (static or injected) method with full XML docs to the fitting shared class, so the next feature calls the same code. Behaviour shared by all controllers (such as turning a file result into `File(...)`) belongs on `BaseController`. Logic specific to one feature is written in the public method, not extracted: a feature-specific helper is not allowed, private or public.
3. **No private limit or default constants.** A class must not declare a `private const` or `private static readonly` for a paging default or maximum, a search length, a sort-column allow-list or a field length. Field limits are public constants shared by the validator and the entity configuration (rule 0.20); paging limits are rules of the query DTO's validator; a value that is a platform-wide rule is defined once, public, in `CatholicConnect.Unified`; a value that differs per environment is a setting (rule 0.11). The service passes values on as they arrive and does not clamp, truncate or whitelist them. Constants that are not limits (a media type, a sheet name) may be `private const` when only that class uses them.
```csharp
// NO: limits copied into the service
private const int MaxPageSize = 100;
PageSize = Math.Min(query.PageSize, MaxPageSize),

// YES: the validator owns the range, the service passes the value on
PageSize = query.PageSize,
```
4. **Allowed:** `Program` top-level statements; private fields holding injected services or state (`_camelCase`); `[GeneratedRegex]` declared as a partial property (`[GeneratedRegex(@"...")] private static partial Regex Name { get; }`, the class is `partial`); private nested types.
5. **Review check** over the files of the change (must print nothing for a service project):
```powershell
Select-String -Path (Get-ChildItem src/Services -Recurse -Filter *.cs) -Pattern '^\s+private\s+(static\s+|async\s+|partial\s+)*[\w<>\?\.,\[\] ]+\s+\w+\s*(<[^>]*>)?\('
Select-String -Path (Get-ChildItem src -Recurse -Filter *.cs) -Pattern 'Private Helper Methods'
```

### 0.18 Every file save, read or download is rooted at `ApplicationFilePath:Doc_BasePath`
Applies to every feature that stores, reads or hands out a file: templates, exports, uploads, images, attachments.

1. **One common folder `Doc_BasePath` for every app, a portal folder per service set in code** (owner decision 2026-12-02). `ApplicationFilePath:Doc_BasePath` (typed `ApplicationFilePathSetting.DocBasePath`, rule 0.11) is the common document folder, the **same physical path in every service of an environment**, provided by the deployment in each `appsettings.{Environment}.json` file. Each service keeps its files in its own portal folder under it: the host passes its `FilePortalFolder` constant (`CatholicConnect.Unified/Services/FilePortalFolder.cs`) to `services.AddFileHandlerSetup(configuration, FilePortalFolder.X)`, which sets `ApplicationFilePathSetting.PortalFolder` in code (never from configuration), and `FileHandlerService` roots at `{Doc_BasePath}\{PortalFolder}`, refusing a portal folder that is not a single name. There is **no default**: not in code, not in configuration, and never the gateway's `wwwroot`; `FileHandlerService` throws `InvalidOperationException` when the value is empty, so a missing path is found on the first use. Two services never share a portal folder, except the owner-approved exceptions listed in `references/known-deviations.md` ("Shared file folder": Diocese and Parish share `DPCommon`, decision P28; Parish Acutis writes the diocese and parish logos into `DPCommon` and Report reads logos and signatures from it read-only, owner decision 2026-12-02, both deriving it from the common folder with no extra setting); a new exception needs an owner decision recorded there. The location of every file is that root plus a **relative** path. No feature adds its own base path (`UploadPath`, `FileRoot`, ...), no hard-coded drive or folder, no path derived from `wwwroot` or the content root, no second copy of the setting under another key.
2. **The relative path is the feature's own**: a constant layout kept with the feature (`Events/{EventId}/Documents/{file}`) or a relative-path key in the feature's own settings section. Never absolute, never repeating the root.
3. **Reuse.** Saving, moving, reading and deleting go through `IFileHandlerService` (`CatholicConnect.Unified/Services`; registered by `AddFileHandlerSetup(configuration, FilePortalFolder.X)` in every service): `SaveUniqueFileAsync`, `SaveFileWithOriginalNameAsync`, `SaveFileAsAsync`, `ReplaceFileAsync`, `GetFileAsync`, `DeleteFile`, `MoveFile`. It creates folders and rejects any path that would leave the root. Do not write a feature-specific file reader or writer; extend the shared one.
4. **Downloads.** The service returns the bytes inside the result and the controller answers with `File(...)`; the browser never gets a path. A file that does not exist answers 404 (`ErrorCodes.NotFound` plus a message constant); a missing or empty setting is a configuration fault: 500, logged, with the setting name in the message.
5. **A service folder is not a web folder.** Files leave a service only through its authenticated download action (point 4). Never point `Doc_BasePath` at a folder that IIS or any web server serves (the gateway serves no static files), and never expose the folder as a virtual directory: grant dossiers, budgets, bank letters and reports are confidential. Deleting a record does not delete its files by itself: the service that owns the folder removes them (`IFileHandlerService.DeleteFile`) in the same operation, and the go-live reset scripts do not touch these folders (`Source/Database/1.GoLiveScript`).

### 0.19 Data conversion lives in a common converter, written once
Any conversion of a value from one type or form to another: text to number, date, boolean or decimal; date and time formatting and parsing; UTC and time zones; code or phone normalising; bytes to Base64 or to a size text; reading a typed value out of a dictionary or dynamic row.

1. **Never convert inside a feature.** No own parse, format or normalise logic in a controller, service, repository, validator or builder (and, rule 0.17, not as a private method). Call a common converter.
2. **Look first.** `CatholicConnect.Unified/ConversionHelper.cs` (`ToText`, `ToInt16/32/64`, `ToDecimal`, `ToDouble`, `ToFloat`, `ToBoolean`, `ToDateTime`, `ToDateTimeNull`, `ToUtcDate`, `FormatDate`, `FormatDateTime`, `FormatTime`, `FormatDateWithMonth`, `FormatMonthName`, `FormatAge`, `GetWeekOfYear`, `AppendCode`, ...) and `CommonMethods.cs` (`SerializeObject`, `DeserializeObject`, `ToBase64Url`, `FromBase64Url`, `GenerateUniqueFileName`, `GenerateOtp`, `GenerateRandomPassword`, `CalculateAge`, `TrimAllStrings`, ...). Use them with `CultureInfo.InvariantCulture`.
3. **Add a converter only when it is needed, and only in the common place.** "Needed" means no existing method does the job and the same conversion is, or will be, used in more than one place or service. Then:
   - a **general** conversion (text, number, date, boolean) is one `public static` method with full XML docs added to `CatholicConnect.Unified/ConversionHelper.cs`;
   - a conversion for a **distinct type or topic** (money, phone, file size, register number, ...) gets its **own file** in `CatholicConnect.Unified`, written for that topic only with exactly the methods that are needed, the way `HashEncryption.cs` and `CommonMethods.cs` are separate files: `ConversionHelper` is made a `partial` class in the same change and the file is `ConversionHelper.{Topic}.cs` (for example `ConversionHelper.Money.cs`), so every caller still writes `ConversionHelper.ToX(...)`. A topic that is not a conversion at all (hashing, random values, file names) belongs in its own class file, not in `ConversionHelper`;
   - name the method for the conversion (`ToUtcDate`, `NormalizeCode`, `FormatFileSize`), never for the feature; add a method or overload, never change the behaviour of one that other code calls;
   - never create a converter "for later": no method without a caller in the same change.
   Today every conversion that the three layers of the services need already exists, so **no new converter is needed yet** (checked 2026-10-24: no service code converts values inline).
4. **A one-off stays inline** (`value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)`). Copying fields between your own DTO, Result and entity types is mapping, not conversion.
5. **No swallowed failures.** The `To*` methods of `ConversionHelper` are forgiving (an unparsable value becomes 0, false or a default). Never use them to decide whether user input is acceptable: validate with FluentValidation first (rule 0.20), convert afterwards. A new converter returns a nullable or a `TryXxx` result, or throws; it never returns a default on a parse failure without saying so in its comment.
6. **Time:** store and exchange UTC (`ToUtcDate`, ISO text on the wire); deadlines are evaluated on the **server clock**. Money is `decimal` with an explicit currency, never `double`.

### 0.20 FluentValidation: one validator per Input DTO, before the action runs
`AddFluentValidationSetup` (CatholicConnect.Core) adds `FluentValidationFilter`, our own action filter that runs the registered validator of every action argument; an invalid DTO is answered with HTTP 400 and a `ResultArgs` body (`StatusMessage` "Invalid Request.", `Errors[]` of `{field, message}`) **before the controller action runs**.

1. **One validator per DTO**, in `{ApiProject}/Validators/{Feature}/{Dto}Validator.cs`: `public class DeaneryDTOValidator: AbstractValidator<DeaneryDTO>`, auto-registered by `AddValidatorsFromAssembly`. A list endpoint's `{Feature}QueryDTO` has one too (page >= 1, page size in range, search length).
2. **The validator is the server's rule set**: required, length, range, pattern, format (e-mail, phone, code), date range, enum membership, cross-field rules. It never calls the database or another service; rules that need data (name already exists, record in use) are business rules in the service and answer 409 / 422 with a `{S}ErrorCodes` + `{S}Messages` constant.
3. **Limits are public named constants**, shared by the validator and any entity configuration: `public static class DeaneryLimits { public const int NameMaxLength = 100; }` in `{AppProject}/Constants/DeaneryLimits.cs` (the API project sees Application). Limits equal the database column sizes; when a column changes, change the constant; when a field is added, add its constant and rule in the same change. The frontend validator mirrors these values (frontend standards, rule 0.12).
4. **Messages** name the field (`"Name Is Required."`, `"Name Must Be At Most 100 Characters."`) and come from `{S}Messages` constants (rule 0.12), not inline strings.
5. **The server validator is authoritative.** There are no stored procedures to own the limits and formats, so FluentValidation in the API project owns them and the frontend validators mirror them.
```csharp
namespace CatholicConnect.Diocese.API.Validators.Deanery
{
    /// <summary>
    /// FluentValidation validator for DeaneryDTO in the Diocese microservice.
    /// </summary>
    public class DeaneryDTOValidator: AbstractValidator<DeaneryDTO>
    {
        public DeaneryDTOValidator()
        {
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.DeaneryNameRequired).MaximumLength(DeaneryLimits.NameMaxLength).WithMessage(DioceseMessages.DeaneryNameTooLong);
        }
    }
}
```
(`DioceseMessages.DeaneryNameRequired` and `DeaneryLimits` are illustrations of constants you add.)

### 0.21 Authorization: signed in is not the same as allowed
- `[Authorize]` goes on every controller class. Leave it off only for endpoints that must be reachable before sign-in (login, forgot / reset password, token refresh) and say why in the class or action comment. `BaseController` and the skeleton controllers carry **no** `[Authorize]` and no fallback policy today, so an unmarked endpoint is open.
- `[Authorize]` only proves the caller holds a valid token. A mutating service method that must be limited to a role (the roles of the Catholic Connect domain are still to be provided) re-checks the caller's role **on the server**, reading rights fresh from the database rather than trusting a claim, a flag in the request or the frontend permission matrix, and answers `ErrorCodes.Forbidden`.
- Scope by deanery and region is enforced in the query (`Where`), never by the client sending its own scope.
- Every service validates the JWT (`AddAuthenticationSetup`). The Diocese service issues the tokens of diocese users (`JwtTokenGenerator`); which service issues the other portals' tokens is open (backend note, section 7). A role or menu right is re-read from the database on every request, never trusted from the token (the Diocese `FeatureAccessFilter` is the reference).

### 0.22 Swagger text and action names are constants
- Controller: `[ApiExplorerSettings(GroupName = SwaggerModuleDoc.{S})]` (constant in `CatholicConnect.Unified/Constant.cs`).
- `[ActionName(ApiActionName.{S}.{Name})]`, never a string literal. Add `public const string GetDeaneries = nameof(GetDeaneries);` to the service's nested class in `CatholicConnect.Unified/ApiActionName.cs`.
- `[SwaggerOperation(Summary = {S}SwaggerOperationDocs.GetDeaneriesSummary, Description = {S}SwaggerOperationDocs.GetDeaneriesDescription)]` on **every action, no exception**: a `{Action}Summary` (a few words) and `{Action}Description` (one sentence) pair in `{ApiProject}/Constants/{S}SwaggerOperationDocs.cs`. Group them in nested classes per feature once a service has several.
- `[SwaggerTag({S}SwaggerOperationDocs.{Feature}ControllerDescription)]` on **every controller**, under `[ApiExplorerSettings]`: one sentence in the same constants class (`public const string DeaneryControllerDescription = "...";`). It is the text under the controller name on the Swagger and Scalar pages. Write it for the person reading the documentation: what the endpoints are for, not how they are built.
- **Enforced by a test.** `SwaggerDocsInspector.FindMissingDocs(assembly)` (`CatholicConnect.Core`) lists every controller without a group name or tag description and every public action without a non-empty summary and description (an action marked `[NonAction]` or `[ApiExplorerSettings(IgnoreApi = true)]` is skipped). Each service has `API.Tests/Controllers/{S}/{S}ControllerSwaggerDocsTests.cs`, which fails with the missing item named, so adding an action without its `[SwaggerOperation]` breaks `dotnet test`. Do not edit that test to make it pass; add the attribute.

### 0.23 Tests are created in the same change as the code, in the mirrored folder structure (MUST)

**Full rule in `references/testing.md`. MUST be read before writing or changing any test.**

### 0.24 Database changes are numbered scripts in `Source/Database`, written with the code

**Full rule in `references/sql-objects.md`. MUST be read before any table, procedure or script change.**

### 0.25 SQL Server objects: schema, names and ActionId

**Full rule in `references/sql-objects.md`. MUST be read before any table, procedure, function or ActionId change.**

### 0.26 DTOs and Results use inheritance: shared columns once, in a base class
- Columns that two or more Input DTOs, or two or more Result classes, share are declared **once in a base class** and the others inherit it. Never copy a block of properties from one DTO or Result to another.
- **Input** (`{InfraProject}/Models/Input/{Feature}/`): `{Feature}BaseDTO` holds the editable columns every save/update input has; `{Feature}DTO: {Feature}BaseDTO` adds what only the save needs (for example `Id`); `{Feature}QueryDTO` carries the list search and inherits the shared paging columns (`Page`, `PageSize`, `Search`) from one `PagedQueryDTO` that already exists in `CatholicConnect.Unified/Models` (`PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`) together with `PagedResult<T>` (`Items`, `TotalCount`, `PageNumber`, `PageSize`) and the `PagedQueryDTOValidator` in `CatholicConnect.Core`.
- **Output** (`Models/Output/{Feature}/`): `{Feature}BaseResult` holds the columns every output of the feature shows; `{Feature}Result: {Feature}BaseResult` adds the detail columns; a lookup or summary result inherits only the base.
- **Only the columns that are needed.** A DTO or Result inherits from the **narrowest** base that carries the columns it needs and never from one that brings columns it must not expose or does not use. When a base would hand a derived class a column it does not need, split the base into smaller ones (for example a key-only `{Feature}IdDTO`, then `{Feature}BaseDTO: {Feature}IdDTO`) instead of leaving unused columns in place. Audit columns (`CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt`) are never in an Input base (rule 0.9); a Result that shows them inherits them from a small audit base used only by the Results that need it.
- At most three levels. A base used by several services lives in `CatholicConnect.Unified/Models`; a base used by one service stays in that service. No inheritance between services' own DTOs.
- Each property is declared once with its own XML comment; a derived class documents only the properties it adds (rule 0.8, no `<inheritdoc />`).
- Validators follow the same shape (rule 0.20): `{Feature}BaseDTOValidator: AbstractValidator<{Feature}BaseDTO>` holds the shared rules and `{Feature}DTOValidator` calls `Include(new {Feature}BaseDTOValidator())` before its own rules. Dapper maps result columns onto inherited properties like any other.
```csharp
public class DeaneryBaseDTO
{
    /// <summary>Deanery name.</summary>
    public string Name { get; set; } = string.Empty;
}

public class DeaneryDTO: DeaneryBaseDTO
{
    /// <summary>Deanery identifier; 0 when a deanery is being added.</summary>
    public int Id { get; set; }
}

public class DeaneryQueryDTO: PagedQueryDTO
{
    /// <summary>Region the deaneries are listed for, or null for all.</summary>
    public string? RegionCode { get; set; }
}
```

### 0.27 The API writes every message the user sees (the frontend toast shows it unchanged)
The frontend constructs no message (frontend-standards F-11). A toast shows the **page title** (known to the page, for example "Deanery Details") as its title and **`ResultArgs.StatusMessage` exactly as the API sent it** as its message, for example "Saved Successfully." Everything that makes the toast correct is therefore the API's job:
1. **Every outcome sets both `StatusCode` and `StatusMessage` explicitly in the service**: success, no record, duplicate, business-rule failure, forbidden, error. The `ResultArgsHandler` fallback texts are only a safety net: never rely on them for a save, update or delete, and never return an empty or technical message (no exception text, SQL, ids, "null").
2. **Standard wording, reused from `ErrorMessages` in `CatholicConnect.Unified`** (do not re-invent it per service): save `SavedSuccessfully` ("Saved Successfully.") with `ErrorCodes.Created`; update `UpdatedSuccessfully` ("Updated Successfully.") with `ErrorCodes.Success`; delete `DeleteSuccess` ("Deleted Successfully.") with `ErrorCodes.Success`; failures `SaveFailed`, `DeleteFailed`, `Exist`, `NoRecordFound`, `Forbidden`, `UnAuthorized`, `InternalServerError`.
3. **Service-specific text** (a business rule such as "A Deanery With This Name Already Exists.") is a constant in `{S}Messages`, used with `ErrorCodes.Conflict`, `UnprocessableEntity` or `Forbidden`. A message is a complete sentence for the end user: sentence case, ends with a period, same tense and voice as the standard ones, no placeholder left for the UI to fill (the service formats values with `string.Format` before it answers).
4. **Field validation text** comes from the validator (`.WithMessage({S}Messages.X)`), written for the user ("Name Is Required."): the 400 body carries it and the form or toast shows it as sent.
5. **The status code decides the toast type** (2xx success, 4xx warning or error, 5xx error); only the API decides the text.
6. A service test asserts both the `StatusCode` and the exact `StatusMessage` of every outcome (rule 0.23).
7. **Message wording is sentence case** (changed 2026-12-02 after the EventGive test suite, defect D54). Only the first word of each sentence and proper names or acronyms start with a capital letter, and the message ends with a period: "Saved successfully.", "Updated successfully.", "Deleted successfully.", "Failed to save record.", "Name is required.". Headings, labels and titles stay Title Case. Applied so far to the shared `ErrorMessages`/`ValidationMessages`, the `EDCommon` CFR texts and `EventMessages`; the other services keep Title Case in their own catalogs until they are converted. This applies to the shared `ErrorMessages`, to every `{S}Messages` constant and to validator messages. A one-word status text (`Success`, `Failed`) stays as it is; a name or code inside a message keeps its own spelling.

### 0.28 Queries are fast by design: optimise every query and procedure, page every list on the server (MUST)

**Full rule in `references/sql-objects.md`. MUST be read before any list, query or procedure is written.**

## 1. WHERE EACH FILE GOES

| Layer | Project | Folder / file |
|---|---|---|
| Controller | `{ApiProject}` | `Controllers/{Feature}/{Feature}Controller.cs` |
| Validator | `{ApiProject}` | `Validators/{Feature}/{Dto}Validator.cs` |
| Swagger text | `{ApiProject}` | `Constants/{S}SwaggerOperationDocs.cs` |
| DI | `{ApiProject}` | `ServiceExtension.cs` -> `AddDIServicesSetup()` |
| Service contract | `{AppProject}` | `Contracts/{Feature}/I{Feature}Service.cs` |
| Service | `{AppProject}` | `Services/{Feature}/{Feature}Service.cs` |
| Message catalog | `{AppProject}` | `Constants/{S}MessageCatalog.cs` (or `{Feature}MessageCatalog.cs`) |
| Field limits | `{AppProject}` | `Constants/{Feature}Limits.cs` |
| Repository interface | `{InfraProject}` | `Interfaces/{Feature}/I{Feature}Repository.cs` |
| Repository | `{InfraProject}` | `Repositories/{Feature}/{Feature}Repository.cs` |
| Input DTO / query DTO | `{InfraProject}` | `Models/Input/{Feature}/{Feature}DTO.cs`, `{Feature}QueryDTO.cs` |
| Output model | `{InfraProject}` | `Models/Output/{Feature}/{Feature}Result.cs` |
| Raw SQL (T-SQL text) | `{InfraProject}` | `QueryText.cs` (`const string`, one per query, `{Feature}{Purpose}`) |
| Stored procedure names | `{InfraProject}` | `StoredProcedure.cs` (`const string`, schema-qualified `{Schema}.usp_{Feature}_Manage`, rule 0.25) |
| SQL parameter names | `{InfraProject}` | `Params.cs` (nested static classes: `Params.Common` for shared parameters, `Params.{Controller}` per controller; `const string`, with the leading `@`) |
| Global usings | each project | `GlobalUsings.cs` |
| Action names | `CatholicConnect.Unified` | `ApiActionName.cs` (nested class per service) |
| Swagger / log name | `CatholicConnect.Unified` | `Constant.cs` (`SwaggerModuleDoc.{S}`, `LogName.{S}`) |
| Tests | `tests/Services/{S}` | `CatholicConnect.{S}.API.Tests` (`Controllers/{Feature}/`, `Validators/{Feature}/`), `CatholicConnect.{S}.Application.Tests` (`Services/{Feature}/`), created with the code (rule 0.23) |
| SQL script | `Source/Database` (not a backend project) | `2.Script/{NNN}_{Schema}_{Topic}.sql` where `{Schema}` is `dbo` or the owning service (tables, views, functions, procedures, seed rows), numbered across the whole database, idempotent, never edited once applied; one-time go-live scripts in `1.GoLiveScript/` (rules 0.24, 0.25) |

URL shape: `api/v1/{Controller}/{Action}`, through the gateway `http://localhost:5080/{kebab}/api/v1/{Controller}/{Action}` (for example `GET /diocese/api/v1/Deanery/GetDeaneries`). Parameters that are not complex types bind from the **query string**; there are no `{id}` route segments.

Request flow:
```
Client -> Gateway -> {S} API
  -> FluentValidation   (400 with field errors before the action)
  -> Controller         (HTTP only, one-line return)
    -> Service          (try/catch, ResultArgs, AppLogger, business rules)
      -> Repository     (IDapperHandler: stored procedure or QueryText, Result DTOs)
        -> SQL Server
```

---

## 2. NAMING

Feature: Deanery | Service: Diocese

| Piece | Name |
|---|---|
| Controller | `DeaneryController` |
| Validator | `DeaneryDTOValidator`, `DeaneryQueryDTOValidator` |
| Service contract / class | `IDeaneryService` / `DeaneryService` |
| Repository interface / class | `IDeaneryRepository` / `DeaneryRepository` |
| Input DTO / query DTO | `DeaneryDTO` / `DeaneryQueryDTO` |
| Output | `DeaneryResult` |
| Limits | `DeaneryLimits` |
| Action constant | `ApiActionName.Diocese.GetDeaneries` |
| Query constant | `QueryText.DeaneryCountByName` |
| Procedure constant / procedure | `StoredProcedure.DeaneryManage` / `Diocese.usp_Deanery_Manage` |
| Message catalog | `DioceseErrorCodes`, `DioceseMessages`, `DioceseLogMessages` (one catalog per service) |
| Log constant | `DioceseLogMessages.FetchDeaneriesFailed` |

Method names = **Verb + Feature + Async**: GET `GetDeaneryListAsync` / `GetDeaneryByIdAsync`; POST `AddDeaneryAsync` / `SaveDeaneryAsync`; PUT `UpdateDeaneryAsync`; DELETE `DeleteDeaneryAsync`. Controller action names match the `ApiActionName` constants (`GetDeaneries`, `SaveDeanery`, `DeleteDeanery`). A type named exactly like a service or feature (`Parish`, `Event`, `Donor`) is hidden by that service's namespace inside its own code: give row and helper types a more specific name (`ParishRegister`) or qualify them.

---

## 3. CHECKLIST (DO IN THIS ORDER)

1. `CatholicConnect.Unified/ApiActionName.cs` - action constants of the service.
2. `{AppProject}/Constants/{S}MessageCatalog.cs` - `{S}ErrorCodes`, `{S}Messages`, `{S}LogMessages` entries; `{Feature}Limits.cs` for field limits.
3. `{InfraProject}/StoredProcedure.cs`, `Params.cs` and (only if a statement is not a procedure) `QueryText.cs` - the constants the repository will use.
4. `{InfraProject}/Models/Output/{Feature}/{Feature}Result.cs` - typed result.
5. `{InfraProject}/Models/Input/{Feature}/{Feature}DTO.cs` and `{Feature}QueryDTO.cs` (rule 0.15).
6. `I{Feature}Repository` then `{Feature}Repository` - Dapper through `IDapperHandler`; inject `UserContextData` when the table has audit columns (rule 0.9).
7. `I{Feature}Service` then `{Feature}Service` - full XML comments, try/catch + `AppLogger` + `ResultArgs`.
8. `{ApiProject}/Validators/{Feature}/{Dto}Validator.cs` (rule 0.20).
9. `{ApiProject}/Constants/{S}SwaggerOperationDocs.cs` - summary / description pair per action and the controller description (rule 0.22).
10. `{Feature}Controller` - `[Authorize]`, one-line return, one-line signature (rules 0.3, 0.14, 0.21, 0.22).
11. `ServiceExtension.cs` - `AddScoped` repository and service pair under the matching comment group.
12. `GlobalUsings.cs` - global usings for the new namespaces (in all three projects).
13. If the feature adds a table, column, procedure or seed row: the numbered script in `Source/Database/2.Script/` first (rule 0.24, `Source/Database/README.md`), applied to the development database from SQL Server Management Studio, with the schema (`dbo` or the owning service), object names and `@ActionId` of rule 0.25; then the constants in `StoredProcedure.cs` / `Params.cs`. A table that must be emptied at go-live is added to the registry of the script in `Source/Database/1.GoLiveScript/`.
14. **Tests in the same change** (rule 0.23): a test file for every new controller, action, service class, service method and validator, in the mirrored folder of the matching test project (section 17). Do not hand the change over without them.
15. Check: SQL objects in `dbo` or the owning service schema, named per rule 0.25, with `@ActionId` taken from `DefaultNumber` (0.25), primary constructors on one line (0.2), signatures on one line (0.14), no method with more than 3 parameters (0.15), no `createdBy` / `updatedBy` arguments (0.9), no inline log or error text (0.12), no bare status numbers (0.13), no private method or private limit constant (0.17), files only under `Doc_BasePath` (0.18), conversions only through common converters (0.19), a validator for every DTO (0.20), `[Authorize]` and server-side role checks (0.21), constants for action names and Swagger text (0.22), regions by verb only where used (0.7), XML comments on every member with no `<inheritdoc />` (0.8), shared columns in a base DTO / Result (0.26), explicit `StatusCode` + `StatusMessage` from the catalog on every outcome (0.27), queries optimised and lists paged on the server (0.28), no file-level `using` (0.10).
16. `dotnet build CatholicConnect.slnx --no-incremental` (0 errors, 0 warnings), `dotnet test`, then call the endpoint through the gateway. If a convention changed, update this file; if a service layout changed, update `microservice-scaffold`. **Update the architecture notes in both places** (`.claude/architecture/README.md`, "Updating together"): the service's own notes (`.claude/architecture/{S}/endpoints.md` endpoint table; `{S}/objects.md` (or `{S}/database.md` section 2 where the service has none) for a script, table or procedure) **and** the Platform index (`.claude/architecture/Platform/service-index.md` endpoint count; `Platform/schema-index.md`; ports in 1.2 and 1.4). A change to shared code (`CatholicConnect.Core`, `Unified`, `Persistence`, the gateway) goes in the Platform note and in every service note that restates it. An endpoint, a `[FeatureAccess]`, a Swagger text or a message constant of the Diocese or Parish API also updates the AI knowledge catalog and its drift snapshot (`Doc/Backend/AIKnowledgeExtractor.md`, "Keeping the catalog current").

---

## 4 to 15 and 18. Code templates (constants, DTOs, repository, service, controller, validators, DI, usings, ResultArgs, XML comments, same pattern for services)

**Moved to `references/templates.md` (same numbering, 4 to 15 and 18). Read the sections you need when you write a new feature from scratch; for a change in an existing feature, mirror the nearest existing feature instead.**

## 16. WHAT EACH LAYER MUST NOT DO

**Controller**
- Do not: try/catch, logging, `IDapperHandler`, `QueryText`, `StoredProcedure`, `Params`, business rules.
- Do not: split the action into `var result` + `return`; wrap the signature or an attribute over several lines; declare more than 3 action parameters (rules 0.3, 0.14, 0.15).
- Do not: hard-code an action name, Swagger text or route string (rule 0.22); read `UserContextData` to pass the user down (rule 0.9).
- Do not: leave the class without `[Authorize]` unless it is a documented anonymous endpoint (rule 0.21).
- Do not: dereference an action parameter without `ArgumentNullException.ThrowIfNull` (rule 0.16).
- Do not: declare a private method or a `#region Private Helper Methods` (rule 0.17).

**Validator**
- Do not: call the database or another service; hold a business rule that needs data (rule 0.20).
- Do not: write a message or a limit inline (rules 0.12, 0.20).

**Service**
- Do not: touch `IDapperHandler`, `QueryText`, `StoredProcedure` or `Params`.
- Do not: skip XML comments on a public method; mix entities into results.
- Do not: wrap the primary constructor or a signature, or take more than 3 parameters (rules 0.2, 0.14, 0.15).
- Do not: take `createdBy` / `updatedBy` arguments, or return a raw exception message to the client (rules 0.9, 0.12).
- Do not: dereference a reference argument before a null check or `ThrowIfNull`; use `var` for a built-in type (rule 0.16).
- Do not: declare a private method, a page-specific helper or a private paging / limit constant; clamp, truncate or whitelist page, page size, search or sort (rule 0.17).
- Do not: read, save or hand out a file from any root other than `Doc_BasePath` plus a relative path, or write a feature-specific file reader or writer (rule 0.18).
- Do not: write a feature-specific parse, format, time-zone or normalise routine; use a forgiving `To*` converter to judge user input (rule 0.19).
- Do not: trust a client-sent role, scope or flag; skip the server-side role check on a restricted mutation (rule 0.21).
- Do not: leave a status code to the verb default: set `StatusCode` explicitly (section 9).

**Repository**
- Do not: try/catch, `ResultArgs`, `AppLogger`, HTTP types.
- Do not: return anything but Result DTOs; return `dynamic` (rule 0.5); write SQL text, a procedure name or a parameter name inline (rule 0.4).
- Do not: build SQL by concatenating strings; use `SELECT *`; put SQL text anywhere but `QueryText.cs` (rule 0.4).
- Do not: take `CreatedBy` / `UpdatedBy` from the client, an Input DTO or a method argument; pass both kinds on one save (rule 0.9).
- Do not: write an inline log or error string, or read appsettings key by key (rules 0.11, 0.12).
- Do not: declare a private method (a private query-builder included) or a private paging / limit constant (rule 0.17).
- Do not: use `/// <inheritdoc />` anywhere, or leave a method without its own full comment (rule 0.8).
- Do not: put a table, column or procedure definition in a backend project (rule 0.24).

---

## 17. TESTS

**Full rule in `references/testing.md`. Read it with 0.23 when writing tests.**

## 19. DECISIONS OF THIS SOLUTION (these win over any other habit)

| Topic | Decision |
|---|---|
| Data access | Dapper only (`IDapperHandler`, `CatholicConnect.Persistence`) on SQL Server: stored procedures named in `StoredProcedure.cs`, parameter names in `Params.cs`, raw T-SQL only in `QueryText.cs`; the action of a procedure is selected by `@ActionId` taken from `DefaultNumber`; no Entity Framework, no DbContext, no entities (rules 0.4, 0.25) |
| SQL object schema and names | `dbo` for objects common to all services, otherwise the schema named after the owning service (`ParishAcutis`, `Diocese`, `Parish`, `Event`, `Donor`, `Congregation`, `Report`, `Seminary`, `AIAssistant`, `JobPortal`; the `EventAcutis` schema exists from script 001 and has no service now); procedures `{Schema}.usp_{Feature}_Manage` or `{Schema}.usp_{Feature}_{Purpose}`; tables, views, functions and constraints as in rule 0.25 |
| Database | SQL Server (managed with SQL Server Management Studio), one database `CatholicConnect` shared by all services plus `CatholicConnect_AuditLog`; all SQL in `Source/Database/` with two main folders, `1.GoLiveScript/` and `2.Script/` (rule 0.24), plus the own-numbered `Optionccom_ed/` (Donor) and `AIAssistant/` (AI Integration, run after `2.Script/`) folders |
| Result envelope | `ResultArgs` in `CatholicConnect.Unified`; one `{S}MessageCatalog.cs` per service (`{S}ErrorCodes`, `{S}Messages`, `{S}LogMessages`); `CatholicConnect.Unified/MessageCatalog.cs` only for code used by all services (rule 0.12); the API writes every user-visible message and the frontend shows it unchanged in a toast titled with the page name (rule 0.27) |
| DTO shape | base DTO / Result classes hold shared columns once and derived classes inherit the narrowest base that has the columns they need (rule 0.26); every list query inherits `PagedQueryDTO` and answers `PagedResult<T>` |
| Query performance | every list is paged, sorted and searched on the server in SQL with the total count in the same call; SARGable predicates, typed parameters, set-based code, indexes created with the table, execution plan checked on realistic volume before a procedure is done (rule 0.28) |
| Names | `{S}.Application`, `Contracts/`, `Services/`, `Repositories/`, `GlobalUsings.cs`, feature folders; **project name, folder and namespace are the same and carry no `Service`** (`CatholicConnect.Diocese.Application`, not `...DioceseService.Application`) |
| Shared projects | `CatholicConnect.Core`, `CatholicConnect.Unified`, `CatholicConnect.Persistence`, and the group libraries `CatholicConnect.DPCommon` (Diocese, Parish, Congregation) and `CatholicConnect.EDCommon` (Event, Donor; **since 2026-11-26 the ParishAcutis Application project also references `EDCommon.Application`, only for the CFR sync of the Donor / Event organisations (ParishAcutis phase 11), registering the CFR services itself instead of `AddEDCommonSetup()`; this rule is not yet updated to allow or limit that: open item, `Platform/backend` section 7 item 18**) under `src/Shared/Common/`: Application and Infrastructure projects only, compiled into the hosts and registered through DI (`AddDPCommonSetup()`, `AddEDCommonSetup()`), never run on their own; the SQL schema of their objects is an open item (`Platform/database` section 5) |
| Ports | gateway 5080, services 5081 to 5090 (next free 5091) |
| File header | none: a file starts with `namespace` (rule 0.1) |
| Validation | **FluentValidation in the API project is authoritative** (rule 0.20); the frontend mirrors it |
| Current user | `UserContextData` (`CatholicConnect.Unified/Models`), filled once per request from the validated JWT claims in `CatholicConnect.Core`, added with the first feature that needs the user (rule 0.9) |
| `inheritdoc` | **forbidden everywhere**: every member, including an implementation of an interface member, has its own full XML comment (rule 0.8) |
| Swagger text | `[SwaggerTag]` on each controller and `[SwaggerOperation]` on each action, constants in `{S}SwaggerOperationDocs.cs`; a test per service fails when one is missing (rule 0.22) |
| Private methods | forbidden in the API / Application / Infrastructure projects of a service; shared and gateway code is listed in section 20 (rule 0.17) |
| Files | `Doc_BasePath` is **one common physical folder, the same in every service of an environment**, provided by the deployment; each service's files live in its portal folder under it, set in code (`AddFileHandlerSetup(configuration, FilePortalFolder.X)`); no default, never the gateway's `wwwroot`; the gateway serves no files (rule 0.18) |
| Conversions | general ones in `ConversionHelper.cs`, a distinct type or topic in its own file `ConversionHelper.{Topic}.cs`, only when needed (rule 0.19) |
| Tests | written in the same change, in mirrored folders (rule 0.23) |
| Roles | not decided yet: the roles of the Catholic Connect domain are to be provided; authorization is not designed (rule 0.21) |
| Passwords | **encrypted and checked in SQL Server, never hashed in C#** (owner decision 2026-11-10: administrators must be able to read a password). The repository passes the typed password (`DbType.String`, `size: AuthenticationLimits.PasswordMaxLength`) to the procedure; the procedure encrypts it with `dbo.usp_Password_Encrypt` into `dbo.UserDetails.PasswordEncrypted` and checks it with `dbo.fn_PasswordMatches`, returning only a flag (`PasswordMatches`) or the rows changed. No password, encrypted or not, is in any Result. `HashEncryption.HashPassword` / `VerifyPassword` are not used for user passwords (`Source/Database/README.md` rules 9 to 11) |

---

## 20. KNOWN DEVIATIONS IN EXISTING CODE (do not copy these)

**Full rule in `references/known-deviations.md`. Read it before copying an existing feature, so a known defect is not copied.**
