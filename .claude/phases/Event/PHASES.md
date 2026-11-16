# Event migration - phases

Source: legacy EcoSystem (`D:\Catholic soft\Backend\EcoSystem`: `Areas/EMS` and the `EMS_*` API in `ECOSystem.API`). Volunteer (VMS) excluded.
Target: service `Event` (`Source/Backend/src/Services/Event`, port 5085, gateway `/event`), app `event` (`Source/Frontend/event`, port 5185), schema `Event` and shared `dbo` objects in `Source/Database/2.Script`, database `optionccom_parish`.
Rules: `.claude/skills/legacy-migration/SKILL.md` (read first). Analysis, decisions and the item checklist: `Doc/Migration/Event/` (`README.md` decisions EV1 to EV14, `MAPPING.md` 274 items, `Inventory/`).
**The Event phases are numbered 0 to 11 on their own; the Donor service has its own list, numbered from 0** (`.claude/phases/Donor/PHASES.md`). The two services depend on each other in three places, written in the "Depends on" column and in "Build order across both services" below.

## Status board

Updated: 2026-11-13. The state words are the ones of the skill (section 3.1). "Closed" means every gate of skill section 6 holds. "Items" count the build rows of the phase in `MAPPING.md` (dropped, deferred and merged rows are counted separately there).

| Phase | Name | Items (MAPPING) | Depends on | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|---|
| 0 | Foundation: staff sign-in with JWT, session, role switch, menu from rights, server-side permission check, `ParishId` scope, change password, EMS access info, layout and menu of the app (E-A.5, E-B.146, E-B.151 to E-B.155) | 7 | scripts 001 to 076 | **Testing**: scripts 077 to 079 applied twice to a scratch LocalDB database (not yet to `optionccom_parish`), 4 endpoints, 29 service + 32 API unit tests, `e2e-phase0.ps1` 36 / 36 direct and 36 / 36 through the gateway; the `event` app signs in through the Event API and shows the API menu (every entry is "Coming Soon" until its phase); open: scripts on `optionccom_parish`, owner click-through (`TEST.md`) | 2026-11-13 | - | [phase-0-foundation](phase-0-foundation) |
| 1 | Support Data: the 10 lookups - location, category, event type, status, offer type, payment type, task category, ticket type, country, state - list, add, edit, delete, duplicate rules, seeded defaults (E-B.100 to E-B.139) | 40 | 0 | Not Started (next) | - | - | [phase-1-support-data](phase-1-support-data) |
| 2 | Event Core: events create / edit / view / list (tabs, search, paging) / delete / status lifecycle, greetings, cover image and logo upload, event settings (feature toggles), organisation profile; creates `dbo.Event` (E-A.2 to E-A.4, E-A.10, E-A.11, E-A.49 to E-A.58, E-A.114, E-B.78 to E-B.82, E-B.142, E-B.147, E-B.148) | 22 | 1 | Not Started | - | - | [phase-2-event-core](phase-2-event-core) |
| 3 | Content: speakers (logo, public list), sponsors (amount or in-kind, public list), photo gallery (upload, public view, delete) (E-B.1 to E-B.16, E-B.83 to E-B.87) | 18 | 2 | Not Started | - | - | [phase-3-content](phase-3-content) |
| 4 | Ticketing and Registration Setup: tickets with barcodes, discounts and price preview, registration form builder, registration settings, marketing and invitations (mail off) (E-A.13, E-A.15, E-A.20, E-A.22 to E-A.24, E-A.62 to E-A.71, E-A.87 to E-A.90, E-A.110 to E-A.112, E-B.149, E-B.150) | 24 | 1, 2 | Not Started | - | - | [phase-4-ticketing-and-registration-setup](phase-4-ticketing-and-registration-setup) |
| 5 | Participant Portal and Orders: sign-up (e-mail verification), sign-in, password, public landing, ticket picker with live discounts, registration summary and confirmation, booking and payment record (gateway behind the interface), orders list, my events, edit details, notifications, find events (E-A.17, E-A.36 to E-A.45, E-A.72 to E-A.78, E-A.86, E-A.100 to E-A.109, E-A.113, E-A.115, E-A.116) | 32 | 4 | Not Started | - | - | [phase-5-participant-portal-and-orders](phase-5-participant-portal-and-orders) |
| 6 | Attendees, Check-in and Badges: attendees list and manage, check-in (scan and manual), add and view, Excel import and template export, badge templates, custom badges, dynamic badge generation and print (E-A.25 to E-A.35, E-A.79 to E-A.85, E-A.91 to E-A.99, E-A.117) | 28 | 5 | Not Started | - | - | [phase-6-attendees-check-in-and-badges](phase-6-attendees-check-in-and-badges) |
| 7 | Operations: budgets with expenses and attachments, checklist, contact directory, live streaming (link-only) (E-B.17 to E-B.18, E-B.22 to E-B.32, E-B.36 to E-B.45, E-B.47 to E-B.52, E-B.68 to E-B.77) | 39 | 2 | Not Started | - | - | [phase-7-operations](phase-7-operations) |
| 8 | Donations and In-kind Items (Event side): the donations and in-kind items an event organiser records and sees (E-B.53, E-B.56, E-B.58 to E-B.67). Uses the donor and donation tables created by **Donor phase 2** | 12 | 2, **Donor 2** | Not Started | - | - | [phase-8-donations-and-in-kind-items](phase-8-donations-and-in-kind-items) |
| 9 | Surveys and Feedback (Event side): the **shared survey engine** (answers by option id; used by Donor phase 5), event and default surveys, builder, post-event evaluation and feedback (E-A.8, E-A.9, E-A.59 to E-A.61, E-B.88 to E-B.99) | 17 | 2 | Not Started | - | - | [phase-9-surveys-and-feedback](phase-9-surveys-and-feedback) |
| 10 | Dashboard and Calendar: event dashboard and event calendar (E-A.1, E-A.6, E-B.140, E-B.141, E-B.143, E-B.144, E-B.157) | 7 | 2 to 9 | Not Started | - | - | [phase-10-dashboard-and-calendar](phase-10-dashboard-and-calendar) |
| 11 | Parity Review and Close-out: coverage check of every Event row of `MAPPING.md`, security list, re-run of every Event end-to-end script, owner click-through collection, final notes | - | all Event phases | Not Started | - | - | [phase-11-parity-review-and-close-out](phase-11-parity-review-and-close-out) |

