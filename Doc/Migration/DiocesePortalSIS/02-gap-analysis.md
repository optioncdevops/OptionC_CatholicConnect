# 02 - Gap analysis and entity mapping (Phase 2)

Written 2026-11-18, after checkpoint 1. Inputs: [01-old-portal-inventory.md](01-old-portal-inventory.md) and `Inventory/A` to `E` (the old OptionCSIS Diocese Portal), the notes of the new Diocese service (`.claude/architecture/Diocese/`), and catalogue queries of this session on both databases (`optionccom` read only, `optionccom_parish` read only). Nothing was built or changed in either database.

## 0. Decisions taken at checkpoint 1 (owner, 2026-11-18)

| # | Decision |
|---|---|
| S1 | For the features of this source, the owner's master prompt replaces decisions D3 (start empty) and D4 (integrations deferred) of `Doc/Migration/DiocesePortal/README.md`: the new portal syncs with `optionccom`. The rest of the CHMS migration is unchanged |
| S2 | Built the repository's way: Dapper, stored procedures, `ResultArgs`, no Entity Framework (the prompt's `LegacyDbContext` becomes procedures over synonyms of `optionccom` objects in the new database). Documents live in `Doc/Migration/DiocesePortalSIS/`, not `docs/migration/` |
| S3 | **Existing new-portal features are not changed in behaviour.** Where a feature exists in both portals, the new feature stays and the old portal's extra fields are added to it ("combine both features"). No existing column, procedure result, validation or page of the new portal is removed or altered for a diocese that is not linked to `optionccom` |
| S4 | Scope (recommendations accepted): `/demo-login`, `/ErrorLog`, the open-relay "secure message", the OptionC Staff Directory (`dbo.I_Logins`) and module rights (no effect today) are **Dropped**; Scholarship is **Deferred** as a read-only archive (no data after school year 2021); the diocese-specific reports wait for the owner's usage list (Q-R1) |
| S5 | Checkpoint 2 (owner, 2026-11-18): Q-L1 yes (school-shared old-only data is accessed in place), Q-M2 no (the legacy parish Internal ID is its own extension field, the new `Code` is not synced), Q-A2 yes (Login to School kept with server checks, expiry and audit). The other questions of section 6 take their proposed defaults (owner: "use your recommendations"); Q-R1 still needs the owner's report list before the report phase |

## 1. How the two portals are combined (design rules for every row below)

1. **Extension tables, not changed columns.** An extra field of the old portal is stored in a 1:1 extension table in the `Diocese` schema (`Diocese.DioceseLegacyProfile`, `Diocese.ParishLegacyProfile`, `Diocese.PersonLegacyProfile`, `Diocese.StaffLegacyProfile`), keyed by the id of the new row. The shared `dbo` tables (`dbo.Diocese`, `dbo.Parish`, `dbo.UserDetails`, also used by the Parish and ParishAcutis services) keep their columns and procedures exactly as they are. The existing form gets one extra section ("OptionC School System") shown only for a linked diocese.
2. **Legacy limits apply only to linked records.** The old columns are shorter and `varchar` (for example `dbo.Diocese.DioName` 50 against `Name` 250, `ParishList.ParishEMail` 50 against `Email` 255). A save of a linked record is refused with a field message when a value does not fit or is not representable in the old code page; it is never truncated silently. Unlinked records keep today's limits.
3. **Records the new rules cannot hold stay in the old database until completed.** The new forms require more than the old ones (a new parish needs code, patron, start and establishment dates, address, mobile and e-mail; a new pastor needs a login e-mail, birth date, mobile and address; 12,773 of 13,600 live legacy clergy have no e-mail; about 6,365 of 6,926 legacy users have no login). Such legacy rows are not copied with invented values. They appear in a separate **"Not Yet Linked"** tab of the existing page (read from `optionccom` in place, editable in the old field set, written straight to `optionccom`), and become new records when a user completes the required fields (the save creates the new row, the link and updates the legacy row in one transaction). The existing list, procedure and paging are not changed.
4. **Data the school system shares is accessed in place.** Features that exist only in the old portal and whose tables the school system also reads or writes (schools, school groups, training / PD, data requests and submissions, file library, notification targets, report sources) are **not copied** into the new database: the new portal's procedures read and write the `optionccom` tables through synonyms in the `Diocese` schema of `optionccom_parish` (`Diocese.Legacy{Table}`, rule 0.25: a service-only object lives in the service schema). One store means no sync loop and no conflict, school-system changes are visible at once, and the old database ends in exactly the state the old portal produced (same tables, same rules). Confirmed by the owner at checkpoint 2 (Q-L1).
5. **Data only the old portal used is not written back.** Passwords (all 625 legacy logins are site 1, the old portal itself), the 5000-series permissions and module rights are read by nothing but the retired portal (0 to 1 school-system references): they are owned by the new portal and never written to `optionccom` after the one-time backfill.
6. **Edits made in other new portals.** `dbo.Diocese` is edited by the ParishAcutis portal and `dbo.Parish` by the Parish portal. To keep those services unchanged (S3), a linked row changed there reaches `optionccom` through a reconciler of the Diocese service (changed `UpdatedAt` since the last push), not through code in those services. Design in `03-sync-design.md`.

