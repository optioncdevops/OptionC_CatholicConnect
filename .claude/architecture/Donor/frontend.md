# Donor Service - Frontend

> **Scope:** The Donor frontend app (Source/Frontend/donor, dev port 5186) - its own copy of the Catholic Connect React app, wired to the Donor API (gateway prefix /donor): sign-in with the organisation chooser, password flows, public sign-up, the role's menu with "Coming Soon" pages. What it contains, how it is run and what is still open. Read it before building a page, hook or service for Donor; update it in the same change.

The notes of **this one app**. How the shared app code is built (stack, layout, data layer, components, rules F-1 to F-27) is `.claude/architecture/Platform/frontend.md` and `.claude/skills/frontend-standards/SKILL.md`; the API it calls is `backend.md` next to this file; the phase is `.claude/phases/Donor/phase-0-foundation/PHASE.md` section 2.3.

## 1. Identity

| Item | Value |
|---|---|
| App folder | `Source/Frontend/donor` (one of the six API apps: the shared app code plus this API's own modules) |
| Package | `catholic-connect-donor-web` |
| Dev server | `http://localhost:5186` (`npm run dev`, strict port) |
| API | `Donor` through the gateway: `API_PREFIX.donor = 'donor'` in `src/app/config/apiRoutes.ts` (the only key this app has), `apiPath('donor', '{Controller}', '{Action}')` -> `/donor/api/v1/{Controller}/{Action}` |
| Sign-in | `appConfig.authApi = 'donor'`, `moduleTitle = 'Donor'` (`src/app/config/app.config.ts`); `.env.development`: `VITE_API_BASE_URL=http://localhost:5080` (the gateway's http profile; the only variable, no mock data source) |
| Backend | `Source/Backend/src/Services/Donor`, port of the API host in `backend.md` |

## 2. What the app contains (Donor phase 0, 2026-11-14)

**Moved to `pages.md` next to this file (same text, 2026-11-17, so that this note stays short): the inventory of the app's modules, pages, routes, services and types. Open it when you add or change a page, a route or a service call; a change of that kind is made there.**

## 3. Contract assumed (Donor API being built in parallel)

`SignIn` / `SelectOrganization` / `SwitchRole` answer `{ token, expiresAt, user: { userId, email, firstName, lastName, roleId, roleName, organizationId, organizationName }, roles, menu, organizations, requiresOrganization }`; `GetSession` answers `{ user, roles, menu }`; `Registration/CheckEmail` answers `{ status: 'New' | 'Existing' | 'AlreadyMember' }`. Every answer is the `ResultArgs` envelope (`statusCode`, `statusMessage`, `resultData`). Check the field names against the controller (`endpoints.md`) when it lands.

## 4. Run

```powershell
cd Source/Frontend/donor
npm ci
npm run dev      # http://localhost:5186, against the gateway http://localhost:5080 (start the Donor API and the gateway first)
npm run check    # tsc -b + eslint + vite build, zero warnings (the frontend has no tests)
```

## 5. Open items

- Phase 1 slice A screens (organisations, donors, rights, My Profile), slice B part 1 screens (groups, organisation view, subscriptions) and slice B part 2 screens (Import Donors, Revert Last Import) pass `npm run check` but were not clicked through in a browser against the live API.
- The legacy header bell of group invitations (unread count, link to the invitation) is shared layout code and is not built; `MarkRead` is called when the donor opens an unread invitation in Referred Groups.
- Shared code added on 2026-11-16 in this app only, and it stays here: `FormPhoneField` (`app/components/form/bound.tsx`, mask `(###) ###-####`, stores digits) and `app/utilities/phoneFormat.ts` (`toPhoneDigits`, `formatPhoneMask`). **Owner decision 2026-11-16: never touch the other projects.** Donor work changes only `Source/Frontend/donor` (and the Donor backend, database and notes); a shared-code addition made for Donor stays in `donor`, and the other five apps are not synced (a known, accepted deviation from F-15 for Donor).

- Not run against the live Donor API or clicked through in a browser (the API was built in parallel); verified by `npm run check` only.
- Phase 2 slice A screens (`modules/events`, `modules/categories`, 2026-11-16) were built against `.claude/phases/Donor/phase-2-donations-core/API-CONTRACT.md` while the API was built in parallel: verified by `npm run check` only, not run against the live API or clicked through in a browser. The time mapping `HH:mm` <-> `HH:mm:ss` sits in `eventUtils` (no shared time converter exists, F-18; move it to `app/utilities` if another screen needs it), and the Target Amount column uses `formatMoney` (dollars and cents; switched from the whole-dollar `formatCurrency` in slice B).
- Phase 2 slice B screens (`modules/donations`, the group donations dialog and the Donations action in `modules/donors`, 2026-11-16) were built against the slice B contract while the API was built in parallel: verified by `npm run check` only, not run against the live API or clicked through in a browser.
- Phase 2 slice C screens (`modules/commitments`, `modules/pledges`, 2026-11-16) were built by a helper agent against the slice C contract while the API was built in parallel: verified by `npm run check` only, not run against the live API or clicked through in a browser. Choices: filters apply on change (no Filter button) and a filter or tab change restarts at page one; the donor type and group of the pledge page are prefilled from the first open pledge; an open pledge dated before today must be re-dated before a save (the date rule applies to every line above 0); Save, Confirm, Edit and Delete hide for read-only menu access (`useFeatureAccess`). Small duplicates kept per module because a module may not import another (`toPageQuery`, `orDash`, donor type ids, status labels) and a second copy of the `HH:mm` helper (`dateWithTime` in `pledgeUtils`, as `eventUtils`): candidates for `app/utilities` (F-18).
- Phase 3 slice A screen (`modules/giving`, 2026-11-17): built against `.claude/phases/Donor/phase-3-online-giving-and-payments/API-CONTRACT.md` with the API built in the same change (the API itself passed `e2e-phase3.ps1`); verified by `npm run check` only, not clicked through in a browser. Make Donation is reached only from links of later slices (Subscription Donate, My Giving Edit: slice B; event cards: phase 4) or by a direct navigation with the state; the event images are not shown (`Event/GetImage` is Admin only).
- Phase 3 slice B screens (Make Donation edit mode, My Giving, Failed Donations, Subscription Paid / Donate, money-pledge Edit, 2026-11-17): built against the slice B API, which passed `e2e-phase3.ps1`; verified by `npm run check` only, not clicked through in a browser. `/failed-donation` is also the path of the Admin menu entry 219 (the Admin failed-donation report, phase 6): an Admin opening it now gets the API's 403 in an alert.
- Phase 3 slice C screen (`modules/wishlist`, 2026-11-17): built against the slice C API, which passed `e2e-phase3.ps1`; verified by `npm run check` only, not clicked through in a browser. The legacy dashboard prompt "You Have Events In Your Wishlist" (`Wishlist/GetCount`) belongs to the Donor dashboard (phase 7).
- Phase 4 screens (2026-11-17: `/events` by role with the donor event cards, the Admin list extras and Invite Donors, `/event-details`, `/upcoming-events`, `/event-settings`, the public `/share/{token}`, `/invited-tree`, `/giving-tree`, the Group Details Shared Events tab, the Make Donation images, the My Wishlist View) were built by a helper agent against `.claude/phases/Donor/phase-4-donor-events/API-CONTRACT.md` (slice A live and e2e-tested, slices B and C built in parallel): verified by `npm run check` only, not clicked through in a browser. `/event-details` and `/upcoming-events` have no menu row and are not gated by the menu (the API checks the role). The share link is built in the browser as `{origin}/share/{token}`; the app never logs or stores the token.
- **Donor-only shared files** (kept in `donor`, not synced to the other apps, owner 2026-11-16): `app/components/form/bound.tsx` (`FormPhoneField`), `app/utilities/phoneFormat.ts` (`toPhoneDigits`, `formatPhoneMask`, `formatPhoneDisplay`), `app/utilities/money.ts` (`formatMoney`: `$1,234.50`, `-` for no amount; the shared `formatCurrency` of `format.ts` is unchanged, whole dollars), `app/components/ui/LinkButton.tsx` (a button that reads as a link in a table cell; exported from `ui/index.ts`), `app/components/form/NativeSelect.tsx` (`Option.group` renders `<optgroup>`), `app/components/dataTable/DataTable.tsx` (phase 3 slice B: optional `renderSubRow(row)`, a full-width row `{id}Row{rowId}Detail` under a row, used for the instalments of My Giving).
- `SwitchRole` goes through the shared layout, which keeps the answer as it is: if the API ever answers a role switch with `requiresOrganization` (an Admin of several organisations switching back from Donor), the layout cannot show the chooser; the user would have to sign in again. Settle with the backend (keep the current organisation on the switch).
- The return URL after sign-in covers the paths of this app (deep links of the link-share protocol, D-A.12, are phase 4).
- The shared `src/app` code is copied into every app (rule F-15), but for Donor the owner forbids changes to the other apps (2026-11-16): `donor`'s shared files may drift from `parish`; list every such file here.
- **Merge of `master` (2026-11-16):** `master` had re-synced this app's shared code (card levels `PrimaryCard` / `SecondaryCard` / `TertiaryCard`, `Card` no longer exported, rich-text editor with `jodit-react`, `httpClient` reading refused downloads). The merge takes `master`'s shared files and re-adds only the Donor-only pieces: the organisation name in `AppLayout`, `LinkButton` (export), the grouped `NativeSelect` option. The Donor screens moved from `Card` to `PrimaryCard`; `app.config.ts` keeps `authApi = 'donor'` and `moduleTitle: 'Donor'` (`master`'s copy had `null` / `'Donors'`).

- Cards and page width (2026-11-16, rule F-28): the shell uses the full width and every screen is layered with `PrimaryCard` / `SecondaryCard` / `TertiaryCard` (`FormSection` and `DataTable` take a `level`); filter bars sit in a `PrimaryCard`. Shared files are identical to `parish`.

- **Unified Directory restyle rolled out (2026-11-17, owner instruction, from `parish` / `diocese`):** the shared components, `designSystem/theme/base.css`, `public/web.config` and `inputFormat.ts` are byte-copies of `parish` (Platform note, "Diocese differences"), except `AppLayout.tsx`, which keeps the organization name of the signed-in user; the donor-only extras (`FormPhoneField`, `NativeSelect` groups, `LinkButton`, organization fields of the session) stay. All modules follow it: Save before Cancel (Confirm, Invite, Reject and Save first), `FormActions variant="inline"` for dialogs, the password and sign-up pages and for edit pages with a card below the form (events and groups are `inline` on edit and `bar` on add), the invalid-submit toast takes the list, filters are a `FilterBar` (categories, donations, events, donors, pledges), the event items are a `SecondaryCard` with the Add button in its header, tables inside a card are `level="secondary"`, `cols={4}` for short field groups, `PageHeader` first on the dashboard. "Is Required." messages added to the donation (cheque, account, amount, estimate, quantity) and event (status, required quantity) validators. The phone fields keep their own rule; no `inputFormat` was added. `npm run check` passes.

## 6. Keep this note current

Update it in the same change as the frontend code of this app: a new module, route, service, hook, type or a settled or new open item. **Also update the Platform note**: `../Platform/frontend.md` section "API usage per service" (the row of this app) and, for a change to the shared code, the same change in every other app and its note.
