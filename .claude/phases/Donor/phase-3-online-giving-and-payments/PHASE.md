# Phase 3 - Donor Online Giving and Payments

State: Not Started | Depends on: 2 | Scope: make donation, wishlist, my giving, recurring, failed donations, payment model and IPaymentGateway (provider deferred) | Items: 8 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.3 | Payment return handled by `Make_Donation` GET query string; `UpdatePaymentInfo` trusted. Need signed gateway callback and server-side ver... | Build | Analyzed |  |
| D-A.4 | `api/UpdatePaymentStatus` and `api/MattMoneySettings` anonymous POST endpoints (ACH settlement and MM org settings). Need signed webhook ... | Build | Analyzed |  |
| D-A.27 | Make Donation: online money donation with 5 frequencies (immediate, scheduled, weekly with days, monthly with day, annual), authorised-un... | Build | Analyzed |  |
| D-A.29 | MattMoney integration: access-token redirect, return handler, auto-payment per wishlist item, failed-transaction recording, ACH status ca... | Deferred | Deferred | MattMoney gateway: interface built, provider integration deferred |
| D-A.30 | Wishlist (add, remove, edit amount, pay selected, payment summary) and Add-to-Cart mock. | Build | Analyzed |  |
| D-A.31 | My Giving: donations, active/inactive recurring, in-hand, filters (online yes/no, type cash/gift/check/CC/eCheck, status processing/funde... | Build | Analyzed |  |
| D-A.41 | Wishlist payment parsing defects (comma/dollar delimited query, float money, mismatched param names, synchronous MM loop). | Build | Analyzed |  |
| D-B.8 | Event donation API: `get-event-info`, `get-donation-info`, `save-donation-details` (frequencies 1 to 5, schedule rules, gateway token), `... | Build | Analyzed |  |
| D-B.9 | In-kind commitments API `save-committment` -> `Donor.SaveCommittments` (CSV lists, donor from DonatedDonorId). | Build | Analyzed |  |
| D-B.33 | File upload folders: Donor/EventImages, EcoSystem/Survey/{org}, EcoSystem/DefaultSurvey, EMSCoverImage, NonOptionCOrganizationLogo; no va... | Merged | Merged | File folders: ApplicationFilePath per service |
| D-B.34 | Payment gateway Matt Money (MM/ACH/Fuze): MMAccessToken and MMAutoPayment REST calls, local settings procs, public callback endpoints `ap... | Deferred | Deferred | MattMoney integration |

**Carried in from phase 2 (2026-11-16):** the Subscription card's "Paid" amount (legacy `Donor.GetDonorOrganizationDetails` ActionId 1: paid online organisation donations + in-hand cash + approved cheques + gift estimates of the organisation), next to the card's Donate link; and the money-pledge edit (My Commitments Edit -> Make Donation with `TransactionId`).

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase3.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

