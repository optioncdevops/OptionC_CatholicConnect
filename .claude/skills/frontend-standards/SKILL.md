---
name: frontend-standards
description: Coding standards for the Catholic Connect frontend (Source/Frontend/catholicconnect - React 19, TypeScript, Vite, Tailwind 4, TanStack Query/Table, react-hook-form + zod). Use whenever adding or changing any frontend page, module, form, table, route, service, type or validator.
---

# Frontend Standards (Catholic Connect)

How the app is built: `.claude/architecture/frontend/SKILL.md`. Rules (check before declaring done):

- **F-1 Structure.** Shared code in `src/app`, features in `src/modules/{feature}` (`routes.tsx`, `pages/`, `components/`, `hooks/`, `schema.ts`). The router only assembles `routes.tsx` files; pages are lazy.
- **F-2 Data.** A page never calls `httpClient`. Page -> module hook (TanStack Query, keys in one `{feature}Keys` object) -> service -> `httpClient`. URLs only through `apiPath()`. Unwrap with `unwrapEnvelope`; show errors with `errorMessage()`.
- **F-3 Forms.** react-hook-form + zod (`zodResolver`); use the `Form*` bindings. zod rules are a preview, the backend validator is authoritative. A refused save shows `errorMessage()` in `<Form error>`.
- **F-4 Tables.** Use `DataTable` (client mode for a full list, `server` prop for paged API data) and `actionsColumn`. Row ids via `getRowId`.
- **F-5 Components.** New shared UI goes in `src/app/components/{group}` with an `index.ts` export, theme tokens (never hex), light and dark, keyboard and ARIA support, a test when it has logic. Add it to the `/components` page.
- **F-6 Pages compose only.** In `src/modules/**/*.tsx`: no `className`, `style` or raw HTML element; use `Stack/Row/Grid/Text/Heading/Icon` and components. Enforced by ESLint.
- **F-7 Quality.** `npm run check` passes with zero warnings: no `any`, no lint or TS suppression, no unused code. Tests sit beside the file (`*.test.ts(x)`).
- **F-8 Config and secrets.** Read `import.meta.env` only in `config/env.ts`. Env values are public: never put a secret in `.env*`.
- **F-9 Mocks.** Fictional data only in `src/mocks`, switched by `VITE_DATA_SOURCE`; a service owns the switch.
- **F-10 Docs.** Update `.claude/architecture/frontend/SKILL.md` (and `Doc/Frontend`) in the same change.
