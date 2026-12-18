# Catholic Connect

A .NET 10 microservice backend (`Source/Backend`: a YARP gateway and nine services - ParishAcutis, Diocese, Parish, Event, Donor, Congregation, Seminary, AIAssistant, JobPortal - using Dapper, stored procedures and SQL Server; what each service has built so far is in `.claude/phases/{S}/PHASES.md`) and a React frontend, one app per API (`Source/Frontend/{kebab}`: Vite, TypeScript, Tailwind 4, TanStack Query and Table). SQL lives in `Source/Database`, documents in `Doc`, everything for Claude Code in `.claude`. This is the only `CLAUDE.md`; there is none in a sub-folder.

## Layout

```
Doc/                 documents of the frontend and the backend (Doc/README.md is the index)
.claude/skills/      backend-api-standards, frontend-standards, database-change, security-review, microservice-scaffold, legacy-migration (each: SKILL.md + references/ read only when needed)
.claude/rules/       short path-scoped rules (backend, database, frontend, security), loaded when a matching file is opened
.claude/agents/      standards-reviewer, security-reviewer, doc-sync: run them on a diff, they read the heavy standards in their own context
.claude/commands/    /new-endpoint, /new-db-change, /phase-close, /pre-release-check
.claude/phases/      migration control files per service, markdown only ({S}/PHASES.md, phase-N/{PHASE,LOG,SUMMARY,TEST}.md)
.claude/architecture/  knowledge base: the overall notes in `Platform/{backend,database,frontend}`, plus one folder per service ({S}/{backend,database,frontend}.md)
Source/Frontend/     one React app per API ({parish-acutis,diocese,parish,event,donor,congregation,seminary,job-portal}/), each with src/app shared and src/modules features
Source/Backend/      CatholicConnect.slnx   src/{Gateway,Services/{S},Shared/{Core,Persistence,Unified,Common/{DPCommon,EDCommon}}}, tests
Source/Database/     1.GoLiveScript/ (one-time, destructive)   2.Script/ (numbered {NNN}_{Schema}_{Topic}.sql, T-SQL, optionccom_parish)   Optionccom_ed/ (Donor only, own numbering, optionccom_ed)   AIAssistant/ (AI Integration only, own numbering, optionccom_parish, run after 2.Script)
Source/Tests/        E2E/{S}/{phase}/*.ps1, Database/{S}/{phase}/*.sql, Performance/ (test assets that are not xUnit; the xUnit tests are in Source/Backend/tests)
scripts/             setup-graphify.ps1 (installs Graphify and builds the local code graph graphify-out/, ignored by Git; what it indexes: .graphifyignore); migrate-logo-signature-files.ps1 (one-time file move per environment after database scripts 691-695: -CommonRoot <common Doc_BasePath>: signatures and logos into the DPCommon portal folder); Apply-AIAssistantScripts.ps1 (checks, applies and verifies the AIAssistant SQL scripts of `Source/Database/AIAssistant`: `-Mode Check|Apply|Verify`, `-FromNumber`, `-WindowsAuth` for a local server; asks for the SQL login in your terminal; `Source/Database/AIAssistant/README.md`); ai-knowledge/Build-AIKnowledge.ps1 (fills the AI knowledge catalog Draft of a scratch database, or with `-AllowNonScratch` another one; `-SqlUser` takes a SQL login whose password comes only from `SQLCMDPASSWORD`; `-PackReport` renders the page packs offline), ai-knowledge/Test-AIKnowledgeDrift.ps1 (offline check against `ai-knowledge/snapshots/{diocese,parish}.json`, exit 0 equal), ai-knowledge/Build-AIDefaultFaq.ps1 (writes page-scoped default FAQ entries, English and Spanish, from the Published knowledge: dry run by default, `-Apply` writes, `-SelfTest` offline; marked `CreatedBy` -1, idempotent; also writes curated task entries from `curation/faq-{portal}.json`: `Doc/Backend/AIDefaultFaq.md`) ai-knowledge/Export-AIAssistantDataScript.ps1 (writes `Source/Database/AIAssistant/Combined/AIAssistant_Data_Setup.sql`: the published knowledge, the default FAQ and the platform key link as one plain SQL script for a server) and ai-knowledge/Measure-AIPromptSize.ps1 (offline prompt-size estimate): `Doc/Backend/AIKnowledgeExtractor.md`, `Doc/Backend/AIAssistantTokenMeasurement.md`
```

