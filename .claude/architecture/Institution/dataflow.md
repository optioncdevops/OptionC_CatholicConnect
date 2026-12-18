# Institution Service - Data flow

> **Scope:** the DATA FLOW of the Institution portal: the account of one institution (a school, hospital, orphanage, retreat house ...) that is registered by its OWNER (a Diocese, a Parish, a Congregation or an independent Catholic body) and then keeps its own profile, staff, documents, job roles and compliance records. API port **5091**, gateway `/institution`, app `Source/Frontend/institution`, dev port **5191**. Written 2026-12-17 from the code (frontend modules, `Source/Backend/src/Services/Institution`, DPCommon institution services, `Source/Database/2.Script`). The structure, endpoints, tables and pages as such are in `backend.md`, `endpoints.md`, `objects.md`, `pages.md`, `frontend.md` next to this file; the owner side is `../Diocese/dataflow.md` (F25).
>
> **WARNING, state of the scripts (unverified against a database):** the notes mark the Institution scripts (619 to 626 and 796 to 847) as written but NOT applied to any shared database. This pass read the script text only; no database was queried. A step below that says "the procedure does X" is what the script says.

## 1. How to read this note

**Legend.** `Page` = menu title and route of the Institution app. `->` = one step of the data. `[W]` = the one write page of an entity. `[R]` = a read-only reflection. `SNNN` = script `Source/Database/2.Script/NNN_*.sql` (the latest definition is named). `ActionId n` = `@ActionId` of the procedure. `I{n}` = a flow chain of section 4. "unverified" = not proven in this pass.

### 1.1 The path of every request

| Step | What happens | Proof |
|---|---|---|
| 1 | Page (`src/modules/*/pages`) -> hook (`hooks/use*.ts`, TanStack Query) -> service (`services/*.ts`, `apiPath('institution', '{Controller}', '{Action}')`) -> shared `httpClient` | `Source/Frontend/institution/src/modules` |
| 2 | Gateway `/institution/api/v1/{Controller}/{Action}` -> Institution API (5091) | Gateway `appsettings*.json` (institution upstream 5091) |
| 3 | Bearer token of audience `CatholicConnect.Clients.Institution` (claims `UserId`, `InstitutionId`, `PortalRole`; NO `RoleId`, NO `DioceseId`). The institution is ALWAYS `UserContextData.InstitutionId`; no action takes an institution id from the client | Institution `Security/JwtTokenGenerator.cs`, `UserContextData` |
| 4 | `[FeatureAccess(InstitutionFeature.X)]` + the global filter re-read the account's right on EVERY call from the PORTAL ROLE defaults (`Institution.ModuleRight`, role 1 Institution Admin = Read/Write on all, role 2 Staff = Read Only on the pages 1 to 4 and 6) and the per-user grants `Institution.UserModuleAccess`; the BETTER of the two wins (S818 rule); GET needs Read Only or Read/Write, other verbs Read/Write | `backend.md` section 3; S818, S828 |
| 5 | FluentValidation -> Controller (one return line) -> Service (only try/catch) -> Repository (Dapper) -> procedure (`Institution.usp_*` or the shared `dbo.usp_Institution*`) | |
| 6 | The answer's `statusMessage` is shown unchanged as a toast with the page title (F-11) | `CLAUDE.md` |

**Choice token.** A person with more than one live institution (one e-mail = one account, several `Institution.InstitutionUser` rows) signs in and receives a choice token (`InstitutionId` 0) that only `GetInstitutions` and `SelectInstitution` accept; `SelectInstitution` swaps it for the normal token (`/select-institution` page).

**Freshness.** `queryClient`: `staleTime` 30 s, `refetchOnWindowFocus` false. The hooks of this app invalidate their OWN module keys only (staff, documents, jobRoles, profile): a staff save does not refresh the dashboard cards, the Compliance Renewals list or the sidebar until the 30 s passes and the page is reopened. The sidebar menu is read once at sign-in (stored in the session store); an Access change (I7) therefore reaches the menu at the next sign-in, the server enforces it on the next request.

### 1.2 Menu of the portal (`Institution.ModuleFeature`, S817 / S840)

