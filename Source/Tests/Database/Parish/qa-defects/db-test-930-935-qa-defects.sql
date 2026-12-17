-- Test of scripts 930 to 935 (QA defects DEF-001, 018, 021, 046, 070, 093). Everything runs in one transaction that is rolled back: the scripts are applied inside it,
-- so the database is left as it was, whether the scripts were applied before or not.
-- Run from Source/Database/2.Script (the :r paths are relative to it): sqlcmd -C -I -b -d optionccom_parish -i ..\..\Tests\Database\Parish\qa-defects\db-test-930-935-qa-defects.sql
-- It needs one parish with a user; every value is made up and none is kept.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
:r 930_Parish_RevokedToken.sql
:r 931_Parish_SignInThrottle.sql
:r 932_dbo_Institution_Manage_SearchContains.sql
:r 933_Parish_Announcement_Manage_PreviousRange.sql
:r 934_Parish_MassSchedule_Manage_TimeCount.sql
:r 935_Parish_Livestream_Get_HomilyOrder.sql
GO
SET NOCOUNT ON;
DECLARE @Pass int = 0, @Fail int = 0, @n int;
DECLARE @R TABLE (v int);

-- 930: revoke and check
INSERT INTO @R EXEC Parish.usp_RevokedToken_Manage @ActionId = 2, @Jti = N'qa-test-jti';
IF (SELECT v FROM @R) = 0 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 930 unknown token is not revoked'; END;
DELETE FROM @R;
INSERT INTO Parish.RevokedToken (Jti, ExpiresAtUtc) VALUES (N'qa-test-old', DATEADD(HOUR, -1, SYSUTCDATETIME()));
DECLARE @Later datetime2(0) = DATEADD(HOUR, 1, SYSUTCDATETIME());
INSERT INTO @R EXEC Parish.usp_RevokedToken_Manage @ActionId = 1, @Jti = N'qa-test-jti', @ExpiresAtUtc = @Later;
INSERT INTO @R EXEC Parish.usp_RevokedToken_Manage @ActionId = 1, @Jti = N'qa-test-jti', @ExpiresAtUtc = @Later;
DELETE FROM @R;
INSERT INTO @R EXEC Parish.usp_RevokedToken_Manage @ActionId = 2, @Jti = N'qa-test-jti';
IF (SELECT v FROM @R) = 1 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 930 revoked token'; END;
IF NOT EXISTS (SELECT 1 FROM Parish.RevokedToken WHERE Jti = N'qa-test-old') SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 930 expired rows are removed'; END;
DELETE FROM @R;

-- 931: the fifth attempt may go on and locks the address, the case and the spaces do not matter, another address is not locked, a success clears it
SET @n = 1;
WHILE @n <= 4 BEGIN INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 1, @Email = N'qa-lock@example.org'; SET @n += 1; END;
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 2, @Email = N'qa-lock@example.org';
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 1, @Email = N'  QA-Lock@Example.org ';
IF (SELECT MAX(v) FROM @R) = 0 AND (SELECT COUNT(*) FROM @R) = 6 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 931 five attempts may go on and four do not lock'; END;
DELETE FROM @R;
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 2, @Email = N'qa-lock@example.org';
IF (SELECT v FROM @R) BETWEEN 890 AND 900 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 931 the fifth attempt locks for 15 minutes'; END;
DELETE FROM @R;
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 1, @Email = N'qa-lock@example.org';
IF (SELECT v FROM @R) > 0 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 931 the sixth attempt is refused'; END;
DELETE FROM @R;
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 1, @Email = N'qa-other@example.org';
IF (SELECT v FROM @R) = 0 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 931 another address is free'; END;
DELETE FROM @R;
UPDATE Parish.SignInThrottle SET LockedUntil = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE EmailKey = N'qa-lock@example.org';
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 1, @Email = N'qa-lock@example.org';
IF (SELECT v FROM @R) = 0 AND (SELECT FailedCount FROM Parish.SignInThrottle WHERE EmailKey = N'qa-lock@example.org') = 1 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 931 the count starts again after a lock'; END;
DELETE FROM @R;
UPDATE Parish.SignInThrottle SET FailedCount = 4, WindowStartedAt = DATEADD(MINUTE, -16, SYSUTCDATETIME()), LockedUntil = NULL WHERE EmailKey = N'qa-lock@example.org';
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 1, @Email = N'qa-lock@example.org';
IF (SELECT v FROM @R) = 0 SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 931 attempts outside the window do not count'; END;
DELETE FROM @R;
INSERT INTO @R EXEC Parish.usp_SignInThrottle_Manage @ActionId = 3, @Email = N'qa-lock@example.org';
IF NOT EXISTS (SELECT 1 FROM Parish.SignInThrottle WHERE EmailKey = N'qa-lock@example.org') SET @Pass += 1 ELSE BEGIN SET @Fail += 1; PRINT 'FAIL 931 a success clears the count'; END;

