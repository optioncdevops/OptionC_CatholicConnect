# Phase 0 - Foundation

State: Testing | Depends on: the shared tables of the Diocese and ParishAcutis migrations (scripts 001 to 052: `dbo.UserDetails`, `dbo.Role`, `dbo.UserRole`, `dbo.Parish`, `dbo.Diocese`, the password objects) | Legacy pages: sign-in, session shell, role switch, change password, route guard, rights lookup (`Doc/Migration/ParishPortal/Inventory/A_auth_shell_dashboard_admin.md` sections 0 to 2) | New objects: 3 scripts (053 to 055), 2 tables, 1 column, 3 procedures, 4 endpoints, 1 shared claim, 0 new pages (the shared sign-in page and layout are wired to the API; a "Coming Soon" page for every menu entry)

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| 0.1 | Sign-in `/` -> `UserAuthentication/AuthenticateAsync` | `[Parish].[UserAuthentication]` | Sign in `/login` -> `Authentication/SignIn` | Tested (API) |
| 0.2 | session objects in localStorage (8 keys) | - | `Authentication/GetSession`, session store | Tested (API) |
| 0.3 | menu from `Parish.ModuleFeatures` x `Parish.ModuleRights`; sidebar | same | `Parish.ModuleFeature`, `Parish.ModuleRight`, menu in the answer, sidebar from the menu | Tested (API) |
| 0.4 | role switch `UserAuthentication/GetRoleBaseMenu` (anonymous, no new token) | `[dbo].[FetchRoleBaseMenus]` | `Authentication/SwitchRole` (a held role only, new token) | Tested (API) |
| 0.5 | page rights lookup `UserRights/GetAccessRights`; `PrivateRoutes` (one route guarded) | `[Parish].[FetchAccessRights]` | `FeatureAccessFilter` + `Parish.usp_ModuleRight_GetAccess` on every action; `useFeatureAccess` in the app | Migrated (unit and database); end to end with the first guarded controller (phase 1) |
| 0.6 | change password `Profile/ChangeUserPasswordById` (ActionId 0) | `[Parish].[UpdatePassword]` | `Authentication/ChangePassword` (API; the page comes with My Profile, phase 1) | Tested (API) |
| 0.7 | sign-out (clears storage) | - | shared "Sign Out" | Migrated |
| 0.8 | No Access `*`, 404 | - | shared Not Found page; "Coming Soon" for every menu entry not built | Migrated |
| 0.9 | who may sign in (`PortalAccess`, flags) | `dbo.UserDetails` | `dbo.UserDetails.HasParishPortalAccess` or `dbo.Parish.AdminUserId` (decision P3) | Tested (API) |

Deferred: forgot / reset password (SMTP), SSO / Acutis / EDV hand-overs (P9). Dropped (not reproduced): the password-less sign-in by `TransferSSOToken` / `LoginTransferID`, the role chosen by the client, the anonymous password set of any user, the landing page `admin-landing-page`.

## 2. Design

**Tables / columns** (all in `optionccom_parish`)
- `dbo.UserDetails.HasParishPortalAccess bit NOT NULL DEFAULT 0` (the legacy `PortalAccess`). Script `053_dbo_UserDetails_ParishPortalAccess.sql`.
- `Parish.ModuleFeature` (Id = legacy FeatureID, ParentId, Title, Kind 0/1/2, RoutePath, Icon, SortOrder, IsActive; 106 rows, 72 active pages; the entries without a page, the hand-overs and the hidden Accounting block are `IsActive = 0`) and `Parish.ModuleRight` (ParishId NULL = default of the role, or a parish; RoleId; FeatureId; AccessRight 0/1/2; unique `(ParishId, RoleId, FeatureId)` INCLUDE AccessRight). Defaults seeded for roles 1, 6, 7, 11, 12 (445 rows). Script `054_Parish_ModuleFeature.sql`.

**Procedures** (script `055_Parish_Authentication.sql`; distinct jobs, so `usp_{Feature}_{Purpose}` and no ActionId)
- `Parish.usp_Authentication_GetUser(@Email, @UserId, @RoleId, @Password)`: result 1 the account with `PasswordMatches` (checked in SQL Server), parish, diocese and active role; result 2 the held roles; result 3 the menu of the role in the parish (parish row, else default row).
- `Parish.usp_ModuleRight_GetAccess(@ParishId, @UserId, @RoleId, @FeatureId)`: 0 / 1 / 2, re-reads the account (active, unlocked, not deleted, parish not deleted, portal flag or administrator, role held).
- `Parish.usp_Authentication_ChangePassword(@UserId, @CurrentPassword, @NewPassword, @UpdatedBy)`: checks the current password and encrypts the new one in SQL Server.

