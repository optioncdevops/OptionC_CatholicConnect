# Frontend

One web app per backend API. Every app is the same code base (React 19, TypeScript, Vite, Tailwind 4, TanStack Query and Table) with that API's own module. Rules: `.claude/skills/frontend-standards/SKILL.md` (rule F-15 covers the copies); build notes: `.claude/architecture/Platform/frontend.md` and, per API, `.claude/architecture/{S}/frontend.md`.

| App folder | API | Gateway prefix | Dev port |
|---|---|---|---|
| `parish-acutis/` | ParishAcutis | `/parish-acutis` | 5181 |
| `diocese/` | Diocese | `/diocese` | 5183 |
| `parish/` | Parish (the reference app for the shared code) | `/parish` | 5184 |
| `event/` | Event | `/event` | 5185 |
| `donor/` | Donor | `/donor` | 5186 |
| `congregation/` | Congregation (the Congregation portal for Provincials and Local Superiors; in rule F-15 since RC10, 2026-11-23) | `/congregation` | 5187 |
| `seminary/` | Seminary (the Seminary Portal; a prototype on the mock data of `src/prototype`, not yet connected to the API; copied from `diocese`, outside rule F-15) | `/seminary` | 5189 |
| `job-portal/` | JobPortal (placeholder pages until the API has endpoints; in rule F-15) | `/job-portal` | 5190 |
| `institution/` | Institution (the Institution portal for Institution Admins and staff: sign-in with Choose Your Institution, CFR launch, My Profile, Change Password; in rule F-15 since Institutions IN2, 2026-12-02) | `/institution` | 5191 |

```powershell
cd Source/Frontend/{app folder}
npm install
npm run dev      # the dev port above (mock data; sign in with any email and an 8+ character password)
npm run check    # typecheck + lint + tests + build, must be clean
```

Open `/components` for the component library. `parish/` also has `/parishes` with the list, form and detail pages; the other apps show a "Coming Soon" page for their module until their backend service has endpoints.

The shared code (`src/app`, `src/designSystem`, tests, tooling) is copied into every app: a change to it is made in all the apps and the shared files stay byte-identical (rule F-15); `seminary/` (the Seminary Portal prototype) has its own copy and is not part of that set. The public participant portal of the Event API (`event-acutis/`) was removed on 2026-12-07 on the owner's instruction. A new API gets its app created from the shared code of `parish` with its modules stripped (`microservice-scaffold` step 6b).