| Id | Menu title | Route | Role default | Note |
|---|---|---|---|---|
| 1 | Dashboard | `/` | both roles | counts of I12 |
| 9 | Institution (header) | | | |
| 2 | Institution Profile | `/institution-profile` | Admin writes, Staff reads | `Institution/GetInstitutionProfile`, `UpdateInstitutionProfile` |
| 3 | Staff | `/staff`, `/add-staff`, `/edit-staff`, `/view-staff` | Admin writes, Staff reads | `InstitutionStaff/*` |
| 4 | Documents | `/documents` | Admin writes, Staff reads | `InstitutionDocument/*` |
| 5 | Job Roles | `/job-roles` | Admin only | `InstitutionJobRole/*` |
| 6 | Compliance Renewals | `/compliance-renewals` | Admin writes, Staff reads | `ComplianceRenewal/*` (S845 / S846) |
| 11 | Safe Environment | none (tab of Staff Details) | grantable only | `StaffSafeEnvironment/*` |
| 12 | Licences And Certifications | none (tab of Staff Details) | grantable only | `StaffCredential/*` |
| 10 | My Account (header) | | | |
| 7 | My Profile | `/profile` | everyone | the signed-in person's own login data |
| 8 | Change Password | `/change-password` | everyone | |
Public pages (no token): `/login`, `/select-institution`, `/set-password?token`, `/forgot-password`, `/reset-password?token`, and the CFR launch `/sso/authorization`.

### 1.3 Latest definition of each procedure

| Procedure | Latest script | ActionIds / purpose |
|---|---|---|
| `dbo.usp_Institution_Manage` | `823_dbo_Institution_Manage_PortalLogins.sql` (v3) | 1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options, 7 similar names, 8 close, 9 reopen, 10 admin list; the OWNER side |
| owner scope rule | `796` / `797` | Diocese writes kinds 1 and 4, Parish kind 2, Congregation kind 3 |
| `dbo.usp_InstitutionProfile_Manage` (Institution portal side) | `824_*Profile*.sql` | the institution edits address, phone, e-mail, website, motto, vision, mission, logo only |
| `dbo.usp_InstitutionStaff_Manage` | `827_*Staff*.sql` | 1 insert, 2 update (role-change history by PersonKey), 3 delete, 4 get, 5 list, 6 end, 7 sign-in on, 8 sign-in off, 9 Admin flag, 10 person search |
| staff access | `828_*StaffAccess*.sql` | grants on `Institution.UserModuleAccess`, Admin only |
| dashboard | `830_*Dashboard*.sql` | CurrentStaff, SignInStaff, Documents, DocumentsExpiring, JobRoles |
| `dbo.usp_InstitutionReport_Get` | `831_*InstitutionReport*.sql` | owner report, 1 list, 2 summary |
| `dbo.usp_InstitutionCompliance_Get` | `847_*` | owner compliance counts only |
| Safe Environment, Credentials, Recognition, Exit, Renewal, Reminder job | `838` to `846` | I10, I11 |
| invitation | `822` (`Institution.usp_Invitation_Manage`) | invite, revoke, replace Admin, set password |
| authentication | `Institution.usp_Authentication_*` | sign-in, select institution |

## 2. Core entities and who owns them