## 2. Gap table

Exists in new: **Yes** = same business result already built; **Partial** = built, the old portal has more (the difference column is the work); **No** = not in the new portal. Effort: S up to 3 days, M up to 2 weeks, L more. Priority: **P0** foundation (nothing works without it), **P1** core diocese and school list, **P2** school-facing workflows, **P3** reports and minor pages, **P4** deferred or dropped.

### 2.1 Foundation

| Feature | Exists in new? | Differences | Effort | Priority |
|---|---|---|---|---|
| Legacy link and sync infrastructure (synonyms, `Diocese.LegacyLink`, sync writer, reconciler) | No | everything in section 4 and `03-sync-design.md` | M | P0 |
| Sign-in | Partial | new: e-mail + password, JWT, rights read per request. Old: pick a diocese, user name + password, session. Gap: legacy users sign in with a user name (decide in phase 3: keep a user-name sign-in for linked users, or move them to e-mail); first password of a migrated user (no password copy, phase 3 D) | M | P0 |
| Permissions (5000-series, groups, custom grants) | Partial | new: rights per role and menu feature (`Diocese.ModuleRight`), checked on the server before every action. Old: per-user groups and custom permissions, checked nowhere on the server. Gap: new menu features for every module of section 2.3 to 2.6; a one-time map of the 12 legacy groups to diocese roles; users with custom grants get a role per distinct grant set (backfill) | M | P0 |
| School data scope (school groups + `ShareDataWithDiocese` + `OptionCCustomer`) | No | one server-side rule (a table function over `Diocese.LegacyOrganization`) used by every school query: diocese, `IsDioceseSchool`, the user's school groups, the share flag for any student / staff / enrolment data, the customer flag for contact fields. The old portal applied it per procedure and missed it in about 14 places | M | P0 |
| Auto-login token (`/auto-login`) | Partial | new: `modules/auto-login` consumes `dbo.LoginTransfer` from the Acutis portal (2 minutes, single use). Old: `Access.LoginTransfer` token from OptionC, no expiry. Gap: who still issues tokens for the diocese portal (Q-A3); if OptionC does, accept them through the same page with expiry | S | P1 |
| Demo login | n/a | Dropped (S4, hard-coded credentials) | - | P4 |
| Error log page | n/a | Dropped (S4, anonymous file read and delete) | - | P4 |

### 2.2 Features that exist in both portals (kept, extended with the old fields)

