---
name: diocese-backend-architecture
description: How the Diocese microservice (CatholicConnect.DioceseService, port 5083, gateway prefix /diocese) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Diocese API; update it in the same change.
---

# Diocese Service - Backend

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend/SKILL.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database/SKILL.md` next to this file; the frontend side is `frontend/SKILL.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Diocese` (display name "Diocese") |
| Port | **5083** (`http://localhost:5083`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/diocese` -> `http://localhost:5080/diocese/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `Diocese` (`GET http://localhost:5083/swagger/docs.json` returns `["Diocese"]`) |
| Log name / `LogName` | `Diocese` -> `serilogs/Diocese_.log` and the audit tables in `AuditLogDB` (see `database/SKILL.md`) |
| Action names | `ApiActionName.Diocese` in `CatholicConnect.Unified/ApiActionName.cs` (empty) |
| SQL schema | `Diocese` |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Diocese\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/Diocese/
  CatholicConnect.DioceseService.API/             host        namespace CatholicConnect.Diocese.API
  CatholicConnect.DioceseService.Application/     business    namespace CatholicConnect.Diocese.Application
  CatholicConnect.DioceseService.Infrastructure/  data layer  namespace CatholicConnect.Diocese.Infrastructure
Source/Backend/tests/Services/Diocese/
  CatholicConnect.DioceseService.API.Tests/            namespace CatholicConnect.Diocese.API.Tests
  CatholicConnect.DioceseService.Application.Tests/    namespace CatholicConnect.Diocese.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`; Application -> `CatholicConnect.DPCommon.Application` (the group library shared with Parish, `src/Shared/Common/DPCommon/`, no API of its own). Never a reference to another service's project.

## 3. What exists (skeleton, no business code)

One feature named after the service, in every layer, all empty classes with no constructor parameters:

| Layer | Files |
|---|---|
| API | `Controllers/Diocese/DioceseController.cs` (`[ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]`, `[SwaggerTag]`, derives from `BaseController`), `Validators/Diocese/DioceseDTOValidator.cs`, `Constants/DioceseSwaggerOperationDocs.cs`, `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/Diocese/IDioceseService.cs`, `Services/Diocese/DioceseService.cs`, `Constants/DioceseMessageCatalog.cs` (`DioceseErrorCodes`, `DioceseMessages`, `DioceseLogMessages`, empty) |
| Infrastructure | `Interfaces/Diocese/IDioceseRepository.cs`, `Repositories/Diocese/DioceseRepository.cs`, `Models/Input/Diocese/DioceseDTO.cs`, `Models/Output/Diocese/DioceseResult.cs`, `QueryText.cs`, `StoredProcedure.cs`, `Params.cs` (`Params.Common` and `Params.Diocese`) |

`AddDIServicesSetup` registers: `IDapperHandler`, `IDioceseRepository`, `IDioceseService`, `AddDPCommonSetup()` (the DPCommon library shared with Parish), the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

## 4. Endpoints

None yet. Add a row per action when it is built (controller, action constant, route, verb, request DTO, result, stored procedure, `ActionId`, validator, tests):

| Controller | Action | Route | Verb | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|---|
| - | - | - | - | - | - | - | - |

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). The JWT section is the same in every service: copy it from another service, never invent a key. Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend/SKILL.md` section 3.

## 6. Tests

`API.Tests` holds `Controllers/Diocese/DioceseControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text). `Application.Tests` is empty until the first service member exists. A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/Diocese/CatholicConnect.DioceseService.API --launch-profile http   # http://localhost:5083 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/diocese/swagger/docs.json
```

## 8. Open items

- The purpose, features and endpoints of this service are to be supplied by the owner; nothing is invented here.
- Token issuing is undecided (`.claude/architecture/Platform/backend/SKILL.md` section 7); until then `[Authorize]` is added with the first endpoint.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../../Platform/backend/SKILL.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `../README.md`). If the code and this note disagree, the code wins: fix the note.
