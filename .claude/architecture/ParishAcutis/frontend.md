# Parish Acutis Service - Frontend

> **Scope:** The Parish Acutis frontend app (Source/Frontend/parish-acutis, dev port 5181) - its own copy of the Catholic Connect React app, trimmed to the Parish Acutis API (gateway prefix /parish-acutis): its feature modules (users, profile, data-acquisition, dioceses, parishes, user-rights, liturgy-calendar, cfr-sync), their routes and layout. Read it before building a page, hook or service for Parish Acutis; update it in the same change.

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components) is `.claude/architecture/Platform/frontend.md`; the rules (F-1 to F-27: module layout, validators with named limits, shared converters, stable ids, form pages, `location.state` routes, `//#region` blocks, messages from the API) are `.claude/skills/frontend-standards/SKILL.md`; the API it calls is `backend.md` next to this file. The migration of the legacy Acutis portal into this app is planned and logged in `.claude/phases/ParishAcutis/` (status board `PHASES.md`); the rework of the modules to the F-16 to F-27 rules is described in `.claude/phases/ParishAcutis/FRONTEND-REWORK-BRIEF.md`.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/parish-acutis` (one of the API apps of rule F-15 (`congregation` joined the set in RC10, 2026-11-23): the shared app code plus this API's own modules) |
| Package | `catholic-connect-parish-acutis-web` |
| Dev server | `http://localhost:5181` (`npm run dev`, strict port) |
| API | `Parish Acutis` through the gateway: `API_PREFIX.parishAcutis = 'parish-acutis'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('parishAcutis', '{Controller}', '{Action}')` -> `/parish-acutis/api/v1/{Controller}/{Action}` |
| Backend | `Source/Backend/src/Services/ParishAcutis`, port of the API host in `backend.md` |

## 2. Layout of a feature module (rule F-1)

```
src/modules/{feature}/
  index.ts                  barrel: {feature}Routes + types, services, utils, validators (never pages)
  pages/                    {Feature}ListPage.tsx, {Feature}FormPage.tsx ...   pages/partials/ dialogs and pieces
  types/{Feature}.types.ts  services/{feature}Service.ts   hooks/use{Feature}.ts
  utils/{feature}Utils.ts   validators/{Feature}.validator.ts ({FEATURE}_FIELD_LIMITS, {FEATURE}_FILE_LIMITS, messages, schema)
  routes/index.tsx          lazy routes
```
No module imports another module; generic helpers are shared (`@app/hooks/useObjectUrl`, `@app/hooks/useClearStaleValue`, `@app/utilities/{valueConvert,dateFormat,fileSize,formErrors,multipart,fileDownload}`). Services call the API only (no mock branch, no mock file, no test file anywhere in the app: owner instructions 2026-11-10 and 2026-11-17). Every control has a stable id (F-20), every page `//#region` blocks, every form Cancel then Save, an invalid submit toasts the field messages, the header is the title and the primary action only.

## 3. What the app contains

**Moved to `pages.md` next to this file (same text, 2026-11-17, so that this note stays short): the inventory of the app's modules, pages, routes, services and types. Open it when you add or change a page, a route or a service call; a change of that kind is made there.**

## 4. When the screen is built

