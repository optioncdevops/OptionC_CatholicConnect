# Diocese Service - Data flow

> **Scope:** the DATA FLOW of the Diocese portal (API port 5083, gateway `/diocese`, app `Source/Frontend/diocese`, dev port 5183): which page writes which entity, what the procedure does to which tables, and which other pages, reports, dashboards, the AI chat and other services show the result. Written 2026-12-17 from the code (frontend modules, `Source/Backend/src/Services/Diocese`, DPCommon, `Source/Database/2.Script`), not from the other notes. The structure, endpoints and tables as such are in `backend.md`, `endpoints.md`, `objects.md`, `pages.md` next to this file; the Institution side of the same data is `../Institution/dataflow.md`.

## 1. How to read this note

**Legend.** `Page` = menu title and route. `->` = one step of the data. `[W]` = the one write page of an entity. `[R]` = read-only reflection. `SNNN` = script `Source/Database/2.Script/NNN_*.sql` (the table in 1.2 names the LATEST definition of a procedure: always open that one). `ActionId n` = `@ActionId` of the procedure. `F{n}` = a flow chain of section 4. "unverified" = not proven in the code in this pass (usually: needs a database or a browser).

### 1.1 The path of every request (all pages)

| Step | What happens | Proof |
|---|---|---|
| 1 | Page (`src/modules/*/pages`) -> hook (`hooks/use*.ts`, TanStack Query, keys in one `xKeys` object) -> service (`services/*.ts`, `apiPath('diocese', '{Controller}', '{Action}')`) -> shared `httpClient` | `modules/diocese/parishes/hooks/useParishes.ts` |
| 2 | Gateway `https://localhost:5080/diocese/api/v1/{Controller}/{Action}` -> Diocese API `https://localhost:5083` | `Source/Backend/src/Gateway/CatholicConnect.Gateway/appsettings.Development.json` |
| 3 | `[Authorize]` (JWT, claims `UserId`, `RoleId`, `DioceseId`, `Portal`="diocese") -> `FeatureAccessFilter`: re-reads the right of the token's ROLE on the controller's `DioceseFeature` from `Diocese.ModuleRight` on EVERY call (GET = Read Only or Read/Write, other verbs = Read/Write) | `API/Security/JwtTokenGenerator.cs`, `FeatureAccessAttribute.cs`, `AuthenticationService.CheckFeatureAccessAsync` |
| 4 | FluentValidation (authoritative) -> Controller (one return line) -> Service (only try/catch, status + message from `DioceseMessageCatalog`) -> Repository (Dapper, `Params.cs` names) -> stored procedure | `Controllers/Parish/ParishController.cs` |
| 5 | The diocese is ALWAYS `UserContextData.DioceseId` (token); audit users are `UserContextData.UserId`; no action takes a diocese id from the client | `backend.md` section 3 "Scope and audit" |
| 6 | The answer (`statusCode`, `statusMessage`) is shown unchanged as a toast titled with the page title | `CLAUDE.md` F-11 |

**Freshness of the other pages.** The query client has `staleTime` 30 s and `refetchOnWindowFocus` false (`src/app/config/queryClient.ts`). A mutation invalidates ONLY the keys its hook names: so another page that was opened less than 30 s ago can show old data until it is reopened after 30 s or reloaded. The hooks that invalidate beyond their own module: Parish save -> `['clusters']` and `['vicariates','parishes']` (`useParishes.ts` `DEPENDENT_KEY_ROOTS`); Cluster save -> `['parishes']`, `['pastor-transfer']` (`useClusters.ts` `RELATED_KEYS`); Pastor transfer -> its own keys and `['clusters']` (`usePastorTransfer.ts`); General Settings time zone -> `['bishop-message']` (`useGeneralSettings.ts`). Every other hook (ministries, pastors, staff, announcements, news ...) invalidates its own module only.

