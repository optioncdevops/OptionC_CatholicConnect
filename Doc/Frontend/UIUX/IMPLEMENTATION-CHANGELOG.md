# Implementation Changelog: Diocese App UI/UX

## 2026-11-18: Theme, shell and dashboard (round 1, Diocese app only)

Built before the audit, at the owner's request. The shared files changed here now differ from `parish` (accepted deviation from F-15; roll-out to the other five apps not yet decided).

| Change | Files |
|---|---|
| Catholic palette: ecclesiastical purple scale (#4B238A family), liturgical gold (#C6A15B, text shades #8F6D28 and #6F5419), ivory page, navy text, tokens `navy-900`, `ivory`, `sage-100`; radius lg 10 px, xl 12 px; dark surfaces retuned | `src/designSystem/theme/theme.css` |
| Collapsible sidebar (72 px, tooltips on the right, remembered per browser), gold active marker, gold section labels, role badge in the top bar | `src/app/components/layout/AppLayout.tsx`, `BrandLogo.tsx` (icon-only), `ui/Tooltip.tsx` (`side="right"`) |
| Welcome banner: long US date and liturgical season chip, line-art arches and a gold cross | `layout/WelcomeBanner.tsx`, new `utilities/liturgicalCalendar.ts`, `utilities/dateFormat.ts` (`formatLongDate`) |
| Stat cards can link to their module | `layout/StatCard.tsx` (`to`, `id`) |
| Dashboard: counts in two groups ("Diocesan Structure"; "Clergy, Religious And Community"), five cards link to their lists, a clergy and religious distribution chart from the real counts, Bishop's Message beside it, announcements full width | `modules/dashboard/*` |

**Correction:** in the first pass the purple and gold scales did not apply. The replacement did not match the file's CRLF line endings and the script did not report the miss, so only the semantic surface and text colours changed. Fixed the same day (the values above are now in the file), and `npm run check` was run again.

## 2026-11-18: Pilot polish: more character, less wasted space

Feedback on the pilot (screenshots of the real Diocese Details and Dashboard): the pages looked plain, stacked boxes with a lot of empty space. This round keeps the light theme and the palette and changes layout, density and a few identity touches. Shared files were changed in `diocese` and copied byte-identical to `parish`, `parish-acutis`, `event` and `donor` (F-15).

| Area | Change |
|---|---|
| Page heading | A soft lavender wash fades out behind the title, running under the top bar, with a faint three-arch window line drawing at the right on a wide screen (7 % opacity, hidden on paper and on a phone) |
| Form sections | On a wide screen (xl, 1280 and up) a primary section is split: icon, title and a one-line description in a 192 px column at the left, the fields at the right (the "settings page" pattern). Below xl the heading sits above the fields as before. `FormSection` takes an optional `icon` |
| Form grid | `FormGrid` follows the width of its own box (container queries): 1 column under 448 px, 2 from 448, 3 from 672, 4 from 896 (for a grid asked for four). The same grid is right full-width, beside a section title and in a dialog |
| Identity card | New generic `IdentityCard` (tile with a gold ring, name, italic line, up to four facts). Diocese Details shows the diocese name, motto (italic serif, "Ut Unum Sint"), bishop, established date and location, and it follows the form while the person types. It replaces the description line |
| Sidebar | About 15 % denser (item 32 px, sub-item 28 px, tighter section gaps); a group opens only when it holds the current page (it was every group open, so the menu needed scrolling); the group of the page you navigate to opens by itself |
| Dashboard | KPI card 64 px high instead of 84; group titles smaller; Birthdays, Jubilees and Latest Announcements share one row (3 across from 1280, 2 from 768) instead of two rows; chart 220 px; empty cards are shorter. The page is about 20 % shorter with the same content |
| Chart | Category names split over two lines so every category shows (the zero-value "Religious Men" label was being dropped when labels overlapped) |
| Tables | Light grey header instead of the lavender band, hairline row dividers instead of the boxed 1.5 px cell grid, no zebra stripes, a lighter toolbar and footer, a minimum cell width so ids such as VIC-001 stay on one line, figures aligned (tabular numbers) |
| Typography | Unchanged on purpose: Inter for the interface and numbers (the industry-standard UI sans), Public Sans for headings (a US government typeface, which suits the market), Merriweather only for the italic motto. No new font package, so no new dependency |

### Verified (stubbed data, as before)
| Check | Result |
|---|---|
| Diocese Details 1440, 1280, 1024, 768, 390 | No horizontal scroll; grids measured at 3 columns (1440 and 1280), 1 to 2 (1024 and 768), 1 (390) |
| Dashboard 1440, 1280, 1024 | No horizontal scroll; groups collapsed in the sidebar; the three widgets in one row |
| Vicariates list 1280 and 1024 (four sample rows) | Restyled table renders; ids on one line |
| `npm run check` | Passes in `diocese`, `parish`, `event`, `donor`; `parish-acutis` ESLint passes, its `tsc` only the missing-`jodit-react` errors |

The browser pane here is 1024 px wide, so screenshots taken at an emulated 1440 or 1280 show only the left part of the page; widths and overflow for those sizes were measured by script, and the screenshots in the folder named `polish-*-1024` are complete.

### Not verified
Keyboard behaviour of the opening and closing groups, the screen-reader reading of the split section headings, print, the other pages' tables with real data and with many columns, and the four other apps in a browser. The table restyle reaches every list of every app.

### Regression risks in the other apps
Every list gets the new table look; every form section on a page 1280 px or wider gets the split layout (a form whose fields need the full width, for example a table inside a section, will have 192 px less); the page heading now has a wash behind it. A `FormGrid` inside an element that has no width of its own (a flex row item) would collapse because it is now a container; none found.

## 2026-11-18: Light theme pilot (Dashboard and Diocese Details)

Brief: replace the dark-purple, boxed administrative look with a premium light theme; pilot on the Dashboard and Diocese Details, then wait for approval before the other pages. The shell, tokens and shared components are shared code, so the change reaches every page of every app (rule F-15); the two pilot pages are the ones reviewed in detail.
| Area | Change |
|---|---|
| Design tokens | New palette in `theme.css` (page #F7F7FB, text #344054, secondary text #5B6478, hairline #EAECF0, purple scale on #6D45C5, soft gold #D8B66A, field border #858D9D, very light shadows). Values and measured contrast in `DESIGN-SYSTEM.md`. The secondary text is #5B6478 instead of the brief's #667085 because the latter is 4.24:1 on lavender |
| Page heading | `PageHeader` has no dark band: charcoal 24 px title, a short gold rule, an optional description, actions at the right. The page-band CSS in `base.css` is gone |
| Main area | `AppLayout` no longer draws a card around every page; pages sit on the light background; `FormActions` bar adjusted to the new padding |
| Sidebar and top bar | White sidebar, lavender active state with a purple marker, quieter section labels, indented sub-menus with a hairline rule, slim scrollbar, wider mobile drawer (brand on one line); white top bar, the organization as an outlined label with a lavender tile |
| Cards | 12 px radius, hairline border, 1 px 5 % shadow (`Card.tsx`) |
| Dashboard | Light welcome strip (gold cross tile, date, season badge), 30 px KPI figures on lavender tiles, KPI grids 2 columns up to 1279 px then 4 (`kpi`, `kpi-5`), calmer chart (dashed grid, capped bars) |
| Diocese Details | A one-line page description; sections, fields and the action bar follow the new tokens |

### Verified (stubbed data; the gateway answered at its root but no login was available, so the pages were opened with fake answers injected into the browser session only)
| Check | Result |
|---|---|
| Dashboard 1440, 1280, 1024, 768, 390, 360 | No horizontal scroll at any width. At 1024 the first version had four tight KPI columns (label touching the chevron); fixed to two columns until 1280 |
| Diocese Details 1440, 390, 360 | No horizontal scroll |
| Mobile menu 360 | A 288 px dialog; the brand wrapped onto two lines at 256 px and was fixed |
| Collapsed sidebar 1440, dark mode 1440 | Layout holds; dark values readable |
| Contrast, rendered elements | All measured pairs 5.03 to 10.46:1 (table in `DESIGN-SYSTEM.md`) |
| `npm run check` | Passes in `diocese`, `parish`, `event`, `donor`; `parish-acutis` ESLint passes, its `tsc` shows only the missing-`jodit-react` errors |

**A mistake caught on the way:** my first token script left literal `$1` text in `theme.css` (a replacement bug), so the new colours were not applied while I was looking at the first screenshots. Found when the page background still read #FAF9F6, repaired, and every screenshot of the new look was retaken after that.

### Not verified
Keyboard behaviour and the focus ring of the new sidebar states, the screen-reader reading, print, widths 1280, 1024 and 768 on Diocese Details, and any page other than the two pilot pages. Pages other than the pilot inherit the new shell and tokens but were not reviewed one by one; tables (the DataTable header still uses the lavender header band) and forms with many tabs need their own pass in the roll-out.

### Rule changes the owner should confirm
- **F-25** said the page header is the title only (no description): it now allows one short description line.
- **F-28** described the main card drawn by `AppLayout` around every page (owner instruction 2026-11-16): it is removed.

### Regression risks in the other apps
Every page of `parish`, `parish-acutis`, `event` and `donor` changes look (palette, page heading, no main card, sidebar, top bar, cards); `donor`'s AppLayout was merged by hand. Anything that depended on the dark title band or the main card's padding (a page with its own negative margins) would look off; the repository search found none, but the other four apps' pages were not opened in a browser.

## 2026-11-18: Visual refinement of the Dashboard and Diocese Details pages

Scope: only the two screens. The two reference screenshots were not attached to the request, so the work is based on the source, the earlier audit and what the pages actually render; no side-by-side comparison with the screenshots was possible. Shared parts were changed in `diocese` and copied byte-identical to `parish`, `parish-acutis`, `event` and `donor` (rule F-15); `event-acutis` keeps its own copy and was not touched.

| Area | Change | Status |
|---|---|---|
| Dashboard header | The page title band comes first and the greeting strip sits under it (it was after the strip, so the band bled into the middle of the card). The strip is one row of about 60 px on a desktop (greeting and line on the left, date and season chip on the right), stacked on a phone; the greeting is an `h2` under the `h1` | Browser tested (stubbed data) |
| KPI cards | Smaller icon tile (40 px), 24 px tabular figure, label wraps instead of truncating, a chevron and a hover/keyboard state on cards that open a module, zero and unknown figures in the quiet text colour. Three groups of 4, 4 and 5 cards ("Diocesan Structure", "Clergy And Religious", "Community And Operations"); new `Grid` variants `kpi` (2 columns on a phone, 4 from 768) and `kpi-5` (3 columns, 5 from 1536) | Browser tested |
| Charts and empty states | A chart with no values shows a short empty message instead of zero-height bars (`emptyTitle`, `emptyDescription`); `EmptyState` has a `compact` mode; the dashboard cards use it; the Bishop's Message card drops its redundant "Message" label and links to the full message; birthday, jubilee and announcement lines are 14 px (were 12 px) and the announcement title is a real title | Browser tested |
| Dashboard loading | The skeleton shows the same three groups, so the page does not jump | Not browser tested (loading state not captured) |
| Sidebar | The first section label has no top gap, later ones 20 px; collapse and tooltips unchanged | Browser tested |
| Form sections | `FormSection` is a heading (`h2`, 16 px) with a rule under it inside a card, instead of a legend on the border; it is a `role="group"` named by its heading | Browser tested |
| Fields | Required fields add a hidden "(required)" for screen readers; an error shows an icon with the text (still `role="alert"`, linked by `aria-describedby`); single selects are 36 px like the inputs (they were 38); the sticky Save/Cancel bar no longer hides a focused field (`scroll-padding-bottom`); date fields show "Format: MM/DD/YYYY" | Browser tested |
| Diocese Details | Defect fixed: the State field was cleared on every load (the form has no default values, so its first render read the state as stale), which also made the form dirty and would have triggered the unsaved-changes prompt. Placeholder "Select administrator" (was "Select bishop") and "Assigned By The System" on the Id; the History/Notes panels are real tab panels | Browser tested |
| Read-only | View-only values stay legible (full-strength text, default cursor instead of the faded disabled look); required markers and the required-field note are hidden; the editor is read-only | Browser tested |

### Checked in the browser (stubbed data, not the backend)
The backend was unavailable, so the pages were opened with fake answers injected into the browser session only (nothing in the repository). The data was invented for the test, so this checks layout, behaviour and states, not integration.

| Check | Result |
|---|---|
| Widths 1440, 1280, 768, 390, 360 on the dashboard | No horizontal scroll at any width (`scrollWidth` equals the viewport); KPI cards two per row on a phone |
| Widths 1440, 768, 390 on Diocese Details | No horizontal scroll; fields stack to one column on a phone; the last section is not covered by the action bar at the end of the page |
| Zero-data dashboard | Zeros muted, the chart and cards show their empty messages |
| Validation | An empty required field shows the icon and "Diocese Name Is Required." and the toast |
| Unsaved changes | A real sidebar link click with a dirty form opens "Leave Without Saving?"; focus is inside, the page behind is inert, Tab stays in the dialog; Stay On Page keeps the typed text and returns focus to the link. A pristine form (State no longer cleared) lets the link through |
| Read-only role | 20 of 22 controls disabled (the other two are the editor's internal textareas, the editor itself is read-only), Save hidden, Cancel kept |
| Dark mode | Diocese Details: value text 11.95:1, labels and headings 12.85:1, field border 3.56:1 |
| Skip link | Appears on keyboard focus with a visible ring |

Not browser tested: the KPI card keyboard ring, print, the screen-reader reading of the new headings and required text, widths 1280 and 360 on Diocese Details, and any page other than the two.

### Files
- **Shared (copied to the four apps):** `components/form/Form.tsx`, `FieldShell.tsx`, `FormRequiredNote.tsx`, `OptionPicker.tsx`; `components/layout/StatCard.tsx`, `WelcomeBanner.tsx`, `primitives.tsx`, `AppLayout.tsx` (sidebar spacing; in `donor` merged by hand); `components/ui/EmptyState.tsx`; `components/charts/Charts.tsx`; `designSystem/theme/base.css`.
- **Diocese only:** `modules/dashboard` (page, content, stat grid, utils, four cards), `modules/diocese/pages/DioceseFormPage.tsx`.
- `npm run check` passes in `diocese`, `parish`, `event` and `donor` (the last two through a temporary link to the diocese packages, removed); `parish-acutis` ESLint passes and its `tsc` shows only the existing missing-`jodit-react` errors.

### Regression risk in the other apps
- **`FormSection`** is a `section` with a heading, not a `fieldset` with a legend: every form in the five apps gets the new look; a script or style that targets `fieldset` or `legend` of a section will no longer match (none found in the repository).
- **Required fields** gain hidden text, and **errors** gain an icon in every form of every app.
- **`StatCard`** and **`WelcomeBanner`** change on every dashboard of the other four apps (the banner is now one compact row); their dashboards were not reviewed.
- **Single selects** are 2 px shorter everywhere.

### Remaining improvements
- Compare with the two reference screenshots once they are supplied.
- Dashboard: a trend line needs history from the API; a diocese and date-range selector, an export action and the other widgets of the original brief need backend data.
- Diocese Details: the native date picker follows the browser's language, so US format depends on the browser setting; a custom date field would fix it everywhere.
- The Jodit editor toolbar and its content area still use the editor's own styling.

## 2026-11-18: Phase 1 (approved scope)

Approved decisions: US date presentation (ISO stays on the wire), read-only users can view every record in their scope, rule F-15 preserved. The shared files below were made in `diocese` and copied byte-identical into `parish`, `parish-acutis`, `event` and `donor` (the round-1 theme and shell files went with them, so these five apps now share them). Only the Phase 1 items below were done; Phase 2 and later items were deliberately left out.

Status words: **Implemented** (in the code, compiles, lints), **Unit tested** (none: the frontend has no tests by rule F-7), **Browser tested** (opened and checked in a browser), **Backend tested** (none: the backend was unavailable), **Not validated** (not run).

| Area | What changed | Status |
|---|---|---|
| Unsaved changes | `useUnsavedChangesGuard` (react-router `useBlocker` + `beforeunload`, dialog "Leave Without Saving?" with Leave / Stay On Page, no prompt when the form is pristine, suppressed while `isSubmitting`); `Form` takes `dirty`, `submitting`, `readOnly`; applied to the full-page forms of the Diocese app and to the User Rights grid (which also confirms before switching role with unsaved changes) | Implemented. Not validated at runtime |
| Read-only | `Form readOnly` disables every bound control (each `Form*` binding reads `FormReadOnlyContext`) and shows a view-only note; the Jodit editor goes read-only with no toolbar; every list opens its record for every user (row click, `View` action), `Edit` and `Delete` stay writer-only; Bishop's Message has a reading view for non-writers. No API or permission change | Implemented. Not validated at runtime |
| Dialog accessibility | `useDialogFocus`: focus moves into the dialog, Tab is trapped, `#root` is `inert`, focus returns to the trigger, nested dialogs only trap the top one; used by `Modal` and by the mobile menu (now a real dialog, Escape closes it); skip link; the collapsed sidebar scrolls; menu button, tabs, option picker and tooltip follow the WAI-ARIA patterns | Implemented. Not validated at runtime |
| Pastor Transfer | The confirmation is a review dialog: people affected, name, from parish and role, to parish and role, effective date, Confirm Transfer and Cancel. Nothing is sent before Confirm Transfer. The effective date shown is the day of confirmation: the API takes no date and the procedure stamps the confirmation time (UTC) | Implemented. Not validated at runtime. A real effective date needs a backend field |
| Contrast and dark tokens | New semantic tokens (`--field-border`, `*-400` and `*-text` status colours, `--chart-*`, `--z-*`); success and warning buttons on 700 fills; gold text on gold-700; `dark:` variants; reduced motion stops loops; 16 px inputs; 24 px minimum targets (ratios in `DESIGN-SYSTEM.md`) | Implemented. Ratios computed from the token values. Field border and 16 px input text **browser tested** on Forgot Password |
| Print | One Print button per report fetches every page of the current query and prints a letterhead sheet with the report title, the applied filters, a repeating header row and no controls; meeting minutes print as a document; the table toolbar's own Print icon is hidden on report tables (`hidePrint`); `DataTable` and `PageHeader` carry print rules | Implemented. Not validated: print preview never opened |
| Dates | `formatDate` was `MM/dd/yyyy` and `formatDateTime` `MM/dd/yyyy h:mm a`; since 2026-12-02 they are `d MMM yyyy` and `d MMM yyyy, h:mm a`; wire helpers unchanged; there is no time-zone setting in the app or the API, so the browser zone is used | Implemented |
| Performance | The chart library is no longer preloaded (initial JavaScript 1,223,721 B to 857,711 B); named vendor chunks; logo 125 kB to 6 kB; `color-scheme` meta is `light` | Implemented and built. No chart request on Forgot Password and no chart preload in `dist/index.html` (**browser tested**) |
| DataTable | Keyboard-operable rows, `error` and `onRetry`, `rowLabel` (accessible row-action names) and unique row-action ids (`menuItemEditPriest12`), `hidePrint`, wrapping pagination, a header that sticks, fullscreen under dialogs | Implemented |

### Files
- **Diocese app (105 changed):** 46 shared files under `src/app`, `src/designSystem`, `src/assets`, plus `vite.config.ts` and `index.html` (4 are new: `hooks/useDialogFocus.ts`, `hooks/useUnsavedChangesGuard.tsx`, `form/FormReadOnly.ts`, `utilities/liturgicalCalendar.ts`); 59 files in the modules announcements, bishop-message, dashboard, data-acquisition, diocese, general-settings, institutes, ministries, ministry-groups, mission-parishes, parishes, pastor-transfer (new `PastorTransferReviewModal`), priests, religious-people, reports (print sheet and hook), staff, user-rights and vicariates.
- **parish, parish-acutis, event, donor (46 each):** the shared files. `vite.config.ts` keeps each app's own port. In `donor` the two files with its own code (`AppLayout` organization name, `bound.tsx` `FormPhoneField`) were merged by hand, and its phone field also honors read-only.
- **event-acutis:** not synced (see outstanding).

### Checks
`npm run check` (tsc, ESLint with zero warnings, Vite build) passes in `diocese`, `parish`, `event` and `donor`. `event` and `donor` have no installed packages, so the check ran through a temporary link to the diocese packages (same dependency versions), removed afterwards. `parish-acutis`: ESLint passes; `tsc` stops on 2 errors caused by `jodit-react` missing from its `node_modules` (declared in its `package.json`; the unchanged code fails the same way), so its build was not run. There are no frontend unit tests (rule F-7) and the backend was not touched.

### Outstanding
- `event-acutis` keeps its own copy of the shared code (outside the byte-identical set): 19 files differ or are missing, so none were copied. It needs its own pass.
- `parish-acutis` needs a package install (`npm ci`) to finish its check and build.
- Backend needs: an effective date (and reason) on Pastor Transfer; the other needs listed in `UIUX-IMPROVEMENT-PLAN.md`.
- Print: a blank trailing sheet is possible, because the rest of the page is hidden with `visibility` and still takes space. Check in print preview.
- Disabled overflow-menu row actions cannot show a reason (`MenuDropdown` has no slot); only direct row buttons do.
- Pages that use `Tabs` have not wrapped their panels in `TabPanel` yet, so the active tab's `aria-controls` points to an id that no panel has.
- `Modal`, `AppLayout` and the toast keep their own z-index numbers; the `--z-*` scale is defined but only the table follows it.
- The other four apps now show the new violet welcome banner and palette on their dashboards (shared code).
- Phase 2 has not been started.

## 2026-11-18: Audit documents
`UIUX-AUDIT-REPORT.md`, `UIUX-IMPROVEMENT-PLAN.md`, `DESIGN-SYSTEM.md`, `PAGE-VALIDATION-REPORT.md` and this file, in `Doc/Frontend/UIUX/`.

## Outstanding
Everything in `UIUX-IMPROVEMENT-PLAN.md` (phases 1–5) waits for approval. The architecture notes record the round-1 deviation in `.claude/architecture/Diocese/frontend.md`; `.claude/architecture/Platform/frontend.md` is not yet updated.

## 2026-11-25: EventGive branding (`event` and `donor` only)
App name EventGive, teal primary scale (#184F66) with a green secondary scale in `theme.css`, new logos and `favicon.webp`, rewritten `BrandLogo`, `AuthShell` as an inset rounded brand panel (token `bg-brand-panel` #f0f4f5, label "Event & donor management", no feature icon row, one contained product window with margins on both sides: four equal metrics, Upcoming Events list, Annual Giving Campaign with Recent Donations; neutral sample wording; copyright pinned to the bottom of the form column, no support links) beside an open borderless form column, LoginPage as in Catholic Manager ("Welcome back", "Sign in to your EventGive account.", labels "Email" / "Password", ids txtEmail / txtPassword / btnSignIn, Mail / Lock icons, Sign in with a LogIn start icon, Session expired alert; sign-in texts are sentence case by owner request, an exception to F-12, toasts titled "Welcome back"; donor keeps "Forgot password?" and its routed page is `modules/sign-in/SignInPage.tsx` ("New to EventGive?"); event has no forgot-password and shows a two-line access note ("Authorized access only" / "Need access? Contact your administrator.", 20 px `ShieldCheck`); `FieldShell` error state subtler in both apps; `AuthShell` without arch decoration, grid 35%, "Sample overview" label, description in owner wording with "Catholic mission", metric "Campaign Progress", metric tiles on a 0.8/1.1/1/1.5 grid, all sample totals and bar widths derived from the sample rows), Inter throughout, field-border #81909b (3:1 on white, WCAG 1.4.11). Follow-up: quiet, neutral app shell (plain `PageHeader` with 24 px title, neutral `StatCard` and organization chip icon tiles, `--font-heading` Inter Variable) and tighter field spacing (`FieldShell` message line 16 px, `FormSection`/`FormGrid` gaps, field pitch about 32 px instead of about 42 px; `Form` default gap unchanged, new `compact` prop with 6 px stack gap, pitch about 28 px, on the sign-in pages only). Not visually verified signed in (database unreachable). The purple and violet values above do not apply to these two apps. Notes: `.claude/architecture/Platform/frontend.md`, "EventGive branding and sign-in".

## 2026-11-25: Event dashboard redesign (`event` app only)
Header row (title, date line with the liturgical season, period select without a visible label: All Time / This Month / Last Month / Next Month / Pick A Month, because the API filters by one month only; New Event button for a role with write access), six KPI cards (`kpi-6`: Total Events, Confirmed Bookings, Total Attendees, Total Finance, Awaiting Payment, Overdue Tasks), Event Schedule (compact, ongoing first, max 6) with Action Center (counts and up to 4 pending tasks with Complete), Event Status donut with Financial Collection bars per currency, Event Readiness with Fundraising Progress (bar capped at 100, label shows the real percentage). New shared chart code `charts/chartTheme.ts` and `ChartPanels.tsx` (sr-only data tables, reduced motion) and the tokens `--chart-primary`, `--chart-secondary`, `--chart-tertiary` (#5f93a9, the lightest brand teal is only 1.7:1), `--chart-neutral` in light and dark (`donor` got the tokens only). Dashboard card images, sponsor and speaker tiles were removed. Not built, the API has no history or donor series: monthly event activity, registration and attendance trend, monthly financial trend, donor engagement; no quarter, year or custom range. Checked in the browser with sample data injected in the session only, light and dark, 1440 to 375 px, no horizontal overflow; not verified against the real API (database unreachable). Notes: `.claude/architecture/Event/frontend.md`, "Dashboard redesign".

## 2026-11-25: Icons: Font Awesome Free (`event` and `donor` only)
Both apps use the same icon library as Diocese and Parish: `lucide-react` removed, `@fortawesome/*` added (^7.3.1, react-fontawesome ^3.5.0), wrapper `src/app/components/icons/fontAwesome.tsx` copied from `diocese` (components under the lucide names, `AppIconComponent`, `IconProps`) plus 32 icons the two apps use. 133 files in `event` and 119 in `donor` changed their import. `npm run check` passes in both; Event login and dashboard checked in the browser. Not done (next step, owner chose icons first): aligning the page layout, toolbar and dashboard structure with the Diocese app. Notes: `.claude/architecture/Event/frontend.md`, "Icons: Font Awesome Free".

## 2026-11-25: Dashboards in the Diocese pattern, step 1 (`event` and `donor` only)
Both apps got the Diocese `src/app/components/workspace` components (`PageToolbar`, `Card`, `CardGrid` + `CardCell`, `CardLink`, `CardActions`, `KpiCard`), copied from `diocese`; `PageToolbar`'s negative margins are adapted to the page padding `px-4/6/8 py-6`. Event dashboard: `PageToolbar` (date and liturgical season as caption, organisation name as title, period selects and New Event in the actions; no Add New menu, New Event is the only create route) and a 12-column `CardGrid`: six `KpiCard` count cards (View All only with Read access through the new partial `DashboardCardLink`, Add for events), Event Schedule (7) with Action Center (5), Event Status (5) with Financial Collection (7), Event Readiness (6) with Fundraising Progress (6); the chart panels sit in the workspace `Card`; Recharts is kept. Donor dashboard: `PageHeader` and `WelcomeBanner` replaced by `PageToolbar` (date caption, organisation name, description for the donor role); Donor, Admin and Super Admin views are `CardGrid` layouts, `StatCard` replaced by the new partial `DashboardKpi` (`KpiCard` with period and second figure on the bottom line and a View All link), `PrimaryCard` replaced by `Card` (also in `app/components/charts/Charts.tsx`). Other list and form pages already matched Diocese. Not done: other Donor pages beyond the dashboards. Checked: `npm run check` in both; Event dashboard in the browser with sample data injected in the session (light and dark, 375 to 1440, no overflow); Donor dashboards not checked in a browser. Notes: `.claude/architecture/Event/frontend.md`, "Diocese alignment, step 1".

## 2026-11-25: One-panel sections and real tabs (`event` and `donor` only)
Copied from `parish`: `workspace/Section.tsx` (`SectionPanel`, `Section`, `SectionRow`, exported from the workspace barrel) and `ui/Tabs.tsx` (bordered tabs, rounded top, shared baseline, active tab joins the panel with a 3 px brand top edge, optional `icon`; replaces the underline tabs). The Event view page (`/events/:id`) is one `SectionPanel` of sections with icon tiles, descriptions and hairlines (Basic; Schedule beside Where And Who; Fund Raising And Sharing beside Greetings; Cover Images beside Organizer Logo; Content beside Registration And Promotions), same fact and button ids; the Donor Event Details page is one `SectionPanel`. Checked: `npm run check` in both; Event view page and Events list tabs in the browser with injected sample data (light); Donor pages not viewed in a browser. Not converted yet: other card-style pages (survey results, badges panel); dashboards stay in the Diocese card-grid pattern. Notes: `.claude/architecture/Platform/frontend.md`, "Section panel and tabs (event, donor)".

## 2026-11-25: Tighter gutter and one page panel (`event` and `donor` only)
Following Diocese and Parish. The `AppLayout` `main` gutter is `px-3 py-3 sm:px-4 lg:px-4` (was `px-4 py-6 sm:px-6 lg:px-8`) and the `PageToolbar` margins are the Diocese values (`-mx-3 -mt-3`, `px-3 pt-3 pb-3`, `sm`/`lg` `-mx-4 px-4`). `PagePanel` (copied from `parish` into `layout`, exported from the barrel) holds tabs, filters and tables in one panel: title band on top (`claimTitleSlot`), content `space-y-4 p-3 sm:p-4`. It provides `CardLevelContext` (from `ui/Card.tsx`, default `'primary'`, value `'secondary'`); `DataTable` takes its level from `level` or the context, so tables inside are secondary cards. Converted: Event Events list, Surveys list, Events Calendar; Donor Donations, Donors, My Giving, Failed Donations, Groups, Organization details, Pledges, Surveys list and the five donation reports. Not converted: Event Checklist and pages with a picker or several unrelated blocks, Donor form pages. Checked: `npm run check` in both; Event Events list in the browser with injected sample data (light); Event calendar and Donor pages not viewed.

## 2026-11-25: Diocese shell and more panels (`event` and `donor` only)
Sidebar: light grey wash (`bg-line-strong/15`) with a soft right shadow, white brand block with a bottom hairline and shadow, semibold links (active `bg-primary-100/80`, hover `bg-line-strong/25`). Header: white with a soft shadow; the collapse/expand toggle (`ibtnToggleSidebar`) moved from the foot of the sidebar to the header next to Open Menu (large screens only); the Organization chip is a bordered white rounded chip with a soft gradient icon tile. `PageHeader` title band: grey wash (`bg-line-strong/30 px-5 py-1.5`), gradient icon tile (`size-8`) or gradient accent bar, title `text-lg sm:text-[1.25rem]` semibold. `PagePanel` also wraps Event Profile and Event Settings, and Donor Change Password, Subscription, Survey Response, Giving Tree and Invited Tree (inner cards became secondary: Event `ChangePasswordCard`, Donor `EventTreeView`). A static audit found no other staff page without a panel; participant pages and Coming Soon keep their own layout. Checked: `npm run check`; Event Events list in the browser (light). Not viewed: Donor pages, collapsed sidebar.

## 2026-11-25: Title in the first panel, button order, Modal (`event` and `donor` only)
Following Diocese. A primary `DataTable` (not full screen, not embedded) and, in Event, `FormPanel` draw the `claimTitleSlot` title band at the top of their card (Roles: title and Add Role in the table card). Donor got `FormPanel` afterwards (last entry). New `ui/actionOrder.tsx` (`inActionOrder`): Cancel first, primary action last, also in the DOM; `FormActions` (`bar`: sticky, centred, buttons 44 px at the time and 36 px since the type scale entry below, margins `-mx-3 -mb-3` and `sm:-mx-4`; `inline`: right-aligned) and the `Modal` footer apply it. `Modal` redesigned (optional `icon` tile, 20 px semibold title, blurred slate backdrop, deep soft shadow, hairlines, grey footer band with buttons at the right); `ConfirmDialog` copied from `diocese` (tinted icon chip, Cancel before Confirm). Checked: `npm run check` in both; Event Roles list and Complete Task confirm dialog in the browser (light, sample data). Not viewed: Event form pages, all Donor pages.

## 2026-11-25: Donor form pages in one panel (`donor` only)
`form/FormPanel.tsx` (`FormPanel`, `FormPanelSection` with an `actions` slot in the section title row) and `form/sectionIcon.tsx` copied from `event`. `Form` groups adjacent page-level `FormSection`s (also inside a `Show`) into one `FormPanel` (`groupSections`, as in Event); a primary `FormSection` outside a `Form` wraps itself in a `FormPanel`; `FormPanel` claims the title band. Secondary and tertiary sections stay cards. Checked: `npm run check` passes in both apps. Not viewed in a browser (no Donor dev server or session); sections wrapped in another element draw as their own panel, so a page may show more than one panel until reviewed.

## 2026-11-25: Type and control scale (`event` and `donor` only)
Lowered to the usual SaaS size. Field text 14 px on a desktop, 16 px on a phone (no zoom on focus; `text-base sm:text-sm` in `FieldShell` `fieldBase`, `fieldHeight`, `fieldMinHeight`); field labels 14 px (were 15); form panel section titles 16 px semibold, 20 px icon, 13 px description (were 18 px bold, 24 px icon); page action bar buttons the normal 36 px (the large 44 px was removed from `FormActions` `bar`); `KpiCard` figure 32 px and label 14 px (were 38 and 15). The 48 px `lg` field and 44 px `lg` button stay for the sign-in page. `Form` recognises `FormSection`, `Show` and `FormRequiredNote` also by `displayName`, so a hot reload cannot split sections into separate panels (a browser holding the older copy needs one full refresh).

## 2026-11-26: Simpler list filters (News, Newsletters, Circulars, Events; diocese and parish)

Owner decision: at most three filters above a list table; the other filters are removed (not moved), and the list query no longer sends them. A shared `MoreFilters` drawer was added for them earlier the same day and removed again: there is no `MoreFilters` component in any app. The table toolbar (Export, Columns, Fullscreen, Search) and the table columns (Type, Featured ...) are unchanged.

| List | Filters kept (diocese / parish) | Filters removed (diocese / parish) |
|---|---|---|
| News | Category, Status / Source, Category, Status | Type, Featured |
| Newsletters | Publication, Year, Status / Source, Publication, Status | Featured / Year, Featured |
| Circulars | Category, Status, Year / Source, Status, Pending Acknowledgment | Issued By, Language, Featured / Category, Issued By, Year, Language, Featured |
| Events (List tab) | When, Category, Status / Source, When, Category | Featured / Status, Featured |

The Month tab of Events and the Convert To News action are unchanged. The Featured option lists of the four modules (both apps) and, in `parish`, the Year option helpers of Newsletters and Circulars went with their filters; the parish Circulars list no longer loads the lookup options. `npm run check` passes in `diocese`, `parish` and `parish-acutis`; not viewed in a browser.

## 2026-12-03: EventGive parity pass (`donor` only)

The Donor app takes the look of the latest EventGive (`event`) app; `event` is the reference and was not changed. Presentation only: no page, route, service, validator, API call or business rule changed, and no component prop was removed.

| Area | Change |
|---|---|
| Header | Tooltips placed: Open Menu and Collapse Sidebar on the right, theme toggle on the left; tips flip to the other side when they would leave the window; the brand mark beside the menu button on a phone |
| Tooltip | Primary-coloured bubble, bold white text, pointer towards the control; field-hint tooltips use the same colours |
| Page header | No icon tile before the title; the actions shrink and wrap on a narrow screen |
| Dashboard | Compact KPI cards with a soft semantic tone each (money success, gifts secondary, people and events primary, retention info, time-bound warning); View All drawn as a small outline button |
| Tables | Compact 13 px tinted header with tooltips for cut captions, sort arrow on hover, compact zebra rows, grid in a rounded frame, 24 px row action buttons |
| Alert, Tabs, Cards | Slim alert with a left accent bar; compact tabs and card padding |
| Dialogs | Slim tinted header, bordered Close, slim footer with centred buttons; a form's own Save / Cancel row in a dialog becomes the footer band |
| Uploads | Round upload badge, outline Browse button, the chosen image in the badge |
| Pickers and dropdowns | Neutral day / month / year / time text, brand-tint hover, ringed today, muted outside days (they were teal: the copied diocese controls used the teal `secondary` scale as grey, and several of its shades do not exist in this theme); dropdown option rows 14 px with brand-tint hover and a firmer selected tint |

Kept: "* Indicates A Required Field" and "Discard Changes?" in Title Case (rules F-12 and F-21; `event` writes them in sentence case). Verified with `npm run check`; the signed-in pages were not viewed in a browser.

## 2026-12-04: EventGive / Donor look (`parish-acutis` only)

Owner decision 2026-12-04: bring the newer presentation of the Event (EventGive) and Donor apps into Parish Acutis **in that app only**. The changed shared files now differ from `parish`, `diocese` and `congregation` (accepted deviation from F-15, like Donor's). Presentation only: no route, permission, API, data or dependency change. Parish Acutis keeps its own brand tokens (it has no `secondary` token, so Donor's gray-`secondary` problem cannot occur), its Save-first button order (F-21), the row name in row-action labels (`rowLabel`) and its `FilterBar` (`fit` / `tight` / `wide`).

| Change | Files (`Source/Frontend/parish-acutis/src/...`) |
|---|---|
| Header: the app mark beside the menu button on a phone, followed by the organisation name as plain text cut short with an ellipsis (owner request 2026-12-04; from a tablet up the name is a bordered chip with a church tile), the left padding beside the sidebar reduced; tooltips of the menu and collapse buttons open to the right, of the theme toggle to the left (`IconButton` `tooltipSide`) | `app/components/layout/AppLayout.tsx`, `app/components/ui/IconButton.tsx` |
| Sidebar 18 rem wide (was 16), sub-items with their icon, 13 px and truncated | `app/components/layout/AppLayout.tsx` |
| Tooltip: bold white text on the brand colour (`primary-700`, dark `primary-600`), fade-in; same `content` API and flip logic | `app/components/ui/Tooltip.tsx` |
| Page title: no icon tile or accent bar in front of the title; with no table or panel to hold it, no card band around the title row | `app/components/layout/PageHeader.tsx` |
| Dashboard figures in the interface font, quiet neutral icon tiles for the info, warning and danger tones | `app/components/layout/StatCard.tsx` |
| Tables: compact header (6 px) and rows (4 px), a tooltip with the full title on every column header, 24 px row-action buttons. An `embedded` table (User Rights, the Liturgy Calendar view and grid) uses the full width of the card it sits in: no side padding on its grid, toolbar or pager (`DataTablePagination` `flush`), so it lines up with the fields above it (owner request 2026-12-04) | `app/components/dataTable/DataTable.tsx`, `DataTablePagination.tsx`, `RowActions.tsx` |
| Tabs compact (`px-3 py-1`, 14 px) | `app/components/ui/Tabs.tsx` |
| Alert slim: a 4 px accent bar, 16 px icon, title and text on one line | `app/components/ui/Alert.tsx` |
| Dialogs: tinted header band with an optional `icon` tile, bordered Close button, a body with 24 px side padding, a quiet grey footer band with the buttons centred; a form's inline Save and Cancel row inside a dialog takes the same band (`modalLayout.ts`: `ModalLayoutContext`, `useModalLayout`, `MODAL_ACTION_BAND`) | `app/components/ui/Modal.tsx`, new `app/components/ui/modalLayout.ts`, `app/components/formControls/Form.tsx` (`FormActions` `inline`) |
| Confirm dialog: a soft ring around the tone icon | `app/components/ui/ConfirmDialog.tsx` |
| Details: `Fact` label bold, same size as the value (14 px) | `app/components/layout/Fact.tsx` |
| `Grid` `cols="pair-lg"` / `"pair-xl"` and an `align` prop (no page uses them yet) | `app/components/layout/primitives.tsx` |
| Dropdown option rows 14 px with a brand tint on hover and selection | `designSystem/theme/styles/componentStyle.ts` |
| File upload: a round badge (the chosen image, or the upload icon) when no preview is given, an outline Browse button, field background, a `tall` option, thumbnails in a multi-file list | `app/components/formControls/FileDropzone.tsx` |
| Required note: "Indicates a required field" (sentence case), the asterisk in the danger colour also in the inline note. In a dialog it sits at the top right of the body, just under the header, wherever the form writes it (owner request 2026-12-04; `Modal` draws an empty slot there, `ModalNoteSlotContext` / `useModalNoteSlot` in `modalLayout.ts`) | `app/components/formControls/FormRequiredNote.tsx`, `app/components/ui/Modal.tsx`, `app/components/ui/modalLayout.ts` |

Not taken: Donor's disabled `CommonSwitch` track (with this app's disabled class it would leave the track without a colour; the switch is already 36 x 20 by default), Donor's `PagePanel` card-level context (needs a `Card` change), `ImageUploadPanel` (no page here shows a large image beside its upload), Donor's `FilterBar` and `actionsColumn` signature, the Event / Donor colours. `npm run check` passes in `parish-acutis`.

### Page panels (owner requests 2026-12-04, `parish-acutis`)

- **Congregation Requests review** (`/congregation-request`, `CongregationRequestReviewPage`): title "Congregation Requests" (as the list and its menu entry); one `PagePanel` holding the request details (`SecondaryCard`), the similar congregations table (`level="secondary"`), Link To Existing and the action bar as the panel footer.
- **CFR Sync** (`/cfr-sync`, `CfrSyncPage`): the "CFR Sync" page title band and one `PagePanel` holding the Diocese / Parish buttons, the Task radio group and the chosen task (as Liturgy Calendar); the card titled with the task name is gone, the selected radio option names the task.
- **Profile** (`/profile`, `ProfilePage`): one `PagePanel` under the title holding Account Information, Personal Details and Change Password as `SecondaryCard`s (`ChangePasswordCard` is a secondary card now).
- **Import Readings** (`LiturgyReadingImportPage`): one `PagePanel` under the title holding the stepper and the step content (no separate card); Back, Next or Save, and Cancel are the panel's footer bar (`FormActions variant="footer"`).
- Checked: every other routed page already has its title band in a panel (a table card, a form panel or a `PagePanel`); the dashboard keeps its title and figure tiles.

### Button order on pages: Cancel first (owner decision 2026-12-04, `parish-acutis`)

Every page action row of the app shows Cancel first, then the other buttons in the order the page writes them (Cancel, Save; Cancel, Approve As New, Link To Existing, Reject; Cancel, Back, Next or Save). One change in `FormActions` (`app/components/formControls/Form.tsx`, `cancelFirst`, as in the Donor app) covers the 13 page bars and footers and the in-page rows of Forgot Password, Reset Password and Change Password; the Cancel button is found by its `btnCancel{Feature}` id. Dialog rows keep their order (the form dialogs Save first; `ConfirmDialog` was already Cancel first). The DOM order is the visual order, so Tab reaches Cancel first; Enter still submits the form (Cancel is never a submit button). This replaces the Save-first order of rule F-21 in this app only.

### Title band rule (owner request 2026-12-04, `parish-acutis`)

The page title band ends with the same 1 px `line-strong` rule on every page: a form page already had it (the `FormPanel` divider); a table card's title band had a lighter `line` rule and now uses `line-strong` (`DataTable.tsx`); a `PagePanel` page had none and now has it (`PagePanel.tsx`: Congregation Requests view, CFR Sync, Profile, Liturgy Calendar, Import Readings). The rule is hidden with the band when a panel holds no title. Classes only; no layout or behaviour change.

- **Change Password card centred (owner request 2026-12-04):** `FormActions` takes `align` (`end` by default, `center`) for an `inline` row outside a dialog; the Profile Change Password card uses `align="center"` (Cancel, Change Password), like the page bars. Forgot Password and Reset Password keep their right-aligned row; dialogs are unchanged.

## 2026-12-04: EventGive / Donor / Parish Acutis look (`congregation` only)

Request 2026-12-04: bring the presentation of Event (EventGive), Donor and Parish Acutis into the Congregation app, **in that app only**. The shared-code part is the Parish Acutis change of the same day (section above, commits `886902b5`, `2ba7b810`, `00951d8b`, `9044ce86`), applied to Congregation's own copy as the same diff: the 20 changed shared files now match `parish-acutis` byte for byte (`DataTable.tsx` and `primitives.tsx` keep the differences Congregation already had: its `searchPlaceholder` prop, no `searchAllColumns`, no `FilterBar` `fit` / `tight` / `wide`). They differ from `parish` and `diocese` (accepted deviation from F-15, as for Parish Acutis and Donor). Congregation's theme is the same file as Parish Acutis's and has no `secondary` token, so Donor's gray-`secondary` problem cannot occur. Presentation only: no route, permission, API, data or dependency change.

| Change | Files (`Source/Frontend/congregation/src/...`) |
|---|---|
| Shared components: compact table header, rows and 24 px row actions with column-header tooltips, `embedded` tables, compact tabs, slim alerts, brand tooltip with sides, page title with no icon, title band rule on every panel, quiet stat tiles, bold `Fact` labels, dialog header / body / footer bands with the required note at the top right of the body, confirm-dialog ring, dropdown option rows, round upload badge and outline Browse, `Grid` `pair-lg` / `pair-xl`, header and sidebar refinements, `FormActions` Cancel first on pages and `align="center"` | the 20 files listed in the Parish Acutis section, new `app/components/ui/modalLayout.ts` |
| Away & Abroad and Assignments: Add Absence / Add Assignment moved from the filter row to the right of the page title (`PageHeader` `actions`, same ids, captions, icon, permission and navigation state); the Member Details tabs keep their own Add beside the filter | `modules/congregation/members/pages/AbsenceListPage.tsx`, `AssignmentListPage.tsx`, `components/AbsencesList.tsx`, `AssignmentsList.tsx` |
| Member Details: the open tab sits inside the page panel with the tabs; Person, Membership, Transfer History and Formation are secondary cards; the Assignments and Away & Abroad tables of a member are secondary-level tables (the list pages keep the primary table card) | `modules/congregation/members/pages/MemberDetailsPage.tsx`, `partials/MemberDetailsTab.tsx`, `partials/MemberFormationTab.tsx`, `components/AbsencesList.tsx`, `AssignmentsList.tsx` |
| My Profile: one page panel with secondary cards (Account Information, Congregation Details, Change Password); Change Password buttons centred | `modules/profile/pages/ProfilePage.tsx`, `partials/ChangePasswordCard.tsx` |

Standards note: the shared `FormActions` now puts Cancel before Save on pages (the Parish Acutis owner decision of 2026-12-04); the written rule F-21 still says Save first, so the skill and F-21 need the owner's update if the order is to hold everywhere. `npm run check` passes in `congregation`. Not browser-verified when written (the app was signed out).

## 2026-12-04: Row action colour (`event`, `donor`, `parish-acutis`, `congregation`)

Owner request 2026-12-04: every row-action icon button of a table takes the theme primary colour of its app, like the other icons. That includes Delete and the "..." More button. The tone is `IconButton` `primary`: `primary-600`, dark `primary-300`, with the brand-tinted hover. Before this change Delete was red and More was grey.

A red item inside the "..." menu stays red. The action name in the tooltip and the accessible name still says what each button does.

File: `src/app/components/dataTable/RowActions.tsx` in the four apps, where `ROW_ACTION_TONE` replaces `toneOf`.

`parish`, `diocese`, `seminary` and `event-acutis` keep a red Delete and a grey More. That is an F-15 difference for `parish-acutis` and `congregation`, which already differ from `parish`.

`npm run check` passes in the four apps. Event's build still prints its existing chunk-size notice for the 768 kB `esm` bundle. Not browser-verified.

## 2026-12-04: US date format in date fields (`event`, `donor`, `parish-acutis`, `congregation`)

Owner request 2026-12-04: every date field shows and takes dates in the US order month, day, year (`MM/dd/yyyy`). Values sent to the API do not change: they stay `yyyy-MM-dd`. Fields that had no explicit `outputFormat` keep their old output.

| App | Change | Files |
|---|---|---|
| `donor`, `parish-acutis`, `congregation` | All `DatePicker` callers already passed `format="MM/dd/yyyy"`. The picker now also uses that format for the rest of the field. The empty placeholder shows the field's own format instead of a fixed `dd/MM/yyyy`. An invalid typed date says "Enter a valid date in MM/dd/yyyy format.". Typing gets a US mask: digits are grouped as `MM/dd/yyyy`, a single month or day digit gets a leading 0, the month is capped at 12 and the day at 31, and impossible dates (`02/30`) are rejected. The day-first mask and message are unchanged for a `dd/MM/yyyy` field. | `src/app/components/formControls/pickers/dateInputMask.ts` (`sanitizeMdyMaskDigits`, `formatMdyInputMask`, `isMdySlashDisplayFormat`), `pickers/DatePicker.tsx` |
| `event` | The date field (read-only, it opens the app calendar) shows `12/25/2026` instead of `25 Dec 2026`, using the existing `toUsDate`. | `src/app/components/form/TextField.tsx` |

Not changed: date text in tables, details and exports (`formatDate`, `d MMM yyyy`). `npm run check` passes in the four apps. The mask and parser were tested against the real files (bundled with rolldown). Not browser-verified.

## 2026-12-04: Table dates on one line (`event`, `donor`)

Owner request 2026-12-04: a date in a table stays on one line ("30 Jan 2027", not "30 Jan" over "2027"). Its column takes the width of the date.

A body cell whose value is date text gets `whitespace-nowrap`. Date text means:

- `d MMM yyyy`, with or without `, h:mm a`;
- `MM/dd/yyyy`, with or without a time;
- the long `EEEE, MMMM d, yyyy`;
- an ISO date or date-time.

The check is in the new `src/app/components/dataTable/dateCell.ts` (`isDateCellValue`), used in `DataTable.tsx`. In Donor it is added next to the existing `meta.nowrap`. Every other cell (names, places, amounts) wraps as before. No column definition, sorting, export or data change.

`parish-acutis` and `congregation` already keep every cell on one line: `truncate`, at most 320 px, so a date always fits. They are unchanged.

`npm run check` passes in the four apps. The pattern was tested on sample values. Not browser-verified.

## 2026-12-04: Donor Event Details table on one line (`donor`)

Owner request 2026-12-04: on Event Details (`/events`), every cell of the events table stays on one line. That covers Event Name, the dates, Location, the amounts, the badges and the counts. Each column takes the width of its longest value, and the table scrolls sideways inside its card.

Change: the page adds `meta.nowrap` to each data column through a local `oneLine` helper. Alignments, sorting, links, badges, row actions and the column menu are unchanged. The shared `DataTable` is not changed for this. File: `Source/Frontend/donor/src/modules/administration/events/pages/EventListPage.tsx`.

`npm run check` passes in `donor`. Not browser-verified.

## 2026-12-04: US date text everywhere (`event`, `donor`, `parish-acutis`, `congregation`)

Owner request 2026-12-04, raised on Donor's Event Details table: dates in tables, details, exports and print use the US order month, day, year, like the date fields.

| Function (`src/app/utilities/dateFormat.ts`) | Before | Now |
|---|---|---|
| `formatDate`, `formatDateMedium` | `30 Jan 2027` | `01/30/2027` |
| `formatDateTime`, `formatDateTimeMedium`, `formatUtcDateTime`, `formatNowDateTime` | `30 Jan 2027, 9:30 AM` | `01/30/2027 9:30 AM` |
| `formatEventWindow` (`event` only) | `Friday, 30 April 2021, 9:00 AM - 5:00 PM` | `Friday, April 30, 2021, 9:00 AM - 5:00 PM` |

`formatLongDate` (`Wednesday, November 18, 2026`) and `formatUsDateTime` were already US. Nothing reads these texts back, and values sent to the API stay `yyyy-MM-dd` / ISO, so no request changes. The new texts still match the one-line date rule (`dateCell.ts`). `npm run check` passes in the four apps. Not browser-verified.

## 2026-12-04: Charitable Donation status icon (`donor`)

Owner request 2026-12-04: on Charitable Donation (categories), the status row action now shows an icon that matches the row's status. An Active row shows a check (`CircleCheck`), and an Inactive row shows a ban sign (`Ban`). Before, each icon showed the action instead: Ban to deactivate, a check to activate.

The label, tooltip and accessible name still name the action ("Deactivate" / "Activate"). The confirm dialog and the request are unchanged. File: `Source/Frontend/donor/src/modules/administration/categories/pages/CategoryListPage.tsx`.

Other Activate / Deactivate toggles are not changed. Those are Donor Details and Congregation Users (user icons), and Parish Acutis's Congregation Users tab (Ban).

`npm run check` passes in `donor`. Not browser-verified.

### Same rule on the Congregation Users tab (owner request 2026-12-04, `parish-acutis`)

On the Congregation Users tab, the Deactivate row action now shows a check for an Active user and a ban sign for an inactive user. The Deactivate button is still disabled on an inactive user, because this tab has no Activate action. The label, tone, confirm dialog and request are unchanged.

File: `Source/Frontend/parish-acutis/src/modules/administration/congregations/pages/partials/CongregationUsersTab.tsx`. `npm run check` passes in `parish-acutis`. Not browser-verified.

### Actions column title (owner request 2026-12-04, `donor`)

Every Donor table with row actions now shows a visible "Actions" title over that column, as Event, Parish Acutis and Congregation do. This covers the 21 pages that use `actionsColumn`.

`actionsColumn`'s third parameter `header` now defaults to `'Actions'`. A page can still pass its own title, or `''` to keep a title read only by screen readers. File: `Source/Frontend/donor/src/app/components/dataTable/RowActions.tsx`.

Donor Details was the only page that passed its own title ("Action"). It now uses the default "Actions" (`DonorListPage.tsx`).

The same title is used across the four apps. Event, Parish Acutis and Congregation already show "Actions" through their `actionsColumn`. Two tables build their own actions column, and both now say "Actions" too: Donor Payment Methods (`modules/my-activities/giving/pages/PaymentMethodsPage.tsx`, which had no title) and the Parish Acutis CFR Sync list (`modules/settings/cfr-sync/pages/partials/CfrSyncListCard.tsx`, which said "Action"). Event Badge Templates already said "Actions". `npm run check` passes in `donor` and `parish-acutis`.

`npm run check` passes in `donor`. Not browser-verified.

## 2026-12-04: Compact confirmation dialog (`event`, `donor`, `parish-acutis`, `congregation`)

Owner standard 2026-12-04. `ConfirmDialog` (`src/app/components/ui/ConfirmDialog.tsx`) is the same file in the four apps. It is now a compact, centred card with no header or footer band.

The card shows, from top to bottom:
- the action icon on a soft disc of its tone;
- a short Title Case title ("Delete Event");
- the question in sentence case ("Are you sure to delete this Event? This cannot be undone.");
- the record it applies to, in bold, when the page knows it;
- two equal buttons: No on the left, Yes on the right.

Yes takes the colour of the action, set by `tone`:

| Tone | Used for | Icon | Yes colour |
|---|---|---|---|
| `danger` | delete, remove | trash can | red |
| `warning` | deactivate, reject, exit, unsubscribe, undo check-in, close a survey, demote | triangle | amber |
| `success` | activate, complete a task | check | green |
| `primary` (default) | approve, publish, change status, a plain question | info sign | brand colour |

Behaviour:
- It keeps `role="alertdialog"`, with the title as its name and the message plus record name as its description, and it keeps the focus trap and focus return (`useDialogFocus`).
- Focus starts on No, so Enter right after opening never confirms.
- Escape and a press on the backdrop do not close it; the card swells briefly instead (the `Modal` rule of 2026-11-16).
- While `loading`, Yes shows its spinner and No is disabled.
- The buttons' accessible names say the action ("Yes, delete" / "No, cancel"), and their ids stay `{id}Cancel` / `{id}Confirm`.
- It works in light and dark through theme tokens, and is full width up to 384 px on a phone.

The props are unchanged; `confirmLabel` and `cancelLabel` now feed the accessible names. Three optional props are new:
- `recordName`: the bold line under the message.
- `answers` (`yes-no` by default, or `labels`): with `labels` the buttons show `cancelLabel` and `confirmLabel` as captions.
- `confirmIcon`: replaces the tone's icon.

`Modal` and all form dialogs are unchanged.

### Exceptions (`answers="labels"`, captions kept)

These questions are not a plain yes or no, so they keep their own captions (Stay On Page / Leave, Stay / Discard):
- the unsaved-changes guards: `app/hooks/useUnsavedChangesGuard.tsx` and `ui/UnsavedChangesDialog.tsx` in the four apps, and Event's `modules/event-context/hooks/useUnsavedChangesGuard.ts`, used by 22 form dialogs;
- the Parish Acutis User Rights selection guard (`UserRightPage.tsx`).

Two dialogs are left as they were. The Parish Acutis `CfrSyncConfirmDialog` is a specialized multi-line review. The Donor Wishlist review prompt already read Yes / No.

### Pages migrated

Each message was rewritten to sentence case, and the record name was moved out of the message into `recordName`. A record name is taken from the row already loaded on the page, so no new request is made. Tones were corrected where the action is a step back or an activation.

| App | Dialogs | Without a record name (no name on the page) |
|---|---|---|
| Congregation | 8 (Houses, Absences, Assignments, Members, Formation, Works, Users reset/deactivate) | none |
| Parish Acutis | 11 (Congregation request approve, Congregations, Provinces, Congregation users, Dioceses, Parishes, Roles, Users activate/deactivate/delete, Data Acquisition, Liturgy Readings) | Liturgy Reading |
| Donor | 21 (Categories, Checks, Donors delete/status/role, Events, Event images, commitments on Dashboard and My Commitments, Payment Methods, Wishlist, Groups, Group members, Invitations, Organizations, Subscriptions, Surveys, Survey questions) | Event image, survey question (only an index on the page) |
| Event | 34 (Complete Task, Event status, Events, Cover Image, Attendees, Budgets, Expenses, attachment, Check-In undo, Tasks, Discounts, Donations, Pledges, Gifts, In-Kind items, Live Streams, Photos, Registration questions, Speakers, Sponsors, Tickets, Contacts, Roles, Users, Support Data, Surveys, Survey questions, photo, logo and cover-image removal) | photo, speaker photo, sponsor logo, survey cover image (the file belongs to the form) |

The question texts that live in constants were moved to sentence case too:
- Donor `DASHBOARD_MESSAGES.deleteCommitmentQuestion` and `wishlistQuestion`;
- `COMMITMENT_MESSAGES.deleteQuestion`;
- `WISHLIST_MESSAGES.removeQuestion`.

Tone changes:
- deactivate: danger to warning (Parish Acutis users and congregation users, Congregation users, Donor categories and donors, Event in-kind items);
- activate: primary to success;
- reject, exit and unsubscribe: danger to warning (Donor groups, organizations, subscriptions);
- demote and undo check-in: warning;
- close a survey: warning;
- complete a task: success.

`npm run check` passes in the four apps. The Event build prints its usual Vite chunk-size note, which is a notice and not a lint or TypeScript warning. Not browser-verified: no signed-in session was available.

### No person names in the record line (owner request 2026-12-04)

The bold line under the question names a thing the page manages, such as an event, a category, a role, a check number or a group. It no longer shows a person: no name and no e-mail address. The owner's example was Delete Donor showing "Luke Brennan". For a person, the title and the question already say which kind of record it is ("Delete Donor", "Are you sure to delete this Donor from the organization?").

The record line was removed in 18 dialogs:
- Event: Attendees, Check-In undo, Donations, Pledges, In-Kind gifts, Speakers, Contacts, Users.
- Donor: Donors (delete, status, role), Group members, Invitations (an e-mail address).
- Parish Acutis: Congregation users, Users (activate or deactivate, delete).
- Congregation: Members, Users (reset, deactivate).

Donor check approval keeps the check number and drops the donor name. Three imports became unused and were removed: `attendeeName` (Event Attendees), `userName` (Event Users table) and `memberName` (Congregation Members). `npm run check` passes in the four apps.

## 2026-12-04: Event Images inside the Edit Event panel (`donor`)

On Edit Event (`/events/edit`), Event Images used to be a separate card below the form. It is now the last section of the page panel, after Event Details, Fund Raising And Sharing and Event Items, and above the Save / Cancel bar. It has the same section header style: an images icon and the title "Event Images" (`sectionEventImages`).

Behaviour is unchanged: the image tiles, the upload drop zone, the 5-image and 1 MB limits, the Delete Image confirmation and the toasts. Images are still uploaded or deleted at once through their own requests, not by Save. All of the section's buttons are `type="button"`, so none of them submits the event form.

File: `Source/Frontend/donor/src/modules/administration/events/pages/EventFormPage.tsx`. `npm run check` passes in `donor`. Not browser-verified: signing in is needed.

## 2026-12-04: Add / Edit Category refused save as a toast (`donor`)

On Charitable Donation, a refused save of Add Category or Edit Category (for example "Could Not Save, Category Already Exists.") used to be a red box at the top of the dialog. It is now an error toast titled with the page, like the page's other messages (`notify.error(pageTitle, errorMessage(e))`). The text is the API's message, unchanged (F-11).

The dialog stays open with the typed name, so it can be corrected. A successful save, the field validation toast and Cancel are unchanged.

File: `Source/Frontend/donor/src/modules/administration/categories/pages/partials/CategoryFormModal.tsx`. `npm run check` passes in `donor`. Not browser-verified.

The same now applies to six other Donor dialogs (owner request 2026-12-04):
- Reject Check (`ChequeRejectModal`), Set Password (`SetPasswordModal`), Share Event, Groups tab (`ShareEventModal`), Stop Recurring (`StopRecurringModal`) and Group Invite (`GroupInviteModal`): a refused save is an error toast titled with the page, and the dialog stays open.
- Add Payment Method (`my-activities/giving/components/PaymentMethodModal.tsx`): the box is removed only. Payment Methods already toasts the API's message when a save fails (`notify.failure`), so a second toast would repeat it. The Failed Reason line in the dialog and the clearing of the card numbers and CVV are unchanged.

No Donor dialog now shows a refused save inside its form. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Admin dashboard: chart and Target Exceeded the same height (`donor`)

On the Donor Admin dashboard, "Funds Raised In {year}" (7 columns) and Target Exceeded (5 columns) sit side by side, and each used to be only as tall as its own content. Both cells now use `CardCell stretch`, the option the count cards already use, so both cards fill the row and their tops and bottoms line up.

If one card has more content (for example several events in Target Exceeded), the other grows to match. No content, data or behaviour changed.

File: `Source/Frontend/donor/src/modules/dashboard/pages/partials/AdminDashboardView.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Event Details row actions in the order View, Edit, Delete (`donor`)

On the Donor Event Details table (`/events`), the row actions are now, from left to right: View, Edit, Delete, then Invite Donors (shown only for events that can take invitations). Before, they were Edit, Invite Donors and Delete, with no View.

View (eye icon, `menuItemViewEvent`) is new. It opens the event's page (`/event-details`), as clicking the event name already did. Edit, Delete, its confirmation and Invite Donors are unchanged. The four actions all show as icons: the default limit is four direct actions, so none goes into the "more" menu. The actions column is still shown only to a user with write access.

Only this page changed. File: `Source/Frontend/donor/src/modules/administration/events/pages/EventListPage.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Event Details view: Back in the title band (`donor`)

On the Donor event view page (`/event-details`, opened from View or the event name), the Cancel button under the details is now a **Back** button on the right of the "Event Details" title band. This follows the existing pattern of Donor Donations (`PageHeader actions`). It still goes back to the page the view was opened from (`navigate(-1)`), and its id is now `btnBackEventDetails` (no test or document used the old id).

A donor's Donate and Add To Wishlist / Remove From Wishlist buttons stay under the details, with their existing rules. When neither applies (the Admin, or an event opened from My Wishlist that cannot take a payment), that bottom row is no longer drawn.

File: `Source/Frontend/donor/src/modules/administration/events/pages/EventDetailsPage.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Event Details: a row click opens nothing (`donor`)

On the Donor Event Details table (`/events`), clicking a row (or pressing Enter on a focused row) no longer opens Edit Event. The row has no pointer cursor and no keyboard focus stop. The `onRowClick` and the `handleEdit` handler it used were removed.

An event is opened only from the row's View or Edit icon, or from the event name link, which opens the view page. Delete, Invite Donors, sorting, search and paging are unchanged.

File: `Source/Frontend/donor/src/modules/administration/events/pages/EventListPage.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Event Settings footer like the other form pages (`donor`)

On Donor Event Settings (`/event-settings`), the Cancel / Save bar under the table now has the same strong divider line above it as the Save bar of every form panel (Survey Settings, Donor and Event forms). Before, the buttons floated under the pagination row with no rule.

The bar was already the shared `FormActions variant="footer"`: centred, Cancel first, Save last. The buttons, their ids, the disabled state until a switch is changed, Save and Cancel are unchanged.

`DataTable` (`Source/Frontend/donor/src/app/components/dataTable/DataTable.tsx`) draws a `border-line-strong` rule before its `footer` when a page passes one. Event Settings is the only Donor table with a footer, so no other page changes. This is the Donor copy of the shared component only, an accepted F-15 deviation like the earlier Donor `DataTable` changes. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Survey Report: narrower Options filter (`donor`)

On Donor Survey Report, the Options filter of each choice question used to span the whole question card. It now has the width of one filter field: a quarter of the row on a large screen, half on a tablet, and the full width on a phone (`Grid cols={4}`, the column widths of the filter rows). Its options are short (All, Excellent, Good, ...).

Its label, the All default, the options, the filtering of the Name / Answer table and its id (`filterReportOption{questionId}`) are unchanged. Text questions still have no Options filter.

File: `Source/Frontend/donor/src/modules/surveys/pages/partials/SurveyQuestionReportCard.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Change Password footer like the other form pages (`donor`)

Donor Change Password (`/change-password`) now has the layout of the other form pages, such as Survey Settings and Edit Event. Before, the fields sat in a small card nested in the page panel, with the buttons right-aligned inside it (Change Password, then Cancel).

Now:
- The fields are one form section, "Password", with a key icon and the password rule as its description.
- The buttons are the panel's footer bar (`FormActions`): centred, Cancel first, Change Password last, with the strong divider line above it.
- "Indicates a required field" sits in the title band, as on the other form pages.

The three fields, their ids, the password rule, the eye toggles, Change Password (validation, the API call and its toast) and Cancel are unchanged.

File: `Source/Frontend/donor/src/modules/password/pages/ChangePasswordPage.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Donor dashboard: Recent 10 Donations cards the same height (`donor`)

On the dashboard of a Donor, the two "Recent 10 Donations" cards sit side by side: the table (7 columns) and the donut chart (5 columns). Each used to be only as tall as its own content. Both cells now use `CardCell stretch`, as on the Admin dashboard, so both cards fill the row and their tops and bottoms line up, whether or not there are donations.

No content, data or behaviour changed.

File: `Source/Frontend/donor/src/modules/dashboard/pages/partials/DonorDashboardView.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Add Feedback: Feedback List inside the page panel (`donor`)

On Donor Add Feedback (`/feedback` for a Donor), the Feedback List used to be a separate card under the form. It is now the second section of the same panel: under Feedback Details (after Feedback Description) and above the Cancel / Save bar. It has the same section header style, with a list icon and the title "Feedback List" (`sectionFeedbackList`, was `cardFeedbackList`, which no test or document used).

Unchanged:
- one collapsible card per organisation ("{name} {replied}/{total}"), with its paged feedback and replies;
- the "No Organizations Found" message;
- Save, Cancel and validation.

The list is not part of the save. Its expand and paging buttons are `type="button"`, so they do not submit the form.

File: `Source/Frontend/donor/src/modules/feedback/pages/FeedbackFormPage.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Pledge page inside a page panel (`donor`)

Donor Pledge (`/my-commitments/pledge`, from My Commitments) used to show its title and the Event picker loose on the page background, with the form cards below. It now uses the page-panel layout of Survey Response:
- one `PagePanel` under the "Pledge" title band holds the Event picker (a quarter of the row), the error messages and, once an event is chosen, the form;
- inside the panel, the blocks are secondary: Event Info is a `SecondaryCard` (`cardPledgeEventInfo`), and Committed As and Items are `FormSection level="secondary"`;
- the Cancel / Save bar sits at the panel's bottom edge, and "Indicates a required field" sits in the title band.

Unchanged: the event list and its preselection from My Commitments, the loading of the open pledges, Committed As (individual / group, the group select), the items table, validation, Save (its message and the return to My Commitments) and Cancel. The ids of the fields and buttons are unchanged.

File: `Source/Frontend/donor/src/modules/my-activities/commitments/pages/PledgeFormPage.tsx`. `npm run check` passes in `donor`. Not browser-verified: the page needs a signed-in donor.

## 2026-12-07: Sticky Save bar on the Pledge page (`donor`)

Since the Pledge page moved into a page panel (entry above), its Cancel / Save bar did not stay on screen. The bar is the shared sticky `FormActions` bar (`sticky bottom-0`), but `PagePanel` had `overflow-hidden`, and that stops sticky positioning inside it. `PagePanel` now uses `overflow-clip`, as `FormPanel` already does. It clips the content to the rounded corners the same way but does not stop sticky positioning.

On a long pledge form (many items), the bar now stays at the bottom of the window while the form is on screen. It settles at the panel's bottom edge at the end of the page.

Scope:
- `PagePanel` is the Donor copy of the shared component (accepted F-15 deviation).
- About twenty Donor pages use it. Only Pledge and Survey Response have a sticky bar inside it; Survey Response now gets the same sticky bar. On the others nothing changes, because clipping looks the same.
- Pledge Confirm (`/pledges/confirm`, admin) has its Confirm / Cancel bar outside any panel, and it was already sticky. Unchanged.

File: `Source/Frontend/donor/src/app/components/layout/PagePanel.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: My Profile in one page panel with sub sections (`donor`)

My Profile (`/profile`) now has the layout of Add / Edit Donor. Before, Personal Details, Account, Physical Address, Mailing Address, Background and My History were each a separate card, and the Save bar sat under them. Now:
- one page panel holds every section as a sub section, in the same order;
- My History is the last section;
- Cancel / Save are the panel's footer bar: centred, Cancel first, with a divider above, sticky while the panel is on screen.

`DonorProfileFields` has a new optional prop, `extraSections`: sections placed after Background in the same panel, used only with `singlePanel`. My Profile passes My History through it. Add / Edit Donor does not pass it and is unchanged.

Unchanged on My Profile: every field and id, the photo upload and preview, the read-only Email, Same As Physical Address, the history content, validation, Save and Cancel.

Files: `Source/Frontend/donor/src/modules/administration/donors/pages/ProfilePage.tsx` and `.../donors/components/DonorProfileFields.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Table data on one line in every table (`event`, `donor`; `parish-acutis` and `congregation` already)

Owner request, starting from Donor Organization Details, where the Address, Country and Referred By cells wrapped onto two lines: no table cell shows its data on two lines, in the four apps.

- **Event and Donor:** `DataTable` now keeps every data cell on one line (`whitespace-nowrap`), and each column takes the width of its longest value. A wide table scrolls sideways, as before. On paper the cells wrap again (`print:whitespace-normal`), so a printout fits the page.
  - Before, only the date cells (`dateCell.ts`, 2026-12-04) and the columns with `meta.nowrap` stayed on one line. Both are now covered by the default: `dateCell.ts` is removed from both apps (nothing else used it), and Donor's `meta.nowrap` is kept but no longer needed.
  - A new `meta.wrap` lets a column wrap again when a page needs it. No page uses it yet.
- **Parish Acutis and Congregation:** already one line (`truncate`, at most `max-w-xs` per cell, with "…" for longer text). Unchanged.

Long free-text columns (Description, Reason, Comments, Answer, Message) now give wide columns in Event and Donor tables. Header cells were already one line. Data, sorting, search, paging, export and row actions are unchanged.

Files: `Source/Frontend/{event,donor}/src/app/components/dataTable/DataTable.tsx` and `types.ts`; `dateCell.ts` removed in both. `npm run check` passes in the four apps. Not browser-verified.

## 2026-12-07: My Giving, recurring lists as titled sections (`donor`)

Owner request: on My Giving, Recurring Transaction tab, the Active Recurring Transactions and Inactive Recurring Transactions lists are titled sections of the page panel.

- `RecurringGivingTable` draws each list in a `FormPanelSection` (outline icon, bold title, rule under it) instead of a `PrimaryCard`, which was a card nested inside the page panel. Icons: Repeat for Active, CirclePause for Inactive; ids `sectionActiveRecurring` and `sectionInactiveRecurring`.
- Columns, instalment expansion, Edit, Stop, paging, sorting, search, export and the table ids are unchanged.

Files: `Source/Frontend/donor/src/modules/my-activities/giving/pages/partials/RecurringGivingTable.tsx`. `npm run check` passes in `donor`. Not browser-verified.

Follow-up (same day): the sections had their own inner padding on top of the page panel's, which left an empty band around each list. `FormPanelSection` gained a `flush` prop (no inner padding; default unchanged, so every other section looks the same), and the two recurring lists use it. File added: `Source/Frontend/donor/src/app/components/form/FormPanel.tsx`. `npm run check` passes in `donor`.

## 2026-12-07: Donor Details, no action on a row click (`donor`)

Owner request: on Donor Details a click on a table row opened the donor's details (Individual Donors) or the group's members (Group Donors). A row click now does nothing on both tabs; View (the eye icon on Individual Donors, View on Group Donors), Edit and the other row actions are unchanged. The Import Donors preview keeps its row click (it opens the row's fix dialog).

Files: `Source/Frontend/donor/src/modules/administration/donors/pages/DonorListPage.tsx`, `pages/partials/DonorGroupsTable.tsx`. `npm run check` passes in `donor`. Not browser-verified.

## 2026-12-07: Hand cursor on the row action icons (`event`, `donor`, `parish-acutis`, `congregation`)

Owner request: the icons of a table's Actions column (View, Edit, Delete ... and the "..." More Actions button) show the hand cursor on hover. `actionsColumn` (`dataTable/RowActions.tsx`) passes `cursor-pointer` (constant `ROW_ACTION_CURSOR`) to those icon buttons; a disabled action still shows no hand (`disabled:pointer-events-none`). `IconButton` itself is unchanged, so other icon buttons are as before; the actions, tooltips, colours and sizes are unchanged.

Files: `Source/Frontend/{event,donor,parish-acutis,congregation}/src/app/components/dataTable/RowActions.tsx`. `npm run check` passes in the four apps. Not browser-verified.

## 2026-12-07: Diocese brought to the EventGive / Donor / Parish-Acutis / Congregation look (`diocese` only)

Owner request: apply to the Diocese app every UI/UX improvement already made in the four reference apps, without changing its functions. Reference used: `congregation`, which carries the accepted Parish-Acutis look (2026-12-04) and comes from the same shared-code family as `diocese` (`formControls` library, `parish` reference). Where the references differ, the latest owner decision was taken (listed below). The brand colours and theme tokens of Diocese (`theme.css`, `base.css`) are kept.

**Shared code of the app (`src/app`, 24 files changed, 1 new).** Each file was compared hunk by hunk with `congregation`; only the look hunks were taken, and the newer Diocese features (all-column search `searchAllColumns`, `FilterBar` `fit` / `tight` / `wide`, `filterBarFit`, `CommonSwitch` `fieldAligned`, the workspace / `StatPanel` dashboard pieces) were kept.
- Header and sidebar (`AppLayout`): the app mark beside the menu button on a phone, the organisation name as a bordered chip with a church tile from a tablet up, tooltips of the menu and collapse buttons to the right and of the theme button to the left, an 18 rem sidebar whose sub-items carry their icons.
- Page title band (`PageHeader`): no decorative menu icon in front of the title, slimmer band, actions may wrap on a narrow screen; `PagePanel` title band ends with the `border-line-strong` rule.
- Tables (`DataTable`, `DataTablePagination`, `RowActions`): compact header (`py-1.5`) and rows (`py-1`), a tooltip with the full caption on every column header, the title band rule `border-line-strong`, an `embedded` table uses the full width of its card (pager `flush`); row action icons in the theme primary colour (Delete and "..." included) with the hand cursor.
- Dialogs (`Modal`, new `ui/modalLayout.ts`, `FormRequiredNote`): slim tinted header band with an optional `icon`, bordered Close button, body padding 24 px, slim grey footer band with the buttons centred, the required-field note at the top right of a dialog's body.
- Compact confirmation (`ConfirmDialog`, `UnsavedChangesDialog`, `useUnsavedChangesGuard`): centred card, tone icon on a soft disc, title, sentence-case question, the record in bold (`recordName`), No / Yes (the unsaved-changes guards keep Keep Editing / Discard, `answers="labels"`).
- Other: slim `Alert` with a left accent bar, bold same-size `Fact` labels (detail views), `Grid` `pair-lg` / `pair-xl` / `align`, `StatCard` neutral icon tile and sans figure, `Tooltip` in the brand colour, `IconButton` `tooltipSide`, `Button` disabled `pointer-events-none`, `FileDropzone` round badge with the chosen image, outline Browse button and `tall`, `FormActions` `align`, dropdown option rows (`componentStyle.ts`).
- Dates: `formatDate` / `formatDateTime` (and the short forms) now give the US `MM/dd/yyyy` and `MM/dd/yyyy h:mm a` (they gave `18 Nov 2026`); the long form stays `EEEE, MMMM d, yyyy`. Every date field already used `MM/dd/yyyy`; `DatePicker` now has the US typing mask (`dateInputMask.ts`) and uses the field format in its placeholder and invalid-date message. Values sent to the API stay `yyyy-MM-dd`; no time-zone handling changed.

**Pages (`src/modules`).**
- 63 confirmation dialogs: the question in sentence case, "Are you sure to delete this {Record}?" plus the consequence the dialog already gave; the record shown in bold (`recordName`: a title, name or file name); person names and e-mails left out (Pastor, Staff Member, religious people, congregation member, unregistered user). Tones: withdraw / undo / switch role → warning, activate → success. Handlers, ids and confirm labels unchanged.
- Events list: Delete is the last row action (after Convert To News). Every other list already had View / Edit first and Delete last.
- One page panel on 20 pages that still showed loose primary cards under the title (as Parish-Acutis Profile and Congregation Member Details): Circular, Event, News and Newsletter view pages, Data Requests, Diocese Calendar, Notifications, Institution Details, the four import pages (Parish, Institution, Vicariate, Staff: the stepper inside the panel, Back / Next / Save / Cancel as the panel footer, ids, order and handlers unchanged), Parish Profile, Ministry Group Details, My Profile, the Congregation, Directory, Pastor Transfer and Custom Report view reports, and the Ad Hoc Report form. Cards inside became secondary cards and tables `level="secondary"`; child cards shared with form pages only got their existing `level` / `nested` prop. The wrapper card id `sectionDataRequests` is gone (the panel replaced it; no test refers to it). On the Event and News view pages the flyer, gallery and attachment cards draw as flat secondary sections next to boxed secondary cards.

**Kept on purpose:** Save first in action bars (rule F-21; the Cancel-first comment in `congregation`'s `Form.tsx` has no code behind it), the Diocese theme tokens, tab-level Add buttons in the filter row (as the congregation member tabs).

**Impact:** only `Source/Frontend/diocese`. `parish`, `seminary` and the four reference apps are unchanged. F-15: these `diocese` shared files now differ from `parish` (accepted look deviation, as `parish-acutis` and `congregation`; notes for `.claude/architecture` are in the session notes because edits there are blocked).

`npm run check` passes in `diocese`. Not browser-verified: the Diocese dev server runs, but no test sign-in was available (creating one needs the owner's approval).

## 2026-12-07: Radio buttons and checkboxes aligned as in Donor (`diocese`)

Owner request, from Add Parish, User Account: the Gender radio buttons sat at the top of their row, above the middle of the text fields beside them. Diocese now takes the Donor (EventGive look) alignment, the only reference app that had it:

- `RadioGroup`: a horizontal group always sits centred in a row of the input height (`min-h-10 items-center`), so it lines up with the inputs of the same form row (before, only with `fieldAligned`). `fieldAligned` is kept and still gives the row to a vertical group.
- `CommonRadio` and `CommonCheckbox`: the circle or box is centred on its caption (`items-center`, the `mt-0.5` nudge removed).

Values, required checks, validation messages, keyboard use and the options are unchanged. Affects every radio group and checkbox of Diocese (forms, filter rows, dialogs). `parish-acutis` and `congregation` still have the older top alignment (not changed here). Files: `Source/Frontend/diocese/src/app/components/formControls/{RadioGroup,CommonRadio,CommonCheckbox}.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

Follow-up (same day, owner request): the same alignment in `parish-acutis` and `congregation` (the same three files, now identical to `diocese`). `npm run check` passes in both. Not browser-verified.

## 2026-12-07: Diocese dashboard, left and right cards of a row the same height (`diocese`)

Owner request: on the Dashboard, Clergy And Religious and Bishop's Message (first row), and Community And Operations and Schools (second row), now end at the same height. Each of the four cells uses the existing `CardCell stretch` (as the count cards and the Birthdays, Jubilees and Announcements cards already did; Donor's dashboard got the same 2026-12-04). Content, links, buttons and data are unchanged; when Schools is hidden, Community And Operations keeps the full width.

Files: `Source/Frontend/diocese/src/modules/dashboard/pages/partials/{DashboardClergy,DashboardBishopMessageCard,DashboardCommunity,DashboardSchoolsCard}.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-07: Row action icons all in the theme colour (`diocese`, `parish-acutis`, `congregation`)

Owner request: every icon of a table's Actions column, Delete included, takes the app's theme primary colour, as in Event and Donor. The rule of 2026-12-04 was written in the comment of `RowActions.tsx` in `parish-acutis` and `congregation` (and `diocese` since its port), but the code still drew Delete red (`toneOf`) and the "..." More Actions button grey. Now `ROW_ACTION_TONE = 'primary'` is used for every direct icon and the "..." button. Inside the "..." menu a destructive item keeps its red text. Actions, tooltips, sizes, the hand cursor, disabled states and order are unchanged. The delete buttons on image tiles (banner, gallery) are not table actions and stay red.

Files: `Source/Frontend/{diocese,parish-acutis,congregation}/src/app/components/dataTable/RowActions.tsx` (identical in the three). `npm run check` passes in the three apps. Not browser-verified.

## 2026-12-07: Announcements, Filter button in line with the dates (`diocese`)

Owner request: on Announcements (Previous Announcements on), the Filter button sat higher than the From and To date fields. Its `FilterAction` now has `flush` (the existing option for a button beside date pickers, which reserve no message line: 40 px high, no lift), so the button's top and bottom edges match the date fields. The filter, the dates and the switch work as before. Pastor Transfer Report keeps its row (its Filter / Reset buttons line up with the Parish select there, which does reserve the line).

File: `Source/Frontend/diocese/src/modules/communication/announcements/pages/AnnouncementListPage.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-07: Circular form, Parishes and Roles on one row (`diocese`)

Owner request: in Add / Edit Circular, Audience, the Parishes and Roles multi-selects each took the full width on their own line. Each now takes half the section (`FormSpan span={2}` in the 4-column `FormGrid`), so they sit side by side on a wide screen and stack on a narrow one. With All Parishes on, Roles alone keeps the half width. The All Parishes switch, the required rule, the hint, the options and the saved values are unchanged.

File: `Source/Frontend/diocese/src/modules/communication/circulars/pages/CircularFormPage.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-07: Cancel first, then Save, centred, in every page bar and dialog footer (`diocese`)

Owner request: page footers and dialog footers show Cancel first, then Save (or the other actions), centred.

- `ui/actionOrder.tsx` `inActionOrder`: the Cancel button (id `btnCancel...`, the naming rule every dismiss button of the app follows, also inside a `Show`) comes first; the other buttons keep the order the page writes them. The DOM order follows, so the Tab order matches what is seen.
- `ui/Modal.tsx`: the footer uses `inActionOrder` again (it is centred already).
- `formControls/Form.tsx` `FormActions`: page bars and panel footers were centred already and now take the order; an `inline` row (a form inside a dialog, Change Password, Forgot / Reset Password) is centred by default (`align` default `center`, `end` still available; no page passed it).

All 70 Cancel buttons of the app are in a `FormActions` row or a `Modal` footer, so every one is moved. Handlers, ids, labels, loading and disabled states, submit buttons and validation are unchanged. Confirmation dialogs already show No on the left and Yes on the right. This replaces the Save-first order of rule F-21 in `diocese` (an owner decision; `.claude/skills/frontend-standards` F-21 still says Save first). The other apps are not changed here.

Files: `Source/Frontend/diocese/src/app/components/ui/{actionOrder,Modal}.tsx`, `formControls/Form.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-07: Cancel first, then Save, centred, in the other four apps (`event`, `donor`, `parish-acutis`, `congregation`)

Owner request ("all four apps"): the same order and alignment as `diocese`.

- `parish-acutis`, `congregation`: the same three changes as `diocese` (`ui/actionOrder.tsx` puts the `btnCancel...` button first, `ui/Modal.tsx` footer uses `inActionOrder`, `formControls/Form.tsx` `FormActions` `align` default `center`). These files are identical in the three apps.
- `event`, `donor` (the `components/form` library): `ui/actionOrder.tsx` `inActionOrder` now moves the Cancel control (id contains `cancel`, such as `btnChangePasswordCancel` and `btnSignUpCancel`, or the caption Cancel, also inside a wrapper) to the front of every page bar, dialog footer and inline row; the rest keep the written order. `form/Form.tsx`: an inline row outside a dialog is centred (was right-aligned).
- `donor` rows written by hand: Donor Import (Cancel now before Back / Next / Save) and the Share Event dialog (Cancel before the share buttons).

Handlers, ids, labels, loading and disabled states and validation are unchanged. This replaces the Save-first order of rule F-21 in these apps too (an owner decision; `.claude/skills/frontend-standards` F-21 still says Save first and needs the owner's update).

Files: `Source/Frontend/{parish-acutis,congregation}/src/app/components/ui/{actionOrder,Modal}.tsx`, `formControls/Form.tsx`; `Source/Frontend/{event,donor}/src/app/components/ui/actionOrder.tsx`, `form/Form.tsx`; `Source/Frontend/donor/src/modules/administration/donors/pages/DonorImportPage.tsx`, `.../events/pages/partials/ShareEventModal.tsx`. `npm run check` passes in all four apps and `diocese`. Not browser-verified.

## 2026-12-07: Pastor Transfer Report, Filter and Reset in line with the dates (`diocese`)

Owner request: the Filter and Reset buttons sat higher than the From and To date fields. Their `FilterAction` now has `flush` (as on Announcements), so the buttons' edges match the date fields. This supersedes the note above that Pastor Transfer Report keeps its row. The filter and reset work as before.

File: `Source/Frontend/diocese/src/modules/reports/reports/pages/PastorTransferReportPage.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-08: Save first, Cancel last, in every page bar and dialog footer (all seven apps)

Owner request: footers of dialogs and pages show Save (or the other actions) first and Cancel last, the same in every app. This withdraws the Cancel-first order of 2026-12-07 (entries above) and matches rule F-21 again.

- `ui/actionOrder.tsx` `inActionOrder`: the dismiss button moves to the end; the other buttons keep the order the page writes them. `diocese`, `parish-acutis`, `congregation`, `parish`, `seminary` share one identical copy (id `btnCancel...` with the caption Cancel); `event`, `donor` share theirs (id contains `cancel` or caption Cancel). A button such as "Cancel Order" is an action of its own and keeps its place.
- `event`, `donor` `form/Form.tsx`: the page bar's own `cancelFirst` is removed; it uses `inActionOrder`.
- `donor`: Donor Import (Back / Next / Save, then Cancel) and the Share Event social tab (Facebook, Twitter, then Cancel) written by hand in the new order.
- Comments in `ui/Modal.tsx` (`diocese`, `parish-acutis`, `congregation`, `donor`) and Donor Change Password updated.

Handlers, ids, labels, loading and disabled states and validation are unchanged. Confirmation dialogs keep No on the left and Yes on the right. `npm run check` passes in all seven apps. Not browser-verified.

## 2026-12-08: Add Parish To The Vicariate dialog and Student Search panel (`diocese`; `DataTable` in all apps)

- Shared `DataTable` takes an optional `fitDialog` prop (off by default): inside a dialog the rows scroll in a box that leaves room for the dialog's header and footer, so the dialog body does not scroll too. Add Parish To The Vicariate uses it and is `2xl` wide.
- Student Search sits in one `PagePanel` with the title band, the search bar and the empty state or a secondary results table.

`npm run check` passes in all seven apps. Not browser-verified.

## 2026-12-08: Date and time fields use the app's own picker (`diocese`, `parish`, `parish-acutis`, `congregation`, `seminary`, `donor`)

Owner request: the Expires At field opened the browser's own calendar and clock, unlike the app's date and time pickers. `FormTextField` with `type="datetime-local"` now shows the shared `DateTimePicker` (the app's calendar with hour, minute and AM/PM lists, Clear and Today, shown as `MM/dd/yyyy hh:mm a`). The value the form keeps and sends is unchanged (`yyyy-MM-ddTHH:mm`, an empty string when cleared); `min` and `max` still limit the days, and the validators still check the times.

Pages: Diocese Events, News, Newsletters, Circulars, Training sessions; Parish Events, News, Newsletters, Circulars, Activities, Meetings. File: `src/app/components/formControls/bound.tsx` in each app. `npm run check` passes in the six apps. Not browser-verified.

## 2026-12-08: Checkbox rows line up with radio rows (`diocese`, `parish-acutis`, `congregation`, `donor`)

Owner request: on the Parish Notification form the Parish Users checkboxes sat higher than the Send To radios beside them. A horizontal radio group sits centred in a row the height of a text field; a horizontal checkbox group now does the same (`CheckboxGroup.tsx`, identical in the four apps whose radio group has that row). Checking, values, labels, required marks and errors are unchanged. `parish`, `seminary`, `job-portal` and `institution` are not changed: their radio and checkbox rows are both plain and already line up. `npm run check` passes in the four apps. Not browser-verified.

## 2026-12-08: Data Request form, Mandatory Submission in line with Due Date (`diocese`)

Owner request: the Mandatory Submission checkbox sat on the label line above the Due Date field. It now uses `FormCheckbox fieldAligned` (as on File Library, Priest and Staff forms): an empty label row, then the checkbox centred in a row of the input height. Its value, default and saving are unchanged.

File: `Source/Frontend/diocese/src/modules/communication/data-requests/pages/DataRequestFormPage.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-08: Bishop's Message, Message History inside the page panel (`diocese`)

Owner request: Message History sat in its own card under the message form, and its time-zone note, date filters and table did not line up. The page is now one `PagePanel`, as other diocese pages with several blocks: the title band at the top, the message form (a secondary section) with Save and Cancel right under the editor, then Message History as a secondary card. In that card the note, the Updated From / Updated To filters (moved from the table's filter slot to a `FilterBar` above the table) and the table now start at the same edge. The view-only layout follows the same panel. Saving, the unsaved-changes guard, the conflict dialog, Use My Text, the history filters, paging, view, compare and restore are unchanged.

Files: `Source/Frontend/diocese/src/modules/communication/bishop-message/pages/BishopMessagePage.tsx`, `partials/BishopMessageHistoryCard.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-08: General Settings, Time Zone card button and field width (`diocese`)

Owner request: the Save Time Zone button stretched across the whole card under a full-width dropdown. The Diocese Time Zone dropdown now takes half the row, the same width as the two-per-row fields above it, and Save Time Zone is a normal-size button centred in the card's footer band, like the page's own Save bar. The warning, the saved-zone hint, who may save, when the button is enabled and what is saved are unchanged.

File: `Source/Frontend/diocese/src/modules/administration/general-settings/pages/partials/TimeZoneCard.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-08: General Settings in one page panel (`diocese`)

Owner request: align General Settings and make it easier to use, following the other pages changed today. The page is one `PagePanel` with the title band at the top:

- the settings form (Prefix Settings and Google Calendar as sections of the panel) with Save and Cancel centred right under it;
- Time Zone, then Diocese Logo and Digital Signature side by side, then Banner Images, each an inner card of the panel;
- every card action is a normal-size button centred in that card's footer band: Save Time Zone, Upload Diocese Logo / Upload Digital Signature (once a file is chosen) and Upload N Images (once files are chosen and there is room). Before, the upload buttons sat under the drop zone at the width of their text, and Save Time Zone was a full-width bar.

Saving the settings, the Id Format switch, the required prefixes, the time zone save, the uploads, the banner delete confirmation and the view-only mode are unchanged.

Files: `Source/Frontend/diocese/src/modules/administration/general-settings/pages/GeneralSettingPage.tsx`, `partials/{TimeZoneCard,DioceseImageCard,BannerImagesCard}.tsx`. `npm run check` passes in `diocese`. Not browser-verified.

## 2026-12-08: Parish brought to the Diocese / Parish-Acutis / Congregation look (`parish`)

Owner brief: full UI/UX standardization of the Parish app against EventGive, Donor, Parish-Acutis, Congregation and Diocese. Full report with the page coverage table: `PARISH-UIUX-REPORT.md`.

| Area | Change |
|---|---|
| Shared code | 29 files of `parish/src/app` (table, pagination, row actions, form controls, date picker, layout, title band, page panel, cards, alerts, buttons, dialogs, compact modal `modalLayout.ts`, tooltip, unsaved-changes guard, date formats) copied from `diocese`, the standard of its family; every Parish-only line was checked first and was an older version |
| Confirmation dialogs | All 84: a sentence-case question "Are you sure to <verb> this <Record>?" keeping the old consequences, the record in `recordName`, no person names, tone by action; titles, labels and handlers unchanged |
| Page panels | News, Newsletter and Post view and Mass Schedule Manage in one `PagePanel` with secondary cards (the duplicate Places wrapper removed) |
| Footer order | Save, Cancel kept (owner decision; the brief's Cancel, Save not applied) |

`npm run check` passes in `parish`. Not browser-verified (no Parish test sign-in). Nothing committed.

## 2026-12-08: Parish dashboard KPI cards in the Event / Donor look (`parish`)

Owner request: the Parish dashboard KPI boxes follow the other apps in style, design and height. The Parish cards were the tall Diocese version (a 2.4 rem figure, a 44 px icon tile, neutral colour, a text View All). They now use the compact card of Event and Donor: smaller padding, a 1.75 rem figure, a 36 px icon tile, a soft tone per card (Mission Parishes primary, Families warning, Members info, Councils success, Associations warning, Communities success, Institutions info; only tones of the theme, which has no secondary scale, each with its dark-theme counterpart) and View All as a small outline button. The figures, which cards a role sees, their links and their order are unchanged.

Files: `Source/Frontend/parish/src/app/components/workspace/{KpiCard,CardLink}.tsx` (copied from `donor` / `event`), `src/modules/dashboard/{types/Dashboard.types.ts,utils/dashboardUtils.ts,pages/DashboardPage.tsx}`. `npm run check` passes in `parish`. Not browser-verified (no Parish test sign-in). The same day `diocese` took the same two files (byte-identical again) and toned its four KPI cards (Parishes primary, Pastors info, Vicariates warning, Institutes success; View All outline, Add `xs`, `DashboardKpis.tsx`); `npm run check` passes in `diocese`.

## 2026-12-08: Overview counts in the dashboard KPI card (`parish`)

Owner request: the large count boxes of Parish 360 View look like the dashboard KPI boxes, and every page with such boxes follows. Three pages used the large `FigureTile`: Parish 360 View (Families, Members, Cluster), Diocese (Parishes, Mission Parishes, Vicariates) and Vicariate (Parishes, Mission Parishes). Each count is now a `KpiCard`, the same card as the dashboard:
- the soft tone and thin border (primary, info, warning);
- the compact figure and icon tile;
- its old hint line ("Households of this parish") on the left of the bottom row;
- on Parish 360, where the role may open the list, View All as an outline button on the right.

The counts, the links and their ids, and the rights that show View All are unchanged. `FigureTile` is no longer used by any page.

Files: `Source/Frontend/parish/src/modules/parish-360/pages/Parish360Page.tsx`, `parish/church-profile/pages/{DiocesePage,VicariatePage}.tsx`. `npm run check` passes in `parish`. Not browser-verified.

## 2026-12-08: Parish tab menus follow the other apps (`parish`)

Owner request: the tab menus are consistent with the other apps. `diocese`, `parish-acutis` and `congregation` draw every page-level tab strip as `ButtonNavbar` in the page panel. Parish had five strips that did not:

| Page | Before | Now |
|---|---|---|
| Institutions list | Folder `Tabs` | `ButtonNavbar` in the panel |
| Institution Details | Folder `Tabs` in a panel, with the tab bodies outside it | The Diocese layout: owner notice, `ButtonNavbar` with tab icons and the tab body in one panel. The Profile cards are now `SecondaryCard`, and the Supporting Parishes and Administrators tables are at the secondary level |
| Report Settings | Folder `Tabs` with a tab panel | `ButtonNavbar` and the template card (`SecondaryCard`) in one panel |
| Virtual Store, Worship Service | `ButtonNavbar` outside any panel | `ButtonNavbar` in a panel |

Unchanged:
- The tab button ids.
- Which tab opens first and how a link opens a tab.
- The rights that show a tab.
- Every tab body.

The underline sub-tabs inside a Virtual Store section stay; they are a second level.

Files are in `Source/Frontend/parish/src/modules/`:
- `parish/institutions/pages/{InstitutionListPage,InstitutionDetailPage}.tsx` and `partials/{InstitutionProfileTab,SupportingParishesTab,AdministratorsTab}.tsx`
- `administration/report-settings/pages/ReportSettingsPage.tsx` and `partials/CertificateTemplateList.tsx`
- `virtual-store/pages/VirtualStorePage.tsx`
- `worship-and-scheduling/worship-planner/pages/WorshipServiceFormPage.tsx`

`npm run check` passes in `parish`. Not browser-verified.

## 2026-12-08: Parish General Settings section titles follow Diocese (`parish`)

Owner request: the Prefix Settings section title follows the other apps' section titles, with a light rule. The cause: Parish drew its sections as primary panel sections, with a bold title over a 2 px strong rule. Diocese draws them as secondary sections inside the page panel, with a medium title over a thin light rule.

The page now follows the Diocese General Settings:
- One page panel under the title band.
- Prefix Settings and Registration Link are secondary sections.
- Save and Cancel are in the form's footer band.
- Banner Images is a secondary card, with Upload N Images centred in its footer.
- The MattMoney form is a secondary section with footer actions, in the same panel.

Unchanged:
- The fields, the validation and the ids.
- The Id Format switch.
- Saving, the uploads and the banner delete.

Files are in `Source/Frontend/parish/src/modules/`:
- `administration/general-settings/pages/GeneralSettingPage.tsx`
- `administration/general-settings/pages/partials/BannerImagesCard.tsx`
- `virtual-store/pages/partials/PaymentAccountForm.tsx`

`npm run check` passes in `parish`. Not browser-verified.

## 2026-12-08: Announcement form, four fields in one row (`parish`)

Owner request: Post To, Announcement Title, Date From and Date To sit in one row. The Announcement section grid is `FormGrid cols={4}`: four per row on a wide screen, three or two on a narrower one, one on a phone. The editor stays full width under them. Fields, validation and saving are unchanged.

File: `Source/Frontend/parish/src/modules/communication/announcements/pages/AnnouncementFormPage.tsx`. `npm run check` passes in `parish`. Not browser-verified.

## 2026-12-08: Connect Card form, three fields in one row (`parish`)

Owner request: Card Type, Card Name and Show To sit in one row. They fill the row in three equal columns (the layout `Grid cols={3}`, which stays at three on a very wide screen instead of growing to four, so there is no empty space at the right); Show To no longer spans the full width. Date From and Date To sit under the first two in the same three columns, and the fields that depend on the card type follow in the form grid. The fields, the type-driven fields, validation and saving are unchanged.

File: `Source/Frontend/parish/src/modules/communication/connect-cards/pages/ConnectCardFormPage.tsx`. `npm run check` passes in `parish`. Not browser-verified.

## 2026-12-08: Circulars filters, the switch in line with the dropdowns (`parish`)

Owner request: bring the Pending Acknowledgment switch down so it lines up with the Source and Status dropdowns. A `FilterAction` normally lifts its content by the 26 px line a field reserves for its message. A `Select` reserves no such line when it has no helper text or error, so the switch sat about 26 px too high. It is now `FilterAction flush`: no lift, and as high as an input box, so the switch is centred on the dropdowns. Filtering is unchanged.

File: `Source/Frontend/parish/src/modules/communication/circulars/pages/CircularListPage.tsx`. `npm run check` passes in `parish`. Not browser-verified.

## 2026-12-08: Audit Report, Show Report on the filter row (`parish`)

Owner request: Show Report sits after Category, on the same row as the filters. The filter row is now `FilterBar wide`: one row from a large screen, with From Year and Category wide, To Year narrower and the button at its own width. The button is in `FilterAction flush`, so it lines up with the input boxes, as on the other report filters (`RangeFilterForm`). On a medium screen the row wraps to two per row, and on a phone to one. Validation, the report and its table are unchanged.

File: `Source/Frontend/parish/src/modules/church-health/audit-report/pages/AuditReportPage.tsx`. `npm run check` passes in `parish`. Not browser-verified (the browser pane has no Parish sign-in).

## 2026-12-08: Mailing Labels in a page panel, Generate Labels in line (`parish`)

Owner request: put the page in a page panel, and line Generate Labels up with the filters on one row.

- The Target and Label Format filters, Generate Labels and the error message now sit in one page panel, with the title band on top.
- Generate Labels is in `FilterAction flush`, so it is level with the dropdowns. A `Select` reserves no message line, so the default lift had put the button about 26 px too high.
- The label sheet stays under the panel, outside it. Its print shows only the `.print-area`, placed absolutely at the top of the sheet, and a panel around it could shift or clip that print.

Generating and printing the labels are unchanged.

File: `Source/Frontend/parish/src/modules/reports/reports/pages/MailingLabelsPage.tsx`. `npm run check` passes in `parish`. Not browser-verified (the browser pane has no Parish sign-in).

## 2026-12-08: Mass Request Report, Show Report on the filter row (`parish`)

Owner request: Show Report sits after Status, on the same row as the filters. The change is the same as on the Audit Report:
- `FilterBar wide`: one row from a large screen, Date From and Status wide, Date To narrower, and the button at its own width.
- The button is in `FilterAction flush`, so it is level with the input boxes.

Filtering, validation and the report table are unchanged.

File: `Source/Frontend/parish/src/modules/reports/reports/pages/MassRequestReportPage.tsx`. `npm run check` passes in `parish`. Not browser-verified.

## 2026-12-08: Parish Member Report, Show Report after Marital Status (`parish`)

Owner request: Show Report sits after Marital Status and lines up with the controls. The six filters and the button are now in four columns from a large screen:
- First row: Registered From, Registered To, Date Of Birth From and Date Of Birth To.
- Second row: Gender, Marital Status and Show Report.

Show Report is level with the input boxes (`FilterAction flush`). On a small screen the filters wrap two per row, and on a phone one.

The four columns are a layout `Grid cols={4} align="end"` in a full-width `FormSpan` inside the `FilterBar`. The filter bar still appears inside the table panel, as before. Filtering, the dates and the report table are unchanged.

File: `Source/Frontend/parish/src/modules/reports/reports/pages/ParishMemberReportPage.tsx`. `npm run check` passes in `parish`. Not browser-verified.


## 2026-12-09: Seminary brought to the Diocese / Parish look (`seminary`)

Owner brief: full UI/UX standardization of the Seminary app against EventGive, Donor, Parish-Acutis, Congregation, Diocese and Parish. Full report with the page coverage table: `SEMINARY-UIUX-REPORT.md`.

| Area | Change |
|---|---|
| Shared code | 37 files of `seminary/src/app`, the new `ui/modalLayout.ts` and `designSystem/theme/styles/componentStyle.ts` copied from `diocese` (identical in `parish`). The Seminary features kept: `FormTextField clearable`, `FilterAction end`, and the `PhotoPicker`, `FilterButtons` and `FileFrame` exports. Left as they were: `base.css` (the Diocese landscape print rules would change the report printouts), `theme.css` and the per-app config files |
| Dashboard | Six compact toned `KpiCard`s (primary, warning, info, danger, success, primary; no `secondary` tone, because the Seminary theme has no secondary scale), outline View All, a 3-column grid; the Staff card's View All is outline too |
| Tabs and panels | Admissions, Evaluations, Internships, Milestones, Settings, Academics, User Details and Formation: the title band and a `ButtonNavbar` in one `PagePanel` (User Details and Formation moved from folder `Tabs`). Seminarian Profile, Course Enroll and Course Grades: one panel with secondary cards, and the button rows in the panel footer band. User Rights: Save / Cancel in the table footer band |
| Confirmation dialogs | All 12: "Are you sure to <verb> this <record>?" in sentence case, with no person names, the course code, site, value or stage change in `recordName`, and tones by action (End Access is now warning) |
| Other | Year Levels row actions Edit first; `footerAlign` removed from four dialogs; the Add Site row centred |

Kept on purpose: the workflow detail pages (Review Application, Evaluation Detail, Petition Details, Placement Details) keep their independent cards, and row clicks stay, as in Diocese and Parish. `npm run check` passes in `seminary`. Not browser-verified past the sign-in page (no Seminary API running, no test sign-in). No other app was changed. Nothing committed.


## 2026-12-09: Add Application, the Add School and Remove School icons in line with the fields (`seminary`)

Owner request: in Education History the Remove School bin sat on the label line, above the boxes, and Add School sat on its own line below. Each school row now lines up on its bottom edge, and the bin is in a `FilterAction flush` cell (input height, 40 px), right after the Years Attended box, level with the three boxes. Add School is now an icon button (plus, primary tone, tooltip and accessible name "Add School", id `ibtnAddSchool`) placed first in the same cell, before the bin, on the last school row only, the inline repeater pattern of current form designs: one compact pair of icons that sits level with the boxes. Both icons are 40 px (the input height) and use the new `IconButton outlined` option (Seminary only, not in the F-15 apps): at rest a light fill and a border in the icon's own colour (`bg-current/10`, `border-current/40`, so no colour is hard-coded and it follows light and dark), the primary colour for Add and the danger colour for Remove. Every other IconButton is unchanged (the option is off by default). On a narrow screen the row still wraps. Adding and removing schools, the limit on rows, the disabled bin when only one school is left, the fields, validation and saving are unchanged.

Files: `Source/Frontend/seminary/src/modules/admissions/pages/ApplicationFormPage.tsx`, `Source/Frontend/seminary/src/app/components/ui/IconButton.tsx`. `npm run check` passes in `seminary`. Not browser-verified (no Seminary API or test sign-in).


## 2026-12-09: Not Available Yet pages in a page panel (`seminary`)

Owner request: the Reports page (and every other menu whose Seminary API is not built yet, all served by `ComingSoonPage`) showed its Not Available Yet message in a plain `PrimaryCard`. It is now in `PagePanel`, the page card the other Seminary pages use, so it looks like them. The title, breadcrumb, message, routing and access checks are unchanged.

File: `Source/Frontend/seminary/src/modules/portal-shell/pages/ComingSoonPage.tsx`. `npm run check` passes in `seminary`. Not browser-verified.


## 2026-12-09: Form notes inside the page panel (`seminary`)

Owner request: on Seminary Profile the note "You have view-only access to this record." sat above the panel, outside the card. `Form` now passes its notes (the view-only note and the refused-save message) to the first form panel, which draws them at the top of the card, under the title band and above the first section (`FormPanel notice`). A form with no panel (a dialog, the sign-in page) still shows them above its fields. The refused-save message still scrolls into view. Pages affected: Seminary Profile, Add Application, Add / Edit Staff, Open Cycle and the evaluation draft form. On Evaluations the Evaluations Missing warning moved into the page panel, under the status buttons. The texts, view-only mode, saving and validation are unchanged.

Files: `Source/Frontend/seminary/src/app/components/formControls/Form.tsx`, `FormPanel.tsx`, `Source/Frontend/seminary/src/modules/evaluations/pages/EvaluationsListPage.tsx`. Seminary only (diocese keeps the notes above the form). `npm run check` passes in `seminary`. Not browser-verified (sign-in page only, no test sign-in).


## 2026-12-09: Open Cycle, the Seminarians picker one column wide (`seminary`)

Owner request: with Pick Seminarians chosen, the Seminarians picker ran the full width of the form. It now takes one of the three form columns, the width of the Stage and Year Level pickers beside it; the chosen names wrap onto more lines inside the box. On a narrow screen it is still full width. The options, the required check and opening a cycle are unchanged.

File: `Source/Frontend/seminary/src/modules/evaluations/pages/OpenCyclePage.tsx`. `npm run check` passes in `seminary`. Not browser-verified.


## 2026-12-09: Review Application in a page panel (`seminary`)

Owner request: Review Application showed its identity card, status note and cards loose on the page. They are now in one `PagePanel`, like Seminarian Profile: the page title and the Accept / Return With Reason buttons draw in its title band, and the cards inside are one level down (F-28): Applicant, Checklist and Activity `SecondaryCard`, Parent Or Guardian, Education History and Prior Formation `TertiaryCard`. The data, the checklist updates and uploads, Accept, Return With Reason and their rules are unchanged. Evaluation Detail, Petition Details and Placement Details keep their independent cards.

Files: `Source/Frontend/seminary/src/modules/admissions/pages/ReviewApplicationPage.tsx`, `partials/ChecklistCard.tsx`. `npm run check` passes in `seminary`. Not browser-verified.


## 2026-12-09: Evaluation Detail, Petition Details and Placement Details in a page panel (`seminary`)

Owner request, after Review Application: the other three workflow detail pages are now each in one `PagePanel` too. The page title and its action buttons draw in the panel's title band, and the identity card, stepper, status notes, tab buttons and cards sit inside. Cards are one level down (F-28): Primary became Secondary and Secondary became Tertiary in ReviewPanel, SignCard, ChecksCard, DecisionCard, VotesCard, OverviewTab, ReviewTab and SupervisorEvaluationsTab; the Weekly Logs table is `level="secondary"`. The Evaluation Draft and Placement Review forms keep their own form panel, so saving, Submit For Review, view-only mode and validation are unchanged. Dialogs stay outside the panel. Votes, signatures, decisions, ceremonies, checks, tabs and their rules are unchanged.

Files: `EvaluationDetailPage.tsx`, `PetitionDetailsPage.tsx`, `PlacementDetailsPage.tsx` and the partials named above, under `Source/Frontend/seminary/src/modules`. `npm run check` passes in `seminary`. Not browser-verified.


## 2026-12-09: Dashboard, the Staff card full width (`seminary`)

Owner request: the Staff card took two thirds of its row (beside Recent Activity, which shows only with the audit right). The row is now one column (`Grid cols={1}`), so Staff runs the full width and Recent Activity, when shown, sits full width below it. The data, View All and the table are unchanged.

File: `Source/Frontend/seminary/src/modules/dashboard/pages/DashboardPage.tsx`. `npm run check` passes in `seminary`. Not browser-verified.


## 2026-12-09: Add / Edit Staff, the photo upload in the shared look (`seminary`)

Owner request: the staff photo was a tall square frame with a Browse button (`PhotoPicker`), unlike the other apps. It now uses the shared upload of Parish Staff and the other apps: the round `Avatar` preview (the stored or chosen photo, the initials when there is none) at the start of the `FileDropzone` drop area (drag a file or Browse), full width in the Photo section, and an outline Remove Photo button under it for a stored photo on an edit. A chosen file on an add shows in the drop area's list with its own remove button. A person without write access sees the preview only. Unchanged: on an edit the file uploads as soon as it is chosen and Remove Photo deletes it; on an add it uploads after the first save; PNG or JPEG of at most 1 MB, a refused file shows a warning toast.

Files: `Source/Frontend/seminary/src/modules/user-details/pages/partials/StaffImageField.tsx`, `StaffFormPage.tsx`. `PhotoPicker` stays in `src/app` (no page uses it now). `npm run check` passes in `seminary`. Not browser-verified.

## 2026-12-09: Seminary Academics, semester actions in the title band (`seminary`)

Owner request: Set Up Semester, Add Course and Lock Semester moved from the filter row of Courses And Grades to the right of the Academics title band (the `PageHeader` `actions` slot, like every Add button). `CoursesTab` draws the page header while it is shown (`AcademicsPage` draws it on the Transcripts tab and while loading). Same permission (`canAdminister`), disabled rules and dialogs. `npm run check` passes in `seminary`.

## 2026-12-09: Seminary Academics: semester actions in the title band (`seminary`)

Owner request: Set Up Semester, Add Course and Lock Semester sat in a row of their own under the filters of Courses And Grades. `CoursesTab` now draws the page header with the three buttons on the right of the title band; `AcademicsPage` draws its own header only when the Courses tab is not shown. Ids, permissions (`canAdminister`), disabled rules and handlers unchanged. `npm run check` passes; not checked signed in.

## 2026-12-09: Seminary New Placement as a page (`seminary`)

Owner request: New Placement opened in a right-hand drawer. It is now the page `/add-placement` (`PlacementFormPage`): one form panel with the sections Seminarian And Site, Supervisor, and Term And Hours, the Save | Cancel bar, breadcrumbs to Internships, the Add New Site card below; after the save it opens Placement Details, Cancel returns to Internships. Only the Administration group reaches it (others are sent back to the list; the API checks it again). Edit Placement keeps the drawer. The form logic moved into `hooks/usePlacementForm.ts` and `partials/PlacementFormSections.tsx`, shared by both, so fields, validation and saves are unchanged. `npm run check` passes; not checked signed in.

Follow-up (owner, same day): Edit Placement is a page too, `/edit-placement` (the id in `location.state`), the same `PlacementFormPage`. The Edit button of Placement Details (Proposed only) opens it; the page opens only for a Proposed placement the caller can manage. After the save it returns to Placement Details. The drawer `PlacementFormModal` is removed. `npm run check` passes; not checked signed in.

Follow-up (owner, same day): the three sections of the New / Edit Placement page lay their fields in four columns (`FormGrid cols={4}`; four on a wide screen, three, two, one as it narrows; Goals keeps the full width). The Add New Site card keeps two columns.

Follow-up (owner, same day): the placement form fields sit in four columns (`FormGrid cols={4}`, three, two and one on narrower screens) in every section and in the Add New Site card; Goals, the Add New Site link and the site address keep a full row. `npm run check` passes; not checked signed in.

## 2026-12-12: Seminary defect fixes, application fields and Edit Application (`seminary`)

Defect list TSL-Seminarians.xlsx. Row actions show one tooltip; modal buttons sit on the right; the checklist upload dialog is titled Upload Document; formation stages are numbered, Minor Seminary Pathway first, and the skip offers forward stages only; every Admissions column sorts (script 864) and Review uses the clipboard icon; a staff member whose access has ended shows the Active switch off, disabled, Access Ended. Add Application gains the sections Citizenship And Ethnicity (Country Of Origin required when not a United States citizen), Parish Details (Parish Name, City, Pastor, Phone) and Family Details (father and mother); the same form is the new `/edit-application` page (`PUT Application/UpdateApplication`, script 866), opened by Edit Application on Review Application while the application is open, which also shows the three new cards.

Files: `Source/Frontend/seminary/src/modules/admissions` (types, validator, utils, service, hooks, routes, `ApplicationFormPage`, `ReviewApplicationPage`, `ChecklistCard`), `formation` (`formationUtils`, `StageGuideCard`, `FormationPage`), `user-details` (`StaffTab`), `src/app/components` (`RowActions`, `Modal`, `layout/nav.ts`). `npm run check` passes in `seminary`.
## 2026-12-11: Form information notes inside the first section (all nine apps)

Owner request: on Diocese, Institutions, Institute Details the note "You have view-only access to this record." sat above the page panel. `Form` now hands the note to the first form section (`FormPanelSection note`): it is drawn under the section title and its rule, above the fields, in the same Info Note (`Alert tone="info"`). A form with no section still shows it above its fields. `Form` also takes an optional `note` prop for a page's own read-only or workflow note (the same place, next to the view-only note); the Diocese and Parish form pages that drew such a note above the form pass it there (circulars, events, news, newsletters, institutions, announcements, connect cards, posts, activities, meetings, store items). Texts and the conditions that show them are unchanged; no Save button is added for view-only users. Seminary keeps its `FormPanel notice` for the refused-save message and takes the view-only note into the first section like the others.

Not moved (still outside a panel, left for a page-by-page decision): list and detail pages that draw a note as a sibling of the panels (event Country and State lists, Diocese Congregation detail and member pages, Parish group-inactive notes on list pages, job-portal share and withdrawn notes, and similar).

Files: `src/app/components/formControls/Form.tsx` and `FormPanel.tsx` (`form/` in `event`, and in `donor` both folders) in all nine apps, plus the form pages above. Not browser-verified.

## 2026-12-14: Event app, Edit Event and its tabs

Reference: the Add Event page. Scope: `Source/Frontend/event` only, except `ButtonNavbar` (see below). Not opened in a signed-in browser (no backend or sign-in in that session); checked by type-check, ESLint and build.

| Change | Files |
|---|---|
| Edit Event form is its own panel under the event summary and tabs, with the grey page title band and the required-field note at its top, as on Add Event; a Completed event shows an info note above the first section | `event-context/components/EventBand.tsx` (`separateChildren`), `events/pages/EventFormPage.tsx`, `events/pages/partials/EventForm.tsx` |
| The tab strip has no outer card and uses tighter segments (`dense`), so the eight tabs fit one row on a wide screen and still wrap on a narrow one | `EventBand.tsx`, `ui/ButtonNavbar.tsx` (new optional `dense` prop; copied byte-identical to the other eight apps, F-15) |
| The content of every other tab (Checklist, Speakers And Sponsors, Photos, Registration Setup, Registrations, Promotions, Money) sits in one `PagePanel` with the page title band at its top; the section cards inside are secondary cards, so there is no panel inside a panel | `EventBand.tsx`, the `*Panel.tsx` partials of the event-operations, orders and promotions modules (`PrimaryCard` to `SecondaryCard`) |
| Info icon beside the label for Event Category and Event Type, instead of a line under the field | `form/FieldShell.tsx`, `form/OptionPicker.tsx` (new optional `info` prop), `EventForm.tsx` |
| Change Status dialog: Update first, Cancel last | `events/components/EventStatusModal.tsx` |

Follow-up (same day): every tab now follows the Registration Setup design. `EventBand` draws the tab content in one `FormPanel` (title band at its top) and each section of a tab is a titled `FormPanelSection` (Speakers, Sponsors, Photo Gallery, Live Streaming, Orders, Check-In, Badges, Promotion Links, Send Invitations, Budgets, Donations, In-Kind Gifts, Tasks); the Registration Setup page holds Registration, Questions, Tickets and Discounts as sections of its one panel with Save and Cancel as its footer. The inner card of a section keeps its actions (Add buttons) but not a second title; a section with two blocks keeps the sub-block title (Badge Options, Links, Share, Already Invited).

Left as it was: table actions, modal footers and the sub-pages that open from a tab (add or edit speaker, ticket and so on); they were not audited in a browser.

## 2026-12-15: Contextual information icons and tooltips (all nine apps)

Reference: the `donor` Add Donor Password info tooltip (compact, left-aligned, wrapping, regular weight, theme bubble with arrow). Every contextual "i" is now `0.785em` square and opens the same compact tip. Only the drawn icon is smaller: the button or span around it keeps its 16 to 24 px click, hover and touch area.

| Change | Files |
|---|---|
| One rule `svg.svg-inline--fa.info-icon, svg.info-icon { width: 0.785em; height: 0.785em; flex-shrink: 0 }`, above Font Awesome's own size and a wrapper's `[&>svg]:size-*`; only icons carrying the class change | `designSystem/theme/base.css` (all 9) |
| `INFO_TIP_CLASS` (`max-w-64 px-2.5 text-left text-xs font-normal whitespace-normal`) exported by the Tooltip; used by every contextual info tip, so one place sets the look. A short action label keeps the default bubble | `ui/Tooltip.tsx` (7 apps), `tooltips/Tooltip.tsx` re-export, `event` `ui/Tooltip.tsx` (new `bubbleClassName` prop) |
| `donor` `tooltips/Tooltip.tsx` replaced by the `parish` Tooltip (byte-identical): it was an older copy that placed the bubble before measuring it, the cause of the Institution Job Role tip vanishing under the pointer; it also gains the 350 ms hide delay and the scroll check. Side effect: the Show / Hide Password tip in `donor` form controls is 14 px instead of 12 px, as in the other apps. The `donor` and `event` `ui/Tooltip` (older `text` API) place with CSS transforms and measure in a layout effect, so they do not have the defect and were not replaced | `donor/.../tooltips/Tooltip.tsx` |
| Icon colour is the app's primary token (`text-primary-600 dark:text-primary-400`, hover 700 / 300); the hard-coded `text-slate-400` and `text-fg-subtle` are gone. Label, required mark and icon gap is 4 px (`event` was 6 px) | `FormFieldInfoTooltip`, `FieldShell`, `FormPanel`, `InfoTip`, `event` `form/FieldShell` and `form/Choice` |
| Label rows set `text-sm` (`text-base` large) so the em is the label size; the `event` hint span has a 16 px box | `FieldShell` |
| Info note: `Alert` tone info icon uses `info-icon` in a centred 16 px cell; the other tones keep their size. Note box, colours and wording unchanged; it is not a tooltip | `ui/Alert.tsx` |

Not changed: section heading illustrations, toast, navigation, table action, button, KPI, confirm-dialog, warning, error and success icons, and ordinary action-label tooltips.

**Note:** the working tree held none of the earlier 2026-12-15 icon-size edits when this round started (reverted outside this session), so they were applied again together with the tooltip work.

**Verified:** `npm run check` passed in all nine apps. Browser (mocked context, signed out, real `donor` `FormFieldInfoTooltip` mounted on the login page at 5186): icon 10.99 px square at 14 px text, button 16 x 16 px, tip 256 px wide, 12 px regular text, 6 x 10 px padding, 10 px radius, left-aligned, wraps to 4 lines, sits 8 px above the icon without overlap and stays open while the pointer rests on it, Escape closes it. **Not verified:** signed-in pages (no credentials): Donor Add Donor, Institution Edit Staff Job Role, Event Add Event Category and Type; the other eight apps in a browser; light versus dark colour (the dark reading was taken but the light reading did not refresh in the background tab); tablet and phone widths; touch; tips near the viewport edge and inside modals. No frontend tests exist.

## 2026-12-15: Duplicate and false "Session Expired" toast on sign-in (all nine apps)

**Root causes (both reproduced in the browser before the fix).**
1. *Duplicate:* every sign-in page read the stored notice while rendering (`useState(takeSessionNotice)`) and toasted it from an effect that depended on that value. React StrictMode runs that effect twice with the same value, so one stored notice gave two toasts (counted: 2).
2. *Shown when nothing expired:* the shared `httpClient` stored the notice and signed out on **any** 401 that was not marked `skipAuthRedirect`, whether or not the request carried a token of an open session. An anonymous call, a response still in flight after a manual sign-out, a late answer of an earlier session, and the second and third 401 of the same expiry all stored a notice (and the late answer of an old session also signed out a newer session). The next sign-in page then showed Session Expired.

**Fix (shared files, identical in all nine apps, F-15).**
| File | Change |
|---|---|
| `app/config/httpClient.ts` | Each request records the token it was sent with (`sentToken`). A 401 ends the session only if that token is still the current one (`endsOpenSession`): the first 401 signs out once and stores the notice once, every later or older 401 only fails its own call. Sign-out happens before the notice is stored |
| `app/stores/sessionStore.ts` | `login` and `logout` clear an unread notice (new sign-in, manual sign-out) |
| `app/utilities/sessionNotice.ts` | New `clearSessionNotice` |
| Sign-in pages (`LoginPage`: congregation, diocese, donor, event, institution, parish, parish-acutis, seminary; `SignInPage`: donor, job-portal) | The notice is taken inside the effect (`useEffect(() => { const notice = takeSessionNotice(); ... }, [])`), so StrictMode consumes it once and the second run finds nothing. Seminary's page never showed the notice; it now does, like the others |

Unchanged: title, message, warning type and Toastr design, token expiry, 403 handling (not an expiry), sign-in 401 (`skipAuthRedirect`), CFR redirect, storage keys, routes and guards.

**Verified in the browser (real modules, fake server, no real sign-in):** parish, signed out: a stored notice gives 1 toast on /login (was 2), 0 after a refresh and 0 on a fresh visit; anonymous 401s store nothing; 3 parallel 401s of one session give 1 sign-out and 1 notice; a 401 for an earlier token leaves a new session signed in; a 401 in flight during a manual sign-out stores nothing; re-login clears a stale notice; a second expiry gives one new notice; a 403 keeps the session. Event: stored notice gives 1 toast. `npm run check` passes in eight apps (congregation, donor, event, institution, job-portal, parish, parish-acutis, seminary). **Diocese** type-check fails only on the three DevExpress imports of `CertificateDesigner.tsx` (packages listed in package.json but not installed in this checkout); ESLint on the changed folders passes and the changed files are identical to the other apps. **Not verified:** a real sign-in and real expiry against the API, token refresh (none exists in these apps), the other apps in a browser, multiple apps open at once (browser storage is per origin, so separate ports do not share it; apps served under one origin would share `cc-session-notice`). **No regression tests were added:** the frontend has no test runner (F-7) and a dependency was not added; the scenarios above were run as a one-off browser script.

## 2026-12-15: Information icon refined from 0.785em to 0.875em (all nine apps)

The contextual info icon was slightly small against the reference. The one shared rule `svg.svg-inline--fa.info-icon, svg.info-icon` in each app's `designSystem/theme/base.css` now sets `width` and `height` to `0.875em` (was `0.785em`); that is the only change, so every user of the class follows: field label and hint icons, section description, option and Choice info, `InfoTip` and the info Alert. Tooltip design, placement, timing, hit areas and the other icons are untouched. No page set its own size.

**Verified:** `npm run check` passes in eight apps; `diocese` fails only on the three missing DevExpress imports of `CertificateDesigner.tsx` (not installed here). Browser (parish, signed out, real `FormFieldInfoTooltip`, `FieldShell` and `Alert` mounted on the login page): label, hint and info-note icons are 12.25 px square at 14 px text (was 10.99 px); buttons stay 16 and 20 px; a warning icon stays 16 px; the info note icon sits on the first line of a wrapped note. **Not verified:** the comparison with the reference screenshots (they were not available to me, so 0.875em is applied as specified and not measured against them); signed-in Institution Add Staff, Donor Add Donor and Event Add Event pages; dark theme and tablet and phone widths; the other eight apps in a browser (same CSS rule in all nine).

## 2026-12-16: Information icon, compact circular hover and focus highlight (all nine apps)

Review result: Logo, Parish Priest and Pastors on the Diocese Parish Details page all render through the same shared path (`FormSelect` / `FormMultiSelect` / upload -> `FieldShell` -> `Tooltip` with `INFO_TIP_CLASS` -> `.info-trigger` + `.info-icon`). The differences seen earlier came from per-component button classes (a 20 px box with a hover fill in `FieldShell`, a 24 px box in `FormPanelSection`, none in some option controls) that earlier changes of this branch already replaced by the single `.info-trigger` rule. Remaining gap closed here: the rule drew no circle at all.

| Change | Files |
|---|---|
| `.info-trigger` now shows a compact circle (its own 20 px box, `primary-100` tint, dark `primary-950`) on hover and focus-visible, `primary-200` / dark `primary-900` while pressed; the 2 px focus ring stays for keyboard focus. Nothing is drawn at rest, no outline, no size change, so no layout shift | `designSystem/theme/base.css` in congregation, diocese, donor, event, institution, job-portal, parish, parish-acutis, seminary (the info block is identical in all nine) |

Unchanged: icon size 0.875em, 20 px hit area, the 4 px label-to-icon gap, `INFO_TIP_CLASS` and the `Tooltip` placement, measuring and timing code, tooltip texts, the info `Alert` (not interactive, no highlight), every other icon. Colours come from the app's own `primary` tokens, so each app keeps its brand colour.

**Verified:** `npm run check` passes in parish, donor, event, congregation, institution, job-portal, parish-acutis and seminary; diocese still stops on the three missing DevExpress imports of `CertificateDesigner.tsx` (packages not installed here), so its build is not verified. Browser (parish dev server, login page, a real `.info-trigger` + `.info-icon` mounted): box 20 x 20 px, icon 12.25 px (0.875em), label-to-icon gap 3.9 px, primary colour; the compiled rule contains the hover, focus-visible, active and dark variants. **Not verified:** the hover circle on screen (the pane did not deliver a hover to the page), signed-in pages, dark theme, tablet and mobile widths, Escape and modal behaviour (code untouched).

## 2026-12-16: QA defects of the Parish portal (shared fixes in all nine apps, the rest in `parish`)

46 defects of the QA round on the Parish portal. What each shared part does: `.claude/architecture/Platform/frontend.md`, last item. The Parish pages: `.claude/architecture/Parish/pages.md`, last section.

| Shared part | Files (`src/app`) | Apps |
|---|---|---|
| Sign Out: other windows, old storage keys, query cache, next start page | `stores/sessionStore.ts`, `config/queryClient.ts`, `config/httpClient.ts`, `components/layout/RequireAuth.tsx` | nine |
| Error page inside the app, one reload after a release | new `components/layout/ErrorNotice.tsx` and `RouteErrorPage.tsx`, `ErrorBoundary.tsx`, `routes/index.tsx` | nine |
| Table Refresh, agenda list, layout at high zoom, Catholic Content retry, time in a zone | `DataTablePagination.tsx`, `AgendaList.tsx`, `AppLayout.tsx`, `CatholicContentWidget.tsx`, `utilities/timeZone.ts` | nine |
| Read-only "-", no `*` or progress when read-only, placeholder colour, date range grid, sticky bar on a low window, 24 px info buttons, textarea `autoFocus` | `components/formControls/*` | eight; `event` has no `formControls` and got the date range grid and the sticky bar in `components/form` |
| Info tip | `components/ui/InfoTip.tsx` | congregation, diocese, institution, job-portal, parish, parish-acutis |
| E-mail trimmed, "Is Required" before the format message | `modules/authentication/pages/LoginPage.tsx` | diocese, donor, parish |

**Needs the new Parish API** (scripts 931 and 940 first, `.claude/architecture/Parish/backend.md` section 8): the header photo, the dashboard's date and the end of the token at Sign Out. **Not recorded here:** build, test and browser results of this round.

**Group C, the same day (`parish` only, 13 more defects and the password card; owner decisions).** No shared part changed. What each page does now: `.claude/architecture/Parish/pages.md`, last section.

| Page | Change |
|---|---|
| Daily Reading | one read-only page with the Catholic Content Mass readings and a USCCB link; the list and the form are deleted |
| Account & Security, Forgot Password | the Change Password tab is removed; Forgot Password points to CFR |
| Member form, family member dialog | no Portal Sign-In Access under 18 |
| Deanery, Parish | the Notes section is gone; a generated "MIG-" id is not shown; the current priest is in Pastor History |
| Activities, My Ministries | "Overdue" badge beside the saved status |
| Connect Card, Community Directory | View Ministries on a volunteer card opens the Ministries tab |
| Mass Requests, Family Transfer | "How It Works" note |
| Menu | Cluster and Alerts hidden (script 939, applied to the development database on 2026-12-17 only); `/alerts` has no page |