Deferred rows (in `MAPPING.md`): the payment provider rows are Donor's (`Donor/PHASES.md`). Dropped: the mock, stub, dead and demo rows are listed in `MAPPING.md`.

## Where the Event service needs the Donor service (and the reverse)

| Event phase | Needs | Why |
|---|---|---|
| 8 Donations and In-kind Items | Donor phase 2 | the donation, donor and category tables are created by Donor; the Event side adds its own screens on the same data |
| 9 Surveys and Feedback | - | Event builds the survey engine; Donor phase 5 reuses it |
| Donor phase 0 | Event phase 2 | the donor app reads events |

## Build order across both services

1. Event phases 0 to 7 (the Event service without donations, surveys and dashboard).
2. Donor phases 0 to 2 (needs the event record of Event phase 2; phase 2 creates the donation tables).
3. Event phases 8 and 9.
4. Donor phases 3 to 6 (phase 5 needs Event phase 9).
5. Event phase 10 and Donor phase 7 (dashboards read everything).
6. Event phase 11 and Donor phase 8 (close-outs).

## How the order inside Event was decided

1. Sign-in, scope and menu come first (nothing else can be guarded without them).
2. Lookups, then events: every page hangs on an event, and an event form needs the lookups.
3. Content, ticketing, participants, attendees: each needs the one before (ticket -> registration -> booking -> attendee -> badge).
4. Operations (budget, checklist, contacts, live stream) depend only on events.
5. Donations need the Donor tables; surveys need events; dashboards read everything, so they come last.

## Where work stands (2026-11-13) and how to resume