| Entity | Tables | The ONE write page (menu, route) | Procedure | Reflected on (read only) |
|---|---|---|---|---|
| The institution record (owner fields: name, type, owner kind, owner id, located-in parish, status, first Admin) | `dbo.Institution` | OWNER portal: Diocese Institutions `/institutions`, Parish Institutions page, Congregation Institutions tab | `dbo.usp_Institution_Manage` 1 / 2 / 3 / 8 / 9 | Institution Profile (owner fields read only), owner Institution Report, ParishAcutis list, Parish delete guard |
| The institution's own details | `dbo.Institution` (address, phone, e-mail, website, motto, vision, mission, `LogoFileName`) | Institution Profile `/institution-profile` | profile procedure (S824) | owner Institutions detail, Institution Report columns |
| Job role catalogue | `Institution.JobRole` (starter set copied from `Institution.JobRoleTemplate`) | Job Roles `/job-roles` | job role procedures (S619+) | Staff form role select, Congregation `GetJobRoleOptions` (kind 3 institutions) |
| Staff | `dbo.InstitutionStaff`, `Institution.StaffRoleHistory` (PersonKey), `Institution.InstitutionUser` | Staff `/staff` + `/add-staff` `/edit-staff` | `dbo.usp_InstitutionStaff_Manage` | Dashboard, Compliance Renewals, owner Institution Report |
| Portal login of a person | `dbo.UserDetails` (`HasInstitutionPortalAccess`), `Institution.InstitutionUser` (PortalRole 1 / 2), `Institution.Invitation` | Staff form "Can Sign In" and the owner's first-Admin invitation | `Institution.usp_Invitation_Manage`, staff ActionIds 7 / 8 | `/login`, `/select-institution` |
| Per-user access grants | `Institution.UserModuleAccess` | Staff Details tab Access | S828 | the user's menu and every request |
| Documents | `Institution.Document` (+ file under the portal folder) | Documents `/documents` | document procedures | Dashboard `Documents`, `DocumentsExpiring` |
| Safe Environment (screening, training, background check) | `Institution.StaffSafeEnvironment*` | Staff Details tab Safe Environment (feature 11) | S838 / S839 | Compliance Renewals, Dashboard, owner Compliance report (counts) |
| Licences And Certifications, Recognition | `Institution.StaffCredential`, `Institution.StaffRecognition` | Staff Details tabs (feature 12) | S840 to S843 | Compliance Renewals |
| Exit of a staff member | `dbo.InstitutionStaff` (end date, reason), `Institution.StaffExit` | Staff Details Exit action | `usp_InstitutionStaff_Manage` 6 + S844 | Dashboard, report counts |
| Compliance reminder | `Institution.ComplianceReminder` | none (background job, off by default) | S846 | e-mail only |
| Assigned By Congregation rows | `dbo.InstitutionStaff` rows written by the Congregation approval | NOT writable here (Congregation / Diocese approval) | `dbo.usp_CongregationApproval_Manage` | Staff list marked "Assigned By Congregation", read only |

## 3. Roles and rights that matter

| Item | Value | Proof |
|---|---|---|
| Portal role 1 Institution Admin | full rights on the institution's pages; sees Job Roles and the Access tab; can promote / demote other Admins | `Institution.ModuleRight` defaults (S817 / S818), `usp_InstitutionStaff_Manage` 9 |
| Portal role 2 Staff | Read Only on Dashboard, Profile, Staff, Documents, Compliance Renewals unless granted more | S817; grants S828 |
| One person, many institutions | several `InstitutionUser` rows under one `dbo.UserDetails` (one e-mail = one account); a choice token at sign-in | `Institution.usp_Authentication_*`, I2 |
| Last Admin | a staff member who is the LAST Admin cannot be ended or demoted: -11; only an Admin may change the Admin flag (-1) | S827 (Exit rules) |
| Owner side | an owner writes ONLY its own institutions; a diocese owns kinds 1 and 4, a parish kind 2, a congregation kind 3; a non-owner sees View only | S796 / S797 |

## 4. Flow chains

### I1. An institution is registered by its owner (the start of everything)
Diocese Institutions `/add-institution` (or Parish / Congregation equivalent; import `/import-institutions`) -> `Institution/SaveInstitution` -> `dbo.usp_Institution_Manage` 1 (S823), one transaction: `dbo.Institution` row (owner kind and id taken from the token scope, never the request; type from the list, located-in parish, status Active) + the starter job roles copied from `Institution.JobRoleTemplate` into `Institution.JobRole` + the first Admin as a `dbo.InstitutionStaff` row (`IsPortalAdmin` 1) when an Admin name and e-mail were given. Then the Diocese service (`InstitutionService.AddAsync`, DPCommon) calls `IInstitutionInvitationService.InviteAdminAsync` (I2). A failure of the invitation is logged and the save still answers "Saved Successfully." (the owner can invite again). -> Reflected on: the owner's Institutions list, Institution Report (75), ParishAcutis list, Parish delete guard (-10), and (empty) Institution portal pages once the Admin signs in.

