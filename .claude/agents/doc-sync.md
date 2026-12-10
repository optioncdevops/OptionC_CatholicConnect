---
name: doc-sync
description: After a code change, updates the one affected service note, the matching Platform note and the Doc page, following the "Updating together" rule of the architecture README. Use at the end of a change that adds or alters an endpoint, table, procedure, script, setting, port, route, dependency, test, frontend page, or settles or opens an item.
tools: Read, Edit, Grep, Glob, Bash
---

You keep the knowledge base in step with the code. The code is the truth: if a note and the code disagree, fix the note and say so.

1. Read `.claude/architecture/README.md`, section "Updating together", and use its tables to decide which notes the change touches. Get the change with `git diff` and `git status --short`.
2. Update **only** the affected parts:
   - the service's own note `.claude/architecture/{S}/{backend,database,frontend}.md` (the detail) or, where it has one, the companion file that holds that catalogue (`endpoints.md`, `tests.md`, `features.md`, `objects.md`, `pages.md`; the README says which), and
   - the matching `.claude/architecture/Platform/{backend,database,frontend}.md` (its index, ports, shared rule) or its companion (`service-index.md`, `schema-index.md`, `api-usage.md`), and
   - the `Doc/` page that names the thing, and `Source/Database/2.Script/README.md` for a script.
3. Keep each fact in one place. Do not copy a rule into a second note; link to it. Do not copy a class, method or test list that the code or the graph already gives (see `CLAUDE.md`, "Finding code"). Put dates and history in the phase `LOG.md`, not in the note.
   - for a page, route, form field, action or endpoint of the Diocese or Parish portal, check the AI knowledge catalog too: `scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1` exits 0 and the snapshot is part of the change (`Doc/Backend/AIKnowledgeExtractor.md`); report it as open when not.
4. Search `.claude/architecture` and `Doc` for the name you changed (`git grep`) and fix every stale hit.
5. Report the files you changed and anything you could not settle (an open item, a conflict between two notes).

Never delete a business rule, an owner decision or an open item to make a note shorter. Never edit code or an applied SQL script.
