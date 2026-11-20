# Phase 9 - MattMoney - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server (Donor API user-secrets `ConnectionStrings:ConnString`; the password only in `SQLCMDPASSWORD` per run).
- **APIs:** one build (`dotnet build CatholicConnect.slnx --no-incremental --artifacts-path <scratchpad>\donor9`), five instances in Development, all stopped afterwards: `5196` stub, `5197` `PaymentGateway__Stub__Outcome=Rejected`, `5198` `PaymentGateway__Stub__Ready=false`, `5199` `RateLimit__CredentialPermitLimit=3`, `5195` `MattMoney__Enabled=true` with `BaseUrl=http://localhost:5194/`, `AppKey=e2e-app-key`, `PlatformKey=e2e-platform-key`, `ReturnUrl=http://localhost:5186/payment-return` and a random 48-character `OrgKeyEncryptionKey` (test values, environment of the process only).
- **MattMoney:** not deployed; `e2e-phase9.ps1` starts a local fake (HttpListener on 5194) answering `MMUpdateOrgDetails`, `MMAccessToken`, `MMAutoPayment` as in the contract (idempotent per PaymentId). No real payment.
- **Date:** 2026-11-19 / 2026-11-20.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build Source/Backend/CatholicConnect.slnx --no-incremental --artifacts-path <scratchpad>\donor9` | 0 warnings, 0 errors |
| `dotnet test` Donor API tests | 1108 passed after contract v2 (1088 before the phase: +20: PaymentAccountController, OrganizationSettings, validators of the push, set-up, registration, return (PartnerUserId required) and callback (echoed ids not negative), the later-move statuses) |
| `dotnet test` Donor Application tests | 637 passed after contract v2 (582 before the phase: +55, including the v2 return payload and the refusal of another payer's return; MattMoneyPaymentGateway against a fake HttpMessageHandler (request shapes, PascalCase contract names, keys, platform key header only on the registration, answer mapping, idempotent repeat, HMAC of callbacks and returns computed independently, the 300 s window), PaymentAccountService, RecurringChargeService (claim window, one charge per instalment, failures, batch bound), stub, Make Donation schedule set-up page, Wishlist without account, settings push) |
| `npm run check` (`Source/Frontend/donor`) | exit 0 |
| `040_Donor_MattMoney.sql`, `041_Donor_PaymentReturn.sql`, `042_Donor_PaymentCallbackMatch.sql` with `sqlcmd -C -I -b -d optionccom_ed` | each applied twice, exit 0 |

## Cases (`Source/Tests/E2E/Donor/phase-9-mattmoney/e2e-phase9.ps1`)

| Id | Required | Area | Case | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| P9-00 | Yes | Setup | tokens, organisations A and B, a fund-raising event | ids | as expected | Pass |
| P9-01 | Yes | Return (stub) | signed return of the donor's funded donation stores MM_UserId, status unchanged | 200, status 3, MM_UserId 4242 | as expected | Pass |
| P9-02 | Yes | Return | changed value, > 300 s, malformed sig, no token, Admin | 422 x2, 400, 401, 403 | as expected | Pass |
| P9-03 | Yes | Return | another donor's donation | 404, reference kept, MM id not stored on the caller | as expected | Pass |
| P9-04 | Yes | Set-up / registration (stub) | no page; no organisation; stub registration; Donor registering | 200 no page, 400, 422, 403 | as expected | Pass |
| P9-05 | Yes | Settings push | unsigned; other MattMoney id; no ids | 401, 404, 400 | as expected | Pass |
| P9-06 | Yes | Callback | Funded -> Disputed, repeat, ACH return -> Rejected, Funded again, void, reversal | 200, already received, 200, 422, 200, 200 | as expected | Pass |
| P9-07 | Yes | Job selection | ActionId 4 in a rolled-back transaction | today's instalment claimed and stamped once, none older than 3 days, second claim empty | as expected | Pass |
| P9-08 | Yes | Return (v2) | a validly signed set-up return of the donor replayed by another donor (PartnerUserId not the caller) | 422, nothing stored | as expected | Pass |
| P9-10 | Yes | Registration | MMUpdateOrgDetails with platform key and AppKey; key encrypted, never answered; second time | 201, encrypted, 409 | as expected | Pass |
| P9-11 | Yes | Settings push | active card + ACH | CanPay true, marker row, form canPay | as expected | Pass |
| P9-12 | Yes | Make Donation | MMAccessToken shape, ProfileUrl answered, donation Pending | 201 processing, page, 7 | as expected | Pass |
| P9-13 | Yes | Callback + return (v2) | unknown reference without paymentId 404; callback before any return matched by paymentId, reference stored, Funded once; late return stores the MattMoney id | 404, 200, 3, already received, 200 | as expected | Pass |
| P9-14 | Yes | Callback + return | callback naming the donation with another payer not matched; declined page without RefId | 404 (unchanged), 422, Rejected with reason | as expected | Pass |
| P9-15 | Yes | Wishlist Pay | MMAutoPayment shape, Funded with RefId; donor without account refused before saving | 201, 3, 422 | as expected | Pass |
| P9-16 | Yes | Account set-up | page for A, refused for B, schedule of a donor without account answers the page | 200, 422, 201 with page | as expected | Pass |
| P9-17 | Yes | Settings push | inactive -> marker 0; no key or provider id in any answer | canPay false | as expected | Pass |
| P9-99 | Yes | Cleanup | everything created removed, legacy donations and MattMoneyDetails unchanged | 0 left, same checksum | as expected | Pass |

Contract v1 build: run 1 and run 2 (2026-11-20) 17 / 17. Contract v2 build (script 042, 2026-11-20 09:33): run 1 and run 2 18 / 18; `e2e-phase3.ps1` 37 / 37 on the same build. The fake MattMoney needed no change for v2 (it answers the server-to-server calls; the return and the callbacks of v2 are signed by the script itself).

## Regressions (same build, 2026-11-20)

| Script | Result |
|---|---|
| `e2e-phase0.ps1` | 52 / 52 |
| `e2e-phase1.ps1` | 91 / 91 |
| `e2e-phase2.ps1` | 77 / 77 |
| `e2e-phase3.ps1` (5196 + 5197 + 5198) | 35 / 37, then 37 / 37 after G3-16 was aligned with contract 5 (Cancelled 4 is now a card void a provider may send; the case uses Pending 7) |
| `e2e-phase4.ps1` | 28 / 28 |
| `e2e-phase5.ps1` | 34 / 34 |
| `e2e-phase6.ps1` | 18 / 19 (E6-15 Not Run, as before) |
| `e2e-phase7.ps1` | 18 / 18 |
| `e2e-phase8.ps1` (5196 + 5199) | 6 / 6 |

## Coverage check

Contract 1 (P9-12, P9-16, unit), 2 (P9-01 to P9-03, P9-13, P9-14, unit), 3 (P9-15, P9-07, unit job tests; the hosted job itself was not run against a provider), 4 (P9-06, P9-13), 5 (P9-06, validator tests), 6 (P9-05, P9-10, P9-11, P9-17).

## Defects found

1. 040 ActionId 3 wrote the MattMoney id before checking the donation (a refused return still linked the payer account to the caller): fixed by `041`.
2. Contract points that Donor cannot close alone (reported to the coordinator): the callback (contract 4) carries only the RefId, so a payment whose browser never comes back to `/payment-return` cannot be matched (callbacks answer 404 until MattMoney's retries end); the return signature (contract 2) does not bind the payer (PartnerUserId), so whoever replays a fresh set-up return (PaymentId 0) within 300 s gets that MattMoney id stored on his account. Suggested v2: add `PaymentId` and `PartnerUserId` to the callback body and to the return signature. **Closed by contract v2 (2026-11-20):** script `042` matches the callback by reference, else by `paymentId` of `partnerUserId` (P9-13, P9-14); the return verifies the v2 signature and refuses a `PartnerUserId` that is not the caller (P9-08, unit tests).

## Result

Testing: all Required cases Pass. Open before Closed: the notes (architecture, PHASES.md, MAPPING.md, Optionccom_ed README rows), and a live check once MattMoney is deployed.