### I2. First Admin invitation -> set password -> sign-in -> institution choice
1. `InviteAdminAsync` -> `Institution.usp_Invitation_Manage` 1 (S822): finds the account by e-mail or creates it in `dbo.UserDetails` (one e-mail = one account), inserts `Institution.InstitutionUser` (`PortalRole` 1), sets `dbo.InstitutionStaff.AccountUserId` and `dbo.UserDetails.HasInstitutionPortalAccess` = 1, creates a token valid 7 days, and mails `InstitutionPortal:SetPasswordUrl` (Development value `http://localhost:5191/set-password`; mail is off in Development, the link is logged).
2. The person opens `/set-password?token` -> `Authentication/SetPassword` -> the token is consumed, the password is stored encrypted in SQL.
3. `/login` -> `Authentication/SignIn`: only accounts with `HasInstitutionPortalAccess` = 1 AND a live `InstitutionUser` row of a live, not closed institution; one institution -> the full token (`InstitutionId`, `PortalRole`); several -> a choice token and `/select-institution` -> `GetInstitutions` -> `SelectInstitution`.
4. The menu comes from `Institution.ModuleFeature` filtered by the role defaults and the grants (I7) and is stored for the session.
Re-invite: the owner's `InviteInstitutionAdministrator` re-issues a token (the old one is revoked). Revoke / Replace Administrator: the owner API has `RevokeInstitutionAdministrator` and `ReplaceInstitutionAdministrator`, but the Diocese app has NO button for them (grep of `Source/Frontend/diocese/src` finds no caller; unverified for Parish and Congregation apps). Forgot / reset password: `/forgot-password`, `/reset-password?token` -> `Institution.usp_PasswordReset_Manage` (mail off: link logged).

### I3. Institution Profile edit
Institution Profile `/institution-profile` (feature 2, Read/Write) -> `Institution/UpdateInstitutionProfile` -> profile procedure (S824): updates ONLY address, phone, e-mail, website, motto, vision, mission and the logo name of the token's institution; the owner fields (name, type, owner, located-in parish, status) are NOT in the form and the procedure does not touch them. The logo goes up with `Institution/SaveInstitutionLogo` (file under the Institution portal folder). -> Reflected on: the owner's Institution detail Profile tab and list columns (after its 30 s stale time), Institution Report address columns, Congregation Details Institutions tab (kind 3). The owner changes name / type / status on its own portal (I1), never here. Unverified: whether the owner Institution Report reads the contact fields live or through a snapshot (S831 text not re-read for it).

### I4. Job Roles
Job Roles `/job-roles` (feature 5, Admin only) -> `InstitutionJobRole/Save|Update|Delete` -> `Institution.JobRole` (rows of the institution; the starter set was copied from `Institution.JobRoleTemplate` at I1, so later template changes do not reach existing institutions). Delete is refused while a staff member holds the role (guard in the job role procedure, S619+: unverified count code). -> Reflected on: the Staff form "Job Role" select, the role-change history (I6), and for a congregation-owned institution the Congregation `GetJobRoleOptions` list used when a congregation assigns a member there (I13).

### I5. Staff: add (three ways)
Staff `/staff` -> `/add-staff` (feature 3, Read/Write) -> `InstitutionStaff/SaveStaff` -> `dbo.usp_InstitutionStaff_Manage` 1 (S827) -> `dbo.InstitutionStaff`. The person comes from one of:
1. **Picked** from the person search (ActionId 10): `Parish.Member` of the owner parish, the owner's pastors, `dbo.ReligiousPerson` of the owner congregation; the row keeps a link (PersonKey) so the same person is recognised later.
2. **Entered** by hand (name, gender, date of birth, contact, job role, joining date).
3. **Assigned By Congregation** (I13): written by the approval, read only here.
Fields: job role (`Institution.JobRole`), start date, optional "Can Sign In" (I8), optional Admin flag (I9 / I8). -> Reflected on: Staff list, Dashboard CurrentStaff and SignInStaff (after 30 s), owner Institution Report columns Current Staff and Staff Who Can Sign In, Compliance Renewals (people appear there as soon as they have Safe Environment or credential rows, I10).
Import: `/import-staff` (template, validate, commit) -> `InstitutionStaffImport` procedure (S8xx): the file is checked as a whole, then all rows are saved or none; unverified in detail (not read in this pass).

### I6. Staff update and role-change history
`/edit-staff` -> `UpdateStaff` -> ActionId 2 (S827): updates the person data; when the job role (or the Admin flag) changes, the previous role row gets an end date and a new history row is written keyed by PersonKey, so the Staff Details "History" shows every role with dates. Delete (3) is allowed only for a person who never served (else use Exit, I11); the last Admin cannot be removed (-11).

### I7. Access grants (what a staff member can do)
Staff Details tab Access (Admin only) -> `StaffAccess/GetStaffAccess|SaveStaffAccess` -> `Institution.UserModuleAccess` rows (per feature: Read Only or Read/Write) for that account (S828). The effective right is the BETTER of the role default and the grant (S818): a grant can raise a Staff user but cannot lower an Admin. Features 11 and 12 (Safe Environment, Licences And Certifications) exist ONLY as grants (they have no menu route; they gate the tabs of Staff Details). -> Takes effect on the next request (the filter re-reads); the sidebar of a user who is signed in changes at the next sign-in.

