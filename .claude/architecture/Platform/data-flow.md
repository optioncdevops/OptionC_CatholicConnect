# Platform - Data flow (cross-cutting)

> **Scope:** the flows that belong to no single service: browser to Vite app to gateway to service; sign-in and tokens per portal; users, roles, menu rights and how a menu row becomes a page; the database layout and which service shares which tables; files; mail; audit logging; notifications; reports; the table "service -> what it calls"; and the order to bring a new parish live. Written 2026-12-17 from `backend.md`, `database.md`, `frontend.md`, `service-index.md`, `schema-index.md` of this folder and verified in code (cited per claim). **The code wins; "unverified" marks what was read from a note and not re-proved.** The flows inside one service are in `../{S}/dataflow.md` (index in section 12); the AI Assistant is `../AIAssistant/dataflow.md`.

## 1. The picture

```text
 Browser (React SPA, Vite)                  one app per API: Source/Frontend/{parish-acutis,diocese,parish,event,donor,congregation,seminary,job-portal,institution}
   |  axios httpClient (src/app/config/httpClient.ts): baseURL = VITE_API_BASE_URL (the GATEWAY, https://localhost:5080 in Development, .env.development)
   |  Authorization: Bearer <token from the session store (Zustand persist 'cc-session' in localStorage)>
   v
 Gateway (YARP) :5080   routes /{prefix}/{**catch-all} -> service, PathRemovePrefix, 10 MB body cap (per-route upload cap), CORS, no auth, no DB
   v
 Service API :5081..5091  (Controller -> Service -> Repository -> stored procedure)  -- JWT validated with the shared key, UserContextData rebuilt from claims
   v
 SQL Server: optionccom_parish (ConnString) | optionccom_ed (Event, Donor, EdConnString of ParishAcutis and JobPortal) | audits (AuditLogDB, Serilog tables)
```

Verified: `Gateway/CatholicConnect.Gateway/Program.cs` (reverse proxy, `UseCors`, `GatewayUploadLimits.ApplyAsync`, `MapReverseProxy`; no `UseAuthentication`), `GatewayServiceCatalog.cs` (route `Match.Path = "{PathPrefix}/{**catch-all}"`, transform `PathRemovePrefix`), `GatewayUploadLimits.cs` (`DefaultMaxRequestBodySize` 10 MB, `RouteOrder` -1 for upload routes; the only configured upload route is job-portal `/api/v1/Application/Apply`, 50 MB), `appsettings.Development.json` `Gateway:Services`.

### 1.1 Ports, prefixes, audiences (verified in gateway and service `appsettings.Development.json`)

| Service | Port | Gateway prefix | `JWTSetting:Audience` (Development) | Issues tokens | Frontend app (dev port, per CLAUDE.md) |
|---|---|---|---|---|---|
| ParishAcutis | 5081 | `/parish-acutis` | `CatholicConnect.Clients.ParishAcutis` | yes (Acutis staff) | `parish-acutis` 5181 |
| AIAssistant | 5082 | `/ai-assistant` | `CatholicConnect.Clients` + additional `...ParishAcutis` | no | none (panel inside diocese/parish; pages inside parish-acutis) |
| Diocese | 5083 | `/diocese` | `CatholicConnect.Clients` | yes | `diocese` 5183 |
| Parish | 5084 | `/parish` | `CatholicConnect.Clients` | yes | `parish` 5184 |
| Event | 5085 | `/event` | `CatholicConnect.Clients` (+ a `Participant` scheme for the public portal, now removed from the frontends) | yes | `event` 5185 |
| Donor | 5086 | `/donor` | `CatholicConnect.Donor` | yes | `donor` 5186 |
| Congregation | 5087 | `/congregation` | `CatholicConnect.Clients.Congregation` | yes | `congregation` 5187 |
| Report | 5088 | `/report` | `...ParishAcutis` + additional `CatholicConnect.Clients` | no | none (viewer opened by parish/diocese) |
| Seminary | 5089 | `/seminary` | `CatholicConnect.Clients.Seminary` (unverified in file, per notes) | yes | `seminary` 5189 |
| JobPortal | 5090 | `/job-portal` | `CatholicConnect.JobPortal` | yes | `job-portal` 5190 |
| Institution | 5091 | `/institution` | `CatholicConnect.Clients.Institution` (per notes) | yes | `institution` (5191 per notes) |

Next free port 5092 (`backend.md` 1.4). `Source/Backend/src/Services/EventAcutis/` still has project folders on disk but is not a service (removed 2026-12-07, not in the gateway).

## 2. Request flow through one service (chain P1)

