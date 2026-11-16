# Phase 0 - Event Foundation

State: Testing | Depends on: the shared tables of earlier migrations (scripts 001 to 076: `dbo.UserDetails`, `dbo.Role`, `dbo.UserRole`, `dbo.Parish`, `dbo.Diocese`, the password objects of 042) | Legacy: the EMS menu and layout (`Doc/Migration/Event/Inventory/B_event_support_modules.md` E-B.146, E-B.151 to E-B.155) and the organiser password change (`A_event_registration_orders.md` E-A.5) | New objects: 3 scripts (077 to 079), 2 tables, 1 column, 3 procedures, 4 endpoints, 0 new pages (the shared sign-in page and layout are wired to the API; a "Coming Soon" page for every menu entry)

Decisions in force (`Doc/Migration/Event/README.md`, confirmed by the owner on 2026-11-13): EV1 the tenant is the parish (`ParishId` in the token), EV2 the Event service issues the tokens of its staff, EV10 passwords are checked and encrypted in SQL Server, never returned.

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| E-B.146 | `ems-access-info` (which modules an account may use) | `[EMS].[GetEMSRoleAndAccess]` | the menu and rights in the sign-in and session answers (`Event.ModuleFeature` x `Event.ModuleRight`) | Tested (API) |
| E-A.5 | organiser change password (`event-change-password`, Donor API `Update-password`) | donor user table | `Authentication/ChangePassword` (checks the current password; the page comes with a profile page in a later phase) | Tested (API) |
| E-B.151 | layout `_LayoutEMS.cshtml` (session hidden fields, session check, app switcher) | - | the shared `AppLayout` with the session store; session check by the token (`Authentication/GetSession`) | Migrated |
| E-B.152 | menu `_LayoutEMSMenu.cshtml` | menu procedures | the menu from the API: 6 section headers and 27 pages (script 078) | Tested (API) |
| E-B.153 | event menu `_GetEventMenuNavaigation.cshtml` (feature flags show or hide pages) | event settings flags | by right, not by flag; the flags come with the event settings of phase 2 | Migrated |
| E-B.154 | `_EventInfo.cshtml` (event header, preview link) | - | the event header comes with phase 2 (events); nothing to build now | Migrated (no code) |
| E-B.155 | shared partials (`_NoRecords`, `_PageLoader`, grid scripts) | - | the shared components of `src/app` (empty states, loaders, `DataTable`) | Migrated (shared code exists) |

Not carried over (legacy defects and holes, never reproduced): the password returned by the API and compared in the browser, the universal and static-token bypasses, the organiser token accepted by every endpoint, the organisation and user ids taken from the browser, the anonymous session-writing helpers, the password reset by participant id only.
Deferred to later phases: participant sign-up and sign-in (phase 5), donor sign-in (Donor phase 0), forgot and reset password by mail (SMTP is off).

## 2. Design

**Tables / columns** (script `077_dbo_UserDetails_EventPortalAccess.sql`, `078_Event_ModuleFeature.sql`)
- `dbo.UserDetails.HasEventPortalAccess bit NOT NULL DEFAULT 0`: the account may sign in to the Event portal; the administrator of a parish (`dbo.Parish.AdminUserId`) may always.
- `Event.ModuleFeature` (Id = the `EventFeature` value for the 27 pages, 31 to 36 the section headers, Kind 0 header / 1 item, RoutePath, Icon, SortOrder, IsActive; 33 rows) and `Event.ModuleRight` (ParishId NULL = default of the role, or a parish row that wins; RoleId; FeatureId; AccessRight 0 Deny / 1 Read-Write / 2 Read-Only; unique `(ParishId, RoleId, FeatureId)` INCLUDE AccessRight). Defaults: Read/Write on every page for the roles 1 Admin, 6 Pastor, 7 Staff, 11 Associate Pastor, 12 Assistant Pastor (135 rows); nothing for 8, 9, 10.

**Procedures** (script `079_Event_Authentication.sql`; distinct jobs, so `usp_{Feature}_{Purpose}` without ActionId; the same shape as Parish): `Event.usp_Authentication_GetUser(@Email, @UserId, @RoleId, @Password)` (account with `PasswordMatches`, held roles, menu of the active role), `Event.usp_ModuleRight_GetAccess(@ParishId, @UserId, @RoleId, @FeatureId)` (0/1/2, re-reads the account), `Event.usp_Authentication_ChangePassword(@UserId, @CurrentPassword, @NewPassword, @UpdatedBy)`.

**Backend** (`CatholicConnect.Event.*`): `AuthenticationController` (`SignIn` anonymous, `SwitchRole`, `GetSession`, `ChangePassword`), `AuthenticationService`, `AuthenticationRepository`, `JwtTokenGenerator` (shared `JWTSetting`; claims UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, ParishId), `FeatureAccessAttribute` + `FeatureAccessFilter` (global MVC filter), `EventFeature` and `AccessRight` enums, `EventMessages` / `EventLogMessages`, `AuthenticationLimits`, validators `SignInDTOValidator`, `SwitchRoleDTOValidator`, `ChangePasswordDTOValidator`, `ApiActionName.Event`, `Params.Common` / `Params.Authentication`, `StoredProcedure` (3 names). Reuses `SessionField.ParishId` and `UserContextData.ParishId` (no shared code changed).

**Frontend** (`event`): `app.config.ts` `authApi = 'event'`, `moduleTitle = 'Event'`; `.env.development` `VITE_DATA_SOURCE=api`; `modules/placeholder` with `PENDING_PATHS` (the 26 pages with no module yet; `/` is the dashboard) and a `ComingSoonPage` titled from the menu entry. No shared file changed.

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Sign-in checked in the browser against a password the API returned; a universal password in script; a static token as a bypass | the password is compared in SQL Server and never leaves it; one answer for an unknown e-mail and a wrong password; no bypass |
| Organiser and participant tokens accepted alike by every endpoint; ids from the client | the token carries the parish and the role; every action checks the right of the role on the feature in that parish, re-reading the account |
| Menu hidden or shown by event flags in the layout | menu by right, with parish rows only where a parish differs from the default (a new parish needs no rows) |

## 4. Work breakdown

- [x] Database: scripts 077, 078, 079 written, applied twice to the local scratch database `CcEventScratch` (LocalDB); counts verified (33 features, 135 rights, 3 procedures, 1 column)
- [x] Backend: constants, DTOs / Results, repository, service, validators, controller, security, DI, `ApiActionName.Event`
- [x] Tests: Event API 32, Event Application 29; the whole solution builds with 0 warnings and 0 errors; every test project passes
- [x] End to end: `e2e-phase0.ps1` 36 / 36 direct (5085) against the scratch database
- [x] End to end through the gateway (5080): 36 / 36 against the scratch database (gateway in the Staging environment, http upstreams)
- [ ] Scripts applied to the development database `optionccom_parish`: not reachable from the session
- [x] Frontend: `event` wired to the API, placeholder pages; `npm run check` (18 test files, 66 tests, 0 warnings)
- [x] Notes: `.claude/architecture/Event/{backend,database,frontend}`, `Platform/{backend,database,frontend}`, `Source/Database/2.Script/README.md`, `Doc/Migration/Event/MAPPING.md`, `PHASES.md`, this folder
- [ ] Owner: browser click-through (`TEST.md` UI cases)

## 5. Definition of done

The gates of skill section 6. Open until: the scripts are applied to the development database, the gateway run, and the owner's click-through.
