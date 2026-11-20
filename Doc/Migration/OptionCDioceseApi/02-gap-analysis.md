> **On hold (2026-11-18).** The owner first chooses which legacy functionality the new portal takes over, from [01-legacy-endpoints-and-features.md](01-legacy-endpoints-and-features.md). This draft is kept for that later step and is not a decision.

# 02 - Gap analysis, field mapping and id mapping

Written 2026-11-18. Inputs: [01-legacy-endpoints-and-features.md](01-legacy-endpoints-and-features.md) (the legacy OptionC Diocese API), the built Diocese service (`.claude/architecture/Diocese/`, phases 0 to 9), the approved target menu (`Doc/Frontend/MENUS.md` section 8.3) and read-only checks of the legacy source and database. Nothing was built or changed.

## 0. Decisions in force

| # | Decision | Source |
|---|---|---|
| S1 | The new portal applies every change of a record shared with the legacy system to the legacy system; **by HTTP calls to the legacy OptionC Diocese API** (no synonyms, no cross-database SQL, no triggers) | owner 2026-11-18 |
| S2 | Built the repository's way: Dapper, stored procedures, `ResultArgs`; the legacy calls go through one typed HTTP client in the Diocese service | carried over |
| S3 | Existing new-portal features keep their behaviour; the legacy extra fields are added to them; an unlinked diocese sees no change | carried over |
| S4 | Scope: Scholarship deferred; Support pages (FAQ, contact, secure message) dropped; demo login, error log, OptionC staff directory, module rights dropped | carried over |
| Q1 | The Diocese service signs in to the legacy API with a **service account per linked diocese** (`Auth/Login`); its password lives in user secrets / environment, never in a file | owner 2026-11-18 (default) |
| Q2 | New id <-> legacy id: a **link table in the `Diocese` schema**, filled by a per-diocese backfill and by every create | owner 2026-11-18 (default); see section 4 for the gap found |
| Q3 | Update of a linked record: **call the legacy API first, save locally only when it succeeded**; create: save locally, call, keep a retry queue on failure | owner 2026-11-18 (default) |
| Q4 | Legacy data shown on a page is **read from the legacy API on request**; only overlapping records are pulled on a timer | owner 2026-11-18 (default) |
| Q5 | Scope as S4; the reports follow the owner's usage list (still open, needed only by the report phase) | owner 2026-11-18 (default) |
| Q6 | Setting `LegacyDioceseApi:BaseUrl` per environment | owner 2026-11-18 (default) |
| M5 | Rights are edited only in the Acutis portal (menu decision 5); merged pages keep one right per tab (`Kind = 3`, menu decision 2) | `Doc/Frontend/MENUS.md` 8.5 |
| M4 | Diocese and parish records are edited in both the Acutis and the Diocese portal | `Doc/Frontend/MENUS.md` 8.5 |

## 1. How the two systems are combined (rules for every row below)

1. **Overlapping records** (the diocese, parishes, clergy, diocesan users, notifications to diocese users) stay in the new tables. The legacy fields the new form does not have go into a 1:1 extension table in the `Diocese` schema; the shared `dbo` tables and today's procedures stay as they are (S3). A save of a linked record also calls the legacy endpoint of section 3 (Q3).
2. **Legacy limits only for linked records.** The legacy columns are shorter (diocese name 50, parish e-mail 50 ...). A linked save that does not fit is refused with a field message before the legacy call; it is never cut.
3. **Legacy records the new rules cannot hold** (12,773 of 13,600 legacy clergy have no e-mail; most legacy users have no login; legacy parishes lack patron, dates, mobile) are listed in a **"Not Yet Linked" tab** of the existing page, read from the legacy list endpoint, and become new records when a user completes the required fields (the completion links them; no second legacy row is created).
4. **Legacy-only features** (schools, school groups, directories, student search, data requests, training, certification periods, file library, school reports, U.S. diocese directory, school notifications) get **new pages in the Diocese portal whose Diocese service endpoints call the legacy API** for every read and write (Q4). Their data is not copied into the new database; one store, no sync, school changes visible at once.
5. **Not written back:** passwords (the new portal owns its credentials) and rights (`UserRight/*` of the legacy API: rights are owned by the new portals and edited in Acutis, M5). The legacy permission of a user is used once, to propose a role at linking time.
6. **Edits made in the Acutis portal** to a linked diocese or parish (M4) reach the legacy API through a reconcile step of the Diocese service (changed `UpdatedAt` since the last call), so the Acutis service is not changed (design step).

## 2. Gap table

