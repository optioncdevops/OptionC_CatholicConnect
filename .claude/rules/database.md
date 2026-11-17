---
paths:
  - "Source/Database/**/*.sql"
---

# Database rules (loaded when a SQL script is opened)

Before you add or change a script, load `.claude/skills/database-change/SKILL.md`. The rules that fail a review first:

- Numbered, re-runnable script `{NNN}_{Schema}_{Topic}.sql`. **Never edit an applied script**: a change is a new, higher-numbered script.
- `dbo` only for an object common to all services; otherwise the owning service's schema. Never without the schema name; never the `sp_` prefix.
- Procedures `{Schema}.usp_{Feature}_Manage` (selected by `@ActionId`, first parameter) or `{Schema}.usp_{Feature}_{Purpose}`. `@ActionId` runs 1, 2, 3 with no gap and no reuse; unknown value ends in `THROW`.
- Lists: server paging, `CASE` sort whitelist with a unique tie-breaker, SARGable predicates, explicit columns; the table script creates its indexes.
- No secrets and no personal data in a script.
- Apply with `sqlcmd -C -I -b -i {script}`, run it twice, keep the check scripts in `Source/Tests/Database/`.
