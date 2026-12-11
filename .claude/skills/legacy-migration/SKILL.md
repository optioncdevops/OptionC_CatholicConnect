---
name: legacy-migration
description: Rules and process for migrating a module of the legacy CHMS system (D:\Project\OptionC_CHMS) into Catholic Connect: analysing a legacy page or API, planning or running a phase, writing PHASE, LOG, SUMMARY and TEST files, designing tables and procedures from legacy ones, and the gates for closing a phase.
---

# Legacy Migration (CHMS -> Catholic Connect)

The old system defines **what** must work; the other skills and the existing code define **how** it is built. This skill adds only what a conversion needs: where the old code is, how a module is split into phases, what each phase must write down, how to decide between copying and fixing, how to optimise, and how to prove nothing was missed.

Worked example (read it once): `Doc/Migration/DiocesePortal/` (README = decisions and phases, MAPPING = checklist, Inventory = legacy analysis) and the Diocese service built from it; the Parish Portal migration (`Doc/Migration/ParishPortal/`, `.claude/phases/Parish/`) follows the same layout with a menu inventory (`Inventory/0_menu.md`) and one inventory file per area. Phase control files of every migration live in `.claude/phases/{S}/`.

## 0. What this skill defers to (never restate it, never contradict it)

| Topic | Owner |
|---|---|
| Backend code: layers, one-line rules, `ResultArgs`, validators, XML comments, tests, messages, `UserContextData`, build rules | `.claude/skills/backend-api-standards/SKILL.md` (rules 0.1 to 0.28, section 19 decisions) |
| New service skeleton | `.claude/skills/microservice-scaffold/SKILL.md` |
| Frontend code: structure, data layer, forms, tables, loaders, labels, messages, shared code in the apps of the F-15 set | `.claude/skills/frontend-standards/SKILL.md` (F-1 to F-27: feature module layout with its own services, types and validators, shared converters, stable ids, form pages, `location.state` routes) |
| Tables, procedures, scripts, `ActionId`, paging, indexes | `Source/Database/README.md`, `.claude/architecture/Platform/database.md`, the service's `database.md` |
| Where notes go and what changes together | `.claude/architecture/README.md` ("Updating together") |

If one of those and the repo's code disagree, mirror the code and tell the user. If this skill and one of those disagree, the other skill wins; fix this file.

## 1. Where things are

| Item | Location |
|---|---|
| Legacy root | `D:\Project\CHMS_SRC` (read its `CLAUDE.md` once; older documents still name `D:\Project\OptionC_CHMS`, the same source under its previous folder name). Never modify it |
| Legacy frontends | `Frontend/optionc-{acutis,diocese,parish}/src` (React 18, Redux Toolkit, MUI / antd / Tailwind 3, axios, Formik); the API host is a hard-coded `Config.jsx`, every call is `axiosInstance.{verb}("/Controller/Action")` |
| Legacy backend | `Backend/OptionC_CHMS`: `CHMS.API/Areas/{Area}/*Controller.cs` -> `CHMS.Service` -> `CHMS.Repository` -> `CHMS.DBEngine` (ADO.NET); procedure names in `CHMS.Framework/StroredProc.cs`; DTOs in `CHMS.Models`; messages in `MessageCatalog.cs` |
| Legacy database | `optionccom_chms` on the legacy server, **read only**: `OBJECT_DEFINITION`, `sys.columns`, `sys.indexes`, row counts. Older definitions are in `Scripts/optionccom_chms/{old,new}` |
| Legacy database (EcoSystem: Event and Donor) | `optionccom_catholicsoft`, **read only**, the same way |
| New database | `optionccom_parish` on the development server, except **Donor, which uses `optionccom_ed`** (owner decision 2026-11-14; `.claude/phases/Donor/PHASES.md` open item 6) (`optionccom_parish` is one database for the other services; the committed placeholder name `CatholicConnect` is a deployment value). All objects of the new system are created **only** in these databases, by numbered scripts |
| New code | `Source/Backend/src/Services/{S}`, `Source/Frontend/{kebab}`, `Source/Database/2.Script` |
| Legacy analysis and checklist | `Doc/Migration/{Module}/` (`README.md`, `MAPPING.md`, `Inventory/`) |
| Phase control files | `.claude/phases/{S}/` (section 3) |

