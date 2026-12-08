-- 772_JobPortal_VisibleJob_Groups.sql
-- Job Portal, phase JP8 groups (2026-12-07, .claude/phases/JobPortal/phase-8-groups/PHASE.md D8-1, D8-7, D8-8). 734 is applied and not edited.
--
--   JobPortal.fn_VisibleJob(@AccountId)   re-created from the 734 text: every condition, the clock and the columns (JobId, PublishAt, EmploymentTypeId,
--                            WorkplaceTypeId) unchanged, plus ONE term on the job (D8-1, groups only narrow): the job has no JobAudienceGroup row, OR one of its
--                            rows matches a group the account belongs to now (JobPortal.fn_AccountGroup, 770). The shape is the one of 707 (one IN each, no OR of
--                            correlated subqueries, the 706 lesson): the "no group" side is an anti-semi-join on PK_JobAudienceGroup, the member side the few
--                            groups of one account sought on IX_JobAudienceGroup_Group. A job without groups is seen exactly as before (V8b: the JP2 37 pairs and
--                            the JP3 movers M1 to M8 unchanged).
--
-- THE COPIES OF THE VISIBILITY RULE (D8-8; a change of the rule changes rows 1 and 2 together and re-runs the proofs of rows 1 to 7):
--   1 JobPortal.fn_VisibleJob                         this script (earlier 696, 706, 707, 734)
--   2 JobPortal.usp_AlertRun_Manage 3                 773 (earlier 729, 732, 736, 737, 764, 766): the set-based restatement for a batch (D6-1); proved equal by
--                                                     db-test-736-alert-visible.sql (extended in phase-8-groups) and Q11 of the plan scripts
--   3 usp_Invitation_Manage 1 and 4                   774: call fn_VisibleJob; D8-11 refuses a group-limited job before any visibility read
--   4 usp_Invitation_Manage 6 (canViewJob)            774: calls fn_VisibleJob
--   5 talent reach (fn_TalentReach, fn_TalentPoolReach, TalentPool)   no change: the reach is over places, never over a job's audience (D8-11)
--   6 usp_JobSearch_Manage 2 to 7 (775), usp_SavedJob_Manage 1, 3, 4, usp_Application_Manage 1, 3, usp_ExternalApply_Manage 1, usp_JobAlert_Manage 7,
--     usp_JobForYou_Manage 1                         inherit through fn_VisibleJob
--   7 usp_JobForYou_Manage 1 place points             ranking after fn_VisibleJob, no visibility of its own
--   8 the older definitions                           never re-run (below)
--   9 the C# and the app                              no copy: the API and the app never decide visibility
--
-- NEVER RE-RUN an older script that defines one of the JP8 objects after the JP8 scripts (each would silently drop the group rule and widen the audience):
-- 696, 706, 707, 734 (fn_VisibleJob); 696, 697 (usp_JobAudience_Manage); 691, 692, 694, 696, 697, 698 (usp_Job_Manage); 729, 732, 736, 737, 764, 766
-- (usp_AlertRun_Manage); 752, 760, 763 (usp_Invitation_Manage); 709, 713, 714, 715, 716 (usp_JobSearch_Manage). Also in PHASES.md "Rules in force".
-- APPLY 772 AND 773 BACK TO BACK (the function and its set-based copy).
-- Indexes: IX_JobAudience_Place, PK_PreferencePlace, PK_Job, IX_Job_PublishAt (as 734), PK_JobAudienceGroup, IX_JobAudienceGroup_Group (770).
-- Depends on: 734, 770. Check: db-test-772-visible-groups.sql (V8, V8b, V9) and db-plan-770-groups.sql (Q1, Q2, Q8). Safe to run more than once.
-- Run with sqlcmd -C -I -b.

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
      -- the groups (772, D8-1): a job without groups as before; a job with groups only for a member of one of them now
      AND (   j.Id NOT IN (SELECT g.JobId FROM JobPortal.JobAudienceGroup AS g)
           OR j.Id IN (SELECT g.JobId
                       FROM JobPortal.fn_AccountGroup(@AccountId) AS ag
                       JOIN JobPortal.JobAudienceGroup AS g ON g.GroupKind = ag.GroupKind AND g.GroupId = ag.GroupId))
      AND j.Status = 2
      AND j.IsDeleted = 0
      AND j.PublishAt <= CAST(SYSUTCDATETIME() AS datetime2(3))        -- rounded as every stored time is (usp_Job_Manage: @Now datetime2(3)), 734
      AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date)        -- the earliest calendar date anywhere, the same "today" as usp_Job_Manage
);
GO
