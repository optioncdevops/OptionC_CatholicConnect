-- Plan check of the JP6 alert run and alert reads (scripts 728, 729, 731) on 100,000 rolled-back rows of each kind (rule 0.28, not waived for Job Portal; PHASE.md
-- D6-10). Cases Q1 to Q9 of .claude/phases/JobPortal/phase-6-alerts/TEST.md.
--   Jobs: 100,000 of an organization Poster, Open (published, closing in 30 days); 1,000 of them published in the last 11 hours (the window of the run), the rest
--   1 to 60 days ago. Audience by i % 10: 0 Everyone, 1-3 a diocese, 4-6 a vicariate, 7-9 a parish (the places of 5,000 real parishes).
--   Seekers: 20,000 (home parish = one of the 5,000 parishes, with its vicariate and diocese). Alerts: 100,000 (5 per seeker: no filter, a search "Plan 1", a
--   category, employment types [1, 2], the seeker's diocese), all due, watermark one day ago (so the window holds the 1,000 new jobs).
--   Notices: 100,000 (5 per seeker: 2 read 200 days ago, 1 read 10 days ago, 2 unread created in the last hours). Seeker S (the first) has 3,000 sent rows on
--   its first alert (Alert Jobs) and 1,000 more notices.
--   Measured (ms): Q1 one batch of 200 alerts, the first (cold) and the second (warm); Q2 25 batches (5,000 alerts) in a row, the average and the extrapolation
--   to the whole queue of 100,000 (500 batches); Q3 an empty window (every watermark now): one batch, twice; Q4 the alert list of S (728 5); Q5 Alert Jobs of
--   S (728 7) page 1 and page 100; Q6 the notice list of S (731 4); Q7 the mail claim (729 4) of 100 accounts; Q8 the clean-up (729 5) of 1,000 notices; Q9
--   the logical reads per execution of the visible-set statement of the run (sys.dm_exec_query_stats; needs VIEW SERVER STATE, skipped otherwise); Q11 the
--   jobs sent to every no-filter alert of Q1 equal the newest 100 jobs fn_VisibleJob shows its account (the set-based visibility of 736 against the function).
-- Everything runs inside one transaction that is rolled back. Run: sqlcmd -C -I -b -i db-plan-729-alert-run.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Msg nvarchar(4000), @Start datetime2(7), @i int, @Ms int;
DECLARE @Bucket TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @B TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int,
                  FailedAccountId int, FailedErrorNumber int);
DECLARE @C TABLE (Result int, NoticesDeleted int, SentDeleted int);
DECLARE @Lease varchar(50) = 'JobPortalWorker';
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Cat2 int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 AND Id <> @Cat ORDER BY Id);

UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(YEAR, 1, @Now) WHERE NextRunAt <= DATEADD(DAY, 30, @Now);        -- other alerts of the database stay out (rolled back)
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;

