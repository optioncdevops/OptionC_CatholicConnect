# Catholic Connect - Frontend

The frontend is one web app per backend API in `Source/Frontend/`. Each is React 19, TypeScript, Vite, Tailwind 4, TanStack Query and Table: the shared app code plus that API's own module.

| App folder | API | Gateway prefix | Dev port |
|---|---|---|---|
| `parish-acutis` | ParishAcutis | `/parish-acutis` | 5181 |
| `event-acutis` | Event (public participant portal: find events, book tickets, my events, notifications; calls the Event API) | `/event` | 5182 |
| `diocese` | Diocese | `/diocese` | 5183 |
| `parish` | Parish (reference app) | `/parish` | 5184 |
| `event` | Event | `/event` | 5185 |
| `donor` | Donor | `/donor` | 5186 |

Commands (from an app folder): `npm install`, `npm run dev` (the app's `.env.development`; with `VITE_DATA_SOURCE=mock` any email and a password of 8+ characters signs in), `npm run check` (typecheck, lint, tests, build; must be clean). The apps call the gateway at `VITE_API_BASE_URL` (default `http://localhost:5080`) unless `VITE_DATA_SOURCE=mock`; the default data source is `api`. Environments (Vite modes): development, staging, pilot (`parish` and `parish-acutis`: `npm run dev:pilot`, `npm run build:pilot`) and live.

A release is the `dist` folder of `npm run build` behind IIS: `public/web.config` makes the browser revalidate `index.html` (a new build shows without Ctrl+F5), cache the hashed `/assets` files for a year and send client-side routes to `index.html`.

The apps share their code by copy: a change to shared code is made in all six (rule F-15 in `.claude/skills/frontend-standards/SKILL.md`). How they are built: `.claude/architecture/Platform/frontend/SKILL.md`; what each API app has: `.claude/architecture/{S}/frontend/SKILL.md`. The port table of the backend is `Doc/Backend/README.md`.

The `web.config` of the Diocese, Parish and Parish Acutis apps also sends security headers (frame blocking, nosniff, referrer policy, HSTS, permissions policy and a Report-Only content policy). The Event, Event Acutis and Donor apps do not have them yet; see `.claude/architecture/Diocese/frontend/SKILL.md`, "Diocese differences".
