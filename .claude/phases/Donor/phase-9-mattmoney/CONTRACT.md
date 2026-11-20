# Donor <-> MattMoney integration contract (v2, 2026-11-20)

**v2 changes (2026-11-20, from the Donor build):** the redirect and the callback carry Donor's own `PaymentId` and `PartnerUserId`, and the redirect signature covers `PartnerUserId`, so (a) a callback can be matched to its donation even when the donor never returns to the page, and (b) a set-up return cannot be replayed onto another Donor user. Sections 2 and 4 below are updated; everything else is unchanged from v1.

The old MattMoney (`D:\Devops\Source\OptionCSIS\OptionCMM\OptionCMM`, read only) served the legacy Donor through `MMAccessToken`, the hosted `profile` page, `MMAutoPayment`, `MMUpdateOrgDetails` and callbacks. Those features are **ported into the new MattMoney** (`D:\GitSource\OpionCMattMoney`, branch `feature/partner-checkout`) with the same names and flow, and the **Donor service connects to them**. Both sides build against this file. The old flow's security defects are not carried over (analysis: `scratchpad\p9_old_mm_analysis.md`): no card number or CVV is stored by anyone but the processor, every call is authenticated, every callback and return is signed, the amount is fixed on the server.

## Parties and keys

| Item | Where it lives | Notes |
|---|---|---|
| `OrgKey` | issued by MattMoney per organisation; Donor stores it per organisation, encrypted, server side only | identifies the organisation on every partner call (as the new MattMoney partner API already does) |
| `AppKey` | issued by MattMoney for the "Catholic Connect Donor" product | sent with every partner call |
| `MMUserId` | issued by MattMoney per payer; Donor stores it on `dbo.UserDetails.MM_UserId` (legacy column) | the payer's MattMoney profile that holds their saved accounts; Donor never sees card or bank numbers |
| Callback secret | one shared secret for the Donor product, configured in MattMoney (encrypted) and in Donor (`PaymentGateway:CallbackSecret`, user-secrets / environment) | signs every MattMoney -> Donor call and every return redirect |

All calls Donor -> MattMoney go server to server over HTTPS to the MattMoney PaymentGateway host (`MattMoney:BaseUrl` in Donor settings). Responses are HTTP 200 with `ResultCode` 0 = success, 1 = declined / refused, 2 = error, plus `ResultDetail` (a message for logs, never shown verbatim when it carries processor text).

## 1. `POST api/MMPayment/MMAccessToken` (Donor -> MattMoney)

Starts the hosted page, for a payment or to add / change the payer's account.

Request: `{ OrgKey, AppKey, PaymentId (Donor donation id; 0 = account set-up only), PartnerUserId (Donor user id), MMUserId (0 = none yet), Amount (decimal(18,2); 0 for set-up only), IsRecurring (bool: keep the account for later automatic charges), IsChangeAccount (bool), RedirectUrl (absolute https on an origin MattMoney has allow-listed for the product), Email, FirstName, LastName }`

Response: `{ ResultCode, ResultDetail, AccessToken, ProfileUrl, ExpiresOn }`
- `AccessToken`: opaque, random, single use, valid 30 minutes; MattMoney stores only its hash.
- `ProfileUrl` = `{MattMoney frontend}/profile#{AccessToken}` (token in the URL fragment, never the path or query).
- Refused (`ResultCode` 1 / 2): unknown OrgKey / AppKey, organisation cannot take payments, RedirectUrl not allow-listed, invalid amount.

## 2. Hosted page `profile` (MattMoney frontend)

The donor's browser opens `ProfileUrl` (full page). MattMoney:
- verifies the payer by an e-mail one-time code before showing or using saved accounts of an existing `MMUserId` (the old page trusted the id);
- lets the payer add a card or bank account (tokenised at the processor, Payroc; MattMoney keeps the token and the last 4 only, never the full number or CVV) or choose a saved one;
- for `Amount > 0`, charges exactly the amount bound to the token (never an amount from the browser);
- then redirects the browser to `RedirectUrl` with the query
  `PaymentId, PartnerUserId, MMUserId, ResultCode, RefId (MattMoney TransRefID; empty for set-up only), TotalAmount, AccountType (4 card, 5 eCheck), PaymentStatus (section 5), t (unix seconds), sig`
  where `sig = hex(HMAC-SHA256(CallbackSecret, "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}"))` (`PaymentId` and `PartnerUserId` are the values Donor sent in section 1, echoed unchanged). Declined payments and cancellations also redirect (`ResultCode` 1, empty `RefId`).
