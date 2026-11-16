# Donor migration - phases

Source: legacy EcoSystem (`D:\Catholic soft\Backend\EcoSystem`: `Areas/DonorManagement` and the `DMS_*` API in `ECOSystem.API`). Volunteer (VMS) excluded.
Target: service `Donor` (`Source/Backend/src/Services/Donor`, port 5086, gateway `/donor`), app `donor` (`Source/Frontend/donor`, port 5186), schema `Donor` and shared `dbo` objects in `Source/Database/2.Script`, database `optionccom_parish`.
Rules: `.claude/skills/legacy-migration/SKILL.md` (read first). Analysis, decisions and the item checklist: `Doc/Migration/Donor/` (`MAPPING.md` 88 items, `Inventory/`); the decisions EV1 to EV14 are shared with Event: `Doc/Migration/Event/README.md`.
**The Donor phases are numbered 0 to 8 on their own; the Event service has its own list, numbered from 0** (`.claude/phases/Event/PHASES.md`). The two services depend on each other in three places, written in the "Depends on" column and in "Build order across both services" below. Phase folders of this service: `.claude/phases/Donor/phase-{N}-{slug}/` (`PHASE.md`, `LOG.md`, `SUMMARY.md`, `TEST.md`).

## Status board

Updated: 2026-11-13. State words: skill section 3.1. "Closed" means every gate of skill section 6 holds. "Items" count the build rows of the phase in `MAPPING.md` (dropped, deferred and merged rows are counted separately there).

| Phase | Name | Items (MAPPING) | Depends on | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|---|
| 0 | Foundation: donor-app sign-in (staff and donor identities, no browser-side password check, no bypass), roles SuperAdmin / Admin / Donor mapped to parish roles, session and organisation scope, forgot / reset / change password (mail off), menu rights, access filter, link-share protocol, layout and menu of the app (D-A.1, D-A.2, D-A.6, D-A.8 to D-A.11, D-A.13, D-A.14, D-B.31) | 10 | **Event 2** (events), the Event phase 0 pattern | Not Started | - | - | [phase-0-foundation](phase-0-foundation) |
| 1 | Directory: donor list (individual, group), add and profile (39 fields), groups (family, friends), organisations, import wizard (template, validate, batches, duplicates, welcome mail off) and revert, subscription, donor rights, promote / demote (D-A.18 to D-A.20, D-A.34, D-A.35, D-A.39, D-A.40, D-A.44, D-B.29) | 8 | 0 | Not Started | - | - | [phase-1-directory](phase-1-directory) |
| 2 | Donations Core: charitable categories, in-hand donations (cash, gift, cheque), in-kind items and pledges / commitments, donation list with cheque approve / reject, donor's own donations and commitments (D-A.22 to D-A.26, D-A.28, D-A.32). **Creates the donation tables that Event phase 8 also uses** | 7 | 1, Event 2 | Not Started | - | - | [phase-2-donations-core](phase-2-donations-core) |
| 3 | Online Giving and Payments: make donation (5 frequencies, authorised-until, prayer intention, pay-as individual / group / organisation), wishlist, my giving, stop recurring, failed donations, payment model and `IPaymentGateway` (provider deferred: signed callbacks, server-side amounts) (D-A.3, D-A.4, D-A.27, D-A.30, D-A.31, D-A.41, D-B.8, D-B.9) | 8 | 2 | Not Started | - | - | [phase-3-online-giving-and-payments](phase-3-online-giving-and-payments) |
| 4 | Donor Events: event list for donors and admin, upcoming events, event settings (show raised amount, survey switches), explore and share (link, group, e-mail), invitation tree and giving tree (D-A.12, D-A.36, D-A.37, D-B.1 to D-B.4, D-B.6, D-B.7, D-B.26) | 10 | Event 2, 2 | Not Started | - | - | [phase-4-donor-events](phase-4-donor-events) |
| 5 | Feedback and Donor Surveys: donor feedback with admin replies, the donor side of surveys (public participant survey, answers and report, survey settings) on the survey engine built by **Event phase 9** (D-B.10, D-B.11, D-B.13 to D-B.19) | 9 | 0, **Event 9** | Not Started | - | - | [phase-5-feedback-and-donor-surveys](phase-5-feedback-and-donor-surveys) |
| 6 | Reports: donor list, event-based, organisation-based, family and individual donation, failed donation, group, top donor reports with filters, paging and server XLSX export (D-A.21, D-A.33, D-B.21 to D-B.25, D-B.27, D-B.28) | 9 | 2, 3 | Not Started | - | - | [phase-6-reports](phase-6-reports) |
| 7 | Dashboards: donor dashboard and admin dashboard (D-A.15, D-A.16) | 2 | 1 to 6 | Not Started | - | - | [phase-7-dashboards](phase-7-dashboards) |
| 8 | Parity Review and Close-out: coverage check of every Donor row of `MAPPING.md`, security list (D-B.38), re-run of every Donor end-to-end script, owner click-through collection, final notes | - | all Donor phases | Not Started | - | - | [phase-8-parity-review-and-close-out](phase-8-parity-review-and-close-out) |