| Feature | Exists in new? | Differences (= the extra fields and rules to add) | Effort | Priority |
|---|---|---|---|---|
| Diocese Profile (`/diocese-profile` -> new `/diocese`) | Yes | all old fields have a new column (name, website, street, city, state, zip, phone, fax). Add: write-back to `dbo.Diocese`, legacy limits for a linked diocese (name 50, address 50, website 50), read-only display of `DioShortName`, time zone, observe DST, `EnableRemoteSchoolLogin` (extension). State and country convert by code / name (section 3.1) | S | P1 |
| Parishes (`/parish-list` -> new `/parishes`) | Partial | add: Internal ID (`ParishList.ParishID`, its own extension field, not the new `Code`: Q-M2 decided no), Fax, combined parish (display), mass-card flags (display); pastor written as the legacy clergy link and the denormalised pastor name; "Not Yet Linked" tab for the legacy parishes of the diocese; write-back incl. the `Diocese.ClergyParishes` row the old save adds when the pastor changes | M | P1 |
| Vicariates <-> deaneries | Partial | `Diocese.Vicariates` exists in `optionccom` and 197 live parishes carry a `DeaneryID`; link vicariates to deaneries by name at backfill and write the parish's deanery back (Q-M3) | S | P1 |
| Clergy (`/parish-clergy-details` -> new `/priests` Pastors) | Partial | new Pastors are accounts (roles 4, 6, 11, 12) with a login. Old clergy are directory records with type (priest, deacon, deacon candidate, seminarian, bishop) and status, mostly without e-mail. Add: suffix, clergy type, clergy status, start date, inactive date, home / work phone and extension (extension table); write-back of linked pastors to `Diocese.Clergy` and `Diocese.ClergyParishes`; a "Clergy Directory (Not Yet Linked)" tab that lists and edits legacy-only clergy in place, with "Promote To Pastor" for a priest (fills the required fields, creates the account) | L | P1 |
| Diocesan users (`/diocese-users` -> new `/staff`) | Partial | new Staff are accounts with a login e-mail. Old users may have no login ("Create Logon" off). Add: user name (legacy sign-in name), suffix, job title, home phone, work phone and extension, work e-mail, work address (extension; the exact old columns of each form field are confirmed from `Diocese.administration_insertUser` in phase 4); write-back to `Diocese.Users`; "Not Yet Linked" tab for directory-only users with "Create Login" | M | P1 |
| User permissions (`/user-permissions`) | Partial | covered by the new User Rights page (per role) plus the role map of 2.1; no write-back (rule 5) | S | P0 |
| Profile and change password | Yes | add the old profile fields of 2.2 users (extension); change password stays new-only (rule 5) | S | P2 |
| Notifications (`/notification-list`) -> Announcements (`/announcements`) | Partial | new announcements target roles and groups of the new portals (plain text, `DateTo` optional). Old notifications target diocese users and schools (single, all Catholic, all Religious Ed, school group) x user type (administrators, staff), have a cancel action, rich content, and read receipts; the school system reads them. Add: school targets (extension table), cancel, write-back to `dbo.Notifications` / `dbo.NotificationTargets` when the audience includes diocese users or schools (then `DateTo` is required and the title max is 100), content written HTML-encoded | M | P2 |
| Notification bell and read receipt | No | the diocese bell (started, not ended, not cancelled, targeting diocese users) and `dbo.NotificationReceipts` | S | P2 |
| Dashboard | Partial | new: 13 church cards. Add the old school tiles and 3 charts: Catholic and Religious Ed schools, schools on OptionC SMS, schools sharing data, enrolment (sharing schools only), priests and deacons, parishes without pastor | M | P2 |
| Saint of the day | No (Blocked in the CHMS plan, D4) | the source `Content.SaintOfDay` is in `optionccom`: readable in place, so item 1.3 of the CHMS plan can be unblocked by the same synonyms (owner choice) | S | P3 |

### 2.3 School features (old portal only, data owned by the school system, accessed in place)

| Feature | Exists in new? | Differences | Effort | Priority |
|---|---|---|---|---|
| Catholic school list and details | No | paged server list from `Diocese.LegacyOrganization` through the scope rule; contact fields only for customers; grade range and enrolment only for sharing schools | M | P1 |
| Religious Ed school list and details | No | same procedure, type 2 | S | P1 |
| Enrolment charts | No | per school / diocese, sharing schools only | S | P2 |
| School groups (`/school-group-list`) | No | CRUD on `Diocese.SchoolGroups`, `SchoolGroupSchools`, `SchoolGroupMembers` in place; members become new users (link), so membership is stored by the legacy `SiteLoginID` of a linked user (Q-M5) | M | P1 |
| Login to School (`/adminportallogin`) | No | keep only with: permission 5012 / 5021 equivalent checked on the server, the school's `AllowDioceseLogin` and the diocese's `EnableRemoteSchoolLogin` checked on the server, a short expiry, and an audit row of who signed in where (Q-A2); writes `Access.LoginTransfer`, which the school site consumes | M | P2 |
| School directories (staff, parents, students, alumni) | No | in place; enforce the four directory rights per school type (never checked today) and the share flag (missing today); encode output | M | P2 |
| Student search (+ diocese user id) | No | the live procedure is missing in `optionccom`; rebuild from `Diocese.directory_getStudentSearchPage`; the "update diocese user id" was never implemented (Q-R4) | M | P2 |
| U.S. Diocese directory | No | read-only list of all U.S. dioceses from `Diocese.LegacyDiocese` | S | P3 |
| Diocesan staff directory (by letter) | Partial | the new Staff list covers the data; add the directory view with phones | S | P3 |

### 2.4 Diocese workflows shared with the schools (old portal only, accessed in place)

| Feature | Exists in new? | Differences | Effort | Priority |
|---|---|---|---|---|
| Data request categories | No | CRUD in place (`Diocese.DataRequestCategories`); descriptions encoded | S | P2 |
| Data requests (create, edit, archive, reverse, delete) | No | in place (`Diocese.DataRequest`); schools see open requests of their diocese and type | M | P2 |
| Submissions (list, history, accept / reject, download) | No | in place (`Diocese.DataRequestSubmission`, statuses 1 New, 2 Accepted, 3 Rejected, 4 Withdrawn); files from the blob container of the diocese through the API only, never a direct link | M | P2 |
| Training / PD events (events, sessions, registrations, school registration, attendance, PD credit, sign-in sheets) | No | in place (`PD.*`); keep the rules (no unregister after attendance, no session delete with attendance, attendance writes the verified credit to `SMS.ProfessionalDevelopmentEvents_BASE`); sign-in sheets were on the old report server over HTTP (Q-R3) | L | P2 |
| PD certification periods | No | in place (`PD.UserCertificationPeriods`); only dioceses 176 and 177 see it today (Q-M6) | S | P3 |
| File Library | No | in place (`dbo.FileUploads`, 11,948 rows shared with schools); targets school type and audience; downloads through the API; update and delete scoped to the diocese (not today) | M | P2 |
| School Days approval (report) | No | in place (`dbo.SchoolDaysApprovals`, a school table) | S | P3 |