1. SPA page -> hook -> service -> `httpClient` (`Source/Frontend/{app}/src/app/config/httpClient.ts`): adds the Bearer header, retries a safe request once, turns failures into `ApiError`, signs the user out on a 401 only when the request carried the token of the still-open session.
2. Gateway: matches the prefix, strips it, proxies to `UpstreamOrigin`, enforces the body cap, adds forwarded headers. Swagger/Scalar are aggregated at `/swagger` and `/scalar`.
3. Service host pipeline (`backend.md` 2.4): Serilog -> `AddCommonServicesSetup` (registers scoped `UserContextData`) -> FluentValidation -> DI -> auth -> CORS -> exception middleware -> `UseAuthentication` -> `LoggingContextMiddleware` (adds `UserId`, `ActionName`) -> `UseAuthorization` -> controllers.
4. Global filters (order -1 / -1000): the service's `FeatureAccessFilter` (or `StaffAccessFilter` in AIAssistant) re-reads the right from SQL (section 4.4), BEFORE model binding and validation.
5. Controller (one return line) -> Service (the only try/catch, builds `ResultArgs`, `AppLogger`) -> Repository (Dapper through `IDapperHandler`, stored procedure `{Schema}.usp_{Feature}_Manage` with `@ActionId` from `DefaultNumber`) -> SQL Server.
6. Response: `ResultArgs` envelope (`StatusCode`, `StatusMessage` written by the API from message catalogs, `ResultData`); the SPA shows `statusMessage` unchanged in a toast titled with the page name.

## 3. Sign-in and tokens per portal

There is **one access token, no refresh token**: `JwtTokenGenerator` of the issuing service sets `Expires = now + JWTSetting:AccessTokenMinutes` (default 1440) (`Parish/.../Security/JwtTokenGenerator.cs` line 35). Role/parish switches (`SwitchRole`, `SwitchParish`) issue a NEW token; the session ends on expiry or a 401 and the user signs in again. Verified: no `Refresh` action exists in the Authentication controllers (only `GetSession`, `SignIn`, `SwitchRole`, `SwitchParish`, `ChangePassword`, `ConsumeLoginTransfer`, `AuthenticateLaunch`, password reset actions).

| Portal | Issuer service / action | Claims written (verified in the generator) | Audience | Who may sign in |
|---|---|---|---|---|
| Acutis staff | ParishAcutis `Authentication/SignIn` (rate limited `AuthenticationAttempts` 10/min) | `UserId, UserName, Email, FirstName, LastName, RoleId` | `...Clients.ParishAcutis` | `ParishAcutis.UserDetails` |
| Diocese | Diocese `Authentication/SignIn`, `SwitchRole`, `ConsumeLoginTransfer`, `AuthenticateLaunch` (CFR) | `UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, Portal=diocese` | `CatholicConnect.Clients` | `dbo.UserDetails` with Diocese portal access |
| Parish | Parish `Authentication/SignIn`, `SwitchRole`, `SwitchParish`, `ConsumeLoginTransfer`, `AuthenticateLaunch` | `UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, ParishId, Portal=parish` | `CatholicConnect.Clients` | `dbo.UserDetails` of the parish |
| Event | Event `Authentication/SignIn` + CFR launch | `UserId, ..., RoleId, DioceseId, ParishId` (no `Portal`) | `CatholicConnect.Clients` | users of `optionccom_ed` |
| Donor | Donor `Authentication/SignIn`, `SelectOrganization`, CFR launch | `UserId, ..., RoleId, OrganizationId` | `CatholicConnect.Donor` | `optionccom_ed` accounts |
| Congregation | Congregation `Authentication/SignIn` | `UserId, ..., CongregationId, ProvinceId, HouseId, PortalRole` | `...Clients.Congregation` | congregation accounts |
| Seminary / Institution / JobPortal | own `Authentication` | own ids (`SeminaryId/StaffId/SeminarianId`, `InstitutionId`, JobPortal `SignInMethod`) | own audiences | own accounts (not `dbo.UserDetails` ids in Seminary) |

Because Diocese, Parish and Event share the audience `CatholicConnect.Clients`, a token of one validates on the others: the `Portal` claim (written ONLY by the Diocese and Parish generators) is what AIAssistant uses to tell the portals apart. `UserContextData` (`CatholicConnect.Unified/Models/UserContextData.cs`) is the one user object (`UserId, DioceseId, ParishId, OrganizationId, RoleId, CongregationId, ProvinceId, HouseId, PortalRole, SignInMethod, SeminaryId, StaffId, SeminarianId, InstitutionId, Portal`); it is built per request by `FromClaims`; audit columns and scope come only from it, never from the request body.

### 3.1 Password sign-in (chain P2)

1. SPA login page posts `{email, password}` to `/{portal}/api/v1/Authentication/SignIn` through the gateway.
2. `AuthenticationService.SignInAsync` -> repository -> `{Schema}.usp_Authentication_GetUser`-style read: the password is compared INSIDE SQL Server (`dbo.fn_PasswordEncrypt/Decrypt`, AES-256, `PasswordEncrypted` column; `Source/Database/README.md` rules 9-11). Unknown e-mail and wrong password give the same "Invalid Email Or Password." (UnAuthorized); only after a correct password is a disabled/locked account told so (Forbidden) (`Parish/.../AuthenticationService.cs` doc comment).
3. The service loads the roles of the user and the MENU for the role (`lookup.Menu`: `{Portal}.ModuleFeature` joined with `{Portal}.ModuleRight`), generates the token and returns `SignInResult { User, Roles, Menu, Token, ExpiresAt }`.
4. SPA `useSession.login(token, user, roles, menu)` stores them in the persisted Zustand store `cc-session` (localStorage); `clearCfrSession` / `clearSessionNotice` on login and logout (`stores/sessionStore.ts`).
5. Every next call carries the token; `GetSession` re-reads user/roles/menu.

