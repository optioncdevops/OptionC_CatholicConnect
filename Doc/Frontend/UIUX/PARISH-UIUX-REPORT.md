# Parish UI/UX standardization report (2026-12-08)

Branch `dev_event_theme_design`. Scope: `Source/Frontend/parish` only. Reference apps: Event (EventGive), Donor, Parish-Acutis, Congregation and Diocese, with `DIOCESE-UIUX-REPORT.md` as the reference report. Change log entry: `IMPLEMENTATION-CHANGELOG.md`, "2026-12-08: Parish brought to the Diocese / Parish-Acutis / Congregation look". Nothing was committed, pushed, merged or deployed.

## A. Summary

| Item | Value |
|---|---|
| Status | Implemented; `npm run check` passes; not browser-verified (no test sign-in) |
| Modules reviewed | 19 (administration, authentication, auto-login, cfr-launch, church-health, communication, dashboard, ministries, parish-360, parish, people, placeholder, profile, public-registration, registrations, reports, sacramental-register, virtual-store, worship-and-scheduling) |
| Routed pages reviewed | 156 |
| Shared files aligned | 28 changed, 1 new (`ui/modalLayout.ts`) |
| Page and partial files changed | 79 |
| Confirmation dialogs migrated | 84 (every `<ConfirmDialog>` in the app) |
| Pages moved into one page panel | 4 (News View, Newsletter View, Post View, Mass Schedule Manage) |
| Backend, API, database, routes, permissions | Not changed |

## B. References, git history and the issues found

- **Git history.** Recent branch commits aligned Diocese, Parish-Acutis and Congregation but left Parish's shared `src/app` on an older copy:
  - `2684fb16` Save/Cancel order
  - `88fdd8a8` and `45ae14ed` UI consistency
  - `203a6613` layouts
- **Reference choice.** Diocese, Parish-Acutis and Congregation share one code family. A shared file that is identical in all three is treated as the standard. Event, Donor and Job Portal each carry their own theme and code, so they were used for the look only.
- **Issues found in Parish:**
  1. 28 shared files were older than the standard: the table, pagination, row actions, form controls, date picker, layout, title band, page panel, cards, alerts, buttons, dialogs, modal, tooltip, unsaved-changes guard and date formats.
  2. The confirmation dialogs had three problems:
     - They were Title Case statements ("X Will Be Deleted. This Cannot Be Undone.").
     - They named people: members, staff, sacrament subjects and Mass requesters.
     - Some had no tone.
  3. The view pages showed loose primary cards outside a page panel. Mass Schedule Manage showed "Places" twice: a section wrapped a card of the same name.
- **Already standard (no change needed):**
  - Row actions are in the theme primary colour, in the order View, Edit, ..., Delete, under an "Actions" header.
  - Dates show as MM/DD/YYYY through `dateFormat.ts`.
  - Add buttons sit on the right of the title band.
  - Back buttons sit in the title band.
  - Footers show Save, then Cancel. This order was kept by your decision (see F).

## C. Changes by area

| Area | Change | Files |
|---|---|---|
| Shared components | Copied from Diocese, the standard. Each Parish-only line was checked first and turned out to be an older version, not a Parish feature. The copy brings: compact table rows and header tooltips; the `fitDialog` table; pagination; row actions in the primary colour; checkbox and radio alignment; the date picker and its mask; the header and sidebar (`AppLayout`, which still shows the parish name in the organisation chip); the title band; the page panel; the cards; the compact modal (`modalLayout.ts`); the No / Yes dialog with `recordName` and `tone`; the tooltip; the date helpers | 29 under `src/app` |
| Confirmation dialogs | Every message now reads "Are you sure to <verb> this <Record>?" in sentence case, and keeps every consequence the old text gave ("This cannot be undone.", "Its members are deleted too."). The record title, file name, code or date moves to `recordName`. No person's name or email appears. Tones: delete and remove are danger; archive, withdraw, replace and discard changes are warning; restore and reopen are success; import, acknowledge and publish are primary. Titles, ids, labels and handlers are unchanged | 76 page and partial files |
| Page panels | The News, Newsletter and Post views now follow the Diocese view page: one `PagePanel` holding `SecondaryCard`s, with the gallery and attachments at the secondary level. Mass Schedule Manage holds the schedule and the places in one panel, and the duplicate "Places" wrapper is gone | 4 pages |
| Not changed on purpose | Sign-in and auto-login, the dashboard, Parish 360, the liturgy calendar, print and certificate pages, the tabbed Virtual Store and Report Settings, the Survey Results charts, Parish branding, and Parish-only features (the parish name chip, Diocese badges on shared news) | - |

