# Frontend architecture

The architecture of the frontend (one app per API: eight app folders since Institutions IN2, 2026-12-02, when `institution` was added (seven since RC10, 2026-11-23); all but `event-acutis`, the participant portal of the Event API, are in the byte-identical set of rule F-15) is recorded in `.claude/architecture/Platform/frontend.md` (how it is built, which app has what) and `.claude/skills/frontend-standards/SKILL.md` (how code must be written). Every app calls the real backend through the gateway: set `VITE_API_BASE_URL` (in the app's `.env.*` files; the optional CFR App Switcher and Catholic Content widget keys are listed in `Doc/Frontend/README.md`) to the gateway origin (`http://localhost:5080` in development, then `/{prefix}/api/v1/...`); there is no mock data source.

## Page width and cards

The app shell gives the page the full width next to the sidebar. Every screen is built from three card levels (`src/app/components/ui/Card.tsx`): `PrimaryCard` for a whole section (a form section, a list, a filter bar), `SecondaryCard` for a group inside it and `TertiaryCard` for one item inside that. `FormSection` and `DataTable` take a `level` so that a table inside a section is drawn as a secondary card. Rules F-28 and F-29 in `.claude/skills/frontend-standards/SKILL.md`.

## Form and table controls (shared, identical in all six apps)

- `DataTable` always shows the row actions (`actionsColumn`) as the first column, left-aligned, after the optional select checkbox.
- A date, time or date-time `TextField` opens the browser's picker when you click anywhere in it; its icon sits at the end of the field.
- `FileUpload` is a compact one-row drop area ("Drag a file here or browse" and a hint). A page can pass the current photo or logo as an `Avatar` in the `preview` prop, shown at the start of the row.
- Address Line 1 and Address Line 2 are two small textareas side by side on one row (`FormAddressLines`, ids such as `txtaAddressLine1` and `txtaAddressLine2`). The form still sends two values, so the API is unchanged.
- `RichTextEditor` has a compact toolbar, a field-like border and a fullsize button (minimum height 150). Rich text fields (a History, the Bishop's Message) use `FormRichTextEditor`; where the saved text is only read, `RichTextView` shows it.

Rules F-4 and F-21 in `.claude/skills/frontend-standards/SKILL.md`; detail in `.claude/architecture/Platform/frontend.md`.

## Diocese differences (Unified Directory restyle)

The Diocese app was restyled after the SaaS reference app (buttons, form fields, page title bar, form action bar, data table). The table has a fullscreen toggle, a column menu with switches and Show All, a Refresh button and row actions as icon buttons (more than four go into a "More Actions" menu). A form page ends in a centred action bar that stays at the bottom of the window; a dialog has a centred Save and Cancel (Save on the left). All six apps carry the restyle (rolled out to Parish and Parish Acutis on 2026-11-16 and to Event, Event Acutis and Donor on 2026-11-17, all without the phone and zip masks). Event Acutis, the public portal, keeps its own header layout and draws the same main card around each page. The list of changes and of what was not taken over is in `.claude/architecture/Diocese/frontend.md`.

## Forms, messages and menu behaviour (2026-11-18)

- A refused submit (client-side validation) shows the error under each invalid field, scrolls to the first one and focuses it; there is no toast for it. Toasts are for the API's answer.
- Every form field keeps one line free for its message, so the fields below do not move when a message appears.
- `TextField` takes `startSymbol` (a currency symbol) and `endSymbol` (`%`, a unit).
- Only one sidebar or top-bar entry is highlighted: the page's own link, a page listed for it in `NAV_ACTIVE_FOR` (`nav.ts` of the app), or the add / edit page of the same feature.
- `useUnsavedChangesGuard(isDirty)` with `UnsavedChangesDialog` asks "Discard Changes?" (Discard / Stay) before a form with unsaved changes is left by Cancel, a link, the back button or closing the tab.
- A table shows its Export (CSV, Print) buttons only when the page passes `exportFileName`.

## UI review fixes of 2026-11-19

`DataTable` has text Export and Print buttons, the props `initiallyHidden` and `actionsPlacement` and hides the page buttons when there is one page; the top bar shows the role once and the organization as plain text; dates can be shown as `18 Nov 2026, 2:05 PM` (`formatDateTimeMedium`). Details: `.claude/architecture/Platform/frontend.md`, section "UI review fixes".

### Second pass (2026-11-19)

Check-In asks the API for the event that is happening now (the Ongoing tab) instead of searching the first 25 events by name, and every event picker says why an event is already selected. The survey list has one row of four tabs (Event Participants, Event Staff, Default Participants, Default Staff). The arch drawing of `PageHeader` sits in the space between the title and the actions, and `IconButton` and the table pagination buttons use the shared `Tooltip` instead of the browser's own `title` text. The shared files are identical in `event`, `diocese`, `donor`, `parish` and `parish-acutis`. The sidebar group name "Data Acquisition" is changed by database script 145, not in the app. No browser was used for these changes.

## Second Event UI review (2026-11-19)

Frontend only. The event form and Event Details no longer have a volunteer part; the event form groups Fund Raising and Sharing in one Options card; the event tab row is two short rows (Setup, Registration, Promotion, Money) that always highlight the open page; the secondary buttons of the Attendees and Badges pages are in a "More" menu; the pickers' remembered-event button is `Continue`; the Events Calendar shows a multi-day event as one bar and opens a quick preview. `MonthCalendar` (shared, five apps, byte-identical) has the optional `span` for the bars. See `.claude/architecture/Event/frontend.md`.

## Event form layout (2026-11-19)

The event form is grouped in cards with one-line descriptions (Basic and Where And Who in two columns, Schedule in three, a Fundraising card); Status, Cover Images and Organizer Logo sit above Save / Cancel; the status card shows the current status and one button per other status. The shared choice group (`CheckboxGroup`, `RadioGroup`) has a 15px legend and 36px inline rows in all six apps. Details: `.claude/architecture/Event/frontend.md` and `Platform/frontend.md`.

## Event QA fixes, part A (2026-12-02)

Dates are shown as `d MMM yyyy` in every app (`formatDate`, `formatDateTime`; the shared `dateFormat.ts`, byte-identical in the F-15 apps). In the Event app the route `events/:id/:tab` redirects to `/<tab>?eventId=<id>`, Registration Setup has one Save and Cancel at the bottom, Edit Event shows the duration and warns above 14 days, an empty table cell shows `-`, and the discount, in-kind and checklist labels changed. The clipped Task Status dropdown is settled by the `minWidth` column option (parts H, I and J, below). Script 671 (former 643) (Event registration capacity checks) is written, not applied. See `.claude/architecture/Event/frontend.md`.

## Event QA fixes, parts F and G (2026-12-02)

`KpiCard` takes an optional `description` shown as a hover title (event, donor, diocese, parish and seminary copies; the event and donor copies match each other, as do the other three). The Event dashboard KPI cards and Action Center rows carry definitions. Chart axis labels wrap onto two lines and calendar events draw their names along the span bar (event only). The Events list shows View, Public Preview and Edit as icons and the rest in the row menu; the Surveys list hides Audience and Questions at first. Greeting text loses a leading "Headline :" or "Message :" label (`stripGreetingLabel`). Print Badges stays disabled until 1 to 200 people are selected. Countries, States and support-data lists have export icons (current page rows only). Open: duplicate event with description and name defaults (D06); calendar name overlay width needs a visual check (D18).

## Event QA fixes, parts H, I and J (2026-12-02)

Edit Event shows a Meeting Link for an Online event and hides Location; Event Details shows the link. The Users list shows the organization name. A checklist task has one Assigned To select (a contact `Name (Contact)` or a staff user `Name (User)`, control id `ddlTaskAssignee`). Contact Categories is a new master page at `/contact-categories`. `DataTable` gets an optional column `meta.minWidth` (`sm` 8rem, `md` 10rem, `lg` 14rem) for columns that hold a control, used for the checklist Task Status column (congregation, diocese, event, parish, parish-acutis and seminary; donor already had it; the copies are not all byte-identical). Scripts 671 (former 649), 650 and 651 are written, not applied. See `.claude/architecture/Event/frontend.md`.
