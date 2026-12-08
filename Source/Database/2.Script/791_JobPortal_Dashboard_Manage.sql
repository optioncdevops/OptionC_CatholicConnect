-- 791_JobPortal_Dashboard_Manage.sql
-- Job Portal, phase JP9 dashboards (2026-12-07, .claude/phases/JobPortal/phase-9-dashboards/PHASE.md B1, B2, D9-1 to D9-8, D9-15, D9-16).
--
--   JobPortal.usp_Dashboard_Manage  the figures of the landing page of each role (DashboardRepository). Read only: no transaction, no lock. The account is always
--                                   the token's (UserContextData.UserId); the role and the unit are read again from it (fn_PosterUnit, fn_SeekerAccount).
--   @ActionId, in ascending order with no gaps (a recorded deviation: 1 and 2 are not insert and update, the usp_JobSearch_Manage case):
--     1 (DefaultNumber.One)  the poster dashboard (-2 unless fn_PosterUnit): Result, then six result sets:
--                            (1) UnitName, Draft, Scheduled, Open, ClosedLast30Days: the unit's jobs (not deleted) by the shown state of usp_Job_Manage 5 (692;
--                                1 Draft, 4 Closed (Status 3 or the closing date passed), 2 Scheduled (PublishAt in the future), else 3 Open; "today" the date 12
--                                hours behind UTC); Closed counted only when closed (ClosedAt, else the closing date) in the last 30 days. A change of the state
--                                rule is made in usp_Job_Manage and here (D9-3).
--                            (2) Applied, Shortlisted, Selected, NotSelected, Withdrawn, NotViewed (not opened, not withdrawn), Total: the applications to the
--                                unit's Open and Scheduled jobs (D9-4).
--                            (3) closing soon: up to 5 Open jobs closing today to 7 days ahead, soonest first: JobId, Title, HiringName, ClosingDate,
--                                ApplicantCount (not withdrawn), NewCount (not opened, not withdrawn).
--                            (4) InterviewCount (Proposed and Accepted interviews of the unit starting in the next 7 days, D9-5), NeedNewTimeCount (the unit's
--                                "another time asked" interviews that start in the future).
--                            (5) up to 10 of those interviews, soonest first: InterviewId, ApplicationId, JobId, JobTitle, ApplicantName, IsUnderAge (the live
--                                rule of fn_AccountUnderAge), StartsAt, TimeZoneId, DurationMinutes, Mode, Status. Never the place, link or notes.
--                            (6) InvitationsPending (shown Pending: stored 1, no application or "I applied" of the job and person, the job Open, the person
--                                still in fn_TalentAccount; the 760 rule, copied, D9-8), InvitationsAppliedLast30Days (shown Applied, the application or
--                                "I applied" in the last 30 days).
--     2 (DefaultNumber.Two)  the seeker dashboard (-2 unless fn_SeekerAccount): Result, then five result sets:
--                            (1) FirstName, OpenToWork, IsAdult (the live rule), NewAlertJobs (the sum of Count of the unread kind-9 notices), InvitationsPending
--                                (its own shown-Pending invitations; none when it is no longer listed by fn_TalentAccount, the 760 rule).
--                            (2) Applied, Shortlisted, Selected, NotSelected, Withdrawn, WebsiteApplied ("I applied" on a website), ViewedByEmployer (opened by
--                                the employer), Total (its applications, the five statuses).
--                            (3) AwaitingAnswerCount: its Proposed interviews in the future (applications not withdrawn).
--                            (4) up to 10 Proposed and Accepted interviews of the next 7 days, soonest first: InterviewId, ApplicationId, JobTitle, HiringName,
--                                StartsAt, TimeZoneId, DurationMinutes, Mode, Status.
--                            (5) Code, IsDone: the completeness items (fn_ProfileCompleteness), in order.
--   Any other ActionId THROWs 50001.
-- Indexes: IX_Job_Owner (the unit's jobs), IX_Application_JobId_Status (the counts per job), IX_Interview_StartsAt (790: the time windows), IX_Invitation_Unit_SentAt,
-- UX_Invitation_JobId_SeekerAccountId, IX_Application_JobId_AppliedAt and IX_ExternalApply_JobId (the 30-day Applied count, driven from the recent applications),
-- IX_Application_AccountId_AppliedAt, IX_ExternalApply_AccountId_AppliedAt, IX_Invitation_SeekerAccountId_SentAt, IX_Notice_AccountId_Unread,
-- IX_Interview_ApplicationId_StartsAt (the seeker).
-- Plans: db-plan-791-dashboard.sql (Q1, Q2; TEST.md). Check: db-test-791-dashboard.sql (D1 to D12). Depends on: 691, 692, 703, 708, 718, 724, 750, 760, 790.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Dashboard_Manage
    @ActionId  int,
    @AccountId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(DATEADD(HOUR, -12, @Now) AS date);        -- the earliest calendar date anywhere (692)
    DECLARE @WeekEnd datetime2(3) = DATEADD(DAY, 7, @Now), @Since datetime2(3) = DATEADD(DAY, -30, @Now), @ClosedSince date = DATEADD(DAY, -30, @Today);
    DECLARE @UnitKind tinyint, @UnitId int, @UnitName nvarchar(250), @Seeker int, @Listed bit;

    IF @ActionId = 1        -- the poster dashboard
    BEGIN
        SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId, @UnitName = ISNULL(u.UnitName, N'') FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
        IF @UnitKind IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @Job TABLE (Id int NOT NULL PRIMARY KEY, State tinyint NOT NULL, ClosedRecent bit NOT NULL);
        DECLARE @Pair TABLE (JobId int NOT NULL, AccountId int NOT NULL, PRIMARY KEY (JobId, AccountId));
        DECLARE @Candidate TABLE (Id int NOT NULL PRIMARY KEY, SeekerAccountId int NOT NULL);
        DECLARE @Person TABLE (AccountId int NOT NULL PRIMARY KEY);

        -- the unit's jobs with the shown state (692), from IX_Job_Owner
        INSERT INTO @Job (Id, State, ClosedRecent)
        SELECT j.Id, st.State,
               CAST(CASE WHEN st.State = 4 AND (CASE WHEN j.Status = 3 AND j.ClosedAt IS NOT NULL THEN CAST(j.ClosedAt AS date) ELSE j.ClosingDate END) >= @ClosedSince
                         THEN 1 ELSE 0 END AS bit)
        FROM JobPortal.Job AS j
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

        SELECT 1 AS Result;

        -- (1) the jobs by shown state
        SELECT @UnitName AS UnitName,
               ISNULL(SUM(CASE WHEN x.State = 1 THEN 1 ELSE 0 END), 0) AS Draft,
               ISNULL(SUM(CASE WHEN x.State = 2 THEN 1 ELSE 0 END), 0) AS Scheduled,
               ISNULL(SUM(CASE WHEN x.State = 3 THEN 1 ELSE 0 END), 0) AS [Open],
               ISNULL(SUM(CASE WHEN x.State = 4 AND x.ClosedRecent = 1 THEN 1 ELSE 0 END), 0) AS ClosedLast30Days
        FROM @Job AS x;

        -- (2) the applications to the Open and Scheduled jobs (D9-4), from IX_Application_JobId_Status
        SELECT ISNULL(SUM(CASE WHEN a.Status = 1 THEN 1 ELSE 0 END), 0) AS Applied,
               ISNULL(SUM(CASE WHEN a.Status = 2 THEN 1 ELSE 0 END), 0) AS Shortlisted,
               ISNULL(SUM(CASE WHEN a.Status = 3 THEN 1 ELSE 0 END), 0) AS Selected,
               ISNULL(SUM(CASE WHEN a.Status = 4 THEN 1 ELSE 0 END), 0) AS NotSelected,
               ISNULL(SUM(CASE WHEN a.Status = 5 THEN 1 ELSE 0 END), 0) AS Withdrawn,
               ISNULL(SUM(CASE WHEN a.Status <> 5 AND a.FirstViewedAt IS NULL THEN 1 ELSE 0 END), 0) AS NotViewed,
               COUNT(a.Id) AS Total
        FROM @Job AS x
        JOIN JobPortal.Application AS a ON a.JobId = x.Id
        WHERE x.State IN (2, 3);

        -- (3) closing soon: Open jobs closing today to day 7, soonest first, up to 5
        SELECT TOP (5) j.Id AS JobId, j.Title, j.HiringName, j.ClosingDate,
               (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.Status <> 5) AS ApplicantCount,
               (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.Status <> 5 AND a.FirstViewedAt IS NULL) AS NewCount
        FROM @Job AS x
        JOIN JobPortal.Job AS j ON j.Id = x.Id
        WHERE x.State = 3 AND j.ClosingDate >= @Today AND j.ClosingDate <= DATEADD(DAY, 7, @Today)
        ORDER BY j.ClosingDate, j.Id;

        -- (4) the interview counts: the window seeked on IX_Interview_StartsAt, then joined to the unit's applications
        SELECT ISNULL(SUM(CASE WHEN i.StartsAt < @WeekEnd AND i.Status IN (1, 2) THEN 1 ELSE 0 END), 0) AS InterviewCount,
               ISNULL(SUM(CASE WHEN i.Status = 3 THEN 1 ELSE 0 END), 0) AS NeedNewTimeCount
        FROM JobPortal.Interview AS i
        JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
        JOIN @Job AS x ON x.Id = a.JobId
        WHERE i.StartsAt >= @Now AND (i.Status = 3 OR (i.Status IN (1, 2) AND i.StartsAt < @WeekEnd));

        -- (5) up to 10 interviews of the next 7 days, soonest first; the minor rule live for these rows only
        SELECT i.Id AS InterviewId, i.ApplicationId, a.JobId, j.Title AS JobTitle, a.ApplicantName, ISNULL(ua.IsUnderAge, CAST(1 AS bit)) AS IsUnderAge,
               i.StartsAt, i.TimeZoneId, CAST(i.DurationMinutes AS int) AS DurationMinutes, CAST(i.Mode AS int) AS Mode, CAST(i.Status AS int) AS Status
        FROM (SELECT TOP (10) i0.Id, i0.StartsAt
              FROM JobPortal.Interview AS i0
              JOIN JobPortal.Application AS a0 ON a0.Id = i0.ApplicationId
              JOIN @Job AS x ON x.Id = a0.JobId
              WHERE i0.StartsAt >= @Now AND i0.StartsAt < @WeekEnd AND i0.Status IN (1, 2)
              ORDER BY i0.StartsAt, i0.Id) AS t
        JOIN JobPortal.Interview AS i ON i.Id = t.Id
        JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        OUTER APPLY JobPortal.fn_AccountUnderAge(a.AccountId) AS ua
        ORDER BY i.StartsAt, i.Id;

        -- (6) the invitations. Pending (the 760 rule): stored Pending on an Open job, not applied, then the person still listed (checked once per person)
        INSERT INTO @Candidate (Id, SeekerAccountId)
        SELECT i.Id, i.SeekerAccountId
        FROM JobPortal.Invitation AS i
        JOIN @Job AS x ON x.Id = i.JobId AND x.State = 3
        WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND i.Status = 1
          AND NOT EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
          AND NOT EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL);

        INSERT INTO @Person (AccountId)
        SELECT p.AccountId
        FROM (SELECT DISTINCT c.SeekerAccountId AS AccountId FROM @Candidate AS c) AS p
        WHERE EXISTS (SELECT 1 FROM JobPortal.fn_TalentAccount() AS live WHERE live.AccountId = p.AccountId);

        -- Applied in the last 30 days: the (job, person) pairs of the unit's recent applications and "I applied", then their invitations not withdrawn
        INSERT INTO @Pair (JobId, AccountId)
        SELECT a.JobId, a.AccountId
        FROM @Job AS x
        JOIN JobPortal.Application AS a ON a.JobId = x.Id AND a.AppliedAt >= @Since
        UNION
        SELECT e.JobId, e.AccountId
        FROM @Job AS x
        JOIN JobPortal.ExternalApply AS e ON e.JobId = x.Id AND e.AppliedAt >= @Since;

        SELECT (SELECT COUNT(1) FROM @Candidate AS c JOIN @Person AS p ON p.AccountId = c.SeekerAccountId) AS InvitationsPending,
               (SELECT COUNT(1) FROM @Pair AS p
                JOIN JobPortal.Invitation AS i ON i.JobId = p.JobId AND i.SeekerAccountId = p.AccountId
                WHERE i.Status <> 3 AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId) AS InvitationsAppliedLast30Days;
    END
    ELSE IF @ActionId = 2   -- the seeker dashboard
    BEGIN
        SELECT @Seeker = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
        IF @Seeker IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        SET @Listed = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.fn_TalentAccount() AS live WHERE live.AccountId = @Seeker) THEN 1 ELSE 0 END;

        SELECT 1 AS Result;

        -- (1) the account, Open to Work, the alert jobs not opened yet, the shown-Pending invitations
        SELECT ac.FirstName,
               CAST(ISNULL(pr.OpenToWork, 0) AS bit) AS OpenToWork,
               CAST(CASE WHEN ua.IsUnderAge = 0 THEN 1 ELSE 0 END AS bit) AS IsAdult,
               ISNULL((SELECT SUM(n.[Count]) FROM JobPortal.Notice AS n WHERE n.AccountId = @Seeker AND n.Kind = 9 AND n.ReadAt IS NULL), 0) AS NewAlertJobs,
               (SELECT COUNT(1)
                FROM JobPortal.Invitation AS i
                JOIN JobPortal.Job AS j ON j.Id = i.JobId
                WHERE @Listed = 1 AND i.SeekerAccountId = @Seeker AND i.Status = 1
                  AND j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today
                  AND NOT EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = @Seeker)
                  AND NOT EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = @Seeker AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL)) AS InvitationsPending
        FROM JobPortal.Account AS ac
        LEFT JOIN JobPortal.Preference AS pr ON pr.AccountId = ac.Id
        CROSS APPLY JobPortal.fn_AccountUnderAge(ac.Id) AS ua
        WHERE ac.Id = @Seeker;

        -- (2) its applications by status, "I applied" on a website, opened by the employer
        SELECT ISNULL(SUM(CASE WHEN a.Status = 1 THEN 1 ELSE 0 END), 0) AS Applied,
               ISNULL(SUM(CASE WHEN a.Status = 2 THEN 1 ELSE 0 END), 0) AS Shortlisted,
               ISNULL(SUM(CASE WHEN a.Status = 3 THEN 1 ELSE 0 END), 0) AS Selected,
               ISNULL(SUM(CASE WHEN a.Status = 4 THEN 1 ELSE 0 END), 0) AS NotSelected,
               ISNULL(SUM(CASE WHEN a.Status = 5 THEN 1 ELSE 0 END), 0) AS Withdrawn,
               (SELECT COUNT(1) FROM JobPortal.ExternalApply AS e WHERE e.AccountId = @Seeker AND e.AppliedAt IS NOT NULL) AS WebsiteApplied,
               ISNULL(SUM(CASE WHEN a.FirstViewedAt IS NOT NULL THEN 1 ELSE 0 END), 0) AS ViewedByEmployer,
               COUNT(a.Id) AS Total
        FROM JobPortal.Application AS a
        WHERE a.AccountId = @Seeker;

        -- (3) its Proposed interviews in the future
        SELECT COUNT(1) AS AwaitingAnswerCount
        FROM JobPortal.Application AS a
        JOIN JobPortal.Interview AS i ON i.ApplicationId = a.Id AND i.StartsAt >= @Now AND i.Status = 1
        WHERE a.AccountId = @Seeker AND a.Status <> 5;

        -- (4) up to 10 Proposed and Accepted interviews of the next 7 days
        SELECT TOP (10) i.Id AS InterviewId, i.ApplicationId, j.Title AS JobTitle, j.HiringName, i.StartsAt, i.TimeZoneId,
               CAST(i.DurationMinutes AS int) AS DurationMinutes, CAST(i.Mode AS int) AS Mode, CAST(i.Status AS int) AS Status
        FROM JobPortal.Application AS a
        JOIN JobPortal.Interview AS i ON i.ApplicationId = a.Id AND i.StartsAt >= @Now AND i.StartsAt < @WeekEnd AND i.Status IN (1, 2)
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.AccountId = @Seeker AND a.Status <> 5
        ORDER BY i.StartsAt, i.Id;

        -- (5) the completeness items
        SELECT c.Code, c.IsDone FROM JobPortal.fn_ProfileCompleteness(@Seeker) AS c ORDER BY c.SortOrder;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
