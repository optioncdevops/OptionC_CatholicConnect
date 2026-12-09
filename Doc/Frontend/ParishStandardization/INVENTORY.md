# Parish Portal page inventory and Diocese mapping

Generated from the source of `Source/Frontend/parish/src/modules` on 2026-11-24. Signals (cards, sections, grid, dialogs, tabs) are read from each page file; "gap" is what the code shows against the Diocese pattern, not a visual verdict. Routes are the page files of each module (every module registers its list, add/edit and view routes through its `routes/index.tsx`).

Totals: 136 route-level pages in 57 modules, 92 partials (dialogs, drawers, tables and sections used by those pages).

By kind: Details / view 27, Add / edit form 38, List 38, Report 22, Public / sign-in 7, Dashboard 1, Import 3.

| Module | Parish page | Kind | Diocese reference | Signals | Current gap in code | Status |
|---|---|---|---|---|---|---|
| activities | ActivitiesPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| activities | ActivityFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| activities | ParentActivitiesPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| announcements | AnnouncementFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| announcements | AnnouncementListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| anointing | AnointingFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| anointing | AnointingListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| archived-members | ArchivedMemberListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid no, dialogs 0, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| audit-report | AuditReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| authentication | ForgotPasswordPage | Public / sign-in | diocese `authentication` pages (AuthShell) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| authentication | LoginPage | Public / sign-in | diocese `authentication` pages (AuthShell) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| auto-login | AutoLoginPage | Public / sign-in | diocese `authentication` pages (AuthShell) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| baptism | BaptismCertificatePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| baptism | BaptismFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| baptism | BaptismListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| base-communities | BaseCommunityFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| base-communities | BaseCommunityListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| cfr-launch | CfrLaunchPage | Public / sign-in | diocese `authentication` pages (AuthShell) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| church-profile | DiocesePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 3, sections 0, grid no, dialogs 0, tabs no | 3 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Restyled 2026-11-25 with SectionPanel and Sections (like Parish 360 View) |
| church-profile | VicariatePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 4, sections 0, grid no, dialogs 0, tabs no | 4 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Restyled 2026-11-25 with SectionPanel and Sections (like Parish 360 View) |
| circulars | CircularFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 2 (secondary, in Files), sections 5 (Details, Content, Publishing, Audience, Files), grid yes (4 columns), dialogs 2, tabs no | - | Redesigned 2026-11-26 (owner request): 4 fields to a row, files queued and uploaded by Save on add and edit; visual check pending |
| circulars | CircularListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| circulars | CircularViewPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 2, sections 0, grid no, dialogs 1, tabs no | 2 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Matches Diocese detail pages (checked in code and against the redone 360 View) |
| confirmation | ConfirmationCertificatePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| confirmation | ConfirmationFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| confirmation | ConfirmationListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| connect-cards | ConnectCardFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| connect-cards | ConnectCardListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| connect-cards | ConnectCardViewPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 2, sections 0, grid no, dialogs 0, tabs no | 2 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Matches Diocese detail pages (checked in code and against the redone 360 View) |
| custom-reports | CustomReportFormPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 4, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| custom-reports | CustomReportListPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| custom-reports | CustomReportPrintPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| custom-reports | CustomReportViewPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| daily-readings | DailyReadingFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| daily-readings | DailyReadingListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| dashboard | DashboardPage | Dashboard | diocese `dashboard/DashboardPage` (cards, PageToolbar) | cards 0, sections 0, grid no, dialogs 0, tabs no | replaced banner, stat tiles and list cards with Diocese card language | Done (visual check: light, dark, empty, restricted) |
| data-acquisition | DataAcquisitionListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| eucharist | EucharistCertificatePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| eucharist | EucharistFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| eucharist | EucharistListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| events | EventFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 7 (Files holds three secondary sections: Banner, Gallery Images, Flyer), grid 4 columns, dialogs 3 (remove banner, image, flyer), tabs no | - | 2026-11-26: four fields to a row; files queued on add and edit and sent by Save; visual check pending |
| events | EventListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| events | EventViewPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 3, sections 0, grid no, dialogs 0, tabs no | 3 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Matches Diocese detail pages (checked in code and against the redone 360 View) |
| families | BulkEditFamiliesPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| families | FamilyFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 4, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| families | FamilyHistoryPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| families | FamilyListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| family-import | FamilyImportPage | Import | diocese `staff` import / `data-acquisition` (single panel, steps) | cards 3, sections 0, grid no, dialogs 2, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| funeral | FuneralCertificatePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| funeral | FuneralFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| funeral | FuneralListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| general-settings | GeneralSettingPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| institutions | InstitutionFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| institutions | InstitutionListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| liturgy-calendar | LiturgyCalendarPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| mass-requests | MassRequestFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| mass-requests | MassRequestListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| mass-schedule | MassChurchListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| mass-schedule | MassScheduleFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| mass-schedule | MassScheduleManagePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 2, grid no, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| mass-schedule | MassScheduleViewPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| matrimony | MatrimonyCertificatePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| matrimony | MatrimonyFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| matrimony | MatrimonyListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| meetings | MeetingFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| meetings | MeetingPrintPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| meetings | MinistryMeetingsPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| members | MemberFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 11, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| members | MemberListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 2, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| ministries | MinistryFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| ministries | MinistryListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| mission-parishes | MissionParishFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Removed 2026-12-08 (owner request: no mission parish screens in the Parish app) |
| mission-parishes | MissionParishListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Removed 2026-12-08 (owner request: no mission parish screens in the Parish app) |
| my-ministries | MyMinistriesPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| my-ministries | MyMinistryMeetingPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 1, sections 0, grid yes, dialogs 0, tabs no | no standard page header | Inherits foundation; page-level change pending |
| my-ministries | MyMinistryPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 4, sections 0, grid no, dialogs 0, tabs no | 4 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Matches Diocese detail pages (checked in code and against the redone 360 View) |
| news | NewsFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 5 (Details, Content, Publishing, Audience, Files; files queued and sent by Save, 2026-11-26), grid 4 columns, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| news | NewsListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| news | NewsViewPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 1, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| newsletters | NewsletterFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 3, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| newsletters | NewsletterListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| newsletters | NewsletterViewPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 1, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| notifications | NotificationListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| our-pastors | OurPastorsPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| parish-360 | Parish360Page | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | SectionPanel, 7 Sections, 3 FigureTiles | Redesigned 2026-11-25 in the form-page panel style (hairline sections, light), then polished (icon tiles, descriptions, empty states) | Visual check pending |
| parish-profile | ParishFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 4, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| parish-profile | ParishPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 6, sections 0, grid no, dialogs 0, tabs no | 6 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Restyled 2026-11-25 with SectionPanel and Sections (like Parish 360 View) |
| pastor-message | PastorMessagePage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| placeholder | ComingSoonPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 1, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| posts | PostFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| posts | PostListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| posts | PostViewPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 2, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| profile | ProfilePage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 2, sections 0, grid no, dialogs 1, tabs no | 2 cards: same as the Diocese detail pages (PageHeader, stacked PrimaryCards of Facts); no change | Matches Diocese detail pages (checked in code and against the redone 360 View) |
| programs | ProgramFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| programs | ProgramListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| public-registration | PublicRegistrationPage | Public / sign-in | diocese `authentication` pages (AuthShell) | cards 0, sections 0, grid no, dialogs 0, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| registrations | MySacramentRequestsPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| registrations | RegistrationListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid no, dialogs 0, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| registrations | SacramentRequestFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| religious-people | ReligiousPeopleListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| religious-people | ReligiousPersonFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 9, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | BaptismReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | BirthdayReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | ConfirmationReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | DirectoryFamilyPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 1, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | EucharistReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | FamilyStatisticsPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | FuneralReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | MailingLabelsPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | MassRequestReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | MatrimonyReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | MemberDirectoryPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | MemberNotesReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | MemberStatisticsPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | MinistryMembersReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | ParishMemberReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | ParishMinistriesReportPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| reports | ReportPrintPage | Report | diocese `reports` pages (filter bar, DataTable, export) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Print page: no header by design |
| sacrament-import | SacramentImportPage | Import | diocese `staff` import / `data-acquisition` (single panel, steps) | cards 3, sections 0, grid no, dialogs 2, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| songs | SongFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| songs | SongListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| staff | StaffFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 8, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| staff | StaffListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 2, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| staff-import | StaffImportPage | Import | diocese `staff` import / `data-acquisition` (single panel, steps) | cards 3, sections 0, grid no, dialogs 2, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| survey-form | AnswerSurveyPage | Public / sign-in | diocese `authentication` pages (AuthShell) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| survey-form | SurveyFormListPage | Public / sign-in | diocese `authentication` pages (AuthShell) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| surveys | SurveyFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| surveys | SurveyListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| surveys | SurveyResultsPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| user-rights | UserRightPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 0, grid yes, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| worship-planner | TeamsRolesPage | Details / view | diocese `parishes/ParishProfilePage` (one information panel) | cards 0, sections 0, grid no, dialogs 0, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| worship-planner | WorshipServiceFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 0, grid no, dialogs 0, tabs yes | - | Inherits foundation; no page-level gap found in code; visual check pending |
| worship-planner | WorshipServiceListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| worship-planner | WorshipSettingsPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 1, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| worship-planner | WorshipTeamFormPage | Add / edit form | diocese `vicariates` / `priests` form pages (one FormPanel, sticky footer) | cards 0, sections 2, grid no, dialogs 0, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |
| worship-planner | WorshipTemplateListPage | List | diocese `vicariates` / `parishes` list pages (DataTable, filters, action column first) | cards 0, sections 0, grid yes, dialogs 1, tabs no | - | Inherits foundation; no page-level gap found in code; visual check pending |

## Partials per module (dialogs, drawers, grids, sections)

| Module | Partials |
|---|---|
| activities | 2 |
| announcements | 1 |
| archived-members | 2 |
| base-communities | 2 |
| circulars | 3 |
| connect-cards | 2 |
| custom-reports | 1 |
| dashboard | 2 |
| data-acquisition | 1 |
| events | 1 |
| families | 2 |
| family-import | 3 |
| general-settings | 1 |
| institutions | 2 |
| liturgy-calendar | 1 |
| mass-requests | 1 |
| mass-schedule | 5 |
| matrimony | 1 |
| meetings | 4 |
| members | 2 |
| ministries | 2 |
| my-ministries | 2 |
| news | 1 |
| newsletters | 3 |
| parish-360 | 1 |
| posts | 2 |
| profile | 2 |
| public-registration | 5 |
| registrations | 6 |
| religious-people | 7 |
| reports | 3 |
| sacrament-import | 1 |
| songs | 1 |
| staff | 3 |
| staff-import | 1 |
| surveys | 3 |
| worship-planner | 10 |
