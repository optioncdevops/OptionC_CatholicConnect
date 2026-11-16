# Phase 3 - People: families and members

State: Testing (started 2026-11-12; built and tested 2026-11-12, the owner's click-through open) | Depends on: phase 0 (sign-in, rights), phase 1 (`Parish.ParishSetting` prefixes, the Data Acquisition lookups `StudyLevel`, `Program`, `Occupation`, the photo file pattern), phase 2 (mission parishes) | Legacy pages: Families list, Add / edit family (with the first members), Family transfer, Family history, Families bulk edit, Members list, Add / edit member (photo, sacraments, notes), Archive users (`Doc/Migration/ParishPortal/Inventory/B_profile_people_institutes.md` section 1.F) | New objects: 4 scripts, 3 shared lookups + 7 tables (the relationship lookup and 6 people tables) + 2 table types, 5 procedures, 25 endpoints, 9 routes in 3 modules

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| 3.1 | Families list `families` -> `FamiliesAndMember/GetFamiliesAndMemberAsync`, `DeleteFamiliesDetails` | `[Parish].[GetParishFamilyDetails]`, `[DeleteFamilyDetails]` | `/families` -> `Family/GetFamilies`, `DeleteFamily`; `Parish.usp_Family_Manage` 5, 3 | Tested |
| 3.2 | Add / edit family (+ `add-family-members`) -> `GetFamiliesAndMemberAsyncById`, `GetFamilyandMemberSupportDataAsync`, `SaveFamilyDetails`, `CheckMailExists` | `[GetParishFamilyDetailsbyId]`, `[GetFamilySupportData]`, `[SaveFamilyandMemberDetails]`, `[CheckMailExists]` | `/add-family`, `/edit-family` -> `Family/GetFamily`, `GetFamilyOptions`, `SaveFamily` (members as a table-valued parameter), `UpdateFamily`; `Parish.usp_Family_Manage` 4, 6, 1, 2 | Tested |
| 3.3 | Family transfer (dialog) -> `GetFamilyDioceseSupportDataAsync`, `GetFamilyParishSupportDataAsync`, `GetFamilySubParishSupportDataAsync`, `SaveFamilyHistory` | `[GetFamilySwitchSupportData]`, `[GetFamilyParishSupportData]`, `[GetFamilySubParishSupportData]`, `[SaveParishFamilyHistory]` | Transfer Family dialog -> `FamilyTransfer/GetTransferOptions`, `TransferFamily`; `Parish.usp_FamilyTransfer_Manage` 2, 1 (same diocese, P13) | Tested |
| 3.4 | Family history `family-history-details/:familyId` -> `GetFamilyHistoryDetails` | `[ViewFamilyHistory]` | `/family-history` (id in state) -> `FamilyTransfer/GetFamilyHistory`; `Parish.usp_FamilyTransfer_Manage` 3 | Tested |
| 3.5 | Families bulk edit `families-bulk-edit` -> `BulkUpdate/BulkUpdateSupportDataAsync`, `BulkUpdateAsync` | `[BulkUpdateSupportData]`, `[BulkUpdate]` | `/bulk-edit-families` -> `Family/GetFamilyOptions`, `GetFamilies`, `BulkUpdateFamilies`; `Parish.usp_Family_BulkUpdate` | Tested |
| 3.6 | Members list `members` -> `GetMemberAsync`, `DeleteMemberDetails`, `ArchiveMemberDetails` | `[parish].[GetMemberDetails]`, `[DeleteMemberDetails]`, `[ArchiveUserDetails]` | `/members` -> `Member/GetMembers`, `DeleteMember`, `ArchiveMember`; `Parish.usp_Member_Manage` 5, 3, 7 | Tested |
| 3.7 | Add / edit member `add-member-details/...` -> `GetMemberAsyncById`, `GetMemberSupportDataAsync`, `SaveMemberDetails` (multipart) | `[GetMemberDetailsbyId]`, `[GetMemberSupportData]`, `[SaveParishMemberDetails]` | `/add-member`, `/edit-member` -> `Member/GetMember`, `GetMemberOptions`, `GetMemberPhoto`, `SaveMember`, `UpdateMember` (multipart); `Parish.usp_Member_Manage` 4, 6, 10, 1, 2 | Tested |
| 3.8 | Member notes (dialog) -> `GetUserNotesDetails`, `SaveUserNotesDetails`, `DeleteUserNotesDetails` | `[ManageUserNotesDetails]` | Notes card of the member form -> `MemberNote/GetNotes`, `GetNote`, `SaveNote`, `UpdateNote`, `DeleteNote`; `Parish.usp_MemberNote_Manage` 5, 4, 1, 2, 3 | Tested |
| 3.9 | Archive users `archive-users` -> `GetArchiveMembersAsync`, `ArchiveMemberDetails` | `[ArchiveUserDetails]` (1, 0) | `/archived-members` -> `Member/GetArchivedMembers`, `RestoreMember`; `Parish.usp_Member_Manage` 9, 8 | Tested |
| 3.10 | Tags and sacrament summary endpoints (unused) | - | Dropped (not called by the app) | Dropped |

Dropped: the Staff role on the member form (P17), the Base Community select (P20, phase 7), the Primary Role select (never sent), the separate `add-family-members` page (a dialog on the family form), the cross-diocese transfer (P13, deferred), the "referred" flags of the member list (the sacrament and ministry tables come with their phases), the `CheckMailExists` pre-check (the save reports the duplicate).

## 2. Design

- **Lookups** (`063_dbo_PersonLookups.sql`): `dbo.Prefix` (23), `dbo.BloodGroup` (8), `dbo.Ethnicity` (27) re-seeded with the legacy ids (shared with the staff and religious forms); `Parish.RelationshipType` (10, legacy ids; Daughter is 10).
- **Tables** (`064_Parish_People.sql`): `Parish.CodeCounter` (ParishId, CodeKind 1 family / 2 member / 3 staff, LastNumber); `Parish.Family` (code unique per parish among live rows, e-mail unique among live families, physical and mailing address with `IsMailingSameAsPhysical`, head, mission parish, status with `InactiveOn`, soft delete); `Parish.Member` (parish, family, optional `UserId` -> `dbo.UserDetails`, code unique per parish, profile columns, photo, `HasPortalAccess`, `IsActive`, `IsArchived`, soft delete); `Parish.MemberSacrament` (one row per member, the five free-text blocks); `Parish.MemberNote`; `Parish.FamilyTransfer`; table types `Parish.FamilyMemberType` (the members of a new family) and `Parish.IdType` (the ids of a bulk update).
- **Procedures**: `Parish.usp_Family_Manage` (1 insert with the members in one transaction, the sign-in rows created set-based with the password key, the codes from the counter; 2 update with the status cascade; 3 delete refused while members live; 4 get with the members; 5 list, scoped to the caller's family for role 10; 6 options), `Parish.usp_Family_BulkUpdate` (the filled fields only, table-valued ids), `Parish.usp_FamilyTransfer_Manage` (1 transfer in one transaction, 2 options = the parishes and mission parishes of the diocese, 3 history); `Parish.usp_Member_Manage` (1 insert, 2 update with the sign-in row created / changed and the photo replaced, 3 delete, 4 get with the sacraments, 5 list, 6 options, 7 archive, 8 restore, 9 archived list, 10 photo name), `Parish.usp_MemberNote_Manage` (1 insert, 2 update, 3 delete, 4 get, 5 list of a member). Script `065_Parish_Family.sql`, `066_Parish_Member.sql`.
- **Backend**: `FamilyController` (feature 5), `FamilyTransferController` (feature 5), `MemberController` (feature 6; `GetArchivedMembers` and `RestoreMember` feature 86 on the action), `MemberNoteController` (feature 6). The parish and the caller come from the token; the member save is multipart (photo under `Members/Photos/{guid}{ext}`); a password travels only in a request and is encrypted in SQL Server.
- **Frontend** (`parish` app): `modules/families` (`/families`, `/add-family`, `/edit-family` with the members card and the Add Member dialog on a new family, the Transfer Family dialog on an existing one, `/family-history`, `/bulk-edit-families`), `modules/members` (`/members`, `/add-member`, `/edit-member` with the sacrament sections and the Notes card), `modules/archived-members` (`/archived-members`).

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Parish, user and role ids from the browser; `BulkUpdate` anonymous; any family or member of any parish readable, changeable, deletable by id | the parish and the caller from the token; `[Authorize]` and the feature right on every action; every procedure checks the parish |
| The members of a new family sent as U+25C6-joined strings per column and popped in a `WHILE` loop (shifted columns, truncated two-digit ids) | a table-valued parameter, set-based inserts, one transaction |
| Codes = prefix + count + 1 (duplicates after a delete, no unique index) | a counter per parish and kind; unique index among the live rows |
| The decrypted password returned by the family and member reads; an empty password field overwrote the password; `CHMSRoleId = 10` whatever roles were chosen; `PortalAccess` not set by the family flow | no password in any answer; an empty password keeps the current one; role 10 only; `HasParishPortalAccess` set in every flow |
| Family delete removed every member's account; member delete refused an inactive member with a 500; archive wrote any `IsDeleted` value for any user | family delete refused while members live; the head cannot be deleted or archived; explicit archive / restore with a parish check |
| Lists loaded whole and paged in the browser; eight correlated `EXISTS` per member row, one with a hard-coded user id | paged, sorted and searched in SQL on covering indexes |
| Bulk update emptied the mailing address; inactive families did not deactivate their members' accounts | only the filled fields change; the status cascades both ways |
| Transfer to any parish of any diocese without consent, no transaction, `VARCHAR(255)` feedback | same-diocese transfer in one transaction, history row with the feedback |

## 4. Work breakdown

- [x] Database: scripts 063 to 066 applied twice; volume check (`TEST.md` DB-4)
- [x] Backend, tests, build 0 / 0 (Parish 591 API + 317 Application; solution 3,107)
- [x] End to end: `e2e-phase3.ps1` direct and through the gateway (40 / 40 each)
- [x] Frontend: the three modules, `npm run check`
- [x] Notes in both places, `MAPPING.md`, `TEST.md`, `SUMMARY.md`
- [ ] Owner: browser click-through (`TEST.md` UI-1 to UI-12) and decisions P12 to P20

## 5. Definition of done

The gates of skill section 6 for the nine items; the owner's click-through stays `Not Run` until the owner runs it; decisions P12 to P20 are defaults to confirm.
