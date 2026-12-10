# Seminary UI/UX standardization report (2026-12-09)

Branch `dev_event_theme_design`. Scope: `Source/Frontend/seminary` only. Reference apps: Event (EventGive), Donor, Parish-Acutis, Congregation, Diocese and Parish, with `DIOCESE-UIUX-REPORT.md` and `PARISH-UIUX-REPORT.md` as the reference reports. Change log entry: `IMPLEMENTATION-CHANGELOG.md`, "2026-12-09: Seminary brought to the Diocese / Parish look". Nothing was committed, pushed, merged or deployed.

## 1. Executive summary

| Item | Value |
|---|---|
| Status | Implemented. `npm run check` passes (type-check, ESLint with zero warnings, production build). Browser-verified only up to the sign-in page: there is no running Seminary API and no test sign-in |
| Modules discovered | 13 (`academics`, `admissions`, `dashboard`, `evaluations`, `formation`, `internships`, `milestones`, `portal-shell`, `seminary-profile`, `settings`, `sign-in`, `staff-rights`, `user-details`) |
| Routed page components | 27 (one of them, Coming Soon, serves the six menu routes whose API is not built yet) |
| Page components changed | 17 (plus 14 partials and dialogs) |
| Shared files aligned | 37 changed and 1 new (`ui/modalLayout.ts`) under `src/app`, plus `designSystem/theme/styles/componentStyle.ts` |
| Confirmation dialogs migrated | 12 (all in the app) |
| Backend, API, database, routes, permissions, validation | Not changed |

Seminary was copied from `diocese` before the Diocese and Parish passes of 2026-12-07 and 2026-12-08, so its shared `src/app` was the older look. It now carries the current Diocese / Parish standard and keeps its own features and branding.

## 2. Reference applications reviewed

- **Diocese and Parish** share one code family with Seminary (the `formControls` library). On 2026-12-09 their copies of the 37 files were byte-identical, so that copy is the standard.
- **Parish-Acutis and Congregation** carry the same look (the 2026-12-04 Parish-Acutis decisions) with a few app-specific branches.
- **Event and Donor** have their own component library and theme. They were used for the look only: the compact KPI card, row action colour, Save / Cancel order and US dates, which Diocese and Parish had already ported.

## 3. Git history and implementation references reviewed

- `2684fb16` Save / Cancel order and modals; `88fdd8a8`, `45ae14ed` UI consistency; `203a6613` layouts; `018127f5` Parish standardization; `f0abe264` Parish KPI cards, overview counts, tab menus, settings sections and report filter rows.
- `63b08057` removed the "Unsaved Changes" status text from the page footer bar in the standard family. Seminary follows it; the unsaved-changes guard is unchanged.
- `IMPLEMENTATION-CHANGELOG.md` entries from 2026-12-04 to 2026-12-08, and `.claude/architecture/Platform/frontend.md` (Save first, Cancel last on 2026-12-08; date and time pickers on 2026-12-08; the title-slot rule of 2026-11-26).
- **The four confirmed wording decisions** (`PARISH-UIUX-REPORT.md` F) are about Circular Publish Again, Family delete, Mass Request delete and Data Acquisition delete. Seminary has none of those workflows, so they do not apply. Their principles (no person names, a non-sensitive identifier in `recordName`) were used.

## 4. UI/UX issues found in Seminary

