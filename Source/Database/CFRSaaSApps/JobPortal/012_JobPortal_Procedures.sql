-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 012: the stored procedures of the Job Portal (all but usp_Account_Manage of 006).
-- Runs on: CFRSaaSApps. Depends on: 005, 006, 008, 009, 010, 011. Phase: JP11 steps C2, C3, C4.
-- The bodies and ActionIds of optionccom_parish.JobPortal (latest: usp_Job_Manage of 915), with the CFR places of 008 and:
--   usp_JobAudience_Manage, usp_Preference_Manage, usp_TalentSearch_Manage: places 1, 3, 4 (school added, deanery removed);
--     a School Poster's own places; ActionId 4 of usp_JobAudience_Manage (choices inside a group kind) answers -6 for every kind
--     now (role groups have no choices); the ActionIds keep their numbers.
--   usp_JobSearch_Manage, usp_AlertRun_Manage: hiring kind 3 (school) instead of 4 (institution); groups and minors from CFR.
--   usp_JobForYou_Manage: place match 2 is the own school (it was the own deanery).
--   Not re-created: usp_Account_PasswordSignIn, usp_Authentication_SignIn, usp_PasswordReset_Manage (no password sign-in).
-- CREATE OR ALTER.
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.Account', N'U') IS NULL OR OBJECT_ID(N'JobPortal.JobCategory', N'U') IS NULL
    THROW 50001, N'Run scripts 001 to 008 first.', 1;
GO

-- the skills (by id, already checked by usp_Job_Manage), languages and requirements of a job, replaced inside the caller's transaction; no skill name is inserted
CREATE OR ALTER PROCEDURE JobPortal.usp_Job_SaveLists
    @Id           int,
    @SkillIds     nvarchar(max) = NULL,
    @Languages    nvarchar(max) = NULL,
    @Requirements nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM JobPortal.JobSkill WHERE JobId = @Id;
    INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
    SELECT @Id, k.Id, CAST(MIN(x.Position) AS tinyint)
    FROM (SELECT TRY_CONVERT(int, j.value) AS SkillId, CAST(j.[key] AS int) + 1 AS Position FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j WHERE j.type = 2) AS x
    JOIN JobPortal.Skill AS k ON k.Id = x.SkillId
    GROUP BY k.Id;

    DELETE FROM JobPortal.JobLanguage WHERE JobId = @Id;
    INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name)
    SELECT @Id, CAST(ROW_NUMBER() OVER (ORDER BY x.Position) AS tinyint), x.Name
    FROM (SELECT LEFT(TRIM(j.value), 50) AS Name, CAST(j.[key] AS int) AS Position FROM OPENJSON(ISNULL(@Languages, N'[]')) AS j) AS x
    WHERE x.Name <> N'';

    DELETE FROM JobPortal.JobRequirement WHERE JobId = @Id;
    INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text)
    SELECT @Id, CAST(ROW_NUMBER() OVER (ORDER BY x.Position) AS tinyint), x.Text
    FROM (SELECT LEFT(TRIM(j.value), 300) AS Text, CAST(j.[key] AS int) AS Position FROM OPENJSON(ISNULL(@Requirements, N'[]')) AS j) AS x
    WHERE x.Text <> N'';
END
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
                                     WHEN 2 THEN (SELECT p.DioceseId FROM JobPortal.PlaceParish AS p WHERE p.Id = j.HiringId)
                                     WHEN 3 THEN (SELECT sc.DioceseId FROM JobPortal.PlaceSchool AS sc WHERE sc.Id = j.HiringId) END,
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
                -- diocese, parish or school (JP11), or, for a job open to movers, a place that overlaps one of the account's Places I Would Work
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
                      CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), a.DioceseId), (CAST(3 AS tinyint), a.ParishId), (CAST(4 AS tinyint), a.OrganizationId)) AS p (PlaceKind, PlaceId)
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
                    -- JP11: role groups only, the rule of fn_AccountGroup written for the batch: every live CFR row of the person at the account's place
                    INSERT INTO @AccountGroup (AccountId, GroupKind, GroupId)
                    SELECT DISTINCT x.AccountId, x.GroupKind, x.GroupId
                    FROM (SELECT b.AccountId, r.GroupKindId AS GroupKind, 0 AS GroupId
                          FROM @Account AS b
                          JOIN JobPortal.Account AS a ON a.Id = b.AccountId AND a.IsActive = 1
                          JOIN auth.UserProduct AS up ON up.CFRUserId = a.CFRUserId AND up.IsDeleted = 0 AND up.IsActive = 1 AND up.IsLoginDisabled = 0
                                                     AND up.OrgEntityType = CASE a.UnitKind WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE 1 END AND up.OrgId = a.UnitId
                          JOIN JobPortal.AudienceGroupRole AS r ON r.ProductId = up.ProductId AND r.RoleId = up.RoleId
                          JOIN JobPortal.AudienceGroupKind AS k ON k.Id = r.GroupKindId AND k.IsActive = 1) AS x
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

                    -- (779) and no group row added since @NewGroup was read: a job whose groups changed in the gap is left for the next run
                    INSERT INTO @Open (JobId)
                    SELECT n.JobId FROM @New AS n
                    JOIN JobPortal.Job AS j ON j.Id = n.JobId
                    WHERE j.Status = 2 AND j.IsDeleted = 0 AND j.ClosingDate >= @Today AND j.PublishAt <= @Now
                      AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = n.JobId
                                      AND NOT EXISTS (SELECT 1 FROM @NewGroup AS ng WHERE ng.JobId = g.JobId AND ng.GroupKind = g.GroupKind AND ng.GroupId = g.GroupId));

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
                              AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = j.Id        -- (779) no group added in the gap
                                              AND NOT EXISTS (SELECT 1 FROM @NewGroup AS ng WHERE ng.JobId = g.JobId AND ng.GroupKind = g.GroupKind AND ng.GroupId = g.GroupId))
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

        -- adults whose account is current only (D6-16): a minor's notices are stamped and stay in-app. (766) Adult by the stored flag and by the live CFR
        -- birth date (JP11: auth.User.DateOfBirth, as fn_TalentAccount and the ApplicantName below), for every notice kind
        INSERT INTO @Recipient (AccountId, Email, FirstName)
        SELECT a.AccountId, a.Email, a.FirstName
        FROM JobPortal.fn_AccountCurrent() AS a
        JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId
        WHERE a.AccountId IN (SELECT m.AccountId FROM @Mailed AS m) AND a.IsAdult = 1
          AND NOT EXISTS (SELECT 1 FROM auth.[User] AS u WHERE u.CFRUserId = ac.CFRUserId AND u.DateOfBirth > @AdultBorn);

        SELECT 1 AS Result;
        SELECT r.AccountId, r.Email, r.FirstName FROM @Recipient AS r ORDER BY r.AccountId;
        -- the applicant's name only for an adult (737, D6-16): the stored flag and the live CFR birth date (JP11); a minor's name is never mailed
        SELECT n.AccountId, n.Id, CAST(n.Kind AS int) AS Kind, n.JobId, n.ApplicationId, n.JobAlertId, CAST(n.Status AS int) AS Status, n.[Count], n.CreatedAt,
               ISNULL(j.Title, N'') AS JobTitle, ISNULL(j.HiringName, N'') AS HiringName,
               CASE WHEN aa.IsAdult = 1
                         AND NOT EXISTS (SELECT 1 FROM auth.[User] AS u WHERE u.CFRUserId = aa.CFRUserId AND u.DateOfBirth > @AdultBorn)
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

