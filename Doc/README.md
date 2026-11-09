# Documentation

All documents of the frontend and the backend are kept in this folder. Claude Code files are in `.claude/`, the rules for the SQL folders are in `Source/Database/`.

| Document | What it covers |
|---|---|
| `Frontend/README.md` | The frontend apps (one per API): folders, ports, commands |
| `Frontend/ARCHITECTURE.md` | Where the frontend architecture is documented and how to switch from mock data to the gateway |
| `Backend/README.md` | Layout, ports, build and run, settings, shared helpers, mail and files, database access, logging, tests |

When code and a document disagree, the code wins: fix the document in the same change. A document that explains a part of the system belongs here (in `Frontend/` or `Backend/`), not next to the code.
