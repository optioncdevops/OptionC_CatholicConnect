# Phase 3 - test plan and results

## 1. Scope and environment

Items 3.1 to 3.9 of `Doc/Migration/ParishPortal/MAPPING.md` (Families list, add / edit family with the first members, family transfer, family history, families bulk edit, Members list, add / edit member with the photo, sign-in access and sacrament summary, member notes, Archive Users); 3.10 is dropped (unused endpoints). Run on 2026-11-12 against the development database `optionccom_parish`, the Parish API (port 5084, `http` profile for the direct run, `https` profile behind the gateway) and the gateway (port 5080). The browser click-through was **not** run (the owner does it; cases UI-1 to UI-12 are `Not Run`).

| Item | Value |
|---|---|
| Database scripts | 063 (person lookups), 064 (people tables and table types), 065 (family, bulk update, transfer procedures), 066 (member and note procedures) |
| Commands | `dotnet build CatholicConnect.slnx --no-incremental`, `dotnet test CatholicConnect.slnx --no-build`, `npm run check` (in `parish`), `Source/Tests/E2E/Parish/phase-3-people/e2e-phase3.ps1` (direct and `-BaseUrl http://localhost:5080/parish`) |
| Secrets | none in this file; the script reads the database login from the Parish API user-secrets and generates its own passwords; the photo folder comes from `appsettings.Development.json` (`ApplicationFilePath:Doc_BasePath`) |

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| `CatholicConnect.Parish.Application.Tests` | `dotnet test` | **318 passed**, 0 failed (221 before this phase + 97 of this phase, the family refusal of the mission parish delete included) |
| `CatholicConnect.Parish.API.Tests` | `dotnet test` | **591 passed**, 0 failed (403 before + 188 of this phase; includes the Swagger documentation check of every controller and action) |
| Whole solution | `dotnet build CatholicConnect.slnx --no-incremental` | **0 errors, 0 warnings** |
| Whole solution | `dotnet test CatholicConnect.slnx --no-build` | every project passed, 3,111 tests: Unified 600, Core 230, Gateway 85, Diocese API 126, Diocese Application 139, ParishAcutis API 715, ParishAcutis Application 300, Parish API 591, Parish Application 318, DPCommon 2, EDCommon 2, Event API 1, EventAcutis API 1, Donor API 1 |
| `parish` app | `npm run check` | typecheck, ESLint (0 warnings), **75 tests in 17 files**, production build: pass |
| the other five apps | - | not run: this phase changed no shared file (`src/app`, tooling), only the `parish` app's own modules, `app/routes/index.tsx` and `modules/placeholder/routes.tsx` |

What the unit tests cover, per feature: controller (verbs, `[Authorize]`, the feature on the class (Families 5, Members 6) or on the action (Archive Users 86 on `GetArchivedMembers` and `RestoreMember`), one-line delegation, status to HTTP, no parish, user, code or audit value in any request DTO, the file answer of the photo, `[FromForm]` on the member save and update), access (`PeopleAccessTests`: the real `FeatureAccessFilter` against the 25 actions: Deny 403, Read Only reads only, Read/Write all, no user 401, no anonymous action), validators (every family, member, bulk, transfer and note rule: required fields, column sizes, the phones, the e-mails, the United States zip, the mailing block only when it differs, at least one member, at most one head, one login e-mail per account, the password 8 to 40 with its pattern and the confirmation, the password only when typed on an update, the photo by signature, extension and size, the sacrament text sizes, the bulk "at least one field" rule and the 500 ids, the paging queries), service (every procedure outcome with its exact status code and message, the unauthenticated refusal, the exception path, the photo stored under a server name and removed after a refusal, a replacement, `RemovePhoto` or a delete, a failed cleanup that does not change the answer).

## 3. Cases

`Required` = must pass before the phase closes. Results are from this session.

### Database

