---
name: frontend-architecture-map
description: How the Catholic Connect frontend (six apps, one per API, under Source/Frontend/{kebab}) is built today - stack, folder layout, data layer, auth, routes, environments, component library, tooling and open items. Read it before changing or extending the frontend.
---

# Catholic Connect Frontend Architecture

Apps: one per backend API under `Source/Frontend/{kebab}` (section "One app per API"), all the same code base (Vite + React 19 + TypeScript strict). Paths below are relative to an app folder. Modelled on the SDB World Grant frontend (`sdbgms`), with a newer stack (TanStack Query and Table, sonner, light/dark tokens).

## One app per API

Every backend API has its **own frontend app**: the shared app code plus that API's own module, so each can be built, run and deployed on its own. There is no all-in-one app. The apps were created as copies of one another; **`parish` is the reference app** for the shared code (it has every piece, including a real module), and a new API app is created from `donor` (a placeholder app; `diocese` now has real modules), see the `microservice-scaffold` skill.

| App folder | API | `API_PREFIX` key | Dev port | Module of the app | Notes |
|---|---|---|---|---|---|
| `Source/Frontend/parish-acutis` | ParishAcutis | `parishAcutis` | 5181 | sign-in against the API, the Acutis menu; User Details (`/user-details`), Profile (`/profile`), Data Acquisition (`/data-acquisition`), Diocese Details (`/diocese-details`), Parish Details (`/parish-details`) and User Rights (`/user-rights`) are built, the other menu page (Liturgy Calendar) is "Coming Soon" until its migration phase | `../../ParishAcutis/frontend/SKILL.md` |
| `Source/Frontend/event-acutis` | EventAcutis | `eventAcutis` | 5182 | placeholder `/event-acutis` | `../../EventAcutis/frontend/SKILL.md` |
| `Source/Frontend/diocese` | Diocese | `diocese` | 5183 | `/diocese`, `/vicariates`, `/parishes`, `/mission-parishes` | `../../Diocese/frontend/SKILL.md` |
| `Source/Frontend/parish` | Parish | `parish` | 5184 | sign-in against the Parish API, the role's menu; User Rights (`/user-rights`), Data Acquisition (`/data-acquisition`), General Settings (`/general-settings`), My Profile (`/profile`, from the dashboard), Diocese (`/diocese`), Vicariate (`/vicariate`), Parish (`/parish`, `/edit-parish`), Mission Parishes (`/mission-parishes`, `/add-mission-parish`, `/edit-mission-parish`) and Our Pastors (`/our-pastors`) are built, the other menu pages are "Coming Soon" until their migration phase | `../../Parish/frontend/SKILL.md` |
| `Source/Frontend/event` | Event | `event` | 5185 | placeholder `/events` | `../../Event/frontend/SKILL.md` |
| `Source/Frontend/donor` | Donor | `donor` | 5186 | placeholder `/donors` | `../../Donor/frontend/SKILL.md` |

**What differs between one API app and another:** `app/config/apiRoutes.ts` (only its own key), `app/components/layout/nav.ts` (Dashboard, its own module, Components), `app/routes/index.tsx`, `app/config/app.config.ts` (`moduleTitle`), `modules/dashboard` (its own data, or an empty state), `modules/placeholder`, `index.html` (tab title), `package.json` and `package-lock.json` (name `catholic-connect-{kebab}-web`) and `vite.config.ts` (port). The `diocese` app still carries its prototype services under `app/services` and `app/types` (`dioceseService`, `parishService`, `missionParishService`, `vicariateService`); the prototype parish data of the `parish` app was removed on 2026-11-11 with the parish profile module of its migration phase 2.

**Everything else under `src/app`, `src/designSystem`, the tests and the tooling is the same copy in every app.** The cost of separate apps is duplication, so a change to shared code is made in **all six** apps in the same change (rule F-15) and each app is checked with `npm run check`. To see drift, compare the shared files of every app with `parish` (everything under `src` except the files listed above), they must be byte-identical. Dev ports follow the API port + 100 (5081 -> 5181).

## Stack

