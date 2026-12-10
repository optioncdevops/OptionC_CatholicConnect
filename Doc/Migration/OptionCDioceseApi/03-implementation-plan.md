# OptionC Diocese API in the new portals: implementation plan

Written 2026-11-19 from the owner's instructions of that day: bring the functionality of the legacy OptionC Diocese API (`01-legacy-endpoints-and-features.md`) into the new portals, have the frontend call the legacy endpoints for create, read, update and delete, separate the Diocese and Parish menus as the owner listed them, and give parish members (parishioners) the menus they are eligible for. This plan replaces the on-hold draft `02-gap-analysis.md` (no copy of legacy data, no sync design: the legacy API stays the owner of its records).

## 1. Owner decisions (2026-11-19)

| # | Question | Decision |
|---|---|---|
| O1 | How the browser reaches the legacy API | **Through our side, never straight to the legacy host.** The call passes our gateway and our sign-in check; a legacy token for the diocese's service account is added on our side (password in user-secrets). The frontend still calls the legacy endpoints one to one. No change to the legacy project, no legacy token or password in the browser |
| O2 | Legacy features the new Diocese portal already has (Diocese Profile, Parishes, Parish Clergy, Diocese Staff and Users, Dashboard, User Rights, My Profile) | **Keep the new pages and their data.** The legacy API is used only for what the new portal lacks. The Dashboard adds the legacy school counts |
| O3 | Which menu wins | **The owner's pasted Diocese and Parish menus**, and every working page they leave out is kept under the nearest section, so no page and no right is lost. "Cluster" = Mission Parishes renamed. This replaces the target menus of `Doc/Frontend/MENUS.md` 8.3 (approved 2026-11-18) and reverses its decision 5: User Rights stays in the Diocese and Parish menus |
| O4 | Notifications "school and parish combined" | **One page, two kinds of recipient.** Communication > Notification sends to schools (through the legacy API) and to parishes (all parishes, a vicariate or chosen parishes; saved in the new database and shown in the Parish portal's header bell). One combined list of what was sent |
| O5 | Parish 360 View | **A read-only summary page of the signed-in parish**: profile, clergy, clusters, counts of families, members and ministries, recent sacraments, the parish's schools (legacy API) and upcoming activities, each linking to its page |
| O6 | "Give rights to member with eligible menus" | **Parish members (parishioners, role 10 Member)** get a limited, mostly read-only menu (section 4.3) |
| O7 | Parish Mass Requests | **Build it** (list, form, report), reversing the drop of P51 / P65 for this feature only |
| O8 | Religious Education | **Not wanted** (owner, 2026-11-19): Religious Ed Schools, Religious Ed Directory, the Religious Ed enrolment report, and the Religious Ed targets and counts of Notifications and the Dashboard are Dropped |
| O9 | How our side signs in to the legacy API | **A shared secret, no password** (owner: "something like auto login or some secret"). The legacy `AutoLogin` needs a one-time transfer row that another legacy site writes into `optionccom`, so it is not used. Instead the Diocese service signs a short-lived legacy token itself with the legacy API's own signing key (the legacy API checks only the key: no issuer, no audience, no clock skew). The token carries the four claims the legacy Diocese code reads: `DioceseID`, `UserId`, `SiteLoginID`, `OrgId`. Settings: the key only in user-secrets (`LegacyDioceseApi:SigningKey`); the legacy diocese id and the legacy user id per diocese in `appsettings` (**superseded by O15**: the link is kept on `dbo.Diocese`) |
| O10 | Diocese > Ministries > "Ministries" | **One list of every ministry body of the diocese** (all kinds, with a Kind filter), reusing the ministries module |
| O11 | Scholarships (2026-11-19, after Inventory G) | **Left out for now**: the legacy module answers errors on real data, uses wrong ids and its import is not limited to the diocese; only legacy diocese 24 has data (newest year 2021). Feature 56 hidden (script 144), its endpoints out of the allow-list |
| O12 | Notification and Data Request legacy defects (Inventory F) | **Fix the legacy parts, then build everything** (notification update, the two missing procedures, the submission list leak, the diocese-177 category read) |
| O13 | Endpoints whose legacy code does not limit ids to the diocese (Inventories E and H) | **Fix in the legacy code and in the legacy procedures** (owner approved procedure changes in the legacy database, delivered as scripts with rollback for the legacy team); the endpoints stay out of the allow-list until the fixes are tested. **Done 2026-11-19 on the legacy development copy** (code in `D:\Project\OptionC_React_SRC`, uncommitted; procedure scripts `BackEnd/Database/DioceseScopeFix/001` to `007` with rollback; runtime check 95 / 95), so the 24 endpoints were added back; the legacy team merges and deploys the fixes |
| O14 | School Reports (Inventory H) | **General reports only**: no New York State exports, Terra Nova, Healthy High Five, Religious Ed, nor catalogue entries without an API |
| O15 | Who may use the school pages, and where the link of a diocese to the legacy system is kept (2026-11-19) | **Security at diocese level only** (owner: "who the person is does not matter"): every person added in a linked diocese can use the school pages, with the menu rights of their role, all acting as the diocese's one legacy user. **The link is stored as columns on `dbo.Diocese`** (`LegacyDioceseId`, `LegacyUserId`; both or none; no two live dioceses share a legacy diocese) **and set only by the administrator directly in the database** (owner correction 2026-11-20: columns only, no form control and no API field; the Acutis Diocese form section "School System Link" of 2026-11-19 was removed and script `154_ParishAcutis_Diocese_Manage_NoLegacyLink.sql` took the link out of `ParishAcutis.usp_Diocese_Manage`, whose update now leaves the two columns untouched). Link: `UPDATE dbo.Diocese SET LegacyDioceseId = <legacy id>, LegacyUserId = <legacy user id> WHERE Id = <our diocese id>;` (unlink: `SET LegacyDioceseId = NULL, LegacyUserId = NULL`). A diocese administrator cannot change the own link (the Diocese Profile save does not touch it). Replaces the `LegacyDioceseApi:Dioceses` map of O9 (settings keep only `BaseUrl`, `TimeoutSeconds`, `TokenMinutes`, `SigningKey`); the separate legacy organization id is dropped and the token's `OrgId` claim carries the legacy diocese id (the legacy API reads OrgId only in its Menu controller, which is not on the allow-list). A temporarily closed diocese answers "not linked". Script `152_dbo_Diocese_LegacyLink.sql` |
| O16 | A diocese or parish created or deleted in Catholic Connect (2026-11-20) | **The same happens in the legacy `optionccom` through new endpoints of the legacy OptionC Diocese API** (owner: no triggers, no synonyms, no direct cross-database writes at runtime). Legacy: `CatholicConnectSync` controller (CreateDiocese, DeleteDiocese, CreateParish, DeleteParish, ListDioceses, ListParishes), policy on the claim `CatholicConnectSync = "true"` (normal legacy tokens 403, anonymous 401, a sync token refused on every other endpoint), procedures `DioceseScopeFix/008` (+ `009`: the secure-message sender check accepts the site login id as user id) with rollback, runtime test 28 / 28 on the development copy. **A new diocese gets one legacy login** with the administrator's e-mail (user name), name and the same typed password (stored by the legacy `dbo.EncryptUserPassword`), no school group (sees every school), group 6 and every permission; `dbo.Diocese.LegacyUserId` = that login's **SiteLoginID** (the id both claims of our legacy token carry; the legacy code scopes by the site login). **Delete = soft delete** (diocese `IsDeleted` = 1, `IsDioceseClosed` = 1; parish `IsDeleted` = 1). **Parishes:** only the legacy parish row, no user; mission parishes are not copied. Catholic Connect: script `155_dbo_LegacySync.sql` (`dbo.Parish.LegacyParishId`, five `dbo.usp_LegacySync_*`), the shared client (`ILegacyDioceseSyncClient` in Unified, `LegacyDioceseSyncClient` + `AddLegacyDioceseSyncSetup` in Core), hooks in ParishAcutis (diocese and parish add / update / delete) and Diocese (parish add / update / delete, parish import). **Failure policy:** our save always succeeds; a legacy failure is logged (ids only) and the link stays empty; the next update retries (diocese: the typed new password, else a random one and a log that the administrator must reset it in the legacy system); a parish of an unlinked diocese is skipped. **Existing rows:** matched once by name with `1.GoLiveScript/003_dbo_LegacyLinkMatch.sql` (parish links written with `Apply = 1`; a diocese link needs the owner to choose its legacy login, so the script prints the UPDATE to run). Tests: e2e `e2e-phase11-sync.ps1` 17 / 17, db-test-155 21 / 21 |
| O17 | Where the legacy ids are kept, as whom a diocese account works in the legacy system, and edits after the create (2026-11-23) | **Cross-reference tables, one legacy login per account, updates copied** (owner: the legacy user id does not belong in the diocese table; "implement A and B, both; update also should reflect in the optionccom DB"). Script `156_dbo_LegacyXref.sql`: `dbo.LegacyDioceseXref`, `dbo.LegacyParishXref` and `dbo.LegacyUserXref` (ON DELETE CASCADE) replace `dbo.Diocese.LegacyDioceseId` / `LegacyUserId` (152) and `dbo.Parish.LegacyParishId` (155); existing links moved once, the old columns dropped. **Every diocese account acts as its own legacy login** (replaces the one shared login per diocese of O15): the Diocese API creates it on the account's first school page through the legacy `CatholicConnectSync/SyncUser` (a new login with a random password, group 6 and every permission, no school group, so the person reaches the legacy system only through Catholic Connect; refused with 409 when a legacy user of that diocese already has the e-mail, since an existing legacy person is mapped only by the administrator-reviewed `1.GoLiveScript/006_dbo_LegacyXrefMatch.sql`, and a login the legacy side disabled is re-enabled only when Catholic Connect disabled it itself: security review 2026-11-23), brings it up to date after the account changes, and disables (`DisableUser`, at most 5 per call) the login of an account that is deleted, deactivated, without Diocese portal access or moved to another diocese; without a login the school page answers 409 "Your Account Could Not Be Linked To The School System. Please Try Again Later.". **Updates:** a save of a linked diocese (Acutis screen, with the closed state; Diocese Profile of the diocese portal) or parish (Acutis, diocese portal, Church Profile of the Parish portal) is written over the legacy row (`UpdateDiocese`, `UpdateParish`); an unlinked row is still created on its next save. **Existing rows:** `1.GoLiveScript/006_dbo_LegacyXrefMatch.sql` (replaces 003) matches dioceses and parishes by name and active accounts by e-mail = legacy user name, writes the three tables with `Apply = 1` and ends with one merged map (diocese, its parishes, its accounts, each beside its legacy row). Legacy: `DioceseScopeFix/010` + rollback, test-010 37 / 37. Not built (not asked): a background retry of a failed sync call; mission parishes stay out. |
| O18 | The four follow-ups of O17 the owner chose (2026-11-23; point 2, the rights of auto-created legacy logins, left as it is) | **(1) A sync-only key:** the legacy `CatholicConnectSync` endpoints accept only tokens signed with their own key (legacy `CatholicConnectSync:SigningKey`, a second JWT scheme; a shared-key token gets 401 there, a sync-key token 401 everywhere else; legacy test-011 15 / 15); Catholic Connect signs sync calls with `LegacyDioceseApi:SyncSigningKey` (secret; at least 32 characters, not the shared key). The Diocese API holds both keys, the ParishAcutis API only the sync key, the Parish API none. **(3) A background queue:** script `157_dbo_LegacySyncQueue.sql` (`dbo.LegacySyncQueue`, five `dbo.usp_LegacySyncQueue_*`); a save in any portal only adds a row and answers at once; the worker of the Diocese API (`LegacySyncWorker`, every `LegacyDioceseApi:QueueIntervalSeconds`, default 10) makes the legacy calls and retries a failure after 1, 5, 30, then 60 minutes; after `QueueMaxAttempts` (default 10) a row is given up (Status 1) and stays for the administrator. Two inline calls remain because they need their answer: a new diocese created by Acutis with the typed password (the password never waits in a queue) and an account's own login on its first school page. **(4) One copy of the code:** the sync and the queue live in `CatholicConnect.DPCommon` (shared by Diocese and Parish); the Diocese and Parish copies are gone; ParishAcutis keeps only the inline create and its queue rows. **(5) Prompt disable:** the worker sweeps every `RemovedUsersSweepMinutes` (default 15, first at start) and disables the legacy logins of accounts that are deleted, inactive, locked, without Diocese portal access, moved, or in a deleted or closed diocese; the school page no longer does it. Tests: db-test-157 17 / 17 (claim among 100,000 rows 510 ms), db-test-156 38 / 38, `e2e-phase11-sync.ps1` 22 / 22, `e2e-phase11-legacy.ps1` 93 / 94 (DB-1). |

Carried over and still valid: the inventory decisions Q1 to Q6 of 2026-11-18 (a service account per diocese, legacy call first on update, `LegacyDioceseApi:BaseUrl`), and S2, S3, S4, Q-M2, Q-A2 of the superseded analysis (`README.md`).

## 2. How a call reaches the legacy API (O1)

```
browser (diocese app)  ->  gateway /diocese/...  ->  Diocese API: LegacyDioceseController (one forwarding action)
                                                       1. [Authorize]: our JWT, the diocese and the role come from UserContextData
                                                       2. allow-list: only the legacy controllers and actions of section 3 (anything else: 404)
                                                       3. right: the menu feature of that legacy controller (GET = read, other verbs = write)
                                                       4. legacy token of the caller's diocese (signed on our side with the legacy key, O9; 10 minutes, one per call)
                                                       5. forward method, query, body and file streams unchanged; return the legacy answer unchanged
                                                    ->  legacy OptionC Diocese API (LegacyDioceseApi:BaseUrl)
```

- **Where:** the forwarding sits in the Diocese service, behind the gateway, because the gateway is a plain proxy with no sign-in check and the rights tables (`Diocese.ModuleRight`) belong to the Diocese service. The gateway route `/diocese` already reaches it, so the gateway does not change.
- **Built 2026-11-19 (step D11-A):** `LegacyDioceseController` (four actions, one per verb, on the absolute route `~/api/v1/Legacy/{legacyController}/{legacyAction}`), `LegacyDioceseService` (the rules), `LegacyDioceseForwarder` and `LegacyDioceseTransformer` (YARP `IHttpForwarder`: the body and the answer are streamed unchanged; the browser's cookies, Origin and Referer are not sent; a legacy cookie is not passed back), `NoFormValueBindingAttribute` (so a multipart upload is not read by MVC first), `LegacyDioceseTokenGenerator`. The allow-list (`Application/Constants/LegacyDioceseEndpoints.cs`) held 119 endpoints of 14 legacy controllers (86 reads, 33 changes) when built; since the page steps it held 91 endpoints of 13 legacy controllers (67 reads, 24 changes) and since the removal of the Support page (owner request 2026-12-04) it holds **90 endpoints of 12 legacy controllers (67 reads, 23 changes)**: Scholarship out (O11), the NYS, Terra Nova and Healthy High Five reports out (O14), `DataRequest/GetCategoryListByID` out (no page uses it), `SecureMessage/SendMessage` out (Support page removed), and the 23 endpoints that did not limit ids to the diocese out and back in after the legacy fixes (O13). Tested with `Source/Tests/E2E/Diocese/phase-11-optionc-diocese-api/e2e-phase11-legacy.ps1` (91 cases after O15 on 2026-11-19, 90 pass; DB-1 open, see the phase `TEST.md`) against a fake legacy API; not yet against the real one.
- **The legacy scope is forced on our side (security review 2026-11-19).** The legacy API does not scope by its token: 47 of its actions read `dioceseId` (and `siteLoginId`) from the query string, and `Notifications/CancelNotification` from its JSON body. The transformer therefore drops every `dioceseId` / `siteLoginId` the browser sends (query: any case, every copy; JSON body of every JSON media type the legacy reader accepts: the same properties) and puts in the values of the caller's diocese link. The frontend never sends them. Also: only Accept, Accept-Language and the legacy token go to the legacy API; only content and caching headers come back, with `nosniff`, and a `sandbox` policy for files; a legacy 401, 403 or 5xx reaches the browser only as the catalog 503 (no legacy exception text); every allowed change is logged with the user, diocese and endpoint. E2E cases SCOPE-1 to SCOPE-3 and DOWN-2.
- **Route for the frontend:** `/diocese/api/v1/Legacy/{Controller}/{Action}` (the legacy route `api/v1/{Controller}/{Action}` after the `Legacy/` prefix). The diocese app has one `legacyClient` over the shared `httpClient`, and one service per feature module as usual.
- **Settings:** `LegacyDioceseApi:BaseUrl`, `LegacyDioceseApi:TimeoutSeconds`, `LegacyDioceseApi:TokenMinutes` in `appsettings`; `LegacyDioceseApi:SigningKey` only in user-secrets or the environment. **The diocese link is not a setting (O15):** it is `dbo.Diocese.LegacyDioceseId` and `LegacyUserId` (script 152), set only by the administrator in SQL (owner correction 2026-11-20, script 154: `UPDATE dbo.Diocese SET LegacyDioceseId = <legacy id>, LegacyUserId = <legacy user id> WHERE Id = <our diocese id>;` (unlink: `SET LegacyDioceseId = NULL, LegacyUserId = NULL`)); the per-diocese map `LegacyDioceseApi:Dioceses` with its `LegacyOrgId` of the first build is removed. A diocese that is not linked, closed or deleted gets the catalog message "This Diocese Is Not Linked To The School System." (status 409); its school menu rows are granted by default (step D11-B) but every call answers 409.
- **What is never forwarded:** the legacy `Auth`, `Menu`, `HeaderNotification`, `Profile`, `UserRight`, `Personnel`, `DioceseStaffDirectory`, `DioceseProfile`, `Parish`, `ParishClergy` and `Dashboard` (other than `Dashboard/GetDetails`) controllers (O2), and everything Religious Ed (O8). The caller's ids are never trusted: the legacy diocese comes from the token our side obtains.
- **Gap K1 (legacy creates return no id):** the frontend reloads the list after a save; nothing on our side stores legacy ids, so K1 does not block this design.

## 3. Legacy features and where they go

| Legacy feature (01 section) | Endpoints used | New menu (Diocese portal) | Decision |
|---|---|---|---|
| 3.1 Sign In, 3.2 Menu, 3.3 Header Notifications | 0 | - | Not used: our sign-in, menu and bell (O2) |
| 3.4 Dashboard | `GetDetails` (school counts), `Saint` | Dashboard: a "Schools" card (Catholic schools, schools on OptionC, sharing data, enrolment) | Partly: the new dashboard stays; saint of the day stays deferred (D4) |
| 3.5 Diocese Profile, 3.6 Diocesan Users, 3.7 User Permissions, 3.11 Parishes, 3.15 Parish Clergy, 3.18 Diocese Staff Directory, 3.25 My Profile | 0 | Diocese Profile, Parish, Parish Clergy, Staff Directory, User Rights, My Profile (new pages) | Kept new (O2) |
| 3.8 PD Certification Periods | 3 | Administration > Training, tab "PD Certification Periods" | Use |
| 3.9 File Library | 6 | Administration > File Library | Use |
| 3.10 Training Events | 12 | Administration > Training (tabs Events, Registrations, Attendance) | Use |
| 3.12 Catholic Schools | 3 | Diocese > Catholic Schools > Catholic Schools (list, details, enrolment chart) | Use |
| 3.13 Religious Ed Schools, 3.17 Religious Ed Directory | 0 | - | Dropped (O8) |
| 3.14 U.S. Diocese Directory | 1 | Diocese > Diocese Directory | Use |
| 3.16 Catholic School Directory | 2 | Diocese > Catholic Schools > Catholic School Directory | Use |
| 3.19 Student Search | 1 | Diocese > Catholic Schools > Student Search | Use |
| 3.20 School Groups | 5 | Administration > School Group List | Use |
| 3.21 Notifications | 4 | Communication > Notification (schools and parishes, O4) | Use, plus the parish half on our side |
| 3.22 Data Requests | 14 | Communication > Data Request | Use |
| 3.23 Reports and Ad Hoc Reports | 45 (without the Religious Ed report) | Reports > School Reports (report catalogue, each report, School Days approval, Ad Hoc reports) | Use: general reports only (O14), 39 endpoints in the allow-list |
| 3.24 Scholarship Program | 21 | Administration > Scholarships | Left out for now (O11, 2026-11-19): row 56 hidden, controller not in the allow-list |
| 3.26 Support | 1 | Administration > Support | Used (kept: a working legacy page, O3 rule) until the owner removed the page on 2026-12-04: endpoint out of the allow-list, menu row 57 deleted by script 674 |

About 120 of the 155 legacy endpoints are used; the rest are the shell, the features the new portal already has, and Religious Ed.

## 4. Menus

Menus stay data (`{Schema}.ModuleFeature`, `Kind` 0 header, 1 item or group, 2 child). Every existing feature id is kept, so every right keeps working. New rows get the next ids. "(new)" = a new row; "kept" = a working page the pasted list left out, placed under the nearest section.

### 4.1 Diocese portal (`Diocese.ModuleFeature`)

```
Dashboard (1)
DIOCESE
  Diocese Profile (8, was "Diocese")
  Diocese Directory (new: U.S. Diocese Directory, legacy)
  Vicariate (9)
  Parish (10)
  Cluster (11, was "Mission Parish")
  Institutes (12)
  Catholic Schools (new group) > Catholic Schools (new), Catholic School Directory (new), Student Search (new)
  Directory (13, was "Members") > Parish Clergy (14, was "Pastors Details"), Religious Men (15), Religious Women (16),
                                  Seminarians (43), Staff Directory (17, was "Staff Details"), Transfer (33)
  Ministries (new group) > Ministries (new, see question N1), Council (19), Commissions (20), Associations (21),
                           Communities (22), Groups (39), Programs (41, kept)
COMMUNICATION
  Announcements (5), Bishop's Message (6), Notification (new), Data Request (new)
ADMINISTRATION
  School Group List (new), File Library (new), Training (new), User Rights (3), Diocese Calendar (40, Coming Soon),
  Scholarships (new), General Settings (35, kept), Data Acquisition (36, kept), Support (new, kept from legacy; removed 2026-12-04)
REPORTS
  Sacramental Reports (24) > the six reports 25 to 30 (Coming Soon until Diocese phase 10)
  General Reports (31) > Custom Report (42), Parish Details (32), Institute Report (37), Pastor Transfer (44)
  School Reports (new)
```

Built 2026-11-19 by script `142_Diocese_ModuleFeature_SchoolMenu.sql` (step D11-B). The school rows (45, 47 to 49, 51 to 58) are granted by default to the diocese Admin role (1), Read/Write, in every diocese and in the template a new diocese copies; 50 Ministries gets the rights each role has on 19 Council. The rights do not depend on the link (since O15 the columns `dbo.Diocese.LegacyDioceseId` / `LegacyUserId`, script 152), so an unlinked diocese still sees the school rows and their pages answer "This Diocese Is Not Linked To The School System." Until each page is built, its route shows the shared "Coming Soon" page.

### 4.2 Parish portal (`Parish.ModuleFeature`)

```
Dashboard (1)
New Registrations (3)
Parish 360 View (new)
PARISH
  Diocese (31), Vicariate (32), Parish (33), Cluster (34, was "Mission Parishes"), Our Pastors (101), Seminarian (105),
  Institute (38, Coming Soon: Institute vs Institutions is still open), Institutions (100)
  People (4) > Families (5), Members (6), Religious Men (36), Religious Women (37), Staff (7), Archive Users (86)
  Sacramental Register (8) > Baptism (9), Holy Eucharist (10), Confirmation (11), Matrimony (12),
                             Anointing Of The Sick (14), Bereavement And Funerals (15)
  Ministries (new group) > Council (40), Associations (42), Communities (43), Groups (102), Base Community (44; removed 2026-12-08, owner request),
                           Programs (106), Activities (98)
WORSHIP & SCHEDULING
  Mass Schedule (57), Liturgy Calendar (58), Worship Services (92), Song Library (61), Mass Requests (62, re-activated),
  Daily Reading (63), Templates (93, kept), Teams And Roles (60, kept), Worship Settings (89, kept)
ADMINISTRATION
  User Rights (16), Data Acquisition (66), General Settings (65)
  Communication (17, kept) > Connect Cards (18), Alerts (19, Coming Soon), Newsletters (20), Announcements (21),
                             Pastor Message (91), Blogs (109), Forums (110), Notifications (new: the diocese's notifications)
  Church Health (67, kept) > Survey (87), Audit Report (88), Survey Form (90)
REPORTS
  General Reports (69) > Custom Reports (70), Mailing Labels (71), Birthday Reports (72), Family Statistics (73),
                         Member Statistics (74), Mass Requests (75, re-activated), Member Directories (76), Member Notes (77), Tags (95)
  Sacramental Reports (78) > Baptism (79), Holy Eucharist (80), Confirmation (81), Matrimony (82), Bereavement And Funeral (83)
  Custom Report (84) > Parish Member (96), Parish Ministries (97)
```

Group and header ids are the ones in the database; the build step checks each against `Parish.ModuleFeature` before the script is written.

Built 2026-11-19 by script `148_Parish_ModuleFeature_OwnerMenu.sql` (step P14-A, Parish phase 14): as above, with 39 Ministries turned from a header into a group under Parish, 92, 93 and 89 moved to the top of Worship & Scheduling, 16, 66, 65, 17 and 67 under the Administration header 2, and the rows 59 Planning And Setup and 64 General hidden; `Parish.ModuleFeature` 83 rows, 81 active. The new rows are 111 Parish 360 View (`/parish-360`), 112 Notifications (`/notifications`, the existing page; its right controls only the menu entry, the header bell works for every role) and, with their legacy ids, 62 Mass Requests (`/mass-requests`) and 75 Mass Requests (`/mass-request-report`). They took the rights of 57, 74, 1 and 21 for every role and parish row; after the security review, script `151` makes every role other than 10 hold on 62 and 75 the right it holds on 6 Members (a mass request carries the requester's name, e-mail, mobile and intention).

### 4.3 Parish members (role 10, O6)

Default rights (`Parish.ModuleRight`, `ParishId NULL`), all Read Only unless stated: Dashboard, Parish 360 View, Diocese, Vicariate, Parish, Cluster, Our Pastors, Institutions, Groups (their own ministries), Activities, Mass Schedule, Liturgy Calendar, Daily Reading, Song Library, Mass Requests (Read/Write: a member asks for a mass and sees only their own requests), Survey Form (Read/Write: answering), Notifications. The registers already narrow a role 10 caller to their own family; those stay as they are and are **not** granted by default. Every right stays editable on the User Rights pages.

Built as stated by script `148` (P14-A): 17 default rows for role 10, Read/Write on 62 Mass Requests and 90 Survey Form, Read Only on 1, 111, 31, 32, 33, 34, 101, 100, 102, 98, 57, 58, 63, 61 and 112; none on 75 or the registers. What the server adds for role 10 (security review of 2026-11-19, `ParishRoleIds.Member`): Read Only on 100 Institutions opens the institution pages, but the staff people picker `InstitutionMember/SearchPeople` (every member, religious person and priest with contacts) refuses role 10 (403), as do the mass request decisions and member search; the pastor's mobile is blanked in the Dashboard and the Parish 360 View, and the parish profile `Notes` on the Parish page; the 360 View sends no register entry and no name of a section the role may not read.

## 5. Steps

Each step is built, tested (`dotnet test`, an `e2e` script against the development database, `npm run check`) and logged before the next one starts. Diocese steps are phase 11, Parish steps are Parish phase 14.

| Step | Work | Depends on |
|---|---|---|
| D11-A | Foundation: `LegacyDioceseController` (forwarder, allow-list, rights, token cache, settings), tests; `legacyClient` in the diocese app | the legacy service accounts (question N2) |
| D11-B | Diocese menu script (4.1) and default rights | - |
| D11-C | Schools: Catholic Schools, Catholic School Directory, Student Search, Diocese Directory, School Group List, the Dashboard Schools card | A, B |
| D11-D | Communication: Notification (schools through the legacy API; parishes: built as `Diocese.ParishNotification` and `Diocese.ParishNotificationParish` (script 146), delivered to the Parish bell `Parish.Notification`, `ParishNotificationController`), Data Request | A, B |
| D11-E | Administration: File Library, Training with PD Certification Periods, Support (removed 2026-12-04, owner request) | A, B |
| D11-F | Scholarships | A, B |
| D11-G | School Reports: catalogue, reports, School Days approval, Ad Hoc reports | A, B |
| P14-A | Parish menu script (4.2) and the role 10 defaults (4.3). **Built and tested 2026-11-19** (scripts 148 and 151) | - |
| P14-B | Mass Requests: table, procedure, API, list and form, report 75. **Built and tested 2026-11-19** (scripts 149 and 151, `MassRequestController` 9 actions, `MassRequestReportController` 3, `modules/mass-requests`, `/mass-request-report`, e2e 11 / 11) | P14-A |
| P14-C | Parish 360 View (the schools card after D11-A). **Built and tested 2026-11-19** without the schools card (scripts 150 and 151, `Parish360Controller`, `modules/parish-360`, e2e 8 / 8); the schools card is open: the parish's schools come from the legacy API through the Diocese API forwarder, which a Parish caller cannot use (owner decision) | P14-A |

## 6. Open questions

| # | Question | Needed by | Proposed default |
|---|---|---|---|
| N1 | Diocese > Ministries > "Ministries" | - | Decided 2026-11-19 (O10) |
| N2 | How our side signs in to the legacy API | - | Decided 2026-11-19 (O9). Still needed for the end-to-end test: the legacy diocese id and a legacy diocese user id of one test diocese, and the owner sets `LegacyDioceseApi:SigningKey` in the Diocese API user-secrets |
| N3 | Institute vs Institutions (MENUS.md 8.5 item 3) | P14-A | Unchanged: Institute stays Coming Soon |
| N4 | The legacy signing key is one value shared by 10 legacy OptionC services (Acutis, Admission, Component, Diocese, Family, Fee, Reference, Reports, SMS, eForm), the same in every environment and committed in the legacy repository; any holder can sign in as any legacy user on all of them | before go-live | The legacy team rotates it and gives each environment its own; better, a key only for this integration with issuer and audience checked |
| N6 | The legacy OptionC Diocese API had no authentication at all (`[Authorize]` commented out, a policy evaluator that always succeeded in every environment) and took the diocese from the query string, so anyone who could reach the legacy host could read any diocese (Inventory C) | before go-live | **Code fixed 2026-11-19 in the legacy working tree `D:\Project\OptionC_React_SRC` (uncommitted; the legacy team reviews, merges and deploys it):** `OptionC.Diocese/Program.cs` no longer calls the shared `DisableAuthenticationPolicy`, every controller requires a valid token (`MapControllers().RequireAuthorization()`; the four sign-in actions already carry `[AllowAnonymous]`), and the new `OptionC.Diocese/Middlewares/TokenScopeMiddleware.cs` replaces any `dioceseId` / `siteLoginId` of the query string or JSON body with the token's `DioceseID` / `SiteLoginID`. Checked against the legacy API on the development copy: no token 401, forged token 401, start page and sign-in data open, a token of diocese 188 asking for 42 gets 188. **Still open:** (a) a network rule so only the Diocese API's server reaches the legacy host (operations); (b) the nine other legacy services (Acutis, Admission, Component, Family, Fee, Reference, Reports, SMS, eForm) still call `DisableAuthenticationPolicy` and were not changed or analysed |
| N7 | The legacy API does not enforce a school's "shares data with the diocese" flag for the directory contacts (names, phones, home addresses of students, parents and alumni) and the yearly enrolment chart; only its old screens hid them (Inventory C, finding 3) | D11-C | The new details page asks for the chart only for a school that shares its data (done). The directory still shows what the legacy API sends: confirm whether the directory must also be limited to sharing schools |
| N8 | "Login to School" (`AllowDioceseLogin`) is in the legacy data but the legacy app had no button for it | D11-C | Not built until asked. **Asked by the review feedback of 2026-11-25** ("Login As Administrator" of a Catholic school): still not built; it needs the Login To School backend (`../DiocesePortalSIS/03-sync-design.md` D.4), which does not exist in the Diocese API |
| N5 | Object ids the browser still sends (schoolId, fileUploadId, eventId, categoryId, school group and scholarship ids) are safe only if each legacy procedure filters them by the forced `dioceseId` | each page step (D11-C to D11-G) | Checked endpoint by endpoint in the legacy procedures when its page is built; an endpoint that does not filter is removed from the allow-list. **Checked 2026-11-19 for the six Catholic Schools endpoints: all filter by the diocese (Inventory C)**; then for every page (Inventories D to H): the 24 endpoints that did not were fixed in the legacy code and procedures (O13, legacy development copy only) and added back |
| N9 | Every portal user of a diocese acts as the one linked legacy user, so the legacy creator check of ad hoc report save and delete and the SecureMessage sender are per diocese, not per person (security review 2026-11-19) | before go-live | Owner: accept, or link a legacy user per portal user |
| N10 | The legacy File Library files stay under the legacy API's static `wwwroot` with the user's file name (security review 2026-11-19) | before go-live | Legacy team |
| N11 | The cleanHTML options of the shared rich-text editor (Jodit) are not set explicitly; the school notification, data request category and training event send its HTML to the legacy API (security review 2026-11-19) | before go-live | Owner |
| N12 | No rate limit on `SecureMessage/SendMessage`, a relay to the OptionC support mailbox (security review 2026-11-19) | - | Settled 2026-12-04: the owner removed the Support page, so `SecureMessage/SendMessage` is no longer forwarded (allow-list entry removed, menu row 57 deleted by script 674) |
| N13 | A parish notification has a Start Date and an End Date since script 487 (review feedback 2026-11-25), but the Parish portal bell (`Parish.usp_Notification_Manage`) does not read them: the bell shows it at once and after its end | D11-D | Owner: should the bell show a diocese notification only between its dates (a Parish change)? |
| N14 | The review feedback of 2026-11-25 asks to "include diocese group like diocese roles" as recipients of a parish notification; the system has no diocese group concept | D11-D | Owner: define what a diocese group is and who belongs to it |