**The menu is read once.** The sidebar menu (`Diocese.ModuleFeature` filtered by the role's rights) comes with the sign-in answer and is persisted in the browser (`app/stores/sessionStore.ts`); there is no refresh call in the diocese app. A right changed on User Rights is enforced by the server at the next request (step 3) but the sidebar of a user already signed in changes only after the user signs in again or switches role (`AppLayout.tsx` `switchRole` -> `authService.switchRole`).

### 1.2 Latest definition of each procedure (open this one, not the first script)

| Procedure | Latest script | Note |
|---|---|---|
| `Diocese.usp_Parish_Manage` | `852_Diocese_Parish_Manage_ClusterGuard.sql` (v9) | v10 `930_Diocese_Parish_Manage_RestorePastorIds.sql` (2026-12-17) = 852 + the `@PastorIds` of 614; before it, 807 and 852 lacked `@PastorIds` (gotcha G1) |
| `Diocese.usp_Person_Manage` (Pastors Details) | `853_Diocese_Person_Manage_ClusterPosting.sql` | has `IsParishPriest` |
| `Diocese.usp_PastorTransfer_Manage` | `857_Diocese_Cluster_Pastor.sql` (v5) | ActionIds 1 transfer, 2 list, 3 parish options, 4 cluster options |
| `Diocese.usp_Cluster_Manage` / `usp_Cluster_PostPastor` | `857` | `PostPastor` runs inside the Cluster transaction |
| `Diocese.usp_Vicariate_Manage` | `500_Diocese_Vicariate_SearchAllColumns.sql` (on 486) | ActionIds 1 to 8 |
| `Diocese.usp_Staff_Manage` | `505_Diocese_Staff_SearchAllColumns.sql` (on 493) | |
| `Diocese.usp_Ministry_Manage`, `usp_Ministry_ListAll` | `506_Diocese_Ministry_SearchAllColumns.sql` | |
| `Diocese.usp_MinistryGroup_Manage`, `usp_Activity_Manage`, `usp_Meeting_Manage`, `usp_Program_Manage` | `507_Diocese_MinistryActivity_SearchAllColumns.sql` | |
| `Diocese.usp_Dashboard_Get` | `854_Diocese_Dashboard_Clusters.sql` (v6) | |
| `Diocese.usp_Report_Manage` | `809_Diocese_Report_Manage_InstitutionRegister.sql` | v4 `932_Diocese_Report_Manage_RestoreParishPriest.sql` (2026-12-17) = 809 + the labels of 614 (G2); 809 alone lacked them |
| `Diocese.usp_Announcement_Manage` | `698_Diocese_Announcement_ContentMax.sql` | |
| `Diocese.usp_BishopMessage_Manage` | `159_Diocese_TimeZone_BishopMessage_V2.sql` | ActionIds 1 to 6 |
| `Diocese.usp_SupportData_Manage` | `702_Parish_NewsletterCategory.sql` | nodes 1 to 10; node 8 = the diocese's own rows only |
| `Diocese.usp_UserRight_Manage` | `640_Diocese_UserRight_SystemRoleReadOnly.sql` | a system role is read only (-7) |
| `Diocese.usp_ParishNotification_Manage` | `487_Diocese_Notification_Dates.sql` | |
| `Diocese.usp_DioceseSetting_Manage` | `693_Diocese_DioceseSetting_DioceseLogo.sql` | |
| `Diocese.usp_CustomReport_Manage` / `_Run` | `899_...ReligiousOrdersTypeNames.sql` / `103_Diocese_CustomReport.sql` | |
| `dbo.usp_News_Manage` / `usp_ChurchEvent_Manage` / `usp_Circular_Manage` / `usp_Newsletter_Manage` | `550` / `551` / `697` / `702` | DPCommon, shared with Parish |
| `dbo.usp_Institution_Manage` | `823_dbo_Institution_Manage_PortalLogins.sql` (v3) | `../Institution/dataflow.md` |
| `Diocese.usp_CertificateTemplate_Manage` | `925_Parish_CertificateTemplate_Diocese.sql` | |

## 2. Core entities and who owns them

Rule: one WRITE page per entity (the "owner page"); everything else reads. Feature ids are `DioceseFeature` (`Application/Constants/DioceseFeature.cs`). Menu titles are the live ones: seed `S142` + later renames (`S849` Deanery, `S898` Religious Orders, `S626` Institutions / Seminaries, `S832`, `S925`; `Doc/Frontend/MENUS.md` section 3 still shows older titles).

| Entity | Tables | The ONE write page (menu title, route, feature) | Procedure, ActionIds | Reflected on (read only) |
|---|---|---|---|---|
| Diocese (profile) | `dbo.Diocese` | Diocese Profile `/diocese` (8) | `Diocese.usp_Diocese_UpdateProfile` (S010, name check S035); read `_GetProfile`, `_GetOptions` | header name of every portal; Parish portal diocese name; legacy sync queue; AI `GetDioceseOverview` |
| Diocese settings | `Diocese.DioceseSetting`, `Diocese.BannerImage`, `Diocese.CodeCounter`, `dbo.Diocese.LogoFileName`, `dbo.Diocese.TimeZoneId` | General Settings `/settings` (35) | `usp_DioceseSetting_Manage` 1 get, 2 save, 3-4 banner, 5 banner file, 6 logo, 7 signature, 8 files; `usp_DioceseTimeZone_Manage` 1-2 | auto ids of Deanery, Parish, Staff, Cluster (F5); Bishop's Message dates; AI tool time zone |
| Vicariate = "Deanery" | `dbo.Vicariate`, `dbo.Parish.VicariateId` | Deanery `/vicariates` (9) | `usp_Vicariate_Manage` 1 ins, 2 upd, 3 del, 4 get, 5 list, 6 form lists, 7 parishes that can be added, 8 add parishes; `usp_VicariateImport_Manage` 1 check, 2 commit | Parish list column Vicariate Name; Parish Profile; Parish Details report; Parish Notification scope 2; Parish portal profile |
| Parish (main) | `dbo.Parish`, `dbo.ParishClergy`, `dbo.UserDetails` (admin), `Diocese.CodeCounter` | Parish `/parishes`, `/add-parish`, `/edit-parish`, `/parish-profile`, `/import-parish` (10) | `usp_Parish_Manage` 1 ins, 2 upd, 3 del, 4 get, 5 list, 6 form lists; `usp_ParishImport_Manage` 1-2; `usp_ParishLogo_Manage` 1-3 (S694) | Cluster form, Vicariate form, Pastor Transfer, Dashboard, Parish Details report, Institutions, every Parish portal page; the Parish portal ALSO writes the same row (F10) |
| Mission parish | `dbo.Parish` with `MainParishId` | none in Diocese since 2026-12-08 (Parish portal record) | `usp_MissionParish_Manage` has no caller | Parish delete is refused (-4) while a live mission parish exists |
| Cluster | `dbo.Cluster`, `dbo.ClusterParish`, `dbo.PriestHistory.ClusterId` | Cluster `/clusters` (11) | `usp_Cluster_Manage` 1-6 (+`usp_Cluster_PostPastor`) | Parish list (Parish delete -11), Pastor Transfer (Type = Cluster Parish), Dashboard `Clusters`, Parish portal Cluster card (`Parish.usp_ParishCluster_Get` S855) |
| Pastors / clergy | `dbo.UserDetails` (roles 4, 6, 11, 12), `Diocese.Person`, `Diocese.PersonSacrament/Education/Formation`, `dbo.PriestHistory`, `dbo.ParishClergy`, `dbo.Parish.PastorId` | Parish Clergy / Pastors Details `/priests` (14) | `usp_Person_Manage` 1 ins, 2 upd, 3 del, 4 get, 5 list, 6 form lists, 7 file names; `usp_PersonFile_Manage` 1-5 | Parish form (free pastors), Pastor Transfer, Cluster form, Vicariate form (vicar), Dashboard (birthdays, jubilees, count), Pastor Transfer Report, Custom Report type 4, AI `GetBirthdays` |
| Pastor posting history | `dbo.PriestHistory` | written by Pastors Details (add), Pastor Transfer, Cluster (parish priest), Parish portal | see F8, F12, F13 | Pastor Transfer Report `/reports/pastor-transfer` (44), Pastors Details History tab, Parish portal |
| Staff | `dbo.UserDetails` (`HasDiocesePortalAccess` 1), `Diocese.Staff`, `Diocese.Person`, `dbo.UserRole` | Staff Directory `/staff`, `/import-staff` (17) | `usp_Staff_Manage` 1-9 (+ person options), `usp_StaffImport_Manage` 1-2 | Ministry member picker (F16), Dashboard, Custom Report type 5, AI birthdays, signature on certificates |
| Religious people | `dbo.ReligiousPerson*` (DPCommon, shared with Parish) | Religious Orders Men `/religious-men` (15), Religious Orders Women `/religious-women` (16), Seminarians `/seminarians` (43) | `dbo.usp_ReligiousPerson_Manage` 1-9 | Dashboard counts, Custom Reports 6 / 7, Congregation Members tab, Parish portal religious views |
| Ministry bodies | `Diocese.Ministry` (Kind 1 Association, 2 Council, 3 Commission, 4 Community), `Diocese.MinistryMember`, `Diocese.AssociationProcess` | Council `/councils` (19), Commissions `/commissions` (20), Associations `/associations` (21), Communities `/communities` (22) | `usp_Ministry_Manage` 1-9 (7-9 not exposed), `usp_AssociationProcess_Manage` 1-6 | Ministries `/ministries` (50), Groups `/ministry-groups` (39), Dashboard, Parish Details report tabs, AI actions (F16) |
| Programs | `Diocese.Program` | Programs `/programs` (41) | `usp_Program_Manage` 1-5 | Dashboard `Programs`; Activity owner = Program |
| Activities, minutes of meeting | `Diocese.Activity`, `ActivityOrganizer`, `MinutesOfMeeting`, `MeetingActionItem`, `MeetingAttachment` | Activities / Minutes tabs of each body edit page and of Programs (`/add-activity`, `/add-meeting`) | `usp_Activity_Manage` 1-6, `usp_Meeting_Manage` 1-10 | Groups details tabs (read only); body delete guard -11 |
| Announcements | `dbo.Announcement` (`ParishId` NULL), `dbo.AnnouncementAudience` | Announcements `/announcements` (5) | `usp_Announcement_Manage` 1-6 | Dashboard card, Parish portal Announcements, AI `GetRecentAnnouncements` and action `CreateAnnouncement` |
| Bishop's message | `Diocese.BishopMessage`, `BishopMessageVersion` | Bishop's Message `/bishop-message` (6) | `usp_BishopMessage_Manage` 1-6 | Dashboard card, AI `GetBishopMessage` |
| News, Events, Newsletter, Circulars | `dbo.News*`, `dbo.ChurchEvent*`, `dbo.Newsletter*`, `dbo.Circular*` (`ParishId` NULL = diocese item) | News `/news` (59), Events `/events` (60), Newsletter `/newsletters` (61), Circulars `/circulars` (62) | DPCommon `usp_News_Manage` 1-10, `usp_NewsConversion_Manage` 1-2, `usp_ChurchEvent_Manage` 1-11, `usp_Newsletter_Manage` 1-11, `usp_Circular_Manage` 1-13 | Parish portal News / Events / Newsletters / Circulars, Diocese Calendar `/diocese-calendar` (40), AI `GetUpcomingEvents` |
| Parish notification | `Diocese.ParishNotification`, `ParishNotificationParish`, `Parish.Notification` | Notification `/notifications` Parishes tab (51) | `usp_ParishNotification_Manage` 1-5 | Parish portal header bell (F20) |
| Data Acquisition lists | `dbo.Role` (type 1), `dbo.NewsCategory`, `ChurchEventCategory`, `NewsletterPublication`, `CircularIssuer`, `CircularCategory`; global read-only: `Designation`, `EducationLevel`, `EducationProgram`, `ManagementRole` | Data Acquisition `/data-acquisition` (36) | `usp_SupportData_Manage` nodes 1-10 | the select of the forms that use them (F21) |
| Users, roles, rights | `Diocese.ModuleFeature`, `Diocese.ModuleRight`, `dbo.Role`, `dbo.UserDetails`, `dbo.UserRole` | User Rights `/user-rights` (3); Data Acquisition node 1 creates roles | `usp_UserRight_Manage` 1 roles, 2 rights, 3 save | every page (the right of the token's role, F3) |
| Report templates | `Parish.CertificateTemplate` (DioceseId), `Parish.DioceseCertificateTemplate` | Report Settings `/report-settings` (76) | `usp_CertificateTemplate_Manage` 1-11 | Parish Report Settings and certificates (F27) |
| Congregations in the diocese | `dbo.CongregationPresence`, `CongregationHouse`, `CongregationMember`, `CongregationAssignment`, `CongregationParish`, `CongregationDocument`, `CongregationRequest` | Religious Men Congregations `/religious-men-congregations` (71), Religious Women Congregations `/religious-women-congregations` (72) | `dbo.usp_Congregation*_Manage` (DPCommon) | Congregation portal, Congregation Report (37), Dashboard (F24) |
| Institutions | `dbo.Institution`, `InstitutionParish`, `InstitutionStaff` (Admin rows), `Institution.*` | Institutions `/institutions` (73) | `dbo.usp_Institution_Manage` 1-10, `usp_InstitutionParish_Manage` 1-4, `usp_InstitutionImport_Manage` 1-2 | Institution portal, Institution Report (75), Dashboard card (F25) |
| Seminaries | `Seminary.*` | Seminaries `/seminaries` (74) | `Seminary.usp_OwnerSeminary_Manage` (S625) | Seminary portal (F26) |
| Reports | none of its own | Parish Details `/reports/directory` (32), Custom Report `/reports/custom` (42), Congregation Report `/reports/congregations` (37), Pastor Transfer `/reports/pastor-transfer` (44), Institution Report `/reports/institutions` (75), Safe Environment Compliance `/reports/institution-compliance` (75) | `usp_Report_Manage` 1-9, `usp_CustomReport_Manage` + `_Run`, `dbo.usp_CongregationReport_Get`, `dbo.usp_InstitutionReport_Get`, `dbo.usp_InstitutionCompliance_Get` | section 5 |
| Schools (legacy system) | none here (legacy DB `optionccom`) | Catholic Schools `/catholic-schools` (47), Catholic School Directory (48), Student Search (49), Notification Schools tab (51), Data Request `/data-requests` (52), School Group List (53), File Library (54), Training (55), School Reports (58), Diocese Directory `/diocese-directory` (45) | forwarder `Legacy/{Controller}/{Action}` | F28 |

Not built (menu "Coming Soon", `modules/placeholder`): the six `/reports/{baptism,eucharist,confirmation,matrimony,anointing,funerals}` pages and `/scholarships` (feature 56 hidden by S144). The Institutes page (12) is hidden since S470 but its routes and API stay.

## 3. Roles that matter for the data

| Role id | Name | Why it matters (proof) |
|---|---|---|
| 1 | Admin | sees every announcement; `AdminUserId` of a parish; User Rights row 3 of it is locked (`usp_UserRight_Manage` -6 floor) |
| 4, 6, 11, 12 | Bishop, Pastor, Associate Pastor, Assistant Pastor | the "pastor" roles: `usp_Person_Manage`, Pastor Transfer, Ministry members, Dashboard `Pastors` count |
| 7 | Staff | role of staff accounts and of Institution portal accounts |
| 8, 9, 35 | Religious Men, Religious Women, Seminarian | `dbo.ReligiousPerson.RoleId` (not accounts unless Sign-In is ticked) |
| ManagementRole 1, 2, 3 | Director, President, Vice President | only these three (active) get `CanEdit` in Ministry Groups (S092 / S507) |

System roles are common to all dioceses: their rights are set on the Acutis User Rights page (`ParishAcutis.usp_UserRight_Manage`, `@ApplyToAll`, S612); the Diocese User Rights page answers -7 for them (S640) and can only give rights to the diocese's own roles (F3, F4).

## 4. Flow chains

### F1. A new diocese appears (outside this portal)
ParishAcutis "Diocese" page (Acutis admin) -> `ParishAcutis.usp_Diocese_Manage` -> `dbo.Diocese` (+ `AdminUserId`, S028) + `Diocese.DioceseSetting` + `Diocese.ModuleRight` copied from `ParishAcutis.DioceseDefaultRight` (S029) + the administrator `dbo.UserDetails` with `HasDiocesePortalAccess` = 1 + a legacy diocese created inline (`dbo.LegacyDioceseXref`). First time on a bare database: `Source/Database/1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql`. -> The administrator signs in on `/login` of the diocese app. Sources: `objects.md` rows S028/S029/GoLive; `../ParishAcutis/objects.md` (not re-read in this pass: unverified in detail).

### F2. Sign-in, token, menu, role switch
`/login` -> `Authentication/SignIn` -> `Diocese.usp_Authentication_GetUser` (S043: password checked in SQL by `dbo.fn_PasswordMatches`; only accounts with `HasDiocesePortalAccess` = 1, S014; held roles; menu of the role = `Diocese.ModuleFeature` joined to `Diocese.ModuleRight`) -> `JwtTokenGenerator` (claims in 1.1) -> the app stores token, user, roles, menu. A user with several roles gets "Switch Role" in the account menu (`SwitchRole`, `AuthenticationService.SwitchRoleAsync`). Other entries: `/auto-login?transferId` (Acutis "Sign In As": `Authentication/ConsumeLoginTransfer`, `dbo.usp_LoginTransfer_Manage` 3, S076 + S924 for any diocese user), `/sso/authorization?code` (CFR hub: `Authentication/AuthenticateLaunch`, the account is found by e-mail, exactly one diocese-portal account, no entity logic). Forgot / reset: `/forgot-password`, `/reset-password?token` -> `Diocese.usp_PasswordReset_Manage` 1-2 (S097; mail is off, the link is logged). The token is also what the AI chat reads to know the portal (claim `Portal`).

### F3. User Rights change
User Rights `/user-rights`: Role select (`UserRight/GetRightRoles`, `usp_UserRight_Manage` 1: global roles + the diocese's own) -> grid of the whole menu (`GetRights`, 2) -> Save (`UserRight/SaveRights` PUT, 3): updates existing `Diocese.ModuleRight` rows, inserts only non-zero grants; refusals -1 role, -3 feature, -4 access, -5 own User Rights row, -6 Admin floor, **-7 a system role (S640)**. -> Effect: server immediately (every request re-reads the right, step 3 of 1.1); the sidebar and the route guard of a signed-in user only after a new sign-in (menu persisted); Dashboard `CanSeePeople` reads `Diocese.ModuleRight` live (F22); AI tools return Outcome 2 "Denied" when the role has no right on the page that shows the data (`AIAssistant.fn_DataTool_Right`, S022 header).

### F4. A diocese role, then staff with that role
Data Acquisition `/data-acquisition` tab User Role (node 1): Add -> `usp_SupportData_Manage` node 1 -> `dbo.Role` (RoleType 1, `DioceseId`). -> the role appears in: Staff form roles multi-select, Announcements "Post To" (roles are audiences), News / Events / Newsletter / Circular "Roles" audience, User Rights Role select. -> Give it rights on User Rights (F3), otherwise a user with only this role sees an empty menu. Delete refused while a live account holds it (-4).

### F5. General Settings -> ids, logo, banners, time zone
General Settings `/settings`: Prefix Settings `IsAutoCode` + prefixes (`DioceseSetting/SaveSettings`, `usp_DioceseSetting_Manage` 2; prefixes kept only for automatic ids). -> Effect on the next add of: Deanery (CodeKind 1), Parish (2), Staff (4), Cluster (5, prefix = `MissionParishPrefix` shown as "Cluster Id Prefix"); the number comes from `Diocese.CodeCounter` under UPDLOCK in the same transaction (proof: `S852` insert, `S848`). When `IsAutoCode` = 0 the add pages require the Id (-3). Logo (`dbo.Diocese.LogoFileName`, S693) -> shown on General Settings and, since 2026-12-21, in the header organization chip, on the report prints and on the printed meeting minutes (`DioceseBranding/GetBranding`, every signed-in user); also read by Parish Acutis and Report (file `Dioceses/Logos` in the DPCommon portal folder, `backend.md` section 1). Banner Images (at most 10, `Diocese.BannerImage`) -> the Dashboard carousel since 2026-12-21 (`DioceseBranding/GetBranding`, `GetBanner`). Digital Signature: its card is hidden since 2026-12-22 and nothing reads it (the API actions stay). Time Zone (`DioceseSetting/SaveTimeZone`, `usp_DioceseTimeZone_Manage` 2) -> Bishop's Message history dates and the AI data tools (header `TimeZoneId`); the hook also invalidates `['bishop-message']`.

### F6. Diocese Profile edit
Diocese Profile `/diocese` (Save needs Read/Write) -> `Diocese/UpdateDiocese` -> `usp_Diocese_UpdateProfile` (-4 another diocese has this name, `UX_Diocese_Name`; -3 state not of country; -2 invalid person) -> `dbo.Diocese` -> `DioceseService.UpdateDioceseAsync` also queues `dbo.LegacySyncQueue` kind 1 (`ILegacySyncQueueService`); the Diocese API's `LegacySyncWorker` pushes name, address and closed state to the legacy school system (needs `LegacyDioceseApi:SyncSigningKey`, else rows wait). History text is rich text cleaned by `ConversionHelper.ToSafeRichText` before the call.

### F7. Deanery (vicariate)
Deanery `/vicariates` `/add-vicariate` `/edit-vicariate` -> `Vicariate/SaveVicariate|UpdateVicariate` -> `usp_Vicariate_Manage` 1|2 -> `dbo.Vicariate` (code from `CodeCounter` kind 1). Vicar General is optional and must be an active pastor of the diocese (-2). **Add Parish To The Vicariate** (edit page): `GetVicariateParishOptions` (7: live main parishes with NO vicariate) -> `AddParishesToVicariate` (8: `dbo.Parish.VicariateId`, all or nothing, -5 / -6) -> the vicariate's parish grid and (via the Parish keys) the Parish list. Delete (3) refused (-4) while any parish uses it. Import: `/import-vicariate` (Download Template, Upload, Validate, Save: `VicariateImport/*` -> `usp_VicariateImport_Manage` 1 check, 2 commit all-or-none, ids from one counter block, a vicar per row required). -> Reflected on: Parish list "Vicariate Name", `/parish-profile`, Parish Details report, Parish Notification scope "a vicariate" (F20), Parish portal profile, AI `FindParish` (state/city only).

### F8. Add a pastor (Pastors Details)
`/priests` -> `/add-priest`: Basic Information (role Pastor / Associate / Assistant / Bishop, parish, "Parish Priest" checkbox, signature, photo), Contact, Access And Security, Sacraments / Education / Formation grids -> `Priest/SavePriest` -> `usp_Person_Manage` 1 (S853), one transaction: `dbo.UserDetails` (account, `HasDiocesePortalAccess` = the Sign-In Access box) + `dbo.UserRole` + `Diocese.Person` (+ sacrament, education, formation rows) and, when a parish is chosen: parish priest -> the previous parish priest's open `PriestHistory` row is closed, his `UserDetails.ParishId` set NULL, `dbo.Parish.PastorId` = the new person; otherwise a `dbo.ParishClergy` row; then a new open `dbo.PriestHistory` row (`IsParishPriest`). Update (2) never changes role, parish or posting (that is Transfer). Delete (3) refused -4 while he is `PastorId`, a clergy row or a vicar. Photo / signature: uploaded at once (`PriestPhoto`, `PriestSignature`: `usp_PersonFile_Manage`; the signature is the account's `dbo.UserDetails.SignatureFileName`, S692 / S691). -> Reflected on: Parish list "Parish Priest" column and Parish Profile (from `dbo.Parish.PastorId`), Pastor Transfer list, Pastor Transfer Report (`PriestHistory`), Cluster and Parish forms ("free pastors"), Vicariate Vicar select, Dashboard `Pastors` (roles 4/6/11/12), Birthdays and Jubilees (`Diocese.Person.BirthMonthDay`, ordination year from `PersonSacrament`), Ministry member picker (clergy group), Custom Report type 4.

### F9. Add a parish (what it creates)
Parish `/parishes` -> `/add-parish` (Basic Information with Parish Priest and associate / assistant pastors, Contact Details, **User Account of the parish administrator (add only)**, History / Landmark / Notes, Logo) -> `Parish/SaveParish` -> `usp_Parish_Manage` 1 (S852), ONE transaction:
1. id: `Diocese.CodeCounter` kind 2 + `ParishPrefix` when `IsAutoCode`; duplicate code -99.
2. `dbo.Parish` row (vicariate optional, `PastorId` = Parish Priest).
3. `dbo.UserDetails` = the administrator (role 1 Admin, `ParishId` = new parish, `HasDiocesePortalAccess` 0, password encrypted in SQL) and `dbo.Parish.AdminUserId` = that id.
4. `dbo.ParishClergy` rows for the associate (11) and assistant (12) pastors.
5. the chosen pastor's `UserDetails.ParishId` = the new parish.
Then the service enqueues `dbo.LegacySyncQueue` (kind 2 Parish) and the logo is uploaded after the save (`SaveParishLogo`, `usp_ParishLogo_Manage` 2 writes `dbo.Parish.LogoFileName`).
**Not created:** no `PriestHistory` posting (the add never wrote one, `objects.md` S614 note), no `Parish.ModuleRight` rows (the Parish portal falls back to the default rows `ParishId` NULL: `Parish.usp_Authentication_GetUser`, `../Parish/objects.md`), no Parish settings or ministries. -> The administrator can sign in to the Parish portal because the Parish sign-in accepts `HasParishPortalAccess` = 1 OR `dbo.Parish.AdminUserId` (`Source/Database/2.Script/055_Parish_Authentication.sql`). The parish then shows in: Parish list, Dashboard `Parishes`, Cluster form (main parishes), Vicariate "Add Parish" list (if no vicariate), Parish Details report, Pastor Transfer targets, Parish Notification targets, Institutions "Located In Parish", AI `FindParish`.
**"Filled From The Chat":** the AI navigation card opens `/add-parish` with `location.state.aiPrefill` (`parishPrefillFromState`); nothing is saved until the user types the password and saves.

### F10. Edit / delete a parish; the Parish portal writes the same row
Edit `/edit-parish` -> `Parish/UpdateParish` -> `usp_Parish_Manage` 2: updates `dbo.Parish`; NEVER the administrator (S492). `DeleteParish` -> 3: refused -4 mission parishes, -9 families (`Parish.Family`), -10 owns or houses a register institution (S807), -11 in a cluster (S852); otherwise soft delete of the parish and its administrator account, `UserDetails.ParishId` NULL for the rest, `ParishClergy` rows deleted; queue kind 4 (legacy soft delete). The Parish portal's own "Parish Profile" (`Parish.usp_ParishProfile_Manage` ActionId 2, S893) updates the SAME `dbo.Parish` columns (name, patron, `VicariateId`, `PastorId`, address, history, logo) and replaces its `ParishClergy` rows: so an edit by the parish shows on the Diocese Parish list after the 30 s stale time, and the reverse. The Parish list search is over every shown column (S168/S485).

### F11. Parish import
`/import-parish` -> `ParishImport/ValidateParishImport` -> `usp_ParishImport_Manage` 1 (S119) check (-2 pastor not a free active pastor, -5 vicariate, -6 state, -96 admin e-mail used, -97 e-mail, -99 id) -> `CommitParishImport` 2: all rows or none, creates parishes + administrator accounts (role 1, passwords from the file encrypted by `dbo.fn_PasswordEncrypt`, never returned or logged) + pastor links; automatic ids as one block (kind 2). After a commit `ParishImportService` calls `EnqueuePendingParishesAsync` (all unlinked parishes of the diocese go to the legacy queue). Same refusal list as F9; the file has no mission parishes.

### F12. Cluster (replaces the mission parish page)
Cluster `/clusters` -> `/add-cluster|/edit-cluster` (name, 2 to 50 parishes, Main Parish, Parish Priest, Notes) -> `Cluster/SaveCluster|UpdateCluster` -> `usp_Cluster_Manage` 1|2 (S857) -> `dbo.Cluster`, `dbo.ClusterParish` (rows replaced; a parish in at most one cluster `UX_ClusterParish_ParishId`) and, when a Parish Priest is chosen, `usp_Cluster_PostPastor`: the leaving parish priest loses `dbo.Parish.PastorId`, his posting is closed, `UserDetails.ParishId` NULL; the new pastor becomes `PastorId` of the MAIN parish, `UserDetails.ParishId` = main parish, `PrimaryRoleId` 6 (+ `UserRole`), **`HasParishPortalAccess` = 1**, and gets a new open `PriestHistory` row with `ClusterId`. Guards: -10 a parish added already has a parish priest, -11 the pastor is not free, -8 main parish locked while other clergy serve, -9 delete with clergy, -7 fewer than two parishes, -4 parish in another cluster. -> Reflected on: Parish list (cannot delete a parish in a cluster), Pastor Transfer (Type = Cluster Parish, `GetTransferClusters`), Dashboard `Clusters`, Parish portal Cluster card and Cluster Dashboard (`Parish.usp_ParishCluster_Get` S855, feature 129 default right S856: not read in this pass), the Cluster Clergy table on the edit page. Hooks refresh `['parishes']` and `['pastor-transfer']`.

### F13. Pastor transfer
Transfer `/pastor-transfer` (33): Type filter `ddlFilterType` Parish / Cluster Parish -> `GetTransferPastors` (`usp_PastorTransfer_Manage` 2 with `@TransferType` 1|2) and options (3 parishes / 4 clusters) -> row: Transfer To + Role -> `TransferPastors` (1, JSON moves, one transaction, S857): for every moved person (a) `dbo.Parish.PastorId` cleared where he was parish priest, `dbo.ParishClergy` rows deleted, (b) his open `PriestHistory` row closed (and the displaced parish priest's), (c) the displaced parish priest keeps role 6 but `ParishId` NULL, (d) moved `UserDetails.ParishId` + `PrimaryRoleId`, `dbo.UserRole` clergy row replaced, (e) target: `PastorId` of the parish (Parish Priest) or a new `ParishClergy` row, (f) new `PriestHistory` row (`IsParishPriest`, `ClusterId` for a cluster, which posts him to the cluster's MAIN parish). Refusals: -2 not a live active pastor of the diocese, -3 role, -4 same person twice, -5 target not a main parish, -6 two parish priests for one parish, -9 cluster not of the diocese, -7 no moves; a no-change move is skipped, 0 moved answers 0. -> Reflected on: Parish list and Parish Profile (Parish Priest), Cluster edit (clergy table), Pastors Details (History tab), Pastor Transfer Report, Dashboard, Parish portal staff / profile.

### F14. Staff
Staff Directory `/staff` -> `/add-staff` -> `Staff/SaveStaff` -> `usp_Staff_Manage` 1 (S505): `dbo.UserDetails` (roles chosen, primary role, `HasDiocesePortalAccess` = 1, `ParishId` NULL), `dbo.UserRole`, `Diocese.Staff` (code from `CodeCounter` kind 4), `Diocese.Person` (contact). Signature: `Staff/SaveStaffSignature` -> `dbo.usp_UserSignature_Manage` (S691, printed on certificates the user signs). Import `/import-staff` -> `usp_StaffImport_Manage` 2: one default password for all rows. The directory (action 5) lists every diocese-portal account (Administrator badge); only rows with a staff record are editable, own account cannot be deleted (-2). -> Reflected on: Ministry member picker (only if `Diocese.Staff` row exists or role 1 / clergy, `usp_Ministry_Manage` 6, S506), Dashboard `Staff` + birthdays, Custom Report type 5, Activity organizer picker, AI birthdays.

### F15. Religious people
Religious Orders Men / Women / Seminarians -> `ReligiousMen|ReligiousWomen|Seminarians/SavePerson` -> DPCommon `dbo.usp_ReligiousPerson_Manage` 1 (S554 latest search version) -> `dbo.ReligiousPerson*` (parish required for 8 / 9; account only with Sign-In). -> Dashboard counts, Custom Reports 6 / 7, Congregation Members tab "Add Member" picker (`GetPersonOptions`), Formation tab, Parish portal religious lists (the same module).

### F16. Ministries: enrolment -> Ministry Groups (and everything else a body feeds)
1. **Enrol.** Council `/councils` (also `/commissions`, `/associations`, `/communities`) -> `/add-council` -> tab Members -> "Add Member" dialog (`MinistryMemberDialog`): the person is searched on the server as the user types (`Council/GetCouncilOptions` -> `usp_Ministry_Manage` 6 = a TOP list of `dbo.UserDetails` of the diocese that are ACTIVE and (role Bishop / Pastor / Associate / Assistant / Admin OR have a `Diocese.Staff` row); religious people are NOT offered), role (`dbo.ManagementRole` 1 Director ... 8 Member), Date Of Joining, Status (1 Active, 2, 3 Exit with Date Of Exit). The rows travel in the body of the save -> `Council/SaveCouncil|UpdateCouncil` -> `usp_Ministry_Manage` 1|2 (S506) -> `Diocese.Ministry` + `Diocese.MinistryMember` in one transaction (rows with an `Id` kept, without one added, missing ones removed). Checks: name unique per diocese and kind, -2 person, -3 role, -4/-5/-6 dates and status (joining not before the establishment date), -8 repeated, -10 member of another body of the same kind scope, associations: Allow Priests And Nuns / Allow Staff switches (`AllowPriestNun`, `AllowStaff`) restrict who may join; an inactive body takes no new member.
2. **The member sees it.** Groups `/ministry-groups` (39) -> `MinistryGroup/GetMyGroups` -> `usp_MinistryGroup_Manage` 1 (S507): the ministries of the diocese where the CALLER (`UserContextData.UserId`) has a live `MinistryMember` row with **Status = 1 (Active)**; a member with Exit or another status sees nothing, a non-member gets "unknown body" on the details (`GetGroup`, `GetGroupMembers`, `GetGroupActivities`, `GetGroupMeetings`: read only). The account is the one that signs in: so a person enrolled here is a diocese-portal USER; to see the page the user's ROLE also needs a right on Groups (39).
3. **Who may edit.** `CanEdit` = body `IsActive` AND the caller holds an ACTIVE member row with ManagementRole 1 Director, 2 President or 3 Vice President. It only shows the Edit button / row action, which navigates to `/edit-{kind}` (`ministryGroupUtils.ts`); the SAVE is still `[FeatureAccess(DioceseFeature.Council|Commissions|Associations|Communities)]` = Read/Write on the controller class, so the role of that Director also needs Read/Write on that body's page (server proof: `CouncilController` attribute; the Groups page itself never writes).
4. **Activities and minutes.** The body's edit page tabs Activities / Minutes Of Meeting -> `{Kind}Activity|{Kind}Meeting` -> `usp_Activity_Manage` / `usp_Meeting_Manage` (S507): organizers and responsible persons must be ACTIVE members of that body (-2 / -10); a Program's activities (`ProgramActivity`) allow active clergy, staff and the Admin role; Add is disabled while the body is Inactive; body delete is refused (-11, S093) while live activities or minutes exist. Files (PDF, 3 MB, 5 per meeting) are stored under the DPCommon portal folder.
5. **Reflected on:** Ministries `/ministries` (50, `MinistryOverview/GetMinistryOverview`, `usp_Ministry_ListAll`: ALL bodies of all four kinds, read only, a row opens the body only when the role may change that kind), Groups counts (ActiveMemberCount, ActivityCount), Dashboard `Ministry Bodies` (active only) and `Programs`, Parish Details report tabs Associations / Communities (active bodies, office-bearers Director / President / Vice President / Secretary / Treasurer, active member count, `usp_Report_Manage` 3-4), Announcement audience "Diocese Ministries Head" (-5: active Director / President / Vice President of an active body sees it, S092 rule), AI actions `Create{Council,Commission,Association,Community}` and `Add...Member` (the AI card posts to the same `Save*` endpoint with the user's own right, `AIActionCatalog.cs`).
Not exposed by the API: single member add / update / remove (ActionIds 7-9).

### F17. Announcement
Announcements `/announcements` -> `/add-announcement` (title unique per diocese, Post To, Date From / To, rich text up to 20,000 characters cleaned by `ToSafeRichText`) -> `Announcement/SaveAnnouncement` -> `usp_Announcement_Manage` 1 (S698) -> `dbo.Announcement` (`ParishId` NULL) + `dbo.AnnouncementAudience` (-1 All, -3 Parish, -5 Diocese Ministries Head, -6 Parish Ministries Head, or a role id). Edit / delete only by the author (-3). Visibility in the diocese portal: Admin and Bishop see all; others see what they wrote, what is posted to All, to a role they hold, and (ministry heads) -5. -> Reflected on: Dashboard "Latest Announcements" (the ids come from `usp_Announcement_Manage` 5, text from `usp_Dashboard_Get` set 6), the Parish portal Announcements page (`Parish.usp_Announcement_Manage` reads `dbo.Announcement` where `ParishId` IS NULL and the same `DioceseId` with the date window and the audience test: `Source/Database/2.Script/092_Parish_PastorMessageAnnouncement.sql`, latest 514), AI `GetRecentAnnouncements` and the action `CreateAnnouncement` (its own limit 4,000 characters).

### F18. Bishop's message
Bishop's Message `/bishop-message` -> `PUT BishopMessage/SaveMessage` (sends `expectedVersionNo`; 409 opens the conflict dialog) -> `usp_BishopMessage_Manage` 2 (UPDLOCK / HOLDLOCK) -> `Diocese.BishopMessage` + immutable `Diocese.BishopMessageVersion`; history / compare / restore use ActionIds 3-5 -> Dashboard "Bishop's Message" card (`usp_Dashboard_Get` set 5), AI `GetBishopMessage` (Dashboard 1 or feature 6 right).

### F19. News, Events, Newsletter, Circulars (one data model, four pages)
Page (`/news`, `/events`, `/newsletters`, `/circulars`) -> save -> DPCommon service -> `dbo.usp_{News|ChurchEvent|Newsletter|Circular}_Manage` 1|2 with the scope `@DioceseId`, `@ParishId` NULL, `@CanManage` (from the menu right) taken from the service, never the request -> the diocese item: `ParishId` NULL; audience = `AllParishes` OR `dbo.{X}Parish` rows, and `dbo.{X}Role` rows (no role row = every user); files (banner, gallery, attachments, flyer, issue file, circular file) are queued in the dropzones and sent after the save, stored as server-named files under the DPCommon portal folder.
-> Parish portal shows the diocese item only when Published, inside `PublishAt`/`ExpiresAt`, `AllParishes` = 1 or a `{X}Parish` row for that parish, and the parish user holds one of the audience roles (`Source/Database/2.Script/158_dbo_News.sql` header; `550` latest). In the DIOCESE portal role targeting does NOT filter readers (they see every live item) - gotcha G6. Diocese Calendar `/diocese-calendar` (40) = the Events Month view, read only, `ChurchEvent/GetEventCalendar` (`usp_ChurchEvent_Manage` 11, range at most 62 days). AI `GetUpcomingEvents` reads the published events whose audience roles include a role the user holds.
Special chains: (a) **Convert To News**: Events list (When = Past) row action or View page -> `News/ConvertEventToNews` -> `dbo.usp_NewsConversion_Manage` 1 (S489): a Published, finished event becomes a DRAFT news item (one live news per event, `UX_News_SourceEventId`), then 2 copies the banner / files; needs Read/Write on Events AND on News. (b) **Newsletter**: Published File newsletter needs its issue file (-9): the form saves a Draft, uploads, then publishes; at most one current issue per publication and owner (`UX_Newsletter_Current`). (c) **Circular**: number `{yyyy}/{NNN}` per owner; Published needs the circular file; supersede chain; the Parish portal acknowledges once per parish (`dbo.CircularAcknowledgment`, main parishes only); the Diocese `/circular-acknowledgments` report (`GetAcknowledgmentReport`, ActionId 12) counts Total = Acknowledged + Pending + Overdue per target parish. No notification is sent for circulars (owner decision).

### F20. Parish notification
Notification `/notifications` tab Parishes -> `/add-notification` (Recipient Type Parishes: title, plain text, Start / End Date, Administrators and / or Staff, Send To every parish / a vicariate / chosen parishes) -> `ParishNotification/SaveParishNotification` -> `usp_ParishNotification_Manage` 1 (S487): header `Diocese.ParishNotification` + targets `ParishNotificationParish` + ONE `Parish.Notification` row per recipient (active accounts with Parish-portal access of a target parish holding role 1 or 6 and / or 7, each once; -4 no recipient writes nothing) in one transaction -> Parish portal header bell. Cancel (2) soft-deletes the live bell rows. **The dates are stored but the bell does not read them** (open item `backend.md` section 8). The Schools tab is the legacy system (F28).

### F21. Data Acquisition lists -> forms
User Role (node 1, F4), News Category (6), Event Category (7), Newsletter Publication (8), Circular Issuer (9), Circular Category (10): editable, system rows read only, delete refused while a live item uses it (-4); the same lists are added from the forms with the `+` QuickAdd button (calls `SupportData/SaveSupportData`; shown only with the right of the form AND of Data Acquisition). Designation, Education Level, Program, Ministries Role (nodes 2 to 5) are GLOBAL read-only lists (a write is 403/-6): they feed Pastors / Religious forms and the ministry role select. The Newsletter Publication list of the DIOCESE shows only its own rows (S702); parishes may add their own categories on the Parish side.

### F22. Dashboard figures (`/`, feature 1)
`Dashboard/GetDashboard` -> `usp_Dashboard_Get` (S854) six result sets, plus the service calling `usp_Announcement_Manage` 5 for the visible announcement ids:

| Figure | Source (live rows of the token's diocese) |
|---|---|
| Parishes | `dbo.Parish` main parishes (`MainParishId` NULL) |
| Clusters | `dbo.Cluster` |
| Vicariates | `dbo.Vicariate` |
| Pastors | `dbo.UserDetails` role 4 / 6 / 11 / 12 (deleted excluded, inactive INCLUDED) |
| Staff | `Diocese.Staff` |
| Religious Men / Women / Seminarians | `dbo.ReligiousPerson` by `RoleId` 8 / 9 / 35 |
| Institutes | `Diocese.Institute` (retired, normally 0) |
| Ministry Bodies / Programs | `Diocese.Ministry` (active only) / `Diocese.Program` |
| Families / Members | `Parish.Family` (active) / `Parish.Member` (active, not archived) of main parishes; NULL when those tables do not exist |
| Congregations / Away Now | `dbo.CongregationPresence` Status 1 / members with an open `CongregationAbsence` |
| Birthdays, Jubilees | `Diocese.Person`, staff, `ReligiousPerson` `BirthMonthDay` next 30 days; ordination 25 / 40 / 50 years; EMPTY unless the role has a right on pages 14, 15, 16, 17 or 43 (`CanSeePeople`) |
| Bishop's message / Announcements | F18 / F17 |
| Schools card | legacy `Legacy/Dashboard/GetDetails` (only with a right on 47; hidden if the diocese is not linked) |
| Institutions card | `InstitutionReport/GetInstitutionReportSummary` (only with a right on 75) |
| Saint Of The Day | outside widget, no Diocese data |
Hooks of other pages do not invalidate the dashboard key: it refreshes when reopened after 30 s.

### F23. Reports - which page feeds which figure
| Report page | Procedure | Reads | Changes when you ... |
|---|---|---|---|
| Parish Details `/reports/directory` tabs Parishes / Associations / Communities | `usp_Report_Manage` 1, 3, 4 (S809) | `dbo.Parish`, `Parish.PastorId` + `ParishClergy` text, `Diocese.Ministry` (active), members, office-bearers | add / edit parish, pastor posting, ministry enrolment |
| Pastor Transfer Report `/reports/pastor-transfer` | `usp_Report_Manage` 8 | `dbo.PriestHistory` overlapping the dates (default last 12 months; current posting "Present") | Pastors add, Transfer, Cluster parish priest |
| Custom Report `/reports/custom` | `usp_CustomReport_Manage` 1-6, `usp_CustomReport_Run` | server whitelist `Diocese.CustomReportColumnCatalog` per type (4 Pastor, 5 Staff, 6 Religious Orders Men, 7 Religious Orders Women) over the person tables | the person pages |
| Congregation Report `/reports/congregations` (37) | `dbo.usp_CongregationReport_Get` (token `@DioceseId`) | presences, members, absences, assignments, houses, institutions of kind 3 | Congregation pages (F24) |
| Institution Report `/reports/institutions` (75) | `dbo.usp_InstitutionReport_Get` ActionId 1-2 (S831) | `dbo.Institution`, head and counts from `dbo.InstitutionStaff` and `Institution.InstitutionUser` | Institutions page AND the Institution portal Staff pages (F25) |
| Safe Environment Compliance `/reports/institution-compliance` (75) | `dbo.usp_InstitutionCompliance_Get` (S847) | `dbo.fn_InstitutionSafeEnvironmentStatus`, counts only | the Institution portal Safe Environment tab |
Every report page is a server-bound `ReportTable` with Export CSV of the whole filtered list and Print; none writes a file.

### F24. Congregations in the diocese
Religious Men Congregations `/religious-men-congregations` (71) / Women (72): Add Congregation (`GetMasterOptions` search, then `SaveCongregation` -> `dbo.usp_CongregationPresence_Manage` -> `dbo.CongregationPresence`), Request New Congregation (`SaveRequest` -> `dbo.CongregationRequest`, status "My Requests"; Canonical Right Diocesan makes this diocese the Home Diocese), Congregation Details tabs Houses, Members (person picker from `ReligiousPerson`), Formation, Assignments, Away & Abroad, Parishes, Documents, Institutions (kind 3 institutions of the presence), Approvals. **Approval chain:** the Congregation portal proposes assignments (kinds 3 to 5 start Pending) and parish links -> they appear in the Approvals tab with a Pending Approvals column -> Approve / Decline (`...Approval/ApproveItem|DeclineItem` -> `dbo.usp_CongregationApproval_Manage` 3|4, S803 latest) -> approving a kind 2 (Institution) assignment adds the person to `dbo.InstitutionStaff` in the same transaction (the Institution portal shows it "Assigned By Congregation", read only there). RC20 switch: when a congregation manages its records in its portal (`GetPortalManaged`) the diocese cannot write houses, members, assignments, absences (409). Members of a presence feed the Dashboard `Congregations` / `Away Now` and the Congregation Report.

### F25. Institutions (diocese side) -> Institution portal
Institutions `/institutions` (73) lists EVERY live institution of the diocese whoever owns it (owner kind 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic; filters Owner, Type, Status). **Write only the diocese-owned (kinds 1 and 4)**; others are View (403 on a write, decision IN6, `usp_Institution_Manage` v3 S823). Add: `/add-institution` (`GetInstitutionOptions`, `GetSimilarInstitutions` debounced warning, first Admin e-mail and names) -> `Institution/SaveInstitution` -> `dbo.usp_Institution_Manage` 1: `dbo.Institution` + starter job roles copied from `Institution.JobRoleTemplate` into `Institution.JobRole` + the Admin's `dbo.InstitutionStaff` row (`IsPortalAdmin` 1), one transaction -> then `InstitutionService.AddAsync` calls `IInstitutionInvitationService.InviteAdminAsync`: `Institution.usp_Invitation_Manage` 1 creates or reuses the account (one e-mail = one account), `Institution.InstitutionUser` (PortalRole 1), `dbo.InstitutionStaff.AccountUserId`, `dbo.UserDetails.HasInstitutionPortalAccess`, a 7-day token, and a mail with the set-password link `InstitutionPortal:SetPasswordUrl` (`http://localhost:5191/set-password` in Development; mail is off: logged). A failed invitation is logged and leaves "Saved Successfully.". Detail page `/institution` tabs Profile, Supporting Parishes (`InstitutionParish/*`, `usp_InstitutionParish_Manage` 1-4), Administrators (`GetInstitutionAdministrators`); Close Institution / Reopen (`usp_Institution_Manage` 8 / 9) and Delete (3, -4 current staff other than the Admin) switch off every portal login of the institution in the same transaction (S823). Import `/import-institutions` (`usp_InstitutionImport_Manage` 1 check, 2 commit, warning -50 similar name). -> Reflected on: Institution portal (the profile owner fields are read only there), Institution Report (75), Dashboard Institutions card, Parish delete guard -10, Congregation Details Institutions tab, Parish portal Institutions page. **The diocese app has NO button for Revoke / Replace Administrator**: the API actions `RevokeInstitutionAdministrator`, `ReplaceInstitutionAdministrator` exist (grep of `src` finds no caller). Details of what the portal does with the data: `../Institution/dataflow.md`.

### F26. Seminaries
Seminaries `/seminaries` (74): Add Seminary (with the first Seminary Administrator) -> `Seminary/SaveSeminary` -> DPCommon `IOwnerSeminaryService` -> `Seminary.usp_OwnerSeminary_Manage` (S625) -> `Seminary.*` + the administrator account -> the Seminary portal (`../Seminary/`). A diocese owns Minor or Major only; a Religious Seminary (type 3) is owned by a Congregation (validator `OwnerSeminaryDTOValidator`). Activate / Deactivate is a `ConfirmDialog` call. Rows of seminaries merely located in the diocese are View only (`IsOwned` 0).

### F27. Report Settings -> Parish certificates
Report Settings `/report-settings` (76): New Template / Copy / Edit -> `CertificateTemplate/Create|UpdateCertificateTemplate` (multipart, banner PNG / JPEG at most 1 MB under `CertificateTemplates/Banners`) -> `usp_CertificateTemplate_Manage` 2|5|8|9 (S925) -> `Parish.CertificateTemplate` (`DioceseId`); Design opens the DevExpress designer of the Report API (`/report-settings-designer`; the Report API saves the layout with ActionId 4). **Set For All Parishes** (`SetCertificateTemplateForAllParishes`, 10): writes `Parish.DioceseCertificateTemplate` (one per sacrament) AND deletes every parish's own choice of that sacrament in one transaction; Stop For All Parishes (11); Delete (6) also removes the set-for-all row and every parish's choice of it. -> The Parish portal Report Settings shows the diocese templates read only ("Set By Diocese", use or copy) and prints certificates with it until the parish picks another one (`../Parish/pages.md`). The Diocese account's signature (Profile / Staff Signature) is printed on the certificates it signs.

### F28. Schools (legacy system)
Catholic Schools (47), Catholic School Directory (48), Student Search (49), Notification Schools tab (51), Data Request (52), School Group List (53), File Library (54), Training (55), School Reports (58), Diocese Directory (45), the Schools card of the Dashboard -> `apiPath('diocese','Legacy/{Controller}','{Action}')` -> Diocese API `LegacyDioceseController` -> `LegacyDioceseForwarder` (YARP, allow-list `LegacyDioceseEndpoints.cs`) -> legacy OptionC Diocese API. The forwarder reads `Diocese.usp_LegacyLink_Get` (the diocese must be linked in `dbo.LegacyDioceseXref`, not closed; the account has its own login in `dbo.LegacyUserXref`, synced on first use) and FORCES `dioceseId` and `siteLoginId`; the legacy lists cannot page so these tables page in the browser. Background: `LegacySyncWorker` drains `dbo.LegacySyncQueue` (queued by the Parish save / delete / import and the Diocese Profile save) and sweeps removed users. Everything needs `LegacyDioceseApi:SigningKey` / `SyncSigningKey` in secrets: without them school pages answer 500 / 409 and the queue waits (`backend.md` section 5).

### F29. The AI chat reads and writes the same data
Chat panel (top-bar icon, `modules/ai-assistant`) -> `AIChat/SendAIChatMessage` (AI Assistant API, `routePath` of the open page) -> FAQ / knowledge catalog (`scripts/ai-knowledge/snapshots/diocese.json`, built from the menu and pages: **a new or renamed Diocese page needs the catalog drift run** (CLAUDE.md)) or a data tool: `AIAssistant.usp_DataTool_Diocese*` (S022 of `Source/Database/AIAssistant`): `GetBishopMessage` (F18), `GetDioceseOverview` (the Dashboard counts, F22), `GetRecentAnnouncements` (F17), `GetBirthdays` (adults only), `FindParish` (F9, prefix search of name or a word), `GetUpcomingEvents` (F19); each checks the role's right on the same page (`fn_DataTool_Right`, fail closed) and is always scoped by the token's diocese. Actions the chat may PREPARE (the user approves on the card; the call goes to the real Diocese endpoint with the user's own token and right): `AddVicariate`, `UpdateVicariate`, `Create{Council,Commission,Association,Community}` and `Add...Member`, `CreateAnnouncement`, `CreateInstitute` / `UpdateInstitute`, `CreateProgram` / `UpdateProgram`, `UpdateInstitution`, `Create{Men,Women}CongregationRequest`, `CreateParishNotification`, `CreateNews`, `CreateEvent`, `CreateCircular`, `CreateNewsletter` (`Services/AIAction/AIActionCatalog*.cs`). So a record created by the chat follows F7, F16, F17, F19, F20 exactly. The static prompt catalog of the portal (`modules/ai-assistant/utils/aiAssistantPrompts.ts`) must be updated when a page is renamed.

## 5. Where a change is shown (quick reverse index)

| If you change ... | It appears on ... (after the 30 s stale time unless the hook invalidates it) |
|---|---|
| Parish name / patron / vicariate | Parish list, `/parish-profile`, Cluster form, Vicariate parish grid, Pastor Transfer target, Parish Details report, Parish portal profile |
| Parish priest | Parish list column, Parish Profile, Pastor Transfer (Current Parish), Pastor Transfer Report, Pastors Details History |
| A pastor's e-mail / names | Pastors list, ministry member name, Birthdays, Custom Report 4 |
| A staff account's roles | the role's menu (next sign-in), Staff list Role column |
| A ministry member's status | Groups visibility (Active only), `CanEdit`, activity organizer eligibility |
| A cluster | Parish delete refusal, Pastor Transfer Type, Dashboard Clusters, Parish portal Cluster card |
| An announcement | Dashboard, Parish portal Announcements (date window + audience) |
| A news / event / newsletter / circular | Parish portal (audience rules), Diocese Calendar (events), AI events tool |
| An institution (diocese-owned) | Institutions list, Institution Report, Institution portal read-only fields, Parish delete guard |
| Institution staff / safe-environment data (made in the Institution portal) | Institution Report columns Current Staff and Staff Who Can Sign In, Compliance report counts |
| A diocese role's rights | server at once, sidebar at next sign-in |

## 6. Dependencies, prerequisites and the setup order of a new diocese

| Order | Do this (page) | Why first (proof) |
|---|---|---|
| 0 | Acutis creates the diocese + administrator + default rights (F1) | nothing exists without `dbo.Diocese` |
| 1 | General Settings: Automated Format or Enter Manually, prefixes, Time Zone, logo, banners | ids of everything below (`CodeCounter`); time zone for messages |
| 2 | Diocese Profile (address, bishop / administrator persons) | `usp_Diocese_UpdateProfile` validates state / person |
| 3 | Data Acquisition: own User Roles; News / Event / Newsletter / Circular lists as needed | roles are audiences and staff roles (F4, F21) |
| 4 | User Rights for the own roles (system roles: Acutis page) | an empty menu otherwise (F3) |
| 5 | Staff Directory (accounts for the people who will work in the portal) | ministry members, organizers |
| 6 | Pastors Details (pastors, associates, assistants; free = no parish) | a Parish Priest must exist before a Parish or Cluster can name one (`-2`, `-11`) |
| 7 | Deanery (vicar optional, must be an active pastor) | Parish form vicariate select |
| 8 | Parish (or Import Parish): needs admin e-mail + password + name, patron, dates, address, state, zip, mobile, e-mail | parish row, administrator login (F9) |
| 9 | Cluster (two or more parishes), then Pastor Transfer for the rest of the clergy | F12, F13 |
| 10 | Ministries: Council / Commissions / Associations / Communities (members from Staff + clergy + Admin), Programs, Groups work automatically | F16 |
| 11 | Communication: Announcements, Bishop's Message, News, Events, Newsletter, Circulars, Notification | F17-F20 |
| 12 | Congregations (Add / Request), Institutions, Seminaries, Report Settings | F24-F27 |
| 13 | Legacy link and signing keys for the school pages | F28 |
Per page: deleting is refused while anything uses the row (Deanery -4, Parish -4 / -9 / -10 / -11, Pastor -4, Role -4, Ministry -11, Program -4, categories -4).

## 7. "Where do I add X" (task -> page)

| I want to ... | Use (menu, route) | Prerequisite |
|---|---|---|
| add a parish with its admin login | Parish `/add-parish` | free pastors if a priest is named; auto ids or an Id |
| add many parishes | Parish `/import-parish` | template; unique admin e-mails |
| group parishes | Cluster `/add-cluster` | two or more parishes not in another cluster; free pastor for the priest |
| move a priest | Transfer `/pastor-transfer` | Read/Write on 33 |
| add a priest / bishop | Pastors Details `/add-priest` | parish only for pastor roles |
| give someone a portal login | Staff Directory `/add-staff` | role with rights |
| make someone a ministry member | the body page tab Members (`/edit-council` ...) | the person has a Staff record, or is clergy / Admin |
| let a member see "their" body | nothing else: Groups shows Active memberships; role needs right 39 | member Status Active |
| tell all parishes | Notification Parishes tab (bell) or Announcements / News | Parish portal accounts with role 1 / 6 / 7 |
| post a diocese event / circular | Events `/add-event`, Circulars `/add-circular` | categories; circular file to publish |
| set rights for a custom role | User Rights `/user-rights` | the role from Data Acquisition |
| add an institution | Institutions `/add-institution` | first Admin e-mail; type |
| register a congregation | Religious Men / Women Congregations Add or Request | master list entry |
| make parishes print a common certificate | Report Settings `/report-settings` -> Set For All Parishes | a template per sacrament |
| change the ids format | General Settings | only affects new rows |

## 8. Cross-service links

| Shared object | Written by | Read by | Note |
|---|---|---|---|
| `dbo.Diocese`, `dbo.Parish`, `dbo.Vicariate`, `dbo.UserDetails`, `dbo.UserRole`, `dbo.Role` | Diocese, ParishAcutis, Parish | all portals | `HasDiocesePortalAccess`, `HasParishPortalAccess`, `HasCongregationPortalAccess`, `HasInstitutionPortalAccess` pick the portal; one e-mail is one account |
| `Diocese.ModuleFeature` / `ModuleRight` | ParishAcutis (defaults, Acutis User Rights), Diocese User Rights | Diocese filter, AI data tools | `Parish.ModuleRight` / `Congregation.*` / `Institution.*` are separate |
| `dbo.Announcement*`, `dbo.News*`, `dbo.ChurchEvent*`, `dbo.Newsletter*`, `dbo.Circular*` | Diocese and Parish (DPCommon) | both | scope by `ParishId` NULL |
| `Diocese.ParishNotification` -> `Parish.Notification` | Diocese | Parish bell | cross-schema write |
| `dbo.Cluster*`, `dbo.PriestHistory`, `dbo.ParishClergy` | Diocese, Parish | Parish Cluster card, Parish pages | |
| `dbo.ReligiousPerson*` | Diocese, Parish | Congregation, reports | |
| `dbo.Congregation*` | Diocese, Congregation, Acutis | Parish read view | approvals F24 |
| `dbo.Institution*`, `Institution.*` | Diocese / Parish / Congregation (owner), Institution portal | Institution Report, ParishAcutis list | F25 |
| `Seminary.*` | Diocese (owner side) | Seminary portal | F26 |
| `Parish.CertificateTemplate`, `Parish.DioceseCertificateTemplate` | Diocese, Parish | Report API | F27 |
| `dbo.Legacy*Xref`, `dbo.LegacySyncQueue` | Diocese API worker, ParishAcutis | legacy forwarder | F28 |
| `dbo.LoginTransfer` | ParishAcutis | Diocese `ConsumeLoginTransfer` | F2 |
| AIAssistant | reads Diocese tables through `AIAssistant.usp_DataTool_Diocese*` | | F29 |
Tokens: the diocese token has the shared audience and the claim `Portal` "diocese"; the Institution and Congregation tokens have their own audience and are refused here (`../Platform/backend.md` section 2.5). Files: every service uses `{Doc_BasePath}` + its portal folder; Diocese and Parish share `DPCommon` (people photos, News / Events / Newsletters / Circulars files, signatures `Users/Signatures`, logos `Dioceses/Logos`, `Parishes/Logos`, `CertificateTemplates/Banners`).

## 9. Gotchas (with the proving file)

| # | Gotcha | Proof |
|---|---|---|
| G1 | **Script order regression, repaired by script 930 (2026-12-17, written and applied to a local scratch database only; apply it to the shared database).** `S614` adds `@PastorIds` to `usp_Parish_Manage` (and the Parish Priest logic), but `S807` and `S852` are written on the text of `S492`: a database built by running the scripts in number order ends with a procedure WITHOUT `@PastorIds`, while `ParishRepository.cs` line 157 always passes `Params.Parish.PastorIds` (and the Add Parish form has `ddlPastors`). Check the live definition before trusting the "Pastors" multi-select; fix = a new script on the S614 + S852 text | `grep @PastorIds` : only S614 in the Diocese scripts; `Infrastructure/Repositories/Parish/ParishRepository.cs` |
| G2 | **Repaired by script 932 (2026-12-17, written and applied to a local scratch database only; apply it to the shared database).** Same pattern: `S809` (`usp_Report_Manage` v3, institutions) is built on `S104`, so the "(Parish Priest)" / "Parish Priest" labels of `S614` are absent in its text | `grep "Parish Priest"` : 0 in S809, 21 in S614 |
| G3 | Menu titles in `Doc/Frontend/MENUS.md` section 3 are the 2026-11-18 ones; the live titles are S142 + later renames (Deanery, Parish Clergy / Pastors Details, Staff Directory, Religious Orders Men / Women, Institutions) | `Source/Database/2.Script/142_*.sql`, `849_Diocese_ModuleFeature_DeaneryWording.sql`, `898_*.sql` |
| G4 | Re-running S008 or S142 puts old menu titles back (the Deanery script says so) | `849_Diocese_ModuleFeature_DeaneryWording.sql` header |
| G5 | Edit / save of the Parish never touches the parish administrator (only an add creates it); a lost admin password is reset on the Parish portal, not here | `S492`, `S852` |
| G6 | In the Diocese portal the audience roles of news / events / newsletters / circulars do not filter diocese readers; they filter the parish users only | `backend.md` section 8 (Events item 4); `S158` header |
| G7 | The Ministry Groups `CanEdit` is only a hint: saving needs Read/Write on the body's own page, and the person must be an ACTIVE member (status 1) with role Director / President / Vice President | `S507` lines of `usp_MinistryGroup_Manage` 1; `CouncilController` attribute |
| G8 | A ministry member must be a diocese-portal account of Bishop / Pastor / Associate / Assistant / Admin or have a Staff record; religious people and parish members cannot be enrolled | `S506` ActionId 6 |
| G9 | Dashboard `Pastors` counts inactive accounts too (only `IsDeleted` is excluded) while the Pastors list shows what the page filters | `S854` count vs `S853` list |
| G10 | The sidebar menu is not refreshed after User Rights: sign in again | `sessionStore.ts`, no `GetSession` call in the app |
| G11 | A system role cannot be edited on the Diocese User Rights page (-7); change it on the Acutis page for ALL dioceses | `S640`, `S612` |
| G12 | A new cluster parish priest gets `HasParishPortalAccess` = 1 and the main parish's `ParishId`; a normal pastor added on Pastors Details does not get Parish portal access | `S857` `usp_Cluster_PostPastor` vs `S853` insert |
| G13 | Notification dates are stored, not enforced by the bell | `backend.md` section 8 |
| G14 | Several script numbers exist twice (849, 848, 626, 614 ...): run the whole folder in file order; applied scripts are never renumbered | `ls Source/Database/2.Script` |
| G15 | The old notes name the Institution app 5189 / API 5089 (those are Seminary): the real values are 5191 / 5091 | `Source/Frontend/institution/vite.config.ts`, `launchSettings.json`, gateway `appsettings.Development.json` |
| G16 | Institution scripts 619 to 626, 796 to 814, 815 to 847 are "written, NOT applied" in the notes: the Institutions page and the Institution Report do not work on a database where they were not run (state of the shared database not checked in this pass) | `objects.md`; `../Institution/objects.md` |
| G17 | AI knowledge catalog must be re-extracted when a page, menu row, field or action is added or renamed | `CLAUDE.md`, `Doc/Backend/AIKnowledgeExtractor.md` |

## 10. Unverified in this pass
1. Run-time effect of G1 and G2 (script text verified; database state not queried).
2. Whether the development database already has scripts 619 to 626, 796 to 847 (notes say not applied).
3. F1 internals of `ParishAcutis.usp_Diocese_Manage` (taken from `objects.md` rows S028 / S029).
4. F12 Parish portal Cluster card and feature 129 right (S855 / S856 not opened).
5. F20 the bell side (`Parish.usp_Notification_Manage`) and F19 Parish visibility of Events / Newsletters / Circulars (read for News in S158 header; the others share the pattern per `objects.md`).
6. F24 approval chain internals (S803, S370 read only through `objects.md`).
7. F28 forwarder behaviour (read only through `backend.md`).
8. Browser behaviour: nothing was run in a browser.
