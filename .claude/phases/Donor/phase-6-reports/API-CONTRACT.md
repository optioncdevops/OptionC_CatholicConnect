# Donor phase 6 - API contract (draft, 2026-11-19)

Draft written with the design (`PHASE.md` 1.1 and 2). **Backend built 2026-11-19** (scripts `034_Donor_DonorReport.sql` (slice A), `035_Donor_DonationReport.sql` (slice B), `036_Donor_FailedDonationReport.sql` and `037_Donor_GroupReport.sql` (slice C), applied twice; the 18 endpoints below); the changes made while building are marked **(Built 2026-11-19)**. **(Q2)** marks the rows that follow the owner's answer to Q2 (2026-11-19: the legacy rule). The texts below are the planned catalogue texts (`DonorMessageCatalog`); every case will be checked by `Source/Tests/E2E/Donor/phase-6-reports/e2e-phase6.ps1`.

Base: `http://localhost:5086/api/v1/{Controller}/{Action}` direct, `http://localhost:5080/donor/api/v1/{Controller}/{Action}` through the gateway. Conventions as phase 5:
- JSON is camelCase, and every answer is the `ResultArgs` envelope `{ statusCode, statusMessage, resultData, errors }`. A 400 carries `errors: [{ field, message }]`. Dates travel as ISO text (`dateFrom`, `dateTo` as `yyyy-MM-dd`, inclusive days; empty = no bound).
- Lists take `pageNumber`, `pageSize` (1 to 100), `search`, `sortBy`, `sortDescending` and answer `DonationPagedResult { items, totalCount, pageNumber, pageSize, totalAmount }` (phase 2).
- Every action is a GET for the **Admin** of the token's organisation. An anonymous call answers 401, another role 403. An id outside the organisation answers 404 "No Record Found.".
- An **Export** takes the query of its list (the same parameters; `pageNumber` / `pageSize` are ignored, `search`, `sortBy` / `sortDescending` and the filters are applied as on the list) and answers the `.xlsx` file (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`): one sheet named after the report, the filters applied, the screen's columns, the total row. More than 10,000 rows answers 422 "Too Many Rows To Export. Narrow The Filters.". Nothing is written to any table.

**Donated As** (cash rows): "By Cash", "By Check", "By CC", "By eCheck", "-" (another online method). **Kind**: 1 Cash / Online Transfers, 2 Gifts. **Donor type**: 1 Individual, 2 Group.

Common validator texts: "End Date Cannot Be Before Start Date.", "Select A Valid Donation Type." (`kind`), "Select A Valid Donor Type." (`donorTypeId`), "Select A Valid Sort." (`sortBy` not in the list of the action).

## Slice A - Donor List and Top Donor List

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `DonorReport/GetFilters` | GET | Admin | none | 200 `{ eventsCount, maxAmountDonated, yearCount }`: the bounds of the range filters (the organisation's not-deleted events; the largest member money total; the largest whole years of membership) |
| `DonorReport/GetList` | GET | Admin | paging; `search` (first or last name or e-mail prefix); `sortBy` `name` (default) / `joined` / `events` / `amount`; filters `stateId`, `donorStatus` (0 Active (page default), 1 Inactive, none = All), `eventsFrom` / `eventsTo`, `amountFrom` / `amountTo`, `associationYears` (0 = Below 1 Year), `dateFrom` / `dateTo` (Invited On) | 200 `DonationPagedResult<{ donorId, donorName, isOptionCUser, genderName, email, phoneNumber, address, city, stateName, zipCode, invitedOn, groupCount, donatedEventCount, associationYears, fundsDonated }>`; `totalAmount` = the sum of Funds Donated |
| `DonorReport/Export` | GET | Admin | the filters of `GetList` | 200 `DonorList.xlsx`; 422 |
| `DonorReport/GetTopDonors` | GET | Admin | paging; `search` (name prefix); `sortBy` `name` (default) / `funds` / `gifts` | 200 `{ items, totalCount, pageNumber, pageSize, totalFunds, totalGifts }` of `{ donorId, donorName, phoneNumber, email, estimatedGiftsValue, fundsRaised }`: donors with a counted donation to the organisation and an e-mail |
| `DonorReport/ExportTopDonors` | GET | Admin | `search`, `sortBy`, `sortDescending` | 200 `TopDonorList.xlsx`; 422 |

Validator texts: "Select A Valid State.", "Select A Valid Donor Status.", "Select A Valid Range." (a negative bound, or from above to, for events, amount or association).

## Slice B - Donation reports

Rows of every action: `{ sourceId, recordId, lineId, donorId, donorName, email, phoneNumber, eventId, eventName, isOrgDonation, categoryId, categoryName, groupId, groupName, donatedAs, isInKind, giftType, quantity, donatedOn, amount }` plus the extra columns named per action. **(Built 2026-11-19)** `sourceId` (1 online, 2 in hand), `recordId` (the online donation or the in-hand header) and `lineId` (the gift line, else 0) together are the unique key of a row; `categoryId` is the category of an organisation donation (0 for an event donation). `donatedAs` is "" on a gift row and `giftType` "" on a cash row. Event Based and Organization Based have a fixed order: their `sortBy` / `sortDescending` are accepted and ignored (list and export alike). `totalAmount` = "Grand Total" (Kind 1) or "Estimated Grand Total" (Kind 2).

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `DonationReport/GetEventBased` | GET | Admin | paging (sorted by event, group (type 2), donor, newest first; `search` = donor or group name prefix); `kind`, `donorTypeId` (default 1), `eventId` (optional), `eventStatusId` (1 to 4, the shown status; optional), `dateFrom`, `dateTo` | 200 `DonationPagedResult<row + { eventTotal, groupTotal }>`: the counted donations to the organisation's events; 404 (an event of another organisation) |
| `DonationReport/ExportEventBased` | GET | Admin | the filters of `GetEventBased` | 200 `EventDonations.xlsx`; 404; 422 |
| `DonationReport/GetOrganizationBased` | GET | Admin | paging (sorted by category, group, donor, newest first); `kind`, `donorTypeId`, `categoryId` (optional; the global category allowed), dates | 200 `DonationPagedResult<row + { categoryTotal, groupTotal }>`: the counted donations to the organisation itself; 404 (a category of another organisation) |
| `DonationReport/ExportOrganizationBased` | GET | Admin | the filters of `GetOrganizationBased` | 200 `OrganizationDonation.xlsx`; 404; 422 |
| `DonationReport/GetFamily` | GET | Admin | paging (sort `member` (default) / `date` / `amount`; **(Built 2026-11-19)** `search` = member first or last name prefix); `kind`, `groupId` (required: a not-deleted family group of the organisation), dates | 200 `DonationPagedResult<row + { relationName }>`: the donations made as the group to the organisation (events and the organisation); 404 |
| `DonationReport/ExportFamily` | GET | Admin | the filters of `GetFamily` | 200 `FamilyDonation.xlsx`; 404; 422 |
| `DonationReport/GetIndividual` | GET | Admin | paging (sort `event` (default) / `date` / `amount`; **(Built 2026-11-19)** `search` = event or category name prefix); `kind`, `donorId` (required: a member of the organisation), dates | 200 `DonationPagedResult<row>`: the donor's donations to the organisation, individual or as a group; 404 |
| `DonationReport/ExportIndividual` | GET | Admin | the filters of `GetIndividual` | 200 `IndividualDonation.xlsx`; 404; 422 |

Validator texts: "Select A Valid Event.", "Select A Valid Event Status.", "Select A Valid Category.", "Select A Family Group.", "Select A Donor.".

Pickers reused (no new endpoint): `Event/GetPicker` (events), `Category/GetPicker` (categories with the global one), `InHand/GetFormData` (donors; groups with `isFamilyGroup`).

## Slice C - Failed Donations and Donor Groups

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `FailedDonationReport/GetList` | GET | Admin | paging (`sortBy` `date` (default, newest first) / `donor` / `amount`; `search` = donor name prefix); `listKind` (1 Online Donations, 2 Check Donations), `dateFrom`, `dateTo` | 200 `DonationPagedResult<{ recordId, donorId, donorName, email, phoneNumber, eventId, eventName, categoryName, isOrgDonation, groupId, groupName, donatedOn, paymentType, paymentStatusId, paymentStatusName, failedReason, chequeNumber, amount }>` (**(Built 2026-11-19)** `donorId`, `eventId`, `groupId` added; a cheque row has `paymentType` "", `paymentStatusId` 0, `paymentStatusName` ""). Online: the organisation's online donations that are not Funded or Pending with a completed transaction **(Q2: the legacy rule, owner 2026-11-19)**; Check: its rejected in-hand cheques, dated by `SubmittedOn`, `failedReason` = the reject reason |
| `FailedDonationReport/Export` | GET | Admin | the filters of `GetList` | 200 `FailedDonations.xlsx` (sheet "Online Donations" or "Check Donations"); 422 |
| `GroupReport/GetGroups` | GET | Admin | none | 200 `[{ groupId, groupName, isFamilyGroup }]`: the organisation's not-deleted, not-OptionC groups, by name |
| `GroupReport/GetList` | GET | Admin | paging (Family groups first; `sortBy` `name` (default) / `active` / `inactive`; `search` = group name prefix); `groupId` (optional) | 200 `PagedResult<{ groupId, groupName, purpose, isFamilyGroup, activeCount, inactiveCount }>`; 404 (a group of another organisation) |
| `GroupReport/Export` | GET | Admin | the filters of `GetList` | 200 `DonorGroups.xlsx`; 404; 422 |

Validator texts: "Select A Valid List." (phase 3 text), "Select A Valid Group.".

**(Built 2026-11-19)** Notes for the pages: `DonorReport/GetList` `phoneNumber`, `address`, `city`, `stateName`, `zipCode` are "" when not stored; `invitedOn` may be null. A family-group pick of a friends group answers 404 like another organisation's group. `GroupReport/GetList` `purpose` is "" when none (the export writes "-"). The exports write one sheet: the report title, one row per filter ("All" for an empty one), the column headers of the screen, the rows (an organisation donation's event cell is "{category} (Organization)" on Family, Individuals and Failed Donations) and the total row; sheet names "Donor List", "Top Donor Details", "Event Based Donation", "Organization Based Donation", "Donation By Family", "Donation By Individuals", "Online Donations" / "Check Donations", "Donor Groups".

The Donor's own Failed Donations (`Giving/GetFailedDonations`, phase 3) is unchanged; `/failed-donation` renders the Admin report for an Admin and the phase-3 page for any other role.