CREATE OR ALTER PROCEDURE JobPortal.usp_Applicant_Manage
    @ActionId       int,
    @AccountId      int,
    @Id             int            = NULL,
    @JobId          int            = NULL,
    @FileId         int            = NULL,
    @Status         tinyint        = NULL,
    @ExpectedStatus tinyint        = NULL,
    @Note           nvarchar(max)  = NULL,
    @NotQualified   bit            = NULL,
    @NotViewed      bit            = NULL,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @NoteMaxLength  int            = 1000,
    @NotesMax       int            = 200
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @Found int, @FoundJob int, @OldStatus tinyint, @SeekerId int, @Refusal int, @NewId int, @HistoryId int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            -- a control character other than tab (9), LF (10) and CR (13); matched under a binary collation
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%',
            @Like nvarchar(320), @FoundFile int;
    DECLARE @Page TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, Id int NOT NULL);
    DECLARE @Match TABLE (Id int NOT NULL PRIMARY KEY, Status tinyint NOT NULL, AppliedAt datetime2(3) NOT NULL, ApplicantName nvarchar(201) NULL);

    SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @UnitKind IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        SET @Note = NULLIF(TRIM(@Ws FROM @Note), N'');
        IF (@ActionId = 1 AND @Note IS NULL) OR LEN(@Note) > @NoteMaxLength OR @Note COLLATE Latin1_General_BIN2 LIKE @Ctrl
           OR (@ActionId = 2 AND (@Status IS NULL OR @Status NOT BETWEEN 2 AND 4 OR @ExpectedStatus IS NULL))
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = a.Id, @FoundJob = a.JobId, @OldStatus = a.Status, @SeekerId = a.AccountId
            FROM JobPortal.Application AS a WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE a.Id = @Id AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @ActionId = 2 AND @OldStatus <> @ExpectedStatus THEN -4
                     WHEN @ActionId = 2 AND @OldStatus = 5 THEN -6
                     WHEN @ActionId = 2 AND NOT ((@OldStatus = 1 AND @Status IN (2, 4)) OR (@OldStatus = 2 AND @Status IN (3, 4)) OR (@OldStatus IN (3, 4) AND @Status = 2)) THEN -5
                     WHEN @Note IS NOT NULL AND (SELECT COUNT(1) FROM JobPortal.ApplicationNote AS n WHERE n.ApplicationId = @Found) >= @NotesMax THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @ActionId = 2
            BEGIN
                UPDATE JobPortal.Application SET Status = @Status, StatusChangedAt = @Now WHERE Id = @Found;
                INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy) VALUES (@Found, @Status, @Now, @AccountId);
                SET @HistoryId = SCOPE_IDENTITY();

                IF @Status IN (3, 4)        -- Selected or Not Selected: the waiting and the coming interviews are cancelled (the status notice covers it)
                    UPDATE JobPortal.Interview
                    SET Status = 4, CancelledBy = @AccountId, CancelledAt = @Now
                    WHERE ApplicationId = @Found AND (Status = 1 OR (Status = 2 AND StartsAt > @Now));

                -- (725) the seeker's status notice is coalesced per application while unread (IX_Notice_AccountId_Unread)
                UPDATE JobPortal.Notice SET Status = @Status, [Count] = [Count] + 1, CreatedAt = @Now
                WHERE AccountId = @SeekerId AND Kind = 3 AND ApplicationId = @Found AND ReadAt IS NULL;
                IF @@ROWCOUNT = 0
                    INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, Status, [Count], CreatedAt)
                    VALUES (@SeekerId, 3, @FoundJob, @Found, @Status, 1, @Now);
            END

            IF @Note IS NOT NULL
            BEGIN
                INSERT INTO JobPortal.ApplicationNote (ApplicationId, HistoryId, Note, CreatedBy, CreatedAt) VALUES (@Found, @HistoryId, @Note, @AccountId, @Now);
                SET @NewId = SCOPE_IDENTITY();
            END
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 1 THEN @NewId ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 3        -- the counts of a job of the unit
    BEGIN
        SELECT j.Id AS JobId, j.Title AS JobTitle,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS int) AS State,
               CAST(j.Openings AS int) AS Openings
        FROM JobPortal.Job AS j
        WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;
        SET @FoundJob = CASE WHEN @@ROWCOUNT = 1 THEN @JobId END;

        SELECT s.Status, COUNT(a.Id) AS [Count]
        FROM (VALUES (1), (2), (3), (4), (5)) AS s (Status)
        LEFT JOIN JobPortal.Application AS a ON a.JobId = @FoundJob AND a.Status = s.Status
        WHERE @FoundJob IS NOT NULL
        GROUP BY s.Status
        ORDER BY s.Status;
    END
    ELSE IF @ActionId = 4        -- one applicant of the unit
    BEGIN
        SELECT @Found = a.Id, @OldStatus = a.Status
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.Id = @Id AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

        IF @OldStatus <> 5
            UPDATE JobPortal.Application SET FirstViewedAt = @Now WHERE Id = @Found AND FirstViewedAt IS NULL;

        SELECT a.Id AS ApplicationId, a.JobId, j.Title AS JobTitle, CAST(a.Status AS int) AS Status, CAST(CASE WHEN a.Status = 5 THEN 0 ELSE a.IsNotQualified END AS bit) AS IsNotQualified,
               CAST(CASE WHEN ac.IsAdult = 1 THEN 0 ELSE 1 END AS bit) AS IsUnderAge, a.AppliedAt, a.FirstViewedAt, a.ApplicantName,
               CASE WHEN a.Status = 5 THEN a.StatusChangedAt END AS WithdrawnAt,
               CASE WHEN a.Status = 5 THEN NULL ELSE a.ProfileSnapshot END AS ProfileSnapshot,
               CASE WHEN a.Status = 5 THEN NULL ELSE a.CoverLetter END AS CoverLetter,
               CAST(CASE WHEN a.Status = 2 AND NOT EXISTS (SELECT 1 FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.Status = 1) THEN 1 ELSE 0 END AS bit) AS CanProposeInterview,
               (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = a.Id AND m.SenderSide = 2 AND m.ReadAt IS NULL) AS UnreadMessages
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId
        WHERE a.Id = @Found;

        SELECT f.Id AS FileId, f.DisplayName, f.FileType, f.SizeBytes
        FROM JobPortal.ApplicationFile AS f
        WHERE f.ApplicationId = @Found AND f.Kind = 1 AND @OldStatus <> 5;

        SELECT q.Id AS QuestionId, q.Text AS QuestionText, CAST(q.Kind AS int) AS Kind,
               COALESCE(aa.TextValue, FORMAT(aa.NumberValue, 'G29', 'en-US'), CONVERT(nvarchar(10), aa.DateValue, 23)) AS Value,
               f.Id AS FileId, f.DisplayName AS FileDisplayName
        FROM JobPortal.ApplicationAnswer AS aa
        JOIN JobPortal.JobQuestion AS q ON q.Id = aa.QuestionId
        LEFT JOIN JobPortal.ApplicationFile AS f ON f.ApplicationId = aa.ApplicationId AND f.QuestionId = aa.QuestionId
        WHERE aa.ApplicationId = @Found AND @OldStatus <> 5
        ORDER BY q.SortOrder, q.Id;

        SELECT ao.QuestionId, o.Text, o.IsScreenOut
        FROM JobPortal.ApplicationAnswerOption AS ao
        JOIN JobPortal.JobQuestionOption AS o ON o.Id = ao.OptionId
        WHERE ao.ApplicationId = @Found AND @OldStatus <> 5
        ORDER BY ao.QuestionId, o.SortOrder, o.Id;

        SELECT CAST(h.Status AS int) AS Status, h.ChangedAt AS At, CONCAT_WS(N' ', ac.FirstName, ac.LastName) AS ByName, n.Note
        FROM JobPortal.ApplicationHistory AS h
        JOIN JobPortal.Account AS ac ON ac.Id = h.ChangedBy
        LEFT JOIN JobPortal.ApplicationNote AS n ON n.HistoryId = h.Id
        WHERE h.ApplicationId = @Found
        ORDER BY h.ChangedAt, h.Id;

        SELECT n.Id, n.Note, CONCAT_WS(N' ', ac.FirstName, ac.LastName) AS ByName, n.CreatedAt AS At
        FROM JobPortal.ApplicationNote AS n
        JOIN JobPortal.Account AS ac ON ac.Id = n.CreatedBy
        WHERE n.ApplicationId = @Found
        ORDER BY n.CreatedAt DESC, n.Id DESC;

        SELECT i.Id, CAST(i.Status AS int) AS Status, i.StartsAt, i.TimeZoneId, CAST(i.DurationMinutes AS int) AS DurationMinutes, CAST(i.Mode AS int) AS Mode,
               i.Location, i.MeetingLink, i.Note, i.AnswerNote, i.CancelNote, i.ProposedAt, CONCAT_WS(N' ', ac.FirstName, ac.LastName) AS ProposedByName,
               CAST(CASE WHEN i.Status IN (1, 2) AND i.StartsAt > @Now THEN 1 ELSE 0 END AS bit) AS CanCancel
        FROM JobPortal.Interview AS i
        JOIN JobPortal.Account AS ac ON ac.Id = i.ProposedBy
        WHERE i.ApplicationId = @Found AND @OldStatus <> 5        -- (725) no interviews of a withdrawn application (D5-15)
        ORDER BY i.ProposedAt, i.Id;
    END
    ELSE IF @ActionId = 5        -- the applicants of a job: Result, one page, the total
    BEGIN
        SELECT @FoundJob = j.Id FROM JobPortal.Job AS j WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;
        SELECT CASE WHEN @UnitKind IS NULL THEN -2 WHEN @FoundJob IS NULL THEN -1 ELSE 1 END AS Result;

        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        -- (724) the search is upper-cased and compared under a binary collation (case-insensitive and accent-sensitive, as the database collation, about 3.5
        -- times faster for a contained match); the matches are read once and the page and the total come from them
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;
        SET @NotViewed = ISNULL(@NotViewed, 0);

        IF @Like IS NOT NULL
        BEGIN
            INSERT INTO @Match (Id, Status, AppliedAt, ApplicantName)
            SELECT a.Id, a.Status, a.AppliedAt, a.ApplicantName FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL) AND UPPER(a.ApplicantName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2;

            INSERT INTO @Page (Id)
            SELECT m.Id FROM @Match AS m
            ORDER BY CASE WHEN @SortBy = N'3' THEN m.ApplicantName END, CASE WHEN @SortBy = N'4' THEN m.Status END,
                     CASE WHEN @SortBy = N'2' THEN m.AppliedAt END, CASE WHEN @SortBy = N'2' THEN m.Id END,
                     m.AppliedAt DESC, m.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END
        ELSE IF @SortBy = N'3'        -- IX_Application_JobId_ApplicantName (JobId, ApplicantName, Id DESC), read in order
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
            ORDER BY a.ApplicantName, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @SortBy = N'4'        -- IX_Application_JobId_Status (JobId, Status, AppliedAt DESC, Id DESC), read in order
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
            ORDER BY a.Status, a.AppliedAt DESC, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @SortBy = N'2'        -- oldest first: the tie-breaker is Id ascending here, so IX_Application_JobId_AppliedAt is read forward with no sort
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
            ORDER BY a.AppliedAt, a.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE        -- '1' and any other value: applied newest first (IX_Application_JobId_AppliedAt read backward)
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
            ORDER BY a.AppliedAt DESC, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT a.Id AS ApplicationId, a.ApplicantName, CASE WHEN a.Status = 5 THEN NULL ELSE JSON_VALUE(a.ProfileSnapshot, N'$.Headline') END AS Headline,
               CAST(a.Status AS int) AS Status, CAST(CASE WHEN a.Status = 5 THEN 0 ELSE a.IsNotQualified END AS bit) AS IsNotQualified,
               CAST(CASE WHEN a.Status = 5 OR ac.IsAdult = 1 THEN 0 ELSE 1 END AS bit) AS IsUnderAge, a.AppliedAt,
               CAST(CASE WHEN a.FirstViewedAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsViewed,
               CASE WHEN a.Status = 5 THEN 0 ELSE um.N END AS UnreadMessages,
               CASE WHEN a.Status = 5 THEN NULL ELSE ni.StartsAt END AS NextInterviewAt,
               CASE WHEN a.Status = 5 THEN a.StatusChangedAt END AS WithdrawnAt
        FROM @Page AS p
        JOIN JobPortal.Application AS a ON a.Id = p.Id
        JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = a.Id AND m.SenderSide = 2 AND m.ReadAt IS NULL) AS um
        OUTER APPLY (SELECT MIN(i.StartsAt) AS StartsAt FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.Status IN (1, 2) AND i.StartsAt > @Now) AS ni
        ORDER BY p.RowNo;

        IF @Like IS NOT NULL
            SELECT COUNT(1) AS TotalCount FROM @Match;
        ELSE
            SELECT COUNT(1) AS TotalCount
            FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL);
    END
    ELSE IF @ActionId = 6        -- one stored file of an applicant of the unit
    BEGIN
        SELECT @Found = a.Id, @OldStatus = a.Status
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.Id = @Id AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

        -- the file row of that application only, never for a withdrawn application
        -- (724) a variable of its own: SELECT @FileId = ... kept the requested id when no row matched (719 served another application's file)
        SELECT @FoundFile = f.Id FROM JobPortal.ApplicationFile AS f WHERE f.Id = @FileId AND f.ApplicationId = @Found AND @OldStatus <> 5;
        IF @FoundFile IS NOT NULL
            UPDATE JobPortal.Application SET FirstViewedAt = @Now WHERE Id = @Found AND FirstViewedAt IS NULL;
        SELECT f.Id AS FileId, f.FileName, f.DisplayName, f.FileType, CAST(f.Kind AS int) AS Kind FROM JobPortal.ApplicationFile AS f WHERE f.Id = @FoundFile;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Applicant_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_ApplicationMessage_Manage
    @ActionId          int,
    @AccountId         int,
    @Id                int           = NULL,
    @Body              nvarchar(max) = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 20,
    @BodyMaxLength     int           = 2000,
    @PerApplicationMax int           = 10,
    @PerAccountMax     int           = 100,
    @WindowMinutes     int           = 60,
    @UnansweredMax     int           = 3
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @UnitKind tinyint, @UnitId int, @Side tinyint, @Found int, @FoundJob int, @OldStatus tinyint, @Owner int, @OwnerKind tinyint, @OwnerId int,
            @Refusal int, @NewId int, @Locked int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%';
    DECLARE @Recipient TABLE (AccountId int NOT NULL PRIMARY KEY);
    DECLARE @NewIds TABLE (Id int NOT NULL PRIMARY KEY);

    SELECT @SeekerId = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
    IF @SeekerId IS NULL
        SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    SET @Side = CASE WHEN @SeekerId IS NOT NULL THEN 2 WHEN @UnitKind IS NOT NULL THEN 1 END;

    IF @ActionId = 1        -- send
    BEGIN
        IF @Side IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        SET @Body = NULLIF(TRIM(@Ws FROM @Body), N'');
        IF @Body IS NULL OR LEN(@Body) > @BodyMaxLength OR @Body COLLATE Latin1_General_BIN2 LIKE @Ctrl
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            -- (726) one send of an account at a time, so the per-account count below cannot be passed by two sends at once; the account row first, then the
            -- application row (the same order in every call)
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @AccountId;
            SELECT @Found = a.Id, @FoundJob = a.JobId, @OldStatus = a.Status, @Owner = a.AccountId, @OwnerKind = j.OwnerKind, @OwnerId = j.OwnerId
            FROM JobPortal.Application AS a WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE a.Id = @Id
              AND ((@Side = 2 AND a.AccountId = @SeekerId) OR (@Side = 1 AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0));

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @OldStatus = 5 THEN -6
                     WHEN (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m
                           WHERE m.ApplicationId = @Found AND m.SentAt > DATEADD(MINUTE, -@WindowMinutes, @Now) AND m.SenderAccountId = @AccountId) >= @PerApplicationMax THEN -9
                     WHEN (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m
                           WHERE m.SenderAccountId = @AccountId AND m.SentAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @PerAccountMax THEN -9
                     WHEN @Side = 2 AND (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m
                                         WHERE m.ApplicationId = @Found AND m.SenderSide = 2
                                           AND m.Id > ISNULL((SELECT MAX(e.Id) FROM JobPortal.ApplicationMessage AS e WHERE e.ApplicationId = @Found AND e.SenderSide = 1), 0)) >= @UnansweredMax THEN -10
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.ApplicationMessage (ApplicationId, SenderSide, SenderAccountId, Body, SentAt) VALUES (@Found, @Side, @AccountId, @Body, @Now);
            SET @NewId = SCOPE_IDENTITY();

            IF @Side = 1
                INSERT INTO @Recipient (AccountId) VALUES (@Owner);
            ELSE
                INSERT INTO @Recipient (AccountId) SELECT DISTINCT p.AccountId FROM JobPortal.fn_UnitPosterAccount(@OwnerKind, @OwnerId) AS p;

            UPDATE n SET [Count] = n.[Count] + 1, CreatedAt = @Now
            FROM JobPortal.Notice AS n
            JOIN @Recipient AS r ON r.AccountId = n.AccountId
            WHERE n.Kind = 4 AND n.ApplicationId = @Found AND n.ReadAt IS NULL;

            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, [Count], CreatedAt)
            SELECT r.AccountId, 4, @FoundJob, @Found, 1, @Now
            FROM @Recipient AS r
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Notice AS n WHERE n.AccountId = r.AccountId AND n.Kind = 4 AND n.ApplicationId = @Found AND n.ReadAt IS NULL);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- one page of the thread: Result, the page, the total
    BEGIN
        SELECT @Found = a.Id, @FoundJob = a.JobId
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.Id = @Id
          AND ((@Side = 2 AND a.AccountId = @SeekerId) OR (@Side = 1 AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0));
        SELECT CASE WHEN @Side IS NULL THEN -2 WHEN @Found IS NULL THEN -1 ELSE 1 END AS Result;

        IF @Found IS NOT NULL
        BEGIN
            -- (726) the messages this open marks read are the reader's new ones (unread before the mark)
            UPDATE JobPortal.ApplicationMessage SET ReadAt = @Now
            OUTPUT inserted.Id INTO @NewIds (Id)
            WHERE ApplicationId = @Found AND SenderSide <> @Side AND ReadAt IS NULL;
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @AccountId AND Kind = 4 AND ApplicationId = @Found AND ReadAt IS NULL;
        END

        SELECT m.Id, CAST(m.SenderSide AS int) AS Side,
               CASE WHEN m.SenderSide = 1 AND @Side = 2 THEN j.HiringName
                    WHEN m.SenderSide = 2 AND @Side = 1 THEN a.ApplicantName
                    ELSE CONCAT_WS(N' ', s.FirstName, s.LastName) END AS SenderName,
               m.Body, m.SentAt, CAST(CASE WHEN m.ReadAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead,
               CAST(CASE WHEN nw.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsNew
        FROM JobPortal.ApplicationMessage AS m
        LEFT JOIN @NewIds AS nw ON nw.Id = m.Id
        JOIN JobPortal.Application AS a ON a.Id = m.ApplicationId
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        JOIN JobPortal.Account AS s ON s.Id = m.SenderAccountId
        WHERE m.ApplicationId = @Found
        ORDER BY m.SentAt DESC, m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = @Found;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_ApplicationMessage_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Application_Manage
    @ActionId    int,
    @AccountId   int,
    @Id          int           = NULL,
    @JobId       int           = NULL,
    @CoverLetter nvarchar(max) = NULL,
    @Answers     nvarchar(max) = NULL,
    @Files       nvarchar(max) = NULL,
    @Status      tinyint       = NULL,
    @PageNumber  int           = 1,
    @PageSize    int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Bad bit = 0, @Refusal int, @Found int, @Method tinyint, @ResumeMode tinyint, @CoverLetterMode tinyint, @LockedHere int = 0,
            @NewId int, @OldStatus tinyint, @Snapshot nvarchar(max), @ResumeRecorded bit = 0, @JobOk bit = 0, @OwnerKind tinyint, @OwnerId int, @FoundJob int,
            @AnswersMaxLength int = 600000,      -- characters of @Answers: 20 answers of 4,000 characters even escaped as \uXXXX fit; refused before ISJSON or OPENJSON
            @FilesMaxLength int = 20000,         -- characters of @Files: 21 file rows fit many times over
            @CoverLetterMax int = 4000,          -- API ApplicationLimits.CoverLetterMaxLength
            @ShortTextMax int = 300,             -- API ApplicationLimits.ShortTextMaxLength
            @LongTextMax int = 4000,             -- API ApplicationLimits.LongTextMaxLength
            @LinkMax int = 500,                  -- API ApplicationLimits.LinkMaxLength
            @OptionsMax int = 20,                -- options of one answer (FormLimits.OptionsMax)
            @AnswersMax int = 20,                -- answers of one application (FormLimits.QuestionsMax)
            @MaxBytes int = 5242880,             -- API ResumeLimits.MaxBytes (5 MB): every stored file
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(10) = N'%[' + NCHAR(0) + N'-' + NCHAR(31) + N']%',        -- any character below NCHAR(32) (NUL, tab, LF, CR ...); matched under a binary collation
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @A TABLE (Position int NOT NULL PRIMARY KEY, QuestionText nvarchar(max) NULL, QuestionId int NULL, Value nvarchar(max) NULL, OptionIds nvarchar(max) NULL, Kind tinyint NULL, IsBlank bit NOT NULL DEFAULT (0));
    DECLARE @AO TABLE (Position int NOT NULL, OptionPosition int NOT NULL, OptionId int NULL, PRIMARY KEY (Position, OptionPosition));
    DECLARE @F TABLE (Position int NOT NULL PRIMARY KEY, Kind int NULL, QuestionId int NULL, FileName nvarchar(max) NULL, DisplayName nvarchar(max) NULL, FileType nvarchar(max) NULL, SizeBytes int NULL);
    DECLARE @Q TABLE (Id int NOT NULL PRIMARY KEY, Kind tinyint NOT NULL, IsRequired bit NOT NULL);
    DECLARE @QO TABLE (Id int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, IsScreenOut bit NOT NULL);
    DECLARE @Recipient TABLE (AccountId int NOT NULL PRIMARY KEY);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result, CAST(0 AS bit) AS ResumeRecorded;
        RETURN;
    END

    IF @ActionId = 1        -- apply
    BEGIN
        -- the shapes: lengths first, each in its own IF, before ISJSON or OPENJSON read the text
        SET @CoverLetter = NULLIF(TRIM(@Ws FROM @CoverLetter), N'');
        IF LEN(@CoverLetter) > @CoverLetterMax OR DATALENGTH(@Answers) / 2 > @AnswersMaxLength OR DATALENGTH(@Files) / 2 > @FilesMaxLength
            SET @Bad = 1;
        ELSE IF (@Answers IS NOT NULL AND (ISJSON(@Answers) = 0 OR LEFT(LTRIM(@Answers), 1) <> N'['))
             OR (@Files IS NOT NULL AND (ISJSON(@Files) = 0 OR LEFT(LTRIM(@Files), 1) <> N'['))
            SET @Bad = 1;
        ELSE IF EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@Answers, N'[]')) WHERE type <> 5) OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@Files, N'[]')) WHERE type <> 5)
            SET @Bad = 1;        -- every entry must be an object
        ELSE
        BEGIN
            INSERT INTO @A (Position, QuestionText, Value, OptionIds)
            SELECT CAST(j.[key] AS int), x.QuestionId, NULLIF(TRIM(@Ws FROM x.Value), N''), x.OptionIds
            FROM OPENJSON(ISNULL(@Answers, N'[]')) AS j
            CROSS APPLY OPENJSON(j.value) WITH (QuestionId nvarchar(max) '$.QuestionId', Value nvarchar(max) '$.Value', OptionIds nvarchar(max) '$.OptionIds' AS JSON) AS x;
            UPDATE @A SET QuestionId = TRY_CONVERT(int, QuestionText);

            IF EXISTS (SELECT 1 FROM @A WHERE OptionIds IS NOT NULL AND LEFT(LTRIM(OptionIds), 1) <> N'[')
                SET @Bad = 1;
            ELSE
                INSERT INTO @AO (Position, OptionPosition, OptionId)
                SELECT a.Position, CAST(o.[key] AS int), CASE WHEN o.type = 2 THEN TRY_CONVERT(int, o.value) END
                FROM @A AS a
                CROSS APPLY OPENJSON(ISNULL(a.OptionIds, N'[]')) AS o;

            INSERT INTO @F (Position, Kind, QuestionId, FileName, DisplayName, FileType, SizeBytes)
            SELECT CAST(j.[key] AS int), TRY_CONVERT(int, x.Kind), TRY_CONVERT(int, x.QuestionId), NULLIF(TRIM(@Ws FROM x.FileName), N''),
                   NULLIF(TRIM(@Ws FROM x.DisplayName), N''), x.FileType, TRY_CONVERT(int, x.SizeBytes)
            FROM OPENJSON(ISNULL(@Files, N'[]')) AS j
            CROSS APPLY OPENJSON(j.value) WITH (Kind nvarchar(max) '$.Kind', QuestionId nvarchar(max) '$.QuestionId', FileName nvarchar(max) '$.FileName',
                                                DisplayName nvarchar(max) '$.DisplayName', FileType nvarchar(max) '$.FileType', SizeBytes nvarchar(max) '$.SizeBytes') AS x;

            IF @Bad = 0 AND (
                   (SELECT COUNT(1) FROM @A) > @AnswersMax
                OR EXISTS (SELECT 1 FROM @A WHERE QuestionId IS NULL OR QuestionId <= 0 OR LEN(Value) > @LongTextMax)
                OR EXISTS (SELECT 1 FROM @A GROUP BY QuestionId HAVING COUNT(1) > 1)
                OR EXISTS (SELECT 1 FROM @AO WHERE OptionId IS NULL OR OptionId <= 0)
                OR EXISTS (SELECT 1 FROM @AO GROUP BY Position HAVING COUNT(1) > @OptionsMax OR COUNT(DISTINCT OptionId) <> COUNT(1))
                OR EXISTS (SELECT 1 FROM @F WHERE Kind IS NULL OR Kind NOT IN (1, 2) OR (Kind = 1 AND QuestionId IS NOT NULL) OR (Kind = 2 AND (QuestionId IS NULL OR QuestionId <= 0))
                                              OR FileName IS NULL OR LEN(FileName) > 100 OR DisplayName IS NULL OR LEN(DisplayName) > 255
                                              OR ISNULL(FileType, N'') NOT IN (N'pdf', N'doc', N'docx') OR SizeBytes IS NULL OR SizeBytes NOT BETWEEN 1 AND @MaxBytes)
                OR (SELECT COUNT(1) FROM @F WHERE Kind = 1) > 1
                OR EXISTS (SELECT 1 FROM @F WHERE Kind = 2 GROUP BY QuestionId HAVING COUNT(1) > 1))
                SET @Bad = 1;
            -- an answer with no value and no option is "not answered"
            UPDATE a SET IsBlank = 1 FROM @A AS a WHERE a.Value IS NULL AND NOT EXISTS (SELECT 1 FROM @AO AS o WHERE o.Position = a.Position);
        END

        -- the profile snapshot, from the stored profile and the shown badges (before the transaction: the badge sources are read here, not under the job lock)
        SET @Snapshot =
            (SELECT c.FirstName, c.LastName, c.Email, c.DioceseName, c.ParishName, c.OrganizationName, p.Headline, p.About,
                    (SELECT e.Title, e.Organization, e.Location, CONVERT(char(10), e.StartMonth, 23) AS StartMonth, CONVERT(char(10), e.EndMonth, 23) AS EndMonth, e.Description
                     FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = c.AccountId ORDER BY e.SortOrder FOR JSON PATH) AS Experiences,
                    (SELECT ed.School, ed.Qualification, ed.Field, l.Name AS EducationLevel, CAST(ed.StartYear AS int) AS StartYear, CAST(ed.EndYear AS int) AS EndYear
                     FROM JobPortal.ProfileEducation AS ed LEFT JOIN JobPortal.EducationLevel AS l ON l.Id = ed.EducationLevelId
                     WHERE ed.AccountId = c.AccountId ORDER BY ed.SortOrder FOR JSON PATH) AS Education,
                    (SELECT ce.Name, ce.Issuer, CONVERT(char(10), ce.IssuedMonth, 23) AS IssuedMonth, CONVERT(char(10), ce.ExpiresMonth, 23) AS ExpiresMonth, ce.Link, ce.Description
                     FROM JobPortal.ProfileCertification AS ce WHERE ce.AccountId = c.AccountId ORDER BY ce.SortOrder FOR JSON PATH) AS Certifications,
                    (SELECT k.Name FROM JobPortal.ProfileSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.AccountId = c.AccountId ORDER BY s.SortOrder FOR JSON PATH) AS Skills,
                    (SELECT pl.Name, ll.Name AS Level FROM JobPortal.ProfileLanguage AS pl JOIN JobPortal.LanguageLevel AS ll ON ll.Id = pl.LevelId
                     WHERE pl.AccountId = c.AccountId ORDER BY pl.SortOrder FOR JSON PATH) AS Languages,
                    (SELECT CAST(b.Kind AS int) AS Kind, b.Label FROM JobPortal.fn_AccountBadge(c.AccountId) AS b
                     JOIN JobPortal.ProfileBadge AS pb ON pb.AccountId = c.AccountId AND pb.Kind = b.Kind AND pb.SourceId = b.SourceId AND pb.IsShown = 1
                     ORDER BY b.Kind, b.Label FOR JSON PATH) AS Badges
             FROM JobPortal.fn_AccountCurrent() AS c
             LEFT JOIN JobPortal.Profile AS p ON p.AccountId = c.AccountId
             WHERE c.AccountId = @SeekerId
             FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);

        BEGIN TRY
            BEGIN TRANSACTION;
            -- (a) the job row lock, the same lock usp_JobForm_Manage 2 takes
            SELECT @Found = Id, @Method = ApplyMethod, @ResumeMode = ResumeMode, @CoverLetterMode = CoverLetterMode, @OwnerKind = OwnerKind, @OwnerId = OwnerId
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @JobId;
            -- (b) the form is locked before its questions are read
            UPDATE JobPortal.Job SET FormLockedAt = @Now WHERE Id = @Found AND FormLockedAt IS NULL;
            SET @LockedHere = @@ROWCOUNT;

            -- (c) visible, Open, apply method 1; not applied yet
            SET @Refusal = CASE WHEN @Found IS NULL OR @Method <> 1 OR NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @Found) THEN -1
                                WHEN EXISTS (SELECT 1 FROM JobPortal.Application WHERE JobId = @Found AND AccountId = @SeekerId) THEN -6
                                WHEN @Bad = 1 THEN -3 END;

            -- (d) the question and option ids of the job, read under the lock, and the answers checked against them
            IF @Refusal IS NULL
            BEGIN
                INSERT INTO @Q (Id, Kind, IsRequired) SELECT q.Id, q.Kind, q.IsRequired FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Found;
                INSERT INTO @QO (Id, QuestionId, IsScreenOut)
                SELECT o.Id, o.QuestionId, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @Q AS q ON q.Id = o.QuestionId;
                UPDATE a SET Kind = q.Kind FROM @A AS a JOIN @Q AS q ON q.Id = a.QuestionId;

                SET @Refusal =
                    CASE WHEN EXISTS (SELECT 1 FROM @A WHERE Kind IS NULL) THEN -3                                        -- not a question of this job
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.Kind = 8 AND a.IsBlank = 0) THEN -3                   -- a File question takes a file only
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.IsBlank = 0 AND a.Kind NOT IN (3, 4, 5, 8)
                                                               AND EXISTS (SELECT 1 FROM @AO AS o WHERE o.Position = a.Position)) THEN -3        -- options on a kind without options
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.IsBlank = 0 AND a.Kind IN (3, 4, 5) AND a.Value IS NOT NULL) THEN -3       -- a text on a choice
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.IsBlank = 0 AND (
                                         (a.Kind = 1 AND (a.Value IS NULL OR LEN(a.Value) > @ShortTextMax))
                                      OR (a.Kind = 2 AND (a.Value IS NULL OR LEN(a.Value) > @LongTextMax))
                                      OR (a.Kind = 6 AND TRY_CONVERT(decimal(19, 4), a.Value) IS NULL)
                                      OR (a.Kind = 7 AND (LEN(a.Value) <> 10 OR TRY_CONVERT(date, a.Value, 23) IS NULL))
                                      OR (a.Kind = 9 AND (a.Value IS NULL OR LEN(a.Value) > @LinkMax OR a.Value NOT LIKE N'https://_%' OR a.Value LIKE N'% %'
                                                      OR a.Value COLLATE Latin1_General_BIN2 LIKE @Ctrl))
                                      OR (a.Kind IN (3, 4) AND (SELECT COUNT(1) FROM @AO AS o WHERE o.Position = a.Position) <> 1)
                                      OR (a.Kind = 5 AND (SELECT COUNT(1) FROM @AO AS o WHERE o.Position = a.Position) < 1))) THEN -3
                         -- every chosen option is an option of that same question
                         WHEN EXISTS (SELECT 1 FROM @AO AS o JOIN @A AS a ON a.Position = o.Position
                                      WHERE NOT EXISTS (SELECT 1 FROM @QO AS qo WHERE qo.Id = o.OptionId AND qo.QuestionId = a.QuestionId)) THEN -3
                         -- a file only for a File question of this job
                         WHEN EXISTS (SELECT 1 FROM @F AS f WHERE f.Kind = 2 AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id = f.QuestionId AND q.Kind = 8)) THEN -3
                         -- every required question answered
                         WHEN EXISTS (SELECT 1 FROM @Q AS q WHERE q.IsRequired = 1 AND q.Kind <> 8
                                                             AND NOT EXISTS (SELECT 1 FROM @A AS a WHERE a.QuestionId = q.Id AND a.IsBlank = 0)) THEN -3
                         WHEN EXISTS (SELECT 1 FROM @Q AS q WHERE q.IsRequired = 1 AND q.Kind = 8
                                                             AND NOT EXISTS (SELECT 1 FROM @F AS f WHERE f.Kind = 2 AND f.QuestionId = q.Id)) THEN -3
                         -- (e) the modes
                         WHEN @ResumeMode = 1 AND NOT EXISTS (SELECT 1 FROM @F WHERE Kind = 1) THEN -4
                         WHEN @CoverLetterMode = 1 AND @CoverLetter IS NULL THEN -5
                    END;
            END

            IF @Refusal IS NOT NULL
            BEGIN
                IF @LockedHere = 1
                    UPDATE JobPortal.Job SET FormLockedAt = NULL WHERE Id = @Found;        -- a refused apply leaves the form as it was
                COMMIT TRANSACTION;        -- nothing else was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result, CAST(0 AS bit) AS ResumeRecorded;
                RETURN;
            END

            -- (f) the application, its answers, options, files and the first history row
            SET @ResumeRecorded = CASE WHEN @ResumeMode <> 3 AND EXISTS (SELECT 1 FROM @F WHERE Kind = 1) THEN 1 ELSE 0 END;
            INSERT INTO JobPortal.Application (JobId, AccountId, Status, CoverLetter, IsNotQualified, ProfileSnapshot, AppliedAt, StatusChangedAt)
            VALUES (@Found, @SeekerId, 1, CASE WHEN @CoverLetterMode <> 3 THEN @CoverLetter END,
                    CASE WHEN EXISTS (SELECT 1 FROM @AO AS o JOIN @QO AS qo ON qo.Id = o.OptionId WHERE qo.IsScreenOut = 1) THEN 1 ELSE 0 END,
                    ISNULL(@Snapshot, N'{}'), @Now, @Now);
            SET @NewId = SCOPE_IDENTITY();

            INSERT INTO JobPortal.ApplicationAnswer (ApplicationId, QuestionId, TextValue, NumberValue, DateValue)
            SELECT @NewId, a.QuestionId,
                   CASE WHEN a.Kind IN (1, 2, 9) THEN a.Value END,
                   CASE WHEN a.Kind = 6 THEN TRY_CONVERT(decimal(19, 4), a.Value) END,
                   CASE WHEN a.Kind = 7 THEN TRY_CONVERT(date, a.Value, 23) END
            FROM @A AS a
            WHERE a.IsBlank = 0
            UNION ALL
            SELECT @NewId, f.QuestionId, NULL, NULL, NULL FROM @F AS f WHERE f.Kind = 2;

            INSERT INTO JobPortal.ApplicationAnswerOption (ApplicationId, QuestionId, OptionId)
            SELECT @NewId, a.QuestionId, o.OptionId FROM @AO AS o JOIN @A AS a ON a.Position = o.Position;

            INSERT INTO JobPortal.ApplicationFile (ApplicationId, Kind, QuestionId, FileName, DisplayName, FileType, SizeBytes)
            SELECT @NewId, CAST(f.Kind AS tinyint), f.QuestionId, f.FileName, f.DisplayName, f.FileType, f.SizeBytes
            FROM @F AS f
            WHERE f.Kind = 2 OR @ResumeRecorded = 1;

            INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy) VALUES (@NewId, 1, @Now, @SeekerId);

            -- (g) JP5: the kind-1 notice of every current Poster of the unit, coalesced per job while unread
            INSERT INTO @Recipient (AccountId) SELECT DISTINCT p.AccountId FROM JobPortal.fn_UnitPosterAccount(@OwnerKind, @OwnerId) AS p;
            UPDATE n SET [Count] = n.[Count] + 1, CreatedAt = @Now
            FROM JobPortal.Notice AS n
            JOIN @Recipient AS r ON r.AccountId = n.AccountId
            WHERE n.Kind = 1 AND n.JobId = @Found AND n.ReadAt IS NULL;
            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt)
            SELECT r.AccountId, 1, @Found, 1, @Now
            FROM @Recipient AS r
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Notice AS n WHERE n.AccountId = r.AccountId AND n.Kind = 1 AND n.JobId = @Found AND n.ReadAt IS NULL);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, @ResumeRecorded AS ResumeRecorded;
    END
    ELSE IF @ActionId = 2        -- withdraw while Applied or Shortlisted
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldStatus = a.Status, @FoundJob = a.JobId, @OwnerKind = j.OwnerKind, @OwnerId = j.OwnerId
            FROM JobPortal.Application AS a WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE a.Id = @Id AND a.AccountId = @SeekerId;
            SET @Refusal = CASE WHEN @OldStatus IS NULL THEN -1 WHEN @OldStatus NOT IN (1, 2) THEN -7 END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result, CAST(0 AS bit) AS ResumeRecorded;
                RETURN;
            END

            UPDATE JobPortal.Application SET Status = 5, StatusChangedAt = @Now WHERE Id = @Id;
            INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy) VALUES (@Id, 5, @Now, @SeekerId);
            -- JP5: the waiting and the coming interviews are cancelled, and every current Poster of the unit is told (kind 2)
            UPDATE JobPortal.Interview
            SET Status = 4, CancelledBy = @SeekerId, CancelledAt = @Now
            WHERE ApplicationId = @Id AND (Status = 1 OR (Status = 2 AND StartsAt > @Now));
            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, [Count], CreatedAt)
            SELECT DISTINCT p.AccountId, 2, @FoundJob, @Id, 1, @Now FROM JobPortal.fn_UnitPosterAccount(@OwnerKind, @OwnerId) AS p;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, CAST(0 AS bit) AS ResumeRecorded;
    END
    ELSE IF @ActionId = 3        -- the apply form of a visible Easy Apply job
    BEGIN
        SELECT @Found = j.Id
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE v.JobId = @JobId AND j.ApplyMethod = 1;
        SET @JobOk = CASE WHEN @Found IS NULL THEN 0 ELSE 1 END;

        SELECT j.Id AS JobId, j.Title, j.HiringName, CAST(j.ResumeMode AS int) AS ResumeMode, CAST(j.CoverLetterMode AS int) AS CoverLetterMode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.AccountId = @SeekerId) THEN 1 ELSE 0 END AS bit) AS HasApplied
        FROM JobPortal.Job AS j
        WHERE j.Id = @Found;
        SELECT q.Id, CAST(q.Kind AS int) AS Kind, q.Text, q.HelpText, q.IsRequired FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Found ORDER BY q.SortOrder, q.Id;
        SELECT o.QuestionId, o.Id, o.Text
        FROM JobPortal.JobQuestionOption AS o
        JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId
        WHERE q.JobId = @Found
        ORDER BY q.SortOrder, o.SortOrder, o.Id;
        SELECT r.Id, r.Name, r.FileType, r.SizeBytes, r.IsDefault, r.UploadedAt
        FROM JobPortal.Resume AS r
        WHERE r.AccountId = @SeekerId AND @JobOk = 1
        ORDER BY r.IsDefault DESC, r.UploadedAt DESC, r.Id DESC;
        SELECT c.Code, CAST(c.IsDone AS bit) AS IsDone
        FROM (SELECT @SeekerId AS AccountId) AS s
        CROSS APPLY (VALUES
            (1, N'headline', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.Headline IS NOT NULL) THEN 1 ELSE 0 END),
            (2, N'about', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.About IS NOT NULL) THEN 1 ELSE 0 END),
            (3, N'experience', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (4, N'education', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileEducation AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (5, N'skills', CASE WHEN (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS k WHERE k.AccountId = s.AccountId) >= 3 THEN 1 ELSE 0 END),
            (6, N'languages', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileLanguage AS l WHERE l.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (7, N'resume', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume AS r WHERE r.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (8, N'preferences', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Preference AS p WHERE p.AccountId = s.AccountId) THEN 1 ELSE 0 END)
        ) AS c (SortOrder, Code, IsDone)
        WHERE s.AccountId IS NOT NULL AND @JobOk = 1
        ORDER BY c.SortOrder;
    END
    ELSE IF @ActionId = 4        -- one application of the seeker (its own record, also after the job closed)
    BEGIN
        SELECT @Found = a.Id FROM JobPortal.Application AS a WHERE a.Id = @Id AND a.AccountId = @SeekerId;

        SELECT a.Id, a.JobId, j.Title AS JobTitle, j.HiringName, CAST(a.Status AS int) AS Status,
               CAST(CASE WHEN a.FirstViewedAt IS NULL THEN 0 ELSE 1 END AS bit) AS ViewedByEmployer, a.AppliedAt, a.CoverLetter,
               (SELECT f.DisplayName FROM JobPortal.ApplicationFile AS f WHERE f.ApplicationId = a.Id AND f.Kind = 1) AS ResumeName,
               CAST(CASE WHEN a.Status IN (1, 2) THEN 1 ELSE 0 END AS bit) AS CanWithdraw,
               (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = a.Id AND m.SenderSide = 1 AND m.ReadAt IS NULL) AS UnreadMessages,
               CAST(CASE WHEN a.Status BETWEEN 1 AND 4 THEN 1 ELSE 0 END AS bit) AS CanMessage
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.Id = @Found;
        SELECT CAST(h.Status AS int) AS Status, h.ChangedAt AS At FROM JobPortal.ApplicationHistory AS h WHERE h.ApplicationId = @Found ORDER BY h.ChangedAt, h.Id;
        SELECT q.Id AS QuestionId, q.Text AS QuestionText, CAST(q.Kind AS int) AS Kind,
               COALESCE(aa.TextValue, FORMAT(aa.NumberValue, 'G29', 'en-US'), CONVERT(nvarchar(10), aa.DateValue, 23)) AS Value,
               (SELECT f.DisplayName FROM JobPortal.ApplicationFile AS f WHERE f.ApplicationId = aa.ApplicationId AND f.QuestionId = aa.QuestionId) AS FileName
        FROM JobPortal.ApplicationAnswer AS aa
        JOIN JobPortal.JobQuestion AS q ON q.Id = aa.QuestionId
        WHERE aa.ApplicationId = @Found
        ORDER BY q.SortOrder, q.Id;
        SELECT ao.QuestionId, o.Text
        FROM JobPortal.ApplicationAnswerOption AS ao
        JOIN JobPortal.JobQuestionOption AS o ON o.Id = ao.OptionId
        WHERE ao.ApplicationId = @Found
        ORDER BY ao.QuestionId, o.SortOrder, o.Id;
        -- JP5: the interviews of the application (oldest first)
        SELECT i.Id, CAST(i.Status AS int) AS Status, i.StartsAt, i.TimeZoneId, CAST(i.DurationMinutes AS int) AS DurationMinutes, CAST(i.Mode AS int) AS Mode,
               i.Location, i.MeetingLink, i.Note, i.AnswerNote, i.CancelNote,
               CAST(CASE WHEN i.Status = 1 AND i.StartsAt > @Now THEN 1 ELSE 0 END AS bit) AS CanAnswer
        FROM JobPortal.Interview AS i
        WHERE i.ApplicationId = @Found
        ORDER BY i.ProposedAt, i.Id;
    END
    ELSE IF @ActionId = 5        -- My Applications: both kinds, one page, then the total count
    BEGIN
        SELECT x.Kind, x.ApplicationId, x.JobId, j.Title AS JobTitle, j.HiringName, x.Status, x.AppliedAt, x.ViewedByEmployer,
               ISNULL(um.N, 0) AS UnreadMessages, CAST(CASE WHEN pi.Id IS NULL THEN 0 ELSE 1 END AS bit) AS HasProposedInterview
        FROM (SELECT 1 AS Kind, a.Id AS ApplicationId, a.JobId, CAST(a.Status AS int) AS Status, a.AppliedAt,
                     CAST(CASE WHEN a.FirstViewedAt IS NULL THEN 0 ELSE 1 END AS bit) AS ViewedByEmployer
              FROM JobPortal.Application AS a
              WHERE a.AccountId = @SeekerId AND (@Status IS NULL OR a.Status = @Status)
              UNION ALL
              SELECT 2, NULL, e.JobId, NULL, e.AppliedAt, NULL
              FROM JobPortal.ExternalApply AS e
              WHERE e.AccountId = @SeekerId AND e.AppliedAt IS NOT NULL AND @Status IS NULL) AS x
        JOIN JobPortal.Job AS j ON j.Id = x.JobId
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = x.ApplicationId AND m.SenderSide = 1 AND m.ReadAt IS NULL) AS um
        OUTER APPLY (SELECT TOP (1) i.Id FROM JobPortal.Interview AS i WHERE i.ApplicationId = x.ApplicationId AND i.Status = 1 AND i.StartsAt > @Now) AS pi
        ORDER BY x.AppliedAt DESC, x.Kind, x.JobId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.AccountId = @SeekerId AND (@Status IS NULL OR a.Status = @Status))
             + (SELECT COUNT(1) FROM JobPortal.ExternalApply AS e WHERE e.AccountId = @SeekerId AND e.AppliedAt IS NOT NULL AND @Status IS NULL) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Application_Manage: unknown @ActionId.', 1;
END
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

