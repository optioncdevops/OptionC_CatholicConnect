# Phase 6 - Ministry activity: Activities, Minutes of Meeting, Programs, Groups

State: Testing (database and API Tested on 2026-11-14; frontend built on 2026-11-16 and `npm run check` passes; not run through the gateway and not clicked through) | Depends on: phase 5 (activities and minutes belong to a council, commission, community or association) | Legacy pages: Activities (tab of each ministry), Minutes of Meeting (tab of each ministry), Programs, Groups and group details, Diocese Calendar (Blocked) | New objects: 4 scripts (090 to 093), 6 tables (`Program`, `Activity`, `ActivityOrganizer`, `MinutesOfMeeting`, `MeetingActionItem`, `MeetingAttachment`), 4 procedures (+1 replaced), 25 actions served by 11 controllers (76 routes: 6 activity actions x 5 owners, 9 meeting actions x 4 ministries, 5 program, 5 group), the frontend in `modules/ministries` (activity, meeting and program screens beside the four bodies) and the new `modules/ministry-groups`

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 4.6 | Activities tab, add / edit activity, details `add-parish-activities/...`, `view-activities/:groupId` -> `Activities/*` (5 actions) | `[dbo].[GetActivties]`, `[dbo].[SaveActivties]`, `dbo.Activties`, `dbo.ActivityOrganizedBYXREF` | tab of each ministry -> `{Kind}Activity/*` and `ProgramActivity/*`; `Diocese.Activity`, `Diocese.ActivityOrganizer` | owner feature (19, 20, 21, 22, 41) | API Tested, frontend Migrated 2026-11-16 |
| 4.7 | Minutes of Meeting tab, add / edit / view, PDF print `mom-details`, `add-mom-details/...`, `view-mom-details/...` -> `MinutesOfMeeting/*` (5 actions) | `[Diocese].[ManageDioceseMOMDetails]`, `Diocese.MOMDetails`, `MOMActionItems`, `MOMAttachments` | tab of each ministry -> `{Kind}Meeting/*`; `Diocese.MinutesOfMeeting`, `MeetingActionItem`, `MeetingAttachment` | owner feature (19, 20, 21, 22) | API Tested, frontend Migrated 2026-11-16 (print = browser print view, Q9) |
| 4.9 | Programs list / add / edit `view-program-details` -> `ParishMinistries/GetProgramDetailsAsync`, `SaveProgramDetailsAsync`, `DeleteProgramDetailsAsync` | `[dbo].[ManageProgramDetails]`, `dbo.ProgramDetails` | `/programs` -> `Program/*`; `Diocese.Program` | 41 | API Tested, frontend Migrated 2026-11-16 |
| 4.10 | Groups `/minitries-groups`, group details `View-Ministries-Group-Details/:groupId/:catId` -> `DioceseMinistries/GetMemberMinistrieDetails`, `GetMinistriesDetails` | `[Member].[FetchCouncilMembers]`, `[Diocese].[FetchMemberMinistriesDetails]` | `/ministry-groups` -> `MinistryGroup/*` (read of phase 5 data) | 39 | API Tested, frontend Migrated 2026-11-16 |
| 4.11 | Diocese Calendar `/diocese-google-calendar` | `Diocese.DioceseSetting` | - | 40 | Blocked (Google Calendar, D4) |

The thunk names `GetMinistriesGroupsByUserId` and `GetMinistriesGroupDetails` in the legacy redux file are labels of the two calls above, not extra endpoints.

## 2. Design (decision D16 in `Doc/Migration/DiocesePortal/README.md`)

