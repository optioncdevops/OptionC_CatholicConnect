# Acutis Portal migration (legacy CHMS -> Catholic Connect)

The migration of the old **Acutis portal** (`D:\Project\OptionC_CHMS`: app `Frontend/optionc-acutis` + the `Areas/Acutis` controllers of `Backend/OptionC_CHMS`) into the **ParishAcutis** service of this repository (`Source/Backend/src/Services/ParishAcutis`, `Source/Frontend/parish-acutis`, schema `ParishAcutis` and shared `dbo` objects in `Source/Database/2.Script`, database `optionccom_parish`). The old application defines **what** must work; the skills in `.claude/skills` (above all `legacy-migration`) and the existing code define **how** it is built. The Diocese migration (`Doc/Migration/DiocesePortal`) is the worked example this one follows.

The phase plan, the logs, the summaries and the test files are in `.claude/phases/ParishAcutis/` (start with `PHASES.md`).

| Document | What it holds |
|---|---|
| this file | sources, decisions, legacy facts that shape the design, phases, environment, risks |
| [`MAPPING.md`](MAPPING.md) | the checklist: every old page and API -> old database object -> new page -> new API -> new database object, with phase, status and notes |
| [`Inventory/`](Inventory) | the legacy analysis: A authentication, users, rights, shell; B diocese, parish, data acquisition; C liturgy calendar and the shared shell |
| `.claude/phases/ParishAcutis/` | `PHASES.md` (plan and status board) and one folder per phase with `PHASE.md`, `LOG.md`, `SUMMARY.md`, `TEST.md` |

## 1. What the Acutis portal is

The back office of the platform owner: the **Acutis administrators** (5 accounts in the legacy database) create and maintain the dioceses and the parishes of every diocese, their administrator accounts, the shared support lists (roles, countries, states), the menu rights of the Diocese and Parish portals, and the liturgy reading calendar. The analysis counts 14 calls in the authentication, users and rights group (A), 17 in the diocese, parish and data acquisition group (B) and 14 in the liturgy and common group (C); three of them are listed in two groups (the sign-in-as call and the country and state lists), and several are dead code (see `MAPPING.md`).

## 2. Sources analysed (2026-11-09)

| Source | How it was analysed |
|---|---|
| Old frontend `optionc-acutis` (React 18, Redux, 346 files, 8,330 lines in pages and Redux) | every page, Redux file, hook and shell file read; every `"/Controller/Action"` call traced |
| Old backend `OptionC_CHMS` | the six Acutis controllers and the liturgy and common controllers traced controller -> service -> repository -> procedure |
| Old database `optionccom_chms` | read only (`OBJECT_DEFINITION`, columns, indexes, row counts): the definitions of the procedures, the tables they use and their volumes |
| New database `optionccom_parish` (development server) | already holds the shared tables of the Diocese migration (scripts 001 to 018); the connection string is in the ParishAcutis API user-secrets, never in a file |

## 3. Decisions (defaults taken; change on request)

The owner has not answered the open questions of the inventories. The defaults below follow the recommendations of the inventories and the decisions D1 to D11 of the Diocese migration. Each is a default **taken**, not a confirmed decision.

