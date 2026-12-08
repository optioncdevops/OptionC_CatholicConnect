-- Plan check of the JP2 visibility rule and the place picker on 100,000 rolled-back jobs (the 100,000-row check of rule 0.28; it was NOT waived for JP2, so this
-- replaces the smaller check in db-test-696-audience.sql). Scripts 696 and 697 applied.
--   Jobs: 100,000 of a Diocese Poster, states mixed by i % 10 (0-5 Open, 6 Scheduled, 7 Closed by hand, 8 Draft, 9 closing date passed). Audiences by (i / 10) % 100, independent of the
--   state: 0 Everyone, 1 the test seeker's diocese, 2 its vicariate, 3 its parish (4,000 jobs, 2,400 of them Open and visible to the seeker), 4-39 one of the other live dioceses,
--   40-59 one of the other live vicariates, 60-99 one of 5,000 other main parishes; every 7th job also gets a second parish, so about 114,000 audience rows.
--   Real dbo.Diocese, dbo.Vicariate and dbo.Parish ids are used.
--   Measured, each run twice (the second, warm run is the one reported): the JP4 query shape - one page of 20 of fn_VisibleJob joined to JobPortal.Job by
--   PublishAt DESC (then Id), and the COUNT - for a seeker with a parish and for one with no place (an organization user); then the picker of the Diocese Poster
--   (usp_JobAudience_Manage 3) for dioceses, vicariates and parishes, with and without a search.
--   SET STATISTICS IO prints the logical reads per table; SET STATISTICS PROFILE prints the plan of the seeker queries (look for IX_JobAudience_Place).
-- Everything runs inside one transaction that is rolled back. Run: sqlcmd -C -I -b -i db-plan-697-visibility.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @D int, @V int, @P int;
SELECT TOP (1) @D = p.DioceseId, @V = p.VicariateId, @P = p.Id
FROM dbo.Parish AS p
JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL
ORDER BY p.Id;

-- numbered lists of the other real places
CREATE TABLE #D (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
CREATE TABLE #V (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
CREATE TABLE #P (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
INSERT INTO #D (Id) SELECT Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> @D ORDER BY Id;
INSERT INTO #V (Id) SELECT v.Id FROM dbo.Vicariate AS v JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0 WHERE v.IsDeleted = 0 AND v.Id <> @V ORDER BY v.Id;
INSERT INTO #P (Id) SELECT TOP (5000) Id FROM dbo.Parish WHERE IsDeleted = 0 AND MainParishId IS NULL AND Id <> @P ORDER BY Id;
DECLARE @Dn int = (SELECT COUNT(1) FROM #D), @Vn int = (SELECT COUNT(1) FROM #V), @Pn int = (SELECT COUNT(1) FROM #P);
PRINT CONCAT(N'Seeker places: diocese ', @D, N', vicariate ', @V, N', parish ', @P, N'. Other places used: ', @Dn, N' dioceses, ', @Vn, N' vicariates, ', @Pn, N' parishes.');

-- accounts: a Diocese Poster of @D (owner of every job), a seeker in @P, a seeker with no place
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D, NULL, N'jp2-plan-poster@example.invalid', 0x00, N'Plan', N'Poster', 1, 1, 0, 0),
       (@D, @P, N'jp2-plan-seeker@example.invalid', 0x00, N'Plan', N'Seeker', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, CASE WHEN u.ParishId IS NULL THEN 2 ELSE 1 END, u.DioceseId, p.VicariateId, u.ParishId, 1, 1, SYSUTCDATETIME()
FROM dbo.UserDetails AS u LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
WHERE u.Email IN (N'jp2-plan-poster@example.invalid', N'jp2-plan-seeker@example.invalid');
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, LastSignInAt)
VALUES (N'jp2-plan-noplace@example.invalid', 3, 990401, N'Plan', N'Nowhere', 3, 1, NULL, NULL, 1, SYSUTCDATETIME());
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2-plan-poster@example.invalid'),
        @Seeker int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2-plan-seeker@example.invalid'),
        @NoPlace int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2-plan-noplace@example.invalid');
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);

-- 100,000 jobs; Title carries the row number so the audience can be joined back
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, CreatedBy)
SELECT 1, @D, 1, @D, N'Plan Diocese', CONCAT(N'JP2 Plan ', i), @Category, 1 + i % 6, N'<p>x</p>', 1, N'Somewhere',
       CASE WHEN i % 10 = 9 THEN DATEADD(DAY, -5, @Today) ELSE DATEADD(DAY, 30 + i % 60, @Today) END,
       CASE WHEN i % 10 = 7 THEN 3 WHEN i % 10 = 8 THEN 1 ELSE 2 END,
       CASE WHEN i % 10 = 8 THEN NULL WHEN i % 10 = 6 THEN DATEADD(DAY, 3, @Now) ELSE DATEADD(MINUTE, -i, @Now) END,
       @Poster
FROM n;
SELECT j.Id, CAST(SUBSTRING(j.Title, 10, 10) AS int) AS i INTO #J FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (i);

INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, x.PlaceKind, x.PlaceId
FROM #J AS j
CROSS APPLY (SELECT (j.i / 10) % 100 AS b) AS k
CROSS APPLY (SELECT CAST(CASE WHEN k.b = 0 THEN 0 WHEN k.b = 1 OR k.b BETWEEN 4 AND 39 THEN 1 WHEN k.b = 2 OR k.b BETWEEN 40 AND 59 THEN 2 ELSE 3 END AS tinyint) AS PlaceKind,
                    CASE WHEN k.b = 0 THEN 0 WHEN k.b = 1 THEN @D WHEN k.b = 2 THEN @V WHEN k.b = 3 THEN @P
                         WHEN k.b BETWEEN 4 AND 39 THEN (SELECT Id FROM #D WHERE n = j.i % @Dn)
                         WHEN k.b BETWEEN 40 AND 59 THEN (SELECT Id FROM #V WHERE n = j.i % @Vn)
                         ELSE (SELECT Id FROM #P WHERE n = j.i % @Pn) END AS PlaceId) AS x;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, 3, pp.Id
FROM #J AS j JOIN #P AS pp ON pp.n = (j.i * 7 + 1) % @Pn
WHERE j.i % 7 = 0 AND (j.i / 10) % 100 > 3
  AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = j.Id AND au.PlaceKind = 3 AND au.PlaceId = pp.Id);

DECLARE @Jobs int = (SELECT COUNT(1) FROM #J), @Rows int = (SELECT COUNT(1) FROM JobPortal.JobAudience AS au JOIN #J ON #J.Id = au.JobId),
        @AllJobs int = (SELECT COUNT(1) FROM JobPortal.Job), @AllRows int = (SELECT COUNT(1) FROM JobPortal.JobAudience),
        @Expected int = (SELECT COUNT(1) FROM #J WHERE i % 10 BETWEEN 0 AND 5 AND (i / 10) % 100 BETWEEN 0 AND 3);
PRINT CONCAT(N'Rows: ', @Jobs, N' plan jobs, ', @Rows, N' plan audience rows (table totals: ', @AllJobs, N' jobs, ', @AllRows, N' audience rows); expected visible plan jobs for the seeker: ', @Expected);
UPDATE STATISTICS JobPortal.Job;
UPDATE STATISTICS JobPortal.JobAudience;

DECLARE @Start datetime2(7), @Run int = 1, @Count int;
WHILE @Run <= 2
BEGIN
    PRINT CONCAT(N'===== run ', @Run, CASE WHEN @Run = 1 THEN N' (cold)' ELSE N' (warm, reported)' END);
    SET STATISTICS IO ON;
    IF @Run = 2 SET STATISTICS PROFILE ON;

    SET @Start = SYSDATETIME();
    SELECT j.Id, j.Title, j.PublishAt, j.ClosingDate
    FROM JobPortal.fn_VisibleJob(@Seeker) AS v
    JOIN JobPortal.Job AS j ON j.Id = v.JobId
    ORDER BY j.PublishAt DESC, j.Id DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY;
    PRINT CONCAT(N'T1 seeker with a parish, page 1 of 20 by PublishAt desc: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');

    SET @Start = SYSDATETIME();
    SELECT j.Id, j.Title, j.PublishAt, j.ClosingDate
    FROM JobPortal.fn_VisibleJob(@Seeker) AS v
    JOIN JobPortal.Job AS j ON j.Id = v.JobId
    ORDER BY j.PublishAt DESC, j.Id DESC
    OFFSET 1980 ROWS FETCH NEXT 20 ROWS ONLY;
    PRINT CONCAT(N'T2 seeker with a parish, page 100 of 20: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');

    SET @Start = SYSDATETIME();
    SELECT @Count = COUNT(1) FROM JobPortal.fn_VisibleJob(@Seeker);
    PRINT CONCAT(N'T3 seeker with a parish, COUNT = ', @Count, N': ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');

    SET @Start = SYSDATETIME();
    SELECT j.Id, j.Title, j.PublishAt, j.ClosingDate
    FROM JobPortal.fn_VisibleJob(@NoPlace) AS v
    JOIN JobPortal.Job AS j ON j.Id = v.JobId
    ORDER BY j.PublishAt DESC, j.Id DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY;
    PRINT CONCAT(N'T4 seeker with no place, page 1 of 20: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');

    SET @Start = SYSDATETIME();
    SELECT @Count = COUNT(1) FROM JobPortal.fn_VisibleJob(@NoPlace);
    PRINT CONCAT(N'T5 seeker with no place, COUNT = ', @Count, N': ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET STATISTICS PROFILE OFF;

    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @Poster, @PlaceKind = 1, @PageNumber = 1, @PageSize = 20;
    PRINT CONCAT(N'T6 picker, Diocese Poster, dioceses page 1: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @Poster, @PlaceKind = 2, @PageNumber = 1, @PageSize = 20;
    PRINT CONCAT(N'T7 picker, Diocese Poster, vicariates page 1: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @Poster, @PlaceKind = 3, @PageNumber = 1, @PageSize = 20;
    PRINT CONCAT(N'T8 picker, Diocese Poster, parishes page 1, no search: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @Poster, @PlaceKind = 3, @PageNumber = 400, @PageSize = 20;
    PRINT CONCAT(N'T9 picker, Diocese Poster, parishes page 400, no search: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @Poster, @PlaceKind = 3, @PageNumber = 1, @PageSize = 20, @Search = N'St';
    PRINT CONCAT(N'T10 picker, Diocese Poster, parishes searched "St": ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @Poster, @PlaceKind = 1, @PageNumber = 1, @PageSize = 20, @Search = N'Diocese of B';
    PRINT CONCAT(N'T11 picker, Diocese Poster, dioceses searched "Diocese of B": ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET STATISTICS IO OFF;
    SET @Run += 1;
END

SELECT @Count = COUNT(1) FROM JobPortal.fn_VisibleJob(@Seeker) AS v JOIN #J ON #J.Id = v.JobId;
PRINT CONCAT(N'Check: visible plan jobs for the seeker = ', @Count, N' (expected ', @Expected, N')');

ROLLBACK TRANSACTION;
PRINT N'db-plan-697: rolled back.';
