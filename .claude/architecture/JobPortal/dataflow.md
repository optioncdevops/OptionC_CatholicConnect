# JobPortal - Data flow

> **Scope:** the data flow of the Job Portal (API 5090, gateway `/job-portal`, app `Source/Frontend/job-portal` 5190): who posts what, what a seeker sees, how an application travels, and what each page reflects. Companion notes: `backend.md`, `database.md`, `frontend.md` in this folder (they cover phases JP0-JP7 only; JP8 groups and JP9 dashboards/reports are in the code and in `.claude/phases/JobPortal/phase-8-groups/PHASE.md`, `phase-9-dashboards/PHASE.md`, `PHASES.md`). Where notes and code disagree the code wins.

## 1. How to read this file

- **Chain** = `Page (route, button) -> endpoint (Controller/Action) -> procedure + ActionId -> table(s) -> appears on Page B because ...`.
- Legend: **W** = the one page that writes the entity; **R** = read-only page that reflects it; `usp_X n` = `JobPortal.usp_X_Manage` with `@ActionId = n` (a `DefaultNumber` member); "script NNN" = `Source/Database/2.Script/NNN_*.sql` (numbers repeat across schemas: 796 x3, 702 x2, 797 x2, 881 x3; grep the name).
- Two kinds of user, set by the token claim `PortalRole`: 1 Seeker, 2 Diocese Poster, 3 Parish Poster, 4 Organization Poster. Posters see routes inside `PosterOnly`, seekers inside `SeekerOnly` (`Source/Frontend/job-portal/src/app/routes`). Backend filters `[PosterAccess]` / `[SeekerAccess]` mirror that.
- Identity is derived from the shared platform data by `JobPortal.fn_AccountCurrent` (reads `dbo.UserDetails`, `Parish.Member`, `Parish.Family`, `dbo.Parish`, `dbo.Vicariate`, `dbo.Diocese`); the posting unit by `fn_PosterUnit` / `fn_PosterHiringUnit`; what a seeker may see by `fn_VisibleJob` (JP8 adds `fn_AccountGroup`). Token audience `CatholicConnect.JobPortal`.
- Menu is built IN THE APP (`menuForRole` in `modules/sign-in/utils/signInUtils.ts`), not from the server. Ids: common 1 Overview, 2 Dashboard, 16 Notices; poster 3 Hiring, 4 My Jobs, 15 Applicants, 19 Talent Search, 20 Sent Invitations, 22 Reports, 6 Form Templates, 5 Employer Profile; seeker 7 Seeker, 8 My Profile, 9 My Resumes, 10 Job Preferences, 11 Find Jobs, 17 Jobs For You, 18 Job Alerts, 12 Saved Jobs, 13 Recently Viewed, 14 My Applications, 21 My Invitations.
- Cache: each hook module invalidates its own key root (`jobKeys.all`, `applicantKeys.all`, `applicationKeys.all`, `jobSearchKeys.all`, `talentKeys.all`, `noticeKeys.all`, and so on); `staleTime` 30 s, no refetch on focus; some detail queries use `refetchOnMount: 'always'`; the notice bell polls every 60 s; dashboards have their own keys and `DASHBOARD_LIMITS.staleTimeMs`.

## 2. Core entities and owners

