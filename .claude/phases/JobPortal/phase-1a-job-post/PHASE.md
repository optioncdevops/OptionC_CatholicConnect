# Phase JP1a - Job post and employer profile (poster side)

State: **In Progress** (database Tested; backend built; tests, end to end and frontend in progress, 2026-12-04) | Depends on: JP0 | Legacy pages: none (new module) | New objects: 9 tables, 2 functions, 3 procedures, 21 endpoints, pages to come

JP1 was split at its start (PHASES.md plan change 2026-12-04): **JP1a** is the job post, its files and the employer profile; **JP1b** is the application form builder and form templates (JP-D20). Design and decisions: `Doc/Migration/JobPortal/README.md` (JP-D3, JP-D11, JP-D18, JP-D19, JP-D21; question JP-Q3).

## 1. Scope (items)

| Id | Item | New page | New API | New DB | State |
|---|---|---|---|---|---|
| JP1a-1 | Lookups of the job form | - | `Job/GetJobOptions` | `691`: `EmploymentType`, `WorkplaceType`, `ExperienceLevel`, `EducationLevel` (MERGE seeds), categories from `dbo.InstitutionRoleCategory`; `usp_Job_Manage` 12 | Tested (DB) |
| JP1a-2 | Who a poster hires for: the own unit, or an active institution it sponsors (JP-Q3 proposal) | Add Job (Basics) | `Job/GetJobOptions` | `fn_PosterUnit`, `fn_PosterHiringUnit` | Tested (DB) |
| JP1a-3 | Save a Draft, edit a Draft / Scheduled / Open job, delete a Draft | Add / Edit Job, My Jobs | `Job/SaveJob`, `Job/UpdateJob`, `Job/DeleteJob` | `Job`, `JobSkill`, `JobLanguage`, `JobRequirement`, `Skill`, `usp_Job_SaveLists`; `usp_Job_Manage` 1, 2, 3 | Migrated |
| JP1a-4 | One job, My Jobs (paged, searched by title prefix, state filter, sorted on the server) | Job Details, My Jobs | `Job/GetJob`, `Job/GetMyJobs` | `usp_Job_Manage` 4, 5; `IX_Job_Owner` | Migrated |
| JP1a-5 | Publish now or schedule, close, reopen, duplicate | My Jobs, Edit Job | `Job/PublishJob`, `CloseJob`, `ReopenJob`, `DuplicateJob` | `usp_Job_Manage` 6 to 9 | Migrated |
| JP1a-6 | Cover photo and job-description file (JP-D18, JP-D21) | Add / Edit Job | `Job/SaveJobCover`, `GetJobCover`, `DeleteJobCover`, `SaveJobFile`, `GetJobFile`, `DeleteJobFile` | `usp_Job_Manage` 10, 11 | Migrated |
| JP1a-7 | Employer profile of the poster's unit (about, website, logo) | Employer Profile | `Employer/GetEmployer`, `SaveEmployer`, `GetEmployerLogo`, `SaveEmployerLogo`, `DeleteEmployerLogo` | `Employer`, `usp_Employer_Manage` 1 to 3 | Migrated |
| JP1a-8 | Poster-only access on the server | - | `PosterAccessFilter` (`[PosterAccess]`), `AuthenticationService.CheckPosterAccessAsync` | `fn_AccountCurrent` (JP0) | Migrated |
| JP1a-9 | Menu by portal role (PHASES open item 7) | layout | - | - | Migrated |

## 2. Design