Exists in new: **Yes** = same business result built; **Partial** = built, the legacy API offers more; **No** = not in the new portal. Effort: S up to 3 days, M up to 2 weeks, L more. Priority: P0 foundation, P1 core, P2 school workflows, P3 reports and minor, P4 deferred or dropped. "Menu" is the place in the approved target menu (MENUS.md 8.3); a new section **Schools** is proposed for the school pages (one section, five links, per-tab rights).

### 2.1 Foundation

| Feature | Legacy endpoints | Exists in new? | Differences (the work) | Effort | Priority |
|---|---|---|---|---|---|
| Legacy API client | all | No | typed HTTP client (`LegacyDioceseApi:BaseUrl`), service-account sign-in per linked diocese (`Auth/Login`, token cached until expiry, refreshed on 401), `ResultArgs` mapping, logging without bodies, timeouts and retries | M | P0 |
| Id link table and backfill | list endpoints of section 4 | No | `Diocese.LegacyLink` (new id <-> legacy id per entity), per-diocese backfill through the legacy list endpoints | M | P0 |
| Retry queue for failed creates (Q3) | create endpoints | No | outbox table + background worker that repeats a failed create and records the legacy id | M | P0 |
| Sign-in | `Auth/Login`, `AutoLogin`, `Logout`, `GetLogonPage` | Yes | users sign in to the new portal only; the legacy sign-in is used by the service account, not by people | - | - |
| Menu | `Menu/GetNavigation` | Yes | new menu rows for section **Schools** and the new pages (inactive until built) | S | P0 |
| Rights | `UserRight/GetModuleRights`, `GetUserPermissions`, `SaveUserRights`, `UpdateUserPermissions` | Partial | rights of the new school features are granted in Acutis (M5); the legacy permissions (5000-5038) are read once per linked user to propose a role; never written back | S | P1 |

### 2.2 Features that exist in both systems (kept, extended, synced)

| Feature | Legacy endpoints | Exists in new? | Differences (the work) | Menu | Effort | Priority |
|---|---|---|---|---|---|---|
| Diocese profile | `DioceseProfile/GetProfile`, `SaveProfile` | Yes | every legacy field has a new column; add the legacy call on save of a linked diocese, the legacy limits (3.1) and the reconcile of Acutis edits | Church Profile > Diocese | S | P1 |
| Parishes | `Parish/GetParishList`, `GetParishDetails`, `SaveParish`, `DeleteParish` | Partial | add Internal ID and Fax (extension), the pastor as a linked clergy id, the legacy call on save / delete, the "Not Yet Linked" tab | Church Profile > Parishes | M | P1 |
| Clergy | `ParishClergy/GetList`, `GetDetails`, `SaveClergy`, `DeleteClergy` | Partial | new Pastors are accounts; legacy clergy are directory records (type, status, no login). Add type, status, suffix, start / inactive date, home and work phones (extension); legacy call on save / delete of a linked pastor; "Clergy Directory (Not Yet Linked)" tab for legacy-only clergy (deacons, no e-mail) edited through the legacy API, with Promote To Pastor | Clergy And Religious > Pastors (new tab) | L | P1 |
| Diocesan users | `Personnel/GetPersonnelList`, `GetPersonnelDetails`, `SavePersonnel`, `DeletePersonnel` | Partial | new Staff are accounts. Add legacy user name, suffix, job title, work phone and extension, work and home addresses (extension); legacy call on save / delete of a linked staff member **with `LogonEnabled = false`** (no password is ever sent; the legacy login of a person is not recreated); "Not Yet Linked" tab | Clergy And Religious > Staff | M | P1 |
| Notifications to diocese users | `Notifications/GetList`, `GetForm`, `SaveNotification`, `CancelNotification` | Partial | new Announcements target roles; add the school targets (all Catholic, all Religious Ed, a school, a school group x administrators / staff) as an extension, the cancel action, and the legacy call when the audience includes diocese users or schools | Announcements (new tab "School Notifications" or extra fields) | M | P2 |
| Header notifications (bell) | `HeaderNotification/GetHeaderNotifications`, `MarkNotificationAsRead` | No | the bell needs the acting user's legacy site login: available only for users linked to a legacy login; read on request | header | S | P2 |
| My profile and password | `Profile/GetProfile`, `UpdateProfile`, `ChangePassword` | Yes | own profile stays new-only; `ChangePassword` is never called (S1, rule 5) | header | - | - |
| Dashboard | `Dashboard/GetDetails`, `Saint` | Partial | add the school tiles (schools, sharing schools, enrolment) read from the legacy API; saint of the day from `Dashboard/Saint` (item 1.3 of the CHMS plan, today Blocked, can be unblocked) | Dashboard | M | P2 |

