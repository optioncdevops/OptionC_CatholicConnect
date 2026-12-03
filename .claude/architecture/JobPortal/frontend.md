# Job Portal App - Frontend

> **Scope:** The Job Portal frontend app (Source/Frontend/job-portal, dev port 5190) - its own copy of the Catholic Connect React app, wired to the Job Portal API (gateway prefix /job-portal): what it contains, how to run it and its open items. Read it before changing this app; update it in the same change.

The notes of **this one app**. How every app is built (stack, layout, data layer, shared components, rules in force) is `.claude/architecture/Platform/frontend.md`; the coding rules are `.claude/skills/frontend-standards/SKILL.md`; the API side is `backend.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/job-portal` (package `catholic-connect-job-portal-web`), **in the rule F-15 set**: the shared code (`src/app`, `src/designSystem`, tooling) is byte-identical with the reference app `parish`, except the per-app files listed in `../Platform/frontend.md` ("What differs between one API app and another") |
| History | created 2026-12-02 with the JobPortal service, from the shared code of `parish` with its modules stripped (`microservice-scaffold` step 6b) |
| Dev server | `http://localhost:5190` (`npm run dev`, strict port; API port + 100) |
| API | `JobPortal` through the gateway: `API_PREFIX.jobPortal = 'job-portal'` in `src/app/config/apiRoutes.ts` (its only key), `apiPath('jobPortal', '{Controller}', '{Action}')` -> `/job-portal/api/v1/{Controller}/{Action}` |
| `app.config.ts` | `moduleTitle` "Job Portal"; `authApi = null` (no sign-in: the API has no sign-in endpoint and which service issues its tokens is open), `profilePath` and `accountPhoto` null, side menu |
| Environment files | `.env.example`, `.env.development`, `.env.staging`, `.env.pilot`, `.env.live`: `VITE_API_BASE_URL` as in the other apps; `VITE_CFR_APP_SWITCHER_SCRIPT_URL`, `VITE_CFR_LOGIN_URL` and the two Catholic Content widget keys present and blank (no switcher, no widget) |

## 2. What the app contains

Placeholders only; it calls no endpoint yet.

| Module | Routes | Content |
|---|---|---|
| `authentication` | `/login`, `/forgot-password` (public) | `LoginPage` (the shared sign-in form; with `authApi = null` the shared `authService` refuses the attempt with "Sign-in is not available yet" instead of calling an API), `ForgotPasswordPage` (placeholder) |
| `dashboard` | `/` | `DashboardPage`, an empty state |
| `placeholder` | `/jobs` | `ComingSoonPage` ("Coming Soon" with the menu title; `PENDING_PATHS`) |

Menu (`src/app/components/layout/nav.ts`): Dashboard (`/`, section Overview) and Jobs (`/jobs`, section Job Portal).

## 3. Run

```powershell
cd Source/Frontend/job-portal
npm install
npm run dev      # http://localhost:5190 (needs the gateway on 5080 and the Job Portal API on 5090 once it has endpoints)
npm run check    # tsc -b + eslint + vite build, zero warnings (the frontend has no tests, mocks or demo page)
```

## 4. Open items

- Sign-in: which service issues the Job Portal tokens is open (`backend.md` section 8); until then `appConfig.authApi` is null and the sign-in page cannot sign anyone in.
- The pages of the app wait for the owner's features of the Job Portal API.
- Not yet run in a browser.

## 5. Keep this note current

Update it in the same change as the code of this app, **and** `../Platform/api-usage.md` (the `JobPortal` row) and, for a new module, `../Platform/frontend.md` "Layout". A change to the shared code is made in every app of the F-15 set (rule F-15).
