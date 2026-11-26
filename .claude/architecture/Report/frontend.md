# Report Service - Frontend

> **Scope:** How the frontend reaches the Report API (gateway prefix /report). The Report service has no app of its own; the existing apps will call it. Read it before adding a report menu, download or print preview to an app; update it in the same change.

The notes of **this one service**. How the apps are built is `.claude/architecture/Platform/frontend.md`; the rules are `.claude/skills/frontend-standards/SKILL.md`; the API contract is `backend.md` section 4 and `Doc/Backend/Report.md`.

## 1. Identity

| Item | Value |
|---|---|
| App folder | **none** (owner accepted): no `Source/Frontend/report`, no dev port |
| API | `Report` through the gateway: `/report/api/v1/Report/{GetReports,ExportReport}` |
| `API_PREFIX` key | none yet in any app; an app that calls the Report API adds its own key `report: 'report'` to its `src/app/config/apiRoutes.ts` (that file differs per app, so this is not a shared-code change under F-15) |

## 2. What the apps contain

Nothing yet. No app calls `/report`.

How a caller uses it (when built): page -> hook -> the module's own service -> `httpClient`. `GetReports` fills the report menu and the filter form (only the reports the token may run); `ExportReport` posts the key, the format, the parameters as text (dates `yyyy-MM-dd`) and `Inline` (true for an in-browser print preview, false for a download with a file name). An error answer is the `ResultArgs` envelope: the toast shows its `statusMessage` unchanged (F-11).

## 3. Open items

- Which apps show reports, and where the menu sits, is for the owner to decide.
- A shared download / preview helper for a binary answer does not exist yet; if it is added to `src/app`, it is a shared-code change in all six apps (F-15).

## 4. Keep this note current

Update it in the same change as the first app code that calls `/report`, **and** `../Platform/api-usage.md` (the `Report` row).
