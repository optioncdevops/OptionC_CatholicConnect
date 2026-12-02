# Donor <-> MattMoney integration contract (v3, 2026-11-30)

**v3 replaces v2 (owner, 2026-11-30).** v2 (2026-11-20) described a hosted MattMoney page (`MMAccessToken`, `profile`, signed return), `MMAutoPayment`, `MMUpdateOrgDetails` and signed callbacks. MattMoney never shipped them: they exist only on the unmerged branch `origin/feature/partner-checkout` (commit 31b014f4, SQL marked "not yet executed"). What MattMoney exposes is its **partner token API** (owner documents "MattMoney Payment Gateway - ACH (eCheck) API", "Credit Card API" and "Webhooks", September 2026; code `D:\GitSource\OpionCMattMoney\backend\Microservices\MattMoney.PaymentGateway`). Owner: "it's like Razorpay for our platform: we take the credit card and eCheck on our side and store the transactions on our side."

## Parties and keys

| Item | Where it lives | Notes |
|---|---|---|
| `OrgKey` | issued by MattMoney per organisation when MattMoney registers it (manually, by MattMoney staff; e-mailed to the organisation) | entered by the organisation's Donor Admin on **Payment Settings**; stored only encrypted (`ENCRYPTBYPASSPHRASE`, passphrase `MattMoney:OrgKeyEncryptionKey`); checked with `FuzeHealthCheck` before it is saved; never sent back to the browser, never logged |
| `AppKey` | one MattMoney product "Catholic Connect Donor" per MattMoney organisation (an AppKey belongs to that organisation: MattMoney checks it by OrgId and AppKey) | entered per organisation on **Payment Settings** with the OrgKey and stored the same way (encrypted, never returned); sent on every account, sale, void and refund, because MattMoney scopes tokens per product and routes webhooks to the product's URL (corrected 2026-11-30: a single AppKey setting could serve only one organisation) |
| MattMoney organisation id | MattMoney's `OrganizationID` | entered with the OrgKey; kept in `Donor.PaymentOrganization.ProviderOrganizationId` and mirrored into `dbo.MattMoneyDetails.MMOrganizationId`, which every form and list reads as "can take payments" |
| Webhook key | setting `PaymentGateway:WebhookPathKey` (at least 32 characters) | the secret `key` query value of the webhook URL configured on the MattMoney product (not a path segment: every log event records the request path) |

