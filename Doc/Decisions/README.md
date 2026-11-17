# Decisions

One place for the decisions the owner has taken, so that a note or a skill links to a decision instead of narrating it. A decision is a file `ADR-NNN-short-title.md` in this folder.

**Status (2026-11-17): the folder is new and holds no decision yet.** The owner decisions that exist today are scattered; they are not copied here until someone moves them one by one with the owner's wording:

| Where decisions live today | What |
|---|---|
| `Doc/Migration/{Module}/README.md` | The numbered decisions of each migration (for example Event EV1 to EV14, the Diocese D-numbers, the Parish P-numbers) |
| `.claude/phases/{S}/phase-N-*/LOG.md` | The dated entries where a decision was taken or applied |
| `Source/Database/README.md` | Database rules that record an owner decision with its date (for example passwords, the Donor database) |
| `.claude/architecture/{S}/*.md` | Decisions stated next to the thing they shape ("owner decision 2026-11-.."), under "Open items" or the section they affect |
| `.claude/skills/backend-api-standards/SKILL.md` section 19 | Decisions of this solution that win over any habit |

## How to add one

Copy this template, take the next number, and link to the file from the note or skill that depends on it (do not repeat the text there).

```markdown
# ADR-NNN: Short title

- **Date:** YYYY-MM-DD
- **Decided by:** the owner (name or role)
- **Status:** Accepted | Superseded by ADR-NNN | Rejected
- **Source:** where it was said (a message, a meeting, a phase LOG entry, the old P-number)

## Context
Why the question came up, in two or three sentences.

## Decision
What was decided, in the owner's words where possible.

## Consequences
What this changes in code, database, process; what it rules out; the risk accepted and who accepted it.
```

Rules: an accepted ADR is never edited except to mark it superseded; the replacement is a new ADR. An ADR records the decision, not the work: the work stays in the phase `LOG.md`.
