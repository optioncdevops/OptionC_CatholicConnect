# UI/UX Audit Report: Diocese App (Catholic Manager)

Date: 2026-11-18. Scope: `Source/Frontend/diocese` (the Diocese API app), all 47 route pages, their partials and every shared component under `src/app/components`. The other five apps share most of the components, so the shared-component findings apply to them too (rule F-15).

## 1. Method and limits

- **Code review:** every page, partial and shared component was read and the findings cite `file:line`. Contrast ratios were computed from the token hex values with the WCAG 2.x formula; translucent fills were blended over their real background.
- **Browser check:** the dev server (`npm run dev`, port 5183) was running, the backend gateway (5080) was not. Only the screens that need no API were opened in a browser: Sign In, Forgot Password, the redirect of an unauthenticated deep link, at 1280, 390 and 360 px. Every other page is judged from its code; its live behaviour, data states and layout at each width are **not yet verified** (see `PAGE-VALIDATION-REPORT.md`).
- **Not in this app:** Daily Readings, Daily Prayer, Saint of the Day and a liturgical calendar view do not exist in the Diocese app. The dashboard shows the current liturgical season, computed from the date (`app/utilities/liturgicalCalendar.ts`, season only: no feasts, solemnities, memorials or rose Sundays). No theological or Scripture content is shown, so none was changed.

## 2. Application facts (discovery)

| Item | Finding |
|---|---|
| Stack | React 19, Vite (rolldown), TypeScript, Tailwind CSS 4, TanStack Query 5 and Table 8, react-hook-form + zod 4, react-router 7 (data router, lazy routes), lucide-react icons, recharts, sonner toasts, Jodit rich text, zustand stores, date-fns |
| Component library | Own design system in `src/app/components` (ui, form, layout, dataTable, feedback, charts, calendar); no third-party UI kit |
| Tokens | `src/designSystem/theme/theme.css` (`:root` / `.dark` semantic variables + `@theme` scales), `base.css` (print, reduced motion, page band) |
| Fonts | Inter (interface), Public Sans (headings), Merriweather (page title only) |
| Breakpoints | Tailwind defaults; sidebar from `lg` (1024), drawer below |
| Routing | 47 pages in 23 modules, two-segment routes, edit id in `location.state` (F-22) |
| Auth | JWT from `Authentication/SignIn`; menu and rights per role from the API (`useFeatureAccess`: Read/Write, Read Only, Deny) |
| Data | Every list is server-paged (`DataTable server`), debounced search, `ApiResult` envelope, toasts show page title + API message |

## 3. Overall assessment

The app is **consistent and rule-driven**: every list is bound on the server, deletes confirm, toasts follow one pattern, forms have ids, placeholders and Title Case labels, loaders are shared. The look is clean but dense. The main weaknesses are not decoration but **interaction safety, accessibility of the shared widgets, read-only access, print, and US conventions**.

### 3.1 Top problems by severity

**Critical**
1. **Silent data loss on long forms.** No unsaved-changes guard anywhere (no `useBlocker`, `beforeunload` or `isDirty`). Ministry and Meeting forms mix two save models: members and action items wait for Save, process, activities, meetings and attachments save at once, and nothing on screen says which (`ministries/pages/MinistryFormPage.tsx:120-142`, `MeetingFormPage.tsx:56,113`).
2. **Pastor Transfer confirms only a count.** "Transfer 3 People To The Chosen Parishes?" with no list of who moves from where to where, no effective date, and a role change needs a parish change first (`pastor-transfer/pages/PastorTransferPage.tsx:110,157`). A canonical appointment needs a review step.
3. **Modal has no focus management.** No initial focus, no focus trap, no focus return, background not inert (`app/components/ui/Modal.tsx:47-88`). Every dialog in the app inherits this.
4. **Startup bundle.** The 380 kB recharts chunk is preloaded on every page, sign-in included, because its shared CommonJS helpers are imported by the entry (`vite.config.ts` `manualChunks`).

