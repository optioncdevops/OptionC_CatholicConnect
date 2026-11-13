# Phase 5 - Event Participant Portal and Orders

State: Not Started | Depends on: 4 | Scope: participant sign-up and sign-in, ticket picker, registration, booking and payment record, orders, my events, notifications | Items: 32 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-A.17 | View orders / booking (`view-orders`, client grid, get-orders). | Build | Analyzed |  |
| E-A.36 | Public registration landing: banner, speakers, sponsors, gallery, ticket picker with live discounts (`registration`). | Build | Analyzed |  |
| E-A.37 | Registration summary with participant questions per ticket (`registration-summary`). | Build | Analyzed |  |
| E-A.38 | Registration confirmation, payment modal, payment-return handler (`registration-confirmation`). | Build | Analyzed |  |
| E-A.39 | Participant sign-in (`participant-login`). | Build | Analyzed |  |
| E-A.40 | Participant sign-up with e-mail OTP (`user-registration`). | Build | Analyzed |  |
| E-A.41 | Find more events (`find-more-events`). | Build | Analyzed |  |
| E-A.42 | View my events and registrations, Zoom join (`View-My-Events`). | Build | Analyzed |  |
| E-A.43 | Edit my registration details (`edit-my-details`). | Build | Analyzed |  |
| E-A.44 | Participant change password (`participant-change-password`). | Build | Analyzed |  |
| E-A.45 | Participant notifications (`view-notifications`). | Build | Analyzed |  |
| E-A.72 | `save-Ticket-Booking` (admin booking, no caller). | Build | Analyzed | Admin booking, no caller: decide in phase |
| E-A.73 | `get-registration-Questions`. | Build | Analyzed |  |
| E-A.74 | `get-registration-Questionsforupdate`. | Build | Analyzed |  |
| E-A.75 | `update-Paticipant-details`. | Build | Analyzed |  |
| E-A.76 | `save-participantregistration-details` (anonymous, creates booking). | Build | Analyzed |  |
| E-A.77 | `get-my-events` (anonymous). | Build | Analyzed |  |
| E-A.78 | `get-my-events-by-id`. | Build | Analyzed |  |
| E-A.86 | `get-orders` (no authorization). | Build | Analyzed |  |
| E-A.100 | `get-notifications` (no authorization). | Build | Analyzed |  |
| E-A.101 | `get-all-notifications` (no authorization). | Build | Analyzed |  |
| E-A.102 | `emsmake-notification-read` (no authorization). | Build | Analyzed |  |
| E-A.103 | `check-login` participant login and JWT (anonymous). | Build | Analyzed |  |
| E-A.104 | `participant-update-password` (anonymous). | Build | Analyzed |  |
| E-A.105 | `save-participant-registration` (anonymous). | Build | Analyzed |  |
| E-A.106 | `verify-email` OTP mail (anonymous). | Build | Analyzed |  |
| E-A.107 | `verify-otp` (anonymous). | Build | Analyzed |  |
| E-A.108 | `confirmation-email` (anonymous). | Build | Analyzed |  |
| E-A.109 | `participate-payment` payment record + gateway token + ConfirmBooking. | Build | Analyzed |  |
| E-A.113 | Participant registration end to end (paid and free). | Build | Analyzed |  |
| E-A.115 | Ticket sale rules and discount calculation. | Build | Analyzed |  |
| E-A.116 | Payment flow with gateway redirect and return handler. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase5.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