### 1.1 Secrets (hard rule)

- A connection string, password, key or token of the legacy or the new system is **never** written to a file of this repository, a document, a log, a test file, a script or a chat answer. Name the setting (`ConnectionStrings:ConnString`) only.
- The new connection string goes into the service's user-secrets (`dotnet user-secrets set "ConnectionStrings:ConnString" "<value>" --project <API project>`; the API project needs a `UserSecretsId`) or the environment variable `ConnectionStrings__ConnString`. Scripts and `sqlcmd` calls read the password from an environment variable (`SQLCMDPASSWORD`), never from the command text kept in a file.
- Legacy data is read, never copied, unless the module's decision says "copy" (the default is **start empty**, decision D3 of the Diocese migration); no personal data goes into a script, a test or a document.

## 2. Vocabulary

| Term | Meaning |
|---|---|
| Module | a business area of the legacy app (for example "Diocese master", "Liturgy calendar") |
| Phase | a group of modules built, tested and closed together; numbered 0, 1, 2, ...; one folder of `.claude/phases/{S}/` |
| Item | one row of `MAPPING.md`: old page -> old API -> old DB -> new page -> new API -> new DB |
| Parity | the new feature does what the legacy feature *legitimately* does (same business result), not a copy of its defects |
| Decision | a recorded choice (copy / fix / drop / defer) with its reason; the register is in the module `README.md` |
| Gate | a condition that must hold before the phase may move to the next state (section 6) |

## 3. The phase control files (MUST maintain)

Each service being migrated has this tree (create it with the first phase; the templates are in section 3.2):

```
.claude/phases/
  README.md                         how this folder works, index of services
  {S}/
    PHASES.md                       the plan and the status board of every phase (one row per phase) + decision pointers
    phase-{N}-{slug}/
      PHASE.md                      scope, items (checklist), design, dependencies, definition of done
      LOG.md                        append-only work log: date, what was done, evidence, problems, decisions
      SUMMARY.md                    written when the phase closes: the actual status, what exists, what differs from the plan, open items
      TEST.md                       test plan and results: every case with steps, expected, actual, status, evidence
```

Rules:

1. **Update as you go, not at the end.** An item changes state in `PHASE.md` and gets a `LOG.md` line in the same change as the code. `PHASES.md` shows the real state of every phase at all times.
2. **LOG.md is append-only.** One entry per working session or step: `YYYY-MM-DD HH:MM  [area]  what  ->  result / evidence`. A failure, a wrong turn or a skipped step is logged as it happened; never rewrite history.
3. **SUMMARY.md states facts, not hopes.** Counts (endpoints, procedures, tables, tests), commands run with their results, what was *not* done, every deviation from `PHASE.md`, every open item. Use the status words of section 3.1 only.
4. **TEST.md is the proof.** A case without a recorded actual result is "Not Run". The phase may not be closed with a "Fail" or a "Not Run" in a case marked Required.
5. **Nothing is invented.** A figure in a file comes from a command output of this session or from the legacy analysis; say where.
6. The phase files mention secrets by setting name only (section 1.1).

### 3.1 Status words

| For | Words |
|---|---|
| Phase | `Not Started`, `Analysing`, `Designed`, `In Progress`, `Built`, `Testing`, `Closed`, `Blocked` |
| Item (same as `MAPPING.md`) | `Not Analyzed`, `Analyzed`, `In Progress`, `Migrated`, `Tested`, `Verified`, `Blocked`, `Deferred`, `Dropped` |
| Test case | `Not Run`, `Pass`, `Fail`, `Blocked`, `N/A` (with the reason) |

`Migrated` = built and compiles. `Tested` = unit-tested and checked end to end against the development database through the API. `Verified` = also accepted by the owner in the browser against the legacy behaviour; only the owner moves an item to Verified.

### 3.2 Templates

**Full rule in `references/phase-files.md`. Read it when you create a new PHASE.md, LOG.md, SUMMARY.md or TEST.md.**

## 4. Process of a phase

