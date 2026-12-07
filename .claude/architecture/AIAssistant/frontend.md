# AI Assistant - Frontend

> **Scope:** The frontend side of the AI Assistant service (port 5082, gateway prefix /ai-assistant). The service has **no frontend app of its own**: the management pages go into the ParishAcutis app and the chat panel into the Diocese and Parish apps. None of it is built yet (the first API, AI Customers, is: `backend.md`). Read it before adding the first AI page; update it in the same change.

The notes of **this one service**. The rules of the React apps are `.claude/skills/frontend-standards/SKILL.md` and `.claude/architecture/Platform/frontend.md`; the API side is `backend.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | none. The scaffold step 6b (`Source/Frontend/{kebab}`) was deliberately **not** done (owner decision 2026-12-07; recorded in `backend.md` section 3 and in the `microservice-scaffold` skill) |
| `API_PREFIX` key | none yet. The key `aiAssistant` (value `ai-assistant`) is added to `src/app/config/apiRoutes.ts` of every app that calls the service, with the first page (the shared `src/app` is byte-identical in the F-15 set, so the key is added in every app of that set in the same change) |
| Management pages (planned) | in `Source/Frontend/parish-acutis` (dev port 5181), only there (all management is done in the ParishAcutis portal): AI Customers `/ai-customers`, AI Usage `/ai-usage`, AI Keys `/ai-keys`, AI Providers & Models `/ai-providers`, behind the menu rows 19 to 22 of script 013 (group 18 AI Integration) in `database.md` |
| Chat panel (planned) | in the `diocese` (5183) and `parish` (5184) apps, for the portal users the AI customer allows |

## 2. What the app contains

Nothing yet. Pages, routes, services and types are recorded here (or in a `pages.md` when large) and in `../Platform/api-usage.md` when the first page is built. The menu icons come from the app's menu map (`navIcons.ts`); script 013 uses existing icon names until a Sparkles icon is added there.

## 3. Open items

- The pages and the chat panel are not built; nothing is invented here. **The API for the first page exists since 2026-12-07** (AI Customers, feature 19: `AICustomer` and `AICustomerUser` controllers, 7 endpoints, `backend.md` section 4) but no app calls it yet, so no `API_PREFIX` key and no `api-usage.md` change.
- The calls to this service need a token of the audience the endpoint requires: the Acutis audience for management (the API refuses any other token with 403 "This page is only available to Acutis staff." and checks the right of the user on feature 19 on every call), the portal audience for chat (`backend.md` sections 3 and 8). The `parish-acutis` app signs in through the ParishAcutis API, so its token already has the Acutis audience. The page must show the API message unchanged (F-11) and the user needs the menu rows of script 013 with a right (role 1 gets Read/Write).

## 4. Keep this note current

Update it in the same change as the first page, **and** `../Platform/api-usage.md` (the row of `AIAssistant`), `../Platform/frontend.md` "Layout" when a new module appears, and `API_PREFIX` when the key is new.