- **Owner of a job:** the posting unit (`OwnerKind` 1 diocese, 2 parish, 3 organization; `OwnerId`), derived by `fn_PosterUnit` from the account (PortalRole 2, 3, 4). Any current Poster of the unit manages the unit's jobs; every procedure action is scoped to that unit, so another unit's job answers "not found" (-1).
- **Hiring for:** the own unit or an active `dbo.Institution` the unit sponsors (SponsorKind 1 = the diocese, 2 = the parish). Congregations are not offered: there is no congregation Poster role yet (open item). The hiring name is stored with the job.
- **State:** stored `Status` 1 Draft, 2 Published, 3 Closed, plus `PublishAt` and `ClosingDate`. The shown state is computed: 1 Draft, 2 Scheduled (published, `PublishAt` later), 3 Open, 4 Closed (closed by hand or the closing date has passed). "Today" is the date 12 hours behind UTC, so a closing date is open until it has ended everywhere.
- **Result codes** (`JobManageStatus`): -1 not found, -2 not a Poster, -3 hiring unit not allowed, -4 wrong state, -5 closing date passed, -6 lookup invalid, 1 done (an insert returns the new id). A refusal inside the procedure commits its own empty transaction, so a caller's transaction is left intact.
- **Files of a Closed job** stay as they are: the cover and the job-description file are refused (-4, 409) once the job is Closed by hand or its closing date has passed (`692`).
- **Files (JP-D11, JP-D21):** under `ApplicationFilePath:Doc_BasePath` (`Employers`, `Jobs/Covers`, `Jobs/Descriptions`), named by the server (GUID + extension), served only through the API after the unit check. Images JPEG / PNG / WebP up to 2 MB and PDF up to 5 MB, checked by extension and first bytes. Order: save the new file, record it, delete the new file if the database refuses or throws, delete the old file on success. Stored names never leave the API (`[JsonIgnore]`; `HasCover`, `HasLogo`, `HasEmployerLogo` instead).
- **Job-description file:** two columns of `Job` (`DescriptionFileName`, `DescriptionFileTitle`) instead of the planned `JobFile` table: one file per job.
- **Skills:** the shared `Skill` table is created here (planned for JP3); a new name is added once under `UPDLOCK, HOLDLOCK`.
- **Rich text:** every rich text part goes through `ConversionHelper.ToSafeRichText`; an optional part with no text is stored as null; About the Role must keep text after sanitising.
- **Poster check:** `[PosterAccess]` on both controllers; the filter re-reads the account (`GetAccountByIdAsync`, through `fn_AccountCurrent`) and needs PortalRole 2 to 4, so a Job Seeker token never reaches a poster action. The procedures check the unit again.

## 3. Optimisations

My Jobs reads `IX_Job_Owner (OwnerKind, OwnerId) INCLUDE (...) WHERE IsDeleted = 0`: a title-prefix search with escaped `LIKE`, a `CASE` sort whitelist with `Id DESC` as tie-breaker, `OPTION (RECOMPILE)`, the count in the same call. Plan check on 100,000 rows (2,000 of the poster's parish): 34 pages of `Job` per call, 266 to 468 ms on the development server (`db-plan-691-job-list.sql`).

The state filter compares the computed state (a `CASE` over `Status`, `PublishAt` and `ClosingDate`), which is not SARGable on purpose: it is a residual predicate applied after the `IX_Job_Owner` seek, so it only reads the rows of one unit (standards review 2026-12-04, finding 5, kept). Every foreign-key column of `Job` and `Employer` has its own index (`693`).

## 4. Work breakdown

- [x] Database: `691` written, applied twice to `optionccom_parish`; database test 26 / 26; plan check on 100,000 rows
- [x] Backend: enums, limits, DTOs and results, `Params.Job` / `Params.Employer`, repositories, services, poster filter, validators, controllers, swagger text, `ApiActionName`, DI; `dotnet build` 0 / 0
- [x] Backend tests (API and Application) and full suite: JobPortal API 174, Application 107; solution 23,806 pass
- [x] End to end: `e2e-phase1a.ps1` 31 / 31 directly and through the gateway
- [x] Frontend: Employer Profile, My Jobs, Add / Edit Job steps with Preview, Job Details; menu by role; `npm run check` exit 0
- [x] Notes: JobPortal backend, database and frontend notes, Platform notes, script README, `Doc/Migration/JobPortal/README.md`, `Doc/README.md`, `Doc/Backend/README.md`, `Doc/Frontend/README.md`
- [x] Standards and security review of the backend and database diff (findings fixed in `692`, `693` and C#, or put to the owner: PHASES open items 10, 11)
- [x] Standards review of the frontend diff (0 high, 3 medium, 6 low; fixed, or recorded in the JobPortal frontend note's open items)
- [ ] Owner click-through
- [ ] SUMMARY.md, close

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to this phase: build 0 / 0, tests green, the database test and the end-to-end script pass, `npm run check` passes in `job-portal`, F-15 shared files unchanged, notes updated in both places, reviews without open findings, TEST.md has no Required case Fail or Not Run.
