# Religious Congregations - build brief (read by every agent that builds a phase)

Owner instruction 2026-11-19: build the whole module, phases RC0 to RC7, one by one, with the proposed defaults; the owner reviews afterwards. Branch `dev_religion_congregation`. **Do not commit, push or run destructive git commands.**

## 1. What to read first (in this order)

1. `CLAUDE.md` (repo root): the agreements. They are binding: zero warnings, XML comments on every member (never `inheritdoc`), tests with the code, `ConversionHelper`, `UserContextData`, Title Case messages from the catalog, notes updated in both places.
2. `Doc/Migration/ReligiousCongregation/README.md`: **the design** (decisions RC1 to RC12, tables section 5, procedures 5.4, API section 6, pages section 7, phases section 8, owner decisions section 9). Build what it says; where it is silent, mirror the nearest existing code.
3. `.claude/phases/ReligiousCongregation/PHASES.md` and your phase folder (`phase-N-.../PHASE.md`, `LOG.md`, `TEST.md`; create the folder and files from `.claude/skills/legacy-migration/references/phase-files.md` if your phase has none).
4. Skills: `.claude/skills/backend-api-standards/SKILL.md` (and `references/` when needed), `.claude/skills/database-change/SKILL.md`, `.claude/skills/frontend-standards/SKILL.md`; legacy-migration sections 3 and 10 (phase files, testing).

## 2. Fixed facts

| Item | Value |
|---|---|
| Diocese menu ids | 70 Religious Congregations (group, Kind 1, no route, in the Church Profile section next to Institutes id 12), 71 Religious Men Congregations `/religious-men-congregations` (Kind 2, parent 70), 72 Religious Women Congregations `/religious-women-congregations` (Kind 2, parent 70). Ids 45 to 58 are used in the database by unpushed work: never use them. `DioceseFeature` gets `ReligiousCongregations = 70`, `ReligiousMenCongregations = 71`, `ReligiousWomenCongregations = 72` |
| Acutis menu ids | **12** Congregations `/congregations`, **13** Congregation Requests `/congregation-requests` (were 10 / 11 in script 463; moved by script 482 on 2026-11-24 after CFR Sync took 10 / 11) (look at how script 020 places items and whether they need a section header); `ParishAcutisFeature` gets them |
| Congregation type | 1 Men, 2 Women (same as `Diocese.Institute.ManageBy`) |
| Schema | every new table and procedure in `dbo` (RC4) |
| Script numbers | **from RC3 on: start at 300** and take the next free number at or above 300 (`ls Source/Database/2.Script`). Reason (2026-11-19): this branch's applied scripts 142 to 160 clash by number with `origin/dev` (142 to 146, Event) and `origin/dev_event` (up to 153); a renumbering of 142 to 160 is an owner decision at the merge (PHASES.md open item 9). **Settled 2026-11-23:** at the merge of `origin/dev` the owner approved renaming them to **460 to 478** (same order, rest of each name kept); the module's scripts run in the order of `Source/Database/ReligiousCongregation-RunScripts.ps1`, not in number order Check `git fetch` + `git ls-tree` on the remote branches before each new script |
| Database | `optionccom_parish` on the development server; applying the new scripts there is **approved by the owner** |
| Code location | Acutis master and review: ParishAcutis service. Diocese and Parish side: services, repositories, DTOs, results, form validators and constants in **DPCommon** (`src/Shared/Common/DPCommon`), controllers and query validators in the Diocese / Parish API (as `ReligiousPerson` does) |
| Men / Women controllers (RC11) | one abstract base controller per sub-feature in the Diocese API holding the actions (XML comments, one return line each), and two sealed derived controllers `Men...` / `Women...` carrying `[FeatureAccess(DioceseFeature.ReligiousMenCongregations)]` / `(...Women...)` and the type. If `FeatureAccessFilter` or Swagger cannot read the attribute or the routes from a derived class, fall back to two full thin controllers per sub-feature calling the same service, and log why |

## 3. Patterns to copy (open them before writing)

