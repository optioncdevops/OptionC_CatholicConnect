-- Plan check of the JP4 lists (scripts 709 to 711) on 100,000 rolled-back jobs and 100,000 rolled-back applications (the 100,000-row check of rule 0.28; not waived
-- for Job Portal). Case P1 to P3 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md.
--   Jobs: 100,000 of a Diocese Poster, built as in phase-3 db-plan-706-visibility.sql (states by i % 10: 0-5 Open, 6 Scheduled, 7 Closed, 8 Draft, 9 closing date
--   passed; audiences by (i / 10) % 100: 0 Everyone, 1-3 the home diocese, vicariate and parish of the seeker, 4-39 other dioceses, 40-59 other vicariates, 60-99
--   one of 5,000 other parishes), employment type 1 + i % 6, workplace type 1 + i % 3, two categories, salary shown on every 4th job.
--   Accounts: the seeker S (home parish) and 1,000 other seekers. Applications: 100 per other seeker and 300 of S (100,300 rows, each with one history row);
--   S has 200 saved jobs, 50 Recently Viewed rows and 100 external jobs marked "I applied".
--   Measured, each run twice (the warm run is reported): Find Jobs (usp_JobSearch_Manage 2) with no filter, a search, the filters, sort 2 and 3, a deep page; the job
--   page (3); the employer's jobs (5); Saved Jobs and Recently Viewed (usp_SavedJob_Manage 3, 4); My Applications (usp_Application_Manage 5) with and without the
--   status filter; the apply form (usp_Application_Manage 3). SET STATISTICS IO prints the logical reads per table in the warm run.
-- Everything runs inside one transaction that is rolled back. Run: sqlcmd -C -I -b -i db-plan-709-find-jobs.sql against optionccom_parish.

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

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D, NULL, N'jp4-plan-poster@example.invalid', 0x00, N'Plan', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, 2, u.DioceseId, 1, 1, SYSUTCDATETIME() FROM dbo.UserDetails AS u WHERE u.Email = N'jp4-plan-poster@example.invalid';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, DioceseId, VicariateId, ParishId,
                               IsAdult, IsActive, LastSignInAt)
VALUES (N'jp4-plan-s@example.invalid', 3, 990451, N'Plan', N'S', 3, 1, 990451, N'Plan Organization', @D, @V, @P, 1, 1, SYSUTCDATETIME());
;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp4-plan-o', i, N'@example.invalid'), 3, 991000 + i, N'Plan', CONCAT(N'O', i), 3, 1, 990451, N'Plan Organization', 1, 1, SYSUTCDATETIME() FROM n;
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-plan-poster@example.invalid'),
        @S int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-plan-s@example.invalid');
SELECT a.Id, ROW_NUMBER() OVER (ORDER BY a.Id) - 1 AS n INTO #O FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp4-plan-o%@example.invalid';
CREATE UNIQUE CLUSTERED INDEX CX_O ON #O (n);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Cat2 int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 AND Id <> @Cat ORDER BY Id);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, SalaryFrom, SalaryTo, ShowSalary, CreatedBy)
SELECT 1, @D, 1, @D, N'Plan Diocese', CONCAT(N'JP4 Plan ', i), CASE WHEN i % 2 = 0 THEN @Cat ELSE @Cat2 END, 1 + i % 6, N'<p>x</p>', 1 + i % 3, N'Somewhere',
       CASE WHEN i % 10 = 9 THEN DATEADD(DAY, -5, @Today) ELSE DATEADD(DAY, 1 + i % 60, @Today) END,
       CASE WHEN i % 10 = 7 THEN 3 WHEN i % 10 = 8 THEN 1 ELSE 2 END,
       CASE WHEN i % 10 = 8 THEN NULL WHEN i % 10 = 6 THEN DATEADD(DAY, 3, @Now) ELSE DATEADD(MINUTE, -i, @Now) END,
       1000, 2000, CASE WHEN i % 4 = 0 THEN 1 ELSE 0 END,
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

-- the jobs S may see (Open, published, not closed by date, audience Everyone or a home place): its saved, viewed, applied and external rows come from these
SELECT j.Id, ROW_NUMBER() OVER (ORDER BY j.Id) AS r INTO #SV FROM JobPortal.fn_VisibleJob(@S) AS v JOIN #J AS j ON j.Id = v.JobId;
CREATE UNIQUE CLUSTERED INDEX CX_SV ON #SV (r);
INSERT INTO JobPortal.SavedJob (AccountId, JobId, SavedAt) SELECT @S, Id, DATEADD(SECOND, -r, @Now) FROM #SV WHERE r <= 200;
INSERT INTO JobPortal.JobView (AccountId, JobId, ViewedAt) SELECT @S, Id, DATEADD(SECOND, -r, @Now) FROM #SV WHERE r BETWEEN 201 AND 250;
INSERT INTO JobPortal.ExternalApply (AccountId, JobId, FirstClickAt, LastClickAt, ClickCount, AppliedAt) SELECT @S, Id, @Now, @Now, 1, DATEADD(MINUTE, -r, @Now) FROM #SV WHERE r BETWEEN 251 AND 350;