| Entity | Tables (schema `JobPortal`) | The ONE write page (route, action) | Procedure / ActionId (latest script) | Where else it shows (read only) |
|---|---|---|---|---|
| **Job post** | `Job`, `JobSkill`, `JobRequirement`, `JobLanguage`, `JobView`, `JobLease`, cover and description files | `/add-job`, `/edit-job` (W: `Job/SaveJob` 1, `UpdateJob` 2, `DeleteJob` 3); `/job-details` buttons Publish 6, Close 7, Reopen 8, Duplicate 9, cover 10, file 11 | `usp_Job_Manage` (691-698, 771, 778, **913** DuplicateTitle); options 12; list 5 | `/my-jobs`, `/job-details` (R for posters); seekers see it only when published AND visible (chain J3): `/jobs`, `/job`, `/jobs-for-you`, `/job-alerts` results, `/saved-jobs`, Dashboard counts |
| **Application form of a job** | `JobQuestion`, `JobQuestionOption` | `/add-job` and `/edit-job` form section (W: `usp_JobForm_Manage` 1/2) or a saved template | `usp_JobForm_Manage` 1/2 (695) | `/apply-job` renders it for the seeker (`Application/GetApplyForm` 3); it is LOCKED after the first application (Apply updates `Job`) |
| **Form template** | `FormTemplate`, `FormTemplateQuestion`, `FormTemplateOption` | `/add-form-template`, `/edit-form-template` (W: `FormTemplate` 1-5) | `usp_FormTemplate_Manage` (695) | `/form-templates`; template pick on `/add-job` |
| **Skills** | `Skill` (fixed list, script 698) + `JobSkill`, `ProfileSkill` links | skills are chosen on `/add-job` (W); the list itself is changed only by a numbered script | `usp_Job_Manage` options 12 reads the list | `/jobs` filters (`JobSearch/GetJobFilters` 1), seeker profile skills (`/profile`), alerts and preferences, Jobs For You matching |
| **Visibility rule (audience)** | `JobAudience` (places: parish / vicariate / diocese), JP8 `JobAudienceGroup`, `AudienceGroupKind`, `AudienceGroupRole`, `JobAudienceHistory` | `/add-job` audience section (W: `JobAudience/SaveJobAudience` 2, needs `version`; places 3 `GetAudiencePlaces`; groups `GetAudienceGroups`) | `usp_JobAudience_Manage` (697, 771, 778, 796 PlacePicker_Contains) | what the seeker finds: `fn_VisibleJob` (chain J3); `/job-details` shows the audience summary |
| **Employer (poster profile)** | `Employer`, logo file | `/employer-profile` (W: `Employer/*`) | `usp_Employer_Manage` 1/2/3 (691) | `/employer-details` (seeker R, `JobSearch/GetEmployer` 4), job cards, apply form header |
| **Seeker profile** | `Profile`, `ProfileSkill`, `ProfileEducation`, `ProfileExperience`, `ProfileLanguage`, `ProfileCertification`, `ProfileBadge`, `Account` | `/profile` (W: `Profile/*` 1-9) | `usp_Profile_Manage` (704) | shown to posters on `/applicant-details` and `/talent-profile`; badges from `fn_AccountBadge` (704) |
| **Resumes** | `Resume` + file `Seekers/Resumes` | `/resumes` (W: upload 1, rename, set default 6, delete 3, file 4) | `usp_Resume_Manage` (705) | `/apply-job` picks one; poster downloads on `/applicant-details` (`Applicant/GetApplicantFile` 6) |
| **Preferences** | `Preference`, `PreferencePlace`, `PreferenceEmploymentType`, `PreferenceWorkplaceType` | `/preferences` (W: `Preference`, `PreferencePlace`, `PreferenceEmploymentType`, `PreferenceWorkplaceType` 1-3) | `usp_Preference_Manage` (706, 796) | `/jobs-for-you` and the seeker Dashboard (`JobSearch/GetJobsForYou` -> `usp_JobForYou_Manage` 1, script 735) |
| **Find and apply (search, saved, viewed)** | `SavedJob`, `JobView` | `/jobs`, `/job` (R) ; save on `/job` (W: `SavedJob` 1-4) | `usp_JobSearch_Manage` 1-7 (716, 775); `usp_SavedJob_Manage` (710) | `/saved-jobs`, `/recently-viewed` |
| **Application** | `Application`, `ApplicationAnswer` (+Option), `ApplicationFile`, `ApplicationHistory`, `ApplicationNote`, `ApplicationMessage`, `Interview`, `ExternalApply` | `/apply-job` (W: `Application/Apply` 3 pre-check then 1); withdraw 2 on `/application-details`; external apply `usp_ExternalApply_Manage` 1/2 (712) | `usp_Application_Manage` (723) | seeker `/applications`, `/application-details`; poster `/applicants` (counts 3, list 5), `/applicant-details` (4); Dashboard |
| **Hiring decision** | `Application.Status`, `ApplicationHistory`, `ApplicationNote`, `Notice` | `/applicant-details` (W: `Applicant/UpdateApplicantStatus` 2, note 1) | `usp_Applicant_Manage` (725) | seeker `/application-details` status timeline, `/notices` |
| **Messages** | `ApplicationMessage`, `Notice` | both `/applicant-details` and `/application-details` (W) | `usp_ApplicationMessage_Manage` 1/2 (726) | the other side's detail page and `/notices` |
| **Interviews** | `Interview` | `/applicant-details` (W: propose 1, cancel 3 via `Applicant` actions); seeker answers on `/application-details` (`usp_Interview_Manage` 2) | `usp_Applicant_Manage`, `usp_Interview_Manage` (721) | both detail pages, Dashboards, Reports (interview report) |
| **Notices** | `Notice` (kinds in section 3 J6) | written by the procedures above; read and dismissed on `/notices` (W: `Notice` 1-4) | `usp_Notice_Manage` (731) | notice bell (poll 60 s) |
| **Job alerts** | `JobAlert`, `JobAlertEmploymentType`, `JobAlertWorkplaceType`, `JobAlertSent` | `/add-job-alert`, `/edit-job-alert` (W: `JobAlert` 1-7) | `usp_JobAlert_Manage` (728); run `usp_AlertRun_Manage` (777, 779; unverified exact table list) | `/job-alerts`, `/job-alert-jobs`, Notice kind 9 |
| **Talent search and invitations** | `Invitation`, `InvitationBlock`, `TalentPool`, `TalentView` | `/talent-search`, `/talent-profile`, `/sent-invitations` (W: send, withdraw) | `usp_TalentSearch_Manage` 1-3 (762); `usp_Invitation_Manage` (774, 780) 1, 3, 4, 5; seeker side 2, 6, 7, 8 | seeker `/invitations` (menu 21); Notice kind 10 |
| **Dashboards** | none (read) | none | `usp_Dashboard_Manage` 1 poster / 2 seeker (791) | `/` via `GetPosterDashboard` / `GetSeekerDashboard` (seeker view also calls `JobSearch/GetJobsForYou` page size 5) |
| **JobPortal reports** | none (read) | none | `usp_Report_Manage` 1 job, 2 applicant, 3 interview (792-795) | `/reports`; XLSX export (cap 10,000 rows, `ReportExportPolicy` rate limit) |

