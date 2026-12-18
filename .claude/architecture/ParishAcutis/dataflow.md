# ParishAcutis Service - Data flow

> **Scope:** the data flow of the Acutis (platform / CHMS) portal: which page writes which data, through which endpoint, procedure and table, and which other pages, services, background workers and portals reflect it. Written 2026-12-17 from the code (frontend `Source/Frontend/parish-acutis/src/modules/*`, backend `Source/Backend/src/Services/ParishAcutis/*`, scripts `Source/Database/2.Script/*` and `Source/Database/Optionccom_ed/*`; the source is the truth, anything not proven in a file is marked **unverified**). Companion notes: `backend.md`, `database.md`, `frontend.md` (rules and settings), `pages.md` (page catalogue), `endpoints.md`, `objects.md`, `features.md`. Read it to answer "if I add or change X, which page do I use, what happens to the data and who shows it".

## 1. How to read this note

### 1.1 Legend

| Mark | Meaning |
|---|---|
| `[P]` | table / procedure in database `optionccom_parish` (`ConnectionStrings:ConnString`, `IDapperHandler`), scripts in `Source/Database/2.Script` |
| `[ED]` | object in database `optionccom_ed` (`ConnectionStrings:EdConnString`, `IEdDapperHandler`), scripts in `Source/Database/Optionccom_ed` (Event and Donor live there) |
| `route` | frontend route of `Source/Frontend/parish-acutis` (dev port 5181) |
| `Ctl/Action` | API route `api/v1/{Controller}/{Action}` of the ParishAcutis API (port 5081, gateway prefix `/parish-acutis`) |
| `SP#n` | stored procedure and its `@ActionId` (always a `DefaultNumber` member, 1, 2, 3 ... no gap) |
| `->` | "calls / writes", in order |
| **reflects** | a page, report, service or worker that READS the data written; no copy, no event, unless the chain says "copy" |
| **unverified** | not proven in a file during this pass |

Every write in this service is: page -> `services/*.ts` -> `hooks/use*.ts` (TanStack mutation) -> `httpClient` -> controller (one line) -> service (only try/catch, `ResultArgs`) -> repository (Dapper) -> stored procedure. A page shows the API's `statusMessage` unchanged in a toast (CLAUDE.md, F-11). After a mutation the hook invalidates ONLY its own module query keys (shared `queryClient`: `staleTime` 30 s, no refetch on window focus, `app/config/queryClient.ts`), so another page shows the change when it next mounts and its data is older than 30 s, or after a reload. Proof: `modules/administration/dioceses/hooks/useDioceses.ts`, `.../organizations/hooks/useOrganizations.ts`, `.../users/hooks/useUsers.ts`.

### 1.2 What this service is

The Acutis portal is the PLATFORM ADMIN of Catholic Connect (the Catholic Connect staff, `ParishAcutis.UserDetails`, token audience `CatholicConnect.Clients.ParishAcutis`, `appsettings.Development.json`). It is the ONLY place that creates dioceses, parishes, Event / Donor organisations, congregations, seminaries and the platform rights; the Diocese, Parish, Congregation, Seminary, Event, Donor and other portals then work inside what is created here. It owns almost no data of its own; most of its writes land in `dbo.*` (common tables) and in other services' schemas (`Diocese.*`, `Parish.*`, `Seminary.*`) and, for organisations, in the second database `optionccom_ed`.

### 1.3 The menu is data

The sidebar of an Acutis user comes from `ParishAcutis.ModuleFeature` filtered by `ParishAcutis.ModuleRight` of the role (`ParishAcutis.usp_Authentication_GetUser`, script 572), sent with the session at sign-in; every action is also checked on the server (`[FeatureAccess(ParishAcutisFeature.X)]`, `Security/FeatureAccessAttribute.cs`, ids in `Application/Constants/ParishAcutisFeature.cs`). A new page therefore needs a `ModuleFeature` row + `ModuleRight` rows (a script) AND the route, or it is not shown. Feature ids: 3 Diocese, 4 Parish, 5 User Details, 7 User Rights, 8 Data Acquisition, 9 Liturgy Calendar, 10 CFR Sync (11 and 16 inactive since script 603), 12 Congregations, 13 Congregation Requests, 14 Organizations, 15 Organization Rights, 17 Role Details, 18 Seminaries, 23 Institutions; AI pages 19 to 22 and 24 to 31 come from `Source/Database/AIAssistant` (own sequence). The dashboard `/` has no feature row.

## 2. Core entities, owners and who reflects them

One write page per entity. "Reflected by" lists READERS (no write there).