-- 100,000 applications of the other seekers (100 each, to jobs i = o * 100 + k) and 300 of S; one history row each
INSERT INTO JobPortal.Application (JobId, AccountId, Status, CoverLetter, IsNotQualified, ProfileSnapshot, AppliedAt, StatusChangedAt)
SELECT j.Id, o.Id, CAST(1 + (j.i % 5) AS tinyint), NULL, 0, N'{}', DATEADD(MINUTE, -j.i, @Now), DATEADD(MINUTE, -j.i, @Now)
FROM #O AS o
JOIN #J AS j ON j.i BETWEEN o.n * 100 + 1 AND o.n * 100 + 100;
INSERT INTO JobPortal.Application (JobId, AccountId, Status, CoverLetter, IsNotQualified, ProfileSnapshot, AppliedAt, StatusChangedAt)
SELECT Id, @S, CAST(1 + (r % 5) AS tinyint), NULL, 0, N'{}', DATEADD(MINUTE, -r * 7, @Now), @Now FROM #SV WHERE r BETWEEN 351 AND 650;
INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy)
SELECT a.Id, a.Status, a.AppliedAt, a.AccountId FROM JobPortal.Application AS a JOIN #J ON #J.Id = a.JobId;
UPDATE STATISTICS JobPortal.Job;
UPDATE STATISTICS JobPortal.JobAudience;
UPDATE STATISTICS JobPortal.Application;
UPDATE STATISTICS JobPortal.SavedJob;
UPDATE STATISTICS JobPortal.JobView;
UPDATE STATISTICS JobPortal.ExternalApply;

SET @Msg = CONCAT(N'Rows: ', (SELECT COUNT(1) FROM #J), N' plan jobs, ', (SELECT COUNT(1) FROM JobPortal.JobAudience AS au JOIN #J ON #J.Id = au.JobId), N' audience rows, ',
                  (SELECT COUNT(1) FROM JobPortal.Application AS a JOIN #J ON #J.Id = a.JobId), N' applications (', (SELECT COUNT(1) FROM JobPortal.Application WHERE AccountId = @S),
                  N' of S), visible to S: ', (SELECT COUNT(1) FROM #SV), N'; S saved ', (SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @S),
                  N', viewed ', (SELECT COUNT(1) FROM JobPortal.JobView WHERE AccountId = @S), N', external applied ', (SELECT COUNT(1) FROM JobPortal.ExternalApply WHERE AccountId = @S));
PRINT @Msg;

DECLARE @Start datetime2(7), @Run int = 1, @Job int = (SELECT Id FROM #SV WHERE r = 400);
DECLARE @Bucket TABLE (Name nvarchar(60) NOT NULL, Ms int NOT NULL, Run int NOT NULL);
WHILE @Run <= 2
BEGIN
    PRINT CONCAT(N'===== run ', @Run, CASE WHEN @Run = 1 THEN N' (cold)' ELSE N' (warm, reported)' END);
    IF @Run = 2 SET STATISTICS IO ON;

    PRINT N'--- P1a Find Jobs, no filter, page 1 of 20, sort 1';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @S, @PageNumber = 1, @PageSize = 20, @SortBy = '1';
    INSERT INTO @Bucket VALUES (N'P1a Find Jobs no filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1b Find Jobs, search "Plan 12", sort 3';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @S, @Search = N'Plan 12', @PageNumber = 1, @PageSize = 20, @SortBy = '3';
    INSERT INTO @Bucket VALUES (N'P1b Find Jobs search, sort 3', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1c Find Jobs, category, employment types [1,2], workplace [1], posted 7, closing 7, diocese, sort 2';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @S, @CategoryId = @Cat, @EmploymentTypeIds = N'[1,2]', @WorkplaceTypeIds = N'[1]', @PostedWithinDays = 7,
         @ClosingWithinDays = 7, @DioceseId = @D, @HiringKind = 1, @PageNumber = 1, @PageSize = 20, @SortBy = '2';
    INSERT INTO @Bucket VALUES (N'P1c Find Jobs all filters, sort 2', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1d Find Jobs, page 500 of 20';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @S, @PageNumber = 500, @PageSize = 20, @SortBy = '1';
    INSERT INTO @Bucket VALUES (N'P1d Find Jobs page 500', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1e the filters (ActionId 1)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 1, @AccountId = @S;
    INSERT INTO @Bucket VALUES (N'P1e filters', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1f the job page (ActionId 3, with Similar Jobs and the Recently Viewed write)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @S, @Id = @Job;
    INSERT INTO @Bucket VALUES (N'P1f job page', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1g the employer''s jobs (ActionId 5), page 1';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 5, @AccountId = @S, @UnitKind = 1, @UnitId = @D, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1g employer jobs', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P2a Saved Jobs page 1';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_SavedJob_Manage @ActionId = 3, @AccountId = @S, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P2a Saved Jobs', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P2b Recently Viewed page 1';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_SavedJob_Manage @ActionId = 4, @AccountId = @S, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P2b Recently Viewed', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P3a My Applications page 1';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @S, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P3a My Applications', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P3b My Applications status 2, page 2';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @S, @Status = 2, @PageNumber = 2, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P3b My Applications status', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P3c the apply form (ActionId 3)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Application_Manage @ActionId = 3, @AccountId = @S, @JobId = @Job;
    INSERT INTO @Bucket VALUES (N'P3c apply form', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    SET STATISTICS IO OFF;
    SET @Run += 1;
END

PRINT N'===== timings (ms): cold / warm';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT CONCAT(b1.Name, N': ', b1.Ms, N' / ', b2.Ms) FROM @Bucket AS b1 JOIN @Bucket AS b2 ON b2.Name = b1.Name AND b2.Run = 2 WHERE b1.Run = 1 ORDER BY b1.Name;
OPEN c;
FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT @Line;
    FETCH NEXT FROM c INTO @Line;
END
CLOSE c;
DEALLOCATE c;

ROLLBACK TRANSACTION;
PRINT N'db-plan-709: rolled back.';
