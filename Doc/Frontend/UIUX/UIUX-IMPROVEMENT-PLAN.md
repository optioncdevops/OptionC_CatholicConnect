# UI/UX Improvement Plan: Diocese App

Date: 2026-11-18. Source: `UIUX-AUDIT-REPORT.md`. Status: **proposed, waiting for the owner's approval**. Nothing below has been implemented except the items marked done in `IMPLEMENTATION-CHANGELOG.md`.

## Decisions needed before work starts

1. **Shared code (rule F-15).** Most of the High and Critical fixes are in `src/app` (Modal, DataTable, MenuDropdown, Tabs, OptionPicker, tokens, `formatDate`). Under F-15 they belong in all six apps at once. Options: (a) build in Diocese, then roll out to the other five in the same phase (recommended: the bugs are the same everywhere); (b) Diocese only, roll out later (the shared files drift further from `parish`).
2. **US date format.** Change `formatDate` from `dd MMM yyyy` to `MM/dd/yyyy` (tables, forms) and use `MMM d, yyyy` for prose, and `formatDateTime` to a 12-hour clock. This changes the output of a converter used across all modules (F-18 says not to change one silently), so it needs an explicit yes.
3. **Read-only access.** A Read Only user should be able to open every record in a read-only view. Confirm this is the intended permission model (the legacy portal may have hidden records on purpose).

## Phases

Each phase ends with `npm run check` (zero warnings) in every app touched, a browser pass of the pages changed at 360 / 768 / 1280 / 1440 against a running backend, and an update of `PAGE-VALIDATION-REPORT.md`, `IMPLEMENTATION-CHANGELOG.md` and the architecture notes.

### Phase 1: Accessibility and safety foundation (shared components). Critical/High.
| Item | Files | Effort |
|---|---|---|
| Modal: initial focus, focus trap, return focus, `inert` background | `ui/Modal.tsx` | S |
| Mobile drawer on `Modal placement="right"` (dialog role, Escape, trap, scroll lock); collapsed sidebar scrolls; skip link to `main` | `layout/AppLayout.tsx` | M |
| DataTable: keyboard-operable rows (first cell is a button/link), `error` + `onRetry` state, `print:hidden` toolbar and pagination, `print:overflow-visible`, z-index scale above fullscreen, unique row-action ids, wrapping pagination | `dataTable/*` | M |
| MenuDropdown arrow keys and focus moves; Tabs focus moves, Home/End, `tabpanel`; OptionPicker combobox pattern, keyboard clear | `ui/MenuDropdown.tsx`, `ui/Tabs.tsx`, `form/OptionPicker.tsx` | M |
| Contrast tokens: field border token at 3:1 or more, success/warning fills one step darker, `gold-700` for gold text, `dark:` variants for `*-600` text | `theme.css`, `Button`, `Badge`, `ToastCard`, `FieldShell`, `Choice`, the listed components | M |
| Inputs at 16 px; reduced motion stops loops; PageHeader prints dark on white; ErrorBoundary friendly message | `FieldShell`, `base.css`, `PageHeader`, `ErrorBoundary` | S |
| Startup bundle: fix `manualChunks` so recharts loads with the dashboard only; split zod/axios/sonner; logo as SVG or small WebP | `vite.config.ts`, `assets/brand` | S |

### Phase 2: Workflow safety. Critical/High.
| Item | Files | Effort |
|---|---|---|
| `useUnsavedChangesGuard` (react-router `useBlocker` + `beforeunload` + ConfirmDialog) on every form page | new shared hook; all form pages | M |
| Read-only mode: `Form readOnly` disables the fieldset and hides actions; View action on every list for Read Only users | `form/Form.tsx`; list pages of Priests, Staff, Vicariates, Mission Parishes, Institutes, Ministries, Programs | M |
| Ministry and Meeting forms: stay in edit mode after the first save; tabs that save at once say so; confirm member, action item, education and formation removal | `ministries/*`, `priests/*`, `religious-people/*` | M |
| Pastor Transfer review dialog listing Name, From, To, Role; allow a role change in the same parish | `pastor-transfer/*` | M |
| User Rights: group names on the radios, dirty guard on role switch, "N Changes" summary, filter | `user-rights/*` | M |

### Phase 3: Clarity and US conventions. High/Medium.
| Item | Files | Effort |
|---|---|---|
| US date and time formats (after decision 2) | `utilities/dateFormat.ts` | S |
| Add/edit page titles ("Add Announcement", "Edit Council"); parent name on Activity and Meeting pages; return to the group after editing from Ministry Groups | the form pages | S |
| Form errors in hidden tabs switch to the tab and focus the field | `form/Form.tsx`, tabbed forms | S |
| Import wizards: reason for a disabled Next, step names on phones, "Import N Rows", password warning on step 1 | `ui/Stepper.tsx`, three import pages | S |
| Defaults: Country = United States, founding dates empty | parish, mission parish utils | S |
| Dashboard: banner as the page heading, linked-card chevron, matching skeleton, larger detail text, solid season chip, View All links | dashboard module, `StatCard`, `WelcomeBanner` | S |
| Bishop's Message reading view (prose width) for read-only users and as a preview; Posted On | `bishop-message/*` | S |
| Sign-in flow: autofocus, "Sign In" error title, forgot-password success panel, auto-login branded screen, live password checklist | auth modules, `AuthShell` | S |

### Phase 4: Print and reports. High.
| Item | Files | Effort |
|---|---|---|
| One Print per report through `PrintableTable` with all rows, letterhead and the filter lines; printable meeting minutes | reports, `MeetingDetailPage` | M |
| Report builder: ordered "Selected Columns" with up/down; confirm a type change; scroll to and mark a stale preview; type-aware texts | `reports/*` | M |

### Phase 5: Polish. Medium/Low.
Radius and size tokens (`text-[15px]`, `border-[1.5px]`, `z-[60]`, gold hex), distinct dashboard icons, sentence case in dialog body text, NotFound heading and title, Coming Soon wording, Institute form as a dialog, Profile photo on select, General Settings cards, a lighter rich-text build (Jodit trimmed or Tiptap).

## Needs backend work (documented, not done)

| Need | Why |
|---|---|
| Effective date (and optional reason) on Pastor Transfer | Canonical appointments are dated; the API takes no date today |
| Religious institute / congregation on religious people | The primary grouping for religious men and women is missing from the types |
| Prefix/title and ordination date in the Pastor list result | Lists cannot show "Rev." or ordination without the columns |
| Clergy of a parish on Parish edit | The edit API does not return or accept them |
| Dashboard history (counts per month, sacramental figures) | Trend lines and growth charts need historical data; none is returned, so none is shown |
| Daily Readings, Saint of the Day, liturgical calendar with feasts | Saint of the Day: now on the dashboard through the outside Catholic Content widget (`.claude/architecture/Platform/frontend.md`, "Components"). Daily Readings and prayer: the same widget offers them (`sections` `reading`, `prayer`) but no page shows them; a liturgical calendar with feasts is still not in this app (needs a licensed source, USCCB readings are copyrighted, and an owner decision) |