Status vocabularies (code and `database.md`): ApplicationStatus 1 Applied, 2 Shortlisted, 3 Selected, 4 Not Selected (inferred), 5 Withdrawn. InterviewStatus 1 Proposed, 2 Accepted, 3 AnotherTimeAsked, 4 Cancelled. NoticeKind 1 NewApplication, 2 ApplicationWithdrawn, 3 StatusChanged, 4 NewMessage, 5 InterviewProposed, 6 InterviewAccepted, 7 AnotherTimeAsked, 8 InterviewCancelled, 9 NewAlertJobs, 10 InvitationToApply. Group kinds `AudienceGroupKind`: 1 Clergy, 2 Religious, 3 Staff, 4 Ministry Body (source `Diocese.Ministry`), 5 Congregation (source `dbo.Congregation`).

## 3. Flow chains

**J1. Sign-in (two doors).** (a) CFR launch: the Catholic Family Registry product opens `/sso/authorization` -> `Authentication` (DPCommon `ICfrLaunchClient`, reads `optionccom_ed` read-only through `IEdDapperHandler`) -> `usp_Account_Manage` 1-3 / `usp_Authentication_SignIn` -> account resolved by `fn_AccountCurrent` -> token. CFR product keys are blank in every environment (JP-Q5 open), so this door is untested end to end. (b) Parish-site password (JP0b): `/login` -> `usp_Account_PasswordSignIn` (702) against `dbo.UserDetails`; forgot / reset: `/forgot-password`, `/reset-password` -> `usp_PasswordReset_Manage` 1/2, the ONLY write to a `dbo` table (`dbo.UserDetails.PasswordEncrypted`); the mail is off (`NoticeMail:Enabled` false). A user with several accounts picks one on `/choose-account`; no role -> `/no-access`.