### 2.5 Reports (old portal only, read in place)

| Feature | Exists in new? | Differences | Effort | Priority |
|---|---|---|---|---|
| Report catalogue (41 reports, 39 enabled) | Partial | the new reports module lists church reports (directory, institutes, pastor transfer, custom); add the school report groups below as new menu features | S | P3 |
| School Info reports (28 actions) | No | in place, paged, scoped; School Archive export (23 sheets, grade tables of 48M to 88M rows) needs a background export (Q-R2) | L | P3 |
| Student Statistics (13) | No | in place, scoped, share flag | M | P3 |
| Staff Info (9) | No | in place, scoped | M | P3 |
| Education Standards (16) | No | in place; NYS Regents export is broken today (wrong method) | M | P3 |
| User Demographics (5) | No | in place; Feature Usage defaults to a cutoff 6 months ahead (defect) and runs 25 correlated updates over up to 80M rows | M | P3 |
| Financial Info (2, diocese 24 only) | No | diocese-specific (Q-R1) | S | P3 |
| Ad Hoc reports (4 types, 64 live definitions) | Partial | the new Custom Reports (server whitelist, types 4 to 7) is the same idea; add types Student, Parent, School Staff, and a server-side column whitelist that returns only the chosen columns (the old procedures return every personal column); definitions in `Diocese.AdHocReports` are read only by the old portal (0 school references): copy the 64 into `Diocese.CustomReport` at backfill or start empty (Q-R5) | L | P3 |
| External report-server reports (8, plain HTTP) | No | Q-R3 | - | P3 |
| Broken or diocese-specific routes (Brooklyn student data, report 41 link, Prospect Export, NCEA hidden insert) | n/a | fix or drop per Q-R1 | - | P4 |

### 2.6 Deferred or dropped

| Feature | Exists in new? | Decision | Priority |
|---|---|---|---|
| Scholarship (27 endpoints) | No | Deferred: read-only archive view if the owner wants one (S4); the import is broken in the old portal | P4 |
| FAQ, contact information | No | static pages; rebuild as one help page when the owner asks | P4 |
| Secure message | No | Dropped (S4, open mail relay); a fixed-recipient support form can come later (mail is off) | P4 |
| OptionC Staff Directory | No | Dropped (S4, OptionC internal accounts) | P4 |
| Module rights | Partial (new has real rights) | Dropped (S4, saved but never read) | P4 |

Totals: 49 rows; Yes 2, Partial 13, No 26, dropped / deferred / n.a. 8. Effort of P0 to P2: 2 L, 16 M, 9 S (P0: 4 M, 1 S; P1: 1 L, 4 M, 4 S; P2: 1 L, 8 M, 4 S); the P3 reports add about 2 L, 5 M, 4 S.

## 3. Entity mapping (overlapping entities only)

Owner: **New** = edited only in the new portal after cutover; **Old** = changed by the school system or OptionC, read by the new portal; **Both** = editable on both sides (conflict rule in phase 3, part C). A mapped field is written to `optionccom` on every save of a linked record and read back by the read path of phase 3.

### 3.1 Diocese: `dbo.Diocese` (new) <-> `dbo.Diocese` (old, 189 rows, 180 school-system references)

