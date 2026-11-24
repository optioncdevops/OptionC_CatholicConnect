# Diocese Dashboard: three design concepts (review draft, 2026-11-24)

Status: **concepts only, awaiting approval.** Nothing in `Source/Frontend/diocese` was changed for these concepts. The prototypes are static HTML with **sample data** (not API data) and a stand-in sidebar and header; they use the real brand tokens (Source Sans 3, Source Serif 4, purple `#7041c6`, gold `#a07e48`, light theme tokens from `theme.css`).

Files: `concept-a.html`, `concept-b.html`, `concept-c.html`, `base.css`, `shots/` (1920x1080, 1440x900, 1366x768 viewport captures, full-height captures, a true 768 px tablet frame and a true 390 px mobile frame per concept; the 390 px frames are rendered inside a 390 px iframe because headless Edge enforces a minimum window width).

## Assessment of the current dashboard
Repeated panel chrome (border + radius + shadow on every section), a four-tile KPI row, one icon chip per panel title, Bishop's Message and Clergy stretched to equal height (empty space), Diocese Life split into three equal columns inside one more panel, Quick Actions duplicating Add New. A before screenshot of the real dashboard was **not** captured: it needs a signed-in session (see "Not done").

## The three concepts
| | A: Editorial Intelligence | B: Intelligent Bento | C: Data-First |
|---|---|---|---|
| Composition | Open page, no cards; one wide editorial column and one narrow feed column | 12-column bento, panels of different weight and surface (white, warm, grey) | Dense ledger of every count on one line, ranked bar chart, dated timeline |
| Overview | Giant serif numerals separated by hairlines, View all and + Add under each | One lead tile (Parishes) and three smaller, one surface | Two grouped rows: Organisation and Community and operations |
| Clergy | Segmented bar + ledger with counts and percents | Donut with total in the centre + legend | Ranked horizontal bars on a 0 to 75% axis, total as a headline number |
| Bishop's message | Large serif pull text, byline and links | Warm panel, serif excerpt | One-line strip with date and links |
| Diocese life | Three groups visible in the feed column | Three columns visible, one surface | One chronological timeline with shape-coded types (circle birthday, diamond jubilee, square announcement) |
| Setup | Slim rail under the overview | Slim strip with a progress ring | Slim line with a four-step rail |

All three: no tabs, no nested cards, no per-section icon chips, no fabricated data (only counts the dashboard API already returns), zero values muted, text equivalents (`role="img"` with `aria-label`) on the visualisations.

## Weighted comparison (self-assessed from the rendered screenshots; not an independent review)
| Criterion (weight) | A | B | C |
|---|---:|---:|---:|
| Creativity and originality (20) | 17 | 14 | 16 |
| Premium appearance (15) | 13 | 13 | 13 |
| User friendliness (15) | 12 | 13 | 12 |
| Information hierarchy (10) | 9 | 8 | 8 |
| Space optimisation (10) | 6 | 7 | 9 |
| Accessibility (10) | 8 | 8 | 8 |
| Data visualisation (10) | 5 | 8 | 9 |
| Brand identity (5) | 5 | 4 | 4 |
| Responsive (5) | 5 | 4 | 4 |
| **Total (100)** | **80** | **79** | **83** |

None reaches the 90 target. Evidence behind the numbers:
- Space: at 1366x768, C shows every count, setup, the message, the chart and the start of the timeline; B shows overview, donut, message and the top of Community; A shows overview and message only (the clergy figure is below the fold). At 1920x1080, C fits almost everything on one screen.
- A is the most original and keeps View all and + Add on every count, but is a long scroll and its chart is the weakest.
- B has the clearest single visualisation (donut) but still reads as panels on a grid; it is the closest to the current dashboard.
- C is the strongest on density and data; its Bishop's message strip is the least editorial, and its counts have no inline + Add.
- Accessibility: colours use the existing tokens; contrast was reasoned from the token values, **not** measured with a tool. Keyboard order and focus rings (3 px purple outline) are in the CSS but were not tested with a keyboard in the real app.
- Mobile (390 px): A and C collapse cleanly to one column; B stacks the four overview tiles vertically (tall) and wraps the Add new label.