### 3.2 "Sign In As": Acutis staff opens a diocese or parish portal (chain P3)

1. In `parish-acutis` (Dioceses or Parishes list/users page) the row action calls `Diocese|Parish/CreateLoginTransfer?id=` (frontend `dioceseService.ts` line ~80).
2. ParishAcutis `LoginTransferService` -> `dbo.usp_LoginTransfer_Manage` ActionId 1 (diocese) or 2 (parish): creates a `dbo.LoginTransfer` row (guid `Id`, `TargetPortal` 2 Diocese / 3 Parish, `TargetUserId` = the administrator `dbo.UserDetails` id, `CreatedBy` = Acutis user, expiry 2 minutes, `UsedAt` NULL). Refused when there is no administrator account or it cannot sign in (script `076_dbo_LoginTransfer.sql`).
3. The API returns the target; the frontend opens `LoginTransfer:DioceseUrl|ParishUrl` (`Unified/LoginTransfer/LoginTransferSetting.cs`) + `?transferId=` in a new tab (`toAutoLoginUrl`).
4. The portal app route `/auto-login` (`modules/auto-login/pages/AutoLoginPage.tsx`) removes the id from the address bar and posts it to `Authentication/ConsumeLoginTransfer` (anonymous).
5. The Diocese/Parish service calls `usp_LoginTransfer_Manage 3` (ONE `UPDATE ... SET UsedAt ... OUTPUT`, single use, portal must match), then signs the administrator in like step 3.1 (issues a normal token) and the page goes to the dashboard. The row is never deleted (audit of who signed in as whom).

### 3.3 CFR launch / auto-login from the app hub (chain P4)

1. CFR (the separate app-hub product) opens `{app}/sso/authorization?code=...` (routes `cfr-launch` module in diocese, parish, event, donor, job-portal, institution, congregation as present).
2. The page posts the code to `Authentication/AuthenticateLaunch` (anonymous).
3. The service calls `ICfrLaunchClient.ExchangeCodeAsync` (`DPCommon/.../Services/CfrLaunch/CfrLaunchClient.cs`): signs in to CFR with the client credentials of the API's `CfrSync` section (secrets only from user secrets/environment), exchanges the one-time code and reads e-mail, CFR user, product and the chosen diocese/parish.
4. The service finds the local user (`Parish.usp_Authentication_FindLaunchUser` for Parish) and issues a normal token; refuses when there is no matching account. Event/Donor may hand over between apps (`CfrLaunch:RedirectToLastApp`, false in every file since 2026-12-03; unverified in files).
5. The SPA stores CFR widget keys in `sessionStorage` (`app/utilities/cfrSession.ts`) for the CFR App Switcher widget (script URL from `.env`).

## 4. Users, roles, menu rights and "menu row -> page"

### 4.1 Where the accounts live

| Table | Meaning | Source |
|---|---|---|
| `dbo.UserDetails` | accounts of Diocese and Parish portals (and the AI allowed-user candidates); has portal-access flags (`HasInstitutionPortalAccess`, `LastAppId` for Event/Donor); password in `PasswordEncrypted` | `2.Script/005_dbo_UserDetails.sql`, `009`, `014`, `815` |
| `dbo.Role` | roles common to all services: `RoleType` 0 every portal (global), 1 diocese-own, 2 parish-own (`056_dbo_Role_ParishId`), 3 position (`004`, `056`) | `2.Script/004`, `056` (CHECK in 004 lists 0,1,3; 056 widens it: unverified which final) |
| `ParishAcutis.UserDetails` | Acutis staff | `020`, `051` |
| `Seminary.UserAccount`, `Congregation` accounts, `Institution.InstitutionUser`, `JobPortal.Account`, `optionccom_ed` users | per-portal logins | each service's `database.md` |

### 4.2 Rights tables (the menu IS the right model)

