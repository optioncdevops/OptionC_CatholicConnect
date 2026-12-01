# Report Service - Frontend

> **Scope:** How the frontend reaches the Report API (gateway prefix /report). The Report service has **no app of its own** (owner decision); the `parish` app shows its reports in the DevExpress viewer. Read it before an app calls the Report API; update it in the same change.

The notes of **this one service**. How the apps are built is `.claude/architecture/Platform/frontend.md`; the rules are `.claude/skills/frontend-standards/SKILL.md`; the API side is `backend.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | **none** (owner decision): no `Source/Frontend/report`, no dev port. Do not create one |
| API | `Report` through the gateway; no `/report/api/v1/...` endpoint, only the DevExpress viewer endpoint `/report/DXXRDV` (`backend.md` section 4) |
| `API_PREFIX` key | `report: 'report'` in **`parish` only** (its own `src/app/config/apiRoutes.ts`, which also has `apiServiceRoot(service)` = `/{prefix}/`; `apiRoutes.ts` differs per app by design; removed from `parish-acutis` on 2026-11-30) |
| Consumers | `parish` only (the Baptism, Confirmation, First Holy Communion and Holy Matrimony Certificates), below. `parish-acutis` lost its Diocese Report, and the Report API its server-rendered Report Portal, on 2026-11-30 (`backend.md` section 3) |

## 2. What the apps contain

**`parish-acutis`: no report since 2026-11-30 (owner request).** Its Diocese Report page (`/diocese-report`), the shared viewer pieces `ReportViewer`, `ReportDocumentViewer` and `useReportFilters`, `API_PREFIX.report`, `apiServiceRoot` and the five DevExpress packages were removed with the Diocese List report; the app calls only `/parish-acutis` (`../ParishAcutis/frontend.md`).

**`parish`: the sacrament certificates** (Baptism, Confirmation, First Holy Communion, Holy Matrimony; module `reports`; pages and routes in `../Parish/pages.md`):

- **Viewer:** `reports/pages/partials/ReportViewer.tsx` (the DevExpress Web Document Viewer for React, `DxReportViewer` from `devexpress-reporting-react`; host `reportViewerHost()` = `{VITE_API_BASE_URL}/report/` (`env.apiBaseUrl` + `apiServiceRoot('report')`), `invokeAction="DXXRDV"`; its styles are DevExpress's own CSS, imported in that file only), loaded lazily by `reports/pages/partials/CertificateView.tsx` (the page of one certificate: title, Back button, viewer; it returns to its report page when `location.state` holds no id). Each certificate page (`BaptismCertificateReportPage`, `ConfirmationCertificateReportPage`, `HolyCommunionCertificateReportPage` (was `EucharistCertificateReportPage` until 2026-11-30), `MatrimonyCertificateReportPage`) only passes its title, report name, back path and ids to `CertificateView`. The viewer's own toolbar previews, prints and exports.
- **Report URL:** `toCertificateReportUrl(reportName, id, template)` -> for example `ConfirmationCertificate?id=7&template=Standard` (`reportName` of type `CertificateReportName`; `REPORT_VIEWER` holds the four report names, the `id` parameter and, since 2026-11-30, the `template` parameter (`templateParameter`); the names, `id` and `template` match the `PrintCatalog` names, `IdParameter` and `TemplateParameter`); the id comes from `location.state` (`certificateIdFromState`). The template is the parish's choice on Report Settings: `CertificateView` reads it from the Parish API (`useSelectedCertificateTemplates`, `CertificateTemplate/GetSelectedCertificateTemplates`, any signed-in user, `staleTime: 0`), shows a skeleton while it loads and leaves `template` out when the read fails (`certificateTemplateCode`). Since 2026-11-30 the Report API prints the layout of that code (`Standard`, `Classic` or `Modern`; a missing or unknown code gives Standard; `backend.md` section 3, "Certificate templates"), so printing follows the parish's choice.
- **State:** the backend serves the four certificates (`backend.md` section 3; the Confirmation, First Holy Communion and Holy Matrimony layouts were rendered by DevExpress on the trial licence, the strict build is open, `backend.md` section 8); a refusal (403, 404, an invalid id) is shown as the API's message in the viewer.
- **Token:** the viewer sends its own `fetch` requests (not `httpClient`), so `ReportViewer.tsx` sets DevExpress `fetchSetup.fetchSettings.beforeSend` to add `Authorization: Bearer {token}` (`reportViewerAuthorization()` in `reports/services/reportService.ts`) at each request. The Parish token carries the audience `CatholicConnect.Clients`, which the Report API accepts through `JWTSetting:AdditionalAudiences` (`backend.md` section 8, Access).
- **Messages:** a refusal of the API (401, 403, 404, an invalid id) reaches the viewer as the API's own message and is shown there unchanged; the page builds no message text (F-11).
- **Packages** (`parish/package.json`, pinned to the server version): `@devexpress/analytics-core`, `devexpress-reporting`, `devexpress-reporting-react`, `devextreme`, `devextreme-react`, all 26.1.6. DevExpress is commercial: the client packages need the same DevExpress licence as the server (`backend.md` section 2).

**Exception to F-15 (owner decision):** the DevExpress packages, the `report` key, `apiServiceRoot` and the viewer are in `parish` only (in `parish-acutis` too until 2026-11-30), **not** added to the other apps. The viewer lives in the `reports` module, not in the shared `src/app`, so the byte-identical shared set is unchanged. The other apps do not call `/report`.

## 3. Open items

- Which other apps show reports, and whether the viewer then moves to shared code (`src/app`, a change in all six apps under F-15) or stays per module, is for the owner to decide with the next report outside `parish`. Today the viewer is one module partial (`parish` `reports/pages/partials/ReportViewer.tsx`).
- The DevExpress client licence for the frontend build and the deployed site is not settled here (same licence question as `backend.md` section 8).
- The `template` parameter of the certificate URLs: settled (2026-11-30). The Report API chooses the layout by it (`backend.md` section 8, "Certificate template per parish"); the certificate pages needed no change.

## 4. Keep this note current

Update it in the same change as any app code that calls `/report`, **and** `../Platform/api-usage.md` (the `Report` row) and `../Platform/frontend.md` (the F-15 exception).