| # | Topic | Decision | Source |
|---|---|---|---|
| D-A1 | Identity store | **Revised 2026-11-11 by the owner:** Acutis users are kept in their own table `ParishAcutis.UserDetails` (sign-in and profile columns in one row, password encrypted in SQL as D7, e-mail unique among Acutis users only), script `2.Script/051_ParishAcutis_UserDetails_Role.sql`. Until then they were rows of the shared `dbo.UserDetails` with the flag `HasAcutisPortalAccess` plus `ParishAcutis.UserProfile`; script 051 moved them with new ids. Start empty (D3): the first administrator is created by `1.GoLiveScript/002_ParishAcutis_FirstAdministrator.sql` | A D-A1; owner decision |
| D-A2 | Acutis roles | **Revised 2026-11-11 by the owner:** kept in their own table `ParishAcutis.Role`, seeded **1 Acutis Admin, 2 Member Service, 3 Developer PM, 4 Developer, 5 Clerical** (script 051; the ids no longer clash because the table is separate). Until then they were `dbo.Role` 36 to 40 with role type 4, which script 051 removed | A D-A2; owner decision |
| D-A3 | Acutis menu rights | `ParishAcutis.ModuleFeature` (9 rows) and `ParishAcutis.ModuleRight` (role x feature, 0 Deny / 1 Read-Write / 2 Read Only, enforced on the server like D9); only the Acutis Admin role has rights until the User Rights page grants more | A D-A3, D9 |
| D-A4 | User Rights page | Phase 5 edits the rights of the **Acutis** and **Diocese** portals (`ParishAcutis.ModuleRight`, `Diocese.ModuleRight`). The Parish portal's rights table does not exist yet (the Parish service is a skeleton): that part is Blocked until it does | A D-A4 |
| D-A5 | Token issuer | The ParishAcutis service issues the JWT of Acutis users with the shared `JWTSetting` (as Diocese D1); claims UserId, UserName, Email, FirstName, LastName, RoleId; no diocese claim | A D-A5 |
| D-A6 | Forgot / reset password | One-time, hashed, expiring token stored server-side; never returned in a response; one neutral message; mail stays off until the owner gives SMTP values. BUILT 2026-11-13 (phase 9, script 075): the flow is complete, only the delivery waits for the SMTP values | A D-A6 |
| D-A7 | Sign-in-as of a diocese or parish administrator (`acutis.LoginTransfer`) | BUILT 2026-11-13 (phase 9, script 076): an audited, role-checked (Read/Write on Diocese or Parish), single-use, 2-minute transfer in `dbo.LoginTransfer`, never an anonymous GUID; consumed by the Diocese and Parish APIs | A D-A7, B DEC-11 |
| D-A8 | Dashboard | A simple landing page (the legacy page is an empty `<h3>`) | A D-A8 |
| D-A9 | Profile | The own profile read-only with change password (own account only); the unused `/Profile/*` calls are dropped | A D-A9 |
| D-A10 | User photo and logos | Kept; stored under the service `Doc_BasePath` with a server-chosen name, type and size validated on the server, served through an authorised endpoint; no legacy files copied | A D-A10, B DEC-15 |
| D-A11 | User form rules | Mobile and Work Phone required, Middle Name and Home Phone optional; zip rule by country, state required only when the country has states | A D-A11 |
| D-A12 | Delete | Soft delete with guards: not yourself, not the last active Acutis Admin | A D-A12 |
| D-B1 | Cross-diocese procedures | In schema `ParishAcutis` (`usp_Diocese_Manage`, `usp_Parish_Manage`, `usp_SupportData_Manage`), writing the shared `dbo` tables; a diocese is created in one transaction with its administrator, its `Diocese.DioceseSetting` and its default `Diocese.ModuleRight` matrix | B DEC-2, DEC-3 |
| D-B2 | Deleting a diocese or parish | Refused while it still has parishes, mission parishes, clergy or users; only the record and its administrator are soft-deleted, never "all users" | B DEC-12 |
| D-B3 | EDV access import and the EDV / SSO triggers | Deferred (D4), recorded as Blocked | B DEC-8 |
| D-B4 | Users grids of a diocese or parish | Read-only, server-paged, searchable, **no password column** | B DEC-10 |
| D-B5 | Data Acquisition | Four nodes kept (Diocese Role, Parish Role, Country, State) over `dbo.Role`, `dbo.Country`, `dbo.State`; system rows read-only; in-use check on the server. Since 2026-12-02 a page-only "Acutis Role" tab comes first and edits the Acutis roles through the Role API (`.claude/architecture/ParishAcutis/pages.md`); the four SupportData nodes are unchanged | B DEC-14 |
| D-B6 | Code settings of a new diocese and parish (**proposed 2026-11-12, not confirmed by the owner; nothing changed**) | The audit found that the legacy create procedures also wrote the code settings: for a diocese `IsManual = 1` (codes are typed by hand, which is what the new `Diocese.DioceseSetting.IsAutoCode = 0` default already does) and four prefixes derived from an abbreviation of the diocese name by the scalar function `dbo.GetAbbreviation` (`{Abbrev}/PAR/`, `/MPAR/`, `/VIC/`, `/STA/`), and for a parish nine code formats (`{Abbrev}/FC/` ...) and six `ImportSettings` rows. The abbreviation algorithm is not available (a function with a loop that is not in the repository), the prefixes matter only when automatic codes are switched on, and the new `Parish.ParishSetting` means: no row = automatic codes, no prefix. Options: (a) keep as built: codes typed by hand, a diocese and a parish set their own prefixes in their portals (recommended: no wrong generated code); (b) the owner states the abbreviation rule (for example the capitals of the name) and a later script seeds the settings on create. | audit 2026-11-12, B 3.2 / 3.5 |
| D-B7 | Users list of a parish (**decided in the audit, 2026-11-12**) | The legacy list showed only accounts with sign-in access. The new list keeps showing **every live account of the parish**, because `HasParishPortalAccess` is 0 until a parish screen grants it and the delete guard counts all of them: a filter would hide accounts that still block a delete. | audit 2026-11-12 |
| D-C1 | Liturgy table | `ParishAcutis.LiturgyReading` (one reading per date, filtered unique index); start empty (0 legacy rows) | C D-C1, D-C2 |
| D-C2 | Liturgy form | Future dates allowed, Title not limited to letters, multi-line text kept; mandatory set Date, Title, First Reading, Alleluia, Gospel | C D-C6 to D-C8 |
| D-C3 | Saint of the day | Deferred (the data is in another database edited by another application) | C D-C3 |
| D-C4 | Excel import | Rebuilt as validate-then-commit on the shared XlsxForge helper (D11); template generated in memory. Phase 7 | C D-C4, D-C5 |
| D-C5 | Shell | Keep dark mode, collapsible sidebar, the menu from the API, profile menu; drop RTL, skins, semi-dark, monochrome, width, navbar and footer types, the customizer | C D-C12 |
| D-D1 | Organizations from Donor (**owner decision 2026-11-26, confirmed; revised the same day by D-D6**) | The Organization and Organization Access Rights features of the Donor SuperAdmin are built in this portal ("CHMS"). The data stays in `optionccom_ed` (`dbo.Organizations`), reached through the API's second connection `ConnectionStrings:EdConnString`; the procedure is `ParishAcutis.usp_Organization_Manage` in `optionccom_ed` (`Source/Database/Optionccom_ed/062`, version 2 in `063`, version 3 in `064`). Steps: second connection, list and read, add / edit / access rights (all three done); the CHMS logo (step 4) was dropped (D-D2) and the Donor clean-up (step 5) not done (D-D6), both revised later the same day by D-D8 to D-D10 (logo built, CFR Sync built, Donor menu entries hidden). Phase 11 | owner, 2026-11-26 |
| D-D2 | Organization logo (**owner decision 2026-11-26, revised the same day: option 1; replaced later the same day by D-D8**) | **CHMS has no logo.** The logo stays in Donor exactly as today: Donor's folder, `dbo.Organizations.Logo`, uploaded on Donor's SuperAdmin form, shown on Donor's Subscribe page. The first plan (a CHMS logo in its own `Doc_BasePath` `Organizations/Logos`, a table `ParishAcutis.OrganizationLogo`, step 4) is dropped | owner, 2026-11-26 |
| D-D6 | Donor keeps its organisation screens (**owner decision 2026-11-26, confirmed; partly replaced later the same day by D-D9 and D-D10**) | Step 5 (Donor clean-up) is not done: Donor keeps its Organization screens, CFR Sync and the MattMoney organisation registration under the SuperAdmin role; SuperAdmin is not retired. Both CHMS and Donor can add and edit organisations. Answers D-D4 | owner, 2026-11-26 |
| D-D7 | "Created by" of an organisation save (**owner decision 2026-11-26, confirmed**) | -1, as the legacy ("EDV Super Admin"): the first Admin's `dbo.UserDetails.CreatedBy` and a Donor membership's `Donor.Ref_DonorDetails.Createdby` that CHMS adds are -1, not the Acutis user id (script `Optionccom_ed/064`). The legacy stored -1 on all 66 organisation Admins and all 56 memberships with InvitedBy -1; Donor shows "EDV Super Admin" (Subscribe page history) and "EVD Super Admin" (My History) for -1 and "-" for any other value | owner, 2026-11-26 |
| D-D3 | Auto-login to Donor and Event (**owner decision 2026-11-26, confirmed**) | Nothing is built: every product is entered through the CFR app hub, as every other product ("do what everyone does"). No sign-in-as hand-over (as D-A7 for Diocese and Parish) is made for Donor or Event | owner, 2026-11-26 |
| D-D5 | Organization Rights menu title (**owner decision 2026-11-26, confirmed**) | The Acutis menu entry of the Organization Access Rights page (menu feature 15, `/organization-access-rights`, script `2.Script/579`) is titled **"Organization Rights"**; each DMS Access / Event Access cell of the page shows only the toggle, the column header names it | owner, 2026-11-26 |
| D-D4 | Pending owner answers (**answered 2026-11-26 by D-D6**) | The CFR Sync tab and the MattMoney organisation registration (SuperAdmin-only in Donor today; may stay in Donor under Admin); the fate of the SuperAdmin dashboard and of the Default Survey editor. Answer: all stay in Donor under SuperAdmin, which is not retired (the CFR Sync tab later revised by D-D9) | owner, 2026-11-26 |
| D-D8 | Organization logo in CHMS (**owner decision 2026-11-26, later the same day; replaces D-D2**) | The organisation logo is uploaded in CHMS (ParishAcutis) and saved in ParishAcutis's own file folder (`Doc_BasePath` `Organizations/Logos`); Donor shows it on its Subscribe page. Built without a script (D-D11): the file name in the existing `dbo.Organizations.Logo`, the column Donor's own logo uses; Donor shows its own file first and the CHMS logo only when the file is not in Donor's folder; the last upload in either app wins | owner, 2026-11-26 |
| D-D9 | CFR Sync in CHMS (**owner decision 2026-11-26, later the same day**) | The CFR Sync of the Donor / Event organisations is brought into CHMS: the CFR Sync tab of Edit Organization, over the EDCommon CFR sync of Event and Donor. The MattMoney organisation registration stays in Donor | owner, 2026-11-26 |
| D-D10 | Donor menu entries hidden (**owner decision 2026-11-26, later the same day**) | The Donor SuperAdmin menu entries "Organization Access Rights" (row 104) and "Organizations" (row 109) are hidden in Donor, menu only (since D-D11 by the Donor API, not by a script; the `Donor.Menu_List` rows stay); Donor's pages and API stay | owner, 2026-11-26 |
| D-D11 | "Do it without the scripts" (**owner decision 2026-11-26, later the same day**) | No new table and no script for D-D8 and D-D10: the scripts `Optionccom_ed/065` to `067` written first were removed and undone on the development database (never on another environment; the next free `Optionccom_ed` number is 065 again) | owner, 2026-11-26 |
| D-D12 | Payment settings in CHMS (**owner decision 2026-12-01**) | The MattMoney payment settings of a Donor / Event organisation (MattMoney Organization Id, Organization Key, Application Key, Accept Credit Cards, Accept eCheck) move from Donor's Admin "Payment Settings" page to a **Payment Settings tab of Edit Organization** in CHMS (between Organization Details and CFR Sync; `OrganizationPayment/GetOrganizationPayment`, `SaveOrganizationPayment`, feature 14). Stored in the common `dbo.OrganizationPayment` / `dbo.usp_OrganizationPayment_Manage` of `optionccom_ed` (script `Optionccom_ed/071`, which copied and dropped `Donor.PaymentOrganization` and `Donor.usp_PaymentProvider_Manage`); Donor only reads the keys; Event switches to them later. `MattMoney:OrgKeyEncryptionKey` must be the same value in the ParishAcutis and Donor APIs. Replaces the "MattMoney organisation set-up stays in Donor" part of D-D6 / D-D9 | owner, 2026-12-01 |