| Service | Menu table (`ModuleFeature`) | Right table (`ModuleRight`, `AccessRight` 1 Read/Write, 2 Read Only, 0/no row = Deny) | Scope of a right |
|---|---|---|---|
| ParishAcutis | `ParishAcutis.ModuleFeature` | `ParishAcutis.ModuleRight` | per role (global); `UserRight` page |
| Diocese | `Diocese.ModuleFeature` (44+ rows) | `Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)` - **no default row: missing = Deny** (`094_Diocese_UserRight.sql`) | per diocese + role |
| Parish | `Parish.ModuleFeature` | `Parish.ModuleRight (ParishId NULL = default row, RoleId, FeatureId, AccessRight)` - effective right = parish row, else default row (`057_Parish_UserRight.sql`, `054`) | per parish + role, default rows for all parishes |
| Event, Congregation, Seminary, Institution | `Event.ModuleFeature`, `Congregation.ModuleFeature`, ... | `Event.ModuleRight`/`RoleRight`, `Congregation.ModuleRight`, `Institution.ModuleRight` + `UserModuleAccess`, Seminary permission groups | per service |
| Donor | menu per role, no feature rights | `[DonorRoleAccess]` role check | role |

Columns of a menu row (the SPA type `MenuEntry`, `app/types/session.ts`): `featureId, parentId, title, kind (0 section header, 1 top item/group, 2 child), routePath, icon, sortOrder, accessRight`.

### 4.3 Menu row -> sidebar -> page (chain P6)

1. A migration script seeds `{Portal}.ModuleFeature` (e.g. `008_Diocese_ModuleFeature.sql`, `054_Parish_ModuleFeature.sql`, later numbered scripts add rows). `Id` is the **feature id** used by `[FeatureAccess(PortalFeature.X)]` in the controllers (enum `DioceseFeature`/`ParishFeature` in the Unified/Application project).
2. Rights rows give a role Read/Write or Read Only on that feature (User Rights page in the portal: `UserRight` controller; Acutis `UserRight` for global/cross-diocese rights).
3. On sign-in / `GetSession` / role switch the API returns the role's menu: only features the role may use (rows with a right).
4. SPA `useSession.menu` -> `buildNav(menu)` (`app/components/layout/navTree.ts`: sorted by `sortOrder`; kind 0 header, kind 1 link or group, kind 2 children; a group with one usable child shows that page directly) -> sidebar/top nav in `AppLayout`.
5. **A menu row only makes a LINK.** The page exists only when the app registers a route for `routePath` in `src/app/routes/index.tsx` (each module exports `{x}Routes`; `placeholder` module for unbuilt pages; `*` -> NotFound). A menu row with no route opens the not-found page; a route with no menu row is reachable only by URL/button and `useFeatureAccess(routePath)` then denies it (a page outside the menu has `canRead` false).
6. Inside the page `useFeatureAccess(routePath)` (`app/hooks/useFeatureAccess.ts`) finds the entry by `routePath`: `canRead` = entry exists, `canWrite` = `accessRight === 1`; an EMPTY menu gives full access (prototype mode). **This only hides controls.**
7. The server decides: every guarded action carries `[FeatureAccess(Feature)]` (action level wins over class level) and the service's `FeatureAccessFilter` calls `AuthenticationService.CheckFeatureAccessAsync(feature, requiresWrite)` which reads `usp_ModuleRight_GetAccess` **fresh on every request** (Parish: `ModuleRightGetAccess`; verified in `Parish/.../AuthenticationService.cs` lines 74-100): `UserId <= 0` -> 401; GET/HEAD need Read or Read/Write, other verbs need Read/Write, else 403; a failure -> 500. So a role changed in the database takes effect on the next call, though the SPA menu updates only at the next sign-in or `GetSession`.
8. To add a page: menu row script (+ rights rows) -> `[FeatureAccess]` on the controller actions -> module + route in the app -> (Diocese/Parish only) the AI knowledge steps (`../AIAssistant/dataflow.md` section 6).

### 4.4 Rights per service filter (verified/stated)

ParishAcutis `FeatureAccessFilter` (order -1, before validation); Diocese/Parish menu-right filters; Congregation/Institution/Seminary filters re-read account, membership and right (order -1000); Donor `DonorRoleAccessFilter` re-reads role, organisation and licence; AIAssistant `StaffAccessFilter` (staff audience + `usp_StaffAccess_Check`). Details: `backend.md` 2.5.

## 5. Database layout (chain P7)

| Database | Connection key | Used by | Notes |
|---|---|---|---|
| `optionccom_parish` (Development name; committed placeholder `CatholicConnect`) | `ConnectionStrings:ConnString` | Diocese, Parish, ParishAcutis, Congregation, Report, Seminary, AIAssistant, JobPortal, Institution | verified for AIAssistant/JobPortal/ParishAcutis in appsettings; per `database.md` 1 for the others |
| `optionccom_ed` | `ConnectionStrings:ConnString` for Event and Donor; `EdConnString` for ParishAcutis (`IEdDapperHandler`) and JobPortal (verified: `JobPortal...AuthenticationRepository.cs`, `ServiceExtension.cs`) | legacy Event/Donor database (copy of the legacy ecosystem); schema `Event`, `Donor`, `Survey`, `Access`, `dbo`; ParishAcutis schema exists there too (`Optionccom_ed/062`) | scripts in `Source/Database/Optionccom_ed/` (own numbering) |
| audit database (`CatholicConnect_AuditLog`, `audits` in Development) | `ConnectionStrings:AuditLogDB` | Serilog SQL sinks of every host except the gateway | tables created by the logger; never read by the application |

