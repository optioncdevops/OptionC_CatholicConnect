---
description: Run the manual pre-release checklist (build, tests, frontend checks, secrets, scripts) and report
disable-model-invocation: true
---

Run the pre-release checklist for the current branch. This project has no pipeline on this branch, so every check is run by hand. Report each item as pass, fail or not run, with the evidence.

1. **Working tree:** `git status --short` and `git log --oneline -10`. Say what is uncommitted.
2. **Backend** (from `Source/Backend`): `dotnet build CatholicConnect.slnx --no-incremental` must show 0 errors and 0 warnings; `dotnet test CatholicConnect.slnx` must pass. Give the test count.
3. **Frontend** (from `Source/Frontend/{app}`, each app of the table in `Source/Frontend/README.md`): `npm ci` if needed, then `npm run check` with zero warnings. Run the apps one after another and report each.
4. **Shared frontend code:** the files under `src/app` of every app of the F-15 set (`parish-acutis`, `diocese`, `parish`, `event`, `donor`, `congregation`, `job-portal`) must still match `parish` (rule F-15). List any file that differs and say whether it is a known deviation.
5. **Secrets:** `git grep -n -i -E "password=|pwd=|BEGIN [A-Z ]*PRIVATE KEY|eyJ[A-Za-z0-9_-]{15,}\."` over tracked files. Report file and line only, never the value. Known: the committed development JWT key is by design.
6. **Dependencies:** `dotnet list package --vulnerable --include-transitive` (backend) and `npm audit --omit=dev` (each app).
7. **Database scripts:** list the scripts added since the last release tag or the last release commit, check the numbers are unique and ascending, and that none edits an applied script (`git diff --name-status <base>.. -- Source/Database` must show only added files). Remind the owner that scripts are applied by hand, after a backup.
8. **Environment files:** the Live and Pilot `appsettings` hold placeholders, not real secrets (`git diff <base>.. -- "**/appsettings.Live.json" "**/appsettings.Pilot.json"`).
9. **AI knowledge catalog:** `powershell -NoProfile -File scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1` must exit 0 (the Diocese and Parish code still matches the published catalog's snapshots). Fail on any difference, and on a portal that is not Up To Date on the AI Knowledge page.
10. **Notes:** `git status` shows the architecture notes and `Doc/` changed together with the code that needed it.

End with a go / no-go line and the list of failed or not-run items. Do not commit, tag or deploy.
