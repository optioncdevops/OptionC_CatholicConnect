# Phase JP1c - Fixed skill list

State: **In Progress** (started 2026-12-04) | Depends on: JP1a | New objects: 1 column, seed rows, changed job save; the job form's skill box becomes a picker

Owner decision 2026-12-04 (PHASES open item 11): **skills are a fixed list only.** Nobody types a new skill name; posters (now) and seekers (JP3) pick from the list. The list is kept by a script (MERGE seed rows); there is no admin page.

## 1. Design

- `JobPortal.Skill` gains `IsActive bit NOT NULL DEFAULT 1` (guarded `ALTER`). A script seeds a reviewed list of skills that fit diocese, parish, school, health and charity jobs (about 100 to 150 names, sentence or title case as names are written, unique, no personal data), by MERGE on the name: listed names are inserted or re-activated, every other existing name is set `IsActive = 0` (rows are never deleted: jobs keep the skills they already have, shown as they are).
- `usp_Job_SaveLists` / the job save takes **skill ids**, not names: an id that does not exist or is not active answers -6 (`LookupInvalid`, 422), except an inactive skill the job already has (kept on edit, so an existing job can still be saved). No name is ever inserted by a save. Duplicate copies only active skills.
- `GetJobOptions` returns the active skills (`skills: [{ id, name }]`, sorted by name) with the other lookups. `GetJob` returns the job's skills as `skills: [{ id, name, isActive }]`.
- The JSON / size rules of the job save stay as they are; the skills list keeps `JobLimits.SkillsMax` (20).

## 2. API contract change

```
JobDTO / JobUpdateDTO:   skills: string[]   ->   skillIds: number[]          (max 20, unique, > 0)
GetJob result:           skills: string[]   ->   skills: { id, name, isActive }[]
GetJobOptions result:    + skills: { id, name }[]   (active only)
```

Frontend: the Requirements step's Skills `TagInput` becomes a multi-select of the listed skills (search in the list, chips of the chosen ones); an inactive skill already on the job is shown as chosen, marked "No Longer Listed" (Title Case, F-12; standards review 2026-12-04), and can be removed. Job Details and Preview show the names.

## 3. Work breakdown

- [x] Database: script (column, seed MERGE, `usp_Job_SaveLists` and `usp_Job_Manage` re-created from the current text of 697 / 696 for the id-based save and the duplicate), applied twice, database test (`698_JobPortal_SkillList.sql`, 150 skills; `db-test-698-skill-list.sql` 12 / 12, `db-test-691-job-on-698.sql` 26 / 26; TEST.md)
- [x] Backend, tests, e2e (`e2e-phase1a.ps1` and the others updated to send `skillIds`; new cases: unknown id 422, inactive id 422, existing inactive kept) (`e2e-phase1c.ps1` 11 / 11 directly and through the gateway; 0, 1a, 1b, 2 green again)
- [x] Frontend: skill picker (`FormMultiSelect`, an inactive skill on the job marked "No Longer Listed"), Job Details / Preview (`npm run check` exit 0)
- [x] Reviews (standards review with JP0b: the mark in Title Case, LOG 16:18), notes (doc-sync 2026-12-04)
- [ ] Owner click-through (F1C-01), SUMMARY
