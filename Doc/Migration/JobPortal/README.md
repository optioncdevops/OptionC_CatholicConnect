# Job Portal - design and decisions

A new module, not a legacy migration: the legacy CHMS has no job portal, only the "Job Opportunities" and "Workforce Development" boxes of the CHMS chart. The external "Job Portal Simple Guide" is **not** used (owner, 2026-12-03); this design comes from our own system. Phase plan and status: `.claude/phases/JobPortal/PHASES.md`. Flow diagram (private page): https://claude.ai/artifact/DF7qi2EvcqQB5neJMYKPH1.

Target: service `CatholicConnect.JobPortal` (port 5090, gateway `/job-portal`), app `job-portal` (port 5190), schema `JobPortal` in `optionccom_parish` (script `672`), read-only reads of `optionccom_ed` for organizations and their Admins.

## 1. What it is

Job Portal is a SaaS product under CFR, like Event and Donor: people open it from the CFR hub, it has its own app and its own sign-in by CFR launch. Dioceses, parishes and organizations post jobs; people who already belong to our ecosystem see the jobs aimed at them and apply.

**The main feature (owner, 2026-12-03): the poster decides who can see each job.**

## 2. Decisions

| Id | Decision | Source |
|---|---|---|
| JP-D1 | Own app and CFR launch sign-in (`{app}/sso/authorization` -> `Authentication/AuthenticateLaunch` -> EDCommon `CfrLaunchClient`), not screens inside the Diocese, Parish or Donor apps | Owner 2026-12-03 |
| JP-D2 | Only people inside the ecosystem may enter: the CFR e-mail must match an existing account of our system. A CFR login with no account is turned away. There is no public access; "Everyone" means everyone inside the ecosystem | Owner 2026-12-03 |
| JP-D3 | A Diocese Admin may show a job to its own diocese and to any other dioceses, and to chosen deaneries or parishes in them | Owner 2026-12-03 |
| JP-D4 | An Organization Admin may show a job to any dioceses, and to chosen deaneries or parishes in them | Owner 2026-12-03 |
| JP-D5 | Which roles may post: **on hold**, the owner supplies the list. Until then the rule is data, not code (section 4.2) with the proposal below, so the owner's answer is a seed-row change | Owner 2026-12-03 (hold); proposal ours |
| JP-D6 | Visibility is checked on the server on every list, job page, file download and apply; a job the seeker may not see answers "not found" | Ours (rule: business rules on the server) |
| JP-D7 | Job Portal keeps no copy of the people: the seeker's diocese, deanery and parish are read from their account at every sign-in and kept in the token | Ours |
| JP-D8 | Own JWT audience `CatholicConnect.JobPortal`, so no other service's token is accepted (the lesson of the Donor phase 8 review) | Ours |
| JP-D9 | The hierarchy used is only what our system holds (dioceses, vicariates as deaneries, parishes, institutions, congregations, ministry bodies). Auxiliary bishops, episcopal vicars, the tribunal and deacons are not in our system and are not used; a Curia office is typed on the job as text | Alignment check 2026-12-03 |
| JP-D10 | Mail stays off (`SMTPMailConfig:SendMailFlag = 0`) until the owner provides values; the portal shows the same notices in the app | Standing rule |
| JP-D11 | Resumes and attachments are files under the service's own `ApplicationFilePath:Doc_BasePath`, downloaded only through the API after the visibility / ownership check | Standing rule |

Open (asked, not decided; build waits only where the phase says so):

| Id | Question | Proposal |
|---|---|---|
| JP-Q1 | Which roles may post (JP-D5) | Diocese: Admin (1); Parish: Admin (1) or Pastor (6); Organization: Admin (2 in `optionccom_ed`) |
| JP-Q2 | Groups ("Who"): may a job be limited to groups as well as places? | Yes, optional, phase JP5 |
| JP-Q3 | Institutions: until institutions have their own portal, does the sponsoring diocese, parish or congregation post their jobs? | Yes |
| JP-Q4 | Which accounts count as "in the ecosystem" | An active `dbo.UserDetails` account in `optionccom_parish` (clergy, religious, staff, a parishioner with a sign-in row), an active parishioner `Parish.Member` or family `Parish.Family` e-mail with no sign-in row, an active user of `optionccom_ed` (organization users) |
| JP-Q5 | CFR product | The CFR team supplies a Job Portal product, its client id and secret (`CfrSync:JobPortal:{ClientId,ClientSecret}`, user secrets / environment) and the redirect `{app}/sso/authorization` per environment |

## 3. People and roles inside Job Portal

