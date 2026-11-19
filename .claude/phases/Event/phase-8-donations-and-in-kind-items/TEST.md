# Phase 8 - Donations and In-kind Items (Event side) - TEST

State: **Built, pending owner click-through.** Automated evidence is below; the owner's browser click-through is `Not Run`.

## 1. Automated run on the legacy database optionccom_ed (2026-11-17)

Script: `Source/Tests/E2E/Event/phase-8-donations-and-in-kind-items/e2e-phase8-ed.ps1`. No scratch-database e2e script exists for phase 8; the cases are written from `PHASE.md` (P8-1 to P8-13), `API-CONTRACT.md`, scripts 117 / 118 and the controllers, services and validators.

**Environment.** Event API (Development) on `optionccom_ed` (script 118 applied twice), transport `curl.exe`, nothing secret printed or written, no DDL, fixture rows removed by the run's own ids and tag. Fixtures: two fictional organisations "E2E Org P8 <tag> A/B", fictional staff accounts, nine events, and rows inserted by SQL where the API cannot make the state (25 donations, 25 gifts of one item, 199 items). No file is created (phase 8 has no upload).

| Run | Cases | Pass | Fail | N/A | Note |
|---|---|---|---|---|---|
| Direct and through a second gateway (earlier 2026-11-17) | 80 | 77 | 1 | 2 | the 1 Fail was validation before the right (a Deny account sending an invalid body got 400, not 403) |
| Direct, fresh build, tag 196054 (2026-11-17) | 80 | 78 | 0 | 2 | the ordering is fixed (right checked before validation); gateway not repeated |

**N/A rows (2).** Read Only on Donations and on In-Kind Gifts (AccessRight 2): `optionccom_ed` has Read/Write or Deny only (no `Event.ModuleRight`), so a Read Only account cannot be built. The Deny cases on every endpoint run instead; the verb and feature rules are covered by the controller unit tests and `Security/SecurityTests.cs`.

## 2. Unit tests

178 new tests with the phase: Event API 74, Event Application 104. Release build 0 errors, 0 warnings. (Counts of the whole solution: Event API 1,450 and Event Application 1,080 on 2026-11-17 after the phase 6 fix.)

## 3. Database hand tests and plan checks (scratch database, script 117)

Every ActionId of `usp_Donation_Manage` (5) and `usp_InKindItem_Manage` (11) hand-tested; plan check at 100,001 donations and 100,003 gifts (figures in the script header). Script 118 applied twice to `optionccom_ed`. Script 117 is **not** on `optionccom_parish`.

## 4. Owner click-through (Not Run)

Run in the `event` app (`npm run dev`, port 5185) with an organiser account. Status of every row: **Not Run**.

| # | Page | Steps | Expected |
|---|---|---|---|
| 1 | Donations | Open `/donations`, pick an event | The total, then a paged table (Name, Date, Payment Type, Amount) |
| 2 | Donations | Search by donor name; sort by name, amount, date | The list is searched and sorted on the server, the total stays the event's total |
| 3 | Donations | Add Donation (name, payment type, amount, date) | Toast titled with the page name and "Saved Successfully."; the row and the total update |
| 4 | Donations | Enter a future date, or an amount of 0 | The API's message is shown unchanged; nothing is saved |
| 5 | Donations | Edit a donation, then Delete with confirm | "Updated Successfully." / "Deleted Successfully." |
| 6 | In-Kind Gifts | Open `/in-kind-gifts`, pick an event | The item table with Required, Received and status |
| 7 | In-Kind Gifts | Add Item; add the same name in another letter case | The first is saved; the duplicate is refused with the API's message |
| 8 | In-Kind Gifts | Edit an item; Deactivate, then Activate | Status changes; an inactive item takes no new gift |
| 9 | In-Kind Gifts | View Gifts: add, edit and delete a gift (a future date is refused) | The gifts list is paged; Received on the item table follows |
| 10 | In-Kind Gifts | Delete an item that has gifts | Refused (use Deactivate); an item with no gifts is deleted |
| 11 | Both | Mark the event Completed, then try any change | Refused with the Completed message |
| 12 | Both | Turn the module switch off in the event settings | The page and the API refuse writes (-9) |
| 13 | Both | Sign in as a user with no right on the page | The menu entry is absent; a direct call answers 403 |

## 5. Open

Owner click-through (section 4), decisions P8-1 to P8-13 (D1 to D3), script 117 on `optionccom_parish`, the gateway re-run, `SUMMARY.md`.
