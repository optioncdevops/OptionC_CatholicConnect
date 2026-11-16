---
name: donor-frontend-architecture
description: The Donor frontend app (Source/Frontend/donor, dev port 5186) - its own copy of the Catholic Connect React app, wired to the Donor API (gateway prefix /donor): sign-in with the organisation chooser, password flows, public sign-up, the role's menu with "Coming Soon" pages. What it contains, how it is run and what is still open. Read it before building a page, hook or service for Donor; update it in the same change.
---

# Donor Service - Frontend

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-27) is `.claude/architecture/Platform/frontend/SKILL.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it calls is `backend/SKILL.md` next to this file; the phase is `.claude/phases/Donor/phase-0-foundation/PHASE.md` section 2.3.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/donor` (one of the six API apps: the shared app code plus this API's own modules) |
| Package | `catholic-connect-donor-web` |
| Dev server | `http://localhost:5186` (`npm run dev`, strict port) |
| API | `Donor` through the gateway: `API_PREFIX.donor = 'donor'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('donor', '{Controller}', '{Action}')` -> `/donor/api/v1/{Controller}/{Action}` |
| Sign-in | `appConfig.authApi = 'donor'`, `moduleTitle = 'Donor'` (`src/app/config/app.config.ts`); `.env.development`: `VITE_DATA_SOURCE=api`, `VITE_API_BASE_URL=http://localhost:5080` (the gateway's http profile) |
| Backend | `Source/Backend/src/Services/Donor`, port of the API host in `backend/SKILL.md` |

## 2. What the app contains (Donor phase 0, 2026-11-14)

The shared code (`src/app`, `src/designSystem`, `src/assets`, `src/mocks`, `src/test`, `main.tsx`, `App.tsx`, `index.css`, `modules/authentication`, `modules/components-showcase`, `public/`, the tooling and the brand font packages) was synced byte-identical to `parish` on 2026-11-14 (F-15), so the app has the brand look. Only `nav.ts`, `apiRoutes.ts`, `app.config.ts`, `app/routes/index.tsx`, `modules/dashboard`, `modules/placeholder` and the modules below are its own.

| Piece | State |
|---|---|
| `modules/sign-in` | public `/login` (`signInRoutes`; the app does not route the shared `modules/authentication` pages, which stay as an identical copy). `SignInPage`: e-mail and password (`signInSchema`, limits `SIGN_IN_FIELD_LIMITS`: e-mail 50 (`dbo.UserDetails.Email` varchar(50), as the API), password at most 50; no strength rule at sign-in), the "Session Expired" notice of a 401, Forgot Password link, Create An Account link. `POST Authentication/SignIn` (`skipAuthRedirect`); any earlier session of the browser is cleared first. When the answer has `requiresOrganization`, the partial `OrganizationChooser` ("Choose Organization", searchable `ddlOrganization` over the API's `organizations`, Cancel / Continue) calls `POST Authentication/SelectOrganization { organizationId }` with the sign-in token in the `Authorization` header (that token is kept in memory only, never in the session store) and keeps the new token. The session is stored with the shared `toLoginResult` (the user carries `organizationId` / `organizationName`); the page then opens the path the visitor asked for (`RequireAuth` state `from`), else the dashboard. A refused call shows the API's text in `<Form error>` |
| `modules/password` | public `/forgot-password` (`POST Authentication/ForgotPassword { email }`, the API's neutral message as a toast, back to sign-in) and `/reset-password?token=...` (the one-time token read once, kept in memory, removed from the address bar; `POST Authentication/ResetPassword { token, newPassword }`; a link without a token shows a warning and Request A New Link); `/change-password` inside the layout (`POST Authentication/ChangePassword { currentPassword, newPassword }`, Cancel back to the dashboard, the API's message as a toast). One validator `Password.validator.ts`: 8 to 50 characters, an upper-case letter, a lower-case letter, a digit and one of `!@#$%&`, only `[A-Za-z0-9!@#$%&]` (legacy `change-password.js`), confirm must match; the server is authoritative |
| `modules/sign-up` | public `/sign-up`. Step 1 `CheckEmailStep`: Organization (`GET Registration/GetOrganizations`, a bounded list in a searchable select) and Email; `POST Registration/CheckEmail { email, organizationId }`. `AlreadyMember` shows the API's message in an `Alert` and stops; `New` and `Existing` go to step 2 `SignUpDetailsStep` (the organisation and e-mail as read-only facts): a new e-mail gives First Name, Last Name, Password and Confirm Password (the strength rule), an existing account only its Password (the API's message of the check is shown above). `POST Registration/SignUp { organizationId, firstName, lastName, email, password }` (names empty for an existing account); the API's message as a toast and back to sign-in. The role is never sent: the API makes every sign-up a Donor |
| `modules/dashboard` | `DashboardPage`: welcome banner, Change Password button (`btnChangePassword` -> `/change-password`, because the shared account menu has no entry for it), an empty state. It reads `GET Authentication/GetSession` each time it opens and keeps the fresh user, roles and menu in the session (the token stays); a failed read shows an `Alert` (a 401 signs out through `httpClient`) |
| `modules/placeholder` | one catch-all route `*` inside the layout: a path that is in the session's menu shows "Coming Soon" titled with its menu title, any other path the shared `NotFoundPage`. The Donor menu paths are seeded by the database (`003_Donor_Menu.sql`), so no path list is kept here |
| `modules/components-showcase` | `/components`, the component library demo (shared copy; no menu entry) |
| Layout (shared `AppLayout`) | the menu of the role from the API (`buildNav`), the Organization box shows `organizationName` (shared change of 2026-11-14), the account menu offers "Switch To {Role}" for the other roles (`POST Authentication/SwitchRole { roleId }` through the shared `authService`, a new token and menu) and Sign Out (clears the session, back to `/login`; no API call) |
| Sidebar (`app/components/layout/nav.ts`) | Dashboard only; shown only when the API sent no menu |

Every module follows F-1 (types, validators, services, hooks, utils, routes, barrel); no feature mock, no feature test, no `className` in a module; every control has an id (F-20); messages come from the API unchanged (F-11).

## 3. Contract assumed (Donor API being built in parallel)

`SignIn` / `SelectOrganization` / `SwitchRole` answer `{ token, expiresAt, user: { userId, email, firstName, lastName, roleId, roleName, organizationId, organizationName }, roles, menu, organizations, requiresOrganization }`; `GetSession` answers `{ user, roles, menu }`; `Registration/CheckEmail` answers `{ status: 'New' | 'Existing' | 'AlreadyMember' }`. Every answer is the `ResultArgs` envelope (`statusCode`, `statusMessage`, `resultData`). Check the field names against the controller (`backend/SKILL.md` section 4) when it lands.

## 4. Run

```powershell
cd Source/Frontend/donor
npm ci
npm run dev      # http://localhost:5186, against the gateway http://localhost:5080 (start the Donor API and the gateway first)
npm run check    # typecheck + lint + tests + build, zero warnings
```

## 5. Open items

- Not run against the live Donor API or clicked through in a browser (the API was built in parallel); verified by `npm run check` only.
- `SwitchRole` goes through the shared layout, which keeps the answer as it is: if the API ever answers a role switch with `requiresOrganization` (an Admin of several organisations switching back from Donor), the layout cannot show the chooser; the user would have to sign in again. Settle with the backend (keep the current organisation on the switch).
- The return URL after sign-in covers the paths of this app (deep links of the link-share protocol, D-A.12, are phase 4).
- The shared `src/app` code is copied into every app: a change to it must be made in all of them (rule F-15).

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../../Platform/frontend/SKILL.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
