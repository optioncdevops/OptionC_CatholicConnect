-- Plan check of the dashboards and reports (scripts 790 to 792: JobPortal.usp_Dashboard_Manage, JobPortal.usp_Report_Manage) on rolled-back data (rule 0.28, not
-- waived for Job Portal; PHASE.md D9-15). Cases Q1 to Q6 of .claude/phases/JobPortal/phase-9-dashboards/TEST.md. Two data sets, each in its own transaction that
-- is rolled back:
--   W, the worst case of the design: 100,000 jobs (10,000 of one organization unit U1: 6,000 Open, 1,000 Scheduled, 1,000 Draft, 2,000 Closed), 100,000
--      applications, all to U1's jobs (2,000 people, 10 per job, every status, 5 % minors), 100,000 interviews (one per application, spread over two years, 2,000
--      starting in the coming week), 100,000 invitations of U1, 100,000 kind-9 notices, and one measured seeker with 200 applications.
--   R, the realistic platform the owner expects (about 10,000 records): one large unit with 1,000 jobs and 8,000 applications, 50 smaller units with 20 jobs and
--      40 applications each (10,000 applications in all), 3,000 interviews, 2,000 invitations.
-- Measured (ms, the wall time of the EXEC including sending the rows to sqlcmd), each three times; the warm figure is the best of runs 2 and 3.
-- Targets (warm, D9-15): poster dashboard 300 ms R / 1 s W; seeker dashboard 100 ms; report page 300 ms R / 1 s W; export call (10,000 rows) 1 s R; a refused
-- export 300 ms.
-- Run: sqlcmd -C -I -b -i db-plan-791-792-dashboard-report.sql against optionccom_parish; read the PLAN lines (the result sets are printed too).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @Bucket TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @Start datetime2(7), @i int, @Msg nvarchar(4000);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @Today date = CAST(@Now AS date);
DECLARE @MonthFrom date = DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1);
DECLARE @MonthTo date = EOMONTH(@Today), @YearFrom date = DATEADD(DAY, -183, @Today), @YearTo date = DATEADD(DAY, 182, @Today);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);
DECLARE @Poster int, @Seeker int, @Set nchar(1), @OneJob int;

-- ================================================================== W
BEGIN TRANSACTION;
SET @Set = N'W';

-- 100 units (U1 is 990951), one poster each; 2,001 people (the last is the measured seeker)
;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp9-plan-W-p', k, N'@example.invalid'), 3, 9995000 + k, N'Plan', CONCAT(N'Poster', k), 2, 4, 990950 + k, CONCAT(N'JP9 Plan Unit ', k), 1, 1, @Now FROM n;
;WITH n AS (SELECT TOP (2001) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp9-plan-W-s', k, N'@example.invalid'), 3, 9996000 + k, CONCAT(N'First', k), CONCAT(N'Last', k % 977), 3, 1, @D, 9997999, N'JP9 Plan Seekers',
       CASE WHEN k % 20 = 0 THEN 0 ELSE 1 END, 1, @Now FROM n;
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) AS k, a.Id INTO #U FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp9-plan-W-p%';
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) - 1 AS k, a.Id INTO #S FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp9-plan-W-s%';
CREATE UNIQUE CLUSTERED INDEX CX_U ON #U (k); CREATE UNIQUE CLUSTERED INDEX CX_S ON #S (k);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT Id, 1, @Now FROM #S;
SELECT @Poster = Id FROM #U WHERE k = 1; SELECT @Seeker = Id FROM #S WHERE k = 2000;

