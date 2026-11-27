# Virtual Store - test plan and results (phase C, 2026-11-26)

Database `optionccom_parish` on the shared development server (connection string from the Parish API user-secrets; password only through `SQLCMDPASSWORD`).

| Check | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| xUnit: store tests incl. `StoreCommerceAccessTests` (173) | pass; unrelated known failures: `NewsAccessTests` (1) and 4 `Core.Tests` `CommonAppExtensionTests` (pre-existing) |
| `npm run check` in `parish` | pass |
| `db-test-583-orders.sql` | 131 / 131 |
| `db-test-586-security.sql` | 21 / 21 (rolled back) |
| `db-plan-583-orders.sql` | plans checked on the volume of the script |
| `e2e-phase18-store-orders.ps1` | 38 / 38 (phases 15, 16, 17 also pass) |
| Browser, member and office flows | passed after three fixes (see `LOG.md`) |

Not run: `My Returns`, the Cancel Order and Extend Hold dialogs in the browser; the print Back and member panel fixes were not re-checked in the browser; no gateway run of the e2e; the owner's own click-through.

## Phase E, delivery (2026-11-27)

| Check | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| `dotnet test` | Parish API 5701 of 5702 (known `NewsAccessTests`), Parish Application all pass, Core 267 of 271 (known 4) |
| `npm run check` in `parish` | pass |
| `db-test-588-delivery.sql` | 147 Pass, 0 FAIL (plus printed MUST checks, read by eye) |
| `db-plan-588-delivery.sql` | 100,000 orders: queue and filters 31 to 93 ms; expiry job batch of 1000 about 0.7 s (unchanged logic) |
| `db-test-583-orders.sql` / `db-test-586-security.sql` | 131 / 22 |
| `e2e-phase19-store-delivery.ps1` | 40 / 40 (phases 15 to 18: 28, 27, 44, 38) |

Known: `db-test-485-virtual-store.sql` fails in `usp_StoreCatalog_Manage` (temp-table column mismatch; reported as pre-existing, not investigated). Not run: the Delivery tab, the cart delivery section and the delivery dialogs in a browser; a gateway run; the two races of script 593 need two connections (checked through their effects only). E19-38 only checks the 409.
