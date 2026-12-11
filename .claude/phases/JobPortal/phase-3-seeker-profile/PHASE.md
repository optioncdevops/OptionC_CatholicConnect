# Phase JP3 - Seeker profile

State: **In Progress** (started 2026-12-04) | Depends on: JP0 (accounts), JP1a (lookups, `Skill`), JP1c (the fixed skill list), JP2 (`fn_VisibleJob`, the place rules) | Legacy pages: none (new module) | New objects: about 11 tables, 3 procedures, 1 function, `fn_VisibleJob` re-created

Design source: `Doc/Migration/JobPortal/README.md` (JP-D12, JP-D13, JP-D14, JP-D16, JP-D17, JP-D21; section 3.2, section 4.1 rows `Profile` to `PreferencePlace`). Owner rules that apply: job visibility is the main rule; fix safety gaps without asking; follow the other products where they have an answer.

## 1. Scope (items)

| Item | What | State |
|---|---|---|
| P1 | **My Profile**: headline, about, experience, education, certifications, skills (fixed list), languages; Verified badges read live from our records (JP-D14), each shown or hidden by the seeker; profile completeness | Not Started |
| P2 | **My Résumés**: a library of up to 5 files (PDF, DOC, DOCX, at most 5 MB, checked by content), one default; upload, rename, set default, delete, download (owner only) | Not Started |
| P3 | **Job Preferences**: employment types, workplace types, up to 5 Places I Would Work (JP-D12), Open to Work (adults only, JP-D16) | Not Started |
| P4 | **The visibility rule gains the movers' places**: a job with "Also open to people who want to work here" (`Job.OpenToMovers`) is also visible to a seeker one of whose Places I Would Work lies inside, or contains, one of the job's audience places (README section 4.2, "Planned") | Not Started |

Out of this phase (later phases): what posters see of a profile (the snapshot at apply, JP4; Talent Search, JP7), Jobs for You (JP6).

## 2. Design

**Decisions taken here (ours; no legacy page, nothing for the owner unless marked):**

