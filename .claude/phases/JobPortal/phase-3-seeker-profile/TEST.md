# Phase JP3 - tests

## Scope and environment

Development database `optionccom_parish` on the team server. The JobPortal API and the gateway are started per run from the solution build by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`); connection strings as environment variables only. Test data is fictional (`example.invalid`), created and removed by each script.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (from `Source/Backend`), 2026-12-04 17:45 | Pass: 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx`, 2026-12-04 17:47 | Pass: 24,236 passed, 0 failed (JobPortal API 451, JobPortal Application 250) |
| `sqlcmd` 703, 704, 705, 706, 707 applied twice to `optionccom_parish`, 2026-12-04 17:08 / 17:20 | Pass: exit 0 each run |
| `db-test-704-profile.sql`, `db-test-705-resume.sql`, `db-test-706-preference.sql` (`Source/Tests/Database/JobPortal/phase-3-seeker-profile/`), 2026-12-04 17:22 | Pass: 19/0, 10/0, 15/0 |
| `db-plan-706-visibility.sql` (100,000 jobs, 113,714 audience rows, rolled back; after 707), 2026-12-04 17:22 | Pass: counts equal the brute force; no preference place 62 ms, five places 557 ms, a whole diocese 512 ms; pickers 15 to 78 ms |
| JP2 `db-test-696` / `db-test-697` again after 706 and 707, 2026-12-04 17:22 | Pass: 23/0, 9/0 |
| `e2e-phase3.ps1` directly (http://localhost:5090), 2026-12-04 17:52 | Pass: 31/31 |
| `e2e-phase3.ps1` through the gateway (http://localhost:5080/job-portal), 2026-12-04 17:53 | Pass: 31/31 |
| After the review fixes: `dotnet build CatholicConnect.slnx --no-incremental`, 2026-12-04 18:25 | Pass: 0 errors, 0 warnings |
| After the review fixes: `dotnet test CatholicConnect.slnx`, 2026-12-04 18:25 | Pass: 24,247 passed, 0 failed (JobPortal API 456, JobPortal Application 256) |
| After the review fixes: `e2e-phase3.ps1` directly and through the gateway (a real Word package as the DOCX; a workbook zip named .docx 415 in E3-15; a right-to-left override in a rename 400 in E3-18), 2026-12-04 18:35 | Pass: 31/31 and 31/31 |
| Earlier scripts again: e2e-phase0, 0b, 1a, 1b, 1c, 2 (directly), 2026-12-04 17:55 | Pass: 13/13, 20/20, 31/31, 30/30, 11/11, 27/27 |
| `npm run check` in `Source/Frontend/job-portal` (tsc -b, eslint --max-warnings 0, vite build), 2026-12-04 17:06 | Pass: exit 0, zero warnings |

## Cases

(A case without a recorded result is Not Run.)

### Backend unit (Required)

| Id | Case | Result |
|---|---|---|
| U3-01 | `SeekerAccessFilterTests`: an action without the attribute runs without a check (also a poster action); a seeker action runs for a seeker; 401, 403, 500 refusals answered without running the action | Pass |
| U3-02 | `ProfileControllerTests`, `ResumeControllerTests`, `PreferenceControllerTests`: `[Authorize]` + `[SeekerAccess]`, no anonymous action, each verb and catalog name, request size limits, the body passed, the statuses (201, 403, 404, 409, 413, 415, 422, 500), the download as a file | Pass |
| U3-03 | `ProfileValidatorsTests`, `ResumeValidatorsTests`, `PreferenceValidatorsTests`: valid and empty lists pass; every D3-4, D3-5, D3-7, D3-8 limit refused with its message (months on the first day, end not before start, https links, unique languages, badge kinds 1 to 7, forbidden name characters, six places, kind 1 to 3, sort whitelist) | Pass |
| U3-04 | `ProfileServiceTests`: completeness computed on read (5 of 8 = 62, missing codes in order), Forbidden without data for a non-seeker, ActionIds 4 to 9 per section, each SeekerStatus mapped | Pass |
| U3-05 | `ResumeServiceTests`: 413 and 415 before anything is stored, DOCX only as a Word package and DOC only with its WordDocument stream (another zip or OLE file renamed, or a damaged zip: 415), the stored name as the file handler answers it, server file name, the new file removed on 409 / 403 / 422 / an exception, download named "{name}.{ext}", 404 for another account or a missing file, delete removes the stored file; a stored file that cannot be removed is logged and the delete still answers "Deleted successfully."; an unexpected outcome answers DeleteFailed | Pass |
| U3-06 | `PreferenceServiceTests` and `AuthenticationServiceTests` (CheckSeekerAccessAsync): every SeekerStatus with its message (Open to Work for a minor 422); seeker 200, poster / none 403, inactive 401, error 500 | Pass |

### End to end (Required; `e2e-phase3.ps1`, directly and through the gateway)

| Id | Case | Result |
|---|---|---|
| E3-01, E3-02 | Anonymous 401; a poster token 403 "This page is for job seekers." on Profile, Resume and Preference | Pass |
| E3-03, E3-04 | New seeker: account, role badge hidden until shown, completeness 0 with the eight codes; options (active skills, education levels, four language levels) | Pass |
| E3-05 to E3-13 | Section saves: summary (400 at 151 characters), experience (end = start allowed, 400 end before start and mid-month), education (level name read back, 422 unknown level), certifications (400 http link), skills (422 unlisted, 400 repeated), languages (400 repeated), badges (shown read back, 422 not the account's) | Pass |
| E3-14 to E3-23 | Résumés: PDF 201 and default, .txt, forged .docx and a workbook zip named .docx 415, over 5 MB 413, DOCX by content, row shape, server file names on disk, rename (400 with "/" and with a right-to-left override), download bytes and "Music CV.pdf", another seeker 404 on download / set default / delete / rename, sixth 409 with five rows and five files, set default, delete of the default (newest becomes default, file removed) | Pass |
| E3-24 to E3-28 | Preferences: options and adult flag, place picker searched on the server (400 kind 0), save and read back, six places 400, unknown diocese 422, a minor's Open to Work 422 and read back as off | Pass |
| E3-29, E3-30, E3-CL | Completeness 100 after every section; an empty list clears a section; test rows and stored files removed | Pass |

### Frontend owner click-through (Required; a browser against the API through the gateway)

| Id | Case | Expected | Result |
|---|---|---|---|
| F3-01 | Sign in as a Job Seeker; open the menu. Sign in as a poster; type `/profile`, `/resumes`, `/preferences` | The seeker sees Seeker > My Profile, My Résumés, Job Preferences; a poster has no Seeker menu and is sent to the dashboard by each typed address | Not Run |
| F3-02 | My Profile: the completeness bar and the missing items; Edit each section (Summary, Experience, Education, Certifications, Skills, Languages, Verified Badges), add and remove rows, Save; Cancel with and without changes | One section edits at a time; each Save shows a toast "My Profile" + the API message unchanged, the card shows the saved values (plain text with line breaks) and the completeness is read again; Cancel with changes asks "Discard Changes?"; a refused save shows the API's message in the form | Not Run |
| F3-03 | My Profile > Skills with a skill made inactive after it was chosen; Verified Badges Show toggles | The inactive skill stays chosen, labelled "No Longer Listed", and can be removed; a badge's Shown / Hidden follows the saved switch | Not Run |
| F3-04 | My Résumés: upload a PDF, a DOCX, a .txt and a file over 5 MB; rename; Set As Default; Download; Delete (with the confirm); try a sixth upload | The .txt and the large file are refused in the dialog before sending; the list shows name, type, size, uploaded and the Default tag; the download is saved as `{name}.{ext}`; Upload Résumé is disabled at five; each action shows the API message in a toast titled "My Résumés" | Not Run |
| F3-05 | Job Preferences: choose employment and workplace types, search and add places of each kind (diocese, deanery within a diocese, parish), try a sixth place, Save; sign in as a minor | Places are searched on the server; Add Place is disabled at five; Save shows "Job Preferences" + the API message; for a minor the Open To Work switch is off and disabled with the explanatory note | Not Run |
