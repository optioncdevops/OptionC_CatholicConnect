# Phase RC10 - The Congregation service

State: **Closed** 2026-11-23 (script 454 written, not applied: the owner applies it after review) | Depends on: RC6 to RC9 (the portal backend, approvals, reports) | Built in the main folder on branch `dev_religion_congregation` (from a53f3815) | Script numbers 440 to 469 reserved, 440 to 454 used

Owner decisions (2026-11-23):
1. The Congregation portal is its own backend project, like the Parish and Diocese services, on the **same database** (`optionccom_parish`). It replaces decision RC16 ("the API is the Diocese service with a second JWT scheme"). The Provincial manages and assigns as already built. DPCommon becomes shared by three services (Diocese, Parish, Congregation).
2. "Everything should be the same project structure as it is in Diocese and Parish; the same rules apply": one feature folder per controller, the server-side menu and rights (`Congregation.ModuleFeature` / `Congregation.ModuleRight`, a `FeatureAccessFilter`, the menu in the sign-in answer), objects used only by this service in the schema `Congregation` (rule 0.25), the `congregation` app in rule F-15 with its menu from the server.

Design reference: `Doc/Migration/ReligiousCongregation/README.md` section 10 ("Built in RC10"), `.claude/architecture/Congregation/*`.

## 1. Scope (items)

| Id | Item | State |
|---|---|---|
| RC10.1 | Scaffold `CatholicConnect.Congregation` (API / Application / Infrastructure, two test projects), port 5087, gateway `/congregation` (four settings files), Swagger / Scalar, `SwaggerModuleDoc` / `LogName`, own `Doc_BasePath`, launch and publish profiles, appsettings for every environment, solution entries | Built |
| RC10.2 | Own JWT audience `CatholicConnect.Clients.Congregation` (start-up check), the service issues the congregation tokens; the Diocese `Congregation` scheme removed | Built |
| RC10.3 | Move the portal backend (12 controllers, 57 routes) out of the Diocese service, one feature folder per controller, controllers renamed (`CongregationAuthentication` -> `Authentication`, `Portal{X}` -> `{X}`), `ApiActionName.Congregation`, Swagger text, message catalog, limits, data-layer constants; `GetSession` added | Built |
| RC10.4 | Menu and rights like Diocese / Parish: `Congregation.ModuleFeature` / `ModuleRight` (scripts 441, 442), `CongregationFeature`, `FeatureAccessAttribute` (+ `ProvincialOnly`) and `FeatureAccessFilter`; sign-in and session answer `roleId`, `roleName`, `roles`, `menu` | Built |
| RC10.5 | SQL objects of this service in the schema `Congregation` (scripts 440, 443 to 453 from the live definitions); old dbo copies dropped by 454 | Built; 454 not applied |
| RC10.6 | DPCommon shared by three: the congregation report data layer moved into DPCommon (two services call `dbo.usp_CongregationReport_Get`); the Congregation host calls `AddDPCommonSetup()` | Built |
| RC10.7 | Tests moved to the Congregation test projects; new tests (audience, feature access, session, gateway settings) | Built |
| RC10.8 | `congregation` app: prefix `/congregation`, controller names, shared code byte-identical with `parish` (F-15), menu from the server | Built |
| RC10.9 | Database tests, e2e re-pointed and run, notes and documents | Done |

## 2. Design

### 2.1 Structure
Every layer has one folder per feature: Authentication, Dashboard, Presence, House, Member, Formation, Assignment, Absence, Work, Parish, User, Report (Report has no repository: it uses DPCommon's `ICongregationReportRepository`). The read repository of RC6 (dashboard, presences, house options of one procedure) is split into `IDashboardRepository`, `IPresenceRepository` and `IHouseRepository.GetHouseOptionsAsync`. Type names drop the `Portal` / `Congregation` prefixes where the service name says it (`PortalMemberService` -> `MemberService`); `CongregationPortalLimits` keeps its name because DPCommon has `CongregationLimits`.

### 2.2 Access check
`[Authorize]` (default scheme, own audience) on every controller; `[FeatureAccess(CongregationFeature.X)]` per controller, `ProvincialOnly = true` where RC15 makes an action the Provincial's. `FeatureAccessFilter` (order -1000) asks `AuthenticationService.CheckFeatureAccessAsync`: the account fresh (inactive / changed since the token 401), the Provincial rule (403 "Only A Provincial May Perform This Action."), then the role's right (GET needs Read Only or Read/Write, other verbs Read/Write; else 403). `GetPresences` is guarded by the Dashboard feature: it is the diocese drop-down of every page and a Local Superior has no Dioceses page.

### 2.3 Rights
`Congregation.ModuleRight` keys rights by the portal role (1 Provincial, 2 Local Superior, a CHECK, not `dbo.Role` rows: the accounts store 1 / 2 since RC6) and an optional congregation (NULL = default row), as Parish keys by role and parish. Default rights reproduce the RC7 static menu. 14 Reports is inactive (no page yet) but still guards `Report/*`.

### 2.4 Database
No table change. Moved to `Congregation` (bodies equal to the live dbo definitions): `fn_PortalScope`, `usp_Authentication_Manage`, `usp_PasswordReset_Manage`, `usp_Portal_Manage`, `usp_{House,Member,Formation,Assignment,Absence,Work,Parish}_Manage`. Kept in dbo (two or more services): the tables, `usp_CongregationUser_Manage` (ParishAcutis too), `usp_CongregationReport_Get` (Diocese too).

## 3. Work breakdown

- [x] Phase folder, PHASES.md row (In Progress)
- [x] Scripts 440 to 453 written from the live definitions, applied twice, bodies compared
- [x] Script 454 written (not applied: the environment refused the DROP; owner)
- [x] Congregation service scaffold, portal code moved and renamed, Diocese cleaned
- [x] DPCommon report data layer, three members
- [x] Tests moved and adapted, new tests, gateway settings test
- [x] Build 0 / 0, all tests pass
- [x] Frontend (sub-agent): prefix, controllers, F-15, server menu; `npm run check`
- [x] Database tests, e2e rc6 to rc9 against :5087 / :5083 / :5081, gateway run check
- [x] Notes and documents (Congregation folder, Platform, Diocese, Doc, module README section 10)
- [x] PHASES.md Closed, local commit