1. 37 shared files were on the older copy: table (tall header and rows, no header tooltips), pagination, row actions (red Delete, grey "..."), checkbox and radio alignment, date picker (no US typing mask), the sidebar at 16 rem with no sub-item icons, the title band with a decorative menu icon, cards, alerts, buttons, tooltip, compact modal and confirmation dialog, KPI card, and date text in `18 Nov 2026` form instead of `MM/DD/YYYY`.
2. The 12 confirmation dialogs were statements in the old style ("Remove John Smith from TH501?"). Six named a person (seminarian or staff member), and the old dialog had Confirm / Cancel buttons with Cancel last.
3. The dashboard KPI tiles were the older `StatCard` row, not the compact toned KPI card, and Staff had a text View All link.
4. No page used a `PagePanel`. Tab strips floated loose under the title band, and two pages (User Details, Formation) used the older folder `Tabs`.
5. Three button rows sat outside any card (Course Enroll, Course Grades and the User Rights matrix), against rule F-21.
6. Year Levels listed Move Up / Move Down before Edit.
7. Four dialogs passed `footerAlign="center"`, an option the standard modal no longer needs (its footer is always centred).
8. **Checked, no change needed:** every list already had an Actions column through `actionsColumn`, there are no native date or time inputs, and every date goes through `dateFormat.ts`. The toast component (`feedback/`) is already byte-identical with Diocese, and theme colour references are valid (see 23).

## 5. Module and page inventory

| Module | Routed pages | Dialogs and partials |
|---|---|---|
| sign-in | LoginPage, ChooseSeminaryPage | - |
| dashboard | DashboardPage | ActivityCard, StaffCard, TasksCard |
| admissions | AdmissionsListPage, ApplicationFormPage, ReviewApplicationPage, DocumentViewPage | ChecklistCard, DecisionModals (accept, return), DuplicateModal, ListDecisions |
| user-details | UserDetailsPage (Staff and Seminarians tabs), StaffFormPage (add / edit), SeminarianProfilePage | StaffTab, SeminariansTab, ProfileTabs, DocumentsTab, ChangeStatusModal, StaffImageField |
| formation | FormationPage (Seminarians, Pending Proposals) | ProposalsTab, ProposeModal, SpiritualDirectorModal, SimpleModals, NewYearModal, FormationDialog, StageGuideCard |
| evaluations | EvaluationsListPage, OpenCyclePage, EvaluationDetailPage, EvaluationReportPage | DraftForm, SignCard, ReviewPanel, ReleaseModal, TextModal, VoteModal |
| academics | AcademicsPage (Courses And Grades, Transcripts), CourseEnrollPage, CourseGradesPage, TranscriptReportPage | CoursesTab, TranscriptsTab, CourseModal, SemesterModal, LockSemesterModal |
| internships | InternshipsListPage, PlacementFormPage (New and Edit Placement, 2026-12-09), PlacementDetailsPage | OverviewTab, WeeklyLogsTab, SupervisorEvaluationsTab, ReviewTab, PlacementFormSections (PlacementFormModal removed 2026-12-09) |
| milestones | MilestonesListPage, PetitionDetailsPage | ChecksCard, DecisionCard, VotesCard |
| seminary-profile | SeminaryProfilePage | - |
| settings | SettingsPage (Year Levels, Grade Scale, Course Areas, Prerequisites, Reasons, Retention) | the tab partials, SettingsFormModal, RulesTabs |
| staff-rights | StaffRightsPage | UserRightsMatrix |
| portal-shell | ComingSoonPage (Reports, Audit Log, My Home, My Formation, My Evaluations, My Academics) | portal header actions, MenuGuard |

Role-specific screens are covered through the same files: Admin, Formator, Faculty and Seminarian see sections of these pages according to `featureAccess` and `caller` flags. The seminarian's own pages are Coming Soon.

## 6. Page-by-page changes

See the coverage table in section 36.

## 7. Shared component improvements

Copied from `diocese`, the standard (identical in `parish`). Each Seminary-only line was checked first. Except for the four features below, every Seminary-only line was an older version, not a Seminary feature.

