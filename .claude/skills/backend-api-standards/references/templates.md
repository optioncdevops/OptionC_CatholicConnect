# Code templates for a feature (sections 4 to 15 and 18)

Moved out of `SKILL.md` of the `backend-api-standards` skill on 2026-11-17 so that `SKILL.md` stays short. The text and the section numbers are unchanged, so every document that cites a section number still points to the right text. The `SKILL.md` stub of each section says when to read this file.

## 4. SUPPORTING CONSTANTS (WRITE THESE FIRST)

### 4.1 Action names - `CatholicConnect.Unified/ApiActionName.cs`
One nested static class per service already exists (empty). Add constants as endpoints are built:
```csharp
public static class Diocese
{
    public const string GetDeaneries = nameof(GetDeaneries);
    public const string SaveDeanery = nameof(SaveDeanery);
    public const string DeleteDeanery = nameof(DeleteDeanery);
}
```
API projects see them through `global using CatholicConnect.Unified;`, so a controller writes `ApiActionName.Diocese.GetDeaneries`.

### 4.2 SQL Server constants - `{InfraProject}/Params.cs`, `StoredProcedure.cs`, `QueryText.cs`
Three static classes of `const string`, each with an XML doc per constant:
```csharp
// Params.cs: the parameter names, with the leading @, in nested classes (Common = shared, one class per controller)
public static class Params
{
    public static class Common
    {
        /// <summary>The action the procedure performs (a DefaultNumber member).</summary>
        public const string ActionId = "@ActionId";
    }

    public static class Deanery
    {
        /// <summary>Region code filter.</summary>
        public const string RegionCode = "@RegionCode";
    }
}

// StoredProcedure.cs: schema-qualified procedure names (rule 0.25)
/// <summary>Deanery operations, selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list). Parameters: @ActionId, @RegionCode.</summary>
public const string DeaneryManage = "Diocese.usp_Deanery_Manage";

// QueryText.cs: T-SQL text, only when a statement is not a procedure
/// <summary>Number of deaneries with a given name. Parameters: @Name.</summary>
public const string DeaneryCountByName = "SELECT COUNT(1) FROM Diocese.Deanery WHERE Name = @Name";
```
T-SQL syntax, `@name` parameters only, explicit columns (never `SELECT *`), one constant per query or procedure named `{Feature}{Purpose}`. Schema, table and procedure names are illustrative.

### 4.3 Message catalog - `{AppProject}/Constants/{S}MessageCatalog.cs`
```csharp
public static class DioceseErrorCodes
{
    // Empty until needed: see the note below the example.
}

public static class DioceseMessages
{
    public const string DeaneryNameExists = "A Deanery With This Name Already Exists.";
}

public static class DioceseLogMessages
{
    public const string FetchDeaneriesFailed = "Error while fetching deaneries";
    public const string DeaneryNotFound = "Deanery {Id} was not found";
}
```
Prefer the shared `ErrorCodes` (a duplicate name is `ErrorCodes.Conflict` with `DioceseMessages.DeaneryNameExists` as the `StatusMessage`), because a code `BaseController` does not map answers HTTP 400 (section 14). Add a service-specific numeric code to `{S}ErrorCodes` only when the frontend must tell two outcomes apart that share one HTTP status, keep it unique within the service, and add it to the status table of `.claude/architecture/Platform/backend.md` if it needs its own mapping.

---


## 5. INPUT / OUTPUT DTOs

DTOs live in the Infrastructure project, not in the API host or the Application project. Input: `{InfraProject}/Models/Input/{Feature}/{Feature}DTO.cs`, namespace `CatholicConnect.{S}.Infrastructure.Models.Input.{Feature}`. Output: `{InfraProject}/Models/Output/{Feature}/{Feature}Result.cs`, namespace `...Models.Output.{Feature}`. The file name is the feature plus `DTO` or `Result`; the class has the same name. A new feature adds `global using ...Models.Input.{Feature};` / `...Models.Output.{Feature};` to the `GlobalUsings.cs` of the API, Application and Infrastructure projects together with its first model file. XML comments on the class and every property; use `System.Text.Json.Serialization.JsonPropertyName` only when the JSON name must differ.

