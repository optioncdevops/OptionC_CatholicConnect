# Catholic Connect - Backend

.NET 10 microservices behind a YARP gateway (code in `Source/Backend`), using Dapper, stored procedures and SQL Server. The Diocese service has 376 endpoints (including shared religious-person features and, since 2026-11-19, the guarded forwarder to the legacy OptionC Diocese API (91 allowed legacy endpoints), the all-ministries list and the notifications to parishes), ParishAcutis has 78, Parish has 556 across migration phases 0 to 9 and 12 to 14 (phase 14, 2026-11-19: Mass Requests, the Mass Request report and the Parish 360 View; 3 since Religious Congregations RC5), and Event has 170 across phases 0 to 9. Diocese, ParishAcutis, Parish, Event, Donor and Congregation are being built (Congregation: the Congregation portal API of the Religious Congregations module, its own service since RC10 (2026-11-23), 58 endpoints, moved out of the Diocese service; Donor: 190 endpoints; phase 9 MattMoney in testing (the MattMoney gateway behind `MattMoney:Enabled`: hosted page and signed return, stored-account charges, organisation registration and signed settings push, the daily job of the automatic instalments; tested against a fake MattMoney); phases 0 to 8 closed (phase 3: Make Donation, the signed payment callback behind a stub payment gateway, My Giving, Failed Donations, My Wishlist; phase 4: donor events, share links, trees; phase 5: Feedback and Donor Surveys (feedback with replies, surveys, Survey Settings, answering, reports with export, survey sharing); phase 6: Reports (Donor List, Top Donor List, Event Based, Organization Based, Donation By Family, Donation By Individuals, the Admin Failed Donations, Donor Groups; each paged and totalled in SQL with a server Excel export); phase 7: Dashboards (the Donor, Admin and Super Admin dashboards and the donor's notification bell, read from one procedure with the user and organisation of the token); phase 8: Parity Review and Close-out (coverage check, its own JWT audience, a rate limit on the anonymous credential and share-link calls; no new endpoint)), its own database `optionccom_ed`, scripts in `Source/Database/Optionccom_ed`); EventAcutis remains an empty skeleton. The Event payment provider is not configured yet.

Related documents: `Doc/Frontend/README.md` (the app that will call this API), `.claude/architecture/Platform/backend.md` (how the system works in detail), `.claude/architecture/Platform/database.md` (the data layer), `.claude/skills/backend-api-standards/SKILL.md` (how code must be written) and `.claude/skills/microservice-scaffold/SKILL.md` (adding a service).

## Layout

```
Source/Backend/
  CatholicConnect.slnx    solution
  .editorconfig           code style, enforced by the build
  Directory.Build.props   analyzers on (EnforceCodeStyleInBuild)
  src/Gateway/            CatholicConnect.Gateway - YARP reverse proxy + start page + Swagger UI + Scalar API reference
  src/Services/{Name}/    CatholicConnect.{Name}.API / .Application / .Infrastructure
  src/Shared/             CatholicConnect.Core (web/JWT/Swagger/FluentValidation/Serilog setup)
                          CatholicConnect.Persistence (Dapper handler for SQL Server)
                          CatholicConnect.Unified (constants, ResultArgs, AppEnvironment, helpers, mail, files)
  src/Shared/Common/      DPCommon (shared by Diocese, Parish and Congregation) and EDCommon (shared by Event and Donor): group libraries for code that two or more services share; each has .Application and .Infrastructure only,
                          no API and no port; the host registers it with AddDPCommonSetup() / AddEDCommonSetup() in ServiceExtension
                          (EDCommon also holds the CFR sync used by both: AddCfrSyncSetup(configuration) registers it; see .claude/architecture/Donor/backend.md)
                          (the CFR list takes an optional status tab filter, CfrSyncStatusFilter; script Optionccom_ed/041)
                          (CFR app-hub launch sign-in: Event and Donor each have an anonymous Authentication/AuthenticateLaunch { code };
                           ICfrLaunchClient in EDCommon exchanges the code at CFR with the same CfrSync settings; ICfrLaunchRouter sends a launch to the app signed in to last, or to the other app when the person has no access here, through a single-use hand-over,
                           CfrLaunch settings, scripts Optionccom_ed/043 dbo.usp_UserLastApp_Manage and 044 dbo.usp_CfrLaunchTransfer_Manage)
  tests/                  xUnit projects: one pair (API, Application) per service, tests/Shared (Unified, Core), tests/Shared/Common (DPCommon, EDCommon) and the gateway
Source/Database/          all SQL: 1.GoLiveScript (one-time) and 2.Script (numbered, re-runnable)
```

## Ports

| Service | Port | Gateway prefix |
|---|---|---|
| CatholicConnect.Gateway | 5080 | - (`/` start page, `/swagger`, `/scalar`) |
| CatholicConnect.ParishAcutis | 5081 | `/parish-acutis` |
| CatholicConnect.EventAcutis | 5082 | `/event-acutis` |
| CatholicConnect.Diocese | 5083 | `/diocese` |
| CatholicConnect.Parish | 5084 | `/parish` |
| CatholicConnect.Event | 5085 | `/event` |
| CatholicConnect.Donor | 5086 | `/donor` |
| CatholicConnect.Congregation | 5087 | `/congregation` |

Requests go through the gateway: `http://localhost:5080/{prefix}/api/v1/{Controller}/{Action}`. The next free port is 5088. Keep this table, the table in the scaffold skill, the root `README.md` and `.claude/architecture/Platform/backend.md` in step when a service is added or removed.

## Build, run and test

```
cd Source/Backend
dotnet build CatholicConnect.slnx --no-incremental
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http    # direct calls; use --launch-profile https behind the gateway (its development upstream is https://localhost:5081)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http
dotnet test CatholicConnect.slnx
```

The gateway and every service open a start page at `/` (every launch profile has `"launchUrl": ""`, present but empty): choose **Swagger UI** (`/swagger`) or **Scalar** (`/scalar`). These pages are served in every environment; outside Development CORS allows no origin until `Cors:AllowOrigin` is set (on the gateway: the frontend origins). The build must show 0 errors and 0 warnings: warnings are treated as errors and every analyzer rule in `.editorconfig` is an error. `net10.0` needs Visual Studio 2026 or the .NET 10 SDK.

## Settings

Every `appsettings.{Environment}.json` (Development, Pilot, Staging, Live) carries the SQL Server connection strings `ConnString` and `AuditLogDB`, the JWT issuer and audience, the JWT signing key, `SMTPMailConfig` and `ApplicationFilePath:Doc_BasePath`. Development uses Windows authentication on `localhost` and a generated development JWT key, so it starts without extra setup (the SQL Server itself is only needed once a repository runs a query). Pilot, Staging and Live hold `<set-locally>` / `<set-from-environment>` placeholders and the host refuses to start until the JWT key is supplied. Supply real values through user secrets or environment variables: `JWTSetting__SecurityKey`, `SMTPMailConfig__MPassword`, `SMTPMailConfig__SendMailFlag`, `ConnectionStrings__ConnString`, `ConnectionStrings__AuditLogDB`. The Diocese, ParishAcutis and Parish API projects have a `UserSecretsId`: their development connection string (the team's development database) is set with `dotnet user-secrets set "ConnectionStrings:ConnString" "..." --project src/Services/{S}/CatholicConnect.{S}.API`, never in a committed file (without it a service falls back to the committed `localhost` string and every call answers 500). These three services also issue the sign-in tokens of their own users; `JWTSetting:AccessTokenMinutes` (default 1440) is their lifetime. The Event API also issues participant tokens with the audience `{JWTSetting:Audience}.Participant`, so no staff endpoint accepts them, and it refuses to start when `JWTSetting:Audience` is empty. All services share the issuer and, per environment, the key; all but Donor share the audience `CatholicConnect.Clients`. **The Donor API has its own audience, `CatholicConnect.Donor`** (Donor is a separate system): it accepts only the tokens it issues, no other service accepts a Donor token, and a client gets its Donor token from the Donor API. Event and Donor rate-limit their anonymous sign-in and public calls per client address (settings `RateLimit:CredentialPermitLimit` and `RateLimit:PublicPermitLimit`, defaults 20 and 300 a minute; a refused call answers 429). The Event API's `EventPortal:PublicBaseUrl` (Development `http://localhost:5182/`, the `event-acutis` app) and `EventPortal:RequireVerifiedEmail` (false while mail is off) are public values. The Diocese API has the `LegacyDioceseApi` section (the legacy OptionC Diocese API it forwards the school pages to: `BaseUrl` `http://localhost:5012` in Development and `<set-at-deployment>` elsewhere, `TimeoutSeconds` 100, `TokenMinutes` 10 (held between 1 and 60); the link of each diocese to its legacy diocese is not a setting but a row of `dbo.LegacyDioceseXref`, and each diocese account works in the legacy system as its own legacy login, a row of `dbo.LegacyUserXref` created on its first school page (owner decision O17, script 156, which replaced the columns `dbo.Diocese.LegacyDioceseId` / `LegacyUserId` of O15); a diocese is linked by the ParishAcutis create, by the Diocese API's background sync worker (owner decision O18), by the one-time match `Source/Database/1.GoLiveScript/006_dbo_LegacyXrefMatch.sql` or by hand: `INSERT dbo.LegacyDioceseXref (DioceseId, LegacyDioceseId) VALUES (<our diocese id>, <legacy id>);` (unlink: `DELETE dbo.LegacyDioceseXref WHERE DioceseId = <our diocese id>;`)); its `SigningKey` (the legacy API's `JWTSetting:SecurityKey`, for the school-page forwarder) is set only with `dotnet user-secrets set "LegacyDioceseApi:SigningKey" "..."` or the environment variable `LegacyDioceseApi__SigningKey`, never in a committed file. The Diocese API project references Yarp.ReverseProxy 2.3.0 for this forwarder (`AddHttpForwarder()`). The legacy API takes the diocese from its `dioceseId` and `siteLoginId` parameters, so the forwarder always replaces them with the linked legacy diocese and the account's own legacy login; the legacy signing key is shared by 10 legacy OptionC services and committed in the legacy repository, so its rotation (per environment, ideally a dedicated key) is open with the legacy team.

Since owner decision O16 (2026-11-20) the ParishAcutis API carries the `LegacyDioceseApi` section too (`BaseUrl` `http://localhost:5012` in Development and `<set-at-deployment>` elsewhere, `TokenMinutes` 10, `SyncTimeoutSeconds` 15), and the Diocese API gained `SyncTimeoutSeconds`: a diocese or parish created, updated or deleted in Catholic Connect (the Acutis screens, the Diocese portal's parishes, parish import and Diocese Profile, the Parish portal's Church Profile) is created, updated or soft-deleted in the legacy OptionC database through the legacy API, and the Diocese API gives each diocese account its own legacy login (shared client `CatholicConnect.Core/LegacyDioceseApi/LegacyDioceseSyncClient.cs`, `.claude/architecture/Platform/backend.md` item 12a). Since owner decision O18 (2026-11-23) a save only queues its copy in `dbo.LegacySyncQueue` (script 157) and a background worker of the Diocese API makes the legacy calls and retries failures (optional settings `QueueIntervalSeconds` 10, `QueueBatchSize` 20, `QueueMaxAttempts` 10, `RemovedUsersSweepMinutes` 15; the sweep disables the legacy logins of removed accounts); only a new Acutis diocese with its typed password and an account's first school page call the legacy API inline. The sync calls are signed with a separate key, `LegacyDioceseApi:SyncSigningKey` (the legacy `CatholicConnectSync:SigningKey`, at least 32 characters and different from `SigningKey`; `dotnet user-secrets set "LegacyDioceseApi:SyncSigningKey" "..."` or `LegacyDioceseApi__SyncSigningKey`, never committed): the Diocese API holds both keys, the ParishAcutis API only `SyncSigningKey`, and the Parish API holds no `LegacyDioceseApi` section and no key (it only queues; its section of O17 was removed).

## Shared helpers (`CatholicConnect.Unified`)

`ApiActionName`, `CommonMethods`, `ConversionHelper`, the Excel helpers (`Excel/ExcelWorkbookHelper`: import templates with BSoft.XlsxForge, uploads read in one pass; `Excel/ExcelListWriter`: exported lists written in one pass with the OpenXML SDK), `HashEncryption`, `UserContextData`, `AppLogger`, `HttpBearerTokenCache`, `DbDataType` and `DefaultValues`, the SMTP `MailService` and the file handler service. Swagger texts live in each service's `Constants/{Name}SwaggerOperationDocs.cs`; messages and log templates in each service's `Application/Constants/{Name}MessageCatalog.cs`.

## Mail and files

Every service has the `SMTPMailConfig` section; sending is off (`SendMailFlag` `"0"`). Every service has `ApplicationFilePath:Doc_BasePath`, **that service's own upload folder** (Development: `D:\CatholicConnectData\{Name}\`, except that the Diocese and Parish services share `D:\CatholicConnectData\DPCommon\`, decision P28 of the Parish migration, because the religious people of the DPCommon library are saved by one portal and read by the other; the other environments are empty until provided, and a service whose `Doc_BasePath` is empty throws on the first file operation).

## Database access

Dapper only (`IDapperHandler` in `CatholicConnect.Persistence`) on SQL Server. Each service's Infrastructure project has `QueryText.cs` (T-SQL text), `StoredProcedure.cs` (schema-qualified procedure names) and `Params.cs` (SQL parameter names in nested classes: `Params.Common`, with `ActionId` and the paging parameters, and `Params.{Controller}` per API controller). Tables and procedures are created by the numbered scripts in `Source/Database/2.Script`, in `dbo` (common to all services) or in the schema named after the owning service; the procedure action is selected by `@ActionId` taken from `DefaultNumber`. See `Source/Database/README.md`.

## Logging

Serilog writes to the console and to `serilogs/{Name}_.log` in each host folder (git-ignored); when `AuditLogDB` is reachable it also writes audit, error, warning and debug tables there (created automatically).

## Tests

Each service has `CatholicConnect.{Name}.API.Tests` and `CatholicConnect.{Name}.Application.Tests`; the shared code has `tests/Shared/CatholicConnect.Unified.Tests` and `CatholicConnect.Core.Tests`; the gateway has `CatholicConnect.Gateway.Tests`. A new controller, action, service or validator comes with its tests in the same change (rule 0.23 of the `backend-api-standards` skill). `dotnet test CatholicConnect.slnx` runs about 15,850 tests in 16 projects (2026-11-19: the last full run, during Parish phase 14, measured 15,825 with the Parish service at 4,524 API and 2,253 Application tests; the phase 14 review fixes then added 5 Parish Application tests (2,258) and the Diocese legacy link (owner decision O15) 7 Diocese Application and 13 ParishAcutis tests (the 13 ParishAcutis ones removed again on 2026-11-20, when the link left the Acutis API), not re-measured in a full run; after owner decision O18 (2026-11-23, the legacy sync moved to DPCommon) the Diocese service has 1,831 API and 1,188 Application tests, the ParishAcutis service 826 API and 463 Application, the Parish service 4,524 API and 2,259 Application, `CatholicConnect.Core.Tests` 268, `CatholicConnect.Unified.Tests` 804 and the DPCommon test project 159). The split of 2026-11-16 (9,088 tests then): 980 for the shared code and the gateway, 373 for the Diocese service (234 API, 139 Application), 1,015 for the ParishAcutis service (715 API, 300 Application), 6,570 for the Parish service (4,403 API, 2,167 Application), 121 in the DPCommon test project (the religious person service, its form validators and the registrations) and two in the EDCommon one (`tests/Shared/Common`) and one in each of the other three service API test projects (every controller and action has its Swagger text).

## Adding a service

Follow `.claude/skills/microservice-scaffold/SKILL.md`. Coding rules for the code inside a service are in `.claude/skills/backend-api-standards/SKILL.md`.
