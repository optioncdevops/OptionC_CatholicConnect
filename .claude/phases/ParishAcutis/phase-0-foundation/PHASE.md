# Phase 0 - Foundation

State: Testing | Depends on: the Diocese migration scripts 001 to 018 (shared tables) | Legacy pages: login, session shell, dashboard, no-access | New objects: 3 scripts (019 to 021), 1 go-live script, 3 procedures, 2 tables, 3 endpoints, 0 new pages (the shared sign-in page and layout are wired to the API)

## 1. Scope (items)

| Item | Old page / API | New | State |
|---|---|---|---|
| 0.1 | Login `/` -> `UserAuthentication/AcutisAuthenticateAsync` | Sign in `/login` -> `Authentication/SignIn` | Tested (API) |
| 0.2 | session objects in localStorage | `Authentication/GetSession`, session store | Tested (API) |
| 0.3 | menu from `acutis.ModuleFeatures` / `ModuleRights` | `ParishAcutis.ModuleFeature`, `ParishAcutis.ModuleRight`, menu in the answer | Tested (API) |
| 0.4 | no server check | `FeatureAccessFilter` + `usp_ModuleRight_GetAccess` | Migrated (unit); end to end in phase 1 |
| 0.5 | logout | shared "Sign Out" | Migrated |
| 0.6 | `AcutisAuthentication/ChangeUserPasswordById` | `Authentication/ChangePassword` (API; page in phase 1) | Tested (API) |
| 0.7 | dashboard placeholder | shared landing page | Migrated |
| 0.8 | no-access / 404 pages | shared Not Found page | Migrated |
| 0.9 | first administrator (data existed) | `1.GoLiveScript/002_ParishAcutis_FirstAdministrator.sql` | Tested |
| 0.10 | five hard-coded roles | `dbo.Role` ids 36 to 40, role type 4 | Tested |

Deferred to phase 7: forgot / reset password (needs SMTP). Dropped: the anonymous change of any password, the password-less transfer sign-in, the `Profile/*` calls.

## 2. Design

**Tables / columns** (all in `optionccom_parish`)
- `dbo.Role`: constraint `CK_Role_RoleType` now allows 4 (Acutis); rows 36 Acutis Admin, 37 Member Service, 38 Developer PM, 39 Developer, 40 Clerical (`IsSystem = 1`). Script `019_dbo_Role_Acutis.sql`.
- `dbo.UserAccount.HasAcutisPortalAccess bit NOT NULL DEFAULT 0` (same pattern as `HasDiocesePortalAccess`). An Acutis account has no diocese and no parish, so the Diocese sign-in (inner join on the diocese) can never find it. Script 019.
- `ParishAcutis.ModuleFeature` (Id, ParentId, Title, Kind 0/1/2, RoutePath, Icon, SortOrder, IsActive; 9 seeded rows: Dashboard, Administration header, Diocese, Parish, User Details, Settings header, User Rights, Data Acquisition, Liturgy Calendar) and `ParishAcutis.ModuleRight` (RoleId, FeatureId, AccessRight 0/1/2; unique `(RoleId, FeatureId)` INCLUDE AccessRight; role 36 seeded with Read/Write on the 7 pages). Script `020_ParishAcutis_ModuleFeature.sql`.

**Procedures** (script `021_ParishAcutis_Authentication.sql`; distinct jobs, so `usp_{Feature}_{Purpose}` and no ActionId)
- `ParishAcutis.usp_Authentication_GetUser(@Email, @UserId)`: result 1 the account with its hash and state, result 2 the menu of its role; one round trip, index seeks only.
- `ParishAcutis.usp_ModuleRight_GetAccess(@UserId, @RoleId, @FeatureId)`: 0 / 1 / 2, re-reads the account (active, unlocked, not deleted, Acutis flag, role).
- `ParishAcutis.usp_Authentication_ChangePassword(@UserId, @PasswordHash, @UpdatedBy)`.

**Backend** (`CatholicConnect.ParishAcutis.*`): `AuthenticationController` (`SignIn` anonymous, `GetSession`, `ChangePassword`), `AuthenticationService` (hash verified with `HashEncryption`, one message for every refusal that could reveal an account, disabled / locked only after a correct password), `AuthenticationRepository`, `JwtTokenGenerator` (shared `JWTSetting`; claims UserId, UserName, Email, FirstName, LastName, RoleId), `FeatureAccessAttribute` + `FeatureAccessFilter` (ready for the first guarded controller), `ParishAcutisFeature` / `AccessRight` enums, message catalog, `AuthenticationLimits`, validators `SignInDTOValidator` and `ChangePasswordDTOValidator`.

**Frontend** (`parish-acutis`): `app.config.ts` `authApi = 'parishAcutis'` (the shared `authService` then calls `Authentication/SignIn`), `NAV_ITEMS` for prototype mode, placeholder routes titled from the menu for the six pages not built yet. No shared file changed.

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Plaintext-recoverable passwords (`EncryptUserPassword`), password decrypted in SQL, sent in clear to SQL | PBKDF2-SHA256 hash verified in C#; no password or hash in any answer |
| Three different sign-in messages (user, password, inactive) | One message for any failure that could reveal an account |
| JWT with role "0", no user id, derived key the API never validated, 1-day life | Claims the API uses, shared `JWTSetting` key validated by every service, lifetime from `AccessTokenMinutes` |
| Menu XML returned even on failure, `bit` access, edited only by hand | menu rows, `tinyint` 0/1/2, rights re-read on every request, a role with no rights gets headers only |
| Client-stored encrypted session | session store; token validated by the API |

## 4. Work breakdown

- [x] Database: scripts 019, 020, 021, go-live 002 (applied twice, re-runnable)
- [x] Backend: constants, DTOs / results, repository, service, controller, validators, token generator, access filter, DI
- [x] `dotnet build` of the API: 0 errors, 0 warnings
- [x] End to end: `e2e-phase0.ps1` against the running API and the development database (27 / 27)
- [x] Frontend: app wiring, nav, placeholder routes; `npm run check` passes (41 tests)
- [ ] Unit tests (service, controller, validators, security) - written by a helper agent, result recorded in `LOG.md` / `TEST.md`
- [ ] Full solution `dotnet build CatholicConnect.slnx --no-incremental` and `dotnet test`
- [ ] Architecture notes (ParishAcutis backend / database / frontend, Platform backend / database / frontend), `Doc/Backend/README.md`, `Source/Database/2.Script/README.md`, `Source/Database/README.md`
- [ ] Through the gateway (5080): sign-in route check
- [ ] Browser click-through (owner)

## 5. Definition of done

Skill section 6 gates 1 to 8 for items 0.1 to 0.10; the open boxes above are the remaining work.
