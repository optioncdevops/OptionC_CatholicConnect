# Parish Service - Data flow

> **Scope:** the data flow of the Parish portal (API port 5084, gateway prefix `/parish`, app `Source/Frontend/parish`): which page writes an entity, which procedure and tables it touches, and every page, report, dashboard, certificate, notification, other service or the AI chat that reflects it. Built 2026-12-17 by reading the code (frontend `src/modules/*`, `Source/Backend/src/Services/Parish`, the highest-numbered script of each procedure in `Source/Database/2.Script`). Companions: `pages.md` (page inventory), `objects.md` (tables and procedures), `endpoints.md` (endpoint table), `backend.md`, `database.md`, `frontend.md`. If the code and this note disagree, the code wins: fix the note.

## 1. How to read this file

Section 2 says who OWNS each entity (the one write page and its procedure). Section 3 follows each business process page by page. Sections 4 to 5 are the prerequisites and a "where do I add X" table; 6 the other services; 7 the surprises. A page is named `route (menu title)`.

**Legend.** `W` = write page (the only page that creates or edits the entity); `R` = read page (shows it, never writes it). `usp X#n` = `Parish.usp_X_Manage` with `@ActionId` n (the ActionId is `(int)DefaultNumber.X` in the repository, `Infrastructure/Repositories/{Feature}`). `->` = flows to. `F4` = a Member (role 10) who is not Head of Family sees own entries only; the Head sees the family's. Access: `RW` Read/Write, `RO` Read Only (`Parish.ModuleRight.AccessRight` 1 / 2; none = Deny). Rights rule everywhere: GET/HEAD need RO or RW, any other verb RW unless the action says `ReadIsEnough`/`WriteRequired` (`API/Security/FeatureAccessAttribute.cs`). Scope everywhere: the parish is `UserContextData.ParishId` from the token, never from a request (`backend.md` section 3, "Scope and audit"). Frontend app root `Source/Frontend/parish/src/modules` is written `m/`.

## 2. Core entities and their owners

### 2.1 People and households

| Entity | Tables | W page | Procedure (ActionIds) | R pages and consumers |
|---|---|---|---|---|
| Family | `Parish.Family` (+ `Parish.CodeCounter` for the code) | `/add-family`, `/edit-family` (Families); `/bulk-edit-families`; `/import-families`; approval on `/registrations`; formation/transfer move it | `usp Family#1 add, 2 update, 3 delete, 4 get, 5 list, 6 options, 7 households`; `usp Family_BulkUpdate`; `usp FamilyImport#1..7` | `/families`, `/family-history`, `/family-head-report`, `/household-details`, member form, Community Directory, `/family-profile`, reports (Family Statistics, Mailing Labels, Birthday), dashboard figure Families, `/parish-360`, `/cluster-dashboard`, AI `GetFamilyStatistics` |
| Member (parishioner) | `Parish.Member`, `Parish.MemberSacrament` (free-text sacrament summary, not the registers), `dbo.UserDetails` + `dbo.UserRole` when Portal Access is on | `/add-member`, `/edit-member` (Members); added with a family; approved registration; imports | `usp Member#1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options, 7 archive, 8 restore, 9 archived list, 10 photo` | `/members`, `/archived-members`, all register pickers (`usp SacramentMember_Get`, `usp Person_Search`), ministry member picker, member reports, mass requests, Community Directory, `/family-profile`, `/my-family` pages |
| Member note | `Parish.MemberNote` | member form Notes card (edit only) | `usp MemberNote_Manage` | Member Notes report `/member-notes-report` (`usp Report_Member#4`) |
| Head of Family | `Parish.Family.HeadMemberId`; history `Parish.FamilyHeadHistory`, membership periods `Parish.FamilyMembership` (written by triggers `TR_Family_HeadHistory`, `TR_Member_FamilyMembership`, script 748) | `/edit-family` "Change Head Of Family" (not the family save) | `usp FamilyHead#1 eligible, 2 change, 3 history, 4 correction report` | `/family-history`, `/family-head-report`, Family Transfer rules, Community Directory |
| Household | `Parish.Household`, `Parish.HouseholdFamily` (period rows, `EndedOn NULL` = current); trigger `TR_Family_Household` removes a transferred or deleted family | `/add-household`, `/edit-household`, `/household-details`; `/add-family` with "Create As Household" | `usp Household#1 add, 2 update, 3 delete, 4 details, 5 list, 6 options, 7 family choices, 8 head candidates, 9 associate, 10 remove, 11 change head, 12 set status` | `/households`, `/family-profile` Household card, `/my-household` (Head of Household), `Family/GetFamilyHouseholds` |
| Staff | `Parish.Staff`, `Parish.UserProfile`, `dbo.UserDetails`, `dbo.UserRole` | `/add-staff`, `/edit-staff`; `/import-staff` | `usp Staff#1..10` (as Member), `usp StaffImport#1..6`, `usp StaffNote_Manage` | `/staff`, `/archived-members` Staff tab, Community Directory Parish Staff, `/parish` Staff Directory, mailing labels, user role pick |
| Religious people (men, women, seminarians) | `dbo.ReligiousPerson` (shared with Diocese and Congregation, DPCommon service) | `/add-religious-man`, `-woman`, `-seminarian` | DPCommon `ReligiousPersonService` (no Parish procedure) | `/religious-men`, `/religious-women`, `/seminarians`, ministry member picker (`Person_Search`), Member Directories report |
| Registration (pending) | `Parish.Registration`, `Parish.RegistrationMember` | public `/register-family?key=`, `/register-member?key=` (anonymous); `/family-profile` Add Family Member (Head); decided on `/registrations` | `usp Registration#1 submit, 2 approve, 3 reject, 4 get, 5 list, 6 public form, 7 link, 8 family search, 9 add member request, 10 my requests, 11 options` | `/registrations` tabs Family Requests, Member Requests; bell of the parish pastor |

### 2.2 Sacraments and certificates

