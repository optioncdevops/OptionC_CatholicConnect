# Donor migration - phases

Source: legacy EcoSystem (`D:\Catholic soft\Backend\EcoSystem`: `Areas/DonorManagement` and the `DMS_*` API in `ECOSystem.API`). Volunteer (VMS) excluded.
Target: service `Donor` (`Source/Backend/src/Services/Donor`, port 5086, gateway `/donor`), app `donor` (`Source/Frontend/donor`, port 5186), schema `Donor` and shared `dbo` objects in `Source/Database/2.Script`, database **`optionccom_ed`** (owner decision 2026-11-14; not `optionccom_parish`).
Legacy database: **`optionccom_catholicsoft`** (the EcoSystem / EDV database), read only (owner 2026-11-14).
Rules: `.claude/skills/legacy-migration/SKILL.md` (read first). Analysis, decisions and the item checklist: `Doc/Migration/Donor/` (`MAPPING.md` 88 items, `Inventory/`); the decisions EV1 to EV14 are shared with Event: `Doc/Migration/Event/README.md`.
**The Donor phases are numbered 0 to 8 on their own; the Event service has its own list, numbered from 0** (`.claude/phases/Event/PHASES.md`). The two services depend on each other in three places, written in the "Depends on" column and in "Build order across both services" below. Phase folders of this service: `.claude/phases/Donor/phase-{N}-{slug}/` (`PHASE.md`, `LOG.md`, `SUMMARY.md`, `TEST.md`).

## Status board

Updated: 2026-11-14. State words: skill section 3.1. "Closed" means every gate of skill section 6 holds. "Items" count the build rows of the phase in `MAPPING.md` (dropped, deferred and merged rows are counted separately there).

