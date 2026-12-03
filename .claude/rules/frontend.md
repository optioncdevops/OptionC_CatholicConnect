---
paths:
  - "Source/Frontend/**/*.ts"
  - "Source/Frontend/**/*.tsx"
---

# Frontend rules (loaded when a frontend source file is opened)

Before you change frontend code, load `.claude/skills/frontend-standards/SKILL.md`. The rules that fail a review first:

- Work in the app of the API you change (`Source/Frontend/{kebab}`). Shared code in `src/app` is copied into every app and stays byte-identical (F-15; `parish` is the reference): a shared change is made in every app of the F-15 set (seven since `job-portal`, 2026-12-02) in the same change (`event-acutis` has its own copy).
- A menu with two or more pages is a folder `src/modules/{group}/{feature}`; a menu with one page is `src/modules/{feature}` (F-30; the sidebar `buildNav` follows the same rule).
- Pages in `src/modules` compose shared components only: no `className`, `style` or raw HTML. Shared UI lives in `src/app/components`.
- Server calls go page, hook, service, `httpClient`. No inline URL, no secret, no business rule beyond a preview.
- Every wait uses the shared loaders (F-13). Growing lists are bound on the server: `DataTable` `server` prop, `PageQuery` / `PagedResult<T>`, debounced search (F-14).
- Labels are Title Case (F-12); messages, toasts, helper text and dialog text are sentence case (Event app). A toast shows the page title and the API's `statusMessage` unchanged (F-11).
- No lint or TypeScript suppression. `npm run check` (from the app folder) must pass with zero warnings in every app you touched. The frontend has no tests, mocks or demo page.
- Finding existing code: query the graph first (`CLAUDE.md`, "Finding code"); the shared code is indexed once, from `parish`, so open the real file of the app you change.
