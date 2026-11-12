# Parish Portal migration (legacy CHMS -> Catholic Connect)

The migration of the old **Parish Portal** (`D:\Project\CHMS_SRC`, app `Frontend/optionc-parish` + `Backend/OptionC_CHMS`) into the Parish service of this repository (`Source/Backend/src/Services/Parish`, `Source/Frontend/parish`, schema `Parish` and shared `dbo` objects in `Source/Database/2.Script`). The old application defines **what** must work; the skills in `.claude/skills` and the existing code define **how** it is built. Rules: `.claude/skills/legacy-migration/SKILL.md`. Phase control files: `.claude/phases/Parish/`.

| Document | What it holds |
|---|---|
| this file | sources, decisions, legacy facts that shape the design, phases, risks, open questions |
| [`MAPPING.md`](MAPPING.md) | the migration checklist: every old page -> old API -> old database object -> new page -> new API -> new database object, with permission, status, build, test and notes |
| [`Inventory/`](Inventory) | the legacy analysis: `0_menu` (the 106 menu features and their access), `A` sign-in, shell, dashboard, administration, `B` church profile, people, institutes, `C` sacramental registers, `D` ministries and worship, `E` communication, facility, accounting, church health, `F` reports, print and export |

## 1. Sources analysed (started 2026-11-11)

| Source | How it was analysed |
|---|---|
| Old frontend `optionc-parish` (React 18, Redux, 804 files, about 99,000 lines of pages and Redux) | source read area by area; every `"/Controller/Action"` literal extracted (525 distinct path literals, about 450 real endpoints on about 60 controllers); 170 routes in `AppRouting.jsx` |
| REA (`https://github.com/morluto/rea`, `rea-agents analyze-javascript-application` on the `src` folder) | static analysis of 661 parsed files: 54 navigation targets, used to cross-check the routes and the menu (it confirmed the navigation targets `/commissions` and `/formcard`, which have no route). Its semantic graph was partial (the tool reached its own result budget), so the source extraction is the primary evidence. The backend was analysed from source: the compiled assemblies add nothing the source does not show |
| Old backend `OptionC_CHMS` (.NET 10, ADO.NET / Dapper over procedures) | controller -> service -> repository -> `StroredProc` constant -> procedure, per area |
| Old database `optionccom_chms` (the copy on the development server, **read only**; the connection comes from the Diocese API user-secrets and is never written to a file) | `OBJECT_DEFINITION` of the procedures, `sys.columns`, `sys.indexes`, `sys.foreign_keys`, `sys.triggers`, `sys.sql_expression_dependencies`, row counts. Size: schema `Parish` 89 tables and 270 procedures; `dbo` 94 tables, 109 procedures, 4 triggers; `Alerts` 21 tables, 55 procedures, 18 functions; `DynamicForm` 17 tables, 61 procedures; `Survey` 5 tables; `DataImport` 3 tables, 7 procedures |
| New database `optionccom_parish` (development server) | shared objects already there: `dbo.UserDetails`, `dbo.Role`, `dbo.UserRole`, `dbo.Parish`, `dbo.ParishClergy`, `dbo.Diocese`, `dbo.Vicariate`, `dbo.Country`, `dbo.State`, the password functions; **no object in the `Parish` schema**, 0 parishes, 2 users |

### Inventory state

| File | State |
|---|---|
| `Inventory/0_menu.md` | complete |
| `Inventory/A_auth_shell_dashboard_admin.md` | complete (27 routes, 78 controller actions, about 45 procedures) |
| `Inventory/B_profile_people_institutes.md` | complete (43 routes, 77 endpoints called, 97 procedures) |
| `Inventory/C_sacraments.md` | complete (31 routes, 68 controller actions, 65 procedures) |
| `Inventory/D_ministries_worship.md` | complete (48 routes, 112 controller actions, 50 procedures) |
| `Inventory/E_communication_facility_accounts_health.md` | complete (46 routes, 101 controller actions, 97 procedures, 60 tables) |
| `Inventory/F_reports_print_export.md` | complete (20 routes, 36 controller actions, 28 procedures, 19 RDLC files, the print / export matrix) |

`MAPPING.md` has a row for every legacy page, workflow and dead endpoint of the six inventories (sections 0 to 13). Phase 0, phase 1 and phase 2 rows are `Tested` (2026-11-11; 2.7 with the pastor history deferred).

## 2. Decisions

The decisions D1 to D11 of the Diocese migration (`Doc/Migration/DiocesePortal/README.md`) apply unchanged: shared master data in `dbo`, start empty, integrations deferred, `int IDENTITY` keys, audit columns, passwords encrypted in SQL Server, scope from the token, permissions enforced on the server, the standard routes, BSoft.XlsxForge for Excel. The decisions below are specific to the Parish Portal. "default taken" means the choice follows the skill's rules and can be changed on request; none of them is confirmed by the owner yet.