CREATE OR ALTER PROCEDURE JobPortal.usp_Employer_Manage
    @ActionId     int,
    @AccountId    int,
    @About        nvarchar(max) = NULL,
    @Website      nvarchar(255) = NULL,
    @LogoFileName nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @Old nvarchar(100);
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId = 1        -- the employer profile of the poster's unit
    BEGIN
        SELECT u.UnitKind, u.UnitId, u.UnitName, e.About, e.Website, e.LogoFileName, e.UpdatedAt
        FROM JobPortal.fn_PosterUnit(@AccountId) AS u
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = u.UnitKind AND e.UnitId = u.UnitId;
    END
    ELSE IF @ActionId IN (2, 3)        -- 2 about and website, 3 logo
    BEGIN
        IF @UnitId IS NULL
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Old = LogoFileName FROM JobPortal.Employer WITH (UPDLOCK, HOLDLOCK) WHERE UnitKind = @UnitKind AND UnitId = @UnitId;
            IF @@ROWCOUNT = 0
                INSERT INTO JobPortal.Employer (UnitKind, UnitId, About, Website, LogoFileName, CreatedBy)
                VALUES (@UnitKind, @UnitId, CASE WHEN @ActionId = 2 THEN @About END, CASE WHEN @ActionId = 2 THEN @Website END,
                        CASE WHEN @ActionId = 3 THEN @LogoFileName END, @AccountId);
            ELSE IF @ActionId = 2
                UPDATE JobPortal.Employer SET About = @About, Website = @Website, UpdatedBy = @AccountId, UpdatedAt = SYSUTCDATETIME()
                WHERE UnitKind = @UnitKind AND UnitId = @UnitId;
            ELSE
                UPDATE JobPortal.Employer SET LogoFileName = @LogoFileName, UpdatedBy = @AccountId, UpdatedAt = SYSUTCDATETIME()
                WHERE UnitKind = @UnitKind AND UnitId = @UnitId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, CASE WHEN @ActionId = 3 THEN @Old END AS OldFileName;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Employer_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_ExternalApply_Manage
    @ActionId  int,
    @AccountId int,
    @JobId     int = NULL,
    @Applied   bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Url nvarchar(500), @Found int,
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Merged TABLE (Act nvarchar(10) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
        RETURN;
    END

    IF @ActionId = 1        -- open the employer's link: record the click, answer the link
    BEGIN
        SELECT @Found = j.Id, @Url = j.ApplyUrl
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE v.JobId = @JobId AND j.ApplyMethod = 2 AND j.ApplyUrl IS NOT NULL;

        IF @Found IS NULL
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            MERGE JobPortal.ExternalApply WITH (HOLDLOCK) AS t
            USING (SELECT @SeekerId AS AccountId, @Found AS JobId) AS s
               ON t.AccountId = s.AccountId AND t.JobId = s.JobId
            WHEN MATCHED THEN
                UPDATE SET t.LastClickAt = @Now, t.ClickCount = t.ClickCount + 1
            WHEN NOT MATCHED THEN
                INSERT (AccountId, JobId, FirstClickAt, LastClickAt, ClickCount) VALUES (s.AccountId, s.JobId, @Now, @Now, 1)
            OUTPUT $action INTO @Merged (Act);

            IF EXISTS (SELECT 1 FROM @Merged WHERE Act = N'INSERT')
                UPDATE JobPortal.Job SET ExternalClickCount = ExternalClickCount + 1 WHERE Id = @Found;        -- people, not clicks
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @Url AS Url;
    END
    ELSE IF @ActionId = 2        -- "I applied": set or clear, only after a click
    BEGIN
        UPDATE JobPortal.ExternalApply
        SET AppliedAt = CASE WHEN @Applied = 1 THEN ISNULL(AppliedAt, @Now) END
        WHERE AccountId = @SeekerId AND JobId = @JobId;

        IF @@ROWCOUNT = 0
            SELECT -9 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
        ELSE
            SELECT 1 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_ExternalApply_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_FormTemplate_Manage
    @ActionId        int,
    @AccountId       int,
    @Id              int           = NULL,
    @Name            nvarchar(100) = NULL,
    @ResumeMode      tinyint       = NULL,
    @CoverLetterMode tinyint       = NULL,
    @Questions       nvarchar(max) = NULL,
    @PageNumber      int           = 1,
    @PageSize        int           = 10,
    @Search          nvarchar(100) = NULL,
    @SortBy          varchar(50)   = NULL,
    @SortDescending  bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @TemplateId int, @Invalid bit, @Refusal int, @Now datetime2(3) = SYSUTCDATETIME(),
            @QuestionsMaxLength int = 600000;        -- characters of @Questions: far above the largest valid form (695), refused before any OPENJSON
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- 1 insert, 2 update: the name, the modes and the question set
    BEGIN
        DECLARE @Q TABLE (Position int NOT NULL PRIMARY KEY, Kind tinyint NOT NULL, Text nvarchar(300) NOT NULL, HelpText nvarchar(500) NULL, IsRequired bit NOT NULL);
        DECLARE @O TABLE (QuestionPosition int NOT NULL, Position int NOT NULL, Text nvarchar(150) NOT NULL, IsScreenOut bit NOT NULL, PRIMARY KEY (QuestionPosition, Position));
        DECLARE @NewQuestion TABLE (Position int NOT NULL PRIMARY KEY, Id int NOT NULL);

        SET @Name = TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM @Name);
        IF DATALENGTH(@Questions) / 2 > @QuestionsMaxLength OR LEN(ISNULL(@Name, N'')) = 0 OR ISNULL(@ResumeMode, 0) NOT BETWEEN 1 AND 3
           OR ISNULL(@CoverLetterMode, 0) NOT BETWEEN 1 AND 3
            SET @Invalid = 1;        -- a too long set is refused without parsing it
        ELSE
            SELECT @Invalid = Invalid FROM JobPortal.fn_FormQuestionsInvalid(@Questions);
        IF @Invalid = 0        -- a template's question ids are its own: ids sent are ignored, the set is written again
        BEGIN
            INSERT INTO @Q (Position, Kind, Text, HelpText, IsRequired)
            SELECT Position, Kind, Text, HelpText, IsRequired FROM JobPortal.fn_FormQuestion(@Questions);
            INSERT INTO @O (QuestionPosition, Position, Text, IsScreenOut)
            SELECT QuestionPosition, Position, Text, IsScreenOut FROM JobPortal.fn_FormQuestionOption(@Questions);
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            IF @ActionId = 2
                SELECT @TemplateId = Id FROM JobPortal.FormTemplate WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @Id AND UnitKind = @UnitKind AND UnitId = @UnitId AND IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @ActionId = 2 AND @TemplateId IS NULL THEN -1
                     WHEN @Invalid = 1 THEN -6
                     -- the name is unique per unit among live templates; the range lock keeps two saves of the same name from both passing
                     WHEN EXISTS (SELECT 1 FROM JobPortal.FormTemplate WITH (UPDLOCK, HOLDLOCK)
                                  WHERE UnitKind = @UnitKind AND UnitId = @UnitId AND Name = @Name AND IsDeleted = 0 AND Id <> ISNULL(@TemplateId, 0)) THEN -8
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO JobPortal.FormTemplate (UnitKind, UnitId, Name, ResumeMode, CoverLetterMode, CreatedBy)
                VALUES (@UnitKind, @UnitId, @Name, @ResumeMode, @CoverLetterMode, @AccountId);
                SET @TemplateId = SCOPE_IDENTITY();
            END
            ELSE
            BEGIN
                UPDATE JobPortal.FormTemplate
                SET Name = @Name, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @TemplateId;
                DELETE o FROM JobPortal.FormTemplateOption AS o JOIN JobPortal.FormTemplateQuestion AS q ON q.Id = o.QuestionId WHERE q.TemplateId = @TemplateId;
                DELETE FROM JobPortal.FormTemplateQuestion WHERE TemplateId = @TemplateId;
            END

            MERGE INTO JobPortal.FormTemplateQuestion AS t
            USING (SELECT Position, Kind, Text, HelpText, IsRequired FROM @Q) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (TemplateId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@TemplateId, s.Position + 1, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Position, inserted.Id INTO @NewQuestion (Position, Id);
            INSERT INTO JobPortal.FormTemplateOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT n.Id, o.Position + 1, o.Text, o.IsScreenOut FROM @O AS o JOIN @NewQuestion AS n ON n.Position = o.QuestionPosition;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 1 THEN @TemplateId ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 3        -- delete (soft)
    BEGIN
        UPDATE JobPortal.FormTemplate
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now
        WHERE Id = @Id AND UnitKind = @UnitKind AND UnitId = @UnitId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -1 END AS Result;
    END
    ELSE IF @ActionId = 4        -- one template: the template, its questions, their options
    BEGIN
        SELECT @TemplateId = Id FROM JobPortal.FormTemplate WHERE Id = @Id AND UnitKind = @UnitKind AND UnitId = @UnitId AND IsDeleted = 0;

        SELECT t.Id, t.Name, CAST(t.ResumeMode AS int) AS ResumeMode, CAST(t.CoverLetterMode AS int) AS CoverLetterMode FROM JobPortal.FormTemplate AS t WHERE t.Id = @TemplateId;
        SELECT q.Id, CAST(q.Kind AS int) AS Kind, q.Text, q.HelpText, q.IsRequired FROM JobPortal.FormTemplateQuestion AS q WHERE q.TemplateId = @TemplateId ORDER BY q.SortOrder, q.Id;
        SELECT o.QuestionId, o.Id, o.Text, o.IsScreenOut
        FROM JobPortal.FormTemplateOption AS o
        JOIN JobPortal.FormTemplateQuestion AS q ON q.Id = o.QuestionId
        WHERE q.TemplateId = @TemplateId
        ORDER BY q.SortOrder, o.SortOrder, o.Id;
    END
    ELSE IF @ActionId = 5        -- list: one page with the question counts, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        WITH Page AS
        (
            SELECT t.Id, t.Name, ISNULL(t.UpdatedAt, t.CreatedAt) AS UpdatedAt
            FROM JobPortal.FormTemplate AS t
            WHERE t.UnitKind = @UnitKind AND t.UnitId = @UnitId AND t.IsDeleted = 0
              AND (@Pattern IS NULL OR t.Name LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 0 THEN ISNULL(t.UpdatedAt, t.CreatedAt) END ASC,
                     CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 1 THEN ISNULL(t.UpdatedAt, t.CreatedAt) END DESC,
                     CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 0 THEN t.Name END ASC,
                     CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 1 THEN t.Name END DESC,
                     t.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT p.Id, p.Name, (SELECT COUNT(1) FROM JobPortal.FormTemplateQuestion AS q WHERE q.TemplateId = p.Id) AS QuestionCount, p.UpdatedAt
        FROM Page AS p
        ORDER BY CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 0 THEN p.UpdatedAt END ASC,
                 CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 1 THEN p.UpdatedAt END DESC,
                 CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 1 THEN p.Name END DESC,
                 p.Id
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.FormTemplate AS t
        WHERE t.UnitKind = @UnitKind AND t.UnitId = @UnitId AND t.IsDeleted = 0
          AND (@Pattern IS NULL OR t.Name LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_FormTemplate_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Interview_Manage
    @ActionId            int,
    @AccountId           int,
    @Id                  int           = NULL,
    @StartsAt            datetime2(0)  = NULL,
    @TimeZoneId          varchar(100)  = NULL,
    @DurationMinutes     int           = NULL,
    @Mode                tinyint       = NULL,
    @Location            nvarchar(max) = NULL,
    @MeetingLink         nvarchar(max) = NULL,
    @Note                nvarchar(max) = NULL,
    @Answer              tinyint       = NULL,
    @MinLeadMinutes      int           = 60,
    @MaxAheadDays        int           = 180,
    @DurationMin         int           = 15,
    @DurationMax         int           = 480,
    @LocationMaxLength   int           = 300,
    @LinkMaxLength       int           = 500,
    @NoteMaxLength       int           = 1000,
    @AnswerNoteMaxLength int           = 500,
    @InterviewsMax       int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @SeekerId int, @Found int, @FoundJob int, @FoundApp int, @OldStatus tinyint, @Owner int, @OwnerKind tinyint, @OwnerId int,
            @StartsOld datetime2(0), @Refusal int, @NewId int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%',
            @AnyCtrl nvarchar(10) = N'%[' + NCHAR(0) + N'-' + NCHAR(31) + N']%';

    SET @Note = NULLIF(TRIM(@Ws FROM @Note), N'');

    IF @ActionId IN (1, 3)
        SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    ELSE IF @ActionId = 2
        SELECT @SeekerId = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;

    IF (@ActionId IN (1, 3) AND @UnitKind IS NULL) OR (@ActionId = 2 AND @SeekerId IS NULL)
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- propose
    BEGIN
        SET @Location = NULLIF(TRIM(@Ws FROM @Location), N'');
        SET @MeetingLink = NULLIF(TRIM(@Ws FROM @MeetingLink), N'');
        SET @TimeZoneId = NULLIF(TRIM(@TimeZoneId), '');
        IF @Mode = 2 SET @Location = NULL ELSE SET @MeetingLink = NULL;        -- the field the mode does not use is not stored
        IF @StartsAt IS NULL OR @StartsAt < DATEADD(MINUTE, @MinLeadMinutes, @Now) OR @StartsAt > DATEADD(DAY, @MaxAheadDays, @Now)
           OR @TimeZoneId IS NULL OR LEN(@TimeZoneId) > 64 OR @DurationMinutes IS NULL OR @DurationMinutes NOT BETWEEN @DurationMin AND @DurationMax
           OR @Mode IS NULL OR @Mode NOT BETWEEN 1 AND 3
           OR (@Mode IN (1, 3) AND (@Location IS NULL OR LEN(@Location) > @LocationMaxLength OR @Location COLLATE Latin1_General_BIN2 LIKE @Ctrl))
           OR (@Mode = 2 AND (@MeetingLink IS NULL OR LEN(@MeetingLink) > @LinkMaxLength OR @MeetingLink NOT LIKE N'https://_%' OR @MeetingLink LIKE N'% %'
                              OR @MeetingLink COLLATE Latin1_General_BIN2 LIKE @AnyCtrl))
           OR LEN(@Note) > @NoteMaxLength OR @Note COLLATE Latin1_General_BIN2 LIKE @Ctrl
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = a.Id, @FoundJob = a.JobId, @OldStatus = a.Status, @Owner = a.AccountId
            FROM JobPortal.Application AS a WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE a.Id = @Id AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @OldStatus = 5 THEN -6
                     WHEN @OldStatus <> 2 THEN -5
                     WHEN EXISTS (SELECT 1 FROM JobPortal.Interview AS i WHERE i.ApplicationId = @Found AND i.Status = 1) THEN -7
                     WHEN (SELECT COUNT(1) FROM JobPortal.Interview AS i WHERE i.ApplicationId = @Found) >= @InterviewsMax THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, MeetingLink, Note, ProposedBy, ProposedAt)
            VALUES (@Found, 1, @StartsAt, @TimeZoneId, @DurationMinutes, @Mode, @Location, @MeetingLink, @Note, @AccountId, @Now);
            SET @NewId = SCOPE_IDENTITY();
            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, InterviewId, [Count], CreatedAt) VALUES (@Owner, 5, @FoundJob, @Found, @NewId, 1, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId IN (2, 3)        -- answer (seeker) / cancel (poster)
    BEGIN
        IF (@ActionId = 2 AND (@Answer IS NULL OR @Answer NOT IN (2, 3) OR (@Answer = 3 AND (@Note IS NULL OR LEN(@Note) > @AnswerNoteMaxLength))))
           OR (@ActionId = 3 AND LEN(@Note) > @NoteMaxLength)
           OR @Note COLLATE Latin1_General_BIN2 LIKE @Ctrl
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END
        IF @ActionId = 2 AND @Answer = 2 SET @Note = NULL;        -- an accept carries no note

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = i.Id, @OldStatus = i.Status, @StartsOld = i.StartsAt, @FoundApp = a.Id, @FoundJob = a.JobId, @Owner = a.AccountId,
                   @OwnerKind = j.OwnerKind, @OwnerId = j.OwnerId
            FROM JobPortal.Interview AS i WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE i.Id = @Id
              AND ((@ActionId = 2 AND a.AccountId = @SeekerId) OR (@ActionId = 3 AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0));

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @StartsOld <= @Now THEN -8
                     WHEN @ActionId = 2 AND @OldStatus <> 1 THEN -8
                     WHEN @ActionId = 3 AND @OldStatus NOT IN (1, 2) THEN -8
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @ActionId = 2
            BEGIN
                UPDATE JobPortal.Interview SET Status = @Answer, AnswerNote = @Note, AnsweredAt = @Now WHERE Id = @Found;
                INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, InterviewId, [Count], CreatedAt)
                SELECT DISTINCT p.AccountId, CASE WHEN @Answer = 2 THEN 6 ELSE 7 END, @FoundJob, @FoundApp, @Found, 1, @Now
                FROM JobPortal.fn_UnitPosterAccount(@OwnerKind, @OwnerId) AS p;
            END
            ELSE
            BEGIN
                UPDATE JobPortal.Interview SET Status = 4, CancelNote = @Note, CancelledBy = @AccountId, CancelledAt = @Now WHERE Id = @Found;
                INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, InterviewId, [Count], CreatedAt) VALUES (@Owner, 8, @FoundJob, @FoundApp, @Found, 1, @Now);
            END
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Interview_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Invitation_Manage
    @ActionId             int,
    @AccountId            int,
    @Id                   int           = NULL,
    @SeekerId             int           = NULL,
    @JobId                int           = NULL,
    @Message              nvarchar(max) = NULL,
    @BlockEmployer        bit           = NULL,
    @EmployerKind         tinyint       = NULL,
    @EmployerId           int           = NULL,
    @Status               tinyint       = NULL,
    @PendingOnly          bit           = NULL,
    @Search               nvarchar(100) = NULL,
    @SortBy               varchar(50)   = NULL,
    @PageNumber           int           = 1,
    @PageSize             int           = 20,
    @MessageMaxLength     int           = 500,      -- InvitationLimits.MessageMaxLength
    @PerPosterMax         int           = 30,       -- InvitationLimits.PerPosterMax
    @PerUnitMax           int           = 100,      -- InvitationLimits.PerUnitMax
    @RateWindowHours      int           = 24,       -- InvitationLimits.RateWindowHours
    @PerPersonUnitMax     int           = 3,        -- InvitationLimits.PerPersonUnitMax
    @PersonUnitWindowDays int           = 30,       -- InvitationLimits.PersonUnitWindowDays
    @PerPersonMax         int           = 10,       -- InvitationLimits.PerPersonMax
    @PersonWindowDays     int           = 7         -- InvitationLimits.PersonWindowDays
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @UnitName nvarchar(250), @SeekerAccount int, @Reach tinyint, @Locked int, @FoundJob int, @Found int, @Refusal int,
            @NewId int, @Lock int, @Resource nvarchar(255), @OldStatus tinyint, @Seeker int, @InvJob int, @InvKind tinyint, @InvUnit int, @InvUnitName nvarchar(250),
            @Applied bit, @Like nvarchar(320), @Listed bit, @GroupLimited bit,
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%',        -- control characters but tab, LF, CR
            -- (763) the format characters (Unicode category Cf) of the BMP but the zero width joiner U+200D: soft hyphen, Arabic number signs, the Mongolian
            -- vowel separator, zero width space and non-joiner, direction marks, embeddings and overrides, word joiner and invisible operators, isolates,
            -- deprecated format characters, the byte order mark, interlinear annotation; the same set as char.GetUnicodeCategory = Format in .NET
            @Fmt nvarchar(60) = N'%[' + NCHAR(0x00AD) + NCHAR(0x0600) + N'-' + NCHAR(0x0605) + NCHAR(0x061C) + NCHAR(0x06DD) + NCHAR(0x070F)
                                + NCHAR(0x0890) + N'-' + NCHAR(0x0891) + NCHAR(0x08E2) + NCHAR(0x180E) + NCHAR(0x200B) + N'-' + NCHAR(0x200C)
                                + NCHAR(0x200E) + N'-' + NCHAR(0x200F) + NCHAR(0x202A) + N'-' + NCHAR(0x202E) + NCHAR(0x2060) + N'-' + NCHAR(0x2064)
                                + NCHAR(0x2066) + N'-' + NCHAR(0x206F) + NCHAR(0xFEFF) + NCHAR(0xFFF9) + N'-' + NCHAR(0xFFFB) + N']%',
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(DATEADD(HOUR, -12, @Now) AS date);        -- the earliest calendar date anywhere, the "today" of fn_VisibleJob
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @Match TABLE (Id int NOT NULL PRIMARY KEY, SentAt datetime2 NOT NULL, Name nvarchar(250) NULL, Shown tinyint NOT NULL);
    DECLARE @Visible TABLE (JobId int NOT NULL PRIMARY KEY);

    IF @ActionId IN (1, 3, 4, 5)
    BEGIN
        SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId, @UnitName = ISNULL(u.UnitName, N'') FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
        IF @UnitKind IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId IN (2, 6, 7, 8)
    BEGIN
        SELECT @SeekerAccount = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
        IF @SeekerAccount IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- invite
    BEGIN
        SET @Message = NULLIF(TRIM(@Ws FROM @Message), N'');
        IF LEN(@Message) > @MessageMaxLength OR @Message COLLATE Latin1_General_BIN2 LIKE @Ctrl OR @Message COLLATE Latin1_General_BIN2 LIKE @Fmt
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            -- D7-13: the unit's lock, then the person's Account row, then the person's Preference row (the same order in every call)
            SET @Resource = CONCAT(N'JobPortal.Invite.', @UnitKind, N'.', @UnitId);
            EXEC @Lock = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @Lock < 0
                THROW 50002, N'JobPortal.usp_Invitation_Manage: the invitation lock of the unit was not granted.', 1;
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @SeekerId;
            SELECT @Locked = pr.AccountId FROM JobPortal.Preference AS pr WITH (UPDLOCK, HOLDLOCK) WHERE pr.AccountId = @SeekerId;

            SELECT @Reach = r.Reach FROM JobPortal.fn_TalentReach(@AccountId, NULL, NULL) AS r WHERE r.AccountId = @SeekerId;
            SELECT @FoundJob = j.Id FROM JobPortal.Job AS j
            WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND j.Status = 2 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today;
            -- (774, D8-11) the job is limited to groups: decided from the job alone; the rows are read under HOLDLOCK so a save of the groups waits for this
            -- invite, or this invite waits for that save (W2)
            SET @GroupLimited = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WITH (HOLDLOCK) WHERE g.JobId = @FoundJob) THEN 1 ELSE 0 END;

            SET @Refusal =
                CASE WHEN @Reach IS NULL THEN -1
                     WHEN @FoundJob IS NULL THEN -4
                     WHEN @GroupLimited = 1 THEN -15        -- (774) before the visibility of the person: no membership inference
                     WHEN NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @FoundJob) THEN -5
                     WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = @FoundJob AND a.AccountId = @SeekerId)
                       OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = @SeekerId AND x.JobId = @FoundJob AND x.AppliedAt IS NOT NULL) THEN -6
                     WHEN EXISTS (SELECT 1 FROM JobPortal.Invitation AS i WHERE i.JobId = @FoundJob AND i.SeekerAccountId = @SeekerId) THEN -7
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i WHERE i.InvitedBy = @AccountId AND i.SentAt > DATEADD(HOUR, -@RateWindowHours, @Now)) >= @PerPosterMax THEN -9
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i
                           WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND i.SentAt > DATEADD(HOUR, -@RateWindowHours, @Now)) >= @PerUnitMax THEN -9
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i
                           WHERE i.SeekerAccountId = @SeekerId AND i.SentAt > DATEADD(DAY, -@PersonUnitWindowDays, @Now) AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId) >= @PerPersonUnitMax THEN -11
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i
                           WHERE i.SeekerAccountId = @SeekerId AND i.SentAt > DATEADD(DAY, -@PersonWindowDays, @Now)) >= @PerPersonMax THEN -12
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Message, Status, SentAt)
            VALUES (@FoundJob, @SeekerId, @UnitKind, @UnitId, @UnitName, @AccountId, @Message, 1, @Now);
            SET @NewId = SCOPE_IDENTITY();
            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt) VALUES (@SeekerId, 10, @FoundJob, 1, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -7 AS Result;        -- the unique index is the backstop of the duplicate check
                RETURN;
            END;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- Not Interested, optionally with a block of the unit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            -- D7-13: the person's Account row first (an invite of the same person waits), then the Invitation row
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @SeekerAccount;
            SELECT @Found = i.Id, @OldStatus = i.Status, @InvJob = i.JobId, @InvKind = i.UnitKind, @InvUnit = i.UnitId, @InvUnitName = i.UnitName
            FROM JobPortal.Invitation AS i WITH (UPDLOCK, HOLDLOCK)
            WHERE i.Id = @Id AND i.SeekerAccountId = @SeekerAccount;
            SET @Applied = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = @InvJob AND a.AccountId = @SeekerAccount)
                                  OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = @SeekerAccount AND x.JobId = @InvJob AND x.AppliedAt IS NOT NULL)
                                THEN 1 ELSE 0 END;

            SET @Refusal = CASE WHEN @Found IS NULL OR @OldStatus = 3 THEN -1 WHEN @OldStatus <> 1 OR @Applied = 1 THEN -8 END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Invitation SET Status = 2, AnsweredAt = @Now WHERE Id = @Found;
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @SeekerAccount AND Kind = 10 AND JobId = @InvJob AND ReadAt IS NULL;
            IF @BlockEmployer = 1
               AND NOT EXISTS (SELECT 1 FROM JobPortal.InvitationBlock AS b WITH (UPDLOCK, HOLDLOCK) WHERE b.SeekerAccountId = @SeekerAccount AND b.UnitKind = @InvKind AND b.UnitId = @InvUnit)
                INSERT INTO JobPortal.InvitationBlock (SeekerAccountId, UnitKind, UnitId, UnitName, BlockedAt) VALUES (@SeekerAccount, @InvKind, @InvUnit, @InvUnitName, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- withdraw (soft delete), Pending only
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = i.Id, @OldStatus = i.Status, @InvJob = i.JobId, @Seeker = i.SeekerAccountId
            FROM JobPortal.Invitation AS i WITH (UPDLOCK, HOLDLOCK)
            WHERE i.Id = @Id AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId;
            SET @Applied = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = @InvJob AND a.AccountId = @Seeker)
                                  OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = @Seeker AND x.JobId = @InvJob AND x.AppliedAt IS NOT NULL)
                                THEN 1 ELSE 0 END;

            SET @Refusal = CASE WHEN @Found IS NULL THEN -1 WHEN @OldStatus <> 1 OR @Applied = 1 THEN -8 END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Invitation SET Status = 3, WithdrawnAt = @Now, WithdrawnBy = @AccountId WHERE Id = @Found;
            DELETE FROM JobPortal.Notice WHERE AccountId = @Seeker AND Kind = 10 AND JobId = @InvJob AND ReadAt IS NULL;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4        -- the invite form: Result, the person's name, one page of the unit's Open jobs, the total
    BEGIN
        SELECT @Reach = r.Reach FROM JobPortal.fn_TalentReach(@AccountId, NULL, NULL) AS r WHERE r.AccountId = @SeekerId;
        IF @Reach IS NULL
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        SELECT 1 AS Result;
        SELECT CAST(CONCAT_WS(N' ', a.FirstName, a.LastName) AS nvarchar(250)) AS SeekerName FROM JobPortal.Account AS a WHERE a.Id = @SeekerId;

        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

        INSERT INTO @Page (Id)
        SELECT j.Id FROM JobPortal.Job AS j
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND j.Status = 2 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today
          AND (@Like IS NULL OR UPPER(j.Title) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
        ORDER BY j.Title, j.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        -- the visible set of the person, for the page's jobs only
        -- (780) a group-limited job is left out: its Reason is 4 for every person, so the person's visibility of it is never computed
        INSERT INTO @Visible (JobId)
        SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        WHERE v.JobId IN (SELECT p.Id FROM @Page AS p WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = p.Id));

        SELECT x.JobId, x.Title, x.HiringName, x.ClosingDate, CAST(CASE WHEN x.Reason = 0 THEN 1 ELSE 0 END AS bit) AS CanInvite, x.Reason
        FROM (SELECT p.RowNo, j.Id AS JobId, j.Title, j.HiringName, j.ClosingDate,
                     CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = j.Id) THEN 4        -- (774) the same answer for every person
                          WHEN EXISTS (SELECT 1 FROM JobPortal.Invitation AS i WHERE i.JobId = j.Id AND i.SeekerAccountId = @SeekerId) THEN 1
                          WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.AccountId = @SeekerId)
                            OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = @SeekerId AND e.JobId = j.Id AND e.AppliedAt IS NOT NULL) THEN 2
                          WHEN NOT EXISTS (SELECT 1 FROM @Visible AS v WHERE v.JobId = j.Id) THEN 3
                          ELSE 0 END AS Reason
              FROM @Page AS p JOIN JobPortal.Job AS j ON j.Id = p.Id) AS x
        ORDER BY x.RowNo;

        SELECT COUNT(1) AS TotalCount FROM JobPortal.Job AS j
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND j.Status = 2 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today
          AND (@Like IS NULL OR UPPER(j.Title) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2);
    END
    ELSE IF @ActionId = 5        -- Sent Invitations: Result, the page, the total
    BEGIN
        SELECT 1 AS Result;
        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

        IF @Like IS NULL AND @Status IS NULL AND ISNULL(@SortBy, '1') <> '3'
        BEGIN
            -- IX_Invitation_Unit_SentAt read in order: no shown status is computed beyond the page
            IF @SortBy = '2'
                INSERT INTO @Page (Id)
                SELECT i.Id FROM JobPortal.Invitation AS i
                WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId)
                ORDER BY i.SentAt, i.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
            ELSE
                INSERT INTO @Page (Id)
                SELECT i.Id FROM JobPortal.Invitation AS i
                WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId)
                ORDER BY i.SentAt DESC, i.Id DESC
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END
        ELSE
        BEGIN
            -- the unit's set with the name and the shown status, filtered, then one page
            INSERT INTO @Match (Id, SentAt, Name, Shown)
            SELECT x.Id, x.SentAt, x.Name, x.Shown
            FROM (SELECT i.Id, i.SentAt, CAST(CONCAT_WS(N' ', a.FirstName, a.LastName) AS nvarchar(250)) AS Name,
                         CAST(CASE WHEN i.Status = 3 THEN 4
                                   WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
                                     OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL) THEN 2
                                   WHEN i.Status = 2 THEN 3
                                   WHEN live.AccountId IS NULL THEN 5        -- (760) the person is no longer listed (a minor now, source removed, Open to Work off)
                                   WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today THEN 1
                                   ELSE 5 END AS tinyint) AS Shown
                  FROM JobPortal.Invitation AS i
                  JOIN JobPortal.Account AS a ON a.Id = i.SeekerAccountId
                  JOIN JobPortal.Job AS j ON j.Id = i.JobId
                  LEFT JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = i.SeekerAccountId
                  WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId)) AS x
            WHERE (@Status IS NULL OR x.Shown = @Status)
              AND (@Like IS NULL OR UPPER(x.Name) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2);

            INSERT INTO @Page (Id)
            SELECT m.Id FROM @Match AS m
            ORDER BY CASE WHEN @SortBy = '3' THEN m.Name END,
                     CASE WHEN @SortBy = '2' THEN m.SentAt END, CASE WHEN @SortBy = '2' THEN m.Id END,
                     m.SentAt DESC, m.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END

        SELECT i.Id, i.JobId, j.Title AS JobTitle, i.SeekerAccountId AS SeekerId, CAST(CONCAT_WS(N' ', a.FirstName, a.LastName) AS nvarchar(250)) AS SeekerName,
               i.SentAt, CAST(CONCAT_WS(N' ', b.FirstName, b.LastName) AS nvarchar(250)) AS SentByName, CAST(s.Shown AS int) AS Status, i.AnsweredAt,
               CAST(CASE WHEN s.Shown IN (1, 5) THEN 1 ELSE 0 END AS bit) AS CanWithdraw
        FROM @Page AS p
        JOIN JobPortal.Invitation AS i ON i.Id = p.Id
        JOIN JobPortal.Job AS j ON j.Id = i.JobId
        JOIN JobPortal.Account AS a ON a.Id = i.SeekerAccountId
        JOIN JobPortal.Account AS b ON b.Id = i.InvitedBy
        CROSS APPLY (SELECT CASE WHEN i.Status = 3 THEN 4
                                 WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
                                   OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL) THEN 2
                                 WHEN i.Status = 2 THEN 3
                                 WHEN NOT EXISTS (SELECT 1 FROM JobPortal.fn_TalentAccount() AS live WHERE live.AccountId = i.SeekerAccountId) THEN 5        -- (760)
                                 WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today THEN 1
                                 ELSE 5 END AS Shown) AS s
        ORDER BY p.RowNo;

        IF @Like IS NULL AND @Status IS NULL AND ISNULL(@SortBy, '1') <> '3'
            SELECT COUNT(1) AS TotalCount FROM JobPortal.Invitation AS i WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId);
        ELSE
            SELECT COUNT(1) AS TotalCount FROM @Match;
    END
    ELSE IF @ActionId = 6        -- My Invitations: marks the kind-10 notices read, then Result, the page, the total
    BEGIN
        UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @SeekerAccount AND Kind = 10 AND ReadAt IS NULL;
        SELECT 1 AS Result;
        -- (760) a person who is no longer listed (a minor now, source removed, Open to Work off) sees every Pending invitation as Closed, with no answer
        SET @Listed = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.fn_TalentAccount() AS live WHERE live.AccountId = @SeekerAccount) THEN 1 ELSE 0 END;

        INSERT INTO @Match (Id, SentAt, Name, Shown)
        SELECT x.Id, x.SentAt, NULL, x.Shown
        FROM (SELECT i.Id, i.SentAt,
                     CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
                                 OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL) THEN 2
                               WHEN i.Status = 2 THEN 3
                               WHEN @Listed = 0 THEN 5
                               WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today THEN 1
                               ELSE 5 END AS tinyint) AS Shown
              FROM JobPortal.Invitation AS i
              JOIN JobPortal.Job AS j ON j.Id = i.JobId
              WHERE i.SeekerAccountId = @SeekerAccount AND i.Status <> 3) AS x
        WHERE ISNULL(@PendingOnly, 1) = 0 OR x.Shown = 1;

        INSERT INTO @Page (Id)
        SELECT m.Id FROM @Match AS m ORDER BY m.SentAt DESC, m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        INSERT INTO @Visible (JobId)
        SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerAccount) AS v WHERE v.JobId IN (SELECT i.JobId FROM @Page AS p JOIN JobPortal.Invitation AS i ON i.Id = p.Id);

        SELECT i.Id, i.JobId, j.Title AS JobTitle, j.HiringName, CAST(i.UnitKind AS int) AS EmployerKind, i.UnitId AS EmployerId, i.UnitName AS EmployerName,
               i.Message, i.SentAt, CAST(m.Shown AS int) AS Status,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM @Visible AS v WHERE v.JobId = i.JobId) THEN 1 ELSE 0 END AS bit) AS CanViewJob,
               CAST(CASE WHEN m.Shown = 1 THEN 1 ELSE 0 END AS bit) AS CanAnswer
        FROM @Page AS p
        JOIN @Match AS m ON m.Id = p.Id
        JOIN JobPortal.Invitation AS i ON i.Id = p.Id
        JOIN JobPortal.Job AS j ON j.Id = i.JobId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Match;
    END
    ELSE IF @ActionId = 7        -- Blocked Employers: Result, the page, the total
    BEGIN
        SELECT 1 AS Result;
        SELECT CAST(b.UnitKind AS int) AS EmployerKind, b.UnitId AS EmployerId, b.UnitName AS EmployerName, b.BlockedAt
        FROM JobPortal.InvitationBlock AS b
        WHERE b.SeekerAccountId = @SeekerAccount
        ORDER BY b.BlockedAt DESC, b.UnitKind DESC, b.UnitId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        SELECT COUNT(1) AS TotalCount FROM JobPortal.InvitationBlock AS b WHERE b.SeekerAccountId = @SeekerAccount;
    END
    ELSE IF @ActionId = 8        -- unblock
    BEGIN
        DELETE FROM JobPortal.InvitationBlock WHERE SeekerAccountId = @SeekerAccount AND UnitKind = @EmployerKind AND UnitId = @EmployerId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN -1 ELSE 1 END AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Invitation_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobAlert_Manage
    @ActionId          int,
    @AccountId         int,
    @Id                int           = NULL,
    @Name              nvarchar(100) = NULL,
    @Search            nvarchar(100) = NULL,
    @CategoryId        int           = NULL,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @HiringKind        tinyint       = NULL,
    @DioceseId         int           = NULL,
    @Frequency         tinyint       = NULL,
    @IsPaused          bit           = NULL,
    @AlertsMax         int           = 10,
    @PageNumber        int           = 1,
    @PageSize          int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int, @NewId int, @Found int, @OldFrequency tinyint, @Bad bit = 0,
            @ListMaxLength int = 200,            -- characters of an id list: far above 6 employment or 3 workplace type ids, refused before ISJSON or OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @CleanName nvarchar(100) = NULLIF(TRIM(@Name), N''),
            @CleanSearch nvarchar(100) = NULLIF(TRIM(@Search), N'');
    DECLARE @EmploymentType TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @WorkplaceType TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, SentAt datetime2(3) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL, SentAt datetime2(3) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2, 3, 6) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- the filters, checked live (D6-2); the id lists: the length first, in its own IF, before ISJSON or OPENJSON read the text
    BEGIN
        IF @CleanName IS NULL OR @Frequency IS NULL OR @Frequency NOT IN (1, 2) OR (@HiringKind IS NOT NULL AND @HiringKind NOT BETWEEN 1 AND 4)
            SET @Bad = 1;
        ELSE IF DATALENGTH(@EmploymentTypeIds) / 2 > @ListMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @ListMaxLength
            SET @Bad = 1;
        ELSE IF (@EmploymentTypeIds IS NOT NULL AND (ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'['))
             OR (@WorkplaceTypeIds IS NOT NULL AND (ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['))
            SET @Bad = 1;
        ELSE IF EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j
                        WHERE j.type <> 2 OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS t WHERE t.Id = TRY_CONVERT(tinyint, j.value)))
             OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j
                        WHERE j.type <> 2 OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS t WHERE t.Id = TRY_CONVERT(tinyint, j.value)))
             OR (@CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory AS c WHERE c.Id = @CategoryId AND c.IsActive = 1))
             OR (@DioceseId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0))
            SET @Bad = 1;
        ELSE
        BEGIN
            INSERT INTO @EmploymentType (Id) SELECT DISTINCT TRY_CONVERT(tinyint, j.value) FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j;
            INSERT INTO @WorkplaceType (Id) SELECT DISTINCT TRY_CONVERT(tinyint, j.value) FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j;
        END

        IF @Bad = 1
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one alert write of an account at a time
            IF (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId = @SeekerId) >= @AlertsMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT -8 AS Result;
                RETURN;
            END
            IF EXISTS (SELECT 1 FROM JobPortal.JobAlert WHERE AccountId = @SeekerId AND Name = @CleanName)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.JobAlert (AccountId, Name, Search, CategoryId, HiringKind, DioceseId, Frequency, WatermarkAt, NextRunAt, CreatedAt)
            VALUES (@SeekerId, @CleanName, @CleanSearch, @CategoryId, @HiringKind, @DioceseId, @Frequency, @Now,
                    DATEADD(DAY, CASE @Frequency WHEN 1 THEN 1 ELSE 7 END, @Now), @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) SELECT @NewId, Id FROM @EmploymentType;
            INSERT INTO JobPortal.JobAlertWorkplaceType (JobAlertId, WorkplaceTypeId) SELECT @NewId, Id FROM @WorkplaceType;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @OldFrequency = Frequency FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;
            IF @OldFrequency IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END
            IF EXISTS (SELECT 1 FROM JobPortal.JobAlert WHERE AccountId = @SeekerId AND Name = @CleanName AND Id <> @Id)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE JobPortal.JobAlert
            SET Name = @CleanName, Search = @CleanSearch, CategoryId = @CategoryId, HiringKind = @HiringKind, DioceseId = @DioceseId, Frequency = @Frequency,
                NextRunAt = CASE WHEN @Frequency <> @OldFrequency THEN DATEADD(DAY, CASE @Frequency WHEN 1 THEN 1 ELSE 7 END, ISNULL(LastRunAt, CreatedAt)) ELSE NextRunAt END,
                UpdatedAt = @Now
            WHERE Id = @Id;
            DELETE FROM JobPortal.JobAlertEmploymentType WHERE JobAlertId = @Id;
            DELETE FROM JobPortal.JobAlertWorkplaceType WHERE JobAlertId = @Id;
            INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) SELECT @Id, Id FROM @EmploymentType;
            INSERT INTO JobPortal.JobAlertWorkplaceType (JobAlertId, WorkplaceTypeId) SELECT @Id, Id FROM @WorkplaceType;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete: the notices first, then the alert (types and sent rows cascade)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @Found = Id FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;        -- waits for an open run of the alert
            IF @Found IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            DELETE FROM JobPortal.Notice WHERE JobAlertId = @Found;
            DELETE FROM JobPortal.JobAlert WHERE Id = @Found;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4        -- get one alert with its type ids
    BEGIN
        SELECT a.Id, a.Name, CAST(a.Frequency AS int) AS Frequency, a.IsPaused, a.Search, a.CategoryId, CAST(a.HiringKind AS int) AS HiringKind, a.DioceseId
        FROM JobPortal.JobAlert AS a
        WHERE a.Id = @Id AND a.AccountId = @SeekerId;

        SELECT CAST(t.EmploymentTypeId AS int) AS Id
        FROM JobPortal.JobAlertEmploymentType AS t
        JOIN JobPortal.JobAlert AS a ON a.Id = t.JobAlertId
        WHERE a.Id = @Id AND a.AccountId = @SeekerId
        ORDER BY t.EmploymentTypeId;

        SELECT CAST(t.WorkplaceTypeId AS int) AS Id
        FROM JobPortal.JobAlertWorkplaceType AS t
        JOIN JobPortal.JobAlert AS a ON a.Id = t.JobAlertId
        WHERE a.Id = @Id AND a.AccountId = @SeekerId
        ORDER BY t.WorkplaceTypeId;
    END
    ELSE IF @ActionId = 5        -- the list of the account, newest first, with the names of the types
    BEGIN
        SELECT a.Id, a.Name, CAST(a.Frequency AS int) AS Frequency, a.IsPaused, a.PausedBySystem, a.Search, c.Name AS CategoryName,
               CAST(a.HiringKind AS int) AS HiringKind, d.Name AS DioceseName, a.LastRunAt,
               CASE WHEN a.IsPaused = 1 THEN NULL ELSE a.NextRunAt END AS NextRunAt,
               ISNULL((SELECT SUM(n.[Count]) FROM JobPortal.Notice AS n WHERE n.JobAlertId = a.Id AND n.Kind = 9 AND n.ReadAt IS NULL), 0) AS UnreadCount
        FROM JobPortal.JobAlert AS a
        LEFT JOIN JobPortal.JobCategory AS c ON c.Id = a.CategoryId
        LEFT JOIN JobPortal.PlaceDiocese AS d ON d.Id = a.DioceseId
        WHERE a.AccountId = @SeekerId
        ORDER BY a.CreatedAt DESC, a.Id DESC;

        SELECT t.JobAlertId, et.Name
        FROM JobPortal.JobAlert AS a
        JOIN JobPortal.JobAlertEmploymentType AS t ON t.JobAlertId = a.Id
        JOIN JobPortal.EmploymentType AS et ON et.Id = t.EmploymentTypeId
        WHERE a.AccountId = @SeekerId
        ORDER BY t.JobAlertId, et.SortOrder;

        SELECT t.JobAlertId, wt.Name
        FROM JobPortal.JobAlert AS a
        JOIN JobPortal.JobAlertWorkplaceType AS t ON t.JobAlertId = a.Id
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = t.WorkplaceTypeId
        WHERE a.AccountId = @SeekerId
        ORDER BY t.JobAlertId, wt.SortOrder;
    END
    ELSE IF @ActionId = 6        -- pause or resume
    BEGIN
        IF @IsPaused IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @Found = Id FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;
            IF @Found IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @IsPaused = 1
                UPDATE JobPortal.JobAlert SET IsPaused = 1, UpdatedAt = @Now WHERE Id = @Found AND IsPaused = 0;
            ELSE        -- a resume starts the alert again from now: no burst of the jobs of the pause (D6-4)
                UPDATE JobPortal.JobAlert
                SET IsPaused = 0, PausedBySystem = 0, FailCount = 0, WatermarkAt = @Now,
                    NextRunAt = DATEADD(DAY, CASE Frequency WHEN 1 THEN 1 ELSE 7 END, @Now), UpdatedAt = @Now
                WHERE Id = @Found AND IsPaused = 1;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7        -- Alert Jobs: the alert, one page of the jobs it sent that are visible now, the total; marks its notices read
    BEGIN
        SELECT @Found = a.Id FROM JobPortal.JobAlert AS a WHERE a.Id = @Id AND a.AccountId = @SeekerId;
        SELECT a.Id, a.Name FROM JobPortal.JobAlert AS a WHERE a.Id = @Found;

        INSERT INTO @Hit (JobId, SentAt)
        SELECT s.JobId, s.SentAt
        FROM JobPortal.JobAlertSent AS s
        WHERE s.JobAlertId = @Found AND s.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);

        INSERT INTO @Page (Seq, JobId, SentAt)
        SELECT x.Seq, x.JobId, x.SentAt
        FROM (SELECT h.JobId, h.SentAt, ROW_NUMBER() OVER (ORDER BY h.SentAt DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied, p.SentAt
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;

        IF @Found IS NOT NULL        -- the notice's target is this page (D6-7)
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE JobAlertId = @Found AND Kind = 9 AND ReadAt IS NULL AND AccountId = @SeekerId;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobAlert_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobAudience_Manage
    @ActionId       int,
    @AccountId      int,
    @Id             int           = NULL,
    @OpenToMovers   bit           = NULL,
    @Places         nvarchar(max) = NULL,
    @Groups         nvarchar(max) = NULL,
    @Version        bigint        = NULL,
    @PlaceKind      tinyint       = NULL,
    @GroupKind      tinyint       = NULL,
    @DioceseId      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @OwnDioceseId int, @OwnParishId int, @OwnSchoolId int, @JobId int, @Status tinyint, @Closing date,
            @OldMovers bit, @Invalid bit = 0, @GroupRefused bit = 0, @Refusal int, @OldPlaces nvarchar(max), @NewPlaces nvarchar(max),
            @OldGroups nvarchar(max), @NewGroups nvarchar(max), @CurrentVersion bigint,
            @PlacesMax int = 50,                 -- places of one job (API AudienceLimits.PlacesMax)
            @PlacesMaxLength int = 10000,        -- characters of @Places: far above 50 places, refused before any OPENJSON
            @GroupsMax int = 20,                 -- groups of one job (API AudienceLimits.GroupsMax)
            @GroupsMaxLength int = 4000,         -- characters of @Groups (API AudienceLimits.GroupsJsonMaxLength): far above 20 groups, refused before any OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);
    IF @UnitKind = 2        -- a Parish Poster chooses only from its own parish and its diocese (JP11: no deanery)
        SELECT @OwnParishId = p.Id, @OwnDioceseId = p.DioceseId FROM JobPortal.PlaceParish AS p WHERE p.Id = @UnitId AND p.IsDeleted = 0;
    ELSE IF @UnitKind = 3   -- a School Poster chooses only from its own school, its parish and its diocese (JP11)
        SELECT @OwnSchoolId = s.Id, @OwnParishId = s.ParishId, @OwnDioceseId = s.DioceseId FROM JobPortal.PlaceSchool AS s WHERE s.Id = @UnitId AND s.IsDeleted = 0;

    IF @ActionId = 1        -- the audience of a job: the job, its places, its groups, the active kinds
    BEGIN
        SELECT @JobId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        -- Version (778): the job's last change in milliseconds since 1970 (UpdatedAt, or CreatedAt before any change); the save sends it back and is refused
        -- (-12) when the job changed since this read
        SELECT j.Id AS JobId, j.OpenToMovers, CAST(CASE WHEN @UnitKind IN (2, 3) THEN 0 ELSE 1 END AS bit) AS AnyPlace,
               DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(j.UpdatedAt, j.CreatedAt)) AS Version
        FROM JobPortal.Job AS j WHERE j.Id = @JobId;
        SELECT CAST(au.PlaceKind AS int) AS PlaceKind, au.PlaceId,
               CAST(CASE au.PlaceKind WHEN 0 THEN N'Everyone' WHEN 1 THEN d.Name WHEN 3 THEN p.Name ELSE sc.Name END AS nvarchar(250)) AS Name,
               CAST(CASE au.PlaceKind WHEN 3 THEN pd.Name WHEN 4 THEN NULLIF(CONCAT_WS(N', ', sp.Name, pd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.JobAudience AS au
        LEFT JOIN JobPortal.PlaceDiocese AS d ON au.PlaceKind = 1 AND d.Id = au.PlaceId
        LEFT JOIN JobPortal.PlaceParish AS p ON au.PlaceKind = 3 AND p.Id = au.PlaceId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON au.PlaceKind = 4 AND sc.Id = au.PlaceId
        LEFT JOIN JobPortal.PlaceParish AS sp ON sp.Id = sc.ParishId
        LEFT JOIN JobPortal.PlaceDiocese AS pd ON pd.Id = COALESCE(p.DioceseId, sc.DioceseId)
        WHERE au.JobId = @JobId
        ORDER BY au.PlaceKind, Name, au.PlaceId;

        -- the groups (770; JP11: role groups only, named by their kind, GroupId 0)
        SELECT CAST(g.GroupKind AS int) AS GroupKind, g.GroupId, CAST(k.Name AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(500)) AS ParentName
        FROM JobPortal.JobAudienceGroup AS g
        JOIN JobPortal.AudienceGroupKind AS k ON k.Id = g.GroupKind
        WHERE g.JobId = @JobId
        ORDER BY k.SortOrder, Name, g.GroupId;

        SELECT CAST(k.Id AS int) AS GroupKind, k.Name, CAST(0 AS bit) AS HasChoices
        FROM JobPortal.AudienceGroupKind AS k
        WHERE k.IsActive = 1 AND @JobId IS NOT NULL
        ORDER BY k.SortOrder, k.Id;
    END
    ELSE IF @ActionId = 2        -- save the audience: places and groups replace the job's, OpenToMovers is stored, a live job's change is logged
    BEGIN
        IF @UnitId IS NULL OR (@UnitKind = 2 AND @OwnParishId IS NULL) OR (@UnitKind = 3 AND @OwnSchoolId IS NULL)        -- not a Poster, or a Parish or School Poster whose place is no longer live (697)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @Raw TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, PlaceKind int NULL, PlaceId int NULL);
        DECLARE @Place TABLE (PlaceKind tinyint NOT NULL, PlaceId int NOT NULL, PRIMARY KEY (PlaceKind, PlaceId));
        DECLARE @RawGroup TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, GroupKind int NULL, GroupId int NULL);
        DECLARE @Group TABLE (GroupKind tinyint NOT NULL, GroupId int NOT NULL, PRIMARY KEY (GroupKind, GroupId));
        SET @OpenToMovers = ISNULL(@OpenToMovers, 0);

        IF @Version IS NULL
            SET @Invalid = 1;        -- (778) the version read by GetJobAudience is required
        ELSE IF @Places IS NULL OR DATALENGTH(@Places) / 2 > @PlacesMaxLength
            SET @Invalid = 1;        -- missing, or too long to be a valid set: refused here, before ISJSON or OPENJSON reads it (697)
        ELSE IF ISJSON(@Places) = 0 OR LEFT(LTRIM(@Places), 1) <> N'['
            SET @Invalid = 1;        -- not a JSON array
        ELSE
            INSERT INTO @Raw (Position, IsObject, PlaceKind, PlaceId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Places) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.PlaceKind', IdText nvarchar(max) N'$.PlaceId') AS x;

        -- the groups (771): a missing list is refused, never read as "no groups" (a stale caller must not clear a limit and widen the audience)
        IF @Groups IS NULL OR DATALENGTH(@Groups) / 2 > @GroupsMaxLength
            SET @Invalid = 1;
        ELSE IF ISJSON(@Groups) = 0 OR LEFT(LTRIM(@Groups), 1) <> N'['
            SET @Invalid = 1;
        ELSE
            INSERT INTO @RawGroup (Position, IsObject, GroupKind, GroupId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Groups) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.GroupKind', IdText nvarchar(max) N'$.GroupId') AS x;

        SET @Invalid =
            CASE WHEN @Invalid = 1 THEN 1
                 WHEN (SELECT COUNT(1) FROM @Raw) > @PlacesMax THEN 1        -- an empty array is valid: no audience (publish and reopen answer -9)
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE IsObject = 0 OR PlaceKind IS NULL OR PlaceId IS NULL OR PlaceKind NOT IN (0, 1, 3, 4)
                                                    OR (PlaceKind = 0 AND PlaceId <> 0) OR (PlaceKind > 0 AND PlaceId <= 0)) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw GROUP BY PlaceKind, PlaceId HAVING COUNT(1) > 1) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE PlaceKind = 0) AND (SELECT COUNT(1) FROM @Raw) > 1 THEN 1        -- Everyone is exclusive
                 WHEN (SELECT COUNT(1) FROM @RawGroup) > @GroupsMax THEN 1        -- an empty array is valid: no group limit
                 WHEN EXISTS (SELECT 1 FROM @RawGroup WHERE IsObject = 0 OR GroupKind IS NULL OR GroupId IS NULL OR GroupKind NOT BETWEEN 1 AND 255 OR GroupId < 0) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @RawGroup GROUP BY GroupKind, GroupId HAVING COUNT(1) > 1) THEN 1
                 ELSE 0
            END;
        IF @Invalid = 0
        BEGIN
            INSERT INTO @Place (PlaceKind, PlaceId) SELECT CAST(PlaceKind AS tinyint), PlaceId FROM @Raw;
            INSERT INTO @Group (GroupKind, GroupId) SELECT CAST(GroupKind AS tinyint), GroupId FROM @RawGroup;
        END

        -- every place is one the poster may choose and is live: the one rule of JobPortal.fn_AudiencePlaceAllowed (697), which publish and reopen check again
        IF EXISTS (SELECT 1 FROM @Place AS pl WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, pl.PlaceKind, pl.PlaceId)))
            SET @Invalid = 1;
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @Closing = ClosingDate, @OldMovers = OpenToMovers,
                   @CurrentVersion = DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt))
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            -- (778) only a group the poster ADDS must be one it may choose now (fn_AudienceGroupAllowed, 770); a stored group the poster kept may stay,
            -- so a poster is never pushed to widen the audience; publish and reopen still refuse a stored group that no longer passes (-11). Read under
            -- the Job row lock: every writer of the job's group rows takes it first
            IF @Status IS NOT NULL
               AND EXISTS (SELECT 1 FROM @Group AS gr
                           WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id AND g.GroupKind = gr.GroupKind AND g.GroupId = gr.GroupId)
                             AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, gr.GroupKind, gr.GroupId)))
                SET @GroupRefused = 1;

            SET @Refusal =
                CASE WHEN @Status IS NULL THEN -1
                     WHEN @Status = 3 OR (@Status = 2 AND @Closing < @Today) THEN -4        -- a Closed job (by hand or by its date)
                     WHEN @Invalid = 1 THEN -6
                     WHEN @Version <> @CurrentVersion THEN -12        -- (778) the job changed since GetJobAudience read it: a stale save never replaces the audience
                     WHEN @GroupRefused = 1 THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            SET @OldPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM JobPortal.JobAudience WHERE JobId = @Id ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            SET @NewPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM @Place ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            SET @OldGroups = ISNULL((SELECT GroupKind, GroupId FROM JobPortal.JobAudienceGroup WHERE JobId = @Id ORDER BY GroupKind, GroupId FOR JSON PATH), N'[]');
            SET @NewGroups = ISNULL((SELECT GroupKind, GroupId FROM @Group ORDER BY GroupKind, GroupId FOR JSON PATH), N'[]');

            -- the group rows first (W2: before JobAudience and the Job update, see the header)
            DELETE g FROM JobPortal.JobAudienceGroup AS g
            WHERE g.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Group AS gr WHERE gr.GroupKind = g.GroupKind AND gr.GroupId = g.GroupId);
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @Id, gr.GroupKind, gr.GroupId FROM @Group AS gr
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id AND g.GroupKind = gr.GroupKind AND g.GroupId = gr.GroupId);

            IF @Status = 2 AND (@OldPlaces <> @NewPlaces COLLATE Latin1_General_BIN2 OR @OldGroups <> @NewGroups COLLATE Latin1_General_BIN2 OR @OldMovers <> @OpenToMovers)
                INSERT INTO JobPortal.JobAudienceHistory (JobId, ChangedBy, ChangedAt, OldPlaces, NewPlaces, OldOpenToMovers, NewOpenToMovers, OldGroups, NewGroups)
                VALUES (@Id, @AccountId, @Now, @OldPlaces, @NewPlaces, @OldMovers, @OpenToMovers, @OldGroups, @NewGroups);

            DELETE au FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Place AS pl WHERE pl.PlaceKind = au.PlaceKind AND pl.PlaceId = au.PlaceId);
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @Id, pl.PlaceKind, pl.PlaceId FROM @Place AS pl
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id AND au.PlaceKind = pl.PlaceKind AND au.PlaceId = pl.PlaceId);
            UPDATE JobPortal.Job SET OpenToMovers = @OpenToMovers, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- the place picker: one page of the places the poster may choose, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @UnitKind IN (2, 3)        -- a Parish or School Poster: its own diocese, parish and (a School Poster) school only, at most one row of each kind
        BEGIN
            DECLARE @Own TABLE (PlaceKind int NOT NULL, PlaceId int NOT NULL, Name nvarchar(250) NOT NULL, ParentName nvarchar(500) NULL, DioceseId int NULL);
            IF @OwnParishId IS NOT NULL OR @OwnSchoolId IS NOT NULL
                INSERT INTO @Own (PlaceKind, PlaceId, Name, ParentName, DioceseId)
                SELECT 1, d.Id, d.Name, NULL, d.Id FROM JobPortal.PlaceDiocese AS d WHERE d.Id = @OwnDioceseId AND d.IsDeleted = 0
                UNION ALL
                SELECT 3, p.Id, p.Name, d.Name, p.DioceseId
                FROM JobPortal.PlaceParish AS p
                JOIN JobPortal.PlaceDiocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
                WHERE p.Id = @OwnParishId AND p.IsDeleted = 0
                UNION ALL
                SELECT 4, sc.Id, sc.Name, NULLIF(CONCAT_WS(N', ', sp.Name, sd.Name), N''), sc.DioceseId
                FROM JobPortal.PlaceSchool AS sc
                LEFT JOIN JobPortal.PlaceParish AS sp ON sp.Id = sc.ParishId
                LEFT JOIN JobPortal.PlaceDiocese AS sd ON sd.Id = sc.DioceseId
                WHERE sc.Id = @OwnSchoolId AND sc.IsDeleted = 0;

            SELECT o.PlaceKind, o.PlaceId, o.Name, o.ParentName
            FROM @Own AS o
            WHERE o.PlaceKind = @PlaceKind AND (@Pattern IS NULL OR o.Name LIKE @Pattern) AND (@DioceseId IS NULL OR @PlaceKind = 1 OR o.DioceseId = @DioceseId)
            ORDER BY o.Name, o.PlaceId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(1)
            FROM @Own AS o
            WHERE o.PlaceKind = @PlaceKind AND (@Pattern IS NULL OR o.Name LIKE @Pattern) AND (@DioceseId IS NULL OR @PlaceKind = 1 OR o.DioceseId = @DioceseId);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 1        -- dioceses (UX_Diocese_Name)
        BEGIN
            SELECT CAST(1 AS int) AS PlaceKind, d.Id AS PlaceId, d.Name, CAST(NULL AS nvarchar(500)) AS ParentName
            FROM JobPortal.PlaceDiocese AS d
            WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern)
            ORDER BY d.Name, d.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) FROM JobPortal.PlaceDiocese AS d WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern) OPTION (RECOMPILE);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 3        -- main parishes, the diocese as the parent
        BEGIN
            WITH Page AS
            (
                SELECT p.Id, p.Name, p.DioceseId
                FROM JobPortal.PlaceParish AS p
                WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
                  AND EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
                ORDER BY p.Name, p.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT CAST(3 AS int) AS PlaceKind, pg.Id AS PlaceId, pg.Name, CAST(d.Name AS nvarchar(500)) AS ParentName
            FROM Page AS pg
            JOIN JobPortal.PlaceDiocese AS d ON d.Id = pg.DioceseId
            ORDER BY pg.Name, pg.Id
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM JobPortal.PlaceParish AS p
            WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
              AND EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
            OPTION (RECOMPILE);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 4        -- schools (JP11), "parish, diocese" as the parent
        BEGIN
            WITH Page AS
            (
                SELECT sc.Id, sc.Name, sc.ParishId, sc.DioceseId
                FROM JobPortal.PlaceSchool AS sc
                WHERE sc.IsDeleted = 0 AND (@DioceseId IS NULL OR sc.DioceseId = @DioceseId) AND (@Pattern IS NULL OR sc.Name LIKE @Pattern)
                  AND NOT EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = sc.DioceseId AND d.IsDeleted = 1)
                ORDER BY sc.Name, sc.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT CAST(4 AS int) AS PlaceKind, pg.Id AS PlaceId, pg.Name, CAST(NULLIF(CONCAT_WS(N', ', p.Name, d.Name), N'') AS nvarchar(500)) AS ParentName
            FROM Page AS pg
            LEFT JOIN JobPortal.PlaceParish AS p ON p.Id = pg.ParishId
            LEFT JOIN JobPortal.PlaceDiocese AS d ON d.Id = pg.DioceseId
            ORDER BY pg.Name, pg.Id
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM JobPortal.PlaceSchool AS sc
            WHERE sc.IsDeleted = 0 AND (@DioceseId IS NULL OR sc.DioceseId = @DioceseId) AND (@Pattern IS NULL OR sc.Name LIKE @Pattern)
              AND NOT EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = sc.DioceseId AND d.IsDeleted = 1)
            OPTION (RECOMPILE);
        END
        ELSE        -- not a Poster, or another kind: an empty page
        BEGIN
            SELECT CAST(NULL AS int) AS PlaceKind, CAST(NULL AS int) AS PlaceId, CAST(NULL AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(500)) AS ParentName WHERE 1 = 0;
            SELECT 0;
        END
    END
    ELSE IF @ActionId = 4        -- the group picker (771): Result, one page of the choices of one kind the poster may choose, then the total count
    BEGIN
        -- JP11: the groups are role groups only (no choices inside a kind): not a Poster -2, any kind -6, and an empty page
        DECLARE @Choice TABLE (GroupId int NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL, ParentName nvarchar(500) NULL);
        SET @Refusal = CASE WHEN @UnitId IS NULL OR (@UnitKind = 2 AND @OwnParishId IS NULL) OR (@UnitKind = 3 AND @OwnSchoolId IS NULL) THEN -2 ELSE -6 END;
        SELECT @Refusal AS Result;

        SELECT CAST(@GroupKind AS int) AS GroupKind, ch.GroupId, ch.Name, ch.ParentName
        FROM @Choice AS ch
        ORDER BY ch.Name, ch.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Choice;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobAudience_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobForYou_Manage
    @ActionId   int,
    @AccountId  int,
    @PageNumber int = 1,
    @PageSize   int = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- the weights of D6-11
    DECLARE @SkillPoints int = 10, @SkillMax int = 5, @EmploymentPoints int = 20, @WorkplacePoints int = 15, @ParishPoints int = 15, @SchoolPoints int = 15,
            @DiocesePoints int = 5, @WouldWorkPoints int = 10, @NewPoints int = 5, @MinScore int = 10, @FreshDays int = 60, @NewDays int = 7;
    DECLARE @SeekerId int, @ParishId int, @SchoolId int, @DioceseId int, @HasSignals bit = 0, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Since datetime2(3) = DATEADD(DAY, -@FreshDays, @Now), @NewSince datetime2(3) = DATEADD(DAY, -@NewDays, @Now);

    SELECT @SeekerId = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
    SELECT @ParishId = a.ParishId, @SchoolId = a.OrganizationId, @DioceseId = a.DioceseId FROM JobPortal.fn_AccountCurrent() AS a WHERE a.AccountId = @SeekerId;

    IF @ActionId = 1        -- Jobs for You: HasSignals, one page, the total
    BEGIN
        IF @SeekerId IS NOT NULL
           AND (EXISTS (SELECT 1 FROM JobPortal.ProfileSkill WHERE AccountId = @SeekerId) OR EXISTS (SELECT 1 FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SeekerId)
                OR EXISTS (SELECT 1 FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SeekerId) OR EXISTS (SELECT 1 FROM JobPortal.PreferencePlace WHERE AccountId = @SeekerId))
            SET @HasSignals = 1;

        IF @HasSignals = 0        -- no signal: HasSignals 0, an empty page, the total 0 (nothing is scored)
        BEGIN
            SELECT @HasSignals AS HasSignals;
            SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
                   c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied,
                   0 AS SkillMatches, CAST(0 AS bit) AS EmploymentTypeMatch, CAST(0 AS bit) AS WorkplaceTypeMatch, 0 AS PlaceMatch, CAST(0 AS bit) AS IsNew
            FROM JobPortal.fn_JobCard(@SeekerId) AS c
            WHERE 1 = 0;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        -- the scored jobs: the visible jobs posted in the last @FreshDays days, not applied to, with their reasons; only those reaching @MinScore without "new"
        SELECT v.JobId, v.PublishAt, sc.Base + CASE WHEN v.PublishAt >= @NewSince THEN @NewPoints ELSE 0 END AS Score, sc.SkillMatches, sc.EmploymentTypeMatch,
               sc.WorkplaceTypeMatch, sc.PlaceMatch, CAST(CASE WHEN v.PublishAt >= @NewSince THEN 1 ELSE 0 END AS bit) AS IsNew
        INTO #Scored
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        -- the skills the job asks for that the seeker has
        LEFT JOIN (SELECT s.JobId, COUNT(1) AS Matches
                   FROM JobPortal.ProfileSkill AS p
                   JOIN JobPortal.JobSkill AS s ON s.SkillId = p.SkillId
                   WHERE p.AccountId = @SeekerId
                   GROUP BY s.JobId) AS sk ON sk.JobId = v.JobId
        -- the place: the highest audience row (own parish, own school (JP11, match 2), diocese; a Place I Would Work), a tie to the own place (the key orders Points, then PlaceMatch)
        LEFT JOIN (SELECT y.JobId, MAX(y.Points * 8 + 7 - y.PlaceMatch) AS PlaceKey
                   FROM (SELECT au.JobId, p.PlaceMatch, p.Points
                         FROM (VALUES (CAST(3 AS tinyint), @ParishId, 1, @ParishPoints), (CAST(4 AS tinyint), @SchoolId, 2, @SchoolPoints),
                                      (CAST(1 AS tinyint), @DioceseId, 3, @DiocesePoints)) AS p (PlaceKind, PlaceId, PlaceMatch, Points)
                         JOIN JobPortal.JobAudience AS au ON au.PlaceKind = p.PlaceKind AND au.PlaceId = p.PlaceId
                         UNION ALL
                         SELECT au.JobId, 4, @WouldWorkPoints
                         FROM JobPortal.PreferencePlace AS pp
                         CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
                         JOIN JobPortal.JobAudience AS au ON au.PlaceKind = o.PlaceKind AND au.PlaceId = o.PlaceId
                         WHERE pp.AccountId = @SeekerId) AS y
                   GROUP BY y.JobId) AS pl ON pl.JobId = v.JobId
        LEFT JOIN JobPortal.PreferenceEmploymentType AS pe ON pe.AccountId = @SeekerId AND pe.EmploymentTypeId = v.EmploymentTypeId
        LEFT JOIN JobPortal.PreferenceWorkplaceType AS pw ON pw.AccountId = @SeekerId AND pw.WorkplaceTypeId = v.WorkplaceTypeId
        CROSS APPLY (SELECT CASE WHEN ISNULL(sk.Matches, 0) > @SkillMax THEN @SkillMax ELSE ISNULL(sk.Matches, 0) END AS SkillMatches,
                            ISNULL(pl.PlaceKey / 8, 0) AS PlacePoints) AS f
        CROSS APPLY (SELECT f.SkillMatches,
                            CAST(CASE WHEN pe.AccountId IS NULL THEN 0 ELSE 1 END AS bit) AS EmploymentTypeMatch,
                            CAST(CASE WHEN pw.AccountId IS NULL THEN 0 ELSE 1 END AS bit) AS WorkplaceTypeMatch,
                            CAST(ISNULL(7 - pl.PlaceKey % 8, 0) AS tinyint) AS PlaceMatch,
                            f.SkillMatches * @SkillPoints + CASE WHEN pe.AccountId IS NULL THEN 0 ELSE @EmploymentPoints END
                            + CASE WHEN pw.AccountId IS NULL THEN 0 ELSE @WorkplacePoints END + f.PlacePoints AS Base) AS sc
        WHERE v.PublishAt >= @Since
          AND sc.Base >= @MinScore
          AND NOT EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = v.JobId AND ap.AccountId = @SeekerId)
        OPTION (USE HINT ('ENABLE_PARALLEL_PLAN_PREFERENCE'));

        SELECT @HasSignals AS HasSignals;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied,
               p.SkillMatches, p.EmploymentTypeMatch, p.WorkplaceTypeMatch, CAST(p.PlaceMatch AS int) AS PlaceMatch, p.IsNew
        FROM (SELECT s.JobId, s.Score, s.PublishAt, s.SkillMatches, s.EmploymentTypeMatch, s.WorkplaceTypeMatch, s.PlaceMatch, s.IsNew
              FROM #Scored AS s
              ORDER BY s.Score DESC, s.PublishAt DESC, s.JobId DESC
              OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Score DESC, p.PublishAt DESC, p.JobId DESC
        OPTION (KEEPFIXED PLAN);

        SELECT COUNT(1) AS TotalCount FROM #Scored OPTION (KEEPFIXED PLAN);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobForYou_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobForm_Manage
    @ActionId  int,
    @AccountId int,
    @Id        int           = NULL,
    @Questions nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @JobId int, @Status tinyint, @Closing date, @LockedAt datetime2(3), @Invalid bit, @Refusal int,
            @QuestionsMaxLength int = 600000,        -- characters of @Questions: far above the largest valid form (695), refused before any OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId = 1        -- the form of a job: the job, its questions, their options
    BEGIN
        SELECT @JobId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id AS JobId, CAST(CASE WHEN j.FormLockedAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsLocked FROM JobPortal.Job AS j WHERE j.Id = @JobId;
        SELECT q.Id, CAST(q.Kind AS int) AS Kind, q.Text, q.HelpText, q.IsRequired FROM JobPortal.JobQuestion AS q WHERE q.JobId = @JobId ORDER BY q.SortOrder, q.Id;
        SELECT o.QuestionId, o.Id, o.Text, o.IsScreenOut
        FROM JobPortal.JobQuestionOption AS o
        JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId
        WHERE q.JobId = @JobId
        ORDER BY q.SortOrder, o.SortOrder, o.Id;
    END
    ELSE IF @ActionId = 2        -- save the form: the set replaces the job's questions; ids sent back keep their rows
    BEGIN
        IF @UnitId IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @Q TABLE (Position int NOT NULL PRIMARY KEY, Id int NULL, Kind tinyint NOT NULL, Text nvarchar(300) NOT NULL, HelpText nvarchar(500) NULL, IsRequired bit NOT NULL);
        DECLARE @O TABLE (QuestionPosition int NOT NULL, Position int NOT NULL, Id int NULL, Text nvarchar(150) NOT NULL, IsScreenOut bit NOT NULL, PRIMARY KEY (QuestionPosition, Position));
        DECLARE @NewQuestion TABLE (Position int NOT NULL PRIMARY KEY, Id int NOT NULL);

        IF DATALENGTH(@Questions) / 2 > @QuestionsMaxLength
            SET @Invalid = 1;        -- too long to be a valid form: refused without parsing it
        ELSE
            SELECT @Invalid = Invalid FROM JobPortal.fn_FormQuestionsInvalid(@Questions);
        IF @Invalid = 0
        BEGIN
            INSERT INTO @Q (Position, Id, Kind, Text, HelpText, IsRequired)
            SELECT Position, Id, Kind, Text, HelpText, IsRequired FROM JobPortal.fn_FormQuestion(@Questions);
            INSERT INTO @O (QuestionPosition, Position, Id, Text, IsScreenOut)
            SELECT QuestionPosition, Position, Id, Text, IsScreenOut FROM JobPortal.fn_FormQuestionOption(@Questions);
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @Closing = ClosingDate, @LockedAt = FormLockedAt FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Status IS NULL THEN -1
                     WHEN @Status = 3 OR (@Status = 2 AND @Closing < @Today) THEN -4        -- a Closed job (by hand or by its date)
                     WHEN @Invalid = 1 THEN -6
                     -- every question id sent is a question of this job, every option id an option of that same question
                     WHEN EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestion AS jq WHERE jq.Id = q.Id AND jq.JobId = @Id)) THEN -6
                     WHEN EXISTS (SELECT 1 FROM @O AS o JOIN @Q AS q ON q.Position = o.QuestionPosition
                                  WHERE o.Id IS NOT NULL
                                    AND (q.Id IS NULL OR NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestionOption AS jo WHERE jo.Id = o.Id AND jo.QuestionId = q.Id))) THEN -6
                     -- locked (JP4 received an application): existing questions unchanged and kept, new questions optional
                     WHEN @LockedAt IS NOT NULL AND (
                             EXISTS (SELECT 1 FROM JobPortal.JobQuestion AS jq WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id = jq.Id))
                          OR EXISTS (SELECT 1 FROM @Q AS q JOIN JobPortal.JobQuestion AS jq ON jq.Id = q.Id
                                     WHERE q.Kind <> jq.Kind OR q.IsRequired <> jq.IsRequired OR q.Text <> jq.Text COLLATE Latin1_General_BIN2
                                        OR ISNULL(q.HelpText, N'') <> ISNULL(jq.HelpText, N'') COLLATE Latin1_General_BIN2)
                          OR EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id IS NULL AND q.IsRequired = 1)
                          OR EXISTS (SELECT 1 FROM @O AS o JOIN @Q AS q ON q.Position = o.QuestionPosition WHERE q.Id IS NOT NULL AND o.Id IS NULL)
                          OR EXISTS (SELECT 1 FROM JobPortal.JobQuestionOption AS jo JOIN JobPortal.JobQuestion AS jq ON jq.Id = jo.QuestionId
                                     WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @O AS o WHERE o.Id = jo.Id))
                          OR EXISTS (SELECT 1 FROM @O AS o JOIN JobPortal.JobQuestionOption AS jo ON jo.Id = o.Id
                                     WHERE o.Text <> jo.Text COLLATE Latin1_General_BIN2 OR o.IsScreenOut <> jo.IsScreenOut)) THEN -7
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            -- options no longer sent (also those of removed questions), then the removed questions
            DELETE jo
            FROM JobPortal.JobQuestionOption AS jo
            JOIN JobPortal.JobQuestion AS jq ON jq.Id = jo.QuestionId
            WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @O AS o WHERE o.Id = jo.Id);
            DELETE jq FROM JobPortal.JobQuestion AS jq WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id = jq.Id);

            UPDATE jq
            SET SortOrder = q.Position + 1, Kind = q.Kind, Text = q.Text, HelpText = q.HelpText, IsRequired = q.IsRequired
            FROM JobPortal.JobQuestion AS jq
            JOIN @Q AS q ON q.Id = jq.Id;

            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Position, Kind, Text, HelpText, IsRequired FROM @Q WHERE Id IS NULL) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@Id, s.Position + 1, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Position, inserted.Id INTO @NewQuestion (Position, Id);
            UPDATE q SET Id = n.Id FROM @Q AS q JOIN @NewQuestion AS n ON n.Position = q.Position;

            UPDATE jo
            SET SortOrder = o.Position + 1, Text = o.Text, IsScreenOut = o.IsScreenOut
            FROM JobPortal.JobQuestionOption AS jo
            JOIN @O AS o ON o.Id = jo.Id;
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT q.Id, o.Position + 1, o.Text, o.IsScreenOut FROM @O AS o JOIN @Q AS q ON q.Position = o.QuestionPosition WHERE o.Id IS NULL;

            UPDATE JobPortal.Job SET UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobForm_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobSearch_Manage
    @ActionId          int,
    @AccountId         int,
    @Id                int           = NULL,
    @Search            nvarchar(100) = NULL,
    @CategoryId        int           = NULL,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @HiringKind        tinyint       = NULL,
    @DioceseId         int           = NULL,
    @PostedWithinDays  int           = NULL,
    @ClosingWithinDays int           = NULL,
    @UnitKind          tinyint       = NULL,
    @UnitId            int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 20,
    @SortBy            varchar(50)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @JobId int, @Bad bit = 0, @Pattern nvarchar(400),
            @ListMaxLength int = 200,            -- characters of an id list: far above 6 employment or 3 workplace type ids, refused before ISJSON or OPENJSON
            @RecentMax int = 50,                 -- Recently Viewed rows kept per account (D4-6)
            @SimilarMax int = 4,                 -- Similar Jobs on the job page (D4-3)
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere, as usp_Job_Manage
    DECLARE @Visible TABLE (JobId int NOT NULL PRIMARY KEY, Title nvarchar(150) NOT NULL, HiringName nvarchar(250) NOT NULL);
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NOT NULL, ClosingDate date NOT NULL, Title nvarchar(150) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL);
    DECLARE @EmploymentType TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @WorkplaceType TABLE (Id int NOT NULL PRIMARY KEY);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId = 1        -- the filters of Find Jobs
    BEGIN
        SELECT c.Id, c.Name FROM JobPortal.JobCategory AS c WHERE c.IsActive = 1 AND @SeekerId IS NOT NULL ORDER BY c.SortOrder, c.Name;
        SELECT CAST(t.Id AS int) AS Id, t.Name FROM JobPortal.EmploymentType AS t WHERE @SeekerId IS NOT NULL ORDER BY t.SortOrder;
        SELECT CAST(t.Id AS int) AS Id, t.Name FROM JobPortal.WorkplaceType AS t WHERE @SeekerId IS NOT NULL ORDER BY t.SortOrder;
        SELECT d.Id, d.Name
        FROM JobPortal.PlaceDiocese AS d
        WHERE d.IsDeleted = 0
          AND d.Id IN (SELECT CASE j.HiringKind WHEN 1 THEN j.HiringId
                                                WHEN 2 THEN (SELECT p.DioceseId FROM JobPortal.PlaceParish AS p WHERE p.Id = j.HiringId)
                                                WHEN 3 THEN (SELECT sc.DioceseId FROM JobPortal.PlaceSchool AS sc WHERE sc.Id = j.HiringId) END
                       FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
                       JOIN JobPortal.Job AS j ON j.Id = v.JobId)
        ORDER BY d.Name, d.Id;
    END
    ELSE IF @ActionId = 2        -- Find Jobs: one page, then the total count
    BEGIN
        -- the id lists: the length first, in its own IF, before ISJSON or OPENJSON read the text; a list that is not an array of whole numbers matches nothing
        IF DATALENGTH(@EmploymentTypeIds) / 2 > @ListMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @ListMaxLength
            SET @Bad = 1;
        ELSE IF (@EmploymentTypeIds IS NOT NULL AND (ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'['))
             OR (@WorkplaceTypeIds IS NOT NULL AND (ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['))
            SET @Bad = 1;
        ELSE
        BEGIN
            INSERT INTO @EmploymentType (Id)
            SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j WHERE j.type = 2 AND TRY_CONVERT(int, j.value) IS NOT NULL;
            INSERT INTO @WorkplaceType (Id)
            SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j WHERE j.type = 2 AND TRY_CONVERT(int, j.value) IS NOT NULL;
        END

        SET @Pattern = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                            THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        -- the visible set first, in its own statement (its plan is cached: the OPTION (RECOMPILE) below then compiles a small join only, and the filters run on
        -- the visible jobs alone, never on the whole Job table)
        INSERT INTO @Visible (JobId, Title, HiringName)
        SELECT j.Id, j.Title, j.HiringName FROM JobPortal.fn_VisibleJob(@SeekerId) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE @Bad = 0;
        -- the search on the visible jobs only, on the names stored above (a LIKE '%...%' joined to JobPortal.Job was evaluated on every job, 713 and 714)
        IF @Pattern IS NOT NULL
            DELETE FROM @Visible WHERE NOT (Title LIKE @Pattern OR HiringName LIKE @Pattern);

        INSERT INTO @Hit (JobId, PublishAt, ClosingDate, Title)
        SELECT j.Id, j.PublishAt, j.ClosingDate, j.Title
        FROM @Visible AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE @Bad = 0
          AND (@CategoryId IS NULL OR j.CategoryId = @CategoryId)
          AND (NOT EXISTS (SELECT 1 FROM @EmploymentType) OR j.EmploymentTypeId IN (SELECT Id FROM @EmploymentType))
          AND (NOT EXISTS (SELECT 1 FROM @WorkplaceType) OR j.WorkplaceTypeId IN (SELECT Id FROM @WorkplaceType))
          AND (@HiringKind IS NULL OR j.HiringKind = @HiringKind)
          AND (@DioceseId IS NULL OR (j.HiringKind = 1 AND j.HiringId = @DioceseId)
                                  OR (j.HiringKind = 2 AND EXISTS (SELECT 1 FROM JobPortal.PlaceParish AS p WHERE p.Id = j.HiringId AND p.DioceseId = @DioceseId))
                                  OR (j.HiringKind = 3 AND EXISTS (SELECT 1 FROM JobPortal.PlaceSchool AS sc WHERE sc.Id = j.HiringId AND sc.DioceseId = @DioceseId)))
          AND (@PostedWithinDays IS NULL OR j.PublishAt >= DATEADD(DAY, -@PostedWithinDays, @Now))
          AND (@ClosingWithinDays IS NULL OR j.ClosingDate <= DATEADD(DAY, @ClosingWithinDays, @Today))
        OPTION (RECOMPILE);

        INSERT INTO @Page (Seq, JobId)
        SELECT x.Seq, x.JobId
        FROM (SELECT h.JobId,
                     ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy = '2' THEN h.ClosingDate END ASC,
                                                 CASE WHEN @SortBy = '3' THEN h.Title END ASC,
                                                 CASE WHEN ISNULL(@SortBy, '1') <> '3' THEN h.PublishAt END DESC,
                                                 h.JobId DESC) AS Seq
              FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;
    END
    ELSE IF @ActionId = 3        -- the job page; records Recently Viewed
    BEGIN
        SELECT @JobId = v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @Id;

        SELECT j.Id, j.Title, CAST(j.HiringKind AS int) AS HiringKind, j.HiringName, j.CuriaOffice, c.Name AS CategoryName, et.Name AS EmploymentTypeName,
               CAST(j.Openings AS int) AS Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               el.Name AS ExperienceLevelName, ed.Name AS EducationLevelName, wt.Name AS WorkplaceTypeName, j.Location,
               CASE WHEN j.ShowSalary = 1 THEN j.SalaryFrom END AS SalaryFrom, CASE WHEN j.ShowSalary = 1 THEN j.SalaryTo END AS SalaryTo,
               CASE WHEN j.ShowSalary = 1 THEN j.CurrencyCode END AS CurrencyCode, CASE WHEN j.ShowSalary = 1 THEN CAST(j.SalaryPer AS int) END AS SalaryPer,
               j.StartDate, j.ClosingDate, j.PublishAt AS PostedAt, j.ContactName, j.ContactEmail, j.ContactPhone,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover,
               CASE WHEN j.DescriptionFileName IS NOT NULL THEN ISNULL(j.DescriptionFileTitle, N'') END AS DescriptionFileTitle,
               (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.Status <> 5) AS ApplicantCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = j.Id) THEN 1 ELSE 0 END AS bit) AS LimitedToGroups        -- 775
        FROM JobPortal.Job AS j
        JOIN JobPortal.JobCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        WHERE j.Id = @JobId;

        SELECT CAST(j.OwnerKind AS int) AS UnitKind, j.OwnerId AS UnitId,
               ISNULL(CASE j.OwnerKind WHEN 1 THEN d.Name WHEN 2 THEN p.Name ELSE sc.Name END, j.HiringName) AS Name,
               e.About, e.Website, CAST(CASE WHEN e.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM JobPortal.Job AS j
        LEFT JOIN JobPortal.PlaceDiocese AS d ON j.OwnerKind = 1 AND d.Id = j.OwnerId
        LEFT JOIN JobPortal.PlaceParish AS p ON j.OwnerKind = 2 AND p.Id = j.OwnerId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON j.OwnerKind = 3 AND sc.Id = j.OwnerId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @JobId;

        SELECT CAST(j.ApplyMethod AS int) AS Method, CAST(j.ResumeMode AS int) AS ResumeMode, CAST(j.CoverLetterMode AS int) AS CoverLetterMode,
               CASE WHEN j.ApplyMethod = 1 THEN (SELECT COUNT(1) FROM JobPortal.JobQuestion AS q WHERE q.JobId = j.Id) ELSE 0 END AS QuestionCount
        FROM JobPortal.Job AS j
        WHERE j.Id = @JobId;

        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.SavedJob AS s WHERE s.AccountId = @SeekerId AND s.JobId = @JobId) THEN 1 ELSE 0 END AS bit) AS IsSaved,
               a.Id AS ApplicationId, CAST(a.Status AS int) AS ApplicationStatus,
               CAST(CASE WHEN x.JobId IS NULL THEN 0 ELSE 1 END AS bit) AS ExternalClicked,
               CAST(CASE WHEN x.AppliedAt IS NULL THEN 0 ELSE 1 END AS bit) AS ExternalApplied
        FROM (SELECT @JobId AS JobId) AS k
        LEFT JOIN JobPortal.Application AS a ON a.JobId = k.JobId AND a.AccountId = @SeekerId
        LEFT JOIN JobPortal.ExternalApply AS x ON x.AccountId = @SeekerId AND x.JobId = k.JobId
        WHERE k.JobId IS NOT NULL;

        SELECT k.Id, k.Name FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @JobId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @JobId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @JobId ORDER BY r.SortOrder;

        INSERT INTO @Page (Seq, JobId)
        SELECT ROW_NUMBER() OVER (ORDER BY j.PublishAt DESC, j.Id DESC), j.Id
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE @JobId IS NOT NULL AND j.Id <> @JobId AND j.CategoryId = (SELECT o.CategoryId FROM JobPortal.Job AS o WHERE o.Id = @JobId)
        ORDER BY j.PublishAt DESC, j.Id DESC
        OFFSET 0 ROWS FETCH NEXT @SimilarMax ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        IF @JobId IS NOT NULL        -- Recently Viewed: this job becomes the newest; rows beyond the newest @RecentMax are deleted in the same statement
            MERGE JobPortal.JobView WITH (HOLDLOCK) AS t
            USING (SELECT r.JobId, r.ViewedAt, ROW_NUMBER() OVER (ORDER BY r.ViewedAt DESC, r.JobId DESC) AS Rn
                   FROM (SELECT w.JobId, w.ViewedAt FROM JobPortal.JobView AS w WHERE w.AccountId = @SeekerId AND w.JobId <> @JobId
                         UNION ALL
                         SELECT @JobId, @Now) AS r) AS s
            ON t.AccountId = @SeekerId AND t.JobId = s.JobId
            WHEN MATCHED AND s.Rn > @RecentMax THEN DELETE
            WHEN MATCHED AND s.JobId = @JobId THEN UPDATE SET ViewedAt = @Now
            WHEN NOT MATCHED BY TARGET THEN INSERT (AccountId, JobId, ViewedAt) VALUES (@SeekerId, s.JobId, s.ViewedAt);
    END
    ELSE IF @ActionId = 4        -- the employer page: only while the unit has a job the seeker may see
    BEGIN
        DECLARE @NewestName nvarchar(250);
        SELECT TOP (1) @NewestName = j.HiringName
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId
        ORDER BY CASE WHEN j.HiringKind = j.OwnerKind AND j.HiringId = j.OwnerId THEN 0 ELSE 1 END, j.PublishAt DESC, j.Id DESC;

        SELECT CAST(@UnitKind AS int) AS UnitKind, @UnitId AS UnitId,
               ISNULL(CASE @UnitKind WHEN 1 THEN d.Name WHEN 2 THEN p.Name WHEN 3 THEN sc.Name END, @NewestName) AS Name,
               e.About, e.Website, CAST(CASE WHEN e.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM (SELECT 1 AS One) AS k
        LEFT JOIN JobPortal.PlaceDiocese AS d ON @UnitKind = 1 AND d.Id = @UnitId
        LEFT JOIN JobPortal.PlaceParish AS p ON @UnitKind = 2 AND p.Id = @UnitId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON @UnitKind = 3 AND sc.Id = @UnitId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = @UnitKind AND e.UnitId = @UnitId
        WHERE @NewestName IS NOT NULL;
    END
    ELSE IF @ActionId = 5        -- the jobs of an employer the seeker may see: one page, newest first, then the total count
    BEGIN
        INSERT INTO @Hit (JobId, PublishAt, ClosingDate, Title)
        SELECT j.Id, j.PublishAt, j.ClosingDate, j.Title
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId;

        INSERT INTO @Page (Seq, JobId)
        SELECT x.Seq, x.JobId
        FROM (SELECT h.JobId, ROW_NUMBER() OVER (ORDER BY h.PublishAt DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;
    END
    ELSE IF @ActionId = 6        -- the stored files of a visible job
    BEGIN
        SELECT j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE v.JobId = @Id;
    END
    ELSE IF @ActionId = 7        -- the employer's logo: only while the unit has a job the seeker may see
    BEGIN
        SELECT e.LogoFileName
        FROM (SELECT 1 AS One) AS k
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = @UnitKind AND e.UnitId = @UnitId
        WHERE EXISTS (SELECT 1
                      FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
                      JOIN JobPortal.Job AS j ON j.Id = v.JobId
                      WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobSearch_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Job_Manage
    @ActionId                int,
    @AccountId               int,
    @Id                      int            = NULL,
    @HiringKind              tinyint        = NULL,
    @HiringId                int            = NULL,
    @CuriaOffice             nvarchar(150)  = NULL,
    @Title                   nvarchar(150)  = NULL,
    @CategoryId              int            = NULL,
    @EmploymentTypeId        tinyint        = NULL,
    @Openings                smallint       = NULL,
    @AboutRole               nvarchar(max)  = NULL,
    @Responsibilities        nvarchar(max)  = NULL,
    @RequiredQualifications  nvarchar(max)  = NULL,
    @PreferredQualifications nvarchar(max)  = NULL,
    @Benefits                nvarchar(max)  = NULL,
    @ExperienceLevelId       tinyint        = NULL,
    @EducationLevelId        tinyint        = NULL,
    @WorkplaceTypeId         tinyint        = NULL,
    @Location                nvarchar(200)  = NULL,
    @SalaryFrom              decimal(18, 2) = NULL,
    @SalaryTo                decimal(18, 2) = NULL,
    @CurrencyCode            char(3)        = NULL,
    @SalaryPer               tinyint        = NULL,
    @ShowSalary              bit            = NULL,
    @StartDate               date           = NULL,
    @ClosingDate             date           = NULL,
    @ContactName             nvarchar(100)  = NULL,
    @ContactEmail            nvarchar(255)  = NULL,
    @ContactPhone            nvarchar(20)   = NULL,
    @ApplyMethod             tinyint        = NULL,
    @ApplyUrl                nvarchar(500)  = NULL,
    @ResumeMode              tinyint        = NULL,
    @CoverLetterMode         tinyint        = NULL,
    @SkillIds                nvarchar(max)  = NULL,
    @Languages               nvarchar(max)  = NULL,
    @Requirements            nvarchar(max)  = NULL,
    @PublishAt               datetime2(3)   = NULL,
    @FileName                nvarchar(100)  = NULL,
    @FileTitle               nvarchar(150)  = NULL,
    @State                   tinyint        = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  varchar(50)    = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @HiringName nvarchar(250), @Status tinyint, @OldClosing date, @OldPublishAt datetime2(3), @NewId int,
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150), @JobHiringKind tinyint, @JobHiringId int, @JobCategoryId int,
            @SkillsMax int = 20,                 -- skills of one job (API JobLimits.SkillsMax)
            @SkillIdsMaxLength int = 1000,       -- characters of @SkillIds: far above 20 ids, refused before any ISJSON or OPENJSON (698)
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    DECLARE @SkillId TABLE (Position int NOT NULL PRIMARY KEY, SkillId int NULL);
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9, 10, 11) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- insert or update: the hiring unit and the lookups are checked first
    BEGIN
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @HiringKind AND HiringId = @HiringId;
        IF @HiringName IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory WHERE Id = @CategoryId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType WHERE Id = @EmploymentTypeId)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType WHERE Id = @WorkplaceTypeId)
           OR (@ExperienceLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.ExperienceLevel WHERE Id = @ExperienceLevelId))
           OR (@EducationLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel WHERE Id = @EducationLevelId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        -- the skill ids (698): the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF DATALENGTH(@SkillIds) / 2 > @SkillIdsMaxLength
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        IF @SkillIds IS NOT NULL AND (ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'[')        -- not a JSON array
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        INSERT INTO @SkillId (Position, SkillId)
        SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j;
        IF (SELECT COUNT(1) FROM @SkillId) > @SkillsMax
           OR EXISTS (SELECT 1 FROM @SkillId WHERE SkillId IS NULL OR SkillId <= 0)        -- not a whole number above 0
           OR EXISTS (SELECT 1 FROM @SkillId GROUP BY SkillId HAVING COUNT(1) > 1)          -- a repeat
           -- an insert takes active skills only; an update may also keep an inactive skill the job already has (checked under the Job row lock below)
           OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @SkillId AS x WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        SET @CuriaOffice = CASE WHEN @UnitKind = 1 THEN @CuriaOffice END;        -- a Curia office belongs to a diocese job only
        SET @ApplyUrl = CASE WHEN @ApplyMethod = 2 THEN @ApplyUrl END;
    END

    IF @ActionId = 1        -- insert a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            VALUES (@UnitKind, @UnitId, @HiringKind, @HiringId, @HiringName, @CuriaOffice, @Title, @CategoryId, @EmploymentTypeId, @Openings, @AboutRole,
                    @Responsibilities, @RequiredQualifications, @PreferredQualifications, @Benefits, @ExperienceLevelId, @EducationLevelId, @WorkplaceTypeId,
                    @Location, @SalaryFrom, @SalaryTo, ISNULL(@CurrencyCode, 'USD'), @SalaryPer, ISNULL(@ShowSalary, 0), @StartDate, @ClosingDate, @ContactName,
                    @ContactEmail, @ContactPhone, @ApplyMethod, @ApplyUrl, @ResumeMode, @CoverLetterMode, @AccountId);
            SET @NewId = SCOPE_IDENTITY();
            EXEC JobPortal.usp_Job_SaveLists @Id = @NewId, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            -- the default audience (JP2, 696): a diocese job its diocese, a parish job its parish; an organization has no place
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, CAST(CASE @UnitKind WHEN 1 THEN 1 ELSE 3 END AS tinyint), @UnitId WHERE @UnitKind IN (1, 2);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update a Draft, Scheduled or Open job (915: a Scheduled job's closing date not before its publish date, else -5)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldPublishAt = PublishAt FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result;
                RETURN;
            END
            -- 915: a Scheduled job (published, not yet live) may not close before the day it goes live, the same rule as publish (6, -5)
            IF @Status = 2 AND @OldPublishAt > @Now AND @ClosingDate < CAST(@OldPublishAt AS date)
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -5 AS Result;
                RETURN;
            END
            -- every skill is active, or one the job already has (an inactive skill is kept on edit, never added) (698)
            IF EXISTS (SELECT 1 FROM @SkillId AS x
                       WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)
                         AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill AS s WHERE s.JobId = @Id AND s.SkillId = x.SkillId))
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET HiringKind = @HiringKind, HiringId = @HiringId, HiringName = @HiringName, CuriaOffice = @CuriaOffice, Title = @Title, CategoryId = @CategoryId,
                EmploymentTypeId = @EmploymentTypeId, Openings = @Openings, AboutRole = @AboutRole, Responsibilities = @Responsibilities,
                RequiredQualifications = @RequiredQualifications, PreferredQualifications = @PreferredQualifications, Benefits = @Benefits,
                ExperienceLevelId = @ExperienceLevelId, EducationLevelId = @EducationLevelId, WorkplaceTypeId = @WorkplaceTypeId, Location = @Location,
                SalaryFrom = @SalaryFrom, SalaryTo = @SalaryTo, CurrencyCode = ISNULL(@CurrencyCode, 'USD'), SalaryPer = @SalaryPer, ShowSalary = ISNULL(@ShowSalary, 0),
                StartDate = @StartDate, ClosingDate = @ClosingDate, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
                ApplyMethod = @ApplyMethod, ApplyUrl = @ApplyUrl, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            EXEC JobPortal.usp_Job_SaveLists @Id = @Id, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete a Draft (soft); the API removes its files
    BEGIN
        UPDATE JobPortal.Job
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now, @OldFile = CoverFileName, @OldFile2 = DescriptionFileName, @Status = Status
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0 AND Status = 1;

        IF @@ROWCOUNT = 1
            SELECT 1 AS Result, @OldFile AS CoverFileName, @OldFile2 AS DescriptionFileName;
        ELSE
            SELECT CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0) THEN -4 ELSE -1 END AS Result,
                   CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName;
    END
    ELSE IF @ActionId = 4        -- one job with its lists
    BEGIN
        SELECT @NewId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id, j.HiringKind, j.HiringId, j.HiringName, j.CuriaOffice, j.Title, j.CategoryId, c.Name AS CategoryName, j.EmploymentTypeId,
               et.Name AS EmploymentTypeName, j.Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               j.ExperienceLevelId, el.Name AS ExperienceLevelName, j.EducationLevelId, ed.Name AS EducationLevelName, j.WorkplaceTypeId, wt.Name AS WorkplaceTypeName,
               j.Location, j.SalaryFrom, j.SalaryTo, j.CurrencyCode, j.SalaryPer, j.ShowSalary, j.StartDate, j.ClosingDate, j.PublishAt, j.Status,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State,
               j.ClosedAt, j.ContactName, j.ContactEmail, j.ContactPhone, j.ApplyMethod, j.ApplyUrl, j.ResumeMode, j.CoverLetterMode, j.ExternalClickCount,
               j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle, e.LogoFileName AS EmployerLogoFileName,
               TRIM(CONCAT(a.FirstName, N' ', a.LastName)) AS PostedByName, j.CreatedAt, j.UpdatedAt
        FROM JobPortal.Job AS j
        JOIN JobPortal.JobCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        JOIN JobPortal.Account AS a ON a.Id = j.CreatedBy
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @NewId;

        SELECT k.Id, k.Name, k.IsActive FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @NewId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @NewId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @NewId ORDER BY r.SortOrder;
    END
    ELSE IF @ActionId = 5        -- My Jobs: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;        -- anywhere in the text (914)

        SELECT j.Id, j.Title, j.HiringName, et.Name AS EmploymentTypeName, j.Location, j.ApplyMethod, st.State, j.ClosingDate, j.PublishAt, j.CreatedAt,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern)        -- 914
          AND (@State IS NULL OR st.State = @State)
        ORDER BY CASE WHEN @SortBy = 'Title' AND @SortDescending = 0 THEN j.Title END ASC,
                 CASE WHEN @SortBy = 'Title' AND @SortDescending = 1 THEN j.Title END DESC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 0 THEN j.ClosingDate END ASC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 1 THEN j.ClosingDate END DESC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 0 THEN st.State END ASC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 1 THEN st.State END DESC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 0 THEN j.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 1 THEN j.CreatedAt END DESC,
                 j.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern)        -- 914
          AND (@State IS NULL OR st.State = @State)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7, 8)        -- 6 publish or re-schedule, 7 close, 8 reopen
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldClosing = ClosingDate, @OldPublishAt = PublishAt, @JobHiringKind = HiringKind, @JobHiringId = HiringId,
                   @JobCategoryId = CategoryId
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            SET @PublishAt = CASE WHEN @PublishAt IS NULL OR @PublishAt < @Now THEN @Now ELSE @PublishAt END;

            DECLARE @Refusal int =
                CASE WHEN @Status IS NULL THEN -1
                     -- publish: a Draft, or a Scheduled job (published, not yet live, not closed)
                     WHEN @ActionId = 6 AND NOT (@Status = 1 OR (@Status = 2 AND @OldPublishAt > @Now AND @OldClosing >= @Today)) THEN -4
                     WHEN @ActionId = 6 AND (@OldClosing < @Today OR @OldClosing < CAST(@PublishAt AS date)) THEN -5
                     -- close: a Scheduled or Open job
                     WHEN @ActionId = 7 AND NOT (@Status = 2 AND @OldClosing >= @Today) THEN -4
                     -- reopen: a Closed job (by hand or by its date), with a new closing date not passed
                     WHEN @ActionId = 8 AND NOT (@Status = 3 OR (@Status = 2 AND @OldClosing < @Today)) THEN -4
                     WHEN @ActionId = 8 AND (@ClosingDate IS NULL OR @ClosingDate < @Today) THEN -5
                     -- publish and reopen make the job live: the hiring unit must still be the poster's (a sponsorship may have ended) and the category active
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId) THEN -3
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
                     -- publish and reopen need an audience (JP2, 696): nobody would see a job without one
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience WHERE JobId = @Id) THEN -9
                     -- and every stored place must still be one the poster may choose and live (697): a place deleted, or a parish moved, since the save
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId))) THEN -10
                     -- and every stored group must still be one the poster may choose (771, JP8 D8-4): a kind switched off, a ministry or congregation no longer live
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, g.GroupKind, g.GroupId))) THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET Status = CASE WHEN @ActionId = 7 THEN 3 ELSE 2 END,
                PublishAt = CASE WHEN @ActionId = 6 THEN @PublishAt ELSE PublishAt END,
                ClosedAt = CASE WHEN @ActionId = 7 THEN @Now END,
                -- 914: a job closed by hand before its closing date gets today as its closing date (My Jobs shows when it closed; Reopen asks for a new one)
                ClosingDate = CASE WHEN @ActionId = 8 THEN @ClosingDate WHEN @ActionId = 7 AND ClosingDate > @Today THEN @Today ELSE ClosingDate END,
                UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9        -- duplicate as a new Draft with its form (unlocked), without files; the title gets " (Copy)" (913)
    BEGIN
        DECLARE @QuestionMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
        SELECT @JobHiringKind = HiringKind, @JobHiringId = HiringId, @JobCategoryId = CategoryId
        FROM JobPortal.Job
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId;
        DECLARE @CopyRefusal int =
            CASE WHEN @JobHiringKind IS NULL THEN -1
                 WHEN @HiringName IS NULL THEN -3        -- the copy may only hire for a unit the poster may still act for
                 WHEN NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
            END;
        IF @CopyRefusal IS NOT NULL
        BEGIN
            SELECT @CopyRefusal AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                   CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, CreatedBy)
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, @HiringName, CuriaOffice, CONCAT(LEFT(Title, 143), N' (Copy)'), CategoryId, EmploymentTypeId, Openings, AboutRole,
                   Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                   Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                   ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, @AccountId
            FROM JobPortal.Job
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                       CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
                RETURN;
            END

            SET @NewId = SCOPE_IDENTITY();
            -- the active skills only (698): a skill no longer listed stays on the source job but is not copied
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
            SELECT @NewId, s.SkillId, CAST(ROW_NUMBER() OVER (ORDER BY s.SortOrder, s.SkillId) AS tinyint)
            FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId AND k.IsActive = 1
            WHERE s.JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            -- the audience (JP2, 696): the places that are still allowed and live (697); OpenToMovers was copied with the job row
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, au.PlaceKind, au.PlaceId FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId));
            -- the groups (778): EVERY group of the source, unchanged. Groups only narrow, so a copy that lost a group would be seen by more people than the
            -- source (one that lost all would go to everyone in its places). A group that no longer passes fn_AudienceGroupAllowed stays on the Draft; publish
            -- refuses it (-11) until the poster changes Who Can See It
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @NewId, g.GroupKind, g.GroupId FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id;
            -- the application form (JP1b): the questions, then their options through the old-to-new question map; FormLockedAt stays NULL on the copy
            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Id, SortOrder, Kind, Text, HelpText, IsRequired FROM JobPortal.JobQuestion WHERE JobId = @Id) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@NewId, s.SortOrder, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Id, inserted.Id INTO @QuestionMap (OldId, NewId);
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT m.NewId, o.SortOrder, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @QuestionMap AS m ON m.OldId = o.QuestionId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CoverFileName, DescriptionFileName, DescriptionFileTitle FROM JobPortal.Job WHERE Id = @Id;
    END
    ELSE IF @ActionId IN (10, 11)        -- 10 cover photo, 11 job-description file
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldFile = CASE WHEN @ActionId = 10 THEN CoverFileName ELSE DescriptionFileName END, @Status = Status, @OldClosing = ClosingDate
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3 OR (@Status = 2 AND @OldClosing < @Today)        -- a Closed job (by hand or by its date) keeps its files
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            IF @ActionId = 10
                UPDATE JobPortal.Job SET CoverFileName = @FileName, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            ELSE
                UPDATE JobPortal.Job SET DescriptionFileName = @FileName, DescriptionFileTitle = CASE WHEN @FileName IS NULL THEN NULL ELSE @FileTitle END,
                                         UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 12        -- the options of the job form
    BEGIN
        SELECT HiringKind, HiringId, HiringName, DefaultLocation FROM JobPortal.fn_PosterHiringUnit(@AccountId) ORDER BY SortGroup, HiringName, HiringId;
        SELECT Id, Name FROM JobPortal.JobCategory WHERE IsActive = 1 ORDER BY SortOrder, Name;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.ExperienceLevel ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EducationLevel ORDER BY SortOrder;
        SELECT Id, Name FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Name, Id;        -- the fixed skill list (698), about 150 rows
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Notice_Manage
    @ActionId   int,
    @AccountId  int,
    @Id         bigint = NULL,
    @UnreadOnly bit    = NULL,
    @PageNumber int    = 1,
    @PageSize   int    = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Current int, @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @Current = c.AccountId FROM JobPortal.fn_AccountCurrent() AS c WHERE c.AccountId = @AccountId;
    SET @UnreadOnly = ISNULL(@UnreadOnly, 0);

    IF @ActionId = 1        -- mark one read
    BEGIN
        IF @Current IS NULL
            SELECT -2 AS Result;
        ELSE
        BEGIN
            UPDATE JobPortal.Notice SET ReadAt = ISNULL(ReadAt, @Now) WHERE Id = @Id AND AccountId = @Current;
            SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -1 END AS Result;
        END
    END
    ELSE IF @ActionId = 2        -- mark all read
    BEGIN
        IF @Current IS NULL
            SELECT -2 AS Result;
        ELSE
        BEGIN
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @Current AND ReadAt IS NULL;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 3        -- the unread count
        SELECT CASE WHEN @Current IS NULL THEN -2 ELSE 1 END AS Result,
               (SELECT COUNT(1) FROM JobPortal.Notice AS n WHERE n.AccountId = @Current AND n.ReadAt IS NULL) AS [Count];
    ELSE IF @ActionId = 4        -- one page: Result, the page, the total
    BEGIN
        SELECT CASE WHEN @Current IS NULL THEN -2 ELSE 1 END AS Result;

        SELECT n.Id, CAST(n.Kind AS int) AS Kind, n.JobId, n.ApplicationId, n.InterviewId, n.JobAlertId, CAST(n.Status AS int) AS Status, n.[Count], n.CreatedAt,
               CAST(CASE WHEN n.ReadAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead,
               ISNULL(j.Title, N'') AS JobTitle, ISNULL(j.HiringName, N'') AS HiringName, ISNULL(a.ApplicantName, N'') AS ApplicantName,
               CAST(CASE WHEN a.AccountId = n.AccountId THEN 1 ELSE 0 END AS bit) AS IsApplicantSide, ISNULL(ja.Name, N'') AS AlertName
        FROM JobPortal.Notice AS n
        LEFT JOIN JobPortal.Job AS j ON j.Id = n.JobId
        LEFT JOIN JobPortal.Application AS a ON a.Id = n.ApplicationId
        LEFT JOIN JobPortal.JobAlert AS ja ON ja.Id = n.JobAlertId
        WHERE n.AccountId = @Current AND (@UnreadOnly = 0 OR n.ReadAt IS NULL)
        ORDER BY n.CreatedAt DESC, n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM JobPortal.Notice AS n WHERE n.AccountId = @Current AND (@UnreadOnly = 0 OR n.ReadAt IS NULL);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Notice_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Preference_Manage
    @ActionId          int,
    @AccountId         int,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @Places            nvarchar(max) = NULL,
    @OpenToWork        bit           = NULL,
    @PlaceKind         tinyint       = NULL,
    @DioceseId         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @IsAdult bit, @Invalid bit = 0, @Lookup bit = 0, @Locked int,
            @IdsMaxLength int = 1000,            -- characters of each id list: far above the 6 employment and 3 workplace types
            @PlacesMaxLength int = 2000,         -- characters of @Places: far above 5 places of the longest form
            @PlacesMax int = 5,                  -- API PreferenceLimits.PlacesMax (JP-D12)
            @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @SeekerId = AccountId, @IsAdult = IsAdult FROM JobPortal.fn_SeekerAccount(@AccountId);

    DECLARE @EmploymentType TABLE (Position int NOT NULL PRIMARY KEY, TypeId int NULL);
    DECLARE @WorkplaceType TABLE (Position int NOT NULL PRIMARY KEY, TypeId int NULL);
    DECLARE @Place TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Kind int NULL, PlaceId int NULL);

    IF @ActionId = 1        -- the preferences and their options
    BEGIN
        SELECT CAST(CASE WHEN p.OpenToWork = 1 AND s.IsAdult = 1 THEN 1 ELSE 0 END AS bit) AS OpenToWork, s.IsAdult
        FROM JobPortal.fn_SeekerAccount(@SeekerId) AS s
        LEFT JOIN JobPortal.Preference AS p ON p.AccountId = s.AccountId;

        SELECT CAST(e.EmploymentTypeId AS int) AS Id FROM JobPortal.PreferenceEmploymentType AS e WHERE e.AccountId = @SeekerId ORDER BY e.EmploymentTypeId;
        SELECT CAST(w.WorkplaceTypeId AS int) AS Id FROM JobPortal.PreferenceWorkplaceType AS w WHERE w.AccountId = @SeekerId ORDER BY w.WorkplaceTypeId;

        SELECT CAST(pp.PlaceKind AS int) AS Kind, pp.PlaceId AS Id,
               CAST(CASE pp.PlaceKind WHEN 1 THEN d.Name WHEN 3 THEN p.Name ELSE sc.Name END AS nvarchar(250)) AS Name,
               CAST(CASE pp.PlaceKind WHEN 3 THEN pd.Name WHEN 4 THEN NULLIF(CONCAT_WS(N', ', sp.Name, pd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.PreferencePlace AS pp
        LEFT JOIN JobPortal.PlaceDiocese AS d ON pp.PlaceKind = 1 AND d.Id = pp.PlaceId
        LEFT JOIN JobPortal.PlaceParish AS p ON pp.PlaceKind = 3 AND p.Id = pp.PlaceId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON pp.PlaceKind = 4 AND sc.Id = pp.PlaceId
        LEFT JOIN JobPortal.PlaceParish AS sp ON sp.Id = sc.ParishId
        LEFT JOIN JobPortal.PlaceDiocese AS pd ON pd.Id = COALESCE(p.DioceseId, sc.DioceseId)
        WHERE pp.AccountId = @SeekerId
        ORDER BY pp.PlaceKind, Name, pp.PlaceId;

        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
    END
    ELSE IF @ActionId = 2        -- save the whole set
    BEGIN
        IF @SeekerId IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- the lengths first, each in its own IF, before ISJSON or OPENJSON read the text
        IF @EmploymentTypeIds IS NULL OR @WorkplaceTypeIds IS NULL OR @Places IS NULL
            SET @Invalid = 1;
        ELSE IF DATALENGTH(@EmploymentTypeIds) / 2 > @IdsMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @IdsMaxLength OR DATALENGTH(@Places) / 2 > @PlacesMaxLength
            SET @Invalid = 1;
        ELSE IF ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'[' OR ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['
                OR ISJSON(@Places) = 0 OR LEFT(LTRIM(@Places), 1) <> N'['
            SET @Invalid = 1;

        IF @Invalid = 0
        BEGIN
            INSERT INTO @EmploymentType (Position, TypeId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@EmploymentTypeIds) AS j;
            INSERT INTO @WorkplaceType (Position, TypeId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@WorkplaceTypeIds) AS j;
            INSERT INTO @Place (Position, IsObject, Kind, PlaceId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Places) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.Kind', IdText nvarchar(max) N'$.Id') AS x;

            IF EXISTS (SELECT 1 FROM @EmploymentType WHERE TypeId IS NULL) OR EXISTS (SELECT 1 FROM @EmploymentType GROUP BY TypeId HAVING COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @WorkplaceType WHERE TypeId IS NULL) OR EXISTS (SELECT 1 FROM @WorkplaceType GROUP BY TypeId HAVING COUNT(1) > 1)
               OR (SELECT COUNT(1) FROM @Place) > @PlacesMax
               OR EXISTS (SELECT 1 FROM @Place WHERE IsObject = 0 OR Kind IS NULL OR Kind NOT IN (1, 3, 4) OR PlaceId IS NULL OR PlaceId <= 0)
               OR EXISTS (SELECT 1 FROM @Place GROUP BY Kind, PlaceId HAVING COUNT(1) > 1)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @EmploymentType AS t WHERE NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS e WHERE e.Id = t.TypeId))
                 OR EXISTS (SELECT 1 FROM @WorkplaceType AS t WHERE NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS w WHERE w.Id = t.TypeId))
                 -- every place is live: the JP2 rule of a place any poster may choose (UnitKind 1, a Diocese Poster: any live place; JP11), script 697
                 OR EXISTS (SELECT 1 FROM @Place AS pl WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(1, NULL, CAST(pl.Kind AS tinyint), pl.PlaceId)))
                SET @Lookup = 1;
        END

        IF @Invalid = 1 OR @Lookup = 1 OR (ISNULL(@OpenToWork, 0) = 1 AND @IsAdult = 0)
        BEGIN
            SELECT CASE WHEN @Invalid = 1 THEN -3 WHEN @Lookup = 1 THEN -4 ELSE -6 END AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = AccountId FROM JobPortal.Preference WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = @SeekerId;        -- one save of a set at a time
            IF @Locked IS NULL
                INSERT INTO JobPortal.Preference (AccountId, OpenToWork) VALUES (@SeekerId, ISNULL(@OpenToWork, 0));
            ELSE
                UPDATE JobPortal.Preference SET OpenToWork = ISNULL(@OpenToWork, 0), UpdatedAt = @Now WHERE AccountId = @SeekerId;

            DELETE FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) SELECT @SeekerId, CAST(TypeId AS tinyint) FROM @EmploymentType;
            DELETE FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) SELECT @SeekerId, CAST(TypeId AS tinyint) FROM @WorkplaceType;
            DELETE FROM JobPortal.PreferencePlace WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) SELECT @SeekerId, CAST(Kind AS tinyint), PlaceId FROM @Place;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- the place picker: one page of live places, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @SeekerId IS NOT NULL AND @PlaceKind = 1        -- dioceses (UX_Diocese_Name)
        BEGIN
            SELECT CAST(1 AS int) AS Kind, d.Id, d.Name, CAST(NULL AS nvarchar(500)) AS ParentName
            FROM JobPortal.PlaceDiocese AS d
            WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern)
            ORDER BY d.Name, d.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) FROM JobPortal.PlaceDiocese AS d WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern) OPTION (RECOMPILE);
        END
        ELSE IF @SeekerId IS NOT NULL AND @PlaceKind = 3        -- main parishes of live dioceses, the diocese as the parent
        BEGIN
            WITH Page AS
            (
                SELECT p.Id, p.Name, p.DioceseId
                FROM JobPortal.PlaceParish AS p
                WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
                  AND EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
                ORDER BY p.Name, p.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT CAST(3 AS int) AS Kind, pg.Id, pg.Name, CAST(d.Name AS nvarchar(500)) AS ParentName
            FROM Page AS pg
            JOIN JobPortal.PlaceDiocese AS d ON d.Id = pg.DioceseId
            ORDER BY pg.Name, pg.Id
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM JobPortal.PlaceParish AS p
            WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
              AND EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
            OPTION (RECOMPILE);
        END
        ELSE IF @SeekerId IS NOT NULL AND @PlaceKind = 4        -- schools (JP11), "parish, diocese" as the parent
        BEGIN
            WITH Page AS
            (
                SELECT sc.Id, sc.Name, sc.ParishId, sc.DioceseId
                FROM JobPortal.PlaceSchool AS sc
                WHERE sc.IsDeleted = 0 AND (@DioceseId IS NULL OR sc.DioceseId = @DioceseId) AND (@Pattern IS NULL OR sc.Name LIKE @Pattern)
                  AND NOT EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = sc.DioceseId AND d.IsDeleted = 1)
                ORDER BY sc.Name, sc.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT CAST(4 AS int) AS Kind, pg.Id, pg.Name, CAST(NULLIF(CONCAT_WS(N', ', p.Name, d.Name), N'') AS nvarchar(500)) AS ParentName
            FROM Page AS pg
            LEFT JOIN JobPortal.PlaceParish AS p ON p.Id = pg.ParishId
            LEFT JOIN JobPortal.PlaceDiocese AS d ON d.Id = pg.DioceseId
            ORDER BY pg.Name, pg.Id
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM JobPortal.PlaceSchool AS sc
            WHERE sc.IsDeleted = 0 AND (@DioceseId IS NULL OR sc.DioceseId = @DioceseId) AND (@Pattern IS NULL OR sc.Name LIKE @Pattern)
              AND NOT EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = sc.DioceseId AND d.IsDeleted = 1)
            OPTION (RECOMPILE);
        END
        ELSE        -- not a current Job Seeker, or another kind: an empty page
        BEGIN
            SELECT CAST(NULL AS int) AS Kind, CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(500)) AS ParentName WHERE 1 = 0;
            SELECT 0;
        END
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Preference_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Profile_Manage
    @ActionId  int,
    @AccountId int,
    @Headline  nvarchar(max) = NULL,
    @About     nvarchar(max) = NULL,
    @Items     nvarchar(max) = NULL,
    @SkillIds  nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Invalid bit = 0, @Lookup bit = 0, @Locked int,
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',        -- the characters a text is trimmed of (as ConversionHelper.TrimSqlWhitespace)
            @ItemsMaxLength int = 1000000,       -- characters of @Items, refused before any ISJSON or OPENJSON
            @SkillIdsMaxLength int = 2000,       -- characters of @SkillIds: far above 50 ids
            @ExperiencesMax int = 20,            -- API ProfileLimits.ExperiencesMax
            @EducationMax int = 10,              -- API ProfileLimits.EducationMax
            @CertificationsMax int = 20,         -- API ProfileLimits.CertificationsMax
            @SkillsMax int = 50,                 -- API ProfileLimits.SkillsMax
            @LanguagesMax int = 10,              -- API ProfileLimits.LanguagesMax
            @BadgesMax int = 100,                -- API ProfileLimits.BadgesMax
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @MaxYear int = YEAR(@Today) + 10;
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    DECLARE @Experience TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Title nvarchar(max) NULL, Organization nvarchar(max) NULL,
                               Location nvarchar(max) NULL, StartText nvarchar(max) NULL, EndText nvarchar(max) NULL, Description nvarchar(max) NULL);
    DECLARE @Education TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, School nvarchar(max) NULL, Qualification nvarchar(max) NULL,
                              Field nvarchar(max) NULL, LevelText nvarchar(max) NULL, StartText nvarchar(max) NULL, EndText nvarchar(max) NULL);
    DECLARE @Certification TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Name nvarchar(max) NULL, Issuer nvarchar(max) NULL,
                                  IssuedText nvarchar(max) NULL, ExpiresText nvarchar(max) NULL, Link nvarchar(max) NULL, Description nvarchar(max) NULL);
    DECLARE @Skill TABLE (Position int NOT NULL PRIMARY KEY, SkillId int NULL);
    DECLARE @Language TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Name nvarchar(max) NULL, LevelText nvarchar(max) NULL);
    DECLARE @Badge TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, KindText nvarchar(max) NULL, SourceText nvarchar(max) NULL, ShownText nvarchar(max) NULL);

    IF @ActionId = 1        -- my profile: nine result sets, empty when the account is not a current Job Seeker
    BEGIN
        SELECT c.FirstName, c.LastName, c.Email, c.DioceseName, c.ParishName, c.OrganizationName, c.IsAdult
        FROM JobPortal.fn_AccountCurrent() AS c
        WHERE c.AccountId = @SeekerId;

        SELECT p.Headline, p.About FROM JobPortal.Profile AS p WHERE p.AccountId = @SeekerId;

        SELECT e.Title, e.Organization, e.Location, CONVERT(char(10), e.StartMonth, 23) AS StartMonth, CONVERT(char(10), e.EndMonth, 23) AS EndMonth, e.Description
        FROM JobPortal.ProfileExperience AS e
        WHERE e.AccountId = @SeekerId
        ORDER BY e.SortOrder;

        SELECT ed.School, ed.Qualification, ed.Field, CAST(ed.EducationLevelId AS int) AS EducationLevelId, l.Name AS EducationLevelName,
               CAST(ed.StartYear AS int) AS StartYear, CAST(ed.EndYear AS int) AS EndYear
        FROM JobPortal.ProfileEducation AS ed
        LEFT JOIN JobPortal.EducationLevel AS l ON l.Id = ed.EducationLevelId
        WHERE ed.AccountId = @SeekerId
        ORDER BY ed.SortOrder;

        SELECT c.Name, c.Issuer, CONVERT(char(10), c.IssuedMonth, 23) AS IssuedMonth, CONVERT(char(10), c.ExpiresMonth, 23) AS ExpiresMonth, c.Link, c.Description
        FROM JobPortal.ProfileCertification AS c
        WHERE c.AccountId = @SeekerId
        ORDER BY c.SortOrder;

        SELECT k.Id, k.Name, k.IsActive
        FROM JobPortal.ProfileSkill AS s
        JOIN JobPortal.Skill AS k ON k.Id = s.SkillId
        WHERE s.AccountId = @SeekerId
        ORDER BY s.SortOrder, k.Name;

        SELECT pl.Name, CAST(pl.LevelId AS int) AS LevelId, ll.Name AS LevelName
        FROM JobPortal.ProfileLanguage AS pl
        JOIN JobPortal.LanguageLevel AS ll ON ll.Id = pl.LevelId
        WHERE pl.AccountId = @SeekerId
        ORDER BY pl.SortOrder;

        SELECT CAST(b.Kind AS int) AS Kind, b.SourceId, b.Label, CAST(ISNULL(pb.IsShown, 0) AS bit) AS IsShown
        FROM JobPortal.fn_AccountBadge(@SeekerId) AS b
        LEFT JOIN JobPortal.ProfileBadge AS pb ON pb.AccountId = @SeekerId AND pb.Kind = b.Kind AND pb.SourceId = b.SourceId
        ORDER BY b.Kind, b.Label, b.SourceId;

        SELECT c.Code, CAST(c.IsDone AS bit) AS IsDone
        FROM (SELECT @SeekerId AS AccountId) AS s
        CROSS APPLY (VALUES
            (1, N'headline', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.Headline IS NOT NULL) THEN 1 ELSE 0 END),
            (2, N'about', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.About IS NOT NULL) THEN 1 ELSE 0 END),
            (3, N'experience', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (4, N'education', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileEducation AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (5, N'skills', CASE WHEN (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS k WHERE k.AccountId = s.AccountId) >= 3 THEN 1 ELSE 0 END),
            (6, N'languages', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileLanguage AS l WHERE l.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (7, N'resume', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume AS r WHERE r.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (8, N'preferences', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Preference AS p WHERE p.AccountId = s.AccountId) THEN 1 ELSE 0 END)
        ) AS c (SortOrder, Code, IsDone)
        WHERE s.AccountId IS NOT NULL
        ORDER BY c.SortOrder;
    END
    ELSE IF @ActionId = 2        -- the options of the profile form
    BEGIN
        SELECT k.Id, k.Name FROM JobPortal.Skill AS k WHERE k.IsActive = 1 AND @SeekerId IS NOT NULL ORDER BY k.Name, k.Id;
        SELECT CAST(l.Id AS int) AS Id, l.Name FROM JobPortal.EducationLevel AS l WHERE @SeekerId IS NOT NULL ORDER BY l.SortOrder;
        SELECT CAST(l.Id AS int) AS Id, l.Name FROM JobPortal.LanguageLevel AS l WHERE @SeekerId IS NOT NULL ORDER BY l.SortOrder;
    END
    ELSE IF @ActionId BETWEEN 3 AND 9        -- the section saves
    BEGIN
        IF @SeekerId IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- the JSON list of a section: the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF @ActionId IN (4, 5, 6, 8, 9)
        BEGIN
            IF @Items IS NULL OR DATALENGTH(@Items) / 2 > @ItemsMaxLength
                SET @Invalid = 1;
            ELSE IF ISJSON(@Items) = 0 OR LEFT(LTRIM(@Items), 1) <> N'['
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 7
        BEGIN
            IF @SkillIds IS NULL OR DATALENGTH(@SkillIds) / 2 > @SkillIdsMaxLength
                SET @Invalid = 1;
            ELSE IF ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'['
                SET @Invalid = 1;
        END

        IF @ActionId = 3
        BEGIN
            SET @Headline = NULLIF(TRIM(@Ws FROM @Headline), N'');
            SET @About = NULLIF(TRIM(@Ws FROM @About), N'');
            IF LEN(@Headline) > 150 OR LEN(@About) > 2000
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 4 AND @Invalid = 0
        BEGIN
            INSERT INTO @Experience (Position, IsObject, Title, Organization, Location, StartText, EndText, Description)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit),
                   NULLIF(TRIM(@Ws FROM x.Title), N''), NULLIF(TRIM(@Ws FROM x.Organization), N''), NULLIF(TRIM(@Ws FROM x.Location), N''),
                   NULLIF(TRIM(@Ws FROM x.StartText), N''), NULLIF(TRIM(@Ws FROM x.EndText), N''), NULLIF(TRIM(@Ws FROM x.Description), N'')
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (Title nvarchar(max) N'$.Title', Organization nvarchar(max) N'$.Organization', Location nvarchar(max) N'$.Location',
                      StartText nvarchar(max) N'$.StartMonth', EndText nvarchar(max) N'$.EndMonth', Description nvarchar(max) N'$.Description') AS x;

            IF (SELECT COUNT(1) FROM @Experience) > @ExperiencesMax
               OR EXISTS (SELECT 1 FROM @Experience AS e
                          CROSS APPLY (SELECT TRY_CONVERT(date, e.StartText) AS StartMonth, TRY_CONVERT(date, e.EndText) AS EndMonth) AS d
                          WHERE e.IsObject = 0 OR e.Title IS NULL OR LEN(e.Title) > 150 OR e.Organization IS NULL OR LEN(e.Organization) > 150
                             OR LEN(e.Location) > 150 OR LEN(e.Description) > 2000
                             OR d.StartMonth IS NULL OR DAY(d.StartMonth) <> 1
                             OR (e.EndText IS NOT NULL AND (d.EndMonth IS NULL OR DAY(d.EndMonth) <> 1 OR d.EndMonth < d.StartMonth)))
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 5 AND @Invalid = 0
        BEGIN
            INSERT INTO @Education (Position, IsObject, School, Qualification, Field, LevelText, StartText, EndText)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit),
                   NULLIF(TRIM(@Ws FROM x.School), N''), NULLIF(TRIM(@Ws FROM x.Qualification), N''), NULLIF(TRIM(@Ws FROM x.Field), N''),
                   x.LevelText, x.StartText, x.EndText
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (School nvarchar(max) N'$.School', Qualification nvarchar(max) N'$.Qualification', Field nvarchar(max) N'$.Field',
                      LevelText nvarchar(max) N'$.EducationLevelId', StartText nvarchar(max) N'$.StartYear', EndText nvarchar(max) N'$.EndYear') AS x;

            IF (SELECT COUNT(1) FROM @Education) > @EducationMax
               OR EXISTS (SELECT 1 FROM @Education AS e
                          CROSS APPLY (SELECT TRY_CONVERT(int, e.LevelText) AS LevelId, TRY_CONVERT(int, e.StartText) AS StartYear, TRY_CONVERT(int, e.EndText) AS EndYear) AS v
                          WHERE e.IsObject = 0 OR e.School IS NULL OR LEN(e.School) > 150 OR LEN(e.Qualification) > 150 OR LEN(e.Field) > 150
                             OR (e.LevelText IS NOT NULL AND v.LevelId IS NULL)
                             OR (e.StartText IS NOT NULL AND (v.StartYear IS NULL OR v.StartYear NOT BETWEEN 1950 AND @MaxYear))
                             OR (e.EndText IS NOT NULL AND (v.EndYear IS NULL OR v.EndYear NOT BETWEEN 1950 AND @MaxYear))
                             OR v.EndYear < v.StartYear)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @Education AS e
                            WHERE e.LevelText IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel AS l WHERE l.Id = TRY_CONVERT(int, e.LevelText)))
                SET @Lookup = 1;
        END
        ELSE IF @ActionId = 6 AND @Invalid = 0
        BEGIN
            INSERT INTO @Certification (Position, IsObject, Name, Issuer, IssuedText, ExpiresText, Link, Description)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit),
                   NULLIF(TRIM(@Ws FROM x.Name), N''), NULLIF(TRIM(@Ws FROM x.Issuer), N''), NULLIF(TRIM(@Ws FROM x.IssuedText), N''),
                   NULLIF(TRIM(@Ws FROM x.ExpiresText), N''), NULLIF(TRIM(@Ws FROM x.Link), N''), NULLIF(TRIM(@Ws FROM x.Description), N'')
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (Name nvarchar(max) N'$.Name', Issuer nvarchar(max) N'$.Issuer', IssuedText nvarchar(max) N'$.IssuedMonth',
                      ExpiresText nvarchar(max) N'$.ExpiresMonth', Link nvarchar(max) N'$.Link', Description nvarchar(max) N'$.Description') AS x;

            IF (SELECT COUNT(1) FROM @Certification) > @CertificationsMax
               OR EXISTS (SELECT 1 FROM @Certification AS c
                          CROSS APPLY (SELECT TRY_CONVERT(date, c.IssuedText) AS IssuedMonth, TRY_CONVERT(date, c.ExpiresText) AS ExpiresMonth) AS d
                          WHERE c.IsObject = 0 OR c.Name IS NULL OR LEN(c.Name) > 150 OR LEN(c.Issuer) > 150 OR LEN(c.Description) > 2000
                             OR (c.IssuedText IS NOT NULL AND (d.IssuedMonth IS NULL OR DAY(d.IssuedMonth) <> 1))
                             OR (c.ExpiresText IS NOT NULL AND (d.ExpiresMonth IS NULL OR DAY(d.ExpiresMonth) <> 1))
                             OR d.ExpiresMonth < d.IssuedMonth
                             OR (c.Link IS NOT NULL AND (LEN(c.Link) > 500 OR c.Link NOT LIKE N'https://_%' OR c.Link LIKE N'%[ ' + NCHAR(9) + NCHAR(10) + NCHAR(13) + N']%')))
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 7 AND @Invalid = 0
        BEGIN
            INSERT INTO @Skill (Position, SkillId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@SkillIds) AS j;

            IF (SELECT COUNT(1) FROM @Skill) > @SkillsMax
               OR EXISTS (SELECT 1 FROM @Skill WHERE SkillId IS NULL OR SkillId <= 0)
               OR EXISTS (SELECT 1 FROM @Skill GROUP BY SkillId HAVING COUNT(1) > 1)
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 8 AND @Invalid = 0
        BEGIN
            INSERT INTO @Language (Position, IsObject, Name, LevelText)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), NULLIF(TRIM(@Ws FROM x.Name), N''), x.LevelText
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (Name nvarchar(max) N'$.Name', LevelText nvarchar(max) N'$.LevelId') AS x;

            IF (SELECT COUNT(1) FROM @Language) > @LanguagesMax
               OR EXISTS (SELECT 1 FROM @Language WHERE IsObject = 0 OR Name IS NULL OR LEN(Name) > 50 OR TRY_CONVERT(int, LevelText) IS NULL)
               OR EXISTS (SELECT 1 FROM @Language WHERE Name IS NOT NULL AND LEN(Name) <= 50 GROUP BY CAST(Name AS nvarchar(50)) HAVING COUNT(1) > 1)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @Language AS l WHERE NOT EXISTS (SELECT 1 FROM JobPortal.LanguageLevel AS ll WHERE ll.Id = TRY_CONVERT(int, l.LevelText)))
                SET @Lookup = 1;
        END
        ELSE IF @ActionId = 9 AND @Invalid = 0
        BEGIN
            INSERT INTO @Badge (Position, IsObject, KindText, SourceText, ShownText)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), x.KindText, x.SourceText, x.ShownText
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (KindText nvarchar(max) N'$.Kind', SourceText nvarchar(max) N'$.SourceId', ShownText nvarchar(max) N'$.IsShown') AS x;

            IF (SELECT COUNT(1) FROM @Badge) > @BadgesMax
               OR EXISTS (SELECT 1 FROM @Badge WHERE IsObject = 0 OR TRY_CONVERT(int, KindText) IS NULL OR TRY_CONVERT(int, SourceText) IS NULL
                                                  OR ISNULL(ShownText, N'') NOT IN (N'true', N'false'))
               OR EXISTS (SELECT 1 FROM @Badge GROUP BY TRY_CONVERT(int, KindText), TRY_CONVERT(int, SourceText) HAVING COUNT(1) > 1)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @Badge AS b
                            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AccountBadge(@SeekerId) AS f
                                              WHERE f.Kind = TRY_CONVERT(int, b.KindText) AND f.SourceId = TRY_CONVERT(int, b.SourceText)))
                SET @Lookup = 1;
        END

        IF @Invalid = 1 OR @Lookup = 1
        BEGIN
            SELECT CASE WHEN @Invalid = 1 THEN -3 ELSE -4 END AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            -- one save of a profile at a time: the profile row (or, before the first save, its key range) is locked to the end of the transaction
            SELECT @Locked = AccountId FROM JobPortal.Profile WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = @SeekerId;

            -- the skills: active, or an inactive skill the profile already has (JP1c), checked under the lock
            IF @ActionId = 7 AND EXISTS (SELECT 1 FROM @Skill AS x
                                         WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)
                                           AND NOT EXISTS (SELECT 1 FROM JobPortal.ProfileSkill AS ps WHERE ps.AccountId = @SeekerId AND ps.SkillId = x.SkillId))
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -4 AS Result;
                RETURN;
            END

            IF @Locked IS NULL
                INSERT INTO JobPortal.Profile (AccountId) VALUES (@SeekerId);

            IF @ActionId = 3
                UPDATE JobPortal.Profile SET Headline = @Headline, About = @About WHERE AccountId = @SeekerId;
            ELSE IF @ActionId = 4
            BEGIN
                DELETE FROM JobPortal.ProfileExperience WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileExperience (AccountId, SortOrder, Title, Organization, Location, StartMonth, EndMonth, Description)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY e.Position) AS tinyint), e.Title, e.Organization, e.Location,
                       TRY_CONVERT(date, e.StartText), TRY_CONVERT(date, e.EndText), e.Description
                FROM @Experience AS e;
            END
            ELSE IF @ActionId = 5
            BEGIN
                DELETE FROM JobPortal.ProfileEducation WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileEducation (AccountId, SortOrder, School, Qualification, Field, EducationLevelId, StartYear, EndYear)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY e.Position) AS tinyint), e.School, e.Qualification, e.Field,
                       TRY_CONVERT(tinyint, e.LevelText), TRY_CONVERT(smallint, e.StartText), TRY_CONVERT(smallint, e.EndText)
                FROM @Education AS e;
            END
            ELSE IF @ActionId = 6
            BEGIN
                DELETE FROM JobPortal.ProfileCertification WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileCertification (AccountId, SortOrder, Name, Issuer, IssuedMonth, ExpiresMonth, Link, Description)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY c.Position) AS tinyint), c.Name, c.Issuer, TRY_CONVERT(date, c.IssuedText),
                       TRY_CONVERT(date, c.ExpiresText), c.Link, c.Description
                FROM @Certification AS c;
            END
            ELSE IF @ActionId = 7
            BEGIN
                DELETE FROM JobPortal.ProfileSkill WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder)
                SELECT @SeekerId, s.SkillId, CAST(ROW_NUMBER() OVER (ORDER BY s.Position) AS tinyint) FROM @Skill AS s;
            END
            ELSE IF @ActionId = 8
            BEGIN
                DELETE FROM JobPortal.ProfileLanguage WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileLanguage (AccountId, SortOrder, Name, LevelId)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY l.Position) AS tinyint), l.Name, TRY_CONVERT(tinyint, l.LevelText) FROM @Language AS l;
            END
            ELSE
            BEGIN
                DELETE FROM JobPortal.ProfileBadge WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileBadge (AccountId, Kind, SourceId, IsShown)
                SELECT @SeekerId, TRY_CONVERT(tinyint, b.KindText), TRY_CONVERT(int, b.SourceText), CAST(CASE WHEN b.ShownText = N'true' THEN 1 ELSE 0 END AS bit)
                FROM @Badge AS b;
            END

            UPDATE JobPortal.Profile SET UpdatedAt = @Now WHERE AccountId = @SeekerId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Profile_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Report_Manage
    @ActionId      int,
    @AccountId     int,
    @PageNumber    int           = 1,
    @PageSize      int           = 20,
    @Search        nvarchar(100) = NULL,
    @SortBy        varchar(50)   = NULL,
    @IsExport      bit           = 0,
    @ExportMaxRows int           = 10000,     -- ReportLimits.ExportMaxRows
    @State         tinyint       = NULL,
    @PostedFrom    date          = NULL,
    @PostedTo      date          = NULL,
    @JobId         int           = NULL,
    @Status        tinyint       = NULL,
    @AppliedFrom   date          = NULL,
    @AppliedTo     date          = NULL,
    @NotQualified  bit           = NULL,
    @StartsFrom    date          = NULL,
    @StartsTo      date          = NULL,
    @Mode          tinyint       = NULL,
    @RangeMaxDays  int           = 366,       -- ReportLimits.InterviewRangeMaxDays
    @DateMin       date          = '20000101',        -- ReportLimits.DateMin
    @DateMax       date          = '21001231'         -- ReportLimits.DateMax
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @Total int, @Like nvarchar(320),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(DATEADD(HOUR, -12, @Now) AS date);        -- the earliest calendar date anywhere (692)
    DECLARE @FromAt datetime2(3), @ToEnd datetime2(3), @StartsAt datetime2(0), @StartsEnd datetime2(0);        -- Interview.StartsAt is datetime2(0)
    DECLARE @Jobs TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @JobMatch TABLE (Id int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NULL, ClosingDate date NOT NULL, Title nvarchar(150) NOT NULL, AppCount int NULL);
    DECLARE @Match TABLE (Id int NOT NULL PRIMARY KEY, At datetime2(3) NOT NULL, Name nvarchar(201) NULL, Title nvarchar(150) NULL, JobId int NOT NULL,
                          AccountId int NOT NULL);
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    IF @UnitKind IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    -- the rules of the filters, again after the validator (S2: every date within @DateMin to @DateMax)
    IF @PageNumber < 1 OR @PageSize < 1 OR @PostedFrom > @PostedTo OR @AppliedFrom > @AppliedTo
       OR @PostedFrom < @DateMin OR @PostedFrom > @DateMax OR @PostedTo < @DateMin OR @PostedTo > @DateMax
       OR @AppliedFrom < @DateMin OR @AppliedFrom > @DateMax OR @AppliedTo < @DateMin OR @AppliedTo > @DateMax
       OR @StartsFrom < @DateMin OR @StartsFrom > @DateMax OR @StartsTo < @DateMin OR @StartsTo > @DateMax
       OR (@ActionId = 3 AND (@StartsFrom IS NULL OR @StartsTo IS NULL OR @StartsFrom > @StartsTo OR DATEDIFF(DAY, @StartsFrom, @StartsTo) > @RangeMaxDays))
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    -- a job filter outside the unit (another unit's, deleted, unknown): one answer
    IF @ActionId IN (2, 3) AND @JobId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM JobPortal.Job AS j WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0)
    BEGIN
        SELECT -1 AS Result;
        RETURN;
    END

    SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
    SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

    IF @ActionId = 1        -- Job Report
    BEGIN
        SELECT @FromAt = @PostedFrom, @ToEnd = DATEADD(DAY, 1, CAST(@PostedTo AS datetime2(3)));

        INSERT INTO @JobMatch (Id, PublishAt, ClosingDate, Title)
        SELECT j.Id, j.PublishAt, j.ClosingDate, j.Title
        FROM JobPortal.Job AS j
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@State IS NULL OR st.State = @State)
          AND (@FromAt IS NULL OR (st.State <> 1 AND j.PublishAt >= @FromAt))
          AND (@ToEnd IS NULL OR (st.State <> 1 AND j.PublishAt < @ToEnd))
          AND (@Like IS NULL OR UPPER(j.Title) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
        OPTION (RECOMPILE);
        SET @Total = @@ROWCOUNT;

        IF @IsExport = 1 AND @Total > @ExportMaxRows
        BEGIN
            SELECT -4 AS Result;
            SELECT @Total AS TotalCount;
            RETURN;
        END
        IF @IsExport = 1
            SELECT @PageNumber = 1, @PageSize = CASE WHEN @Total > 0 THEN @Total ELSE 1 END;

        -- most applications: counted for the matched jobs only when that sort is asked
        IF @SortBy = '4'
            UPDATE m SET AppCount = (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.JobId = m.Id) FROM @JobMatch AS m;

        INSERT INTO @Page (Id)
        SELECT m.Id FROM @JobMatch AS m
        ORDER BY CASE WHEN @SortBy = '2' THEN m.Title END,
                 CASE WHEN @SortBy = '3' THEN m.ClosingDate END,
                 CASE WHEN @SortBy = '4' THEN m.AppCount END DESC,
                 CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3', '4') THEN CASE WHEN m.PublishAt IS NULL THEN 1 ELSE 0 END END,
                 CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3', '4') THEN m.PublishAt END DESC,
                 m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT 1 AS Result;

        SELECT j.Id AS JobId, j.Title, j.HiringName,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS int) AS State,
               j.PublishAt, j.ClosingDate, CAST(j.Openings AS int) AS Openings,
               ISNULL(c.Applied, 0) AS Applied, ISNULL(c.Shortlisted, 0) AS Shortlisted, ISNULL(c.Selected, 0) AS Selected, ISNULL(c.NotSelected, 0) AS NotSelected,
               ISNULL(c.Withdrawn, 0) AS Withdrawn, ISNULL(c.Total, 0) AS Total, ISNULL(c.NotViewed, 0) AS NotViewed,
               (SELECT COUNT(1) FROM JobPortal.Application AS a JOIN JobPortal.Interview AS i ON i.ApplicationId = a.Id AND i.Status <> 4 WHERE a.JobId = j.Id) AS InterviewCount,
               (SELECT COUNT(1) FROM JobPortal.Invitation AS v WHERE v.JobId = j.Id) AS InvitationCount,
               j.ExternalClickCount AS WebsiteClicks,
               (SELECT COUNT(1) FROM JobPortal.ExternalApply AS e WHERE e.JobId = j.Id AND e.AppliedAt IS NOT NULL) AS WebsiteApplied
        FROM @Page AS p
        JOIN JobPortal.Job AS j ON j.Id = p.Id
        OUTER APPLY (SELECT SUM(CASE WHEN a.Status = 1 THEN 1 ELSE 0 END) AS Applied, SUM(CASE WHEN a.Status = 2 THEN 1 ELSE 0 END) AS Shortlisted,
                            SUM(CASE WHEN a.Status = 3 THEN 1 ELSE 0 END) AS Selected, SUM(CASE WHEN a.Status = 4 THEN 1 ELSE 0 END) AS NotSelected,
                            SUM(CASE WHEN a.Status = 5 THEN 1 ELSE 0 END) AS Withdrawn, COUNT(1) AS Total,
                            SUM(CASE WHEN a.Status <> 5 AND a.FirstViewedAt IS NULL THEN 1 ELSE 0 END) AS NotViewed
                     FROM JobPortal.Application AS a WHERE a.JobId = j.Id) AS c
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT @Total AS TotalCount;
        RETURN;
    END

    -- the jobs of reports 2 and 3: the one job asked for, else every job of the unit
    INSERT INTO @Jobs (Id)
    SELECT j.Id FROM JobPortal.Job AS j
    WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND (@JobId IS NULL OR j.Id = @JobId);

    IF @ActionId = 2        -- Applicant Report
    BEGIN
        SELECT @FromAt = @AppliedFrom, @ToEnd = DATEADD(DAY, 1, CAST(@AppliedTo AS datetime2(3)));

        INSERT INTO @Match (Id, At, Name, Title, JobId, AccountId)
        SELECT a.Id, a.AppliedAt, a.ApplicantName, CASE WHEN @SortBy = '4' THEN j.Title END, a.JobId, a.AccountId
        FROM @Jobs AS x
        JOIN JobPortal.Application AS a ON a.JobId = x.Id
        JOIN JobPortal.Job AS j ON j.Id = x.Id
        WHERE (@Status IS NULL OR a.Status = @Status)
          AND (@FromAt IS NULL OR a.AppliedAt >= @FromAt)
          AND (@ToEnd IS NULL OR a.AppliedAt < @ToEnd)
          AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
          AND (@Like IS NULL OR UPPER(a.ApplicantName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
        OPTION (RECOMPILE);
        SET @Total = @@ROWCOUNT;

        IF @IsExport = 1 AND @Total > @ExportMaxRows
        BEGIN
            SELECT -4 AS Result;
            SELECT @Total AS TotalCount;
            RETURN;
        END
        IF @IsExport = 1
            SELECT @PageNumber = 1, @PageSize = CASE WHEN @Total > 0 THEN @Total ELSE 1 END;

        -- S1: an export sorted by name places the minors after the adults, never by the name it leaves out (the minor flag read here, for that export only)
        INSERT INTO @Page (Id)
        SELECT m.Id FROM @Match AS m
        OUTER APPLY (SELECT ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(m.AccountId) AS u), CAST(1 AS bit)) AS Minor
                     WHERE @IsExport = 1 AND @SortBy = '3') AS mi
        ORDER BY CASE WHEN @SortBy = '3' THEN ISNULL(mi.Minor, 0) END,
                 CASE WHEN @SortBy = '3' AND ISNULL(mi.Minor, 0) = 0 THEN m.Name END,
                 CASE WHEN @SortBy = '4' THEN m.Title END, CASE WHEN @SortBy = '4' THEN m.JobId END,
                 CASE WHEN @SortBy = '2' THEN m.At END, CASE WHEN @SortBy = '2' THEN m.Id END,
                 m.At DESC, m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT 1 AS Result;

        SELECT a.Id AS ApplicationId, a.JobId, j.Title AS JobTitle, j.HiringName,
               CASE WHEN @IsExport = 1 AND ua.IsUnderAge = 1 THEN NULL ELSE a.ApplicantName END AS ApplicantName,
               ua.IsUnderAge, a.AppliedAt, CAST(a.Status AS int) AS Status, a.StatusChangedAt, a.FirstViewedAt, a.IsNotQualified,
               (SELECT COUNT(1) FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.Status <> 4) AS InterviewCount,
               CASE WHEN a.Status <> 5 THEN (SELECT MIN(i.StartsAt) FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.StartsAt >= @Now AND i.Status IN (1, 2)) END AS NextInterviewAt,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Invitation AS v WHERE v.JobId = a.JobId AND v.SeekerAccountId = a.AccountId) THEN 1 ELSE 0 END AS bit) AS FromInvitation,
               CASE WHEN @IsExport = 1 AND ua.IsUnderAge = 0 AND a.Status <> 5 THEN CAST(JSON_VALUE(a.ProfileSnapshot, N'$.Email') AS nvarchar(255)) END AS Email
        FROM @Page AS p
        JOIN JobPortal.Application AS a ON a.Id = p.Id
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        CROSS APPLY (SELECT ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(a.AccountId) AS u), CAST(1 AS bit)) AS IsUnderAge) AS ua
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT @Total AS TotalCount;
        RETURN;
    END

    -- 3 Interview Report: the range seeked on IX_Interview_StartsAt, then joined to the unit's applications
    SELECT @StartsAt = @StartsFrom, @StartsEnd = DATEADD(DAY, 1, CAST(@StartsTo AS datetime2(0)));

    INSERT INTO @Match (Id, At, Name, JobId, AccountId)
    SELECT i.Id, i.StartsAt, a.ApplicantName, a.JobId, a.AccountId
    FROM JobPortal.Interview AS i
    JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
    JOIN @Jobs AS x ON x.Id = a.JobId
    WHERE i.StartsAt >= @StartsAt AND i.StartsAt < @StartsEnd
      AND (@Status IS NULL OR i.Status = @Status)
      AND (@Mode IS NULL OR i.Mode = @Mode)
    OPTION (RECOMPILE);
    SET @Total = @@ROWCOUNT;

    IF @IsExport = 1 AND @Total > @ExportMaxRows
    BEGIN
        SELECT -4 AS Result;
        SELECT @Total AS TotalCount;
        RETURN;
    END
    IF @IsExport = 1
        SELECT @PageNumber = 1, @PageSize = CASE WHEN @Total > 0 THEN @Total ELSE 1 END;

    -- S1: as report 2
    INSERT INTO @Page (Id)
    SELECT m.Id FROM @Match AS m
    OUTER APPLY (SELECT ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(m.AccountId) AS u), CAST(1 AS bit)) AS Minor
                 WHERE @IsExport = 1 AND @SortBy = '3') AS mi
    ORDER BY CASE WHEN @SortBy = '3' THEN ISNULL(mi.Minor, 0) END,
             CASE WHEN @SortBy = '3' AND ISNULL(mi.Minor, 0) = 0 THEN m.Name END,
             CASE WHEN @SortBy = '2' THEN m.At END DESC, CASE WHEN @SortBy = '2' THEN m.Id END DESC,
             m.At, m.Id
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

    SELECT 1 AS Result;

    SELECT i.Id AS InterviewId, i.ApplicationId, a.JobId, j.Title AS JobTitle,
           CASE WHEN @IsExport = 1 AND ua.IsUnderAge = 1 THEN NULL ELSE a.ApplicantName END AS ApplicantName,
           ua.IsUnderAge, i.StartsAt, i.TimeZoneId, CAST(i.DurationMinutes AS int) AS DurationMinutes, CAST(i.Mode AS int) AS Mode, CAST(i.Status AS int) AS Status,
           CAST(CONCAT_WS(N' ', b.FirstName, b.LastName) AS nvarchar(250)) AS ProposedByName, i.ProposedAt, i.AnsweredAt
    FROM @Page AS p
    JOIN JobPortal.Interview AS i ON i.Id = p.Id
    JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
    JOIN JobPortal.Job AS j ON j.Id = a.JobId
    JOIN JobPortal.Account AS b ON b.Id = i.ProposedBy
    CROSS APPLY (SELECT ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(a.AccountId) AS u), CAST(1 AS bit)) AS IsUnderAge) AS ua
    ORDER BY p.RowNo
    OPTION (RECOMPILE);

    SELECT @Total AS TotalCount;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Resume_Manage
    @ActionId  int,
    @AccountId int,
    @Id        int           = NULL,
    @Name      nvarchar(max) = NULL,
    @FileName  nvarchar(100) = NULL,
    @FileType  varchar(4)    = NULL,
    @SizeBytes int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int, @NewId int, @WasDefault bit, @OldFile nvarchar(100),
            @ResumesMax int = 5,                 -- API ResumeLimits.ResumesMax
            @MaxBytes int = 5242880,             -- API ResumeLimits.MaxBytes (5 MB)
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);
    SET @Name = NULLIF(TRIM(@Ws FROM @Name), N'');

    IF @ActionId IN (1, 2, 3, 6) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
        RETURN;
    END

    IF @ActionId = 1        -- insert, at most 5 per account
    BEGIN
        IF @Name IS NULL OR LEN(@Name) > 100 OR NULLIF(@FileName, N'') IS NULL OR ISNULL(@FileType, '') NOT IN ('pdf', 'doc', 'docx')
           OR @SizeBytes IS NULL OR @SizeBytes NOT BETWEEN 1 AND @MaxBytes
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one rÃ©sumÃ© write of an account at a time
            IF (SELECT COUNT(1) FROM JobPortal.Resume WHERE AccountId = @SeekerId) >= @ResumesMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -5 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            INSERT INTO JobPortal.Resume (AccountId, Name, FileName, FileType, SizeBytes, IsDefault, UploadedAt)
            VALUES (@SeekerId, @Name, @FileName, @FileType, @SizeBytes,
                    CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume WHERE AccountId = @SeekerId AND IsDefault = 1) THEN 0 ELSE 1 END, @Now);
            SET @NewId = SCOPE_IDENTITY();
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
    END
    ELSE IF @ActionId = 2        -- rename
    BEGIN
        IF @Name IS NULL OR LEN(@Name) > 100
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
            RETURN;
        END

        UPDATE JobPortal.Resume SET Name = @Name, UpdatedAt = @Now WHERE Id = @Id AND AccountId = @SeekerId;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -1 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
    END
    ELSE IF @ActionId = 3        -- delete; the newest remaining becomes the default when the default goes
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @OldFile = FileName, @WasDefault = IsDefault FROM JobPortal.Resume WHERE Id = @Id AND AccountId = @SeekerId;
            IF @OldFile IS NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            DELETE FROM JobPortal.Resume WHERE Id = @Id AND AccountId = @SeekerId;
            IF @WasDefault = 1
                WITH Newest AS
                (
                    SELECT TOP (1) r.IsDefault, r.UpdatedAt FROM JobPortal.Resume AS r WHERE r.AccountId = @SeekerId ORDER BY r.UploadedAt DESC, r.Id DESC
                )
                UPDATE Newest SET IsDefault = 1, UpdatedAt = @Now;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 4        -- one rÃ©sumÃ© of the account, for the download
    BEGIN
        SELECT r.Id, r.Name, r.FileName, r.FileType FROM JobPortal.Resume AS r WHERE r.Id = @Id AND r.AccountId = @SeekerId;
    END
    ELSE IF @ActionId = 5        -- the list (at most 5 rows)
    BEGIN
        SELECT r.Id, r.Name, r.FileType, r.SizeBytes, r.IsDefault, r.UploadedAt
        FROM JobPortal.Resume AS r
        WHERE r.AccountId = @SeekerId
        ORDER BY r.IsDefault DESC, r.UploadedAt DESC, r.Id DESC;
    END
    ELSE IF @ActionId = 6        -- set the default
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            IF NOT EXISTS (SELECT 1 FROM JobPortal.Resume WHERE Id = @Id AND AccountId = @SeekerId)
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            UPDATE JobPortal.Resume
            SET IsDefault = CASE WHEN Id = @Id THEN 1 ELSE 0 END, UpdatedAt = @Now
            WHERE AccountId = @SeekerId AND (IsDefault = 1 OR Id = @Id);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Resume_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_SavedJob_Manage
    @ActionId   int,
    @AccountId  int,
    @Id         int = NULL,
    @PageNumber int = 1,
    @PageSize   int = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int,
            @SavedMax int = 200,                 -- API SavedJobLimits.SavedMax
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, At datetime2(3) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL, At datetime2(3) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- save, idempotent, at most @SavedMax
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @Id)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one saved-job write of an account at a time
            IF EXISTS (SELECT 1 FROM JobPortal.SavedJob WHERE AccountId = @SeekerId AND JobId = @Id)
            BEGIN
                COMMIT TRANSACTION;        -- saved already: nothing to write
                SELECT 1 AS Result;
                RETURN;
            END
            IF (SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @SeekerId) >= @SavedMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -8 AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.SavedJob (AccountId, JobId, SavedAt) VALUES (@SeekerId, @Id, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 2        -- unsave, idempotent
    BEGIN
        DELETE FROM JobPortal.SavedJob WHERE AccountId = @SeekerId AND JobId = @Id;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId IN (3, 4)        -- 3 Saved Jobs, 4 Recently Viewed: one page of the visible ones, then the total count
    BEGIN
        IF @ActionId = 3
            INSERT INTO @Hit (JobId, At)
            SELECT s.JobId, s.SavedAt
            FROM JobPortal.SavedJob AS s
            WHERE s.AccountId = @SeekerId AND s.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);
        ELSE
            INSERT INTO @Hit (JobId, At)
            SELECT w.JobId, w.ViewedAt
            FROM JobPortal.JobView AS w
            WHERE w.AccountId = @SeekerId AND w.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);

        INSERT INTO @Page (Seq, JobId, At)
        SELECT x.Seq, x.JobId, x.At
        FROM (SELECT h.JobId, h.At, ROW_NUMBER() OVER (ORDER BY h.At DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied,
               CASE WHEN @ActionId = 3 THEN p.At END AS SavedAt, CASE WHEN @ActionId = 4 THEN p.At END AS ViewedAt
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_SavedJob_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_TalentSearch_Manage
    @ActionId           int,
    @AccountId          int,
    @Id                 int           = NULL,
    @Search             nvarchar(100) = NULL,
    @PlaceKind          tinyint       = NULL,
    @PlaceId            int           = NULL,
    @SkillIds           nvarchar(max) = NULL,
    @EmploymentTypeIds  nvarchar(max) = NULL,
    @WorkplaceTypeIds   nvarchar(max) = NULL,
    @SortBy             varchar(50)   = NULL,
    @PageNumber         int           = 1,
    @PageSize           int           = 20,
    @SkillsMax          int           = 5,          -- InvitationLimits.SearchSkillsMax
    @ViewsMax           int           = 200,        -- InvitationLimits.ProfileViewsMax
    @ViewWindowHours    int           = 24,         -- InvitationLimits.ProfileViewWindowHours
    @ViewRetentionDays  int           = 180,        -- InvitationLimits.ProfileViewRetentionDays
    @ViewCleanupBatch   int           = 50,         -- InvitationLimits.ProfileViewCleanupBatch
    @SearchMaxRows      int           = 1000,       -- InvitationLimits.SearchMaxRows: the deepest row a search page may reach (759)
    @UnitViewsMax       int           = 500         -- InvitationLimits.ProfileViewsUnitMax: different people one unit opens in the window (762)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @OwnParish int, @OwnDiocese int, @OwnSchool int, @Bad bit = 0,
            @Like nvarchar(320), @Total int, @HasSkills bit = 0, @HasEt bit = 0, @HasWt bit = 0, @Reach tinyint, @Locked int, @Seen datetime2, @Refusal int,
            @Lock int, @Resource nvarchar(255),
            @ListMaxLength int = 200,             -- characters of an id list: far above 6 ids
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Skill TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Et TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Wt TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Set TABLE (AccountId int NOT NULL PRIMARY KEY, Matched int NOT NULL);
    DECLARE @NoType TABLE (AccountId int NOT NULL PRIMARY KEY);
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, AccountId int NOT NULL, Matched int NOT NULL, Reach tinyint NOT NULL, Total int NOT NULL);

    SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    IF @UnitKind IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @UnitKind = 2
        SELECT @OwnParish = p.Id, @OwnDiocese = p.DioceseId FROM JobPortal.PlaceParish AS p WHERE p.Id = @UnitId AND p.IsDeleted = 0;
    ELSE IF @UnitKind = 3        -- JP11: a School Poster filters by its own school, parish and diocese
        SELECT @OwnSchool = s.Id, @OwnParish = s.ParishId, @OwnDiocese = s.DioceseId FROM JobPortal.PlaceSchool AS s WHERE s.Id = @UnitId AND s.IsDeleted = 0;

    IF @ActionId = 1        -- the filters
    BEGIN
        SELECT 1 AS Result;
        SELECT CAST(CASE WHEN @UnitKind IN (2, 3) THEN 0 ELSE 1 END AS bit) AS AnyPlace;
        SELECT o.Kind, o.Id, o.Name
        FROM (SELECT 1 AS Kind, d.Id, d.Name FROM JobPortal.PlaceDiocese AS d WHERE (@OwnParish IS NOT NULL OR @OwnSchool IS NOT NULL) AND d.Id = @OwnDiocese AND d.IsDeleted = 0
              UNION ALL
              SELECT 3, p.Id, p.Name FROM JobPortal.PlaceParish AS p WHERE p.Id = @OwnParish AND p.IsDeleted = 0
              UNION ALL
              SELECT 4, sc.Id, sc.Name FROM JobPortal.PlaceSchool AS sc WHERE sc.Id = @OwnSchool) AS o
        ORDER BY o.Kind;
        SELECT s.Id, s.Name FROM JobPortal.Skill AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
    END
    ELSE IF @ActionId = 2        -- the search: Result, the page, its skills, its wanted types, the total
    BEGIN
        -- the id lists: the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF DATALENGTH(@SkillIds) / 2 > @ListMaxLength OR DATALENGTH(@EmploymentTypeIds) / 2 > @ListMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @ListMaxLength
            SET @Bad = 1;
        ELSE IF (@SkillIds IS NOT NULL AND (ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'['))
             OR (@EmploymentTypeIds IS NOT NULL AND (ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'['))
             OR (@WorkplaceTypeIds IS NOT NULL AND (ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['))
            SET @Bad = 1;
        ELSE IF EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j WHERE j.type <> 2 OR TRY_CONVERT(int, j.value) IS NULL OR TRY_CONVERT(int, j.value) <= 0)
             OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j WHERE j.type <> 2 OR TRY_CONVERT(int, j.value) IS NULL OR TRY_CONVERT(int, j.value) <= 0)
             OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j WHERE j.type <> 2 OR TRY_CONVERT(int, j.value) IS NULL OR TRY_CONVERT(int, j.value) <= 0)
            SET @Bad = 1;
        ELSE
        BEGIN
            INSERT INTO @Skill (Id) SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j;
            INSERT INTO @Et (Id) SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j;
            INSERT INTO @Wt (Id) SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j;
            IF (SELECT COUNT(1) FROM @Skill) > @SkillsMax
               OR (SELECT COUNT(1) FROM @Et) > (SELECT COUNT(1) FROM JobPortal.EmploymentType)
               OR (SELECT COUNT(1) FROM @Wt) > (SELECT COUNT(1) FROM JobPortal.WorkplaceType)
               OR EXISTS (SELECT 1 FROM @Skill AS s WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = s.Id))
               OR EXISTS (SELECT 1 FROM @Et AS s WHERE NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS k WHERE k.Id = s.Id))
               OR EXISTS (SELECT 1 FROM @Wt AS s WHERE NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS k WHERE k.Id = s.Id))
                SET @Bad = 1;
        END

        -- the place filter: both or neither, a kind of 1, 3 or 4, a place the unit may choose (fn_AudiencePlaceAllowed: a Parish or School Poster only its own places)
        IF (@PlaceKind IS NULL AND @PlaceId IS NOT NULL) OR (@PlaceKind IS NOT NULL AND @PlaceId IS NULL)
            SET @Bad = 1;
        ELSE IF @PlaceKind IS NOT NULL AND (@PlaceKind NOT IN (1, 3, 4)
                                            OR NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, @PlaceKind, @PlaceId)))
            SET @Bad = 1;

        IF @Bad = 1
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        -- (759) the scraping guard: a page may not reach past the first @SearchMaxRows rows of a search (narrow it with a filter instead)
        IF CAST(@PageNumber AS bigint) * @PageSize > @SearchMaxRows
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        SELECT 1 AS Result;
        SET @HasSkills = CASE WHEN EXISTS (SELECT 1 FROM @Skill) THEN 1 ELSE 0 END;
        SET @HasEt = CASE WHEN EXISTS (SELECT 1 FROM @Et) THEN 1 ELSE 0 END;
        SET @HasWt = CASE WHEN EXISTS (SELECT 1 FROM @Wt) THEN 1 ELSE 0 END;
        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

        -- (753) the skills set, when skills are chosen (IX_ProfileSkill_SkillId, with the count of matched skills)
        IF @HasSkills = 1
            INSERT INTO @Set (AccountId, Matched)
            SELECT ps.AccountId, COUNT(1) FROM JobPortal.ProfileSkill AS ps JOIN @Skill AS s ON s.Id = ps.SkillId GROUP BY ps.AccountId;

        -- (755) the wanted types as one set: the people who chose types and none of the chosen ones are left out (a person with no type preference matches)
        IF @HasEt = 1
            INSERT INTO @NoType (AccountId)
            SELECT e.AccountId FROM JobPortal.PreferenceEmploymentType AS e LEFT JOIN @Et AS x ON x.Id = e.EmploymentTypeId GROUP BY e.AccountId HAVING COUNT(x.Id) = 0;
        IF @HasWt = 1
            INSERT INTO @NoType (AccountId)
            SELECT w.AccountId FROM JobPortal.PreferenceWorkplaceType AS w LEFT JOIN @Wt AS x ON x.Id = w.WorkplaceTypeId
            GROUP BY w.AccountId HAVING COUNT(x.Id) = 0 AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = w.AccountId);

        -- (759) every candidate of the pool reach is joined to the live rule (fn_TalentAccount: the current account, Open to Work, adult by the parish birth
        -- date now) before it is counted, sorted or shown: no row and no total includes anyone the live rule drops (the pool only narrows the candidates).
        -- (756) the reach, the keywords and the types, the sort, the page and the total in one statement (the total is COUNT(1) OVER () of the matches, so no
        -- set of every match is written), by one of three statements so that each keeps the plan of its shape: with skills, the skills set drives; with a
        -- place (the filter, or the diocese of a Parish Poster), fn_TalentPoolReach (758) builds its candidates from the place indexes; else every live home and Place
        -- I Would Work (the worst case). The place names are read for the page only.
        IF @HasSkills = 1
            INSERT INTO @Page (AccountId, Matched, Reach, Total)
            SELECT x.AccountId, x.Matched, x.Reach, x.Total
            FROM (SELECT r.AccountId, s.Matched AS Matched, r.Reach, r.FirstName, r.LastName, r.OpenToWorkSince, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileAt,
                         COUNT(1) OVER () AS Total
                  FROM @Set AS s
                  JOIN JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r ON r.AccountId = s.AccountId
                  JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                  LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                  WHERE (@Like IS NULL
                         OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                    AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId)) AS x
            ORDER BY CASE WHEN @SortBy = '3' THEN x.FirstName END, CASE WHEN @SortBy = '3' THEN x.LastName END,
                     CASE WHEN @SortBy = '2' THEN x.ProfileAt END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.Matched END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.OpenToWorkSince END DESC,
                     x.AccountId DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @PlaceKind IS NOT NULL OR @UnitKind = 2
            INSERT INTO @Page (AccountId, Matched, Reach, Total)
            SELECT x.AccountId, x.Matched, x.Reach, x.Total
            FROM (SELECT r.AccountId, 0 AS Matched, r.Reach, r.FirstName, r.LastName, r.OpenToWorkSince, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileAt,
                         COUNT(1) OVER () AS Total
                  FROM JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r
                  JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                  LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                  WHERE (@Like IS NULL
                         OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                    AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId)) AS x
            ORDER BY CASE WHEN @SortBy = '3' THEN x.FirstName END, CASE WHEN @SortBy = '3' THEN x.LastName END,
                     CASE WHEN @SortBy = '2' THEN x.ProfileAt END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.Matched END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.OpenToWorkSince END DESC,
                     x.AccountId DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE
            INSERT INTO @Page (AccountId, Matched, Reach, Total)
            SELECT x.AccountId, x.Matched, x.Reach, x.Total
            FROM (SELECT r.AccountId, 0 AS Matched, r.Reach, r.FirstName, r.LastName, r.OpenToWorkSince, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileAt,
                         COUNT(1) OVER () AS Total
                  FROM JobPortal.fn_TalentPoolReach(@AccountId, NULL, NULL) AS r
                  JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                  LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                  WHERE (@Like IS NULL
                         OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                    AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId)) AS x
            ORDER BY CASE WHEN @SortBy = '3' THEN x.FirstName END, CASE WHEN @SortBy = '3' THEN x.LastName END,
                     CASE WHEN @SortBy = '2' THEN x.ProfileAt END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.Matched END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.OpenToWorkSince END DESC,
                     x.AccountId DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        -- the total: from the page, or, for a page past the end, counted again (rare: the page numbers come from the total)
        SET @Total = (SELECT MAX(p.Total) FROM @Page AS p);

        IF @Total IS NULL AND @PageNumber > 1
        BEGIN
            IF @HasSkills = 1
                SET @Total = (SELECT COUNT(1) FROM @Set AS s JOIN JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r ON r.AccountId = s.AccountId
                              JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                              LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                              WHERE (@Like IS NULL OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                                AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId));
            ELSE
                SET @Total = (SELECT COUNT(1) FROM JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r
                              JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                              LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                              WHERE (@Like IS NULL OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                                AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId));
        END

        -- (754) the place name of the page's people only; VerifiedCount counts the badges the person chose to show (ProfileBadge.IsShown, each checked
        -- against fn_AccountBadge when it was saved, 704): the live check of fn_AccountBadge costs about 90 ms a person, so it runs on the profile (3) only
        SELECT p.AccountId AS Id, a.FirstName, a.LastName, pf.Headline,
               CAST(COALESCE(sc.Name, pa.Name, d.Name) AS nvarchar(250)) AS PlaceName, CAST(p.Reach AS int) AS Reach, p.Matched AS MatchedSkills,
               vb.N AS VerifiedCount, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileUpdatedAt, ic.N AS InvitedCount
        FROM @Page AS p
        JOIN JobPortal.Account AS a ON a.Id = p.AccountId
        LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = p.AccountId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON sc.Id = a.OrganizationId
        LEFT JOIN JobPortal.PlaceParish AS pa ON pa.Id = a.ParishId
        LEFT JOIN JobPortal.PlaceDiocese AS d ON d.Id = a.DioceseId
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.ProfileBadge AS pb WHERE pb.AccountId = p.AccountId AND pb.IsShown = 1) AS vb
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.Invitation AS i
                     WHERE i.SeekerAccountId = p.AccountId AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND i.Status = 1) AS ic
        ORDER BY p.RowNo;

        SELECT x.AccountId, x.Name
        FROM (SELECT ps.AccountId, k.Name, ROW_NUMBER() OVER (PARTITION BY ps.AccountId ORDER BY CASE WHEN sk.Id IS NULL THEN 1 ELSE 0 END, ps.SortOrder) AS RowNo
              FROM @Page AS p
              JOIN JobPortal.ProfileSkill AS ps ON ps.AccountId = p.AccountId
              JOIN JobPortal.Skill AS k ON k.Id = ps.SkillId
              LEFT JOIN @Skill AS sk ON sk.Id = ps.SkillId) AS x
        WHERE x.RowNo <= 5
        ORDER BY x.AccountId, x.RowNo;

        SELECT e.AccountId, t.Name
        FROM @Page AS p JOIN JobPortal.PreferenceEmploymentType AS e ON e.AccountId = p.AccountId JOIN JobPortal.EmploymentType AS t ON t.Id = e.EmploymentTypeId
        ORDER BY e.AccountId, t.SortOrder;

        SELECT w.AccountId, t.Name
        FROM @Page AS p JOIN JobPortal.PreferenceWorkplaceType AS w ON w.AccountId = p.AccountId JOIN JobPortal.WorkplaceType AS t ON t.Id = w.WorkplaceTypeId
        ORDER BY w.AccountId, t.SortOrder;

        SELECT ISNULL(@Total, 0) AS TotalCount;
    END
    ELSE IF @ActionId = 3        -- one profile: the caps, the reach check and the record under the unit's lock and the poster's row lock, then the profile
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            -- (762) D7-13: the unit's lock, then the poster's Account row (the same order in every call)
            SET @Resource = CONCAT(N'JobPortal.TalentView.', @UnitKind, N'.', @UnitId);
            EXEC @Lock = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @Lock < 0
                THROW 50002, N'JobPortal.usp_TalentSearch_Manage: the profile lock of the unit was not granted.', 1;
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @AccountId;
            SELECT @Reach = r.Reach FROM JobPortal.fn_TalentReach(@AccountId, NULL, NULL) AS r WHERE r.AccountId = @Id;
            SELECT @Seen = v.LastViewedAt FROM JobPortal.TalentView AS v WHERE v.PosterAccountId = @AccountId AND v.SeekerAccountId = @Id;

            -- (759, 762) the caps first: once one is reached every id answers 429, so the answer tells nothing about who is in reach. The unit's count is
            -- the different people any of its posters opened in the window; a person the unit already opened in the window is free.
            SET @Refusal =
                CASE WHEN (@Seen IS NULL OR @Seen <= DATEADD(HOUR, -@ViewWindowHours, @Now))
                          AND (SELECT COUNT(1) FROM JobPortal.TalentView AS v
                               WHERE v.PosterAccountId = @AccountId AND v.LastViewedAt > DATEADD(HOUR, -@ViewWindowHours, @Now)) >= @ViewsMax THEN -10
                     WHEN NOT EXISTS (SELECT 1 FROM JobPortal.TalentView AS v
                                      WHERE v.UnitKind = @UnitKind AND v.UnitId = @UnitId AND v.LastViewedAt > DATEADD(HOUR, -@ViewWindowHours, @Now) AND v.SeekerAccountId = @Id)
                          AND (SELECT COUNT(DISTINCT v.SeekerAccountId) FROM JobPortal.TalentView AS v
                               WHERE v.UnitKind = @UnitKind AND v.UnitId = @UnitId AND v.LastViewedAt > DATEADD(HOUR, -@ViewWindowHours, @Now)) >= @UnitViewsMax THEN -14
                     WHEN @Reach IS NULL THEN -1
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @Seen IS NULL
                INSERT INTO JobPortal.TalentView (PosterAccountId, SeekerAccountId, FirstViewedAt, LastViewedAt, ViewCount, UnitKind, UnitId)
                VALUES (@AccountId, @Id, @Now, @Now, 1, @UnitKind, @UnitId);
            ELSE
                UPDATE JobPortal.TalentView SET LastViewedAt = @Now, ViewCount = ViewCount + 1, UnitKind = @UnitKind, UnitId = @UnitId
                WHERE PosterAccountId = @AccountId AND SeekerAccountId = @Id;

            -- the bounded clean-up of the poster's own old rows (D7-9)
            DELETE v
            FROM (SELECT TOP (@ViewCleanupBatch) t.PosterAccountId, t.SeekerAccountId FROM JobPortal.TalentView AS t
                  WHERE t.PosterAccountId = @AccountId AND t.LastViewedAt < DATEADD(DAY, -@ViewRetentionDays, @Now)) AS o
            JOIN JobPortal.TalentView AS v ON v.PosterAccountId = o.PosterAccountId AND v.SeekerAccountId = o.SeekerAccountId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;

        -- the copy of the 723 snapshot SELECT without Email (the same keys otherwise; the badges the person chose to show only)
        SELECT c.AccountId AS Id, CAST(@Reach AS int) AS Reach, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileUpdatedAt,
               (SELECT c.FirstName, c.LastName, c.DioceseName, c.ParishName, c.OrganizationName, p.Headline, p.About,
                       (SELECT e.Title, e.Organization, e.Location, CONVERT(char(10), e.StartMonth, 23) AS StartMonth, CONVERT(char(10), e.EndMonth, 23) AS EndMonth, e.Description
                        FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = c.AccountId ORDER BY e.SortOrder FOR JSON PATH) AS Experiences,
                       (SELECT ed.School, ed.Qualification, ed.Field, l.Name AS EducationLevel, CAST(ed.StartYear AS int) AS StartYear, CAST(ed.EndYear AS int) AS EndYear
                        FROM JobPortal.ProfileEducation AS ed LEFT JOIN JobPortal.EducationLevel AS l ON l.Id = ed.EducationLevelId
                        WHERE ed.AccountId = c.AccountId ORDER BY ed.SortOrder FOR JSON PATH) AS Education,
                       (SELECT ce.Name, ce.Issuer, CONVERT(char(10), ce.IssuedMonth, 23) AS IssuedMonth, CONVERT(char(10), ce.ExpiresMonth, 23) AS ExpiresMonth, ce.Link, ce.Description
                        FROM JobPortal.ProfileCertification AS ce WHERE ce.AccountId = c.AccountId ORDER BY ce.SortOrder FOR JSON PATH) AS Certifications,
                       (SELECT k.Name FROM JobPortal.ProfileSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.AccountId = c.AccountId ORDER BY s.SortOrder FOR JSON PATH) AS Skills,
                       (SELECT pl.Name, ll.Name AS Level FROM JobPortal.ProfileLanguage AS pl JOIN JobPortal.LanguageLevel AS ll ON ll.Id = pl.LevelId
                        WHERE pl.AccountId = c.AccountId ORDER BY pl.SortOrder FOR JSON PATH) AS Languages,
                       (SELECT CAST(b.Kind AS int) AS Kind, b.Label FROM JobPortal.fn_AccountBadge(c.AccountId) AS b
                        JOIN JobPortal.ProfileBadge AS pb ON pb.AccountId = c.AccountId AND pb.Kind = b.Kind AND pb.SourceId = b.SourceId AND pb.IsShown = 1
                        ORDER BY b.Kind, b.Label FOR JSON PATH) AS Badges
                FROM JobPortal.fn_AccountCurrent() AS c
                LEFT JOIN JobPortal.Profile AS p ON p.AccountId = c.AccountId
                WHERE c.AccountId = @Id
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES) AS Profile
        FROM JobPortal.fn_AccountCurrent() AS c
        LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = c.AccountId
        WHERE c.AccountId = @Id;

        SELECT t.Name FROM JobPortal.PreferenceEmploymentType AS e JOIN JobPortal.EmploymentType AS t ON t.Id = e.EmploymentTypeId WHERE e.AccountId = @Id ORDER BY t.SortOrder;
        SELECT t.Name FROM JobPortal.PreferenceWorkplaceType AS w JOIN JobPortal.WorkplaceType AS t ON t.Id = w.WorkplaceTypeId WHERE w.AccountId = @Id ORDER BY t.SortOrder;

        SELECT CAST(pp.PlaceKind AS int) AS Kind,
               CAST(CASE pp.PlaceKind WHEN 1 THEN d.Name WHEN 3 THEN p.Name ELSE sc.Name END AS nvarchar(250)) AS Name,
               CAST(CASE pp.PlaceKind WHEN 3 THEN pd.Name WHEN 4 THEN NULLIF(CONCAT_WS(N', ', sp.Name, pd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.PreferencePlace AS pp
        LEFT JOIN JobPortal.PlaceDiocese AS d ON pp.PlaceKind = 1 AND d.Id = pp.PlaceId
        LEFT JOIN JobPortal.PlaceParish AS p ON pp.PlaceKind = 3 AND p.Id = pp.PlaceId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON pp.PlaceKind = 4 AND sc.Id = pp.PlaceId
        LEFT JOIN JobPortal.PlaceParish AS sp ON sp.Id = sc.ParishId
        LEFT JOIN JobPortal.PlaceDiocese AS pd ON pd.Id = COALESCE(p.DioceseId, sc.DioceseId)
        WHERE pp.AccountId = @Id
        ORDER BY pp.PlaceKind, Name, pp.PlaceId;

        -- the unit's invitations to the person, with the shown status (D7-6, D7-12)
        SELECT i.Id, i.JobId, j.Title AS JobTitle,
               CASE WHEN i.Status = 3 THEN 4
                    WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = i.JobId AND a.AccountId = i.SeekerAccountId)
                      OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = i.SeekerAccountId AND x.JobId = i.JobId AND x.AppliedAt IS NOT NULL) THEN 2
                    WHEN i.Status = 2 THEN 3
                    WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, @Now) AS date) THEN 1
                    ELSE 5 END AS Status,
               i.SentAt
        FROM JobPortal.Invitation AS i
        JOIN JobPortal.Job AS j ON j.Id = i.JobId
        WHERE i.SeekerAccountId = @Id AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId
        ORDER BY i.SentAt DESC, i.Id DESC;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_TalentSearch_Manage: unknown @ActionId.', 1;
END
GO