## 4. Legacy facts that shape the design

- **Security.** No Acutis endpoint has `[Authorize]`: anyone can create an administrator, change any password, read every user's password (the grids return decrypted passwords) or mint a sign-in token for any diocese or parish user. Passwords are reversibly encrypted in SQL. The JWT is signed with a key its own API never validates. None of this is carried over (D7 to D9).
- **User Rights** edits the rights of the Diocese and Parish portals, **not** the Acutis menu; three of the five Acutis users have a role with no rights and see an empty menu.
- **Broken in the legacy system** (each one is in `MAPPING.md` with its decision): the user form ignores the Status radio on create; an edit overwrites unrelated columns with NULL; delete always reports success; the parish update ignores the state and the registration switch; the liturgy edit never loads a record and the add form blocks future dates; the Excel import always answers "Failed" and has no steps 3 and 4; the data acquisition `IsDefault` is true for every row.
- **Volumes are tiny:** 5 users, 12 dioceses, 67 parishes, 21 roles, 233 countries, 0 liturgy rows. Lists are still server-paged by rule (backend 0.28, frontend F-14).

## 5. Phases (the real status board is `.claude/phases/ParishAcutis/PHASES.md`)

| Phase | Content |
|---|---|
| 0 | Foundation: Acutis roles and menu rights, sign-in with JWT, session, change password API, server-side access check, app wired to the API, landing page |
| 1 | User administration: user list, add, edit, delete, role list, profile and change-password page, country and state lookups |
| 2 | Data Acquisition: roles, countries, states |
| 3 | Diocese management: list, add / edit with administrator, delete, closed state, users of a diocese |
| 4 | Parish management: list, add / edit with administrator, delete, users of a parish |
| 5 | User Rights: Acutis and Diocese portal rights (Parish portal rights Blocked) |
| 6 | Liturgy Calendar: calendar view, grid, add / edit, delete |
| 7 | Liturgy import, forgot / reset password, deferred integrations (saint of the day, EDV import, sign-in-as, SSO) |
| 11 | Organizations from Donor (D-D1 to D-D12): list and read built (2026-11-26); add / edit and access rights built (2026-11-26, step 3: pages `/add-organization`, `/edit-organization`, `/organization-access-rights` "Organization Rights"; not yet clicked through by the owner); "created by" -1 (`Optionccom_ed/064`); first no CHMS logo and no Donor clean-up, then (later owner decisions) the logo upload in CHMS, the CFR Sync tab in CHMS and the two Donor menu entries hidden (without scripts, D-D11: the logo in `dbo.Organizations.Logo`, the menu filtered by the Donor API); the MattMoney organisation registration stays in Donor; since 2026-12-01 (D-D12) the MattMoney payment settings are the Payment Settings tab of Edit Organization (built and tested, `e2e-phase11-payment.ps1` 13 / 13). Remaining: the review's open items (`.claude/phases/ParishAcutis/phase-11-organizations/PHASE.md` section 6), the owner's click-through, a normal full test run, close |

