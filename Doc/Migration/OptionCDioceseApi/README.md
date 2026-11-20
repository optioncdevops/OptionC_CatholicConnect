# OptionC Diocese API -> Diocese portal

Second legacy source of the Diocese service (owner decision 2026-11-18), replacing the OptionCSIS Diocese Portal analysed earlier the same day (`Doc/Migration/DiocesePortalSIS/`, superseded). Since 2026-11-19 the new portal uses the legacy API's functionality directly: its pages call the legacy endpoints through the Diocese API, which checks the user and adds a legacy token (plan 03). No legacy data is copied and nothing is synchronised.

| | |
|---|---|
| Legacy API | `D:\Project\OptionC_React_SRC\BackEnd\OptionCMicroservice\OptionC.Diocese\OptionC.Diocese.csproj` (.NET 10; services in `OptionCService\OptionC.DioceseService`, repositories in `OptionCInfrastructure\OptionC.DioceseInfrastructure`; React app `FrontEnd\diocese`) |
| Legacy database | `optionccom` (shared with the OptionCSIS school system) |
| New system | service `Diocese` (`LegacyDioceseController`, route `/diocese/api/v1/Legacy/{Controller}/{Action}`) and app `diocese`; the Parish half in service `Parish` and app `parish` |
| Approach | the browser calls the Diocese API; it checks our token, an allow-list of 91 legacy endpoints (13 legacy controllers, 2026-11-19), the menu right and the diocese link (the columns `LegacyDioceseId` and `LegacyUserId` of the user's own `dbo.Diocese` row, entered by the Acutis super admin on the Acutis Diocese form, section "School System Link"; security is per diocese: every account of a linked diocese reaches the school pages its menu rights allow; owner decision O15), signs a short-lived legacy token with the legacy key (user-secrets `LegacyDioceseApi:SigningKey`) and forwards the call unchanged. No synonyms, no cross-database SQL, no triggers |
| Phase control | Diocese: `.claude/phases/Diocese/phase-11-optionc-diocese-api/`; Parish: phase 14 in `.claude/phases/Parish/PHASES.md` |

## Documents

| File | Content | State |
|---|---|---|
| [01-legacy-endpoints-and-features.md](01-legacy-endpoints-and-features.md) | The legacy API: 26 features in 12 modules with their functionality, and the catalogue of its 155 endpoints (route, parameters, use, stored procedures) | Written 2026-11-18 (standalone reference) |
| [02-gap-analysis.md](02-gap-analysis.md) | draft of the earlier sync idea: legacy features against the Diocese service, field and id mapping | **Superseded** by 03 (2026-11-19); kept as background |
| [Inventory/C_catholic_schools.md](Inventory/C_catholic_schools.md) | Legacy analysis of the Catholic Schools pages: the six endpoints, their answers, procedures, diocese restriction and the old screens | Written 2026-11-19 |
| [Inventory/D_directory_groups_dashboard.md](Inventory/D_directory_groups_dashboard.md), [E](Inventory/E_filelibrary_training_support.md), [F](Inventory/F_notifications_datarequests.md), [G](Inventory/G_scholarship.md), [H](Inventory/H_school_reports.md) | Legacy analyses of the other pages: U.S. Diocese Directory, School Groups and the dashboard (D); File Library, Training, Support (E); Notifications and Data Requests (F); Scholarship (G); School Reports (H); with the endpoints that did not limit ids to the diocese | Written 2026-11-19 |
| [03-implementation-plan.md](03-implementation-plan.md) | Owner decisions O1 to O15, how a call reaches the legacy API, where each legacy feature goes, the Diocese and Parish menus, parish member rights, the steps | Written 2026-11-19; steps D11-A, D11-B and D11-H Tested 2026-11-19, D11-C, D11-D, D11-E and D11-G Migrated 2026-11-19, D11-F Deferred (O11); the legacy diocese-scope fixes (O13) done on the legacy development copy, to be merged and deployed by the legacy team; the diocese link moved from the settings to `dbo.Diocese` (O15, script 152) Tested 2026-11-19 |

## Earlier decisions

From the superseded analysis: S2 (built the repository's way: Dapper, procedures, no Entity Framework) still holds. **Replaced on 2026-11-19:** S3 (legacy extra fields added to the new features) by O2 (the new pages stay as they are; the legacy API is used only for what the new portal lacks); S4 (Scholarship deferred) by the owner's "bring all the functionality" (Scholarships is step D11-F; the owner left it out again later that day, O11); S1 (sync) by the direct use of the legacy API. Q-M2 and Q-A2 concern features the new portal keeps (parish codes, sign-in to a school) and are not affected yet.
