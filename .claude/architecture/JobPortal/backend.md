# Job Portal Service - Backend

> **Scope:** How the Job Portal microservice (CatholicConnect.JobPortal, port 5090, gateway prefix /job-portal) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Job Portal API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `JobPortal` (display name "Job Portal") |
| Port | **5090** (`http://localhost:5090`; `http` and `https` launch profiles on the same number plus IIS Express). 5089 is reserved for the planned Institution service (`../Platform/backend.md` section 7 item 21), so this service took the next one |
| Gateway prefix | `/job-portal` (gateway key `job-portal`, label "Job Portal", in the four gateway `appsettings.{Development,Pilot,Staging,Live}.json`; upstream `https://localhost:5090` in Development, `http` elsewhere) -> `http://localhost:5080/job-portal/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `JobPortal` (`GET http://localhost:5090/swagger/docs.json` returns `["JobPortal"]`) |
| Log name / `LogName` | `JobPortal` -> `serilogs/JobPortal_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.JobPortal` in `CatholicConnect.Unified/ApiActionName.cs` (empty) |
| SQL schema | `JobPortal` (script `672_JobPortal_Schema.sql`, not applied yet; `database.md`) |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\JobPortal\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/JobPortal/
  CatholicConnect.JobPortal.API/             host        namespace CatholicConnect.JobPortal.API
  CatholicConnect.JobPortal.Application/     business    namespace CatholicConnect.JobPortal.Application
  CatholicConnect.JobPortal.Infrastructure/  data layer  namespace CatholicConnect.JobPortal.Infrastructure
Source/Backend/tests/Services/JobPortal/
  CatholicConnect.JobPortal.API.Tests/            namespace CatholicConnect.JobPortal.API.Tests
  CatholicConnect.JobPortal.Application.Tests/    namespace CatholicConnect.JobPortal.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`. Never a reference to another service's project.

## 3. What exists (skeleton, no business code)

One feature named after the service, in every layer, all empty classes with no constructor parameters (the skeleton of `EventAcutis`, names swapped):

| Layer | Files |
|---|---|
| API | `Controllers/JobPortal/JobPortalController.cs` (`[ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]`, `[SwaggerTag]`, derives from `BaseController`), `Validators/JobPortal/JobPortalDTOValidator.cs`, `Constants/JobPortalSwaggerOperationDocs.cs`, `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/JobPortal/IJobPortalService.cs`, `Services/JobPortal/JobPortalService.cs`, `Constants/JobPortalMessageCatalog.cs` (`JobPortalErrorCodes`, `JobPortalMessages`, `JobPortalLogMessages`, empty) |
| Infrastructure | `Interfaces/JobPortal/IJobPortalRepository.cs`, `Repositories/JobPortal/JobPortalRepository.cs`, `Models/Input/JobPortal/JobPortalDTO.cs`, `Models/Output/JobPortal/JobPortalResult.cs`, `QueryText.cs`, `StoredProcedure.cs`, `Params.cs` (`Params.Common` and `Params.JobPortal`) |

`AddDIServicesSetup` registers: `IDapperHandler`, `IJobPortalRepository`, `IJobPortalService`, the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

## 4. Endpoints

None yet. Add a row per action when it is built (controller, action constant, route, verb, request DTO, result, stored procedure, `ActionId`, validator, tests):

| Controller | Action | Route | Verb | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|---|
| - | - | - | - | - | - | - | - |

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). Development: `ConnString` on `optionccom_parish`, `AuditLogDB` on `audits` (server, user and password `<set-locally>`). The JWT section is the same in every service (issuer `CatholicConnect`, audience `CatholicConnect.Clients`, the shared Development key): copy it from another service, never invent a key. Pilot, Staging and Live hold `<set-from-environment>` for the key and `<set-locally>` for the database login until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend.md` section 2.

## 6. Tests

`API.Tests` holds `Controllers/JobPortal/JobPortalControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text). `Application.Tests` is empty until the first service member exists. The gateway test `GatewaySettingsFilesTests.EveryEnvironment_RoutesJobPortalToPort5090` (`tests/Gateway`) checks the route in the four gateway settings files. A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/JobPortal/CatholicConnect.JobPortal.API --launch-profile http   # http://localhost:5090 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                  # then http://localhost:5080/job-portal/swagger/docs.json
```

## 8. Open items

- Purpose and design settled 2026-12-03: `Doc/Migration/JobPortal/README.md` (decisions JP-D1 to JP-D11, questions JP-Q1 to JP-Q5); phase plan `.claude/phases/JobPortal/PHASES.md` (JP0 to JP7, none started). This note changes only as a phase builds something.
- Token issuing (planned in JP0): Job Portal issues its own token after a CFR launch (`Authentication/AuthenticateLaunch`, the Diocese / Donor pattern) with its own audience `CatholicConnect.JobPortal` (JP-D8). Today the service only validates tokens (shared key, audience `CatholicConnect.Clients`) and fills `UserContextData` from their claims; the `job-portal` app has no sign-in (`frontend.md`). `[Authorize]` is added with the first endpoint.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/service-index.md` (endpoint count) for an endpoint or test, `../Platform/backend.md` sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.
