# Documentation

All documents of the frontend and the backend are kept in this folder. Claude Code files are in `.claude/`, the rules for the SQL folders are in `Source/Database/`.

| Document | What it covers |
|---|---|
| `Frontend/README.md` | The frontend apps (one per API): folders, ports, commands |
| `Frontend/UIUX/` | UI/UX audit and improvement work on the Diocese app (2026-11-18): audit report, improvement plan, design system, page validation report, implementation changelog |
| `Frontend/ARCHITECTURE.md` | Where the frontend architecture is documented and which gateway URL the apps call |
| `Frontend/MENUS.md` | The menus of the Diocese, Parish and Acutis portals (2026-11-18): every menu and submenu with its route, its state (developed, Coming Soon, hidden) and the main columns of its page, page-by-page details, and a proposal to simplify the menus (its Diocese and Parish target menus are superseded by the owner's menus of 2026-11-19, `Migration/OptionCDioceseApi/03-implementation-plan.md`; the current Parish tree, script 148, is in its section 4) |
| `Backend/README.md` | Layout, ports, build and run, settings, shared helpers, mail and files, database access, logging, tests |
| `Backend/VirtualStore.md` | The Virtual Store of the Parish portal (2026-11-25): an information-only catalogue of the items a parish has and their quantity; roles, tables, API, pages, rules, what is not built, open items |
| `Backend/VirtualStoreV5.md` | The Virtual Store v5 (store management and e-commerce, 2026-11-26): analysis of the owner's v5 document against the built store and the repo, contradictions, rights, data model, phases A to E, decisions needed (phases A to E built; the last gaps, packing slip, Export Payments and delivery report, built 2026-11-27) |
| `Backend/VirtualStorePhaseB.md` | Virtual Store phase B (2026-11-26): physical sales, returns and refunds, sales reports; the contract (rights 120 to 122, tables, `usp_StoreSale_Manage`, API, result codes) and the deviations recorded as built; built and verified, screens not checked in a browser |
| `Backend/VirtualStorePhaseC.md` | Virtual Store phase C (2026-11-26): member shopping without online payment (cart, orders, reservations, pickup and pay at the office, expiry job); the contract (rights 123 and 124, tables, `usp_StoreShop_Manage`, `usp_StoreOrder_Manage`, API, result codes) and the deviations recorded as built; built and verified, e2e phase 18 run (40 of 40 after the online-only rework) |
| `Backend/VirtualStorePhaseE.md` | Virtual Store phase E (2026-11-26 and 27): delivery (zones and fees by ZIP prefix, address copy on the order, Pickup or Delivery, ship with a manual carrier and tracking, deliver, fail, return to the parish; right 125 Store Delivery; statuses 7 to 11, ledger types 8 and 9, result codes -39 to -46); the design, the SQL as built (scripts 588 to 593), the backend as built and the review fixes; built and verified (e2e phase 19, 43 of 43 after the online-only rework; screens built, `npm run check` passes); open items for the owner: `.claude/architecture/Parish/backend.md` |
| `Backend/VirtualStorePhaseD.md` | Virtual Store phase D (2026-11-27): online card payment for member orders with MattMoney (default gateway: Fake); the design (how Donor uses MattMoney and what Parish reuses or lacks, shared payment project `CatholicConnect.Payments`, right 126, per-parish merchant account, Awaiting Payment status 12, signed idempotent callback, refunds by Admin and Pastor, owner decisions) and the build as recorded: database scripts 594 to 598 (section 16), backend, endpoints, codes -45 to -53, settings keys, callback contract and deviations (section 17), frontend (section 18). xUnit passes; the e2e `phase-20-store-payment` passed 48 of 48 (2026-11-27; 49 of 49 with the later Export Payments case); the browser check of 2026-11-27 passed for the main flows (open parts in section 18); the test rework of 2026-11-27 passes (e2e 17 44/44, 18 40/40, 19 43/43, 20 49/49; db-test-594 159). |
| `Backend/TimeZones.md` | Time zones: stored UTC, one zone per diocese, the shared helper, what is not migrated yet |
| `Decisions/README.md` | Where the owner decisions are recorded (ADR template; the folder holds no decision yet) |
| `Operations/README.md` | Runbooks: deployment, rollback, backup and restore (none written yet) |
| `generated/README.md` | Documents produced by a script and never edited by hand (none generated yet) |
| `../Source/Tests/README.md` | Test assets that are not xUnit: end-to-end scripts, database checks, performance plans |
| `Tooling/Graphify.md` | The local code graph (Graphify): what it indexes, how to build and query it, measured numbers, limits, how to update the pinned version |
| `Migration/DiocesePortal/README.md` | The migration of the legacy Diocese Portal: sources, decisions, legacy facts, process, phases, risks |
| `Migration/DiocesePortal/MAPPING.md` | The migration checklist: every old page, API and database object mapped to the new page, API and object, with status |
| `Migration/DiocesePortal/Inventory/` | The legacy analysis page by page (fields, rules, procedures, permissions, defects) |
| `Migration/OptionCDioceseApi/README.md` | The second Diocese source: the legacy OptionC Diocese API (endpoints, features, the plan and owner decisions, the page inventories; reached through the Diocese API's guarded forwarder); `Migration/DiocesePortalSIS/` is its superseded first analysis |
| `Migration/ParishAcutis/README.md` | The migration of the legacy Acutis Portal into the ParishAcutis service and the `parish-acutis` app: sources, decisions, legacy facts, phases, environment, risks (the phase plan, logs, summaries and tests are in `.claude/phases/ParishAcutis/`) |
| `Migration/ParishAcutis/MAPPING.md` | The Acutis migration checklist: every old page, API and database object mapped to the new ones, with phase and status |
| `Migration/Event/README.md` | The migration of the legacy EcoSystem Event (EMS) and Donor (DMS) areas into the Event and Donor services: scope (Volunteer excluded), decisions EV1 to EV14, owner questions (the phase plan is in `.claude/phases/Event/PHASES.md`) |
| `Migration/Event/MAPPING.md`, `Migration/Donor/MAPPING.md` | The Event (274) and Donor (88) checklists: every legacy item mapped to a phase, with disposition and state |
| `Migration/Event/Inventory/`, `Migration/Donor/Inventory/` | The legacy EcoSystem analysis: Event A and B, Donor A and B |
| `Migration/Donor/README.md` | Pointer for the Donor side of the same migration |
| `Migration/ParishPortal/` | The migration of the legacy Parish Portal (README, MAPPING, Inventory 0 to F; the plan is in `.claude/phases/Parish/`) |
| `Migration/ReligiousCongregation/README.md` | The Religious Men / Women Congregations module (new, not a legacy migration): US context, decisions RC1 to RC20, database, API, pages, phases RC0 to RC10 (RC10, 2026-11-23: the Congregation portal is its own Congregation service, `/congregation`, port 5087), owner decisions Q1 to Q8 (plan in `.claude/phases/ReligiousCongregation/`) |
| `Migration/ParishAcutis/Inventory/` | The legacy Acutis analysis: A authentication, users, rights; B diocese, parish, data acquisition; C liturgy calendar and shell |

When code and a document disagree, the code wins: fix the document in the same change. A document that explains a part of the system belongs here (in `Frontend/` or `Backend/`), not next to the code; a migration of a legacy application is tracked in `Migration/`.