1. **Analyse.** Read the legacy page, its Redux files, every API literal it calls, the controller -> service -> repository chain, and the procedure definition (Scripts folder, else read-only from `optionccom_chms`). Record fields, validations, grids, actions, rules, messages, permissions, side effects (mail, files, triggers, other databases), and defects, in `Doc/Migration/{Module}/Inventory/`. Extract every `"/Controller/Action"` literal with a search so no call is missed.
2. **Map.** One `MAPPING.md` row per page and per workflow (section 3.1 words). A legacy item with no row is a defect of the analysis.
3. **Decide.** For each legacy defect, security hole and integration, record the decision (section 5). Ask the owner only when the choice changes the design and no default below applies.
4. **Design.** Tables and procedures first (section 7), then endpoints and DTOs (section 8), then pages (section 9). Reuse what exists: `dbo.Diocese`, `dbo.Parish`, `dbo.UserDetails`, `dbo.Role`, `dbo.Country`, `dbo.State` and the shared code in `CatholicConnect.Unified` / `Core` / `Persistence`; search the repo before creating anything.
5. **Script and apply.** Numbered scripts in `Source/Database/2.Script`; apply to `optionccom_parish` twice (re-runnable); check list plans on 100,000 rows (backend 0.28); record the plan check in the script header.
6. **Backend.** Constants first (`ApiActionName`, `Params`, `StoredProcedure`, `QueryText`, message catalog), then DTOs / Results, repository, service, validator, controller, DI, tests, exactly as `backend-api-standards` section 3.
7. **Frontend.** In the app of the API (`Source/Frontend/{kebab}`), one feature module built to the layout of the frontend standards (F-1), placed by its menu: `src/modules/{group}/{feature}` when the menu group has two or more feature modules, `src/modules/{feature}` when it has one (F-30), moving the first module into the group when the new one is the second: types, validators (limits as named constants), service (API only), hooks, utils, pages, routes, barrel; the menu entry. Shared code only in all six apps (F-15).
8. **Test.** Section 10. Fill `TEST.md`.
9. **Review the phase against the legacy (section 11).** Fix what is missing, then re-run the tests.
10. **Close.** Write `SUMMARY.md`, set the states in `MAPPING.md`, `PHASES.md` and the architecture notes (both places) and `Doc/`; run the gate list (section 6). A migrated Diocese or Parish page is a page of the AI knowledge catalog: run `scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1`, re-extract, review and publish, then `-Update` (`Doc/Backend/AIKnowledgeExtractor.md`).

Do one phase at a time. A later phase never starts while an earlier phase has a failing gate, unless the owner says so and the log records it.

## 5. Copy, fix, drop or defer (decision rules)

| Legacy finding | Default decision |
|---|---|
| Business rule the user sees (validation, calculation, workflow, message meaning) | **Copy** the rule; the server is authoritative, the frontend schema mirrors it |
| Defect (crash, wrong result, dead code, hard-coded id, field that never saves) | **Fix**; list it in `SUMMARY.md` under "defects fixed"; never reproduce a bug for parity |
| Security hole (no `[Authorize]`, ids from the browser, reversible passwords, password-less sign-in, role chosen by the client, secrets in code or bundle, files in a public folder, user enumeration) | **Fix** (security decisions D7 to D9 of the Diocese migration: hashed passwords, scope from the token, permissions enforced on the server). Never reproduce |
| Integration with another system (SSO, EDV / EcoSystem sync, Google, mail provider, external feed) | **Defer** (log a Blocked item, keep an interface point); implement only when the owner asks |
| Feature that is dead code, hidden, duplicated or unused | **Drop** with the reason in the log, after confirming nothing calls it (search the legacy source) |
| Data in the legacy database | **Do not copy** (start empty) unless the module README says otherwise; lookup lists are re-seeded in a script with their legacy ids |
| UI look and framework (MUI, antd, Formik, Redux, themes) | **Rebuild** with the shared components; copy the *behaviour and field list*, not the markup |

A decision that is not in the table and changes the design is asked of the owner (one short question with a recommendation) before the design is written.

## 6. Gates (a phase is `Closed` only when all hold)

**Full rule in `references/gates.md`. MUST be read before a phase is marked Closed (the /phase-close command loads it).**

## 7. Database conversion rules

Start from the legacy procedure text and tables, then redesign; never port a procedure line by line.

