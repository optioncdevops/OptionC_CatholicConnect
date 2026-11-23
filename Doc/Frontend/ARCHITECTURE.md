# Frontend architecture

The architecture of the frontend (one app per API: seven app folders since RC10, 2026-11-23; all but `event-acutis`, the participant portal of the Event API, are in the byte-identical set of rule F-15) is recorded in `.claude/architecture/Platform/frontend.md` (how it is built, which app has what) and `.claude/skills/frontend-standards/SKILL.md` (how code must be written). Every app calls the real backend through the gateway: set `VITE_API_BASE_URL` (the only environment variable, in the app's `.env.*` files) to the gateway origin (`http://localhost:5080` in development, then `/{prefix}/api/v1/...`); there is no mock data source.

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
