# Congregation Service - Frontend

> **Scope:** The Congregation frontend app (Source/Frontend/congregation, dev port 5187) - its own copy of the Catholic Connect React app, wired to the Congregation API (gateway prefix /congregation): what it contains, how it is run and what is still open. Read it before building a page, hook or service for the Congregation portal; update it in the same change.

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-28) is `.claude/architecture/Platform/frontend.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it calls is `backend.md` and `endpoints.md` next to this file.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/congregation` (one of the API apps: the shared app code plus this API's own modules) |
| Package | `catholic-connect-congregation-web` |
| Dev server | `http://localhost:5187` (`npm run dev`, strict port) |
| API | `Congregation` through the gateway: `API_PREFIX.congregation = 'congregation'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('congregation', '{Controller}', '{Action}')` -> `/congregation/api/v1/{Controller}/{Action}` |
| Sign-in | `app.config.ts` `authApi: 'congregation'` (the shared `authService` calls `Authentication/SignIn`; the RC6 `authController` setting was removed), `profilePath: '/profile'`, `accountPhoto: null` (initials), `navLayout: 'side'`, `moduleTitle: 'Congregation'` |
| Backend | `Source/Backend/src/Services/Congregation`, port 5087 |
| History | built in RC6 / RC7 (2026-11-20) against the Diocese portal controllers (`/diocese`, `Congregation` scheme, a static menu per role, its own copy of the shared code outside rule F-15); moved to the Congregation API and brought into rule F-15 in RC10 (2026-11-23) |

## 2. What the app contains

**In `pages.md` next to this file: the modules, pages, routes and the API calls of each. Open it when you add or change a page, a route or a service call; a change of that kind is made there.**

## 3. Rules this app follows

- **Rule F-15 since RC10:** the shared code (`src/app`, `src/designSystem`, tooling) is byte-identical with the reference app `parish`, except the per-app files `index.html`, `package.json` / `package-lock.json` (name), `vite.config.ts` (port 5187), `src/app/config/{apiRoutes,app.config}.ts`, `src/app/components/layout/nav.ts` (per-app, now only `NAV_ITEMS` and `PORTAL_PATHS`), `src/app/routes/index.tsx`, plus one extra per-app hook `src/app/hooks/usePortalRole.ts`. A shared change is made in every API app in the same change.
- **The menu comes from the server**, like `parish`: the sign-in and `Authentication/GetSession` answers carry `menu` (`Congregation.ModuleFeature` with the role's right in `Congregation.ModuleRight`), grouped by the shared `buildNav`; `NAV_ITEMS` (Dashboard only) is the fallback when no session menu is stored. The static `menuForRole` of RC6 / RC7 is gone.
- A page shows controls by the right of the role (`useFeatureAccess(PORTAL_PATHS.x)`) and by `usePortalRole()` (`isProvincial` / `isLocalSuperior` from the stored `user.roleId`, 1 Provincial, 2 Local Superior; `congregationName`, `congregationType`, `houseId` from `Authentication/GetSession`, read once per user, `staleTime: Infinity`); the API checks every right and the Provincial rule again. A toast is titled with the page title and shows the API's message unchanged (F-11).
- Routes and field names follow the real controllers (`endpoints.md`); ids travel in the query string to the API and, between screens, in `location.state` (F-22). Lists are bound on the server (`PageQuery` / `PagedResult<T>`, F-14).
- **Add and edit are pages, never dialogs (owner instruction 2026-11-26):** every add / edit form is a route-level `{Feature}FormPage` (`/add-{feature}`, `/edit-{feature}`, the id in `location.state`), with `FormActions` (Save, then Cancel), the required-field note, `Form dirty` (the unsaved-changes guard) and the page title as the toast title; a refused save shows in `<Form error>`. Converted on 2026-11-26: House, Work (replaced by Institution in Institutions IN1, 2026-12-01), User (Invite / Edit Local Superior), Propose Parish, Assignment, Absence and Formation Stage (`pages.md`). Dialogs stay only for one-step actions and read-only views: End Assignment, Record Return, Transfer Member, the diocese View (`PresenceDetailModal`) and every `ConfirmDialog`. `MemberFormPage` now passes `dirty` / `submitting` to `Form` too.
- `.env.*` follow the layout of `parish` (`.env.pilot` added in RC10 with the `dev:pilot` / `build:pilot` scripts) but set only `VITE_API_BASE_URL`: not the `VITE_CFR_*` keys and not the `VITE_CATHOLIC_CONTENT_WIDGET_*` keys that the shared `config/env.ts` reads as optional, so neither the CFR App Switcher nor the Catholic Content widget renders (`../Platform/frontend.md`, "Environments and commands"). The shared `app/components/integrations` (`CatholicContentWidget`) is present and unused.

**Re-sync with `parish` at the merge of `dev` (2026-11-23).** Dev changed about 140 shared files in `parish` (Font Awesome icons instead of `lucide-react`, the `formControls` library replacing `components/form`, `buttons`, `tooltips`, table borders, export controls, `package.json`). Every shared file of this app was copied from `parish` again (136 files changed, the old `components/form` folder removed) and is byte-identical to it; the per-app files kept their own content with dev's changes merged in (`index.html` light colour scheme, `vite.config.ts` code-splitting groups on port 5187, `app.config.ts` `pagePreview: null`, `package.json` / `package-lock.json` = parish's with the app name, `nav.ts` Font Awesome icons and `NAV_ACTIVE_FOR`). The modules moved to the new APIs (`InputField`, `FileDropzone`, `FormFileDropzone`; `CalendarX` -> `CalendarCheck`, `UserX` -> `UserMinus`). `npm ci` and `npm run check` pass.

## 4. Run

```powershell
cd Source/Frontend/congregation
npm install
npm run dev         # http://localhost:5187 (run the Congregation API :5087 and the gateway :5080)
npm run dev:pilot   # the pilot environment (`.env.pilot`); `npm run build:pilot` builds it
npm run check       # tsc -b + eslint + vite build, zero warnings (the frontend has no tests); passes after RC10
```

## 5. Open items

- **Header showed "All Congregation" (RC10, 2026-11-23), settled 2026-11-23 (QA pass):** the shared `AppLayout` header shows `parishName ?? dioceseName ?? "All {moduleTitle}"`; the Congregation API now sends the congregation name as `user.dioceseName` in `SignIn` and `GetSession` (`SessionUserResult.DioceseName`), so the header shows the congregation without a shared change. A session stored before the change shows the old text until the user signs in again (`../Platform/frontend.md`).
- **QA pass (2026-11-23):** the sortable columns Type (Houses, Works) and Since (Formation) now send the sort keys the procedures accept (`type`, `since`); the Assignments list shows the diocese's note (`approvalNote`, "Diocese Note"); the Formation, Assignments and Away & Abroad tabs of Member Details show Add / Edit / Delete by their own feature's right (not the Members right); the dashboard hides its count tiles when the call fails (the alert stays).
- **F-15 drift (found 2026-12-02, Institutions IN2, open):** the shared code of this app is no longer byte-identical with `parish` (14 shared files differ and 13 `parish` files are missing; `../Platform/frontend.md`, Open items), so section 3 "Rule F-15 since RC10" does not hold today. Re-sync it with `parish` in a change of its own and run `npm run check`.
- **Institutions IN4 / IN5 (2026-12-02 to 04):** `congregation/institutions/reports/InstitutionReportPage.tsx` (`/institution-report`, opened by View Report on the Institutions list) and `InstitutionComplianceReportPage.tsx` (`/institution-compliance`, opened from the report); `NAV_ACTIVE_FOR` (per-app `nav.ts`) keeps Institutions highlighted on both; the dashboard gained the Institutions tiles (`StatCard`, only with the right on `/institutions`). No new menu entry (feature 8). `npm run check` passes (2026-12-04). Open: not clicked through; the API answers 500 for both controllers until the host registers the DPCommon report and compliance services (`backend.md` section 3); scripts 734 and 750 not applied.
- No Reports page yet: `Report/*` exists in the API, the menu feature 14 is inactive (`IsActive` 0) until the page is built.
- Not clicked through in a browser by the owner after RC10 (`npm run check` and the API e2e only).
- **Institutions IN1 (2026-12-01):** `congregation/works` replaced by `congregation/institutions` (`pages.md`), `PORTAL_PATHS.institutions`; the assignment form offers kind 2 Institution (server-searched institution select + Job Role select); `npm run check` passes. Open: no institutions import page (IN28); not clicked through in a browser; the API scripts 699 to 717 are not applied, so the pages cannot be run against the development database yet.
- **F-15 drift (open, recorded 2026-12-02):** `src/app/components/formControls/bound.tsx` is behind `parish` (no `FormSwitch` `fieldAligned`, no `FilterBar fit` width on `Select`, both of 2026-11-26); `../Platform/frontend.md`, Open items, "F-15 drift in `congregation` and `seminary`".

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../Platform/api-usage.md` (the row of this app), `../Platform/frontend.md` (the app row) and, for a change to the shared code, the same change in every other app and its note.

- 2026-11-30: phone, zip, fax and email fields follow the shared contact-field rule (`inputFormat`, matching validator, defaults through `@app/utilities/inputFormat`); here the zip check is unconditional. Details: `../Platform/frontend.md`, "Contact fields".
- 2026-11-30: shared `InputField` password toggle fixed and `fieldAligned` checkboxes on the account flags; see `../Platform/frontend.md`, "Password toggle and field-aligned checkboxes".
- 2026-12-02: shared `RadioGroup` / `FormRadioGroup` `fieldAligned` prop (`RadioGroup.tsx` byte-identical with `parish`, the same edit in this app's older `bound.tsx`); no page of this app uses it yet. See `../Platform/frontend.md`, "Field-aligned radio groups".
- Button row (2026-12-01, owner instruction): Member Details uses the shared `ButtonNavbar` (`navMemberDetails`, icon at the end of each label, `TAB_ICONS`) instead of `Tabs`; the button ids (`tabMember...`) are unchanged.