- **D3-1 Who has a profile.** One profile per Job Portal account (`JobPortal.Account.Id`), created on the first save. The seeker pages and API are for the **Job Seeker** portal role only (a new `[SeekerAccess]` filter mirroring `[PosterAccess]`: the account is re-read on every request and must be current with `PortalRole = 1`; a Poster gets 403 with "This page is for job seekers."). The procedures check the same again (a refusal code), so a direct call cannot bypass the filter. The id is always `UserContextData.UserId`, never from the request; there is no "profile of another account" endpoint in JP3.
- **D3-2 No job categories.** README 3.2 names "categories" in the preferences, but jobs have no category (JP1a built employment type, workplace type, levels and skills). Preferences use **employment types and workplace types**; categories are dropped from JP3 and the README is corrected. (If the owner later wants categories, they come with a job field first.)
- **D3-3 Badges are opt-in (privacy).** A badge is computed live by `JobPortal.fn_AccountBadge(@AccountId)` from the account's source rows (kind 1 `dbo.UserDetails` id, kind 2 `Parish.Member` id, kind 3 the organization of the account) and is **hidden until the seeker shows it** (`ProfileBadge` stores the seeker's choice by badge kind + source id; no row = hidden). Ministry and congregation membership are personal data of parishioners and religious; nothing is shown to a poster without the seeker's choice. Badge kinds (fixed ids, enum `ProfileBadgeKind`):
  1 Parishioner of {parish} (`Parish.Member` live, of the account's user or the kind-2 member);
  2 {role} at {parish} (`dbo.ParishClergy` of the user, role name from `dbo.Role`);
  3 {role} of {diocese or parish} (`dbo.UserDetails.PrimaryRoleId` when it is a clergy, religious or staff role: 4, 5, 6, 7, 8, 9, 11, 12, 35);
  4 Member of {ministry} (`Diocese.MinistryMember` live and current of the user, `Diocese.Ministry` live);
  5 Member of {congregation} (`dbo.CongregationMember` live of the user, through its presence);
  6 Staff of {institution} (`dbo.InstitutionStaff` live and active of the user);
  7 User of {organization} (kind-3 account: `JobPortal.Account.OrganizationName`).
  The exact live / current conditions of each source (status columns, date ranges) are read from the scripts that own those tables and written in the function header. A stored choice for a badge that no longer exists is ignored when read and dropped at the next save.
- **D3-4 Plain text only.** Headline (up to 150), about (up to 2,000), experience and certification descriptions (up to 2,000) are plain text (no rich text, nothing to sanitise); the frontend shows them as text with line breaks.
- **D3-5 Sections are saved one at a time, each as a whole list** (the JP1a `usp_Job_SaveLists` pattern): a section's save replaces its rows in one transaction; limits are checked in SQL as well as by the validator. Limits: experience up to 20 (title 1 to 150, organization 1 to 150, location up to 150, start month required, end month after start or empty = current, description up to 2,000); education up to 10 (school 1 to 150, qualification up to 150, field up to 150, `EducationLevel` id optional, start and end year 1950 to this year + 10, end not before start); certifications up to 20 (name 1 to 150, issuer up to 150, issued month optional, expires month not before issued, link optional `https` only, up to 500); skills up to 50 ids of the fixed list (active, each once; a skill that became inactive may stay, as JP1c); languages up to 10 (name 1 to 50, unique, level from a new lookup `LanguageLevel`: 1 Basic, 2 Conversational, 3 Fluent, 4 Native).
- **D3-6 Completeness** is computed when the profile is read (never stored): headline, about, at least one experience, at least one education, at least 3 skills, at least one language, a résumé, preferences saved; the answer is the percent and the list of missing item codes, so the page can say what is missing.
- **D3-7 Résumés** (JP-D11, JP-D21): up to 5 per account; PDF, DOC or DOCX up to 5 MB, checked by extension and first bytes (PDF `%PDF-`, DOC the OLE header, DOCX a zip header); stored under `Doc_BasePath\Seekers\Resumes` with a server-chosen name; the display name (1 to 100, default the upload name without the path) is what the download uses; the first upload becomes the default; deleting the default makes the newest remaining one the default. Downloaded only by the owner (the account id of the token). The JP1a file order applies (save the file, record it, remove the new file if the database refuses, remove the old file only after success). The count of 5 is checked inside the insert under a lock (no race).
- **D3-8 Places I Would Work** (JP-D12): up to 5, each a live diocese, deanery (vicariate) or parish (the JP2 "live" rules), each once; the search reuses the JP2 place list rules (kind 1 to 3, name-prefix search, optional diocese filter, paged). **Open to Work** can be turned on only by an adult account (`Account.IsAdult`); a minor gets 422 "Open to Work is for people aged 18 or over.", and the read answers it as off whenever the account is not adult (a birthday record that changes never leaves a minor listed).
- **D3-9 The movers' rule (P4).** `fn_VisibleJob` is re-created: the JP2 rule unchanged, OR (`Job.OpenToMovers = 1` AND a `PreferencePlace` of the account overlaps an audience place of the job). Overlap = the same place, or one contains the other (a parish is inside its vicariate and its diocese, a vicariate inside its diocese), so a seeker who would work in a diocese sees an open-to-movers job aimed at a parish of it, and one who would work in a parish sees an open-to-movers job aimed at its diocese. Still only Open jobs; an account that is not current sees nothing. The JP2 visibility matrix is re-run unchanged (37 visible pairs without movers' places) plus the movers' cases.

## 3. API contract (JSON names, camelCase; every action needs a Job Portal token of a current Job Seeker)