## Mandatory standards (read before writing code)

| When you are about to... | First load and follow |
|---|---|
| Add or change **any backend endpoint, controller, service, repository, DTO, validator, query, stored procedure call or test** | `.claude/skills/backend-api-standards/SKILL.md` |
| **Create, rename or delete a backend service** | `.claude/skills/microservice-scaffold/SKILL.md` |
| Add or change **anything in the frontend** | `.claude/skills/frontend-standards/SKILL.md` |
| **Migrate a page, API or module of the legacy CHMS system** (`D:\Project\OptionC_CHMS`), plan or run a migration phase, write a phase log, summary or test file | `.claude/skills/legacy-migration/SKILL.md`, then `.claude/phases/{S}/PHASES.md` and `Doc/Migration/{Module}/` |
| Add or change a **table, column, index, stored procedure, function or seed row** | `.claude/skills/database-change/SKILL.md` (it names `Source/Database/README.md`, `.claude/architecture/Platform/database.md` and the service's `.claude/architecture/{S}/database.md`) |
| Touch **sign-in, tokens, access checks, files, secrets, input handling or rich text**, or review a diff for security | `.claude/skills/security-review/SKILL.md` |
| Work on **anything in a layer** (structure, settings, auth, data layer, open items) | `.claude/architecture/Platform/{backend,database,frontend}.md` (overall: gateway, shared projects, database rules, the React app) |
| Work on **one service** (ParishAcutis, Diocese, Parish, Event, Donor, Congregation, Seminary, AIAssistant, JobPortal): its endpoints, tables, procedures, settings, frontend pages | `.claude/architecture/{S}/{backend,database,frontend}.md` first, then the `Platform` note it feeds. Their catalogues are companion files in the same folder, opened only when the task needs them: `endpoints.md`, `tests.md`, `features.md` (backend), `objects.md` (database), `pages.md` (frontend); Platform: `service-index.md`, `schema-index.md`, `api-usage.md` |
| Need to know **how data flows**: where a thing is added, which pages, reports, services or the AI reflect it, what must exist first (before a task that spans pages or services, or a question "why does this page show nothing") | `.claude/architecture/Platform/data-flow.md` (cross-service flows, sign-in, menu rights, files, setup order), then `.claude/architecture/{S}/dataflow.md` of the service |
| Look for a **document** (stack, commands, ports) | `Doc/README.md` |

Read the skill before writing the first line and use it as the checklist; re-check it before declaring the work done. If a rule conflicts with an established pattern in the repo, mirror the existing code and tell the user about the conflict instead of silently picking one. Where a standard lists this repo's own decision (backend-api-standards section 19), that decision wins.

## Commands

```powershell
# backend (from Source/Backend)
dotnet build CatholicConnect.slnx --no-incremental     # 0 errors and 0 warnings (warnings fail the build)
dotnet test CatholicConnect.slnx
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http     # http://localhost:5080 (start page: pick /swagger or /scalar)
dotnet test CatholicConnect.slnx --filter "FullyQualifiedName~ClassOrTestName"      # one class or test: filter on its name

# frontend (from Source/Frontend/{app}; each app is independent, there is no root package.json)
npm run dev                  # Vite dev server (ports 5181 and 5183-5187, seminary 5189, job-portal 5190)
npm run check                # tsc -b + eslint --max-warnings 0 + vite build (the frontend has no tests: no vitest, no test files, no npm run test)
npm run lint:fix             # eslint --fix
```

`Source/Frontend/catholicconnect` and `SourceChurch/` are not part of the eight-app layout above; leave them alone unless asked. The public participant portal of the Event API (`event-acutis`) and the empty `EventAcutis` backend skeleton were removed on 2026-12-07 on the owner's instruction; the Event API endpoints the portal called still exist.

## Finding code (Graphify graph)

If `graphify-out/graph.json` exists, use it before grepping `Source/` (check it with `scripts/setup-graphify.ps1 -Check`, exit 0 current, 1 behind: run `-Refresh`, about 3 minutes, nothing updates it by itself; every call takes about 6 s):

- Who uses a class: `graphify affected "usercontextdata" --depth 1 | head -40` (lowercase class name). A method: `graphify affected "ConversionHelper.ToSafeRichText()"`.
- Where a feature lives: `graphify query "<identifier words>" --budget 1500`. One symbol and its links: `graphify explain "<path>::<Symbol>"`.
- Exit code 3 means the name is ambiguous: retry with the lowercase name or the `path::Symbol` form.

The graph holds no tests, documents, configuration or `Program.cs` wiring, shows a SQL object once per script that defines it, and can be behind the code. It is a map, not the truth: open the real file before editing, trust the source when they disagree, grep when the graph is missing. Skip it for a change in one known file. Rules and decisions are in `.claude/architecture`, not in the graph. Details: `Doc/Tooling/Graphify.md`.

## Working agreements (all code)

- **Zero warnings, zero errors, no suppression, always (MUST).** Every change leaves the backend build (tests included) with no warning and no error, and the editor Problems panel empty for the files touched. Fix the cause: never add `#pragma warning disable`, `[SuppressMessage]`, `<NoWarn>`, or lower a rule severity, to get green. A warning or error you find in a file you did not touch is fixed or reported, not carried forward. Rule: `backend-api-standards` 0.16.
- **Never commit build output or IDE state:** `dist/`, `bin/`, `obj/`, `node_modules/`, `.vs/`, `.idea/`, `serilogs/`, `*.user`. The root `.gitignore` covers them in every folder. If `git status` lists one of them, extend an ignore file; never `git add` it.
- Do not commit, push or run destructive git commands unless asked. Do not put secrets in code, docs, settings or `.env*`: connection strings, SMTP and JWT values for real environments come from user secrets or environment variables. The committed Development JWT key is a generated development default; do not add more secrets.
- Prefer changing existing patterns minimally; match surrounding style, comment density and naming. If a document and the code disagree, the code wins: fix the document and say so.
- **Update the architecture notes in both places, in the same change** (`.claude/architecture/README.md`, "Updating together"). A change to a service (a new endpoint, table, stored procedure, script, setting, port, route, environment value, dependency, test, frontend page, or an open item that is settled or new) goes in that service's own notes, `.claude/architecture/{S}/{backend,database,frontend}.md`, **and** in the matching `.claude/architecture/Platform/{backend,database,frontend}.md` (its service index, ports, shared rule). A change to shared code (gateway, `CatholicConnect.Core`/`Unified`/`Persistence`, shared components, script rules) goes in the `Platform` note **and** in every service note that restates it. Update the matching document in `Doc/` as well. Search `.claude/architecture` for the thing you changed and fix every hit. Nothing enforces this automatically, so check it before you finish.
- **The AI knowledge catalog follows the Diocese and Parish portals (MUST).** A new or changed page, menu row, form field, action or endpoint of those two portals updates the catalog the AI chat answers from, in the same change: run `scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1` (it must show the drift you caused), re-extract, review and publish the Draft on the AI Knowledge page, answer any FAQ entry flagged Needs Review, then run it again with `-Update` and keep the snapshot. Procedure: `Doc/Backend/AIKnowledgeExtractor.md`, "Keeping the catalog current".
- A document that explains a part of the system lives in `Doc/Frontend/` or `Doc/Backend/`, not beside the code.
- Visual Studio or another IDE may be open on the folder and can lock directories while files are renamed: create files under their final names rather than renaming folders.

## Backend agreements

- Layers: Controller (one return line) -> Service (the only try/catch, `ResultArgs`, `AppLogger`) -> Repository (Dapper through `IDapperHandler`, Result DTOs) -> SQL Server stored procedures (`ActionId` from `DefaultNumber`); FluentValidation runs before the action and is authoritative. There is no Entity Framework.
- **Data layer files** (each service's Infrastructure project): `QueryText.cs` holds T-SQL text, `StoredProcedure.cs` holds procedure names and `Params.cs` holds SQL parameter names in nested classes (`Params.Common` for the shared ones, ActionId and paging; `Params.{Controller}` per API controller). A repository never writes SQL text, a procedure name or a parameter name inline.
- **Tests with the code:** a new controller, action, service or validator gets its tests in `Source/Backend/tests/` in the same change, in folders that mirror the source (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`). Run `dotnet test`.
- **Messages:** a constant goes into `CatholicConnect.Unified/MessageCatalog.cs` only when the code that uses it is shared by all services; otherwise into that service's own `Application/Constants/{S}MessageCatalog.cs`.
- **Conversions:** use `ConversionHelper` / `CommonMethods` in `CatholicConnect.Unified`. If a conversion is needed and none exists, add it there: a general one to `ConversionHelper.cs`, one for a distinct type or topic in its own file (`ConversionHelper.{Topic}.cs`), with only the methods needed and a caller in the same change. Never convert inline in a feature.
- **User context:** when a feature needs the signed-in user (audit columns, role checks, scope), it uses `CatholicConnect.Unified/Models/UserContextData.cs` and processes the values from it; never a second current-user class and never user values from the request.
- **Files:** `ApplicationFilePath:Doc_BasePath` is one common folder, the same in every service of an environment; each service keeps its files in its own portal folder under it, set in code (`AddFileHandlerSetup(configuration, FilePortalFolder.X)`, backend 0.18); no default and never the gateway's `wwwroot`.
- **Queries are fast by design (backend 0.28):** every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), SARGable predicates, typed parameters, set-based code, indexes created with the table, the execution plan checked on realistic volume before a procedure is done.
- **Database:** a table, column or stored procedure change is a numbered, re-runnable script in `Source/Database/2.Script/`, written with the code. Never edit an applied script. **SQL object rules (backend-api-standards 0.25):** an object (table, view, function, procedure) common to all services is created in `dbo`, any other object in the schema named after its service (`ParishAcutis`, `Diocese`, `Parish`, `Event`, `Donor`, `Congregation`, `Seminary`, `AIAssistant`, `JobPortal`; the `EventAcutis` schema exists in the database from script 001 and has no service now); procedures are named `{Schema}.usp_{Feature}_Manage` (one per feature, selected by `@ActionId`) or `{Schema}.usp_{Feature}_{Purpose}`; the ActionId value is always a `DefaultNumber` member (`CatholicConnect.Unified.Enums`), never a literal.
- **XML comments on every member, never `/// <inheritdoc />`** (anywhere: API, Application, Infrastructure, shared, tests). An implementing member writes its own full comment (backend-api-standards 0.8).
- **ActionIds are in order:** 1, 2, 3, ... with no gap and no reuse, always `(int)DefaultNumber.X` (0.25).
- **DTOs and Results use inheritance:** shared columns once in a base class; a derived class inherits the narrowest base that has the columns it needs (0.26).
- **Message wording is sentence case** ("Saved successfully.", "This field is required.", 0.27 item 7): only the first word of a sentence and proper names or acronyms start with a capital letter. Headings, labels and titles stay Title Case. Done for the shared catalogs and the Event service; the other services still carry Title Case in their own catalogs and move over when they are next worked on.
- **The API writes every user-visible message** (explicit `StatusCode` + `StatusMessage` from the catalog on every outcome, standard texts "Saved Successfully." / "Updated Successfully." / "Deleted Successfully."); the frontend shows it unchanged in a toast titled with the page name (0.27, frontend F-11).
- Business rules are authoritative on the server; any frontend copy is only a preview.

## Frontend agreements

- Work in the app of the API you change, `Source/Frontend/{kebab}` (`parish-acutis`, `diocese`, `parish`, `event`, `donor`, `congregation`, `seminary`, `job-portal`; dev ports 5181 and 5183 to 5187, `seminary` 5189, `job-portal` 5190). **Shared code (`src/app`, design system, tooling) is duplicated in every app, so a change to it is made in every app of the F-15 set (all apps except `seminary`, which is on the Seminary API but still outside the byte-identical set and follows `diocese`) in the same change and the shared files stay byte-identical (rule F-15; `parish` is the reference app).** Rules in `.claude/skills/frontend-standards/SKILL.md`, build notes in `.claude/architecture/Platform/frontend.md`.
- `npm run check` (from the app folder) must pass with zero warnings: typecheck, ESLint, build (the frontend carries no tests, mocks or demo page). No lint or TypeScript suppression. Run it in every app you touched.
- Pages in `src/modules` compose shared components only (no `className`, `style` or raw HTML); shared UI lives in `src/app/components`.
- Server calls go page -> hook -> service -> `httpClient`; never inline URLs or secrets. Business rules stay on the server.
- **Use the shared loaders for every wait (F-13)** and **bind growing lists on the server (F-14):** `DataTable` `server` prop, `PageQuery` / `PagedResult<T>`, debounced search.
- **Labels are Title Case (F-12):** every control label, button text, tab, menu item, column header and page title ("First Name", "Save Changes", "Parish Details").
- **No message text is built in the UI (F-11):** a toast shows the page title and the API's `statusMessage` unchanged, for example "Parish Details" / "Saved Successfully.".
