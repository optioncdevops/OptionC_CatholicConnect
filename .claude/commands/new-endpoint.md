---
description: Add one backend endpoint to a service, with its tests, script and notes
argument-hint: <Service> <Feature> <Action>
---

Add the endpoint **$2** to the feature **$1** of the service **$0** (arguments: service, feature, action). If any of the three is missing, ask for it before you start.

Work in this order and stop to ask when a business rule is not written down:

1. **Find the nearest existing feature.** Query the graph (`graphify query "<feature words>" --budget 1500`, see `CLAUDE.md` "Finding code"); if there is no graph, grep `Source/Backend/src/Services/$0/**/Controllers`. Open the real controller, service, repository and validator of the closest feature and mirror them.
2. **Load only what applies:** `.claude/skills/backend-api-standards/SKILL.md` (checklist section 3 and the rules it names), `.claude/architecture/$0/backend.md`, and `.claude/architecture/$0/database.md` if a procedure changes. Read `references/templates.md` of the skill only if the feature is new from scratch.
3. **Database first** if a table or procedure changes: follow `.claude/skills/database-change/SKILL.md` (next script number, re-runnable, next ActionId).
4. **Code** in layer order: constants (`StoredProcedure.cs`, `Params.cs`, `QueryText.cs`, the service message catalog, `ApiActionName`), input and output DTOs, repository interface and implementation, service contract and implementation, validator, controller action (one return line), DI if needed.
5. **Tests in the same change**, in the mirrored folders (`API.Tests/Controllers`, `API.Tests/Validators`, `Application.Tests/Services`). Include the refusal cases.
6. **Prove it:** `dotnet build CatholicConnect.slnx --no-incremental` (0 errors, 0 warnings) and `dotnet test CatholicConnect.slnx` from `Source/Backend`.
7. **Review:** run the `standards-reviewer` agent on the diff, and the `security-reviewer` agent if the action reads or writes user data. Fix what they find.
8. **Knowledge catalog** (Diocese and Parish only): run `scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1`; it must report your endpoint. Re-extract, review and publish the Draft, then run it with `-Update` (`Doc/Backend/AIKnowledgeExtractor.md`).
9. **Notes:** run the `doc-sync` agent (service note, Platform note, `Doc/`).

Do not commit. Report the files changed, the test counts before and after, and anything you could not settle.
