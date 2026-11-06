# Frontend

`catholicconnect/` is the web app (React 19, TypeScript, Vite, Tailwind 4, TanStack Query and Table). Rules: `.claude/skills/frontend-standards/SKILL.md`; build notes: `.claude/architecture/Platform/frontend/SKILL.md`.

```powershell
cd Source/Frontend/catholicconnect
npm install
npm run dev      # http://localhost:5175 (mock data; sign in with any email and an 8+ character password)
npm run check    # typecheck + lint + tests + build, must be clean
```

Open `/components` for the component library and `/parishes` for the sample list, form and detail pages.
