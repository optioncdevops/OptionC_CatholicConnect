# Parish Service - Frontend

> **Scope:** The Parish frontend app (Source/Frontend/parish, dev port 5184) - its own copy of the Catholic Connect React app, signed in through the Parish API (gateway prefix /parish) with the role's menu from the API, the modules of migration phases 1 to 7 (administration, church profile, people, staff and institutions, the sacramental registers, notifications, registrations and the public registration page, councils, associations, communities, base communities, programs and activities) and the "Coming Soon" placeholder module for the pages not migrated yet. Read it before changing the parish pages; update it in the same change.

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-27) is `.claude/architecture/Platform/frontend.md` and `.claude/skills/frontend-standards/SKILL.md`; the API is `backend.md` next to this file; the migration that drives the pages is `Doc/Migration/ParishPortal/` and `.claude/phases/Parish/`.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/parish` (one of the six API apps: the shared app code plus this API's own modules; **the reference app for the shared code**, F-15) |
| Package | `catholic-connect-parish-web` |
| Dev server | `http://localhost:5184` (`npm run dev`, strict port) |
| API | `Parish` through the gateway: `API_PREFIX.parish = 'parish'` in `src/app/config/apiRoutes.ts` (the only key this app has); the env files set only `VITE_API_BASE_URL`: `.env.development` `http://localhost:5080` (the gateway, `--launch-profile http`), `.env.staging` and `.env.live` with the placeholders `https://staging.example.org` / `https://api.example.org` (to be replaced before a deployment), `.env.pilot` `https://chms-api.newoptionc.com` (`npm run dev:pilot`, `npm run build:pilot`), `.env.example`, and a git-ignored `.env.local` for one machine |
| Sign-in | `appConfig.authApi = 'parish'` (`src/app/config/app.config.ts`): the shared `authService` calls `Authentication/SignIn` and `SwitchRole` of the Parish API; `moduleTitle` is `Parish` |
| Backend | `Source/Backend/src/Services/Parish` |

## 2. What the app contains (`Source/Frontend/parish/src`)

**Moved to `pages.md` next to this file (same text, 2026-11-17, so that this note stays short): the inventory of the app's modules, pages, routes, services and types. Open it when you add or change a page, a route or a service call; a change of that kind is made there.**

## 3. Rules already met (checked 2026-11-11)

