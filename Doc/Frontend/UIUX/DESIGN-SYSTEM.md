# Design System: Diocese App (Catholic Manager)

State as of 2026-11-18 after Phase 1; items of `UIUX-IMPROVEMENT-PLAN.md` that are not built yet stay marked **Proposed**. Source of truth: `src/designSystem/theme/theme.css`, `base.css` and the components in `src/app/components`. When this page and the code disagree, the code wins.

## Principles
1. **Reverent and calm.** Purple identifies the brand, gold marks a few meaningful highlights, everything else is neutral. No heavy gradients, no decorative imagery that competes with content.
2. **Clear before compact.** Users include older clergy and part-time parish staff: large readable text, obvious actions, one primary action per screen, plain wording.
3. **Safe by default.** Nothing destructive or irreversible happens without a confirmation; unsaved work is never silently lost (Proposed: guard).
4. **Accessible.** WCAG 2.2 AA: 4.5:1 text, 3:1 control borders and icons, visible focus, full keyboard use, 24 px minimum targets (36–44 px for primary actions).
5. **One way to do each thing.** Pages compose the shared components only (rule F-6); a new need becomes a prop or a shared component, never a one-off.

## Color (light theme, 2026-11-18, pilot)

The theme is light first: a pale cool-grey page, white cards with a hairline border and a very light shadow, charcoal text, one purple for actions and the active state, gold only as a small accent. There is no dark-purple block anywhere in the light theme. The token file is `src/designSystem/theme/theme.css`.

### Palette
| Token | Value | Use |
|---|---|---|
| `--page` | #F7F7FB | Application background |
| `--surface` | #FFFFFF | Cards, sidebar, top bar, fields |
| `--surface-muted` | #F3F2F8 | Disabled and read-only fields, secondary cards, hover |
| `--fg` | #344054 | Primary text (10.46:1 on white) |
| `--fg-muted` | #5B6478 | Secondary text (5.93:1 on white, 5.55:1 on the page, 5.06:1 on lavender). The brief's #667085 is 4.24:1 on lavender, so the secondary text is one step darker |
| `--fg-subtle` | #667085 | Placeholders and hints on white (4.97:1) |
| `--line` | #EAECF0 | Card and divider lines (decorative, 1.18:1 by design) |
| `--field-border` | #858D9D | Border of a form control and of a switch (3.34:1 on white, 3.12:1 on the page) |
| primary-600 | #6D45C5 | Primary button (white text 6.35:1), links, focus ring, active-nav marker |
| primary-700 | #5B37AA | Text on lavender (6.96:1), hover |
| primary-50 | #F0EAFE | Lavender: selected state, icon tiles |
| primary-950 | #231546 | Small dark accents only |
| gold-400 | #D8B66A | Decorative accent (the rule under a title, the cross tile). 1.94:1 on white, so it never carries text or a state alone |
| gold-700 | #6F5419 | Gold text on a gold tint (badges) |
| success / warning / error | 700 shades | Status text and filled buttons (white on success-700 5.69:1, on warning-700 5.43:1, on error-700 6.57:1) |

