---
name: diocese-frontend-architecture
description: The Diocese frontend app (Source/Frontend/diocese, dev port 5183) - its own copy of the Catholic Connect React app, trimmed to the Diocese API (gateway prefix /diocese): what it contains, how it is run and what is still a placeholder. Read it before building a page, hook or service for Diocese; update it in the same change.
---

# Diocese Service - Frontend

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-15) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it will call is `backend/SKILL.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/diocese` (one of the six API apps: the shared app code plus this API's own module) |
| Package | `catholic-connect-diocese-web` |
| Dev server | `http://localhost:5183` (`npm run dev`, strict port) |
| API | `Diocese` through the gateway: `API_PREFIX.diocese = 'diocese'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('diocese', '{Controller}', '{Action}')` -> `/diocese/api/v1/{Controller}/{Action}` |
| Backend | `Source/Backend/src/Services/Diocese`, port of the API host in `backend/SKILL.md` |

## 2. What the app contains

| Piece | State |
|---|---|
| `src/app` | the shared code, identical to the other apps (components, config, `httpClient`, `unwrapEnvelope`, stores, hooks, utilities, router); `app.config.ts` sets `authApi: 'diocese'`, so the sign-in calls `Authentication/SignIn` of the Diocese API when `VITE_DATA_SOURCE=api` |
| `modules/authentication` | login page (shared); in API mode it stores the token, the user, the roles and the menu of the role |
| `modules/auto-login` (audit round 2) | public route `/auto-login?transferId=...` (`autoLoginRoutes`, registered in `app/routes/index.tsx` outside the signed-in layout): the landing page of "sign in as" from the Acutis portal. `AutoLoginPage` reads the single-use transfer id once from the address (memory only), removes it from the address bar and the history (replace navigation), calls `POST Authentication/ConsumeLoginTransfer { transferId }` (anonymous, `skipAuthRedirect`) once even under React strict mode, stores the answer exactly as the sign-in page does (`toLoginResult` of `authService`, `useSession().login`), shows the shared `PageSpinner` while working and opens the dashboard; a missing id or a refused or expired transfer shows an `Alert` with the API text and a link to the sign-in page. Built to the contract; not run against the live API. |
| `modules/dashboard` | `DashboardPage` with an empty state (the dashboard is phase 6) |
| `modules/diocese` | `/diocese` Diocese Details: edit-only form of the user's own diocese (Basic Information, Address Details with the state list filtered by the country, History and Notes tabs); Save shown only with Read/Write; hooks `useDiocese.ts`, `schema.ts` (+ test) |
| `modules/vicariates` | `/vicariates` Vicariate Details list (server paging, sort, search; Edit / Delete and Add only with Read/Write), `/vicariates/new` and `/vicariates/:id/edit` (the Id field is hidden when the diocese generates ids, read-only on edit; the edit page lists the vicariate's parishes, bound on the server, through `parishes/components/VicariateParishGrid`); hooks `useVicariates.ts`, `schema.ts` (+ test) |
| `modules/parishes` | `/parishes` Parish Details list (server paging, sort, search; View for every reader, Edit / Delete and Add only with Read/Write), `/parishes/:id` Parish Profile (details, pastor and clergy, administrator login without a password, address, history, mission parishes; one call), `/parishes/new` and `/parishes/:id/edit` (Basic Information with the pastor and associate / assistant pastors on an add only, Contact Details with the state list filtered by the country, User Account of the parish administrator: password required on an add, optional on an edit, never shown; History / Landmark / Notes tabs; the edit page lists the mission parishes and opens Add Mission Parish with the parish chosen). Save and Cancel return to the page that opened the form (the vicariate edit page or the list). Hooks `useParishes.ts`, `usePlaceOptions.ts` (option lists and the state-of-country rule, also used by mission parishes), components `MissionParishGrid`, `VicariateParishGrid`, `schema.ts` (+ test; the place rules shared with mission parishes) |
| `modules/mission-parishes` | `/mission-parishes` Mission Parish Details list (server paging, sort, search, Parish filter applied at once), `/mission-parishes/new` and `/mission-parishes/:id/edit` (choosing a parish no longer overwrites the address); hooks `useMissionParishes.ts`, `schema.ts` |
| `modules/religious-people` | `/religious-men`, `/religious-women`, `/seminarians` (features 15, 16, 43) with `/add-religious-man`, `/edit-religious-man` and the same for `woman` and `seminarian` (the id in `location.state`): **the same module as in the `parish` app** (built to the F-1 layout: types, validators, service, hooks, utils, pages and partials, routes, barrel), only `utils/religiousPortal.ts` differs (`diocese` API; the Name Of Parish select shown, required for religious men and women, the mission parishes filtered by it); list, form with addresses, sacraments, education and formation grids in dialogs, notes, sign-in, and the photo card on an edit. Calls `ReligiousMen` / `ReligiousWomen` / `Seminarians` `GetPeople`, `GetPerson`, `GetPersonOptions`, `GetPhoto`, `SavePerson`, `UpdatePerson`, `UploadPhoto`, `RemovePhoto`, `DeletePerson` |
| `modules/placeholder` | "Coming Soon" (titled with the menu entry) for every menu route of the later phases (`PENDING_PATHS`, 26 paths); remove a path when its module is built |
| `modules/components-showcase` | `/components`, the component library demo |
| Sidebar | the menu of the role sent by the API (`Diocese.ModuleFeature`, grouped by the shared `buildNav`); in prototype mode the static `nav.ts` (Dashboard, Diocese, Vicariate, Parish, Mission Parish, Components) |
| `app/services` | `authService.ts` (shared), `dioceseService.ts` (`Diocese/GetDiocese`, `GetDioceseOptions`, `UpdateDiocese`), `vicariateService.ts` (`Vicariate/GetVicariates`, `GetVicariate`, `GetVicariateOptions`, `SaveVicariate`, `UpdateVicariate`, `DeleteVicariate`) + test, `parishService.ts` (`Parish/GetParishes`, `GetParish`, `GetParishOptions`, `SaveParish`, `UpdateParish`, `DeleteParish`), `missionParishService.ts` (`MissionParish/GetMissionParishes`, `GetMissionParish`, `GetMissionParishOptions`, `SaveMissionParish`, `UpdateMissionParish`, `DeleteMissionParish`), both covered by `parishService.test.ts` |
| `app/types` | `session.ts` (shared), `diocese.ts`, `vicariate.ts`, `parish.ts`, `missionParish.ts` |
| `mocks` | `messages.ts`, `auth.ts`, `showcase.ts` (shared), `diocese.ts` (exports the fictional countries and states), `vicariates.ts` (refuses to delete a vicariate that parishes use), `parishes.ts` (parishes and mission parishes in one store, as `dbo.Parish`; never stores a password) (fictional rows, the API's texts) |

## 3. Rules this app follows

- A page shows controls by the right of the role (`useFeatureAccess(route)`), but the API checks every right again; a toast is titled with the page title and shows the API's message unchanged.
- Routes and field names follow the real controllers (`backend/SKILL.md` section 4); ids travel in the query string.
- Lists are bound on the server (`PageQuery` / `PagedResult<T>`, F-14).

## 4. Run

```powershell
cd Source/Frontend/diocese
npm install
npm run dev      # http://localhost:5183 (mock data; any email and a password of 8+ characters)
npm run check    # typecheck + lint + tests + build, zero warnings
```

## 5. Open items

- The screens still to migrate are "Coming Soon" pages (`Doc/Migration/DiocesePortal/MAPPING.md`); of phase 2, General Settings and the vicariate and parish imports remain.
- The older modules of this app keep their services and types in `app/services` and `app/types` (before rule F-1); `modules/religious-people` follows F-1. Moving the older modules is open.
- The owner's browser click-through of Religious Men, Religious Women and Seminarians is open.
- The legacy Parish Profile count tiles (institutes, families, members, councils, groups, communities), its pastor history and banner come with the modules that own that data; the parish and mission parish logo uploads come with General Settings (files under `Doc_BasePath`).
- The legacy rich-text editor of the notes fields is a plain text area until the design system has a rich-text component.
- The diocese, parish and mission parish logo uploads come with the General Settings screen (phase 2).

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../../Platform/frontend/SKILL.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
