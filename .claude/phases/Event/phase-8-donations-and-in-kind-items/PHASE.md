# Phase 8 - Event Donations and In-kind Items (Event side)

State: Not Started | Depends on: 2, Donor phase 2 | Scope: donations and in-kind items an organiser records and sees, on the tables created by Donor phase 2 | Items: 12 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-B.53 | MVC page Donations `/view-donation`: grid and add/edit modal (cash, cheque, card). | Build | Analyzed |  |
| E-B.56 | MVC page In Kind Gifts `/add-inkind-item`: item grid, add/edit modal, donor details modal, activate/deactivate. | Build | Analyzed |  |
| E-B.58 | API `get-ems-donation` `[EMS].[DonationsDetails]` 1. | Build | Analyzed |  |
| E-B.59 | API `get-ems-donation-details` 5. | Build | Analyzed |  |
| E-B.60 | API `save-ems-donation` 2 (type field mismatch). | Build | Analyzed |  |
| E-B.61 | API `delete-ems-donation` 3. | Build | Analyzed |  |
| E-B.62 | API `get-event-donation-inkind-items` `[EMS].[DonationInKindItems]` 1. | Build | Analyzed |  |
| E-B.63 | API `get-donation-item-by-id` 5. | Build | Analyzed |  |
| E-B.64 | API `save-donation-item` 2. | Build | Analyzed |  |
| E-B.65 | API `get-donation-inkinddetails-byid` 6 (donor gifts). | Build | Analyzed |  |
| E-B.66 | API `delete-donation-item` 3. | Build | Analyzed |  |
| E-B.67 | API `deactivate-donation-inkind-detailsById` 7. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase8.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