React 19, TypeScript ~6, Vite 8, Tailwind CSS 4 (CSS tokens, `.dark` class), React Router 7 (data router, lazy routes), TanStack Query 5 (server state), TanStack Table 8 (data table; v9 exists but is not adopted), react-hook-form + zod 4 (forms), zustand (session, theme), axios (one client), sonner (toasts), recharts, lucide-react, date-fns, Vitest + Testing Library.

## Layout

```
src/
  app/            shared code, never feature-specific
    api/          unwrapEnvelope (ResultArgs, PagedResult, PageQuery, errorMessage)
    config/       env (zod-validated), apiRoutes, httpClient, queryClient, app.config
    components/   ui, form, dataTable, layout, charts, feedback  (each has an index.ts barrel)
    hooks/ stores/ services/ types/ utilities/ routes/
  public/web.config   IIS cache headers and single-page-app rewrite of the release (F-26), identical in all six apps
  designSystem/theme/   theme.css (tokens), base.css
  Brand (2026-11, light by default; a saved dark choice still works): `theme.css` neutrals follow the brand sheet and defines the font roles (`font-sans` Inter, `font-heading` Public Sans, `font-display` Merriweather; change a family there only, fonts come from `@fontsource-variable` imported in `main.tsx`). `BrandLogo` (layout) shows the church mark `src/assets/brand/logo-icon.png` (transparent) with the name as live text, so it works in light and dark (the only logo in the UI); every colour in a shared component needs a `dark:` counterpart; `public/favicon.svg` is the church icon. `AuthShell` is the split sign-in layout; readable sizes for an older audience (fields 44 px tall with 16 px text, `--fg-subtle` at AA contrast, primary button `primary-700`); field rule: every single-line field has a start icon (`TextField` picks one by input type, `NativeSelect` and `Select` take `startIcon`, `startIcon={null}` opts out), and the sign-in page (headline, three value points, Forgot Password link to `/forgot-password`, a placeholder page until the API has a reset, footer links from `appConfig.supportLinks`, empty until the production URLs are set) shows no prototype panel; fields are 36 px (`size="lg"`, 48 px, on the sign-in page) and buttons get their size from padding and line height (sm 28, md 36, lg 48 px) with a transparent 1 px border so every variant is the same height (a password field warns when Caps Lock is on; `action` puts a control, such as the Forgot Password link, on the message line under the field), a 401 stores the API message (`utilities/sessionNotice.ts`) and the sign-in page shows it once as "Session Expired"; dark tokens are a charcoal-navy (page `#161a29`), light is the default and dark is a user choice; a field takes its background from `--field` (white, or an inset darker than the card in dark), which also repaints browser autofill, and the sign-in button reads "Signing In…" while busy; `WelcomeBanner` (greeting on a dashboard), the sidebar groups the static menu by `section` in `nav.ts` (Overview, Organization) and the `/components` demo page has no menu entry (open it by URL), `AppFooter` (copyright, plus the `appConfig.supportLinks` when set) closes the app shell and the sign-in pages, `DataTable` is a bordered grid with compact cells (px-3 py-2), zebra rows (every second row tinted), a lavender hover and a normal-case bold header in the body size; every button has an icon (Save, Cancel `X`, Sign In `LogIn`, Discard `Undo2`, Try Again `RotateCcw`, Confirm `Check` or `Trash2`), charts have a screen-reader table and show the total in the donut, a change-vs-previous tooltip and labelled bars, `StatCard` (`tone` colours the icon tile), `Card` (rounded-2xl) and the sidebar (active pill, lavender wash) follow the mockup. Applied to parish, diocese and parish-acutis only; event, event-acutis and donor keep the old look, so their shared files differ from parish (deviation from F-15 until the brand is rolled out).
  modules/{feature}/    index.ts, pages/ (+ partials/), types/, utils/, validators/, services/, hooks/, routes/index.tsx (F-1)
  mocks/                the shared prototype files only (auth, messages, showcase); no feature mock
