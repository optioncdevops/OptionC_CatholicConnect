# Architecture notes

Three files that describe how the system is built today. They are the first thing to read before changing a layer, and **the last thing to update when you change it**. Every Claude file of this repository lives in this repository-root `.claude/` folder (skills and these notes), and the one instruction file is the root `CLAUDE.md`; the sub-projects (`Source/Frontend`, `Source/Backend`, `Source/Database`) have none of their own. Documents for people (stack, commands, ports) are in `Doc/`.

```
CLAUDE.md                 the one instruction file (backend and frontend): standards to load, commands, working agreements
Doc/                      README.md index, Frontend/{README,ARCHITECTURE}.md, Backend/README.md
.claude/
  architecture/
    backend/SKILL.md    .NET 10 microservices (5 services behind a YARP gateway), shared projects, request flow, ResultArgs, JWT, logging, settings, ports, what exists and what is still empty, open items
    database/SKILL.md   SQL Server databases (CatholicConnect, CatholicConnect_AuditLog), the Source/Database script folders, Dapper with QueryText.cs / StoredProcedure.cs / Params.cs, audit tables, open decisions
    frontend/SKILL.md   PENDING: the frontend has not been started
  skills/
    backend-api-standards/   coding rules for every backend change
    frontend-standards/      PENDING: coding rules for the frontend, to be written when its stack is provided
    microservice-scaffold/   creates a new backend service
```

| Layer | Code it covers (paths from the repo root) | Notes file |
|---|---|---|
| Backend | `Source/Backend/{src,tests}/`, `Source/Backend/{.editorconfig,Directory.Build.props,CatholicConnect.slnx}` | `backend/SKILL.md` |
| Database | `Source/Database/{1.GoLiveScript,2.Script}/` (all SQL), `Source/Backend/src/Shared/CatholicConnect.Persistence/`, each service's `Infrastructure/{QueryText,StoredProcedure,Params}.cs`, `Source/Backend/src/Shared/CatholicConnect.Core/Extension/SerilogExtension.cs` (audit tables) | `database/SKILL.md` |
| Frontend | `Source/Frontend/` | `frontend/SKILL.md` |

The tests (`Source/Backend/tests/`; the frontend has none) are covered inside the layer note of the code they test; there are no separate testing skills yet.

## Rules

1. **Update the notes with the change.** When you change the backend, the database or the frontend (a new endpoint, service, table, stored procedure, script, query, setting, port, route, environment value, dependency, or a decision or open item that is settled or new), update the matching `SKILL.md` in the same change, and the document in `Doc/` that describes it. If the code and a note disagree, the code wins: fix the note.
2. **Nothing enforces this automatically.** There is no hook and no CI check on the notes; it is a working agreement (root `CLAUDE.md`). Check it before you finish a change.
3. To cover a new code folder, add it to the table above and to the matching `SKILL.md`.
4. **Backend work comes with its tests and its scripts** (`backend-api-standards` rules 0.23 and 0.24): a new controller, action, service or validator has its tests in `Source/Backend/tests/` in the same change, and a table, column or stored procedure change is a numbered script in `Source/Database/2.Script/` in the same change.

## Skills and documents

- `skills/backend-api-standards/SKILL.md`: coding rules for every backend change (controller, service, repository, validator, query, stored procedure call, tests, scripts), including the build-enforced `Source/Backend/.editorconfig`. Section 19 lists the decisions of this solution and section 20 the known deviations in existing code.
- `skills/frontend-standards/SKILL.md`: placeholder until the frontend is specified.
- `skills/microservice-scaffold/SKILL.md`: creates a new backend service (projects, ports, appsettings, solution and gateway entries). Its port table and the port table in `Doc/Backend/README.md` must stay in step with `backend/SKILL.md` section 1.2.
- `Source/Database/README.md`: the rules of the two script folders.
