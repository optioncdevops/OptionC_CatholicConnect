# Seminary App - Frontend

> **Scope:** The Seminary frontend app (Source/Frontend/seminary, dev port 5189) - the Seminary Portal, its own copy of the Catholic Connect React app for the Seminary API (gateway prefix /seminary). Its services call the Seminary API through `httpClient`: what it contains, how it is run and what is still open. Read it before changing this app; update it in the same change.

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-30) is `.claude/architecture/Platform/frontend.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it is to call is `backend.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/seminary` (copied from `diocese`; **outside rule F-15**: its shared code is not part of the byte-identical set) |
| Package | `catholic-connect-seminary-web`; tab title "Seminary Portal - Catholic Connect" |
| Dev server | `http://localhost:5189` (`npm run dev`, strict port; API port 5089 + 100. It was 5188, which is kept for the planned `institution` app) |
| API | `Seminary` through the gateway: `API_PREFIX.seminary = 'seminary'` in `src/app/config/apiRoutes.ts` (its only key), `apiPath('seminary', '{Controller}', '{Action}')` -> `/seminary/api/v1/{Controller}/{Action}` |
| Sign-in | `app.config.ts` `authApi: 'seminary'`, `profilePath: null`, `navLayout: 'side'`; sign-in calls `Authentication/SignIn`, `GetMySeminaries` and `ChooseSeminary`; no Forgot Password, "View As" switch or notification bell (section 5), `moduleTitle: 'Seminary'` |
| Backend | `Source/Backend/src/Services/Seminary`, port 5089 (101 endpoints: the Dashboard, the sign-in, the Administration pages, Admissions, Seminarians, Formation, Evaluations, Academics, Internships and Milestones, `endpoints.md`) |
| Design source | `Seminary Docs/Seminary_Portal_Requirements_Updated.docx` v3.1: four roles (Admin, Formator, Faculty, Seminarian), four PPF stages |

## 2. What the app contains

Modules in `src/modules`: `sign-in`, `portal-shell`, `seminary-profile`, `staff-rights` (Administration > Staff Rights: the User Rights matrix only), `settings`, `user-details` (menu User Details `/user-details`, feature 3: tabs Staff and Seminarians, `?tab=staff|seminarians`; the Staff tab, with Add / Edit / End Access, shows only when the menu also holds `/staff-rights`, feature 12, which the API checks on every `Staff/*` call; `/seminarians` redirects to the Seminarians tab; `/seminarian-profile` stays; `NAV_ACTIVE_FOR` `/user-details`: `/seminarians`, `/seminarian-profile`; needs script 642), `admissions`, `formation`, `evaluations`, `academics`, `internships` and `milestones`. Each feature module calls its Seminary API controller (`SeminaryProfile`, `Staff`, `Settings`, `Seminarian`, `Application`, `Formation`, `Evaluation`, `Academics`, `Internship`, `Milestone`; `endpoints.md`). Their pages and routes are not yet catalogued here; add a `pages.md` next to this file when they are.

`dashboard` (2026-12-02, menu Dashboard, index route; removed from `PENDING_PAGES`): `DashboardPage` reads `GetDashboard` once (`useDashboard`), StatCard tiles, `BarChartCard` Seminarians By Stage and Applications Received By Month, `DonutChartCard` Admission Decisions (shared charts of `src/app/components/charts`), My Tasks (links to the list pages), Staff (DataTable client mode, read only, View All to Staff Rights), Recent Activity. A section is shown only when `featureAccess(menu, route)` grants its page.

Seminary Profile (2026-12-02, owner decision): no Established On field (the stored value is sent back unchanged); a read-only **Created On** (`txtCreatedOn`, `formatDate(createdOn)`, `SeminaryProfileResult.CreatedOn`, script 639) is shown in the Seminary section. 2026-12-02 (owner request): the Address section gains an editable **Zip Code** (`inputFormat="zip"`, 5 digits or ZIP+4 when the country is the United States, id 1) and the Contact section an optional **Fax** next to Phone (`inputFormat="phone"`); Phone and Fax need at least 10 digits when given, the e-mail follows the e-mail pattern; `SeminaryProfileDTOValidator` mirrors them (`SeminaryMessages.ProfilePhoneInvalid`, `ProfileFaxInvalid`, `ZipInvalidUnitedStates`, `ProfileEmailInvalid`); Fax needs script 640.

Menu routes with no API yet (`/`, `/reports`, `/audit-log`, `/my-home`, `/my-formation`, `/my-evaluations`, `/my-academics`) show "Not Available Yet" through `portal-shell` (`PENDING_PAGES` in `utils/portalShellUtils.ts`) until their API is built.

UI with no endpoint is not shown (section 5): the Settings tabs Evaluation Form Template and Internship Sites; the seminarian profile tabs Evaluations, Academics, Internships and Milestones; the internship Send Link and Attach File actions; the tab counts; the faculty comments on evaluations.

## 3. Shared code and ownership

- The app carries no mock data, like every app (owner instruction 2026-11-17); the sign-in page lists no test accounts.
- The shared `src/app` is a copy of `diocese` with the per-app files `apiRoutes.ts`, `app.config.ts`, `nav.ts` and `routes/index.tsx` of its own.
- A seminary and its first Administrator are not created in this app: the owner adds them on Seminaries > Add Seminary (`/seminaries`, `/add-seminary`) in the `diocese` and `congregation` apps (owner decision 2026-11-30; `../Diocese/pages.md`, `../Congregation/pages.md`, `backend.md` section 3), and the Acutis Administrator in the `parish-acutis` app (owner decision 2026-12-01; `../ParishAcutis/pages.md`).

## 4. Run

```powershell
cd Source/Frontend/seminary
npm install
npm run dev      # http://localhost:5189 (needs the gateway and the Seminary API)
npm run check    # tsc -b + eslint + vite build, zero warnings
```

## 5. Open items

- Build the API, then the pages, for the routes in `PENDING_PAGES` (Dashboard, Reports, Audit Log, the seminarian's My Home, My Formation, My Evaluations, My Academics) and for the UI not shown in section 2 (evaluation form template, internship sites, internship link and attachment, tab counts, faculty comments); a profile page (`profilePath`), Forgot Password, notifications and the "View As" switch also wait for their API.
- Whether the app then joins the rule F-15 set. Its shared code already differs from `diocese` (checked 2026-11-30: `formControls/FieldShell.tsx`, `layout/filterBarFit.ts`, `layout/navTree.ts`, `layout/primitives.tsx`, `ui/index.ts`; `ui/InfoTip.tsx` is only in `diocese`).

## 6. Keep this note current

Update it in the same change as the code of this app, **and** `../Platform/api-usage.md` (the row of `Seminary`) and `../Platform/frontend.md` ("One app per API").
