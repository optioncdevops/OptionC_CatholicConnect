# Page Validation Report: Diocese App

Date: 2026-11-18. This report records only what was actually checked. A page is not marked tested unless it was opened in a browser.

## Environment
- Frontend: `npm run dev` in `Source/Frontend/diocese` (http://localhost:5183), in-app browser.
- Backend gateway (https://localhost:5080): **not running**, so no page that needs the API (every page after sign-in) could be loaded with data.
- Build: `npm run check` (tsc, ESLint with zero warnings, Vite build) **passes**. The build reports chunks over 700 kB (Jodit, lazy), as before this work.

## Browser checks done
| Page | Widths | Result |
|---|---|---|
| Sign In `/login` | 1280, 390 | Renders; no horizontal scroll (`scrollWidth` = `clientWidth`); Tab shows a visible focus ring on Email; an empty submit shows inline errors under both fields; no console errors |
| Forgot Password `/forgot-password` | 360 | Renders; no horizontal scroll; logo, title, field, Send Reset Link and Cancel visible |
| Unknown path while signed out `/some-route` | 360 | Redirects to `/login` |

Observations from these checks:
- **Dark mode does not follow the operating system.** With `prefers-color-scheme: dark` the page stays light; the theme is a manual switch.
- **Heading order on Sign In and Forgot Password is reversed.** The marketing `h2` comes before the page `h1`, even on phones, where it is hidden.
- **Sign In validation text is in sentence case**, unlike the Title Case messages of the other forms.

## Phase 1 re-check (after the changes)
| Check | Result |
|---|---|
| `npm run check` in `diocese`, `parish`, `event`, `donor` | Pass, zero warnings (the 700 kB Jodit chunk notice is the accepted one) |
| `parish-acutis` | ESLint passes; `tsc` has 2 errors from `jodit-react` missing in its `node_modules` (not caused by this change) |
| Forgot Password page, browser | Field text is 16 px; field border measured `rgb(133, 126, 145)` (#857E91, 3.9:1 on white); no chart-library request; page title correct |
| Sign In page, browser | Renders; field text 16 px; one `h1`; `color-scheme` meta is `light` |
| Production build | `dist/index.html` has no modulepreload of the charts chunk; the charts chunk is imported only by the dashboard page |
| Dev server | The earlier 500 and "Failed to reload DataTable.tsx" console lines came from a transient edit; the module now serves 200 |

### Status of each Phase 1 feature
| Feature | Implemented | Unit tested | Browser tested | Backend tested |
|---|---|---|---|---|
| Unsaved-changes guard | Yes | No tests exist (F-7) | No | No |
| Read-only mode and View actions | Yes | No | No | No |
| Dialog focus management, mobile menu, skip link | Yes | No | No | No |
| Menu, tabs, option picker and tooltip keyboard patterns | Yes | No | No | No |
| Pastor Transfer review dialog | Yes | No | No | No |
| Field-border and button contrast, dark tokens | Yes | No | Field border and 16 px text on Forgot Password only | n/a |
| Print sheets for reports and minutes | Yes | No | No (print preview not opened) | No |
| US date formats | Yes | No | No | No |
| Chart chunk lazy | Yes | No | Yes (no chart request on Forgot Password; no preload in the build) | n/a |

## Pilot polish (2026-11-18, stubbed data)
Fake answers injected into the browser session; layout and behaviour only. The pane is 1024 px wide, so larger sizes were measured by script.

| Page | Width | Overflow | Grid columns of the form sections |
|---|---|---|---|
| Diocese Details | 1440 | None | 3 (basic), 3 (address) |
| Diocese Details | 1280 | None | 3, 3 (after narrowing the title column to 192 px; it was 2) |
| Diocese Details | 1024 | None | 1 to 2 (no split below 1280) |
| Diocese Details | 768 | None | 1 to 2 |
| Diocese Details | 390 | None | 1 |
| Dashboard | 1440, 1280, 1024 | None | Sidebar groups collapsed; widgets in one row from 1280 |
| Vicariates list | 1280, 1024 | None | Not applicable |

Not tested: keyboard on the sidebar groups, screen reader, print, 360 px after this round.

## Light theme pilot (2026-11-18, stubbed data)
Same method as below: fake answers injected into the browser session, so layout and behaviour are checked, not the backend.

| Page | Width | Horizontal overflow | Notes |
|---|---|---|---|
| Dashboard | 1440 | None | Light welcome strip, three KPI groups, chart, cards |
| Dashboard | 1280 | None | Four KPI columns |
| Dashboard | 1024 | None | Two KPI columns (four were cramped) |
| Dashboard | 768 | None | Two KPI columns |
| Dashboard | 390, 360 | None | Two KPI columns; welcome strip stacks |
| Mobile menu | 360 | None | 288 px dialog; brand on one line |
| Diocese Details | 1440 | None | Description line, light sections, sticky action bar |
| Diocese Details | 390, 360 | None | One column |
| Dashboard, dark mode and collapsed sidebar | 1440 | None | Readable; tooltips not re-tested |
| Diocese Details | 1280, 1024, 768 | Not tested in this round | |

Contrast of the rendered pilot elements: 5.03 to 10.46:1 (see `DESIGN-SYSTEM.md`). Not tested: keyboard focus ring on the new nav states, screen reader, print.

## Dashboard and Diocese Details refinement (2026-11-18, stubbed data)
The backend was unavailable. These two pages were opened in the browser pane with fake answers injected into the page session (nothing committed); the figures are invented. They verify layout, behaviour and states, not integration.

| Page | Width | Horizontal overflow | Notes |
|---|---|---|---|
| Dashboard | 1440 | None | Title band first, compact greeting strip, three KPI groups |
| Dashboard | 1280 | None | Labels wrap (no truncation); 5-card group is 3 + 2 |
| Dashboard | 768 | None | KPI cards two per row |
| Dashboard | 390 | None | KPI cards two per row; cards stack |
| Dashboard | 360 | None | Labels wrap to two lines |
| Dashboard, zero data | 1440 | None | Muted zeros; chart and cards show empty messages |
| Diocese Details | 1440 | None | Field heights 36 px (inputs and selects), address text areas 66 px; last section clear of the action bar |
| Diocese Details | 768 | None | Two columns |
| Diocese Details | 390 | None | One column, sticky Save and Cancel bar |
| Diocese Details | 1280, 360 | Not tested | |
| Diocese Details, read-only role | 1440 | None | View-only note, values at full contrast, Save hidden |
| Diocese Details, dark mode | 1440 | None | Value 11.95:1, labels 12.85:1, field border 3.56:1 |

Console: read once (first dashboard run, no errors) and not re-read after each later step. Keyboard: the unsaved-changes dialog (focus inside, Tab trapped, page inert, focus returned) and the skip link were exercised; the KPI card focus ring was not.

## Not yet validated
Every signed-in page (45 routes), including every Phase 1 behaviour above, the dashboard, all forms, tables, dialogs, imports, print, dark mode and keyboard flows of the shared widgets, and the screen-reader behaviour. These need the backend running and a test account. Each phase in `UIUX-IMPROVEMENT-PLAN.md` ends with a browser pass of the pages it changes at 360, 768, 1280 and 1440 px, recorded here.