| New table.column | Old table.column | Type conversion | Owner |
|---|---|---|---|
| `dbo.Diocese.Id` | `dbo.Diocese.DioceseID` | through `Diocese.LegacyLink` (type 1) | key |
| `Name` nvarchar(250) | `DioName` varchar(50) NN | max 50 and code-page check when linked | Both |
| `AddressLine1`, `AddressLine2` nvarchar(255) | `DioAddress` varchar(50) | write line 1 + ", " + line 2 (refuse if over 50); read into line 1 | Both |
| `City` nvarchar(50) | `DioCity` varchar(50) | code page | Both |
| `StateId` int | `DioState` varchar(25) (abbreviation, e.g. TX) | via `dbo.State.Code`; ids and codes of all 56 legacy states equal the new `dbo.State` rows (checked) | Both |
| `ZipCode` nvarchar(10) | `DioZip` varchar(10) | none | Both |
| `CountryId` int | `DioCountry` varchar(50) (name, 184 "United States") | via `dbo.Country.Name` | Both |
| `Phone` nvarchar(20) | `DioPhone` varchar(20) | the old save strips non-alphanumerics; keep that on write | Both |
| `Fax` nvarchar(15) | `DioFax` varchar(20) | none | Both |
| `Website` nvarchar(255) | `DioURL` varchar(50) | max 50 when linked | Both |
| `DioceseLegacyProfile.ShortName` (new) | `DioShortName` varchar(50) NN | display only | Old |
| `DioceseLegacyProfile.TimeZoneId`, `ObserveDst` (new) | `TimeZoneID`, `ObserveDST` | display only | Old |
| `DioceseLegacyProfile.EnableRemoteSchoolLogin` (new) | `EnableRemoteSchoolLogin` bit | gate of Login to School | Old |
| `IsClosed`, `IsDeleted`, `Category` | `IsDioceseClosed`, `IsDeleted`, `DioceseCategory` | not synced; meaning of `Category` vs `DioceseCategory` open (Q-M1) | each its own |
| `Code`, `Motto`, `BishopId` ... `AdministratorId`, `StartedOn`, `EstablishedOn`, `Email`, `Mobile`, `History`, `Notes`, `LogoFileName`, `AdminUserId` | - | - | New |
| - | `IsCustomer`, `IsPublic`, sick-day settings, sales / support person, `EnableEnterpriseAccess`, `IsCLREnabled`, `IsRenaissance`, `AllowEnableOnlineReportCards`, `PicPath`, `ESTOffset`, `HomepageHits` | OptionC business settings, not in the portal | Old |
| (match key) | `g_DioID` varchar(36) NN | used at backfill only; 1 duplicate value group exists (check by hand) | - |

### 3.2 Parish: `dbo.Parish` (new) <-> `Diocese.ParishList` (old, 18,535 rows, 8 school-system references)

| New table.column | Old table.column | Type conversion | Owner |
|---|---|---|---|
| `dbo.Parish.Id` | `ParishList.ID` | `Diocese.LegacyLink` (type 2) | key |
| `DioceseId` | `DioID` | through the diocese link | key |
| `Name` nvarchar(250) | `ParishName` varchar(100) | max 100 + code page when linked | Both |
| `ParishLegacyProfile.InternalId` (new) nvarchar(25) | `ParishID` varchar(25) ("Internal ID", numeric in the old form) | text copy; the new `Code` is not synced (Q-M2 = no) | Both |
| `PastorId` (account) | `PastorClergyID` + `Pastor` varchar(50) (denormalised name) | pastor's clergy link (3.3); name rebuilt as the old `Diocese.getClergyName` does; a pastor change also inserts the missing `Diocese.ClergyParishes` row (old save rule) | Both |
| `AddressLine1`, `AddressLine2` | `ParishAddress` varchar(100) | as 3.1, max 100 | Both |
| `City` nvarchar(100) | `ParishCity` varchar(50) | max 50 when linked | Both |
| `StateId` | `ParishState` int (`dbo.StateList.ID`) | same ids (checked 56 / 56) | Both |
| `ZipCode` nvarchar(10) | `ParishZip` varchar(50) | none | Both |
| `Mobile` nvarchar(20) NN | `ParishPhone` varchar(50) | the old single phone; proposed to map to `Mobile` (required in the new form) | Both |
| `ParishLegacyProfile.Fax` (new) | `ParishFax` varchar(50) | none | Both |
| `Email` nvarchar(255) NN | `ParishEMail` varchar(50) | max 50 when linked | Both |
| `Website` | `ParishWebsite` varchar(200) | max 200 when linked | Both |
| `VicariateId` | `DeaneryID` (`Diocese.Vicariates`) | through a vicariate link (type 3), Q-M3 | Both |
| `IsDeleted` | `IsDeleted` NN | delete in the new portal = soft delete in the old | Both |
| `CreatedBy` | `CreatedByID` | through the user link, else NULL | New |
| `ParishLegacyProfile.CombinedParishId`, `CombinedName`, `EnableMassCards`, `IsMcEnabled` (new) | same names | display only | Old |
| `MainParishId`, `Patron`, `StartedOn`, `EstablishedOn`, `Landline`, `Landmark`, `History`, `Notes`, `LogoFileName`, `AdminUserId`, `IsMemberRegistrationEnabled` | - | - | New |

### 3.3 Clergy: `Diocese.Person` + `dbo.UserDetails` + `dbo.ParishClergy` (new pastors) <-> `Diocese.Clergy` + `Diocese.ClergyParishes` (old, 13,600 live: 13,570 priests, 16 deacons, 13 bishops, 1 seminarian; 1 school-system reference)

