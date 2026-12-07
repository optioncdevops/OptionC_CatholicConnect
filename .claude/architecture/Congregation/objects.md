# Congregation Service - Database objects

> **Scope:** the inventory part of `database.md` of the Congregation service: the objects of the schema `Congregation` and the `dbo` objects this service calls, with the script of each.

## 2. Objects of this service

Rule 0.25 as read in RC10 (owner decision 2026-11-23): what only the Congregation service uses is in `Congregation`; what two or more services use stays in `dbo`. Scripts 440 to 453 were applied twice to `optionccom_parish` on 2026-11-23; 454 is written, not applied.

### 2.1 Schema `Congregation`

| Kind | Object | Script | Notes |
|---|---|---|---|
| Schema | `Congregation` | `440_Congregation_Schema.sql` | RC10 |
| Table | `Congregation.ModuleFeature` | `441_Congregation_ModuleFeature.sql` | the portal menu, 14 rows (Kind 0 section header, 1 top item): 1 Dashboard `/`, 12 Congregation (header), 2 Dioceses, 3 Houses, 4 Members, 5 Formation, 6 Assignments, 7 Away & Abroad `/away-and-abroad`, 8 Works, 9 Parishes, 14 Reports `/reports` (`IsActive` 0 until the app has its page; its right is still checked), 13 Administration (header), 10 Users, 11 My Profile `/profile`; the ids, routes and icons of the static menu the app showed in RC6 / RC7. 15 rows with 15 Seminaries (script 627, below). `CongregationFeature` mirrors the ids |
| Table | `Congregation.ModuleRight` | `441_Congregation_ModuleFeature.sql` | `CongregationId` NULL = the default row (a congregation row wins; no page writes one yet), `PortalRole` tinyint CHECK 1 / 2 (the portal roles, not `dbo.Role` rows), `FeatureId`, `AccessRight` 0 Deny / 1 Read/Write / 2 Read Only, audit columns; `UX_CongregationModuleRight` (CongregationId, PortalRole, FeatureId) INCLUDE (AccessRight). Default rows: Provincial 14 (Read/Write everywhere except 2 Dioceses and 14 Reports, Read Only); Local Superior 10 (Read/Write on 1, 3, 4, 5, 7, 11, 12, 13; Read Only on 6 and 14; none on 2, 8, 9, 10) |
| Procedure | `Congregation.usp_ModuleRight_Manage` | `442_Congregation_ModuleRight_Manage.sql` | 1 the access right of a feature for a congregation and portal role (the congregation row, else the default row, else 0; `IsActive` not read), 2 the menu (active features with right 1 / 2, by `SortOrder`) |
| Function | `Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId)` | `443_Congregation_PortalScope.sql` | was `dbo.fn_CongregationPortalScope` (392): inline table-valued, the presences in the token's scope with diocese, diocese country and congregation type |
| Procedure | `Congregation.usp_Authentication_Manage` | `444_Congregation_Authentication_Manage.sql` | was `dbo.usp_CongregationAuthentication_Manage` (352): 1 get the account by e-mail or id with `PasswordMatches` (never the password), 2 record a sign-in, 3 change password |
| Procedure | `Congregation.usp_PasswordReset_Manage` | `445_Congregation_PasswordReset_Manage.sql` | was `dbo.usp_CongregationPasswordReset_Manage` (352, v2 355): 1 token for an e-mail (rate limit), 2 reset |
| Procedure | `Congregation.usp_Portal_Manage` | `446_Congregation_Portal_Manage.sql` | was `dbo.usp_CongregationPortal_Manage` (354, v2 372, v3 378): read only, 1 dashboard counts, 2 presence list, 3 presence get, 4 house options |
| Procedure | `Congregation.usp_House_Manage` | `447_Congregation_House_Manage.sql` | was `dbo.usp_CongregationPortalHouse_Manage` (393): 1 insert, 2 update, 3 delete, 4 get, 5 list |
| Procedure | `Congregation.usp_Member_Manage` | `448_Congregation_Member_Manage.sql` | was `dbo.usp_CongregationPortalMember_Manage` (394, v2 402, v3 404, v4 405): 1 insert person and membership, 2 update, 3 delete (unlink), 4 get, 5 list, 6 transfer, 7 transfer history |
| Procedure | `Congregation.usp_Formation_Manage` | `449_Congregation_Formation_Manage.sql`, then `547` (search) and `618` (no Diaconate, not applied) | was `dbo.usp_CongregationPortalFormation_Manage` (395): 1 list, 2 member history, 3 stage options (without 17 Diaconate since 618), 4 save row (17 refused on a new or changed row since 618), 5 delete row |
| Procedure | `Congregation.usp_Assignment_Manage` | `450_Congregation_Assignment_Manage.sql` | was `dbo.usp_CongregationPortalAssignment_Manage` (396): 1 insert, 2 update, 3 end, 4 delete, 5 get, 6 list, 7 target options (kinds 3 to 5 start Pending) |
| Procedure | `Congregation.usp_Absence_Manage` | `451_Congregation_Absence_Manage.sql` | was `dbo.usp_CongregationPortalAbsence_Manage` (397): 1 insert, 2 update, 3 return, 4 delete, 5 get, 6 list, 7 options |
| Procedure | `Congregation.usp_Work_Manage` | `452_Congregation_Work_Manage.sql` | was `dbo.usp_CongregationPortalWork_Manage` (398): 1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options |
| Procedure | `Congregation.usp_Parish_Manage` | `453_Congregation_Parish_Manage.sql` | was `dbo.usp_CongregationPortalParish_Manage` (399): 1 list, 2 propose (a Pending link) |
| Drop (dbo) | the 10 old `dbo` procedures and `dbo.fn_CongregationPortalScope` | `454_dbo_CongregationPortal_Drop.sql` | **written, not applied** (needs the owner's go-ahead); nothing calls the `dbo` copies after 443 to 453 |

The bodies of 443 to 453 are the live definitions of the `dbo` objects on 2026-11-23, unchanged except the schema and the names of the moved objects (checked: the definition text is equal after the renames). As before, the scope comes from the token through `fn_PortalScope`, and every write runs the Diocese procedure of RC1 to RC5 (`dbo.usp_Congregation{House,Member,Assignment,Absence,Work,Parish}_Manage`) with the presence's diocese and type, so its rules and codes apply; the lists span every presence in scope and add `DioceseName`.

### 2.2 `dbo` objects this service uses (shared, they stay in `dbo`)

| Kind | Object | Script | Used for |
|---|---|---|---|
| Procedure | `dbo.usp_CongregationUser_Manage` | `353_dbo_CongregationUser_Manage.sql` | `User/*` (1 insert, 2 update, 3 deactivate, 4 get, 5 list, 6 reset password; scope `@CongregationId` / `@ScopeProvinceId` from the token, `@ManagedRole` 2); also called by ParishAcutis (Provincial onboarding) |
| Procedure | `dbo.usp_CongregationReport_Get` (v2 `423`) | `420_dbo_CongregationReport_Get.sql`, `423_..._V2.sql` | `Report/*` through the DPCommon `CongregationReportRepository` (actions 1 to 3, scope `@CongregationId` / `@ProvinceId` / `@HouseId`); also the Diocese `CongregationReport` (`@DioceseId`) |
| Tables | `dbo.CongregationUser`, `dbo.CongregationPasswordReset`, `dbo.UserDetails` (`HasCongregationPortalAccess`) | `351`, `350` | the portal accounts and reset tokens (read and written through the procedures above) |
| Tables and procedures | the congregation tables (`dbo.CongregationPresence`, `CongregationHouse`, `CongregationMember`, `CongregationAssignment`, `CongregationAbsence`, `CongregationWork`, `CongregationParish`, `CongregationMemberTransfer`, `ReligiousPerson*`) and `dbo.usp_Congregation{House,Member,Assignment,Absence,Work,Parish}_Manage` | RC0 to RC8 (`../Platform/schema-index.md`) | read and written only through the `Congregation.usp_*` procedures above |

**Seminaries (2026-11-30, Seminary Portal owner side; owner approved the menu rows; applied to the development database on 2026-12-01):** `627_Congregation_ModuleFeature_Seminaries.sql` adds `Congregation.ModuleFeature` 15 "Seminaries" `/seminaries` (Kind 1, SortOrder 11, after Parishes 10 and before Users 13; `CongregationFeature.Seminaries`) and the default `Congregation.ModuleRight` row: Read/Write for the Provincial (PortalRole 1) only, none for a Local Superior; only new rows are inserted. The procedure the page calls, `Seminary.usp_OwnerSeminary_Manage` (script 625), is in the `Seminary` schema (`../Seminary/database.md`), called through the DPCommon `OwnerSeminaryRepository`.