### 2.3 Legacy-only features (new pages, data stays in the legacy system, every call through the legacy API)

| Feature | Legacy endpoints | Exists in new? | Differences (the work) | Menu (proposal) | Effort | Priority |
|---|---|---|---|---|---|---|
| Schools | `CatholicSchool/*` (3), `ReligiousEdSchool/*` (3) | No | one page, tabs Catholic Schools and Religious Ed Schools (two rights), details, enrolment chart; Login To School button (right of its own, Q-A2: expiry and audit kept in the new database) | Schools > Schools | M | P1 |
| School groups | `SchoolGroup/*` (5) | No | list, add, edit, delete; members are linked users (their legacy site login) | Schools > School Groups | M | P1 |
| School directories | `CatholicSchoolDirectory/*` (2), `ReligiousEdDirectory/*` (2) | No | one page, eight tabs (staff, students, parents, alumni per school type), one right each (the legacy permissions 5008 to 5011 and 5017 to 5020, never checked by the legacy API, are checked here) | Schools > Directories | M | P2 |
| Student search | `StudentSearch/Search` | No | search page | Schools > Student Search | S | P2 |
| U.S. diocese directory | `UsDioceseDirectory/GetDirectory` | No | read-only list | Reports > Directory (new tab) | S | P3 |
| Diocese staff directory | `DioceseStaffDirectory/GetDirectory` | Partial | the new Staff list covers it; a phone-list view is optional | Staff | S | P3 |
| Data requests | `DataRequest/*` (14) | No | categories, requests, archive, school list, submissions (download, accept / reject); file download proxied by the Diocese service | Communication > Data Requests (new) | M | P2 |
| Training events | `Training/*` (12) | No | events, sessions, registrations (users and schools), attendance | Administration > Training Events | L | P2 |
| PD certification periods | `CertificationPeriods/*` (3) | No | list and update per staff user | Administration > Training Events (tab) | S | P3 |
| File library | `FileLibrary/*` (6) | No | list, upload, edit, delete, preview, access log; file bytes pass through the Diocese service | Communication > File Library | M | P2 |
| School reports | `Reports/*` (37: report list and 36 reports or exports) | No | one page per report group with the report list; exports passed through; the owner's usage list decides which (Q5) | Reports > School Reports | L | P3 |
| School days approval | `Reports/GetSchoolDaysReportPage`, `UpdateSchoolDaysApprovalStatus` | No | approval page | Reports > School Reports (tab) | S | P3 |
| Ad hoc reports | `Reports/GetAdHoc*` (5), `SaveAdHocReport`, `DeleteAdHocReport` | Partial | the new Custom Report has the same idea for church people; school ad hoc reports become extra report types that call the legacy API | Reports > Custom Report | M | P3 |
| Scholarship | `Scholarship/*` (21) | No | deferred (S4) | - | - | P4 |
| Support | `SecureMessage/SendMessage` | No | dropped (S4) | - | - | P4 |

Totals: 29 rows (foundation 6, both systems 8, legacy-only 15). Yes 4, Partial 8, No 17. Effort of P0 to P2: 2 L, 12 M, 5 S (P0: 3 M, 1 S; P1: 1 L, 4 M, 2 S; P2: 1 L, 5 M, 2 S).

## 3. Field mapping of the overlapping records (new column -> legacy API field)

Owner of a field: **New** = edited only in the new portal; **Legacy** = changed in the legacy system, read from it; **Both** = edited on either side, sent on every save of a linked record. Legacy limits are the `optionccom` column sizes (checked earlier on the same database).

### 3.1 Diocese -> `DioceseProfile/SaveProfile?dioceseId={legacy id}` (`SaveDioceseProfile`)

| New column | Legacy field | Conversion and limit | Owner |
|---|---|---|---|
| `dbo.Diocese.Name` | `Name` | max 50 when linked | Both |
| `AddressLine1` (+ `AddressLine2`) | `Street` | line 1 + ", " + line 2; max 50 | Both |
| `City` | `City` | max 50 | Both |
| `StateId` | `State` | the state code (`dbo.State.Code`; ids and codes of all 56 legacy states equal the new ones); max 25 | Both |
| `ZipCode` | `Zip` | max 10 | Both |
| `Phone` | `Phone` | max 20 | Both |
| `Fax` | `Fax` | max 20 | Both |
| `Website` | `Website` | max 50 | Both |
| every other column of `dbo.Diocese` | - | not sent | New |

