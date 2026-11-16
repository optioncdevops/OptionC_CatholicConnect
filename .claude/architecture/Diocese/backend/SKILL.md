---
name: diocese-backend-architecture
description: How the Diocese microservice (CatholicConnect.Diocese, port 5083, gateway prefix /diocese) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Diocese API; update it in the same change.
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
| Action names | `ApiActionName.Diocese` in `CatholicConnect.Unified/ApiActionName.cs` (34 actions, section 4) |
| SQL schema | `Diocese` |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\DPCommon\` in Development, **the same folder as the Parish service** (decision P28 of `Doc/Migration/ParishPortal/README.md`, 2026-11-12: the religious people of DPCommon are saved by one portal and read by the other; their photos under `People/Photos`, `DPCommonFilePaths`); empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/Diocese/
  CatholicConnect.Diocese.API/             host        namespace CatholicConnect.Diocese.API
  CatholicConnect.Diocese.Application/     business    namespace CatholicConnect.Diocese.Application
  CatholicConnect.Diocese.Infrastructure/  data layer  namespace CatholicConnect.Diocese.Infrastructure
Source/Backend/tests/Services/Diocese/
  CatholicConnect.Diocese.API.Tests/            namespace CatholicConnect.Diocese.API.Tests
  CatholicConnect.Diocese.Application.Tests/    namespace CatholicConnect.Diocese.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`; Application -> `CatholicConnect.DPCommon.Application` (the group library shared with Parish, `src/Shared/Common/DPCommon/`, no API of its own). Never a reference to another service's project.

## 3. What exists

The Diocese Portal migration (`Doc/Migration/DiocesePortal`) is under way: phase 0 (sign-in, rights), phase 1 (Diocese details, Vicariates) and, of phase 2, Parishes and Mission Parishes are built. Five features, in every layer:

