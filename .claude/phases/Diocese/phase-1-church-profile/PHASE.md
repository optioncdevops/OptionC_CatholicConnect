# Phase 1 - Church profile 1: Diocese details and Vicariates

State: Testing (built 2026-11-09; API and database proven end to end; the owner's browser click-through is open) | Depends on: phase 0 | Legacy pages: Diocese Details, Vicariate list, Add / Edit Vicariate | Objects: scripts 010, 011, 015 (applied), 9 endpoints (3 Diocese + 6 Vicariate), pages `/diocese`, `/vicariates`, `/add-vicariate`, `/edit-vicariate`

This file records what exists (read from `MAPPING.md` and the architecture notes on 2026-11-13).

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| 2.1 | Diocese Details `/diocese-details` -> `Diocese/GetDioceseDetailPageData`, `GetDioceseDetailsById`, `UpdateDioceseDetailAsync` | `[Diocese].[GetDioceseSupportData]`, `[Diocese].[GetDiocesesDetailsById]`, `[dbo].[UpdateDiocese]` | `/diocese` -> `Diocese/GetDiocese`, `GetDioceseOptions`, `UpdateDiocese`; `Diocese.usp_Diocese_GetProfile`, `usp_Diocese_GetOptions`, `usp_Diocese_UpdateProfile` (feature 8) | Tested |
| 2.4 | Vicariate list `/vicariate-details` -> `Vicariates/GetvicariateProfiles`, `DeleteVicariateProfile` | `[Diocese].[GetvicariatesProfile]`, `[DeletevicariatesProfile]` | `/vicariates` -> `Vicariate/GetVicariates` (paged), `DeleteVicariate`; `Diocese.usp_Vicariate_Manage` 5, 3 (feature 9) | Tested |
| 2.5 | Add / Edit Vicariate `/add-vicariate-profile[/:id]` -> `GetVicariateprofilebyIdAsync`, `SaveVicariate`, `Parish/GetParsihSupportData` | `[Diocese].[SaveVicariateDetails]`, `[GetParishSupportDetails]` | `/add-vicariate`, `/edit-vicariate` -> `GetVicariate`, `GetVicariateOptions`, `SaveVicariate`, `UpdateVicariate`; `usp_Vicariate_Manage` 4, 6, 1, 2 | Tested |

The vicariate's parish grid (2.6) belongs to phase 2 (it needs the parish API) and the vicariate import (2.7) to phase 2.

## 2. Design (as built)

- `dbo.Vicariate` (shared), code from a per-diocese counter (no reuse after delete), `IsAutoCode` of `Diocese.DioceseSetting`; delete refused (409) while active parishes or mission parishes use the vicariate (legacy checked only in the UI).
- Legacy defects fixed: the start date was never saved (the establishment date was); hidden address fields overwritten; the prefix was cut to 3 characters; the vicar-forane check had `DioceseId = 1` hard-coded (import, phase 2); `DioceseCategory` and `IsDioceseClosed` were reset on every save.
- Not reproduced: the EDV organisation side effect of the diocese update (D4).

## 3. Optimisations

Server-side paging, sorting and searching in SQL (legacy loaded the whole list), the vicariate list plan checked on 100,000 rolled-back rows (2026-11-09).

## 4. Work breakdown

- [x] Database: scripts 010, 011, 015 applied twice; plan check
- [x] Backend and unit tests
- [x] Frontend pages (built to the layout of 2026-11-09, **not** to the current standards: see phase 2 item 2.0)
- [x] End to end (by hand, 2026-11-09)
- [ ] `TEST.md` and `SUMMARY.md`, a scripted `e2e-phase1.ps1`
- [ ] Owner's browser click-through

## 5. Definition of done

Gates 1 to 8 of the skill. Open for `Closed`: gate 4 (the app alignment of phase 2 item 2.0), gate 5 (a recorded script), gate 7 (`SUMMARY.md`), the owner's click-through.