| Id | Req | Case | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| DB-1 | Yes | Scripts 063 to 066 apply | `sqlcmd -C -I -b -i` each script, in order | exit 0 | exit 0, all four | Pass |
| DB-2 | Yes | Scripts are re-runnable | apply each script a second time | exit 0, the lookups re-seeded without duplicates, the procedures re-created | exit 0 | Pass |
| DB-3 | Yes | Row-level checks of every ActionId | `e2e-phase3.ps1` (the API runs the 6 + bulk + 3 + 10 + 5 actions: success, not found, duplicate, invalid, in use, code generation, cascade) | as the cases below | as the cases below | Pass |
| DB-4 | Yes | Volume check on 100,000 rows | in a transaction: 10,000 families and 100,000 members in one parish, `UPDATE STATISTICS`, each list procedure run twice (the second, warm run timed), `ROLLBACK` | each list answers well under a second on the covering indexes | `usp_Family_Manage` 5 (search "Family 42", sort name, page 500): **365 ms**; `usp_Member_Manage` 5 (search "Last5", 11,111 matching rows): **693 ms**; `usp_Member_Manage` 9 (archived list): **78 ms**; 0 rows left after the rollback. Elapsed times only: the logical reads were not recorded in this run | Pass |
| DB-5 | Yes | No `SELECT *`, cursor, `NOLOCK`, dynamic SQL; objects in the `Parish` schema except the shared lookups | search of scripts 063 to 066 | none; only `dbo.Prefix`, `dbo.BloodGroup`, `dbo.Ethnicity` in `dbo` | none (re-checked 2026-11-12) | Pass |
| DB-6 | Yes | Diocese and ParishAcutis procedures unaffected except the family refusal | their tests | pass | Diocese 126 + 139, ParishAcutis 715 + 300 pass | Pass (unit) |
| DB-7 | Yes | No parish or mission parish deleted while families belong to it (scripts 067 to 069, applied twice) | committed test rows (a diocese, two parishes, a mission parish, an active and an inactive family), each delete path called, the rows removed | Parish mission parish -9, Diocese mission parish -9, Diocese parish -9, Acutis parish -13; a mission parish of another diocese 0; nothing deleted; after the families are gone the Parish and Acutis deletes answer 1; 0 rows left | as expected (G1 to G9) | Pass |

Note on DB-4: the header of script 064 lists an `IX_Member_Archived` index that the script does not create; the archived list is served by `IX_Member_List`, which includes `IsArchived` and `ArchivedAt` (78 ms above). The applied script is left unchanged (`PHASES.md` open item 12).

### API (`e2e-phase3.ps1`, 41 cases, run twice: direct on 5084 and through the gateway on 5080, both 41 / 41; `e2e-phase2.ps1` re-run 43 / 43 after script 067)

Setup: a fictional diocese with two parishes, a mission parish under each, the code setting of the test parish (automatic codes, prefixes `FAM-` and `MEM-`), a study level, a program and an occupation of the test parish and a study level of the other parish, two administrators (one per parish) and a staff account (Read Only on Families and Members, Deny on Archive Users through parish rows; the Member role Read Only on Families and Members) with random passwords; everything is removed in the `finally` block (rows and the photo files). Parity: each expected value is the legacy rule from Inventory B unless the "Legacy" column says what changed.