Script folders (`Source/Database`): `1.GoLiveScript` (one-time, destructive: first diocese administrator, first Acutis administrator, clear church data, legacy migration, xref match), `2.Script` (numbered `{NNN}_{Schema}_{Topic}.sql`, T-SQL, `optionccom_parish`), `Optionccom_ed` (Donor/Event, own numbering), `AIAssistant` (own numbering 001-034, applied after `2.Script`), plus generated all-in-one folders. Rules: re-runnable, never edit an applied script, `dbo` for objects common to all services, otherwise the schema named after the service, `@ActionId` first parameter from `DefaultNumber` (`README.md` rules 1-8).

### 5.1 Schema ownership and sharing

| Schema | Owner service | Also touched by |
|---|---|---|
| `dbo` (common) | none (shared) | `dbo.Diocese`, `dbo.Parish` (written by ParishAcutis; read by Diocese, Parish, AIAssistant, Report), `dbo.UserDetails`, `dbo.Role`, `dbo.LoginTransfer`, `dbo.Congregation*`, `dbo.ChurchEvent/News/Newsletter/Circular` (Diocese + Parish via DPCommon), `dbo.ReligiousPerson`, `dbo.Institution*`, `dbo.LegacyDioceseXref/LegacyUserXref` |
| `ParishAcutis` | ParishAcutis | AIAssistant (menu rows 19-31, staff right) |
| `Diocese`, `Parish` | Diocese, Parish | AIAssistant data-tool procedures read them; Report reads Parish procedures |
| `Congregation`, `Seminary`, `Institution`, `JobPortal`, `Event`, `Donor`, `AIAssistant` | each service | - |
| `EventAcutis` | none (exists from script 001 only) | - |

### 5.2 DPCommon: Diocese, Parish, Congregation (and others) share code and tables

`Source/Backend/src/Shared/Common/DPCommon` (Application + Infrastructure projects; referenced by Diocese, Parish, Congregation, Institution, JobPortal - verified by `.csproj` grep). Its services (verified directory): `ChurchEvent`, `News`, `Newsletter`, `Circular` (same actions for Diocese and Parish, tables in `dbo`), `Congregation*` (Absence, Approval, Assignment, Document, Formation, House, Member, Parish, ParishView, Presence, Request), `Institution*` (Institution, Compliance, Invitation, Report), `OwnerSeminary`, `ReligiousPerson`, `UserSignature`, `CfrLaunch`, `LegacySync`. A change there is a change to several services at once. Files of these features live in one folder, `{Doc_BasePath}\DPCommon` (section 7).

### 5.3 EDCommon: Event and Donor (and ParishAcutis) share the organisation CFR sync

`Shared/Common/EDCommon` has `Services/CfrSync` (verified). Event and Donor (and ParishAcutis, through `IEdDapperHandler`) use `dbo.OrganizationCfr`, `dbo.CfrSyncAudit`, `dbo.usp_CfrSync_Manage` in `optionccom_ed` (`Optionccom_ed/040..041`, `079`, `080`); one `dbo.Organizations` row serves both products; since 2026-11-30 organisations are managed only in ParishAcutis (`Organization` controller, feature 14, `OrganizationPayment`), Donor SuperAdmin removed.

## 6. How a diocese/parish/organisation record reaches other systems

### 6.1 ParishAcutis save of a parish (chain P8; same shape for a diocese)

1. Acutis staff submit the Parish add form (`parish-acutis` -> `Parish/SaveParish`).
2. `ParishService.AddParishAsync` (verified): stores the logo with a server-chosen name in the ParishAcutis-side logo folder, calls `IParishRepository.AddParishAsync(input, input.Password, logoName)` -> `ParishAcutis.usp_Parish_Manage` creates the `dbo.Parish` row AND the administrator `dbo.UserDetails` account (the password is encrypted in SQL). Outcomes Created / Conflict (code, parish e-mail, admin e-mail) / 422 (diocese, country, state, clergy).
3. After the save: `ICfrSyncQueueService.QueueParishAfterSaveAsync` (CFR sync in the background; failure logged, never changes the answer) and `ILegacySyncService.QueueAsync(LegacySyncKind.Parish)` (queue to the legacy OptionC system, owner decisions O16/O17; the Diocese `LegacySyncWorker` is the consumer for Diocese-side items).
4. `CfrSyncQueueWorker` / `CfrSyncUserWorker` (ParishAcutis hosted services, verified in `ServiceExtension.cs`) push parish and administrator to the CFR DataSync API (`CfrSync` settings, HTTP client `CfrSyncConstants.HttpClientName`); `CfrSyncQueueProcessor` does nothing while CFR is not configured (rows wait).
5. `dbo.Diocese.CustomersType`/`dbo.Parish.CustomersType` (1 Customer, 2 Non-Customer, 3 Former, 4 Temporarily Closed) drive which dioceses/parishes get an AI account by default (AIAssistant script 027).

