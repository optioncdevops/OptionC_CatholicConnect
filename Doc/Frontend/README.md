# Catholic Connect - Frontend

The frontend is one web app per backend API in `Source/Frontend/`. Each is React 19, TypeScript, Vite, Tailwind 4, TanStack Query and Table: the shared app code plus that API's own module.

| App folder | API | Gateway prefix | Dev port |
|---|---|---|---|
| `parish-acutis` | ParishAcutis | `/parish-acutis` | 5181 |
| `event-acutis` | Event (public participant portal: find events, book tickets, pay online (MattMoney window), print tickets with QR, my events, notifications; calls the Event API) | `/event` | 5182 |
| `diocese` | Diocese | `/diocese` | 5183 |
| `parish` | Parish (reference app) | `/parish` | 5184 |
| `event` | Event | `/event` | 5185 |
| `donor` | Donor | `/donor` | 5186 |
| `congregation` | Congregation (the Congregation portal for Provincials and Local Superiors: houses, members, formation, assignments, away and abroad, works, parishes, users; menu from the server; since RC10, 2026-11-23, it calls its own Congregation API and its shared code is in rule F-15; from RC6 to RC9 it called the Diocese API, outside F-15) | `/congregation` | 5187 |

Commands (from an app folder): `npm install`, `npm run dev` (the app's `.env.development`), `npm run check` (`tsc -b`, ESLint with zero warnings, `vite build`; must be clean). No app has tests, mocks or a demo page (owner instruction 2026-11-17) and there is no `npm run test`; the apps always call the gateway. The environment variable is `VITE_API_BASE_URL` (`event`, `donor`, `diocese` and `parish` also carry the optional `VITE_CFR_APP_SWITCHER_SCRIPT_URL` and `VITE_CFR_LOGIN_URL` for the CFR App Switcher icon of a session opened from the CFR app hub, route `/sso/authorization`; see `.claude/architecture/Platform/frontend.md`, not verified against a real CFR yet), set in `.env.example`, `.env.development`, `.env.staging`, `.env.pilot` and `.env.live` (one layout in every app: a comment above each variable; `.env.pilot` exists only in `diocese`, `parish` and `parish-acutis`); development is `http://localhost:5080` (the gateway run with `--launch-profile http`), and `.env.staging` and `.env.live` still hold the placeholders `https://staging.example.org` and `https://api.example.org`, to be replaced by the real gateway URLs before a deployment. `.env.local` (git-ignored) overrides a value on one machine. Environments (Vite modes): development, staging, pilot (`diocese`, `parish` and `parish-acutis`: `npm run dev:pilot`, `npm run build:pilot`) and live. Optional Catholic Content daily widget (the Saint of the Day on the Diocese and Parish dashboards, served by Catholic Content, not by our backend): `VITE_CATHOLIC_CONTENT_WIDGET_SCRIPT_URL` and `VITE_CATHOLIC_CONTENT_WIDGET_KEY` (a public key made at Manage > Embeddable Widget in Catholic Content); empty means no widget. `diocese` and `parish` set the Pilot script and key in `.env.development` and `.env.pilot`; Staging and Live are empty until their script and key are supplied; the other apps do not set them. Details and open items: `.claude/architecture/Platform/frontend.md`.

A release is the `dist` folder of `npm run build` behind IIS: `public/web.config` makes the browser revalidate `index.html` (a new build shows without Ctrl+F5), cache the hashed `/assets` files for a year and send client-side routes to `index.html`.

The apps share their code by copy: a change to shared code is made in every app of the F-15 set (all but `event-acutis`; `congregation` joined in RC10; rule F-15 in `.claude/skills/frontend-standards/SKILL.md`). How they are built: `.claude/architecture/Platform/frontend.md`; what each API app has: `.claude/architecture/{S}/frontend.md`. The port table of the backend is `Doc/Backend/README.md`.

The `web.config` of every app also sends security headers (frame blocking, nosniff, referrer policy, HSTS, permissions policy and a Report-Only content policy); see `.claude/architecture/Diocese/frontend.md`, "Diocese differences". The Report-Only content policy allows scripts from the app itself only, so it reports the Catholic Content widget script until the widget hosts are added (open item in `.claude/architecture/Platform/frontend.md`).