### Modified files

Shared (`Source/Frontend/parish/src/app/`):

- `components/dataTable/DataTable.tsx`
- `components/dataTable/DataTablePagination.tsx`
- `components/dataTable/RowActions.tsx`
- `components/formControls/CheckboxGroup.tsx`
- `components/formControls/CommonCheckbox.tsx`
- `components/formControls/CommonRadio.tsx`
- `components/formControls/FileDropzone.tsx`
- `components/formControls/Form.tsx`
- `components/formControls/FormRequiredNote.tsx`
- `components/formControls/RadioGroup.tsx`
- `components/formControls/pickers/DatePicker.tsx`
- `components/formControls/pickers/dateInputMask.ts`
- `components/layout/AppLayout.tsx`
- `components/layout/Fact.tsx`
- `components/layout/PageHeader.tsx`
- `components/layout/PagePanel.tsx`
- `components/layout/StatCard.tsx`
- `components/layout/primitives.tsx`
- `components/ui/Alert.tsx`
- `components/ui/Button.tsx`
- `components/ui/Card.tsx`
- `components/ui/ConfirmDialog.tsx`
- `components/ui/IconButton.tsx`
- `components/ui/Modal.tsx`
- `components/ui/Tooltip.tsx`
- `components/ui/UnsavedChangesDialog.tsx`
- `hooks/useUnsavedChangesGuard.tsx`
- `utilities/dateFormat.ts`
- `components/ui/modalLayout.ts`

Modules (`Source/Frontend/parish/src/modules/`):