### 6.2 Organisation (Event/Donor) CFR sync (chain P9)

ParishAcutis `OrganizationCfrSync` / `CfrSync*` controllers -> EDCommon `CfrSyncRepository` over `IEdDapperHandler` -> `optionccom_ed` `dbo.usp_CfrSync_Manage` -> CFR with one client per product (`EventDonorCfrSync:*` in ParishAcutis; `CfrSync:Event|Donor` in Event and Donor). Secrets only from user secrets or environment.

### 6.3 Legacy sync (chain P10)

Diocese and ParishAcutis queue creates/updates/deletes of dioceses and parishes to the legacy OptionC Diocese API (`LegacyDioceseApi:*`, links in `dbo.LegacyDioceseXref` / `dbo.LegacyUserXref`); the Diocese API runs a background `LegacySyncWorker` (verified registration). The Diocese `LegacyDiocese` controller is a guarded forwarder for school pages. Signing keys are secrets (never committed). Details: `../Diocese/backend.md` section 5 (unverified here).

## 7. Files (chain P11)

`ApplicationFilePath:Doc_BasePath` is ONE common folder, identical in every service of an environment (Development `D:\CatholicConnectData\`; empty in other environments until deployment). Each host names its portal folder in code: `services.AddFileHandlerSetup(configuration, FilePortalFolder.X)` (`Unified/Services/ServicesExtension.cs`; verified per host):

| Host | Folder under Doc_BasePath |
|---|---|
| ParishAcutis | `ParishAcutis` (+ `AddDPCommonFileHandlerSetup()` giving it keyed access to `DPCommon` for diocese and parish logos) |
| Diocese and Parish | `DPCommon` (both write the same folder: logos, signatures, banners, news/event/newsletter/circular files) |
| Event, Donor, Congregation, Seminary, Institution, AIAssistant (stores no file today), JobPortal | `Event`, `Donor`, `Congregation`, `Seminary`, `Institution`, `AIAssistant`, `JobPortal` |
| Report | no writer; read-only reader of `{Doc_BasePath}\DPCommon` for the parish logo and the priest's signature on certificates (`Report.API/ServiceExtension.cs`) |

`FileHandlerService` is rooted at the portal folder, refuses folder names that are not one name, resolves relative paths against the root, rejects escapes, reduces client file names. Files leave a service only through its authenticated download action. Event is the one exception: it falls back to its own `wwwroot` when `Doc_BasePath` is empty (D42). Logos/signatures: script `scripts/migrate-logo-signature-files.ps1 -CommonRoot <Doc_BasePath>` is a one-time move per environment after database scripts 691-695 (one logo per diocese/parish, one signature per account). **Donor reads CHMS organisation logos over HTTP from the ParishAcutis anonymous `OrganizationLogo/GetOrganizationLogoImage`** (`AcutisLogo:BaseUrl`, named client `AcutisLogo`, 5 s, 2 MB, no redirects; `Donor.API/ServiceExtension.cs` line 73) when the file is not in Donor's own folder.

## 8. Mail (chain P12)

`CatholicConnect.Unified.MailService` (`ISmtpMailService.SendMailAsync`, one retry; `MailContents` branded bodies: new user credentials, password reset code/link, Institution invitation/access/compliance reminder). Settings `SMTPMailConfig` in every service; `SendMailFlag` `"0"` is committed (sending OFF); real values from environment/user secrets only. Senders (verified by grep of `ISmtpMailService` users): Congregation, Diocese (password reset), Donor, Event (booking/invitation/participant; forgot-password via an in-memory outbox and `MailQueueWorker`), Institution, JobPortal (and its digest worker), Parish (Mass request, Profile e-mail change code), ParishAcutis (password reset), DPCommon (News, Institution invitation). Password reset flow: Forgot -> a hashed single-use 30-minute token row (`ParishAcutis.PasswordReset`, per-service equivalents) -> mail with `PasswordReset:ResetUrl` link -> Reset page.

## 9. Audit and logging (chain P13)

- **Logger audit:** `AddSerilogConfiguration(contentRoot, AuditLogDB, LogName.X)` (verified in every `Program.cs`): console + daily file `serilogs/{LogName}_.log` + SQL tables `{LogName}_audit_log`, `_error_logs`, `_warning_logs`, `_debug_logs` in `AuditLogDB`, created at startup only when the database answers within 3 s, otherwise console/file only. `LoggingContextMiddleware` adds `UserId` and `ActionName` to every event. `BaseController.AuditSeriLog(...)` exists in `Core` and `Report` but **nothing calls it** (verified by grep).
- **Business audit in the data:** audit columns (`CreatedBy`, `UpdatedBy`, ...) always from `UserContextData`; `dbo.LoginTransfer` (who signed in as whom), per-service history tables (`AIAssistant.ConfigAuditLog`, `...Event` tables, `PendingAction` rows, `DataToolExecution`, `SecurityEvent`), `dbo.CfrSyncAudit`, Parish Audit Report page (feature `AuditReport`, church health). Log text written with `AppLogger.LogX`; never a value, token or password.

## 10. Notifications

- **Parish in-app notifications:** `Parish.Notification` (one row per recipient user of the parish: title, plain-text content, optional route, read flag, soft delete) written inside the transaction of the feature that notifies (`usp_SacramentRequest_Manage` insert -> notification to the pastor; decide -> notification to the requester) (`2.Script/081_Parish_NotificationRequest.sql`); read through `Notification/GetNotifications`, `GetNotificationSummary`, `MarkNotificationRead`, `MarkAllNotificationsRead`, `DeleteNotification`; the SPA `NotificationBell` (parish app) calls the summary; the Communication Center page (`CommunicationCenter` 15 actions) is the bigger inbox.
- **Diocese -> parishes:** `Diocese.ParishNotification` (`146`, `ParishNotification` controller: Save/Cancel/Get...) sends notifications to the staff of parishes; the AI action `CreateParishNotification` proposes one (scope fixed to "Every Parish").
- **Job Portal:** in-app notices + a digest mail by `JobPortalWorker` (off in every environment).
- **CFR Arc Alerts:** Parish `CfrArcAlertsClient` keeps a person's alert preferences in step with CFR (HTTP; unverified beyond the doc comments).

## 11. Reports (chain P14)

Report service (`src/Report`, DevExpress Reporting, the only host with that package; no portal and no `ApiActionName` actions): four sacrament certificates (Baptism, Confirmation, First Holy Communion, Matrimony) as templates, served through the viewer endpoint `DXXRDV` and the designer `DXXRD` (+ `CertificateDesignerController.GetDesignerModel`). Flow: Parish (and, since 2026-12-14, Diocese) SPA opens `/report/...` through the gateway (`apiServiceRoot('report')`, `API_PREFIX.report`, `modules/reports`, `report-settings`) with the **portal token**; the Report API accepts audience `...Clients.ParishAcutis` plus additional `CatholicConnect.Clients` (verified setting shape in notes), runs the report's scope and right check (every certificate needs a `ParishId`; calls `Parish.usp_ModuleRight_GetAccess` and ActionId 7 of the sacrament procedures per `../Report/backend.md`) and reads the parish logo and priest signature from `{Doc_BasePath}\DPCommon`. Templates: `Parish.CertificateTemplate` / `ParishCertificateTemplate` / `DioceseCertificateTemplate` (diocese sets one for all its parishes). All other reports (member, family, directory, custom, mass request, diocese reports) are normal portal endpoints (`Print`/`Export` actions in the owner service), not the Report service.

## 12. Service -> what it calls (chain P15)

| Service | Database(s) | Calls another service over HTTP | Calls external | Background workers | Shares code |
|---|---|---|---|---|---|
| Gateway | none | all services (YARP) | - | - | - |
| ParishAcutis | `ConnString` + `EdConnString` | - | CFR DataSync (Diocese/Parish + two Event/Donor products), legacy Diocese API (queue), MattMoney (payment-setting key encryption) | `CfrSyncQueueWorker`, `CfrSyncUserWorker` | EDCommon (org CFR sync), DPCommon file folder |
| Diocese | `ConnString` | legacy OptionC Diocese API (forwarder + sync) | CFR launch | `LegacySyncWorker` | DPCommon |
| Parish | `ConnString` | - | USCCB reading feed, MattMoney (store), CFR (launch, Arc Alerts), SMTP | `ReadingFeedWorker`, `StoreReservationExpiryWorker`, `StorePaymentJobWorker` | DPCommon |
| Congregation | `ConnString` | - | SMTP | - | DPCommon |
| Event | `ConnString` -> `optionccom_ed` | - | MattMoney, CFR launch, SMTP | `MailQueueWorker` | EDCommon |
| Donor | `optionccom_ed` | ParishAcutis (`OrganizationLogo/GetOrganizationLogoImage`) | MattMoney, CFR launch, SMTP | `RecurringChargeJob` (when enabled) | EDCommon |
| Seminary | `ConnString` | - | - | - | (owner side uses DPCommon `OwnerSeminary` from Diocese/Congregation) |
| Institution | `ConnString` | - | CFR launch, SMTP | `ComplianceReminderJob` | DPCommon |
| JobPortal | `ConnString` + `EdConnString` | - | CFR launch, SMTP | `JobPortalWorker` (off) | DPCommon (reference) |
| Report | `ConnString` | - | - | - | reads DPCommon folder |
| AIAssistant | `ConnString` (`optionccom_parish`) | Diocese API, Parish API (through gateway, user's token, approved actions only) | Anthropic, OpenAI-compatible, Gemini | `AISettingRefreshHostedService`, `AIRetentionHostedService`, `AIFaqAutoLearnHostedService` | reads `dbo.*`, `Diocese.*`, `Parish.*`, `ParishAcutis.*` tables |

Services never reference each other's projects; the only runtime HTTP calls between services are Donor -> ParishAcutis (logos) and AIAssistant -> Diocese/Parish (actions) (verified by grep of `AddHttpClient` in every `ServiceExtension.cs`).

## 13. End to end: "a new parish goes live" (chain P16, setup order)

Prerequisite per environment (owner): databases and `2.Script` applied in number order (+ `AIAssistant` scripts after it), `Doc_BasePath` provided, JWT key identical in every service, `Cors:AllowOrigin` on the gateway, SMTP/CFR/MattMoney secrets from environment, `1.GoLiveScript` (first administrators) run once after a backup.

1. **Diocese exists** (ParishAcutis Dioceses page, `Diocese/SaveDiocese`): `dbo.Diocese` + its administrator; `CustomersType`, time zone (`Diocese.usp_DioceseTimeZone_Manage`; AI data answers use it); queued to CFR and legacy.
2. **Roles and rights**: the diocese's roles (`dbo.Role` RoleType 1) and `Diocese.ModuleRight` rows (diocese administrator's rights via the Diocese `UserRight` page or the Acutis `UserRight` page with `applyToAll`).
3. **Parish created** (ParishAcutis Parishes page `Parish/SaveParish`, or Diocese portal Parishes page / `ParishImport`): `dbo.Parish` (main parish) + the parish administrator `dbo.UserDetails`; mission parishes have no administrator. Queued to CFR (`CfrSyncQueue`) and legacy.
4. **Parish menu and rights**: `Parish.ModuleFeature` is global; `Parish.ModuleRight` default rows (`ParishId` NULL) apply until the parish saves its own; parish-own roles are `dbo.Role` RoleType 2 (`ParishId`).
5. **First sign-in**: Acutis staff use Sign In As (3.2) or the administrator signs in (3.1) or via CFR (3.3); the token carries `DioceseId`, `ParishId`, `Portal=parish`.
6. **Profile and files**: Parish profile (logo, pastors, church profile) writes `{Doc_BasePath}\DPCommon`; Report reads logo/signature from there for certificates.
7. **Data**: families, members, staff, sacramental registers (Parish module), imports (Excel templates), mass schedule, ministries, announcements/news/events (DPCommon shared with the Diocese).
8. **CFR sync** completes in the background (ParishAcutis CFR Sync page shows status; retry on failure).
9. **AI chat**: for a parish with `CustomersType` 1 script 027 already created an active `AIAssistant.TenantAiAccount`; staff (parish-acutis) link a platform key + models and allowed users (`../AIAssistant/dataflow.md` 4.4); the chat button shows when `GetAIAssistantStatus` is available. A parish that becomes Active Customers later has no account until 027 is run again (adds missing ones).
10. **Optional**: Virtual Store settings and MattMoney keys (Acutis `OrganizationPayment` for orgs; Parish `StorePaymentAccount`), Communication Center, surveys, Parish 360.

## 14. Index of per-service data-flow notes (other agents write them in parallel; link only)

| Service | File |
|---|---|
| Parish | `../Parish/dataflow.md` |
| Diocese | `../Diocese/dataflow.md` |
| Institution | `../Institution/dataflow.md` |
| ParishAcutis | `../ParishAcutis/dataflow.md` |
| Event | `../Event/dataflow.md` |
| Donor | `../Donor/dataflow.md` |
| Congregation | `../Congregation/dataflow.md` |
| Seminary | `../Seminary/dataflow.md` |
| JobPortal | `../JobPortal/dataflow.md` |
| Report | `../Report/dataflow.md` |
| AIAssistant | `../AIAssistant/dataflow.md` |

## 15. Index of flow chains

P1 request through one service; P2 password sign-in; P3 Sign In As; P4 CFR launch; P5 per-request rights (4.3 step 7); P6 menu row -> page; P7 database layout; P8 parish save and sync; P9 organisation CFR sync; P10 legacy sync; P11 files; P12 mail; P13 audit and logging; P14 reports; P15 service -> calls table; P16 new parish goes live.

## 16. Unverified in this pass

- Seminary and Institution audience strings (per notes; not opened), Institution dev port, `RoleType` final CHECK after script 056, `CfrLaunch:RedirectToLastApp` values, Report audience settings in the committed files, legacy sync internals and `dbo.LegacyDioceseXref` usage, which sender calls `ISmtpMailService` in each flow, Arc Alerts client behaviour.
- Which shared database actually holds which scripts (the notes say Pilot, Staging, Live hold few of the recent scripts); nothing database-side was run.
- Stored procedure bodies (`usp_Authentication_*`, `usp_Parish_Manage`) were not read; behaviour is from doc comments and notes.
- Frontend apps other than `parish`/`diocese` were not opened; the sign-in store, `useFeatureAccess`, `buildNav` and the CFR session helper were read in `Source/Frontend/parish/src/app` only (the F-15 set keeps them byte-identical, except `seminary`).