| Phase | Name | Items (MAPPING) | Depends on | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|---|
| 0 | Foundation: donor-app sign-in (staff and donor identities, no browser-side password check, no bypass), roles SuperAdmin / Admin / Donor (Donor's own users and organisations), session and organisation scope, forgot / reset / change password (mail off), menu rights, access filter, link-share protocol, layout and menu of the app (D-A.1, D-A.2, D-A.6, D-A.8 to D-A.11, D-A.13, D-A.14, D-B.31) | 10 | - | Not Started | - | - | [phase-0-foundation](phase-0-foundation) |
| 1 | Directory: donor list (individual, group), add and profile (39 fields), groups (family, friends), organisations, import wizard (template, validate, batches, duplicates, welcome mail off) and revert, subscription, donor rights, promote / demote (D-A.18 to D-A.20, D-A.34, D-A.35, D-A.39, D-A.40, D-A.44, D-B.29) | 8 | 0 | Not Started | - | - | [phase-1-directory](phase-1-directory) |
| 2 | Donations Core: **Donor's own events** (create, edit, delete, cover image: the donation target, owner decision 2026-11-14, D-B.5 rebuilt), charitable categories, in-hand donations (cash, gift, cheque), in-kind items and pledges / commitments, donation list with cheque approve / reject, donor's own donations and commitments (D-A.22 to D-A.26, D-A.28, D-A.32, D-B.5) | 8 | 1 | Not Started | - | - | [phase-2-donations-core](phase-2-donations-core) |
| 3 | Online Giving and Payments: make donation (5 frequencies, authorised-until, prayer intention, pay-as individual / group / organisation), wishlist, my giving, stop recurring, failed donations, payment model and `IPaymentGateway` (provider deferred: signed callbacks, server-side amounts) (D-A.3, D-A.4, D-A.27, D-A.30, D-A.31, D-A.41, D-B.8, D-B.9) | 8 | 2 | Not Started | - | - | [phase-3-online-giving-and-payments](phase-3-online-giving-and-payments) |
| 4 | Donor Events (on the events of phase 2): event list for donors and admin, upcoming events, event settings (show raised amount, survey switches), explore and share (link, group, e-mail), invitation tree and giving tree (D-A.12, D-A.36, D-A.37, D-B.1 to D-B.4, D-B.6, D-B.7, D-B.26) | 10 | 2 | Not Started | - | - | [phase-4-donor-events](phase-4-donor-events) |
| 5 | Feedback and Donor Surveys: donor feedback with admin replies, surveys built in Donor itself (event and default surveys, builder, public participant survey, answers by option id and report, survey settings) (D-B.10, D-B.11, D-B.13 to D-B.19) | 9 | 0, 2 | Not Started | - | - | [phase-5-feedback-and-donor-surveys](phase-5-feedback-and-donor-surveys) |
| 6 | Reports: donor list, event-based, organisation-based, family and individual donation, failed donation, group, top donor reports with filters, paging and server XLSX export (D-A.21, D-A.33, D-B.21 to D-B.25, D-B.27, D-B.28) | 9 | 2, 3 | Not Started | - | - | [phase-6-reports](phase-6-reports) |
| 7 | Dashboards: donor dashboard and admin dashboard (D-A.15, D-A.16) | 2 | 1 to 6 | Not Started | - | - | [phase-7-dashboards](phase-7-dashboards) |
| 8 | Parity Review and Close-out: coverage check of every Donor row of `MAPPING.md`, security list (D-B.38), re-run of every Donor end-to-end script, owner click-through collection, final notes | - | all Donor phases | Not Started | - | - | [phase-8-parity-review-and-close-out](phase-8-parity-review-and-close-out) |

Deferred rows (in `MAPPING.md`): D-A.7 CHMS SSO, D-A.17 organisation management, D-A.29 and D-B.34 MattMoney provider, D-A.45 receipts and tax statements. Dropped: the mock, stub, dead and demo rows are listed in `MAPPING.md`.

## Owner decision 2026-11-14: Donor is a separate system

Donor is a system of its own, with no connection to the other Catholic Connect projects (no parish database, no parish users, no shared `dbo` objects of `optionccom_parish`, no dependency on the Event service). Everything Donor needs (its users, its organisations, sign-in, lookups, **its own events**, its own surveys) is its own, in `optionccom_ed`, as in the legacy system (own `dbo.UserDetails` and `dbo.Organizations` in `optionccom_catholicsoft`, tenant `OrgId`). This overrides EV1 and EV2 of `Doc/Migration/Event/README.md` for Donor.

**Scope (owner, 2026-11-14):** the task is to convert the legacy **Donor** area to the new stack, completely. The legacy EcoSystem also has Event and Volunteer: **Volunteer is ignored completely**, and Event is not part of this work. **Users are added in the Donor app itself** (a Donor user administration), not pushed from CHMS, from the OptionC API or from another service as in the legacy system.

**Own events (owner, 2026-11-14):** Donor keeps its own event record (`Donor` schema in `optionccom_ed`), built in phase 2 because donations are made to an event or to a charitable category; phase 4 adds the donor-facing event screens on it. Surveys (phase 5) are built in Donor itself, with answers stored by option id (the legacy positional encoding is a defect). Nothing is read from the Event service; the plan's earlier links to Event phases 2, 8 and 9 are removed.

## Build order

0, 1, 2, then 3 to 6 (3 and 6 need 2; 4 and 5 need the events of 2), then 7 (dashboards read everything), then 8 (close-out). No phase waits on another service.

## Where work stands (2026-11-14) and how to resume

- **Inventories:** the Donor inventories (D-A 48, D-B 40 items) are read and `Doc/Migration/Donor/MAPPING.md` has a row for every item; no Donor phase is started and nothing is built.
- **The `donor` app and the Donor API are still empty skeletons.** The sign-in pattern to copy is the one on `master`: Parish phase 0 (`.claude/phases/Parish/phase-0-foundation`: controller, service, repository, `JwtTokenGenerator`, feature access filter, scripts for the menu and rights, an end-to-end script, the app wired to the API), adapted to Donor's own users and organisations. (The Event phase 0 code that the earlier plan named is not on `master`.)
- **Branch:** `dev_donor`, created from `master` on 2026-11-14.

### Next steps, in order

1. Settle open item 6 (the script folder and numbering for `optionccom_ed`) and get read-only access to `optionccom_catholicsoft`.
2. Donor phase 0: write `phase-0-foundation/PHASE.md` first (design of users, organisations, roles, sign-in), then build it.
3. Close-out of each phase: the owner's browser click-through, confirmation of the defaults, then `Closed` only when the gates of the skill (section 6) hold.

## Plan changes

| Date | Change | Reason |
|---|---|---|
| 2026-11-13 | Plan created as one global list 0 to 16 with Event. | Owner request. |
| 2026-11-13 | Split into one list per service, each numbered from 0 like Parish: Donor phases 0 to 8 (this file). Old 8 to 16 became 0 to 8; the shared old 10, 13, 15 were split into a Donor phase (2, 5, 7) and an Event phase (8, 9, 10); the Phase column of `MAPPING.md` was renumbered. D-A.3 and D-A.4 (signed payment callbacks) sit in phase 3. | Owner request: each service has its own phases like Parish. |
| 2026-11-14 | Database changed from `optionccom_parish` to `optionccom_ed`; legacy database named `optionccom_catholicsoft`; open item 6 added. | Owner decision. |
| 2026-11-14 | Donor is a separate system: own users and organisations, no link to other projects, one link to Event (users). EV1 and EV2 no longer apply to Donor; open item 7 added. | Owner decision. |
| 2026-11-14 | Scope: convert Donor only, Volunteer ignored, users added in the Donor app itself (own user administration). | Owner decision. |
| 2026-11-14 | Own events in Donor: D-B.5 (event editor) rebuilt in phase 2 (8 items); phase 4 and 5 on Donor's own events and surveys; every dependency on Event phases removed; the cross-service table and build order replaced by a Donor-only order; phase 0 copies the Parish phase 0 pattern. | Owner decision. |

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Every new Donor object goes into **`optionccom_ed`** through a numbered script (numbering and folder for this database: open item 6), applied twice and checked with `sqlcmd -C -I -b`; objects common to both services in `dbo`, the rest in `Donor` (rule 0.25).
- No secret in any file; no legacy data copied; no password check in the browser, no bypass token, no ids taken from the client.
- Backend: build 0 / 0, `dotnet test` all pass. Frontend: `npm run check` in `donor`; a shared file changes in all six apps and stays byte-identical (rule F-15).
- Architecture notes in both places and `Doc/` in the same change.

## Open items (owner decisions and known gaps)

1. The payment provider (MattMoney) is deferred (EV6): phase 3 builds the model and `IPaymentGateway` against a stub; online giving is not real until the owner supplies a provider.
2. Receipts and tax statements (D-A.45) and organisation management (D-A.17) are deferred rows; confirm whether they belong before go-live.
3. The legacy procedure bodies are not in the legacy source code, but the legacy database is now named: `optionccom_catholicsoft` (owner 2026-11-14). Read it read-only (`OBJECT_DEFINITION`, `sys.columns`) to settle the rules that lived only in SQL; the server and a read-only login are still to be supplied. Until then every such rule is re-specified per phase and confirmed by the owner.
4. Mail is off (welcome mail of the import, forgot / reset password, share by e-mail): needs SMTP values.
5. ~~The split of the shared areas with Event~~ settled 2026-11-14: Donor owns its events, donations and surveys; nothing is shared with Event.
6. **Own database `optionccom_ed` (owner 2026-11-14): Donor has nothing to do with `optionccom_parish`.** Every object Donor uses, including its `dbo` objects (accounts, countries and states, the password key, events), is created in `optionccom_ed`; nothing is read from `optionccom_parish`. Donor has its own users and organisations (see "Owner decision 2026-11-14" above). Still open: the script folder and number sequence for `optionccom_ed`. Settle before phase 0 is designed.
7. **Users:** users are added in Donor itself (owner 2026-11-14), so Donor needs its own user administration (staff and donors); which phase builds it (0 or 1) is set when phase 0 is designed.