| Portal role | Who (derived at sign-in, never chosen by the browser) | Can do |
|---|---|---|
| Diocese Poster | an account of a diocese whose role is in the poster list for the diocese | post for the diocese, its institutions; audience per JP-D3 |
| Parish Poster | an account of a parish whose role is in the poster list for the parish | post for the parish, its institutions; audience: own parish, own deanery, own diocese, or everyone |
| Organization Poster | an organization user of `optionccom_ed` whose role is in the poster list for organizations | post for the organization; audience per JP-D4 |
| Job Seeker | any other matched account (JP-Q4) | see the jobs aimed at them, apply, follow their applications |

A poster is also a seeker for jobs posted by others. One e-mail may match more than one account: the sign-in returns the choices and the person picks one ("Choose your account", like the Choose Your Institution screen of the Institution plan); the token carries the chosen one.

## 4. Data (schema `JobPortal`, database `optionccom_parish`)

### 4.1 Tables

| Table | Holds | Notes |
|---|---|---|
| `JobPortal.Account` | the person as Job Portal knows them: CFR e-mail, source (1 parish database user, 2 parishioner, 3 organization user), source id, last diocese / vicariate / parish / organization, portal role, last sign-in | refreshed at every sign-in (JP-D7); the key the other tables point to; no password |
| `JobPortal.PosterRole` | which role of which source may post for which unit kind (diocese, parish, organization) | seed rows = JP-Q1 proposal; the owner's answer changes rows only |
| `JobPortal.EmploymentType` | Full Time, Part Time, Contract, Temporary, Volunteer, Internship | lookup, seeded with fixed ids |
| `JobPortal.Job` | title, description (rich text, sanitised), category (`dbo.InstitutionRoleCategory`), employment type, location, salary text, closing date, status (1 Draft, 2 Open, 3 Closed), hiring for (kind + id: diocese, parish, institution, congregation, organization), Curia office text, posted by, audit columns, soft delete | `IX_Job_Status_ClosingDate`, `IX_Job_HiringFor` |
| `JobPortal.JobAudience` | one row per place: kind (0 Everyone, 1 diocese, 2 vicariate, 3 parish) and id; JP5 adds group kinds | `IX_JobAudience_Kind_TargetId (JobId)`; the visibility rule reads only this |
| `JobPortal.Application` | job, applicant account, cover note, resume file, status (1 Applied, 2 Shortlisted, 3 Selected, 4 Not Selected, 5 Withdrawn), audit | `UX_Application_JobId_AccountId` (one application per job) |
| `JobPortal.ApplicationHistory` | every status change: from, to, by, when, note | append-only |
| `JobPortal.ApplicationMessage` | messages between poster and applicant on one application | the only way they talk inside the portal |
| `JobPortal.ApplicationFile` | resume and attachments: stored name, original name, size, type | files under `Doc_BasePath` |

Organizations live in `optionccom_ed` (`dbo.Organizations`); `Job.HiringForId` of an organization is checked by the service through the second connection, not by a foreign key across databases.

### 4.2 The visibility rule (the main feature)

`JobPortal.fn_VisibleJob(@AccountDioceseId, @AccountVicariateId, @AccountParishId)` (inline table-valued, set-based) returns the open jobs whose audience has an Everyone row or a row matching the seeker's diocese, vicariate or parish. Every seeker query joins it; the seeker's place comes from the token (`UserContextData`), never from the request. A poster sees their own unit's jobs through the poster queries, not through this function. JP5 adds: when a job has group rows, the seeker must also be in at least one group.

### 4.3 What is read, never written

`optionccom_parish`: `dbo.UserDetails`, `dbo.Role`, `dbo.Diocese`, `dbo.Vicariate`, `dbo.Parish`, `Parish.Member`, `Parish.Family`, `dbo.Institution`, `dbo.InstitutionRoleCategory`, the congregations and the ministry bodies (JP5). `optionccom_ed` (read-only second connection `ConnectionStrings:EdConnString`, as ParishAcutis): `dbo.UserDetails`, `dbo.Organizations`.

## 5. Flows

1. **Sign-in.** CFR hub -> `job-portal` `/sso/authorization?code=` -> `POST /job-portal/api/v1/Authentication/AuthenticateLaunch` -> code exchanged with CFR for the e-mail -> e-mail matched (JP-Q4) -> no match: refused; one or more matches: the account chosen -> `JobPortal.Account` refreshed -> Job Portal token (audience JP-D8) with account id, portal role, diocese, vicariate, parish, organization.
2. **Post a job.** Poster: Draft -> fill -> pick the audience -> Open (closing date in the future) -> Closed by hand or when the closing date passes (read as closed by the queries, no job needed). The audience may be changed while the job is Open; the change is logged.
3. **Find and apply.** Seeker: list (paged, searched, filtered by category, type, place) -> job page -> apply (cover note, resume) -> My Applications -> Withdraw while Applied or Shortlisted.
4. **Decide.** Poster: applicants of a job -> Shortlisted -> Selected / Not Selected, each with a note in the history; messages on the application both ways; the seeker sees the status and the messages.
