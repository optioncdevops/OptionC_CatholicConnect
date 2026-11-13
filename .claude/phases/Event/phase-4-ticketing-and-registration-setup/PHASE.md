# Phase 4 - Event Ticketing and Registration Setup

State: Not Started | Depends on: 1, 2 | Scope: tickets, discounts, registration form builder and settings, marketing and invitations | Items: 24 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-A.13 | Registration settings (`registration-settings`, enable, window, max count). | Build | Analyzed |  |
| E-A.15 | Create registration form wizard: tickets + registration questions + greetings (`create-registration-form`). | Build | Analyzed |  |
| E-A.20 | View discounts with add/edit modal (`view-discounts`). | Build | Analyzed |  |
| E-A.22 | Marketing: share link, Facebook, Twitter (`marketing`). | Build | Analyzed |  |
| E-A.23 | Send invitations (`send-invitation`, mail + history). | Build | Analyzed |  |
| E-A.24 | Public sharing landing (`sharing`, invitation link target). | Build | Analyzed |  |
| E-A.62 | `get-ticketing-details` (anonymous). | Build | Analyzed |  |
| E-A.63 | `applyDiscountDetail` price/discount preview (anonymous). | Build | Analyzed |  |
| E-A.64 | `get-tickets` tickets, discounts, registration flag (anonymous). | Build | Analyzed |  |
| E-A.65 | `save-ticket` with barcode generation. | Build | Analyzed |  |
| E-A.66 | `delete-ticket`. | Build | Analyzed |  |
| E-A.67 | `get-ticketing-by-id`. | Build | Analyzed |  |
| E-A.69 | `save-custom-question` (POST). | Build | Analyzed |  |
| E-A.70 | `get-custom-question`. | Build | Analyzed |  |
| E-A.71 | `Delete-custom-question`. | Build | Analyzed |  |
| E-A.87 | `get-discounts-details`. | Build | Analyzed |  |
| E-A.88 | `get-discounts-details-by-id`. | Build | Analyzed |  |
| E-A.89 | `save-discounts`. | Build | Analyzed |  |
| E-A.90 | `delete-discounts`. | Build | Analyzed |  |
| E-A.110 | `mail-sent-invitations`. | Build | Analyzed |  |
| E-A.111 | `save-send-invitations`. | Build | Analyzed |  |
| E-A.112 | `get-send-invitations-details`. | Build | Analyzed |  |
| E-B.149 | API `save-registration-settings` `EMS.SaveRegistrationSettings` 2 (consumer is part A). | Build | Analyzed |  |
| E-B.150 | API `get-registration-settings` 1. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase4.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

