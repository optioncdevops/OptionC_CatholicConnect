---
name: donor-backend-architecture
description: How the Donor microservice (CatholicConnect.Donor, port 5086, gateway prefix /donor) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Donor API; update it in the same change.
---

# Donor Service - Backend

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend/SKILL.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database/SKILL.md` next to this file; the frontend side is `frontend/SKILL.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Donor` (display name "Donor") |
| Port | **5086** (`http://localhost:5086`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/donor` -> `http://localhost:5080/donor/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `Donor` (`GET http://localhost:5086/swagger/docs.json` returns `["Donor"]`) |
| Log name / `LogName` | `Donor` -> `serilogs/Donor_.log` and the audit tables in `AuditLogDB` (see `database/SKILL.md`) |
| Action names | `ApiActionName.Donor` in `CatholicConnect.Unified/ApiActionName.cs` (10: SignIn, SelectOrganization, SwitchRole, GetSession, ChangePassword, ForgotPassword, ResetPassword, GetOrganizations, CheckEmail, SignUp) |
| SQL schema | `Donor`, in the database **`optionccom_ed`** (see `database/SKILL.md`) |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Donor\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/Donor/
  CatholicConnect.Donor.API/             host        namespace CatholicConnect.Donor.API
  CatholicConnect.Donor.Application/     business    namespace CatholicConnect.Donor.Application
  CatholicConnect.Donor.Infrastructure/  data layer  namespace CatholicConnect.Donor.Infrastructure
Source/Backend/tests/Services/Donor/
  CatholicConnect.Donor.API.Tests/            namespace CatholicConnect.Donor.API.Tests
  CatholicConnect.Donor.Application.Tests/    namespace CatholicConnect.Donor.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`; Application -> `CatholicConnect.EDCommon.Application` (the group library shared with Event, `src/Shared/Common/EDCommon/`, no API of its own). Never a reference to another service's project.

## 3. What exists

Phase 0 (foundation, 2026-11-14): sign-in, organisation chooser, role switch, session, password change, forgot / reset password, public sign-up and the server-side role check, mirrored from the Parish phase 0 Authentication feature. The scaffold feature named after the service (`DonorController`, `DonorDTOValidator`, `IDonorService` / `DonorService`, `IDonorRepository` / `DonorRepository`, `DonorDTO`, `DonorResult`) is kept, still empty.

| Layer | Files |
|---|---|
| API | `Controllers/Authentication/AuthenticationController.cs` (`[Authorize]`; `SignIn`, `ForgotPassword`, `ResetPassword` anonymous), `Controllers/Registration/RegistrationController.cs` (`[AllowAnonymous]`), `Validators/Authentication/AuthenticationValidators.cs` (the `ForgotPassword`, `SignIn`, `SelectOrganization`, `SwitchRole`, `NewPassword`, `ChangePassword` and `ResetPassword` DTO validators), `Validators/Registration/RegistrationValidators.cs` (`CheckEmail`, `SignUp`), `Security/JwtTokenGenerator.cs` (claims `UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `RoleId`, `OrganizationId`), `Security/DonorRoleAccessAttribute.cs` (`[DonorRoleAccess(DonorRole.Admin, ...)]` and `DonorRoleAccessFilter`: the role of the token must be one the action allows and `Donor.usp_Authentication_GetAccess` must confirm it on every call; no phase 0 action carries it yet, the business pages of later phases do), `Constants/DonorSwaggerOperationDocs.cs` (nested `Authentication`, `Registration`) |
| Application | `Contracts` and `Services` for `Authentication` (`IAuthenticationService`, `IJwtTokenGenerator`), `PasswordReset` and `Registration`; `Constants/DonorRole.cs` (1 SuperAdmin, 2 Admin, 3 Donor), `Constants/SignUpOutcome.cs` (the 7 outcome codes of the sign-up procedure), `Constants/DonorMessageCatalog.cs` (`DonorMessages` in Title Case, `DonorLogMessages`) |
| Infrastructure | `Interfaces` and `Repositories` for `Authentication`, `PasswordReset` and `Registration`; `Models/Input/Authentication/SignInDTO.cs` (`ForgotPasswordDTO` -> `SignInDTO`, `SelectOrganizationDTO`, `SwitchRoleDTO`, `NewPasswordDTO` -> `ChangePasswordDTO` and `ResetPasswordDTO`), `Models/Input/Registration/RegistrationDTO.cs` (`CheckEmailDTO` -> `SignUpDTO`), `Models/Output/Authentication/AccountBaseResult.cs` (`OrganizationResult` -> `AccountBaseResult` -> `AccountCredentialResult`, `RoleResult`, `MenuFeatureResult`, `AccountLookupResult`, `SessionResult` -> `SignInResult`, `TokenResult`, `PasswordResetUserResult`), `Models/Output/Registration/RegistrationResult.cs` (`EmailCheckResult`), `Constants/DonorLimits.cs` (`AuthenticationLimits`: e-mail and names 50, password 8 to 50 with an upper-case letter, a lower-case letter, a digit and one of `!@#$%&`; `PasswordResetLimits`: 24 hours, 3 requests per 15 minutes), `StoredProcedure.cs` (5 procedures), `Params.cs` (`Common` with `Email`, `Password`, `OrgId`; `Authentication`; `Registration`) |

