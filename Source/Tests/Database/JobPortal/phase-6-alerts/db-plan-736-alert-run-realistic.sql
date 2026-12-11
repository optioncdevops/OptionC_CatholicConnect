-- Plan check of the JP6 alert run on a REALISTIC platform (scripts 729, 732, 736; rule 0.28, not waived for Job Portal; PHASE.md D6-10), the companion of
-- db-plan-729-alert-run.sql (the worst case of the design). Cases Q1, Q2, Q9 and Q11 of .claude/phases/JobPortal/phase-6-alerts/TEST.md on these rows:
--   Jobs: 100,000 of an organization Poster over the last year (one every 315 seconds, about 274 a day), each open for 30 to 89 days after its publish; the
--   window of the run (the last day) holds 274. Audience by i % 20: 0 Everyone (5 %), 1-5 a diocese, 6-11 a vicariate, 12-19 a parish (the places of 5,000
--   real parishes). Seekers, alerts and notices as in db-plan-729-alert-run.sql: 20,000 seekers with 5 alerts each (no filter, a search "Plan 1", a category,
--   employment types [1, 2], the seeker's diocese), all due, watermark one day ago.
--   Measured (ms): Q1 one batch of 200 alerts (cold, warm); Q2 25 batches and the extrapolation to the whole queue of 100,000 alerts; Q9 the reads of the
--   visible-set statement; Q11 the jobs sent to every no-filter alert of Q1 equal the newest 100 that fn_VisibleJob shows its account.
-- Everything runs inside one transaction that is rolled back. Run: sqlcmd -C -I -b -i db-plan-736-alert-run-realistic.sql against optionccom_parish.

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
       CAST(DATEADD(DAY, 30 + i % 60, DATEADD(SECOND, -i * 315, @Now)) AS date), 2, DATEADD(SECOND, -i * 315, @Now),
       @Poster
FROM n;
SELECT j.Id, CAST(SUBSTRING(j.Title, 10, 10) AS int) AS i INTO #J FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (i);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, x.PlaceKind, x.PlaceId
FROM #J AS j
JOIN #P AS p ON p.n = (j.i * 7) % @Pn
CROSS APPLY (SELECT CAST(CASE WHEN j.i % 20 = 0 THEN 0 WHEN j.i % 20 <= 5 THEN 1 WHEN j.i % 20 <= 11 THEN 2 ELSE 3 END AS tinyint) AS PlaceKind,
                    CASE WHEN j.i % 20 = 0 THEN 0 WHEN j.i % 20 <= 5 THEN p.DioceseId WHEN j.i % 20 <= 11 THEN p.VicariateId ELSE p.Id END AS PlaceId) AS x;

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
SET @Msg = CONCAT(N'Data: jobs ', (SELECT COUNT(1) FROM #J), N' (window ', (SELECT COUNT(1) FROM #J WHERE i * 315 < 86400), N'), seekers ', (SELECT COUNT(1) FROM #S),
                  N', alerts ', (SELECT COUNT(1) FROM JobPortal.JobAlert AS a JOIN #S AS s ON s.Id = a.AccountId), N', notices ', (SELECT COUNT(1) FROM JobPortal.Notice AS n JOIN #S AS s ON s.Id = n.AccountId),
                  N', Everyone jobs ', (SELECT COUNT(1) FROM #J WHERE i % 20 = 0));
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

PRINT N'===== timings (ms)';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT CONCAT(Name, N': ', Ms) FROM @Bucket ORDER BY Seq;
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