```
GET    Profile/GetMyProfile             -> { headline, about, experiences[], education[], certifications[], skills[{id,name,isActive}], languages[{name,levelId,levelName}],
                                             badges[{kind,sourceId,label,isShown}], completeness{percent, missing[]}, account{firstName,lastName,email,dioceseName,vicariateName,parishName,organizationName,isAdult} }
GET    Profile/GetProfileOptions        -> { skills[{id,name}] (active), educationLevels[{id,name}], languageLevels[{id,name}] }
PUT    Profile/SaveProfileSummary       <- { headline, about }
PUT    Profile/SaveExperiences          <- { items[{title, organization, location, startMonth, endMonth, description}] }   (months as "yyyy-MM-01")
PUT    Profile/SaveEducation            <- { items[{school, qualification, field, educationLevelId, startYear, endYear}] }
PUT    Profile/SaveCertifications       <- { items[{name, issuer, issuedMonth, expiresMonth, link, description}] }
PUT    Profile/SaveSkills               <- { skillIds[] }
PUT    Profile/SaveLanguages            <- { items[{name, levelId}] }
PUT    Profile/SaveBadges               <- { items[{kind, sourceId, isShown}] }      (only badges the function returns now; others 422)
GET    Resume/GetResumes                -> [{ id, name, fileType, sizeBytes, isDefault, uploadedAt }]
POST   Resume/UploadResume              <- multipart: file, name (optional)       -> { id }   (413 too large, 415 type, 409 already 5)
PUT    Resume/RenameResume              <- { id, name }
PUT    Resume/SetDefaultResume?id=
DELETE Resume/DeleteResume?id=
GET    Resume/GetResumeFile?id=         -> the file, named "{name}.{ext}"; 404 for a résumé of another account
GET    Preference/GetPreferences        -> { employmentTypeIds[], workplaceTypeIds[], places[{kind,id,name,parentName}], openToWork, isAdult,
                                             options{employmentTypes[], workplaceTypes[]} }
GET    Preference/GetPreferencePlaces   <- placeKind, search, dioceseId, paging    -> PagedResult<{kind,id,name,parentName}>
PUT    Preference/SavePreferences       <- { employmentTypeIds[], workplaceTypeIds[], places[{kind,id}], openToWork }
```

Every save answers the catalog text ("Saved successfully." and so on, sentence case) with an explicit status: 400 validator, 403 not a Job Seeker, 422 a rule of the procedure (limit, unknown id, place not live, Open to Work for a minor), 404 a résumé that is not the account's.

Frontend (`Source/Frontend/job-portal`): menu entries for the Job Seeker role, pages **My Profile** (`/profile`: a card per section, each with Edit and its own form; badges with a Show toggle; the completeness bar with what is missing), **My Résumés** (`/resumes`: list, upload, rename, set default, delete, download), **Job Preferences** (`/preferences`: the types, the places picker with search, Open to Work switch disabled with the reason for a minor).

## 4. Work breakdown

- [x] Database: next free numbers from 703 (check every remote branch); tables `Profile`, `ProfileExperience`, `ProfileEducation`, `ProfileCertification`, `ProfileSkill`, `ProfileLanguage`, `ProfileBadge`, `LanguageLevel` (seeded), `Resume`, `Preference`, `PreferenceEmploymentType`, `PreferenceWorkplaceType`, `PreferencePlace`, with keys, foreign keys and indexes; `fn_AccountBadge`; `usp_Profile_Manage`, `usp_Resume_Manage`, `usp_Preference_Manage`; `fn_VisibleJob` re-created (P4); applied twice; database tests (each ActionId: success, limit, unknown id, wrong account, not a seeker; the badge kinds; the movers' matrix; plans of the place list and of `fn_VisibleJob` at 100,000 rows)
- [x] Backend: enums, limits, DTOs and results, Params, StoredProcedure, repositories, services, validators, `ProfileController`, `ResumeController`, `PreferenceController`, `[SeekerAccess]`, swagger texts, `ApiActionName`, `JobPortalFilePaths.Resumes`, DI; build 0 / 0
- [x] Backend tests (controllers, services, validators, the seeker filter) and the full suite
- [x] End to end: `Source/Tests/E2E/JobPortal/phase-3-seeker-profile/e2e-phase3.ps1` directly and through the gateway (each endpoint, the refusals: a Poster 403, another account's résumé 404, a sixth résumé 409, a wrong file type 415, Open to Work for a minor 422; the movers' rule through the JP2 visibility check); the earlier scripts again
- [x] Frontend: the three pages, services, hooks, validators, routes, menu; `npm run check`
- [x] Standards and security review (files, privacy of badges, minors), findings fixed
- [x] Notes: JobPortal and Platform notes, script README, `Doc/` (README section 3.2 categories, section 4.1 rows)
- [ ] Owner click-through
- [ ] SUMMARY.md, close

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md`: build 0 / 0, all tests pass, e2e directly and through the gateway, `npm run check` with zero warnings, reviews fixed, notes in both places, TEST.md without a Required case Fail or Not Run except the owner click-through.
