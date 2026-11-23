# Phase 4 - Donor Events - summary

## Result

**State: Closed (2026-11-18).** Built and tested; the owner waived the 100,000-row plan check (`TEST.md` DB-5), as for phases 0 to 3. Items are `Tested`; `Verified` stays with the owner.

## What exists (counts)

| Area | What was built |
|---|---|
| Database | 4 scripts in `Source/Database/Optionccom_ed/` (`024` to `027`), listed below |
| Backend | 4 new controllers and 1 extended, listed below |
| Tests | Donor API 694 -> 826, Donor Application 455 -> 498; `e2e-phase4.ps1` 28 cases |
| Frontend (`donor`) | `/events` by role (the Admin list with new columns and Invite Donors, or the donor cards with View / Donate / Interested / Share); `/event-details`; `/share/:token` (public); `/upcoming-events`, `/event-settings`, `/invited-tree`, `/giving-tree`; the Shared Events tab in Group Details; a View link in My Wishlist; event images on Make Donation. New modules `share` and `trees` |

**Scripts:**
- `024_Donor_EventDonor`: donor events, details, images, upcoming events, settings.
- `025_Donor_EventList`: the admin list columns (`CREATE OR ALTER` of `usp_Event_Manage`; `013` is untouched).
- `026_Donor_EventShare`: `Donor.EventShareLink`, the share, resolve and accept actions, group sharing.
- `027_Donor_EventTree`: the invited and giving trees, set-based, up to 5 levels.

**Controllers:**
- New: `EventDonor`, `EventSetting`, `EventShare` (its `Resolve` is anonymous), `EventTree`.
- Extended: the `Event` admin list.

## Commands and results

See `TEST.md`. The coordinator re-ran:
- the build: 0 warnings, 0 errors;
- every test: all pass;
- e2e directly: phase 4 28/28, phase 3 37/37, phase 2 77/77, phase 1 91/91;
- e2e through the gateway: phase 4 28/28, phase 3 33/37 (4 Not Run), phase 2 77/77, phase 1 91/91, phase 0 52/52;
- `npm run check`: OK;
- the headless-Chrome pass: 6/6.

## Decisions (`PHASE.md` 1.1)

- **Owner:** a share link joins the organisation automatically, as the legacy did, and now for existing users too.
- **Defaults:**
  - opaque tokens stored as a hash;
  - social sharing through the provider pages;
  - e-mail sharing of 1 to 10 addresses, with mail off;
  - group sharing as the legacy;
  - both Event Settings switches (the survey switch takes effect in phase 5);
  - trees in SQL up to 5 levels;
  - the `/events` page by role.
- **Coordinator, after the build:**
  1. Invite Donors (the Admin's e-mail share) works even when the event's global-share switch is off. Global share governs the donor's social and e-mail sharing, and the legacy Admin page had no such check.
  2. A donor whose membership the Admin removed gets 403 from Accept, and the link does not restore the membership: the Admin's removal wins.
  3. Script numbers follow the build order (024 donor events, 025 admin list, 026 share, 027 trees) and stay contiguous.

## Legacy defects fixed or not reproduced

- Share link: a deterministic AES of the ids with a passphrase in the source, and an anonymous encrypt service.
- Existing users turned away by a share link; the referral written only for new users; a level error when the sharer has several rows.
- `/events` shared by the Admin and Donor menus (the donor got the admin list).
- Wrong status names on the event details; the raised amount hidden for most events; the `IsShow` meaning read the wrong way round in the phase 2 note.
- Trees built as strings, and only for the last event.
- Ids taken from the browser.
- The write inside a read (`EMS.AutoEventCompleted`).
- The cross-database join (`optionccom.dbo.Organization_BASE`).

## Not done or deferred

- **Mail sending** (e-mail sharing and Invite Donors log "would send").
- **The 100,000-row check** (DB-5): waived by the owner.
- **The owner's browser acceptance** (`Verified`).

## Open items

- **`Resolve` has no rate limit.** The Donor service has no rate limiter. The 256-bit token makes guessing impractical. A rate limiter is new shared work, for the phase 8 security review.
- **The Shared Events tab** lists the events shared to every group the donor has joined, as the legacy grid did.
- **Four Donor test fake files from phases 2 and 3** (Donation and Pledge fakes) still use `inheritdoc`, against the standard. They are for the phase 8 review.
- **The dev organisation has no events,** so the donor cards were seen only in their empty state in the browser.

## Next phase

Phase 5, Feedback and Donor Surveys. It uses the Event Survey / Default Survey switch stored here.