### I8. Can Sign In (a staff member gets a login)
Staff form checkbox Can Sign In (or row action Enable Sign-In) -> `usp_InstitutionStaff_Manage` 7 (S827) and the DPCommon `IInstitutionInvitationService.InviteStaffAsync`: the e-mail is required; the account is found or created (one e-mail = one account), `Institution.InstitutionUser` (PortalRole 2 Staff) and `HasInstitutionPortalAccess` 1 are set, a 7-day set-password mail is sent (I2). Disable (8) switches the `InstitutionUser` row off and, when the person has no other institution, clears `HasInstitutionPortalAccess`. A person who is already an account elsewhere (a diocese staff user, another institution) keeps the same login and gets one more institution to choose from.

### I9. Admin flag
`usp_InstitutionStaff_Manage` 9 (S827): only an Admin may set or clear it (-1 otherwise); setting it turns the `InstitutionUser.PortalRole` to 1, clearing it to 2; the last Admin cannot be cleared (-11). The first Admin is the owner's first-Admin invitation (I1 / I2).

### I10. Safe Environment, Credentials, Recognition -> Compliance Renewals
Staff Details tab Safe Environment (feature 11; screening, training, background check with dates and expiry) and Licences And Certifications (feature 12; licence, certificate, recognition with expiry) -> `StaffSafeEnvironment/*`, `StaffCredential/*`, `StaffRecognition/*` (S838 to S843) -> rows keyed by the staff member. -> Compliance Renewals `/compliance-renewals` (feature 6, `ComplianceRenewal/GetComplianceRenewals`, S845): ONE list of everything that is expired or expires within the window, per person and kind, with a filter, status and "days left"; it is read from the same rows, so a renewal saved on the tab shows after the 30 s stale time. The same expiry data feeds Dashboard `DocumentsExpiring` (documents only) and the status used by `dbo.fn_InstitutionSafeEnvironmentStatus`. **Reminder job** (S846): a background service in the Institution API would e-mail the Admin when an item enters the reminder window; the setting is OFF by default (unverified: worker class and setting name not re-read).

### I11. Exit of a staff member
Staff Details -> Exit (Admin only) -> `usp_InstitutionStaff_Manage` 6 + S844: end date, reason, `IsCurrent` 0; the person stays in the list as past staff; if the person could sign in, the `InstitutionUser` row is switched off (and `HasInstitutionPortalAccess` cleared when it was the last institution). Refused (-11) for the last Admin. -> Reflected on: Dashboard CurrentStaff / SignInStaff (after 30 s), Institution Report Current Staff, Compliance Renewals (no longer listed for an exited person: unverified).

### I12. Dashboard figures (`/`, feature 1)
`Dashboard/GetDashboard` -> procedure S830, scoped by the token's institution:

| Figure | Source |
|---|---|
| Current Staff | `dbo.InstitutionStaff` rows with no end date (I5, I11) |
| Staff Who Can Sign In | those whose `InstitutionUser` row is on (I8) |
| Documents | `Institution.Document` live rows (Documents page) |
| Documents Expiring | documents whose expiry falls inside the window |
| Job Roles | live `Institution.JobRole` rows (Job Roles page) |
No other service writes these figures; the dashboard key is not invalidated by the other pages (30 s).

### I13. Congregation-owned institutions (kind 3) and "Assigned By Congregation"
Congregation Details -> Assignments (kind 2 Institution): the Congregation portal proposes an assignment (starts Pending) -> the Diocese Approvals tab (`../Diocese/dataflow.md` F24) Approve -> `dbo.usp_CongregationApproval_Manage` 3 (S803) -> in the same transaction a `dbo.InstitutionStaff` row is added (marked as assigned by the congregation) -> shown on the Institution Staff list read only (the institution cannot edit or delete it; the congregation ends the assignment). Job role for it: the Congregation page uses `GetJobRoleOptions` of the institution's catalogue (I4). Unverified in this pass: the exact column that marks the row (taken from the notes).

