# Phase 11 - OptionC Diocese API: analysis and HTTP sync

Second legacy source of the Diocese service: the OptionC Diocese API (`D:\Project\OptionC_React_SRC\BackEnd\OptionCMicroservice\OptionC.Diocese`), the .NET 10 / React rewrite of the OptionCSIS Diocese Portal over the same database `optionccom`. Shared records changed in the new portal are applied to the legacy system by **HTTP calls to this API** (owner decision 2026-11-18). Documents: `Doc/Migration/OptionCDioceseApi/`.

State: **Analysing**, waiting for the owner to choose which legacy functionality is implemented (from 01). The earlier step 1 built on database synonyms (OptionCSIS source) was removed on 2026-11-18 (see LOG).

## 1. Scope (items)

| Item | Legacy | New | State |
|---|---|---|---|
| A1 Endpoint and feature inventory | 155 endpoints in 26 controllers (26 features, 12 modules) | `Doc/Migration/OptionCDioceseApi/01-legacy-endpoints-and-features.md` | Analyzed |
| A2 Gap analysis and id mapping | features of the legacy API | `Doc/Migration/OptionCDioceseApi/02-gap-analysis.md` | On hold (owner chooses the functionality first) |
| A3 HTTP sync design | authentication to the legacy API, id mapping, failures, pull of legacy changes (01 section 7, Q1 to Q6) | `03-sync-design.md` | Not Analyzed |
| A4 Build | per feature after the design | | Not Started |

## 2. Design

Q1 to Q6 of the inventory were answered with the proposed defaults (2026-11-18). Nothing is designed or built until the owner chooses the functionality from 01; then the gap analysis (draft 02, questions G1 to G5, above all G1: the legacy creates return no id) and the sync design follow.

## 3. Optimisations

None yet.

## 4. Work breakdown

- [x] Remove the synonym-based step 1 (database objects on development, files, notes)
- [x] Inventory of the legacy API (endpoints, use, procedures, features)
- [ ] Owner chooses the functionality to implement (from 01)
- [ ] Gap analysis and id mapping (draft 02 on hold)
- [ ] HTTP sync design, owner checkpoint
- [ ] Build, tests, notes

## 5. Definition of done

Gates of `.claude/skills/legacy-migration/references/gates.md`. Not closed.
