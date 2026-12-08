-- 776_JobPortal_AccountGroup_PlanFix.sql
-- Job Portal, phase JP8 groups (2026-12-07, .claude/phases/JobPortal/phase-8-groups/PHASE.md D8-3, D8-14: the speed gate). 770 is applied and not edited.
--
-- Why: the plan check (db-plan-770-groups.sql, realistic scenario R: 10,000 jobs, 10 % limited to groups, 100,000 ministry and 100,000 congregation members)
-- measured fn_AccountGroup at 7.3 ms per account (target under 5 ms) and the alert batch of 200 accounts in groups at 2,089 ms warm (target 1.0 s), most of it
-- fn_AccountGroup through the batch's CROSS APPLY. 770 read the account through fn_AccountCurrent() (its place names, session start and three source branches)
-- in each of its four branches and grouped every branch.
--   JobPortal.fn_AccountGroup(@AccountId)  re-created with the same answer (D8-3, the rules of the 770 header unchanged): the account is read once from
--                            JobPortal.Account with the source-1 condition of fn_AccountCurrent (675) written out (the account active; its dbo.UserDetails row still
--                            has the e-mail, is active, unlocked and not deleted, and keeps the same role and parish); no GROUP BY (a person in one ministry twice,
--                            or in one congregation through the user and the religious person, gives a repeated row, which every caller reads through IN, EXISTS
--                            or DISTINCT). A probe of this shape (rolled back) answered the same rows as the 770 text for every person of db-test-772 (JP8 LOG),
--                            and db-test-772-visible-groups.sql (G-M, V8, V10) passes on it.
--                            If fn_AccountCurrent's source-1 rule ever changes, this function changes with it (the 675 header names the rule).
-- No caller changes: fn_VisibleJob (772) and usp_AlertRun_Manage 3 (773) call it by name.
-- Indexes relied on: PK_Account, PK of dbo.UserDetails, UX_AudienceGroupRole_RoleId, IX_MinistryMember_UserId, PK_Ministry, IX_CongregationMember_UserId,
-- UX_ReligiousPerson_UserId, IX_CongregationMember_ReligiousPersonId, PK_CongregationPresence, PK_Congregation.
-- Never re-run 770 after this script (it would put back the slower text; the answer is the same). Depends on: 770. Check: db-test-772-visible-groups.sql,
-- db-plan-770-groups.sql (Q4, Q7). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER FUNCTION JobPortal.fn_AccountGroup(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    WITH Me AS        -- a current sign-in user (source 1) only: the source-1 rule of fn_AccountCurrent (675), written out
    (
        SELECT s.SourceId AS UserId, s.SourceRoleId, CAST(SYSUTCDATETIME() AS date) AS Today
        FROM JobPortal.Account AS s
        JOIN dbo.UserDetails AS u ON u.Id = s.SourceId AND u.Email = s.Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
                                 AND (u.PrimaryRoleId = s.SourceRoleId OR (u.PrimaryRoleId IS NULL AND s.SourceRoleId IS NULL))
                                 AND (u.ParishId = s.ParishId OR (u.ParishId IS NULL AND s.ParishId IS NULL))
        WHERE s.Id = @AccountId AND s.SourceKind = 1 AND s.IsActive = 1
    )
    -- the role kinds: the live primary role in AudienceGroupRole
    SELECT r.GroupKindId AS GroupKind, 0 AS GroupId
    FROM Me
    JOIN JobPortal.AudienceGroupRole AS r ON r.RoleId = Me.SourceRoleId
    UNION ALL
    -- ministry bodies: the 704 badge-4 rule
    SELECT k.Id, mm.MinistryId
    FROM Me
    JOIN Diocese.MinistryMember AS mm ON mm.UserId = Me.UserId AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.DateFrom <= Me.Today
                                         AND (mm.DateTo IS NULL OR mm.DateTo >= Me.Today)
    JOIN Diocese.Ministry AS mi ON mi.Id = mm.MinistryId AND mi.IsDeleted = 0 AND mi.IsActive = 1
    JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 2
    UNION ALL
    -- congregations: the 704 badge-5 rule, the user's own membership
    SELECT k.Id, cp.CongregationId
    FROM Me
    JOIN dbo.CongregationMember AS cm ON cm.UserId = Me.UserId AND cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5
    JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0 AND cp.Status = 1
    JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId AND c.IsDeleted = 0 AND c.IsActive = 1
    JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 3
    UNION ALL
    -- congregations: the membership of the user's religious person
    SELECT k.Id, cp.CongregationId
    FROM Me
    JOIN dbo.ReligiousPerson AS rp ON rp.UserId = Me.UserId AND rp.IsDeleted = 0
    JOIN dbo.CongregationMember AS cm ON cm.ReligiousPersonId = rp.Id AND cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5
    JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0 AND cp.Status = 1
    JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId AND c.IsDeleted = 0 AND c.IsActive = 1
    JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 3
);
GO