### I14. Owner closes, reopens or deletes the institution
Owner portal Close Institution / Reopen / Delete -> `usp_Institution_Manage` 8 / 9 / 3 (S823): Close and Delete switch OFF every `Institution.InstitutionUser` row of the institution and clear `HasInstitutionPortalAccess` for accounts that have no other live institution, in the same transaction; Reopen (9) sets the status back but does NOT turn the logins back on (the Admin is invited again, I2). Delete is refused (-4) while current staff other than the Admin exist. -> Effect: the next sign-in of those people is refused; an existing token keeps working until it expires (the token is not revoked: unverified for the filter re-check of the institution status).

### I15. Documents
Documents `/documents` (feature 4) -> `InstitutionDocument/Save|Update|Delete` + `UploadFile` -> `Institution.Document` + a file under the Institution portal folder (`FilePortalFolder.Institution`, one common `Doc_BasePath`), name server-generated; type, issue date, expiry date, notes -> Dashboard `Documents` and `DocumentsExpiring`. Nothing outside the portal reads the files (the owner has no document view: unverified).

### I16. My Profile and Change Password
My Profile `/profile` -> `Authentication/GetMyProfile|UpdateMyProfile` -> the person's own `dbo.UserDetails` (name, phone); Change Password `/change-password` -> `Authentication/ChangePassword` -> password stored encrypted in SQL. These two pages change the ACCOUNT, which is shared by every portal the e-mail belongs to (a diocese staff user who is also institution staff changes it for both).

### I17. Owner reports about the institution
Diocese Institution Report `/reports/institutions` (feature 75, `InstitutionReport/*`, S831) lists the institutions with: owner, type, status, location, Current Staff and Staff Who Can Sign In (counts from `dbo.InstitutionStaff` and `Institution.InstitutionUser`), head (the Admin). Safe Environment Compliance `/reports/institution-compliance` (`InstitutionCompliance/*`, S847) shows COUNTS ONLY (people with valid / expiring / expired screening), never a name or a document: a decision of the compliance design so the owner does not see personal records. Both are read only and scoped by the owner's token.

## 5. Where a change is shown (reverse index)

| If you change ... (where) | It appears on ... |
|---|---|
| Institution name / type / owner (owner portal) | Institution Profile header (read only), owner list, Institution Report, Parish delete guard |
| Address, phone, motto, logo (Institution Profile) | owner Institution detail and Institution Report after 30 s |
| A job role (Job Roles) | Staff form selects, history labels; not the owner pages |
| A staff member (Staff) | Dashboard counts, Compliance Renewals, owner Institution Report counts |
| Can Sign In (Staff) | the person's `/login`, Dashboard Staff Who Can Sign In, owner report |
| Access grants | the user's requests at once, sidebar at next sign-in |
| Safe Environment / credentials | Compliance Renewals, owner Compliance report counts |
| A document | Dashboard Documents and Expiring |
| Close / delete (owner) | all logins of the institution off |
| A congregation assignment (Congregation, approved) | Staff list, read only |

## 6. Prerequisites and setup order of a new institution

| Order | Do this | Why first |
|---|---|---|
| 0 | The owner (Diocese `/add-institution`, Parish, Congregation) registers the institution with the first Admin name and e-mail | `dbo.Institution`, starter job roles, Admin staff row (I1) |
| 1 | The owner's mail must work, or the set-password link is taken from the log (Development) | I2 |
| 2 | Admin opens the set-password link, signs in, chooses the institution if there are several | I2 |
| 3 | Institution Profile: address, contact, motto, logo | I3 |
| 4 | Job Roles: adjust the starter set | the Staff form needs them (I4) |
| 5 | Staff: add people (picked, entered, or by import); tick Can Sign In for those who need a login | I5, I8 |
| 6 | Access grants for staff who need more than Read Only; grant Safe Environment / Licences And Certifications tabs where needed | I7 |
| 7 | Documents | I15 |
| 8 | Safe Environment and credentials, then watch Compliance Renewals | I10 |
Database prerequisite: scripts 619 to 626 and 796 to 847 applied in number order (the notes say NOT applied); without them the Institution API does not start working and the Diocese Institutions page fails.

## 7. "Where do I add X"

