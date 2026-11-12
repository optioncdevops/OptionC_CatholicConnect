# Parish migration - phases

Source: legacy Parish Portal (`D:\Project\CHMS_SRC`: `Frontend/optionc-parish` + `Backend/OptionC_CHMS/CHMS.API/Areas/Parish` and the shared controllers).
Target: service `Parish` (`Source/Backend/src/Services/Parish`, port 5084, gateway `/parish`), app `parish` (`Source/Frontend/parish`, port 5184), schema `Parish` and shared `dbo` objects in `Source/Database/2.Script`, database `optionccom_parish`.
Rules: `.claude/skills/legacy-migration/SKILL.md` (read first). Analysis, decisions and the item checklist: `Doc/Migration/ParishPortal/` (`README.md` decisions P1 to P27, `MAPPING.md`, `Inventory/0_menu, A to F`).

## Status board

Updated: 2026-11-12. The state words are the ones of the skill (section 3.1). "Closed" means every gate of skill section 6 holds.

| Phase | Name | Items (MAPPING) | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|
| 0 | Foundation: parish sign-in with JWT, session, role switch, change password, menu features and rights, server-side permission check, `ParishId` in the user context, the app wired to the API | 0.1 to 0.9 | **Testing**: scripts 053 to 055 applied twice, 4 endpoints, 29 service + 32 API unit tests, `e2e-phase0.ps1` 37 / 37 direct and 37 / 37 through the gateway; the `parish` app signs in through the Parish API and shows the API menu (every menu entry is "Coming Soon" until its phase); the owner's browser click-through is open (`TEST.md`) | 2026-11-11 | - | [phase-0-foundation](phase-0-foundation) |
| 1 | Administration: User Rights, Data Acquisition, General Settings, My Profile | 1.x | **Testing**: 1.1 User Rights, 1.3 Data Acquisition, 1.2 General Settings and 1.4 My Profile built and tested (scripts 056 to 060 applied twice, 20 endpoints, `e2e-phase1.ps1` 85 / 85 direct and through the gateway, Parish unit tests 286 API + 151 Application, the `parish` app modules `user-rights`, `data-acquisition`, `general-settings` and `profile`; `TEST.md` and `SUMMARY.md` written); the owner's click-through is open (`TEST.md` UI-1 to UI-12) | 2026-11-11 | - | [phase-1-administration](phase-1-administration) |
| 2 | Church profile: Diocese, Vicariate (read), Parish profile, Mission Parishes, Our Pastors | 2.x | **Testing**: 2.1 to 2.7 built and tested (scripts 061 and 062 applied twice, 13 endpoints, `e2e-phase2.ps1` 43 / 43 direct and through the gateway, Parish unit tests 403 API + 221 Application, the `parish` app modules `church-profile`, `parish-profile`, `mission-parishes` and `our-pastors`, the prototype `modules/parishes` removed; `TEST.md` and `SUMMARY.md` written); the pastor history of 2.7 is deferred (no priest history table); the owner's click-through is open (`TEST.md` UI-1 to UI-10) | 2026-11-11 | - | [phase-2-church-profile](phase-2-church-profile) |
| 3 | People: Families, Members, archive, bulk edit, transfer, notes | 3.x | **Testing**: 3.1 to 3.9 built and tested (scripts 063 to 066 applied twice, 25 endpoints, `e2e-phase3.ps1` 41 / 41 direct and through the gateway, Parish unit tests 591 API + 318 Application, the plan check on 10,000 families and 100,000 members, the `parish` app modules `families`, `members` and `archived-members`; `TEST.md` and `SUMMARY.md` written); 3.10 dropped (unused endpoints); the owner's click-through is open (`TEST.md` UI-1 to UI-12) | 2026-11-12 | - | [phase-3-people](phase-3-people) |
| 4 | Staff, Religious Men and Women, Seminarians, Institutes, Institutions, imports | 4.x | **Testing**: designed (decisions P21 to P28, owner answers 2026-11-12: religious people shared through DPCommon in `dbo` for both portals, institutes deferred, staff roles limited); built in steps A Staff, B Religious people, C Institutions, D Imports; **step A done** (script 070, 15 endpoints, `e2e-phase4.ps1` 22 / 22 direct and through the gateway, `modules/staff`, Archive Users with a Staff tab); **step B done** (scripts 071, 072; the DPCommon religious person service; 27 endpoints in each of the Parish and Diocese APIs; `e2e-phase4-religious.ps1` 16 / 16 over both portals; `modules/religious-people` in the `parish` and `diocese` apps; one shared file root, P28); **step C done** (scripts 073, 074; 12 endpoints `Institution` / `InstitutionMember`; `e2e-phase4-institutions.ps1` 15 / 15 direct and through the gateway; `modules/institutions`); **step D done** (script 075; the shared Excel helper in `CatholicConnect.Unified`; 13 endpoints `StaffImport` / `FamilyImport`; `e2e-phase4-imports.ps1` 14 / 14 direct and through the gateway; `modules/staff-import`, `modules/family-import`); `TEST.md` (67 e2e cases, the volume checks) and `SUMMARY.md` written; the owner's click-through UI-1 to UI-14 open | 2026-11-12 | - | [phase-4-people-institutes](phase-4-people-institutes) |
| 5 | Sacramental registers, imports, certificates | 5.x | Not Started | - | - | - |
| 6 | Requests, New Registrations, public registration, notifications | 6.x | Not Started | - | - | - |
| 7 | Ministries, activities, minutes of meeting | 7.x | Not Started | - | - | - |
| 8 | Worship and scheduling | 8.x | Not Started | - | - | - |
| 9 | Communication (announcements, pastor message, newsletters, connect cards, blogs, forums, alerts) | 9.x | Not Started (inventory E open) | - | - | - |
| 10 | Facility management | 10.x | Not Started (inventory E open) | - | - | - |
| 11 | Accounting | 11.x | Not Started (inventory E open) | - | - | - |
| 12 | Church health | 12.x | Not Started (inventory E open) | - | - | - |
| 13 | Dashboard, reports, custom reports, print and export | 13.x | Not Started (inventory F open) | - | - | - |

