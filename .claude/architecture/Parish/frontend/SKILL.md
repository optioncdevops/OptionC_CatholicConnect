---
name: parish-frontend-architecture
description: The Parish frontend app (Source/Frontend/parish, dev port 5184) - its own copy of the Catholic Connect React app, signed in through the Parish API (gateway prefix /parish) with the role's menu from the API, the modules of migration phases 1 and 2 (User Rights, Data Acquisition, General Settings, My Profile, Diocese, Vicariate, Parish, Mission Parishes, Our Pastors) and the "Coming Soon" placeholder module for the pages not migrated yet. Read it before changing the parish pages; update it in the same change.
---

# Parish Service - Frontend

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-27) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API is `backend/SKILL.md` next to this file; the migration that drives the pages is `Doc/Migration/ParishPortal/` and `.claude/phases/Parish/`.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/parish` (one of the six API apps: the shared app code plus this API's own modules; **the reference app for the shared code**, F-15) |
| Package | `catholic-connect-parish-web` |
| Dev server | `http://localhost:5184` (`npm run dev`, strict port) |
| API | `Parish` through the gateway: `API_PREFIX.parish = 'parish'` in `src/app/config/apiRoutes.ts` (the only key this app has); `.env.development` has `VITE_DATA_SOURCE=api` and `VITE_API_BASE_URL=https://localhost:5080` (the gateway) |
| Sign-in | `appConfig.authApi = 'parish'` (`src/app/config/app.config.ts`): the shared `authService` calls `Authentication/SignIn` and `SwitchRole` of the Parish API; `moduleTitle` is `Parish` |
| Backend | `Source/Backend/src/Services/Parish` |

## 2. What the app contains (`Source/Frontend/parish/src`)

