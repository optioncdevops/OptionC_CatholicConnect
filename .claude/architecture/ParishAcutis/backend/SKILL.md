---
name: parish-acutis-backend-architecture
description: How the Parish Acutis microservice (CatholicConnect.ParishAcutis, port 5081, gateway prefix /parish-acutis) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Parish Acutis API; update it in the same change.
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

Phase 0 of the migration of the legacy Acutis portal (`.claude/phases/ParishAcutis/`) added the **Authentication** feature (sign-in, session, change password, the server-side access check) phase 1 the **User** and **Lookup** features (user administration with photo, country and state lists) phase 2 the **SupportData** feature (Data Acquisition: Diocese Role, Parish Role, Country, State) phase 3 the **Diocese** feature (cross-diocese administration of the dioceses, their administrator accounts and users) phase 4 the **Parish** feature (the same for the parishes of every diocese) and phase 5 the **UserRight** feature (the User Rights screen: the menu rights of the Acutis and Diocese portals, written in one transaction). Next to them the skeleton feature named after the service stays in every layer, all empty classes with no constructor parameters:

| Layer | Files |
|---|---|
| API | `Controllers/ParishAcutis/ParishAcutisController.cs` (`[ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]`, `[SwaggerTag]`, derives from `BaseController`), `Validators/ParishAcutis/ParishAcutisDTOValidator.cs`, `Constants/ParishAcutisSwaggerOperationDocs.cs`, `ServiceExtension.cs`, `Program.cs`, `GlobalUsings.cs` |
| Application | `Contracts/ParishAcutis/IParishAcutisService.cs`, `Services/ParishAcutis/ParishAcutisService.cs`, `Constants/ParishAcutisMessageCatalog.cs` (`ParishAcutisErrorCodes`, `ParishAcutisMessages`, `ParishAcutisLogMessages`, empty) |
| Infrastructure | `Interfaces/ParishAcutis/IParishAcutisRepository.cs`, `Repositories/ParishAcutis/ParishAcutisRepository.cs`, `Models/Input/ParishAcutis/ParishAcutisDTO.cs`, `Models/Output/ParishAcutis/ParishAcutisResult.cs`, `QueryText.cs`, `StoredProcedure.cs`, `Params.cs` (`Params.Common` and `Params.ParishAcutis`) |

**Authentication feature (phase 0):**

| Layer | Files |
|---|---|
| API | `Controllers/Authentication/AuthenticationController.cs` (`[Authorize]`; `SignIn` is `[AllowAnonymous]`), `Validators/Authentication/{SignInDTOValidator,ChangePasswordDTOValidator}.cs`, `Security/JwtTokenGenerator.cs` (issues the token with the shared `JWTSetting`; claims UserId, UserName, Email, FirstName, LastName, RoleId, no diocese claim), `Security/FeatureAccessAttribute.cs` (`[FeatureAccess(ParishAcutisFeature.X)]` + `FeatureAccessFilter`, registered for every action) |
| Application | `Contracts/Authentication/{IAuthenticationService,IJwtTokenGenerator}.cs`, `Services/Authentication/AuthenticationService.cs`, `Constants/ParishAcutisFeature.cs` (`ParishAcutisFeature` = ids of `ParishAcutis.ModuleFeature`, `AccessRight` 0/1/2), the texts in `Constants/ParishAcutisMessageCatalog.cs` |
| Infrastructure | `Interfaces/Authentication/IAuthenticationRepository.cs`, `Repositories/Authentication/AuthenticationRepository.cs`, `Models/Input/Authentication/SignInDTO.cs` (+ `ChangePasswordDTO`), `Models/Output/Authentication/AccountBaseResult.cs` (account, credential, role, menu, session, token and sign-in results), `Constants/ParishAcutisLimits.cs` (`AuthenticationLimits`), `StoredProcedure.cs` (3 names), `Params.cs` (`Common.Email`, `Common.UpdatedBy`, `Params.Authentication`) |

**User feature (phase 1, backend):**