| Legacy habit | New structure |
|---|---|
| Table `dbo.UserDetails`, `acutis.*`, `Diocese.*`, no keys or foreign keys | `{Schema}.{Feature}` singular, `PK_`, `FK_`, `UX_`, `IX_`, `DF_`; `int IDENTITY` keys; real foreign keys; shared master data in `dbo`, service-only data in the service schema (rule 0.25) |
| Many procedures per screen (`GetX`, `SaveX`, `DeleteX`, `GetXById`) | one `{Schema}.usp_{Feature}_Manage` selected by `@ActionId` (1 insert, 2 update, 3 delete, 4 get by id, 5 list, 6+ specific, in order, no gap) plus `usp_{Feature}_{Purpose}` for a distinct job |
| `SELECT *`, whole-table lists paged in the browser | explicit columns; paged, sorted (`CASE` whitelist + unique tie-breaker) and searched (prefix `LIKE`) in SQL; total count as the second result set |
| Dynamic SQL, cursors, `WHILE` loops, scalar functions over rows, `NOLOCK` | set-based statements, parameterised; table-valued input (`READONLY` table type) for batches; none of the others |
| Reversible password encryption in SQL | kept on purpose (owner decision 2026-11-10: administrators read passwords): AES-256 in SQL Server with one key kept inside `dbo.fn_PasswordEncrypt` / `dbo.fn_PasswordDecrypt` (`042_dbo_PasswordEncryption.sql`, rewritten 2026-11-17 so a restored copy needs no key step), `dbo.usp_Password_Encrypt` (many rows: `dbo.fn_PasswordEncrypt`) to save, `dbo.fn_PasswordMatches` to check, `dbo.fn_PasswordDecrypt` to read; the API passes the typed password to the procedure, no hashing in C#, no password in any result; `PasswordEncrypted` is mandatory (script `050`) and `PasswordHash` is removed |
| Implicit conversions, string ids, `varchar` vs `nvarchar` mix | parameter type and length = column type; `nvarchar` for names; `datetime2` UTC; `decimal(18,2)` money |
| Hard-delete or ad-hoc flags | `IsDeleted` soft delete where the legacy screen deletes; audit columns `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt` stamped by the server from `UserContextData` |
| Multi-table writes without a transaction | `SET XACT_ABORT ON`, `BEGIN TRY` / `BEGIN TRANSACTION` / `COMMIT`, `BEGIN CATCH` / `ROLLBACK` / `THROW` |
| Triggers that copy data to other databases | not reproduced (deferred integration); document the legacy trigger in the inventory |
| Status code returned by the procedure (`-91`, `200`) | the procedure raises a typed failure (`THROW` with a number or an output code); the service maps it to a catalog message and status |

Script file names `{NNN}_{Schema}_{Topic}.sql`, next free number, one flat sequence, never edit an applied script. The header lists the objects, the ActionIds, the indexes relied on, and the plan check. Apply and verify with `sqlcmd -C` using `SQLCMDPASSWORD` from the environment.

## 8. Backend conversion rules

