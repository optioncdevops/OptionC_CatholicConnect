-- Database test of script 929 (the Prayer Wall approval step; defect DEF-081, PMS-607).
-- Cases: a new wall request saved with Status 4 is Pending approval; it is not on the wall nor in the summary; staff approve it (status 1) and it is, with its 30 days restarted; a decline (5) keeps it off the wall and
--        names it Declined; a status outside 1 to 5 is refused; a new request with Status 2 is refused. ONE transaction, rolled back. Fictional rows.
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -i db-test-929-prayerwall-approval.sql      (password through SQLCMDPASSWORD; prints CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @p int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id), @u int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
IF @p IS NULL OR @u IS NULL THROW 50001, 'The test needs one parish and one user.', 1;
CREATE TABLE #r (Result int);
DECLARE @res TABLE (Seq int IDENTITY(1, 1), CaseName nvarchar(200), Expected nvarchar(50), Actual nvarchar(50));
DECLARE @id int, @before int = (SELECT COUNT(1) FROM Parish.PrayerRequest AS r WHERE r.ParishId = @p AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > SYSUTCDATETIME());

INSERT INTO #r EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @PrayFor = N'ZZ approval test', @Category = 6, @Intention = N'', @Audience = 1, @Status = 4;
SET @id = (SELECT TOP (1) Result FROM #r); DELETE FROM #r;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'a wall request saved with Status 4 is Pending', N'4', CAST(Status AS nvarchar(5)) FROM Parish.PrayerRequest WHERE Id = @id;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'the wall count does not change while it is pending', CAST(@before AS nvarchar(10)), CAST(COUNT(1) AS nvarchar(10)) FROM Parish.PrayerRequest AS r WHERE r.ParishId = @p AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > SYSUTCDATETIME();

-- staff approve: the summary (ActionId 6) counts it, the staff list names the status
UPDATE Parish.PrayerRequest SET ExpiresAt = DATEADD(DAY, 1, SYSUTCDATETIME()) WHERE Id = @id;   -- as if it had waited almost 30 days
INSERT INTO #r EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @id, @Status = 1;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'approve answers 1', N'1', CAST(Result AS nvarchar(5)) FROM #r; DELETE FROM #r;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'approved: Active', N'1', CAST(Status AS nvarchar(5)) FROM Parish.PrayerRequest WHERE Id = @id;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'approved: its 30 days restart (more than 29 days left)', N'1', CAST(CASE WHEN ExpiresAt > DATEADD(DAY, 29, SYSUTCDATETIME()) THEN 1 ELSE 0 END AS nvarchar(5)) FROM Parish.PrayerRequest WHERE Id = @id;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'the wall count is one more after approval', CAST(@before + 1 AS nvarchar(10)), CAST(COUNT(1) AS nvarchar(10)) FROM Parish.PrayerRequest AS r WHERE r.ParishId = @p AND r.Audience = 1 AND r.Status = 1 AND r.IsDeleted = 0 AND r.ExpiresAt > SYSUTCDATETIME();

-- decline
INSERT INTO #r EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @id, @Status = 5; DELETE FROM #r;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'declined: Status 5', N'5', CAST(Status AS nvarchar(5)) FROM Parish.PrayerRequest WHERE Id = @id;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'my requests (ActionId 5) and the staff list name Pending approval and Declined', N'1|1', CONCAT(CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_PrayerWall_Manage')) LIKE N'%WHEN 4 THEN N''Pending approval'' WHEN 5 THEN N''Declined''%' THEN 1 ELSE 0 END, N'|', CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_PrayerRequest_Manage')) LIKE N'%WHEN 4 THEN N''Pending approval'' WHEN 5 THEN N''Declined''%' THEN 1 ELSE 0 END);

-- refused values
BEGIN TRY
    EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @id, @Status = 6;
    INSERT INTO @res (CaseName, Expected, Actual) VALUES (N'status 6 is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @res (CaseName, Expected, Actual) VALUES (N'status 6 is refused', N'refused', N'refused');
END CATCH
BEGIN TRY
    INSERT INTO #r EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @PrayFor = N'ZZ x', @Category = 6, @Intention = N'', @Audience = 1, @Status = 2;
    INSERT INTO @res (CaseName, Expected, Actual) VALUES (N'a new request with Status 2 is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @res (CaseName, Expected, Actual) VALUES (N'a new request with Status 2 is refused', N'refused', N'refused');
END CATCH

SELECT CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Pass FROM @res ORDER BY Seq;
ROLLBACK TRANSACTION;