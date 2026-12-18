# Graphify: the local code graph

Graphify reads the source with tree-sitter and writes a graph of files, classes, methods, components, SQL objects and how they refer to each other (`graphify-out/graph.json`). Claude Code and developers query it to find code without grepping through thousands of files. It is a **navigation aid**: the source code is always the truth, and the rules and decisions live in `.claude/architecture`, not in the graph.

The graph is built on your own computer, offline, with no API key and no model call (`--code-only`). It is never committed (`graphify-out/` is in `.gitignore`).

## Set up and refresh

```powershell
.\scripts\setup-graphify.ps1             # installs the pinned Graphify with uv, builds the graph if there is none
.\scripts\setup-graphify.ps1 -Status     # tool version, graph age, what it is behind, and a CURRENT or STALE verdict
.\scripts\setup-graphify.ps1 -Check      # one line and an exit code: 0 current, 1 behind, 2 no graph
.\scripts\setup-graphify.ps1 -Refresh    # rebuild when the graph is behind the code (a current graph is left alone)
.\scripts\setup-graphify.ps1 -Rebuild    # rebuild from scratch
```

- Needs `git` and `uv` (`winget install --id astral-sh.uv -e`; `uv` fetches Python 3.12 itself). The script never commits, never pushes and writes only to `graphify-out/` and the `uv` tool environment.
- A build takes about 150 to 200 s and produces about 170 MB (December 2026: about 90,000 nodes and 262,000 edges; the figures in the measurement table below are those of 17 November). Every build starts from an empty `graphify-out/`, because `update` and `extract` re-read every file anyway and a reused graph keeps the nodes of deleted code.
- Run `-Check` (or `-Status`) after `git pull` or a branch switch, and at the start of a session in which you will look for code. When it says STALE, run `-Refresh`.
- **Nothing updates the graph by itself.** There is no git hook and no scheduled job (owner decision, "Not used, on purpose" below), so it stays as old as its last build. On 2026-12-17 the graph was built on 18 November and was 435 commits behind: that is the "it does not update" symptom.
- **What "behind" means.** The graph is current when no commit and no uncommitted edit to the indexed code (`Source` and `.graphifyignore`, without `Source/Backend/tests` and `Source/Tests`, which are not indexed) came after the build. After each build the script writes `graphify-out/.build-stamp.json` (commit and a hash of the uncommitted edits it was built with), so a graph built with your edits in the tree is CURRENT until you edit again. Before 2026-12-17 any uncommitted file counted as behind, so `-Refresh` rebuilt every time and `-Status` never said current on a working tree with changes.
- **A build removes everything in `graphify-out/`.** Files you put there yourself (a `graph.html` view, an analysis) are named in the build output and then deleted; keep them elsewhere.

## What is indexed (`.graphifyignore`)

Indexed: `Source/Backend/src` (C#), `Source/Frontend/*/src` (TypeScript, TSX; the shared `src/app` once, from `parish`, plus the copy in `donor`), `Source/Database` (T-SQL scripts, except `1.GoLiveScript`).

Not indexed, on purpose: backend tests and `Source/Tests/` (a third of all nodes; they flood every answer), Markdown and `Doc/`, `.claude/`, configuration that holds passwords or keys (`appsettings*.json`, `.env*`, `launchSettings.json`, `.pubxml`), `.github/`, `deployment/`, `scripts/`, build output.

## Querying (each call takes about 6 s)

| Question | Command |
|---|---|
| Who uses a class | `graphify affected "usercontextdata" --depth 1 \| head -40` (use the **lowercase** class name) |
| Who calls a method | `graphify affected "ConversionHelper.ToSafeRichText()"` |
| Where does a feature live | `graphify query "<identifier words>" --budget 1500` (matches words of identifiers, not sentences) |
| One symbol and its links | `graphify explain "Source/Backend/src/Shared/CatholicConnect.Unified/Models/UserContextData.cs::UserContextData"` |
| Route between two symbols | `graphify path "<A>" "<B>"` |

Exit code 3 means the name is ambiguous. Why: a C# type used in other files is also stored as a name-only node (for example `usercontextdata`) that holds every `references` edge, next to the real node in its file. The real node holds the members and `calls`. Use the lowercase name for "who uses it", the `path::Symbol` form for the definition.

`affected` has no budget option and can print thousands of lines: always pipe it to `head` or filter it (`| grep Services/Parish/`).

## Measured on this repository (Phase 2, 17 Nov 2026, Graphify 0.9.111, Windows 11, 8 workers)

| Measure | Value |
|---|---|
| Files indexed | 3,580 code files |
| Graph | about 32,500 nodes, 94,600 edges, 60 MB (2.4 MB gzipped) |
| Full build | 149 s from an empty folder (215 s with `--force` on an existing one) |
| Query time | 5.8 to 6.4 s per command (the file is loaded each time) |
| With backend tests included | 48,500 nodes, 157,000 edges, 118 MB, 268 s (rejected) |
| Reproducible | **No.** Two builds of the same commit differ in node order, community numbers and a few project nodes. Do not compare graphs by hash |
| Secret scan | No password, connection string, key, token or `appsettings` file in the graph |
| Accuracy checked | `affected usercontextdata`: 125 Parish files against 143 from grep; the 18 missing files mention the name only in XML comments. `affected` on `ToSafeRichText` and `HashPassword` (no callers) agreed with grep |

## Limits (know these before trusting an answer)

- **No runtime wiring.** `Program.cs` and `GlobalUsings.cs` (194 files in all) produce no symbols: DI registration, middleware order, YARP routes and filters are not in the graph. Two Event repositories (`AttendeeRepository.cs`, `BookingRepository.cs`) hit parser errors and are only partly indexed.
- **SQL is partial.** T-SQL procedures, tables, views and indexes are nodes, and `reads_from`, `writes_to` and `indexes` edges exist, but columns are not nodes, some procedure labels contain the parameter list text, and an object redefined in several numbered scripts (220 labels) appears once per script with nothing that says which is current. Read the highest numbered script, and `Source/Database/README.md`, for the truth. A C# repository links to the `StoredProcedure.cs` name, not to the SQL body.
- **Frontend copies.** The shared code is indexed from `parish` only (and `donor`).
- **It can be behind.** Check with `-Check` or `-Status`; a STALE graph is a map of older code, open the real file.
- Tests are not in the graph: tests mirror the source folders, so find them by path.

## Updating the pinned version

`scripts/setup-graphify.ps1` holds the pinned version (`$PinnedVersion`). To change it: install the new version in a scratch folder, run the build and the checks above (size, time, the `affected` probes against grep, the secret scan), then change the pin in a reviewed change. The package on PyPI is **`graphifyy`** (two y); do not install look-alike names.

## Not used, on purpose

Graphify's hosted service and MCP server, the semantic (LLM) extraction of documents, the `graphify hook install` git hooks, and the always-on Claude Code hook (`graphify claude install`). Owner decision of 2026-11-17: the graph is built locally by each developer, with no CI or shared graph.
