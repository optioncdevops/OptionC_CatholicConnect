# Congregation Service - Backend

> **Scope:** How the Congregation microservice (CatholicConnect.Congregation, port 5087, gateway prefix /congregation) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Congregation API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`.

**Origin.** The Congregation portal API of the Religious Congregations module (`Doc/Migration/ReligiousCongregation/README.md` section 10). It was built in the Diocese service from RC6 to RC9 (a second JWT scheme `Congregation`, decision RC16) and moved into this, the seventh, backend service in **RC10 (2026-11-23, owner decision)**: its own service on the same database `optionccom_parish`, with the same project structure and rules as Diocese and Parish (one feature folder per controller, controllers renamed to feature names, server-side menu and rights in `Congregation.ModuleFeature` / `Congregation.ModuleRight` with a `FeatureAccessFilter`, SQL objects used only by this service in the schema `Congregation`). The phase files are `.claude/phases/ReligiousCongregation/`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Congregation` (display name "Congregation") |
| Port | **5087** (`http://localhost:5087`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/congregation` -> `http://localhost:5080/congregation/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding; in all four gateway settings files: Development upstream `https://localhost:5087` like the other Development entries, Pilot / Staging / Live `http://localhost:5087`) |
| Swagger document / `SwaggerModuleDoc` | `Congregation` (`GET http://localhost:5087/swagger/docs.json` returns `["Congregation"]`; through the gateway `http://localhost:5080/congregation/swagger/docs.json`) |
| Log name / `LogName` | `Congregation` -> `serilogs/Congregation_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.Congregation` in `CatholicConnect.Unified/ApiActionName.cs` (64 names: the 58 of RC10 and the 6 Seminary names of 2026-11-30); RC10 removed the 13 portal-only names from `ApiActionName.Diocese` (GetPresences, GetPresence, GetUsers, GetUser, SaveUser, UpdateUser, DeactivateUser, ResetUserPassword, TransferMember, GetTransferHistory, SaveMemberFormation, DeleteMemberFormation, ProposeParish) |
| SQL schema | `Congregation` (script 440), in the database `optionccom_parish` (see `database.md`) |
| File folder | `ApplicationFilePath:Doc_BasePath` = the common document folder of every app (Development `D:\CatholicConnectData\`, the same in every service; empty in Pilot, Staging and Live until the deployment provides it); this service's files live in its portal folder `{Doc_BasePath}\Congregation`, set in code (`AddFileHandlerSetup(configuration, FilePortalFolder.Congregation)`, `../Platform/backend.md` section 2.9). No portal feature stores files yet |
| JWT | `JWTSetting:Audience` = `CatholicConnect.Clients.Congregation` (same issuer `CatholicConnect` and same Development key as the other services); see section 3 |

## 2. Projects and namespaces

```
Source/Backend/src/Services/Congregation/
  CatholicConnect.Congregation.API/             host        namespace CatholicConnect.Congregation.API
  CatholicConnect.Congregation.Application/     business    namespace CatholicConnect.Congregation.Application
  CatholicConnect.Congregation.Infrastructure/  data layer  namespace CatholicConnect.Congregation.Infrastructure
Source/Backend/tests/Services/Congregation/
  CatholicConnect.Congregation.API.Tests/            namespace CatholicConnect.Congregation.API.Tests
  CatholicConnect.Congregation.Application.Tests/    namespace CatholicConnect.Congregation.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`; Application -> `CatholicConnect.DPCommon.Application` and Infrastructure -> `CatholicConnect.DPCommon.Infrastructure` (the group library shared with Diocese and Parish, `src/Shared/Common/DPCommon/`, no API of its own; this service uses its constants, enums, body DTOs, form validators, the static `MapRefusal` helpers and the congregation report repository). Never a reference to another service's project.

## 3. What exists

Twelve features, each in its own folder in every layer: Authentication, Dashboard, Presence, House, Member, Formation, Assignment, Absence, Work, Parish, User, Report.

| Layer | Files |
|---|---|
| API | `Controllers/{F}/{F}Controller.cs`; `Validators/{F}/{F}Validators.cs` (Dashboard has none); `Security/JwtTokenGenerator.cs` (`IJwtTokenGenerator`: signs the congregation token with the shared `JWTSetting`), `Security/FeatureAccessAttribute.cs` (`[FeatureAccess(CongregationFeature.X)]`, `ProvincialOnly`, and the global `FeatureAccessFilter`), `Security/CongregationAudience.cs` (`AddCongregationAudienceCheck`: the host stops at start-up unless `JWTSetting:Audience` ends with `.Congregation`); `Constants/CongregationSwaggerOperationDocs.cs` (one nested class per controller); `ServiceExtension.cs`, `Program.cs` (the template plus `AddCongregationAudienceCheck` before `AddAuthenticationSetup`), `GlobalUsings.cs` |
| Application | `Contracts/{F}/I{F}Service.cs` (+ `Contracts/Authentication/IJwtTokenGenerator.cs`), `Services/{F}/{F}Service.cs`, `Constants/CongregationMessageCatalog.cs` (`CongregationErrorCodes` (empty), `CongregationMessages`, `CongregationLogMessages`), `Constants/CongregationFeature.cs` (`CongregationFeature` = `Congregation.ModuleFeature` ids, `AccessRight` 0 Deny / 1 Read/Write / 2 Read Only, `FeatureAccessRequest`) |
| Infrastructure | `Interfaces/{F}/I{F}Repository.cs`, `Repositories/{F}/{F}Repository.cs` (no Report repository: the report uses DPCommon's `ICongregationReportRepository`), `Models/Input/{F}/{F}DTO.cs`, `Models/Output/{F}/{F}Result.cs` (+ `Models/Output/Lookup/LookupResult.cs`), `Constants/{CongregationPortalLimits,AuthenticationLimits,PasswordResetLimits}.cs` (`CongregationPortalLimits` keeps its name because DPCommon already has `CongregationLimits`), `QueryText.cs` (empty), `StoredProcedure.cs`, `Params.cs` (`database.md` section 3) |

**Renamed in RC10** (from the Diocese portal code): `CongregationAuthentication*` -> `Authentication*`, `Portal{X}*` -> `{X}*` (for example `PortalMemberService` -> `MemberService`, `PortalMemberDTO` -> `MemberDTO`), `ICongregationTokenGenerator` -> `IJwtTokenGenerator`, `CongregationAccountResult` -> `AccountResult`, `CongregationSignInResult` -> `SignInResult`, `CongregationPortalMessages` -> `CongregationMessages`, `PortalSummaryQueryDTO` -> `ReportSummaryQueryDTO` (and the Away / AssignmentEnding queries), `PortalMemberOutcome` -> `MemberOutcome`. The old `ICongregationPortalRepository` (dashboard, presences and house options of one procedure) is split into `IDashboardRepository`, `IPresenceRepository` and `IHouseRepository.GetHouseOptionsAsync`.

`AddDIServicesSetup` registers: `IDapperHandler`; 11 repositories (Authentication, Dashboard, Presence, House, Member, Formation, Assignment, Absence, Work, Parish, User) and 12 services (the same plus Report), scoped; from DPCommon only what this API uses, registered one by one (it does not call `AddDPCommonSetup()`, so it needs no Excel registration for the DPCommon Institutions import; the note said it did): `ICongregationReportRepository`, `IOwnerSeminaryRepository` / `IOwnerSeminaryService` (the Seminaries page, 2026-11-30) and the DPCommon validators (`AddValidatorsFromAssembly(typeof(DPCommonExtension).Assembly)`; the assembly scan also registers the DPCommon form validators of later features, such as the Institutions ones of 2026-11-27, unused here); `IJwtTokenGenerator` -> `JwtTokenGenerator`; `FeatureAccessFilter` (scoped, global, order -1000, so it runs before the FluentValidation filter); the FluentValidation validators of the assembly; mail (`SMTPMailConfig`, sending off); `PasswordResetSetting` (section `PasswordReset`); the file handler (`ApplicationFilePath`).

**Token and access check.** There is one JWT scheme, the default one of `AddAuthenticationSetup`, which validates the audience `CatholicConnect.Clients.Congregation`: a staff token is refused (401) here and a congregation token is refused by every other service (the audience rule, `../Platform/backend.md` section 2.5). This service issues the congregation tokens (`Authentication/SignIn`): claims `UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `CongregationId`, `ProvinceId` (0 none), `HouseId` (0 none), `PortalRole` (1 Provincial, 2 Local Superior); no `RoleId`, `DioceseId` or `ParishId` (`UserContextData` unchanged). Every controller is `[Authorize]` (only `SignIn`, `ForgotPassword`, `ResetPassword` anonymous) and carries `[FeatureAccess(CongregationFeature.X)]` (an action-level attribute wins), with `ProvincialOnly` where the RC15 role rule applies. `FeatureAccessFilter` -> `AuthenticationService.CheckFeatureAccessAsync(FeatureAccessRequest)`: re-reads the account (`Congregation.usp_Authentication_Manage` action 1): missing, inactive or locked 401; role, congregation, province or house changed since the token 401 "Your Access Has Changed. Please Sign In Again."; `ProvincialOnly` and a Local Superior 403 "Only A Provincial May Perform This Action."; then the role's right (`Congregation.usp_ModuleRight_Manage` action 1): GET / HEAD need Read Only or Read/Write, other verbs Read/Write, else 403 "You Do Not Have Permission To Perform This Action." (`ErrorMessages.Forbidden`). It replaces the Diocese `CongregationAccessAttribute` / `CongregationAccessFilter` / `CheckPortalAccessAsync` of RC6 to RC9.

**Scope.** Every repository takes the scope from `UserContextData` (`CongregationId`, `ProvinceId`, `HouseId`, `PortalRole` of the token; RC17); no action takes a congregation, province or house id from the client for its scope. A Local Superior works on the own house and its current residents.

## 4. Endpoints

**The endpoint table of this service is in `endpoints.md` next to this file (64 routes: 58 of RC10 with the old Diocese route of each, and Seminary 6 of 2026-11-30). Open it when you add, change or look for an endpoint; every endpoint change is made there.**

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json`: `ConnectionStrings` `ConnString` and `AuditLogDB` (Development: a Windows-authentication placeholder on `localhost`, database `optionccom_parish`, no password; the real development database comes through the environment variable `ConnectionStrings__ConnString`), `JWTSetting` (audience `CatholicConnect.Clients.Congregation`; `AccessTokenMinutes` not set, default 1440), `SMTPMailConfig` (mail off, `SendMailFlag` 0: the forgot-password, invite and reset links are logged as not sent), `PasswordReset:ResetUrl` (the reset page of the `congregation` app: `http://localhost:5187/reset-password` in Development, `<set-at-deployment>` elsewhere; it replaces the Diocese setting `CongregationPasswordReset:ResetUrl` of RC6, removed in RC10 with the named options), `ApplicationFilePath`. Pilot, Staging and Live hold `<set-from-environment>` / `<set-locally>` until the values are supplied. No `Cors` section (any origin, no credentials). Details: `../Platform/backend.md` section 2.8.

## 6. Tests

**In `tests.md` next to this file: the test inventory (121 API and 109 Application tests on 2026-11-30; 108 API after RC10), the layout and the database and e2e scripts.**

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/Congregation/CatholicConnect.Congregation.API --launch-profile http   # http://localhost:5087 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                              # then http://localhost:5080/congregation/swagger/docs.json
```

The portal e2e scripts (`Source/Tests/E2E/ReligiousCongregation/phase-6-*` to `phase-9-*`) run this API on :5087 with the Diocese API (:5083) and the ParishAcutis API (:5081), the database only through the environment. Gateway check of RC10: `/congregation/swagger/docs.json` = `["Congregation"]`, an anonymous `/congregation/api/v1/Dashboard/GetDashboard` = 401.

## 8. Open items

- Script `454_dbo_CongregationPortal_Drop.sql` (drops the old `dbo` portal procedures and function) is written but not applied: it needs the owner's go-ahead (`database.md`).
- The table-driven multi-feature test classes (`ScreenControllerTests`, `ScreenServicesTests`, `ReadAndUserServicesTests`, `CongregationControllerTests`) stay whole at the folder root; split them per feature folder (`tests.md`).
- Some XML comments still name the RC6 objects (the scheme "Congregation", `CongregationPasswordReset:ResetUrl`, `dbo.usp_CongregationAuthentication_Manage` / `dbo.usp_CongregationPasswordReset_Manage`) in `CongregationSwaggerOperationDocs.cs`, `IJwtTokenGenerator.cs`, `AuthenticationService.cs`, `UserService.cs`, `CongregationMessageCatalog.cs` (`ResetUrlMissing`), `IAuthenticationRepository.cs`, `AuthenticationRepository.cs`, `AuthenticationResult.cs`, `PasswordResetLimits.cs`: the code calls `Congregation.usp_*` and reads `PasswordReset:ResetUrl`; the comments are to be corrected.
- Feature 14 Reports is inactive (`IsActive` 0): the API answers `Report/*`, but the app has no Reports page yet (`frontend.md`).
- Mail is off: every link is logged as not sent until SMTP values are supplied.
- Inherited from RC6 / RC7 (`../Diocese/backend.md` history): the dashboard in-formation count costs about 5 reads per Active member not perpetually professed; the member `DesignationId` is the lowest active designation for religious.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (`endpoints.md`), registration, setting, port, route, dependency, test (`tests.md`), or an open item that is settled or new. **Also update the Platform note**: `../Platform/service-index.md` (endpoint count) for an endpoint or test, `../Platform/backend.md` sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `../README.md`). If the code and this note disagree, the code wins: fix the note.