```

Aliases: `@app`, `@designSystem`, `@modules`, `@mocks`, `@assets`.

## Data layer

Page -> module hook (TanStack Query) -> the feature's own service (`modules/{feature}/services`) -> `httpClient` -> gateway `http://localhost:5080/{prefix}/api/v1/{Controller}/{Action}` (`apiPath()`). A service unwraps the `ResultArgs` envelope with `unwrapEnvelope`, which returns an `ApiResult` (`data`, `statusCode`, `statusMessage`): a service never drops the API's message. Failures are `ApiError`; `errorMessage(error)` gives the field errors of a 400, else the API's `statusMessage`, else the transport error text. A service chooses mock or API by `env.useMockApi` (the only branch; delete `src/mocks` to retire it). In mock mode the mock answers in the envelope shape with the backend's own texts (`mocks/messages.ts`: "Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", "No Record Found.", "Unauthorized Access."), and reference lists such as the parish form's dioceses come from a service method (`parishService.options()`), never from a page importing mock data. A query hook unwraps `ApiResult.data` with `select`; a mutation returns the `ApiResult` so the page can show its message.

## API usage per service (keep in step with the service notes)

One row per backend service. What a service has in the app (module, pages, routes, service, types, mock data, gaps) is its own `frontend/SKILL.md`; **this index only names the state**, so a change is made in both places (rule 1 of `.claude/architecture/README.md`). The gateway key of every service is in `src/app/config/apiRoutes.ts` (`API_PREFIX`).