- **Kept Seminary features:** `FormTextField clearable` (date fields without a clear button, used by six fields), `FilterAction end` (the Courses filter row), and the exports of `PhotoPicker`, `FilterButtons` and `FileFrame`, the seminary's own components.
- **Files:** `dataTable/{DataTable,DataTablePagination,RowActions}.tsx`; `formControls/{CheckboxGroup,CommonCheckbox,CommonRadio,FieldShell,FileDropzone,Form,FormRequiredNote,InputField,RadioGroup,bound}.tsx`; `formControls/pickers/{DatePicker.tsx,dateInputMask.ts}`; `layout/{AppLayout,Fact,PageHeader,PagePanel,StatCard,primitives}.tsx` and `layout/{filterBarFit,navTree}.ts`; `ui/{Alert,Button,Card,ConfirmDialog,IconButton,Modal,PrintableDocument,Tabs,Tooltip,UnsavedChangesDialog}.tsx` and the new `ui/modalLayout.ts`; `workspace/{CardLink,KpiCard}.tsx`; `hooks/useUnsavedChangesGuard.tsx`; `utilities/dateFormat.ts`; `designSystem/theme/styles/componentStyle.ts` (dropdown option rows).
- **Additions that come with the copy, all backward-compatible and optional:** `FilterBar tight / wide`, `Grid` columns 5, 6, `1-2`, `pair-lg` and `pair-xl` and its `align`, `Tabs variant`, `FormRadioGroup fieldAligned`, `PrintableDocument` signature image, `ConfirmDialog recordName / answers / success` tone, `KpiCard tone`, `CardLink outline`, `FileDropzone tall`, `DataTablePagination flush`, `FormActions align`.
- **Left as Seminary has them:** `nav.ts`, `app.config.ts`, `apiRoutes.ts`, `env.ts` and `routes/index.tsx` (per-app files); `theme.css` (the brand); and `base.css`. The Diocese print rules in `base.css` force every printout to landscape and would change the Transcript and Evaluation report prints.

## 8. Dashboard KPI cards

- The six figures (Active Seminarians, On Leave, New Applications, Missing Items, Ready Applications, Active Staff) now use the compact `KpiCard` of Event, Donor, Diocese and Parish: small padding, a 1.75 rem figure and a 36 px icon tile.
- **Soft tones** keep the meaning the old tiles already gave: Active Seminarians primary, On Leave warning, New Applications info, Missing Items danger, Ready Applications success, Active Staff primary.
- View All is the small outline `CardLink`, and the old link ids `lnkStat*` are kept. The cards get ids `crdStat*`.
- **Layout:** a 3-column grid (one column on a phone, two on a tablet), so six cards fill two even rows and cards of a row share one height.
- Figures, rights checks (`featureAccess`), targets and order are unchanged.
- The Staff card's View All is the same outline button.

## 9. At a Glance and overview cards

Seminary has no At a Glance section and no `FigureTile`. The `IdentityCard` summary strips on the detail pages are record headers, not counts, so they were kept.

## 10. Dashboard and general cards

- The chart, task, staff and activity cards keep their grid rows; CSS grid stretches cells of a row to one height.
- On the moved pages the card levels follow F-28: secondary inside the panel, tertiary inside a secondary card.

## 11. Page panels

| Page | Change |
|---|---|
| Admissions, Evaluations, Internships, Milestones, Settings, Academics (Admin), User Details, Formation | The title band and the tab strip form one `PagePanel` (the Parish Institutions pattern, owner rule of 2026-11-26). The list table stays its own card below |
| Seminarian Profile | One `PagePanel` holds the identity strip, the notices, the tab strip and the tab body. The Personal, Sponsor, Current Formation, Stage History, History, Consent Form and Documents cards are `SecondaryCard`, and the guardian card is a `TertiaryCard` |
| Course Enroll, Course Grades | One `PagePanel`: the identity strip, the notices, the Enroll form and the Enrolled or Grades table as secondary cards, with the buttons in the panel's footer band |
| User Rights | Save / Cancel moved into the table's footer band; the "Changes take effect at the next sign-in." note is the bar's status |

