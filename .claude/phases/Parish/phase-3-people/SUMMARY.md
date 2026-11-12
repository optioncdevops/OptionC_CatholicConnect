# Phase 3 - summary (written 2026-11-12, phase in `Testing`)

## Result

The nine People items (Families list, add / edit family with the first members, family transfer, family history, families bulk edit, Members list, add / edit member, member notes, Archive Users) are built and tested through the API and the database, directly and through the gateway; the `parish` app has their three modules; the owner's browser click-through (`TEST.md` UI-1 to UI-12) is open, so the phase is `Testing`, not `Closed`. Item 3.10 (unused tags and sacrament summary endpoints) is dropped.

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 4 + 3 | 063 (`dbo.Prefix` 23, `dbo.BloodGroup` 8, `dbo.Ethnicity` 27, `Parish.RelationshipType` 10, the legacy ids), 064 (`Parish.CodeCounter`, `Family`, `Member`, `MemberSacrament`, `MemberNote`, `FamilyTransfer`; table types `FamilyMemberType`, `IdType`), 065 (`usp_Family_Manage`, `usp_Family_BulkUpdate`, `usp_FamilyTransfer_Manage`), 066 (`usp_Member_Manage`, `usp_MemberNote_Manage`); applied twice to `optionccom_parish`. Close-out fix: 067 (`Parish.usp_MissionParish_Manage` version 2), 068 (`Diocese.usp_MissionParish_Manage` version 2, `Diocese.usp_Parish_Manage` version 4), 069 (`ParishAcutis.usp_Parish_Manage` version 4): no delete of a parish or mission parish while live families belong to it; applied twice |
| Tables | 10 | 3 shared lookups in `dbo`, 7 in `Parish` (the relationship lookup and the six people tables) |
| Procedures | 5 | `usp_Family_Manage` (6 actions), `usp_Family_BulkUpdate`, `usp_FamilyTransfer_Manage` (3), `usp_Member_Manage` (10), `usp_MemberNote_Manage` (5) |
| Endpoints | 25 | `Family` 7, `FamilyTransfer` 3, `Member` 10, `MemberNote` 5 (Parish total 62) |
| Shared code | 1 | `ApiActionName.Parish` (25 more names); no shared frontend file changed |
| Backend tests | 288 new | Parish API 591 (was 403), Parish Application 318 (was 221); the family refusal of the deletes adds 2 Diocese and 1 Acutis service cases (Diocese Application 139, ParishAcutis Application 300); solution 3,111 |
| End-to-end cases | 41 | `e2e-phase3.ps1`, 41 / 41 direct and 41 / 41 through the gateway |
| Frontend | 3 modules, 9 routes, 2 app files | `modules/families` (`/families`, `/add-family`, `/edit-family`, `/family-history`, `/bulk-edit-families`), `modules/members` (`/members`, `/add-member`, `/edit-member`), `modules/archived-members` (`/archived-members`); `app/routes/index.tsx`, `placeholder/routes.tsx` (60 paths left) |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passed, 3,111 tests (counts in `TEST.md`).
- `sqlcmd -C -I -b` on 063 to 066: exit 0 twice each.
- Volume check (`TEST.md` DB-4) on 10,000 families and 100,000 members rolled back: family list 365 ms, member list 693 ms, archived list 78 ms (warm elapsed times).
- `e2e-phase3.ps1`: 41 / 41 on `http://localhost:5084`; 41 / 41 on `http://localhost:5080/parish`; the photo folder is clean afterwards. `e2e-phase2.ps1` 43 / 43 again after script 067.
- `npm run check` in `parish`: 75 tests in 17 files, 0 lint warnings, build OK (no shared file changed, so the other five apps were not affected).

## Differences from the plan

- The header of `PHASE.md` said 24 endpoints; its item table lists 25 and 25 were built (a count error in the header, corrected there).
- The members of a new family are added in a dialog of the family form (the legacy `add-family-members` page is gone); on an edit the members are listed and edited on the member form.
- A member can be moved to another family by its edit form; the old family's head is cleared when its head leaves (E3-55).
- The legacy e-mail pre-check (`CheckMailExists`) is not a separate call: the save answers 409.

## Legacy defects and holes not reproduced

The parish, user and role ids from the browser and the anonymous `BulkUpdate`; any family or member of any parish readable, changeable and deletable by id; the decrypted password in the family and member reads; an empty password field that overwrote the password; role 10 written whatever the form chose; the members of a new family sent as joined strings and popped in a `WHILE` loop without a transaction (shifted columns, truncated two-digit ids); codes counted as prefix + count + 1 with no unique index; the family delete that removed every member's account; the member delete refusing an inactive member with a 500; the archive writing any `IsDeleted` value for any user; whole lists paged in the browser with eight correlated `EXISTS` per member row and a hard-coded user id; the bulk update that emptied the mailing address; inactive families whose members could still sign in; the transfer to any parish of any diocese without a transaction.

## Not done / deferred

- The owner's browser click-through (`TEST.md` UI-1 to UI-12).
- The cross-diocese transfer (P13), the Base Community select (P20, phase 7), the "referred" flags of the member list (with the sacrament and ministry phases), the link of the sacrament summary to the registers of phase 5, the export of the lists (phase 13), the date of birth on My Profile.

## Open items

- Settled while closing: no delete of a parish or mission parish checked the families attached; scripts 067 (Parish), 068 (Diocese) and 069 (Acutis) refuse it with 409 in every portal (`PHASES.md` open item 11, `TEST.md` DB-7 and E3-22).
- The header of script 064 names an `IX_Member_Archived` index that the script does not create; the archived list uses `IX_Member_List` (open item 12; the applied script is left unchanged).
- Decisions P12 to P20 and the questions of `Doc/Migration/ParishPortal/README.md` section 6 are unconfirmed.