**J2. Post a job (poster).**
1. Organization or place profile first: `/employer-profile` -> `Employer` 1/2 -> `Employer` row.
2. `/add-job` -> `Job/SaveJob` -> `usp_Job_Manage` 1 -> INSERT `Job` (Draft) + skills; the form (`JobForm` 1/2, or a template from `/form-templates`), the audience (`SaveJobAudience` 2) and cover / description files (10, 11, stored under `Doc_BasePath\JobPortal\Jobs\Covers|Descriptions`) save from the same page. Posting unit options come from `fn_PosterHiringUnit`: the poster's own unit plus active `dbo.Institution` rows sponsored by the diocese (SponsorKind 1) or parish (2). Congregations are not hiring units.
3. `/job-details` Publish (6) sets Published; Close (7), Reopen (8). Duplicate (9) copies the job and asks for a new title (913 DuplicateTitle).
4. Appears on: `/my-jobs`, poster Dashboard and `/reports`. Seekers see it only through J3.

**J3. What a seeker sees (visibility).** `/jobs` -> `JobSearch/FindJobs` -> `usp_JobSearch_Manage` 2 (716, 775) -> JOIN `fn_VisibleJob(@AccountId)`. The main rule is the audience by places: a job is visible when the seeker's place (parish -> vicariate -> diocese, from `fn_AccountCurrent`) matches the job's places. JP8 groups only NARROW it: if the job has groups, the seeker must belong to one (`fn_AccountGroup`: clergy, religious, staff, ministry body from `Diocese.MinistryMember`, congregation from `dbo.CongregationMember` + `CongregationPresence`). `limitedToGroups` on the job detail tells the poster the job is narrowed. The same function filters `/jobs-for-you`, alert runs, saved jobs and direct links (`GetJobDetail` 3 returns not found when invisible).

**J4. Apply and hire.**
1. Seeker `/job` -> Apply -> `/apply-job` -> `Application/GetApplyForm` 3 (form + resumes + profile) -> `Application/Apply` -> `usp_Application_Manage` (723) pre-check 3 then 1: INSERT `Application`, `ApplicationAnswer` (+Option), `ApplicationFile`, `ApplicationHistory`; Notice kind 1 to the poster; UPDATE `Job` (locks the form).
2. Poster `/applicants` (counts 3, list 5) -> `/applicant-details` (4) -> status (2): `usp_Applicant_Manage` (725) -> UPDATE `Application`, INSERT `ApplicationHistory`, optional `ApplicationNote`, Notice kind 3 to the seeker; Shortlist / Select / Not Select.
3. Seeker `/applications` and `/application-details` show the new status and timeline because they read `Application` + `ApplicationHistory` through `usp_Application_Manage` 5/4. Withdraw (2) -> Status 5, Notice kind 2.
4. External apply (`usp_ExternalApply_Manage` 1/2, 712) lets someone without a portal account apply by link (unverified which public route calls it; see `backend.md`).

**J5. Messages and interviews.** `/applicant-details` message -> `ApplicationMessage` (726) + Notice kind 4 -> seeker `/application-details`; seeker reply symmetric. Propose interview (`Applicant` 1) -> `Interview` Status 1 + Notice kind 5; seeker Accept / Ask Another Time (`usp_Interview_Manage` 2, 721) -> Status 2 or 3 + Notice 6 or 7; poster Cancel (3) -> Status 4 + Notice 8.

**J6. Notices.** Every chain above inserts a `Notice` for the other side. `/notices` (`Notice` 1-4, 731) lists, marks read and dismisses; the bell polls every 60 s. E-mail copies are off (`NoticeMail:Enabled` false).

