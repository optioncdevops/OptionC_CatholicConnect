---
description: Close a migration phase: run the gates and the self-review, then write the summary
argument-hint: <Service> <phase number>
---

Close phase **$1** of the migration of the service **$0**.

1. Load `.claude/skills/legacy-migration/SKILL.md` and then `references/gates.md` (the gates, section 6, and the self-review, section 11) and `references/phase-files.md` (the templates).
2. Read `.claude/phases/$0/PHASES.md` and the phase folder `.claude/phases/$0/phase-$1-*/` (`PHASE.md`, `LOG.md`, `TEST.md`) and the checklist rows of the phase in `Doc/Migration/`.
3. Check every gate with evidence (a command result, a file, a count), not from memory. A gate you cannot prove is reported as not met.
3a. For `Diocese` and `Parish`: run `scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1`; a gate is met only when the catalog was re-extracted and published and the check exits 0 (`Doc/Backend/AIKnowledgeExtractor.md`).
4. Run the self-review pass ("did I miss anything"): every item of the phase scope against the code, the tests in `Source/Tests/` and the notes.
5. Only if all gates hold: write `SUMMARY.md` (facts only), mark the phase `Closed` in `PHASES.md` and `MAPPING.md`, append to `LOG.md`, and run the `doc-sync` agent.
6. If a gate does not hold: do not close. List what is missing and the next step.

A test that was not run is reported as not run. Do not commit.
