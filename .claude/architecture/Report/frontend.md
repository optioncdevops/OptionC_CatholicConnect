# Report Service - Frontend

> **Scope:** How the frontend reaches the Report API (gateway prefix /report). The Report service has **no app of its own** (owner decision); the `parish-acutis` and `parish` apps show its reports in the DevExpress viewer. Read it before an app calls the Report API; update it in the same change.

The notes of **this one service**. How the apps are built is `.claude/architecture/Platform/frontend.md`; the rules are `.claude/skills/frontend-standards/SKILL.md`; the API side is `backend.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | **none** (owner decision): no `Source/Frontend/report`, no dev port. Do not create one |
| API | `Report` through the gateway; no `/report/api/v1/...` endpoint, only the DevExpress viewer endpoint `/report/DXXRDV` (`backend.md` section 4) |
| `API_PREFIX` key | `report: 'report'` in **`parish-acutis` and `parish` only** (each app's own `src/app/config/apiRoutes.ts`, which also gains `apiServiceRoot(service)` = `/{prefix}/`; `apiRoutes.ts` differs per app by design) |
| Consumers | `parish-acutis` (the Diocese List report) and `parish` (the Baptism, Confirmation, First Holy Communion and Holy Matrimony Certificates), below. The `Users` report (`backend.md` section 3) has no page in any app yet |
| Report Portal | not a frontend app: server-rendered MVC pages of the Report API itself (`/reports`, through the gateway `/report/reports`; Development only), with their own Acutis sign-in and the DevExpress JS viewer loaded from a CDN. They list both reports. Outside `Source/Frontend`, so the frontend rules (F-n, F-15) and `npm run check` do not apply to them; details in `backend.md` section 3, "Report Portal" |

## 2. What the apps contain

**`parish-acutis`: the Diocese Report** (the page, route, filters and helpers are in `../ParishAcutis/pages.md`, module `dioceses`). How it reaches the Report API:

- **Viewer:** the DevExpress Web Document Viewer for React (`DxReportViewer` from `devexpress-reporting-react`), wrapped in one generic component of the app, **`src/app/components/integrations/ReportViewer.tsx`** (since 2026-11-27; it replaced the module partial `dioceses/pages/partials/DioceseReportViewer.tsx`), props `id` (the report card's id), `report` (the `PrintCatalog` name), `parameters` (the printed filter values by the API's parameter names; nothing is drawn while `null`) and `height` (default `75vh`). **It only shows the report** (the card, a loader, the viewer); the page draws its own `FilterBar` and Print button. **Filter state is the shared hook `useReportFilters(initialFilters)`** (`integrations/useReportFilters.ts`): `filters`, `setFilter(name, value)` for every control (`null` from a cleared select becomes ''), `print` for the Print button and `printedFilters` for `ReportViewer`. **Every Print loads new data from the server**: `print` hands over a new copy of the filters and `ReportViewer` reloads whenever it gets a new parameters object (each object is numbered internally). Every module of `parish-acutis` that shows a report uses both. Files: `ReportViewer.tsx` (light, in the barrel; exports `ReportViewer`, `ReportParameters`) shows a `Skeleton` and lazy-loads `ReportDocumentViewer.tsx` (the heavy DevExpress half, never imported by a page), so DevExtreme is downloaded only when a report is first shown. Inside `ReportDocumentViewer`: `RequestOptions` host = `{VITE_API_BASE_URL}/report/` (`env.apiBaseUrl` + `apiServiceRoot('report')`), `invokeAction="DXXRDV"`. The viewer's own toolbar previews, prints and exports. Its styles are DevExpress's own CSS (DevExtreme light, analytics, web document viewer), imported in that file only.
- **Report URL:** built inside `ReportDocumentViewer` from `report` and the printed filter values (`DioceseList?search=..&isClosed=..`; empty or blank values left out, so the API reads "all"); no module writes a URL builder (2026-11-27, it replaced `toDioceseReportUrl`). A page names its filters with the API's own parameter names and option values (the Diocese Report's Status options are `false` = Open and `true` = Closed, the `isClosed` values), so it needs no mapping; the names in the backend `PrintCatalog` are the contract.
- **Token:** the viewer sends its own `fetch` requests (not `httpClient`), so `ReportDocumentViewer.tsx` sets DevExpress `fetchSetup.fetchSettings.beforeSend` to add `Authorization: Bearer {token}` from the session store (`useSession.getState()`) at each request. The token must carry the audience the Report API validates, the Acutis audience `CatholicConnect.Clients.ParishAcutis` (`backend.md` section 5); with any other audience the viewer shows "Could not open report '...' (401)".
- **Messages:** a refusal of the API (401, 403, 422 over 5000 rows, a bad parameter) reaches the viewer as the API's own message and is shown there unchanged; the page builds no message text (F-11).
- **Packages** (`parish-acutis/package.json`, pinned to the server version): `@devexpress/analytics-core`, `devexpress-reporting`, `devexpress-reporting-react`, `devextreme`, `devextreme-react`, all 26.1.6. DevExpress is commercial: the client packages need the same DevExpress licence as the server (`backend.md` section 2).

**`parish`: the sacrament certificates** (Baptism, Confirmation, First Holy Communion, Holy Matrimony; module `reports`; pages and routes in `../Parish/pages.md`). The same pattern as `parish-acutis`, copied into the module:

- **Viewer:** `reports/pages/partials/ReportViewer.tsx` (a copy of `DioceseReportViewer`: `DxReportViewer`, host `reportViewerHost()`, `invokeAction="DXXRDV"`, bearer token through `fetchSetup.fetchSettings.beforeSend` with `reportViewerAuthorization()`, both in `reports/services/reportService.ts`), loaded lazily by `reports/pages/partials/CertificateView.tsx` (the page of one certificate: title, Back button, viewer; it returns to its report page when `location.state` holds no id). Each certificate page (`BaptismCertificateReportPage`, `ConfirmationCertificateReportPage`, `EucharistCertificateReportPage`, `MatrimonyCertificateReportPage`) only passes its title, report name, back path and ids to `CertificateView`.
- **Report URL:** `toCertificateReportUrl(reportName, id)` -> for example `ConfirmationCertificate?id=7` (`reportName` of type `CertificateReportName`; `REPORT_VIEWER` holds the four report names and the `id` parameter, matching the `PrintCatalog` names and `IdParameter`); the id comes from `location.state` (`certificateIdFromState`).
- **State:** the backend serves the four certificates (`backend.md` section 3; the Confirmation, First Holy Communion and Holy Matrimony layouts were rendered by DevExpress on the trial licence, the strict build is open, `backend.md` section 8); a refusal (403, 404, an invalid id) is shown as the API's message in the viewer.
- **Packages** (`parish/package.json`): the same five DevExpress packages, 26.1.6.

**Exception to F-15 (owner decision; extended to `parish` at the user's request):** the DevExpress packages, the `report` key, `apiServiceRoot` and the viewer are in `parish-acutis` and `parish` only, **not** added to the other apps. The viewer lives in a module (`dioceses` in `parish-acutis`, `reports` in `parish`), not in the shared `src/app`, so the byte-identical shared set is unchanged. The other apps do not call `/report`.

## 3. Open items

- Which other apps show reports, and whether the viewer then moves to shared code (`src/app`, a change in all six apps under F-15) or stays per module, is for the owner to decide with the next report outside `parish-acutis` and `parish`. Today the viewer is two per-module copies (`DioceseReportViewer`, `ReportViewer`), kept in step by hand.
- The DevExpress client licence for the frontend build and the deployed site is not settled here (same licence question as `backend.md` section 8).

## 4. Keep this note current

Update it in the same change as any app code that calls `/report`, **and** `../Platform/api-usage.md` (the `Report` row) and `../Platform/frontend.md` (the F-15 exception).
