# Phase 7 - Ministries, base communities, programs, activities, meetings

State: Testing (started 2026-11-13; built and tested 2026-11-13, the owner's click-through open) | Depends on: phase 0 (rights), phase 3 (members, families), phase 4 step C (the person search `Parish.usp_Person_Search`, `dbo.ManagementRole`), phase 6 (`Parish.Notification`) | Legacy pages: `council`, `groups-association`, `communities`, `basic-ecclesial-community`, `minitries-groups`, `view-program-details`, `parish-activities`, `mom-details` and their add / edit / view pages (`Doc/Migration/ParishPortal/Inventory/D_ministries_worship.md` Part I) | Decisions: README section 2 (P39 to P42 below are defaults taken from the recommendations of Inventory D section 7; their questions are README section 6 items 23 to 26)

## 1. Scope (items)

| Item | Old page / API | New | Step | State |
|---|---|---|---|---|
| 7.1 | Council (`CouncilManagement/*`, `GroupsAndAssociation/GetMemberAndRoles`) | `/councils`, `/add-council`, `/edit-council` -> `Council/*` | A | Tested |
| 7.2 | Associations (`GroupsAndAssociation/*`) | `/associations`, `/add-association`, `/edit-association` -> `Association/*` | A | Tested |
| 7.3 | Association process tracking (unreachable, 0 rows) | - | - | Dropped |
| 7.4 | Communities (`ParishMinistries/*Community*`) | `/communities`, `/add-community`, `/edit-community` -> `Community/*` | A | Tested |
| 7.5 | Commissions (menu deleted, routes commented) | - | - | Dropped |
| 7.6 | Base Community (`BasicEcclesialCommunity/*`) | `/base-communities`, `/add-base-community`, `/edit-base-community` -> `BaseCommunity/*`; the Base Community select of the family form (P20) | B | Tested |
| 7.7 | Groups (the signed-in user's ministries, `DioceseMinistries/GetParishMemberMinistrieDetails`, `GetMinistriesDetails`) | `/ministry-groups`, `/ministry-group`, `/ministry-group-meeting` -> `MyMinistry/*` | E | Tested |
| 7.8 | Programs (`ParishMinistries/*ProgramDetails*`) | `/programs`, `/add-program`, `/edit-program` -> `ParishProgram/*` (the name `Program` is the Data Acquisition study program) | B | Tested |
| 7.9 | Activities (`Activities/*`) | `/activities` (calendar and server-paged grid), the Activities tab of each ministry, base community and program | C | Tested |
| 7.10 | Minutes of meeting (`MinutesOfMeeting/*`) | the Meetings tab of each council, association and community, a print page | D | Tested |

## 2. Design

### Decisions (defaults, owner to confirm)
- **P39 One ministry table.** Council (kind 2), association (1) and community (4), the legacy type numbers, share `Parish.Ministry` and `Parish.MinistryMember` and one service; three thin controllers (`Council`, `Association`, `Community`) over a shared abstract `MinistryControllerBase` fix the kind and carry their own menu feature (40, 42, 43), the religious-people pattern of phase 4. Base communities and programs keep their own tables (other fields, no member list).
- **P40 Dropped:** commissions and the association process tracking (dead in the legacy parish app).
- **P41 Member picker:** the Allow Priest/Nun, Allow Staff, Allow Member flags (stored, never applied) are dropped; a ministry member is a person of the parish of the institution office-bearer types (10 member, 6 pastor of the diocese, 8 / 9 religious), found with `Parish.usp_Person_Search`; the roles are `dbo.ManagementRole` (the same eight names as the legacy `dbo.Roles` type 3).
- **P42 Who edits:** the menu right of the ministry kind only (no office-bearer rule); an inactive ministry keeps its members, activities and meetings read only (the legacy page rule, now on the server).

### Step A - councils, associations, communities (script 083)
- `Parish.Ministry` (Id, ParishId, Kind 1 / 2 / 4, Name nvarchar(100), EstablishedOn, IsActive, Vision / Mission / Description nvarchar(500), soft delete, audit; `UX_Ministry_Name (ParishId, Kind, Name)` live, `IX_Ministry_List`).
- `Parish.MinistryMember` (the institution member shape: PersonType with MemberId / UserId / ReligiousPersonId, ManagementRoleId, DateFrom (joining), DateTo (exit), Status 1 Active / 2 Inactive / 3 Exit with the exit date exactly when the status is Exit, soft delete, audit; one live row per ministry, role and person).
- `Parish.usp_Ministry_Manage` 1 insert, 2 update, 3 delete (with the members), 4 get (with the counts), 5 list (paged; the directors and the active member count), 6 options; `Parish.usp_MinistryMember_Manage` 1 to 5 (refused while the ministry is inactive); the person search reused.
- API: 12 actions per kind (`GetMinistries`, `GetMinistry`, `GetMinistryOptions`, `SaveMinistry`, `UpdateMinistry`, `DeleteMinistry`, `GetMinistryMembers`, `GetMinistryMember`, `SearchMinistryPeople`, `SaveMinistryMember`, `UpdateMinistryMember`, `DeleteMinistryMember`).
- Frontend: `modules/ministries` with one list page and one form page serving the three kinds by route (members card with a dialog), and later the Activities and Meetings tabs.

### Step B - base communities and programs (script 084)
`Parish.BaseCommunity` (name, area covered, president (a head of one of its families), date established, status, description) with `Parish.Family.BaseCommunityId` (the family form select of P20); delete refused while families use it. `Parish.ParishProgram` (name, date, status Pending / In Progress / Completed, vision, mission, description).

### Step C - activities (script 085)
`Parish.Activity` (the parish (church activity) or one ministry, base community or program: `ParentKind` + `ParentId`; title, start, status, scope, sponsored by, participants men / women / children, expenses, results) and `Parish.ActivityOrganizer` (the ministries heading a church activity, or the people heading a ministry activity); the calendar by month; the server-paged grid.
Detailed design (2026-11-13, from Inventory D 1.8; defaults P43 and P44 recorded in the README):
- `ParentKind`: 0 church (no parent), 1 association, 2 council, 4 community (`Parish.Ministry` of that kind), 5 base community, 6 program; the legacy types 3 commission, 7 institute and 8 institution are not offered (dropped or deferred with their pages). `StartsAt datetime2(0)` replaces the text start time (AC-6). Status 1 Planned, 2 Pending, 3 In Progress, 4 Completed, 5 Postponed, 6 Cancelled, or NULL ("Yet To Start").
- Headed By (`Parish.ActivityOrganizer`, one row per organiser, no comma lists, AC-2): a church or program activity is headed by active ministries of the parish (councils, associations, communities: `MinistryId`); a ministry activity by its active members (`MinistryMemberId`); a base community activity by members of its families (`MemberId`). P43: the program activity's extra Ministry Type and Ministry selects of the legacy form are dropped; it is headed by ministries like a church activity.
- Rules on the server: the parent is a live row of the parish (and active, P42 for ministries); the start is not before the parent's establishment date; the same title on the same day for the same parent is refused (AC-4: the row itself excluded on an update); the organisers belong to the parent; deletes are scoped to the parish (AC-3).
- The ministries pattern again (P44): an abstract `ActivityControllerBase` (list by parent, get, the Headed By choices, add, update, delete) with thin controllers that fix the parent kind and carry the parent page's feature: `ActivityController` (church, feature 98, plus the month calendar of every kind), `CouncilActivityController` (40), `AssociationActivityController` (42), `CommunityActivityController` (43), `BaseCommunityActivityController` (44), `ProgramActivityController` (106). A role with the Council menu but not the Activities menu still manages the council's activities, as in the legacy tab; the server checks the parent page's right.

### Step D - meetings (script 086)
`Parish.Meeting`, `Parish.MeetingActionItem`, `Parish.MeetingAttachment` (PDF files under `Doc_BasePath`, type, size and count checked on the server, served by an action, never by a public path); a print page instead of the RDLC PDF (P29).

Detailed design (2026-11-13, from Inventory D 1.9): the ministries pattern again (P44): an abstract `MeetingControllerBase` (list of one ministry, get, the ministry and responsible choices, add, update, delete, upload, download and remove an attachment) with `CouncilMeetingController` (40), `AssociationMeetingController` (42), `CommunityMeetingController` (43). The name is unique per ministry among the live meetings; the end is not before the start; the attendees 0 to 9999; the texts nvarchar(max) bounded at 20,000 characters by the validator; at most 50 action items, each with an active member row of the ministry as the responsible person (an int key, not the legacy `CAST(... AS BIGINT)`) and a deadline, replaced as a set. Attachments as the General Settings banners: a PDF by signature, at most 3 MB, at most 5 per meeting (the legacy limits, now on the server), stored under `Meetings/Attachments` with a GUID name, downloaded by id; a deleted meeting keeps its files (soft delete). The frontend sends the chosen files one by one after the meeting is saved.

### Step E - my ministries (script 087, no table)
The ministries in which the signed-in user is an active member, with the read-only detail.

Detailed design (2026-11-13, from Inventory D 1.6 and the legacy `MinistriesGroups.jsx` / `ViewMinistriesGroupDetails.jsx`): one read procedure `Parish.usp_MyMinistry_Get` (1 the cards, 2 one ministry with its member rows, 3 a page of its activities, 4 a page of its meetings, 5 one meeting, 6 an attachment file) and the index `IX_MinistryMember_Person`; `MyMinistryController` with feature 102 (Groups, read only). The caller is the token's user: a parishioner through the `Parish.Member` that carries the user, a pastor through a PersonType 6 row (a religious person has no sign-in in this system, so the legacy "religious" branch has nobody to match). Every read of one ministry answers as if it did not exist unless the caller holds an active member row of it (the legacy read any id). The activities and meetings are server-paged (the legacy loaded all). The card's Edit button opens the ministry form only for a role with the write right on that kind and an active ministry (the legacy showed it to role 1 only; the form's own right decides).
## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Three copies of the same table pair and pages | one table pair, one service, one page per kind by route |
| Members deleted and re-inserted from comma lists in a `WHILE` loop, no transaction | one member row per call, keyed, with its rules in SQL |
| Lists fetched whole, paged in the browser | server paging, search and sort |
| Reads and deletes by bare id, anonymous controllers, parish from the browser | the token's parish on every call, feature rights on the server |
| Attachments in the public `wwwroot`, client file names used to delete files | files under `Doc_BasePath` with server names, served by an action |

## 4. Work breakdown

- [x] Step A: script 083, backend, tests, e2e, frontend, notes (2026-11-13: 083 applied twice, plan checked; 36 endpoints over 3 controllers; +167 API and +30 Application tests; e2e 9 / 9 direct and through the gateway; `modules/ministries`; MAPPING 7.1, 7.2, 7.4 Tested)
- [x] Step B: script 084, backend, tests, e2e, frontend, notes (2026-11-13: 084 applied, plan checked (the family index filter corrected); 13 endpoints and the family Base Community select; +116 API and +45 Application tests; e2e 8 / 8 direct and through the gateway, phase 3 41 / 41; `modules/base-communities`, `modules/programs`; MAPPING 7.6, 7.8 Tested)
- [x] Step C: script 085, backend, tests, e2e, frontend, notes (2026-11-13: 085 applied twice, plan checked; 37 endpoints over six controllers; +197 API and +23 Application tests; e2e 9 / 9 direct and through the gateway; `modules/activities`; MAPPING 7.9 Tested)
- [x] Step D: script 086, backend, tests, e2e, frontend, notes (2026-11-13: 086 applied twice, plan checked (the list index re-keyed with the tie-breaker); 27 endpoints over three controllers; +202 API and +49 Application tests; e2e 9 / 9 direct and through the gateway, no file left in the folder; `modules/meetings` with the print page; `toInputDateTime` moved to the shared `dateFormat` in the six apps; MAPPING 7.10 Tested)
- [x] Step E: script 087, backend, tests, e2e, frontend, notes (2026-11-13: 087 applied twice, row and plan checked; `MyMinistryController` 6 reads (feature 102); +66 API and +15 Application tests; e2e 8 / 8 direct and through the gateway; `modules/my-ministries`, `ministry-groups` removed from the placeholder paths (41 left); MAPPING 7.7 Tested)
- [x] `TEST.md`, `SUMMARY.md` (2026-11-13)

## 5. Definition of done
The gates of the legacy-migration skill (section 6): MAPPING rows final; scripts applied twice, plans checked; build 0 / 0 and every test passing; `npm run check` in every app touched; the e2e scripts passing direct and through the gateway; the coverage check; notes in both places; no secret in any file.