| New table.column | Old table.column | Type conversion | Owner |
|---|---|---|---|
| `Diocese.Person.UserId` | `Clergy.ClergyID` | `Diocese.LegacyLink` (type 4) | key |
| `dbo.UserDetails.FirstName`, `LastName` nvarchar(100) | `FirstName`, `LastName` nvarchar(50) NN | max 50 when linked | Both |
| `Person.MiddleName` | `MiddleName` varchar(50) | code page | Both |
| `Person.PrefixId` | `ClergyPrefixID` (`Diocese.ClergyPrefixes`) | lookup map by name (Q-M4) | Both |
| `PersonLegacyProfile.SuffixId` (new) | `ClergySuffixID` | legacy lookup | Both |
| `PersonLegacyProfile.ClergyTypeId` (new) | `ClergyTypeID` NN (1 Priest, 2 Deacon, 3 Deacon Candidate, 4 Seminarian, 5 Bishop) | a new pastor is written as 1 (role 6, 11, 12) or 5 (role 4) | Both |
| `PersonLegacyProfile.ClergyStatusId` (new) | `ClergyStatusID` NN (`Diocese.ClergyStatuses`) | active = 1; a soft-deleted pastor keeps its status and sets `IsDeleted` | Both |
| `Person.BirthDate` | `DOB` smalldatetime | date | Both |
| `PersonLegacyProfile.StartDate`, `InactiveDate` (new) | `StartDate`, `InactiveDate` | date | Both |
| `Person.ContactEmail` | `Email` varchar(200) | code page | Both |
| `Person.Mobile` | `MobilePhoneNumber` varchar(20) | none | Both |
| `PersonLegacyProfile.HomePhone`, `WorkPhone`, `WorkPhoneExtension` (new) | `HomePhoneNumber`, `WorkPhoneNumber`, `WorkPhoneExtension` | none | Both |
| `Person.AddressLine1`, `AddressLine2`, `City`, `ZipCode` | `Street1`, `Street2` nvarchar(100), `City` nvarchar(50), `PostalCode` nvarchar(20) | max lengths when linked | Both |
| `Person.StateId` | `StateProvince` nvarchar(50) (text) | via `dbo.State` code or name; free text that matches none stays in the extension (`StateText`) | Both |
| `Person.CountryId` | `CountryID` int | every legacy value exists as a new `dbo.Country.Id` (13,565 checked); names to be compared in phase 4 | Both |
| `Person.Notes` nvarchar(max) | `Notes` nvarchar(200) | max 200 when linked | Both |
| `dbo.ParishClergy` (`ParishId`, `UserId`, `RoleId`) and `dbo.Parish.PastorId` | `Diocese.ClergyParishes` (`ClergyID`, `ParishID`) | parish link (3.2) + clergy link | Both |
| `Person.IsDeleted` | `IsDeleted` NN | soft delete both | Both |
| - | `Title`, `DioceseOfOriginID`, `OnContactList` | not on the old form; kept untouched | Old |
| sacraments, education, formation, designation, blood group, photo, signature, login | - | - | New |

Legacy clergy that cannot be pastors (no e-mail, deacons, seminarians, inactive) stay in `Diocese.Clergy` and are edited in place in the "Clergy Directory (Not Yet Linked)" tab (rule 3).

### 3.4 Diocesan users: `dbo.UserDetails` + `Diocese.Person` + `Diocese.Staff` (new) <-> `Diocese.Users` + `Access.Logins` + `Access.SiteLogins` (old, 6,926 users, 561 live with a site-1 login in 194 dioceses; `Diocese.Users` has 33 school-system references)

| New table.column | Old table.column | Type conversion | Owner |
|---|---|---|---|
| `dbo.UserDetails.Id` | `Diocese.Users.ID` (+ `Access.SiteLogins.SiteLoginID` for the old permission and school-group tables) | `Diocese.LegacyLink` (type 5, second key = SiteLoginID) | key |
| `UserDetails.Email` (sign-in) | `WorkEmailAddress` varchar(50) | max 50 when linked | Both |
| `StaffLegacyProfile.UserName` (new) | `Diocese.Users.UserName` varchar(50), `Access.Logins.UserName` varchar(100) | legacy sign-in name (phase 3 decides whether it still signs in) | Both |
| `UserDetails.PasswordEncrypted` | `Diocese.Users.Password`, `Access.Logins.Password` (EncryptByPassPhrase) | **not synced** (rule 5); no copy of any password | New |
| `UserDetails.FirstName`, `LastName` | `FirstName`, `LastName` varchar(50) | max 50 + code page | Both |
| `Person.MiddleName` | `MiddleName` varchar(50) | code page | Both |
| `Person.PrefixId` | `Prefix` varchar(50) (text) | lookup by text | Both |
| `StaffLegacyProfile.Suffix`, `JobTitle` (new) | `Suffix` nvarchar(150), `Title` / `TitleID` (confirm in phase 4) | none | Both |
| `UserDetails.Gender` tinyint | `Gender` char(1) M / F | 1 <-> M, 2 <-> F (confirm the new codes) | Both |
| `Person.Mobile` | `CellPhone` varchar(15) | max 15 when linked | Both |
| `Person` address and mailing columns, `StaffLegacyProfile.HomePhone`, `WorkPhone`, `WorkPhoneExtension`, work address (new) | `Address` / `City` / `State` / `Zip`, `HomeAddress` ..., `MailAddress` ..., `HomePhone`, `WorkPhone`, `WorkPhoneExtension` | which old column set each form block writes is confirmed from `Diocese.administration_insertUser` / `updateUser` before the build (phase 4) | Both |
| `UserDetails.IsActive` / `HasDiocesePortalAccess` | `IsLoginDisabled` (inverse), `DisabledDate` | none | New (old portal retired) |
| `UserDetails.IsDeleted` | `IsDeleted` (the old delete also sets `UserName` = NEWID) | same rule on write | Both |
| `Diocese.Staff.Code`, `ParishId`, roles | - | - | New |
| - | `LastLogin`, `audits.Diocese.UserLogins` | not written after cutover | - |