| Service | `API_PREFIX` key | In the app today | Own notes |
|---|---|---|---|
| `ParishAcutis` | `parishAcutis` | own app `parish-acutis`: sign-in (`Authentication/SignIn`, `appConfig.authApi`), menu from the API; each module owns its types, validators, services and hooks (F-1): `modules/users` (`/user-details`, `/add-user-details`, `/edit-user-details`; also the country / state lookups), `modules/profile` (`/profile`), `modules/data-acquisition` (`/data-acquisition`: node tabs, server-bound grid, add / edit dialog, delete), `modules/dioceses` (`/diocese-details`, `/add-diocese-details`, `/edit-diocese-details`, `/diocese-users`: server-bound list, multipart form with the administrator account and the logo, read-only users list), `modules/parishes` (`/parish-details`, `/add-parish-details`, `/edit-parish-details`, `/parish-users`: server-bound list with a diocese filter, multipart form with the administrator account, the logo and, on an add, the pastor and clergy, read-only users list; the State is required only for a country that has states), `modules/user-rights` (`/user-rights`: portal, searchable server-bound diocese and role selectors, the menu tree as a client-mode grid with Read/Write, Read Only and Deny radios and the parent-to-children cascade, Cancel and Save); the edit and users pages read the record id from `location.state` (F-22); the other menu route (Liturgy Calendar) is "Coming Soon" | `../../ParishAcutis/frontend/SKILL.md` |
| `EventAcutis` | `eventAcutis` | own app `event-acutis`, placeholder route | `../../EventAcutis/frontend/SKILL.md` |
| `Diocese` | `diocese` | own app `diocese`: real sign-in, `modules/diocese` (`/diocese`) + `dioceseService`, `modules/vicariates` (`/vicariates`) + `vicariateService`, `modules/parishes` (`/parishes`, profile `/parishes/:id`) + `parishService`, `modules/mission-parishes` (`/mission-parishes`) + `missionParishService`; other menu routes are "Coming Soon" | `../../Diocese/frontend/SKILL.md` |
| `Parish` | `parish` | own app `parish`: real sign-in through the Parish API (`appConfig.authApi = 'parish'`, `VITE_DATA_SOURCE=api`), the menu of the role from the API (`Parish.ModuleFeature`); `modules/user-rights` (`/user-rights`: the Role select, the menu tree grid with Read/Write, Read Only and Deny radios, the Source column, the parent-to-children cascade, Cancel and Save), `modules/data-acquisition` (`/data-acquisition`: a tab per support list, the Song Category and Blogs & Forums tabs following the menu, server-bound grid with a study level filter for programs, add / edit dialog, delete), `modules/general-settings` (`/general-settings`: the Prefix Settings form with the Automated Format / Enter Manually radio, the Registration Link switch, the Banner Images card with `ImagePreview` tiles, multi-file upload sent one file per request and delete), `modules/profile` (`/profile`, from the dashboard's "My Profile" button: the photo with upload and remove, the account read only, the Contact Details dialog with the country and state selects and the "same as mailing" switch, the change password card), `modules/church-profile` (`/diocese`, `/vicariate`: read-only cards of `Fact`s with the counts as `StatCard`s; the parish without a vicariate shows the API's message as an empty state), `modules/parish-profile` (`/parish`: the parish with its logo, names, clergy and mission parishes, Edit for a Read/Write role; `/edit-parish`: the multipart form with the vicariate, pastor and clergy selects, the logo upload with Remove / Keep Logo, the State select only for a country with states), `modules/mission-parishes` (`/mission-parishes`: server-bound grid, Add, Edit, Delete with `ConfirmDialog`; `/add-mission-parish`, `/edit-mission-parish` with the id in `location.state`: the Id field only when the diocese does not generate codes, the main parish's country and state as defaults), `modules/our-pastors` (`/our-pastors`: the pastor and clergy in a client-mode grid); every other menu entry a "Coming Soon" page (`modules/placeholder`, 63 paths) until its migration phase; the dashboard is an empty state until phase 13 | `../../Parish/frontend/SKILL.md` |
| `Event` | `event` | own app `event`, placeholder route `/events` | `../../Event/frontend/SKILL.md` |
| `Donor` | `donor` | own app `donor`, placeholder route `/donors` | `../../Donor/frontend/SKILL.md` |

## Auth

`useSession` (zustand, persisted) holds the token, the user, the roles and the menu the API sent with the session; `httpClient` sends the bearer token and signs out on a 401; `RequireAuth` guards routes. `authService` signs in through the API named by `appConfig.authApi` (app-specific): the `diocese` app signs in through the Diocese API (`Authentication/SignIn`, `SwitchRole`), the `parish-acutis` app through the ParishAcutis API and the `parish` app through the Parish API (since 2026-11-11); the other apps have `authApi: null`, so only mock mode can sign in there. The session user carries the ids the API sent (`dioceseId` / `dioceseName`, and for a parish-portal user `parishId` / `parishName`, `types/session.ts`); the header's Organization shows the parish name when there is one, else the diocese name. The layout (`AppLayout`) shows the API's menu grouped by `buildNav` (`app/components/layout/navTree.ts`, icons by name in `navIcons.ts`) and offers the other roles of the user in the account menu; with no menu it shows the app's static `nav.ts`. `useFeatureAccess(route)` gives `canRead` / `canWrite` from the menu so a page hides controls (full access when there is no menu); the API checks every right again. In mock mode any email and a password (any email, password of 8+ characters).

## Components

`ui` (Button, Badge, Card, Modal/drawer, ConfirmDialog, Tabs, MenuDropdown, Alert, Stepper...), `form` (TextField, TextareaField, NativeSelect, Select/MultiSelect, Checkbox/Radio/Switch groups, TagInput, FileUpload, DateRangeField, `FormRequiredNote` and `Form*` react-hook-form bindings in `bound.tsx`), `dataTable` (`DataTable` client or server mode, sort, search, paging, column menu, selection, CSV export, `actionsColumn`), `layout` (AppLayout, Stack/Row/Grid/Text/Heading primitives, PageHeader, StatCard, `Fact`: one label over its value for a read-only details card, `-` when empty), `calendar` (`MonthCalendar`: a controlled month grid of `CalendarEvent`s with Previous Month / Today / Next Month, "+N More", `weekStartsOn`, `loading` skeletons, `onEventClick` / `onDayClick`; dates are plain 'yyyy-MM-dd' text built from year, month and day numbers, never `new Date('yyyy-MM-dd')`; the helpers in `calendarDates.ts` are unit-tested; no calendar package), `charts`, `feedback/notify`. The `/components` page shows them all (the Calendar tab takes its events from `mocks/showcase.ts`). Added to all six apps, byte-identical (F-15).

`PageHeader` is the title row (`title` on the left, `actions` on the right of the same row, F-25); `breadcrumbs` (above) and `description` (below) remain for older callers. `FormRequiredNote` renders "* Indicates A Required Field" (F-21.4); it knows nothing of a feature.

## Control ids (rule F-20)

Every interactive shared control takes an optional `id` and forwards it to the real element (never a wrapper `div`); without one a component keeps its `useId` fallback. `Form*` bindings pass `id` through with the rest of the props. Ids are deterministic: the caller's id, or the caller's id plus a fixed suffix (and, where the identity is the point, a PascalCase value).

| Component | Ids |
|---|---|
| `Button`, `IconButton`, `TextField`, `TextareaField`, `NativeSelect`, `Checkbox`, `Switch` | `id` on the element (`TextField` password toggle `{id}Toggle`) |
| `Select` / `MultiSelect` (`OptionPicker`) | button `{id}`, search `{id}Search`, clear `{id}Clear`, option `{id}Option{Value}`, chip remove `{id}Remove{Value}` |
| `CheckboxGroup`, `RadioGroup`, `SegmentedControl` | fieldset / group `{id}`, each option `{id}{Value}` (or `Option.id`) |
| `TagInput` | box `{id}`, remove `{id}Remove{Tag}` |
| `FileUpload` | file input `{id}`, browse `{id}Browse`, remove `{id}Remove{FileName}` |
| `DateRangeField` | fieldset `{id}`, inputs `{id}From` and `{id}To` |
| `ImagePreview` (a framed image tile with a caption line and optional actions; `aspect` banner, square or photo; a placeholder without a source, a spinner while `loading`) | figure `{id}` |
| `Form`, `FormSection`, `FormRequiredNote`, `Text`, `Heading`, `PageHeader`, `Fact` | `id` on the form, fieldset, note, text, heading, title, fact value |
| `Modal`, `ConfirmDialog` | dialog `{id}`, `{id}Close`; confirm dialog `{id}Cancel` and `{id}Confirm` |
| `Tabs` | strip `id`, each `TabItem.id` |
| `MenuDropdown` | open menu `id`, each `MenuItemDef.id` |
| `DataTable` `id="tblUsers"` | table `tblUsers`, search `tblUsersSearch`, columns button `tblUsersColumns`, CSV `tblUsersExport`, sort button `tblUsersSort{Column}`, column check `tblUsersColumn{Column}`, row `tblUsersRow{rowId}`, row check `tblUsersRow{rowId}Select`, select all `tblUsersSelectAll`, pagination bar `tblUsersPagination`, page size `tblUsersPageSize`, buttons `tblUsersFirst`, `tblUsersPrevious`, `tblUsersNext`, `tblUsersLast` |
| `actionsColumn` | trigger `{tableId}Row{rowId}Actions`, menu `{tableId}Row{rowId}Menu` (the table id travels in the table `meta.tableId`), items from `MenuItemDef.id` |
| `MonthCalendar` `id` | `{id}Previous`, `{id}Today`, `{id}Next`, `{id}Day{yyyy-MM-dd}`, `{id}Event{eventId}`, `{id}More{yyyy-MM-dd}` |
| `AppLayout` | `lnkSideBrand` / `lnkMobileBrand`, `lnkSideNav{Path}` / `lnkMobileNav{Path}` (dashboard `Home`), `ibtnOpenMenu`, `ibtnCloseMenu`, `ibtnToggleTheme`, `btnAccountMenu`, `menuAccount`, `menuItemSignOut`, `menuItemSwitchRole{roleId}` |

## Shared utilities and hooks (rules F-18, F-19)

`src/app/utilities`: `cn`, `format` (currency, compact, initials), `dateFormat` (`formatDate`, `formatDateTime`, `toInputDate`, `todayIsoDate`, `isoDatePart`, `isFutureIsoDate`), `valueConvert` (`toPositiveInt`, `idToText`, `emptyToUndefined`, `toNumberOrUndefined`, `joinFilled`: the filled parts on one line or `-`, `toPascalCase`), `fileSize` (`bytesToMegabytes`, `megabytesToBytes`, `formatFileSize`), `formErrors` (`collectFieldErrorMessages`: the messages of the invalid fields of a react-hook-form submit, nested errors flattened, for the invalid-submit toast), `multipart` (`toFormData` and the `FormValue` type: the multipart body of a save, empty values left out, a File as a part, an array repeated per element). Every converter is pure and safe for `null`, `undefined` and blank input (never throws). A date travels as `yyyy-MM-dd` text; `isoDatePart` reads the text and never shifts it by a time zone.

`src/app/hooks`: `useClickOutside`, `useDebounce`, `useDisclosure`, `useFeatureAccess`, `useObjectUrl(blob)` (an object URL set in an effect and revoked on change or unmount, safe in strict mode) and `useClearStaleValue(isStale, hasValue, clear)` (clears a dependent select whose value no longer belongs, such as a state after the country changed).

## Release (rule F-26)

`public/web.config` (IIS, copied into `dist`): `Cache-Control: no-cache` for everything by default (so `index.html` and the fallback always revalidate), `public, max-age=31536000, immutable` under `/assets` (Vite hashes the names; `vite.config.ts` sets no output file names, keep `[hash]` if one is ever set), and a rewrite of every request that is not a file, a folder or under `/assets` to `/index.html`. No secret and no `/api` rule: the gateway serves the API. Another host needs the same three rules in its own syntax.

## Loaders and server-side lists (rules F-13, F-14)

One set of loaders: `PageSpinner` (route change through `AppLayout` and the router `HydrateFallback`, a whole page), `Skeleton` (cards, stat tiles, table rows), `Button` / `ConfirmDialog` `loading` (forms, sign-in until the next page has loaded, mutations) and `DataTable` `loading` (every fetch of a list). Lists that can grow are bound on the server: `DataTable` `server` prop, `PageQuery` out, `PagedResult<T>` in (same shape as backend `PagedQueryDTO` / `PagedResult<T>`), debounced search, `keepPreviousData`. The Parish list is the reference implementation.

## Messages and toasts (rule F-11)

The UI writes no message text. A toast is `notify.{type}(pageTitle, apiMessage)`; in practice `notify.result(pageTitle, result)` for a successful call and `notify.failure(pageTitle, error)` for a failed one pick the type from the status code (2xx success, 4xx warning, 5xx and no answer error). A form shows a refused save in `<Form error errorTitle>` and a page shows a failed load in an `Alert` titled with the page title. The toast title is the page title ("Parish Details"); the message is the API's `statusMessage` verbatim ("Saved Successfully.", "Updated Successfully.", "Deleted Successfully."), and the type follows the status code. The API guarantees a clear message on every outcome (`backend-api-standards` rule 0.27, shared texts in `ErrorMessages`).

Control labels, button text, tab and menu labels, column headers and page titles are Title Case (rule F-12); they were audited and corrected on 2026-11-06 (icon-button labels, aria-labels, card, section, dialog and alert titles included).


## Rules in force

Pages in `src/modules` compose components only: no `className`/`style`, no raw HTML element (ESLint `no-restricted-syntax`, error). Zero warnings, `no-explicit-any`, no lint suppression. Business rules stay on the server; zod is a preview.

## Environments and commands

Vite mode = environment (`.env.development`, `.env.staging`, `.env.live`; public values only). Dev ports 5181 to 5186 (see "One app per API"); install dependencies in each app (`npm install`). `npm run dev | build | check | test | lint`. `check` = tsc + eslint + vitest + build.

## Open items

Fixed 2026-11-10 in all six apps (identical files, test added to `DataTable.test.tsx`): `DataTable` no longer calls `onRowClick` for a click that lands on a control inside the row (button, link, input, select, textarea, menu, menu item), so the `Row Actions` menu and a row checkbox do not trigger the row click. It was found while building the Diocese pages of `parish-acutis` (the `UserListPage` navigated while its menu opened).

The shared code is duplicated in six apps and nothing keeps the copies equal (no workspace, no sync script): a change to `src/app` must be applied by hand to all of them (F-15); consider a monorepo workspace or a shared package if this becomes costly. Token issuing for the apps other than `diocese` (backend); in those apps the sign-in API branch still throws a developer note (no backend call exists); real endpoints of every API; in the `diocese` app every module not yet migrated (see its note) and in the other apps every module except parishes is a "coming soon" placeholder; no e2e tests; TanStack Table v9 migration; rich text editor and date picker popovers (native date inputs today); the apps were verified by typecheck, lint, tests and build, not yet clicked through in a browser.
