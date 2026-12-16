# Phase 5: Pledges, gifts in kind, wishlist

Branch: MattMoney `feature/donor-to-mattmoney`. Behaviour follows the Donor service where MM has no rule.

## Scope

| # | Item | What |
|---|---|---|
| P1 | Pledges / commitments | A donor pledges an amount to an event or category with a due date; gifts (one-time, recurring, in-hand) count against it; the pledge shows fulfilled, partly fulfilled or overdue; admin list (server paged). |
| P2 | Gifts in kind | Against the phase 2 event item lines: a donor offers items (quantity), the admin accepts, marks received or declines; quantities never exceed what the event still needs (checked under a lock). Admin can record an in-kind gift in hand. |
| P3 | Wishlist | The org publishes wished items (name, quantity, picture, optional event); donors commit to items; the remaining quantity is kept right under concurrency. |

## Safety rules

- Quantities and remaining amounts are decided in SQL under a lock; a second commit for the last unit loses cleanly.
- Org, role and ownership checked on the server.
- Pictures: MM's existing upload rules (type, size, stored outside the web root).

## Status

**Separation (2026-12-16):** no change needed here. All objects are in the `Donor` schema, and the script was re-applied in the run order, clean.

Built on 2026-12-16 in `OpionCMattMoney` (branch `feature/donor-to-mattmoney`, not committed).

- **Database:** `database/2026-12-16_Donor_Pledges_InKind.sql` (guarded, re-runnable, level 120). It adds the tables `Donor.Pledge`, `Donor.InKindGift`, `Donor.WishlistItem` and `Donor.WishlistCommitment`, the function `Donor.fn_PledgeGiven` (reads `Donor.Donation`, statuses 2 and 5), and 17 `Donor.usp_*` procedures. It was applied to dev twice; the second run was clean (34 batches). A rolled-back verification of every return code left no data.
- **P1 pledges:** donor create and cancel, My Pledges, and an admin list (paged, filtered, with totals) and cancel. Status (pending, partly fulfilled, fulfilled, overdue, cancelled) is worked out in SQL from one-time, recurring and in-hand gifts made since the pledge. A donor has one unfulfilled pledge per target and at most 50 active.
- **P2 gifts in kind:** donors offer against phase 2 event item lines. The admin accepts, marks received (partly is allowed; the rest is released), declines with a reason, or records a gift in hand. Quantities are capped by what the event still needs; this is decided under an `UPDLOCK, HOLDLOCK` lock on the item row.
- **P3 wishlist:** the org publishes items (name, description, quantity, picture under the event image rule, optional event); donors commit, cancel and see their commitments, and the admin marks commitments received or released. The remaining quantity is decided under the item row lock. An item's quantity is never lowered below what is committed, and an item cannot be deleted while commitments are open.
- **API:** `DonorPledge`, `DonorInKind` and `DonorWishlist` controllers (church only, Donor access checks) with validators. Menu entries for donors (My Pledges, My Item Offers, Wishlist) and for the donor admin (Pledges, In-Kind Gifts, Wishlist).
- **Frontend:** donor pages for My Pledges, Add Pledge, Offer Items (from the event page), My Item Offers, Wishlist and My Commitments. Admin pages for Pledges, In-Kind Gifts, Record In-Kind Gift, Wishlist, the item editor and Commitments.
- **Tests:** 95 xUnit tests in AdminService (access, every outcome, last unit under concurrency, validators, controllers) and 9 menu tests in AcutisService.
- **Open:**
  - The phase 2 event editor can lower an item's required quantity below what is committed; the remaining quantity then shows 0 and new offers are refused.
  - No live two-connection concurrency test was run, because dev has no role 5 donors.
  - The wishlist editor finds its item by paging the list.
  - The admin event pickers list the first 100 events.