- Donor verifies `sig` (constant time, `|now - t| <= 300 s`) **and that `PartnerUserId` is the signed-in user** (and, for a payment, that `PaymentId` is that user's donation), stores `MMUserId` on the donor and `RefId` as the donation's `ProviderReference`, and **treats the final status only from the signed callback (section 4)**; the redirect is a hint for the page, not proof of payment.

## 3. `POST api/MMAutoPayment` (Donor -> MattMoney)

Charges the payer's saved (default) account without the payer: wishlist Pay, scheduled and recurring instalments.

Request: `{ OrgKey, AppKey, MMUserId, PaymentId (Donor donation id), PaymentAmount }`
Response: `{ ResultCode, ResultDetail, PaymentId, RefId (TransRefID), FuzeId, AccountType, PaymentStatus, Amount }`
- Idempotent per (`OrgKey`, `PaymentId`): a repeat returns the first result, never a second charge.
- `ResultCode` 1 with `ResultDetail` when the payer has no saved account or the charge is declined.

**Recurring giving:** Donor owns the schedule (its instalment rows) and runs its own daily job that calls `MMAutoPayment` for each due instalment. The old MattMoney-side schedule (`EDVRecurringevents`) and its scheduler that pushed `UpdateEXEPaymentStatus` are not ported: one owner of the schedule, no second copy to drift.

## 4. Payment callback (MattMoney -> Donor)

`POST {Donor API}/api/v1/Payment/Callback` (Donor's existing endpoint, unchanged), `Content-Type: application/json`, body:
`{ "providerReference": "<TransRefID>", "paymentId": <Donor donation id from section 1 / 3>, "partnerUserId": <Donor user id from section 1, 0 for MMAutoPayment>, "paymentStatusId": 0..7, "failedReason": "<text or null>" }`
Donor matches the callback by `providerReference` first, else by `paymentId` (and then stores `providerReference` on that donation), so a payment is applied even when the donor never came back to the return page.
Header `X-Payment-Signature: <hex(HMAC-SHA256(CallbackSecret, rawBody))>` (Donor's existing check).
- Sent for: the hosted-page payment result, every `MMAutoPayment` result, and every later processor status change (ACH settlement, return, reversal, dispute; card approved / declined).
- Delivered through MattMoney's outbox with retries (30 s, 2 min, 10 min, 30 min); 2xx = delivered. Donor answers 2xx for an applied or a repeated callback.

## 5. Payment status codes (both sides)

0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal, 6 Disputed, 7 Pending (the legacy scale; ACH statuses map 1:1). Cards: approved = 3, declined = 2, void = 4, refund / chargeback = 5 / 6. A Funded payment can later move to 5 or 6 (and an ACH return to 2): Donor must accept those later moves.

## 6. Organisation set-up

- `POST api/MMUpdateOrgDetails` (Donor -> MattMoney, the old organisation registration), authenticated by `AppKey` plus the product's platform key (header `X-MattMoney-Platform-Key`, Donor setting, secret): `{ AppKey, PartnerOrganizationId, OrganizationName, Address, City, State, Zip, Email, Phone }` -> `{ ResultCode, ResultDetail, MMOrganizationId, OrgKey }`. MattMoney creates the organisation pending its own approval (merchant account, fees); `OrgKey` is returned once, server to server, and Donor stores it encrypted.
- `POST {Donor API}/api/v1/Payment/OrganizationSettings` (MattMoney -> Donor, the old `MattMoneySettings` push), signed like section 4: `{ "partnerOrganizationId", "mmOrganizationId", "isActive", "isCardEnabled", "isAchEnabled" }`. Donor marks the organisation able to take online payments only when `isActive` and a method is enabled (`IPaymentGateway.CanPay`).

## 7. Out of scope of v1

Refunds and voids from Donor (done in MattMoney admin); MattMoney's own `CreateCheckoutSession` partner checkout (parked on the branch, not used by Donor).
