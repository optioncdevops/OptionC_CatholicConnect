# Source/Tests

Test assets that are not xUnit projects. The xUnit tests stay in `Source/Backend/tests/`, mirroring the source folders (backend-api-standards 0.23). The frontend has no tests.

| Folder | Holds | Run |
|---|---|---|
| `E2E/{Service}/phase-N-.../` | PowerShell end-to-end scripts (`e2e-phaseN*.ps1`) of a migration phase, and their fixtures | Against a running API (usually through the gateway) and the development database; each script's header says what it needs and which `TEST.md` case list it proves |
| `Database/{Service}/phase-N-.../` | `db-test-*.sql` (row-level checks of each ActionId) and `db-plan-*.sql` (list plans on 100,000 rolled-back rows) | `sqlcmd -C -I -b -i {file}` against a database the owner named |
| `Performance/` | Load-test plans (JMeter) and their thresholds | Not started; the plan is in `Performance/README.md` |

- They were moved here from `.claude/phases/` on 2026-11-17 (`git mv`, history kept). The phase `TEST.md` and `LOG.md` stay in `.claude/phases/{S}/phase-N-.../` and name the scripts.
- A script finds the repository root with `$PSScriptRoot` and five levels up. Keep the `{Service}/phase-N-...` depth when you add one, or fix the path.
- Test data is fictional, created by the test and removed by the test. A test that was not run is reported as not run.
- Never commit a password, token or connection string in a script here; read them from the environment.

- Parish Virtual Store inventory (2026-11-26): `E2E/Parish/phase-15-virtual-store/e2e-phase15-virtual-store.ps1` (28 / 28), `E2E/Parish/phase-16-inventory/e2e-phase16-inventory.ps1` (27 / 27), `Database/Parish/virtual-store/db-test-578-inventory.sql` (51 checks, rolled back).
- Parish Virtual Store sales, orders and delivery (2026-11-26 and 27): `E2E/Parish/phase-17-store-sales/e2e-phase17-store-sales.ps1` (44 / 44), `phase-18-store-orders/e2e-phase18-store-orders.ps1` (38 / 38), `phase-19-store-delivery/e2e-phase19-store-delivery.ps1` (41 / 41 since 2026-11-27: E19-40 delivery report); `Database/Parish/virtual-store/` `db-test-580-sales.sql`, `db-test-583-orders.sql` (131), `db-test-586-security.sql`, `db-test-588-delivery.sql` (147) and the `db-plan-*.sql` volume checks.
- Parish Virtual Store phase D, online card payment (2026-11-27): `E2E/Parish/phase-20-store-payment/e2e-phase20-store-payment.ps1` (**run 2026-11-27: 49 of 49**, E20-50 export payments on `optionccom_parish`, browser flows not covered by it (a browser check of the main flows was done by hand on 2026-11-27, see `.claude/phases/Parish/virtual-store/TEST.md`): it builds and starts the Parish API itself on a free port with random test secrets in the process environment, plays the provider itself against the Fake gateway, and removes its fictional data), `Database/Parish/virtual-store/db-test-594-payment.sql` (160 cases, rolled back; run when script 594 to 598 were applied, re-run 2026-11-27: 160 Pass, 0 FAIL) and `db-plan-594-payment.sql` (100,000 orders, about 93,000 attempts, rolled back; not re-run on 2026-11-27). xUnit: `Source/Backend/tests/Shared/CatholicConnect.Payments.Tests` and the `StorePayment*` tests of `Parish.API.Tests` and `Parish.Application.Tests` (`.claude/architecture/Parish/tests.md`).
