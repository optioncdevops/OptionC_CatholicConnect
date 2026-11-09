---
name: parish-acutis-backend-architecture
description: How the Parish Acutis microservice (CatholicConnect.ParishAcutisService, port 5081, gateway prefix /parish-acutis) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Parish Acutis API; update it in the same change.
---

# Parish Acutis Service - Backend

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend/SKILL.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database/SKILL.md` next to this file; the frontend side is `frontend/SKILL.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `ParishAcutis` (display name "Parish Acutis") |
| Port | **5081** (`http://localhost:5081`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/parish-acutis` -> `http://localhost:5080/parish-acutis/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `ParishAcutis` (`GET http://localhost:5081/swagger/docs.json` returns `["ParishAcutis"]`) |
| Log name / `LogName` | `ParishAcutis` -> `serilogs/ParishAcutis_.log` and the audit tables in `AuditLogDB` (see `database/SKILL.md`) |
| Action names | `ApiActionName.ParishAcutis` in `CatholicConnect.Unified/ApiActionName.cs` (empty) |
| SQL schema | `ParishAcutis` |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\ParishAcutis\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/ParishAcutis/
  CatholicConnect.ParishAcutisService.API/             host        namespace CatholicConnect.ParishAcutis.API
  CatholicConnect.ParishAcutisService.Application/     business    namespace CatholicConnect.ParishAcutis.Application
  CatholicConnect.ParishAcutisService.Infrastructure/  data layer  namespace CatholicConnect.ParishAcutis.Infrastructure
Source/Backend/tests/Services/ParishAcutis/
  CatholicConnect.ParishAcutisService.API.Tests/            namespace CatholicConnect.ParishAcutis.API.Tests
  CatholicConnect.ParishAcutisService.Application.Tests/    namespace CatholicConnect.ParishAcutis.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`. Never a reference to another service's project.

## 3. What exists (skeleton, no business code)

One feature named after the service, in every layer, all empty classes with no constructor parameters:

| Layer | Files |
|---|---|
| API | `Controllers/ParishAcutis/ParishAcutisController.cs` (`[ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]`, `[SwaggerTag]`, derives from `BaseController`), `Validators/ParishAcutis/ParishAcutisDTOValidator.cs`, `Constants/ParishAcutisSwaggerOperationDocs.cs`, `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/ParishAcutis/IParishAcutisService.cs`, `Services/ParishAcutis/ParishAcutisService.cs`, `Constants/ParishAcutisMessageCatalog.cs` (`ParishAcutisErrorCodes`, `ParishAcutisMessages`, `ParishAcutisLogMessages`, empty) |
| Infrastructure | `Interfaces/ParishAcutis/IParishAcutisRepository.cs`, `Repositories/ParishAcutis/ParishAcutisRepository.cs`, `Models/Input/ParishAcutis/ParishAcutisDTO.cs`, `Models/Output/ParishAcutis/ParishAcutisResult.cs`, `QueryText.cs`, `StoredProcedure.cs`, `Params.cs` (`Params.Common` and `Params.ParishAcutis`) |

`AddDIServicesSetup` registers: `IDapperHandler`, `IParishAcutisRepository`, `IParishAcutisService`, the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

## 4. Endpoints

None yet. Add a row per action when it is built (controller, action constant, route, verb, request DTO, result, stored procedure, `ActionId`, validator, tests):

| Controller | Action | Route | Verb | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|---|
| - | - | - | - | - | - | - | - |

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). The JWT section is the same in every service: copy it from another service, never invent a key. Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend/SKILL.md` section 3.

## 6. Tests

`API.Tests` holds `Controllers/ParishAcutis/ParishAcutisControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text). `Application.Tests` is empty until the first service member exists. A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutisService.API --launch-profile http   # http://localhost:5081 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/parish-acutis/swagger/docs.json
```

## 8. Open items

- The purpose, features and endpoints of this service are to be supplied by the owner; nothing is invented here.
- Token issuing: the Diocese service issues the tokens of diocese users (`JwtTokenGenerator`, decision D1 of `Doc/Migration/DiocesePortal/README.md`); every service validates them with the shared key, and `UserContextData` is filled from their claims in every service. Which service issues the tokens of this service's own users is still open (`.claude/architecture/Platform/backend/SKILL.md` section 7). `[Authorize]` is added with the first endpoint.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../../Platform/backend/SKILL.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `../README.md`). If the code and this note disagree, the code wins: fix the note.