```csharp
namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Deanery
{
    /// <summary>
    /// Output model for one deanery row, mapped by Dapper from the columns the Deanery procedure returns.
    /// </summary>
    public class DeaneryResult
    {
        /// <summary>
        /// Gets or sets the deanery identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the deanery name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }
}
```
```csharp
namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Deanery
{
    /// <summary>
    /// Input DTO used to add or update a deanery.
    /// Bound from the controller request body and passed to the service and repository.
    /// </summary>
    public class DeaneryDTO
    {
        /// <summary>
        /// Gets or sets the deanery name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }
}
```
Never add audit columns (`CreatedBy`, `UpdatedBy`, timestamps), the user's role or scope, or a server-generated id or register number to an Input DTO (rules 0.9, 0.21).

---


## 6. REPOSITORY INTERFACE

File: `{InfraProject}/Interfaces/{Feature}/I{Feature}Repository.cs`. XML comments on the interface and every method; verb regions (rule 0.7); return `List<{Feature}Result>`, `{Feature}Result?`, `int` or `bool`.

```csharp
namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Deanery
{
    /// <summary>
    /// Repository interface for Deanery database operations in the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls and queries used by DeaneryService.
    /// </summary>
    public interface IDeaneryRepository
    {
        #region GET Methods

        /// <summary>
        /// Retrieves a page of deaneries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fetch the deaneries for the list screen.
        /// Request Flow: IDeaneryService -> IDeaneryRepository.GetDeaneryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Applies the search text, sort and paging as given; the procedure returns one page and the total count.
        /// Repository Interaction: Runs StoredProcedure.DeaneryManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.
        /// Response Details: A PagedResult holding the DeaneryResult rows of the page and the total count.
        /// </remarks>
        /// <param name="query">Paging and search values.</param>
        /// <returns>The deaneries of the requested page and the total count.</returns>
        Task<PagedResult<DeaneryResult>> GetDeaneryListAsync(DeaneryQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a new deanery.
        /// </summary>
        /// <remarks>
        /// Purpose: Add a deanery.
        /// Request Flow: IDeaneryService -> IDeaneryRepository.AddDeaneryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Stamps the creator from UserContextData and saves once.
        /// Repository Interaction: Runs StoredProcedure.DeaneryManage with ActionId DefaultNumber.One (insert) through IDapperHandler.
        /// Response Details: The new deanery identifier.
        /// </remarks>
        /// <param name="input">Input DTO with the deanery values.</param>
        /// <returns>The identifier of the new deanery.</returns>
        Task<int> AddDeaneryAsync(DeaneryDTO input);

        #endregion POST Methods
    }
}
```

---


## 7. REPOSITORY IMPLEMENTATION

File: `{InfraProject}/Repositories/{Feature}/{Feature}Repository.cs`.

Rules:
- Primary constructor on ONE line; inject `IDapperHandler` (and `UserContextData` when the table has audit columns, rule 0.9).
- Reads and writes: a stored procedure from `StoredProcedure.cs` with `CommandType.StoredProcedure`, parameters built from the `Params.Common` and `Params.{Controller}` constants (`DynamicParameters`); SQL text only from `QueryText.cs`. Add `System.Data` and `Dapper` (for `DbType` / `DynamicParameters`) and `CatholicConnect.Unified.Enums` (for `DefaultNumber`) to the Infrastructure `GlobalUsings.cs` when a repository needs them.
- No try/catch, no `ResultArgs`, no `AppLogger`, no HTTP types.
- First statement of a method that dereferences a reference argument: `ArgumentNullException.ThrowIfNull(argument);` (CA1062).
- Built-in result types are written out: `int id = ...`, not `var id = ...` (IDE0008).
- Paging and ordering exactly as given by the query DTO (rule 0.17.3).

| Result | Call |
|---|---|
| List | `QueryAsync<T>` |
| One row | `QueryFirstOrDefaultAsync<T>` |
| Single scalar | `ExecuteScalarAsync<T>` |
| Insert / update / delete | `ExecuteAsync` (rows affected) or `ExecuteScalarAsync<int>` (new id returned by the procedure) |