- `administration/data-acquisition/pages/DataAcquisitionListPage.tsx`
- `administration/general-settings/pages/partials/BannerImagesCard.tsx`
- `administration/report-settings/pages/partials/CertificateTemplateBannerModal.tsx` (removed on 2026-12-14: the banner moved into the template dialog)
- `administration/report-settings/pages/partials/CertificateTemplateList.tsx`
- `administration/user-rights/pages/UserRightPage.tsx`
- `church-health/surveys/pages/SurveyListPage.tsx`
- `church-health/surveys/pages/partials/SurveyQuestionsCard.tsx`
- `communication/announcements/pages/AnnouncementListPage.tsx`
- `communication/circulars/components/CircularAttachmentsCard.tsx`
- `communication/circulars/components/CircularStatusDialog.tsx`
- `communication/circulars/pages/CircularListPage.tsx`
- `communication/circulars/pages/CircularViewPage.tsx`
- `communication/circulars/pages/partials/CircularFileCard.tsx`
- `communication/connect-cards/pages/ConnectCardListPage.tsx`
- `communication/connect-cards/pages/partials/GalleryImagesCard.tsx`
- `communication/events/components/EventFlyerCard.tsx`
- `communication/events/components/EventGalleryCard.tsx`
- `communication/events/pages/EventListPage.tsx`
- `communication/events/pages/partials/EventBannerCard.tsx`
- `communication/news/components/NewsAttachmentsCard.tsx`
- `communication/news/components/NewsGalleryCard.tsx`
- `communication/news/pages/NewsListPage.tsx`
- `communication/news/pages/NewsViewPage.tsx`
- `communication/news/pages/partials/NewsBannerCard.tsx`
- `communication/newsletters/pages/NewsletterListPage.tsx`
- `communication/newsletters/pages/NewsletterViewPage.tsx`
- `communication/newsletters/pages/partials/NewsletterCoverCard.tsx`
- `communication/newsletters/pages/partials/NewsletterIssueFileCard.tsx`
- `communication/notifications/pages/NotificationListPage.tsx`
- `communication/posts/pages/PostListPage.tsx`
- `communication/posts/pages/PostViewPage.tsx`
- `ministries/activities/pages/partials/ActivitiesTable.tsx`
- `ministries/base-communities/pages/BaseCommunityListPage.tsx`
- `ministries/meetings/pages/partials/AttachmentsCard.tsx`
- `ministries/meetings/pages/partials/MeetingsTable.tsx`
- `ministries/ministries/pages/MinistryListPage.tsx`
- `ministries/ministries/pages/partials/MinistryMembersCard.tsx`
- `ministries/programs/pages/ProgramListPage.tsx`
- `parish/institutions/pages/InstitutionDetailPage.tsx`
- `parish/institutions/pages/InstitutionListPage.tsx`
- `parish/institutions/pages/partials/SupportingParishesTab.tsx`
- `parish/mission-parishes/pages/MissionParishListPage.tsx`
- `people/archived-members/pages/partials/ArchivedMembersTable.tsx`
- `people/archived-members/pages/partials/ArchivedStaffTable.tsx`
- `people/families/pages/BulkEditFamiliesPage.tsx`
- `people/families/pages/FamilyListPage.tsx`
- `people/family-import/pages/FamilyImportPage.tsx`
- `people/members/pages/MemberListPage.tsx`
- `people/members/pages/partials/NotesCard.tsx`
- `people/religious-people/pages/ReligiousPeopleListPage.tsx`
- `people/religious-people/pages/partials/PhotoCard.tsx`
- `people/staff-import/pages/StaffImportPage.tsx`
- `people/staff/pages/StaffListPage.tsx`
- `people/staff/pages/partials/NotesCard.tsx`
- `profile/pages/ProfilePage.tsx`
- `profile/pages/partials/SignatureCard.tsx`
- `reports/custom-reports/pages/CustomReportListPage.tsx`
- `sacramental-register/anointing/pages/AnointingListPage.tsx`
- `sacramental-register/baptism/pages/BaptismListPage.tsx`
- `sacramental-register/confirmation/pages/ConfirmationListPage.tsx`
- `sacramental-register/eucharist/pages/EucharistListPage.tsx`
- `sacramental-register/funeral/pages/FuneralListPage.tsx`
- `sacramental-register/matrimony/pages/MatrimonyListPage.tsx`
- `sacramental-register/sacrament-import/pages/SacramentImportPage.tsx`
- `virtual-store/pages/partials/DeliveryZonesTab.tsx`
- `virtual-store/pages/partials/StaffCategoriesTab.tsx`
- `virtual-store/pages/partials/StaffItemsTab.tsx`
- `virtual-store/pages/partials/StoreItemPhotosCard.tsx`
- `worship-and-scheduling/daily-readings/pages/DailyReadingListPage.tsx`
- `worship-and-scheduling/mass-requests/pages/MassRequestListPage.tsx`
- `worship-and-scheduling/mass-schedule/pages/MassScheduleManagePage.tsx`
- `worship-and-scheduling/mass-schedule/pages/partials/MassPlacesCard.tsx`
- `worship-and-scheduling/songs/pages/SongListPage.tsx`
- `worship-and-scheduling/worship-planner/pages/WorshipServiceListPage.tsx`
- `worship-and-scheduling/worship-planner/pages/WorshipTemplateListPage.tsx`
- `worship-and-scheduling/worship-planner/pages/partials/RehearsalsCard.tsx`
- `worship-and-scheduling/worship-planner/pages/partials/ServiceItemsCard.tsx`
- `worship-and-scheduling/worship-planner/pages/partials/WorshipRolesCard.tsx`
- `worship-and-scheduling/worship-planner/pages/partials/WorshipTeamsTable.tsx`

## D. Shared component impact

