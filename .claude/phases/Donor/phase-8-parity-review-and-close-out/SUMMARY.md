# Phase 8 - Donor Parity Review and Close-out - summary

## Result

**State: Closed (2026-11-19).** The parity review of the whole Donor area, the security list (D-B.38), the full regression and the click-through list are done. The review found one critical and one medium security weakness in the new system; both were fixed and tested in this phase. Every row of `Doc/Migration/Donor/MAPPING.md` is in a final state: **77 Tested, 9 Dropped, 2 Deferred** (the MattMoney rows D-A.29 and D-B.34, built after this phase). `Verified` stays with the owner's click-through (`CLICK-THROUGH.md`).

## What was done

| Track | Result |
|---|---|
| A. Coverage | 277 legacy literals (143 API routes, 95 MVC routes, 39 menu entries) matched: 213 covered, 54 dropped / deferred with a recorded reason, 2 out of scope, 8 gaps, all dead, broken or static pieces or a success page replaced by the API toast (recorded in D-B.39 / D-A.17; nothing to build). `Doc/Migration/Donor/Inventory/J_phase8_parity_recheck.md`. The 11 cross-cutting `Merged` rows got their final states with evidence |
| B. Security (D-B.38) | All 8 legacy defects fixed in the new system (ErrorLog, session forgery, payment callbacks while stubbed, IDOR, SQL injection, stored XSS, secrets in static files, state change by GET) |
| New finding (critical) | The six services shared the JWT issuer, audience and (in Development) the signing key, so the Donor API accepted another service's token and `Authentication/SwitchRole` turned it into a real Donor token, up to SuperAdmin (proven end to end before the fix). **Fixed:** the Donor API's own audience `CatholicConnect.Donor` (four settings files); Donor accepts only its own tokens and no other service accepts a Donor token (owner decision 2026-11-14: Donor is a separate system) |
| New finding (medium) | No rate limit on the anonymous credential actions (account enumeration, password guessing). **Fixed:** `PublicRateLimit` (the Event pattern): `DonorCredentials` on sign-in, forgot / reset password and registration, `DonorPublic` on the two share-link Resolve actions; 429 with a catalog message; 20 / 300 calls per minute per address (Development 1000) |
| C. Regression | Build 0 / 0; Donor API tests 1056 -> 1088, Application 582; every e2e script through the gateway and directly on the final build: phases 0 to 7 all pass (phase 3 37 / 37 with the stub instances; phase 6 18 / 19, E6-15 not runnable on the development data), phase 8 6 / 6 |
| D. Click-through | `CLICK-THROUGH.md`: the 66 `Tested` items of the build phases with an Owner column, plus the phase 7 manual cases |
| E. Close-out | `MAPPING.md`, `PHASES.md`, `Doc/Migration/Donor/README.md`, the Donor and Platform notes, `Doc/Backend/README.md` |

## What changed in the code (phase 8)

- `Source/Backend/src/Services/Donor/CatholicConnect.Donor.API/appsettings.{Development,Live,Pilot,Staging}.json`: `JWTSetting:Audience` `CatholicConnect.Donor`; `RateLimit` section (Development 1000 / 1000, the others 20 / 300).
- `Security/PublicRateLimit.cs` (new), `Program.cs` (`AddPublicRateLimit`, `UseRateLimiter`), `[EnableRateLimiting]` on Authentication (SignIn, ForgotPassword, ResetPassword), Registration (class), EventShare and SurveyShare Resolve; `DonorMessages.TooManyRequests`; `Security/JwtTokenGenerator.cs` comment.
- Tests: `SecurityTests` (Donor audience, both refusal directions, every settings file), `PublicRateLimitTests` (26, including the 429 answer). E2E: `Source/Tests/E2E/Donor/phase-8-parity-review-and-close-out/e2e-phase8.ps1`.
- No database script (scripts still continue at `040`); no frontend file.

## Reviews

- **Security (D-B.38 track):** see above; the two findings are fixed and covered by tests and e2e.
- **Standards (phase 8 code):** no blocking defect. Fixed: the 429 answer tested, XML comments on every member of `SecurityTests`, the file-level usings moved to `GlobalUsings.cs`, explicit `RateLimit` settings for Live / Pilot / Staging. Reported, not changed: the Event test file has the same file-level usings (not Donor).

## Deployment notes (before go-live)

1. **Donor tokens:** the Donor API now issues and accepts only the audience `CatholicConnect.Donor`. Any client gets its Donor token from the Donor API (the donor app already does; it calls only the Donor API). Set `JWTSetting:SecurityKey` per environment as before.
2. **Gateway only:** the rate limiter counts per client address from the first `X-Forwarded-For` value; in Pilot / Staging / Live the Donor API must be reachable only through the gateway (or a proxy that overwrites that header).
3. **Files:** `ApplicationFilePath:Doc_BasePath` is empty in the Live / Pilot / Staging settings and must be set per environment (D-B.33).
4. **Mail:** off (`SendMailFlag 0`) until the SMTP values are supplied (`PHASES.md` open item 4).

## Open items

1. The owner's click-through (`CLICK-THROUGH.md`) moves the 66 `Tested` items to `Verified`.
2. The MattMoney integration (D-A.29, D-B.34): the last Donor step (owner 2026-11-17); online payments run against the stub until then.
3. Watch item: the two donor pickers (`InHand/GetFormData`, `Feedback/GetDonors`) return the organisation's whole donor list (by design); revisit if organisations grow large.
4. Outside Donor, for the owner: the other five services still share the JWT audience and the Development key, so a token of one is accepted by the others (the same class of weakness, between those services); Diocese, ParishAcutis and Parish sign-in have no rate limit. Not changed here (Donor only).
5. A whitespace-only change in `Source/Frontend/donor/src/app/api/fetchAllPages.ts` that this phase did not make: keep it out of a commit unless it is intended.
