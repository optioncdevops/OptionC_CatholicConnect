# Frontend architecture

The architecture of the frontend (six apps, one per API; `event-acutis` is the participant portal of the Event API) is recorded in `.claude/architecture/Platform/frontend/SKILL.md` (how it is built, which app has what) and `.claude/skills/frontend-standards/SKILL.md` (how code must be written). To switch an app from its mock data to the real backend, set `VITE_DATA_SOURCE=api` and `VITE_API_BASE_URL` to the gateway (`http://localhost:5080/{prefix}/api/v1/...`).

## Page width and cards

The app shell gives the page the full width next to the sidebar. Every screen is built from three card levels (`src/app/components/ui/Card.tsx`): `PrimaryCard` for a whole section (a form section, a list, a filter bar), `SecondaryCard` for a group inside it and `TertiaryCard` for one item inside that. `FormSection` and `DataTable` take a `level` so that a table inside a section is drawn as a secondary card. The `/components` page shows the three levels. Rules F-28 and F-29 in `.claude/skills/frontend-standards/SKILL.md`.

## Diocese differences (Unified Directory restyle)

The Diocese app was restyled after the SaaS reference app (buttons, form fields, page title bar, form action bar, data table). The table has a fullscreen toggle, a column menu with switches and Show All, a Refresh button and row actions as icon buttons (more than four go into a "More Actions" menu). A form page ends in a centred action bar that stays at the bottom of the window; a dialog keeps the plain right-aligned Cancel and Save. These shared files differ from the other five apps until the restyle is rolled out; the list of changes and of what was not taken over is in `.claude/architecture/Diocese/frontend/SKILL.md`.
