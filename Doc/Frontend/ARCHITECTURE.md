# Frontend architecture

The architecture of the frontend (six apps, one per API, plus the seventh app `event-portal` for the participants of the Event API) is recorded in `.claude/architecture/Platform/frontend/SKILL.md` (how it is built, which app has what) and `.claude/skills/frontend-standards/SKILL.md` (how code must be written). To switch an app from its mock data to the real backend, set `VITE_DATA_SOURCE=api` and `VITE_API_BASE_URL` to the gateway (`http://localhost:5080/{prefix}/api/v1/...`).
