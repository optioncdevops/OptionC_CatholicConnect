# Diocese UI/UX standardization report (2026-12-07)

Branch `dev_event_theme_design`. Scope: `Source/Frontend/diocese` only. Reference apps: Event (EventGive), Donor, Parish-Acutis, Congregation. Change log entry: `IMPLEMENTATION-CHANGELOG.md`, "2026-12-07: Diocese brought to the EventGive / Donor / Parish-Acutis / Congregation look".

## A. Summary

| Item | Value |
|---|---|
| Status | Implemented; automated checks pass; not browser-verified (no test sign-in) |
| Modules reviewed | 13 (`administration`, `authentication`, `auto-login`, `cfr-launch`, `communication`, `dashboard`, `diocese`, `directory`, `ministries`, `password-reset`, `placeholder`, `profile`, `reports`, `seminaries`) |
| Routed pages with a title band reviewed | 99 |
| Shared files changed | 24 changed, 1 new (`ui/modalLayout.ts`) |
| Page / partial files changed | 86 |
| Confirmation dialogs migrated | 63 |
| Pages moved into one page panel | 20 |

Every routed page is affected by the shared changes (header, sidebar, title band, tables, dialogs, alerts, dates, tooltips).

## B. Reference improvements and how they were applied

How the reference was chosen: `congregation` carries the Parish-Acutis look and shares Diocese's code family, so it was the source. Each shared file was merged hunk by hunk, keeping the newer Diocese features.

| # | Improvement | Reference app | Applied to Diocese |
|---|---|---|---|
| 1 | Header: phone app mark, organisation chip, tooltip sides | Donor, Parish-Acutis, Congregation | Yes (`AppLayout`) |
| 2 | 18 rem sidebar, sub-items with icons | Donor, Parish-Acutis, Congregation | Yes |
| 3 | Title band without the decorative icon; rule under the band | Event, Donor, Parish-Acutis | Yes (`PageHeader`, `PagePanel`) |
| 4 | One page panel per page; secondary cards and tables inside | Parish-Acutis, Congregation | Yes, 20 pages |
| 5 | Add button on the right of the title band | All | Already so on every list page; tab Add buttons stay in the filter row (as Congregation member tabs) |
| 6 | Compact table header and rows, header tooltips, `embedded` full width | Donor, Parish-Acutis, Congregation | Yes (`DataTable`, `DataTablePagination`) |
| 7 | Row action icons in the theme primary colour, hand cursor | All four | Yes (`RowActions`) |
| 8 | Row action order View, Edit, the rest, Delete last | All four | Events list fixed (Delete after Convert To News); the other lists already complied |
| 9 | One-line table cells | Parish-Acutis, Congregation (truncate) | Already so in Diocese |
| 10 | Modal: tinted header band, optional icon, bordered Close, grey footer band with centred buttons, required note top right | All four | Yes (`Modal`, `modalLayout.ts`, `FormRequiredNote`) |
| 11 | Compact ConfirmDialog, No / Yes, `recordName`, tones | All four | Yes, 63 dialogs |
| 12 | Sentence-case questions, no person names | All four | Yes |
| 13 | Detail view labels in bold at the value size | Donor, Parish-Acutis, Congregation | Yes (`Fact`) |
| 14 | US dates `MM/dd/yyyy`, date-time with AM/PM, US typing mask | All four | Yes (`dateFormat.ts`, `DatePicker`, `dateInputMask.ts`); date fields were already `MM/dd/yyyy` |
| 15 | Slim alert with a left accent bar | Event, Parish-Acutis, Congregation | Yes (`Alert`) |
| 16 | KPI card: neutral icon tile, sans figure | Donor, Parish-Acutis, Congregation | Yes (`StatCard`); Diocese's own dashboard pieces (`StatPanel`, workspace) unchanged |
| 17 | Brand-coloured tooltips | Donor, Parish-Acutis, Congregation | Yes (`Tooltip`) |
| 18 | Dropdown option rows (14 px, brand tint) | Event, Parish-Acutis, Congregation | Yes (`componentStyle.ts`) |
| 19 | Upload drop area: round badge, outline Browse | Donor, Parish-Acutis, Congregation | Yes (`FileDropzone`) |
| 20 | Disabled buttons: `pointer-events-none` | Event, Donor, Parish-Acutis, Congregation | Yes (`Button`) |
| 21 | Cancel first in page bars | Parish-Acutis (owner decision 2026-12-04) | Not applied: Diocese keeps Save first (rule F-21). Congregation's comment says Cancel first, but its code does not do it. |
| 22 | Theme tokens and brand colour | each app its own | Diocese tokens kept |

## C. Module-wise summary

