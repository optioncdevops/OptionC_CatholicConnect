# Templates of the phase control files (section 3.2)

Moved out of `SKILL.md` of the `legacy-migration` skill on 2026-11-17 so that `SKILL.md` stays short. The text and the section numbers are unchanged, so every document that cites a section number still points to the right text. The `SKILL.md` stub of each section says when to read this file.

### 3.2 Templates

`PHASES.md`

```markdown
# {S} migration - phases
Source: <legacy app and backend>. Target: <service, app, schema>. Decisions: <link to the module README>.
| Phase | Name | Items | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|
## Rules in force / Open items
```

`PHASE.md`

```markdown
# Phase {N} - {name}
State: ... | Depends on: ... | Legacy pages: ... | New objects: tables / procedures / endpoints / pages (planned counts)
## 1. Scope (items)            table: item id, old page, old API, old DB, new page, new API, new DB, state
## 2. Design                   tables (columns, keys, indexes), procedures (ActionIds), endpoints, DTOs, pages; the decisions taken and why
## 3. Optimisations            what the legacy did, what the new design does instead
## 4. Work breakdown           checklist: database, backend, frontend, tests, notes (tick as done)
## 5. Definition of done       the gate list of section 6 applied to this phase
```

`LOG.md`: heading, then one dated line or short block per step. `SUMMARY.md`: sections *Result*, *What exists (counts)*, *Commands and results*, *Differences from the plan*, *Legacy defects fixed / not reproduced*, *Not done / deferred*, *Open items*, *Next phase*. `TEST.md`: sections *Scope and environment*, *Automated tests (commands, counts)*, *Cases* (table: Id, Required, Area, Case, Steps, Expected, Actual, Status, Evidence), *Coverage check* (legacy endpoints and screens vs cases), *Defects found*, *Result*.

