---
name: event-backend-architecture
description: How the Event microservice (CatholicConnect.Event, port 5085, gateway prefix /event) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Event API; update it in the same change.
---

# Event Service - Backend

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend/SKILL.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database/SKILL.md` next to this file; the frontend side is `frontend/SKILL.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Event` (display name "Event") |
| Port | **5085** (`http://localhost:5085`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/event` -> `http://localhost:5080/event/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `Event` (`GET http://localhost:5085/swagger/docs.json` returns `["Event"]`) |
| Log name / `LogName` | `Event` -> `serilogs/Event_.log` and the audit tables in `AuditLogDB` (see `database/SKILL.md`) |
| Action names | `ApiActionName.Event` in `CatholicConnect.Unified/ApiActionName.cs` (`SignIn`, `SwitchRole`, `GetSession`, `ChangePassword`) |
| SQL schema | `Event` |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Event\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/Event/
  CatholicConnect.Event.API/             host        namespace CatholicConnect.Event.API
  CatholicConnect.Event.Application/     business    namespace CatholicConnect.Event.Application
  CatholicConnect.Event.Infrastructure/  data layer  namespace CatholicConnect.Event.Infrastructure
Source/Backend/tests/Services/Event/
  CatholicConnect.Event.API.Tests/            namespace CatholicConnect.Event.API.Tests
  CatholicConnect.Event.Application.Tests/    namespace CatholicConnect.Event.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`; Application -> `CatholicConnect.EDCommon.Application` (the group library shared with Donor, `src/Shared/Common/EDCommon/`, no API of its own). Never a reference to another service's project.

## 3. What exists (the foundation of phase 0 and the empty feature skeleton)

The feature `Event` is still an empty skeleton in every layer (no constructor parameters); the feature `Authentication` is built (phase 0, `.claude/phases/Event/phase-0-foundation/`), mirrored from the Parish service:

| Layer | Files |
|---|---|
| API | `Controllers/Event/EventController.cs` (`[ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]`, `[SwaggerTag]`, derives from `BaseController`), `Validators/Event/EventDTOValidator.cs`, `Constants/EventSwaggerOperationDocs.cs`, `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/Event/IEventService.cs`, `Services/Event/EventService.cs`, `Contracts/Authentication/{IAuthenticationService,IJwtTokenGenerator}.cs`, `Services/Authentication/AuthenticationService.cs`, `Constants/EventMessageCatalog.cs` (`EventErrorCodes` empty, `EventMessages` 18 sign-in and password texts in Title Case, `EventLogMessages` 6), `Constants/EventFeature.cs` (`EventFeature` ids 1 to 22 and `AccessRight` Deny 0 / ReadWrite 1 / ReadOnly 2) |
| Infrastructure | `Interfaces/Event/IEventRepository.cs`, `Repositories/Event/EventRepository.cs`, `Models/Input/Event/EventDTO.cs`, `Models/Output/Event/EventResult.cs`, `Interfaces/Authentication/IAuthenticationRepository.cs`, `Repositories/Authentication/AuthenticationRepository.cs`, `Models/Input/Authentication/SignInDTO.cs` (`SignInDTO`, `SwitchRoleDTO`, `ChangePasswordDTO`), `Models/Output/Authentication/AccountBaseResult.cs` (account, roles, menu, session, token and sign-in results), `Constants/AuthenticationLimits.cs`, `QueryText.cs` (empty), `StoredProcedure.cs` (3 names), `Params.cs` (`Params.Common`, `Params.Authentication`, empty `Params.Event`) |
| API (security) | `Controllers/Authentication/AuthenticationController.cs`, `Security/JwtTokenGenerator.cs` (issues the token with the claims UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, ParishId; `JWTSetting`), `Security/FeatureAccessAttribute.cs` (`FeatureAccessAttribute` and `FeatureAccessFilter`, registered as a global MVC filter), `Validators/Authentication/{SignIn,SwitchRole,ChangePassword}DTOValidator.cs` |

`AddDIServicesSetup` registers: `IDapperHandler`, `IAuthenticationRepository`, `IEventRepository`, `IAuthenticationService`, `IEventService`, `IJwtTokenGenerator`, `FeatureAccessFilter` (and the filter on `MvcOptions`), `AddEDCommonSetup()` (the EDCommon library shared with Donor), the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

## 4. Endpoints

Authentication (`AuthenticationController`, `[Authorize]` except `SignIn`; every other controller of the service carries `[FeatureAccess(EventFeature.X)]`, checked by `FeatureAccessFilter` against `Event.usp_ModuleRight_GetAccess`). Add a row per action when it is built (controller, action constant, route, verb, request DTO, result, stored procedure, `ActionId`, validator, tests):

| Controller | Action | Route | Verb | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|---|
| Authentication | SignIn | `api/v1/Authentication/SignIn` | POST (anonymous) | `SignInDTO` (email, password) | `SignInResult` (token, user, roles, menu) | `Event.usp_Authentication_GetUser` | `SignInDTOValidator`, controller, service tests |
| Authentication | SwitchRole | `api/v1/Authentication/SwitchRole` | POST | `SwitchRoleDTO` (roleId) | `SignInResult` (new token, menu of the role) | `Event.usp_Authentication_GetUser` | `SwitchRoleDTOValidator`, controller, service tests |
| Authentication | GetSession | `api/v1/Authentication/GetSession` | GET | - | `SessionResult` (user, roles, menu, read fresh) | `Event.usp_Authentication_GetUser` | controller, service tests |
| Authentication | ChangePassword | `api/v1/Authentication/ChangePassword` | POST | `ChangePasswordDTO` | `ResultArgs` | `Event.usp_Authentication_ChangePassword` | `ChangePasswordDTOValidator`, controller, service tests |

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). The JWT section is the same in every service: copy it from another service, never invent a key. Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend/SKILL.md` section 3.

## 6. Tests

`API.Tests` (32 tests on 2026-11-13) holds `Controllers/Event/EventControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text), `Controllers/Authentication/AuthenticationControllerTests.cs`, `Validators/Authentication/AuthenticationValidatorTests.cs` and `Security/SecurityTests.cs` (anonymous refused, token claims, Read Only and Deny refused by the filter). `Application.Tests` (29 tests) holds `Services/Authentication/AuthenticationServiceTests.cs`. End to end: `.claude/phases/Event/phase-0-foundation/e2e-phase0.ps1` (36 cases direct against the API and a local database). A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/Event/CatholicConnect.Event.API --launch-profile http   # http://localhost:5085 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/event/swagger/docs.json
```

## 8. Open items

- The features and endpoints of this service are the phases of `.claude/phases/Event/PHASES.md` (checklist `Doc/Migration/Event/MAPPING.md`, decisions `Doc/Migration/Event/README.md`).
- Token issuing (settled by decision EV2): the Event service issues the tokens of Event portal staff (`JwtTokenGenerator`, same claims as Parish; who may sign in: `dbo.UserDetails.HasEventPortalAccess = 1` or the administrator of the parish). Participants of an event and donors are separate identities (decision EV3) and are not built yet (phases 5 and 8). The gateway route `/event` has not been run through the end-to-end script yet (direct on 5085 only).
- The scripts 077 to 079 are applied to a local scratch database only; the development database still needs them.
- Sign-in has no lockout or rate limit (same open item as the other portals).

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../../Platform/backend/SKILL.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `../README.md`). If the code and this note disagree, the code wins: fix the note.