| Id | Req | Case | Expected | Actual (both runs) | Legacy | Status |
|---|---|---|---|---|---|---|
| E3-00 | Yes | Setup: the two administrators and the staff account sign in | 200, 200, 200 | as expected | - | Pass |
| E3-01 | Yes | GetFamilies without a token | 401 | 401 | anonymous controller | Pass |
| E3-02 | Yes | GetFamilyOptions as staff (Read Only) | 200; automatic codes with `FAM-` / `MEM-`, the parish's country and state; the own mission parish only; 23 prefixes, 8 blood groups, 27 ethnicities, 10 relationships | as expected | the mission parishes of any parish by id | Pass |
| E3-03 | Yes | SaveFamily with an empty form; as staff (Read Only) | 400, 403 | as expected | no server check | Pass |
| E3-10 | Yes | SaveFamily with two members, the head with sign-in access | 201 "Saved Successfully."; code FAM-1; head first with MEM-1, the child MEM-2; a role 10 account of the parish, active, with portal access | as expected | members as joined strings in a `WHILE` loop, no transaction | Pass |
| E3-11 | Yes | A second family takes the next codes | 201; FAM-2, its member MEM-3 | as expected | prefix + count + 1 | Pass |
| E3-12 | Yes | The head signs in; a Member sees the own family only | 200; 1 family; 2 members | as expected | every family visible | Pass |
| E3-13 | Yes | The e-mail of family one; the sign-in e-mail of the administrator | 409 "A Family With This Email Already Exists.", 409 "An Account With This Sign-In Email Already Exists." | as expected | `CheckMailExists` in the browser | Pass |
| E3-14 | Yes | No state for a country with states; a state of another country; a mission parish of another parish | 422 with the three messages | as expected | accepted | Pass |
| E3-15 | Yes | Manual codes: no family id, no member id, the id of family one, the id of member one, then free ids | 422 "Family Id Is Required.", 422 "Member Id Is Required.", 409 "A Family With This Id Already Exists.", 409 "A Member With This Id Already Exists.", 201 | as expected | no unique index | Pass |
| E3-16 | Yes | GetFamilies: a page of 2 of 3, search by code prefix, sort by name descending, an oversized page | 2 of 3; 2 found; Gamma first with its member count; 400 | as expected | client-side table | Pass |
| E3-17 | Yes | UpdateFamily: a new name and the second member as the head | 200 "Updated Successfully."; renamed, head MEM-2, code unchanged | as expected | - | Pass |
| E3-18 | Yes | UpdateFamily: a head of another family, the e-mail of family two, an unknown id | 422 "The Head Must Be A Member Of The Family.", 409, 404 | as expected | any id | Pass |
| E3-19 | Yes | Deactivating the family deactivates its members and their sign-in; reactivating restores them | 200; 0 active members, account off, sign-in refused; 200, sign-in works | as expected | the accounts stayed active | Pass |
| E3-20 | Yes | Bulk edit: phone and mission parish of two families; a foreign mission parish; no field | 200 with 2, the addresses untouched; 422; 400 | as expected | the mailing address emptied; anonymous | Pass |
| E3-21 | Yes | DeleteFamily while members live; as staff | 409 "This Family Has Members And Cannot Be Deleted.", 403 | as expected | every member's account deleted | Pass |
| E3-22 | Yes | DeleteMissionParish while families point at it (script 067) | 409 "This Mission Parish Has Families And Cannot Be Deleted."; the mission parish not deleted | as expected | no check | Pass |
| E3-30 | Retired 2026-12-09 (Parish phase 16 step E, F5: the immediate transfer and its endpoints removed; see `e2e-phase16-family-transfer.ps1`) | GetTransferOptions | the other parish and its mission parish listed, the own mission parish not | as expected | any parish of any diocese | Pass |
| E3-31 | Retired 2026-12-09 | TransferFamily to the other parish and its mission parish | 200 "Transferred Successfully."; the family and its member in the target parish | as expected | no transaction | Pass |
| E3-32 | Retired 2026-12-09 | The other parish transfers the family back; the history | 200; 2 rows, latest first, from parish two | as expected | a snapshot of every column | Pass |
| E3-33 | Retired 2026-12-09 | Transfer refusals: an unknown family, a parish of another diocese, a mission parish of the wrong parish | 404, 422 "The Selected Parish Is Not Valid For This Diocese.", 422 "The Selected Mission Parish Is Not Valid For The Target Parish." | as expected | accepted (P13) | Pass |
| E3-34 | Retired 2026-12-09 | Transfer refusals: the family id, then a member id, already used in the target | 409 "The Family Id Already Exists In The Target Parish.", 409 "A Member Id Already Exists In The Target Parish." | as expected | duplicates created | Pass |
| E3-40 | Yes | GetMemberOptions | 200; 3 families; the own study level, the program with its level, the occupation; not the other parish's level; `MEM-` automatic | as expected | - | Pass |
| E3-41 | Yes | SaveMember with a photo, sign-in access and sacrament details | 201 "Saved Successfully."; MEM-4; the photo under a server name (+1 file), image/png with the same bytes; the detail has the login e-mail and the godfather and never a password | as expected | the decrypted password in the read | Pass |
| E3-41b | Yes | The new member account signs in | 200 | 200 | - | Pass |
| E3-42 | Yes | SaveMember refusals: a family of another parish, a study level of another parish, a used sign-in e-mail, a photo with the wrong type | 422 "The Selected Family Is Not Valid.", 422 "The Selected Study Level, Program Or Occupation Is Not Valid For This Parish.", 409, 400 | as expected | accepted; extension in the browser only | Pass |
| E3-43 | Yes | SaveMember into a deactivated family | 200, 422 "The Family Is Inactive.", 200 | as expected | - | Pass |
| E3-44 | Yes | UpdateMember with a new JPEG and an empty password | 200; image/jpeg, the same file count; the old password still signs in | as expected | the empty field overwrote the password; files piled up | Pass |
| E3-45 | Yes | UpdateMember with a new password | 200; the new password signs in, the old one is refused | as expected | - | Pass |
| E3-46 | Yes | RemovePhoto | 200; photo 404, 1 file fewer | as expected | - | Pass |
| E3-50 | Yes | GetMembers: search by first name, sort by code descending, an oversized page | 1 found; MEM-4 first of 5; 400 | as expected | eight correlated `EXISTS` per row | Pass |
| E3-51 | Yes | GetArchivedMembers: staff with Deny; the administrator | 403, 200 with 0 | as expected | anonymous | Pass |
| E3-52 | Yes | ArchiveMember: the head refused; another member archived, out of the grid, no sign-in | 409 "The Head Of A Family Cannot Be Deleted Or Archived.", 200 "Archived Successfully."; 4 live, 1 archived with a date; account off | as expected | any `IsDeleted` value for any user | Pass |
| E3-53 | Yes | RestoreMember; a second restore | 200 "Restored Successfully.", 404; sign-in works, archive empty | as expected | - | Pass |
| E3-54 | Yes | DeleteMember: the head refused; another member deleted with the account | 409, 200 "Deleted Successfully."; 404, account deleted | as expected | an inactive member refused with a 500 | Pass |
| E3-55 | Yes | Moving the only member to another family clears the old head; the empty family can be deleted | 200; head 0, 0 members; 200 "Deleted Successfully." | as expected | - | Pass |
| E3-60 | Yes | SaveNote; the same note on the same date; a member of another parish; staff | 201, 409 "The Same Note Already Exists On This Date.", 422 "The Selected Member Is Not Valid.", 403 | as expected | any member by id | Pass |
| E3-61 | Yes | GetNotes latest first; GetNote | 2 rows, the February note first; the first note with its title | as expected | - | Pass |
| E3-62 | Yes | UpdateNote; an edit that duplicates another note; an unknown id | 200 "Updated Successfully.", 409, 404 | as expected | - | Pass |
| E3-63 | Yes | DeleteNote | 200 "Deleted Successfully.", then 404 | as expected | - | Pass |
| E3-99 | Yes | Cleanup | 0 rows left; no photo file left | 0; none | - | Pass |