**High**
- **Read-only users are locked out of records.** Pastor, Staff, Vicariate, Mission Parish, Institute, Ministry and Program lists add the row click and actions only for writers. A bishop or dean with Read Only rights cannot open a record. Where forms do open, the fields stay editable and only Save is hidden.
- **Keyboard access in the shared widgets.** Clickable rows are mouse-only (`dataTable/DataTable.tsx:262`). The mobile drawer has no dialog role, focus trap or Escape (`layout/AppLayout.tsx` drawer). MenuDropdown has `role="menu"` without arrow keys or focus moves. Tabs change selection without moving focus. OptionPicker nests a `role="button"` inside a button and its clear control cannot be reached by keyboard. There is no skip link.
- **Contrast.**
  - Field borders and the switch track are 1.73:1 (`--line-strong`, needs 3:1).
  - White text on the warning and success buttons is 3.19 and 3.77.
  - The gold badge text is 4.37 on its tint.
  - Many `text-*-600` colours have no dark-mode variant: primary-600 on the dark surface is 1.85.
- **Print.**
  - Reports and meeting minutes print the live screen: the toolbar, the pagination, only the current page, and wide tables are clipped.
  - The title band prints white on white.
  - The shared `PrintableTable` (letterhead, repeated header) exists but is unused.
- **Import wizards.** Next stays disabled with no reason when the file has errors. Step names are hidden on phones. The Parish import warns about passwords in the spreadsheet only after the user has filled it in.
- **Deep pages lose context.** Activity, Meeting and Meeting Detail pages never name their parent council or program, and a refresh sends the user to the dashboard with no message (id in `location.state`).
- **Bishop's Message.** Read-only users read the pastoral letter in a disabled editor running the full width of the card (about 150 characters per line at 1440). It should be a reading view (`RichTextView`, 60–80 characters).
- **DataTable has no error state.** A failed query shows "Nothing to show", which staff read as "no records".

**Medium**
- **Dates are not in US form.** `formatDate` gives `18 Nov 2026` and `formatDateTime` uses a 24-hour clock (`app/utilities/dateFormat.ts`). US staff expect `11/18/2026` or `Nov 18, 2026`.
- **Form defaults.** Start and establishment dates default to today. Country starts empty, so State stays empty until the user picks Country.
- **Errors in hidden tabs.** History, Landmark, the sacrament fields and Notes only appear in the toast, and the form does not switch to the tab that holds the error.
- **Inputs below 16 px.** iOS zooms the page on focus.
- **Touch targets.** Chip and file remove controls (12–16 px) and the column switches are under 24 px.
- **Titles.** Add and edit pages share the list title ("Announcements", "Council Details"), so the user cannot tell which mode they are in.
- **Dashboard.**
  - The PageHeader band sits after the welcome banner and bleeds into the middle of the card.
  - Linked and non-linked stat cards look the same.
  - The skeleton does not match the loaded layout.
  - Icons repeat across cards.
- **Report builder.** Column order cannot be changed, a type change clears the columns without asking, and the preview renders off-screen and goes stale silently.
- **User Rights.**
  - About 300 radios have no group name.
  - Switching role drops unsaved changes.
  - There is no change summary before Save.
- **Bundle size.** Jodit's full build is 768 kB (lazy), the logo PNG is 125 kB for a 40 px icon, and the common chunk (zod, sonner, axios) is 291 kB.
- **Privacy.** Clergy contact details are exportable from every list. Date Of Birth and Blood Group are required, with no sensitivity cue. The bishop's signature is visible to read-only roles in General Settings.

**Low:** mixed message casing (login sentences vs Title Case elsewhere, Title Case whole sentences in confirm dialogs); double feedback (toast + inline) on invalid submit; NotFound has no `h1` or page title; Coming Soon uses the internal words "legacy Diocese portal"; radius and size values outside the tokens (`text-[15px]`, `border-[1.5px]`, `z-[60]`, a hex colour in WelcomeBanner).