**Shared code**: `SessionField.ParishId` claim and `UserContextData.ParishId` (`CatholicConnect.Unified`), read from the token in every service; only the Parish service writes the claim.

**Backend** (`CatholicConnect.Parish.*`, mirrored from the Diocese Authentication feature): `AuthenticationController` (`SignIn` anonymous, `SwitchRole`, `GetSession`, `ChangePassword`), `AuthenticationService`, `AuthenticationRepository`, `JwtTokenGenerator` (shared `JWTSetting`; claims UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, ParishId), `FeatureAccessAttribute` + `FeatureAccessFilter`, `ParishFeature` (the 72 page features) / `AccessRight` enums, `ParishMessages` / `ParishLogMessages`, `AuthenticationLimits`, validators `SignInDTOValidator`, `SwitchRoleDTOValidator`, `ChangePasswordDTOValidator`, `ApiActionName.Parish`, `Params.Common` / `Params.Authentication`, `StoredProcedure` (3 names).

**Frontend** (`parish`): `app.config.ts` `authApi = 'parish'`, `moduleTitle = 'Parish'`; `.env.development` `VITE_DATA_SOURCE=api`; `NAV_ITEMS` for prototype mode; `modules/placeholder` (`PENDING_PATHS` = the 71 menu paths not built, "Coming Soon" titled from the menu) registered in `app/routes/index.tsx`. Shared change in all six apps (F-15): `SessionUser.parishId` / `parishName` and `SignInAnswer.user.parishId` / `parishName` (`types/session.ts`), mapped by `toLoginResult` (`services/authService.ts`, test added), and the header's Organization shows `parishName ?? dioceseName` (`AppLayout.tsx`).

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| About 600 rights rows copied per parish by the diocese / Acutis parish-creation procedures (`ParishId = 0` templates) | default rows (`ParishId NULL`) plus parish rows only where a parish differs (decision P4); a new parish needs no rows |
| Sign-in: `READ UNCOMMITTED`, five result sets, XML menu, case-sensitive e-mail compare in one place and case-insensitive in another, `TOP 1` by e-mail | one procedure, three result sets, `UX_UserDetails_Email` seek, the same answer for an unknown e-mail and a wrong password |
| Rights lookup on every navigation (`UserRights/GetAccessRights`, anonymous, ids from the browser) | the menu carries the right of every feature; the server re-reads the right on every action from the token's user, role and parish |
| Role switch without a new token, lost on reload | a new token for the role; the session store keeps it |

## 4. Work breakdown

- [x] Database: scripts 053, 054, 055 written, applied twice to `optionccom_parish`, counts verified
- [x] Backend: constants, DTOs / Results, repository, service, validators, controller, security, DI, `ApiActionName.Parish`, `SessionField.ParishId`, `UserContextData.ParishId`
- [x] Tests: Parish API 32, Parish Application 29, Unified `UserContextDataTests` extended; `dotnet build` 0 / 0; `dotnet test` all pass
- [x] End to end: `e2e-phase0.ps1` 37 / 37 direct (5084) and 37 / 37 through the gateway (5080)
- [x] Frontend: `parish` app wired to the API, placeholder module, shared parish-name change in the six apps; `npm run check` (see `TEST.md`)
- [x] Notes: `.claude/architecture/Parish/{backend,database,frontend}`, `Platform/{backend,database,frontend}`, `Doc/Backend/README.md`, `Source/Database/2.Script/README.md`, `MAPPING.md`, this folder
- [ ] Owner: browser click-through (`TEST.md` UI cases), confirmation of P1 to P11

## 5. Definition of done

The gates of skill section 6: every item of section 1 has a `MAPPING.md` row with a final state; scripts applied twice; build 0 / 0 and tests pass; `npm run check` passes in every app touched with the shared files byte-identical; the end-to-end cases pass; the coverage check of section 11 is in `TEST.md`; `SUMMARY.md` written; notes and `Doc/` updated; no secret in any file. Open until the owner's click-through: the UI cases.