Calls go server to server, `POST {MattMoney:BaseUrl}api/{action}`, JSON, field names case-insensitive. Answers are HTTP 200 with `statusCode` 0 approved, 1 declined, 2 error, and `statusMessage` (shown to the user as MattMoney wrote it; MattMoney's documents say so). HTTP 400 (validation), 429 (rate limit, `Retry-After`) and 5xx are failures of the call.

## 1. Saved payment methods (as MattMoney's own Member app)

- A donor may save several cards and bank accounts per organisation. The first one saved becomes **Primary**; the donor changes the Primary one; there is no edit (add a new one, delete the old one); a delete is soft and the Primary one cannot be deleted; re-adding the same account revives the deleted row.
- Card: holder first / last name (max 32, letters, space, `'`, `-`), card type chosen (1 American Express, 2 Discover, 3 MasterCard, 4 Visa), number (Amex 15 digits, others 16, prefix checked against the type: Amex 34/37, Visa 4, MasterCard 51-55 or 2221-2720, Discover 6011/65/644-649; Donor adds a Luhn check), expiry month / year in the future, CVV 3-4 digits. Bank (eCheck): holder names, holder type Personal (0) / Business (1), Checking only (ACHType 0, as MattMoney's form), routing number 9 digits, account number 7-17 digits.
- `POST api/CreateCCAccount` / `api/CreateACHAccount` (`OrgKey`, `AppKey`, the fields above, `EmailAddress`) -> `token`, `token_SF` (may be empty), `transrefid` (a setup fee, 0 when none), `statusCode`, `statusMessage`. Same card + same org + same product -> the same token.
- Donor stores the token, `token_SF`, the last 4 digits, the card type and expiry, the holder type and names. **The full card number, the CVV, the routing and the full account number are never stored or logged**; they pass through the Donor API in memory only, on their way to MattMoney over HTTPS.

## 2. Charging

- `POST api/CCSale` (`Token`, `Token_SF`, `CardType`, `Amount`) / `api/ACHSale` (`Token`, `Token_SF`, `Amount`), with `Custom1` = `DON-{DonationId}`, `ReferenceNumber` = DonationId, `EmailAddress`, `Consumer_IPAddress` -> `transRefID`, `fuzeID`, `statusCode`, `statusMessage`.
- Donor stores `transRefID` as the donation's `ProviderReference` and `fuzeID` as `ProviderFuzeId`, and the method used.
- Status: card approved -> **Funded (3)**; ACH approved -> **Processing (1)** (the webhook settles it); declined (1) -> **Rejected (2)** with `statusMessage`; error (2), HTTP failure -> Rejected with `statusMessage` or "The Payment Provider Is Not Available. Please Try Again Later.".
- Make Donation: one-time donations are charged at once with the chosen (or newly added) method. Wishlist Pay and the daily job of the scheduled / recurring instalments charge the donor's **Primary** method of that organisation; a decline is recorded as Rejected, with no retry (as MattMoney's own auto-withdrawal).

## 3. Void and refund (Donor Admin)

- `POST api/CCVoid` / `api/ACHVoid` (`TransRefID`, `FuzeID`, `Token`, `Token_SF`, `Amount`) before settlement -> donation **Cancelled (4)**; `POST api/CCRefund` / `api/ACHRefund` (`TransRefID`, `FuzeID`, `Token`, `Amount`) after settlement -> donation **Reversal (5)**. **Full amount only** (owner 2026-11-30: no partial refunds in Donor). MattMoney answers which one applies ("eligible for Refund, not Void"); its `statusMessage` is shown. Each attempt is recorded in `Donor.PaymentRefund`.
- **One reversal at a time (script 068).** Before MattMoney is called, Donor claims the donation under a row lock: the claim re-checks the status and inserts a pending attempt that a unique filtered index allows once per donation. A second request (double click, second tab, second Admin) is answered 409 "A Void Or Refund Of This Payment Is Already In Progress." and never reaches MattMoney. MattMoney's answer completes the pending attempt. A claim whose answer was never recorded (timeout, API stopped) stays pending for 10 minutes (`PaymentLimits.ReversalClaimExpiryMinutes`), because MattMoney may have done it; its webhook settles the donation, and a later retry is refused by MattMoney if the sale was already reversed.

## 4. Webhook (MattMoney -> Donor)

`POST {Donor API}/api/v1/Payment/Webhook?key={WebhookPathKey}`, anonymous, the raw Payroc status update forwarded unchanged and **unsigned** (`Custom1` = the OrgKey, `Custom2..4` = our `Custom1..3`). Donor:
1. compares the key in fixed time (404 when wrong, not logged); an update without `TransRefID` is answered 422 (not sent again);
2. finds the payment by `TransRefID` (a donation's `ProviderReference`, else a void / refund's reference);
3. compares `Custom1` with that organisation's OrgKey in fixed time (403 when it differs: never applied);
4. maps the update to a status (a void / refund update that reports a decline is ignored) and applies it through the transitions of `usp_Payment_Manage` (idempotent per reference and status, `Donor.PaymentCallback`): Sale card -> Funded, or Rejected with `Decline_Reason`; Sale ACH -> `ACH_Transaction_Status` 0-6 one to one (7 On reserve -> Processing); a dispute -> Disputed (6); a reversal -> Reversal (5); Void -> Cancelled (4); Refund -> Reversal (5); Return -> Rejected (2);
5. answers 200 once stored (also for a repeat or a move the transitions refuse), 503 when the payment is not found yet (MattMoney retries: the sale's answer may still be being stored) or on a failure.
The processor key and the payer details of the body are never stored or logged.

## 5. Payment status codes

0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal, 6 Disputed, 7 Pending (the legacy scale).

## 6. Not used

`TransactionSummary` (reconciliation, later), `MMAccessToken`, `MMAutoPayment`, `MMUpdateOrgDetails`, the signed settings push, the hosted page, partial refunds.

## Change 2026-12-01 (Donor side only, MattMoney's API unchanged)

The OrgKey, the AppKey and the MattMoney organisation id are entered on the **Payment Settings tab of Edit Organization in the Acutis portal** (ParishAcutis), not on Donor's Payment Settings page, and kept in `dbo.OrganizationPayment` (not `Donor.PaymentOrganization`), still mirrored into `dbo.MattMoneyDetails.MMOrganizationId`. The table "Parties and keys" above keeps the 2026-11-30 wording.
