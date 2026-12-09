-- 707_JobPortal_VisibleJob_PlanFix.sql
-- Job Portal, phase JP3 seeker profile (2026-12-04, .claude/phases/JobPortal/phase-3-seeker-profile/PHASE.md D3-9; rule 0.28): JobPortal.fn_VisibleJob re-created
-- with the same rule as 706 and a faster shape. Script 706 is applied and is not edited (rule: a fix is a new script).
--
-- Why: the 100,000-row plan check (db-plan-706-visibility.sql) measured the 706 shape, "j.Id IN (home places) OR (j.OpenToMovers = 1 AND j.Id IN (preference
-- places))": the OR made SQL Server evaluate both subqueries once per Open job (PreferencePlace scan count 28,800, JobAudience 472,800 logical reads even for a
-- seeker with no preference place, 23,049,208 reads and 9 s for the COUNT of a seeker who chose a diocese of 387 parishes).
-- Now: one IN over a UNION ALL of the two id sets, each built once (the home places, and the overlapping places of the preference places joined to the jobs that
-- have OpenToMovers = 1), then the Open-job conditions on JobPortal.Job. Measured on the same 100,000 jobs (warm): no preference place 32 ms (JobAudience 16
-- reads), five places 474 ms, a whole diocese 428 ms (JobAudience 300 reads); the counts equal the brute-force counts.
--
--   JobPortal.fn_VisibleJob(@AccountId)   the Open jobs an account may see (JP-D6, JP-D12): an audience row that is Everyone, or the account's diocese, vicariate or
--                            parish (the JP2 rule), or, when the job has OpenToMovers = 1, an audience place that overlaps one of the account's Places I Would Work
--                            (JobPortal.fn_PlaceOverlap, 706: the same place, or one contains the other, the places inside being live). Only Open jobs (Status 2,
--                            PublishAt reached, ClosingDate today or later in the earliest time zone, not deleted); an account that is not current
--                            (fn_AccountCurrent) sees nothing. Columns: JobId (unchanged).
-- Indexes: IX_JobAudience_Place (both seeks), PK_PreferencePlace, PK_Job.
-- Depends on: 675 (fn_AccountCurrent), 691 (Job), 696 (JobAudience), 703 (PreferencePlace), 706 (fn_PlaceOverlap).
-- Check: db-test-706-preference.sql (the movers' matrix) and db-plan-706-visibility.sql in Source/Tests/Database/JobPortal/phase-3-seeker-profile, and the JP2 tests
-- db-test-696-audience.sql and db-test-697-review-fixes.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER FUNCTION JobPortal.fn_VisibleJob(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT j.Id AS JobId
    FROM JobPortal.Job AS j
    WHERE j.Id IN (-- the JP2 rule: Everyone, or the account's own diocese, vicariate or parish
                   SELECT au.JobId
                   FROM JobPortal.fn_AccountCurrent() AS a
                   CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), a.DioceseId), (CAST(2 AS tinyint), a.VicariateId), (CAST(3 AS tinyint), a.ParishId)) AS p (PlaceKind, PlaceId)
                   JOIN JobPortal.JobAudience AS au ON au.PlaceKind = p.PlaceKind AND au.PlaceId = p.PlaceId
                   WHERE a.AccountId = @AccountId
                   UNION ALL
                   -- the movers' part (D3-9): a job open to movers whose audience overlaps a place the seeker would work in
                   SELECT au.JobId
                   FROM JobPortal.fn_AccountCurrent() AS a
                   JOIN JobPortal.PreferencePlace AS pp ON pp.AccountId = a.AccountId
                   CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
                   JOIN JobPortal.JobAudience AS au ON au.PlaceKind = o.PlaceKind AND au.PlaceId = o.PlaceId
                   JOIN JobPortal.Job AS m ON m.Id = au.JobId AND m.OpenToMovers = 1
                   WHERE a.AccountId = @AccountId)
      AND j.Status = 2
      AND j.IsDeleted = 0
      AND j.PublishAt <= SYSUTCDATETIME()
      AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date)        -- the earliest calendar date anywhere, the same "today" as usp_Job_Manage
);
GO
