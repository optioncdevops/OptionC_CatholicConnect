---
name: parish-acutis-frontend-architecture
description: The Parish Acutis frontend app (Source/Frontend/parish-acutis, dev port 5181) - its own copy of the Catholic Connect React app, trimmed to the Parish Acutis API (gateway prefix /parish-acutis): its feature modules (users, profile, data-acquisition, dioceses, parishes, user-rights), their routes, layout and what is still a placeholder. Read it before building a page, hook or service for Parish Acutis; update it in the same change.
---

# Parish Acutis Service - Frontend

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components) is `.claude/architecture/Platform/frontend/SKILL.md`; the rules (F-1 to F-27: module layout, validators with named limits, shared converters, stable ids, form pages, `location.state` routes, `//#region` blocks, messages from the API) are `.claude/skills/frontend-standards/SKILL.md`; the API it calls is `backend/SKILL.md` next to this file. The migration of the legacy Acutis portal into this app is planned and logged in `.claude/phases/ParishAcutis/` (status board `PHASES.md`); the rework of the modules to the F-16 to F-27 rules is described in `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md`.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/parish-acutis` (one of the six API apps: the shared app code plus this API's own modules) |
| Package | `catholic-connect-parish-acutis-web` |
| Dev server | `http://localhost:5181` (`npm run dev`, strict port) |
| API | `Parish Acutis` through the gateway: `API_PREFIX.parishAcutis = 'parish-acutis'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('parishAcutis', '{Controller}', '{Action}')` -> `/parish-acutis/api/v1/{Controller}/{Action}` |
| Backend | `Source/Backend/src/Services/ParishAcutis`, port of the API host in `backend/SKILL.md` |

## 2. Layout of a feature module (rule F-1)

```
src/modules/{feature}/
  index.ts                  barrel: {feature}Routes + types, services, utils, validators (never pages)
  pages/                    {Feature}ListPage.tsx, {Feature}FormPage.tsx ...   pages/partials/ dialogs and pieces
  types/{Feature}.types.ts  services/{feature}Service.ts   hooks/use{Feature}.ts
  utils/{feature}Utils.ts   validators/{Feature}.validator.ts ({FEATURE}_FIELD_LIMITS, {FEATURE}_FILE_LIMITS, messages, schema)
  routes/index.tsx          lazy routes
```
No module imports another module; generic helpers are shared (`@app/hooks/useObjectUrl`, `@app/hooks/useClearStaleValue`, `@app/utilities/{valueConvert,dateFormat,fileSize,formErrors,multipart,fileDownload}`). Services call the API only (no mock branch, no mock file, no test file in a feature module: owner instruction 2026-11-10). Every control has a stable id (F-20), every page `//#region` blocks, every form Cancel then Save, an invalid submit toasts the field messages, the header is the title and the primary action only.

## 3. What the app contains

| Piece | State |
|---|---|
| `src/app` | the shared code, identical to the other apps (components, config, `httpClient`, `unwrapEnvelope`, stores, hooks, utilities, router); `app/services/authService.ts` (sign-in) and `app/types/session.ts` are the only app files that remain there |
| `modules/authentication` | login page (shared); `appConfig.authApi = 'parishAcutis'`: in `api` mode the sign-in calls `Authentication/SignIn`. The shared layout shows the menu the API sends with the session (the rights of the role in `ParishAcutis.ModuleRight`) |
| `modules/dashboard` | `DashboardPage` with an empty state and a "My Profile" button (`btnMyProfile`) to `/profile` (the account menu of the shared layout has no Profile entry) |
| `modules/placeholder` | `PENDING_PATHS` = `liturgy-calendar` only (the one Acutis menu page not migrated yet), showing `ComingSoonPage` titled with its menu entry; remove the path when its module is built (phase 6) |
| `modules/users` (phase 1) | routes `/user-details` (list), `/add-user-details`, `/edit-user-details` (id in `location.state`; no state redirects to the list). Server-bound list (`tblUsers`: search, sort `name` / `email` / `role` / `status`, paging), Status badge, row menu Edit and Delete with `dlgDeleteUser`, Add User (Read/Write only, `useFeatureAccess('/user-details')`). Form: first / middle / last name, gender, three phones, address, country then state (state required only when the country has states), zip (United States format), e-mail, role (from `GetRoles`), status, password and confirm on create only, photo (1 MB PNG / JPEG preview, Remove Photo). Also owns the country / state lookup service and hooks |
| `modules/data-acquisition` (phase 2) | route `/data-acquisition` (menu feature 8). `DataAcquisitionListPage`: the four nodes as the shared `Tabs` (`tabDioceseRole` ...), a server-bound `DataTable` (`tblSupportData`) with System and In Use badges, a state country filter (`filterCountry`), Edit and Delete by `isSystem` / `inUse`; `pages/partials/SupportDataModal.tsx` is the add / edit dialog (`dlgSupportData`). Name limits 50 (roles) and 60 (country, state) |
| `modules/dioceses` (phase 3) | routes `/diocese-details`, `/add-diocese-details`, `/edit-diocese-details`, `/diocese-users` (id in `location.state`; menu feature 3). List (code, name, dates, mobile, address, e-mail, status; Edit / Users / Delete), form (diocese fields, logo, the administrator section: password and confirm on create, `New Password` on edit), users page (read-only, no password column) |
| `modules/parishes` (phase 4) | routes `/parish-details`, `/add-parish-details`, `/edit-parish-details`, `/parish-users` (id in `location.state`; menu feature 4). List with a diocese filter and the mission-parish count, form (diocese read-only on edit, state saved on update, registration switch, pastor and clergy on add only, logo, administrator section; the State select only for a country that has states), users page |
| `modules/user-rights` (phase 5) | route `/user-rights` (menu feature 7; `userRightRoutes`), one page `UserRightPage` (`useFeatureAccess('/user-rights')`): the filter bar Portal (`ddlPortal`: Acutis 1, Diocese 2; the Parish portal is not offered, Blocked 5.2), Diocese (`ddlDiocese`, Diocese portal only, searchable and bound to the server: debounced prefix search on `GetRightDioceses`, 25 per search, a footer says when more exist) and Role (`ddlRole`, reloaded by portal and diocese, cleared when it is no longer listed); then the whole menu tree as the shared client-mode `DataTable` (`tblUserRights`): Category, Main Menu, Sub-Menu, Access with the radios Read/Write, Read Only, Deny per page (`rdoAccess{featureId}ReadWrite` ...); a section header has no radios, a group row has radios that show the common value of its children and set them all (the legacy parent-to-children copy, a UI helper); the User Rights row of the signed-in user's own role and of role 1 Acutis Admin on the Acutis portal is disabled (the API answers 409 too). Cancel drops the unsaved choices; Save (Read/Write users only) sends only the changed pages in one `SaveRights` call, shows `notify.result` (`Updated Successfully.`), refetches the tree and shows a refusal (409, 422, 400) in `<Form error>`. Rule limits and texts in `UserRight.validator.ts` (1 to 200 rights, no duplicate, a save with no change is refused with its own text). No delete, no unsaved-change guard. The own-role menu is not refetched after a save of the own role (the shared session store has no menu refresh; the menu follows at the next sign-in) |
| `modules/profile` (phase 1) | route `/profile` (not a menu entry): read-only name, e-mail and role from `GetSession` and the Change Password form (`Cancel` and `Change Password`: a domain action; the API refuses a new password equal to the current one with a 422 shown in the form) |
| `modules/components-showcase` | `/components`, the component library demo (shared code; its fictional rows are `mocks/showcase.ts`) |
| Sidebar (`app/components/layout/nav.ts`) | prototype menu: Dashboard, Diocese, Parish, User Details, User Rights, Data Acquisition, Liturgy Calendar, Components (a signed-in user of the API gets the menu of the role instead) |
| `mocks` | only the shared prototype files: `auth.ts` (prototype sign-in), `messages.ts`, `showcase.ts` |

