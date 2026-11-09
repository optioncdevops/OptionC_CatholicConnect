---
name: parish-acutis-frontend-architecture
description: The Parish Acutis frontend app (Source/Frontend/parish-acutis, dev port 5181) - its own copy of the Catholic Connect React app, trimmed to the Parish Acutis API (gateway prefix /parish-acutis): what it contains, how it is run and what is still a placeholder. Read it before building a page, hook or service for Parish Acutis; update it in the same change.
---

# Parish Acutis Service - Frontend

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-15) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it will call is `backend/SKILL.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/parish-acutis` (one of the six API apps: the shared app code plus this API's own module) |
| Package | `catholic-connect-parish-acutis-web` |
| Dev server | `http://localhost:5181` (`npm run dev`, strict port) |
| API | `Parish Acutis` through the gateway: `API_PREFIX.parishAcutis = 'parish-acutis'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('parishAcutis', '{Controller}', '{Action}')` -> `/parish-acutis/api/v1/{Controller}/{Action}` |
| Backend | `Source/Backend/src/Services/ParishAcutis`, port of the API host in `backend/SKILL.md` |

## 2. What the app contains

| Piece | State |
|---|---|
| `src/app` | the shared code, identical to the other apps (components, config, `httpClient`, `unwrapEnvelope`, stores, hooks, utilities, router) |
| `modules/authentication` | login page (shared); `appConfig.authApi` is null, so only the prototype (mock mode) can sign in until this API issues tokens. The shared layout shows the menu an API sends with the session, else the static `nav.ts` |
| `modules/dashboard` | `DashboardPage` with an empty state: no figures until the API has endpoints |
| `modules/placeholder` | one route `/parish-acutis` with `ComingSoonPage` (title `appConfig.moduleTitle` = "Parish Acutis"); replace it with the real module |
| `modules/components-showcase` | `/components`, the component library demo (fictional rows from `mocks/showcase.ts`, no API) |
| Sidebar (`app/components/layout/nav.ts`) | Dashboard, Parish Acutis, Components |
| `app/services` | only `authService.ts`; **no service for this API yet** |
| `mocks` | `messages.ts` (the backend's own texts, so a mock answers like the API, F-11), `auth.ts` (prototype sign-in), `showcase.ts` (demo rows); `app/types` holds the shared `session.ts` |

No page, hook or service calls the Parish Acutis API yet.

## 3. When the screen is built

- Replace `modules/placeholder` with a module `src/modules/{feature}/` (`routes.tsx`, `pages/`, `components/`, `hooks/`, `schema.ts`), lazy routes, pages made of shared components only; add its sidebar entry in `nav.ts` and its routes in `app/routes/index.tsx`.
- Add `app/services/{feature}Service.ts` that calls `httpClient` through `apiPath('parishAcutis', ...)`, unwraps `ResultArgs`, returns the API's `statusMessage` with the data for the toast (F-11), with the mock branch (`env.useMockApi`, F-9); lists are bound on the server (`PageQuery` / `PagedResult<T>`, F-14).
- Routes and field names follow the real controller (`backend/SKILL.md` section 4), not a guess.

## 4. Run

```powershell
cd Source/Frontend/parish-acutis
npm install
npm run dev      # http://localhost:5181 (mock data; any email and a password of 8+ characters)
npm run check    # typecheck + lint + tests + build, zero warnings
```

## 5. Open items

- No screen is specified for this service yet.
- The shared `src/app` code is copied into every app: a change to it must be made in all of them (rule F-15).
- Every message shown comes from the API (rule F-11): when a service exists it returns `ApiResult` (`data`, `statusCode`, `statusMessage`) and the page calls `notify.result(pageTitle, result)` / `notify.failure(pageTitle, error)`.

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../../Platform/frontend/SKILL.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