The phase contents and the legacy menu features of each phase are in `Doc/Migration/ParishPortal/README.md` section 4.

## Where work stands (2026-11-12) and how to resume

- **Inventories:** `0_menu` and `A` to `F` are complete; `MAPPING.md` has rows for every area.
- **Phase 0** is built and tested through the API; the owner's browser click-through (`TEST.md` UI cases) is open.
- **Phase 1** is built and tested (`phase-1-administration/e2e-phase1.ps1`, 85 cases; `TEST.md`, `SUMMARY.md`); the owner's browser click-through is open.
- **Phase 2** is built and tested (`phase-2-church-profile/e2e-phase2.ps1`, 43 cases; `TEST.md`, `SUMMARY.md`); the prototype `modules/parishes` of the `parish` app is gone; the owner's browser click-through is open.
- **Phase 3** is built and tested (`phase-3-people/e2e-phase3.ps1`, 41 cases; `TEST.md`, `SUMMARY.md`); the owner's browser click-through is open.
- **Phase 4** is built and tested in four steps (Staff; the religious people of both portals over DPCommon; Institutions; the staff and families imports): `phase-4-people-institutes/e2e-phase4.ps1` 22, `e2e-phase4-religious.ps1` 16, `e2e-phase4-institutions.ps1` 15, `e2e-phase4-imports.ps1` 14 cases; `TEST.md`, `SUMMARY.md`; Institutes deferred (P23); the owner's browser click-through is open. The next phase is 5 (the sacramental registers, their imports and certificates), analysed in `Inventory/C_sacraments.md`.
- **Nothing is committed to git**; all work is in the working tree (together with the uncommitted ParishAcutis and Diocese work of other sessions: do not revert it).
- No API, gateway or dev server of this work should be left running; stop the listeners on 5084 and 5080 before a build.

### Next steps, in order

1. Verify before trusting (skill section 13): `dotnet build CatholicConnect.slnx --no-incremental` (0 / 0), `dotnet test CatholicConnect.slnx --no-build` (every project passes), `phase-0-foundation/e2e-phase0.ps1`, `phase-1-administration/e2e-phase1.ps1`, `phase-2-church-profile/e2e-phase2.ps1`, `phase-3-people/e2e-phase3.ps1` and the four `phase-4-people-institutes/e2e-phase4*.ps1` against the API (the religious script also needs the Diocese API) (and `-BaseUrl http://localhost:5080/parish` behind the gateway with the API on the `https` profile).
2. Phase 5 (Baptism, Holy Eucharist, Confirmation, Matrimony, Anointing of the Sick, Bereavement and Funerals, their imports and certificates; `MAPPING.md` rows 5.x, `Inventory/C_sacraments.md`): the register prefixes of `Parish.ParishSetting` (phase 1), the members of phase 3, and the import pattern of phase 4 step D (`CatholicConnect.Unified/Excel/ExcelWorkbookHelper`, a pending upload per parish, `ErrorFlags` bits, confirm of the valid rows); the certificate engine is still to choose (Inventory C, Q5).
3. Close-out of each phase: the owner's browser click-through, confirmation of the defaults in `Doc/Migration/ParishPortal/README.md` section 2, then `Closed` only when the gates of the skill (section 6) hold.

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it.
- Every new object goes into `optionccom_parish` through a numbered script in `Source/Database/2.Script` (next free number: **076**; 070 to 075 are phase 4), applied twice and checked with `sqlcmd -C -I -b`.
- No secret in any file (the connection string is in the Parish API user-secrets, `ConnectionStrings:ConnString`); no legacy data is copied (D3).
- Backend: `dotnet build CatholicConnect.slnx --no-incremental` 0 errors / 0 warnings, `dotnet test` all pass. Frontend: `npm run check` in `parish`; a shared file changes in all six apps and stays byte-identical (rule F-15).
- Architecture notes in both places and `Doc/` in the same change (CLAUDE.md "Working agreements").

