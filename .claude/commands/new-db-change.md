---
description: Add or change a table, column, index, procedure, function or seed row as a numbered script
argument-hint: <Service> <what to change>
---

Make this database change for the service **$0**: $ARGUMENTS

1. Load `.claude/skills/database-change/SKILL.md` and follow its reading list and checklist. Read `.claude/architecture/$0/database.md` for the current tables, procedures and gotchas of the service.
2. Check the other branches for the script number you intend to use (`git branch -r`, then `git ls-tree -r --name-only <branch> -- Source/Database/2.Script`), then take the next free number.
3. Write the script (re-runnable, never edit an applied one), then the C# constants it needs (`StoredProcedure.cs`, `Params.cs`, `QueryText.cs`) if the change is called from code.
4. Apply it twice to a database the owner has named for this work (ask which; never assume the shared development database), run the ActionId checks and the 100,000-row plan check for a list, and save the check scripts under `Source/Tests/Database/$0/`.
5. Run the `doc-sync` agent so the notes and `Source/Database/2.Script/README.md` match.

Do not commit and do not apply the script to any database you were not told to use.