**Workflow detail pages (2026-12-09, owner request):** Review Application, Evaluation Detail, Petition Details and Placement Details were first kept as independent cards; each is now in one `PagePanel` (title and actions in its title band) with its cards one level down (F-28: Secondary, then Tertiary; the Weekly Logs table `level="secondary"`). The Evaluation Draft and Placement Review forms keep their own form panel, so their save, view-only and validation behaviour is unchanged; the dialogs stay outside the panel. The dashboard, the sign-in pages, Document View (a file frame), the Transcript and Evaluation reports (print) and Coming Soon also keep their layouts.

## 12. Page, panel and section titles

- The title band no longer shows the menu icon in front of the title (the Event / Donor / Diocese look) and allows actions to wrap.
- The panel rule is `border-line-strong`.
- Section titles come from the shared card levels.
- Page titles are unchanged.

## 13. Tab menus

- User Details and Formation move from folder `Tabs` to the `ButtonNavbar` used on every other Seminary and Diocese tab page.
- The button ids `tabStaff`, `tabSeminarians` and `tabPendingProposals` are kept. The strip ids are `navUserDetails` and `navFormation`.
- The `?tab=` URL parameter, the rights that show a tab and the tab bodies are unchanged.
- The Pending Proposals count reads "Pending Proposals (3)", like the Admissions tabs. It was a badge, which `ButtonNavbar` has no slot for.

## 14. Form controls

From the shared copy:
- Horizontal radio and checkbox groups centred in an input-height row.
- Boxes centred on their captions.
- The required-field note in the dialog body or title band.
- The upload drop area with a round badge and an outline Browse button.
- Dropdown option rows in 14 px with a brand tint.
- Disabled buttons that ignore the pointer.

Fields, validation and values are unchanged. The Add Site row in the placement dialog is now the standard centred inline row.

## 15. Tables and action columns

- Compact header and rows, a tooltip on every column header, and one-line cells.
- Every row action icon, Delete included, is in the theme primary colour with the hand cursor. A destructive item inside the "..." menu keeps its red text.
- The header reads "Actions".
- Year Levels now orders its actions Edit, Move Up, Move Down, Delete.
- Row clicks are kept: they open the same record as the row's own action, as on about 30 Diocese and Parish lists.

## 16. Dates and times

- `formatDate` and the short form now give `MM/DD/YYYY`; date and time give `MM/DD/YYYY h:mm a`; the long form stays `EEEE, MMMM d, yyyy`.
- Date fields already used `MM/dd/yyyy` and now have the US typing mask.
- Values sent to the API stay `yyyy-MM-dd` (dates) and `yyyy-MM-ddTHH:mm` (date and time). No time-zone handling changed.
- There were no native date or time inputs to replace.

## 17. Radio buttons and checkboxes

See 14: the Donor / Diocese alignment. A horizontal group lines up with the text fields of its row.

## 18. Search and filters

- The Seminarians tab `FilterBar`, the Formation `FilterBar fit` and the Courses table filter row (Filter / Clear, semester badge, and Set Up Semester, Add Course and Lock Semester at the end) were already on the standard filter primitives, which the copy brings up to date.
- No change was needed beyond fixing one line break in `CoursesTab.tsx`.

## 19. Modals and confirmation dialogs

- **Form dialogs:** a slim tinted header band, a bordered Close button, 24 px body padding, and a slim grey footer band with centred buttons (`modalLayout.ts`). The `footerAlign` prop was removed from the four dialogs that passed it, because the footer is always centred now.
- **Confirmation dialogs (12):** a compact centred card with a tone icon, the title, a sentence-case question, the record in bold and No / Yes.