| Entity | Tables | W page | Procedure | R pages and consumers |
|---|---|---|---|---|
| Baptism, First Holy Communion (Eucharist), Confirmation, Matrimony, Anointing, Funeral entries | `Parish.Baptism`, `Parish.Eucharist`, `Parish.Confirmation`, `Parish.Matrimony`, `Parish.AnointingOfTheSick`, `Parish.Funeral` | `/add-baptism` `/edit-baptism`, `/add-eucharist`, `/add-confirmation`, `/add-matrimony`, `/add-anointing`, `/add-funeral` (+ their `/edit-*`); register imports `/import-baptism` etc. | `usp {Register}#1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options, 7 certificate` (Anointing 1-6); `usp SacramentImport_Manage`, `BaptismImport/*` etc. | register lists, `/baptism-certificate` etc. (browser print), reports `/baptism-report`..`/funeral-report` (`usp Report_Sacrament#1..5`) and their certificate viewers (Report API), `/audit-report` (`usp AuditReport_Yearly`), `/sacramental-records` (member portal, `usp SacramentalRecord#1..3`), `/family-profile` Sacramental Status, `/parish-360` latest entries, `/cluster-dashboard` |
| Certificate request | `Parish.CertificateRequest`, `Parish.CertificateRequestItem` (Status 1 Pending, 2 Approved, 3 Rejected, 4 Viewed, 5 Cancelled, 6 Returned For Correction), `Parish.CertificateRequestHistory`, `Parish.CertificateViewTicket` | `/certificate-requests` (member asks); decided on `/certificate-approvals` | `usp CertificateRequest#1 add, 2 cancel, 3 eligible, 4 history, 5 my items, 6 parish items, 7 approve, 8 reject, 9 reissue, 10 issue ticket, 11 claim ticket (Report API), 12 release ticket (Report API), 13 return, 14 resubmit` | `/certificate-view` (one-time viewer), bell of requester and issuing parish Admins/Pastor |
| Correction request | `Parish.SacramentRequest` | `/sacrament-request` (button on a register list for a role without write) | `usp SacramentRequest#1 insert, 2 decide, 3 list, 4 my requests` | `/my-requests`; staff list: see gotcha 7.9 |
| Sacrament application | `Parish.SacramentApplication` | `/sacrament-applications` (Head of Family) ; decided on `/registrations` tab Sacrament Applications | `usp SacramentApplication#1 add, 2 decide, 3 parish list, 4 my list, 5 options` | bell of Admins/Pastor; staff then records the entry on the register form |
| Certificate template | `Parish.CertificateTemplate`, `Parish.ParishCertificateTemplate` (the parish's choice), `Parish.DioceseCertificateTemplate` (diocese choice/for all) | `/report-settings` (Use, New, Copy, Edit, Delete), `/report-settings-designer` (layout saved by the Report API) | `usp CertificateTemplate_Manage#1..11` (5 and 6 are Report API calls) | all certificate pages that take `?template=`, member certificate view |
| Signatures | `dbo.UserSignature` files in `{Doc_BasePath}\DPCommon\Users\Signatures` | `/profile` Signature card; `/edit-staff` Signature; diocese Priests form | DPCommon `UserSignatureService` / `usp UserSignature_Manage` | pastor line of every certificate |

### 2.3 Ministry, activity and worship

| Entity | Tables | W page | Procedure | R pages and consumers |
|---|---|---|---|---|
| Council / Association / Community and members | `Parish.Council`, `Parish.Association`, `Parish.Community`, `...Member` tables, views `Parish.vw_Ministry`, `Parish.vw_MinistryMember`, key tables `MinistryKey`/`MinistryMemberKey` | `/add-council` `/edit-council` (and `-association`, `-community`); the Members card of the edit form | `usp Ministry#1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options`; `usp MinistryMember#1..5` | `/councils`..., `/ministry-groups` (My Ministries), `/tags` and `/parish-ministry-report`, `/parish` Ministries card, dashboard Councils/Associations cards, Community Directory Ministries/Council tabs, Announcements audience "Ministries Head", AI |
| Program (ministry-like) | `Parish.ParishProgram` | `/add-program`, `/edit-program` | `usp ParishProgram#1..5` | `/programs`, parent of activities (kind 6), calendar category 12 |
| Activity | `Parish.Activity`, `Parish.ActivityOrganizer` | `/add-activity`, `/edit-activity` (church) and the same page from `/parent-activities` | `usp Activity#1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options` | `/activities`, `/parent-activities`, `/ministry-group` Activities, `/parish-calendar` (read only), `/parish-360` upcoming, `ParishCalendar` activity categories |
| Meeting (minutes) | `Parish.Meeting`, `Parish.MeetingActionItem`, `Parish.MeetingAttachment` | `/add-meeting`, `/edit-meeting` from `/ministry-meetings` | `usp Meeting#1..9` | `/ministry-meetings`, `/print-meeting`, `/ministry-group` Minutes, `/ministry-group-meeting`, `/parish-calendar` (read only), Community Directory Parish Council tab |
| Mass schedule | `Parish.MassSchedule`, `MassScheduleDay`, `MassScheduleTime`, `Parish.MassPlace` (+ lookups `MassType`, `MassDay`) | `/add-mass-schedule-entry`, `/edit-mass-schedule-entry`, `/edit-mass-schedule` (places) | `usp MassSchedule#1..7`, `usp MassPlace_Manage` | `/mass-schedule`, `/view-mass-schedule`, `/parish` Mass Schedule card (read in `usp ParishProfile#1`), `/parish-calendar` (read only), AI `GetMassSchedule`, Community Directory (API still sends Mass times, page no longer shows them) |
| Calendar item | `Parish.CalendarItem`, `Parish.CalendarCategory` | `/add-calendar-item`, `/edit-calendar-item` | `usp ParishCalendar#1 insert, 2 update, 3 delete, 4 get, 5 calendar, 6 options` | `/parish-calendar`, dashboards (Member Dashboard Parish Life) |
| Mass request | `Parish.MassRequest` (Status 1 Requested, 2 Approved with `PaymentAmount`, 3 Rejected with `DecisionReason`) | `/add-mass-request` `/edit-mass-request` (staff for a member or visitor; Member for self); decided on `/mass-requests` | `usp MassRequest#1 insert, 2 update, 3 delete, 4 get, 5 list, 6 decide, 7 options, 8 member lookup` | `/mass-requests`, `/mass-request-report`, `/cluster-dashboard` (Pending Mass Requests), dashboard; decision goes by e-mail, not bell |
| Worship service, template, teams, rehearsals, roles, default times, office timings | `Parish.WorshipService`, `WorshipServiceItem(Song)`, `WorshipTeam(Member)`, `Rehearsal`, `WorshipRole`, `Parish.WorshipSetting` + office timings | `/add-worship-service`, `/worship-templates`, `/teams-roles`, `/add-worship-team`, `/worship-settings` | `usp WorshipService#`, `WorshipTeam`, `Rehearsal`, `WorshipRole`, `WorshipSetting` | `/worship-services`, `/parish-calendar` (worship services and rehearsals, read only), `/parish` Office Timings card |
| Song, Daily Reading (parish text) | `Parish.Song`, `Parish.SongCategory`, `Parish.DailyReading` | `/add-song`, `/add-daily-reading` | `usp Song_Manage`, `usp DailyReading_Manage` | `/song-library` (also picked on worship service items), `/daily-readings` |

### 2.4 Communication and content

| Entity | Tables | W page | Procedure | R pages and consumers |
|---|---|---|---|---|
| Announcement | `dbo.Announcement`, `dbo.AnnouncementAudience` (audience codes -1 All, -3 Parish, -4 Family Head, -6 Ministries Head, or a role id) | `/add-announcement` (also prefilled by Virtual Store Announce) | `usp Announcement#1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options` | `/announcements`, dashboard (Pastor and Member), AI `GetRecentAnnouncements`; the diocese's rows (`ParishId NULL`) are read too, only when the user matches the audience (script 948; no exception for Admin or Pastor) |
| Connect card | `Parish.ConnectCard`, `ConnectCardImage`, `ConnectCardAudience` | `/add-connect-card` | `usp ConnectCard#1..10` | `/connect-cards`, `/connect-card`, Pastor Dashboard card |
| Pastor message | `Parish.PastorMessage` (one row) | `/pastor-message` | `usp PastorMessage#1 get, 2 save` | `/parish` Message From The Pastor card, both dashboards, AI `GetPastorMessage` |
| News, Event, Newsletter, Circular | `dbo.News*`, `dbo.ChurchEvent*`, `dbo.Newsletter*`, `dbo.Circular*` (DPCommon, shared with Diocese; targeted by `...Parish` and `...Role` rows) | `/add-news`, `/add-event`, `/add-newsletter`, `/add-circular` | `dbo.usp_News_Manage`, `dbo.usp_ChurchEvent_Manage`, `dbo.usp_Newsletter_Manage`, `dbo.usp_Circular_Manage`, `dbo.usp_NewsConversion_Manage#2` | the list pages (with Source filter: Parish / Diocese), Pastor and Member dashboards (events, news), `/cluster-dashboard`, AI `GetUpcomingEvents`, news alert bell rows |
| Notification (bell) | `Parish.Notification` | no page writes it directly; many procedures and the Diocese API insert it (F24) | `usp Notification#1 mark read, 2 delete, 3 summary, 4 list` | bell, `/notifications`, `/communication-center` |
| Conversation | `Parish.Conversation`, `ConversationMessage`, `ConversationAttachment` | `/communication-center` New Message; "Message" icon of Community Directory; "I'm Interested" | `usp Conversation#1 start, 2 reply, 3 mark read, 4 list, 5 messages` | Messages tab, bell row to `/communication-center` |
| Blog / Forum post | `Parish.Post`, `PostCategory`, `PostTag(Link)`, `PostReaction`, `PostComment` | `/add-post` | `usp Post_Manage`, `PostReaction`, `PostComment` | `/blogs`, `/forums`, `/post` |
| Survey | `Parish.Survey`, `SurveyQuestion(Option)`, `SurveyResponse`, `SurveyAnswer` | `/surveys` forms; answered on `/answer-survey` | `usp Survey#1..5`, `SurveyQuestion#1..5`, `SurveyResponse#1 open, 2 form, 3 save, 4 results, 5 text answers` | `/survey-form`, `/survey-results` |

### 2.5 Settings, rights and shell

| Entity | Tables | W page | Procedure | Reflects on |
|---|---|---|---|---|
| Parish profile | `dbo.Parish` (shared), `dbo.ParishClergy`, pastor role on `dbo.UserDetails`; logo file | `/edit-parish` (Parish) | `usp ParishProfile#1 get, ...` (writes `dbo.Parish`, `dbo.ParishClergy`, `dbo.UserDetails`), queues `dbo.LegacySyncQueue` | `/parish`, `/our-pastors`, Pastor Dashboard Parish Details, `/parish-360`, certificate letterhead and pastor line, Diocese portal parish list, Acutis parish list, public registration page card |
| Parish settings | `Parish.ParishSetting` (code format, 9 prefixes, member-portal switches, `RegistrationKey`), `Parish.BannerImage`, `dbo.Parish.IsMemberRegistrationEnabled` | `/general-settings`; switch on `/registrations` | `usp ParishSetting#1 get, 2 save, 3 add banner, 4 delete banner, 5 banner file, 6 registration switch` | next generated ids, Family Profile edit rights, member My Profile contact edit, dashboard banners, public link |
| Lookup lists (Data Acquisition) | `dbo.Role` (RoleType 2 = the parish's own roles), `Parish.StudyLevel`, `Parish.Program`, `Parish.Occupation`, `Parish.SongCategory`, `Parish.PostCategory`, `Parish.PostTag` | `/data-acquisition` tabs | `usp SupportData#1 insert, 2 update, 3 delete, 4 get, 5 list, 6 study levels` | member form, song form, post form, User Rights role select, staff Roles |
| Menu and rights | `Parish.ModuleFeature` (menu, global), `Parish.ModuleRight` (`ParishId NULL` = default of a role, a parish row overrides) | `/user-rights` | `usp UserRight#1 roles, 2 rights, 3 save` | sidebar (with the session), every `[FeatureAccess]`, dashboard cards, AI data tools |

## 3. Flow chains

Numbered F1 to F35. "Shows up on" lists the read pages; "because" gives the code reason.

### F1. Public registration -> approval -> family and members

1. Admin turns the link on: `/registrations` card Registration Link (switch) -> `PUT Registration/SetRegistrationLink` -> `usp ParishSetting#6` -> `dbo.Parish.IsMemberRegistrationEnabled`; the address `/register?key={Parish.ParishSetting.RegistrationKey}` is shown with Copy Link (`usp Registration#7`; only a MAIN parish, `MainParishId IS NULL`).
2. A visitor opens `/register?key=` (`modules/public-registration`, no sign-in) -> `/register-family` or `/register-member` -> `PublicRegistration` submit -> `usp Registration#1` -> `Parish.Registration` + `Parish.RegistrationMember` (Status 1 Waiting) and one bell row to `dbo.Parish.PastorId` (link `/registrations`). A closed switch, an unknown key, or a duplicate waiting e-mail is refused (`908_...FamilyMemberRequest.sql`).
3. Staff (feature 3 RW) opens `/registrations`, tab Family Requests or Member Requests (default filter Waiting) -> View -> Approve -> `usp Registration#2`: creates `Parish.Family` (a member registration gets a one-person family named after the last name, address from the registration; or joins the family chosen in the picker `usp Registration#8`), `Parish.Member` rows (`UserId NULL`, `HasPortalAccess 0`, `IsActive 1`), `Parish.MemberSacrament` rows, codes from `Parish.CodeCounter`; sets Registration Status 2 and `FamilyId`.
4. Shows up on: `/families`, `/members` (invalidates `['families']`, `['members']`), dashboard counts, member reports, Community Directory (only once the household opts in), `/cluster-dashboard`.
5. Reject (reason required) -> Status 3; nothing is created. There is NO sign-in and NO notification to the registrant on approval: to give the member a login, edit the member on `/edit-member` and switch Portal Access on (F3).
6. Note: approval does not create a `Parish.Household` (only `/add-family` with "Create As Household" or `/add-household` does; `usp Family#1` vs `usp Registration#2`).

Source: `m/registrations/hooks/useRegistrations.ts`, `Source/Database/2.Script/908_Parish_FamilyMemberRequest.sql` (`Parish.usp_Registration_Manage`).

### F2. Head of Family asks for a new family member (application)

`/family-profile` (Family Profile; Head of an active family) -> "Add Family Member" -> `FamilyMemberRequest/AddMyFamilyMemberRequest` -> `usp Registration#9`: a kind-2 registration with the head's `FamilyId`, `IsFromApplication 1`, `SubmittedBy` the head; the parish switch does not apply -> bell to staff -> staff approve on `/registrations` Member Requests (Source badge "Application"); `usp Registration#2` joins THAT family whatever family the page sends. The head sees the request status in the card under Family Members (`usp Registration#10`). Refused: not the head, inactive family, duplicate of a member or a waiting request. Source: `908_...`, `m/my-family/family-profile`.

### F3. Staff adds a family or member directly; member sign-in; household

1. `/add-family` (Families, RW feature 5) -> `Family/SaveFamily` -> `usp Family#1`: `Parish.Family`, the drafted `Parish.Member` rows (and `dbo.UserDetails` + `dbo.UserRole` with Member role for a member whose Portal Access is set, `MERGE dbo.UserDetails`), `Parish.MemberSacrament`; with "Create As Household" (default) also `Parish.Household` + `Parish.HouseholdFamily` (headed by the head when rule F17 holds), else it joins the chosen household.
2. `/add-member` / `/edit-member` -> `usp Member#1/2`: `Parish.Member`; Portal Access ON creates or updates `dbo.UserDetails` (`PrimaryRoleId` 10, `HasParishPortalAccess 1`, `IsActive` from the Active switch) and `dbo.UserRole`; an empty password on an edit keeps the old one. Codes: automatic from `Parish.CodeCounter` + General Settings prefix, or typed when the parish uses manual codes.
3. Member then signs in (role 10) and gets: Member Dashboard, `/my-family` pages by menu rights, Parish pages with RO rights (menu defaults in section 4.2).
4. Shows up on: `/families`, `/members`, register member pickers, ministry member picker, `/family-profile`, Community Directory (opt-in), AI/statistics. Hook cross-invalidation: members <-> families <-> archived-members.

### F4. Excel imports

Staff: `/families` Import -> `/import-families` (feature 5): Download Template, Upload (.xlsx up to 5 MB) -> `usp FamilyImport#1` stages rows in `Parish.ImportBatch`, `FamilyImportFamily`, `FamilyImportMember` (errors listed per row; a family is imported whole or not) -> Confirm -> `usp FamilyImport#2` MERGE `Parish.Family`, `Parish.Member`, `dbo.UserDetails`, `dbo.UserRole`, `Parish.MemberSacrament`, `Parish.CodeCounter`; Discard deletes the batch. Same for `/import-staff` (`usp StaffImport#`, `Parish.Staff`, `Parish.UserProfile`) and register imports `/import-baptism`, `/import-eucharist`, `/import-confirmation`, `/import-matrimony` (`BaptismImport/*` etc.; Member role gets 403 on rows). A workbook made before 2026-12-11 carries the old "Blood Group *" heading (unverified how refused). Source: `894_...`, `m/people/family-import`, `m/sacramental-register/sacrament-import`.

### F5. Change Head Of Family

`/edit-family` -> "Change Head Of Family" (eligible adults via `usp FamilyHead#1`, effective date <= today, reason) -> `usp FamilyHead#2` -> `Parish.Family.HeadMemberId`; trigger writes `Parish.FamilyHeadHistory`; bell to affected parties -> `/family-history` Head Of Family History, `/family-head-report` (families with a missing/invalid head, `usp FamilyHead#4`), Family Profile "head" badge, `Family Transfer` and `My Household` gates, announcements audience "Family Head" (-4). A head cannot be deleted or disabled (`usp Member#3/7` returns -4) and a family with live members cannot be deleted (`usp Family#3` -> -4). The family edit itself never changes the head (decision F2).

### F6. Households

`/add-household` ("Select Families" table of up to 20 families, Head Of Household from those families) / `/household-details` (Associate Family, Remove Family Association with a reason, Change Head Of Household, Activate/Deactivate, Delete) -> `usp Household#` -> `Parish.Household`, `Parish.HouseholdFamily` (periods). Deactivate and Delete only while no family is attached (script 907). A family that is transferred or deleted leaves its household (trigger `TR_Family_Household`). Shows up on: `/households`, `/family-profile` Household card, `/my-household` (menu 313 only for the Head of Household, gate in `usp Authentication_GetUser` and `usp ModuleRight_GetAccess`), invalidates `['family-profile']`.

### F7. Disable, restore, delete a member; funeral effect

`/members` Disable (menu `menuItemArchiveMember`) -> `usp Member#7`: `Parish.Member.IsArchived 1`, linked `dbo.UserDetails.IsActive 0` (the sign-in stops) -> member leaves `/members`, appears on `/archived-members` ("Disabled Users", Members tab) -> Restore `usp Member#8`. Delete `usp Member#3`: soft delete of member and account. A funeral entry (`/add-funeral`) marks the member and the sign-in inactive; delete or move gives them back (`usp Funeral#`, script 849 comment P31). Disabled members drop out of pickers, `GetMySacramentalRecords` for the head (F4 rule uses live, not archived members) and directory counts. Staff: same on `/staff` and the Staff tab of `/archived-members` (`usp Staff#7/8`).

### F8. Family transfer (request -> source approves -> destination accepts)

1. Staff `/families` row action "Request Transfer" (RW on `/family-transfers` = feature 307) or the Head on `/family-transfer` (feature 306, Head of Family only) -> `usp FamilyTransferRequest#1` (`Parish.FamilyTransferRequest`, history table) -> bell to the source parish's Admins and Pastor.
2. Source parish: `/families` tab Family Transfers (Outgoing): Approve (`#7`, status 2), Return (`#8`, 3), Reject (`#9`, 4); requester may Correct And Resubmit (`#2`) or Cancel (`#3`, 5).
3. Destination parish: tab Family Transfers (Incoming): Accept (`#10`, status 6), Return, Reject. Accept (the family moves at once; proposed date is information only): updates `Parish.Family.ParishId`, `MissionParishId NULL`, `BaseCommunityId NULL`, every live `Parish.Member.ParishId`, and `dbo.UserDetails.ParishId/DioceseId` of members whose primary role is Member only; inserts `Parish.FamilyTransfer`. Refused when a moving member's sign-in holds a staff role (-6) or a code clashes at the destination.
4. Shows up on: both parishes' `/families` (the family leaves the source list), `/family-history` Transfer History, `/members`, `/cluster-dashboard`, Family Statistics ("Transferred Families"); the register entries keep their own parish (the procedure does not touch register tables: consequence for the new parish unverified).
Source: `858_Parish_FamilyTransferRequest_StaffSignIn.sql`, `m/people/families/pages/partials/FamilyTransfersTab.tsx`.

### F9. Family formation (new family from members of this and one other parish)

`/family-formations` New Request (feature 308 RW; one to 20 members; other parish optional, candidates via `usp FamilyFormation#3` own / `#13` other parish; head must be an adult; new-family name, address) -> `usp FamilyFormation#1` -> `Parish.FamilyFormationRequest`, `FamilyFormationMember`, history -> bells. If members come from two parishes the partner parish approves first (`#6`), then the destination (the parish of the new family) approves and completes; reject `#7`, cancel `#2`. Completion creates `Parish.Family` (+ `Parish.HouseholdFamily` when a household was chosen), moves members to it (no duplicate member records), makes an emptied old family Inactive (never deleted) and notifies members. Blocked while a leaving Head's old family keeps other live members. Shows up on `/families`, `/members`, `/family-history` Family Formation History, tab History of `/family-formations`; invalidates `['families']`, `['members']`. Source: `896_Parish_FamilyFormation_RemoveLookup.sql`, `m/family-formations/hooks/useFamilyFormations.ts`.

### F10. Sacramental register entry -> member portal and reports

1. `/add-baptism` (feature 9 RW; the same for 10 eucharist, 11 confirmation, 12 matrimony, 14 anointing, 15 funeral) -> `usp Baptism#1` -> `Parish.Baptism` (`ParishId`, code from `CodeCounter`). A Member picker fills names; a non-member can be typed in (baptism only).
2. Rules in the procedure: Eucharist, Confirmation, Matrimony (each spouse) need a baptism (live entry or a baptism date on `Parish.MemberSacrament`); a baptism with a live eucharist/confirmation/matrimony cannot be deleted or moved; matrimony is one entry per member and date; funeral marks the person inactive (F7).
3. Shows up on: the register list; `/baptism-certificate` (browser print of the row, letterhead from the parish, pastor signature); reports `/baptism-report` ... `/funeral-report` (`usp Report_Sacrament`) and from them the Report API certificate pages (F13); `/audit-report` yearly counts (baptisms, confirmations, matrimonies and families only); `/sacramental-records` + Sacramental Status of `/family-profile` (member sees own entries, the Head the family's: F4); `/parish-360` latest entries; `/cluster-dashboard` sacrament counts; eligible entries for certificate requests (F12).
4. A role without write (RO on the register) sees a Request item instead of Edit: F14.

### F11. Register imports

See F4: `SacramentImportPage` serves `/import-baptism` etc.; Confirm writes into the register (`usp SacramentImport_Manage`, `Parish.ImportBatch`), then the register list is invalidated (`REGISTER_LIST_KEYS`).

### F12. Certificate request -> approval -> one-time view

1. Member (role 10, feature 304) `/certificate-requests` -> New Request: eligible entries come from `usp CertificateRequest#3` (own entries; the Head the family's; in any parish; Matrimony as groom or bride) -> `#1` -> `Parish.CertificateRequest` + `Parish.CertificateRequestItem` (Status 1) -> bell to every active Admin and Pastor of each ISSUING parish (the parish that holds the register entry).
2. Staff (feature 305 RW) `/certificate-approvals` (filter starts on Pending): Approve `#7` (2), Reject `#8` (3), Return For Correction `#13` (6, reason required, requester notified), Reissue `#9` (Admin or Pastor only, from Viewed back to Approved with a reason). A Member is refused 403 on every decision whatever right the parish gives.
3. Requester: Correct And Resubmit `#14` (back to Pending, issuing Admins notified) or Cancel `#2`.
4. Approved: View Certificate -> `#10` issues a single-use 2-minute ticket plus the template code the issuing parish prints with -> `/certificate-view` -> the DevExpress viewer of the Report API claims the ticket (`#11`: one conditional UPDATE Approved -> Viewed); the same viewer may refill for 10 minutes; a failed first render releases it (`#12`). A second view needs Reissue.
5. Shows up on: `/certificate-requests`, `/certificate-approvals`, bell of the requester, History dialogs; a parish's own custom template falls back to its base layout for a member view (open item).
Source: `859_Parish_CertificateRequest_ReturnForCorrection.sql`, `../Report/backend.md` section 3.

### F13. Staff prints a certificate; templates and signatures

Staff path: `/baptism-report` (feature 79; same 80, 81, 82) row icon "Generate Certificate" -> `/baptism-report-certificate` (Report API viewer, `{ReportName}?id=&template={Code}`; the Template select lists built-in, diocese and parish templates, starting on the parish choice) -> Report API reads `usp Baptism_Manage#7` (certificate data) and `usp CertificateTemplate_Manage#5` (layout). Template choice: `/report-settings` (feature 127 RW) "Use" -> `usp CertificateTemplate_Manage#2` -> `Parish.ParishCertificateTemplate`; New/Copy/Edit create `Parish.CertificateTemplate` rows (`ParishId` = this parish, `Layout` REPX saved by the Report API via `#6` from `/report-settings-designer`), Delete soft-deletes. A diocese template (script 925) is read only here: Use or Copy; the template the diocese set for all parishes prints until the parish picks another (choosing it again drops the own choice). Signatures: the pastor line prints the stored pastor signature of `/profile` or `/edit-staff` (files `Users/Signatures` under DPCommon); logos from `Parishes/Logos`. Source: `925_Parish_CertificateTemplate_Diocese.sql`, `m/administration/report-settings`, `m/reports/reports`.

### F14. Correction request on a register entry

Role with RO on the register (and F4 own/family rule) -> register list "Request" -> `/sacrament-request` (Correction only; certificate type retired) -> `usp SacramentRequest#1` -> `Parish.SacramentRequest` + bell to the parish pastor (link `/certificate-approvals` since script 901) -> staff decide (`#2`) -> requester notified -> `/my-requests` shows the decision and, if approved, the entry as it stands now (`EntryChanged` flag). Staff list: gotcha 7.9 (backend gate is feature 305; the app's list is still the Sacramental Requests tab of `/registrations`).

### F15. Sacrament application (Baptism, First Holy Communion, Confirmation of another family member)

Head of Family `/sacrament-applications` (feature 312 RW for role 10) New Application (`usp SacramentApplication#5` options: received or open sacraments left out; order First Holy Communion after Baptism, Confirmation after First Holy Communion; one open application per member and sacrament) -> `#1` -> `Parish.SacramentApplication` -> bell to every active Admin and Pastor -> `/registrations` tab Sacrament Applications (feature 3): Approve (optional note) / Reject (reason) `#2` -> head notified -> staff then records the real entry on the register form (F10); an approved but unrecorded application stays "open". Source: `902_Parish_SacramentApplication.sql`.

### F16. Ministries -> My Ministries -> activities and meetings

1. `/add-council` (feature 40; `/add-association` 42; `/add-community` 43) -> `usp Ministry#1` -> `Parish.Council` etc. (key table `Parish.MinistryKey` gives a ministry id unique across kinds).
2. Edit form Members card (only while the ministry is active) -> `usp MinistryMember#1`: person types are a parishioner (`Parish.Member`, Member Type), a pastor/priest or staff user (`dbo.UserDetails`), or a religious person (`dbo.ReligiousPerson`); role from `dbo.ManagementRole`; Status Active/Inactive/Exit (Exit needs Date Of Exit); date of joining not before the establishment date.
3. `/ministry-groups` (My Ministries, feature 102, RO) -> `usp MyMinistry_Get#1`: lists only ministries where the signed-in user is an ACTIVE member: the user's `Parish.Member` is found by `Parish.Member.UserId = token user` in this parish (`@MemberId`), then `vw_MinistryMember` rows with `Status = 1` and (`PersonType = 10 and PersonId = MemberId`) or (`PersonType = 6 and PersonId = UserId`). So a staff account with no linked `Parish.Member` row sees a ministry only when added as a pastor-type person; an Inactive/Exit row, a deleted ministry or another parish hides it. `CanEdit` (Edit button) = active member with a management role other than Member (id 8) (decision P64) and the page right on that ministry kind.
4. `/ministry-group` (`usp MyMinistry_Get#2..`): About, Group Members, Group Activities, Minutes Of Meeting; every read re-checks the caller is a member.
5. Activities: `/councils` row "Activities" -> `/parent-activities` -> `/add-activity` -> `usp Activity#1` (`Parish.Activity` with `ParentKind`/`ParentId`: 0 church, 1 association, 2 council, 4 community, 6 program; organisers must be members of the parent or families); Meetings: row "Meetings" -> `/ministry-meetings` -> `/add-meeting` -> `usp Meeting#1` (+ action items and PDF attachments, 3 MB each, five at most).
6. Shows up on: `/ministry-groups`, `/parish-calendar` (activities and council/association/community meetings, read only), `/parish-360`, `/parish` Ministries card, dashboard counts (feature 40/42/43 cards) and cards, Community Directory Ministries/Council tabs, `/tags` and `/parish-ministry-report`, announcements to "Ministries Head" (ManagementRole 1 or 2 active), AI. An inactive ministry is read only everywhere.

### F17. Programs

`/add-program` (feature 106; Pending/In Progress/Completed) -> `usp ParishProgram#1` -> `Parish.ParishProgram` (NOT the education `Parish.Program` of Data Acquisition) -> `/programs`; its Activities button opens `/parent-activities` with kind 6; activities appear on `/parish-calendar` as category 12 "Parish Programs".

### F18. Parish Calendar

`/parish-calendar` is a read union plus own items. Own items: `/add-calendar-item` -> `usp ParishCalendar#1` -> `Parish.CalendarItem` (category, recurrence, reminder stored only); the six activity categories (2, 7, 9, 10, 11, 12; `IsFromActivities`) are refused for own items (422): they come from Activities only. Read-only sources of `usp ParishCalendar#5`: 1 calendar items (single and recurring), 2 activities, 3 meetings of live councils/associations/communities, 4 worship services, 5 rehearsals, 6 the mass schedule of the parish and its live mission parishes, 7 Acutis readings (`ParishAcutis.LiturgyReading`, same for every parish). NOT on the calendar: church Events (`/events` has its own Month tab), Mass Requests, Daily Readings (`Parish.DailyReading`). Edit/Delete only for own items; another page's entry shows "where it is changed". The Member Dashboard shortcut "Parish Calendar" opens `/events`, not `/parish-calendar` (`dashboardUtils.ts` MEMBER_SHORTCUTS).

### F19. Mass schedule

`/mass-schedule` (feature 57) -> parish church row -> `/edit-mass-schedule` places (`usp MassPlace_Manage`, a place in use cannot be deleted) then `/add-mass-schedule-entry` (Type fixed once saved, Days or feast date, 1 to 20 times with Place, Language, Note) -> `usp MassSchedule#` -> `Parish.MassSchedule`, `MassScheduleDay`, `MassScheduleTime`. Reflected on `/view-mass-schedule`, `/parish` Mass Schedule card (read by `usp ParishProfile#1`), `/parish-calendar` (source 6), AI `GetMassSchedule`, Member shortcut. Languages come from `dbo.Language`.

### F20. Mass requests

Staff `/add-mass-request` (feature 62 RW: for a family member searched via `#8`, or a visitor; the church = this parish or a mission parish) or Member (role 10: only own, simpler form) -> `usp MassRequest#1` -> `Parish.MassRequest` Status 1. Staff `/mass-requests` Approve (amount) / Reject (reason) -> `#6` (only while Status 1; -98 otherwise) -> `MassRequestService` e-mails the requester through `ISmtpMailService` (sends nothing while `SMTPMailConfig:SendMailFlag` is 0; no bell row). Edit/Delete only while Requested. Shows up on `/mass-requests`, `/mass-request-report` (feature 75, last six months default), `/cluster-dashboard` (Pending Mass Requests), Pastor dashboard; a request is NOT put on the calendar or the mass schedule.

### F21. Worship planning

Settings first: `/worship-settings` (feature 89: twelve default times + Parish Office Timings) -> `usp WorshipSetting` (office timings also shown on `/parish`). `/teams-roles` (feature 60) roles and teams -> `/add-worship-service` (feature 92; Apply Default Times, Use As A Template -> `/worship-templates` 93) -> service items (songs from `/song-library` 61), rehearsals -> `/worship-services`; services and rehearsals also feed `/parish-calendar`.

### F22. Announcements, connect cards, pastor message

Announcement: `/add-announcement` (feature 21; Post To = All, Family Head, Ministries Head, or roles of the parish) -> `usp Announcement#1` -> `dbo.Announcement(+Audience)`. A reader sees: parish rows by authorship or audience match (the user's role, -1 All, -4 if the user's member heads a family, -6 if an active office bearer of a ministry), Admin and Pastor see every parish row; diocese rows with `ParishId NULL` addressed to All, Parish or the role. Edit/Delete only the author, plus the Pastor for any (P66). Shows on `/announcements` (current by date; Previous with a range), Pastor dashboard Announcements card, Member Dashboard (needs RO on 21, script 881), AI. The Member Dashboard's pastor message needs RO on 91 (script 880). Connect card: `/add-connect-card` (feature 18; audience by role) -> dashboard card for readers with 18. Pastor message: `/pastor-message` (feature 91; one current message; HTML sanitised by `ToSafeRichText`) -> `/parish` card (every reader of `/parish`; when none is saved only a writer sees the empty card) and both dashboards.

### F23. News, events, newsletters, circulars (shared with the diocese)

Writes by this parish are `dbo` rows with `...Parish` (scope) and `...Role` (audience) children (`NewsParish`, `ChurchEventParish`, ...). Reads show the parish's own items and the diocese items aimed at this parish (Source filter All/Parish/Diocese, "Diocese" badge, never editable here). Chains: (a) `/add-news` published -> shared `NewsService.AddAsync` -> `usp NewsCategoryAlert_Send` inserts `Parish.Notification` rows ("News: title", link `/news`) for users of the reached parishes and roles whose Communication Center category and master Notification switches are on, and returns the e-mail recipients; (b) `/events` (Published, `ChurchEvent`) -> Convert To News (row action when Past, needs RW on 115 and 114) -> `usp NewsConversion_Manage#2` creates a Draft parish news item with the event's roles, parishes and files; second convert -> 409 and opens the existing item; (c) Newsletters: the Current Issues strip, subscriptions of members are `Parish.NewsletterSubscription` (Communication Center); (d) Circulars: a diocese circular needs `AcknowledgeCircular` by a RW user of a MAIN parish once for the parish (409 a second time; sub-parishes cannot). Dashboard "Upcoming Events" = `ChurchEvent/GetEventList` status 2, News And Updates = `News/GetNewsList` status 2, expired items dropped in the browser; the Diocese portal sees none of these parish-targeted rows except its own.

### F24. Notifications (bell) and Communication Center

Writers of `Parish.Notification` (all insert, none update the app): registrations (F1, F2), certificate requests (F12), sacrament requests (F14), sacrament applications (F15), family head change (F5), family transfers (F8), family formations (F9), ministry interest (F25), prayer clergy notification, livestream go-live, news alerts (F23), conversation replies, store orders and delivery (`repository.NotifyAsync`), and the Diocese API (`ParishNotificationController`, scripts 146 and 487: Start/End dates not read by the bell, open item). Readers: `NotificationBell` (top bar, unread count refreshed every minute, five newest, click marks read and opens `linkPath`, only an in-app route), `/notifications` (any signed-in user; menu 112 only controls the entry), `usp Notification#1..4`. `/communication-center` (feature 112 menu; tabs Messages, Preferences, ...): New Message -> `usp Conversation#1` (recipients: the office = users with a role other than Member, or directory people with an active sign-in, `Parish.fn_DirectoryMessageUser`); office reply inserts a bell row; preferences `Parish.CommunicationPreference`, `Parish.NewsCategorySubscription`, `Parish.NewsletterSubscription` decide F23 alerts. Mass request decisions are mail only.

### F25. Community Directory

`/community-directory` (feature 311; every role RO, Admin and Pastor RW). Reads only: `usp CommunityDirectory_Get#1..10` over `Parish.Family` + `Parish.FamilyDirectoryListing`, staff, ministries, clergy (`dbo.ParishClergy`), meetings, schools (`dbo.Institution`, types Elementary/High School, `dbo.InstitutionStaff`). A household appears in the Members tab ONLY after a user of that household opts in on `/account-security` Privacy Settings (`CommunityDirectory/SaveMyDirectoryListing` -> `Parish.FamilyDirectoryListing`; no row = not listed); its switches (phone, e-mail, address, children, ministries, messages) apply to every viewer, staff included. Who-to-contact topics: Manage -> `/directory-contacts` (RW on 311) -> `usp DirectoryContact#` -> `Parish.DirectoryContact` (50 per parish). Message icon -> `/communication-center` (F24). "I'm Interested" -> `usp MinistryInterest#1` (`Parish.MinistryInterest`, one per person and ministry; refused when the person already serves) -> portal message (`Parish.Conversation`) to the first active leader with a sign-in, else the parish office, plus bell. School teachers of the user's children are matched by `Parish.Program.Name` = `InstitutionStaff.RoleNote` (name match, no key; limited).

### F26. Prayer page and parish devotions

`/prayer` (feature 131; tabs by right): Today, Prayer Wall (submit a request with audience wall/chain/clergy, I Prayed, close), Rosary, Novenas, Bible Readings, Livestream & Videos, Catholic Resources, and for roles with a right on 130/132 Prayer Requests (hide, close, Include In Mass Intentions flag, delete), Prayer Chain Members, Prayer Content (staff: Livestream events, Videos, Adoration hours, Daily Readings, Reading Plans, Novenas, Liturgical Days, Resources, Rosary Gatherings). Tables `Parish.PrayerRequest(Prayed)`, `PrayerChainMember`, `Novena*`, `Livestream*`, `ParishVideo`, `Adoration*`, `MassReading`, `ReadingPlan*`, `LiturgicalDay`, `CatholicResource`, `PrayerCandle`, `PrayerJournalEntry`. Go Live on a livestream event writes one bell row per opted-in member (`NotifiedAt` once). `usp CommunityPrayer_Manage` (script 884, `Parish.CommunityPrayer`, Communication Center tables) notifies clergy; only the Communication Center utils name `CommunityPrayer` in the app, so its link to the Prayer Wall tables is unverified. The Prayer page is not connected to Mass Requests or the calendar (the Mass-intention flag is a stored flag only).

### F27. Virtual Store

Setup: `/virtual-store` tabs by right: Categories and Units (`/store-master`, menu 309; units are copied per parish by `usp StoreUnit_EnsureDefaults`), Items (feature 117) -> `usp StoreItem#` -> `Parish.StoreItem`, `StoreItemImage`, `StoreItemLog` (opening stock only on create), Store Settings (118: hours, notice, Show Prices, Show Quantity, order/delivery/sales/online-payment settings; 126 for payment). Inventory (119): Stock In/Out/Adjustment/Reverse -> `usp StoreInventory#`/`StoreStock_Post` -> `Parish.StoreStockMovement` (the ledger; every write has an idempotency key). Publish -> the member catalogue (`usp StoreCatalog#`, RO members see price and quantity only if the setting allows). Announce button reads `StoreItem/GetStoreItemAnnouncement` and opens `/add-announcement` prefilled (F22). Member (124): cart -> `StoreShop/PlaceOrder` (`Parish.StoreOrder`, `StoreOrderLine`, `StoreReservation` lowers AVAILABLE stock only) -> Pay inside the app (`StoreShop/PayOrder`, MattMoney; `Parish.StorePaymentAttempt`) -> office (123) Confirm, Mark Packed/Ready, Complete Order (creates `StoreSale`, `StoreSaleLine`, `StoreSalePayment`, deducts stock via `StoreStockMovement`) -> Receipts (120), Returns (121), Reports (122) -> delivery (125: zones, ship, out for delivery, delivered, failed, return) with bell to the member; the expiry job `StoreReservationExpiryWorker` closes held orders. Store member notifications and order history use fixed texts. Counter selling is not on the screens (API still has it).

### F28. Dashboards and statistics (which pages feed which figure)

| Figure | Source | Fed by |
|---|---|---|
| Pastor Dashboard tiles Families, Members, Councils, Associations, Communities, Institutions | `usp Dashboard_Get` via `Parish.fn_ParishCounts` / `fn_ParishInstitutions`; shown only if the role reads that feature (5, 6, 40, 42, 43, 100) | F3, F16, institutions register |
| Parish Details, Banners | `dbo.Parish` etc. in `usp Dashboard_Get`; banners `Parish.BannerImage` | `/edit-parish`, `/general-settings` |
| Announcements, Connect Cards, Councils/Groups and Associations, Institutions cards | `Announcement/GetAnnouncements`, `usp Dashboard_Get` result sets 5-7, `InstitutionReport/GetInstitutionReportSummary` (feature 128) | F22, F16 |
| Spiritual / Parish Life blocks | `LiturgyCalendar/GetLiturgyCalendar` (Acutis readings), `PastorMessage`, `ChurchEvent/GetEventList`, `News/GetNewsList`, `ParishCalendar/GetParishCalendar`, `MyMinistry/GetMyMinistries` | F18, F22, F23 |
| Member Dashboard | same blocks, only `Dashboard/GetDashboard` for the pastor name; Quick Access shortcuts only for menu entries the member holds | menu rights |
| `/parish-360` | `usp Parish360_Get`: header, counts, clergy, mission parishes (still sent), latest register entries, upcoming activities; role 10 sees own family's entries | F3, F10, F16 |
| `/cluster-dashboard` (feature 129, only while the parish is in a live cluster) | `usp ClusterDashboard_Get` over `dbo.Cluster`/`ClusterParish`, the six registers, `SacramentRequest`, `MassRequest`, `dbo.ChurchEvent` | F10, F14, F20 |
| Family Statistics, Member Statistics, Birthday | `usp Report_FamilyStatistics`, `Report_Member` | F3, F7, F8 |
| Audit Report | `usp AuditReport_Yearly` (families, baptisms, confirmations, matrimonies) | F3, F10 |
| AI `GetParishOverview`, `GetFamilyStatistics`, `GetMemberStatistics` | the same figures, each only if the role may read the page | same |

### F29. Reports, custom reports, mailing labels

All reports are read-only pages with filters, Print (`/report-print`) and Export To Excel; none stores data. Member Reports (72, 74, 77, 96) read `Parish.Member`/`Family`/`MemberNote` (`usp Report_Member`); Member Directories (76) `usp Report_Directory` (members, religious people, clergy, families); Ministry reports (95, 97) `usp Report_Ministry` over `vw_Ministry(Member)`; sacramental reports (79 to 83) `usp Report_Sacrament`; Mailing Labels (71) `usp Report_MailingLabel` (members, families, staff, clergy; 422 above 3,000 labels); Mass Request Report (75); Institution Report and Safe Environment Compliance (128; shared `dbo.Institution` register). Custom Reports (70): `Parish.CustomReport` + `CustomReportColumnRef` over the column catalogue `Parish.CustomReportColumn` (`usp CustomReport_Manage`), run by `usp CustomReport_Run` over `vw_CustomReportStaff`/`Member`/`Family`/`dbo.ReligiousPerson` (types incl. Religious Orders Men 6 / Women 7). A change on the source page shows on the next load of a report (the report hooks do not subscribe to the write hooks; `staleTime` rules unverified).

### F30. User, role and menu rights

1. Roles: global/system roles come from the Acutis portal (`dbo.Role.RoleType 0`, `ParishId NULL`); a parish makes its own on `/data-acquisition` tab User Role (`dbo.Role` RoleType 2, `ParishId` = this parish).
2. `/user-rights` (feature 16 RW) -> pick a role -> tree from `usp UserRight#2` (feature rows with `COALESCE(parish right, default right)`, `IsParishRight`) -> Save `#3` writes `Parish.ModuleRight` rows with `ParishId` = this parish (a parish row beats the default row). A system role (no parish) is READ ONLY here (-7); the signed-in user and the Admin role always keep RW on feature 16 (-5).
3. Sign-in (`usp Authentication_GetUser`) builds the menu: `Parish.ModuleFeature` active rows with right RO/RW for the active role (parish row, else default row); group rows always; 129 only in a live cluster, 306 only for a Head of Family, 313 only for a Head of Household. The menu is stored in the session (`sessionStore.menu`) at sign-in / role switch / parish switch.
4. Every request: `FeatureAccessFilter` -> `usp ModuleRight_GetAccess` reads the right FRESH from the database, so a saved right works on the API at once; the SIDEBAR and `useFeatureAccess` (button visibility) follow the session menu, so a changed right shows in the app only after the user signs in again (no menu refresh after Save found: unverified). A page outside the menu hides buttons (`featureAccess`) but no route-level guard besides `RequireAuth` was found (unverified); the API answers 403.
5. Who can sign in: `dbo.UserDetails` of a non-deleted parish with `HasParishPortalAccess = 1` (or the parish `AdminUserId`), active, not locked, role = primary or in `dbo.UserRole` (decision P3). A Staff form creates that account; a Member form creates a role-10 account (F3).

### F31. Parish profile, settings, sign-in context

`/edit-parish` -> `usp ParishProfile#` updates `dbo.Parish` (shared), `dbo.ParishClergy`, `dbo.UserDetails` (pastor role); the pastor/associate/assistant lists come from free priests created in the Diocese portal; then the service calls DPCommon `ILegacySyncQueueService.EnqueueAsync(Parish)` -> `dbo.LegacySyncQueue` -> the Diocese API worker copies it to the legacy system. Reflected on `/parish`, `/our-pastors`, Pastor Dashboard header, certificate letterheads, public registration page (name, address, priest), Diocese and Acutis parish lists. Cluster: when the home parish is in a live cluster and the role has RW on 129, `Authentication/SwitchParish` issues a token for a sibling parish (menu and rights stay the home parish's, every parish-scoped action then acts on the sibling; the Event API refuses such a token).

### F32. Surveys

`/add-survey` -> `/edit-survey` (questions of types text/radio/checkbox; a choice question has 2 to 20 options) -> `usp Survey#`, `SurveyQuestion#` -> staff `/surveys` (Results `/survey-results`: counts per option, paged text answers, no names). Members answer on `/survey-form` -> `/answer-survey` -> `usp SurveyResponse#3` (once; the list shows Answered). Only active surveys are open.

### F33. Blogs and forums

Categories and tags are lists of Data Acquisition (`Parish.PostCategory`, `Parish.PostTag`). `/add-post` (features 109 blogs, 110 forums) -> `usp Post_Manage` -> `/blogs`, `/forums`; a Read Only user may comment and react (P59).

### F34. AI chat and the knowledge catalog

The top-bar AI Assistant (shown when `AIAssistant/GetAIAssistantStatus` says available) calls the AIAssistant API through the gateway key `ai-assistant`; the portal comes from the token claim `Portal = parish`. The answer is built from (1) the Published AI knowledge catalog of the Parish portal (pages, fields, endpoints; `AIAssistant.*` tables; source of truth `scripts/ai-knowledge/snapshots/parish.json`), (2) default and curated FAQ entries (page-scoped), (3) 15 read-only Parish data tools that open only for pages the user's role may read (`AIAssistant.usp_DataTool_Rights`, then the Parish page tools such as `GetMassSchedule`, `GetMemberBirthdays`), (4) prepared actions the user approves. A new or changed Parish page, menu row, field, action or endpoint must update the catalog in the same change (`CLAUDE.md`, `Doc/Backend/AIKnowledgeExtractor.md` "Keeping the catalog current"; the static prompt cards `m/ai-assistant/utils/aiAssistantPrompts.ts` must change when a page is renamed). Source: `Doc/Backend/AIDataAnswers.md`, `../AIAssistant/backend.md`.

### F35. Daily Reading and Song Library

`/add-daily-reading` (feature 63) -> `Parish.DailyReading` -> `/daily-readings` only (the Dashboard and Calendar readings come from `ParishAcutis.LiturgyReading`, the Prayer page readings from `Parish.MassReading`). `/add-song` (feature 61, categories from Data Acquisition) -> `/song-library` and the song picker of worship service items.

## 4. Dependencies and prerequisites

### 4.1 Pages that are empty or disabled until something exists

| Page | Needs first | Evidence |
|---|---|---|
| `/families`, `/members` | a family before a member (a member belongs to a family); the member form needs Data Acquisition lists (Study Level/Program/Occupation are optional lists; Prefix, Ethnicity, Blood Group, Relationship are system `dbo` lists) | `usp Member#6`, `usp Family#6` |
| `/add-baptism` etc. | members (picker); Eucharist/Confirmation/Matrimony need a baptism first | P31 comment in script 849 |
| `/certificate-requests` | register entries of a member the user may see (own, or the family for the Head) in any parish | `usp CertificateRequest#3` |
| `/certificate-approvals` | an item pending in THIS parish as issuing parish; roles 1, 6, 7, 11, 12 by default | `usp CertificateRequest#6` |
| `/ministry-groups` | the user is an Active member of a ministry (needs a `Parish.Member` linked to the user, i.e. Portal Access on the member) | `usp MyMinistry_Get` |
| `/ministry-group`, edit Members card | ministry exists and is active | `usp Ministry`, `MinistryMember` |
| `/parent-activities`, `/ministry-meetings` | the council/association/community/program exists (opened from its list row; state carries the id) | `m/ministries` |
| `/sacrament-applications` | caller is the Head of Family AND the family has other members; New Application otherwise disabled | `usp SacramentApplication#5` |
| `/my-household` (menu), `/family-transfer` (menu) | caller is Head of Household / Head of Family; not in the menu otherwise | `usp Authentication_GetUser` v4 |
| `/cluster-dashboard` | the parish is in a live `dbo.Cluster`; RW to switch | `usp ModuleRight_GetAccess` |
| `/community-directory` Members tab | a household has opted in; Ministries tab needs active associations/communities | F25 |
| `/directory-contacts` | RW on 311; Message To lists only priests/staff with a sign-in | `usp DirectoryContact` |
| `/mass-schedule` view | at least one entry; adding needs Mass Places first (Type, Place, Language) | `m/worship-and-scheduling` |
| `/worship-services` | `/teams-roles` and `/song-library` for teams and songs; `/worship-settings` defaults for Apply Default Times | F21 |
| Report certificate pages | the register entry; template select needs Report Settings (built-in defaults exist) | F13 |
| `/virtual-store` member catalogue | items Published, store on; ordering needs Ordering Enabled AND online payment configured (Merchant Account); delivery needs zones | F27 |
| `/report-settings` | RW for Use; Edit/Delete only for parish templates | F13 |
| Public `/register?key=` | Enable Registration Link on, main parish | F1 |
| AI Assistant button | the AI service enabled for the tenant and Published knowledge | F34 |
| Pastor Message on Member Dashboard, Announcements | Member needs RO on 91 and 21 (scripts 880, 881) | pages.md |
| Family Profile Edit Family Info, Member My Profile contact edit | General Settings switches "Allow Family Head To Update Family Info" / "Allow Member To Update Contact" (both off by default) | `usp ParishSetting` |

### 4.2 Default menu rights (script 148 and later, editable on User Rights)

Roles 1 Admin, 6 Pastor, 7 Staff, 11 Associate Pastor, 12 Assistant Pastor get the default rows; role 10 Member by default sees Dashboard, Parish 360, Diocese, Deanery, Parish, Cluster, Our Pastors, Institutions, My Ministries, Activities, Mass Schedule, Parish Calendar, Daily Reading, Song Library, Mass Requests (RW, own), Survey Form (RW), Notifications, Family Profile, Sacramental Records, Community Directory (RO since 866), Certificate Requests (853), Sacrament Applications (902) (`Doc/Frontend/MENUS.md` section 4). The defaults of the Prayer page (131) and the Virtual Store (117 to 126) for role 10 are in their own scripts and were not re-read: unverified.

### 4.3 Setup order for a brand-new parish

0. Outside this portal: the parish and its first Admin are created in the Acutis portal (`ParishAcutis.usp_Parish_Manage`) or the Diocese portal (`Diocese.usp_Parish_Manage`) (writes `dbo.Parish`, `dbo.UserDetails`, `dbo.ParishClergy`); priests and vicariate come from the Diocese portal; the parish may be put in a cluster there.
1. Sign in as Admin. `/general-settings`: Id Format (Automated or manual) and prefixes, member-portal switches, banners.
2. `/edit-parish` (pastor and clergy, address, logo); `/worship-settings` (default times, office timings).
3. `/data-acquisition`: Study Levels, Programs (education), Occupations, custom User Roles, Song and Blog categories/tags as needed.
4. `/user-rights`: grant the custom roles (system roles cannot be edited here).
5. `/staff` (roles, Portal Access) so colleagues can sign in; `/profile` signatures for the pastor (certificates).
6. `/mass-schedule` places then entries; `/parish-calendar` items.
7. People: `/import-families` or `/add-family` (Create As Household) or switch on the registration link (`/registrations`); then Portal Access on members who should sign in.
8. Sacramental registers (`/add-baptism` first), imports for history; `/report-settings` to pick or design templates.
9. Ministries: `/add-council` / association / community, their Members, then Programs, Activities, Meetings.
10. Communication: Pastor Message, Announcements, Connect Cards, News, Events, Newsletters; Communication Center preferences are per user.
11. Member portal go-live: a role-10 account per member; check My Family menu rights, `/community-directory` contacts, Prayer content, Virtual Store (categories, units, items, settings, payment account).
12. AI: publish the Parish knowledge catalog (`Doc/Backend/AIKnowledgeExtractor.md`).

## 5. Where do I add X (quick table)

| I want to ... | Go to page (route) | Fill | It appears on |
|---|---|---|---|
| Add a family | Families (`/add-family`) | Basic, addresses, at least one member, "Create As Household" | `/families`, `/members`, `/households`, `/family-profile`, dashboard counts |
| Add one person to a family | Members (`/add-member`) or Families edit members | names, family, Portal Access if they sign in | `/members`, pickers, directory if listed |
| Let a parishioner sign in | Members (`/edit-member`) | Portal Access on, e-mail, password | Member Dashboard and My Family pages |
| Register people from the public | Registrations (`/registrations`) | switch Registration Link, copy the address | Registrations tabs, then Families/Members |
| Change who heads a family | Families edit -> Change Head Of Family | new head, date, reason | `/family-history`, `/family-head-report` |
| Group families in a household | Households (`/add-household`) | Select Families, Head Of Household | `/households`, Family Profile card |
| Move a family to another parish | Families -> Request Transfer | destination, reason | Family Transfers tab of both parishes, then `/families` |
| Combine people into a new family | Family Formations | members, head, new family data | `/families`, History tab |
| Record a baptism etc. | Baptism (`/add-baptism`), Holy Eucharist, Confirmation, Matrimony, Anointing, Bereavement And Funerals | member, date, minister | register list, reports, certificates, Sacramental Records, Audit Report |
| Print a certificate | Baptism Report (`/baptism-report`) icon | choose Template | Report viewer |
| Let a member ask for a certificate | (member) Certificate Requests | entry, purpose | Certificate Approvals -> one-time view |
| Choose or design a certificate layout | Report Settings (`/report-settings`) | Use / New Template / Design | every certificate page |
| Put a pastor signature on certificates | My Profile (`/profile`) Signature, or Staff edit | PNG/JPEG <= 1 MB | certificate pastor line |
| Create a council, association, community | Council / Associations / Communities | name, date; then Members card | My Ministries for those members, Calendar (activities, meetings), reports |
| Add a ministry activity or meeting | the ministry list row Activities / Meetings | title, date, heads | `/activities`, My Ministries, Parish Calendar |
| Add a parish event on the calendar | Parish Calendar (`/add-calendar-item`) | title, category, time, recurrence | `/parish-calendar` (not `/events`) |
| Publish a public/parish event | Events (`/add-event`) | details, Roles audience, files | `/events`, dashboards, AI |
| Set Mass times | Mass Schedule (`/edit-mass-schedule`) places then Add Schedule | days, times, place, language | `/parish`, Calendar, view page |
| Record a Mass intention | Mass Requests (`/add-mass-request`) | member or visitor, intention, dates | Mass Requests, report, cluster dashboard |
| Post an announcement | Announcements (`/add-announcement`) | title, dates, Post To | Announcements, dashboards |
| Show a message from the pastor | Pastor Message (`/pastor-message`) | text | `/parish`, dashboards |
| Send a person a private message | Communication Center (`/communication-center`) | To, subject, text | recipient's Messages and bell |
| Add a role | Data Acquisition tab User Role | name | User Rights select, Staff roles |
| Give a role a page | User Rights (`/user-rights`) | Access per feature (own roles only) | the role's menu after next sign-in |
| Sell an item | Virtual Store (`/virtual-store`) Items -> Inventory | item, price, opening stock, Publish | member catalogue, orders |
| Add a new page to this portal | frontend module + menu script + AI catalog | see `CLAUDE.md` | AI knowledge drift check |
| Survey the parish | Survey (`/surveys`) | questions | `/survey-form`, results |

## 6. Cross-service links

| Other service | Shared object | How |
|---|---|---|
| Diocese | `dbo.Parish`, `dbo.ParishClergy`, `dbo.UserDetails`, `dbo.Vicariate`, `dbo.Cluster`/`ClusterParish`, `dbo.PriestHistory`, `dbo.Institution(Parish)` | Diocese creates and edits parishes, priests, clusters; the Parish portal reads them (`/diocese`, `/vicariate`, pastor lists, Pastor History, Cluster card) and writes the parish profile. Same portal folder `DPCommon` for religious person photos, news/event files, signatures (decision P28). |
| Diocese | `dbo.News*`, `dbo.ChurchEvent*`, `dbo.Newsletter*`, `dbo.Circular*`, `dbo.Announcement` with `ParishId NULL` | the diocese targets items at parishes and roles; they show here read only (F22, F23) |
| Diocese | `Parish.Notification` | `Diocese/ParishNotification` writes bell rows into this schema (scripts 146, 487) |
| Diocese | `Parish.DioceseCertificateTemplate`, `Diocese.usp_CertificateTemplate_Manage` | diocese certificate templates (script 925, F13) |
| Diocese -> legacy | `dbo.LegacySyncQueue` | profile save queues a copy, the Diocese worker applies it (F31) |
| ParishAcutis | `dbo.Parish`, `dbo.UserDetails`, `dbo.Role` (RoleType 0 system roles), `ParishAcutis.LiturgyReading`, `dbo.LoginTransfer` | Acutis creates parishes/admins/system roles; its Sign in as uses `Authentication/ConsumeLoginTransfer` (`/auto-login`); readings feed calendar and dashboard |
| Report | `Parish.usp_ModuleRight_GetAccess`, `usp Baptism/Eucharist/Confirmation/Matrimony#7`, `usp CertificateTemplate#5,6`, `usp CertificateRequest#11,12` | Report API reads/writes through Parish procedures; a change to their parameters breaks it (`../Report/database.md`) |
| AIAssistant | `Parish.ModuleFeature`/`ModuleRight`, Parish read tools, Published catalog `AIAssistant.*`, token claim `Portal` | F34 |
| Congregation / DPCommon | `dbo.CongregationParish`, `dbo.ReligiousPerson`, `ParishCongregation/*` | `/religious-congregations` read only; religious people pages |
| Event (own service) | `dbo.UserDetails.HasEventPortalAccess`, `u.ParishId` in Event procedures (script 079) | no Parish page writes Event data; a switched Parish token is refused by Event |
| Donor | none found in the Parish code | - |
| Seminary / Job Portal | CFR launch pattern `Authentication/AuthenticateLaunch` (`/sso/authorization`) is the same flow as Parish | no data shared |
| Institution portal | `dbo.Institution`, `InstitutionParish`, invitations (IN2) | `/institutions` here writes the shared register; staff of schools feed the Community Directory School tab |

## 7. Gotchas

1. **Member sign-in is a separate step.** Approving a registration or adding a family creates `Parish.Member` with no account; only Portal Access on the member form creates `dbo.UserDetails` (role 10). `Source/Database/2.Script/908_...` (`Parish.usp_Registration_Manage#2` sets `UserId NULL, HasPortalAccess 0`).
2. **Soft delete and disable.** Delete is soft (`IsDeleted`), "Disable" sets `IsArchived` and deactivates the login (route and API still say archive); a Head of Family cannot be deleted/disabled (-4); a family with live members cannot be deleted. `894_Parish_Member_BloodGroupOptional.sql`.
3. **My Ministries needs a linked member.** `MyMinistry_Get` resolves the user to `Parish.Member.UserId` (this parish) and keeps `Status = 1` rows only. `513_...SearchAllColumns.sql`.
4. **Program means two things.** `Parish.Program` (education programs, Data Acquisition, member form) is not `Parish.ParishProgram` (the Programs page, ministry-like, activity parent 6). `usp SupportData` vs `usp ParishProgram`.
5. **System roles are read only on User Rights.** Only a parish's own roles can be edited (-7 otherwise); Admin and the signed-in user keep feature 16 (-5). `641_Parish_UserRight_SystemRoleReadOnly.sql`.
6. **Rights apply at once on the API, but the sidebar follows the session.** `ModuleRight_GetAccess` is read fresh per request; the menu is in `sessionStore`. `906_...`, `app/stores/sessionStore.ts`. (Refresh after save: unverified.)
7. **Menu rows with person gates.** 306 Family Transfer: Head of Family only; 313 My Household: Head of Household only; 129: only in a live cluster; 312 Sacrament Applications: the Head applies (procedure decides). `usp Authentication_GetUser` v4, `usp ModuleRight_GetAccess` v4.
8. **Roles never decide for the member.** Role 10 gets 403 on certificate decisions, family transfer/formation, staff people pickers, register import rows, the staff mass request decisions (`ParishRoleIds.Member`); the pastor mobile and parish Notes are blanked for role 10. `backend.md` section 8 (O6).
9. **Correction requests: gate and page disagree.** `SacramentRequestController` list/approve/reject carry `[FeatureAccess(CertificateApprovals)]` (script 901: the staff side moved to Certificate Approvals "Correction Requests" tab) but `m/certificate-approvals` has no such tab and `m/registrations/pages/RegistrationListPage.tsx` still shows "Sacramental Requests"; a role with feature 3 and not 305 gets 403 there. Open mismatch (code wins: the API).
10. **Mass request decisions are e-mail only** (and only while `SMTPMailConfig:SendMailFlag` is 1), never a bell row; they are not on the calendar. `Services/MassRequest/MassRequestService.cs`.
11. **The calendar is a read union.** Own items cannot use the six activity categories; Events, Mass Requests and Daily Readings are not in it. `852_Parish_ParishCalendar_ActivityCategories.sql`.
12. **Registration link only for a main parish**, and approvals can fail with -97 (duplicate e-mail), -16 (member without address and family), -13 (code clash). `908_...`.
13. **Family Transfer Accept moves the whole family at once**, drops base community, moves only Member-role sign-ins, refuses staff accounts (-6) and code clashes; registers keep their parish. `858_Parish_FamilyTransferRequest_StaffSignIn.sql`.
14. **Certificates: one open item per entry** (statuses 1, 2, 6), a view burns the approval (Viewed) and needs Reissue; Return For Correction keeps the item open. `859_...`.
15. **Announcement authorship.** Edit/Delete: author, plus the Pastor for any; Admin and Pastor read every parish row. `514_...`.
16. **Households.** Approval of a public registration creates no household; Deactivate/Delete only without families; an inactive household is frozen. `907_...`.
17. **Mission parishes are hidden, not gone.** Menu row 34 still opens a not-found page; the API still returns mission parishes in Parish 360, Mass Requests, Mass Schedule, Dashboard counts (frontend drops them). `pages.md`.
18. **Base Community is gone** from screens and API; stored values are kept (`BaseCommunityId`); a transfer clears it. `851_...`.
19. **Dates.** "Today" for the store is `Parish.fn_StoreToday` (parish time zone from `dbo.Diocese.TimeZoneId`); the dashboard uses MM/DD/YYYY helpers; most other pages show server UTC dates. `pages.md` dashboard rows.
20. **Ids.** Family/member/staff/register codes use `Parish.CodeCounter` with the General Settings prefixes; manual mode requires typing; a clashing typed code is refused and the number stays used. `usp Baptism` comment.
21. **Cluster switch.** A switched session keeps the home role's rights in the sibling parish and every action scoped to the sibling; Report/Profile/MySacramentRequest do not re-check access per call. `backend.md` section 8.
22. **Notification dates.** Diocese notification Start/End dates are not honoured by the bell (open). `backend.md` section 8.
23. **Dashboard Parish Calendar shortcut** goes to `/events`. `m/dashboard/utils/dashboardUtils.ts`.
24. **AI catalog drift.** A page, field, action or endpoint change without re-extraction leaves the chat answering from stale knowledge; run `scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1`. `CLAUDE.md`.
25. **Report data is live, not cached for you.** Reports read the register on every run; no write hook invalidates them (see F29).