- **Inventories:** four inventories read (E-A 117, E-B 157, D-A 48, D-B 40 items); `MAPPING.md` has a row for every item; decisions EV1 (parish tenant), EV2 (own tokens) and EV6 (payment deferred) confirmed by the owner on 2026-11-13.
- **Phase 0** is built and tested through the API directly and through the gateway, on a scratch database only. The scripts are not on `optionccom_parish`; the owner's browser click-through is open.
- **Nothing is committed to git**; all work is in the working tree (together with uncommitted work of other sessions: do not revert it).
- No API, gateway or dev server of this work should be left running; stop the listeners on 5085 and 5080 before a build.
- Running behind the gateway: the Development gateway settings proxy to `https://localhost:5085`, so start the Event API on its `https` profile, or start the gateway with `ASPNETCORE_ENVIRONMENT=Staging` (http upstreams) and the API on its `http` profile.

### Next steps, in order

1. Verify before trusting (skill section 13): `dotnet build CatholicConnect.slnx --no-incremental` (0 / 0), `dotnet test CatholicConnect.slnx --no-build`, `phase-0-foundation/e2e-phase0.ps1` direct and with `-BaseUrl http://localhost:5080/event`.
2. Close phase 0: apply scripts 077 to 079 to `optionccom_parish` (twice, `sqlcmd -C -I -b`), re-run `e2e-phase0.ps1` there (including case E0-15), the owner's click-through.
3. Phase 1 (Support Data, `MAPPING.md` rows E-B.100 to E-B.139): write `phase-1-support-data/PHASE.md` first (scripts from number **080**), then build the ten lookups with the first paged list procedure (carries the volume check). Not started: waiting for the owner.
4. Close-out of each phase: the owner's browser click-through, confirmation of the defaults in `Doc/Migration/Event/README.md`, then `Closed` only when the gates of the skill (section 6) hold.

## Plan changes

| Date | Change | Reason |
|---|---|---|
| 2026-11-13 | Plan created from the four inventories (362 items) as one global list 0 to 16. | Owner request. |
| 2026-11-13 | Split into one list per service, each numbered from 0 like Parish: Event phases 0 to 11 (this file), Donor phases 0 to 8 (`Donor/PHASES.md`). Old 10, 13, 15, 16 became Event 8, 9, 10, 11; the Phase column of both `MAPPING.md` files was renumbered. Phase 0 is unchanged. | Owner request: each service has its own phases like Parish. |

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Every new object goes into `optionccom_parish` through a numbered script in `Source/Database/2.Script` (next free number: **080**), applied twice and checked with `sqlcmd -C -I -b`; objects common to both services in `dbo`, the rest in `Event` (rule 0.25).
- No secret in any file; no legacy data copied; the legacy ids from the browser are never trusted.
- Backend: `dotnet build CatholicConnect.slnx --no-incremental` 0 errors and 0 warnings, `dotnet test` all pass. Frontend: `npm run check` in `event`; a shared file changes in all six apps and stays byte-identical (rule F-15).
- Architecture notes in both places and `Doc/` in the same change (CLAUDE.md "Working agreements"); progress report to the owner at each phase close.

## Open items (owner decisions and known gaps)

1. Owner questions 1 to 4 of `Doc/Migration/Event/README.md` section 3 (tenant and identity, payment gateway, legacy database copy, receipts and revert): EV1, EV2 and the payment deferral (EV6) are answered; the rest are defaults until confirmed.
2. The legacy procedure bodies are not available: every rule that lived only in SQL is re-specified per phase and confirmed by the owner.
3. The legacy EcoSystem folder is outside this repository (`D:\Catholic soft`): it was read only.
4. Phase 0: the scripts are applied to a local scratch database only (`optionccom_parish` is not reachable from the session); the owner's click-through of the sign-in, menu, role switch and "Coming Soon" pages is `Not Run`.
5. Forgot / reset password by mail needs SMTP values (mail is off); deferred like Parish and Diocese.
6. Sign-in has no lockout or rate limit (as in the other portals); decide the policy before go-live.
7. The owner confirms the split of the shared areas: donations (tables built by Donor phase 2, Event screens in Event phase 8) and surveys (engine built by Event phase 9, reused by Donor phase 5).

