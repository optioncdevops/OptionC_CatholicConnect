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

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`, **`CatholicConnect.DPCommon.Application`** (since JP0, 2026-12-03, only for the CFR launch client `ICfrLaunchClient` registered by `AddDPCfrLaunchSetup`; `AddDPCommonSetup` is not called); Infrastructure -> `CatholicConnect.Persistence`. Never a reference to another service's project. The group-library rule of `backend-api-standards` section 19 names Diocese, Parish and Congregation as DPCommon users; this reference is the same exception ParishAcutis makes for EDCommon (open item, section 8).

## 3. What exists

**Phase JP0, sign-in (2026-12-03):** the `Authentication` feature.

| Layer | Files |
|---|---|
| API | `Controllers/Authentication/AuthenticationController.cs` (`[Authorize]`; AuthenticateLaunch is `[AllowAnonymous]`), `Validators/Authentication/CfrLaunchDTOValidator.cs`, `ChooseAccountDTOValidator.cs`, `Security/JwtTokenGenerator.cs` (claims: UserId = Job Portal account id, UserName, Email, names, PortalRole only: the source role and the places are not in the token and are re-read by account id, JP0 security review; the token expires `AccessTokenMinutes` after the session start `SessionStartedAt`, never later, and none is issued once the session has ended), `Security/PublicRateLimit.cs` (`CredentialsPolicy` on AuthenticateLaunch: a fixed 60-second window per client address, `RateLimit:CredentialPermitLimit`, default 20; Donor's pattern; 429 with `JobPortalMessages.TooManyRequests`), `Constants/JobPortalSwaggerOperationDocs.cs` (nested `Authentication`) |
| Application | `Contracts/Authentication/IAuthenticationService.cs`, `IJwtTokenGenerator.cs`, `Services/Authentication/AuthenticationService.cs`, `Constants/JobPortalMessageCatalog.cs` (sign-in messages in sentence case, log templates) |
| Infrastructure | `Interfaces/Authentication/IAuthenticationRepository.cs`, `Repositories/Authentication/AuthenticationRepository.cs` (`IDapperHandler` for `JobPortal.usp_Account_Manage`, `IEdDapperHandler` for one read-only query on `optionccom_ed`), `Models/Input/Authentication/CfrLaunchDTO.cs`, `ChooseAccountDTO.cs`, `Models/Output/Authentication/AccountResult.cs`, `OrganizationUserResult.cs`, `SignInResult.cs` (`TokenResult` -> `SignInResult` -> `LaunchSignInResult`), `Enums/JobPortalEnums.cs` (`JobPortalRole`, `AccountSource`), `Constants/AuthenticationLimits.cs`, `StoredProcedure.AccountManage`, `QueryText.OrganizationUsersByEmail`, `Params.Authentication` |

How the sign-in works: CFR code -> `ICfrLaunchClient.ExchangeCodeAsync` (e-mail; longer than 255 characters or not ASCII: 403 before any lookup) -> the organization users of the e-mail read from `optionccom_ed` -> `JobPortal.usp_Account_Manage` ActionId 1 inserts or refreshes every account of the e-mail (parish database users, parishioners without a sign-in row, organization users) with its portal role from `JobPortal.PosterRole` -> no account: 403 (JP-D2) -> otherwise a token for the first account (Poster roles first; ActionId 1 stamps the session start on it) and `RequiresChoice` when there are several. The account is re-read by id (`GetSession`, ActionId 2) instead of being trusted from the token, through `JobPortal.fn_AccountCurrent()` (script `675`): an account whose source user is locked, deleted, deactivated, or changed role, parish or e-mail stops at once without a new launch (an organization user of `optionccom_ed` is checked at each launch only, so at most one session late). ChooseAccount reaches only the accounts of the same e-mail (ActionId 3) and its token keeps the end of the launch's session: switching never extends a session (no endless refresh); an ended session answers 401 "Your Job Portal session has ended...".

**The skeleton** (2026-12-02) is kept: one feature named after the service, in every layer, all empty classes with no constructor parameters (the skeleton of `EventAcutis`, names swapped):

| Layer | Files |
|---|---|
| API | `Controllers/JobPortal/JobPortalController.cs` (`[ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]`, `[SwaggerTag]`, derives from `BaseController`), `Validators/JobPortal/JobPortalDTOValidator.cs`, `Constants/JobPortalSwaggerOperationDocs.cs`, `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/JobPortal/IJobPortalService.cs`, `Services/JobPortal/JobPortalService.cs`, `Constants/JobPortalMessageCatalog.cs` (`JobPortalErrorCodes`, `JobPortalMessages`, `JobPortalLogMessages`, empty) |
| Infrastructure | `Interfaces/JobPortal/IJobPortalRepository.cs`, `Repositories/JobPortal/JobPortalRepository.cs`, `Models/Input/JobPortal/JobPortalDTO.cs`, `Models/Output/JobPortal/JobPortalResult.cs`, `QueryText.cs`, `StoredProcedure.cs`, `Params.cs` (`Params.Common` and `Params.JobPortal`) |

`AddDIServicesSetup` registers: `IDapperHandler`, `IEdDapperHandler` (`EdConnString`, read only), `IJobPortalRepository`, `IAuthenticationRepository`, `IJobPortalService`, `IAuthenticationService`, `IJwtTokenGenerator`, the CFR launch client (`AddDPCfrLaunchSetup`, section `CfrSync`), the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

## 4. Endpoints

Routes are `api/v1/{Controller}/{Action}`, through the gateway `/job-portal/api/v1/...`.

| Controller | Action | Verb | Auth | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|---|
| Authentication | AuthenticateLaunch | POST | anonymous | `CfrLaunchDTO` | `LaunchSignInResult`; 401 CFR refused, 403 no account or a non-ASCII e-mail, 429 rate limit | QueryText.OrganizationUsersByEmail (optionccom_ed), `usp_Account_Manage` 1 | controller, validator, service |
| Authentication | GetSession | GET | token | - | `AccountResult`; 401 account inactive | `usp_Account_Manage` 2 | controller, service |
| Authentication | GetAccounts | GET | token | - | `AccountResult[]`; 401 | `usp_Account_Manage` 3 | controller, service |
| Authentication | ChooseAccount | POST | token | `ChooseAccountDTO` | `SignInResult` (expires with the session); 401 session ended; 404 not an account of the same e-mail | `usp_Account_Manage` 3 | controller, validator, service |

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString`, `EdConnString` (since JP0: `optionccom_ed`, read only) and `AuditLogDB`, `JWTSetting`, `CfrSync` (since JP0: `BaseUrl`, and `ClientId` / `ClientSecret` of the Job Portal product in CFR, `<set-from-environment>` everywhere until the CFR team supplies them, question JP-Q5), `SMTPMailConfig`, `ApplicationFilePath`, and in Development `RateLimit:CredentialPermitLimit` 1000 so local tests are not throttled; elsewhere the default 20 per minute applies). Development: `ConnString` on `optionccom_parish`, `AuditLogDB` on `audits` (server, user and password `<set-locally>`; to run locally give them as environment variables `ConnectionStrings__ConnString`, `ConnectionStrings__EdConnString`, `ConnectionStrings__AuditLogDB`). The JWT section has the shared issuer `CatholicConnect` and the shared Development key, and **its own audience `CatholicConnect.JobPortal`** (JP-D8, 2026-12-03): never invent a key. Pilot, Staging and Live hold `<set-from-environment>` for the key and `<set-locally>` for the database login until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend.md` section 2.

## 6. Tests

`API.Tests` (32 tests, 2026-12-03) holds `Controllers/JobPortal/JobPortalControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text), `Controllers/Authentication/AuthenticationControllerTests.cs`, `Validators/Authentication/{CfrLaunch,ChooseAccount}DTOValidatorTests.cs` and `Security/JwtTokenGeneratorTests.cs` (audience, claims, session end). `Application.Tests` (19) holds `Services/Authentication/AuthenticationServiceTests.cs` (every outcome, the refusals included). End to end: `Source/Tests/E2E/JobPortal/phase-0-foundation/e2e-phase0.ps1` (13 cases, run directly on the http profile and through the gateway with the API on its https profile); database: `Source/Tests/Database/JobPortal/phase-0-foundation/db-test-675-account-source.sql` (16 cases, rolled back; it replaces `db-test-674-account.sql`, which matches the procedure of `674` only). The gateway test `GatewaySettingsFilesTests.EveryEnvironment_RoutesJobPortalToPort5090` (`tests/Gateway`) checks the route in the four gateway settings files. A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/JobPortal/CatholicConnect.JobPortal.API --launch-profile http   # http://localhost:5090 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                  # then http://localhost:5080/job-portal/swagger/docs.json
```

## 8. Open items

- Purpose and design: `Doc/Migration/JobPortal/README.md` (decisions JP-D1 to JP-D21, questions JP-Q1 to JP-Q6); phase plan and status `.claude/phases/JobPortal/PHASES.md`.
- The real CFR launch needs the Job Portal product in CFR and its client id and secret (JP-Q5); until then AuthenticateLaunch with a real code answers 500 ("CFR launch not configured", logged).
- The posting roles are the JP-Q1 proposal (seed rows of `JobPortal.PosterRole`), on hold for the owner.
- The DPCommon reference for the CFR launch client (section 2): the client exists twice (DPCommon and EDCommon); moving one copy to `CatholicConnect.Unified` would let JobPortal drop the reference.
- No rate limit on the anonymous AuthenticateLaunch (as Diocese and Parish): the code is one-time and checked by CFR.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/service-index.md` (endpoint count) for an endpoint or test, `../Platform/backend.md` sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.