### Frontend (for the owner; the pages were not clicked through by an agent)

| Id | Req | Case | Steps | Expected | Status |
|---|---|---|---|---|---|
| UI-1 | Yes | Families list | sign in as a parish administrator, open People > Families | the server-bound grid (Id, Family Name, Head, Members, Home Phone, Registered On, Status), search, sort, paging; Bulk Edit and Add Family for a Read/Write role | Not Run |
| UI-2 | Yes | Add Family | Add Family, fill the family and the physical address, leave "Mailing Address Is The Same As The Physical Address" checked, Save with no member; then add two members in the dialog (one head with portal access) and Save | the inline error and toast for no member; no Id field with automatic codes; the toast "Family Details" / "Saved Successfully."; back on the list with the new family | Not Run |
| UI-3 | Yes | Edit Family | Edit / View a family, change the head, uncheck the mailing checkbox and fill the mailing block, set Inactive, Save | the id read only, the members table linking to Edit Member, "Updated Successfully."; the members of an inactive family cannot sign in | Not Run |
| UI-4 | Yes | Transfer Family | the row's Transfer action, pick a parish, then a mission parish of that parish, fill Pastor Feedback, Save | only the parishes of the diocese; the mission parishes follow the parish; "Transferred Successfully."; the family leaves the list | Not Run |
| UI-5 | Yes | Family History | the row's History action (in the target parish after UI-4) | the transfers in a table, latest first, with the feedback | Not Run |
| UI-6 | Yes | Bulk Edit | Bulk Edit, select families on two pages, set a phone and a mission parish, Save; Save with no field | the selection kept across pages; the toast "Bulk Edit Families" / "Updated Successfully." (the API also returns the number changed); the "at least one field" error without a call | Not Run |
| UI-7 | Yes | Delete Family | Delete a family with members; then an empty one | the API's 409 message; then "Deleted Successfully." after the confirm dialog | Not Run |
| UI-8 | Yes | Members list and Add Member | People > Members; Add Member with a photo, portal access and the baptism block; then with a family that is inactive | the server-bound grid; the photo preview; the program list following the study level; "Saved Successfully."; the API's 422 for the inactive family | Not Run |
| UI-9 | Yes | Edit Member | Edit a member with an account: replace the photo, leave the password empty, Save; Remove Photo, Save | the code read only; the password not required; the old password still works; the photo gone after the save | Not Run |
| UI-10 | Yes | Notes | on Edit Member, add a note, edit it, delete it | the Notes card lists the notes latest first; the dialog's Cancel / Save; the toasts from the API | Not Run |
| UI-11 | Yes | Archive and restore | Archive a member (and try the head); open People > Archive Users; Restore | the head refused with the API's message; the member leaves Members and appears in Archive Users; back after Restore | Not Run |
| UI-12 | Yes | Read Only and Member roles | a role with Read Only on Families and Members and Deny on Archive Users; then a member account | no Add, Bulk Edit Save, Transfer, Delete or Archive; Edit shown as View; Archive Users not in the menu; the member sees the own family and its members only | Not Run |