| Entity | Tables (DB) | The ONE write page (route) | Endpoint -> procedure (ActionIds) | Reflected by |
|---|---|---|---|---|
| Acutis user (platform staff) | `ParishAcutis.UserDetails`, `UserLoginHistory`, `PasswordReset` `[P]` | User Details (`/user-details`, `/add-user-details`, `/edit-user-details`) | `User/SaveUser|UpdateUser|UpdateUserStatus|ResetUserPassword|DeleteUser` -> `ParishAcutis.usp_User_Manage` (1 insert, 2 update, 3 soft delete, 4 get, 5 list, 6 roles, 7 photo, 8 status, 9 password; script 639) | the same list (Last Login column), the header account menu and `/profile` (`Authentication/GetProfile`, `usp_Authentication_GetProfile`); NOT the Diocese / Parish portals (they read `dbo.UserDetails`) |
| Acutis role | `ParishAcutis.Role`, `ParishAcutis.ModuleRight` `[P]` | Role Details (`/role-details`) | `Role/SaveRole|UpdateRole|DeleteRole` -> `ParishAcutis.usp_Role_Manage` (1 to 5, script 636) | role selects of User Details; User Rights (Acutis portal) |
| Acutis menu rights | `ParishAcutis.ModuleRight` `[P]` | User Rights (`/user-rights`, Portal = Acutis) | `UserRight/SaveRights` -> `ParishAcutis.usp_UserRight_Manage` (1 roles, 2 feature tree, 3 save, 4 dioceses, 5 parishes; v5 script 612) | the sidebar and every `[FeatureAccess]` check of the next sign-in / `GetSession` (the page also refreshes the own session: `useUserRights.ts` calls `refreshOwnSession`) |
| Diocese and Parish portal rights (system roles) | `Diocese.ModuleRight`, `ParishAcutis.DioceseDefaultRight`, `Parish.ModuleRight` (ParishId NULL = default of the role) `[P]` | User Rights (`/user-rights`, Portal = Diocese or Parish, "applies to all") | same endpoint, `usp_UserRight_Manage` 2 and 3 with `@ApplyToAll = 1` (script 612) | every Diocese and Parish portal menu and access check; new dioceses copy the default (chain PA-4) |
| Diocese | `dbo.Diocese`, admin in `dbo.UserDetails`, `Diocese.DioceseSetting`, `Diocese.ModuleRight`, logo file under `{Doc_BasePath}\DPCommon` `[P]` | Diocese Details (`/diocese-details`, `/add-diocese-details`, `/edit-diocese-details`) | `Diocese/SaveDiocese|UpdateDiocese|DeleteDiocese` (multipart) -> `ParishAcutis.usp_Diocese_Manage` (1 insert, 2 update, 3 soft delete, 4 get, 5 list, 6 options, 7 users, 8 logo; v9 script 643) | Diocese portal (whole portal), Parish list, Dashboard, CFR Sync, legacy sync, Institutions, Congregations presence |
| Parish / mission | `dbo.Parish`, `dbo.ParishClergy`, admin in `dbo.UserDetails`, logo under `DPCommon` `[P]` | Parish Details (`/parish-details`, `/add-parish-details`, `/edit-parish-details`) | `Parish/SaveParish|UpdateParish|DeleteParish` (multipart) -> `ParishAcutis.usp_Parish_Manage` (1 to 8; the latest text is script 808 = the text of 643 plus the institution guard on delete; whether 808 is applied to a given database is **unverified**) | Parish portal, Diocese portal parish lists, CFR queue, legacy sync queue, Dashboard |
| Diocese / parish users (view + sign-in as) | `dbo.UserDetails`, `dbo.LoginTransfer` `[P]` | Diocese Users (`/diocese-users`), Parish Users (`/parish-users`): read-only list + row action Sign In | `Diocese/GetDioceseUsers` (`usp_Diocese_Manage` 7), `Diocese|Parish/CreateLoginTransfer`, `CreateUserLoginTransfer` -> `dbo.usp_LoginTransfer_Manage` (1 diocese admin, 2 parish admin, 3 consume, 4 diocese user, 5 parish user; script 924) | Diocese / Parish portals `/auto-login` (consume = ActionId 3, single use) |
| Data Acquisition lists (Diocese Role, Parish Role, Country, State) | `dbo.Role` (type 1 / 2, no diocese, no parish), `dbo.Country`, `dbo.State` `[P]` | Data Acquisition (`/data-acquisition`) | `SupportData/SaveSupportData|UpdateSupportData|DeleteSupportData` -> `ParishAcutis.usp_SupportData_Manage` (1 insert, 2 update, 3 delete, 4 get, 5 list, 6 country options; node 1 to 4) | every form with a country / state select in Diocese, Parish, Congregation, Seminary portals; User Rights role selects |
| Liturgy readings | `ParishAcutis.LiturgyReading` `[P]` | Liturgy Calendar (`/liturgy-calendar`, `/add-liturgy-calendar`, `/edit-liturgy-calendar`, import dialog) | `LiturgyReading/SaveReading|UpdateReading|DeleteReading|ImportCommit` -> `usp_LiturgyReading_Manage` (1 to 6), `usp_LiturgyReading_Import` (1 existing dates, 2 insert) | Parish portal Liturgy Calendar / Daily Reading read it by date range (`090_Parish_LiturgyCalendar.sql`, `851_Parish_ParishCalendar.sql`); no copy |
| Organisation (Event / Donor customer) | `dbo.Organizations`, first admin in `dbo.UserDetails`, `Donor.Ref_DonorDetails`, `dbo.Ref_EventManagerDetails` `[ED]` | Organizations (`/organizations`, `/add-organization`, `/edit-organization`) | `Organization/SaveOrganization|UpdateOrganization` -> `ParishAcutis.usp_Organization_Manage` (1 create, 2 update, 4 get, 5 list, 6 access list, 7 save access, 8 options; `Optionccom_ed/064`) | Event and Donor sign-in, licence window, Donor Subscribe list, CFR sync |
| Organisation access and licence | `dbo.Organizations.IsDMSAccess / IsEMSAccess / DMSStartDate / DMSEndDate`, `dbo.UserDetails` (Admins), `dbo.Ref_EventManagerDetails` `[ED]` | Organization Rights (`/organization-access-rights`) | `OrganizationAccessRight/SaveOrganizationAccessRights` -> `usp_Organization_Manage` 7 | Event (`IsEMSAccess`) and Donor (`IsDMSAccess`) sign-in (chain PA-8) |
| Organisation payment settings (MattMoney) | `dbo.OrganizationPayment`, `dbo.MattMoneyDetails` `[ED]` | Organizations > Edit > Payment tab (`OrganizationPaymentTab.tsx`) | `OrganizationPayment/SaveOrganizationPayment` -> `dbo.usp_OrganizationPayment_Manage` (1 keys for a provider call, 2 read settings, 3 save; `Optionccom_ed/071`) | Donor (every payment) and Event (card payment of a booking) |
| Organisation logo | `dbo.Organizations.Logo` `[ED]` + file `Organizations/Logos` under this service's portal folder | Organizations > Edit | `Organization/SaveOrganizationLogo|DeleteOrganizationLogo` (no SP: `QueryText.OrganizationLogoSet|Clear`) | Donor Subscribe card via the anonymous `OrganizationLogo/GetOrganizationLogoImage` (Donor `AcutisLogo:BaseUrl`) |
| Organisation CFR switch | `dbo.OrganizationCfr`, `dbo.CfrSyncAudit` `[ED]` | Organizations > Edit > CFR Sync tab (`OrganizationCfrSyncTab.tsx`) | `OrganizationCfrSync/UpdateCfrEnabled|RunCfrSync` -> EDCommon `ICfrSyncService` -> `dbo.usp_CfrSync_Manage` | the CFR app hub (outside this repo), Event and Donor CFR launch |
| Diocese / parish CFR sync state | `ParishAcutis.CfrSyncAudit`, `CfrSyncQueue`, `CfrSyncUserState` `[P]` | CFR Sync (`/cfr-sync`) | `CfrSyncDiocese|CfrSyncParish/*` -> `ParishAcutis.usp_CfrSync_Manage` (1 status, 2 list, 3 source batch, 4 audit row, 5 audit history) | CFR (external), the page itself |
| Congregation master, provinces, portal accounts | `dbo.Congregation`, `dbo.CongregationProvince`, `dbo.UserDetails` + `dbo.CongregationUser` `[P]` | Congregations (`/congregations`, province and user sub-pages) | `Congregation/*`, `CongregationProvince/*`, `CongregationUser/*` -> `dbo.usp_Congregation_Manage` (1 to 8), `usp_CongregationProvince_Manage` (1 to 6), `usp_CongregationUser_Manage` (1 to 6) | Congregation portal sign-in and data, Diocese portal congregation presence and request dropdowns |
| Congregation requests (review only) | `dbo.CongregationRequest`, on approve `dbo.Congregation`, `CongregationProvince`, `CongregationPresence`, `CongregationMember` `[P]` | Congregation Requests (`/congregation-requests`, `/congregation-request`) | `CongregationRequest/ApproveRequest|RejectRequest` -> `dbo.usp_CongregationRequest_Manage` (3 approve, 4 reject; 1 insert and 2 withdraw are the Diocese portal's) | Diocese portal Requests tab, the new congregation everywhere |
| Seminary (oversight) | `Seminary.Seminary`, `SeminaryStage`, `OwnershipTransfer` `[P]` | Seminaries (`/seminaries`, `/add-seminary`, `/edit-seminary`) | `Seminary/*` -> `Seminary.usp_AcutisSeminary_Manage` (1 to 7, script 641) | Seminary portal (see `../Seminary/`) |
| Institutions (read only) | `dbo.Institution`, `InstitutionStaff`, `InstitutionDocument` ... `[P]` | none here: written by Diocese / Parish / Congregation portals | `Institution/Get*` -> `ParishAcutis.usp_Institution_Get` (1 to 4, script 835) | Institutions list `/institutions`, dashboard card |
| Dashboard counts | none (read) | none | `Dashboard/GetDashboardSummary` -> `ParishAcutis.usp_Dashboard_Manage` 1 over `dbo.Diocese`, `dbo.Parish` | `/` (counts by Customers Type) |
| AI admin (customers, keys, FAQ, knowledge, rules, settings ...) | `AIAssistant.*` `[P]` | seven `modules/ai-*` pages | calls the AIAssistant API, not this one | Diocese / Parish chat assistants; see `../AIAssistant/` (out of this note) |

## 3. Flow chains

### PA-1 Sign-in of an Acutis user
`/login` -> `Authentication/SignIn` (anonymous) -> `ParishAcutis.usp_Authentication_GetUser` (account + `PasswordMatches` + menu, two result sets, `ParishAcutis.UserDetails` x `Role` x `ModuleFeature` x `ModuleRight`) -> `JwtTokenGenerator` issues the token -> `usp_Authentication_RecordLogin` writes `ParishAcutis.UserLoginHistory` and `UserDetails.LastLoginOn` (`AuthenticationService.cs` line 265; a failure is logged and never stops the sign-in) -> the session carries the menu -> sidebar. Appears on User Details as "Last Login". `GetSession` re-reads the account and refuses a disabled or locked one. Forgot / reset password: `/forgot-password` -> `Authentication/ForgotPassword` -> `ParishAcutis.usp_PasswordReset_Manage` 1 (token hash only, `PasswordReset`) -> mail through `ISmtpMailService` (`PasswordReset:ResetUrl`; mail is off when `SMTPMailConfig:SendMailFlag` is 0) -> `/reset-password?token=` -> `ResetPassword` -> `usp_PasswordReset_Manage` consumes the token and sets the password.

### PA-2 Create an Acutis user, role or right
User Details `/add-user-details` Save -> `User/SaveUser` (multipart, photo to `{Doc_BasePath}\ParishAcutis\Users\Photos`, `UserFilePaths.cs`) -> `usp_User_Manage` 1 (password encrypted in SQL, `dbo.fn_PasswordEncrypt` rule) -> row in `ParishAcutis.UserDetails` -> appears on the list (hook invalidates `userKeys.all`). The role select reads `User/GetRoles` (`ParishAcutis.Role`). A NEW role: Role Details `/role-details` -> `Role/SaveRole` -> `usp_Role_Manage` 1 -> then User Rights (Portal Acutis, the role) -> `UserRight/SaveRights` -> `usp_UserRight_Manage` 3 writes `ParishAcutis.ModuleRight`; until a right is saved the role has no menu. Deleting a role also deletes its `ModuleRight` rows and is refused while users have it (`usp_Role_Manage` 3, script 636). Change a user's password or status: row actions -> `User/ResetUserPassword`, `User/UpdateUserStatus` -> `usp_User_Manage` 9 / 8.

### PA-3 Create a diocese (the platform's main provisioning step)
Diocese Details `/add-diocese-details` Save (diocese fields, Category = `customersType` 1 Active, 2 Non-Customers, 3 Former, 4 Temporarily Closed, logo, the first administrator: names, e-mail, password) -> `Diocese/SaveDiocese` -> `DioceseService.AddDioceseAsync` saves the logo to `{Doc_BasePath}\DPCommon\Dioceses\Logos` (`DioceseFilePaths.cs`, keyed `DPCommonFileHandlerKey`) -> `usp_Diocese_Manage` 1 (ONE transaction, script 643) which:
1. refuses a used code (-1), name (-2) or admin e-mail (-3);
2. inserts `dbo.Diocese` (`IsClosed` derived: category 4 = closed);
3. inserts the administrator into `dbo.UserDetails` (`HasDiocesePortalAccess = 1`, role = Diocese Admin) and sets `dbo.Diocese.AdminUserId`;
4. inserts `Diocese.DioceseSetting` (one row, defaults);
5. copies EVERY row of `ParishAcutis.DioceseDefaultRight` into `Diocese.ModuleRight` for the new diocese (THROW 50030 and rollback when the template is empty).
Then, outside the transaction, `LegacySyncService.SyncDioceseAsync` (best effort, never changes the answer): with a typed password and `LegacyDioceseApi` configured it creates the diocese in the legacy OptionC Diocese API inline, stores the link (`dbo.LegacyDioceseXref`, `LegacyUserXref`) and queues the diocese's unlinked parishes; otherwise it queues `dbo.LegacySyncQueue` for the Diocese API's worker (`Services/LegacySync/LegacySyncService.cs`). Appears: the grid `/diocese-details` (hook also invalidates the scope lists used by Parish / User Rights selects), the Dashboard counts, the Diocese Users page, and the new administrator can sign in to the Diocese portal (`dbo.UserDetails`) with the rights from step 5; the CFR Sync page lists it as "not synced". Edit (`UpdateDiocese`, usp 2) never touches the administrator (owner request 2026-11-26, script 490) and queues a legacy copy; Bishop Name is shown from the bishop's account when linked (script 643). Delete (`usp_Diocese_Manage` 3) is a soft delete, refused with -7 while the diocese has live parishes, vicariates, users other than its administrator, or congregation rows (`Congregation.HomeDioceseId`, `CongregationPresence`, `CongregationRequest`); it also soft-deletes the admin `dbo.UserDetails`, clears the logo and queues `LegacySyncKind.DioceseDelete` (`DioceseService.cs` line 458; script 643 lines 244 to 285).

### PA-4 Change what every diocese or parish portal can do
User Rights `/user-rights`: Portal = Diocese (or Parish), Role (a SYSTEM role: `dbo.Role` with no diocese and no parish, i.e. added in Data Acquisition) -> `UserRight/GetRights` (`usp_UserRight_Manage` 2) -> tick Read / Write / Deny -> `UserRight/SaveRights` (`usp_UserRight_Manage` 3, `@ApplyToAll = 1`, one transaction):
- Diocese: updates the template `ParishAcutis.DioceseDefaultRight` (so FUTURE dioceses start with it) AND `Diocese.ModuleRight` of EVERY live diocese for that role;
- Parish: writes the default rows `Parish.ModuleRight` with `ParishId IS NULL` (parishes with their own override rows keep them);
- Acutis: `ParishAcutis.ModuleRight`, guarded so role 1 and the signed-in user's role keep Read/Write on feature 7.
Appears: the menus of the Diocese / Parish portals on their next session, and the Diocese / Parish "User Rights" pages. The Acutis page has NO Diocese / Parish selects since 2026-12-01 (`pages.md`).

### PA-5 Create a parish or mission
Parish Details `/add-parish-details` Save (diocese, code, name, state / country, Category, Parish Priest and Pastors, administrator on add) -> `Parish/SaveParish` -> logo to `DPCommon` -> `usp_Parish_Manage` 1 (transaction): refuses unknown diocese, used code in the diocese (-1), e-mail (-2), admin e-mail (-3); inserts `dbo.Parish`, the admin `dbo.UserDetails` (`HasDiocesePortalAccess = 0`, `ParishId` set), sets `Parish.AdminUserId`, inserts `dbo.ParishClergy` rows (pastors), and sets `ParishId` on the chosen pastor's account. NO per-parish `Parish.ModuleRight` rows are created (the Parish portal reads the role defaults of PA-4). After the commit `ParishService` calls `legacySync.QueueAsync(Parish, id)` (`dbo.LegacySyncQueue`) and `cfrQueue.QueueParishAfterSaveAsync(id)` (`ParishAcutis.CfrSyncQueue`, one waiting row per main parish, a mission is queued as its main parish). Appears: `/parish-details`, Dashboard counts, the Diocese portal's parish list for that diocese, the Parish portal sign-in of the administrator, CFR Sync / Queue, and later the CFR app. Delete (`usp_Parish_Manage` 3): soft delete, refused while the parish has missions (-9), clergy / a pastor (-10), other users (-11) or families / members (-13) (script 643 lines 810 to 860); script 808 (the latest text, 643 + this guard) adds -14 while it owns or houses a live `dbo.Institution` (**unverified** whether applied); queues `ParishDelete`.

### PA-6 CFR sync (dioceses and parishes to the external CFR app)
Three entries share `ParishAcutis.CfrSyncAudit` (latest row per entity decides "enabled / synced"):
1. Manual: `/cfr-sync` (choose Diocese or Parish, task Enable CFR or Sync Users) -> `CfrSyncDiocese|CfrSyncParish/RunCfrSync` (repeated by the page with the cursor and run id) -> `CfrSyncService.RunCfrSyncAsync` reads batches through `usp_CfrSync_Manage` 3 (`vw_CfrSyncSource`; the only place a password is read) -> `CfrPushService.PushRowAsync` -> `CfrPayloadService` builds the payload -> `CfrDataSyncClient` POST `Dioceses/UpsertDiocese`, `Parishes/UpsertParish`, `Users/CreateUser` (identity per page: `CfrSync:Diocese` / `CfrSync:Parish` ClientId + secret) -> `usp_CfrSync_Manage` 4 writes the audit row. A parish whose diocese is not enabled is skipped; a user is pushed only when its organisation is enabled.
2. Automatic parish push: a parish save (PA-5) writes `CfrSyncQueue`; `Workers/CfrSyncQueueWorker` (every 30 s, 5 parishes per claim, retry 1 / 5 / 30 / 60 min, give up after 6, `CfrSyncQueueLimits`) calls `CfrSyncQueueProcessor` -> same push for the main parish, its missions and users; shown on `/cfr-sync-queue` (no menu entry and no route since 2026-11-30, the API and worker still run).
3. Automatic user push: `Workers/CfrSyncUserWorker` -> `CfrSyncUserProcessor` -> `usp_CfrSyncUser_Manage` 1 / 2 (`CfrSyncUserState`, e-mail hash) pushes users added in the Diocese / Parish portals when their organisation is already enabled (no trigger in those procedures).
Nothing runs while `CfrSync` ids are not configured (rows wait). The data does NOT come back from CFR.

### PA-7 Create an organisation (Event / Donor customer)
Organizations `/add-organization` Save (name, address, state / country from `Organization/GetOrganizationOptions`, e-mail, Donor access, Event access, licence start and end, first Admin password) -> `Organization/SaveOrganization` -> `ParishAcutis.usp_Organization_Manage` 1 in `optionccom_ed` (`Optionccom_ed/064`, one transaction):
1. state must be in `dbo.States_Full`, country in `dbo.Countries` (outcome 12); organisation e-mail unique among `dbo.Organizations.SchoolEMail` (outcome 3);
2. inserts `dbo.Organizations` (`IsDMSAccess` = Donor access, `IsEMSAccess` = Event access, `DMSStartDate`, `DMSEndDate`);
3. no account with that e-mail: inserts the first Admin "Admin Admin" in `dbo.UserDetails` (`DMSRoleId` 2 and `EMSRoleId` 2 when the access is on, `CreatedBy -1`, password via `dbo.usp_Password_Encrypt`); an account with that e-mail already exists: inserts `Donor.Ref_DonorDetails` (Donor Admin membership) and / or `dbo.Ref_EventManagerDetails` (Event Manager role 2) for it.
Appears on: Organizations list (also `ActiveDonorCount`), Organization Rights, and the Admin can sign in to Event (`Event.fn_UserMembership`) and / or Donor (`Donor.fn_UserMembership`) while the licence covers today. Update (`usp_Organization_Manage` 2): changes the same columns; turning Donor access on grants the matching account `DMSRoleId 2` (or a `Ref_DonorDetails` row), turning Event access ON makes the organisation's Admin accounts Event Managers; turning it OFF clears nothing. The CFR tab of the same page is PA-9, the Payment tab PA-10.

### PA-8 Switch Event / Donor access or licence for many organisations
Organization Rights `/organization-access-rights` (only organisations whose `DMSEndDate` has not passed) -> `OrganizationAccessRight/SaveOrganizationAccessRights` -> `usp_Organization_Manage` 7 (table type `ParishAcutis.OrganizationAccessRightList`): updates `IsDMSAccess` / `IsEMSAccess` of the listed organisations; for those whose Event access went 0 -> 1 the Admin accounts get `IsEMSAccess = 1, EMSRoleId = 2`. Event / Donor sign-in succeeds only when the organisation has the access flag AND `DMSStartDate <= today <= DMSEndDate` (`Event.fn_UserMembership`, `Donor.fn_UserMembership`); the effect is on the NEXT sign-in or `SwitchRole`; an already issued token is not revoked (**unverified** for Event, `Security/TokenRevocationEvents.cs` exists there).

### PA-9 Enable CFR for an organisation (Event and Donor products)
Organizations > Edit > CFR Sync tab: switch -> `OrganizationCfrSync/UpdateCfrEnabled` (feature 14) -> EDCommon `CfrSyncService.UpdateCfrEnabledAsync` -> `dbo.usp_CfrSync_Manage` (writes `dbo.OrganizationCfr` per product: `IsEventEnabled`, `IsDonorEnabled`) -> `SyncOrganizationAsync` pushes the organisation to each enabled product (CFR Event first, then Donor, each with its own client from `EventDonorCfrSync`), then its users (`RunCfrSync`, batch of 50) -> `dbo.CfrSyncAudit`. A failed push keeps the switch and answers 422 "Saved, but the CFR sync did not complete. Use retry." Later user saves in Event (`UserService`) and Donor (`DonorService.ChangeRoleAsync`) push single users through the same EDCommon service (`SyncSavedUserAsync`).

### PA-10 Organisation payment settings
Organizations > Edit > Payment tab -> `OrganizationPayment/SaveOrganizationPayment` -> `OrganizationPaymentService` checks `MattMoney:BaseUrl` and the 32 to 128 character `MattMoney:OrgKeyEncryptionKey` (the SAME value as the Donor API; secrets only from user secrets or environment), `MattMoneyKeyClient` validates a new Organization Key at MattMoney -> `dbo.usp_OrganizationPayment_Manage` 3 stores `OrgKeyEncrypted` / `AppKeyEncrypted` (ENCRYPTBYPASSPHRASE), card / ACH switches, and updates `dbo.MattMoneyDetails` ("can take payments", read by every Donor / Event form) -> Donor and Event read it with ActionId 1 for each charge. No key is ever returned (`HasOrgKey`, `HasAppKey`).

### PA-11 Master data and congregations
Data Acquisition: add a Country / State -> `SupportData/SaveSupportData` -> `usp_SupportData_Manage` 1 -> `dbo.Country` / `dbo.State` `[P]`; the hook invalidates the support lookups of this app. Added role (Diocese Role / Parish Role) = a system role -> usable in User Rights (PA-4). A country / state / role in use cannot be deleted (-4). Congregations: `/congregations` Save -> `usp_Congregation_Manage` 1 into `dbo.Congregation`; Provinces and Users tabs -> `dbo.CongregationProvince`, `dbo.UserDetails` + `dbo.CongregationUser` (a Provincial login for the Congregation portal). A Diocese-portal request: the Diocese API inserts `dbo.CongregationRequest` (`usp_CongregationRequest_Manage` 1); Congregation Requests `/congregation-request` Approve (as new, or linking an existing master) -> `usp_CongregationRequest_Manage` 3 creates / links `dbo.Congregation`, province, `CongregationPresence` for the requesting diocese and the member row; Reject -> 4. The hook also invalidates `['congregations']`.

### PA-12 Seminary, Institutions, Dashboard, Liturgy
Seminaries Save -> `Seminary/SaveSeminary` -> `Seminary.usp_AcutisSeminary_Manage` (owner diocese or congregation + first Administrator on add; Transfer Ownership writes `Seminary.OwnershipTransfer`) -> the Seminary portal shows it. Institutions list reads only (`usp_Institution_Get`); to change an institution use the Diocese / Parish / Congregation portal. Dashboard reads counts (PA-3 / PA-5 change them). Liturgy Calendar Add / Import -> `ParishAcutis.LiturgyReading` -> the Parish portal's calendar and daily reading (read by date).

### 3.1 Page index: route -> what it writes -> chain
Routes are those of `Source/Frontend/parish-acutis/src/modules/*` (route files `routes/index.tsx` per module); the endpoint and ActionId of each action are in `endpoints.md` (a table row per action, for example `Diocese/SaveDiocese` = `usp_Diocese_Manage` 1, `Parish/SaveParish` = `usp_Parish_Manage` 1, `User/SaveUser` = `usp_User_Manage` 1, `Role/SaveRole` = `usp_Role_Manage` 1, `SupportData/SaveSupportData` = `usp_SupportData_Manage` 1, each with update 2, delete 3, get 4, list 5).

| Route | Page | Writes | Chain |
|---|---|---|---|
| `/login`, `/forgot-password`, `/reset-password` | sign-in and password reset | token, the password reset request rows of `usp_PasswordReset_Manage` (table name unverified) | PA-1 |
| `/profile` | my profile and photo | none (read) | PA-1 |
| `/user-details`, `/add-user-details`, `/edit-user-details` | Acutis users | `ParishAcutis.UserDetails` | PA-2 |
| `/role-details` | roles | `ParishAcutis.Role`, `ModuleRight` | PA-2 |
| `/user-rights` | rights of a role, apply to all (612) | `ParishAcutis.ModuleRight`, `Diocese.ModuleRight` templates | PA-4 |
| `/diocese-details`, `/add-diocese-details`, `/edit-diocese-details`, `/diocese-users` | dioceses | `Diocese.Diocese`, admin `dbo.UserDetails`, `Diocese.DioceseSetting`, `Diocese.ModuleRight` | PA-3 |
| `/parish-details`, `/add-parish-details`, `/edit-parish-details`, `/parish-users` | parishes and missions | `Parish.Parish`, admin `dbo.UserDetails`, `Parish.ParishClergy` | PA-5 |
| `/cfr-sync`, `/cfr-sync-queue` | CFR sync of dioceses and parishes | `dbo.LegacySyncQueue`, CFR audit | PA-6 |
| `/organizations`, `/add-organization`, `/edit-organization` | organisations (Event / Donor customers) | `dbo.Organizations`, first Admin `dbo.UserDetails`, `dbo.OrganizationPayment` | PA-7, PA-10 |
| `/organization-access-rights` | Event / Donor access and licence in bulk | `dbo.Organizations`, `dbo.OrganizationCfr` | PA-8, PA-9 |
| `/data-acquisition` | master data (countries, states, support lists) | `ParishAcutis.SupportData` and look-ups | PA-11 |
| `/congregations`, `/add-congregation`, `/edit-congregation`, `/add-congregation-province`, `/edit-congregation-province`, `/add-congregation-user`, `/edit-congregation-user`, `/congregation-requests`, `/congregation-request` | congregations and their requests | `Congregation.*` | PA-11 |
| `/seminaries`, `/add-seminary`, `/edit-seminary` | seminaries | `Seminary.*` | PA-12 |
| `/institutions`, `/view-institution` | institutions (read) | none | PA-12 |
| `/liturgy-calendar`, `/add-liturgy-calendar`, `/edit-liturgy-calendar`, `/import-reading` | liturgy calendar and readings | `ParishAcutis.LiturgyReading`, read by the Parish portal | PA-12 |
| `/ai-*` pages (customers, keys, providers, rules, FAQ, knowledge, usage, questions, feedback, security, settings, customer report) | AI Integration administration in this app | `AIAssistant.*` (see `../AIAssistant/dataflow.md`) | not a Parish Acutis chain |

## 4. Dependencies, prerequisites and setup order

| Before you do this | You need |
|---|---|
| anything | database `optionccom_parish` with `2.Script` applied in number order (schemas 001; `ParishAcutis.*` 020 / 036 / 051), `AuditLogDB`, JWT key identical in every service host, `ConnectionStrings:EdConnString` for Organizations |
| sign in | at least one active `ParishAcutis.UserDetails` with role 1 Acutis Admin and `ModuleRight` rows (seeded by scripts 020 / 051; the first admin row itself: **unverified**, created per environment) |
| Create diocese | rows in `ParishAcutis.DioceseDefaultRight` (029; else the save is rolled back), `dbo.Role` Diocese Admin, `dbo.Country` / `dbo.State` (Data Acquisition) |
| Create parish | an existing diocese, parish role and (optional) free pastor accounts of that diocese |
| Sign In As | `LoginTransfer:DioceseUrl` / `ParishUrl` (the full `/auto-login` address of each portal; missing = InternalServerError) |
| Reset-password mail | `PasswordReset:ResetUrl`, SMTP (`SendMailFlag`) |
| Logos | `ApplicationFilePath:Doc_BasePath` (one common folder; `ParishAcutis` and `DPCommon` sub-folders) |
| CFR | `CfrSync:BaseUrl` + `Diocese` / `Parish` client id and secret (secrets from user secrets), `EventDonorCfrSync` for organisations |
| Create organisation | `optionccom_ed` reachable; scripts `Optionccom_ed/062` to `064`, `071`, `079` to `081` |
| Org payment | `MattMoney` section (BaseUrl, `OrgKeyEncryptionKey`) |
| New menu page | `ModuleFeature` + `ModuleRight` script, route in `app/routes/index.tsx`, `ParishAcutisFeature` id, `[FeatureAccess]`, nav icon in `navIcons.ts` |

Setup order to stand a platform up: (1) apply `2.Script` and `Optionccom_ed`; (2) sign in as Acutis Admin; (3) Role Details + User Rights (Acutis) for staff roles; (4) Data Acquisition (roles, countries, states; the Diocese and Parish role lists); (5) User Rights for the Diocese and Parish portals (system roles, apply to all) BEFORE creating dioceses, so the template `DioceseDefaultRight` carries them; (6) Congregations; (7) create dioceses, then parishes; (8) Seminaries; (9) Organizations + Organization Rights + Payment (+ CFR) for Event / Donor customers; (10) CFR Sync (Enable, then Sync Users); (11) Liturgy Calendar import.

## 5. Where do I add X

| I want to ... | Use | What happens / what else to touch |
|---|---|---|
| a new diocese | Diocese Details > Add | PA-3: also Diocese portal rights from the template, legacy queue, CFR later |
| a new parish or mission | Parish Details > Add | PA-5; rights come from role defaults, no per-parish row |
| a Diocese / Parish portal admin password | Diocese / Parish Users page is read-only; use Sign In row action, or reset in the portal | `dbo.UserDetails` is the Diocese / Parish sign-in |
| a platform staff member | User Details > Add | PA-2; role from Role Details |
| a new platform role | Role Details > Add, then User Rights | PA-2 |
| a role for all dioceses or all parishes | Data Acquisition (Diocese Role / Parish Role) then User Rights, apply to all | PA-4, PA-11 |
| a new country / state | Data Acquisition | only `optionccom_parish` `dbo.Country` / `State`; see gotcha G-3 |
| an Event / Donor customer | Organizations > Add | PA-7; then Organization Rights if the flags differ |
| extend a licence or turn Event / Donor on or off | Organization Rights (many) or Edit Organization (one) | PA-8 |
| organisation card payments | Organizations > Edit > Payment | PA-10 |
| organisation in CFR | Organizations > Edit > CFR Sync | PA-9 |
| diocese / parish in CFR | CFR Sync page | PA-6 |
| a congregation or province | Congregations | PA-11 |
| approve a diocese's congregation request | Congregation Requests > Review | PA-11 |
| a seminary | Seminaries | PA-12 |
| a daily reading | Liturgy Calendar (Add or Import) | PA-12 |
| a new page in this app | module under `src/modules`, route, `ModuleFeature` script | section 4 last row; and `.claude/architecture` in both places (CLAUDE.md) |
| a field on the Diocese or Parish form | `usp_Diocese_Manage` / `usp_Parish_Manage` (new numbered script), DTO + validator, form, and the AI knowledge catalog check (Diocese / Parish portals only) | the Diocese / Parish portals read the same columns |

## 6. Cross-service links

| With | Link | File |
|---|---|---|
| Diocese, Parish, Congregation, Seminary APIs | shared `dbo.*` tables and the portal schemas written by the procedures above; no HTTP call | `usp_Diocese_Manage`, `usp_Parish_Manage`, `usp_AcutisSeminary_Manage` |
| Diocese API (worker) | legacy OptionC copy queue `dbo.LegacySyncQueue`, links `dbo.Legacy*Xref`; this API calls the legacy Diocese API directly only to create a new diocese | `LegacySyncService.cs`, `ServiceExtension.cs` line 141 |
| Event, Donor | `optionccom_ed`: `dbo.Organizations`, `dbo.UserDetails`, `Donor.Ref_DonorDetails`, `dbo.Ref_EventManagerDetails`, `dbo.OrganizationPayment`, `dbo.OrganizationCfr`; EDCommon `ICfrSyncService` (`Shared/Common/EDCommon`) | `Optionccom_ed/064`, `071`, `079` to `081` |
| Donor (HTTP) | Donor reads organisation logos from the anonymous `OrganizationLogo/GetOrganizationLogoImage` (`AcutisLogo:BaseUrl`) | `Donor.API/ServiceExtension.cs` line 70 |
| Parish portal | reads `ParishAcutis.LiturgyReading` | `090_Parish_LiturgyCalendar.sql` |
| Report API | no longer calls this schema (owner request 2026-11-30); it still accepts the Acutis token audience | `Platform/backend.md` |
| AIAssistant | seven AI admin pages call the AIAssistant API with the Acutis token (audience `CatholicConnect.Clients.ParishAcutis`) | `modules/ai-*` |
| Tokens | the same `JWTSetting` key and issuer in every service; this API's audience is `CatholicConnect.Clients.ParishAcutis`, no diocese claim | `appsettings.Development.json`, `Security/JwtTokenGenerator.cs` |
| Files | `{Doc_BasePath}\ParishAcutis` (photos, organisation logos) and `{Doc_BasePath}\DPCommon` (diocese and parish logos, same folder the Diocese and Parish APIs use) | `ServiceExtension.cs` lines 131 to 134 |
| Mail | `ISmtpMailService`: password reset only | `PasswordResetService.cs` |
| External | CFR data sync (`CfrSync`), CFR Event / Donor products (`EventDonorCfrSync`), MattMoney (organisation key check) | `CfrDataSyncClient.cs`, `MattMoneyKeyClient.cs` |

## 7. Gotchas (with the proving file)

- **G-1 Two user tables.** Acutis staff are `ParishAcutis.UserDetails`; Diocese and Parish administrators are `dbo.UserDetails`. User Details never shows or changes a diocese / parish user, and audit columns written by Acutis hold Acutis ids (organisation `CreatedBy` is forced to -1). Proof: `objects.md` (decision D-A1), `Optionccom_ed/064`.
- **G-2 No cross-page refetch.** A save invalidates its own module only; the grid on another page may be up to 30 s stale. `app/config/queryClient.ts`.
- **G-3 Country / State are two copies.** Data Acquisition writes `optionccom_parish.dbo.Country` / `dbo.State`. Event reads a separate copy of those tables in `optionccom_ed` (`105_Event_SupportData_LegacyED.sql` line 2) and Donor / organisations read the legacy `dbo.Countries` / `dbo.States_Full` there. No sync code found, so a new country does not reach Event or Donor (unverified that a job copies it).
- **G-4 Diocese edit does not touch the admin; a record without an administrator stays without.** `usp_Diocese_Manage` 2 (scripts 490 / 491); use User Details of the Diocese portal to change the admin.
- **G-5 Rights come from a template at creation.** Changing `DioceseDefaultRight` (User Rights apply-to-all) updates all live dioceses in the same transaction, but a diocese that customised its own rights in the Diocese portal is overwritten for that role; for parishes only the default rows change. `612_ParishAcutis_UserRight_ApplyToAll.sql`.
- **G-6 Empty template rolls back a diocese.** THROW 50030 in `usp_Diocese_Manage` 1.
- **G-7 Legacy sync and CFR never block a save.** Both are best effort; a failure is only logged, so a diocese can exist but not be in the legacy system or CFR. See `/cfr-sync` for the state; `LegacySyncService.cs`, `CfrSyncQueueService.cs`.
- **G-8 Delete is soft and guarded.** Diocese / parish / role / country / state / province deletes answer a conflict when in use (lists in PA-3, PA-5); the admin account is soft-deleted with its diocese or parish; a parish with members or families cannot be deleted from the platform at all.
- **G-9 `CfrSyncQueue` page is gone but the worker runs.** `/cfr-sync-queue` has no route since 2026-11-30; failures are visible only in `ParishAcutis.CfrSyncQueue` / the audit.
- **G-10 Event and Donor access has two switches.** Organization Rights changes `IsDMSAccess` / `IsEMSAccess`, but sign-in also needs the licence window; an organisation whose `DMSEndDate` passed is not even listed on Organization Rights (`usp_Organization_Manage` 6). `Optionccom_ed/064`.
- **G-11 Organization create when the e-mail already has an account.** No new Admin row is made; the existing account is given a Donor and / or Event membership and keeps its own password. `Optionccom_ed/064` lines 71 to 89.
- **G-12 Duplicate script numbers.** Many numbers in `2.Script` are used twice by different features (for example 636 `ParishAcutis_Role_Manage` and `Seminary_AcutisSeminary_Manage`, 637 `ParishAcutis_ModuleFeature_Seminaries` and `dbo_Parish_Code_SingleHyphen`, 643 `ParishAcutis_DioceseParish_LinkedNames` and `Seminary_Dashboard_Manage`; `ls Source/Database/2.Script | cut -c1-3 | sort | uniq -d`). "Highest numbered script wins" is per object, not per number: for `usp_Diocese_Manage` it is 643, for `usp_Parish_Manage` 808. Check the live `OBJECT_DEFINITION` before relying on the newest text.
- **G-13 Logos live in two portal folders.** Diocese / parish logos in `DPCommon`, organisation logos in the ParishAcutis folder; a diocese logo uploaded here is the one the Diocese / Parish portals show (one logo per organisation, owner decision 2026-12-02).
