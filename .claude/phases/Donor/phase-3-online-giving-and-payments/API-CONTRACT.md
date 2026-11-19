# Donor phase 3 - API contract (slices A, B and C as built 2026-11-17)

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

## Giving, slice B (Donor only; the record is always the caller's)

A schedule is the caller's when its `DonorId` is his (a legacy schedule without `DonorId`: when every instalment is his); a money pledge is a `Donor.Donations` row of the caller with frequency 2, `FuzeId` NULL, not deleted, not paid. Anything else answers 404 "No Record Found.". An "open" instalment is status 7, no provider reference, `FuzeId` or ACH reference, not deleted: only open instalments are ever replaced or cancelled.

| Action | Verb | Request | Response |
|---|---|---|---|
| `Giving/GetSchedule?scheduleId=` or `?donationId=` | GET | exactly one (400 "Select A Recurring Donation Or A Money Pledge." otherwise) | 200 `ScheduleForm` = `DonationForm` + `isEditable` + `schedule { scheduleId, donationId (the pledge, else 0), isMoneyPledge, donationFrequency (2 to 5), amount, transactionOn, effectiveFrom, authorizedUntil, recurringDays, recurringDate, donorTypeId, groupId, prayerIntention, isStopped }`; 404 |
| `Giving/UpdateSchedule?scheduleId=` or `?donationId=` | PUT | body `DonationValues` = `DonationInput` without `eventId`, `organizationId`, `categoryId` (same rules and texts) | see Update outcomes |
| `Giving/StopSchedule` | PUT | `{ scheduleId, stopOn (not before today), comments (at most 200) }` | 200 "Recurring Stopped Successfully." `DonationSaved` (`instalmentCount` = instalments cancelled); 400 "Select A Recurring Donation.", "Stop On Is Required.", "Stop On Cannot Be Before Today.", "Comments Must Be At Most 200 Characters."; 404; 422 "This Recurring Donation Is Already Stopped." |
| `Giving/GetSingleGiving` | GET | paged query (`sortBy` `date` default newest first, `event`, `organization`, `type`, `status`, `amount`; `search` = prefix of the event or organisation name) + `donorTypeId` (1 own, 2 the caller's joined groups), `isOnline` (true / false / empty), `donationTypeId` (1 cash, 2 gift, 3 check, 4 credit card, 5 eCheck), `statusGroupId` (1 Processing, 2 Funded, 3 Cancelled) | 200 `{ items, totalCount, pageNumber, pageSize, totalAmount }` of `{ sourceId (1 online, 2 in hand), recordId, lineId, eventId, eventName, organizationName, isOrgDonation, categoryName, groupId, groupName, donatedOn, donationTypeId, donationTypeName ("By Cash", "By Gift", "By Check", "By CC", "By eCheck", "Online"), isInKind, giftName, quantity, chequeNumber, paymentStatusId, statusName, statusGroupId, amount }`; 400 "Select A Valid Donor Type.", "Select A Valid Donation Type.", "Select A Valid Status." |
| `Giving/GetRecurringGiving` | GET | paged query (`sortBy` `from` default newest first, `event`, `until`, `amount`, `frequency`; `search` = prefix of the event name) + `donorTypeId`, `isActive` (true: not stopped with an open instalment from today; false: stopped or finished) | 200 `PagedResult` of `{ scheduleId, eventId, eventName, organizationName, donorTypeId, groupId, groupName, donationFrequency, amount, effectiveFrom, authorizedUntil, isStopped, stoppedOn, stopComment, isActive, instalmentCount, paidCount, nextInstalmentOn, instalments [{ scheduleId, donationId, transactionOn, amount, paymentStatusId, statusName, failedReason }] }` (money pledges included with their own frequency; funded instalments included) |
| `Giving/GetFailedDonations` | GET | paged query (`sortBy` `date` default newest first, `event`, `amount`; `search` = prefix of the event or organisation name) + `listKind` (1 Online Donations, 2 In-Hand Checks) | 200 `{ items, totalCount, ..., totalAmount }` of `{ recordId, eventId, eventName, organizationName, categoryName, referenceId, chequeNumber, chequeDate, failedReason, failedOn, amount }`: the caller's own donations with status 2 (`FailedReason`, `FailedOn`), or his in-hand cheques with status 2 (Reason); the 26 unlinked `ACH.FailedTransactionInfo` rows are not read; 400 "Select A Valid List." |

**Update outcomes** (`resultData` = `DonationSaved`):

| Case | Status | Message |
|---|---|---|
| Not the caller's record; a group not joined | 404 | "No Record Found." |
| Stopped schedule, or a pledge no longer open | 422 | "This Donation Can No Longer Be Changed." |
| `canPay` false for the record's organisation | 422 | "Online Payment Is Not Available For This Organization." |
| One Time (Immediate) for a schedule that is not a money pledge; no instalment in the range | 422 | "The Donation Details Are Not Valid." |
| Frequencies 2 to 5: the same schedule id keeps its values; its open instalments from today are replaced (paid, charged and past ones stay) | 200 | "Updated Successfully." |
| A money pledge changed to One Time (Immediate): the pledge row becomes a one-time donation and is charged now | 200 / 422 | "Your Payment Has Been Processed Successfully." / "Your Payment Is Being Processed." / "Your Payment Was Rejected." (with data) |
| A failure | 500 | "An Internal Server Error Occurred." / "Failed To Save Record." |

## Subscription (existing, slice B)

`Subscription/GetList` organisations now carry `paidAmount` (the donor's counted organisation donations to the organisation through `Donor.fn_OrganizationDonation`: paid online, cash, approved cheques, gift estimates) and `canDonate` (the organisation has DMS access with a licence covering today and `IPaymentGateway.CanPay` answers true). The provider ids never leave the server. The card's Donate opens `/donation` with `{ organizationId }`; My Commitments' money-pledge Edit opens `/donation` with `{ donationId }`; My Giving's Edit opens `/donation` with `{ scheduleId }`.

## Wishlist, slice C (Donor only; the donor is always the token's user)

The SuperAdmin and an Admin get 403, an anonymous call 401. An event that is not a fund-raising, not-deleted event of one of the caller's organisations (home or accepted membership) answers 404 "No Record Found.".

| Action | Verb | Request | Response |
|---|---|---|---|
| `Wishlist/GetList` | GET | paged query (`sortBy` `added` default newest first, `event`, `organization`; `search` = prefix of the event or organisation name) | 200 `{ items, totalCount, pageNumber, pageSize, groups }`; item `{ wishlistId, eventId, eventName, description, organizationId, organizationName, goalAmount (the event's target), raisedAmount (`Donor.fn_OrganizationDonation` rows of the event: paid online, cash, gift estimates, approved cheques), canPay (the event is still available to the caller and `IPaymentGateway.CanPay` answers true) }`; `groups [{ groupId, groupName, isFamilyGroup }]` (the caller's joined groups). No provider id is sent |
| `Wishlist/GetCount` | GET | - | 200 `{ wishlistCount }` |
| `Wishlist/Add` | POST | `{ eventId }` | 201 "Added To Wishlist Successfully." (a removed row is restored, same `wishlistId`); 200 "Already Added To Wishlist." (nothing changed); 400 "Select An Event."; 404. Data `{ outcome, wishlistId, eventId }` |
| `Wishlist/Remove?wishlistId=` | DELETE | a listed row of the caller | 200 "Removed Successfully."; 400 "Select A Wishlist Event."; 404 (another donor's or a removed row) |
| `Wishlist/Pay` | POST | `{ lines: [{ eventId, amount, donorTypeId (1 Individual, 2 Group), groupId (Group: one of the caller's joined groups) }] }` | see Pay outcomes |

Pay validator texts (400): "Select Between 1 And 50 Events To Pay.", "An Event Can Be Paid Only Once.", "Select An Event.", "Amount Must Be Between 1.00 And 999,999.99.", "Amount Can Have At Most Two Decimals.", "Select A Valid Donor Type.", "Group Is Required.".

**Pay outcomes**: every row is checked first, nothing is charged when one fails; then each row is saved as a one-time donation of the event's organisation (`usp_Giving_Manage` ActionId 1), charged with `IPaymentGateway.ChargeStoredMethodAsync` and its answer applied to that donation (`usp_Payment_Manage` ActionId 1). `resultData` = `{ rows: [{ eventId, eventName, organizationName, amount (as typed), donationId, paymentStatusId, providerReference, paymentDetails }], totalAmount }`; the amount typed is not stored on the wishlist.

| Case | Status | Message |
|---|---|---|
| An event not the caller's, or a group not joined | 404 | "No Record Found." (no data) |
| An organisation that cannot take payments | 422 | "Online Payment Is Not Available For This Organization." (no data) |
| Every row Funded | 201 | "Your Payment Has Been Processed Successfully." (row details the same text) |
| Every row Rejected (each stored with status 2, `FailedReason`, `FailedOn`) | 422 | "Your Payment Was Rejected." (with data; row details = the provider's reason) |
| Some rows not funded (rejected, or a row whose save or apply was refused: donation 0 or no reference, status 7, details "Failed To Save Record.") | 201 | "Some Of Your Payments Were Not Successful." |
| Otherwise (processing) | 201 | "Your Payment Is Being Processed." |
| No row could be saved and charged | 500 | "Failed To Save Record." (with data) |
| An exception (rows charged before it keep their result) | 500 | "An Internal Server Error Occurred." |
