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

Page -> module hook (TanStack Query) -> service (`app/services`) -> `httpClient` -> gateway `http://localhost:5100/{prefix}/api/v1/{Controller}/{Action}` (`apiPath()`). A service unwraps the `ResultArgs` envelope (`unwrapEnvelope`); failures are `ApiError`; `errorMessage()` shows field errors of a 400. A service chooses mock or API by `env.useMockApi` (the only branch; delete `src/mocks` to retire it). The Parish API routes used by `parishService` are a proposal until the Parish controller exists.

## Auth

`useSession` (zustand, persisted) holds token and user; `httpClient` sends the bearer token and signs out on a 401; `RequireAuth` guards routes. The backend does not issue tokens yet (see `.claude/architecture/backend/SKILL.md` section 7), so only mock mode can sign in (any email, password of 8+ characters).

## Components

`ui` (Button, Badge, Card, Modal/drawer, ConfirmDialog, Tabs, MenuDropdown, Alert, Stepper...), `form` (TextField, TextareaField, NativeSelect, Select/MultiSelect, Checkbox/Radio/Switch groups, TagInput, FileUpload, DateRangeField and `Form*` react-hook-form bindings in `bound.tsx`), `dataTable` (`DataTable` client or server mode, sort, search, paging, column menu, selection, CSV export, `actionsColumn`), `layout` (AppLayout, Stack/Row/Grid/Text/Heading primitives, PageHeader, StatCard), `charts`, `feedback/notify`. The `/components` page shows them all.

## Rules in force

Pages in `src/modules` compose components only: no `className`/`style`, no raw HTML element (ESLint `no-restricted-syntax`, error). Zero warnings, `no-explicit-any`, no lint suppression. Business rules stay on the server; zod is a preview.

## Environments and commands

Vite mode = environment (`.env.development`, `.env.staging`, `.env.live`; public values only). Dev port 5175. `npm run dev | build | check | test | lint`. `check` = tsc + eslint + vitest + build.

## Open items

Token issuing (backend); real Parish/Event/Donor endpoints; Events and Donors pages are placeholders; no e2e tests; TanStack Table v9 migration; rich text editor and date picker popovers (native date inputs today); the app was verified by typecheck, lint, tests and build, not yet clicked through in a browser.
