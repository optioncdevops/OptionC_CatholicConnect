# Event Acutis App - Frontend

> **Scope:** The app Source/Frontend/event-acutis (dev port 5182) - since 2026-11-16 the public participant portal of the Event API (find events, book tickets, my events, notifications, live streams, surveys; it was the app event-portal). It calls the Event API (gateway prefix /event), not the EventAcutis API. Read it before changing this app; update it in the same change.

The notes of **this one app**. The participant portal pages, routes, session, API calls and open items are in `.claude/architecture/Event/frontend.md` section 2.1; this file records only why the app sits in this folder and what is different from the other apps.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/event-acutis` (the public participant portal of the Event API; **outside rule F-15**: it has its own copy of the shared code, not the byte-identical copy of `parish`) |
| History | built in Event phase 5 as the seventh app `event-portal` (port 5187). On 2026-11-16 the owner had it moved into the `event-acutis` folder (the skeleton that was there was replaced) and `event-portal` removed; the port is 5182, the package `catholic-connect-event-acutis-web` |
| Dev server | `http://localhost:5182` (`npm run dev`, strict port); `EventPortal:PublicBaseUrl` in the Event API Development settings is `http://localhost:5182/` |
| API | `Event` through the gateway: `API_PREFIX.event = 'event'` in `src/app/config/apiRoutes.ts` (its only key), `apiPath('event', '{Controller}', '{Action}')` -> `/event/api/v1/{Controller}/{Action}` |
| Backend `EventAcutis` | the service `Source/Backend/src/Services/EventAcutis` (port 5082, `/event-acutis`) is still an empty skeleton and this app does not call it |

## 2. What the app contains

Modules `public-events`, `bookings`, `participant-account`, `notifications`, `participant-live-streams`, `participant-surveys`, each with its own routes, service, hooks, types and validators; the layout is the public `PortalLayout`. Details per module: `Event/pages.md` section 2.1.

## 3. Run

```powershell
cd Source/Frontend/event-acutis
npm install
npm run dev      # http://localhost:5182 (needs the gateway on 5080 and the Event API on 5085)
npm run check    # tsc -b + eslint + vite build, zero warnings (the frontend has no tests, mocks or demo page, owner instruction 2026-11-17)
```

## 4. Open items

- Whether this app joins the shared set of rule F-15, and a shared money converter for the other apps (`formatMoney` is in `src/app/utilities/format.ts` here only).
- Not yet run in a browser against the API; the owner's click-through of Event phase 5 is `Not Run`.
- The EventAcutis backend service and its schema have no endpoints; what the EventAcutis API will hold is undecided.

- **Unified Directory restyle rolled out (2026-11-17, owner instruction):** this app is an older copy, so besides the restyled components (Button, IconButton, Modal, ConfirmDialog, Tabs, TextField, FieldShell, Form, FormRequiredNote, PageHeader, primitives, DataTable, RowActions, notify with `ToastCard`, `Card.tsx` card levels, `inputFormat.ts`) it took `theme.css`, `base.css`, `main.tsx` (the Public Sans and Merriweather fonts, two new dependencies) and `public/web.config` from `parish`. `PortalLayout` keeps its header and now draws the same main card as `AppLayout` around every page; every page starts with `PageHeader` (the sign-in, sign-up, verify-email and change-password pages are routed inside `PortalLayout`, `AuthShell` is not used here). The old `Card` became `PrimaryCard` / `SecondaryCard` / `TertiaryCard` (speakers, sponsors and tickets are secondary cards), the invalid-submit toast takes the list, Save comes before Cancel, the sign-in and sign-up forms use `FormActions variant="inline"`; the verification code got its "Is Required." message. Still not byte-identical with `parish`: the layout, auth, hooks and utilities files of the portal. `npm run check` passes.

- **`dateFormat.ts` (2026-11-23, with the Diocese and Parish News):** this app's own copy got only the `HAS_OFFSET` regex fix (the backslashes before `d`), not `localToUtcInstant` / `utcInstantToLocal`; details in `../Platform/frontend.md`, "Shared utilities and hooks".

- **Form controls (2026-11-17, shared files equal to `parish`; detail in `../Platform/frontend.md`, "Form controls (2026-11-17)"):** `DataTable` always puts the `actionsColumn` first (left-aligned); date, time and date-time fields open the browser picker on a click, icon at the end; `FileUpload` is one compact row with an `Avatar` `preview`; `RichTextEditor` is restyled (no rich text field here). Page (2026-12-02: the sign-up also carries the built-in image `CaptchaField` since 2026-12-03, see `../Event/frontend.md`): the participant `SignUpPage` (`modules/participant-account`) has Address Line 1 and 2 as two side-by-side textareas in one `FormAddressLines` row (ids `txtaAddressLine1`, `txtaAddressLine2` ...).

## 5. Keep this note current

Update it in the same change as the code of this app, **and** `Event/pages.md` section 2.1 and `../Platform/api-usage.md`.

- **Shared fixes of 2026-11-18 (Event review, rule F-15, details in `../Platform/frontend.md`):** profile menu stacking and width, client-side validation shown inline only (a refused submit scrolls to and focuses the first invalid field, no toast), one reserved message line under every field, wider table search box, `TextField` `startSymbol` / `endSymbol`, dark-mode logo chip, one highlighted menu entry with `NAV_ACTIVE_FOR` in `nav.ts` (not applicable here: the portal has no sidebar), Title Case 404 and empty title, `useUnsavedChangesGuard` / `UnsavedChangesDialog`.
- **Choice group (2026-11-19, shared, details in `../Platform/frontend.md`):** the `CheckboxGroup` / `RadioGroup` legend is 15px with a larger bottom margin and an inline option row is 36px high and centred.

**Free ticket path (2026-11-19, test report issues 10 and 27, frontend; no browser was used):** the ticket picker says under Checkout Now that the next step is signing in or creating a free account; Sign In shows "One More Step" when a page sent the visitor there, and both Sign In and Create Account close the toasts of the page just left (`notify.dismissAll`, so the "Choose At Least One Ticket" toast no longer follows). Create Account needs a name, an email and a password: phone, address, city and zip are optional (Address section: "Only if you want it kept on your account."), and after sign-up the participant is signed in with the typed credentials and goes on to the page they came from (the sign-up answer stays the same for a new and a used email, security review M3, so when the email already had another password the sign-in is refused and the participant is sent to Sign In). My Events: the verification notice says verifying is optional and has Not Now; Verify Email stays the link into `/verify-email`. Open: there is still no page to add the address later (My Details only edits a booking), so an address given at sign-up is kept but cannot be changed by the participant.

- 2026-11-30: phone, zip, fax and email fields follow the shared contact-field rule (`inputFormat`, matching validator, defaults through `@app/utilities/inputFormat`); `FormTextField` gained an optional `inputFormat` (outside F-15); phone rule is now the strict shape; booking and attendee "Phone" answers are unchanged. Details: `../Platform/frontend.md`, "Contact fields".