Deferred rows (in `MAPPING.md`): D-A.7 CHMS SSO, D-A.17 organisation management, D-A.29 and D-B.34 MattMoney provider, D-A.45 receipts and tax statements. Dropped: the mock, stub, dead and demo rows are listed in `MAPPING.md`.

## Where the Donor service needs the Event service (and the reverse)

| Donor phase | Needs | Why |
|---|---|---|
| 0 Foundation | Event phase 2 | the donor app reads events; the Event phase 0 sign-in pattern is copied |
| 2 Donations Core | Event phase 2 | donations are made to events or to charitable categories |
| 4 Donor Events | Event phase 2 | the event list and share links |
| 5 Feedback and Donor Surveys | Event phase 9 | the shared survey engine is built on the Event side |
| (Event phase 8) | this phase 2 | Event's donation screens use the tables created here |

## Build order across both services

1. Event phases 0 to 7 (the Event service without donations, surveys and dashboard).
2. Donor phases 0 to 2 (needs the event record of Event phase 2; phase 2 creates the donation tables).
3. Event phases 8 and 9.
4. Donor phases 3 to 6 (phase 5 needs Event phase 9).
5. Event phase 10 and Donor phase 7 (dashboards read everything).
6. Event phase 11 and Donor phase 8 (close-outs).

## Where work stands (2026-11-13) and how to resume

- **Inventories:** the Donor inventories (D-A 48, D-B 40 items) are read and `Doc/Migration/Donor/MAPPING.md` has a row for every item; no Donor phase is started and nothing is built.
- **The `donor` app and the Donor API are still empty skeletons.** Phase 0 copies the pattern proven in Event phase 0 (`.claude/phases/Event/phase-0-foundation`): controller, service, repository, `JwtTokenGenerator`, feature access filter, scripts for the menu and rights, an end-to-end script, the app wired to the API.
- **Phase 0 starts only after Event phase 2** (the event record exists); Event phases 1 and 2 come first (`Event/PHASES.md`).
- **Nothing is committed to git**; all work is in the working tree (together with other sessions' work: do not revert it).

### Next steps, in order

1. Event phases 1 and 2 (`Event/PHASES.md`).
2. Donor phase 0: write `phase-0-foundation/PHASE.md` first (scripts from the next free number, **080** at the time of writing; check `Source/Database/2.Script`), then build it with the Event phase 0 pattern.
3. Close-out of each phase: the owner's browser click-through, confirmation of the defaults, then `Closed` only when the gates of the skill (section 6) hold.

## Plan changes

| Date | Change | Reason |
|---|---|---|
| 2026-11-13 | Plan created as one global list 0 to 16 with Event. | Owner request. |
| 2026-11-13 | Split into one list per service, each numbered from 0 like Parish: Donor phases 0 to 8 (this file). Old 8 to 16 became 0 to 8; the shared old 10, 13, 15 were split into a Donor phase (2, 5, 7) and an Event phase (8, 9, 10); the Phase column of `MAPPING.md` was renumbered. D-A.3 and D-A.4 (signed payment callbacks) sit in phase 3. | Owner request: each service has its own phases like Parish. |

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Every new object goes into `optionccom_parish` through a numbered script (next free number **080**), applied twice and checked with `sqlcmd -C -I -b`; objects common to both services in `dbo`, the rest in `Donor` (rule 0.25).
- No secret in any file; no legacy data copied; no password check in the browser, no bypass token, no ids taken from the client.
- Backend: build 0 / 0, `dotnet test` all pass. Frontend: `npm run check` in `donor`; a shared file changes in all six apps and stays byte-identical (rule F-15).
- Architecture notes in both places and `Doc/` in the same change.

## Open items (owner decisions and known gaps)

1. The payment provider (MattMoney) is deferred (EV6): phase 3 builds the model and `IPaymentGateway` against a stub; online giving is not real until the owner supplies a provider.
2. Receipts and tax statements (D-A.45) and organisation management (D-A.17) are deferred rows; confirm whether they belong before go-live.
3. The legacy procedure bodies are not available: every rule that lived only in SQL is re-specified per phase and confirmed by the owner.
4. Mail is off (welcome mail of the import, forgot / reset password, share by e-mail): needs SMTP values.
5. The owner confirms the split of the shared areas: donations (tables built by Donor phase 2, Event screens in Event phase 8) and surveys (engine built by Event phase 9, reused by Donor phase 5).