| Dialog | Message now | recordName | Tone |
|---|---|---|---|
| Remove From Course | Are you sure to remove this seminarian from the course? The grade in this course is removed too. | course code | danger |
| Release Transcript To Sponsor | Are you sure to release this transcript to the sponsor? Grades follow FERPA guidance; the release is written to the Audit Log. | - | primary |
| Close Review | Are you sure to close this faculty review? No more votes can be added. | "n of m votes" | warning |
| Create Correction | Are you sure to create a correction of this evaluation? Version n starts as a draft; the sponsor keeps version m and will see both. | - | primary |
| Approve Proposal | Are you sure to approve this proposal? The seminarian moves to the new stage on the effective date. | "From stage to stage (year level), date" | primary |
| Start Placement | Are you sure to start this placement? The seminarian then logs the hours each week. | site name | primary |
| End Access | Are you sure to end the access of this staff member today? They can no longer sign in to this seminary. | - | warning (was danger: a step back, as Deactivate) |
| Delete Course Area / Grade / Category / Year Level | Are you sure to delete this course area / grade / category / year level? | the value, grade or name | danger |

- No person's name or e-mail appears any more. The male pronouns of the old texts became neutral.
- Ids, titles, confirm labels, icons, loading states and handlers are unchanged.

## 20. Save and Cancel footers

- Save first and Cancel last everywhere: `inActionOrder` in every `FormActions` and `Modal` footer, with buttons centred.
- Course Enroll (Enroll, Cancel), Course Grades (Save, Submit Grades, Cancel, with the "Unsaved changes." status) and User Rights (Save, Cancel) now sit in a footer band inside their panel or table.
- Confirmation dialogs keep No | Yes.

## 21. General Settings

Seminary has no General Settings page (no time zone, logo, signature or banner settings). Its Settings page is master data in tabs and now has its tab strip in the page panel. Seminary Profile is one form panel with its footer, already the standard.

## 22. Toasts

The shared `feedback/` (sonner, `ToastCard`, `notify`) was already byte-identical with Diocese. Triggers and messages come from the API (F-11) and were not changed.

## 23. Light and dark themes

- Only theme tokens are used, and no hard-coded colour was added.
- **Token check:** Seminary's theme has the `primary`, `info`, `success`, `warning`, `danger` and `gold` scales and **no `secondary` scale**. The KPI tones chosen avoid `secondary`, the undefined-token mistake that gave the Parish Families / Communities and Diocese Vicariates cards a dark border.
- The brand (violet, the same as Diocese) and `theme.css` are unchanged.
- Not checked in a browser past sign-in.

## 24. Responsive design

- The shared classes come from the reference apps:
  - The title-band actions wrap.
  - The header shows the app mark on a phone.
  - The KPI grid runs one, two and three columns.
  - Tables scroll inside their card.
- Not checked in a browser past sign-in.

## 25. Accessibility

- The confirmation dialog starts focus on No, so Enter never confirms by accident. It is an `alertdialog`, named by its title and message.
- Every column header has a tooltip, and row action buttons keep "Edit {row}" names.
- The sidebar and theme buttons have tooltip sides.
- `ButtonNavbar` keeps `aria-label`s. The KPI View All links have descriptions ("View all active staff").

## 26. Modified files

`Source/Frontend/seminary/`:

- **Shared:** the 37 `src/app` files in 7, the new `src/app/components/ui/modalLayout.ts`, and `src/designSystem/theme/styles/componentStyle.ts`.
- **Modules (`src/modules/`):**
  - `academics/pages/{AcademicsPage,CourseEnrollPage,CourseGradesPage}.tsx`, `partials/{CourseModal,CoursesTab,SemesterModal,TranscriptsTab}.tsx`
  - `admissions/pages/AdmissionsListPage.tsx`, `partials/DecisionModals.tsx`
  - `dashboard/pages/DashboardPage.tsx`, `partials/StaffCard.tsx`
  - `evaluations/pages/{EvaluationDetailPage,EvaluationsListPage}.tsx`
  - `formation/pages/FormationPage.tsx`, `partials/ProposalsTab.tsx`
  - `internships/pages/{InternshipsListPage,PlacementDetailsPage}.tsx`, `partials/PlacementFormModal.tsx`
  - `milestones/pages/MilestonesListPage.tsx`
  - `settings/pages/SettingsPage.tsx`, `partials/{CourseAreasTab,GradeScaleTab,ReasonsTab,YearLevelsTab}.tsx`
  - `staff-rights/pages/partials/UserRightsMatrix.tsx`
  - `user-details/pages/{SeminarianProfilePage,UserDetailsPage}.tsx`, `partials/{DocumentsTab,ProfileTabs,StaffTab}.tsx`
