# Phase 4 - Donor Events

State: Closed | Closed: 2026-11-18 | Started: 2026-11-17 | Depends on: 2 (Donor's own events) | Scope: event list for donors and admin, upcoming events, event settings, explore and share, invitation and giving trees | Items: 10 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Design written 2026-11-17 (sections 1.1 and 2); owner GO 2026-11-17. Slices A, B and C are built and tested (section 3); closed 2026-11-18 on the owner waiver of the 100,000-row check (`SUMMARY.md`).

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.12 | Share/invite link protocol (encrypted Sharedthrough/SharedBy/SharedOn/SharedEventId/SharedOrgId/IsDMSAccess) and referral tree (`SaveEven... | Build | Tested | slice B: share links, Resolve, Accept with the join, referral (026) |
| D-A.36 | Event list/share/explore (share via email, group, social; encrypted link; add to wishlist; donate). | Build | Tested | slices A and B: cards, details, Interested, Donate, Share (024, 026) |
| D-A.37 | Invited Tree (event and donor selectors, 5-level tree builder with defects). | Build | Tested | slice C: Invited Tree (027) |
| D-B.1 | Event list admin screen (`event-list`): status, start/end filter, 9-column client grid, links to `event-info`; API `GetEventListByAdmin` ... | Build | Tested | slice A: /events Admin list extras (025) |
| D-B.2 | Upcoming events screen (`upcoming-events`): 5-column grid, API `get-upcoming-event-details` -> `Donor.GetUpComingEventDetails`; double-ca... | Build | Tested | slice A: /upcoming-events (024) |
| D-B.3 | Event settings (`eventsetting`): per-event Show raised amount and Event or Default survey switches, API `GetAllevents` + `SaveEventFundst... | Build | Tested | slice A: /event-settings (024) |
| D-B.4 | Event share/invite page (`event-share`): unfinished prototype, Invite not wired. | Build | Tested | slice B: Invite Donors on the Admin list (026) |
| D-B.6 | Event cards and exploring (events.js, explore-event.js): APIs `GetEventInformation`, `GetExploreEventDetails`, `AddWishList`; events are ... | Build | Tested | slice A: event cards and details, donor images (024) |
| D-B.7 | Event sharing via groups (`GetGroupsByEvent`, `SaveSharedEventsViaGroup` share one proc) and via e-mail/social (EndUser actions, other sl... | Build | Tested | slice B: group and e-mail / social sharing, Shared Events tab (026) |
| D-B.26 | Giving tree and new tree view (`the-giving-tree`, `new-tree-view`): referral tree up to 5 levels, string-built JSON, only last event; `Do... | Build | Tested | slice C: /giving-tree (027); the-giving-tree dropped |

Legacy analysis: `Doc/Migration/Donor/Inventory/F_phase4_donor_events_recheck.md` (22 routes, 19 procedures, 26 defects, 14 questions). Two findings correct earlier notes:
- `IsShow` 1 means show: the phase 2 note (D inventory, defect 23) had it the other way round.
- The admin "Event Details" (menu 205) and the donor "Events" (menu 306) share the path `/events`. Today a donor gets the admin list, which answers 403.

### 1.1 Decisions (2026-11-17)

**Owner (2026-11-17):**
- **A share link joins automatically, like the legacy.** Opening a share link and signing in or signing up makes the person an accepted, subscribed member (role Donor) of the event's organisation. The legacy did this only for new users; turning existing users away was a defect, so they join too. The referral is recorded either way.

**Defaults (skill section 5: follow the legacy; fix defects and security holes; Q-numbers are those of the analysis, section 5):**
- **Share link (Q1).** An opaque random token (32 bytes, Base64Url), created only by an authenticated call, stored as its SHA-256 hash. The table records:
  - the sharer, the event and the organisation;
  - the channel (legacy codes: 1 Facebook, 2 Twitter, 3 Email, 4 Group);
  - the recipient for an e-mail share, and the creation date.

  The link is `/share/{token}`, with no ids in it. It stops working when the event is deleted or no longer fund-raising, or when the sharer's membership ends. This replaces the legacy deterministic AES with a passphrase in the source (defects 1 to 3) and the anonymous encrypt service.
- **Opening a link (Q2).** The anonymous page shows only the event name and the organisation name, with Sign In and Sign Up. After sign-in, one authenticated Accept call:
  - writes the referral;
  - joins the organisation (owner decision above);
  - opens the event details.
- **Referral tree (Q3).** The legacy `Donor.EventShareTreeView` is kept with its 69 rows: one row per event and receiver (the first referral wins), written by Accept. Level = the sharer's level in the same event + 1 (2 for a root sharer, as the legacy). Trees are read in SQL, set-based, up to 5 levels.
- **Social sharing (Q4), as the legacy.** The API creates a token for channel 1 or 2, and the browser opens the Facebook sharer or Twitter intent page. Nothing else is recorded, and no provider API is used. Social and e-mail sharing are offered only when the event allows global sharing, as the legacy; group sharing always.
- **E-mail sharing (Q5).** 1 to 10 distinct addresses and 1 to 100 characters of content, checked on the server; one token per address. **Mail is off:** the service logs "would send" (count and user id only) and answers a catalogue message.
- **Event Settings (Q6).** Both switches are built on the legacy `Donor.EventFundRaisingStatus`: Show Raised Amount, and Event Survey or Default Survey (stored now, used by phase 5). A missing row means Show.
- **Donor event list (Q7).**
  - Which events: the fund-raising, not-deleted events of the caller's accepted, subscribed memberships, grouped by organisation.
  - Filter: Planning and Active by default, Completed by filter, Suspended never.
  - Paged and searched on the server.
  - Card actions: View, Donate (to phase 3's `/donation`, when `CanPay`), Interested (phase 3 `Wishlist/Add`), Share.
- **Upcoming events (Q8).** Fund-raising, not-deleted events of the token's organisation that start after today and are Planning or Active; Goal and Raised counted by the one rule (`fn_OrganizationDonation`).
- **Admin event list (Q9).** The phase 2 `/events` list gains Raised (the one counting rule), Donor Count, In Kind Gifts and Posted On.
- **Trees (Q10).**
  - Invited Tree (Donor, menu path from the legacy): the referral tree of the events the caller shared or received.
  - Giving Tree (Admin, `/giving-tree`): an event's referral forest, with each donor's counted amount and the event total.
  - `the-giving-tree` is dropped (dead menu; it never counted online donations).
- **Group sharing (Q11), as the legacy.**
  - One share per event and group; the description is optional, up to 500 characters.
  - The caller must be a joined member of the group.
  - The event must be fund-raising, of the caller's organisation and of the group's organisation.
  - The "Shared Events" tab of Group Details lists them.
- **Event details (Q12):**
  - Posted By and the dates;
  - the status names fixed (defect 15);
  - Goal, and Raised with its percentage when shown;
  - No of Donors Donated;
  - the real Invited By, Group and Date;
  - Donate, Interested, and View from My Wishlist.
- **Event images for donors (Q13).** A donor image read limited to the events the caller may see; the share landing page shows no image.
- **Invite Donors (Q14).** The legacy `event-share` prototype becomes an Admin action on an event row: a list of e-mail addresses -> the e-mail share of Q5, with the Admin as sharer.
- **`/events` path clash.** One route renders by role: the Admin gets the admin list (205) and the Donor gets the event cards (306). The menu stays as the legacy.
- **Dropped:**
  - `the-giving-tree` and `get-donation-treeview`;
  - the diagnostic `exceptionhandle`;
  - the anonymous `checkexists-donor` call (commented out in the legacy);
  - the legacy `EMS.AutoEventCompleted` write inside a read (the phase 2 shown-status rule already shows past events as Completed).
- **Moved:**
  - the post-donation survey, to phase 5;
  - the dashboard event invitations and admin upcoming events, to phase 7.

## 2. Design

### 2.1 Database (`Source/Database/Optionccom_ed/`, continuing at 024)

| Script | Objects |
|---|---|
| `024_Donor_EventShare.sql` | **New table:** `Donor.EventShareLink` (TokenHash binary(32) unique, EventId, OrgId, SharedBy, Channel, RecipientEmail, CreatedOn).<br>**Indexes on the legacy tables:**<br>- `Donor.EventShareTreeView`: a filtered unique index on (EventId, SharedTo); an index on (EventId, SharedBy);<br>- `Donor.EventsSharedViaGroup`: a unique index on (EventId, GroupId);<br>- `Donor.EventFundRaisingStatus`: a unique index on (OrgId, EventId), after checking for duplicates.<br>**`Donor.usp_EventShare_Manage`:**<br>1 create a token (social, e-mail, group: rule checks);<br>2 resolve a token (anonymous: the event and organisation names only);<br>3 accept (referral row + membership join + the event id);<br>4 the group picker of an event;<br>5 share to groups (typed list);<br>6 the shared events of a group. |
| `025_Donor_EventDonor.sql` | **`Donor.usp_EventDonor_Manage`:**<br>1 donor event list (Q7, paged);<br>2 event details (Q12);<br>3 donor image check (Q13);<br>4 upcoming events (Q8, paged);<br>5 settings list (paged);<br>6 save settings (typed list). |
| `026_Donor_EventTree.sql` | **`Donor.usp_EventTree_Manage`:**<br>1 Invited Tree events of the caller;<br>2 Invited Tree (up to 5 levels);<br>3 Giving Tree event picker;<br>4 Giving Tree (forest, amounts, total).<br>**Phase 2 admin list:** `CREATE OR ALTER` of `Donor.usp_Event_Manage` adds the Q9 columns to its list ActionId. Every other ActionId stays unchanged. |

Every list is paged, sorted and searched in SQL, with the total in the same call. The plan is checked with `SET STATISTICS IO` on real rows.

### 2.2 Backend (`Source/Backend/src/Services/Donor`)

| Controller | Role | Actions |
|---|---|---|
| `EventShareController` | Donor (Admin for Invite Donors); `Resolve` anonymous | `CreateLink` (social), `ShareByEmail`, `GetGroups`, `ShareToGroups`, `GetGroupSharedEvents`, `Resolve` (anonymous, rate-limited like sign-in), `Accept` |
| `EventDonorController` | Donor | `GetEvents`, `GetEventDetails`, `GetImage` |
| `EventSettingController` | Admin | `GetUpcoming`, `GetSettings`, `SaveSettings` |
| `EventTreeController` | Donor (Invited) / Admin (Giving) | `GetInvitedEvents`, `GetInvitedTree`, `GetGivingTreeEvents`, `GetGivingTree` |
| `EventController` (existing) | Admin | list with the Q9 columns |

The token, the user, the organisation and the scope come from `UserContextData`. Messages go in the catalogue, in Title Case. Tests mirror the source folders.

### 2.3 Frontend (`Source/Frontend/donor`)

| Path | Page |
|---|---|
| `/events` (205 Admin, 306 Donor) | The Admin list (phase 2, with the new columns and an Invite Donors action) **or** the Donor event cards (by role): filter, search, cards with View, Donate, Interested and Share (social, e-mail and group dialog) |
| `/event-details` (state `{ eventId }`) | Event details for donors (Admin read only) |
| `/share/:token` (public) | Share landing: the event name and organisation name, Sign In and Sign Up; after sign-in, Accept, then the event details |
| `/upcoming-events`, `/event-settings` (Admin) | Upcoming Events; Event Settings (two switches per event, Save) |
| `/invited-tree` (Donor), `/giving-tree` (Admin) | Tree views (event picker, up to 5 levels) |
| `/group-details` (existing) | a Shared Events tab |
| `/wishlist` (existing) | a View link to the event details |

Menu rows: the legacy seeded paths are reused; any missing row is added in `024` and recorded.

### 2.4 Slices

| Slice | Contents |
|---|---|
| A | `025` + the donor event list, event details, images, `/events` by role, Upcoming, Event Settings, the admin list columns (Q9) |
| B | `024` + share links (social, e-mail, group), `/share/:token` and Accept with the auto join, the Group Details Shared Events tab, Invite Donors |
| C | `026` + the Invited Tree and Giving Tree |

Each slice: scripts applied twice, build 0 / 0, tests, `e2e-phase4.ps1` (in `Source/Tests/E2E/Donor/phase-4-donor-events/`) growing per slice, `npm run check` in `donor`.

## 3. Work breakdown

- [x] Design written (2026-11-17); waiting for the owner's GO

- [x] Design written and confirmed by the owner ("Phase 4 GO", 2026-11-17)
- [x] Database: `024` to `027` applied twice, exit 0 each (numbered in build order: 024 EventDonor, 025 EventList, 026 EventShare, 027 EventTree; design 2.1 had 024 share, 025 donor, 026 tree); plan check on real rows (`SET STATISTICS IO`, LOG.md); the 100,000-row seed open as for phases 1 to 3
- [x] Backend, tests, build 0 / 0 (Donor API tests 826, Application 498; whole solution passes)
- [ ] End to end: `e2e-phase4.ps1` direct on an own instance 28 / 28 Pass; regressions phase 3 37 / 37, phase 2 77 / 77, phase 1 91 / 91; through the gateway Not Run
- [x] Frontend: the pages of the phase in the `donor` app, `npm run check` exit 0
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `API-CONTRACT.md` done; `TEST.md` and `SUMMARY.md` at the phase close

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

