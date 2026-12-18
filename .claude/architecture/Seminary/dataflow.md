# Seminary - Data flow

> **Scope:** the data flow of the Seminary portal (API 5089, gateway `/seminary`, app `Source/Frontend/seminary` 5189): which page writes which data, what it becomes in SQL, and which pages, owner portals and other services reflect it. Companion notes: `backend.md`, `database.md`, `frontend.md`, `endpoints.md`, `tests.md` in this folder. Where a note and the code disagree the code wins; the disagreements found are listed in section 7.

## 1. How to read this file

- **Chain** = `Page (route, button) -> endpoint (Controller/Action) -> procedure + ActionId -> table(s) -> appears on Page B because ...`.
- Legend: **W** = the one page that writes the entity; **R** = read-only page that reflects it; `usp_X n` = `Seminary.usp_X_Manage` with `@ActionId = n` (always a `DefaultNumber` member, never a literal); "script NNN" = `Source/Database/2.Script/NNN_*.sql` (numbers are not unique across schemas: grep the name, not only the number).
- Every Seminary request is scoped by the `SeminaryId` claim of the token. There is no cross-seminary read except the owner-portal procedures (section 6).
- Seminary users are NOT `dbo.UserDetails`. They are `Seminary.UserAccount` rows (own password sign-in, JWT audience `CatholicConnect.Clients.Seminary`, claims `SeminaryId`, `StaffId`, `SeminarianId`, `PortalRole`). Source: `Source/Backend/src/Services/Seminary/...API`, `.claude/architecture/Seminary/backend.md`.
- Menu = `Seminary.ModuleFeature` rows (scripts 623, 642, 652) filtered by the user's `ModuleRight`; access to an action is enforced by `FeatureAccessFilter` with permission groups `Administration` and `FormationDecisions`.
- Roles and default rights (script 623/647-651): Admin = features 1-9 Read-Write; Formator = 1, 3, 4, 5, 8, 9 RW and 7 RO; Faculty = 1, 5, 6, 8 RW and 3 RO. Rights are edited on `/staff-rights` (`Staff/SaveUserRights` -> `usp_Staff_Manage` 7).
- Frontend rule: page -> hook -> service -> `httpClient`. Each hook module invalidates only its own key root (`admissionsKeys.all`, `academicsKeys.all`, `evaluationsKeys.all`, `formationKeys.all`, `internshipsKeys.all`, `milestonesKeys.all`, `seminaryProfileKeys.all`, `settingsKeys.all`, staff and seminarian keys). Query `staleTime` is 30 s and there is no refetch on focus, so a page of another module shows the new data after 30 s or a reload (section 7, gotcha 9).

Menu ids (scripts 623/642/652): 1 Dashboard `/`, 2 Admissions `/admissions`, 3 User Details `/user-details` (was Seminarians), 4 Formation `/formation`, 5 Evaluations `/evaluations`, 6 Academics `/academics`, 7 Internships `/internships`, 8 Milestones `/milestones`, 9 Reports `/reports` (page not built), 10 Administration (header), 11 Seminary Profile `/seminary-profile`, 12 Staff Rights `/staff-rights`, 13 Settings `/settings`, 14 Audit Log (`IsActive` 0 since 652). Audience 2 (seminarian self-service): 20 My Home, 21 My Formation, 22 My Evaluations, 23 My Academics - rows exist, pages do not (`PENDING_PAGES` in `modules/portal-shell`, shown as "Not Available Yet").

## 2. Core entities and owners

