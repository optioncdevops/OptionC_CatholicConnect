# Portal Menus: Parish, Diocese and Acutis

> **What this is:** the complete catalogue of the sidebar menus of the three portals built so far (Diocese, Parish, Acutis), every menu and submenu with its route, its state (developed or not) and the main columns of its page, followed by a proposal to simplify the menus. Prepared on 2026-11-18.
>
> **Sources:** the live menu tables of the development database `optionccom_parish` (`Diocese.ModuleFeature`, `Parish.ModuleFeature`, `ParishAcutis.ModuleFeature` and their `ModuleRight` tables, read on 2026-11-18), the seed scripts `Source/Database/2.Script/008`, `020`, `054` and `096`, the routes and pages of the apps `Source/Frontend/{diocese,parish,parish-acutis}`, and the migration checklists `Doc/Migration/{DiocesePortal,ParishPortal,ParishAcutis}/MAPPING.md` with their `Inventory/` files (for the pages not built yet). Column headers, buttons and form labels are copied from the code.
>
> **Scope:** the Event and Donor portals are not covered. When this document and the code disagree, the code wins.
>
> **Superseded for the Diocese portal (2026-11-19).** The owner gave a new Diocese menu on 2026-11-19 (`Doc/Migration/OptionCDioceseApi/03-implementation-plan.md` section 4.1), built by script `Source/Database/2.Script/142_Diocese_ModuleFeature_SchoolMenu.sql`: sections Diocese, Communication, Administration and Reports, 14 new rows 45 to 58 for the legacy school system pages and an all-ministries page (`Diocese.ModuleFeature` 57 rows on the development database). Of the 13 new routes, 11 are developed (Diocese phase 11, 2026-11-19; `.claude/architecture/Diocese/pages.md`): Ministries (`/ministries`, the Diocese API), and, from the legacy school system through the Diocese API, Diocese Directory (`/diocese-directory`), Catholic Schools (`/catholic-schools`, with `/catholic-school-details`), Catholic School Directory (`/catholic-school-directory`), Student Search (`/student-search`), School Group List (`/school-groups`), Notification (`/notifications`, Schools and Parishes tabs; the parish notifications are the Diocese API's), Data Request (`/data-requests`), File Library (`/file-library`), Training (`/training`) and School Reports (`/school-reports`). Support (`/support`, row 57) was built too and removed at the owner's request on 2026-12-04: its page and route are gone and script `674_Diocese_ModuleFeature_RemoveSupport.sql` (written, not applied) deletes the row and its rights. Scholarships (`/scholarships`) is left out by the owner (decision O11): its row 56 is hidden by script 144 and the route shows a placeholder that says the module is deferred ("Module Deferred"). It replaces the Diocese target menu of section 8.3 and, for the Diocese portal, decision 5: **User Rights stays in the Diocese and Parish menus**. The Diocese tables of sections 1, 3 and 6 and Appendix A still show the menu of 2026-11-18. The Parish menu change of that plan (section 4.2) is not built yet, so the Parish sections here are unchanged.
>
> **Superseded for the Parish portal (2026-11-19).** The owner gave a new Parish menu on 2026-11-19 (`Doc/Migration/OptionCDioceseApi/03-implementation-plan.md` section 4.2), built by script `Source/Database/2.Script/148_Parish_ModuleFeature_OwnerMenu.sql` (Parish phase 14): sections Parish, Worship & Scheduling, Administration and Reports, 83 rows (81 active: 4 section headers, 8 groups, 69 links of which 67 are developed and 2 Coming Soon, Alerts and Institute), the new rows 111 Parish 360 View and 112 Notifications, and 62 Mass Requests and 75 Mass Requests (General Reports) brought back (owner decision O7); role 10 Member gets default rights (plan section 4.3). Section 4 shows the new tree; the tables of sections 1, 4, 6 and 8 otherwise describe the menu of 2026-11-18.
>
> **Virtual Store added to the Parish portal (2026-11-25, script `485_Parish_VirtualStore.sql`, applied to the development database on 2026-11-25; the page is built, `parish/src/modules/virtual-store`, 2026-11-25, and passes `npm run check` but has not been opened against a database).** Two rows of `Parish.ModuleFeature`: **117 Virtual Store** (`/virtual-store`, a top item of the Administration section at SortOrder 48, icon `Store`, right after General Settings) and **118 Store Settings** (a child of 117 with the route marker `/virtual-store/settings`: it is not drawn in the sidebar because its parent has a route, and User Rights lists it under Virtual Store). Default rights: Admin, Pastor and Staff Read/Write and the Associate Pastor, Assistant Pastor and Member Read Only on 117; only the Admin on 118. One route serves every role: Read/Write sees the tabs Items, Categories and Store Settings, a Read Only role the member catalogue. See `Doc/Backend/VirtualStore.md`.
>
> **Report Settings added to the Parish portal (2026-11-30, script `612_Parish_CertificateTemplate.sql`, with the Classic and Modern rows of `627_Parish_CertificateTemplate_ClassicModern.sql`, both applied to the development database; the page is built, `parish/src/modules/administration/report-settings`, and passes `npm run check`; browser-tested on the development database on 2026-12-02, the Save of a sacrament choice not exercised).** One row of `Parish.ModuleFeature`: **127 Report Settings** (`/report-settings`, a top item of the Administration section at SortOrder 48, icon `FileText`; the menu sorts by SortOrder then Id, so it comes after General Settings 65 and Virtual Store 117). Default rights: Admin and Pastor Read/Write, Staff Read Only. The page has one tab per sacrament certificate (Baptism, First Holy Communion, Confirmation, Holy Matrimony; one card per sacrament until 2026-12-02) where the parish picks the layout it prints (Standard, Classic or Modern, each a small tile with a preview picture, chosen with its Use button); a Read Only role sees the tiles without any button. Since 2026-12-01 (certificate designer, script `642_Parish_CertificateTemplate_Designer.sql`, applied to the development database on 2026-12-02, browser-tested there on 2026-12-02) a Read/Write role also creates, copies, renames, deletes and designs the parish's own templates (the sub-page `/report-settings-designer`, no menu row of its own), and since 2026-12-03 gives a parish template a banner image for its tile (script `673_Parish_CertificateTemplate_Banner.sql`, applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live); no new menu row). Since 2026-12-14 (script `925_Parish_CertificateTemplate_Diocese.sql`, applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live); no new Parish menu row) the banner is chosen in the template dialog and the page also shows the templates of the parish's diocese, read only, and marks the one the diocese set for all its parishes "Set By Diocese" (Diocese menu row 76, below). See `Doc/Backend/SacramentCertificates.md` sections 4 and 5.
>
> **Two prototype pages with their menu rows applied to the development and local databases (2026-12-22, owner request, frontend only, sample data, no API).** Diocese `/clergy-assignments` (Clergy Assignments And Records, seven tabs: Parish, Cluster, Institutions, Outside For Study, Outside Clergy, Diocese Office, Clergy Records; `diocese/src/modules/directory/clergy-assignments`) is the intended successor of row 33 Transfer (`/pastor-transfer`), which stays; Parish `/census-figures` (Parish Census Figures; `parish/src/modules/administration/census-figures`). Script `946_Diocese_ModuleFeature_ClergyAssignments.sql` adds Diocese row 77 "Clergy Assignments" (Kind 2, under 13 Directory, the SortOrder of 33 Transfer, after it) and script `947_Parish_ModuleFeature_CensusFigures.sql` adds Parish row 314 "Census Figures" (Kind 1, Administration, icon ClipboardList, the SortOrder of 65 General Settings); each copies the rights of a sibling page (33 Transfer, 65 General Settings). Both were applied twice to the development database `optionccom_parish` and to `optionccom_parish_local` and checked. **Open:** Pilot, Staging and Live do not have the rows yet, so there neither page is in the sidebar or in User Rights (both open by URL). Not in the counts below.
>
> **My Family added to the Parish portal (2026-12-07, phase 16 step B, owner decisions F4 and F16; script `848_Parish_MemberPortal.sql`, applied to the development database on 2026-12-07; the pages are built, `parish/src/modules/my-family`, and pass `npm run check`, not browser-tested).** Three rows of `Parish.ModuleFeature`: **300 My Family** (a folder of the Parish section, Kind 1, no route, icon `House`, SortOrder 12: after the Parish pages, before People) with **301 Family Profile** (`/family-profile`) and **302 Sacramental Records** (`/sacramental-records`); default right Read Only for role 10 Member on 301 and 302, no other role (a staff account linked to a member may get them from User Rights). Details in Appendix B, rows 301 and 302.
>
> **Base Community removed from the Parish portal (2026-12-08, owner request; script `851_Parish_BaseCommunity_Remove.sql`, applied to the development database twice on 2026-12-08).** `Parish.ModuleFeature` 44 "Base Community" (`/base-communities`) is inactive, so the menu and User Rights no longer offer it; the pages `/base-communities`, `/add-base-community`, `/edit-base-community` and the `BaseCommunity` and `BaseCommunityActivity` endpoints are removed, the Family form has no Base Community field, the Activities calendar has no Base Communities category and the Parish 360 View no Base Communities tile. The data stays in the database (owner decision: hide, do not drop). Communities (43) are a different page and unchanged.
>
> **Households added to the Parish portal (2026-12-08, phase 16 step D, owner decisions F12 and F17 to F20; script `852_Parish_Household.sql`, applied to the development database twice 2026-12-08, db-test 46/46 and E2E 15/15 passed; the pages are built, `parish/src/modules/people/households`, and pass `npm run check`, not browser-tested).** `Parish.ModuleFeature` **303 Households** (`/households`, Kind 2, a child of 4 People, SortOrder 14: after Families); default right Read/Write for roles 1, 6, 7, 11 and 12 (as Families), none for role 10 Member. The Family Profile (129) shows a Household card when the family is in a household (F20).

> **Certificate Requests added to the Parish portal (2026-12-08, phase 16 step C, owner decisions G8 to G11, F4, F8 to F11; script `853_Parish_CertificateRequest.sql`, applied to the development database twice 2026-12-08, db-test 41/41, E2E 13/13; the pages are built and pass `npm run check`, not browser-tested):** My Family > Certificate Requests (132, role 10 Read/Write) and the main menu item Certificate Approvals (133, icon ClipboardCheck, roles 1, 6, 7, 11, 12 Read/Write). The certificate choice of Sacramental Requests is retired (corrections only). **Return For Correction (2026-12-09, script `859_Parish_CertificateRequest_ReturnForCorrection.sql`, applied to the development database twice, db-test 10/10, E2E 14/14; `npm run check` passes, not browser-tested, UI-25):** Certificate Approvals returns a pending certificate with a reason (status Returned For Correction); on Certificate Requests the member uses Correct And Resubmit (purpose and remarks, back to Pending) or Cancel Request. No new menu row.

> **Phase 16 menu ids moved (2026-12-08, owner decision, script `854_Parish_PhaseSixteenMenu_Renumber.sql`, applied to the development database):** My Family 128 -> 300, Family Profile 129 -> 301, Sacramental Records 130 -> 302, Households 131 -> 303, Certificate Requests 132 -> 304, Certificate Approvals 133 -> 305 (128 and 129 are used by other streams). The ids in this document are the new ones; dated history keeps the old.

> **Family Transfers added to the Parish portal (2026-12-09, phase 16 step E, owner decisions F5 to F7, F21, F22; scripts `855_Parish_FamilyTransferRequest.sql` and `856_Parish_FamilyTransferRequest_ListPaging.sql`, applied to the development database twice 2026-12-09, db-test 37/37, E2E 13/13; the pages are built and pass `npm run check`, not browser-tested):** My Family > Family Transfer (306, `/family-transfer`, role 10 Read/Write; only the Head of Family may ask) and the main menu item Family Transfers (307, `/family-transfers`, icon RefreshCw, roles 1, 6, 7, 11, 12 Read/Write; since 2026-12-10, script 889, a tab of Families, see "Parish menu order" below). The immediate Transfer of the Families page is gone (F5): its row action is now Request Transfer, and a family moves only when the destination parish accepts the request (F21).
> **Family Formations added to the Parish portal (2026-12-09, phase 16 step F, owner decisions F23 to F26; script `857_Parish_FamilyFormation.sql`, applied to the development database twice 2026-12-09, db-test 35/35, E2E 13/13; the pages are built and pass `npm run check`, not browser-tested):** the main menu item Family Formations (308, `/family-formations`, icon UserPlus, roles 1, 6, 7, 11, 12 Read/Write) with the tabs Requests and History; two adult members of different families form a new family in the parish of one of them, started by parish staff only (no member consent and no Member Portal page, F23) and completed by the destination parish's approval. The Family History page gained a Family Formation History card. Script 858 (same day) refuses a Family Transfers acceptance when a moving member's sign-in holds a staff role. Since script 895 (owner request 2026-12-11, applied to the development database twice, db-test 10/10, E2E 15/15; not browser-tested) a new family is formed from one to 20 members of any age of this parish and at most one other parish, headed by an adult: the New Family Formation dialog has no Member Reference, Date Of Birth or Find Member; the members are picked from lists (Other Parish, Member Of, Member, Relationship In The New Family, Add Member, a members grid), and the grids show one Members column.
> **Member self-service and My Parish Profile added to the Parish portal (2026-12-10, owner request after the demo at demo.optionc.com/parish; script `885_Parish_MemberSelfService.sql`, applied to the development database 2026-12-10, db-test 26/26; the pages are built, not browser-tested).** New menu row **310 My Parish Profile** (`/my-parish-profile`, Kind 2 under 300 My Family, SortOrder 12; default right Read Only for role 10 Member only; 309 is the Virtual Store "Master" row of script 796). Owner decisions 2026-12-10: General Settings (65) gains a Member Portal section with two switches, both off by default; with a switch off the page is read only (no request-update workflow); the Head of Family may then update the family's home phone, e-mail and addresses on Family Profile (301), a member the own mobile, e-mail and photo on My Profile; names, dates of birth, relationships and sacraments stay with the parish office. Family Profile and Sacramental Records (302) show the sacrament status; Add Family (5) gets "Create As Household" (the Households of 303). Details in Appendix B, rows 5, 65, 301, 302 and 310.
> **Parish menu order (2026-12-10, owner request "move the New Registration and Certificate Approvals menu under the parish module, give Family Transfers as a tab in the Families menu, swap the order of Families and Households, bring Family Formation next to People"; script `889_Parish_ModuleFeature_ParishMenuOrder.sql`, applied to the development database twice 2026-12-10, db-test 10/10; `npm run check` passes, not browser-tested).** Only the order and place of seven rows change; ids, titles, routes and rights stay. The top block is Dashboard, Cluster Dashboard, Parish 360 View (111); the Parish section (30) opened with New Registrations (3) and Certificate Approvals (305) until script 891; in People, Households (303) comes before Families (5); Family Formations (308) follows People. Family Transfers (307) is no longer a menu item: it is a rights row under Families (like the Parish Store tab rows 119 to 126 under 117), User Rights lists it as Families > Family Transfers, and the Families page shows the tabs Families and Family Transfers, the second only to a role with Read Only or Read/Write on 307. `/family-transfers` opens Families on that tab (the saved notifications link to it).
> **New Registrations and Certificate Approvals next to Community Directory (2026-12-11, owner request "Move the new registration and Certificate Approvals menu next to Community Directory"; script `891_Parish_ModuleFeature_RegistrationsNearDirectory.sql`, applied to the development database twice 2026-12-11, db-test 8/8; no frontend or backend change).** Only the SortOrder of six rows changes; ids, titles, routes, icons and rights stay. New Registrations (3) and Certificate Approvals (305) leave the top of the Parish section and come right after Community Directory (311), before People; Institutions, Religious Congregations, My Family and Community Directory keep their order. Row 311 is on the development database only (no script on this branch adds it); without it the two rows follow My Family, and 891 must be run again after the script that adds 311.
> **Registration link switch moved and id prefixes optional (2026-12-11, owner requests; script `892_Parish_RegistrationLinkSwitch.sql`, applied to the development database twice 2026-12-11, db-test 9/9; `npm run check` passes, not browser-tested).** No menu row changes. The Enable Registration Link switch leaves General Settings (65) for the Registration Link card of New Registrations (3), saved on every toggle; the General Settings prefix fields are labelled "... Id Starts With" and none is required. Detail: the two page entries below.
> **My Household added to the Parish portal and the household retire rule (2026-12-14, owner requests; scripts `906_Parish_MyHousehold.sql` and `907_Parish_Household_DeactivateWithoutFamilies.sql`, both applied to the development database twice 2026-12-14, db-test-906 19/19; `npm run check` passes, not browser-tested).** New menu row **313 My Household** (`/my-household`, Kind 2 under 300 My Family; default right Read Only for role 10 Member), shown in the menu and allowed by the API only to the Head of Household (like 306 Family Transfer for the Head of Family, script 905). The My Family order is now 301 Family Profile, 313 My Household, 304 Certificate Requests, 312 Sacrament Applications, 306 Family Transfer, 302 Sacramental Records. Family Profile (301) shows the Household card to every member whose family is in a household. On Households (303) a household may be made inactive, like deleted, only when no family is associated: Deactivate and Delete are offered only then (owner request 2026-12-14). Detail: rows 301, 303 and 313 below.
> **Family member requests (2026-12-14, owner request; script `908_Parish_FamilyMemberRequest.sql`, applied to the development database twice 2026-12-14, db-test-908 20/20; `npm run check` passes, not browser-tested).** No new menu row. On Family Profile (301) the Head of Family of an active family has the button Add Family Member and the card Family Member Requests; the request goes to New Registrations (3), Member Requests tab, and once approved the person is a member of the head's family. New Registrations shows where each registration came from (owner choice: Application or Public Registration, on this page only). Detail: rows 3 and 301 below.
>
> **Community Directory added to the Parish portal (2026-12-10, owner request, step 1: listing only; script `860_Parish_CommunityDirectory.sql`, applied to the development database twice; the page `parish/src/modules/parish/community-directory` passes `npm run check` and was checked in the browser):** the main menu item Community Directory (311, `/community-directory`, icon BookUser, SortOrder 12: after Religious Congregations in the Parish section; roles 1, 6, 7, 11, 12 Read Only; not role 10 Member until the privacy step) with the counts and the tabs Families, Staff, Associations, Councils and Communities. Messaging, "I'm interested" and the privacy / My Listing choices of the design page `directory.html` are later steps. Menu ids 309 and 310 are taken on the development database, hence 311.

> **Community Directory, the design tabs and My Listing (2026-12-10 / 11, owner request and decisions of 2026-12-11; scripts `863` to `867`, applied to the development database twice each):** the page now has the tabs Parish, Members, Ministries, Parish Staff, Parish Council, School and Groups, a directory search and Message icon buttons (they open the Communication Center on New Message for a person with an active sign-in, never the signed-in user). **Role 10 Member has Read Only on 311 by default since script 866**, so every role opens the directory. A household is listed only after it opts in under My Profile > Account & Security > Privacy Settings (`/account-security`, not a menu entry; any family member with a sign-in may change it), and what it chooses to share applies to every viewer, staff included. Not built: the family photo switch ("I'm Interested" came with script 880, below).
>
> **Community Directory, "Who to contact for..." (2026-12-11, owner request; script `868_Parish_DirectoryContact.sql`, applied to the development database twice):** the Parish tab shows the card Who To Contact For (topics and who to contact for each, a Message icon when the topic's person may be written to). **Default rights on 311 changed: roles 1 Admin and 6 Pastor are Read/Write**; roles 7, 11, 12 and 10 Member stay Read Only. A Read/Write role gets a Manage button that opens `/directory-contacts` (list with Add Topic, Edit, Delete) and `/add-directory-contact`, `/edit-directory-contact` (Topic, Contact Name, Phone, Email, Message To, Display Order; at most 50 topics per parish); for a Read Only role the card is hidden while the list is empty. These pages are not menu entries. Script `869` fixes the School tab leaders: a leader is a staff member whose job role is in the role category Head or Deputy Head of any institution. Not yet clicked through in the browser.
>
> **Community Directory, "I'm Interested" (2026-12-14, owner request; script `880_Parish_MinistryInterest.sql`, applied to the development database):** no menu or right change (the action needs only Read Only on 311). On the Ministries and Groups tabs a card the signed-in user serves in shows "You Serve Here"; any other active card has "I'm Interested", which opens the dialog "Interested In {Name}?" (optional "Anything To Add?", Send / Cancel) and sends a portal message (Communication Center) to the ministry's leader, or to the parish office when no leader signs in; the button then shows "Interest Sent". A person tells a ministry once. Not yet clicked through in the browser.
>
> **Virtual Store page reworked (2026-11-25, to the owner's mockups; script 486 applied on 2026-11-25).** Still one menu link, 117 `/virtual-store`; the page differs by role. Read/Write: the tabs Virtual Store (the dashboard), Items, Category and Master Stock Update, and an Add Item button. Read Only: the member catalogue (banner, category chips, search, sort, grid or list, cards, Our Parish Store, Purchase In Person Only) (since 2026-11-27 the member note reads Online Ordering Not Available Yet, Order Online And Collect or Order Online, Collect Or Delivery; the settings Allow Pay At Pickup and Allow Cash Or Check On Delivery were removed from the screens). **Store Settings (118) is no longer a tab**: it is the page `/store-settings`, opened from the Quick Actions of the dashboard for a role with a right on 118; the row 118 and its `/virtual-store/settings` route marker are unchanged (they carry the right).
>
> **News added to both portals (2026-11-23).** Script `Source/Database/2.Script/158_dbo_News.sql` adds `Diocese.ModuleFeature` 59 "News" (`/news`, a top item of the Communication section right after Announcements, icon `FileText`) and `Parish.ModuleFeature` 114 "News" (`/news`, a child of 17 Communication right after Announcements); each role gets on News the right it holds on Announcements. Both are developed (Diocese phase 11 / Parish phase 15 communication content, `.claude/architecture/Diocese/pages.md` and `.claude/architecture/Parish/pages.md`): a server-bound list (Title, Category, Type, News Date, Status, Publish At, Featured; the Parish list also a Source filter and a Diocese badge), the add, edit and view pages; a diocese item is read only in the parishes and roles it is aimed at. The Diocese Data Acquisition page has a sixth tab, "News Category". The tables below do not show these rows.
>
> **Events added to both portals, Diocese Calendar developed (2026-11-24).** Script `Source/Database/2.Script/161_dbo_ChurchEvent.sql` adds `Diocese.ModuleFeature` 60 "Events" (`/events`, a top item of the Communication section right after News, icon `CalendarDays`) and `Parish.ModuleFeature` 115 "Events" (`/events`, a child of 17 Communication right after News); each role gets on Events the right it holds on Announcements. Both are developed (Diocese phase 11 / Parish phase 15 communication content step B, `.claude/architecture/Diocese/pages.md` and `.claude/architecture/Parish/pages.md`): the page has a **List** tab (server-bound: Title, Category, Start, End, Time or "All Day", Recurrence, Venue, Status, Featured; filters Category, Status, Featured, When; the Parish list also a Source filter and a Diocese badge) and a **Month** tab (the occurrences of the month, a Category filter), and the add, edit and view pages; a diocese event is read only in the parishes and roles it is aimed at. **Diocese 40 Diocese Calendar (`/diocese-calendar`) is no longer "Coming Soon":** it shows the same Month view, read only, to a role with a read right on Diocese Calendar (the Google Calendar embed stays postponed). The Diocese Data Acquisition page has a seventh tab, "Event Category". The tables below do not show the Events rows, and their counts still give Diocese Calendar as "Coming Soon".

> **Convert To News on Events (2026-11-26, both portals, no menu change).** On `/events` (When = Past) a Published event the user may edit has the row action Convert To News, and `/view-event` shows the Convert To News button once the event is over; both need Read/Write on Events and on News. The dialog asks for the news category; the API (`News/ConvertEventToNews`, script `489_dbo_News_FromEvent.sql`) makes a Draft news item from the event (title, descriptions, date, audience, banner, gallery and flyer copied; the event is not changed) and the page opens it in Edit News. An event converts once: a second try opens the news item made earlier.
>
> **Newsletter added to the Diocese portal, Parish Newsletters replaced (2026-11-24).** Script `Source/Database/2.Script/163_dbo_Newsletter.sql` adds `Diocese.ModuleFeature` 61 "Newsletter" (`/newsletters`, a top item of the Communication section right after Events, icon `BookOpen`); each role gets on it the right it holds on Announcements. `Parish.ModuleFeature` 20 "Newsletters" (`/newsletters`) keeps its id, route and rights; only its sort order changed (54, so it follows Events). Both portals now show the same new module (Diocese phase 11 / Parish phase 15 communication content step C, `.claude/architecture/Diocese/pages.md` and `.claude/architecture/Parish/pages.md`): page title "Newsletter"; a **Current Issues** strip (the current issue of each publication) above the server-bound archive (Title, Publication, Issue Period, Issue Date, Current, Status, Featured; filters Publication, Year, Status, Featured; the Parish list also a Source filter and a Diocese badge; row actions View, and Edit, Mark As Current / Clear Current, Delete where the row is editable), and the add, edit and view pages (`/add-newsletter`, `/edit-newsletter`, `/view-newsletter`); Open (save the issue file or open the external link) is on the view page only; a diocese newsletter is read only in the parishes and roles it is aimed at. The Diocese Data Acquisition page has an eighth tab, "Newsletter Publication". The tables below do not show the Diocese row 61; the Parish row 20 and its detail (section "20. Administration > Communication > Newsletters") were updated to the new page.

> **Circulars added to both portals (2026-11-24).** Script `Source/Database/2.Script/165_dbo_Circular.sql` adds `Diocese.ModuleFeature` 62 "Circulars" (`/circulars`, a top item of the Communication section right after Newsletter, icon `FileText`, sort order 29) and `Parish.ModuleFeature` 116 "Circulars" (`/circulars`, under 17 Communication, sort order 54); each role gets on it the right it holds on Announcements (Diocese 5, Parish 21; also in `ParishAcutis.DioceseDefaultRight` for new dioceses). No Circulars item or placeholder existed before. In the Parish menu sort order 54 is shared with 20 Newsletters and 91 Pastor Message; the menu orders by sort order, then id, so the three show as Newsletters, Pastor Message, Circulars (open: give Circulars its own sort order in a later script if the owner wants another place). Both portals show the same module (Diocese phase 11 / Parish phase 15 communication content step D, `.claude/architecture/Diocese/pages.md` and `.claude/architecture/Parish/pages.md`): page title "Circulars"; a server-bound list (Number, Title, Category, Issued By, Issue Date, Status with the Withdrawn / Superseded badges, Acknowledgment; filters Category, Issued By, Year, Status, Language, Featured; the Parish list also a Source filter, a Pending Acknowledgment switch and a Diocese badge, its Acknowledgment column read from the server; the Diocese column shows "acknowledged / target"), and the add, edit and view pages (`/add-circular`, `/edit-circular`, `/view-circular`); the Parish view page has Acknowledge (once for the whole parish, asked first); the Diocese portal also has the acknowledgment report page `/circular-acknowledgments` (reached from the list and the view page, not from the menu). The Diocese Data Acquisition page has a ninth and a tenth tab, "Circular Issuer" and "Circular Category". The tables below do not show the rows 62 and 116.
> **Prayer pages added to the Parish portal (2026-12-09).** Script `Source/Database/2.Script/858_Parish_Prayer.sql` adds `Parish.ModuleFeature` 130 "Prayer Requests" (`/prayer-requests`, the staff part: every request with its real requester, the hide / show, close and Mass intention actions, the delete, and the Prayer Chain Members tab) and 131 "Prayer Wall" (`/prayer-wall`, the member part: the wall of intentions with I Prayed, the Submit A Prayer Request form and My Prayer Requests), both top items after 62 Mass Requests. Built from the "Prayer requests & wall" tab of the demo `https://demo.optionc.com/parish/prayer.html#prayer` in `Source/Frontend/parish/src/modules/communication/prayer-wall` and `prayer-requests` (`.claude/architecture/Parish/pages.md`). The tables below do not show rows 130 and 131. **Single menu (2026-12-09, script `860_Parish_ModuleFeature_PrayerSingleMenu.sql`, applied twice to dev):** one menu item "Prayer" (feature 131, `/prayer`, Kind 1) with the tabs Prayer Wall, Submit A Prayer Request, My Prayer Requests (right on 131; Submit needs Read/Write) and, for roles with a right on feature 130, Prayer Requests and Prayer Chain Members; 130 is now a Kind 2 child row of 131 (route marker `/prayer-requests`, not drawn in the sidebar, rights unchanged); the page is `modules/communication/prayer/pages/PrayerPage.tsx` (route `prayerRoutes`), the old `/prayer-wall` and `/prayer-requests` pages and routes are removed and their partials are reused.
>
> **Seminaries added to the Diocese portal (2026-11-30, owner approved; script `Source/Database/2.Script/626_Diocese_ModuleFeature_Seminaries.sql`, written, not applied).** `Diocese.ModuleFeature` 74 "Seminaries" (`/seminaries`, a top item, Kind 1, icon `GraduationCap`, the SortOrder of Directory 13 so it is drawn after it), Read/Write for role 1 Admin in every live diocese and in `ParishAcutis.DioceseDefaultRight`. The page (`diocese/src/modules/seminaries`, with `/add-seminary` and `/edit-seminary`) adds the diocese's seminaries and their first Seminary Portal Administrator. The Congregation portal got the same page as its feature 15 (script 627, Provincial only); that portal is outside the scope of this document.

> **Report Settings added to the Diocese portal (2026-12-14, owner request and decisions; script `Source/Database/2.Script/925_Parish_CertificateTemplate_Diocese.sql`, applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live); the page is built, `diocese/src/modules/administration/report-settings`, not browser-tested).** `Diocese.ModuleFeature` **76 "Report Settings"** (`/report-settings`, a top item (Kind 1, no parent) with the SortOrder of 35 General Settings, so it is drawn after it; icon `FileText` as Parish 127), Read/Write for role 1 Admin in every live diocese and in `ParishAcutis.DioceseDefaultRight`; other roles get it on User Rights. The diocese designs certificate templates (New / Copy / Edit with a banner, Design in the DevExpress designer `/report-settings-designer`, no menu row of its own, Delete) and sets one per sacrament for all its parishes (Set For All Parishes, Stop For All Parishes); each parish then prints with it, marked "Set By Diocese" on its own Report Settings (127), until it picks another one. See `Doc/Backend/SacramentCertificates.md` section 5.

> **Seminaries added to the Acutis portal (2026-12-01, owner decision "Add + oversight"; scripts `636_Seminary_AcutisSeminary_Manage.sql` and `637_ParishAcutis_ModuleFeature_Seminaries.sql`, applied 2026-12-01).** `ParishAcutis.ModuleFeature` 18 "Seminaries" (`/seminaries`, a top item of Administration, icon `GraduationCap`), Read/Write for role 1 Acutis Admin: every seminary of every owner, Add, Edit, Activate / Deactivate, Transfer Ownership (section 5).

> **AI Integration menu of the Acutis portal (2026-12-07, scripts 013, 027, 030 and 073 of the old history, since 2026-12-14 one file, `Source/Database/AIAssistant/025_AIAssistant_Menu.sql` (ids 19 to 22 and 24 to 28 in one transaction; **AI Providers & Models is id 28 since 2026-12-14**: it was id 23, which the Institutions page also uses, so script 025 moves an old id 23 AI row, with its rights, to 28; the old scripts are applied to the shared development database on 2026-12-08, not to Pilot, Staging or Live).** A group "AI Integration" (id 19) with eight pages (AI Settings, row 27, script 073, 2026-12-10, is the eighth and is not applied to the shared database yet), **all developed** in `parish-acutis`: AI Customers (`/ai-customers`, feature 20, with `/add-ai-customer`, `/edit-ai-customer` and `/ai-customer-users`), AI Usage (`/ai-usage`, 21), AI Keys (`/ai-keys`, 22), AI Providers & Models (`/ai-providers`, 23), AI Knowledge (`/ai-knowledge`, 24, with `/ai-knowledge-version`, `/ai-knowledge-page` and `/ai-knowledge-freshness`), AI Rules (`/ai-rules`, 25, with `/add-ai-rule` and `/edit-ai-rule`) and AI FAQ (`/ai-faq`, 26, with `/add-ai-faq`, `/edit-ai-faq` and `/ai-questions`) and AI Settings (`/ai-settings`, 27, icon `Settings`). Read/Write for role 1. The ids 19 to 27 follow the Seminaries row (id 18, script 637), the highest id in use before them. The rows are listed in section 5 below; Appendix D does not list them yet.
> **Parish Calendar replaces the Liturgy Calendar (2026-12-07, owner request; script `Source/Database/2.Script/851_Parish_ParishCalendar.sql`, applied to the development database).** `Parish.ModuleFeature` 58 "Liturgy Calendar" `/liturgy-calendar` becomes "Parish Calendar" `/parish-calendar` (id and rights unchanged; re-running 054 or 148 restores the old title, so 851 runs again after them). The page (`parish/src/modules/worship-and-scheduling/parish-calendar`) shows the parish's own calendar items (Add Item) together with its activities, meetings, worship services, rehearsals, mass schedule and the Acutis readings, colour coded by category, as a Month View or a List View with category filter chips (card 58 in Appendix B). The Acutis portal's own Liturgy Calendar (feature 9) is unchanged. 2026-12-08 (owner requests): Add Item offers only the categories the Activities page does not fill (script `852_Parish_ParishCalendar_ActivityCategories.sql`, applied to the development database), and the Activities page (98) has no calendar of its own any more: every activity is shown here.

## Contents

1. [Summary](#1-summary)
2. [How the menu works](#2-how-the-menu-works)
3. [Diocese portal menu](#3-diocese-portal-menu)
4. [Parish portal menu](#4-parish-portal-menu)
5. [Acutis portal menu](#5-acutis-portal-menu) (and 5A, the Institution portal menu)
6. [Pages not developed](#6-pages-not-developed)
7. [The same feature in several portals](#7-the-same-feature-in-several-portals)
8. [How the menus can be simplified](#8-how-the-menus-can-be-simplified)
9. [Findings to fix, found while preparing this document](#9-findings-to-fix-found-while-preparing-this-document)
10. Appendices A to D: page details (one card per menu page: page type, columns, filters, actions, form fields, sub-pages, API, legacy page, notes)

---

## 1. Summary

| Portal | App (dev port) | Menu table | Rows | Section headers | Groups | Menu links | Developed | Coming Soon | Hidden in the seed |
|---|---|---|---|---|---|---|---|---|---|
| Diocese | `diocese` (5183) | `Diocese.ModuleFeature` | 43 | 5 | 4 | 34 | 27 | 7 | 0 |
| Parish | `parish` (5184) | `Parish.ModuleFeature` | 79 shown (106 in the seed) | 6 | 8 | 65 | 63 | 2 | 27 (inactive or dropped) |
| Acutis | `parish-acutis` (5181) | `ParishAcutis.ModuleFeature` | 9 | 2 | 0 | 7 | 7 | 0 | 0 |
| Institution (Institutions IN2, 2026-12-02; IN5 2026-12-04; not in the totals below) | `institution` (5191) | `Institution.ModuleFeature` | 12 (10 + 11 and 12 of IN5, no route) | 2 | 0 | 8 | 8 | 0 | 0 |
| **Total** | | | **131 shown** | **13** | **12** | **106** | **97** | **9** | **27** |

**Institutions IN4 / IN5 (2026-12-02 to 04, scripts written, not applied; not in the counts above):** Diocese row **75** Institution Report `/reports/institutions` (under 31 General Reports, script 832), Parish row **128** Institution Report `/institution-report` (under 69 General Reports, script 833), Acutis row **23** Institutions `/institutions` (Administration, script 836); the Congregation portal adds no row (its report opens from the Institutions page, feature 8). Each is described in its portal's section below.

**Cluster Dashboard (2026-12-08, owner request; script `856_Parish_ClusterParish.sql` applied to the development database 2026-12-08, not to Pilot, Staging or Live; not in the counts above):** Parish row **129** Cluster Dashboard `/cluster-dashboard` (top item, icon `Network`, SortOrder 1, right after Dashboard; default Read/Write for Admin and Pastor). The API leaves it out of the menu while the user's own parish is in no live cluster. Described in section 4 and Appendix B.

- **Developed** = the route opens a real page (list, form, report or calendar) backed by the API. Most of these are "Tested" in the migration checklists (built, unit-tested, checked end to end); the owner's browser click-through is still open for nearly all of them.
- **Coming Soon** = the menu row is shown, but the route opens the shared "Coming Soon" placeholder (`modules/placeholder/routes.tsx`, list `PENDING_PATHS`). Diocese: the six Sacramental Reports (and `/scholarships`, whose menu row is hidden since 2026-11-19); Diocese Calendar was one until 2026-11-24, when it became the Events Month view. Parish: Alerts and Institute.
- **Hidden in the seed** = Parish rows the seed script keeps with `IsActive = 0` so the legacy ids stay reserved (hand-overs to other systems, accounting, facility, mass requests, dead legacy entries). They are not shown and cannot be granted. See section 6.3.
- The menus are long: the Parish portal shows 65 links in 6 sections and 8 groups. About a third of them are the same screen opened with a different type (four or five ministry kinds, three religious kinds, six sacramental registers, five sacramental reports). Section 8 proposes how to reduce the Diocese menu from 34 links to 16, the Parish menu from 65 to 28, and to regroup the Acutis menu (7 links stay 7), without losing any access right. The owner approved this proposal on 2026-11-18 (decisions in section 8.5).

---

## 2. How the menu works

### 2.1 The tables

Each portal has its own pair of tables in its own schema. The menu is not hard-coded in the app: the API returns it at sign-in (`SignIn`, `SwitchRole`, `GetSession`; in the Parish portal also `SwitchParish`, since 2026-12-08, which keeps the menu of the user's own parish), filtered by the rights of the signed-in role.

**`{Schema}.ModuleFeature`** (one row per menu entry; the ids are the legacy feature ids, kept so legacy rights can be mapped):

| Column | Type | Meaning |
|---|---|---|
| `Id` | int | Feature id. Also the unit an access right is granted on. Legacy ids kept |
| `ParentId` | int, null | The group a child belongs to (only for `Kind = 2`) |
| `Title` | nvarchar(100) | The text shown in the sidebar (Title Case, rule F-12) |
| `Kind` | tinyint | `0` section header, `1` top item (a link, or a group when `RoutePath` is null), `2` child of `ParentId` |
| `RoutePath` | nvarchar(100), null | The app route the link opens; null for headers and groups |
| `Icon` | nvarchar(50), null | Lucide icon name (top items only) |
| `SortOrder` | int | Position in the menu |
| `IsActive` | bit | `0` = kept for its id but never shown and never granted |

**`{Schema}.ModuleRight`** (the access of a role to a feature): `AccessRight` `1` Read/Write, `2` Read Only, `0` Deny (no row = Deny).

| Portal | Scope of a right | Rows on dev (2026-11-18) |
|---|---|---|
| Diocese | per diocese and role (`DioceseId`, `RoleId`, `FeatureId`) | 68: role 1 Admin, 34 features, in 2 dioceses; all Read/Write |
| Parish | per parish and role; `ParishId NULL` = the default of a role in every parish, a parish row overrides it | 325 default rows for roles 1 Admin, 6 Pastor, 7 Staff, 11 Associate Pastor, 12 Assistant Pastor (65 features; 4 Read Only); no parish-specific row yet |
| Acutis | per role (`ParishAcutis.Role`) | 7: role 1 Acutis Admin, all Read/Write |
| Institution (IN2, script 817, not applied) | per portal role (1 Institution Admin, 2 Staff); `InstitutionId NULL` = the default, an institution row overrides it; plus `Institution.UserModuleAccess`, the View / Manage the Admin gives one staff member on a grantable feature (the better of the two counts) | 14 default rows: Admin Read/Write on all 10; Staff Read/Write on 10 My Account, 7 My Profile, 8 Change Password and Read Only on the header 9 Institution (dropped while no child is visible) |

The API checks the right on every action (`FeatureAccessFilter`: read needs 1 or 2, a change needs 1), so hiding a menu link is never the only protection.

### 2.2 How the sidebar is drawn

The shared function `buildNav` (`src/app/components/layout/navTree.ts`, identical in every app) turns the flat list into the sidebar: a header for `Kind 0`, a link for `Kind 1` with a route, a collapsible group for `Kind 1` without a route, holding its `Kind 2` children. A group with no child the role may use, and a header with nothing under it, are left out; **a group with exactly one such child is shown as that child's link directly (2026-11-30, rule F-30), and a folder only appears when it holds two or more pages.** All three portals use the left sidebar (`navLayout: 'side'`). The Event app uses the top bar, from the same data.

**Source folders follow the menu (2026-11-30, rule F-30):** the feature modules of a menu group (its main menu, else its section header) with two or more pages live in `src/modules/{group}/{feature}`; a menu with one page keeps `src/modules/{feature}`. Each app lists its groups in its `.claude/architecture/{S}/` frontend notes.

**What this means for simplification:** titles, order, grouping and visibility are data. They can be changed with a numbered SQL script and no code change, and the rights stay attached to the same feature ids (section 8.4).

---

## 3. Diocese portal menu

App `Source/Frontend/diocese`, API `/diocese`, table `Diocese.ModuleFeature`. Each page is described in detail in Appendix A.

**2026-11-19:** the table below is the menu of 2026-11-18; the current Diocese menu is the owner's menu of 2026-11-19 (script 142, see the note at the top).

**2026-11-27:** row 73 Institutions `/institutions` (Institutions phase IN0, script `626_Diocese_ModuleFeature_Institution.sql`, written, not applied) is a top-level entry at the place of row 12 Institutes, which is hidden since script 470 (Religious Congregations RC10). It is the institution register (schools, hospitals, charities), not the religious institutes; pages in `.claude/architecture/Diocese/pages.md`.

**2026-12-08:** row **11** "Cluster" opens the new cluster screens at `/clusters` (script `849_Diocese_ModuleFeature_Cluster.sql`, applied to the development database 2026-12-08, not to Pilot, Staging or Live; was `/mission-parishes`, the mission parish list). A cluster groups two or more parishes of the diocese around a main parish; the Diocese portal no longer lists or edits mission parishes (they stay a Parish portal record, row 34 of the Parish menu). Rows 11 and 33 and the pages 1, 10, 11, 14, 15, 17, 32 and 33 of Appendix A are updated below.

**2026-12-04:** row **75** Institution Report `/reports/institutions` (Institutions phase IN4, script `832_Diocese_ModuleFeature_InstitutionReport.sql`, written, not applied) is a child of 31 General Reports with the sort place of 44 Pastor Transfer (it shows after it); Admin Read/Write in every diocese and in the new-diocese template, other roles on User Rights. The page has a **Safe Environment Compliance** button that opens `/reports/institution-compliance` (Institutions IN5, same right, no menu row). The old Institutions tab of the Institute Report (`Report/GetInstitutionReport`) is no longer linked and is to be removed.

**2026-12-11:** rows **15** and **16** are titled "Religious Orders Men" and "Religious Orders Women" (owner request "rename it in the Diocese menu and reports too", script `898_Diocese_ModuleFeature_ReligiousOrdersTitles.sql`, applied to the development database twice 2026-12-11, not to Pilot, Staging or Live), as the Parish items 36 and 37 since script 897; ids, routes and rights unchanged; 71 and 72 Religious Men / Women Congregations keep their titles. The custom report types 6 and 7 are named alike (script 899). The tree below keeps the 2026-11-18 titles.

**2026-12-14:** row **76** Report Settings `/report-settings` (script `925_Parish_CertificateTemplate_Diocese.sql`, applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live)) is a top-level entry drawn after 35 General Settings (same SortOrder); Admin Read/Write by default. Detail in Appendix A, "76. Settings > Report Settings".

**Tree (as shown in the sidebar):**

```
Dashboard
ADMINISTRATION
  User Rights
  Diocese Calendar                      [Coming Soon until 2026-11-24; now the Events Month view]
  Communication > Announcements, Bishop's Message
CHURCH PROFILE
  Diocese, Vicariate, Parish, Mission Parish, Institutes
  Members > Pastors Details, Religious Men, Religious Women, Seminarians, Staff Details, Transfer
MINISTRIES
  Council, Commissions, Associations, Communities, Groups, Programs
REPORTS
  Sacramental Reports > Baptism, Holy Eucharist, Confirmation, Matrimony,
                        Anointing Of The Sick, Bereavement And Funeral      [all Coming Soon]
  General Reports > Custom Report, Parish Details, Institute Report, Pastor Transfer
SETTINGS
  General Settings, Data Acquisition
```

| Id | Section | Menu | Submenu | Route | Status | Main columns |
|---|---|---|---|---|---|---|
| 1 | - | Dashboard |  | `/` | Developed | Widgets: welcome banner, 13 count cards (parishes, clergy, religious, ministries, families, members), Birthdays, Jubilees, Bishop's Message, Latest Announcements |
| 3 | Administration | User Rights |  | `/user-rights` | Developed | Category, Main Menu, Sub-Menu, Access (radio Read/Write, Read Only, Deny) |
| 40 | Administration | Diocese Calendar |  | `/diocese-calendar` | Developed (2026-11-24: the Events Month view, read only; was Coming Soon) | (legacy) none: an `<Iframe>` (100% x 750 px) of the diocese's Google Calendar public URL; "No data available" when empty |
| 5 | Administration | Communication | Announcements | `/announcements` | Developed | Post To, Announcement Title, Date From, Date To |
| 6 | Administration | Communication | Bishop's Message | `/bishop-message` | Developed | - |
| 8 | Church Profile | Diocese |  | `/diocese` | Developed | - |
| 9 | Church Profile | Deanery (was Vicariate, 2026-12-07) |  | `/vicariates` | Developed | Id, Name, Vicar General, Establishment Date, Email |
| 10 | Church Profile | Parish |  | `/parishes` | Developed | Id, Name, Patron, Vicariate Name, Establishment Date, Parish Priest, Address, City, State, Zip Code, Mobile Number |
| 11 | Church Profile | Cluster (was Mission Parish) |  | `/clusters` (was `/mission-parishes` until 2026-12-08) | Developed | Id, Name, Main Parish, Parishes, Number Of Parishes, Parish Priest |
| 12 | Church Profile | Institutes |  | `/institutes` | Developed | Institute Id, Institute Name, Manage By, Status |
| 14 | Church Profile | Members | Pastors Details | `/priests` | Developed | First Name, Last Name, Current Parish, Role, Designation, Email, Mobile Number |
| 15 | Church Profile | Members | Religious Orders Men (was Religious Men, script 898, 2026-12-11) | `/religious-men` | Developed | Name, Designation, Parish (parish / mission parish), Email, Mobile Number, Sign-In |
| 16 | Church Profile | Members | Religious Orders Women (was Religious Women, script 898, 2026-12-11) | `/religious-women` | Developed | Name, Designation, Parish, Email, Mobile Number, Sign-In |
| 43 | Church Profile | Members | Seminarians | `/seminarians` | Developed | Name, Designation, Parish, Email, Mobile Number, Sign-In |
| 17 | Church Profile | Members | Staff Details | `/staff` | Developed | Id, First Name, Last Name, Mobile Number, Email, Role (Administrator badge), Status |
| 33 | Church Profile | Members | Transfer | `/pastor-transfer` | Developed | First Name, Last Name, Current Parish, Current Role, Years In Post, Type (Parish / Cluster Parish, since 2026-12-08), Transfer To (parish or cluster select per row), Role (select per row: Parish Priest, Pastor, Associate Pastor, Assistant Pastor) |
| 19 | Ministries | Council |  | `/councils` | Developed | Name, Establishment Date, Director, Members, Status |
| 20 | Ministries | Commissions |  | `/commissions` | Developed | Name, Establishment Date, Director, Members, Status |
| 21 | Ministries | Associations |  | `/associations` | Developed | Name, Establishment Date, Director, Members, Status |
| 22 | Ministries | Communities |  | `/communities` | Developed | Name, Establishment Date, Director, Members, Status |
| 39 | Ministries | Groups |  | `/ministry-groups` | Developed | Group, Type, Establishment Date, Members, Activities, Status |
| 41 | Ministries | Programs |  | `/programs` | Developed | Program, Establishment Date, Status |
| 25 | Reports | Sacramental Reports | Baptism | `/reports/baptism` | Coming Soon | (legacy) Baptism Name, Date of Birth, Member, Family Name, Baptism Date, Place of Baptism, Parish Name, Pastor Name |
| 26 | Reports | Sacramental Reports | Holy Eucharist | `/reports/eucharist` | Coming Soon | (legacy) Member, Date of Birth, Date of Holy Eucharist, Place of Holy Eucharist, Parish Name, Pastor Name |
| 27 | Reports | Sacramental Reports | Confirmation | `/reports/confirmation` | Coming Soon | (legacy) Member, Date of Confirmation, Parish Name, Pastor Name, Father Name, Mother Name |
| 28 | Reports | Sacramental Reports | Matrimony | `/reports/matrimony` | Coming Soon | (legacy) Bridegroom Name, Bride Name, Marriage Date, Bridegroom Father/Mother, Bride Father/Mother, Witness, Parish Name, City |
| 29 | Reports | Sacramental Reports | Anointing Of The Sick | `/reports/anointing` | Coming Soon | (legacy) Family Name, Member, Role, Date of Anointing Sick, Parish Name, Pastor Name, Place (city) |
| 30 | Reports | Sacramental Reports | Bereavement And Funeral | `/reports/funerals` | Coming Soon | (legacy) Member, Role, Date of Death, Parish Name, Pastor Name, Place of Death, Place of Funeral |
| 42 | Reports | General Reports | Custom Report | `/reports/custom` | Developed | List: Code, Report Name, Report Type, Report Description. Viewer: the columns chosen in the report (dynamic) |
| 32 | Reports | General Reports | Parish Details | `/reports/directory` | Developed | Parishes: Name, Code, City, State, Phone, Email, Vicariate, Pastors. Associations: Name, Office Bearers, Active Members. Communities: Name, President, Active Members |
| 37 | Reports | General Reports | Institute Report | `/reports/institutes` | Developed | Institutes: Institute Name, Code, Managed By, Status, Members. Members: Name, Role, Institute, Parish, Mobile, Email. Institutions: Institution Name, Code, Parish, City, Managed By Parish, Mobile, Members |
| 44 | Reports | General Reports | Pastor Transfer | `/reports/pastor-transfer` | Developed | Pastor, Role ("Parish Priest" for a posting as parish priest), Parish, Date From, Date To ("Present" when open) |
| 75 | Reports | General Reports | Institution Report | `/reports/institutions` | Developed (Institutions IN4, 2026-12-04; script 832 not applied, not clicked through) | Institution, Code, Type, Owner, Located In Parish, Head, Current Staff, Staff Who Can Sign In, Established On, Closed On, Status. Filters Owner, Type, Located In Parish, Status; export and print of the whole list. Button Safe Environment Compliance -> `/reports/institution-compliance` (IN5): Institution, Code, Type, Owner, Current Staff, Compliant, Due Soon, Expired, Not Cleared, Compliant % (counts only). Dashboard card "Institutions" with the same right |
| 35 | Settings | General Settings |  | `/settings` | Developed | Banner Images card (thumbnails with Delete) |
| 76 | Settings | Report Settings |  | `/report-settings` | Developed (2026-12-14; script 925 applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live); not browser-tested) | tiles per sacrament tab (no grid): the built-in and the diocese's templates with Set For All Parishes, Default and Diocese badges |
| 36 | Settings | Data Acquisition |  | `/data-acquisition` | Developed | {tab name} (e.g. User Role), System, In Use (editable tab); Program tab: Program, Education Level |

---

## 4. Parish portal menu

App `Source/Frontend/parish`, API `/parish`, table `Parish.ModuleFeature`. Each page is described in detail in Appendices B and C.

**Current menu (2026-11-19, script 148, owner decisions O3, O5, O6, O7; the places of Households, Family Transfers and Family Formations from script 889, 2026-12-10; the places of New Registrations and Certificate Approvals from script 891, 2026-12-11; the titles Religious Orders Men and Religious Orders Women from script 897, 2026-12-11; the My Family order from scripts 904 and 906, 2026-12-14).** Group and header rows have no right; 59 Planning And Setup and 64 General are hidden (`IsActive = 0`), and so are 34 Cluster and 19 Alerts by script 939 (2026-12-16, owner decision; applied to the development database on 2026-12-17 only). Role 10 Member sees, by default, Dashboard, Parish 360 View, Diocese, Deanery (was Vicariate, script 848), Parish, Our Pastors, Institutions, Groups, Activities, Mass Schedule, Liturgy Calendar (58, "Parish Calendar" since 2026-12-07), Daily Reading, Song Library, Mass Requests (Read/Write: only the own requests), Survey Form (Read/Write) and Notifications, and since script 848 (phase 16 step B, not applied) Family Profile and Sacramental Records under My Family, and since script 866 (2026-12-11, Read Only) Community Directory; every right stays editable on User Rights.

```
Dashboard
Cluster Dashboard                   (129, 2026-12-08, /cluster-dashboard; only while the own parish is in a live cluster)
Parish 360 View                     (111, new, /parish-360)
PARISH                              (30, header, was Parish Profile)
  Diocese, Deanery (32, was Vicariate, script 848), Parish, Our Pastors, Seminarian, (Cluster, 34, hidden by script 939)
  Institute [Coming Soon], Institutions, Religious Congregations (113, script 335)
  My Family (300, phase 16 step B, script 848) > Family Profile (301), My Household (313, script 906; Head of Household only),
                                                  Certificate Requests (304, phase 16 step C, script 853), Sacrament Applications (312, script 902),
                                                  Family Transfer (306, phase 16 step E, script 855; Head of Family only since script 905),
                                                  Sacramental Records (302)   (order of scripts 904 and 906, 2026-12-14; My Parish Profile (310,
                                                  script 885) was removed by script 903, 2026-12-11)
  Community Directory (311, /community-directory; added on the development database 2026-12-10, no script on this branch)
  New Registrations (3; under PARISH since script 889, 2026-12-10; after Community Directory since script 891, 2026-12-11)
  Certificate Approvals (305, phase 16 step C, script 853; under PARISH since script 889; after New Registrations since script 891)
  People > Households (303, phase 16 step D, script 852), Families (tabs Families and Family Transfers: 307, phase 16 step E,
           script 855; a tab since script 889), Members, Religious Orders Men (36), Religious Orders Women (37; both were Religious Men and Religious Women until script 897, 2026-12-11),
           Staff, Disabled Users (86, was Archive Users, script 848)
  Family Formations (308, phase 16 step F, script 857; 
after People since script 889)
a main menu item)
  Community Directory (311, 2026-12-10, script 860; a main menu item after Religious Congregations, read only; role 10 Member too since script 866; Admin and Pastor Read/Write since script 868, to keep "Who to contact for...")
  People > Families, Households (303, phase 16 step D, script 852), Members, Religious Men, Religious Women, Staff, Archive Users

  Sacramental Register > Baptism, Holy Eucharist, Confirmation, Matrimony,
                         Anointing Of The Sick, Bereavement And Funerals
  Ministries (39, now a group) > Council, Associations, Communities, Groups, Programs, Activities
                                 (44 Base Community inactive since script 851, 2026-12-08)
WORSHIP & SCHEDULING
  Mass Schedule, Liturgy Calendar (58, Parish Calendar since 2026-12-07), Worship Services, Song Library,
  Mass Requests (62, back, /mass-requests), Daily Reading, Templates, Teams And Roles,
  Worship Settings (89, was Settings)
ADMINISTRATION
  User Rights, Data Acquisition, General Settings
  Communication > Connect Cards, Newsletters, Announcements, (Alerts, 19, hidden by script 939)
                  Pastor Message, Blogs, Forums, Notifications (112, new, /notifications)
  Church Health > Survey, Audit Report, Survey Form
REPORTS
  General Reports > Custom Reports, Mailing Labels, Birthday Reports, Family Statistics,
                    Member Statistics, Mass Requests (75, back, /mass-request-report),
                    Member Directories, Member Notes, Tags
  Sacramental Reports > Baptism, Holy Eucharist, Confirmation, Matrimony, Bereavement And Funeral
  Custom Report > Parish Member, Parish Ministries
```

The tree and the table below are the menu of 2026-11-18, before script 148.

**Tree (as shown in the sidebar):**

```
Dashboard
ADMINISTRATION
  New Registrations
  People > Families, Members, Religious Men, Religious Women, Staff, Archive Users
  Sacramental Register > Baptism, Holy Eucharist, Confirmation, Matrimony,
                         Anointing Of The Sick, Bereavement And Funerals
  User Rights
  Communication > Connect Cards, Alerts [Coming Soon], Newsletters, Announcements,
                  Pastor Message, Blogs, Forums
PARISH PROFILE
  Diocese, Vicariate, Parish, Mission Parishes, Our Pastors, Seminarian,
  Institute [Coming Soon], Institutions
MINISTRIES
  Council, Associations, Communities, Groups, Base Community, Programs, Activities
WORSHIP & SCHEDULING
  Mass Schedule, Liturgy Calendar
  Planning And Setup > Worship Services, Templates, Settings
  Teams And Roles, Song Library, Daily Reading
GENERAL
  General Settings, Data Acquisition
  Church Health > Survey, Audit Report, Survey Form
REPORTS
  General Reports > Custom Reports, Mailing Labels, Birthday Reports, Family Statistics,
                    Member Statistics, Member Directories, Member Notes, Tags
  Sacramental Reports > Baptism, Holy Eucharist, Confirmation, Matrimony, Bereavement And Funeral
  Custom Report > Parish Member, Parish Ministries
```

| Id | Section | Menu | Submenu | Route | Status | Main columns |
|---|---|---|---|---|---|---|
| 1 | - | Dashboard |  | `/` | Developed | Widgets: Parish Details card, count cards (Families, Members, Councils, Associations, Communities, Institutions; the Mission Parishes card removed 2026-12-08), banners, Announcements, Connect Cards, Councils, Groups And Associations, Institutions |
| 129 | - | Cluster Dashboard |  | `/cluster-dashboard` | Developed (2026-12-08; script 856 applied to the development database only, not clicked through; shown only while the own parish is in a live cluster) | "Working In" switch (Read/Write only, in the page and in the API; Read Only sees the figures without the switch); filter Parish, Date From, Date To; tabs Dashboard (KPI cards, sacraments, Parish-Wise Overview, Upcoming Schedule, Pending Approvals) and Consolidated Reports (5 printable reports). Admin and Pastor Read/Write by default |
| 3 | Administration | New Registrations |  | `/registrations` | Developed | Tabs: Family Requests (Family Name, Head Of The Family, Email, Home Phone, Members, Registration Date, Status, Source); Member Requests (Source since script 908: Application or Public Registration); Sacramental Requests (Register, Entry Id, Name, Request For, Status); Sacrament Applications (2026-12-14, script 902: Sacrament, Member, Family, Preferred Date, Notes, Applied By, Applied On, Status, Recorded, Decision Note; Approve, Reject) |
| 5 | Administration | People | Families | `/families` | Developed | Id, Family Name, Head, Members, Home Phone, Registered On, Status |
| 303 | Administration | People | Households | `/households` | Developed (phase 16 step D, 2026-12-08; script 852 applied; id 131 until script 854; Deactivate and Delete only without families since script 907, 2026-12-14) | Ref, Household Name, Head Of Household, No. Of Families, No. Of Members, Street Address, City, State, Status |
| 304 | Parish | My Family | Certificate Requests | `/certificate-requests` | Developed (phase 16 step C, 2026-12-08; script 853 applied; Correct And Resubmit since script 859, 2026-12-09) | Request Ref, Requested On, Member, Certificate, Issuing Parish, Purpose, Status, Parish Note |
| 312 | Parish | My Family | Sacrament Applications | `/sacrament-applications` | Developed (2026-12-14; script 902; not browser-tested; staff approve and reject on the Sacrament Applications tab of New Registrations) | Applied On, Member, Sacrament, Preferred Date, Status, Recorded, Notes, Parish Note, Applied By |
| 313 | Parish | My Family | My Household | `/my-household` | Developed (2026-12-14; script 906 applied; not browser-tested; Head of Household only: other members get no menu entry and a 403) | Summary card (Household Reference, Head Of Household, Families, Members, Address); Families: Family Ref, Family Name, Head Of Family, Members, Joined On, Status; View Members (Name, Relationship, Role, Status); read only |
| 305 | Parish | - | Certificate Approvals | `/certificate-approvals` | Developed (phase 16 step C, 2026-12-08; script 853 applied; Return For Correction since script 859, 2026-12-09) | Request Ref, Requested On, Requested By, Member, Certificate, Register Ref, Purpose, Status, Viewed On |
| 306 | Parish | My Family | Family Transfer | `/family-transfer` | Developed (phase 16 step E, 2026-12-09; scripts 855 and 856 applied; Head of Family only since script 905, 2026-12-14: other members get no menu entry and a 403) | Request Ref, Requested On, To Parish, Proposed Date, Status, Transferred On, Parish Note |
| 307 | Parish | People | Families > Family Transfers (tab) | `/family-transfers` (opens the tab of `/families`) | Developed (phase 16 step E, 2026-12-09; scripts 855 and 856 applied; a tab of Families since script 889, 2026-12-10) | Request Ref, Requested On, Family, Head Of Family, From Parish, To Parish, Proposed Date, Status, Requested By (Outgoing / Incoming, status filter) |
| 310 | Parish | My Family | My Parish Profile | `/my-parish-profile` | Developed (2026-12-10; script 885 applied; not browser-tested) | Tabs Parish Information, Clergy (Name, Role), Mass Schedule (Type, Day Or Date, Time, Place, Language, Description, Note), Office Timings (Day, Office Hours; since 2026-12-10, script 887), Ministries (Name, Type), Staff Directory (Name, Designation, Email); read only |
| 308 | Parish | - | Family Formations | `/family-formations` | Developed (phase 16 step F, 2026-12-09; script 857 applied) | Formation Ref, New Family, Members (since script 895, in place of First Member and Second Member), Parish Of The New Family, Requested On (Effective Date on the History tab), Status, Approved By (tabs Requests and History; Requests: Awaiting This Parish / All Requests, status filter) |
| 311 | Parish | - | Community Directory | `/community-directory` | Developed (step 1 2026-12-10, script 860, checked in the browser; tabs, search, Message buttons and My Listing 2026-12-11, scripts 863 to 867 applied, not yet clicked through; "Who to contact for..." 2026-12-11, script 868, and the school leaders fix, script 869, applied, not yet clicked through; "I'm Interested" 2026-12-14, script 880, applied, not yet clicked through; Read Only for roles 7, 11, 12 and 10 Member (since 866), Read/Write for 1 Admin and 6 Pastor (since 868)) | Search banner (Households, Ministries, Groups, Parish Staff counts; Search Directory); tabs Parish (parish details, priests, Mass times, Who To Contact For with a Manage button for Read/Write: `/directory-contacts`, `/add-directory-contact`, `/edit-directory-contact`), Members (A to Z filter, cards of the listed households with only what each shares; the listing switches are in Account & Security, Privacy Settings), Ministries (and Groups: "You Serve Here", "I'm Interested" / "Interest Sent"), Parish Staff, Parish Council (Member, Role, Term; next and past meetings), School (school card, leadership, teachers and staff with their class, the signed-in user's children's teachers first), Groups; Message icon buttons for people with an active sign-in |
| 6 | Administration | People | Members | `/members` | Developed | Id, Name, Family Id, Family Name, Mobile Number, Registered On, Status |
| 36 | Administration | People | Religious Orders Men (was Religious Men, script 897, 2026-12-11) | `/religious-men` | Developed | Name, Designation, Congregation, Email, Mobile Number, Sign-In (Mission Parish column removed 2026-12-08) |
| 37 | Administration | People | Religious Orders Women (was Religious Women, script 897, 2026-12-11) | `/religious-women` | Developed | Name, Designation, Congregation, Email, Mobile Number, Sign-In (Mission Parish column removed 2026-12-08) |
| 7 | Administration | People | Staff | `/staff` | Developed | Id, Name, Mobile Number, Email, Primary Role, Created Date, Status |
| 86 | Administration | People | Disabled Users (was Archive Users, 2026-12-07) | `/archived-members` | Developed | Members tab: Id, Name, Family Id, Family Name, Role, Date Of Birth, Mobile Number, Archived At. Staff tab: Id, Name, Role, Mobile Number, Archived At |
| 9 | Administration | Sacramental Register | Baptism | `/baptism` | Developed | Baptism Id, Family Name, Member, Date Of Baptism, Baptism Name, God Parents, Minister |
| 10 | Administration | Sacramental Register | Holy Eucharist | `/eucharist` | Developed | Eucharist Id, Family Name, Member, Date Of Holy Eucharist, Date Of Reconciliation, Minister |
| 11 | Administration | Sacramental Register | Confirmation | `/confirmation` | Developed | Confirmation Id, Family Name, Member, Date Of Confirmation, Confirmation Name, Sponsor, Minister |
| 12 | Administration | Sacramental Register | Matrimony | `/matrimony` | Developed | Matrimony Id, Bridegroom, Bride, Date Of Marriage, Minister, Witness 1, Witness 2 |
| 14 | Administration | Sacramental Register | Anointing Of The Sick | `/anointing-sick` | Developed | Anointing Id, Family Name, Member, Date Of Anointing, Parish Or Hospital, Place, Minister, Mass Conducted On |
| 15 | Administration | Sacramental Register | Bereavement And Funerals | `/funerals` | Developed | Funeral Id, Family Name, Name, Date Of Death, Place Of Death, Date Of Burial, Minister |
| 16 | Administration | User Rights |  | `/user-rights` | Developed | Category, Main Menu, Sub-Menu, Source, Access |
| 18 | Administration | Communication | Connect Cards | `/connect-cards` | Developed | Card Name, Card Type, Show To, Date From, Date To |
| 19 | Administration | Communication | Alerts | `/alerts` (no page since 2026-12-16) | Hidden by script 939 (2026-12-16, owner decision; applied to the development database on 2026-12-17 only); it was never built. The alert switches are the Alerts tab of the Communication Center | (legacy) Alert ID, Sent Status, Alert Name, Alert Type, Launch Date, Email, Voice, Text; status page: Name, Target, Status, Date and Time Sent |
| 20 | Administration | Communication | Newsletters | `/newsletters` | Developed (replaced 2026-11-24 by the shared Newsletter module) | Current Issues strip; Title, Publication, Issue Period, Issue Date, Current, Status, Featured |
| 21 | Administration | Communication | Announcements | `/announcements` | Developed | Post To, Announcement Title, Date From, Date To |
| 91 | Administration | Communication | Pastor Message | `/pastor-message` | Developed | none |
| 109 | Administration | Communication | Blogs | `/blogs` | Developed | Title, Date, Category, Posted By, Status, Likes / Dislikes, Comments |
| 110 | Administration | Communication | Forums | `/forums` | Developed | Title, Date, Category, Posted By, Status, Likes / Dislikes, Comments |
| 31 | Parish Profile | Diocese |  | `/diocese` | Developed | none. Stat cards (Diocese At A Glance): Parishes, Deaneries (Mission Parishes removed 2026-12-08). Diocese Information: Name, Id, Motto, Bishop, Bishop Email, Start Date, Establishment Date. Contact Details: Address, Email, Mobile Number, Phone, Fax, Website. History |
| 32 | Parish Profile | Deanery (was Vicariate, 2026-12-07) |  | `/vicariate` | Developed | none. Stat cards (Deanery At A Glance): Parishes (Mission Parishes removed 2026-12-08). Deanery Information: Name, Id, Diocese, Vicar, Vicar Email, Start Date, Establishment Date. Contact Details: Mobile Number, Phone (Landline), Email. Notes |
| 33 | Parish Profile | Parish |  | `/parish` | Developed (redesigned 2026-12-10 after the prototype, script 890) | Cards (2026-12-10): banner (logo, name, diocese · deanery · town, badges Id, Est. year, Patron, Masses languages; the quick links removed 2026-12-11); Message From The Pastor (2026-12-11, script 868, for every reader; when none is saved only for a writer of Pastor Message); Parish Information (Patron, Diocese, Deanery, Parish Priest, Start Date, Establishment Date, Landmark, Address, Phone (Landline), Mobile Number, Email, Website); Clergy; Mass Schedule (Day Or Date, Time, Language, Place); Office Timings (Day, Office Hours; script 888); Ministries (Ministry, Category); Cluster (read only, 2026-12-08); Staff Directory (Name, Designation, Email); History and Notes (only when present); Pastor History (the Mission Parishes section removed 2026-12-08) |
| 34 | Parish Profile | Cluster (caption since script 148; was Mission Parishes) |  | `/mission-parishes` (no page since 2026-12-08) | Removed from the app 2026-12-08 (owner request, screens only); the menu row is hidden by script 939 (applied to the development database on 2026-12-17 only; elsewhere, until then the entry opens the not-found page); the `MissionParish/*` API is unchanged | was: Id, Mission Parish, Patron, Establishment Date, City, Mobile Number |
| 101 | Parish Profile | Our Pastors |  | `/our-pastors` | Developed | Name, Role, Email |
| 105 | Parish Profile | Seminarian |  | `/seminarians` | Developed | Name, Designation, Parish, Email, Mobile Number, Sign-In |
| 38 | Parish Profile | Institute |  | `/institutes` | Coming Soon | (legacy) Institute Id, Institute Name, Manage By, Start Date, Establishment Date, City, Mobile Number |
| 100 | Parish Profile | Institutions |  | `/institutions` | Developed (rebuilt on the institution register in Institutions IN1, 2026-12-01) | Tabs Owned, Lies In, Supported: Institution, Type, Owner, Lies In Parish, Staff, Admin, Status |
| 40 | Ministries | Council |  | `/councils` | Developed | Council Name, Establishment Date, Director, Active Members, Status |
| 42 | Ministries | Associations |  | `/associations` | Developed | Association Name, Establishment Date, Director, Active Members, Status |
| 43 | Ministries | Communities |  | `/communities` | Developed | Community Name, Establishment Date, Director, Active Members, Status |
| 102 | Ministries | My Ministries (was Groups, 2026-12-07) |  | `/ministry-groups` | Developed | Cards (no grid): ministry name, kind, my roles, status, Members / Activities / Meetings counts; detail tables Members, Activities, Minutes Of Meeting |
| 44 | Ministries | Base Community |  | `/base-communities` | Removed 2026-12-08 (script 851, row inactive) | Community Name, Area Covered, President Name, Date Established, Families, Status |
| 106 | Ministries | Programs |  | `/programs` | Developed | Name, Establishment Date, Vision, Mission, Status |
| 98 | Ministries | Activities |  | `/activities` | Developed | Church Activities: Title, Date And Start Time, Headed By, Status (no calendar since 2026-12-08: the activities are on 58 Parish Calendar) |
| 57 | Worship & Scheduling | Mass Schedule |  | `/mass-schedule` | Developed | Church list (the parish's own church only since 2026-12-08, Kind column removed): Church, City, Schedules. Schedule grid: Type, Days Or Date, Description, Time, Place, Language, Note. Places: Place Name, In Use |
| 58 | Worship & Scheduling | Parish Calendar (was Liturgy Calendar `/liturgy-calendar`, 2026-12-07) |  | `/parish-calendar` | Developed | Month View: entries colour coded by category (max 3 per day); List View: the month by day; category filter chips with counts; item dialog (Edit, Delete for own items; reading texts for a reading) |
| 92 | Worship & Scheduling | Planning And Setup | Worship Services | `/worship-services` | Developed | Service Title, Date Of Service, Time, Place, Template |
| 93 | Worship & Scheduling | Planning And Setup | Templates | `/worship-templates` | Developed | Template Name, Date Of Service, Created At |
| 89 | Worship & Scheduling | Planning And Setup | Settings | `/worship-settings` | Developed | Parish Office Timings (since 2026-12-10, script 887): Day, Opening Time, Closing Time |
| 60 | Worship & Scheduling | Teams And Roles |  | `/teams-roles` | Developed | Teams: Team Name, Active Member Count, Inactive Member Count. Roles: Role, In Use |
| 61 | Worship & Scheduling | Song Library |  | `/song-library` | Developed | Category, Song Name, Song Link |
| 63 | Worship & Scheduling | Daily Reading |  | `/daily-readings` | Developed | none: today's Mass readings from Catholic Content (since 2026-12-16; before, the parish's own list) |
| 65 | General | General Settings |  | `/general-settings` | Developed | Banner image thumbnails |
| 66 | General | Data Acquisition |  | `/data-acquisition` | Developed | {Tab name}, Study Level (Program tab only), System, In Use |
| 87 | General | Church Health | Survey | `/surveys` | Developed | Survey Name, Description, Questions, Responses, Status, Created On |
| 88 | General | Church Health | Audit Report | `/audit-report` | Developed | Year, Families, Baptisms, Confirmations, Matrimonies (per category chosen) |
| 90 | General | Church Health | Survey Form | `/survey-form` | Developed | Survey Name, Description, Questions, Status (Answered {date} / Not Answered) |
| 70 | Reports | General Reports | Custom Reports | `/custom-reports` | Developed | Code, Report Name, Report Type, Report Description, Columns, Created On |
| 71 | Reports | General Reports | Mailing Labels | `/mailing-labels` | Developed | n/a (Avery 5160 label sheet) |
| 72 | Reports | General Reports | Birthday Reports | `/birthday-report` | Developed | Id, Member Name, Family Name, Date Of Birth, Mobile Number, Email |
| 73 | Reports | General Reports | Family Statistics | `/family-statistics` | Developed | Month, New Families, Active Families, Inactive Families, Deleted Families, Transferred Families |
| 74 | Reports | General Reports | Member Statistics | `/member-statistics` | Developed | Id, Member Name, Family Name, Email, Mobile Number, Date Of Birth, Registered Date, City, Status |
| 76 | Reports | General Reports | Member Directories | `/member-directory` | Developed | Tabs: Members (Id, Member Name, Family Name, Gender, Marital Status, Mobile Number, Email, Date Of Birth, Status), Religious, Clergy, Families |
| 77 | Reports | General Reports | Member Notes | `/member-notes-report` | Developed | Id, Member Name, Mobile Number, Note Date, Title, Notes |
| 95 | Reports | General Reports | Tags | `/tags` | Developed | Ministry Name, Name, Person Type, Role, Date Of Joining, Date Of Exit, Status |
| 128 | Reports | General Reports | Institution Report | `/institution-report` | Developed (Institutions IN4, 2026-12-04; script 672 not applied, not clicked through; last in General Reports, 127 is Report Settings on `dev`) | Institution, Code, Type, Relation (Owned / Located In / Supported), Owner, Located In Parish, Head, Current Staff, Staff Who Can Sign In, Established On, Closed On, Status. Filters Relation, Owner, Type, Located In Parish (no mission parishes since 2026-12-08), Status; export of every row. Button Safe Environment Compliance -> `/institution-compliance` (IN5, same right; counts only). Dashboard card "Institutions" with the same right. Admin Read/Write by default |
| 79 | Reports | Sacramental Reports | Baptism | `/baptism-report` | Developed | Baptism Id, Name, Family Name, Baptism Name, Father Name, Mother Name, Godparents, Date Of Birth, Baptism Date, Place, Minister, Register |
| 80 | Reports | Sacramental Reports | Holy Eucharist | `/eucharist-report` | Developed | Holy Eucharist Id, Name, Family Name, Father Name, Mother Name, Holy Eucharist Date, First Reconciliation Date, Place, Minister, Register |
| 81 | Reports | Sacramental Reports | Confirmation | `/confirmation-report` | Developed | Confirmation Id, Name, Family Name, Confirmation Name, Sponsor Name, Confirmation Date, Place, Minister, Register |
| 82 | Reports | Sacramental Reports | Matrimony | `/matrimony-report` | Developed | Matrimony Id, Bridegroom, Bride, Marriage Date, First Witness, Second Witness, Place, Minister, Register |
| 83 | Reports | Sacramental Reports | Bereavement And Funeral | `/funeral-report` | Developed | Funeral Id, Name, Family Name, Date Of Death, Place Of Death, Cause Of Death, Burial Date, Burial Place, Minister, Register |
| 96 | Reports | Custom Report | Parish Member | `/parish-member-report` | Developed | Id, Member Name, Family Name, Gender, Marital Status, Mobile Number, Date Of Birth, Registered Date, City, Status |
| 97 | Reports | Custom Report | Parish Ministries | `/parish-ministry-report` | Developed | Ministry Type, Ministry Name, Ministry Head, Date Established, Status, Active Members |

---

## 5. Acutis portal menu

App `Source/Frontend/parish-acutis`, API `/parish-acutis`, table `ParishAcutis.ModuleFeature`. This is the platform administrators' portal: it creates dioceses and parishes and their administrator accounts, manages the Acutis staff and their rights, and publishes the liturgy readings. Each page is described in detail in Appendix D.

**Tree (as shown in the sidebar):**

```
Dashboard
ADMINISTRATION
  Diocese, Parish, User Details, Institutions      [Institutions since IN4, 2026-12-04]
SETTINGS
  User Rights, Data Acquisition, Liturgy Calendar
```

| Id | Section | Menu | Submenu | Route | Status | Main columns |
|---|---|---|---|---|---|---|
| 1 | - | Dashboard |  | `/` | Developed | Widgets: welcome banner and an empty "No Data Yet" card (no figures yet) |
| 3 | Administration | Diocese |  | `/diocese-details` | Developed | Id, Diocese Name, Start Date, Establishment Date, Mobile, Address, Email, Status (Open / Closed badge) |
| 4 | Administration | Parish |  | `/parish-details` | Developed | Id, Parish (the name is a link to `/parish-users`), Diocese, Start Date, Establishment Date, Mobile Number, Address, Email, Mission Parishes |
| 5 | Administration | User Details |  | `/user-details` | Developed | Name, Email, Phone, Role, Status (Active / Inactive badge) |
| 7 | Settings | User Rights |  | `/user-rights` | Developed | Category, Main Menu, Sub-Menu, Access (radios Read/Write, Read Only, Deny; header rows have none; a group row sets all its children) |
| 8 | Settings | Data Acquisition |  | `/data-acquisition` | Developed | Per tab: **Acutis Role** (2026-12-02): Acutis Role, System, In Use. **Diocese Role**: Diocese Role, System, In Use. **Parish Role**: Parish Role, System, In Use. **Country**: Country, System, In Use. **State**: State, Country, System, In Use |
| 9 | Settings | Liturgy Calendar |  | `/liturgy-calendar` | Developed | Grid view: Date, Title, First Reading, Gospel (cut texts). Calendar view: month calendar (`MonthCalendar`, readings per day). Import step 3: rows table Row, Date, Title, Status; errors table Row, Column, Message |
| 10 | - | CFR Sync |  | `/cfr-sync` | Developed | One page since 2026-11-30 (script 603; the former entries 11 CFR Sync - Parish and 16 CFR Sync Queue are inactive, rows kept): two buttons, Diocese and Parish, then a two-radio Task choice; since 2026-12-16 the tasks are Enable CFR To Diocese / Parish and Diocese / Parish CFR Sync History (made to match the legacy Enable CFR To School and Sync School With CFR; the Sync With CFR users task is gone). **Enable task:** a Status select (Migrated, Not Migrated, Failed, Skipped) and a server-paged table of the organizations with one button per row: Migrate (enables the organization and sends it with all its users in one run; a parish with its missions) or, when already migrated, Sync Again (rows already synced are skipped); a confirm dialog first (user passwords go to CFR); a live statistics panel (progress bar, Organizations Migrated, Users Migrated, Failed, Skipped, the reason of every failed or skipped row, Stop After Current Batch). **History task:** a read-only server-paged table of every push (Type, Id, Name, Status, Outcome, Details, Processed) with Type and Status filters, search and export. A user is sent only when its organization is enabled, otherwise the row is skipped ("Enable The Diocese First." / "Enable The Parish First."). The actions need Read/Write; the history needs Read. The history and Sync Again need script 930, written and not yet applied to any database |
| 11 | - | CFR Sync - Parish |  | (inactive) | Inactive since 2026-11-30 | Merged into feature 10; was the same page for parishes: counts for Parish, Mission and Parish User; Sync All Parishes, Retry Failed, Include Parish Users, Preview Only. Tabs All / Parish / Mission / Parish User; row actions Sync, Sync This Parish / Mission, History |
| 14 | - | Organizations |  | `/organizations` | Developed (2026-11-26; script `578`; add / edit since step 3) | Org ID, Organization Name, City, State, DMS Access, Event Access, Start Date, End Date, Active Donors (the Donor and Event organisations of `optionccom_ed`, copied from the Donor SuperAdmin, which keeps its own (owner decision 2026-11-26), ParishAcutis phase 11); export of every row; "Add Organization" and the Edit row action with Read/Write (form `/add-organization`, `/edit-organization`: Organization Details, Access, Admin Account, the logo upload with preview and Remove / Keep Logo; on edit two tabs, Organization Details and CFR Sync (owner decisions 2026-11-26: the logo is uploaded here and shown by Donor; the CFR Sync of the Donor / Event organisations is done here); since 2026-12-01 three: Organization Details, Payment Settings (the MattMoney Organization Id, Organization Key, Application Key, Accept Credit Cards, Accept eCheck; moved from the Donor Admin page `/payment-settings`, owner decision 2026-12-01) and CFR Sync) |
| 15 | - | Organization Rights |  | `/organization-access-rights` | Developed (2026-11-26, phase 11 step 3; script `579`; owner renamed it from "Organization Access Rights") | Org ID, Organization Name, Start Date, End Date, DMS Access, Event Access (only a toggle in each cell, the header names it); the organisations whose licence has not ended; changes kept across pages, Save and Cancel centred below the table |
| 16 | - | CFR Sync Queue |  | (inactive) | Inactive since 2026-11-30 | No menu entry or route; the queue API and worker are unchanged. The background queue behind a saved parish (2026-11-26): rows of parishes waiting to be pushed to CFR or given up after 6 tries. Columns: Parish, Diocese, Status (Waiting / Given Up), Attempts, Next Attempt, Last Error; filter Status and search; Queue Parish, Queue Pending Parishes (Read/Write), retry of a given-up row. Menu id 16 (script 601).|
| 18 | Administration | Seminaries |  | `/seminaries` | Developed, scripts `636` and `637` applied 2026-12-01 (owner decision "Add + oversight"; menu row Id 18, SortOrder 4, role 1 Read/Write; id 17 is the Role Details row, created on the development database before its script; `dev`'s script `636_ParishAcutis_Role_Manage.sql` adds it) | Seminary Name, Type, Owner Type, Owner, Located In Diocese, Seminarians, Administrator, Status. Add Seminary (`/add-seminary`, with the Owner section and the first Seminary Portal Administrator), Edit (`/edit-seminary`, with the ownership history: Effective Date, From, To, Reason, Recorded On), Activate / Deactivate, Transfer Ownership dialog. Icon `GraduationCap`, SortOrder of Parish |
| 19 | AI Integration | AI Integration (group) |  | (no route) | Developed as a group (2026-12-07; script 013, now `Source/Database/AIAssistant/025_AIAssistant_Menu.sql`, applied to the shared development database on 2026-12-08; `Activity` icon; shown with every child the role may open) | - |
| 20 | AI Integration | AI Customers |  | `/ai-customers` | Developed (2026-12-07, with the Models and Default Model fields of 2026-12-08 and, the same day, the Keys table: many keys per customer; menu row 20; role 1 Read/Write; also `/add-ai-customer`, `/edit-ai-customer`, `/ai-customer-users`) | Type, Customer, Diocese, Enabled, Key, Allowed Users, Tokens Left (the token limit left on the key serving the default model), Status, Reason (why a customer is Blocked or Disabled), Updated; row actions include Users and Send Test Message; the form has a Keys table (Models, Token Limit, Used, Remaining; Add Key: an own key or a linked platform key, with one creatable Models control (typed model codes are added as new models), Token Limit and Limit Period; row action Edit Limit And Models) and no Apply To Child Parishes field (removed 2026-12-09) |
| 21 | AI Integration | AI Usage |  | `/ai-usage` | Developed (2026-12-07; menu row 21) | Tabs Usage Summary (per customer for a date range; columns and totals FAQ Answers, Tokens Saved By FAQ, Cache Hit Ratio) and Usage Detail (every model call and FAQ answer; Answered By, Tokens Saved); no cost and no Token Budgets tab since 2026-12-09 (the token limit is set on the key) |
| 22 | AI Integration | AI Keys |  | `/ai-keys` | Developed (2026-12-07; menu row 22) | Every platform and client key (never a value): customer, provider, label, last four characters, Models, Token Limit, Used, Remaining, status; row actions Edit Key (platform keys: label, optional API key, limit and models, the provider read-only; was Edit Limit And Models, renamed 2026-12-10), Open Customer, Activate, Disable, Test Connection; header button Add Platform Key (2026-12-08; with one creatable Models control (typed model codes are added as new models), Token Limit and Limit Period since 2026-12-09) |
| 23 | AI Integration | AI Providers & Models |  | `/ai-providers` | Developed (2026-12-07; menu row 23) | Tabs Providers (header button Add Provider, 2026-12-08), Models (with a Size, 2026-12-08) and Token Weights; the Model Prices tab was removed on 2026-12-09 |
| 24 | AI Integration | AI Knowledge |  | `/ai-knowledge` | Developed (2026-12-07; menu row 24, script 027, now `025_AIAssistant_Menu.sql`, applied to the shared development database on 2026-12-08; also `/ai-knowledge-version`, `/ai-knowledge-page`, `/ai-knowledge-freshness`) | Knowledge versions of a portal (Version, Status, Build Label, Pages, Terms, Created, Published); version pages, glossary, review changes, publish and discard; page detail with the text the chat reads; the freshness strip and the button View Out Of Date Pages (Portal, Kind, Page, Route, Reason) |
| 25 | AI Integration | AI Rules |  | `/ai-rules` | Developed (2026-12-07; menu row 25, script 027; also `/add-ai-rule`, `/edit-ai-rule`) | Tabs Rules (code, effect, subject, locked, active) and Rules Pack Preview; locked baseline rules are view only, no delete |
| 26 | AI Integration | AI FAQ |  | `/ai-faq` | Developed (2026-12-08; menu row 26, icon `BookMarked`, script 030, now `025_AIAssistant_Menu.sql`, applied to the shared development database on 2026-12-08; also `/add-ai-faq`, `/edit-ai-faq`, `/ai-questions`; role 1 Read/Write) | FAQ list (Question, Portal, Page, Language, Status, Hits, Tokens Saved, Last Used, Needs Review; Edit, Activate, Retire, Set To Draft, no delete) and the Top Questions list (Question, Portal, Page, Language, Times Asked, Answered By Model, Answered From FAQ, In FAQ, Dismissed; Make FAQ, View Sample Answer, Dismiss, Restore) |
| 27 | AI Integration | AI Settings |  | `/ai-settings` | Developed (2026-12-10; menu row 27, icon `Settings`, child of group 19, sort order 8, script 073, now `025_AIAssistant_Menu.sql` (the table is in 001 and the procedure in 020), written and proved on a scratch database, not yet applied to the shared development database; role 1 Read/Write) | The tuning values of the AI chat kept in the database: one card per group, a field per setting (number, switch or text), Default, Overridden badge, Reset To Default per setting, Save and Cancel, Reset All To Defaults; the allowed provider hosts, allowed reply hosts and Anthropic address stay in appsettings and are not shown |
| 29 | AI Integration | AI Security |  | `/ai-security` | Developed (2026-12-15; menu row 29, child of group 19, sort order 9, backend script 030; `nav.ts` icon `ShieldCheck`; role 1 Read/Write, Read Only may view; not clicked through in a browser) | The blocked requests of the AI chat recorded from the Diocese and Parish assistants: four summary cards (Total Attempts, New, High Severity, Medium Severity), Most Frequent Users, filters (Date Range, Severity, Portal, Status, Category), a server-paged list (When, Organization, User, Role, Category, Severity, Request, Status) and the row action Mark Reviewed or Reopen with an optional note (Read/Write) or View Details (Read Only) |
| (set by the menu script) | AI Integration | AI Customer Report |  | `/ai-customer-report` | Developed (2026-12-15; frontend only: `nav.ts` icon `UsersRound`, route guarded by the page right; the menu row, its number and its icon name are added by the backend menu script, the icon name must exist in `navIcons.ts`; not run against the API, not clicked through in a browser) | Read only, every diocese and parish customer: filters (Date Range, Customer Type, AI Status, Usage), a Totals card (Customers, Enabled, Disabled, With Usage, Requests, Weighted Tokens, Input Tokens, Output Tokens, FAQ Answers, Tokens Saved By FAQ) and a server-paged list (Customer, Type, Diocese, AI Status, User Access, Active Users, token figures, Token Limit, Tokens Used, Tokens Remaining, Last Used, Thumbs Up, Thumbs Down; export) |
| (set by the menu script) | AI Integration | AI Feedback |  | `/ai-feedback` | Developed (2026-12-15; frontend only: `nav.ts` icon `ThumbsUp`, which `navIcons.ts` does not list yet; the menu row and its number are added by the backend menu script; not run against the API, not clicked through in a browser) | Read only: filters (Date Range, Customer Type, Portal), seven summary cards (Total Ratings, Thumbs Up, Thumbs Down, Helpful Ratio, With Comments, Learned Using Feedback, Answers Flagged For Review), Ratings By Portal, and two tabs: Ratings (a server-paged list, no question or answer text) and Learning (screened sample questions with their thumbs and status; a read-only dialog with the Open FAQ button to `/edit-ai-faq`) |
| 23 | Administration | Institutions |  | `/institutions` | Developed (Institutions IN4, 2026-12-04; script `836`, not applied; menu id 23 since the merge of `dev` of 2026-12-07 (17 Role Details, 18 Seminaries, 18 to 22 AI Integration on `dev`); not clicked through; icon `School`) | Read only, every diocese: Name, Code, Diocese, Type, Owned By, Located In, Head, Staff, Established On, Status; filters Diocese, Owned By, Type, Status; export. View -> `/view-institution` (owner and own fields, Head, Current Staff, Documents, Supporting Parishes). Dashboard card "Institutions" (totals, per owner kind, top dioceses) with the same right. Role 1 Acutis Admin Read/Write |

Rows 14 and 15 replace the Donor app's SuperAdmin menu entries "Organization Access Rights" (`Donor.Menu_List` 104) and "Organizations" (109), which are hidden in Donor (owner decision 2026-11-26, menu only, no script: the Donor API leaves them out of the menu it sends, `DonorMenu.HiddenFeatureIds`; the `Donor.Menu_List` rows, the Donor pages, routes and API stay).

All 8 rows of the legacy Acutis menu are kept. Liturgy Calendar was added: the legacy app had its routes but no menu entry. The legacy features that are not a menu page any more (moved, deferred or dropped) are listed in Appendix D.

---

## 5A. Institution portal menu

App `Source/Frontend/institution`, API `/institution`, table `Institution.ModuleFeature` (Institutions phase IN2, script `817_Institution_ModuleFeature.sql`, written, not applied; decision D7 of `.claude/phases/Institution/phase-2-portal-foundation/PHASE.md`). The portal of one institution of the register (a school, hospital, charity) for its Admin and its staff; the institution is chosen at sign-in. Pages: `.claude/architecture/Institution/pages.md`.

**Tree (as shown in the sidebar):**

```
Dashboard
INSTITUTION
  Institution Profile, Staff, Documents, Job Roles, Compliance Renewals
  (11 Safe Environment and 12 Licences And Certifications: grantable, no sidebar entry; Staff Details tabs)
MY ACCOUNT
  My Profile, Change Password
```

| Id | Section | Menu | Route | Icon | Status | Admin | Staff |
|---|---|---|---|---|---|---|---|
| 1 | - | Dashboard | `/` | `LayoutDashboard` | Developed (welcome strip, institution card; counts since IN3; Compliance Renewals card since IN5 with the right on 6) | Read/Write | - (grantable) |
| 9 | Institution (header) | | | | - | Read/Write | Read Only (hidden while no child is visible) |
| 2 | Institution | Institution Profile | `/institution-profile` | `Building2` | Developed (IN3, 2026-12-02; not clicked through) | Read/Write | - (grantable) |
| 3 | Institution | Staff | `/staff` | `Users` | Developed (IN3, 2026-12-02; not clicked through) | Read/Write | - (grantable) |
| 4 | Institution | Documents | `/documents` | `FileText` | Developed (IN3, 2026-12-02; not clicked through) | Read/Write | - (grantable) |
| 5 | Institution | Job Roles | `/job-roles` | `Briefcase` | Developed (IN3, 2026-12-02; not clicked through) | Read/Write | - (grantable) |
| 6 | Institution | Compliance Renewals | `/compliance-renewals` | `ShieldCheck` | Developed (IN5, 2026-12-04; not clicked through): Name, Item, Kind, Due On, Days Left, Status; filters Window, Kind | Read/Write | - (grantable) |
| 11 | Institution (under Staff) | Safe Environment | (none) | - | Developed (IN5): the Safe Environment tab of Staff Details; no sidebar entry (Kind 2, no route, script 840) | Read/Write | - (grantable) |
| 12 | Institution (under Staff) | Licences And Certifications | (none) | - | Developed (IN5): the Licences And Certifications and Catechist Certification tabs of Staff Details; no sidebar entry | Read/Write | - (grantable) |
| 10 | My Account (header) | | | | - | Read/Write | Read/Write |
| 7 | My Account | My Profile | `/profile` | `IdCard` | Developed | Read/Write | Read/Write |
| 8 | My Account | Change Password | `/change-password` | `Settings` | Developed | Read/Write | Read/Write |

Rights: the **Admin has every entry**; **Staff has only My Account** (My Profile and Change Password) until the Admin gives a staff member View or Manage on a grantable entry (1 to 6, and 11 and 12 since IN5; the Access tab of Staff Details, IN3). Role History, Recognition and Exit follow Staff (3). Owner check open: Compliance Renewals (6) lists the Safe Environment and credential items whatever the person's right on 11 and 12. The API checks the right on every action. The icons are names the shared `navIcons.ts` knows (`Briefcase`, `Settings`; the first design named `BriefcaseBusiness` and `KeyRound`, which it lacks). Pages outside the menu: Sign In `/login`, Choose Your Institution `/choose-institution`, Forgot Password `/forgot-password`, Set Password `/set-password` (the invitation and forgot-password link), the CFR launch `/sso/authorization`.

---

## 6. Pages not developed

### 6.1 Shown in the menu as "Coming Soon" (9)

| Portal | Id | Menu | Route | Why it is not built | What it would show (from the legacy page) | Recommendation |
|---|---|---|---|---|---|---|
| Diocese | 40 | Administration > Diocese Calendar | `/diocese-calendar` | Integration deferred (owner decision D4), no planned phase. Not in the legacy menu (no right could be granted) | An iframe of the diocese's public Google Calendar. Its only data (Google Calendar Id and URL) is already on General Settings | Hide (`IsActive = 0`) until D4 is planned; then a Dashboard card. **Overtaken 2026-11-24:** the owner made it show the Events Month view instead (developed; the embed stays postponed) |
| Diocese | 25 | Reports > Sacramental Reports > Baptism | `/reports/baptism` | Diocese phase 10, blocked on Parish phase 5 (the registers) | Baptism Name, Date Of Birth, Member, Family Name, Baptism Date, Place Of Baptism, Parish Name, Pastor Name | Build as **one** page with a Sacrament select (section 8); hide the six rows until then |
| Diocese | 26 | ... > Holy Eucharist | `/reports/eucharist` | same | Member, Date Of Birth, Date Of Holy Eucharist, Place, Parish Name, Pastor Name | same |
| Diocese | 27 | ... > Confirmation | `/reports/confirmation` | same | Member, Date Of Confirmation, Parish Name, Pastor Name, Father Name, Mother Name | same |
| Diocese | 28 | ... > Matrimony | `/reports/matrimony` | same | Bridegroom Name, Bride Name, Marriage Date, parents of both, Witness, Parish Name, City | same |
| Diocese | 29 | ... > Anointing Of The Sick | `/reports/anointing` | same | Family Name, Member, Role, Date Of Anointing, Parish Name, Pastor Name, Place | same |
| Diocese | 30 | ... > Bereavement And Funeral | `/reports/funerals` | same | Member, Role, Date Of Death, Parish Name, Pastor Name, Place Of Death, Place Of Funeral | same |
| Parish | 19 | Communication > Alerts | `/alerts` | Blocked on decision P55 (the outside e-mail / SMS / voice provider); MAPPING 9.1 to 9.6 | Alert Id, Sent Status, Alert Name, Alert Type, Launch Date, Email, Voice, Text; a status page with Name, Target, Status, Date And Time Sent | Hidden until P55 is decided (script 939, applied to the development database on 2026-12-17 only) |
| Parish | 38 | Parish Profile > Institute | `/institutes` | Waited on P23 (the diocese's own list of institutes); MAPPING 4.8. The Diocese app now has its Institutes module, so the blocker may be gone | Institute Id, Institute Name, Manage By, Start Date, Establishment Date, City, Mobile Number | Do not build a second page: make "Institute" a type of Institutions (100), or the institute select on the institution form (section 8) |

The legacy sacramental report columns are from `Doc/Migration/DiocesePortal/Inventory/D_admin_auth_reports.md`; the others from the inventories named in the appendices.

### 6.2 Built but not in any menu (reached from a page or public)

| Portal | Pages |
|---|---|
| All three | `/login`, `/forgot-password`, `/reset-password` (Parish: no reset; since 2026-12-16 `/forgot-password` points to CFR, MAPPING 0.10), `/profile` (My Profile, from the header account menu) |
| Diocese | `/parish-profile` (read-only parish view from the Parish list), `/auto-login` (sign-in handed over from the Acutis portal), the `/add-*`, `/edit-*`, `/import-*` and `/view-*` forms |
| Parish | `/register` (public registration, opened by the parish's link: Register As Family / Register As Member, which open `/register-family` and `/register-member`), `/notifications` (also the header bell; a menu entry, 112 Notifications, since script 148 of 2026-11-19), `/my-requests` and `/sacrament-request` (a read-only user's request for a certificate or a correction), `/family-history`, `/bulk-edit-families`, the imports (`/import-families`, `/import-staff`, `/import-baptism`, `/import-eucharist`, `/import-confirmation`, `/import-matrimony`), the five certificate print pages, `/report-print`, `/auto-login` |
| Acutis | `/diocese-users`, `/parish-users` (read-only account lists of a diocese or a parish, with a Sign In row action per user since 2026-12-14), `/import-reading` (readings import wizard), the add and edit forms |

### 6.3 Parish rows hidden in the seed (27, and 44 since script 851; not shown, not grantable)

| Group | Ids and menus | Why | Where it belongs |
|---|---|---|---|
| Hand-overs to other systems | 22 Community Impact (Giving), 23 Event, 24 Volunteer, 99 E-Forms | Legacy menu links that jumped to other applications (P8, P9; MAPPING 0.13, Deferred) | Giving: the Donor service; Event: the Event service; Volunteer and E-Forms: outside this repo |
| Accounting | 45 Accounting (header), 46 Accounts, 47 Categories, 48 Funds, 49 Register Transaction, 85 Transaction Summary, 54 Saved Payees, 107 Accounts & Payroll | Dropped by the owner (P51, 2026-11-13); the legacy app itself hid the block as not developed | Dropped |
| Accounting, no legacy page | 50 Revenue, 51 Expenses, 52 Budgets, 53 Transferring Money, 55 Accounting Reports | No legacy route (P8) | Dropped (dead) |
| Facility | 25 Facility Management, 26 Buildings And Rooms, 27 Assets, 28 Request Form, 29 Maintenance | Dropped (P51), removed from the menu (P65, 2026-11-14) by script 096 | Dropped |
| Mass requests and budget | 62 Mass Requests, 75 Mass Requests report, 108 Budget | Dropped (P51, P65) by script 096. **62 and 75 are back since 2026-11-19** (owner decision O7, script 148, Parish phase 14: `/mass-requests`, `/mass-request-report`); 108 stays dropped | 62, 75: Parish (built); 108: Dropped |
| Removed by the owner | 44 Base Community | Owner request 2026-12-08: the page and its endpoints removed, the data kept (script 851) | Removed |
| Dead legacy entries | 35 Ordained Priests, 41 Commissions | No legacy route (35); routes commented out and the feature deleted in the legacy app (41; P40) | Dropped. Clergy are in Our Pastors and Church Profile; Commissions exist only in the Diocese portal |

The legacy columns of each of these rows are listed in Appendix C ("Hidden, deferred and dropped Parish menu rows").

---

## 7. The same feature in several portals

The three portals show the same kinds of data, under different names and routes. Aligning them is the cheapest simplification for a user who works in more than one portal.

| Feature | Diocese portal | Parish portal | Acutis portal | Comment |
|---|---|---|---|---|
| Dashboard | Dashboard `/` | Dashboard `/` | Dashboard `/` (empty) | Acutis shows no figures |
| Diocese record | Church Profile > Diocese `/diocese` (edit) | Parish Profile > Diocese `/diocese` (read only) | Administration > Diocese `/diocese-details` (create, edit, close) | `dbo.Diocese` is edited in two portals |
| Vicariates | Vicariate `/vicariates` | Vicariate `/vicariate` (read only, own vicariate) | - | |
| Parishes | Parish `/parishes` | Parish `/parish` (own parish) | Parish `/parish-details` (create, edit, administrator) | Parish data is edited in two portals |
| Mission parishes | - (Mission Parish `/mission-parishes` until 2026-12-08) | - (34 `/mission-parishes` until 2026-12-08; the menu row is hidden by script 939) | - | neither the Diocese nor the Parish portal shows mission parishes since 2026-12-08 (screens only; the API and the data are unchanged) |
| Clusters (2026-12-08) | Cluster `/clusters` (edit) | the Cluster card of Parish `/parish` (read only) and Cluster Dashboard `/cluster-dashboard` (figures of every parish of the cluster, parish switch) | - | one record set, `dbo.Cluster` |
| Institutes | Institutes `/institutes` | Institute `/institutes` (Coming Soon) and Institutions `/institutions` | - | "Institute" vs "Institutions" confuses users |
| Clergy | Members > Pastors Details `/priests` | Our Pastors `/our-pastors` (read only) | - | three names for one thing (plus the hidden "Ordained Priests") |
| Religious men and women | Members > Religious Orders Men, Religious Orders Women (Religious Men, Religious Women until script 898, 2026-12-11) | People > Religious Orders Men, Religious Orders Women (Religious Men, Religious Women until script 897, 2026-12-11) | - | the two portals name the pages alike again since 2026-12-11 (owner request "rename it in the Diocese menu and reports too"; the custom report types follow, scripts 899 and 900) |
| Seminarians | Members > Seminarians (child) | Parish Profile > Seminarian (top item) | - | different section and number |
| Staff | Members > Staff Details `/staff` | People > Staff `/staff` | - | "Members" means clergy and staff in the Diocese portal but lay parishioners in the Parish portal |
| Ministry bodies | Council, Commissions, Associations, Communities | Council, Associations, Communities (Base Community until 2026-12-08) | - | one shared page per portal (`MINISTRY_KINDS`) |
| My groups | Groups `/ministry-groups` | Groups `/ministry-groups` (really "My Ministries") | - | |
| Programs | Programs `/programs` | Programs `/programs` | - | |
| Announcements | Communication > Announcements | Communication > Announcements | - | same columns |
| Leader's message | Bishop's Message `/bishop-message` | Pastor Message `/pastor-message` | - | one-field pages |
| Calendar and readings | Diocese Calendar (Coming Soon) | Liturgy Calendar (read only; since 2026-12-07 the Parish Calendar, which shows the readings among the parish's own entries) and Daily Reading (since 2026-12-16 the Catholic Content readings) | Settings > Liturgy Calendar (maintained here) | three reading displays to reconcile |
| Sacramental reports | 6 reports (Coming Soon) | 5 reports (developed) | - | Parish has no Anointing report |
| Custom reports | General Reports > Custom Report `/reports/custom` | General Reports > Custom Reports `/custom-reports`, plus a group "Custom Report" with two fixed reports | - | |
| User rights | Administration > User Rights | Administration > User Rights | Settings > User Rights (edits all three portals) | the same right can be changed from two places; decided 2026-11-18: Acutis only (8.5) |
| General settings | Settings > General Settings `/settings` | General > General Settings `/general-settings` | - | section "Settings" vs "General", route differs |
| Data acquisition (lookups) | Settings > Data Acquisition (only User Role editable) | General > Data Acquisition (7 lookup tabs) | Settings > Data Acquisition (roles, countries, states) | the global roles are edited in Acutis and shown read only in Diocese |

---

## 8. How the menus can be simplified

### 8.1 What makes the menus long today

1. **One screen, several menu rows.** The code already shares one page between rows, and only the menu repeats it:
   - Diocese 19, 20, 21, 22 and Parish 40, 42, 43 are one ministries page each (`MINISTRY_KINDS`, same columns: Name, Establishment Date, Director, Members, Status).
   - Diocese 15, 16, 43 and Parish 36, 37, 105 are one `religious-people` module, with the kind taken from the path.
   - Parish 92 Worship Services, 93 Templates, 89 Settings and 60 Teams And Roles are all the `worship-planner` module. Templates are services flagged "Use As A Template".
   - Parish 109 Blogs and 110 Forums share the `posts` module and the same add, edit and view routes.
   - Parish 79 to 83 share one `SacramentReport` controller and page pattern, and Diocese 25 to 30 follow one legacy pattern.
2. **The same data in a list and again in a report.** Diocese 32 "Parish Details" repeats the CSV exports of Parish, Mission Parish, Associations and Communities. Diocese 44 Pastor Transfer repeats 33 Transfer and the History tab of the pastor form. Parish 79 to 83 repeat the register lists, which already export. Parish 74 Member Statistics and 96 Parish Member return the same row type.
3. **Status views shown as menus.** Parish 86 Archive Users is the Members and Staff lists in the "Archived" state. Diocese 39 and Parish 102 "Groups" are the signed-in user's own ministries.
4. **Placeholders and thin sections.** Nine Coming Soon links. The Diocese "Settings" section holds two items and "Administration" holds User Rights and a placeholder. Parish group 84 "Custom Report" holds two fixed reports that are not custom.
5. **Misleading or inconsistent names.**
   - Parish 95 "Tags" is a Ministry Members report, 74 "Member Statistics" is a member list, 102 "Groups" is My Ministries, and 86 "Archive Users" is the page "Archived Users" at `/archived-members`.
   - Diocese 32 "Parish Details" is also the page title of the Parish list.
   - Singular and plural titles are mixed inside each portal ("Council" beside "Commissions"), while every route is plural.
   - Section names differ between portals (section 7).
6. **Items in the wrong place.**
   - Parish 105 Seminarian sits under Parish Profile, while its siblings 36 and 37 sit under People.
   - Parish 88 Audit Report (a statistics report) sits under General > Church Health.
   - Acutis 9 Liturgy Calendar (content) sits under Settings.
   - Diocese 40 Diocese Calendar sits under Administration.

### 8.2 Principles

1. **One page per subject, tabs for its kinds.** A menu link opens a subject (Ministries, Religious, Sacramental Register). Its kinds become tabs or a type filter of that page.
2. **The same section names, titles and routes in every portal.** Section names: Dashboard, People (Parish) or Clergy And Religious (Diocese), Church Profile, Sacraments, Ministries, Worship, Communication, Reports, Administration. Titles are plural for lists ("Parishes", "Institutes"); routes follow F-22 (`/{feature}`, `/add-{feature}`, `/edit-{feature}`).
3. **No placeholder in the menu.** A row whose page is not built is `IsActive = 0` until it is.
4. **No section or group with a single item.** One item goes up to its parent level.
5. **Reports live under Reports, settings under Administration, content where users work with it.**
6. **Rights never get lost.** Every existing feature id stays and keeps its rights (section 8.4).

### 8.3 Proposed menus

Approved by the owner on 2026-11-18, with User Rights removed from the Diocese and Parish menus (decision 5: rights are edited only in Acutis).

**2026-11-19:** for the Diocese portal, the target menu below and decision 5 are superseded by the owner's menu of 2026-11-19 (`Doc/Migration/OptionCDioceseApi/03-implementation-plan.md` section 4.1, script 142); User Rights stays in the Diocese and Parish menus. The Parish target menu below is superseded too: section 4.2 of that plan was built on 2026-11-19 by script 148 (Parish phase 14; the current tree is in section 4).

#### Diocese portal: 34 links in 5 sections and 4 groups -> 16 links in 5 sections, no group

| New section | New menu link | Page and tabs | Old ids absorbed |
|---|---|---|---|
| - | Dashboard | unchanged | 1 |
| - | Announcements | tabs Announcements, Bishop's Message | 5, 6 |
| Church Profile | Diocese | unchanged | 8 |
| | Vicariates | unchanged | 9 |
| | Parishes | tabs Parishes, Mission Parishes | 10, 11 |
| | Institutes | tabs Institutes, Members, Institutions (the extra tabs of today's Institute Report) | 12, 37 |
| Clergy And Religious | Pastors | tabs Pastors, Transfer, Transfer History | 14, 33, 44 |
| | Religious | tabs Religious Men, Religious Women, Seminarians | 15, 16, 43 |
| | Staff | unchanged | 17 |
| Ministries | Ministries | tabs Councils, Commissions, Associations, Communities, My Groups | 19, 20, 21, 22, 39 |
| | Programs | unchanged | 41 |
| Reports | Sacramental Reports | one page with a Sacrament select (hidden until built) | 25 to 30 |
| | Directory | renamed from "Parish Details"; keep only the tabs that are not plain list exports | 32 |
| | Custom Report | unchanged | 42 |
| Administration | General Settings | unchanged | 35 |
| | Data Acquisition | unchanged (the diocese's own roles are still created here; their rights are granted in Acutis) | 36 |
| hidden | - | Diocese Calendar until decision D4 | 40 |
| hidden | - | User Rights: edited only in the Acutis portal (decision 5) | 3 |

#### Parish portal: 65 links in 6 sections and 8 groups -> 28 links in 8 sections, no group

| New section | New menu link | Page and tabs | Old ids absorbed |
|---|---|---|---|
| - | Dashboard | unchanged | 1 |
| - | Registrations And Requests | renamed from "New Registrations" (page title is "Registrations") | 3 |
| People | Families | unchanged (Import, History, Bulk Edit stay sub-pages) | 5 |
| | Members | Status filter gains "Archived" (Restore action) | 6, 86 (members tab) |
| | Staff | Status filter gains "Archived" | 7, 86 (staff tab) |
| | Religious | tabs Religious Men, Religious Women, Seminarians | 36, 37, 105 |
| Sacraments | Sacramental Register | tabs Baptism, Holy Eucharist, Confirmation, Matrimony, Anointing Of The Sick, Funerals; one shared import page | 9, 10, 11, 12, 14, 15 |
| | Sacramental Reports | one page with a Sacrament select | 79 to 83 |
| Communication | Announcements | tabs Announcements, Pastor Message | 21, 91 |
| | Connect Cards | unchanged | 18 |
| | Newsletters | unchanged | 20 |
| | Blogs And Forums | tabs Blogs, Forums | 109, 110 |
| | Surveys | one page: authoring and results for Read/Write, answering for the others | 87, 90 |
| Church Profile | Parish Profile | tabs Parish, Diocese, Vicariate, Clergy, Mission Parishes | 33, 31, 32, 101, 34 |
| | Institutions | gains an Institute type, or an institute select from the diocese list | 100, 38 |
| Ministries | Ministries | tabs Councils, Associations, Communities, My Ministries (Base Communities dropped: removed 2026-12-08) | 40, 42, 43, 102 |
| | Programs | unchanged | 106 |
| | Activities | calendar and list; the per-ministry activity pages become a filter (2026-12-08, owner request: the calendar was removed from the Activities page; every activity is on 58 Parish Calendar, so the page is the list only) | 98 |
| Worship | Mass Schedule | unchanged | 57 |
| | Readings | tabs Liturgy Calendar (from Acutis), Parish Readings (58 is the Parish Calendar since 2026-12-07) | 58, 63 |
| | Worship Planner | tabs Services, Templates, Teams And Roles, Settings | 92, 93, 60, 89 |
| | Song Library | unchanged | 61 |
| Reports | People Reports | report picker: Member List, Member Directory, Birthdays, Member Notes, Mailing Labels, Family Statistics, Parish Member | 74, 76, 72, 77, 71, 73, 96 |
| | Ministry Reports | report picker: Ministry Members (today "Tags"), Parish Ministries | 95, 97 |
| | Audit Report | moved from Church Health | 88 |
| | Custom Reports | unchanged (the report builder) | 70 |
| Administration | General Settings | unchanged | 65 |
| | Data Acquisition | unchanged (the parish's own roles are still created here; their rights are granted in Acutis) | 66 |
| hidden | - | Alerts until P55 | 19 |
| hidden | - | User Rights: edited only in the Acutis portal (decision 5) | 16 |

Groups 4, 8, 17, 59, 67, 69, 78 and 84 and the section headers that become empty are no longer needed. They stay in the table (their ids are reserved) with `IsActive = 0`.

#### Acutis portal: 7 links in 2 sections -> 7 links in 3 sections (regroup and rename)

| New section | New menu link | Old id | Change |
|---|---|---|---|
| - | Dashboard | 1 | Give it figures (dioceses, parishes, users, readings this week), or land on Dioceses |
| Directory | Dioceses | 3 | Plural title; route unchanged |
| | Parishes | 4 | Plural title |
| | Acutis Users | 5 | Renamed from "User Details" so it is not confused with the diocese and parish accounts |
| Content | Liturgy Calendar | 9 | Moved out of Settings (new header row) |
| Administration | User Rights | 7 | Section renamed from "Settings". The only place where rights are edited, for all three portals (decision 5); it gains a "Default (every parish)" choice (8.5) |
| | Data Acquisition | 8 | Add the missing "Acutis Role" tab (today `ParishAcutis.Role` has no maintenance screen). Done 2026-12-02 (and Role Details, feature 17, since 2026-11-30) |

The Acutis menu is already short. The real simplification there is outside the menu: the same records are edited in two portals (diocese and parish data, rights, global roles). Section 8.5 records what the owner decided for each.

### 8.4 How to do it without losing rights

**Level 1: menu data only (one script per portal, no code, low risk).** This changes `Title`, `ParentId`, `SortOrder`, `Kind` and `IsActive` in `{Schema}.ModuleFeature`, as a new numbered script in `Source/Database/2.Script` (`database-change` skill). It is safe to re-run, and no feature id is removed, so every `ModuleRight` row keeps working.
- Hide the 9 Coming Soon rows (Diocese 40, 25 to 30; Parish 19, 38).
- Hide User Rights in the Diocese (3) and Parish (16) menus (decision 5), but only after the Acutis page can edit the Parish defaults (8.5, decision 5 follow-ups).
- Rename: Parish 102 Groups -> My Ministries, 95 Tags -> Ministry Members, 74 Member Statistics -> Member List, 86 Archive Users -> Archived Users, 3 New Registrations -> Registrations And Requests; Diocese 32 Parish Details -> Directory, 33 Transfer -> Pastor Transfer, 44 -> Pastor Transfer History; plural list titles everywhere; Acutis 5 -> Acutis Users.
- Regroup:
  - Parish: 105 Seminarian moves under People; 88 Audit Report moves to Reports; 96 and 97 move into General Reports, and group 84 is hidden.
  - Parish section "Parish Profile" becomes "Church Profile" and "General" becomes "Administration".
  - Diocese section "Settings" is merged into "Administration".
  - Acutis gets the new header "Content" for Liturgy Calendar.
- After the script, the shared `buildNav` already drops empty groups and headers, and the User Rights tree reads the same table, so no code changes.

**Level 2: merge pages into one page with tabs (code, per module).** One menu link then opens a page whose tabs were separate menu rows. To keep a separate right per tab (for example, Read Only on Forums but Read/Write on Blogs, as the Parish defaults already do for roles 11 and 12), keep the old feature ids as **tab rights**:
- Add `Kind = 3` ("tab: granted in User Rights, not drawn in the sidebar") to `{Schema}.ModuleFeature`. This needs a change to the `CK_ModuleFeature_Kind` check and to the menu procedures.
- Teach `buildNav` to skip `Kind 3`. This is shared code, so the change goes in all six apps in the same change (rule F-15).
- The merged page shows a tab only when `useFeatureAccess` grants its feature id, and the API keeps checking the same ids. The existing rights rows therefore keep their meaning, and no data migration is needed.
- Keep the old routes for a while as redirects to the new page and tab, so bookmarks and the dashboard "View All" links still work.

**Level 3: align titles and routes across portals.** Same title and route for the same feature (section 7), for example `/settings` vs `/general-settings` and `/reports/custom` vs `/custom-reports`. Do this route by route, together with the Level 2 page work, and update the architecture notes and `MAPPING.md` in the same change.

**Suggested order:**

| Step | Work | Portals | Size | Visible result |
|---|---|---|---|---|
| 1 | Level 1 script: hide placeholders and User Rights, rename, regroup (after the Acutis default-rights choice of 8.5) | all three | small (3 scripts, plus the Acutis change) | Diocese 34 -> 26 links, Parish 65 -> 62 links, cleaner names and sections |
| 2 | `Kind 3` tab rights: schema, procedures, `buildNav`, the Acutis User Rights tree | all six apps (shared code) | medium | enables every merge below |
| 3 | Merge pages that already share one module: Ministries, Religious, Worship Planner, Blogs And Forums, Announcements + leader's message | Diocese, Parish | medium | Diocese 26 -> 19 links, Parish 62 -> 51 |
| 4 | Merge the sacramental registers, the Archived status, Parish Profile tabs, Readings, Surveys | Parish | large | Parish 51 -> 39 links |
| 5 | Report pickers (People Reports, Ministry Reports), one Sacramental Reports page, Diocese Pastors, Parishes and Institutes tabs | Diocese, Parish | medium | Diocese 19 -> 15 links (16 once its Sacramental Reports are built), Parish 39 -> 28 |
| 6 | Route and title alignment across portals | all | small per route | one vocabulary for users of several portals |

### 8.5 Owner decisions

| # | Question | Decision (2026-11-18) | What follows from it |
|---|---|---|---|
| 1 | Approve the target menus of 8.3 | **Approved** | Level 1 can start without Level 2 |
| 2 | Tab rights: a separate right per tab, or one right per merged page | **Each tab keeps its own access right** | `Kind 3` tab rights (8.4 Level 2). No right is lost and no role has to be re-granted |
| 3 | Institute vs Institutions (Parish 38 and 100) | **Open** | Until decided, Parish 38 stays hidden and 100 stays as it is |
| 4 | Who edits the diocese and parish records | **Both**: the Acutis portal and the Diocese portal keep editing them | No field becomes read only. The same record has two editors, so both portals must apply the same field rules on the server, and a save must not silently overwrite a newer change from the other portal (show "Last Updated By / At" on both forms) |
| 5 | Where user rights are edited | **Acutis only**, for all three portals | See the follow-ups below |
| 6 | Diocese Calendar (D4) and Alerts (P55) | Open; hidden until decided (part of the approved menus) | |
| 7 | Readings: one source (Acutis Liturgy Calendar vs Parish Daily Reading) | Open | The approved Parish menu shows both as tabs of one Readings page. Since 2026-12-07 Parish feature 58 is the Parish Calendar, which shows the Acutis readings as Liturgical Celebrations. Since 2026-12-16 Daily Reading 63 shows only the Mass readings of Catholic Content; the parish's own readings have no page |

**Follow-ups of decision 5 (rights only in Acutis).** The Acutis User Rights page already edits the Diocese portal per diocese and the Parish portal per parish (Portal, Diocese, Parish and Role selectors; `ParishAcutis.usp_UserRight_Manage`, script 068). Before the Diocese and Parish User Rights pages are removed:

1. **Parish defaults.** The Acutis page edits only the rights of one parish (`ParishId` required for portal 3). The defaults that apply to every parish (`Parish.ModuleRight` rows with `ParishId NULL`) are set today only by script 054. Add a "Default (every parish)" choice to the Acutis page, or keep the defaults script-only and say so. **Built 2026-11-30 (script 612):** the Parish select of the Acutis page offers "All Parishes", which saves the default row of a global role; unlike a pure default edit it also removes each parish's own value of the saved pages, so every parish follows the default (the Diocese select offers "All Dioceses" the same way, for every live diocese and the rights a new diocese gets).
2. **Local roles.** A diocese and a parish still create their own roles in Data Acquisition (User Role tab), and a new role has no right until one is granted. After the change, Acutis staff grant them. Check that the Acutis role list for the Diocese portal includes the diocese's own roles, as it already does for a parish's own roles.
3. **Remove the old editors.** Hide features 3 (Diocese) and 16 (Parish) in the menu (Level 1). Then remove the `UserRight` controllers, procedures and pages of the Diocese and Parish services (`Diocese.usp_UserRight_Manage`, `Parish.usp_UserRight_Manage`, their tests and notes). The lock-out guards that keep the Admin role on User Rights in those portals are then no longer needed.
4. **Tab rights in Acutis.** The `Kind 3` tab rights of decision 2 are granted in the Acutis User Rights tree, so that tree must show them under their page.

---

## 9. Findings to fix, found while preparing this document

| # | Finding | Where | Suggested fix |
|---|---|---|---|
| F1 | On the dev database, the 27 Parish rows that the seed keeps inactive (section 6.3) are physically missing: `Parish.ModuleFeature` has 79 rows, while scripts 054 and 096 would give 106 (27 inactive). No numbered script deletes them | dev `optionccom_parish` | Re-run 054 then 096 on dev, or decide to delete them with a numbered script and record the reserved ids in a comment, so the scripts and the database agree |
| F2 | Diocese auto-login is listed as Deferred, but the `/auto-login` page and `Authentication/ConsumeLoginTransfer` exist (built in Acutis phase 9) | `Doc/Migration/DiocesePortal/MAPPING.md` 0.6, `.claude/architecture/Diocese/backend.md` | Update both documents (done 2026-12-14; `Doc/Migration/ParishPortal/MAPPING.md` 0.12 had the same drift and was corrected too) |
| F3 | MAPPING gives the Pastor Transfer report's permission as feature 33, but the live menu uses 44 | `Doc/Migration/DiocesePortal/MAPPING.md` 6.2 | Correct the row |
| F4 | Parish Institute (38) waits on P23 "the diocese's own list of institutes", which the Diocese portal now has | `Doc/Migration/ParishPortal/MAPPING.md` 4.8 | Re-check the blocker (see 8.5 item 3) |
| F8 | The Acutis User Rights page cannot edit the Parish default rights (`ParishId NULL`); only script 054 writes them | `ParishAcutis.usp_UserRight_Manage` (script 068), Acutis `user-rights` page | Needed before decision 5 is carried out (8.5, follow-up 1). Built 2026-11-30: "All Parishes" (`usp_UserRight_Manage` version 5, script 612; see follow-up 1) |
| F5 | Acutis roles (`ParishAcutis.Role`) have no maintenance screen | Acutis Data Acquisition | Add an "Acutis Role" tab. Done: Role Details (2026-11-30) and the Acutis Role tab of Data Acquisition (2026-12-02) |
| F6 | Small UI gaps: the Diocese Parish list has no Vicariate filter although the API accepts one; the Acutis Diocese list does not offer the API's "closed" filter; Data Acquisition is the only list without export (Diocese and Acutis); Diocese Custom Report has no Seminarians type; column wording differs ("Mobile" vs "Mobile Number", "Manage By" vs "Managed By") | Diocese, Acutis apps | Fix with the Level 3 alignment |
| F7 | Name mismatches between menu, page title and route: Archive Users / Archived Users / `/archived-members`; Seminarian / Seminarians; `/anointing-sick` vs `/add-anointing`; `/funerals` vs `/add-funeral`; the Diocese pastor form's "Tags" tab holds notes | Parish, Diocese apps | Level 1 (titles) and Level 3 (routes) |

---

## Appendix A. Diocese portal: page details

Source: `Source/Frontend/diocese/src/modules/*` (pages, utils, services), `Doc/Migration/DiocesePortal/MAPPING.md` (row numbers below), `Doc/Migration/DiocesePortal/Inventory/*.md`, `.claude/phases/Diocese/PHASES.md`. All API paths are `/diocese/api/v1/{Controller}/{Action}`. Every server-bound grid uses the shared `DataTable`: when it has `exportFileName` its toolbar shows **Download CSV** and **Print** icons (whole filtered list, D19), plus a column menu; "Read/Write only" means the control is hidden for a Read Only role.

#### 1. Dashboard
| Item | Detail |
|---|---|
| Route | `/` |
| Status | Developed |
| Page type | Dashboard (read only cards) |
| Main columns | Widgets: Welcome banner; 13 count cards (Parishes, Clusters (the mission parish count until 2026-12-08), Vicariates, Pastors, Staff, Religious Men, Religious Women, Seminarians, Institutes, Ministry Bodies, Programs, Families, Members); Birthdays (next 30 days) and Jubilees This Year (25 / 40 / 50 years of ordination), both only when the role may see people; Bishop's Message (with Posted On); Latest Announcements |
| Search and filters | none |
| Actions | none |
| Form (main fields) | - |
| Sub-pages | none |
| API | `Dashboard/GetDashboard` |
| Legacy | Dashboard `/dashboard`; MAPPING 1.1 and 1.4 (Gospel 1.2 deferred, D4; Saint of the Day 1.3 is shown by the outside Catholic Content widget, the legacy saint view and procedure are not migrated) |
| Notes | Legacy "Upcoming Events" widget stays Blocked with the Diocese Calendar (4.11). Families and Members counts come from the Parish registers. Saint of the Day: a full-width card under the count cards with the Catholic Content daily widget (served by Catholic Content, not by our API), shown only in a build with the widget script and key (Development and Pilot today; see `.claude/architecture/Platform/frontend.md`). |

#### 3. Administration > User Rights
| Item | Detail |
|---|---|
| Route | `/user-rights` |
| Status | Developed |
| Page type | Single form: role picker + rights grid (tree flattened) |
| Main columns | Category, Main Menu, Sub-Menu, Access (radio Read/Write, Read Only, Deny) |
| Search and filters | Role dropdown (required; the diocese's own roles first, then the system roles marked read only); Category and Main Menu filters and the grid search (in the browser) |
| Actions | Save (Read/Write only, enabled once something changed), Cancel (asks "Discard Changes?" before dropping unsaved choices) |
| Form (main fields) | Role; one Access radio per menu row (group rows show the common access of their children and set the sub-pages under them; the User Rights row of the user's own role is locked; a system role, the Admin role among them, is read only as a whole) |
| Sub-pages | none |
| API | `UserRight/GetRightRoles`, `GetRights`, `SaveRights` |
| Legacy | User Rights `/user-rights`; MAPPING 5.1 (5.2 User Role dropped, D17) |
| Notes | Pairs with Data Acquisition > User Role (36), which creates the roles this page grants rights to; the two sit in different sections (Administration vs Settings). |

#### 40. Administration > Diocese Calendar
| Item | Detail |
|---|---|
| Route | `/diocese-calendar` |
| Status | Developed 2026-11-24: the read-only Month view of the Events (`modules/communication/events`, `DioceseCalendarPage`; `ChurchEvent/GetEventCalendar`, `GetEventOptions`, `GetEventById`, `GetBanner`, `GetFile`, allowed by a read right on Diocese Calendar or on Events); Category filter and the Diocese / Parish source chips (also the colour legend), "No Events This Month" for an empty month, the day dialog with time and category; an occurrence opens the event's view page, whose Back returns to the calendar with the month, category and sources that were shown. The Google Calendar embed below stays postponed (D4). Coming Soon (placeholder) until then |
| Page type | (legacy) Embedded Google Calendar iframe, read only |
| Main columns | (legacy) none: an `<Iframe>` (100% x 750 px) of the diocese's Google Calendar public URL; "No data available" when empty |
| Search and filters | (legacy) none |
| Actions | (legacy) none |
| Form (main fields) | - (the Calendar Id and URL are entered on General Settings, 35) |
| Sub-pages | none |
| API | none (legacy `Settings/GetSettingsbyIdAsync`) |
| Legacy | `/diocese-google-calendar`; MAPPING 4.11 (Blocked); Inventory C section 17 |
| Notes | Google Calendar integration deferred (D4; PHASES.md "later": integrations, no folder until the owner asks). In legacy, feature 40 had **no ModuleRights rows**, so it never appeared in any menu. Its only data (Google Calendar Id / Url) is already saved and shown on General Settings, which also had a preview modal in legacy. |

#### 5. Administration > Communication > Announcements
| Item | Detail |
|---|---|
| Route | `/announcements` |
| Status | Developed |
| Page type | List + Add/Edit form + View modal |
| Main columns | Post To, Announcement Title, Date From, Date To |
| Search and filters | Search "Search by title..."; Previous Announcements switch with a date range and Filter button (Read/Write only) |
| Actions | Add Announcement; row View (modal "Announcement Details"; also row click), Edit, Delete (author only, enforced on server); CSV / Print |
| Form (main fields) | Announcement Details: Announcement Title, Post To (multi-select of audiences), Date From, Date To, Announcement (rich-text editor since 2026-12-11, up to 20,000 characters of HTML) |
| Sub-pages | `/add-announcement`, `/edit-announcement` |
| API | `Announcement/GetAnnouncements`, `GetAnnouncement`, `GetAnnouncementOptions`, `SaveAnnouncement`, `UpdateAnnouncement`, `DeleteAnnouncement` |
| Legacy | `announcement`, `add-announcement`, `edit-announcement/:id`; MAPPING 5.3 |
| Notes | Legacy rich text dropped (plain text). Latest ones also appear on the Dashboard card. |

#### 6. Administration > Communication > Bishop's Message
| Item | Detail |
|---|---|
| Route | `/bishop-message` |
| Status | Developed |
| Page type | Single form (one record per diocese) |
| Main columns | - |
| Search and filters | none |
| Actions | Save (Read/Write only), Cancel (restores saved text) |
| Form (main fields) | Message To The Diocese: Message (rich text, sanitised by the API, 20000 chars) |
| Sub-pages | none |
| API | `BishopMessage/GetMessage`, `SaveMessage` |
| Legacy | `bishop-message` ("Message from the Bishop"); MAPPING 5.4 |
| Notes | One-field page; shown again on the Dashboard card. Rich text here, as the Announcements text is since 2026-12-11. Parish portal equivalent is "Pastor Message" (plain text). |

#### 8. Church Profile > Diocese
| Item | Detail |
|---|---|
| Route | `/diocese` |
| Status | Developed |
| Page type | Single form (edit own diocese only; page title "Diocese Details") |
| Main columns | - |
| Search and filters | none |
| Actions | Save, Cancel (to Dashboard) |
| Form (main fields) | Basic Information: Id, Diocese Name, Motto, Bishop, Bishop's Secretary, Vicar General, Administrator, Start Date, Establishment Date; Address Details: Address, City, Country, State, Zip Code, Email, Mobile Number, Phone (Landline), Fax, Website; History And Notes (tabs History / Notes) |
| Sub-pages | none |
| API | `Diocese/GetDiocese`, `GetDioceseOptions`, `UpdateDiocese` |
| Legacy | Diocese Details `/diocese-details`; MAPPING 2.1 |
| Notes | The diocese logo/signature are on General Settings (35), not here. Tab order "History / Notes" here vs "Notes / History" on Mission Parish. |

#### 9. Church Profile > Vicariate
| Item | Detail |
|---|---|
| Route | `/vicariates` |
| Status | Developed |
| Page type | List + Add/Edit form + Import wizard (page title "Vicariate Details") |
| Main columns | Id, Name, Vicar General, Establishment Date, Email |
| Search and filters | Search "Search by name or id..." |
| Actions | Import, Add Vicariate (Read/Write only); row Edit (also row click), Delete (refused while parishes use it); CSV / Print |
| Form (main fields) | Basic Information: Id, Name, Vicar General (optional), Start Date, Establishment Date; Contact Details: Mobile Number, Phone (Landline), Email (the phones shown in the mask when a record loads); Notes: Notes; Parish Details grid (edit only: Parish Name, Parish Id, Pastor Name, City; row opens the parish; Read/Write: "Add Parish To The Vicariate" opens a dialog of the diocese's parishes that have no vicariate yet (Parish Name, Parish Id, Pastor Name, City) to tick and Save; a parish already in another vicariate stays there) |
| Sub-pages | `/add-vicariate`, `/edit-vicariate`, `/import-vicariate` (Download Template, upload, validate result grid, Back / Next / Save / Cancel) |
| API | `Vicariate/GetVicariates`, `GetVicariate`, `GetVicariateOptions`, `GetVicariateParishOptions`, `SaveVicariate`, `UpdateVicariate`, `AddParishesToVicariate`, `DeleteVicariate`; `Parish/GetParishes?vicariateId=`; `VicariateImport/GetVicariateTemplate`, `ValidateVicariateImport`, `CommitVicariateImport` |
| Legacy | `/vicariate-details`, `/add-vicariate-profile`, `/import-vicariate`; MAPPING 2.4, 2.5, 2.6, 2.7 |
| Notes | Menu title singular, route plural. |

#### 10. Church Profile > Parish
| Item | Detail |
|---|---|
| Route | `/parishes` |
| Status | Developed |
| Page type | List + Add/Edit form + read-only profile + Import wizard (page title "Parish Details") |
| Main columns | Id, Name, Patron, Vicariate Name, Establishment Date, Parish Priest, Address, City, State, Zip Code, Mobile Number (every column but Mobile Number sortable) |
| Search and filters | Search "Search by name or id..." (no vicariate filter in the UI although the API accepts `vicariateId`) |
| Actions | Import, Add Parish (Read/Write only); row View (also row click -> Parish Profile), Edit, Delete (refused while it has mission parishes or, since 2026-12-08, while it is in a cluster); CSV / Print |
| Form (main fields) | Basic Information: Id, Name, Patron, Vicariate Name, Start Date, Establishment Date, Parish Priest, Pastors, Associate Pastors, Assistant Pastors (these four on add only; one parish priest, any number of pastors, script 614); Contact Details: Address, City, Country, State, Zip Code, Mobile Number, Phone (Landline), Email, Website; User Account (add only; an edit neither shows nor sends it, 2026-11-26): First Name, Last Name, Gender, Email, Password, Confirm Password; History And Landmark (tabs History / Landmark / Notes); the Mission Parish Details grid was removed on 2026-12-08 (a parish joins a cluster on the Cluster form) |
| Sub-pages | `/parish-profile`, `/add-parish`, `/edit-parish`, `/import-parish` |
| API | `Parish/GetParishes`, `GetParish`, `GetParishOptions`, `SaveParish`, `UpdateParish`, `DeleteParish`; `ParishImport/GetParishTemplate`, `ValidateParishImport`, `CommitParishImport` |
| Legacy | `/parish-details`, `/add-parish-details`, `/edit-parish-details/:id`, `/parish-profile/:id`, `/import-parish`; MAPPING 2.8, 2.9, 2.10, 2.11 |
| Notes | Page title "Parish Details" is the same text as the report menu item 32 "Parish Details" (Directory). Parish administrator login is created with the parish (import adds 4 admin columns, D12). |

#### 11. Church Profile > Cluster
| Item | Detail |
|---|---|
| Route | `/clusters` (2026-12-08; was `/mission-parishes`, the mission parish list, removed) |
| Status | Developed (scripts 848 to 855 applied to the development database 2026-12-08, not to Pilot, Staging or Live; the Parish Priest field needs script 857, applied to the development database 2026-12-08, not to Pilot, Staging or Live) |
| Page type | List + Add/Edit form (page title "Cluster Details") |
| Main columns | Id, Name, Main Parish, Parishes, Number Of Parishes, Parish Priest |
| Search and filters | Search (Id, name or a parish of the cluster); Parish dropdown (searchable, clearable, applied at once) |
| Actions | Add Cluster (Read/Write only); row Edit, Delete (confirm dialog "Delete Cluster"; refused while clergy other than the cluster's parish priest serve the cluster; the delete releases the parish priest); CSV / Print |
| Form (main fields) | Cluster Information: Id (when codes are typed; add only), Name, Parishes (two or more; only parishes without a parish priest, plus those of the cluster being edited; a parish of another cluster cannot be chosen), Main Parish (one of the parishes; locked while clergy other than the cluster's parish priest serve the cluster), Parish Priest (2026-12-08, script 857: the pastors who serve no parish plus the cluster's own; the pastor chosen becomes the parish priest of the main parish and can sign in to the Parish portal and open the Cluster Dashboard; empty on the development data, which has no free pastor); Notes; Cluster Clergy (edit only, read only: other clergy are assigned on Pastor Transfer with the type Cluster Parish) |
| Sub-pages | `/add-cluster`, `/edit-cluster` |
| API | `Cluster/GetClusters`, `GetCluster`, `GetClusterOptions`, `SaveCluster`, `UpdateCluster`, `DeleteCluster` |
| Legacy | none (the legacy `/sub-parish-details` mission parish pages, MAPPING 2.12, 2.13, are no longer in the Diocese portal) |
| Notes | The Parish portal shows the cluster of its parish read only on `/parish` (row 33 of the Parish menu). Mission parishes stay a Parish portal record (row 34). |

#### 12. Church Profile > Institutes
| Item | Detail |
|---|---|
| Route | `/institutes` |
| Status | Developed |
| Page type | List + Add/Edit form (page title "Institute Details") |
| Main columns | Institute Id, Institute Name, Manage By, Status |
| Search and filters | Search "Search by name or id..." |
| Actions | Add Institute (Read/Write only); row Edit (also row click), Delete; CSV / Print |
| Form (main fields) | Institute Information: Institute Id, Institute Name, Manage By, Status |
| Sub-pages | `/add-institute`, `/edit-institute` |
| API | `Institute/GetInstitutes`, `GetInstitute`, `SaveInstitute`, `UpdateInstitute`, `DeleteInstitute` |
| Legacy | `/institute` + modal; MAPPING 4.8 (listed under Ministries in MAPPING, under Church Profile in the menu) |
| Notes | 4-field form on a full page (legacy was a modal). Column "Manage By" vs "Managed By" in the Institute Report (37). |

#### 14. Church Profile > Members > Pastors Details
| Item | Detail |
|---|---|
| Route | `/priests` |
| Status | Developed |
| Page type | List + Add/Edit form with tabs (list title "Pastors Details", form title "Pastor Details") |
| Main columns | First Name, Last Name, Current Parish, Role ("Parish Priest" for the parish priest), Designation, Email, Mobile Number |
| Search and filters | Search "Search by name or email..." |
| Actions | Add Pastor (Read/Write only); row Edit (also row click), Delete (disabled when the pastor is referred); CSV / Print |
| Form (main fields) | Basic Information: Photo, Prefix, First Name, Middle Name, Last Name, Date Of Birth, Blood Group, Role, Name Of Parish, Parish Priest (add only, a Pastor with a parish; on by default), Designation (Name Of Mission Parish removed on 2026-12-08), Consecrators, Mobile Number, Email; Signature; Contact Details: Address, City, Country, State, Zip Code, Same As Physical Address + Mailing fields; Access And Security: Allow Sign-In Access, User Name, Password, Confirm Password, Locked Out Of Account, Account Is Active; More Details tabs: Sacraments (Baptism, Holy Eucharist, Confirmation, Holy Orders, Anointing Of The Sick), Education (Add Education grid), Formation (Add Formation grid), History (edit only: Parish, Cluster (since 2026-12-08), Date From, Date To, Assignments, Experience), Tags |
| Sub-pages | `/add-priest`, `/edit-priest` |
| API | `Priest/GetPriests`, `GetPriest`, `GetPriestOptions`, `SavePriest`, `UpdatePriest`, `DeletePriest`, `GetPriestPhoto`, `SavePriestPhoto`, `DeletePriestPhoto`, `GetPriestSignature`, `SavePriestSignature`, `DeletePriestSignature` |
| Legacy | `/priests`, `/add-priests[/:id]`; MAPPING 3.1, 3.2 |
| Notes | Menu "Pastors Details" vs form "Pastor Details" vs Parish portal "Our Pastors"/"Ordained Priests". The tab labelled "Tags" holds the notes field (key `notes`). The History tab overlaps the Pastor Transfer report (44). |

#### 15. Church Profile > Members > Religious Orders Men (was Religious Men)
| Item | Detail |
|---|---|
| Route | `/religious-men` |
| Status | Developed |
| Page type | List + Add/Edit form (shared `religious-people` module, kind from path) |
| Main columns | Name, Designation, Parish (parish / mission parish; the parish only since 2026-12-08), Email, Mobile Number, Sign-In |
| Search and filters | Search "Search by last name, first name or email" |
| Actions | Add Religious Man (Read/Write only); row Edit (View for Read Only), Delete; CSV / Print |
| Form (main fields) | Basic Information: Prefix, First Name, Middle Name, Last Name, Date Of Birth, Blood Group, Name Of Parish, Designation (Name Of Mission Parish removed on 2026-12-08), Consecrators, Mobile Number, Email; Photo; Physical Address; Mailing Address (Same As Physical Address); Sacraments; Education (grid); Formation (grid); Notes; Access And Security: Allow Sign-In Access, Sign-In Email, Password, Confirm Password, Account Active, Locked Out Of Account |
| Sub-pages | `/add-religious-man`, `/edit-religious-man` |
| API | `ReligiousMen/GetPeople`, `GetPerson`, `GetPersonOptions`, `SavePerson`, `UpdatePerson`, `DeletePerson`, `GetPhoto`, `UploadPhoto`, `RemovePhoto` (DPCommon shared service) |
| Legacy | `/religious-brothers-details` + add/edit; MAPPING 3.3 |
| Notes | Same page/columns as 16 and 43; module identical to the Parish app's (only `religiousPortal.ts` differs). Legacy "promote to pastor" not offered. Since 2026-12-11 (script 898, owner request "rename it in the Diocese menu and reports too") the menu item and the list page title are "Religious Orders Men", as in the Parish portal (Id 36); the form title ("Religious Man Details"), the Add Religious Man button, the route and the API stay. |

#### 16. Church Profile > Members > Religious Orders Women (was Religious Women)
| Item | Detail |
|---|---|
| Route | `/religious-women` |
| Status | Developed |
| Page type | List + Add/Edit form (same module as 15) |
| Main columns | Name, Designation, Parish, Email, Mobile Number, Sign-In |
| Search and filters | Search "Search by last name, first name or email" |
| Actions | Add Religious Woman; row Edit / View, Delete; CSV / Print |
| Form (main fields) | as 15 |
| Sub-pages | `/add-religious-woman`, `/edit-religious-woman` |
| API | `ReligiousWomen/*` (same 9 actions as 15) |
| Legacy | `/religious-sisters-details`; MAPPING 3.4 |
| Notes | Identical screen to 15 with another controller. Since 2026-12-11 (script 898) the menu item and the list page title are "Religious Orders Women" (Parish Id 37 alike); the form title ("Religious Woman Details"), the route and the API stay. |

#### 43. Church Profile > Members > Seminarians
| Item | Detail |
|---|---|
| Route | `/seminarians` |
| Status | Developed |
| Page type | List + Add/Edit form (same module as 15) |
| Main columns | Name, Designation, Parish, Email, Mobile Number, Sign-In |
| Search and filters | Search "Search by last name, first name or email" |
| Actions | Add Seminarian; row Edit / View, Delete; CSV / Print |
| Form (main fields) | as 15 (a seminarian may have no parish) |
| Sub-pages | `/add-seminarian`, `/edit-seminarian` |
| API | `Seminarians/*` (same 9 actions) |
| Legacy | `/view-semenarian-details` (no menu; broken in legacy: saved seminarians never listed); MAPPING 3.5 |
| Notes | New menu item (43) not in the legacy menu. Not offered as a Custom Report type (Pastor, Staff, Religious Orders Men, Religious Orders Women only; the last two were Religious Men, Religious Women until script 899, 2026-12-11). Parish portal shows "Seminarian" as a top item, not in a group. |

#### 17. Church Profile > Members > Staff Details
| Item | Detail |
|---|---|
| Route | `/staff` |
| Status | Developed |
| Page type | List + Add/Edit form + Import wizard (page title "Staff Details") |
| Main columns | Id, First Name, Last Name, Mobile Number, Email, Role (with an "Administrator" badge on the diocese administrator), Status |
| Rows | The staff directory (2026-11-26, script 493): every diocese-portal account of the diocese, the administrator and the staff, with or without a staff record (no Id then) |
| Search and filters | Search "Search by name, id or email..." (also matches the role name) |
| Actions | Import, Add Staff (Read/Write only); row Edit (also row click), Delete, only on a staff record that is not the administrator (the administrator is managed from User Rights); CSV / Print |
| Form (main fields) | Basic Information: Id, Prefix, First Name, Middle Name, Last Name, Date Of Birth, Blood Group, Parish (Mission Parish removed on 2026-12-08), Roles, Primary Role, Mobile Number, Email, photo; Contact Details: Address, City, Country, State, Zip Code, Same As Physical Address + Mailing fields; Access And Security: User Name, Password, Confirm Password, Locked Out Of Account, Account Is Active; Notes |
| Sub-pages | `/add-staff`, `/edit-staff`, `/import-staff` (Download Template, validate, Save with one default password, D14) |
| API | `Staff/GetStaffMembers`, `GetStaff`, `GetStaffOptions`, `SaveStaff`, `UpdateStaff`, `DeleteStaff`, `GetStaffPhoto`, `SaveStaffPhoto`, `DeleteStaffPhoto`; `StaffImport/GetStaffTemplate`, `ValidateStaffImport`, `CommitStaffImport` |
| Legacy | `/staff`, `/add-staff[/:id]`, `/import-user`; MAPPING 3.7, 3.8, 3.9 |
| Notes | Parish portal calls it "Staff". |

#### 33. Church Profile > Members > Transfer
| Item | Detail |
|---|---|
| Route | `/pastor-transfer` |
| Status | Developed |
| Page type | Editable grid (bulk transfer; page title "Pastor Transfer") |
| Main columns | First Name, Last Name, Current Parish, Current Role ("Parish Priest" for the parish priest), Years In Post, Transfer To (parish or cluster select per row, as the Type filter says; a cluster posts the person to its main parish), Role (select per row: Parish Priest, Pastor, Associate Pastor, Assistant Pastor; one parish priest per parish) |
| Search and filters | Search "Search by first or last name..."; Type dropdown (Parish / Cluster Parish, default Parish; since 2026-12-08, script 857, it replaced the Parish dropdown and the per-row Type column: Parish lists the people not posted to a cluster and offers parishes, Cluster Parish lists the people posted to a cluster and offers clusters); "N Selected" counter |
| Actions | Transfer (confirm dialog "Transfer Pastors"; all or nothing; Read/Write only); CSV / Print |
| Form (main fields) | per row: Transfer To, Role |
| Sub-pages | none |
| API | `PastorTransfer/GetTransferPastors`, `GetTransferParishes`, `GetTransferClusters`, `TransferPastors` |
| Legacy | `/pastor-transfer`; MAPPING 3.6 |
| Notes | Menu title "Transfer" vs page title "Pastor Transfer" vs report 44 "Pastor Transfer". It acts on pastors only, yet sits under "Members" beside religious and staff. |

#### 19. Ministries > Council
| Item | Detail |
|---|---|
| Route | `/councils` |
| Status | Developed |
| Page type | List + Add/Edit form with tabs (shared ministry module, kind from path; title "Council Details") |
| Main columns | Name, Establishment Date, Director, Members, Status |
| Search and filters | Search "Search by name..." |
| Actions | Add Council (Read/Write only); row Edit (also row click), Delete; CSV / Print |
| Form (main fields) | Basic Information: Council Name, Establishment Date, Status; Vision, Mission And Description: Vision, Mission, Description; More Details tabs: Members (Add Member dialog: Member, Role, Date Of Joining, Status, Date Of Exit; grid Member, Role, Date Of Joining, Date Of Exit, Status), Activities (edit only), Minutes Of Meeting (edit only) |
| Sub-pages | `/add-council`, `/edit-council`, `/add-activity`, `/edit-activity`, `/add-meeting`, `/edit-meeting`, `/view-meeting` (Print, attachments Download) |
| API | `Council/GetCouncils`, `GetCouncil`, `GetCouncilOptions`, `SaveCouncil`, `UpdateCouncil`, `DeleteCouncil`; `CouncilActivity/*` (Get/Save/Update/Delete Activity, GetActivityOptions); `CouncilMeeting/*` (Get/Save/Update/Delete Meeting, GetMeetingOptions, Get/Save/Delete MeetingAttachment) |
| Legacy | `/council`, `/add-council-members[/:id]`; MAPPING 4.1, 4.6, 4.7 |
| Notes | Same list and form page as 20, 21, 22 (`MINISTRY_KINDS`, one `Diocese.Ministry` table, D15). Activity form: Title, Date, Start Time, Status, Sponsored By, Headed By, Men, Women, Children, Expenses, Objective, Results Achieved. Meeting form: Meeting Name, Venue, Attendees, Start/End Date and Time, Agenda, Proceedings, Remarks, Action Items, Attachments. Singular menu title ("Council") vs plural siblings. |

#### 20. Ministries > Commissions
| Item | Detail |
|---|---|
| Route | `/commissions` |
| Status | Developed |
| Page type | List + Add/Edit form with tabs (same module as 19; title "Commission Details") |
| Main columns | Name, Establishment Date, Director, Members, Status |
| Search and filters | Search "Search by name..." |
| Actions | Add Commission; row Edit, Delete; CSV / Print |
| Form (main fields) | as 19 (Commission Name ...) |
| Sub-pages | `/add-commission`, `/edit-commission` + activity/meeting routes |
| API | `Commission/*` (6 actions), `CommissionActivity/*`, `CommissionMeeting/*` |
| Legacy | Commissions list/add/edit; MAPPING 4.2 |
| Notes | Identical screen to 19 with another controller. Parish portal has Commissions disabled (seed 054, flag 0). |

#### 21. Ministries > Associations
| Item | Detail |
|---|---|
| Route | `/associations` |
| Status | Developed |
| Page type | List + Add/Edit form with tabs (same module; title "Association Details") |
| Main columns | Name, Establishment Date, Director, Members, Status |
| Search and filters | Search "Search by name..." |
| Actions | Add Association; row Edit, Delete; CSV / Print |
| Form (main fields) | as 19 plus Allow Priests And Nuns As Members, Allow Staff As Members; extra tab Process (edit only: Add Association Process; grid Title, Description, Status, Created On; row Edit, Activate / Deactivate, Delete) |
| Sub-pages | `/add-association`, `/edit-association` + activity/meeting routes |
| API | `Association/*` (6 actions), `AssociationProcess/GetAssociationProcesses`, `SaveAssociationProcess`, `UpdateAssociationProcess`, `ActivateAssociationProcess`, `DeactivateAssociationProcess`, `DeleteAssociationProcess`; `AssociationActivity/*`, `AssociationMeeting/*` |
| Legacy | `groups-association` + `/association-tracking/:id` (orphan); MAPPING 4.4, 4.5 |
| Notes | Only kind with extra settings and the Process tab. Also listed in the Directory report's Associations tab (32). |

#### 22. Ministries > Communities
| Item | Detail |
|---|---|
| Route | `/communities` |
| Status | Developed |
| Page type | List + Add/Edit form with tabs (same module; title "Community Details") |
| Main columns | Name, Establishment Date, Director, Members, Status |
| Search and filters | Search "Search by name..." |
| Actions | Add Community; row Edit, Delete; CSV / Print |
| Form (main fields) | as 19 |
| Sub-pages | `/add-community`, `/edit-community` + activity/meeting routes |
| API | `Community/*` (6 actions), `CommunityActivity/*`, `CommunityMeeting/*` |
| Legacy | Communities list/add/edit; MAPPING 4.3 (legacy: "a functional copy of Commissions") |
| Notes | Identical screen to 19/20; also the Directory report's Communities tab (32). |

#### 39. Ministries > Groups
| Item | Detail |
|---|---|
| Route | `/ministry-groups` |
| Status | Developed |
| Page type | Read-only list + detail page with tabs (title "Ministry Groups") |
| Main columns | Group, Type, Establishment Date, Members, Activities, Status |
| Search and filters | Search "Search by name..." |
| Actions | row View Details (also row click), Edit (leaders only, opens `/edit-council` etc.); CSV / Print; no Add |
| Form (main fields) | Detail: Type, Establishment Date, Vision, Mission, Description; tabs Members (Member, Role, Date Of Joining, Date Of Exit, Status), Activities (Title, Date And Time, Headed By, Sponsored By, Expenses, Status), Minutes Of Meeting (Meeting, Start, End); Back, Edit |
| Sub-pages | `/view-ministry-group` |
| API | `MinistryGroup/GetMyGroups`, `GetGroup`, `GetGroupMembers`, `GetGroupActivities`, `GetGroupMeetings` |
| Legacy | `/minitries-groups`, `View-Ministries-Group-Details`; MAPPING 4.10 |
| Notes | Shows only the bodies the **signed-in user** is an active member of: a personal read-only view over 19-22. Legacy item had no rights rows, so it never showed. Parish portal shows the same feature as cards. |

#### 41. Ministries > Programs
| Item | Detail |
|---|---|
| Route | `/programs` |
| Status | Developed |
| Page type | List + Add/Edit form (title "Program Details") |
| Main columns | Program, Establishment Date, Status |
| Search and filters | Search "Search by name..." |
| Actions | Add Program (Read/Write only); row Edit (also row click), Delete; CSV / Print |
| Form (main fields) | Basic Information: Program Name, Establishment Date, Status; Vision, Mission And Description: Vision, Mission, Description; Activities grid (edit only; no meetings) |
| Sub-pages | `/add-program`, `/edit-program`, `/add-activity`, `/edit-activity` |
| API | `Program/GetPrograms`, `GetProgram`, `SaveProgram`, `UpdateProgram`, `DeleteProgram`; `ProgramActivity/*` |
| Legacy | `view-program-details`; MAPPING 4.9 |
| Notes | Same shape as the ministry bodies minus members and meetings (lives in `modules/ministries/ministries`). |

#### 25. Reports > Sacramental Reports > Baptism
| Item | Detail |
|---|---|
| Route | `/reports/baptism` |
| Status | Coming Soon (placeholder) |
| Page type | (legacy) Report: filters + grid + export (Excel, PDF, Print) |
| Main columns | (legacy) Baptism Name, Date of Birth, Member, Family Name, Baptism Date, Place of Baptism, Parish Name, Pastor Name |
| Search and filters | (legacy) Parish, User Role, Date Range (last 6 months), Filter; client-side search |
| Actions | (legacy) Export to Excel, Export to Pdf, Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | none yet (legacy `Report/GetBaptismReport`) |
| Legacy | `baptism` "Baptism Report"; MAPPING 6.1 |
| Notes | Phase 10 Blocked: needs the Parish service's sacrament registers (Parish phase 5, open question Q10 where they live). Legacy report was anonymous and trusted the client DioceseId; the User Role filter listed only custom diocese roles. |

#### 26. Reports > Sacramental Reports > Holy Eucharist
| Item | Detail |
|---|---|
| Route | `/reports/eucharist` |
| Status | Coming Soon (placeholder) |
| Page type | (legacy) Report: filters + grid + export |
| Main columns | (legacy) Member, Date of Birth, Date of Holy Eucharist, Place of Holy Eucharist, Parish Name, Pastor Name |
| Search and filters | (legacy) Parish, User Role, Date Range |
| Actions | (legacy) Export to Excel, Export to Pdf, Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | none yet (legacy `Report/GetHolyCommunionReport`) |
| Legacy | `eucharist`; MAPPING 6.1 |
| Notes | As 25 (phase 10, Blocked on Parish phase 5). |

#### 27. Reports > Sacramental Reports > Confirmation
| Item | Detail |
|---|---|
| Route | `/reports/confirmation` |
| Status | Coming Soon (placeholder) |
| Page type | (legacy) Report: filters + grid + export |
| Main columns | (legacy) Member, Date of Confirmation, Parish Name, Pastor Name, Father Name, Mother Name |
| Search and filters | (legacy) Parish, User Role, Date Range (mandatory) |
| Actions | (legacy) Export to Excel, Export to Pdf, Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | none yet (legacy `Report/GetConfirmationReport`) |
| Legacy | `confirmation`; MAPPING 6.1 |
| Notes | As 25. |

#### 28. Reports > Sacramental Reports > Matrimony
| Item | Detail |
|---|---|
| Route | `/reports/matrimony` |
| Status | Coming Soon (placeholder) |
| Page type | (legacy) Report: filters + grid + export |
| Main columns | (legacy) Bridegroom Name, Bride Name, Marriage Date, Bridegroom Father/Mother, Bride Father/Mother, Witness, Parish Name, City |
| Search and filters | (legacy) Parish, User Role, Date Range |
| Actions | (legacy) Export to Excel, Export to Pdf, Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | none yet (legacy `Report/GetMarriageReport`) |
| Legacy | `marriage`; MAPPING 6.1 |
| Notes | As 25. |

#### 29. Reports > Sacramental Reports > Anointing Of The Sick
| Item | Detail |
|---|---|
| Route | `/reports/anointing` |
| Status | Coming Soon (placeholder) |
| Page type | (legacy) Report: filters + grid + export |
| Main columns | (legacy) Family Name, Member, Role, Date of Anointing Sick, Parish Name, Pastor Name, Place (city) |
| Search and filters | (legacy) Parish, User Role, Date Range |
| Actions | (legacy) Export to Excel, Export to Pdf, Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | none yet (legacy `Report/GetAnointingoftheSickDetails`) |
| Legacy | `anointingofthe-sick`; MAPPING 6.1 |
| Notes | As 25. Legacy defect: the Role filter/column used the pastor's role, not the member's. The Parish portal has no Anointing report (only the register). |

#### 30. Reports > Sacramental Reports > Bereavement And Funeral
| Item | Detail |
|---|---|
| Route | `/reports/funerals` |
| Status | Coming Soon (placeholder) |
| Page type | (legacy) Report: filters + grid + export |
| Main columns | (legacy) Member, Role, Date of Death, Parish Name, Pastor Name, Place of Death, Place of Funeral |
| Search and filters | (legacy) Parish, User Role, Date Range (required) |
| Actions | (legacy) Export to Excel, Export to Pdf, Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | none yet (legacy `Report/GetBereavementAndFuneralDetails`) |
| Legacy | `bereavement-funerals`; MAPPING 6.1 |
| Notes | As 25 (same pastor-role defect as 29). |

#### 42. Reports > General Reports > Custom Report
| Item | Detail |
|---|---|
| Route | `/reports/custom` |
| Status | Developed |
| Page type | List + builder form + viewer |
| Main columns | List: Code, Report Name, Report Type, Report Description. Viewer: the columns chosen in the report (dynamic) |
| Search and filters | List: "Search by name or code..."; viewer: "Search by first or last name..." |
| Actions | Add Custom Report (Read/Write only); row View (also row click), Edit, Delete; CSV / Print. Builder: Preview, Save, Cancel. Viewer: Back, Edit, Print, CSV |
| Form (main fields) | Report Details: Report Type (Pastor, Staff, Religious Orders Men, Religious Orders Women (Religious Men, Religious Women until script 899, 2026-12-11); fixed after save), Report Name, Report Description; Columns (picker grouped by category, in chosen order); Preview grid |
| Sub-pages | `/add-custom-report`, `/edit-custom-report`, `/view-custom-report` |
| API | `CustomReport/GetCustomReports`, `GetCustomReport`, `GetCustomReportColumns`, `RunCustomReport`, `SaveCustomReport`, `UpdateCustomReport`, `DeleteCustomReport` |
| Legacy | `Custom-Report-Details` list / builder / viewer; MAPPING 6.5 |
| Notes | No Seminarians type. Parish portal: "Custom Reports" at `/custom-reports` (plural, different route pattern). |

#### 32. Reports > General Reports > Parish Details
| Item | Detail |
|---|---|
| Route | `/reports/directory` |
| Status | Developed |
| Page type | Report: 4 tabs of read-only grids + export (Directory; page title "Parish Details") |
| Main columns | Parishes: Name, Code, City, State, Phone, Email, Vicariate, Pastors. Associations: Name, Office Bearers, Active Members. Communities: Name, President, Active Members |
| Search and filters | Tabs Parishes / Associations / Communities (the Mission Parishes tab was removed on 2026-12-08); per-tab search (by parish / association / community name) |
| Actions | Print (page); per tab CSV / Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | `Report/GetDirectoryParishes`, `GetDirectoryAssociations`, `GetDirectoryCommunities` |
| Legacy | `directory` (RDLC PDF in a public folder); MAPPING 6.3 |
| Notes | Menu and page title "Parish Details" duplicate the Parish list page title (10) although the content is the whole directory. Each tab is close to the CSV export of lists 10, 11, 21, 22 (extra: pastor names, office bearers). Legacy parish logo and base communities have no new home. |

#### 37. Reports > General Reports > Institute Report
| Item | Detail |
|---|---|
| Route | `/reports/institutes` |
| Status | Developed |
| Page type | Report: 3 tabs of read-only grids + export |
| Main columns | Institutes: Institute Name, Code, Managed By, Status, Members. Members: Name, Role, Institute, Parish, Mobile, Email. Institutions: Institution Name, Code, Parish, City, Managed By Parish, Mobile, Members |
| Search and filters | Tabs Institutes / Members / Institutions; per-tab search; Members tab Institute dropdown (first 100 institutes) |
| Actions | Print (page); per tab CSV / Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | `Report/GetInstituteReport`, `GetInstituteMemberReport`, `GetInstitutionReport` |
| Legacy | `institute-report` (RDLC PDF); MAPPING 6.4 |
| Notes | Institutes tab repeats the Institutes list (12) plus a member count. Institutions are parish-level data (Parish portal "Institutions"); members of an institution are counted only. |

#### 44. Reports > General Reports > Pastor Transfer
| Item | Detail |
|---|---|
| Route | `/reports/pastor-transfer` |
| Status | Developed |
| Page type | Report: filters + grid + export (title "Pastor Transfer Report") |
| Main columns | Pastor, Role ("Parish Priest" for a posting as parish priest), Parish, Date From, Date To ("Present" when open) |
| Search and filters | Parish dropdown ("All Parishes"), Date range (default last 12 months), Filter, Reset; no search box |
| Actions | Print (page); CSV / Print |
| Form (main fields) | - |
| Sub-pages | none |
| API | `Report/GetPastorTransferReport`, `GetPastorTransferReportOptions` |
| Legacy | `/priesttransfer` (no menu in legacy); MAPPING 6.2 |
| Notes | New menu item 44 (legacy had none; MAPPING 6.2 still names permission 33). Legacy dropped open-ended postings; fixed. Same data as the History tab of the pastor form (14) and as the outcome of Transfer (33). |

#### 35. Settings > General Settings
| Item | Detail |
|---|---|
| Route | `/settings` |
| Status | Developed |
| Page type | Single form in its own card ("Id Format And Google Calendar", Save and Cancel in its footer) + Time Zone and image cards |
| Main columns | Banner Images card (thumbnails with Delete) |
| Search and filters | none |
| Actions | Save, Cancel (Read/Write only); Upload and Remove (with confirmation) on the Diocese Logo card, Upload N Images (banners; more than the free places is refused before the upload), Delete Banner Image; switching the Id Format away from the saved one asks first |
| Form (main fields) | Prefix Settings: Id Format (automatic / manual), Deanery Id Prefix, Parish Id Prefix, Cluster Id Prefix, Staff Id Prefix (letters, digits and hyphens, at most 15, required for the automatic format); Google Calendar: Google Calendar Id (no spaces), Google Calendar Url (https); Diocese Time Zone; Diocese Logo; Banner Images (max 10, 2 MB, 1800 x 600 recommended) |
| Sub-pages | none |
| API | `DioceseSetting/GetSetting`, `SaveSetting`, `GetBanner`, `SaveBanner`, `DeleteBanner`, `GetLogo`, `SaveLogo`, `DeleteLogo`, `GetTimeZone`, `SaveTimeZone` |
| Legacy | `/Settings`; MAPPING 2.2, 2.3 (logo and signature were unreachable in legacy) |
| Notes | Google Calendar fields are saved but inert (D4); they were meant for the Diocese Calendar (40), which since 2026-11-24 shows the Events Month view and does not read them. Since 2026-12-21 the logo and the banners are used outside this page, for every signed-in user (`DioceseBranding/GetBranding`, `GetBanner`, no menu right): the logo in the header organization chip, on every report print and on the printed meeting minutes; the banners as a carousel under the Dashboard title. The Digital Signature card is hidden since 2026-12-22 (owner decision): nothing used it; the API actions `GetSignature`, `SaveSignature`, `DeleteSignature` and any stored file stay until a diocese-issued letter or certificate needs it. Parish portal route is `/general-settings`. |

#### 76. Settings > Report Settings
| Item | Detail |
|---|---|
| Route | `/report-settings` |
| Status | Developed (2026-12-14, owner request and decisions; script 925 applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live); not browser-tested) |
| Page type | Settings in tabs: one tab per sacrament certificate (Baptism, First Holy Communion, Confirmation, Holy Matrimony), each with the built-in templates (Standard, Classic, Modern) and the diocese's own as small tiles (the one set for all parishes first and highlighted) with a preview picture (a built-in template's own picture; a diocese template's banner, else a neutral "Custom Design" placeholder) and the badges Set For All Parishes, Default and Diocese |
| Main columns | n/a (tiles) |
| Search and filters | n/a |
| Actions | New Template (header); per tile Set For All Parishes (with confirmation) and one "More" menu with Design and Edit (diocese tile only), Copy (every tile), Stop For All Parishes (the tile that is set, with confirmation) and Delete (diocese tile only, with confirmation); all Read/Write only, a Read Only role sees the tiles without buttons |
| Form (main fields) | Template dialog (New / Copy / Edit): Template Name, Sacrament, Template To Copy, Description, the picture and a Banner Image drop zone (PNG or JPEG, at most 1 MB, not empty, about 800 x 600 advised; a copy starts named "Copy Of {name}" and keeps the source's picture), Remove Banner / Keep Banner in Edit; the dialog asks before unsaved changes are dropped; a name of a built-in template of the sacrament is refused (409) |
| Sub-pages | Certificate Designer `/report-settings-designer` (Read/Write only: the DevExpress web report designer of one diocese template, opened from New Template, Copy or Design) |
| API | `CertificateTemplate/GetCertificateTemplates, GetCertificateTemplateBanner, CreateCertificateTemplate, UpdateCertificateTemplate, DeleteCertificateTemplate, SetCertificateTemplateForAllParishes, ClearCertificateTemplateForAllParishes` (Diocese API); the designer posts to the Report API `/report/DXXRD` |
| Legacy | none (new in Catholic Connect) |
| Notes | The template set for all parishes is what every parish of the diocese prints that certificate with until the parish chooses another; setting it removes the parishes' own choice of that sacrament. The parishes see the diocese's templates read only (Use, Copy) on their Report Settings (Parish 127). The preview pictures are the Parish module's, with the DevExpress evaluation banner until rendered again on a licensed machine |

#### 36. Settings > Data Acquisition
| Item | Detail |
|---|---|
| Route | `/data-acquisition` |
| Status | Developed |
| Page type | Tabbed lookup lists + Add/Edit modal |
| Main columns | {tab name} (e.g. User Role), System, In Use (editable tab); Program tab: Program, Education Level |
| Search and filters | Tabs: the six editable lists first (User Role, News Category, Event Category, Newsletter Publication, Circular Issuer, Circular Category), then the four global lists with a Read Only badge (Designation, Education Level, Program, Ministries Role); search "Search by name" |
| Actions | Add {tab} (editable tab only); row Edit (not System; a System row opens with View), Delete (not System / In Use, the confirmation names the row); no CSV export |
| Form (main fields) | Modal: Name (a role at most 50, the other editable lists at most 100, measured trimmed; the API's texts) |
| Sub-pages | none (modal) |
| API | `SupportData/GetSupportData`, `GetSupportDataById`, `SaveSupportData`, `UpdateSupportData`, `DeleteSupportData` |
| Legacy | `/data-acquisition` + modal; MAPPING 5.5 (5.6 Support Data merged, D17) |
| Notes | Six lists are editable (their system rows read only); the other four are shared global lookups shown read only ("shared by every diocese"), open question for the owner. MAPPING names the API `DataAcquisition/*`, the code calls `SupportData/*`. |

### Pages outside the menu
- **My Profile** `/profile` (account menu "Profile"): Account Information (photo Upload Photo / Remove Photo; name, e-mail, role, diocese read only), Contact Details card with "Edit Contact Details" modal (Mobile Number, Address, Mailing Address, Same As Address), Signature card (2026-12-02: Upload Signature / Remove Signature, PNG or JPEG up to 1 MB, printed on certificates), Change Password card (Current Password, New Password, Confirm Password). API `Profile/GetProfile`, `GetProfileOptions`, `UpdateContact`, `GetPhoto`, `UploadPhoto`, `RemovePhoto`, `GetMySignature`, `UploadMySignature`, `RemoveMySignature`, `Authentication/ChangePassword`. MAPPING 5.7. Change Email dialog (Communication Center Alerts tab, 'Change email'; since 2026-12-14): step 1 New Email + Send OTP (`Profile/SendEmailChangeCode`, a 6-digit code mailed to the new address, valid 10 minutes), step 2 Verification Code + Save (`Profile/ChangeEmail` { email, code }), Resend OTP after 60 s; no current password. Since 2026-12-02 the Staff form has a Signature section and the Add/Edit Parish form a Logo section (each its own upload calls).
- **Parish Profile** `/parish-profile` (row click / View of the Parish list, 10): read-only facts (Patron, Vicariate Name, Parish Priest, dates, contacts), Clergy (Parish Priest, Pastors, associates, assistants), User Account, Address, History (the Mission Parish Details grid was removed on 2026-12-08); Back, Edit. API `Parish/GetParish`. MAPPING 2.10.
- **Auto-login** `/auto-login?transferId=` (public, "sign in as" from the Acutis portal): exchanges a single-use transfer id for a session. API `Authentication/ConsumeLoginTransfer`. Built in Acutis migration phase 9; since 2026-12-14 the transfer can name any user of the diocese, not only the administrator (script 924). The drift of MAPPING 0.6 and `.claude/architecture/Diocese/backend.md`, which listed it as Blocked/Deferred (D4), was corrected on 2026-12-14 (F2).
- Also public: `/login`, `/forgot-password`, `/reset-password` (MAPPING 0.1, 0.8). Sub-routes reached from menu pages: `/view-meeting`, `/view-ministry-group`, `/view-custom-report`, the `/add-*`, `/edit-*` and `/import-*` routes listed above.

### Simplification observations (Diocese)
- **Four ministry items are one screen.** Council (19), Commissions (20), Associations (21) and Communities (22) render the same `MinistryListPage` / `MinistryFormPage` from `MINISTRY_KINDS` with identical columns (Name, Establishment Date, Director, Members, Status) over one `Diocese.Ministry` table (D15). They could be one "Ministry Bodies" item with a Type tab or filter. The Dashboard already counts them as "Ministry Bodies", and Groups (39) already shows a Type column. Only Associations has extras (two switches and the Process tab).
- **Groups (39) is a personal read-only view of 19-22**: "the bodies the signed-in user is an active member of". Its Edit action jumps back to `/edit-council` etc. It could be a "My Groups" tab or filter of the merged ministry page, or a Dashboard card (the Parish portal already shows it as cards). In legacy it never appeared (no rights rows).
- **Religious Men (15), Religious Women (16) and Seminarians (43) are one module** (`religious-people`) with the same columns and form. Only the controller differs. They could be one "Religious" item with three tabs.
- **Three views of pastor postings.** Transfer (33, page title "Pastor Transfer"), the Pastor Transfer report (44, "Pastor Transfer Report") and the History tab of the pastor form (14) all show `PriestHistory`. The near-identical names "Transfer" and "Pastor Transfer" are confusing. The report could be a "History" tab of the Transfer page. Transfer also acts on pastors only, yet sits under "Members" with staff and religious; it fits better as an action or tab of Pastors Details (14).
- **"Parish Details" is used twice**: as the menu title of the Directory report (32) and as the page title of the Parish list (10). The report's four tabs largely repeat the CSV exports of Parish (10), Mission Parish (11), Associations (21) and Communities (22), since every list already has Download CSV and Print. Rename it to "Directory" (its route `/reports/directory` and legacy name) or drop the duplicated tabs.
- **Institute Report (37) partly duplicates Institutes (12).** Its Institutes tab is the Institutes list plus a member count. Only the Members and Institutions tabs are new. These could be tabs of the Institutes page. The column is spelled "Manage By" on the list/form and "Managed By" in the report.
- **Six sacramental reports (25-30) are all placeholders with one legacy pattern** (Parish, User Role, Date Range, grid, export). When they are built (phase 10, Blocked on Parish phase 5), one "Sacramental Reports" page with a Sacrament selector would replace six menu rows. Until then, consider hiding the group rather than showing six "Coming Soon" links.
- **Diocese Calendar (40) is a dead entry.** It is a placeholder whose integration is deferred (D4) with no planned phase, it was never visible in legacy (no rights rows), and its only data (Google Calendar Id / Url) already lives in General Settings (35). It also sits oddly under "Administration". Hide it until D4, then make it a Dashboard card or move it under Communication. **Overtaken 2026-11-24:** it now shows the Events Month view (owner decision of 2026-11-23, Diocese phase 11 communication content step B).
- **Single-form pages that could merge.** Diocese (8) edits the one own diocese, and General Settings (35) holds that same diocese's prefixes, logo, signature and banners. They could be two tabs of one "Diocese" page. Bishop's Message (6) is a one-field page whose content is also a Dashboard card. With Announcements (5) it makes a two-child "Communication" group, which could be one page with two tabs.
- **Thin sections.** "Administration" holds User Rights (3), the placeholder Diocese Calendar (40) and the Communication group. "Settings" holds only General Settings (35) and Data Acquisition (36). In Data Acquisition only the User Role tab is editable (the four other tabs are read-only global lookups), so in practice it is the role editor for User Rights. One "Administration" section (User Rights, User Roles / Data Acquisition, General Settings) would remove a section header.
- **Naming inconsistencies inside the Diocese menu.** Menu titles are singular for Council (19), Vicariate (9), Parish (10) and Mission Parish (11), but plural for Commissions, Associations, Communities, Institutes and Programs, while every route is plural. Menu titles also differ from page titles: Vicariate -> "Vicariate Details", Parish -> "Parish Details", Institutes -> "Institute Details", Groups -> "Ministry Groups", Transfer -> "Pastor Transfer", Diocese -> "Diocese Details". On the Pastor form, the tab "Tags" holds the notes field.
- **Naming inconsistencies against the Parish portal** (seed `054_Parish_ModuleFeature.sql`):
  - Section headers: "Church Profile" here vs "Parish Profile" there (the legacy Diocese menu also used "Parish Profile"); "Settings" here vs "General" there.
  - Item titles: "Mission Parish" vs "Mission Parishes"; "Staff Details" vs "Staff"; "Pastors Details" vs "Our Pastors" / "Ordained Priests"; "Institutes" vs "Institute"; "Custom Report" vs "Custom Reports".
  - The group "Members" here holds clergy and staff, while in the Parish portal "Members" means lay parishioners, inside a "People" group. Seminarians is a child here and a top item ("Seminarian") there.
  - Routes: `/settings` vs `/general-settings`; `/reports/custom` vs `/custom-reports`; `/reports/baptism` vs `/baptism-report`.
- **Small gaps found on the way.** The Parish list (10) has no Vicariate filter although `Parish/GetParishes` accepts `vicariateId`; the Vicariate edit page reaches the same data. The Data Acquisition grid has no CSV export, unlike every other list. Custom Report types omit Seminarians. Two documentation drifts: MAPPING 0.6 called auto-login Blocked although the page and endpoint are built (corrected 2026-12-14, F2), and MAPPING 6.2 gives the report permission as 33 while the live menu uses feature 44.

---

## Appendix B. Parish portal: page details (Administration, Communication, Parish Profile)

Sources: `Source/Frontend/parish/src/modules/*` (headers, buttons and labels copied from code), `.claude/architecture/Parish/pages.md`, `Doc/Migration/ParishPortal/MAPPING.md` (row numbers), `Doc/Migration/ParishPortal/Inventory/{B,E}`, `Doc/Migration/ParishPortal/README.md` (owner decisions P..). API names are `{Controller}/{Action}` of the Parish API (`/parish/api/v1/...` through the gateway). "Edit / View" means the first row action is labelled Edit for a Read/Write role and View for a Read Only role; Delete, Archive, Transfer and Add are shown only with the write right. Every server-bound grid also has the shared toolbar search, column menu and "Download CSV" export (`exportFileName`).

#### 1. Dashboard
| Item | Detail |
|---|---|
| Route | `/` |
| Status | Developed |
| Page type | Dashboard (read only widgets) |
| Main columns | none (no grid). Widgets: Welcome banner; "Parish Details" card (logo, name, address, Patron, Diocese, Vicariate, Start Date, Establishment Date, Phone, Email, Parish Priest, Parish Priest Email, Parish Priest Phone); `StatCard` figures Families, Members, Councils, Associations, Communities, Institutions (only those the role may read; the Mission Parishes figure removed 2026-12-08); banner tiles; list cards Announcements, Connect Cards, Councils, Groups And Associations, Institutions (each with View All) |
| Search and filters | none |
| Actions | View All on each list card (My Profile moved to the header account menu, 2026-12-03) |
| Form (main fields) | none |
| Sub-pages | `/profile`; View All opens `/announcements`, `/connect-cards`, `/councils`, `/associations`, `/institutions` |
| API | `Dashboard/GetDashboard`, `Dashboard/GetDashboardBanner` |
| Legacy | `dashboard` (12 widgets, most data from `Parish/GetParishProfile`); MAPPING 13.1 Tested; 13.2 Today's Gospel Deferred (P9); 13.3 Saint of the Day shown by the outside Catholic Content widget (the legacy saint view and procedure are not migrated) |
| Notes | P76: the server sends only the sections the role may read (figures by features 34, 5, 6, 40, 42, 43, 100; the app shows no figure 34 since 2026-12-08; sections by 18, 21, 40, 42, 43, 100). The Parish Details card repeats the content of `/parish` (Id 33). Saint of the Day: a full-width card under the figures with the Catholic Content daily widget (served by Catholic Content, not by our API), shown only in a build with the widget script and key (Development and Pilot today; see `.claude/architecture/Platform/frontend.md`). |

#### 129. Cluster Dashboard
| Item | Detail |
|---|---|
| Route | `/cluster-dashboard` |
| Status | Developed (2026-12-08, owner request); script `856_Parish_ClusterParish.sql` applied to the development database 2026-12-08, not to Pilot, Staging or Live; not yet seen in a browser |
| Page type | Dashboard and printable reports (read only), with a parish switch |
| Main columns | Tab Dashboard: KPI cards (Parishes, Families, Members, Sacrament Requests, Pending Approvals), the sacraments of the period, Parish-Wise Overview table (each parish's figures, Open Parish), Upcoming Schedule (published events of the next 30 days, at most 20), Pending Approvals (open sacrament and mass requests, at most 50; a mass request shows "Mass Intention", never the intention). Tab Consolidated Reports: Cluster Statistical, Parish-Wise Comparative, Sacramental Statistical, Sacrament Request, Pending Approvals |
| Search and filters | Parish (one parish of the cluster or all), Date From, Date To (required, at most ten years), Show |
| Actions | Working In card: parish select and Switch Parish (also Open Parish in the overview); Print on each report |
| Form (main fields) | none |
| Sub-pages | none; a switch opens `/` in the chosen parish |
| API | `ClusterDashboard/GetClusterDashboard`, `Authentication/SwitchParish` |
| Legacy | none (new in Catholic Connect; the owner's prototype) |
| Notes | Shown in the menu only while the user's own parish is in a live cluster. Read Only on 129 opens the dashboard; only Read/Write allows the switch (the card is shown to Read Only as well and the API answers 403 "You Cannot Work In This Parish."). After a switch the user works in the other parish with the menu and rights of the own parish, re-checked on every request; once the parish leaves the cluster the Parish API refuses the switched session on its next request. Not shown: the prototype's income / expense and pastoral-attention figures (no data). |

#### 3. Administration > New Registrations
| Item | Detail |
|---|---|
| Route | `/registrations` |
| Status | Developed |
| Page type | Approval queue (3 tabs) + Registration Link card |
| Main columns | Family Requests tab: Family Name, Head Of The Family, Email, Home Phone, Members, Registration Date, Status, Source, Family Id. Member Requests tab: Member Name, Email, Mobile Number, Registration Date, Status, Source, Family Id (Source since script 908, 2026-12-14: a badge, Application for a Head of Family's request from the Family Profile, Public Registration for the public link). Sacramental Requests tab: Register, Entry Id, Name, Request For, Reason, Requested By, Requested At, Status, Decision Note |
| Search and filters | Family/Member tabs: search "Search by name or email" (the server also matches the other shown columns and, since script 908, the words Application / Public Registration), Status select (Waiting by default). Sacramental tab: "Search by entry id or requester", Register and Status selects |
| Actions | Family/Member: View (opens `RegistrationViewDialog` with Approve and Reject while waiting, Read/Write only; a member approval picks the family in a server-searched select, optional, P61; since script 908 the dialog shows Source and, for an application request, Sent By and Family, and its approval shows an info alert instead of the family picker: the person joins the head's family). Sacramental: Approve, Reject (`SacramentDecisionDialog`: optional note / required reason). Registration Link card: Enable Registration Link switch (since 2026-12-11, script 892, moved from General Settings; saved on every toggle, no Save or Cancel; Read/Write only) and the read-only link `/register?key=...` |
| Form (main fields) | none (dialogs only) |
| Sub-pages | none from the menu page; related: `/register` (public), `/sacrament-request`, `/my-requests` |
| API | `Registration/GetRegistrations`, `GetRegistration`, `GetRegistrationLink`, `SetRegistrationLink`, `ApproveRegistration`, `RejectRegistration`, `SearchRegistrationFamilies`; `SacramentRequest/GetSacramentRequests`, `ApproveSacramentRequest`, `RejectSacramentRequest` |
| Legacy | `registers` (Family Request, Member Request tabs + Sacramental requests tab); MAPPING 6.1, 6.2 Tested; 6.3: the Facility Request tab Dropped, the Mass Request approval Tested on the Mass Requests list instead of a tab here (Parish phase 14, 2026-11-19) |
| Notes | Menu title "New Registrations", page title "Registrations". No mail and no sign-in account on approval (P35). The registration switch lives here since 2026-12-11 (owner request, script 892; it was on General Settings). |

#### 5. Administration > People > Families
| Item | Detail |
|---|---|
| Route | `/families` |
| Status | Developed |
| Page type | List with the tabs Families and Family Transfers (since 2026-12-10, script 889; the second tab only with Read Only or Read/Write on Family Transfers 307, `/family-transfers` opens it) + Add/Edit form (+ transfer request dialog, history, bulk edit, import) |
| Main columns | Id, Family Name, Head, Members, Home Phone, Registered On, Status |
| Search and filters | "Search by id or name" |
| Actions | Toolbar (Families tab only): Head Of Family Report (every role with the right), and for a Read/Write role Import, Bulk Edit, Add Family. Row: Edit / View, History, Request Transfer (with Read/Write on Family Transfers 307, active families only; phase 16 step E), Delete |
| Form (main fields) | Basic Information: Id (only when codes are typed), Family Name, Home Phone, Email, Active (no head select since phase 16 step A; no Base Community and no Mission Parish since 2026-12-08); on an add since script 885 "Create As Household" (ticked by default: the family also becomes a household of its own) and, when unticked, the required Household select (the active households, searched on the server). Physical Address: Address, City, Country, State, Zip Code. Mailing Address: "Mailing Address Is The Same As The Physical Address", Mailing Address, Mailing City, Mailing Country, Mailing State, Mailing Zip Code. Members (drafts in a dialog on add; links to `/edit-member` on edit, with the Change Head Of Family button for a Read/Write role) |
| Sub-pages | `/add-family`, `/edit-family`, `/family-history`, `/bulk-edit-families`, `/import-families`, `/family-head-report`; Request Transfer dialog (since phase 16 step E: Destination Parish searched on the server, any diocese; Transfer Reason; Proposed Transfer Date, information only; Remarks; it creates a request, the family does not move); Change Head Of Family dialog (New Head Of Family: the eligible members only, Effective Date, Reason) |
| API | `Family/*` (GetFamilies, GetFamily, GetFamilyOptions, GetFamilyHouseholds (script 885), SaveFamily, UpdateFamily, DeleteFamily, BulkUpdateFamilies), `FamilyTransfer/GetFamilyTransferDestinations` and `SaveFamilyTransfer`, `FamilyTransferHistory/GetFamilyTransferHistory` (phase 16 step E; `FamilyTransfer/GetTransferOptions`, `TransferFamily` and `GetFamilyHistory` removed), `FamilyFormationHistory/GetFamilyFormationHistory` (phase 16 step F), `FamilyHead/*` (GetFamilyHeadCandidates, GetFamilyHeadHistory, GetFamilyHeadIssues, ChangeFamilyHead; phase 16 step A), `FamilyImport/*` |
| Legacy | `families`, `add-family-details`, `add-family-members`, `family-history-details/:familyId`, `families-bulk-edit`, `import-family-members`; MAPPING 3.1 to 3.5, 4.4 Tested |
| Notes | A Member (role 10) sees only the own family. A transfer is a request to any live main parish of any diocese, approved by this parish and accepted by the destination on Family Transfers (307; its own page until 2026-12-10, now the Family Transfers tab of this page) since phase 16 step E (F5, F7, F21; until then an immediate move within the same diocese, P13). Bulk edit at most 500 families. |

#### 303. Administration > People > Households
| Item | Detail |
|---|---|
| Route | `/households` |
| Status | Developed (phase 16 step D, 2026-12-08; script `852_Parish_Household.sql` applied to the development database twice 2026-12-08, db-test 46/46 and E2E 15/15 passed; not browser-tested) |
| Page type | List + Add/Edit form + details page with dialogs |
| Main columns | Ref, Household Name, Head Of Household, No. Of Families, No. Of Members, Street Address, City, State, Status |
| Search and filters | Search (code, name, head, address, city, state; on the server), Filter By Status |
| Actions | Toolbar: Add Household (Read/Write). Row: View; for Read/Write Edit (active only), Activate / Deactivate, Delete (since script 907, 2026-12-14: Deactivate and Delete only for a household without families; Activate for any inactive one) |
| Form (main fields) | Household Information: Household Name (the reference `HH0001` ... generated on save). On an add only: Families (at most 20 free families of the parish; since 2026-12-11, owner choice "Tick in a table": the card Select Families with an "{n} Selected" badge and a server-paged, searched table (Select, Family Ref, Family Name, Head Of Family, Members), ticks kept across pages and searches, the unticked boxes disabled at 20, and a Selected Families card with Remove; the Family dropdown and Add Family button before) and Head Of Household (from the chosen families; "Select a family first" until one is ticked). Household Address: Address Line 1 and 2, City, Country, State, Zip Code (independent of the family addresses, F12) |
| Sub-pages | `/add-household`, `/edit-household`, `/household-details` (cards Household Information, Associated Families, Household Members, Association History; Back To Households, Edit, Associate Family, Change Head Of Household, Activate / Deactivate, Delete); dialogs Associate Family, Remove Family Association (Reason required), Change Head Of Household |
| API | `Household/*` (GetHouseholds, GetHousehold, GetHouseholdOptions, GetHouseholdFamilyChoices, GetHouseholdHeadCandidates, SaveHousehold, UpdateHousehold, DeleteHousehold, AssociateHouseholdFamily, RemoveHouseholdFamily, ChangeHouseholdHead, SetHouseholdStatus) |
| Legacy | none (new in Catholic Connect) |
| Notes | Menu id 131 until script 854. Since script 885 Add Family (5) can create the household of a new family or add it to one of these. Same parish only; a transferred or deleted family leaves its household (F12). Head of Household: the Head of Family rule (F17). An inactive household is frozen (F18); since script 907 (owner request 2026-12-14) a household is made inactive only without current families (the API answers 409 "This Household Has Families And Cannot Be Made Inactive."), so only a household made inactive before still keeps families. Delete only without current families, history kept (F19). |

#### 6. Administration > People > Members
| Item | Detail |
|---|---|
| Route | `/members` |
| Status | Developed |
| Page type | List + Add/Edit form (multipart, with Notes card) |
| Main columns | Id, Name, Family Id, Family Name, Mobile Number, Registered On, Status |
| Search and filters | "Search by name, id or family" |
| Actions | Toolbar: Add Member. Row: Edit / View, Disable (icon Ban since 2026-12-11), Delete |
| Form (main fields) | Basic Information: Family, Id, Prefix, First Name, Middle Name, Last Name, Date Of Birth, Gender, Hispanic, Ethnicity, Relationship. Contact Details: Email, Mobile Number, Blood Group (optional since 2026-12-11, script 894), Marital Status, Active. Education And Work: Study Level, Program, Occupation, Annual Income. Photo. Portal Access: Portal Sign-In Access (from the age of 18, since 2026-12-16), Sign-In Email, Password. Sacraments section with one tab per sacrament (since 2026-12-11): Baptism, Holy Eucharist, Confirmation, Matrimony, Anointing Of The Sick (date, parish, pastor, place, godparents / sponsor / witnesses, burial). Notes card (edit only) |
| Sub-pages | `/add-member`, `/edit-member` |
| API | `Member/*` (GetMembers, GetMember, GetMemberOptions, GetMemberPhoto, SaveMember, UpdateMember, ArchiveMember, DeleteMember), `MemberNote/*` |
| Legacy | `members`, `add-member-details/...`; MAPPING 3.6 to 3.8 Tested |
| Notes | The family head cannot be archived or deleted. The sacrament tabs on the member form duplicate data also held by the six registers (Id 9 to 15). No Import button here: members are imported with families (`/import-families`). |

#### 36. Administration > People > Religious Orders Men (was Religious Men)
| Item | Detail |
|---|---|
| Route | `/religious-men` |
| Status | Developed |
| Page type | List + Add/Edit form |
| Main columns | Name, Designation, Congregation, Email, Mobile Number, Sign-In (Mission Parish removed 2026-12-08) |
| Search and filters | "Search by last name, first name or email" |
| Actions | Toolbar: Add Religious Man. Row: Edit / View, Delete |
| Form (main fields) | Basic Information: Prefix, First Name, Middle Name, Last Name, Date Of Birth, Blood Group, Designation, Consecrators, Mobile Number, Email (Name Of Mission Parish removed 2026-12-08). Physical Address, Mailing Address (Same As Physical Address). Sacraments. Education grid, Formation grid (dialogs, max 30 rows). Notes. Access And Security: Allow Sign-In Access, Sign-In Email, Password, Confirm Password, Account Active, Locked Out Of Account. Photo (edit only) |
| Sub-pages | `/add-religious-man`, `/edit-religious-man` |
| API | `ReligiousMen/*` (GetPeople, GetPerson, GetPersonOptions, GetPhoto, SavePerson, UpdatePerson, UploadPhoto, RemovePhoto, DeletePerson) |
| Legacy | `religious-brothers`, `add-religious-brothers`, `edit-religious-brothers/:UserId` (Diocese `Priest/*` API); MAPPING 4.6 Tested |
| Notes | P21: one record set shared with the Diocese portal (DPCommon, `dbo`); the `religious-people` module was copied from the `diocese` app (`utils/religiousPortal.ts` holds the portal differences); the two copies are no longer identical. In the Parish portal the parish is the token's; since 2026-12-08 there is no mission parish column or field. Since 2026-12-11 (script 897, owner request "Change the menu name of Religious Men to Religious Orders Men, same for women") the menu item and the list page title are "Religious Orders Men"; the form title ("Religious Man Details"), the Add Religious Man button, the route and the API stay. The same day (owner request "rename it in the Diocese menu and reports too") the Diocese portal menu (script 898), the custom report type 6 of both portals (899, 900) and the Member Directories and Mailing Labels choices were renamed too. |

#### 37. Administration > People > Religious Orders Women (was Religious Women)
| Item | Detail |
|---|---|
| Route | `/religious-women` |
| Status | Developed |
| Page type | List + Add/Edit form |
| Main columns | Name, Designation, Congregation, Email, Mobile Number, Sign-In (Mission Parish removed 2026-12-08) |
| Search and filters | "Search by last name, first name or email" |
| Actions | Toolbar: Add Religious Woman. Row: Edit / View, Delete |
| Form (main fields) | same as Religious Orders Men (Id 36) |
| Sub-pages | `/add-religious-woman`, `/edit-religious-woman` |
| API | `ReligiousWomen/*` (same actions as Id 36) |
| Legacy | `religious-sisters`, `add-religious-sister`, `edit-religious-sister/:UserId`; MAPPING 4.5 Tested |
| Notes | Same list and form pages as Id 36 and Id 105, kind taken from the path (`RELIGIOUS_KINDS`). Also present in the Diocese portal. Since 2026-12-11 (script 897) the menu item and the list page title are "Religious Orders Women"; the form title ("Religious Woman Details"), the route and the API stay. The Diocese portal menu (script 898), the custom report type 7 of both portals (899, 900) and the report choices followed the same day. |

#### 7. Administration > People > Staff
| Item | Detail |
|---|---|
| Route | `/staff` |
| Status | Developed |
| Page type | List + Add/Edit form (multipart, with Notes card) + import |
| Main columns | Id, Name, Mobile Number, Email, Primary Role, Created Date, Status |
| Search and filters | "Search by name, id or sign-in email" |
| Actions | Toolbar: Import, Add Staff. Row: Edit / View, Archive, Delete |
| Form (main fields) | Basic Information: Id, Prefix, First Name, Middle Name, Last Name, Gender, Date Of Birth, Blood Group (Mission Parish removed 2026-12-08). Roles: Primary Role, Roles. Contact Details: Mobile Number, Email, Mailing Address, Physical Address (Same As Mailing Address). Photo. Access And Security: Sign-In Email, Password, Confirm Password, Account Active, Locked Out Of Account. Notes card (edit only) |
| Sub-pages | `/add-staff`, `/edit-staff`, `/import-staff` |
| API | `Staff/*` (GetStaffList, GetStaff, GetStaffOptions, GetStaffPhoto, SaveStaff, UpdateStaff, ArchiveStaff, DeleteStaff), `StaffNote/*`, `StaffImport/*` |
| Legacy | `staff`, `add-staff[/:userid]`, `import-staff`; MAPPING 4.1 to 4.3 Tested |
| Notes | Roles offered decided on the server (P24: Admin only by an Admin, never a pastor role). Never the own account. |

#### 86. Administration > People > Archive Users
| Item | Detail |
|---|---|
| Route | `/archived-members` |
| Status | Developed |
| Page type | List (2 tabs) with restore |
| Main columns | Members tab: Id, Name, Family Id, Family Name, Role, Date Of Birth, Mobile Number, Archived At. Staff tab: Id, Name, Role, Mobile Number, Archived At |
| Search and filters | Members tab: "Search by name, id or family"; Staff tab: "Search by name, id or sign-in email" |
| Actions | Row: Restore (with confirm) |
| Form (main fields) | none |
| Sub-pages | none |
| API | `Member/GetArchivedMembers`, `Member/RestoreMember`, `Staff/GetArchivedStaff`, `Staff/RestoreStaff` |
| Legacy | `archive-users`; MAPPING 3.9 Tested (staff part in 4.1) |
| Notes | Name inconsistency: menu "Archive Users", page title "Archived Users", route `/archived-members` (but it also lists staff). Rights: feature 86 on the archive/restore actions of `MemberController` and `StaffController`. A restored member comes back without sign-in access. |

#### 9. Administration > Sacramental Register > Baptism
| Item | Detail |
|---|---|
| Route | `/baptism` |
| Status | Developed |
| Page type | Register list + Add/Edit form + certificate + import |
| Main columns | Baptism Id, Family Name, Member, Date Of Baptism, Baptism Name, God Parents, Minister |
| Search and filters | "Search by last name, first name or id"; Date Of Baptism range |
| Actions | Toolbar: Import, Add Baptism. Row: Edit / View, View Certificate, Delete (write) or Request (read only role) |
| Form (main fields) | Person: Member (server search, prefills), Baptism Id, First Name, Middle Name, Last Name, Gender, Date Of Birth, Place Of Birth, Father Name, Mother Name. Baptism: Baptism Name, Date Of Baptism, Place Of Baptism, Minister, God Father Name, God Mother Name. Register: Book Number, Page Number, Entry Number, Notations, Remarks |
| Sub-pages | `/add-baptism`, `/edit-baptism`, `/baptism-certificate`, `/import-baptism`, `/sacrament-request` |
| API | `Baptism/*` (GetBaptisms, GetBaptism, GetBaptismOptions, SearchBaptismMembers, GetBaptismMember, SaveBaptism, UpdateBaptism, DeleteBaptism, GetBaptismCertificate), `BaptismImport/*` |
| Legacy | `baptism`, `add-baptism[/:baptismId]`, `import-baptism`; MAPPING 5.1 to 5.3, 5.10, 5.17 Tested |
| Notes | Page title "Baptism Details". Member or non-member (P30). Certificate is a browser print page (P29). |

#### 10. Administration > Sacramental Register > Holy Eucharist
| Item | Detail |
|---|---|
| Route | `/eucharist` |
| Status | Developed |
| Page type | Register list + Add/Edit form + certificate + import |
| Main columns | Eucharist Id, Family Name, Member, Date Of Holy Eucharist, Date Of Reconciliation, Minister |
| Search and filters | "Search by last name, first name or id"; Date Of Holy Eucharist range |
| Actions | Toolbar: Import, Add Holy Eucharist. Row: Edit / View, View Certificate, Delete or Request |
| Form (main fields) | Person: Member, Eucharist Id, First Name, Middle Name, Last Name, Father Name, Mother Name. Holy Eucharist: Date Of Holy Eucharist, Date Of Reconciliation, Place Of Holy Eucharist, Minister. Register: Book Number, Page Number, Entry Number, Notations, Remarks |
| Sub-pages | `/add-eucharist`, `/edit-eucharist`, `/eucharist-certificate`, `/import-eucharist`, `/sacrament-request` |
| API | `Eucharist/*` (same action set as Baptism), `EucharistImport/*` |
| Legacy | `eucharist`, `add-eucharist`, `edit-eucharist/:eucharistId`, `import-eucharist`; MAPPING 5.4 to 5.6 Tested |
| Notes | Page title "Holy Eucharist Details". A member needs a baptism (P31). |

#### 11. Administration > Sacramental Register > Confirmation
| Item | Detail |
|---|---|
| Route | `/confirmation` |
| Status | Developed |
| Page type | Register list + Add/Edit form + certificate + import |
| Main columns | Confirmation Id, Family Name, Member, Date Of Confirmation, Confirmation Name, Sponsor, Minister |
| Search and filters | "Search by last name, first name or id"; Date Of Confirmation range |
| Actions | Toolbar: Import, Add Confirmation. Row: Edit / View, View Certificate, Delete or Request |
| Form (main fields) | Person: Member, Confirmation Id, First Name, Middle Name, Last Name, Father Name, Mother Name. Confirmation: Confirmation Name, Date Of Confirmation, Place Of Confirmation, Minister, Sponsor Name. Register: Book Number, Page Number, Entry Number, Notations, Remarks |
| Sub-pages | `/add-confirmation`, `/edit-confirmation`, `/confirmation-certificate`, `/import-confirmation`, `/sacrament-request` |
| API | `Confirmation/*`, `ConfirmationImport/*` |
| Legacy | `confirmation`, `add-confirmation-details`, `edit-confirmation-details/:confirmationId`, `import-confirmation`; MAPPING 5.7 to 5.9 Tested |
| Notes | Page title "Confirmation Details". The certificate prints the member's baptism data. |

#### 12. Administration > Sacramental Register > Matrimony
| Item | Detail |
|---|---|
| Route | `/matrimony` |
| Status | Developed |
| Page type | Register list + Add/Edit form + certificate + import |
| Main columns | Matrimony Id, Bridegroom, Bride, Date Of Marriage, Minister, Witness 1, Witness 2 |
| Search and filters | "Search by groom or bride name, or id"; Date Of Marriage range |
| Actions | Toolbar: Import, Add Matrimony. Row: Edit / View, View Certificate, Delete or Request |
| Form (main fields) | Groom and Bride blocks (`SpouseFields`: Member select, First Name, Middle Name, Last Name, Date Of Birth, Father Name, Mother Name). Marriage: Matrimony Id, Date Of Marriage, Witness 1, Witness 2, Place Of Marriage, Minister. Register: Book Number, Page Number, Entry Number, Notations, Remarks |
| Sub-pages | `/add-matrimony`, `/edit-matrimony`, `/matrimony-certificate`, `/import-matrimony`, `/sacrament-request` |
| API | `Matrimony/*`, `MatrimonyImport/*` |
| Legacy | `matrimony`, `add-matrimony[/:matrimonyid]`, `import-matrimony`; MAPPING 5.11 to 5.13 Tested |
| Notes | Page title "Matrimony Details". Two persons per entry, each with a baptism rule. |

#### 14. Administration > Sacramental Register > Anointing Of The Sick
| Item | Detail |
|---|---|
| Route | `/anointing-sick` |
| Status | Developed |
| Page type | Register list + Add/Edit form (no certificate, no import) |
| Main columns | Anointing Id, Family Name, Member, Date Of Anointing, Parish Or Hospital, Place, Minister, Mass Conducted On |
| Search and filters | "Search by last name, first name or id"; Date Of Anointing range |
| Actions | Toolbar: Add Anointing Of The Sick. Row: Edit / View, Delete (no Request, no certificate) |
| Form (main fields) | Person: Member, Anointing Id, First Name, Middle Name, Last Name. Anointing Of The Sick: Date Of Anointing, Parish Or Hospital, Name Of The Place, Minister, Mass Conducted On. Register: Book Number, Page Number, Entry Number, Notations, Remarks |
| Sub-pages | `/add-anointing`, `/edit-anointing` |
| API | `Anointing/*` |
| Legacy | `anointing-sick`, `add-anointing-sick`, `edit-anointing-sick/:AnnointingSickId`; MAPPING 5.14 Tested |
| Notes | Route/name mismatch: menu route `/anointing-sick` but sub-pages `/add-anointing`, `/edit-anointing`. Page title "Anointing Of The Sick Details". |

#### 15. Administration > Sacramental Register > Bereavement And Funerals
| Item | Detail |
|---|---|
| Route | `/funerals` |
| Status | Developed |
| Page type | Register list + Add/Edit form + certificate (no import) |
| Main columns | Funeral Id, Family Name, Name, Date Of Death, Place Of Death, Date Of Burial, Minister |
| Search and filters | "Search by last name, first name or id"; Date Of Death range |
| Actions | Toolbar: Add Funeral. Row: Edit / View, View Certificate, Delete or Request |
| Form (main fields) | Deceased: Member, Funeral Id, First Name, Middle Name, Last Name, Spouse Name. Death And Burial: Date Of Death, Place Of Death, Cause Of Death, Place Of Funeral, Date Of Burial, Burial Place, Minister. Register: Book Number, Page Number, Entry Number, Notations, Remarks |
| Sub-pages | `/add-funeral`, `/edit-funeral`, `/funeral-certificate`, `/sacrament-request` |
| API | `Funeral/*` |
| Legacy | `bereavement-funerals`, `add-bereavement-funerals`, `edit-bereavement-funerals/:funeralId`; MAPPING 5.15 Tested |
| Notes | Page title "Bereavement And Funerals Details". Saving marks the member and sign-in inactive (restored on delete). |

#### 16. Administration > User Rights
| Item | Detail |
|---|---|
| Route | `/user-rights` |
| Status | Developed |
| Page type | Single form (rights matrix, client-mode grid) |
| Main columns | Category, Main Menu, Sub-Menu, Source, Access |
| Search and filters | Role select |
| Actions | Cancel, Save |
| Form (main fields) | Role; per menu row Access (Read/Write, Read Only, Deny), group-to-children cascade, locked rows |
| Sub-pages | none |
| API | `UserRight/GetRightRoles`, `GetRights`, `SaveRights` |
| Legacy | `user-rights`; MAPPING 1.1 Tested |
| Notes | Offers every global role and the parish's own roles (legacy hid the Pastor role). Source shows Default or Parish. |

#### 18. Administration > Communication > Connect Cards
| Item | Detail |
|---|---|
| Route | `/connect-cards` |
| Status | Developed |
| Page type | List + Add/Edit form + view page |
| Main columns | Card Name, Card Type, Show To, Date From, Date To |
| Search and filters | "Search by card name"; Card Type select |
| Actions | Toolbar: Add Connect Card. Row: View, Edit, Delete (Edit/Delete for the author or the Pastor) |
| Form (main fields) | Card: Card Type (fixed once saved: Page, Link, Quote, Gallery), Card Name, Show To, Date From, Date To, Link, Content, Footer, Background Image (Remove Background Image); Gallery images card for a saved Gallery card |
| Sub-pages | `/add-connect-card`, `/edit-connect-card`, `/connect-card` (view: Back, Open Link, Gallery) |
| API | `ConnectCard/*` (GetConnectCards, GetConnectCard, GetConnectCardOptions, SaveConnectCard, UpdateConnectCard, DeleteConnectCard, GetConnectCardBackground, GetConnectCardImage, SaveConnectCardImage, DeleteConnectCardImage) |
| Legacy | `connect-cards`, `add-connect-card[/:connectCardId]`, `view-connect-card/:connectCardId`; MAPPING 9.10 Tested |
| Notes | P58: audience and dates applied on the server. Also a Dashboard widget. |

#### 19. Administration > Communication > Alerts
| Item | Detail |
|---|---|
| Route | `/alerts` (removed from the app 2026-12-16) |
| Status | **Hidden 2026-12-16** (owner decision, script 939, applied to the development database on 2026-12-17 only); it was a Coming Soon placeholder and was never built. The rows below are the legacy page |
| Page type | (legacy) About page + alert list + Add/Edit form + status, settings and preferences pages |
| Main columns | (legacy) Alert ID, Sent Status, Alert Name, Alert Type, Launch Date, Email, Voice, Text; status page: Name, Target, Status, Date and Time Sent |
| Search and filters | (legacy) none on the list (unpaged); Show filter on the target pick list |
| Actions | (legacy) Edit, Delete; form: Save, Schedule to Send Alert, Send Now, Cancel; channel cells open the status page |
| Form (main fields) | (legacy) Basic Information: Alert Name, Status (In Queue / On Hold), Launch Date, Launch Time, Message Types (Email / Voice / Text), Alert Type (Regular / Priority). Email Details: Subject, Reply To Email, Messages, Attachments. Voice Details: Phone To Call, Voice Recording ID. Text Details: Text Message. Target Details: Show, BCC, Targets. Settings page: Reply-To Email, Phone Caller ID, Phone To Call For Recording, Timezone, Failed Alerts Notified To, Alert Name |
| Sub-pages | (planned, MAPPING) `/add-alert`, `/edit-alert`, `/alert-status`, `/alert-settings`, `/alert-preferences` |
| API | none (legacy `AlertMessage/*`; planned hosted background service in the Parish API) |
| Legacy | `alerts` (About), `alert-list`, `add-alert`, `edit-alert/:Id`, `alert-status`, `settings`, `alert-preference`; MAPPING 9.1 to 9.6 Blocked; Inventory E section 1 |
| Notes | Pending reason: P55, the third-party e-mail/SMS/voice provider decision (README open question 8, Inventory E Q1; the legacy had the license hard-coded). Placeholder in `modules/placeholder/routes.tsx` (`PENDING_PATHS`). |

#### 20. Administration > Communication > Newsletters
| Item | Detail |
|---|---|
| Route | `/newsletters` |
| Status | Developed (replaced 2026-11-24 by the shared Newsletter module of phase 15 step C; the phase 9 page was a list with an Add/Edit dialog) |
| Page type | Current Issues strip + server-bound archive list + Add/Edit/View pages |
| Main columns | Title, Publication, Issue Period, Issue Date, Current, Status, Featured (a Diocese badge on the diocese newsletters) |
| Search and filters | Search by title; Source (All, Parish, Diocese), Publication, Year, Status, Featured |
| Actions | Toolbar: Add Newsletter. Row: View; Edit, Mark As Current / Clear Current, Delete only on the parish's own newsletters with Read/Write |
| Form (main fields) | Publication, Title, Issue Period, Issue Date, Short Description, Source Type (File / External Link), External Link, Current Issue, Status, Publish At, Expires At, Featured, Roles; a Files section (add and edit) with the Cover (JPEG or PNG, 5 MB) and Newsletter File (PDF, JPEG or PNG, 10 MB), sent by Save after the newsletter (2026-11-26: sections Details, Content, Publishing, Audience, Files, four short fields to a row; a Published File newsletter is saved as a Draft, its file sent, then published) |
| Sub-pages | `/add-newsletter`, `/edit-newsletter`, `/view-newsletter` (Open: save the file or open the link) |
| API | `Newsletter/GetNewsletterList`, `GetNewsletterById`, `GetNewsletterOptions`, `GetCover`, `GetIssueFile`, `SaveNewsletter`, `UpdateNewsletter`, `SetCurrentNewsletter`, `DeleteNewsletter`, `UploadCover`, `RemoveCover`, `UploadIssueFile`, `DeleteIssueFile` (until 2026-11-24: `GetNewsletters`, `GetNewsletter`, `GetNewsletterFile`, `SaveNewsletter`, `UpdateNewsletter`, `DeleteNewsletter`) |
| Legacy | `newsletter` (list, add modal, viewer); MAPPING 9.9 Tested (phase 9) |
| Notes | P57 (phase 9): edit added; a deleted newsletter keeps its file (still true). Since 2026-11-24 the old newsletters are migrated into the new tables (`Parish.Newsletter` retired); a Published File newsletter needs its file before publishing, and that file can be replaced but not removed. |

#### 21. Administration > Communication > Announcements
| Item | Detail |
|---|---|
| Route | `/announcements` |
| Status | Developed |
| Page type | List + Add/Edit form + view dialog |
| Main columns | Post To, Announcement Title, Date From, Date To |
| Search and filters | "Search by announcement title"; Previous Announcements check box; Date Range |
| Actions | Toolbar: Add Announcement. Row: View, Edit, Delete (Edit/Delete for the author or the Pastor) |
| Form (main fields) | Announcement: Post To, Announcement Title, Date From, Date To, Announcement (plain text) |
| Sub-pages | `/add-announcement`, `/edit-announcement`; `AnnouncementViewDialog` |
| API | `Announcement/GetAnnouncements`, `GetAnnouncement`, `GetAnnouncementOptions`, `SaveAnnouncement`, `UpdateAnnouncement`, `DeleteAnnouncement` |
| Legacy | `announcement`, `add-announcement`, `edit-announcement/:announcementId`, dashboard `news-view`; MAPPING 9.7 Tested |
| Notes | P54: one `dbo.Announcement` shared with the Diocese portal; the list shows the parish's and the diocese's announcements. Page title of the form "Announcement Details". |

#### 91. Administration > Communication > Pastor Message
| Item | Detail |
|---|---|
| Route | `/pastor-message` |
| Status | Developed |
| Page type | Single form |
| Main columns | none |
| Search and filters | none |
| Actions | Save (Read/Write) |
| Form (main fields) | Message From The Pastor: Message (plain text, P56); last change shown in the header |
| Sub-pages | none |
| API | `PastorMessage/GetPastorMessage`, `SavePastorMessage` |
| Legacy | `pastor-message`, `pastor-message-view` (no live link); MAPPING 9.8 Tested |
| Notes | One current message per parish. Not shown on the Dashboard (the legacy view was planned for phase 13 but P76 does not include it). Shown on the Parish page `/parish` (menu 33) to every role that may open that page (2026-12-11, owner request, script `893_Parish_ParishProfile_PastorMessage.sql`). |

#### 109. Administration > Communication > Blogs
| Item | Detail |
|---|---|
| Route | `/blogs` |
| Status | Developed |
| Page type | List + Add/Edit form + view page (comments, likes) |
| Main columns | Title, Date, Category, Posted By, Status, Likes / Dislikes, Comments |
| Search and filters | "Search by title"; Category and Tag selects (Data Acquisition lists, with post counts) |
| Actions | Toolbar: Add Blog. Row: View, Edit, Delete. View page: Back, Open Media Link, Like / Dislike, Add Comment, Edit / Delete comment |
| Form (main fields) | Title, Date, Category, Tags, Media Link, Content, Status (Active / Inactive), Upload Image / Remove Image (blog only, JPEG or PNG max 2 MB) |
| Sub-pages | `/add-post`, `/edit-post` (`{ kind, id }`), `/post` (comments grid: Comment, Posted By, Posted At) |
| API | `Blog/*` (GetPosts, GetPost, GetPostOptions, SavePost, UpdatePost, DeletePost), `BlogInteraction/*` |
| Legacy | `view-blog-details`, `show-blog-details/:blogId`, `add-blog-details[/:blogId]`; MAPPING 9.11 Tested |
| Notes | P59: one post table with a kind; the `posts` module serves Blogs and Forums. A Read Only user comments and reacts. |

#### 110. Administration > Communication > Forums
| Item | Detail |
|---|---|
| Route | `/forums` |
| Status | Developed |
| Page type | List + Add/Edit form + view page |
| Main columns | Title, Date, Category, Posted By, Status, Likes / Dislikes, Comments |
| Search and filters | "Search by title"; Category and Tag selects |
| Actions | Toolbar: Add Forum. Row: View, Edit, Delete |
| Form (main fields) | same as Blogs without the image |
| Sub-pages | `/add-post`, `/edit-post`, `/post` (shared with Blogs) |
| API | `Forum/*`, `ForumInteraction/*` |
| Legacy | `view-forum-details`, `show-forum-details/:forumId`, `add-forum-details[/:forumId]`; MAPPING 9.11 Tested |
| Notes | Same pages as Id 109, kind from the path (`POST_KINDS`). |

#### 31. Parish Profile > Diocese
| Item | Detail |
|---|---|
| Route | `/diocese` |
| Status | Developed |
| Page type | Read-only profile |
| Main columns | none. Stat cards (Diocese At A Glance): Parishes, Deaneries (Mission Parishes removed 2026-12-08). Diocese Information: Name, Id, Motto, Bishop, Bishop Email, Start Date, Establishment Date. Contact Details: Address, Email, Mobile Number, Phone, Fax, Website. History |
| Search and filters | none |
| Actions | none |
| Form (main fields) | none |
| Sub-pages | none |
| API | `ChurchProfile/GetDiocese` |
| Legacy | `diocese-details`; MAPPING 2.1 Tested |
| Notes | Read-only view of data maintained in the Diocese portal (`diocese` app). The diocese logo is not served. |

#### 32. Parish Profile > Vicariate
| Item | Detail |
|---|---|
| Route | `/vicariate` |
| Status | Developed |
| Page type | Read-only profile |
| Main columns | none. Stat cards (Deanery At A Glance): Parishes (Mission Parishes removed 2026-12-08). Deanery Information: Name, Id, Diocese, Vicar, Vicar Email, Start Date, Establishment Date. Contact Details: Mobile Number, Phone (Landline), Email (Notes removed 2026-12-16: they are the diocese's own) |
| Search and filters | none |
| Actions | none |
| Form (main fields) | none |
| Sub-pages | none |
| API | `ChurchProfile/GetVicariate` |
| Legacy | `vicariate-details`; MAPPING 2.2 Tested |
| Notes | A parish without a vicariate shows "The Parish Has No Vicariate." as an empty state. Data maintained in the Diocese portal (`vicariates` module). |

#### 33. Parish Profile > Parish
| Item | Detail |
|---|---|
| Route | `/parish` |
| Status | Developed |
| Page type | Profile view + Edit form |
| Main columns | Redesigned 2026-12-10 after the prototype demo.optionc.com/parish/parish-profile.html (script `890_Parish_ParishProfile_Redesign.sql`): cards instead of sections. Banner: the logo, Parish Name, the line Diocese · Deanery · town, badges Id, "Est. {year}", Patron, "{languages} Masses" (no quick-link buttons since 2026-12-11, owner request). Message From The Pastor (2026-12-11, script `893_Parish_ParishProfile_PastorMessage.sql`, full width under the banner, for every role that may open the Parish page): the Parish Priest's name, "Updated {date}", the start of the message and Read More for the whole text, Edit Message for a writer of Pastor Message; when no message is saved the card shows only to a writer of Pastor Message ("No Message From The Pastor Yet.") and is hidden for everyone else. Two columns: Parish Information (Id, Patron, Diocese, Deanery, Parish Priest, Establishment Date, Start Date, Landmark, Address, Phone (Landline), Mobile Number, Email, Website); Clergy (Parish Priest, Pastors, Associate and Assistant Pastors with role badges); Mass Schedule: Day Or Date, Time, Language, Place; Office Timings (since 2026-12-10, script `888_Parish_ParishProfile_OfficeTiming.sql`): Day, Office Hours (every week day, Monday first, its periods such as "9:00 AM - 12:30 PM, 3:00 PM - 6:00 PM" or "Closed"; "No Office Timings Added" when none); Ministries: Ministry, Category; Cluster (read only, 2026-12-08). Full width: Staff Directory: Name, Designation, Email (the contact e-mail); History and Notes (only when either is present); Pastor History: Pastor, Role, Date From, Date To. Mission Parishes removed 2026-12-08. Not shown, no data: the prototype's Confession schedule, Adoration schedule and Emergency contact cards |
| Search and filters | none |
| Actions | Edit Parish (Read/Write) (View Mission Parishes removed 2026-12-08); Edit Office Timings (to Worship Settings `/worship-settings`, for a role with Read/Write on Worship Settings, menu 89; 2026-12-10); Edit Message (to Pastor Message `/pastor-message`, for a role with Read/Write on Pastor Message, menu 91; 2026-12-11); Read More (the whole pastor message in a dialog) |
| Form (main fields) | Basic Information: Id and Diocese (read only), Parish Name, Patron, Vicariate, Parish Priest, Start Date, Establishment Date, Pastors, Associate Pastors, Assistant Pastors (a person in one list, the parish priest in none; script 615). Parish Logo: Upload Parish Logo. Contact Details: Address, City, Country, State, Zip Code, Landmark, Mobile Number, Phone (Landline), Email, Website. History And Notes: History (rich text), Notes |
| Sub-pages | `/edit-parish` |
| API | `ParishProfile/GetParishProfile`, `GetParishOptions`, `GetParishLogo`, `UpdateParishProfile` |
| Legacy | `parish-details`, `parish-profile`, `edit-parish-profile/:parishId/:dioceseId`; MAPPING 2.3, 2.4 Tested |
| Notes | Two legacy pages merged into one. Its Parish Priest And Clergy card overlaps Our Pastors (Id 101); its Mission Parishes card, which overlapped Id 34, was removed on 2026-12-08. |

#### 34. Parish Profile > Mission Parishes
| Item | Detail |
|---|---|
| Route | `/mission-parishes` (removed from the app 2026-12-08, with `/add-mission-parish` and `/edit-mission-parish`) |
| Status | **Removed 2026-12-08** (owner request, screens only): the module is deleted from the `parish` app. The backend, the `MissionParish/*` API, the procedures and the data are unchanged. The menu row (caption "Cluster" since script 148, path `/mission-parishes`) is hidden by script 939 (applied to the development database on 2026-12-17 only; elsewhere, until then the entry opens the not-found page). The rows below describe the page as it was |
| Page type | List + Add/Edit form |
| Main columns | Id, Mission Parish, Patron, Establishment Date, City, Mobile Number |
| Search and filters | "Search by id or name" |
| Actions | Toolbar: Add Mission Parish. Row: Edit / View, Delete |
| Form (main fields) | Basic Information: Id (on add only when codes are typed), Mission Parish Name, Patron, Start Date, Establishment Date. Contact Details: Address, City, Country, State, Zip Code, Mobile Number, Phone (Landline), Email, Website. History And Notes: History, Notes |
| Sub-pages | `/add-mission-parish`, `/edit-mission-parish` |
| API | `MissionParish/*` (GetMissionParishes, GetMissionParish, GetMissionParishOptions, SaveMissionParish, UpdateMissionParish, DeleteMissionParish) |
| Legacy | `sub-parish-details`, `view-substation-profile`, `add-substation-profile`, `add-sub-station`, `sub-station/...` (five routes); MAPPING 2.5, 2.6 Tested |
| Notes | Code counter shared with the Diocese portal (`Diocese.CodeCounter` kind 3). Was the only editable page of the Parish Profile section besides `/edit-parish`, and a Dashboard figure (removed 2026-12-08 with the page). |

#### 101. Parish Profile > Our Pastors
| Item | Detail |
|---|---|
| Route | `/our-pastors` |
| Status | Developed |
| Page type | Read-only list (client-mode grid) |
| Main columns | Name, Role, Email |
| Search and filters | "Search by name or email" |
| Actions | none |
| Form (main fields) | none |
| Sub-pages | none |
| API | `ParishProfile/GetPastors` |
| Legacy | `view-our-pastors`; MAPPING 2.7 Tested (history Deferred) |
| Notes | Shows only the current parish priest and clergy (Pastor, Associate Pastor, Assistant Pastor; script 615); the legacy listed the pastor history, which waits for the Diocese priest history (no table yet). Overlaps the Parish Priest And Clergy card of `/parish` and the Diocese portal's "Pastors Details" (`priests` module, `/priests`). |

#### 105. Parish Profile > Seminarian
| Item | Detail |
|---|---|
| Route | `/seminarians` |
| Status | Developed |
| Page type | List + Add/Edit form |
| Main columns | Name, Designation, Parish, Email, Mobile Number, Sign-In |
| Search and filters | "Search by last name, first name or email" |
| Actions | Toolbar: Add Seminarian. Row: Edit / View, Delete |
| Form (main fields) | same as Religious Orders Men (Id 36); no parish or blood group required |
| Sub-pages | `/add-seminarian`, `/edit-seminarian` |
| API | `Seminarians/*` (same actions as Id 36) |
| Legacy | `view-semenarian-details`, `add-semenarian-details`, `edit-semenarian-details/:UserId`; MAPPING 4.7 Tested |
| Notes | Menu "Seminarian" (singular) vs page "Seminarians". Placed under Parish Profile while its siblings Religious Men/Women (36, 37) are under People although all three are the same module. Has a "Parish" column (parish / mission parish), which Religious Men and Women do not (their Mission Parish column was removed on 2026-12-08). Legacy role 35 did not exist (list always empty), fixed. |

#### 38. Parish Profile > Institute
| Item | Detail |
|---|---|
| Route | `/institutes` |
| Status | Coming Soon (placeholder) |
| Page type | (legacy) List + Add/Edit form with an Institute Members grid |
| Main columns | (legacy) Institute Id, Institute Name, Manage By, Start Date, Establishment Date, City, Mobile Number |
| Search and filters | (legacy) none (optional `ManageBy` filter in the procedure) |
| Actions | (legacy) Add, Edit, Delete; members grid Edit / Delete |
| Form (main fields) | (legacy) Basic Information: Institute Name (select of the diocese institute names), Motto, Start Date, Establishment Date, Vision, Mission. Contact Details: Address Line 1, Address Line 2, City, State, Zip Code, Country, Mobile Number, Phone (Landline), Email, Website, Additional Notes. Institute Members: Member Type, Member, Role, Date From, Date To, Status |
| Sub-pages | (planned) `/add-institute`, `/edit-institute` |
| API | none (legacy `Institution/GetInstituteAsync`, `SaveInstituteAsync`, `DeleteInstituteAsync`, `SaveCouncilMemberAsync`) |
| Legacy | `institute`, `add-institute`, `add-institutes/:id`; MAPPING 4.8 Analyzed; Inventory B 1.I.2 |
| Notes | Pending reason: P23, institutes and their members wait for the diocese institute master (Diocese phase 4). The Diocese app now has an `institutes` module (`/institutes`, "Institute Details"), so the blocker may be lifted: to check. Difference from Id 100: an **institute** is a religious institute / congregation (a name from the diocese master `Diocese.InstituteNames`) present in the parish; an **institution** is a body the parish runs or hosts (school, hospital), which may refer to an institute when it is not managed by the parish. |

#### 100. Parish Profile > Institutions
| Item | Detail |
|---|---|
| Route | `/institutions` |
| Status | Developed |
| Page type | List (tabs Owned / Lies In / Supported) + Add/Edit form + Institution Details (tabs Profile, Supporting Parishes, Administrators); since Institutions IN1 (2026-12-01), on the shared register; the Institution Members card is removed |
| Main columns | Institution, Type, Owner, Lies In Parish, Staff, Admin, Status (before IN1: Institution Id, Institution Name, Managed By, Establishment Date, Mobile Number, City, Active Members) |
| Search and filters | "Search by name or id" |
| Actions | Toolbar: Add Institution. Row: View; Edit and Delete on the parish's own rows. Details: Close, Reopen, Delete (own rows, Read/Write); supporting parishes Add, End, Delete (before IN1: Members card Add Member, Edit, Delete) |
| Form (main fields) | Basic Information: Institution Id, Institution Name, Motto, Start Date, Establishment Date, Is Managed By Parish, Vision, Mission. Contact Details: Address, City, Country, State, Zip Code, Mobile Number, Phone (Landline), Email, Website, Additional Notes. Institution Members (edit only, dialog): Member Type, Member (server search), Role, Date From, Date To, Active |
| Sub-pages | `/add-institution`, `/edit-institution`, `/institution` (since IN1) |
| API | since IN1: `Institution/*` (GetInstitutions, GetInstitution, GetInstitutionOptions, GetSimilarInstitutions, GetInstitutionAdministrators, SaveInstitution, UpdateInstitution, CloseInstitution, ReopenInstitution, DeleteInstitution), `InstitutionParish/*` (GetSupportingParishes, SaveSupportingParish, EndSupportingParish, DeleteSupportingParish); `InstitutionMember/*` removed |
| Legacy | `institutions`, `add-institutions[/:id]`; MAPPING 4.9, 4.10 Tested |
| Notes | The legacy Institute Name field / column is not offered yet (the institute link is optional and gets its select when institutes exist, P23). Also a Dashboard figure and list card. |

#### 301. Parish > My Family > Family Profile
| Item | Detail |
|---|---|
| Route | `/family-profile` |
| Status | Developed (phase 16 step B, 2026-12-07; script `848_Parish_MemberPortal.sql` applied to the development database on 2026-12-07; not browser-tested) |
| Page type | Details page of the signed-in member's own family (Member Portal); read only unless the Head of Family may edit (script 885) |
| Main columns | Family Members card: Name, Relationship, Role (Head Of Family, You), Status |
| Search and filters | n/a |
| Actions | Edit Family Info (since script 885, only for the Head of Family while General Settings "Allow Family Head To Update Family Info" is on); Add Family Member (since script 908, 2026-12-14, the Head of Family of an active family, whatever the switch: a dialog with Prefix, First Name, Middle Name, Last Name, Date Of Birth, Gender, Hispanic, Ethnicity, Relationship, Email, Mobile Number, Blood Group, Marital Status; Save sends a request to New Registrations); otherwise none (the page tells the member to contact the parish office for a change) |
| Form (main fields) | n/a. Layout after the member profile prototype (`demo.optionc.com/parish/my-profile.html`, 2026-12-14): an info alert (Read Only, or Head Of Family with what Edit Family Info changes); a summary card (`ProfileHero`: the head's photo, the family name, chips Active Family / You Are The Head Of Family / household, the Family Reference Number, facts Head Of Family, Registered On, Registered For, Family Members); Family Details (Family Name, Head Of Family, Status, Registered On) and Contact Details (Home Phone, Email, Address, Mailing Address) side by side; My Details (Name, Relationship, Date Of Birth with age, Email, Mobile Number) and Parish Registration (Registered Parish, Diocese, Mission Parish, Family Reference Number; the Household and Head Of Household rows moved to the Household card, script 906) side by side; the Household card when the family is in a household (since script 906, 2026-12-14: Household Name, Household Reference, Head Of Household, Address, Families with the member count, Status, Family Joined On; for the Head of Household the badge You Are The Head Of Household and View My Household, which opens 313); Family Members (with the count); for the Head of Family the Family Member Requests card (since script 908: Name, Relationship, Date Of Birth, Requested On, Status, Reason, Member Id); Family Sacramental Status. The prototype's Gender, Date Of Birth and Member ID columns for other members and its Update Profile Requests are not built (owner decision F16 keeps other members' details off; no update-request backend) |
| Sub-pages | none |
| API | `FamilyProfile/GetMyFamilyProfile` (404 "Your Account Is Not Linked To A Member Of The Parish." when the account has no member); since script 885 `FamilyProfile/UpdateMyFamily`, `Profile/GetProfileOptions` (countries and states), `MemberProfile/GetMyMemberPhoto`, `SacramentalRecord/GetMySacramentStatus`; since script 906 `MyHousehold/GetMyHousehold` (the Household card; no data when the family is in no household); since script 908 `FamilyMemberRequest/GetMyFamilyMemberRequests`, `GetFamilyMemberRequestOptions`, `AddMyFamilyMemberRequest` |
| Legacy | none (new in Catholic Connect) |
| Notes | Menu folder 300 "My Family" (Parish section, icon House, after the Parish pages and before People); default right Read Only for role 10 Member only. Another member's e-mail, mobile and date of birth are never sent (owner decision F16). Certificate Requests (304, step C) and Family Transfer (306, step E) joined the folder; Family Formation (step F) has no page here: it is started by parish staff only, on the main menu item Family Formations (308), owner decision F23. |

#### 302. Parish > My Family > Sacramental Records
| Item | Detail |
|---|---|
| Route | `/sacramental-records` |
| Status | Developed (phase 16 step B, 2026-12-07; script 848 applied to the development database on 2026-12-07; not browser-tested) |
| Page type | Read-only list of the sacrament entries of the member, or of the whole family for its head (Member Portal) |
| Main columns | Since 2026-12-14 (layout after `demo.optionc.com/parish/sacramental.html`): no grid. A member strip (the viewable members, shown with two or more), the Sacrament History timeline of the chosen member, one card per register (Date, Church Or Place, Minister / Celebrant / Officiant / Priest, Spouse for a marriage, Registered Parish, Record Id, Register) with Request Certificate for Baptism, First Holy Communion, Confirmation and Matrimony, and Record History (newest first) |
| Search and filters | The member strip chooses one member at a time (since 2026-12-14; before, a Family Member filter over a table) |
| Actions | CSV export of the grid |
| Form (main fields) | n/a |
| Sub-pages | none |
| API | `SacramentalRecord/GetMySacramentalRecordMembers`, `SacramentalRecord/GetMySacramentalRecords` (`memberId` optional), since script 885 `SacramentalRecord/GetMySacramentStatus` (the Sacrament Status card of the selected member: Baptism, Holy Eucharist, Confirmation, Matrimony) |
| Legacy | none (new in Catholic Connect) |
| Notes | The six registers (Baptism, Holy Eucharist, Confirmation, Matrimony, Bereavement And Funeral, Anointing Of The Sick) in every parish, so a transferred family still sees its entries; oldest first; client-bound grid (a family's entries are bounded). Owner decision F4: a member sees the own entries, the head of the family those of the live members; since script 849 the register pages follow the same rule. Default right Read Only for role 10 Member only. |

#### 313. Parish > My Family > My Household
| Item | Detail |
|---|---|
| Route | `/my-household` |
| Status | Developed (2026-12-14, owner request; script `906_Parish_MyHousehold.sql` applied to the development database twice 2026-12-14, db-test-906 19/19; not browser-tested) |
| Page type | Read-only page of the household the signed-in member heads (Member Portal) |
| Main columns | Families: Family Ref, Family Name, Head Of Family, Members, Joined On, Status (the current families of the household, bounded, not paged). View Members dialog: Name, Relationship, Role (Head Of Family, Head Of Household), Status |
| Search and filters | n/a |
| Actions | Row: View Members. Nothing can be changed here (the parish office does it on Households, 303) |
| Form (main fields) | n/a. A Read Only info alert and a summary card: Household Reference, Head Of Household, Families, Members, Address |
| Sub-pages | none |
| API | `MyHousehold/GetMyHousehold`, `MyHousehold/GetMyHouseholdFamilies` (403 "Only The Head Of Household Can See The Families Of The Household." for anyone else) |
| Legacy | none (new in Catholic Connect) |
| Notes | Default right Read Only for role 10 Member; the sign-in menu sends 313 only to the Head of Household (the member who is `HeadMemberId` of the live household the own family currently belongs to), and the API denies it to anyone else; a member made head sees the menu at the next sign-in. Another member's e-mail, mobile and date of birth are never sent (F16). |

#### 310. Parish > My Family > My Parish Profile
| Item | Detail |
|---|---|
| Route | `/my-parish-profile` |
| Status | Developed (2026-12-10, owner request; script `885_Parish_MemberSelfService.sql` applied to the development database 2026-12-10; not browser-tested) |
| Page type | Read-only tabs about the signed-in member's own parish (Member Portal) |
| Main columns | Clergy: Name, Role (the parish priest first). Mass Schedule: Type, Day Or Date, Time, Place, Language, Description, Note (dated feasts and special services from today only). Office Timings (since 2026-12-10, script `887_Parish_ParishOfficeTiming.sql`): Day, Office Hours (every week day, Monday first, its periods such as "9:00 AM - 12:30 PM, 3:00 PM - 6:00 PM" or "Closed"; set on Worship Settings, menu 89). Ministries: Name, Type (council, association, community; active only). Staff Directory: Name, Designation, Email (active staff, the contact e-mail only) |
| Search and filters | n/a (bounded per parish) |
| Actions | none |
| Form (main fields) | n/a. Parish Information tab: Parish Name, Parish Id, Patron, Diocese, Vicariate, Established On, Address, Landmark, Phone, Email, Website, and the History card |
| Sub-pages | none |
| API | `MyParishProfile/GetMyParishProfile` |
| Legacy | none (new in Catholic Connect; from the demo at demo.optionc.com/parish) |
| Notes | Default right Read Only for role 10 Member only. The Parish Information tab labels the vicariate "Deanery" (owner decision of 2026-12-07). |

### Pages outside the menu (part 1 modules)
- `/register?key=...` (public-registration, no sign-in): a website-style page (`PublicSiteShell`: top bar with Sign In, a hero with the parish name, address and priest, two `ChoiceCard`s Register As Family and Register As Member, How It Works; 2026-12-11), whose choices open `/register-family?key=...` (Family Registration) and `/register-member?key=...` (Member Registration), each on the same website frame, full width like the staff form pages, with Back and Send Registration in the action bar; `PublicRegistration/GetRegistrationForm`, `RegisterFamily`, `RegisterMember`; MAPPING 6.4.
- `/notifications` (notifications, any signed-in user; also the header bell with the five newest unread): columns Title, Message, From, Received At, Status; Unread Only switch, Mark All As Read; row Open, Mark As Read, Delete; `Notification/*`; MAPPING 6.5.
- `/my-requests` (registrations, "My Requests"): the user's own sacramental requests, columns Register, Entry Id, Name, Request For, Requested At, Status, Decision Note, Entry Corrected; Register and Status filters, "Search by entry id"; View dialog; `MySacramentRequest/GetMySacramentRequests` (P60).
- `/sacrament-request` (registrations, "Sacramental Request"): opened by the Request row action of Baptism, Eucharist, Confirmation, Matrimony, Funerals for a Read Only role; Request For (Certificate / Correction), Reason, Send Request, Cancel, My Requests; `SacramentRequest/*`.
- `/profile` (profile, "My Profile", from Profile in the header account menu): Account Information (Upload Photo, Remove Photo), Contact Details (Edit Contact Details dialog), Signature card (2026-12-02: Upload Signature / Remove Signature; hidden for a member); no Change Password card since 2026-12-16 (passwords are changed in CFR); the Staff form has a Signature section too; `Profile/*`; MAPPING 1.4. Since script 885 (2026-12-10) a Member (role 10) linked to a member sees instead of Account Information and Contact Details: Member Information (photo, optional; Upload Photo / Remove Photo; personal details read only), Contact Details (Mobile Number, Email; Edit Contact dialog), Family And Parish, Family Members; the photo and contact changes only while General Settings "Allow Member To Update Contact" is on; the sign-in e-mail never changes; `MemberProfile/*`.
- `/auto-login?transferId=...` (auto-login): landing of "sign in as" from the Acutis portal; `Authentication/ConsumeLoginTransfer`; spinner then dashboard.
- `/login`, `/forgot-password` (authentication): sign-in (a member under 18 is refused, script 936); forgot password says the password is changed in CFR and links there (MAPPING 0.10).
- `/family-history` (families): "Family History", card Transfer History (since phase 16 step E `FamilyTransferHistory/GetFamilyTransferHistory`: Request Ref, From Parish, To Parish, Transfer Date, Reason, Initiated By, Approved By, Accepted By, Status; the direct transfers made before script 855 included) and, since phase 16 step A, card Head Of Family History (Effective Date, Previous Head, New Head, Reason, Changed Through, Changed By, Changed At) and, since phase 16 step F, card Family Formation History (`FamilyFormationHistory/GetFamilyFormationHistory`: Formation Ref, New Family, Members (since script 895, in place of First Member and Second Member), Parish Of The New Family, Effective Date, Approved By, Status; only the formations this parish took part in), Back To Families.
- `/family-head-report` (families, phase 16 step A): "Head Of Family Report", the families whose head is missing or not valid: Filter By Issue (No Head, Head Not In Family, Head Archived Or Inactive, Relationship Not Eligible, Head Under 18), server-bound columns Id, Family Name, Current Head, Issue, Eligible Members, Status; row Edit / View; Back To Families; `FamilyHead/GetFamilyHeadIssues`.
- `/bulk-edit-families` (families): "Bulk Edit Families", selectable grid + Fields To Change (Home Phone, Status (Mission Parish removed 2026-12-08; the stored value is kept), Copy The Physical Address To The Mailing Address, Mailing City/Country/State/Zip Code), Save, Cancel.
- `/import-families` (family-import): "Import Families And Members": Download Template, Instructions, Upload File, Pending Upload (Confirm Import, Discard), tabs Families With Errors / Families To Import / Members With Errors / Members To Import; `FamilyImport/*`.
- `/import-staff` (staff-import): same import page pattern for staff; `StaffImport/*`.
- `/import-baptism`, `/import-eucharist`, `/import-confirmation`, `/import-matrimony` (sacrament-import, one `SacramentImportPage`): Download Template, Upload, tabs Rows With Errors / Rows To Import, Confirm Import / Discard; `{Baptism,Eucharist,Confirmation,Matrimony}Import/*`.
- `/baptism-certificate`, `/eucharist-certificate`, `/confirmation-certificate`, `/matrimony-certificate`, `/funeral-certificate`: browser print pages (`PrintableDocument`, parish letterhead and logo; since 2026-12-02 the parish priest's stored signature above the Parish Priest line).
- `/connect-card` (connect-cards view), `/post` (posts view): read pages reached from the lists.
- `/add-*`, `/edit-*` form routes listed in each card (id in `location.state`, rule F-22).

### Simplification observations (Parish part 1)
- **Six sacramental registers (Ids 9, 10, 11, 12, 14, 15)** are six modules (`baptism`, `eucharist`, `confirmation`, `matrimony`, `anointing`, `funeral`) with the same shape: list with "Search by last name, first name or id" + a date range, Edit / View, View Certificate, Delete or Request, form sections Person / {Sacrament} / Register (Book Number, Page Number, Entry Number, Notations, Remarks). They could be one register page with a register tab/select (as `sacrament-import` and the Sacramental Requests tab already do with a `Register` select), keeping the sacrament-specific block as a per-type partial. Today Anointing has no Import, no Request and no certificate, and Funerals has no Import: the differences are flags, not separate pages.
- **Religious Men (36), Religious Women (37) and Seminarian (105)** are already one module (`religious-people`, kind from the path) but three menu entries in two different sections (People vs Parish Profile). One "Religious People" page with a Type filter/tab (Men, Women, Seminarians) under People would remove two menu rows and the misplacement of Seminarian.
- **Archive Users (86)** is a status view of Members (6) and Staff (7): the same data with an "Archived" state and a Restore action. It could be an Archived status filter (or tab) on the Members and Staff lists, removing a menu entry and the "Archive Users" / "Archived Users" / `/archived-members` naming mismatch.
- **Diocese (31), Vicariate (32), Parish (33)** are read-only or near read-only profile pages and **Our Pastors (101)** repeats the Parish Priest And Clergy card of `/parish`; Mission Parishes (34) was also a card on `/parish` (page and card removed 2026-12-08, so the observation below about its tab is historical). One "Parish Profile" page with tabs (Parish, Diocese, Vicariate, Clergy, Mission Parishes) would collapse 5 menu rows into 1 (the Mission Parishes tab keeping its list/add/edit).
- **Blogs (109) and Forums (110)** share the `posts` module and the same `/add-post`, `/edit-post`, `/post` routes; one "Blogs And Forums" page with a Kind tab would remove a menu row (rights could stay per kind, P59).
- **Institute (38) vs Institutions (100)**: two menu rows with near-identical legacy pages (same contact block, same member dialog, same `SaveCouncilMemberDetails` procedure). Institute is still a placeholder (P23). Options: build institutes as a "Type" (Institute / Institution) of the existing `institutions` module, or drop menu 38 and expose the institute as the optional "Institute" select of the institution form (from the diocese master now in the Diocese app). At minimum rename one of the two to avoid "Institute" / "Institutions" confusion.
- **Alerts (19)** is the only Communication child without a page (blocked on the provider, P55); until then the menu row could be hidden (inactive in `Parish.ModuleFeature`) rather than shown as Coming Soon.
- **New Registrations (3)** holds family, member and sacramental approvals; the Sacramental Requests tab and `/my-requests` could move next to the registers they concern (or the menu title could become "Registrations And Requests", matching the page title "Registrations").
- **Members form sacrament blocks** (Baptism, Holy Eucharist, Confirmation, Matrimony, Anointing Of The Sick on `/edit-member`) duplicate what the registers hold; showing the register entries read only on the member (with a link) instead of a second editable copy would remove a double source of truth.
- **Imports**: four import pages (`family-import`, `staff-import`, `sacrament-import` x4) already share the same layout (Download Template, Upload, error/valid tabs, Confirm/Discard) but live in three modules; one shared import page parametrised by register/type would follow the `sacrament-import` model.
- **Route naming**: `/anointing-sick` vs `/add-anointing`; `/funerals` vs `/add-funeral`; `/seminarians` vs menu "Seminarian"; menu "Institute" vs route `/institutes`. Aligning menu titles and routes (plural list, singular add/edit) would make the menu table consistent.

---

## Appendix C. Parish portal: page details (Ministries, Worship, General, Reports, hidden rows)

Sources: `Source/Frontend/parish/src/modules/*` (routes, pages, partials, services), `Doc/Migration/ParishPortal/MAPPING.md` and `README.md` (decisions), `Inventory/{0_menu,D,E,F}.md`, `Source/Database/2.Script/054_Parish_ModuleFeature.sql` and `096_Parish_DroppedMenuFeatures.sql`. API paths are relative to `/parish/api/v1/{Controller}/{Action}` through the gateway. Every list below is server bound (paged, searched, sorted in SQL) unless noted; "Edit" turns into "View" and Add/Delete disappear for a Read Only right (`useFeatureAccess`). Every MAPPING row cited is in status **Tested** (built, unit-tested, e2e checked; browser click-through still open) unless noted.

### Ministries

#### 40. Ministries > Council
| Item | Detail |
|---|---|
| Route | `/councils` |
| Status | Developed |
| Page type | List + Add/Edit form (with Members card) |
| Main columns | Council Name, Establishment Date, Director, Active Members, Status |
| Search and filters | Search by name (prefix); sort on name, establishment date, status |
| Actions | Toolbar: Add Council, CSV export (`councils`). Row: Edit (View), Activities, Meetings, Delete (deletes the members with it) |
| Form (main fields) | Basic Information: Council Name, Establishment Date, Active, Vision, Mission, Description. Members card (Add Member dialog): Member Type, Member, Role, Date Of Joining, Date Of Exit, Status (Active / Inactive / Exit); grid Member, Member Type, Role, Date Of Joining, Date Of Exit, Status |
| Sub-pages | `/add-council`, `/edit-council`, `/parent-activities` (activities of this council), `/ministry-meetings` -> `/add-meeting`, `/edit-meeting`, `/print-meeting` |
| API | `Council/GetMinistries, GetMinistry, GetMinistryOptions, SaveMinistry, UpdateMinistry, DeleteMinistry, GetMinistryMembers, GetMinistryMember, SaveMinistryMember, UpdateMinistryMember, DeleteMinistryMember, SearchMinistryPeople`; `CouncilActivity/*`; `CouncilMeeting/GetMeetings, GetMeeting, GetMeetingOptions, SaveMeeting, UpdateMeeting, DeleteMeeting, SaveMeetingAttachment, GetMeetingAttachment, DeleteMeetingAttachment` |
| Legacy | `council`, `add-council-members[/:councilid]`; MAPPING 7.1 (meetings 7.10, activities 7.9) |
| Notes | One shared module `modules/ministries/ministries` (`MinistryListPage` / `MinistryFormPage`, kind read from the path via `MINISTRY_KINDS`) serves 40, 42 and 43; own tables per kind since P63 (script 100, `Parish.Council` / `CouncilMember`). Meetings: Meeting Name, Start/End Date And Time, Venue, Attendees, Agenda, Proceedings, Remarks, Action Items (Action Item, Responsible Person, Deadline), Attachments (PDF, max 3 MB, 5 per meeting). Members read only while the council is inactive (P42) |

#### 42. Ministries > Associations
| Item | Detail |
|---|---|
| Route | `/associations` |
| Status | Developed |
| Page type | List + Add/Edit form (with Members card) |
| Main columns | Association Name, Establishment Date, Director, Active Members, Status |
| Search and filters | Search by name; sort name, establishment date, status |
| Actions | Add Association, CSV export; row Edit (View), Activities, Meetings, Delete |
| Form (main fields) | Same as Council (Association Name, Establishment Date, Active, Vision, Mission, Description; Members card) |
| Sub-pages | `/add-association`, `/edit-association`, `/parent-activities`, `/ministry-meetings` |
| API | `Association/*` (same actions as Council), `AssociationActivity/*`, `AssociationMeeting/*` |
| Legacy | `groups-association`, `add-group-association`, `edit-group-association/:groupid` ("Groups And Associations"); MAPPING 7.2 (7.3 association tracking Dropped) |
| Notes | Same shared module as 40/43; name unique per parish among associations; Allow flags dropped (P41) |

#### 43. Ministries > Communities
| Item | Detail |
|---|---|
| Route | `/communities` |
| Status | Developed |
| Page type | List + Add/Edit form (with Members card) |
| Main columns | Community Name, Establishment Date, Director, Active Members, Status |
| Search and filters | Search by name; sort name, establishment date, status |
| Actions | Add Community, CSV export; row Edit (View), Activities, Meetings, Delete |
| Form (main fields) | Same as Council |
| Sub-pages | `/add-community`, `/edit-community`, `/parent-activities`, `/ministry-meetings` |
| API | `Community/*`, `CommunityActivity/*`, `CommunityMeeting/*` |
| Legacy | `communities`, `add-communities`, `edit-communities/:groupid`; MAPPING 7.4 |
| Notes | Same shared module as 40/42. Not to be confused with 44 Base Community (a different, families-based module, removed on 2026-12-08) |

#### 102. Ministries > Groups
| Item | Detail |
|---|---|
| Route | `/ministry-groups` |
| Status | Developed |
| Page type | Card view (the signed-in user's own ministries) + read-only detail |
| Main columns | Cards (no grid): name, kind and my roles, Active/Inactive badge, Members, Activities, Meetings counts. Detail tables: Group Members (Member, Role, Date Of Joining, Date Of Exit, Status), Group Activities (Title, Date And Start Time, Headed By, Sponsored By, Expenses, Status), Minutes Of Meeting (Meeting Name, Start Date And Time, End Date And Time, Venue, Attendees) |
| Search and filters | None on the cards (user from the token); detail tables: Search by title / Search by meeting name |
| Actions | Card: View, Edit (office bearers with an active ministry, P64). Detail: Back, Edit; meeting row View |
| Form (main fields) | Edit reuses the ministry form at `/edit-my-ministry` (name, date, active, vision, mission, description, members) |
| Sub-pages | `/ministry-group` (About: Kind, Date Established, Vision, Mission, Description + 3 tables), `/ministry-group-meeting` (read-only meeting with Attachments download), `/edit-my-ministry` |
| API | `MyMinistry/GetMyMinistries, GetMyMinistry, GetMyMinistryActivities, GetMyMinistryMeetings, GetMyMinistryMeeting, GetMyMinistryAttachment, GetMyMinistryForEdit, GetMyMinistryOptions, UpdateMyMinistry, GetMyMinistryMembers, GetMyMinistryMember, SaveMyMinistryMember, UpdateMyMinistryMember, DeleteMyMinistryMember, SearchMyMinistryPeople` |
| Legacy | `minitries-groups`, `View-Ministries-Group-Details/:groupId/:catId`; MAPPING 7.7 |
| Notes | Menu title "Groups" but it is "My Ministries" (module `my-ministries`): councils, associations and communities where the user is an active member. Office-bearer edit added by P64 (script 101) |

#### 44. Ministries > Base Community
| Item | Detail |
|---|---|
| Route | `/base-communities` (removed) |
| Status | **Removed on 2026-12-08** (owner request; script 851: menu row inactive, pages and endpoints deleted, data kept). The rows below record the page as it was |
| Page type | List + Add/Edit form (with Families and Members cards) |
| Main columns | Community Name, Area Covered, President Name, Date Established, Families, Status |
| Search and filters | Search by name; sort name, area covered, establishment date, status |
| Actions | Add Base Community, CSV export; row Edit (View), Activities, Delete (refused while families belong to it) |
| Form (main fields) | Basic Information: Community Name, Area Covered, President Name (head of one of its families), Date Established, Active, Description. Base Community Families (Family Id, Family Name, Head Of Family, Family Members, Status), Base Community Members (Family Name, Member Name, Member Id, Gender, Marital Status), both read only |
| Sub-pages | `/add-base-community`, `/edit-base-community`, `/parent-activities` |
| API | `BaseCommunity/GetBaseCommunities, GetBaseCommunity, GetBaseCommunityFamilies, GetBaseCommunityMembers, GetBaseCommunityPresidents, SaveBaseCommunity, UpdateBaseCommunity, DeleteBaseCommunity`; `BaseCommunityActivity/*` |
| Legacy | `basic-ecclesial-community`, `add-basic-ecclesial-community[/:id]` (BEC); MAPPING 7.6 |
| Notes | Families are attached from the family form (P20), not here. No meetings (unlike 40/42/43) |

#### 106. Ministries > Programs
| Item | Detail |
|---|---|
| Route | `/programs` |
| Status | Developed |
| Page type | List + Add/Edit form |
| Main columns | Name, Establishment Date, Vision, Mission, Status |
| Search and filters | Search by name; sort name, establishment date, status |
| Actions | Add Program, CSV export; row Edit (View), Activities, Delete |
| Form (main fields) | Basic Information: Name, Establishment Date, Status (Pending / In Progress / Completed), Vision, Mission, Description |
| Sub-pages | `/add-program`, `/edit-program`, `/parent-activities` |
| API | `ParishProgram/GetPrograms, GetProgram, SaveProgram, UpdateProgram, DeleteProgram`; `ProgramActivity/*` |
| Legacy | `view-program-details`, `add-program-details[/:programId]`; MAPPING 7.8 |
| Notes | `Parish.ParishProgram` is not the Data Acquisition "Program" list (`Parish.Program` = study programs). Same list/form shape as 40/42/43 minus members |

#### 98. Ministries > Activities
| Item | Detail |
|---|---|
| Route | `/activities` |
| Status | Developed |
| Page type | List (Church Activities + Add/Edit form); the Calendar tab was removed on 2026-12-08 (owner request "Remove the calendar view from the activities page"): every activity is shown on 58 Parish Calendar |
| Main columns | Church Activities: Title, Date And Start Time, Headed By, Status |
| Search and filters | Search by title (the Category select of the removed calendar is now the category chips of 58 Parish Calendar) |
| Actions | Add Activity, CSV export; row Edit (View), Delete |
| Form (main fields) | Title, Date And Start Time, Status (Planned / Pending / Completed / Postponed / Cancelled), Headed By (ministries of the parish, one row each), Sponsored By, Expenses, Participants Men / Women / Children, Scope Or Objective, Results Achieved |
| Sub-pages | `/add-activity`, `/edit-activity`, `/parent-activities` (the same table for one council/association/community/program) |
| API | `Activity/GetActivities, GetActivity, GetActivityOptions, SaveActivity, UpdateActivity, DeleteActivity` (church); the same actions on `CouncilActivity`, `AssociationActivity`, `CommunityActivity`, `ProgramActivity` (`BaseCommunityActivity` removed 2026-12-08) |
| Legacy | `parish-activities` (calendar and grid), `add-parish-activities/:activityType/:ministryId/:activitiesId` and the Activities tab of each ministry form; MAPPING 7.9 |
| Notes | Right of the parent page (P44): 98 for church activities, 40/42/43/106 for parent activities (44 until 2026-12-08). P43: no Ministry Type/Ministry selects; commission/institute/institution kinds not offered |

### Worship & Scheduling

#### 57. Worship & Scheduling > Mass Schedule
| Item | Detail |
|---|---|
| Route | `/mass-schedule` |
| Status | Developed |
| Page type | Church list -> read-only schedule or management page (schedule grid + Places card) + Add/Edit schedule form |
| Main columns | Church list (the parish's own church only since 2026-12-08, Kind column removed): Church, City, Schedules. Schedule grid: Type, Days Or Date, Description, Time, Place, Language, Note. Places: Place Name, In Use |
| Search and filters | Search by church (bounded list, read whole); Search the schedule; Search by place name |
| Actions | Church row: View, Edit. Manage page: Add Schedule, Back; schedule row Edit, Delete; Places: Add Place, Edit, Delete (refused while in use) |
| Form (main fields) | Type (Daily, Weekly, Monthly, Feast, Special; fixed once saved), Days (checkboxes) or Date, Description; Times card (Add Time dialog): Time, Place, Language, Note |
| Sub-pages | `/view-mass-schedule`, `/edit-mass-schedule`, `/add-mass-schedule-entry`, `/edit-mass-schedule-entry` |
| API | `MassSchedule/GetMassChurches, GetMassSchedule, GetMassScheduleEntry, GetMassScheduleOptions, SaveMassSchedule, UpdateMassSchedule, DeleteMassSchedule, GetMassPlaces, SaveMassPlace, DeleteMassPlace` |
| Legacy | `mass-schedule`, `view-mass-schedule/:parishId`, `add-mass-schedule-details/:parishId`; MAPPING 8.1 |
| Notes | Churches = the parish only since 2026-12-08 (the API still answers its mission parishes too; the app leaves them out). Legacy controller was anonymous; now authorized |

#### 58. Worship & Scheduling > Parish Calendar (was Liturgy Calendar until 2026-12-07)
| Item | Detail |
|---|---|
| Route | `/parish-calendar` (was `/liturgy-calendar`; script 851) |
| Status | Developed (2026-12-07) |
| Page type | Calendar (Month View / List View) + day dialog + entry dialog |
| Main columns | Month View: entries colour coded by category (max 3 per day, "+N More"); List View: the month grouped by day (time, title, second line, category). Entries: the parish's own calendar items, activities, meetings, worship services, rehearsals, mass schedule (parish and mission parishes), liturgy readings (from Acutis) |
| Search and filters | Month navigation (Previous / Today / Next; the grid range, at most 62 days); category filter chips with colour dot and count, and All |
| Actions | Add Item (Read/Write); a day -> the day's entries and Add Item for that day; an entry -> details: Edit and Delete (confirm) for an own item (Read/Write), the page where another entry is changed, the texts of a reading |
| Form (main fields) | Title, Category (since 2026-12-08 without the six activity categories Parish Activities, Ministry Activities, Association Activities, Community Activities, Base Community Activities, Parish Programs, which come from the Activities pages; the API refuses them with 422), Location / Venue, Celebrant / Coordinator, Target Audience, Status, Description; All Day, Start Date, Start Time, End Date, End Time, Recurrence (Does Not Repeat, Daily, Weekly, Monthly, Yearly), Repeat Until, Reminder (15 Minutes, 1 Hour, 1 Day or 1 Week Before) |
| Sub-pages | `/add-calendar-item` (optional day), `/edit-calendar-item` |
| API | `ParishCalendar/GetParishCalendar, GetParishCalendarOptions, GetCalendarItem, SaveCalendarItem, UpdateCalendarItem, DeleteCalendarItem` (`Parish.usp_ParishCalendar_Manage`); `LiturgyCalendar/GetLiturgyCalendar` (`Parish.usp_LiturgyCalendar_Get`) for a reading's texts |
| Legacy | `liturgy-calender`; MAPPING 8.2 |
| Notes | Owner request 2026-12-07 (document "Parish Calendar"). The readings are still maintained in the Acutis portal (`parish-acutis` app `/liturgy-calendar`, P46) and shown here as Liturgical Celebrations. A save is refused when another single item of the parish uses the same location at the same time (409). Deferred: Week and Day views, sending reminders, export (ICS, Google, Outlook), print, visibility per category by role, an upcoming-events widget; the category Parish Events is inactive. Saints from another database: Deferred |

#### 92. Worship & Scheduling > Planning And Setup > Worship Services
| Item | Detail |
|---|---|
| Route | `/worship-services` |
| Status | Developed |
| Page type | List + tabbed form (planner) |
| Main columns | Service Title, Date Of Service, Time, Place, Template |
| Search and filters | Search by service title; sort date (latest first), title |
| Actions | Add Service, CSV export; row Edit (View), Copy, Delete |
| Form (main fields) | Tabs: Service Details (Service Title, Date Of Service, Service Start Time, Service End Time, Place, Worship Schedule, Use As A Template; Apply Default Times / Apply Special Day Times); Teams And Roles (teams of the service, members: Name, Role, Status); Schedules (Order No, Title, Duration, Team, Songs, Led By, Status; dialog adds Choose Song); Rehearsals (Title, Rehearsal Date, Time, Schedule, Status, Description) |
| Sub-pages | `/add-worship-service`, `/edit-worship-service`, `/clone-worship-service`, `/add-worship-team`, `/edit-worship-team` (service scope) |
| API | `WorshipService/GetWorshipServices, GetWorshipService, GetWorshipServiceOptions, SaveWorshipService, UpdateWorshipService, CloneWorshipService, DeleteWorshipService`; `WorshipServiceItem/*`; `Rehearsal/*`; `WorshipServiceTeam/*` |
| Legacy | `planning-setup`, `add-service[/:serviceId/:templateId]`, `element/:serviceId`, `view-rehersal/:serviceId`; MAPPING 8.3, 8.6, 8.8 |
| Notes | Legacy 59 and 92 opened the same page; 59 is now a group (script 054). Copy in one transaction (P53); default times from 89 (P48) |

#### 93. Worship & Scheduling > Planning And Setup > Templates
| Item | Detail |
|---|---|
| Route | `/worship-templates` |
| Status | Developed |
| Page type | List (filtered view of worship services) |
| Main columns | Template Name, Date Of Service, Created At |
| Search and filters | Search by template name; sort templated date, title |
| Actions | CSV export; row Use For Worship (copy into a new service), Edit (View), Remove (clears the template flag, service kept) |
| Form (main fields) | None of its own (flag set on the service form "Use As A Template") |
| Sub-pages | `/clone-worship-service`, `/edit-worship-service` |
| API | `WorshipTemplate/GetWorshipTemplates, RemoveWorshipTemplate` (+ `WorshipService/CloneWorshipService`) |
| Legacy | `worship-templates`; MAPPING 8.4 |
| Notes | Page title "Worship Service Templates". A template is just a flagged service (P50) |

#### 89. Worship & Scheduling > Planning And Setup > Settings
| Item | Detail |
|---|---|
| Route | `/worship-settings` |
| Status | Developed |
| Page type | Settings form |
| Main columns | n/a |
| Search and filters | n/a |
| Actions | Save |
| Form (main fields) | Three groups (Sunday, Week Days, Special Or Festival Days), each: Default Mass Start Time, Default Mass End Time, Default Rehearsal Start Time, Default Rehearsal End Time (12 optional times) |
| Sub-pages | None |
| API | `WorshipSetting/GetWorshipSetting, SaveWorshipSetting` |
| Legacy | `worship-settings`; MAPPING 8.5 |
| Notes | Page title "Settings And Preferences"; values prefill new services and rehearsals (P48). Since 2026-12-10 (owner request, script `887_Parish_ParishOfficeTiming.sql`, applied to the development database; not browser-tested) the section Parish Office Timings: grid Day, Opening Time, Closing Time; Add Timing in the grid toolbar, row Edit and Delete, dialog Day, Opening Time, Closing Time; a day may have several periods that must not overlap, at most 21, a day without a period is closed; saved with the page's Save and shown on My Parish Profile (310) and, since script 888, on the Parish page (33) |

#### 60. Worship & Scheduling > Teams And Roles
| Item | Detail |
|---|---|
| Route | `/teams-roles` |
| Status | Developed |
| Page type | Tabs: Teams (list + Add/Edit form) and Roles (inline list + dialog) |
| Main columns | Teams: Team Name, Active Member Count, Inactive Member Count. Roles: Role, In Use |
| Search and filters | Search by team name; Search by role |
| Actions | Add Team, Edit, Delete (refused if a schedule item uses it); Add Role, Edit, Delete (refused while held) |
| Form (main fields) | Team: Team Name, Description; Team Members (Add Member dialog: User Role filter, Name, Role, Status). Role: Role |
| Sub-pages | `/add-worship-team`, `/edit-worship-team` |
| API | `WorshipTeam/GetWorshipTeams, GetWorshipTeam, GetWorshipTeamOptions, GetWorshipTeamUsers, SaveWorshipTeam, UpdateWorshipTeam, DeleteWorshipTeam`; `WorshipRole/GetWorshipRoles, SaveWorshipRole, DeleteWorshipRole` |
| Legacy | `team-and-roles/:serviceId`, `add-team-and-roles[...]`, `add-team-and-roles-service/...`; MAPPING 8.7 |
| Notes | Parish-level teams; the same team form also serves the Teams And Roles tab of a service (`WorshipServiceTeam`, feature 92) |

#### 61. Worship & Scheduling > Song Library
| Item | Detail |
|---|---|
| Route | `/song-library` |
| Status | Developed |
| Page type | List + Add/Edit form |
| Main columns | Category, Song Name, Song Link |
| Search and filters | Search by song name; Category filter (All); sort title, category |
| Actions | Add Song, CSV export; row Edit (View), Delete (refused once used by the planner) |
| Form (main fields) | Song Details: Song Name, Category (+ Add Category dialog: Category Name), Song Link, Lyrics |
| Sub-pages | `/add-song`, `/edit-song` |
| API | `Song/GetSongs, GetSong, GetSongOptions, SaveSong, SaveSongCategory, UpdateSong, DeleteSong` |
| Legacy | `song-library`, `add-song-library[/:songId]`; MAPPING 8.9 |
| Notes | Categories are the Data Acquisition "Song Category" list (66) |

#### 63. Worship & Scheduling > Daily Reading
| Item | Detail |
|---|---|
| Route | `/daily-readings` |
| Status | Developed |
| Page type | Read only, since 2026-12-16 (owner decision): today's Mass readings from the Catholic Content widget |
| Main columns | none |
| Search and filters | none |
| Actions | Link Daily Readings (the website of the U.S. bishops) |
| Form (main fields) | none |
| Sub-pages | none (`/add-daily-reading` and `/edit-daily-reading` removed 2026-12-16) |
| API | none (the `DailyReading/*` actions are kept and not called) |
| Legacy | `daily-reading`, `add-daily-reading[/:ReadingId]`; MAPPING 8.11 |
| Notes | Until 2026-12-16 a list with an add and edit form of the parish's own readings; those rows stay in the database. Overlaps with the Acutis readings that 58 Parish Calendar shows (was Liturgy Calendar) |

### General

#### 65. General > General Settings
| Item | Detail |
|---|---|
| Route | `/general-settings` |
| Status | Developed |
| Page type | Settings form + Banner Images card |
| Main columns | Banner image thumbnails |
| Search and filters | n/a |
| Actions | Save, Cancel; Upload Banner Images, delete a banner |
| Form (main fields) | Prefix Settings: Id Format (automatic / manual), Family Id Starts With, Member Id Starts With, Staff Id Starts With, Baptism Id Starts With, Eucharist Id Starts With, Confirmation Id Starts With, Matrimony Id Starts With, Anointing Of The Sick Id Starts With, Bereavement Id Starts With (all optional since 2026-12-11, script 892: an empty field gives ids that are numbers only). Member Portal (script 885, 2026-12-10): Allow Family Head To Update Family Info, Allow Member To Update Contact (both off by default; off = the Family Profile and the member's My Profile are read only) |
| Sub-pages | None |
| API | `ParishSetting/GetSetting, SaveSetting, GetBanner, SaveBanner, DeleteBanner` |
| Legacy | `/general-settings`; MAPPING 1.2 |
| Notes | The registration link switch is on Registrations only since 2026-12-11 (`/registrations` Registration Link card, MAPPING 6.2; owner request, script 892) |

#### 127. Administration > Report Settings

| Item | Detail |
|---|---|
| Route | `/report-settings` |
| Status | Developed (2026-11-30; scripts 612 and 627 applied to the development database); certificate designer developed 2026-12-01 (script 642 applied to the development database 2026-12-02); browser-tested on the development database on 2026-12-02 (the Save of a sacrament choice not exercised; open items in `.claude/architecture/Parish/frontend.md`); template banner developed 2026-12-03 (script 673 applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live); not browser-tested); diocese templates and the banner in the template dialog developed 2026-12-14 (script 925 applied to the development database `optionccom_parish` on 2026-12-15 (not Pilot, Staging or Live); not browser-tested) |
| Page type | Settings in tabs (since 2026-12-02): one tab per sacrament certificate (Baptism Certificate, First Holy Communion Certificate, Confirmation Certificate, Holy Matrimony Certificate), opening on Baptism; each tab shows every template of that sacrament, built-in (Standard, Classic, Modern) and, since 2026-12-01, the parish's own, as small tiles (6 per row since 2026-12-03, 4 before; the selected template first and highlighted) with a preview picture (a parish template: its uploaded banner, else a placeholder) and the badges Selected, Default and Parish. Until 2026-12-02: one card per sacrament with picture cards and Save / Cancel, and a Parish Templates card with a grid below them |
| Main columns | n/a (tiles, no grid since 2026-12-02) |
| Search and filters | n/a |
| Actions | New Template (header, since 2026-12-01); per tile Use (saves the choice at once) and, since 2026-12-03, one "More" menu with Design and Edit (parish tile only), Copy (every tile) and Delete (parish tile only, with confirmation) (until 2026-12-03 separate icon buttons; Upload Banner in the menu from 2026-12-03 to 2026-12-14); a diocese tile (since 2026-12-14) offers only Use and Copy; all Read/Write only, a Read Only role sees the tiles without buttons |
| Form (main fields) | Template dialog (New / Copy / Edit): Template Name, Sacrament, Template To Copy, Description and, since 2026-12-14, the picture and a Banner Image drop zone (PNG or JPEG, at most 1 MB; a copy keeps the source's picture unless another image is chosen) with Remove Banner / Keep Banner in Edit (the Template Banner dialog of 2026-12-03 was removed) |
| Sub-pages | Certificate Designer `/report-settings-designer` (2026-12-01, Read/Write only: the DevExpress web report designer of one parish template, opened from New Template, Copy or Design) |
| API | `CertificateTemplate/GetCertificateTemplates, SaveCertificateTemplate, CreateCertificateTemplate, UpdateCertificateTemplate, DeleteCertificateTemplate, GetCertificateTemplateBanner` (the create and the update multipart since 2026-12-14; `UploadCertificateTemplateBanner` and `RemoveCertificateTemplateBanner` from 2026-12-03 to 2026-12-14); the designer posts to the Report API `/report/DXXRD`; the certificate pages of the reports read `CertificateTemplate/GetCertificateTemplateOptions` (their Template select; `GetSelectedCertificateTemplates` until 2026-12-01) |
| Legacy | none (new in Catholic Connect) |
| Notes | Three layouts per certificate since 2026-11-30 (Standard, Classic, Modern) and, since 2026-12-01, the parish's own designs; the Report API prints the chosen one (`Doc/Backend/SacramentCertificates.md` sections 4 and 5). The preview pictures show the DevExpress evaluation banner until they are rendered again on a licensed machine (section 6 there) |

#### 66. General > Data Acquisition
| Item | Detail |
|---|---|
| Route | `/data-acquisition` |
| Status | Developed |
| Page type | Tabbed lookup-list maintenance (list + modal) |
| Main columns | {Tab name}, Study Level (Program tab only), System, In Use |
| Search and filters | Tabs: Song Category, User Role, Study Level, Program, Occupation, Blogs & Forums Category, Blogs & Forums Tag (Song Category and Blogs tabs follow the role's menu); Search by name; Filter By Study Level (Program tab) |
| Actions | Add {Tab name}; row Edit, Delete (disabled for global/system rows and rows in use) |
| Form (main fields) | Modal: {Tab name} (name), Study Level (Program only) |
| Sub-pages | None |
| API | `SupportData/GetSupportData, GetSupportDataById, GetStudyLevelOptions, SaveSupportData, UpdateSupportData, DeleteSupportData` |
| Legacy | `/data-acquisition`; MAPPING 1.3 (0.15 duplicate `user-role` page Dropped) |
| Notes | Seven lookups in one page; Song Category also editable inline from 61 |

#### 87. General > Church Health > Survey
| Item | Detail |
|---|---|
| Route | `/surveys` |
| Status | Developed |
| Page type | List + Add/Edit form (Questions card) + Results page (stats, charts) |
| Main columns | Survey Name, Description, Questions, Responses, Status, Created On |
| Search and filters | Search by survey name; sort name, status, created |
| Actions | Add Survey, CSV export; row Edit (View), Results, Delete (deletes its questions) |
| Form (main fields) | Survey Details: Survey Name, Description, Active. Questions (after first save; dialog): Question, Field Type, Order, Answer Required, Options (Add Option / Remove Option); grid Order, Question, Field Type, Options, Required |
| Sub-pages | `/add-survey`, `/edit-survey`, `/survey-results` (Questions, Responses, Status cards; bar chart per choice question; text answers: Answer, Answered On) |
| API | `Survey/GetSurveys, GetSurvey, SaveSurvey, UpdateSurvey, DeleteSurvey, GetSurveyQuestions, GetSurveyQuestion, SaveSurveyQuestion, UpdateSurveyQuestion, DeleteSurveyQuestion, GetSurveyResults, GetSurveyTextAnswers` |
| Legacy | `view-survey-details`, `survey-Categories`; MAPPING 12.1 (results 12.2) |
| Notes | Survey (87) = author side; Survey Form (90) = answering side of the same surveys. Results anonymous (P71) |

#### 88. General > Church Health > Audit Report
| Item | Detail |
|---|---|
| Route | `/audit-report` |
| Status | Developed |
| Page type | Report (filters + stat cards + bar charts + grid) |
| Main columns | Year, Families, Baptisms, Confirmations, Matrimonies (per category chosen) |
| Search and filters | From Year, To Year (max 50 years), Category (All, Families, Baptisms, Confirmations, Matrimonies) |
| Actions | Show Report; CSV export of the table |
| Form (main fields) | n/a |
| Sub-pages | None |
| API | `AuditReport/GetAuditReport` |
| Legacy | `audit-report` (Highcharts stacked column); MAPPING 12.3 |
| Notes | Counted by registration and sacrament dates (P72). A report placed under General > Church Health rather than Reports |

#### 90. General > Church Health > Survey Form
| Item | Detail |
|---|---|
| Route | `/survey-form` |
| Status | Developed |
| Page type | List + answer form |
| Main columns | Survey Name, Description, Questions, Status (Answered {date} / Not Answered) |
| Search and filters | Search by survey name |
| Actions | Row Answer, or View (already answered, read only) |
| Form (main fields) | The survey's questions (choice or text, "Enter your answer"); Send, Cancel, Back |
| Sub-pages | `/answer-survey` |
| API | `SurveyResponse/GetOpenSurveys, GetSurveyForm, SaveSurveyResponse` |
| Legacy | `survey-questions`; MAPPING 12.2 |
| Notes | One response per user and survey, never changed (P71) |

### Reports

#### 70. Reports > General Reports > Custom Reports
| Item | Detail |
|---|---|
| Route | `/custom-reports` |
| Status | Developed |
| Page type | List + report builder + viewer + print page |
| Main columns | Code, Report Name, Report Type, Report Description, Columns, Created On |
| Search and filters | Search by report name or code; sort name, code, report type, created |
| Actions | Create Report (menu: Family / Member / Staff / Religious Orders Men / Religious Orders Women Report; Religious Men / Women until 2026-12-11, script 900 for the list search); row View, Edit, Delete. Viewer: Print (max 2,000 rows), Export To Excel (max 20,000), Edit, Back |
| Form (main fields) | Builder: Report Columns (catalogue by category, tick), Columns In Report (Move Up / Move Down / Remove Column), Report Data (Refresh Data preview), Save Report (Report Name, Report Description) |
| Sub-pages | `/add-custom-report`, `/edit-custom-report`, `/custom-report` (viewer), `/custom-report-print` |
| API | `CustomReport/GetCustomReports, GetCustomReport, GetCustomReportColumns, PreviewCustomReport, SaveCustomReport, UpdateCustomReport, DeleteCustomReport, RunCustomReport, PrintCustomReport, ExportCustomReport` |
| Legacy | `Custom-Report-Details`, `Custom-Report[/:ReportId/:TypeId]`, `view-Custom-Re...`; MAPPING 13.14, 13.15 |
| Notes | Whitelisted dynamic SQL (P73). Do not confuse with group 84 "Custom Report" (two fixed reports, 96/97) |

#### 71. Reports > General Reports > Mailing Labels
| Item | Detail |
|---|---|
| Route | `/mailing-labels` |
| Status | Developed |
| Page type | Generator (two selects -> printable label sheet) |
| Main columns | n/a (Avery 5160 label sheet) |
| Search and filters | Target (All Families, All Members, All Staff, All Clergy, All Religious Orders Men, All Religious Orders Women (All Religious Men / Women until 2026-12-11)); Label Format (To The [Family Name] Family; [First Name] [Last Name]; ... Only (No Address); To The [Family Name] Family (No Address); [Family Name] (No Address); family formats only for families/members) |
| Actions | Generate Labels (browser print; more than 3,000 refused) |
| Form (main fields) | n/a |
| Sub-pages | None |
| API | `MailingLabel/GetMailingLabels` |
| Legacy | `mailing-labels` (server PDF into a public folder); MAPPING 13.12 |
| Notes | P75 |

#### 72. Reports > General Reports > Birthday Reports
| Item | Detail |
|---|---|
| Route | `/birthday-report` |
| Status | Developed |
| Page type | Report (range filter + grid + print/export) |
| Main columns | Id, Member Name, Family Name, Date Of Birth, Mobile Number, Email |
| Search and filters | Date From, Date To (default this month; may cross the year), Show Report; Search by name, id or family |
| Actions | Print (`/report-print`), Export To Excel |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `MemberReport/GetBirthdays, PrintBirthdays, ExportBirthdays` |
| Legacy | `birthday-reports`; MAPPING 13.5 |
| Notes | Legacy tag 3 ("birthday" in View Tags) folded into this report (P77) |

#### 73. Reports > General Reports > Family Statistics
| Item | Detail |
|---|---|
| Route | `/family-statistics` |
| Status | Developed |
| Page type | Report (filters + 2 charts + grid + print/export) |
| Main columns | Month, New Families, Active Families, Inactive Families, Deleted Families, Transferred Families |
| Search and filters | Year (default this year); the Parish Or Mission Parish filter removed 2026-12-08, the report covers every family of the parish |
| Actions | Print, Export To Excel |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `ParishReport/GetFamilyStatisticsOptions, GetFamilyStatistics, PrintFamilyStatistics, ExportFamilyStatistics` |
| Legacy | `family-statistics` (fixed on 2023); MAPPING 13.6 |
| Notes | Charts "New Families" and "Active Families" |

#### 74. Reports > General Reports > Member Statistics
| Item | Detail |
|---|---|
| Route | `/member-statistics` |
| Status | Developed |
| Page type | Report (range filter + grid + print/export) |
| Main columns | Id, Member Name, Family Name, Email, Mobile Number, Date Of Birth, Registered Date, City, Status |
| Search and filters | Date From, Date To (default last six months), Show Report; Search by name, id or family |
| Actions | Print, Export To Excel |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `MemberReport/GetRegisteredMembers, PrintRegisteredMembers, ExportRegisteredMembers` |
| Legacy | `member-statistic`; MAPPING 13.7 |
| Notes | Despite the name, a list of members added in the range (no statistics). Overlaps 96 Parish Member Report (same row type `MemberListReportRow`, 96 adds DOB/gender/marital filters) |

#### 76. Reports > General Reports > Member Directories
| Item | Detail |
|---|---|
| Route | `/member-directory` |
| Status | Developed |
| Page type | Report (type select + grid + print/export) with family drill-down |
| Main columns | Members (Active/Inactive): Id, Member Name, Family Name, Gender, Marital Status, Mobile Number, Email, Date Of Birth, Status. Religious Men/Women: Name, Position, Mobile Number, Email, Date Of Birth. Clergy: Name, Position, Mobile Number, Email. Families: Id, Family Name, Head Of Family, Total Members, Home Phone, Registered Date |
| Search and filters | Directory (Active Members, Inactive Members, Religious Orders Men, Religious Orders Women (Religious Men / Women until 2026-12-11, also the print and export titles), Clergy, Families); Search by name / by family name or id |
| Actions | Print, Export To Excel; family row View Members |
| Form (main fields) | n/a |
| Sub-pages | `/directory-family` (Family Details: Family Id, Family Name, Head Of Family, Home Phone, Email, Registered Date, Status; members grid Id, Member Name, Relationship, Date Of Birth, Gender, Mobile Number, Email, Status), `/report-print` |
| API | `DirectoryReport/GetDirectory, PrintDirectory, ExportDirectory, GetDirectoryFamily` |
| Legacy | `member-directories` + six grids (`active-members`, `inactive-members`, `religious-brothers-det...` etc.), `familymember/:familyId`; MAPPING 13.10 |
| Notes | One page instead of seven routes (P77). Duplicates the People lists (`/members`, `/families`, `/religious-men`, `/religious-women`) in read-only report form |

#### 77. Reports > General Reports > Member Notes
| Item | Detail |
|---|---|
| Route | `/member-notes-report` |
| Status | Developed |
| Page type | Report (range filter + grid + print/export) |
| Main columns | Id, Member Name, Mobile Number, Note Date, Title, Notes |
| Search and filters | Date From, Date To (default last six months), Show Report; Search by name, id, family or title |
| Actions | Print, Export To Excel (whole note) |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `MemberReport/GetMemberNotes, PrintMemberNotes, ExportMemberNotes` |
| Legacy | `notes-report`; MAPPING 13.9 |
| Notes | Reads `Parish.MemberNote` (notes kept on the member form) |

#### 95. Reports > General Reports > Tags
| Item | Detail |
|---|---|
| Route | `/tags` |
| Status | Developed |
| Page type | Report (filters + grid + print/export) |
| Main columns | Ministry Name, Name, Person Type, Role, Date Of Joining, Date Of Exit, Status |
| Search and filters | Ministry Type (All / Council / Association / Community), Ministry (All or one); Search by name or ministry |
| Actions | Print, Export To Excel |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `ParishReport/GetMinistryOptions, GetMinistryMembers, PrintMinistryMembers, ExportMinistryMembers` |
| Legacy | `view-tags`; MAPPING 13.11 |
| Notes | Menu says "Tags" but the page title is "Ministry Members" (`MinistryMembersReportPage`); legacy tags 2/3 dropped, tag 6 = directory drill-down (P77). Overlaps 97 Parish Ministries (ministries vs their members) |

#### 79-83. Reports > Sacramental Reports > Baptism, Holy Eucharist, Confirmation, Matrimony, Bereavement And Funeral
| Item | Detail |
|---|---|
| Route | `/baptism-report` (79), `/eucharist-report` (80), `/confirmation-report` (81), `/matrimony-report` (82), `/funeral-report` (83) |
| Status | Developed |
| Page type | Report (range filter + grid + print/export), five near-identical pages |
| Main columns | Baptism: Baptism Id, Name, Family Name, Baptism Name, Father Name, Mother Name, Godparents, Date Of Birth, Baptism Date, Place, Minister, Register. Holy Eucharist: Holy Eucharist Id, Name, Family Name, Father Name, Mother Name, Holy Eucharist Date, First Reconciliation Date, Place, Minister, Register. Confirmation: Confirmation Id, Name, Family Name, Confirmation Name, Sponsor Name, Confirmation Date, Place, Minister, Register. Matrimony: Matrimony Id, Bridegroom, Bride, Marriage Date, First Witness, Second Witness, Place, Minister, Register. Funeral: Funeral Id, Name, Family Name, Date Of Death, Place Of Death, Cause Of Death, Burial Date, Burial Place, Minister, Register |
| Search and filters | Date From, Date To (default last twelve months; funeral on date of death), Show Report; Search by name or {sacrament} id (matrimony: bridegroom, bride or id) |
| Actions | Print (`/report-print`), Export To Excel (adds parents and register book reference columns) |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `SacramentReport/Get{Baptism,Eucharist,Confirmation,Matrimony,Funeral}Report`, `Print...Report`, `Export...Report` |
| Legacy | `baptism-report`, `eucharist-report`, `confirmation-report`, `marriage-report`, `burial-report`; MAPPING 13.17 |
| Notes | Page titles: Baptism Report, Holy Eucharist Report, Confirmation Report, Matrimony Report, Bereavement And Funeral Report. Overlap: the Sacramental Register lists (`/baptism` etc., features 9-15) already have a date-searchable grid with CSV export (`exportFileName="baptisms"`); these reports add range, print letterhead and Excel. No Anointing Of The Sick report (register 14 has none). Diocese portal reads the same tables for its own sacramental reports |

#### 96. Reports > Custom Report > Parish Member
| Item | Detail |
|---|---|
| Route | `/parish-member-report` |
| Status | Developed |
| Page type | Report (filters + grid + print/export) |
| Main columns | Id, Member Name, Family Name, Gender, Marital Status, Mobile Number, Date Of Birth, Registered Date, City, Status |
| Search and filters | Registered From, Registered To, Date Of Birth From, Date Of Birth To, Gender (All/Male/Female), Marital Status (All/Single/Married), Show Report; Search by name, id or family |
| Actions | Print, Export To Excel |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `MemberReport/GetParishMembers, PrintParishMembers, ExportParishMembers` |
| Legacy | `parish-member-custom-report`; MAPPING 13.13 |
| Notes | A fixed report, not a builder; "All" really means all (legacy sent male) |

#### 97. Reports > Custom Report > Parish Ministries
| Item | Detail |
|---|---|
| Route | `/parish-ministry-report` |
| Status | Developed |
| Page type | Report (filter + grid + print/export) |
| Main columns | Ministry Type, Ministry Name, Ministry Head, Date Established, Status, Active Members |
| Search and filters | Ministry Type (All / Council / Association / Community); Search by ministry name; sort kind, name, establishment date, status |
| Actions | Print, Export To Excel |
| Form (main fields) | n/a |
| Sub-pages | `/report-print` |
| API | `ParishReport/GetMinistries, PrintMinistries, ExportMinistries` |
| Legacy | `parish-ministries-custom-report`; MAPPING 13.13 |
| Notes | Same data as the three ministry lists (40/42/43) merged across kinds; commissions not migrated (P40) |

### Hidden, deferred and dropped Parish menu rows

Seed state = `IsActive` written by `054_Parish_ModuleFeature.sql` (MERGE) and then by `096_Parish_DroppedMenuFeatures.sql` (sets 0 for 25-29, 62, 75, 108, which 054 seeds as 1). **Drift:** on the dev DB `optionccom_parish` (2026-11-18) only 79 rows exist in `Parish.ModuleFeature` and these 27 rows are physically absent, although re-running 054 + 096 would recreate them as inactive (ids kept reserved). Either a cleanup outside the numbered scripts deleted them, or 054 on the dev DB is not the committed version; no script in `2.Script` deletes them. Rights rows (`Parish.ModuleRight`, FK to the feature) for these ids must also be absent there.

| Id | Menu (> child) | Seed state | Reason (docs) | Belongs to | Legacy main columns/fields (short) |
|---|---|---|---|---|---|
| 99 | Communication > E-Forms (`/e-forms`) | 0 (054) | Hand-over, no route `formcard` in legacy (P8, P9); MAPPING 0.13 Deferred | External eForms site (`CHMS.eForms`), integration deferred (D4) | No page; legacy fell to NoAccess |
| 22 | Community Impact (Giving) (`/giving`) | 0 (054) | EDV hand-over `donation` (P9); MAPPING 0.13 Deferred | Donor service (`Source/Frontend/donor`, Optionccom_ed) | Hand-over only (`EcoSystemAutoLogin`) |
| 23 | Event (`/events`) | 0 (054) | EDV hand-over `event` (P9); MAPPING 0.13 | Event service | Hand-over only |
| 24 | Volunteer (`/volunteers`) | 0 (054) | EDV hand-over `volunteer` (P9); MAPPING 0.13 | Legacy EDV Volunteer site (no service in this repo; `Volunteer` schema not migrated) | Hand-over only |
| 107 | Accounts & Payroll (group) | 0 (054) | Accounting block hidden in legacy; its child 108 is a top item here | Dropped, accounting (P51) | Group only |
| 108 | Budget (`/budget`) | 1 in 054, 0 by 096 | P51 (owner 2026-11-13), menu removed P65; MAPPING 11.7 | Dropped (P51/P65) | Stub: grid Budget Name, Budget Date, Income Categories, Planned Budget, Amount Received, Amount Pending, Total Annual Budget (empty array, no backend) |
| 25 | Facility Management (group) | 1 in 054, 0 by 096 | P51, P65; MAPPING section 10 | Dropped (P51/P65) | Group only |
| 26 | Facility Management > Buildings And Rooms (`/buildings-rooms`) | 0 by 096 | P51/P65; MAPPING 10.1 | Dropped | Building: Name, Description, Location, Available For Booking, Maintenance fields, image. Room: Room ID, Name, Type, Floor, Occupancy, Charges Per Day, ... |
| 27 | Facility Management > Assets (`/assets`) | 0 by 096 | P51/P65; MAPPING 10.2 | Dropped | Asset ID, Asset Name, Type, Chargeable, Charges Per Day, Location, Asset Manager, Maintenance, Financial Data (all varchar) |
| 28 | Facility Management > Request Form (`/facility-requests`) | 0 by 096 | P51/P65; MAPPING 10.3, 10.4 | Dropped | Grid: Facility Type, Facility, Date/Time From/To, Amount Payable, Requested On/By, Approved/Rejected On/By, Status |
| 29 | Facility Management > Maintenance (`/maintenance`) | 0 by 096 | P51/P65; MAPPING 10.5 | Dropped | Grid: Facility Type, Facility, Planned Date, Actual Date, Maintenance Cost, Maintenance Status |
| 35 | Ordained Priests (`/priests`) | 0 (054) | No legacy route (P8) | Dropped (dead); clergy live in Church Profile / Our Pastors and the Clergy directory | None |
| 41 | Commissions (`/commissions`) | 0 (054) | Routes commented out, feature deleted (P8, P40); MAPPING 7.5 | Dropped (dead) | Legacy `dbo.Commission` / `Commissioners` (unreachable) |
| 45 | Accounting (section header) | 0 (054) | Legacy hid it as not developed; P51 | Dropped (P51) | Header only |
| 46 | Accounting > Accounts (`/accounts`) | 0 (054) | P51; MAPPING 11.1 | Dropped | Account Name, Account Type, Balance, Begining Date, Default Category, Default Fund |
| 47 | Accounting > Categories (`/categories`) | 0 (054) | P51; MAPPING 11.2 | Dropped | Category Number, Category Name, Transaction Type, Default Fund, Category Status |
| 48 | Accounting > Funds (`/funds`) | 0 (054) | P51; MAPPING 11.3 | Dropped | Fund Name, Status |
| 49 | Accounting > Register Transaction (`/transactions`) | 0 (054) | P51; MAPPING 11.4 | Dropped | Account Name, Date, Ref/Num, Transaction Type, Description; splits Category, Fund, Note, Amount |
| 85 | Accounting > Transaction Summary (`/transaction-summary`) | 0 (054) | P51; MAPPING 11.5 | Dropped | Filters Account/Category/Fund/Date Range; grid Date, Account Name, Category Name, Fund Name, Debit, Credit |
| 50 | Accounting > Revenue (`/revenue`) | 0 (054) | No legacy route (P8); MAPPING 11.8 | Dropped (dead) | None |
| 51 | Accounting > Expenses (`/expenses`) | 0 (054) | No legacy route (P8); MAPPING 11.8 | Dropped (dead) | None |
| 52 | Accounting > Budgets (`/budgets`) | 0 (054) | No legacy route (P8); MAPPING 11.8 | Dropped (dead) | None |
| 53 | Accounting > Transferring Money (`/money-transfers`) | 0 (054) | No legacy route (P8); MAPPING 11.8 | Dropped (dead) | None |
| 54 | Accounting > Saved Payees (`/saved-payees`) | 0 (054) | Stub (list showed categories, save did nothing); P51; MAPPING 11.6 | Dropped | Payee Name, Phone, Email, Address, bank details (form only) |
| 55 | Accounting > Accounting Reports (`/accounting-reports`) | 0 (054) | No legacy route (P8); MAPPING 11.8 | Dropped (dead) | None |
| 62 | Worship & Scheduling > Mass Requests (`/mass-requests`) | 1 in 054, 0 by 096, deleted by 120, back by 148 | P51 (owner 2026-11-13), P65, reversed for 62 by O7 (2026-11-19); MAPPING 8.10 | Developed (Parish phase 14; `modules/mass-requests`) | Staff grid: User Type, Family Name, Member Name, Dedicated To, Intention, Email, Mobile Number, First/Second Choice Date, Approval Status, Date Of Response |
| 75 | Reports > General Reports > Mass Requests (`/mass-request-report`) | 1 in 054, 0 by 096, deleted by 120, back by 148 | P51, P65, reversed for 75 by O7 (2026-11-19); MAPPING 13.8 | Developed (Parish phase 14; `modules/reports`, scoped to the parish) | Family Name, Member Name, Dedicated To, Email, Mobile Number, Mass Intention, First/Second Choice Date (legacy ignored ParishId) |

### Simplification observations (Parish part 2)

- **Five ministry menu entries, three modules.** 40 Council, 42 Associations, 43 Communities are already one module (`modules/ministries/ministries`, `MINISTRY_KINDS`, identical columns `{Kind} Name / Establishment Date / Director / Active Members / Status`, identical form and Members card); only the backend tables differ (P63). They could be one "Ministries" page with a Council / Association / Community tab or type filter (the Parish Ministries report 97 and the Tags report 95 already use a Ministry Type select across the three). 44 Base Community (removed 2026-12-08) and 106 Programs use the same list/form shape (name, date, status, Activities row action) without members.
- **102 "Groups" is mislabelled:** the page is "My Ministries" (cards of the user's own councils/associations/communities, `modules/ministries/my-ministries`) and reuses the ministry form at `/edit-my-ministry`. A rename (or a "My Ministries" tab on the Ministries page) would remove confusion with "Groups And Associations" (legacy name of 42).
- **Activities in two places:** 98 Activities (the Church Activities list; its Calendar tab was removed on 2026-12-08, owner request, and every activity is on 58 Parish Calendar, which filters by category) and the Activities row action of 40/42/43/44/106 (`/parent-activities`) share `ActivitiesTable` and `ActivityFormPage`; the per-parent pages could become a filter of 98. Meetings (`/ministry-meetings`) are only reachable from row actions of 40/42/43 and Groups.
- **59 Planning And Setup group:** 92 Worship Services, 93 Templates and 89 Settings are one module (`worship-planner`); Templates is a filter of services flagged `Use As A Template`, Settings is 12 default times. 60 Teams And Roles is also the same module (the service form has its own Teams And Roles tab). Could collapse to one "Worship Planner" entry with tabs Services / Templates / Teams And Roles / Settings.
- **Three reading sources:** 58 Liturgy Calendar (Acutis readings, read only, also maintained in the `parish-acutis` app; since 2026-12-07 the Parish Calendar, which shows them among the parish's other entries) and 63 Daily Reading (the parish's own readings; since 2026-12-16 the Catholic Content Mass readings) are separate entries with overlapping meaning; one "Readings" page with a calendar and a "Parish Readings" tab would do.
- **Church Health group (67) mixes three things:** 87 Survey (authoring + results), 90 Survey Form (answering the same surveys) and 88 Audit Report (a statistics report). Survey and Survey Form could be one page with author/respondent views by right; Audit Report belongs under Reports.
- **General (64) entries:** 66 Data Acquisition is seven lookup lists in tabs (Song Category, User Role, Study Level, Program, Occupation, Blogs & Forums Category, Blogs & Forums Tag); Song Category is also editable inline from 61 and the Blogs lists belong to the Blogs/Forums pages. 65 General Settings registration-link switch is also on `/registrations`.
- **Three "custom report" entries:** 70 Custom Reports (real builder, `modules/custom-reports`) sits under General Reports, while group 84 "Custom Report" holds two fixed reports (96 Parish Member, 97 Parish Ministries) that are not custom at all. Moving 96/97 into General Reports and dropping group 84 removes the naming clash.
- **Eight General Reports (69) with overlaps:** 74 Member Statistics and 96 Parish Member Report return the same row type (`MemberListReportRow`) with different filters (one could be a filter preset of the other); 76 Member Directories re-lists the People pages; 95 "Tags" is actually Ministry Members (page title) and overlaps 97; 72 Birthday absorbed legacy tag 3. All 13 list reports share `RangeFilterForm`, `ReportActions` (Print, Export To Excel), `/report-print` and the one `reports` module, so a single "Reports" page with a report picker is feasible.
- **Sacramental Reports (78, ids 79-83)** are five near-identical pages (range + grid + Print/Excel, `SacramentReport` controller) duplicating the Sacramental Register lists (`/baptism` etc., CSV export already present); they could become a report view/export on each register page, or one page with a Sacrament select. Anointing Of The Sick has no report.
- **Menu cleanup:** 27 inactive rows (hand-overs 22/23/24/99, dead 35/41/50-53/55, accounting 45-49/54/85/107, P51/P65 drops 25-29/62/75/108) are kept in the seed only for id reservation, yet are already missing on the dev DB; decide whether to delete them in a numbered script (and keep ids reserved by comment) so seed and DB agree.

---

## Appendix D. Acutis portal: page details

App `Source/Frontend/parish-acutis` (port 5181), API `ParishAcutis` (gateway `/parish-acutis/api/v1/`). Menu = `ParishAcutis.ModuleFeature` (seed `Source/Database/2.Script/020_ParishAcutis_ModuleFeature.sql`). "Developed" below means: page built, `npm run check` passes, API checked end to end by the phase e2e script; no page has been clicked through in a browser yet (every phase is in **Testing**, `.claude/phases/ParishAcutis/PHASES.md`). Every list is a server-bound `DataTable` (paging, sort, search on the server) with row actions in the first column; a Read Only role sees no Add / Delete / Save (`useFeatureAccess`).

#### 1. Dashboard
| Item | Detail |
|---|---|
| Route | `/` |
| Status | Developed (placeholder content) |
| Page type | Landing page |
| Main columns (widgets) | Page header "Dashboard"; `WelcomeBanner` ("Choose a page from the menu to get started."); since 2026-11-30 count cards for the dioceses and the parishes: the total and one card per category, labelled per section (Active Diocese, Non - Active Diocese, Former Diocese, Temporarily Closed; Active Parish ...) from `Dashboard/GetDashboardSummary` |
| Search and filters | none |
| Actions | `My Profile` (`btnMyProfile`) -> `/profile` |
| Form (main fields) | none |
| Sub-pages | `/profile` |
| API | `Dashboard/GetDashboardSummary` |
| Legacy | `/acutis-main-dashboard` (`pages/dashboard/index.jsx`, only `<h3>Dashboard</h3>`); MAPPING 0.7 (Migrated), decision D-A8 "a simple landing page" |
| Notes | The My Profile button duplicates the header account menu entry `menuItemProfile`. Users and readings of the week are not counted |

#### 3. Administration > Diocese
| Item | Detail |
|---|---|
| Route | `/diocese-details` |
| Status | Developed (phase 3 Testing; Sign In added in phase 9) |
| Page type | List + Add/Edit form (separate routes) + read-only users sub-list (row action Sign In as the user) |
| Main columns | Diocese Code, Diocese Name, Start Date, Establishment Date, Bishop Name, Category, Mobile, Address, Email, Status (Active / Inactive; Inactive = Temporarily Closed) |
| Search and filters | search box "Search by code or name..." (prefix, server); `Category` select (`filterCustomersType`, "All Categories", then Active Diocese, Non - Active Diocese, Former Diocese, Temporarily Closed); every column sorts on the server |
| Actions | Toolbar: `Add Diocese` (`btnAddDiocese`), export (all rows, `exportAll`). Row: Edit (View for Read Only), Users, Sign In (Read/Write, hidden for a closed diocese: opens the Diocese portal in a new tab via a single-use transfer), Delete (disabled when in use; confirm "Delete Diocese") |
| Form (main fields) | Title "Diocese Details". **Basic Information**: Upload Diocese Logo (+ Remove Logo), Diocese Code, Diocese Name, Motto, Bishop Name (read only when it comes from the bishop's account, script 643), Start Date, Establishment Date (both optional), Category (dropdown `ddlCategory`, required: Active Diocese, Non - Active Diocese, Former Diocese, Temporarily Closed). **Contact Details**: Mobile Number, Phone (Landline), Diocese Email, Fax, Website. **Address Details**: Address (2 lines), City, Country, State (only when the country has states), Zip Code. **User Account** (diocese administrator, add only; since 2026-11-26 an edit neither shows nor sends it and the account is kept): First Name, Last Name, Gender, Email, Password, Confirm Password in one grid. Buttons Save, Cancel |
| Sub-pages | `/add-diocese-details`, `/edit-diocese-details`, `/diocese-users` (id in `location.state`) |
| API | `Diocese/GetDioceses`, `GetDiocese`, `GetDioceseOptions`, `SaveDiocese`, `UpdateDiocese` (multipart), `DeleteDiocese`, `GetLogo`, `GetDioceseUsers`, `CreateLoginTransfer`, `CreateUserLoginTransfer` (users page) |
| Legacy | `/diocese-details`, `/add-diocese-details/:dioceseId`, `/diocese-users/:id`; MAPPING 3.1 to 3.5 (3.6 closed history and 3.7 dead API Dropped) |
| Notes | Same data (`dbo.Diocese`) is edited by the Diocese portal's own "Diocese Details" page (`diocese/src/modules/diocese/diocese/DioceseFormPage`, edit-only for the signed-in diocese): two forms for one record. The administrator account is created inside the diocese form (no separate user screen for it). Open owner decision D-B6 (code settings of a new diocese) |

#### 4. Administration > Parish
| Item | Detail |
|---|---|
| Route | `/parish-details` |
| Status | Developed (phase 4 Testing; Sign In added in phase 9) |
| Page type | List with filter + Add/Edit form (separate routes) + read-only users sub-list (row action Sign In as the user) |
| Main columns | Parish Code, Parish (the name is a link to `/parish-users`), Diocese, Start Date, Establishment Date, Parish Priest, Category, Mobile Number, Address, Email, Status (Active / Inactive), Mission Parishes |
| Search and filters | search "Search by code or name..."; filter bar `Diocese` (`filterDiocese`, "All Dioceses") and `Category` (`filterCustomersType`, "All Categories", then Active Parish, Non - Active Parish, Former Parish, Temporarily Closed); every column but Mission Parishes sorts on the server |
| Actions | Toolbar: `Add Parish` (`btnAddParish`), export all. Row: Edit (View for Read Only), Users, Sign In (Read/Write; opens the Parish portal), Delete (disabled when in use; confirm "Delete Parish") |
| Form (main fields) | Title "Parish Details". **Basic Information**: Parish Code, Parish Name, Patron, Parish Priest (typed; read only when it comes from the Parish Priest set on the Parish portal, script 643), Diocese (read-only on edit), Start Date, Establishment Date (both optional), Category (dropdown `ddlCategory`, required: Active Parish, Non - Active Parish, Former Parish, Temporarily Closed), Upload Parish Logo. **Contact Details**: Mobile Number, Phone (Landline), Parish Email, Website. **Address Details**: Address, City, Country, State (when the country has states), Zip Code. **User Account** (parish administrator, add only; since 2026-11-26 an edit neither shows nor sends it and the account is kept): First Name, Last Name, Gender, Email, Password, Confirm Password in one grid. No Settings or Pastor And Clergy section since 2026-11-30 (the API keeps those fields). Save, Cancel |
| Sub-pages | `/add-parish-details`, `/edit-parish-details`, `/parish-users` |
| API | `Parish/GetParishes`, `GetParish`, `GetParishOptions`, `SaveParish`, `UpdateParish` (multipart), `DeleteParish`, `GetLogo`, `GetParishUsers`, `CreateLoginTransfer`, `CreateUserLoginTransfer` (users page) |
| Legacy | `/parish-details`, `/add-parish-details`, `/edit-parish-details/:parishId`, `/parish-users/:id`; MAPPING 4.1 to 4.5 (4.6 EDV access modal Deferred) |
| Notes | The Diocese portal also lists, adds and edits parishes (`diocese/src/modules/diocese/diocese/parishes`: ParishList, ParishForm, ParishImport, ParishProfile; columns Id, Name, Patron, Vicariate Name, Establishment Date, Parish Priest, City, Mobile Number) and the Parish portal has Parish Profile / Church Profile: three editors of `dbo.Parish`. Pastor and clergy are set only in the Diocese portal (the Acutis form no longer shows them, 2026-11-30). Owner decisions open: D-B6, parish e-mail. Category data: script 644 (2026-12-03) keeps the 11 active SMS dioceses and their parishes Active and sets every other diocese and parish Non - Active |

#### 5. Administration > User Details
| Item | Detail |
|---|---|
| Route | `/user-details` |
| Status | Developed (phase 1 Testing) |
| Page type | List + Add/Edit form (separate routes) |
| Main columns | Name, Email, Phone, Role, Status (Active / Inactive badge) |
| Search and filters | search "Search by name or email..."; sort on Name, Email, Role, Status. No role or status filter |
| Actions | Toolbar: `Add User`, export all. Row: Edit, Delete (confirm "Delete User") |
| Form (main fields) | Title "Add User Details" / "Edit User Details". **Basic Information**: Upload Image (+ Remove Photo), First Name, Middle Name, Last Name, Gender. **Contact Details**: Home Phone, Mobile Number, Work Phone. **Address Details**: Address (2 lines), City, Country, State, Zip Code. **User Account**: Email, User Role, Password / Confirm Password (add only), Status. Save, Cancel |
| Sub-pages | `/add-user-details`, `/edit-user-details` |
| API | `User/GetUsers`, `GetUser`, `SaveUser`, `UpdateUser` (multipart), `UpdateUserStatus`, `ResetUserPassword` (JSON, 2026-12-01), `DeleteUser`, `GetPhoto`, `GetRoles`; `Lookup/GetCountries`, `GetStates` |
| Legacy | `/user-details`, `/add-user-details[/:userId]`; MAPPING 1.1 to 1.4, 1.6 (1.7 unused Common APIs Dropped) |
| Notes | Only Acutis staff accounts (`ParishAcutis.UserDetails`, roles from `ParishAcutis.Role`). No password reset from the edit form (only the user's own Change Password / Forgot Password). Acutis roles are maintained on Role Details (`/role-details`, 2026-11-30) and on the Acutis Role tab of Data Acquisition (2026-12-02) |

#### 7. Settings > User Rights
| Item | Detail |
|---|---|
| Route | `/user-rights` |
| Status | Developed (phase 5 Testing; Parish portal added in phase 8) |
| Page type | Filter bar + rights tree editor (client-mode grid with radio buttons), bulk save |
| Main columns | Category, Main Menu, Sub-Menu, Access (radios Read/Write, Read Only, Deny; header rows have none; a group row sets all its children) |
| Search and filters | `Portal` (Acutis / Diocese / Parish, required); `Diocese` (Diocese portal only, searchable, server-bound, 25 per search; first option "All Dioceses": every live diocese and the rights a new diocese gets); `Parish` (Parish portal only, searchable, server-bound; first option "All Parishes": the default of every parish); `Role` (required, reloaded by portal and diocese / parish; only the global roles for All Dioceses / All Parishes) |
| Actions | Save (`btnSaveUserRights`, sends only the changed pages; for All Dioceses / All Parishes it asks first, `dlgSaveAllScope`), Cancel (drops unsaved choices). Locked rows: own role's User Rights row, Acutis Admin (role 1) on Acutis, Parish Admin (role 1) on the Parish User Rights row |
| Form (main fields) | none beyond the filter bar and the tree |
| Sub-pages | none. Opened from the "User Rights" row action of Data Acquisition (Acutis Role, Diocese Role tabs), the page starts on that portal and role (`location.state { portalId, roleId }`, 2026-12-02) |
| API | `UserRight/GetRightRoles`, `GetRights`, `SaveRights` (the diocese and parish selectors were removed on 2026-12-01: the Diocese and Parish portals are common places for the system roles) |
| Legacy | `/user-rights` (`UserRights.jsx`; legacy portals Diocese and Parish only, plus an optional Main Menu filter and a Filter button); MAPPING 5.1, 5.2 |
| Notes | The Diocese portal (`diocese/src/modules/administration/user-rights`) and the Parish portal (`parish/src/modules/administration/user-rights`) each have their own User Rights page over the same `Diocese.ModuleRight` / `Parish.ModuleRight` tables: the Acutis page is a super-set editor of them. The legacy Main Menu filter is not carried over. The own-role menu does not refresh after a save (next sign-in). The tree is listed in menu order (each sub-menu under its main menu, as the sidebar) on one page. For All Dioceses / All Parishes a page whose access differs between them has no access selected |

#### 8. Settings > Data Acquisition
| Item | Detail |
|---|---|
| Route | `/data-acquisition` |
| Status | Developed (phase 2 Testing; regression fixed in phase 8) |
| Page type | Tabbed lookup editor (one server-bound grid + Add/Edit modal `dlgSupportData`) |
| Main columns | Per tab (button row `navDataAcquisition`): **Acutis Role** (first tab since 2026-12-02): Acutis Role, System, In Use. **Diocese Role**: Diocese Role, System, In Use. **Parish Role**: Parish Role, System, In Use. **Country**: Country, System, In Use. **State**: State, Country, System, In Use |
| Search and filters | search "Search by name"; State tab only: `Filter By Country` (`filterCountry`, "All countries") |
| Actions | Toolbar: `Add {tab}` (e.g. "Add Diocese Role"). Row: Edit (disabled for System rows), Delete (disabled for System or In Use rows; confirm "Delete {tab}"); on the Acutis Role and Diocese Role tabs also **User Rights** (`menuItemUserRights`, for a role that can read User Rights): opens `/user-rights` on that portal (Acutis 1, Diocese 2) and role |
| Form (main fields) | Modal "Add / Edit {tab}": name (labelled with the tab; 50 for roles, 60 for country / state); State: Country (required) |
| Sub-pages | none (modal); `/user-rights` through the row action |
| API | `SupportData/GetSupportData`, `GetSupportDataById`, `SaveSupportData`, `UpdateSupportData`, `DeleteSupportData`, `GetCountryOptions`; Acutis Role tab: `Role/GetRoleList`, `GetRoleById`, `SaveRole`, `UpdateRole`, `DeleteRole` |
| Legacy | `/data-acquisition` (tree + grid + modal); MAPPING 2.1 to 2.3 |
| Notes | The Acutis Role tab edits the Acutis portal roles (the same list as Role Details, `/role-details`) and follows the rights of Role Details: it is hidden from a role that cannot read Role Details. The other roles are the **global** `dbo.Role` rows (RoleType 1 diocese, 2 parish, `DioceseId`/`ParishId` NULL, script 069). The Diocese portal's Data Acquisition "User Role" tab shows these global roles read-only next to the diocese's own roles, and the Parish portal adds parish-only roles: three screens over one table. Country / State here are the platform lists used by every form. **Open (2026-12-02):** the Parish Role tab has no User Rights action, because User Rights for the Parish portal lists only RoleType 0 global roles, not the RoleType 2 roles saved here; a database decision is needed (`.claude/architecture/ParishAcutis/database.md` section 5) |

#### 9. Settings > Liturgy Calendar
| Item | Detail |
|---|---|
| Route | `/liturgy-calendar` |
| Status | Developed (phase 6 / 7 Testing) |
| Page type | Calendar / Grid switch + detail popup + Add/Edit form + 4-step Excel import wizard |
| Main columns | Grid view: Date, Title, First Reading, Gospel (cut texts). Calendar view: month calendar (`MonthCalendar`, readings per day). Import step 3: rows table Row, Date, Title, Status; errors table Row, Column, Message |
| Search and filters | `Choose View` radios (Calendar default, Grid); Grid: search "Search by title...", `Filter By Date` range (`dtpReadingRange`), sort Date / Title (newest first) |
| Actions | Toolbar: `Import Reading`, `Add Reading` (Read/Write). Calendar: click a reading -> popup; click a free day -> Add with that date. Grid row: View, Edit, Delete (confirm "Delete Reading"). Popup "Liturgy Reading Details": Edit, Delete, Close. Import: Download Template, Back, Next, Save, Cancel |
| Form (main fields) | Title "Add Reading Details" / "Edit Reading Details", section **Reading Details**: Date, Title, First Reading, Psalms, Second Reading, Alleluia, Gospel, Day Of Special, Notes (First Reading, Alleluia, Gospel required; 20,000 chars). Import: Upload Reading Excel File (.xlsx, 2 MB), Total Rows / Valid Rows / Rows With Errors, Rows To Save |
| Sub-pages | `/add-liturgy-calendar`, `/edit-liturgy-calendar`, `/import-reading` |
| API | `LiturgyReading/GetCalendar`, `GetReadings`, `GetReading`, `SaveReading`, `UpdateReading`, `DeleteReading`, `GetTemplate`, `ImportValidate`, `ImportCommit` |
| Legacy | `/liturgy-calendar`, `/add-liturgy-calendar[/:liturgyId]`, `/import-reading` (routed in the legacy but **not** in the legacy Acutis menu; added to the menu as feature 9 by script 020); MAPPING 6.1 to 6.6 |
| Notes | Content, not a setting: it sits under "Settings" only because it was appended to the menu. The Parish portal shows the same readings read-only (since 2026-12-07 in its Parish Calendar, `parish/src/modules/worship-and-scheduling/parish-calendar`, menu feature 58, `ParishCalendar/GetParishCalendar` and `LiturgyCalendar/GetLiturgyCalendar`; before in `liturgy-calendar`), and the Parish portal also has a separate `daily-readings` module. Saint of the day (6.7) Deferred |

### Legacy Acutis menus not in the new portal

All 8 rows of the legacy menu (`acutis.ModuleFeatures`: Dashboard, Administration, Diocese, Parish, User Details, Settings, User Rights, Data Acquisition) are kept; Liturgy Calendar was added. What the legacy app had that is not a new page:

| Legacy menu / page | Legacy route | Status | Reason (from docs) |
|---|---|---|---|
| Dashboard (route renamed) | `/acutis-main-dashboard` | Moved to `/` | Empty `<h3>` page; D-A8 simple landing page (MAPPING 0.7) |
| Profile (header menu) | `/user-profile` | Moved to `/profile` (not a menu item) | MAPPING 1.5 |
| Forgot / Reset password forms (inside the login page) | `/` and `/?UserID=&Time=` | Moved to `/forgot-password`, `/reset-password` | MAPPING 7.4 (built phase 9; mail leaves only when SMTP values are set) |
| Saint of the day view | none (`SaintOftheDayView.jsx`, template menu "saint-of-the day") | Deferred | D-C3: data in another database (`optionccom.Content`) edited by another application (MAPPING 6.7) |
| EDV access modal (parish grid) | none (modal) | Deferred | D-B3 / D4: external integration, cursor and password copy to be redesigned (MAPPING 4.6) |
| Diocese closed history | inside the diocese form | Dropped | B DEC-9: closed flag only; legacy table had 0 rows (MAPPING 3.6) |
| Diocese users list API `DioceseInfo/GetDioceseUsersList` | none | Dropped | Never called (MAPPING 3.7) |
| `Common/GetStateDetails`, `GetParishBydioceseId`, `GetMissionParishByparishId`, `GetCommunitiesById` | none | Dropped | Not called by the Acutis app (MAPPING 1.7) |
| Excel / PDF export of grids, print page | `/datatable-pdf-print` | Dropped (replaced by the shared CSV export) | Not requested (A 11.14, MAPPING 7.3) |
| Theme customizer, RTL, skins, semi-dark, monochrome, content width, navbar / footer type, header search / messages / notifications | shell | Dropped | D-C5 / C D-C12 (MAPPING 7.2) |
| Static template menu `menuItems.js` (Diocese-portal template; shown on mobile / horizontal menu, incl. "liturgy-calender", "saint-of-the day") | shell | Dropped | Defect S-14; the menu now comes only from the API (Inventory A 5.2, C 1) |
| No-access / 404 pages | `*`, `pages/404.jsx` | Replaced by the shared Not Found | MAPPING 0.8 |
| User Rights "Main Menu" filter and "Filter" button | `/user-rights` | Dropped (whole tree loads by portal + role) | not found as an explicit decision; Inventory A 3 F-3.5 lists its defects |
| Sign-In icon on the users pages | `/diocese-users/:id`, `/parish-users/:id` | Moved to the Diocese / Parish list row action "Sign In" (the administrator, phase 9); since 2026-12-14 the users pages have a "Sign In" row action again, as the user of the row (owner request, script 924) | MAPPING 3.4 / 3.5 / 4.4 / 4.5 |

### Pages outside the menu

| Route | Page | Reached from | API |
|---|---|---|---|
| `/login` | Sign in (shared) | public | `Authentication/SignIn` |
| `/forgot-password` | "Forgot Password": Email, Cancel, Send Reset Link (neutral answer) | login page | `Authentication/ForgotPassword` |
| `/reset-password?token=` | "Reset Password": New Password, Confirm Password, Cancel, Reset Password | link in the mail | `Authentication/ResetPassword` |
| `/profile` | "Profile": Account Information (photo, name, e-mail, role), read-only Personal Details (First / Middle / Last Name, Gender, Email, Mobile Number, Work Phone, Home Phone, Address Line 1 / 2, City, State, Country, Zip Code), Change Password card (Current Password, New Password, Confirm Password; Cancel, Change Password) | header account menu `menuItemProfile`, Dashboard `My Profile` | `Authentication/GetProfile`, `GetMyPhoto`, `ChangePassword` |
| `/add-diocese-details`, `/edit-diocese-details` | Diocese form | Diocese list | see card 3 |
| `/diocese-users` | "Diocese Users": diocese name, read-only list Name, Role, Email, Active, Locked, Administrator; search by name or email; export; `Back To Diocese Details`; row action Sign In (`menuItemSignInDioceseUser`, Read/Write only, disabled for an inactive or locked user: opens the Diocese portal as that user in a new tab, 2026-12-14) | Diocese row "Users" | `Diocese/GetDioceseUsers`, `CreateUserLoginTransfer` |
| `/add-parish-details`, `/edit-parish-details` | Parish form | Parish list | see card 4 |
| `/parish-users` | "Parish Users": same columns as Diocese Users (Name, Role, Email, Active, Locked, Administrator); `Back To Parish Details`; shows every live account of the parish (D-B7); row action Sign In (`menuItemSignInParishUser`, Read/Write only, disabled for an inactive or locked user: opens the Parish portal as that user, 2026-12-14) | Parish row "Users" or the parish name link | `Parish/GetParishUsers`, `CreateUserLoginTransfer` |
| `/add-user-details`, `/edit-user-details` | User form | User Details list | see card 5 |
| `/add-liturgy-calendar`, `/edit-liturgy-calendar` | Reading form | Liturgy Calendar (toolbar, free day, popup, grid row) | see card 9 |
| `/import-reading` | "Import Readings" 4-step wizard | Liturgy Calendar `Import Reading` | see card 9 |
| `*` | Not Found (shared) | any unknown route | none |

### Simplification observations (Acutis)

- **Diocese and Parish are the same page twice.** Both lists share the shape (Id, Name, Start Date, Establishment Date, Mobile, Address, Email + row Edit / Users / Sign In / Delete) and both forms have the same sections (Basic Information with logo, address, contact, User Account with the administrator's name, gender, e-mail and password). One "Directory" page with Diocese / Parish tabs (or a diocese -> parishes drill-down, using the Parish list's existing Diocese filter) would remove a menu item and a duplicated form layout.
- **Three user lists with near-identical grids.** `/diocese-users` and `/parish-users` have the identical columns (Name, Role, Email, Active, Locked, Administrator) and are read-only (a Sign In row action each since 2026-12-14); `/user-details` (Name, Email, Phone, Role, Status) is the editable Acutis staff list. The two read-only pages could be one "Users" tab inside the diocese / parish record (or one users page with a Diocese / Parish scope), and the parish-name link in the Parish list duplicates the "Users" row action.
- **Administrator account is edited inside the organisation form.** The User Account sections of the Diocese and Parish forms are a second user editor (with its own password rules) next to User Details; the diocese / parish users pages cannot edit anyone. Consider moving the administrator to the users tab (Add / Reset Password there) so there is one way to manage an account.
- **Overlap with the Diocese portal.** `dbo.Diocese` is also edited by the Diocese portal's "Diocese Details" page, and parishes are listed, created, imported and profiled in the Diocese portal (`diocese/src/modules/diocese/parishes`), with pastor and clergy changeable only there (the Acutis edit form shows them read-only). Decide which portal owns each field (e.g. Acutis = create / close / delete / administrator, Diocese portal = profile and clergy) and make the other read-only.
- **Liturgy Calendar is content filed under Settings.** It was not in the legacy menu and was appended as feature 9 after User Rights and Data Acquisition. Move it to its own "Content" (or "Liturgy") section; the Parish portal already consumes it read-only (`parish/.../parish-calendar` since 2026-12-07, before `liturgy-calendar`) and also has a separate `daily-readings` module, so the platform has two reading displays to reconcile. Saint of the day (deferred) would belong in the same section.
- **User Rights edits three portals.** The Acutis page manages Acutis, Diocese and Parish rights, while the Diocese and Parish portals each have their own User Rights page over the same tables. Either keep Acutis as the only cross-portal editor (and limit the portal pages to their own diocese / parish) or drop the Diocese / Parish options here; today the same right can be changed from two places.
- **Data Acquisition roles overlap with the Diocese and Parish portals.** The Diocese Role / Parish Role tabs edit the global `dbo.Role` rows that the Diocese portal's "User Role" tab lists read-only beside its own diocese roles (and the Parish portal adds parish roles). Country and State are platform-wide lists. Acutis roles (`ParishAcutis.Role`, used by User Details and User Rights) had no maintenance tab; since 2026-12-02 the Acutis Role tab here closes that gap (beside Role Details, so two screens edit the Acutis roles).
- **Dashboard is empty.** Only a welcome banner, a "No Data Yet" card and a `My Profile` button that duplicates the header's Profile entry. Either give it counts (dioceses, parishes, Acutis users, readings this month) or drop it and land on Diocese.
- **Small inconsistencies to tidy:** the Diocese list's API supports a closed filter that the page does not expose; column wording differs between lists ("Mobile" in Diocese vs "Mobile Number" in Parish, "Diocese Name" vs "Parish"); the Data Acquisition grid is the only list without export.
- **Two sections with three items each:** "Administration" (Diocese, Parish, User Details) and "Settings" (User Rights, Data Acquisition, Liturgy Calendar). With Diocese + Parish merged and Liturgy moved out, the menu could be Dashboard / Directory / Users / Content (Liturgy) / Settings (User Rights, Data Acquisition).

> **Virtual Store Phase A (2026-11-26, scripts 578 and 579).** Row 119 **Store Inventory** (Admin, Pastor, Staff Read/Write) carries the stock ledger. The Read/Write page now has the tabs Dashboard, Items, Categories, Inventory (119) and Store Settings (118, a tab again, not `/store-settings`); Master Stock Update is removed.

> **Virtual Store Phase B (2026-11-26, scripts 580 to 582, built on the owner's proposed defaults).** Three tab rights, each a child row of 117 with a route marker and not drawn in the sidebar (like 118 and 119): **120 Store Sales** (`/virtual-store/sales`; Admin, Pastor, Staff Read/Write), **121 Store Returns And Refunds** (`/virtual-store/returns`; Admin, Pastor Read/Write) and **122 Store Financial Reports** (`/virtual-store/reports`; Admin, Pastor Read/Write). The Read/Write page now has the tabs Dashboard, Items, Categories, Inventory (119), Receipts (120: the receipt list; since 2026-11-27 no New Sale, and the sales settings are in Store Settings), Returns (121: Returns, New Return), Reports (122: Daily Sales, Item Sales, Payment Summary) and Store Settings (118); each tab shows only when the role has its right. The receipt prints on `/store-receipt-print`.

> **Virtual Store Phase C (2026-11-26, scripts 583 to 585, built on the owner's proposed defaults).** Two more tab rights, each a child row of 117 with a route marker and not drawn in the sidebar: **123 Store Orders** (`/virtual-store/orders`; Admin, Pastor, Staff Read/Write) and **124 Store Shopping** (`/virtual-store/shop`; Admin, Pastor, Staff, Associate Pastor, Assistant Pastor, Member Read/Write; a member's writes are limited to the caller's own rows). The member area has the tabs Shop, My Cart, My Orders, My Receipts and My Returns (124; My Cart shows when ordering is on). The Read/Write page gains the tab Orders (123: Order Queue alone since 2026-11-27; order settings are in Store Settings). Ordering is a setting that is off by default.

> **Virtual Store Phase E (2026-11-26 and 27, scripts 588 to 593).** One more tab right, a child row of 117 with a route marker, not drawn in the sidebar: **125 Store Delivery** (`/virtual-store/delivery`; Admin, Pastor, Staff Read/Write). The Read/Write page gains the tab **Delivery** (125: Delivery Queue and Delivery Zones), between Orders and Returns. Delivery Zones are saved with 125; the delivery setting is in Store Settings, sub-tab Orders And Delivery (118). Members choose Pickup or Delivery in My Cart and follow a delivery in My Orders (right 124).

> **Virtual Store Phase D (2026-11-27, script 594).** One more tab right, a child row of 117 with a route marker, not drawn in the sidebar: **126 Store Online Payment** (`/virtual-store/payments`; Admin and Pastor Read/Write, Staff Read Only). The Read page gains the tab **Payments** (126: Payment Queue, Payment Report; the payment settings are in Store Settings since 2026-11-27), between Delivery and Returns. A refund needs 126 Read/Write and 121. Members choose Pay Online Now in My Cart (right 124), pay on the provider's hosted page and come back to the page `/virtual-store/payment-return` (a route of the module, not a menu row). Built, `npm run check` passes, not checked in a browser. Detail: `Doc/Backend/VirtualStorePhaseD.md` section 18.

> **Role Details added to the Acutis portal (2026-11-30, script 636).** `ParishAcutis.ModuleFeature` 17 "Role Details" (`/role-details`, a top item of the Administration section right after User Details; Read/Write for role 1 Acutis Admin, every other role through User Rights). The page lists, adds, renames and deletes the Acutis roles; a role's menu and access rights are set on User Rights and the role is given to a user on User Details.

> **Rosary and Novenas (2026-12-09).** Two more tabs on the Prayer page (feature 131), Rosary and Novenas, visible with a right on 131; no new menu row and no new right. Script `862_Parish_Rosary_Novena.sql` is not yet applied and not tested against a database (`.claude/architecture/Parish/pages.md`).

> **Bible Readings (2026-12-09).** A third tab on the Prayer page (feature 131), Bible Readings, visible with a right on 131 (the plan checkbox needs write); no new menu row and no new right. Script `863_Parish_Bible_Readings.sql` is not yet applied and not tested against a database (`.claude/architecture/Parish/pages.md`).

> **Today and Catholic Resources (2026-12-09).** Two more tabs on the Prayer page (feature 131): Today (now the first and default tab) and Catholic Resources, visible with a right on 131; no new menu row and no new right. Script `864_Parish_Today_Resources.sql` is not yet applied and not tested against a database (`.claude/architecture/Parish/pages.md`).

> **Livestream & Videos (2026-12-09).** One more tab on the Prayer page (feature 131), Livestream & Videos (livestream, recorded homilies, faith formation videos and Eucharistic Adoration sign-up), visible with a right on 131 (sign-up and watched status need write); the Today tab gains Livestream and Adoration tiles; no new menu row and no new right. Script `865_Parish_Livestream_Adoration.sql` is not yet applied and not tested against a database (`.claude/architecture/Parish/pages.md`).

> **Prayer Content (2026-12-10).** New menu row 132 "Prayer Content" (child of 131, route `/prayer-content`, default Read and Write roles 1, 6, 7, 11, 12) and a staff tab Prayer Content on the Prayer page, shown with a right on 132 (Add, Edit and Delete need write): livestream events, videos and adoration hours. Slice 5b (2026-12-10) adds five more tabs inside it: daily readings, reading plans, novenas, liturgical days and resources (script `867_Parish_PrayerContent_Manage2.sql`, same feature 132, no new menu row). Slice 6 (script `868_Parish_PrayerGaps.sql`, not yet applied) adds a Rosary Gatherings section and the row actions Go Live (livestream events), Members (novenas) and Adorers (adoration hours), still no new menu row. Script `866_Parish_PrayerContent_Manage.sql` is not yet applied and not tested against a database (`.claude/architecture/Parish/pages.md`).


- 2026-12-10 (owner request): the Prayer Content administration is split. Daily Readings, Reading Plans and Liturgical Days stay on the Prayer page (Prayer Content tab, feature 132); Livestream & Videos (two tabs: Livestream Events, Videos), Adoration Hours, Novenas, Rosary Gatherings and Resources are menus of their own under Worship & Scheduling: `Parish.ModuleFeature` 133 to 137 (script `870_Parish_ModuleFeature_PrayerContentMenus.sql`, written, not applied), routes `/prayer-livestream-videos`, `/prayer-adoration-hours`, `/prayer-novenas`, `/prayer-rosary-gatherings`, `/prayer-resources` (`modules/communication/prayer-content/pages`, `prayerContentRoutes`). The API still checks feature 132; the script copies its rights to the new rows. `navIcons.ts` gained Clock, Cross, ExternalLink and Flame.


- 2026-12-10 (owner request): the Prayer Requests moderation (staff list, hide/show, close, Mass intention, delete) is now a tab of New Registrations (`/registrations`, `registrations/pages/RegistrationListPage.tsx`), shown to a role with a right on feature 130 (`/prayer-requests`) and written with that right; the Prayer Administration view of the Prayer page keeps Prayer Chain and Prayer Content. No script or API change.


- 2026-12-11 (owner request): the Prayer Administration view of the Prayer page is removed (Prayer Chain tab, Prayer Content tab with Daily Readings, Reading Plans and Liturgical Days, the Prayer Administration / Member Prayer switch, the routes `/prayer-requests` and `/prayer-content`); `/prayer` is the member page only. Deleted: PrayerContentTab, DailyReading*, ReadingPlan*, LiturgicalDay* partials and modals (prayer-content), PrayerChainTab and PrayerChainMemberModal (prayer-requests). The five Worship & Scheduling menus (features 133 to 137) and the Prayer Requests tab of New Registrations stay. The API endpoints, hooks, services and rows 130 and 132 are unchanged.


- 2026-12-11 (owner request): Reading Plans is a menu of its own again under Worship & Scheduling (`/prayer-reading-plans`, feature 138, script 876, not yet applied; rights copied from 132; icon ListChecks): `ReadingPlansPage`, `ReadingPlansSection` (table: title, dates, passages, status; Add, Edit, Delete) and `ReadingPlanModal` (plan data plus passages in reading order, add and remove) in `modules/communication/prayer-content`. Daily Readings and Liturgical Days still have no admin screen. Parish app only.

- 2026-12-22 (owner request): the Worship & Scheduling pages Novenas, Resources, Reading Plans, Adoration Hours and Livestream Events (`modules/communication/prayer-content`) are redesigned with summary tiles, filters and cards (Novenas grouped by Ongoing / Upcoming / Completed, Resources as a library with All / Church-Wide / Parish tabs, Reading Plans as cards with a status filter from the plan dates, Adoration Hours as one card per date and location with a CSV Export, Livestream Events with a stage badge and its own pager). The Members action on Novenas and the adorers roster on Adoration Hours are removed from these pages. No menu row, right, script or API change. Lists load at most 100 rows, so tiles and filters count the loaded rows (`.claude/architecture/Parish/pages.md`).