- **Documents:** this report, `IMPLEMENTATION-CHANGELOG.md`, `.claude/architecture/Seminary/frontend.md` and `.claude/architecture/Platform/frontend.md`.

## 27. Shared component impact

- Only Seminary's own copies changed. Seminary is outside the F-15 set, so no other app consumes these files, and **no other app was touched**.
- After this change, Seminary's copies of the 37 files equal Diocese's, except for the four kept Seminary features in 7 (`bound.tsx`, `primitives.tsx`), `CardLink.tsx` and `KpiCard.tsx`. Those two have CRLF line endings in Seminary as before, against LF in Diocese; the content is the same.

## 28. Validation results

| Check | Baseline (before) | Final |
|---|---|---|
| `npm run check` in `Source/Frontend/seminary` (`tsc -b`, `eslint --max-warnings 0`, `vite build`) | Passed (exit 0). The run overlapped the first shared-file copies; `tsc` runs first | Passed (exit 0, no TypeScript error, no ESLint warning, build succeeds) |
| Unit, integration and regression tests | The frontend has no tests (CLAUDE.md) | Not applicable |
| Diff review | - | Only look, layout and dialog text changed. No hook, service, query, validator, route, permission check or API payload changed |

## 29. Browser verification

| Item | Result |
|---|---|
| Sign-in page (`http://localhost:5189/login`, the running dev server) | Renders, no console errors |
| Every page behind sign-in | **Not performed.** The gateway (5080) and the Seminary API (5089) are not running, and no test sign-in exists. Using real accounts or production data is not allowed |
| Light and dark themes, 320 to 1920 px | Not performed (same blocker) |

No screenshots were taken past sign-in.

## 30. Cross-application regression

Not applicable: no file outside `Source/Frontend/seminary` changed (apart from the documents).

## 31. Screenshot evidence

None (see 29).

## 32. Remaining issues and blockers

- **Blocker:** a browser pass needs the gateway, the Seminary API and a Seminary test account on a local or staging database.
- **To check in the browser first:**
  - The four workflow pages kept in their own cards (11).
  - The Course Enroll and Course Grades footer band.
  - The KPI tones in dark mode.
  - The Seminarian Profile panel.
- **Not in Seminary:** detail pages have breadcrumbs instead of a Back button, so none was moved into the title band, and no Back button was added (that would be a new action).

## 33. Decisions and rationale

1. **Diocese is the standard copy:** Seminary was copied from it, and Diocese and Parish were identical in all 37 files.
2. **Footer status text removed:** the page footer bar no longer shows "Unsaved Changes" (the standard since `63b08057`). Course Grades keeps its own status because the page passes it explicitly.
3. **`navTree.ts` taken:** a menu group with one page shows as a direct link (rule F-30). Routes and rights are unchanged.
4. **`base.css` print rules not taken:** they would change the report printouts (see 7).
5. **End Access tone:** warning, not danger. It is a step back, like Deactivate, not a deletion.
6. **Workflow detail pages in one page panel** (2026-12-09, owner request; see 11).
7. **Row clicks kept:** Diocese and Parish open the record on a row click.

## 34. Pending verification

A browser pass over every page in section 36, in light and dark themes, at 320, 375, 768, 1024, 1280 and 1920 px wide. It should exercise add, edit, delete and cancel, every dialog, date entry, and the tab URLs.

## 35. Git status

