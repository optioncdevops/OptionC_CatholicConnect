---
name: frontend-standards
description: Placeholder for the Catholic Connect frontend coding standards. The frontend (Source/Frontend) has not been set up yet; the stack, folder layout and rules will be written here once the owner provides the frontend requirements. Use this skill when asked to add or change any frontend page, module, form, table, route, service, type or validator - at that point first check whether this file has been filled in, and if it is still a placeholder, ask the user for the frontend stack and rules instead of inventing them.
---

# Frontend Standards (Catholic Connect) - PENDING

`Source/Frontend/` holds only a placeholder README. The frontend stack, structure and rules are **not decided**: the owner will provide them.

Until then:

- Do not scaffold a frontend, choose a framework or add dependencies on your own.
- When the inputs arrive, replace this file with the real rules (stack and versions, folder layout, naming, data layer and API base URL through the gateway `http://localhost:5100/{prefix}/api/v1/...`, validation, tooling, zero-warning policy) and fill `.claude/architecture/frontend/SKILL.md` with how the app is built.
- The backend side is already defined: see `.claude/skills/backend-api-standards/SKILL.md` and `.claude/architecture/backend/SKILL.md` (response envelope `ResultArgs`, status mapping, FluentValidation error body, CORS, JWT).