-- 933: the range leaves out the announcement that is current today
DECLARE @Parish int, @User int, @Today date = CAST(SYSDATETIME() AS date);
SELECT TOP (1) @Parish = u.ParishId, @User = u.Id FROM dbo.UserDetails AS u INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0 ORDER BY u.Id;
DECLARE @Diocese int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @Parish);
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy)
VALUES (@Diocese, @Parish, N'qa933 ended', N'x', DATEADD(DAY, -20, @Today), DATEADD(DAY, -10, @Today), @User),
       (@Diocese, @Parish, N'qa933 ends today', N'x', DATEADD(DAY, -20, @Today), @Today, @User),
       (@Diocese, @Parish, N'qa933 open end', N'x', DATEADD(DAY, -20, @Today), NULL, @User),
       (@Diocese, @Parish, N'qa933 upcoming', N'x', DATEADD(DAY, 5, @Today), DATEADD(DAY, 6, @Today), @User);
SELECT @Parish AS ParishId, @User AS UserId, @Pass AS Pass, @Fail AS Fail INTO #State;
GO
DECLARE @Parish int = (SELECT ParishId FROM #State), @User int = (SELECT UserId FROM #State), @From date = DATEADD(DAY, -365, CAST(SYSDATETIME() AS date)), @To date = CAST(SYSDATETIME() AS date), @Far date = DATEADD(DAY, 30, CAST(SYSDATETIME() AS date));
PRINT '933: expected "qa933 ended" only';
EXEC Parish.usp_Announcement_Manage @ActionId = 5, @ParishId = @Parish, @UserId = @User, @RoleId = 1, @FromDate = @From, @ToDate = @To, @Search = N'qa933', @PageSize = 50;
PRINT '933: expected "qa933 ended" and "qa933 upcoming"';
EXEC Parish.usp_Announcement_Manage @ActionId = 5, @ParishId = @Parish, @UserId = @User, @RoleId = 1, @FromDate = @From, @ToDate = @Far, @Search = N'qa933', @PageSize = 50;
PRINT '933: expected "qa933 ends today" and "qa933 open end" (no range)';
EXEC Parish.usp_Announcement_Manage @ActionId = 5, @ParishId = @Parish, @UserId = @User, @RoleId = 1, @Search = N'qa933', @PageSize = 50;

-- 932: the text is found inside the name; a typed wildcard is not a wildcard
DECLARE @Diocese int, @Word nvarchar(100), @Id int;
SELECT TOP (1) @Diocese = i.DioceseId, @Id = i.Id, @Word = SUBSTRING(i.Name, 3, 5) FROM dbo.Institution AS i WHERE i.IsDeleted = 0 AND LEN(i.Name) > 8 ORDER BY i.Id;
PRINT '932: expected at least one row';
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @Diocese, @Search = @Word, @PageSize = 5;
PRINT '932: expected no row for a typed %';
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @Diocese, @Search = N'%', @PageSize = 5;

-- 934: the count equals the rows of the schedule
DECLARE @Church int = (SELECT TOP (1) s.ParishId FROM Parish.MassSchedule AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId AND p.IsDeleted = 0 AND p.MainParishId IS NULL WHERE s.IsDeleted = 0 ORDER BY s.Id);
PRINT '934: ScheduleCount equals the rows of the second result';
EXEC Parish.usp_MassSchedule_Manage @ActionId = 5, @ParishId = @Church;
EXEC Parish.usp_MassSchedule_Manage @ActionId = 6, @ParishId = @Church, @ChurchId = @Church;

-- 935: the homilies follow SortOrder
UPDATE Parish.ParishVideo SET IsDeleted = 1 WHERE ParishId = @Parish AND Kind = 1;
INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, VideoUrl, PublishedOn, SortOrder, CreatedBy)
VALUES (@Parish, 1, N'qa935 second', N'https://example.org/b', '2026-12-10', 5, @User), (@Parish, 1, N'qa935 first', N'https://example.org/a', '2026-12-01', 2, @User);
PRINT '935: third result, expected "qa935 first" then "qa935 second"';
EXEC Parish.usp_Livestream_Get @ParishId = @Parish, @UserId = @User;

SELECT Pass, Fail FROM #State;
GO
ROLLBACK TRANSACTION;
SELECT CASE WHEN OBJECT_ID(N'Parish.RevokedToken') IS NULL THEN N'rolled back (930 not applied)' ELSE N'rolled back (930 was applied before)' END AS State;
GO