## Open items (owner decisions and known gaps)

1. The decisions of `Doc/Migration/ParishPortal/README.md` section 2 (P1 to P20) and the questions of its section 6 are defaults, not confirmed by the owner; P5 (no default right for Member, Religious Men, Religious Women) changes what those users see.
2. Sign-in has no lockout or rate limit (the legacy had none); decide the policy before go-live.
3. Forgot / reset password by mail needs SMTP values (mail is off); it is deferred like the Diocese one.
4. `dotnet format --verify-no-changes` reports pre-existing findings in files of other in-flight work (`ParishAcutis` `DioceseRepository.cs` IDE0001, `Core.Tests/PagedQueryDTOValidatorTests.cs` IDE0002); not touched by this phase, reported here.
5. Settled 2026-11-11: the prototype `modules/parishes`, `parishService`, `types/parish.ts` and `mocks/parishes.ts` of the `parish` app were removed with phase 2; the dashboard is an empty state until phase 13.
6. A browser click-through of the sign-in, menu, role switch and "Coming Soon" pages (phase 0 `TEST.md`), of the User Rights, Data Acquisition, General Settings and My Profile pages (phase 1 `TEST.md` UI-1 to UI-12) of the Diocese, Vicariate, Parish, Mission Parishes and Our Pastors pages (phase 2 `TEST.md` UI-1 to UI-10) of the Families, Members and Archived Members pages (phase 3 `TEST.md` UI-1 to UI-12) and of the Staff, Religious, Institutions and import pages (phase 4 `TEST.md` UI-1 to UI-14) is for the owner (`Not Run`).
10. Our Pastors (2.7) shows the current pastor and clergy only; the history of past pastors (legacy `Diocese.PriestHistoryDetailsXref`) waits for the priest history of the Diocese portal. The Diocese page shows no diocese logo or banners (files of the Diocese service). A mission parish delete checks the users and the families attached (item 11).
9. My Profile: the date of birth of the legacy page lives on the member record (`Parish.Member`, phase 3) and is not shown on My Profile yet; the photo is shown on the profile page only until the shared header avatar (six apps) takes a photo.
8. General Settings: the public registration link text (legacy `{CHMSBaseURL}/registeration-form?parish={encrypted id}`) is composed by the public registration of phase 6; the switch is saved now. The legacy 100 x 50 pixel minimum of a banner is not reproduced (type and size are checked); a pixel rule would go into the shared `FileUpload`.
7. Risk 2 of the README is settled by default: parish roles live in `dbo.Role` with `ParishId` (script 056); the legacy hid Pastor (6) and role 35 from the User Rights role list and roles 8, 9, 35 from the Data Acquisition role list, which the new screens do not reproduce (README question 3) - the owner may want them hidden again.
11. Settled 2026-11-12: the deletes of a parish or mission parish refused nothing about families (`Parish.Family`, phase 3); being soft, they passed the foreign keys and left the families on a deleted row (the Diocese parish delete also detached the members' accounts). Every delete path now answers 409 while live families belong to the row: `Parish.usp_MissionParish_Manage` (script 067, "This Mission Parish Has Families And Cannot Be Deleted."), `Diocese.usp_MissionParish_Manage` and `Diocese.usp_Parish_Manage` (script 068), `ParishAcutis.usp_Parish_Manage` (script 069, "This Parish Has Families And Cannot Be Deleted."); scripts applied twice, the four paths checked against the database (`phase-3-people/TEST.md` DB-7), service tests in the three services, `e2e-phase3.ps1` E3-22. The Diocese and Acutis portals changed only by this refusal (owner instruction 2026-11-12: fix the problem).
12. Phase 3 deferrals: the cross-diocese transfer (P13), the Base Community select (P20, phase 7), the "referred" flags of the member list (with the sacrament and ministry phases), the link of the free-text sacrament summary (P16) to the registers of phase 5. The header of script 064 names an `IX_Member_Archived` that the script does not create (the archived list uses `IX_Member_List`); the applied script is left unchanged.
13. Phase 4: the imports read an upload with the OpenXML SDK instead of the BSoft.XlsxForge readers, which grow with the square of the row count (134 s for 10,000 rows); owner to confirm, or keep XlsxForge with about 1,000 to 2,000 rows per file. The fix belongs in the package.
14. Phase 4: the staff search takes 1.1 s on 100,000 staff of one parish (`phase-4-people-institutes/TEST.md` DB-4); no index added for realistic volumes.
15. The dev connection string with its password is committed in the Parish and Diocese `appsettings.Development.json` (since commit 83dc5b2): restore the placeholder and rotate the password (owner).