`AddDIServicesSetup` registers: `IDapperHandler`, the repository and service pairs (`Donor`, `Authentication`, `PasswordReset`, `Registration`), `IJwtTokenGenerator`, `DonorRoleAccessFilter` as a global MVC filter, `AddEDCommonSetup()`, the validators of the assembly, the mail service (`SMTPMailConfig`, sending off), `PasswordResetSetting` (`PasswordReset:ResetUrl`) and the file handler (`ApplicationFilePath`).

**Rules (legacy kept, PHASE.md 1.1 and 2).** The password is checked in SQL Server (no default password, no bypass; the same 401 for an unknown e-mail and a wrong password). After a correct password, a deactivated account (every membership flag off) gets 403 with the legacy text, and an account with no role it may work with now (no organisation with an active licence, and not SuperAdmin) gets 403. The licence (`dbo.Organizations.IsDMSAccess`, `DMSStartDate`, `DMSEndDate`) is read at sign-in and on every call and never switched off. Roles: 1 SuperAdmin (no organisation, token `OrganizationId` 0), 2 Admin (one active organisation where the user is Admin), 3 Donor (the home organisation when active, otherwise the lowest active one). **Organisation chooser:** an Admin of several active organisations with none chosen gets `requiresOrganization: true`, the organisations, no menu and a token with `OrganizationId` 0; that token passes no `DonorRoleAccess` check (the procedure refuses organisation 0 for an Admin) until `SelectOrganization` replaces it. `GetSession` answers 401 once the account no longer works with the role or the organisation of the token. The role switch accepts only a held role. Sign-in writes `LastLoginDate` and the first `JoinedDate`. The menu is per role (`Donor.Menu_List`; `kind` 1 top item, 2 child of a group; `accessRight` 1 Read/Write on every entry, script 006).

## 4. Endpoints

10 endpoints; JSON is camelCase; every answer carries an explicit `statusCode` and `statusMessage` from the catalog. Route `api/v1/{Controller}/{Action}` (`http://localhost:5086`, or `http://localhost:5080/donor` through the gateway).