- Create the module as in section 2 (checklist in `frontend-standards` section D): types, validators (limits as named constants), service (`apiPath('parishAcutis', ...)`, `unwrapEnvelope`, an `ApiResult` with the API's `statusMessage`), hooks (query keys object, `select`, mutations), utils, list page, form page, routes, barrel; register `{feature}Routes` in `app/routes/index.tsx`.
- Routes and field names follow the real controller (`endpoints.md` and the phase `API-CONTRACT.md`), not a guess.

## 5. Run

```powershell
cd Source/Frontend/parish-acutis
npm install
npm run dev      # http://localhost:5181 (the app always calls the API: `.env.development` sets only `VITE_API_BASE_URL=http://localhost:5080`, the gateway run with `--launch-profile http`, with the ParishAcutis API behind it)
npm run dev:pilot   # the pilot environment (.env.pilot: VITE_API_BASE_URL of the pilot API); npm run build:pilot builds it
npm run check    # tsc -b + eslint + vite build, zero warnings (the frontend has no tests)
```

## 6. Open items

- The screens come from the legacy Acutis portal: Dashboard, User Details and profile, Data Acquisition, Diocese and Parish are built (each phase's browser click-through is open); User Rights (5) and Liturgy Calendar (6, built 2026-11-12; the import is phase 7) are built too, with their browser click-throughs open; see `Doc/Migration/ParishAcutis/MAPPING.md`.
- Liturgy Calendar: the page is not run against the live API and not clicked through (the API side is proven by `e2e-phase6.ps1`); the Import Reading button, the import stepper and the forgot / reset password pages are phase 7. The legacy `?view=` query parameter that pre-selected the Grid is not carried (the view is local state, the Calendar is the default). The shared `Fact` got a `multiline` prop and `calendarDates.ts` got `currentMonth` for this page (changed in all six apps, rule F-15). The import page added the shared `downloadBlob` (`app/utilities/downloadFile.ts`) to all six apps; the import page is not run against the live API and not clicked through.
- The shared `src/app` code is copied into every app: a change to it is made in all of them (rule F-15).
- User Rights: the page is not run against the live API and not clicked through; the first control (the Portal select) has no `autoFocus` because the shared `Select` has no such prop (a change to all six apps); after a save of the signed-in user's own role the session menu is not refetched (needs a shared session action).
- Profile (settled 2026-11-13): the account menu has a Profile entry and the header avatar shows the user's own photo (shared `AppLayout`: `appConfig.profilePath` and `appConfig.accountPhoto`, per-app fields of `app.config.ts` that this app sets to `/profile` and `Authentication/GetMyPhoto` and the other five apps to `null`; the shared hook `useAccountPhoto` fetches the photo once per user and the avatar falls back to the initials on a 404). The profile page shows the legacy read-only contact panel. Both calls (`GetProfile`, `GetMyPhoto`) are built against the contract of the audit round 1 and are not run against the live API here.
- The legacy input masks (phone, zip; the shared `TextField` has `inputFormat` since the 2026-11-16 restyle but no field of this app uses it, see the restyle item below) and Sign In as the diocese or parish administrator (Deferred, phase 7) are not built. **Grid export:** the shared `DataTable` exports CSV; in server mode a page passes `exportAll` (`load` = the module hook `loadAll...`, built on the shared `fetchAllPages`, which reads every page of the CURRENT search, sort and filters at 100 rows a page, at most 100 pages, and refuses a bigger list with a Title Case text; `onError` = `notify.failure`) so the CSV holds EVERY matching row, not only the page on screen; wired on the user, diocese, parish, diocese-user, parish-user and liturgy-reading grids (Data Acquisition has no export button). **Excel, PDF and Print of the grids (the legacy `CommonDataTable` offered them with a title, 'Printed By' and page numbers) stay Dropped pending an owner decision** (a PDF or Excel library, or a server-side export, has not been chosen). The legacy grid search was a client-side 'contains' over all columns; the new search is a server prefix match on the main columns by design (backend rule 0.28, SARGable), which is a recorded difference.
- **Page titles:** every page sets the browser tab title through the shared `usePageTitle` (called by `PageHeader` and `AuthShell`): `{Page Title} | Catholic Connect`, replacing the legacy `OptionC_CMS | {route}`.
- A parish or diocese in a country that has no states: settled in phase 5. The Diocese form already required the State only for a country with `hasStates`; the Parish form now does too (`parishSchema(isCreate, passwordRequired, statesRequired)`, the State select shown only for such a country, the state cleared when the country has none or does not hold it, `stateId` nullable in `Parish` and `ParishInput` and not sent when empty, message "State Is Required For The Selected Country."). Not run against the live API.
- `Avatar` has no `id` prop (the logo and photo previews have no id); `FileUpload` has no `autoFocus`.
- No test files, no mock data and no demo page in the app (owner instructions 2026-11-10 and 2026-11-17).
- **Unified Directory restyle rolled out (2026-11-16, owner instruction, from the `diocese` app):** the shared components, `designSystem/theme/base.css` and `public/web.config` are byte-copies of `diocese` (Platform note, "Diocese differences"), and the pages follow it: Save left of Cancel in every action bar, dialog footer and the Liturgy Reading import wizard; `FormActions variant="inline"` in the Support Data dialog, the password pages and the Change Password card (the bar variant on the form pages and User Rights); `placement="inline"` for the required note of a dialog or card; the invalid-submit toast takes the list of messages (no `join`); filters are a `FilterBar` with no card (Data Acquisition country, Parish list diocese, User Rights role and portal, Liturgy Calendar date range and view); `FormGrid cols={4}` for the account, address and contact groups; `PageHeader` is first on the dashboard; the Liturgy Reading form is a `FormSection` (title "Reading Details") so the sticky bar sits at the card edge. Left out on purpose: the `inputFormat` masks and the strict `(999) 999-9999` rule (the API accepts any phone with at least 10 digits, a free-text zip outside the United States), an open decision. `npm run check` passes.

## 7. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../Platform/frontend.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.

- Shared converters of 2026-11-19 (Diocese phase 11, rules F-15 and F-18), byte-identical with `diocese`, `parish`, `event` and `donor`: `toArray`, `flagToBoolean`, `splitList`, `valueToText`, `escapeXml` (`valueConvert.ts`), `fromUsDate`, `toUsDate`, `isIsoDateTime`, `spacedToIsoDateTime`, `isoYear` (`dateFormat.ts`), `base64ToBytes` (`fileDownload.ts`); `npm run check` passes in this app. What each does: `../Platform/frontend.md`, "Shared utilities and hooks".
- Shared `dateFormat.ts` change of 2026-11-23 (Diocese and Parish News, rule F-15): the `HAS_OFFSET` regex fixed and `localToUtcInstant` / `utcInstantToLocal` added, as in the other F-15 apps. Details: `../Platform/frontend.md`, "Shared utilities and hooks".
- Cards and page width (2026-11-16, rule F-28): the shell uses the full width and every screen is layered with `PrimaryCard` / `SecondaryCard` / `TertiaryCard` (`FormSection` and `DataTable` take a `level`); filter bars sit in a `PrimaryCard`. Shared files are identical to `parish`.
- Form controls (2026-11-17, shared in all six apps; detail in `../Platform/frontend.md`, "Form controls (2026-11-17)"): `DataTable` always puts the `actionsColumn` first (left-aligned); date, time and date-time fields open the browser picker on a click, icon at the end; `FileUpload` is one compact row with an `Avatar` `preview` (it replaces the stacked Avatar plus upload of the Diocese, Parish and User forms; the Avatar still has no `id`); Address Line 1 and 2 are two side-by-side textareas in one `FormAddressLines` row (ids `txtaAddressLine1`, `txtaAddressLine2` ...); `RichTextEditor` is restyled (this app has no rich text field). The pages are in `pages.md` (row "Form controls").
- **Shared fixes of 2026-11-18 (Event review, rule F-15, details in `../Platform/frontend.md`):** profile menu stacking and width, client-side validation shown inline only (a refused submit scrolls to and focuses the first invalid field, no toast), one reserved message line under every field, wider table search box, `TextField` `startSymbol` / `endSymbol`, dark-mode logo chip, one highlighted menu entry with `NAV_ACTIVE_FOR` in `nav.ts`, Title Case 404 and empty title, `useUnsavedChangesGuard` / `UnsavedChangesDialog`.
- **Choice group (2026-11-19, shared, details in `../Platform/frontend.md`):** the `CheckboxGroup` / `RadioGroup` legend is 15px with a larger bottom margin and an inline option row is 36px high and centred.

- **CFR Sync pages (2026-11-23, phase 10):** `modules/cfr-sync` holds the two pages `/cfr-sync-diocese` (menu feature 10) and `/cfr-sync-parish` (feature 11) over one shared view parameterised by kind (`CFR_SYNC_KINDS`); per-app registrations only: two `NAV_ITEMS` entries (`app/components/layout/nav.ts`) and `...cfrSyncRoutes` (`app/routes/index.tsx`); no shared file changed, `apiRoutes.ts` needs no entry (`apiPath('parishAcutis', 'CfrSyncDiocese' | 'CfrSyncParish', action)`). Read/Write is read with `useFeatureAccess` on the route of each page. The run is looped on the client in batches of 25 rows (`runCfrSyncLoop`). `npm run check` passes (the app has no test runner, rule F-7, so the loop and the status mapping are not unit tested); the pages are not clicked through and not run against the real CFR. Detail in `pages.md`.
- **CFR App Switcher files (2026-11-20, shared, byte-identical, details in `../Platform/frontend.md`, "CFR App Switcher widget"):** `app/utilities/cfrSession.ts`, `AppSwitcherSlot.tsx` (in `AppLayout`), the optional `VITE_CFR_APP_SWITCHER_SCRIPT_URL` / `VITE_CFR_LOGIN_URL` in `config/env.ts`, the CFR keys cleared by `logout` and the CFR login target of Sign Out and of the 401. This app sets neither variable, so the icon never renders and its env files still hold only `VITE_API_BASE_URL`; `npm run check` passes.