**J7. Alerts.** Seeker `/add-job-alert` -> `JobAlert` 1 (criteria) -> the worker `JobPortalWorker` runs `usp_AlertRun_Manage` (777, 779) -> INSERT `JobAlertSent` rows through `fn_VisibleJob` -> Notice kind 9 -> `/job-alerts`, `/job-alert-jobs`. `BackgroundJob:Enabled` is false in EVERY environment, so no alert is produced until it is switched on.

**J8. Talent search and invitation.** Poster `/talent-search` (`TalentSearch` 1-3, 762) lists profiles that opted in (visibility rules of the profile, unverified exact switch: `usp_TalentSearch_Manage`) -> `/talent-profile` -> Invite (`Invitation` 1, 774/780) -> INSERT `Invitation` (+ `InvitationBlock` when a seeker blocks a poster) + Notice kind 10 -> seeker `/invitations` accepts (then applies) or declines; poster `/sent-invitations`.

**J9. Dashboards and reports.** `/` -> `GetPosterDashboard` / `GetSeekerDashboard` -> `usp_Dashboard_Manage` 1/2 (791) aggregate `Job`, `Application`, `Interview`, `Notice`. `/reports` -> `Report/GetJobReport|GetApplicantReport|GetInterviewReport` and Export* -> `usp_Report_Manage` 1/2/3 (792-795) -> XLSX. These reports belong to the JobPortal API; they are NOT the Report service (5088).

**J10. Seeker badge and group source (cross-service).** A parish member, clergy, ministry member, congregation member or institution staff earns a badge (`fn_AccountBadge`, 704): 1 Parishioner (`Parish.Member`), 2 clergy (`dbo.ParishClergy` / `Parish.PastorId`), 3 role of a place (`UserDetails.PrimaryRoleId`), 4 `Diocese.MinistryMember`, 5 `dbo.CongregationMember` + `CongregationPresence` + `Congregation` (member status 1-5, presence Status 1), 6 `dbo.InstitutionStaff`, 7 org user. So adding a member on the Congregation portal (`/add-member`) makes "Member of {congregation}" appear on the job seeker's profile as seen by posters and makes the Congregation group rule match.

## 4. Dependencies, prerequisites and setup order

1. Platform data first (other portals): dioceses, vicariates, parishes, parish members and families (Parish portal), ministries (Diocese), congregations and members (Congregation portal), institutions (`dbo.Institution`).
2. Database scripts for the `JobPortal` schema in numeric order (675 account ... 691-698 job, 704-706 profile/resume/preference, 710-735, 762, 770-780 groups, 791 dashboard, 792-796 reports, 913). NEVER re-run older scripts that define objects JP8 changed (the list is in `.claude/phases/JobPortal/PHASES.md` rules): they would overwrite `fn_VisibleJob`, `usp_Job_Manage` 913/778 and `usp_JobAudience_Manage`.
3. Settings: `ApplicationFilePath:Doc_BasePath` (files under `JobPortal\{Employers,Jobs\Covers,Jobs\Descriptions,Seekers\Resumes,Applications}`), JWT audience `CatholicConnect.JobPortal`, `PasswordReset:ResetUrl`, `RateLimit:*`, CFR keys (blank), `CfrSync`, `BackgroundJob:Enabled` (false), `NoticeMail:Enabled` (false). Gateway route `/job-portal` -> 5090; CORS origin 5190.
4. Business order: poster account + `/employer-profile` -> `/form-templates` (optional) -> `/add-job` (form, audience) -> Publish -> seeker `/profile`, `/resumes`, `/preferences` -> `/jobs` -> Apply -> `/applicants` -> status, messages, interviews.

## 5. Where do I add X

