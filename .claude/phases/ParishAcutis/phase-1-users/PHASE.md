# Phase 1 - User administration and profile

State: **Testing (backend and frontend built; the owner's browser click-through is open)** | Depends on: phase 0 | MAPPING items: 1.1 to 1.7 | Pages: User Details list, Add / Edit user, delete, profile, change password page

This file is the plan. Details of the legacy behaviour are in `Doc/Migration/ParishAcutis/Inventory/`; the decisions are in `Doc/Migration/ParishAcutis/README.md` section 3 (defaults taken, not confirmed by the owner). Before starting: re-read the skill (`.claude/skills/legacy-migration/SKILL.md`), confirm with the owner any decision this phase says is open, and take the next free script number (**022** at the time of writing; used 022 to 025, next free **026**).

## 1. Scope (items)

| Item | Old page / feature | New API / outcome |
|---|---|---|
| 1.1 | User list `/user-details` | `User/GetUsers` (paged, sorted, searched) |
| 1.2 | Add / Edit user (multipart, photo) | `User/GetUser`, `SaveUser`, `UpdateUser` |
| 1.3 | Delete user | `User/DeleteUser` (soft; not yourself, not the last active Acutis Admin) |
| 1.4 | User photo | `User/GetPhoto` (authorised), saved under `Doc_BasePath` |
| 1.5 | Profile and change password pages | `Authentication/GetSession`, `ChangePassword` (exist) |
| 1.6 | Country and state lists | `Lookup/GetCountries`, `GetStates?countryId=` |
| 1.7 | Unused common lookups | Dropped |

## 2. Design

- **Tables.** `ParishAcutis.UserProfile` 1:1 with `dbo.UserAccount` (UserId PK and FK; MiddleName nvarchar(50); HomePhone, CellPhone, OfficePhone nvarchar(20); Address1, Address2 nvarchar(150); City nvarchar(50); StateId and CountryId with FKs to `dbo.State` / `dbo.Country`; ZipCode nvarchar(20); PhotoFileName nvarchar(255)). Filtered index on `dbo.UserAccount (PrimaryRoleId) INCLUDE (FirstName, LastName, Email, IsActive) WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0` for the list. The legacy dead columns (Fax, Disabled, IsEnforcePassword, IsSystemUser, LastPasswordChange, LastLoginDate, RoleName) are not created.
- **Procedures.** `ParishAcutis.usp_User_Manage` (`@ActionId` 1 insert, 2 update, 3 delete, 4 get by id, 5 paged list, 6 roles of type 4), in one transaction for insert and update (account + profile); e-mail uniqueness through `UX_UserAccount_Email` and an in-transaction check; guards on delete. `ParishAcutis.usp_Lookup_Manage` (1 countries, 2 states of a country).
- **Backend.** `UserController` and `LookupController`, `[Authorize]` + `[FeatureAccess(ParishAcutisFeature.UserDetails)]` (lookups: signed in), DTOs inherit the narrowest base, validators (required Mobile and Work Phone, lengths equal to the columns, zip by country, password policy on create), audit columns from `UserContextData` only, no password or hash in any result, photo validated by signature, type and size (1 MB, PNG / JPEG) and stored under `Doc_BasePath` with a server-chosen name.
- **Frontend.** `modules/users` (list with the `server` `DataTable`, form), `modules/profile` (read-only profile, change password), services `userService` / `lookupService` with mock branches, types, mocks, routes; remove `user-details` from `PENDING_PATHS`.

### 2.1 Design as built (differences from the plan above)

- Scripts: `022` `ParishAcutis.UserProfile` + three filtered name / first name / e-mail indexes (instead of the single role index of the plan: the list sorts and searches by name, and the plan check chose these); `023` `usp_User_Manage` ActionIds 1 to 7 (the plan listed 1 to 6; **7 = photo file name** was added so the photo endpoint reads one value); `024` `usp_Lookup_Manage`; `025` the narrow `IX_UserAccount_AcutisStatus` index found by the plan check.
- Procedure results: actions 1 to 3 return one row `Result` (new id, 1, or a negative status) and `PreviousPhotoFileName` (the file the service must delete). Guards: -6 last active Acutis Admin (delete, deactivate or change role: also guarded on update), -7 delete self.
- Endpoints (9 + 2): `User` GetUsers, GetUser, GetRoles, GetPhoto (file), SaveUser, UpdateUser, DeleteUser; `Lookup` GetCountries, GetStates. Contract for the frontend: `API-CONTRACT.md`.
- Shared code touched: `BaseController.ApiFileResultArgs` + `FileDownloadResult` (CatholicConnect.Unified.Models) to answer a stored file without a path (rule 0.18 point 4); `Params.Common` gained `Id`, `CreatedBy`, `RoleId`, `CountryId`, `PasswordHash` (moved from `Params.Authentication`).
- The multipart form binds an empty field as null; `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes` is set in this API so the validator's catalog message is what the user sees.

### 2.2 Frontend as built (2026-11-09)

- App `Source/Frontend/parish-acutis`, no shared file touched (rule F-15; `app/routes/index.tsx`, `modules/placeholder/routes.tsx` and `modules/dashboard` are app-specific). New: types `app/types/user.ts`; services `userService`, `lookupService`, `profileService` (each with a mock branch, texts of the API); mocks `mocks/users.ts`, `mocks/lookups.ts`; module `modules/users` (`/user-details`, `/user-details/new`, `/user-details/:id`: list page with the server-bound `DataTable`, form page, hooks `useUsers` / `useLookups` / `useObjectUrl`, `schema.ts`); module `modules/profile` (`/profile`: read-only account and the change password form). `user-details` left `PENDING_PATHS`.
- The account menu of the layout is shared code with no Profile entry, so `/profile` is reached from a "My Profile" button on the dashboard (an app-specific page) and by its address. Adding a Profile entry to the shared account menu would be a change to all six apps; left for the owner to decide.
- The photo is fetched as a blob through `httpClient` (bearer token) and shown through the shared `Avatar` with an object URL revoked on unmount; a new photo is chosen with the shared `FileUpload` (PNG / JPEG, 1 MB) and previewed the same way.

## 3. Optimisations

Legacy returns every user with the decrypted password and filters in the browser; the new list is server-paged with prefix search and a sort whitelist and carries no password. The 28-parameter procedure becomes one `Manage` procedure with typed parameters. Create honours the Status; update changes only the columns the form edits; the creator is never replaced.

## 4. Work breakdown

- [x] Re-check the legacy inventory and `MAPPING.md` rows for the items; log any difference
- [x] Owner answers to the open decisions recorded in `LOG.md` (none given: the defaults of the README were taken and logged)
- [x] Database: numbered script(s), applied twice, plans checked on 100,000 rows (022 to 025)
- [x] Backend: constants, DTOs / results, repository, service, validators, controller with `[Authorize]` and `[FeatureAccess]`, DI, Swagger text, tests in the mirrored folders
- [x] Frontend: types, services with mock branch, hooks, schema, pages, routes; `PENDING_PATHS` updated; `npm run check` (2026-11-09: 112 tests, zero warnings; the sidebar entry comes from the API menu)
- [x] End-to-end script `e2e-phase1.ps1` in this folder and its run recorded in `TEST.md` (73 / 73, also through the gateway)
- [x] Self-review (skill section 11) recorded in `TEST.md` "Coverage check" (backend part)
- [x] Architecture notes in both places, `Doc/`, script READMEs, `MAPPING.md`, `PHASES.md` (backend and frontend parts)
- [ ] `SUMMARY.md` (backend part written; the coordinator finishes it now that the frontend is built)
- [ ] Browser click-through of the new pages by the owner (`TEST.md` UI cases, `Not Run`)

## 5. Definition of done

Skill section 6, gates 1 to 8, for items 1.1 to 1.7.
