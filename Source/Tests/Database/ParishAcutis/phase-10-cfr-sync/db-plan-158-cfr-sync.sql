-- Volume check of script 158 (ParishAcutis.usp_CfrSync_Manage) on a scratch database that has scripts up to 158: 100 dioceses, 100,000 main parishes, 20,000 missions and 100,100 administrator
-- accounts are inserted, 60,000 audit rows are written, the actions are timed, and everything is rolled back. Nothing is kept. The log of the run (milliseconds) is printed; read it against the
-- target of backend-api-standards 0.28 (a list page well under a second on this volume: the list reads every entity for the status filter and the sort, so it is not an index seek).
-- Run: sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -d optionccom_parish_local -i db-plan-158-cfr-sync.sql
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Pw varbinary(512);
    EXEC dbo.usp_Password_Encrypt @Password = N'Abc#1234', @PasswordEncrypted = @Pw OUTPUT;
    DECLARE @Country int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
    DECLARE @t datetime2(3), @n int;

    SET @t = SYSDATETIME();
    INSERT INTO dbo.Diocese (Name, IsClosed, IsDeleted, CreatedAt) SELECT TOP (100) N'CfrPlan-D' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS nvarchar(10)), 0, 0, SYSUTCDATETIME() FROM sys.all_objects;
    DECLARE @FirstD int = (SELECT MIN(Id) FROM dbo.Diocese WHERE Name LIKE N'CfrPlan-D%');

    ;WITH N AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
    INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, CreatedAt, HasDiocesePortalAccess, HasParishPortalAccess)
    SELECT N'cfrplan' + CAST(n AS nvarchar(10)) + N'@example.org', @Pw, N'First' + CAST(n AS nvarchar(10)), N'Last' + CAST(n AS nvarchar(10)), 1, 1, 0, 0, SYSUTCDATETIME(), 0, 1 FROM N;

    ;WITH N AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b),
    U AS (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS n FROM dbo.UserDetails WHERE Email LIKE N'cfrplan%')
    INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, AddressLine1, City, ZipCode, CountryId, Mobile, Email, StartedOn, EstablishedOn, AdminUserId, IsDeleted, CreatedAt, IsMemberRegistrationEnabled)
    SELECT @FirstD + (N.n % 100), N'PL' + CAST(N.n AS nvarchar(10)), N'CfrPlan Parish ' + CAST(N.n AS nvarchar(10)), N'Patron', N'1 Road', N'Town', N'12345', @Country, N'555', N'cfrplanp' + CAST(N.n AS nvarchar(10)) + N'@example.org', '2000-01-01', '2000-01-01', U.Id, 0, SYSUTCDATETIME(), 0
    FROM N JOIN U ON U.n = N.n;

    ;WITH M AS (SELECT TOP (20000) Id, DioceseId, ROW_NUMBER() OVER (ORDER BY Id) AS n FROM dbo.Parish WHERE Code LIKE N'PL%' ORDER BY Id)
    INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, AddressLine1, City, ZipCode, CountryId, Mobile, Email, StartedOn, EstablishedOn, IsDeleted, CreatedAt, IsMemberRegistrationEnabled)
    SELECT DioceseId, Id, N'MS' + CAST(n AS nvarchar(10)), N'CfrPlan Mission ' + CAST(n AS nvarchar(10)), N'Patron', N'1 Road', N'Town', N'12345', @Country, N'555', N'cfrplanm' + CAST(n AS nvarchar(10)) + N'@example.org', '2000-01-01', '2000-01-01', 0, SYSUTCDATETIME(), 0 FROM M;

    SELECT @n = COUNT(1) FROM ParishAcutis.vw_CfrSyncSource;
    UPDATE u SET u.ParishId = p.Id FROM dbo.UserDetails AS u JOIN dbo.Parish AS p ON p.AdminUserId = u.Id WHERE u.Email LIKE N'cfrplan%';
    PRINT 'data inserted in ' + CAST(DATEDIFF(MILLISECOND, @t, SYSDATETIME()) AS varchar(20)) + ' ms; source rows = ' + CAST(@n AS varchar(20));

    -- 60,000 audit rows: every third parish synced, every tenth failed.
    INSERT INTO ParishAcutis.CfrSyncAudit (RunId, EntityType, EntityId, ParentDioceseId, Identifier, DisplayName, Success, Outcome, ErrorCode, ProcessedDate, DryRun)
    SELECT NEWID(), 'Parish', p.Id, p.DioceseId, CAST(p.Id AS varchar(50)), N'x', CASE WHEN p.Id % 10 = 0 THEN 0 ELSE 1 END, CASE WHEN p.Id % 10 = 0 THEN NULL ELSE 'Created' END, CASE WHEN p.Id % 10 = 0 THEN 'VALIDATION_FAILED' END, SYSUTCDATETIME(), 0
    FROM (SELECT TOP (60000) Id, DioceseId FROM dbo.Parish WHERE Code LIKE N'PL%' AND Id % 2 = 0 ORDER BY Id) AS p;
    INSERT INTO ParishAcutis.CfrSyncAudit (RunId, EntityType, EntityId, ParentDioceseId, Identifier, DisplayName, Success, Outcome, ProcessedDate, DryRun)
    SELECT NEWID(), 'Parish', p.Id, p.DioceseId, CAST(p.Id AS varchar(50)), N'x', 1, 'NoChange', SYSUTCDATETIME(), 0
    FROM (SELECT TOP (60000) Id, DioceseId FROM dbo.Parish WHERE Code LIKE N'PL%' AND Id % 2 = 0 ORDER BY Id) AS p;

    SET STATISTICS TIME ON;
    PRINT '--- ActionId 1 status';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 1, @Kind = 2;
    PRINT '--- ActionId 2 page 1 of 10, no filter, default order';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 2, @PageNumber = 1, @PageSize = 10;
    PRINT '--- ActionId 2 page 5000 of 10, sorted by DisplayName';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 2, @PageNumber = 5000, @PageSize = 10, @SortBy = N'DisplayName', @SortDescending = 0;
    PRINT '--- ActionId 2 Failed only, search prefix';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 2, @StatusId = 2, @Search = N'CfrPlan Parish 1', @PageNumber = 1, @PageSize = 10;
    PRINT '--- ActionId 3 scope All, first batch of 25 with users';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 1, @IncludeUsers = 1, @BatchSize = 25;
    PRINT '--- ActionId 3 scope All, batch of 25 deep in the parishes (cursor)';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 1, @IncludeUsers = 1, @BatchSize = 25, @AfterStage = 2, @AfterOrgId = 50000, @AfterEntityId = 0;
    PRINT '--- ActionId 3 scope FailedOnly, batch of 25';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 3, @IncludeUsers = 1, @BatchSize = 25;
    PRINT '--- ActionId 3 scope Diocese';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 1, @Scope = 2, @EntityId = @FirstD, @IncludeUsers = 1, @BatchSize = 25;
    PRINT '--- ActionId 3 scope Row (a user)';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 4, @EntityTypeId = 5, @EntityId = 1, @BatchSize = 25;
    PRINT '--- ActionId 5 history of one parish';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 5, @EntityTypeId = 2, @EntityId = 5, @PageSize = 50;
    SET STATISTICS TIME OFF;

    ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH
