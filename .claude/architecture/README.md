# Architecture notes (knowledge base)

How the system is built today, written from the real code. They are the first thing to read before changing anything and **the last thing to update when you change it**. Every Claude file of this repository lives in this repository-root `.claude/` folder (skills and these notes), and the one instruction file is the root `CLAUDE.md`; the sub-projects (`Source/Frontend`, `Source/Backend`, `Source/Database`) have none of their own. Documents for people (stack, commands, ports) are in `Doc/`.

There are two levels, the same way for every API:

1. **One folder per API service**, holding that service's own notes in three files: `backend.md`, `database.md`, `frontend.md`. They are reference notes, not skills (they were named `SKILL.md` until 2026-11-17; nothing auto-loads them, `CLAUDE.md` and the skills point to them).
2. **`Platform/`**, the overall notes of the whole system (`Platform/backend.md`, `Platform/database.md`, `Platform/frontend.md`), for what belongs to no single service: the gateway, the shared projects, the request flow, JWT, logging, the database plumbing and script rules, and how the React app is built.

```
CLAUDE.md                       the one instruction file (backend and frontend): standards to load, commands, working agreements
Doc/                            README.md index, Frontend/{README,ARCHITECTURE}.md, Backend/README.md, Tooling/Graphify.md (the local code graph; `.graphifyignore` and `scripts/setup-graphify.ps1` at the repo root; it finds code, these notes hold the rules)
.claude/
  architecture/
    README.md                   this file
    Platform/backend.md   overall: .NET 10 microservices behind the YARP gateway, shared projects, request flow, ResultArgs, JWT, logging, settings, ports, open items
    Platform/database.md  overall: SQL Server databases (CatholicConnect, CatholicConnect_AuditLog), Source/Database script folders, Dapper with QueryText.cs / StoredProcedure.cs / Params.cs, audit tables, open decisions
    Platform/frontend.md  overall: the React app (stack, layout, data layer, auth, components, rules in force, open items)
    ParishAcutis/  {backend,database,frontend}.md     port 5081  /parish-acutis
    Diocese/       {backend,database,frontend}.md     port 5083  /diocese
    Parish/        {backend,database,frontend}.md     port 5084  /parish
    Event/         {backend,database,frontend}.md     port 5085  /event   (frontend: the staff app `event` 5185; the public participant app `event-acutis` was removed on 2026-12-07)
    Donor/         {backend,database,frontend}.md     port 5086  /donor
    Congregation/  {backend,database,frontend}.md     port 5087  /congregation   (RC10, 2026-11-23: the Congregation portal API, moved out of Diocese; frontend: the app `congregation` 5187)
    Report/        {backend,database,frontend}.md     port 5088  /report  (code in src/Report and tests/Report, not src/Services; no frontend app)
    Seminary/      {backend,database,frontend}.md     port 5089  /seminary   (the Seminary Portal API: sign-in, Administration, Admissions, Seminarians, Formation, Evaluations, Academics, Internships and Milestones, 100 endpoints in endpoints.md; tables and procedures in scripts 612 to 625 and 628 to 635, applied to the development database on 2026-12-01, and 636 and 637 (Acutis side, applied 2026-12-01); seminaries and their first Administrator are created in the Diocese, Congregation and Parish Acutis portals; frontend: the app `seminary` 5189, on the API)
    AIAssistant/   {backend,database,frontend}.md + endpoints.md     port 5082  /ai-assistant  (2026-12-07: the AI Integration module, Phase 1 built; 2026-12-08: the token savings and, the same day, any provider (three adapters for the four kinds), models per customer, the chat model choice and a platform key stored encrypted, then many keys per customer with a blocked reason, then the AI actions and the in-chat form, then the chat history (rename, archive, thumbs, 2026-12-14), then the AI Security report and, the same day, the feedback learning with the AI Customer Report and AI Feedback pages (2026-12-15): 85 endpoints on 15 controllers in `endpoints.md` (81 until the two report pages, 78 until 2026-12-15, 74 until 2026-12-14, 71 on 2026-12-08) (the portal chat and status, and the Acutis staff management of customers (own keys and linked platform keys), usage, keys, providers, knowledge with its freshness check, rules, and the FAQ answer store with the top questions), SQL schema AIAssistant scripts 001 to 030 (the baseline rebuilt on 2026-12-14, 39 tables and 44 procedures with the AI Security report of 2026-12-15, not yet applied to any database; own folder `Source/Database/AIAssistant/`; the old history 001 to 058 and 070 to 082 is what the shared development database holds, applied: 001 to 052 on 2026-12-08, 053 to 058 and 070 to 072 on 2026-12-09, 073 to 081 on 2026-12-10, 082 on 2026-12-11, not to Pilot, Staging or Live); no frontend app of its own: seven management modules in parish-acutis, the chat side panel in diocese and parish)
    JobPortal/     {backend,database,frontend}.md     port 5090  /job-portal   (scaffolded 2026-12-02; JP0 CFR sign-in, JP0b password sign-in, JP1a job post, JP1b application forms, JP1c skill list, JP2 who can see a job, JP3 seeker profile and JP4 find and apply in progress; frontend: the app `job-portal` 5190)
    Institution/   {backend,database,frontend}.md     port 5091  /institution   (Institutions IN2: the Institution portal API, the tenth service with Report, Seminary and AIAssistant, on 5091 since 2026-12-07 (5089 before); frontend: the app `institution` 5191)
  skills/                       each skill: SKILL.md (rules and checklist) + references/ (templates and detail, read only when needed)
    backend-api-standards/      coding rules for every backend change
    frontend-standards/         coding rules for the frontend
    database-change/            tables, columns, indexes, procedures, scripts, seed rows
    security-review/            OWASP / API Top 10 checklist for this stack
    microservice-scaffold/      creates (and removes) a backend service, including its notes folder
    legacy-migration/           rules and process for converting a module of the legacy CHMS system (phases, logs, tests, gates)
  rules/                        short path-scoped rules, loaded only when Claude touches a matching file (backend, database, frontend, security)
  agents/                       subagents that read the heavy standards in their own context: standards-reviewer, security-reviewer, doc-sync
  commands/                     slash commands for recurring work: /new-endpoint, /new-db-change, /phase-close, /pre-release-check
  phases/                       migration control files per service (the plan, a folder per phase with PHASE, LOG, SUMMARY and TEST); markdown only
Source/Tests/                   test assets that are not xUnit: E2E/{S}/{phase}/*.ps1, Database/{S}/{phase}/*.sql, Performance/ (moved out of .claude/phases on 2026-11-17)
```

The gateway (`CatholicConnect.Gateway`, port 5080) has no folder of its own: it is covered by `Platform/backend.md`.

## What each file of a service folder covers

| File | Covers (paths from the repo root) |
|---|---|
| `{S}/backend.md` | `Source/Backend/src/Services/{S}/` and `Source/Backend/tests/Services/{S}/` (for `Report`: `Source/Backend/src/Report/` and `Source/Backend/tests/Report/`): identity (port, gateway prefix, Swagger document, log name, schema, file folder), projects and namespaces, the feature skeleton, registrations, the endpoint table, settings, tests, run commands, open items |
| `{S}/endpoints.md` | section 4 of `backend.md`, moved out on 2026-11-17 for the services with a large endpoint table (Parish, Event, Diocese, Donor, ParishAcutis; Congregation since it was created in RC10; Seminary since its module 2, 2026-11-30; Institution since it was created in IN2): every controller and action with route, request, response, procedure and tests. `Report` and `JobPortal` keep their short section 4 in `backend.md`; `AIAssistant` has had an `endpoints.md` since 2026-12-07 (81 actions since the AI Security report of 2026-12-15, 78 since the chat history and favorite change of 2026-12-14; 74 since the in-chat form of 2026-12-10; 71 on 2026-12-08: 64 after the token savings, 68 after any provider and models, then many keys per customer; 72 after the AI actions). An endpoint change is made here |
| `{S}/features.md`, `{S}/tests.md`, `{S}/objects.md`, `{S}/pages.md` | catalogue sections moved out of the layer note on 2026-11-17 (same text), only where the section was large: `features.md` = "What exists" of `backend.md` (Event, Donor, ParishAcutis); `tests.md` = "Tests" of `backend.md` (Parish, Event, Donor, Congregation, Seminary); `objects.md` = "Objects of this service" (and, for Parish, "Data-layer files") of `database.md` (Parish, Diocese, Donor, Event, ParishAcutis, Congregation, Institution); `pages.md` = "What the app contains" of `frontend.md` (Parish, Diocese, Donor, Event, ParishAcutis, Congregation, Institution). The layer note keeps the numbered heading and a pointer. Open the companion file only when the task needs it |
| `Platform/service-index.md`, `Platform/schema-index.md`, `Platform/api-usage.md` | the three per-service index tables moved out of the Platform notes (same text): the service index of `backend.md` section 3.1, the schema index of `database.md` section 2.0, "API usage per service" of `frontend.md` |
| `{S}/database.md` | the SQL side of the service: schema `{S}`, its tables, stored procedures, functions and seed rows, `QueryText.cs` / `StoredProcedure.cs` / `Params.cs` of its Infrastructure project, its numbered scripts in `Source/Database/2.Script/`, its audit and log tables, open items |
| `{S}/frontend.md` | the service's own React app (`Source/Frontend/{kebab}`; all apps are in the rule F-15 set; `Report` has no app, its note says how `parish-acutis` reaches it with the DevExpress viewer; `AIAssistant` has no app either, its note names the apps that hold its pages: `parish-acutis`, `diocese`, `parish`): its dev port, its `API_PREFIX` key in `app/config/apiRoutes.ts`, module, pages, routes, service, types, gaps |

| Platform (overall) layer | Code it covers (paths from the repo root) | Notes file |
|---|---|---|
| Backend | `Source/Backend/{src/Gateway,src/Shared,tests/Gateway,tests/Shared}/`, `Source/Backend/{.editorconfig,Directory.Build.props,CatholicConnect.slnx}` | `Platform/backend.md` |
| Database | `Source/Database/{1.GoLiveScript,2.Script}/` (the rules and the order of all SQL), `Source/Backend/src/Shared/CatholicConnect.Persistence/`, `Source/Backend/src/Shared/CatholicConnect.Core/Extension/SerilogExtension.cs` (audit tables) | `Platform/database.md` |
| Frontend | `Source/Frontend/` (the shared app code that every app copies (reference app `parish`): components, data layer, tooling, and the list of apps and ports) | `Platform/frontend.md` |

The tests (`Source/Backend/tests/`; no frontend app has tests, mocks or a demo page, owner instruction 2026-11-17) are covered inside the note of the code they test.

## Data flow notes (2026-12-17)

Besides the three layer notes, each portal service has a `{S}/dataflow.md` and the platform has `Platform/data-flow.md`: for each entity the one page that writes it and the pages, reports, services and the AI that reflect it, the chains from page to endpoint to procedure to table to the page that shows it, what must exist first (setup order) and a "where do I add X" table. Read the one of the service before a task that spans pages; **update it in the same change** when a flow, a prerequisite or an owner page changes (a new page that reads or writes shared data, a new status, a new dependency between pages). They were written from the code; a line marked "unverified" was not proven.

## Updating together: a service note and the Platform note

A fact lives in two places: in the note of the service it belongs to (the detail) and in the `Platform` note that summarises all services (the index, the shared rule). **Change both in the same change, never only one.** The service notes are copies of one template, so a Platform change that touches what every service restates is made in every service note (ten, with `Report`, `Seminary`, `AIAssistant`, `JobPortal` and `Institution`) the same way.

### A service changes -> its own note and the Platform note

| You change in service `{S}` | Update in `{S}/` | Also update in `Platform/` and elsewhere |
|---|---|---|
| An endpoint (controller, action, route, DTO, procedure it calls) | `endpoints.md` (endpoint table) | `Platform/service-index.md` (endpoint count of `{S}`); `backend` section 3 (or `features.md`) when it introduces a new pattern |
| Port, gateway prefix, Swagger document, log name, launch profile | `backend` section 1 | `backend` sections 0 (diagram), 1.2 and 1.4 (ports, next free port); `frontend` index and `API_PREFIX`; `Doc/Backend/README.md`, root `README.md`, the port tables of `microservice-scaffold` and `backend-api-standards` section 19 |
| A setting, environment value, dependency or DI registration | `backend` sections 3 and 5 | `backend` sections 1.2 and 2.8 when it differs from the other services or is new for all; the same line in every other service note that restates it |
| A test project or test | `tests.md` (or `backend` section 6 where the service has no `tests.md`) | `Platform/backend.md` section 1.5 and the test column of `Platform/service-index.md` |
| A table, column, index, constraint, procedure, function, seed row or script | `objects.md` (the inventory; `database` section 2 where the service has none) | `Platform/schema-index.md` (counts, script name) and, for a new rule, `Platform/database.md` sections 3 and 6; `Source/Database/2.Script/README.md` (script index) |
| `QueryText.cs`, `StoredProcedure.cs` or `Params.cs` of `{S}` | `objects.md` (the data-layer files section; `database` section 3 where the service has none) | `Platform/database.md` section 3 only when a convention changed |
| A frontend module, page, route, service or type for `{S}` | `pages.md` (the inventory; `frontend` section 2 or 3 where the service has none) | `Platform/api-usage.md` (the row of `{S}`), and `Platform/frontend.md` "Layout" when a new module appears; `API_PREFIX` when the key is new |
| An open item is settled or raised | the item in `{S}/` | the same item in the Platform open-items list (`backend` section 7, `database` section 6, `frontend` Open items) |
| A service is added or deleted | create or delete its folder | all of the above, see the `microservice-scaffold` skill |

### Platform changes -> every service note that restates it

| You change in `Platform/` | Update in `Platform/` | Also update in every `{S}/` |
|---|---|---|
| A shared backend project (`BaseController`, `ResultArgs`, middleware, `Params.Common` shape, message catalog, the standard `ServiceExtension` registrations) | `backend` sections 1.1, 2 | `backend` section 3 (what exists, registrations) |
| Settings keys, JWT, SMTP, file handler, CORS | `backend` sections 2.5 to 2.9 | `backend` section 5 |
| Logging or the audit tables | `backend` 2.7, `database` 2.1 | `database` section 4 |
| Schema, script, naming or `ActionId` rules | `database` | `database` sections 1 to 3 |
| A shared frontend component, the data layer, a rule F-n, the environment files | `frontend` | `frontend` of each service that uses it (today `Parish`) |
| A new shared decision (for example which service issues tokens) | the open-items list | the open item in each service note that mentions it |

### How to check before you finish

1. Search for the thing you changed: `grep -rn "<term>" .claude/architecture` (a port, a route, a setting name, a table, an `API_PREFIX` key) and make sure every hit still tells the truth.
2. The three index tables of `Platform` (`Platform/service-index.md`, `Platform/schema-index.md`, `Platform/api-usage.md`) must match the real code: endpoint counts, objects and scripts, and what the app has for each service.
3. If a document in `Doc/` or a port table also states it, update that too (see the list at the end of this file).
4. If the code and a note disagree, the code wins: fix the note and say so.

## Rules

1. **Update the notes with the change, in both places.** A change to a service is recorded in that service's own `backend`, `database` or `frontend` note **and** in the matching `Platform` note (its index, ports, shared rule); a change to something shared (gateway, shared project, shared component, script rules) is recorded in the `Platform` note **and** in every service note that restates it. The tables in "Updating together" say which sections. Update the document in `Doc/` that describes it as well. If the code and a note disagree, the code wins: fix the note.
2. **Nothing enforces this automatically.** There is no hook and no CI check on the notes; it is a working agreement (root `CLAUDE.md`). Check it before you finish a change.
3. **A new service gets its folder in the same change** (`architecture/{S}/{backend,database,frontend}.md`), copied from an existing service folder and adapted; a deleted service loses its folder (`microservice-scaffold` skill). Add it to the tree above, to the port tables (`microservice-scaffold`, `backend-api-standards` section 19, `Platform/backend.md` section 1.2, `Doc/Backend/README.md`, the root `README.md`) and to `API_PREFIX` in the frontend.
4. To cover a new code folder that no note covers, add it to the tables above and to the matching note.
5. **Backend work comes with its tests and its scripts** (`backend-api-standards` rules 0.23 and 0.24): a new controller, action, service or validator has its tests in `Source/Backend/tests/` in the same change, and a table, column or stored procedure change is a numbered script in `Source/Database/2.Script/` in the same change.
6. **Nothing is invented.** A service note says "none yet" or "to be supplied by the owner" until the code or the owner says otherwise.

## Skills and documents

- `skills/backend-api-standards/SKILL.md`: coding rules for every backend change (controller, service, repository, validator, query, stored procedure call, tests, scripts), including the build-enforced `Source/Backend/.editorconfig`. Section 19 lists the decisions of this solution and section 20 the known deviations in existing code.
- `skills/frontend-standards/SKILL.md`: coding rules for every frontend change.
- `skills/microservice-scaffold/SKILL.md`: creates a new backend service (projects, ports, appsettings, solution and gateway entries, notes folder). Its port table and the port table in `Doc/Backend/README.md` must stay in step with `Platform/backend.md` section 1.2.
- `Source/Database/README.md`: the rules of the two script folders.