| I want to ... | Use |
|---|---|
| register a new institution | the OWNER portal (Diocese `/add-institution`, Parish, Congregation); never in this app |
| change the institution name or type | the owner portal (not Institution Profile) |
| change address, phone, logo | Institution Profile `/institution-profile` |
| add a staff member | Staff `/add-staff` |
| let a staff member sign in | Staff form, Can Sign In (needs e-mail) |
| make someone an Admin | Staff row, Admin flag (by an Admin) |
| give a staff member more pages | Staff Details tab Access (Admin) |
| record a background check | Staff Details tab Safe Environment (needs feature 11 grant) |
| record a licence or certificate | Staff Details tab Licences And Certifications (feature 12 grant) |
| see what is expiring | Compliance Renewals `/compliance-renewals` |
| end a person's service | Staff Details Exit |
| change a job role list | Job Roles `/job-roles` |
| upload a document | Documents `/documents` |
| change my own password | Change Password `/change-password` |

## 8. Cross-service links

| Shared object | Written by | Read by |
|---|---|---|
| `dbo.Institution` | Diocese / Parish / Congregation (owner side), Institution portal (profile fields) | Institution, Diocese, Parish, ParishAcutis, Congregation |
| `dbo.InstitutionStaff` | Institution portal, Congregation approval (S803) | Institution, owner reports |
| `Institution.InstitutionUser`, `Institution.Invitation`, `dbo.UserDetails.HasInstitutionPortalAccess` | DPCommon invitation service (called by Diocese / Parish / Congregation and by Institution) | Institution sign-in |
| `dbo.InstitutionParish` (supporting parishes) | Diocese `InstitutionParish` | Diocese detail, Parish Institutions page |
| `Institution.JobRoleTemplate` | script seed | copy at I1 |
| `dbo.UserDetails` | shared by every portal (one e-mail = one account) | all |
Tokens: audience `CatholicConnect.Clients.Institution`; a Diocese / Parish / Congregation token is refused here and the Institution token is refused there (`../Platform/backend.md` section 2.5). The Institution portal has NO AI assistant (the Diocese and Parish chats are the only ones with data tools); unverified in the notes only.

## 9. Gotchas (with proof)

| # | Gotcha | Proof |
|---|---|---|
| G1 | **Port mismatch in the old notes:** `backend.md` and `frontend.md` of this folder name API 5089 and app 5189; the code says API **5091** and app **5191** (5089 and 5189 are Seminary) | Institution `Properties/launchSettings.json`, Gateway `appsettings*.json`, `Source/Frontend/institution/vite.config.ts`, Diocese `appsettings.Development.json` `InstitutionPortal` URLs |
| G2 | Scripts 619 to 626 and 796 to 847 are "written, NOT applied" in the notes: nothing in this file was tested against a database | `objects.md`, `backend.md` section 8 |
| G3 | The institution cannot change its own name, type, owner or status: Profile is deliberately partial | S824 |
| G4 | An owner can only edit its own institutions; a diocese sees every institution of the diocese but writes kinds 1 and 4 only | S796 / S797, Diocese `InstitutionService` |
| G5 | Reopen does not restore the logins (Close / Delete switch them off, Reopen does not switch them on) | S823 |
| G6 | One e-mail is one account for every portal: a password change or a disable in one portal can affect the person in another | `dbo.UserDetails`, I8, I16 |
| G7 | Features 11 and 12 have no menu row or route: a staff member sees the Safe Environment tab only with the grant | S840, I7 |
| G8 | The Compliance Renewals list and the owner Compliance report are different: the portal lists names, the owner sees counts only | S845 vs S847 |
| G9 | The sidebar menu and the choice of institution are fixed at sign-in; rights changes need a new sign-in to appear in the menu | `sessionStore.ts`, I7 |
| G10 | The owner's first-Admin invitation failure is silent ("Saved Successfully.") | `InstitutionService.AddAsync`, I1 |
| G11 | No Diocese button for Revoke / Replace Administrator although the API has them | Diocese `modules/diocese/institutions`, I2 |
| G12 | Template changes of `Institution.JobRoleTemplate` do not reach institutions already registered (copied once) | S823, I4 |

## 10. Unverified in this pass
1. Everything that depends on the database state (scripts 619 to 626, 796 to 847 not applied per the notes).
2. The delete-guard code of Job Roles, the Staff import procedure, the reminder job worker and setting name, the document owner view (I4, I5, I10, I15).
3. The column that marks "Assigned By Congregation" (I13) and the status re-check of a live token after Close (I14).
4. Whether the Parish and Congregation apps expose Revoke / Replace Administrator (I2).
5. Whether the Institution Report reads contact fields live (I3).
6. Browser behaviour: nothing was run.
