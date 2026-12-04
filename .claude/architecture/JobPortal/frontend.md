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
| `app.config.ts` | `moduleTitle` "Job Portal"; `authApi = 'jobPortal'` (since JP0, 2026-12-03: the Job Portal API issues the token, through the CFR launch only; it has no password sign-in and no role switch, so the shared `authService` is never called), `profilePath` and `accountPhoto` null, side menu |
| Environment files | `.env.example`, `.env.development`, `.env.staging`, `.env.pilot`, `.env.live`: `VITE_API_BASE_URL` as in the other apps; `VITE_CFR_APP_SWITCHER_SCRIPT_URL`, `VITE_CFR_LOGIN_URL` and the two Catholic Content widget keys present and blank (no switcher, no widget) |

## 2. What the app contains

JP0 (2026-12-03): the sign-in by CFR launch, Choose Your Account, No Access and a dashboard that shows the account. The job pages come with JP1. All of it is per-app code (`src/modules`, `routes/index.tsx`, `nav.ts`, `app.config.ts`): no shared file of `src/app` was changed (rule F-15).

| Module | Routes | Content |
|---|---|---|
| `sign-in` | public: `/sso/authorization`, `/no-access`, `/login`; signed in (inside the layout): `/choose-account` | `LaunchPage` (reads `?code=`, `POST Authentication/AuthenticateLaunch` with `skipAuthRedirect`, a `Spinner` while it runs, the code sent once even under strict mode; on 200 keeps the CFR widget values (`saveCfrSession`) and the session, then opens `/choose-account` when `requiresChoice`, else `/`; on 403 opens `/no-access` with the API message in the route state; any other refusal shows the API message in an `Alert` with Back To Sign In), `NoAccessPage` (the 403 message unchanged in a warning `Alert`, then Back To CFR when `env.cfrLoginUrl` is set, else Back To Sign In; without route state it opens `/login`), `SignInPage` (no password: "Open Job Portal from the CFR app hub", the one-time Session Expired notice of a 401, Go To CFR when `env.cfrLoginUrl` is set), `ChooseAccountPage` (`GET Authentication/GetAccounts`; one card per account: role label, Diocese / Deanery (vicariate) / Parish / Organization facts, Current Account badge, Use This Account -> `POST Authentication/ChooseAccount`, the new token replaces the stored one, toast "Choose Your Account" + the API message, then `/`). Components passed by the router: `SessionRefresh` (a pathless route around the layout: `GET Authentication/GetSession` once per token, keeps the session user in step; a 401 signs out through `httpClient`, back to CFR or `/login`) and `SwitchAccountButton` (top-bar icon button "Switch Account", `ibtnSwitchAccount`, shown only when `GetAccounts` returns more than one account; opens `/choose-account`). Service `signInService` (`launch`, `getSession`, `getAccounts`, `chooseAccount`), hooks `useSignIn.ts` (keys hold the token), role labels `PORTAL_ROLE_LABELS` (1 Job Seeker, 2 Diocese Poster, 3 Parish Poster, 4 Organization Poster) in `utils/signInUtils.ts`, the launch-code rule in `validators/SignIn.validator.ts` |
| `dashboard` | `/` | `DashboardPage`: `WelcomeBanner` (greeting with the first name) and an `IdentityCard` (role label, name, Diocese / Deanery / Parish / Organization) from its own `dashboardService.account()` (`GET Authentication/GetSession`; a module never imports another module, so it reads the session itself) |
| `placeholder` | none | `ComingSoonPage`; `PENDING_PATHS` is empty since JP0 (the `/jobs` entry was removed with the menu entry) |

**Session storage:** the shared `useSession` store (zustand, persisted in `localStorage` key `cc-session`) keeps the token and a `SessionUser` mapped from the `AccountResult` (`id` = account id, name, e-mail, `role` = portal role label, `roleId` = portal role, diocese and parish ids and names); `roles` and `menu` stay empty (the API sends none, so the account menu has no Switch Role entries and the sidebar is the static `nav.ts`). The vicariate, organization, source kind and adult flag are not in the shared `SessionUser` (rule F-15), so the pages that need them read `GetSession`. The CFR widget values go to `sessionStorage` (`saveCfrSession`), so sign-out and a 401 return to `env.cfrLoginUrl` when it is set.

The old `authentication` module (`/login` with the shared password form, `/forgot-password` placeholder) was removed in JP0: Job Portal has no password.

Menu (`src/app/components/layout/nav.ts`): Dashboard (`/`, section Overview), the same for every portal role while the dashboard is the only page; the menu by portal role starts with the JP1 pages.

## 3. Run

```powershell
cd Source/Frontend/job-portal
npm install
npm run dev      # http://localhost:5190 (needs the gateway on 5080 and the Job Portal API on 5090 once it has endpoints)
npm run check    # tsc -b + eslint + vite build, zero warnings (the frontend has no tests, mocks or demo page)
```

## 4. Open items

- Settled in JP0 (2026-12-03): the Job Portal API issues the token through the CFR launch (`appConfig.authApi = 'jobPortal'`).
- `VITE_CFR_LOGIN_URL` and `VITE_CFR_APP_SWITCHER_SCRIPT_URL` are still blank in every env file of the app: until the CFR team supplies the Job Portal product (JP-Q5), sign-out and a 401 go to `/login` and there is no switch-app icon or Go To CFR button.
- Menu by portal role: no per-role menu yet (dashboard only). The shared `NavItem` has no role filter, so a per-role sidebar needs either a menu sent by the API with the session (the `MenuEntry` route of the other apps) or a shared change; decide with JP1.
- Shared-code drift found 2026-12-03 (not caused by JP0): `src/app/components/ui/Card.tsx` (`highlighted`), `formControls/RadioGroup.tsx` and `formControls/bound.tsx` differ from `parish` (the 2026-12-03 shared changes reached `parish` after `job-portal` was copied); to be synced in a shared change.
- Not yet run in a browser against a real CFR launch.

## 5. Keep this note current

Update it in the same change as the code of this app, **and** `../Platform/api-usage.md` (the `JobPortal` row) and, for a new module, `../Platform/frontend.md` "Layout". A change to the shared code is made in every app of the F-15 set (rule F-15).
