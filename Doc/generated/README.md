# Generated documents

Files here are **produced by a script and never edited by hand**; a hand edit is lost the next time the script runs. They exist so that a catalogue is read from the code and cannot drift from it.

**Status (2026-11-17): nothing is generated yet.** Planned, in this order of value:

| File | Source | Holds | Why not the code graph |
|---|---|---|---|
| `{service}-endpoints.md` | The service's OpenAPI document | Route, HTTP method, authorization, required feature, input and output type of every action | The graph shows who calls what; it does not read route attributes or `[FeatureAccess]` as data |
| `{service}-database.md` | `sys.sql_modules` and `INFORMATION_SCHEMA` of a database built from `2.Script` | The current definition of each procedure, table and index | The graph shows one node per script that defines an object, with nothing to say which is current |

Until a generator exists, find a route in the controller (`Source/Backend/src/Services/{S}/**/Controllers`) or the service's Swagger document, and find the current definition of a database object in the highest-numbered script that defines it plus `.claude/architecture/{S}/database.md`. Class, method, caller and file lookups come from the code graph (`Doc/Tooling/Graphify.md`).
