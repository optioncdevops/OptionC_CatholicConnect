---
name: event-acutis-frontend-architecture
description: The app Source/Frontend/event-acutis (dev port 5182) - since 2026-11-16 the public participant portal of the Event API (find events, book tickets, my events, notifications, live streams, surveys; it was the app event-portal). It calls the Event API (gateway prefix /event), not the EventAcutis API. Read it before changing this app; update it in the same change.
---

# Event Acutis App - Frontend

The notes of **this one app**. The participant portal pages, routes, session, API calls and open items are in `.claude/architecture/Event/frontend/SKILL.md` section 2.1; this file records only why the app sits in this folder and what is different from the other apps.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/event-acutis` (the public participant portal of the Event API; **outside rule F-15**: it has its own copy of the shared code, not the byte-identical copy of `parish`) |
| History | built in Event phase 5 as the seventh app `event-portal` (port 5187). On 2026-11-16 the owner had it moved into the `event-acutis` folder (the skeleton that was there was replaced) and `event-portal` removed; the port is 5182, the package `catholic-connect-event-acutis-web` |
| Dev server | `http://localhost:5182` (`npm run dev`, strict port); `EventPortal:PublicBaseUrl` in the Event API Development settings is `http://localhost:5182/` |
| API | `Event` through the gateway: `API_PREFIX.event = 'event'` in `src/app/config/apiRoutes.ts` (its only key), `apiPath('event', '{Controller}', '{Action}')` -> `/event/api/v1/{Controller}/{Action}` |
| Backend `EventAcutis` | the service `Source/Backend/src/Services/EventAcutis` (port 5082, `/event-acutis`) is still an empty skeleton and this app does not call it |

## 2. What the app contains

Modules `public-events`, `bookings`, `participant-account`, `notifications`, `participant-live-streams`, `participant-surveys`, each with its own routes, service, hooks, types and validators; the layout is the public `PortalLayout`. Details per module: `Event/frontend/SKILL.md` section 2.1.

## 3. Run

```powershell
cd Source/Frontend/event-acutis
npm install
npm run dev      # http://localhost:5182 (needs the gateway on 5080 and the Event API on 5085)
npm run check    # typecheck + lint + tests + build, zero warnings (14 test files, 53 tests on 2026-11-16)
```

## 4. Open items

- Whether this app joins the shared set of rule F-15, and a shared money converter for the other apps (`formatMoney` is in `src/app/utilities/format.ts` here only).
- Not yet run in a browser against the API; the owner's click-through of Event phase 5 is `Not Run`.
- The EventAcutis backend service and its schema have no endpoints; what the EventAcutis API will hold is undecided.

## 5. Keep this note current

Update it in the same change as the code of this app, **and** `Event/frontend/SKILL.md` section 2.1 and `../../Platform/frontend/SKILL.md` ("API usage per service").
