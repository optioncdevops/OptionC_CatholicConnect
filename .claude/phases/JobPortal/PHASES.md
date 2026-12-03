# Job Portal - phases

Source: new module, not a legacy migration (the legacy CHMS has no job portal; the external "Job Portal Simple Guide" is not used, owner 2026-12-03). Target: service `CatholicConnect.JobPortal` (`Source/Backend/src/Services/JobPortal`, port 5090, gateway `/job-portal`), app `job-portal` (`Source/Frontend/job-portal`, port 5190), schema `JobPortal` in `optionccom_parish`, read-only reads of `optionccom_ed`.
Design and decisions JP-D1 to JP-D11, open questions JP-Q1 to JP-Q5: `Doc/Migration/JobPortal/README.md`. Process and gates: `.claude/skills/legacy-migration/SKILL.md` (sections 3, 4, 6, 10, 11 apply; sections 1 and 7 about the legacy source do not).

## Status board

Created 2026-12-03. Status words of the skill (section 3.1). A phase folder is created when the phase starts.

| Phase | Name | Content | Depends on | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|---|
| JP0 | Foundation and sign-in | apply `672`; `JobPortal.Account`, `JobPortal.PosterRole` (seeded with the JP-Q1 proposal), `JobPortal.EmploymentType`; second read-only connection `EdConnString`; `Authentication/AuthenticateLaunch` (CFR code -> e-mail -> account match of JP-Q4 -> "Choose your account" when several) and `Authentication/ChooseAccount`; own audience `CatholicConnect.JobPortal` (JP-D8); token claims account, portal role, diocese, vicariate, parish, organization; `[Authorize]` and role policies; app: `/sso/authorization`, sign-in state, layout, menu by portal role, Choose Account page, a "no access" page for a CFR login with no account | JP-Q5 for a real launch (a fake `ICfrLaunchClient` for tests and e2e until then) | Designed | | | |
| JP1 | Jobs (poster side) | `JobPortal.Job`, `usp_Job_Manage` (insert, update, delete Draft, get, list of the poster's unit, open, close); hiring for diocese, parish, institution (sponsored by the poster's unit), congregation, organization; category from `dbo.InstitutionRoleCategory`; rich text sanitised; poster scope from the token; pages: My Jobs (server-bound list), Add / Edit Job, Job Details | JP0 | Not Started | | | |
| JP2 | Who can see a job (main rule) | `JobPortal.JobAudience`, `JobPortal.fn_VisibleJob`; audience choices per poster role (JP-D3, JP-D4; parish: own parish, deanery, diocese, everyone); validation that every chosen place is allowed for the poster; change audience while Open (logged); Audience step on the job form (Everyone / dioceses / deaneries / parishes pickers, server-bound); the visibility matrix test (every poster kind x every seeker place, hidden = not found) | JP1 | Not Started | | | |
| JP3 | Job seeker | Find Jobs (paged, search, filters: category, type, place, posted for), Job page, Apply (cover note, resume upload under `Doc_BasePath`, one application per job), My Applications, Withdraw; `JobPortal.Application`, `ApplicationFile`, `ApplicationHistory`; every read through `fn_VisibleJob` (JP-D6) | JP2 | Not Started | | | |
| JP4 | Applications and messages (poster side) | applicants of a job (server-bound), application details with resume download (owner check), status changes Applied -> Shortlisted -> Selected / Not Selected with notes, `JobPortal.ApplicationMessage` both ways, in-app notices (badge) and mail when SMTP is switched on (JP-D10) | JP3 | Not Started | | | |
| JP5 | Groups ("Who") | audience group kinds: clergy, religious, staff (roles), members of chosen ministry bodies, members of chosen congregations; `fn_VisibleJob` extended (in a place AND, if groups are chosen, in a group); Who step on the job form | JP2; JP-Q2 answered | Not Started | | | |
| JP6 | Dashboards and reports | poster dashboard (open jobs, applicants by status, closing soon), seeker dashboard (new jobs for me, my applications), poster reports with server XLSX export | JP4 | Not Started | | | |
| JP7 | Review and close-out | standards and security reviews of the whole service, e2e of every phase through the gateway, the visibility matrix re-run, owner click-through list, CFR product per environment (JP-Q5), deployment notes | all | Not Started | | | |

## Build order

JP0, JP1, JP2, JP3, JP4, then JP5 (only after JP-Q2 is answered; it may run before JP4 if the owner wants groups early) and JP6, then JP7. JP0 is the only phase that touches `optionccom_ed`.

## What waits on the owner or another team

| Item | Blocks | Until answered |
|---|---|---|
| JP-Q1 posting roles (on hold) | nothing | built as seed rows of `JobPortal.PosterRole` with the proposal; the answer is a new script that changes rows |
| JP-Q2 groups | JP5 only | JP0 to JP4 and JP6 go ahead |
| JP-Q3 institutions posted by their sponsor | the "institution" choice of JP1 | built as proposed; removed if refused |
| JP-Q4 accounts in the ecosystem | JP0 account match | built as proposed, one repository method per source so a source can be dropped |
| JP-Q5 CFR product, client id and secret, redirect | the real launch in JP0 and JP7 | a fake launch client in tests and e2e; the setting names are written, values come from user secrets / environment |

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Script numbers continue at **674** (checked 2026-12-03 with `git ls-tree` on every remote branch: the highest is `673`). Check again before each new script. Every object in schema `JobPortal` (rule 0.25), procedures `JobPortal.usp_{Feature}_Manage` with `DefaultNumber` ActionIds.
- Every query takes the account, the portal role and the places from the token (`UserContextData`), never from the request; a job or application outside the caller's reach answers "not found".
- Nothing is written to `optionccom_ed` or to another service's tables; Job Portal only reads them.
- No 100,000-row plan check is waived for this service unless the owner says so (the Donor waiver does not apply here).
- Each phase updates `.claude/architecture/JobPortal/{backend,database,frontend}.md`, the Platform notes and `Doc/` in the same change.

## Open items

1. The five questions JP-Q1 to JP-Q5 (`Doc/Migration/JobPortal/README.md` section 2).
2. Script `672_JobPortal_Schema.sql` is written and not applied; JP0 applies it.
3. The `job-portal` app has `authApi = null`; JP0 replaces the sign-in form by the CFR launch.

## Plan changes

| Date | Change | Reason |
|---|---|---|
| 2026-12-03 | Plan created: phases JP0 to JP7. | Owner request ("create phase plan for implementation"), after the design of 2026-12-03 (owner decisions JP-D1 to JP-D4). |