### 3.2 Parish -> `Parish/SaveParish` (`ParishSaveInput`), `Parish/DeleteParish?parishId=`

| New column | Legacy field | Conversion and limit | Owner |
|---|---|---|---|
| link | `Id` | legacy parish id (null on create) | key |
| `dbo.Parish.Name` | `Name` | max 100 | Both |
| `PastorId` (account) | `PastorId` | the pastor's legacy clergy id through the link table (3.3); a pastor not linked yet -> null and a warning | Both |
| extension `InternalId` | `InternalId` | legacy Internal ID; the legacy insert procedure takes it as an integer (decision Q-M2: not the new `Code`) | Both |
| `AddressLine1` (+ 2) | `Address` | max 100 | Both |
| `City` | `City` | max 50 | Both |
| `StateId` | `State` | state code | Both |
| `ZipCode` | `Zip` | max 50 | Both |
| `Mobile` | `Phone` | max 50 (the one legacy phone) | Both |
| extension `Fax` | `Fax` | max 50 | Both |
| `Email` | `Email` | max 50 | Both |
| `IsDeleted` | `DeleteParish` | delete in the new portal calls the legacy delete (soft) | Both |
| patron, dates, landline, landmark, history, notes, logo, vicariate, administrator | - | not sent (the legacy form has no deanery field) | New |

### 3.3 Pastor (clergy) -> `ParishClergy/SaveClergy?dioceseId=` (`ClergySaveInput`), `ParishClergy/DeleteClergy?dioceseId=&clergyId=`

| New column | Legacy field | Conversion and limit | Owner |
|---|---|---|---|
| link | `Id` | legacy clergy id (0 on create) | key |
| role 4 / 6, 11, 12 | `ClergyTypeId` | Bishop 5, the others Priest 1 | Both |
| extension `ClergyStatusId` | `ClergyStatusId` | 1 Active while the account is active | Both |
| `Person.PrefixId` | `ClergyPrefixId` | legacy prefix id by name | Both |
| extension `ClergySuffixId` | `ClergySuffixId` | legacy list | Both |
| `UserDetails.FirstName`, `LastName` | `FirstName`, `LastName` | max 50 | Both |
| `Person.AddressLine1`, `AddressLine2`, `City`, `ZipCode` | `Street1`, `Street2`, `City`, `PostalCode` | max 100, 100, 50, 20 | Both |
| `Person.StateId` | `StateProvince` | state code (free text in the legacy system) | Both |
| parishes (`dbo.Parish.PastorId`, `dbo.ParishClergy`) | `ParishIds` | legacy parish ids through the link table; parishes not linked are left out | Both |
| `Person.Notes` | `Notes` | max 200 | Both |
| `Person.ContactEmail` | `Email` | max 200 | Both |
| extension `HomePhone`, `WorkPhone`, `WorkPhoneExtension` | same names | max 20, 20, 10 | Both |
| `Person.Mobile` | `MobilePhoneNumber` | max 20 | Both |
| `Person.BirthDate` | `BirthDate` | date | Both |
| extension `StartDate`, `InactiveDate` | same names | date | Both |
| sacraments, education, formation, photo, signature, login | - | not sent | New |

### 3.4 Staff (diocesan user) -> `Personnel/SavePersonnel?dioceseId=` (`SavePersonnel`), `Personnel/DeletePersonnel?dioceseId=&userId=`

| New column | Legacy field | Conversion and limit | Owner |
|---|---|---|---|
| link | `Id` | legacy user id (0 on create) | key |
| `Person.PrefixId` | `Prefix` | prefix text, max 50 | Both |
| extension `Suffix`, `JobTitle` | `Suffix`, `JobTitle` | max 150, text | Both |
| `UserDetails.FirstName`, `Person.MiddleName`, `UserDetails.LastName` | `FirstName`, `MiddleName`, `LastName` | max 50 each | Both |
| `UserDetails.Gender` | `Gender` | 1 -> "M", 2 -> "F" | Both |
| extension `WorkPhone`, `WorkPhoneExtension` | same names | max 15, 10 | Both |
| extension `LegacyUserName` | `UserName` | kept as the legacy record has it; never used to sign in | Legacy |
| - | `Password` | **never sent** (empty) | - |
| `UserDetails.Email` | `WorkEmailAddress` | max 50 | Both |
| - | `LogonEnabled` | always **false** (the new portal owns sign-in) | - |
| `Person.Mobile` | `MobilePhone` | max 15 | Both |
| extension `HomePhone` | `Phone` | max 25 | Both |
| extension work address | `WorkStreet`, `WorkCity`, `WorkState`, `WorkZip` | max 50 each; state code | Both |
| `Person.AddressLine1`, `City`, `StateId`, `ZipCode` | `HomeStreet`, `HomeCity`, `HomeState`, `HomeZip` | max 50 each | Both |
| code, roles, parish, photo | - | not sent | New |

