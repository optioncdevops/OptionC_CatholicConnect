# Documentation

All documents of the frontend and the backend are kept in this folder. Claude Code files are in `.claude/`, the rules for the SQL folders are in `Source/Database/`.

| Document | What it covers |
|---|---|
| `Frontend/README.md` | The frontend apps (one per API): folders, ports, commands |
| `Frontend/UIUX/` | UI/UX audit and improvement work on the Diocese app (2026-11-18): audit report, improvement plan, design system, page validation report, implementation changelog |
| `Frontend/ARCHITECTURE.md` | Where the frontend architecture is documented and which gateway URL the apps call |
| `Frontend/MENUS.md` | The menus of the Diocese, Parish and Acutis portals (2026-11-18): every menu and submenu with its route, its state (developed, Coming Soon, hidden) and the main columns of its page, page-by-page details, and a proposal to simplify the menus (its Diocese and Parish target menus are superseded by the owner's menus of 2026-11-19, `Migration/OptionCDioceseApi/03-implementation-plan.md`; the current Parish tree, script 148, is in its section 4) |
| `Backend/README.md` | Layout, ports, build and run, settings, shared helpers, mail and files, database access, logging, tests, the Report service (DevExpress Reporting licence) |
| `Backend/VirtualStore.md` | The Virtual Store of the Parish portal (2026-11-25): an information-only catalogue of the items a parish has and their quantity; roles, tables, API, pages, rules, what is not built, open items |
| `Backend/BaptismCertificate.md` | The Baptism Certificate (DevExpress designer report of the Report service, opened from the Parish Baptism Report): what is done, data source and field mapping, how the backend serves it |
| `Backend/SacramentCertificates.md` | The Confirmation, First Holy Communion and Holy Matrimony Certificates (DevExpress designer reports of the Report service, opened from the Parish Confirmation, Holy Eucharist and Matrimony Reports; built like the Baptism Certificate): what is done, data source and field mapping per certificate, how the backend serves them, open items |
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
| `Migration/Institution/README.md` | The Institutions module (new, draft for the PL, 2026-11-25): one register of schools, universities, hospitals, companies and other institutions sponsored by a diocese, parish, congregation or an independent body; replaces `Parish.Institution` and `dbo.CongregationWork`; record keeping only; an Institution portal where every staff member can log in (eighth service, planned port 5088); CFR done by another developer; no school-software link (CFR gives access by e-mail); seminaries as records only (Seminary module by another developer); one login for several institutions, field ownership, religious assigned by their congregation shown as staff; bulk Excel import of institutions and staff; staff tracking (safe environment, licences and certifications, catechist certification, role history, recognition, exit; 2026-11-26), kept by the Admin or staff the Admin gives access to, with no leave and no staff self-service (PL, 2026-11-26); the old Parish Institutions / Congregation Works rows are test data and are not moved; decisions IN1 to IN31, phases IN0 to IN5, the PL's answers |
| `Migration/ParishAcutis/Inventory/` | The legacy Acutis analysis: A authentication, users, rights; B diocese, parish, data acquisition; C liturgy calendar and shell |

When code and a document disagree, the code wins: fix the document in the same change. A document that explains a part of the system belongs here (in `Frontend/` or `Backend/`), not next to the code; a migration of a legacy application is tracked in `Migration/`.
