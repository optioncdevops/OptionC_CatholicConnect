# Job Portal - design and decisions

A new module, not a legacy migration: the legacy CHMS has no job portal, only the "Job Opportunities" and "Workforce Development" boxes of the CHMS chart. The external "Job Portal Simple Guide" is **not** used (owner, 2026-12-03); this design comes from our own system and from what common job platforms (LinkedIn and others) offer, kept to what suits a closed church ecosystem (owner request 2026-12-03). Phase plan and status: `.claude/phases/JobPortal/PHASES.md`. Flow diagram (private page): https://claude.ai/artifact/DF7qi2EvcqQB5neJMYKPH1.

Target: service `CatholicConnect.JobPortal` (port 5090, gateway `/job-portal`), app `job-portal` (port 5190), schema `JobPortal` in `optionccom_parish` (script `672`), read-only reads of `optionccom_ed` for organizations and their users.

## 1. What it is

Job Portal is a SaaS product under CFR, like Event and Donor: people open it from the CFR hub, it has its own app and its own sign-in by CFR launch. Dioceses, parishes and organizations post jobs; people who already belong to our ecosystem see the jobs aimed at them, keep a profile and apply.

**The main feature (owner, 2026-12-03): the poster decides who can see each job.**

## 2. Decisions

| Id | Decision | Source |
|---|---|---|
| JP-D1 | Own app and CFR launch sign-in (`{app}/sso/authorization` -> `Authentication/AuthenticateLaunch` -> EDCommon `CfrLaunchClient`), not screens inside the Diocese, Parish or Donor apps | Owner 2026-12-03 |
| JP-D2 | Only people inside the ecosystem may enter: the CFR e-mail must match an existing account of our system. A CFR login with no account is turned away. There is no public access; "Everyone" means everyone inside the ecosystem | Owner 2026-12-03 |
| JP-D3 | A Diocese Admin may show a job to its own diocese and to any other dioceses, and to chosen deaneries or parishes in them | Owner 2026-12-03 |
| JP-D4 | An Organization Admin may show a job to any dioceses, and to chosen deaneries or parishes in them | Owner 2026-12-03 |
| JP-D5 | Which roles may post: **on hold**, the owner supplies the list. Until then the rule is data, not code (`JobPortal.PosterRole`) with the JP-Q1 proposal, so the owner's answer is a seed-row change | Owner 2026-12-03 (hold); proposal ours |
| JP-D6 | Visibility is checked on the server on every list, job page, file download, share link, alert and apply; a job the seeker may not see answers "not found" | Ours (business rules on the server) |
| JP-D7 | The seeker's diocese, deanery and parish are read from their account at every sign-in and kept in the token; Job Portal keeps no copy of the parish records, only its own profile (JP-D13) | Ours |
| JP-D8 | Own JWT audience `CatholicConnect.JobPortal`, so no other service's token is accepted (the lesson of the Donor phase 8 review) | Ours |
| JP-D9 | The hierarchy used is only what our system holds (dioceses, vicariates as deaneries, parishes, institutions, congregations, ministry bodies). Auxiliary bishops, episcopal vicars, the tribunal and deacons are not in our system and are not used; a Curia office is typed on the job as text | Alignment check 2026-12-03 |
| JP-D10 | Mail stays off (`SMTPMailConfig:SendMailFlag = 0`) until the owner provides values; every notice is also shown in the app | Standing rule |
| JP-D11 | Resumes and attachments are files under the service's own `ApplicationFilePath:Doc_BasePath`, downloaded only through the API after the visibility / ownership check | Standing rule |
| JP-D12 | **Jobs outside the seeker's own place** (owner request 2026-12-03) are offered without breaking the main rule: a seeker names up to 5 "Places I would work" (dioceses, deaneries, parishes); a job aimed at such a place is shown to them **only when the poster ticked "Also open to people who want to work here"** on that job (off by default). The poster keeps control | Owner request; the form is ours, to confirm (JP-Q6) |
| JP-D13 | **Stored profile** (LinkedIn-style, private): headline, about, experience, education, skills, certifications, languages, résumé library (up to 5 files, one default), job preferences. Posters see it **only** when the seeker applies to their job or turned on "Open to Work" (JP-D16). An application keeps a snapshot of the profile and a copy of the résumé, so later edits do not change what was sent | Owner request 2026-12-03 |
| JP-D14 | **Verified from our system:** facts already in our records (parishioner of a parish, member of a ministry body or congregation, a clergy or staff role) are shown on the profile as "Verified" badges, read live, never typed by the seeker; the seeker chooses which to show | Ours: what a closed ecosystem offers that open platforms cannot |
| JP-D15 | **Saved jobs, recently viewed, job alerts and "Jobs for You"** follow the visibility rule: a saved job or alert result the seeker may no longer see disappears from their lists | Owner request 2026-12-03 |
| JP-D16 | **Open to Work and Talent Search:** a seeker aged 18 or over may turn on "Open to Work"; a poster may then search those seekers, **only inside the places the poster may target**, and invite one to apply to an open job. Seekers under 18 (date of birth in `Parish.Member`) may apply but are never listed in Talent Search | Ours (safeguard for minors in the same change, standing rule) |
| JP-D18 | **The job post** carries what the common job boards carry (section 3.4): a cover photo, title, structured description, workplace type, location, experience and education level, skills, openings, salary range (shown or hidden), start and closing dates, a contact person and an optional job-description file. Preview before publishing, publish now or on a date | Owner request 2026-12-03 |
| JP-D19 | **Two ways to apply, chosen per job** (as LinkedIn's "Easy Apply" / "Apply on company website"): (1) **Apply in Job Portal** (default) with the job's application form; (2) **Apply on the employer's website**: an `https` link only, shown only to seekers who may see the job, opened after a "You are leaving Job Portal" notice; Job Portal counts the clicks and the seeker may mark "I applied" to track it in My Applications. With (2) the poster gets no applicants list, messages or interviews in Job Portal for that job | Owner request 2026-12-03 |
| JP-D20 | **Application form builder per job:** the poster chooses whether a résumé and a cover letter are Required, Optional or Hidden, and adds questions of 9 kinds (short text, long text, yes / no, single choice, multiple choice, number, date, file, link), each Required or not, a choice question may screen out ("not qualified" when answered X). Reusable **form templates** per employer. Answers are stored by question id and option id, typed, never by position (the Donor survey lesson). Once the first application arrives, existing questions are locked; the poster may only add optional questions | Owner request 2026-12-03 |
| JP-D21 | **Images and files are checked on the server:** cover photo and logo JPEG, PNG or WebP up to 2 MB, checked by content (not by the file name), stored under `Doc_BasePath` and served through the API; a job without a photo shows the employer logo, else a default image per category. Résumés and attached files PDF, DOC, DOCX up to 5 MB | Ours (security-review rules for files) |
| JP-D17 | Left out on purpose: connections and followers, a feed or posts, endorsements, seeker-to-seeker messages, public profiles, paid features, salary insights, automatic résumé scoring. Reasons: a closed church ecosystem, the privacy of parishioners and minors, no moderation team | Ours |

Open (asked, not decided; the build waits only where the plan says so):

| Id | Question | Proposal |
|---|---|---|
| JP-Q1 | Which roles may post (JP-D5) | Diocese: Admin (1); Parish: Admin (1) or Pastor (6); Organization: Admin (2 in `optionccom_ed`) |
| JP-Q2 | Groups ("Who"): may a job be limited to groups as well as places? | Yes, optional, phase JP8 |
| JP-Q3 | Institutions: until institutions have their own portal, does the sponsoring diocese, parish or congregation post their jobs? | Yes |
| JP-Q4 | Which accounts count as "in the ecosystem" | An active `dbo.UserDetails` account in `optionccom_parish` (clergy, religious, staff, a parishioner with a sign-in row), an active parishioner `Parish.Member` or family `Parish.Family` e-mail with no sign-in row, an active user of `optionccom_ed` (organization users). Built this way in JP0. Point for the owner (JP0 security review): a family e-mail signs in as the family's **head member**, so whoever reads the family mailbox (a spouse, a teenager) acts as the head in Job Portal; the alternative is to match only a member's own e-mail |
| JP-Q5 | CFR product | The CFR team supplies a Job Portal product, its client id and secret (`CfrSync:{ClientId,ClientSecret}` of the JobPortal settings, user secrets / environment), confirmation that CFR verifies the e-mail before it issues a launch code (Job Portal trusts that e-mail; JP0 refuses a non-ASCII one) and the redirect `{app}/sso/authorization` per environment |
| JP-Q6 | Jobs outside the seeker's place (JP-D12): is the poster's opt-in tick the right form, and off by default? | Yes, off by default |

## 3. People and features

### 3.1 Portal roles

| Portal role | Who (derived at sign-in, never chosen by the browser) |
|---|---|
| Diocese Poster | an account of a diocese whose role is in the poster list for the diocese |
| Parish Poster | an account of a parish whose role is in the poster list for the parish |
| Organization Poster | an organization user of `optionccom_ed` whose role is in the poster list for organizations |
| Job Seeker | any matched account (JP-Q4); a poster is also a seeker for jobs posted by others |

One e-mail may match more than one account: the sign-in returns the choices and the person picks one ("Choose Your Account"); the token carries the chosen one.

### 3.2 Job seeker

| Feature | Phase |
|---|---|
| Sign in from CFR, Choose Your Account | JP0 |
| My Profile: headline, about, experience, education, skills, certifications, languages; Verified badges (JP-D14) with show / hide; profile completeness | JP3 |
| My Résumés: up to 5 files, one default | JP3 |
| Job Preferences: categories, employment types, places I would work (JP-D12), Open to Work (JP-D16) | JP3 |
| Find Jobs: search, filters (category, type, place, hiring for, posted within, closing soon), sort; jobs aimed at them plus opted-in jobs in their chosen places | JP4 |
| Job page: details, the employer, applicant count, Similar Jobs; Save, Share (link to another member: it opens only for someone who may see the job) | JP4 |
| Saved Jobs, Recently Viewed | JP4 |
| Employer page: about the diocese, parish, institution, congregation or organization, and its open jobs the seeker may see | JP4 |
| Easy Apply: the stored profile and a chosen résumé, a cover note, answers to the job's screening questions; one application per job | JP4 |
| My Applications: status, "Viewed by employer", history, Withdraw while Applied or Shortlisted | JP4 |
| Messages with the poster on each application; interview invitations with Accept / Ask for another time | JP5 |
| Notices: in-app badge and list (and mail when switched on) | JP5 |
| Job Alerts: saved searches, daily or weekly, in-app (mail when switched on) | JP6 |
| Jobs for You: recommended from preferences, profile skills and place | JP6 |
| Invitations to apply from a poster (Talent Search) | JP7 |
| My Dashboard: new jobs for me, applications by status, profile completeness | JP9 |

### 3.3 Poster

| Feature | Phase |
|---|---|
| Employer profile of the unit (about, logo, website) | JP1 |
| Add / Edit Job: the job post of section 3.4, preview, publish now or on a date | JP1 |
| How to apply (JP-D19) and the application form builder with form templates (JP-D20) | JP1 |
| Who can see the job: Everyone or places (JP-D3, JP-D4), "Also open to people who want to work here" (JP-D12) | JP2 |
| My Jobs, Close, Reopen, Duplicate a job; closes by itself on the closing date | JP1 |
| Applicants: list with screening answers, profile snapshot, résumé; Shortlisted -> Selected / Not Selected with notes; "viewed" marked on first open | JP5 |
| Messages and interview scheduling (date, time, place or online link, note) | JP5 |
| Talent Search of Open to Work seekers in reach; Invite to Apply | JP7 |
| Groups ("Who") | JP8 |
| Dashboard and reports with XLSX export | JP9 |

### 3.4 The job post (JP-D18 to JP-D21)

| Step of the form | Fields (R = required) |
|---|---|
| 1. Basics | Cover photo; Job Title (R); Hiring For (R: the poster's diocese, parish, a sponsored institution, a congregation, the organization); Curia office (diocese only, text); Category (R, `dbo.InstitutionRoleCategory`); Employment Type (R: Full Time, Part Time, Contract, Temporary, Volunteer, Internship); Number of Openings |
| 2. Description | About the Role (R, rich text, sanitised); Responsibilities; Required Qualifications; Preferred Qualifications; Benefits; Job Description file (optional PDF) |
| 3. Requirements | Experience Level (Entry, Mid, Senior, Director); Education Level; Skills (tags); Languages; Requirements the employer states (for example "Safe environment training", "Valid driver's licence"), free text lines |
| 4. Place and pay | Workplace Type (R: On-site, Hybrid, Remote); Location (R, defaults to the hiring unit's address); Salary From / To, Currency, Per (hour, month, year), Show Salary yes / no |
| 5. Dates and contact | Start Date; Closing Date (R, in the future); Publish (now or on a date); Contact Person (name, shown e-mail or phone, optional) |
| 6. How to apply | Apply in Job Portal + form builder, or Apply on the employer's website + `https` link |
| 7. Who can see it | Audience (JP2) |
| 8. Preview | the job page as a seeker will see it, then Save as Draft or Publish |

A seeker's application in Job Portal: the stored profile (snapshot), the résumé chosen from the library or uploaded, the cover letter (if not Hidden), the answers to the job's questions; the form checks Required answers in the browser and the server checks them again; a screen-out answer still submits, marked "Not qualified" for the poster, who decides.

## 4. Data (schema `JobPortal`, database `optionccom_parish`)

### 4.1 Tables

| Table | Holds | Phase |
|---|---|---|
| `Account` | the person as Job Portal knows them: CFR e-mail, source (1 parish database user, 2 parishioner, 3 organization user), source id, last diocese / vicariate / parish / organization, portal role, date of birth flag (adult yes / no), last sign-in; no password | JP0 |
| `PosterRole` | which role of which source may post for which unit kind | JP0 |
| `EmploymentType` | Full Time, Part Time, Contract, Temporary, Volunteer, Internship | JP0 |
| `Employer` | the about text, logo file and website of a hiring unit (kind + id) | JP1 |
| `Job` | the fields of section 3.4 (cover photo file, description parts as sanitised rich text, levels, workplace type, salary range and its display flag, openings, dates, contact), status (1 Draft, 2 Scheduled, 3 Open, 4 Closed), hiring for (kind + id), Curia office text, apply method (1 in Job Portal, 2 external) and link, résumé / cover letter mode, open-to-movers flag (JP-D12), external click count, posted by, audit, soft delete | JP1, JP2 |
| `JobSkill`, `JobLanguage`, `JobRequirement`, `JobFile` | skills, languages, stated requirements, the job-description file | JP1 |
| `ExperienceLevel`, `EducationLevel`, `WorkplaceType` | lookups, seeded with fixed ids | JP1 |
| `FormTemplate`, `FormTemplateQuestion`, `FormTemplateOption` | an employer's reusable question sets | JP1 |
| `JobQuestion`, `JobQuestionOption` | the job's own form: text, kind (1 to 9), required, order, screen-out option, locked after the first application | JP1 |
| `JobAudience` | one row per place: kind (0 Everyone, 1 diocese, 2 vicariate, 3 parish) and id; JP8 adds group kinds | JP2 |
| `Profile`, `ProfileExperience`, `ProfileEducation`, `ProfileCertification`, `ProfileSkill`, `ProfileLanguage`, `ProfileBadge` (shown / hidden) | the stored profile (JP-D13, JP-D14) | JP3 |
| `Skill` | skill names, seeded and added on use | JP3 |
| `Resume` | the résumé library: file, name, default | JP3 |
| `Preference`, `PreferencePlace` | categories, types, places I would work, Open to Work | JP3 |
| `SavedJob`, `JobView` | saved jobs; recently viewed (last 50) | JP4 |
| `Application` | job, applicant account, cover note, résumé copy, profile snapshot (JSON), status (1 Applied, 2 Shortlisted, 3 Selected, 4 Not Selected, 5 Withdrawn), first viewed at, audit; `UX_Application_JobId_AccountId` | JP4 |
| `ApplicationAnswer`, `ApplicationAnswerOption`, `ApplicationHistory`, `ApplicationFile` | answers by question id (typed value) and chosen option ids, the "not qualified" mark; every status change (append-only); stored files (résumé copy, cover letter, file answers) | JP4 |
| `ExternalApply` | a seeker's click on an external link and their "I applied" mark | JP4 |
| `ApplicationMessage`, `Interview`, `Notice` | messages on an application; interview proposals and answers; in-app notices | JP5 |
| `JobAlert` | a saved search: criteria (JSON), frequency, last run | JP6 |
| `Invitation` | a poster's invitation of a seeker to an open job | JP7 |

Organizations live in `optionccom_ed` (`dbo.Organizations`); an organization id on a job is checked by the service through the second connection, not by a foreign key across databases.

### 4.2 The visibility rule (the main feature)

`JobPortal.fn_VisibleJob(@AccountId, @DioceseId, @VicariateId, @ParishId)` (inline table-valued, set-based) returns the open jobs whose audience has an Everyone row or a row matching the seeker's diocese, vicariate or parish, **plus** the jobs with the open-to-movers flag whose audience matches one of the seeker's `PreferencePlace` rows (JP-D12). Every seeker query (lists, job page, saved jobs, alerts, Jobs for You, share links, apply, files) joins it; the place comes from the token, never from the request. A poster sees their own unit's jobs through the poster queries. JP8 adds: when a job has group rows, the seeker must also be in at least one group. Talent Search (JP7) is the reverse rule: a poster sees Open to Work adults whose place, or a place they would work, is one the poster may target.

### 4.3 What is read, never written

`optionccom_parish`: `dbo.UserDetails`, `dbo.Role`, `dbo.Diocese`, `dbo.Vicariate`, `dbo.Parish`, `Parish.Member`, `Parish.Family`, `dbo.Institution`, `dbo.InstitutionRoleCategory`, the congregations and the ministry bodies (badges, JP8). `optionccom_ed` (read-only second connection `ConnectionStrings:EdConnString`, as ParishAcutis): `dbo.UserDetails`, `dbo.Organizations`.

## 5. Flows

1. **Sign-in.** CFR hub -> `job-portal` `/sso/authorization?code=` -> `POST /job-portal/api/v1/Authentication/AuthenticateLaunch` -> code exchanged with CFR for the e-mail -> e-mail matched (JP-Q4) -> no match: refused; one or more matches: the account chosen -> `JobPortal.Account` refreshed -> Job Portal token (audience JP-D8) with the account id, names, e-mail and portal role only; it ends with the session (the launch plus the token lifetime; switching the account never extends it). The role and places are re-read from the database on every request, and an account whose source user was locked, deleted or changed stops at once (script `675`).
2. **Post a job.** Poster: Draft -> the steps of section 3.4 (details, how to apply and the form, audience, preview) -> Open now, or Scheduled until the publish date -> Closed by hand or when the closing date passes (Scheduled and Closed are read from the dates by the queries, no job needed). The audience may be changed while Open; the change is logged.
3. **Find and apply.** Seeker: Find Jobs / Jobs for You / an alert / a shared link -> job page -> Save, or Easy Apply (profile snapshot, résumé, cover letter, the job's form), or the employer's link (click counted, "I applied" optional) -> My Applications -> Withdraw while Applied or Shortlisted.
4. **Hire.** Poster: applicants -> first open marks "viewed" -> Shortlisted -> interview proposed -> Selected / Not Selected, each with a note in the history; messages both ways; every change is a notice to the seeker.
5. **Alerts.** A background job of the service (off by default, the Donor `RecurringChargeJob` pattern) runs each alert at its frequency, through `fn_VisibleJob`, and writes notices (and mail when switched on).
