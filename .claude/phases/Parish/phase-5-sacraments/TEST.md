# Phase 5 - test plan and results

## 1. Scope and environment

- Items 5.1 to 5.15 and 5.17 of `PHASE.md` (the six registers, their member picker, the five certificates and the four imports); 5.16 (register requests) is deferred to phase 6 (P33) and 5.18 (old request views) dropped.
- Database `optionccom_parish` on the development server; the connection string from the Parish API user-secrets (`ConnectionStrings:ConnString`), never written to a file. Scripts 076 to 080, each applied twice with `sqlcmd -C -I -b`.
- Parish API on 5084 (`http` profile for direct runs, `https` profile behind the gateway), gateway on 5080 (`/parish`). Every API and gateway process was stopped after the runs.
- Frontend: the `parish` app, `npm run check` from an upper-case `D:\` working directory (from `d:` Vitest loads twice and every test file fails before a test runs).

## 2. Automated tests

| Command | Result (2026-11-12) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx --no-build` | every project passes; 4,898 tests (Parish API 1,615, Parish Application 804; the phase added 544 API and 283 Application tests to the 1,071 / 521 of phase 4) |
| `npm run check` in `Source/Frontend/parish` | tsc, ESLint with zero warnings, Vitest 19 files / 79 tests, build: pass; no shared file changed, so the other five apps were not touched |

New test classes: `Controllers/{Baptism,Eucharist,Confirmation,Matrimony,Anointing,Funeral}/*ControllerTests`, `Controllers/{Baptism,Eucharist,Confirmation,Matrimony}Import/*ImportControllerTests`, `Validators/{Baptism,Eucharist,Confirmation,Matrimony,Anointing,Funeral}/*ValidatorTests`, `Security/SacramentAccessTests` (77 actions: 403 without the right, Read Only reads but does not write, Read/Write does everything, 401 without a user, no anonymous action), `Services/{Baptism,SacramentMember,Eucharist,Confirmation,Matrimony,Anointing,Funeral,SacramentImport}/*ServiceTests`.

## 3. Cases

### Database (row checks in the scratchpad check files, each inside a rolled-back transaction; 0 rows left after each)

| Id | Required | Script | Case | Result | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | 076 | baptism: codes from counter kind 4 with the prefix, typed codes, one live entry per member, member of another parish, scope by family for role 10, certificate sets, the member prefill (17 checks) | 17 PASS | Pass |
| DB-2 | Yes | 077 | eucharist and confirmation: the baptism rule (-96) on add and on a changed member only, one entry per member, the reconciliation check, typed codes, the confirmation carrying the baptism, the baptism kept while a later sacrament exists (-95), lists and scope (14 checks) | 14 PASS | Pass |
| DB-3 | Yes | 078 | matrimony: the baptism rule per spouse, the same member twice (-4, `CK_Matrimony_Spouses`), one entry per member and date, the update rule per spouse, both member codes, the baptism of a bride kept (-95), lists, deletes (10 checks) | 10 PASS | Pass |
| DB-4 | Yes | 079 | anointing once per member and date, no baptism rule; the funeral deactivating member and account with the states kept, a move restoring the previous person as it was, `CK_Funeral_Dates`, the delete restoring (8 checks; one wrong expectation of the check fixed on the first run) | 8 PASS | Pass |
| DB-5 | Yes | 080 | the four imports: staging with the rules of each form, duplicates in the file, typed codes, confirm, nothing valid, discard (10 checks; three wrong expectations of the check fixed on the first run) | 10 PASS | Pass |
| DB-6 | Yes | 076 to 080 | volume, 100,000 rolled-back entries per register (2,000 rows for an import): every list page 1 in 3 + 373 reads, prefix searches below 1,000 + 1,800 reads, page 2,500 about 2,000 to 3,100 reads, get by id 3 to 9 reads; an import of 2,000 rows staged in 579 ms and confirmed in 406 ms (details in each script header) | as stated | Pass |
| DB-7 | Yes | 076 to 080 | static checks: no `SELECT *`, cursor, `NOLOCK` or dynamic SQL; every object in `Parish` | none found | Pass |

### API (each script run direct on 5084 and through the gateway on 5080; every case passed both ways)