-- the jobs: 10,000 of U1 in every state, 909 of each other unit (Open)
;WITH n AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS j FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ClosedAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 990951, 3, 990951, N'JP9 Plan Unit 1', CONCAT(N'JP9 Plan Job ', n.j, CASE WHEN n.j % 97 = 0 THEN N' organist' END), @Cat, 1, N'<p>x</p>', 1, N'Here',
       DATEADD(DAY, CASE WHEN n.j % 10 = 9 THEN -(n.j % 60) ELSE 1 + n.j % 40 END, @Today),
       CASE WHEN n.j % 10 = 7 THEN 1 WHEN n.j % 10 = 9 AND n.j % 20 = 9 THEN 3 ELSE 2 END,
       CASE WHEN n.j % 10 = 7 THEN NULL WHEN n.j % 10 = 8 THEN DATEADD(DAY, 1 + n.j % 9, @Now) ELSE DATEADD(MINUTE, -(n.j * 13 + 100), @Now) END,
       CASE WHEN n.j % 10 = 9 AND n.j % 20 = 9 THEN DATEADD(DAY, -(n.j % 60), @Now) END, 1, 2, 2, 1, @Poster
FROM n;
;WITH n AS (SELECT TOP (909) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS j FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 990950 + u.k, 3, 990950 + u.k, CONCAT(N'JP9 Plan Unit ', u.k), CONCAT(N'JP9 Plan Other ', u.k, N'-', n.j), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today),
       2, DATEADD(DAY, -10, @Now), 1, 2, 2, 1, u.Id
FROM #U AS u CROSS JOIN n WHERE u.k > 1;
SELECT ROW_NUMBER() OVER (ORDER BY j.Id) - 1 AS j, j.Id INTO #J FROM JobPortal.Job AS j WHERE j.OwnerKind = 3 AND j.OwnerId = 990951 AND j.CreatedBy = @Poster;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (j);
SELECT @OneJob = Id FROM #J WHERE j = 5;

-- 100,000 applications to U1's jobs: job k / 10, person k % 2000; the measured seeker gets 200 more to other units' jobs
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Application (JobId, AccountId, Status, ProfileSnapshot, AppliedAt, FirstViewedAt, IsNotQualified, StatusChangedAt)
SELECT j.Id, s.Id, 1 + n.k % 5, CONCAT(N'{"FirstName":"First', s.k, N'","LastName":"Last', s.k % 977, N'","Email":"jp9-plan-s', s.k, N'@example.invalid"}'),
       DATEADD(MINUTE, -(n.k * 3), @Now), CASE WHEN n.k % 3 = 0 THEN DATEADD(MINUTE, -(n.k * 2), @Now) END, CASE WHEN n.k % 7 = 0 THEN 1 ELSE 0 END, DATEADD(MINUTE, -(n.k * 2), @Now)
FROM n
JOIN #J AS j ON j.j = n.k / 10
JOIN #S AS s ON s.k = n.k % 2000;
INSERT INTO JobPortal.Application (JobId, AccountId, Status, ProfileSnapshot, AppliedAt)
SELECT TOP (200) j.Id, @Seeker, 1 + j.Id % 5, N'{"FirstName":"First2000","LastName":"Last","Email":"jp9-plan-s2000@example.invalid"}', DATEADD(HOUR, -(j.Id % 500), @Now)
FROM JobPortal.Job AS j WHERE j.OwnerId = 990952 AND j.OwnerKind = 3 ORDER BY j.Id;

-- 100,000 interviews (one per application of U1): spread over two years, every fiftieth in the coming week
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, MeetingLink, ProposedBy, ProposedAt, AnsweredAt, CancelledBy, CancelledAt)
SELECT a.Id, x.St, CASE WHEN a.k % 50 = 0 THEN DATEADD(MINUTE, 30 + a.k % 10000, CAST(@Now AS datetime2(0))) ELSE DATEADD(MINUTE, (a.k % 1051200) - 525600, CAST(@Now AS datetime2(0))) END,
       'Europe/London', 30, x.Md, CASE WHEN x.Md <> 2 THEN N'Office' END, CASE WHEN x.Md = 2 THEN N'https://meet.example.invalid/x' END, @Poster, @Now,
       CASE WHEN x.St IN (2, 3) THEN @Now END, CASE WHEN x.St = 4 THEN @Poster END, CASE WHEN x.St = 4 THEN @Now END