- One controller per legacy controller or per feature, actions as `api/v1/{Controller}/{Action}`, ids in the query string, one return line, `[Authorize]` on everything except sign-in, validators for every input DTO.
- The user, the diocese / parish scope and the role come from `UserContextData` (the token), never from the request. A legacy parameter such as `userId`, `dioceseId`, `createdBy` that the browser used to send is removed from the DTO.
- Messages come from the service catalog in Title Case; the status codes are explicit on every outcome (rule 0.27).
- Excel import / export uses the shared helper over BSoft.XlsxForge (decision D11), never GemBox or OLEDB.
- File upload/download only through the file handler rooted at the service's portal folder under the common `Doc_BasePath` (backend-api-standards 0.18); never a public folder.
- Mail sending stays off (`SMTPMailConfig:SendMailFlag = 0`) until the owner provides values.
- Which service issues tokens for users of the migrated app is a decision in the module README (Diocese issues the diocese users' tokens, D1); a new issuer reuses `JwtTokenGenerator`'s approach and the shared `JWTSetting`.

## 9. Frontend conversion rules

- Work in the app of the service. Copy the legacy **route names, field list, validations, grid columns, filters, actions and permissions**; rebuild the markup with the shared components (F-6) and Title Case labels (F-12).
- No Redux: server state in TanStack Query, form state in react-hook-form + zod, UI state local. A legacy `localStorage` key holding a session or role is replaced by the app's auth store; nothing is "encrypted" in the browser.
- Lists are server-bound (F-14), every wait uses the shared loaders (F-13), every message comes from the API (F-11).
- No mock data, no test files and no demo page in the frontend (owner instructions 2026-11-10 and 2026-11-17, standard F-7 and F-9); a feature service calls the API only; the frontend is checked by `npm run check` and by the owner in the browser, the API by the `e2e-phase{N}.ps1` script.
- Legacy shell features (dark mode, skin, RTL, footer type, navbar type, mono-chrome, semi-dark): keep only what the shared app already has; list the rest as `Dropped` in the log.

## 10. Testing (every phase has a TEST.md)

| Layer | What | How it is recorded |
|---|---|---|
| Database | scripts apply twice; row-level checks of each ActionId (success, not found, duplicate, invalid); list plan on 100,000 rolled-back rows | commands and result lines in `TEST.md` and the script header |
| Backend unit | service, validator, controller, security (anonymous refused, other scope refused, Read Only refused) tests in the mirrored test folders | `dotnet test` count before and after |
| Backend end to end | scenario script run against the API and the development database through the gateway where possible: a case per endpoint and per business rule, including the refusal cases; test data created is removed afterwards | case table with the HTTP status and the message returned |
| Frontend | `npm run check` (typecheck, ESLint, build) in each app touched; the review greps of the frontend standards (section F) and the id / placeholder check | command results |
| Parity | for each item, the legacy behaviour (from the inventory) versus the new behaviour; where a legacy database copy exists compare outputs | "Parity" column of the cases |
| Security | no password or hash in any answer; token scope respected; anonymous and wrong-role calls refused; secrets search | cases |
| Not possible here | a browser click-through: write the manual cases (steps and expected) for the owner and mark them `Not Run`, never `Pass` | the owner fills them |

A test that was not run is reported as not run. Test data is fictional, created by the test and removed by the test.

**Where the test files live (since 2026-11-17).** `TEST.md` stays in the phase folder of `.claude/phases/{S}/phase-N-.../`. The scripts it describes are not knowledge files and live under `Source/Tests/`, in the same `{S}/phase-N-.../` subfolder: end-to-end `*.ps1` in `Source/Tests/E2E/`, database checks (`db-test-*.sql`, `db-plan-*.sql`) in `Source/Tests/Database/`. A script finds the repository root with `$PSScriptRoot` and five levels up (`'..\..\..\..\..'`); copy an existing script when you write a new one.

**Where the detail lives.** `references/phase-files.md` holds the templates of PHASE, LOG, SUMMARY and TEST (section 3.2); `references/gates.md` holds the gates (section 6) and the self-review (section 11), which MUST be read before a phase is closed.

## 11. Phase self-review (the "did I miss anything" pass, MUST run before closing)

**Full rule in `references/gates.md`. MUST be run before closing a phase.**

## 13. Resuming a migration that was stopped

1. Read `.claude/phases/{S}/PHASES.md`, the section "Where work stopped ... and how to resume": it names the state of every phase, what is running (nothing), and the next steps in order.
2. **Verify before you trust.** A figure reported by a helper agent is a claim until you ran the command yourself: run the build, the tests and the end-to-end script of the phase you continue from, and correct the documents when they differ.
3. Continue with the briefs in the phase folder: `IMPLEMENTATION-BRIEF.md` (database, backend, tests, e2e, documents) and `FRONTEND-REWORK-BRIEF.md` (a frontend module to the standards). They contain the environment traps (CRLF line endings, no Python, no heredoc with apostrophes, the Dapper command cache, `sqlcmd -I`, the https profile behind the gateway).
4. A phase that was stopped halfway keeps its files: read its `LOG.md`, `TEST.md` and `PHASE.md` to see what was done, finish what is missing, and never restart it from the template.
5. Update `PHASES.md` (state, next script number, the resume section) whenever you stop.

## 12. Reporting to the owner

At each phase close give: the state words, the counts, the commands run and their results, what was not run, the decisions taken and the questions that need an answer. Say plainly when something failed or was skipped.
