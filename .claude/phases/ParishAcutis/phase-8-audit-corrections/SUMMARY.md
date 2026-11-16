# Phase 8 - summary (status at 2026-11-13)

**State: Testing.** Not Closed: the new pages are not run against the live API and not clicked through (owner), and the owner decisions below are open.

## Result

The re-audit of the legacy Acutis portal found no missing page and no missing table, but real gaps, now fixed: the Parish portal in User Rights (5.2, no longer blocked), a cross-service regression in Data Acquisition (parish-added roles visible and editable in the Acutis grid), the parish delete guard (families, members, sacraments), the self-profile (contact data, photo; a role without the User Details right could not see its own photo), the country order, three missing `THROW`s in Parish procedures and a role-name index that blocked two parishes from sharing a role name. The frontend got the profile card, the header photo and Profile menu entry, page titles and a full-set CSV export.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 7 | `068` to `074` (applied twice each to `optionccom_parish`) |
| New endpoints | 3 | `UserRight/GetRightParishes`, `Authentication/GetProfile`, `GetMyPhoto` |
| End-to-end (coordinator run) | | `e2e-phase8` 16 / 16; phase 2 79, phase 4 61, phase 5 65 (extended) |
| Frontend | | shared `usePageTitle`, `useAccountPhoto`, `fetchAllPages`, `DataTable` `exportAll`; `npm run check` passes in the six apps |

Test counts of the whole solution after phases 8 and 9 are in the phase 9 summary.

## Decisions for the owner (proposed, not confirmed)

- **D-B6** diocese / parish code settings on create (migration `README.md`): the legacy prefix algorithm is not available, codes stay manual.
- **D-B7** the parish users list shows every live account (the delete guard counts them all).
- Parish e-mail NOT NULL (legacy optional); a parish update cannot move the parish to another diocese; motto 50 / codes 20 (legacy 100 / 50).
- Excel, PDF and Print exports of grids (the legacy had them): dropped until decided (a PDF library choice is needed).
- Search stays prefix-based by design; a "contains" search needs a different index design.

## Not done / open

- The pages of phases 6 to 9 were never run against the live API in a browser (owner click-through, every `TEST.md` UI case is Not Run).
- Parish tables that exist in the live database but have no script in the repo (`Parish.Staff`, `Institution`, `Baptism`, `dbo.ReligiousPerson` and others, all with 0 rows) are another session's work in progress: the repo cannot rebuild them and the parish delete guard does not check them yet.
- `event-acutis`, `event` and `donor` carry older copies of the shared frontend code (drift, see `LOG.md`).
- The Parish service's own e2e scripts could not be run (no user-secret for the Parish API on this machine); the three changed Parish procedures were smoke-tested in the database.