Checked: `npm run check` (typecheck, ESLint with zero warnings, the shared tests, build) passes; the pages have **not** been clicked through in a browser (the owner does that: `.claude/phases/ParishAcutis/phase-*/TEST.md`, the UI cases are `Not Run`). The API side of every phase was checked end to end with `e2e-phase{N}.ps1`.

## 4. When the screen is built

- Create the module as in section 2 (checklist in `frontend-standards` section D): types, validators (limits as named constants), service (`apiPath('parishAcutis', ...)`, `unwrapEnvelope`, an `ApiResult` with the API's `statusMessage`), hooks (query keys object, `select`, mutations), utils, list page, form page, routes, barrel; register `{feature}Routes` in `app/routes/index.tsx`, remove the placeholder path.
- Routes and field names follow the real controller (`backend/SKILL.md` section 4 and the phase `API-CONTRACT.md`), not a guess.

## 5. Run

```powershell
cd Source/Frontend/parish-acutis
npm install
npm run dev      # http://localhost:5181 (set VITE_DATA_SOURCE=api in .env.development.local: the feature services call the API only; run the API with the https profile behind the gateway)
npm run check    # typecheck + lint + tests + build, zero warnings
```

## 6. Open items

- The screens come from the legacy Acutis portal: Dashboard, User Details and profile, Data Acquisition, Diocese and Parish are built (each phase's browser click-through is open); User Rights (5, built; the browser click-through is open) and Liturgy Calendar (6, import in 7) follow; see `Doc/Migration/ParishAcutis/MAPPING.md`.
- The shared `src/app` code is copied into every app: a change to it is made in all of them (rule F-15).
- User Rights: the page is not run against the live API and not clicked through; the first control (the Portal select) has no `autoFocus` because the shared `Select` has no such prop (a change to all six apps); after a save of the signed-in user's own role the session menu is not refetched (needs a shared session action).
- Profile: the shared account menu (`AppLayout`) has no Profile entry, so `/profile` opens from the dashboard button; adding it to the menu is a change to all six apps. The profile page has no photo and no contact panel (the session has neither).
- The legacy input masks (phone, zip), Sign In as the diocese or parish administrator (Deferred, phase 7) and the Excel / PDF grid export are not built; the shared `DataTable` exports the current page as CSV.
- A parish or diocese in a country that has no states: settled in phase 5. The Diocese form already required the State only for a country with `hasStates`; the Parish form now does too (`parishSchema(isCreate, passwordRequired, statesRequired)`, the State select shown only for such a country, the state cleared when the country has none or does not hold it, `stateId` nullable in `Parish` and `ParishInput` and not sent when empty, message "State Is Required For The Selected Country."). Not run against the live API.
- `Avatar` has no `id` prop (the logo and photo previews have no id); `FileUpload` has no `autoFocus`.
- No test files and no mock data in the feature modules (owner instruction 2026-11-10); only the shared components keep tests.

## 7. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../../Platform/frontend/SKILL.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
