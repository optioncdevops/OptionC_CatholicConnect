# Phase 4 - Donor Donor Events

State: Not Started | Depends on: 2 (Donor's own events) | Scope: event list for donors and admin, upcoming events, event settings, explore and share, invitation and giving trees | Items: 10 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.12 | Share/invite link protocol (encrypted Sharedthrough/SharedBy/SharedOn/SharedEventId/SharedOrgId/IsDMSAccess) and referral tree (`SaveEven... | Build | Analyzed |  |
| D-A.36 | Event list/share/explore (share via email, group, social; encrypted link; add to wishlist; donate). | Build | Analyzed |  |
| D-A.37 | Invited Tree (event and donor selectors, 5-level tree builder with defects). | Build | Analyzed |  |
| D-B.1 | Event list admin screen (`event-list`): status, start/end filter, 9-column client grid, links to `event-info`; API `GetEventListByAdmin` ... | Build | Analyzed |  |
| D-B.2 | Upcoming events screen (`upcoming-events`): 5-column grid, API `get-upcoming-event-details` -> `Donor.GetUpComingEventDetails`; double-ca... | Build | Analyzed |  |
| D-B.3 | Event settings (`eventsetting`): per-event Show raised amount and Event or Default survey switches, API `GetAllevents` + `SaveEventFundst... | Build | Analyzed |  |
| D-B.4 | Event share/invite page (`event-share`): unfinished prototype, Invite not wired. | Build | Analyzed |  |
| D-B.6 | Event cards and exploring (events.js, explore-event.js): APIs `GetEventInformation`, `GetExploreEventDetails`, `AddWishList`; events are ... | Build | Analyzed |  |
| D-B.7 | Event sharing via groups (`GetGroupsByEvent`, `SaveSharedEventsViaGroup` share one proc) and via e-mail/social (EndUser actions, other sl... | Build | Analyzed |  |
| D-B.26 | Giving tree and new tree view (`the-giving-tree`, `new-tree-view`): referral tree up to 5 levels, string-built JSON, only last event; `Do... | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase4.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