| # | Module | Pages / parts | Issue | Improvement | Status |
|---|---|---|---|---|---|
| 1 | All | Header, sidebar, title band, tables, dialogs, alerts, dates | Older look | Shared look (section B) | Done |
| 2 | administration | Support Data, File Library, Banner Images, School Groups, Training, Training Registrations, User Rights | Title Case questions, names in messages | Sentence case, `recordName`, Switch Role → warning | Done |
| 3 | communication | Announcements, Circulars, Data Requests, Events, News, Newsletters, Notifications, Bishop's Message | Same; loose cards on the view pages, Data Requests and Notifications | Dialogs; one page panel on the view, Data Requests, Notifications and Calendar pages; Events Delete last | Done |
| 4 | diocese | Congregations (tabs), Institutes, Institutions, Mission Parishes, Parishes, Vicariates | Same; loose cards on Institution Details, Parish Profile and the import pages | Dialogs (member name left out); panels; the import steps' buttons as the panel footer | Done |
| 5 | directory | Pastors, Religious People, Staff, Staff Import | Person names in delete questions | Names removed; Staff Import in a panel | Done |
| 6 | ministries | Ministries, Programs, Activities, Processes, Meetings, Ministry Group Details | Title Case questions; loose cards | Dialogs; panel on Ministry Group Details | Done |
| 7 | profile | My Profile, Signature, Change Password | Loose primary cards | One panel with secondary cards; dialogs | Done |
| 8 | reports | Custom Reports, Ad Hoc Reports, Congregation, Directory and Pastor Transfer reports | Loose tabs and cards | Panels; dialogs | Done |
| 9 | seminaries | Seminary list | Title Case question, primary tone for activate | Sentence case, `recordName`, activate → success | Done |
| 10 | dashboard | Dashboard | — | Shared `StatCard` look only | Done |
| 11 | authentication, password-reset, auto-login, cfr-launch, placeholder | Sign-in and service pages | — | Only the shared look reaches them; their own sign-in shell was not audited page by page | Not audited |

## D. Modified files

- **Shared files (`src/app`):** 24 changed and 1 new, listed in the change log. They affect every Diocese page.
- **Page and partial files (`src/modules`):** 86 changed (dialogs, panels, the Events action order). They affect only the pages named in section C.
- **No other app changed:** `parish`, `seminary` and the four reference apps were not touched by this work.

## E. Validation

| Validation | Result | Remarks |
|---|---|---|
| Type-check (`tsc -b`) | Pass | `npm run check` in `diocese` |
| ESLint (`--max-warnings 0`) | Pass | No suppressions |
| Production build | Pass | `vite build` |
| Unit / component / integration tests | Not applicable | The frontend has no tests; no backend code changed |
| Browser verification | Not done | The Diocese dev server (5183) runs, but no test sign-in exists. Making one means adding a user to the database, which needs the owner's approval |
| Light / dark theme | Not browser-verified | Only theme tokens are used; no hard-coded colours were added |
| Desktop / tablet / mobile | Not browser-verified | Shared responsive classes come from the reference apps |
| Cross-app regression | Not applicable | No other app's files changed |

## F. Functional impact

None intended, and none introduced:

- **Back end:** no business logic, API call, request, route, permission, validation, state or handler was changed. Values sent to the API stay `yyyy-MM-dd`.
- **Ids:** button and dialog ids are unchanged, except that the wrapper id `sectionDataRequests` was removed. No test refers to it.
- **Button size:** on the import pages, the Back, Next, Save and Cancel buttons now use the standard bar size.
- **Shared components:** only Diocese's own copies changed.

## G. Risks and pending items

- **Browser checks:** every page still needs checking in the browser after a sign-in: light and dark themes, and widths from 320 px to 1920 px.
- **Event and News view pages:** the flyer, gallery and attachment cards draw as flat secondary sections beside boxed secondary cards. They are shared with the form pages, so their own look was not changed.
- **F-15:** Diocese's shared code now differs from `parish`, in the same way as `parish-acutis` and `congregation`.
- **`seminary`:** this app follows `diocese` but was not changed.
- **Architecture notes:** the `.claude/architecture` entries are drafted in the session notes, because edits there are blocked in this session.
- **Not part of this work:** `Source/Frontend/diocese/package-lock.json` was already modified before this work started and was left as it was.

## H. Git status

Branch `dev_event_theme_design`. Nothing is committed or pushed. Modified files are under `Source/Frontend/diocese/src`. New: `src/app/components/ui/modalLayout.ts` and this report. Changed: `Doc/Frontend/UIUX/IMPLEMENTATION-CHANGELOG.md`. No files were deleted.
