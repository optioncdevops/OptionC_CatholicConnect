# Phase JP1c - Fixed skill list - work log

Append-only. `YYYY-MM-DD HH:MM  [area]  what  ->  result / evidence`.

2026-12-04 15:17  [plan]      Owner decisions 2026-12-04 (skills: fixed list only; JP-Q7: follow the other products). Credential evidence gathered (only dbo.UserDetails users have a password; members without sign-in access and families have none)  ->  PHASE.md written with the design and the API contract
2026-12-04 15:20  [db]        Script numbers checked on every remote branch (`git ls-tree`): 698 and 699 free everywhere (note: `origin/dev`, `origin/dev_event_theme_design` and `origin/rea_diocese` already hold other scripts numbered 691 to 695: a number clash with the JobPortal 691 to 695 of this branch, reported to the coordinator)  ->  698 taken
2026-12-04 15:23  [db]        `698_JobPortal_SkillList.sql` (Skill.IsActive, 150-name seed MERGE, usp_Job_SaveLists and usp_Job_Manage re-created from 691 / 697 with @SkillIds) applied twice with sqlcmd -C -I -b  ->  exit 0 twice; 150 skills, 150 active (the dev table held no skill before)
2026-12-04 15:25  [db]        `db-test-698-skill-list.sql` (K1 to K12, rolled back)  ->  12 / 12 PASS
2026-12-04 15:26  [db]        Re-runs: db-test-692 7 / 7, 694 18 / 18, 695 7 / 7, 696 23 / 23, 697 9 / 9, 675 ALL PASS; `db-test-691-job.sql`  ->  FAIL at C3 "@Skills is not a parameter for procedure usp_Job_Manage" (expected: it sends the 691 contract). Port `phase-1c-skill-list/db-test-691-job-on-698.sql` (only the skill arguments changed to listed ids)  ->  26 / 26 PASS
2026-12-04 15:28  [backend]   JobDTO.SkillIds (List<int>), JobResult.Skills (JobSkillResult: OptionResult + IsActive), JobOptionsResult.Skills, Params.Job.SkillIds, repository (7th result set, typed skills), validator (at most 20, > 0, unique), SkillsInvalid text, service no longer trims skills, JobLimits.SkillMaxLength removed, Swagger texts; tests updated and added  ->  build 0 warnings 0 errors; JobPortal API 321, Application 179 passed
2026-12-04 15:28  [backend]   Coordinator: SkillsInvalid text set to "Choose at most 20 skills from the list, each once." (frontend contract)  ->  done before the e2e runs
2026-12-04 15:30  [e2e]       `e2e-phase1c.ps1` (new, E1C-01 to E1C-10 + clean-up) directly  ->  11 / 11; e2e-phase1a/1b/2 updated to send `skillIds`
2026-12-04 15:30  [e2e]       Directly (http://localhost:5090): 1c 11 / 11, 0 13 / 13, 1a 31 / 31, 1b 30 / 30, 2 27 / 27  ->  pass
2026-12-04 15:30  [e2e]       Through the gateway with the API on the http profile  ->  FAIL (every script: the gateway's Development upstream is https://localhost:5090, the API listened on http only; a run setup fault, not a code fault)
2026-12-04 15:32  [e2e]       Through the gateway (API https profile, http://localhost:5080/job-portal): 1c 11 / 11, 0 13 / 13, 1a 31 / 31, 1b 30 / 30, 2 27 / 27  ->  pass
2026-12-04 16:18  [fe]        standards review (with JP0b): the inactive skill mark is a label, so Title Case "No Longer Listed" (`jobUtils.ts` INACTIVE_SKILL_MARK)  ->  `npm run check` exit 0