- Every Parish page renders through the aligned shared files. So every page now has the compact table, the title band, the compact modal, the No / Yes dialog, the date picker and the US date formats.
- **F-15 (shared code is byte-identical across apps).** Across the 29 files:
  - Parish is now identical to Diocese.
  - Parish-Acutis differs in 3 files and Congregation in 4. Those are app-specific branches that already existed; this change did not touch them.
  - Event, Donor and Job Portal differ in 25 to 29 files, because each carries its own theme. That divergence existed before; it is recorded in `.claude/architecture/Platform/frontend.md`.
- No other app was changed.
- The confirmation dialog API is backward-compatible: `answers` defaults to No / Yes, and `recordName` and `tone` are optional.

## E. Validation

| Check | Result |
|---|---|
| `npm run check` in `Source/Frontend/parish` (`tsc -b`, `eslint --max-warnings 0`, `vite build`) | Passed, with no errors and no warnings. The build still notes that some chunks are larger than 700 kB (CertificateDesigner and the DevExpress viewer); that note predates this change |
| Diff review | In the dialogs, only `message`, `recordName` and `tone` changed. CRLF line endings are kept. No import, handler, state or route changed |
| Cross-app | No other app was touched. The F-15 comparison is in D |
| Browser | **Not performed.** There is no test sign-in for the Parish app here, and using real accounts or production data is not allowed. No Parish screenshots were taken |
| Light and dark themes, responsive layout | Not checked in Parish. The changed components are the same ones that were browser-checked for Diocese |

## F. Blockers, decisions, pending items and git status

- **Blocker.** Browser validation needs a Parish test account on a local or staging API.
- **Decision (yours).** The footer order stays Save, Cancel, as in every other app. The brief's "Cancel | Save" was not applied.
- **Decisions confirmed by the owner (2026-12-08):**
  1. The Circular "Publish Again" dialog stays primary, as in Diocese. The brief's tone rule would make it success.
  2. The Family delete dialog shows no family name, because family names are surnames.
  3. The Mass Request delete identifies the request by its first-choice date. The requester's name was dropped.
  4. The Data Acquisition delete has no record name, as in Diocese.
- **Pending:**
  - A browser pass in light and dark themes at 360, 768, 1280 and 1440 px wide, with screenshots.
  - A look at the remaining pages with loose cards, which Diocese also keeps: MyMinistryMeeting, StoreItemDetails and DirectoryFamily.
- **Git status.** Everything is uncommitted on `dev_event_theme_design`:
  - 29 shared files, one of them new.
  - 79 module files.
  - This report, the change log and the architecture notes.

  The earlier uncommitted shared-file changes in the working tree were kept and built on.

## G. Page coverage