## 6. Development environment

- Database `optionccom_parish`; the connection string is in the ParishAcutis API user-secrets (`dotnet user-secrets set "ConnectionStrings:ConnString" "<value>" --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API/CatholicConnect.ParishAcutis.API.csproj`), never in a committed file. Since 2026-11-26 the API also reads `optionccom_ed` through `ConnectionStrings:EdConnString` (set the same way; for the Organization features moving here from Donor, `.claude/architecture/ParishAcutis/backend.md` section 5).
- Apply scripts with `sqlcmd -C -I -b` (the `-I` flag turns QUOTED_IDENTIFIER on, which the filtered indexes need), the password from `SQLCMDPASSWORD`.
- First administrator: `1.GoLiveScript/002_ParishAcutis_FirstAdministrator.sql` (the values come from sqlcmd variables; the password from the environment variable `AdminPassword`, encrypted by the database with `dbo.usp_Password_Encrypt`).
- Run: the ParishAcutis API (5081) and the gateway (5080), then in `Source/Frontend/parish-acutis` set `VITE_DATA_SOURCE=api` (for example in `.env.development.local`) and `npm run dev` (5181).

## 7. Risks and open dependencies

1. **Parish portal rights table** does not exist (Parish service skeleton): the Parish half of the User Rights page is Blocked.
2. **Shared tables are shared with the Diocese service.** A column added for Acutis (for example the diocese administrator link, DEC-4) is a new numbered script that must not break the Diocese service; run its tests after each shared-table script.
3. **Mail is off** (`SMTPMailConfig:SendMailFlag = 0`): the password reset mail needs SMTP values from the environment.
4. **Audit log database** is unreachable with the committed default, so the audit tables are not created (the API logs a warning at startup); set `ConnectionStrings:AuditLogDB` in user-secrets to get them.
5. **No lockout or rate limit** on sign-in yet (the legacy has none either); recorded as an open item of phase 0.
6. **Owner confirmation.** The decisions of section 3 are defaults; the owner confirms or changes them.
