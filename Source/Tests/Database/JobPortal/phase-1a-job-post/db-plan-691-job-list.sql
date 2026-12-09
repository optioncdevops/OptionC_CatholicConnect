-- Plan check of JobPortal.usp_Job_Manage ActionId 5 (My Jobs) on 100,000 rolled-back jobs: 98,000 jobs spread over 980 other parishes' ids and 2,000 of the
-- test parish. The list must seek IX_Job_Owner for the poster's unit and read only that unit's rows, with and without a title search and a state filter.
-- Prints the logical reads (SET STATISTICS IO) and the elapsed time of each call. Run: sqlcmd -C -I -b -i db-plan-691-job-list.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Parish int, @Diocese int;
SELECT TOP (1) @Parish = Id, @Diocese = DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL ORDER BY Id;
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@Diocese, @Parish, N'jp1a-plan@example.invalid', 0x00, N'Plan', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, ParishId, IsAdult, LastSignInAt)
SELECT Email, 1, Id, FirstName, LastName, PrimaryRoleId, 3, DioceseId, ParishId, 1, SYSUTCDATETIME() FROM dbo.UserDetails WHERE Email = N'jp1a-plan@example.invalid';
DECLARE @P int = SCOPE_IDENTITY();

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, CreatedBy)
SELECT 2, CASE WHEN i % 50 = 0 THEN @Parish ELSE 1000000 + i % 980 END, 2, @Parish, N'Plan Parish', CONCAT(N'Job ', i % 997, N' title ', i), 3, 1 + i % 6, N'<p>x</p>', 1,
       N'Somewhere', DATEADD(DAY, i % 60 - 10, CAST(SYSUTCDATETIME() AS date)), 1 + i % 3, CASE WHEN i % 3 = 0 THEN NULL ELSE SYSUTCDATETIME() END, @P
FROM n;
UPDATE JobPortal.Job SET Status = 1 WHERE CreatedBy = @P AND PublishAt IS NULL;
DECLARE @All int = (SELECT COUNT(1) FROM JobPortal.Job WHERE CreatedBy = @P), @Own int = (SELECT COUNT(1) FROM JobPortal.Job WHERE CreatedBy = @P AND OwnerId = @Parish);
PRINT CONCAT(N'Rows: ', @All, N' (', @Own, N' of the poster''s parish)');

DECLARE @Start datetime2(7);
SET STATISTICS IO ON;
SET @Start = SYSDATETIME();
EXEC JobPortal.usp_Job_Manage @ActionId = 5, @AccountId = @P, @PageNumber = 1, @PageSize = 25;
PRINT CONCAT(N'Default list (CreatedAt desc), page 1: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET @Start = SYSDATETIME();
EXEC JobPortal.usp_Job_Manage @ActionId = 5, @AccountId = @P, @PageNumber = 40, @PageSize = 25, @Search = N'Job 1', @SortBy = 'Title', @SortDescending = 1;
PRINT CONCAT(N'Search "Job 1", sort by title desc, page 40: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET @Start = SYSDATETIME();
EXEC JobPortal.usp_Job_Manage @ActionId = 5, @AccountId = @P, @PageNumber = 1, @PageSize = 25, @State = 3, @SortBy = 'ClosingDate';
PRINT CONCAT(N'State Open, sort by closing date: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
PRINT N'db-plan-691: rolled back.';
