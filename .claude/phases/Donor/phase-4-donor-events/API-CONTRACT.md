# Donor phase 4 - API contract (slices A, B and C as built 2026-11-17)

Scripts: `024_Donor_EventDonor.sql` (slice A), `025_Donor_EventList.sql` (slice A, the Admin list extras), `026_Donor_EventShare.sql` (slice B), `027_Donor_EventTree.sql` (slice C), numbered in build order (the design had 024 share, 025 donor, 026 tree). Every case below is checked by `Source/Tests/E2E/Donor/phase-4-donor-events/e2e-phase4.ps1` (28 cases).

Base: `http://localhost:5086/api/v1/{Controller}/{Action}` direct, `http://localhost:5080/donor/api/v1/{Controller}/{Action}` through the gateway. JSON is camelCase. Every answer is the `ResultArgs` envelope `{ statusCode, statusMessage, resultData, errors }`; a 400 carries `errors: [{ field, message }]` with the validator texts below. Dates travel as ISO text. Lists take `pageNumber`, `pageSize` (1 to 100), `search`, `sortBy`, `sortDescending` and answer `PagedResult { items, totalCount, pageNumber, pageSize }`. The caller, his organisation and his role always come from the token (re-checked on the server); no request names a user, a donor or an organisation. An anonymous call answers 401, a wrong role 403.

**Who may see an event** (used below as "visible"): a Donor sees the fund-raising, not-deleted events whose shown status is not Suspended, of an organisation where he is a member (home organisation, or a membership that is accepted, not deleted and subscribed) and whose Donor licence is active; an Admin sees the not-deleted events of his organisation (read only). Shown status: 1 Planning, 2 Active, 3 Completed (also an Active event past its end date), 4 Suspended.

## Slice A

### EventDonor (Donor; `GetEventDetails` and `GetImage` also Admin)

| Action | Verb | Request | Response |
|---|---|---|---|
| `EventDonor/GetEvents` | GET | paging; `statusId` 1 to 3 or empty (empty = Planning and Active); `search` = prefix of the event or organisation name; `sortBy` `organization` (default: organisation, then start), `name`, `start` | 200 `PagedResult<DonorEventCard>`; 400 "Select A Valid Status." |
| `EventDonor/GetEventDetails?eventId=` | GET | the event | 200 `DonorEventDetail`; 404 "No Record Found." (not visible); 400 "Select An Event." |
| `EventDonor/GetImage?eventId=&imageId=` | GET | the event and the image | 200 the file (`image/png` or `image/jpeg`); 404 (unknown image, event not visible, file missing); 400 "Select An Event." / "Select An Image." |

**DonorEventCard**: `eventId, eventName, description, organizationId, organizationName, startDate, endDate, statusId (shown), goalAmount, raisedAmount (null when the event's Show Raised Amount is off), isRaisedShown, isGlobalShare (Facebook, Twitter and e-mail sharing allowed; group sharing always), canPay (Donate offered: go to /donation with { eventId }), firstImageId (null when none), imageCount`. The provider set-up never leaves the server.

**DonorEventDetail**: the card columns without the images count, plus `startTime, endTime ("HH:mm:ss" or null), location, isFundRaising, donorCount (No of Donors Donated: distinct donors of the counted donations), invitedByName, invitedGroupName, invitedOn (the caller's referral of the event, else the latest share of the event in one of his joined groups; all null when none), images [{ eventImageId, sortOrder }]`. `canPay` is always false for an Admin.

Raised everywhere = the one counting rule (`Donor.fn_OrganizationDonation`: paid online, cash, gift estimates, approved cheques).

### EventSetting (Admin)

| Action | Verb | Request | Response |
|---|---|---|---|
| `EventSetting/GetUpcoming` | GET | paging; `search` (name prefix); `sortBy` `start` (default, soonest first), `name` | 200 `PagedResult<{ eventId, eventName, startDate, endDate, statusId, goalAmount, raisedAmount }>`: fund-raising, not-deleted events of the organisation starting after today with stored status Planning or Active |
| `EventSetting/GetSettings` | GET | paging; `search`; `sortBy` `name` (default), `start` | 200 `PagedResult<{ eventId, eventName, startDate, statusId (shown), isShowRaised, isEventSurvey }>`: fund-raising, not-deleted events of the organisation (no settings row = `isShowRaised` true, `isEventSurvey` false) |
| `EventSetting/SaveSettings` | PUT | `{ settings: [{ eventId, isShowRaised, isEventSurvey }] }` (1 to 100 rows, an event once) | 200 "Updated Successfully." `{ outcome, savedCount }`; 404 "No Record Found." when one event is not a fund-raising, not-deleted event of the organisation (nothing saved) |

Validator texts: "Select Between 1 And 100 Events To Save.", "An Event Can Be Saved Only Once.", "Select An Event.".

### Event (Admin, phase 2) - list extras

`Event/GetList` rows also carry `raisedAmount` (Overall Funds Raised), `donorCount`, `hasInKindItems` (an active item), `postedOn`.

