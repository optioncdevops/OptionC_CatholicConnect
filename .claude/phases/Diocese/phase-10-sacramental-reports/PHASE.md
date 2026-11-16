# Phase 10 - Sacramental reports (Blocked)

State: Blocked | Depends on: **Parish phase 5** (sacramental registers: baptism, eucharist, confirmation, matrimony, anointing, funeral) of `.claude/phases/Parish/PHASES.md`, which is Not Started; phase 9 (the report pattern) | Legacy pages: Baptism, Holy Eucharist, Confirmation, Matrimony, Anointing of the Sick, Bereavement and Funeral reports | New objects (planned): read procedures over the Parish registers, 7 endpoints, 6 routes

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 6.1 | `baptism`, `eucharist`, `confirmation`, `marriage`, `anointingofthe-sick`, `bereavement-funerals` -> `Report/GetSupportData`, `GetBaptismReport`, `GetHolyCommunionReport`, `GetConfirmationReport`, `GetMarriageReport`, `GetAnointingoftheSickDetails`, `GetBereavementAndFuneralDetails` | `[Diocese].[Fetch*]`, `[Diocese].[Report_*]` over the Parish registers | `/reports/{sacrament}` -> `Report/*` | 25 to 30 | Blocked |

The legacy thunks `GetAnointingoftheSickDetailsbyDioceseId` and `GetBereavementandFuneralDetailsbyDioceseId` are labels of `Report/GetAnointingoftheSickDetails` and `GetBereavementAndFuneralDetails`, not extra endpoints.

## 2. Design (deferred)

The register tables are created by the Parish service (Parish phase 5). By rule 0.25 a table read by two services is common: the Parish phase must decide whether the registers live in `dbo` or in `Parish`, and the Diocese reports read them without a reference to the Parish project (a view or a read procedure in `dbo`). This decision is taken in the Parish phase 5 design (open question Q10); this phase starts only when the registers exist and are `Tested`. Until then the menu entries stay "Coming Soon" (they are in `PENDING_PATHS`), and the parish delete keeps its mission-parish guard only (the baptism-record guard of the legacy delete comes here).

## 3. Optimisations

Reports filtered and paged in SQL by diocese, vicariate, parish and date range with covering indexes on the register dates; no whole-register load.

## 4. Work breakdown

- [ ] Parish phase 5 closed, registers readable
- [ ] Scripts, backend, frontend, e2e, `TEST.md`, `SUMMARY.md`, notes (as every phase)

## 5. Definition of done

Gates 1 to 8 for item 6.1.
