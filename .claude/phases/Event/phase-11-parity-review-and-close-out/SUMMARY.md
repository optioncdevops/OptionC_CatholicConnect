# Phase 11 - Event Parity Review and Close-out: summary

> **Correction 2026-11-19 (parity re-check):** the payment flow (E-A.116) was built on 2026-11-18, after this summary was written (`MattMoneyPaymentGateway`, scripts 131 and 132, `StartPayment` / `CompletePayment`); `MAPPING.md` shows it as Migrated. Still open: MattMoney gives no signed callback (EV6), and live credentials or a sandbox run are not confirmed. Read "Deferred 1" and "payment flow deferred" below with this in mind.

Written 2026-11-17. State of the phase: **Testing**. Every review step that does not need the owner is done; the phase and the Event service are **not Closed**: the owner click-through, the owner decisions and the payment provider are open.

## Result

- The coverage check of the 274 rows of `Doc/Migration/Event/MAPPING.md` is done. Build rows: **239**, of which **Tested 223** and **Migrated 16**; **Deferred 1** (E-A.116, the payment flow); **Dropped 34**. Nothing is Verified: only the owner moves a row to Verified.
- Every Event end-to-end script of phases 0 to 10 ran on `optionccom_ed`, direct and through the gateway, on a fresh build, with **0 Fail**.
- The security review of the Event service ran (security-reviewer agent over the working tree, read-only). No Critical and no High finding. Seven findings were fixed and verified; the rest wait for the owner (below).
- The owner click-through is collected in `CLICK-THROUGH.md` (61 cases, all Not Run).

## What exists (counts)

| Item | Count |
|---|---|
| Event API controllers / actions | 31 / 188 (every action is called by at least one e2e script, checked by name) |
| Event API tests / Application tests | 1,467 / 1,081 (the whole solution: 16 test projects, all pass) |
| Event scripts for `optionccom_ed` (`_LegacyED`) | 104 to 116, 118 to 120, 122, 124, 126 (next free number 127) |
| Event scripts for `optionccom_parish` | none are run: owner decision 2026-11-17 (Event uses `optionccom_ed` only); 077 to 103, 117, 121, 123 and 125 stay in the repository for history |
| Frontend | `event` (staff app) and `event-acutis` (participant app); `npm run check` passed in `event-acutis` on 2026-11-17 (not re-run in `event` in this pass) |

## Commands and results (2026-11-17)

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test CatholicConnect.slnx`: every project passes.
- e2e on `optionccom_ed`, direct and through the gateway (`http://localhost:5080/event`), same result both ways: phase 0 17/17; phase 1 106 cases, 103 Pass, 3 N/A; phase 2 163, 157 Pass, 6 N/A; phase 3 88, 87 Pass, 1 N/A; phase 4 95, 92 Pass, 3 N/A; phase 5 88, 87 Pass, 1 N/A; phase 6 117, 114 Pass, 3 N/A; phase 7 173, 168 Pass, 5 N/A; phase 8 80, 78 Pass, 2 N/A; phase 9 78, 74 Pass, 4 N/A; phase 10 23/23. The N/A cases are Read Only rights (they do not exist on `optionccom_ed`) and similar by-design cases; the individual N/A reasons of phases 5 and 7 were not re-read in this pass.
- Smoke of every page's load calls (`smoke-all-pages-ed.ps1`): 212 of 222 calls OK; the 10 others are correct 404 answers for survey and evaluation records the script does not create.

## Differences from the plan

- Phase 11 was started while earlier phases were not closed (owner instruction, rule "one phase at a time" waived).
- The status board and several `TEST.md` rows were stale and were corrected: E-B.43 and E-B.157 are Migrated and then Tested (the dashboard widget exists since script 120); the rows E5-121 and E7-36, 41, 145, 149 and 158 of the `TEST.md` files showed Fail from earlier runs and now show Pass after the re-runs. The cause of the earlier E5-121 failure (a 500 when booking for a participant deleted by SQL) was not investigated.
- Tested is by phase and action name: rows were not matched to e2e cases one by one, and the unit tests were not re-run per row.

## Security review: fixed and verified

| Finding | Fix |
|---|---|
| M1 verification code could be guessed: a resend reset the wrong-try counter | scripts 123 / 124 (only 124 is run): the counter is kept for a one-hour window; message is now "Too Many Wrong Codes. Please Try Again Later." |
| M2 no rate limit on sign-in, sign-up, send-code, public reads | `Security/PublicRateLimit.cs` in the Event API (20 and 300 calls a minute per client by default; checked live: 5 answers then 429) |
| M3 sign-up revealed which e-mails have an account | neutral answer, no token, sign in next; an "account exists" mail (mail off: logged) |
| L4 CORS open and Swagger served everywhere | shared: any origin with no setting only in Development; Swagger, Scalar and start pages only in Development and Staging (gateway and all hosts) |
| L5 an ended event could still be booked by id | scripts 125 / 126 (only 126 is run): booking answers -6; the parish copy also refused a deleted parish |
| L6 offer 1 plus a reduction could give a negative total | same scripts: discounts of a ticket are capped at its line amount (not reachable through the API, a safety net; its only test is the e2e case E5-76a) |

## Not done / deferred

- **E-A.116 payment flow (MattMoney):** needs the MattMoney API documentation and the signed-callback contract from the owner; the legacy return handler accepted unsigned values and is not copied (defect C1). A paid booking stays Pending Payment.
- Rows kept Migrated: E-A.38, E-A.109, E-A.113 (payment), E-A.85 (no caller, decision open), E-B.69 to E-B.73 and E-B.75 (Zoom pages and meeting creation; live streaming is link-only), E-B.92 (orphan mock), E-B.151 to E-B.155 (layout, menu and partials, no API of their own).
- The owner click-through of every phase: `CLICK-THROUGH.md`, all Not Run.
- A browser was not used by any of these runs: the e2e scripts check the API only.

## Open items (owner)

1. Owner click-through (`CLICK-THROUGH.md`) and the move of rows to Verified.
2. Owner decisions: P1-1 to P1-6, P2-1 to P2-16 and questions 1 to 5 of phase 2, P3-1 to P3-15, P4-1 to P4-22, P5-1 to P5-17, P6-1 to P6-12, P7-1 to P7-13, P8-1 to P8-13 (D1 to D3), P9-1 to P9-14. The recommended defaults are in force.
3. Payment provider contract (E-A.116).
4. Security: L1 done for Event (login in user-secrets; the old password is still in git history: rotate it; Diocese and Parish files still carry theirs), L2 done by a shorter life (480 minutes; tokens stay in localStorage), L3 validation runs before the feature-right check (known, deferred by the owner). Rate limit trusts the first `X-Forwarded-For` value as the Parish service does: the gateway must overwrite that header (not checked).
5. Deployment: the Live and Pilot gateways need `Cors:AllowOrigin` set to the frontend origins, or browsers are blocked.
6. Forgot / reset password by mail needs SMTP values (mail is off); sign-in has no failed-attempt lockout beyond the rate limit.

## Next phase

None: phase 11 is the last Event phase. The service is closed phase by phase once the owner has run the click-through and confirmed the decisions (skill section 6 gates).
