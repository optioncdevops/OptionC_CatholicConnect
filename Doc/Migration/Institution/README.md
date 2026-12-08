# Institutions - grooming and design

> **Status:** Draft, updated with the PL's answers of 2026-11-25 (section 9), the staff tracking of 2026-11-26 (IN29 to IN31) and the PL's changes of 2026-11-26 (no leave, no staff self-service, access given by the Admin, Staff import as a button) and the institution's own job roles of 2026-11-27 (IN32, in review); phase IN2 as built on 2026-12-02 in section 7.1, with two open questions in section 9 (items 6 and 7). Decisions IN1 to IN4 and IN13 to IN32 are the owner's; the rest are proposed defaults the PL may change at a phase review.
> **Branch:** `dev_institution` (created 2026-11-27 from `dev_religion_congregation` with `origin/dev` merged in, because the congregation PR was not merged yet). Plan and status board: `.claude/phases/Institution/PHASES.md`.
> **Owner, 2026-11-27:** build with the proposed defaults of section 9 (each may change at a phase review); seminaries are not in the register (IN18 changed).
> **Source:** new module, not a legacy migration. It replaces two existing lists (`Parish.Institution` and `dbo.CongregationWork`).

## 1. Purpose

Catholic institutions are schools, colleges and universities, hospitals and clinics, social services, retreat houses, seminaries, cemeteries and companies (for example an IT or publishing company). In the CHMS picture they hang off the diocese (Catholic University, Hospital, seminaries), the parish (School) and the congregation (the IHM Sisters "run a school", the religious "stay and serve in the hospital").

This module gives every Catholic institution in the US:

- **one record**, whoever runs it (diocese, parish, congregation or an independent Catholic body);
- **its own login**: when an institution is created, its administrator is invited and signs in to a new **Institution portal** (the login icon of the CHMS picture); every staff member can be given a login.

**Scope: record keeping only** (owner, 2026-11-25). The module keeps who the institution is, who runs it, where it is, who works there and its documents. It does not run the institution's operations: no students, classes, patients, employees' payroll or company business. A company is a record like any other institution.

## 2. How it works in the US (the facts the design follows)

| Who runs it (the sponsor) | Typical institutions | Notes |
|---|---|---|
| **Parish** | Parish elementary school, religious-education centre | Very common. The pastor is the canonical head; a principal runs it day to day. A **regional school** is shared by several parishes. |
| **Diocese** | Diocesan high schools, the seminary, Catholic Charities, cemeteries, retreat centres, the diocesan newspaper; sometimes companies (insurance, property, IT services) | Usually a separate civil corporation owned or controlled by the diocese. |
| **Congregation** | Jesuit or Salesian high schools, universities (Notre Dame, Georgetown), hospitals and health systems, homes for the aged | Run by a province of the congregation, inside one diocese. |
| **Independent Catholic** | Independent Catholic schools, hospitals now under a lay sponsor | May call itself "Catholic" only with the bishop's recognition (c. 803, c. 808). |

So **an institution has exactly one sponsor of four kinds, always lies in one diocese, and usually lies in one parish.** Only Catholic institutions are recorded: the platform covers the whole Catholic Church in the US, and a non-Catholic body has no place in it.

## 3. What exists today, and what this module changes

| Existing | Where | What this module does with it |
|---|---|---|
| Parish **Institutions** page (feature 100) | `Parish.Institution`, `Parish.InstitutionMember` (office bearers), script 074 | **Replaced** by the register (IN1; its rows are test data, not moved). The page keeps its place in the Parish menu and reads the register. |
| Congregation **Works** tab | `dbo.CongregationWork`, script 330 | **Replaced** by the register (test data, not moved). The tab, renamed Institutions, reads the register. |
| Congregation assignments kind 2 (Congregation Work) and kind 3 (Parish Institution) | `dbo.CongregationAssignment.WorkId` / `ParishInstitutionId` | Both become **one kind, "Institution"**, pointing at the register. |
| Diocese **Catholic Schools** menus (46 to 58) | the separate school software, through the legacy API | **Kept, not touched.** How a school in the register relates to the school software is an open discussion (section 6). |
| Retired `Diocese.Institute` (feature 12) | script 470 | Not touched: it was the congregation list, not institutions. |
| CFR sync and launch | ParishAcutis CFR Sync, Diocese and Parish launch sign-in | **Not in this module** (IN13): another developer adds Institution to CFR. |

Data today: the rows of `Parish.Institution` and `dbo.CongregationWork` are test and development data only (owner, 2026-11-25); **no data is moved**. The register starts empty and is filled by hand or by the bulk import (IN28).

## 4. Decisions