- **Owner model.** An activity has exactly one owner: a ministry body (association 1, council 2, commission 3, community 4) or a program (owner kind 6): two nullable keys with a CHECK that exactly one is set. Minutes of a meeting belong to a ministry only. Organizers are rows, at least one: ministry organizers are ACTIVE members of that ministry, program organizers are active diocese people (clergy, staff, the administrator). Dates before the ministry's establishment date are refused (-4), an inactive owner takes nothing new (-7). Expenses are `decimal(18,2)`, never negative, sent as a number.
- **Authorization through the owner.** `ActivityControllerBase` and `MeetingControllerBase` (abstract, `[Authorize]`, no `[FeatureAccess]`) hold the actions; one thin derived controller per owner carries `[FeatureAccess(owner feature)]` and the owner kind. The filter is unchanged: GET needs Read Only or Read-Write, other verbs need Read-Write.
- **Delete guards.** Ministry with a live activity or minutes: code -11 of `usp_Ministry_Manage` action 3 (script 093; -4 already meant "joined before establishment" there) -> 409 "This Body Has Activities Or Minutes Of Meeting And Cannot Be Deleted."; program with a live activity: code -4 -> 409.
- **Minutes of Meeting.** Header, action items (JSON array in the save: null keeps, an empty array clears), attachment rows. Attachments: PDF only (extension and the `%PDF-` signature), at most 3,000,000 bytes, at most 5 per meeting (-12), stored under `ApplicationFilePath:Doc_BasePath` in the folder `Meetings` with a generated `{guid}.pdf` name; the client name is kept only as the display name after `Path.GetFileName`; delete only by attachment id of that meeting and diocese, the file removed by the stored name the database returns.
- **Q9 decided:** the legacy PDF print becomes the browser print view of the meeting detail page; no server PDF.
- **Programs:** name unique per diocese among live rows, status 1 Pending / 2 In Progress / 3 Completed (the SQL of script 090; an earlier version of this line said active / completed / cancelled), vision / mission / description up to 500.
- **Groups:** a person sees the ministries where they are an ACTIVE member; `CanEdit` is true for an active Director, President or Vice President of an active body; a ministry the person is not in answers as not found; one paged call per tab (members, activities, minutes).
- **Frontend (built 2026-11-16):** the Activities and Minutes Of Meeting tabs inside the four ministry forms (edit only; each tab calls its own kind's controller, e.g. `CouncilActivity/GetActivities?ownerId=`), the activity, meeting and program screens, and `modules/ministry-groups`. **Change from the plan above:** the activity and meeting code and Programs live in `modules/ministries`, not in modules of their own, because the Activities tab is the same for the four bodies and the program and a module never imports another module (F-1); `ministry-groups` stays a module of its own (it only reads, with its own row types). An activity or meeting is opened on its own page (`/add-activity`, `/edit-activity`, `/add-meeting`, `/edit-meeting`, `/view-meeting`, `/programs`, `/add-program`, `/edit-program`, `/ministry-groups`, `/view-ministry-group`) with the owner and the id in `location.state`; a screen returns to its body with the tab to reopen. Q9: `/view-meeting` has a Print button (the browser print view); the app menu, header and footer carry `print:hidden` (shared `AppLayout.tsx`, all six apps).

## 3. Optimisations

Typed ids instead of comma lists; one transaction for a meeting with its action items; organizers and action items travel as one JSON array; the group page reads with one paged call per tab; list and count paths carry no redundant diocese predicate (the first plan check showed 156,421 reads for page 5,000, 1,073 after the fix).

## 4. Work breakdown

- [x] Database scripts 090 to 093, applied twice to a local SQL Server copy and to the shared development database; plan check at 100,000 rows (`db-plan-090-activity.sql`)
- [x] Backend: Activity, Meeting, Program, MinistryGroup features, tests, build 0 / 0
- [x] Frontend modules, `npm run check` (diocese; the five other apps re-checked after the shared changes)
- [x] `e2e-phase6-activity.ps1` (164 local, 165 shared), `TEST.md` (gateway run and browser click-through not done)
- [ ] `SUMMARY.md`, coverage check (after the frontend)
- [x] Notes in both places (Diocese and Platform backend and database notes), `MAPPING.md`, README decision D16

## 5. Definition of done

Gates 1 to 8 for items 4.6, 4.7, 4.9, 4.10; 4.11 stays Blocked with its reason. Open for Done: the run through the gateway, an owner click-through (a first manual pass of the new pages against the live API is also still to do).
