-- 734_JobPortal_VisibleJob_ClockFix.sql
-- Job Portal, phase JP6 job alerts and Jobs for You (2026-12-07, .claude/phases/JobPortal/phase-6-alerts/PHASE.md D6-1, D6-5, D6-11; rule 0.28):
-- JobPortal.fn_VisibleJob re-created with the rule of 707 unchanged, one clock fix and three more columns. Script 707 is applied and is not edited (rule: a fix is a
-- new script).
--
-- Why (the clock): every writer stores "now" as datetime2(3) (usp_Job_Manage 6: @Now datetime2(3) = SYSUTCDATETIME(), so PublishAt is ROUNDED to the
-- millisecond, up to 0.5 ms later than the moment of the publish), while 707 compared PublishAt with the unrounded SYSUTCDATETIME() (datetime2(7)). The clock
-- of the database server moves in steps of about 15.6 ms (the Windows timer), so for up to one step after a publish whose time was rounded up, SYSUTCDATETIME()
-- was still below the stored PublishAt and the job just published was not visible: Jobs for You read right after a publish missed it in 2 of 12 end-to-end
-- runs (E6-14), and 10 of 40 in a probe; a read one clock step later listed it. The same gap could cost an alert run a job for good: the run takes the candidate
-- jobs with PublishAt <= its rounded @Now and then moves the watermark to that @Now, so a job with PublishAt = @Now that fn_VisibleJob did not yet show was
-- never sent. Now the function compares with CAST(SYSUTCDATETIME() AS datetime2(3)), rounded the same way as every stored time; rounding keeps the order of two
-- moments of the same clock, so a job is visible from the first read after its publish, and to every alert run whose @Now has reached its PublishAt.
-- Why (the columns): Jobs for You (735) ranks every visible job by its publish time and its employment and workplace types; reading them here saves a second
-- read of JobPortal.Job per visible job (measured on 100,000 jobs: about 150 ms of the score statement). The callers that select JobId only are unchanged.
--
--   JobPortal.fn_VisibleJob(@AccountId)   the Open jobs an account may see (JP-D6, JP-D12): an audience row that is Everyone, or the account's diocese, vicariate or
--                            parish (the JP2 rule), or, when the job has OpenToMovers = 1, an audience place that overlaps one of the account's Places I Would Work
--                            (JobPortal.fn_PlaceOverlap, 706: the same place, or one contains the other, the places inside being live). Only Open jobs (Status 2,
--                            PublishAt reached by the clock rounded to the millisecond, ClosingDate today or later in the earliest time zone, not deleted); an
--                            account that is not current (fn_AccountCurrent) sees nothing. Columns: JobId, PublishAt, EmploymentTypeId, WorkplaceTypeId.
-- Indexes: IX_JobAudience_Place (both seeks), PK_PreferencePlace, PK_Job, IX_Job_PublishAt (a caller that limits PublishAt).
-- Depends on: 675 (fn_AccountCurrent), 691 (Job), 696 (JobAudience), 703 (PreferencePlace), 706 (fn_PlaceOverlap), 707.
-- Check: db-test-734-visible-clock.sql (Source/Tests/Database/JobPortal/phase-6-alerts), the JP3 db-test-706-preference.sql and db-plan-706-visibility.sql, the
-- JP2 db-test-696-audience.sql and db-test-697-review-fixes.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER FUNCTION JobPortal.fn_VisibleJob(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT j.Id AS JobId, j.PublishAt, j.EmploymentTypeId, j.WorkplaceTypeId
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
      AND j.PublishAt <= CAST(SYSUTCDATETIME() AS datetime2(3))        -- rounded as every stored time is (usp_Job_Manage: @Now datetime2(3)), 734
      AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date)        -- the earliest calendar date anywhere, the same "today" as usp_Job_Manage
);
GO
