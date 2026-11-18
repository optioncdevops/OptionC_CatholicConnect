# Frontend architecture

The architecture of the frontend (six apps, one per API; `event-acutis` is the participant portal of the Event API) is recorded in `.claude/architecture/Platform/frontend.md` (how it is built, which app has what) and `.claude/skills/frontend-standards/SKILL.md` (how code must be written). Every app calls the real backend through the gateway: set `VITE_API_BASE_URL` (the only environment variable, in the app's `.env.*` files) to the gateway origin (`http://localhost:5080` in development, then `/{prefix}/api/v1/...`); there is no mock data source.

## Page width and cards

The app shell gives the page the full width next to the sidebar. Every screen is built from three card levels (`src/app/components/ui/Card.tsx`): `PrimaryCard` for a whole section (a form section, a list, a filter bar), `SecondaryCard` for a group inside it and `TertiaryCard` for one item inside that. `FormSection` and `DataTable` take a `level` so that a table inside a section is drawn as a secondary card. Rules F-28 and F-29 in `.claude/skills/frontend-standards/SKILL.md`.

## Diocese differences (Unified Directory restyle)

The Diocese app was restyled after the SaaS reference app (buttons, form fields, page title bar, form action bar, data table). The table has a fullscreen toggle, a column menu with switches and Show All, a Refresh button and row actions as icon buttons (more than four go into a "More Actions" menu). A form page ends in a centred action bar that stays at the bottom of the window; a dialog has a centred Save and Cancel (Save on the left). All six apps carry the restyle (rolled out to Parish and Parish Acutis on 2026-11-16 and to Event, Event Acutis and Donor on 2026-11-17, all without the phone and zip masks). Event Acutis, the public portal, keeps its own header layout and draws the same main card around each page. The list of changes and of what was not taken over is in `.claude/architecture/Diocese/frontend.md`.

## Forms, messages and menu behaviour (2026-11-18)

- A refused submit (client-side validation) shows the error under each invalid field, scrolls to the first one and focuses it; there is no toast for it. Toasts are for the API's answer.
- Every form field keeps one line free for its message, so the fields below do not move when a message appears.
- `TextField` takes `startSymbol` (a currency symbol) and `endSymbol` (`%`, a unit).
- Only one sidebar or top-bar entry is highlighted: the page's own link, a page listed for it in `NAV_ACTIVE_FOR` (`nav.ts` of the app), or the add / edit page of the same feature.
- `useUnsavedChangesGuard(isDirty)` with `UnsavedChangesDialog` asks "Discard Changes?" (Discard / Stay) before a form with unsaved changes is left by Cancel, a link, the back button or closing the tab.
- A table shows its Export (CSV, Print) buttons only when the page passes `exportFileName`.