### 3.5 Announcement -> `Notifications/SaveNotification`, `CancelNotification`

| New column | Legacy field | Conversion and limit | Owner |
|---|---|---|---|
| link | `NotificationId` | legacy id (0 on create) | key |
| `Title` | `Subject` | max 100 | Both |
| `Content` (plain text) | `Content` (HTML) | HTML-encoded, line breaks as `<br>` | Both |
| `DateFrom`, `DateTo` | `StartDate`, `EndDate` | text dates; `DateTo` required when synced | Both |
| audience -2 (Diocese) | `SendToDioceseUsers` | true when -2 is chosen | Both |
| extension school targets | `SchoolList`, `SchoolUsersList` | comma lists: school ids, -1 all Catholic, -2 all Religious Ed, `G{id}` school group; user types 9 administrators, 4 staff | Both |
| extension `CancelledAt` | `CancelNotification` | the cancel action | Both |
| other audiences | - | an announcement without -2 and without school targets is not sent | New |

Not mapped on purpose: passwords, rights (`UserRight/*`), the profile of the signed-in user, module rights.

## 4. Id mapping and the gap found in the legacy creates

**Gap K1 (found 2026-11-18).** The four legacy create endpoints (`SaveParish`, `SaveClergy`, `SavePersonnel`, `SaveNotification`) answer only the number of rows changed: their repositories call `ExecuteAsync`, although the procedures compute the new id (`SCOPE_IDENTITY()` in `DioceseNew.Organizations_insertNewParish`, `Diocese.administration_insertClergy`, `Diocese.administration_insertUser`, `dbo.generic_insertNotification`). After a create the new portal cannot learn the legacy id from the answer.

| Option | How | Cost and risk |
|---|---|---|
| **A (recommended)** | the legacy API returns the new id of a create (the four repositories read the id the procedures already select or set; the endpoints return it in `ResultArgs.Data`) | a small change in the legacy API, done by its team; no guessing |
| B | after a create, read the legacy list endpoint and take the one record matching the fields just sent (name + city, name + birth date, user name, subject + dates) | no legacy change; fails when two records match or someone edits in between; then the record stays "pending link" for a person to resolve |
| C | create overlapping records only in the legacy system first, then in the new portal | turns the new portal into a client of the legacy one; against S3 |

Recommendation: **A**, with **B** as the fallback while A is not deployed.

**Link table** (Q2): `Diocese.LegacyLink (EntityType, NewId, LegacyId, LinkedAt, LinkedBy, LinkSource)`, primary key (EntityType, NewId), unique (EntityType, LegacyId); entity types Diocese, Parish, Clergy, User, Notification, plus the legacy site login of a linked user (needed by school groups and the bell).

**Backfill per diocese** (run once at the diocese's go-live, through the legacy API, never through SQL on `optionccom`):

1. the diocese: the pair is named by the owner (legacy `dioceseId` and the new diocese), confirmed by name;
2. parishes: `Parish/GetParishList` -> match by name + city;
3. clergy: `ParishClergy/GetList` -> match pastors by first + last name + birth date, else e-mail;
4. users: `Personnel/GetPersonnelList` -> match by e-mail;
5. anything matched more than once on either side is not linked and is listed; the rest appears in the "Not Yet Linked" tabs.

## 5. Open questions for checkpoint 2

| # | Question | Proposed default |
|---|---|---|
| G1 | Gap K1: ask the legacy API team to return the new id of a create (option A)? Until then, fallback B | yes, A; B until it is deployed |
| G2 | New menu section **Schools** (Schools, School Groups, Directories, Student Search) and the other placements of section 2.3 | as proposed |
| G3 | Legacy users synced with `LogonEnabled = false` and no password: the person loses the legacy login when the legacy portal is retired anyway; agreed? | yes |
| G4 | Clergy that cannot become pastors (deacons, no e-mail) are kept and edited only in the legacy system through the "Clergy Directory" tab? | yes |
| G5 | Is the legacy API deployed with the same database in Pilot / Staging / Live, and who creates the service accounts? | owner / legacy team |
