-- Plan check of the JP3 visibility rule (fn_VisibleJob with the movers' part, script 706) and the Places I Would Work picker (usp_Preference_Manage 3) on 100,000
-- rolled-back jobs (the 100,000-row check of rule 0.28; not waived for JobPortal). Scripts 696, 697, 703 to 707 applied (707 re-creates fn_VisibleJob in the
-- shape this check showed fast: the 706 shape with an OR took 9 s and 23 million JobAudience reads for the COUNT of a seeker who chose a whole diocese).
--   Jobs: 100,000 of a Diocese Poster, built as in db-plan-697-visibility.sql (states by i % 10: 0-5 Open, 6 Scheduled, 7 Closed, 8 Draft, 9 closing date passed;
--   audiences by (i / 10) % 100: 0 Everyone, 1-3 the home diocese, vicariate and parish of the seekers, 4-39 other dioceses, 40-59 other vicariates, 60-99 one of
--   5,000 other parishes; every 7th job a second parish), and OpenToMovers = 1 on every job with an even i.
--   Seekers (all living in the same home parish): S0 no preference place (the JP2 rule alone), S5 five places (a diocese, a vicariate and three parishes taken
--   from the lists the audiences use), SD one place: the diocese with the most live parishes (the widest overlap, every parish inside it).
--   Measured, each run twice (the warm run is reported): the JP4 query shape (one page of 20 by PublishAt DESC, then Id, and the COUNT) for S0, S5 and SD, then the
--   picker of a seeker for dioceses, vicariates and parishes, with and without a search. SET STATISTICS IO prints the logical reads per table; SET STATISTICS
--   PROFILE prints the plans of the S5 queries in the warm run (look for IX_JobAudience_Place and IX_PreferencePlace / PK_PreferencePlace).
--   The counts are compared with a brute-force query written without fn_VisibleJob and fn_PlaceOverlap.
-- Everything runs inside one transaction that is rolled back. Run: sqlcmd -C -I -b -i db-plan-706-visibility.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @D int, @V int, @P int, @Msg nvarchar(4000);
SELECT TOP (1) @D = p.DioceseId, @V = p.VicariateId, @P = p.Id
FROM dbo.Parish AS p
JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL
ORDER BY p.Id;

CREATE TABLE #D (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
CREATE TABLE #V (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
CREATE TABLE #P (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
INSERT INTO #D (Id) SELECT Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> @D ORDER BY Id;
INSERT INTO #V (Id) SELECT v.Id FROM dbo.Vicariate AS v JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0 WHERE v.IsDeleted = 0 AND v.Id <> @V ORDER BY v.Id;
INSERT INTO #P (Id) SELECT TOP (5000) Id FROM dbo.Parish WHERE IsDeleted = 0 AND MainParishId IS NULL AND Id <> @P ORDER BY Id;
DECLARE @Dn int = (SELECT COUNT(1) FROM #D), @Vn int = (SELECT COUNT(1) FROM #V), @Pn int = (SELECT COUNT(1) FROM #P);
DECLARE @Wide int = (SELECT TOP (1) p.DioceseId FROM dbo.Parish AS p JOIN #D ON #D.Id = p.DioceseId WHERE p.IsDeleted = 0 GROUP BY p.DioceseId ORDER BY COUNT(1) DESC, p.DioceseId);
SET @Msg = CONCAT(N'Home: diocese ', @D, N', vicariate ', @V, N', parish ', @P, N'. Other places: ', @Dn, N' dioceses, ', @Vn, N' vicariates, ', @Pn, N' parishes. Widest diocese ', @Wide,
             N' (', (SELECT COUNT(1) FROM dbo.Parish WHERE DioceseId = @Wide AND IsDeleted = 0), N' live parishes).');
PRINT @Msg;

-- accounts: the Diocese Poster (owner of every job) and three seekers of the home parish
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D, NULL, N'jp3-plan-poster@example.invalid', 0x00, N'Plan', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, 2, u.DioceseId, 1, 1, SYSUTCDATETIME() FROM dbo.UserDetails AS u WHERE u.Email = N'jp3-plan-poster@example.invalid';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, DioceseId, VicariateId, ParishId,
                               IsAdult, IsActive, LastSignInAt)
VALUES (N'jp3-plan-s0@example.invalid', 3, 990411, N'Plan', N'S0', 3, 1, 990411, N'Plan Organization', @D, @V, @P, 1, 1, SYSUTCDATETIME()),
       (N'jp3-plan-s5@example.invalid', 3, 990412, N'Plan', N'S5', 3, 1, 990411, N'Plan Organization', @D, @V, @P, 1, 1, SYSUTCDATETIME()),
       (N'jp3-plan-sd@example.invalid', 3, 990413, N'Plan', N'SD', 3, 1, 990411, N'Plan Organization', @D, @V, @P, 1, 1, SYSUTCDATETIME());
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-plan-poster@example.invalid'),
        @S0 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-plan-s0@example.invalid'),
        @S5 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-plan-s5@example.invalid'),
        @SD int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-plan-sd@example.invalid');
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);

-- the preference places, saved through the procedure (S5: #D n 5, #V n 7, #P n 11, 101, 1001; SD: the widest diocese)
DECLARE @R TABLE (Result int);
DECLARE @Json nvarchar(max);
SET @Json = CONCAT(N'[{"Kind":1,"Id":', (SELECT Id FROM #D WHERE n = 5), N'},{"Kind":2,"Id":', (SELECT Id FROM #V WHERE n = 7), N'},{"Kind":3,"Id":', (SELECT Id FROM #P WHERE n = 11),
                   N'},{"Kind":3,"Id":', (SELECT Id FROM #P WHERE n = 101), N'},{"Kind":3,"Id":', (SELECT Id FROM #P WHERE n = 1001), N'}]');
INSERT INTO @R EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @S5, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = @Json;
SET @Json = CONCAT(N'[{"Kind":1,"Id":', @Wide, N'}]');
INSERT INTO @R EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SD, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = @Json;
SET @Msg = CONCAT(N'Preference saves: ', (SELECT STRING_AGG(CONCAT(Result, N''), N',') FROM @R), N' (expected 1,1); S5 places ', (SELECT COUNT(1) FROM JobPortal.PreferencePlace WHERE AccountId = @S5));
PRINT @Msg;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, OpenToMovers, CreatedBy)
SELECT 1, @D, 1, @D, N'Plan Diocese', CONCAT(N'JP3 Plan ', i), @Category, 1 + i % 6, N'<p>x</p>', 1, N'Somewhere',
       CASE WHEN i % 10 = 9 THEN DATEADD(DAY, -5, @Today) ELSE DATEADD(DAY, 30 + i % 60, @Today) END,
       CASE WHEN i % 10 = 7 THEN 3 WHEN i % 10 = 8 THEN 1 ELSE 2 END,
       CASE WHEN i % 10 = 8 THEN NULL WHEN i % 10 = 6 THEN DATEADD(DAY, 3, @Now) ELSE DATEADD(MINUTE, -i, @Now) END,
       CASE WHEN i % 2 = 0 THEN 1 ELSE 0 END,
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
UPDATE STATISTICS JobPortal.Job;
UPDATE STATISTICS JobPortal.JobAudience;
UPDATE STATISTICS JobPortal.PreferencePlace;

-- the expected counts, brute force: an Open plan job is visible when an audience row is Everyone or a home place, or (OpenToMovers and) an audience place equals,
-- contains or lies inside (live) a preference place
DECLARE @Seekers TABLE (AccountId int PRIMARY KEY, Expected int NULL);
INSERT INTO @Seekers (AccountId) VALUES (@S0), (@S5), (@SD);
UPDATE s SET Expected =
    (SELECT COUNT(1)
     FROM JobPortal.Job AS j JOIN #J ON #J.Id = j.Id
     WHERE j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= SYSUTCDATETIME() AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date)
       AND EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au
                   WHERE au.JobId = j.Id
                     AND (   (au.PlaceKind = 0)
                          OR (au.PlaceKind = 1 AND au.PlaceId = @D) OR (au.PlaceKind = 2 AND au.PlaceId = @V) OR (au.PlaceKind = 3 AND au.PlaceId = @P)
                          OR (j.OpenToMovers = 1 AND EXISTS
                              (SELECT 1 FROM JobPortal.PreferencePlace AS pp
                               LEFT JOIN dbo.Parish AS ap ON au.PlaceKind = 3 AND ap.Id = au.PlaceId
                               LEFT JOIN dbo.Vicariate AS av ON au.PlaceKind = 2 AND av.Id = au.PlaceId
                               LEFT JOIN dbo.Parish AS pp3 ON pp.PlaceKind = 3 AND pp3.Id = pp.PlaceId
                               LEFT JOIN dbo.Vicariate AS pv2 ON pp.PlaceKind = 2 AND pv2.Id = pp.PlaceId
                               WHERE pp.AccountId = s.AccountId
                                 AND (   (pp.PlaceKind = au.PlaceKind AND pp.PlaceId = au.PlaceId)
                                      -- the audience place contains the preference place
                                      OR (au.PlaceKind = 1 AND pp.PlaceKind = 2 AND pv2.DioceseId = au.PlaceId)
                                      OR (au.PlaceKind = 1 AND pp.PlaceKind = 3 AND pp3.DioceseId = au.PlaceId)
                                      OR (au.PlaceKind = 2 AND pp.PlaceKind = 3 AND pp3.VicariateId = au.PlaceId)
                                      -- the audience place lies inside the preference place (live)
                                      OR (pp.PlaceKind = 1 AND au.PlaceKind = 2 AND av.DioceseId = pp.PlaceId AND av.IsDeleted = 0)
                                      OR (pp.PlaceKind = 1 AND au.PlaceKind = 3 AND ap.DioceseId = pp.PlaceId AND ap.IsDeleted = 0)
                                      OR (pp.PlaceKind = 2 AND au.PlaceKind = 3 AND ap.VicariateId = pp.PlaceId AND ap.IsDeleted = 0)))))))
FROM @Seekers AS s;
SET @Msg = CONCAT(N'Rows: ', (SELECT COUNT(1) FROM #J), N' plan jobs, ', (SELECT COUNT(1) FROM JobPortal.JobAudience AS au JOIN #J ON #J.Id = au.JobId), N' plan audience rows; ',
             N'expected visible: S0 ', (SELECT Expected FROM @Seekers WHERE AccountId = @S0), N', S5 ', (SELECT Expected FROM @Seekers WHERE AccountId = @S5),
             N', SD ', (SELECT Expected FROM @Seekers WHERE AccountId = @SD));
PRINT @Msg;

DECLARE @Start datetime2(7), @Run int = 1, @Count int, @Who int, @Name nvarchar(10), @k int;
WHILE @Run <= 2
BEGIN
    PRINT CONCAT(N'===== run ', @Run, CASE WHEN @Run = 1 THEN N' (cold)' ELSE N' (warm, reported)' END);
    IF @Run = 2 SET STATISTICS IO ON;
    SET @k = 1;
    WHILE @k <= 3
    BEGIN
        SELECT @Who = CASE @k WHEN 1 THEN @S0 WHEN 2 THEN @S5 ELSE @SD END, @Name = CASE @k WHEN 1 THEN N'S0' WHEN 2 THEN N'S5' ELSE N'SD' END;
        IF @Run = 2 AND @k = 2 SET STATISTICS PROFILE ON;

        SET @Start = SYSDATETIME();
        SELECT j.Id, j.Title, j.PublishAt, j.ClosingDate
        FROM JobPortal.fn_VisibleJob(@Who) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        ORDER BY j.PublishAt DESC, j.Id DESC
        OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY;
        PRINT CONCAT(N'T', @k, N'a ', @Name, N' page 1 of 20 by PublishAt desc: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');

        SET @Start = SYSDATETIME();
        SELECT @Count = COUNT(1) FROM JobPortal.fn_VisibleJob(@Who);
        PRINT CONCAT(N'T', @k, N'b ', @Name, N' COUNT = ', @Count, N': ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
        SET STATISTICS PROFILE OFF;
        SET @k += 1;
    END

    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @S5, @PlaceKind = 1, @PageNumber = 1, @PageSize = 20;
    PRINT CONCAT(N'T4 picker dioceses page 1: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @S5, @PlaceKind = 2, @PageNumber = 1, @PageSize = 20;
    PRINT CONCAT(N'T5 picker vicariates page 1: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @S5, @PlaceKind = 3, @PageNumber = 1, @PageSize = 20;
    PRINT CONCAT(N'T6 picker parishes page 1, no search: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @S5, @PlaceKind = 3, @PageNumber = 400, @PageSize = 20;
    PRINT CONCAT(N'T7 picker parishes page 400, no search: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @S5, @PlaceKind = 3, @PageNumber = 1, @PageSize = 20, @Search = N'St';
    PRINT CONCAT(N'T8 picker parishes searched "St": ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @S5, @PlaceKind = 3, @DioceseId = @Wide, @PageNumber = 1, @PageSize = 20;
    PRINT CONCAT(N'T9 picker parishes of the widest diocese: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
    SET STATISTICS IO OFF;
    SET @Run += 1;
END

SELECT @k = 1;
WHILE @k <= 3
BEGIN
    SELECT @Who = CASE @k WHEN 1 THEN @S0 WHEN 2 THEN @S5 ELSE @SD END, @Name = CASE @k WHEN 1 THEN N'S0' WHEN 2 THEN N'S5' ELSE N'SD' END;
    SELECT @Count = COUNT(1) FROM JobPortal.fn_VisibleJob(@Who) AS v JOIN #J ON #J.Id = v.JobId;
    SET @Msg = CONCAT(N'Check ', @Name, N': visible plan jobs = ', @Count, N' (expected ', (SELECT Expected FROM @Seekers WHERE AccountId = @Who), N') ',
                 CASE WHEN @Count = (SELECT Expected FROM @Seekers WHERE AccountId = @Who) THEN N'PASS' ELSE N'FAIL' END);
    PRINT @Msg;
    SET @k += 1;
END

ROLLBACK TRANSACTION;
PRINT N'db-plan-706: rolled back.';