| Layer | Files |
|---|---|
| API | `Controllers/User/UserController.cs` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.UserDetails)]`), `Controllers/Lookup/LookupController.cs` (`[Authorize]` only), `Validators/User/UserDTOValidator.cs` (`UserBaseDTOValidator`, `UserDTOValidator`, `UserUpdateDTOValidator`, `UserQueryDTOValidator`; the photo is checked by PNG / JPEG signature, extension and 1 MB) |
| Application | `Contracts/User/IUserService.cs`, `Contracts/Lookup/ILookupService.cs`, `Services/User/UserService.cs` (passes the password to the procedure, which encrypts it in SQL Server; stores / removes the photo through `IFileHandlerService` under `Users/Photos`, maps the procedure outcome), `Services/Lookup/LookupService.cs`, `Constants/UserFilePaths.cs`, the texts in `ParishAcutisMessageCatalog.cs` |
| Infrastructure | `Interfaces/{User,Lookup}`, `Repositories/{User,Lookup}`, `Models/Input/User/UserDTO.cs` (`UserBaseDTO` -> `UserDTO`, `UserUpdateDTO`, `UserQueryDTO`), `Models/Output/User/UserResult.cs` (`UserBaseResult` -> `UserResult`, `UserSaveResult`, `UserSaveStatus`), `Models/Output/Lookup/LookupResult.cs`, `Constants/UserLimits.cs`, `StoredProcedure.cs` (+ `UserManage`, `LookupManage`), `Params.cs` (`Common` + `Id`, `CreatedBy`, `RoleId`, `CountryId`, `Password`; `Params.User`) |

**SupportData feature (phase 2, backend):**

| Layer | Files |
|---|---|
| API | `Controllers/SupportData/SupportDataController.cs` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.DataAcquisition)]`; JSON bodies, `[FromQuery]` key / query DTOs), `Validators/SupportData/SupportDataValidators.cs` (`SupportDataKeyDTOValidator`, `SupportDataDTOValidator`, `SupportDataUpdateDTOValidator`, `SupportDataQueryDTOValidator`: node 1 to 4, name required and at most 50 (roles) / 60 (country, state), country required for a state) |
| Application | `Contracts/SupportData/ISupportDataService.cs`, `Services/SupportData/SupportDataService.cs` (maps the procedure outcome per node to the catalog texts and explicit status codes: 201 / 200 / 404 / 403 system role / 422 other role type or bad country / 409 duplicate, in use, state country locked), the texts in `ParishAcutisMessageCatalog.cs` (`DioceseRoleExists`, `ParishRoleExists`, `CountryExists`, `StateExists`, `SystemRoleReadOnly`, `RoleOtherType`, `RoleInUse`, `CountryInUse`, `StateInUse`, `StateCountryLocked` and the validation texts) |
| Infrastructure | `Interfaces/SupportData`, `Repositories/SupportData` (stamps `CreatedBy` / `UpdatedBy` from `UserContextData`), `Models/Input/SupportData/SupportDataDTO.cs` (`SupportDataNodeDTO` -> `SupportDataKeyDTO`, `SupportDataDTO` -> `SupportDataUpdateDTO`, `SupportDataQueryDTO`), `Models/Output/SupportData/SupportDataResult.cs` (`SupportDataBaseResult` -> `SupportDataResult` -> `SupportDataEditResult`, `SupportDataSaveResult`, `SupportDataSaveStatus`), `Constants/SupportDataLimits.cs`, `Constants/SupportDataNode.cs` (1 DioceseRole, 2 ParishRole, 3 Country, 4 State), `StoredProcedure.cs` (+ `SupportDataManage`), `Params.cs` (`Params.SupportData`: `SupportDataId`, `Name`) |

**Diocese feature (phase 3, backend):**