CREATE TABLE #P (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL, VicariateId int NULL, DioceseId int NOT NULL);
INSERT INTO #P (Id, VicariateId, DioceseId)
SELECT TOP (5000) p.Id, p.VicariateId, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL ORDER BY p.Id;
DECLARE @Pn int = (SELECT COUNT(1) FROM #P);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-plan-poster@example.invalid', 3, 996000, N'Plan', N'Poster', 3, 4, 996000, N'Plan Organization', 1, 1, @Now);
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-plan-poster@example.invalid');
;WITH n AS (SELECT TOP (20000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName,
                               IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp6-plan-s', n.k, N'@example.invalid'), 3, 996001 + n.k, N'Plan', CONCAT(N'S', n.k), 3, 1, p.DioceseId, p.VicariateId, p.Id, 996000, N'Plan Organization', 1, 1, @Now
FROM n JOIN #P AS p ON p.n = n.k % @Pn;
SELECT a.Id, CAST(SUBSTRING(a.Email, 11, CHARINDEX(N'@', a.Email) - 11) AS int) AS k INTO #S FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp6-plan-s%@example.invalid';
CREATE UNIQUE CLUSTERED INDEX CX_S ON #S (k);
DECLARE @SeekerS int = (SELECT Id FROM #S WHERE k = 0);

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, CreatedBy)
SELECT 3, 996000, 3, 996000, N'Plan Organization', CONCAT(N'JP6 Plan ', i), CASE WHEN i % 2 = 0 THEN @Cat ELSE @Cat2 END, 1 + i % 6, N'<p>x</p>', 1 + i % 3, N'Somewhere',
       DATEADD(DAY, 30, @Today), 2,
       CASE WHEN i <= 1000 THEN DATEADD(SECOND, -i * 40, @Now) ELSE DATEADD(SECOND, -i, DATEADD(DAY, -(1 + i % 60), @Now)) END,
       @Poster
FROM n;
SELECT j.Id, CAST(SUBSTRING(j.Title, 10, 10) AS int) AS i INTO #J FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (i);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, x.PlaceKind, x.PlaceId
FROM #J AS j
JOIN #P AS p ON p.n = (j.i * 7) % @Pn
CROSS APPLY (SELECT CAST(CASE WHEN j.i % 10 = 0 THEN 0 WHEN j.i % 10 <= 3 THEN 1 WHEN j.i % 10 <= 6 THEN 2 ELSE 3 END AS tinyint) AS PlaceKind,
                    CASE WHEN j.i % 10 = 0 THEN 0 WHEN j.i % 10 <= 3 THEN p.DioceseId WHEN j.i % 10 <= 6 THEN p.VicariateId ELSE p.Id END AS PlaceId) AS x;

INSERT INTO JobPortal.JobAlert (AccountId, Name, Search, CategoryId, DioceseId, Frequency, WatermarkAt, NextRunAt, CreatedAt)
SELECT s.Id, CONCAT(N'Alert ', m.m), CASE WHEN m.m = 1 THEN N'Plan 1' END, CASE WHEN m.m = 2 THEN @Cat END, CASE WHEN m.m = 4 THEN a.DioceseId END, 1,
       DATEADD(DAY, -1, @Now), DATEADD(MILLISECOND, -(s.k * 5 + m.m + 1) * 10, @Now), DATEADD(DAY, -10, @Now)
FROM #S AS s
JOIN JobPortal.Account AS a ON a.Id = s.Id
CROSS JOIN (VALUES (0), (1), (2), (3), (4)) AS m (m);
INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId)
SELECT a.Id, t.t FROM JobPortal.JobAlert AS a JOIN #S AS s ON s.Id = a.AccountId CROSS JOIN (VALUES (CAST(1 AS tinyint)), (CAST(2 AS tinyint))) AS t (t) WHERE a.Name = N'Alert 3';
DECLARE @AlertS int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @SeekerS AND Name = N'Alert 0');
INSERT INTO JobPortal.JobAlertSent (JobAlertId, JobId, SentAt) SELECT @AlertS, j.Id, DATEADD(MINUTE, -j.i, @Now) FROM #J AS j WHERE j.i BETWEEN 2001 AND 5000;

INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt, ReadAt)
SELECT s.Id, 1, (SELECT Id FROM #J WHERE i = 1 + (s.k * 5 + m.m) % 100000), 1,
       CASE WHEN m.m <= 1 THEN DATEADD(DAY, -201, @Now) WHEN m.m = 2 THEN DATEADD(DAY, -11, @Now) ELSE DATEADD(MINUTE, -(s.k % 600), @Now) END,
       CASE WHEN m.m <= 1 THEN DATEADD(DAY, -200, @Now) WHEN m.m = 2 THEN DATEADD(DAY, -10, @Now) END
FROM #S AS s CROSS JOIN (VALUES (0), (1), (2), (3), (4)) AS m (m);
INSERT INTO JobPortal.Notice (AccountId, Kind, JobAlertId, [Count], CreatedAt, ReadAt)
SELECT TOP (1000) @SeekerS, 9, @AlertS, 1, DATEADD(MINUTE, -ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), @Now), @Now FROM sys.all_columns;