| # | Decision | Why |
|---|---|---|
| IN1 | **One register for all sponsors** (owner, 2026-11-25). `dbo.Institution` holds every institution with its sponsor. Parish Institutions and Congregation Works are replaced by it (their rows are test data and are not moved, section 5.4), and their pages read it. | One school or hospital is one record, whoever runs it. No data in two places. |
| IN2 | **A new Institution portal** (owner, 2026-11-25): a ninth service `CatholicConnect.Institution` (Report is the eighth) and app `institution`, built like the Congregation portal (its own sign-in, menu and rights from the database, invitation e-mail, forgot password). | Institution staff are not diocese, parish or congregation staff and must see only their institution. |
| IN3 | **The sponsor creates its institutions directly** (owner, 2026-11-25): a diocese creates diocese-sponsored and independent Catholic institutions in its territory, a parish creates its own, a congregation (Provincial) creates its own. No approval step. | An institution belongs to its sponsor; the diocese still sees every institution in its territory. |
| IN4 | **Register here, academics there** (owner, 2026-11-25). Students and academics stay in the school software; students are out of scope (PL, 2026-11-25). | No second school system. |
| IN5 | **Sponsor kinds:** 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic. A congregation sponsor is its **presence in that diocese** (`dbo.CongregationPresence`), so the province and the diocese are known. | Matches section 2; reuses the congregation model. |
| IN6 | **Who sees what:** the diocese sees every institution in its territory and edits the ones it sponsors and the independent ones; a parish sees its own, those located in it and those it supports, and edits its own; a congregation sees and edits the ones it sponsors (across every diocese of the province); the institution's own users see and edit only their institution. | Ownership rules edit rights; territory rules visibility. |
| IN7 | **Institution types** (lookup, ids fixed; Seminary left out, IN18 as changed 2026-11-27): 1 Elementary School, 2 High School, 3 College / University, 4 Hospital, 5 Clinic / Health Center, 6 Home For The Aged, 7 Children's Home, 8 Social Service Center, 9 Retreat House, 10 Campus Ministry, 11 Cemetery, 12 Enterprise / Company, 13 Religious Education Center, 14 Other. The congregation work types map onto these. | One list for every sponsor. |
| IN8 | **The institution's first administrator is created with the institution.** The create form asks for the administrator's name and e-mail; the account is created and an invitation e-mail with a set-password link is sent (same one-time token design as the Congregation portal). | The PL's rule: once an institution is created, give a user access to log in. |
| IN9 | **Portal roles and access** (PL, 2026-11-26). 1 **Institution Admin**: manages and views everything in the institution, including who can log in and who has access. 2 **Staff**: by default sees only My Profile and Change Password; **the Admin gives a staff member access to chosen modules** (for example the school secretary keeps Safe Environment and Licences, an office manager keeps Staff and Documents), each **View** or **Manage**, on the person's **Access** tab. The role defaults are in `Institution.ModuleRight`; the access given to a person in `Institution.UserModuleAccess` (section 5.3). | Only the Admin and the people the Admin trusts see staff records. |
| IN10 | **Staff and login are one list** (owner, 2026-11-25: every staff member can log in). Each staff row is a person with a role at the institution; the Admin can switch **Can Sign In** on for any staff row that has an e-mail, which creates the account and sends the invitation; switching it off deactivates the account. A staff person can be an existing person (parish member, pastor, religious) or someone entered by the institution. | Covers the old office bearers of the parish page, the religious assigned by a congregation and the institution's own employees, with one place to grant a login. |
| IN11 | **Objects:** the register and everything the Diocese, Parish and Congregation services read in `dbo` (shared by several services, like the congregation tables); the portal's own menu, rights and procedures in a new schema `Institution`. | Backend rule 0.25 and the congregation precedent. |
| IN12 | **Regional schools** (one school shared by several parishes): the sponsor is one parish (or the diocese); the other parishes are linked as **supporting parishes** and can view it. | Keeps one sponsor while matching US practice. |
| IN13 | **CFR is out of scope** (owner, 2026-11-25). Institution becomes a CFR organisation type like Diocese and Parish, built by another developer. This module only keeps the ids stable (`dbo.Institution.Id`, the portal accounts in `dbo.UserDetails`) so that work can push and launch them later. | Separate work, separate owner. |
| IN14 | **Record keeping only** (owner, 2026-11-25): profile, sponsor, location, staff, documents. No operational features for any type, a company included. | Keeps the module small and the same for every type. |
| IN15 | **Every staff member may log in** (owner, 2026-11-25); see IN10. | The PL's rule. |
| IN16 | **Independent Catholic institutions are possible** (owner, 2026-11-25): sponsor kind 4, created by the diocese, with the date of the bishop's recognition. Only Catholic institutions are recorded. | The platform covers the Catholic Church in the US. |
| IN17 | **Students are out of scope** (owner, 2026-11-25). | They belong to the school software. |
| IN18 | **Changed 2026-11-27 (owner): seminaries are not in the register.** The Seminary module, built now by another developer, owns the seminary record, its staff and its sign-in; the register has no Seminary type, so a seminary is never recorded twice. A read-only link from the register to the seminary can be added later if the owner asks. The text that follows is the decision of 2026-11-25, kept as history. **Seminaries: the record only** (owner, 2026-11-25: the Seminary / Seminarian module is built by another developer). This module records a seminary like any institution (type 4 Seminary, its sponsor: a diocese or a congregation, its staff with the roles Rector, Vice Rector, Formator, Spiritual Director and Academic Dean, seeded on every seminary with a fixed system code, IN32) and nothing more: no seminarians, formation stages, evaluations, placements or milestones. The Seminary module links to `dbo.Institution.Id` (type 4) instead of creating its own seminary table. **Settled for the Seminary side (owner, 2026-11-30):** the Seminary Portal keeps its own `Seminary.Seminary` table (every seminary object stays in the `Seminary` schema) with `InstitutionId` (nullable, one seminary per institution) and the key `FK_Seminary_Institution` to `dbo.Institution(Id)`, added by `624_Seminary_InstitutionLink.sql` once `dbo.Institution` exists (run it again after the Institution scripts); `.claude/architecture/Seminary/database.md`. A congregation's novitiate or formation house stays a **house** of the Congregation module, not an institution. | One seminary record for both modules; no overlap between the two developers. |
| IN19 | **One login, several institutions** (owner, 2026-11-25). A person who works in more than one institution (a chaplain of a hospital and a school, a principal of two schools) has **one account** with a row per institution in `Institution.InstitutionUser`; the institution is chosen **before** the portal opens, never by a switcher in the header (owner, 2026-11-26): **through CFR**, the person clicks the institution in the CFR hub and CFR opens the portal with that institution's id (the `EntityId` of the CFR launch, as for Diocese and Parish); the portal checks the person's `InstitutionUser` row for it and signs them in to that institution only; to change institution they go back to CFR (the App Switcher) and click the other one. **Signed in directly** (e-mail and password), a person linked to more than one institution sees a one-time **Choose Your Institution** list after sign-in; a person with one institution goes straight in. The token carries the chosen institution; every request is checked against it. The CFR side (each institution as a CFR organisation with `dbo.Institution.Id`, each staff e-mail linked to it) is the other developer's work (IN13); this module does not wait for it. An e-mail that already has a Catholic Connect account gets Institution access on that account, never a second one. | No second login for the same person. |
| IN20 | **My Profile and Change Password** pages in the Institution app (owner, 2026-11-25), as in the other portals. | Basic self-service. |
| IN21 | **Closing or deleting an institution deactivates every login of it at once** (owner, 2026-11-25): `ClosedOn` set, `IsActive` off or the soft delete sets `IsActive = 0` on all its `InstitutionUser` rows in the same transaction; a person who still works in another institution keeps that one. The record, staff and documents stay as history. Reopening does **not** switch the logins back on; the Admin is invited again. | No access to a closed institution. |
| IN22 | **Who edits which field** (owner, 2026-11-25). The **owner** (diocese, parish or congregation) sets Name, Code, Type, Owner, Diocese, Parish It Lies In, Supporting Parishes, Catholic Recognition Date, Established On, Closed On and Active. The **institution** (Admin) keeps Address, Phone, Email, Website, Motto, Vision, Mission, Logo, Staff and Documents. Each side's page shows the other side's fields read only; the procedures refuse a change to a field the caller does not own. | The owner and the institution never overwrite each other. |
| IN23 | **A congregation records an institution only in a diocese where it is present** (owner, 2026-11-25). The owner list of the Congregation portal shows only the congregation's active presences; where it is not present the form says "Add The Congregation To This Diocese First." (the existing congregation flow of the diocese). **Built in IN1 (2026-12-01):** `dbo.usp_Institution_Manage` v2 (script 796) takes the congregation caller from the token (`CongregationId`, `ProvinceId` / `HouseId` through `Congregation.fn_PortalScope`) and refuses a kind 3 save whose `SponsorPresenceId` is not an active presence of that scope with -11 (422, `InstitutionCongregationNotPresent`); the option list returns the presences as Owners with their `DioceseId`. | The sponsor kind 3 needs a presence (IN5). |
| IN24 | **A mission parish (cluster) can be the owner** (owner, 2026-11-25): it is a `dbo.Parish` row, so `SponsorParishId` may be a main or a mission parish of the diocese; the main parish sees the institutions of its missions. **Built in IN1 (2026-12-01):** the parish caller (script 796) writes kind 2 with `SponsorParishId` = itself or one of its missions (else -5) and reads owned + located in + supported (open `dbo.InstitutionParish`), missions included, in the Parish list tabs Owned, Lies In, Supported (`ParishRelation` 1 / 2 / 3); `Parish.fn_ParishInstitutions` (804) gives the same set to the dashboard and the Parish 360 counts; deleting a parish or mission that owns or houses a live institution is refused (-10 Diocese and Parish, -14 ParishAcutis; scripts 805 to 808). | Missions run schools too. |
| IN25 | **Religious assigned by their congregation appear in the staff list automatically** (owner, 2026-11-25). When a congregation records an assignment of kind "Institution" (IN1, section 5.4), the assignment procedure adds a staff row for that member with `CongregationAssignmentId` set and the source "Assigned By Congregation"; the congregation picks the role from **that institution's** job role list (IN32), not from its own ministry roles, and the staff row shows the same role; ending or deleting the assignment sets the row's Date To. In the institution the row is **read only** (person, role, dates come from the congregation) except **Can Sign In**. The institution cannot add a second staff row for a religious who has a current assignment there ("This Person Is Already Assigned Here By The Congregation."). **Built in IN1 (2026-12-01):** kind 2 "Institution" with `InstitutionId` + `InstitutionJobRoleId` (the job roles of that institution, `GetJobRoleOptions`; -8 not of that institution, -96 the member already has a current staff row with that job role there); `dbo.usp_CongregationAssignment_StaffSync` (800) adds, ends, or ends and adds the staff row of a current, **approved** kind 2 assignment (history, IN29; the person is the member's `ReligiousPersonId`, else `UserId`); an assignment at another owner's institution waits for the diocese's approval, which adds the staff row in the same transaction (803; -3 job role already held); a presence withdrawal or delete ends the current staff rows of its members' assignments (811). **Open:** the congregation role (`RoleId`) the assignment still carries is derived from the job role with fixed ids (section 9, item 5); the staff rows are not ended when a member is unlinked from the congregation; the institution-side refusal of a second staff row comes with the portal (IN3). | One list, no person recorded twice, the congregation stays the owner of its members' assignments. |
| IN26 | **Similar names are shown before saving** (owner, 2026-11-25). While the owner types the name, the form lists the institutions of the same diocese with a similar name (the same words, ignoring "St.", "Saint", punctuation and case), as the congregation request does. The owner may still save; an exact duplicate name in the diocese is refused. | Avoids "St. Mary School" and "St Mary's School" as two records. |
| IN28 | **Bulk import, whenever needed** (owner, 2026-11-25). An **Institutions import** in the Diocese, Parish and Congregation portals (each imports only institutions it may own: the diocese its own and Independent Catholic ones, a parish its own, a congregation its own in the dioceses where it is present) and an **Import Staff** button on the Staff list of the Institution portal (PL, 2026-11-26: no separate Staff Import menu). Same pattern as the existing Excel imports (`075_Parish_Import.sql`, `079_Diocese_ParishImport.sql`, `087_Diocese_StaffImport.sql`): download the template, upload the workbook, the rows are staged and checked (each failed rule shown on its row, the similar-name check of IN26 included), then **Confirm** saves the valid rows in one transaction or **Discard** drops the upload. It can be run at any time, not only at the first load; a row whose name already exists in the diocese is refused (no silent update). The institutions template has optional **Admin Name** and **Admin Email** columns: on confirm each such institution gets its Admin account and invitation (IN8). The staff template has an optional **Can Sign In** column (needs an e-mail); its **Role** column is matched by name against the institution's active job roles (IN32), and a name the institution does not have is refused on its row. | A diocese has 50 to 200 institutions; typing them one by one is slow. |
| IN27 | **Menu rights** (owner, 2026-11-25): the new Institutions feature of the Diocese, Parish and Congregation menus gives the **Admin role Read/Write**; the other roles get it through User Rights, as for every new feature. The Parish keeps feature 100 Institutions (its rights stay). | The usual rule. |
| IN29 | **Staff tracking** (owner, 2026-11-26). Six records per staff member, kept by the institution's Admin or a staff member the Admin has given access (IN9, IN30; section 5.5): **Safe Environment** (background check, training, renewal, status Compliant / Due Soon / Expired / Not Cleared), **Licences And Certifications** (state teaching or nursing licence, CPR / First Aid and others: number, issuing state, issued, expiry, copy), **Catechist / Religion Teacher Certification** (level, certified on, renewal due, hours), **Role And Position History** (every role held, with dates), **Years Of Service And Recognition** (years calculated from the role history; awards recorded) and **Exit Record** (leaving date, reason, eligible to rehire; ends the staff row and switches its login off). Each item with a date to renew appears in the **Compliance Renewals** list (90, 60, 30 days) on the dashboard of the Admin and of those with access to it. Still record keeping (IN14): dates, statuses and documents, no payroll, medical or performance data. | Safe-environment clearance is required in every US diocese (2002 Charter) and is audited yearly; schools and hospitals must employ licensed staff; dioceses require catechist certification for religion teachers. |
| IN30 | **No staff self-service; the Admin or a person with access keeps the records** (PL, 2026-11-26; replaces the self-service of the same day). A staff member does **not** upload their own certificates or training proofs, does not see a Compliance Renewals list of their own and does not apply for leave. The Admin, or a staff member the Admin has given **Manage** access to the module (IN9), enters the record and attaches the copy directly; there is no Pending or verify step. Phone and address of a staff member are kept on the staff record by the same people. My Profile (IN20) stays for the person's own account. | One place of truth, kept by trusted people; no review queue to run. |
| IN31 | **No leave and no daily attendance in this module** (owner and PL, 2026-11-26): no leave or absence record, leave request, clock-in, attendance or timesheet; attendance to be raised with the PL later. Professional Development Hours, Employment Agreement and Emergency Contacts were proposed and not chosen. | Keeps the first version to what was chosen. |
| IN32 | **Each institution keeps its own job roles** (owner, 2026-11-27, in review). The job role is the person's position (Principal, Teacher, Nurse, Lab Coordinator), not their portal access (IN9). Each institution has its own list in `Institution.JobRole`, kept on a **Job Roles** page by the Admin or a staff member given Manage access to it: Name, Category, Active, Display Order. **Starter list:** when an institution is created it gets the usual roles of its type (school: Principal, Vice Principal, Teacher, Secretary; hospital: President, Administrator, Nurse, Chaplain; seminary: Rector, Vice Rector, Formator, Spiritual Director, Academic Dean; every type: Staff, Other), which the Admin may rename, add to or deactivate. **Category** (required, one fixed shared list `dbo.InstitutionRoleCategory`): Head, Deputy Head, Faculty / Professional, Clinical, Pastoral, Administration, Finance, Board, Support Staff, Other; it lets the diocese report across institutions that name roles differently ("Principal", "Head Of School", "Headmaster") and finds the **head of the institution** (category Head) shown on the owners' lists. Seeded roles carry a fixed `SystemCode` (the seminary roles of IN18 among them) that renaming does not change, so other modules can rely on them. Rules: a name is unique in the institution (live rows); a role held by a current staff row cannot be deleted, only deactivated; the staff form offers only active roles; history keeps the role as it was. | Every institution names its positions differently; the shared category keeps reports and the head of the institution working. |

## 5. Database

Common columns of every main table: `IsDeleted`, `CreatedBy`, `CreatedAt` (UTC), `UpdatedBy`, `UpdatedAt`. Keys `int IDENTITY`. Every foreign key and list column indexed in the same script; uniqueness on live rows only.

### 5.1 Lookups

| Table | Rows |
|---|---|
| `dbo.InstitutionType` | the 15 types of IN7 |
| `dbo.InstitutionRoleCategory` | the fixed job role categories of IN32: 1 Head, 2 Deputy Head, 3 Faculty / Professional, 4 Clinical, 5 Pastoral, 6 Administration, 7 Finance, 8 Board, 9 Support Staff, 10 Other. The job roles themselves are each institution's own (`Institution.JobRole`, section 5.3); the starter roles of each type are seeded from a template on create (the management roles of the parish page map onto them) |

### 5.2 The register

**`dbo.Institution`**

| Column | Type | Rule |
|---|---|---|
| `Id` | int identity | PK |
| `InstitutionTypeId` | int | FK |
| `Name` | nvarchar(200) | required; unique per diocese |
| `Code` | nvarchar(20) null | the sponsor's own code (the parish page has one) |
| `SponsorKind` | tinyint | 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic (`CHECK`) |
| `DioceseId` | int | FK; the territory; always set |
| `SponsorParishId` | int null | FK `dbo.Parish`; required when kind 2, null otherwise |
| `SponsorPresenceId` | int null | FK `dbo.CongregationPresence`; required when kind 3, null otherwise; same diocese |
| `LocatedInParishId` | int null | FK `dbo.Parish`; the parish it lies in; same diocese |
| `CatholicRecognitionOn` | date null | kind 4: the bishop's recognition (c. 803, c. 808) |
| `EstablishedOn` / `ClosedOn` | date null | |
| `Motto`, `Vision`, `Mission` | nvarchar null | from the parish page |
| address, `Phone`, `Email`, `Website` | | as on the other registers |
| `LogoFileName` | nvarchar(255) null | server-named file |
| `IsActive` | bit | |

`CHECK`: the sponsor columns match the kind. Indexes: `UX_Institution_DioceseId_Name`, `IX_Institution_List (DioceseId, SponsorKind) INCLUDE (Name, InstitutionTypeId, IsActive)`, `IX (SponsorParishId)`, `IX (SponsorPresenceId)`, `IX (LocatedInParishId)`.

**`dbo.InstitutionParish`** (IN12): `InstitutionId`, `ParishId` (same diocese), `StartedOn`, `EndedOn`. One open row per pair.

**`dbo.InstitutionStaff`** (IN10): `InstitutionId`, one of `MemberId` (`Parish.Member`), `UserId` (a pastor), `ReligiousPersonId` (`dbo.ReligiousPerson`) or the person entered by the institution (`FirstName`, `LastName`, `Email`, `Phone`, address); `JobRoleId` (FK `Institution.JobRole`, a role of the same institution, IN32), `RoleNote`, `DateFrom`, `DateTo`, `IsActive`; `AccountUserId` null (the portal account when Can Sign In is on); `CongregationAssignmentId` null (IN25: the row was added by a congregation assignment and is read only in the institution). Replaces `Parish.InstitutionMember`. Unique: one live row per institution, person and role; one live row per congregation assignment.

**`dbo.InstitutionDocument`**: charter or articles, the recognition decree, agreements, licences (PDF, JPEG, PNG up to 5 MB under the service's own portal folder below the common `Doc_BasePath`).

### 5.3 Portal (schema `Institution`)

| Object | Purpose |
|---|---|
| `dbo.UserDetails.HasInstitutionPortalAccess` | the account may sign in to the Institution portal (same pattern as `HasCongregationPortalAccess`, script 350) |
| `Institution.InstitutionUser` | one row per account **and institution** (IN19, unique on `UserId, InstitutionId`): `UserId`, `InstitutionId`, `StaffId`, `PortalRole` (1 Admin, 2 Staff), `IsActive`, `LastSignInAt` |
| `Institution.UserModuleAccess` | the access the Admin gives a staff member (IN9): `InstitutionUserId`, `ModuleFeatureId`, `CanView`, `CanManage` (Manage includes View); unique on `InstitutionUserId, ModuleFeatureId`; read at sign-in into the menu and checked on every request |
| `Institution.JobRole` | the institution's own job roles (IN32): `InstitutionId`, `Name` nvarchar(100) (unique per institution, live rows), `RoleCategoryId` (FK `dbo.InstitutionRoleCategory`), `SystemCode` null (seeded roles; fixed when renamed), `DisplayOrder`, `IsActive`; seeded from the type's starter list when the institution is created; a delete is refused while a current staff row holds the role. Index `(InstitutionId, IsActive, DisplayOrder)` |
| `Institution.PasswordReset` | one-time token hashes (invite, forgot password, reset by the Admin) |
| `Institution.ModuleFeature` / `Institution.ModuleRight` | the portal menu and the default rights of each role (`InstitutionId` NULL = default): Admin everything, Staff only My Account (My Profile and Change Password; IN2) |
| `Institution.usp_{Feature}_Manage` | the portal procedures |

An e-mail is one account (IN19): a person who already has a Catholic Connect account (for example a pastor who is also the school's chaplain) gets `HasInstitutionPortalAccess` on that account instead of a second one, and one `InstitutionUser` row per institution they work in.

### 5.4 The switch-over (phase IN1)

The old rows are test data (owner, 2026-11-25), so nothing is copied:

1. Add `dbo.CongregationAssignment.InstitutionId` and turn kinds 2 and 3 into one kind "Institution" (the test rows of kinds 2 and 3 are removed); a current assignment of that kind adds its staff row (IN25).
2. New versions of every procedure that read the old tables (about 26 scripts read `Parish.Institution` and 21 read `dbo.CongregationWork`: the parish pages, the Parish 360 view, the Diocese and Parish reports and dashboards, the congregation assignment, work, approval, report and Parish-view procedures) read the register instead.
3. The old tables (`Parish.Institution`, `Parish.InstitutionMember`, `dbo.CongregationWork`) are dropped by a later script once nothing reads them. The `Legacy...Id` columns of `dbo.Institution` are therefore not needed and are left out.

**As built (2026-12-01; scripts 796 to 814, all written, NOT applied; run in number order after 619 to 626, 814 last; `Source/Database/2.Script/README.md`).**

- Step 1: `799` adds `dbo.CongregationAssignment.InstitutionId` and `InstitutionJobRoleId` (with their keys and indexes), removes the test rows of kinds 2 and 3 (and their staff rows) and allows the kinds 1, 2, 4, 5, 6; kind 2 is now "Institution" and kind 3 (the old parish institution) is refused. `800` (new) keeps the staff row in step (IN25); `801` / `802` / `803` are the new assignment and approval procedures; the Diocese and Congregation assignment forms offer kind 2 with an institution search and a Job Role list.
- Step 2: the procedures that read the old tables now read the register: `796` / `797` (the register procedures take the parish and congregation callers, IN23, IN24), `804` (Parish dashboard and Parish 360 counts), `805` to `808` (delete guards), `809` (Diocese institution report), `810` to `813` (congregation parish view, presence, portal-managed, report). Checked and left alone because they do not read the old lists: `Parish.usp_BaseCommunity_Manage`, `usp_MinistryMember_Manage`, `usp_ParishProgram_Manage` (512), `Congregation.usp_Parish_Manage` (545), `dbo.usp_CongregationAbsence_Manage` (303).
- Step 3: `814` drops `Parish.Institution`, `Parish.InstitutionMember`, `dbo.CongregationWork`, `dbo.CongregationWorkType`, their procedures (`Parish.usp_Institution_Manage`, `Parish.usp_InstitutionMember_Manage`, `dbo.usp_CongregationWork_Manage`, `Congregation.usp_Work_Manage`) and the columns `WorkId` / `ParishInstitutionId`.
- API and pages: the Parish and Congregation APIs call the shared register (Institution 10 and InstitutionParish 4 actions each); the Parish InstitutionMember feature and the Congregation Work feature and the Diocese congregation Work controllers are removed; the Parish Institutions page has the tabs Owned, Lies In, Supported and the details page (Profile, Supporting Parishes, Administrators; the office bearers card is gone); the Congregation menu row 8 Works is Institutions (`798`); the Diocese Congregation Details tab Works is a read-only Institutions tab. No import page on the Parish and Congregation portals yet (IN28). Architecture notes: `.claude/architecture/{Diocese,Parish,Congregation}/backend.md`.

### 5.5 Staff tracking (IN29, IN30)

Every table hangs off `dbo.InstitutionStaff.Id` (`StaffId`), so the tracking follows the person in that institution; a person in two institutions has separate records in each. Documents follow the rules of `dbo.InstitutionDocument` (PDF, JPEG, PNG up to 5 MB, server-named, under the service's own portal folder below the common `Doc_BasePath`).

| Table | Columns (besides the common ones) |
|---|---|
| `Institution.SafeEnvironmentRecord` | `StaffId`, `BackgroundCheckOn`, `BackgroundCheckResult` (1 Cleared, 2 Pending, 3 Not Cleared), `TrainingProgram`, `TrainingCompletedOn`, `RenewalDueOn`, file; the status is calculated (Compliant, Due Soon, Expired, Not Cleared) |
| `Institution.StaffCredential` | `StaffId`, `CredentialKind` (1 Licence, 2 Certification, 3 Catechist / Religion Teacher Certification), `CredentialTypeId`, `Number`, `IssuedBy` / issuing state, `Level` (catechist), `Hours` (catechist), `IssuedOn`, `ExpiresOn` (null = does not expire), file |
| `Institution.StaffRecognition` | `StaffId`, `Title` (for example "25 Years Of Service"), `AwardedBy`, `AwardedOn`, `Note` |
| `Institution.StaffExit` | `StaffId` (one row), `ExitOn`, `ExitReasonId`, `EligibleToRehire`, `Note`; saving it sets the staff row's `DateTo`, `IsActive = 0` and the login off, in one transaction |
| Lookups | `Institution.CredentialType` (State Teaching Licence, Registered Nurse Licence, Licensed Practical Nurse, CPR / First Aid, Food Safety, Catechist Basic, Catechist Advanced, Master Catechist, Other), `Institution.ExitReason` (Resigned, Retired, Contract Ended, Reassigned By Congregation, Dismissed, Deceased, Other) |

**Role And Position History** needs no new table: it is the staff rows of the person in the institution (`dbo.InstitutionStaff`, one row per role with `DateFrom` / `DateTo`), shown as a timeline. **Years Of Service** is calculated from the same rows (the gaps excluded). A role change ends the current row and adds a new one, so history is never overwritten. A religious assigned by the congregation (IN25) gets the same tracking; their role history and exit come from the congregation's assignments, read only.

## 6. Sign-in

```
Diocese / Parish / Congregation portal                    Institution portal (new)
  Create institution  ─── Admin account + invitation ──►  Admin sets password, signs in
                                                            adds staff; Can Sign In on a staff row
                                                            ─── account + invitation ──► staff signs in
```

- **Invitation:** creating an institution creates its first Admin account (IN8). In the portal the Admin adds staff and switches Can Sign In on for anyone with an e-mail (IN10). Forgot password, reset by the Admin and deactivate work as in the Congregation portal.
- **Several institutions:** through CFR, the institution clicked in the CFR hub is the one opened, and changing institution is done in CFR; signed in directly, a person with more than one institution chooses one from a list after sign-in. No switcher in the portal header (IN19).
- **My Profile, Change Password** in the portal (IN20).
- **Closing or deleting** an institution deactivates all its logins (IN21).
- **CFR:** not in this module (IN13).
- **Schools and the school software: no link** (owner, 2026-11-25). CFR gives a person access to the school software by their e-mail, automatically. The register records schools like any other institution, keeps no school-software id and never calls the school software.

## 7. API and pages

| Service | What it gets |
|---|---|
| **Institution** (new, port 5091 (5088 is the Report service, 5089 the Seminary service, 5090 the JobPortal service), gateway `/institution`) | sign-in, set and forgot password, profile, staff (with Can Sign In), access given by the Admin (IN9), staff tracking (IN29, IN30), documents, dashboard |
| **Diocese** (DPCommon) | Institutions menu: every institution in the diocese (filters by sponsor and type), create / edit diocese-sponsored and independent ones, view the others, **Institutions import** (IN28); reports |
| **Parish** (DPCommon) | the Institutions page reads the register: create / edit its own, view those located in it or supported by it |
| **Congregation** | the Works tab becomes Institutions: create / edit the ones the congregation sponsors |
| **ParishAcutis** | an all-dioceses institution list for the platform admin (read only) |

| App | Pages |
|---|---|
| `institution` (new, dev port **5189**, settled in IN2: the API port 5089 + 100, as every app; this row said 5188, which is the Report API's port + 100; in the F-15 set) | Sign In, CFR launch (`/sso/authorization`), Set Password, Forgot Password, Choose Your Institution (direct sign-in with more than one institution only), Dashboard (with Compliance Renewals), Institution Profile, Staff (with an **Import Staff** button on the list, IN28; no separate menu), Documents, Compliance Renewals, **Job Roles** (IN32), My Profile, Change Password. **Staff Details** tabs (IN29): Profile, Role History, Safe Environment, Licences And Certifications, Catechist Certification, Recognition, Exit, **Access** (Admin only, IN9). A staff member sees only the menus the Admin gave them (IN9) |
| `diocese`, `parish`, `congregation` | Institutions list and form (one shared module driven by the sponsor kind), Institutions Import |
| `parish-acutis` | Institutions (read only) |

### 7.1 IN2 as built (2026-12-01 / 02; not applied to a database, not run in a browser)

Phase files: `.claude/phases/Institution/phase-2-portal-foundation/` (`PHASE.md` decisions D1 to D17, `LOG.md`). Code notes: `.claude/architecture/Institution/{backend,endpoints,database,objects,frontend,pages}.md`.

- **Service** `CatholicConnect.Institution`, port 5089, gateway `/institution`, Swagger document and log name `Institution`, its own token audience `CatholicConnect.Clients.Institution` (a staff or congregation token is refused, and an institution token is refused everywhere else). 11 endpoints: `Authentication` (`SignIn`, `AuthenticateLaunch`, `ForgotPassword`, `SetPassword` anonymous and rate limited; `GetInstitutions`, `SelectInstitution`, `GetSession`, `ChangePassword`), `Profile` (`GetProfile`, `UpdateProfile`), `Menu` (`GetMenu`).
- **Sign-in (section 6, IN19):** one e-mail is one account (`dbo.UserDetails`, flag `HasInstitutionPortalAccess`), one `Institution.InstitutionUser` row per institution (role 1 Institution Admin / 2 Staff). A person may sign in only with an active link to a live, active, open institution. With more than one institution, the sign-in answers a short-lived choice token (10 minutes, `InstitutionPortal:ChoiceTokenMinutes`) and the Choose Your Institution list; the chosen institution is in the token, and every request re-reads the link. A CFR launch opens the institution named by the launch (`entityId`).
- **Invitation (IN8):** creating an institution with a first Admin in the Diocese, Parish or Congregation portal invites that Admin after the save: a new account gets a set-password link valid 7 days, an existing account gets the access and a sign-in link (its password is not touched). A failed invitation never undoes the institution. Mail is off until SMTP values are supplied.
- **Owner side (security review):** the Diocese, Parish and Congregation portals can revoke the portal access of the Admin (or of one staff row) and name a new Admin (`RevokeInstitutionAdministrator`, `ReplaceInstitutionAdministrator`; the owner scope is checked inside the procedure). No page offers them yet.
- **Closing or deleting** an institution switches all its logins off in the same transaction; reopening does not switch them on (IN21). The portal flag of an account with no login left is cleared.
- **Menu and rights (IN9):** the menu of section 9 item 2 plus Job Roles (IN32) and Compliance Renewals (IN29): `Doc/Frontend/MENUS.md` section 5A. Admin: every entry; Staff: My Profile and Change Password; the Admin's per-person View / Manage is stored in `Institution.UserModuleAccess` (its Access tab is IN3).
- **App** `institution` (dev port 5189): Sign In, Choose Your Institution, Forgot Password, Set Password (invitation and forgot-password link), CFR launch, Dashboard (welcome and institution card), My Profile, Change Password; "Coming Soon" pages for Institution Profile, Staff, Documents, Job Roles and Compliance Renewals until IN3 / IN5.
- **Scripts** 815 to 823, written, not applied (`Source/Database/2.Script/README.md`).

### 7.2 IN4 and IN5 as built (2026-12-02 to 04; not applied to a database, not run in a browser)

Phase files: `.claude/phases/Institution/phase-4-reports-and-dashboards/` and `phase-5-staff-tracking/` (`PHASE.md` decisions A1 to A9 and T1 to T10, `LOG.md`, `TEST.md`). Code notes: `.claude/architecture/Institution/*`, the `endpoints.md` of Diocese, Parish, Congregation and ParishAcutis.

- **Owner Institution Report (IN4):** one shared read procedure `dbo.usp_InstitutionReport_Get` (831) for the three owner portals, with the owner scope of 823 (diocese: every institution of the diocese; parish: owned, located in or supported by the parish and its missions; congregation: kind 3 of its presences). Columns: name, code, type, owner, diocese, located-in parish, head (the earliest current staff person whose job role is in the Head category, IN32), current staff, staff who can sign in, dates, status; names and roles only, no staff contact data. Pages: Diocese `/reports/institutions` (menu 74 under General Reports), Parish `/institution-report` (menu 128 under General Reports), Congregation `/institution-report` (View Report on the Institutions page, no new menu entry); export of the whole filtered list; a dashboard card in each portal, shown only with the report right.
- **Acutis (IN4):** `Institutions` (menu 18, Administration): the platform admin's read-only list of every diocese's institutions with filters, a details page and a dashboard card (`ParishAcutis.usp_Institution_Get`, 835; indexes 834).
- **Staff tracking (IN5, IN29, IN30):** the Staff Details tabs Role History (with Years Of Service, gaps excluded), Safe Environment (status Compliant / Due Soon / Expired / Not Cleared, one record per person), Licences And Certifications, Catechist Certification, Recognition (milestones 5 / 10 / 25 years suggested, the Admin confirms) and Exit (ends the person's current roles and switches the login off; only the Admin records or edits the exit of a person who was Admin or could sign in). The records follow the person, not the staff row, so a role change keeps them. Copies (PDF, JPEG, PNG, at most 5 MB) are served only through the record's own right. Rights: Safe Environment = feature 11, Licences And Certifications = 12 (grantable on the Access tab, no sidebar entry); Role History, Recognition and Exit = Staff (3).
- **Compliance Renewals (IN5):** the page `/compliance-renewals` (feature 6: overdue items and those due within 30, 60 or 90 days) and the dashboard card; a daily reminder job (off by default, `ComplianceReminder:Enabled`) mails each institution's Admins and the persons with the right on 6, 11 or 12 (unlocked accounts only) once per threshold (90, 60, 30 days and the due day).
- **Owner Safe Environment Compliance (IN5):** `dbo.usp_InstitutionCompliance_Get` (847), opened from the Institution Report in each owner portal: per institution the counts of current staff who are compliant, due soon, expired or not cleared, never a person's name or date (IN30). The safe-environment record is `dbo.InstitutionSafeEnvironment` (in `dbo`, IN11, because the owners read its status; section 5.5 named it `Institution.SafeEnvironmentRecord`).
- **Scripts** 831 to 833, 834 to 836 (IN4) and 837 to 847 (IN5), written, not applied; 673 to 676, 680, 681 and 693 to 695 are not used, and the gaps are closed by renumbering just before the merge to `dev`.
- **Open:** apply the scripts and run the checks (no database check for IN4 yet); the owner checks (a Parish user without a parish is answered with the diocese scope; Compliance Renewals shows Safe Environment and credential items to feature 6 regardless of 11 and 12); the Congregation API does not yet register the report services; the old Diocese institution report (`Diocese.usp_Report_Manage` action 7) is to be removed.

## 8. Phases (each built, tested and closed before the next)

| Phase | Content | State (2026-12-04, `.claude/phases/Institution/PHASES.md`) |
|---|---|---|
| IN0 | Register and Diocese pages: lookups, `dbo.Institution`, `InstitutionParish`, `InstitutionStaff`, documents; Diocese Institutions menu (create diocese-sponsored and independent, view all); owner fields (IN22), similar-name check (IN26), menu rights (IN27), Institutions import (IN28) | In Progress (scripts 619 to 626 not applied) |
| IN1 | The switch-over: Parish and Congregation pages read the register (no data moved: test data only); assignment kinds 2 and 3 joined; assigned religious as staff rows (IN25); Parish (missions included, IN24) and Congregation pages (presence rule, IN23) read the register | Built (not applied) |
| IN2 | Institution service and portal foundation: the ninth service, sign-in, the Admin invitation on create, the institution chosen at sign-in (CFR launch or the Choose Your Institution list, IN19), My Profile and Change Password (IN20), menu and rights, the `institution` app | Built (not applied) |
| IN3 | Institution portal screens: profile (institution fields only, IN22), Job Roles (IN32), staff with Can Sign In (assigned religious read only, IN25), Import Staff button on the Staff list (IN28), the Access tab (IN9), documents, dashboard; closing deactivates the logins (IN21) | In Progress (built, scripts 824 to 830 not applied) |
| IN4 | Reports and dashboards (Diocese, Parish, Congregation, Acutis) | **Built** (scripts 831 to 833 and 834 to 836 not applied; not tested on a database or in a browser) |
| IN5 | Staff tracking (IN29, IN30): the tables of section 5.5, the Staff Details tabs, Compliance Renewals (dashboard card, page and reminder e-mails); the owner's report of safe-environment compliance across its institutions | **Built** (scripts 837 to 847 not applied; not tested on a database or in a browser) |

## 9. PL answers (2026-11-25) and what is still open

| # | Question | Answer |
|---|---|---|
| 1 | CFR product and organisation type | Institution is a new CFR organisation type like Diocese and Parish; **another developer does it** (IN13) |
| 2 | Link to the school software | **No link.** CFR gives access to the school software by the user's e-mail automatically (section 6) |
| 3 | Companies | **A record only**, like every institution (IN14) |
| 4 | Who can log in | **Every staff member** (IN10, IN15) |
| 5 | Independent institutions | **Possible**, only Catholic institutions (IN16) |
| 6 | Students | **Out of scope**, school software only (IN17) |

Still open:

1. ~~Default rights of the Staff role~~: settled (PL, 2026-11-26): only My Profile; the Admin gives access per person and module (IN9).
2. Raised 2026-11-25; **the proposals in brackets are the decisions in force from 2026-11-27** (owner: build with the proposed defaults, review at each phase): changing the owner (the diocese only); an owner parish closed or merged, or a congregation withdrawn (institutions flagged "Owner Closed", the diocese names a new owner); when an institution may be deleted (refused with current staff or a current assignment: close it instead); who sees staff personal data (the owner and the institution; the diocese names and roles only); the portal menu (Dashboard, Institution Profile, Staff, Documents, My Profile); the dashboard content; the document types (Charter / Articles, Bishop's Recognition, Sponsorship Agreement, Licence, Accreditation Certificate, Other); the e-mail texts and sender (as the Congregation portal); change history (last change only, as elsewhere).

3. Staff tracking, raised 2026-11-26 (proposals in brackets): daily attendance (later, with the PL, IN31); who sees a staff member's tracking besides the Admin and those given access (the owner sees safe-environment status only, for its compliance report); whether reminder e-mails go to the Admin, those with access to the module, the person, or all (the Admin and those with access, at 90, 60 and 30 days and on the day; the person too if the PL wants); whether a religious assigned by the congregation may be tracked by the institution or by the congregation (the institution, for its own compliance); the lookup lists of section 5.5; recognition by milestone (5, 10, 25 years suggested automatically, the Admin confirms).

4. Job roles, raised 2026-11-27 (IN32; proposals in brackets, in force as defaults; the seminary starter list is dropped with IN18): the starter list of each type (as IN32; or every institution starts empty); the category list (the ten of IN32).

5. Raised 2026-12-01 (IN1, for the owner): the congregation role (`RoleId`) of a kind 2 "Institution" assignment is derived from the chosen job role with fixed ids inside scripts 801 / 802 (Principal 11, Chaplain 10, Teacher 12, Nurse 14, Pastoral Associate 15, DRE 16, Administrator 13 for the other heads, else Other 19). Keep it, or move the mapping into data (review suggestion: a `CongregationRoleId` column on `Institution.JobRoleTemplate`). Also open from IN1: the Institutions import of the Parish and Congregation portals (IN28) is not built; the staff rows are not ended when a member is unlinked from the congregation; the congregation report still says "Works".

6. Raised 2026-12-02 (IN2, open design question for the owner): an existing account invited to an institution (IN19) gets the access at once and an "access granted" mail. **Should that access wait for the holder's acceptance through a one-time link?** Options: (a) keep as built (access at once, the mail informs); (b) the institution link stays pending until the holder accepts it through a one-time link (the sign-in ignores a pending link); (c) a hybrid of the two (for example pending only when the account already belongs to another portal or institution, at once otherwise).

7. Raised 2026-12-02 (IN2): the security review added the owner-side revoke and replace of the Admin (section 7.1), although the paragraph below records that the owner left "naming a new Admin" out on 2026-11-25. To be confirmed by the owner (keep the two actions, or remove them).

Considered and left out by the owner (2026-11-25): the owner resending the invitation or naming a new Admin, a Resend Invitation button for an expired link, and an Acutis reset of an institution's Admin. Until then a locked-out institution is helped through Forgot Password or by another Admin of the same institution.
