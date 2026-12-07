# AI Assistant Service - Backend

> **Scope:** How the AI Assistant microservice (CatholicConnect.AIAssistant, port 5082, gateway prefix /ai-assistant) is built today - projects, namespaces, features, registrations, security, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the AI Assistant API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `AIAssistant` (display name "AI Assistant") |
| Purpose (owner decisions 2026-12-07) | the "AI Integration" module: an AI chat assistant for Diocese and Parish portal users. **All management is done only in the ParishAcutis portal UI**: customers (dioceses and parishes), API keys (platform key or client key), token limits and ledger, allowed users, usage history. The design documents are outside this repository: `D:\Project\OptionC_AIChatbotKit\CATHOLIC-CONNECT-AI-DESIGN.md` (the design source) |
| State (2026-12-07) | **first feature built: AI Customers (menu feature 19), 7 endpoints on 2 controllers** (section 4), behind the staff-access security of section 3. **Not built yet:** the chat endpoint for portal users, keys (feature 21), token budget and ledger endpoints, usage (20), providers and models (22), the Anthropic adapter, the master-key encryption, "Send Test Message", every frontend page and the chat panel. The skeleton `AIAssistantController` and `AIAssistantService` remain with no members. The SQL side (schema `AIAssistant`, scripts 001 to 014 (own folder `Source/Database/AIAssistant/`)) is written; see `database.md` |
| Port | **5082** (`http://localhost:5082`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/ai-assistant` (label "AI Assistant") -> `http://localhost:5080/ai-assistant/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding); entries in all four gateway `appsettings.{Development,Pilot,Staging,Live}.json` (Development upstream `https://localhost:5082`, the others `http`) |
| Swagger document / `SwaggerModuleDoc` | `AIAssistant` (`GET http://localhost:5082/swagger/docs.json` returns `["AIAssistant"]`) |
| Log name / `LogName` | `AIAssistant` -> `serilogs/AIAssistant_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.AIAssistant` in `CatholicConnect.Unified/ApiActionName.cs` (7 constants, one per action of section 4) |
| SQL schema | `AIAssistant` |
| Database | `ConnString` database is **`optionccom_parish`**, the same database as ParishAcutis (not `optionccom_ed`) |
| File folder | `ApplicationFilePath:Doc_BasePath` = the common document folder of every app (Development `D:\CatholicConnectData\`, the same in every service; empty in Pilot, Staging and Live until the deployment provides it); this service's files live in its portal folder `{Doc_BasePath}\AIAssistant`, set in code (`AddFileHandlerSetup(configuration, FilePortalFolder.AIAssistant)`, `../Platform/backend.md` section 2.9) |

## 2. Projects and namespaces

```
Source/Backend/src/Services/AIAssistant/
  CatholicConnect.AIAssistant.API/             host        namespace CatholicConnect.AIAssistant.API
  CatholicConnect.AIAssistant.Application/     business    namespace CatholicConnect.AIAssistant.Application
  CatholicConnect.AIAssistant.Infrastructure/  data layer  namespace CatholicConnect.AIAssistant.Infrastructure
Source/Backend/tests/Services/AIAssistant/
  CatholicConnect.AIAssistant.API.Tests/            namespace CatholicConnect.AIAssistant.API.Tests
  CatholicConnect.AIAssistant.Application.Tests/    namespace CatholicConnect.AIAssistant.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`. Never a reference to another service's project.

Shared code touched by the service: `CatholicConnect.Unified` `Constant.cs` (`SwaggerModuleDoc.AIAssistant`, `LogName.AIAssistant`), `ApiActionName.cs` (nested class `AIAssistant`, 7 constants), `Services/FilePortalFolder.cs` (`AIAssistant`); `CatholicConnect.slnx`; the four gateway settings files.

## 3. What exists

The skeleton feature `AIAssistant` (copied from the empty skeleton of a service that has since been removed: `AIAssistantController`, `AIAssistantService`, repository, DTO and result, all with no members) stays beside the first real feature, **AI Customers** (folders `AICustomer` and `StaffAccess`):

| Layer | Files |
|---|---|
| API | `Controllers/AICustomer/AICustomerController.cs` and `AICustomerUserController.cs` (both `[Authorize]` and `[StaffAccess(AIAssistantFeature.Customers)]`, one return line per action), `Validators/AICustomer/AICustomerValidators.cs` and `AICustomerUserValidators.cs` (FluentValidation, authoritative), `Constants/AIAssistantSwaggerOperationDocs.cs` (nested classes `AICustomer` and `AICustomerUser`), `Security/AIAssistantAudience.cs` and `Security/StaffAccessFilter.cs` (below), `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/AICustomer/IAICustomerService.cs`, `IAICustomerUserService.cs`, `Contracts/StaffAccess/IStaffAccessService.cs`; `Services/AICustomer/AICustomerService.cs`, `AICustomerUserService.cs`, `Services/StaffAccess/StaffAccessService.cs` (the only try/catch, `ResultArgs`, `AppLogger`); `Constants/AICustomerMessageCatalog.cs` (`AICustomerMessages`, `AICustomerLogMessages`, sentence case), `Constants/AIAssistantMessageCatalog.cs` (service-wide messages such as the staff-only refusal), `Constants/AIAssistantFeature.cs` (enum `AIAssistantFeature` Customers 19, Usage 20, Keys 21, Providers 22 = the `ParishAcutis.ModuleFeature` ids of script 013; enum `AccessRight` 0 Deny, 1 ReadWrite, 2 ReadOnly) |
| Infrastructure | `Repositories/AICustomer/AICustomerRepository.cs` (`usp_TenantAccount_Manage` ActionIds 1, 2, 4, 5, 6), `AICustomerUserRepository.cs` (`usp_TenantUser_Manage` 1, 2, 5), `Repositories/StaffAccess/StaffAccessRepository.cs` (`usp_StaffAccess_Check`) and their `I*` interfaces; `StoredProcedure.cs`, `Params.cs` (`Params.Common`, `Params.AICustomer`, `Params.AICustomerUser`, `Params.StaffAccess`), `QueryText.cs` (empty); DTOs with base-class inheritance (`AICustomerBaseDTO` -> `AICustomerDTO` / `AICustomerUpdateDTO`; `AICustomerBaseResult` -> `AICustomerItemResult` / `AICustomerAccountResult`) and `AICustomerLimits` (column lengths used by the validators) |

`AddDIServicesSetup` registers: `IDapperHandler`, the four repositories (`IAIAssistantRepository`, `IAICustomerRepository`, `IAICustomerUserRepository`, `IStaffAccessRepository`) and the four services (`Scoped`), `AddStaffAccessFilter()`, the FluentValidation validators of the assembly, the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`). `Program.cs` calls the shared `AddAuthenticationSetup` and then `AddAIAssistantAudiences`.

**Security (2026-12-07).**
- **Two audiences.** `Security/AIAssistantAudience.AddAIAssistantAudiences` makes the JWT scheme accept `JWTSetting:Audience` (the portal audience `CatholicConnect.Clients`, for the future Diocese and Parish chat) **and** every value of `JWTSetting:AdditionalAudiences`. The host refuses to start unless an audience ending `.ParishAcutis` is in `AdditionalAudiences` (an empty portal audience also stops it). A token of any other audience (for example Congregation) is refused with 401.
- **Staff only.** `StaffAccessFilter` is a global **authorization filter** (`IAsyncAuthorizationFilter`, order -1, so it runs before model binding, the automatic 400 and validation) that acts on `[StaffAccess(feature)]`. It refuses with 403 and the text "This page is only available to Acutis staff." any token whose `aud` claim does not end with `.ParishAcutis` (a portal user id is a different number space than `ParishAcutis.UserDetails` ids), then reads the right **fresh** through `AIAssistant.usp_StaffAccess_Check` on every request: GET and HEAD need Read only or Read/Write, any other verb Read/Write; no right, or an unknown, inactive or locked account, gives 403. A test asserts that every non-skeleton controller carries `[Authorize]` and `[StaffAccess]`.
- **Audit columns** (`CreatedBy`, `UpdatedBy`, `GrantedBy`, `RevokedBy`) always come from `UserContextData`, never from the request.

**Deviation from the scaffold skill (owner decision):** step 6b, the own frontend app `Source/Frontend/{kebab}` of the service, was deliberately **not** done. The management pages go into `Source/Frontend/parish-acutis` and the chat panel into the `diocese` and `parish` apps (`frontend.md`).

## 4. Endpoints

7 actions on 2 controllers (2026-12-07), through the gateway at `/ai-assistant/api/v1/{Controller}/{Action}`. Both controllers are `[Authorize]` and `[StaffAccess(AIAssistantFeature.Customers)]` (menu feature 19, Acutis staff only, section 3). Every outcome carries an explicit status code and a sentence-case message from the catalog. There is no `endpoints.md` for this service: the table is short and stays here.

| Controller | Action | Verb | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|
| AICustomer | `GetAICustomerList` | GET | `AICustomerQueryDTO` (paging, search, `TenantType`, `DioceseId`, `IsEnabled`, `Status`; sort `TenantName`, `BalanceTokens`, `UpdatedAt`) | `PagedResult<AICustomerItemResult>` | `AIAssistant.usp_TenantAccount_Manage` 5 | controller, validator, service |
| AICustomer | `GetAICustomerById` | GET | `AICustomerKeyDTO` (`Id`) | `AICustomerAccountResult`: the account, the latest consent, the keys (**never the key value**), the budgets and the allowed-user count; 404 when unknown | `usp_TenantAccount_Manage` 4 | controller, service |
| AICustomer | `SaveAICustomer` | POST | `AICustomerDTO` (`TenantType` 1 diocese / 2 parish, `DioceseId`, `ParishId`, and the shared settings of `AICustomerBaseDTO`) | 201 with the new id; 409 when the diocese or parish already has an account; 404 when the diocese or parish does not exist. **A parish account takes its diocese from `dbo.Parish`: the request value is ignored** | `usp_TenantAccount_Manage` 1 (the one-account rule is checked inside the insert transaction: Id -3 gives 409; -2 an invalid platform key gives 400) | controller, validator, service |
| AICustomer | `UpdateAICustomer` | PUT | `AICustomerUpdateDTO` (`Id` + the base settings) | 200; 404 when unknown | `usp_TenantAccount_Manage` 2 | controller, validator, service |
| AICustomerUser | `GetAICustomerUserList` | GET | `AICustomerUserQueryDTO` (paging, search, `AccountId`, `ParishId`, `OnlyAllowed`) | `PagedResult` of the candidate users in the scope of the customer, with their allowed flag | `AIAssistant.usp_TenantUser_Manage` 5 | controller, validator, service |
| AICustomerUser | `SaveAICustomerUsers` | POST | `AICustomerUserSetDTO` (`AccountId`, `UserIds`) | 200: replaces the allowed set; 404 for an unknown account | `usp_TenantUser_Manage` 2 | controller, validator, service |
| AICustomerUser | `UpdateAICustomerUser` | PUT | `AICustomerUserDTO` (`AccountId`, `UserId`, `IsAllowed`, `Language`) | 200: allow or stop one user; 404 when the user is outside the scope of the account | `usp_TenantUser_Manage` 1 | controller, validator, service |

**Planned, not built:** the chat endpoint for the portal audience, key management (feature 21), token budgets and ledger, usage (20), providers and models (22), "Send Test Message". The management ones need the Acutis audience and the right of their own feature through `StaffAccess`.

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). The JWT section carries the shared issuer and key (copy them from another service, never invent a key) **and, new on 2026-12-07, `JWTSetting:AdditionalAudiences`: `[ "CatholicConnect.Clients.ParishAcutis" ]` in all four environment files** (the staff audience; the host refuses to start without an audience ending `.ParishAcutis` in this list, section 3). `JWTSetting:Audience` stays `CatholicConnect.Clients` (the portal audience, for the chat). Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend.md` section 3. The master key for the client API keys (AES-GCM) is a setting to be added with the first key endpoint: it comes from user secrets or the environment, never from a committed file.

## 6. Tests

78 tests, all passing (2026-12-07). `Application.Tests` 34: `Services/AICustomer/AICustomerServiceTests.cs`, `AICustomerUserServiceTests.cs`, `Services/StaffAccess/StaffAccessServiceTests.cs`, hand-written `Services/Fakes.cs`. `API.Tests` 44: `Controllers/AICustomer/AICustomerControllerTests.cs`, `Validators/AICustomer/AICustomerValidatorTests.cs`, `Security/StaffAccessFilterTests.cs` (the refusal of a portal token, and that every non-skeleton controller carries `[Authorize]` and `[StaffAccess]`), `Security/AIAssistantAudienceTests.cs` (the start-up rule), `Controllers/AIAssistant/AIAssistantControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text), `Controllers/Fakes.cs`. Gateway: `GatewaySettingsFilesTests` has `EveryEnvironment_RoutesTheEightServices` (it lists the eight routed services, `ai-assistant` among them, since the EventAcutis route was removed on 2026-12-07) and `EveryEnvironment_RoutesAIAssistantToPort5082`. A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`). The SQL behaviour tests are in `Source/Tests/Database/AIAssistant/phase-1/` (`database.md` section 5).

**End-to-end check (2026-12-07, by hand, no stored script):** the service ran against the local scratch database `aiassistant_scratch` (SQLEXPRESS, connection string override) with hand-signed JWTs using the committed Development key. No token 401; Congregation audience 401; portal audience 403 (staff only); staff user without a right 403; Admin staff list 200; add 201, duplicate 409, unknown parish 404, invalid kind 400, viewer 403; get by id 200 and 404; update 200 and 404; user list 200, replace set 200 (4 users), allow one 200, out-of-scope user 404, unknown account 404; the audit columns held the user id of the token. The shared development database was not touched.

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/AIAssistant/CatholicConnect.AIAssistant.API --launch-profile http   # http://localhost:5082 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                       # then http://localhost:5080/ai-assistant/swagger/docs.json
```