FROM (SELECT ap.Id, ROW_NUMBER() OVER (ORDER BY ap.Id) AS k FROM #J AS j JOIN JobPortal.Application AS ap ON ap.JobId = j.Id) AS a
CROSS APPLY (SELECT CAST(1 + (a.k * 7) % 4 AS tinyint) AS St, CAST(1 + a.k % 3 AS tinyint) AS Md) AS x;

-- 100,000 invitations of U1 (job j / 10, person (k + 1000) % 2000: never one of the job's applicants), a quarter Not Interested, a tenth Withdrawn
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Message, Status, SentAt, AnsweredAt, WithdrawnAt, WithdrawnBy)
SELECT j.Id, s.Id, 3, 990951, N'JP9 Plan Unit 1', @Poster, NULL, CASE WHEN n.k % 10 = 0 THEN 3 WHEN n.k % 4 = 0 THEN 2 ELSE 1 END, DATEADD(MINUTE, -(n.k * 4), @Now),
       CASE WHEN n.k % 10 <> 0 AND n.k % 4 = 0 THEN @Now END, CASE WHEN n.k % 10 = 0 THEN @Now END, CASE WHEN n.k % 10 = 0 THEN @Poster END
FROM n
JOIN #J AS j ON j.j = n.k / 10
JOIN #S AS s ON s.k = (n.k + 1000) % 2000;

-- 100,000 kind-9 notices (50 per person, a third unread)
;WITH n AS (SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Notice (AccountId, Kind, [Count], CreatedAt, ReadAt)
SELECT s.Id, 9, 1 + n.k % 4, DATEADD(HOUR, -n.k, @Now), CASE WHEN n.k % 3 <> 0 THEN @Now END FROM #S AS s CROSS JOIN n;

UPDATE STATISTICS JobPortal.Job; UPDATE STATISTICS JobPortal.Application; UPDATE STATISTICS JobPortal.Interview; UPDATE STATISTICS JobPortal.Invitation;
UPDATE STATISTICS JobPortal.Notice; UPDATE STATISTICS JobPortal.Account;
SET @Msg = CONCAT(N'PLAN W data: jobs of U1 ', (SELECT COUNT(1) FROM #J), N', jobs in all ', (SELECT COUNT(1) FROM JobPortal.Job WHERE OwnerKind = 3 AND OwnerId BETWEEN 990951 AND 991050),
                  N', applications of U1 ', (SELECT COUNT(1) FROM #J AS j JOIN JobPortal.Application AS a ON a.JobId = j.Id),
                  N', interviews ', (SELECT COUNT(1) FROM JobPortal.Interview WHERE ProposedBy = @Poster),
                  N' (next 7 days ', (SELECT COUNT(1) FROM JobPortal.Interview WHERE ProposedBy = @Poster AND StartsAt >= @Now AND StartsAt < DATEADD(DAY, 7, @Now)), N')',
                  N', invitations ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE InvitedBy = @Poster),
                  N', notices ', (SELECT COUNT(1) FROM #S AS s JOIN JobPortal.Notice AS n ON n.AccountId = s.Id),
                  N', applications of the measured seeker ', (SELECT COUNT(1) FROM JobPortal.Application WHERE AccountId = @Seeker));
PRINT @Msg;

SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Dashboard_Manage @ActionId = 1, @AccountId = @Poster; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q1 poster dashboard (U1) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Dashboard_Manage @ActionId = 2, @AccountId = @Seeker; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q2 seeker dashboard (200 applications) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '1'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 1 page 1 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '2', @PageNumber = 200, @PageSize = 50; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 2 last page run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '3', @State = 3; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 3 state Open run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '4'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 4 (most applications) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @Search = N'organist', @PostedFrom = @YearFrom, @PostedTo = @Today; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report search and posted dates run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '1'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 1 page 1 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '2', @PageNumber = 2000, @PageSize = 50; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 2 last page run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '3'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 3 (name) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '4', @Status = 2; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 4 status 2 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @Search = N'last12'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report name search run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @JobId = @OneJob, @NotQualified = 1; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report one job, not qualified run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @Poster, @StartsFrom = @MonthFrom, @StartsTo = @MonthTo; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q5 interview report this month page 1 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @Poster, @StartsFrom = @YearFrom, @StartsTo = @YearTo, @SortBy = '3'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q5 interview report 366 days sort 3 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @IsExport = 1, @ExportMaxRows = 10000; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q6 refused export (100,000 applicants) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @IsExport = 1, @ExportMaxRows = 10000, @Status = 3, @NotQualified = 0; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q6 applicant export (status 3, qualified) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @IsExport = 1, @ExportMaxRows = 10000; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q6 job export (10,000 jobs) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END

ROLLBACK TRANSACTION;
DROP TABLE IF EXISTS #U, #S, #J;

-- ================================================================== R
BEGIN TRANSACTION;
SET @Set = N'R';

-- 51 units (R1 = 990961 is the large one), 1,500 people
;WITH n AS (SELECT TOP (51) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp9-plan-R-p', k, N'@example.invalid'), 3, 9995500 + k, N'Plan', CONCAT(N'Poster', k), 2, 4, 990960 + k, CONCAT(N'JP9 Plan Unit R', k), 1, 1, @Now FROM n;
;WITH n AS (SELECT TOP (1500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp9-plan-R-s', k, N'@example.invalid'), 3, 9998000 + k, CONCAT(N'First', k), CONCAT(N'Last', k % 577), 3, 1, @D, 9997998, N'JP9 Plan Seekers R',
       CASE WHEN k % 20 = 0 THEN 0 ELSE 1 END, 1, @Now FROM n;
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) AS k, a.Id INTO #RU FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp9-plan-R-p%';
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) - 1 AS k, a.Id INTO #RS FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp9-plan-R-s%';
CREATE UNIQUE CLUSTERED INDEX CX_RU ON #RU (k); CREATE UNIQUE CLUSTERED INDEX CX_RS ON #RS (k);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT Id, 1, @Now FROM #RS;
SELECT @Poster = Id FROM #RU WHERE k = 1; SELECT @Seeker = Id FROM #RS WHERE k = 7;

;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS j FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ClosedAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 990961, 3, 990961, N'JP9 Plan Unit R1', CONCAT(N'JP9 Plan Job ', n.j, CASE WHEN n.j % 97 = 0 THEN N' organist' END), @Cat, 1, N'<p>x</p>', 1, N'Here',
       DATEADD(DAY, CASE WHEN n.j % 10 = 9 THEN -(n.j % 60) ELSE 1 + n.j % 40 END, @Today),
       CASE WHEN n.j % 10 = 7 THEN 1 WHEN n.j % 10 = 9 AND n.j % 20 = 9 THEN 3 ELSE 2 END,
       CASE WHEN n.j % 10 = 7 THEN NULL WHEN n.j % 10 = 8 THEN DATEADD(DAY, 1 + n.j % 9, @Now) ELSE DATEADD(MINUTE, -(n.j * 113 + 100), @Now) END,
       CASE WHEN n.j % 10 = 9 AND n.j % 20 = 9 THEN DATEADD(DAY, -(n.j % 60), @Now) END, 1, 2, 2, 1, @Poster
FROM n;
;WITH n AS (SELECT TOP (20) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS j FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 990960 + u.k, 3, 990960 + u.k, CONCAT(N'JP9 Plan Unit R', u.k), CONCAT(N'JP9 Plan Other ', u.k, N'-', n.j), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today),
       2, DATEADD(DAY, -10, @Now), 1, 2, 2, 1, u.Id
FROM #RU AS u CROSS JOIN n WHERE u.k > 1;
SELECT ROW_NUMBER() OVER (ORDER BY j.Id) - 1 AS j, j.Id, CASE WHEN j.OwnerId = 990961 THEN 1 ELSE 0 END AS Big INTO #RJ
FROM JobPortal.Job AS j WHERE j.OwnerKind = 3 AND j.OwnerId BETWEEN 990961 AND 991011;
CREATE UNIQUE CLUSTERED INDEX CX_RJ ON #RJ (j);
SELECT @OneJob = Id FROM #RJ WHERE j = 5;

-- 8,000 applications to R1 (8 per job) and 2,000 to the 1,000 other jobs (2 per job)
;WITH n AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Application (JobId, AccountId, Status, ProfileSnapshot, AppliedAt, FirstViewedAt, IsNotQualified, StatusChangedAt)
SELECT j.Id, s.Id, 1 + n.k % 5, CONCAT(N'{"FirstName":"First', s.k, N'","LastName":"Last', s.k % 577, N'","Email":"jp9-plan-r', s.k, N'@example.invalid"}'),
       DATEADD(MINUTE, -(n.k * 17), @Now), CASE WHEN n.k % 3 = 0 THEN @Now END, CASE WHEN n.k % 7 = 0 THEN 1 ELSE 0 END, @Now
FROM n
JOIN #RJ AS j ON j.j = CASE WHEN n.k < 8000 THEN n.k / 8 ELSE 1000 + (n.k - 8000) / 2 END
JOIN #RS AS s ON s.k = n.k % 1500;

-- 3,000 interviews (2,400 of R1), spread over a year, a tenth in the coming week
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, MeetingLink, ProposedBy, ProposedAt, AnsweredAt, CancelledBy, CancelledAt)
SELECT a.Id, x.St, CASE WHEN a.k % 10 = 0 THEN DATEADD(MINUTE, 30 + a.k % 10000, CAST(@Now AS datetime2(0))) ELSE DATEADD(MINUTE, (a.k * 173) % 525600 - 262800, CAST(@Now AS datetime2(0))) END,
       'Europe/London', 30, x.Md, CASE WHEN x.Md <> 2 THEN N'Office' END, CASE WHEN x.Md = 2 THEN N'https://meet.example.invalid/x' END, @Poster, @Now,
       CASE WHEN x.St IN (2, 3) THEN @Now END, CASE WHEN x.St = 4 THEN @Poster END, CASE WHEN x.St = 4 THEN @Now END
FROM (SELECT ap.Id, ROW_NUMBER() OVER (ORDER BY ap.Id) AS k FROM #RJ AS j JOIN JobPortal.Application AS ap ON ap.JobId = j.Id) AS a
CROSS APPLY (SELECT CAST(1 + (a.k * 7) % 4 AS tinyint) AS St, CAST(1 + a.k % 3 AS tinyint) AS Md) AS x
WHERE a.k % 10 < 3;

-- 2,000 invitations (1,500 of R1)
;WITH n AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Message, Status, SentAt, AnsweredAt, WithdrawnAt, WithdrawnBy)
SELECT j.Id, s.Id, 3, 990960 + CASE WHEN n.k < 1500 THEN 1 ELSE 2 + (n.k - 1500) / 20 END, N'JP9 Plan Unit R', u.Id, NULL,
       CASE WHEN n.k % 10 = 0 THEN 3 WHEN n.k % 4 = 0 THEN 2 ELSE 1 END, DATEADD(MINUTE, -(n.k * 40), @Now),
       CASE WHEN n.k % 10 <> 0 AND n.k % 4 = 0 THEN @Now END, CASE WHEN n.k % 10 = 0 THEN @Now END, CASE WHEN n.k % 10 = 0 THEN u.Id END
FROM n
JOIN #RJ AS j ON j.j = CASE WHEN n.k < 1500 THEN n.k % 1000 ELSE 1000 + (n.k - 1500) * 2 END
JOIN #RU AS u ON u.k = CASE WHEN n.k < 1500 THEN 1 ELSE 2 + (n.k - 1500) / 20 END
JOIN #RS AS s ON s.k = (n.k + 700) % 1500;

;WITH n AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Notice (AccountId, Kind, [Count], CreatedAt, ReadAt)
SELECT s.Id, 9, 1 + n.k % 4, DATEADD(HOUR, -n.k, @Now), CASE WHEN n.k % 3 <> 0 THEN @Now END FROM #RS AS s CROSS JOIN n;

UPDATE STATISTICS JobPortal.Job; UPDATE STATISTICS JobPortal.Application; UPDATE STATISTICS JobPortal.Interview; UPDATE STATISTICS JobPortal.Invitation;
UPDATE STATISTICS JobPortal.Notice; UPDATE STATISTICS JobPortal.Account;
SET @Msg = CONCAT(N'PLAN R data: jobs of R1 ', (SELECT COUNT(1) FROM #RJ WHERE Big = 1), N', jobs in all ', (SELECT COUNT(1) FROM #RJ),
                  N', applications ', (SELECT COUNT(1) FROM #RJ AS j JOIN JobPortal.Application AS a ON a.JobId = j.Id),
                  N' (of R1 ', (SELECT COUNT(1) FROM #RJ AS j JOIN JobPortal.Application AS a ON a.JobId = j.Id WHERE j.Big = 1), N')',
                  N', interviews ', (SELECT COUNT(1) FROM #RJ AS j JOIN JobPortal.Application AS a ON a.JobId = j.Id JOIN JobPortal.Interview AS i ON i.ApplicationId = a.Id),
                  N', invitations ', (SELECT COUNT(1) FROM #RU AS u JOIN JobPortal.Invitation AS i ON i.InvitedBy = u.Id),
                  N', applications of the measured seeker ', (SELECT COUNT(1) FROM JobPortal.Application WHERE AccountId = @Seeker));
PRINT @Msg;

SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Dashboard_Manage @ActionId = 1, @AccountId = @Poster; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q1 poster dashboard (R1) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Dashboard_Manage @ActionId = 2, @AccountId = @Seeker; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q2 seeker dashboard run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '1'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 1 page 1 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '2', @PageNumber = 20, @PageSize = 50; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 2 last page run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '3', @State = 3; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 3 state Open run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @SortBy = '4'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report sort 4 (most applications) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @Search = N'organist', @PostedFrom = @YearFrom, @PostedTo = @Today; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q3 job report search and posted dates run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '1'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 1 page 1 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '2', @PageNumber = 160, @PageSize = 50; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 2 last page run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '3'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 3 (name) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @SortBy = '4', @Status = 2; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report sort 4 status 2 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @Search = N'last12'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report name search run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @JobId = @OneJob, @NotQualified = 1; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q4 applicant report one job, not qualified run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @Poster, @StartsFrom = @MonthFrom, @StartsTo = @MonthTo; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q5 interview report this month page 1 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @Poster, @StartsFrom = @YearFrom, @StartsTo = @YearTo, @SortBy = '3'; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q5 interview report 366 days sort 3 run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @IsExport = 1, @ExportMaxRows = 5000; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q6 refused export (8,000 applicants over a cap of 5,000) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @Poster, @IsExport = 1, @ExportMaxRows = 10000; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q6 applicant export (8,000 rows) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @Poster, @IsExport = 1, @ExportMaxRows = 10000; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q6 job export (1,000 rows) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END
SET @i = 1; WHILE @i <= 3 BEGIN SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @Poster, @StartsFrom = @YearFrom, @StartsTo = @YearTo, @IsExport = 1, @ExportMaxRows = 10000; INSERT INTO @Bucket VALUES (CONCAT(@Set, N' Q6 interview export (366 days) run ', @i), DATEDIFF(MILLISECOND, @Start, SYSDATETIME())); SET @i += 1; END

ROLLBACK TRANSACTION;
DROP TABLE IF EXISTS #RU, #RS, #RJ;

-- the figures: every run, then the warm figure (best of runs 2 and 3)
DECLARE @Line nvarchar(400);
DECLARE figures CURSOR LOCAL FAST_FORWARD FOR
    SELECT CONCAT(N'PLAN ', LEFT(b.Name, LEN(b.Name) - 6), N': ', STRING_AGG(CONCAT(b.Ms, N''), N' / ') WITHIN GROUP (ORDER BY b.Seq), N' ms, warm ',
                  MIN(CASE WHEN RIGHT(b.Name, 1) IN (N'2', N'3') THEN b.Ms END), N' ms')
    FROM @Bucket AS b GROUP BY LEFT(b.Name, LEN(b.Name) - 6) ORDER BY MIN(b.Seq);
OPEN figures;
FETCH NEXT FROM figures INTO @Line;
WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT @Line;
    FETCH NEXT FROM figures INTO @Line;
END
CLOSE figures;
DEALLOCATE figures;
