---
name: event-frontend-architecture
description: How the Catholic Connect frontend uses the Event API (gateway prefix /event) - today no screen calls it, only the gateway route key exists. Read it before building a page, hook or service for Event; update it in the same change.
---

# Event Service - Frontend

The notes of **this one service**. How the app is built (stack, layout, data layer, components, rules F-1 to F-14) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API is `backend/SKILL.md` next to this file.

## 1. State

Only a placeholder: `src/modules/placeholder/routes.tsx` serves `/events` with `ComingSoonPage`. **No hook or service calls the Event API yet.** The gateway route key is in `Source/Frontend/catholicconnect/src/app/config/apiRoutes.ts`: `API_PREFIX.event = 'event'`, used as `apiPath('event', '{Controller}', '{Action}')` -> `/event/api/v1/{Controller}/{Action}`.

## 2. When the screen is built

- A module `src/modules/{feature}/` (`routes.tsx`, `pages/`, `components/`, `hooks/`, `schema.ts`), lazy routes, pages made of shared components only.
- A service in `src/app/services/` that calls `httpClient` with `apiPath('event', ...)`, unwraps `ResultArgs` and returns the API's `statusMessage` for the toast (F-11); lists are bound on the server (`PageQuery` / `PagedResult<T>`, F-14).
- Routes and field names follow the real controller of `backend/SKILL.md` section 4, not a guess.

## 3. Open items

- No screen is specified for this service yet.

## 4. Keep this note current

Update it in the same change as the frontend code: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../Platform/frontend/SKILL.md` section "API usage per service" (the row of this service) and "Layout" when a new module appears, and `API_PREFIX` when the key is new.