| Piece | File |
|---|---|
| Sign-in, session, menu | shared: `modules/authentication` (login, forgot-password placeholder), `app/services/authService.ts`, `app/stores/sessionStore`, `AppLayout` (the sidebar is the menu the Parish API sends: `Parish.ModuleFeature` with the right of the role in the parish, grouped by `buildNav`; the account menu offers the user's other roles and signs out; the Organization box shows the parish name; since 2026-11-14 an `organizationName` of the session user (Donor API) comes first, a shared change made in all six apps) |
| `modules/auto-login` (audit round 2) | public route `/auto-login?transferId=...` (`autoLoginRoutes`, outside the signed-in layout): the landing page of "sign in as" from the Acutis portal. `AutoLoginPage` reads the single-use transfer id once from the address (memory only), removes it from the address bar and the history (replace navigation), calls `POST Authentication/ConsumeLoginTransfer { transferId }` of the Parish API (anonymous, `skipAuthRedirect`) once even under React strict mode, stores the answer exactly as the sign-in page does (`toLoginResult`, `useSession().login`), shows the shared `PageSpinner` while working and opens the dashboard; a missing id or a refused or expired transfer shows an `Alert` with the API text and a link to the sign-in page. Built to the contract; not run against the live API. |
| User Rights | `modules/user-rights/` (`/user-rights`, feature 16): the Role select (the global roles and the parish's own), the menu tree as a client-mode grid with Category / Main Menu / Sub-Menu / Source (Default or Parish) / Access (Read/Write, Read Only, Deny), the group-to-children cascade, the locked rows, Cancel and Save (`UserRight/GetRightRoles`, `GetRights`, `SaveRights`) |
| Data Acquisition | `modules/data-acquisition/` (`/data-acquisition`, feature 66): one tab per list (Song Category, User Role, Study Level, Program, Occupation, Blogs & Forums Category, Blogs & Forums Tag; the Song Category and Blogs & Forums tabs only when the role's menu has Song Library, Blogs or Forums, as the legacy tree), a server-bound `DataTable` (search by name, sort by name or study level, a study level filter for programs), the add / edit dialog (`SupportDataModal`: the name, and the Study Level select for a program), delete with `ConfirmDialog`; Edit and Delete follow the `isSystem` / `inUse` flags of the API and the role's right (`SupportData/*`); `utils/dataAcquisitionUtils.test.ts` |
| General Settings | `modules/general-settings/` (`/general-settings`, feature 65): the settings form (Prefix Settings with the Automated Format / Enter Manually radio and the nine prefix fields shown for automatic ids, the Registration Link switch, Cancel and Save) and the Banner Images card (`partials/BannerImagesCard.tsx`: the stored banners as `ImagePreview` tiles fetched as blobs with the token, delete after a `ConfirmDialog`, a multi-file `FileUpload` sent one file per request); a Read Only role sees no Save, upload or delete (`ParishSetting/*`); `utils/generalSettingUtils.test.ts` |
| My Profile | `modules/profile/` (`/profile`, reached from the "My Profile" button of the dashboard because the shared account menu has no Profile entry): the Account Information card (photo as an `Avatar` fetched as a blob with the token, single-file `FileUpload` with Upload Photo and Remove Photo after a `ConfirmDialog`; name, e-mail, role and parish read only), the Contact Details card with the `ContactDetailsModal` (mobile, mailing address, "Same As Mailing Address" switch, physical address; the country and state selects from `Profile/GetProfileOptions`, the state shown and required when the country has states, cleared when the country changes), and the `ChangePasswordCard` on `Authentication/ChangePassword` (`Profile/*`); `utils/profileUtils.test.ts` |
| Diocese and Vicariate | `modules/church-profile/` (`/diocese`, feature 31; `/vicariate`, feature 32; read only): `pages/DiocesePage.tsx` (the counts of parishes, mission parishes and vicariates as `StatCard`s, the Diocese Information and Contact Details cards of `Fact`s, the history) and `pages/VicariatePage.tsx` (the same for the vicariate; a parish without one shows the API's "The Parish Has No Vicariate." as an `EmptyState`, `utils/churchProfileUtils.ts` `isNotFound`); `ChurchProfile/GetDiocese`, `GetVicariate` |
| Parish | `modules/parish-profile/` (`/parish`, feature 33): `pages/ParishPage.tsx` (the logo as an `Avatar` fetched as a blob with the token, the Parish Information, Contact Details, Pastor And Clergy and Mission Parishes cards, History and Notes; "Edit Parish" for a Read/Write role, "View Mission Parishes" when the role may read them) and `pages/ParishFormPage.tsx` (`/edit-parish`: the id and the diocese read only, the Vicariate and Pastor selects, the Associate and Assistant Pastors multi selects, the dates, the logo upload with the Remove / Keep Logo toggle, the address with the State select only for a country with states, the history and notes; Cancel and a saved form return to `/parish`); `validators/ParishProfile.validator.ts` mirrors `ParishPlaceBaseDTOValidator` / `ParishProfileUpdateDTOValidator`; `ParishProfile/GetParishProfile`, `GetParishOptions`, `GetParishLogo`, `UpdateParishProfile` (multipart through `toFormData`); `utils/parishProfileUtils.test.ts` |
| Mission Parishes | `modules/mission-parishes/` (`/mission-parishes`, feature 34): `pages/MissionParishListPage.tsx` (server-bound `DataTable`: Id, Mission Parish, Patron, Establishment Date, City, Mobile Number; search by id or name; Add, Edit / View, Delete with `ConfirmDialog`) and `pages/MissionParishFormPage.tsx` (`/add-mission-parish`, `/edit-mission-parish` with the id in `location.state`, F-22: the Id field shown on an add only when the diocese types its codes and read only on an edit, the main parish's country and state as the defaults of a new form, the State select only for a country with states); `validators/MissionParish.validator.ts` mirrors `MissionParishDTOValidator`; `MissionParish/*`; `utils/missionParishUtils.test.ts` |
| Our Pastors | `modules/our-pastors/` (`/our-pastors`, feature 101): `pages/OurPastorsPage.tsx`, the pastor and clergy with a role `Badge` and the e-mail in a client-mode `DataTable` (a bounded list); `ParishProfile/GetPastors`. The history of past pastors is deferred (no priest history table yet) |
| Dashboard | `modules/dashboard`: the shared landing page with an empty state and the "My Profile" button; the parish dashboard of migration phase 13 brings the figures (the prototype figures went with the prototype module on 2026-11-11) |
| Placeholder | `modules/placeholder/` (`routes.tsx` with `PENDING_PATHS`: the 63 menu paths seeded by script 054 that have no module yet; `pages/ComingSoonPage.tsx` titled from the menu). Remove a path when its module is built |
| Sidebar in prototype mode | `app/components/layout/nav.ts` (Dashboard only; used when the session has no menu) |
| Also | `modules/components-showcase` (`/components`, fictional rows from `mocks/showcase.ts`) |

## 3. Rules already met (checked 2026-11-11)

- **F-11:** every message comes from the API (`notify.result`, `notify.failure`, `<Form error>`); the sign-in page shows the API's `statusMessage` ("Invalid Email Or Password.", "Your Account Is Locked. Contact Your Administrator.", ...).
- **F-15:** the shared parish-name change of 2026-11-11 (`types/session.ts`, `services/authService.ts` and its test, `AppLayout.tsx`), the shared `ui/ImagePreview.tsx` (a framed image tile with a caption line and actions, used for the banners), the shared `layout/Fact.tsx` (a label over its value for the read-only cards of phase 2) and the `joinFilled` converter of `utilities/valueConvert.ts` (an address on one line; added the same day with their line on the `/components` page) are in all six apps; `event`, `event-acutis` and `donor` keep their un-branded `AppLayout` (the known brand deviation recorded in the Platform note) with the same one-line change.
- The route guard (`RequireAuth`) needs a token; a page outside the menu is not linked, and the API refuses every action the role has no right to (`FeatureAccessFilter`), so hiding is never the only protection.

## 4. Run

```powershell
cd Source/Frontend/parish
npm install
npm run dev      # http://localhost:5184 against the gateway (5080) and the Parish API (5084, https profile); sign in with a parish account
npm run check    # typecheck + lint + tests + build, zero warnings
```

A parish account for the development database: an account with `dbo.UserDetails.ParishId`, `HasParishPortalAccess = 1` (or the parish's `AdminUserId`) and a password set with `dbo.usp_Password_Encrypt` (`Source/Database/README.md` rule 10); `e2e-phase0.ps1` shows how one is created and removed.

## 5. Open items

- The prototype `modules/parishes`, `app/services/parishService.ts` (+ test), `app/types/parish.ts` and `mocks/parishes.ts` were removed on 2026-11-11 with the phase 2 modules (settled).
- Forgot password stays a placeholder page in this app (the Parish API has no reset): the reset of the Acutis portal is in the parish-acutis app only.
- The owner's browser click-through of the sign-in, menu, role switch and "Coming Soon" pages (`.claude/phases/Parish/phase-0-foundation/TEST.md`), of the User Rights, Data Acquisition, General Settings and My Profile pages (`phase-1-administration/TEST.md`) and of the Diocese, Vicariate, Parish, Mission Parishes and Our Pastors pages (`phase-2-church-profile/TEST.md`) is open.
- Our Pastors lists the current pastor and clergy only (the history of past pastors waits for the Diocese priest history); the Diocese page shows no diocese logo or banners (files of another service).
- The profile photo is shown on the profile page only; the shared header avatar (`AppLayout`) still shows initials, because the avatar is shared code of the six apps (a photo there is a shared change for later).
- The legacy banner upload refused images smaller than 100 x 50 pixels in the browser; the new page checks the type and size only (the API checks them again). A pixel-size rule, if wanted, belongs in the shared `FileUpload`.
- The public registration link (legacy: a read-only box with a Copy button) is shown once the online registration of phase 6 exists; the switch is saved now.

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a page, route, service call, type or a settled or new open item. **Also update the Platform note**: `../../Platform/frontend/SKILL.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