- Whole vertical feature, Diocese: `Institute` in every layer (`Controllers/Institute/InstituteController.cs`, `Validators/Institute/`, `Application/Contracts|Services/Institute/`, `Infrastructure/Interfaces|Repositories|Models/Input|Models/Output/Institute/`) and its tests (`tests/Services/Diocese/CatholicConnect.Diocese.API.Tests/{Controllers/Institute,Validators/Institute,Security/InstituteAccessTests.cs,Controllers/InstituteFakes.cs}`, `...Application.Tests/Services/{Institute,InstituteFakes.cs}`), script `080_Diocese_Institute.sql`.
- Type-per-controller over a shared DPCommon service: `ReligiousMen/Women/SeminariansController` (Diocese and Parish APIs) over `DPCommon .../ReligiousPerson/*`, and `tests/Shared/Common/DPCommon/`.
- ParishAcutis: `Controllers/Diocese`, `Controllers/Parish` and their services, repositories, tests; logo/photo upload: search for `UploadPhotoAsync` / `IFileHandlerService`.
- Read the Dapper gotcha in `.claude/architecture/Diocese/backend.md` (a list type and a detail type are two classes for one procedure).
- Frontend: diocese `src/modules/ministries` (one module driven by a kind table), `src/modules/institutes`, `src/modules/religious-people`; parish-acutis modules for Diocese and Parish; the menu / route wiring of each app. Shared components only; no mock data; labels Title Case; `DataTable` `server` prop; toasts from the API message.

## 4. Database work

Credentials come from the Diocese API's `appsettings.Development.json` at run time; never print, log or write the password anywhere (not in a file, a script, a log line or your report). Use this PowerShell pattern in one command:

```powershell
$j = Get-Content "Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API\appsettings.Development.json" -Raw | ConvertFrom-Json; $b = New-Object System.Data.Common.DbConnectionStringBuilder; $b.set_ConnectionString($j.ConnectionStrings.ConnString); $env:SQLCMDPASSWORD = $b['Password']
sqlcmd -S $b['Server'] -U $b['User Id'] -d optionccom_parish -C -I -b -i "Source\Database\2.Script\460_dbo_Congregation.sql"
```

- Each script is re-runnable and applied **twice**. Never edit a script after it was applied: a fix is a new, higher-numbered script.
- Database tests in `Source/Tests/Database/ReligiousCongregation/phase-N-.../db-test-*.sql` run inside `BEGIN TRANSACTION ... ROLLBACK` so no test row stays; list plans at 100,000 rows in `db-plan-*.sql`, also rolled back. Record results in `TEST.md`.
- Never change or delete existing rows or objects except what the design says (RC10 in RC1).

## 5. Checks before you report

From `Source/Backend`: `dotnet build CatholicConnect.slnx --no-incremental` (0 warnings, 0 errors) and `dotnet test CatholicConnect.slnx` (all pass; give the counts). From each app you touched: `npm run check`. If Visual Studio locks a folder or a file, say so; do not work around it by deleting `bin`/`obj` of other projects. An end-to-end script (`Source/Tests/E2E/ReligiousCongregation/phase-N-.../e2e-*.ps1`, copy an existing e2e script's style) is written; run it if you can start the API(s) locally against the development database, otherwise mark it Not Run with the reason.

## 6. Documents (same change)

Phase `LOG.md` (append-only), `PHASE.md` work breakdown ticks, `TEST.md` actual results, `PHASES.md` state and "where work stopped"; `.claude/architecture/{ParishAcutis|Diocese|Parish}/{backend,database,frontend}.md` and their catalogues (`endpoints.md`, `tests.md`, `objects.md`, `pages.md`), `.claude/architecture/Platform/{backend,database,frontend}.md`, `schema-index.md`, `service-index.md` where they list counts or objects, `Source/Database/2.Script/README.md`. Keep entries short and factual.

## 7. Your report back

Short and factual: files created or changed (grouped), scripts applied (twice?), database test results, build warnings/errors, test counts before and after, `npm run check` results, e2e result or why not run, every deviation from the design and why, open items for the next phase.
