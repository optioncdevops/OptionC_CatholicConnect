# Virtual Store - summary (state Testing)

Built: inventory ledger (A), physical sales, returns and reports (B), member shopping with reserve-and-collect orders (C). Scripts 578 to 587; next free 588. 59 endpoints in phases A to C (17 + 21 + 21); feature rights 118 to 124.

## Open items (owner decisions, recorded, not changed)

1. The office free-text order notes and cancel reason are shown to the member.
2. Read Only on Store Orders (123) can open an order (member phone and e-mail) and export orders.
3. A Release vs Complete Order deadlock is possible; it self-recovers.
4. `Params.StoreOrder` grouping and one procedure per feature are proposed accepted deviations.
5. `1.GoLiveScript` lists no store tables.
6. Settled 2026-11-26: the staff dashboard strip and the item details banner follow the Ordering Enabled setting (reserve and collect vs in person only).
7. Phase D (online payment, provider decision) and phase E (delivery) not started.
8. Nothing is committed; commit the store files apart from the other in-flight Parish changes.

## Phase E (delivery), 2026-11-27

Built: scripts 588 to 593, `StoreDeliveryController` (right 125), the Delivery tab, Pickup or Delivery in the cart. State Testing. Next free script 594.

Open items for the owner: a Packed delivery order expires like a pickup order; Return To Parish with a non-damaged item over 99,999 stock is stuck; zone answers carry no currency; the delivery detail shows no cancel reason; the Return To Parish dialog has no autoFocus (needs a shared `FormCheckboxGroup` change in six apps); `Params` names repeated per controller should move to `Params.Common`; the unsaved-changes guard is missing module-wide; `db-test-485-virtual-store.sql` fails (pre-existing); the browser check of the delivery screens; phase D still waits for the payment provider.