Everything is uncommitted on `dev_event_theme_design`: 68 modified files and 1 new file under `Source/Frontend/seminary`, plus the documents listed in 26. No commit, push, merge or deployment was made.

## 36. Page coverage

| S.No. | Module | Page / Component | Reference Application / Pattern | Existing Issue | Changes Implemented | Code Validation | Browser Validation | Status | Remarks |
|---|---|---|---|---|---|---|---|---|---|
| 1 | sign-in | LoginPage | Diocese | Own auth shell | None; shared controls only | npm run check passed | Sign-in page renders, no console errors | Reviewed - No Changes Required | AuthShell kept |
| 2 | sign-in | ChooseSeminaryPage | Diocese | Own auth shell | None | npm run check passed | Pending (no API) | Reviewed - No Changes Required | - |
| 3 | dashboard | DashboardPage | Parish / Diocese / Event KPI card | Older StatCard tiles; text View All on Staff | Six toned KpiCards, outline View All, 3-column grid; Staff View All outline | npm run check passed | Pending (no API) | Updated - Code Verified Only | Rights, figures and links unchanged |
| 4 | admissions | AdmissionsListPage | Parish Institutions | Loose tab strip | Title band and tabs in one PagePanel; shared table look | npm run check passed | Pending | Updated - Code Verified Only | Row click kept |
| 5 | admissions | ApplicationFormPage | Diocese form page | Older shared look | Shared form, footer, date mask | npm run check passed | Pending | Updated - Code Verified Only | Via shared files |
| 6 | admissions | ReviewApplicationPage | - | Workflow page with independent cards | One `PagePanel` (2026-12-09, owner request): identity card, status note and the Applicant / Checklist / Activity cards inside it, cards one level down (Secondary, Tertiary); accept / return dialogs centred footer | npm run check passed | Pending | Updated - Code Verified Only | |
| 7 | admissions | DocumentViewPage | - | File frame | None | npm run check passed | Pending | Not Applicable | Specialised |
| 8 | user-details | UserDetailsPage | Parish tab menus | Folder Tabs, loose | ButtonNavbar in PagePanel, TabPanel wrappers removed | npm run check passed | Pending | Updated - Code Verified Only | Tab ids and ?tab kept |
| 9 | user-details | StaffTab | Diocese | End Access named the person, danger tone | Sentence-case question without name, warning tone | npm run check passed | Pending | Updated - Code Verified Only | - |
| 10 | user-details | SeminariansTab | Diocese | Older table look | Shared table | npm run check passed | Pending | Updated - Code Verified Only | Via shared files |
| 11 | user-details | StaffFormPage | Diocese form page | Older shared look | Shared form and footer | npm run check passed | Pending | Updated - Code Verified Only | Via shared files |
| 12 | user-details | SeminarianProfilePage | Diocese view page | Loose primary cards | One PagePanel; secondary / tertiary cards | npm run check passed | Pending | Updated - Code Verified Only | ProfileTabs, DocumentsTab |
| 13 | formation | FormationPage | Parish tab menus | Folder Tabs | ButtonNavbar in PagePanel; count in the tab text | npm run check passed | Pending | Updated - Code Verified Only | - |
| 14 | formation | ProposalsTab | Diocese | Approve dialog named the seminarian | Question plus stage change in recordName | npm run check passed | Pending | Updated - Code Verified Only | - |
| 15 | evaluations | EvaluationsListPage | Parish Institutions | Loose tab strip | Tabs in PagePanel | npm run check passed | Pending | Updated - Code Verified Only | Row click kept |
| 16 | evaluations | OpenCyclePage | Diocese form page | Older shared look | Shared form and footer | npm run check passed | Pending | Updated - Code Verified Only | Via shared files |
| 17 | evaluations | EvaluationDetailPage | - | Workflow page; dialogs in old style | Close Review and Create Correction dialogs in the standard wording; one `PagePanel`, cards one level down (2026-12-09) | npm run check passed | Pending | Updated - Code Verified Only | |
| 18 | evaluations | EvaluationReportPage | - | Print report | None | npm run check passed | Pending | Reviewed - No Changes Required | Print kept |
| 19 | academics | AcademicsPage | Parish tab menus | Loose tab strip | Tabs in PagePanel (Admin) | npm run check passed | Pending | Updated - Code Verified Only | - |
| 20 | academics | CoursesTab / TranscriptsTab | Diocese | Old Release dialog naming the seminarian; squashed line | Standard wording; line break | npm run check passed | Pending | Updated - Code Verified Only | Filter row unchanged |
| 21 | academics | CourseEnrollPage | Diocese Training Event | Buttons outside a card; old remove dialog | One PagePanel, footer band, standard dialog | npm run check passed | Pending | Updated - Code Verified Only | - |
| 22 | academics | CourseGradesPage | Diocese | Buttons outside a card | One PagePanel, footer band with status | npm run check passed | Pending | Updated - Code Verified Only | - |
| 23 | academics | TranscriptReportPage | - | Print report | None | npm run check passed | Pending | Reviewed - No Changes Required | Print kept |
| 24 | academics | CourseModal / SemesterModal / LockSemesterModal | Diocese compact modal | footerAlign prop | Prop removed; compact modal | npm run check passed | Pending | Updated - Code Verified Only | - |
| 25 | internships | InternshipsListPage | Parish Institutions | Loose tab strip | Tabs in PagePanel | npm run check passed | Pending | Updated - Code Verified Only | Row click kept |
| 26 | internships | PlacementDetailsPage | - | Workflow page; Start dialog named the seminarian | Standard wording, site in recordName; one `PagePanel`, cards one level down (2026-12-09) | npm run check passed | Pending | Updated - Code Verified Only | |
| 27 | internships | PlacementFormModal | Diocese | Add Site row right-aligned | Centred inline FormActions | npm run check passed | Pending | Updated - Code Verified Only | - |
| 28 | milestones | MilestonesListPage | Parish Institutions | Loose tab strip | Tabs in PagePanel | npm run check passed | Pending | Updated - Code Verified Only | Row click kept |
| 29 | milestones | PetitionDetailsPage | - | Workflow page | Shared look; one `PagePanel`, cards one level down (2026-12-09) | npm run check passed | Pending | Updated - Code Verified Only | |
| 30 | seminary-profile | SeminaryProfilePage | Diocese form page | Older shared look | Shared form and footer | npm run check passed | Pending | Updated - Code Verified Only | Via shared files |
| 31 | settings | SettingsPage | Parish Report Settings | Loose tab strip | Tabs in PagePanel | npm run check passed | Pending | Updated - Code Verified Only | - |
| 32 | settings | YearLevels / GradeScale / CourseAreas / Reasons tabs | Diocese | Old delete dialogs; Year Levels action order | Standard dialogs with recordName; Edit first | npm run check passed | Pending | Updated - Code Verified Only | - |
| 33 | settings | Prerequisites / Retention (RulesTabs) | Diocese | Older shared look | Shared form footer | npm run check passed | Pending | Updated - Code Verified Only | Via shared files |
| 34 | staff-rights | StaffRightsPage / UserRightsMatrix | PA Organization Access Rights | Save / Cancel outside the card | Bar in the table footer band with the note as status | npm run check passed | Pending | Updated - Code Verified Only | - |
| 35 | portal-shell | ComingSoonPage (6 routes) | - | - | None | npm run check passed | Pending | Reviewed - No Changes Required | Pages wait for their API |
| 36 | all | AppLayout (header, sidebar) | Diocese / Parish | 16 rem sidebar, no sub-item icons, plain name | 18 rem sidebar, sub-item icons, organisation chip, phone app mark, tooltip sides | npm run check passed | Header not reached (sign-in only) | Updated - Code Verified Only | Seminary menu and brand kept |
