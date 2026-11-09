# Documentation

All documents of the frontend and the backend are kept in this folder. Claude Code files are in `.claude/`, the rules for the SQL folders are in `Source/Database/`.

| Document | What it covers |
|---|---|
| `Frontend/README.md` | The frontend apps (one per API): folders, ports, commands |
| `Frontend/ARCHITECTURE.md` | Where the frontend architecture is documented and how to switch from mock data to the gateway |
| `Backend/README.md` | Layout, ports, build and run, settings, shared helpers, mail and files, database access, logging, tests |
| `Migration/DiocesePortal/README.md` | The migration of the legacy Diocese Portal: sources, decisions, legacy facts, process, phases, risks |
| `Migration/DiocesePortal/MAPPING.md` | The migration checklist: every old page, API and database object mapped to the new page, API and object, with status |
| `Migration/DiocesePortal/Inventory/` | The legacy analysis page by page (fields, rules, procedures, permissions, defects) |

When code and a document disagree, the code wins: fix the document in the same change. A document that explains a part of the system belongs here (in `Frontend/` or `Backend/`), not next to the code; a migration of a legacy application is tracked in `Migration/`.
