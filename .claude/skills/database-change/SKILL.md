---
name: database-change
description: Checklist for ANY Catholic Connect database change - a table, column, index, constraint, view, function, stored procedure or seed row - as a numbered, re-runnable script in Source/Database/2.Script (SQL Server, T-SQL). Use before writing or changing a script, a procedure or its QueryText/StoredProcedure/Params constants.
---

# Database change (Catholic Connect)

This skill is a router and a checklist. The rules themselves live in one place each; do not copy them here.

## Read first (in this order)

1. `Source/Database/README.md`: the rules of the script folders (numbering, re-runnable, never edit an applied script, schema and names, `@ActionId`, performance, `sqlcmd` flags, passwords).
2. `.claude/skills/backend-api-standards/references/sql-objects.md`: rules 0.24, 0.25 (schema, names, `ActionId`, the procedure template) and 0.28 (fast queries, server-side lists).
3. `.claude/architecture/Platform/database.md` (databases, schema index, Dapper and the three constant files, open items) and the service's `.claude/architecture/{S}/database.md` (its tables, procedures, scripts, gotchas).
4. Donor only: `Source/Database/Optionccom_ed/README.md` (own database `optionccom_ed`, own number sequence).

## Checklist (in this order)

1. **Find the next number.** List `Source/Database/2.Script` and take the highest number plus one. Numbers 067 to 108, 612 to 644, 674 and 691 to 698 are used twice (two parallel streams; 612 three times); never renumber an applied script, and check the other branches before you pick (`git branch -r`, then list their `2.Script`).
2. **Name the file** `{NNN}_{Schema}_{Topic}.sql`. `{Schema}` is `dbo` only for an object common to all services, otherwise the owning service (`ParishAcutis`, `Diocese`, `Parish`, `Event`, `Donor`, `Congregation`, `Report`, `Seminary`, `AIAssistant`, `JobPortal`; the `EventAcutis` schema exists from script 001 and has no service now).
3. **Write it re-runnable:** `IF NOT EXISTS`, `CREATE OR ALTER` for procedures, views and functions, guarded `ALTER TABLE`, `MERGE` for seed rows. A change to an applied object is a **new, higher-numbered** script, never an edit.
4. **Procedures:** `{Schema}.usp_{Feature}_Manage` selected by `@ActionId` (first parameter), or `{Schema}.usp_{Feature}_{Purpose}`. `@ActionId` runs 1, 2, 3 ... with no gap and no reuse; in C# always `(int)DefaultNumber.X`. The script header lists every ActionId; an unknown value ends in `THROW`. Never the `sp_` prefix.
5. **Lists:** server-side paging (`OFFSET / FETCH`, total count as a second result set), a `CASE` sort whitelist with a unique tie-breaker, SARGable predicates, explicit columns, typed parameters. The table script creates its indexes.
6. **No secrets and no personal data** in a script. A password is handled only as the DB README rules 9 to 11 say.
7. **Constants, same change:** the procedure name in `StoredProcedure.cs`, its parameters in `Params.cs` (`Params.Common` for ActionId and paging, `Params.{Controller}` for the rest), query text in `QueryText.cs` of the service's Infrastructure project. A repository never writes SQL text, a procedure name or a parameter name inline.
8. **Apply and prove it:** `sqlcmd -C -I -b -i {script}` (the password through `SQLCMDPASSWORD`, never in a saved command); run it **twice**; check each ActionId (success, not found, duplicate, invalid) and the plan of every list at 100,000 rows, rolled back. Put the check scripts in `Source/Tests/Database/{S}/phase-N-.../` (`db-test-*.sql`, `db-plan-*.sql`) and the result in the phase `TEST.md`.
9. **Update the notes in the same change:** `.claude/architecture/{S}/database.md` and `Platform/database.md` (the schema index), `Source/Database/2.Script/README.md` (the script row), and `Doc/` if a document names the object.

## Must not

- Edit an applied script, renumber a script, use `SELECT *`, put a function on a column in `WHERE`, concatenate `SortBy` into SQL text, add a table without its indexes, put a literal where a `DefaultNumber` member belongs.
- Apply a script to the shared development database without saying so: the `1.GoLiveScript` folder is run by hand after a backup, never by a deployment.
