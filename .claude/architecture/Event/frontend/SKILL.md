---
name: event-frontend-architecture
description: The Event frontend app (Source/Frontend/event, dev port 5185) - its own copy of the Catholic Connect React app, trimmed to the Event API (gateway prefix /event): what it contains, how it is run and what is still a placeholder. Read it before building a page, hook or service for Event; update it in the same change.
---

# Event Service - Frontend

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-15) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it will call is `backend/SKILL.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/event` (one of the six API apps: the shared app code plus this API's own module) |
| Package | `catholic-connect-event-web` |
| Dev server | `http://localhost:5185` (`npm run dev`, strict port) |
| API | `Event` through the gateway: `API_PREFIX.event = 'event'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('event', '{Controller}', '{Action}')` -> `/event/api/v1/{Controller}/{Action}` |
| Backend | `Source/Backend/src/Services/Event`, port of the API host in `backend/SKILL.md` |

## 2. What the app contains

| Piece | State |
|---|---|
| `src/app` | the shared code, identical to the other apps (components, config, `httpClient`, `unwrapEnvelope`, stores, hooks, utilities, router) |
| `modules/authentication` | login page (shared); `appConfig.authApi = 'event'`: the Event API issues the token (`Authentication/SignIn`, `SwitchRole`, `GetSession`, `ChangePassword`); `.env.development` has `VITE_DATA_SOURCE=api`. The shared layout shows the menu the API sends with the session (28 features: 6 section headers and 22 pages, seeded by script 078) |
| `modules/dashboard` | `DashboardPage` with an empty state: no figures until the API has endpoints |
| `modules/placeholder` | `PENDING_PATHS` = the 21 menu paths not built (`events`, `calendar`, `event-settings`, `organization-profile`, `speakers`, `sponsors`, `photo-gallery`, `registration`, `discounts`, `marketing`, `orders`, `attendees`, `check-in`, `badges`, `budgets`, `checklist`, `contact-directory`, `live-streaming`, `donations`, `surveys`, `support-data`), each a `ComingSoonPage` titled from the menu entry; remove a path when its module is built (phases 1 to 15 of `.claude/phases/Event/PHASES.md`). `appConfig.moduleTitle` = "Event" |
| `modules/components-showcase` | `/components`, the component library demo (fictional rows from `mocks/showcase.ts`, no API) |
| Sidebar (`app/components/layout/nav.ts`) | Dashboard, Events, Components |
| `app/services` | only `authService.ts` (sign-in, role switch, session through the Event API); no feature service yet |
| `mocks` | `messages.ts` (the backend's own texts, so a mock answers like the API, F-11), `auth.ts` (prototype sign-in), `showcase.ts` (demo rows); `app/types` holds the shared `session.ts` |

Only the sign-in calls the Event API; no feature page, hook or service exists yet. `npm run check` on 2026-11-13: typecheck, ESLint (0 warnings), 18 test files / 66 tests, build.

## 3. When the screen is built

- Replace `modules/placeholder` with a module `src/modules/{feature}/` (`routes.tsx`, `pages/`, `components/`, `hooks/`, `schema.ts`), lazy routes, pages made of shared components only; add its sidebar entry in `nav.ts` and its routes in `app/routes/index.tsx`.
- Add `app/services/{feature}Service.ts` that calls `httpClient` through `apiPath('event', ...)`, unwraps `ResultArgs`, returns the API's `statusMessage` with the data for the toast (F-11), with the mock branch (`env.useMockApi`, F-9); lists are bound on the server (`PageQuery` / `PagedResult<T>`, F-14).
- Routes and field names follow the real controller (`backend/SKILL.md` section 4), not a guess.

## 4. Run

```powershell
cd Source/Frontend/event
npm install
npm run dev      # http://localhost:5185 (real Event API through the gateway: start the gateway on 5080 and the Event API on 5085)
npm run check    # typecheck + lint + tests + build, zero warnings
```

## 5. Open items

- The screens come with the phases of `.claude/phases/Event/PHASES.md`; the checklist is `Doc/Migration/Event/MAPPING.md`. The browser click-through of sign-in, role switch and the Coming Soon pages is for the owner (`.claude/phases/Event/phase-0-foundation/TEST.md`, `Not Run`).
- The shared `src/app` code of this app is older than the one of `parish` and `diocese` (audit of 2026-11-13, `Platform/frontend/SKILL.md`): the forgot-password and auto-login pieces the Parish app has are not in this app.
- The shared `src/app` code is copied into every app: a change to it must be made in all of them (rule F-15).
- The shared code of this app is behind `parish` (found 2026-11-12): the brand-theme commit `1faf9e8` was never applied here (layout pieces, `sessionNotice`, the brand logo, `ForgotPasswordPage`, the `font-heading` token; about 24 shared files differ). See the Platform frontend open items. The shared changes of 2026-11-13 (`IconButton` `badge`, `AppLayout` `headerActions`, `IconButton.test.tsx`) were made here as the same edits in the drifted copies (`IconButton.tsx` keeps `size-10`, `AppLayout.tsx` its un-branded shell).
- Every message shown comes from the API (rule F-11): when a service exists it returns `ApiResult` (`data`, `statusCode`, `statusMessage`) and the page calls `notify.result(pageTitle, result)` / `notify.failure(pageTitle, error)`.

- Cards and page width (2026-11-16, rule F-28): the shell uses the full width and every screen is layered with `PrimaryCard` / `SecondaryCard` / `TertiaryCard` (`FormSection` and `DataTable` take a `level`); filter bars sit in a `PrimaryCard`. Shared files are identical to `parish`.

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../../Platform/frontend/SKILL.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