### 3.5 Announcements: `dbo.Announcement` + `dbo.AnnouncementAudience` (new, shared with the Parish portal; only `ParishId IS NULL` rows) <-> `dbo.Notifications` + `dbo.NotificationTargets` + `dbo.NotificationReceipts` (old, 472 / 1,035 / 38,914 rows; read by the school system)

| New table.column | Old table.column | Type conversion | Owner |
|---|---|---|---|
| `Announcement.Id` | `NotificationID` | `Diocese.LegacyLink` (type 6) | key |
| `DioceseId` | `AffiliationID` with `NotificationTypeID` = 2 | diocese link | key |
| `Title` nvarchar(200) | `Title` varchar(100) NN | max 100 + code page when synced | Both |
| `Content` (plain text) | `Content` varchar(max) (HTML from CKEditor) | write: HTML-encode, line breaks to `<br>`; read: sanitise and strip to text | Both |
| `DateFrom` date | `StartDate` smalldatetime NN | date | Both |
| `DateTo` date NULL | `EndDate` smalldatetime NN | required when the announcement is synced | Both |
| `AnnouncementLegacyProfile.CancelledAt` (new) | `CancelledDate` | old cancel rule: before start = soft delete, after start = cancelled date | Both |
| `IsDeleted` | `IsDeleted` NN | none | Both |
| `CreatedBy` | `EnteredByUserID` (the creator's SiteLoginID) | through the user link | New |
| audience -2 (Diocese) | target row with only `DioceseID` | none | Both |
| `Diocese.AnnouncementSchoolTarget` (new: school id, -1 all Catholic, -2 all Religious Ed, or school group; user type 9 administrators / 4 staff) | `NotificationTargets` (`OrganizationID`, `OrganizationTypeID`, `GroupID`, `PermissionID`) | one row per target x user type | Both |
| (bell, read state) | `NotificationReceipts` (`SiteLoginID`, `UserID`) | school users write receipts; the diocese bell writes the user's | Old (schools) / New (diocese) |
| audiences -1, -3, -5, -6, roles | - | no legacy meaning: an announcement with only these is not written to `optionccom` | New |

### 3.6 Not mapped on purpose

| Old | Why |
|---|---|
| `Access.Permissions`, `Access.Groups`, `Access.GroupPermissions`, `Access.GroupMembers` (by SiteLoginID), `Access.SiteLoginPermissions` | read only by the old portal; backfilled once into new roles (2.1), never written back (rule 5) |
| `DioceseNew.ModuleFeatures`, `DioceseNew.ModuleRights` | Dropped (S4) |
| `dbo.I_Logins` | Dropped (S4) |
| School-system data (`dbo.Organization_BASE` and every report source), school groups, PD, data requests, file library, School Days approvals, `Content.SaintOfDay`, Scholarship | accessed in place (rule 4), no new table, no mapping |

## 4. Matching key strategy

**Recommendation: a mapping table in the new database; no new column in `optionccom`.**

```
Diocese.LegacyLink
  EntityType   tinyint   1 Diocese, 2 Parish, 3 Vicariate-Deanery, 4 Clergy, 5 User, 6 Announcement
  NewId        int       id in optionccom_parish
  LegacyId     int       id in optionccom
  LegacyKey2   int NULL  second legacy key (SiteLoginID for users)
  LinkedAt     datetime2, LinkedBy int, LinkSource tinyint (1 backfill, 2 completed in the portal, 3 created in the portal)
  PK (EntityType, NewId), UX (EntityType, LegacyId)
```

Why this and not a GlobalId column in both databases:

- A GlobalId needs a schema change on `optionccom` tables that the school system uses (`dbo.Diocese` alone has 180 referencing procedures): the master prompt allows it only with approval, and it buys nothing here because both databases are on one instance and every legacy key is a stable `int IDENTITY`.
- It would also change the shared `dbo` tables of the new database (used by three services), against S3.
- The legacy GUIDs that already exist (`g_DioID`, `g_UserID`, `g_OrganizationID`) cover only some tables and `g_DioID` has one duplicate value group; they are used as match hints at backfill, not as keys.
- Only overlapping entities (section 3) need a link. Data accessed in place keeps its legacy ids and needs none.

## 5. One-time backfill (plan; `.sql` files in `Source/Database/`, run by hand per diocese at its go-live, never automatically)

Per diocese, once the owner names the legacy `DioceseID` and the new diocese:

1. **Diocese.** Insert the link (type 1) by hand after comparing name and city (and `g_DioID` if the new row was created from it). Report the fields that differ.
2. **Vicariates.** Match `Diocese.Vicariates` of the legacy diocese to `dbo.Vicariate` by normalised name; link exact unique matches; list the rest.
3. **Users.** Match live `Diocese.Users` with a site-1 login to `dbo.UserDetails` of the diocese by e-mail (`WorkEmailAddress`, then `HomeEmailAddress`); link unique matches. Users without a match and directory-only users show in the Staff page's "Not Yet Linked" tab. Legacy group memberships and custom grants become role assignments of the linked users (2.1). No password is read or copied.
4. **Clergy.** Match live `Diocese.Clergy` to pastors (`Diocese.Person` of roles 4, 6, 11, 12) by first + last name + birth date, then by e-mail; link unique matches; the rest show in the "Clergy Directory (Not Yet Linked)" tab.
5. **Parishes.** Match live `Diocese.ParishList` to `dbo.Parish` of the diocese by normalised name + city (+ zip); link unique matches; the rest show in "Not Yet Linked". For bulk completion, the tab exports the unlinked parishes into the existing Import Parish template prefilled with the legacy values plus one optional "Legacy Id" column; the user fills the missing required columns and imports; a row with a Legacy Id is linked and written back.
6. **Ad Hoc definitions** (if Q-R5 says copy) into `Diocese.CustomReport`.
7. **Announcements.** No copy: legacy notifications stay visible to schools until their end date; new ones are written by the new portal.

Each step is re-runnable (it only inserts missing links), prints counts (matched, ambiguous, unmatched) and changes nothing in `optionccom`. A rollback deletes the links of the diocese.

Because the new database started empty (D3) for most dioceses, steps 3 to 5 will match little at first: the "Not Yet Linked" tabs and the prefilled imports are the normal way legacy records enter the new portal.

## 6. Open questions for checkpoint 2

| # | Question | Proposed default |
|---|---|---|
| Q-M1 | Meaning of new `dbo.Diocese.Category` against old `DioceseCategory` (1 / 2 on the login list); sync it? | not synced |
| Q-M2 | Is the legacy parish "Internal ID" (`ParishList.ParishID`) the same thing as the new parish `Code`? | **Decided 2026-11-18: no**; Internal ID is its own extension field |
| Q-M3 | Do the legacy deaneries (`Diocese.Vicariates`, 197 parishes use `DeaneryID`) correspond to new vicariates? | yes, link by name |
| Q-M4 | Legacy clergy prefix and suffix lists against the new prefix list: map by name, add the missing ones? | map by name; missing ones in the extension |
| Q-M5 | School-group membership is by legacy `SiteLoginID`: may a new user who has no legacy login be a school-group member (needs a legacy `Access.SiteLogins` row created for them)? | yes, the sync writer creates the site login row without a password |
| Q-M6 | PD Certification Periods only for dioceses 176 and 177 today: keep that limit as a setting? | a per-diocese setting |
| Q-A2 | Keep "Login to School" (impersonation of a school administrator)? | **Decided 2026-11-18: yes**, with the server checks, expiry and audit of 2.3 |
| Q-A3 | Does OptionC still issue `/auto-login` tokens for diocese users (`Access.InsertLoginTransfer`)? | yes; accept them with expiry |
| Q-R1 | Which of the 41 reports are used (Brooklyn, Philadelphia and diocese-24 reports in particular)? | owner's list before the report phase |
| Q-R2 | School Archive (23 sheets over 48M to 88M rows): keep as a background export? | yes |
| Q-R3 | The 8 external report-server reports and the training sign-in sheets: rebuild, link, or drop? | rebuild the sign-in sheet; others per Q-R1 |
| Q-R4 | Student search "update diocese user id" was never implemented: build it? | no, unless asked |
| Q-R5 | Copy the 64 live Ad Hoc definitions into Custom Reports? | copy |
| Q-L1 | Accept "accessed in place" (rule 4) for school-shared old-only features instead of copying them into the new database? | **Decided 2026-11-18: yes** |
