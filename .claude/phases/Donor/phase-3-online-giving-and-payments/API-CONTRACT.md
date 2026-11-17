# Donor phase 3 - API contract (slice A as built 2026-11-17)

Base: `http://localhost:5086/api/v1/{Controller}/{Action}` direct, `http://localhost:5080/donor/api/v1/{Controller}/{Action}` through the gateway. JSON is camelCase. Every answer is the `ResultArgs` envelope `{ statusCode, statusMessage, resultData, errors }`; a 400 carries `errors: [{ field, message }]` with the validator texts below. Dates travel as `yyyy-MM-dd`.

## Giving (Donor only; the donor is always the token's user)

The SuperAdmin and an Admin get 403, an anonymous call 401. An event that is not a fund-raising, not-deleted event of one of the caller's organisations (home or accepted membership), or an organisation that is not one of his, answers 404 "No Record Found.", exactly as an unknown id.

| Action | Verb | Request | Response |
|---|---|---|---|
| `Giving/GetDonationForm?eventId=` or `?organizationId=` | GET | exactly one of the two (400 "Select An Event Or An Organization." otherwise) | 200 `DonationForm` (below); 404 |
| `Giving/SaveDonation` | POST | `DonationInput` (below) | see Save outcomes |

**DonationForm**: `header { eventId (0 for an organisation), eventName, organizationId, organizationName, startDate, endDate, startTime, endTime ("HH:mm:ss"), location, description, statusId (shown status, null for an organisation), hasItems (the event offers in-kind items: pledge them on /my-commitments/pledge), isOrganizationDonation }`, `canPay` (the payment gateway's answer for the organisation given to; Pay is disabled when false), `groups [{ groupId, groupName, isFamilyGroup }]` (the caller's joined groups, by name), `categories [{ categoryId, categoryName, isGlobal }]` (organisation donation only: the organisation's and the global category, by name; empty for an event). The provider set-up (MattMoney ids) never leaves the server.

**DonationInput**: `eventId` or `organizationId` (exactly one), `categoryId` (organisation donation: required, the organisation's or the global one), `donorTypeId` (1 Individual default, 2 Group), `groupId` (Group: required, one of the caller's joined groups), `amount` (1.00 to 999,999.99, two decimals), `donationFrequency` (1 One Time (Immediate), 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually; an organisation donation is 1 only), `transactionOn` (2: required, not before today), `effectiveFrom` (3 to 5: required, not before today), `authorizedUntil` (3 to 5: required, at least `effectiveFrom` + 6 days (weekly), + 1 month (monthly), + 1 year (annual), at most + 5 years), `recurringDays` (3: seven characters `0`/`1`, Monday first, at least one `1`), `recurringDate` (4, 5: the day 1 to 28), `prayerIntention` (at most 200; empty = none). Fields of another frequency are ignored. No donor, provider id, status or return address is accepted.

Validator texts (400): "Amount Must Be Between 1.00 And 999,999.99.", "Amount Can Have At Most Two Decimals.", "Select A Valid Donation Frequency.", "An Organization Donation Can Only Be One Time.", "Category Is Required.", "Select A Valid Donor Type.", "Group Is Required.", "Date Is Required.", "Date Cannot Be Before Today.", "Effective From Is Required.", "Effective From Cannot Be Before Today.", "Authorized Until Date Is Required.", "Please Select Valid Date Range.", "Authorized Until Date Must Be Within 5 Years Of Effective From.", "Please Select At Least One Day From The Week Days.", "Choose Date Must Be Between 1 And 28.", "Prayer Intention Must Be At Most 200 Characters.", "Select An Event Or An Organization.".

**Save outcomes** (`resultData` = `DonationSaved { outcome, donationId (the one-time donation or the first instalment), scheduleId (0 one-time), instalmentCount, organizationId, paymentStatusId, providerReference, failedReason, redirectUrl }`):

| Case | Status | Message |
|---|---|---|
| Event / organisation not the caller's; group not joined | 404 | "No Record Found." (no data) |
| `canPay` false | 422 | "Online Payment Is Not Available For This Organization." (no data) |
| Category of another organisation; no instalment in the range | 422 | "The Donation Details Are Not Valid." (no data) |
| Schedule (frequencies 2 to 5): one `dbo.RecurringTransactions` row, one `Donor.Donations` row per instalment, status 7 Pending, nothing charged | 201 | "Saved Successfully." |
| One-time, gateway answer Funded (3) | 201 | "Your Payment Has Been Processed Successfully." |
| One-time, gateway answer Rejected (2): the donation keeps status 2, `failedReason`, `FailedOn` | 422 | "Your Payment Was Rejected." (with data) |
| One-time, gateway answer New / Processing / Pending | 201 | "Your Payment Is Being Processed." |
| A failure (the gateway, the database, a refused apply) | 500 | "An Internal Server Error Occurred." / "Failed To Save Record." (a one-time donation whose payment did not start stays Pending) |

Instalment dates: weekly = every day of the range whose weekday is `1` in the mask; monthly = the chosen day of every month of the range; annual = the chosen day of the month of `effectiveFrom` in every year of the range; never before `effectiveFrom`, never after `authorizedUntil`.

## Payment (anonymous, signed)

| Action | Verb | Request | Response |
|---|---|---|---|
| `Payment/Callback` | POST | header `X-Payment-Signature` = HMAC-SHA256 of the raw UTF-8 body with `PaymentGateway:CallbackSecret`, 64 hexadecimal characters (either case); body `{ providerReference (required, at most 100), paymentStatusId (0, 1, 2, 3, 5 or 6), failedReason (at most 250) }` | see below |

| Case | Status | Message |
|---|---|---|
| No signature, wrong signature, no usable secret configured (empty or under 32 characters), body above 64 KB (checked before the body is bound) | 401 | "Invalid Signature." |
| Invalid body (signature valid) | 400 | validator texts: "Provider Reference Is Required.", "Provider Reference Must Be At Most 100 Characters.", "Select A Valid Payment Status.", "Failed Reason Must Be At Most 250 Characters." |
| Applied (a forward transition: 7 -> 0/1/2/3, 0 -> 1/2/3, 1 -> 2/3, 3 -> 5/6) | 200 | "Payment Status Updated." `{ outcome 1, donationId, paymentStatusId, providerReference }` |
| The same reference and status applied before, or the donation already has the status (nothing changes; the log counts the call) | 200 | "Payment Status Already Received." |
| No donation has the reference (the call may be sent again) | 404 | "No Record Found." |
| Not a forward transition (for example Funded back to New) | 422 | "The Payment Status Cannot Change From Its Current State." |

Settings (`PaymentGateway`): `Provider` (`Stub`, the only implementation until the MattMoney step), `Stub:Ready` (Development true; Pilot, Staging, Live false), `Stub:Outcome` (`Funded` default, `Rejected`), `CallbackSecret` (user-secrets / environment only; empty in every committed file).