### 3.2 What already works well
- Server-bound lists, debounced search, keep-previous-data paging, CSV export of all rows.
- ConfirmDialog before every delete of a record, and toasts that show the page title and the API message.
- Field errors use `role="alert"` and `aria-describedby`; sort headers have `aria-sort`; NavLink sets `aria-current`; charts include an `sr-only` data table.
- Phone and ZIP masks (`(999) 999-9999`, `12345-6789`) while typing.
- Sign In and Forgot Password render with no horizontal scroll at 390 and 360 px, show a visible focus ring, and show inline errors (verified in a browser).

## 4. Page-by-page findings

Priority: C Critical, H High, M Medium, L Low. "Responsive" is judged from the layout code unless marked *verified*.

### 4.1 Sign-in and account

| Page / route | Condition | Main problems | Recommended | P |
|---|---|---|---|---|
| Sign In `/login` | Split layout, clean card; *verified* at 1280/390/360 | No `autoFocus` on Email; the server error is titled "Welcome Back"; marketing `h2` comes before the `h1`; validation messages are sentence case while every other form uses Title Case; the page pulls about 260 modules (whole form barrel, charts chunk) | Autofocus, "Sign In" error title, `p` instead of `h2`, lean the startup bundle | M |
| Forgot Password `/forgot-password` | One field; *verified* at 360 | On success the page jumps to Sign In with only a toast | Stay and show a success panel ("If an account exists…") with Back To Sign In and Resend | H |
| Reset Password `/reset-password` | Policy shown as a hint | Token removed from the URL, so a refresh shows "link is not complete"; the policy is one long sentence | Live rule checklist; a success panel | M |
| Auto-Login `/auto-login` | Bare spinner | No brand, no text, no page title, no way out while pending | Render AuthShell with "Signing In" | M |
| My Profile `/profile` | Account, Contact (dialog), Change Password | Photo takes three steps; three password fields side by side; a bare Alert on error | Upload on select with a preview; stack the password fields with the policy under New Password | M |
| Not Found (any unknown path) | "404" text | No `h1`, no page title | Heading, title, dashboard link | L |
| Coming Soon (6 sacramental reports, calendar) | EmptyState in a card | Internal wording, no `PageHeader` id, no way back | Plain wording, dashboard link | L |

### 4.2 Dashboard and content

| Page / route | Condition | Main problems | Recommended | P |
|---|---|---|---|---|
| Dashboard `/` | Banner (date, season), grouped counts, chart, Bishop's Message, birthdays, jubilees, announcements | PageHeader after the banner (band bleeds mid-card); greeting `h2` before the page `h1`; linked cards look the same as plain ones; skeleton differs from the loaded layout; `xs` muted detail lines; the chart repeats four numbers already on the cards; the gold season badge on the violet banner is low contrast; no "View All" links | Banner as the page heading (or the header first), a chevron on linked cards, matching skeleton, larger detail text, solid season chip, View All links | H |
| Announcements `/announcements` | Server list, View dialog | Date filter takes toggle + range + Filter; no date filter for read-only users; no end date shows "-" here but "No End" on the dashboard | Apply the range on change; one wording | M |
| Announcement form `/add-announcement`, `/edit-announcement` | Sticky actions | Same title for add and edit; read-only user can open the add URL; four columns make the fields narrow; no dirty guard | "Add Announcement" / "Edit Announcement", access redirect, two columns | M |
| Bishop's Message `/bishop-message` | Rich-text editor | Read-only users read a disabled editor; full-width line length; no Posted On; no preview | A reading view at prose width for read-only users and as a preview | H |

### 4.3 Organization

