# Donor phase 7 - API contract (2026-11-19)

Written with the design (`PHASE.md` 1.1 and 2) after `039_Donor_Dashboard.sql` was applied (twice, exit 0), so the result sets below are the real ones of `Donor.usp_Dashboard_Manage`. The backend and the frontend are built against this file.

Base: `http://localhost:5086/api/v1/Dashboard/{Action}` direct, `http://localhost:5080/donor/api/v1/Dashboard/{Action}` through the gateway. Conventions as phases 5 and 6:
- JSON is camelCase; every answer is the `ResultArgs` envelope `{ statusCode, statusMessage, resultData, errors }`.
- Every action is a `GET` with no parameter: the user and the organisation come from the token (`UserContextData`). An anonymous call answers 401, another role 403.
- Amounts are decimals (USD in the app), dates ISO text; an empty list is `[]`, a missing single row is `null`.
- The success message is "Data Retrieved Successfully." (`ErrorMessages.DataRetrievedSuccessfully`, as the phase 6 reads; the first draft said "Loaded Successfully.", which does not exist, corrected when the backend was built); a failure is 500 with `ErrorMessages.InternalServerError`. The app shows no toast on a read.

## Actions

| Action | Verb | Role | `usp_Dashboard_Manage` | Response `resultData` |
|---|---|---|---|---|
| `Dashboard/GetDonorDashboard` | GET | Donor (3) | ActionId 1, `@UserId` | `DonorDashboardResult` |
| `Dashboard/GetAdminDashboard` | GET | Admin (2) | ActionId 2, `@OrgId` | `AdminDashboardResult` |
| `Dashboard/GetSuperAdminDashboard` | GET | SuperAdmin (1) | ActionId 3 | `SuperAdminDashboardResult` |
| `Dashboard/GetNotifications` | GET | Donor (3) | ActionId 4, `@UserId` | `DashboardNotificationResult` |

## Shapes

**`DonorDashboardResult`** `{ totals, recentDonations, recentCommitments, eventInvitations }`
- `totals` (result set 1): `{ yearToDateAmount, overallAmount, giftQuantity, giftAmount, activeEventCount, commitmentCount }`. `yearToDateAmount` / `overallAmount` / `giftQuantity` / `giftAmount` are the shared base `DashboardAmountResult`.
- `recentDonations` (result set 2, at most 10, newest first): `{ sourceId (1 online, 2 in hand), recordId, lineId, eventId, eventName, isOrgDonation, organizationId, organizationName, groupId, groupName, donationTypeId (0 unknown online, 1 cash, 2 gift, 3 cheque, 4 card, 5 eCheck), paymentMethod ("By CC", "By eCheck", "By Cash", "By Gift", "By Cheque", "" unknown), donatedOn, amount }`. The app shows the organisation name for an organisation donation (`isOrgDonation`) and "-" for an empty method or group.
- `recentCommitments` (result set 3, at most 10, newest first; the columns of My Commitments, `017` ActionId 5): `{ kindId (1 item, 2 money), commitmentId, donationId, eventId, eventName, organizationName, donorTypeId, groupId, groupName, itemId, giftName, committedQuantity (null for money), committedOn, amount (null for an item) }`. "View More" is shown when `totals.commitmentCount` > 0 (legacy: always), Edit and Delete as on My Commitments (Delete = the existing `DELETE Commitment/DeleteMine`).
- `eventInvitations` (result set 4, at most 5, newest first): `{ sharedId, eventId, eventName, groupId, groupName, invitedBy, sharedOn }`.

**`AdminDashboardResult`** `{ funds, counts, nextEvent, upcomingEvents, topDonors, targetExceeded, chart }`
- `funds` (result set 1): `DashboardAmountResult` `{ yearToDateAmount, overallAmount, giftQuantity, giftAmount }`.
- `counts` (result set 2): `{ donorsYearToDate, donorsOverall, retentionYearToDate, retentionOverall (one decimal, shown "{n}%"), eventsYearToDate, eventsOverall, licenceDaysLeft (null without an end date) }`. The app opens the Access Permission Alert once per session when `licenceDaysLeft` is not null and `<= 10` (negative = ended).
- `nextEvent` (result set 3, `null` when none) and `upcomingEvents` (result set 4, at most 6; the app shows 5 and "View More" to `/upcoming-events` when 6 came back): `DashboardEventAmountResult` `{ eventId, eventName, startDate, targetAmount, raisedAmount }`.
- `topDonors` (result set 5, at most 6; 5 shown, "View More" to `/top-donor-list` when 6): `{ donorId, donorName, phoneNumber, email, estimatedGiftsValue, fundsRaised }`.
- `targetExceeded` (result set 6, at most 4): `DashboardEventAmountResult`.
- `chart` (result set 7): rows `{ eventId, eventName, monthNumber, amount }`, one per event and month from 1 to the current month, `amount` cumulative from 1 January; at most 10 events. The app draws one line per event over the months January to the current month, titled "Funds Raised In {year}".

**`SuperAdminDashboardResult`** `{ overallCount, yearToDateCount }` (the app shows "Total Organizations Associated" / Over All = `overallCount`, and "Newly Joined Organizations" / Year To Date = `{yearToDateCount}/{overallCount}`).

**`DashboardNotificationResult`** `{ items, totalCount }`: `items` at most 20, newest first, `{ groupId, groupName, invitedOn }`; `totalCount` all of them. The bell shows the count badge, the header "{n} New Notification" and per item "Group Invitation: Please accept our invitation. From {invitedOn as MM/dd/yyyy}", opening `/groups`.

## Links (app)

| Widget | Target |
|---|---|
| Donor: Active Events card | `/events` |
| Donor: Commitments card, Recent Commitments "View More" | `/my-commitments` |
| Donor: Recent Donations "View More" | `/my-giving` |
| Donor: invitation Event Name | the event details page of phase 4 (as the Shared Events tab) |
| Donor: commitment Edit | as My Commitments (item pledge: the pledge form; money pledge: Make Donation with the donation id) |
| Donor: wishlist dialog Yes | `/wishlist` |
| Admin: Donors cards | `/donors` |
| Admin: Events cards | `/events` |
| Admin: Upcoming Events "View More" | `/upcoming-events` |
| Admin: upcoming event View | the event details page (Admin side) |
| Admin: Top Donors "View More" | `/top-donor-list` |
| Admin: top donor View | `/donations/donor` (the donor's donations, phase 6) |
| Donor bell item | `/groups` |
