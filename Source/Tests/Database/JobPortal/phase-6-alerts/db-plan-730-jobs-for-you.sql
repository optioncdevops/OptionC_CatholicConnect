-- Plan check of Jobs for You (scripts 730, 733, 735: JobPortal.usp_JobForYou_Manage) on 100,000 rolled-back jobs (rule 0.28, not waived for Job Portal; PHASE.md
-- D6-11). Case Q10 of .claude/phases/JobPortal/phase-6-alerts/TEST.md. Two data sets, each in its own transaction that is rolled back:
--   W, the worst case of the design: 100,000 Open jobs posted in the last 60 days, every one with the audience Everyone (so every job is visible and scored),
--      three skills each from a pool of 200, employment type 1 + i % 6, workplace type 1 + i % 3; the seeker has 50 profile skills, two preferred employment
--      types, one workplace type and 5 Places I Would Work (dioceses): 87,498 jobs score.
--   R, a realistic platform: 100,000 jobs of the last year (one every 315 seconds), each open for 30 to 89 days after its publish; audience by i % 20: 0
--      Everyone (5 %), 1-5 a diocese, 6-11 a vicariate, 12-19 a parish, the places of 5,000 real parishes; every fifth job open to movers; three skills each
--      from 200; the seeker lives in the first of those parishes and has 10 profile skills, one preferred employment type, one workplace type and 2 Places I
--      Would Work (dioceses).
-- Measured (ms), each three times (the first is cold): page 1 and page 20 of 20, and a seeker with no signal; SET STATISTICS IO prints the reads of the last
-- page 1. The data line prints how many jobs are visible and how many score.
-- Run: sqlcmd -C -I -b -i db-plan-730-jobs-for-you.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ===== W: the worst case
BEGIN TRANSACTION;

DECLARE @Msg nvarchar(4000), @Start datetime2(7), @i int;
DECLARE @Bucket TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @P int, @V int, @D int;
SELECT TOP (1) @P = p.Id, @V = p.VicariateId, @D = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-plan30-poster@example.invalid', 3, 997000, N'Plan', N'Poster', 3, 4, NULL, NULL, NULL, 997000, N'Plan Org', 1, 1, @Now),
       (N'jp6-plan30-s@example.invalid', 3, 997001, N'Plan', N'S', 3, 1, @D, @V, @P, 997000, N'Plan Org', 1, 1, @Now),
       (N'jp6-plan30-none@example.invalid', 3, 997002, N'Plan', N'None', 3, 1, @D, @V, @P, 997000, N'Plan Org', 1, 1, @Now);
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-plan30-poster@example.invalid'), @S int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-plan30-s@example.invalid'),
        @None int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-plan30-none@example.invalid');

;WITH n AS (SELECT TOP (200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Skill (Name) SELECT CONCAT(N'JP6 Plan Skill ', k) FROM n;
SELECT s.Id, ROW_NUMBER() OVER (ORDER BY s.Id) - 1 AS k INTO #K FROM JobPortal.Skill AS s WHERE s.Name LIKE N'JP6 Plan Skill %';
CREATE UNIQUE CLUSTERED INDEX CX_K ON #K (k);

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, CreatedBy)
SELECT 3, 997000, 3, 997000, N'Plan Org', CONCAT(N'JP6 Plan30 ', i), @Cat, 1 + i % 6, N'<p>x</p>', 1 + i % 3, N'Somewhere', DATEADD(DAY, 30, @Today), 2,
       DATEADD(SECOND, -i * 50, @Now), @Poster
FROM n;
SELECT j.Id, CAST(SUBSTRING(j.Title, 12, 10) AS int) AS i INTO #J FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (i);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM #J;
INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
SELECT j.Id, k.Id, x.o FROM #J AS j CROSS JOIN (VALUES (0), (1), (2)) AS x (o) JOIN #K AS k ON k.k = (j.i * 7 + x.o * 61) % 200;

INSERT INTO JobPortal.Profile (AccountId) VALUES (@S);
INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder) SELECT @S, Id, 1 FROM #K WHERE k < 50;
INSERT INTO JobPortal.Preference (AccountId) VALUES (@S);
INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) VALUES (@S, 1), (@S, 2);
INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) VALUES (@S, 2);
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) SELECT TOP (5) @S, 1, d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND d.Id <> @D ORDER BY d.Id;

UPDATE STATISTICS JobPortal.Job; UPDATE STATISTICS JobPortal.JobAudience; UPDATE STATISTICS JobPortal.JobSkill;
SET @Msg = CONCAT(N'W data: jobs ', (SELECT COUNT(1) FROM #J), N' (all Everyone), job skills ', (SELECT COUNT(1) FROM JobPortal.JobSkill AS s JOIN #J AS j ON j.Id = s.JobId),
                  N', seeker skills ', (SELECT COUNT(1) FROM JobPortal.ProfileSkill WHERE AccountId = @S), N', places ', (SELECT COUNT(1) FROM JobPortal.PreferencePlace WHERE AccountId = @S),
                  N', visible ', (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@S)));
PRINT @Msg;

SET @i = 1;
WHILE @i <= 3
BEGIN
    IF @i = 3 SET STATISTICS IO ON;
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @S, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'W Q10a Jobs for You page 1 (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    IF @i = 3 SET STATISTICS IO OFF;
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @S, @PageNumber = 20, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'W Q10b Jobs for You page 20 (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @None, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'W Q10c a seeker with no signal (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END

PRINT N'===== W timings (ms)';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT CONCAT(Name, N': ', Ms) FROM @Bucket ORDER BY Seq;
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
GO

-- ===== R: a realistic platform
BEGIN TRANSACTION;

DECLARE @Msg nvarchar(4000), @Start datetime2(7), @i int;
DECLARE @Bucket TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);

