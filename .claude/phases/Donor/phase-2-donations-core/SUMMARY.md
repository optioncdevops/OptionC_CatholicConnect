# Phase 2 - Donor Donations Core - summary

## Result

**State: Closed (2026-11-16).** Two gates were waived by the owner, as for phases 0 and 1:
- the 100,000-row plan check;
- the six-app shared-file gate. Donor-only shared additions: `utilities/money.ts` (`formatMoney`) and `components/ui/LinkButton.tsx`.

The click-through was delegated and run as a headless-Chrome pass (`TEST.md`). Items are `Tested`; `Verified` stays with the owner.

## What exists (counts)

| Area | What was built |
|---|---|
| Database | Scripts `013` to `017` in `Source/Database/Optionccom_ed/`, applied twice: own events (`Donor.Event`, `Donor.EventItem`, `Donor.EventImage`, legacy events and items copied once with the same ids), categories, in-hand, donation lists and cheques, pledges |
| Backend | 6 controllers: Event, Category, InHand, Donation, Pledge (Admin) and Commitment (Donor) |
| Tests | Donor API 542, Donor Application 362; `e2e-phase2.ps1` 77 cases, direct and through the gateway |
| Frontend (`donor`) | Modules `events`, `categories`, `donations` (Donation Details, In Hand, single donor), `pledges`, `commitments`; group donations dialog in Donor Details |

## Decisions

All owner decisions and "follow the legacy" decisions are in `PHASE.md` 1.1. The main ones:
- New event tables are copied from the legacy rows with the same ids.
- Legacy events have no images.
- Donors created from the in-hand form get no password.
- An Active event past its end date is shown as Completed.
- Only Submitted cheques can be approved or rejected, and a reject needs a reason.
- A partial receipt leaves the rest of the pledge open.
- Quantity 0 removes a pledge.
- A money pledge is soft-deleted, never erased.

## Open after closing

- **Owner acceptance in the browser** (`Verified`).
- **Moved to phase 3:**
  - the Subscription "Paid" amount, with the Donate link on the same card;
  - the money-pledge edit (Make Donation).
- **Legacy data facts left as they are:**
  - only 44 of the 664 online donations have status 3 (counted); 395 have status 7;
  - organisation 1030, which is missing from `dbo.Organizations`, holds 15 of the 16 open pledges;
  - 6 open pledges point at deleted items;
  - some copied events exceed the new form limits, so they need valid values when edited.
- **Frontend tidy-ups:** small time helpers repeated in the `events` and `commitments` modules.
