# Phase 6: Feedback and surveys

Branch: MattMoney `feature/donor-to-mattmoney`. Behaviour follows the Donor service where MM has no rule. MM's `SecureMessage` (support ticket to MM) is a different thing and stays as it is. Check first whether a legacy `[survey]` schema already exists in the MM database and reuse it if it fits.

## Scope

| # | Item | What |
|---|---|---|
| S1 | Feedback | A donor sends feedback to the church; admins read it and reply; the donor sees the replies; status open / closed. |
| S2 | Survey builder | Admin builds surveys (question types as in Donor), a default survey per org (Donor script 070 rule) and event surveys; activate, close. |
| S3 | Answering | Donors answer a survey once (unique per survey and user), from the event or the survey list; the event survey switch (phase 2 settings). |
| S4 | Survey share and report | Share link to a survey; report of answers per question with server paging and export. |

## Safety rules

- Answers and feedback text are stored as plain text and encoded on output (no rich text).
- One answer per donor per survey, enforced by a unique index.
- Org and role checked on the server.

## Status

**Separation (2026-12-16):** no change needed here. The anonymous endpoints use the Donor throttle (`Donor.RequestThrottle`) instead of the ASP.NET rate limiter. The script was re-applied in the run order, clean.

2026-12-16: built, not committed (the working tree of `feature/donor-to-mattmoney`, beside phases 1-5 and 8).

- **Database:** `database/2026-12-16_Donor_Feedback_Surveys.sql` (dated, guarded, re-runnable, compatibility level 120, table types instead of JSON). Applied to dev `optioncmm` twice with `Apply-MmScript.ps1`: both runs gave "53 batches, 0 row(s) affected", so the second run was clean. A rolled-back check script ran 48 checks, all with the expected result, and left no rows. MM had no legacy `[survey]` schema or survey/feedback table, so new `Donor.*` tables were created: Feedback, Survey, SurveyQuestion, SurveyOption, SurveyResponse, SurveyAnswer, SurveyAnswerOption, SurveyShareLink. The only change to an existing object is a new column `Donor.EventDetail.IsEventSurvey` (the event survey switch, default 0); no phase 2 procedure changed.
- **Rules on the server:**
  - One answer per donor per survey: unique index `UX_Donor_SurveyResponse_SurveyUser` plus a locked check; a second answer returns 409.
  - One default survey per organization and one survey per event (filtered unique indexes).
  - Questions are locked once a survey has answers; only the title can change.
  - Share links: 32 random bytes, only the SHA-256 hash is stored, expire after 30 days, can be revoked. The anonymous resolve is rate limited and shows only title, organization and question count. Answering needs a donor sign-in of the same church.
  - All text is plain and encoded on output.
- **API (MattMoney.Admin):**
  - Controllers: DonorFeedback, DonorSurvey, DonorSurveyAnswer (all church-only) and DonorSurveyPublic (anonymous, rate limited).
  - Every request has a validator, and every endpoint checks the Donor role, organization and access level (read-only staff can read but not change).
  - The report is paged JSON; the spreadsheet export comes with phase 7.
- **Frontend:**
  - Donor pages: Feedback and Surveys (answer, read own answers, `?eventId=`).
  - Admin pages: Donor Feedback (reply, close, reopen), Surveys (activate, close, delete, event switch, share links), Survey Builder and Survey Report.
  - Public page: `/donor-survey/{token}`.
  - Menu entries for donor and admin.
- **Gates:**
  - Backend: solution build has 0 errors and 746 warnings, none in phase 6 files.
  - AdminService tests: 938 passed; only the 4 known `SaveVoidRefundPaymentAsync_*` fail. The 55 new phase 6 tests pass.
  - Acutis tests: only the 2 known failures; the 10 new menu tests pass.
  - Frontend: `npm run lint` has 0 errors and 3469 warnings, none in phase 6 files; `npm run build` passes.
- **Open points:**
  - The phase 2 event details page has no "Answer Survey" link yet. `/member/surveys?eventId={id}` opens the event's survey, so the link is a one-line follow-up in that page.
  - Text answers allow 500 characters (legacy Donor allowed 100).
  - The default survey is answered once per donor, not once per event as in legacy Donor; the event is stored on the answer.
