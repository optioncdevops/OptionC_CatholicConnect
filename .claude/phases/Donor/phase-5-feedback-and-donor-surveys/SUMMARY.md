# Phase 5 - Feedback and Donor Surveys - summary

## Result

**State: Closed (2026-11-19).** Built and tested; the owner waived the 100,000-row plan check (`TEST.md` DB-6), as for phases 0 to 4. The 9 items are `Tested`; `Verified` stays with the owner.

## What exists (counts)

| Area | What was built |
|---|---|
| Database | 5 scripts in `Source/Database/Optionccom_ed/` (`028` to `032`), listed below; 3 new tables, 1 new menu row |
| Backend | 6 new controllers with 33 endpoints, listed below |
| Tests | Donor API 826 -> 988, Donor Application 498 -> 553; `e2e-phase5.ps1` 34 cases |
| Frontend (`donor`) | New modules `feedback` and `surveys`; the post-donation survey dialog in `giving`. Routes: `/feedback` (by role), `/surveys` (by role), `/survey-editor`, `/default-survey`, `/survey-response`, `/survey-settings`, `/survey-answers`, `/survey-report`, `/default-survey-report`, and the public `/survey/:token` |

**Scripts:**
- `028_Donor_Feedback`: `Donor.usp_Feedback_Manage`, ActionIds 1 to 8.
- `029_Donor_Survey`:
  - the tables `Donor.SurveyOption` and `Donor.SurveyAnswerOption`;
  - a one-time conversion of the legacy Donor choice options (57 options of 16 questions) and answers (12 of 12, exact);
  - `usp_Survey_Manage` 1 to 10 and `usp_SurveySetting_Manage` 1 to 2;
  - the Survey Settings menu row 224.
- `030_Donor_SurveyAnswer`: `usp_SurveyAnswer_Manage` 1 to 4.
- `031_Donor_SurveyReport`: `usp_SurveyReport_Manage` 1 to 4.
- `032_Donor_SurveyShare`: the table `Donor.SurveyShareLink` and `usp_SurveyShare_Manage` 1 to 6.

**Controllers:**

| Controller | Endpoints | Notes |
|---|---|---|
| `Feedback` | 8 | |
| `Survey` | 10 | |
| `SurveySetting` | 2 | |
| `SurveyAnswer` | 4 | |
| `SurveyReport` | 4 | the XLSX export goes through `IExcelWorkbookService` |
| `SurveyShare` | 5 | `Resolve` is anonymous |

The legacy `Survey.*` tables are reused and their rows kept. EMS rows (`EMSEventId` or `ParticipantId` set) are excluded by every new read and never changed.

## Commands and results

See `TEST.md`. The coordinator re-ran these:

| Check | Result |
|---|---|
| Build | 0 warnings, 0 errors (the last build was fresh, on 2026-11-19) |
| Every test | all pass |
| `npm run check` | OK |
| `e2e-phase5.ps1` | 34 / 34 directly and 34 / 34 through the gateway |
| Headless-Chrome pass | 9 / 9, with no page error and no 5xx |

**Regressions through the gateway:**
- phase 4: 28 / 28;
- phase 3: 33 / 37 (4 Not Run, which need the stub instances and pass directly);
- phase 2: 77 / 77;
- phase 1: 90 / 91 at close (D1-O18, explained under "Open items"); 91 / 91 after script `033` (2026-11-19);
- phase 0: 52 / 52.

## Decisions (`PHASE.md` 1.1)

- **Owner:**
  - Q1: Survey Settings is built, as an organisation master switch, with exactly one survey type enabled.
  - Q2: survey sharing follows the legacy: Send Survey to donors and groups, an e-mail link, mail off.
- **Defaults:**
  - Answers are stored by option id. The legacy stored them by position.
  - One response per donor, survey and event.
  - The event picker offers Active and Completed fund-raising events.
  - Builder limits: a title of up to 100 characters, a question of up to 200, 1 to 50 questions, 2 to 4 options.
  - Images are read by survey id through an authorised read.
  - The survey link is a 32-byte random token, and only its SHA-256 hash is stored.
  - The legacy post-donation dialog is kept.
- **Coordinator, at close-out:**
  - Back on Survey Answered Details (and its redirect when the page has no state) goes by role: the SuperAdmin to `/default-survey-report`, the Admin to `/surveys`. Before, both went to `/surveys`, which shows a SuperAdmin the donor page.
  - The outside change behind D1-O18 was left untouched, for the owner to decide.

## Legacy defects fixed or not reproduced

These are listed in `Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md`, which has 26 entries.

**Security:**
- Ids came from the request.
- The survey title check was open to SQL injection.
- The MVC controller and its upload helpers were anonymous.
- The SuperAdmin's JWT was rendered into the page.
- Texts were stored and shown without encoding (stored XSS).
- Share links carried the ids in clear, and the mail inserted text sent by the client.

**State changes and data integrity:**
- State changed through GET requests.
- A survey was hard-deleted with no check for answers.
- Answers were stored by position in comma- or `$`-joined strings.
- Duplicate responses were accepted.
- Feedback was saved with no checks, and stored `EventId -1`.
- An Admin could reply to a feedback any number of times.

**Broken behaviour:**
- The donor's answer path was broken.
- The editor's question loop broke when a middle question was deleted.
- The event picker used the codes of the wrong lookup.
- The default survey was saved under the first survey id.
- Survey Settings wrote a row on every page load, breaking its own rule.
- The report skipped donors and showed deleted questions without marking them.
- The donor survey cards used the wrong image folder.
- Event names were read from the Event tables instead of the Donor event record.

**Clean-up:**
- Dead endpoints were dropped.
- Message texts were corrected to Title Case without typos.
- Dates were formatted as text in SQL.

## Not done or deferred

- **Mail sending:** survey sharing logs "would send".
- **The 100,000-row check** (DB-6): waived by the owner.
- **The owner's browser acceptance** (`Verified`): cases M-1 to M-6 are Not Run.

## Open items

- **D1-O18 (settled 2026-11-19, script `033`): Save Access Rights failed because of an outside change** (`PHASES.md` open item 9).
  - On 2026-11-18 at 11:57, someone changed `Donor.usp_Organization_Manage` directly in `optionccom_ed`. It now takes a new type, `Donor.OrganizationAccessRightList` (with `IsEMSAccess`), and writes Event access.
  - No script of this repository creates that type.
  - Phase 5 did not cause this and did not change it.
  - It was the Event service's work. Script `033` adopts it unchanged, and the Donor API and organisation pages now carry Event access (phase 1 `LOG.md`).
- **`SurveyShare/Resolve` has no rate limit.** This is the same as in phase 4 and is left for the phase 8 security review.
- **Not exercised in the browser:** Reply, the editor with an image, Send Survey, Export To Excel, the post-donation dialog and a valid survey link. The e2e cases cover them through the API.

## Next phase

Phase 6, Reports.