| Layer | Files |
|---|---|
| API | `Controllers/Diocese/DioceseController.cs` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.Diocese)]`; add and update are `[FromForm]` multipart with the optional `logo` part), `Validators/Diocese/DioceseDTOValidator.cs` (`DioceseBaseDTOValidator`, `DioceseDTOValidator`, `DioceseUpdateDTOValidator`, the two query validators) |
| Application | `Contracts/Diocese/IDioceseService.cs`, `Services/Diocese/DioceseService.cs` (passes the administrator password, only when typed, to the procedure, which encrypts it in SQL Server; stores the logo under `Dioceses/Logos` with a server-chosen name and removes the replaced, removed, deleted or failed-save file; maps the procedure status codes to 201 / 200 / 404 / 409 / 422 and the catalog texts), `Constants/DioceseFilePaths.cs` |
| Infrastructure | `Interfaces/Diocese`, `Repositories/Diocese` (stamps `CreatedBy` / `UpdatedBy` from `UserContextData`), `Models/Input/Diocese/DioceseDTO.cs` (`DioceseBaseDTO` -> `DioceseDTO`, `DioceseUpdateDTO`, `DioceseQueryDTO`, `DioceseUserQueryDTO`), `Models/Output/Diocese/DioceseResult.cs` (`DioceseBaseResult` -> `DioceseListResult`, `DioceseResult` (its own row type, Dapper gotcha below), `DioceseUserResult`, `DioceseUserPageResult`, `DioceseOptionsResult`, `DioceseSaveResult`, `DioceseSaveStatus`), `Constants/DioceseLimits.cs`; `Params.Diocese`; the shared `Params.Common` now also holds `Name`, `City`, `StateId`, `ZipCode` (used by two controllers) |

**Parish feature (phase 4, backend):**

| Layer | Files |
|---|---|
| API | `Controllers/Parish/ParishController.cs` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.Parish)]`; add and update are `[FromForm]` multipart with the optional `logo` part), `Validators/Parish/ParishDTOValidator.cs` (`ParishBaseDTOValidator`, `ParishDTOValidator`, `ParishUpdateDTOValidator`, the two query validators) |
| Application | `Contracts/Parish/IParishService.cs`, `Services/Parish/ParishService.cs` (passes the administrator password, only when typed, to the procedure, which encrypts it in SQL Server; stores the logo under `Parishes/Logos` with a server-chosen name and removes the replaced, removed, deleted or failed-save file; maps the procedure status codes to 201 / 200 / 404 / 409 / 422 and the catalog texts; three typed delete conflicts), `Constants/ParishFilePaths.cs` |
| Infrastructure | `Interfaces/Parish`, `Repositories/Parish` (stamps `CreatedBy` / `UpdatedBy` from `UserContextData`; the clergy lists go as JSON arrays), `Models/Input/Parish/ParishDTO.cs` (`ParishBaseDTO` -> `ParishDTO` (diocese, pastor, clergy), `ParishUpdateDTO`, `ParishQueryDTO`, `ParishUserQueryDTO`), `Models/Output/Parish/ParishResult.cs` (`ParishBaseResult` -> `ParishListResult`, `ParishResult` (its own row type), `ParishUserResult: DioceseUserResult`, `ParishUserPageResult`, `ParishOptionsResult`, `ParishSaveResult`, `ParishSaveStatus`), `Constants/ParishLimits.cs`; `Params.Parish`; the diocese and parish procedures share the `Params.Common` entries `Code`, `StartedOn`, `EstablishedOn`, `AddressLine1/2`, `Mobile`, `Website`, `LogoFileName`, `RemoveLogo`, `AdminEmail`, `AdminFirstName`, `AdminLastName`, `AdminGender` (moved from `Params.Diocese` in phase 4) |

**UserRight feature (phase 5, backend):**

