-- Plan check of script 146 (Diocese.usp_ParishNotification_Manage): 100,000 notifications of one diocese, 2 target parishes each and one bell row each, inserted in ONE transaction
-- and rolled back. Prints the elapsed ms of each call (after one warm-up call of each action, so the compile is not counted) and, with STATISTICS IO, the logical reads.
-- Pick a diocese that has parishes with Parish-portal administrators (the development database: diocese 21). Nothing is left behind.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-146-parish-notification.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int = 21, @p1 int, @p2 int, @u int, @sender int, @t0 datetime2(7), @mid int, @json nvarchar(max), @base int;
SELECT TOP (1) @p1 = p.Id FROM dbo.Parish AS p WHERE p.DioceseId = @d AND p.IsDeleted = 0 ORDER BY p.Id;
SELECT TOP (1) @p2 = p.Id FROM dbo.Parish AS p WHERE p.DioceseId = @d AND p.IsDeleted = 0 AND p.Id > @p1 ORDER BY p.Id;
SELECT TOP (1) @u = u.Id FROM dbo.UserDetails AS u WHERE u.ParishId = @p1 AND u.IsDeleted = 0;
SELECT TOP (1) @sender = u.Id FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.ParishId IS NULL AND u.IsDeleted = 0;

SET @base = ISNULL(IDENT_CURRENT(N'Diocese.ParishNotification'), 0);
INSERT INTO Diocese.ParishNotification (DioceseId, Title, Content, ToAdministrators, ToStaff, Scope, RecipientCount, CreatedBy, CreatedAt)
SELECT TOP (100000) @d, CONCAT(CHAR(65 + ABS(CHECKSUM(NEWID())) % 26), N' Plan Notification ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'Plain text body.', 1, 0, 3, 1, @sender,
       DATEADD(MINUTE, -ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), SYSUTCDATETIME())
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;

INSERT INTO Diocese.ParishNotificationParish (ParishNotificationId, ParishId)
SELECT n.Id, x.ParishId FROM Diocese.ParishNotification AS n CROSS JOIN (VALUES (@p1), (@p2)) AS x (ParishId) WHERE n.DioceseId = @d AND n.Id > @base;

INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, DioceseNotificationId)
SELECT @p1, @u, @sender, n.Title, n.Content, n.Id FROM Diocese.ParishNotification AS n WHERE n.DioceseId = @d AND n.Id > @base;

SET @mid = @base + 50000;
SET @json = CONCAT(N'[', @p1, N',', @p2, N']');
SELECT COUNT(1) AS Notifications FROM Diocese.ParishNotification WHERE DioceseId = @d;

-- Warm-up (compile) of every action.
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d;
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 4, @DioceseId = @d, @Id = @mid;
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 5, @DioceseId = @d;

SET STATISTICS IO ON;
PRINT N'=== list page 1, default order'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list page 5000 (the last), default order'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 5000, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list page 1 sorted by title'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @SortBy = N'title';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list page 1 createdAt ascending'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @SortBy = N'createdAt', @SortDescending = 0;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list search "Q" (about 1/26 of the rows)'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @Search = N'Q';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list search "Q" again (steady state: the first title search builds the statistics of Title after the bulk insert)'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @Search = N'Q';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== get by id'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 4, @DioceseId = @d, @Id = @mid;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== options'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 5, @DioceseId = @d;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== cancel one (its bell row through IX_Notification_DioceseNotificationId)'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 2, @DioceseId = @d, @Id = @mid, @UpdatedBy = @sender;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== insert and deliver, scope 1 (every parish of the diocese, administrators)'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'Plan All', @Content = N'Plain text.', @ToAdministrators = 1, @ToStaff = 1, @Scope = 1, @CreatedBy = @sender;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== insert and deliver, scope 3 (two parishes)'; SET @t0 = SYSDATETIME();
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'Plan Two', @Content = N'Plain text.', @ToAdministrators = 1, @ToStaff = 1, @Scope = 3, @ParishIds = @json, @CreatedBy = @sender;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
SET STATISTICS IO OFF;

-- The operators of the page-of-ids statement and the count (default order), of a cancel and of a title search sorted by title: no scan of PK_ParishNotification.
SET STATISTICS PROFILE ON;
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 2, @PageSize = 20;
SET @mid = @mid + 1;
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 2, @DioceseId = @d, @Id = @mid, @UpdatedBy = @sender;
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @Search = N'Q', @SortBy = N'title';
SET STATISTICS PROFILE OFF;

ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftAfterRollback FROM Diocese.ParishNotification;
GO