- **F-11:** every message comes from the API (`notify.result`, `notify.failure`, `<Form error>`); the sign-in page shows the API's `statusMessage` ("Invalid Email Or Password.", "Your Account Is Locked. Contact Your Administrator.", ...).
- **F-15:** the shared parish-name change of 2026-11-11 (`types/session.ts`, `services/authService.ts`, `AppLayout.tsx`), the shared `ui/ImagePreview.tsx` (a framed image tile with a caption line and actions, used for the banners), the shared `layout/Fact.tsx` (a label over its value for the read-only cards of phase 2) and the `joinFilled` converter of `utilities/valueConvert.ts` (an address on one line; added the same day) are in all six apps; `event`, `event-acutis` and `donor` keep their un-branded `AppLayout` (the known brand deviation recorded in the Platform note) with the same one-line change. Phase 6 step A (2026-11-13): `ui/IconButton.tsx` gained `badge` (a count on the corner, `99+` above 99) and `layout/AppLayout.tsx` gained `headerActions` (the app's own controls before the theme switch) in all six apps; parish, parish-acutis and diocese are byte-identical, event, event-acutis and donor got the same edits in their drifted copies.
- The route guard (`RequireAuth`) needs a token; a page outside the menu is not linked, and the API refuses every action the role has no right to (`FeatureAccessFilter`), so hiding is never the only protection.

## 4. Run

```powershell
cd Source/Frontend/parish
npm install
npm run dev      # http://localhost:5184 against the gateway (5080) and the Parish API (5084, https profile); sign in with a parish account
npm run check    # tsc -b + eslint + vite build, zero warnings (the frontend has no tests)
```

A parish account for the development database: an account with `dbo.UserDetails.ParishId`, `HasParishPortalAccess = 1` (or the parish's `AdminUserId`) and a password set with `dbo.usp_Password_Encrypt` (`Source/Database/README.md` rule 10); `e2e-phase0.ps1` shows how one is created and removed.

## 5. Open items

- The prototype `modules/parishes`, `app/services/parishService.ts`, `app/types/parish.ts` and `mocks/parishes.ts` were removed on 2026-11-11 with the phase 2 modules (settled).
- Forgot password stays a placeholder page in this app (the Parish API has no reset): the reset of the Acutis portal is in the parish-acutis app only.
- The owner's browser click-through of the sign-in, menu, role switch and "Coming Soon" pages (`.claude/phases/Parish/phase-0-foundation/TEST.md`), of the User Rights, Data Acquisition, General Settings and My Profile pages (`phase-1-administration/TEST.md`) of the Diocese, Vicariate, Parish, Mission Parishes and Our Pastors pages (`phase-2-church-profile/TEST.md`) and of the Families, Family History, Bulk Edit, Transfer, Members, Notes and Archived Members pages (`phase-3-people/TEST.md`) and of the Staff, Archived Users (Staff tab), Religious Men, Religious Women, Seminarians, Institutions and the two import pages (`phase-4-people-institutes`) is open.
- The family form has the Base Community select since phase 7 step B (P20; a family, not a member, belongs to a community, as in the legacy); the member list has no "referred" flags (they come with the sacrament and ministry phases).
- Our Pastors lists the current pastor and clergy only (the history of past pastors waits for the Diocese priest history); the Diocese page shows no diocese logo or banners (files of another service).
- The profile photo is shown on the profile page only; the shared header avatar (`AppLayout`) still shows initials, because the avatar is shared code of the six apps (a photo there is a shared change for later).
- The legacy banner upload refused images smaller than 100 x 50 pixels in the browser; the new page checks the type and size only (the API checks them again). A pixel-size rule, if wanted, belongs in the shared `FileUpload`.
- The public registration link (legacy: a read-only box with a Copy button) is shown once the online registration of phase 6 exists; the switch is saved now.
- Phase 14 (2026-11-19): the staff view of the mass request form has no first-control focus, because its first controls are the shared `RadioGroup` / `OptionPicker`, which have no `autoFocus` prop (adding one is a shared change in the six apps, rule F-15; the member view focuses `ddlChurch`). The Parish 360 View has no schools card (the schools come from the legacy OptionC Diocese API through the Diocese API only; owner decision). The owner's browser check of the menu of script 148, the role 10 member view, Mass Requests, the Mass Request Report and the 360 View is open (`.claude/phases/Parish/phase-14-owner-menu-mass-requests/TEST.md`).

- Shared converters of 2026-11-19 (Diocese phase 11, rules F-15 and F-18), byte-identical with `diocese`, `parish-acutis`, `event` and `donor`: `toArray`, `flagToBoolean`, `splitList`, `valueToText`, `escapeXml` (`valueConvert.ts`), `fromUsDate`, `toUsDate`, `isIsoDateTime`, `spacedToIsoDateTime`, `isoYear` (`dateFormat.ts`), `base64ToBytes` (`fileDownload.ts`); `npm run check` passes in this app. What each does: `../Platform/frontend.md`, "Shared utilities and hooks".
- Cards and page width (2026-11-16, rule F-28): the shell uses the full width and every screen is layered with `PrimaryCard` / `SecondaryCard` / `TertiaryCard` (`FormSection` and `DataTable` take a `level`); filter bars sit in a `PrimaryCard`. Shared files are identical to `parish`.
- Form controls (2026-11-17, reference app, shared in all six apps; detail in `../Platform/frontend.md`, "Form controls (2026-11-17)"): `DataTable` always puts the `actionsColumn` first (left-aligned); date, time and date-time fields open the browser picker on a click, icon at the end; `FileUpload` is one compact row with an `Avatar` `preview`; Address Line 1 and 2 are two side-by-side textareas in one `FormAddressLines` row (ids `txtaAddressLine1`, `txtaAddressLine2` ...); `RichTextEditor` is restyled. The pages are in `pages.md` (row "Form controls").
- **Unified Directory restyle rolled out (2026-11-16, owner instruction, from the `diocese` app):** the shared components, `designSystem/theme/base.css` and `public/web.config` are byte-copies of `diocese` (Platform note, "Diocese differences"); all modules follow it: Save before Cancel in every action bar, dialog footer and wizard (the sacrament, family and staff import pages put Confirm Import before Discard); `FormActions variant="inline"` for dialogs, the public-registration pages (inside `AuthShell`), the password card and any form with a section below it (members, staff, institutions, ministries, base communities, surveys, religious people, custom reports, connect cards with a gallery); `placement="inline"` for the required note of a dialog or card; the invalid-submit toast takes the list (no `join`, in every form and dialog); filters are a `FilterBar` with no card and sit above the table (reports, registrations, sacraments, posts, announcements, notifications, songs, data acquisition, user rights); child lists (family and institution members, staff and member notes, ministry members, mass times and places, meeting action items, survey questions, worship teams, rehearsals, schedules and roles, religious-person education and formation) are a `SecondaryCard` with the `Add ...` button in its header and a tertiary table; `FormGrid` defaults to three columns, dialogs say `cols={2}`, four short fields `cols={4}`; the Announcements "Previous Announcements" control is the shared `Switch` (its description line was dropped); `PageHeader` is first on the dashboard; required messages added to the worship item order number, the audit report years and the religious-person year of passing. Left out on purpose: the `inputFormat` masks and the strict `(999) 999-9999` rule (the API accepts any phone with at least 10 digits and a free-text zip outside the United States), an open decision. `toolbarActions` that are real actions (Print, Export To Excel, Mark All As Read, Add Comment, Add Meeting) stay. `npm run check` passes.

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a page, route, service call, type or a settled or new open item. **Also update the Platform note**: `../Platform/frontend.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
Reworks of 2026-11-14 (owner answers): R6 / P64 `modules/ministries` gained `/edit-my-ministry` (the form opened from Groups by an office bearer, the id and the API kind in `location.state`; `viaGroups` through `ministryService`, `ministryMemberService`, the hooks, `MinistryMembersCard` and `MinistryMemberDialog` sends the calls to the `MyMinistry/*` office-bearer actions and returns to `/ministry-groups`), and `modules/my-ministries` shows Edit on a card and on the detail when `canEdit` (`editTarget`); R9 / P67 the announcement, pastor message, post and connect card forms use `FormRichTextEditor` and their views `RichTextView`.

- **Shared fixes of 2026-11-18 (Event review, rule F-15, details in `../Platform/frontend.md`):** profile menu stacking and width, client-side validation shown inline only (a refused submit scrolls to and focuses the first invalid field, no toast), one reserved message line under every field, wider table search box, `TextField` `startSymbol` / `endSymbol`, dark-mode logo chip, one highlighted menu entry with `NAV_ACTIVE_FOR` in `nav.ts`, Title Case 404 and empty title, `useUnsavedChangesGuard` / `UnsavedChangesDialog`.
- **Choice group (2026-11-19, shared, details in `../Platform/frontend.md`):** the `CheckboxGroup` / `RadioGroup` legend is 15px with a larger bottom margin and an inline option row is 36px high and centred.