| Entity | Tables (schema `Seminary` unless said) | The ONE write page (route, action) | Procedure / ActionId | Where else it shows (read only) |
|---|---|---|---|---|
| **Seminary (the institution)** | `Seminary.Seminary` (+ profile columns), `Seminary.CodeCounter` | Created by an OWNER portal (Diocese, Congregation, ParishAcutis), not by this portal. Edited on `/seminary-profile` (`SeminaryProfile/UpdateSeminaryProfile`) | Owner: `usp_OwnerSeminary_Manage` (script 625, 639-641, 651) and `usp_AcutisSeminary_Manage` (636, 638-641). Profile: `usp_SeminaryProfile_Manage` 1 get / 2 update (638-640) | Owner portal Seminaries pages; sign-in `ChooseSeminary`; every page header |
| **Staff and logins** | `Seminary.Staff`, `Seminary.UserAccount`, `Seminary.ModuleRight` | `/add-staff`, `/edit-staff` (W: `Staff/SaveStaff` 1, `UpdateStaff` 2, `EndStaffAccess` 3, `SetStaffPassword` 8, `SetStaffActive` 12, photo 10/11); `/staff-rights` (W: `SaveUserRights` 7) | `usp_Staff_Manage` (latest script 651: roles, details, active, e-mail, confidential) | `/user-details` Staff tab (R, GetStaffList 5, GetStaff 4); formator and director selects (GetStaffOptions 9) on Formation and Admissions |
| **Settings (year levels, grades, master values, setting values)** | `Seminary.YearLevel`, `GradeScale`, `MasterValue`, `Setting` | `/settings` (W) | `usp_Settings_Manage` 1 get, 2 save year level, 3 delete, 4 move, 5 save grade, 6 delete, 7 save master value, 8 delete, 9 save setting values (script 628) | Lookups of Admissions, Academics, Formation, Internships, Milestones (their `Lookups` actions read these tables) |
| **Application (admission)** | `Seminary.Application`, `ApplicationItem` (checklist), `Document` (+ files on disk), `AuditLog` | `/add-application`, `/edit-application`, `/review-application` (W) | `usp_Application_Manage` 1 save, 2 get, 3 list, 4 lookups, 5 duplicates, 6 checklist item, 7 attach document, 8 document link, 9 accept, 10 return, 11 update; counts `usp_Application_Counts` (644). Latest script 866 | `/admissions` list and counts; Dashboard (admissions counts, 643); `/document/{relativePath}` viewer |
| **Seminarian (the person in formation)** | `Seminary.Seminarian`, `StageRecord`, `SeminarianYearLevel`, `FormatorAssignment`, `Document` | Created ONLY by Accept on `/review-application` (chain S2); status edited on `/seminarian-profile` (W: `Seminarian/ChangeStatus` 4) | `usp_Seminarian_Manage` 1/2 get, 3 lookups, 4 change status, 5 document (script 865) | `/user-details` Seminarians tab and `/seminarian-profile`; every module list that joins `Seminarian` |
| **Formation (stages, proposals, decisions)** | `Seminary.StageRecord` (Status 1 Proposed, 2 Current, 3 Completed, 4 Rejected: a proposal is a StageRecord row), `StageMap`, `FormatorAssignment`, `SpiritualDirector`, `StatusChange` (leave, withdrawal, dismissal) | `/formation` (W: propose, approve, reject, assign formator, spiritual director, skip stage, decide leave) | `usp_Formation_Manage` 1 grid, 2 proposals, 3 lookups, 4 checks, 5 propose, 6 approve, 7 reject, 8 assign formator, 9 spiritual director, 10 year levels, 11 skip stage, 12 decide leave (script 879) | `/seminarian-profile` stage history; Dashboard; Milestones eligibility (stage) |
| **Evaluations** | `Seminary.EvaluationTemplate`, `TemplateCriterion`, `EvaluationDimension`, `EvaluationCycle`, `Evaluation`, `EvaluationAnswer`, `ReviewVote`, `Notification` | `/open-cycle`, `/evaluation-details` (W) | `usp_Evaluation_Manage` 1 list, 2 get, 3 lookups, 4 open cycle, 5 save draft, 6 submit, 7 waive self-evaluation, 8 vote, 9 close review, 10 send back, 11 sign, 12 release, 13 correction (script 632) | `/evaluations` list; `/evaluation-report` (browser-printed); Formation propose check (needs a RELEASED evaluation, chain S4) |
| **Academics (courses, enrollments, grades, transcripts)** | `Seminary.AcademicYear`, `Semester`, `Course`, `CourseEnrollment`, `GradeScale`, `TranscriptRelease` | `/academics` and `/course-grades`, `/course-enroll` (W) | `usp_Academics_Manage` 1 lookups, 2 courses, 3 course, 4 lock preview, 5 transcripts, 6 transcript, 7 add semester, 8 add/update course, 9 enroll, 10 remove enrollment, 11 save grades, 12 lock semester, 13 release transcript (script 633) | `/transcript-report` (browser-printed); Formation checks (credit minimums); Dashboard |
| **Internships (placements)** | `Seminary.Site`, `Placement`, `WeeklyLog`, `SupervisorEvaluation`, `SupervisorEvaluationItem` | `/add-placement`, `/edit-placement`, `/placement-details` (W) | `usp_Internship_Manage` 1-11 (script 634) | `/internships` list; Formation checks (unverified whether any rule reads it) |
| **Milestones (candidacy to priesthood) and petitions** | `Seminary.Petition`, `PetitionVote`, `Notification` | `/petition-details`, `/milestones` (W) | `usp_Milestone_Manage` 1-10 (script 635) | `/milestones` list; Formation propose (Vocational Synthesis -> Diaconate needs a petition with Status 7 Received) |
| **Dashboard** | reads only (7 result sets, last 10 `Seminary.AuditLog` rows) | none | `usp_Dashboard_Manage` 1 (script 643) | `/` |
| **Audit** | `Seminary.AuditLog`, `Seminary.Notification` | written by the procedures above; no page writes it | - | Only the Dashboard shows the last 10 audit rows; Audit Log page hidden; no procedure reads `Notification` (gotcha 6) |

