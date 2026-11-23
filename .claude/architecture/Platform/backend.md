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
                                       --/congregation--> CatholicConnect.Congregation.API  :5087

 every service --Dapper (Microsoft.Data.SqlClient)--> SQL Server database "CatholicConnect"  (ConnString)
 every host    --Serilog sinks------------------------> SQL Server database "CatholicConnect_AuditLog" (AuditLogDB, optional)
 every service --SMTP---------------------------------> mail (SMTPMailConfig)
```

Facts that surprise newcomers:

- **Diocese, ParishAcutis, Parish, Event, Donor and Congregation are being built; EventAcutis is an empty skeleton.** Diocese includes its administration and shared religious-person features (`../Diocese/backend.md`); Congregation is the Congregation portal API (Religious Congregations RC10, 2026-11-23, moved out of Diocese; `../Congregation/backend.md`); Parish includes phases 0 to 13 (`../Parish/backend.md`); Event includes staff and participant features through phase 9 (`../Event/backend.md`); Donor includes its phases 0 to 2 and phase 3 slice A (`../Donor/backend.md`). The skeleton services have no endpoint yet. Hosting, gateway routing, Swagger/Scalar, JWT validation, CORS, logging, mail and file helpers are in place.
- **The Diocese service issues the tokens of diocese users** (`Authentication/SignIn`, `JwtTokenGenerator` in its API project, decision D1 of `Doc/Migration/DiocesePortal/README.md`) and **the ParishAcutis service issues the tokens of Acutis users** (same approach, decision D-A5 of `Doc/Migration/ParishAcutis/README.md`; claims without a diocese) and **the Parish service issues the tokens of parish users** (decision P1 of `Doc/Migration/ParishPortal/README.md`; claims with the diocese and the parish, `SessionField.ParishId`) and **the Event service issues the tokens of Event portal staff** (decision EV2 of `Doc/Migration/Event/README.md`; the same claims as Parish, flag `HasEventPortalAccess`, rights in `Event.ModuleRight`). **The Congregation service issues the Congregation portal tokens** (Religious Congregations RC10, 2026-11-23: `Authentication/SignIn` of `CatholicConnect.Congregation.API`, its own audience `CatholicConnect.Clients.Congregation`, flag `HasCongregationPortalAccess`; section 2.5); the Diocese service issued them from RC6 to RC9 with a second scheme `Congregation`, removed in RC10. Every service *validates* tokens with the shared key and rebuilds `UserContextData` from their claims (section 2.5). Which service issues the tokens of the donor users is open until phase 8 (section 7).
- **The Donor service issues the tokens of donor-app users** (Donor phase 0, 2026-11-14; claims with the organisation, `SessionField.OrganizationId`; its own database `optionccom_ed`; `../Donor/backend.md`).
- **No Entity Framework.** `CatholicConnect.Persistence` holds only `IDapperHandler` / `DapperHandler`. **Dapper cache rule (2026-11-17):** `QueryMultipleAsync` passes a `DynamicParameters` to Dapper as a private subclass (`GridParameters`); without it, a list read (a grid whose first result type equals the result type of a later `QueryFirstOrDefaultAsync` / `QueryAsync` of the same procedure) made the later single read fail with SQL error 201 ("expects parameter @ActionId") until the process restarted, because Dapper builds the grid cache entry without example parameters. It broke `Budget/GetExpenseById` (phase 7) in 4 e2e cases; found with an Extended Events capture and a scratch reproduction; no automated test (DapperHandler needs a database: `Persistence` has no test project). Tables and stored procedures are scripts in `Source/Database/2.Script`, created in `dbo` (common to all services) or in the schema named after the owning service; a feature's procedure takes `@ActionId`, whose value is a `DefaultNumber` member (database note, section 3.1).
- Services do **not** reference each other's projects and none calls another over HTTP yet. They share one database.
- The gateway has no auth and no database; it only routes and aggregates API docs.

## 1. Solution map

`Source/Backend/CatholicConnect.slnx`; target framework `net10.0` everywhere (needs Visual Studio 2026 or the .NET 10 SDK). Style is enforced by the build: `.editorconfig` (many `error` rules: block-scoped namespaces, no `var` for built-ins, `ArgumentNullException.ThrowIfNull` on public parameters, XML docs, naming) and `Directory.Build.props` (`EnforceCodeStyleInBuild`, `GenerateDocumentationFile`, `TreatWarningsAsErrors` **true**, no generated `web.config`). Every `.editorconfig` severity is `error`, `silent` or `none`, so the solution, tests included, builds with 0 warnings and any new one fails the build (backend-api-standards rule 0.16). `CA1716` is `none` because one service is called `Event` (a Visual Basic keyword); `csharp_style_prefer_top_level_statements` is `true:error` because every `Program.cs` uses top-level statements.

### 1.1 Shared projects (`src/Shared/`)

| Project | Purpose | Key contents |
|---|---|---|
| `CatholicConnect.Unified` | Constants and helpers, no web hosting logic. References `Newtonsoft.Json` and `BSoft.XlsxForge` 1.2.0 (decision D11) | `Constant.cs` (route template `api/v1/[controller]/[action]`, `DBConnectionName`, `ConfigSection`, `CorsPolicy`, `SwaggerDocs`, `SwaggerModuleDoc`, `LogName`, `LogProperty`, `JWTDocs`, `SessionField`), `ResultArgs.cs`, `MessageCatalog.cs` (`APIHttpType`, `ErrorCodes`, `ErrorMessages`, `AuditLogMessages`, `ExceptionMessages`, `HttpClientLogMessages`, `SmtpLogMessages`), `ApiActionName.cs` (one empty nested class per service), `AppEnvironment`, `CorsExtension`, `AppLogger`, `CommonMethods`, `ConversionHelper` (with `ConversionHelper.Excel.cs`: `ToCellText`, a workbook cell as text; `ConversionHelper.Experience.cs`: `ToExperienceText`, the years, months and days of a posting), `Excel/*` (`ExcelListWriter.Build(ExcelListDefinition)` (since Parish phase 13 step A) writes an exported list (the title lines, a bold header row with a filter, typed dates and numbers, text as inline strings so a value is never a formula, the footer line, the header frozen) with the OpenXML SDK in one pass, because the XlsxForge cell and range writers also grow with the square of the row count (5.4 s for 1,000 rows cell by cell, 12.8 s for 5,000 rows as one range, 2026-11-14), with `ExcelListColumn` and `ExcelListValueKind`; `ExcelWorkbookHelper`: `BuildTemplate` builds an import template in memory with BSoft.XlsxForge, drop-downs fed by the hidden `Datasource` sheet; `ReadSheets` reads an upload in one forward pass with the OpenXML SDK the package is built on, because the package's own readers slow down with the square of the row count (134 s for 10,000 rows of 19 columns, 2026-11-12), checks the sheets and headers and stops past a sheet's row limit; `ExcelSheetDefinition`, `ExcelColumnDefinition`, `ExcelSheetRow`, `ExcelReadResult` / `ExcelReadStatus`; first used by the Parish imports), `HashEncryption`, `Enums/{DbDataType,DefaultNumber,DefaultValues}`, `MailService/*`, `Services/*` (file handler, remote bearer token cache), `PasswordResetSetting`, `LoginTransferSetting`, `LoginTransferPortal`, `MailContents.PasswordResetLink` (the Acutis reset mail), `Excel/*` (the one door to the company package BSoft.XlsxForge, decision D11: build a workbook to bytes, read the first sheet; registered by `AddExcelWorkbookSetup`; features never call the library; first used by the ParishAcutis reading import), `ConversionHelper.ToDateOnlyNull`, `FileDownloadResult.FileName` (a file answer of `BaseController.ApiFileResultArgs` now carries its download name), `Models/{UserContextData,BearerTokenRequest,PagedQueryDTO,PagedResult}`, `Constant.Paging`, `ValidationMessages` (shared list validation texts), `EventPortal/EventPortalSetting` (`PublicBaseUrl` and `RequireVerifiedEmail`, bound by Event), plus the event portal public URL and verification settings from the other branch. |
| `CatholicConnect.Persistence` | Database access shared by all services. References Unified, Dapper 2.1.89, Microsoft.Data.SqlClient 7.1.1 | `Handlers/{IDapperHandler,DapperHandler}` only |
| `CatholicConnect.Core` | ASP.NET wiring for every host. References Unified; FluentValidation 12, JwtBearer 10, Swashbuckle 10 (+ Annotations), Scalar.AspNetCore, Microsoft.Data.SqlClient, Serilog.AspNetCore + Serilog.Sinks.MSSqlServer | `BaseController`, `ResultArgsHandler`, `CommonServiceExtension`, `CommonAppExtension`, `FluentValidationExtension` + `FluentValidationFilter`, `ApiStartPage`, `JWTSetting`, `PagedQueryDTOValidator`, `SwaggerDocsInspector`, `Extension/SerilogExtension`, `Middlewares/{GlobalExceptionHandlerMiddleware,LoggingContextMiddleware}` |

**Group libraries (`src/Shared/Common/{G}Common/`).** Code that two or more services share lives in a group library, not in any one of them (the rule said "exactly two services" until RC10, 2026-11-23, when the Congregation service became the third member of `DPCommon`). It is **not a service**: no API project, no controller, no port, no gateway route. It is compiled into the hosts of its member services and registered through DI like their own repositories and services. Each library has `CatholicConnect.{G}Common.Application` (`{G}CommonExtension.Add{G}CommonSetup(this IServiceCollection)`, `Constants/{G}CommonMessageCatalog.cs`) and `CatholicConnect.{G}Common.Infrastructure` (`QueryText.cs`, `StoredProcedure.cs`, `Params.cs` with `Params.Common`); root namespaces `CatholicConnect.{G}Common.{Application|Infrastructure}`. `EDCommon` is a skeleton. `DPCommon` holds the religious people of the Parish migration phase 4 step B (decision P21): `Application` has `Contracts/ReligiousPerson/IReligiousPersonService.cs`, `Services/ReligiousPerson/ReligiousPersonService.cs` (every method takes the type 8 / 9 / 35 from the calling controller; scope from `UserContextData`: the diocese, narrowed to the parish when the token has one; photos under `People/Photos` through `IFileHandlerService`), `Validators/ReligiousPerson/ReligiousPersonValidators.cs` (the form validators, registered by `AddDPCommonSetup` with `AddValidatorsFromAssembly`: a recorded deviation from "validators in the API project", rule 0.20, because both APIs bind the same DTOs; the query validators stay in each API because `PagedQueryDTOValidator` is in Core) and `Constants/DPCommonMessageCatalog.cs` (`DPCommonMessages`, `DPCommonLogMessages`, `DPCommonFilePaths`); `Infrastructure` has the DTOs and results, `IReligiousPersonRepository` / `ReligiousPersonRepository`, `Constants/ReligiousPersonLimits.cs` (`ReligiousPersonType`, the limits) and the data-layer files (`StoredProcedure`: `dbo.usp_ReligiousPerson_Manage` and the two table types). The controllers stay in each API (three per portal, one per feature right). **Religious Congregations (RC0, 2026-11-19):** `Contracts|Services/CongregationPresence/` (`ICongregationPresenceService`: list, master options, province options, add, delete) and `Contracts|Services/CongregationRequest/` (`ICongregationRequestService`: list, send, withdraw), every method taking the `CongregationType` (Men 1, Women 2) from the calling controller and the diocese from `UserContextData` (a request without a user or a diocese is 401); `Validators/CongregationPresence|CongregationRequest/` (the form validators); `Infrastructure` has `ICongregationPresenceRepository` / `ICongregationRequestRepository`, their DTOs and results (list and detail rows separate, the Dapper reader rule), `Constants/CongregationLimits.cs` (`CongregationLimits`, `CongregationType`, `CongregationPresenceStatus`, `CongregationRequestStatus`, the outcome enums), `StoredProcedure.CongregationPresenceManage` / `CongregationRequestManage` (`dbo.usp_CongregationPresence_Manage`, `dbo.usp_CongregationRequest_Manage`, scripts 144, 147), `Params.CongregationPresence`, `Params.CongregationRequest`; `Params.Common` gained `CongregationType`, `Status` and `Notes` (moved from `Params.ReligiousPerson`, now used by two features). Only the Diocese API has controllers for them so far (RC11 bases, `MenCongregation*` / `WomenCongregation*`); the Parish read view comes in RC5. The SQL objects of DPCommon are in `dbo` (owner decision 2026-11-12, item 11 of section 7). **RC1 (2026-11-19):** `Contracts|Services/CongregationHouse/`, `CongregationParish/` and `CongregationDocument/` (`ICongregationHouseService`, `ICongregationParishService`, `ICongregationDocumentService`, same type and token scope; the document service stores the file through `IFileHandlerService` in `DPCommonFilePaths.CongregationDocumentFolder` = `Congregations/Documents` of the host's `ApplicationFilePath:Doc_BasePath` under a server name `{GUID}{ext}`, content type found by extension and signature, `CongregationLimits.DocumentContentType`, at most 5 MB); `ICongregationPresenceService` gained `GetByIdAsync`, `GetOptionsAsync`, `UpdateAsync`, and its delete maps -4 (in use) to 409; validators `CongregationPresenceUpdateDTOValidator`, `CongregationHouse(Fields|DTO|UpdateDTO)Validator`, `CongregationParish(Fields|DTO|UpdateDTO|EndDTO)Validator`, `CongregationDocumentDTOValidator`; the three repositories and their DTOs and results; `StoredProcedure` gained `dbo.usp_CongregationHouse_Manage`, `dbo.usp_CongregationParish_Manage`, `dbo.usp_CongregationDocument_Manage` (scripts 149 to 151); `Params.Common` gained `Email`, `AddressLine1`, `AddressLine2`, `City`, `StateId`, `ZipCode`, `CountryId` (moved from `Params.ReligiousPerson`), `Name` (moved from `Params.CongregationRequest`), `PresenceId`, `AgreementValidTo`; new `Params.CongregationHouse`, `Params.CongregationParish`, `Params.CongregationDocument`; `Params.CongregationPresence` gained `WithdrawnOn`, `AgreementSignedOn`, `ContactName`, `ContactEmail`, `ContactPhone`; `CongregationLimits` gained the house, parish and document lengths, the document limits, `CongregationLinkKind`, `CongregationParishStatus`, the outcomes `CongregationHouseOutcome`, `CongregationParishOutcome`, `CongregationDocumentOutcome` and `CongregationPresenceOutcome.InUse = -4`; all registered in `AddDPCommonSetup`. **RC2 (2026-11-19):** `Contracts|Services/CongregationMember/` (`ICongregationMemberService`: list, get, person options, add, update, delete; same type and token scope; a pastor on the Women menu is refused with 422 before the database), `Validators/CongregationMember/CongregationMemberValidators.cs`, `ICongregationMemberRepository` / `CongregationMemberRepository`, `Models/Input/CongregationMember/CongregationMemberDTO.cs` (`Fields`, DTO, `Update`, `Query`, `PersonQuery`), `Models/Output/CongregationMember/CongregationMemberResult.cs` (base, list, detail, person option), `StoredProcedure.CongregationMemberManage` (`dbo.usp_CongregationMember_Manage`, scripts 154, 159, 160), `Params.CongregationMember`; `CongregationLimits` gained `MemberNotesMaxLength` (2000), `PersonOptionsMaxRows` (20) and the enums `CongregationMemberStatus`, `CongregationMemberKind`, `CongregationMemberOutcome`; `DPCommonMessages` gained the member texts and `CongregationInUse` now reads "This Congregation Has Houses, Members, Parishes Or Documents And Cannot Be Deleted."; `CongregationPresenceListResult` / `DetailResult` gained `MemberCount`, `ReligiousPersonBaseResult` gained `CongregationName`, `CongregationAbbreviation` (the list of both portals, script 157).

| Library | Shared by | Registered by | Tests |
|---|---|---|---|
| `DPCommon` | Diocese, Parish, Congregation (since RC10, 2026-11-23) | `services.AddDPCommonSetup()` in each host's `ServiceExtension` | `tests/Shared/Common/DPCommon/CatholicConnect.DPCommon.Application.Tests` (506 tests after RC10 (`CongregationReportParametersTests` moved in from Diocese), 502 before RC10, 466 after RC5, 423 after RC4, 345 after RC3, 332 after RC2, 294 after RC1, 171 after RC0: the religious person and congregation services, the form validators, the registrations) |
| `EDCommon` | Event, Donor | `services.AddEDCommonSetup()` in each host's `ServiceExtension` | `tests/Shared/Common/EDCommon/CatholicConnect.EDCommon.Application.Tests` (2 tests) |

**RC10 (2026-11-23):** the congregation report data layer moved from the Diocese service into `DPCommon`, because two services call `dbo.usp_CongregationReport_Get` (Diocese `CongregationReport`, Congregation `Report`): `Interfaces|Repositories/CongregationReport/` (`ICongregationReportRepository`, `CongregationReportRepository`, `CongregationReportParameters.ForDiocese` / `ForPortal`), `Models/Input/CongregationReport/CongregationReportQueryDTO.cs`, `Models/Output/CongregationReport/CongregationReportResult.cs`, `Constants/CongregationReportLimits.cs`, `StoredProcedure.CongregationReportGet`, `Params.CongregationReport` (`IsAbroad`, `Days`); `Params.Common` gained `CongregationId`, `ProvinceId` (moved from `Params.CongregationPresence`); registered in `AddDPCommonSetup`. The report services and their query validators stay in each API (Diocese `CongregationReportService`, Congregation `ReportService`), because `PagedQueryDTOValidator` is in Core. The Congregation service also uses the DPCommon constants, enums, form validators and the static `MapRefusal` helpers.

The `Application` project of each member service references the library's `Application` project (see 1.6). Put code in a library only when it is identical for all its member services; a change to it changes every member service. How to add one: `microservice-scaffold` skill, section 2.

### 1.2 Services (`src/Services/{S}/`)

Each service also has its own notes, `.claude/architecture/{S}/{backend,database,frontend}.md`: identity, endpoints, settings, tests, SQL objects and frontend pages of that service only. This note keeps what is common to all of them.

Each service has three projects: `CatholicConnect.{S}.API` (host), `.Application` (business layer), `.Infrastructure` (data layer). **The project name, folder, assembly and namespace are the same and contain no `Service`** (`<RootNamespace>CatholicConnect.{S}.{API|Application|Infrastructure}</RootNamespace>`; the projects were renamed from `CatholicConnect.{S}Service.*` on 2026-11-09), so `CatholicConnect.Parish.Application.Services.Parish` holds `ParishService`.

| Service `{S}` | Port | Gateway prefix | Swagger doc / log name | Registrations in `AddDIServicesSetup` |
|---|---|---|---|---|
| `ParishAcutis` | 5081 | `/parish-acutis` | `ParishAcutis` | Dapper handler, repository, service, validators, mail, file handler |
| `EventAcutis` | 5082 | `/event-acutis` | `EventAcutis` | Dapper handler, repository, service, validators, mail, file handler |
| `Diocese` | 5083 | `/diocese` | `Diocese` | same |
| `Parish` | 5084 | `/parish` | `Parish` | same |
| `Event` | 5085 | `/event` | `Event` | same |
| `Donor` | 5086 | `/donor` | `Donor` | same |
| `Congregation` | 5087 | `/congregation` | `Congregation` | Dapper handler, 11 repositories, 12 services, `AddDPCommonSetup()`, `IJwtTokenGenerator`, global `FeatureAccessFilter` (order -1000), validators, mail, `PasswordResetSetting` (`PasswordReset`), file handler (RC10, 2026-11-23) |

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

The Application skeleton classes and the `I*` interfaces are empty on purpose (no constructor parameters until the first method uses them). `ServiceExtension` already registers `IDapperHandler`, the repository/service pair as `Scoped`, `AddValidatorsFromAssembly`, mail and the file handler. Diocese, Parish and Congregation also call `AddDPCommonSetup()`, Event and Donor `AddEDCommonSetup()` (section 1.1), right after their own service registration.

### 1.3 Gateway (`src/Gateway/CatholicConnect.Gateway`)

`Microsoft.NET.Sdk.Web`, Yarp.ReverseProxy 2.3.0, Scalar.AspNetCore 2.18.3, references `CatholicConnect.Core`. Files: `Program.cs`, `GatewayServiceCatalog` (reads `Gateway:Services`, builds routes/clusters), `GatewayMessages`, `GatewayDocsCatalog` (discovers each service's Swagger doc names at runtime), `GatewaySwaggerUi`, `GatewayScalarUi`, `GatewayOpenApiRewrite`, `GatewayStartPage`, `GatewayDocs` (title "Catholic Connect API Gateway").

### 1.4 Ports table (keep in step with `README.md`, `Doc/Backend/README.md` and the microservice-scaffold skill)

Gateway 5080; services 5081 to 5087 as in 1.2 (5087 Congregation since RC10, 2026-11-23). The next free port is **5088**. Each API host has `http` and `https` launch profiles on the same port number (one scheme per profile) plus an IIS Express profile; the gateway talks to services over `http` in every environment.

### 1.5 Tests

| Path | State |
|---|---|
| `tests/Services/{S}/CatholicConnect.{S}.API.Tests` and `.Application.Tests`, `tests/Shared/CatholicConnect.{Unified,Core}.Tests`, `tests/Gateway/CatholicConnect.Gateway.Tests` | xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.11.0, runner 4.0.1, `FrameworkReference Microsoft.AspNetCore.App`, one `ProjectReference` to the project under test. **The four services other than Diocese and ParishAcutis have an empty Application test project and one API test, the Swagger documentation check; the Diocese test projects hold 261 tests (126 API, 135 Application) and the ParishAcutis ones 906 (634 API, 272 Application).** The Donor test projects hold 513 (299 API, 214 Application; phase 1 slice B part 1, 2026-11-16), the Congregation ones 217 (108 API, 109 Application; RC10, 2026-11-23), and the Parish and Event counts are in section 3.1. The full solution run after RC10 (2026-11-23): 17,420 passed, 0 failed (Gateway 93). `CatholicConnect.Unified.Tests` (640 tests on 2026-11-14, `UserContextDataTests` covering `OrganizationId`), `CatholicConnect.Core.Tests` (230) and `CatholicConnect.Gateway.Tests` (85) cover the shared code and the gateway; the two group-library test projects (`tests/Shared/Common/{DP,ED}Common`) hold 2 tests each (the registration entry point): 2,090 tests in all (2026-11-10). `CatholicConnect.Persistence` has none (`DapperHandler` needs a database). Tests are written with the code they test, in folders that mirror the source (`backend-api-standards` rule 0.23) |
| `.claude/phases/{S}/phase-N-*/e2e-phaseN[-ed].ps1` | PowerShell end-to-end scripts against a running API (curl.exe, SQL fixtures with a run tag, cleanup in `finally`, no secrets printed, no DDL). Event: `-ed` scripts for phases 0 to 7 on `optionccom_ed`; phase 6 (`e2e-phase6-ed.ps1`, 117 cases) and phase 9 (`e2e-phase9-ed.ps1`, 78 cases) added 2026-11-17. Results and defects: the phase `TEST.md` and `LOG.md` |

### 1.6 Project reference direction

```text
API -> Application -> Infrastructure -> CatholicConnect.Persistence -> CatholicConnect.Unified
API -> CatholicConnect.Core -> CatholicConnect.Unified
Application of Diocese, Parish and Congregation -> DPCommon.Application -> DPCommon.Infrastructure -> CatholicConnect.Persistence   (DPCommon.Application also -> CatholicConnect.Unified)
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
- The hosts share the **same issuer (`CatholicConnect`), audience (`CatholicConnect.Clients`; the Congregation service alone `CatholicConnect.Clients.Congregation`, RC10) and, per environment, the same signing key** (Development holds a generated 64-character development key, identical in the seven services; Pilot, Staging and Live hold `<set-from-environment>`, shorter than 32 characters, so the host refuses to start until `JWTSetting__SecurityKey` is supplied).
- Claim names are the constants of `SessionField` (`UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `RoleId`, `DioceseId`, `ParishId`, `OrganizationId`, `CongregationId`, `ProvinceId`, `HouseId`, `PortalRole`; the parish claim is written only by the Parish service, 2026-11-11, the organisation claim only by the Donor service, 2026-11-14, the four congregation claims only by the Congregation service since RC10 (by the Congregation token of the Diocese service from RC6 to RC9)); `UserContextData` (`CatholicConnect.Unified/Models`: `UserId`, `DioceseId`, `ParishId`, `OrganizationId`, `RoleId`, `CongregationId`, `ProvinceId`, `HouseId`, `PortalRole`, `UserDetails`; the note listed neither `OrganizationId` nor the RC6 four until RC6) is the one user context, registered **scoped** by `AddCommonServicesSetup` and built per request by `UserContextData.FromClaims` from the validated token's claims (an anonymous request gives an empty context, `UserId` 0; a claim that is absent gives 0). `JWTSetting:AccessTokenMinutes` (default 1440) is the lifetime of a token the Diocese, ParishAcutis, Parish or Congregation service issues.
- **The Participant scheme (Event service only, Event phase 5, decision P5-1).** `ParticipantAuthentication.AddParticipantAuthentication` registers a second JWT bearer scheme `Participant` for the participants of the public event portal: the same `JWTSetting` key and issuer, but the audience `{JWTSetting:Audience}.Participant` (`CatholicConnect.Clients.Participant`). **The audience rule:** every staff scheme validates the configured audience, so a participant token is refused (401) by every staff endpoint of every service, and a staff token by the participant controllers; a service that issues a second kind of token must give it its own audience, and the Event API refuses to start when `JWTSetting:Audience` is empty (otherwise the staff scheme would not check it). The participant token carries `UserId` (the participant id), `UserName`, `Email`, `FirstName`, `LastName` and no `RoleId`, `ParishId` or `DioceseId`; `UserContextData` reads it as usual (RoleId 0, ParishId 0). The participant controllers use `[Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)]` (`.../Event/backend.md`, section 3).
- **The Congregation service's own audience (Religious Congregations RC10, 2026-11-23; it replaces the Diocese `Congregation` scheme of RC6 to RC9 and decision RC16).** The Congregation API has no second scheme: its `JWTSetting:Audience` is `CatholicConnect.Clients.Congregation` and the default scheme of `AddAuthenticationSetup` validates it, so by the audience rule above every staff token is refused (401) by the Congregation API and every congregation token by the other services. `Security/CongregationAudience.AddCongregationAudienceCheck` stops the host at start-up unless the audience ends with `.Congregation`. `Security/JwtTokenGenerator` (`IJwtTokenGenerator`) writes `UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `CongregationId`, `ProvinceId` (0 none), `HouseId` (0 none), `PortalRole` (1 Provincial, 2 Local Superior) and no `RoleId`, `DioceseId` or `ParishId`; these congregation claims are written only by the Congregation service. Every controller is `[Authorize]` (only `SignIn`, `ForgotPassword`, `ResetPassword` anonymous) with `[FeatureAccess(CongregationFeature.X)]` (action level wins; `ProvincialOnly` where the RC15 role rule applies); the global `FeatureAccessFilter` (order -1000) asks `AuthenticationService.CheckFeatureAccessAsync`, which re-reads the account (missing, inactive or locked 401; role, congregation, province or house changed since the token 401; a Local Superior on a Provincial action 403) and then the role's right in `Congregation.ModuleRight` (GET / HEAD need Read Only or Read/Write, other verbs Read/Write, else 403). The scope (RC17) comes from the token only (`../Congregation/backend.md`, `../Congregation/endpoints.md`). The Diocese `Security/CongregationAuthentication.cs` (scheme, `CongregationTokenGenerator`, `CongregationAccessAttribute` / `CongregationAccessFilter`) was removed in RC10.
- The Diocese, Parish and Congregation controllers carry `[Authorize]` (only `SignIn` and the password-reset actions are anonymous) and their menu rights (`Diocese.ModuleRight`, `Parish.ModuleRight`, `Congregation.ModuleRight`) are checked on the server before every guarded action (each service's `FeatureAccessFilter`; the Parish one reads the right of the role in the token's parish, parish row else default row). `BaseController` has no `[Authorize]` and there is no fallback policy, so a controller of another service must add it with its first endpoint.
- The Donor `AuthenticationController` is `[Authorize]` (`SignIn`, `ForgotPassword`, `ResetPassword` anonymous), its `RegistrationController` is anonymous, and its `LookupController` (every role), `OrganizationController` (SuperAdmin), `DonorController` (Admin), `ProfileController` (Admin, Donor) and `GroupController`, `MembershipController`, `SubscriptionController`, `CommitmentController`, `GivingController` (Donor) are `[Authorize]` with a class-level `[DonorRoleAccess]`; its `PaymentController` (phase 3, the payment provider's callbacks) is anonymous but carries `[PaymentSignature]`: the Donor `PaymentSignatureFilter` (a resource filter, before model binding) answers 401 unless the `X-Payment-Signature` header is the HMAC-SHA256 of the raw body under `PaymentGateway:CallbackSecret` (user-secrets / environment only); Donor has no feature rights (the menu is per role), so its `DonorRoleAccessFilter` checks that the token's role is one the action allows and re-reads the role, organisation and licence from the database (`Donor.usp_Authentication_GetAccess`) before every action marked `[DonorRoleAccess]`. `BaseController` has no `[Authorize]` and there is no fallback policy, so a controller of another service must add it with its first endpoint.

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
| Diocese | `PasswordReset:ResetUrl` (the `CongregationPasswordReset:ResetUrl` of RC6 was removed in RC10) |
| Congregation | `PasswordReset:ResetUrl` (the reset page of the `congregation` app: `http://localhost:5187/reset-password` in Development, `<set-at-deployment>` elsewhere; RC10) |
| Gateway | `Gateway:SwaggerRoutePrefix`, `Gateway:Services:{kebab}:{Enabled,Label,PathPrefix,UpstreamOrigin,DangerousAcceptAnyServerCertificate}`; no connection strings, no JWT |

Development connection strings use Windows authentication on `localhost`; Pilot, Staging and Live hold `<set-locally>` for user and password (database note, section 1). No password is committed. Pilot, Staging and Live carry localhost gateway upstreams as Development does.

### 2.9 Mail and files

- Mail: `CatholicConnect.Unified.MailService` (`ISmtpMailService.SendMailAsync` with one retry, `FormatMailContent`; `MailContents` has the branded shell and the bodies `NewUserCredentials`, `PasswordResetCode`). `SendMailFlag` `"0"` is committed (sending is **off**), `MUserName`, `MPassword` and `ContactUsMailId` are `<set-locally>`; to send, set `SMTPMailConfig__SendMailFlag=1` and the other values through the environment or user secrets.
- Files: `FileHandlerService` is rooted at `Doc_BasePath`, resolves every relative path against it, rejects anything that would leave it and reduces client file names to their name part. Development uses `D:\CatholicConnectData\{S}\`, one folder per service; the other environments are empty until provided. Files leave a service only through its authenticated download action (`backend-api-standards` rule 0.18).
- Remote sign-in: `HttpBearerTokenCache` (registered by `AddHttpBearerTokenCacheSetup()`, not used by any service yet) caches a remote bearer token until shortly before expiry; credentials and tokens are never logged.

## 3. Endpoints

The Diocese (366 endpoints after RC10, `service-index.md`; 423 before RC10, when the 57 Congregation portal routes moved out; this line said 403 after RC7 and 312 before), Congregation (58, RC10), ParishAcutis (73), Parish (540) and Event (171) services have endpoints (see each service's `endpoints.md`). Donor has the endpoints of its phases 0 to 2 and of phase 3 slice A (`../Donor/endpoints.md`); EventAcutis remains an empty skeleton, with empty feature constants and no endpoints.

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

1. **Token issuing for the other portals.** The Diocese service issues the tokens of diocese users, the ParishAcutis service those of Acutis users, the Parish service those of parish users, the Event service those of Event portal staff and the Congregation service those of the Congregation portal (RC10; sections 0 and 2.5; the Parish and Event sign-ins reuse `dbo.UserDetails` with the flags `HasParishPortalAccess` and `HasEventPortalAccess`). Decide which service issues the tokens of donor users (phase 8 of `.claude/phases/Event/PHASES.md`; participants of an event and donors are separate identities, decision EV3; the participants' own token and scheme exist since Event phase 5, section 2.5), and whether a fallback `[Authorize]` policy replaces the class-level attribute. For Donor this is settled: the Donor service issues the tokens of donor-app users (Donor phase 0, 2026-11-14, a standalone system on `optionccom_ed`, not linked to Event).
2. **Secrets.** No password or real key is committed. The Development JWT key is a generated development default that protects nothing; Pilot, Staging and Live keys, SMTP values and SQL logins come from outside source control.
3. **`Doc_BasePath`.** Each service has its own Development folder `D:\CatholicConnectData\{S}\` (Congregation since RC10; no portal feature stores files yet), except Diocese and Parish, which share `D:\CatholicConnectData\DPCommon\` (decision P28, 2026-11-12: the religious people of DPCommon are written by one portal and read by the other); the other environments are empty, so the file service throws on first use until the real folder is provided. Create the Development folders or change the path before the first upload feature.
4. **Frontend and gateway do not line up yet.** There is no frontend; when it is built, agree the contract (OpenAPI) and the base URL (`/{prefix}/api/v1/...` through the gateway).
5. **Audit tables on SQL Server are untested.** The Serilog SQL Server sinks compile and the host falls back to file logging when the database is unreachable (verified), but table creation against a real SQL Server has not been run (database note, section 2.1).
6. **`_debug_logs` stays empty** because the minimum log level is Information.
7. **Tests.** Shared code and the gateway are tested; each service API test project holds only the Swagger documentation check and the Application test projects none, because the services have no code. Business rules must be implemented and tested on the server.
8. **Services are not yet connected to each other.** Decide early how services obtain data from one another (shared database, gateway HTTP, or messaging); the scaffold skill forbids project references between services.
9. **Mail is off by default** (`SendMailFlag` `"0"`) in every environment.
10. The `.csproj.user` files and `.vs` are git-ignored.
11. **SQL schema of the group libraries: settled 2026-11-12.** The owner chose `dbo` for the objects of `DPCommon` (scripts 071 and 072: `dbo.Designation`, `dbo.FormationStage`, `dbo.EducationLevel`, `dbo.EducationProgram`, `dbo.ReligiousPerson*`, `dbo.usp_ReligiousPerson_Manage`), a recorded reading of rule 0.25 for a group library (database note, section 5); `EDCommon` will follow the same choice unless the owner says otherwise.
