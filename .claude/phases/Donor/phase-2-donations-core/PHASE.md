# Phase 2 - Donor Donations Core

State: Not Started | Depends on: 1 | Scope: Donor's own events (D-B.5 rebuilt), charitable categories, in-hand donations, in-kind items and pledges, donation list, cheque approve and reject | Items: 8 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.22 | Donation List (online, gift, cheque, history), filters by event status/donor type/group/event/date, cheque approve/reject with reason. | Build | Analyzed |  |
| D-A.23 | In-hand donation entry (cash, gift, cheque; existing or new donor; event or charitable-organisation category; in-kind items with estimate... | Build | Analyzed |  |
| D-A.24 | Pledges admin: commitments list, pledge status per gift, confirmation of received quantity and estimate (`GetCommittmentsForConfirmation`... | Build | Analyzed |  |
| D-A.25 | Charitable organisation donation categories (list incl. deleted, add, edit, delete, duplicate-name rule). | Build | Analyzed |  |
| D-A.26 | Single donor donations view. | Build | Analyzed |  |
| D-A.28 | In-kind commitment (pledge) by donor: per-gift quantity and date, individual or group. | Build | Analyzed |  |
| D-A.32 | My Commitments: list, delete in-kind or money pledge, edit amount detail load. | Build | Analyzed |  |
| D-B.5 | Legacy event add/edit/delete/image upload (`event-add`, `SaveEventDetails`, `DeleteEventDetails`, `UploadFiles`): view missing, hard-code... | Build | Analyzed | Rebuilt as Donor's own events (owner 2026-11-14); the legacy editor was dead, so its fields are re-specified from its procedures and the event screens that read them |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase2.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

