# Parish Acutis Service - Backend

> **Scope:** How the Parish Acutis microservice (CatholicConnect.ParishAcutis, port 5081, gateway prefix /parish-acutis) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Parish Acutis API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `ParishAcutis` (display name "Parish Acutis") |
| Port | **5081** (`http://localhost:5081`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/parish-acutis` -> `http://localhost:5080/parish-acutis/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `ParishAcutis` (`GET http://localhost:5081/swagger/docs.json` returns `["ParishAcutis"]`) |
| Log name / `LogName` | `ParishAcutis` -> `serilogs/ParishAcutis_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.ParishAcutis` in `CatholicConnect.Unified/ApiActionName.cs` (Authentication, User, Lookup, SupportData, Diocese and Parish actions) |
| SQL schema | `ParishAcutis` |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\ParishAcutis\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/ParishAcutis/
  CatholicConnect.ParishAcutis.API/             host        namespace CatholicConnect.ParishAcutis.API
  CatholicConnect.ParishAcutis.Application/     business    namespace CatholicConnect.ParishAcutis.Application
  CatholicConnect.ParishAcutis.Infrastructure/  data layer  namespace CatholicConnect.ParishAcutis.Infrastructure
Source/Backend/tests/Services/ParishAcutis/
  CatholicConnect.ParishAcutis.API.Tests/            namespace CatholicConnect.ParishAcutis.API.Tests
  CatholicConnect.ParishAcutis.Application.Tests/    namespace CatholicConnect.ParishAcutis.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`. Never a reference to another service's project.

## 3. What exists

**Moved to `features.md` next to this file (same text, 2026-11-17, so that this note stays short): what the service has built so far, feature by feature, with the phase and date each arrived. Open it when you need to know how an existing feature works or where it lives; a change of that kind is made there.**

## 4. Endpoints

**The endpoint table of this service is in `endpoints.md` next to this file (same text, moved out on 2026-11-17 so that this note stays short). Open it when you add, change or look for an endpoint; every endpoint change is made there.**

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). The development connection string (database `optionccom_parish`) is in the API user-secrets (`UserSecretsId` in the csproj), never in a committed file. The JWT section is the same in every service: copy it from another service, never invent a key. Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend.md` section 3.

Phase 9 added two typed settings, bound in `ServiceExtension` and present in every `appsettings.{Development,Pilot,Staging,Live}.json`: `PasswordReset:ResetUrl` (the address of the frontend `/reset-password` page; the service appends `token=`) and `LoginTransfer:DioceseUrl` / `LoginTransfer:ParishUrl` (the FULL address of the auto-login page of each portal, `/auto-login` included, `http://localhost:5183/auto-login` and `http://localhost:5184/auto-login` in Development, `<set-at-deployment>` elsewhere; an empty value is a configuration fault: the transfer is refused with a 500 and nothing is created). The classes are `PasswordResetSetting` and `LoginTransferSetting` in `CatholicConnect.Unified`.

## 6. Tests

Religious Congregations RC6 (2026-11-20) counts: `API.Tests` 1,015 (`Controllers/CongregationUser/`, `Validators/CongregationUser/`, `Controllers/CongregationUserFakes.cs`) and `Application.Tests` 540 (`Services/CongregationUser/`); end-to-end `Source/Tests/E2E/ReligiousCongregation/phase-6-portal-foundation/e2e-rc6.ps1` 58 / 58 (this API on :5091, the Diocese API on :5093).

Religious Congregations RC0 part A (2026-11-19) counts: `API.Tests` 988 (+162: `Controllers/Congregation*/`, `Validators/Congregation*/`, `Security/CongregationAccessTests.cs` over the three controllers, `Controllers/CongregationFakes.cs`) and `Application.Tests` 523 (+84: `Services/Congregation*/`, `Services/CongregationFakes.cs`); end-to-end `Source/Tests/E2E/ReligiousCongregation/phase-0-master-and-requests/e2e-rc0.ps1` 31 / 31.
Diocese legacy school system link (2026-11-19, Diocese phase 11, owner decision O15): `Validators/Diocese/DioceseValidatorTests.cs` (both ids or none, each a positive whole number, the messages) and `Application.Tests/Services/Diocese/DioceseServiceTests.cs` (result -9 -> 409 on add and update, 500 on delete); counts `API.Tests` **836** and `Application.Tests` **442**; database test `Source/Tests/Database/Diocese/phase-11-optionc-diocese-api/db-test-152-legacy-link.sql` (`usp_Diocese_Manage` version 4, 18 of 18; `.claude/phases/Diocese/phase-11-optionc-diocese-api/TEST.md`).

Phase 9 (2026-11-13) counts: `API.Tests` 826 and `Application.Tests` 439 (the reset and sign-in-as services, controllers, validators, the three new anonymous actions, `CreateLoginTransfer` in the Diocese and Parish access tests); `Unified.Tests` 639 (`MailContents.PasswordResetLink`, `PasswordResetSetting`, `LoginTransferSetting`, `LoginTransferPortal`); end-to-end `e2e-phase9.ps1` 33 / 33 (`.claude/phases/ParishAcutis/phase-9-deferred-items/TEST.md`).

`API.Tests` (634 tests, 2026-11-10; the state rule changed 2 Parish validator tests into 4; phase 5 added `Controllers/UserRight/UserRightControllerTests.cs`, `Validators/UserRight/UserRightValidatorTests.cs`, `Security/UserRightAccessTests.cs` (the real filter and service against the real `UserRightController` attributes) and fakes in `Controllers/UserRightFakes.cs`; phase 4 added `Controllers/Parish/ParishControllerTests.cs` 29, `Validators/Parish/ParishValidatorTests.cs` 90, `Security/ParishAccessTests.cs` 42, fakes in `Controllers/ParishFakes.cs`; phase 3 added `Controllers/Diocese/DioceseControllerTests.cs` 26, `Validators/Diocese/DioceseValidatorTests.cs` 82, `Security/DioceseAccessTests.cs` 34, fakes in `Controllers/DioceseFakes.cs`): `Controllers/ParishAcutis/ParishAcutisControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text), `Controllers/Authentication/AuthenticationControllerTests.cs`, `Controllers/User/UserControllerTests.cs`, `Controllers/Lookup/LookupControllerTests.cs`, `Controllers/SupportData/SupportDataControllerTests.cs`, `Validators/SupportData/SupportDataValidatorTests.cs`, `Validators/Authentication/AuthenticationValidatorTests.cs`, `Validators/User/UserValidatorTests.cs`, `Security/SecurityTests.cs` (token generator, access filter), `Security/UserAccessTests.cs` (the real filter and service against the real `UserController` attributes: 403 without the right, Read Only cannot write, 401 without a user), `Security/SupportDataAccessTests.cs` (the same against the real `SupportDataController`), fakes in `Controllers/UserFakes.cs` and `Controllers/SupportDataFakes.cs`. `Application.Tests` (272 tests; the state rule added 2 `StateRequired` rows to `ParishServiceTests`; phase 5 added `Services/UserRight/UserRightServiceTests.cs`, `Services/UserRightFakes.cs` and 3 password-must-differ tests in `Services/Authentication/AuthenticationServiceTests.cs`; phase 4 added `Services/Parish/ParishServiceTests.cs` 60 and `Services/ParishFakes.cs`; phase 3 added `Services/Diocese/DioceseServiceTests.cs` 55 and `Services/DioceseFakes.cs`): `Services/Authentication/AuthenticationServiceTests.cs`, `Services/User/UserServiceTests.cs`, `Services/Lookup/LookupServiceTests.cs`, `Services/SupportData/SupportDataServiceTests.cs`, fakes in `Services/Fakes.cs`, `Services/UserFakes.cs` and `Services/SupportDataFakes.cs`. End to end: `Source/Tests/E2E/ParishAcutis/phase-0-foundation/e2e-phase0.ps1` (27 cases) and `phase-1-users/e2e-phase1.ps1` (73 cases) `phase-2-data-acquisition/e2e-phase2.ps1` (75 cases incl. the 100,000-row plan check) and `phase-3-diocese/e2e-phase3.ps1` (55 cases since the state rule, incl. concurrent double submits, the Diocese API sign-in on port 5083 and the 100,000-row plan check) and `phase-5-user-rights/e2e-phase5.ps1` (49 cases: grant and revoke for an Acutis role and for a diocese with the sign-in as a user of that role, own lock-out, Acutis Admin floor, atomic and idempotent saves, the 100,000-row plan check; the Diocese API on port 5083 proves the Diocese portal side) and `phase-4-parish/e2e-phase4.ps1` (60 cases since the state rule, incl. concurrent double submits, the Diocese API refusing the parish administrator and the Diocese-name 409 on port 5083, and the 100,000-row plan check; run on a local copy of the schema); all self-contained with temporary accounts, run directly and through the gateway). A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`).