Dark mode keeps its own tokens (surface #1B2438, page #121A2B) and the same names.

### Measured on the rendered pilot pages (WCAG 1.4.3)
| Element | Ratio |
|---|---|
| Page title on the page | 9.79 |
| Active nav item (primary-700 on lavender) | 6.96 |
| Inactive nav item, section labels, KPI labels, welcome line | 5.93 |
| KPI figure | 10.46 |
| Footer text on the page | 5.55 |
| Role badge | 5.03 |

### Liturgical season chip
Advent and Lent violet, Christmas Time and Easter Time gold, Ordinary Time green, as a light tinted `Badge` with a dot. Season only; feasts and local solemnities are not computed.

## Typography
| Role | Family | Size / weight |
|---|---|---|
| Interface and data | Inter Variable | 14 px body, 12 px meta |
| Headings | Public Sans Variable | Card title 16 px semibold, section 20 px, banner 24 px bold |
| Page title | Merriweather Variable | 20 px (title band). **Proposed:** Public Sans, to drop the 97 kB font |
| Field text | Inter | 16 px (Phase 1: no iOS zoom); labels 14 to 15 px |
| Stat value | Public Sans | 30 px extrabold |

Rules: Title Case for labels, buttons, tabs, headings and column headers (F-12); sentence case for placeholders, hints and body text. Reading content (Bishop's Message, announcements) at 16 px, line height 1.6, max 70 characters per line (**Proposed**).

## Spacing, radius, elevation
- **Spacing:** Tailwind 4 px scale through the `Stack`/`Row`/`Grid` primitives (gap 0–10). Card padding: primary `px-5 py-4`, secondary `p-4`, tertiary `p-3`. Page: `px-4 sm:px-6 lg:px-8`.
- **Radius:** sm 6, md 8, lg 10 (controls, buttons, nav items), xl 12 (cards, banners), full (badges, avatars). **Proposed:** retire `rounded-2xl` (16) and bare `rounded` (4).
- **Shadows:** `shadow-card` (resting cards), `shadow-pop` (menus, dialogs). No other shadows.
- **Z-index (Proposed scale):** sticky header 20, sidebar 30, drawer 40, fullscreen table 50, dialog 60, toast 70.

## Breakpoints
Tailwind defaults: sm 640, md 768, lg 1024, xl 1280, 2xl 1536. Sidebar fixed from lg (256 px, 72 px collapsed, tooltips on the right); a drawer below lg. Grids: 1 column on phones, 2 from md, 3 from lg, 4 from xl.

## Components (in `src/app/components`)
| Group | Components | Notes |
|---|---|---|
| Layout | AppLayout, PageHeader, WelcomeBanner, StatCard, MetricBar (one container for all figures of a page), Fact, primitives (Stack, Row, Grid, Text, Heading, Show, FilterBar, FilterAction), AuthShell, BrandLogo | One sidebar entry per feature; the page header is the title + primary action only |
| Actions | Button (primary, secondary, outline, ghost, danger, success, warning, info; xs 28 / sm 32 / md 36 / lg 44 px), IconButton (24–40 px, always labelled), MenuDropdown (items can carry a `description` line and a `checked` tick, 2026-12-09) | Save left, Cancel right, centred (F-21) |
| Forms | Form, FormSection, FormGrid, TextField (phone/zip masks), Textarea, NativeSelect, Select/MultiSelect (OptionPicker; in the apps with `formControls/MultiSelect` it can be creatable: type a text, `Add "x" as new {noun}` adds it as a chip, see Platform `frontend.md`), TagInput, DateRange, FileUpload, RichTextEditor, Checkbox/Radio/Switch/Segmented | 36 px fields, error under the field with `role="alert"` |
| Data | DataTable (server mode, sort, search, columns, fullscreen, CSV), RowActions, Pagination, PrintableTable | Actions column first |
| Feedback | notify / ToastCard, Alert, EmptyState, Skeleton, Spinner/PageSpinner, ConfirmDialog, Modal (a `badge` after the title and `headerActions` before Close, 2026-12-09) | Toast = page title + API message (F-11) |
| Display | Card (Primary, Secondary, Tertiary), Badge (7 tones), Avatar, Tabs (rounded light tabs, purple active edge; `variant="pill"`: filled rounded tabs), IconBadge (glyph on a soft or gradient tile), PromptCard / RowButton (a card or a pill row that is one button), CenterIntro (centred welcome block), PinnedPanel (header and footer pinned, content scrolls), DockedPanel (a right-hand panel beside the page, not over it: no backdrop or scroll lock, the page narrows from 1024 px; 2026-12-10), ComposeBox / PillMenu (rounded message box with a round submit button; small rounded button that opens a ticked menu; 2026-12-09, first users: the Diocese and Parish AI Assistant panel), ButtonNavbar (2026-12-01: a wrapping row of shared Buttons that switches a view or section, the chosen one white with a thick dark bar on its left edge, the others dark filled (primary 700) with white text, an optional icon at the end of the label in the gold accent colour, icon names chosen in code per page; CFR Sync, Data Acquisition, Liturgy Calendar and, in `diocese` and `parish-acutis`, every other page-level tab strip, which no longer uses `Tabs` except the Bishop's Message compare drawer), Stepper, Tooltip, InfoTip (info icon, tip opens to the right; not in event and donor), RichTextView, Charts (Bar, Area, Donut), MonthCalendar, AgendaList (calendar list view by day) and CalendarFilterChips (toggle chips with colour dots and counts; both 2026-12-07, with the 15 calendar tones of `calendarTones.ts`) | Charts carry an `sr-only` data table |

## Light shell and page patterns (2026-11-18, pilot)
- **Page area:** no outer card; the title, then white cards, sit on the page background. Horizontal padding 16 / 24 / 32 px (phone, tablet, desktop), 24 px vertical.
- **Page heading:** `PageHeader`: 24 px semibold charcoal title, a 36 px gold rule under it, an optional one-line description (14 px secondary), actions and the required-field note on the right. No dark band. (Rules F-25 and F-28 were amended.)
- **Sidebar:** white, a hairline right border, 16-px outline icons, section labels in small caps secondary text, the active item on lavender with a 3 px purple marker and primary-700 text, nested items indented under a hairline rule, a slim scrollbar; 256 px expanded, 72 px collapsed (tooltips), a 288 px drawer on a phone.
- **Top bar:** white with a hairline border; the organization as plain bold text, its name only, with no card, border, icon tile or caption (owner instruction 2026-12-01; it shows only when the session has an organization, it is a label, not a selector), the role badge, the theme switch and the account menu.
- **Cards:** 12 px radius, hairline border, `shadow-card` (one 1 px, 5 % shadow); secondary cards are a tinted block, tertiary a plain bordered tile.
- **Welcome strip:** a white card with a soft gold cross tile, the greeting, a line, today's date and the season chip; about 76 px high.
- **Charts:** dashed horizontal grid lines, rounded bars capped at 56 px, series colours from `--chart-N`.

## Character and density (2026-11-18, polish)
- **Type:** Inter for the interface and figures, Public Sans for headings, Merriweather italic only for a motto or tagline (`IdentityCard`). Figures in tables are tabular. Base text 14 px, field text 16 px, page title 24 px, section title 16 px.
- **Page heading:** a lavender wash (primary-50 to transparent) behind the title and a faint three-arch line drawing at the right (7 % opacity, wide screens only).
- **Split section (xl and up):** a 192 px column (icon tile, title, one-line description) and the fields; below xl the title sits above the fields.
- **Form grid:** columns follow the grid's own width: 1, then 2 from 448 px, 3 from 672, 4 from 896.
- **Identity card:** 48 px purple tile with a gold ring, name (18 px), italic line, up to four label/value facts; 3.5 / 5 spacing.
- **Sidebar density:** 32 px items, 28 px sub-items, 20 px between sections; only the group holding the current page is open.
- **Table:** grey header (surface-muted) with 14 px semibold muted text, hairline row dividers, no zebra, hover lavender 60 %, 10 px cell padding, a 96 px minimum cell width.
- **Dashboard rhythm:** KPI cards 64 px high; three widgets share a row from 1280 px.

## Dashboard and form patterns (2026-11-18)
- **Page title:** the dark band is always the first element of the page; the greeting strip sits under it as an `h2`, about 60 px high on a desktop.
- **KPI card:** 40 px icon tile, 14 px label (wraps), 24 px bold tabular figure, optional trend; a card that opens a module has a chevron, a hover tint and the global 2 px focus ring; zero or unknown figures use the quiet text colour (4.9:1). Groups of 4 to 5 cards: `Grid cols="kpi"` (2 columns, 4 from 768) and `"kpi-5"` (2, 3 from 768, 5 from 1536).
- **Empty card:** `EmptyState compact` (24 px padding, 40 px icon); a chart with no values shows one instead of an empty plot.
- **Form section:** heading (16 px semibold, `h2`) over a rule, inside a card; the section is a labelled `group`. Fields use 14 to 15 px labels, 36 px controls, a 3-column grid from 1024 (4 for short fields), one column on a phone.
- **Field messages:** an error is an icon plus text in danger-700 (danger-400 in dark), announced with `role="alert"` and linked with `aria-describedby`; a required field adds a hidden "(required)" and a visible asterisk (danger-700). A date field carries the hint "Format: MM/DD/YYYY".
- **Read-only form:** values at full text contrast on the muted surface, default cursor, no asterisks, no required-field note, a "view-only" note at the top, Save hidden and Cancel kept.
- **Sticky action bar (in the card footer since 2026-12-01; no bar outside a card, second change the same day):** the bar goes to the footer of the card that holds the form, whatever the card is (form panel, primary or secondary card, page panel, data table or the last section); a Back-only page puts Back in the title band.  Save and Cancel centred, drawn by `Form` as the footer of the form card (inside the container, sticky to the bottom of the window while the card is on screen); the page keeps `scroll-padding-bottom: 6rem` so a focused field is never covered.

## Icons
Font Awesome Free icons through `Icon` (`xs` 14, `sm` 16, `md` 20, `lg` 24, `xl` 32). Navigation 20 px, inline 16 px. Icons are hidden from screen readers unless they carry meaning alone. One icon per concept across the app (**Proposed:** fix the dashboard repeats).

## Dropdown with inline create

**Preview:** in `Source/Frontend/diocese`, `npm run dev` and open `/preview/` shows the standard, no-permission, quick-create, dialog and link approaches on browser-local data (development-only, outside `src`, not in the build).

**Status: available in the shared `Dropdown` / `FormSelect` (diocese, parish, parish-acutis, congregation, seminary); enabled in no page or module. Each dropdown adopts it later, on an explicit business decision.

Off by default: without `allowCreate` the menu is exactly the standard one. When enabled, an "Add New {createLabel}" action (Plus icon) sits under a divider below the scrollable options, so the search box and the action stay visible while the list scrolls. With text typed and no exact match it reads `Add "text"`; with no match it also shows "No matching records found."; an exact match (ignoring case and extra spaces) hides the contextual action unless `createOnExactMatch` is set. While `loading` or after a `loadError` the menu shows that state and no action. Nothing is ever created by typing, Tab or leaving the field.

| Prop | Default | Purpose |
|---|---|---|
| `allowCreate` | `false` | Turns the feature on |
| `canCreate` | `false` | The caller's permission result |
| `createLabel` | none | Names the record: "Add New {createLabel}" |
| `onCreate(searchText)` | none | The consumer's creation workflow |
| `createOnExactMatch` | `false` | Keep `Add "text"` when an option matches exactly |
| `searchPlaceholder` | `Search...` | Placeholder of the search box |
| `loading`, `loadError` | none | Show "Loading..." or the error text instead of the empty state |

The action appears only when `allowCreate`, `canCreate` and `onCreate` are all set and the field is enabled and editable.

## Quick add beside a select

**Status (2026-12-15): in use** on 12 selects of `parish` and 8 of `diocese` (lists in `.claude/architecture/Parish/pages.md` and `.claude/architecture/Diocese/pages.md`). A `+` icon button (`QuickAddButton`, primary, large) sits directly right of the select, passed as `actionButton` to `FormSelect` / `FormMultiSelect` (also `Dropdown` / `MultiSelect`); it is hidden while the form is read only and when the person may not add to that list. It opens a small dialog (`QuickAddModal`: one Name field with autofocus, the required note, Save then Cancel); on Save the API's message is shown, the option list is read again, the dialog closes and the new option is selected (added to the chosen ones in a multi-select). A refused save keeps the dialog open with the message. A list that needs more than a name has a dialog of its own in its module (a congregation house: House Name and House Type). In the seven apps of the shared-code set, not in `seminary`.

```tsx
// Standard usage (today)
<FormSelect name="vicarGeneralId" options={options} placeholder="Select vicar general" />

// Creation-enabled usage (documentation example, not used in any page)
<FormSelect
  name="masterId"
  options={options}
  placeholder="Select record"
  allowCreate
  canCreate={hasCreatePermission}
  createLabel="Record"
  onCreate={handleCreateRecord}
/>
```

**Contract of `onCreate(searchText)`:** called once when the user activates the action (click, or Enter on it); the menu has closed and focus is back on the field; `searchText` is the typed text, trimmed with spaces collapsed ("" for the generic action). The component does nothing after the call.

**The consumer is responsible for:**
- **Permission:** compute `canCreate` (for example from `useFeatureAccess`); the API must enforce it too.
- **Quick create:** validate the text, call the module's service, show the API message with `notify.result`, refetch the option list, then set the field value to the new id.
- **Dialog create:** open the module's own dialog (prefilled from `searchText`), save through its service, close it, refetch the option list, then select the new id; Cancel leaves the field and the form unchanged. Render the dialog outside the page `<Form>` so its submit cannot reach the page form.
- **Duplicates, validation, persistence, audit:** the API and the module's validator own them; keep what was typed when a save is refused.

**Accessibility:** the action is a `role="option"` in the listbox, reached with the arrow keys (it is the last stop) and activated with Enter; `aria-activedescendant` follows it; the empty and loading states are `role="status"`, the load error `role="alert"`; the focus ring and light and dark colours come from the existing menu styles.

**To enable it in a module:** add the four props to its `FormSelect`, write the creation workflow in that module (service, hook, dialog), follow the contract above, and note it in that service's `frontend.md`.