CREATE TABLE #P (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL, VicariateId int NULL, DioceseId int NOT NULL);
INSERT INTO #P (Id, VicariateId, DioceseId)
SELECT TOP (5000) p.Id, p.VicariateId, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL ORDER BY p.Id;
DECLARE @Pn int = (SELECT COUNT(1) FROM #P);
DECLARE @P int, @V int, @D int;
SELECT @P = Id, @V = VicariateId, @D = DioceseId FROM #P WHERE n = 0;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-plan30-poster@example.invalid', 3, 997000, N'Plan', N'Poster', 3, 4, NULL, NULL, NULL, 997000, N'Plan Org', 1, 1, @Now),
       (N'jp6-plan30-s@example.invalid', 3, 997001, N'Plan', N'S', 3, 1, @D, @V, @P, 997000, N'Plan Org', 1, 1, @Now),
       (N'jp6-plan30-none@example.invalid', 3, 997002, N'Plan', N'None', 3, 1, @D, @V, @P, 997000, N'Plan Org', 1, 1, @Now);
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-plan30-poster@example.invalid'), @S int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-plan30-s@example.invalid'),
        @None int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-plan30-none@example.invalid');

;WITH n AS (SELECT TOP (200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Skill (Name) SELECT CONCAT(N'JP6 Plan Skill ', k) FROM n;
SELECT s.Id, ROW_NUMBER() OVER (ORDER BY s.Id) - 1 AS k INTO #K FROM JobPortal.Skill AS s WHERE s.Name LIKE N'JP6 Plan Skill %';
CREATE UNIQUE CLUSTERED INDEX CX_K ON #K (k);

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, OpenToMovers, CreatedBy)
SELECT 3, 997000, 3, 997000, N'Plan Org', CONCAT(N'JP6 Plan30 ', i), @Cat, 1 + i % 6, N'<p>x</p>', 1 + i % 3, N'Somewhere',
       CAST(DATEADD(DAY, 30 + i % 60, DATEADD(SECOND, -i * 315, @Now)) AS date), 2, DATEADD(SECOND, -i * 315, @Now), CASE WHEN i % 5 = 0 THEN 1 ELSE 0 END, @Poster
FROM n;
SELECT j.Id, CAST(SUBSTRING(j.Title, 12, 10) AS int) AS i INTO #J FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (i);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, x.PlaceKind, x.PlaceId
FROM #J AS j
JOIN #P AS p ON p.n = (j.i * 7) % @Pn
CROSS APPLY (SELECT CAST(CASE WHEN j.i % 20 = 0 THEN 0 WHEN j.i % 20 <= 5 THEN 1 WHEN j.i % 20 <= 11 THEN 2 ELSE 3 END AS tinyint) AS PlaceKind,
                    CASE WHEN j.i % 20 = 0 THEN 0 WHEN j.i % 20 <= 5 THEN p.DioceseId WHEN j.i % 20 <= 11 THEN p.VicariateId ELSE p.Id END AS PlaceId) AS x;
INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
SELECT j.Id, k.Id, x.o FROM #J AS j CROSS JOIN (VALUES (0), (1), (2)) AS x (o) JOIN #K AS k ON k.k = (j.i * 7 + x.o * 61) % 200;

INSERT INTO JobPortal.Profile (AccountId) VALUES (@S);
INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder) SELECT @S, Id, 1 FROM #K WHERE k < 10;
INSERT INTO JobPortal.Preference (AccountId) VALUES (@S);
INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) VALUES (@S, 1);
INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) VALUES (@S, 2);
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) SELECT TOP (2) @S, 1, x.DioceseId FROM (SELECT DISTINCT DioceseId FROM #P WHERE DioceseId <> @D) AS x ORDER BY x.DioceseId;

UPDATE STATISTICS JobPortal.Job; UPDATE STATISTICS JobPortal.JobAudience; UPDATE STATISTICS JobPortal.JobSkill;
SET @Msg = CONCAT(N'R data: jobs ', (SELECT COUNT(1) FROM #J), N', open ', (SELECT COUNT(1) FROM #J AS x JOIN JobPortal.Job AS j ON j.Id = x.Id WHERE j.ClosingDate >= @Today),
                  N', posted in the last 60 days and open ', (SELECT COUNT(1) FROM #J AS x JOIN JobPortal.Job AS j ON j.Id = x.Id WHERE j.ClosingDate >= @Today AND j.PublishAt >= DATEADD(DAY, -60, @Now)),
                  N', visible to the seeker ', (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@S)),
                  N', of them in the last 60 days ', (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@S) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE j.PublishAt >= DATEADD(DAY, -60, @Now)));
PRINT @Msg;

SET @i = 1;
WHILE @i <= 3
BEGIN
    IF @i = 3 SET STATISTICS IO ON;
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @S, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'R Q10a Jobs for You page 1 (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    IF @i = 3 SET STATISTICS IO OFF;
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @S, @PageNumber = 20, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'R Q10b Jobs for You page 20 (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @None, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket (Name, Ms) VALUES (CONCAT(N'R Q10c a seeker with no signal (run ', @i, N')'), DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END

PRINT N'===== R timings (ms)';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT CONCAT(Name, N': ', Ms) FROM @Bucket ORDER BY Seq;
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
GO