| Layer | Files |
|---|---|
| API | `Controllers/UserRight/UserRightController.cs` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.UserRights)]`; `SaveRights` is a PUT, so it needs Read/Write; the three reads need Read Only), `Validators/UserRight/UserRightValidators.cs` (`UserRightPortalDTOValidator`, `UserRightScopeDTOValidator`, `UserRightItemDTOValidator`, `UserRightDTOValidator`, `UserRightDioceseQueryDTOValidator`) |
| Application | `Contracts/UserRight/IUserRightService.cs`, `Services/UserRight/UserRightService.cs` (maps the procedure outcome to 200 "Updated Successfully." with the number of rights changed, 422 role / diocese / feature / access right, 409 own-access and Acutis-Admin-floor lock-outs) |
| Infrastructure | `Interfaces/UserRight`, `Repositories/UserRight` (builds the `@Rights` table-valued parameter from a `DataTable` with `AsTableValuedParameter(StoredProcedure.UserRightType)`; stamps `CreatedBy` and `UpdatedBy` from `UserContextData`), `Models/Input/UserRight/UserRightDTO.cs` (`UserRightPortalDTO` -> `UserRightScopeDTO` -> `UserRightDTO` (+ `Rights` list of `UserRightItemDTO`), `UserRightDioceseQueryDTO`), `Models/Output/UserRight/UserRightResult.cs` (`UserRightOptionResult` -> `UserRightDioceseResult`, `UserRightHeaderResult` -> `UserRightsReadResult`, `UserRightFeatureResult`, `UserRightsResult`, `UserRightSaveResult`, `UserRightStatus`), `Constants/UserRightPortal.cs` (1 Acutis, 2 Diocese), `Constants/UserRightLimits.cs` (200 rights, access 0 to 2) |

The screen edits `ParishAcutis.ModuleRight` (portal 1, per role) and `Diocese.ModuleRight` (portal 2, per diocese and role) through `ParishAcutis.usp_UserRight_Manage` (script 036): the tree read gives the effective access (a missing row is Deny), the save is one transaction that checks the scope (role of the portal, existing diocese), that every feature is a page (a header or group cannot take a right) and the access range, then writes with the scope columns always set; it refuses (409) a save that would take away the signed-in user's own User Rights access (his role is read from his account, never from the request) or lower role 1 Acutis Admin below Read/Write on feature 7. The access check reads the database on every request, so a saved change reaches signed-in users of either portal at their next request (`e2e-phase5.ps1` API-3.4 to 3.6, 4.5, 4.6). The Parish portal rights (MAPPING 5.2) stay Blocked: the Parish service has no rights table. `Params.Common.DioceseId` moved from `Params.Parish` to `Common` (two controllers use it), `Params.UserRight` holds `PortalId` and `Rights`, and the table type name is `StoredProcedure.UserRightType`.

**State rule (Diocese and Parish saves):** a state is required only when the chosen country has states, and a state that is given must belong to the country: `DioceseBaseDTO.StateId` and, since 2026-11-10, `ParishBaseDTO.StateId` are `int?` (the validators only refuse a non-positive id: 400 "Enter A Valid State."); the procedures decide (`DioceseSaveStatus.StateRequired` -6 / `InvalidState` -5, `ParishSaveStatus.StateRequired` -12 / `InvalidState` -6; 422 "State Is Required For The Selected Country." / "The Selected State Does Not Belong To The Country."); `ParishAcutisMessages.ParishStateRequired` is gone; `e2e-phase3.ps1` API-2.10 and `e2e-phase4.ps1` API-3.11 and 3.12 prove it for a country without states.

The administrator account of a parish is addressed through `dbo.Parish.AdminUserId`, never by a user id of the request, and has no Diocese portal access (the Diocese sign-in refuses it). The diocese, the pastor and the clergy are set on create only. Names clash notes: the feature folder `Parish` coexists with the skeleton `ParishAcutis` feature and the `Params.Parish` nested class; `ParishUserResult` reuses the diocese user columns by inheritance.

No password (plain or encrypted), administrator account id or stored logo file name is in any result. The administrator is addressed through `dbo.Diocese.AdminUserId`, never by a user id of the request. The logo is stored in this service's `Doc_BasePath` (`Dioceses/Logos`): the Diocese portal has its own file root and does not show it.

**Dapper gotcha (found in phase 2):** Dapper keeps one cached command setup per procedure name, row type and parameter type, shared by `QueryMultipleAsync` (`grid.ReadAsync<T>()`) and `Query*Async<T>`. When a list (ActionId 5, read with a grid) and a by-id read (ActionId 4) use the **same** row type `T` on the same procedure, the second call silently loses its parameters ("expects parameter '@ActionId', which was not supplied"). Give the by-id read its own row type (`SupportDataEditResult: SupportDataResult`, `UserResult` vs `UserBaseResult`). It is a trap of the shared `DapperHandler` usage, not of one feature; reported, not fixed in shared code.

Shared code added with it: `CatholicConnect.Unified.Models.FileDownloadResult` and `BaseController.ApiFileResultArgs` (answers a stored file, with `X-Content-Type-Options: nosniff`, or the envelope). `ServiceExtension` sets `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes` so an empty multipart field reaches the validator and the user sees its catalog text.

`AddDIServicesSetup` registers: `IDapperHandler`, the repositories and services of the five features, the FluentValidation validators of the assembly, `IJwtTokenGenerator`, the `FeatureAccessFilter` (added to every MVC action), the mail service (`SMTPMailConfig`, sending off) and the file handler (`ApplicationFilePath`).

**LiturgyReading feature (phase 6):** `Controllers/LiturgyReading/LiturgyReadingController.cs` (`[Authorize]` + `[FeatureAccess(ParishAcutisFeature.LiturgyCalendar)]`; Read Only reads, a change needs Read/Write), `Validators/LiturgyReading/` (four validators: save, update, grid query, calendar window), `Contracts/LiturgyReading` + `Services/LiturgyReading/LiturgyReadingService.cs`, `Interfaces/LiturgyReading` + `Repositories/LiturgyReading` (separate row types for the grid, the calendar and the edit read, because of the Dapper pitfall), `Constants/LiturgyReadingLimits.cs`, procedure `ParishAcutis.usp_LiturgyReading_Manage` (ActionId 1 to 6). One reading per date (409 on add and on update, also under a concurrent double submit); any date 1900 to 2100; the title is free text up to 500 characters; the readings up to 20,000 characters, line breaks kept. 108 tests (service 27, controller 18, validators 37, access and the rest); end-to-end `.claude/phases/ParishAcutis/phase-6-liturgy-calendar/e2e-phase6.ps1` (54 cases). Routes and shapes: `phase-6-liturgy-calendar/API-CONTRACT.md`.

## 4. Endpoints

Routes are `api/v1/{Controller}/{Action}`; through the gateway `/parish-acutis/api/v1/...`. Add a row per action when it is built.

| Controller | Action | Route | Verb | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|---|
| `Authentication` | `SignIn` (anonymous) | `Authentication/SignIn` | POST | `SignInDTO` (email, password) | `SignInResult` (user, roles, menu, token, expiresAt) | `ParishAcutis.usp_Authentication_GetUser` (no ActionId: distinct job) | service, controller, validator tests; e2e API-1 to API-13 |
| `Authentication` | `GetSession` | `Authentication/GetSession` | GET | - (token) | `SessionResult` | same | e2e API-14 to API-16 |
| `Authentication` | `ChangePassword` | `Authentication/ChangePassword` | POST | `ChangePasswordDTO` | status and message; 422 for a wrong current password and, since phase 5, for a new password equal to the current one ("The New Password Must Be Different From The Current Password.") | `ParishAcutis.usp_Authentication_ChangePassword` | e2e API-17 to API-24; phase 5 e2e API-7.x |
| `User` | `GetUsers` | `User/GetUsers` | GET | `UserQueryDTO` (pageNumber, pageSize, search, sortBy name / email / role / status, sortDescending) | `PagedResult<UserBaseResult>` | `ParishAcutis.usp_User_Manage` 5 | service, controller, validator, security tests; e2e API-8.x |
| `User` | `GetUser` | `User/GetUser?id=` | GET | id | `UserResult` (404 when none) | `usp_User_Manage` 4 | e2e API-4.4, 4.5 |
| `User` | `GetRoles` | `User/GetRoles` | GET | - | list of `RoleResult` (the roles of `ParishAcutis.Role`, 1 to 5) | `usp_User_Manage` 6 | e2e API-R1 |
| `User` | `GetPhoto` | `User/GetPhoto?id=` | GET | id | the image file (`image/png` / `image/jpeg`) or the envelope 404 | `usp_User_Manage` 7 + `IFileHandlerService` | e2e API-7.x |
| `User` | `SaveUser` | `User/SaveUser` | POST multipart | `UserDTO` form fields + optional `photo` | 201 new id, 409 e-mail, 422 role / country / state | `usp_User_Manage` 1 | e2e API-4.x, 6.1, 7.x |
| `User` | `UpdateUser` | `User/UpdateUser` | PUT multipart | `UserUpdateDTO` form fields + optional `photo`, `removePhoto` | 200, 404, 409 (e-mail, last administrator), 422 | `usp_User_Manage` 2 | e2e API-4.17 to 4.22, 5.4, 6.2, 7.9 to 7.12 |
| `User` | `DeleteUser` | `User/DeleteUser?id=` | DELETE | id | 200, 404, 409 (self, last administrator) | `usp_User_Manage` 3 | e2e API-4.23 to 4.26, 5.x |
| `Lookup` | `GetCountries` | `Lookup/GetCountries` | GET | - | list of `CountryResult` (with `hasStates`) | `ParishAcutis.usp_Lookup_Manage` 1 | e2e API-L1 |
| `Lookup` | `GetStates` | `Lookup/GetStates?countryId=` | GET | countryId | list of `StateResult` | `usp_Lookup_Manage` 2 | e2e API-L2 |
| `SupportData` | `GetSupportData` | `SupportData/GetSupportData` | GET | `SupportDataQueryDTO` (supportDataId 1 to 4, pageNumber, pageSize, search, sortBy name / country, sortDescending, countryId for states) | `PagedResult<SupportDataResult>` (name, country, `isSystem`, `inUse`) | `ParishAcutis.usp_SupportData_Manage` 5 | service, controller, validator, security tests; e2e API-1.x, 7.x |
| `SupportData` | `GetSupportDataById` | `SupportData/GetSupportDataById?supportDataId=&id=` | GET | `SupportDataKeyDTO` | `SupportDataEditResult` (404 when none or of another role type) | `usp_SupportData_Manage` 4 | e2e API-2.2, 3.9, 3.10 |
| `SupportData` | `GetCountryOptions` | `SupportData/GetCountryOptions` | GET | - | list of `SupportDataBaseResult` (id, name) | `usp_SupportData_Manage` 6 | e2e API-1.7 |
| `SupportData` | `SaveSupportData` | `SupportData/SaveSupportData` | POST JSON | `SupportDataDTO` (supportDataId, name, countryId for a state) | 201 new id, 409 duplicate name (per node text), 422 country | `usp_SupportData_Manage` 1 | e2e API-2.x, 5.x, 6.x |
| `SupportData` | `UpdateSupportData` | `SupportData/UpdateSupportData` | PUT JSON | `SupportDataUpdateDTO` (+ id) | 200, 404, 403 system role, 422 other role type / country, 409 duplicate / state country locked | `usp_SupportData_Manage` 2 | e2e API-2.x, 3.6, 3.8, 4.7 |
| `SupportData` | `DeleteSupportData` | `SupportData/DeleteSupportData?supportDataId=&id=` | DELETE | `SupportDataKeyDTO` | 200, 404, 403 system role, 422 other role type, 409 in use | `usp_SupportData_Manage` 3 | e2e API-2.8, 3.7, 4.x |
| `Diocese` | `GetDioceses` | `Diocese/GetDioceses` | GET | `DioceseQueryDTO` (paging, search = prefix of code or name, sortBy name / code / startedOn / establishedOn, isClosed) | paged `DioceseListResult` (with `inUse`) | `usp_Diocese_Manage` 5 | e2e API-1.5 to 1.9, DB-1 |
| `Diocese` | `GetDiocese` | `Diocese/GetDiocese?id=` | GET | - | `DioceseResult` (administrator name, gender, e-mail), 404 | `usp_Diocese_Manage` 4 | e2e API-1.1, 1.2 |
| `Diocese` | `GetDioceseOptions` | `Diocese/GetDioceseOptions` | GET | - | countries (with hasStates) and states (with country) | `usp_Diocese_Manage` 6 | e2e API-1.3 |
| `Diocese` | `GetDioceseUsers` | `Diocese/GetDioceseUsers?id=` | GET | `DioceseUserQueryDTO` | paged `DioceseUserResult` + `dioceseName`, no password, 404 | `usp_Diocese_Manage` 7 | e2e API-1.10 to 1.12 |
| `Diocese` | `GetLogo` | `Diocese/GetLogo?id=` | GET | - | the image file (nosniff) or 404 | `usp_Diocese_Manage` 8 | e2e API-1.4 |
| `Diocese` | `SaveDiocese` | `Diocese/SaveDiocese` | POST multipart | `DioceseDTO` (+ `logo`) | 201 new id, 409 code / name / e-mail, 422 country / state | `usp_Diocese_Manage` 1 | e2e API-2.x, 3.x |
| `Diocese` | `UpdateDiocese` | `Diocese/UpdateDiocese` | PUT multipart | `DioceseUpdateDTO` (+ id, removeLogo, optional password) | 200, 404, 409, 422 (also: password needed to create the administrator) | `usp_Diocese_Manage` 2 | e2e API-4.x |
| `Diocese` | `DeleteDiocese` | `Diocese/DeleteDiocese?id=` | DELETE | - | 200, 404, 409 parishes / vicariates / users | `usp_Diocese_Manage` 3 | e2e API-5.x |
| `Parish` | `GetParishes` | `Parish/GetParishes` | GET | `ParishQueryDTO` (paging, search = prefix of code or name, sortBy name / code / dioceseName / startedOn / establishedOn, dioceseId) | paged `ParishListResult` (with `missionParishCount`, `inUse`) | `usp_Parish_Manage` 5 | e2e API-7.1 to 7.6 |
| `Parish` | `GetParish` | `Parish/GetParish?id=` | GET | - | `ParishResult` (administrator name, gender, e-mail), 404 | `usp_Parish_Manage` 4 | e2e API-2.13 |
| `Parish` | `GetParishOptions` | `Parish/GetParishOptions?dioceseId=` | GET | optional diocese | dioceses, countries, states, pastors and clergy of the diocese | `usp_Parish_Manage` 6 | e2e API-5.7, 5.8 |
| `Parish` | `GetParishUsers` | `Parish/GetParishUsers?id=` | GET | `ParishUserQueryDTO` | paged `ParishUserResult` + `parishName`, `dioceseName`, no password, 404 | `usp_Parish_Manage` 7 | e2e API-7.7, 7.8 |
| `Parish` | `GetLogo` | `Parish/GetLogo?id=` | GET | - | the image file (nosniff) or 404 | `usp_Parish_Manage` 8 | e2e API-2.4 |
| `Parish` | `SaveParish` | `Parish/SaveParish` | POST multipart | `ParishDTO` (+ `logo`, pastor, clergy) | 201 new id, 409 code / e-mail / administrator e-mail, 422 diocese / country / state / clergy | `usp_Parish_Manage` 1 | e2e API-2.x, 3.x |
| `Parish` | `UpdateParish` | `Parish/UpdateParish` | PUT multipart | `ParishUpdateDTO` (+ id, removeLogo, optional password) | 200, 404, 409, 422 (also: password needed to create the administrator) | `usp_Parish_Manage` 2 | e2e API-2.8 to 2.12, 4.x |
| `Parish` | `DeleteParish` | `Parish/DeleteParish?id=` | DELETE | - | 200, 404, 409 mission parishes / pastor or clergy / other users / live families of the Parish portal (script 069) | `usp_Parish_Manage` 3 | e2e API-5.x |
| `UserRight` | `GetRightRoles` | `UserRight/GetRightRoles?portalId=&dioceseId=` | GET | `UserRightPortalDTO` (portal 1 or 2, diocese for portal 2) | list of `UserRightOptionResult` (the Acutis roles of `ParishAcutis.Role`, or the global roles of type 0 / 1 plus the roles the diocese added) | `ParishAcutis.usp_UserRight_Manage` 1 | service, controller, validator, security tests; e2e API-2.1, 2.2 |
| `UserRight` | `GetRightDioceses` | `UserRight/GetRightDioceses` | GET | `UserRightDioceseQueryDTO` (pageNumber, pageSize, search = prefix of the name) | paged `UserRightDioceseResult` (id, code, name) | `usp_UserRight_Manage` 4 | e2e API-2.3, 2.4, DB-2.2 |
| `UserRight` | `GetRights` | `UserRight/GetRights?portalId=&roleId=&dioceseId=` | GET | `UserRightScopeDTO` | `UserRightsResult` (role, diocese, features with `canGrant` and the effective `accessRight`), 422 role / diocese | `usp_UserRight_Manage` 2 | e2e API-3.1, 4.1, 4.2, DB-1.4 |
| `LiturgyReading` | `GetReadings`, `GetCalendar`, `GetReading`, `SaveReading` (POST), `UpdateReading` (PUT), `DeleteReading` | `LiturgyReading/{Action}` | GET / POST / PUT / DELETE | see `phase-6-liturgy-calendar/API-CONTRACT.md` | `ResultArgs` | `ParishAcutis.usp_LiturgyReading_Manage` ActionId 1 to 6 | 108 unit tests, e2e 54 cases |
| `UserRight` | `SaveRights` | `UserRight/SaveRights` | PUT JSON | `UserRightDTO` (portalId, roleId, dioceseId for portal 2, rights `[{featureId, accessRight}]`) | 200 with the number of rights changed, 422 role / diocese / feature / access, 409 own access / Acutis Admin floor | `usp_UserRight_Manage` 3 (+ table type `ParishAcutis.UserRightType`) | e2e API-3.x to 5.x, DB-1.x |

The access check (`ParishAcutis.usp_ModuleRight_GetAccess`) runs before every action of a controller or action marked `[FeatureAccess(...)]`; `UserController` is the first (feature User Details: Read Only reads, Read/Write also writes; proven end to end by `e2e-phase1.ps1` API-3.x) and `SupportDataController` the second (feature Data Acquisition, `e2e-phase2.ps1` API-3.x), `DioceseController` the third (feature Diocese, `e2e-phase3.ps1` API-6.x) and `ParishController` the fourth (feature Parish, `e2e-phase4.ps1` API-6.x) and `UserRightController` the fifth (feature User Rights, `e2e-phase5.ps1` API-1.x; its saves change the rights this very check reads). Contracts for the frontend (the phase 5 one is `.claude/phases/ParishAcutis/phase-5-user-rights/API-CONTRACT.md`): `.claude/phases/ParishAcutis/phase-1-users/API-CONTRACT.md` and `.claude/phases/ParishAcutis/phase-2-data-acquisition/API-CONTRACT.md` and `.claude/phases/ParishAcutis/phase-3-diocese/API-CONTRACT.md` and `.claude/phases/ParishAcutis/phase-4-parish/API-CONTRACT.md`.

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`). The development connection string (database `optionccom_parish`) is in the API user-secrets (`UserSecretsId` in the csproj), never in a committed file. The JWT section is the same in every service: copy it from another service, never invent a key. Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend/SKILL.md` section 3.

## 6. Tests

`API.Tests` (634 tests, 2026-11-10; the state rule changed 2 Parish validator tests into 4; phase 5 added `Controllers/UserRight/UserRightControllerTests.cs`, `Validators/UserRight/UserRightValidatorTests.cs`, `Security/UserRightAccessTests.cs` (the real filter and service against the real `UserRightController` attributes) and fakes in `Controllers/UserRightFakes.cs`; phase 4 added `Controllers/Parish/ParishControllerTests.cs` 29, `Validators/Parish/ParishValidatorTests.cs` 90, `Security/ParishAccessTests.cs` 42, fakes in `Controllers/ParishFakes.cs`; phase 3 added `Controllers/Diocese/DioceseControllerTests.cs` 26, `Validators/Diocese/DioceseValidatorTests.cs` 82, `Security/DioceseAccessTests.cs` 34, fakes in `Controllers/DioceseFakes.cs`): `Controllers/ParishAcutis/ParishAcutisControllerSwaggerDocsTests.cs` (fails when a controller or action has no Swagger text), `Controllers/Authentication/AuthenticationControllerTests.cs`, `Controllers/User/UserControllerTests.cs`, `Controllers/Lookup/LookupControllerTests.cs`, `Controllers/SupportData/SupportDataControllerTests.cs`, `Validators/SupportData/SupportDataValidatorTests.cs`, `Validators/Authentication/AuthenticationValidatorTests.cs`, `Validators/User/UserValidatorTests.cs`, `Security/SecurityTests.cs` (token generator, access filter), `Security/UserAccessTests.cs` (the real filter and service against the real `UserController` attributes: 403 without the right, Read Only cannot write, 401 without a user), `Security/SupportDataAccessTests.cs` (the same against the real `SupportDataController`), fakes in `Controllers/UserFakes.cs` and `Controllers/SupportDataFakes.cs`. `Application.Tests` (272 tests; the state rule added 2 `StateRequired` rows to `ParishServiceTests`; phase 5 added `Services/UserRight/UserRightServiceTests.cs`, `Services/UserRightFakes.cs` and 3 password-must-differ tests in `Services/Authentication/AuthenticationServiceTests.cs`; phase 4 added `Services/Parish/ParishServiceTests.cs` 60 and `Services/ParishFakes.cs`; phase 3 added `Services/Diocese/DioceseServiceTests.cs` 55 and `Services/DioceseFakes.cs`): `Services/Authentication/AuthenticationServiceTests.cs`, `Services/User/UserServiceTests.cs`, `Services/Lookup/LookupServiceTests.cs`, `Services/SupportData/SupportDataServiceTests.cs`, fakes in `Services/Fakes.cs`, `Services/UserFakes.cs` and `Services/SupportDataFakes.cs`. End to end: `.claude/phases/ParishAcutis/phase-0-foundation/e2e-phase0.ps1` (27 cases) and `phase-1-users/e2e-phase1.ps1` (73 cases) `phase-2-data-acquisition/e2e-phase2.ps1` (75 cases incl. the 100,000-row plan check) and `phase-3-diocese/e2e-phase3.ps1` (55 cases since the state rule, incl. concurrent double submits, the Diocese API sign-in on port 5083 and the 100,000-row plan check) and `phase-5-user-rights/e2e-phase5.ps1` (49 cases: grant and revoke for an Acutis role and for a diocese with the sign-in as a user of that role, own lock-out, Acutis Admin floor, atomic and idempotent saves, the 100,000-row plan check; the Diocese API on port 5083 proves the Diocese portal side) and `phase-4-parish/e2e-phase4.ps1` (60 cases since the state rule, incl. concurrent double submits, the Diocese API refusing the parish administrator and the Diocese-name 409 on port 5083, and the 100,000-row plan check; run on a local copy of the schema); all self-contained with temporary accounts, run directly and through the gateway). A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`).

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http    # http://localhost:5081 (start page: /swagger or /scalar); for a call through the gateway use --launch-profile https, because the development upstream of the gateway is https://localhost:5081
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/parish-acutis/swagger/docs.json
```

## 8. Open items

- The purpose of this service is the legacy Acutis portal (the platform administrators); its migration plan, decisions and checklist are `.claude/phases/ParishAcutis/PHASES.md` and `Doc/Migration/ParishAcutis/`. The decisions there are defaults taken, not yet confirmed by the owner.
- Sign-in has no lockout or rate limit (the legacy had none either).
- The User Rights screen edits the Acutis and Diocese portals only; the Parish portal rights (MAPPING 5.2) are Blocked until the Parish service has a rights table.
- `GetPhoto` needs the User Details right, so a user without it cannot read even his own photo (owner decision open, phase 1 `SUMMARY.md`). A request body above the Kestrel limit is answered 500 by the shared exception middleware (not 413).
- Data Acquisition: a `403` for a system role is a business refusal, not a missing right (the text says so); the frontend must not treat 403 as "sign out" (only 401 signs out). Country and state rows are deleted for real (refused while anything refers to them), roles are soft deleted. Defaults taken, not confirmed by the owner: a state name is unique per country (the legacy blocked it across countries), the type 0 roles are shown read only in both role nodes.
- The upstream of the gateway (`https://localhost:5081`) and the `http` profile named in `CLAUDE.md` disagree: a call through the gateway needs the `https` profile.
- Token issuing: **this service issues the tokens of Acutis users** (`JwtTokenGenerator`, decision D-A5 of `Doc/Migration/ParishAcutis/README.md`, the same approach as the Diocese service for diocese users); every service validates them with the shared key, and `UserContextData` is filled from their claims. `[Authorize]` is on the Authentication controller (except `SignIn`) and goes on every further controller together with `[FeatureAccess]`.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../../Platform/backend/SKILL.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `../README.md`). If the code and this note disagree, the code wins: fix the note.