## 8. Open items

- **Two token audiences (staff side settled 2026-12-07; portal side not built):** the service accepts `CatholicConnect.Clients` plus `JWTSetting:AdditionalAudiences` (`CatholicConnect.Clients.ParishAcutis`) and every management action is limited to Acutis staff tokens (section 3). The chat endpoints for Diocese and Parish users (portal audience, no `[StaffAccess]`) are not built; when they are, they must take user, diocese and parish only from the verified token. The same item is in `../Platform/backend.md` section 7 (item 24).
- **Acutis staff identity and rights:** Acutis staff accounts live in `ParishAcutis.UserDetails` (not `dbo.UserDetails`). The management rights are read fresh from `ParishAcutis.ModuleRight` by `AIAssistant.usp_StaffAccess_Check` (script 014): a deliberate read of the Acutis rights tables, the only place those rights are kept. The service has its own `AIAssistantFeature` enum (19 to 22); the `ParishAcutisFeature` enum of the ParishAcutis service is not extended.
- **Not built (nothing is invented here):** the chat endpoint for portal users, keys (feature 21) and the master-key encryption service (AES-GCM; the setting comes from user secrets or the environment), token budget and ledger endpoints, usage (20), providers and models (22), the Anthropic adapter (the only one planned for Phase 1), "Send Test Message", the retention job, all frontend pages and the chat panel.
- Token issuing: the Diocese, Parish and ParishAcutis services issue the tokens of their own users; this service issues none.
- **Review findings left open (2026-12-07, for the owner to decide):** the staff filter lets an action without `[StaffAccess]` through (a test fails for a controller without it, but the runtime default is open); the staff audience is matched by the `.ParishAcutis` suffix, not by equality with the configured value; switching `ApplyToChildParishes` off leaves the user grants of the child parishes in the table; free-text fields have a length rule but no control-character rule; the allowed-user ids travel as a comma list, not as JSON through `OPENJSON`; `AICustomerLimits` sits in `Models/Input` and the domain constants (`AIAssistantLanguage`, `AIAssistantKeyMode`, `AIAssistantTenantType`) are not yet enums in their own files.
- **Known failing test elsewhere (not caused by this service, not fixed, 2026-12-07):** `CatholicConnect.Unified.Tests` `LegacyDioceseApiSettingTests.Defaults_AreNotConfigured` fails (expected 100, actual 280); recorded in `../Platform/backend.md` section 7 item 20.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/service-index.md` (endpoint count) for an endpoint or test, `../Platform/backend.md` sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.
