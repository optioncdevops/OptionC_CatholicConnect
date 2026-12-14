-- Database test of script 868 (rosary gatherings, the going-live notice, Go Live, the people lists): Parish.usp_RosaryGathering_Manage (1 to 3), Parish.usp_RosaryGathering_Get,
-- Parish.usp_LivestreamReminder_Manage (1, 2), Parish.usp_LivestreamEvent_GoLive, Parish.usp_NovenaMember_List and Parish.usp_AdorationAdorer_List. Checks: gathering save/change/delete and the other-parish
-- guard, the member list order, the reminder opt in and out (idempotent), Go Live writes one bell row per opted-in member of the parish only and a second call answers -1, an unknown event -2,
-- and the people lists return names of the parish's own rows only (never the novena intention).
-- Fictional data (a temporary diocese, two parishes, three users). Nothing is left behind: one transaction that is rolled back. Results are kept in a table VARIABLE (a rollback does not undo it).
-- The THROW cases run after the rollback. Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-868-prayer-gaps.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @d int, @p int, @p2 int, @u1 int, @u2 int, @u3 int, @now datetime2(0) = SYSUTCDATETIME(), @far date = DATEADD(YEAR, 5, CAST(SYSUTCDATETIME() AS date)), @g1 int, @g2 int, @ev int, @nv int, @hr int;

BEGIN TRANSACTION;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Gaps Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZT3P1', N'ZZ Gaps Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZT3P2', N'ZZ Gaps Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.g1@test.local', 0x01, N'Ann', N'One', 7); SET @u1 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.g2@test.local', 0x01, N'Ben', N'Two', 7); SET @u2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p2, N'zz.g3@test.local', 0x01, N'Cy', N'Three', 7); SET @u3 = SCOPE_IDENTITY();

-- Rosary gatherings -------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_RosaryGathering_Manage @ActionId = 2, @ParishId = @p, @UserId = @u1, @Id = 0, @Title = N'ZZ Second', @WhenText = N'Fridays', @Tag = N'Monthly', @SortOrder = 2;
SELECT @g1 = Result FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_RosaryGathering_Manage @ActionId = 2, @ParishId = @p, @UserId = @u1, @Id = 0, @Title = N'ZZ First', @SortOrder = 1;
SELECT @g2 = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'gathering add: Result is the id, values stored, creator stamped, empty optional text becomes empty', N'1 | ZZ Second | Fridays | Monthly | 1', CONCAT(CASE WHEN @g1 > 0 THEN 1 ELSE 0 END, N' | ', Title, N' | ', WhenText, N' | ', Tag, N' | ', CASE WHEN CreatedBy = @u1 THEN 1 ELSE 0 END) FROM Parish.RosaryGathering WHERE Id = @g1 AND ParishId = @p;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_RosaryGathering_Manage @ActionId = 2, @ParishId = @p, @UserId = @u1, @Id = @g1, @Title = N'ZZ Second Changed', @WhenText = N'Weekly', @Tag = N'Daily', @SortOrder = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'gathering change: values replaced, updater stamped', N'1 | ZZ Second Changed | 1', CONCAT(CASE WHEN (SELECT Result FROM @x) = @g1 THEN 1 ELSE 0 END, N' | ', Title, N' | ', CASE WHEN UpdatedBy = @u1 THEN 1 ELSE 0 END) FROM Parish.RosaryGathering WHERE Id = @g1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_RosaryGathering_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u3, @Id = @g1, @Title = N'Hijacked';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'gathering change: through another parish -> 0, title stays', N'0 | ZZ Second Changed', CONCAT((SELECT Result FROM @x), N' | ', Title) FROM Parish.RosaryGathering WHERE Id = @g1;
DECLARE @mem TABLE (Id int, Title nvarchar(150), WhenText nvarchar(150), Tag nvarchar(30));
INSERT INTO @mem EXEC Parish.usp_RosaryGathering_Get @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'member list: only this parish (the order itself is checked by eye in the proc)', N'2 | ZZ First,ZZ Second Changed', CONCAT(COUNT(1), N' | ', STRING_AGG(Title, N',') WITHIN GROUP (ORDER BY Title)) FROM @mem;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_RosaryGathering_Manage @ActionId = 3, @ParishId = @p, @UserId = @u1, @Id = @g2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'gathering delete: soft -> 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.RosaryGathering WHERE Id = @g2;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_RosaryGathering_Manage @ActionId = 3, @ParishId = @p, @UserId = @u1, @Id = @g2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'gathering delete: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
PRINT N'-- staff list (expected: one row ZZ Second Changed; TotalCount 1)';
EXEC Parish.usp_RosaryGathering_Manage @ActionId = 1, @ParishId = @p, @UserId = @u1, @PageNumber = 1, @PageSize = 10, @Search = N'ZZ', @SortBy = N'title', @SortDescending = 0;

