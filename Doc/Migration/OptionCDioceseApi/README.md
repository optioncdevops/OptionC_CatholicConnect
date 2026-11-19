# OptionC Diocese API -> Diocese service (migration with HTTP sync)

Second legacy source of the Diocese service (owner decision 2026-11-18), replacing the OptionCSIS Diocese Portal analysed earlier the same day (`Doc/Migration/DiocesePortalSIS/`, superseded).

| | |
|---|---|
| Legacy API | `D:\Project\OptionC_React_SRC\BackEnd\OptionCMicroservice\OptionC.Diocese\OptionC.Diocese.csproj` (.NET 10; services in `OptionCService\OptionC.DioceseService`, repositories in `OptionCInfrastructure\OptionC.DioceseInfrastructure`; React app `FrontEnd\diocese`) |
| Legacy database | `optionccom` (shared with the OptionCSIS school system) |
| New system | service `Diocese` and app `diocese`, database `optionccom_parish` |
| Sync approach | the Diocese service calls the legacy API over HTTP to apply a change of a shared record; no synonyms, no cross-database SQL, no triggers |
| Phase control | `.claude/phases/Diocese/phase-11-optionc-diocese-api/` |

## Documents

| File | Content | State |
|---|---|---|
| [01-legacy-endpoints-and-features.md](01-legacy-endpoints-and-features.md) | The legacy API: 26 features in 12 modules with their functionality, and the catalogue of its 155 endpoints (route, parameters, use, stored procedures) | Written 2026-11-18 (standalone reference) |
| [02-gap-analysis.md](02-gap-analysis.md) | draft: legacy features against the Diocese service, field and id mapping | **On hold** until the owner chooses the functionality to implement |
| `03-sync-design.md` | the HTTP sync | Not Started (after the owner's choice) |

## Decisions carried over from the superseded analysis (still valid unless the owner changes them)

S2 (built the repository's way: Dapper, procedures, no Entity Framework), S3 (existing features of the new portal are not changed; legacy extra fields are added to them), S4 (scope: Scholarship deferred, demo login / error log / open-relay message / OptionC staff directory / module rights dropped), Q-M2 (the legacy parish Internal ID is not the new parish Code), Q-A2 (Login to School kept with server checks, expiry and audit). S1 (sync with the legacy system instead of decisions D3 / D4) stands, with HTTP calls as the mechanism.
