# Job Portal - phases

Source: new module, not a legacy migration (the legacy CHMS has no job portal; the external "Job Portal Simple Guide" is not used, owner 2026-12-03). Target: service `CatholicConnect.JobPortal` (`Source/Backend/src/Services/JobPortal`, port 5090, gateway `/job-portal`), app `job-portal` (`Source/Frontend/job-portal`, port 5190), schema `JobPortal` in `optionccom_parish`, read-only reads of `optionccom_ed`.
Design and decisions JP-D1 to JP-D21, open questions JP-Q1 to JP-Q6, the feature lists per role: `Doc/Migration/JobPortal/README.md`. Process and gates: `.claude/skills/legacy-migration/SKILL.md` (sections 3, 4, 6, 10, 11 apply; sections 1 and 7 about the legacy source do not).

## Status board

Created 2026-12-03. Status words of the skill (section 3.1). A phase folder is created when the phase starts.

| Phase | Name | Content | Depends on | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|---|
| JP0 | Foundation and sign-in | apply `672`; `Account`, `PosterRole` (seeded with the JP-Q1 proposal), `EmploymentType`; second read-only connection `EdConnString`; `Authentication/AuthenticateLaunch` (CFR code -> e-mail -> account match of JP-Q4) and `Authentication/ChooseAccount`; own audience `CatholicConnect.JobPortal` (JP-D8); token claims account, portal role, diocese, vicariate, parish, organization, adult; `[Authorize]` and role policies; app: `/sso/authorization`, layout, menu by portal role, Choose Your Account page, a "no access" page | JP-Q5 for a real launch (a fake `ICfrLaunchClient` in tests and e2e until then) | In Progress (backend Tested, security fixes 675 done; frontend built, `npm run check` passes; owner click-through and JP-Q5 open) | 2026-12-03 | | `phase-0-foundation/` |
| JP1 | Jobs, employers and application forms (poster side) | `Employer` (logo); `Job` with the post of README section 3.4 (cover photo, structured description, levels, skills, languages, requirements, workplace type, salary range, openings, dates, contact, job-description file) and its lookups; apply method in Job Portal or external `https` link (JP-D19); application form builder: résumé / cover letter Required, Optional or Hidden, 9 question kinds, screen-out answers, locked after the first application, form templates per employer (JP-D20); image and file checks (JP-D21); `usp_Job_Manage` (insert, update, delete Draft, get, list of the poster's unit, publish now or scheduled, close, reopen, duplicate); hiring for diocese, parish, institution, congregation, organization; rich text sanitised; poster scope from the token; pages: Employer Profile, My Jobs, Add / Edit Job (8-step form with Preview), Form Templates, Job Details. The largest phase: it may be split at its start into JP1a (job post) and JP1b (forms and templates) | JP0 | Not Started | | | |
| JP2 | Who can see a job (main rule) | `JobAudience`, `fn_VisibleJob`; audience choices per poster role (JP-D3, JP-D4; parish: own parish, deanery, diocese, everyone); "Also open to people who want to work here" (JP-D12); every chosen place checked against the poster; change audience while Open (logged); Audience step on the job form; the visibility matrix test (every poster kind x every seeker place, with and without the opt-in, hidden = not found) | JP1 | Not Started | | | |
| JP3 | Seeker profile | `Profile` and its parts, `Skill`, `ProfileBadge` (Verified from our system, JP-D14), `Resume` (library of 5, one default), `Preference`, `PreferencePlace` (places I would work), Open to Work (adults only, JP-D16); pages: My Profile, My Résumés, Job Preferences | JP0 | Not Started | | | |
| JP4 | Find and apply | Find Jobs (search, filters, sort, server-bound), Job page (employer, applicant count, Similar Jobs), Employer page, Save / Saved Jobs, Recently Viewed, Share link, Easy Apply (profile snapshot, résumé from the library or uploaded, cover letter, the job's dynamic form rendered from its questions and checked again on the server), external link with the leaving notice, click count and "I applied", My Applications with "Viewed by employer", Withdraw; `SavedJob`, `JobView`, `Application`, `ApplicationAnswer`, `ApplicationAnswerOption`, `ApplicationHistory`, `ApplicationFile`, `ExternalApply`; every read through `fn_VisibleJob` (JP-D6) | JP2, JP3 | Not Started | | | |
| JP5 | Hiring (poster side) | Applicants (server-bound, screening answers, profile snapshot, résumé download with owner check, viewed on first open), statuses Shortlisted -> Selected / Not Selected with notes, `ApplicationMessage` both ways, `Interview` (propose, accept, ask for another time), `Notice` (in-app badge and list; mail when switched on, JP-D10) | JP4 | Not Started | | | |
| JP6 | Job alerts and Jobs for You | `JobAlert` (saved searches, daily / weekly), the alert background job (off by default), Jobs for You from preferences, skills and place; all through `fn_VisibleJob` | JP4, JP5 (notices) | Not Started | | | |
| JP7 | Talent Search | poster search of Open to Work adults within the places the poster may target (JP-D16), profile view, `Invitation` (Invite to Apply to an open job), the seeker's invitations list | JP3, JP5 | Not Started | | | |
| JP8 | Groups ("Who") | audience group kinds: clergy, religious, staff (roles), members of chosen ministry bodies, members of chosen congregations; `fn_VisibleJob` extended (in a place AND, if groups are chosen, in a group); Who step on the job form | JP2; JP-Q2 answered | Not Started | | | |
| JP9 | Dashboards and reports | poster dashboard (open jobs, applicants by status, closing soon, interviews this week), seeker dashboard (new jobs for me, applications by status, profile completeness), poster reports with server XLSX export | JP5, JP6 | Not Started | | | |
| JP10 | Review and close-out | standards and security reviews of the whole service (privacy of profiles, minors, files), e2e of every phase through the gateway, the visibility matrix re-run, owner click-through list, CFR product per environment (JP-Q5), deployment notes | all | Not Started | | | |

## Build order

JP0, JP1, JP2, JP3 (JP3 may run beside JP1 and JP2: it needs only JP0), JP4, JP5, then JP6 and JP7, then JP8 (only after JP-Q2 is answered), JP9, JP10. JP0 is the only phase that touches `optionccom_ed`.

## What waits on the owner or another team

| Item | Blocks | Until answered |
|---|---|---|
| JP-Q1 posting roles (on hold) | nothing | built as seed rows of `JobPortal.PosterRole` with the proposal; the answer is a new script that changes rows |
| JP-Q2 groups | JP8 only | the other phases go ahead |
| JP-Q3 institutions posted by their sponsor | the "institution" choice of JP1 | built as proposed; removed if refused |
| JP-Q4 accounts in the ecosystem | JP0 account match | built as proposed, one repository method per source so a source can be dropped |
| JP-Q5 CFR product, client id and secret, redirect | the real launch in JP0 and JP10 | a fake launch client in tests and e2e; the setting names are written, values come from user secrets / environment |
| JP-Q6 jobs outside the seeker's place: the poster's opt-in, off by default | the opt-in of JP2 and the places of JP3 | built as proposed |

## Rules in force

- One phase at a time (except JP3 beside JP1 / JP2, above); a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Script numbers continue at **674** (checked 2026-12-03 with `git ls-tree` on every remote branch: the highest is `673`). Check again before each new script. Every object in schema `JobPortal` (rule 0.25), procedures `JobPortal.usp_{Feature}_Manage` with `DefaultNumber` ActionIds.
- Every query takes the account, the portal role and the places from the token (`UserContextData`), never from the request; a job, profile, application or file outside the caller's reach answers "not found".
- A profile is seen by a poster only through an application to the poster's job or Open to Work within the poster's reach (JP-D13, JP-D16); minors never appear in Talent Search.
- Nothing is written to `optionccom_ed` or to another service's tables; Job Portal only reads them.
- The 100,000-row plan check is not waived for this service unless the owner says so (the Donor waiver does not apply here).
- Each phase updates `.claude/architecture/JobPortal/{backend,database,frontend}.md`, the Platform notes and `Doc/` in the same change.

## Open items

1. The six questions JP-Q1 to JP-Q6 (`Doc/Migration/JobPortal/README.md` section 2).
2. Scripts `672` and `674` are applied to the development database `optionccom_parish` only (2026-12-03); Pilot, Staging and Live get them with the release.
3. Done in JP0 (2026-12-03): the `job-portal` app signs in only through the CFR launch (`authApi = 'jobPortal'`, `/sso/authorization`, Choose Your Account, No Access); the password form is removed.
4. `EmploymentType` of the JP0 row moved to JP1, where the job form first uses it.
5. JP0 security review points for the owner: a family e-mail signs in as the head member (JP-Q4); CFR must verify the e-mail before it issues a launch code (JP-Q5); `EdConnString` outside Development should be a read-only login. Found outside Job Portal: the committed Diocese `appsettings.Pilot.json` JWT key looks like the Development key (reported, not changed: Diocese is not part of this work).
6. JobPortal uses the DPCommon CFR launch client although section 19 names DPCommon for Diocese, Parish and Congregation: Platform backend open item 22, owner decision.
7. Menu by portal role: the shared `NavItem` / `AppLayout` have no role filter; JP1 decides between a menu sent with the session and a shared change (F-15).

## Plan changes

| Date | Change | Reason |
|---|---|---|
| 2026-12-03 | Plan created: phases JP0 to JP7. | Owner request ("create phase plan for implementation"), after the design of 2026-12-03 (owner decisions JP-D1 to JP-D4). |
| 2026-12-03 | Seeker features added (saved jobs, job alerts, stored profile and résumé library, jobs outside the seeker's place) and the job-platform features that suit a closed ecosystem (Verified badges, Easy Apply, screening questions, employer pages, Similar Jobs, share link, viewed status, interviews, Jobs for You, Open to Work and Talent Search); decisions JP-D12 to JP-D17, question JP-Q6; phases now JP0 to JP10 (new JP3 Seeker profile, JP6 Alerts and Jobs for You, JP7 Talent Search; Groups moved to JP8, dashboards to JP9, close-out to JP10). | Owner request 2026-12-03 ("add this also ... features offered in other job search platforms like LinkedIn that suit our system"). |
| 2026-12-03 | JP0 token holds the account id, names, e-mail and portal role only (not diocese, vicariate, parish, organization, adult as planned); they are re-read from the database. Script `675` added. | JP0 security review: a stale role or place in a 24-hour token. |
| 2026-12-03 | JP1 widened: the full job post with cover photo (JP-D18), apply in Job Portal or on the employer's website (JP-D19), the application form builder with templates (JP-D20), image and file checks (JP-D21); JP4 renders the dynamic form and tracks external applies. | Owner request 2026-12-03 (photo, title, description; dynamic form; a link to apply; "industry level"). |