## 4. Coverage check (skill section 11)

1. **Endpoints.** Inventory B section 1.F: `FamiliesAndMember/GetFamiliesAndMemberAsync`, `DeleteFamiliesDetails` -> `Family/GetFamilies`, `DeleteFamily` (3.1); `GetFamiliesAndMemberAsyncById`, `GetFamilyandMemberSupportDataAsync`, `SaveFamilyDetails`, `CheckMailExists` -> `Family/GetFamily`, `GetFamilyOptions`, `SaveFamily`, `UpdateFamily` (3.2; the e-mail check is part of the save); `GetFamilyDioceseSupportDataAsync`, `GetFamilyParishSupportDataAsync`, `GetFamilySubParishSupportDataAsync`, `SaveFamilyHistory` -> `FamilyTransfer/GetTransferOptions`, `TransferFamily` (3.3); `GetFamilyHistoryDetails` -> `FamilyTransfer/GetFamilyHistory` (3.4); `BulkUpdate/BulkUpdateSupportDataAsync`, `BulkUpdateAsync` -> `Family/GetFamilyOptions`, `GetFamilies`, `BulkUpdateFamilies` (3.5); `GetMemberAsync`, `DeleteMemberDetails`, `ArchiveMemberDetails` -> `Member/GetMembers`, `DeleteMember`, `ArchiveMember` (3.6); `GetMemberAsyncById`, `GetMemberSupportDataAsync`, `SaveMemberDetails` -> `Member/GetMember`, `GetMemberOptions`, `GetMemberPhoto`, `SaveMember`, `UpdateMember` (3.7); `GetUserNotesDetails`, `SaveUserNotesDetails`, `DeleteUserNotesDetails` -> `MemberNote/*` (3.8); `GetArchiveMembersAsync`, `ArchiveMemberDetails` (restore) -> `Member/GetArchivedMembers`, `RestoreMember` (3.9). Every row of `MAPPING.md` section 3 is `Tested` (3.10 Dropped).
2. **Procedures.** `[Parish].[GetParishFamilyDetails]`, `[GetParishFamilyDetailsbyId]`, `[SaveFamilyandMemberDetails]`, `[DeleteFamilyDetails]`, `[GetFamilySupportData]` -> `usp_Family_Manage`; `[BulkUpdate]`, `[BulkUpdateSupportData]` -> `usp_Family_BulkUpdate` and `usp_Family_Manage` 6; `[SaveParishFamilyHistory]`, `[ViewFamilyHistory]`, `[GetFamilySwitchSupportData]`, `[GetFamilyParishSupportData]`, `[GetFamilySubParishSupportData]` -> `usp_FamilyTransfer_Manage`; `[parish].[GetMemberDetails]`, `[GetMemberDetailsbyId]`, `[SaveParishMemberDetails]`, `[DeleteMemberDetails]`, `[ArchiveUserDetails]`, `[GetMemberSupportData]`, `[CheckMailExists]` -> `usp_Member_Manage`; `[ManageUserNotesDetails]` -> `usp_MemberNote_Manage`. No reachable legacy procedure of these pages is without a row.
3. **Pages and routes.** `families`, `members`, `archive-users` -> `/families`, `/members`, `/archived-members` (removed from `PENDING_PATHS`, 60 left); `add-family` / `edit-family/:id` and `add-family-members` -> `/add-family`, `/edit-family` (id in `location.state`, the members as a dialog of the form); `family-history-details/:familyId` -> `/family-history`; `families-bulk-edit` -> `/bulk-edit-families`; `add-member-details/...` -> `/add-member`, `/edit-member`; the notes dialog -> the Notes card of the member form; the transfer page -> the Transfer Family dialog of the list.
4. **Fields and validations.** Family: name 100, phone 20 with 10 digits, e-mail 255 unique among live families, the physical address (line 1 255, city 100, the state only where the country has states and of the country, zip 10 with the United States format for country 1), the mailing block validated only when it differs, the mission parish of the parish, the code 20 only with manual codes. Member: names 100, date of birth not in the future, gender, ethnicity, relationship, blood group required, e-mail 255, mobile 20 with 10 digits, the study level, program and occupation of the parish, annual income within its range, the login e-mail and password 8 to 40 with the pattern only with portal access, the password required only for a new sign-in, the photo PNG or JPEG of at most 1 MB by signature, the sacrament texts at the column sizes (50 / 150 / 100 / 30). Notes: date required, title 100, notes 4000. Transfer: parish required, the mission parish of the target, feedback 4000. Bulk: 1 to 500 ids and at least one field.
5. **Grids and filters.** Families, Members and Archive Users: the legacy client-side grids become server-bound grids with search by prefix and sort on the whitelisted keys; the family members, the transfer history and the notes stay client-mode (bounded per family or member). The export comes with phase 13.
6. **Messages.** The legacy "Saved successfully" / "Unable to ..." toasts and "Email already exists" become the `ErrorMessages` standard texts and the `ParishMessages` constants of the family, member, transfer and note outcomes (each quoted in the cases above); the confirmation texts are `ConfirmDialog`s.
7. **Permissions.** Features 5 (Families), 6 (Members) and 86 (Archive Users, on the action) are guarded by `[FeatureAccess]`: Deny, Read Only and Read/Write tested by `PeopleAccessTests` and by E3-01, 03, 21, 51, 60; a Member (role 10) sees the own family only (E3-12). The legacy controllers took the parish and user ids from the browser and `BulkUpdate` was anonymous.
8. **Side effects.** The sign-in rows of members with access (role 10, `HasParishPortalAccess`) created, changed, switched off with the family or the archive, and deleted with the member (E3-10, 19, 45, 52, 53, 54); the codes from `Parish.CodeCounter` (E3-10, 11, 41); the photo file under `Members/Photos` with a server-chosen name, removed after a replacement, a removal or a delete (E3-41, 44, 46); a `Parish.FamilyTransfer` row per transfer (E3-32); soft deletes; no mail, no trigger.
9. **Quality.** Build 0 / 0, every test passes, no private method in the service projects, XML comments on every member, no `inheritdoc`, Title Case messages, `npm run check` in `parish`; the F-17 / F-18 review greps print nothing in the three new modules; no `Password=`, `Pwd=` or bearer token in a new file.
10. **Docs.** `MAPPING.md` section 3, `PHASES.md`, this folder (`PHASE.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`, `e2e-phase3.ps1`), the Parish and Platform notes (backend, database, frontend), `Doc/Backend/README.md`, `Source/Database/2.Script/README.md`.

## 5. Defects found

- `TransferFamilyDialog` passed `autoFocus` to `FormSelect`, which has no such prop (TS2322): removed.
- `MemberFormValues.annualIncome` was typed `number | undefined` while the zod output makes the key optional (resolver type mismatch, TS2322): typed `annualIncome?: number`.
- A row-menu id carried the record id where the record identity is not the point (F-20): replaced by `menuItemEditFamilyMember` / `menuItemViewFamilyMember`.
- Found while closing: no delete of a parish or mission parish checked the families attached (`PHASES.md` open item 11): fixed by scripts 067 to 069 (DB-7, E3-22). The header of script 064 names an index the script does not create (open item 12, left as it is).

## 6. Result

Database (seven scripts twice, the volume check, the delete guard check), API (41 cases direct and through the gateway) and frontend checks pass. The phase stays `Testing` until the owner runs UI-1 to UI-12.