| Controller | Action | Verb | Request | Response | Procedure / ActionId | Tests |
|---|---|---|---|---|---|---|
| Authentication | `SignIn` (anonymous) | POST | `{ email, password }` | `SignInResult` `{ token, expiresAt, user: { userId, email, firstName, lastName, roleId, roleName, organizationId, organizationName }, roles, menu, organizations, requiresOrganization }`; 200, 400, 401, 403 | `Donor.usp_Authentication_GetUser` | controller, validator, service, e2e |
| Authentication | `SelectOrganization` | POST | `{ organizationId }` | `SignInResult`; 200, 400, 401, 403 | `Donor.usp_Authentication_GetUser` (role Admin) | same |
| Authentication | `SwitchRole` | POST | `{ roleId }` (1 to 3) | `SignInResult`; 200, 400, 401, 403 | `Donor.usp_Authentication_GetUser` | same |
| Authentication | `GetSession` | GET | - | `SessionResult` (no token); 200, 401 | `Donor.usp_Authentication_GetUser` | same |
| Authentication | `ChangePassword` | POST | `{ currentPassword, newPassword }` | 200, 400, 401, 422 | `Donor.usp_Authentication_ChangePassword` | same |
| Authentication | `ForgotPassword` (anonymous) | POST | `{ email }` | always 200 with the neutral message (400 for an invalid body) | `Donor.usp_PasswordReset_Manage` 1 | same |
| Authentication | `ResetPassword` (anonymous) | POST | `{ token, newPassword }` | 200, 400, 422 | `Donor.usp_PasswordReset_Manage` 3 | same |
| Registration | `GetOrganizations` (anonymous) | GET | - | `[{ organizationId, organizationName }]` | `Donor.usp_Registration_Manage` 1 | same |
| Registration | `CheckEmail` (anonymous) | POST | `{ email, organizationId }` | `{ status }`: `New`, `Existing` or `AlreadyMember` | `Donor.usp_Registration_Manage` 2 | same |
| Registration | `SignUp` (anonymous) | POST | `{ organizationId, firstName, lastName, email, password }` | 201 new account, 200 joined, 409 already a member, 422 wrong password of the existing account or organisation not open, 403 account deleted or membership removed, 400 | `Donor.usp_Registration_Manage` 3 (role always 3) | same |

ActionId 2 of `Donor.usp_PasswordReset_Manage` (read a token) has no endpoint yet: the reset page posts the token straight to `ResetPassword`.

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `PasswordReset:ResetUrl` (Development `http://localhost:5186/reset-password`, the others `<set-at-deployment>`), `ApplicationFilePath`). **User secrets** (`UserSecretsId` in the API project, as Parish): `ConnectionStrings:ConnString` (SQL login, database `optionccom_ed`), `Database:DbMasterKeyPassword` and `Database:DefaultUserPassword` (the values scripts `001` and `002` of `Source/Database/Optionccom_ed` were applied with; the owner moves them to the vault). `JWTSetting:AccessTokenMinutes` is not set, so the default (1440) applies, as in Parish. Mail is off (`SendMailFlag` 0): `ForgotPassword` logs that it would send, and **in Development only** it writes the reset link to the log. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend/SKILL.md` section 3.

## 6. Tests

`API.Tests` (74): `Controllers/Donor/DonorControllerSwaggerDocsTests.cs`, `Controllers/{Authentication,Registration}/*ControllerTests.cs` (anonymous actions, service call, status to HTTP), `Controllers/Fakes.cs`, `Validators/{Authentication,Registration}/*ValidatorTests.cs`, `Security/SecurityTests.cs` (token claims with `OrganizationId`; `DonorRoleAccessFilter` with the real service: no user 401, wrong role 403, licence or membership gone 403). `Application.Tests` (55): `Services/{Authentication,PasswordReset,Registration}/*ServiceTests.cs` and `Services/Fakes.cs`. End to end: `.claude/phases/Donor/phase-0-foundation/e2e-phase0.ps1` (52 cases on its own fictional organisations and accounts, removed in `finally`), run direct on 5086 and through the gateway on 5080.

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/Donor/CatholicConnect.Donor.API --launch-profile http   # http://localhost:5086 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/donor/swagger/docs.json
```

## 8. Open items

- Token issuing: **settled** (phase 0, 2026-11-14): the Donor service issues the tokens of donor-app users (`Security/JwtTokenGenerator.cs`, shared `JWTSetting`), with the shared claim `SessionField.OrganizationId` (`UserContextData.OrganizationId`), written only by Donor.
- The legacy `HaveDMSOrgAccess` gate of the Admin menu entry "In Hand Cash/Gift/Check" is not applied yet (phase 2, the In Hand page).
- `CheckEmail` tells an anonymous caller whether an e-mail has an account (the legacy `validate-publicuser-email` did the same; owner rule "follow the legacy").
- The sign-up password follows the strength rule, so an existing account with an older weak legacy password changes it before it can join another organisation through `SignUp`.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (section 4), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../../Platform/backend/SKILL.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `../README.md`). If the code and this note disagree, the code wins: fix the note.
