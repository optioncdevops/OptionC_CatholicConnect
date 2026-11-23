# Phase 9 - Surveys and Feedback - TEST

This file so far holds the end-to-end run on the legacy database. The unit-test numbers, the scratch-database run of `e2e-phase9.ps1` and the owner's click-through are written when the phase closes (`PHASE.md` section 3).

## Run on the legacy database optionccom_ed (2026-11-17)

Script: `e2e-phase9-ed.ps1` (this folder), the cases of `e2e-phase9.ps1` (the E9-nn ids are kept) adapted to the legacy tenant model plus the ED-specific checks. Run on 2026-11-17 against the Event API (Development) on `optionccom_ed` with scripts 114 and 115 applied (compatibility level 130, mail off, files under `D:\CatholicConnectData\Event`, `Events/Surveys`), **direct** `https://localhost:5085`, tag e2e193871. Not run through the gateway. Transport `curl.exe`. Nothing secret printed or written; no DDL; the only UPDATE is the licence end date of the script's own organisation A.

**Fixtures** (random tag, all removed by own ids in `finally`, 0 rows left): organisations "E2E Org P9 <tag> A/B"; accounts <tag>.*@e2e.catholicconnect.local (organiser of A, organiser of B, EMSRoleId 3, EMSRoleId 1 with IsEMSAccess 0, an account deleted during the run); three events by SQL, one ticket per event, two participants, four bookings (Confirmed, Pending, Confirmed, Confirmed on another event), three attendees (one without an e-mail address). Survey cover images are written through the API under `Events/Surveys` and removed by their exact names.

**Result (78 cases, one row per id).**

| Run | Cases | Pass | Fail | N/A |
|---|---|---|---|---|
| Direct (5085) | 78 | 73 | 1 | 4 |

All 21 endpoints are called at least once (Survey 13, Evaluation 4, ParticipantSurvey 4). Result codes of `dbo.usp_Survey_Manage` and `Event.usp_EventSurvey_Manage` reached: 0, -1, -2, -3, -28, -29, -30 (-8, the 200-survey limit, is a unit / scratch-database case).

| Area | Ids |
|---|---|
| Setup, anonymous and wrong token kind | E9-00 to E9-02 |
| Survey builder: add, duplicate title, invalid forms, view, lists, paging, search, update, status | E9-10 to E9-27 |
| Cover image | E9-30 to E9-34 |
| Participant surveys and answers | E9-50 to E9-61 |
| Results, text answers, respondents, locked survey | E9-70 to E9-81 |
| Share with attendees | E9-90 to E9-95 |
| Event evaluation | E9-100 to E9-106 |
| Delete | E9-110, E9-111 |
| Added for `optionccom_ed`: Deny, tenancy, tokens, licence, deleted account, paging, files | E9-120 to E9-160, E9-198, E9-199 |

### Defect found (API, not fixed here)

1. **Validation runs before the right is checked** (E9-122), the same defect as phase 7 E7-158. A Deny account (EMSRoleId 3 or IsEMSAccess 0) that sends an INVALID (empty) body to `Survey/SaveSurvey` or `Evaluation/SaveEvaluation` gets 400 with the validation messages, not 403 (with a valid body it is 403: E9-121S, E9-121E, 13 + 4 actions x 3 accounts). A control call of `Budget/SaveBudget` in the same run also gave 400. Probable cause: both are global filters and `FluentValidationFilter` (`AddFluentValidationSetup` in `Program.cs`) is registered before `FeatureAccessFilter` (`ServiceExtension.cs`); not verified further.

No script expectation had to be changed for the ED model beyond the tenant column, the events made by SQL and the Read Only rows.

### N/A rows (4)

| Case | Reason |
|---|---|
| Read Only staff user (E9-40, E9-41) and Read Only on Surveys and Event Evaluations (E9-124, E9-125) | N/A by design: `optionccom_ed` has Read/Write or Deny only (no `Event.ModuleRight`, AccessRight 2 does not exist). The real Deny cases (E9-120 to E9-123, 63 refused calls) run instead; the verb rule is covered by the controller and `FeatureAccessFilter` unit tests. |

### Not covered

The gateway run, Read Only, the 200-survey limit at volume, sending mail (it is off: every recipient is Not Sent).

## Update 2026-11-17 (after the first run above)

The first run (table above: 73 Pass, 1 Fail, 4 N/A, direct only) is kept as it was. The one failure, E9-122 ("validation runs before the right is checked", section "Defect found"), is **fixed**: the right filter is registered ahead of the validation filter (`FeatureAccessFilter.FilterOrder` = -1000), so a Deny account gets 403 for any body. Re-runs on `optionccom_ed`: through a private gateway 78 cases, 74 Pass, 0 Fail, 4 N/A (`LOG.md`, 2026-11-17 [gateway]); direct on a fresh build after the shared Dapper fix, 74 of 78 with 0 Fail and 4 N/A (`phase-7-operations/LOG.md`, 2026-11-17). The 4 N/A are the Read Only rows (E9-40, E9-41, E9-124, E9-125), by design on `optionccom_ed`. The statements "Not run through the gateway" and "not fixed here" above are superseded.
