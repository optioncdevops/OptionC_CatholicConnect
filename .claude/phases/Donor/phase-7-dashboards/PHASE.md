# Phase 7 - Donor Dashboards

State: Not Started | Depends on: 1 to 6 | Scope: donor dashboard and admin dashboard | Items: 2 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.15 | Donor dashboard: funds given YTD/overall, commitment count, active event count, recent commitments, recent donations, group and event inv... | Build | Analyzed |  |
| D-A.16 | Admin dashboard: upcoming events, top donors, donor counts, event counts, immediate event, exceed donations, donor retention, chart, fund... | Build | Analyzed |  |
| D-A.17 | Super admin dashboard and organisation management (OptionC vs non-OptionC, EVD access dates and flags, MM registration at create, chat-de... | Deferred | Deferred | Super-admin organisation management: owner decision (Diocese/Platform) |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase7.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