Phase 7 (2026-11-12) raised the counts to `API.Tests` 752 and `Application.Tests` 383 (the new import tests, the three new actions in the access tests, the controller tests with the second service), and added `Excel/ExcelWorkbookServiceTests.cs` and 10 `ToDateOnlyNull` cases to `CatholicConnect.Unified.Tests` (624) and one download-name case to `CatholicConnect.Core.Tests` (231).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http    # http://localhost:5081 (start page: /swagger or /scalar); for a call through the gateway use --launch-profile https, because the development upstream of the gateway is https://localhost:5081
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/parish-acutis/swagger/docs.json
```

## 8. Open items

- Import of readings (phase 7): built; the legacy limits of the old upload do not exist, the new ones are 2 MB and 1,000 data rows per file (`LiturgyReadingImportLimits`). Forgot / reset password (7.4) and Sign In As (3.5, 4.5) are built (phase 9, scripts 075 and 076); the reset MAIL is sent only when the owner sets the SMTP values and `SMTPMailConfig:SendMailFlag = 1`; the saint of the day and the EDV import stay Deferred.
- The purpose of this service is the legacy Acutis portal (the platform administrators); its migration plan, decisions and checklist are `.claude/phases/ParishAcutis/PHASES.md` and `Doc/Migration/ParishAcutis/`. The decisions there are defaults taken, not yet confirmed by the owner.
- Sign-in has no lockout or rate limit (the legacy had none either).
- The User Rights screen edits the Acutis, Diocese and Parish portals (the Parish portal since script 068, MAPPING 5.2).
- `GetPhoto` needs the User Details right, so a user without it cannot read even his own photo (owner decision open, phase 1 `SUMMARY.md`). A request body above the Kestrel limit is answered 500 by the shared exception middleware (not 413).
- Data Acquisition: a `403` for a system role is a business refusal, not a missing right (the text says so); the frontend must not treat 403 as "sign out" (only 401 signs out). Country and state rows are deleted for real (refused while anything refers to them), roles are soft deleted. Defaults taken, not confirmed by the owner: a state name is unique per country (the legacy blocked it across countries), the type 0 roles are shown read only in both role nodes.
- The upstream of the gateway (`https://localhost:5081`) and the `http` profile named in `CLAUDE.md` disagree: a call through the gateway needs the `https` profile.
- Token issuing: **this service issues the tokens of Acutis users** (`JwtTokenGenerator`, decision D-A5 of `Doc/Migration/ParishAcutis/README.md`, the same approach as the Diocese service for diocese users); every service validates them with the shared key, and `UserContextData` is filled from their claims. `[Authorize]` is on the Authentication controller (except `SignIn`) and goes on every further controller together with `[FeatureAccess]`.

- (2026-11-19, found during RC0) `appsettings.Development.json` of this API names the database `CatholicConnect`, which answers 500 on the development server; the phase scripts are applied to `optionccom_parish` (the Diocese API's database). The RC0 end-to-end run overrode the connection string through the environment variable `ConnectionStrings__ConnString` for that run only; the file was not changed. Decide which database the ParishAcutis API uses in Development.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (`endpoints.md`), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/backend.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.