UPDATE STATISTICS JobPortal.Job; UPDATE STATISTICS JobPortal.JobAudience; UPDATE STATISTICS JobPortal.JobAlert; UPDATE STATISTICS JobPortal.JobAlertSent;
UPDATE STATISTICS JobPortal.Notice; UPDATE STATISTICS JobPortal.Account;
SET @Msg = CONCAT(N'Data: jobs ', (SELECT COUNT(1) FROM #J), N' (window ', (SELECT COUNT(1) FROM #J WHERE i <= 1000), N'), seekers ', (SELECT COUNT(1) FROM #S),
                  N', alerts ', (SELECT COUNT(1) FROM JobPortal.JobAlert AS a JOIN #S AS s ON s.Id = a.AccountId), N', notices ', (SELECT COUNT(1) FROM JobPortal.Notice AS n JOIN #S AS s ON s.Id = n.AccountId),
                  N', Everyone jobs ', (SELECT COUNT(1) FROM #J WHERE i % 10 = 0));
PRINT @Msg;

-- the statement counters before the run (Q9)
CREATE TABLE #Q (Phase tinyint, Executions bigint, Reads bigint, ElapsedUs bigint);
BEGIN TRY
    INSERT INTO #Q
    SELECT 1, SUM(qs.execution_count), SUM(qs.total_logical_reads), SUM(qs.total_elapsed_time)
    FROM sys.dm_exec_query_stats AS qs CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS t
    WHERE t.objectid = OBJECT_ID(N'JobPortal.usp_AlertRun_Manage') AND SUBSTRING(t.text, qs.statement_start_offset / 2 + 1, 200) LIKE N'%INSERT INTO @Visible%';
END TRY
BEGIN CATCH
    PRINT N'Q9 skipped: no VIEW SERVER STATE';
END CATCH

-- Q1 one batch of 200: the first (cold) and the second (warm)
SET @i = 1;
WHILE @i <= 2
BEGIN
    SET @Start = SYSDATETIME();
    INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'PLAN', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q1 one batch of 200 alerts (', CASE WHEN @i = 1 THEN N'cold' ELSE N'warm' END, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END
SET @Msg = (SELECT STRING_AGG(CONCAT(N'Q1 batch ', Seq, N': result ', Result, N', claimed ', AlertsClaimed, N', run ', AlertsRun, N', failed ', AlertsFailed, N', sent ', JobsSent,
                                     N', notices ', NoticesWritten, N', raised ', NoticesRaised), NCHAR(10)) FROM @B);
PRINT @Msg;
DELETE FROM @B;

-- Q11 the run sends what fn_VisibleJob shows (D6-1, the set-based visibility of 736): for every "Alert 0" (no filter) run in Q1, the sent jobs equal the newest
-- 100 of the account's visible jobs of the window (fn_VisibleJob asked per account)
SET @Msg = (SELECT CONCAT(N'Q11 alerts with no filter run in Q1: ', COUNT(DISTINCT x.AlertId), N', pairs different from fn_VisibleJob: ', SUM(x.d))
            FROM (SELECT e.AlertId, 1 AS d FROM (SELECT a.Id AS AlertId, v.JobId FROM JobPortal.JobAlert AS a JOIN #S AS s ON s.Id = a.AccountId
                                                  CROSS APPLY (SELECT TOP (100) w.JobId FROM JobPortal.fn_VisibleJob(a.AccountId) AS w JOIN #J AS j ON j.Id = w.JobId
                                                               WHERE w.PublishAt > DATEADD(DAY, -1, @Now) AND w.PublishAt <= @Now ORDER BY w.PublishAt DESC, w.JobId DESC) AS v
                                                  WHERE a.Name = N'Alert 0' AND a.LastRunAt IS NOT NULL
                                                  EXCEPT
                                                  SELECT t.JobAlertId, t.JobId FROM JobPortal.JobAlertSent AS t WHERE t.SentAt >= @Now) AS e
                  UNION ALL
                  SELECT f.AlertId, 1 FROM (SELECT t.JobAlertId AS AlertId, t.JobId FROM JobPortal.JobAlertSent AS t JOIN JobPortal.JobAlert AS a ON a.Id = t.JobAlertId
                                            WHERE a.Name = N'Alert 0' AND a.AccountId IN (SELECT Id FROM #S) AND t.SentAt >= @Now
                                            EXCEPT
                                            SELECT a.Id, v.JobId FROM JobPortal.JobAlert AS a JOIN #S AS s ON s.Id = a.AccountId
                                            CROSS APPLY (SELECT TOP (100) w.JobId FROM JobPortal.fn_VisibleJob(a.AccountId) AS w JOIN #J AS j ON j.Id = w.JobId
                                                         WHERE w.PublishAt > DATEADD(DAY, -1, @Now) AND w.PublishAt <= @Now ORDER BY w.PublishAt DESC, w.JobId DESC) AS v
                                            WHERE a.Name = N'Alert 0' AND a.LastRunAt IS NOT NULL) AS f
                  UNION ALL
                  SELECT a.Id, 0 FROM JobPortal.JobAlert AS a JOIN #S AS s ON s.Id = a.AccountId WHERE a.Name = N'Alert 0' AND a.LastRunAt IS NOT NULL) AS x);
PRINT @Msg;

-- Q2 25 batches in a row
SET @Start = SYSDATETIME(); SET @i = 1;
WHILE @i <= 25
BEGIN
    INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'PLAN', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;
    SET @i += 1;
END
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME());
INSERT INTO @Bucket (Name, Ms) VALUES (N'Q2 25 batches (5,000 alerts), total', @Ms), (N'Q2 average per batch', @Ms / 25), (N'Q2 extrapolated to 500 batches (100,000 alerts)', @Ms / 25 * 500);
SET @Msg = (SELECT CONCAT(N'Q2 claimed ', SUM(AlertsClaimed), N', run ', SUM(AlertsRun), N', failed ', SUM(AlertsFailed), N', sent ', SUM(JobsSent), N', notices ', SUM(NoticesWritten)) FROM @B);
PRINT @Msg;
DELETE FROM @B;

BEGIN TRY
    INSERT INTO #Q
    SELECT 2, SUM(qs.execution_count), SUM(qs.total_logical_reads), SUM(qs.total_elapsed_time)
    FROM sys.dm_exec_query_stats AS qs CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS t
    WHERE t.objectid = OBJECT_ID(N'JobPortal.usp_AlertRun_Manage') AND SUBSTRING(t.text, qs.statement_start_offset / 2 + 1, 200) LIKE N'%INSERT INTO @Visible%';
    SET @Msg = (SELECT CONCAT(N'Q9 the visible-set statement during Q1 and Q2: executions ', b.Executions - ISNULL(a.Executions, 0), N', logical reads per execution ',
                              (b.Reads - ISNULL(a.Reads, 0)) / NULLIF(b.Executions - ISNULL(a.Executions, 0), 0), N', microseconds per execution ',
                              (b.ElapsedUs - ISNULL(a.ElapsedUs, 0)) / NULLIF(b.Executions - ISNULL(a.Executions, 0), 0))
                FROM #Q AS b LEFT JOIN #Q AS a ON a.Phase = 1 WHERE b.Phase = 2);
    PRINT @Msg;
END TRY
BEGIN CATCH
    PRINT N'Q9 skipped: no VIEW SERVER STATE';
END CATCH

-- Q3 an empty window: every alert due with its watermark now
UPDATE a SET WatermarkAt = SYSUTCDATETIME(), NextRunAt = DATEADD(SECOND, -1, SYSUTCDATETIME()) FROM JobPortal.JobAlert AS a JOIN #S AS s ON s.Id = a.AccountId;
SET @i = 1;
WHILE @i <= 2
BEGIN
    SET @Start = SYSDATETIME();
    INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'PLAN', @LeaseMinutes = 10, @BatchSize = 200;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q3 empty window, one batch of 200 (', CASE WHEN @i = 1 THEN N'cold' ELSE N'warm' END, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END
SET @Msg = (SELECT STRING_AGG(CONCAT(N'Q3 batch: claimed ', AlertsClaimed, N', run ', AlertsRun, N', sent ', JobsSent), N'; ') FROM @B);
PRINT @Msg;
DELETE FROM @B;

-- Q4 to Q8, each twice
CREATE TABLE #Sink1 (Id int, Name nvarchar(100), Frequency int, IsPaused bit, PausedBySystem bit, Search nvarchar(100), CategoryName nvarchar(200), HiringKind int,
                     DioceseName nvarchar(200), LastRunAt datetime2(3), NextRunAt datetime2(3), UnreadCount int);
SET @i = 1;
WHILE @i <= 2
BEGIN
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAlert_Manage @ActionId = 5, @AccountId = @SeekerS;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q4 the alert list of S (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAlert_Manage @ActionId = 7, @AccountId = @SeekerS, @Id = @AlertS, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q5 Alert Jobs of S, 3,000 sent rows, page 1 (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAlert_Manage @ActionId = 7, @AccountId = @SeekerS, @Id = @AlertS, @PageNumber = 30, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q5 Alert Jobs of S, page 30 (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @SeekerS, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q6 the notice list of S, 1,005 notices (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_AlertRun_Manage @ActionId = 4, @Name = @Lease, @Holder = 'PLAN', @LeaseMinutes = 10, @BatchSize = 100, @MaxAgeHours = 24;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q7 the mail claim of 100 accounts (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME();
    INSERT INTO @C EXEC JobPortal.usp_AlertRun_Manage @ActionId = 5, @Name = @Lease, @Holder = 'PLAN', @LeaseMinutes = 10, @BatchSize = 1000, @RetentionDays = 180;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'Q8 the clean-up of 1,000 notices (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END
SET @Msg = (SELECT STRING_AGG(CONCAT(N'Q8 deleted notices ', NoticesDeleted, N', sent rows ', SentDeleted), N'; ') FROM @C);
PRINT @Msg;

PRINT N'===== timings (ms)';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT CONCAT(Name, N': ', Ms) FROM @Bucket ORDER BY Seq;
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