| # | Topic | Decision | By |
|---|---|---|---|
| P1 | Token issuing | The **Parish service issues the JWT** of parish users (`JwtTokenGenerator` in the Parish API, the same shared `JWTSetting` as every service), as the Diocese service does for diocese users (D1). The token carries `UserId`, `RoleId`, `DioceseId` and the new claim **`ParishId`** | default taken |
| P2 | Parish of a request | Always the `ParishId` claim of the token (`UserContextData.ParishId`, added to the shared user context); never a value sent by the browser. One parish per user, as in the legacy system (`UserDetails.ParishId`, no parish switch) | security fix / default taken |
| P3 | Who may sign in | An account that belongs to a parish and either is the parish's administrator (`dbo.Parish.AdminUserId`, created by the Diocese or Acutis portal) or has the new flag `dbo.UserDetails.HasParishPortalAccess` (the legacy `PortalAccess` "Allow Sign In Access" checkbox). No role filter, as in the legacy system: what a role can do is decided by its rights | default taken |
| P4 | Rights model | Legacy model kept: feature x role x parish, access 1 Read/Write, 2 Read Only, 0 Deny, same feature ids as the legacy `Parish.ModuleFeatures`. **A parish without its own row for a role and feature uses the default row** (`ParishId` NULL), so nothing has to be copied when a parish is created (the legacy copied about 600 rows per parish inside the diocese and Acutis procedures). The User Rights page writes parish rows (insert or update: the legacy page could only update rows that already existed) | optimisation |
| P5 | Default rights | Admin (1), Pastor (6) and Staff (7): Read/Write on every feature. Associate Pastor (11) and Assistant Pastor (12): the same, with Read Only on Programs, Budget and Forums (the legacy template). **Member (10), Religious Men (8) and Religious Women (9): no default right** (the legacy template gave them Read/Write on almost everything, the administration pages included); a parish administrator grants what they need on the User Rights page | security fix, **owner to confirm** |
| P6 | Server-side enforcement | `[Authorize]` on every controller and `[FeatureAccess(ParishFeature.X)]` on every feature action; the right is read fresh from the database on every request (GET needs Read Only or Read/Write, any other verb Read/Write). The legacy portal guarded one route in the browser and nothing on the server | security fix |
| P7 | Legacy security holes not reproduced | password-less sign-in through `TransferSSOToken`, the role chosen by the client, the anonymous `Profile/ChangeUserPasswordById`, anonymous controllers, user / role / parish ids from the request, clear-text passwords returned to the browser, files in the public `wwwroot`, the `ErrorLog` browser | security fix |
| P8 | Menu entries without a page | `priests` (35), `commissions` (41, already deleted), `formcard` (99), `revenue`, `expenses`, `budgets`, `transferring-money`, `accounting-report` (50 to 53, 55) have no route in the legacy app: not migrated as pages; their feature ids stay reserved | drop (dead) |
| P9 | Hand-over menu entries | Community Impact (22), Event (23), Volunteer (24), E-Forms (99), SSO sign-in, the Acutis auto-login and the product list of the profile menu are integrations: deferred (D4) | defer |
| P10 | Routes | Two-segment routes of the frontend standard (F-22): `/{feature}`, `/add-{feature}`, `/edit-{feature}`, the edit id in `location.state`. The legacy list route names are kept where they fit (`/families`, `/members`, `/baptism`, ...) | standard |
| P12 | Member record | A parishioner is a row of `Parish.Member` (profile, codes, family, photo, flags) keyed to the parish and the family; a sign-in account (`dbo.UserDetails`, role 10, `HasParishPortalAccess = 1`) exists only for a member given sign-in access, linked by `Parish.Member.UserId`. Other phases reference `Parish.Member.Id`. A member has no address of its own: the legacy overwrote every member's address with the family's on every family save, so the family address is the member's (Inventory B 6.1 question 1) | default taken |
| P13 | Family transfer | A family moves to another parish or mission parish **of the same diocese**, at once, logged in `Parish.FamilyTransfer` (from, to, date, pastor feedback); its members and their sign-in rows move with it; the codes keep the old prefix (as the legacy). A move to another diocese is deferred until the owner decides whether the receiving diocese must accept it (question 2) | default taken |
| P14 | Archive | `Parish.Member.IsArchived` replaces the legacy `IsDeleted = 2`: an archived member stays in the family and in the counts of the family, loses sign-in while archived (`dbo.UserDetails.IsActive = 0`), and is restored from Archived Users by a Read/Write role on feature 86. The head of a family cannot be archived (question 3) | default taken |
| P15 | Deletes | A family is deleted only when it has no live member (the legacy deleted every member's account with it); a member who is the head of a live family is not deleted; both are soft deletes, the member's sign-in row is deleted with it (question 4) | security fix / default taken |
| P16 | Sacrament summary | The free-text "sacraments received" of the member form (`dbo.MemberSacramentsDetails`) is kept as `Parish.MemberSacrament`, one row per member, separate from the sacramental registers of phase 5 (question 5) | default taken |
| P17 | Member roles and passwords | A member is role 10 only (the Staff role offered by the legacy member form is dropped: staff are made on the Staff page, phase 4); a staff user types the member's sign-in password (consistent with the 2026-11-10 password decision); the password is never returned, and an empty password on an edit keeps the current one (questions 8, 9) | default taken |
| P18 | Bulk edit | The bulk editor changes only the fields filled (home phone, mission parish, status, mailing city / state / zip / country, or copies the physical address to the mailing one); it never empties the mailing address (the legacy defect); a status change cascades to the members and their sign-in rows both ways (question 10) | fix |
| P19 | Family and member codes | Generated from `Parish.ParishSetting` (`IsAutomaticCode`, `FamilyCodePrefix`, `MemberCodePrefix`) and a counter per parish and kind (`Parish.CodeCounter`, like `Diocese.CodeCounter`), never from a count; unique among the live rows of the parish; typed when the parish types its ids | fix |
| P20 | Base community of a family | Deferred to the ministries phase (7): the column arrives with the `Parish.BaseCommunity` table; the family form has no Base Community select until then | defer |
| P11 | Liturgy calendar | The readings are owned by the ParishAcutis service (`ParishAcutis.LiturgyReading`); the Parish portal shows them and adds only what the legacy parish pages write themselves (to be settled with inventory D) | default taken |

## 3. Legacy facts that shape the design

- **Menu and rights are data.** 106 features in `Parish.ModuleFeatures`, 18,664 rights rows in `Parish.ModuleRights` over 30 parish ids; only the roles 1, 6, 7, 8, 9, 10, 11 and 12 hold rights. Almost every right is Read/Write. Details: `Inventory/0_menu.md`.
- **Security.** Of the controllers of the sign-in and administration area only three carry `[Authorize]`; rights, roles, settings, dashboard, notifications and registration approval are anonymous, and every user, role and parish id comes from the request. Sign-in accepts a user id in `TransferSSOToken` in place of a password and any role the client asks for; `Profile/ChangeUserPasswordById` sets any user's password without a token. Details: `Inventory/A`, sections 0.5 and 1.
- **One user table.** Parishioners, staff, priests and religious are rows of `dbo.UserDetails` (shared with the Diocese portal); the parish of a user is one column. The new `dbo.UserDetails` is reused and extended, never duplicated (risk 2 of the Diocese migration).
- **Hidden integrations.** Triggers on `dbo.UserDetails` copy users to the EDV and SSO databases; the dashboard reads the saint of the day from another database and the gospel from a public feed; EDV, eForms and SSO hand-overs are menu entries. All deferred.
- **Lists** are loaded whole and paged in the browser; several procedures use dynamic SQL, cursors, `WHILE` loops and `SELECT *`. The new lists page, sort and search in SQL.

## 4. Phases

One phase at a time (skill section 4). The order follows the dependencies: every later controller needs the token and the right check of phase 0; people need the parish profile and the lookups; registers, ministries, communication and reports need people.

| Phase | Content | Legacy menu features | State |
|---|---|---|---|
| 0 | Foundation: parish sign-in with JWT, session, role switch, change password, features and rights, server-side permission check, `ParishId` in the user context, the app's sign-in, sidebar and route guard | 1 (shell only) | built and tested through the API on 2026-11-11 (scripts 053 to 055, 4 endpoints, e2e 37 / 37 direct and through the gateway); the owner's click-through is open: `.claude/phases/Parish/PHASES.md` |
| 1 | Administration: User Rights, Data Acquisition (support lists, parish roles), General Settings (code prefixes, registration link, banners), My Profile | 16, 65, 66 | built and tested through the API on 2026-11-11 (scripts 056 to 060, 20 endpoints, `e2e-phase1.ps1` 85 / 85 direct and through the gateway, the four `parish` app modules); the owner's click-through is open: `.claude/phases/Parish/phase-1-administration/TEST.md` |
| 2 | Church profile: Diocese and Vicariate (read), Parish profile and edit, Mission Parishes, Our Pastors | 31, 32, 33, 34, 101 | built and tested through the API on 2026-11-11 (scripts 061 and 062, 13 endpoints, `e2e-phase2.ps1` 43 / 43 direct and through the gateway, the four `parish` app modules `church-profile`, `parish-profile`, `mission-parishes`, `our-pastors`; the prototype `modules/parishes` removed); the owner's click-through is open: `.claude/phases/Parish/phase-2-church-profile/TEST.md`; the pastor history is deferred (no priest history table) |
| 3 | People: Families, Members (add, edit, history, notes, tags, archive), bulk edit | 5, 6, 86 | Not Started |
| 4 | People and institutes: Staff, Religious Men, Religious Women, Seminarians, Institutes, Institutions; family, member and staff imports | 7, 36, 37, 105, 38, 100 | Not Started |
| 5 | Sacramental registers: Baptism, Holy Eucharist, Confirmation, Matrimony, Anointing of the Sick, Bereavement and Funerals, their imports and certificates | 9 to 15 | Not Started |
| 6 | Requests and registration: sacrament requests, New Registrations, public online registration, notifications | 3 | Not Started |
| 7 | Ministries: Council, Associations and process tracking, Communities, Base Community, Groups, Programs, Activities, Minutes of Meeting | 40, 42, 43, 44, 102, 106, 98 | Not Started |
| 8 | Worship and scheduling: Mass Schedule, Liturgy Calendar, Mass Requests, Daily Reading, Song Library, Worship Services, Templates, Teams and Roles, Rehearsals | 57 to 63, 89, 92, 93 | Not Started |
| 9 | Communication: Announcements, Pastor Message, Newsletters, Connect Cards, Blogs, Forums, Alerts | 18 to 21, 91, 109, 110 | Not Started |
| 10 | Facility management: Buildings and Rooms, Assets, Request Form, Maintenance | 26 to 29 | Not Started |
| 11 | Accounting: Accounts, Categories, Funds, Register Transaction, Transaction Summary, Saved Payees, Budget | 46 to 49, 54, 85, 108 | Not Started |
| 12 | Church health: Survey, Survey Form, Audit Report | 87, 88, 90 | Not Started |
| 13 | Dashboard and reports: dashboard, general reports, sacramental reports, custom reports, mailing labels, print and export | 1, 70 to 77, 79 to 83, 95, 96, 97 | Not Started |
| later | Integrations (P9): SSO, EDV, eForms, Acutis hand-over, saint of the day, gospel feed | 22, 23, 24, 99 | Deferred |

## 5. Development environment

- Database: `optionccom_parish` on the development server; the connection string is in the user-secrets of the Parish API project (`ConnectionStrings:ConnString`), never in a committed file.
- Run: the Parish API (5084) and the gateway (5080), then `npm run dev` in `Source/Frontend/parish` (5184).
- The legacy copy `optionccom_chms` on the same server is used for old-versus-new comparisons, read only.

## 6. Risks and open questions for the owner

1. **Default rights of Member, Religious Men and Religious Women (P5).** The legacy gave them Read/Write on almost every page. The new default gives them nothing until the parish administrator grants it. Confirm, or name the pages they should get.
2. **Parish roles.** Legacy custom roles belong to one parish (`dbo.Roles.ParishId`). The shared `dbo.Role` has a `DioceseId` only; phase 1 adds a `ParishId` column unless parish roles should live in the `Parish` schema.
3. **Pastor rights.** The legacy User Rights page hides the Pastor role, so a pastor's rights can never be changed. Default taken: the Pastor role is editable like any other, except that the User Rights page itself cannot be denied to Admin.
4. **Passwords of approved online registrations.** The legacy mails a generated password in clear text. Default proposed for phase 6: the administrator sets the password, no mail, until SMTP values exist (mail is off).
5. **Sacramental registers are shared.** The Diocese portal's sacramental reports wait for these tables (Diocese risk 1); the table design of phase 5 serves both portals.
6. **Size.** About 450 endpoints and 170 routes: the migration runs over many phases; each phase closes only when its gates hold (skill section 6).
7. **PDF output.** Certificates and several reports are RDLC / PDF in the legacy system; the new platform has no PDF decision yet (inventory F lists every PDF output). To be decided before phase 5 certificates.
8. **Mail and alerts.** Mail is off (`SMTPMailConfig:SendMailFlag = 0`); the alert system (e-mail, SMS, voice) posts to a third-party partner service with a license hard-coded in the legacy code and starts console executables from the web request: keep that provider (license in user-secrets, an adapter) or choose another before phase 9 alerts can be sent (Inventory E Q1).
9. **Accounting (phase 11)** is an unfinished prototype in the legacy (empty tables, hidden menu, stubs): drop it or rebuild the working subset (Inventory E Q6).
10. **Announcements are shared with the Diocese portal** (`Diocese.Announcements`): the new table is designed with the Diocese service (Inventory E Q3).
11. **Custom report engine (phase 13).** The legacy builds the report SQL with `sp_executesql` from a column catalogue; the proposal is one static procedure per report type returning every catalogue column, the chosen columns projected by the API and the Excel writer (Inventory F R1).
12. **Export of a server-bound list.** The legacy exports all filtered rows from the browser; with server paging the choice is "current page" for ordinary lists and a server export action for reports (Inventory F R3).
