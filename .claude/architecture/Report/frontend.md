# Report Service - Frontend

> **Scope:** How the frontend reaches the Report API (gateway prefix /report). The Report service has **no app of its own** (owner decision); the `parish-acutis` app shows its reports in the DevExpress viewer. Read it before an app calls the Report API; update it in the same change.

The notes of **this one service**. How the apps are built is `.claude/architecture/Platform/frontend.md`; the rules are `.claude/skills/frontend-standards/SKILL.md`; the API side is `backend.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | **none** (owner decision): no `Source/Frontend/report`, no dev port. Do not create one |
| API | `Report` through the gateway; no `/report/api/v1/...` endpoint, only the DevExpress viewer endpoint `/report/DXXRDV` (`backend.md` section 4) |
| `API_PREFIX` key | `report: 'report'` in **`parish-acutis` only** (its own `src/app/config/apiRoutes.ts`, which also gains `apiServiceRoot(service)` = `/{prefix}/`; `apiRoutes.ts` differs per app by design) |
| Consumers | `parish-acutis` (the Diocese List report, below). The `Users` report (`backend.md` section 3) has no page in any app yet |
| Report Portal | not a frontend app: server-rendered MVC pages of the Report API itself (`/reports`, through the gateway `/report/reports`; Development only), with their own Acutis sign-in and the DevExpress JS viewer loaded from a CDN. They list both reports. Outside `Source/Frontend`, so the frontend rules (F-n, F-15) and `npm run check` do not apply to them; details in `backend.md` section 3, "Report Portal" |

## 2. What the apps contain

**`parish-acutis`: the Diocese Report** (the page, route, filters and helpers are in `../ParishAcutis/pages.md`, module `dioceses`). How it reaches the Report API:

- **Viewer:** the DevExpress Web Document Viewer for React (`DxReportViewer` from `devexpress-reporting-react`), in the module partial `dioceses/pages/partials/DioceseReportViewer.tsx`, loaded lazily (DevExtreme is heavy). `RequestOptions` host = `{VITE_API_BASE_URL}/report/` (`reportViewerHost()`), `invokeAction="DXXRDV"`. The viewer's own toolbar previews, prints and exports. Its styles are DevExpress's own CSS (DevExtreme light, analytics, web document viewer), imported in the partial only.
- **Report URL:** built by `toDioceseReportUrl(filters)` (`DioceseList?search=..&isClosed=..`, empty filters left out; the names in the backend `PrintCatalog` are the contract).
- **Token:** the viewer sends its own `fetch` requests (not `httpClient`), so the partial sets DevExpress `fetchSetup.fetchSettings.beforeSend` to add `Authorization: Bearer {token}` from the session store at each request (`reportViewerAuthorization()`).
- **Messages:** a refusal of the API (401, 403, 422 over 5000 rows, a bad parameter) reaches the viewer as the API's own message and is shown there unchanged; the page builds no message text (F-11).
- **Packages** (`parish-acutis/package.json`, pinned to the server version): `@devexpress/analytics-core`, `devexpress-reporting`, `devexpress-reporting-react`, `devextreme`, `devextreme-react`, all 26.1.6. DevExpress is commercial: the client packages need the same DevExpress licence as the server (`backend.md` section 2).

**Exception to F-15 (owner decision):** the DevExpress packages, the `report` key, `apiServiceRoot` and the viewer are in `parish-acutis` only, **not** added to the other five apps. The viewer lives in the `dioceses` module, not in the shared `src/app`, so the byte-identical shared set is unchanged. The other apps do not call `/report`.

## 3. Open items

- Which other apps show reports, and whether the viewer then moves to shared code (`src/app`, a change in all six apps under F-15) or stays per module, is for the owner to decide with the next report outside `parish-acutis`.
- The DevExpress client licence for the frontend build and the deployed site is not settled here (same licence question as `backend.md` section 8).

## 4. Keep this note current

Update it in the same change as any app code that calls `/report`, **and** `../Platform/api-usage.md` (the `Report` row) and `../Platform/frontend.md` (the F-15 exception).
