# Frontend architecture

The architecture of the frontend (six apps, one per API; `event-acutis` is the participant portal of the Event API) is recorded in `.claude/architecture/Platform/frontend/SKILL.md` (how it is built, which app has what) and `.claude/skills/frontend-standards/SKILL.md` (how code must be written). Every app calls the real backend through the gateway: set `VITE_API_BASE_URL` (the only environment variable, in the app's `.env.*` files) to the gateway origin (`http://localhost:5080` in development, then `/{prefix}/api/v1/...`); there is no mock data source.

## Page width and cards

The app shell gives the page the full width next to the sidebar. Every screen is built from three card levels (`src/app/components/ui/Card.tsx`): `PrimaryCard` for a whole section (a form section, a list, a filter bar), `SecondaryCard` for a group inside it and `TertiaryCard` for one item inside that. `FormSection` and `DataTable` take a `level` so that a table inside a section is drawn as a secondary card. Rules F-28 and F-29 in `.claude/skills/frontend-standards/SKILL.md`.

## Diocese differences (Unified Directory restyle)

The Diocese app was restyled after the SaaS reference app (buttons, form fields, page title bar, form action bar, data table). The table has a fullscreen toggle, a column menu with switches and Show All, a Refresh button and row actions as icon buttons (more than four go into a "More Actions" menu). A form page ends in a centred action bar that stays at the bottom of the window; a dialog has a centred Save and Cancel (Save on the left). All six apps carry the restyle (rolled out to Parish and Parish Acutis on 2026-11-16 and to Event, Event Acutis and Donor on 2026-11-17, all without the phone and zip masks). Event Acutis, the public portal, keeps its own header layout and draws the same main card around each page. The list of changes and of what was not taken over is in `.claude/architecture/Diocese/frontend/SKILL.md`.
