# Phase 4 - test plan and results (items 3.7, 3.8 and 3.9: Staff list, form and import)

## Scope and environment

Items 3.7 (Staff list and delete) and 3.8 (Add and Edit Staff, with the photo). Item 3.9 (Import Staff) is recorded in the section "Import Staff (item 3.9)" below. Environments, all 2026-11-14: a SQL Server Express copy (`optionccom_parish_local`, Windows authentication, all scripts applied) and the shared development database (through a temporary fictional diocese `E2E-Staff-Temp` created with `1.GoLiveScript/001` and removed afterwards; the connection comes from the user-secrets of the Diocese API only). Direct calls to the Diocese API on `http://localhost:5083`; the gateway was not run.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` | every project passes; Diocese API 570 (498 before: +72 for the controller, the five validators and the access filter of `StaffController`), Diocese Application 531 (471 before: +60 for `StaffService`, `StaffStatusMap` and the fake repository) |
| `npm run check` in `Source/Frontend/diocese` (PowerShell) | typecheck, ESLint with zero warnings, 66 Vitest tests, build: pass |

## Database

`db-test-086-staff.sql` (script 086, every action and result code in one rolled-back transaction with a temporary diocese, a second diocese, parishes, mission parishes, roles of both dioceses and a pastor account): 69 of 69 cases plus the two throw cases (unknown ActionId 50001, invalid JSON 50003), nothing left over. The list, detail, options and photo-name outputs are printed and were read (a multi result set procedure cannot be captured with `INSERT ... EXEC`). `db-plan-086-staff.sql` (100,000 rolled-back staff of one diocese): first page 211 ms, page 5000 111 ms, sort code 11 ms, lastName desc 128 ms, email 61 ms, isActive 47 ms, mobile 68 ms, prefix search 137 ms, search with no match 380 ms, get by id 1 ms, options 3 ms.

## End to end (`e2e-phase4-staff.ps1`)

Run twice: **66 of 66 on the local copy** and **68 of 68 on the shared development database** (SF-15 and SF-66 need a second diocese). All cases Required.

| Id | Case | Status |
|---|---|---|
| SF-1, SF-2 | sign in as the diocese administrator; anonymous call refused (401) | Pass |
| SF-3 | form lists: roles 7 and the diocese roles only (no Admin, no foreign role), prefixes, blood groups, countries, states, code setting | Pass |
| SF-4 to SF-8 | add with a typed code, two roles and a profile; account flags, two role rows, staff row, encrypted password, profile with state and country in their own columns | Pass |
| SF-9 to SF-13 | duplicate code, login e-mail and contact e-mail (409); no code in a typed-code diocese (422); the refused adds saved nothing | Pass |
| SF-14 to SF-18 | Admin role refused (400); role of another diocese, global role that is not Staff, unknown parish, state of another country (422) | Pass |
| SF-19 to SF-23 | empty form, bad mobile / weak unconfirmed password / future birth date, primary role not selected, mailing address without fields, no gender (400) | Pass |
| SF-24, SF-25 | automatic codes: prefix and next number, a typed code is ignored, never reused; the setting is reported | Pass |
| SF-26 to SF-28 | get one staff member (no password and no stored file name in the answer); get of a missing one (404) | Pass |
| SF-29 to SF-34 | list scope (this diocese staff only), row columns, get after list in the same API process (the cached-reader defect), paging and sorting, search by code, a pastor account is not listed | Pass |
| SF-35 to SF-41 | update without a password keeps it and the code; roles replaced; new password changes it; duplicate login e-mail (409); missing and non-staff accounts (404) | Pass |
| SF-42 to SF-53 | photo: upload and serve, server-chosen name, replace, an update keeps the photo, refused uploads (text named .png, no file, over 1 MB, GIF), remove, remove again (404), no file left, missing and non-staff accounts (404) | Pass |
| SF-54 to SF-58 | signed in as a staff member: cannot delete, disable or lock their own account (409), can edit their own profile, refused calls changed nothing | Pass |
| SF-59 to SF-65 | delete another staff member (soft delete of account, person and staff row with the audit user); delete again, get and list after a delete; the deleted login can no longer sign in; the login e-mail and the code can be used again; missing and non-staff accounts (404) | Pass |
| SF-66 | a staff member of another diocese cannot be read, changed, deleted, given a photo or listed | Pass (shared database only) |
| SF-67, SF-68 | Read Only: reads 200, post, put, delete, photo upload and removal 403, row untouched; Deny: reads 403 | Pass |

| Id | Required | Case | Status |
|---|---|---|---|
| SG-GW | Yes | the same script through the gateway | Not Run (gateway not started) |
| SG-UI | Yes | `/staff`, `/add-staff`, `/edit-staff` in a browser: the list, the roles multi-select, the primary role, the photo, a Read Only role | Not Run (no browser here; for the owner) |
| SG-IMP | Yes | Import Staff (item 3.9) | Pass: see the section Import Staff (item 3.9); not run through the gateway |

## Defects found

1. `db-test-086-staff.sql`, first run: the duplicate-code branch rolled back inside the procedure and a `ROLLBACK` inside an `INSERT ... EXEC` capture dooms the caller (error 3915). Fixed in script 086 (a typed code is checked before the transaction; a generated code that collides answers -98 without a rollback).
2. `e2e-phase4-staff.ps1`, first run: 53 of 62; the local diocese had no `Diocese.DioceseSetting` row, so the script's setup did nothing and the automatic-code cases and the cases that depend on them failed. A defect of the script; it now creates the row and removes it afterwards.
3. Three mistakes of the database test (an update that omitted the contact e-mail cleared it; a legitimate insert in the other diocese was counted as a refused one) were fixed in the test, not in the procedure.

## Result

Items 3.7 and 3.8: build and tests green, database test and plan check recorded, end-to-end cases pass on a local copy and on the shared development database. **Tested**; not Verified (no gateway run, no browser click-through by the owner). Item 3.9 is Tested too (below).

## Import Staff (item 3.9)

Commands (2026-11-14): `dotnet build CatholicConnect.slnx --no-incremental` 0 warnings, 0 errors; `dotnet format whitespace --verify-no-changes` on the changed files exit 0; `dotnet test CatholicConnect.slnx` every project passes, Diocese API 620 (570 before: +50), Diocese Application 627 (531 before: +96); `npm run check` in `Source/Frontend/diocese` (PowerShell) passes with zero warnings (66 Vitest tests).

Database (`db-test-087-staff-import.sql`, script 087, applied twice to the local copy and to the shared development database): 38 of 38 cases in one rolled-back transaction, 3 throw cases (unknown action 50001, invalid JSON 50003, no default password on a commit 50004) and the race case (a generated code equal to a typed code: nothing saved, no account created; its own batch with real rows and a guarded cleanup). Not run: a plan check (at most 1,000 rows per call, every check is an index seek).

End to end (`e2e-phase4-staff-import.ps1`, 30 cases, all Required): **30 of 30 on the local copy** and **30 of 30 on the shared development database** through a temporary fictional diocese, removed afterwards (1 diocese, 2 users, no staff, people, parishes or roles left).

| Id | Case | Status |
|---|---|---|
| SI-1, SI-2 | sign in as the diocese administrator; anonymous template, validate and commit refused (401) | Pass |
| SI-3, SI-3b | the template is an xlsx with the eight worksheets (Staff, Role List, Blood Group List, Parish List, Mission Parish List, Country List, State List, Instructions), served with nosniff, with no Password heading; its lists hold the diocese role, parish, mission parish, blood group and country | Pass |
| SI-4 to SI-7 | a file not named .xlsx (400); text named .xlsx (422); wrong headings (422 naming column A); the legacy file with a Password column in column M (422 naming column M, Role); headings only (422 no rows) | Pass |
| SI-8, SI-9 | three good rows validate (200, 0 errors); validating saves nothing | Pass |
| SI-10, SI-11 | nine rows with one error each answer 200 with the counts; each error names its row, column and message (first name, zip, role, repeated user name, future birth date, mobile format, state of another country, gender, mission parish) | Pass |
| SI-12 to SI-12c | commit of a file with errors (422, nothing saved); commit without a default password, with a weak one, and typed twice differently (400 each, nothing saved, the staff form messages) | Pass |
| SI-13 to SI-14b | commit three good rows (201, 3 rows); the saved staff hold the file values (role by name, gender in any case, parish by id and by name, mission parish, birth date, contact e-mail, mobile, zip), the account is a diocese account with no parish user, each account has its role row | Pass |
| SI-15, SI-16 | every imported account holds the encrypted default password and no other; no answer of validate or commit contains a password | Pass |
| SI-17 | an imported account signs in through the Diocese sign-in with the default password (200 with a token) and not with another (401) | Pass |
| SI-18 to SI-20 | the same file again: every user name and code refused on validate and on commit (422, still 3 staff); rows that only collide with saved data are reported by the database with the contact e-mail and user name messages | Pass |
| SI-21 | automatic codes: the Staff Id column is ignored and the codes follow the prefix in row order | Pass |
| SI-22, SI-23 | Read Only: the template works (200), validate and commit refused (403); Deny: the template refused (403) | Pass |

| Id | Required | Case | Status |
|---|---|---|---|
| SI-GW | Yes | the same script through the gateway | Not Run (gateway not started) |
| SI-UI | Yes | `/import-staff` in a browser: the four steps, the template download, a good file, a file with errors, the password step, a refused save, a Read Only role | Not Run (no browser here; for the owner) |
| SI-FILES | No | a workbook saved by desktop Excel (the e2e files are minimal valid xlsx written by the script; the template downloaded from the API is read by the same library) | Not Run |

Defects found: (1) `db-test-087-staff-import.sql`: three row builders had unbalanced REPLACE nesting, and a clean-up of the first draft removed whole test sections (restored before the first passing run); two expectations about another diocese were wrong. All fixed in the test; no defect of the procedure. (2) `e2e-phase4-staff-import.ps1`, first local run 29 of 30: the template check searched the whole workbook for the word password and the instructions contain it; it now checks for a Password heading cell. (3) `dotnet format whitespace --verify-no-changes` found LF line endings in files written by tools; normalised, verify exit 0.