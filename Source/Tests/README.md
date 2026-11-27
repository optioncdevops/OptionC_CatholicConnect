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