## Slice B - EventShare

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `EventShare/CreateLink` | POST | Donor | `{ eventId, channel }` (1 Facebook, 2 Twitter) | 201 "Share Link Created Successfully." `{ eventId, channel, token }`; 404 (not visible); 422 "This Event Can Only Be Shared In Groups." (`isGlobalShare` false) |
| `EventShare/ShareByEmail` | POST | Donor, Admin (Invite Donors) | `{ eventId, emails: [1 to 10 distinct addresses, at most 50 characters each], content (1 to 100 characters) }` | 201 "Share Saved. Mail Is Off, So No Email Was Sent." `{ eventId, linkCount }` (one link per address); 404; 422 as above (a Donor only: the Admin's own event is not limited by `isGlobalShare`) |
| `EventShare/GetGroups?eventId=` | GET | Donor | the event | 200 `{ eventId, eventName, groups: [{ groupId, groupName, isFamilyGroup }] }`: the caller's joined groups of the event's organisation where the event is not shared yet; 404 |
| `EventShare/ShareToGroups` | POST | Donor | `{ eventId, groupIds: [1 to 50 distinct], description (optional, at most 500) }` | 201 "Event Shared Successfully." `{ rows: [{ groupId, groupName, isShared }] }` (`isShared` false = already shared there); 200 "This Event Is Already Shared In The Selected Groups." when no group was new; 404 (event not visible, or a group that is not a joined group of the caller in the event's organisation; nothing saved) |
| `EventShare/GetGroupSharedEvents` | GET | Donor | paging; `groupId` (optional: one group); `search` (event name prefix); `sortBy` `shared` (default, newest first), `event`, `group` | 200 `PagedResult<{ groupId, groupName, isFamilyGroup, eventId, eventName, description, sharedByName, sharedOn, shareDescription }>`: shares of fund-raising, not-deleted events in the caller's joined, subscribed groups |
| `EventShare/Resolve` | POST | anonymous | `{ token }` | 200 `{ eventName, organizationName }`; 404 "This Link Is Not Valid Or Has Expired." for any unknown, malformed or no longer valid link |
| `EventShare/Accept` | POST | Donor | `{ token }` | 200 "Invitation Accepted Successfully." `{ eventId, isJoined, isReferred }`; 404 as Resolve; 403 "You Are No Longer A Member Of This Organization, Please Contact Administrator." (a membership the Admin removed; nothing written) |

A link is `/share/{token}` (43 URL-safe characters, 32 random bytes; the server keeps only its SHA-256 hash). It stops working when the event is deleted, no longer fund-raising or Suspended, when the organisation's licence ends, or when the sharer is no longer a member. Accept writes the referral (the first one of an event wins; level = the sharer's level in the event + 1, 2 for a root sharer; none when the caller shared the link himself) and makes the caller an accepted, subscribed Donor of the event's organisation (a pending or refused invitation is accepted). The front end then opens `/event-details` with `{ eventId }`. Facebook: `https://www.facebook.com/sharer/sharer.php?u=` + the encoded absolute link; Twitter: `https://twitter.com/intent/tweet?url=` + the encoded link.

Validator texts: "Select An Event.", "Select A Valid Share Channel.", "Enter Between 1 And 10 Email Addresses.", "Email Is Required.", "Email Must Be At Most 50 Characters.", "Enter A Valid Email Address.", "Each Email Address Can Be Entered Only Once.", "Content Is Required.", "Content Must Be At Most 100 Characters.", "Select Between 1 And 50 Groups.", "Each Group Can Be Selected Only Once." (also a group id of 0, and a `groupId` of 0 on Shared Events: "Select Between 1 And 50 Groups."), "Description Must Be At Most 500 Characters.", "This Link Is Not Valid Or Has Expired." (empty or longer than 64 characters).

## Slice C - EventTree

| Action | Verb | Role | Request | Response |
|---|---|---|---|---|
| `EventTree/GetInvitedEvents` | GET | Donor | none | 200 `[{ eventId, eventName, startDate }]`: the visible events, by name |
| `EventTree/GetInvitedTree?eventId=` | GET | Donor | the event | 200 `EventTree`: the caller as the root (depth 0) and the people he referred to the event, down to 5 levels; 404 |
| `EventTree/GetGivingTreeEvents` | GET | Admin | none | 200 `[{ eventId, eventName, startDate }]`: fund-raising, not-deleted events of the organisation, by name |
| `EventTree/GetGivingTree?eventId=` | GET | Admin | the event | 200 `EventTree`: the referral forest of the event (roots: sharers who were not referred in the event, and donors of the event without a referral), 5 levels below each root, keeping a branch only when the node or someone below it gave; 404 |

**EventTree**: `{ eventId, eventName, raisedAmount (the event total), nodes: [{ nodeId (the user), parentId (0 for a root), name, depth, amount (the user's counted donations to the event) }] }`, ordered so a parent comes before its children. The front end nests the rows by `parentId`.
