-- 729_JobPortal_AlertRun_Manage.sql
-- Job Portal, phase JP6 job alerts (2026-12-07, .claude/phases/JobPortal/phase-6-alerts/PHASE.md A2, A5, A6, D6-1, D6-4 to D6-10, D6-13, D6-15, D6-16): the work
-- of the background worker (JobPortalWorker, BackgroundJobService). No API endpoint calls this procedure.
--
-- JobPortal.usp_AlertRun_Manage, @ActionId in ascending order with no gap. Actions 3, 4 and 5 first renew the lease of @Holder (the statement of action 1), so a
-- batch never runs on an instance that lost the lease (-12, nothing done).
--   1 (DefaultNumber.One)   take or renew the lease @Name for @Holder (D6-8): one UPDATE of the JobPortal.JobLease row where the lease has expired or @Holder holds
--                           it already; LeaseUntil = now + @LeaseMinutes. Result 1 taken, -12 held by another instance (or no @Holder).
--   2 (DefaultNumber.Two)   release the lease (LeaseUntil = now) where @Holder still holds it. Result 1, or -12 when it no longer held it.
--   3 (DefaultNumber.Three) one alert batch (D6-5, D6-7, D6-9, D6-10): (a) claim up to @BatchSize due alerts (IsPaused 0, NextRunAt reached; the oldest first)
--                           with UPDLOCK, READPAST, ROWLOCK: the claim itself moves NextRunAt to now + @LeaseMinutes, so a second runner (an overlap, a clock
--                           skew) never takes them and a crashed run's alerts are due again after the lease time; (b) the candidate jobs of the whole batch:
--                           published (Status 2, not deleted, ClosingDate today or later) with MIN(watermark) < PublishAt <= now, read once from
--                           IX_Job_PublishAt with the filter columns, the title and the hiring name (the search runs on this small set, the 715 lesson); when
--                           there is none, one statement moves every claimed alert on (watermark, last run, next run); (c) per account of the batch, in its
--                           own transaction: the account's claimed alerts locked again (UPDLOCK; a pause, a delete or a filter change of the seeker waits or
--                           is seen), the visible set JobPortal.fn_VisibleJob(account) restricted to the candidate jobs (the 713 lesson: the visible set first;
--                           the restriction lets the plan drive from the few new jobs), minus the jobs the seeker applied to; each alert's filters on that set;
--                           minus the jobs already in JobAlertSent for the alert; the newest @JobsPerRunMax per alert are inserted into JobAlertSent; one
--                           kind-9 notice per alert with jobs (the unread kind-9 notice of the alert raised: Count + n, CreatedAt now; else a new one); the
--                           alerts' WatermarkAt and LastRunAt = now, FailCount 0, NextRunAt advanced by whole periods past now. Sent rows, notices and
--                           watermarks commit together or not at all. An error inside an account (any THROW, a deadlock) rolls back that account only; its
--                           alerts get FailCount + 1 and NextRunAt = now + @RetryMinutes, and at @FailMax failures in a row they are paused by the system
--                           (IsPaused 1, PausedBySystem 1); the batch goes on. Answers one row: Result (1 or -12), AlertsClaimed, AlertsRun, AlertsFailed,
--                           JobsSent, NoticesWritten, NoticesRaised, FailedAccountId and FailedErrorNumber (the first failure, ids only, for the log).
--   4 (DefaultNumber.Four)  claim one mail batch (D6-13, D6-16): up to @BatchSize accounts with unread notices not yet mailed that were created in the last
--                           @MaxAgeHours (older ones are never mailed, so switching mail on never sends a backlog); every such notice of those accounts gets
--                           MailedAt = now before anything is sent (at most once: a failed send is not retried; the UPDATE with READPAST is the claim). Answers
--                           (1) Result (1 or -12), (2) the current adult accounts to mail (AccountId, Email, FirstName: read here, never from a request), (3)
--                           their claimed notices with what the sentence needs (AccountId, Id, Kind, JobId, ApplicationId, JobAlertId, Status, Count,
--                           CreatedAt, JobTitle, HiringName, ApplicantName, IsApplicantSide, AlertName). A minor (IsAdult 0) or an account that is no longer
--                           current is stamped and not returned: in-app only.
--   5 (DefaultNumber.Five)  one clean-up batch (D6-15): deletes up to @BatchSize notices read more than @RetentionDays (at least 30) days ago, and up to @BatchSize
--                           JobAlertSent rows older than that whose job is no longer Open (they can never be sent again). Unread notices are kept; no
--                           application, résumé copy, message, note, interview or file is deleted (Q5-2). Answers Result (1 or -12), NoticesDeleted,
--                           SentDeleted.
--   any other value: THROW 50001.
-- A recorded deviation (known-deviations.md): none of the actions is an insert, update, delete, get or list of rule 0.25.
-- Called only by the worker, outside any transaction (each account's transaction is its own; a caller's transaction would be rolled back by a failing account).
-- The per-account loop (WHILE over the accounts of one batch, at most @BatchSize) is deliberate (D6-9): one short transaction per account, so one failure never
-- rolls back the batch; every statement inside it is set-based.
-- Indexes relied on: PK_JobLease, IX_JobAlert_Due (the claim), PK_JobAlert, IX_Job_PublishAt (the candidate jobs), IX_JobAudience_Place, PK_JobAudience,
-- PK_PreferencePlace and PK_Job (fn_VisibleJob), UX_Application_JobId_AccountId (applied jobs), PK_JobAlertSent, PK_JobAlertEmploymentType,
-- PK_JobAlertWorkplaceType, IX_Notice_JobAlertId (the coalescing), IX_Notice_Unmailed (the mail claim), IX_Notice_ReadAt and IX_JobAlertSent_SentAt (the
-- clean-up), PK_Account (fn_AccountCurrent).
-- Plan check (rule 0.28.8, not waived): Source/Tests/Database/JobPortal/phase-6-alerts/db-plan-729-alert-run.sql (100,000 jobs, 1,000 of them in the window,
-- 100,000 alerts of 20,000 seekers, 100,000 notices, rolled back); figures in TEST.md.
-- Depends on: 675 (fn_AccountCurrent), 707 (fn_VisibleJob), 708 (Application), 718 (Notice), 727. Check: db-test-729-alert-run.sql, db-test-729-poison.sql and the
-- two-session files db-test-729-race-*.sql in the same folder. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_AlertRun_Manage
    @ActionId      int,
    @Name          varchar(50),
    @Holder        varchar(100),
    @LeaseMinutes  int = 10,
    @BatchSize     int = 200,
    @JobsPerRunMax int = 100,
    @FailMax       int = 5,
    @RetryMinutes  int = 60,
    @MaxAgeHours   int = 24,
    @RetentionDays int = 180
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Held int = 0, @Acc int, @MinWatermark datetime2(3),
            @AlertsClaimed int = 0, @AlertsRun int = 0, @AlertsFailed int = 0, @JobsSent int = 0, @NoticesWritten int = 0, @NoticesRaised int = 0,
            @AccJobs int, @AccWritten int, @AccRaised int, @AccRun int, @FailedAccountId int, @FailedErrorNumber int, @Deleted int;
    DECLARE @Today date = CAST(DATEADD(HOUR, -12, @Now) AS date);        -- the earliest calendar date anywhere, as usp_Job_Manage and fn_VisibleJob

    IF @ActionId IN (1, 3, 4, 5)        -- take or renew the lease (one statement; the second of two racing updates re-reads the row and finds it taken)
    BEGIN
        IF NULLIF(@Holder, '') IS NOT NULL
        BEGIN
            UPDATE JobPortal.JobLease
            SET Holder = @Holder, LeaseUntil = DATEADD(MINUTE, @LeaseMinutes, @Now), AcquiredAt = CASE WHEN Holder = @Holder THEN AcquiredAt ELSE @Now END
            WHERE Name = @Name AND (LeaseUntil <= @Now OR Holder = @Holder);
            SET @Held = @@ROWCOUNT;
        END
    END

    IF @ActionId = 1        -- take or renew the lease
        SELECT CASE WHEN @Held = 1 THEN 1 ELSE -12 END AS Result;
    ELSE IF @ActionId = 2        -- release the lease
    BEGIN
        UPDATE JobPortal.JobLease SET LeaseUntil = @Now WHERE Name = @Name AND Holder = @Holder AND LeaseUntil >= @Now;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -12 END AS Result;
    END
    ELSE IF @ActionId = 3        -- one alert batch
    BEGIN
        IF @Held = 0
        BEGIN
            SELECT -12 AS Result, 0 AS AlertsClaimed, 0 AS AlertsRun, 0 AS AlertsFailed, 0 AS JobsSent, 0 AS NoticesWritten, 0 AS NoticesRaised,
                   CAST(NULL AS int) AS FailedAccountId, CAST(NULL AS int) AS FailedErrorNumber;
            RETURN;
        END

        DECLARE @Claim TABLE (AlertId int NOT NULL PRIMARY KEY, AccountId int NOT NULL, OldNextRunAt datetime2(3) NOT NULL);
        DECLARE @Account TABLE (AccountId int NOT NULL PRIMARY KEY, Done bit NOT NULL);
        DECLARE @New TABLE (JobId int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NOT NULL, CategoryId int NOT NULL, EmploymentTypeId tinyint NOT NULL,
                            WorkplaceTypeId tinyint NOT NULL, HiringKind tinyint NOT NULL, HiringDioceseId int NULL, Title nvarchar(150) NOT NULL,
                            HiringName nvarchar(250) NOT NULL);
        DECLARE @Run TABLE (AlertId int NOT NULL PRIMARY KEY, WatermarkAt datetime2(3) NOT NULL, Frequency tinyint NOT NULL, OldNextRunAt datetime2(3) NOT NULL,
                            Pattern nvarchar(400) NULL, CategoryId int NULL, HiringKind tinyint NULL, DioceseId int NULL, HasEmploymentType bit NOT NULL,
                            HasWorkplaceType bit NOT NULL);
        DECLARE @Visible TABLE (JobId int NOT NULL PRIMARY KEY);
        DECLARE @Match TABLE (AlertId int NOT NULL, JobId int NOT NULL, PublishAt datetime2(3) NOT NULL, PRIMARY KEY (AlertId, JobId));
        DECLARE @Sent TABLE (AlertId int NOT NULL PRIMARY KEY, Jobs int NOT NULL);

        -- (a) the claim: the oldest due alerts; the claim moves NextRunAt to the lease expiry, the old value is kept for the advance
        WITH Due AS
        (
            SELECT TOP (@BatchSize) a.Id, a.AccountId, a.NextRunAt
            FROM JobPortal.JobAlert AS a WITH (UPDLOCK, READPAST, ROWLOCK)
            WHERE a.IsPaused = 0 AND a.NextRunAt <= @Now
            ORDER BY a.NextRunAt, a.Id
        )
        UPDATE Due SET NextRunAt = DATEADD(MINUTE, @LeaseMinutes, @Now)
        OUTPUT inserted.Id, inserted.AccountId, deleted.NextRunAt INTO @Claim (AlertId, AccountId, OldNextRunAt);
        SET @AlertsClaimed = @@ROWCOUNT;

        IF @AlertsClaimed > 0
        BEGIN
            -- (b) the candidate jobs of the whole batch, once
            SELECT @MinWatermark = MIN(a.WatermarkAt) FROM JobPortal.JobAlert AS a JOIN @Claim AS c ON c.AlertId = a.Id;

            INSERT INTO @New (JobId, PublishAt, CategoryId, EmploymentTypeId, WorkplaceTypeId, HiringKind, HiringDioceseId, Title, HiringName)
            SELECT j.Id, j.PublishAt, j.CategoryId, j.EmploymentTypeId, j.WorkplaceTypeId, j.HiringKind,
                   CASE j.HiringKind WHEN 1 THEN j.HiringId
                                     WHEN 2 THEN (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = j.HiringId)
                                     WHEN 4 THEN (SELECT i.DioceseId FROM dbo.Institution AS i WHERE i.Id = j.HiringId) END,
                   j.Title, j.HiringName
            FROM JobPortal.Job AS j
            WHERE j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt > @MinWatermark AND j.PublishAt <= @Now AND j.ClosingDate >= @Today;

            IF NOT EXISTS (SELECT 1 FROM @New)
            BEGIN
                -- nothing new for anyone: one statement moves every claimed alert on (a paused or deleted one is left as it is)
                UPDATE a
                SET WatermarkAt = @Now, LastRunAt = @Now, FailCount = 0,
                    NextRunAt = DATEADD(DAY, CAST(DATEDIFF_BIG(MILLISECOND, c.OldNextRunAt, @Now) / CASE a.Frequency WHEN 1 THEN 86400000 ELSE 604800000 END + 1 AS int)
                                             * CASE a.Frequency WHEN 1 THEN 1 ELSE 7 END, c.OldNextRunAt)
                FROM JobPortal.JobAlert AS a
                JOIN @Claim AS c ON c.AlertId = a.Id
                WHERE a.IsPaused = 0;
                SET @AlertsRun = @@ROWCOUNT;
            END
            ELSE
            BEGIN
                -- (c) one transaction per account
                INSERT INTO @Account (AccountId, Done) SELECT DISTINCT c.AccountId, 0 FROM @Claim AS c;
                WHILE 1 = 1
                BEGIN
                    SET @Acc = NULL;
                    SELECT TOP (1) @Acc = AccountId FROM @Account WHERE Done = 0 ORDER BY AccountId;
                    IF @Acc IS NULL BREAK;

                    DELETE FROM @Run; DELETE FROM @Visible; DELETE FROM @Match; DELETE FROM @Sent;
                    SELECT @AccJobs = 0, @AccWritten = 0, @AccRaised = 0, @AccRun = 0;
                    BEGIN TRY
                        BEGIN TRANSACTION;
                        INSERT INTO @Run (AlertId, WatermarkAt, Frequency, OldNextRunAt, Pattern, CategoryId, HiringKind, DioceseId, HasEmploymentType, HasWorkplaceType)
                        SELECT a.Id, a.WatermarkAt, a.Frequency, c.OldNextRunAt,
                               CASE WHEN a.Search IS NOT NULL THEN N'%' + REPLACE(REPLACE(REPLACE(a.Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END,
                               a.CategoryId, a.HiringKind, a.DioceseId,
                               CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAlertEmploymentType AS t WHERE t.JobAlertId = a.Id) THEN 1 ELSE 0 END,
                               CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAlertWorkplaceType AS t WHERE t.JobAlertId = a.Id) THEN 1 ELSE 0 END
                        FROM JobPortal.JobAlert AS a WITH (UPDLOCK, ROWLOCK)
                        JOIN @Claim AS c ON c.AlertId = a.Id
                        WHERE c.AccountId = @Acc AND a.AccountId = @Acc AND a.IsPaused = 0;
                        SET @AccRun = @@ROWCOUNT;

                        IF @AccRun > 0
                        BEGIN
                            -- the visible set of this account, restricted to the candidate jobs newer than its oldest watermark, minus the jobs it applied to
                            INSERT INTO @Visible (JobId)
                            SELECT v.JobId
                            FROM JobPortal.fn_VisibleJob(@Acc) AS v
                            WHERE v.JobId IN (SELECT n.JobId FROM @New AS n WHERE n.PublishAt > (SELECT MIN(r.WatermarkAt) FROM @Run AS r))
                              AND NOT EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = v.JobId AND ap.AccountId = @Acc);

                            INSERT INTO @Match (AlertId, JobId, PublishAt)
                            SELECT r.AlertId, n.JobId, n.PublishAt
                            FROM @Run AS r
                            JOIN @New AS n ON n.PublishAt > r.WatermarkAt
                            JOIN @Visible AS v ON v.JobId = n.JobId
                            WHERE (r.CategoryId IS NULL OR n.CategoryId = r.CategoryId)
                              AND (r.HiringKind IS NULL OR n.HiringKind = r.HiringKind)
                              AND (r.DioceseId IS NULL OR n.HiringDioceseId = r.DioceseId)
                              AND (r.Pattern IS NULL OR n.Title LIKE r.Pattern OR n.HiringName LIKE r.Pattern)
                              AND (r.HasEmploymentType = 0 OR EXISTS (SELECT 1 FROM JobPortal.JobAlertEmploymentType AS t WHERE t.JobAlertId = r.AlertId AND t.EmploymentTypeId = n.EmploymentTypeId))
                              AND (r.HasWorkplaceType = 0 OR EXISTS (SELECT 1 FROM JobPortal.JobAlertWorkplaceType AS t WHERE t.JobAlertId = r.AlertId AND t.WorkplaceTypeId = n.WorkplaceTypeId))
                              AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAlertSent AS s WHERE s.JobAlertId = r.AlertId AND s.JobId = n.JobId);

                            -- at most @JobsPerRunMax per alert, the newest
                            WITH Ranked AS (SELECT ROW_NUMBER() OVER (PARTITION BY m.AlertId ORDER BY m.PublishAt DESC, m.JobId DESC) AS Rn FROM @Match AS m)
                            DELETE FROM Ranked WHERE Rn > @JobsPerRunMax;

                            INSERT INTO JobPortal.JobAlertSent (JobAlertId, JobId, SentAt) SELECT m.AlertId, m.JobId, @Now FROM @Match AS m;
                            SET @AccJobs = @@ROWCOUNT;
                            INSERT INTO @Sent (AlertId, Jobs) SELECT m.AlertId, COUNT(1) FROM @Match AS m GROUP BY m.AlertId;

                            -- the notices: the unread kind-9 notice of an alert is raised (coalescing, D6-7), else one is written
                            UPDATE n SET [Count] = n.[Count] + s.Jobs, CreatedAt = @Now
                            FROM JobPortal.Notice AS n
                            JOIN @Sent AS s ON s.AlertId = n.JobAlertId
                            WHERE n.Kind = 9 AND n.ReadAt IS NULL AND n.AccountId = @Acc;
                            SET @AccRaised = @@ROWCOUNT;

                            INSERT INTO JobPortal.Notice (AccountId, Kind, JobAlertId, [Count], CreatedAt)
                            SELECT @Acc, 9, s.AlertId, s.Jobs, @Now
                            FROM @Sent AS s
                            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Notice AS n WHERE n.JobAlertId = s.AlertId AND n.Kind = 9 AND n.ReadAt IS NULL AND n.AccountId = @Acc);
                            SET @AccWritten = @@ROWCOUNT;

                            UPDATE a
                            SET WatermarkAt = @Now, LastRunAt = @Now, FailCount = 0,
                                NextRunAt = DATEADD(DAY, CAST(DATEDIFF_BIG(MILLISECOND, r.OldNextRunAt, @Now) / CASE a.Frequency WHEN 1 THEN 86400000 ELSE 604800000 END + 1 AS int)
                                                         * CASE a.Frequency WHEN 1 THEN 1 ELSE 7 END, r.OldNextRunAt)
                            FROM JobPortal.JobAlert AS a
                            JOIN @Run AS r ON r.AlertId = a.Id;
                        END

                        COMMIT TRANSACTION;
                        SELECT @AlertsRun += @AccRun, @JobsSent += @AccJobs, @NoticesWritten += @AccWritten, @NoticesRaised += @AccRaised;
                    END TRY
                    BEGIN CATCH
                        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                        IF @FailedAccountId IS NULL
                            SELECT @FailedAccountId = @Acc, @FailedErrorNumber = ERROR_NUMBER();
                        -- the poison rule (D6-9): delayed by @RetryMinutes; at @FailMax failures in a row paused by the system
                        UPDATE a
                        SET FailCount = CASE WHEN a.FailCount < 255 THEN a.FailCount + 1 ELSE 255 END,
                            NextRunAt = DATEADD(MINUTE, @RetryMinutes, @Now),
                            IsPaused = CASE WHEN a.FailCount + 1 >= @FailMax THEN 1 ELSE a.IsPaused END,
                            PausedBySystem = CASE WHEN a.FailCount + 1 >= @FailMax THEN 1 ELSE a.PausedBySystem END
                        FROM JobPortal.JobAlert AS a
                        JOIN @Claim AS c ON c.AlertId = a.Id
                        WHERE c.AccountId = @Acc AND a.IsPaused = 0;
                        SET @AlertsFailed += @@ROWCOUNT;
                    END CATCH

                    UPDATE @Account SET Done = 1 WHERE AccountId = @Acc;
                END
            END
        END

        SELECT 1 AS Result, @AlertsClaimed AS AlertsClaimed, @AlertsRun AS AlertsRun, @AlertsFailed AS AlertsFailed, @JobsSent AS JobsSent,
               @NoticesWritten AS NoticesWritten, @NoticesRaised AS NoticesRaised, @FailedAccountId AS FailedAccountId, @FailedErrorNumber AS FailedErrorNumber;
    END
    ELSE IF @ActionId = 4        -- claim one mail batch
    BEGIN
        IF @Held = 0
        BEGIN
            SELECT -12 AS Result;
            RETURN;
        END

        DECLARE @Cutoff datetime2(3) = DATEADD(HOUR, -@MaxAgeHours, @Now);
        DECLARE @MailAccount TABLE (AccountId int NOT NULL PRIMARY KEY);
        DECLARE @Mailed TABLE (NoticeId bigint NOT NULL PRIMARY KEY, AccountId int NOT NULL);
        DECLARE @Recipient TABLE (AccountId int NOT NULL PRIMARY KEY, Email nvarchar(255) NOT NULL, FirstName nvarchar(100) NOT NULL);

        INSERT INTO @MailAccount (AccountId)
        SELECT TOP (@BatchSize) x.AccountId
        FROM (SELECT DISTINCT n.AccountId
              FROM JobPortal.Notice AS n WITH (READPAST)
              WHERE n.MailedAt IS NULL AND n.ReadAt IS NULL AND n.CreatedAt >= @Cutoff) AS x
        ORDER BY x.AccountId;

        -- the stamp is the claim: before anything is sent, at most once (a row another runner holds is skipped)
        UPDATE n SET MailedAt = @Now
        OUTPUT inserted.Id, inserted.AccountId INTO @Mailed (NoticeId, AccountId)
        FROM JobPortal.Notice AS n WITH (UPDLOCK, READPAST, ROWLOCK)
        JOIN @MailAccount AS m ON m.AccountId = n.AccountId
        WHERE n.MailedAt IS NULL AND n.ReadAt IS NULL AND n.CreatedAt >= @Cutoff;

        -- adults whose account is current only (D6-16): a minor's notices are stamped and stay in-app
        INSERT INTO @Recipient (AccountId, Email, FirstName)
        SELECT a.AccountId, a.Email, a.FirstName
        FROM JobPortal.fn_AccountCurrent() AS a
        WHERE a.AccountId IN (SELECT m.AccountId FROM @Mailed AS m) AND a.IsAdult = 1;

        SELECT 1 AS Result;
        SELECT r.AccountId, r.Email, r.FirstName FROM @Recipient AS r ORDER BY r.AccountId;
        SELECT n.AccountId, n.Id, CAST(n.Kind AS int) AS Kind, n.JobId, n.ApplicationId, n.JobAlertId, CAST(n.Status AS int) AS Status, n.[Count], n.CreatedAt,
               ISNULL(j.Title, N'') AS JobTitle, ISNULL(j.HiringName, N'') AS HiringName, ISNULL(ap.ApplicantName, N'') AS ApplicantName,
               CAST(CASE WHEN ap.AccountId = n.AccountId THEN 1 ELSE 0 END AS bit) AS IsApplicantSide, ISNULL(ja.Name, N'') AS AlertName
        FROM @Mailed AS m
        JOIN @Recipient AS r ON r.AccountId = m.AccountId
        JOIN JobPortal.Notice AS n ON n.Id = m.NoticeId
        LEFT JOIN JobPortal.Job AS j ON j.Id = n.JobId
        LEFT JOIN JobPortal.Application AS ap ON ap.Id = n.ApplicationId
        LEFT JOIN JobPortal.JobAlert AS ja ON ja.Id = n.JobAlertId
        ORDER BY n.AccountId, n.CreatedAt DESC, n.Id DESC;
    END
    ELSE IF @ActionId = 5        -- one clean-up batch
    BEGIN
        IF @Held = 0
        BEGIN
            SELECT -12 AS Result, 0 AS NoticesDeleted, 0 AS SentDeleted;
            RETURN;
        END

        DECLARE @Before datetime2(3) = DATEADD(DAY, -CASE WHEN @RetentionDays < 30 THEN 30 ELSE @RetentionDays END, @Now);

        DELETE TOP (@BatchSize) FROM JobPortal.Notice WHERE ReadAt IS NOT NULL AND ReadAt < @Before;
        SET @Deleted = @@ROWCOUNT;

        DELETE TOP (@BatchSize) s
        FROM JobPortal.JobAlertSent AS s
        JOIN JobPortal.Job AS j ON j.Id = s.JobId
        WHERE s.SentAt < @Before AND NOT (j.Status = 2 AND j.IsDeleted = 0 AND j.ClosingDate >= @Today);
        SET @AccJobs = @@ROWCOUNT;

        SELECT 1 AS Result, @Deleted AS NoticesDeleted, @AccJobs AS SentDeleted;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_AlertRun_Manage: unknown @ActionId.', 1;
END
GO