| Page / route | Condition | Main problems | Recommended | P |
|---|---|---|---|---|
| Diocese Details `/diocese` | Edit-only form, three sections | Read-only users get editable fields; Cancel discards without asking; Fax not masked like Phone | Read-only mode, dirty guard, phone mask on Fax | M |
| Vicariate list `/vicariates` | Server list | Read-only users cannot open a row | View action for everyone | M |
| Vicariate form `/add-vicariate`, `/edit-vicariate` | Sections + parish grid | Parish grid inside the form under the sticky Save; heading "Parish Details" is confusing | "Parishes In This Vicariate", outside the form | M |
| Vicariate import `/import-vicariate` | Four-step wizard | Next is disabled with no reason; step names hidden on phones; Save is not named after the rows | Reason line, labels on phones, "Import N Rows" | H |
| Parish list `/parishes` | 9 columns, row opens the profile | Widest table; no Vicariate filter; keyboard cannot open rows | Vicariate filter, priority columns on phones | M |
| Parish form `/add-parish`, `/edit-parish` | Longest form, five sections | Clergy only on add; Landmark hidden in a tab; password rule only after failing; leaving via Add Mission Parish drops edits | Clergy read-only on edit, Landmark with the address, policy hint, dirty guard | H |
| Parish import `/import-parish` | Wizard | Password warning shown only on step 2 | Move the warning to step 1 | H |
| Parish profile `/parish-profile` | Read-only facts | Phone, email and website are not links; Pastor shown twice; dates not in US form | `tel:`/`mailto:`/links, one Pastor | M |
| Mission Parish list `/mission-parishes` | Server list + Parish filter | Read-only users cannot open rows; one alert for two different failures | View action; separate messages | M |
| Mission Parish form | Mirrors Parish | Tabs in the opposite order to Parish/Diocese; dates default to today | Same tab order; empty dates | L |
| Institute list `/institutes` | Server list | No Status filter; read-only lock-out | View action | L |
| Institute form `/add-institute`, `/edit-institute` | Full page for four fields | Two navigations for a short form; "Manage By" wording | Dialog on the list; "Managed By" | M |

### 4.4 Clergy, religious, staff and administration

| Page / route | Condition | Main problems | Recommended | P |
|---|---|---|---|---|
| Pastors `/priests` | Server list | No Title (Rev., Msgr.) or ordination column; read-only lock-out; contact details exportable | Title and Ordination columns, View action, export by role | M |
| Pastor form `/add-priest`, `/edit-priest` | Long page + five tabs | Ordination is the fourth sacrament block; the "Tags" tab edits notes; errors in hidden tabs; education/formation rows deleted without asking; account flags shown when access is off | Holy Orders in Basic Information, rename to Notes, jump to the error tab, confirm row delete | H |
| Religious Men / Women / Seminarians `/religious-men` … | Server list with a View action | Generic empty text; no institute column | Kind-specific empty text | L |
| Religious person form | About eight stacked sections | Photo only after first save, below Save; layout differs from the Pastor form; Save not sticky; rows deleted without asking | Same layout as Pastor, photo on add, sticky Save | H |
| Staff `/staff`, form, import | Compliant list, flat form, clear wizard | User Name always required (no sign-in toggle); Primary Role picked twice; one shared default password for imports | Sign-in toggle, default Primary Role | M |
| Pastor Transfer `/pastor-transfer` | Grid with two selects per row | Count-only confirm; no effective date; role change needs a parish change; wide on phones | Review list (Name, From, To, Role), effective date, per-row dialog on phones | C |
| User Rights `/user-rights` | Role + up to 150 rows of radios | Unnamed radio groups; role switch drops changes; no change summary or filter; cascade not shown | Group names, dirty guard, "N Changes" summary, filter | H |
| General Settings `/settings` | Form + three upload cards | Save does not save images; the "not available yet" Google section is still editable; signature visible to read-only roles; no logo remove | Separate cards with their own save; hide the unavailable section; restrict the signature | M |
| Data Acquisition `/data-acquisition` | Five tabs, one editable | Unclear page name; delete confirm does not name the item; full-page spinner inside the dialog | Clearer name, named confirm, inline loader | L |

### 4.5 Ministries and reports

