# Phase 9 - Surveys and Feedback (Event side) - summary

State: **In Progress** (as `PHASES.md` says; not Closed). Started 2026-11-14 by the owner's instruction; defaults P9-1 to P9-14 in force. Written 2026-11-17 from `PHASE.md`, `LOG.md`, `TEST.md`, `API-CONTRACT.md` and the phase row of `PHASES.md`. Where files disagree the newest dated `LOG.md` entry is used and the disagreement is named below.

## Result

Design, database, backend and both end-to-end scripts are done. The shared survey engine (`dbo`, answers by option id, used later by Donor phase 5) serves event and default surveys of a parish, the builder, a cover image, results, share to attendees (recorded Not Sent, mail off), participant answers (Confirmed booking, once per survey and event) and the staff event evaluation (audience 3). Frontend: files exist; whether they pass `npm run check` is not recorded.

## What exists (counts)

- Scope: 17 items (rows of `MAPPING.md` with this phase number); API contract of 21 endpoints written 2026-11-14.
- Database (scratch): scripts 102 (`dbo` survey engine, `dbo.usp_Survey_Manage` 14 ActionIds after ActionId 14 was added 2026-11-16) and 103 (`Event.SurveyInvitation`, feature 40 Surveys, `Event.usp_EventSurvey_Manage` 5 ActionIds), each applied twice to the scratch database; hand tests of every ActionId; plan checks at 100,001 responses and 100,003 surveys.
- Database (`optionccom_ed`): `114_dbo_Survey_LegacyED.sql` and `115_Event_Survey_LegacyED.sql` written 2026-11-16, dry-run on a throw-away database, then applied in order, each twice.
- Backend (2026-11-16): 3 controllers, 21 endpoints (Survey 13, Evaluation 4, ParticipantSurvey 4); Event API tests 1,179 and Application tests 961 at that date; build 0 warnings, 0 errors.
- Frontend (files only): modules `surveys` and `evaluations` in `event`, `participant-surveys` in `event-acutis`.

## Evidence

- Scratch database, `e2e-phase9.ps1`: 62 / 62 direct and through the gateway (2026-11-16); regressions e2e-phase0 to e2e-phase4 passed.
- `optionccom_ed`, `e2e-phase9-ed.ps1`, 78 cases: first direct run 2026-11-17 was 73 Pass, 1 Fail, 4 N/A (the fail: E9-122, validation ran before the right was checked). After the fix, the newest entries (2026-11-17) record 78 cases, 74 Pass, 0 Fail, 4 N/A direct and through a private gateway. The 4 N/A (E9-40, E9-41, E9-124, E9-125) are Read Only rows, N/A by design on `optionccom_ed`.
- Frontend: `PHASES.md` says the modules exist "files only, not built or checked here"; no file records `npm run check` for the three modules.

## Disagreements between files

- `TEST.md` still shows 73 / 1 / 4, "not run through the gateway" and E9-122 as open; the newest `LOG.md` entries supersede it.
- `PHASE.md` header names `event-portal`; `PHASES.md` and `LOG.md` name `event-acutis`.

## Not done / open

- Owner decisions P9-1 to P9-14 (defaults in force, not confirmed).
- Scripts 102 and 103 not on `optionccom_parish`; no end-to-end run there.
- Owner click-through not run.
- `npm run check` for the three frontend modules; notes in both places and `MAPPING.md` for the frontend rows.
- Sending mail (off; every recipient Not Sent); Donor survey screens are Donor phase 5 (P9-14); no evaluation question is seeded (EV13).
