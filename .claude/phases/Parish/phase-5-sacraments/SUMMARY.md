# Phase 5 - summary (written 2026-11-12, phase in `Testing`)

## Result

The sacramental registers are built and tested through the API and the database, directly and through the gateway: Baptism (step A), Holy Eucharist and Confirmation (step B), Matrimony (step C), Anointing of the Sick and Bereavement and Funerals (step D), each with its form, member picker and (except anointing, which had none) printable certificate, and the Excel imports of baptism, eucharist, confirmation and matrimony (step E). The `parish` app has the six register modules and `modules/sacrament-import`; the owner's browser click-through (`TEST.md` UI-1 to UI-9) is open, so the phase is `Testing`, not `Closed`. Item 5.16 (register requests) moves to phase 6 and 5.18 is dropped (P33).

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 5 | 076 (`CK_ParishCodeCounter_CodeKind` 1..9, `Parish.Baptism`, `usp_Baptism_Manage` 1 to 7, `usp_SacramentMember_Get`), 077 (`Parish.Eucharist`, `Parish.Confirmation`, their `_Manage` 1 to 7, the baptism rule -96 and the baptism delete rule -95), 078 (`Parish.Matrimony`, `usp_Matrimony_Manage` 1 to 7, -95 extended), 079 (`Parish.AnointingOfTheSick`, `Parish.Funeral`, `usp_AnointingOfTheSick_Manage` 1 to 6, `usp_Funeral_Manage` 1 to 7), 080 (`Parish.SacramentImportRow`, `Parish.SacramentImportRowType`, `usp_SacramentImport_Manage` 1 to 5, `CK_ImportBatch_Kind` 1..6); each applied twice |
| Tables | 7 and 1 table type | Baptism, Eucharist, Confirmation, Matrimony, AnointingOfTheSick, Funeral, SacramentImportRow; SacramentImportRowType |
| Procedures | 8 | the ones listed above |
| Endpoints | 77 | `Baptism`, `Eucharist`, `Confirmation`, `Matrimony`, `Funeral` 9 each, `Anointing` 8, `BaptismImport`, `EucharistImport`, `ConfirmationImport`, `MatrimonyImport` 6 each (Parish action names 180, was 103; Platform count 206) |
| Backend tests | 827 new | Parish API 1,615 (was 1,071), Parish Application 804 (was 521); solution 4,898 |
| End-to-end cases | 57 | `e2e-phase5-baptism.ps1` 12, `e2e-phase5-eucharist-confirmation.ps1` 12, `e2e-phase5-matrimony.ps1` 12, `e2e-phase5-anointing-funeral.ps1` 11, `e2e-phase5-imports.ps1` 10; every script passes direct and through the gateway |
| Frontend | 7 modules, 27 routes | `modules/baptism`, `eucharist`, `confirmation`, `matrimony`, `funeral` (list, add, edit, certificate each), `anointing` (list, add, edit), `sacrament-import` (four routes, one page); the shared `PrintableDocument`, `toImageDataUrl` and the `.print-area` rule in the six apps (step A); `placeholder/routes.tsx` 49 paths left |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passed, 4,898 tests.
- `sqlcmd -C -I -b` on 076 to 080: exit 0 twice each; the row checks 59 PASS in total; the static checks find nothing.
- Volume: every register list on 100,000 rolled-back entries (page 1 3 + 373 reads, prefix searches below 1 s with the first compile); an import of 2,000 rows staged in 579 ms and confirmed in 406 ms.
- `npm run check` in `parish`: pass (19 files, 79 tests, build).
- Secret scan of the 249 new or changed files of the working tree: nothing found.

## Differences from the plan

- One staging table and one procedure for the four imports (`Parish.SacramentImportRow`, `usp_SacramentImport_Manage` with a kind) instead of one staging table per register; one service with a definition per register behind four thin controllers that keep the feature rights.
- The anointing register has no certificate (the legacy had none) and its controller is `Anointing` (the plan said `AnointingOfTheSick`).
- Matrimony allows several entries per member (one per marriage date) because P31 lists no one-entry rule for it (README question 13 asks the owner to confirm).
- The funeral keeps the previous states of the member and the account on its row, so a delete or a move restores exactly what it changed (the plan said "restored").
- The legacy family names of matrimony and the "Buried with the rites of" parish select are not kept.

## Legacy defects and holes not reproduced

Anonymous controllers and certificate actions; reads and deletes by bare ids of any parish; codes from row counts (duplicates after a delete, the funeral number appended twice, matrimony with the member prefix, the eucharist setting read from parish 7); the operator-precedence leak of deleted and other-parish rows; lists sorted on formatted date strings; middle names lost on a matrimony edit; the anointing Parish/Hospital field never saved; the funeral deactivating the member on every save and never restoring; the funeral edit that could overwrite the name with another person's; a date written into a place column; PDFs in a public folder with a shared signature image; import staging per parish without a parish filter, cursors and the step kept in `dbo.ImportSettings`.

## Not done / deferred

- Register requests and their approval (5.16): phase 6 (P33).
- The sacramental reports (features 79 to 83): phase 13 (P33).
- The link of the free-text sacrament summary of the member profile to the registers (P16): the registers do not write `Parish.MemberSacrament`.

## Open items

1. The owner's browser click-through, `TEST.md` UI-1 to UI-9.
2. To confirm: a confirmation needs a baptism only (not a eucharist), the baptism rule on an update only when the member changes, matrimony one entry per member and date (README question 13), the anointing without a certificate.
3. Carried from earlier phases: the committed development connection string in the Parish and Diocese `appsettings.Development.json`, the OpenXML reader of the imports, the brand theme files missing in three apps.

## Next phase

Phase 6: requests (including the register requests of 5.16), new registrations, the public registration and notifications.