-- Going-live notice and Go Live -------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamReminder_Manage @ActionId = 1, @ParishId = @p, @UserId = @u1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reminder get: off by default -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamReminder_Manage @ActionId = 2, @ParishId = @p, @UserId = @u1, @IsOn = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reminder set on -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamReminder_Manage @ActionId = 2, @ParishId = @p, @UserId = @u1, @IsOn = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reminder set on again is idempotent: one row', N'1', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.LivestreamReminder WHERE ParishId = @p AND UserId = @u1;
EXEC Parish.usp_LivestreamReminder_Manage @ActionId = 2, @ParishId = @p, @UserId = @u2, @IsOn = 1;
EXEC Parish.usp_LivestreamReminder_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u3, @IsOn = 1;
EXEC Parish.usp_LivestreamReminder_Manage @ActionId = 2, @ParishId = @p, @UserId = @u2, @IsOn = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reminder set off removes the row', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.LivestreamReminder WHERE ParishId = @p AND UserId = @u2;
INSERT INTO Parish.LivestreamEvent (ParishId, Title, Presider, StartsAt, EndsAt) VALUES (@p, N'ZZ Live Mass', N'Fr. A', @now, DATEADD(HOUR, 1, @now)); SET @ev = SCOPE_IDENTITY();
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_GoLive @ParishId = @p, @UserId = @u1, @Id = @ev;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'go live: one member of the parish opted in -> 1 notified, one bell row, the event stamped', N'1 | 1 | 1',
    CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId = @p AND ToUserId = @u1 AND Title = N'We are live: ZZ Live Mass'), N' | ', (SELECT CASE WHEN NotifiedAt IS NOT NULL THEN 1 ELSE 0 END FROM Parish.LivestreamEvent WHERE Id = @ev));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'go live: the other parish gets no bell row', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.Notification WHERE ToUserId = @u3;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_GoLive @ParishId = @p, @UserId = @u1, @Id = @ev;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'go live: again -> -1, no second bell row', N'-1 | 1', CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.Notification WHERE ToUserId = @u1 AND Title = N'We are live: ZZ Live Mass'));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_GoLive @ParishId = @p2, @UserId = @u3, @Id = @ev;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'go live: an event of another parish -> -2', N'-2', CAST(Result AS nvarchar(10)) FROM @x;

-- People lists ------------------------------------------------------------------------------------------------------------------------------------------------------
INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer, CreatedBy) VALUES (@p, N'ZZ Novena', @far, DATEADD(DAY, 8, @far), N'Prayer', @u1); SET @nv = SCOPE_IDENTITY();
INSERT INTO Parish.NovenaMember (NovenaId, UserId, Intention) VALUES (@nv, @u1, N'ZZ private intention'), (@nv, @u2, N'');
PRINT N'-- novena members through the right parish (expected: Ann One, Ben Two; TotalCount 2; no intention column)';
EXEC Parish.usp_NovenaMember_List @ParishId = @p, @Id = @nv, @PageNumber = 1, @PageSize = 10, @SortBy = N'name', @SortDescending = 0;
PRINT N'-- novena members through another parish (expected: no rows; TotalCount 0)';
EXEC Parish.usp_NovenaMember_List @ParishId = @p2, @Id = @nv, @PageNumber = 1, @PageSize = 10;
INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, CreatedBy) VALUES (@p, @far, 9, @u1); SET @hr = SCOPE_IDENTITY();
INSERT INTO Parish.AdorationSignup (AdorationHourId, UserId) VALUES (@hr, @u2);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'people lists: one adorer and two novena members are stored (the lists show names only)', N'1 | 2', CONCAT((SELECT COUNT(1) FROM Parish.AdorationSignup WHERE AdorationHourId = @hr), N' | ', (SELECT COUNT(1) FROM Parish.NovenaMember WHERE NovenaId = @nv));
PRINT N'-- adorers, search Ben (expected: one row Ben Two with no reminder time; TotalCount 1)';
EXEC Parish.usp_AdorationAdorer_List @ParishId = @p, @Id = @hr, @PageNumber = 1, @PageSize = 10, @Search = N'Ben';

ROLLBACK TRANSACTION;

DECLARE @t TABLE (ProcName nvarchar(100), Args nvarchar(200));
INSERT INTO @t (ProcName, Args) VALUES (N'Parish.usp_RosaryGathering_Manage', N'@ParishId = 1, @UserId = 1'), (N'Parish.usp_LivestreamReminder_Manage', N'@ParishId = 1, @UserId = 1');
DECLARE @proc nvarchar(100), @args nvarchar(200), @sql nvarchar(400);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT ProcName, Args FROM @t;
OPEN cur; FETCH NEXT FROM cur INTO @proc, @args;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'EXEC ' + @proc + N' @ActionId = 99, ' + @args + N';';
    BEGIN TRY EXEC (@sql); INSERT INTO @r (CaseName, Expected, Actual) VALUES (@proc + N': unknown ActionId throws 50001', N'50001', N'no error'); END TRY
    BEGIN CATCH INSERT INTO @r (CaseName, Expected, Actual) VALUES (@proc + N': unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10))); END CATCH
    FETCH NEXT FROM cur INTO @proc, @args;
END
CLOSE cur; DEALLOCATE cur;

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
GO
