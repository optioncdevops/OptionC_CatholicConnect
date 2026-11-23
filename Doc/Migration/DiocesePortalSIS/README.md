> **Superseded (2026-11-18).** The owner replaced this source with the OptionC Diocese API (`Doc/Migration/OptionCDioceseApi/`) and chose HTTP calls instead of synonyms. The step-1 build of 04-progress.md (scripts 130 to 134, go-live 003, `LegacySyncWorker`) was removed again the same day: its objects were dropped from the development database and its files deleted. These documents are kept only as background (the legacy database and its business rules are the same).

# OptionCSIS Diocese Portal -> Diocese service (migration with legacy sync)

A second legacy source for the Diocese service, separate from the CHMS Diocese Portal in `Doc/Migration/DiocesePortal/`:

| | |
|---|---|
| Legacy app (read only, retired after cutover) | `D:\Devops_Projects\OptionC_SRC_PATH\Source\OptionCSIS\OptionC.DiocesePortal` (ASP.NET Core 2.2 MVC), part of the OptionCSIS school system |
| Legacy database | `optionccom` (stays in use by the school system) |
| New system | service `Diocese` and app `diocese`, database `optionccom_parish`; both databases are on the same SQL Server instance |
| Brief | the owner's master prompt of 2026-11-18: migrate every feature, write every new-portal change to `optionccom` too (no triggers), show school-system changes, enforce school-granted access |

## Documents (in the order of the master prompt)

| File | Phase | State |
|---|---|---|
| [01-old-portal-inventory.md](01-old-portal-inventory.md) + [Inventory/](Inventory/) | 1 Discovery | Approved at checkpoint 1 (2026-11-18) |
| [02-gap-analysis.md](02-gap-analysis.md) | 2 Gap analysis and entity mapping | Approved at checkpoint 2 (2026-11-18) |
| [03-sync-design.md](03-sync-design.md) | 3 Sync design | Approved at checkpoint 3 (2026-11-18) |
| [04-progress.md](04-progress.md) | 4 Implementation | Step 1 (infrastructure and authentication) built 2026-11-18, waiting for checkpoint 4 |
| `05-test-report.md` | 5 Verification | Not Started |
| `06-cutover.md` | 6 Cutover | Not Started |

The master prompt names `docs/migration/`; this repository keeps migration documents in `Doc/Migration/{Module}/`, so they live here.