| Layer | Files |
|---|---|
| API | `Controllers/{Authentication,Diocese,Vicariate,Parish,MissionParish,ReligiousPerson}/` (`ReligiousPerson` holds `ReligiousMenController`, `ReligiousWomenController`, `SeminariansController`: thin controllers over the DPCommon service, one per feature right), `Validators/{Authentication,Diocese,Vicariate,Parish,MissionParish,ReligiousPerson}/` (`ParishPlaceBaseDTOValidator` holds the place rules both parish forms share), `Security/JwtTokenGenerator.cs` (signs the portal's JWT with the shared `JWTSetting`), `Security/FeatureAccessAttribute.cs` (`[FeatureAccess(DioceseFeature.X)]` and the global `FeatureAccessFilter`: the menu right of the signed-in role is read fresh from the database before every action; GET and HEAD need Read Only or Read/Write, any other verb Read/Write), `Constants/DioceseSwaggerOperationDocs.cs` (nested class per feature), `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/{Authentication,Diocese,Vicariate,Parish,MissionParish}/` (`IJwtTokenGenerator` is the Application-side contract of the token generator), `Services/{Authentication,Diocese,Vicariate,Parish,MissionParish}/` (`ParishService` passes the administrator password to the procedure, which encrypts it in SQL Server; an empty password on an update keeps the current one; `AuthenticationService` acts on `PasswordMatches` from the sign-in procedure and on the rows changed by the password-change procedure), `Constants/DioceseMessageCatalog.cs`, `Constants/DioceseFeature.cs` (`DioceseFeature` = `Diocese.ModuleFeature` ids: 8, 9, 10, 11, 15 Religious Men, 16 Religious Women, 43 Seminarians; `AccessRight` 0 Deny / 1 Read/Write / 2 Read Only). The religious people have no Application or Infrastructure file in this service: their service, repository, DTOs, results and form validators are in DPCommon |
| Infrastructure | `Interfaces/` and `Repositories/{Authentication,Diocese,Vicariate,Parish,MissionParish}/` (the clergy ids go to the procedure as a JSON array through `CommonMethods.SerializeObject`), `Models/Input/{Authentication,Diocese,Vicariate,Parish,MissionParish}/`, `Models/Output/{Authentication,Diocese,Lookup,Vicariate,Parish,MissionParish}/` (`ParishSaveStatus` = the procedure results), `Constants/Gender.cs`, `Constants/DioceseLimits.cs` (field limits and formats; they live here, not in Application, because the validators and the parameter sizes of the repositories both use them; also `DateLimits`, `SqlSize`), `QueryText.cs` (empty), `StoredProcedure.cs`, `Params.cs` (`Common`, `Authentication`, `Diocese`, `Vicariate`, `Parish`, `MissionParish`) |

`AddDIServicesSetup` registers: `IDapperHandler`; the repository / service pairs of Authentication, Diocese, Vicariate, Parish and MissionParish (scoped); `IJwtTokenGenerator` -> `JwtTokenGenerator`; `FeatureAccessFilter` (scoped, added to every action through `MvcOptions.Filters.AddService`); `AddDPCommonSetup()` (the DPCommon library shared with Parish: the religious person repository, service and form validators); the FluentValidation validators of the assembly; mail (`SMTPMailConfig`, sending off); the file handler (`ApplicationFilePath`).

**Scope and audit.** Every repository reads `UserContextData` (filled per request from the token claims by `CatholicConnect.Core`): the diocese of every query is `UserContextData.DioceseId`, `CreatedBy` / `UpdatedBy` are `UserContextData.UserId`. No action takes a diocese id from the client. Every service answers `UnAuthorized` when the request has no user.

## 4. Endpoints

All through the gateway at `/diocese/api/v1/{Controller}/{Action}`; ids in the query string. Every controller is `[Authorize]`; only `SignIn` and `ConsumeLoginTransfer` are anonymous.

| Controller | Action | Verb | Request | Response (`ResultData`) | Procedure / ActionId | Right | Tests |
|---|---|---|---|---|---|---|---|
| Authentication | `SignIn` | POST (anonymous) | `SignInDTO` (email, password) | `SignInResult` (token, expiresAt, user, roles, menu) | `Diocese.usp_Authentication_GetUser` | none | controller, validator, service |
| Authentication | `SwitchRole` | POST | `SwitchRoleDTO` (roleId) | `SignInResult` for the new role (403 when the role is not held) | `Diocese.usp_Authentication_GetUser` | signed in | controller, validator, service |
| Authentication | `GetSession` | GET | - | `SessionResult` (user, roles, menu) | `Diocese.usp_Authentication_GetUser` | signed in | controller, service |
| Authentication | `ChangePassword` | POST | `ChangePasswordDTO` (current, new, confirm) | - (422 when the current password is wrong) | `Diocese.usp_Authentication_GetUser`, `Diocese.usp_Authentication_ChangePassword` | signed in | controller, validator, service |
| Authentication | `ConsumeLoginTransfer` (anonymous, phase 9 of the Acutis migration) | POST | `ConsumeLoginTransferDTO` (transferId, a guid) | `SignInResult` exactly as SignIn (token, administrator of the diocese, roles, menu) or 401 "Unauthorized Access." for every failure (unknown, used, expired, made for the Parish portal, account that cannot sign in) | `dbo.usp_LoginTransfer_Manage` ActionId 3 (single use, portal 2; the row stays as the audit trail), then `Diocese.usp_Authentication_GetUser` with the primary role | none (the transfer is the proof; made by an Acutis Read/Write user) | `ConsumeLoginTransferServiceTests`, `ConsumeLoginTransferControllerTests`, `ConsumeLoginTransferValidatorTests`, Acutis e2e-phase9 HTTP-4.x |
| Diocese | `GetDiocese` | GET | - | `DioceseResult` | `Diocese.usp_Diocese_GetProfile` | feature 8 read | controller, service |
| Diocese | `GetDioceseOptions` | GET | - | `DioceseOptionsResult` (bishops, priests, countries, states) | `Diocese.usp_Diocese_GetOptions` | feature 8 read | controller, service |
| Diocese | `UpdateDiocese` | PUT | `DioceseDTO` | - (409 another diocese has this name, 422 invalid person or state) | `Diocese.usp_Diocese_UpdateProfile` | feature 8 write | controller, validator, service |
| Vicariate | `GetVicariates` | GET | `VicariateQueryDTO` (paging, search, sortBy code / name / vicarName / establishedOn / email) | `PagedResult<VicariateBaseResult>` | `Diocese.usp_Vicariate_Manage` 5 | feature 9 read | controller, validator, service |
| Vicariate | `GetVicariate` | GET | `id` | `VicariateResult` (404 when not in the diocese) | `Diocese.usp_Vicariate_Manage` 4 | feature 9 read | controller, service |
| Vicariate | `GetVicariateOptions` | GET | - | `VicariateOptionsResult` (vicars, isAutoCode, prefix) | `Diocese.usp_Vicariate_Manage` 6 | feature 9 read | controller, service |
| Vicariate | `SaveVicariate` | POST | `VicariateDTO` (code optional) | new id, 201 (409 duplicate code / name / e-mail, 422 code required or invalid vicar) | `Diocese.usp_Vicariate_Manage` 1 | feature 9 write | controller, validator, service |
| Vicariate | `UpdateVicariate` | PUT | `VicariateUpdateDTO` | - (404, 409, 422) | `Diocese.usp_Vicariate_Manage` 2 | feature 9 write | controller, validator, service |
| Vicariate | `DeleteVicariate` | DELETE | `id` | - (404, 409 while parishes or mission parishes use it) | `Diocese.usp_Vicariate_Manage` 3 | feature 9 write | controller, service |
| Parish | `GetParishes` | GET | `ParishQueryDTO` (paging, search, sortBy code / name / patron / vicariateName / establishedOn / pastorName / city, optional `vicariateId`) | `PagedResult<ParishBaseResult>` (mission parishes excluded) | `Diocese.usp_Parish_Manage` 5 | feature 10 read | controller, validator, service |
| Parish | `GetParish` | GET | `id` | `ParishDetailResult` (parish, mission parishes, administrator without a password, clergy; 404) | `Diocese.usp_Parish_Manage` 4 | feature 10 read | controller, service |
| Parish | `GetParishOptions` | GET | - | `ParishOptionsResult` (vicariates, free pastors, clergy, countries, states, isAutoCode, prefix) | `Diocese.usp_Parish_Manage` 6 | feature 10 read | controller, service |
| Parish | `SaveParish` | POST | `ParishDTO` (code optional; administrator login with password and confirmation; pastor, associate and assistant pastor ids) | new id, 201 (409 duplicate code / e-mail / login e-mail, 422 code required, state not in country, invalid vicariate or clergy) | `Diocese.usp_Parish_Manage` 1 | feature 10 write | controller, validator, service |
| Parish | `UpdateParish` | PUT | `ParishUpdateDTO` (password optional) | - (404, 409, 422) | `Diocese.usp_Parish_Manage` 2 | feature 10 write | controller, validator, service |
| Parish | `DeleteParish` | DELETE | `id` | - (404, 409 while it has mission parishes or live families of the Parish portal, script 068) | `Diocese.usp_Parish_Manage` 3 | feature 10 write | controller, service |
| MissionParish | `GetMissionParishes` | GET | `MissionParishQueryDTO` (paging, search, sortBy code / name / mainParishName / patron / establishedOn, optional `mainParishId`) | `PagedResult<MissionParishBaseResult>` | `Diocese.usp_MissionParish_Manage` 5 | feature 11 read | controller, validator, service |
| MissionParish | `GetMissionParish` | GET | `id` | `MissionParishResult` (404) | `Diocese.usp_MissionParish_Manage` 4 | feature 11 read | controller, service |
| MissionParish | `GetMissionParishOptions` | GET | - | `MissionParishOptionsResult` (parishes as "Name (City)", countries, states, isAutoCode, prefix) | `Diocese.usp_MissionParish_Manage` 6 | feature 11 read | controller, service |
| MissionParish | `SaveMissionParish` | POST | `MissionParishDTO` (code optional) | new id, 201 (409 duplicate code / e-mail, 422 code required, state not in country, parish not of the diocese) | `Diocese.usp_MissionParish_Manage` 1 | feature 11 write | controller, validator, service |
| MissionParish | `UpdateMissionParish` | PUT | `MissionParishUpdateDTO` | - (404, 409, 422) | `Diocese.usp_MissionParish_Manage` 2 | feature 11 write | controller, validator, service |
| MissionParish | `DeleteMissionParish` | DELETE | `id` | - (404, 409 while live families of the Parish portal point at it, script 068) | `Diocese.usp_MissionParish_Manage` 3 | feature 11 write | controller, service |
| ReligiousMen, ReligiousWomen, Seminarians | `GetPeople` | GET | `ReligiousPersonQueryDTO` (paging, search = prefix of the last name, first name or e-mail; sortBy name / designation / parishName / email) | `PagedResult<ReligiousPersonBaseResult>` (the people of the controller's type in the diocese, with the parish and mission parish names) | `dbo.usp_ReligiousPerson_Manage` 5 | feature 15 / 16 / 43 read | controller, access, validator, DPCommon service |
| (same three) | `GetPerson` | GET | `id` | `ReligiousPersonDetailResult` (`Person`, `Sacrament`, `Educations`, `Formations`; never the password; 404 for another diocese or type) | `dbo.usp_ReligiousPerson_Manage` 4 | feature read | controller, access, DPCommon service |
| (same three) | `GetPersonOptions` | GET | - | `ReligiousPersonOptionsResult` (prefixes and formation stages of the type, blood groups, designations offered to religious people, education levels and programs, the main parishes and mission parishes of the diocese, countries, states) | `dbo.usp_ReligiousPerson_Manage` 6 | feature read | controller, access, DPCommon service |
| (same three) | `GetPhoto` | GET | `id` | the image file (404 without a photo) | `dbo.usp_ReligiousPerson_Manage` 7 + file folder | feature read | controller, access, DPCommon service |
| (same three) | `SavePerson` | POST (JSON) | `ReligiousPersonDTO` (`ParishId`: a main parish of the diocese, required for religious men and women; the profile, addresses, sacraments, grids, notes and sign-in data) | the new id, 201 (409 contact or sign-in e-mail used; 422 parish required or not of the diocese, mission parish, blood group, designation, grid row, address, sign-in data) | `dbo.usp_ReligiousPerson_Manage` 1 | feature write | controller, access, validator, DPCommon service |
| (same three) | `UploadPhoto` | POST (multipart) | `ReligiousPersonPhotoDTO` (id, photo PNG or JPEG of at most 1 MB) | - (404) | file folder + `dbo.usp_ReligiousPerson_Manage` 8 | feature write | controller, access, validator, DPCommon service |
| (same three) | `UpdatePerson` | PUT (JSON) | `ReligiousPersonUpdateDTO` (+ id; an empty password keeps the current one) | - (404, 409, 422) | `dbo.usp_ReligiousPerson_Manage` 2 | feature write | controller, access, validator, DPCommon service |
| (same three) | `RemovePhoto` | DELETE | `id` | - (404 without a photo) | `dbo.usp_ReligiousPerson_Manage` 9 + file folder | feature write | controller, access, DPCommon service |
| (same three) | `DeletePerson` | DELETE | `id` | - (404; the sign-in account and the photo file go with it) | `dbo.usp_ReligiousPerson_Manage` 3 + file folder | feature write | controller, access, DPCommon service |

**Religious people** (Parish migration phase 4 step B, decisions P21, P22): the three controllers fix the type (8, 9, 35) and their feature (15, 16, 43) and call the shared DPCommon `IReligiousPersonService`, which scopes every call to the token's diocese (no parish claim in a diocese token, so the whole diocese); the parish of a person is chosen on the form among the diocese's main parishes. The Parish API has the same three controllers (features 36, 37, 105) limited to its parish. The legacy "Approve to be certified as an ordained priest" action belongs to the priests (a later phase of this portal). A person with sign-in access and no parish (a seminarian) gets a Diocese portal account, one with a parish a Parish portal account.

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). The JWT section is the same in every service (the Diocese service also signs tokens with it; `JWTSetting:AccessTokenMinutes`, default 1440, is the token lifetime). Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend/SKILL.md` section 3.

**Development database.** The API project has a `UserSecretsId`; the development connection string (database `optionccom_parish` on the team's development SQL Server) is kept in the user secrets of the API project (`dotnet user-secrets set "ConnectionStrings:ConnString" "..." --project src/Services/Diocese/CatholicConnect.Diocese.API`), never in a committed file. `AuditLogDB` still has the committed localhost default, so the audit tables fall back to file logging until it is set the same way.

## 6. Tests

`API.Tests`: `Controllers/Diocese/DioceseControllerSwaggerDocsTests.cs`, `Controllers/{Authentication,Diocese,Vicariate,Parish,MissionParish}/*ControllerTests.cs` (verbs, `[Authorize]`, `[FeatureAccess]`, status to HTTP), `Validators/{Authentication,Diocese,Vicariate,Parish,MissionParish}/*Tests.cs`, `Security/SecurityTests.cs` (a token from `JwtTokenGenerator` validates and round-trips through `UserContextData.FromClaims`; `FeatureAccessFilter` read or write by verb, and the refusal), with the hand-written fake `Controllers/Fakes.cs`. `Application.Tests`: `Services/{Authentication,Diocese,Vicariate,Parish,MissionParish}/*ServiceTests.cs` with the fakes of `Services/Fakes.cs` and `Services/ParishFakes.cs` (every outcome with its status code and message; the administrator password is passed to the procedure, which encrypts it in SQL Server). Phase 4 of the Parish migration adds `Controllers/ReligiousPerson/{ReligiousMen,ReligiousWomen,Seminarians}ControllerTests.cs`, `Validators/ReligiousPerson/ReligiousPersonQueryDTOValidatorTests.cs` and `Security/ReligiousPersonAccessTests.cs` (the real filter asks for 15, 16 or 43, read on GET and write otherwise; no action is anonymous) with `Controllers/ReligiousPersonFakes.cs`; the shared service and form validators are tested in `tests/Shared/Common/DPCommon`. 234 + 139 tests (2026-11-12). The end-to-end checks of the religious people run in `.claude/phases/Parish/phase-4-people-institutes/e2e-phase4-religious.ps1` (both portals). The end-to-end checks run against the development database are listed in `Doc/Migration/DiocesePortal/MAPPING.md`.

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http   # http://localhost:5083 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/diocese/swagger/docs.json
```

## 8. Open items

- The features are those of the legacy Diocese Portal; what is migrated and what comes next is the checklist `Doc/Migration/DiocesePortal/MAPPING.md`.
- Token issuing is settled for diocese users: this service issues them (`JwtTokenGenerator`). Forgot / reset password by mail (phase 5) needs SMTP values.
- A parish's module rights template, its EDV organisation and the family / member code formats of the legacy parish save belong to the Parish portal and are deferred (decision D4); the baptism-record check of the legacy parish delete comes with the member registers.
- General Settings and the vicariate and parish Excel imports (BSoft.XlsxForge, decision D11) are the rest of phase 2; the shared helper `CatholicConnect.Unified/Excel/ExcelWorkbookHelper` exists since Parish phase 4 step D (templates in memory, uploads read in one pass, per-sheet row limits).
- The integrations of the legacy portal are deferred: EDV / SSO user sync, Google Calendar, daily gospel, saint of the day, Acutis auto-login.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../../Platform/backend/SKILL.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `../README.md`). If the code and this note disagree, the code wins: fix the note.