| I want to add or change ... | Do this |
|---|---|
| A field on the job post | Column on `JobPortal.Job` (numbered script); `usp_Job_Manage` 1, 2, 4 and the search result in `usp_JobSearch_Manage` 2/3; DTOs + validator; `/add-job` and `/job-details`, `/job` pages; check JP8-changed objects before editing |
| A new skill | New row in the fixed list by a numbered script (698 is applied: do not edit it) |
| A question type on the application form | `JobForm` / `FormTemplate` tables and procs (695), `/apply-job` renderer, `Apply` validation (723) |
| A visibility rule | `fn_VisibleJob` (a NEW numbered script that recreates it from the latest definition, not the old one) and `JobAudience` UI; groups: `AudienceGroupKind` row, `fn_AccountGroup`, `GetAudienceGroups` |
| A new hiring status | `Application.Status` check + `usp_Applicant_Manage` 2, history text, Notice kind, seeker and poster status badges, Dashboard and report counts |
| A new notice kind | `NoticeKind` value, insert in the owning procedure, `/notices` text mapping in the app |
| A new page in the menu | Route in `PosterOnly` or `SeekerOnly` and `menuForRole` (`signInUtils.ts`); no server menu table |
| A new report | `usp_Report_Manage` next ActionId, `ReportController` actions (with `[PosterAccess]`, export policy), `/reports` page |
| A new file kind | `FilePortalFolder.JobPortal` subfolder + upload rules (`backend-api-standards` 0.18) |
| A background job | `JobPortalWorker`; switch `BackgroundJob:Enabled` per environment |
| A certificate or printable | Not here: Report service (`.claude/architecture/Report/dataflow.md`) |

## 6. Cross-service links

- **Sign-in:** CFR launch (reads `optionccom_ed` read-only) and parish-site password against `dbo.UserDetails`; the only `dbo` write is the password reset.
- **Platform reads:** `dbo.UserDetails`, `dbo.Parish`, `dbo.Vicariate`, `dbo.Diocese`, `Parish.Member`, `Parish.Family`, `dbo.ParishClergy`, `Diocese.Ministry`, `Diocese.MinistryMember`, `dbo.Congregation`, `dbo.CongregationMember`, `dbo.CongregationPresence`, `dbo.Institution`, `dbo.InstitutionStaff`. A change of those tables' meaning (status codes, presence status) changes badges and groups here.
- **Files:** `Doc_BasePath\JobPortal\...` (its own portal folder; not DPCommon).
- **Callers of JobPortal:** only its own app. **JobPortal calls:** no other API.
- **Report service:** not used; JobPortal has its own `/reports` (J9). **AIAssistant:** catalog covers Diocese and Parish only.
- **Frontend:** `job-portal` is inside the F-15 shared set (shared code drift is an open item in `frontend.md`).

## 7. Gotchas (proving file)

1. **Notes lag the code:** JP8 (groups) and JP9 (dashboards, reports) are missing from `backend.md`, `database.md`, `frontend.md` ("notes not synced at owner's request"; `.claude/phases/JobPortal/PHASES.md`).
2. **Never re-run older scripts** that define JP8-changed objects (`fn_VisibleJob`, `usp_Job_Manage`, `usp_JobAudience_Manage`): the later versions 771/778/913 would be lost.
3. **Script numbers are not unique** (796 = JobPortal PlacePicker_Contains, Parish StoreUnit_Master, dbo Institution_Manage_PortalScope).
4. **The job form locks** after the first application (`723`): a poster cannot change questions of a job that has applicants; duplicate the job instead.
5. **Groups only narrow** a job; they never widen beyond places. `SaveJobAudience` needs the current `version` (concurrency), else it fails.
6. **Worker and mail are off everywhere:** no alert notices, no e-mail copies, until `BackgroundJob:Enabled` / `NoticeMail:Enabled` are set (`appsettings*.json`).
7. **CFR launch is unproven:** keys blank, product JP-Q5 not supplied; use the password door for testing.
8. **Reports here are not the Report service:** the 5088 Report service only prints sacrament certificates.
9. **Menu is client-side:** adding a server row does nothing; edit `menuForRole`.
10. **Cross-module staleness:** applying invalidates `applicationKeys` but not `jobSearchKeys` (the Apply button on `/job` may show old state for up to 30 s, partly offset by `refetchOnMount: 'always'` on detail queries).
11. **Owner click-through is pending for every phase** (JP0-JP9 status Testing; JP10 Not Started), so behaviours above are from code reading, not from a live run.
12. **Unverified:** the public route for external apply; the talent-search opt-in switch; whether `ApplicationStatus` 4 is the Not Selected value.
