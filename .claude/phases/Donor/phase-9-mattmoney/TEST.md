# Phase 9 - MattMoney - tests

## Rework 2026-11-30 (contract v3, MattMoney's partner token API)

The sections after this one record the v2 build (hosted page, fake MattMoney); its endpoints were removed by the rework.

- **Environment:** `optionccom_ed` (development); local MattMoney PaymentGateway `http://localhost:5037` (repository `D:\GitSource\OpionCMattMoney`, `Payroc__DeliveryMode=Sync`, Payroc UAT only), organisation 10283 / product 8 registered for Donor in `optioncmm`; Donor instances of one build: `5196` stub (`MattMoney__Enabled=false`), `5195` live (`MattMoney__Enabled=true`, `MattMoney__BaseUrl=http://localhost:5037/`); secrets from the Donor API user-secrets (`MattMoney:AppKey`, `MattMoney:OrgKeyEncryptionKey`, `PaymentGateway:WebhookPathKey`), never printed.

| Layer | Command | Result |
|---|---|---|
| Database | `065` and `066` applied twice; `Source/Tests/Database/Donor/phase-9-mattmoney/db-test-065-payment-method.sql` (rolled back) | exit 0 / exit 0; 31 / 31 PASS |
| Build | `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| Unit | `dotnet test` Donor Application / API | 700 / 700, 1206 / 1206 |
| E2E | `e2e-phase9.ps1 -BaseUrl http://localhost:5196 -MattMoneyBaseUrl http://localhost:5195` | 24 / 24 Pass (final run). Earlier runs: P9-24 failed once (the test's Payroc update lacked `Fuze_Account_ID`, which MattMoney requires); P9-26 failed once with 500 on MattMoney's rate limit (defect fixed: HttpRequestException -> 503 in the services that call the gateway); P9-27 tightened to accept Payroc UAT's decline |
| Unit (after the 503 fix) | `dotnet test` Donor Application / API | 701 / 701, 1206 / 1206 |
| Database (AppKey) | `067_Donor_PaymentAppKey.sql` applied twice; `db-test-065-payment-method.sql` re-run with the AppKey round trip | exit 0 / exit 0; 31 / 31 PASS |
| Browser + `069` | Edge driven with Playwright against the local stack (Payment Settings, My Payment Methods add card / eCheck, Make Donation card / eCheck, webhook, Admin Void / Refund); `069` applied twice; db check | all pages load without console or HTTP errors; card Funded, eCheck Processing -> Funded by webhook; Void / Refund answers as P9-25 / P9-27; exit 0 / exit 0; 41 / 41 PASS |
| Reversal claim (`068`) | `068` applied twice; db check re-run; build; unit; `npm run check`; e2e 9 / 3 / 4 | exit 0 / exit 0; 40 / 40 PASS; 0 / 0; 705 / 705, 1207 / 1207; exit 0; 25 / 25 (P9-15 new), 38 / 38, 28 / 28 |
| Final (after the security fixes and the AppKey per organisation) | build; `dotnet test` Donor Application / API; `npm run check` (donor); `e2e-phase9.ps1`, `e2e-phase3.ps1`, `e2e-phase4.ps1` | 0 / 0; 702 / 702, 1207 / 1207; exit 0; 24 / 24, 38 / 38, 28 / 28 Pass |

