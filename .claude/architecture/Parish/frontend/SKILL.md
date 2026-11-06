---
name: parish-frontend-architecture
description: How the Catholic Connect frontend uses the Parish API (gateway prefix /parish) - the parishes module, parishService with mock data, routes and what is only a proposal. Read it before changing the parish pages or when the Parish controller is built; update it in the same change.
---

# Parish Service - Frontend

The notes of **this one service**. How the app is built (stack, layout, data layer, components, rules F-1 to F-14) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API is `backend/SKILL.md` next to this file.

## 1. What exists (`Source/Frontend/catholicconnect/src`)

| Piece | File |
|---|---|
| Module | `modules/parishes/` (`routes.tsx`, `schema.ts`, `components/`, `hooks/useParishes.ts`) |
| Pages | `ParishListPage` (`/parishes`), `ParishFormPage` (`/parishes/new`, `/parishes/:id/edit`), `ParishDetailPage` (`/parishes/:id`) |
| Service | `app/services/parishService.ts` -> `apiPath('parish', 'Parish', action)` -> `/parish/api/v1/Parish/{action}` |
| Types | `app/types/parish.ts` (`Parish`, `ParishInput`, `ParishSummary`) |
| Mock data | `mocks/parishes.ts`, used when `VITE_DATA_SOURCE=mock` (`env.useMockApi`); the only mock/API branch, delete `src/mocks` to retire it |

## 2. The service is a proposal

`parishService` calls `GetAll`, `GetById/{id}`, `Create`, `Update/{id}`, `Delete/{id}` and `GetSummary`. **The Parish controller does not exist yet**, so none of these is real. They also conflict with the backend standard: actions are named by `ApiActionName` constants and parameters that are not complex types bind from the **query string** (there are no `{id}` route segments, `backend-api-standards` URL-shape rule). Align the service with the real controller when it is built, and record the real routes in `backend/SKILL.md` section 4.

## 3. Known gaps (from the frontend note)

- `notify` takes only a message and the service drops the envelope `statusMessage`; `ParishFormPage` / `ParishListPage` still build their own texts ("Parish updated", "was deleted", "Could not delete the parish."). Rule F-11: the service must return the envelope message and `notify` must take the page title.
- The list must stay server-bound (F-14) when the real endpoint exists.

## 4. Open items

- Real Parish endpoints and token issuing (the backend does not issue tokens yet, so only mock mode can sign in).

## 5. Keep this note current

Update it in the same change as the frontend code: a page, route, service call, type or a settled or new open item. **Also update the Platform note**: `../Platform/frontend/SKILL.md` section "API usage per service" (the row of this service) and "Layout" when a new module appears, and `API_PREFIX` when the key is new.
