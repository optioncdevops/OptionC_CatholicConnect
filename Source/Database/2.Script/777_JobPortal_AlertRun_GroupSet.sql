-- 777_JobPortal_AlertRun_GroupSet.sql
-- Job Portal, phase JP8 groups (2026-12-07, .claude/phases/JobPortal/phase-8-groups/PHASE.md D8-8 row 2, D8-14: the speed gate). 773 is applied and not edited.
--
-- Why: on the realistic data of db-plan-770-groups.sql (10,000 jobs, 10 % limited to groups, 200 alert accounts who are sign-in users in groups) the alert
-- batch took about 1.85 s with group rows against about 1.5 s without them: the group term of 773 filled @AccountGroup by CROSS APPLY JobPortal.fn_AccountGroup
-- per account of the batch, about 460 ms for 200 accounts (fn_AccountGroup costs 2 to 4 ms per call even after 776). The +20 % / +30 ms gate of D8-14 was missed.
--   JobPortal.usp_AlertRun_Manage  re-created from 773 (766's text and its live birth-date rule of action 4 kept; 773's group term kept) with one change in action
--                               3: the batch's memberships are read set-based, the rule of fn_AccountGroup (776) written once more for the batch's accounts
--                               (@GroupUser: the current source-1 accounts, the 675 source-1 rule as 776 writes it) and only for the groups that the batch's candidate
--                               jobs name (@NewGroup), under OPTION (RECOMPILE). This is part of the D6-1 deviation (the run restates the visibility rule for a set of
--                               accounts; recorded in known-deviations.md); a change of fn_AccountGroup changes this statement too. The header of 737 describes the
--                               ActionIds (1 to 5, unchanged).
-- THIS IS COPY 2 OF THE VISIBILITY RULE (the list of copies is in the header of 772). Never re-run 729, 732, 736, 737, 764, 766 or 773 after this script.
-- Check: db-test-772-visible-groups.sql V10 (every pair of the run equals fn_VisibleJob, accounts in, out of and between groups of every kind and live state),
-- db-test-736-alert-visible.sql V1 to V6, db-plan-770-groups.sql Q4 and Q11. Depends on: 773, 776. Safe to run more than once. Run with sqlcmd -C -I -b.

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

        -- the watermark a run leaves: @Now less @OverlapMinutes (never below the alert's own watermark), so the next run looks again at the last minutes and
        -- finds a job whose publish began before this run's @Now but committed after this run read the jobs (usp_Job_Manage stamps PublishAt when it starts);
        -- JobAlertSent (PK JobAlertId, JobId) keeps every job sent once
        DECLARE @OverlapMinutes int = 5;
        DECLARE @NextWatermark datetime2(3) = DATEADD(MINUTE, -@OverlapMinutes, @Now);
        DECLARE @Claim TABLE (AlertId int NOT NULL PRIMARY KEY, AccountId int NOT NULL, OldNextRunAt datetime2(3) NOT NULL);
        DECLARE @Account TABLE (AccountId int NOT NULL PRIMARY KEY, MinWatermark datetime2(3) NOT NULL, Done bit NOT NULL);
        DECLARE @New TABLE (JobId int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NOT NULL, CategoryId int NOT NULL, EmploymentTypeId tinyint NOT NULL,
                            WorkplaceTypeId tinyint NOT NULL, HiringKind tinyint NOT NULL, HiringDioceseId int NULL, Title nvarchar(150) NOT NULL,
                            HiringName nvarchar(250) NOT NULL, OpenToMovers bit NOT NULL);
        DECLARE @NewAudience TABLE (PlaceKind tinyint NOT NULL, PlaceId int NOT NULL, JobId int NOT NULL, OpenToMovers bit NOT NULL, PRIMARY KEY (PlaceKind, PlaceId, JobId));
        DECLARE @AccountPlace TABLE (AccountId int NOT NULL, PlaceKind tinyint NOT NULL, PlaceId int NOT NULL, MoversOnly bit NOT NULL,
                                     PRIMARY KEY (PlaceKind, PlaceId, AccountId));
        DECLARE @Run TABLE (AccountId int NOT NULL, AlertId int NOT NULL, WatermarkAt datetime2(3) NOT NULL, LastRunAt datetime2(3) NULL, Pattern nvarchar(400) NULL, CategoryId int NULL,
                            HiringKind tinyint NULL, DioceseId int NULL, HasEmploymentType bit NOT NULL, HasWorkplaceType bit NOT NULL, PRIMARY KEY (AccountId, AlertId));
        DECLARE @Match TABLE (AccountId int NOT NULL, AlertId int NOT NULL, JobId int NOT NULL, Rn bigint NOT NULL, PRIMARY KEY (AccountId, AlertId, JobId));
        DECLARE @Visible TABLE (AccountId int NOT NULL, JobId int NOT NULL, PublishAt datetime2(3) NOT NULL, CategoryId int NOT NULL, EmploymentTypeId tinyint NOT NULL,
                                WorkplaceTypeId tinyint NOT NULL, HiringKind tinyint NOT NULL, HiringDioceseId int NULL, Title nvarchar(150) NOT NULL,
                                HiringName nvarchar(250) NOT NULL, PRIMARY KEY (AccountId, JobId));
        -- the per-account tables are keyed by the account and never emptied inside the loop (deleting table-variable rows cost 5 ms per account, 732 / 736)
        DECLARE @Live TABLE (AccountId int NOT NULL, AlertId int NOT NULL, Frequency tinyint NOT NULL, OldNextRunAt datetime2(3) NOT NULL, PRIMARY KEY (AccountId, AlertId));
        DECLARE @SentRow TABLE (AccountId int NOT NULL, AlertId int NOT NULL, JobId int NOT NULL, PRIMARY KEY (AccountId, AlertId, JobId));
        DECLARE @Current TABLE (AccountId int NOT NULL PRIMARY KEY);        -- the batch's accounts still current inside the write transaction (737)
        DECLARE @Open TABLE (JobId int NOT NULL PRIMARY KEY);               -- the matched jobs still Open inside the write transaction (737)
        DECLARE @Send TABLE (AlertId int NOT NULL, JobId int NOT NULL, PRIMARY KEY (AlertId, JobId));        -- the rows the batch sends (737)
        DECLARE @AccountGroup TABLE (AccountId int NOT NULL, GroupKind tinyint NOT NULL, GroupId int NOT NULL, PRIMARY KEY (GroupKind, GroupId, AccountId));        -- 773
        DECLARE @NewGroup TABLE (JobId int NOT NULL, GroupKind tinyint NOT NULL, GroupId int NOT NULL, PRIMARY KEY (JobId, GroupKind, GroupId));        -- 773
        DECLARE @GroupUser TABLE (AccountId int NOT NULL PRIMARY KEY, UserId int NOT NULL, RoleId int NULL);        -- the batch's current sign-in users (777)
        DECLARE @UtcToday date = CAST(SYSUTCDATETIME() AS date);        -- "today" of the membership rules (704, 770): the UTC date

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
            SELECT @MinWatermark = MIN(a.WatermarkAt) FROM JobPortal.JobAlert AS a WITH (FORCESEEK) JOIN @Claim AS c ON c.AlertId = a.Id;

            INSERT INTO @New (JobId, PublishAt, CategoryId, EmploymentTypeId, WorkplaceTypeId, HiringKind, HiringDioceseId, Title, HiringName, OpenToMovers)
            SELECT j.Id, j.PublishAt, j.CategoryId, j.EmploymentTypeId, j.WorkplaceTypeId, j.HiringKind,
                   CASE j.HiringKind WHEN 1 THEN j.HiringId
                                     WHEN 2 THEN (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = j.HiringId)
                                     WHEN 4 THEN (SELECT i.DioceseId FROM dbo.Institution AS i WHERE i.Id = j.HiringId) END,
                   j.Title, j.HiringName, j.OpenToMovers
            FROM JobPortal.Job AS j
            WHERE j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt > @MinWatermark AND j.PublishAt <= @Now AND j.ClosingDate >= @Today;

            IF NOT EXISTS (SELECT 1 FROM @New)
            BEGIN
                -- nothing new for anyone: one statement moves every claimed alert on (a paused or deleted one is left as it is)
                UPDATE a
                SET WatermarkAt = CASE WHEN a.WatermarkAt > @NextWatermark THEN a.WatermarkAt ELSE @NextWatermark END, LastRunAt = @Now, FailCount = 0,
                    NextRunAt = DATEADD(DAY, CAST(DATEDIFF_BIG(MILLISECOND, c.OldNextRunAt, @Now) / CASE a.Frequency WHEN 1 THEN 86400000 ELSE 604800000 END + 1 AS int)
                                             * CASE a.Frequency WHEN 1 THEN 1 ELSE 7 END, c.OldNextRunAt)
                FROM JobPortal.JobAlert AS a WITH (FORCESEEK)
                JOIN @Claim AS c ON c.AlertId = a.Id
                WHERE a.IsPaused = 0;
                SET @AlertsRun = @@ROWCOUNT;
            END
            ELSE
            BEGIN
                -- (c) the matching of the whole batch, set-based, before any transaction: the claimed alerts' filters; per account its visible new jobs
                -- (newer than the account's oldest watermark, not applied to); each alert's filters on them, minus the jobs already sent to the alert; the
                -- newest first per alert (Rn)
                INSERT INTO @Run (AccountId, AlertId, WatermarkAt, LastRunAt, Pattern, CategoryId, HiringKind, DioceseId, HasEmploymentType, HasWorkplaceType)
                SELECT c.AccountId, a.Id, a.WatermarkAt, a.LastRunAt,
                       CASE WHEN a.Search IS NOT NULL THEN N'%' + REPLACE(REPLACE(REPLACE(a.Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END,
                       a.CategoryId, a.HiringKind, a.DioceseId,
                       CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAlertEmploymentType AS t WHERE t.JobAlertId = a.Id) THEN 1 ELSE 0 END,
                       CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAlertWorkplaceType AS t WHERE t.JobAlertId = a.Id) THEN 1 ELSE 0 END
                FROM JobPortal.JobAlert AS a WITH (FORCESEEK)
                JOIN @Claim AS c ON c.AlertId = a.Id
                WHERE a.AccountId = c.AccountId AND a.IsPaused = 0;

                INSERT INTO @Account (AccountId, MinWatermark, Done)
                SELECT c.AccountId, ISNULL(MIN(r.WatermarkAt), @Now), 0
                FROM @Claim AS c
                LEFT JOIN @Run AS r ON r.AlertId = c.AlertId
                GROUP BY c.AccountId;

                -- the visible new jobs of every account of the batch at once. This is the rule of JobPortal.fn_VisibleJob (707 / 734) written for a set of
                -- accounts and a set of jobs (fn_VisibleJob takes one account; asked per account it read every Everyone job, or probed each new job, about
                -- 45 ms per account; asked for the whole batch through CROSS APPLY, 3.3 s): an audience row of the job that is Everyone or the account's
                -- diocese, vicariate or parish, or, for a job open to movers, a place that overlaps one of the account's Places I Would Work
                -- (fn_PlaceOverlap); only accounts that are current (fn_AccountCurrent); the jobs are the Open candidates of @New (Status 2, not deleted,
                -- PublishAt reached, ClosingDate today or later, the conditions of fn_VisibleJob). db-test-736-alert-visible.sql proves it gives the same pairs
                -- as fn_VisibleJob; a change of the rule changes both (D6-1)
                INSERT INTO @NewAudience (PlaceKind, PlaceId, JobId, OpenToMovers)
                SELECT au.PlaceKind, au.PlaceId, au.JobId, n.OpenToMovers
                FROM @New AS n
                JOIN JobPortal.JobAudience AS au ON au.JobId = n.JobId;

                INSERT INTO @AccountPlace (AccountId, PlaceKind, PlaceId, MoversOnly)
                SELECT x.AccountId, x.PlaceKind, x.PlaceId, MIN(x.MoversOnly)
                FROM (SELECT a.AccountId, p.PlaceKind, p.PlaceId, 0 AS MoversOnly
                      FROM @Account AS b
                      JOIN JobPortal.fn_AccountCurrent() AS a ON a.AccountId = b.AccountId
                      CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), a.DioceseId), (CAST(2 AS tinyint), a.VicariateId), (CAST(3 AS tinyint), a.ParishId)) AS p (PlaceKind, PlaceId)
                      WHERE p.PlaceId IS NOT NULL
                      UNION ALL
                      SELECT a.AccountId, o.PlaceKind, o.PlaceId, 1
                      FROM @Account AS b
                      JOIN JobPortal.fn_AccountCurrent() AS a ON a.AccountId = b.AccountId
                      JOIN JobPortal.PreferencePlace AS pp ON pp.AccountId = a.AccountId
                      CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
                      WHERE o.PlaceId IS NOT NULL) AS x
                GROUP BY x.AccountId, x.PlaceKind, x.PlaceId;

                -- the groups (773, D8-1, the term of fn_VisibleJob 772): the group rows of the candidate jobs, and the groups every account of the batch belongs to now
                -- (fn_AccountGroup, read once per account of the batch); a job with group rows is kept below only for an account in one of its groups
                INSERT INTO @NewGroup (JobId, GroupKind, GroupId)
                SELECT g.JobId, g.GroupKind, g.GroupId FROM @New AS n JOIN JobPortal.JobAudienceGroup AS g ON g.JobId = n.JobId;

                -- (777) the memberships of the whole batch in set-based statements: the rule of JobPortal.fn_AccountGroup (770 / 776) written for a set of
                -- accounts and only for the groups the batch's jobs name (fn_AccountGroup asked per account through CROSS APPLY took about 460 ms for 200
                -- accounts in groups); a current source-1 account only (the 675 source-1 rule, as 776); role kinds by the live primary role; ministry bodies by
                -- the 704 badge-4 rule; congregations by the badge-5 rule (the user's membership or its religious person's). db-test-772-visible-groups.sql V10
                -- and db-test-736-alert-visible.sql V6 prove the run still sends exactly the pairs of fn_VisibleJob; a change of fn_AccountGroup changes this too
                IF EXISTS (SELECT 1 FROM @NewGroup)
                BEGIN
                    INSERT INTO @GroupUser (AccountId, UserId, RoleId)
                    SELECT b.AccountId, s.SourceId, s.SourceRoleId
                    FROM @Account AS b
                    JOIN JobPortal.Account AS s ON s.Id = b.AccountId AND s.SourceKind = 1 AND s.IsActive = 1
                    JOIN dbo.UserDetails AS u ON u.Id = s.SourceId AND u.Email = s.Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
                                             AND (u.PrimaryRoleId = s.SourceRoleId OR (u.PrimaryRoleId IS NULL AND s.SourceRoleId IS NULL))
                                             AND (u.ParishId = s.ParishId OR (u.ParishId IS NULL AND s.ParishId IS NULL));

                    INSERT INTO @AccountGroup (AccountId, GroupKind, GroupId)
                    SELECT DISTINCT x.AccountId, x.GroupKind, x.GroupId
                    FROM (SELECT gu.AccountId, r.GroupKindId AS GroupKind, 0 AS GroupId
                          FROM @GroupUser AS gu JOIN JobPortal.AudienceGroupRole AS r ON r.RoleId = gu.RoleId
                          UNION ALL
                          SELECT gu.AccountId, k.Id, mm.MinistryId
                          FROM @GroupUser AS gu
                          JOIN Diocese.MinistryMember AS mm ON mm.UserId = gu.UserId AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.DateFrom <= @UtcToday
                                                               AND (mm.DateTo IS NULL OR mm.DateTo >= @UtcToday)
                          JOIN Diocese.Ministry AS mi ON mi.Id = mm.MinistryId AND mi.IsDeleted = 0 AND mi.IsActive = 1
                          JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 2
                          UNION ALL
                          SELECT gu.AccountId, k.Id, cp.CongregationId
                          FROM @GroupUser AS gu
                          JOIN dbo.CongregationMember AS cm ON cm.UserId = gu.UserId AND cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5
                          JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0 AND cp.Status = 1
                          JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId AND c.IsDeleted = 0 AND c.IsActive = 1
                          JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 3
                          UNION ALL
                          SELECT gu.AccountId, k.Id, cp.CongregationId
                          FROM @GroupUser AS gu
                          JOIN dbo.ReligiousPerson AS rp ON rp.UserId = gu.UserId AND rp.IsDeleted = 0
                          JOIN dbo.CongregationMember AS cm ON cm.ReligiousPersonId = rp.Id AND cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5
                          JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0 AND cp.Status = 1
                          JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId AND c.IsDeleted = 0 AND c.IsActive = 1
                          JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 3) AS x
                    WHERE EXISTS (SELECT 1 FROM @NewGroup AS ng WHERE ng.GroupKind = x.GroupKind AND ng.GroupId = x.GroupId)        -- only the groups the batch's jobs name
                    OPTION (RECOMPILE);        -- compiled with the real row counts of the table variables
                END

                INSERT INTO @Visible (AccountId, JobId, PublishAt, CategoryId, EmploymentTypeId, WorkplaceTypeId, HiringKind, HiringDioceseId, Title, HiringName)
                SELECT x.AccountId, n.JobId, n.PublishAt, n.CategoryId, n.EmploymentTypeId, n.WorkplaceTypeId, n.HiringKind, n.HiringDioceseId, n.Title, n.HiringName
                FROM (SELECT DISTINCT ap.AccountId, na.JobId
                      FROM @AccountPlace AS ap
                      JOIN @NewAudience AS na ON na.PlaceKind = ap.PlaceKind AND na.PlaceId = ap.PlaceId
                      WHERE ap.MoversOnly = 0 OR na.OpenToMovers = 1) AS x
                JOIN @Account AS b ON b.AccountId = x.AccountId
                JOIN @New AS n ON n.JobId = x.JobId
                WHERE n.PublishAt > b.MinWatermark
                  AND NOT EXISTS (SELECT 1 FROM JobPortal.Application AS ap2 WHERE ap2.JobId = x.JobId AND ap2.AccountId = x.AccountId)
                  AND (NOT EXISTS (SELECT 1 FROM @NewGroup AS ng WHERE ng.JobId = x.JobId)
                       OR EXISTS (SELECT 1 FROM @NewGroup AS ng JOIN @AccountGroup AS ag ON ag.GroupKind = ng.GroupKind AND ag.GroupId = ng.GroupId AND ag.AccountId = x.AccountId
                                  WHERE ng.JobId = x.JobId))
                OPTION (RECOMPILE);        -- compiled with the real row counts of the table variables (no inline function here: a few milliseconds)

                INSERT INTO @Match (AccountId, AlertId, JobId, Rn)
                SELECT m.AccountId, m.AlertId, m.JobId, ROW_NUMBER() OVER (PARTITION BY m.AlertId ORDER BY m.PublishAt DESC, m.JobId DESC)
                FROM (SELECT r.AccountId, r.AlertId, n.JobId, n.PublishAt
                      FROM @Run AS r
                      JOIN @Visible AS n ON n.AccountId = r.AccountId AND n.PublishAt > r.WatermarkAt
                      WHERE (r.CategoryId IS NULL OR n.CategoryId = r.CategoryId)
                        AND (r.HiringKind IS NULL OR n.HiringKind = r.HiringKind)
                        AND (r.DioceseId IS NULL OR n.HiringDioceseId = r.DioceseId)
                        AND (r.Pattern IS NULL OR n.Title LIKE r.Pattern OR n.HiringName LIKE r.Pattern)
                        AND (r.HasEmploymentType = 0 OR EXISTS (SELECT 1 FROM JobPortal.JobAlertEmploymentType AS t WHERE t.JobAlertId = r.AlertId AND t.EmploymentTypeId = n.EmploymentTypeId))
                        AND (r.HasWorkplaceType = 0 OR EXISTS (SELECT 1 FROM JobPortal.JobAlertWorkplaceType AS t WHERE t.JobAlertId = r.AlertId AND t.WorkplaceTypeId = n.WorkplaceTypeId))
                        -- already sent to the alert: only a job published before the alert's last run can have been (a run sends jobs published by its own
                        -- @Now and stamps LastRunAt = @Now in the same transaction), so only those are looked up; the sent INSERT checks every match again (737)
                        AND NOT (r.LastRunAt IS NOT NULL AND n.PublishAt <= r.LastRunAt AND EXISTS (SELECT 1 FROM JobPortal.JobAlertSent AS s WHERE s.JobAlertId = r.AlertId AND s.JobId = n.JobId))) AS m
                OPTION (RECOMPILE);

                -- (d) the writes of the whole batch in one transaction, set-based: the claimed alerts locked again (a pause or a delete of the seeker waits, or is
                -- seen and the alert is not run); the newest @JobsPerRunMax matches per alert sent when they are still Open, of a current account and not
                -- yet sent (737); one kind-9 notice per alert with jobs (the unread kind-9
                -- notice of the alert raised: Count + n, CreatedAt now; else a new one); the watermarks and next runs moved. Sent rows, notices and
                -- watermarks commit together or not at all.
                BEGIN TRY
                    BEGIN TRANSACTION;
                    INSERT INTO @Live (AccountId, AlertId, Frequency, OldNextRunAt)
                    SELECT c.AccountId, a.Id, a.Frequency, c.OldNextRunAt
                    FROM JobPortal.JobAlert AS a WITH (UPDLOCK, ROWLOCK, FORCESEEK)
                    JOIN @Claim AS c ON c.AlertId = a.Id
                    WHERE a.AccountId = c.AccountId AND a.IsPaused = 0;
                    SET @AccRun = @@ROWCOUNT;

                    -- the matches filtered again inside the transaction (737): the job still Open and the account still current (read once per account),
                    -- so the counts are what the seeker can open; a job already sent to the alert is skipped, not a failure
                    INSERT INTO @Current (AccountId)
                    SELECT b.AccountId FROM @Account AS b WHERE EXISTS (SELECT 1 FROM JobPortal.fn_AccountCurrent() AS ac WHERE ac.AccountId = b.AccountId);

                    INSERT INTO @Open (JobId)
                    SELECT n.JobId FROM @New AS n
                    JOIN JobPortal.Job AS j ON j.Id = n.JobId
                    WHERE j.Status = 2 AND j.IsDeleted = 0 AND j.ClosingDate >= @Today AND j.PublishAt <= @Now;

                    -- the rows to send are chosen in their own statement: an INSERT that reads its own target table gets a Halloween spool of every row
                    -- (measured: the sent insert 0.57 s became 1.2 s per batch of 13,902 rows)
                    INSERT INTO @Send (AlertId, JobId)
                    SELECT m.AlertId, m.JobId
                    FROM @Match AS m
                    JOIN @Live AS l ON l.AccountId = m.AccountId AND l.AlertId = m.AlertId
                    JOIN @Current AS cu ON cu.AccountId = m.AccountId
                    JOIN @Open AS o ON o.JobId = m.JobId
                    WHERE m.Rn <= @JobsPerRunMax
                      AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAlertSent AS s WHERE s.JobAlertId = m.AlertId AND s.JobId = m.JobId)
                    OPTION (RECOMPILE);        -- compiled with the real row counts of the table variables (thousands of matches)

                    INSERT INTO JobPortal.JobAlertSent (JobAlertId, JobId, SentAt)
                    OUTPUT 0, inserted.JobAlertId, inserted.JobId INTO @SentRow (AccountId, AlertId, JobId)
                    SELECT x.AlertId, x.JobId, @Now
                    FROM @Send AS x;
                    SET @AccJobs = @@ROWCOUNT;

                    UPDATE n SET [Count] = n.[Count] + s.Jobs, CreatedAt = @Now
                    FROM JobPortal.Notice AS n
                    JOIN (SELECT r.AlertId, COUNT(1) AS Jobs FROM @SentRow AS r GROUP BY r.AlertId) AS s ON s.AlertId = n.JobAlertId
                    JOIN @Live AS l ON l.AlertId = s.AlertId
                    WHERE n.Kind = 9 AND n.ReadAt IS NULL AND n.AccountId = l.AccountId;
                    SET @AccRaised = @@ROWCOUNT;

                    INSERT INTO JobPortal.Notice (AccountId, Kind, JobAlertId, [Count], CreatedAt)
                    SELECT l.AccountId, 9, s.AlertId, s.Jobs, @Now
                    FROM (SELECT r.AlertId, COUNT(1) AS Jobs FROM @SentRow AS r GROUP BY r.AlertId) AS s
                    JOIN @Live AS l ON l.AlertId = s.AlertId
                    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Notice AS n WHERE n.JobAlertId = s.AlertId AND n.Kind = 9 AND n.ReadAt IS NULL AND n.AccountId = l.AccountId);
                    SET @AccWritten = @@ROWCOUNT;

                    UPDATE a
                    SET WatermarkAt = CASE WHEN a.WatermarkAt > @NextWatermark THEN a.WatermarkAt ELSE @NextWatermark END, LastRunAt = @Now, FailCount = 0,
                        NextRunAt = DATEADD(DAY, CAST(DATEDIFF_BIG(MILLISECOND, l.OldNextRunAt, @Now) / CASE l.Frequency WHEN 1 THEN 86400000 ELSE 604800000 END + 1 AS int)
                                                 * CASE l.Frequency WHEN 1 THEN 1 ELSE 7 END, l.OldNextRunAt)
                    FROM JobPortal.JobAlert AS a WITH (FORCESEEK)
                    JOIN @Live AS l ON l.AlertId = a.Id;

                    COMMIT TRANSACTION;
                    SELECT @AlertsRun = @AccRun, @JobsSent = @AccJobs, @NoticesWritten = @AccWritten, @NoticesRaised = @AccRaised;
                    UPDATE @Account SET Done = 1;
                END TRY
                BEGIN CATCH
                    -- any error (a deadlock, an overflow of one alert's notice): the batch is rolled back and run again one account at a time below, so only
                    -- the failing account is rolled back and gets the poison rule (D6-9). Table variables keep their rows through a rollback: emptied here.
                    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                    DELETE FROM @Live;
                    DELETE FROM @SentRow;
                    DELETE FROM @Current;
                    DELETE FROM @Open;
                    DELETE FROM @Send;
                END CATCH

                -- (e) only after a failed batch: one transaction per account (the same writes for the account's alerts)
                WHILE 1 = 1
                BEGIN
                    SET @Acc = NULL;
                    SELECT TOP (1) @Acc = AccountId FROM @Account WHERE Done = 0 ORDER BY AccountId;
                    IF @Acc IS NULL BREAK;

                    SELECT @AccJobs = 0, @AccWritten = 0, @AccRaised = 0, @AccRun = 0;
                    BEGIN TRY
                        BEGIN TRANSACTION;
                        INSERT INTO @Live (AccountId, AlertId, Frequency, OldNextRunAt)
                        SELECT @Acc, a.Id, a.Frequency, c.OldNextRunAt
                        FROM JobPortal.JobAlert AS a WITH (UPDLOCK, ROWLOCK, FORCESEEK)
                        JOIN @Claim AS c ON c.AlertId = a.Id
                        WHERE c.AccountId = @Acc AND a.AccountId = @Acc AND a.IsPaused = 0;
                        SET @AccRun = @@ROWCOUNT;

                        IF @AccRun > 0
                        BEGIN
                            INSERT INTO JobPortal.JobAlertSent (JobAlertId, JobId, SentAt)
                            OUTPUT @Acc, inserted.JobAlertId, inserted.JobId INTO @SentRow (AccountId, AlertId, JobId)
                            SELECT m.AlertId, m.JobId, @Now
                            FROM @Match AS m
                            JOIN @Live AS l ON l.AccountId = @Acc AND l.AlertId = m.AlertId
                            JOIN JobPortal.Job AS j ON j.Id = m.JobId
                            WHERE m.AccountId = @Acc AND m.Rn <= @JobsPerRunMax
                              AND j.Status = 2 AND j.IsDeleted = 0 AND j.ClosingDate >= @Today AND j.PublishAt <= @Now
                              AND EXISTS (SELECT 1 FROM JobPortal.fn_AccountCurrent() AS ac WHERE ac.AccountId = @Acc)
                              AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAlertSent AS s WHERE s.JobAlertId = m.AlertId AND s.JobId = m.JobId);
                            SET @AccJobs = @@ROWCOUNT;

                            -- the notices: the unread kind-9 notice of an alert is raised (coalescing, D6-7), else one is written
                            IF @AccJobs > 0
                            BEGIN
                                UPDATE n SET [Count] = n.[Count] + s.Jobs, CreatedAt = @Now
                                FROM JobPortal.Notice AS n
                                JOIN (SELECT r.AlertId, COUNT(1) AS Jobs FROM @SentRow AS r WHERE r.AccountId = @Acc GROUP BY r.AlertId) AS s ON s.AlertId = n.JobAlertId
                                WHERE n.Kind = 9 AND n.ReadAt IS NULL AND n.AccountId = @Acc;
                                SET @AccRaised = @@ROWCOUNT;

                                INSERT INTO JobPortal.Notice (AccountId, Kind, JobAlertId, [Count], CreatedAt)
                                SELECT @Acc, 9, s.AlertId, s.Jobs, @Now
                                FROM (SELECT r.AlertId, COUNT(1) AS Jobs FROM @SentRow AS r WHERE r.AccountId = @Acc GROUP BY r.AlertId) AS s
                                WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Notice AS n WHERE n.JobAlertId = s.AlertId AND n.Kind = 9 AND n.ReadAt IS NULL AND n.AccountId = @Acc);
                                SET @AccWritten = @@ROWCOUNT;
                            END

                            UPDATE a
                            SET WatermarkAt = CASE WHEN a.WatermarkAt > @NextWatermark THEN a.WatermarkAt ELSE @NextWatermark END, LastRunAt = @Now, FailCount = 0,
                                NextRunAt = DATEADD(DAY, CAST(DATEDIFF_BIG(MILLISECOND, l.OldNextRunAt, @Now) / CASE l.Frequency WHEN 1 THEN 86400000 ELSE 604800000 END + 1 AS int)
                                                         * CASE l.Frequency WHEN 1 THEN 1 ELSE 7 END, l.OldNextRunAt)
                            FROM JobPortal.JobAlert AS a WITH (FORCESEEK)
                            JOIN @Live AS l ON l.AccountId = @Acc AND l.AlertId = a.Id;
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
                        FROM JobPortal.JobAlert AS a WITH (FORCESEEK)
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
        DECLARE @AdultBorn date = DATEADD(YEAR, -18, CAST(@Now AS date));        -- born after it = under 18 now (702)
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

        -- (764) a kind-10 notice ("invited you to apply", JP7) of a person who is not listed now (JobPortal.fn_TalentAccount: a current Job Seeker, adult by the
        -- stored flag and by the live parish birth date, Open to Work) is stamped above, so it is not retried, and is not mailed; it stays in-app
        DELETE m
        FROM @Mailed AS m
        JOIN JobPortal.Notice AS n ON n.Id = m.NoticeId
        WHERE n.Kind = 10 AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_TalentAccount() AS t WHERE t.AccountId = m.AccountId);

        -- adults whose account is current only (D6-16): a minor's notices are stamped and stay in-app. (766) Adult by the stored flag and by the live parish
        -- birth date (the 702 rule, as fn_TalentAccount and the ApplicantName below: source 1 a live Parish.Member row of the user born after @AdultBorn,
        -- source 2 the parishioner with no birth date or born after it; source 3 keeps the stored flag), for every notice kind
        INSERT INTO @Recipient (AccountId, Email, FirstName)
        SELECT a.AccountId, a.Email, a.FirstName
        FROM JobPortal.fn_AccountCurrent() AS a
        JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId
        WHERE a.AccountId IN (SELECT m.AccountId FROM @Mailed AS m) AND a.IsAdult = 1
          AND NOT EXISTS (SELECT 1 FROM Parish.Member AS pm WHERE ac.SourceKind = 1 AND pm.UserId = ac.SourceId AND pm.IsDeleted = 0 AND pm.DateOfBirth > @AdultBorn)
          AND NOT EXISTS (SELECT 1 FROM Parish.Member AS pm WHERE ac.SourceKind = 2 AND pm.Id = ac.SourceId AND (pm.DateOfBirth IS NULL OR pm.DateOfBirth > @AdultBorn));

        SELECT 1 AS Result;
        SELECT r.AccountId, r.Email, r.FirstName FROM @Recipient AS r ORDER BY r.AccountId;
        -- the applicant's name only for an adult (737, D6-16): the stored flag and the live parish birth date (the 702 rule); a minor's name is never mailed
        SELECT n.AccountId, n.Id, CAST(n.Kind AS int) AS Kind, n.JobId, n.ApplicationId, n.JobAlertId, CAST(n.Status AS int) AS Status, n.[Count], n.CreatedAt,
               ISNULL(j.Title, N'') AS JobTitle, ISNULL(j.HiringName, N'') AS HiringName,
               CASE WHEN aa.IsAdult = 1
                         AND NOT EXISTS (SELECT 1 FROM Parish.Member AS pm WHERE aa.SourceKind = 1 AND pm.UserId = aa.SourceId AND pm.IsDeleted = 0 AND pm.DateOfBirth > @AdultBorn)
                         AND NOT EXISTS (SELECT 1 FROM Parish.Member AS pm WHERE aa.SourceKind = 2 AND pm.Id = aa.SourceId AND (pm.DateOfBirth IS NULL OR pm.DateOfBirth > @AdultBorn))
                    THEN ISNULL(ap.ApplicantName, N'') ELSE N'' END AS ApplicantName,
               CAST(CASE WHEN ap.AccountId = n.AccountId THEN 1 ELSE 0 END AS bit) AS IsApplicantSide, ISNULL(ja.Name, N'') AS AlertName
        FROM @Mailed AS m
        JOIN @Recipient AS r ON r.AccountId = m.AccountId
        JOIN JobPortal.Notice AS n ON n.Id = m.NoticeId
        LEFT JOIN JobPortal.Job AS j ON j.Id = n.JobId
        LEFT JOIN JobPortal.Application AS ap ON ap.Id = n.ApplicationId
        LEFT JOIN JobPortal.Account AS aa ON aa.Id = ap.AccountId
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