Status vocabularies (code, `database.md`): Seminarian.Status 1 Active, 2 On Leave, 3 Withdrawn, 4 Dismissed, 5 Ordained Deacon, 6 Ordained Priest, 7 Closed. Application.Status 1 Draft (unverified name), 3 Ready, 4 Accepted, 5 Returned. Petition.Status 1 Petitioned, 2 Voting, 3 Sent To Sponsor, 4 Called, 5 Deferred, 6 Not Called, 7 Received. Milestone type 1 Candidacy ... 5 Priesthood. Evaluation status 5 Admin Signed, 6 Released (7 also counts as released for Formation).

## 3. Flow chains

**S1. A seminary and its first Admin come into existence (owner portal).** Diocese or Congregation portal > Seminaries page > Add -> `SeminaryController` (6 actions, DPCommon `OwnerSeminaryService`) -> `Seminary.usp_OwnerSeminary_Manage` (625) -> INSERT `Seminary.Seminary`, first `Staff` (Admin) + `UserAccount` + default `ModuleRight` rows (623/647-651). ParishAcutis does the same through its own `SeminaryController` (7 actions) -> `Seminary.usp_AcutisSeminary_Manage` (636). Then the new Admin signs in at the Seminary app `/login` -> `Authentication/SignIn` -> `usp_Authentication_Manage` 1; a user in several seminaries picks one on `/choose-seminary` (ChooseSeminary 2, GetMySeminaries 5, GetSession 3/4). Sources: `.claude/architecture/Seminary/backend.md`, `.claude/architecture/Congregation/dataflow.md` section 6.

