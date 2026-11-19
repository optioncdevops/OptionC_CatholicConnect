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

Carried over and still valid: the inventory decisions Q1 to Q6 of 2026-11-18 (a service account per diocese, legacy call first on update, `LegacyDioceseApi:BaseUrl`), and S2, S3, S4, Q-M2, Q-A2 of the superseded analysis (`README.md`).

## 2. How a call reaches the legacy API (O1)

```
browser (diocese app)  ->  gateway /diocese/...  ->  Diocese API: LegacyDioceseController (one forwarding action)
                                                       1. [Authorize]: our JWT, the diocese and the role come from UserContextData
                                                       2. allow-list: only the legacy controllers and actions of section 3 (anything else: 404)
                                                       3. right: the menu feature of that legacy controller (GET = read, other verbs = write)
                                                       4. legacy token of the caller's diocese (Auth/Login with the service account, cached until it expires)
                                                       5. forward method, query, body and file streams unchanged; return the legacy answer unchanged
                                                    ->  legacy OptionC Diocese API (LegacyDioceseApi:BaseUrl)
```

- **Where:** the forwarding sits in the Diocese service, behind the gateway, because the gateway is a plain proxy with no sign-in check and the rights tables (`Diocese.ModuleRight`) belong to the Diocese service. The gateway route `/diocese` already reaches it, so the gateway does not change.
- **Route for the frontend:** `/diocese/api/v1/Legacy/{Controller}/{Action}` (the legacy route `api/v1/{Controller}/{Action}` after the `Legacy/` prefix). The diocese app has one `legacyClient` over the shared `httpClient`, and one service per feature module as usual.
- **Settings:** `LegacyDioceseApi:BaseUrl`, `LegacyDioceseApi:TimeoutSeconds`, and per new diocese `LegacyDioceseApi:Dioceses:{DioceseId}:LegacyDioceseId` and `:Username` in `appsettings`; `:Password` only in user-secrets or the environment. A diocese with no entry gets the catalog message "This diocese is not linked to the school system." (status 409), and its school menus are not granted.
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
| 3.23 Reports and Ad Hoc Reports | 45 (without the Religious Ed report) | Reports > School Reports (report catalogue, each report, School Days approval, Ad Hoc reports) | Use |
| 3.24 Scholarship Program | 21 | Administration > Scholarships | Use |
| 3.26 Support | 1 | Administration > Support | Use (kept: a working legacy page, O3 rule) |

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
  Scholarships (new), General Settings (35, kept), Data Acquisition (36, kept), Support (new, kept from legacy)
REPORTS
  Sacramental Reports (24) > the six reports 25 to 30 (Coming Soon until Diocese phase 10)
  General Reports (31) > Custom Report (42), Parish Details (32), Institute Report (37), Pastor Transfer (44)
  School Reports (new)
```

The school rows (Catholic Schools group, Diocese Directory, Notification's school half, Data Request, School Group List, File Library, Training, Scholarships, Support, School Reports) are granted by default to the diocese Admin role (1) only, Read/Write, and only in a diocese linked in `LegacyDioceseApi:Dioceses`.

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
  Ministries (new group) > Council (40), Associations (42), Communities (43), Groups (102), Base Community (44),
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

### 4.3 Parish members (role 10, O6)

Default rights (`Parish.ModuleRight`, `ParishId NULL`), all Read Only unless stated: Dashboard, Parish 360 View, Diocese, Vicariate, Parish, Cluster, Our Pastors, Institutions, Groups (their own ministries), Activities, Mass Schedule, Liturgy Calendar, Daily Reading, Song Library, Mass Requests (Read/Write: a member asks for a mass and sees only their own requests), Survey Form (Read/Write: answering), Notifications. The registers already narrow a role 10 caller to their own family; those stay as they are and are **not** granted by default. Every right stays editable on the User Rights pages.

## 5. Steps

Each step is built, tested (`dotnet test`, an `e2e` script against the development database, `npm run check`) and logged before the next one starts. Diocese steps are phase 11, Parish steps are Parish phase 14.

| Step | Work | Depends on |
|---|---|---|
| D11-A | Foundation: `LegacyDioceseController` (forwarder, allow-list, rights, token cache, settings), tests; `legacyClient` in the diocese app | the legacy service accounts (question N2) |
| D11-B | Diocese menu script (4.1) and default rights | - |
| D11-C | Schools: Catholic Schools, Catholic School Directory, Student Search, Diocese Directory, School Group List, the Dashboard Schools card | A, B |
| D11-D | Communication: Notification (schools through the legacy API; parishes: new table `dbo.DioceseNotification` and its recipients, Parish bell and page), Data Request | A, B |
| D11-E | Administration: File Library, Training with PD Certification Periods, Support | A, B |
| D11-F | Scholarships | A, B |
| D11-G | School Reports: catalogue, reports, School Days approval, Ad Hoc reports | A, B |
| P14-A | Parish menu script (4.2) and the role 10 defaults (4.3) | - |
| P14-B | Mass Requests: table, procedure, API, list and form, report 75 | P14-A |
| P14-C | Parish 360 View (the schools card after D11-A) | P14-A |

## 6. Open questions

| # | Question | Needed by | Proposed default |
|---|---|---|---|
| N1 | Diocese > Ministries > "Ministries" (the first child in the owner's list): which page? | D11-B | One list of every ministry body of the diocese (all kinds, with a Kind filter), reusing the ministries module |
| N2 | The legacy service account and legacy diocese id of each diocese, and a legacy API to test against | D11-A | The legacy team creates one diocese user per linked diocese; the API runs locally on port 5012 against the development copy of `optionccom` |
| N3 | Institute vs Institutions (MENUS.md 8.5 item 3) | P14-A | Unchanged: Institute stays Coming Soon |
