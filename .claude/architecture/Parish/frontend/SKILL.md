---
name: parish-frontend-architecture
description: The Parish frontend app (Source/Frontend/parish, dev port 5184) - its own copy of the Catholic Connect React app, trimmed to the Parish API (gateway prefix /parish): the parishes module, parishService with mock data, routes and what is only a proposal. Read it before changing the parish pages or when the Parish controller is built; update it in the same change.
---

# Parish Service - Frontend

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-15) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API is `backend/SKILL.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/parish` (one of the six API apps: the shared app code plus this API's own module) |
| Package | `catholic-connect-parish-web` |
| Dev server | `http://localhost:5184` (`npm run dev`, strict port) |
| API | `Parish` through the gateway: `API_PREFIX.parish = 'parish'` in `src/app/config/apiRoutes.ts` (the only key this app has) |
| Backend | `Source/Backend/src/Services/Parish` |

## 2. What the app contains (`Source/Frontend/parish/src`)

| Piece | File |
|---|---|
| Module | `modules/parishes/` (`routes.tsx`, `schema.ts`, `components/`, `hooks/useParishes.ts`) |
| Pages | `ParishListPage` (`/parishes`), `ParishFormPage` (`/parishes/new`, `/parishes/:id/edit`), `ParishDetailPage` (`/parishes/:id`) |
| Dashboard | `modules/dashboard`: parishes and parishioners cards and the three charts, fed by `useParishSummary` (no donations or events cards: those belong to the Donor and Event APIs) |
| Service | `app/services/parishService.ts` -> `apiPath('parish', 'Parish', action)` -> `/parish/api/v1/Parish/{action}`; every method returns an `ApiResult` (data + the API's `statusCode` and `statusMessage`); `options()` serves the form's reference lists (dioceses, languages, services) |
| Types | `app/types/parish.ts` (`Parish`, `ParishInput`, `ParishSummary`, `ParishOptions`) |
| Mock data | `mocks/parishes.ts` (answers in the envelope shape), `mocks/messages.ts` (the backend's texts: "Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", "No Record Found."), `mocks/auth.ts`, `mocks/showcase.ts`; used when `VITE_DATA_SOURCE=mock` (`env.useMockApi`), the only mock/API branch |
| Sidebar | Dashboard, Parishes, Components |
| Also | `modules/authentication` (login), `modules/components-showcase` (`/components`, fictional rows from `mocks/showcase.ts`) |

## 3. The service is a proposal

`parishService` calls `GetAll`, `GetById/{id}`, `Create`, `Update/{id}`, `Delete/{id}`, `GetSummary` and `GetOptions`. **The Parish controller does not exist yet**, so none of these is real. They also conflict with the backend standard: actions are named by `ApiActionName` constants and parameters that are not complex types bind from the **query string** (there are no `{id}` route segments, `backend-api-standards` URL-shape rule). Align the service with the real controller when it is built, and record the real routes in `backend/SKILL.md` section 4.

## 4. Rules already met (checked 2026-11-06)

- **F-11:** the service returns the API's message with the data; the pages show it unchanged (`notify.result(pageTitle, result)`, `notify.failure(pageTitle, error)`, `<Form errorTitle>`, `Alert` titled with the page title); no page writes a message or a fallback sentence.
- **F-14:** the list is bound on the server (`DataTable` `server` prop, `PageQuery`, `keepPreviousData`, debounced search); the form takes its reference lists from `parishService.options()`, not from a mock import.
- The real routes still have to replace the proposal (section 3) when the Parish controller exists.

## 5. Run

```powershell
cd Source/Frontend/parish
npm install
npm run dev      # http://localhost:5184 (mock data; any email and a password of 8+ characters)
npm run check    # typecheck + lint + tests + build, zero warnings
```

## 6. Open items

- Real Parish endpoints and token issuing for parish users (only the Diocese API issues tokens today; `appConfig.authApi` is null here, so only mock mode can sign in).
- The shared `src/app` code is copied into every app: a change to it must be made in all of them (rule F-15).

## 7. Keep this note current

Update it in the same change as the frontend code of this app: a page, route, service call, type or a settled or new open item. **Also update the Platform note**: `../../Platform/frontend/SKILL.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