| S.No. | Module | Page / Component | Reference Application / Pattern | Existing Issue | Changes Implemented | Code Validation | Browser Validation | Status | Remarks |
|---|---|---|---|---|---|---|---|---|---|
| 1 | administration | DataAcquisitionListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | administration/data-acquisition/pages |
| 2 | administration | GeneralSettingPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in BannerImagesCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | administration/general-settings/pages |
| 3 | administration | CertificateDesignerPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | administration/report-settings/pages |
| 4 | administration | ReportSettingsPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in CertificateTemplateList updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | administration/report-settings/pages |
| 5 | administration | UserRightPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | administration/user-rights/pages |
| 6 | authentication | ForgotPasswordPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | authentication/pages |
| 7 | authentication | LoginPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | authentication/pages |
| 8 | auto-login | AutoLoginPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | auto-login/pages |
| 9 | cfr-launch | CfrLaunchPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | cfr-launch/pages |
| 10 | church-health | AuditReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | church-health/audit-report/pages |
| 11 | church-health | AnswerSurveyPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | church-health/survey-form/pages |
| 12 | church-health | SurveyFormListPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | church-health/survey-form/pages |
| 13 | church-health | SurveyFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in SurveyQuestionsCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | church-health/surveys/pages |
| 14 | church-health | SurveyListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | church-health/surveys/pages |
| 15 | church-health | SurveyResultsPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | church-health/surveys/pages |
| 16 | communication | AnnouncementFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | communication/announcements/pages |
| 17 | communication | AnnouncementListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/announcements/pages |
| 18 | communication | CircularFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in CircularAttachmentsCard, CircularFileCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/circulars/pages |
| 19 | communication | CircularListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone; dialogs in CircularStatusDialog updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/circulars/pages |
| 20 | communication | CircularViewPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone; dialogs in CircularAttachmentsCard, CircularStatusDialog updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/circulars/pages |
| 21 | communication | ConnectCardFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in GalleryImagesCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/connect-cards/pages |
| 22 | communication | ConnectCardListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/connect-cards/pages |
| 23 | communication | ConnectCardViewPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | communication/connect-cards/pages |
| 24 | communication | EventFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in EventFlyerCard, EventGalleryCard, EventBannerCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/events/pages |
| 25 | communication | EventListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/events/pages |
| 26 | communication | EventViewPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in EventFlyerCard, EventGalleryCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/events/pages |
| 27 | communication | NewsFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in NewsAttachmentsCard, NewsGalleryCard, NewsBannerCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/news/pages |
| 28 | communication | NewsListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/news/pages |
| 29 | communication | NewsViewPage | Diocese | Title Case statement dialogs naming the record or person; content in loose cards outside a page panel | Content moved into one PagePanel with secondary cards (Diocese view-page pattern); dialogs in NewsAttachmentsCard, NewsGalleryCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/news/pages |
| 30 | communication | NewsletterFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in NewsletterCoverCard, NewsletterIssueFileCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/newsletters/pages |
| 31 | communication | NewsletterListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/newsletters/pages |
| 32 | communication | NewsletterViewPage | Diocese | Title Case statement dialogs naming the record or person; content in loose cards outside a page panel | Content moved into one PagePanel with secondary cards (Diocese view-page pattern) | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/newsletters/pages |
| 33 | communication | NotificationListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/notifications/pages |
| 34 | communication | PastorMessagePage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | communication/pastor-message/pages |
| 35 | communication | PostFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | communication/posts/pages |
| 36 | communication | PostListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/posts/pages |
| 37 | communication | PostViewPage | Diocese | Title Case statement dialogs naming the record or person; content in loose cards outside a page panel | Content moved into one PagePanel with secondary cards (Diocese view-page pattern); comment delete dialog wording updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | communication/posts/pages |
| 38 | dashboard | DashboardPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | dashboard/pages |
| 39 | ministries | ActivitiesPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in ActivitiesTable updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/activities/pages |
| 40 | ministries | ActivityFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | ministries/activities/pages |
| 41 | ministries | ParentActivitiesPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in ActivitiesTable updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/activities/pages |
| 42 | ministries | BaseCommunityFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | ministries/base-communities/pages |
| 43 | ministries | BaseCommunityListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/base-communities/pages |
| 44 | ministries | MeetingFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in AttachmentsCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/meetings/pages |
| 45 | ministries | MeetingPrintPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | ministries/meetings/pages |
| 46 | ministries | MinistryMeetingsPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in MeetingsTable updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/meetings/pages |
| 47 | ministries | MinistryFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in MinistryMembersCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/ministries/pages |
| 48 | ministries | MinistryListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/ministries/pages |
| 49 | ministries | MyMinistriesPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | ministries/my-ministries/pages |
| 50 | ministries | MyMinistryMeetingPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | ministries/my-ministries/pages |
| 51 | ministries | MyMinistryPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | ministries/my-ministries/pages |
| 52 | ministries | ProgramFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | ministries/programs/pages |
| 53 | ministries | ProgramListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | ministries/programs/pages |
| 54 | parish-360 | Parish360Page | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish-360/pages |
| 55 | parish | DiocesePage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/church-profile/pages |
| 56 | parish | VicariatePage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/church-profile/pages |
| 57 | parish | InstitutionDetailPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone; dialogs in SupportingParishesTab updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | parish/institutions/pages |
| 58 | parish | InstitutionFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/institutions/pages |
| 59 | parish | InstitutionListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | parish/institutions/pages |
| 60 | parish | MissionParishFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/mission-parishes/pages |
| 61 | parish | MissionParishListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | parish/mission-parishes/pages |
| 62 | parish | OurPastorsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/our-pastors/pages |
| 63 | parish | ParishFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/parish-profile/pages |
| 64 | parish | ParishPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/parish-profile/pages |
| 65 | parish | ReligiousCongregationsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | parish/religious-congregations/pages |
| 66 | people | ArchivedMemberListPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in ArchivedMembersTable, ArchivedStaffTable updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/archived-members/pages |
| 67 | people | BulkEditFamiliesPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/families/pages |
| 68 | people | FamilyFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | people/families/pages |
| 69 | people | FamilyHistoryPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | people/families/pages |
| 70 | people | FamilyListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/families/pages |
| 71 | people | FamilyImportPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/family-import/pages |
| 72 | people | MemberFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in NotesCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/members/pages |
| 73 | people | MemberListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/members/pages |
| 74 | people | ReligiousPeopleListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/religious-people/pages |
| 75 | people | ReligiousPersonFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in PhotoCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/religious-people/pages |
| 76 | people | StaffImportPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/staff-import/pages |
| 77 | people | StaffFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in NotesCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/staff/pages |
| 78 | people | StaffListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | people/staff/pages |
| 79 | placeholder | ComingSoonPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | placeholder/pages |
| 80 | profile | ProfilePage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone; dialogs in SignatureCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | profile/pages |
| 81 | public-registration | PublicRegistrationPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | public-registration/pages |
| 82 | registrations | MySacramentRequestsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | registrations/pages |
| 83 | registrations | RegistrationListPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | registrations/pages |
| 84 | registrations | SacramentRequestFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | registrations/pages |
| 85 | reports | CustomReportFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/custom-reports/pages |
| 86 | reports | CustomReportListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | reports/custom-reports/pages |
| 87 | reports | CustomReportPrintPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/custom-reports/pages |
| 88 | reports | CustomReportViewPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/custom-reports/pages |
| 89 | reports | BaptismCertificateReportPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 90 | reports | BaptismReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 91 | reports | BirthdayReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 92 | reports | ConfirmationCertificateReportPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 93 | reports | ConfirmationReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 94 | reports | DirectoryFamilyPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 95 | reports | EucharistReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 96 | reports | FamilyStatisticsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 97 | reports | FuneralReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 98 | reports | HolyCommunionCertificateReportPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 99 | reports | InstitutionComplianceReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 100 | reports | InstitutionReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 101 | reports | MailingLabelsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 102 | reports | MassRequestReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 103 | reports | MatrimonyCertificateReportPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 104 | reports | MatrimonyReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 105 | reports | MemberDirectoryPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 106 | reports | MemberNotesReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 107 | reports | MemberStatisticsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 108 | reports | MinistryMembersReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 109 | reports | ParishMemberReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 110 | reports | ParishMinistriesReportPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 111 | reports | ReportPrintPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | reports/reports/pages |
| 112 | sacramental-register | AnointingFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/anointing/pages |
| 113 | sacramental-register | AnointingListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | sacramental-register/anointing/pages |
| 114 | sacramental-register | BaptismCertificatePage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/baptism/pages |
| 115 | sacramental-register | BaptismFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/baptism/pages |
| 116 | sacramental-register | BaptismListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | sacramental-register/baptism/pages |
| 117 | sacramental-register | ConfirmationCertificatePage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/confirmation/pages |
| 118 | sacramental-register | ConfirmationFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/confirmation/pages |
| 119 | sacramental-register | ConfirmationListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | sacramental-register/confirmation/pages |
| 120 | sacramental-register | EucharistCertificatePage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/eucharist/pages |
| 121 | sacramental-register | EucharistFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/eucharist/pages |
| 122 | sacramental-register | EucharistListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | sacramental-register/eucharist/pages |
| 123 | sacramental-register | FuneralCertificatePage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/funeral/pages |
| 124 | sacramental-register | FuneralFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/funeral/pages |
| 125 | sacramental-register | FuneralListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | sacramental-register/funeral/pages |
| 126 | sacramental-register | MatrimonyCertificatePage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/matrimony/pages |
| 127 | sacramental-register | MatrimonyFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | sacramental-register/matrimony/pages |
| 128 | sacramental-register | MatrimonyListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | sacramental-register/matrimony/pages |
| 129 | sacramental-register | SacramentImportPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | sacramental-register/sacrament-import/pages |
| 130 | virtual-store | StoreInventoryPrintPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 131 | virtual-store | StoreItemDetailsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 132 | virtual-store | StoreItemFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in StoreItemPhotosCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | virtual-store/pages |
| 133 | virtual-store | StoreItemPrintPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 134 | virtual-store | StoreItemStaffDetailsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 135 | virtual-store | StorePackingSlipPrintPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 136 | virtual-store | StorePaymentReturnPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 137 | virtual-store | StoreReceiptPrintPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 138 | virtual-store | StoreSettingsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | virtual-store/pages |
| 139 | virtual-store | VirtualStorePage | Diocese | Title Case statement dialogs naming the record or person | dialogs in StaffCategoriesTab, StaffItemsTab updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | virtual-store/pages |
| 140 | worship-and-scheduling | DailyReadingFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/daily-readings/pages |
| 141 | worship-and-scheduling | DailyReadingListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/daily-readings/pages |
| 142 | worship-and-scheduling | LiturgyCalendarPage | Diocese | None beyond the shared components | Specialised layout (print, sign-in, dashboard, calendar, tabs or charts) kept on purpose; inherits the aligned shared components | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/liturgy-calendar/pages |
| 143 | worship-and-scheduling | MassRequestFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/mass-requests/pages |
| 144 | worship-and-scheduling | MassRequestListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/mass-requests/pages |
| 145 | worship-and-scheduling | MassChurchListPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/mass-schedule/pages |
| 146 | worship-and-scheduling | MassScheduleFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/mass-schedule/pages |
| 147 | worship-and-scheduling | MassScheduleManagePage | Diocese | Title Case statement dialogs naming the record or person; content in loose cards outside a page panel | Content moved into one PagePanel with secondary cards (Diocese view-page pattern), duplicate Places wrapper removed; schedule delete dialog wording updated; dialogs in MassPlacesCard updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/mass-schedule/pages |
| 148 | worship-and-scheduling | MassScheduleViewPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/mass-schedule/pages |
| 149 | worship-and-scheduling | SongFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/songs/pages |
| 150 | worship-and-scheduling | SongListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/songs/pages |
| 151 | worship-and-scheduling | TeamsRolesPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in WorshipRolesCard, WorshipTeamsTable updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/worship-planner/pages |
| 152 | worship-and-scheduling | WorshipServiceFormPage | Diocese | Title Case statement dialogs naming the record or person | dialogs in RehearsalsCard, ServiceItemsCard, WorshipTeamsTable updated | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/worship-planner/pages |
| 153 | worship-and-scheduling | WorshipServiceListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/worship-planner/pages |
| 154 | worship-and-scheduling | WorshipSettingsPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/worship-planner/pages |
| 155 | worship-and-scheduling | WorshipTeamFormPage | Diocese | None beyond the shared components | Inherits the aligned shared components (table, dialogs, modals, dates, buttons) | npm run check passed | Pending (no test sign-in) | Reviewed - No Changes Required | worship-and-scheduling/worship-planner/pages |
| 156 | worship-and-scheduling | WorshipTemplateListPage | Diocese | Title Case statement dialogs naming the record or person | Confirmation dialog moved to the standard question wording, recordName and tone | npm run check passed | Pending (no test sign-in) | Updated - Code Verified Only | worship-and-scheduling/worship-planner/pages |
