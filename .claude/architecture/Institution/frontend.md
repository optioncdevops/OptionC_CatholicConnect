# Institution Service - Frontend

> **Scope:** The Institution frontend app (Source/Frontend/institution, dev port 5191) - its own copy of the Catholic Connect React app, wired to the Institution API (gateway prefix /institution): what it contains, how it is run and what is still open. Read it before building a page, hook or service for the Institution portal; update it in the same change.

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-30) is `.claude/architecture/Platform/frontend.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it calls is `backend.md` and `endpoints.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/institution` (one of the API apps: the shared app code plus this API's own modules) |
| Package | `catholic-connect-institution-web` |
| Dev server | `http://localhost:5191` (`npm run dev`, strict port; API port 5091 + 100; was 5189 before the renumbering of 2026-12-08, Seminary now has 5189). **Settled 5189 (2026-12-02, superseded by 5191 on 2026-12-08):** the design (`Doc/Migration/Institution/README.md` section 7) said 5188, which would break the API + 100 rule (5188 is the Report API's port + 100, and Report has no app); decision D14 of IN2 |
| Tab title | "Institution Portal" (`index.html`) |
| API | `Institution` through the gateway: `API_PREFIX.institution = 'institution'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('institution', '{Controller}', '{Action}')` -> `/institution/api/v1/{Controller}/{Action}` |
| Sign-in | `app.config.ts` `authApi: 'institution'` (the shared `authService` calls `Authentication/SignIn`), `profilePath: '/profile'`, `accountPhoto: null` (initials), `navLayout: 'side'`, `moduleTitle: 'Institution'`, `pagePreview: null` |
| Backend | `Source/Backend/src/Services/Institution`, port 5091 |
| History | created 2026-12-02 in Institutions IN2 (item IN2-10); the per-app files and the portal pattern from `congregation`, the shared files from the reference `parish`, `package.json` / `package-lock.json` from `diocese` (= `parish` without the DevExpress packages) with the app name |

## 2. What the app contains

**In `pages.md` next to this file: the modules, pages, routes and the API calls of each. Open it when you add or change a page, a route or a service call; a change of that kind is made there.**

## 3. Rules this app follows

- **Rule F-15 from the start:** the shared code (`src/app`, `src/designSystem`, tooling; 208 files) is byte-identical with the reference app `parish` (checked with `cmp` on 2026-12-02), except the per-app files `index.html`, `package.json` / `package-lock.json` (name), `vite.config.ts` (port 5189), `src/app/config/{apiRoutes,app.config}.ts`, `src/app/components/layout/nav.ts` (only `NAV_ITEMS` (Dashboard), `PORTAL_PATHS` and `NAV_ACTIVE_FOR`, which since IN3 keeps Staff highlighted on `/staff-details` and `/import-staff`) and `src/app/routes/index.tsx`. A shared change is made in every app of the F-15 set in the same change. The shared files were copied from `parish`, not from `congregation`, because the `congregation` copy has drifted from `parish` (a pre-existing F-15 gap: `../Platform/frontend.md`, Open items).
- **The menu comes from the server**, like `parish` and `congregation`: the sign-in, `SelectInstitution` and `Authentication/GetSession` answers carry `menu` (`Institution.ModuleFeature` with the role's right and the Admin's grants), grouped by the shared `buildNav`, which drops a header with no visible child (the Staff role's "Institution" header). `NAV_ITEMS` (Dashboard only) is the fallback when no session menu is stored. The menu icons are names the shared `navIcons.ts` knows (script 817: `Briefcase` for Job Roles, `Settings` for Change Password).
- **Choose Your Institution (IN19):** an account with more than one institution gets the choice token and the list from `SignIn`; the choice token travels in `location.state` to `/choose-institution` and is sent only to `SelectInstitution` (as its bearer), never stored as a session. The header shows `user.dioceseName` (= the institution name, sent by the API for the shared header); there is no institution switcher (change by signing out and in, or from CFR).
- The invitation mail and Forgot Password use the same page, `/set-password?token=` (the API's `InstitutionPortal:SetPasswordUrl`).
- A toast is titled with the page title and shows the API's message unchanged (F-11); labels Title Case (F-12); the shared loaders (F-13).
- `.env.*` follow the layout of `congregation` (`.env.example`, `.env.development`, `.env.staging`, `.env.pilot`, `.env.live`, with the `dev:pilot` / `build:pilot` scripts) and set only `VITE_API_BASE_URL`: not the `VITE_CFR_*` keys and not the `VITE_CATHOLIC_CONTENT_WIDGET_*` keys, so neither the CFR App Switcher nor the Catholic Content widget renders.

## 4. Run

```powershell
cd Source/Frontend/institution
npm install
npm run dev         # http://localhost:5191 (run the Institution API :5091 and the gateway :5080)
npm run dev:pilot   # the pilot environment (`.env.pilot`); `npm run build:pilot` builds it
npm run check       # tsc -b + eslint + vite build, zero warnings (the frontend has no tests); passes 2026-12-02
```

## 5. Open items

- **Not clicked through in a browser and not run against the API:** the scripts 815 to 830 and 837 to 847 are not applied, so no account can sign in yet (`database.md`). `npm run check` passes (2026-12-04, after IN5).
- Every menu entry 1 to 8 has its page since IN5 (2026-12-04: Compliance Renewals; IN3 built Institution Profile, Staff, Documents, Job Roles); `PENDING_PATHS` is empty (`pages.md`).
- The dashboard formats its counts with `intToText` (whole numbers), like the Compliance Renewals page; settled 2026-12-07 (it used the money formatter `formatAmount` before).
- Features 11 Safe Environment and 12 Licences And Certifications have no route: they show as Staff Details tabs only, never in the sidebar (`buildNav` skips them), and are granted on the Access tab.
- Compliance Renewals (feature 6) shows the Safe Environment and credential items regardless of 11 and 12 (owner to confirm, `backend.md` section 8).
- The CFR launch route `/sso/authorization` cannot work until the CFR side supplies the Institution product (IN13).
- The owner portals (`diocese`, `parish`, `congregation`) have no Revoke Access / Replace Admin action on the Administrators tab yet; the API actions exist (`backend.md` section 3).

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../Platform/api-usage.md` (the row of this app), `../Platform/frontend.md` (the app row) and, for a change to the shared code, the same change in every other app of the F-15 set and its note.