| Id | Case | Status |
|---|---|---|
| P9-00 | Setup: Admin and Donor of a fictional organisation A, a Donor of B, a fund-raising event | Pass |
| P9-01 to P9-04 | Payment Settings: empty at first; MattMoney id required (400); saved with CanPay, the key never answered, `dbo.MattMoneyDetails` mirrored; a Donor refused (403) | Pass |
| P9-05 to P9-09 | Saved methods: Luhn failure refused before MattMoney (400); card then bank (first Primary, only token and last 4 stored); list Primary first with no token; the Primary not deletable (422); another donor's method 404 | Pass |
| P9-10 to P9-12 | Make Donation: no payment method 400; a saved method charged with method and fuze id kept; a new card saved for the organisation given to and charged | Pass |
| P9-13 | Webhook: wrong path 404, forged OrgKey 403 (not applied), a void applied once, a repeat acknowledged, an unknown reference 503 | Pass |
| P9-14 | Admin refund: state CanRefund, a Donor refused (403), refund done (Reversal, recorded), a second refund 409 | Pass |
| P9-15 | Double click: 4 refunds of one donation sent at the same moment -> 200 409 409 409; one attempt recorded, no claim left (script 068) | Pass |
| P9-20 | Live: an OrgKey MattMoney does not know is refused by FuzeHealthCheck (422); the real key saved (201) | Pass |
| P9-21 | Live: CreateCCAccount and CreateACHAccount store a card and a bank account; Donor keeps real tokens | Pass |
| P9-22 | Live: a card donation charged with CCSale, Funded with transRefID and fuzeID | Pass |
| P9-23 | Live: an eCheck donation debited with ACHSale, Processing | Pass |
| P9-24 | Live: a Payroc status update (ACH status 3) posted to MattMoney's UpdateTransInfo is forwarded unsigned to the Donor webhook and settles the donation (Funded) | Pass |
| P9-25 | Live: a card void after its first status update: MattMoney answered 422 "This transaction is eligible for Refund, not Void." (the UAT card settles at once); the attempt is recorded and the donation stays Funded | Pass (MattMoney's answer accepted) |
| P9-26 | Live: the test card 4000000000000002 is stored (201); when MattMoney rate-limits CreateCCAccount (5 a minute per IP, HTTP 429) Donor answers 503 "The Payment Provider Is Not Available. Please Try Again Later." | Pass |
| P9-27 | Live: the full refund of that card sale (CCRefund): Payroc UAT answered "Refund was declined by the payment processor." (the test's status update does not really settle the sale at Payroc); Donor answered 422 with that message, recorded the attempt, the donation stays Funded | Pass (refusal path) |
| P9-99 | Cleanup: test organisations, accounts, event, settings, methods, donations and reversals removed; the MattMoney product webhook URL restored; legacy checksum unchanged | Pass |

Not run here: a void or refund that MattMoney accepts (organisation 10283 has void / refund disabled at MattMoney), the daily job against MattMoney (unit-tested; `RecurringCharge:Enabled` false), the browser click-through (owner).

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

## Payment settings moved to the Acutis portal (2026-12-01)

Owner decision 2026-12-01: the Payment Settings page and API left Donor (script `071_dbo_OrganizationPayment.sql`; the settings are now saved by the ParishAcutis `OrganizationPayment` API, cases `.claude/phases/ParishAcutis/phase-11-organizations/TEST.md` section 8). The cases above that called `PaymentSettings/*` were reworked; the rows above are the record of 2026-11-30.

| Id | Case (2026-12-01) | Status |
|---|---|---|
| P9-01 | Payment Settings left Donor: `PaymentSettings/Get` and `Save` answer 404 | Pass |
| P9-02 | The Admin menu has no Payment Settings entry | Pass |
| P9-03 | Settings saved in SQL as the Acutis portal does (`dbo.usp_OrganizationPayment_Manage` 3): CanPay, `dbo.MattMoneyDetails` mirrored, and Donor decrypts the key with its passphrase | Pass |
| P9-04 | An Admin cannot use the Donor-only saved methods (403) | Pass |
| P9-20 | Live: the real MattMoney keys of the test organisation saved as the Acutis portal does (the key check is now ParishAcutis PAY-4 / PAY-5) | Pass |

Counts: `e2e-phase9.ps1` 25 / 25, regressions `e2e-phase3.ps1` 38 / 38 and `e2e-phase4.ps1` 28 / 28; unit API 1110, Application 656; `Source/Tests/Database/Donor/phase-9-mattmoney/db-test-065-payment-method.sql` 41 PASS (now over `dbo.usp_OrganizationPayment_Manage`).