## Recommendation
Build **C as the structure** (ledger, ranked chart, single timeline, best use of space), **with A's editorial treatment of the Bishop's message** (serif pull text, byline, links) and **inline "+ Add" on the four overview counts** (A's pattern) to keep existing Add functionality. This is a combination, not a fourth variation: it keeps C's information hierarchy. Expected to score higher than any single concept, but that is a prediction, not a measurement.

## Not done (needs your input)
1. Before screenshots, the real before/after comparison and the space-utilisation comparison against the existing dashboard: need a signed-in browser session (authorised test access) or screenshots of the current screen at 1920x1080, 1440x900, 1366x768.
2. Implementation, role-based checks, empty and partially populated data states on the real dashboard, light and dark theme, keyboard and screen-reader checks: after approval.
3. Nothing is committed.

---

# Concept D: Premium Modular Card Dashboard (2026-11-24)

Status: **prototype only, awaiting approval.** `concept-d.html` is interactive: the buttons in its top bar switch between Populated, Partial and Empty data and a Dark theme; Show steps / Hide steps in the setup card and the chart legend hover work. Reference values from the owner's screenshot: Parishes 171, Pastors 54, Vicariates 0, Institutes 0 (not hardcoded in production). Every other figure is invented sample data. Nothing under `Source/` was changed.

Screenshots in `shots/`: `concept-d-1920x1080`, `-1440x900`, `-1366x768`, `-1440-full`, `-1440-partial`, `-1440-empty`, `-1440-dark`, `-1440-setup-open`, `concept-d-768-tablet` (rendered in a true 768 px frame), `concept-d-390-mobile` (rendered in a true 390 px frame, not a cropped desktop capture).

## What it is
Separate, individually crafted cards on a 12-column grid. All cards share one anatomy (12 px radius, 1 px border, no heavy shadow); each gets its own composition and one distinguishing treatment:
- **Four KPI cards** (no consolidated container): number left, a distinct geometric tile right (arch for Parishes, circle for Pastors, diamond for Vicariates, notched square for Institutes), actions at the bottom, a 3 px accent edge per category. A zero shows "None added yet" and promotes Add (Add vicariate) while View all stays. Cards in the row are equal height.
- **Setup**: compact lavender card with a circular 2/4 ring, the next action and Add vicariate, Show steps / Hide steps revealing the four steps.
- **Clergy and religious**: one card, one composition: donut with the total in the centre, legend rows with name (link), count and percent; hovering a legend row dims the other segments; zero categories stay listed, muted; an empty dataset shows a neutral ring and an Add pastor action; the chart has an `aria-label` with every count and percent.
- **Bishop's message**: lavender surface, 4 px accent edge, Source Serif 4 excerpt, date in the header, links in a footer row; empty state with Post message.
- **Community and operations**: one five-metric grid with separators; all five always shown; zero shows "None added yet"; unavailable shows a dash and "Not available" in italics (distinct from a real zero).
- **Birthdays, Jubilees, Latest announcements**: three separate cards visible at once, each with a count, date tiles, a compact empty state; Birthdays has a faint dot pattern, Jubilees a gold edge and wash, Announcements a slate rule and the Create announcement action.
- **Schools**: warm off-white card with four figures and two proportion bars (hidden when the diocese is not linked, as today).

## Weighted comparison (self-assessed from the rendered screenshots; not an independent review)
| Criterion (weight) | A | B | C | D |
|---|---:|---:|---:|---:|
| Creativity and originality (20) | 17 | 14 | 16 | 16 |
| Premium appearance (15) | 13 | 13 | 13 | 14 |
| User friendliness (15) | 12 | 13 | 12 | 14 |
| Information hierarchy (10) | 9 | 8 | 8 | 9 |
| Space optimisation (10) | 6 | 7 | 9 | 8 |
| Accessibility (10) | 8 | 8 | 8 | 8 |
| Data visualisation (10) | 5 | 8 | 9 | 8 |
| Brand identity (5) | 5 | 4 | 4 | 5 |
| Responsive (5) | 5 | 4 | 4 | 4 |
| **Total (100)** | **80** | **79** | **83** | **86** |

D scores highest of the four but **does not reach 90**. Evidence and reasons:
- First screen: at 1366x768 D shows the four KPI cards, the setup card and the complete Clergy and Bishop's message row without scrolling; at 1920x1080 it also shows Community and Schools. A and B show less of their structure at 1366; C shows more raw counts but less hierarchy.
- States: populated, partial (unavailable members and families, zero clergy categories, no message, no schools, empty Birthdays and Announcements) and empty all render without broken layout after one fix (Community goes full width when Schools is hidden, otherwise Birthdays jumped up beside it).
- Dark theme: renders legibly with the dark token set (cards, donut colours, lavender and gold washes); the stand-in sidebar brand text is low contrast in dark (the real sidebar is not part of this design).
- Mobile (390 px) stacks to one column cleanly; tablet (768 px) shows two KPI cards per row, but the three Diocese Life cards stack to full width, which makes a long page.
- Why not higher: it is still, by the brief, a card dashboard, so originality is bounded; the three Life cards and four KPI cards share a similar silhouette; the tablet layout is long; accessibility is reasoned from tokens and markup (aria labels, focus ring, 36 to 40 px buttons), not measured (no contrast tool, no keyboard or screen-reader pass); nothing has been run against real data or roles.

## Requirement check (what the prototype demonstrates, not production)
Four separate KPI cards with View all and Add: yes. Consolidated container removed: yes. Compact setup with ring and steps: yes. Single-composition donut card: yes. Editorial Bishop card: yes. Five-metric community card that never hides categories: yes. Three simultaneous Life cards, no tabs: yes. Schools redesigned: yes. No fabricated trends or growth figures: yes. No dark cards in light theme: yes. Source Sans 3 for statistics and controls, Source Serif 4 only for the Bishop's message: yes.

## Next step (needs your approval and one input)
1. Approve D (or name changes). I would then implement it in `Source/Frontend/diocese/src/modules/dashboard` with the existing components where they fit, driven by the real dashboard API and permissions.
2. For before and after screenshots, real-data states and role checks I need an authorised signed-in session (or screenshots of the current dashboard).
3. Nothing is committed.
---

# Production implementation (2026-11-24)

Concept D was approved, then the brief changed to "keep this layout, make the cards premium and minimal". The shipped dashboard (not committed) keeps the Concept D layout and uses a neutral card language: white cards, hairline border, 12 px radius, one soft shadow, one neutral icon style, brand purple only for actions, links and the donut (purple scale plus grey), no category colours, gold, coloured edges or patterns.

Evidence: `shots/production/` holds screenshots of the real production components inside the real application layout (fixture data in a temporary harness that has been deleted; not a signed-in session against the real API): `prod-1920x1080`, `prod-1440x900`, `prod-1366x768`, `prod-1440-full`, `prod-1440-partial`, `prod-1440-empty`, `prod-1440-readonly` (Add, Add Vicariate, Edit Message and Create Announcement are hidden for a read-only role, as before), `prod-1440-dark`, `prod-768-tablet`, `prod-390-mobile` (true viewport widths in a same-origin frame).

Found only by rendering the real components (all fixed): counts shown as "54.00" (the shared `formatAmount` is a two-decimal money format; replaced by an integer `formatCount`); KPI actions wrapping at 1366 px; headings rendering at weight 500 whatever the class (a global `base.css` rule); a fixture session wiped by a 401 (harness only).

Not done: a before screenshot of the previous dashboard (the owner's attached screenshot is the reference; it is not in the repository); a run against the real API with a signed-in role; a keyboard-only and screen-reader pass; a contrast measurement with a tool (colours are theme tokens).

## Quiet luxury refinement (2026-11-24)

Same layout; card craftsmanship only (see `.claude/architecture/Diocese/frontend.md`). Updated screenshots in `shots/production/` (1920x1080, 1440x900, 1366x768, 1440 and 1366 full height, partial, empty, read-only, dark, true 768 and 390 viewports). Defects found by rendering and fixed in this pass: Community figures not aligned when "Ministry Bodies" wraps (figures now pinned to the bottom of their cells); footer separator rule stripped the left padding of the Create Announcement button and indented wrapped links on mobile (rules now apply to links from `sm` up only). Still pending: a signed-in run against the real API, keyboard-only and screen-reader checks, a tool-measured contrast check.

## Final fine-tuning (2026-11-24)

Before: `shots/before-final/` (the quiet-luxury state). After: `shots/production/` (adds zoom125, zoom150, zoom200, longmessage). Checks run: `npm run check`; a contrast audit over every text element using computed colours (95 samples, no failure in light or dark; lowest 5.0:1 and 6.4:1); keyboard Tab order and focus ring; accessible names ("View all parishes", "Add Parish", "Message History", "Edit Message"); the Bishop's message date in two time zones; browser zoom to 200% without overflow; read-only role hides every Add, Edit and Create control. Defects found by rendering and fixed: grey inset invisible on a lavender card (card is now white), Community labels wrapping and misaligning figures, a long message cut mid-word, a 24 px legend link target. Pending: a signed-in run against the real API and a screen-reader pass.
