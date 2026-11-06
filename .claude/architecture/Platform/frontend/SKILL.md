---
name: frontend-architecture-map
description: How the Catholic Connect frontend (Source/Frontend/catholicconnect) is built today - stack, folder layout, data layer, auth, routes, environments, component library, tooling and open items. Read it before changing or extending the frontend.
---

# Catholic Connect Frontend Architecture

App: `Source/Frontend/catholicconnect` (Vite + React 19 + TypeScript strict). Modelled on the SDB World Grant frontend (`sdbgms`), with a newer stack (TanStack Query and Table, sonner, light/dark tokens).

## Stack

React 19, TypeScript ~6, Vite 8, Tailwind CSS 4 (CSS tokens, `.dark` class), React Router 7 (data router, lazy routes), TanStack Query 5 (server state), TanStack Table 8 (data table; v9 exists but is not adopted), react-hook-form + zod 4 (forms), zustand (session, theme), axios (one client), sonner (toasts), recharts, lucide-react, date-fns, Vitest + Testing Library.

## Layout

```
src/
  app/            shared code, never feature-specific
    api/          unwrapEnvelope (ResultArgs, PagedResult, PageQuery, errorMessage)
    config/       env (zod-validated), apiRoutes, httpClient, queryClient, app.config
    components/   ui, form, dataTable, layout, charts, feedback  (each has an index.ts barrel)
    hooks/ stores/ services/ types/ utilities/ routes/
  designSystem/theme/   theme.css (tokens), base.css
  modules/{feature}/    routes.tsx, pages/, components/, hooks/, schema.ts
  mocks/                fictional data for VITE_DATA_SOURCE=mock
```

Aliases: `@app`, `@designSystem`, `@modules`, `@mocks`, `@assets`.

## Data layer

Page -> module hook (TanStack Query) -> service (`app/services`) -> `httpClient` -> gateway `http://localhost:5080/{prefix}/api/v1/{Controller}/{Action}` (`apiPath()`). A service unwraps the `ResultArgs` envelope (`unwrapEnvelope`); failures are `ApiError`; `errorMessage()` shows field errors of a 400. A service chooses mock or API by `env.useMockApi` (the only branch; delete `src/mocks` to retire it). The Parish API routes used by `parishService` are a proposal until the Parish controller exists.

## API usage per service (keep in step with the service notes)

One row per backend service. What a service has in the app (module, pages, routes, service, types, mock data, gaps) is its own `frontend/SKILL.md`; **this index only names the state**, so a change is made in both places (rule 1 of `.claude/architecture/README.md`). The gateway key of every service is in `src/app/config/apiRoutes.ts` (`API_PREFIX`).

| Service | `API_PREFIX` key | In the app today | Own notes |
|---|---|---|---|
| `ParishAcutis` | `parishAcutis` | nothing | `../ParishAcutis/frontend/SKILL.md` |
| `EventAcutis` | `eventAcutis` | nothing | `../EventAcutis/frontend/SKILL.md` |
| `Diocese` | `diocese` | nothing | `../Diocese/frontend/SKILL.md` |
| `Parish` | `parish` | `modules/parishes` + `parishService` (mock; routes are a proposal) | `../Parish/frontend/SKILL.md` |
| `Event` | `event` | placeholder route `/events` | `../Event/frontend/SKILL.md` |
| `Donor` | `donor` | placeholder route `/donors` | `../Donor/frontend/SKILL.md` |

## Auth

`useSession` (zustand, persisted) holds token and user; `httpClient` sends the bearer token and signs out on a 401; `RequireAuth` guards routes. The backend does not issue tokens yet (see `.claude/architecture/Platform/backend/SKILL.md` section 7), so only mock mode can sign in (any email, password of 8+ characters).

## Components

`ui` (Button, Badge, Card, Modal/drawer, ConfirmDialog, Tabs, MenuDropdown, Alert, Stepper...), `form` (TextField, TextareaField, NativeSelect, Select/MultiSelect, Checkbox/Radio/Switch groups, TagInput, FileUpload, DateRangeField and `Form*` react-hook-form bindings in `bound.tsx`), `dataTable` (`DataTable` client or server mode, sort, search, paging, column menu, selection, CSV export, `actionsColumn`), `layout` (AppLayout, Stack/Row/Grid/Text/Heading primitives, PageHeader, StatCard), `charts`, `feedback/notify`. The `/components` page shows them all.

## Loaders and server-side lists (rules F-13, F-14)

One set of loaders: `PageSpinner` (route change through `AppLayout` and the router `HydrateFallback`, a whole page), `Skeleton` (cards, stat tiles, table rows), `Button` / `ConfirmDialog` `loading` (forms, sign-in until the next page has loaded, mutations) and `DataTable` `loading` (every fetch of a list). Lists that can grow are bound on the server: `DataTable` `server` prop, `PageQuery` out, `PagedResult<T>` in (same shape as backend `PagedQueryDTO` / `PagedResult<T>`), debounced search, `keepPreviousData`. The Parish list is the reference implementation.

## Messages and toasts (rule F-11)

The UI writes no message text. A toast is `notify.{type}(pageTitle, apiMessage)`: the title is the page title ("Parish Details"), the message is the API's `statusMessage` verbatim ("Saved Successfully.", "Updated Successfully.", "Deleted Successfully."), and the type follows the status code. The API guarantees a clear message on every outcome (`backend-api-standards` rule 0.27, shared texts in `ErrorMessages`).

Control labels, button text, tab and menu labels, column headers and page titles are Title Case (rule F-12); the existing ones were converted on 2026-11-06.

**Not yet in line with this rule:** `notify` takes only a message, services return only `resultData` (the envelope message is dropped), and `ParishFormPage` / `ParishListPage` still build their own texts ("Parish updated", "was deleted", "Could not delete the parish."). The services must return the envelope message with the data, and `notify` must take a title.

## Rules in force

Pages in `src/modules` compose components only: no `className`/`style`, no raw HTML element (ESLint `no-restricted-syntax`, error). Zero warnings, `no-explicit-any`, no lint suppression. Business rules stay on the server; zod is a preview.

## Environments and commands

Vite mode = environment (`.env.development`, `.env.staging`, `.env.live`; public values only). Dev port 5175. `npm run dev | build | check | test | lint`. `check` = tsc + eslint + vitest + build.

## Open items

Token issuing (backend); real Parish/Event/Donor endpoints; Events and Donors pages are placeholders; no e2e tests; TanStack Table v9 migration; rich text editor and date picker popovers (native date inputs today); the app was verified by typecheck, lint, tests and build, not yet clicked through in a browser.