```csharp
namespace CatholicConnect.Diocese.Infrastructure.Repositories.Deanery
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDeaneryRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls stored procedures through IDapperHandler; only DeaneryResult rows leave this layer.
    /// </summary>
    public class DeaneryRepository(IDapperHandler dapperHandler, UserContextData userContext): IDeaneryRepository
    {
        #region GET Methods

        /// <summary>
        /// Retrieves a page of deaneries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fetch the deaneries for the list screen.
        /// Request Flow: IDeaneryService -> IDeaneryRepository.GetDeaneryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the search text, sort and paging values as given; reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DeaneryManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.
        /// Response Details: A PagedResult holding the DeaneryResult rows of the page and the total count.
        /// </remarks>
        /// <param name="query">Paging and search values.</param>
        /// <returns>The deaneries of the requested page and the total count.</returns>
        public async Task<PagedResult<DeaneryResult>> GetDeaneryListAsync(DeaneryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            PagedResult<DeaneryResult> page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DeaneryManage, parameters, async grid => new PagedResult<DeaneryResult>
            {
                Items = (await grid.ReadAsync<DeaneryResult>()).ToList(),
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a new deanery.
        /// </summary>
        /// <remarks>
        /// Purpose: Add a deanery.
        /// Request Flow: IDeaneryService -> IDeaneryRepository.AddDeaneryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Stamps the creator from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.DeaneryManage with ActionId DefaultNumber.One (insert) through IDapperHandler.
        /// Response Details: The new deanery identifier.
        /// </remarks>
        /// <param name="input">Input DTO with the deanery values.</param>
        /// <returns>The identifier of the new deanery.</returns>
        public async Task<int> AddDeaneryAsync(DeaneryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Deanery.Name, input.Name, DbType.String);
            parameters.Add(Params.Deanery.CreatedBy, userContext.UserId, DbType.Int32);
            int id = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.DeaneryManage, parameters, CommandType.StoredProcedure);
            return id;
        }

        #endregion POST Methods
    }
}
```
(`Deanery`, the procedure names and `CreatedBy` are illustrations: the real table, procedures and constants come from the database scripts; `UserContextData` exists (`CatholicConnect.Unified.Models`, add that namespace to the project's `GlobalUsings.cs`), its per-request filling is added with the first feature that needs it (rule 0.9). Every member carries its own full comment, never `<inheritdoc />` (rule 0.8).)

---


## 8. SERVICE CONTRACT

File: `{AppProject}/Contracts/{Feature}/I{Feature}Service.cs`. Return `Task<ResultArgs>` (or `Task<ResultArgs<T>>` for a typed payload). XML comments on the interface and every method with the section 15 template; verb regions (rule 0.7).

```csharp
namespace CatholicConnect.Diocese.Application.Contracts.Deanery
{
    /// <summary>
    /// Service contract for Deanery operations in the Diocese microservice.
    /// Acts as the business-logic layer between DeaneryController and IDeaneryRepository.
    /// Responsibility:
    /// - Declares the methods that fetch and add deaneries and wrap every outcome in ResultArgs.
    /// </summary>
    public interface IDeaneryService
    {
        #region GET Methods

        /// <summary>
        /// Retrieves a page of deaneries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fetch the deaneries for the list screen.
        /// Request Flow: DeaneryController -> IDeaneryService.GetDeaneryListAsync() -> IDeaneryRepository.GetDeaneryListAsync().
        /// Validation Details: None; the query DTO validator already ran.
        /// Business Logic: Wraps the list in ResultArgs; an empty list is a normal answer.
        /// Repository Interaction: Calls IDeaneryRepository.GetDeaneryListAsync().
        /// Response Details: ResultArgs holding a list of DeaneryResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging and search values.</param>
        /// <returns>ResultArgs containing the deaneries.</returns>
        Task<ResultArgs> GetDeaneryListAsync(DeaneryQueryDTO query);

        #endregion GET Methods
    }
}
```

---


## 9. SERVICE IMPLEMENTATION (ONLY layer with try/catch + AppLogger)

File: `{AppProject}/Services/{Feature}/{Feature}Service.cs`.

Rules:
- Primary constructor on ONE line: inject `I{Feature}Repository` and `ILogger<{Feature}Service>` (and `IOptions<T>`, `ISmtpMailService`, `IFileHandlerService` when used).
- Start with `var result = new ResultArgs();` (after an `ArgumentNullException.ThrowIfNull(argument);` for each reference argument the method dereferences).
- try/catch around repository calls. On exception: `AppLogger.LogError(logger, ex, {S}LogMessages.X, args)` then `result.StatusCode = ErrorCodes.InternalServerError; result.StatusMessage = ErrorMessages.InternalServerError;` Never return the exception text.
- A **list** returns the possibly empty list: `result.ResultData = data;`. A **get by id** answers `ErrorCodes.NoRecordFound` + `ErrorMessages.NoRecordFound` when the repository returns null, and `ErrorCodes.BadRequest` + `ErrorMessages.BadRequest` for an invalid id.
- **Set the status explicitly.** `ResultArgs.StatusCode` defaults to 200, so `ResultArgsHandler` does not derive Created or NoRecordFound from the verb: a successful insert sets `ErrorCodes.Created` (201), a failed delete sets the specific code.
- Business rules that need data (duplicate name, record in use, deadline, capacity) are decided here, answered with 409 / 422 / 403 and a catalog message. These rules are authoritative on the server; any frontend copy is only a preview.
- No data access outside the repository (no `IDapperHandler`).
- XML comments with the section 15 template on every public method; never `<inheritdoc />` (rule 0.8).

```csharp
namespace CatholicConnect.Diocese.Application.Services.Deanery
{
    /// <summary>
    /// Business-logic implementation of IDeaneryService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, the validation of business rules and the logging of failures.
    /// </summary>
    public class DeaneryService(IDeaneryRepository repository, ILogger<DeaneryService> logger): IDeaneryService
    {
        #region GET Methods

        /// <summary>
        /// Retrieves a page of deaneries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fetch the deaneries for the list screen.
        /// Request Flow: DeaneryController -> IDeaneryService.GetDeaneryListAsync() -> IDeaneryRepository.GetDeaneryListAsync().
        /// Validation Details: None; the query DTO validator already ran.
        /// Business Logic: Wraps the list in ResultArgs; an empty list is a normal answer.
        /// Repository Interaction: Calls IDeaneryRepository.GetDeaneryListAsync().
        /// Response Details: ResultArgs with the list of DeaneryResult and the message "Data Retrieved Successfully.", or InternalServerError with the failure logged.
        /// </remarks>
        /// <param name="query">Paging and search values.</param>
        /// <returns>ResultArgs containing the deaneries.</returns>
        public async Task<ResultArgs> GetDeaneryListAsync(DeaneryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                PagedResult<DeaneryResult> data = await repository.GetDeaneryListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = data;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.FetchDeaneriesFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a deanery.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a new deanery from the form.
        /// Request Flow: DeaneryController -> IDeaneryService.AddDeaneryAsync() -> IDeaneryRepository.AddDeaneryAsync().
        /// Validation Details: None; the DTO validator already ran.
        /// Business Logic: Answers Created with the message "Saved Successfully." and the new identifier.
        /// Repository Interaction: Calls IDeaneryRepository.AddDeaneryAsync().
        /// Response Details: ResultArgs with the new identifier, or InternalServerError with the failure logged.
        /// </remarks>
        /// <param name="input">Input DTO with the deanery values.</param>
        /// <returns>ResultArgs containing the new identifier.</returns>
        public async Task<ResultArgs> AddDeaneryAsync(DeaneryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int id = await repository.AddDeaneryAsync(input);
                result.StatusCode = ErrorCodes.Created;
                result.StatusMessage = ErrorMessages.SavedSuccessfully;
                result.ResultData = id;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.AddDeaneryFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
```

---


## 10. CONTROLLER (HTTP only, one-line return)

File: `{ApiProject}/Controllers/{Feature}/{Feature}Controller.cs`.

Rules:
- Inherit `BaseController` (route `api/v1/[controller]/[action]`, `[ApiController]`, JSON content type and default responses are already set).
- Primary constructor on ONE line, inject `I{Feature}Service`.
- `[Authorize]` on the class (rule 0.21); `[ApiExplorerSettings(GroupName = SwaggerModuleDoc.{S})]` and `[SwaggerTag({S}SwaggerOperationDocs.{Feature}ControllerDescription)]` (rule 0.22).
- `[ActionName(ApiActionName.{S}.{Name})]` and `[SwaggerOperation(Summary = ..., Description = ...)]` (rule 0.22), never raw strings.
- Action body is ONE line; the signature is one line (rule 0.14) and takes at most 3 parameters (rule 0.15): a list endpoint binds one `[FromQuery] {Feature}QueryDTO query`.
- `HttpGet` -> `APIHttpType.HttpGet`, `HttpPost` -> `HttpPost`, `HttpPut` -> `HttpPut`, `HttpDelete` -> `HttpDelete`. `[FromBody]` for the Input DTO on POST / PUT.
- No try/catch, no logging, no data access, no business rule.
- XML comments on the class and every action, including `<response>` tags.
- The skeleton `GlobalUsings.cs` already has `Swashbuckle.AspNetCore.Annotations` and the service's `Constants` namespace (the controller tag uses them); the first time a controller uses `[Authorize]`, add `global using Microsoft.AspNetCore.Authorization;`.

```csharp
namespace CatholicConnect.Diocese.API.Controllers.Deanery
{
    /// <summary>
    /// API controller for viewing and managing deaneries in the Diocese microservice.
    /// Service Responsibility:
    /// - IDeaneryService applies business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(UserSwaggerOperationDocs.DeaneryControllerDescription)]
    public class DeaneryController(IDeaneryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Retrieves a page of deaneries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fetch the deaneries for the list screen.
        /// Request Flow: Client API GET -> DeaneryController.GetDeaneries() -> IDeaneryService.GetDeaneryListAsync() -> Database.
        /// Validation Details: DeaneryQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDeaneryService.GetDeaneryListAsync().
        /// Response Details: Standard ResultArgs holding a list of DeaneryResult with status 200 or 500.
        /// </remarks>
        /// <param name="query">Paging and search values.</param>
        /// <returns>A consistent API response containing the deaneries.</returns>
        /// <response code="200">Successfully fetched the deanery list.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDeaneries)]
        [SwaggerOperation(Summary = UserSwaggerOperationDocs.GetDeaneriesSummary, Description = UserSwaggerOperationDocs.GetDeaneriesDescription)]
        public async Task<IActionResult> GetDeaneries([FromQuery] DeaneryQueryDTO query)
        {
            return ApiResultArgs(await service.GetDeaneryListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a deanery.
        /// </summary>
        /// <remarks>
        /// Purpose: Create a deanery.
        /// Request Flow: Client API POST -> DeaneryController.SaveDeanery() -> IDeaneryService.AddDeaneryAsync() -> Database.
        /// Validation Details: DeaneryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDeaneryService.AddDeaneryAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or an error.
        /// </remarks>
        /// <param name="input">Input DTO with the deanery values.</param>
        /// <returns>Result of the save operation.</returns>
        /// <response code="201">Successfully created the deanery.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveDeanery)]
        [SwaggerOperation(Summary = UserSwaggerOperationDocs.SaveDeanerySummary, Description = UserSwaggerOperationDocs.SaveDeaneryDescription)]
        public async Task<IActionResult> SaveDeanery([FromBody] DeaneryDTO input)
        {
            return ApiResultArgs(await service.AddDeaneryAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
```

---


## 11. FLUENTVALIDATION VALIDATORS

File: `{ApiProject}/Validators/{Feature}/{Dto}Validator.cs` (template and rules in 0.20). A DTO without a validator is accepted as sent: add one even for a DTO with a single required property.

---


## 12. SERVICE EXTENSION (DI)

File: `{ApiProject}/ServiceExtension.cs`. `Program.cs` already calls `builder.Services.AddDIServicesSetup(builder.Configuration);`. The skeleton registers `IDapperHandler`, validators, mail and the file handler. Register the repository and service as a scoped pair under the existing comment groups:
```csharp
// Infrastructure
services.AddScoped<IDeaneryRepository, DeaneryRepository>();

// Application
services.AddScoped<IDeaneryService, DeaneryService>();
```
Do not inject the concrete class into the controller. Do not register `IDapperHandler`, validators, mail or the file handler again per feature; `AddValidatorsFromAssembly` picks every validator up. A setting is registered here with `services.Configure<T>(...)` (rule 0.11).

---


## 13. GLOBAL USINGS

When you add a new namespace, add a `global using` in that project's `GlobalUsings.cs` (rule 0.10), only after the namespace holds a type.

**API** (`{ApiProject}/GlobalUsings.cs`, skeleton for `Parish`):
```csharp
global using FluentValidation;

global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.Parish.API;
global using CatholicConnect.Parish.Application.Contracts.Parish;
global using CatholicConnect.Parish.Application.Services.Parish;
global using CatholicConnect.Parish.Infrastructure.Interfaces.Parish;
global using CatholicConnect.Parish.Infrastructure.Models.Input.Parish;
global using CatholicConnect.Parish.Infrastructure.Repositories.Parish;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
```
A new feature adds its own `...Application.Contracts.{Feature}`, `...Application.Services.{Feature}`, `...Infrastructure.Interfaces.{Feature}`, `...Infrastructure.Models.Input.{Feature}`, `...Infrastructure.Repositories.{Feature}` lines (and `...Application.Constants`, `Microsoft.AspNetCore.Authorization`, `Swashbuckle.AspNetCore.Annotations` with the first use). The API project also needs `...Infrastructure.Models.Output.{Feature}` when a controller names a Result type.

**Application** (`{AppProject}/GlobalUsings.cs`): `CatholicConnect.{S}.Application.Contracts.{Feature}` plus the Infrastructure `Interfaces.{Feature}`, `Models.Input.{Feature}` and `Models.Output.{Feature}` namespaces, `Microsoft.Extensions.Logging` and `Microsoft.Extensions.Options` with the first service that uses them, and `CatholicConnect.Unified` for `ResultArgs`, `ErrorCodes`, `AppLogger`.

**Infrastructure** (`{InfraProject}/GlobalUsings.cs`): `CatholicConnect.{S}.Infrastructure.Interfaces.{Feature}`, `...Models.Input.{Feature}`, `...Models.Output.{Feature}`, `System.Data` and `Dapper` (for `DbType` / `DynamicParameters`), `CatholicConnect.Unified.Enums` (for `DefaultNumber`), `CatholicConnect.Persistence.Handlers`, `CatholicConnect.Unified` as the repositories use them.

If the compiler cannot find `I{Feature}Service` in the controller, the global using is missing in `GlobalUsings.cs`, not a missing `using` in the controller file.

---


## 14. RESULTARGS AND ERROR CODES

A service always returns `ResultArgs` (or `ResultArgs<T>`) from `CatholicConnect.Unified`:
```
result.StatusCode    = ErrorCodes.*           (long, defaults to 200 Success)
result.StatusMessage = ErrorMessages.*        (defaults to "Success")
result.ResultData    = typed Result, list, id or null
result.Errors        = field-level details (validation answers fill this)
```
`BaseController.ApiResultArgs` turns the code into the HTTP answer. **A code with no case falls through to 400**, so use only codes from this table (all of them have their own case since 2026-10-24):

| Code | Constant | HTTP answer |
|---|---|---|
| 200 | `ErrorCodes.Success` | 200 |
| 102 | `ErrorCodes.CustomMessage` | 200 |
| 201 | `ErrorCodes.Created` | 201 |
| 202 | `ErrorCodes.Updated` | 202 Accepted |
| 204 | `ErrorCodes.NoRecordFound` | 204 **with no body** (`NoContent()`) |
| 400 | `ErrorCodes.BadRequest` | 400 |
| 401 | `ErrorCodes.UnAuthorized` | 401 |
| 403 | `ErrorCodes.Forbidden` | 403 **with the `ResultArgs` body** (the message reaches the client) |
| 404 | `ErrorCodes.NotFound` | 404 |
| 408 | `ErrorCodes.RequestTimeOut` | 408 |
| 409 | `ErrorCodes.Conflict` | 409 |
| 412 | `ErrorCodes.PreconditionFailed` | 412 |
| 415 | `ErrorCodes.UnsupportedMediaType` | 415 |
| 422 | `ErrorCodes.UnprocessableEntity` | 422 |
| 205, 206, -99 | `ErrorCodes.Deleted`, `Exist`, `AlreadyExist` | 200 (Deleted), 409 (Exist, AlreadyExist); prefer `Success` and `Conflict` in new code |
| 500 | `ErrorCodes.InternalServerError` | 500 (`ErrorMessages.InternalServerError`) |
| 503 | no shared member; a service code such as `DioceseErrorCodes.LegacyApiUnavailable` | 503 (arm added to `BaseController.GetResponseByStatusCode` on 2026-11-19; before, 400) |

`ErrorCodes.Failed` (203), `NoRowsAffected` (0) and `NotExist` (-1) exist but have no HTTP mapping and still answer **400**; do not rely on them to mean anything else. Note that a 204 answer has no body, so a "nothing found" answer the client must read is a 404 with a message. The controller always passes the `APIHttpType` matching its verb; `ResultArgsHandler.SetResultArgs` uses it only when a result arrives with `StatusCode == 0`.

JSON envelope returned by `BaseController.ApiResultArgs`:
```json
{
  "statusCode": 200,
  "statusMessage": "Success",
  "resultData": { },
  "errors": [],
  "traceId": "guid",
  "timestamp": "2026-10-24T12:00:00Z",
  "rowUniqueId": null
}
```
(`ResultArgs<T>` has no `timestamp` or `rowUniqueId`.)

---


## 15. XML COMMENT TEMPLATE (copy for every public method)

**Controller action:**
```csharp
/// <summary>
/// One-line description of the HTTP action.
/// </summary>
/// <remarks>
/// Purpose: Why this endpoint exists.
/// Request Flow: Client API GET|POST|PUT|DELETE -> {Controller}.{Action}() -> I{Feature}Service.{Method}Async() -> Database.
/// Validation Details: What FluentValidation checks before the action.
/// Business Logic: None at the controller level; delegates to the service layer.
/// Service Interaction: Calls I{Feature}Service.{Method}Async().
/// Response Details: Standard ResultArgs with status 200 or 500.
/// </remarks>
/// <param name="name">Parameter meaning.</param>
/// <returns>What the client receives.</returns>
/// <response code="200">Success message.</response>
/// <response code="400">Invalid Request.</response>
/// <response code="500">Internal server error occurred.</response>
```

**Service contract / service method:**
```csharp
/// <summary>
/// One-line description of the business operation.
/// </summary>
/// <remarks>
/// Purpose: Why this method exists.
/// Request Flow: {Controller} -> I{Feature}Service.{Method}Async() -> I{Feature}Repository.{Method}Async().
/// Validation Details: Business checks (the DTO shape was validated before the action).
/// Business Logic: What the service does besides calling the repository.
/// Repository Interaction: Calls I{Feature}Repository.{Method}Async().
/// Response Details: ResultArgs with data, NoRecordFound, a business error or InternalServerError.
/// </remarks>
/// <param name="name">Parameter meaning.</param>
/// <returns>ResultArgs containing the operation result.</returns>
```

**Repository interface / repository method:**
```csharp
/// <summary>
/// One-line description of the data operation.
/// </summary>
/// <remarks>
/// Purpose: Why this method exists.
/// Request Flow: I{Feature}Service -> I{Feature}Repository.{Method}Async() -> SQL Server.
/// Validation Details: Parameter mapping only.
/// Business Logic: The query or command and any audit stamping.
/// Repository Interaction: StoredProcedure.{Constant} or QueryText.{Constant} (Dapper).
/// Response Details: Result rows, id, count or flag.
/// </remarks>
/// <param name="name">Parameter meaning.</param>
/// <returns>Typed data-access result.</returns>
```

**DTO class:** `/// <summary>Input or output model for {Feature}. ...</summary>`. **DTO property:** `/// <summary>Gets or sets the {property meaning}.</summary>`.

---


## 18. SERVICES (same pattern)

The same rules apply to every service; only the names change. A new service is created with `microservice-scaffold`, never by copying another by hand.

| `{S}` | Port | Gateway prefix | API / Application / Infrastructure projects |
|---|---|---|---|
| `ParishAcutis` | 5081 | `/parish-acutis` | `CatholicConnect.ParishAcutis.{API,Application,Infrastructure}` |
| `Diocese` | 5083 | `/diocese` | `CatholicConnect.Diocese.*` |
| `Parish` | 5084 | `/parish` | `CatholicConnect.Parish.*` |
| `Event` | 5085 | `/event` | `CatholicConnect.Event.*` |
| `Donor` | 5086 | `/donor` | `CatholicConnect.Donor.*` |
| `Congregation` | 5087 | `/congregation` | `CatholicConnect.Congregation.*` |
| `Report` | 5088 | `/report` | `CatholicConnect.Report.*` (in `src/Report/`, not `src/Services/`) |
| `AIAssistant` | 5082 | `/ai-assistant` | `CatholicConnect.AIAssistant.*` |
| `Seminary` | 5089 | `/seminary` | `CatholicConnect.Seminary.*` |
| `JobPortal` | 5090 | `/job-portal` | `CatholicConnect.JobPortal.*` |

Each API host has `Program.cs`, `ServiceExtension.cs`, `GlobalUsings.cs`, `Constants/`, `Controllers/{Feature}/`, `Validators/{Feature}/`, `appsettings.json` + four environment files, `Properties/launchSettings.json` and `Properties/PublishProfiles/FolderProfile.pubxml`. Shared code lives in `CatholicConnect.Unified`, `CatholicConnect.Persistence` and `CatholicConnect.Core`.

---