| Page / route | Condition | Main problems | Recommended | P |
|---|---|---|---|---|
| Councils, Commissions, Associations, Communities `/councils` … | One list serves four kinds | Read-only lock-out | View access | H |
| Ministry form `/add-council` … | Long page, More Details tabs | Mixed save models; leaving through Add Activity/Meeting drops edits; returns to the list after the first save; member removal not confirmed | Stay in edit mode after add, label tabs that save at once, dirty guard, confirm removal | C |
| Programs list and form | Mirrors Ministry | Read-only lock-out; a closed program still offers Add Activity | View access; respect the status | M |
| Activity form `/add-activity`, `/edit-activity` | Well sectioned | Never names the parent; refresh goes to the dashboard; zero counts required | Parent name in the header (breadcrumb), optional counts | H |
| Meeting form and detail `/add-meeting`, `/view-meeting` | Minutes + attachments | Attach only after save and reopen; print of the live page; no Edit on the detail page | Stay in edit after save; printable minutes with letterhead | H |
| Ministry Groups `/ministry-groups`, detail | Good list and detail | Edit returns to the councils list, not the group; no View on meetings | Return to the group | H |
| Custom Reports list, builder, viewer | Builder with grouped checkboxes | No column order; type change clears columns silently; preview off-screen and stale; people-only texts | Ordered "Selected Columns", confirm, scroll to preview, type-aware texts | H |
| Directory, Institute, Pastor Transfer reports | Tabbed server tables | Two Print buttons; prints one page; page title "Parish Details" for a four-tab directory; Filter is an outline button | One Print through `PrintableTable` with all rows and the filter lines; "Diocesan Directory" | H |

## 5. Shared components (affects every page and, where shared, every app)

| Component | Finding | P |
|---|---|---|
| `ui/Modal` | No focus management or inert background | C |
| `vite.config.ts` chunks | Charts chunk preloaded on every page | C |
| `layout/AppLayout` | Mobile drawer not a dialog; collapsed sidebar cannot scroll on short screens; no skip link | H |
| `ui/MenuDropdown`, `ui/Tabs`, `form/OptionPicker` | Keyboard and ARIA patterns incomplete | H |
| `dataTable/DataTable` | Rows mouse-only; no error state; fullscreen above dialogs (`z-[60]` vs `z-50`); prints the toolbar; duplicate row-action ids across rows | H |
| `ui/Button`, `feedback/ToastCard`, `ui/Badge` | Warning and success fills, gold text and dark hover below 4.5:1 | H |
| `form/FieldShell`, `form/Choice` | Field border and switch track 1.73:1; input text 15 px | H |
| `layout/PageHeader` | Prints white on white | H |
| `form/FileUpload`, `form/RichTextEditor`, `ui/Tooltip` | Hidden but tabbable input; ARIA on a wrapper; tooltip not dismissible and always in the accessibility tree | M |
| `base.css` reduced motion | Spinners loop at 0.01 ms; charts still animate | M |
| `layout/ErrorBoundary` | Shows the raw error text | M |
| `charts/Charts` | No empty state; repeated gradient id | L |

## 6. Contrast table (current light tokens, after the 2026-11-18 palette)

| Pair | Ratio | WCAG AA |
|---|---|---|
| White on primary-600 `#5e2fb0` (primary button) | 8.37 | Pass |
| primary-700 `#4b238a` on white (links, active nav) | 11.01 | Pass |
| fg-subtle `#686d7c` on page `#faf9f6` | 4.90 | Pass |
| gold-600 `#8f6d28` on white (sidebar section labels) | 4.79 | Pass |
| gold-600 on the gold badge tint | 4.37 | **Fail** (use gold-700, 6.48) |
| line-strong `#c8c2d3` on white (field border, 3:1 needed) | 1.73 | **Fail** |
| White on warning-600 / success-600 (buttons) | 3.19 / 3.77 | **Fail** |
| primary-600 text on the dark surface | 1.85 | **Fail** (needs `dark:` variant) |
| primary-300 text on the dark surface | 6.18 | Pass |
