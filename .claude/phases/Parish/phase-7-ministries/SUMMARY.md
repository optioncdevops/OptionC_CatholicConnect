# Phase 7 - summary

## Result

Phase 7 (councils, associations, communities, base communities, programs, activities with the calendar, minutes of meeting, the Groups page) is built and tested against the development database, direct and through the gateway, in five steps on 2026-11-13. State: **Testing**; the owner's browser click-through (`TEST.md` UI-1 to UI-6) and the confirmation of the defaults P39 to P45 (README questions 23 to 29) are open. 7.3 (commissions) and 7.5 (the association process tracking) are dropped.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 5 | `083_Parish_Ministry.sql`, `084_Parish_BaseCommunityProgram.sql`, `085_Parish_Activity.sql`, `086_Parish_Meeting.sql`, `087_Parish_MyMinistry.sql` |
| Tables | 9 (+1 column) | `Parish.Ministry`, `Parish.MinistryMember`, `Parish.BaseCommunity`, `Parish.ParishProgram`, `Parish.Activity`, `Parish.ActivityOrganizer`, `Parish.Meeting`, `Parish.MeetingActionItem`, `Parish.MeetingAttachment`; `Parish.Family.BaseCommunityId` |
| Table types | 1 | `Parish.MeetingActionItemType` |
| Procedures | 7 new, 2 re-created | `usp_Ministry_Manage` (1 to 6), `usp_MinistryMember_Manage` (1 to 5), `usp_BaseCommunity_Manage` (1 to 8), `usp_ParishProgram_Manage` (1 to 5), `usp_Activity_Manage` (1 to 7), `usp_Meeting_Manage` (1 to 9), `usp_MyMinistry_Get` (1 to 6); version 2 of `usp_Family_Manage` and `usp_FamilyTransfer_Manage` |
| Endpoints | 119 | Council, Association, Community 12 each (A); BaseCommunity 8, ParishProgram 5 (B); Activity 7 and five parent activity controllers 6 each (C); CouncilMeeting, AssociationMeeting, CommunityMeeting 9 each (D); MyMinistry 6 (E); the Parish API now has 347 |
| Unit tests | +748 API, +162 Application | Parish 2,530 + 1,059; solution 6,068 |
| E2E | 43 cases in 5 scripts | ministries 9, base communities and programs 8, activities 9, meetings 9, my ministries 8; phase 3 41 / 41 again |
| Frontend | 6 modules, 1 shared change | `modules/ministries`, `modules/base-communities`, `modules/programs`, `modules/activities`, `modules/meetings`, `modules/my-ministries`; the family form's Base Community select; `toInputDateTime` in `dateFormat.ts` of the six apps; 41 placeholder paths left |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings after every step.
- `dotnet test CatholicConnect.slnx --no-build`: every project passes, 6,068 tests.
- Scripts 083 to 087 applied twice each; `check_083` to `check_087` all PASS (rolled back); the volume checks in the script headers.
- The five e2e scripts pass direct and through the gateway (`TEST.md` section 3); `e2e-phase3.ps1` 41 / 41 after the family procedures were re-created.
- `npm run check`: `parish` (84 tests) and the other five apps for the shared change; zero lint warnings.

## Differences from the plan

- Step E needed a script after all (087: one read procedure and an index), not "no table" only.
- One abstract controller per feature with thin kind controllers (ministries, activities, meetings), so each kind carries its own menu right (P42, P44); the legacy had three copies of the ministry pages and one anonymous controller per area.
- Program activities are headed by ministries like church activities; the legacy Ministry Type and Ministry selects of the program form are dropped; commission, institute and institution activities are not offered (P43).
- The meeting print is a page of the app (`/print-meeting`, `PrintableDocument`), not the RDLC PDF (P29). The meeting attachments are sent after the meeting is saved, one request per file.
- The Groups page reads the minutes and their attachments through its own controller (feature 102), so a member does not need the Council, Associations or Communities right; Edit on a card follows the write right of the kind (P45).
- `toInputDateTime` became a shared converter (six apps) instead of a second copy in the meetings module.

## Legacy defects fixed / not reproduced

- Anonymous controllers (ministries, base communities, minutes of meeting, Groups) and the parish taken from the browser: every action needs the menu right, the parish and the user are the token's.
- Members, organisers and action items kept as comma lists, re-inserted in `WHILE` loops without a transaction: one row each, sets replaced in one transaction.
- Deletes and reads by bare id across parishes (activities AC-3, minutes M-4, Groups detail): scoped to the parish and kind, and to the member on Groups.
- Activity start time as text (AC-6), organisers matched with `LIKE` over a list (AC-2): a date-time and real keys.
- Minutes attachments in the public `wwwroot`, client file names used to delete files, the folder path stored in each row, no type, size or count check (M-1, M-2, M-5): server-chosen names under `Doc_BasePath`, a PDF by signature, 3 MB, five per meeting, only the removed row's file deleted.
- Duplicate checks that ignored the parish: per parish (and per ministry, per parent and day).

## Not done / deferred

- Commissions and the association process tracking (dropped, P39, P40).
- Institute and institution activities (P43).

## Open items

- README questions 23 to 29 (defaults P39 to P45).
- The owner's browser click-through (`TEST.md` UI-1 to UI-6).
- The theme drift of event-acutis, event and donor (reported since phase 5) remains.

## Next phase

Phase 8 (worship and scheduling: mass schedule, liturgy calendar, worship services, templates and settings, schedule items, teams and roles, rehearsals, song library, mass requests, daily readings), from Inventory D part II and `MAPPING.md` rows 8.x.