| Script | Cases | Covers |
|---|---|---|
| `e2e-phase5-baptism.ps1` | 12 (E5-01 to E5-11, E5-99) | rights and 401, defaults, the member picker and prefill, automatic, prefixed and typed codes, every rule, the scope between parishes, lists (paging, search, date range, sort), the parishioner seeing the own family, the certificate with the parish header and no file name, deletes |
| `e2e-phase5-eucharist-confirmation.ps1` | 12 (E5B-01 to E5B-11, E5B-99) | the prefill from the baptism entry and from the profile date, the baptism rule on add and on a changed member, codes, the baptism kept while a later sacrament exists, the scope, lists, the parishioner, both certificates (the baptism printed on the confirmation), deletes |
| `e2e-phase5-matrimony.ps1` | 12 (E5C-01 to E5C-11, E5C-99) | both spouses linkable, the baptism rule per spouse, the same member twice, the marriage date rule, codes, the baptism of a married member kept, scope, lists by groom or bride, the parishioner, the certificate, deletes |
| `e2e-phase5-anointing-funeral.ps1` | 11 (E5D-01 to E5D-10, E5D-99) | no anointing certificate, one anointing per date, the funeral deactivating the member and the sign-in account (the deceased parishioner's sign-in refused), a moved funeral restoring the previous person, the delete restoring, codes, scope, the parishioner, the death and burial certificate, deletes |
| `e2e-phase5-imports.ps1` | 10 (E5E-01 to E5E-09, E5E-99) | the four templates, refused uploads (another register's template, the empty template, the reader), each register's upload with its rules and messages, review, confirm, a second confirm (409), typed codes, discard, the scope between parishes |
| Regression | `e2e-phase3.ps1` 41, `e2e-phase4-institutions.ps1` 15 (after step A); `e2e-phase5-baptism.ps1` after steps B and C (the baptism procedure re-created); `e2e-phase4-imports.ps1` 14 after step E (the batch kinds widened) | all pass |

### Frontend (for the owner; the pages were not clicked through by an agent)

| Id | Required | Screen | What to check | Status |
|---|---|---|---|---|
| UI-1 | Yes | `/baptism`, `/add-baptism`, `/edit-baptism` | the list with the date range, search and sort; the Member select prefill; a non-member typed in; the code field only for typed codes; a refused save shows the API message | Not Run |
| UI-2 | Yes | `/baptism-certificate` | the printed certificate with the parish letterhead and logo, the signature line | Not Run |
| UI-3 | Yes | `/eucharist`, `/add-eucharist`, `/edit-eucharist`, `/eucharist-certificate` | the parents prefilled from the baptism; a member without a baptism flagged; the reconciliation date limited by the eucharist date | Not Run |
| UI-4 | Yes | `/confirmation`, forms, `/confirmation-certificate` | the confirmation name and sponsor; the certificate printing the member's baptism | Not Run |
| UI-5 | Yes | `/matrimony`, forms, `/matrimony-certificate` | the Groom Member and Bride Member selects each filling their side; the same member twice flagged; both witnesses required; the certificate | Not Run |
| UI-6 | Yes | `/anointing-sick`, `/add-anointing`, `/edit-anointing` | Parish Or Hospital and Mass Conducted On saved; no certificate action | Not Run |
| UI-7 | Yes | `/funerals`, forms, `/funeral-certificate` | the member and the account inactive after the save (the member list), active again after the delete; the death and burial certificate | Not Run |
| UI-8 | Yes | `/import-baptism`, `/import-eucharist`, `/import-confirmation`, `/import-matrimony` | download each template, upload a filled file, the rows with errors and their messages, confirm and discard, the Import buttons on the four lists | Not Run |
| UI-9 | Yes | a parishioner (role 10) | the lists show the own family only, no Member select, certificates of the own family only | Not Run |

## 4. Coverage check (skill section 11)

The 68 actions of Inventory C section 12 against the new API:

| Legacy | New | State |
|---|---|---|
| `Baptism/*` list, by id, save, delete, member exists, support data | `Baptism/GetBaptisms`, `GetBaptism`, `SaveBaptism`, `UpdateBaptism`, `DeleteBaptism`, `GetBaptismOptions`, `SearchBaptismMembers`, `GetBaptismMember` (the member rule in the procedure) | Tested |
| `Eucharist/*`, `Confirmation/*`, `Matrimony/*`, `AnointingoftheSick/*` list, by id, save, delete, member exists, support data, the shared member filter | the same nine (eight for anointing) actions of each register controller | Tested |
| `{Register}/Get{Register}TemplateAsync`, `Import{Register}DataAsync`, `Get{Register}ImportedDataAsync`, `Get{Register}FinalDataAsync`, `{Register}FinalConfirmationAsync` (4 registers, 20 actions) | `{Register}Import/Get{Register}Template`, `Upload{Register}File`, `Get{Register}Import`, `Get{Register}ImportRows`, `Confirm{Register}Import`, `Discard{Register}Import` | Tested |
| `RDLCReport/Get*Certificate` (5, anonymous, PDF in a public folder) | `{Register}/Get{Register}Certificate` and the browser print pages (P29) | Tested |
| `*/Save*RequestDetails*`, `Matrimony/SaveMatrimonyRequest`, `SacramentRequest/*` | phase 6 (P33) | Deferred |
| `Baptism/GetMemberByFamilyId`, `Matrimony/GetMemberByFamilyId`, `AnointingoftheSick/CheckAnointingoftheSickMemberExist` (never called) | none | Dropped |
| `Report/*`, `GeneralReport/*` (sacramental reports) | phase 13 (P33) | Deferred |

Every legacy page of Inventory C sections 1 to 7 and 9 has a `MAPPING.md` row with a final state (5.1 to 5.15 and 5.17 Tested, 5.16 Deferred, 5.18 Dropped).

## 5. Defects found

| Id | Where | Defect | Fixed |
|---|---|---|---|
| D-1 | step D generator | the member remover of `d_gen.py` also removed one-line properties of the anointing fake repository | rebuilt before the first build (`d_fixfake.py`); no code shipped with it |
| D-2 | check files | four wrong expectations in `check_079.sql` and `check_080.sql` (not procedure defects) | corrected, re-run, PASS |
| D-3 | doc scripts | CRLF documents written as LF, later doubled carriage returns | converted back; verified with a byte count |

No defect of the shipped code was found by the end-to-end runs.

## 6. Result

Every Required automated, database and API case passes (57 e2e cases direct and through the gateway). The UI cases UI-1 to UI-9 are the owner's click-through and are `Not Run`; the phase stays in `Testing` until they pass.