**S2. Admissions: application -> seminarian.**
1. `/add-application` -> `Application/SaveApplication` -> `usp_Application_Manage` 1 -> INSERT `Application` + checklist rows (from the seminary's master values). Duplicate check (5) and lookups (4) run before. Sponsor lookup reads `dbo.Diocese` and `dbo.Congregation`.
2. `/edit-application` (11) updates the form; documents attach with 7 (file saved under `{Doc_BasePath}\Seminary\Seminary\Application\Documents\{SeminaryId}\{guid}{ext}`, viewed through a signed link, 8).
3. `/review-application` marks checklist items (6); when all required items are done the Status becomes 3 Ready.
4. **Accept** (9) -> `Seminary.usp_Application_Manage` (866): needs Status 3 (else -11), refuses 4 and 5 (-10); in ONE transaction: `CodeCounter` -> INSERT `Seminarian` (code `SEM-xxxxx`, CurrentStageId, Status 1, `ConsentStatus` from the checklist item CONSENT received) + INSERT `StageRecord` (Status 2) + `SeminarianYearLevel` (current academic year) + optional `FormatorAssignment` + UPDATE `Document.SeminarianId` + `Application` Status 4 + two `AuditLog` rows. **Return** (10) sets Status 5 and `ReturnReason`.
5. Appears on: `/user-details` Seminarians tab and `/seminarian-profile` (Seminarian), `/formation` grid (StageRecord), Dashboard counts. `/admissions` refreshes (own key root); `/user-details` refreshes after 30 s because the keys differ (gotcha 9).

**S3. Staff and rights.** `/add-staff` -> `Staff/SaveStaff` -> `usp_Staff_Manage` 1 -> INSERT `Staff` + `UserAccount` (password set by `SetStaffPassword` 8; e-mail unique per seminary, 650) -> default `ModuleRight` by role. `/staff-rights` -> `SaveUserRights` 7 -> rewrites `ModuleRight` -> next sign-in / session load changes the menu (menu is built server-side from `ModuleFeature` + `ModuleRight`). `EndStaffAccess` 3 and `SetStaffActive` 12 block sign-in. Staff appear in the formator, director and faculty selects of Formation, Admissions, Academics, Evaluations.

**S4. Evaluation cycle (the release dead end).**
1. `/open-cycle` -> `Evaluation/OpenCycle` -> `usp_Evaluation_Manage` 4 -> INSERT cycle + one evaluation per Active seminarian.
2. `/evaluation-details`: Formator saves draft (5) and submits (6); the self-evaluation can be waived (7); faculty vote (8); Admin closes review (9), may send back (10), signs (11) -> status 5 Admin Signed.
3. **Release (12)** needs `Seminarian.ConsentStatus = 1`, the Admin signature, and (`SeminarianReadAt` OR `SeminarianRefused`). **Nothing in any script, C# or frontend sets `SeminarianReadAt` or `SeminarianRefused`** (only 618/632 and the result DTO mention them). They would be set by "My Evaluations" (menu 22), which is not built. So Release is unreachable through the app today (unverified only in the sense that a direct SQL update could set them).
4. Correction (13) amends a released evaluation. `/evaluation-report` prints the evaluation in the browser (`PrintableDocument`); it is not the Report service.
5. Downstream: Formation propose requires a released evaluation (chain S5), so the dead end propagates.

**S5. Formation: stage proposal and decision.**
1. `/formation` grid (1) lists seminarians per stage. `Checks` (4) returns `ProposeBlock` codes 0-6 (0 = can propose; 6 = no released evaluation).
2. Propose (5) -> `usp_Formation_Manage` (879) -> INSERT `StageRecord` with Status 1 Proposed (one per seminarian, `UX_StageRecord_Proposed`). Prerequisites: a released evaluation (status 6 or 7) recommending Advance (1 or 2); credit minimums for Philosophy and Undergraduate Theology (locked academic results, chain S6); before Vocational Synthesis -> Diaconate a petition with Status 7 Received (chain S7).
3. Approve (6) completes the current `StageRecord` (Status 3) and turns the proposed one Current (2); Reject (7) sets it 4 Rejected with the reason; the order rule returns -17 if stages are skipped without Skip Stage (11). Formator (8) and spiritual director (9) are separate people (the procedure rejects the same person in both).
4. Leave requests: `StatusChange` rows (1 Leave Of Absence, 2 Return From Leave, 3 Withdrawal, 4 Dismissal, 5 Readmission; leave needs sponsor approval 0-3) are decided by `DecideLeave` (12); `Seminarian/ChangeStatus` 4 (`/seminarian-profile`) writes the others; either updates `Seminarian.Status`
5. Appears on: `/seminarian-profile` (stage history), `/formation`, Dashboard.
6. Effective state today: because of S4, ProposeBlock 6 blocks proposals except through data created outside the app.

**S6. Academics: semester lock -> credits -> formation.** `/academics` Add Semester (7) -> `Course` add/update (8) -> `/course-enroll` Enroll (9) / Remove (10) -> `/course-grades` Save Grades (11) -> Lock Preview (4) shows what would block (a missing grade blocks the lock unless marked Incomplete) -> Lock Semester (12) -> sets `CreditsEarned` on `CourseEnrollment`; locked results feed the Formation credit check (S5). Release Transcript (13) needs a signed consent form on the seminarian. `/transcript-report` prints in the browser.

**S7. Milestones and petitions.** `/milestones` -> `Milestone/*` -> `usp_Milestone_Manage` (635): raise a petition for a milestone (Candidacy, Lector, Acolyte, Diaconate, Priesthood), faculty vote (Voting), Send To Sponsor, Called / Deferred / Not Called, Received (Status 7). A Diaconate petition at Status 7 unlocks the Vocational Synthesis -> Diaconate proposal (S5). Ordination milestones set `Seminarian.Status` 5 or 6 (unverified exact trigger: read `635_Seminary_Milestone_Manage.sql`). The sponsor acknowledgment step is not built (`database.md`).

**S8. Internships.** `/add-placement` -> `Internship/SavePlacement` -> `usp_Internship_Manage` (634) -> INSERT placement for a seminarian; evaluation of the placement through `/placement-details`. The supervisor token endpoint (a link for an outside supervisor) is not built.

**S9. Dashboard.** `/` -> `Dashboard/GetDashboard` -> `usp_Dashboard_Manage` 1 (643): 7 result sets (counts by status, admissions funnel, formation by stage, pending evaluations/petitions, last 10 `AuditLog` rows). It reads only; nothing is cached server-side.

## 4. Dependencies, prerequisites and setup order

Per environment (database `optionccom_parish`, folder `Source/Database/2.Script`, apply in numeric order; the notes record 612-635 applied to dev 2026-12-01 and 644-652, 864-866, 879 applied to dev later; 643 was "not applied" in one note, so check):

1. Platform tables the seminary reads: `dbo.Diocese`, `dbo.Congregation` (sponsors), `dbo.Institution` (script 624 must be RE-RUN after the Institution scripts 796-814 are applied: unverified whether that has happened).
2. Seminary schema scripts 612-635 (tables, menu, rights, procedures), then 636-641 (owner and Acutis procedures), 642-652 (menu renames, staff, applications), 864-866, 879.
3. Create a seminary from an owner portal (S1); sign in as its Admin; fill `/seminary-profile` and `/settings` (year levels, grades, master values: the Admissions checklist and Formation stages need them).
4. Add staff (S3) and rights; then admissions (S2) -> seminarians; then evaluations, academics, formation, milestones, internships in any order.
5. Files: `ApplicationFilePath:Doc_BasePath` must be set (papers under `{Doc_BasePath}\Seminary\Seminary\Application\Documents`, staff photos under `{Doc_BasePath}\Seminary\StaffPhotos`; the notes show `D:\CatholicConnectData\...` as the dev value). No default; an empty value fails the upload.
6. Gateway route `/seminary` -> 5089; JWT audience `CatholicConnect.Clients.Seminary` must be in the service settings; CORS includes the app origin 5189.

## 5. Where do I add X

| I want to add or change ... | Do this |
|---|---|
| A new field on the application form | Column via numbered script on `Seminary.Application`; extend `usp_Application_Manage` actions 1, 2, 11 (and 3 if listed); `Params.Application`; DTO + validator; `admissions` form page; tests in `API.Tests/Validators/Admissions` |
| A new checklist item or lookup value | Settings master value on `/settings` (data), not code, unless it changes accept rules (866 uses the CONSENT item) |
| A new stage rule for proposals | `usp_Formation_Manage` 4 (Checks) and 5 (Propose) plus the `ProposeBlock` code list in the Formation service and frontend messages; update `database.md` |
| A new evaluation section | `usp_Evaluation_Manage` 5/6 and the Evaluation form pages; keep the release rule (12) in mind |
| A new menu page | Insert a `Seminary.ModuleFeature` row (numbered script; never edit 623/642/652), default `ModuleRight` rows by role, route in the module, `PENDING_PAGES` entry removal in `portal-shell` |
| A new seminarian self-service page (My Evaluations etc.) | Needs new endpoints with `SeminarianId` from the token; My Evaluations is also what unlocks Release (S4) |
| A printable report | Existing pattern is browser print with `PrintableDocument` (`/transcript-report`, `/evaluation-report`); the Report service (5088) has no Seminary report |
| A new owner-side seminary field | `usp_OwnerSeminary_Manage` and `usp_AcutisSeminary_Manage` and BOTH owner controllers (Diocese/Congregation via DPCommon, ParishAcutis) |
| A new endpoint | `.claude/skills/backend-api-standards/SKILL.md`; ActionId = next `DefaultNumber`, in order; tests; update `endpoints.md` and `Platform/backend.md` |

## 6. Cross-service links

- **Sign-in:** independent of CFR and `dbo.UserDetails`; no SSO. Seminary users cannot sign in to other portals with these accounts (and vice versa).
- **Owner portals:** Diocese and Congregation call `Seminary.usp_OwnerSeminary_Manage` through DPCommon `OwnerSeminaryService` (6 actions); ParishAcutis calls `Seminary.usp_AcutisSeminary_Manage` (7 actions). These are the only callers of Seminary procedures outside the Seminary API.
- **dbo reads:** `dbo.Diocese`, `dbo.Congregation` (sponsor lookups in Admissions), `dbo.Institution` (owner linkage, unverified).
- **Files:** under `Doc_BasePath\Seminary` (not DPCommon). Nothing in DPCommon portal folders is read.
- **Report service (5088):** not called by Seminary. **JobPortal:** no link. **AIAssistant:** the AI knowledge catalog covers only Diocese and Parish portals (CLAUDE.md), not Seminary.
- **Frontend:** `seminary` is on the Seminary API but outside the byte-identical F-15 set; it follows `diocese` (CLAUDE.md).

## 7. Gotchas (proving file)

1. **Evaluation release is unreachable** (S4): `SeminarianReadAt` and `SeminarianRefused` are never set; `Source/Database/2.Script/632_Seminary_Evaluation_Manage.sql` (ActionId 12) vs no writer anywhere.
2. **Proposals are effectively blocked** by 1 (ProposeBlock 6): `879_Seminary_Formation_StageOrder.sql`.
3. **Accept needs a Ready application** and is one transaction: a failure leaves no seminarian (`866_Seminary_Application_FamilyAndEdit.sql`).
4. **ConsentStatus** is copied from the checklist item at accept time; changing the checklist later does not update the seminarian, and Release / Transcript release read the seminarian value.
5. **Frontend note is stale:** `frontend.md` says the app is a prototype on mock data; the code calls 12 Seminary controllers through hooks and services (`Source/Frontend/seminary/src/modules/*/services`). Trust the code.
6. **`Seminary.Notification` is write-only:** rows are written by Formation, Evaluation, Academics, Internship and Milestone procedures; no procedure reads them and the app has no bell.
7. **Menu rename history:** ids 3 and 12 changed names in 642/652 (User Details, Staff Rights); old names in docs mean the same rows. `/seminarians` redirects to `/user-details`.
8. **Pending pages** (Reports 9, Audit Log 14, My Home/Formation/Evaluations/Academics 20-23) show "Not Available Yet"; menu rows exist.
9. **Cross-module staleness:** accepting an application invalidates only `admissionsKeys`; `/user-details` and `/formation` can show old data for up to 30 s (hook files per module under `Source/Frontend/seminary/src/modules/*/hooks`).
10. **Script numbers repeat across schemas** (for example 796 and 881); apply by file name and do not re-run an applied script (`database-change` skill).
11. **Transcript and evaluation reports are browser prints**, so they depend on the user's browser and are not stored.
12. **Unverified:** the applied state of 643 and 864-866/879 on environments other than dev; exact ordination trigger in S7.
